using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Blender 模型匯入設定。</summary>
public class ModelImport : AssetPostprocessor
{
    bool Light => context.selectedBuildTarget == BuildTarget.WebGL || context.selectedBuildTarget == BuildTarget.Android;      // 網頁和手機用小一點的貼圖和模型
    bool Troop => assetPath.Contains("/HD2/Soldier/");
    void OnPreprocessTexture()
    {
        if (assetPath.Contains("/Resources/HD2/")) { Modern(); if (Troop) { var q = (TextureImporter)assetImporter; if (assetPath.EndsWith("_N.png")) q.textureType = TextureImporterType.NormalMap; if (assetPath.EndsWith("_M.png") || assetPath.EndsWith("_C.png")) q.sRGBTexture = false; } return; }
        if (!assetPath.Contains("/Resources/HD/")) return;
        var t = (TextureImporter)assetImporter; bool web = Light; t.maxTextureSize = web ? assetPath.Contains("/Kit/") && !assetPath.Contains("/HorseSet_") && !assetPath.Contains("Silver_") && !assetPath.Contains("Ebony_") ? 512 : 1024 : 2048; t.anisoLevel = web ? 2 : 8; t.mipmapEnabled = true;
        if (assetPath.EndsWith("_N.png")) t.textureType = TextureImporterType.NormalMap;
        if (assetPath.EndsWith("_M.png") || assetPath.EndsWith("_C.png")) t.sRGBTexture = false;
        if (assetPath.EndsWith("Brow.png")) { t.alphaIsTransparency = true; t.mipMapsPreserveCoverage = true; }
    }
    /// <summary>只有電腦版用的新素材（HD2）：Surf_ 開頭的是 8x4 的材質圖集。</summary>
    void Modern()
    {
        var t = (TextureImporter)assetImporter; string f = System.IO.Path.GetFileNameWithoutExtension(assetPath); t.mipmapEnabled = true; t.anisoLevel = 8; t.maxTextureSize = 8192; t.textureCompression = TextureImporterCompression.CompressedHQ; t.filterMode = FilterMode.Trilinear;
        if (f.EndsWith("_N")) t.sRGBTexture = false; if (assetPath.Contains("/HD2/Ship/")) { t.maxTextureSize = 4096; if (f.EndsWith("_N")) t.textureType = TextureImporterType.NormalMap; if (f.EndsWith("_M")) t.sRGBTexture = false; }
        if (f.StartsWith("Surf_")) { var s = new TextureImporterSettings(); t.ReadTextureSettings(s); s.textureShape = TextureImporterShape.Texture2DArray; s.flipbookColumns = 8; s.flipbookRows = 4; s.wrapMode = TextureWrapMode.Repeat; t.SetTextureSettings(s); }
        else if (f.EndsWith("_NM")) t.textureType = TextureImporterType.NormalMap;
        if (f.StartsWith("Leaf")) { t.wrapMode = TextureWrapMode.Clamp; t.alphaIsTransparency = f.EndsWith("_A"); t.mipMapsPreserveCoverage = f.EndsWith("_A"); t.alphaTestReferenceValue = .4f; }
    }
    void OnPreprocessAnimation()
    {
        if (!assetPath.Contains("/Resources/HD/") && !Troop) return;
        var m = (ModelImporter)assetImporter; var cs = m.defaultClipAnimations;
        foreach (var c in cs)
        {
            c.name = c.name.Split('|')[c.name.Split('|').Length - 1];
            bool once = c.name == "Shoot" || c.name == "Bolt" || c.name == "Stab" || c.name == "Hit" || c.name == "Death" || c.name.StartsWith("Slash") || c.name == "Over" || c.name == "Block" || c.name == "PShoot" || c.name == "PReload" || c.name == "Hit1";
            c.loopTime = !once; c.wrapMode = once ? WrapMode.ClampForever : WrapMode.Loop;
        }
        m.clipAnimations = cs;
    }
    void OnPreprocessModel()
    {
        if (Light) { var wm = (ModelImporter)assetImporter; wm.meshCompression = ModelImporterMeshCompression.Medium; wm.importBlendShapeNormals = ModelImporterNormals.None; }
        if (assetPath.Contains("/Resources/HD/") || Troop)
        {
            if (assetPath.Contains("/Kit/") || assetPath.EndsWith("Walls.fbx") || assetPath.EndsWith("Hats.fbx")) { var s = (ModelImporter)assetImporter; s.animationType = ModelImporterAnimationType.None; s.importAnimation = false; s.materialImportMode = ModelImporterMaterialImportMode.None; s.preserveHierarchy = true; s.isReadable = assetPath.EndsWith("Hats.fbx") || assetPath.Contains("/Kit/Horse"); s.importCameras = s.importLights = false; s.importTangents = ModelImporterTangents.CalculateMikk; return; }
            var h = (ModelImporter)assetImporter; h.animationType = ModelImporterAnimationType.Legacy; h.importAnimation = true; h.materialImportMode = ModelImporterMaterialImportMode.None; h.isReadable = true;
            h.importBlendShapes = assetPath.Contains("/Hero/"); h.importCameras = h.importLights = false; h.animationCompression = ModelImporterAnimationCompression.KeyframeReduction; h.importTangents = ModelImporterTangents.CalculateMikk; return;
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
