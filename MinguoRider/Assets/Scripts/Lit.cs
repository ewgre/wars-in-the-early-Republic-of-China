using UnityEngine;

/// <summary>網頁版的烘焙光照：每個據點一張地面光照圖，存一天七個時刻的日照與天空遮蔽，執行時按時間混合。算好的圖由 WebBuild.Bake 產生。</summary>
public static class Lit
{
    public const int Size = 256, Cols = 16, Rows = 16; public static readonly float[] Hours = { 7, 8.5f, 10, 12, 14, 15.5f, 17 }; public static bool On; static readonly float[] w = new float[8];
    public static float Half(Site s) => s.kind == SiteKind.Town ? s.half + 18 : s.kind == SiteKind.Fort ? 50 : 58;
    public static Vector3 Sun(float hour) { float a = (hour - 6) / 12 * Mathf.PI; return new Vector3(Mathf.Cos(a), Mathf.Max(Mathf.Abs(Mathf.Sin(a)), .12f), .45f).normalized; }

    public static void Init() { var t = Web.Rich ? Resources.Load<Texture>("Web/light") : null; On = t; Shader.SetGlobalFloat("_LitOn", 0); if (t) Shader.SetGlobalTexture("_Lit", t); }
    /// <summary>這塊地面用哪一張；-1 是沒有。</summary>
    public static int Tile(float x0, float z0, float size)
    {
        if (!On) return -1; int best = -1; float bd = 1e9f; for (int i = 0; i < World.Sites.Count; i++) { var s = World.Sites[i]; float h = Half(s); if (s.c.x + h < x0 || s.c.x - h > x0 + size || s.c.y + h < z0 || s.c.y - h > z0 + size) continue; float d = (s.c - new Vector2(x0 + size / 2, z0 + size / 2)).sqrMagnitude; if (d < bd) { bd = d; best = i; } } return best;
    }
    public static Vector3 Uv(int i, float x, float z) { if (i < 0) return new Vector3(0, 0, -1); var s = World.Sites[i]; float k = .5f / Half(s); return new Vector3((x - s.c.x) * k + .5f, (z - s.c.y) * k + .5f, i * 2); }

    public static void Tick(float hour)
    {
        if (!On) return; var cam = Camera.main; if (!cam) return; if (hour > 18) hour = 36 - hour; else if (hour < 6) hour = 12 - hour;      // 晚上的月亮走同一條路
        for (int i = 0; i < 8; i++) w[i] = 0; int k = 0; while (k < Hours.Length - 2 && hour > Hours[k + 1]) k++; float t = Mathf.Clamp01((hour - Hours[k]) / (Hours[k + 1] - Hours[k])); w[k] = 1 - t; w[k + 1] = t;
        Shader.SetGlobalVector("_LitA", new Vector4(w[0], w[1], w[2], w[3])); Shader.SetGlobalVector("_LitB", new Vector4(w[4], w[5], w[6], 0)); Shader.SetGlobalFloat("_LitOn", 1); Shader.SetGlobalFloat("_LitSun", QualitySettings.shadows == ShadowQuality.Disable ? 1 : 0);
        var p = cam.transform.position; int best = 0; float bd = 1e9f; for (int i = 0; i < World.Sites.Count; i++) { float d = (World.Sites[i].c - new Vector2(p.x, p.z)).sqrMagnitude; if (d < bd) { bd = d; best = i; } } var s = World.Sites[best]; Shader.SetGlobalVector("_LitSite", new Vector4(s.c.x, s.c.y, .5f / Half(s), best * 2));
    }
}
