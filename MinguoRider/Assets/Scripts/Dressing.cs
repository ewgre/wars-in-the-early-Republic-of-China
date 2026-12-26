using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

/// <summary>城鎮、村莊、營寨的擺設（只有電腦版）：每座城依名字抽兩種風格，街邊攤販、牌坊、院落雜物都不一樣；大街中間十公尺永遠留空。</summary>
public partial class World
{
    static readonly string[][] Styles =
    {
        new[] { "VegStall", "ClothStall", "PotStall", "FoodStall", "MeatStall", "Awning", "VegStall" },          // 熱鬧市集
        new[] { "TeaSet", "PotPlants", "ClothStall", "PotStall", "TeaSet", "FoodStall" },                        // 茶館文城
        new[] { "CratePile", "Barrels", "HandCart", "SackPile", "HandCart", "CratePile", "FoodStall" },          // 商埠碼頭
        new[] { "WeaponRack", "SackPile", "CratePile", "Barricade", "HandCart", "Trough" },                      // 軍鎮
        new[] { "JarRow", "Woodpile", "HandCart", "Trough", "VegStall", "Laundry", "MeatStall" }                 // 鄉土老街
    };
    static readonly string[] Yard = { "Woodpile", "JarRow", "Laundry", "HandCart", "CratePile", "Barrels", "Hay", "Trough", "PotPlants", "SackPile", "Laundry", "JarRow", "Woodpile" };
    public static int Clutter;
    int seedNow; System.Random dice; float D(float a, float b) => a + (float)dice.NextDouble() * (b - a);
    static int Seed(Site s) { int h = 17; foreach (char c in s.name) h = h * 31 + c; return h & 0x7fffffff; }
    /// <summary>電腦版每座城的街區左右對調、店鋪順序不同；網頁版維持原樣（導航是先算好的）。</summary>
    static int Flip(Site s, int bit) => Web.On || (Seed(s) >> bit & 1) == 0 ? 1 : -1;
    static readonly string[][] NorthRows = { new[] { "ShopA", "QilouC", "ShopB" }, new[] { "ShopB", "ShopA", "ShopA" }, new[] { "ShopA", "ShopB", "ShopB" }, new[] { "ShopB", "QilouC", "QilouB" } }, SouthRows = { new[] { "QilouA", "QilouB", "QilouC" }, new[] { "QilouB", "ShopA", "QilouA" }, new[] { "QilouC", "QilouA", "ShopB" }, new[] { "QilouA", "QilouA", "QilouB" } };
    static string[] Row(Site s, bool north) => (north ? NorthRows : SouthRows)[Web.On ? 0 : Seed(s) / 7 % 4];

    void DressAll()
    {
        if (Web.On) return; Clutter = 0; Physics.SyncTransforms();
        foreach (var s in Sites) { dice = new System.Random(Seed(s)); if (s.kind == SiteKind.Town) DressTown(s); else if (s.kind == SiteKind.Village) DressVillage(s); else DressFort(s); }
    }

    static bool Reserved(Site s, float x, float z, float pad)
    {
        if (s.tavern.HasValue && (new Vector2(s.tavern.Value.x, s.tavern.Value.z) - s.c - V(x, z)).sqrMagnitude < (4 + pad) * (4 + pad)) return true;
        if (s.Pill) foreach (var b in Bunker.All) if (b.site == s && (V(b.Door.x, b.Door.z) - s.c - V(x, z)).magnitude < 2.6f + pad) return true;      // 碉堡的門口要空著
        if (s.kind != SiteKind.Town) return V(x, z).magnitude < 5 || (V(3, 5) - V(x, z)).magnitude < 3 + pad || (V(-6, -9) - V(x, z)).magnitude < 3 + pad || (V(9, -12) - V(x, z)).magnitude < 3 + pad || (V(7, -12) - V(x, z)).magnitude < 3 + pad;
        if ((V(-21, -20) - V(x, z)).sqrMagnitude < (6 + pad) * (6 + pad)) return true;      // 馬廄前面要停馬
        foreach (var k in new[] { V(9, 3), V(22, -21), V(-21, -20), V(-21, 21), V(-24, -20), V(-20, -24), V(27 - s.half, 5.2f), V(s.half - 24, 5.2f), V(8, -16) }) if ((k - V(x, z)).sqrMagnitude < (2.6f + pad) * (2.6f + pad)) return true;
        foreach (var d in new[] { Vector3.forward, Vector3.right, Vector3.left }) foreach (float o in Game.StairAt) { var w = Game.StairWay(s, d, o); foreach (var q in new[] { w[2], w[3] }) if ((V(q.x, q.z) - s.c - V(x, z)).sqrMagnitude < (3.2f + pad) * (3.2f + pad)) return true; }      // 石階口要空著
        return false;
    }
    /// <summary>放一件擺設：r 是佔地半徑，撞到東西或佔到人物位置就不放。</summary>
    bool Lay(Site s, string m, float x, float z, float yaw, float r, bool solid = true, int look = -1)
    {
        var p = At(s.c.x + x, s.c.y + z); if (Reserved(s, x, z, r) || s.kind != SiteKind.Town && RoadDist(p.x, p.z) < r + 3.5f || Mathf.Abs(H(p.x + r, p.z) - H(p.x - r, p.z)) > .8f) return false;
        if (Physics.CheckBox(p + Vector3.up * 1.4f, new Vector3(r, 1.1f, r * .8f), Quaternion.Euler(0, yaw, 0), Art.StaticMask)) return false;
        Arch.Prop(m, p - Vector3.up * .04f, yaw, root, solid, look); Physics.SyncTransforms(); Clutter++; return true;
    }
    static float Half(string m) => m == "TeaSet" || m == "Paifang" ? 2.1f : m == "Awning" ? 2.3f : m.EndsWith("Stall") ? 1.7f : m == "HandCart" || m == "Woodpile" || m == "Trough" || m == "Laundry" ? 1.6f : m == "Well" || m == "Shrine" || m == "FishRack" ? 1.5f : 1.1f;

    void DressTown(Site s)
    {
        float B = s.half; int seed = Seed(s); var a = Styles[seed % 5]; var b = Styles[(seed / 5 + 1 + seed % 5) % 5]; float busy = Mathf.Lerp(.42f, .8f, D(0, 1)); int look = seed / 11 % 4;
        var arms = new[] { V(1, 0), V(-1, 0), V(0, 1), V(0, -1) };
        for (int k = 0; k < 4; k++)
        {
            var d = arms[k]; var n = V(-d.y, d.x); float end = B - (k == 3 ? 33 : 11); if (k == 3 && B < 50) end = B - 20;
            if (end > 24 && s.East % 2 == 0 && dice.Next(100) < (k == 2 ? 75 : 34)) Gatehouse(s, d * 21.5f, k < 2 ? 90 : 0, look + k);      // 街口牌坊
            foreach (int side in new[] { -1, 1 })
                for (float t = 11 + D(0, 5); t < end; t += D(5.2f, 8.5f))
                {
                    if (D(0, 1) > busy) continue; var kit = D(0, 1) < .62f ? a : b; string m = kit[dice.Next(kit.Length)]; var q = d * t + n * (side * 5.75f); float face = Mathf.Atan2(-n.x * side, -n.y * side) * Mathf.Rad2Deg; bool goods = m == "HandCart" || m == "Barricade" || m == "Woodpile" || m == "Trough";
                    Lay(s, m, q.x, q.y, goods && m == "HandCart" ? face + 90 : face, m == "Awning" ? 1.45f : Mathf.Min(1.4f, Half(m)));
                }
            for (float t = 14; t < end && seed % 3 != 1; t += 26) { var q = d * t + n * (seed / 3 % 2 == 0 ? 6.9f : -6.9f); Lay(s, "WirePole", q.x, q.y, k < 2 ? 90 : 0, .3f); }
            Lay(s, "NoticeBoard", d.x * 13 + n.x * -6.3f, d.y * 13 + n.y * -6.3f, Mathf.Atan2(n.x, n.y) * Mathf.Rad2Deg, 1.1f);
        }
        // 街角與院落：井、土地廟、菜園、樹，其他隨機
        int want = B < 50 ? 34 : B < 75 ? 74 : 128, got = 0; string[] must = { "Well", "Shrine", "Well", "Laundry", "DrillPost" };
        for (int i = 0; i < want * 5 && got < want; i++)
        {
            float x = D(17, B - 6) * (dice.Next(2) * 2 - 1), z = D(17, B - 6) * (dice.Next(2) * 2 - 1); string m = got < must.Length ? must[got] : i % 3 == 0 ? a[dice.Next(a.Length)] : Yard[dice.Next(Yard.Length)];
            if (got >= must.Length && dice.Next(100) < 17) { if (Physics.CheckSphere(At(s.c.x + x, s.c.y + z) + Vector3.up * 3.4f, 2.6f, Art.StaticMask) || Reserved(s, x, z, 2)) continue; Put(cityTree(s), s.c.x + x, s.c.y + z, D(0, 360), .05f, false); got++; continue; }
            if (Lay(s, m, x, z, dice.Next(4) * 90 + D(-9, 9), Half(m))) got++;
        }
        foreach (var g in placed.Where(g => g.m == "Barracks" && (g.p - s.Pos).sqrMagnitude < B * B * 2).ToArray()) DrillYard(s, g.p, g.yaw);
    }
    static string cityTree(Site s) => Climate(s.c.x, s.c.y).y > .5f ? "Pine" : Seed(s) % 3 == 0 ? "Willow" : "TreeB";
    void DrillYard(Site s, Vector3 at, float yaw)
    {
        var f = Quaternion.Euler(0, yaw, 0); for (int i = -3; i <= 3; i++) { var q = at + f * new Vector3(i * 1.7f, 0, 9.5f); Lay(s, i % 3 == 0 ? "WeaponRack" : "DrillPost", q.x - s.c.x, q.z - s.c.y, yaw, .6f); }
        var u = at + f * new Vector3(6.6f, 0, 6.4f); Lay(s, "Drum", u.x - s.c.x, u.z - s.c.y, yaw + 180, .6f);
    }
    /// <summary>牌坊：只有四根柱子會擋人，中間七公尺可以騎馬、開戰車。</summary>
    void Gatehouse(Site s, Vector2 q, float yaw, int look)
    {
        var p = At(s.c.x + q.x, s.c.y + q.y); if (Reserved(s, q.x, q.y, 1)) return; var g = Arch.Prop("Paifang", p, yaw, root, false, look); if (!g) return; Clutter++;
        foreach (float x in new[] { -6f, -3.6f, 3.6f, 6f }) { var c = g.AddComponent<BoxCollider>(); c.center = new Vector3(x, 2.4f, 0); c.size = new Vector3(.8f, 4.8f, 1); } var top = g.AddComponent<BoxCollider>(); top.center = new Vector3(0, 6, 0); top.size = new Vector3(8, 2.4f, .6f);
    }

    void DressVillage(Site s)
    {
        var kit = Styles[4]; bool sea = s.dock.HasValue; Lay(s, "Well", -4.5f, 7, 0, 1.3f); Lay(s, "Shrine", 10 * Flip(s, 2), 14, 180, 1.4f); int got = 0;
        for (int i = 0; i < 150 && got < 22; i++) { float a = D(0, 6.28f), d = D(8, 30), x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d; string m = sea && i % 4 == 0 ? "FishRack" : i % 9 == 0 ? "PotStall" : i % 3 == 0 ? kit[dice.Next(kit.Length)] : Yard[dice.Next(Yard.Length)]; if (s.dock.HasValue && Vector2.Dot(V(x, z), s.sea) > 4 && Mathf.Abs(x * s.sea.y - z * s.sea.x) < 9) continue; if (Lay(s, m, x, z, D(0, 360), Half(m))) got++; }
        for (int i = 0; i < 3; i++) { float a = D(0, 6.28f), d = D(34, 44); Lay(s, "Grave", Mathf.Cos(a) * d, Mathf.Sin(a) * d, D(0, 360), 1.8f); }
    }
    void DressFort(Site s)
    {
        string[] kit = { "WeaponRack", "CratePile", "DrillPost", "Barrels", "SackPile", "HandCart", "Trough", "DrillPost", "Woodpile", "TeaSet" }; int got = 0; Lay(s, "Drum", 7, -5, 180, .7f);
        for (int i = 0; i < 120 && got < 20; i++) { float a = D(0, 6.28f), d = D(8, 27), x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d; string m = kit[dice.Next(kit.Length)]; if (Lay(s, m, x, z, Mathf.Atan2(-x, -z) * Mathf.Rad2Deg + D(-20, 20), Half(m))) got++; }
        for (int i = 0; i < 10; i++) { float a = i / 10f * 6.28f + .2f, d = 36; Lay(s, "Barricade", Mathf.Cos(a) * d, Mathf.Sin(a) * d, 90 - a * Mathf.Rad2Deg, 1.2f); }
    }

    /// <summary>打仗時的街道：翻倒的車、街壘、拒馬、燒焦的殘骸和黑煙。每座城的位置不同，中間一定留得出路。</summary>
    public static void WarDress(Site s, Transform works)
    {
        if (Web.On || s.kind != SiteKind.Town) return; var r = new System.Random(Seed(s) + 5); float F(float a, float b) => a + (float)r.NextDouble() * (b - a); int fires = 0;
        foreach (var d in new[] { V(1, 0), V(-1, 0), V(0, 1), V(0, -1) })
        {
            var n = V(-d.y, d.x); for (float t = F(17, 22); t < s.half - (d.y < 0 ? 34 : 12); t += F(8, 13))
            {
                int k = r.Next(3); string m = k == 0 ? "StreetWork" : k == 1 ? "Wreck" : "Barricade"; var q = d * t + n * (F(3.6f, 5.2f) * (r.Next(2) * 2 - 1)); var p = At(s.c.x + q.x, s.c.y + q.y);
                if (Vector3.Distance(p, Player.I.transform.position) < 5 || Physics.CheckBox(p + Vector3.up * 1.5f, new Vector3(1.7f, 1, 1.2f), Quaternion.identity, Art.StaticMask)) continue;
                float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg + F(-14, 14); var g = Arch.Prop(m, p, yaw, works, true); if (!g) return; var c = g.GetComponent<BoxCollider>(); var ob = g.AddComponent<NavMeshObstacle>(); ob.shape = NavMeshObstacleShape.Box; ob.center = c.center; ob.size = c.size; ob.carving = true; ob.carveOnlyStationary = false;
                if (m == "Wreck" && fires++ < 5) { var f = g.AddComponent<Burning>(); f.big = 1; }
            }
        }
        for (int i = 0; i < 4; i++) { float a = F(0, 6.28f), d = F(.45f, .8f) * s.half; var g = new GameObject("Smoke"); g.transform.SetParent(works, false); g.transform.position = At(s.c.x + Mathf.Cos(a) * d, s.c.y + Mathf.Sin(a) * d) + Vector3.up * 6; g.AddComponent<Burning>().big = 2.6f; }
    }
}

/// <summary>火和黑煙；離玩家太遠就不冒，省效能。</summary>
public class Burning : MonoBehaviour
{
    public float big = 1; float next; Light lamp;
    void Start() { if (big > 2) return; lamp = new GameObject("Glow").AddComponent<Light>(); lamp.transform.SetParent(transform, false); lamp.transform.localPosition = Vector3.up * 1.2f; lamp.type = LightType.Point; lamp.range = 9; lamp.color = new Color(1, .5f, .18f); }
    void Update()
    {
        var cam = Camera.main; if (!cam) return; float d = (cam.transform.position - transform.position).magnitude; if (lamp) { lamp.enabled = d < 60; lamp.intensity = 1.3f + Mathf.PerlinNoise(Time.time * 7, transform.position.x) * 1.3f; }
        if ((next -= Time.deltaTime) > 0 || d > 170) return; next = big > 2 ? .22f : .11f; var p = transform.position;
        if (big < 2) Art.Puff(p + new Vector3(Random.Range(-.5f, .5f), .35f, Random.Range(-.5f, .5f)), new Color(1, Random.Range(.4f, .7f), .12f, .9f), 1, .55f, .8f, .5f);
        if (big > 2 || Random.value < .5f) Art.Puff(p + Vector3.up * 1.2f, new Color(.09f, .085f, .08f, .5f), 1, big * 1.5f, big * 1.2f, 3.2f);
    }
}
