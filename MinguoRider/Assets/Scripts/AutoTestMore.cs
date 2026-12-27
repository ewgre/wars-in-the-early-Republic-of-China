using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public partial class AutoTest
{
    void Calm() { HUD.Close(); World.Hour = 10; P.maxHp = P.hp = 1e6f; foreach (var a in G.armies) { a.n = 0; a.wait = 1e9f; } }
    static IEnumerator Hang(System.Func<bool> f, float s) { float a = Time.realtimeSinceStartup; while (!f() && Time.realtimeSinceStartup - a < s) yield return null; }

    /// <summary>城都丟光就覆滅，村莊跟著所屬的城走；舊進度讀進來會補算。</summary>
    IEnumerator PartFell()
    {
        yield return W(.5f); Calm(); WipeAll(); G.allegiance = Fac.Player; var f = Fac.Jin; var caps = World.Sites.Where(s => s.Capturable && s.owner == f).ToList(); var vil = World.Sites.Where(s => !s.Capturable && s.owner == f).ToList(); Check("這個勢力有城也有村", caps.Count > 0 && vil.Count > 0, $"城 {caps.Count} 村 {vil.Count}");
        foreach (var s in caps.Skip(1)) s.owner = Fac.Player; G.Capture(caps[0], Fac.Player); yield return null; HUD.Close(); Check("城打光就覆滅", G.defeated[(int)f]); Check("村莊跟著換主人", World.Sites.All(s => s.owner != f), string.Join("、", World.Sites.Where(s => s.owner == f).Select(s => s.name)));
        // 舊進度：城早就沒了，只剩村莊
        var g = Fac.Dian; foreach (var s in World.Sites.Where(s => s.Capturable && s.owner == g)) s.owner = Fac.Player; int left = World.Sites.Count(s => s.owner == g); Check("舊進度卡在只剩村莊", left > 0 && !G.defeated[(int)g], $"{left} 個村"); G.testFell = true; G.Save(); G.Load(); HUD.Close(); yield return Hang(() => { if (HUD.LastTitle != null && !G.defeated[(int)g]) HUD.Close(); return G.defeated[(int)g]; }, 12); Check("讀檔後補算覆滅", G.defeated[(int)g] && World.Sites.All(s => s.owner != g)); yield return W(.3f); yield return Shot("fell_menu"); HUD.Close();
        int others = 0; for (var k = Fac.Zhi; k <= Fac.Japan; k++) if (G.defeated[(int)k] && World.Sites.Any(s => s.Capturable && s.owner == k)) others++; Check("還有城的勢力不會被誤判", others == 0);
    }

    /// <summary>敵軍走到城前面，守軍關城門，變成攻城戰。</summary>
    IEnumerator PartStorm()
    {
        yield return W(.5f); Calm(); WipeAll(); G.allegiance = Fac.Player; var s = G_Site("保定"); s.owner = Fac.Player; s.troops = 30; s.calm = 0; G.SetWarTest(Fac.Player, Fac.Feng); G.rel[(int)Fac.Feng] = -60; P.Teleport(s.Pos); G.Load(s, true); yield return Hang(() => s.live && !s.filling, 20); yield return W(1); G.battle = null; HUD.Close();
        var a = G.armies.First(x => x.fac == Fac.Feng); a.wait = 0; a.n = 40; a.target = s; a.pos = World.At(s.c.x + s.half + 130, s.c.y); a.live = false; a.units.Clear(); G.testStorm = true; yield return Hang(() => G.battle != null && G.battle.site == s, 40); Check("敵軍走近就變成攻城戰", G.battle != null && G.battle.site == s && G.battle.a == Fac.Feng && G.battle.side == 1, (G.battle == null ? "沒有" : G.battle.name) + $" 人 {a.n} 目標 {a.target?.name} 離 {Flat(a.pos, s.Pos):0} 半徑 {s.half} 現身 {a.live} 載入 {s.live}/{s.filling} 城主 {s.owner} 敵對 {Game.AtWar(a.fac, s.owner)} 覆滅 {G.defeated[(int)a.fac]} 玩家離 {Flat(P.transform.position, s.Pos):0}"); if (G.battle == null) yield break; Check("跳出警報", HUD.AlarmText != null && HUD.AlarmText.Contains("攻打"), HUD.AlarmText); yield return W(1); yield return Shot("storm_alarm"); HUD.Close();
        yield return Hang(() => G.battle != null && G.battle.live, 30); yield return W(2); var gates = FindObjectsByType<SiegeGate>(FindObjectsSortMode.None); Check("城門關上了", gates.Length > 0 && gates.All(x => !x.Broken), $"{gates.Length} 座"); if (gates.Length > 0) { var at = gates[0].transform; P.Teleport(at.position - at.forward * 14); P.TestLook(at.eulerAngles.y, 4); yield return W(.6f); yield return Shot("storm_gate"); }
        int most = 0; float t0 = Time.time; while (Time.time - t0 < 25 && G.battle != null && gates.All(x => x && !x.Broken)) { most = Mathf.Max(most, Actor.All.Count(x => x is Npc n && !n.dead && n.fac == Fac.Feng && Mathf.Max(Mathf.Abs(n.transform.position.x - s.c.x), Mathf.Abs(n.transform.position.z - s.c.y)) < s.half - 6)); yield return W(.5f); } Check("城門沒破之前，敵軍走不進城", most == 0, $"城裡最多 {most} 名敵軍"); G.StopBattle(); G.testStorm = false;
    }

    /// <summary>夥伴帶兵在外巡邏。</summary>
    IEnumerator PartRoam()
    {
        yield return W(.5f); Calm(); WipeAll(); G.allegiance = Fac.Player; G.party.Clear(); G.skill[2] = 10; G.money = 9999; foreach (var x in World.Sites.Where(x => x.Capturable && x.owner == Fac.Jin)) { x.owner = Fac.Player; x.calm = 1e6f; } var home = World.Sites.First(x => x.Capturable && x.owner == Fac.Player); var o = World.At(home.c.x + 260, home.c.y); World.OnNav(o, 60, out o); P.Teleport(o); yield return W(.5f);
        var h = G.Heroes.First(x => !x.mounted); G.JoinHero(h); h.level = 8; G.HeroMenu(h); Pick("在外巡邏"); Check("沒撥兵不能出去", !h.roam); HUD.Close(); while (G.OwnMen < 20) G.Recruit(Fac.Zhi); G.Assign(h, Game.KeyOf(G.Units.First()), 10); int led = G.LedBy(h), heads = G.Heads; G.HeroMenu(h); yield return W(.2f); yield return Shot("roam_menu"); Pick("在外巡邏"); yield return W(1.6f); Check("帶兵出去了", h.roam && h.joined && h.squad.Count == led && G.Heads == heads - led - 1, $"{led} 名　隊伍 {heads} → {G.Heads}"); Check("就在附近時看得到真人", h.npc && h.band.Count == Mathf.Min(led, h.band.Count) && h.band.Count > 0 && !h.npc.follower, $"{h.band.Count} 人"); yield return Shot("roam_live"); HUD.OpenParty(); yield return W(.3f); yield return Shot("roam_party"); HUD.Close();
        // 存檔
        G.Save(); G.Load(); yield return W(1.6f); HUD.Close(); P.maxHp = P.hp = 1e6f; foreach (var x in G.armies) { x.n = 0; x.wait = 1e9f; } h = G.Heroes.First(x => x.name == h.name); Check("存檔讀回來還在巡邏", h.roam && h.squad.Count == led, $"{h.squad.Count}");
        // 走遠：收成數字，自己會走
        P.Teleport(World.At(h.at.x + 700, h.at.z)); yield return W(2.2f); Check("離遠了就收起來", h.roam && !h.npc && h.band.Count == 0 && h.squad.Count == led); h.rest = 0; var p0 = h.at; yield return W(8); Check("會自己在外面走動", Flat(p0, h.at) > 15, $"{Flat(p0, h.at):0} 公尺"); HUD.OpenMap(3); yield return W(.4f); yield return Shot("roam_map"); HUD.Close();
        // 遇到敵將
        G.SetWarTest(Fac.Player, Fac.Zhi); G.rel[(int)Fac.Zhi] = -60; var a = G.armies.First(x => x.fac == Fac.Zhi); a.wait = 0; a.n = 4; a.live = false; a.units.Clear(); a.target = home; a.pos = h.at + new Vector3(30, 0, 0); int cap = G.captives.Count, xp = h.xp + h.level * 10000; string who = a.lord; bool hit = false; float t0 = Time.realtimeSinceStartup; while (a.n > 0 && h.roam && Time.realtimeSinceStartup - t0 < 45) { hit |= Time.time - h.clash < 2; a.wait = 0; yield return null; }
        Check("遇到敵將會自己打", hit, $"敵 {a.n} 我 {h.squad.Count}"); Check("打贏了把敵將放走，不會有俘虜", a.n <= 0 && G.captives.Count == cap && a.lord == who && HUD.Log.Any(x => x.Contains("放了回去")), string.Join(" / ", HUD.Log.TakeLast(3))); { h.squad.RemoveRange(3, h.squad.Count - 3); h.tired = false; a.n = 30; a.wait = 0; a.pos = h.at + new Vector3(10, 0, 0); float t1 = Time.realtimeSinceStartup; while (h.roam && Time.realtimeSinceStartup - t1 < 9) { a.wait = 0; yield return null; } Check("兵太少會脫身，不會硬打到死光", h.roam && h.tired && h.squad.Count >= 2, $"剩 {h.squad.Count} 離 {Flat(h.at, a.pos):0}"); a.n = 0; a.wait = 1e9f; } Check("將領有經驗", h.xp + h.level * 10000 > xp);
        // 召回
        Check("一鍵召回", G.Recall(h)); yield return W(.6f); Check("回到身邊，兵也一起", !h.roam && h.npc && h.npc.follower && Flat(h.npc.transform.position, P.transform.position) < 25 && G.LedBy(h) > 0, $"{G.LedBy(h)} 名");
        // 真人對打時也不會俘虜
        while (G.LedBy(h) < 8) { var r = G.party.First(x => x.hero == null && x.lead == null); r.lead = h; } G.SendOut(h); HUD.Close(); if (h.roam) { yield return W(1.5f); var e = G.Soldier(Fac.Zhi, P.transform.position + Vector3.forward * 12, null); e.title = a.lord; e.army = a; e.role = Role.Officer; e.maxHp = e.hp = 10; e.enabled = false; yield return null; if (h.npc) e.Damage(500, h.npc, e.Chest, Vector3.forward); yield return W(.5f); Check("親眼看到也是打退放走", G.captives.Count == cap); }
        h.squad.RemoveRange(0, Mathf.Max(0, h.squad.Count - 2)); yield return W(1.5f); Check("兵太少會退回去休整", h.tired);
        Check("沒有撥名額的錯亂", G.OwnMen <= G.PartyMax, $"{G.OwnMen}/{G.PartyMax}");
    }

    /// <summary>召回頁面：失散的夥伴、馬、車。</summary>
    IEnumerator PartRecall()
    {
        yield return W(.5f); Calm(); WipeAll(); G.party.Clear(); G.money = 99999; P.Teleport(Wild()); yield return W(.4f); var s = World.Sites.First(x => x.kind == SiteKind.Town && x.isle == 0); G.Rooms(s)[0] = 5; Steed New(int v) => new Steed { breed = 1, coat = 2, hp = v, spd = v, sta = v, bty = v, name = 3 };
        var h = G.Heroes[0]; G.JoinHero(h); yield return W(.3f); h.npc.Damage(1e6f, null, h.npc.Chest, Vector3.forward); yield return W(1.5f); Check("倒下後失散到酒館", !h.joined && h.metBefore && h.tavern != null); var gen = new Game.Captive { name = "測試降將", fac = Fac.Jin, army = 0 }; G.captives.Add(gen); G.CaptiveMenu(gen); Pick("招降"); for (int i = 0; i < 3; i++) { HUD.Choose(G.quizRight); yield return null; } HUD.Close(); var gh = G.Heroes.Last(); Check("招降成功", gh.name == "測試降將" && gh.joined); yield return W(.3f); gh.npc.Damage(1e6f, null, gh.npc.Chest, Vector3.forward); yield return W(1.5f); Check("降將倒下也只是失散", !gh.joined && gh.metBefore && G.Heroes.Contains(gh));
        var k = G.Enroll(New(60), s); G.marked = k.id; G.auto = new Game.Auto { kind = 0 }; yield return null; G.Codex(); yield return W(.2f); yield return Shot("recall_codex"); Pick("召回"); yield return W(.3f); yield return Shot("recall_page"); Pick("測試降將"); yield return W(.6f); Check("降將叫得回來", gh.joined && gh.npc && Flat(gh.npc.transform.position, P.transform.position) < 15);
        Pick(k.Name); yield return W(.6f); Check("馬叫得過來", k.obj && k.state == Steed.Out && Flat(k.obj.transform.position, P.transform.position) < 15); HUD.Close(); var hs = k.obj; hs.JumpTo(P.transform.position + new Vector3(200, 0, 0)); yield return W(.3f); G.RecallAll(); yield return W(.8f); Check("全部叫回來", h.joined && gh.joined && k.obj && Flat(k.obj.transform.position, P.transform.position) < 15 && G.auto.obj && Flat(G.auto.obj.transform.position, P.transform.position) < 25, $"馬 {(k.obj ? Flat(k.obj.transform.position, P.transform.position) : -1):0} 車 {(G.auto.obj ? Flat(G.auto.obj.transform.position, P.transform.position) : -1):0}"); Check("不會多出一匹馬或一台車", Horse.All.Count(x => x && x.owned && !x.rider) >= 1 && Vehicle.All.Count(v => v && v == G.auto.obj) == 1); yield return Shot("recall_done");
        var foe = G.Soldier(Fac.Bandit, P.transform.position + Vector3.forward * 15, null); foe.enabled = false; foe.angry = true; foe.target = P; yield return null; bool no = !G.Recall(h); Check("旁邊有敵人時叫不動", no); Destroy(foe.gameObject);
    }

    /// <summary>火車選地圖、物品鎖定、強化自己的兵。</summary>
    IEnumerator PartKit()
    {
        yield return W(.5f); Calm(); WipeAll(); G.party.Clear(); var bj = G_Site("北京"); var tj = G_Site("天津"); var jn = G_Site("濟南"); foreach (var x in new[] { bj, tj, jn }) { x.owner = Fac.Player; x.calm = 1e6f; } G.allegiance = Fac.Player; G.money = 5000; int a = World.Sites.IndexOf(bj), b = World.Sites.IndexOf(tj), c = World.Sites.IndexOf(jn); G.Lay(a, b); G.Lay(b, c); G.day += 3; P.Teleport(bj.Pos + new Vector3(8, 0, 8)); yield return W(1); HUD.Close(); G.RailMenu(); yield return W(.2f); yield return Shot("kit_rail"); Pick("在地圖上選城市"); yield return W(.4f); Check("打開地圖來選", HUD.Picking && HUD.PickedSite < 0); yield return Shot("kit_pick0");
        HUD.ClickMap(tj.c + new Vector2(5, 5), 60); yield return W(.3f); Check("點得到天津", HUD.PickedSite == b, $"{HUD.PickedSite}"); yield return Shot("kit_pick1"); var far = World.Sites.First(x => x.kind == SiteKind.Village); HUD.ClickMap(far.c, 1); Check("到不了的地方點不到", HUD.PickedSite == b); int m = G.money; HUD.PickOk(); yield return W(1); Check("坐到天津", Flat(P.transform.position, tj.Pos) < tj.half + 60 && G.money == m - 10 && !HUD.Picking, $"{Flat(P.transform.position, tj.Pos):0} 公尺 花 {m - G.money}"); HUD.Close();
        // 鎖定
        P.Teleport(Wild()); yield return W(.3f); P.bag.Clear(); P.bag.AddRange(new[] { 1, 1, 2, 2 }); P.Lock(2); var n = Npc.Make("CivGent", Fac.Civil, P.transform.position + Vector3.forward * 2, null); n.role = Role.Merchant; n.title = "測試商人"; n.site = bj; n.enabled = false; HUD.OpenBag(n); yield return W(.3f); Check("鎖住的單賣不掉", !G.GiveWare(2, 2) && P.bag.Count == 4); int put = P.GiveAll(); yield return W(.2f); yield return Shot("kit_lock"); Check("一鍵只賣沒鎖的", put == 2 && P.bag.Count == 2 && P.bag.All(x => x == 2), $"{put} 件"); m = G.money; Check("成交", G.Settle() && G.money > m); HUD.Close(); P.Discard(2, 0); P.DropItem(2, 0); Check("鎖住的不會被刪掉或丟掉", P.bag.Count == 2); P.GivePlain(); G.Save(); G.Load(); yield return W(1.2f); HUD.Close(); Check("鎖定會存檔", P.locked.Contains(2) && P.locked.Count == 1); HUD.OpenBag(); yield return W(.2f); HUD.InvClick(HUD.CellCenter(2, 0), 0, 1); yield return W(.2f); yield return Shot("kit_bag"); HUD.Close(); P.Lock(2); P.Discard(2, 0); Check("解鎖後就能刪", P.bag.Count == 1);
        // 強化
        P.maxHp = P.hp = 1e6f; G.skill[2] = 10; G.party.Clear(); for (int i = 0; i < 3; i++) G.Recruit(Fac.Zhi); yield return null; var u = G.party[0]; float hp0 = u.maxHp, d0 = u.dmgMul, r0 = u.armor; G.points = 100; G.SkillMenu(); Pick("強化自己的兵"); yield return W(.2f); yield return Shot("kit_corps"); for (int i = 0; i < 3; i++) for (int j = 0; j < 7; j++) G.LearnCorps(i); int cost = 3 * (2 + 3 + 4 + 5 + 6); Check("最多五級，花費正確", G.corps.All(x => x == Game.CorpsMax) && G.points == 100 - cost, $"剩 {G.points}"); Check("現有的兵馬上變強，幅度有限", Mathf.Abs(u.maxHp / hp0 - 1.15f) < .01f && Mathf.Abs(u.dmgMul / d0 - 1.15f) < .01f && Mathf.Abs(u.armor / r0 - .9f) < .01f, $"生命 ×{u.maxHp / hp0:0.00} 傷害 ×{u.dmgMul / d0:0.00} 受傷 ×{u.armor / r0:0.00}"); HUD.Close(); G.Recruit(Fac.Zhi); yield return null; Check("新招的也算", G.party.Last().corps[0] == 5);
        var foe = G.Soldier(Fac.Zhi, P.transform.position + Vector3.right * 20, null); Check("敵人不會跟著變強", foe.corps[0] == 0); float hp1 = u.maxHp; G.Save(); G.Load(); yield return W(1.4f); HUD.Close(); Check("存檔後不會重複疊加", G.corps[0] == 5 && G.party.Count == 4 && G.party.All(x => x.corps[0] == 5 && x.maxHp < hp1 * 1.12f), $"{G.party.Max(x => x.maxHp):0} / {hp1:0}"); foreach (var x in World.Sites) if (x.owner == Fac.Player) x.owner = Fac.Zhi; G.points = 100; Check("沒有地盤就不能點", !G.LearnCorps(0) && !G.CorpsOpen);
    }

    /// <summary>手榴彈：按住看落點，放開丟出去。</summary>
    IEnumerator PartNade()
    {
        yield return W(.5f); Calm(); P.Teleport(Wild()); yield return W(.6f); P.bombs[0] = 9; P.bombs[1] = 3; P.bombSel = 0; P.TestLook(0, -4); yield return W(.2f); IEnumerator Press(float t, string shot) { Input.FakeDown.Add(KeyCode.Q); Input.FakeHeld.Add(KeyCode.Q); yield return null; Input.FakeDown.Clear(); yield return W(t); if (shot != null) yield return Shot(shot); }
        yield return Press(.7f, "nade_aim"); Check("按住會出現拋物線", P.AimBomb && P.ArcPoints > 8 && P.Tossing && P.bombs[0] == 9, $"{P.ArcPoints} 點"); var end = P.ArcEnd; float reach = Flat(end, P.transform.position); P.TestLook(0, -18); yield return W(.3f); Check("抬高會丟更遠", Flat(P.ArcEnd, P.transform.position) > reach + 2, $"{reach:0} → {Flat(P.ArcEnd, P.transform.position):0} 公尺"); P.TestLook(0, -4); yield return W(.3f); end = P.ArcEnd; Input.FakeHeld.Clear(); yield return null; yield return null; Check("放開就丟出去", !P.AimBomb && P.bombs[0] == 8 && P.ArcPoints == 0); var b = FindObjectsByType<Bomb>(FindObjectsSortMode.None).FirstOrDefault(); Check("手榴彈飛出去了", b); yield return W(.12f); yield return Shot("nade_throw"); float close = 99; float t0 = Time.time; while (b && Time.time - t0 < 3.2f) { close = Mathf.Min(close, Vector3.Distance(b.transform.position, end)); yield return null; } Check("落在畫線的地方", close < 1.6f, $"差 {close:0.0} 公尺"); yield return W(.6f); Check("丟完武器回到手上", !P.Tossing);
        P.slot = P.slot; yield return Press(0, null); yield return W(.05f); Input.FakeHeld.Clear(); yield return W(.3f); Check("點一下也丟得出去", P.bombs[0] == 7, $"{P.bombs[0]}"); yield return W(1.3f);
        yield return Press(.3f, null); HUD.OpenBag(); yield return W(.2f); Check("打開選單就取消瞄準，不會丟", !P.AimBomb && P.bombs[0] == 7); Input.FakeHeld.Clear(); HUD.Close(); yield return W(.3f);
        P.bombs[0] = 0; yield return Press(.2f, null); Check("沒有手榴彈就不會瞄準", !P.AimBomb); Input.FakeHeld.Clear(); var e = G.Soldier(Fac.Zhi, P.transform.position + new Vector3(3, 0, 9), null); e.enabled = false; yield return W(.3f); P.TestLook(18, 4); Bomb.Throw(e, P.transform.position + Vector3.left * 14, false); yield return W(.16f); Check("士兵丟的時候也有動作", e.Tossing); yield return Shot("nade_npc");
    }

    /// <summary>好友房進度存在自己這邊。房主只負責開房；newguest 是從沒玩過的人。</summary>
    IEnumerator PartKeepHost()
    {
        yield return W(.5f); Calm(); WipeAll(); P.Teleport(Wild()); yield return null; G.party.Clear(); Check("開得了房間", Coop.Open()); yield return Hang(() => Coop.AnyFriend, 90); Check("朋友加入了", Coop.AnyFriend); yield return Hang(() => !Coop.AnyFriend, 60); yield return Hang(() => Coop.AnyFriend, 40); Check("朋友又回來了", Coop.AnyFriend); yield return Hang(() => !Coop.AnyFriend, 40); Coop.Stop();
    }
    IEnumerator PartKeepGuest()
    {
        IEnumerator In() { float t0 = Time.realtimeSinceStartup; while (!Coop.Guest && Time.realtimeSinceStartup - t0 < 70) { if (Web.On) Coop.JoinRoom(Room.Invite); else Coop.Join("127.0.0.1"); yield return W(1); } yield return W(2); HUD.Close(); }
        bool fresh = part == "newguest"; yield return W(1); WipeAll(); File.Delete(Game.OwePath); G.testKeep = true; if (!fresh) { G.money = 1234; G.points = 7; G.level = 6; P.bag.Clear(); P.bag.AddRange(new[] { 2, 2 }); G.Save(); } G.Title(); yield return W(.6f); Check("在開始畫面", G.title); if (!fresh) { G.money = 1; G.points = 0; }
        yield return In(); Check("連得上房主", Coop.Guest); if (!Coop.Guest) yield break; int m0 = G.money; Check(fresh ? "第一次玩也有自己的角色" : "帶自己的角色進去", Coop.Own && (fresh || m0 == 1234 && G.points == 7 && P.bag.Count(x => x == 2) == 2), $"大洋 {m0} 技能點 {G.points}"); yield return Shot(fresh ? "keep_new" : "keep_in");
        G.money += 300; Coop.Cash += 300; G.points += 4; P.bag.Add(1); Coop.Gained.Add(1); yield return W(11); Check("隨時記在自己這邊", File.Exists(Game.OwePath));
        // 直接關掉：不經過離開，重新讀自己的進度
        string owe = File.ReadAllText(Game.OwePath); Coop.Leave("離開"); yield return W(1.2f); HUD.Close(); Check("離開後都帶回來", !Coop.Guest && !G.title && G.money == m0 + 300 && G.points >= 4 && P.bag.Contains(1) && !File.Exists(Game.OwePath), $"大洋 {G.money} 點 {G.points}"); int m1 = G.money; G.Load(); yield return W(1); HUD.Close(); Check("存進自己的存檔，不會重複給", G.money == m1, $"{G.money}");
        File.WriteAllText(Game.OwePath, owe); G.Load(); yield return W(1); HUD.Close(); Check("上次直接關掉網頁，讀檔也補得回來", G.money == m1 + 300 && !File.Exists(Game.OwePath), $"{m1} → {G.money}"); m1 = G.money;
        G.Title(); yield return W(.6f); yield return In(); Check("再進房還是同一個角色", Coop.Guest && G.money == m1 && Coop.Own, $"{G.money}"); Coop.Leave("離開"); yield return W(1); WipeAll(); File.Delete(Game.OwePath);
    }
}
