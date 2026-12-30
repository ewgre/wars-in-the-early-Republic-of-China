using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>防禦工事：領主花錢、花時間替自己的據點加固。地刺和地雷只有開戰時才會傷人。</summary>
public partial class Game
{
    public const int Wall = 0, Spike = 1, Mine0 = 2, Barrack = 3, Gun = 4, Drill = 5, WorkKinds = 6, WorkMax = 3;
    public static readonly string[] WorkName = { "加固城牆", "城外地刺", "地雷陣", "兵營", "反坦克砲", "精練守軍" };
    static readonly string[] WorkNote = { "城門耐久與城牆守軍增加", "敵人踩上去會受傷、走不快", "開戰時敵人踩到才會爆炸，平常不會", "每個月自己招募並訓練守軍，也比較不會叛變", "專門對付戰車，由兩名砲手操作", "守軍練成老兵、精銳、王牌，換上更好的槍，也比較不會叛變" };
    static readonly int[,] WorkCost = { { 800, 1800, 4000 }, { 600, 1400, 3000 }, { 900, 2000, 4500 }, { 1200, 2800, 6000 }, { 1500, 3000, 6000 }, { 5000, 12000, 26000 } }, WorkTime = { { 2, 4, 6 }, { 1, 2, 4 }, { 2, 4, 6 }, { 3, 5, 8 }, { 2, 4, 6 }, { 3, 5, 8 } };
    public static int CostOf(int k, int lv) => WorkCost[k, lv]; public static int TimeOf(int k, int lv) => WorkTime[k, lv];

    /// <summary>這裡的工事等級。別人的城依大小本來就有一些，新手沒那麼容易打下來。</summary>
    public static int Def(Site s, int k)
    {
        int b = Mine(s) || s.kind != SiteKind.Town ? 0 : k == Wall ? s.Size : k == Spike ? 1 + s.Size / 2 : k == Mine0 ? s.Size / 2 : 0; return Mathf.Max(b, s.def[k]);
    }
    static int DefSum(Site s) => Enumerable.Range(0, WorkKinds).Sum(k => Def(s, k));
    /// <summary>不在場時最多屯多少守軍。</summary>
    public static int TroopCap(Site s) => Web.Pick(12, 12, 8) + (s.Pill ? Web.Pick(6, 4, 3) : 0) + (Mine(s) ? s.def[Barrack] * 10 + GeneralGuard(s) : 0);
    public int WorksPay => World.Sites.Where(Mine).Sum(s => s.def[Barrack] * 15 + s.def[Mine0] * 8 + s.def[Gun] * 8 + s.def[Drill] * 25);

    public void WorksMenu()
    {
        var o = new List<(string, Action)>(); string t = "工事很花錢，也要等好幾個月。一座據點一次只能蓋一樣，城丟了工事會被拆掉一級。\n";
        var owned = World.Sites.Where(k => k.Capturable && Mine(k)).OrderByDescending(Threatened).ToList();
        if (owned.Count > 0) o.Add(("批量修建工事", BulkWorks));
        foreach (var x in owned)
        {
            var s = x; string has = $"{string.Join("　", Enumerable.Range(0, WorkKinds).Where(k => s.def[k] > 0).Select(k => $"{WorkName[k]} {s.def[k]}"))}{(s.building >= 0 ? $"　（正在蓋{WorkName[s.building]}，還要 {s.buildLeft} 個月）" : "")}";
            o.Add((has == "" ? $"{s.name}的工事" : $"{s.name}的工事　{has.TrimStart('　')}", () => WorksAt(s)));
        }
        if (owned.Count == 0) t += "\n你還沒有領地。先打下一座據點。"; o.Add(("返回", LordMenu)); HUD.Menu("防禦工事", t, o.ToArray()); HUD.back = LordMenu;
    }

    void BulkWorks()
    {
        var options = new List<(string, Action)>();
        for (int i = 0; i < WorkKinds; i++)
        {
            int k = i;
            var sites = World.Sites.Where(s => Mine(s) && s.Capturable && s.building < 0 && s.def[k] < WorkMax && (k != Wall || s.kind == SiteKind.Town)).ToList();
            if (sites.Count == 0) continue;
            int cost = sites.Sum(s => WorkCost[k, s.def[k]]);
            options.Add(($"{WorkName[k]}　{sites.Count} 座　共 {cost} 大洋", () => {
                if (money < cost) { HUD.Toast("大洋不夠"); return; }
                foreach (var s in sites) Construct(s, k);
                WorksMenu();
            }));
        }
        options.Add(("返回", WorksMenu));
        HUD.Menu("批量修建工事", $"大洋 {money}　選一項讓所有空閒領地升一級。", options.ToArray());
        HUD.back = WorksMenu;
    }

    public void WorksAt(Site s)
    {
        var o = new List<(string, Action)>(); string t = $"大洋 {money}　　守軍 {(s.live ? s.garrison.Count(n => n && !n.dead) : s.troops)}" + (s.building >= 0 ? $"\n正在進行：{WorkName[s.building]}，還要 {s.buildLeft} 個月" : "\n目前沒有工程") + "\n";
        for (int i = 0; i < WorkKinds; i++)
        {
            int k = i; t += $"\n{WorkName[k]}　{s.def[k]}/{WorkMax} 級　{WorkNote[k]}"; if (k == Wall && s.kind != SiteKind.Town || s.def[k] >= WorkMax) continue;
            int c = WorkCost[k, s.def[k]], d = WorkTime[k, s.def[k]]; o.Add(($"{WorkName[k]} 升到 {s.def[k] + 1} 級　{c} 大洋　{d} 個月", () => { Construct(s, k); WorksAt(s); }));
        }
        int add = Mathf.Min(10, TroopCap(s) - Guards(s)); if (add > 0) o.Add(($"馬上增派守軍 {add} 人　{add * GuardCost} 大洋", () => { AddGuards(s); WorksAt(s); }));
        o.Add(("返回", WorksMenu)); HUD.Menu(s.name + "的防禦工事", t, o.ToArray()); HUD.back = WorksMenu;
    }

    public const int GuardCost = 40; public const float CalmTime = 240;
    public static int Guards(Site s) => s.live ? s.garrison.Count(n => n && !n.dead) : s.troops;
    public bool AddGuards(Site s) { int k = Mathf.Min(10, TroopCap(s) - Guards(s)); if (!Mine(s) || k <= 0 || !Pay(k * GuardCost)) return false; if (s.live) for (int i = 0; i < k; i++) Soldier(s.owner, Near(s, 14), s); else s.troops += k; HUD.Toast($"{k} 名守軍進駐{s.name}"); return true; }
    /// <summary>守軍的底子：兵營加體力和傷害；精練一級就是高一階的兵，槍也換好的。</summary>
    void Toughen(Npc n, Site s)
    {
        float up = 1 + s.def[Barrack] * .12f; n.maxHp *= up; n.dmgMul *= up; n.hp = n.maxHp; for (int i = 0; i < s.def[Drill]; i++) RankStats(n, (int)LocalTroops(s)); DrillArm(n, s);
    }
    static void DrillArm(Npc n, Site s) { int lv = s.def[Drill]; if (lv > 0 && n.gun == null) n.Arm(Weapon.All[Trait.ArmOf((int)LocalTroops(s), n.Mounted ? 1 : 0, lv == 3 && Random.value < .6f ? 2 : lv, n.Mounted, lv > 1)]); }
    /// <summary>不在場時這裡守得多穩：工事一級多 12%，守軍每練一級多 35%。</summary>
    static float Grip(Site s) => Mine(s) ? 1 + (DefSum(s) - s.def[Drill]) * .12f + s.def[Drill] * .35f : 1;
    public bool Construct(Site s, int k)
    {
        if (!Mine(s) || s.def[k] >= WorkMax) return false; if (s.building >= 0) { HUD.Toast($"{s.name}正在蓋{WorkName[s.building]}，蓋好才能再動工"); return false; }
        int c = WorkCost[k, s.def[k]]; if (money < c) { HUD.Toast($"大洋不夠，要 {c}"); return false; }
        money -= c; s.building = k; s.buildLeft = WorkTime[k, s.def[k]]; Sfx.Play("coin", Player.I.transform.position); HUD.Toast(k == Drill ? $"{s.name}開始精練守軍，{s.buildLeft} 個月後練成" : $"{s.name}開始蓋{WorkName[k]}，{s.buildLeft} 個月後完工"); return true;
    }

    /// <summary>每個月初：工程進度，兵營自己招兵練兵。</summary>
    void WorksMonth()
    {
        foreach (var s in World.Sites)
        {
            if (!Mine(s)) { s.building = -1; continue; }
            if (s.building >= 0 && --s.buildLeft <= 0) { s.def[s.building]++; if (s.building == Drill && s.live) foreach (var n in s.garrison) if (n && !n.dead) { RankStats(n, (int)LocalTroops(s)); DrillArm(n, s); } HUD.Toast(s.building == Drill ? $"{s.name}的守軍練成{RankName[s.def[Drill]]}了" : $"{s.name}的{WorkName[s.building]}完工了（{s.def[s.building]} 級）"); s.building = -1; }
            int lv = s.def[Barrack]; if (lv == 0) continue; int have = s.live ? s.garrison.Count(n => n && !n.dead) : s.troops, add = Mathf.Min(1 + lv * 2, TroopCap(s) - have);
            if (add <= 0) continue; if (s.live) for (int i = 0; i < add; i++) Soldier(s.owner, Near(s, 14), s); else s.troops += add;
        }
    }

    /// <summary>換了主人：工事拆掉一級，工程停擺。</summary>
    static void Wreck(Site s) { for (int k = 0; k < WorkKinds; k++) s.def[k] = Mathf.Max(0, s.def[k] - 1); s.building = -1; }

    static int[] WorksState() => World.Sites.SelectMany(s => s.def.Concat(new[] { s.building, s.buildLeft })).ToArray();
    static void LoadWorks(int[] d, int sites)
    {
        int n = d == null || sites == 0 ? 0 : d.Length / sites, m = n - 2; for (int i = 0; i < World.Sites.Count; i++) { var s = World.Sites[i]; bool ok = n > 2 && d.Length >= (i + 1) * n; for (int k = 0; k < WorkKinds; k++) s.def[k] = ok && k < m ? Mathf.Clamp(d[i * n + k], 0, WorkMax) : 0; s.building = ok ? d[i * n + m] : -1; s.buildLeft = ok ? d[i * n + m + 1] : 0; }
    }

    // ============================================================ 現場：地刺、地雷、砲位
    /// <summary>打仗時在城外擺出來；掛在街壘底下，打完一起撤掉。</summary>
    void LayWorks(Site s)
    {
        int sp = Def(s, Spike), mn = Def(s, Mine0), gn = Def(s, Gun); if (sp + mn + gn == 0) return; bool town = s.kind == SiteKind.Town; float edge = town ? s.half : 30; var r = new System.Random((int)s.c.x * 3 + (int)s.c.y); float F(float a, float b) => a + (float)r.NextDouble() * (b - a);
        bool war = battle != null && battle.site == s; foreach (var d in !town && war ? new[] { battle.dir } : town ? new[] { Vector3.forward, Vector3.right, Vector3.left } : new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left })
        {
            var side = Vector3.Cross(Vector3.up, d); Vector3 At(float o, float q) { var p = s.Pos + d * (edge + o) + side * q; return World.At(p.x, p.z); } bool Dry(Vector3 p) => World.Shore(p.x, p.z) > 6 && World.RiverDist(p.x, p.z) > 14;
            for (int row = 0; row < sp; row++) for (int k = -3; k <= 3; k++) { var p = At(20 + row * 6, k * 5.2f + (row % 2) * 2.6f); if (!Dry(p)) continue; var go = Art.Spawn("Spikes", p, Quaternion.LookRotation(d).eulerAngles.y, s.works, true); Trap.Lay(go, s, Trap.Stake, side); }
            for (int k = 0; k < mn * 9; k++) { var p = At(F(23, 40), war && !town ? F(-14, 14) : F(-20, 20)); if (!Dry(p)) continue; Trap.Lay(Art.Spawn("MineMound", p, F(0, 360), s.works, true), s, Trap.Buried, side); }
        }
        for (int k = 0; k < gn; k++) { var d = battle != null && battle.site == s ? battle.dir : Vector3.forward; var side = Vector3.Cross(Vector3.up, d); var p = s.Pos + d * (edge + 7) + side * (k == 0 ? 9 : k == 1 ? -9 : 15); AtGun.Place(World.At(p.x, p.z), d, s.owner, battle != null && battle.site == s ? battle : null, s); }
    }

    /// <summary>自己的城遇襲（不是正式會戰）也會拉起防線；敵人走光一陣子後收起來。</summary>
    void Alert(Site s, bool alarm)
    {
        if (!Mine(s)) return; if (alarm) { if (!s.works && DefSum(s) > 0) Fortify(s); s.alert = 40; } else if (s.alert > 0 && (s.alert -= 1) <= 0 && (battle == null || battle.site != s)) Unfortify(s);
    }
    /// <summary>現在是不是在打仗；平常踩到地雷不會爆炸。</summary>
    public bool AtArms(Site s) => battle != null && battle.site == s && battle.live || s.fight > 0 || s.alert > 0;
    /// <summary>對守城的一方來說，這個人是不是敵人。</summary>
    public bool Raider(Actor a, Site s)
    {
        if (a.dead || a.fac >= Fac.Civil || a.fac == s.owner) return false; var g = battle != null && battle.site == s ? battle : null;
        if (a.fac == Fac.Player) return !s.fief && (g != null && g.side >= 0 ? g.side == 0 : AtWar(Fac.Player, s.owner)); return a is Npc n && g != null && n.battle == g ? g.ua.Contains(n) : AtWar(a.fac, s.owner) && !(a is Npc k && k.ally);
    }

    // ============================================================ 自己帶兵攻城：城門一樣會關
    /// <summary>沒有調集大軍、只帶自己的部隊去打：守軍關城門、上城牆，要打破城門才進得去。</summary>
    public bool Assault(Site s)
    {
        if (s.kind != SiteKind.Town || Mine(s)) return false; if (battle != null) { if (battle.live || battle.side >= 0) return false; FinishBattle(battle, -1); }
        var p = Player.I.transform.position - s.Pos; if (Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) < s.half + 2) return false;      // 人已經在城裡，來不及關門
        var d = new[] { Vector3.forward, Vector3.right, Vector3.left }.OrderByDescending(k => Vector3.Dot(k, p)).First();
        var g = new Battle { a = Fac.Player, b = s.owner, site = s, own = true, side = 0, asked = true, muster = 3, pos = s.Pos, dir = d, name = s.name + "攻城戰", ra = 0, rb = OwnGuard(s), gateHp = SiegeGate.Full * GateMul(s) }; s.pool = PoolOf(s); battle = g; Harden(g);
        int men = Heads + 1; HUD.Toast($"{s.name}關上城門！{GuessText(s, false)}，你們有 {men} 人" + (men < g.Nb ? "。最好多帶人，或先調集大軍（按 L）" : "")); Sfx.Play("gong", Player.I.transform.position, .7f); return true;
    }
    /// <summary>帶著部隊逼近敵城，守軍遠遠看到就會關門。</summary>
    void AssaultTick()
    {
        if (AutoTest.Running && !testAssault || battle != null && (battle.live || battle.side >= 0) || Player.I.dead || Player.I.boat) return; var p = Player.I.transform.position; int near = party.Count(n => n && !n.dead && Flat(n.transform.position, p) < 60); if (near < 5) return;
        foreach (var s in World.Sites) if (s.live && s.kind == SiteKind.Town && !Mine(s) && AtWar(Fac.Player, s.owner) && s.owner != Fac.Bandit) { float m = Mathf.Max(Mathf.Abs(p.x - s.c.x), Mathf.Abs(p.z - s.c.y)); if (m < s.half + 55 && m > s.half + 4) { if (AutoTest.Running && !testAsk) Assault(s); else if (HUD.Modal) return; else if (asked == s && Time.time < askTill) { if (m < s.half + 14) Assault(s); } else AskAssault(s); return; } }
    }
    public bool testAssault; public void JoinHeroTest(Hero h) => JoinHero(h);
}

/// <summary>地刺、守城地雷、自己埋的反坦克地雷。</summary>
public class Trap : MonoBehaviour
{
    public const int Stake = 0, Buried = 1, AntiTank = 2; public static readonly List<Trap> All = new List<Trap>(); public static int Blown;
    public Site site; public int kind; public Actor owner; Vector3 along; static float tick;
    public static Trap Lay(GameObject go, Site s, int kind, Vector3 along, Actor owner = null) { var t = go.AddComponent<Trap>(); t.site = s; t.kind = kind; t.along = along; t.owner = owner; All.Add(t); return t; }
    void OnDestroy() => All.Remove(this);

    public static void Tick()
    {
        if (All.Count == 0 || Time.time < tick) return; tick = Time.time + .12f;
        foreach (var t in All.ToArray())
        {
            if (!t) continue; var p = t.transform.position;
            if (t.kind != Stake) foreach (var v in Vehicle.All) if (v.tank && !v.wreck && Flat(v.transform.position - p) < 1.9f && (t.kind == AntiTank ? Game.TankFoe(t.owner) || !v.mine : Game.I.AtArms(t.site) && t.site.owner != Fac.Japan)) { t.Blow(); break; }
            if (t && t.kind == Stake) t.Gore();
            if (!t || t.kind == AntiTank || t.gone || !Game.I.AtArms(t.site)) continue;
            foreach (var a in Actor.All.ToArray())
            {
                var d = a.transform.position - p; if (d.sqrMagnitude > 9 || a is Npc n && (n.onWall || n.aboard) || a is Player pl && pl.car || !Game.I.Raider(a, t.site)) continue;
                if (t.kind == Buried) { if (Flat(d) < .95f) { t.Blow(); break; } continue; }
                if (Mathf.Abs(Vector3.Dot(d, t.along)) > 2.1f || Flat(d - t.along * Vector3.Dot(d, t.along)) > .8f) continue;
                a.snag = Time.time + .4f; if (a.velocity.sqrMagnitude > .3f) a.Damage(4, null, a.transform.position + Vector3.up * .3f, Vector3.up);      // 站著不動就不會再受傷
            }
        }
    }
    bool On(Vector3 q) { var d = q - transform.position; return Mathf.Abs(d.y) < 1.6f && Mathf.Abs(Vector3.Dot(d, along)) < 2.5f && Flat(d - along * Vector3.Dot(d, along)) < 1.5f; }
    /// <summary>馬衝上木刺：跑得越快扎得越深，馬會慢下來；全速撞上去還會把人摔下馬。跳過去就沒事。</summary>
    void Gore()
    {
        var pl = Player.I; var h = pl.horse; if (h && !h.dead && Mathf.Abs(h.speed) > 2.5f && h.Grounded && Time.time > h.goredAt && On(h.transform.position + h.transform.forward * .7f * Mathf.Sign(h.speed)))
        {
            h.goredAt = Time.time + .9f; float v = Mathf.Abs(h.speed); h.speed *= .3f; pl.Unsafe(); bool thrown = v > 11; h.Damage(v * 5.5f, null); if (thrown && !h.dead && pl.horse == h) { pl.Dismount(true); HUD.Toast("馬被木刺扎傷，把你甩了下來"); }
        }
        foreach (var a in Actor.All) if (a is Npc n && !n.dead && n.Mounted && n.velocity.sqrMagnitude > 4 && Time.time > n.goredAt && On(n.transform.position)) { n.goredAt = Time.time + .9f; n.snag = Time.time + 1.2f; gored.Add(n); }
        foreach (var n in gored) n.Damage(n.velocity.magnitude * 7, null, n.transform.position + Vector3.up * .8f, Vector3.up); gored.Clear();
    }
    static readonly System.Collections.Generic.List<Npc> gored = new System.Collections.Generic.List<Npc>();
    static float Flat(Vector3 d) { d.y = 0; return d.magnitude; }
    bool gone;
    void Blow() { if (gone) return; gone = true; Blown++; var s = site; Boom.Blast(transform.position + Vector3.up * .3f, 4.6f, 105, 480, null, a => s != null && !Game.I.Raider(a, s)); Destroy(gameObject); }
}