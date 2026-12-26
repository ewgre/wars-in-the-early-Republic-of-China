using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>勢力圖：每塊地跟著最近的據點，塗上主人的顏色；不同勢力之間畫出界線。</summary>
public partial class World
{
    static int RealmW, RealmN, realmRow; static short[] realm; static Color32[] realmPx; static byte[] realmWas; static bool realmDue;
    public static Texture2D RealmTex; public static bool RealmReady => realm != null && realmRow >= RealmN; public static float RealmDone => RealmN == 0 ? 0 : realmRow / (float)RealmN;

    static void RealmStart() { RealmW = Web.Pick(972, 648, 486); RealmN = Web.Pick(720, 480, 360); realm = new short[RealmW * RealmN]; realmRow = 0; realmWas = null; }
    /// <summary>這一點歸哪個據點；海上和國界外是 -1。</summary>
    static short RealmAt(float x, float z, Vector2 korea)
    {
        if (Shore(x, z) < 2) return -1; int isle = Isle(x, z); bool home = isle > 0 || Inside(border, x, z);
        if (!home && !(x > korea.x - 330 && z < korea.y + 330 + (Mathf.PerlinNoise(x * .02f, 7) - .5f) * 60 && z > korea.y - 420)) return -1;
        float a = x + (Mathf.PerlinNoise(x * .012f + 31, z * .012f + 12) - .5f) * 90, b = z + (Mathf.PerlinNoise(x * .012f + 62, z * .012f + 47) - .5f) * 90, best = 1e12f; int k = -1;
        for (int i = 0; i < Sites.Count; i++) { var s = Sites[i]; if (s.isle != isle) continue; float dx = s.c.x - a, dz = s.c.y - b, d = dx * dx + dz * dz; if (d < best) { best = d; k = i; } }
        return k >= 0 && !home && ChinaData.Prov[Sites[k].prov] != "朝鮮" ? (short)-1 : (short)k;
    }
    static void RealmRow(int j, Vector2 korea) { float z = ((j + .5f) / RealmN * 2 - 1) * HalfZ; for (int i = 0; i < RealmW; i++) realm[j * RealmW + i] = RealmAt(MidX + ((i + .5f) / RealmW * 2 - 1) * HalfX, z, korea); }

    /// <summary>電腦版用多個執行緒一次算完；網頁版一幀算一點，打開勢力圖時才算快一些。</summary>
    public static void RealmWork(double ms)
    {
        if (realm == null) RealmStart(); if (RealmReady) return; var korea = Sites.First(s => s.name == "京城").c;
        if (!Web.On) { Parallel.For(0, RealmN, j => RealmRow(j, korea)); realmRow = RealmN; return; }
        var t = System.Diagnostics.Stopwatch.StartNew(); do RealmRow(realmRow++, korea); while (realmRow < RealmN && t.Elapsed.TotalMilliseconds < ms);
    }

    /// <summary>有城換了主人才重新上色。</summary>
    public static bool RealmPaint()
    {
        if (!RealmReady) return false; int n = Sites.Count; realmWas ??= new byte[0]; bool same = realmWas.Length == n && RealmTex; for (int i = 0; same && i < n; i++) same = realmWas[i] == RealmKey(Sites[i]); if (same) return true;
        realmWas = Sites.Select(RealmKey).ToArray(); if (!RealmTex) RealmTex = new Texture2D(RealmW, RealmN, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; realmPx ??= new Color32[RealmW * RealmN];
        var fill = new Color32[n]; var line = new Color32[n]; for (int i = 0; i < n; i++) { bool mine = realmWas[i] >= 100; Color c = Factions.Color[(int)Sites[i].owner], e = mine ? new Color(1, .88f, .35f) : c * .45f; c.a = .62f; e.a = .95f; fill[i] = c; line[i] = e; }
        for (int j = 0; j < RealmN; j++) for (int i = 0; i < RealmW; i++)
        {
            int q = j * RealmW + i, k = realm[q]; if (k < 0) { realmPx[q] = default; continue; } int o = realmWas[k]; bool edge = false;
            void Look(int p) { int r = realm[p]; edge |= r >= 0 ? realmWas[r] != o : o >= 100; }
            if (i > 0) Look(q - 1); if (i < RealmW - 1) Look(q + 1); if (j > 0) Look(q - RealmW); if (j < RealmN - 1) Look(q + RealmW); realmPx[q] = edge ? line[k] : fill[k];
        }
        RealmTex.SetPixels32(realmPx); RealmTex.Apply(); return true;
    }
    static byte RealmKey(Site s) => (byte)((int)s.owner + (s.owner == Fac.Player || s.fief ? 100 : 0));
    /// <summary>測試用：這一點的顏色與歸屬。</summary>
    public static (int site, Color32 c) RealmTest(float x, float z) { int i = Mathf.Clamp((int)((x - MidX + HalfX) / HalfX / 2 * RealmW), 0, RealmW - 1), j = Mathf.Clamp((int)((z + HalfZ) / HalfZ / 2 * RealmN), 0, RealmN - 1); return (realm[j * RealmW + i], realmPx[j * RealmW + i]); }
}

public partial class HUD
{
    bool realm; public static bool RealmOn => I && I.map && I.realm;
    /// <summary>從選單打開勢力圖：整張地圖塗上各方勢力的顏色。</summary>
    public static void OpenRealm() { OpenMap(1); I.realm = true; I.mapC = new Vector2(World.MidX, 0); }
    void DrawRealm(Rect area, Rect uv)
    {
        World.RealmWork(9); if (World.RealmPaint()) GUI.DrawTextureWithTexCoords(area, World.RealmTex, uv); else { int keep = center.fontSize; center.fontSize = 26; Label(area.x, area.center.y - 20, area.width, 40, $"正在描繪勢力圖　{World.RealmDone * 100:0}%", center, Paper); center.fontSize = keep; }
    }
    /// <summary>左邊的列表：顏色、勢力、有幾座城和據點。</summary>
    void RealmList(float x, float y, float w)
    {
        var all = World.Sites.Where(s => s.Capturable).ToList(); int fief = all.Count(s => s.fief); Label(x, y, w, 30, "各方勢力　據點數", txt, Gold); y += 42; float h = Mathf.Min(34, 880f / 22);
        void Row(Color c, string n, int k, bool own) { if (own) Box(x - 3, y + 1, 30, 26, new Color(1, .88f, .35f)); else Box(x - 1, y + 3, 26, 22, Ink); Box(x, y + 4, 24, 20, c); Label(x + 38, y, w - 88, 28, n, txt, own ? Gold : Paper); Label(x + w - 50, y, 50, 28, k.ToString(), txt, own ? Gold : Paper); y += h; }
        if (fief > 0) Row(Factions.Color[(int)Game.I.allegiance], "你的封地", fief, true); foreach (var g in all.GroupBy(s => s.owner).OrderByDescending(g => g.Key == Fac.Player ? 999 : g.Count())) Row(Factions.Color[(int)g.Key], Factions.Name[(int)g.Key], g.Count(), g.Key == Fac.Player);
    }
}
