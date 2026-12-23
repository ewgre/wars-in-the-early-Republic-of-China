using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Blender 模型匯入設定。</summary>
public class ModelImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/Resources/HD/")) return;
        var t = (TextureImporter)assetImporter; t.maxTextureSize = 2048; t.anisoLevel = 8; t.mipmapEnabled = true;
        if (assetPath.EndsWith("_N.png")) t.textureType = TextureImporterType.NormalMap;
        if (assetPath.EndsWith("_M.png")) t.sRGBTexture = false;
        if (assetPath.EndsWith("Brow.png")) { t.alphaIsTransparency = true; t.mipMapsPreserveCoverage = true; }
    }
    void OnPreprocessAnimation()
    {
        if (!assetPath.Contains("/Resources/HD/")) return;
        var m = (ModelImporter)assetImporter; var cs = m.defaultClipAnimations;
        foreach (var c in cs)
        {
            c.name = c.name.Split('|')[c.name.Split('|').Length - 1];
            bool once = c.name == "Shoot" || c.name == "Bolt" || c.name == "Stab" || c.name == "Hit" || c.name == "Death" || c.name == "Slash";
            c.loopTime = !once; c.wrapMode = once ? WrapMode.ClampForever : WrapMode.Loop;
        }
        m.clipAnimations = cs;
    }
    void OnPreprocessModel()
    {
        if (assetPath.Contains("/Resources/HD/"))
        {
            if (assetPath.EndsWith("Walls.fbx")) { var s = (ModelImporter)assetImporter; s.animationType = ModelImporterAnimationType.None; s.importAnimation = false; s.materialImportMode = ModelImporterMaterialImportMode.None; s.isReadable = false; s.importCameras = s.importLights = false; s.importTangents = ModelImporterTangents.CalculateMikk; return; }
            var h = (ModelImporter)assetImporter; h.animationType = ModelImporterAnimationType.Legacy; h.importAnimation = true; h.materialImportMode = ModelImporterMaterialImportMode.None; h.isReadable = true;
            h.importBlendShapes = h.importCameras = h.importLights = false; h.animationCompression = ModelImporterAnimationCompression.KeyframeReduction; h.importTangents = ModelImporterTangents.CalculateMikk; return;
        }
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
        const string H = "Assets/Resources/HD/"; T Tx<T>(string n) where T : Object => AssetDatabase.LoadAssetAtPath<T>(H + n);
        var sm = Tx<Material>("SoldierMat.mat"); if (!sm) { sm = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(sm, H + "SoldierMat.mat"); }
        sm.SetTexture("_MainTex", Tx<Texture>("Soldier_A.png")); sm.SetTexture("_BumpMap", Tx<Texture>("Soldier_N.png")); sm.SetTexture("_MetallicGlossMap", Tx<Texture>("Soldier_M.png")); sm.SetFloat("_GlossMapScale", .8f); sm.EnableKeyword("_NORMALMAP"); sm.EnableKeyword("_METALLICGLOSSMAP"); EditorUtility.SetDirty(sm);
        var bm = Tx<Material>("BrowMat.mat"); if (!bm) { bm = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(bm, H + "BrowMat.mat"); }
        bm.SetTexture("_MainTex", Tx<Texture>("Brow.png")); bm.SetFloat("_Mode", 1); bm.SetFloat("_Cutoff", .35f); bm.SetFloat("_Glossiness", .2f); bm.EnableKeyword("_ALPHATEST_ON"); bm.renderQueue = 2450; bm.SetOverrideTag("RenderType", "TransparentCutout"); EditorUtility.SetDirty(bm);
        PlayerSettings.gpuSkinning = true;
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
