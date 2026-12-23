using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

public enum SiteKind { Town, Village, Fort }

public class Site
{
    public string name; public Vector2 c; public float r, h; public Fac owner; public SiteKind kind;
    public Transform cloth; public Quaternion clothRest; public float progress; public Fac capturer; public int recruits = 6; public float nextSpawn;
    public int tax = 1; public float loyalty = 60; public bool levied; public Vector3? tavern;
    public readonly List<Npc> garrison = new List<Npc>();
    public Vector3 Pos => World.At(c.x, c.y);
    public Vector3 FlagPos => kind == SiteKind.Town ? World.At(c.x + 5.4f, c.y + 5.4f) : World.At(c.x, c.y);
    public bool filling, vault; public int gen; public Fac home; public float hold;     // 原主、被外人佔著還能撐多久
    public bool live; public int troops = 10; public Site parent; public readonly List<Npc> npcs = new List<Npc>(); public readonly List<Horse> horses = new List<Horse>(); public readonly List<Vehicle> cars = new List<Vehicle>();
    public bool Capturable => kind != SiteKind.Village;
}

/// <summary>地形、道路、河流、城鎮配置、導航網格、日夜。</summary>
public class World : MonoBehaviour
{
    public const float Half = 800;
    public static World I;
    public static readonly List<Site> Sites = new List<Site>();
    public static readonly List<Vector2[]> Roads = new List<Vector2[]>();
    public static readonly float[] BridgeZ = { 0, 500, -500 };
    public static float Hour = 8;
    public static Texture2D MapTex;
    public Light sun;
    Transform root;
    readonly List<Light> lamps = new List<Light>();
    Material sky;

    public static float SS(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
    /// <summary>山林古戰場：野戰的地點。</summary>
    public static readonly Vector2[] Fields = { new Vector2(-400, 120), new Vector2(400, 120), new Vector2(-400, -120), new Vector2(400, -120), new Vector2(-400, 380), new Vector2(400, 380), new Vector2(-400, -380), new Vector2(400, -380) };
    public static readonly string[] FieldName = { "青松嶺", "落鷹坡", "黑松林", "斷劍崗", "風嘯嶺", "白狼坡", "竹影山", "老虎林" };
    public static float RiverX(float z) => 18 * Mathf.Sin(z / 70);

    public static float H(float x, float z)
    {
        float edge = SS(732, 800, Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)));
        float h = Mathf.PerlinNoise(x * .008f + 50, z * .008f + 50) * 15 - 4 + Mathf.PerlinNoise(x * .03f + 9, z * .03f + 9) * 2.5f
                  + edge * (30 + 25 * Mathf.PerlinNoise(x * .02f + 5, z * .02f + 5));
        foreach (var f in Fields)
        {
            float fx = x - f.x, fz = z - f.y; if (fx > 95 || fx < -95 || fz > 95 || fz < -95) continue;
            h += (1 - SS(45, 95, Mathf.Sqrt(fx * fx + fz * fz))) * (Mathf.PerlinNoise(x * .032f + 20, z * .032f + 70) * 13 - 2);
        }
        float dr = Mathf.Abs(x - RiverX(z));
        h *= SS(18, 75, dr);
        foreach (var s in Sites)
        {
            float d = Mathf.Sqrt((x - s.c.x) * (x - s.c.x) + (z - s.c.y) * (z - s.c.y));
            if (d < s.r * 1.6f) h = Mathf.Lerp(h, s.h, 1 - SS(s.r * .95f, s.r * 1.6f, d));
        }
        return h - 2.4f * (1 - SS(6, 12, dr));
    }

    public static Vector3 At(float x, float z) => new Vector3(x, H(x, z), z);

    /// <summary>實際地面高度（含橋面、台階）。</summary>
    public static float Ground(Vector3 p)
    {
        if (Physics.Raycast(p + Vector3.up * 1.6f, Vector3.down, out var hit, 8, Art.StaticMask)) return hit.point.y;
        return H(p.x, p.z);
    }

    public static float RoadDist(float x, float z)
    {
        float best = 1e9f; var p = new Vector2(x, z);
        foreach (var r in Roads)
            for (int i = 0; i + 1 < r.Length; i++)
            {
                Vector2 a = r[i], d = r[i + 1] - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude);
                best = Mathf.Min(best, (p - a - d * t).sqrMagnitude);
            }
        return Mathf.Sqrt(best);
    }

    static Vector2 V(float x, float z) => new Vector2(x, z);

    public void Build()
    {
        I = this;
        Random.InitState(1927);
        root = new GameObject("StaticWorld").transform;
        Sites.Clear(); Roads.Clear();
        void S(string n, float x, float z, float r, float h, Fac f, SiteKind k) => Sites.Add(new Site { name = n, c = V(x, z), r = r, h = h, owner = f, home = f, kind = k });
        int ni = 0;
        foreach (var n in Factions.Nations)
        {
            var f = (Fac)(++ni); float x = n.pos.x, z = n.pos.y, fx = (ni * 37 % 9 - 4) * 11, vx = (ni * 53 % 9 - 4) * 11;
            S(n.cap, x, z, 92, .6f, f, SiteKind.Town); var cap = Sites[Sites.Count - 1];
            S(n.fort, x + fx, z + 190, 42, f == Fac.Red || f == Fac.Gui || f == Fac.Dian ? 7 : 3, f, SiteKind.Fort);
            S(n.village, x + vx, z - 190, 36, 1.5f, f, SiteKind.Village); Sites[Sites.Count - 1].parent = cap;
            Roads.Add(new[] { V(x, z - 38), V(x, z + 62), V(x + fx, z + 190) });
            Roads.Add(new[] { V(x - 85, z), V(x - 80, z - 95), V(x + vx, z - 190) });
            int ui = System.Array.FindIndex(Factions.Nations, q => q.pos.x == x && q.pos.y == z + 500) + 1;
            if (ui > 0) Roads.Add(new[] { V(x + fx, z + 190), V(x + (ui * 53 % 9 - 4) * 11, z + 310) });
        }
        foreach (float z in BridgeZ) Roads.Add(new[] { V(-600, z), V(600, z) });
        S("黑風寨", -400, 245, 36, 8, Fac.Bandit, SiteKind.Fort); S("野狼窩", 400, 245, 36, 8, Fac.Bandit, SiteKind.Fort);
        S("斷魂谷", -400, -245, 36, 6, Fac.Bandit, SiteKind.Fort); S("亂石崗", 400, -245, 36, 7, Fac.Bandit, SiteKind.Fort);
        Terrain();
        foreach (var s in Sites) { if (s.kind == SiteKind.Village) Village(s); else if (s.kind == SiteKind.Fort) Fort(s); else Town(s); MakeFlag(s); }
        foreach (float z in BridgeZ) Put("Bridge", RiverX(z), z, 90, .0f, true, 0f);
        foreach (float z in BridgeZ) foreach (int q in new[] { -400, 85, 400 })       // 路邊茶棚
        { Put("Hut", q, z + 11, 180); Put("Stall", q + 7, z + 7, 180); Put("Lamp", q - 5, z + 6, 0); Put("Hay", q - 9, z + 11, 0); }
        Nature();
        Physics.SyncTransforms();
        BuildNav();
        MakeSky();
    }

    // ------------------------------------------------------------ 地形
    void Terrain()
    {
        const int chunks = 16, n = 32; const float step = 100f / 32;
        Color grassA = new Color(.42f, .45f, .25f), grassB = new Color(.53f, .5f, .3f), dirt = new Color(.55f, .45f, .32f),
              road = new Color(.6f, .52f, .4f), rock = new Color(.45f, .43f, .4f), mud = new Color(.4f, .35f, .26f), stone = new Color(.5f, .49f, .46f);
        MapTex = new Texture2D(512, 512, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp };

        Color Col(float x, float z, float h, float slope)
        {
            float pn = Mathf.PerlinNoise(x * .05f + 3, z * .05f + 7);
            var c = Color.Lerp(grassA, grassB, pn);
            c = Color.Lerp(c, rock, SS(.35f, .7f, slope));
            foreach (var s in Sites)
            {
                float d = Vector2.Distance(V(x, z), s.c);
                if (d < s.r) c = Color.Lerp(c, dirt, (1 - SS(s.r * .55f, s.r, d + pn * 10)) * .85f);
            }
            float dr = Mathf.Abs(x - RiverX(z));
            c = Color.Lerp(c, mud, 1 - SS(9, 15, dr));
            c = Color.Lerp(c, road, 1 - SS(2.2f, 4.2f, RoadDist(x, z) + (pn - .5f) * 1.5f));
            foreach (var s in Sites) { float ax = Mathf.Abs(x - s.c.x), az = Mathf.Abs(z - s.c.y); if (s.kind == SiteKind.Town && ax < 60 && az < 60 && (ax < 7 || az < 7)) c = stone; }
            return c;
        }

        for (int cx = 0; cx < chunks; cx++)
            for (int cz = 0; cz < chunks; cz++)
            {
                float ox = -Half + cx * n * step, oz = -Half + cz * n * step;
                var v = new Vector3[(n + 1) * (n + 1)]; var nn = new Vector3[v.Length]; var col = new Color[v.Length];
                var tri = new int[n * n * 6];
                for (int i = 0; i <= n; i++)
                    for (int j = 0; j <= n; j++)
                    {
                        float x = ox + i * step, z = oz + j * step, h = H(x, z);
                        int k = i * (n + 1) + j;
                        v[k] = new Vector3(x, h, z);
                        nn[k] = new Vector3(H(x - 1, z) - H(x + 1, z), 2, H(x, z - 1) - H(x, z + 1)).normalized;
                        col[k] = Col(x, z, h, 1 - nn[k].y + (nn[k].y < .85f ? .3f : 0));
                    }
                for (int i = 0, t = 0; i < n; i++)
                    for (int j = 0; j < n; j++, t += 6)
                    {
                        int a = i * (n + 1) + j, b = a + n + 1;
                        tri[t] = a; tri[t + 1] = a + 1; tri[t + 2] = b; tri[t + 3] = b; tri[t + 4] = a + 1; tri[t + 5] = b + 1;
                    }
                MeshObject("Ground", v, nn, col, tri, Art.Static, true);
            }
        for (int i = 0; i < 512; i++)
            for (int j = 0; j < 512; j++)
            {
                float x = (i / 511f * 2 - 1) * Half, z = (j / 511f * 2 - 1) * Half, h = H(x, z);
                var c = Mathf.Abs(x - RiverX(z)) < 8 ? new Color(.35f, .47f, .52f) : Col(x, z, h, Mathf.Abs(H(x + 2, z) - h) * .3f);
                MapTex.SetPixel(i, j, c * Mathf.Clamp(.85f + (h - H(x - 3, z + 3)) * .12f, .6f, 1.3f));
            }
        MapTex.Apply();

        // 河水：沿河道的帶狀面
        var wv = new List<Vector3>(); var wc = new List<Color>(); var wt = new List<int>();
        for (float z = -Half; z <= Half; z += 5)
        {
            foreach (float s in new[] { -12f, 12f }) { wv.Add(new Vector3(RiverX(z) + s, -1.05f, z)); wc.Add(new Color(.22f, .33f, .33f, .8f)); }
            int k = wv.Count;
            if (k >= 4) wt.AddRange(new[] { k - 4, k - 2, k - 3, k - 3, k - 2, k - 1 });
        }
        var w = MeshObject("River", wv.ToArray(), null, wc.ToArray(), wt.ToArray(), Art.Water, false);
        w.transform.SetParent(null);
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
        return go;
    }

    void LampAt(float x, float z)
    {
        Put("Lamp", x, z, 0);
        var l = new GameObject("LampLight").AddComponent<Light>();
        l.transform.position = At(x, z) + Vector3.up * 3.7f;
        l.type = LightType.Point; l.range = 14; l.color = new Color(1, .75f, .42f); l.intensity = 0;
        lamps.Add(l);
    }

    void Town(Site site)
    {
        float ox = site.c.x, oz = site.c.y; bool north = site.owner == Fac.Jin || site.owner == Fac.Xibei || site.owner == Fac.Red || site.owner == Fac.Feng; string gate = north ? "Gate" : "GateFort";
        GameObject PutL(string m, float x, float z, float yaw, float sink = .05f, bool col = true) => Put(m, ox + x, oz + z, yaw, sink, col);
        void LampL(float x, float z) => LampAt(ox + x, oz + z);
        foreach (int s in new[] { -1, 1 })
        {
            if (s > 0) PutL(gate, 0, 60, 0); else { PutL("Wall", -2.6f, -60, 180); PutL("Wall", 2.6f, -60, 180); }   // 南面是公署，不開城門
            PutL(gate, s * 60, 0, s > 0 ? 90 : -90);
            for (int i = 0; i < 5; i++)
                foreach (int q in new[] { -1, 1 })
                {
                    float o = q * (12.3f + i * 10);
                    PutL("Wall", o, s * 60, s > 0 ? 0 : 180);
                    PutL("Wall", s * 60, o, s > 0 ? 90 : -90);
                }
            foreach (int q in new[] { -1, 1 }) PutL("Tower", s * 60, q * 60, 0);
        }
        // 十字大街兩側店鋪
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
            {
                PutL("Yanglou", sx * 15, sz * 12.6f, sz > 0 ? 180 : 0);
                string[] q = north ? new[] { "ShopA", "QilouC", "ShopB" } : new[] { "QilouA", "QilouB", "QilouC" }; int o = sx + sz * 2 + 6;
                for (int i = 0; i < 3; i++)
                    PutL(sx > 0 && sz < 0 && i == 0 ? "ShopA" : q[(i + o) % 3], sx * (25 + i * 8.6f), sz * 12, sz > 0 ? 180 : 0);
                for (int i = 0; i < 3; i++)
                    PutL(q[(i + o + 1) % 3], sx * 12, sz * (24.5f + i * 8.6f), sx > 0 ? -90 : 90);
                LampL(sx * 7.2f, sz * 7.2f);
                PutL("Lamp", sx * 34, sz * 6.6f, 0); PutL("Lamp", sx * 6.6f, sz * 34, 0);
            }
        site.tavern = At(ox + 25, oz - 5.8f);
        PutL("Yamen", 0, -51.3f, 0); PutL("Stage", 0, -38, 0); PutL("Mansion", -37, 36, 180); PutL("Diaolou", -46, 52, 180);
        PutL("Temple", 36, 36, 180);
        foreach (var p in new[] { V(24, 48), V(48, 48), V(50, 28), V(24, 28) }) PutL("Willow", p.x, p.y, Random.value * 360, .05f, false);
        // 市集
        for (int i = 0; i < 4; i++) { PutL("Stall", 24 + i * 7, -26, 180); PutL("Stall", 24 + i * 7, -36, 0); }
        PutL("House", 36, -48, 0); PutL("House", 25, -48, 0);
        PutL("House", -28, 52, 180);
        foreach (var p in new[] { V(-28, -28), V(-40, -28), V(-28, -48) }) PutL("House", p.x, p.y, 0);
        PutL("Barracks", -44, -42, 90);
        for (int i = 0; i < 26; i++)
        {
            float x = Random.Range(20f, 53f) * (Random.value < .5f ? -1 : 1), z = Random.Range(20f, 53f) * (Random.value < .5f ? -1 : 1);
            if (Physics.CheckSphere(At(ox + x, oz + z) + Vector3.up * 1.2f, 1.0f, Art.StaticMask)) continue;
            PutL(Random.value < .5f ? "Crate" : "Jar", x, z, Random.value * 90);
        }
        PutL("Rickshaw", 8, 30, 20, .05f, false); PutL("Rickshaw", -8.5f, -22, 200, .05f, false);
    }

    void Village(Site s)
    {
        int built = 0;
        string[] b = { "Hut", "House", "Hut", "Hut", "House", "Hut", "Hut", "Hut" };
        for (int i = 0; i < 9; i++)
        {
            float a = i / 9f * Mathf.PI * 2 + .3f, x = s.c.x + Mathf.Cos(a) * 21, z = s.c.y + Mathf.Sin(a) * 21;
            if (RoadDist(x, z) < 7) continue;
            string m = b[i % b.Length];
            if (s.tavern == null) { m = "ShopA"; s.tavern = At(s.c.x + Mathf.Cos(a) * 14, s.c.y + Mathf.Sin(a) * 14); } else if (++built == 4) m = "Diaolou";
            Put(m, x, z, Mathf.Atan2(s.c.x - x, s.c.y - z) * Mathf.Rad2Deg);
        }
        for (int i = 0; i < 40; i++)
        {
            float a = Random.value * 6.28f, d = Random.Range(31f, 52f), x = s.c.x + Mathf.Cos(a) * d, z = s.c.y + Mathf.Sin(a) * d;
            if (RoadDist(x, z) < 6 || Mathf.Abs(x - RiverX(z)) < 17) continue;
            Put("Crop", x, z, 0, .05f, false);
        }
        for (int i = 0; i < 4; i++)
        {
            float a = i * 1.57f + .9f, x = s.c.x + Mathf.Cos(a) * 13, z = s.c.y + Mathf.Sin(a) * 13;
            if (RoadDist(x, z) > 4) Put(i % 2 == 0 ? "Hay" : "Jar", x, z, i * 40);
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
        bool rough = s.owner == Fac.Red || s.owner == Fac.Bandit;
        P(rough ? "House" : "Barracks", 0, 20, 180); P(rough ? "Hut" : "Barracks", -21, -4, 90); P(rough ? "Hut" : "Tent", 21, 6, -90);
        P("Tent", 14, -16, -30); P("Tent", -13, -18, 25); P("Tent", 20, -7, -80);
        string tw = s.owner == Fac.Japan ? "Bunker" : s.owner == Fac.Gui ? "Diaolou" : "Tower"; P(tw, 25, 21, 225); P(tw, -25, -22, 45);
        P(s.owner == Fac.Japan ? "Tower" : "Hay", -24, 21, 135);
        for (int i = 0; i < 6; i++) P("Crate", -10 + i % 3 * 1.1f, 11 + i / 3 * 1.1f, i * 7);
    }

    void MakeFlag(Site s)
    {
        if (!s.Capturable) return;
        var f = Art.Spawn("Flag", s.FlagPos, 0);
        Art.SetLayer(f, Art.StaticLayer);
        s.cloth = Art.Find(f.transform, "Cloth"); s.clothRest = s.cloth.rotation;
        var c = f.AddComponent<CapsuleCollider>(); c.radius = .3f; c.height = 6; c.center = Vector3.up * 3;
        SetFlag(s);
    }

    public static void SetFlag(Site s) { if (s.cloth) Art.Tint(s.cloth.gameObject, Factions.Color[(int)s.owner]); }

    void Nature()
    {
        string[] kinds = { "Pine", "Tree", "Tree", "Pine", "Rock" };
        int made = 0;
        for (int i = 0; i < 9000 && made < 1700; i++)
        {
            float x = Random.Range(-780f, 780f), z = Random.Range(-780f, 780f);
            if (Mathf.PerlinNoise(x * .015f + 30, z * .015f + 80) < .42f && Random.value < .85f) continue;
            if (RoadDist(x, z) < 8 || Mathf.Abs(x - RiverX(z)) < 18) continue;
            bool near = false;
            foreach (var s in Sites) if (Vector2.Distance(s.c, V(x, z)) < s.r * 1.25f) near = true;
            if (near) continue;
            string k = kinds[Random.Range(0, kinds.Length)];
            var go = Put(k, x, z, Random.value * 360, .1f, k == "Rock", null, Random.Range(.8f, 1.45f));
            if (k != "Rock") { var c = go.AddComponent<CapsuleCollider>(); c.radius = .3f; c.height = 5; c.center = Vector3.up * 2; }
            made++;
        }
        foreach (var f in Fields)      // 古戰場四周是密林，中間稍疏
            for (int i = 0; i < 80; i++)
            {
                float a = Random.value * 6.28f, d = Mathf.Sqrt(Random.Range(.03f, 1f)) * 88, x = f.x + Mathf.Cos(a) * d, z = f.y + Mathf.Sin(a) * d; if (RoadDist(x, z) < 8) continue;
                var go = Put(Random.value < .7f ? "Pine" : "Tree", x, z, Random.value * 360, .1f, false, null, Random.Range(.9f, 1.6f)); var c = go.AddComponent<CapsuleCollider>(); c.radius = .3f; c.height = 5; c.center = Vector3.up * 2;
            }
        for (float z = -770; z < 770; z += 17)
        {
            float x = RiverX(z) + (Random.value < .5f ? -1 : 1) * Random.Range(15f, 19f);
            if (RoadDist(x, z) > 9) Put("Willow", x, z, Random.value * 360, .1f, false);
        }
        // 草叢：每個區塊合成一個網格
        const int g = 16; float cs = Half * 2 / g;
        for (int cx = 0; cx < g; cx++)
            for (int cz = 0; cz < g; cz++)
            {
                var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); var nn = new List<Vector3>();
                for (int i = 0; i < 260; i++)
                {
                    float x = -Half + (cx + Random.value) * cs, z = -Half + (cz + Random.value) * cs;
                    if (RoadDist(x, z) < 5 || Mathf.Abs(x - RiverX(z)) < 12 || Sites.Exists(s => s.kind == SiteKind.Town && Mathf.Max(Mathf.Abs(x - s.c.x), Mathf.Abs(z - s.c.y)) < 64)) continue;
                    var p = At(x, z);
                    var col = Color.Lerp(new Color(.4f, .45f, .22f), new Color(.62f, .56f, .32f), Random.value);
                    for (int b = 0; b < 5; b++)
                    {
                        float a = Random.value * 6.28f, h = Random.Range(.25f, .6f);
                        var o = p + new Vector3(Mathf.Cos(a * 3), 0, Mathf.Sin(a * 3)) * .2f; var side = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .045f;
                        int k = v.Count;
                        v.Add(o - side); v.Add(o + side); v.Add(o + Vector3.up * h + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * .15f);
                        c.Add(col * .7f); c.Add(col * .7f); c.Add(col);
                        for (int q = 0; q < 3; q++) nn.Add(Vector3.up);
                        t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 1 });
                    }
                }
                if (v.Count == 0) continue;
                for (int q = 0; q < c.Count; q++) { var k = c[q]; k.a = 1; c[q] = k; }
                var go = MeshObject("Grass", v.ToArray(), nn.ToArray(), c.ToArray(), t.ToArray(), Art.Static, false);
                go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
    }

    void BuildNav()
    {
        NavMesh.RemoveAllNavMeshData();
        var src = new List<NavMeshBuildSource>();
        var b = new Bounds(Vector3.up * 20, new Vector3(Half * 2, 160, Half * 2));
        NavMeshBuilder.CollectSources(b, Art.StaticMask, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), src);
        for (int i = 0; i < src.Count; i++)      // 只有地面與橋可以走，屋頂與城牆不行
        {
            var q = src[i]; if (!q.component) continue; var tr = q.component.transform;
            if (tr.name != "Ground" && !(tr.parent && tr.parent.name == "Bridge") && !(tr.parent && tr.parent.parent && tr.parent.parent.name == "Bridge")) { q.area = 1; src[i] = q; }
        }
        var st = NavMesh.GetSettingsByID(0);
        st.agentRadius = .5f; st.agentHeight = 2; st.agentSlope = 42; st.agentClimb = .55f;
        st.overrideVoxelSize = true; st.voxelSize = .35f; st.minRegionArea = 8;
        NavMesh.AddNavMeshData(NavMeshBuilder.BuildNavMeshData(st, src, b, Vector3.zero, Quaternion.identity));
    }

    public static bool OnNav(Vector3 p, float r, out Vector3 o)
    {
        bool ok = NavMesh.SamplePosition(p, out var hit, r, NavMesh.AllAreas);
        o = ok ? hit.position : p;
        return ok;
    }

    // ------------------------------------------------------------ 日夜
    void MakeSky()
    {
        sky = new Material(Resources.Load<Shader>("Shaders/Sky"));
        RenderSettings.skybox = sky;
        sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowStrength = .8f; sun.shadowBias = .04f;
        RenderSettings.sun = sun; RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
        Sky();
    }

    void Update()
    {
        Hour = (Hour + Time.deltaTime / 22f) % 24;   // 一天約 9 分鐘
        Sky();
    }

    void Sky()
    {
        float a = (Hour - 6) / 12 * Mathf.PI, y = Mathf.Sin(a);
        float day = SS(-.08f, .3f, y), dusk = Mathf.Clamp01(1 - Mathf.Abs(y - .08f) * 4);
        var dir = new Vector3(Mathf.Cos(a), Mathf.Max(Mathf.Abs(y), .12f), .45f).normalized;
        sun.transform.rotation = Quaternion.LookRotation(-dir);
        sun.color = Color.Lerp(Color.Lerp(new Color(.45f, .55f, .8f), new Color(1, .95f, .84f), day), new Color(1, .62f, .36f), dusk * .7f);
        sun.intensity = Mathf.Lerp(.22f, 1.25f, day);
        var top = Color.Lerp(new Color(.015f, .025f, .06f), new Color(.2f, .38f, .62f), day);
        var hor = Color.Lerp(Color.Lerp(new Color(.05f, .07f, .12f), new Color(.68f, .72f, .7f), day), new Color(.85f, .5f, .3f), dusk * .6f);
        Shader.SetGlobalColor("_SkyTop", top); Shader.SetGlobalColor("_SkyHor", hor);
        Shader.SetGlobalColor("_SkySun", sun.color * Mathf.Lerp(.35f, 1, day)); Shader.SetGlobalVector("_SunDir", dir);
        Shader.SetGlobalFloat("_MinguoNight", 1 - day);
        RenderSettings.ambientSkyColor = Color.Lerp(new Color(.13f, .16f, .25f), new Color(.5f, .56f, .62f), day);
        RenderSettings.ambientEquatorColor = Color.Lerp(new Color(.1f, .11f, .16f), new Color(.45f, .44f, .4f), day);
        RenderSettings.ambientGroundColor = Color.Lerp(new Color(.05f, .05f, .07f), new Color(.24f, .21f, .17f), day);
        RenderSettings.fogColor = hor; RenderSettings.fogStartDistance = 70; RenderSettings.fogEndDistance = 470;
        var cam = Camera.main; foreach (var l in lamps) { l.intensity = (1 - day) * 1.8f; l.enabled = day < .95f && cam && (cam.transform.position - l.transform.position).sqrMagnitude < 200 * 200; }
        foreach (var s in Sites) if (s.cloth) s.cloth.rotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 1.3f) * 9, 0) * s.clothRest;
    }
}
