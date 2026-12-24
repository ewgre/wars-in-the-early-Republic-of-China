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
        PackArch(); BakeLight(); AssetDatabase.Refresh();
        foreach (var f in Directory.GetFiles(Dir)) Debug.Log("BAKE " + f + " " + new FileInfo(f).Length / 1024 + " KB");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    }

    /// <summary>第二代建築抽掉最細的一級，材質圖集縮小，給電腦瀏覽器用。</summary>
    static void PackArch()
    {
        string src = "Assets/Resources/HD2/Arch/", dst = Dir + "Arch/"; Directory.CreateDirectory(dst); long sum = 0;
        foreach (var ix in new[] { "index" })      // 碉堡的高階模型只留在電腦版
        {
            if (!File.Exists(src + ix + ".txt")) continue; var names = File.ReadAllLines(src + ix + ".txt").Where(n => n.Trim() != "").ToArray(); File.WriteAllLines(dst + ix + ".txt", names);
            foreach (var n in names)
            {
                byte[] d; using (var ms = new MemoryStream(File.ReadAllBytes(src + n + ".bytes"))) using (var z = new System.IO.Compression.DeflateStream(ms, System.IO.Compression.CompressionMode.Decompress)) using (var o = new MemoryStream()) { z.CopyTo(o); d = o.ToArray(); }
                int nv = BitConverter.ToInt32(d, 4), ni = BitConverter.ToInt32(d, 8), skip = 12 + nv * 36 + ni * 4; bool has = BitConverter.ToInt32(d, skip) > 0; var m = new MemoryStream();
                using (var z = new System.IO.Compression.DeflateStream(m, System.IO.Compression.CompressionLevel.Optimal, true)) { if (!has) z.Write(d, 0, d.Length); else { z.Write(d, 0, 4); z.Write(new byte[8], 0, 8); z.Write(d, skip, d.Length - skip); } }
                File.WriteAllBytes(dst + n + ".bytes", m.ToArray()); sum += m.Length;
            }
        }
        foreach (var (n, size) in new[] { ("Surf_A", 4096), ("Surf_N", 2048) })
        {
            File.Copy("Assets/Resources/HD2/" + n + ".jpg", Dir + n + ".jpg", true); var meta = File.ReadAllText("Assets/Resources/HD2/" + n + ".jpg.meta"); meta = System.Text.RegularExpressions.Regex.Replace(meta, "guid: \\w+", "guid: " + (n == "Surf_A" ? "5a1e0c7d9b3f4e6288d1c0a7f3b9e201" : "5a1e0c7d9b3f4e6288d1c0a7f3b9e202")); meta = System.Text.RegularExpressions.Regex.Replace(meta, "maxTextureSize: \\d+", "maxTextureSize: " + size); File.WriteAllText(Dir + n + ".jpg.meta", meta);
        }
        Debug.Log("BAKE arch " + sum / 1024 + " KB");
    }

    /// <summary>每個據點從地面往太陽與天空打射線，存成一張拼起來的光照圖。</summary>
    static void BakeLight()
    {
        const int N = Lit.Size, Sky = 20, Soft = 3; Physics.SyncTransforms(); int count = World.Sites.Count; if (count * 2 > Lit.Cols * Lit.Rows) throw new Exception("據點太多"); var big = new Texture2D(N * Lit.Cols, N * Lit.Rows, TextureFormat.RGBA32, false, true); var all = new Color32[big.width * big.height]; for (int i = 0; i < all.Length; i++) all[i] = new Color32(255, 255, 255, 255);
        int H = Lit.Hours.Length, per = H * Soft + Sky; var sun = Lit.Hours.Select(h => Lit.Sun(h)).ToArray(); var clock = System.Diagnostics.Stopwatch.StartNew(); var q = new QueryParameters(Art.StaticMask, false, QueryTriggerInteraction.Ignore, false); var val = new float[N * N * 8]; var tmp = new float[val.Length];
        for (int si = 0; si < count; si++)
        {
            var s = World.Sites[si]; float half = Lit.Half(s), step = half * 2 / N;
            for (int row = 0; row < N; row += 32)
            {
                var cmd = new Unity.Collections.NativeArray<RaycastCommand>(32 * N * per, Unity.Collections.Allocator.TempJob); var hit = new Unity.Collections.NativeArray<RaycastHit>(cmd.Length, Unity.Collections.Allocator.TempJob); int k = 0; var rnd = new System.Random(si * 1000 + row);
                for (int j = row; j < row + 32; j++) for (int i = 0; i < N; i++)
                {
                    float x = s.c.x - half + (i + .5f) * step, z = s.c.y - half + (j + .5f) * step; var p = new Vector3(x, World.H(x, z) + .12f, z); float spin = (float)rnd.NextDouble() * 6.283f;
                    for (int h = 0; h < H; h++) for (int e = 0; e < Soft; e++) { var d = sun[h] + new Vector3(Mathf.Cos(spin + e * 2.094f), 0, Mathf.Sin(spin + e * 2.094f)) * .035f; cmd[k++] = new RaycastCommand(p, d.normalized, q, 90); }
                    for (int e = 0; e < Sky; e++) { float u = (e + .5f) / Sky, r = Mathf.Sqrt(u), a = e * 2.39996f + spin; cmd[k++] = new RaycastCommand(p, new Vector3(Mathf.Cos(a) * r, Mathf.Sqrt(1 - u) + .02f, Mathf.Sin(a) * r).normalized, q, 9); }
                }
                RaycastCommand.ScheduleBatch(cmd, hit, 256).Complete(); k = 0;
                for (int j = row; j < row + 32; j++) for (int i = 0; i < N; i++)
                {
                    int o = (j * N + i) * 8; for (int h = 0; h < H; h++) { float v = 0; for (int e = 0; e < Soft; e++) if (hit[k++].colliderInstanceID == 0) v++; val[o + h] = v / Soft; }
                    float sky = 0; for (int e = 0; e < Sky; e++) { var t = hit[k++]; sky += t.colliderInstanceID == 0 ? 1 : Mathf.Clamp01(t.distance / 9) * .7f; } val[o + 7] = sky / Sky;
                }
                cmd.Dispose(); hit.Dispose();
            }
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) for (int c = 0; c < 8; c++) { float v = 0, ws = 0; int R = c == 7 ? 2 : 1; for (int b = -R; b <= R; b++) for (int a = -R; a <= R; a++) { int x = Mathf.Clamp(i + a, 0, N - 1), y = Mathf.Clamp(j + b, 0, N - 1); float g = a == 0 && b == 0 ? 2 : 1; v += val[(y * N + x) * 8 + c] * g; ws += g; } tmp[(j * N + i) * 8 + c] = v / ws; }
            for (int l = 0; l < 2; l++) { int t = si * 2 + l, cx = t % Lit.Cols, cy = Lit.Rows - 1 - t / Lit.Cols; for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { int o = (j * N + i) * 8 + l * 4; all[(cy * N + j) * big.width + cx * N + i] = new Color(tmp[o], tmp[o + 1], tmp[o + 2], tmp[o + 3]); } }
        }
        big.SetPixels32(all); File.WriteAllBytes(Dir + "light.png", big.EncodeToPNG()); AssetDatabase.ImportAsset(Dir + "light.png"); var ti = (TextureImporter)AssetImporter.GetAtPath(Dir + "light.png"); ti.textureShape = TextureImporterShape.Texture2DArray; ti.sRGBTexture = false; ti.mipmapEnabled = false; ti.wrapMode = TextureWrapMode.Clamp; ti.filterMode = FilterMode.Bilinear; ti.maxTextureSize = 4096; ti.alphaSource = TextureImporterAlphaSource.FromInput;
        var st = new TextureImporterSettings(); ti.ReadTextureSettings(st); st.flipbookColumns = Lit.Cols; st.flipbookRows = Lit.Rows; ti.SetTextureSettings(st); ti.SaveAndReimport(); Debug.Log($"BAKE light {count} 個據點 {clock.Elapsed.TotalSeconds:0} 秒");
    }

    /// <summary>地面與樹葉貼圖縮成一半；只在網頁版的專案副本裡做。</summary>
    public static void Shrink()
    {
        if (!Path.GetFullPath(".").Contains("web_build")) throw new Exception("只能在 web_build 副本裡縮圖");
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
            if (ps.overridden && ps.format == f) continue; ps.overridden = true; ps.format = f; ps.maxTextureSize = ti.maxTextureSize; ti.SetPlatformTextureSettings(ps); ti.SaveAndReimport();
        }
        var t = NamedBuildTarget.WebGL; PlayerSettings.SetManagedStrippingLevel(t, ManagedStrippingLevel.Low); PlayerSettings.stripEngineCode = false; PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled; PlayerSettings.WebGL.nameFilesAsHashes = false; PlayerSettings.WebGL.dataCaching = false;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.FullWithoutStacktrace; PlayerSettings.WebGL.wasm2023 = true; PlayerSettings.WebGL.initialMemorySize = 256; PlayerSettings.WebGL.maximumMemorySize = 2048; PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance; PlayerSettings.runInBackground = false; PlayerSettings.SplashScreen.show = false;
        var g = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]); g.FindProperty("m_FogStripping").intValue = 1; g.FindProperty("m_FogKeepLinear").boolValue = true; g.FindProperty("m_FogKeepExp").boolValue = g.FindProperty("m_FogKeepExp2").boolValue = false; g.FindProperty("m_InstancingStripping").intValue = 2; g.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets();
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Main.unity" }, locationPathName = Environment.GetEnvironmentVariable("MINGUO_OUT"), target = BuildTarget.WebGL, subtarget = (int)EditorUserBuildSettings.webGLBuildSubtarget });
        foreach (var f in r.GetFiles().OrderByDescending(f => f.size).Take(8)) Debug.Log("OUT " + f.path + " " + f.size / 1024 + " KB"); foreach (var a in r.packedAssets.SelectMany(p => p.contents).GroupBy(c => c.sourceAssetPath).Select(k => (k.Key, k.Sum(c => (long)c.packedSize))).OrderByDescending(k => k.Item2).Take(30)) Debug.Log("ASSET " + a.Item2 / 1024 + " KB " + a.Key);
        Debug.Log("BUILD " + r.summary.result + " errors=" + r.summary.totalErrors); if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}