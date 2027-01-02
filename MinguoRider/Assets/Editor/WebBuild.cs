using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>網頁版：先把海岸、地圖底圖、導航網格算好存檔，再輸出 WebGL。看 make_web.ps1。</summary>
public static class WebBuild
{
    const string Dir = "Assets/Resources/Web/";
    static byte[] Bytes(float[] f) { var b = new byte[f.Length * 4]; Buffer.BlockCopy(f, 0, b, 0, b.Length); return b; }

    /// <summary>在電腦上把整個世界蓋一次，結果存成檔案；瀏覽器只要讀，不用算。</summary>
    public static void Bake()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene); Directory.CreateDirectory(Dir); Art.Init(); new GameObject("World").AddComponent<World>().Build();
        File.WriteAllBytes(Dir + "shore.bytes", Bytes(World.ShoreData)); File.WriteAllBytes(Dir + "prov.bytes", Bytes(World.ProvPos.SelectMany(p => new[] { p.x, p.y }).ToArray())); File.WriteAllBytes(Dir + "map.png", World.MapTex.EncodeToPNG());
        AssetDatabase.DeleteAsset(Dir + "Nav.asset"); AssetDatabase.CreateAsset(World.NavData, Dir + "Nav.asset"); AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        foreach (var f in Directory.GetFiles(Dir)) Debug.Log("BAKE " + f + " " + new FileInfo(f).Length / 1024 + " KB");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    }

    /// <summary>地面與樹葉貼圖縮成一半；只在網頁版的專案副本裡做。</summary>
    public static void Shrink()
    {
        if (!Path.GetFullPath(".").Contains("web_build") && !Path.GetFullPath(".").Contains("android_build")) throw new Exception("只能在副本裡縮圖");
        foreach (var (n, layers) in new[] { ("surface", 16), ("leaves", 1), ("jungle", 1) })
        {
            string p = "Assets/Resources/Textures/" + n + ".bytes"; var a = File.ReadAllBytes(p); int w = Mathf.RoundToInt(Mathf.Sqrt(a.Length / 4 / layers)), h = w / 2; if (w <= (layers > 1 ? 256 : 512)) continue; var b = new byte[h * h * 4 * layers];
            for (int l = 0; l < layers; l++) for (int y = 0; y < h; y++) for (int x = 0; x < h; x++) for (int c = 0; c < 4; c++) { int i = l * w * w * 4 + (y * 2 * w + x * 2) * 4 + c; b[l * h * h * 4 + (y * h + x) * 4 + c] = (byte)((a[i] + a[i + 4] + a[i + w * 4] + a[i + w * 4 + 4] + 2) / 4); }
            File.WriteAllBytes(p, b); Debug.Log("SHRINK " + n + " " + w + " -> " + h);
        }
        AssetDatabase.Refresh();
    }

    /// <summary>MINGUO_TEX = dxt（電腦）或 astc（手機）；MINGUO_OUT = 輸出資料夾。</summary>
    public static void Player()
    {
        Build.Setup(); Shrink(); bool astc = Environment.GetEnvironmentVariable("MINGUO_TEX") == "astc"; EditorUserBuildSettings.webGLBuildSubtarget = astc ? WebGLTextureSubtarget.ASTC : WebGLTextureSubtarget.DXT;
        foreach (var id in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources" }))      // 批次模式換格式不會自動重新匯入，所以一張一張指定
        {
            var path = AssetDatabase.GUIDToAssetPath(id); if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) continue; var ps = ti.GetPlatformTextureSettings("WebGL");
            var f = path.EndsWith("map.png") ? astc ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.DXT1 : astc ? TextureImporterFormat.ASTC_6x6 : ti.DoesSourceTextureHaveAlpha() || ti.textureType == TextureImporterType.NormalMap ? TextureImporterFormat.DXT5 : TextureImporterFormat.DXT1;
            int size = path.StartsWith("Assets/Resources/HD2/Ship/") ? 1024 : ti.maxTextureSize;
            if (ps.overridden && ps.format == f && ps.maxTextureSize == size) continue; ps.overridden = true; ps.format = f; ps.maxTextureSize = size; ti.SetPlatformTextureSettings(ps); ti.SaveAndReimport();
        }
        var t = NamedBuildTarget.WebGL; PlayerSettings.SetManagedStrippingLevel(t, ManagedStrippingLevel.Low); PlayerSettings.stripEngineCode = false; PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled; PlayerSettings.WebGL.nameFilesAsHashes = false; PlayerSettings.WebGL.dataCaching = false;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.FullWithoutStacktrace; PlayerSettings.WebGL.wasm2023 = true; PlayerSettings.WebGL.initialMemorySize = 256; PlayerSettings.WebGL.maximumMemorySize = 2048; PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance; PlayerSettings.runInBackground = false; PlayerSettings.SplashScreen.show = false;
        var g = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]); g.FindProperty("m_FogStripping").intValue = 1; g.FindProperty("m_FogKeepLinear").boolValue = true; g.FindProperty("m_FogKeepExp").boolValue = g.FindProperty("m_FogKeepExp2").boolValue = false; g.FindProperty("m_InstancingStripping").intValue = 2; g.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets();
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Main.unity" }, locationPathName = Environment.GetEnvironmentVariable("MINGUO_OUT"), target = BuildTarget.WebGL, subtarget = (int)EditorUserBuildSettings.webGLBuildSubtarget });
        foreach (var f in r.GetFiles().OrderByDescending(f => f.size).Take(8)) Debug.Log("OUT " + f.path + " " + f.size / 1024 + " KB"); foreach (var a in r.packedAssets.SelectMany(p => p.contents).GroupBy(c => c.sourceAssetPath).Select(k => (k.Key, k.Sum(c => (long)c.packedSize))).OrderByDescending(k => k.Item2).Take(30)) Debug.Log("ASSET " + a.Item2 / 1024 + " KB " + a.Key);
        Debug.Log("BUILD " + r.summary.result + " errors=" + r.summary.totalErrors); if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}