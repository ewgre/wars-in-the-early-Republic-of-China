using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>自動測試：MinguoRider.exe -autotest -out 資料夾 [-part a|b|c|d|e|f|g|h]。a 測操作與畫面，b 測招兵、法規與謀生，c 測傳奇、存檔、征戰與統一，d 測復活、裝備、導航、仇恨、國力平衡，e 測大會戰，f 測存檔欄位與開新遊戲，g 測昏迷獲救與物品庫，h 測換裝外觀、派系特色與新武器。</summary>
public class AutoTest : MonoBehaviour
{
    public static bool Running;
    readonly List<string> log = new List<string>(); string dir = "."; int fail, errors; string part { get => Part; set => Part = value; } public static string Part = "a";

    void Awake()
    {
        Running = true; Application.runInBackground = true; QualitySettings.vSyncCount = 0;
        var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-out"); if (i >= 0) dir = a[i + 1]; i = Array.IndexOf(a, "-part"); if (i >= 0) part = a[i + 1];
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Exception || t == LogType.Error) { if (errors++ < 12) log.Add("ERROR " + m + " | " + st.Split('\n').FirstOrDefault()); } };
        StartCoroutine(Guard(part == "a" ? PartA() : part == "b" ? PartB() : part == "c" ? PartC() : part == "d" ? PartD() : part == "e" ? PartE() : part == "f" ? PartF() : part == "g" ? PartG() : PartH()));
    }

    IEnumerator Guard(IEnumerator e)
    {
        float t0 = Time.realtimeSinceStartup;
        while (true)
        {
            object cur;
            try { if (!e.MoveNext()) break; cur = e.Current; } catch (Exception x) { log.Add("CRASH " + x); fail++; break; }
            if (Time.realtimeSinceStartup - t0 > 100) { log.Add("TIMEOUT"); fail++; break; }
            yield return cur;
        }
        log.Add($"RESULT part={part} fail={fail} errors={errors} seconds={Time.realtimeSinceStartup - t0:0}");
        File.WriteAllLines(Path.Combine(dir, $"test_{part}.txt"), log); Application.Quit(fail + errors > 0 ? 1 : 0);
    }

    void Check(string n, bool ok, string d = "") { log.Add((ok ? "PASS " : "FAIL ") + n + "  " + d); if (!ok) fail++; }
    IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(dir, n + ".png")); yield return null; yield return null; }
    static WaitForSecondsRealtime W(float s) => new WaitForSecondsRealtime(s);
    static Vector3 A(float x, float z) => World.At(x - 200, z);
    static Npc OfficerOf(Fac f) { var c = World.Sites.First(s => s.kind == SiteKind.Town && s.owner == f); Game.I.Load(c, true); return Actor.All.OfType<Npc>().First(n => n.role == Role.Officer && n.site == c && !n.dead); }
    Player P => Player.I; Game G => Game.I;

    IEnumerator PartA()
    {
        log.Add($"INFO 啟動到可玩 {Time.realtimeSinceStartup:0.0} 秒"); yield return W(1);
        Check("navmesh", World.Sites.All(s => World.OnNav(s.Pos + Vector3.right * 4, 3, out _)));
        var path = new UnityEngine.AI.NavMeshPath(); World.OnNav(World.Sites[0].Pos + Vector3.right * 4, 3, out var c0);
        foreach (var s in World.Sites.Skip(1)) { World.OnNav(s.Pos + Vector3.right * 4, 3, out var b); UnityEngine.AI.NavMesh.CalculatePath(c0, b, -1, path); Check("路徑 縣城→" + s.name, path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete); }
        P.TestLook(150, 10); yield return W(.8f); yield return Shot("a1_village");
        P.TestLook(20, 8); yield return W(.5f); yield return Shot("a1b_village");
        // 騎馬
        var h = Horse.All.First(x => x.owned); P.Ride(h); var p0 = h.transform.position; h.transform.rotation = Quaternion.LookRotation(A(-85, -2) - h.transform.position); h.transform.eulerAngles = new Vector3(0, h.transform.eulerAngles.y, 0);
        P.TestLook(h.transform.eulerAngles.y + 35, 12); P.testRide = true; yield return W(2.6f); yield return Shot("a2_ride"); yield return W(1); P.testRide = false;
        Check("騎馬前進", Vector3.Distance(p0, h.transform.position) > 18, $"{Vector3.Distance(p0, h.transform.position):0} 公尺 速度 {h.speed:0.0}");
        P.Dismount(false); Check("下馬", !P.horse && World.OnNav(P.transform.position, 1.5f, out _));
        // 縣城
        P.Teleport(A(0, 36)); P.TestLook(180, 4); yield return W(2); yield return Shot("a3_street");
        var fl = World.Sites[0].cloth.GetComponent<Renderer>().bounds; Check("旗面張開", fl.size.y > 1.2f && fl.size.x + fl.size.z > 2 && fl.min.y > World.Sites[0].FlagPos.y + 5, $"{fl.size}"); P.Teleport(A(3, 22)); P.TestLook(180, -10); yield return W(.6f); yield return Shot("a3b_flag");
        {   // 旗面真的畫在畫面上：開關旗面，比較同一點的像素
            P.Teleport(A(3, 9)); P.TestLook(160, -45); yield return W(.6f); var r = World.Sites[0].cloth.GetComponent<Renderer>(); var px = new Color[2];
            for (int k = 0; k < 2; k++) { r.enabled = k == 0; yield return null; yield return new WaitForEndOfFrame(); var v = Camera.main.WorldToScreenPoint(r.bounds.center); var tx = new Texture2D(1, 1, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(Mathf.Clamp(v.x, 0, Screen.width - 1), Mathf.Clamp(v.y, 0, Screen.height - 1), 1, 1), 0, 0); tx.Apply(); px[k] = tx.GetPixel(0, 0); }
            r.enabled = true; yield return null; yield return Shot("a3c_flag"); Check("旗面看得見", Mathf.Abs(px[0].r - px[1].r) + Mathf.Abs(px[0].g - px[1].g) + Mathf.Abs(px[0].b - px[1].b) > .15f, $"{px[0]} / {px[1]}");
        }
        P.Teleport(A(10, 78)); P.TestLook(200, 2); yield return W(.7f); yield return Shot("a4_gate");
        P.Teleport(A(-37, 22)); P.TestLook(-25, 2); yield return W(.7f); yield return Shot("a5_mansion");
        P.TestLook(160, 5); P.Teleport(A(3, 27)); yield return W(1.2f);
        int f0 = Time.frameCount; float r0 = Time.realtimeSinceStartup; yield return W(2); float fps = (Time.frameCount - f0) / (Time.realtimeSinceStartup - r0);
        Check("縣城幀率", fps > 40, $"{fps:0} fps @ {Screen.width}x{Screen.height}");
        // 開車
        foreach (var q in Vehicle.All.Where(v => v.traffic).ToArray()) Destroy(q.gameObject);
        P.Teleport(A(70, 3)); var car = Vehicle.Make("Car", new Vector3(-125, 0, -1.7f), 90, false); yield return W(1); P.EnterVehicle(car); var q0 = car.transform.position; car.enabled = true;
        drive = car; yield return W(2.4f); yield return Shot("a6_car"); drive = null;
        Check("開車前進", car.transform.position.x - q0.x > 12, $"{car.transform.position.x - q0.x:0} 公尺 速度 {car.Speed:0.0} 直立 {car.transform.up.y:0.00}"); Check("車身直立", car.transform.up.y > .8f);
        P.ExitVehicle(); yield return W(3); var tr = Vehicle.All.Where(v => v.traffic).ToList(); Check("路上有 AI 車輛行駛", tr.Any(v => v.rb.linearVelocity.magnitude > 1 || Vector3.Distance(v.transform.position, new Vector3(9999, 0, 0)) > 12), string.Join(",", tr.Select(v => $"{v.transform.position.x:0}/{v.transform.position.z:0}")));
        // 近戰、射擊、傘騎
        P.Teleport(A(-60, -40)); P.TestLook(0, 8); yield return W(.3f);
        var foe = Npc.Make("Japan", Fac.Japan, P.transform.position + Vector3.forward * 1.7f, Weapon.Dadao); foe.transform.position = P.transform.position + Vector3.forward * 1.6f; float hp = foe.hp; for (int q = 0; q < 5 && foe.hp >= hp; q++) { P.TestAttack(0); yield return W(.35f); if (q == 0) yield return Shot("a7_wind"); P.TestRelease(); yield return W(1); }      // 敵人有機會格擋，多砍幾刀
        Check("近戰命中", foe.hp < hp, $"{hp}->{foe.hp:0}");
        P.PickUp(Weapon.Rifle); float hp2 = foe.hp; if (!foe.dead) P.TestFire(foe.Chest); yield return null; Check("射擊命中", foe.hp < hp2 || foe.dead); foe.Damage(999, P, foe.Chest, Vector3.forward); yield return null; Check("持械者死亡掉武器", Pickup.All.Any(k => Vector3.Distance(k.transform.position, foe.transform.position) < 3));
        for (int i = 0; i < 5; i++) G.Recruit(Fac.Zhi, 2); foreach (var u in G.party) { UnityEngine.AI.NavMesh.SamplePosition(u.transform.position, out var uh, 2, -1); if (uh.position.y > World.H(uh.position.x, uh.position.z) + 1.5f) Check("士兵不在牆上", false); } for (int i = 0; i < 3; i++) { G.Recruit(Fac.Feng); G.Recruit(Fac.Gui); }
        P.Teleport(A(-85, -5)); P.TestLook(170, 6); yield return W(3); yield return Shot("a8_guard");
        float hov = 0; int hn = 0; foreach (var u in Actor.All) if (!u.dead && !u.Mounted && Vector3.Distance(u.transform.position, P.transform.position) < 100 && Physics.Raycast(u.transform.position + Vector3.up, Vector3.down, out var gh, 4, Art.StaticMask)) { hov = Mathf.Max(hov, Mathf.Abs(gh.distance - 1)); hn++; } Check("腳貼地面", hn > 5 && hov < .12f, $"{hn} 人 最大差 {hov:0.00} 公尺");
        P.Teleport(G_Site("桂山碉寨").Pos + new Vector3(38, 0, 45)); P.TestLook(208, -6); World.Hour = 16.8f; yield return W(1); yield return Shot("a9_diaolou");
        World.Hour = 23; P.Teleport(A(0, 30)); P.TestLook(180, 3); yield return W(1); yield return Shot("a10_night");
        G.SetWaypoint(World.At(600, -480)); HUD.OpenMap(1); yield return W(.3f); yield return Shot("a11_map"); HUD.OpenMap(); yield return W(.3f); yield return Shot("a11b_map"); HUD.Close(); G.LordMenu(); yield return W(.3f); yield return Shot("a12_menu"); HUD.Close();
    }
    static void OfficerlessLoad(Fac f) => Game.I.Load(World.Sites.First(s => s.owner == f && s.kind == SiteKind.Fort), true);
    static Site G_Site(string n) => Game.SiteOf(n);
    Vehicle drive; void LateUpdate() { if (drive) drive.Input(1, 0, false); }
    void FixedUpdate() { if (drive) drive.Input(1, 0, false); }

    void Clear(Site s) { foreach (var a in Actor.All.OfType<Npc>().ToArray()) if (!a.dead && a.fac == s.owner && Vector3.Distance(a.transform.position, s.Pos) < 60) a.Damage(99999, P, a.Chest + Vector3.up * 3, Vector3.up); }

    IEnumerator PartB()
    {
        yield return W(.5f); P.maxHp = P.hp = 1e6f;
        // 各派招兵
        G.money = 90000; for (var f = Fac.Zhi; f <= Fac.Red; f++) { var o = OfficerOf(f); G.Talk(o); int k = G.party.Count; int bi = HUD.Find("步兵"); if (bi >= 0) HUD.Choose(bi); Check($"{Factions.Name[(int)f]}城內招普通兵", G.party.Count == k + 1 && !G.party.Last().elite && HUD.Find("傘騎") < 0 && HUD.Find("精兵") < 0); HUD.Close(); if (k > 8) { foreach (var u in G.party) Destroy(u.gameObject); G.party.Clear(); } }
        G.money = 5000; var el = Actor.All.OfType<Npc>().First(n => n.role == Role.Elder); G.Talk(el); HUD.Choose(0); Check("村莊招精兵", G.party.Last().elite && G.party.Last().maxHp > 150, G.party.Last().w.name); G.AddRel(Fac.Zhi, 40); G.Talk(el); int pi = HUD.Find("傘騎"); if (pi >= 0) HUD.Choose(pi); Check("村莊招傘騎衛隊", G.party.Last().kind == 2 && G.party.Last().Mounted); HUD.Close();
        Check("12 國與傳奇分散", G.legends.Count == 12 && G.legends.Select(l => l.site.owner).Distinct().Count() == 12); Check("各國將領部隊", G.armies.Count == 24);
        P.Teleport(A(150, 60)); yield return null; Check("城外遭遇", G.Encounter(true) && G.Encounter(false)); foreach (var x in Actor.All.OfType<Npc>().Where(n => n.fac == Fac.Bandit).ToArray()) Destroy(x.gameObject);
        // 法規與通緝分開計算
        P.Teleport(A(4, 25)); yield return null; yield return null; var town = World.Sites[0]; G.Load(town, true); Check("轄區", G.Juris == Fac.Zhi); World.Hour = 23.5f; HUD.Close();
        var cop = Actor.All.OfType<Npc>().First(n => n.fac == Fac.Police && n.homeSite == town && n.role == Role.None); P.Teleport(cop.transform.position + Vector3.right * 6);
        Time.timeScale = 4; yield return new WaitForSeconds(14); Check("宵禁被通緝", G.Stars > 0, "星數 " + G.Stars); G.Crime(200, "測試"); yield return new WaitForSeconds(12); Time.timeScale = 1;
        Check("警察前來追捕", Actor.All.OfType<Npc>().Count(n => n.fac == Fac.Police && n.target == P) >= 2, "追捕人數 " + Actor.All.OfType<Npc>().Count(n => n.fac == Fac.Police && n.target == P));
        P.Teleport(G_Site("桂山碉寨").Pos + Vector3.forward * 60); yield return null; yield return null; Check("離開轄區不再被追", G.Stars == 0); World.Hour = 9; G.heat[(int)Fac.Zhi] = 0;
        // 前期謀生：跑商、入伍、出征、商隊
        var v1 = World.Sites[0]; var v2 = World.Sites.Where(s => s.tavern != null).OrderByDescending(s => G.WarePrice(s, 0)).First(); var v0 = World.Sites.Where(s => s.tavern != null).OrderBy(s => G.WarePrice(s, 0)).First();
        int w0 = G.money; G.BuyWare(v0, 0, 20); G.SellWare(v2, 0); Check("低買高賣有利潤", G.money > w0, $"+{G.money - w0}");
        var of = OfficerOf(Fac.Feng); Game.SetWarPublic(Fac.Feng, Fac.Japan); G.Talk(of); int oi = HUD.Find("入伍當兵"); if (oi >= 0) HUD.Choose(oi); Check("入伍當兵", G.allegiance == Fac.Feng && G.SoldierPay == 30);
        OfficerlessLoad(Fac.Japan); w0 = G.money; var en = Actor.All.OfType<Npc>().First(n => n.fac == Fac.Japan && n.role == Role.None); en.Damage(9999, P, en.Chest + Vector3.up * 3, Vector3.up); Check("殺敵領賞", G.service == 1 && G.money > w0);
        G.Talk(of); oi = HUD.Find("隨軍出征"); if (oi >= 0) HUD.Choose(oi); Check("隨軍出征", G.quest == Game.Quest.Campaign, G.questText); G.CancelQuest();
        G.StartCaravan(v1); Time.timeScale = 6; float ct = Time.time; while (G.quest == Game.Quest.Caravan && Time.time - ct < 110) { P.JumpNear(G.questPos); foreach (var b in Actor.All.OfType<Npc>().Where(n => n.questTarget && !n.dead).ToArray()) b.Damage(999, P, b.Chest + Vector3.up * 3, Vector3.up); yield return new WaitForSeconds(1); } Time.timeScale = 1; Check("護送商隊完成", HUD.Log.Any(s => s.Contains("任務完成")), $"{Time.time - ct:0} 遊戲秒");
    }

    IEnumerator PartC()
    {
        yield return W(.5f); P.maxHp = P.hp = 1e6f; G.money = 5000;
        // 傳奇路人
        G.Load(G.legends[0].site, true); var lg = G.legends[0].npc; P.Teleport(lg.transform.position + Vector3.forward * 5); lg.Damage(10, P, lg.Chest, Vector3.forward); yield return null; Check("傳奇路人會反擊", lg.angry && Game.Hostile(lg, P)); var lp = lg.transform.position; lg.Damage(99999, P, lg.Chest, Vector3.forward); yield return null;
        var drop = Pickup.All.FirstOrDefault(k => k.w.tier == 2); Check("傳奇武器掉落", drop); if (drop) { P.PickUp(drop.w); Check("裝備傳奇武器", P.w.tier == 2, P.w.name); }
        // 夥伴
        var hero = G.Heroes[0]; P.Teleport(hero.tavern.tavern.Value + Vector3.right * 3); G.Load(hero.tavern, true); yield return null; if (G.party.Count > 8) { foreach (var u in G.party) Destroy(u.gameObject); G.party.Clear(); } int before = G.party.Count; G.Talk(hero.npc); HUD.Choose(hero.likes); HUD.Choose(0); Check("說服夥伴入隊", hero.joined && G.party.Count == before + 1, "費用內建"); HUD.Close();
        // 存讀檔
        G.Recruit(Fac.Feng, 3); G.Recruit(Fac.Zhi, 2); bool w1 = Game.AtWar(Fac.Player, Fac.Chuan); G.money = 777; G.Save(); G.money = 1; Game.SetWarPublic(Fac.Player, Fac.Chuan); G.Load(); yield return null; Check("讀檔保留精兵與外交", G.party.Count(n => n.kind == 3 && n.origin == Fac.Feng) == 1 && G.party.Count(n => n.kind == 2 && n.Mounted) == 1 && Game.AtWar(Fac.Player, Fac.Chuan) == w1); Check("存讀檔", G.money == 777 && P.w != null && hero.joined && P.slots.Any(x => x != null && x.tier == 2)); HUD.Close();
        // 宣戰 → 佔領 → 領主 → 打倒軍閥
        var gui = G_Site("桂山碉寨"); G.DeclareWar(Fac.Gui); Check("宣戰", Game.AtWar(Fac.Player, Fac.Gui)); P.Teleport(gui.Pos + Vector3.right * 4); G.Load(gui, true); yield return null; Clear(gui); Time.timeScale = 6; float t0 = Time.time; while (gui.owner != Fac.Player && Time.time - t0 < 70) { if (Time.frameCount % 60 == 0) Clear(gui); yield return null; } Time.timeScale = 1;
        Check("實際佔領據點", gui.owner == Fac.Player, $"{Time.time - t0:0} 遊戲秒"); Check("第一座據點成為領主", G.Rank == "領主", G.Rank); HUD.Close(); G.Capture(World.Sites.First(s => s.owner == Fac.Gui && s.Capturable), Fac.Player); Check("村莊隨首都易主", G_Site("石橋村").owner == Fac.Player); Check("打倒軍閥升為新軍閥", G.defeated[(int)Fac.Gui] && G.Rank == "新軍閥", G.Rank); HUD.Close();
        // 稅收與貿易
        int inc = G.Income; Check("每日稅收", inc > 0, inc.ToString()); int m = G.money; G.Levy(gui); Check("臨時徵稅", G.money > m && gui.loyalty < 50, $"+{G.money - m} 民心 {gui.loyalty:0}");
        G.Ship(0, 0); Check("外國貿易出貨", G.Ships == 1); int d0 = G.day; m = G.money; World.Hour = 23.99f; Time.timeScale = 4; yield return new WaitForSeconds(2); Time.timeScale = 1; Check("換日結算", G.day == d0 + 1 && G.money != m, $"{m}->{G.money}");
        // 被俘
        P.maxHp = 150; P.hp = 1; P.Damage(500, Npc.Make("Japan", Fac.Japan, P.transform.position + Vector3.right * 3, Weapon.Dadao), P.Chest, Vector3.forward); Check("玩家倒下", P.dead); yield return null; G.Revive();
        Check("被俘後資產與軍隊歸零", !P.dead && G.money == 0 && G.party.Count == 0 && P.slots.Count(x => x != null) == 1, HUD.LastTitle); P.Teleport(hero.tavern.tavern.Value + Vector3.right * 3); G.Load(hero.tavern, true); yield return null; Check("夥伴回到酒館", !hero.joined && hero.npc, hero.tavern.name); yield return Shot("b1_captured"); HUD.Close();
        G.Talk(hero.npc); HUD.Choose(hero.likes); G.money = hero.cost; HUD.Choose(0); Check("再次說服要花錢", hero.joined && G.money < hero.cost, $"剩 {G.money}"); HUD.Close();
        // 將領部隊：推演與實體化
        P.maxHp = P.hp = 1e6f; var ar = G.armies.First(x => x.n > 5 && !x.live && x.fac == Fac.Wan); P.Teleport(ar.pos + Vector3.forward * 30); Time.timeScale = 3; yield return new WaitForSeconds(3); Time.timeScale = 1; Check("將領部隊實體化", ar.live && ar.units.Count > 0, $"{ar.lord} {ar.n} 人"); P.TestLook(180, 10); yield return W(.6f); yield return Shot("b0_army");
        // 統一與世界
        foreach (var s in World.Sites.Where(s => s.Capturable && s.owner != Fac.Player).ToArray()) { G.Capture(s, Fac.Player); HUD.Close(); } Check("統一臨河", G.unified && G.Rank == "一方霸主", G.Rank); foreach (var p in G.Powers) { G.army = 5000; G.Expedition(p, 0); }
        Check("成為世界領導者", G.worldLeader && G.Rank == "世界領導者", HUD.LastTitle); yield return Shot("b2_world"); HUD.Close();
        // 大型交戰
        Check("測試前玩家存活", !P.dead); P.hp = P.maxHp; P.Teleport(A(-130, -45)); for (int i = 0; i < 15; i++) G.Recruit((Fac)(1 + i % 5)); for (int i = 0; i < 15; i++) { var e = Npc.Make("Japan", Fac.Japan, P.transform.position + new Vector3(i * 2 - 15, 0, 38), i % 3 == 0 ? Weapon.Dadao : Weapon.Rifle, i % 5 == 0); e.squad = true; e.march = P.transform.position; } int own0 = G.party.Count;
        G.order = 2; P.TestLook(0, 12); yield return W(5); yield return Shot("b3_battle"); int fr = Time.frameCount; float rt = Time.realtimeSinceStartup; yield return W(3); Check("30 人交戰幀率", (Time.frameCount - fr) / (Time.realtimeSinceStartup - rt) > 35, $"{(Time.frameCount - fr) / (Time.realtimeSinceStartup - rt):0} fps"); Check("我軍參戰人數", own0 >= 15, own0.ToString()); Check("交戰有傷亡", G.party.Count < own0 || Actor.All.OfType<Npc>().Count(n => n.fac == Fac.Japan && n.squad && !n.dead) < 15, $"我方 {G.party.Count} 敵方 {Actor.All.OfType<Npc>().Count(n => n.fac == Fac.Japan && n.squad && !n.dead)}");
    }

    static Npc Role1(Site s, Role r) { Game.I.Load(s, true); return Actor.All.OfType<Npc>().First(n => n.role == r && n.site == s && !n.dead); }
    void Pick(string s) { int i = HUD.Find(s); if (i < 0) { Check("選單有「" + s + "」", false, HUD.LastTitle); return; } HUD.Choose(i); }

    IEnumerator PartD()
    {
        yield return W(.5f);
        // 復活：被傳奇高手燕七娘打倒
        var liu = G_Site("柳家莊"); G.Load(liu, true); var lg = G.legends[2].npc; P.Teleport(lg.transform.position + Vector3.forward * 6); yield return null;
        lg.Damage(20, P, lg.Chest, Vector3.forward); Check("燕七娘被激怒", G.legends[2].name == "燕七娘" && lg.angry); G.DeclareWar(Fac.Wan); G.rel[(int)Fac.Nra] = -40; G.declared[(int)Fac.Nra] = false; for (int i = 0; i < G.heat.Length; i++) G.heat[i] = 300; P.armor = 1; P.Damage(9999, lg, P.Chest, Vector3.forward);
        Time.timeScale = 4; yield return new WaitForSeconds(6); Check("復活後生命全滿", !P.dead && P.hp >= P.maxHp && P.stamina >= 99, $"{P.hp}/{P.maxHp}"); Check("不在她面前復活", Vector3.Distance(P.transform.position, liu.Pos) > 150, $"{Vector3.Distance(P.transform.position, liu.Pos):0} 公尺 {G.Local.name}"); Check("不在宣戰國復活", G.Local.owner != Fac.Wan && !Game.AtWar(Fac.Player, G.Local.owner), G.Local.name); Check("死後通緝歸零（宣戰國除外）", Enumerable.Range(0, G.heat.Length).All(k => G.heat[k] == (k == (int)Fac.Wan ? 300 : 0)) && G.Stars == 0 && G.rel[(int)Fac.Nra] > -20 && !Actor.All.OfType<Npc>().Any(n => n.fac == Fac.Police && n.target == P)); Check("她已消氣", !lg || !lg.angry);
        HUD.Close(); yield return new WaitForSeconds(10); Time.timeScale = 1; Check("復活後沒有再被打", !P.dead && P.hp >= P.maxHp - 1, $"{P.hp:0}");
        // 睡覺
        P.hp = 12; P.stamina = 5; G.money = 5000; var keeper = Role1(G.Local, Role.Keeper); G.Talk(keeper); Pick("睡覺"); Check("睡覺補滿生命與體力", P.hp == P.maxHp && P.stamina == 100, $"{P.hp}/{P.maxHp}"); HUD.Close();
        // 商店
        var town = World.Sites[0]; P.Teleport(town.Pos + new Vector3(18, 0, -4)); var shop = Role1(town, Role.Merchant); yield return null;
        G.money = 100; G.Talk(shop); Pick("購買武器"); Pick("步槍"); Check("錢不夠買不到槍", P.slots[2] == null && G.money == 100); HUD.Close();
        G.money = 5000; G.Talk(shop); Pick("購買武器"); yield return Shot("d1_weapons"); Pick("步槍"); Check("買步槍很貴", P.slots[2] == Weapon.Rifle && G.money == 4550, $"花 {5000 - G.money}"); HUD.Close();
        G.Talk(shop); Pick("購買裝備"); yield return Shot("d2_gear"); Pick("護心鐵甲"); Pick("軍靴"); Pick("望遠鏡"); Pick("鐵護手"); HUD.Close(); Check("裝備生效", P.armor < .7f && P.maxHp == 170 && P.moveMul > 1.1f && P.aimMul < .7f && P.meleeMul > 1.2f, G.GearSummary());
        // 物品欄：撿槍、放馬鞍袋、賣錢
        var hs = Horse.Make(P.transform.position + Vector3.right * 3, 0, true); P.bag.Clear(); Check("旁邊的馬有馬鞍袋", P.NearHorse == hs); int r0 = P.reserve[2];
        P.Take(Pickup.Drop(Weapon.Rifle, P.transform.position)); Check("多撿的槍放進背包", P.bag.Count == 1 && P.bag[0] == 2 && P.reserve[2] == r0 + 10); HUD.OpenBag(); yield return null; HUD.InvClick(HUD.CellCenter(2, 0), 1, 1); Check("右鍵移到馬鞍袋", P.bag.Count == 0 && hs.bag.Count == 1);
        HUD.InvClick(HUD.CellCenter(1, 3), 0, 2); Check("點兩下脫下軍靴", P.moveMul == 1 && P.bag.Contains(112)); HUD.InvClick(HUD.CellCenter(2, 0), 0, 2); Check("點兩下穿回", P.moveMul > 1.1f && P.bag.Count == 0); HUD.InvClick(HUD.CellCenter(1, 3), 0, 2); HUD.Close();
        P.Ride(hs); foreach (int k in new[] { 6, 3, 0, 7, 1 }) P.Take(Pickup.Drop(Weapon.All[k], P.transform.position)); Check("騎馬撿的放馬鞍袋、較好的直接換上", P.slots[2] == Weapon.All[6] && P.slots[3] == Weapon.All[7] && P.slots[1] == Weapon.Spear && hs.bag.Count(x => x == 2) == 2 && hs.bag.Count(x => x == 3) == 1 && hs.bag.Contains(0), string.Join(",", hs.bag)); P.Dismount(false);
        P.bag.Add(8); P.bag.Add(100); P.bag.Add(106); P.bag.Add(4); G.Load(town, true); HUD.OpenBag(); HUD.InvClick(HUD.CellCenter(2, 1), 0, 1); yield return null; yield return Shot("d3_bag"); int full = P.bag.Count; while (P.bag.Count < Player.BagMax) P.bag.Add(0); while (hs.bag.Count < Player.SaddleMax) hs.bag.Add(0); var left = Pickup.Drop(Weapon.Dadao, P.transform.position); Check("滿了就留在地上", !P.Take(left) && Pickup.All.Contains(left)); Destroy(left.gameObject); P.bag.RemoveRange(full, P.bag.Count - full); hs.bag.RemoveRange(5, hs.bag.Count - 5);
        G.Talk(shop); int m0 = G.money; Pick("賣東西"); HUD.InvClick(HUD.CellCenter(3, 0), 0, 1); yield return null; yield return Shot("d3b_sell"); Check("賣東西打開物品欄", HUD.BagOpen); int bi = P.bag.IndexOf(112); HUD.InvClick(HUD.CellCenter(2, bi), 0, 2); Check("半價賣出軍靴", G.money == m0 + 60 && !P.HasGear(12)); m0 = G.money; bi = P.bag.IndexOf(8); HUD.InvClick(HUD.CellCenter(2, bi), 0, 2); Check("傳奇武器不會點兩下就誤賣", P.bag.Contains(8) && G.money == m0);
        int guns = hs.bag.Count(x => x == 2), pist = hs.bag.Count(x => x == 3), dao = hs.bag.Count(x => x == 0), got = P.SellPlain(); Check("一次賣掉普通槍", got == guns * 60 + pist * 45 + dao * 8 && G.money == m0 + got && hs.bag.Count == 0 && P.bag.Contains(8) && P.bag.Contains(4), $"{guns} 步槍 {pist} 駁殼槍 得 {got}"); HUD.Close();
        for (int i = 0; i < 4; i++) P.MoveItem(0, i, 2); Check("至少留一把武器", P.slots.Count(x => x != null) == 1 && P.w != null); for (int i = P.bag.Count - 1; i >= 0; i--) if (P.bag[i] < 8 && P.slots[Weapon.All[P.bag[i]].kind] == null) P.UseItem(2, i);
        int r1 = P.reserve[2]; int ri = Enumerable.Range(0, 4).First(i => P.slots[i] != null && P.slots[i].kind == 2); P.DropItem(0, ri); P.Take(Pickup.All.Last()); Check("丟下再撿不會多出子彈", P.reserve[2] == r1 && P.slots[2] != null); hs.bag.Add(3); P.bag.RemoveAll(x => x == 100 || x == 106); int bagN = P.bag.Count;
        G.Save(); P.ClearGear(); G.Load(); yield return null; yield return null; hs = Horse.All.First(h => h && h.owned); Check("背包與馬鞍袋會存檔", P.bag.Count == bagN && P.bag.Contains(8) && hs.bag.Count == 1 && hs.bag[0] == 3, $"背包 {P.bag.Count} 馬鞍袋 {hs.bag.Count}"); int pc = Pickup.All.Count; hs.Damage(9999, null); Check("馬倒下東西掉出來", Pickup.All.Count == pc + 1); Check("裝備會存檔", P.maxHp == 170 && Mathf.Abs(P.armor - .7125f) < .01f && P.aimMul < .7f && !P.HasGear(12), G.GearSummary());
        // 導航
        P.Teleport(town.Pos + new Vector3(4, 0, 20)); yield return null; HUD.ClickMap(new Vector2(604, -496), 20); Check("點地圖標記並吸附", G.waypoint.HasValue && Vector3.Distance(G.waypoint.Value, G_Site("南都").Pos) < 8);
        int on = G.route.Count(q => World.RoadDist(q.x, q.z) < 12); Check("路線沿著道路", G.route.Count > 40 && on > G.route.Count * .85f && G.RouteLength < 1900, $"{G.route.Count} 點 {on} 在路上 {G.RouteLength:0} 公尺"); bool wet = false; for (int i = 0; i + 1 < G.route.Count; i++) if (G.route[i].x > World.RiverX(G.route[i].z) != G.route[i + 1].x > World.RiverX(G.route[i + 1].z) && World.BridgeZ.All(b => Mathf.Abs(b - G.route[i].z) > 12)) wet = true; Check("過河走橋", !wet);
        P.TestLook(180, 8); yield return W(.5f); yield return Shot("d4_route"); P.Teleport(G.waypoint.Value + Vector3.right * 3); yield return null; yield return null; Check("抵達後自動清除", !G.waypoint.HasValue); yield return W(1.2f);
        // 仇恨與通緝
        P.maxHp = P.hp = 1e6f; P.Teleport(town.Pos + new Vector3(4, 0, 25)); G.Load(town, true); yield return W(1.5f); var sol = town.garrison.First(n => n && !n.dead); sol.Damage(1, P, sol.Chest, Vector3.forward); G.heat[(int)Fac.Zhi] = 250; G.lastSeen = Time.time; Check("打人後結仇", sol.angry && G.Stars == 3);
        P.Teleport(G_Site("虎踞營").Pos + Vector3.forward * 30); Time.timeScale = 2; yield return new WaitForSeconds(3); Check("換地方仇恨取消", G.heat[(int)Fac.Zhi] == 0 && G.Stars == 0 && G.rel[(int)Fac.Zhi] > -20 && !Actor.All.OfType<Npc>().Any(n => n.fac == Fac.Zhi && n.angry));
        P.Teleport(A(-62, 82)); yield return new WaitForSeconds(2); G.heat[(int)Fac.Zhi] = 100; G.lastSeen = Time.time - 60; G.lastSeenPos = town.Pos; float t0 = Time.time; while (G.Stars > 0 && Time.time - t0 < 40) yield return null;
        yield return new WaitForSeconds(1.5f); Time.timeScale = 1; Check("甩掉星星後警察忘記你", G.Stars == 0 && !Actor.All.OfType<Npc>().Any(n => n.fac == Fac.Police && (n.target == P || Game.Hostile(n, P))), $"{Time.time - t0:0} 遊戲秒");
        // 誤傷同袍、撿裝備
        G.allegiance = Fac.Zhi; G.rel[(int)Fac.Zhi] = 20; P.Teleport(town.Pos + new Vector3(4, 0, 25)); G.Load(town, true); yield return W(1.5f); var mate = town.garrison.First(n => n && !n.dead); float mh = mate.hp;
        for (int i = 0; i < 8; i++) mate.Damage(30, P, mate.Chest, Vector3.forward); Check("打到同袍不會被逐出", G.allegiance == Fac.Zhi && !mate.dead && mate.hp >= mh && !Game.Hostile(mate, P)); G.allegiance = Fac.Player;
        P.ClearGear(); var pk = Pickup.DropGear(P.transform.position); P.PickUpGear(pk.gear); Check("撿到裝備會穿上", P.worn[Gear.All[pk.gear].slot] == pk.gear, pk.Name); Destroy(pk.gameObject);
        // 國力平衡：推演兩小時
        P.Teleport(World.At(-740, -740)); yield return W(1.5f); int falls = 0, back = 0, min = 9, max = 0; var own = World.Sites.Select(s => s.owner).ToArray();
        for (int i = 0; i < 7200; i++)
        {
            G.SimTick(); if (i % 540 == 0) G.SimNews();
            for (int k = 0; k < own.Length; k++) if (World.Sites[k].Capturable && own[k] != World.Sites[k].owner) { if (World.Sites[k].owner == World.Sites[k].home) back++; else falls++; own[k] = World.Sites[k].owner; }
            for (var f = Fac.Zhi; f <= Fac.Japan; f++) { int h = World.Sites.Count(s => s.Capturable && s.owner == f); min = Mathf.Min(min, h); max = Mathf.Max(max, h); }
            if (i % 600 == 0) yield return null;
        }
        Check("推演兩小時沒有國家滅亡", min >= 1 && !G.defeated.Any(x => x), $"陷落 {falls} 次 收復 {back} 次 國家最少 {min} 最多 {max} 座"); Check("局勢有來有往", falls >= 3 && back >= 1);
    }

    IEnumerator PartE()
    {
        yield return W(.5f); P.maxHp = P.hp = 1e6f;
        // 山林野戰
        G.StartBattle(Fac.Zhi, Fac.Wan, null); var b = G.battle; Check("野戰成立", b != null && b.site == null, b.name); P.Teleport(b.pos + Vector3.Cross(b.dir, Vector3.up) * 30); Time.timeScale = 2; yield return new WaitForSeconds(2.5f);
        Check("靠近時詢問要幫誰", HUD.LastTitle == b.name && b.live, HUD.LastTitle); Pick("幫助"); Check("友軍與敵軍分明", b.side == 0 && b.ua.All(n => n.ally && !Game.Hostile(n, P)) && b.ub.All(n => Game.Hostile(n, P)), $"{b.ua.Count} 對 {b.ub.Count}"); Time.timeScale = 1;
        P.TestLook(Quaternion.LookRotation(b.dir).eulerAngles.y, 10); yield return Shot("e1_muster"); b.muster = 1; for (int i = 0; i < 8; i++) G.Recruit(Fac.Zhi, 3); G.order = 2; P.TestLook(Quaternion.LookRotation(-b.dir).eulerAngles.y, 14);
        Time.timeScale = 3; yield return new WaitForSeconds(18); Time.timeScale = 1; yield return Shot("e2_field"); int f0 = Time.frameCount; float r0 = Time.realtimeSinceStartup; yield return W(2); float fps = (Time.frameCount - f0) / (Time.realtimeSinceStartup - r0); Check("會戰幀率", fps > 35, $"{fps:0} fps {Actor.All.Count} 人"); Check("戰場遺落裝備可撿", Pickup.All.Count > 0, $"{Pickup.All.Count} 件"); Check("會戰有死傷", b.Na + b.Nb < 78, $"{b.Na} 對 {b.Nb}");
        int m0 = G.money; Time.timeScale = 6; float t0 = Time.time; while (G.battle == b && Time.time - t0 < 150) yield return null; Time.timeScale = 1; Check("野戰分出勝負", G.battle != b, $"{Time.time - t0 + 18:0} 遊戲秒 剩 {b.Na} 對 {b.Nb} 賞金 {G.money - m0}"); HUD.Close();
        // 攻城
        var s0 = G_Site("盛安城"); foreach (var u in G.party) if (u) Destroy(u.gameObject); G.party.Clear(); G.StartBattle(Fac.Jin, Fac.Feng, s0); b = G.battle; P.Teleport(s0.Pos + b.dir * 84); Time.timeScale = 2; yield return new WaitForSeconds(4); if (HUD.LastTitle != null) Pick("幫助晉系"); Check("攻城方在城外集結", b.live && b.ua.Count > 15 && b.ua.All(n => Mathf.Max(Mathf.Abs(n.transform.position.x - s0.c.x), Mathf.Abs(n.transform.position.z - s0.c.y)) > 62), b.name);
        P.TestLook(Quaternion.LookRotation(-b.dir).eulerAngles.y, 8); b.muster = 1; P.Teleport(s0.Pos + b.dir * 112); Time.timeScale = 3; yield return new WaitForSeconds(16); Time.timeScale = 1; yield return Shot("e3_siege"); yield return W(.2f);
        int inside = 0; Time.timeScale = 6; t0 = Time.time; while (G.battle == b && Time.time - t0 < 230) { inside = Mathf.Max(inside, b.ua.Count(n => n && Vector3.Distance(n.transform.position, s0.Pos) < 50)); yield return null; } Time.timeScale = 1;
        Check("攻城分出勝負", G.battle != b, $"{Time.time - t0 + 16:0} 遊戲秒 剩 {b.Na} 對 {b.Nb} 現屬{Factions.Name[(int)s0.owner]}"); Check("攻方打進城內", inside > 2, $"{inside} 人"); HUD.Close();
        // 領主出兵
        G.Capture(G_Site("虎踞營"), Fac.Player); HUD.Close(); G.money = 1000; G.DeclareWar(Fac.Zhi); G.RaiseArmy(); Check("領主調集大軍攻城", G.battle != null && G.battle.a == Fac.Player && G.battle.side == 0 && G.money == 700, G.battle?.name);
    }

    IEnumerator PartF()
    {
        for (int k = 0; k <= Game.SlotCount; k++) foreach (var x in new[] { "", ".bak", ".tmp" }) File.Delete(Game.SlotPath(k) + x);
        Time.timeScale = 0; G.Title(); yield return W(1); yield return Shot("f0_boot"); Time.timeScale = 1; yield return W(1); G.Title(); Check("沒有存檔時只能開新遊戲", HUD.Find("繼續") < 0 && HUD.Find("讀取存檔") < 0 && HUD.Find("開新遊戲") >= 0); yield return Shot("f1_title");
        int day0 = G.day, army0 = G.armies.Sum(x => x.n); Pick("開新遊戲"); Check("五個空欄位", Enumerable.Range(1, 5).All(k => HUD.Find($"存檔 {k}　（空的）") >= 0)); Pick("存檔 2"); Check("開新遊戲並建立存檔", !G.title && G.slot == 2 && File.Exists(Game.SlotPath(2)) && HUD.LastTitle == "民國亂世"); HUD.Close(); yield return null;
        Check("新遊戲有一匹馬", Horse.All.Count(h => h && h.owned) == 1 && Vector3.Distance(Horse.All.First(h => h && h.owned).transform.position, P.transform.position) < 9);
        // 玩一陣子：把能改的都改掉
        var fort = G_Site("虎踞營"); G.Capture(fort, Fac.Player); HUD.Close(); G.money = 2222; G.day = 9; World.Hour = 20; G.heat[(int)Fac.Zhi] = 200; G.DeclareWar(Fac.Gui); G.legends[0].dead = true; P.Wear(2); P.bag.Add(2); P.bag.Add(107); G.Recruit(Fac.Zhi, 3); G.Recruit(Fac.Feng, 0); G.Ship(0, 0); G.JoinHero(G.Heroes[1]); P.PickUp(Weapon.Rifle); P.Ride(Horse.All.First(h => h && h.owned)); yield return null;
        G.Save(); G.SaveMenu(); yield return Shot("f2_save"); Pick("存檔 4"); Check("另存到第四欄", G.slot == 4 && File.Exists(Game.SlotPath(4))); G.money = 4444; G.Save();
        G.StartBattle(Fac.Zhi, Fac.Wan, null); P.Teleport(G.battle.pos + Vector3.Cross(G.battle.dir, Vector3.up) * 30); Time.timeScale = 2; yield return new WaitForSeconds(3); HUD.Close(); Pickup.DropGear(P.transform.position); Check("會戰進行中", G.battle != null && G.battle.live && Actor.All.OfType<Npc>().Count(n => n.battle != null) > 30);
        // 開新遊戲必須乾淨
        Time.timeScale = 1; G.PauseMenu(); yield return Shot("f3_pause"); Pick("開新遊戲"); Pick("存檔 1"); HUD.Close(); yield return null; yield return null;
        Check("新遊戲全部重來", G.money == 120 && G.day == day0 && G.Owned == 0 && G.heat.All(h => h == 0) && !G.declared.Any(x => x) && !G.legends[0].dead && P.worn.All(x => x < 0) && P.bag.Count == 0 && P.maxHp == 150 && G.Ships == 0 && !G.Heroes[1].joined && P.slots[2] == null && !P.horse && World.Hour < 8.5f && G.step == 0, $"大洋 {G.money} 第 {G.day} 天 {World.Hour:0.0} 時");
        Check("沒有上一局的人與物", G.battle == null && G.party.Count == 0 && Pickup.All.Count == 0 && !Actor.All.OfType<Npc>().Any(n => n.battle != null || n.fac == Fac.Player) && Horse.All.Count(h => h && h.owned) == 1); Check("各國回到開局", Mathf.Abs(G.armies.Sum(x => x.n) - army0) <= 10 && fort.owner == Fac.Zhi && G.armies.All(x => x.target.owner == x.fac), $"{army0}->{G.armies.Sum(x => x.n)}");
        P.TestLook(150, 10); yield return W(1.5f); Check("村莊人口正常", Actor.All.OfType<Npc>().Count(n => n.role == Role.Elder && n.site == G_Site("青石村")) == 1, $"{Actor.All.Count} 人"); yield return Shot("f4_new");
        // 讀取舊的
        G.LoadMenu(); yield return Shot("f5_load"); Check("只列出有進度的欄位", HUD.OptionCount == 4, $"{HUD.OptionCount - 1} 份"); Pick("存檔 2"); yield return null; yield return null;
        Check("讀回第二欄", G.slot == 2 && G.money == 2222 && G.day == 9 && G.Owned >= 1 && fort.owner == Fac.Player && G.party.Count == 3 && G.Heroes[1].joined && P.worn[0] == 2 && P.bag.SequenceEqual(new[] { 2, 107 }) && P.maxHp == 150 && P.horse && G.legends[0].dead && G.declared[(int)Fac.Gui] && P.slots[2] != null && Horse.All.Count(h => h && h.owned) == 1, $"大洋 {G.money} 部下 {G.party.Count}");
        G.Load(4); yield return null; Check("讀回第四欄", G.slot == 4 && G.money == 4444);
        // 覆蓋要確認、壞檔不會當機
        G.NewMenu(); Pick("存檔 2"); Check("覆蓋前先確認", HUD.LastTitle == "蓋掉舊進度？" && G.money == 4444); Pick("返回"); Check("返回不會動到存檔", !File.Exists(Game.SlotPath(2) + ".bak")); G.NewMenu(); Pick("存檔 2"); Pick("確定"); HUD.Close(); Check("覆蓋後留有備份", G.money == 120 && File.Exists(Game.SlotPath(2) + ".bak")); yield return null;
        File.WriteAllText(Game.SlotPath(3), "{壞掉"); File.WriteAllText(Game.SlotPath(5), "{\"money\":777,\"owners\":[1,2,3],\"rel\":[0,1]}"); G.money = 55; G.Load(3); G.Load(5); Check("壞檔與舊版檔不會讀進來", G.money == 55 && G.slot == 2); G.NewMenu(); Check("標示無法讀取", HUD.Find("存檔 3　（舊版") >= 0 && HUD.Find("存檔 5　（舊版") >= 0); HUD.Close();
        // 倒下時也能讀檔；回到開始畫面可以繼續
        P.Damage(9999, null, P.Chest, Vector3.forward); Check("倒下不能存檔", P.dead && !G.Save()); G.Load(4); yield return null; Check("倒下時可以讀檔", !P.dead && G.money == 4444); yield return W(.3f);
        G.PauseMenu(); Pick("回到開始畫面"); Check("回到開始畫面", G.title && HUD.Find("繼續　存檔 4") >= 0); yield return Shot("f6_title"); Pick("繼續"); yield return null; Check("繼續上次進度", !G.title && G.money == 4444 && HUD.LastTitle == null);
        for (int k = 0; k <= Game.SlotCount; k++) foreach (var x in new[] { "", ".bak", ".tmp" }) File.Delete(Game.SlotPath(k) + x);
    }

    IEnumerator WaitDown(float max) { Time.timeScale = 5; float t0 = Time.time; while (G.Down && Time.time - t0 < max) yield return null; Time.timeScale = 1; yield return null; }

    IEnumerator PartG()
    {
        yield return W(.5f); var field = World.At(-300, -60); P.Teleport(field); yield return null;
        // 部下打贏：在旅館醒來，什麼都沒少
        for (int i = 0; i < 8; i++) G.Recruit(Fac.Zhi, 3); foreach (var u in G.party) { u.maxHp = u.hp = 900; } var h = Horse.All.First(x => x && x.owned); h.JumpTo(field + Vector3.right * 6); h.bag.Add(2); P.PickUp(Weapon.Rifle); P.bag.Add(103); G.money = 640; G.heat[(int)Fac.Zhi] = 150;
        Npc foe = null; for (int i = 0; i < 3; i++) { foe = Npc.Make("Bandit", Fac.Bandit, field + new Vector3(14 + i * 2, 0, 8), Weapon.Dadao); foe.maxHp = foe.hp = 500; } P.Damage(9999, foe, P.Chest, Vector3.forward); Check("倒下後先昏迷", P.dead && G.Down); Time.timeScale = 1; yield return new WaitForSeconds(1.3f); Check("弟兄們繼續打", G.Waiting && G.downFoes > 0, $"自己人 {G.downFriends} 敵人 {G.downFoes}"); yield return Shot("g1_down"); yield return WaitDown(90);
        Check("打贏在旅館醒來", !P.dead && HUD.LastTitle == "在旅館醒來" && World.Sites.Any(s => s.tavern != null && Vector3.Distance(s.tavern.Value, P.transform.position) < 9), HUD.LastTitle); Check("錢、裝備、部隊、馬都在", G.money == 640 && P.slots[2] != null && P.bag.Contains(103) && G.party.Count >= 6 && h && h.owned && h.bag.Contains(2) && Vector3.Distance(h.transform.position, P.transform.position) < 15 && G.party.All(n => Vector3.Distance(n.transform.position, P.transform.position) < 30), $"{G.money} 大洋 {G.party.Count} 人"); Check("獲救後生命全滿且無通緝", P.hp >= P.maxHp - .5f && G.heat.All(x => x == 0)); yield return Shot("g2_rescued"); HUD.Close();
        // 物品庫
        var site = G.Local; var keeper = Role1(site, Role.Keeper); P.Teleport(keeper.transform.position + Vector3.right * 2); h.JumpTo(P.transform.position + Vector3.right * 4); yield return null; int cost = site.kind == SiteKind.Town ? 200 : 100;
        G.money = cost - 1; G.Talk(keeper); Pick("的物品庫"); Check("錢不夠不能買庫", !site.vault && G.money == cost - 1); HUD.Close(); G.money = 640; G.Talk(keeper); Pick("的物品庫"); Check("買下物品庫", site.vault && G.money == 640 - cost && HUD.BagOpen);
        G.Bank(300); Check("存錢", G.vaultMoney == 300 && G.money == 340 - cost); G.Bank(-50); Check("取錢", G.vaultMoney == 250); G.Bank(99999); Check("存錢不會變負數", G.money == 0 && G.vaultMoney == 640 - cost); int total = G.vaultMoney;
        int gi = P.bag.IndexOf(103); HUD.InvClick(HUD.CellCenter(2, gi), 0, 2); Check("點兩下存進物品庫", G.vault.Contains(103) && !P.bag.Contains(103)); P.bag.Add(8); P.StoreAll(); Check("全部存入", P.bag.Count == 0 && h.bag.Count == 0 && G.vault.Contains(2) && G.vault.Contains(8), string.Join(",", G.vault)); yield return Shot("g3_vault"); HUD.Close();
        // 沒有部下時被俘：身上歸零，物品庫還在
        foreach (var u in G.party.ToArray()) Destroy(u.gameObject); G.party.Clear(); G.money = 77; P.Teleport(World.At(-300, 60)); yield return null; var b2 = Npc.Make("Bandit", Fac.Bandit, P.transform.position + Vector3.right * 4, Weapon.Dadao); P.Damage(9999, b2, P.Chest, Vector3.forward); yield return WaitDown(30);
        Check("獨自倒下會被俘", HUD.LastTitle == "你被俘了" && G.money == 0); Check("物品庫不受影響", G.vaultMoney == total && G.vault.Count == 3 && site.vault); yield return Shot("g4_captured"); HUD.Close();
        // 部下打輸也會被俘
        P.Teleport(field); yield return null; G.money = 500; G.Recruit(Fac.Zhi); G.party[0].hp = G.party[0].maxHp = 5; for (int i = 0; i < 4; i++) { var f = Npc.Make("Bandit", Fac.Bandit, field + new Vector3(5 + i, 0, 4), Weapon.Dadao); f.maxHp = f.hp = 500; } P.Damage(9999, b2, P.Chest, Vector3.forward); yield return WaitDown(90); Check("部下打輸才被俘", HUD.LastTitle == "你被俘了" && G.money == 0, HUD.LastTitle); HUD.Close();
        // 沒錢也能用庫存在別處買庫，存讀檔保留
        var other = World.Sites.First(s => s.kind == SiteKind.Village && s != site && !Game.AtWar(Fac.Player, s.owner)); P.Teleport(other.Pos + Vector3.right * 4); var k2 = Role1(other, Role.Elder); yield return null; G.Talk(k2); Pick("的物品庫"); Check("用庫存的錢買下一座", other.vault && G.vaultMoney == total - 100); HUD.InvClick(HUD.CellCenter(4, G.vault.IndexOf(8)), 0, 2); Check("各地互通，可領回", P.bag.Contains(8) && !G.vault.Contains(8)); G.Bank(-60); HUD.Close(); Check("重新起步有本錢", G.money == 60);
        G.Save(); G.vault.Clear(); G.vaultMoney = 0; site.vault = false; G.Load(); yield return null; Check("物品庫會存檔", G.vaultMoney == total - 160 && G.vault.Count == 2 && site.vault && other.vault);
        // 會戰中倒下，我方打贏
        G.StartBattle(Fac.Zhi, Fac.Wan, null); var bt = G.battle; P.Teleport(bt.pos + Vector3.Cross(bt.dir, Vector3.up) * 30); Time.timeScale = 2; yield return new WaitForSeconds(2.5f); Pick("幫助"); bt.muster = 1; bt.rb = 0; foreach (var u in bt.ub.Skip(8)) Destroy(u.gameObject); G.money = 333; yield return new WaitForSeconds(2); P.Damage(9999, bt.ub[0], P.Chest, Vector3.forward); yield return WaitDown(150); Check("會戰打贏在旅館醒來", HUD.LastTitle == "在旅館醒來" && G.money >= 333 + 250, $"{HUD.LastTitle} {G.money} 大洋"); HUD.Close();
    }

    IEnumerator PartH()
    {
        World.Hour = 10; var field = World.At(-300, -60); P.Teleport(field); P.TestLook(180, 6); yield return W(1.5f); Check("沒戴帽子時是呢帽", P.Looks("GearHat")); yield return Shot("h0_plain");
        foreach (int k in new[] { 2, 5, 9, 12, 14 }) P.Wear(k); yield return W(.4f); Check("穿上裝備外觀會變", new[] { 2, 5, 9, 12, 14 }.All(k => P.Looks("Gear" + k)) && !P.Looks("GearHat")); yield return Shot("h1_gear");
        foreach (int k in new[] { 0, 3, 7, 10, 13 }) P.Wear(k); yield return W(.4f); yield return Shot("h1b_gear"); foreach (int k in new[] { 1, 6, 8, 11, 15 }) P.Wear(k); yield return W(.4f); yield return Shot("h1c_gear");
        P.MoveItem(1, 1, 2); Check("脫下後外觀恢復", !P.Looks("Gear6") && P.Looks("Gear1")); P.ClearGear(); Check("全部脫光回到原樣", P.Looks("GearHat"));
        // 十三個派系排成一列
        P.TestLook(0, 5); var row = new System.Collections.Generic.List<Npc>(); for (int i = 1; i <= 13; i++) { var n = G.Soldier((Fac)i, field + new Vector3((i - 7) * 1.25f, 0, 6.5f), null); n.enabled = false; n.transform.position = World.At(field.x + (i - 7) * 1.25f, field.z + 6.5f); n.transform.rotation = Quaternion.Euler(0, 180, 0); row.Add(n); }
        yield return W(.6f); yield return Shot("h2_factions"); foreach (var n in row) Destroy(n.gameObject); yield return null;
        // 特色：日軍攻高防低、晉系最硬、桂系血最多、滇系最快
        var one = new System.Collections.Generic.Dictionary<Fac, Npc>(); for (var f = Fac.Zhi; f <= Fac.Bandit; f++) { one[f] = G.Soldier(f, field + new Vector3(0, 0, 40), null); one[f].enabled = false; }
        Fac Top(System.Func<Npc, float> k) => one.OrderByDescending(x => k(x.Value)).First().Key;
        Check("日軍火力最強、防禦最低", Top(n => n.dmgMul) == Fac.Japan && Top(n => n.armor) == Fac.Japan); Check("晉系防禦最硬", Top(n => -n.armor) == Fac.Jin); Check("桂系體力最多", Top(n => n.maxHp) == Fac.Gui); Check("滇系跑最快", Top(n => n.speedMul) == Fac.Dian); Check("西北軍近戰最強", Top(n => n.meleeMul) == Fac.Xibei); Check("皖系槍法最準", Top(n => -n.aimMul) == Fac.Wan);
        foreach (var n in one.Values) Destroy(n.gameObject); yield return null;
        // 新武器：每一把都拿得起來、打得中
        for (int i = 20; i < Weapon.All.Length; i++)
        {
            var w = Weapon.All[i]; P.Teleport(field); P.Buy(w); P.TestLook(0, 5); var foe = Npc.Make("Bandit", Fac.Bandit, field + Vector3.forward * 1.8f, Weapon.Dadao); foe.enabled = false; foe.maxHp = foe.hp = 5000; foe.transform.position = P.transform.position + Vector3.forward * (w.ranged ? 7 : 1.7f); yield return W(.25f);
            if (w.ranged) for (int q = 0; q < 3; q++) P.TestFire(foe.Chest); else { yield return W(1); P.TestAttack(w.pole ? 3 : 0); yield return W(.3f); P.TestRelease(); yield return W(.6f); }
            Check($"{w.name}可以用", P.w == w && foe.hp < 5000, $"造成 {5000 - foe.hp:0}"); if (i == 20 || i == 23 || i == 26 || i == 27) { P.TestLook(150, 4); yield return W(.2f); yield return Shot("h3_" + w.model); } Destroy(foe.gameObject); yield return null;
        }
        P.bag.Clear(); for (int i = 20; i < 30; i++) P.bag.Add(i); P.Wear(2); P.Wear(5); P.Wear(9); P.Wear(12); P.Wear(14); HUD.OpenBag(); yield return W(.2f); yield return Shot("h4_icons"); HUD.Close();
        // 特產只有當地買得到；存讀檔保留新武器與外觀
        var town = World.Sites.First(s => s.kind == SiteKind.Town && s.owner == Fac.Yue); P.Teleport(town.Pos + new Vector3(18, 0, -4)); var shop = Role1(town, Role.Merchant); yield return null; G.money = 9000; P.slots[2] = null; G.Talk(shop); Pick("購買武器"); yield return Shot("h5_shop"); Pick("花機關"); Check("在粵系買到花機關", P.slots[2] == Weapon.All[26] && G.money == 7500); HUD.Close();
        G.Save(); P.ClearGear(); P.slots[2] = null; G.Load(); yield return null; Check("新武器與外觀會存檔", P.slots[2] == Weapon.All[26] && P.Looks("Gear5") && P.Looks("Gear2"));
        // 畫風：不同時間與地點
        P.Teleport(World.At(-330, 130)); P.TestLook(35, 6); World.Hour = 9; yield return W(1.5f); yield return Shot("h6_wild"); World.Hour = 17.4f; yield return W(.5f); yield return Shot("h7_dusk"); World.Hour = 23; yield return W(.5f); yield return Shot("h8_night");
        var vil = World.Sites.First(s => s.kind == SiteKind.Village); World.Hour = 10; P.Teleport(vil.Pos + new Vector3(4, 0, -14)); P.TestLook(10, 8); yield return W(2.5f); yield return Shot("h9_village");
    }
}