using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class AutoTest
{
    /// <summary>真正的地面高度：從高處往下找名字叫 Ground 的那一層。</summary>
    static float Top(Vector3 p) { float y = -1e9f; foreach (var h in Physics.RaycastAll(new Vector3(p.x, World.H(p.x, p.z) + 30, p.z), Vector3.down, 60, Art.StaticMask)) if (h.collider.name == "Ground") y = Mathf.Max(y, h.point.y); return y; }

    /// <summary>山坡上的士兵不能陷進地底下。</summary>
    IEnumerator PartSunk()
    {
        yield return W(.5f); HUD.Close(); World.Hour = 11; P.maxHp = P.hp = 1e6f; WipeAll(); foreach (var a in G.armies) { a.n = 0; a.wait = 1e6f; } var bad = new List<(float d, Vector3 p)>(); int all = 0, deep = 0;
        foreach (var name in new[] { "張家口", "居庸關", "太原", "延安", "井岡山", "泰山" })
        {
            var s = G_Site(name); World.LandNow(s.Pos, 100); World.LandNow(s.Pos, 200); yield return null; float worst = 0; int n = 0, k = 0;
            for (float x = -190; x <= 190; x += 3) for (float z = -190; z <= 190; z += 3)
            {
                var q = World.At(s.c.x + x, s.c.y + z); if (!World.OnNav(q, 6, out var o) || Flat(o, q) > .6f) continue; float t = Top(o); if (t < -1e8f) continue; float d = t - o.y; n++; if (d > 1) { k++; bad.Add((d, o)); } worst = Mathf.Max(worst, d);
            }
            all += n; deep += k; log.Add($"INFO {name}　導航比地面低最多 {worst:0.00}　超過 1 公尺 {k}／{n}"); yield return null;
        }
        var pick = new List<Vector3>(); foreach (var b in bad.OrderByDescending(b => b.d)) { if (pick.All(q => Flat(q, b.p) > 25)) pick.Add(b.p); if (pick.Count >= 6) break; }
        log.Add($"INFO 共 {deep}／{all} 點，挑 {pick.Count} 點站人"); float most = 0, last = 0; int shotUp = 0; bool snap = false;
        foreach (var q in pick)
        {
            World.LandNow(q); P.Teleport(World.At(q.x + 14, q.z)); yield return null; var men = new List<Npc>(); for (int i = 0; i < 3; i++) { var e = G.Soldier(Fac.Bandit, q + new Vector3(i * .8f, 0, 0), null); e.JumpTo(q + new Vector3(i * .8f, 0, 0)); men.Add(e); }
            yield return W(1.5f); float w = 0; foreach (var e in men) if (e && !e.dead) w = Mathf.Max(w, Top(e.transform.position) - e.transform.position.y); most = Mathf.Max(most, w); if (!snap) { snap = true; yield return Shot("sunk_1"); }
            for (int i = 0; i < 10; i++) { yield return W(.3f); foreach (var e in men) if (e && !e.dead) { float d = Top(e.transform.position) - e.transform.position.y; last = Mathf.Max(last, d); if (d > 1.2f) shotUp++; } }
            log.Add($"INFO {q.x:0}/{q.z:0}　陷下去 {w:0.00}"); foreach (var e in men) if (e) Destroy(e.gameObject); yield return null;
        }
        // 行軍部隊的高度沿用出發的城，走到高山上才現身
        var hills = new List<Vector3>(); int miss = 0; foreach (var name in new[] { "張家口", "居庸關", "太原", "延安" }) { var s = G_Site(name); int got = 0; for (float x = -170; x <= 170 && got < 2; x += 11) for (float z = -170; z <= 170 && got < 2; z += 11) { var q = World.At(s.c.x + x, s.c.y + z); if (q.y < 16 || World.Shore(q.x, q.z) < 30 || !World.OnNav(q, 3, out _) || hills.Any(h => Flat(h, q) < 60)) continue; hills.Add(q); got++; } }
        int stuck = 0, men2 = 0; float low = 0; var army = G.armies.First(a => a.fac != Fac.Japan); foreach (var q in hills)
        {
            var old = new Vector3(q.x, 1, q.z); if (!UnityEngine.AI.NavMesh.SamplePosition(old, out _, 12, -1)) miss++; World.LandNow(q); P.Teleport(World.At(q.x + 18, q.z)); yield return null; WipeAll(); army.n = 8; army.pos = old; army.target = G_Site("張家口"); G.Materialize(army); yield return W(.6f);
            foreach (var e in army.units) if (e && !e.dead) { men2++; float d = Top(e.transform.position) - e.transform.position.y; low = Mathf.Max(low, d); if (d > 1.2f || !e.GetComponent<UnityEngine.AI.NavMeshAgent>().isOnNavMesh) stuck++; }
            if (q == hills[0]) yield return Shot("sunk_2"); foreach (var e in army.units) if (e) Destroy(e.gameObject); army.units.Clear(); army.live = false; army.n = 0; yield return null;
        }
        log.Add($"INFO 山上 {hills.Count} 處，照舊的做法有 {miss} 處會埋進山裡"); Check("行軍部隊在山上現身不會埋住", hills.Count > 3 && men2 > 20 && stuck == 0, $"{men2} 人　埋住 {stuck}　最深 {low:0.00}");
        { var q = hills[0]; P.Teleport(World.At(q.x + 18, q.z)); yield return null; var e = G.Soldier(Fac.Bandit, q, null); var ag = e.GetComponent<UnityEngine.AI.NavMeshAgent>(); ag.enabled = false; e.transform.position = q + Vector3.down * 15; float d0 = Top(e.transform.position) - e.transform.position.y; ag.enabled = true; yield return W(3.5f); float d1 = Top(e.transform.position) - e.transform.position.y; Check("已經埋住的會回到地面", d0 > 8 && d1 < .8f && ag.isOnNavMesh, $"{d0:0.0} → {d1:0.0}"); }
        Check("士兵都站在地面上", pick.Count == 0 || most < .5f && last < .8f, $"剛站上去 {most:0.00}　走動時 {last:0.00}　埋住 {shotUp} 次");
    }

    /// <summary>掉落物和馬、車疊在一起：F 撿、J 上馬，兩個都做得到。</summary>
    IEnumerator PartHeap()
    {
        yield return W(.5f); HUD.Close(); World.Hour = 11; P.maxHp = P.hp = 1e6f; WipeAll(); G.autoOn = false; foreach (var a in G.armies) { a.n = 0; a.wait = 1e6f; } P.Teleport(Wild()); yield return W(.3f); foreach (var x in Pickup.All.ToArray()) Destroy(x.gameObject); yield return null;
        var h = Horse.All.First(x => x && x.owned); void Near() { h.JumpTo(P.transform.position + P.transform.right * 1.2f); } Near(); yield return W(.4f); Check("只有馬：照舊按 F 上馬", P.prompt == "[F] 上馬" && P.alt == null, $"{P.prompt}／{P.alt}");
        Pickup Lay(float d) { var k = Pickup.Drop(Weapon.All[2], P.transform.position + P.transform.right * d); k.spent = false; return k; }
        var one = Lay(1.9f); yield return W(.3f); float dh = Vector3.Distance(P.transform.position, h.transform.position), dk = Vector3.Distance(P.transform.position, one.transform.position); Check("馬比較近也撿得到", dh < dk && P.prompt.Contains("撿起") && P.alt == "[F] 上馬", $"馬 {dh:0.0} 東西 {dk:0.0}　{P.prompt}／{P.alt}"); yield return Shot("heap_both");
        yield return Tap(KeyCode.F); yield return W(.3f); Check("按 F 撿起來，沒有上馬", !one && !P.horse && P.prompt == "[F] 上馬" && P.alt == null, $"{P.prompt}／{P.alt}");
        var two = Lay(.6f); yield return W(.3f); Check("東西比較近也能上馬", P.prompt.Contains("撿起") && P.alt == "[F] 上馬", $"{P.prompt}／{P.alt}"); yield return Tap(KeyCode.J); yield return W(.3f); Check("按 J 上馬，東西還在", P.horse == h && two); Check("騎在馬上照樣能撿", P.prompt != null && P.prompt.Contains("撿起"), P.prompt);
        P.Dismount(false); if (two) Destroy(two.gameObject); yield return W(.5f); h.JumpTo(P.transform.position + Vector3.forward * 12); var car = Vehicle.Make("Car", P.transform.position + P.transform.forward * 3, 90, false); Lay(1.5f); yield return W(.4f); Check("車和東西疊在一起也兩個都能選", P.prompt != null && P.prompt.Contains("撿起") && P.alt != null && P.alt.Contains("車"), $"{P.prompt}／{P.alt}");
        // 騎在馬上和人說話
        foreach (var x in Pickup.All.ToArray()) Destroy(x.gameObject); Destroy(car.gameObject); var c = G_Site("北京"); P.Teleport(c.Pos + new Vector3(8, 0, -8)); G.Load(c, true); while (c.filling) yield return null; var man = c.npcs.OfType<Npc>().First(n => n && n.role == Role.Merchant); P.Teleport(man.transform.position + new Vector3(2.2f, 0, 0)); yield return W(.3f); h.JumpTo(P.transform.position); P.Ride(h); yield return W(.6f);
        Check("騎在馬上有交談提示", P.horse == h && P.prompt != null && P.prompt.Contains("交談") && P.alt == "[F] 下馬", $"{P.prompt}／{P.alt}"); yield return Shot("heap_talk"); yield return Tap(KeyCode.F); yield return W(.3f); Check("按 F 就開始交談，人還在馬上", HUD.Modal && P.horse == h, HUD.LastTitle); yield return Shot("heap_menu"); HUD.Close(); yield return W(.3f);
        yield return Tap(KeyCode.J); yield return W(.4f); Check("按 J 下馬", !P.horse);
    }

    /// <summary>勢力圖：從選單打開、每座城的地塊歸自己、換主人馬上變色。</summary>
    IEnumerator PartRealm()
    {
        yield return W(.5f); HUD.Close(); World.Hour = 11; P.maxHp = P.hp = 1e6f; WipeAll(); foreach (var a in G.armies) a.wait = 1e6f; P.Teleport(Wild()); yield return W(.3f); HUD.OpenMap(1); yield return W(.3f); Check("一般地圖照舊、不上色", HUD.MapOpen && !HUD.RealmOn); HUD.Close();
        G.PauseMenu(); yield return W(.2f); yield return Shot("realm_menu"); Pick("勢力圖"); Check("選單裡打得開", HUD.RealmOn); float t0 = Time.realtimeSinceStartup, slow = 0; yield return null; while (!World.RealmReady && Time.realtimeSinceStartup - t0 < 60) { slow = Mathf.Max(slow, Time.unscaledDeltaTime); yield return null; } float used = Time.realtimeSinceStartup - t0; Check("很快就畫好", World.RealmReady && used < 25, $"{used:0.0} 秒　最慢一幀 {slow * 1000:0} 毫秒"); yield return null; yield return null; yield return W(.3f); yield return Shot("realm_all");
        var caps = World.Sites.Where(s => s.Capturable).ToList(); int right = 0; var miss = new List<string>(); foreach (var s in caps) { int k = World.RealmTest(s.c.x, s.c.y).site; if (k >= 0 && World.Sites[k].owner == s.owner) right++; else miss.Add(s.name + (k < 0 ? "無" : World.Sites[k].name)); } Check("每座城的地塊是自己的顏色", right >= caps.Count - 3, $"{right}／{caps.Count}　{string.Join("、", miss)}"); Check("海上不上色", World.RealmTest(World.MidX + World.HalfX - 60, -World.HalfZ + 60).site < 0);
        var lo = G_Site("洛陽"); var c0 = World.RealmTest(lo.c.x + 12, lo.c.y + 12).c; G.Capture(lo, Fac.Player); HUD.Close(); G.Capture(G_Site("開封"), Fac.Player); HUD.Close(); HUD.OpenRealm(); yield return null; float f0 = Time.realtimeSinceStartup; yield return null; yield return null; float re = (Time.realtimeSinceStartup - f0) * 1000; var c1 = World.RealmTest(lo.c.x + 12, lo.c.y + 12).c; Check("打下來馬上變色", !c0.Equals(c1) && c1.r > 200, $"{c0} → {c1}　重畫兩幀 {re:0} 毫秒"); yield return W(.3f); yield return Shot("realm_mine");
        int fr = Time.frameCount; float t1 = Time.realtimeSinceStartup; yield return W(1); log.Add($"INFO 開著勢力圖 {(Time.frameCount - fr) / (Time.realtimeSinceStartup - t1):0} fps"); HUD.Close(); HUD.OpenMap(); yield return null; Check("再按一般地圖不會留著顏色", !HUD.RealmOn); HUD.Close();
        // 城很多的時候，工事和鐵路的選項還是點得到
        foreach (var s in caps) { G.Capture(s, Fac.Player); s.def[Game.Barrack] = 1; s.def[0] = 2; } HUD.Close(); G.money = 9000; while (G.rails.Count < 31) { var q = G.RailPlans(); if (q.Count == 0) break; G.money = 9000; if (!G.Lay(q[0].a, q[0].b)) break; } foreach (var r in G.rails) r[2] = G.day; G.money = 9000;
        G.WorksMenu(); yield return W(.3f); Check("很多城時工事選單點得到", HUD.OptionCount >= caps.Count && HUD.ListRoom > 300, $"{HUD.OptionCount} 項　高 {HUD.ListRoom:0}"); yield return Shot("realm_works"); Pick("洛陽的工事"); yield return W(.2f); Check("進得去那座城的工事", HUD.LastTitle.Contains("洛陽"), HUD.LastTitle);
        G.RailMenu(); yield return W(.3f); Check("很多鐵路時還能修新的", G.rails.Count >= 20 && HUD.ListRoom > 300 && HUD.Find("修鐵路") >= 0, $"{G.rails.Count} 條　高 {HUD.ListRoom:0}"); yield return Shot("realm_rail"); int n0 = G.rails.Count; Pick("修鐵路"); Check("真的動工了", G.rails.Count == n0 + 1); HUD.Close();
        var hub = World.Sites[G.rails[0][0]]; P.Teleport(hub.Pos + new Vector3(8, 0, -8)); yield return W(.5f); HUD.Close(); int lost = 0; for (int k = 1; k < G.rails.Count; k++) if (k % 3 == 0) { G.rails[k][2] = G.day + 1; lost++; }      // 有的通車、有的還在施工
        G.RailMenu(); yield return W(.3f); int to0 = HUD.Find("在地圖上選城市"); Check("鐵路很多、還有施工中的，照樣坐得到車", to0 >= 0 && to0 < 3 && HUD.ListRoom > 300, $"{G.rails.Count} 條　施工中 {lost}　第 {to0 + 1} 項　高 {HUD.ListRoom:0}"); yield return Shot("realm_ride"); HUD.OpenMap(1); yield return W(.3f); yield return Shot("realm_rails"); HUD.RailsOn = false; yield return W(.2f); yield return Shot("realm_norails"); Check("地圖可以隱藏鐵路", !HUD.RailsOn && G.rails.Count > 20); HUD.RailsOn = true; HUD.Close(); G.RailMenu(); yield return W(.2f); var was = P.transform.position; Pick("在地圖上選城市"); yield return W(.3f); yield return Shot("realm_pick"); { var far = World.Sites[G.Reachable(World.Sites.IndexOf(G.Local)).OrderByDescending(k => Flat(World.Sites[k].Pos, was)).First()]; HUD.ClickMap(far.c, 40); HUD.PickOk(); } yield return W(.6f); Check("真的坐到別的城", Flat(was, P.transform.position) > 100, $"{Flat(was, P.transform.position):0} 公尺"); HUD.Close();
        HUD.Menu("測試", string.Join("\n", Enumerable.Range(0, 60).Select(k => "說明 " + k)), ("選項", null)); yield return W(.3f); Check("說明再長也留得住選項區", HUD.ListRoom > 400, $"{HUD.ListRoom:0}"); HUD.Close();
    }

    /// <summary>邀請盟友一起打日軍：會答應也會拒絕、真的走過去打、和玩家併肩攻城、存得住。</summary>
    IEnumerator PartInvite()
    {
        yield return W(.5f); HUD.Close(); World.Hour = 11; P.maxHp = P.hp = 1e6f; WipeAll(); G.money = 5000; var f = Fac.Jin; int i = (int)f; var s = G_Site("旅順"); for (int k = 1; k < (int)Fac.Japan; k++) G.rel[k] = 0; G.rel[(int)Fac.Japan] = -60; G.temper[i] = 50; G.rel[i] = 40; P.Teleport(Wild());
        Check("不是盟友請不動", G.JoinOdds(f, Fac.Japan) == 0 && !G.Invite(f, s)); G.pact[i] = true; float a = G.JoinOdds(f, Fac.Japan); G.rel[i] = 80; float b = G.JoinOdds(f, Fac.Japan); G.temper[i] = 5; float c = G.JoinOdds(f, Fac.Japan); G.temper[i] = 70; G.rel[i] = 60; Check("交情和心情影響答應的機會", b > a && c < b && a >= .05f && b <= .3f && Mathf.Abs(G.JoinOdds(f, Fac.Japan) - .2f) < .08f, $"{a:0.00} {b:0.00} {c:0.00}");
        G.OpenFaction(f); Check("外交選單看得到", HUD.Find("邀請出兵") >= 0); Pick("邀請出兵"); yield return W(.2f); yield return Shot("invite_foe"); Check("可以選打日軍", HUD.Find("一起打日軍") >= 0); Pick("一起打日軍"); yield return W(.2f); yield return Shot("invite_site"); Check("可以選城", HUD.Find("旅順") >= 0); Pick("旅順"); Check("信送出去了", G.mailTo == i && G.mailAim == World.Sites.IndexOf(s) && !HUD.Modal);
        G.Save(); G.mailTo = G.mailAim = -1; G.Load(); HUD.Close(); Check("邀請信存得住", G.mailTo == i && G.mailKind == 3 && G.mailAim == World.Sites.IndexOf(s)); P.Teleport(Wild()); float r0 = G.rel[i]; Check("會被拒絕", !G.Reply(.99f) && !G.armies.Any(x => x.join != null) && G.rel[i] >= r0 - 1.5f); yield return W(.2f); yield return Shot("invite_no"); HUD.Close(); Check("拒絕後要等下個月", !G.Invite(f, s)); G.day++;
        Check("再請一次", G.Invite(f, s) && G.Reply(0)); yield return W(.2f); yield return Shot("invite_yes"); HUD.Close(); var l = G.armies.Where(x => x.fac == f).ToList(); Check("兩支部隊都出發", l.All(x => x.join == s && x.target == s && x.n >= 8) && Game.AtWar(f, Fac.Japan), string.Join("、", l.Select(x => $"{x.lord}{x.n}")));
        G.Save(); foreach (var x in l) x.join = null; G.Load(); HUD.Close(); P.Teleport(Wild()); l = G.armies.Where(x => x.fac == f).ToList(); Check("出征存得住", l.All(x => x.join == s));
        foreach (var x in G.armies) if (x.fac != f) { x.n = 0; x.wait = 1e6f; } float d0 = l.Min(x => Flat(x.pos, s.Pos)); int t0 = s.troops, near = -1, end = -1; for (int k = 0; k < 1500 && end < 0; k++) { G.SimTick(); if (near < 0 && l.Any(x => Flat(x.pos, s.Pos) < 60)) near = k; if (l.All(x => x.join == null)) end = k; } HUD.Close(); Check("真的走到城外開打", near >= 0 && (s.owner == f || s.troops < t0 || l.Sum(x => x.n) < 20), $"原本距離 {d0:0}　{near} 秒到　{end} 秒結束　{Factions.Name[(int)s.owner]}　剩 {string.Join("、", l.Select(x => x.n))}");
        { int lv = G.level, m0 = G.money; G.level = 1; int p1 = G.PeaceCost; G.level = 40; int p40 = G.PeaceCost; G.level = 500; int top = G.PeaceCost; G.level = 10; G.rel[(int)Fac.Gui] = -60; G.money = G.PeaceCost - 1; G.MakePeace(Fac.Gui); bool poor = Game.AtWar(Fac.Player, Fac.Gui); G.money = G.PeaceCost; G.MakePeace(Fac.Gui); Check("和解金看等級", p1 == 2000 && p40 == 21500 && top == 50000 && poor && !Game.AtWar(Fac.Player, Fac.Gui) && G.money == 0, $"{p1} {p40} {top}"); G.level = lv; G.money = m0; }      // 玩家自己攻城，盟友趕到就併進來
        if (s.owner != Fac.Japan) { G.Capture(s, Fac.Japan); HUD.Close(); } s.calm = 0; G.day += 3; G.pact[i] = true; G.rel[i] = 70; G.rel[(int)Fac.Japan] = -60; Check("過兩個月可以再請", G.Invite(f, s) && G.Reply(0)); HUD.Close(); G.testAssault = true; P.Teleport(World.At(s.c.x + 8, s.c.y - s.half - 46)); G.Load(s, true); yield return W(.5f); bool go = G.Assault(s); HUD.Close(); l = G.armies.Where(x => x.fac == f).ToList(); foreach (var x in l) { x.live = false; x.n = 14; x.pos = s.Pos + new Vector3(0, 0, 300); } float w0 = Time.time; while (l.Any(x => x.join != null) && Time.time - w0 < 8) yield return null; Check("趕到就和你一起攻城", go && G.battle != null && G.battle.aid == f && l.All(x => x.join == null && x.n == 0), $"還在排隊 {G.battle?.help}"); yield return W(6); yield return Shot("invite_siege"); Check("城外看得到盟軍", Actor.All.OfType<Npc>().Count(n => !n.dead && n.fac == f && Flat(n.transform.position, s.Pos) < 260) >= 6, $"{Actor.All.OfType<Npc>().Count(n => !n.dead && n.fac == f)}"); G.testAssault = false;
    }

    /// <summary>沙丘和高原：導航面離看得到的地面多遠；部隊現身、行軍、打仗時有沒有人埋在地下或浮在天上。</summary>
    IEnumerator PartDune()
    {
        yield return W(.5f); HUD.Close(); World.Hour = 11; P.maxHp = P.hp = 1e6f; WipeAll(); foreach (var a in G.armies) { a.n = 0; a.wait = 1e6f; }
        foreach (var name in part == "dune" ? new[] { "吐魯番村", "和闐" } : part == "dune2" ? new[] { "迪化", "伊犁" } : new[] { "西寧", "延安" })
        {
            var s = World.Sites.FirstOrDefault(k => k.name == name) ?? World.Sites.FirstOrDefault(k => k.name.StartsWith(name.Substring(0, 2))); if (s == null) { log.Add("INFO 沒有 " + name); continue; } World.LandNow(s.Pos, 100); World.LandNow(s.Pos, 200); yield return null; float low = 0, high = 0; int n = 0, k1 = 0, k2 = 0;
            for (float x = -190; x <= 190; x += 4) for (float z = -190; z <= 190; z += 4) { var q = World.At(s.c.x + x, s.c.y + z); if (!World.OnNav(q, 6, out var o) || Flat(o, q) > .6f) continue; float t = Top(o); if (t < -1e8f) continue; float d = t - o.y; n++; if (d > .6f) k1++; if (d < -.6f) k2++; low = Mathf.Max(low, d); high = Mathf.Max(high, -d); }
            // 讓一支部隊從外面走過來，邊走邊量每個人
            var ar = G.armies.First(a => a.fac == (s.owner == Fac.Jin ? Fac.Feng : Fac.Jin)); P.Teleport(World.At(s.c.x, s.c.y - s.half - 70)); yield return null; int bury = 0, fly = 0, all = 0; float wb = 0, wf = 0; string who = "";
            for (int side = 0; side < 2; side++)
            {
                var from = s.Pos + Quaternion.Euler(0, 150, 0) * Vector3.forward * 165; if (World.Shore(from.x, from.z) < 24) continue; Npc.oldFeet = side == 0; ar.live = false; ar.n = 14; ar.pos = new Vector3(from.x, side == 0 ? 0 : 60, from.z); ar.target = s; G.Materialize(ar); var away = (from - s.Pos).normalized; P.Teleport(World.At(from.x + away.x * 12, from.z + away.z * 12)); P.TestLook(Quaternion.LookRotation(-away).eulerAngles.y, 14); yield return W(1.5f); var cam = Camera.main; Time.timeScale = 3; float t0 = Time.time;
                while (Time.time - t0 < 20) { foreach (var u in ar.units) { if (!u || u.dead) continue; var vp = cam.WorldToViewportPoint(u.transform.position + Vector3.up); if (vp.z < 1 || vp.x < .05f || vp.x > .95f || vp.y < 0 || vp.y > 1) continue; float y = u.transform.position.y, g = Top(u.transform.position); if (g < -1e8f) continue; all++; if (g - y > .7f) { bury++; if (g - y > wb) { wb = g - y; who = $"{u.name} {u.transform.position}"; } } if (y - g > .9f) { fly++; wf = Mathf.Max(wf, y - g); } } yield return null; }
                Time.timeScale = 1; yield return Shot($"dune_{side}_{World.Sites.IndexOf(s)}"); foreach (var u in ar.units) if (u) Destroy(u.gameObject); ar.units.Clear(); ar.live = false; ar.n = 0; yield return null; log.Add($"INFO {s.name} {(side == 0 ? "舊" : "新")}　埋 {bury} 最深 {wb:0.0}　浮 {fly} 最高 {wf:0.0}／{all}　{who}"); if (side == 0) { bury = fly = all = 0; wb = wf = 0; who = ""; }
            }
            log.Add($"INFO {s.name}　導航低於地面最多 {low:0.0}（{k1}）　高於地面最多 {high:0.0}（{k2}）／{n}"); Check($"{s.name}沒有人埋住或浮空", bury < all * .003f && fly < all * .003f, $"{bury + fly}／{all}");
        }
    }

    /// <summary>敵將：擒獲、停擺、提拔新人、三題招降、贖金、放走、處決、存檔、守城。</summary>
    /// <summary>日本、朝鮮、台灣的六座大城：看建築、量幀數、試三個城門走得進公署。</summary>
    IEnumerator PartEast()
    {
        P.maxHp = P.hp = 1e6f; World.Hour = 10; yield return W(.5f); var names = new[] { "東京", "大阪", "福岡", "台北", "京城", "平壤" };
        foreach (var n in names)
        {
            var s = World.Sites.First(q => q.name == n); float B = s.half; Check(n + "是大城", s.Size == 2, $"{B}"); World.OnNav(s.Pos, 6, out var mid); string bad = "";
            foreach (var d in new[] { Vector3.forward, Vector3.right, Vector3.left }) { var path = new UnityEngine.AI.NavMeshPath(); if (!World.OnNav(World.At(s.c.x + d.x * (B + 40), s.c.y + d.z * (B + 40)), 8, out var a) || !UnityEngine.AI.NavMesh.CalculatePath(a, mid, UnityEngine.AI.NavMesh.AllAreas, path) || path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) bad += d; }
            Check(n + "三個城門都走得進去", bad == "", bad); float lo = 99; for (int a = -4; a <= 4; a++) for (int b = -4; b <= 4; b++) lo = Mathf.Min(lo, World.Shore(s.c.x + a * (B + 20) / 4, s.c.y + b * (B + 20) / 4)); Check(n + "整座城在陸地上", lo > 20, $"{lo:0}");
            float tilt = 0; foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) tilt = Mathf.Max(tilt, Mathf.Abs(World.H(s.c.x + a * B, s.c.y + b * B) - s.Pos.y)); Check(n + "城角地面是平的", tilt < 1.2f, $"{tilt:0.00}");
            P.Teleport(World.At(s.c.x, s.c.y + 8)); yield return W(1.2f); HUD.Close(); var cam = Camera.main; P.enabled = false;
            foreach (var (k, from, to) in new[] { ("east_", new Vector3(26, 42, -B - 6), new Vector3(-10, 0, 22)), ("east2_", new Vector3(2, 2.4f, 8), new Vector3(0, 5, 60)), ("east3_", new Vector3(-37, 9, 2), new Vector3(-37, 9, 36)) }) { cam.transform.position = s.Pos + from; cam.transform.rotation = Quaternion.LookRotation(to - from); yield return W(.5f); yield return Shot(k + n); }
            P.enabled = true;
            int f0 = Time.frameCount; float t0 = Time.realtimeSinceStartup; yield return W(1.5f); Debug.Log($"INFO {n} {(Time.frameCount - f0) / (Time.realtimeSinceStartup - t0):0} fps 守軍 {s.garrison.Count}");
        }
    }
    /// <summary>存檔檔案：匯出、匯入、壞檔擋下、線上版存的電腦版讀得到。網頁由外面的程式按按鈕。</summary>
    IEnumerator PartFile()
    {
        yield return W(.5f); HUD.Close(); P.Teleport(Wild()); yield return W(.3f); G.day = 30; G.Capture(G_Site("洛陽"), Fac.Player); HUD.Close(); G.money = 7654; for (int i = 0; i < 6; i++) G.Recruit(Fac.Player); yield return W(.2f); int men = G.party.Count; string text = G.FileText; Game.TestDir = System.IO.Path.Combine(Application.persistentDataPath, "test_files"); Check("檔案不大", text.Length < 400000, $"{text.Length / 1024} KB");
        G.SaveMenu(); yield return W(.2f); Check("存檔選單有存成檔案", HUD.Find("存成檔案") >= 0); yield return Shot("file_save"); Pick("存成檔案"); yield return W(Web.On ? 6 : .3f); yield return Shot("file_saved");
        G.money = 1; HUD.Close(); G.LoadMenu(); yield return W(.2f); Check("讀檔選單有從檔案讀取", HUD.Find("從檔案讀取") >= 0); Pick("從檔案讀取");
        if (Web.On) { float t = 0; while (HUD.Find("存檔 3") < 0 && t < 25) { t += Time.unscaledDeltaTime; yield return null; } } else { yield return W(.2f); yield return Shot("file_list"); Check("電腦版列出下載資料夾的檔案", HUD.Find("民國十三年六月") >= 0 && HUD.Find("7654") >= 0); Pick("7654"); }
        Check("讀到檔案，問要放哪一欄", HUD.Find("存檔 3") >= 0); yield return W(.2f); yield return Shot("file_slot"); if (HUD.Find("存檔 3") >= 0) Pick("存檔 3"); yield return W(.1f); if (HUD.Find("確定蓋掉") >= 0) Pick("確定蓋掉"); yield return W(.4f); HUD.Close(); Check("接著那份進度玩", G.money == 7654 && G.day == 30 && G.slot == 3 && G_Site("洛陽").owner == Fac.Player && G.party.Count == men, $"{G.money} 大洋　{G.day}　部下 {G.party.Count}/{men}");
        foreach (var bad in new[] { "", "hello", "{}", "{\"money\":5}", text.Substring(0, text.Length / 2) }) { G.TakeFile(bad); Check("壞檔不會讀進來", HUD.LastTitle.Contains("讀不到") && G.money == 7654); }
        HUD.Close(); string got = System.IO.Path.Combine(Application.persistentDataPath, "test_from_web.sav"); if (!Web.On && System.IO.File.Exists(got)) { G.TakeFile(System.IO.File.ReadAllText(got)); Pick("存檔 4"); yield return W(.1f); if (HUD.Find("確定蓋掉") >= 0) Pick("確定蓋掉"); yield return W(.4f); Check("線上版下載的檔案，電腦版接得下去", G.money == 7654 && G.slot == 4 && G_Site("洛陽").owner == Fac.Player && G.party.Count == men, $"{G.money}　{G.party.Count}"); HUD.Close(); }
        if (!Web.On && System.IO.Directory.Exists(Game.TestDir)) System.IO.Directory.Delete(Game.TestDir, true);
    }
    /// <summary>日軍前期在自己領地打的野戰：三地的對手、地點、選邊、打完不動城池、抗戰後不再出現。</summary>
    IEnumerator PartSkirmish()
    {
        yield return W(.5f); HUD.Close(); P.maxHp = P.hp = 1e6f; World.Hour = 10; G.day = 5; foreach (var a in G.armies) a.wait = 1e6f; int owned = World.Sites.Count(s => s.owner == Fac.Japan);
        foreach (var (city, who) in new[] { ("旅順", "馬賊"), ("平壤", "朝鮮獨立軍"), ("台北", "原住民抗日隊") })
        {
            var s = G_Site(city); G.battle = null; P.Teleport(s.Pos + new Vector3(8, 0, -8)); yield return W(.3f); int ok = 0; string at = ""; for (int i = 0; i < 6; i++) { G.battle = null; if (G.StartSkirmish(1) && G.battle.site == null && World.Shore(G.battle.pos.x, G.battle.pos.z) > 20) { ok++; at += $" {G.battle.name}/{G.battle.foe}"; } } Check(city + "附近找得到戰場", ok == 6 && at.Contains(who), at);
        }
        Check("日本本土沒有", World.Sites.Where(s => s.East == 1).All(s => G.RebelsAt(s) == null)); G.allegiance = Fac.Japan; G.rel[(int)Fac.Japan] = 60; int n = 0; for (int i = 0; i < 40; i++) { G.SimBattle(); if (G.battle != null && G.battle.foe != null) n++; } Check("替日軍打仗時大多接到這種仗", n > 24, $"{n}/40"); G.allegiance = Fac.Player; P.Teleport(G_Site("成都").Pos + Vector3.right * 6); n = 0; for (int i = 0; i < 20; i++) { G.SimBattle(); if (G.battle != null && G.battle.foe != null) n++; } Check("離日軍領地遠的人不會被打擾", n == 0, $"{n}/20");
        G.allegiance = Fac.Japan; var t = G_Site("平壤"); P.Teleport(t.Pos + new Vector3(8, 0, -8)); G.battle = null; Check("開戰", G.StartSkirmish(1)); var g = G.battle; HUD.OpenMap(4); yield return W(.3f); yield return Shot("skirmish_map"); HUD.Close(); P.Teleport(g.pos + Vector3.Cross(Vector3.up, g.dir) * 40); float w0 = Time.time; while (!HUD.Modal && Time.time - w0 < 6) yield return null; Check("跳出選邊", HUD.Find("幫助日") >= 0 && HUD.Find("幫助" + g.foe) >= 0, HUD.LastTitle + " " + g.foe); yield return W(.2f); yield return Shot("skirmish_ask"); float br = G.rel[(int)Fac.Bandit], jr = G.rel[(int)Fac.Japan]; int cash = G.money; Pick("幫助日"); g.muster = 1; yield return W(5); P.TestLook(0, 8); yield return Shot("skirmish_fight"); Check("兩軍都上場", g.ua.Count >= 6 && g.ub.Count >= 6 && g.tanks == 0, $"{g.ua.Count} 對 {g.ub.Count}"); Check("幫日軍不會得罪馬賊", Mathf.Abs(G.rel[(int)Fac.Bandit] - br) < .1f);
        g.rb = 0; foreach (var u in g.ub.ToArray()) if (u) u.Damage(9999, P, u.Chest, Vector3.forward); w0 = Time.time; while (G.battle == g && Time.time - w0 < 8) yield return null; Check("打贏有賞、日軍好感上升", G.battle != g && G.money > cash + 200 && G.rel[(int)Fac.Japan] > jr, $"{G.money - cash} 大洋　好感 +{G.rel[(int)Fac.Japan] - jr:0}"); HUD.Close(); Check("沒有城池易手", World.Sites.Count(s => s.owner == Fac.Japan) == owned);
        G.allegiance = Fac.Player; G.rel[(int)Fac.Bandit] = -60; G.rel[(int)Fac.Japan] = 0; G.battle = null; G.StartSkirmish(0); g = G.battle; P.Teleport(g.pos + Vector3.Cross(Vector3.up, g.dir) * 40); w0 = Time.time; while (!HUD.Modal && Time.time - w0 < 6) yield return null; Check("沒選邊前獨立軍不打你", g.ub.Count > 0 && g.ub.All(u => !Game.Hostile(u, P))); Pick("幫助" + g.foe); Check("也能幫獨立軍", g.side == 1 && g.ub.Where(u => u).All(u => !Game.Hostile(u, P)) && g.ua.Where(u => u).All(u => Game.Hostile(u, P))); G.StopBattle(); HUD.Close();
    }
    IEnumerator PartGeneral()
    {
        yield return W(.5f); HUD.Close(); World.Hour = 11; P.maxHp = P.hp = 1e6f; WipeAll(); G.money = 1000; foreach (var x in G.armies) { x.n = 0; x.wait = 1e6f; } P.Teleport(Wild()); yield return W(.3f);
        IEnumerator Catch(Army a) { G.rel[(int)a.fac] = -60; a.vacant = 0; a.n = 4; a.live = false; a.pos = P.transform.position + new Vector3(0, 0, 25); G.Materialize(a); yield return null; foreach (var u in a.units) u.enabled = false; a.units[0].Damage(99999, P, a.units[0].Chest, Vector3.forward); yield return null; foreach (var u in a.units.ToList()) if (u && !u.dead) u.Damage(99999, P, u.Chest, Vector3.forward); }
        var ar = G.armies.First(x => x.fac == Fac.Jin); string who = ar.lord; int m0 = G.money; yield return Catch(ar); Check("打倒敵將變俘虜", G.captives.Count == 1 && G.captives[0].name == who && ar.lord != who && G.money - m0 < 200, who); WipeAll(); float t0 = Time.time; while (!HUD.Modal && Time.time - t0 < 8) yield return null; Check("打完就帶來見你", HUD.LastTitle == who && HUD.Find("招降") == 0 && HUD.Find("贖金") >= 0 && HUD.Find("處決") >= 0); yield return W(.2f); yield return Shot("gen_menu"); HUD.Close();
        ar.wait = 0; for (int k = 0; k < 200; k++) G.SimTick(); HUD.Close(); Check("少了將領就不出兵", ar.n == 0); G.Codex(); Check("資料庫找得到俘虜", HUD.Find("俘虜的敵將") >= 0); Pick("俘虜的敵將"); Pick(who); Pick("招降"); yield return W(.2f); yield return Shot("gen_quiz"); Check("每題三個選項", HUD.OptionCount == 3); HUD.Choose((G.quizRight + 1) % 3); Check("答錯要等下個月", G.captives.Count == 1 && G.captives[0].ask == G.day + 1); HUD.Close(); G.CaptiveMenu(G.captives[0]); HUD.Choose(0); Check("這個月不能再談", HUD.LastTitle == who && HUD.Find("贖金") >= 0); HUD.Close();
        G.Save(); G.captives.Clear(); ar.vacant = 0; G.Load(); HUD.Close(); Check("俘虜存得住", G.captives.Count == 1 && G.captives[0].name == who && ar.vacant > 0); G.day++; G.SimTick(); HUD.Close(); Check("下個月提拔新將領", ar.vacant == 0 && ar.lord != who && ar.lord.Length >= 2 && ar.lord != "代理將領", ar.lord); string fresh = ar.lord; int led0 = 0; for (int k = 0; k < 200; k++) { G.SimTick(); led0 = Mathf.Max(led0, ar.n); } HUD.Close(); Check("新將領帶兵出來", led0 > 0, $"{led0}");
        P.Teleport(Wild()); yield return null; G.CaptiveMenu(G.captives[0]); Pick("招降"); for (int k = 0; k < 3; k++) { HUD.Choose(G.quizRight); yield return null; } yield return W(.3f); yield return Shot("gen_join"); var h = G.Heroes.Last(); Check("答對三題就加入", G.captives.Count == 0 && G.Heroes.Length == 7 && h.name == who && h.joined && h.npc && G.party.Contains(h.npc)); HUD.Close(); G.HeroMenu(h); Check("能帶兵守城", HUD.Find("讓他帶兵") >= 0 && HUD.Find("派他去保護城鎮") >= 0 && HUD.Find("讓他離開") >= 0); yield return W(.2f); yield return Shot("gen_hero"); HUD.Close(); h.npc.enabled = false; h.npc.transform.position = P.transform.position + P.CamForward * 3.2f + Quaternion.Euler(0, 90, 0) * P.CamForward * 1.4f; h.npc.transform.rotation = Quaternion.LookRotation(-P.CamForward); yield return W(.4f); yield return Shot("gen_look"); h.npc.enabled = true;
        for (int k = 0; k < 6; k++) G.Recruit(Fac.Jin); h.level = 5; h.points = 3; var key = Game.KeyOf(G.party.First(n => n.unit != null).unit); G.Assign(h, key, 5); int led = G.LedBy(h); G.Save(); G.Load(); HUD.Close(); yield return null; h = G.Heroes.Last(); Check("降將存得住", G.Heroes.Length == 7 && h.name == who && h.joined && h.level == 5 && G.LedBy(h) == led && led == 5 && ar.lord == fresh, $"{G.Heroes.Length} {h.name} 等級 {h.level} 帶 {G.LedBy(h)}");
        var s = G_Site("洛陽"); G.Capture(s, Fac.Player); HUD.Close(); int cap = Game.TroopCap(s); G.Station(h, s); Check("鎮守後守軍上限變高", Game.TroopCap(s) > cap && h.guard == s, $"{cap} → {Game.TroopCap(s)}"); G.Save(); G.Load(); HUD.Close(); h = G.Heroes.Last(); Check("鎮守存得住", h.guard == s && h.squad.Count == 5); HUD.OpenLore(); yield return W(.2f); HUD.Close();
        var b = G.armies.First(x => x.fac == Fac.Gui); string gui = b.lord; yield return Catch(b); WipeAll(); m0 = G.money; float r0 = G.rel[(int)Fac.Gui]; G.CaptiveMenu(G.captives[0]); Pick("換贖金"); Check("贖金到手、他回去帶兵", G.money == m0 + 200 && G.captives.Count == 0 && b.lord == gui && b.vacant == 0); yield return Catch(b); WipeAll(); r0 = G.rel[(int)Fac.Gui]; G.CaptiveMenu(G.captives[0]); Pick("放他走"); Check("放走加關係", G.rel[(int)Fac.Gui] > r0 && G.captives.Count == 0 && b.lord == gui); yield return Catch(b); WipeAll(); r0 = G.rel[(int)Fac.Gui]; G.CaptiveMenu(G.captives[0]); Pick("處決"); Check("處決要先確認", G.captives.Count == 1); Pick("處決"); Check("處決後不再回來", G.captives.Count == 0 && b.lord != gui && b.vacant > 0 && G.rel[(int)Fac.Gui] < r0); HUD.Close();
        G.NewGame(1); yield return W(.5f); HUD.Close(); Check("新遊戲沒有降將和俘虜", G.Heroes.Length == 6 && G.captives.Count == 0 && ar.lord == who);
    }
}
