using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

/// <summary>攻城時關上的城門：擋人也擋子彈，耐久打完才會倒下。本物件的 +Z 朝城外。</summary>
public class SiegeGate : MonoBehaviour
{
    public const float Full = 4500;
    public float hp = Full; public bool Broken => hp <= 0;
    readonly List<Transform> leaf = new List<Transform>(); NavMeshObstacle ob; float fall = -1;

    public static SiegeGate Make(Vector3 at, Vector3 dir, float hp)
    {
        var g = new GameObject("SiegeGate").AddComponent<SiegeGate>(); g.transform.SetPositionAndRotation(at, Quaternion.LookRotation(dir)); g.hp = hp;
        foreach (int s in new[] { -1, 1 })
        {
            var hinge = new GameObject("Leaf").transform; hinge.SetParent(g.transform, false); hinge.localPosition = new Vector3(s * 1.48f, -.05f, .6f); g.leaf.Add(hinge);
            Part(hinge, new Vector3(0, 2.75f, 0), new Vector3(2.93f, 5.5f, .26f), new Color(.36f, .17f, .1f), true);
            foreach (float y in new[] { .7f, 2.4f, 4.1f }) Part(hinge, new Vector3(0, y, .15f), new Vector3(2.9f, .2f, .06f), new Color(.17f, .17f, .18f), false);      // 鐵箍與門釘
            for (int i = 0; i < 4; i++) for (int j = 0; j < 2; j++) Part(hinge, new Vector3(-1.05f + i * .7f, 1.55f + j * 1.7f, .16f), new Vector3(.17f, .17f, .1f), new Color(.72f, .55f, .22f), false);
        }
        g.ob = g.gameObject.AddComponent<NavMeshObstacle>(); g.ob.shape = NavMeshObstacleShape.Box; g.ob.center = new Vector3(0, 2, .6f); g.ob.size = new Vector3(7, 6, 1); g.ob.carving = true; g.ob.carveOnlyStationary = false;
        if (hp <= 0) g.Break(true);
        return g;
    }

    static void Part(Transform p, Vector3 at, Vector3 size, Color c, bool solid)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Cube); q.layer = Art.StaticLayer; if (!solid) DestroyImmediate(q.GetComponent<Collider>());
        q.transform.SetParent(p, false); q.transform.localPosition = at; q.transform.localScale = size; Art.Tint(q, c);
    }

    /// <summary>攻方各人的位置：近戰貼著門，手槍在前、步槍在後。</summary>
    public Vector3 Spot(int slot, Weapon w)
    {
        bool gun = w != null && w.ranged; int wide = gun ? 7 : 4; float x = (slot % wide - (wide - 1) / 2f) * 1.45f, z = gun ? (w.kind == 2 ? 17 : 12) + slot / wide * 2.2f : 2 + slot / wide % 4 * 1.5f;
        var p = transform.TransformPoint(x, 0, z); p.y = World.H(p.x, p.z); return p;
    }
    public Vector3 AimAt => transform.TransformPoint(Random.Range(-1.6f, 1.6f), Random.Range(.8f, 3), .7f);

    public void Hit(float d, Vector3 at)
    {
        if (Broken) return; hp -= d; Art.Puff(at, new Color(.45f, .3f, .18f, .8f), 4, .2f, 1.6f, .5f); if (Random.value < .5f) Sfx.Play("hit", at, .5f);
        if (hp <= 0) Break(false);
    }

    void Break(bool quiet)
    {
        hp = 0; fall = quiet ? 1 : 0; ob.enabled = false; foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        if (quiet) { Lay(1); return; }
        var p = transform.position + Vector3.up * 2; Sfx.Play("boom", p); Art.Puff(p, new Color(.5f, .42f, .32f, .8f), 30, 1.8f, 5, 1.8f); HUD.Toast("城門被攻破了！"); Game.I.Breached();
    }

    /// <summary>有人從裡面開門：兩扇門往城裡轉開。</summary>
    public void Unbar() { if (Broken) return; hp = 0; fall = 0; swing = true; ob.enabled = false; foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false; Sfx.Play("thud", transform.position, 1); } bool swing;
    void Update() { if (fall < 0 || fall >= 1) return; fall = Mathf.Min(1, fall + Time.deltaTime * 1.3f); Lay(fall * fall); }
    void Lay(float k) { if (swing) { foreach (var l in leaf) { float s = Mathf.Sign(l.localPosition.x); var piv = new Vector3(s * 2.95f, -.05f, .6f); l.localRotation = Quaternion.Euler(0, s * 86 * k, 0); l.localPosition = piv + l.localRotation * new Vector3(-s * 1.47f, 0, 0); } return; } foreach (var l in leaf) l.localRotation = Quaternion.Euler(-88 * k, l.localPosition.x * 5 * k, 0); }
}

public partial class Game
{
    public readonly List<SiegeGate> gates = new List<SiegeGate>(); const int WallMen = 12;
    /// <summary>城門全部完好，城內城外不通。</summary>
    public bool Shut => holes.Count == 0 && gates.Count > 0 && gates.All(g => g && !g.Broken);
    public SiegeGate MainGate => gates.Count > 0 ? gates[0] : null;
    /// <summary>攻城時城門或城牆已經開了，還在城外的弟兄要衝進去的地方；不用衝就回傳 null。</summary>
    public Vector3? Way(Npc n)
    {
        var g = battle; if (g == null || !g.live || g.side != 0 || g.site == null || gates.Count == 0 || Shut || n.onWall || n.Climbing) return null; var p = n.transform.position;
        if (Within(g.site, p) || Flat(p, g.site.Pos) > g.site.half + 60) return null; Vector3 best = default; float far = 1e9f;
        foreach (var k in gates) if (k && k.Broken && Flat(k.transform.position, p) < far) { far = Flat(k.transform.position, p); best = k.transform.position; }
        foreach (var h in holes) if (Flat(h.Face, p) < far) { far = Flat(h.Face, p); best = h.Face; }
        if (far > 1e8f) return null; var into = g.site.Pos - best; into.y = 0; into.Normalize(); int c = party.IndexOf(n); return World.OnNav(best + into * (13 + c % 3 * 2) + new Vector3(into.z, 0, -into.x) * (c % 5 - 2) * 1.6f, 5, out var q) ? q : (Vector3?)null;
    }
    /// <summary>守城的一方打不壞自己的門。</summary>
    public bool MayBreach(Actor a) => battle != null && (a is Npc n && !n.follower ? n.fac == battle.a || battle.ua.Contains(n) : battle.side != 1);
    static bool Walled(Battle g) => g != null && g.site != null && g.site.kind == SiteKind.Town;

    void CloseGates(Battle g)
    {
        OpenGates(); if (holes.Count > 0 && holes[0].site != g.site) Mend(); if (!Walled(g)) return;
        foreach (var d in new[] { Vector3.forward, Vector3.right, Vector3.left }.OrderByDescending(k => Vector3.Dot(k, g.dir)))
            gates.Add(SiegeGate.Make(World.At(g.pos.x + d.x * g.site.half, g.pos.z + d.z * g.site.half), d, gates.Count == 0 ? g.gateHp : SiegeGate.Full * GateMul(g.site) * SideGate));
        if (Shut) { ManWall(g); LayLadders(g); }
    }

    void OpenGates() { ClearLadders(); foreach (var g in gates) if (g) Destroy(g.gameObject); gates.Clear(); }

    /// <summary>城牆頂上的位置；o 是離城門的橫向距離。</summary>
    public static bool WallGap(Site s, Vector3 dir, float a, float b)
    {
        foreach (var hole in I.holes)
            if (hole.site == s && hole.dir == dir && hole.o + 5.4f >= Mathf.Min(a,b) && hole.o - 5.4f <= Mathf.Max(a,b)) return true;
        return false;
    }
    public static bool WallTop(Site s, Vector3 dir, float o, out Vector3 p)
    {
        p = s.Pos + dir * (s.half - .1f) + Vector3.Cross(Vector3.up, dir) * o; if (WallGap(s, dir, o, o)) return false; bool ok = Physics.Raycast(new Vector3(p.x, s.Pos.y + 16, p.z), Vector3.down, out var h, 20, Art.StaticMask) && h.point.y > s.Pos.y + 3.5f; if (ok) p = h.point; return ok;
    }

    /// <summary>守軍優先挑步兵上城牆，不夠時騎兵下馬；倒下的由城內的人補上。</summary>
    void ManWall(Battle g)
    {
        var up = g.ub.Where(n => n && !n.dead && (n.onWall || n.posting)).ToList(); var free = g.ub.Where(n => n && !n.dead && !n.onWall && !n.posting).OrderBy(n => (n.Mounted ? 2 : 0) + (n.w.kind == 2 ? 0 : 1)).ToList();
        int men = WallMen + Def(g.site, Wall) * 3, few = Web.Pick(2, 2, 1); void Man(Vector3 dir, int from, int count)
        {
            for (int i = 0; i < count && free.Count > 0; i++)
            {
                if (up.Any(n => n.slot == from + i)) continue;
                float offset = (i % 2 == 0 ? 1 : -1) * (10.5f + i / 2 * 3.1f);
                if (!WallTop(g.site, dir, offset, out var p) || WallGap(g.site, dir, offset, offset > 0 ? StairAt[0] : StairAt[1])) continue;
                free[0].Post(p, from + i, dir, g.muster > 0); free.RemoveAt(0);
            }
        }
        if (up.Count + free.Count >= 6) for (int k = 1; k < gates.Count; k++) if (gates[k]) Man(gates[k].transform.forward, k * 100, few);      // 先留幾個人守側門，其餘全上正門
        Man(g.dir, 0, men - few * (gates.Count - 1));
    }

    /// <summary>城門關著時的部署：攻方打門、壓制城牆；守方補滿城牆。</summary>
    void SiegeOrders(Battle g)
    {
        int gun = 0, blade = 0; var men = (g.side == 0 ? g.ua.Concat(party.Where(u => u && !u.dead && mode[u.squadId] == Charge && Flat(u.transform.position, g.pos) < g.site.half + 140)) : g.ua).Where(n => n && !n.dead).ToList(); var away = Shut ? FlankOrders(g) : new HashSet<Npc>(); LadderOrders(g, men.Where(n => !away.Contains(n)).ToList()); if (!Shut) return;
        var near = gates.OrderBy(k => Flat(k.transform.position, Player.I.transform.position)).First();      // 你帶的弟兄打離你最近的門
        foreach (var n in men) { if (n.onWall || n.Climbing || away.Contains(n) || Within(g.site, n.transform.position)) continue; n.gate = n.follower ? near : MainGate; n.slot = n.w != null && n.w.ranged ? gun++ : blade++; }
        ManWall(g);
    }

    /// <summary>側門的耐久是正門的幾成。</summary>
    const float SideGate = .6f;
    public static string GateName(Vector3 d) => d.z > .5f ? "北門" : d.x > .5f ? "東門" : d.x < -.5f ? "西門" : "南門";
    /// <summary>攻方主力打正門，另外約四分之一的人分成小隊繞去打側門；人太少就不分兵。</summary>
    HashSet<Npc> FlankOrders(Battle g)
    {
        var away = new HashSet<Npc>(); if (g.muster > 0 || gates.Count < 2) return away; var men = g.ua.Where(n => n && !n.dead && !n.onWall && !n.Climbing && !Within(g.site, n.transform.position)).ToList();
        int want = men.Count < 5 ? 0 : Mathf.Max(1, men.Count / 4), sides = want >= 6 ? Mathf.Min(2, gates.Count - 1) : 1; if (want == 0) return away;
        for (int k = 1; k <= sides; k++)
        {
            var at = gates[k]; int need = want / sides, i = 0;
            foreach (var n in men.Where(n => !away.Contains(n)).OrderBy(n => n.gate == at ? 0 : 1).ThenBy(n => Flat(n.transform.position, at.transform.position)).Take(need).ToList()) { n.gate = at; n.slot = i++; away.Add(n); }
        }
        if (!g.flank) { g.flank = true; if (g.side >= 0) { string a = GateName(MainGate.transform.forward), b = GateName(gates[1].transform.forward); if (g.side == 1) HUD.Toast(sides > 1 ? $"敵軍主力打{a}，另有小隊繞去打兩邊的側門" : $"敵軍主力打{a}，另有小隊繞去打{b}"); else HUD.Toast(sides > 1 ? $"我軍主力打{a}，另派小隊去打兩邊的側門" : $"我軍主力打{a}，另派小隊去打{b}"); } }
        return away;
    }

    public void Breached()
    {
        if (battle == null) return; if (MainGate) battle.gateHp = MainGate.hp; int i = 0;
        foreach (var n in battle.ub) if (n && !n.dead && (n.onWall || n.posting)) n.Unpost(battle.dir, i++ * .25f);
        battle.wave = 0;
    }

    // ============================================================ 城牆的石階：每座城門左右各一道
    /// <summary>石階平台的橫向位置；樓梯從那裡往同一個方向下去。</summary>
    public static readonly float[] StairAt = { 23, -12 }; const float StairRun = 10.4f;
    /// <summary>從牆頂走到地面的路線：牆頂、平台、階底。</summary>
    public static Vector3[] StairWay(Site s, Vector3 dir, float o)
    {
        float at = Mathf.Abs(o - StairAt[0]) < Mathf.Abs(o - StairAt[1]) ? StairAt[0] : StairAt[1]; var side = Vector3.Cross(Vector3.up, dir) * StairSide; Vector3 P(float depth, float x, float y) { var p = s.Pos + dir * (s.half - depth) + Vector3.Cross(Vector3.up, dir) * at + side * x; p.y = s.Pos.y + y; return p; }
        var foot = P(2.2f, StairRun, 0); foot.y = World.H(foot.x, foot.z); return new[] { P(.1f, 0, 5.4f), P(2.2f, 0, 5.87f), P(2.2f, 1.2f, 5.87f), foot };
    }
    /// <summary>城牆模型的 +x 在城內看是往左還是往右。</summary>
    public const int StairSide = -1;

    /// <summary>在城牆頂上或石階上（離地兩公尺以上）。</summary>
    public static bool ByRampart(Vector3 p) { foreach (var s in World.Sites) { if (s.kind != SiteKind.Town) continue; float m = Mathf.Max(Mathf.Abs(p.x - s.c.x), Mathf.Abs(p.z - s.c.y)); if (Mathf.Abs(m - s.half) < 5.5f && p.y > s.Pos.y + 1.8f) return true; } return false; }
    /// <summary>站在城牆頂上（含垛口邊緣）。</summary>
    public static bool OnRampart(Vector3 p) { foreach (var s in World.Sites) { if (s.kind != SiteKind.Town) continue; float m = Mathf.Max(Mathf.Abs(p.x - s.c.x), Mathf.Abs(p.z - s.c.y)); if (Mathf.Abs(m - s.half) < 4.5f && p.y > s.Pos.y + 3.2f) return true; } return false; }

    // ============================================================ 死守：沒拿下城中心，守軍就一直補上來
    const float CoreR = 20, SeizeTime = 8; static int HardMax => Web.Pick(36, 22, 12);

    void Harden(Battle g) { if (g.hard || g.site == null || g.side != 0) return; g.hard = true; int z = g.site.Size; g.rb += Muscle(g.site); if (!g.own) g.ra += z == 2 ? 40 : z == 1 ? 40 : 32; }
    static float GateMul(Site s) => (s.Size == 2 ? 1.7f : s.Size == 1 ? 1 : .7f) * (1 + .35f * (Mine(s) ? s.def[Wall] : 0));
    /// <summary>還能調多少援兵：超大城源源不絕，普通城兩三批，小城和營寨一批就沒了。</summary>
    static int PoolOf(Site s) => s.Size == 2 ? 100000 : s.Size == 1 ? 30 : 16;

    /// <summary>玩家這邊殺了守軍，整座城動員起來。</summary>
    void Rouse(Npc n)
    {
        var s = n.site; if (s == null || !s.Capturable || n.fac != s.owner || s.owner == Fac.Player || battle != null && battle.site == s) return; if (Assault(s)) return;
        if (s.fight <= 0) { s.wave = 0; s.pool = PoolOf(s); HUD.Toast(s.Size == 2 ? $"{s.name}全城戒備！大城的守軍源源不絕，要一鼓作氣攻進中心才能斷掉援兵" : $"{s.name}全城戒備！守軍正在調援兵"); } s.fight = 60;
    }

    /// <summary>每秒檢查：我方在城中心的人不比守軍少，撐幾秒就算拿下；全部被趕出去，守軍又會開始調兵。</summary>
    void Defend(Site s, int atk, int def, float dt)
    {
        bool siege = battle != null && battle.site == s && battle.hard && battle.live; s.fight -= dt; if (!siege && s.fight <= 0) { s.seize = 0; s.seized = false; return; }
        if (atk > 0 && atk >= def) s.seize = Mathf.Min(SeizeTime, s.seize + dt); else if (atk == 0 || !s.seized) s.seize = Mathf.Max(0, s.seize - dt * .5f);
        if (!s.seized && s.seize >= SeizeTime) { s.seized = true; if (siege) battle.rb = Mathf.Min(battle.rb, 6); HUD.Toast($"拿下{s.name}中心！守軍斷了援兵，把剩下的清掉"); Sfx.Play("gong", Player.I.transform.position, .7f); }
        else if (s.seized && s.seize <= 0) { s.seized = false; HUD.Toast($"守軍奪回{s.name}中心，又開始調兵了"); }
        if (siege || s.seized || (s.wave -= dt) > 0) return;
        int z = s.Size; s.wave = z == 2 ? 5 : 8; int max = z == 2 ? 38 : z == 1 ? 30 : 22, k = Mathf.Min(s.pool, z == 2 ? 6 : 4); var pl = Player.I.transform.position; var at = Inside(s, pl - s.Pos);
        for (int i = 0; i < k && s.garrison.Count < max; i++)
        {
            s.pool--;
            World.OnNav(World.At(at.x + i % 2 * 1.4f, at.z + i / 2 * 1.4f), 5, out var p); var n = Soldier(s.owner, p, s); n.home = s.Pos; n.march = i % 2 == 0 || Flat(pl, s.Pos) > 80 ? s.Pos : pl;
        }
    }

    // ============================================================ 街壘與掩體：打仗時才擺出來，平時街道暢通
    void Unfortify(Site s) { if (s.works) Destroy(s.works.gameObject); s.works = null; foreach (var g in AtGun.All.ToArray()) if (g.site == s && g.battle == null) g.Retire(); }

    void Fortify(Site s)
    {
        if (s.works || !s.Capturable) return; s.works = new GameObject("Works").transform; LayWorks(s); var r = new System.Random(s.name.Length * 31 + (int)s.c.x * 7 + (int)s.c.y); float F(float a, float b) => a + (float)r.NextDouble() * (b - a); var pl = Player.I.transform.position;
        void Block(string m, float x, float z, float yaw, bool test)
        {
            var p = World.At(s.c.x + x, s.c.y + z); if (Flat(p, pl) < 4 || test && Physics.CheckSphere(p + Vector3.up * 2.2f, 1.9f, Art.StaticMask)) return;
            var go = Art.Spawn(m, p - Vector3.up * .05f, yaw, s.works, true); Art.SetLayer(go, Art.StaticLayer); var inv = go.transform.worldToLocalMatrix; var b = new Bounds(); bool any = false;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh; var mb = mf.sharedMesh.bounds; var mt = inv * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++) { var q = mt.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1))); if (any) b.Encapsulate(q); else b = new Bounds(q, Vector3.zero); any = true; }
            }
            Arch.Dress(go, m); var ob = go.AddComponent<NavMeshObstacle>(); ob.shape = NavMeshObstacleShape.Box; ob.center = b.center; ob.size = b.size; ob.carving = true; ob.carveOnlyStationary = false;
        }
        float Wide(string m) { var go = Art.Spawn(m, Vector3.down * 500, 0, s.works, true); var b = new Bounds(go.transform.position, Vector3.zero); foreach (var k in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(k.bounds); go.SetActive(false); Destroy(go); return Mathf.Max(1, b.size.x); }
        World.WarDress(s, s.works);
        if (s.kind == SiteKind.Town)
        {
            // 每條大街四道街壘，缺口左右交錯，得繞著打進去
            float bw = Wide("Sandbag"), fw = Wide("Fence");
            foreach (var d in new[] { Vector3.forward, Vector3.right, Vector3.left, Vector3.back })
            {
                var side = Vector3.Cross(Vector3.up, d); float yaw = Quaternion.LookRotation(d).eulerAngles.y;
                for (int row = 0; 14 + row * 10.5f < s.half - (d == Vector3.back ? 32 : 13); row++)
                {
                    float at = 14 + row * 10.5f, w = row % 2 == 0 ? bw : fw, sg = (row + (d.x != 0 ? 1 : 0)) % 2 == 0 ? 1 : -1; string m = row % 2 == 0 ? "Sandbag" : "Fence";
                    for (float o = 8 - w / 2; o + w / 2 > -2; o -= w) { var q = d * at + side * (o * sg); Block(m, q.x, q.z, yaw, false); }
                    var c = d * (at + 4.5f) - side * (sg * 5.6f); Block(row % 2 == 0 ? "Crate" : "Hay", c.x, c.z, F(0, 90), false);
                }
            }
            // 城外的掩體：木盾、土堆、沙包，大路中間留空
            if (battle != null && battle.site == s)
            {
                var d = battle.dir; var side = Vector3.Cross(Vector3.up, d); float yaw = Quaternion.LookRotation(-d).eulerAngles.y;
                foreach (var (o, a, gap, k) in new[] { (14.5f, 9f, 9.5f, "Mantlet"), (26f, 19f, 9f, "Berm"), (38f, 7f, 10f, "Berm"), (39.5f, 12f, 10f, "Sandbag"), (55f, 8f, 11f, "Berm") })
                    for (int i = 0; i < Web.Pick(3, 2, 1); i++) foreach (int q in new[] { -1, 1 }) { var c = d * (s.half + o + F(-1.2f, 1.2f)) + side * q * (a + i * gap + F(-1.2f, 1.2f)); var wp = s.Pos + c; if (World.RiverDist(wp.x, wp.z) > 14 && World.Shore(wp.x, wp.z) > 6) Block(k, c.x, c.z, yaw + F(-9, 9), false); }
            }
            // 街區裡的掩體；避開掌櫃、馬販子、警局與酒館門口
            var keep = new[] { new Vector2(22, -21), new Vector2(-21, -20), new Vector2(-21, 21), new Vector2(25, -6), new Vector2(-36, -42), new Vector2(9, -44) }; string[] kit = { "Sandbag", "Crate", "Fence", "Hay", "Sandbag", "Jar" };
            for (int i = 0; i < s.half * 1.2f; i++) { float x = F(18, s.half - 6) * (i % 2 * 2 - 1), z = F(18, s.half - 6) * (i / 2 % 2 * 2 - 1); if (keep.All(k => (k - new Vector2(x, z)).magnitude > 6)) Block(kit[i % 6], x, z, r.Next(4) * 45, true); }
        }
        else for (int i = 0; i < 26; i++) { float a = F(0, 6.28f), d = F(8, 27), x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d; Block(i % 3 == 2 ? "Crate" : i % 3 == 1 ? "Fence" : "Sandbag", x, z, 90 - a * Mathf.Rad2Deg, true); }
    }
}
