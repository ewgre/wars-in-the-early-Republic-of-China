using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

public partial class Npc { /// <summary>有名號的匪首是第幾個；一般人是 -1。</summary>
    public int outlaw = -1; }

/// <summary>豫西、魯南、關中的匪首，以及民國十二年的臨城劫車案（改編，人數與經過是遊戲虛構）。</summary>
public partial class Game
{
    class Outlaw { public string title, site; public int weapon, until = 9999; }
    static readonly Outlaw[] Chiefs =
    {
        new Outlaw { title = "匪首「老洋人」張慶", site = "魯山寨", weapon = 25 }, new Outlaw { title = "匪首孫美瑤", site = "抱犢崮", weapon = 21, until = Moon(12, 12) }, new Outlaw { title = "匪首「党拐子」党玉琨", site = "鳳翔寨", weapon = 25 }
    };
    int chiefsDown; public bool ChiefDown(int k) => (chiefsDown >> k & 1) == 1;

    void PlaceChief(Site s)
    {
        int k = Array.FindIndex(Chiefs, c => c.site == s.name); if (k < 0 || ChiefDown(k) || saga > 0 && Hist && day > Chiefs[k].until) return; var c0 = Chiefs[k];
        var n = Brigand(c0, Loc(s, 5, 7)); n.outlaw = k; n.site = s; n.wander = 8; s.garrison.Add(n); s.npcs.Add(n);
    }
    static Npc Brigand(Outlaw c, Vector3 p) { var n = Npc.Make("Bandit", Fac.Bandit, p, Weapon.All[c.weapon], false, null, true); n.title = c.title; n.maxHp = n.hp = 800; n.armor = .15f; n.dmgMul = 1.2f; return n; }

    /// <summary>打倒有名號的匪首：官府賞錢，附近的軍閥也領情。</summary>
    void ChiefFell(Npc n, Actor from)
    {
        chiefsDown |= 1 << n.outlaw; if (from == null || from.fac != Fac.Player) { HUD.News(n.title + "死了"); return; }
        var o = World.Sites.Where(s => s.Capturable && Factions.Military(s.owner)).OrderBy(s => Flat(s.Pos, n.transform.position)).First().owner; money += 500; AddRel(o, 10); HUD.Toast($"你除掉了{n.title}！{Factions.Name[(int)o]}送來賞金 500 大洋"); Sfx.Play("gong", Player.I.transform.position, .6f);
    }

    // ============================================================ 臨城劫車案
    public bool trainDone; int trainSide, trainStage; public TrainSet train; static readonly HashSet<string> TrainTowns = new HashSet<string> { "濟南", "徐州", "臨沂", "泰山" };
    bool TrainOffer(Site s) => !trainDone && quest == Quest.None && s != null && TrainTowns.Contains(s.name) && !(saga > 0 && Hist && day > Moon(12, 12)) && !Coop.Guest;
    void TrainOption(Npc n, List<(string, Action)> o) { if (TrainOffer(n.site)) o.Add(("任務：臨城劫車案", () => TrainMenu(n))); }
    void TrainMenu(Npc n) => HUD.Menu("臨城劫車案", "津浦鐵路上的「藍鋼皮」特快車要從臨城附近過，車上坐著不少洋人和有錢人。\n\n抱犢崮的孫美瑤缺糧缺餉，放話要劫這班車；官府急著找人保住旅客。你站哪一邊？",
        ("跟孫美瑤去劫車　450 大洋，官府會記恨", () => { trainSide = 0; Begin(Quest.Train, n); }), ("替官府救人質　380 大洋", () => { trainSide = 1; Begin(Quest.Train, n); }), ("先不管這事", null));

    void BeginTrain()
    {
        if (train != null) train.Clear(); train = null; trainStage = 0; var line = TrainSet.Line(); questPos = TrainSet.Beside(140, 15);
        if (trainSide == 0) { questFac = Fac.Bandit; questReward = 450; questText = "到臨城的鐵路旁和孫美瑤會合"; } else { questReward = 380; questText = "趕到臨城，藍鋼皮特快被劫了"; }
    }

    Fac Rails() { var o = SiteOf("濟南").owner; return Factions.Military(o) && o != Fac.Japan && o != allegiance ? o : allegiance == Fac.Zhi ? Fac.Feng : Fac.Zhi; }
    void TrainTick()
    {
        var at = Player.I.transform.position; float d = Flat(at, questPos); var stop = TrainSet.Beside(118, 7);
        if (trainStage == 0)
        {
            if (d > 230) return; trainStage = 1; train = new TrainSet(trainSide == 0 ? 50 : 150); var boss = Cast(Brigand(Chiefs[1], questPos), trainSide == 1); boss.wander = 3; boss.ally = trainSide == 0; int k = trainSide == 0 ? 7 : Web.Phone ? 7 : 10;
            for (int i = 0; i < k; i++) { World.OnNav(questPos + new Vector3(Random.Range(-9f, 9f), 0, Random.Range(-9f, 9f)), 8, out var q); var n = Cast(Soldier(Fac.Bandit, q, null), trainSide == 1); n.ally = trainSide == 0; }
            if (trainSide == 1) { Passengers(stop); questPos = stop; questText = "打退劫匪，救出車上的旅客"; HUD.Toast("藍鋼皮特快停在鐵軌上，匪徒正把旅客趕下車！"); } return;
        }
        var held = cast.Where(c => c && !c.dead && c.captive > 0).ToList(); int foes = cast.Count(c => c && !c.dead && c.questTarget);
        if (trainSide == 0) switch (trainStage)
            {
                case 1: if (d < 26) { trainStage = 2; train.Go(150); questText = "火車來了，等它停下"; HUD.Toast("孫美瑤：「鐵軌拆了一截，它跑不掉！」"); } break;
                case 2:
                    if (!train.Stopped) break; trainStage = 3; questPos = stop; var f = Rails(); for (int i = 0; i < (Web.Phone ? 7 : 10); i++) { World.OnNav(TrainSet.Beside(100 + i * 4.5f, i % 2 == 0 ? 6 : -6), 6, out var q); var n = Cast(Soldier(f, q, null), true); n.home = q; }
                    HUD.Toast("護路兵跳下車了，打退他們！"); break;
                case 3:
                    questText = $"打退護路兵：還剩 {foes} 人"; if (foes > 0) { Rush(true, stop); break; } trainStage = 4; Passengers(stop); questText = "走到旅客身邊，把人帶走"; break;
                case 4:
                    if (Flat(at, stop) > 14) break; trainDone = true; Kar(-12); AddRel(Rails(), -18); rel[(int)Fac.Bandit] = Mathf.Max(rel[(int)Fac.Bandit], -10); QuestDone();
                    HUD.Menu("劫車成了", "旅客被押上抱犢崮，報紙登了滿滿一版，洋人的公使天天上門抗議。\n\n孫美瑤分給你 450 大洋。從今以後，道上的弟兄見到你不再動手，官府卻記住了你的臉。", ("收下", null)); break;
            }
        else switch (trainStage)
            {
                case 1: if (held.Count == 0) { Fail("旅客都沒了"); break; } questText = foes > 0 ? $"打退劫匪：還剩 {foes} 人" : "走到旅客身邊，替他們鬆綁"; if (foes > 0 || Flat(at, held[0].transform.position) > 12) break; trainStage = 2; foreach (var c in held) c.captive = 2; questPos = questSite.Pos; questText = $"把 {held.Count} 名旅客帶回{questSite.name}"; HUD.Toast("旅客得救了，帶他們回去"); break;
                case 2:
                    if (held.Count == 0) { Fail("旅客都沒了"); break; } if (Flat(at, questSite.Pos) > Mathf.Max(20, questSite.r * .6f)) break; trainDone = true; questReward = questReward * held.Count / 6; int pay = questReward, k = held.Count; Kar(12); for (var g = Fac.Zhi; g <= Fac.Xin; g++) if (!defeated[(int)g]) AddRel(g, 3); QuestDone();
                    HUD.Menu("旅客平安", $"你帶回了 {k} 名旅客。洋人的報紙登了你的名字，各省督軍都發電報道賀。\n\n官府付你 {pay} 大洋。", ("告辭", null)); break;
            }
    }
    void Rush(bool allies, Vector3 to) { foreach (var c in cast) if (c && !c.dead && c.ally == allies && c.captive == 0 && !c.target) { c.squad = true; if (!c.march.HasValue) c.march = to + new Vector3(Random.Range(-10f, 10f), 0, Random.Range(-10f, 10f)); } }
    void Passengers(Vector3 at) { string[] m = { "CivGent", "CivWoman", "CivGent", "CivMan", "CivWoman", "CivGent" }; for (int i = 0; i < 6; i++) { World.OnNav(at + new Vector3(i % 3 * 1.7f - 1.7f, 0, i / 3 * 1.8f), 5, out var q); var c = Cast(Npc.Make(m[i], Fac.Civil, q, null), false); c.captive = 1; c.title = i % 2 == 0 ? "洋人旅客" : "旅客"; } }
    /// <summary>差事結束、人走遠了，才把火車收走。</summary>
    void TrainRoll(float dt) { if (train == null) return; train.Roll(dt); if (quest != Quest.Train && Flat(train.Mid, Player.I.transform.position) > 280) { train.Clear(); train = null; } }
}

/// <summary>一列火車和一段鐵軌。鐵軌鋪在津浦線附近最平的一塊地上，位置固定。</summary>
public class TrainSet
{
    public const float Len = 200, Step = 5; static readonly float[] Back = { 0, 15.6f, 27.9f, 40.2f }; static Vector3[] line; static Vector3 side;
    GameObject root; readonly List<Transform> cars = new List<Transform>(); float at, goal = -1, v, puff; public bool Stopped => goal < 0; public Vector3 Mid => At(at - 20);

    /// <summary>在徐州、濟南、臨沂之間找最平的一條直線：離路、河、據點都有距離，路上沒有東西擋著。</summary>
    public static Vector3[] Line()
    {
        if (line != null) return line; int n = (int)(Len / Step) + 1; var best = new List<(float s, Vector2 o, Vector2 d)>();
        for (float x = 830; x <= 1180; x += 14) for (float z = 330; z <= 620; z += 14) for (int k = 0; k < 8; k++)
                {
                    float g = k * Mathf.PI / 8; var d = new Vector2(Mathf.Cos(g), Mathf.Sin(g)); var o = new Vector2(x, z) - d * Len / 2; bool bad = false; float lo = 1e9f, hi = -1e9f, bend = 0, tilt = 0, h1 = 0, h2 = 0;
                    for (float s = 0; s <= Len && !bad; s += 20) { var q = o + d * s; bad = World.Shore(q.x, q.y) < 45 || World.RiverDist(q.x, q.y) < 22 || World.RoadDist(q.x, q.y) < 13; foreach (var t in World.Sites) if (Vector2.Distance(t.c, q) < t.r + 32) bad = true; if (bad) break; float h = World.H(q.x, q.y); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); if (s >= 40) bend = Mathf.Max(bend, Mathf.Abs(h - 2 * h1 + h2)); if (s >= 20) tilt = Mathf.Max(tilt, Mathf.Abs(h - h1)); h2 = h1; h1 = h; }
                    if (!bad) best.Add((hi - lo + bend * 4 + tilt * 6, o, d));
                }
        if (best.Count == 0) { var s = Game.SiteOf("徐州"); best.Add((0, s.c + new Vector2(s.r + 60, -Len / 2), Vector2.up)); }
        var pick = best.OrderBy(b => b.s).Take(30).OrderBy(b => b.s + Clutter(b.o, b.d) * 1.5f).First(); line = new Vector3[n]; for (int i = 0; i < n; i++) { float h = 0; for (int j = -3; j <= 3; j++) { var q = pick.o + pick.d * Step * (i + j); h += World.H(q.x, q.y) / 7; } var p = pick.o + pick.d * Step * i; line[i] = new Vector3(p.x, Mathf.Max(h, World.H(p.x, p.y) - .05f) + .10f, p.y); }
        for (int i = 1; i < n; i++) line[i].y = Mathf.Max(line[i].y, line[i - 1].y - .5f); for (int i = n - 2; i >= 0; i--) line[i].y = Mathf.Max(line[i].y, line[i + 1].y - .5f);      // 坡度有上限：陡的地方墊高
        side = new Vector3(pick.d.y, 0, -pick.d.x); return line;
    }
    static int Clutter(Vector2 o, Vector2 d) { int c = 0; for (float s = 5; s < Len; s += 10) { var q = o + d * s; foreach (var h in Physics.OverlapSphere(World.At(q.x, q.y) + Vector3.up * 2.2f, 3.2f)) if (h.name != "Ground") c++; } return c; }
    public static Vector3 At(float s) { var l = Line(); float k = Mathf.Clamp(s / Step, 0, l.Length - 1.001f); int i = (int)k; return Vector3.Lerp(l[i], l[i + 1], k - i); }
    /// <summary>鐵軌第 s 公尺旁邊 off 公尺的地面。</summary>
    public static Vector3 Beside(float s, float off) { var p = At(s) + side * off; return World.At(p.x, p.z); }

    public TrainSet(float s0)
    {
        Kit.Share("Train", "Loco", "Coach", "Track"); root = new GameObject("Lincheng"); var l = Line();
        for (int i = 0; i + 1 < l.Length; i++) { if (i == 33) continue; var g = Kit.Spawn("Track", root.transform); g.transform.SetPositionAndRotation((l[i] + l[i + 1]) / 2, Quaternion.LookRotation(l[i + 1] - l[i]) * Tip("Track")); }      // 少掉的那一截是被土匪拆掉的
        for (int i = 0; i < Back.Length; i++) { var c = new GameObject(i == 0 ? "Loco" : "Coach").transform; c.SetParent(root.transform, false); var m = Kit.Spawn(c.name, c); m.transform.localRotation = Tip(c.name); cars.Add(c); }
        Art.SetLayer(root, Art.StaticLayer); at = s0; Place(); if (s0 > 100) Solid();
    }
    static Quaternion Tip(string n) => Resources.Load<GameObject>("HD/Kit/" + n).transform.localRotation;
    void Place() { for (int i = 0; i < cars.Count; i++) { var a = At(at - Back[i] + 4); var b = At(at - Back[i] - 4); cars[i].SetPositionAndRotation((a + b) / 2, Quaternion.LookRotation(a - b)); } }
    public void Go(float to) { goal = to; }
    public void Roll(float dt)
    {
        if (goal < 0) return; float left = goal - at; v = Mathf.Min(10, Mathf.Sqrt(Mathf.Max(0, 2 * 1.6f * left)) + .15f); at = Mathf.Min(goal, at + v * dt); Place(); puff -= dt;
        if (puff <= 0) { puff = .22f; var top = cars[0].TransformPoint(0, 4.2f, 4.1f); Art.Puff(top, new Color(.25f, .24f, .23f, .75f), 5, 1.5f, 2.4f, 2.2f); if (v < 5) Art.Puff(cars[0].TransformPoint(1.5f, .9f, 3), new Color(.9f, .9f, .9f, .6f), 4, .8f, 2, 1); Sfx.Play("engine", cars[0].position, .5f); }
        if (at >= goal) { goal = -1; Solid(); }
    }
    /// <summary>停下來以後才會擋人；站在軌道上的人往旁邊讓開。</summary>
    void Solid()
    {
        for (int i = 0; i < cars.Count; i++)
        {
            var b = cars[i].gameObject.AddComponent<BoxCollider>(); b.center = i == 0 ? new Vector3(0, 1.95f, -1.7f) : new Vector3(0, 2.1f, 0); b.size = i == 0 ? new Vector3(2.5f, 3.5f, 14.8f) : new Vector3(2.75f, 3.7f, 11.2f);
            var o = cars[i].gameObject.AddComponent<NavMeshObstacle>(); o.shape = NavMeshObstacleShape.Box; o.center = b.center; o.size = b.size; o.carving = true; var p = Player.I; var q = cars[i].InverseTransformPoint(p.transform.position) - b.center; if (Mathf.Abs(q.x) < 1.8f && Mathf.Abs(q.z) < b.size.z / 2 + .5f) p.Teleport(Beside(at - Back[i], 5));
        }
    }
    public void Clear() { if (root) UnityEngine.Object.Destroy(root); root = null; cars.Clear(); goal = -1; }
}
