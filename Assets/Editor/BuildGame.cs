using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;

public static class BuildGame
{
    public static void BuildAndroid()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var go = new GameObject("ShadowStrike");
        go.AddComponent<ShadowStrike>();
        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) };

        // Force-include shaders used via Shader.Find at runtime (else stripped -> null)
        var gs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
        var arr = gs.FindProperty("m_AlwaysIncludedShaders");
        string[] shaderNames = { "Standard", "Unlit/Color", "Sprites/Default" };
        foreach (var n in shaderNames)
        {
            var sh = Shader.Find(n);
            if (sh == null) continue;
            bool exists = false;
            for (int i = 0; i < arr.arraySize; i++)
                if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) exists = true;
            if (!exists)
            {
                arr.InsertArrayElementAtIndex(arr.arraySize);
                arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh;
            }
        }
        gs.ApplyModifiedProperties();

        PlayerSettings.companyName = "Moreh";
        PlayerSettings.productName = "Shadow Strike";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.example.shadowstrike");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

        string desktop = System.Environment.GetFolderPath(System.Environment.SpecialFolder.Desktop);
        string outPath = desktop + "\\shadow-strike.apk";
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = outPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(opts);
        Debug.Log("BUILD_RESULT: " + report.summary.result + " size=" + report.summary.totalSize
                  + " errors=" + report.summary.totalErrors + " path=" + outPath);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }
}
