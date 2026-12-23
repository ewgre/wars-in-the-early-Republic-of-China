using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Blender 模型匯入設定。</summary>
public class ModelImport : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetPath.Contains("/Resources/Models/")) return;
        var m = (ModelImporter)assetImporter;
        m.isReadable = true; m.animationType = ModelImporterAnimationType.None; m.importAnimation = false; m.materialImportMode = ModelImporterMaterialImportMode.None;
        m.preserveHierarchy = true; m.importBlendShapes = false; m.importCameras = m.importLights = false; m.globalScale = 1; m.useFileScale = true;
    }
}

public static class Build
{
    const string Scene = "Assets/Main.unity";

    [MenuItem("民國亂世/建立場景與設定")]
    public static void Setup()
    {
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.productName = "民國亂世"; PlayerSettings.companyName = "Ting";
        PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080; PlayerSettings.resizableWindow = true;
        if (!File.Exists(Scene)) { var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene); EditorSceneManager.SaveScene(s, Scene); }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        AssetDatabase.SaveAssets();
    }

    [MenuItem("民國亂世/輸出 Windows 遊戲")]
    public static void Windows()
    {
        Setup();
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, locationPathName = (System.Environment.GetEnvironmentVariable("MINGUO_OUT") ?? "../Build") + "/MinguoRider.exe", target = BuildTarget.StandaloneWindows64 });
        Debug.Log("BUILD " + r.summary.result + " errors=" + r.summary.totalErrors);
        if (Application.isBatchMode && r.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
