using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class AutoTest
{
    /// <summary>兵種固定武器、守軍精練、領地警報、不在場時守不守得住。</summary>
    IEnumerator PartAlarm()
    {
        yield return W(.5f); HUD.Close(); World.Hour = 11; P.maxHp = P.hp = 1e6f; WipeAll(); G.skill[2] = 10; G.money = 999999; P.Teleport(Wild()); yield return null; string Nm(int id) => Weapon.All[id].name;
        // 固定武器
        for (int i = 0; i < 8; i++) G.Recruit(Fac.Jin); var men = G.party.Where(n => n.unit != null).ToList(); int k0 = Game.KeyOf(men[0].unit); Check("同一兵種拿一樣的槍", men.Select(n => n.w).Distinct().Count() == 1 && !men[0].w.auto, men[0].w.name);
        var seen = new List<string> { men[0].w.name }; for (int r = 0; r < 3; r++) { foreach (var n in men) n.unit[3] = 999; G.Upgrade(k0 + r, 99); seen.Add(men[0].w.name); Check($"升到{Game.RankOf(r + 1)}全部換槍", men.All(n => n.unit[2] == r + 1 && n.w.Id == Trait.ArmOf(6, 0, r + 1, n.Mounted) && n.w.Id == n.unit[4]), men[0].w.name); }
        Check("精銳拿湯姆生、王牌拿機槍", seen[2] == Nm(35) && seen[3] == Nm(Weapon.Mg) || men[0].Mounted, string.Join(" → ", seen)); for (int f = 0; f < 19; f++) for (int k = 0; k < 4; k++) for (int r = 0; r < 4; r++) if (Weapon.All[Trait.ArmOf(f, k, r, true)].Heavy) Check("騎馬的不拿機槍", false, $"{f} {k} {r}");
        var table = Enumerable.Range(0, 19).Select(f => Factions.Name[f] + "　" + string.Join("／", Enumerable.Range(0, 4).Select(k => string.Join("→", Enumerable.Range(0, Trait.TopRank(f) + 1).Select(r => Nm(Trait.ArmOf(f, k, r, k == 1 || k == 2))))))).ToList(); foreach (var t in table) log.Add("INFO " + t); Check("隊長一定有連發槍", Enumerable.Range(0, 19).All(f => Enumerable.Range(0, 4).All(k => Weapon.All[Trait.ArmOf(f, k, 0, k == 1, true)].auto)));
        var cap = G.Recruit(Fac.Zhi, 3); var was = cap.w; Check("提拔隊長就換連發槍", G.Promote(cap) && cap.w.auto && cap.unit[4] == cap.w.Id, $"{was.name} → {cap.w.name}"); HUD.OpenParty(); yield return W(.2f); yield return Shot("alarm_party"); HUD.Close(); G.OpenFaction(Fac.Jin); HUD.OpenLore(3); yield return W(.2f); yield return Shot("alarm_lore"); HUD.Close();
        men[0].unit[2] = 0; men[0].unit[4] = 35; G.Save(); G.Load(); yield return W(.3f); HUD.Close(); Check("舊存檔拿到的好槍不收回", G.party.Any(n => n.unit != null && n.unit[2] == 0 && n.w.Id == 35)); Check("隊長讀檔後還是連發槍", G.party.Any(n => Game.IsCaptain(n) && n.w.auto)); foreach (var n in G.party.Where(n => n.unit != null).ToList()) G.Dismiss(Game.KeyOf(n.unit));
        // 精練守軍
        var s = G_Site("居庸關"); G.Capture(s, Fac.Player); HUD.Close(); P.Teleport(s.Pos + new Vector3(0, 0, 8)); G.Load(s, true); while (s.filling) yield return null; var g0 = G.Soldier(s.owner, s.Pos, s); float hp0 = g0.maxHp; int m0 = G.money; Check("精練守軍要花很多錢", G.Construct(s, Game.Drill) && m0 - G.money >= 5000 && Game.CostOf(Game.Drill, 2) >= 20000, $"{Game.CostOf(Game.Drill, 0)}、{Game.CostOf(Game.Drill, 1)}、{Game.CostOf(Game.Drill, 2)}");
        s.def[Game.Drill] = 2; var g2 = G.Soldier(s.owner, s.Pos, s); Check("練過的守軍更強、換連發槍", g2.maxHp > hp0 * 1.15f && g2.w.auto, $"體力 {hp0:0} → {g2.maxHp:0}　{g0.w.name} → {g2.w.name}"); s.building = -1; int c0 = Game.Guards(s); m0 = G.money; Check("馬上增派守軍", Game.Guards(s) >= Game.TroopCap(s) || G.AddGuards(s) && Game.Guards(s) > c0 && G.money == m0 - (Game.Guards(s) - c0) * Game.GuardCost, $"{c0} → {Game.Guards(s)}"); G.WorksAt(s); yield return W(.2f); yield return Shot("alarm_works"); HUD.Close();
        s.def[Game.Wall] = 2; s.building = Game.Drill; s.buildLeft = 3; s.calm = 77; G.Save(); s.def[Game.Drill] = 0; s.building = -1; s.calm = 0; G.Load(); yield return W(.3f); HUD.Close(); Check("精練與喘息時間會存檔", s.def[Game.Drill] == 2 && s.def[Game.Wall] == 2 && s.building == Game.Drill && s.buildLeft == 3 && s.calm > 60, $"{s.calm:0}"); var old = Game.OldWorks(); Game.ReadWorks(old, World.Sites.Count); Check("舊存檔的工事讀得進來", s.def[Game.Wall] == 2 && s.def[Game.Drill] == 0 && s.building == -1); s.def[Game.Wall] = 0;
        // 警報
        P.Teleport(Wild()); yield return W(1.5f); HUD.Quiet(); s.calm = 0; foreach (var x in G.armies) { x.n = 0; x.wait = 1e9f; } var a = G.armies.First(x => x.fac == Fac.Zhi); if (!Game.AtWar(Fac.Player, Fac.Zhi)) G.DeclareWar(Fac.Zhi); HUD.Close(); HUD.Quiet(); G.Unload(s); s.troops = 9; int al = HUD.Alarmed; a.n = 12; a.pos = s.Pos + Vector3.right * 400; a.target = s; G.AlarmTick(); Check("敵軍出發就跳警報", HUD.Alarmed == al + 1 && HUD.AlarmOn && G.Threatened(s) && !G.threats[0].here, HUD.AlarmText + $"　{(G.threats.Count > 0 ? G.threats[0].eta : -1)} 秒"); G.AlarmTick(); Check("同一支不重複吵", HUD.Alarmed == al + 1); yield return W(.6f); yield return Shot("alarm_banner");
        G.GoAlarm(); Check("按鍵標出位置", G.waypoint.HasValue && Flat(G.waypoint.Value, s.Pos) < 5); a.pos = s.Pos + Vector3.right * 10; G.AlarmTick(); Check("開始圍攻再跳一次", HUD.Alarmed == al + 2 && G.threats[0].here, HUD.AlarmText); HUD.OpenMap(6); yield return W(.2f); yield return Shot("alarm_map"); HUD.Close(); G.Capture(s, Fac.Zhi); Check("失守會明講", HUD.AlarmText.Contains("失守"), HUD.AlarmText); yield return W(.5f); yield return Shot("alarm_lost"); G.Capture(s, Fac.Player); HUD.Close(); Check("剛打下有一段喘息", s.calm > 200); G.SetWaypoint(null);
        // 不回防的勝率
        var rate = new List<float>(); foreach (var (nm, tr, wall, bar, drill) in new[] { ("剛打下、沒有工事", 8, 0, 0, 0), ("守軍補滿、沒有工事", 12, 0, 0, 0), ("兵營二城牆二、剛打下", 8, 2, 2, 0), ("兵營二城牆二、守軍 20", 20, 2, 2, 0), ("精練二、守軍 8", 8, 0, 0, 2) }) { float r = G.SimHold(s, a, tr, wall, bar, drill, 300); rate.Add(r); log.Add($"INFO 守住機率　{nm} {r * 100:0}%"); yield return null; }
        Check("沒工事也有機會、有工事大多守得住", rate[0] > .15f && rate[0] < .6f && rate[2] > .6f && rate[3] > .9f && rate[4] > rate[0] + .2f, string.Join("、", rate.Select(r => $"{r * 100:0}%")));
    }

    /// <summary>連線一起打會戰，房主這邊：和 warguest 同時跑。房主幫直系打皖系。</summary>
    IEnumerator PartWarHost()
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; HUD.Close(); WipeAll(); G.party.Clear(); for (int i = 1; i < (int)Fac.Bandit; i++) G.rel[i] = 0; Game.SetWarPublic(Fac.Zhi, Fac.Wan); Check("開得了房間", Coop.Open());
        G.battle = null; G.StartBattle(Fac.Zhi, Fac.Wan, null, 1); var g = G.battle; g.asked = true; P.Teleport(g.pos + Vector3.Cross(g.dir, Vector3.up) * 40); HUD.Close(); float t0 = Time.realtimeSinceStartup; while (!g.live && Time.realtimeSinceStartup - t0 < 15) yield return null; yield return W(1); foreach (var n in g.ua.Concat(g.ub)) if (n) n.enabled = false; G.TakeSide(0); g.muster = 9999;
        while (!Coop.AnyFriend && Time.realtimeSinceStartup - t0 < 100) yield return null; Check("朋友加入了", Coop.AnyFriend); if (!Coop.AnyFriend) yield break; int A() => g.ua.Count(n => n && !n.dead); int B() => g.ub.Count(n => n && !n.dead); float Hp(System.Collections.Generic.List<Npc> l) => l.Where(n => n).Sum(n => Mathf.Max(0, n.hp)); float a0 = Hp(g.ua), b0 = Hp(g.ub); log.Add($"INFO 友軍 {A()} 敵軍 {B()}"); foreach (var o in Actor.All.OfType<Npc>().Where(n => n.fac == Fac.Zhi && !n.ally).GroupBy(n => (n.site != null ? n.site.name : "無據點") + (n.army != null ? "行軍" : "") + n.title)) log.Add($"INFO 房主這邊沒參戰的直系 {o.Key} {o.Count()} 人 離戰場 {o.Min(n => Flat(n.transform.position, g.pos)):0}");
        t0 = Time.realtimeSinceStartup; while (Hp(g.ub) >= b0 && Time.realtimeSinceStartup - t0 < 25) yield return null; Check("朋友打得傷敵人", Hp(g.ub) < b0, $"{b0:0} → {Hp(g.ub):0}"); yield return W(2.5f); Check("朋友打不傷友軍", Hp(g.ua) >= a0 - .1f, $"{a0:0} → {Hp(g.ua):0}");
        var f = Coop.AnyFriend; if (f) { for (int i = 0; i < 150; i++) { var n = G.Soldier(Fac.Zhi, f.transform.position + Quaternion.Euler(0, i * 24, 0) * Vector3.forward * (4 + i / 15), null); n.enabled = false; n.ally = true; } } yield return Shot("war_host"); t0 = Time.realtimeSinceStartup; while (Coop.AnyFriend && Time.realtimeSinceStartup - t0 < 40) yield return null; Check("朋友離開後收乾淨", !Coop.AnyFriend); Coop.Stop();
    }
    IEnumerator PartWarGuest()
    {
        yield return W(1); P.maxHp = P.hp = 1e5f; for (int i = 1; i < (int)Fac.Bandit; i++) G.rel[i] = i == (int)Fac.Zhi ? -80 : 60; G.declared[(int)Fac.Zhi] = true; float t0 = Time.realtimeSinceStartup; while (!Coop.Guest && Time.realtimeSinceStartup - t0 < 90) { if (Web.On) Coop.JoinRoom(Room.Invite); else Coop.Join("127.0.0.1"); yield return W(1); } Check("連得上房主", Coop.Guest); if (!Coop.Guest) yield break; yield return W(3); HUD.Close();
        Npc[] Of(Fac f) => Coop.Puppets.Where(n => n.fac == f && !n.dead).ToArray(); var foe = Of(Fac.Wan); var pal = Of(Fac.Zhi); int min = Web.On ? 9 : 20; Check("看得到敵軍", foe.Length >= min, $"{foe.Length} 人"); Check("看得到友軍", pal.Length >= min, $"{pal.Length} 人"); Check("敵人算敵人，不看自己存檔的外交", foe.Length > 0 && foe.All(n => Game.Hostile(n, P))); Check("友軍算自己人", pal.Count(n => n.ally) >= min && pal.All(n => !Game.Hostile(n, P)), $"參戰 {pal.Count(n => n.ally)}"); foreach (var o in pal.Where(n => !n.ally).GroupBy(n => n.netSide + (n.site != null ? n.site.name : "無據點") + n.title)) log.Add($"INFO 沒參戰的直系 {o.Key} {o.Count()} 人 離戰場 {o.Min(n => Flat(n.transform.position, foe[0].transform.position)):0}"); if (foe.Length == 0 || pal.Length == 0) yield break;
        var e = foe.OrderBy(n => Flat(n.transform.position, P.transform.position)).First(); P.Teleport(e.transform.position + new Vector3(0, 0, -9)); yield return W(.6f); P.TestLook(Quaternion.LookRotation(e.transform.position - P.transform.position).eulerAngles.y, 8); yield return W(.4f); yield return Shot("war_guest"); var q = pal.First(n => n.ally); q.Damage(60, P, q.Chest, Vector3.forward); yield return W(.5f); e.Damage(60, P, e.Chest, Vector3.forward); yield return W(5);
        int near = Coop.Puppets.Count(n => n.ally), far = Of(Fac.Wan).Length; Check("身邊擠滿友軍，還是看得到敵人", near >= 50 && far >= min, $"友軍 {near} 敵軍 {far}"); Check("小地圖分得出敵我", Coop.Puppets.Any(n => n.netSide == 1) && Coop.Puppets.Any(n => n.netSide == 2)); Coop.Leave("離開"); yield return W(.5f); Check("離開後外交照自己的", G.rel[(int)Fac.Zhi] == -80, $"{G.rel[(int)Fac.Zhi]}");
    }

    /// <summary>手機：點小地圖打開大地圖；滑動、點旁邊、選單開著時都不會。</summary>
    IEnumerator PartMini()
    {
        yield return W(1); HUD.Close(); World.Hour = 11; P.maxHp = P.hp = 1e6f; P.Teleport(Wild()); yield return W(1); bool Map() => HUD.MapOpen; IEnumerator Touch(Vector2 a, Vector2 b, float s) { Pad.FakeTouch = a; yield return null; yield return null; Pad.FakeTouch = b; float t = Time.unscaledTime; while (Time.unscaledTime - t < s) yield return null; yield return null; Pad.FakeTouch = null; yield return null; yield return null; yield return null; }
        yield return Shot("mini_off"); var mid = new Vector2(97, 164); float y0 = P.CamYaw; yield return Touch(mid, mid + new Vector2(60, 0), .1f); Check("從小地圖上滑動只轉視角", !Map() && Mathf.Abs(Mathf.DeltaAngle(y0, P.CamYaw)) > 1, $"{Mathf.DeltaAngle(y0, P.CamYaw):0}"); yield return Touch(mid, mid, .8f); Check("按太久不算點一下", !Map()); yield return Touch(new Vector2(260, 164), new Vector2(260, 164), .05f); Check("點小地圖外面不會開", !Map());
        yield return Touch(mid, mid, .05f); Check("點一下小地圖就放大", Map()); yield return W(.3f); yield return Shot("mini_on"); yield return Touch(mid, mid, .05f); Check("大地圖開著時點同一個地方不會關掉", Map()); HUD.Close(); yield return null; yield return null; yield return Touch(new Vector2(60, 232), new Vector2(60, 232), .05f); Check("小地圖最下面也點得到", Map()); HUD.Close(); G.SetWaypoint(null); yield return null; yield return null;
        var h = Pad.I.TestHome; Pad.FakeTouch = h; yield return null; yield return null; Pad.FakeTouch = h + new Vector2(50, 0); yield return null; yield return null; Check("移動鍵照常能用", Input.Move.x > .5f, $"{Input.Move}"); Pad.FakeTouch = null; yield return null; yield return null;
    }

    /// <summary>連線的對話和馬，房主這邊：和 coguest 同時跑。</summary>
    IEnumerator PartCoHost()
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; HUD.Close(); WipeAll(); P.Teleport(Wild()); yield return null; G.party.Clear(); G.skill[2] = 10; G.money = 1000; Check("開得了房間", Coop.Open()); var s = G_Site("保定"); var o = P.transform.position;
        Npc Man(string model, Fac f, Role r, string t, Vector3 d) { var n = Npc.Make(model, f, o + d, null); n.role = r; n.title = t; n.site = s; n.enabled = false; return n; }
        Man("Farmer", Fac.Civil, Role.Elder, "測試村長", new Vector3(-6, 0, 6)).site = World.Sites.First(x => x.kind == SiteKind.Village && x.recruits > 0 && x.owner != Fac.Japan); Man("CivGent", Fac.Civil, Role.Merchant, "測試商人", new Vector3(6, 0, 6)); Man("CivGent", Fac.Civil, Role.Stable, "測試馬販", new Vector3(12, 0, 0)); G.rel[(int)Fac.Zhi] = 30; Man(Factions.Model[(int)Fac.Zhi], Fac.Zhi, Role.Officer, "測試軍官", new Vector3(-12, 0, 0)); Horse.Make(o + new Vector3(0, 0, -9), 30, true); var free = Horse.Make(o + new Vector3(8, 0, -9), 60, false);
        float t0 = Time.realtimeSinceStartup; if (Web.On) while (!Room.State.StartsWith("open:") && Time.realtimeSinceStartup - t0 < 30) yield return null; while (!Coop.AnyFriend && Time.realtimeSinceStartup - t0 < 100) yield return null; Check("朋友加入了", Coop.AnyFriend); if (!Coop.AnyFriend) yield break;
        G.PauseMenu(); string mine = HUD.LastTitle; int men = G.party.Count; bool rode = false, kept = true, back = false, shot = false; t0 = Time.realtimeSinceStartup;
        while (Coop.AnyFriend && Time.realtimeSinceStartup - t0 < 70) { var f = Coop.AnyFriend; kept &= HUD.LastTitle == mine; if (f.Mounted) { rode = true; if (!shot) { shot = true; HUD.Close(); mine = null; P.TestLook(Quaternion.LookRotation(f.transform.position - P.transform.position).eulerAngles.y, 8); yield return W(.4f); yield return Shot("co_host"); } } else if (rode && Horse.All.Any(h => h && h.friend)) back = true; yield return null; }
        Check("朋友招的人進了房主的隊伍", G.party.Count == men + 1, $"{men} → {G.party.Count}"); Check("花的是房主的錢", G.money < 1000 && G.money > 900, $"{G.money}"); Check("房主自己的畫面不受影響", kept); Check("看得到朋友騎馬", rode); Check("騎走的馬不會多一匹", !free); Check("朋友下馬後馬留在原地", back); Check("朋友離開後收乾淨", !Coop.AnyFriend && !Horse.All.Any(h => h && h.friend), $"朋友 {(bool)Coop.AnyFriend} 馬 {Horse.All.Count(h => h && h.friend)}"); Coop.Stop();
    }
    IEnumerator PartCoGuest()
    {
        yield return W(1); P.maxHp = P.hp = 150; float t0 = Time.realtimeSinceStartup; while (!Coop.Guest && Time.realtimeSinceStartup - t0 < 90) { if (Web.On) Coop.JoinRoom(Room.Invite); else Coop.Join("127.0.0.1"); yield return W(1); } Check("連得上房主", Coop.Guest); if (!Coop.Guest) yield break; yield return W(2.5f); HUD.Close(); G.money = 500; Coop.Cash = 0;
        Npc Who(string t) => Coop.Puppets.FirstOrDefault(n => n.title == t); IEnumerator Until(System.Func<bool> f, float s) { float a = Time.realtimeSinceStartup; while (!f() && Time.realtimeSinceStartup - a < s) yield return null; }
        IEnumerator Go(string t) { HUD.Close(); var n = Who(t); if (!n) yield break; P.Teleport(n.transform.position + new Vector3(1.4f, 0, 0)); yield return W(1); if (P.prompt != null && P.prompt.Contains(t)) P.TestUse(); yield return Until(() => HUD.LastTitle != null, 4); }
        Check("看得到村長、商人、馬販、軍官", Who("測試村長") && Who("測試商人") && Who("測試馬販") && Who("測試軍官")); Check("看得到沒人騎的馬", Coop.Herd.Length == 2, $"{Coop.Herd.Length} 匹"); { var h0 = Coop.Herd.FirstOrDefault(); if (h0) { P.TestLook(Quaternion.LookRotation(h0.transform.position - P.transform.position).eulerAngles.y, 8); yield return W(.3f); yield return Shot("co_herd"); } }
        yield return Go("測試村長"); Check("能和村長交談", HUD.LastTitle == "測試村長" && HUD.Find("招募鄉勇") >= 0, HUD.LastTitle); yield return Shot("co_talk"); Check("領地和倉庫的事不能代談", HUD.Find("留下或領回守軍") < 0 && HUD.Find("物品庫") < 0); if (HUD.Find("招募鄉勇") >= 0) { Pick("招募鄉勇"); yield return Until(() => HUD.LastTitle != null, 4); Check("選了會回到對話", HUD.LastTitle == "測試村長"); Pick("更多差事"); yield return Until(() => HUD.LastTitle != null, 4); Check("下一層選單也看得到", HUD.LastTitle != null && HUD.LastTitle.Contains("今天的差事"), HUD.LastTitle); } HUD.Close();
        yield return Go("測試軍官"); Check("能和軍官交談，但不能代替房主投靠", HUD.LastTitle == "測試軍官" && HUD.Find("投靠") < 0 && HUD.Find("入伍") < 0, HUD.LastTitle); yield return Go("測試馬販"); Check("能和馬販交談", HUD.LastTitle == "測試馬販");
        yield return Go("測試商人"); Check("能和商人交談", HUD.LastTitle == "測試商人"); if (HUD.LastTitle == "測試商人") { Pick("買賣"); yield return W(.4f); Check("打得開買賣", HUD.BagOpen && G.stock.Count > 5 && !G.stock.Any(k => Item.IsWare(k.item))); yield return Shot("co_shop"); int i = G.stock.FindIndex(k => k.price <= 200), it = G.stock[i].item, price = G.stock[i].price; G.TakeWare(i); G.extra[2] = 1; Check("用自己的錢成交", G.Settle() && G.money == 500 - price - 18 && Coop.Gained.Contains(it), $"{G.money}"); int m = G.money = 300, med = P.meds; G.Bring(); Check("買賣的錢和補給會帶回自己的世界", G.money == m - price - 18 && P.meds == med + 1, $"{m} → {G.money}"); } HUD.Close();
        var owned = Coop.Herd.FirstOrDefault(h => !h.free); if (owned) { P.Teleport(owned.transform.position + owned.transform.right * 1.3f); yield return W(.6f); Check("房主的馬騎不走", P.prompt == "這是房主的馬", P.prompt); }
        var free = Coop.Herd.FirstOrDefault(h => h.free); if (free) { int coat = free.coat; P.Teleport(free.transform.position + free.transform.right * 1.3f); yield return W(.8f); Check("靠近馬有提示", P.prompt == "[F] 上馬", P.prompt); P.TestUse(); yield return Until(() => P.horse, 4); Check("騎得上馬、毛色一樣", P.horse && P.horse.coat == coat); var a = P.transform.position; P.testRide = true; yield return W(2.5f); P.testRide = false; yield return Shot("co_ride"); Check("騎著能跑", Flat(a, P.transform.position) > 8, $"{Flat(a, P.transform.position):0} 公尺"); yield return W(1.5f); if (P.horse) P.Dismount(false); yield return W(1); Check("下馬後馬還在旁邊", !P.horse && Coop.Herd.Any(h => h.free && Flat(h.transform.position, P.transform.position) < 8), $"{Coop.Herd.Length} 匹"); }
        P.Teleport(P.transform.position + new Vector3(30, 0, 0)); yield return W(1); Coop.AskHorse(0); yield return W(1.5f); Check("吹哨子馬會過來", Coop.Herd.Any(h => h.free && Flat(h.transform.position, P.transform.position) < 8)); Coop.Leave("離開"); yield return W(.5f); Check("離開後替身的馬清掉", Coop.Herd.Length == 0 && !Horse.All.Any(h => h && h.net));
    }

    /// <summary>撫卹：部隊畫面直接點、每月自動發、不再每個月跳通知；船開到海圖盡頭會說明，也掉得了頭。</summary>
    IEnumerator PartEdge()
    {
        yield return W(.5f); HUD.Close(); World.Hour = 10; P.maxHp = P.hp = 1e6f; WipeAll(); P.Teleport(Wild()); yield return null; G.money = 9000; G.fallen.Clear(); G.autoPension = false;
        for (int i = 0; i < 8; i++) G.Recruit(Fac.Zhi, 0); yield return null; void Die(int n) { for (int i = 0; i < n; i++) G.fallen.Add(new[] { i, i, 0, 0, G.party.Count > 0 ? Game.KeyOf(G.party[0].unit) : 0, 0, G.day - 3, 0 }); }
        int Nags() => HUD.Log.Count(x => x.Contains("還沒撫卹")); IEnumerator Month() { int d = G.day; World.Hour = 23.99f; float t = Time.time; while (G.day == d && Time.time - t < 20) yield return null; yield return null; HUD.Close(); }
        Die(6); int n0 = Nags(); yield return Month(); Check("拖欠會提醒一次，並說去哪裡發", Nags() == n0 + 1 && HUD.Log.Last(x => x.Contains("還沒撫卹")).Contains("打開部隊")); yield return Month(); yield return Month(); Check("接下來兩個月不再重複提醒", Nags() == n0 + 1, $"{Nags() - n0} 次");
        HUD.OpenParty(); yield return W(.3f); yield return Shot("edge_party"); HUD.Close(); G.Memorial(); yield return W(.2f); yield return Shot("edge_memorial"); int bad = G.Spirit; Pick("全部撫卹"); Check("一次全部發完，軍心回升", G.Unpaid == 0 && G.Spirit > bad, $"{bad} → {G.Spirit}");
        Pick("每月自動撫卹"); Check("打開自動撫卹", G.autoPension); HUD.Close(); G.Save(); G.autoPension = false; G.Load(); yield return W(.5f); HUD.Close(); Check("自動撫卹會存檔", G.autoPension); Die(4); int m = G.money; yield return Month(); Check("每月自動發掉", G.Unpaid == 0, $"大洋 {m} → {G.money}");
        G.money = 0; Die(3); yield return Month(); Check("沒錢時不會欠債", G.Unpaid > 0 && G.money >= 0, $"沒發 {G.Unpaid} 大洋 {G.money}"); G.money = 9000;
        var o = World.Sites.First(s => s.name == "安平漁村"); var e = o.PierAt(38); P.Teleport(new Vector3(e.x, World.PierY, e.y)); G.BoatTick(); yield return W(.5f);
        var sea = Boat.Make(new Vector2(1800, 60 - World.HalfZ), 180, null); yield return null; G.Board(sea); sea.auto = true; int k0 = HUD.Log.Count(x => x.Contains("外洋")); float t0 = Time.time; while (Time.time - t0 < 14) { sea.Steer(1, 0, true); yield return null; }
        float z = sea.transform.position.z; Check("台灣南邊開得到海圖盡頭", z < 20 - World.HalfZ && z > -World.HalfZ, $"{z:0}"); Check("到盡頭會說明原因", HUD.Log.Count(x => x.Contains("外洋")) == k0 + 1); yield return Shot("edge_sea");
        t0 = Time.time; while (Time.time - t0 < 30 && sea.transform.position.z < 60 - World.HalfZ) { float f = Vector3.Dot(sea.transform.forward, Vector3.forward); sea.Steer(f > .3f ? 1 : -.4f, f > .9f ? 0 : f > .3f ? 1 : -1, false); yield return null; } Check("掉得了頭、開得回來", sea.transform.position.z >= 60 - World.HalfZ, $"{sea.transform.position.z:0}");
    }

    /// <summary>自己騎兵的馬死了，3～5 分鐘後再騎上馬；敵人在身邊就先等；別家的騎兵不會。</summary>
    IEnumerator PartRemount()
    {
        yield return W(.5f); HUD.Close(); World.Hour = 11; P.maxHp = P.hp = 1e6f; WipeAll(); G.skill[2] = 10; P.Teleport(Wild()); yield return null; for (int i = 0; i < 4; i++) G.Recruit(Fac.Zhi, 1); G.Recruit(Fac.Zhi, 0); yield return W(1); var cav = G.party.Where(n => n.unit != null && n.unit[1] == 1).ToList(); var foot = G.party.First(n => n.unit != null && n.unit[1] == 0); Check("騎兵一開始有馬", cav.Count == 4 && cav.All(n => n.Mounted));
        var coat = cav.Select(n => n.Coat).ToList(); var arm = cav.Select(n => n.w).ToList(); bool walker = foot.Mounted; float h0 = cav[0].hp; foreach (var n in cav) n.Damage(500, null, n.transform.position + Vector3.up * .5f, Vector3.forward); yield return W(.3f);
        Check("馬死了人還在、改成走路", cav.All(n => n && !n.dead && !n.Mounted), $"體力 {h0:0} → {cav[0].hp:0}"); Check("等 3～5 分鐘", cav.All(n => n.RideAt - Time.time > 178 && n.RideAt - Time.time < 300), string.Join("、", cav.Select(n => $"{n.RideAt - Time.time:0}"))); yield return W(3); Check("時間沒到不會有馬", cav.All(n => !n.Mounted)); yield return Shot("remount_off");
        var foe = G.Soldier(Fac.Japan, P.transform.position + new Vector3(0, 0, 60), null, true); foe.enabled = false; bool rode = foe.Mounted; foe.Damage(500, null, foe.transform.position + Vector3.up * .5f, Vector3.forward); Check("敵人的馬死了就沒了", rode && !foe.Mounted && foe.RideAt == 0); Destroy(foe.gameObject);
        var near = G.Soldier(Fac.Japan, cav[3].transform.position + new Vector3(3, 0, 0), null); near.enabled = false; near.maxHp = near.hp = 1e6f; foreach (var n in cav) { n.target = near; n.RideAt = Time.time; } yield return W(1); Check("敵人在身邊先不上馬", cav.All(n => !n.Mounted && n.RideAt > 0)); Destroy(near.gameObject); yield return W(4);
        Check("馬回到原來的人身上", cav.All(n => n && n.Mounted && n.RideAt == 0)); Check("毛色和武器不變", cav.Select(n => n.Coat).SequenceEqual(coat) && cav.Select(n => n.w).SequenceEqual(arm)); Check("步兵不會多出馬", foot.Mounted == walker);
        var at = cav[0].transform.position; P.Teleport(P.transform.position + new Vector3(40, 0, 0)); yield return W(4); Check("騎上馬能照常跟著跑", Vector3.Distance(at, cav[0].transform.position) > 15, $"{Vector3.Distance(at, cav[0].transform.position):0} 公尺"); yield return Shot("remount_on");
        cav[0].Damage(500, null, cav[0].transform.position + Vector3.up * .5f, Vector3.forward); Check("第二匹馬也會死、再等一次", !cav[0].Mounted && cav[0].RideAt - Time.time > 178); G.Save(); G.Load(); yield return W(.5f); HUD.Close(); Check("存檔讀回來騎兵都有馬", G.party.Count(n => n.unit != null && n.unit[1] == 1 && n.Mounted) == 4);
    }

    /// <summary>攻城分兵：主力打正門、小隊打側門；側門守軍少、門比較薄；弟兄打離你最近的門。</summary>
    IEnumerator PartFlank()
    {
        yield return W(.5f); HUD.Close(); World.Hour = 11; P.maxHp = P.hp = 1e6f; WipeAll(); G.skill[2] = 10; var s = G_Site("保定"); G.Capture(s, Fac.Player); HUD.Close(); if (!Game.AtWar(Fac.Player, Fac.Feng)) G.DeclareWar(Fac.Feng); G.StartBattle(Fac.Feng, Fac.Player, s); var g = G.battle; g.asked = true; P.Teleport(s.Pos + new Vector3(4, 0, 6)); G.Load(s, true); float t0 = Time.time; while (!g.live && Time.time - t0 < 15) yield return null; g.muster = Mathf.Min(g.muster, 2); yield return W(5); HUD.Close();
        int At(SiegeGate k) => g.ua.Count(n => n && !n.dead && n.gate == k); int Up(SiegeGate k) => g.ub.Count(n => n && !n.dead && (n.onWall || n.posting) && Vector3.Dot((n.transform.position - s.Pos).normalized, k.transform.forward) > .72f);
        Check("三道城門", G.gates.Count == 3 && G.Shut, $"{G.gates.Count}"); int m = At(G.MainGate), f1 = At(G.gates[1]), f2 = At(G.gates[2]); Check("主力打正門，小隊打側門", m > (f1 + f2) * 1.8f && f1 >= Web.Pick(2, 2, 1), $"正門 {m} 側門 {f1}、{f2}"); Check("有提示往哪打", HUD.Log.Any(q => q.Contains("主力打"))); Check("側門也有人守，但比較少", Up(G.gates[1]) >= 1 && Up(G.gates[1]) < Up(G.MainGate), $"{Up(G.MainGate)}、{Up(G.gates[1])}、{Up(G.gates[2])}"); Check("側門比較薄", G.gates[1].hp < G.MainGate.hp * .75f || G.MainGate.hp < 4000, $"{G.MainGate.hp:0} {G.gates[1].hp:0}");
        float h1 = G.gates[1].hp; foreach (var n in g.ub) if (n) n.dmgMul = .01f; t0 = Time.time; bool hit = false; while (Time.time - t0 < 50 && !hit && G.Shut) { hit = G.gates[1].hp < h1 - 30; yield return null; } Check("小隊真的打到側門", hit, $"{Time.time - t0:0} 秒 {h1:0} → {(G.gates.Count > 1 ? G.gates[1].hp : 0):0} {string.Join(" ", g.ua.Where(n => n && G.gates.Count > 1 && n.gate == G.gates[1]).Select(n => $"({n.transform.position.x - s.c.x:0},{n.transform.position.z - s.c.y:0})"))}"); G.StopBattle(); WipeAll(); yield return W(.5f);
        // 自己帶兵從側面打
        G.Capture(s, Fac.Zhi); HUD.Close(); if (!Game.AtWar(Fac.Player, Fac.Zhi)) G.DeclareWar(Fac.Zhi); var at = World.At(s.c.x + s.half + 46, s.c.y); P.Teleport(at); yield return W(.5f); while (G.Heads < 10) G.Recruit(Fac.Gui); foreach (var n in G.party) { n.maxHp = n.hp = 1e5f; n.JumpTo(at + new Vector3(Random.Range(0f, 6f), 0, Random.Range(-6f, 6f))); } G.Load(s, true); yield return W(.5f); Check("開打", G.Assault(s) || G.battle != null && G.battle.site == s); for (int i = 0; i < G.mode.Length; i++) G.mode[i] = Game.Charge; t0 = Time.time; while (Time.time - t0 < 12) { HUD.Close(); yield return null; } var east = G.gates.FirstOrDefault(k => k && k.transform.forward.x > .5f); Check("弟兄打離你最近的門", east && G.party.Count(n => n && n.gate == east) >= 6, $"{G.party.Count(n => n && n.gate == east)} 人"); yield return Shot("flank_east"); G.StopBattle(); WipeAll();
    }

    /// <summary>跑商的背貨量、一次出口很多箱、自動再出航、存檔。</summary>
    IEnumerator PartTrade()
    {
        yield return W(.5f); HUD.Close(); World.Hour = 9; P.maxHp = P.hp = 1e6f; WipeAll(); G.skill[2] = 10; P.Teleport(Wild()); yield return null; Check("一個人能帶 40 份", G.CargoMax == 40, $"{G.CargoMax}"); for (int i = 0; i < 10; i++) G.Recruit(Fac.Zhi); Check("弟兄越多帶越多", G.CargoMax == 50, $"{G.CargoMax}");
        var town = World.Sites.First(s => s.tavern != null && s.kind == SiteKind.Town); P.Teleport(town.Pos); G.Load(town, true); while (town.filling) yield return null; var shop = Actor.All.OfType<Npc>().First(n => n.role == Role.Merchant && n.site == town); G.money = 5000; G.Talk(shop); Pick("買賣"); yield return W(.2f); int w = G.stock.FindIndex(k => k.item == 201); G.TakeWare(w, -1, 999); Check("裝滿", G.cargo[1] == 50, $"{G.cargo[1]}"); Check("超過就拿不了", !G.TakeWare(w, -1, 1)); yield return Shot("trade_bag"); G.Settle(); HUD.Close(); Check("五十份照價付錢", G.cargo[1] == 50 && G.money == 5000 - 50 * G.WarePrice(town, 1), $"{G.money}");
        var s0 = G_Site("居庸關"); G.Capture(s0, Fac.Player); HUD.Close(); G.money = 50000; Check("一座據點能運 30 箱", G.LoadMax == 30, $"{G.LoadMax}"); G.LordMenu(); Pick("對外貿易"); yield return W(.2f); yield return Shot("trade_menu"); Check("可以選自動再出航", HUD.Find("貨船回來後　停在港口") >= 0); Pick("貨船回來後"); Check("打開了", G.shipAgain); Pick("與英國交易"); Pick("每次裝 1 箱"); Pick("每次裝 5 箱"); yield return W(.2f); yield return Shot("trade_country"); int m = G.money; Pick("出口茶葉"); Check("一次出口十箱", G.Loads == 10 && m - G.money == 800, $"{G.Loads} 箱 {m - G.money} 大洋"); for (int i = 0; i < 3; i++) Pick("出口茶葉"); Check("滿了就不收錢", G.Loads == 30 && m - G.money == 2400, $"{G.Loads} 箱 {m - G.money}"); HUD.Close();
        G.Save(); G.shipAgain = false; G.LandShips(); Check("沒開就停在港口", G.Loads == 0); G.Load(); yield return W(.3f); HUD.Close(); Check("海上的貨會存檔", G.Loads == 30 && G.shipAgain && G.Ships == 3, $"{G.Loads} 箱 {G.Ships} 船"); G.SetPrice(0, 0, 1.4f); m = G.money; G.LandShips(); Check("貨船回來自動再出航", G.Loads == 30 && G.money != m, $"{m} → {G.money}"); G.SetPrice(0, 0, .8f); G.LandShips(); Check("行情太差就不出航", G.Loads == 0);
    }

    /// <summary>瞄準時不會被自己擋住、掩體後打得出去、手機移動鍵可以固定。</summary>
    IEnumerator PartAim()
    {
        yield return W(.5f); HUD.Close(); World.Hour = 11; P.maxHp = P.hp = 1e6f; var at = Wild(); foreach (var n in Actor.All.OfType<Npc>().ToArray()) Destroy(n.gameObject); P.Teleport(at); Arm(Weapon.Rifle); P.TestLook(0, 0); var cam = Camera.main;
        void Aim(bool on) { if (Web.Phone) Pad.I.TestScope(on); else if (on) Input.FakeHeld.Add(KeyCode.Mouse1); else Input.FakeHeld.Remove(KeyCode.Mouse1); }
        GameObject Wall(Vector3 c, Vector3 size) { var w = GameObject.CreatePrimitive(PrimitiveType.Cube); w.layer = Art.StaticLayer; w.transform.position = P.transform.position + c; w.transform.localScale = size; Physics.SyncTransforms(); return w; }
        Npc Foe() { var c = cam.transform; var n = G.Soldier(Fac.Bandit, World.At(P.transform.position.x + P.Shoulder, P.transform.position.z + 22), null); n.enabled = false; n.maxHp = n.hp = 1000; Physics.SyncTransforms(); return n; }
        float Head() { var v = cam.WorldToViewportPoint(P.transform.position + Vector3.up * 1.62f); return v.z < 0 ? 9 : Mathf.Abs(v.x - .5f) * cam.aspect / 1.78f; }      // 頭離畫面正中央多遠，0.5 是 16:9 的畫面邊
        Aim(true); yield return W(1); Check("空地瞄準頭在旁邊", P.Aiming && Head() > .19f && !P.Ghosted, $"{Head():0.00}"); yield return Shot("aim_open");
        var back = Wall(new Vector3(0, 1.5f, -.95f), new Vector3(8, 4, .4f)); yield return W(1); Check("背後貼牆頭也不擋", P.Ghosted || Head() > .19f, $"{Head():0.00} 藏 {P.Ghosted}"); yield return Shot("aim_backwall");
        var side = Wall(new Vector3(.75f, 1.5f, 0), new Vector3(.4f, 4, 6)); yield return W(1); Check("右邊有牆換左肩", P.Shoulder < -.4f && Head() > .19f, $"肩 {P.Shoulder:0.00} 頭 {Head():0.00}"); yield return Shot("aim_left"); var left = Wall(new Vector3(-.75f, 1.5f, 0), new Vector3(.4f, 4, 6)); yield return W(1); Check("夾在窄巷裡看得到前面", P.Ghosted || Head() > .19f, $"{Head():0.00} 藏 {P.Ghosted}"); yield return Shot("aim_alley"); Destroy(side); Destroy(left); Destroy(back); yield return W(1); Check("離開牆邊身體會出現", !P.Ghosted && P.Shoulder > .5f);
        // 掩體：右緣剛好擋住槍口，鏡頭看得過去
        var cover = Wall(new Vector3(-1.6f, 1.5f, 1.3f), new Vector3(4, 4, .5f)); yield return W(.5f); var foe = Foe(); yield return null; foe.transform.position = World.At(cam.transform.position.x, P.transform.position.z + 22); Physics.SyncTransforms(); P.TestLook(0, Quaternion.LookRotation(foe.Chest - cam.transform.position).eulerAngles.x > 180 ? Quaternion.LookRotation(foe.Chest - cam.transform.position).eulerAngles.x - 360 : Quaternion.LookRotation(foe.Chest - cam.transform.position).eulerAngles.x); yield return W(.4f);
        bool gunBlocked = Physics.Linecast(P.Chest + Vector3.up * .2f + (foe.Chest - P.Chest).normalized * .7f, foe.Chest, Art.StaticMask), eyeClear = !Physics.Linecast(cam.transform.position, foe.Chest, Art.StaticMask); float h0 = foe.hp; for (int i = 0; i < 8; i++) P.TestFire(P.TestAim()); Check("掩體後看得到就打得到", gunBlocked && eyeClear && foe.hp < h0, $"槍口被擋 {gunBlocked} 看得到 {eyeClear} 掉血 {h0 - foe.hp:0}"); yield return Shot("aim_cover");
        cover.transform.localScale = new Vector3(12, 4, .5f); Physics.SyncTransforms(); yield return null; h0 = foe.hp; for (int i = 0; i < 8; i++) P.TestFire(foe.Chest); Check("整面牆打不穿", foe.hp == h0, $"{h0 - foe.hp:0}"); Destroy(cover); Aim(false); yield return W(1);
        var low = Wall(new Vector3(0, .75f, 1.1f), new Vector3(6, 1.5f, .4f)); yield return W(.4f); var pt = P.TestAim(); Check("矮牆後不會打到牆上", pt.z - P.transform.position.z > 5, $"{pt.z - P.transform.position.z:0.0}"); Destroy(low); Destroy(foe.gameObject);
        if (Web.Phone)
        {
            Opt.Menu(() => HUD.Close()); Check("設定裡有移動鍵", HUD.Find("移動鍵　跟著手指") >= 0 && HUD.Find("移動鍵位置") < 0); Pick("移動鍵　"); Check("可以固定並選位置", Opt.At(Opt.Stick) == 1 && HUD.Find("移動鍵位置　標準") >= 0); HUD.Close(); yield return null; yield return null;
            var h = Pad.I.TestHome; Pad.FakeTouch = h; yield return null; yield return null; Check("按住中心不動", Input.Move.magnitude < .1f); Pad.FakeTouch = h + new Vector2(50, 0); yield return null; yield return null; Check("往右推就往右走", Input.Move.x > .6f, $"{Input.Move}"); Pad.FakeTouch = h + new Vector2(260, 0); yield return null; yield return null; Pad.FakeTouch = h; yield return null; yield return null; Check("手指滑遠，移動鍵也不跟著跑", Input.Move.magnitude < .1f, $"{Input.Move}"); Pad.FakeTouch = null; yield return null; yield return null;
            Pad.FakeTouch = h + new Vector2(170, -100); yield return null; Pad.FakeTouch = h + new Vector2(230, -100); yield return null; yield return null; Check("圈外不會誤觸移動", Input.Move == Vector2.zero, $"{Input.Move}"); Pad.FakeTouch = null; yield return null; Opt.Set(Opt.Stick, 0);
        }
        else { Opt.Menu(() => HUD.Close()); Check("電腦版不出現移動鍵設定", HUD.Find("移動鍵") < 0); HUD.Close(); }
    }
}

public partial class Game
{
    /// <summary>測試用：同一支敵軍打這座據點很多次，回傳守住的比例。</summary>
    public float SimHold(Site s, Army a, int men, int wall, int bar, int drill, int times)
    {
        int held = 0; for (int i = 0; i < times; i++)
        {
            Capture(s, Fac.Player); s.live = false; s.garrison.Clear(); s.calm = 0; s.def[Wall] = wall; s.def[Barrack] = bar; s.def[Drill] = drill; s.troops = men; s.nextSpawn = 40; a.live = false; a.n = 11; a.fac = Fac.Zhi; a.target = s; a.pos = s.Pos + Vector3.right * 5; a.wait = 0;
            for (int t = 0; t < 900 && s.owner == Fac.Player && a.target == s && a.n > 0; t++) { ArmyTick(); if ((s.nextSpawn -= 1) < 0) { s.nextSpawn = 40; if (s.troops < TroopCap(s)) s.troops++; } } if (s.owner == Fac.Player) held++;
        }
        for (int k = 0; k < WorkKinds; k++) s.def[k] = 0; HUD.Quiet(); return held / (float)times;
    }
    public void SetPrice(int c, int g, float v) => price[c, g] = v;
    /// <summary>測試用：還沒有「精練守軍」時的工事存檔（每處七個數字）。</summary>
    public static int[] OldWorks() => World.Sites.SelectMany(s => s.def.Take(5).Concat(new[] { -1, 0 })).ToArray();
    public static void ReadWorks(int[] d, int n) => LoadWorks(d, n);
}
