using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// SHADOW STRIKE - 3D Android FPS. Campaign (50 missions / 5 chapters), Survival,
// Time Attack, Sniper Challenge, Boss Battle, Training. Everything built in code.
public class ShadowStrike : MonoBehaviour
{
    public static ShadowStrike I;

    public enum UiScreen { Menu, Chapters, Missions, Modes, Weapons, Settings, Briefing, Playing, Paused, Complete, GameOver }
    public UiScreen screen = UiScreen.Menu;
    public enum Mode { Campaign, Survival, TimeAttack, Sniper, Boss, Training }
    public Mode mode = Mode.Campaign;
    public int difficulty = 1; // 0 Easy 1 Normal 2 Hard 3 Extreme
    public static readonly string[] DiffNames = { "EASY", "NORMAL", "HARD", "EXTREME" };

    // ---------- save ----------
    public int coins, xp, unlockedMission = 1, totalKills, missionsDone;
    public int[] stars = new int[51];
    public int[] weaponLevel = new int[6];
    public float sensitivity = 1f, musicVol = 0.5f, sfxVol = 0.8f;
    public int quality = 2; // 0 Low 1 Medium 2 High 3 Ultra

    void LoadSave()
    {
        coins = PlayerPrefs.GetInt("ss_coins", 500);
        xp = PlayerPrefs.GetInt("ss_xp", 0);
        unlockedMission = PlayerPrefs.GetInt("ss_unlocked", 1);
        totalKills = PlayerPrefs.GetInt("ss_kills", 0);
        missionsDone = PlayerPrefs.GetInt("ss_done", 0);
        difficulty = PlayerPrefs.GetInt("ss_diff", 1);
        sensitivity = PlayerPrefs.GetFloat("ss_sens", 1f);
        musicVol = PlayerPrefs.GetFloat("ss_music", 0.5f);
        sfxVol = PlayerPrefs.GetFloat("ss_sfx", 0.8f);
        quality = PlayerPrefs.GetInt("ss_quality", 2);
        for (int i = 1; i <= 50; i++) stars[i] = PlayerPrefs.GetInt("ss_star" + i, 0);
        for (int i = 0; i < 6; i++) weaponLevel[i] = PlayerPrefs.GetInt("ss_wlvl" + i, 0);
    }
    public void Save()
    {
        PlayerPrefs.SetInt("ss_coins", coins); PlayerPrefs.SetInt("ss_xp", xp);
        PlayerPrefs.SetInt("ss_unlocked", unlockedMission);
        PlayerPrefs.SetInt("ss_kills", totalKills); PlayerPrefs.SetInt("ss_done", missionsDone);
        PlayerPrefs.SetInt("ss_diff", difficulty);
        PlayerPrefs.SetFloat("ss_sens", sensitivity);
        PlayerPrefs.SetFloat("ss_music", musicVol); PlayerPrefs.SetFloat("ss_sfx", sfxVol);
        PlayerPrefs.SetInt("ss_quality", quality);
        for (int i = 1; i <= 50; i++) PlayerPrefs.SetInt("ss_star" + i, stars[i]);
        for (int i = 0; i < 6; i++) PlayerPrefs.SetInt("ss_wlvl" + i, weaponLevel[i]);
        PlayerPrefs.Save();
    }
    public int PlayerLevel { get { return 1 + xp / 1000; } }

    // ---------- weapons ----------
    public class Weapon
    {
        public string name; public int dmg, mag, pellets; public float rate, reload, recoil, range, zoom;
        public bool auto; public Color glow; public int unlockCost;
        public Weapon(string n, int d, int m, float r, float rl, float rc, float rg, bool a, int p, float z, Color g, int cost)
        { name = n; dmg = d; mag = m; rate = r; reload = rl; recoil = rc; range = rg; auto = a; pellets = p; zoom = z; glow = g; unlockCost = cost; }
    }
    public Weapon[] weapons;
    public int curWeapon = 0;
    int[] ammoInMag;
    bool reloading;
    float fireTimer;

    void InitWeapons()
    {
        weapons = new[]
        {
            new Weapon("VK-7 ASSAULT RIFLE", 26, 30, 0.12f, 1.4f, 1.0f, 120f, true, 1, 1.35f, new Color(1f,0.35f,0.2f), 0),
            new Weapon("P9 PISTOL", 20, 12, 0.28f, 0.9f, 0.6f, 70f, false, 1, 1.2f, new Color(0.3f,0.8f,1f), 0),
            new Weapon("WASP SMG", 15, 40, 0.07f, 1.2f, 0.7f, 70f, true, 1, 1.25f, new Color(0.4f,1f,0.5f), 800),
            new Weapon("M870 SHOTGUN", 13, 6, 0.85f, 2.2f, 2.4f, 35f, false, 8, 1.15f, new Color(1f,0.7f,0.2f), 1500),
            new Weapon("LONGSHOT SNIPER", 140, 5, 1.5f, 2.6f, 3.2f, 300f, false, 1, 3.2f, new Color(0.8f,0.4f,1f), 2500),
            new Weapon("RHINO LMG", 22, 100, 0.09f, 3.2f, 1.2f, 110f, true, 1, 1.3f, new Color(1f,0.25f,0.55f), 4000),
        };
        ammoInMag = new int[6];
        for (int i = 0; i < 6; i++) ammoInMag[i] = weapons[i].mag;
    }
    public bool WeaponUnlocked(int i) { return weapons[i].unlockCost == 0 || PlayerPrefs.GetInt("ss_wun" + i, 0) == 1; }
    int WeaponDamage(int i) { return Mathf.RoundToInt(weapons[i].dmg * (1f + weaponLevel[i] * 0.15f)); }

    // ---------- chapters / missions ----------
    public static readonly string[] ChapterNames = { "TRAINING GROUND", "DESERT WAR", "URBAN COMBAT", "JUNGLE OPERATIONS", "FINAL ASSAULT" };
    public static readonly string[] Objectives = {
        "Eliminate all hostiles", "Clear the compound", "Hold the position",
        "Neutralize the patrol", "Secure the area", "Eliminate the commander",
        "Ambush the convoy guards", "Clear every building", "Survive the assault",
        "Destroy the enemy force" };
    public int selChapter = 0, selMission = 1;

    // ---------- runtime ----------
    CharacterController cc;
    Camera cam;
    GameObject worldRoot, gunRoot, muzzle;
    AudioSource audioSrc, musicSrc;
    float yaw, pitch;
    Vector3 velocity;
    public int hp = 100, armor = 50, grenades = 3;
    public int score, kills, wave, enemiesLeft;
    float missionTime, timeLimit;
    bool ads, crouching;
    float slideTimer, footTimer, damageFlash; public float bannerTimer;
    Vector3 lastMouse; bool lastMouseInit; string lastError = "";
    string banner = "", objectiveText = "";
    public List<Soldier> enemies = new List<Soldier>();
    int toSpawn; float spawnTimer;
    bool bossSpawned;

    // touch
    Vector2 joyVec; int joyId = -1; Vector2 joyStart;
    int lookId = -1; Vector2 lookLast;
    bool touchFire, touchAds;

    void Start()
    {
        I = this;
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        LoadSave();
        InitWeapons();
        ApplyQuality();
        audioSrc = gameObject.AddComponent<AudioSource>();
        musicSrc = gameObject.AddComponent<AudioSource>();
        musicSrc.loop = true; musicSrc.volume = musicVol * 0.35f;
        musicSrc.clip = MakeMusicLoop();
        musicSrc.Play();
        BuildMenuBackdrop();
    }

    void ApplyQuality()
    {
        QualitySettings.shadowDistance = new[] { 25f, 45f, 80f, 140f }[quality];
        QualitySettings.pixelLightCount = new[] { 1, 2, 4, 8 }[quality];
        QualitySettings.antiAliasing = new[] { 0, 2, 4, 8 }[quality];
    }

    static Shader cachedShader;
    public Material Mat(Color c, float em = 0f)
    {
        if (!cachedShader)
        {
            cachedShader = Shader.Find("Standard")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Legacy Shaders/Diffuse")
                ?? Shader.Find("Unlit/Color")
                ?? Shader.Find("Sprites/Default");
        }
        var m = new Material(cachedShader);
        m.color = c;
        if (em > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * em); }
        return m;
    }
    public GameObject Box(string name, Vector3 pos, Vector3 scale, Color c, float em = 0f, Transform parent = null, bool collider = true)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name; g.transform.position = pos; g.transform.localScale = scale;
        if (parent) g.transform.SetParent(parent, false);
        g.GetComponent<Renderer>().material = Mat(c, em);
        if (!collider) Destroy(g.GetComponent<Collider>());
        return g;
    }

    // chapter palettes: ground, wall, accent, fog, sun, night
    struct Palette { public Color ground, wall, accent, fog, sun; public float sunI; public bool rain; }
    Palette ChapterPalette(int ch)
    {
        switch (ch)
        {
            case 0: return new Palette { ground = new Color(0.32f,0.36f,0.3f), wall = new Color(0.45f,0.47f,0.42f), accent = new Color(1f,0.6f,0.15f), fog = new Color(0.55f,0.65f,0.75f), sun = new Color(1f,0.95f,0.85f), sunI = 1.25f };
            case 1: return new Palette { ground = new Color(0.76f,0.62f,0.38f), wall = new Color(0.68f,0.52f,0.34f), accent = new Color(0.9f,0.35f,0.15f), fog = new Color(0.85f,0.7f,0.5f), sun = new Color(1f,0.85f,0.6f), sunI = 1.4f };
            case 2: return new Palette { ground = new Color(0.22f,0.23f,0.26f), wall = new Color(0.38f,0.4f,0.46f), accent = new Color(0.2f,0.8f,1f), fog = new Color(0.35f,0.4f,0.5f), sun = new Color(0.85f,0.9f,1f), sunI = 1.0f, rain = true };
            case 3: return new Palette { ground = new Color(0.14f,0.3f,0.14f), wall = new Color(0.2f,0.35f,0.18f), accent = new Color(0.5f,1f,0.4f), fog = new Color(0.1f,0.22f,0.14f), sun = new Color(0.7f,0.95f,0.7f), sunI = 0.85f };
            default: return new Palette { ground = new Color(0.16f,0.14f,0.2f), wall = new Color(0.3f,0.24f,0.38f), accent = new Color(1f,0.25f,0.4f), fog = new Color(0.08f,0.05f,0.14f), sun = new Color(0.65f,0.6f,0.95f), sunI = 0.7f, rain = true };
        }
    }

    void BuildMenuBackdrop()
    {
        if (worldRoot) Destroy(worldRoot);
        worldRoot = new GameObject("World");
        BuildEnvironment(4, 7);
        EnsurePlayer(new Vector3(0, 1.2f, -24));
        yaw = 0; pitch = -2;
    }

    void EnsurePlayer(Vector3 pos)
    {
        if (!cc)
        {
            var p = new GameObject("Player");
            cc = p.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.45f; cc.center = new Vector3(0, 0.9f, 0);
            var camGo = new GameObject("Camera");
            camGo.transform.SetParent(p.transform, false);
            camGo.transform.localPosition = new Vector3(0, 1.65f, 0);
            cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 72f;
            camGo.AddComponent<AudioListener>();
            gunRoot = new GameObject("Gun");
            gunRoot.transform.SetParent(camGo.transform, false);
            BuildGunModel();
        }
        cc.enabled = false;
        cc.transform.position = pos;
        cc.enabled = true;
    }

    void BuildGunModel()
    {
        foreach (Transform t in gunRoot.transform) Destroy(t.gameObject);
        var w = weapons[curWeapon];
        gunRoot.transform.localPosition = new Vector3(0.26f, -0.24f, 0.55f);
        float len = curWeapon == 4 ? 0.85f : curWeapon == 1 ? 0.3f : 0.55f;
        float thick = curWeapon == 3 || curWeapon == 5 ? 0.13f : 0.09f;
        Box("Body", Vector3.zero, new Vector3(thick, 0.14f, len), new Color(0.1f,0.1f,0.13f), 0, gunRoot.transform, false);
        Box("Barrel", new Vector3(0, 0.03f, len * 0.72f), new Vector3(0.045f, 0.045f, 0.3f), new Color(0.18f,0.18f,0.22f), 0, gunRoot.transform, false);
        Box("Glow", new Vector3(0, 0.085f, 0), new Vector3(thick + 0.01f, 0.025f, len * 0.8f), w.glow, 2f, gunRoot.transform, false);
        Box("Mag", new Vector3(0, -0.16f, 0.05f), new Vector3(0.07f, 0.22f, 0.1f), new Color(0.08f,0.08f,0.1f), 0, gunRoot.transform, false);
        Box("Grip", new Vector3(0, -0.13f, -len * 0.32f), new Vector3(0.07f, 0.18f, 0.09f), new Color(0.07f,0.07f,0.09f), 0, gunRoot.transform, false);
        if (curWeapon == 4 || curWeapon == 0)
        {
            var scope = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            scope.transform.SetParent(gunRoot.transform, false);
            scope.transform.localPosition = new Vector3(0, 0.15f, 0);
            scope.transform.localRotation = Quaternion.Euler(90, 0, 0);
            scope.transform.localScale = new Vector3(0.06f, 0.14f, 0.06f);
            scope.GetComponent<Renderer>().material = Mat(new Color(0.08f,0.08f,0.1f));
            Destroy(scope.GetComponent<Collider>());
        }
        muzzle = new GameObject("Muzzle");
        muzzle.transform.SetParent(gunRoot.transform, false);
        muzzle.transform.localPosition = new Vector3(0, 0.03f, len * 0.72f + 0.18f);
        var fl = muzzle.AddComponent<Light>();
        fl.color = new Color(1f, 0.65f, 0.3f); fl.intensity = 0; fl.range = 10f;
    }

    void BuildEnvironment(int chapter, int seed)
    {
        var pal = ChapterPalette(chapter);
        var rng = new System.Random(seed * 7919 + chapter * 104729);
        RenderSettings.ambientLight = Color.Lerp(pal.fog, Color.white, 0.35f) * 0.75f;
        RenderSettings.fog = true; RenderSettings.fogColor = pal.fog;
        RenderSettings.fogDensity = chapter >= 3 ? 0.016f : 0.009f;
        if (cam) cam.backgroundColor = pal.fog;

        var sunGo = new GameObject("Sun"); sunGo.transform.SetParent(worldRoot.transform, false);
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional; sun.intensity = pal.sunI; sun.color = pal.sun;
        sun.transform.rotation = Quaternion.Euler(chapter >= 3 ? 35f : 52f, -35f, 0);
        if (quality >= 1) sun.shadows = LightShadows.Soft;

        Box("Ground", new Vector3(0, -0.5f, 0), new Vector3(76, 1, 76), pal.ground, 0, worldRoot.transform);
        // perimeter walls
        Box("WN", new Vector3(0, 3.5f, 36), new Vector3(73, 7, 1.2f), pal.wall, 0, worldRoot.transform);
        Box("WS", new Vector3(0, 3.5f, -36), new Vector3(73, 7, 1.2f), pal.wall, 0, worldRoot.transform);
        Box("WE", new Vector3(36, 3.5f, 0), new Vector3(1.2f, 7, 73), pal.wall, 0, worldRoot.transform);
        Box("WW", new Vector3(-36, 3.5f, 0), new Vector3(1.2f, 7, 73), pal.wall, 0, worldRoot.transform);
        Box("TrimN", new Vector3(0, 7.1f, 36), new Vector3(73, 0.25f, 1.3f), pal.accent, 1.4f, worldRoot.transform, false);
        Box("TrimS", new Vector3(0, 7.1f, -36), new Vector3(73, 0.25f, 1.3f), pal.accent, 1.4f, worldRoot.transform, false);

        // buildings / structures (seeded layout per mission)
        int buildings = 7 + rng.Next(5);
        for (int i = 0; i < buildings; i++)
        {
            float x = (float)(rng.NextDouble() * 56 - 28);
            float z = (float)(rng.NextDouble() * 52 - 20);
            if (Mathf.Abs(x) < 6 && z < -14) continue; // keep spawn clear
            float bw = 4 + (float)rng.NextDouble() * 6;
            float bh = 3 + (float)rng.NextDouble() * (chapter == 2 ? 11 : 6);
            float bd = 4 + (float)rng.NextDouble() * 6;
            Color c = pal.wall * (0.8f + (float)rng.NextDouble() * 0.45f);
            Box("Building", new Vector3(x, bh / 2, z), new Vector3(bw, bh, bd), c, 0, worldRoot.transform);
            Box("Roof", new Vector3(x, bh + 0.15f, z), new Vector3(bw + 0.4f, 0.3f, bd + 0.4f), c * 0.7f, 0, worldRoot.transform);
            // lit windows
            int wins = 2 + rng.Next(4);
            for (int k = 0; k < wins; k++)
            {
                float wx = x + (float)(rng.NextDouble() - 0.5) * (bw - 1.2f);
                float wy = 1.2f + (float)rng.NextDouble() * (bh - 1.8f);
                Box("Window", new Vector3(wx, wy, z - bd / 2 - 0.06f), new Vector3(0.7f, 0.9f, 0.1f),
                    new Color(1f, 0.85f, 0.45f), 1.6f, worldRoot.transform, false);
            }
        }
        // crates, barriers, sandbags (cover)
        for (int i = 0; i < 16; i++)
        {
            float x = (float)(rng.NextDouble() * 60 - 30);
            float z = (float)(rng.NextDouble() * 58 - 26);
            if (Mathf.Abs(x) < 5 && z < -16) continue;
            int kind = rng.Next(3);
            if (kind == 0)
            {
                Box("Crate", new Vector3(x, 0.8f, z), new Vector3(1.7f, 1.6f, 1.7f),
                    chapter == 1 ? new Color(0.55f,0.42f,0.25f) : new Color(0.3f,0.32f,0.26f), 0, worldRoot.transform);
                if (rng.NextDouble() < 0.4)
                    Box("Crate2", new Vector3(x, 2.35f, z), new Vector3(1.4f, 1.5f, 1.4f),
                        new Color(0.34f,0.36f,0.3f), 0, worldRoot.transform);
            }
            else if (kind == 1)
                Box("Barrier", new Vector3(x, 0.65f, z), new Vector3(3.4f, 1.3f, 0.6f),
                    new Color(0.5f,0.5f,0.52f), 0, worldRoot.transform);
            else
                Box("Sandbags", new Vector3(x, 0.55f, z), new Vector3(3f, 1.1f, 1.1f),
                    new Color(0.48f,0.42f,0.3f), 0, worldRoot.transform);
        }
        // chapter flavour
        if (chapter == 3) // jungle trees
            for (int i = 0; i < 22; i++)
            {
                float x = (float)(rng.NextDouble() * 64 - 32);
                float z = (float)(rng.NextDouble() * 60 - 26);
                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                trunk.transform.SetParent(worldRoot.transform, false);
                trunk.transform.position = new Vector3(x, 2.2f, z);
                trunk.transform.localScale = new Vector3(0.5f, 4.4f, 0.5f);
                trunk.GetComponent<Renderer>().material = Mat(new Color(0.3f,0.2f,0.12f));
                var leaves = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                leaves.transform.SetParent(worldRoot.transform, false);
                leaves.transform.position = new Vector3(x, 5.6f, z);
                leaves.transform.localScale = new Vector3(3.6f, 2.6f, 3.6f);
                leaves.GetComponent<Renderer>().material = Mat(new Color(0.1f,0.38f,0.12f));
                Destroy(leaves.GetComponent<Collider>());
            }
        if (chapter == 1) // desert rocks
            for (int i = 0; i < 12; i++)
            {
                float x = (float)(rng.NextDouble() * 64 - 32);
                float z = (float)(rng.NextDouble() * 60 - 26);
                var rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                rock.transform.SetParent(worldRoot.transform, false);
                rock.transform.position = new Vector3(x, 0.5f, z);
                rock.transform.localScale = new Vector3(2.4f, 1.4f, 2f);
                rock.GetComponent<Renderer>().material = Mat(new Color(0.62f,0.48f,0.32f));
            }
        if (pal.rain) StartCoroutine(RainLoop());
    }

    IEnumerator RainLoop()
    {
        var root = worldRoot;
        while (root != null && worldRoot == root)
        {
            if (screen == UiScreen.Playing && cam)
                for (int i = 0; i < 3; i++)
                {
                    var drop = Box("Rain", cam.transform.position + new Vector3(
                        Random.Range(-14f, 14f), Random.Range(6f, 11f), Random.Range(-14f, 14f)),
                        new Vector3(0.02f, 0.7f, 0.02f), new Color(0.7f,0.85f,1f), 0.6f, root.transform, false);
                    StartCoroutine(FallAndDie(drop));
                }
            yield return new WaitForSeconds(0.05f);
        }
    }
    IEnumerator FallAndDie(GameObject g)
    {
        float t = 0;
        while (g && t < 0.9f) { g.transform.position += Vector3.down * 22f * Time.deltaTime; t += Time.deltaTime; yield return null; }
        if (g) Destroy(g);
    }

    // ---------- mission flow ----------
    public void StartMission()
    {
        int chapter = mode == Mode.Campaign ? (selMission - 1) / 10
                    : mode == Mode.Boss ? 4 : mode == Mode.Sniper ? 2
                    : mode == Mode.Training ? 0 : selChapter;
        if (worldRoot) Destroy(worldRoot);
        worldRoot = new GameObject("World");
        BuildEnvironment(chapter, mode == Mode.Campaign ? selMission : 100 + (int)mode);
        EnsurePlayer(new Vector3(0, 1.2f, -30));
        yaw = 0; pitch = 0;
        foreach (var e in enemies) if (e) Destroy(e.gameObject);
        enemies.Clear();

        float diffHp = new[] { 0.75f, 1f, 1.35f, 1.8f }[difficulty];
        hp = difficulty == 3 ? 70 : 100;
        armor = difficulty >= 2 ? 25 : 50;
        grenades = difficulty == 3 ? 1 : 3;
        score = 0; kills = 0; wave = 0; missionTime = 0; bossSpawned = false;
        for (int i = 0; i < 6; i++) ammoInMag[i] = weapons[i].mag;
        BuildGunModel();

        switch (mode)
        {
            case Mode.Campaign:
                toSpawn = 5 + selMission; // 6..55 over campaign, capped by alive limit
                objectiveText = Objectives[(selMission - 1) % Objectives.Length];
                banner = "MISSION " + selMission;
                break;
            case Mode.Survival:
                toSpawn = 9999; wave = 0;
                objectiveText = "Survive the waves";
                banner = "SURVIVAL";
                break;
            case Mode.TimeAttack:
                toSpawn = 14; timeLimit = 120f;
                objectiveText = "Eliminate all hostiles before time runs out";
                banner = "TIME ATTACK";
                break;
            case Mode.Sniper:
                toSpawn = 8;
                objectiveText = "Eliminate the designated targets";
                banner = "SNIPER CHALLENGE";
                if (WeaponUnlocked(4)) { curWeapon = 4; BuildGunModel(); }
                break;
            case Mode.Boss:
                toSpawn = 6;
                objectiveText = "Defeat the BOSS";
                banner = "BOSS BATTLE";
                break;
            case Mode.Training:
                toSpawn = 10;
                objectiveText = "Practice: eliminate the training bots";
                banner = "TRAINING";
                break;
        }
        enemiesLeft = toSpawn;
        spawnTimer = 0.8f;
        bannerTimer = 2.4f;
        screen = UiScreen.Playing;
        if (!Application.isMobilePlatform) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        PlayTone(392, 0.18f, 0.3f); PlayTone(587, 0.25f, 0.3f);
    }

    int MaxAlive() { return mode == Mode.Survival ? 8 : 7; }

    void SpawnEnemy()
    {
        float ang = Random.Range(-0.9f, 0.9f);
        Vector3 pos = new Vector3(Mathf.Sin(ang) * 28f, 0, Random.Range(6f, 30f));
        if (mode == Mode.Survival) pos = new Vector3(Random.Range(-28f, 28f), 0, Random.Range(2f, 30f));
        int cls = PickClass();
        var go = new GameObject("Soldier");
        go.transform.position = pos;
        var s = go.AddComponent<Soldier>();
        float diffHp = new[] { 0.75f, 1f, 1.35f, 1.8f }[difficulty];
        int missionScale = mode == Mode.Campaign ? selMission : 10 + wave * 2;
        s.Init(this, cls, diffHp, missionScale);
        enemies.Add(s);
        SpawnRing(pos);
    }

    int PickClass()
    {
        int m = mode == Mode.Campaign ? selMission : 15 + wave * 3;
        float r = Random.value;
        if (mode == Mode.Boss && !bossSpawned && enemies.Count >= 2) { bossSpawned = true; return 6; }
        if (m >= 41 && r < 0.16f) return 5;               // Elite
        if (m >= 31 && r < 0.30f) return 4;               // Commander
        if (m >= 21 && r < 0.45f) return 3;               // Heavy
        if (m >= 11 && r < 0.60f) return 2;               // Sniper
        if (m >= 4 && r < 0.78f) return 1;                // Assault
        return 0;                                          // Basic
    }

    void SpawnRing(Vector3 pos)
    {
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.transform.position = pos + Vector3.up * 0.08f;
        ring.transform.localScale = new Vector3(2f, 0.08f, 2f);
        ring.GetComponent<Renderer>().material = Mat(new Color(1f, 0.5f, 0.15f), 2f);
        Destroy(ring.GetComponent<Collider>());
        Destroy(ring, 0.7f);
    }

    public void OnKill(Soldier s)
    {
        enemies.Remove(s);
        kills++; totalKills++;
        score += 100 + s.cls * 60;
        coins += 5 + s.cls * 4;
        PlayTone(160, 0.12f, 0.3f);
        CheckMissionEnd();
    }

    void CheckMissionEnd()
    {
        if (screen != UiScreen.Playing) return;
        if (mode == Mode.Survival) return;
        if (toSpawn <= 0 && enemies.Count == 0) MissionComplete();
    }

    void MissionComplete()
    {
        screen = UiScreen.Complete;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        int reward = 150 + kills * 15 + (mode == Mode.Campaign ? selMission * 20 : 200);
        reward = Mathf.RoundToInt(reward * (1f + difficulty * 0.5f));
        coins += reward;
        int gainedXp = 120 + kills * 12;
        xp += gainedXp;
        lastReward = reward; lastXp = gainedXp;
        if (mode == Mode.Campaign)
        {
            missionsDone++;
            int st = hp >= 70 ? 3 : hp >= 35 ? 2 : 1;
            if (st > stars[selMission]) stars[selMission] = st;
            if (selMission >= unlockedMission && selMission < 50) unlockedMission = selMission + 1;
        }
        Save();
        PlayTone(523, 0.2f, 0.35f); PlayTone(659, 0.2f, 0.35f); PlayTone(784, 0.4f, 0.35f);
    }
    int lastReward, lastXp;

    public void DamagePlayer(int dmg)
    {
        if (screen != UiScreen.Playing) return;
        if (armor > 0)
        {
            int absorbed = Mathf.Min(armor, dmg * 2 / 3);
            armor -= absorbed; dmg -= absorbed;
        }
        hp -= dmg;
        damageFlash = 0.35f;
        if (Application.isMobilePlatform) Handheld.Vibrate();
        PlayTone(100, 0.15f, 0.35f);
        if (hp <= 0)
        {
            hp = 0;
            screen = UiScreen.GameOver;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            coins += kills * 5; xp += kills * 8;
            Save();
            PlayTone(70, 0.9f, 0.4f);
        }
    }

    // ---------- audio ----------
    public void PlayTone(float freq, float dur, float vol)
    {
        if (!audioSrc) return;
        int rate = 44100;
        var clip = AudioClip.Create("t", (int)(rate * dur), 1, rate, false);
        float[] data = new float[(int)(rate * dur)];
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / rate;
            float env = 1f - (float)i / data.Length;
            data[i] = (Mathf.Sin(2 * Mathf.PI * freq * t) * 0.7f
                     + (Random.value * 2 - 1) * 0.5f) * env * vol * sfxVol;
        }
        clip.SetData(data, 0);
        audioSrc.PlayOneShot(clip);
    }
    AudioClip MakeMusicLoop()
    {
        int rate = 44100, len = rate * 8;
        var clip = AudioClip.Create("music", len, 1, rate, false);
        float[] data = new float[len];
        float[] notes = { 110f, 110f, 130.8f, 98f, 110f, 110f, 164.8f, 146.8f };
        for (int i = 0; i < len; i++)
        {
            float t = (float)i / rate;
            float f = notes[(int)(t) % 8];
            float beat = Mathf.Pow(1f - (t % 0.5f) * 2f, 2f);
            data[i] = (Mathf.Sin(2 * Mathf.PI * f * t) * 0.5f
                     + Mathf.Sin(2 * Mathf.PI * f * 2 * t) * 0.18f) * (0.35f + beat * 0.4f);
        }
        clip.SetData(data, 0);
        return clip;
    }

    // ---------- combat ----------
    void Shoot()
    {
        var w = weapons[curWeapon];
        if (ammoInMag[curWeapon] <= 0) { StartCoroutine(Reload()); return; }
        ammoInMag[curWeapon]--;
        fireTimer = w.rate;
        PlayTone(curWeapon == 4 ? 300 : curWeapon == 3 ? 220 : 800, curWeapon == 4 ? 0.3f : 0.08f, 0.3f);
        muzzle.GetComponent<Light>().intensity = 3.5f;
        pitch = Mathf.Clamp(pitch - w.recoil * (ads ? 0.4f : 1f) * Random.Range(0.7f, 1.2f), -80f, 80f);
        yaw += Random.Range(-0.35f, 0.35f) * w.recoil;
        gunRoot.transform.localPosition += new Vector3(0, 0.012f, -0.05f * w.recoil);

        for (int p = 0; p < w.pellets; p++)
        {
            float spread = ads ? 0.002f : (curWeapon == 3 ? 0.045f : 0.012f);
            Vector3 dir = cam.transform.forward
                + cam.transform.right * Random.Range(-spread, spread)
                + cam.transform.up * Random.Range(-spread, spread);
            Ray ray = new Ray(cam.transform.position, dir.normalized);
            if (Physics.Raycast(ray, out RaycastHit hit, w.range))
            {
                var s = hit.collider.GetComponentInParent<Soldier>();
                if (s)
                {
                    bool headshot = hit.collider.gameObject.name == "Head";
                    s.TakeDamage(WeaponDamage(curWeapon) * (headshot ? 2 : 1), hit.point, headshot);
                    if (headshot) score += 25;
                }
                else SpawnSpark(hit.point, new Color(1f, 0.8f, 0.4f));
                StartCoroutine(Tracer(muzzle.transform.position, hit.point));
            }
            else StartCoroutine(Tracer(muzzle.transform.position, ray.origin + ray.direction * 70f));
        }
        if (ammoInMag[curWeapon] == 0) StartCoroutine(Reload());
    }

    IEnumerator Tracer(Vector3 from, Vector3 to)
    {
        var go = new GameObject("Tracer");
        var lr = go.AddComponent<LineRenderer>();
        lr.positionCount = 2;
        lr.SetPosition(0, from); lr.SetPosition(1, to);
        lr.startWidth = 0.035f; lr.endWidth = 0.012f;
        lr.material = Mat(new Color(1f, 0.8f, 0.35f), 2.5f);
        yield return new WaitForSeconds(0.05f);
        Destroy(go);
    }

    public void SpawnSpark(Vector3 pos, Color c)
    {
        var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        s.transform.position = pos;
        s.transform.localScale = Vector3.one * 0.24f;
        s.GetComponent<Renderer>().material = Mat(c, 2.5f);
        Destroy(s.GetComponent<Collider>());
        Destroy(s, 0.13f);
    }

    IEnumerator Reload()
    {
        var w = weapons[curWeapon];
        if (reloading || ammoInMag[curWeapon] == w.mag) yield break;
        reloading = true;
        PlayTone(280, 0.1f, 0.25f);
        yield return new WaitForSeconds(w.reload);
        ammoInMag[curWeapon] = w.mag;
        reloading = false;
        PlayTone(540, 0.1f, 0.25f);
    }

    void SwitchWeapon(int idx)
    {
        if (idx == curWeapon || !WeaponUnlocked(idx)) return;
        curWeapon = idx;
        reloading = false;
        BuildGunModel();
        PlayTone(420, 0.08f, 0.25f);
    }
    void CycleWeapon()
    {
        for (int i = 1; i <= 6; i++)
        {
            int n = (curWeapon + i) % 6;
            if (WeaponUnlocked(n)) { SwitchWeapon(n); return; }
        }
    }

    void ThrowGrenade()
    {
        if (grenades <= 0) { PlayTone(200, 0.1f, 0.2f); return; }
        grenades--;
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        g.name = "Grenade";
        g.transform.position = cam.transform.position + cam.transform.forward * 0.6f;
        g.transform.localScale = Vector3.one * 0.22f;
        g.GetComponent<Renderer>().material = Mat(new Color(0.25f, 0.4f, 0.2f), 0.4f);
        var rb = g.AddComponent<Rigidbody>();
        rb.linearVelocity = cam.transform.forward * 16f + Vector3.up * 4f;
        StartCoroutine(ExplodeLater(g));
    }
    IEnumerator ExplodeLater(GameObject g)
    {
        yield return new WaitForSeconds(1.6f);
        if (!g) yield break;
        Vector3 pos = g.transform.position;
        Destroy(g);
        Explode(pos, 7f, 160, true);
    }
    public void Explode(Vector3 pos, float radius, int dmg, bool hurtPlayer)
    {
        PlayTone(55, 0.7f, 0.6f);
        var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.transform.position = pos;
        ball.transform.localScale = Vector3.one * radius * 1.1f;
        ball.GetComponent<Renderer>().material = Mat(new Color(1f, 0.5f, 0.15f), 2.5f);
        Destroy(ball.GetComponent<Collider>());
        Destroy(ball, 0.28f);
        for (int i = 0; i < 10; i++)
            SpawnSpark(pos + Random.insideUnitSphere * radius * 0.6f, new Color(1f, 0.6f, 0.2f));
        var list = new List<Soldier>(enemies);
        foreach (var e in list)
        {
            if (!e) continue;
            float d = Vector3.Distance(e.transform.position + Vector3.up, pos);
            if (d < radius) e.TakeDamage(Mathf.RoundToInt(dmg * (1f - d / radius * 0.6f)), e.transform.position + Vector3.up, false);
        }
        if (hurtPlayer && cc)
        {
            float d = Vector3.Distance(cc.transform.position + Vector3.up, pos);
            if (d < radius * 0.7f) DamagePlayer(Mathf.RoundToInt(35 * (1f - d / radius)));
        }
    }

    // ---------- update ----------
    void Update()
    {
        if (bannerTimer > 0) bannerTimer -= Time.deltaTime;
        if (damageFlash > 0) damageFlash -= Time.deltaTime;
        if (muzzle)
        {
            var fl = muzzle.GetComponent<Light>();
            if (fl.intensity > 0) fl.intensity = Mathf.Max(0, fl.intensity - Time.deltaTime * 32f);
        }
        if (screen == UiScreen.Menu || screen == UiScreen.Chapters || screen == UiScreen.Missions
            || screen == UiScreen.Modes || screen == UiScreen.Weapons || screen == UiScreen.Settings
            || screen == UiScreen.Briefing)
        {
            // slow menu camera pan
            yaw += Time.deltaTime * 4f;
            if (cc) { cc.transform.rotation = Quaternion.Euler(0, yaw, 0); cam.transform.localRotation = Quaternion.Euler(-2, 0, 0); }
            if (gunRoot) gunRoot.SetActive(false);
            return;
        }
        if (gunRoot) gunRoot.SetActive(true);
        if (screen != UiScreen.Playing) return;

        missionTime += Time.deltaTime;
        if (mode == Mode.TimeAttack && missionTime > timeLimit)
        {
            screen = UiScreen.GameOver;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            Save();
            return;
        }
        // spawning
        if (mode == Mode.Survival && toSpawn > 0 && enemies.Count == 0)
        {
            wave++;
            toSpawn = 4 + wave * 2;
            banner = "WAVE " + wave; bannerTimer = 2.2f;
            hp = Mathf.Min(100, hp + 25);
            grenades = Mathf.Min(3, grenades + 1);
        }
        if (toSpawn > 0 && enemies.Count < MaxAlive())
        {
            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0) { SpawnEnemy(); toSpawn--; spawnTimer = 1.1f; }
        }
        enemiesLeft = toSpawn + enemies.Count;
        HandlePlayer();
    }

    void HandlePlayer()
    {
        HandleTouch();
        // Mouse look (PC + Android emulator): move mouse to aim, click to fire.
        // Skipped while a finger is touching so phones are unaffected.
        if (Input.touchCount == 0)
        {
            Vector3 mp = Input.mousePosition;
            if (lastMouseInit)
            {
                Vector3 d = mp - lastMouse;
                if (d.magnitude < 200f)
                {
                    yaw += d.x * 0.22f * sensitivity;
                    pitch = Mathf.Clamp(pitch - d.y * 0.22f * sensitivity, -80f, 80f);
                }
            }
            lastMouse = mp; lastMouseInit = true;
            if (Input.GetMouseButton(1)) ads = true;
        }
        else lastMouseInit = false;
        // Arrow keys also turn (emulator friendly)
        if (Input.GetKey(KeyCode.LeftArrow)) yaw -= 110f * Time.deltaTime;
        if (Input.GetKey(KeyCode.RightArrow)) yaw += 110f * Time.deltaTime;
        if (Input.GetKey(KeyCode.UpArrow)) pitch = Mathf.Clamp(pitch - 80f * Time.deltaTime, -80f, 80f);
        if (Input.GetKey(KeyCode.DownArrow)) pitch = Mathf.Clamp(pitch + 80f * Time.deltaTime, -80f, 80f);
        cc.transform.rotation = Quaternion.Euler(0, yaw, 0);
        cam.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
        float targetFov = ads ? 72f / weapons[curWeapon].zoom : 72f;
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, Time.deltaTime * 14f);
        Vector3 gunPos = ads ? new Vector3(0, -0.148f, 0.45f) : new Vector3(0.26f, -0.24f, 0.55f);
        gunRoot.transform.localPosition = Vector3.Lerp(gunRoot.transform.localPosition, gunPos, Time.deltaTime * 14f);

        Vector2 move = joyVec;
        if (Input.GetKey(KeyCode.W)) move.y += 1;
        if (Input.GetKey(KeyCode.S)) move.y -= 1;
        if (Input.GetKey(KeyCode.A)) move.x -= 1;
        if (Input.GetKey(KeyCode.D)) move.x += 1;
        move = Vector2.ClampMagnitude(move, 1f);

        bool sprint = Input.GetKey(KeyCode.LeftShift) && move.y > 0.3f && !ads;
        crouching = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
        float speed = ads ? 3.2f : crouching ? 2.8f : sprint ? 9f : 6.2f;
        cc.height = crouching ? 1.25f : 1.8f;
        cc.center = new Vector3(0, cc.height / 2, 0);
        cam.transform.localPosition = new Vector3(0, crouching ? 1.12f : 1.65f, 0);

        if (slideTimer > 0) slideTimer -= Time.deltaTime;
        if (sprint && Input.GetKeyDown(KeyCode.LeftControl)) slideTimer = 0.65f;
        Vector3 dir = cc.transform.TransformDirection(new Vector3(move.x, 0, move.y));
        if (slideTimer > 0) dir = cc.transform.forward * 1.9f;

        if (cc.isGrounded)
        {
            velocity.y = -2f;
            if (Input.GetKeyDown(KeyCode.Space)) velocity.y = 7.6f;
        }
        velocity.y -= 21f * Time.deltaTime;
        cc.Move((dir * speed + velocity) * Time.deltaTime);
        cc.transform.position = new Vector3(
            Mathf.Clamp(cc.transform.position.x, -34.5f, 34.5f),
            cc.transform.position.y,
            Mathf.Clamp(cc.transform.position.z, -34.5f, 34.5f));

        // footsteps
        if (move.magnitude > 0.2f && cc.isGrounded)
        {
            footTimer -= Time.deltaTime * (sprint ? 1.5f : 1f);
            if (footTimer <= 0) { footTimer = 0.42f; PlayTone(90, 0.05f, 0.08f); }
        }

        fireTimer -= Time.deltaTime;
        bool firing = touchFire || (weapons[curWeapon].auto ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0));
        if (firing && fireTimer <= 0 && !reloading) Shoot();
        if (Input.GetKeyDown(KeyCode.R)) StartCoroutine(Reload());
        if (Input.GetKeyDown(KeyCode.G)) ThrowGrenade();
        if (Input.GetKeyDown(KeyCode.Q)) CycleWeapon();
        for (int i = 0; i < 6; i++)
            if (Input.GetKeyDown(KeyCode.Alpha1 + i)) SwitchWeapon(i);
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
        {
            screen = UiScreen.Paused;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }
    }

    // touch zones (fractions of screen): joystick left, fire bottom-right,
    // buttons column right: jump/crouch/grenade/switch/reload/ads
    void HandleTouch()
    {
        touchFire = false;
        float w = Screen.width, h = Screen.height;
        foreach (var t in Input.touches)
        {
            Vector2 pos = t.position;
            float fx = pos.x / w, fy = pos.y / h;
            bool fire = fx > 0.80f && fy < 0.34f;
            if (t.phase == TouchPhase.Began)
            {
                if (fire) touchFire = true;
                else if (fx > 0.80f && fy >= 0.34f && fy < 0.50f) { if (cc.isGrounded) velocity.y = 7.6f; }
                else if (fx > 0.80f && fy >= 0.50f && fy < 0.66f) ThrowGrenade();
                else if (fx > 0.66f && fx <= 0.80f && fy < 0.34f) StartCoroutine(Reload());
                else if (fx > 0.66f && fx <= 0.80f && fy >= 0.34f && fy < 0.50f) CycleWeapon();
                else if (fx > 0.66f && fx <= 0.80f && fy >= 0.50f && fy < 0.66f) ads = !ads;
                else if (fx < 0.42f && joyId == -1) { joyId = t.fingerId; joyStart = pos; }
                else if (lookId == -1) { lookId = t.fingerId; lookLast = pos; }
            }
            else if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
            {
                if (t.fingerId == joyId) joyVec = Vector2.ClampMagnitude((pos - joyStart) / 95f, 1f);
                else if (t.fingerId == lookId)
                {
                    Vector2 d = pos - lookLast; lookLast = pos;
                    yaw += d.x * 0.2f * sensitivity;
                    pitch = Mathf.Clamp(pitch - d.y * 0.2f * sensitivity, -80f, 80f);
                }
                if (fire) touchFire = true;
            }
            else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
            {
                if (t.fingerId == joyId) { joyId = -1; joyVec = Vector2.zero; }
                if (t.fingerId == lookId) lookId = -1;
            }
        }
    }

    // ---------- UI ----------
    GUIStyle Style(float sizeFrac, Color c, TextAnchor a = TextAnchor.MiddleCenter, bool bold = true)
    {
        var s = new GUIStyle(GUI.skin.label)
        {
            fontSize = (int)(Screen.height * sizeFrac),
            fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
            alignment = a
        };
        s.normal.textColor = c;
        return s;
    }
    bool Btn(Rect r, string text, float sizeFrac = 0.038f)
    {
        var s = new GUIStyle(GUI.skin.button)
        { fontSize = (int)(Screen.height * sizeFrac), fontStyle = FontStyle.Bold };
        return GUI.Button(r, text, s);
    }
    void Panel(Rect r, float alpha = 0.78f)
    {
        GUI.color = new Color(0.04f, 0.05f, 0.1f, alpha);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = new Color(1f, 0.55f, 0.15f, 0.9f);
        GUI.DrawTexture(new Rect(r.x, r.y, r.width, 3), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void OnGUI()
    {
        float w = Screen.width, h = Screen.height;
        switch (screen)
        {
            case UiScreen.Menu: DrawMenu(w, h); break;
            case UiScreen.Chapters: DrawChapters(w, h); break;
            case UiScreen.Missions: DrawMissions(w, h); break;
            case UiScreen.Modes: DrawModes(w, h); break;
            case UiScreen.Weapons: DrawWeapons(w, h); break;
            case UiScreen.Settings: DrawSettings(w, h); break;
            case UiScreen.Briefing: DrawBriefing(w, h); break;
            case UiScreen.Playing: DrawHud(w, h); break;
            case UiScreen.Paused: DrawHud(w, h); DrawPause(w, h); break;
            case UiScreen.Complete: DrawComplete(w, h); break;
            case UiScreen.GameOver: DrawGameOver(w, h); break;
        }
    }

    void DrawMenu(float w, float h)
    {
        Panel(new Rect(0, 0, w, h), 0.45f);
        var title = Style(0.11f, new Color(1f, 0.6f, 0.15f));
        GUI.Label(new Rect(0, h * 0.06f, w, h * 0.15f), "SHADOW STRIKE", title);
        GUI.Label(new Rect(0, h * 0.2f, w, h * 0.05f), "3D FPS  •  50 MISSIONS  •  5 CHAPTERS",
            Style(0.028f, new Color(0.85f, 0.9f, 1f)));
        GUI.Label(new Rect(w * 0.02f, h * 0.02f, w * 0.5f, h * 0.05f),
            "LV " + PlayerLevel + "   XP " + xp + "   COINS " + coins,
            Style(0.03f, new Color(1f, 0.85f, 0.3f), TextAnchor.MiddleLeft));
        GUI.Label(new Rect(w * 0.55f, h * 0.02f, w * 0.43f, h * 0.05f),
            "DIFFICULTY: " + DiffNames[difficulty],
            Style(0.03f, new Color(1f, 0.5f, 0.4f), TextAnchor.MiddleRight));

        float bw = w * 0.34f, bx = w * 0.33f, bh = h * 0.095f, y = h * 0.3f, gap = h * 0.115f;
        if (Btn(new Rect(bx, y, bw, bh), "▶  CAMPAIGN")) screen = UiScreen.Chapters;
        if (Btn(new Rect(bx, y + gap, bw, bh), "⚔  GAME MODES")) screen = UiScreen.Modes;
        if (Btn(new Rect(bx, y + gap * 2, bw, bh), "🔫  WEAPONS")) screen = UiScreen.Weapons;
        if (Btn(new Rect(bx, y + gap * 3, bw, bh), "⚙  SETTINGS")) screen = UiScreen.Settings;
        if (Btn(new Rect(bx, y + gap * 4, bw, bh), "DIFFICULTY: " + DiffNames[difficulty]))
        { difficulty = (difficulty + 1) % 4; Save(); }
        GUI.Label(new Rect(0, h * 0.93f, w, h * 0.05f),
            "Missions done " + missionsDone + "   •   Total kills " + totalKills,
            Style(0.026f, new Color(0.75f, 0.8f, 0.9f)));
    }

    void DrawChapters(float w, float h)
    {
        Panel(new Rect(0, 0, w, h), 0.72f);
        GUI.Label(new Rect(0, h * 0.04f, w, h * 0.1f), "CAMPAIGN", Style(0.07f, new Color(1f, 0.6f, 0.15f)));
        for (int c = 0; c < 5; c++)
        {
            int firstMission = c * 10 + 1;
            bool locked = unlockedMission < firstMission;
            int chapterStars = 0;
            for (int m = firstMission; m < firstMission + 10; m++) chapterStars += stars[m];
            string label = (locked ? "🔒 " : "") + "CHAPTER " + (c + 1) + ": " + ChapterNames[c]
                         + "   ★ " + chapterStars + "/30";
            if (Btn(new Rect(w * 0.22f, h * (0.18f + c * 0.13f), w * 0.56f, h * 0.105f), label, 0.034f) && !locked)
            { selChapter = c; screen = UiScreen.Missions; }
        }
        if (Btn(new Rect(w * 0.03f, h * 0.88f, w * 0.16f, h * 0.09f), "← BACK")) screen = UiScreen.Menu;
    }

    void DrawMissions(float w, float h)
    {
        Panel(new Rect(0, 0, w, h), 0.72f);
        GUI.Label(new Rect(0, h * 0.04f, w, h * 0.1f),
            "CHAPTER " + (selChapter + 1) + ": " + ChapterNames[selChapter],
            Style(0.055f, new Color(1f, 0.6f, 0.15f)));
        for (int i = 0; i < 10; i++)
        {
            int m = selChapter * 10 + i + 1;
            bool locked = m > unlockedMission;
            float x = w * (0.07f + (i % 5) * 0.178f);
            float y = h * (0.24f + (i / 5) * 0.26f);
            string label = locked ? "🔒\n" + m : m + "\n" + new string('★', stars[m]) + new string('☆', 3 - stars[m]);
            if (Btn(new Rect(x, y, w * 0.155f, h * 0.2f), label, 0.04f) && !locked)
            { selMission = m; mode = Mode.Campaign; screen = UiScreen.Briefing; }
        }
        if (Btn(new Rect(w * 0.03f, h * 0.88f, w * 0.16f, h * 0.09f), "← BACK")) screen = UiScreen.Chapters;
    }

    void DrawModes(float w, float h)
    {
        Panel(new Rect(0, 0, w, h), 0.72f);
        GUI.Label(new Rect(0, h * 0.04f, w, h * 0.1f), "GAME MODES", Style(0.07f, new Color(1f, 0.6f, 0.15f)));
        string[] names = { "SURVIVAL — endless waves", "TIME ATTACK — beat the clock",
            "SNIPER CHALLENGE — long-range targets", "BOSS BATTLE — defeat the boss",
            "TRAINING — practice range" };
        Mode[] modes = { Mode.Survival, Mode.TimeAttack, Mode.Sniper, Mode.Boss, Mode.Training };
        for (int i = 0; i < 5; i++)
            if (Btn(new Rect(w * 0.24f, h * (0.18f + i * 0.13f), w * 0.52f, h * 0.105f), names[i], 0.032f))
            { mode = modes[i]; screen = UiScreen.Briefing; }
        if (Btn(new Rect(w * 0.03f, h * 0.88f, w * 0.16f, h * 0.09f), "← BACK")) screen = UiScreen.Menu;
    }

    void DrawWeapons(float w, float h)
    {
        Panel(new Rect(0, 0, w, h), 0.78f);
        GUI.Label(new Rect(0, h * 0.03f, w, h * 0.09f), "WEAPONS", Style(0.065f, new Color(1f, 0.6f, 0.15f)));
        GUI.Label(new Rect(w * 0.6f, h * 0.04f, w * 0.37f, h * 0.06f), "COINS " + coins,
            Style(0.034f, new Color(1f, 0.85f, 0.3f), TextAnchor.MiddleRight));
        for (int i = 0; i < 6; i++)
        {
            float y = h * (0.15f + i * 0.125f);
            var wp = weapons[i];
            bool un = WeaponUnlocked(i);
            string info = wp.name + "  DMG " + WeaponDamage(i) + "  MAG " + wp.mag
                        + "  LV " + (weaponLevel[i] + 1) + (curWeapon == i ? "  [EQUIPPED]" : "");
            GUI.Label(new Rect(w * 0.05f, y, w * 0.55f, h * 0.09f), info,
                Style(0.03f, un ? Color.white : new Color(0.55f, 0.55f, 0.6f), TextAnchor.MiddleLeft));
            if (!un)
            {
                if (Btn(new Rect(w * 0.64f, y, w * 0.3f, h * 0.09f), "UNLOCK " + wp.unlockCost + " 🪙", 0.03f)
                    && coins >= wp.unlockCost)
                {
                    coins -= wp.unlockCost;
                    PlayerPrefs.SetInt("ss_wun" + i, 1);
                    curWeapon = i; BuildGunModel(); Save();
                }
            }
            else
            {
                if (Btn(new Rect(w * 0.64f, y, w * 0.14f, h * 0.09f), "EQUIP", 0.03f))
                { curWeapon = i; BuildGunModel(); }
                int upCost = 300 + weaponLevel[i] * 250;
                if (Btn(new Rect(w * 0.8f, y, w * 0.16f, h * 0.09f), "UP " + upCost + "🪙", 0.03f)
                    && coins >= upCost && weaponLevel[i] < 10)
                { coins -= upCost; weaponLevel[i]++; Save(); }
            }
        }
        if (Btn(new Rect(w * 0.03f, h * 0.9f, w * 0.16f, h * 0.08f), "← BACK")) screen = UiScreen.Menu;
    }

    void DrawSettings(float w, float h)
    {
        Panel(new Rect(0, 0, w, h), 0.78f);
        GUI.Label(new Rect(0, h * 0.04f, w, h * 0.1f), "SETTINGS", Style(0.065f, new Color(1f, 0.6f, 0.15f)));
        float x = w * 0.3f, sw = w * 0.4f;
        GUI.Label(new Rect(x, h * 0.2f, sw, h * 0.06f), "Sensitivity " + sensitivity.ToString("0.0"), Style(0.032f, Color.white));
        sensitivity = GUI.HorizontalSlider(new Rect(x, h * 0.27f, sw, h * 0.05f), sensitivity, 0.3f, 2.5f);
        GUI.Label(new Rect(x, h * 0.34f, sw, h * 0.06f), "Music volume", Style(0.032f, Color.white));
        musicVol = GUI.HorizontalSlider(new Rect(x, h * 0.41f, sw, h * 0.05f), musicVol, 0f, 1f);
        if (musicSrc) musicSrc.volume = musicVol * 0.35f;
        GUI.Label(new Rect(x, h * 0.48f, sw, h * 0.06f), "Sound effects volume", Style(0.032f, Color.white));
        sfxVol = GUI.HorizontalSlider(new Rect(x, h * 0.55f, sw, h * 0.05f), sfxVol, 0f, 1f);
        string[] q = { "LOW", "MEDIUM", "HIGH", "ULTRA" };
        if (Btn(new Rect(x, h * 0.64f, sw, h * 0.1f), "GRAPHICS: " + q[quality]))
        { quality = (quality + 1) % 4; ApplyQuality(); }
        if (Btn(new Rect(x, h * 0.78f, sw, h * 0.1f), "DIFFICULTY: " + DiffNames[difficulty]))
            difficulty = (difficulty + 1) % 4;
        if (Btn(new Rect(w * 0.03f, h * 0.88f, w * 0.16f, h * 0.09f), "← BACK")) { Save(); screen = UiScreen.Menu; }
    }

    void DrawBriefing(float w, float h)
    {
        Panel(new Rect(0, 0, w, h), 0.72f);
        Panel(new Rect(w * 0.18f, h * 0.12f, w * 0.64f, h * 0.76f), 0.88f);
        string title = mode == Mode.Campaign
            ? "MISSION " + selMission + " — " + ChapterNames[(selMission - 1) / 10]
            : mode.ToString().ToUpper();
        GUI.Label(new Rect(w * 0.2f, h * 0.16f, w * 0.6f, h * 0.1f), title, Style(0.05f, new Color(1f, 0.6f, 0.15f)));
        string obj = mode == Mode.Campaign ? Objectives[(selMission - 1) % Objectives.Length]
            : mode == Mode.Survival ? "Survive endless enemy waves"
            : mode == Mode.TimeAttack ? "Eliminate all hostiles in 2:00"
            : mode == Mode.Sniper ? "Eliminate 8 designated targets"
            : mode == Mode.Boss ? "Defeat the BOSS and his guards"
            : "Practice your aim on training bots";
        GUI.Label(new Rect(w * 0.22f, h * 0.3f, w * 0.56f, h * 0.14f),
            "OBJECTIVE\n" + obj, Style(0.034f, Color.white));
        int enemyCount = mode == Mode.Campaign ? 5 + selMission : mode == Mode.Survival ? 0 : 14;
        GUI.Label(new Rect(w * 0.22f, h * 0.46f, w * 0.56f, h * 0.12f),
            (mode == Mode.Survival ? "Endless waves" : "Hostiles: " + enemyCount)
            + "\nDifficulty: " + DiffNames[difficulty] + "   Weapon: " + weapons[curWeapon].name,
            Style(0.03f, new Color(0.85f, 0.9f, 1f)));
        var deployRect = new Rect(w * 0.36f, h * 0.64f, w * 0.28f, h * 0.13f);
        bool deployTapped = Btn(deployRect, "▶  DEPLOY", 0.045f);
        // touch fallback: some devices drop OnGUI button taps
        foreach (var t in Input.touches)
            if (t.phase == TouchPhase.Ended)
            {
                var tp = new Vector2(t.position.x, h - t.position.y);
                if (deployRect.Contains(tp)) deployTapped = true;
            }
        if (deployTapped)
        {
            try { StartMission(); }
            catch (System.Exception ex) { lastError = ex.GetType().Name + ": " + ex.Message; Debug.LogException(ex); }
        }
        if (lastError.Length > 0)
            GUI.Label(new Rect(w * 0.1f, h * 0.82f, w * 0.8f, h * 0.1f), lastError, Style(0.026f, Color.red));
        if (Btn(new Rect(w * 0.22f, h * 0.64f, w * 0.12f, h * 0.13f), "←", 0.045f))
            screen = mode == Mode.Campaign ? UiScreen.Missions : UiScreen.Modes;
    }

    void DrawHud(float w, float h)
    {
        if (damageFlash > 0)
        {
            GUI.color = new Color(1f, 0.1f, 0.15f, damageFlash * 0.85f);
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        if (hp <= 30 && screen == UiScreen.Playing)
        {
            GUI.color = new Color(1f, 0f, 0f, 0.12f + 0.08f * Mathf.Sin(Time.time * 6f));
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        // crosshair / scope
        if (ads && curWeapon == 4)
        {
            GUI.color = new Color(0, 0, 0, 0.92f);
            GUI.DrawTexture(new Rect(0, 0, w * 0.28f, h), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(w * 0.72f, 0, w * 0.28f, h), Texture2D.whiteTexture);
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(w / 2 - 1, 0, 2, h), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, h / 2 - 1, w, 2), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        else
        {
            GUI.color = new Color(1f, 0.6f, 0.15f);
            float gap = ads ? 4 : 9;
            GUI.DrawTexture(new Rect(w / 2 - 2, h / 2 - gap - 11, 4, 11), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(w / 2 - 2, h / 2 + gap, 4, 11), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(w / 2 - gap - 11, h / 2 - 2, 11, 4), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(w / 2 + gap, h / 2 - 2, 11, 4), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        // top bar: objective + score
        GUI.Label(new Rect(w * 0.22f, h * 0.015f, w * 0.56f, h * 0.05f),
            objectiveText + "   •   Hostiles left: " + enemiesLeft,
            Style(0.027f, Color.white));
        string timer = mode == Mode.TimeAttack
            ? "⏱ " + Mathf.Max(0, timeLimit - missionTime).ToString("0") + "s"
            : "⏱ " + ((int)missionTime / 60) + ":" + ((int)missionTime % 60).ToString("00");
        GUI.Label(new Rect(w * 0.22f, h * 0.065f, w * 0.56f, h * 0.05f),
            "SCORE " + score + "   KILLS " + kills + "   " + timer
            + (mode == Mode.Survival ? "   WAVE " + wave : ""),
            Style(0.027f, new Color(1f, 0.85f, 0.4f)));
        if (bannerTimer > 0)
            GUI.Label(new Rect(0, h * 0.26f, w, h * 0.14f), banner,
                Style(0.085f, new Color(1f, 0.6f, 0.15f)));

        // minimap
        float ms = h * 0.24f, mx = w - ms - w * 0.015f, my = h * 0.015f;
        GUI.color = new Color(0.02f, 0.06f, 0.04f, 0.75f);
        GUI.DrawTexture(new Rect(mx, my, ms, ms), Texture2D.whiteTexture);
        GUI.color = new Color(0.3f, 1f, 0.5f, 0.9f);
        GUI.DrawTexture(new Rect(mx + ms / 2 - 3, my + ms / 2 - 3, 6, 6), Texture2D.whiteTexture);
        foreach (var e in enemies)
        {
            if (!e || !cc) continue;
            Vector3 rel = e.transform.position - cc.transform.position;
            float rx = Mathf.Clamp(rel.x / 45f, -0.48f, 0.48f);
            float rz = Mathf.Clamp(rel.z / 45f, -0.48f, 0.48f);
            GUI.color = e.cls == 6 ? new Color(1f, 0.2f, 0.9f) : new Color(1f, 0.3f, 0.25f);
            float dot = e.cls == 6 ? 9 : 6;
            GUI.DrawTexture(new Rect(mx + ms * (0.5f + rx) - dot / 2, my + ms * (0.5f - rz) - dot / 2, dot, dot),
                Texture2D.whiteTexture);
        }
        GUI.color = Color.white;

        // health + armor
        float bw = w * 0.24f;
        GUI.Label(new Rect(w * 0.025f, h * 0.82f, bw, h * 0.045f), "HP " + hp + "   🛡 " + armor,
            Style(0.03f, Color.white, TextAnchor.MiddleLeft));
        GUI.color = new Color(0, 0, 0, 0.6f);
        GUI.DrawTexture(new Rect(w * 0.025f, h * 0.875f, bw, h * 0.03f), Texture2D.whiteTexture);
        GUI.color = hp > 35 ? new Color(0.25f, 0.95f, 0.45f) : new Color(1f, 0.25f, 0.3f);
        GUI.DrawTexture(new Rect(w * 0.025f, h * 0.875f, bw * hp / 100f, h * 0.03f), Texture2D.whiteTexture);
        GUI.color = new Color(0, 0, 0, 0.6f);
        GUI.DrawTexture(new Rect(w * 0.025f, h * 0.915f, bw, h * 0.022f), Texture2D.whiteTexture);
        GUI.color = new Color(0.35f, 0.7f, 1f);
        GUI.DrawTexture(new Rect(w * 0.025f, h * 0.915f, bw * armor / 50f, h * 0.022f), Texture2D.whiteTexture);
        GUI.color = Color.white;

        // weapon + ammo
        GUI.Label(new Rect(w * 0.62f, h * 0.8f, w * 0.36f, h * 0.05f), weapons[curWeapon].name,
            Style(0.028f, weapons[curWeapon].glow, TextAnchor.MiddleRight));
        GUI.Label(new Rect(w * 0.62f, h * 0.85f, w * 0.36f, h * 0.09f),
            reloading ? "RELOADING..." : ammoInMag[curWeapon] + " / ∞   💣" + grenades,
            Style(0.05f, Color.white, TextAnchor.MiddleRight));

        // pause button
        if (screen == UiScreen.Playing && Btn(new Rect(w * 0.015f, h * 0.015f, h * 0.09f, h * 0.09f), "⏸", 0.04f))
        {
            screen = UiScreen.Paused;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }

        // touch controls visuals
        if ((Application.isMobilePlatform || Input.touchCount > 0) && screen == UiScreen.Playing)
        {
            GUI.color = new Color(1f, 1f, 1f, 0.14f);
            GUI.DrawTexture(new Rect(w * 0.045f, h * 0.58f, h * 0.34f, h * 0.34f), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.35f, 0.2f, 0.4f);
            GUI.DrawTexture(new Rect(w * 0.825f, h * 0.6f, h * 0.32f, h * 0.32f), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 1f, 1f, 0.2f);
            GUI.DrawTexture(new Rect(w * 0.825f, h * 0.42f, h * 0.15f, h * 0.15f), Texture2D.whiteTexture); // jump
            GUI.DrawTexture(new Rect(w * 0.825f, h * 0.25f, h * 0.15f, h * 0.15f), Texture2D.whiteTexture); // grenade
            GUI.DrawTexture(new Rect(w * 0.685f, h * 0.6f, h * 0.15f, h * 0.15f), Texture2D.whiteTexture);  // reload
            GUI.DrawTexture(new Rect(w * 0.685f, h * 0.42f, h * 0.15f, h * 0.15f), Texture2D.whiteTexture); // switch
            GUI.DrawTexture(new Rect(w * 0.685f, h * 0.25f, h * 0.15f, h * 0.15f), Texture2D.whiteTexture); // ads
            GUI.color = Color.white;
            var ts = Style(0.026f, Color.white);
            GUI.Label(new Rect(w * 0.825f, h * 0.7f, h * 0.32f, h * 0.08f), "FIRE", ts);
            GUI.Label(new Rect(w * 0.825f, h * 0.455f, h * 0.15f, h * 0.08f), "JUMP", ts);
            GUI.Label(new Rect(w * 0.825f, h * 0.285f, h * 0.15f, h * 0.08f), "💣", ts);
            GUI.Label(new Rect(w * 0.685f, h * 0.635f, h * 0.15f, h * 0.08f), "RELOAD", ts);
            GUI.Label(new Rect(w * 0.685f, h * 0.455f, h * 0.15f, h * 0.08f), "SWAP", ts);
            GUI.Label(new Rect(w * 0.685f, h * 0.285f, h * 0.15f, h * 0.08f), "ADS", ts);
        }
    }

    void DrawPause(float w, float h)
    {
        Panel(new Rect(w * 0.32f, h * 0.18f, w * 0.36f, h * 0.64f), 0.9f);
        GUI.Label(new Rect(w * 0.32f, h * 0.22f, w * 0.36f, h * 0.1f), "PAUSED",
            Style(0.06f, new Color(1f, 0.6f, 0.15f)));
        if (Btn(new Rect(w * 0.38f, h * 0.36f, w * 0.24f, h * 0.1f), "RESUME"))
        {
            screen = UiScreen.Playing;
            if (!Application.isMobilePlatform) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        }
        if (Btn(new Rect(w * 0.38f, h * 0.5f, w * 0.24f, h * 0.1f), "RESTART")) StartMission();
        if (Btn(new Rect(w * 0.38f, h * 0.64f, w * 0.24f, h * 0.1f), "MAIN MENU"))
        { Save(); screen = UiScreen.Menu; BuildMenuBackdrop(); }
    }

    void DrawComplete(float w, float h)
    {
        Panel(new Rect(0, 0, w, h), 0.7f);
        GUI.Label(new Rect(0, h * 0.12f, w, h * 0.13f), "MISSION COMPLETE!",
            Style(0.075f, new Color(0.4f, 1f, 0.55f)));
        if (mode == Mode.Campaign)
            GUI.Label(new Rect(0, h * 0.27f, w, h * 0.1f),
                new string('★', stars[selMission]) + new string('☆', 3 - stars[selMission]),
                Style(0.08f, new Color(1f, 0.85f, 0.25f)));
        GUI.Label(new Rect(0, h * 0.4f, w, h * 0.16f),
            "Score " + score + "   •   Kills " + kills + "   •   Time " + missionTime.ToString("0") + "s\n"
            + "+" + lastReward + " coins   •   +" + lastXp + " XP",
            Style(0.036f, Color.white));
        if (mode == Mode.Campaign && selMission < 50)
        {
            if (Btn(new Rect(w * 0.36f, h * 0.62f, w * 0.28f, h * 0.12f), "NEXT MISSION ▶", 0.04f))
            { selMission++; screen = UiScreen.Briefing; }
        }
        else if (Btn(new Rect(w * 0.36f, h * 0.62f, w * 0.28f, h * 0.12f), "PLAY AGAIN", 0.04f))
            StartMission();
        if (Btn(new Rect(w * 0.36f, h * 0.78f, w * 0.28f, h * 0.1f), "MAIN MENU"))
        { screen = UiScreen.Menu; BuildMenuBackdrop(); }
    }

    void DrawGameOver(float w, float h)
    {
        Panel(new Rect(0, 0, w, h), 0.75f);
        GUI.Label(new Rect(0, h * 0.14f, w, h * 0.14f), "K.I.A.",
            Style(0.1f, new Color(1f, 0.3f, 0.35f)));
        GUI.Label(new Rect(0, h * 0.32f, w, h * 0.14f),
            "Score " + score + "   •   Kills " + kills
            + (mode == Mode.Survival ? "   •   Wave " + wave : "")
            + "\nDifficulty: " + DiffNames[difficulty],
            Style(0.036f, Color.white));
        if (Btn(new Rect(w * 0.36f, h * 0.55f, w * 0.28f, h * 0.12f), "RETRY", 0.042f))
            StartMission();
        if (Btn(new Rect(w * 0.36f, h * 0.71f, w * 0.28f, h * 0.1f), "MAIN MENU"))
        { screen = UiScreen.Menu; BuildMenuBackdrop(); }
    }
}

// Enemy soldier AI. Classes: 0 Basic, 1 Assault, 2 Sniper, 3 Heavy,
// 4 Commander, 5 Elite, 6 Boss.
public class Soldier : MonoBehaviour
{
    public int cls;
    ShadowStrike game;
    int hp, maxHp;
    float speed, shootTimer, strafeTimer, strafeDir, flashTimer, grenadeTimer;
    Transform player;
    GameObject hpBar, gunTip;
    Renderer bodyRend;
    Color bodyColor;
    float preferredRange, accuracy, damage;
    Vector3 coverPoint;
    bool hasCover;

    static readonly string[] ClassNames = { "Soldier", "Assault", "Sniper", "Heavy Gunner", "Commander", "Elite", "BOSS" };

    public void Init(ShadowStrike g, int c, float diffHp, int missionScale)
    {
        game = g; cls = c;
        player = GameObject.Find("Player").transform;
        float scale = cls == 6 ? 1.7f : cls == 3 ? 1.25f : 1f;
        int baseHp = new[] { 60, 85, 55, 240, 160, 190, 1500 }[cls];
        hp = maxHp = Mathf.RoundToInt((baseHp + missionScale * 4) * diffHp);
        speed = new[] { 2.7f, 3.6f, 2.2f, 1.9f, 3.1f, 4.1f, 2.3f }[cls];
        preferredRange = new[] { 13f, 9f, 30f, 12f, 15f, 11f, 14f }[cls];
        float diffAcc = new[] { 0.55f, 1f, 1.45f, 1.9f }[game.difficulty];
        accuracy = new[] { 0.30f, 0.38f, 0.62f, 0.34f, 0.48f, 0.58f, 0.5f }[cls] * diffAcc;
        damage = new[] { 6f, 8f, 22f, 7f, 11f, 13f, 16f }[cls]
               * new[] { 0.6f, 1f, 1.4f, 1.9f }[game.difficulty];
        shootTimer = Random.Range(0.8f, 1.8f);
        grenadeTimer = Random.Range(5f, 9f);
        bodyColor = new[]
        {
            new Color(0.32f,0.36f,0.28f), new Color(0.55f,0.3f,0.15f),
            new Color(0.2f,0.25f,0.4f),   new Color(0.25f,0.22f,0.28f),
            new Color(0.45f,0.15f,0.5f),  new Color(0.1f,0.1f,0.14f),
            new Color(0.5f,0.08f,0.12f)
        }[cls];

        // legs
        foreach (float x in new[] { -0.18f, 0.18f })
            game.Box("Leg", new Vector3(x * scale, 0.45f * scale, 0),
                new Vector3(0.26f, 0.9f, 0.3f) * scale, bodyColor * 0.7f, 0, transform);
        // torso
        var torso = game.Box("Torso", new Vector3(0, 1.25f * scale, 0),
            new Vector3(0.72f, 0.85f, 0.42f) * scale, bodyColor, 0, transform);
        bodyRend = torso.GetComponent<Renderer>();
        // vest glow stripe
        game.Box("Vest", new Vector3(0, 1.35f * scale, 0.23f * scale),
            new Vector3(0.5f, 0.4f, 0.06f) * scale,
            cls == 6 ? new Color(1f,0.2f,0.9f) : new Color(1f,0.55f,0.15f), 1.6f, transform, false);
        // arms + gun
        game.Box("ArmL", new Vector3(-0.45f * scale, 1.3f * scale, 0.15f),
            new Vector3(0.2f, 0.65f, 0.24f) * scale, bodyColor * 0.85f, 0, transform);
        game.Box("ArmR", new Vector3(0.45f * scale, 1.3f * scale, 0.15f),
            new Vector3(0.2f, 0.65f, 0.24f) * scale, bodyColor * 0.85f, 0, transform);
        float gunLen = cls == 2 ? 1.1f : cls == 3 ? 0.95f : 0.7f;
        game.Box("Gun", new Vector3(0.3f * scale, 1.42f * scale, 0.45f),
            new Vector3(0.09f, 0.13f, gunLen) * scale, new Color(0.08f,0.08f,0.1f), 0, transform, false);
        gunTip = new GameObject("Tip");
        gunTip.transform.SetParent(transform, false);
        gunTip.transform.localPosition = new Vector3(0.3f * scale, 1.45f * scale, 0.45f + gunLen / 2);
        // head (headshot collider named Head)
        var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Head";
        head.transform.SetParent(transform, false);
        head.transform.localPosition = new Vector3(0, 1.95f * scale, 0);
        head.transform.localScale = Vector3.one * 0.52f * scale;
        head.GetComponent<Renderer>().material = game.Mat(new Color(0.78f, 0.6f, 0.45f));
        // helmet
        var helmet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        helmet.transform.SetParent(transform, false);
        helmet.transform.localPosition = new Vector3(0, 2.06f * scale, -0.03f);
        helmet.transform.localScale = new Vector3(0.58f, 0.42f, 0.58f) * scale;
        helmet.GetComponent<Renderer>().material = game.Mat(bodyColor * 0.8f, cls >= 5 ? 0.5f : 0f);
        Destroy(helmet.GetComponent<Collider>());
        // glowing visor
        game.Box("Visor", new Vector3(0, 1.97f * scale, 0.24f * scale),
            new Vector3(0.36f, 0.09f, 0.05f) * scale,
            cls >= 5 ? new Color(1f,0.15f,0.3f) : new Color(1f,0.6f,0.15f), 2.4f, transform, false);
        // hp bar
        hpBar = game.Box("HpBar", new Vector3(0, 2.5f * scale, 0),
            new Vector3(1.15f * scale, 0.13f, 0.05f), new Color(0.25f,0.95f,0.45f), 1.4f, transform, false);
        if (cls == 6) game.bannerTimer = 2.4f;
    }

    public void TakeDamage(int dmg, Vector3 at, bool headshot)
    {
        hp -= dmg;
        flashTimer = 0.08f;
        game.SpawnSpark(at, headshot ? new Color(1f, 0.85f, 0.3f) : new Color(0.9f, 0.25f, 0.25f));
        float frac = Mathf.Max(0, hp) / (float)maxHp;
        hpBar.transform.localScale = new Vector3(1.15f * (cls == 6 ? 1.7f : cls == 3 ? 1.25f : 1f) * frac, 0.13f, 0.05f);
        hpBar.GetComponent<Renderer>().material = game.Mat(
            frac > 0.4f ? new Color(0.25f,0.95f,0.45f) : new Color(1f,0.3f,0.25f), 1.4f);
        if (hp <= 0)
        {
            game.OnKill(this);
            for (int i = 0; i < 8; i++)
                game.SpawnSpark(transform.position + Vector3.up * Random.Range(0.3f, 2f)
                    + Random.insideUnitSphere * 0.6f, new Color(1f, 0.55f, 0.2f));
            if (cls == 6) game.Explode(transform.position + Vector3.up, 6f, 0, false);
            // drop: health/ammo pickup chance
            if (Random.value < 0.3f) DropPickup();
            Destroy(gameObject);
        }
    }

    void DropPickup()
    {
        bool health = Random.value < 0.6f;
        var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
        p.name = health ? "PickupHealth" : "PickupArmor";
        p.transform.position = transform.position + Vector3.up * 0.7f;
        p.transform.localScale = Vector3.one * 0.55f;
        p.GetComponent<Renderer>().material = game.Mat(
            health ? new Color(0.25f,0.95f,0.45f) : new Color(0.35f,0.7f,1f), 2f);
        p.AddComponent<Pickup>().Init(game, health);
    }

    bool HasLineOfSight(Vector3 target)
    {
        Vector3 from = transform.position + Vector3.up * 1.6f;
        Vector3 dir = target - from;
        if (Physics.Raycast(from, dir.normalized, out RaycastHit hit, dir.magnitude))
            return hit.collider.GetComponentInParent<Soldier>() == null
                && hit.transform.root.name == "Player";
        return true;
    }

    void Update()
    {
        if (!player || game.screen != ShadowStrike.UiScreen.Playing) return;
        if (flashTimer > 0)
        {
            flashTimer -= Time.deltaTime;
            bodyRend.material.color = flashTimer > 0 ? Color.white : bodyColor;
        }
        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0;
        float dist = toPlayer.magnitude;
        Vector3 playerChest = player.position + Vector3.up * 1.4f;
        bool los = HasLineOfSight(playerChest);

        if (dist > 0.5f)
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(toPlayer), Time.deltaTime * 5f);
        hpBar.transform.rotation = Camera.main.transform.rotation;

        // movement: approach to preferred range, strafe, seek cover when hurt
        strafeTimer -= Time.deltaTime;
        if (strafeTimer <= 0) { strafeTimer = Random.Range(1.2f, 2.6f); strafeDir = Random.value < 0.5f ? -1 : 1; }
        Vector3 move = Vector3.zero;
        if (hp < maxHp * 0.3f && cls != 6 && Random.value < 0.01f && !hasCover)
        {
            coverPoint = transform.position - toPlayer.normalized * 6f
                       + transform.right * Random.Range(-6f, 6f);
            hasCover = true;
        }
        if (hasCover)
        {
            Vector3 toCover = coverPoint - transform.position; toCover.y = 0;
            if (toCover.magnitude < 1f) hasCover = false;
            else move = toCover.normalized;
        }
        else if (dist > preferredRange + 2f || !los) move = toPlayer.normalized;
        else if (dist < preferredRange - 3f && cls != 1) move = -toPlayer.normalized * 0.7f;
        if (los && dist < preferredRange + 4f)
            move += transform.right * strafeDir * (cls == 5 ? 0.85f : 0.45f);
        if (move.magnitude > 0.05f)
            transform.position += move.normalized * speed * Time.deltaTime;
        transform.position = new Vector3(
            Mathf.Clamp(transform.position.x, -34f, 34f), 0,
            Mathf.Clamp(transform.position.z, -34f, 34f));

        // shooting
        shootTimer -= Time.deltaTime;
        if (los && dist < preferredRange + 22f && shootTimer <= 0)
        {
            shootTimer = cls == 2 ? Random.Range(2.2f, 3.2f)
                       : cls == 3 ? Random.Range(0.5f, 0.9f)
                       : Random.Range(0.9f, 1.7f);
            int burst = cls == 3 ? 5 : cls == 1 || cls == 5 ? 3 : 1;
            StartCoroutine(Burst(burst));
        }
        // grenades (assault/commander/elite/boss)
        grenadeTimer -= Time.deltaTime;
        if ((cls == 1 || cls == 4 || cls == 5 || cls == 6) && los && dist > 8f && dist < 26f && grenadeTimer <= 0)
        {
            grenadeTimer = Random.Range(6f, 11f);
            ThrowGrenadeAt(player.position);
        }
        // melee if very close
        if (dist < 1.9f && shootTimer <= 0)
        {
            shootTimer = 0.9f;
            game.DamagePlayer(Mathf.RoundToInt(damage * 1.4f));
        }
    }

    IEnumerator Burst(int shots)
    {
        for (int i = 0; i < shots; i++)
        {
            if (!player || game.screen != ShadowStrike.UiScreen.Playing) yield break;
            game.PlayTone(cls == 2 ? 350 : 650, 0.07f, 0.14f);
            Vector3 target = player.position + Vector3.up * 1.4f;
            bool hitPlayer = Random.value < accuracy;
            Vector3 end = hitPlayer ? target
                : target + Random.insideUnitSphere * (2.2f - accuracy);
            StartCoroutine(EnemyTracer(gunTip.transform.position, end));
            game.SpawnSpark(end, new Color(1f, 0.7f, 0.3f));
            if (hitPlayer) game.DamagePlayer(Mathf.RoundToInt(damage * Random.Range(0.7f, 1.3f)));
            yield return new WaitForSeconds(0.11f);
        }
    }

    IEnumerator EnemyTracer(Vector3 from, Vector3 to)
    {
        var go = new GameObject("ETracer");
        var lr = go.AddComponent<LineRenderer>();
        lr.positionCount = 2;
        lr.SetPosition(0, from); lr.SetPosition(1, to);
        lr.startWidth = 0.03f; lr.endWidth = 0.01f;
        lr.material = game.Mat(new Color(1f, 0.35f, 0.25f), 2.5f);
        yield return new WaitForSeconds(0.06f);
        Destroy(go);
    }

    void ThrowGrenadeAt(Vector3 target)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        g.transform.position = transform.position + Vector3.up * 1.8f;
        g.transform.localScale = Vector3.one * 0.22f;
        g.GetComponent<Renderer>().material = game.Mat(new Color(0.4f, 0.2f, 0.15f), 0.5f);
        var rb = g.AddComponent<Rigidbody>();
        Vector3 dir = target - g.transform.position;
        rb.linearVelocity = dir.normalized * 13f + Vector3.up * 5f;
        StartCoroutine(ExplodeLater(g));
    }
    IEnumerator ExplodeLater(GameObject g)
    {
        yield return new WaitForSeconds(1.7f);
        if (!g) yield break;
        Vector3 pos = g.transform.position;
        Destroy(g);
        game.Explode(pos, 6f, 0, true);
    }
}

public class Pickup : MonoBehaviour
{
    ShadowStrike game; bool health; float t;
    public void Init(ShadowStrike g, bool h) { game = g; health = h; }
    void Update()
    {
        t += Time.deltaTime;
        transform.Rotate(0, 160f * Time.deltaTime, 0);
        transform.position += Vector3.up * Mathf.Sin(t * 4f) * 0.35f * Time.deltaTime;
        var player = GameObject.Find("Player");
        if (player && Vector3.Distance(player.transform.position + Vector3.up, transform.position) < 1.8f)
        {
            if (health) game.hp = Mathf.Min(100, game.hp + 35);
            else game.armor = Mathf.Min(50, game.armor + 35);
            game.PlayTone(700, 0.15f, 0.3f);
            Destroy(gameObject);
        }
        if (t > 20f) Destroy(gameObject);
    }
}
