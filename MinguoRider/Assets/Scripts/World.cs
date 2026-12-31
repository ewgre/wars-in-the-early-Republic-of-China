using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

public enum SiteKind { Town, Village, Fort }

public partial class Site
{
    public string name; public int prov; public string Prov => ChinaData.Prov[prov]; public Vector2 c; public float r, h, half;      // half：城牆半寬，只有城鎮有
    /// <summary>0 小城 1 普通城 2 超大城；營寨與村莊是 -1。</summary>
    public int Size => kind != SiteKind.Town ? -1 : half < 50 ? 0 : half < 75 ? 1 : 2; public Fac owner; public SiteKind kind;
    public Transform cloth; public Quaternion clothRest; public float progress; public Fac capturer; public int recruits = 6; public float nextSpawn;
    public readonly List<int[]> stash = new List<int[]>(); public readonly List<int> store = new List<int>(), lost = new List<int>(); public int cash;      // 玩家留下的守軍、這裡的物品庫與存款
    public readonly int[] def = new int[6]; public float calm; public int building = -1, buildLeft; public float alert;      // 防禦工事
    public int gov, plot; public int[] govUnit;      // 縣長、叛變的密報
    public int tax = 1; public float loyalty = 60; public bool levied; public Vector3? tavern;
    public readonly List<Npc> garrison = new List<Npc>(); public readonly List<WallSeg> segs = new List<WallSeg>(); public float inside, ban; public int drinks, drinkDay;      // 可以炸開的牆段、內應的約定
    public Vector3 Pos => World.At(c.x, c.y);
    public Vector3 FlagPos => kind == SiteKind.Town ? World.At(c.x + 5.4f, c.y + 5.4f) : World.At(c.x, c.y);
    public bool filling, vault, fief; public int gen; public Fac home; public float hold;     // 原主、被外人佔著還能撐多久
    public bool live; public int troops = 10; public float fight, wave, seize; public int pool; public bool seized, pal; public Transform works; public Site parent; public int isle; public Vector2? dock; public Vector2 sea; public Vector2 PierAt(float d) => dock.Value + sea * d; public readonly List<Npc> npcs = new List<Npc>(); public readonly List<Horse> horses = new List<Horse>(); public readonly List<Vehicle> cars = new List<Vehicle>();
    /// <summary>建築樣式：0 中式、1 日本、2 台灣、3 朝鮮。</summary>
    public int East => home != Fac.Japan ? 0 : isle > 0 ? c.x < 1900 && c.y < -800 ? 2 : 1 : c.x > 1850 && c.y > 450 ? 3 : 0;
    /// <summary>比一般大城多出來的半徑，太遠才載入會看到城憑空出現。</summary>
    public float Extra => kind == SiteKind.Town ? Mathf.Max(0, half - 90) : 0;
    public bool Capturable => kind != SiteKind.Village; public bool Pill => kind == SiteKind.Fort && ChinaData.Pill.Contains(name);      // 有碉堡的據點
}

/// <summary>地形、道路、河流、城鎮配置、導航網格、日夜。</summary>
public partial class World : MonoBehaviour
{
    public static World I;
    public static float Hour = 8;
    public static Texture2D MapTex;
    public Light sun;
    Transform root;
    readonly List<Light> lamps = new List<Light>();
    Material sky;

    public static Vector3 At(float x, float z) => new Vector3(x, H(x, z), z);

    /// <summary>實際地面高度（含橋面、台階）。</summary>
    public static float Ground(Vector3 p)
    {
        if (Physics.Raycast(p + Vector3.up * 1.6f, Vector3.down, out var hit, 8, Art.StaticMask)) return hit.point.y;
        return H(p.x, p.z);
    }

    public void Build()
    {
        I = this;
        Random.InitState(1927);
        root = new GameObject("StaticWorld").transform;
        var clock = System.Diagnostics.Stopwatch.StartNew(); void Lap(string n) { Debug.Log($"WORLD {n} {clock.ElapsedMilliseconds} ms"); clock.Restart(); }
        Survey(); Lap("資料"); Terrain(); Lap("地形"); if (!Web.On) { RealmWork(0); Lap("勢力圖"); }
        foreach (var s in Sites) { if (s.kind == SiteKind.Village) Village(s); else if (s.kind == SiteKind.Fort) Fort(s); else Town(s); MakeFlag(s); }
        foreach (var b in Bridges) Put("Bridge", b.x, b.z, b.y, .0f, true, 0f);
        foreach (var h in Huts)       // 路邊茶棚
        {
            var f = Quaternion.Euler(0, h.y, 0); void Near(string m, float x, float z) { var p = f * new Vector3(x, 0, z); Put(m, h.x + p.x, h.z + p.z, h.y); }
            Near("Hut", 0, 0); Near("Stall", -7, 4); Near("Lamp", 5, 5); Near("Hay", 9, 0);
        }
        DressAll(); Lap("建築"); Battlefields(); Lap("戰場"); GreatWall(); Lap("長城"); Nature(); JungleTrees(); PacificBuild(); Lap("樹木"); Physics.SyncTransforms(); BuildNav(); Lap("導航");
        MakeSky();
    }

    GameObject MeshObject(string n, Vector3[] v, Vector3[] nn, Color[] c, int[] t, Material mat, bool collide)
    {
        var m = new Mesh { name = n };
        if (v.Length > 65000) m.indexFormat = IndexFormat.UInt32;
        m.vertices = v; m.colors = c; m.triangles = t;
        if (nn != null) m.normals = nn; else m.RecalculateNormals();
        m.RecalculateBounds();
        var go = new GameObject(n); go.transform.SetParent(root); go.layer = Art.StaticLayer;
        go.AddComponent<MeshFilter>().sharedMesh = m;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        if (collide) go.AddComponent<MeshCollider>().sharedMesh = m;
        return go;
    }

    // ------------------------------------------------------------ 擺放
    public GameObject Put(string model, float x, float z, float yaw, float sink = .05f, bool collide = true, float? y = null, float scale = 1)
    {
        var go = Art.Spawn(model, new Vector3(x, (y ?? H(x, z)) - sink, z), yaw, root, true);
        go.transform.localScale = Vector3.one * scale;
        Art.SetLayer(go, Art.StaticLayer);
        if (collide)
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        if (!Web.On) { placed.Add((model, go.transform.position, yaw)); if (scale == 1 || Arch.Flora(model)) Arch.Dress(go, model); }
        return go;
    }

    readonly List<(string m, Vector3 p, float yaw)> placed = new List<(string, Vector3, float)>();

    void LampAt(float x, float z)
    {
        Put("Lamp", x, z, 0);
        var l = new GameObject("LampLight").AddComponent<Light>();
        l.transform.position = At(x, z) + Vector3.up * 3.7f;
        l.type = LightType.Point; l.range = 14; l.color = new Color(1, .75f, .42f); l.intensity = 0; if (Web.On) l.renderMode = LightRenderMode.ForceVertex;
        lamps.Add(l);
    }

    static readonly string[] RowJ = { "Machiya", "Machiya", "Machiya" }, RowT = { "RedShop", "RedShop", "QilouA" }, RowK = { "Hanok", "ShopA", "Hanok" };
    void Town(Site site)
    {
        float ox = site.c.x, oz = site.c.y; bool north = site.c.y > 0, jp = site.home == Fac.Japan && site.isle > 0; int east = site.East; string home = east == 1 ? "JHouse" : east == 3 ? "Hanok" : "House", watch = east == 1 ? "JHouse" : east == 3 ? "Hanok" : "Diaolou"; string gate = north ? "Gate" : "GateFort";
        GameObject PutL(string m, float x, float z, float yaw, float sink = .05f, bool col = true) { var g = Put(m, ox + x, oz + z, yaw, sink, col); Stonework.Dress(g, m, north, jp); return g; }
        void Seg(GameObject g, Vector3 d) => site.segs.Add(new WallSeg { site = site, go = g, dir = d, o = Game.Along(site, d, g.transform.position) }); void LampL(float x, float z) => LampAt(ox + x, oz + z);
        float B = site.half; int seg = (int)(B / 10) - 1, shops = B < 50 ? 1 : B < 75 ? 3 : 6; int fn = Flip(site, 3), fs = Flip(site, 4); bool small = B < 50, huge = B > 75; bool Free(float x, float z, float r) => !Physics.CheckSphere(At(ox + x, oz + z) + Vector3.up * (r + .6f), r, Art.StaticMask);
        foreach (int s in new[] { -1, 1 })
        {
            if (s > 0) PutL(gate, 0, B, 0); else { PutL("Wall", -2.6f, -B, 180); PutL("Wall", 2.6f, -B, 180); }   // 南面是公署，不開城門
            PutL(gate, s * B, 0, s > 0 ? 90 : -90);
            for (int i = 0; i < seg; i++)
                foreach (int q in new[] { -1, 1 })
                {
                    float o = q * (12.3f + i * 10);
                    Seg(PutL("Wall", o, s * B, s > 0 ? 0 : 180), new Vector3(0, 0, s));
                    Seg(PutL("Wall", s * B, o, s > 0 ? 90 : -90), new Vector3(s, 0, 0));
                }
            foreach (int q in new[] { -1, 1 }) PutL("Tower", s * B, q * B, 0);
        }
        foreach (float o in Game.StairAt) { PutL("Stair", o, B, 0); PutL("Stair", B, -o, 90); PutL("Stair", -B, o, -90); }      // 上城牆的石階
        // 十字大街兩側店鋪，城越大街越長
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
            {
                PutL("Yanglou", sx * 15, sz * 12.6f, sz > 0 ? 180 : 0);
                string[] q = east == 1 ? RowJ : east == 2 ? RowT : east == 3 ? RowK : Row(site, north); int o = sx + sz * 2 + 6;
                for (int i = 0; i < shops; i++)
                    PutL(sx > 0 && sz < 0 && i == 0 ? "ShopA" : q[(i + o) % 3], sx * (25 + i * 8.6f), sz * 12, sz > 0 ? 180 : 0);
                for (int i = 0; i < shops; i++)
                    PutL(q[(i + o + 1) % 3], sx * 12, sz * (24.5f + i * 8.6f), sx > 0 ? -90 : 90);
                LampL(sx * 7.2f, sz * 7.2f);
                for (float k = 34; k < B - 8; k += 24) { PutL("Lamp", sx * k, sz * 6.6f, 0); PutL("Lamp", sx * 6.6f, sz * k, 0); }
            }
        site.tavern = At(ox + 25, oz - 5.8f);
        if (!small)
        {
            PutL("Yamen", 0, -B + 8.7f, 0); PutL("Stage", 0, -B + 22, 0); PutL(east == 1 ? B > 100 ? "TenshuB" : "Tenshu" : east == 2 ? "TaiOffice" : east == 3 ? "KPalace" : "Mansion", -37 * fn, 36, 180); if (east == 1) PutL("Torii", 0, B - 12, 0); if (east == 3) PutL("KGate", 0, B - 12, 0); PutL(watch, -46 * fn, 52, 180);
            PutL(east == 1 ? "JTemple" : "Temple", 36 * fn, 36, 180);
            foreach (var p in new[] { V(24, 48), V(48, 48), V(50, 28), V(24, 28) }) PutL("Willow", p.x * fn, p.y, Random.value * 360, .05f, false);
        }
        else { if (jp) PutL("Torii", 0, B - 10, 0); PutL("Barracks", 0, -B + 8, 0); PutL("Temple", (Web.On ? 30 : 27.5f) * fn, 30, 180); PutL("Diaolou", -31 * fn, 32, 180); }
        // 市集
        for (int i = 0; i < (small ? 2 : 4); i++) { PutL("Stall", fs * (24 + i * 7), -26, 180); if (!small) PutL("Stall", fs * (24 + i * 7), -36, 0); }
        if (!small)
        {
            PutL(home, 36 * fs, -48, 0); PutL(home, 25 * fs, -48, 0);
            PutL(home, -28 * fn, 52, 180);
            foreach (var p in new[] { V(-28, -28), V(-40, -28), V(-28, -48) }) PutL(home, p.x * fs, p.y, 0);
            PutL("Barracks", -44 * fs, -42, 90 * fs);
        }
        else PutL(home, -30 * fs, -31, 90 * fs);
        if (huge)      // 大城多一圈坊巷：一排排民宅、第二座廟、營房與碉樓
        {
            if (B > 100) { PutL("JTemple", 90, 86, 180); PutL("Pagoda", 88, -86, 0); PutL("Pagoda", -92, -86, 0); }
            PutL(east == 1 ? "Pagoda" : "Temple", -72, 66, 180); PutL(east == 1 ? "JTemple" : east == 3 ? "Temple" : "Mansion", 70, -62, 0); PutL("Barracks", 74, 60, -90); PutL("Barracks", -74, -64, 90); PutL(watch, 78, -34, 0); PutL(watch, -78, 34, 180);
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
                for (float x = 24; x < B - 9; x += 12.5f) for (float z = 24; z < B - 9; z += 13.5f)
                    if ((x > 56 || z > 58) && Free(sx * x, sz * z, 5.2f)) { int mix = (int)(x + z * 1.3f) % 3; PutL(east == 1 && mix == 0 ? "Machiya" : east == 2 && mix > 0 ? mix == 1 ? "RedShop" : "JHouse" : home, sx * x, sz * z, sz > 0 ? 180 : 0); Physics.SyncTransforms(); }
        }
        for (int i = 0; i < 26 + (huge ? 34 : 0) - (small ? 12 : 0); i++)
        {
            float x = Random.Range(20f, B - 7) * (Random.value < .5f ? -1 : 1), z = Random.Range(20f, B - 7) * (Random.value < .5f ? -1 : 1);
            if (Physics.CheckSphere(At(ox + x, oz + z) + Vector3.up * 1.2f, 1.0f, Art.StaticMask)) continue;
            PutL(Random.value < .5f ? "Crate" : "Jar", x, z, Random.value * 90);
        }
        PutL("Rickshaw", 8, 30, 20, .05f, false); PutL("Rickshaw", -8.5f, -22, 200, .05f, false);
    }

    void Village(Site s)
    {
        int built = 0; bool jp = s.East == 1; bool Lane(float x, float z, float w) { if (!s.dock.HasValue) return false; var d = V(x, z) - s.c; float k = Vector2.Dot(d, s.sea); return k > 0 && Mathf.Abs(d.x * s.sea.y - d.y * s.sea.x) < w; }      // 往碼頭的路要空出來
        if (s.dock.HasValue)
        {
            var e = s.dock.Value; float yaw = Mathf.Atan2(s.sea.x, s.sea.y) * Mathf.Rad2Deg; Put("Pier", e.x, e.y, yaw, 0, true, PierY); var side = V(s.sea.y, -s.sea.x);
            for (int i = 0; i < 3; i++) { var q = e - s.sea * (6 + i * 3) + side * (i % 2 == 0 ? 11 + i * 3 : -13); if (RoadDist(q.x, q.y) > 5) Put("Net", q.x, q.y, yaw + i * 25); }
            for (int i = 0; i < 4; i++) { var q = e - s.sea * 3 + side * (i < 2 ? 4.5f + i * 1.3f : -4.5f - (i - 2) * 1.3f); Put(i % 2 == 0 ? "Crate" : "Jar", q.x, q.y, i * 30); }
            if (jp) { var q = e - s.sea * 8; if (RoadDist(q.x, q.y) > 7) Put("Torii", q.x, q.y, yaw); }
        }
        string[] b = { "Hut", "House", "Hut", "Hut", "House", "Hut", "Hut", "Hut" };
        for (int i = 0; i < 9; i++)
        {
            float a = i / 9f * Mathf.PI * 2 + .3f, x = s.c.x + Mathf.Cos(a) * 21, z = s.c.y + Mathf.Sin(a) * 21;
            if (RoadDist(x, z) < 7 || Lane(x, z, 7.5f)) continue;
            string m = b[i % b.Length]; if (jp && m == "House") m = "JHouse";
            if (s.tavern == null) { m = "ShopA"; s.tavern = At(s.c.x + Mathf.Cos(a) * 14, s.c.y + Mathf.Sin(a) * 14); } else if (++built == 4) m = "Diaolou";
            Put(m, x, z, Mathf.Atan2(s.c.x - x, s.c.y - z) * Mathf.Rad2Deg);
        }
        for (int i = 0; i < 40; i++)
        {
            float a = Random.value * 6.28f, d = Random.Range(31f, 52f), x = s.c.x + Mathf.Cos(a) * d, z = s.c.y + Mathf.Sin(a) * d;
            if (RoadDist(x, z) < 6 || RiverDist(x, z) < 17 || Shore(x, z) < (s.dock.HasValue ? 34 : 20) || Lane(x, z, 9)) continue;
            Put("Crop", x, z, 0, .05f, false);
        }
        for (int i = 0; i < 4; i++)
        {
            float a = i * 1.57f + .9f, x = s.c.x + Mathf.Cos(a) * 13, z = s.c.y + Mathf.Sin(a) * 13;
            if (RoadDist(x, z) > 4 && !Lane(x, z, 4)) Put(i % 2 == 0 ? "Hay" : "Jar", x, z, i * 40);
        }
        Put("Stall", s.c.x + 7, s.c.y + 8, 200);
        Put("Tree", s.c.x - 8, s.c.y + 8, 0, .05f, false);
    }

    void Fort(Site s)
    {
        void P(string m, float dx, float dz, float yaw) { if (RoadDist(s.c.x + dx, s.c.y + dz) > (m == "Sandbag" ? 3.5f : 6.5f)) Put(m, s.c.x + dx, s.c.y + dz, yaw); }
        for (int i = 0; i < 24; i++)
        {
            float a = i / 24f * Mathf.PI * 2;
            P(s.owner == Fac.Red || s.owner == Fac.Bandit ? "Fence" : "Sandbag", Mathf.Cos(a) * 31, Mathf.Sin(a) * 31, 90 - a * Mathf.Rad2Deg);
        }
        if (s.Pill) { BunkerFort(s, P); return; }
        bool rough = s.owner == Fac.Red || s.owner == Fac.Bandit;
        P(rough ? "House" : "Barracks", 0, 20, 180); P(rough ? "Hut" : "Barracks", -21, -4, 90); P(rough ? "Hut" : "Tent", 21, 6, -90);
        P("Tent", 14, -16, -30); P("Tent", -13, -18, 25); P("Tent", 20, -7, -80);
        string tw = s.owner == Fac.Japan ? "Bunker" : s.owner == Fac.Gui ? "Diaolou" : "Tower"; P(tw, 25, 21, 225); P(tw, -25, -22, 45);
        P(s.owner == Fac.Japan ? "Tower" : "Hay", -24, 21, 135);
        for (int i = 0; i < 6; i++) P("Crate", -10 + i % 3 * 1.1f, 11 + i / 3 * 1.1f, i * 7);
    }

    /// <summary>碉堡據點：正面一座大碉堡，四角四座機槍堡，外面拉鐵絲網。碰到路就沿著圈子挪開。</summary>
    void BunkerFort(Site s, System.Action<string, float, float, float> P)
    {
        void B(string m, float a0, float r, bool big)
        {
            foreach (float da in new[] { 0f, 12, -12, 24, -24, 36, -36 })
            {
                float a = (a0 + da) * Mathf.Deg2Rad, x = s.c.x + Mathf.Sin(a) * r, z = s.c.y + Mathf.Cos(a) * r; if (RoadDist(x, z) < (big ? 9.5f : 7.5f) || Shore(x, z) < 12 || Bunker.All.Exists(b => b.site == s && (V(b.transform.position.x, b.transform.position.z) - V(x, z)).magnitude < 10)) continue;
                Bunker.Make(Put(m, x, z, a0 + da, 0), s, big); for (int k = -1; k <= 1; k++) { float w = a + k * .17f, wx = s.c.x + Mathf.Sin(w) * 36, wz = s.c.y + Mathf.Cos(w) * 36; if (RoadDist(wx, wz) < 6) continue; var g = Put("Wire", wx, wz, w * Mathf.Rad2Deg, 0, false); Trap.Lay(g, s, Trap.Stake, g.transform.right); }
                return;
            }
        }
        s.troops = Web.Pick(16, 14, 10); B("Blockhouse", 0, 19, true); foreach (float a in new[] { 72f, -72, 144, -144 }) B("Pillbox", a, 26, false);
        P("Barracks", -20, -4, 90); P("Tent", 12, -13, -30); P("Tent", -11, -15, 25); P("Tent", 19, -5, -80); for (int i = 0; i < 6; i++) P("Crate", 9 + i % 3 * 1.1f, 7 + i / 3 * 1.1f, i * 7);
    }

    void MakeFlag(Site s)
    {
        if (!s.Capturable) return;
        var f = Art.Spawn("Flag", s.FlagPos, 0);
        Art.SetLayer(f, Art.StaticLayer);
        s.cloth = Art.Find(f.transform, "Cloth"); s.clothRest = s.cloth.rotation; Banner.Dress(f.transform, s.cloth);
        var c = f.AddComponent<CapsuleCollider>(); c.radius = .3f; c.height = 6; c.center = Vector3.up * 3;
        SetFlag(s);
    }

    public static void SetFlag(Site s) { if (s.cloth) s.cloth.GetComponentInChildren<Renderer>().sharedMaterial = Banner.Mat((int)s.owner); }

    void Nature()
    {
        int made = 0;
        for (int i = 0; i < 54000 && made < 7400; i++)
        {
            float x = Random.Range(MidX - HalfX + 20, MidX + HalfX - 20), z = Random.Range(20 - HalfZ, HalfZ - 20), pick = Random.value; var cl = Climate(x, z);
            if (Mathf.PerlinNoise(x * .015f + 30, z * .015f + 80) < .42f && Random.value < .85f || Random.value < cl.x * .9f) continue;
            if (RoadDist(x, z) < 8 || RiverDist(x, z) < 18 || Shore(x, z) < 24) continue;
            bool near = false;
            foreach (var s in siteAt[CellOf(x, z)]) if (Vector2.Distance(s.c, V(x, z)) < s.r * 1.25f) near = true;
            if (near) continue;
            float h = H(x, z), pine = cl.z > .5f ? .15f : z > 700 * Big ? .75f : .45f; if (h > 40 && pick < .7f) continue;      // 高山上只剩石頭
            string k = pick < .1f + cl.x * .6f || h > 40 ? "Rock" : Random.value < pine || h > 22 ? "Pine" : Random.value < .5f ? "Tree" : "TreeB";
            float turn = Random.value * 360, big = Random.Range(.8f, 1.45f); made++; if (OnWall(x, z)) continue; int fi = FieldAt(new Vector3(x, 0, z), 58); if (fi >= 0 && Built(fi)) continue; Plant(Species(k, x, z, cl, made * 7919 % 100), x, z, turn, big);
        }
        for (int n = 0; n < Fields.Length; n++)      // 古戰場四周是密林，中間稍疏；有廢墟的只留外圍
            for (int i = 0; i < 80; i++)
            {
                float a = Random.value * 6.28f, d = Mathf.Sqrt(Random.Range(.03f, 1f)) * 88, x = Fields[n].x + Mathf.Cos(a) * d, z = Fields[n].y + Mathf.Sin(a) * d; if (RoadDist(x, z) < 8) continue;
                string k = Random.value < .6f ? "Pine" : "TreeB"; float turn = Random.value * 360, big = Random.Range(.9f, 1.6f); if (OnWall(x, z) || Built(n) && (d < 58 || Kinds[n] == FieldKind.MudTown && i % 3 > 0)) continue; Plant(Species(k, x, z, Climate(x, z), i * 37 % 100), x, z, turn, big);
            }
        foreach (var r in Rivers)
            for (int i = 0; i + 1 < r.Length; i++)
            {
                var m = (r[i] + r[i + 1]) / 2; var d = (r[i + 1] - r[i]).normalized; var p = m + V(d.y, -d.x) * ((Random.value < .5f ? -1 : 1) * Random.Range(15f, 19f));
                if (RoadDist(p.x, p.y) > 9 && RiverDist(p.x, p.y) > 14 && Shore(p.x, p.y) > 24 && Climate(p.x, p.y).x < .6f) Put("Willow", p.x, p.y, Random.value * 360, .1f, false);
            }
    }

    void BuildNav()
    {
        NavMesh.RemoveAllNavMeshData(); if (Web.On) { NavMesh.AddNavMeshData(Resources.Load<NavMeshData>("Web/Nav")); return; }      // 網頁版用先算好的
        var src = new List<NavMeshBuildSource>();
        var b = new Bounds(new Vector3(MidX, 20, 0), new Vector3(HalfX * 2, 160, HalfZ * 2));
        NavMeshBuilder.CollectSources(b, Art.StaticMask, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), src);
        for (int i = 0; i < src.Count; i++)      // 只有地面與橋可以走，屋頂與城牆不行
        {
            var q = src[i]; if (!q.component) continue; var tr = q.component.transform;
            bool deck = false; for (var u = tr; u; u = u.parent) deck |= u.name == "Bridge" || u.name == "Pier"; if (tr.name != "Ground" && !deck) { q.area = 1; src[i] = q; }
        }
        src.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.ModifierBox, size = new Vector3(HalfX * 2 + 50, 40, HalfZ * 2 + 50), transform = Matrix4x4.Translate(new Vector3(MidX, Wade - 20, 0)), area = 1 });      // 海底不能走
        var st = NavMesh.GetSettingsByID(0);
        st.agentRadius = .5f; st.agentHeight = 2; st.agentSlope = 42; st.agentClimb = .55f;
        st.overrideVoxelSize = true; st.voxelSize = .35f; st.minRegionArea = 8;
        NavData = NavMeshBuilder.BuildNavMeshData(st, src, b, Vector3.zero, Quaternion.identity); NavMesh.AddNavMeshData(NavData);
    }

    /// <summary>附近能站人的地方。給的高度比地面低時先拉到地面，不然在山上會找不到、人就埋進山裡。</summary>
    public static bool OnNav(Vector3 p, float r, out Vector3 o)
    {
        p.y = Mathf.Max(p.y, H(p.x, p.z)); bool ok = NavMesh.SamplePosition(p, out var hit, r, NavMesh.AllAreas);
        o = ok ? hit.position : p;
        return ok;
    }

    // ------------------------------------------------------------ 日夜
    void MakeSky()
    {
        sky = new Material(Web.Shader("Sky"));
        RenderSettings.skybox = sky; Shine.Reset();
        sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowStrength = .8f; sun.shadowBias = .04f;
        RenderSettings.sun = sun; RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.fog = Web.On; RenderSettings.fogMode = FogMode.Linear;
        Sky();
    }

    void Update()
    {
        Hour = (Hour + Time.deltaTime / 22f) % 24; if (Web.On) { LandTick(); if (Time.timeSinceLevelLoad > 20) RealmWork(.6); }   // 一天約 9 分鐘
        Sky();
    }

    void Sky()
    {
        float a = (Hour - 6) / 12 * Mathf.PI, y = Mathf.Sin(a);
        float day = SS(-.08f, .3f, y), dusk = Mathf.Clamp01(1 - Mathf.Abs(y - .08f) * 3.2f);
        var dir = new Vector3(Mathf.Cos(a), Mathf.Max(Mathf.Abs(y), .12f), .45f).normalized;
        sun.transform.rotation = Quaternion.LookRotation(-dir);
        sun.color = Color.Lerp(Color.Lerp(new Color(.58f, .68f, .95f), new Color(1, .95f, .84f), day), new Color(1, .62f, .36f), dusk * .8f);
        sun.intensity = Web.On ? Mathf.Lerp(.62f, 1.4f, day) : Mathf.Lerp(.7f, 2.1f, day);
        if (!Web.On && Cine.Look > .5f) { sun.intensity = Mathf.Lerp(.7f, 2.4f, day); sun.color = Color.Lerp(sun.color, sun.color * new Color(1, .958f, .952f), day); }      // 電腦版：正午約 5200K、稍亮
        var top = Color.Lerp(new Color(.04f, .06f, .13f), new Color(.13f, .33f, .64f), day);
        var hor = Color.Lerp(Color.Lerp(new Color(.12f, .16f, .25f), new Color(.68f, .72f, .7f), day), new Color(.85f, .5f, .3f), dusk * .65f);
        Shader.SetGlobalColor("_SkyTop", top); Shader.SetGlobalColor("_SkyHor", hor);
        Shader.SetGlobalColor("_SkySun", sun.color * Mathf.Lerp(.35f, 1, day)); Shader.SetGlobalVector("_SunDir", dir);
        Shader.SetGlobalFloat("_MinguoNight", 1 - day); Shader.SetGlobalVector("_AirK", new Vector4(Web.Far * .1f, 1 / (Web.Far * .9f), Web.On ? 1 : 0, day)); Shine.Tick(top, hor, sun.color * Mathf.Lerp(.35f, 1, day), dir, day);
        RenderSettings.ambientSkyColor = Color.Lerp(new Color(.34f, .4f, .54f), new Color(.36f, .44f, .54f), day);
        RenderSettings.ambientEquatorColor = Color.Lerp(new Color(.27f, .3f, .4f), new Color(.32f, .33f, .32f), day);
        RenderSettings.ambientGroundColor = Color.Lerp(new Color(.16f, .17f, .21f), new Color(.17f, .15f, .12f), day);
        RenderSettings.fogColor = hor; RenderSettings.fogStartDistance = Web.Far * .16f; RenderSettings.fogEndDistance = Web.Far; if (Web.On) { RenderSettings.ambientSkyColor = Color.Lerp(new Color(.34f, .4f, .54f), new Color(.5f, .56f, .62f), day); RenderSettings.ambientEquatorColor = Color.Lerp(new Color(.27f, .3f, .4f), new Color(.45f, .44f, .4f), day); RenderSettings.ambientGroundColor = Color.Lerp(new Color(.16f, .17f, .21f), new Color(.24f, .21f, .17f), day); }
        if (!Web.On && Cine.Look > .5f) { var cool = new Color(.80f, .92f, 1.10f); RenderSettings.ambientSkyColor *= cool; RenderSettings.ambientEquatorColor *= cool; RenderSettings.ambientGroundColor *= cool; }      // 陰影偏冷
        var cam = Camera.main; foreach (var l in lamps) { l.intensity = (1 - day) * 1.8f; l.enabled = day < .95f && cam && (cam.transform.position - l.transform.position).sqrMagnitude < 200 * 200; }
        foreach (var s in Sites) if (s.cloth) s.cloth.rotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 1.3f) * 9, 0) * s.clothRest;
    }
}
