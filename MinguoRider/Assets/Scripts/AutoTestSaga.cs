using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public partial class AutoTest
{
    void WipeAll() { for (int k = 0; k <= Game.SlotCount; k++) foreach (var x in new[] { "", ".bak", ".tmp" }) File.Delete(Game.SlotPath(k) + x); }

    /// <summary>主從、川軍內鬥、史實登場、舊存檔。</summary>
    IEnumerator PartSaga()
    {
        yield return W(.5f); HUD.Close(); World.Hour = 10; P.maxHp = P.hp = 1e6f; WipeAll(); Chronicle.Odds = 0; bool Same(Fac a, Fac b) => Enumerable.Range(1, 19).All(x => x == (int)a || x == (int)b || Game.WarTable[(int)a, x] == Game.WarTable[(int)b, x]);
        Check("開局魯軍跟奉系、孫傳芳跟直系", G.Allied(Fac.Lu, Fac.Feng) && G.Allied(Fac.Su, Fac.Zhi) && Same(Fac.Lu, Fac.Feng) && Same(Fac.Su, Fac.Zhi)); Check("開局叫孫傳芳部", Factions.Name[(int)Fac.Su] == "孫傳芳部");
        Game.SetWarPublic(Fac.Su, Fac.Jin); Check("孫傳芳開戰直系跟進", Game.AtWar(Fac.Zhi, Fac.Jin)); Game.SetWarPublic(Fac.Lu, Fac.Feng); Check("主從之間不會開戰", !Game.AtWar(Fac.Lu, Fac.Feng)); bool ok = true; for (int i = 0; i < 600; i++) { G.SimNews(); ok &= Same(Fac.Lu, Fac.Feng) && Same(Fac.Su, Fac.Zhi) && !Game.AtWar(Fac.Su, Fac.Zhi); } Check("外交怎麼變都同進退", ok);
        int bad = 0; for (int i = 0; i < 150; i++) { var g = G.SimBattle(); if (g != null && G.Allied(g.a, g.b)) bad++; } G.battle = null; Check("會戰不會挑到自己人", bad == 0);
        G.day = Game.Moon(14, 10) - 1; World.Hour = 23.99f; int day = G.day; float t0 = Time.time; while (G.day == day && Time.time - t0 < 20) yield return null; World.Hour = 10; Check("民國十四年十月自立門戶", !G.Allied(Fac.Su, Fac.Zhi) && Factions.Name[(int)Fac.Su] == "東南聯軍" && G.Allied(Fac.Lu, Fac.Feng), Chronicle.Date(G.day)); G.day = 5;

        // 川軍
        var cq = G_Site("重慶"); var cd = G_Site("成都"); Check("三方各有防區", cq.clan == 0 && cd.clan == 1 && G_Site("瀘州").clan == 2, G.Turfs); Check("打得起來", G.StartFeud() && G.feud.a != G.feud.b, G.feud?.Title); var f = G.feud; Check("不在城裡打", Flat(f.pos, f.site.Pos) > f.site.r + 10);
        P.Teleport(f.pos + new Vector3(6, 0, 14)); t0 = Time.time; while ((f.ua.Count < 5 || f.ub.Count < 5) && Time.time - t0 < 20) yield return null; Check("兩邊真的有人", f.ua.Count >= 5 && f.ub.Count >= 5, $"{f.ua.Count}:{f.ub.Count}"); Check("各部互相敵對、同部不打", Game.Hostile(f.ua[0], f.ub[0]) && !Game.Hostile(f.ua[0], f.ua[1])); while (HUD.LastTitle != "川軍內鬥" && Time.time - t0 < 30) yield return null; yield return Shot("s1_ask"); Pick("幫" + Game.ClanName[f.a]); Check("選邊後分得出敵友", f.side == 0 && f.ua.All(n => !n || n.ally && !Game.Hostile(n, P)) && f.ub.Where(n => n).All(n => Game.Hostile(n, P)));
        yield return W(6); yield return Shot("s2_feud"); float r0 = G.rel[(int)Fac.Chuan]; int m0 = G.money; f.muster = 0; Time.timeScale = 4; t0 = Time.time; while (G.feud == f && Time.time - t0 < 200) { yield return new WaitForSeconds(1.5f); foreach (var n in f.ub.ToArray()) if (n && !n.dead && Random.value < .5f) n.Damage(9999, P, n.Chest, Vector3.forward); } Time.timeScale = 1; HUD.Close();
        Check("打贏了防區換人", G.feud == null && f.site.clan == f.a && f.site.owner == Fac.Chuan, $"{f.site.name}→{Game.ClanName[f.site.clan]} {Time.time - t0:0} 秒"); Check("有賞金、沒有得罪川軍", G.money >= m0 + 180 && G.rel[(int)Fac.Chuan] >= r0, $"+{G.money - m0} 關係 {r0:0}→{G.rel[(int)Fac.Chuan]:0}"); yield return W(.5f); G.Load(cd, true); P.Teleport(Wild()); bool sim = G.StartFeud(); var f2 = G.feud; Time.timeScale = 20; t0 = Time.time; while (G.feud != null && Time.time - t0 < 900) yield return null; Time.timeScale = 1; Check("離得遠也會有結果", sim && G.feud == null && !f2.live, $"{f2?.Title} {Time.time - t0:0} 秒");

        // 史實開局
        G.slot = 2; G.saga = 1; G.testMode = 1; G.NewGame(2); HUD.FaceDone(); HUD.Close(); yield return W(.3f); Check("史實開局沒有共軍、國民革命軍、孫傳芳、張宗昌", new[] { Fac.Red, Fac.Nra, Fac.Su, Fac.Lu }.All(x => G.Asleep(x) && World.Sites.All(s => s.owner != x)) && G.armies.All(a => !G.Asleep(a.fac) || a.n == 0)); Check("上海歸皖系、武漢歸直系", G_Site("上海").owner == Fac.Wan && G_Site("武漢").owner == Fac.Zhi && G_Site("延安").owner == Fac.Xibei);
        HUD.OpenLore(0); yield return W(.3f); yield return Shot("s3_lore"); HUD.Close(); G.DiplomacyMenu(); yield return W(.2f); yield return Shot("s4_dip"); HUD.Close(); HUD.OpenMap(); yield return W(.4f); yield return Shot("s5_map"); HUD.Close();
        var log2 = new List<string>(); var from = new Dictionary<Fac, int>(); G.Save(); G.Load(2); Check("登場狀態跟著存檔", G.Asleep(Fac.Red) && G.defeated[(int)Fac.Red] && !G.Asleep(Fac.Zhi)); P.Teleport(Wild());
        for (int m = 0; m < 70; m++) { G.SimMonth(); foreach (var x in new[] { Fac.Su, Fac.Lu, Fac.Nra, Fac.Red }) if (!G.Asleep(x) && !from.ContainsKey(x)) { from[x] = G.day; log2.Add($"{Factions.Name[(int)x]} {Chronicle.Date(G.day)} {World.Sites.Count(s => s.owner == x && s.Capturable)} 座"); } for (int i = 0; i < 25; i++) G.SimTick(); G.feud = null; }
        int At(Fac x) => from.TryGetValue(x, out int v) ? v : -1; Check("照年份登場", At(Fac.Su) == Game.Moon(12, 3) && At(Fac.Lu) == Game.Moon(14, 4) && At(Fac.Nra) == Game.Moon(14, 7) && At(Fac.Red) == Game.Moon(16, 8), string.Join("　", log2)); Check("登場後有兵有城", G.armies.Any(a => a.fac == Fac.Red && a.n > 0) && !G.defeated[(int)Fac.Red] && Game.AtWar(Fac.Nra, Fac.Red)); HUD.OpenMap(); yield return W(.4f); yield return Shot("s6_map16"); HUD.Close();

        // 舊存檔：149 座據點、沒有新欄位
        G.slot = 4; G.testMode = 0; G.NewGame(4); HUD.FaceDone(); HUD.Close(); foreach (var s in World.Sites) s.gov = 0; var bj = G_Site("北京"); bj.owner = Fac.Player; bj.gov = 2; G.money = 4321; G.Save(); string js = File.ReadAllText(Game.SlotPath(4)); File.WriteAllText(Game.SlotPath(4), Game.AgeSave(js, 149)); G.money = 1; bj.gov = 0; G.Load(4); yield return W(.3f); HUD.Close();
        Check("舊存檔讀得進來、縣長還在", G.money == 4321 && bj.owner == Fac.Player && bj.gov == 2); Check("舊存檔不套用新局勢", G.saga == 0 && !G.Allied(Fac.Lu, Fac.Feng) && Factions.Name[(int)Fac.Su] == "東南聯軍" && !G.StartFeud() && G_Site("重慶").clan == -1); Check("舊存檔補上三個土匪寨", new[] { "魯山寨", "抱犢崮", "鳳翔寨" }.All(n => G_Site(n).owner == Fac.Bandit && G_Site(n).troops > 0)); G.Save(); G.Load(4); Check("再存一次還是舊局勢", G.saga == 0 && G.money == 4321);
        WipeAll();
    }

    /// <summary>各勢力的旗、旗子兩面、民國十七年底換旗。</summary>
    IEnumerator PartFlag()
    {
        void Sheet(string n) { if (Application.platform == RuntimePlatform.WebGLPlayer) return; const int c = 4; var o = new Texture2D(Banner.W * 2 * c, Banner.H * 5); for (int f = 0; f < 20; f++) o.SetPixels(f % c * Banner.W * 2, (4 - f / c) * Banner.H, Banner.W * 2, Banner.H, ((Texture2D)Banner.Tex(f)).GetPixels()); File.WriteAllBytes(Path.Combine(dir, n + ".png"), o.EncodeToPNG()); }
        yield return W(.5f); HUD.Close(); World.Hour = 10; P.maxHp = P.hp = 1e6f; WipeAll(); Fac[] north = { Fac.Zhi, Fac.Feng, Fac.Wan, Fac.Gui, Fac.Dian, Fac.Jin, Fac.Xibei, Fac.Chuan, Fac.Lu, Fac.Su, Fac.Xiang, Fac.Qian, Fac.Ma, Fac.Xin }; bool Red(Fac f) { var c = ((Texture2D)Banner.Tex((int)f)).GetPixel(200, 12); return c.r > .6f && c.g < .3f; }
        Check("北洋各系掛五色旗", north.All(f => Banner.Style((int)f) == 8 && !Red(f))); Check("粵系、國民革命軍、共軍各有自己的旗", new[] { Fac.Yue, Fac.Nra, Fac.Red }.Select(f => Banner.Style((int)f)).Distinct().Count() == 3); Sheet("flag_sheet1");
        G.day = Game.Moon(17, 12) - 1; G.SimMonth(); Check("標準模式不換旗", !Banner.Turned); G.slot = 2; G.testMode = 1; G.NewGame(2); HUD.FaceDone(); HUD.Close(); yield return W(.3f);
        var s = G_Site("北京"); G.Load(s, true); while (s.filling) yield return null; P.Teleport(s.FlagPos + new Vector3(3, 0, 11)); P.TestLook(195, -16); yield return W(.8f); yield return Shot("flag_front"); P.Teleport(s.FlagPos + new Vector3(3, 0, -11)); P.TestLook(-15, -16); yield return W(.8f); yield return Shot("flag_back");
        G.day = Game.Moon(17, 12) - 2; G.SimMonth(); Check("前一個月還沒換", !Banner.Turned && !Red(Fac.Feng)); G.SimMonth(); float ms = 0; for (int i = 0; i < 20; i++) { yield return null; if (i > 0) ms = Mathf.Max(ms, Time.unscaledDeltaTime * 1000); } Check("二十格內全部換完", !Banner.Pending); Check("民國十七年十二月換旗", Banner.Turned && north.All(Red), $"{Chronicle.Date(G.day)}　{ms:0} ms"); Debug.Log($"PERF 換旗 {ms:0} ms"); Sheet("flag_sheet2");
        P.Teleport(s.FlagPos + new Vector3(3, 0, 11)); P.TestLook(195, -16); yield return W(.8f); yield return Shot("flag_turned"); G.Save(); G.testMode = 0; G.NewGame(3); HUD.FaceDone(); HUD.Close(); Check("開新遊戲回到五色旗", !Banner.Turned && !north.Any(Red)); G.Load(2); HUD.Close(); Check("讀檔還是新旗", Banner.Turned && north.All(Red)); WipeAll(); yield return null;
    }

    /// <summary>統帥技能說能帶幾人，就真的要帶得了；網頁多花的點數要退。</summary>
    IEnumerator PartCap()
    {
        IEnumerator Meter(string n) { float t = 0, worst = 0; int c = 0; while (t < 4) { yield return null; float d = Time.unscaledDeltaTime; t += d; c++; worst = Mathf.Max(worst, d); } log.Add($"INFO {n}  平均 {t / c * 1000:0.0} ms  最慢一格 {worst * 1000:0} ms  {c / t:0} fps  {Actor.All.Count} 人"); Debug.Log("PERF " + log[log.Count - 1]); }
        yield return W(.5f); HUD.Close(); World.Hour = 10; P.maxHp = P.hp = 1e6f; WipeAll(); P.Teleport(Wild()); int top = Game.CapOf(2);
        for (int k = 0; k <= top; k++) { G.skill[2] = k; if (G.PartyMax != G.BaseMax) { Check($"統帥 {k} 級帶得滿", false, $"說 {G.BaseMax} 實際 {G.PartyMax}"); break; } } Check("每一級寫的人數都是真的", G.PartyMax == G.BaseMax, $"{top} 級 {G.PartyMax} 人");
        G.points = 99; Check("練滿就不收點數", !G.Learn(2) && G.points == 99);
        for (int i = 0; i < 24; i++) G.Recruit(Fac.Zhi); yield return W(2); yield return Meter("帶24人"); int want = Mathf.Min(60, G.PartyMax); while (G.Heads < want) { G.Recruit(Fac.Zhi); if (G.Heads % 10 == 0) yield return null; } Check("帶得了 60 人", G.Heads == want && want == 60, $"{G.Heads}/{G.PartyMax}"); yield return W(2); yield return Meter("帶60人站著"); P.testWalk = true; yield return Meter("帶60人行軍"); P.testWalk = false; yield return Shot("cap_60");
        if (Web.On) { G.skill[2] = 14; G.points = 0; G.Save(); G.Load(); HUD.Close(); Check("多花的點數退回來", G.skill[2] == 10 && G.points > 0, $"退 {G.points} 點"); }
        yield return W(.5f);
    }
    /// <summary>手機後備：畫面上人數有上限，總人數、名冊、軍餉、存檔都不少；順便量記憶體。</summary>
    IEnumerator PartRear()
    {
        long Mem(string n) { System.GC.Collect(); long v = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong(); log.Add($"INFO {n}  {v / 1048576f:0} MB  網格 {Resources.FindObjectsOfTypeAll<Mesh>().Length}  貼圖 {Resources.FindObjectsOfTypeAll<Texture>().Length}  材質 {Resources.FindObjectsOfTypeAll<Material>().Length}"); Debug.Log("PERF " + log[log.Count - 1]); return v; }
        yield return W(.5f); HUD.Close(); World.Hour = 10; P.maxHp = P.hp = 1e6f; WipeAll(); P.Teleport(Wild()); G.skill[2] = 10; G.money = 99999; yield return W(1); long m0 = Mem("沒帶兵");
        Game.BodyTest = 24; for (int i = 0; i < 60; i++) { G.Recruit(i % 3 == 0 ? Fac.Gui : Fac.Zhi, i % 5 == 0 ? 1 : 0); if (i % 10 == 9) yield return W(.2f); } yield return W(1); long m1 = Mem("60 人、場上 24"); Check("總數 60、場上不超過 24", G.Heads == 60 && G.party.Count <= 24, $"{G.party.Count}+{G.rear.Count}"); Check("滿了不能再招", G.Heads >= G.PartyMax);
        int key = G.Units.GroupBy(Game.KeyOf).OrderByDescending(g => g.Count()).First().Key, c0 = G.CountOf(key); G.Dismiss(key); Check("可以解散後備", G.Heads == 59 && G.CountOf(key) == c0 - 1);
        foreach (var u in G.Units) u[3] = 60; int up = G.Upgrade(key, 99); Check("後備也能升級", up == c0 - 1 && G.CountOf(key) == 0, $"{up}"); var name = G.rear[0]; string who = G.MateName(name.u); HUD.OpenParty(); yield return W(.3f); yield return Shot("rear_party"); HUD.Close(); G.Roster(); yield return W(.2f); yield return Shot("rear_roster"); HUD.Close();
        var h = G.Heroes[3]; G.JoinHeroTest(h); G.Assign(h, key + 1, 99); int led = G.LedBy(h); Check("夥伴帶得到後備", led == Game.CapOf(h), $"{led}"); yield return W(.5f);
        int f = G.Heads; for (int i = 0; i < 6; i++) { var n = G.party.First(x => x && x.unit != null && !x.dead); n.Damage(9999, null, n.Chest, Vector3.forward); } int now = G.party.Count; yield return W(9); Check("倒下就有人補上", G.Heads == f - 6 && G.party.Count == 24, $"{now}→{G.party.Count}，共 {G.Heads}");
        int[] sig = G.Units.Select(Game.KeyOf).OrderBy(x => x).ToArray(); int heads = G.Heads; led = G.LedBy(h); G.Save(); G.Load(); HUD.Close(); Check("存檔讀檔一個不少", G.Heads == heads && G.Units.Select(Game.KeyOf).OrderBy(x => x).SequenceEqual(sig) && G.party.Count <= 24, $"{G.Heads} 場上 {G.party.Count}"); Check("帶兵與姓名都在", G.LedBy(h) == led && G.Units.Any(u => G.MateName(u) == who), $"{G.LedBy(h)}/{led}");
        int pay = G.Upkeep; Game.BodyTest = 60; yield return W(40); long m2 = Mem("場上 60 人"); Check("上限放寬就全部出來", G.rear.Count == 0 && G.party.Count == heads, $"{G.party.Count}"); Check("後備的軍餉一樣多", pay == G.Upkeep, $"{pay}/{G.Upkeep}"); log.Add($"INFO 每名士兵約 {(m2 - m1) / 1048576f / 36:0.00} MB"); Debug.Log("PERF " + log[log.Count - 1]); G.Save(); Game.BodyTest = 24; G.Load(); HUD.Close(); Check("滿員的存檔在手機打開", G.Heads == heads && G.party.Count <= 24, $"{G.party.Count}"); Game.BodyTest = 0; WipeAll();
    }
    /// <summary>土匪頭子與臨城劫車案。</summary>
    IEnumerator PartTrain()
    {
        yield return W(.5f); HUD.Close(); World.Hour = 11; P.maxHp = P.hp = 1e6f; G.skill[2] = 20; WipeAll();
        foreach (var (n, who) in new[] { ("魯山寨", "老洋人"), ("抱犢崮", "孫美瑤"), ("鳳翔寨", "党玉琨") }) { var s = G_Site(n); P.Teleport(s.Pos + new Vector3(26, 0, -30)); G.Load(s, true); yield return null; var c = Actor.All.OfType<Npc>().FirstOrDefault(x => x.outlaw >= 0 && x.site == s); Check(n + "有寨主", c && c.title.Contains(who) && Game.Hostile(c, P), c ? c.title : "沒有"); if (n == "魯山寨" && c) { P.TestLook(Quaternion.LookRotation(c.transform.position - P.transform.position).eulerAngles.y, 6); yield return W(1); yield return Shot("t1_fort"); int m0 = G.money; c.Damage(99999, P, c.Chest, Vector3.forward); yield return null; Check("除掉寨主有賞金", G.money >= m0 + 500 && G.ChiefDown(0)); G.Unload(s); G.Load(s, true); Check("死了不會再出現", !Actor.All.OfType<Npc>().Any(x => x.outlaw >= 0 && x.site == s && !x.dead)); } G.Unload(s); }
        float t9 = Time.realtimeSinceStartup; var line = TrainSet.Line(); float ms = (Time.realtimeSinceStartup - t9) * 1000; float climb = 0; for (int i = 1; i < line.Length; i++) climb = Mathf.Max(climb, Mathf.Abs(line[i].y - line[i - 1].y)); Check("鐵軌夠平", climb < .6f, $"最陡 {climb:0.00}／5 公尺，找位置 {ms:0} 毫秒，中心 {line[20]}"); Check("離路和據點有距離", line.All(q => World.RoadDist(q.x, q.z) > 8 && World.Sites.All(s => Vector2.Distance(s.c, new Vector2(q.x, q.z)) > s.r)));
        for (int i = 0; i < 6; i++) G.Recruit(Fac.Zhi); foreach (var n in G.party) { n.maxHp = n.hp = 5000; n.dmgMul = 8; }
        foreach (int side in new[] { 0, 1 })
        {
            G.trainDone = false; var ln = G_Site("臨沂"); P.Teleport(ln.Pos + new Vector3(6, 0, -8)); G.Load(ln, true); yield return W(.4f); var off = Actor.All.OfType<Npc>().First(n => n.role == Role.Officer && n.site == ln && !n.dead); foreach (var x in Enumerable.Range(1, 18)) if (G.rel[x] < 0 && x != (int)Fac.Japan) G.rel[x] = 0; G.Talk(off); Check("將領那裡接得到", HUD.Find("臨城") >= 0); Pick("臨城"); yield return W(.2f); if (side == 0) yield return Shot("t2_menu"); Pick(side == 0 ? "跟孫美瑤" : "替官府"); Check("接下任務", G.quest == Game.Quest.Train); HUD.Close(); int m0 = G.money;
            P.Teleport(TrainSet.Beside(125, 20)); foreach (var n in G.party) n.JumpTo(P.transform.position + new Vector3(Random.Range(-4f, 4f), 0, Random.Range(-4f, 4f))); float t0 = Time.time; while (G.train == null && Time.time - t0 < 10) yield return null; Check("火車在場", G.train != null); if (side == 0) { var bs = G.cast.FirstOrDefault(c => c && c.title != null && c.title.Contains("孫美瑤")); Check("孫美瑤是自己人", bs && bs.ally && !Game.Hostile(bs, P)); while (G.train.Mid.x == 0 && Time.time - t0 < 3) yield return null; P.TestLook(Quaternion.LookRotation(TrainSet.At(90) - P.transform.position).eulerAngles.y, 6); yield return W(5); yield return Shot("t3_roll"); while (!G.train.Stopped && Time.time - t0 < 60) yield return null; Check("火車會停下來", G.train.Stopped, $"{Time.time - t0:0} 秒"); }
            P.TestLook(Quaternion.LookRotation(TrainSet.At(135) - P.transform.position).eulerAngles.y, 8); yield return W(1.5f); yield return Shot(side == 0 ? "t4_guard" : "t5_held"); Check("有敵人", G.cast.Count(c => c && c.questTarget) >= 7, $"{G.cast.Count(c => c && c.questTarget)}"); float rz = G.rel.Skip(1).Take(17).Sum(); Time.timeScale = 3; t0 = Time.time; while (G.cast.Any(c => c && !c.dead && c.questTarget) && Time.time - t0 < 150) { yield return new WaitForSeconds(1.2f); var e = G.cast.FirstOrDefault(c => c && !c.dead && c.questTarget); if (e) e.Damage(9999, P, e.Chest, Vector3.forward); } Time.timeScale = 1; Check("打倒對手不會額外結仇", G.rel.Skip(1).Take(17).Sum() >= rz - 1, $"{rz:0}→{G.rel.Skip(1).Take(17).Sum():0}"); yield return W(1.4f);
            var h = G.cast.Where(c => c && c.captive > 0).ToList(); Check("旅客都在", h.Count == 6 && h.All(c => !c.dead), $"{h.Count}"); P.Teleport(h.Count > 0 ? h[0].transform.position + Vector3.right * 2 : TrainSet.Beside(118, 7)); t0 = Time.time; while (side == 0 && G.quest == Game.Quest.Train && Time.time - t0 < 8) yield return null; string near = $"等 {Time.time - t0:0.0} 秒 離停車處 {Vector3.Distance(P.transform.position, TrainSet.Beside(118, 7)):0.0}　{HUD.LastTitle}"; yield return W(1.6f); if (side == 1) { yield return Shot("t6_free"); P.Teleport(ln.Pos + new Vector3(6, 0, -8)); yield return W(2); }
            Check(side == 0 ? "劫車成功" : "旅客送回去", G.quest == Game.Quest.None && G.trainDone && G.money >= m0 + 300, $"+{G.money - m0} 名聲 {G.karma} {near}"); yield return Shot(side == 0 ? "t7_rob" : "t8_save"); HUD.Close(); if (side == 0) Check("土匪不再主動打你", !Game.AtWar(Fac.Player, Fac.Bandit) && G.rel[(int)Fac.Bandit] >= -10); G.Talk(off); Check("做過就不再出現", HUD.Find("臨城") < 0); HUD.Close(); P.Teleport(G_Site("北京").Pos + new Vector3(9, 0, -9)); yield return W(.6f); Check("走遠了火車收掉", G.train == null);
        }
        WipeAll();
    }
}

public partial class Game
{
    /// <summary>測試用：下一次開新遊戲的模式、直接過一個月、把存檔改成舊版的樣子。</summary>
    public int testMode { set => newMode = value; } public void SimMonth() { day++; SagaMonth(); HistoryTick(); }
    public static string AgeSave(string js, int n)
    {
        var d = JsonUtility.FromJson<SaveData>(js); int k = WorkKinds + 2; d.owners = d.owners.Take(n).ToArray(); d.loyalty = d.loyalty.Take(n).ToArray(); d.tax = d.tax.Take(n).ToArray(); d.recruits = d.recruits.Take(n).ToArray(); d.troops = d.troops.Take(n).ToArray(); d.vaultAt = d.vaultAt.Take(n).ToArray(); d.cash = d.cash.Take(n).ToArray(); d.gov = d.gov.Take(n).ToArray(); d.plot = d.plot.Take(n).ToArray(); d.fief = d.fief.Take(n).ToArray(); d.works = d.works.Take(n * k).ToArray(); d.saga = d.dormant = d.chiefs = 0; d.clans = null; d.trainDone = false; return JsonUtility.ToJson(d);
    }

}
