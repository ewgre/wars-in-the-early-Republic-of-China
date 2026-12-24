using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>會戰場地的種類：密林、廢村巷戰、古廟遺跡、叢林、沙漠土城。</summary>
public enum FieldKind { Woods, Street, Ruins, Jungle, MudTown, Trench }

/// <summary>矮掩體：士兵可以躲在後面，從上面開槍。along 是牆的方向，half 是半長。</summary>
public class Cover { public Vector3 p, along; public float half; public Npc user; }

/// <summary>沙丘、叢林、會戰場地的廢墟，以及長城。</summary>
public partial class World
{
    /// <summary>順序和 ChinaData.FieldName 一樣。</summary>
    public static readonly FieldKind[] Kinds = { FieldKind.Street, FieldKind.Ruins, FieldKind.Trench, FieldKind.Woods, FieldKind.Trench, FieldKind.Trench, FieldKind.Ruins, FieldKind.Jungle, FieldKind.Street, FieldKind.Jungle, FieldKind.Ruins, FieldKind.Woods, FieldKind.Ruins, FieldKind.Ruins, FieldKind.MudTown, FieldKind.MudTown, FieldKind.MudTown, FieldKind.Jungle, FieldKind.Woods };
    public static readonly string[] KindName = { "密林", "巷戰", "遺跡", "叢林", "沙漠土城", "壕溝" };
    public static readonly List<Cover>[] Covers = new List<Cover>[19]; const float Rubbled = 47;
    static bool Built(int i) => Kinds[i] == FieldKind.Street || Kinds[i] == FieldKind.Ruins || Kinds[i] == FieldKind.MudTown || Kinds[i] == FieldKind.Trench;
    public static bool BuiltAt(int i) => Built(i);
    /// <summary>這裡是第幾個會戰場地；不是就回傳 -1。</summary>
    public static int FieldAt(Vector3 p, float r = 95) { for (int i = 0; i < Fields.Length; i++) { float x = p.x - Fields[i].x, z = p.z - Fields[i].y; if (x * x + z * z < r * r) return i; } return -1; }

    /// <summary>叢林有多密，0 到 1：兩廣、雲南、福建、台灣一帶，一塊一塊的。</summary>
    public static float Jungle(float x, float z)
    {
        float j = SS(-740, -980, z) * SS(-1080, -860, x); if (j > 0) j *= .2f + .8f * SS(.36f, .56f, Mathf.PerlinNoise(x * .009f + 5, z * .009f + 9));
        if (fieldAt != null) foreach (var f in fieldAt[CellOf(x, z)]) if (f.z > 1.5f) { float dx = x - f.x, dz = z - f.y; j = Mathf.Max(j, 1 - SS(70, 95, Mathf.Sqrt(dx * dx + dz * dz))); }
        return j;
    }

    /// <summary>沙丘：一道道被風吹成的長脊，離開道路才隆起來。</summary>
    static float Dunes(float x, float z, float road)
    {
        if (z < 200 || x > 500 || road < 10) return 0; float d = SS(.5f, .85f, Climate(x, z).x) * SS(10, 40, road); if (d <= 0) return 0;
        float u = x * .8f + z * .6f, v = z * .8f - x * .6f, r = 1 - Mathf.Abs(Mathf.PerlinNoise(u * .021f + 40, v * .0075f + 10) * 2 - 1); return d * (Mathf.Pow(Mathf.Clamp01(r), 2.4f) * 7.5f - 1);
    }

    // ------------------------------------------------------------ 會戰場地
    void Battlefields()
    {
        for (int i = 0; i < Fields.Length; i++)
        {
            Covers[i] = new List<Cover>(); if (!Built(i) && Kinds[i] != FieldKind.Jungle) continue; var c = Fields[i]; var cover = Covers[i]; var r = new System.Random(900 + i * 17); float F(float a, float b) => a + (float)r.NextDouble() * (b - a); float yaw = F(0, 360); var rot = Quaternion.Euler(0, yaw, 0);
            bool P(string m, float x, float z, float a, float clear = 0)
            {
                var q = rot * new Vector3(x, 0, z); float wx = c.x + q.x, wz = c.y + q.z; if (RoadDist(wx, wz) < 6.5f || RiverDist(wx, wz) < 18 || Shore(wx, wz) < 20) return false;
                if (clear > 0) { Physics.SyncTransforms(); if (Physics.CheckSphere(At(wx, wz) + Vector3.up * (clear + .7f), clear, Art.StaticMask)) return false; }
                var go = Put(m, wx, wz, a + yaw, m == "Sandbag" ? .05f : .12f);
                if (m == "Sandbag" || m == "RuinLow" || m == "RuinLowM" || m == "Rubble") cover.Add(new Cover { p = At(wx, wz), along = go.transform.right, half = m == "Rubble" ? 1.1f : 1.6f }); return true;
            }
            switch (Kinds[i])
            {
                case FieldKind.Street:      // 廢村：一條大街、縱橫窄巷，房子多半燒塌了，可以從前門穿到後門
                    for (int a = -4; a < 4; a++) for (int b = -4; b < 4; b++)
                        {
                            float x = (a + .5f) * 13 + (a < 0 ? -2.5f : 2.5f), z = (b + .5f) * 13, q = F(0, 1); if (new Vector2(x, z).magnitude > Rubbled) continue; float face = a == -1 ? 90 : a == 0 ? -90 : b % 2 == 0 ? 0 : 180;
                            if (q < .5f) P(q < .27f ? "RuinHouse" : "RuinHouseB", x, z, face); else if (q < .62f) P("House", x, z, face); else if (q < .72f) P("Hut", x, z, face); else if (q < .86f) { P("RuinWall", x, z + 1.5f, face); P("Rubble", x + 1, z - 2, F(0, 180)); } else { P("RuinLow", x, z, F(0, 180)); P("Crate", x + 2.5f, z + 1, F(0, 90)); P("Hay", x - 2.6f, z - 1.5f, 0); }
                        }
                    for (int k = 0; k < 7; k++) P("Sandbag", k % 2 == 0 ? -2.4f : 2.4f, -36 + k * 12, 0, .8f);
                    for (int k = 0; k < 26; k++) P(k % 3 == 0 ? "Rubble" : k % 3 == 1 ? "RuinLow" : "Crate", Mathf.Round(F(-3, 3)) * 13 + F(-1, 1), F(-42, 42), F(0, 1) < .5f ? 0 : 90, 1.1f);
                    break;
                case FieldKind.Ruins:       // 古廟：兩座石門、兩排斷柱、殘牆圍出院子、一座破塔
                    P("RuinArch", 0, 34, 0); P("RuinArch", 0, -34, 180); P("Stupa", 27, 22, 20); if (F(0, 1) < .6f) P("Stupa", -28, -20, 70);
                    foreach (int sx in new[] { -1, 1 }) for (int k = 0; k < 5; k++) P("RuinColumn", sx * 7.5f, -18 + k * 9, F(0, 360));
                    foreach (int sz in new[] { -1, 1 }) for (int k = -3; k <= 3; k++) if (k != 0 && F(0, 1) < .8f) P("RuinWall", k * 9.5f + (k > 0 ? 1.5f : -1.5f), sz * 34, F(0, 1) < .5f ? 0 : 180);
                    foreach (int sx in new[] { -1, 1 }) for (int k = -3; k <= 3; k++) if (F(0, 1) < .62f) P("RuinWall", sx * 35, k * 9.2f, 90);
                    P("RuinHouse", -19, 12, 90, 3); P("RuinHouse", 19, -9, -90, 3); for (int k = 0; k < 24; k++) P(k % 3 == 2 ? "Rubble" : "RuinLow", F(-31, 31), F(-40, 40), Mathf.Round(F(0, 4)) * 45, 1.2f);
                    break;
                case FieldKind.MudTown:     // 沙漠土城：夯土屋、佛塔、外圍雅丹土墩
                    for (int a = -3; a < 3; a++) for (int b = -3; b < 3; b++) { float x = (a + .5f) * 15, z = (b + .5f) * 14.5f, q = F(0, 1); if (new Vector2(x, z).magnitude > Rubbled - 3) continue; if (q < .6f) P("RuinMud", x, z, Mathf.Round(F(0, 4)) * 90); else if (q < .85f) P("RuinWallM", x, z, F(0, 1) < .5f ? 0 : 90); }
                    P("Stupa", 0, 0, 0, 2.2f); for (int k = 0; k < 9; k++) { float a = k * .7f + F(0, .3f), d = F(46, 56); P("Yardang", Mathf.Cos(a) * d, Mathf.Sin(a) * d, F(0, 360), 2); } for (int k = 0; k < 26; k++) P(k % 4 == 3 ? "Rubble" : "RuinLowM", F(-40, 40), F(-40, 40), Mathf.Round(F(0, 4)) * 45, 1.2f);
                    break;
                case FieldKind.Trench: MakeDig(Digs.First(d => d.field == i), cover); break;
                case FieldKind.Jungle:      // 叢林裡只剩幾道老寨牆
                    P("Stupa", F(-12, 12), F(-12, 12), 30); for (int k = 0; k < 14; k++) P(k % 3 == 0 ? "RuinWall" : k % 3 == 1 ? "RuinLow" : "Rock", F(-40, 40), F(-40, 40), F(0, 180), 1.4f);
                    break;
            }
        }
        Physics.SyncTransforms();
    }

    // ------------------------------------------------------------ 樹種與叢林
    /// <summary>依氣候換掉原本的樹；h 是 0 到 99 的固定亂數。</summary>
    static string Species(string k, float x, float z, Vector3 cl, int h)
    {
        if (cl.x > .45f) return k == "Rock" ? (h < 30 && cl.x > .6f ? "Yardang" : k) : h < 45 ? "DeadTree" : h < 80 ? "Poplar" : "Rock";
        if (k == "Rock" || Jungle(x, z) < .3f) return k; return h < 34 ? "Palm" : h < 58 ? "Bamboo" : h < 80 ? "Banyan" : "TreeB";
    }
    GameObject Plant(string k, float x, float z, float yaw, float scale)
    {
        if (!Web.On && k != "Yardang" && k != "Banana") Undergrowth(k, x, z, yaw, scale); bool rock = k == "Rock" || k == "Yardang"; var go = Put(k, x, z, yaw, .1f, rock, null, scale); if (rock || k == "Banana") return go;
        var c = go.AddComponent<CapsuleCollider>(); c.radius = k == "Bamboo" ? .7f : k == "Banyan" ? .5f : .3f; c.height = 5; c.center = Vector3.up * 2; return go;
    }

    /// <summary>樹腳邊的灌木、蕨叢，石頭旁的小石頭；純裝飾，不擋路。位置由樹的角度決定，不動用共用的亂數。</summary>
    void Undergrowth(string k, float x, float z, float yaw, float scale)
    {
        int h = Mathf.Abs(Mathf.RoundToInt(yaw * 37 + x * 3 + z * 7)); if (h % 10 > 4) return; var cl = Climate(x, z); bool wet = Jungle(x, z) > .25f;
        for (int i = 0, n = 1 + h % 3; i < n; i++)
        {
            float a = yaw + i * 2.3f, d = (k == "Rock" ? 1.9f : 1.1f) + (h >> i & 3) * .5f, px = x + Mathf.Cos(a) * d, pz = z + Mathf.Sin(a) * d; if (RoadDist(px, pz) < 5 || RiverDist(px, pz) < 13) continue;
            bool stone = k == "Rock" && i > 0; Arch.Prop(stone ? "Rock" : "Shrub", At(px, pz) - Vector3.up * (stone ? .1f : .04f), yaw + i * 77, root, false, stone ? h + i : wet ? 1 : cl.x > .35f || cl.y > .45f ? 3 : (h + i) % 3 == 1 ? 2 : (h + i) % 3, stone ? .22f + (h % 7) * .03f : (.75f + (h % 5) * .12f) * Mathf.Clamp(scale, .8f, 1.3f));
        }
    }
    void JungleTrees()
    {
        var r = new System.Random(88); float F(float a, float b) => a + (float)r.NextDouble() * (b - a); int made = 0;
        for (int i = 0; i < 60000 && made < 3000; i++)
        {
            float x = F(-1080, 2000), z = F(-1960, -700), d = F(.12f, 1), j = Jungle(x, z); if (j < d || RoadDist(x, z) < 8 || RiverDist(x, z) < 17 || Shore(x, z) < 26 || OnWall(x, z)) continue;
            int f = FieldAt(new Vector3(x, 0, z), 58); if (f >= 0 && (Kinds[f] != FieldKind.Jungle || F(0, 1) < .5f)) continue; bool near = false; foreach (var s in siteAt[CellOf(x, z)]) if (Vector2.Distance(s.c, V(x, z)) < s.r * 1.25f) near = true; if (near) continue;
            float q = F(0, 1), h = H(x, z); if (h > 38) continue; Plant(q < .38f ? "Banana" : q < .6f ? "Palm" : q < .82f ? "Bamboo" : q < .92f ? "Banyan" : "TreeB", x, z, F(0, 360), F(.8f, 1.3f)); made++;
        }
        for (int i = 0; i < Fields.Length; i++) if (Kinds[i] == FieldKind.Jungle) for (int k = 0; k < 90; k++)      // 叢林戰場的植物更密
                { float a = F(0, 6.28f), d = Mathf.Sqrt(F(.01f, 1)) * 86, x = Fields[i].x + Mathf.Cos(a) * d, z = Fields[i].y + Mathf.Sin(a) * d; if (RoadDist(x, z) < 8 || RiverDist(x, z) < 17) continue; Plant(k % 5 < 2 ? "Banana" : k % 5 == 2 ? "Palm" : k % 5 == 3 ? "Bamboo" : "Banyan", x, z, F(0, 360), F(.85f, 1.35f)); }
        Debug.Log($"WORLD 叢林 {made} 棵");
    }

    // ------------------------------------------------------------ 長城
    static readonly HashSet<Vector2Int> wallCells = new HashSet<Vector2Int>(); static bool OnWall(float x, float z) => wallCells.Contains(new Vector2Int(Mathf.FloorToInt(x / 8), Mathf.FloorToInt(z / 8)));
    /// <summary>城牆頂上走道的中線；Ramps 是坍塌成斜坡、可以走上去的地方（起點、往上的方向）。</summary>
    public static readonly List<Vector3> WallTop = new List<Vector3>(); public static readonly List<(Vector3 at, Vector3 dir)> Ramps = new List<(Vector3, Vector3)>();

    void GreatWall()
    {
        WallTop.Clear(); Ramps.Clear(); wallCells.Clear();
        Rampart(new[] { V(1000, 1119), V(930, 1112), V(870, 1108), V(800, 1160), V(735, 1192), V(650, 1238), V(560, 1262), V(462, 1275) }, false); Rampart(new[] { V(462, 1275), V(400, 1286), V(325, 1266), V(250, 1248), V(170, 1256), V(90, 1240), V(10, 1228) }, false);
        Rampart(new[] { V(-1162, 862), V(-1090, 880), V(-1010, 850), V(-930, 826), V(-850, 790), V(-780, 748), V(-710, 730) }, true);
        if (MapTex && !Web.On) { foreach (var p in WallTop) { int u = (int)((p.x - MidX + HalfX) / (HalfX * 2) * MapTex.width), v = (int)((p.z + HalfZ) / (HalfZ * 2) * MapTex.height); for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++) MapTex.SetPixel(u + a, v + b, new Color(.27f, .22f, .19f)); } MapTex.Apply(); }      // 大地圖上畫出長城
    }

    void Rampart(Vector2[] path, bool mud)
    {
        const float Step = 2, High = 6.4f, Ramp = 16; var p = new List<Vector2>(); float left = 0;
        for (int i = 0; i + 1 < path.Length; i++)      // 平滑曲線，每 2 公尺取一點
        {
            Vector2 a = path[Mathf.Max(0, i - 1)], b = path[i], c = path[i + 1], d = path[Mathf.Min(path.Length - 1, i + 2)]; float len = (c - b).magnitude;
            for (; left < len; left += Step) { float t = left / len, t2 = t * t, t3 = t2 * t; p.Add(.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t2 + (3 * b - a - 3 * c + d) * t3)); } left -= len;
        }
        int n = p.Count; if (n < 20) return; var dir = new Vector2[n]; var ground = new float[n]; var far = new float[n];
        for (int i = 0; i < n; i++)
        {
            dir[i] = (p[Mathf.Min(n - 1, i + 1)] - p[Mathf.Max(0, i - 1)]).normalized; ground[i] = H(p[i].x, p[i].y); int gap = (i + 23) % 74; bool cut = RoadDist(p[i].x, p[i].y) < 9 || RiverDist(p[i].x, p[i].y) < 17 || Shore(p[i].x, p[i].y) < 22 || gap < 4 || i == 0 || i == n - 1 || FieldAt(At(p[i].x, p[i].y), 66) >= 0;
            foreach (var s in siteAt[CellOf(p[i].x, p[i].y)]) if (Vector2.Distance(s.c, p[i]) < s.r + 3) cut = true; far[i] = cut ? 0 : 1e6f;
        }
        for (int i = 1; i < n; i++) far[i] = Mathf.Min(far[i], far[i - 1] + Step); for (int i = n - 2; i >= 0; i--) far[i] = Mathf.Min(far[i], far[i + 1] + Step);
        var top = new float[n]; var half = new float[n]; bool Tower(int i) { int k = (i + 23) % 74; return k >= 38 && k <= 42 && far[i] > 26; }
        for (int i = 0; i < n; i++) { float g = 0; int m = 0; for (int k = -4; k <= 4; k++) if (i + k >= 0 && i + k < n) { g += ground[i + k]; m++; } g /= m; top[i] = Mathf.Lerp(ground[i] - .15f, Mathf.Max(g, ground[i] - 1) + High, far[i] / Ramp); half[i] = Tower(i) ? 4.6f : 2.7f; }
        for (int i = 1; i + 1 < n; i++) if (far[i] == Step && far[i + 1] > Step) Ramps.Add((At(p[i].x, p[i].y), new Vector3(dir[i].x, 0, dir[i].y))); else if (far[i] == Step && far[i - 1] > Step) Ramps.Add((At(p[i].x, p[i].y), new Vector3(-dir[i].x, 0, -dir[i].y)));
        var mat = Stonework.Rampart(mud); var v = new List<Vector3>(); var nn = new List<Vector3>(); var uv = new List<Vector2>(); var rel = new List<Vector2>(); var tri = new List<int>();
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 face, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, float low)
        {
            var w = Vector3.Cross(b - a, c - a).normalized; if (w.sqrMagnitude < .5f) w = Vector3.Cross(c - a, d - a).normalized; bool flip = Vector3.Dot(w, face) < 0; if (flip) w = -w; int o = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); uv.Add(ua * .25f); uv.Add(ub * .25f); uv.Add(uc * .25f); uv.Add(ud * .25f); foreach (var q in new[] { a, b, c, d }) { nn.Add(w); rel.Add(new Vector2(0, q.y - low)); }
            if (flip) tri.AddRange(new[] { o, o + 2, o + 1, o, o + 3, o + 2 }); else tri.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
        }
        void Block(Vector3 c, Vector3 f, Vector3 r, float l, float w, float y0, float y1, float low)      // c 是中心，f 方向長 l、r 方向寬 w
        {
            Vector3 C(int a, int b, float y) { var q = c + f * (a * l / 2) + r * (b * w / 2); q.y = y; return q; } float h = y1 - y0;
            foreach (int s in new[] { -1, 1 }) { Quad(C(s, -1, y0), C(s, 1, y0), C(s, 1, y1), C(s, -1, y1), f * s, V(0, 0), V(w, 0), V(w, h), V(0, h), low); Quad(C(-1, s, y0), C(1, s, y0), C(1, s, y1), C(-1, s, y1), r * s, V(0, 0), V(l, 0), V(l, h), V(0, h), low); }
            Quad(C(-1, -1, y1), C(1, -1, y1), C(1, 1, y1), C(-1, 1, y1), Vector3.up, V(0, 0), V(l, 0), V(l, w), V(0, w), low); Quad(C(-1, -1, y0), C(1, -1, y0), C(1, 1, y0), C(-1, 1, y0), Vector3.down, V(0, 0), V(l, 0), V(l, w), V(0, w), low);
        }
        void Flush()
        {
            if (v.Count == 0) return; var m = new Mesh { name = "GreatWall" }; m.SetVertices(v); m.SetNormals(nn); m.SetUVs(0, uv); m.SetUVs(1, rel); m.SetTriangles(tri, 0); m.RecalculateTangents(); m.RecalculateBounds(); var go = new GameObject("GreatWall"); go.transform.SetParent(root); go.layer = Art.StaticLayer; go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<MeshRenderer>().sharedMaterial = mat; go.AddComponent<MeshCollider>().sharedMesh = m;
            v.Clear(); nn.Clear(); uv.Clear(); rel.Clear(); tri.Clear();
        }
        for (int i = 0; i + 1 < n; i++)
        {
            if (far[i] + far[i + 1] <= 0) { Flush(); continue; } Vector3 f = new Vector3(dir[i].x, 0, dir[i].y), r = new Vector3(f.z, 0, -f.x), f2 = new Vector3(dir[i + 1].x, 0, dir[i + 1].y), r2 = new Vector3(f2.z, 0, -f2.x); if (r.z < 0) { r = -r; r2 = -r2; }      // r 朝北，垛口在北面
            Vector3 a = new Vector3(p[i].x, top[i], p[i].y), b = new Vector3(p[i + 1].x, top[i + 1], p[i + 1].y); float s0 = i * Step, s1 = s0 + Step, low = Mathf.Min(ground[i], ground[i + 1]), foot = low - 2.2f; if (far[i] > 0) WallTop.Add(a);
            for (int k = -5; k <= 5; k++) { var q = a + r * k; wallCells.Add(new Vector2Int(Mathf.FloorToInt(q.x / 8), Mathf.FloorToInt(q.z / 8))); }
            foreach (int sd in new[] { -1, 1 })
            {
                Vector3 u0 = a + r * (sd * half[i]), u1 = b + r2 * (sd * half[i + 1]), d0 = u0 + r * (sd * .55f), d1 = u1 + r2 * (sd * .55f); d0.y = d1.y = foot; Quad(d0, d1, u1, u0, r * sd, V(s0, 0), V(s1, 0), V(s1, u1.y - foot), V(s0, u0.y - foot), low);
                if (far[i] < Ramp || far[i + 1] < Ramp) continue; float ph = sd > 0 ? (i % 2 == 0 ? 1.75f : .85f) : .8f; var m = (u0 + u1) / 2 - r * (sd * .24f); Block(m, (u1 - u0).normalized, r, Step + .06f, .48f, Mathf.Min(u0.y, u1.y) - .3f, m.y + ph, low);      // 垛口與女牆
            }
            Quad(a - r * half[i], a + r * half[i], b + r2 * half[i + 1], b - r2 * half[i + 1], Vector3.up, V(-half[i], s0), V(half[i], s0), V(half[i + 1], s1), V(-half[i + 1], s1), low);
            if (Mathf.Abs(half[i] - half[i + 1]) > .5f) foreach (int sd in new[] { -1, 1 }) { bool wide = half[i] > half[i + 1]; var c = wide ? a : b; var q = wide ? r : r2; var face = wide ? f : -f; Vector3 x0 = c + q * (sd * 2.7f), x1 = c + q * (sd * 5.1f), y0 = x0, y1 = x1; y0.y = y1.y = foot; Quad(y0, y1, x1, x0, face, V(0, 0), V(2.4f, 0), V(2.4f, c.y - foot), V(0, c.y - foot), low); }
            if (Tower(i) && (i + 23) % 74 == 40)      // 敵樓：四根墩子撐著平台，底下照樣可以通過
            {
                float t0 = a.y, t1 = a.y + 3.5f; foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) Block(a + f * (sx * 3.1f) + r * (sz * 3.7f), f, r, 1.3f, 1.3f, t0 - .8f, t1, low); Block(a, f, r, 8.4f, 9.4f, t1, t1 + .55f, low);
                for (int k = -2; k <= 2; k++) foreach (int e in new[] { -1, 1 }) { Block(a + f * (k * 1.8f) + r * (e * 4.4f), f, r, 1, .5f, t1 + .5f, t1 + 1.5f, low); Block(a + r * (k * 2f) + f * (e * 3.9f), f, r, .5f, 1.1f, t1 + .5f, t1 + 1.5f, low); }
            }
            if (i % 24 == 23) Flush();
        }
        Flush();
    }
}

public partial class Npc
{
    Cover hide; float coverT, runT; public static int TookCover;
    /// <summary>叢林裡看不遠：草木越密，發現敵人的距離越短。</summary>
    float Sight => World.Jungle(transform.position.x, transform.position.z) > .5f ? .62f : 1;

    /// <summary>有槍的人在會戰場地會找附近的矮牆，躲到背對敵人的那一側再開槍。回傳 true 表示正在跑過去。</summary>
    bool TakeCover(float dt, bool hold)
    {
        if (hold || w.flame || gun || charge || onWall || gate || Mounted || legend || duel || High(target)) return false; var me = transform.position; var foe = target.transform.position;
        Vector3 Spot(Cover c) { var n = new Vector3(c.along.z, 0, -c.along.x); if (Vector3.Dot(n, c.p - foe) < 0) n = -n; return c.p + n * 1.05f + c.along * Mathf.Clamp(Vector3.Dot(me - c.p, c.along), -c.half * .7f, c.half * .7f); }
        if ((coverT -= dt) <= 0)
        {
            coverT = Random.Range(2.5f, 4.5f); int f = World.FieldAt(me); if (hide != null && hide.user == this) hide.user = null; hide = null; if (f < 0 || World.Covers[f] == null) return false; float best = 13; Cover pick = null;
            foreach (var c in World.Covers[f]) { if (c.user && c.user != this && !c.user.dead) continue; var q = Spot(c); float d = Gap(q), e = Vector3.Distance(q, foe); if (d > best || e < 8 || e > 34 || Mathf.Abs(Vector3.Dot((foe - c.p).normalized, c.along)) > .8f) continue; best = d; pick = c; }
            if (pick == null) return false; hide = pick; hide.user = this; runT = 4; if (best > 1.2f) TookCover++;
        }
        if (hide == null || runT <= 0 || !hide.user) return false; runT -= dt; var at = Spot(hide); if (Gap(at) < .9f || !World.OnNav(at, 1.5f, out var s) || Gap(s) < .7f) { runT = 0; return false; } aiming = false; Go(s, 5.6f); Face(velocity, dt); return true;
    }
}