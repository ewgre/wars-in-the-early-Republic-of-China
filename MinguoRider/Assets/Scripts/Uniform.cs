using System.Collections.Generic;
using UnityEngine;

/// <summary>各派軍服：布料顏色、帽子款式、帽徽。編號與 Fac 相同。</summary>
public static class Uniform
{
    // 帽子：0 大盤帽 1 皮帽 2 德式鋼盔 3 軟軍帽 4 八角帽 5 帽垂軍帽 6 斗笠 7 白帽 8 纏頭布 9 法式圓筒帽 10 英式鋼盔
    public static readonly int[] Hat = { 8, 0, 1, 0, 6, 9, 2, 3, 8, 10, 0, 0, 3, 6, 7, 1, 2, 4, 5, 8, -1, 0 };
    static Color C(float r, float g, float b) => new Color(r / 255, g / 255, b / 255);
    public static readonly Color[] Cloth =
    {
        C(122, 98, 66), C(98, 108, 122), C(92, 104, 84), C(56, 64, 86), C(128, 120, 92), C(152, 134, 92), C(116, 116, 112), C(80, 86, 96), C(76, 98, 124), C(120, 122, 82), C(110, 98, 84),
        C(132, 146, 160), C(94, 108, 126), C(72, 88, 66), C(58, 56, 58), C(156, 138, 106), C(94, 106, 74), C(118, 132, 148), C(148, 126, 74), C(56, 50, 46), C(120, 120, 120), C(42, 44, 52)
    };
    // 鋼盔、草編等不是布的部分
    static Color Rest(int u) => u == 6 ? C(236, 238, 246) : u == 16 ? C(228, 250, 205) : u == 9 ? C(250, 238, 200) : u == 13 ? C(206, 200, 178) : UnityEngine.Color.white;
    static readonly Dictionary<int, (Material body, Material hat, Material badge)> mats = new Dictionary<int, (Material, Material, Material)>();

    /// <summary>這個模型該穿哪一派的軍服；-1 是平民、夥伴與傳奇人物，維持自己的樣子。</summary>
    public static int Of(string model, Fac f)
    {
        if (model == "Guard") return Hat[(int)f] >= 0 ? (int)f : -1; int k = System.Array.IndexOf(Factions.Model, model); return k < 0 || Hat[k] < 0 || k == 0 && f != Fac.Player ? -1 : k;
    }

    public static (Material body, Material hat, Material badge) Mats(int u, Fac f)
    {
        int key = u * 100 + (int)f; if (mats.TryGetValue(key, out var m) && m.body) return m; var sh = Resources.Load<Shader>("Shaders/Uniform"); var acc = f == Fac.Red ? C(190, 30, 24) : f == Fac.Japan ? C(190, 36, 30) : Factions.Color[(int)f] * .85f; acc.a = 1;
        Material Make(string n, Color rest)
        {
            var x = new Material(sh) { name = n + key, enableInstancing = true }; x.mainTexture = Resources.Load<Texture>("HD/" + n + "_A"); x.SetTexture("_BumpMap", Resources.Load<Texture>("HD/" + n + "_N")); x.SetTexture("_Pbr", Resources.Load<Texture>("HD/" + n + "_M")); x.SetTexture("_Mask", Resources.Load<Texture>("HD/" + n + "_C"));
            x.SetColor("_Cloth", Cloth[u]); x.SetColor("_Accent", acc); x.SetColor("_Rest", rest); return x;
        }
        var b = new Material(Resources.Load<Material>("HD/BrowMat")) { name = "Badge" + key, mainTexture = Badge(f), enableInstancing = true }; b.SetFloat("_Glossiness", .55f); b.SetFloat("_Metallic", .15f);
        return mats[key] = (Make("Soldier", UnityEngine.Color.white), Make("Hats", Rest(u)), b);
    }

    static int fine; /// <summary>高階士兵（只在電腦版、檔案在本機時才有）。</summary>
    public static bool Fine { get { if (fine == 0) fine = !Web.On && Resources.Load<GameObject>("HD2/Soldier/Soldier") ? 1 : 2; return fine == 1; } }
    static void Detail(Material m, float weave) { m.SetTexture("_Weave", Resources.Load<Texture>("HD2/Soldier/Weave_N")); m.SetTexture("_Pore", Resources.Load<Texture>("HD2/Soldier/Pore_N")); m.SetTexture("_Detail", Resources.Load<Texture>("HD2/Soldier/Detail_C")); m.SetFloat("_WeaveK", weave); }
    static readonly Dictionary<int, Material> hatMats = new Dictionary<int, Material>();
    /// <summary>高階帽子的材質；沒有高階素材時用原本的。</summary>
    public static Material HatMat(int u, Fac f)
    {
        var a = Mats(u, f).hat; if (!Fine || !Resources.Load<GameObject>("HD2/Soldier/Hats")) return a; int key = u * 100 + (int)f; if (hatMats.TryGetValue(key, out var m) && m) return m; Texture T(string n) => Resources.Load<Texture>("HD2/Soldier/" + n);
        m = new Material(Resources.Load<Shader>("Shaders/UniformFine")) { name = "FineHat" + key, mainTexture = T("Hats_A"), enableInstancing = true }; m.SetTexture("_BumpMap", T("Hats_N")); m.SetTexture("_Pbr", T("Hats_M")); m.SetTexture("_Mask", T("Hats_C")); Detail(m, 30); foreach (var c in new[] { "_Cloth", "_Accent", "_Rest" }) m.SetColor(c, a.GetColor(c)); m.SetColor("_Dust", new Color(.36f, .29f, .20f, .35f)); return hatMats[key] = m;
    }
    static readonly Dictionary<int, Material> looks = new Dictionary<int, Material>();
    /// <summary>同一派的兵也有三張臉、三種髒的程度。</summary>
    public static Material Body(int u, Fac f, int face)
    {
        if (!Fine) return Mats(u, f).body; int key = (u * 100 + (int)f) * 9 + face; if (looks.TryGetValue(key, out var m) && m) return m; const string H = "HD2/Soldier/"; Texture T(string n) => Resources.Load<Texture>(H + n);
        var a = Mats(u, f).body; m = new Material(Resources.Load<Shader>("Shaders/UniformFine")) { name = "Fine" + key, mainTexture = T(face % 3 == 0 ? "Soldier_A" : "Soldier_A" + (face % 3 + 1)), enableInstancing = true }; m.SetTexture("_BumpMap", T("Soldier_N")); m.SetTexture("_Pbr", T("Soldier_M")); m.SetTexture("_Mask", T("Soldier_C")); Detail(m, 34);
        float worn = .92f + face / 3 * .07f; var c = a.GetColor("_Cloth") * worn; c.a = 1; m.SetColor("_Cloth", c); m.SetColor("_Accent", a.GetColor("_Accent")); m.SetColor("_Dust", new Color(.36f, .29f, .20f, .30f + face / 3 * .22f)); return looks[key] = m;
    }

    static float Star(float x, float y, float r, int n, float inner)
    {
        float a = Mathf.Atan2(x, y), s = Mathf.PI / n, d = Mathf.Sqrt(x * x + y * y); a = Mathf.Abs(Mathf.Repeat(a + s, 2 * s) - s); var p = new Vector2(Mathf.Sin(a) * d, Mathf.Cos(a) * d); Vector2 t = new Vector2(0, r), q = new Vector2(Mathf.Sin(s), Mathf.Cos(s)) * r * inner, e = q - t, g = new Vector2(e.y, -e.x).normalized;
        return Vector2.Dot(p - t, g) * (Vector2.Dot(q * .5f - t, g) < 0 ? -1 : 1);      // 正值在星形裡面
    }

    /// <summary>帽徽：金邊琺瑯圓章，中間是派系的字；國民政府白日、共軍紅星、日軍黃星。</summary>
    public static Texture2D Badge(Fac f)
    {
        const int n = 160; var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 8 }; var px = new Color[n * n]; int k = (int)f; Color gold = C(214, 170, 78), dark = C(92, 62, 22), c = k < Factions.Color.Length ? Factions.Color[k] : gold; if (f == Fac.Jin) c = C(70, 74, 84); if (f == Fac.Japan) c = C(150, 34, 28);
        bool sign = f != Fac.Nra && f != Fac.Red && f != Fac.Japan; string word = f == Fac.Police ? "警" : k < HUD.BadgeChar.Length ? HUD.BadgeChar[k] : "民"; var g = sign && word != "" ? Banner.Glyph(word[0], Banner.W / 2f, Banner.H / 2f, 92) : null; var ink = c.grayscale > .55f ? C(96, 16, 12) : C(250, 238, 206);
        for (int j = 0; j < n; j++) for (int i = 0; i < n; i++)
        {
            float x = (i + .5f) / n * 2 - 1, y = (j + .5f) / n * 2 - 1, r = Mathf.Sqrt(x * x + y * y), px1 = n / 2f; Color q; float a;
            if (f == Fac.Red || f == Fac.Japan) { float d = Star(x, y, .97f, 5, .46f); q = d < .07f ? (f == Fac.Red ? dark : dark) : f == Fac.Red ? C(200, 28, 22) : C(228, 184, 62); q *= .85f + .25f * (y * .5f + .5f); a = Mathf.Clamp01(d * px1 + .5f); }
            else
            {
                float ring = .97f - r; q = ring < .03f ? dark : ring < .14f ? gold * (.85f + .3f * (y * .5f + .5f)) : ring < .17f ? dark : c * (.82f + .28f * (y * .5f + .5f)); a = Mathf.Clamp01(ring * px1 + .5f);
                if (f == Fac.Nra && ring >= .14f) { q = C(24, 52, 140); float ray = Star(x, y, .76f, 12, .62f); bool gap = r > .40f && r < .47f; if (ray > 0 && !gap) q = C(246, 246, 240); }
                if (g != null && ring >= .17f) { int gi = Banner.W / 2 - n / 2 + i, gj = Banner.H / 2 - n / 2 + j; if (gj >= 0 && gj < Banner.H) q = UnityEngine.Color.Lerp(q, ink, g[gj * Banner.W + gi].r); }
            }
            q.a = a; px[j * n + i] = q;
        }
        t.SetPixels(px); t.Apply(true, true); return t;
    }
}