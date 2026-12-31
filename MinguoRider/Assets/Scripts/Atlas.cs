using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>中國大地圖的地形：海岸、河流、山脈、氣候。資料在 ChinaData.cs，由 blender/china_map.py 產生。</summary>
public partial class World
{
    public const float HalfX = 2700, HalfZ = 2000, MidX = 700, Big = 1.25f, PierY = .15f, Water = -1.05f, Wade = -2.9f;      // Wade：比這更低就是深海，走不進去
    public static readonly List<Site> Sites = new List<Site>();
    public static readonly List<Vector2[]> Roads = new List<Vector2[]>(), Rivers = new List<Vector2[]>();
    /// <summary>x、z 是橋的位置，y 是橋的方向（度）。</summary>
    public static readonly List<Vector3> Bridges = new List<Vector3>(), Huts = new List<Vector3>();
    public static Vector2[] Fields = { }; public static string[] FieldName => ChinaData.FieldName;
    static Vector2[] coast, border; static readonly List<Vector2[]> islands = new List<Vector2[]>();

    struct Seg { public Vector2 a, d; public float k; }
    const float Cell = 50, Reach = 64; const int CellsX = 112, Cells = 84;      // 每格只記附近的東西，查地形才夠快
    static List<Seg>[] roadAt, riverAt; static List<Site>[] siteAt; static List<Vector3>[] fieldAt;      // z：0 起伏的林地 1 整平的廢墟 2 叢林
    const float ShoreStep = 12.5f; const int ShoreN = 337, ShoreX = 449; static float[] shore;

    public static float SS(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
    static Vector2 V(float x, float z) => new Vector2(x, z);
    static Vector2[] Line(float[] f) { var v = new Vector2[f.Length / 2]; for (int i = 0; i < v.Length; i++) v[i] = V(f[i * 2], f[i * 2 + 1]); return v; }
    static int CellOf(float x, float z) => Mathf.Clamp((int)((x - MidX + CellsX * Cell / 2) / Cell), 0, CellsX - 1) * Cells + Mathf.Clamp((int)((z + Cells * Cell / 2) / Cell), 0, Cells - 1);
    static List<T>[] Grid<T>() { var g = new List<T>[CellsX * Cells]; for (int i = 0; i < g.Length; i++) g[i] = new List<T>(); return g; }
    static float Near(Seg s, float x, float z) { float px = x - s.a.x, pz = z - s.a.y, t = Mathf.Clamp01((px * s.d.x + pz * s.d.y) * s.k); px -= s.d.x * t; pz -= s.d.y * t; return px * px + pz * pz; }

    static void Lay(List<Seg>[] g, IEnumerable<Vector2[]> lines)
    {
        foreach (var l in lines)
            for (int i = 0; i + 1 < l.Length; i++)
            {
                var s = new Seg { a = l[i], d = l[i + 1] - l[i] }; s.k = 1 / Mathf.Max(.001f, s.d.sqrMagnitude); var e = l[i + 1];
                Spread(g, s, Mathf.Min(s.a.x, e.x), Mathf.Min(s.a.y, e.y), Mathf.Max(s.a.x, e.x), Mathf.Max(s.a.y, e.y), Reach);
            }
    }
    static void Spread<T>(List<T>[] g, T v, float x0, float z0, float x1, float z1, float r)
    {
        int a = CellOf(x0 - r, z0 - r), b = CellOf(x1 + r, z1 + r);
        for (int i = a / Cells; i <= b / Cells; i++) for (int j = a % Cells; j <= b % Cells; j++) g[i * Cells + j].Add(v);
    }
    static float Dist(List<Seg>[] g, float x, float z) { float b = 99 * 99; foreach (var s in g[CellOf(x, z)]) b = Mathf.Min(b, Near(s, x, z)); return Mathf.Sqrt(b); }

    /// <summary>離最近道路的距離；超過 64 公尺一律當作 99。</summary>
    public static float RoadDist(float x, float z) => Dist(roadAt, x, z);
    /// <summary>離河道中線的距離；超過 64 公尺一律當作 99。</summary>
    public static float RiverDist(float x, float z) => Dist(riverAt, x, z);

    static bool Inside(Vector2[] p, float x, float z)
    {
        bool c = false; for (int i = 0, j = p.Length - 1; i < p.Length; j = i++) if ((p[i].y > z) != (p[j].y > z) && x < (p[j].x - p[i].x) * (z - p[i].y) / (p[j].y - p[i].y) + p[i].x) c = !c; return c;
    }
    static float Signed(Vector2[] p, float x, float z)
    {
        float b = 1e9f; for (int i = 0, j = p.Length - 1; i < p.Length; j = i++) { var s = new Seg { a = p[j], d = p[i] - p[j] }; s.k = 1 / Mathf.Max(.001f, s.d.sqrMagnitude); b = Mathf.Min(b, Near(s, x, z)); }
        b = Mathf.Sqrt(b); return Inside(p, x, z) ? b : -b;
    }

    /// <summary>離海岸多遠；負的是海上。</summary>
    public static float Shore(float x, float z)
    {
        float u = Mathf.Clamp((x - MidX + HalfX + 100) / ShoreStep, 0, ShoreX - 1.001f), v = Mathf.Clamp((z + HalfZ + 100) / ShoreStep, 0, ShoreN - 1.001f); int i = (int)u, j = (int)v; u -= i; v -= j; int k = i * ShoreN + j;
        return Mathf.Lerp(Mathf.Lerp(shore[k], shore[k + 1], v), Mathf.Lerp(shore[k + ShoreN], shore[k + ShoreN + 1], v), u);
    }

    /// <summary>深海：人、馬、車都進不去。</summary>
    public static bool Sea(float x, float z) => Shore(x, z) < 30 && H(x, z) < Wade;
    /// <summary>真的泡在深海裡；站在棧橋上不算。</summary>
    public static bool Drown(Vector3 p) => p.y < PierY - .6f && Sea(p.x, p.z);

    /// <summary>屬於哪塊陸地：0 是大陸，其他是各個島。</summary>
    internal static bool MainlandFront(Vector3 p) => Inside(border,p.x,p.z) && Isle(p.x,p.z)==0;
    public static int Isle(float x, float z) { for (int i = 0; i < islands.Count; i++) if (Inside(islands[i], x, z)) return i + 1; return 0; }
    /// <summary>兩點之間隔著海。</summary>
    public static bool OverSea(Vector2 a, Vector2 b) { int n = Mathf.CeilToInt((b - a).magnitude / 14); for (int i = 0; i <= n; i++) { var p = Vector2.Lerp(a, b, n == 0 ? 0 : i / (float)n); if (Shore(p.x, p.y) < -4) return true; } return false; }

    // ------------------------------------------------------------ 高原、山脈、氣候
    static float Blob(float x, float z, float cx, float cz, float r) { float dx = x - cx, dz = z - cz; return 1 - SS(r * .35f, r, Mathf.Sqrt(dx * dx + dz * dz)); }
    // 高原、山脊、氣候的座標都是原始尺寸，先除以 Big 再查
    static float Upland(float x, float z) => Upland0(x / Big, z / Big);
    static float Upland0(float x, float z) =>
        18 * SS(-780, -1150, x) * SS(620, 400, z) * SS(-1000, -700, z) + 9 * Blob(x, z, -650, -850, 460) + 6 * Blob(x, z, -60, 520, 400) + 7 * SS(760, 1050, z) * SS(520, 200, x) * SS(-900, -600, x);

    // 山脊：兩端座標、寬度、高度
    static readonly float[][] Ridges =
    {
        new[] { 330f, 520, 350, 960, 80, 34 }, new[] { -420f, 130, 10, 130, 85, 42 }, new[] { -340f, -150, 130, -130, 80, 32 }, new[] { 60f, -760, 520, -790, 70, 28 }, new[] { 720f, -600, 740, -860, 85, 32 },
        new[] { -1520f, 830, -1330, 820, 100, 46 }, new[] { -1330f, 820, -1090, 870, 70, 44 }, new[] { -1500f, 330, -900, 20, 150, 52 }, new[] { -1080f, 560, -700, 430, 80, 44 }, new[] { -1010f, -80, -1060, -620, 120, 46 },
        new[] { 1380f, 1000, 1440, 1330, 90, 36 }, new[] { 830f, 1230, 960, 1520, 100, 32 }, new[] { 560f, 980, 900, 1010, 65, 30 }, new[] { -230f, 960, 80, 1060, 75, 28 }, new[] { -200f, -900, -20, -960, 60, 26 }, new[] { 870f, 330, 850, 440, 55, 26 },
        new[] { 1535f, -790, 1505, -980, 42, 34 }, new[] { 2318f, 205, 2324, 205, 62, 62 }, new[] { 2235f, 330, 2330, 470, 45, 30 }, new[] { 2370f, 660, 2420, 790, 60, 30 }, new[] { 2490f, 1080, 2530, 1200, 45, 30 }, new[] { 1740f, -150, 1755, -215, 38, 28 },
        new[] { -640f, -650, -330, -600, 90, 32 }, new[] { -1500f, -100, -1250, -420, 160, 56 }
    };
    static float Ridge(float x, float z)
    {
        x /= Big; z /= Big; float h = 0;
        foreach (var r in Ridges)
        {
            float w = r[4] * 1.5f; if (x < Mathf.Min(r[0], r[2]) - w || x > Mathf.Max(r[0], r[2]) + w || z < Mathf.Min(r[1], r[3]) - w || z > Mathf.Max(r[1], r[3]) + w) continue;
            var s = new Seg { a = V(r[0], r[1]), d = V(r[2] - r[0], r[3] - r[1]) }; s.k = 1 / s.d.sqrMagnitude; float wob = Mathf.PerlinNoise(x * .013f + 11, z * .013f + 23);
            h = Mathf.Max(h, r[5] * (1 - SS(.1f, 1, Mathf.Sqrt(Near(s, x, z)) / (r[4] * (.85f + wob * .6f)))) * (.45f + .95f * Mathf.PerlinNoise(x * .022f + 40, z * .022f + 60)));
        }
        return h;
    }

    /// <summary>氣候：x 沙漠、y 積雪、z 南方濕潤，都是 0 到 1。</summary>
    public static Vector3 Climate(float x, float z)
    {
        x /= Big; z /= Big; float n = (Mathf.PerlinNoise(x * .006f + 70, z * .006f + 15) - .5f) * 160; x += n; z += n;
        float dry = Mathf.Max(Blob(x, z, -1180, 640, 620), Blob(x, z, -420, 960, 520) * .9f); dry = Mathf.Max(dry, .45f * Blob(x, z, -120, 480, 360));
        return new Vector3(dry * SS(180, 420, z), Mathf.Max(SS(1200, 1420, z) * SS(700, 950, x), .5f * SS(-1050, -1350, x) * SS(300, -100, z) * SS(-700, -400, z)), SS(-100, -620, z) * SS(-1150, -850, x));
    }

    public static float H(float x, float z)
    {
        float road = RoadDist(x, z), rn = Mathf.PerlinNoise(x * .03f + 9, z * .03f + 9);
        int c = CellOf(x, z); float calm = 1; foreach (var f in fieldAt[c]) calm = Mathf.Min(calm, .15f + .85f * SS(55, 95, Mathf.Sqrt((x - f.x) * (x - f.x) + (z - f.y) * (z - f.y))));      // 戰場上的山脊壓低，兩軍才走得過去
        float h = Mathf.PerlinNoise(x * .008f + 50, z * .008f + 50) * 12 + .5f + rn * 2.4f + Upland(x, z) + Ridge(x, z) * calm * (.05f + .95f * SS(7, 62, road)); float dune = Dunes(x, z, road);
        h += SS(HalfZ - 70, HalfZ, Mathf.Max(Mathf.Abs(x - MidX) - (HalfX - HalfZ), Mathf.Abs(z))) * (30 + 25 * Mathf.PerlinNoise(x * .02f + 5, z * .02f + 5)); foreach (var f in fieldAt[c]) if (f.z == 1) dune *= SS(50, 95, Mathf.Sqrt((x - f.x) * (x - f.x) + (z - f.y) * (z - f.y))); h += dune;
        foreach (var f in fieldAt[c])
        {
            float fx = x - f.x, fz = z - f.y; if (fx > 95 || fx < -95 || fz > 95 || fz < -95) continue;
            h += (1 - SS(45, 95, Mathf.Sqrt(fx * fx + fz * fz))) * (Mathf.PerlinNoise(x * .032f + 20, z * .032f + 70) * 13 - 2) * (f.z == 1 ? .22f : 1);
        }
        foreach (var s in siteAt[c])
        {
            float d = Mathf.Sqrt((x - s.c.x) * (x - s.c.x) + (z - s.c.y) * (z - s.c.y));
            float far = s.kind == SiteKind.Town ? s.r + 55 : s.r * 1.6f; if (d < far) h = Mathf.Lerp(h, s.h, 1 - SS(s.r * .95f, far, d));
        }
        float dr = RiverDist(x, z), sea = Shore(x, z); if (dr < 60) h *= SS(13, 48, dr);
        if (PacificGround(x,z)) h = 2.8f + SS(50,95,sea)*4f;
        if (sea < 30) h = Mathf.Lerp(-9, h, SS(-14, 26, sea));
        return h - 2.4f * (1 - SS(6, 12, dr)) - DigDown(x, z);
    }

    // ------------------------------------------------------------ 讀入資料
    void Survey()
    {
        Sites.Clear(); Roads.Clear(); Rivers.Clear(); Bridges.Clear(); Huts.Clear(); islands.Clear();
        coast = Line(ChinaData.Coast); border = Line(ChinaData.Border); Fields = Line(ChinaData.Fields); foreach (var i in ChinaData.Islands) islands.Add(Line(i)); PacificSurvey();
        foreach (var r in ChinaData.Roads) Roads.Add(Line(r)); foreach (var r in ChinaData.Rivers) Rivers.Add(Line(r));
        for (int i = 0; i < ChinaData.Bridges.Length; i += 3) Bridges.Add(new Vector3(ChinaData.Bridges[i], ChinaData.Bridges[i + 2], ChinaData.Bridges[i + 1]));
        foreach (var p in ChinaData.Places)
        {
            float up = Upland(p.x, p.z) * .8f; bool hill = p.fac == Fac.Red || p.fac == Fac.Gui || p.fac == Fac.Dian || p.fac == Fac.Bandit;
            Sites.Add(new Site { name = p.name, prov = p.prov, c = V(p.x, p.z), kind = p.kind, owner = p.fac, home = p.fac, half = p.half, r = p.kind == SiteKind.Town ? p.half + (p.half > 100 || p.half > 80 && p.fac == Fac.Japan && p.x > 1700 ? 52 : 32) : p.kind == SiteKind.Fort ? 42 : 36, h = p.kind == SiteKind.Town ? .6f + up : p.kind == SiteKind.Fort ? (hill ? 7 : 3) + up : 1.5f + up });
        }
        foreach (var s in Sites) if (s.kind == SiteKind.Village) { Site best = null; foreach (var t in Sites) if (t.kind == SiteKind.Town && t.home == s.home && (best == null || (t.c - s.c).sqrMagnitude < (best.c - s.c).sqrMagnitude)) best = t; s.parent = best; }

        roadAt = Grid<Seg>(); riverAt = Grid<Seg>(); siteAt = Grid<Site>(); fieldAt = Grid<Vector3>(); Lay(roadAt, Roads); Lay(riverAt, Rivers);
        foreach (var s in Sites) Spread(siteAt, s, s.c.x, s.c.y, s.c.x, s.c.y, Mathf.Max(s.r * 1.6f, s.r + 55)); for (int i = 0; i < Fields.Length; i++) { var f = Fields[i]; Spread(fieldAt, new Vector3(f.x, f.y, Built(i) ? 1 : Kinds[i] == FieldKind.Jungle ? 2 : 0), f.x, f.y, f.x, f.y, 95); }
        PlanDigs(); if (Web.On) shore = Blob<float>("shore"); else shore = new float[ShoreX * ShoreN]; if (!Web.On)
        Parallel.For(0, ShoreX, i => { for (int j = 0; j < ShoreN; j++) { float x = i * ShoreStep + MidX - HalfX - 100, z = j * ShoreStep - HalfZ - 100, d = Signed(coast, x, z); foreach (var l in islands) d = Mathf.Max(d, Signed(l, x, z)); shore[i * ShoreN + j] = d; } });
        foreach (var s in Sites)      // 漁村的碼頭：朝最近的海伸出去
        {
            s.isle = Isle(s.c.x, s.c.y); if (!s.name.EndsWith("漁村") && !s.name.EndsWith("漁港")) continue; float best = 999;
            for (int k = 0; k < 48; k++) { float a = k * Mathf.PI / 24, r = 20; var d = V(Mathf.Sin(a), Mathf.Cos(a)); while (r < 160 && Shore(s.c.x + d.x * r, s.c.y + d.y * r) > 0) r += 2; if (r < best && Shore(s.c.x + d.x * (r + 45), s.c.y + d.y * (r + 45)) < -26) { best = r; s.sea = d; } }
            if (best > 158) { Debug.LogError(s.name + " 找不到可以靠船的海岸"); continue; } while (best > 20 && Shore(s.c.x + s.sea.x * best, s.c.y + s.sea.y * best) < 22) best -= 1; s.dock = s.c + s.sea * best;
        }
        for (int i = 0; i < Bridges.Count; i += 2)      // 每隔一座橋設一間路邊茶棚
        {
            var b = Bridges[i]; var d = V(Mathf.Sin(b.y * Mathf.Deg2Rad), Mathf.Cos(b.y * Mathf.Deg2Rad)); bool done = false;
            foreach (int e in new[] { 1, -1 }) foreach (int q in new[] { 1, -1 })
            {
                if (done) continue; var side = V(d.y, -d.x) * q; var p = V(b.x, b.z) + d * e * 44 + side * 12; float rd = RoadDist(p.x, p.y); bool town = false; foreach (var s in Sites) if (Vector2.Distance(s.c, p) < s.r + 20) town = true;
                if (town || rd < 9 || rd > 24 || RiverDist(p.x, p.y) < 30) continue;
                // 茶棚、攤位及燈柱整片地基都要平坦，坡太陡就試橋的另一側。
                float ground = H(p.x, p.y); bool level = ground > Water;
                for (int x = -10; level && x <= 10; x += 5)
                    for (int z = -5; z <= 10; z += 5)
                    {
                        var point = p + d * x - side * z;
                        if (Mathf.Abs(H(point.x, point.y) - ground) > 1.4f) { level = false; break; }
                    }
                if (!level) continue;
                done = true; Huts.Add(new Vector3(p.x, Mathf.Atan2(-side.x, -side.y) * Mathf.Rad2Deg, p.y));
            }
        }
    }

    // ------------------------------------------------------------ 地面、海水、地圖
    static readonly Color abyss = new Color(.12f, .22f, .26f), grassA = new Color(.35f, .41f, .24f), grassB = new Color(.45f, .45f, .28f), dirt = new Color(.55f, .45f, .32f), road = new Color(.6f, .52f, .4f), rock = new Color(.45f, .43f, .4f), mud = new Color(.4f, .35f, .26f), stone = new Color(.5f, .49f, .46f),
        sand = new Color(.69f, .57f, .38f), snow = new Color(.86f, .88f, .92f), lushA = new Color(.24f, .38f, .17f), lushB = new Color(.36f, .45f, .22f);
    /// <summary>地表顏色；soil 是泥土、岩石、石板的比例，給地面貼圖用。</summary>
    static Color Col(float x, float z, float h, float slope, out Vector4 soil) => Col(x, z, h, slope, out soil, out _);
    /// <summary>bio 是沙、雪、林地、枯草的比例，只有電腦版的地面用得到。</summary>
    static Color Col(float x, float z, float h, float slope, out Vector4 soil, out Vector4 bio)
    {
        float pn = Mathf.PerlinNoise(x * .05f + 3, z * .05f + 7); var cl = Climate(x, z); var m = Vector4.zero; void Dirt(float q) { m *= 1 - q; m.x += q; }
        var c = Color.Lerp(Color.Lerp(grassA, grassB, pn), Color.Lerp(lushA, lushB, pn), cl.z); if (z < -600) c = Color.Lerp(c, new Color(.17f, .27f, .11f), Jungle(x, z) * (.55f + pn * .4f));
        float k = cl.x * (.75f + pn * .4f); k = Mathf.Clamp01(k); c = Color.Lerp(c, sand, k); Dirt(k * .85f);
        k = SS(.35f, .7f, slope); c = Color.Lerp(c, rock, k); m *= 1 - k; m.y += k;
        k = Mathf.Clamp01(cl.y * (.6f + pn * .7f) + SS(44, 60, h + pn * 8) * (1 - .95f * Mathf.Max(cl.x, cl.z))) * (1 - .6f * SS(.45f, .8f, slope)); c = Color.Lerp(c, snow, k * .9f); float jg = z < -600 ? Jungle(x, z) : 0; bio = new Vector4(cl.x, k, Mathf.Clamp01(SS(.40f, .56f, Mathf.PerlinNoise(x * .015f + 30, z * .015f + 80)) * (1 - cl.x) * .8f + jg * .5f), Mathf.Clamp01(1 - cl.z - jg));
        foreach (var f in fieldAt[CellOf(x, z)]) if (f.z == 1) { k = (1 - SS(30, 56, Mathf.Sqrt((x - f.x) * (x - f.x) + (z - f.y) * (z - f.y)) + pn * 12)) * .8f; c = Color.Lerp(c, dirt, k * (1 - cl.x)); Dirt(k); }      // 打爛的村子是泥土地
        var near = siteAt[CellOf(x, z)]; foreach (var s in near) { float d = Vector2.Distance(V(x, z), s.c); if (d < s.r) { k = (1 - SS(s.r * .55f, s.r, d + pn * 10)) * .85f; c = Color.Lerp(c, dirt, k); Dirt(k); } }
        k = 1 - SS(9, 15, RiverDist(x, z)); c = Color.Lerp(c, mud, k); Dirt(k);
        k = 1 - SS(16, 34, Shore(x, z) + pn * 8); c = Color.Lerp(c, sand, k); Dirt(k); bio.x = Mathf.Max(bio.x, k);
        k = SS(-12, -60, Shore(x, z)); c = Color.Lerp(c, abyss, k); m = Vector4.Lerp(m, new Vector4(1, 0, 0, 0), k);
        k = 1 - SS(2.2f, 4.2f, RoadDist(x, z) + (pn - .5f) * 1.5f); c = Color.Lerp(c, road, k); Dirt(k);
        foreach (var s in near) { float ax = Mathf.Abs(x - s.c.x), az = Mathf.Abs(z - s.c.y); if (s.kind == SiteKind.Town && ax < s.half && az < s.half && (ax < 7 || az < 7)) { c = stone; m = new Vector4(0, 0, 1, 0); bio = Vector4.zero; } }
        soil = m; return c;
    }

    void Terrain()
    {
        if (Web.On) { LoadChart(); WaterPlane(); return; }
        const int n = 32, chunksX = (int)(HalfX * 2 / 100), chunks = (int)(HalfZ * 2 / 100), EX = chunksX * n + 3, E = chunks * n + 3; const float X0 = MidX - HalfX; const float step = 100f / n;
        var hs = new float[EX * E]; Parallel.For(0, EX, i => { for (int j = 0; j < E; j++) { float x = (i - 1) * step + X0, z = (j - 1) * step - HalfZ; hs[i * E + j] = Shore(x, z) < -60 ? -9 : H(x, z); } });
        var tri = new int[n * n * 6]; for (int i = 0, t = 0; i < n; i++) for (int j = 0; j < n; j++, t += 6) { int a = i * (n + 1) + j, b = a + n + 1; tri[t] = a; tri[t + 1] = a + 1; tri[t + 2] = b; tri[t + 3] = b; tri[t + 4] = a + 1; tri[t + 5] = b + 1; }
        int all = chunksX * chunks; var vs = new Vector3[all][]; var ns = new Vector3[all][]; var cs = new Color[all][]; var ms = new Vector4[all][]; var bs = new Vector4[all][];
        Parallel.For(0, all, q =>
        {
            int ci = q / chunks * n, cj = q % chunks * n; if (Shore(ci * step + X0 + 50, cj * step - HalfZ + 50) < -140) return; var v = new Vector3[(n + 1) * (n + 1)]; var nn = new Vector3[v.Length]; var col = new Color[v.Length]; var mix = new Vector4[v.Length]; var bio = new Vector4[v.Length];
            for (int i = 0; i <= n; i++)
                for (int j = 0; j <= n; j++)
                {
                    int gi = ci + i + 1, gj = cj + j + 1, k = i * (n + 1) + j; float x = (gi - 1) * step + X0, z = (gj - 1) * step - HalfZ, h = hs[gi * E + gj];
                    v[k] = new Vector3(x, h, z); nn[k] = new Vector3(hs[(gi - 1) * E + gj] - hs[(gi + 1) * E + gj], 2 * step, hs[gi * E + gj - 1] - hs[gi * E + gj + 1]).normalized;
                    col[k] = Col(x, z, h, 1 - nn[k].y + (nn[k].y < .85f ? .3f : 0), out mix[k], out bio[k]);
                }
            vs[q] = v; ns[q] = nn; cs[q] = col; ms[q] = mix; bs[q] = bio;
        });
        var mesh = new Mesh[all]; var id = new int[all];
        for (int q = 0; q < all; q++) { if (vs[q] == null) continue; var m = new Mesh { name = "Ground" }; m.vertices = vs[q]; m.normals = ns[q]; m.colors = cs[q]; m.triangles = tri; m.SetUVs(0, ms[q]); m.SetUVs(1, bs[q]); m.RecalculateBounds(); mesh[q] = m; id[q] = m.GetInstanceID(); }
        Parallel.For(0, all, q => { if (vs[q] != null) Physics.BakeMesh(id[q], false); });      // 碰撞先在多個執行緒算好
        for (int q = 0; q < all; q++) { if (vs[q] == null) continue; var go = new GameObject("Ground"); go.transform.SetParent(root); go.layer = Art.StaticLayer; go.AddComponent<MeshFilter>().sharedMesh = mesh[q]; go.AddComponent<MeshRenderer>().sharedMaterial = Style.Ground; go.AddComponent<MeshCollider>().sharedMesh = mesh[q]; }
        Chart(hs, EX, E, step); WaterPlane();
    }

    /// <summary>這個位置屬於哪一省：看最近的據點，邊界加一點彎曲。國界外回傳 -1。</summary>
    static int ProvAt(float x, float z, int isle)
    {
        float a = x + (Mathf.PerlinNoise(x * .012f + 31, z * .012f + 12) - .5f) * 90, b = z + (Mathf.PerlinNoise(x * .012f + 62, z * .012f + 47) - .5f) * 90, best = 1e12f; int k = -1;
        foreach (var s in Sites) { if (s.isle != isle) continue; float dx = s.c.x - a, dz = s.c.y - b, d = dx * dx + dz * dz; if (d < best) { best = d; k = s.prov; } } return k;
    }
    /// <summary>各省名稱在地圖上的位置。</summary>
    public static Vector2[] ProvPos;

    /// <summary>大地圖與小地圖用的底圖：國界外的土地顏色較淡。</summary>
    void Chart(float[] hs, int EX, int E, float step)
    {
        const int n = 1440, w = 1944; var px = new Color32[w * n];
        var pv = new sbyte[w * n]; var korea = Sites.First(s => s.name == "京城").c; Parallel.For(0, n, j =>
        {
            float z = ((j + .5f) / n * 2 - 1) * HalfZ; for (int i = 0; i < w; i++) { float x = MidX + ((i + .5f) / w * 2 - 1) * HalfX; pv[j * w + i] = -1; if (Shore(x, z) < 2) continue; int isle = Isle(x, z); if (isle > 0 || Inside(border, x, z)) pv[j * w + i] = (sbyte)ProvAt(x, z, isle); else if (x > korea.x - 330 && z < korea.y + 330 + (Mathf.PerlinNoise(x * .02f, 7) - .5f) * 60 && z > korea.y - 420) { int k = ProvAt(x, z, 0); if (ChinaData.Prov[k] == "朝鮮") pv[j * w + i] = (sbyte)k; } }
        });
        var sum = new Vector3[ChinaData.Prov.Length]; for (int j = 0; j < n; j += 4) for (int i = 0; i < w; i += 4) { int k = pv[j * w + i]; if (k >= 0) sum[k] += new Vector3(MidX + ((i + .5f) / w * 2 - 1) * HalfX, ((j + .5f) / n * 2 - 1) * HalfZ, 1); }
        ProvPos = new Vector2[sum.Length]; for (int k = 0; k < sum.Length; k++) if (sum[k].z > 0) ProvPos[k] = V(sum[k].x / sum[k].z, sum[k].y / sum[k].z);
        Parallel.For(0, n, j =>
        {
            float z = ((j + .5f) / n * 2 - 1) * HalfZ; float At(float x, float y) { int a = Mathf.Clamp((int)((x - MidX + HalfX) / step + 1.5f), 0, EX - 1), b = Mathf.Clamp((int)((y + HalfZ) / step + 1.5f), 0, E - 1); return hs[a * E + b]; }
            for (int i = 0; i < w; i++)
            {
                float x = MidX + ((i + .5f) / w * 2 - 1) * HalfX, h = At(x, z), s = Shore(x, z); Color c;
                if (h < Water) c = s < 12 ? Color.Lerp(new Color(.42f, .57f, .62f), new Color(.27f, .41f, .52f), SS(-10, -260, s)) : new Color(.33f, .47f, .56f);
                else
                {
                    c = Col(x, z, h, Mathf.Abs(At(x + step, z) - h) * .2f, out _) * Mathf.Clamp(.88f + (h - At(x - step, z + step)) * .09f, .55f, 1.35f);
                    float b = Signed(border, x, z); bool sea = Mathf.Abs(b) > s + 4; if (b < 0 && pv[j * w + i] < 0 && Isle(x, z) == 0) c = Color.Lerp(c, new Color(.72f, .69f, .62f), .62f); if (Mathf.Abs(b) < 3.2f && !sea && s > 14) c = new Color(.6f, .16f, .12f);
                }
                int me = pv[j * w + i]; if (me >= 0) { bool edge = false; for (int q = 1; q <= 2; q++) { int r = i + q < w ? pv[j * w + i + q] : me, u = j + q < n ? pv[(j + q) * w + i] : me; edge |= r >= 0 && r != me || u >= 0 && u != me; } if (edge) c = Color.Lerp(c, new Color(.2f, .14f, .1f), .62f); if (s > 6 && j + 2 < n && pv[(j + 2) * w + i] < 0 && ChinaData.Prov[me] == "朝鮮") c = new Color(.6f, .16f, .12f); }      // 省界；朝鮮北邊是地圖盡頭
                c.a = 1; px[j * w + i] = c;
            }
        });
        MapTex = new Texture2D(w, n, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp }; MapTex.SetPixels32(px); MapTex.Apply();
    }

    /// <summary>河和海共用一片水面，只有地面低於水面的地方看得到。</summary>
    void WaterPlane()
    {
        const int nx = 66, n = 52; const float s = 100; var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
        for (int i = 0; i <= nx; i++) for (int j = 0; j <= n; j++) { float x = MidX + (i - nx / 2) * s, z = (j - n / 2) * s; v.Add(new Vector3(x, Water, z)); c.Add(Color.Lerp(new Color(.22f, .33f, .33f, .8f), new Color(.07f, .22f, .34f, 1), SS(40, -90, Shore(x, z)))); }
        for (int i = 0; i < nx; i++) for (int j = 0; j < n; j++) { int a = i * (n + 1) + j, b = a + n + 1; t.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 }); }
        MeshObject("Water", v.ToArray(), null, c.ToArray(), t.ToArray(), Art.Water, false).transform.SetParent(null);
        float bx = nx * s / 2, bz = n * s / 2; var deep = abyss; var soil = MeshObject("Seabed", new[] { new Vector3(MidX - bx, -9.3f, -bz), new Vector3(MidX - bx, -9.3f, bz), new Vector3(MidX + bx, -9.3f, -bz), new Vector3(MidX + bx, -9.3f, bz) }, null, new[] { deep, deep, deep, deep }, new[] { 0, 1, 2, 2, 1, 3 }, Style.Ground, false); soil.transform.SetParent(null); var mud4 = new Vector4(1, 0, 0, 0); soil.GetComponent<MeshFilter>().sharedMesh.SetUVs(0, new[] { mud4, mud4, mud4, mud4 });      // 遠海沒有地形，用一片海床墊底
    }
}
