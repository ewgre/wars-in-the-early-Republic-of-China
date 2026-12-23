using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>自動測試：MinguoRider.exe -autotest -out 資料夾 [-part a|b|c|d|e|f|g|h|i|j|k|m|n|o]。a 測操作與畫面，b 測招兵、法規與謀生，c 測傳奇、存檔、征戰與統一，d 測復活、裝備、導航、仇恨、國力平衡，e 測大會戰，f 測存檔欄位與開新遊戲，g 測昏迷獲救與物品庫，h 測換裝外觀、派系特色與新武器，i 測送信與碰撞，j 測車流，k 測車輛禮讓行人，m 測攻城的城門與城牆，n 測買賣介面與技能點，o 測部隊、留守、夥伴與捏臉。</summary>
public class AutoTest : MonoBehaviour
{
    public static bool Running;
    readonly List<string> log = new List<string>(); string dir = "."; int fail, errors; string part { get => Part; set => Part = value; } public static string Part = "a";

    void Awake()
    {
        Running = true; Application.runInBackground = true; QualitySettings.vSyncCount = 0;
        var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-out"); if (i >= 0) dir = a[i + 1]; i = Array.IndexOf(a, "-part"); if (i >= 0) part = a[i + 1];
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Exception || t == LogType.Error) { if (errors++ < 12) log.Add("ERROR " + m + " | " + st.Split('\n').FirstOrDefault()); } };
        StartCoroutine(Guard(part == "a" ? PartA() : part == "b" ? PartB() : part == "c" ? PartC() : part == "d" ? PartD() : part == "e" ? PartE() : part == "f" ? PartF() : part == "g" ? PartG() : part == "h" ? PartH() : part == "i" ? PartI() : part == "j" ? PartJ() : part == "k" ? PartK() : part == "l" ? PartL() : part == "y" ? PartY() : part == "z" ? PartZ() : part == "1" ? Part1() : part == "2" ? Part2() : part == "3" ? Part3() : part == "m" ? PartM() : part == "n" ? PartN() : part == "p" ? PartP() : part == "q" ? PartQ() : part == "r" ? PartR() : part == "s" ? PartS() : part == "t" ? PartT() : part == "u" ? PartU() : part == "v" ? PartV() : part == "w" ? PartW() : part == "x" ? PartX() : PartO()));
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
    static Vector3 A(float x, float z) { var s = World.Sites[0]; float k = s.half - 60; if (Mathf.Abs(x) >= 60) x += Mathf.Sign(x) * k; if (Mathf.Abs(z) >= 60) z += Mathf.Sign(z) * k; return World.At(s.c.x + x, s.c.y + z); }      // 城外的點跟著城牆往外移
    /// <summary>最近一條公路往外 50 公尺的那一點。</summary>
    static Vector3 RoadOut(Vector3 p) { var q = new Vector2(p.x, p.z); Vector2[] b = null; float d = 1e9f; for (int k = 0; k < ChinaData.Highways; k++) foreach (var l in new[] { World.Roads[k], World.Roads[k].Reverse().ToArray() }) if ((l[0] - q).magnitude < d) { d = (l[0] - q).magnitude; b = l; } float left = 50; for (int i = 0; i + 1 < b.Length; i++) { float m = (b[i + 1] - b[i]).magnitude; if (left < m) { var e = Vector2.Lerp(b[i], b[i + 1], left / m); return World.At(e.x, e.y); } left -= m; } return World.At(b[b.Length - 1].x, b[b.Length - 1].y); }
    static Vector2? open;
    /// <summary>野外的一塊平地：離據點、道路、河、海都遠。</summary>
    static Vector3 Wild(float dx = 0, float dz = 0)
    {
        if (open == null) { float best = 1e9f; for (float x = 0; x < 900; x += 20) for (float z = -700; z < 700; z += 20) { if (World.Sites.Any(s => Vector2.Distance(s.c, new Vector2(x, z)) < 125) || World.RoadDist(x, z) < 30 || World.RiverDist(x, z) < 60 || World.Shore(x, z) < 80) continue; float a = 1e9f, b = -1e9f; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { float h = World.H(x + i * 25, z + j * 25); a = Mathf.Min(a, h); b = Mathf.Max(b, h); } if (b - a < best) { best = b - a; open = new Vector2(x, z); } } }
        return World.At(open.Value.x + dx, open.Value.y + dz);
    }
    static Npc OfficerOf(Fac f) { var c = World.Sites.First(s => s.kind == SiteKind.Town && s.owner == f); Game.I.Load(c, true); return Actor.All.OfType<Npc>().First(n => n.role == Role.Officer && n.site == c && !n.dead); }
    Player P => Player.I; Game G => Game.I;

    IEnumerator PartA()
    {
        log.Add($"INFO 啟動到可玩 {Time.realtimeSinceStartup:0.0} 秒"); yield return W(1);
        Check("navmesh", World.Sites.All(s => World.OnNav(s.Pos + Vector3.right * 4, 3, out _)));
        {
            var path = new UnityEngine.AI.NavMeshPath(); var broken = new List<string>(); string Nm(Vector2 q) => World.Sites.OrderBy(s => (s.c - q).sqrMagnitude).First().name;      // 每條公路都要能從頭走到尾（含過橋）
            for (int k = 0; k < ChinaData.Highways; k++) { var l = World.Roads[k]; Vector2 u = l[0], v = l[l.Length - 1]; World.OnNav(World.At(u.x, u.y), 6, out var a1); World.OnNav(World.At(v.x, v.y), 6, out var a2); UnityEngine.AI.NavMesh.CalculatePath(a1, a2, -1, path); if (path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) broken.Add(Nm(u) + "—" + Nm(v)); }
            Check("每條公路都走得通", broken.Count == 0, $"{ChinaData.Highways - broken.Count}/{ChinaData.Highways} " + string.Join("、", broken));
            var seen = new HashSet<string>(); var todo = new Queue<string>(); foreach (var g0 in World.Sites.GroupBy(s => s.isle)) { todo.Enqueue(g0.First().name); seen.Add(g0.First().name); } while (todo.Count > 0) { var c = todo.Dequeue(); for (int k = 0; k < ChinaData.Highways; k++) { var l = World.Roads[k]; string p1 = Nm(l[0]), p2 = Nm(l[l.Length - 1]); if (p1 == c && seen.Add(p2)) todo.Enqueue(p2); if (p2 == c && seen.Add(p1)) todo.Enqueue(p1); } }
            Check("每一省都有據點、有名稱位置", World.Sites.Select(s => s.prov).Distinct().Count() == ChinaData.Prov.Length && World.ProvPos.All(q => q != Vector2.zero), $"{ChinaData.Prov.Length} 省 {World.Sites.Count} 座"); Check("所有據點都有路相連", seen.Count == World.Sites.Count, $"{seen.Count}/{World.Sites.Count}"); Check("據點都在陸地上", World.Sites.All(s => World.Shore(s.c.x, s.c.y) > 40 && World.RiverDist(s.c.x, s.c.y) > 40));
            Check("每一派都有城、有兩座以上據點", Enumerable.Range(1, (int)Fac.Japan).All(f => World.Sites.Any(s => s.home == (Fac)f && s.kind == SiteKind.Town) && World.Sites.Count(s => s.home == (Fac)f && s.Capturable) >= 2), string.Join("　", Enumerable.Range(1, (int)Fac.Japan).Select(f => Factions.Name[f] + World.Sites.Count(s => s.home == (Fac)f && s.Capturable))));
        }
        P.TestLook(150, 10); yield return W(.8f); yield return Shot("a1_village");
        P.TestLook(20, 8); yield return W(.5f); yield return Shot("a1b_village");
        // 騎馬
        var h = Horse.All.First(x => x.owned); P.Ride(h); var p0 = h.transform.position; h.transform.rotation = Quaternion.LookRotation(RoadOut(h.transform.position) - h.transform.position); h.transform.eulerAngles = new Vector3(0, h.transform.eulerAngles.y, 0);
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
        P.Teleport(A(70, 3)); var car = Vehicle.Make("Car", A(75, -1.7f), 90, false); yield return W(1); P.EnterVehicle(car); var q0 = car.transform.position; car.enabled = true;
        drive = car; yield return W(2.4f); yield return Shot("a6_car"); drive = null;
        Check("開車前進", car.transform.position.x - q0.x > 12, $"{car.transform.position.x - q0.x:0} 公尺 速度 {car.Speed:0.0} 直立 {car.transform.up.y:0.00}"); Check("車身直立", car.transform.up.y > .8f);
        P.ExitVehicle(); { var hr = Vehicle.Route(Straight(out int hi)); P.Teleport(World.At(hr[hi].x, hr[hi].y) + Vector3.right * 12); } yield return W(3); for (int i = 0; i < 40 && !Vehicle.All.Any(v => v.traffic); i++) yield return W(.5f); var tr = Vehicle.All.Where(v => v.traffic).ToList(); Check("路上有 AI 車輛行駛", tr.Any(v => v.rb.linearVelocity.magnitude > 1 || Vector3.Distance(v.transform.position, new Vector3(9999, 0, 0)) > 12), string.Join(",", tr.Select(v => $"{v.transform.position.x:0}/{v.transform.position.z:0}")));
        // 近戰、射擊、傘騎
        P.Teleport(A(-60, -40)); P.TestLook(0, 8); yield return W(.3f);
        var foe = Npc.Make("Japan", Fac.Japan, P.transform.position + Vector3.forward * 1.7f, Weapon.Dadao); foe.transform.position = P.transform.position + Vector3.forward * 1.6f; float hp = foe.hp; for (int q = 0; q < 5 && foe.hp >= hp; q++) { P.TestAttack(0); yield return W(.35f); if (q == 0) yield return Shot("a7_wind"); P.TestRelease(); yield return W(1); }      // 敵人有機會格擋，多砍幾刀
        Check("近戰命中", foe.hp < hp, $"{hp}->{foe.hp:0}");
        P.PickUp(Weapon.Rifle); float hp2 = foe.hp; if (!foe.dead) P.TestFire(foe.Chest); yield return null; Check("射擊命中", foe.hp < hp2 || foe.dead); foe.Damage(999, P, foe.Chest, Vector3.forward); yield return null; Check("持械者死亡掉武器", Pickup.All.Any(k => Vector3.Distance(k.transform.position, foe.transform.position) < 3));
        for (int i = 0; i < 5; i++) G.Recruit(Fac.Zhi, 2); foreach (var u in G.party) { UnityEngine.AI.NavMesh.SamplePosition(u.transform.position, out var uh, 2, -1); if (uh.position.y > World.H(uh.position.x, uh.position.z) + 1.5f) Check("士兵不在牆上", false); } for (int i = 0; i < 3; i++) { G.Recruit(Fac.Feng); G.Recruit(Fac.Gui); }
        P.Teleport(A(-85, -5)); P.TestLook(170, 6); yield return W(3); yield return Shot("a8_guard");
        float hov = 0; int hn = 0; foreach (var u in Actor.All) if (!u.dead && !u.Mounted && Vector3.Distance(u.transform.position, P.transform.position) < 100 && Physics.Raycast(u.transform.position + Vector3.up, Vector3.down, out var gh, 4, Art.StaticMask)) { hov = Mathf.Max(hov, Mathf.Abs(gh.distance - 1)); hn++; } Check("腳貼地面", hn > 5 && hov < .12f, $"{hn} 人 最大差 {hov:0.00} 公尺");
        P.Teleport(G_Site("鎮南關").Pos + new Vector3(38, 0, 45)); P.TestLook(208, -6); World.Hour = 16.8f; yield return W(1); yield return Shot("a9_diaolou");
        World.Hour = 23; P.Teleport(A(0, 30)); P.TestLook(180, 3); yield return W(1); yield return Shot("a10_night");
        G.SetWaypoint(World.At(600, -480)); HUD.OpenMap(1); yield return W(.3f); yield return Shot("a11_map"); HUD.OpenMap(); yield return W(.3f); yield return Shot("a11b_map"); HUD.Close(); G.LordMenu(); yield return W(.3f); yield return Shot("a12_menu"); HUD.Close();
    }
    static void OfficerlessLoad(Fac f) => Game.I.Load(World.Sites.First(s => s.owner == f && s.kind == SiteKind.Fort), true);
    static Site G_Site(string n) => Game.SiteOf(n);
    Vehicle drive; void LateUpdate() { if (sailing) sailing.Steer(sailGas, sailTurn, true); if (drive) drive.Input(1, 0, false); }
    void FixedUpdate() { if (drive) drive.Input(1, 0, false); }

    void Clear(Site s) { foreach (var a in Actor.All.OfType<Npc>().ToArray()) if (!a.dead && a.fac == s.owner && Vector3.Distance(a.transform.position, s.Pos) < 60) a.Damage(99999, P, a.Chest + Vector3.up * 3, Vector3.up); }

    IEnumerator PartB()
    {
        yield return W(.5f); P.maxHp = P.hp = 1e6f;
        // 各派招兵
        G.money = 90000; for (var f = Fac.Zhi; f <= Fac.Red; f++) { var o = OfficerOf(f); G.Talk(o); int k = G.party.Count; int bi = HUD.Find("步兵"); if (bi >= 0) HUD.Choose(bi); Check($"{Factions.Name[(int)f]}城內招普通兵", G.party.Count == k + 1 && !G.party.Last().elite && HUD.Find("傘騎") < 0 && HUD.Find("精兵") < 0); HUD.Close(); if (k > 8) { foreach (var u in G.party) Destroy(u.gameObject); G.party.Clear(); } }
        G.money = 5000; var el = Actor.All.OfType<Npc>().First(n => n.role == Role.Elder); G.Talk(el); HUD.Choose(0); Check("村莊招精兵", G.party.Last().elite && G.party.Last().maxHp > 150, G.party.Last().w.name); G.AddRel(Fac.Zhi, 40); G.Talk(el); int pi = HUD.Find("傘騎"); if (pi >= 0) HUD.Choose(pi); Check("村莊招傘騎衛隊", G.party.Last().kind == 2 && G.party.Last().Mounted); HUD.Close();
        Check("18 國與傳奇分散", G.legends.Count == 18 && G.legends.Select(l => l.site.owner).Distinct().Count() == 18); Check("各國將領部隊", G.armies.Count == 36);
        P.Teleport(Wild()); yield return null; Check("城外遭遇", G.Encounter(true) && G.Encounter(false)); foreach (var x in Actor.All.OfType<Npc>().Where(n => n.fac == Fac.Bandit).ToArray()) Destroy(x.gameObject);
        // 法規與通緝分開計算
        P.Teleport(A(4, 25)); yield return null; yield return null; var town = World.Sites[0]; G.Load(town, true); Check("轄區", G.Juris == Fac.Zhi); World.Hour = 23.5f; HUD.Close();
        var cop = Actor.All.OfType<Npc>().First(n => n.fac == Fac.Police && n.homeSite == town && n.role == Role.None); P.Teleport(cop.transform.position + Vector3.right * 6);
        Time.timeScale = 4; yield return new WaitForSeconds(14); Check("違反宵禁只勸告、不通緝", G.Stars == 0 && HUD.Log.Any(s => s.Contains("巡警勸告")), "星數 " + G.Stars); G.Crime(200, "測試"); yield return new WaitForSeconds(12); Time.timeScale = 1;
        Check("警察前來追捕", Actor.All.OfType<Npc>().Count(n => n.fac == Fac.Police && n.target == P) >= 2, "追捕人數 " + Actor.All.OfType<Npc>().Count(n => n.fac == Fac.Police && n.target == P));
        P.Teleport(G_Site("鎮南關").Pos + Vector3.forward * 60); yield return null; yield return null; Check("離開轄區不再被追", G.Stars == 0); World.Hour = 9; G.heat[(int)Fac.Zhi] = 0;
        // 前期謀生：跑商、入伍、出征、商隊
        var v1 = World.Sites[0]; var v2 = World.Sites.Where(s => s.tavern != null).OrderByDescending(s => G.WarePrice(s, 0)).First(); var v0 = World.Sites.Where(s => s.tavern != null).OrderBy(s => G.WarePrice(s, 0)).First();
        int w0 = G.money; Check("低買高賣有利潤", G.SellPrice(v2, 0) > G.WarePrice(v0, 0), $"{v0.name} {G.WarePrice(v0, 0)} → {v2.name} {G.SellPrice(v2, 0)}");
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
        var gui = G_Site("鎮南關"); G.DeclareWar(Fac.Gui); Check("宣戰", Game.AtWar(Fac.Player, Fac.Gui)); P.Teleport(gui.Pos + Vector3.right * 4); G.Load(gui, true); yield return null; Clear(gui); Time.timeScale = 6; float t0 = Time.time; while (gui.owner != Fac.Player && Time.time - t0 < 70) { if (Time.frameCount % 60 == 0) Clear(gui); yield return null; } Time.timeScale = 1;
        Check("實際佔領據點", gui.owner == Fac.Player, $"{Time.time - t0:0} 遊戲秒"); Check("第一座據點成為領主", G.Rank == "領主", G.Rank); HUD.Close(); foreach (var q in World.Sites.Where(s => s.owner == Fac.Gui && s.Capturable).ToArray()) { Check("還有城就不算覆滅", !G.defeated[(int)Fac.Gui]); G.Capture(q, Fac.Player); } Check("村莊隨首都易主", G_Site("石橋村").owner == Fac.Player); Check("打倒軍閥升為新軍閥", G.defeated[(int)Fac.Gui] && G.Rank == "新軍閥", G.Rank); HUD.Close();
        // 攻下的城堡有代理領主，招得到原派系的兵；村莊也一樣；存讀檔後還在
        foreach (var u in G.party.ToArray()) if (u.hero == null) { G.party.Remove(u); Destroy(u.gameObject); } G.money = 5000; yield return null; var st = Actor.All.OfType<Npc>().Where(n => n.role == Role.Officer && n.site == gui && !n.dead).ToList(); Check("攻下後有代理領主", st.Count == 1 && st[0].fac == Fac.Player, $"{st.Count} 位");
        if (st.Count > 0) { G.Talk(st[0]); yield return Shot("c1_steward"); int pc0 = G.party.Count; Pick("招募桂系步兵"); Check("招得到原派系的兵", G.party.Count == pc0 + 1 && G.party.Last().origin == Fac.Gui && G.party.Last().fac == Fac.Player); Pick("招募桂系騎兵"); Check("招得到原派系的騎兵", G.party.Last().origin == Fac.Gui && G.party.Last().Mounted); HUD.Close(); }
        G.Save(); G.Load(); yield return null; G.Load(gui, true); yield return null; Check("讀檔後代理領主還在", Actor.All.OfType<Npc>().Count(n => n.role == Role.Officer && n.site == gui && !n.dead && n.fac == Fac.Player) == 1 && G.party.Any(n => n.origin == Fac.Gui)); var vg = G_Site("石橋村"); G.Talk(Role1(vg, Role.Elder)); Pick("招募桂系精兵"); Check("自己的村莊招得到原派系精兵", G.party.Last().origin == Fac.Gui && G.party.Last().kind == 3); HUD.Close(); G.Capture(gui, Fac.Zhi); yield return null; yield return null; Check("換人佔領後換成對方的將領", Actor.All.OfType<Npc>().Count(n => n.role == Role.Officer && n.site == gui && n.fac == Fac.Player) == 0); G.Capture(gui, Fac.Player); HUD.Close(); yield return null;
        { HUD.Close(); G.Codex(); yield return W(.2f); yield return Shot("c7_codex"); Check("資料庫看得到任務與外交", HUD.LastTitle == Game.CodexTitle && HUD.Find("進攻、宣戰") >= 0 && HUD.Find("領地") >= 0); Pick("進攻、宣戰"); Check("從資料庫進外交", HUD.LastTitle == "進攻與外交"); Pick("返回"); Check("返回資料庫", HUD.LastTitle == Game.CodexTitle); HUD.Close(); }
        // 選勢力 → 進攻、宣戰、和解、投降
        {
            var yf = Fac.Dian; string yn = Factions.Name[(int)yf]; float r0 = G.rel[(int)yf]; G.money = 700; HUD.OpenMap(); yield return W(.3f); yield return Shot("c2_map"); G.DiplomacyMenu(1); yield return W(.2f); yield return Shot("c3_diplomacy"); Pick(yn + "　"); yield return W(.2f);
            Check("和平時可選進攻與宣戰", r0 > -20 && HUD.LastTitle == yn && HUD.Find("進攻") >= 0 && HUD.Find("宣戰") >= 0 && HUD.Find("投降") < 0); HUD.Choose(1); Check("選單宣戰", Game.AtWar(Fac.Player, yf) && G.money == 700); yield return W(.2f); yield return Shot("c4_faction");
            Check("交戰時可選進攻、和解、投降", HUD.Find("進攻") >= 0 && HUD.Find("付錢和解") >= 0 && HUD.Find("投降") >= 0); Pick("付錢和解"); Check("付錢和解", !Game.AtWar(Fac.Player, yf) && G.money == 400);
            G.DeclareWar(yf); G.money = 50; G.DiplomacyMenu(); Pick(yn + "　"); Pick("付錢和解"); Check("錢不夠不能和解", Game.AtWar(Fac.Player, yf) && G.money == 50);
            // 投降：先確認；交一半錢、割一座據點
            G.money = 1000; int own = G.Owned, men = G.party.Count; Pick("投降"); bool ask = Game.AtWar(Fac.Player, yf) && G.money == 1000 && HUD.LastTitle.Contains("投降？"); yield return W(.2f); yield return Shot("c5_surrender"); Pick("投降"); Check("投降：交一半錢、割一座據點、停戰", ask && !Game.AtWar(Fac.Player, yf) && G.money == 500 && G.Owned == own - 1 && G.party.Count == men, $"錢 {G.money} 據點 {own} → {G.Owned}");
            // 進攻：有領地就調大軍，沒領地就標記目標
            HUD.Close(); if (G.Owned == 0) G.Capture(gui, Fac.Player); HUD.Close(); G.battle = null; G.money = 1000; G.DiplomacyMenu(); Pick(yn + "　"); Pick("進攻"); yield return W(.2f); yield return Shot("c6_attack"); HUD.Choose(0); Check("進攻：宣戰並調大軍攻打選定據點", G.battle != null && G.battle.a == Fac.Player && G.battle.b == yf && G.battle.site.owner == yf && G.money == 700 && Game.AtWar(Fac.Player, yf), G.battle?.name); G.MakePeace(yf); Check("和解後那場會戰取消", G.battle == null && G.money == 400);
            var mine = World.Sites.Where(k => k.Capturable && k.owner == Fac.Player).ToList(); foreach (var k in mine) k.owner = Fac.Zhi; G.DiplomacyMenu(); Pick(yn + "　"); Pick("進攻"); HUD.Choose(0); Check("沒領地時進攻只標記目標", G.battle == null && G.waypoint.HasValue && G.money == 400 && Game.AtWar(Fac.Player, yf)); foreach (var k in mine) k.owner = Fac.Player;
            HUD.Close(); G.SetWaypoint(null); G.rel[(int)yf] = r0; G.declared[(int)yf] = false; G.Capture(gui, Fac.Player); HUD.Close(); G.money = 5000; yield return null;
        }        // 稅收與貿易
        int inc = G.Income; Check("每日稅收", inc > 0, inc.ToString()); int m = G.money; G.Levy(gui); Check("臨時徵稅", G.money > m && gui.loyalty < 50, $"+{G.money - m} 民心 {gui.loyalty:0}");
        G.Ship(0, 0); Check("外國貿易出貨", G.Ships == 1); int d0 = G.day; m = G.money; World.Hour = 23.99f; Time.timeScale = 4; yield return new WaitForSeconds(2); Time.timeScale = 1; Check("換日結算", G.day == d0 + 1 && G.money != m, $"{m}->{G.money}");
        // 被俘
        P.maxHp = 150; P.hp = 1; P.Damage(500, Npc.Make("Japan", Fac.Japan, P.transform.position + Vector3.right * 3, Weapon.Dadao), P.Chest, Vector3.forward); Check("玩家倒下", P.dead); yield return null; G.Revive();
        Check("被俘後資產與軍隊歸零", !P.dead && G.money == 0 && G.party.Count == 0 && P.slots.Count(x => x != null) == 1, HUD.LastTitle); P.Teleport(hero.tavern.tavern.Value + Vector3.right * 3); G.Load(hero.tavern, true); yield return null; Check("夥伴回到酒館", !hero.joined && hero.npc, hero.tavern.name); yield return Shot("b1_captured"); HUD.Close();
        G.money = 0; G.Talk(hero.npc); HUD.Choose(0); Check("招過的夥伴免費歸隊", hero.joined && G.money == 0, $"剩 {G.money}"); HUD.Close();
        // 將領部隊：推演與實體化
        P.maxHp = P.hp = 1e6f; var ar = G.armies.Where(x => x.fac == Fac.Wan).OrderBy(x => x.live).ThenByDescending(x => x.n).First(); if (!ar.live) ar.n = Mathf.Max(ar.n, 12); P.Teleport(ar.pos + Vector3.forward * 30); Time.timeScale = 3; yield return new WaitForSeconds(3); Time.timeScale = 1; Check("將領部隊實體化", ar.live && ar.units.Count > 0, $"{ar.lord} {ar.n} 人"); P.TestLook(180, 10); yield return W(.6f); yield return Shot("b0_army");
        // 統一與世界
        foreach (var s in World.Sites.Where(s => s.Capturable && s.owner != Fac.Player).ToArray()) { G.Capture(s, Fac.Player); HUD.Close(); } Check("統一臨河", G.unified && G.Rank == "一方霸主", G.Rank); foreach (var p in G.Powers) { G.army = 5000; G.Expedition(p, 0); }
        Check("成為世界領導者", G.worldLeader && G.Rank == "世界領導者", HUD.LastTitle); yield return Shot("b2_world"); HUD.Close();
        // 大型交戰
        Check("測試前玩家存活", !P.dead); P.hp = P.maxHp; P.Teleport(A(-130, -45)); for (int i = 0; i < 15; i++) G.Recruit((Fac)(1 + i % 5)); for (int i = 0; i < 15; i++) { var e = Npc.Make("Japan", Fac.Japan, P.transform.position + new Vector3(i * 2 - 15, 0, 38), i % 3 == 0 ? Weapon.Dadao : Weapon.Rifle, i % 5 == 0); e.squad = true; e.march = P.transform.position; } int own0 = G.party.Count;
        G.order = 2; P.TestLook(0, 12); yield return W(5); yield return Shot("b3_battle"); int fr = Time.frameCount; float rt = Time.realtimeSinceStartup; yield return W(3); Check("30 人交戰幀率", (Time.frameCount - fr) / (Time.realtimeSinceStartup - rt) > 35, $"{(Time.frameCount - fr) / (Time.realtimeSinceStartup - rt):0} fps"); Check("我軍參戰人數", own0 >= 15, own0.ToString()); Check("交戰有傷亡", G.party.Count < own0 || Actor.All.OfType<Npc>().Count(n => n.fac == Fac.Japan && n.squad && !n.dead) < 15, $"我方 {G.party.Count} 敵方 {Actor.All.OfType<Npc>().Count(n => n.fac == Fac.Japan && n.squad && !n.dead)}");
    }

    static Npc Role1(Site s, Role r) { Game.I.Load(s, true); return Actor.All.OfType<Npc>().First(n => n.role == r && n.site == s && !n.dead); }
    /// <summary>直接把武器放到手上並裝滿子彈。</summary>
    void Arm(Weapon w) { P.slots[w.kind] = w; P.ammo[w.kind] = w.mag; P.reserve[w.kind] += w.mag * 2; P.SetSlot(w.kind); }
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
        P.hp = 12; P.stamina = 5; G.money = 5000; var inn = World.Sites.Where(s => s.tavern != null && !Game.AtWar(Fac.Player, s.owner)).OrderBy(s => Flat(s.Pos, P.transform.position)).First(); P.Teleport(inn.Pos + Vector3.right * 4); P.hp = 12; var keeper = Role1(inn, Role.Keeper); G.Talk(keeper); Pick("睡覺"); Check("睡覺補滿生命與體力", P.hp == P.maxHp && P.stamina == 100, $"{P.hp}/{P.maxHp}"); HUD.Close();
        // 商店
        var town = World.Sites[0]; P.Teleport(town.Pos + new Vector3(18, 0, -4)); var shop = Role1(town, Role.Merchant); yield return null;
        G.money = 100; G.Talk(shop); Pick("買賣"); HUD.InvClick(HUD.WareAt(2), 0, 1, true); Check("錢不夠買不到槍", !G.Settle() && P.slots[2] == null && G.money == 100 && P.bag.Contains(2)); HUD.Close(); Check("沒成交就放回原位", !P.bag.Contains(2) && G.money == 100);
        G.money = 5000; G.Talk(shop); Pick("買賣"); yield return W(.2f); yield return Shot("d1_weapons"); HUD.InvClick(HUD.WareAt(2), 0, 1, true); G.Settle(); Check("買步槍很貴", P.slots[2] == Weapon.Rifle && G.money == 4550, $"花 {5000 - G.money}"); HUD.Close();
        G.Talk(shop); Pick("買賣"); foreach (int gi in new[] { 105, 112, 115, 109 }) HUD.InvClick(HUD.WareAt(gi), 0, 1, true); yield return null; yield return Shot("d2_gear"); G.Settle(); HUD.Close(); Check("裝備生效", P.armor < .7f && P.maxHp == 170 && P.moveMul > 1.1f && P.aimMul < .7f && P.meleeMul > 1.2f, G.GearSummary());
        // 物品欄：撿槍、放馬鞍袋、賣錢
        var hs = Horse.Make(P.transform.position + Vector3.right * 3, 0, true); P.bag.Clear(); Check("旁邊的馬有馬鞍袋", P.NearHorse == hs); int r0 = P.reserve[2];
        P.Take(Pickup.Drop(Weapon.Rifle, P.transform.position)); Check("多撿的槍放進背包", P.bag.Count == 1 && P.bag[0] == 2 && P.reserve[2] == r0 + 10); HUD.OpenBag(); yield return null; HUD.InvClick(HUD.CellCenter(2, 0), 1, 1); Check("右鍵移到馬鞍袋", P.bag.Count == 0 && hs.bag.Count == 1);
        HUD.InvClick(HUD.CellCenter(1, 3), 0, 2); Check("點兩下脫下軍靴", P.moveMul == 1 && P.bag.Contains(112)); HUD.InvClick(HUD.CellCenter(2, 0), 0, 2); Check("點兩下穿回", P.moveMul > 1.1f && P.bag.Count == 0); HUD.InvClick(HUD.CellCenter(1, 3), 0, 2); HUD.Close();
        P.Ride(hs); foreach (int k in new[] { 6, 3, 0, 7, 1 }) P.Take(Pickup.Drop(Weapon.All[k], P.transform.position)); Check("騎馬撿的放馬鞍袋、較好的直接換上", P.slots[2] == Weapon.All[6] && P.slots[3] == Weapon.All[7] && P.slots[1] == Weapon.Spear && hs.bag.Count(x => x == 2) == 2 && hs.bag.Count(x => x == 3) == 1 && hs.bag.Contains(0), string.Join(",", hs.bag)); P.Dismount(false);
        P.bag.Add(8); P.bag.Add(100); P.bag.Add(106); P.bag.Add(4); G.Load(town, true); HUD.OpenBag(); HUD.InvClick(HUD.CellCenter(2, 1), 0, 1); yield return null; yield return Shot("d3_bag"); int full = P.bag.Count; while (P.bag.Count < Player.BagMax) P.bag.Add(0); while (hs.bag.Count < Player.SaddleMax) hs.bag.Add(0); var left = Pickup.Drop(Weapon.Dadao, P.transform.position); Check("滿了就留在地上", !P.Take(left) && Pickup.All.Contains(left)); Destroy(left.gameObject); P.bag.RemoveRange(full, P.bag.Count - full); hs.bag.RemoveRange(5, hs.bag.Count - 5);
        G.Talk(shop); int m0 = G.money; Pick("買賣"); HUD.InvClick(HUD.CellCenter(3, 0), 0, 1); yield return null; yield return Shot("d3b_sell"); Check("賣東西打開物品欄", HUD.BagOpen); int bi = P.bag.IndexOf(112); HUD.InvClick(HUD.CellCenter(2, bi), 0, 2); Check("還沒成交不會給錢", G.money == m0 && G.Giving == 60); G.Settle(); Check("半價賣出軍靴", G.money == m0 + 60 && !P.HasGear(12)); m0 = G.money; bi = P.bag.IndexOf(8); HUD.InvClick(HUD.CellCenter(2, bi), 0, 2); Check("傳奇武器不會點兩下就誤賣", P.bag.Contains(8) && G.money == m0);
        int guns = hs.bag.Count(x => x == 2), pist = hs.bag.Count(x => x == 3), dao = hs.bag.Count(x => x == 0), pn = P.GivePlain(), got = G.Giving; G.Settle(); Check("一次賣掉普通槍", pn > 0 && got == guns * 60 + pist * 45 + dao * 8 && G.money == m0 + got && hs.bag.Count == 0 && P.bag.Contains(8) && P.bag.Contains(4), $"{guns} 步槍 {pist} 駁殼槍 得 {got}"); HUD.Close();
        for (int i = 0; i < 4; i++) P.MoveItem(0, i, 2); Check("至少留一把武器", P.slots.Count(x => x != null) == 1 && P.w != null); for (int i = P.bag.Count - 1; i >= 0; i--) if (P.bag[i] < 8 && P.slots[Weapon.All[P.bag[i]].kind] == null) P.UseItem(2, i);
        int r1 = P.reserve[2]; int ri = Enumerable.Range(0, 4).First(i => P.slots[i] != null && P.slots[i].kind == 2); P.DropItem(0, ri); P.Take(Pickup.All.Last()); Check("丟下再撿不會多出子彈", P.reserve[2] == r1 && P.slots[2] != null); hs.bag.Add(3); P.bag.RemoveAll(x => x == 100 || x == 106); int bagN = P.bag.Count;
        G.Save(); P.ClearGear(); G.Load(); yield return null; yield return null; hs = Horse.All.First(h => h && h.owned); Check("背包與馬鞍袋會存檔", P.bag.Count == bagN && P.bag.Contains(8) && hs.bag.Count == 1 && hs.bag[0] == 3, $"背包 {P.bag.Count} 馬鞍袋 {hs.bag.Count}"); int pc = Pickup.All.Count; hs.Damage(9999, null); Check("馬倒下東西掉出來", Pickup.All.Count == pc + 1); Check("裝備會存檔", P.maxHp == 170 && Mathf.Abs(P.armor - .7125f) < .01f && P.aimMul < .7f && !P.HasGear(12), G.GearSummary());
        // 導航
        P.Teleport(town.Pos + new Vector3(4, 0, 20)); yield return null; HUD.ClickMap((G_Site("南京").c + new Vector2(4, 4)), 20); Check("點地圖標記並吸附", G.waypoint.HasValue && Vector3.Distance(G.waypoint.Value, G_Site("南京").Pos) < 8);
        int on = G.route.Count(q => World.RoadDist(q.x, q.z) < 12); Check("路線沿著道路", G.route.Count > 40 && on > G.route.Count * .85f && G.RouteLength < 1900, $"{G.route.Count} 點 {on} 在路上 {G.RouteLength:0} 公尺"); bool wet = false; for (int i = 0; i + 1 < G.route.Count; i++) if (World.RiverDist(G.route[i].x, G.route[i].z) < 7 && World.Bridges.All(b => new Vector2(b.x - G.route[i].x, b.z - G.route[i].z).magnitude > 24)) wet = true; Check("過河走橋", !wet);
        P.TestLook(180, 8); yield return W(.5f); yield return Shot("d4_route"); P.Teleport(G.waypoint.Value + Vector3.right * 3); yield return null; yield return null; Check("抵達後自動清除", !G.waypoint.HasValue); yield return W(1.2f);
        // 仇恨與通緝
        P.maxHp = P.hp = 1e6f; P.Teleport(town.Pos + new Vector3(4, 0, 25)); G.Load(town, true); yield return W(1.5f); var sol = town.garrison.First(n => n && !n.dead); sol.Damage(1, P, sol.Chest, Vector3.forward); G.heat[(int)Fac.Zhi] = 250; G.lastSeen = Time.time; Check("打人後結仇", sol.angry && G.Stars == 3);
        P.Teleport(G_Site("居庸關").Pos + Vector3.forward * 30); Time.timeScale = 2; yield return new WaitForSeconds(3); Check("換地方仇恨取消", G.heat[(int)Fac.Zhi] == 0 && G.Stars == 0 && G.rel[(int)Fac.Zhi] > -20 && !Actor.All.OfType<Npc>().Any(n => n.fac == Fac.Zhi && n.angry));
        P.Teleport(A(-62, 82)); yield return new WaitForSeconds(2); G.heat[(int)Fac.Zhi] = 100; G.lastSeen = Time.time - 60; G.lastSeenPos = town.Pos; float t0 = Time.time; while (G.Stars > 0 && Time.time - t0 < 40) yield return null;
        yield return new WaitForSeconds(1.5f); Time.timeScale = 1; Check("甩掉星星後警察忘記你", G.Stars == 0 && !Actor.All.OfType<Npc>().Any(n => n.fac == Fac.Police && (n.target == P || Game.Hostile(n, P))), $"{Time.time - t0:0} 遊戲秒");
        // 誤傷同袍、撿裝備
        G.allegiance = Fac.Zhi; G.rel[(int)Fac.Zhi] = 20; P.Teleport(town.Pos + new Vector3(4, 0, 25)); G.Load(town, true); yield return W(1.5f); var mate = town.garrison.First(n => n && !n.dead); float mh = mate.hp;
        for (int i = 0; i < 8; i++) mate.Damage(30, P, mate.Chest, Vector3.forward); Check("打到同袍不會被逐出", G.allegiance == Fac.Zhi && !mate.dead && mate.hp >= mh && !Game.Hostile(mate, P)); G.allegiance = Fac.Player;
        P.ClearGear(); var pk = Pickup.DropGear(P.transform.position); P.PickUpGear(pk.gear); Check("撿到裝備會穿上", P.worn[Gear.All[pk.gear].slot] == pk.gear, pk.Name); Destroy(pk.gameObject);
        // 國力平衡：推演兩小時
        P.Teleport(World.At(-1562, -875)); yield return W(1.5f); int falls = 0, back = 0, min = 9, max = 0; var own = World.Sites.Select(s => s.owner).ToArray();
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
        int m0 = G.money; Time.timeScale = 6; float t0 = Time.time; while (G.battle == b && Time.time - t0 < 150) yield return null; Time.timeScale = 1; Check("野戰分出勝負", G.battle != b, $"{Time.time - t0 + 18:0} 遊戲秒 剩 {b.Na} 對 {b.Nb} 賞金 {G.money - m0}"); if (G.battle == b) foreach (var u in b.ua.Take(6).Concat(b.ub.Take(8)).Concat(G.party)) if (u && !u.dead) log.Add($"DIAG {(b.ua.Contains(u) ? "攻" : b.ub.Contains(u) ? "守" : "隊")} {u.Doing}"); HUD.Close();
        // 攻城
        var s0 = G_Site("瀋陽"); foreach (var u in G.party) if (u) Destroy(u.gameObject); G.party.Clear(); G.StartBattle(Fac.Jin, Fac.Feng, s0); b = G.battle; P.Teleport(s0.Pos + b.dir * 84); Time.timeScale = 2; yield return new WaitForSeconds(4); if (HUD.LastTitle != null) Pick("幫助晉系"); Check("攻城方在城外集結", b.live && b.ua.Count > 15 && b.ua.All(n => Mathf.Max(Mathf.Abs(n.transform.position.x - s0.c.x), Mathf.Abs(n.transform.position.z - s0.c.y)) > 62), b.name);
        P.TestLook(Quaternion.LookRotation(-b.dir).eulerAngles.y, 8); b.muster = 1; P.Teleport(s0.Pos + b.dir * 112); Time.timeScale = 3; yield return new WaitForSeconds(16); Time.timeScale = 1; yield return Shot("e3_siege"); yield return W(.2f);
        int inside = 0; Time.timeScale = 6; t0 = Time.time; while (G.battle == b && Time.time - t0 < 420) { inside = Mathf.Max(inside, b.ua.Count(n => n && Vector3.Distance(n.transform.position, s0.Pos) < 50)); yield return null; } Time.timeScale = 1;
        Check("攻城分出勝負", G.battle != b, $"{Time.time - t0 + 16:0} 遊戲秒 剩 {b.Na} 對 {b.Nb} 現屬{Factions.Name[(int)s0.owner]}"); yield return W(.5f); var np = new UnityEngine.AI.NavMeshPath(); World.OnNav(s0.Pos + b.dir * 104, 6, out var from); World.OnNav(s0.Pos, 6, out var to); bool open = UnityEngine.AI.NavMesh.CalculatePath(from, to, UnityEngine.AI.NavMesh.AllAreas, np) && np.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
        Check("攻方打進城內，或在城門前被擊退", open && (inside > 2 || s0.owner == Fac.Feng && b.Na <= 3), $"{inside} 人 城門可通行 {open}"); HUD.Close();
        // 領主出兵
        G.Capture(G_Site("居庸關"), Fac.Player); HUD.Close(); G.money = 1000; G.DeclareWar(Fac.Zhi); G.RaiseArmy(); Check("領主調集大軍攻城", G.battle != null && G.battle.a == Fac.Player && G.battle.side == 0 && G.money == 700, G.battle?.name);
    }

    IEnumerator PartF()
    {
        for (int k = 0; k <= Game.SlotCount; k++) foreach (var x in new[] { "", ".bak", ".tmp" }) File.Delete(Game.SlotPath(k) + x);
        Time.timeScale = 0; G.Title(); yield return W(1); yield return Shot("f0_boot"); Time.timeScale = 1; yield return W(1); G.Title(); Check("沒有存檔時只能開新遊戲", HUD.Find("繼續") < 0 && HUD.Find("讀取存檔") < 0 && HUD.Find("開新遊戲") >= 0); yield return Shot("f1_title");
        int day0 = G.day, army0 = G.armies.Sum(x => x.n); Pick("開新遊戲"); Check("五個空欄位", Enumerable.Range(1, 5).All(k => HUD.Find($"存檔 {k}　（空的）") >= 0)); Pick("存檔 2"); Check("開新遊戲並建立存檔", !G.title && G.slot == 2 && File.Exists(Game.SlotPath(2)) && HUD.FaceOpen); HUD.FaceDone(); Check("捏完臉顯示說明", HUD.LastTitle == "民國亂世"); HUD.Close(); yield return null;
        Check("新遊戲有一匹馬", Horse.All.Count(h => h && h.owned) == 1 && Vector3.Distance(Horse.All.First(h => h && h.owned).transform.position, P.transform.position) < 9);
        // 玩一陣子：把能改的都改掉
        var fort = G_Site("居庸關"); G.Capture(fort, Fac.Player); HUD.Close(); G.money = 2222; G.day = 9; World.Hour = 20; G.heat[(int)Fac.Zhi] = 200; G.DeclareWar(Fac.Gui); G.legends[0].dead = true; P.Wear(2); P.bag.Add(2); P.bag.Add(107); G.Recruit(Fac.Zhi, 3); G.Recruit(Fac.Feng, 0); G.Ship(0, 0); G.JoinHero(G.Heroes[1]); P.PickUp(Weapon.Rifle); P.Ride(Horse.All.First(h => h && h.owned)); yield return null;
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

    static bool Safe(string t) => t == "在旅館醒來" || t == "逃出來了";
    IEnumerator WaitDown(float max) { Time.timeScale = 5; float t0 = Time.time; while (G.Down && Time.time - t0 < max) yield return null; Time.timeScale = 1; yield return null; }

    IEnumerator PartG()
    {
        yield return W(.5f); var field = Wild(); P.Teleport(field); yield return null;
        // 部下打贏：在旅館醒來，什麼都沒少
        for (int i = 0; i < 8; i++) G.Recruit(Fac.Zhi, 3); foreach (var u in G.party) { u.maxHp = u.hp = 900; } var h = Horse.All.First(x => x && x.owned); h.JumpTo(field + new Vector3(-9, 0, -9)); h.bag.Add(2); P.PickUp(Weapon.Rifle); P.bag.Add(103); G.money = 640; G.heat[(int)Fac.Zhi] = 150;
        Npc foe = null; for (int i = 0; i < 3; i++) { foe = Npc.Make("Bandit", Fac.Bandit, field + new Vector3(14 + i * 2, 0, 8), Weapon.Dadao); foe.maxHp = foe.hp = 500; } P.Damage(9999, foe, P.Chest, Vector3.forward); Check("倒下後先昏迷", P.dead && G.Down); Time.timeScale = 1; yield return new WaitForSeconds(1.3f); Check("弟兄們繼續打", G.Waiting && G.downFoes > 0, $"自己人 {G.downFriends} 敵人 {G.downFoes}"); yield return null; var w1 = P.watch; Check("倒下後看自己人的視角", w1 && G.party.Contains(w1) && Vector3.Distance(Camera.main.transform.position, w1.Chest) < 8, w1 ? $"鏡頭離 {Vector3.Distance(Camera.main.transform.position, w1.Chest):0.0} 公尺" : "沒有對象"); yield return Shot("g1_down");
        P.NextWatch(1); yield return new WaitForSeconds(.5f); var w2 = P.watch; Check("可以換人看", w2 && w2 != w1 && Vector3.Distance(Camera.main.transform.position, w2.Chest) < 8); w2.hp = 1; w2.Damage(999, null, w2.Chest, Vector3.forward); yield return null; yield return null; Check("看的人倒下會自動換人", P.watch && P.watch != w2 && !P.watch.dead); yield return WaitDown(90); Check("醒來後鏡頭回到自己", !P.watch); yield return null; Check("醒來後鏡頭在身邊", Vector3.Distance(Camera.main.transform.position, P.transform.position) < 9);
        Check("打贏或逃出後在安全的地方醒來", !P.dead && Safe(HUD.LastTitle) && World.Sites.Any(s => Flat(s.Pos, P.transform.position) < s.r), HUD.LastTitle); Check("錢、裝備、部隊、馬都在", G.money == 640 && P.slots[2] != null && P.bag.Contains(103) && G.party.Count >= 6 && h && h.owned && h.bag.Contains(2) && Vector3.Distance(h.transform.position, P.transform.position) < 15 && G.party.All(n => Vector3.Distance(n.transform.position, P.transform.position) < 30), $"{G.money} 大洋 {G.party.Count} 人 槍{P.slots[2] != null} 包{P.bag.Contains(103)} 馬{(h ? $"死{h.dead} 自己的{h.owned} 袋{h.bag.Contains(2)} {Vector3.Distance(h.transform.position, P.transform.position):0}m" : "沒了")} 最遠弟兄{G.party.Max(n => Vector3.Distance(n.transform.position, P.transform.position)):0}m"); Check("獲救後生命全滿且無通緝", P.hp >= P.maxHp - .5f && G.heat.All(x => x == 0)); yield return Shot("g2_rescued"); HUD.Close();
        // 物品庫
        var site = World.Sites.Where(s => s.tavern != null && !Game.AtWar(Fac.Player, s.owner)).OrderBy(s => Flat(s.Pos, P.transform.position)).First(); var keeper = Role1(site, Role.Keeper); P.Teleport(keeper.transform.position + Vector3.right * 2); h.JumpTo(P.transform.position + Vector3.right * 4); yield return null; int cost = site.kind == SiteKind.Town ? 200 : 100;
        G.money = cost - 1; G.Talk(keeper); Pick("的物品庫"); Check("錢不夠不能買庫", !site.vault && G.money == cost - 1); HUD.Close(); G.money = 640; G.Talk(keeper); Pick("的物品庫"); Check("買下物品庫", site.vault && G.money == 640 - cost && HUD.BagOpen);
        G.Bank(300); Check("存錢", G.vaultMoney == 300 && G.money == 340 - cost); G.Bank(-50); Check("取錢", G.vaultMoney == 250); G.Bank(99999); Check("存錢不會變負數", G.money == 0 && G.vaultMoney == 640 - cost); int total = G.vaultMoney;
        int gi = P.bag.IndexOf(103); HUD.InvClick(HUD.CellCenter(2, gi), 0, 2); Check("點兩下存進物品庫", G.vault.Contains(103) && !P.bag.Contains(103)); P.bag.Add(8); P.StoreAll(); Check("全部存入", P.bag.Count == 0 && h.bag.Count == 0 && G.vault.Contains(2) && G.vault.Contains(8), string.Join(",", G.vault)); yield return Shot("g3_vault"); HUD.Close();
        // 沒有部下時被俘：身上歸零，物品庫還在
        foreach (var u in G.party.ToArray()) Destroy(u.gameObject); G.party.Clear(); G.money = 77; P.Teleport(Wild()); yield return null; var fell = P.transform.position; P.PickUp(Weapon.Rifle); P.Wear(5); P.bag.Clear(); P.bag.Add(8); foreach (var q in World.Sites) q.lost.Clear(); var b2 = Npc.Make("Bandit", Fac.Bandit, P.transform.position + Vector3.right * 4, Weapon.Dadao); P.Damage(9999, b2, P.Chest, Vector3.forward); yield return WaitDown(30);
        Check("獨自倒下會被俘", HUD.LastTitle == "你被俘了" && G.money == 0); Check("物品庫不受影響", G.vaultMoney == total && G.vault.Count == 3 && site.vault); yield return Shot("g4_captured"); HUD.Close();
        {
            var ps = World.Sites.FirstOrDefault(q => q.lost.Count > 0); var nt = World.Sites.Where(q => q.kind == SiteKind.Town && q.isle == 0).OrderBy(q => Flat(q.Pos, fell)).First(); Check("裝備流落到最近的雜貨鋪", ps == nt && new[] { 2, 105, 8 }.All(ps.lost.Contains) && P.slots[2] == null && P.worn[1] < 0 && P.bag.Count == 0, ps != null ? $"{ps.name} {string.Join(",", ps.lost)}" : "沒有");
            if (ps != null)
            {
                var home0 = P.transform.position; G.Save(); ps.lost.Clear(); G.Load(); yield return null; Check("流落的裝備會存檔", ps.lost.Contains(2) && ps.lost.Contains(105)); HUD.Close(); P.Teleport(ps.Pos + new Vector3(18, 0, -18)); G.Load(ps, true); while (ps.filling) yield return null; int n9 = ps.lost.Count; G.money = 5000; G.Talk(Role1(ps, Role.Merchant)); Pick("你的"); yield return W(.2f); yield return Shot("g4b_pawn");
                HUD.InvClick(HUD.WareAt(105, true), 0, 1, true); HUD.InvClick(HUD.WareAt(8, true), 0, 1, true); int pay = Item.Price(105) + Item.Price(8); G.Settle(); HUD.Close(); Check("花錢贖回自己的裝備", G.money == 5000 - pay && P.worn[1] == 5 && ps.lost.Count == n9 - 2 && !ps.lost.Contains(8), $"付 {5000 - G.money} 剩 {string.Join(",", ps.lost)}"); P.ClearGear(); P.slots[0] = Weapon.Dadao; P.SetSlot(0); G.money = 0; P.Teleport(home0); yield return null;
            }
        }
        // 部下打輸也會被俘
        P.Teleport(field); yield return null; G.money = 500; G.Recruit(Fac.Zhi); G.party[0].hp = G.party[0].maxHp = 5; G.party[0].speedMul = .2f; for (int i = 0; i < 4; i++) { var f = Npc.Make("Bandit", Fac.Bandit, field + new Vector3(5 + i, 0, 4), Weapon.Dadao); f.maxHp = f.hp = 500; } P.Damage(9999, b2, P.Chest, Vector3.forward); yield return WaitDown(90); Check("部下打輸才被俘", HUD.LastTitle == "你被俘了" && G.money == 0, HUD.LastTitle); HUD.Close();
        // 接了抵抗日軍的任務後戰死：不能在同一座村子醒來又被打死
        { foreach (var u in Actor.All.OfType<Npc>().Where(n => n.fac == Fac.Bandit || n.follower).ToArray()) Destroy(u.gameObject); G.party.Clear(); HUD.Close(); var v0 = World.Sites.First(s => s.kind == SiteKind.Village && s.isle == 0 && Factions.Military(s.owner) && s.owner != Fac.Japan && Game.AtWar(s.owner, Fac.Japan)); P.Teleport(v0.Pos); G.Load(v0, true); while (v0.filling) yield return null; yield return W(.3f); var el = Role1(v0, Role.Elder); G.Talk(el); Pick("抵抗日軍"); yield return W(.3f); HUD.Close(); var jp = Actor.All.OfType<Npc>().Where(n => n.fac == Fac.Japan && n.questTarget).ToList(); foreach (var n in jp) n.JumpTo(v0.Pos + new Vector3(6, 0, 6)); bool near = jp.Count > 0 && G.FoeNear(v0.Pos); var extra = Npc.Make("Japan", Fac.Japan, v0.Pos + Vector3.right * 9, Weapon.Rifle); extra.maxHp = extra.hp = 1e6f; P.Damage(9999, jp.FirstOrDefault(), P.Chest, Vector3.forward); yield return WaitDown(100); HUD.Close(); Check("戰死後不在有敵人的村子醒來", near && !P.dead && !G.FoeNear(P.transform.position, 140) && jp.All(n => !n), $"掃蕩隊 {jp.Count} 人，醒來離原村 {Flat(P.transform.position, v0.Pos):0} 公尺"); var hunter = Npc.Make("Japan", Fac.Japan, P.transform.position + P.CamForward * 9, Weapon.Rifle); float h1 = P.hp; yield return W(4); Check("剛復活有保護時間", !P.dead && P.hp >= h1, $"{P.hp:0}/{h1:0}"); if (hunter) Destroy(hunter.gameObject); if (extra) Destroy(extra.gameObject); P.Unsafe(); yield return null; }
        // 剩三個弟兄、對面還有大軍：站得遠或還沒動手的敵人也要算，不能說成打贏
        foreach (var u in Actor.All.OfType<Npc>().Where(n => n.fac == Fac.Bandit || n.follower).ToArray()) Destroy(u.gameObject); G.party.Clear(); P.Teleport(field); yield return null; for (int i = 0; i < 3; i++) G.Recruit(Fac.Zhi); foreach (var u in G.party) { u.maxHp = u.hp = 5000; u.speedMul = .01f; } var host = new List<Npc>(); for (int i = 0; i < 16; i++) { var f = Npc.Make("Warlord", Fac.Wan, field + new Vector3(i < 8 ? 30 : 105, 0, i % 8 * 2 - 8), Weapon.Rifle); f.enabled = false; host.Add(f); }
        G.rel[(int)Fac.Wan] = 0; G.money = 500; P.Damage(9999, host[0], P.Chest, Vector3.forward); yield return new WaitForSeconds(6); Check("對面大軍還在，不算打贏", G.Down && G.downFriends == 3 && G.downFoes >= 16, $"自己人 {G.downFriends} 敵人 {G.downFoes}"); foreach (var f in host.Take(8)) Destroy(f.gameObject); foreach (var f in host.Skip(8)) f.maxHp = f.hp = 1e6f; yield return new WaitForSeconds(6); Check("只剩遠處的敵人也不算打贏", G.Down && G.downFoes >= 8, $"敵人 {G.downFoes}"); foreach (var u in G.party.ToArray()) u.Damage(1e7f, null, u.Chest, Vector3.forward); yield return WaitDown(100); Check("三個弟兄打不過大軍會被俘", HUD.LastTitle == "你被俘了" && G.money == 0, HUD.LastTitle); foreach (var f in host) if (f) Destroy(f.gameObject); HUD.Close();
        // 沒錢也能用庫存在別處買庫，存讀檔保留
        var other = World.Sites.First(s => s.kind == SiteKind.Village && s != site && !Game.AtWar(Fac.Player, s.owner)); P.Teleport(other.Pos + Vector3.right * 4); var k2 = Role1(other, Role.Elder); yield return null; G.money = 0; G.Talk(k2); Pick("的物品庫"); Check("別處的庫存不能拿來付帳", !other.vault && site.cash == total); HUD.Close(); G.money = 100; G.Talk(k2); Pick("的物品庫"); Check("兩地的物品庫各自獨立", other.vault && G.vault.Count == 0 && G.vaultMoney == 0 && site.store.Count == 3 && site.cash == total); HUD.Close();
        P.Teleport(site.Pos + Vector3.right * 4); G.Load(site, true); yield return null; keeper = Role1(site, Role.Keeper); G.Talk(keeper); Pick("打開物品庫"); HUD.InvClick(HUD.CellCenter(4, G.vault.IndexOf(8)), 0, 2); Check("回到當地才領得到", P.bag.Contains(8) && !G.vault.Contains(8)); G.Bank(-60); yield return Shot("g5_local"); HUD.Close(); Check("重新起步有本錢", G.money == 60);
        G.Save(); G.vault.Clear(); G.vaultMoney = 0; site.vault = false; G.Load(); yield return null; Check("各地物品庫會存檔", site.cash == total - 60 && site.store.Count == 2 && site.vault && other.vault && other.cash == 0 && other.store.Count == 0);
        { string js = File.ReadAllText(Game.SlotPath(G.slot)); foreach (var key in new[] { "units", "stash", "stashAt", "storeItem", "storeAt", "cash", "heroLv", "face", "shape", "skills" }) js = System.Text.RegularExpressions.Regex.Replace(js, "\"" + key + "\":\\[[^\\]]*\\],?", ""); js = System.Text.RegularExpressions.Regex.Replace(js, "\"vault\":\\[[^\\]]*\\]", "\"vault\":[2,103]").Replace("\"vaultMoney\":0", "\"vaultMoney\":321").Replace(",}", "}"); File.WriteAllText(Game.SlotPath(G.slot), js); G.Load(); yield return null; Check("舊存檔的共用物品庫會搬到最近的一座", World.Sites.Sum(s => s.cash) == 321 && World.Sites.Count(s => s.store.Count == 2) == 1 && G.Heroes[0].level == 1, $"{site.name} {site.cash}，{other.name} {other.cash}"); }
        // 會戰中倒下，我方打贏
        G.StartBattle(Fac.Zhi, Fac.Wan, null); var bt = G.battle; P.Teleport(bt.pos + Vector3.Cross(bt.dir, Vector3.up) * 30); Time.timeScale = 2; yield return new WaitForSeconds(2.5f); Pick("幫助"); bt.muster = 1; bt.rb = 0; foreach (var u in bt.ub.Skip(8)) Destroy(u.gameObject); G.money = 333; yield return new WaitForSeconds(2); P.Damage(9999, bt.ub[0], P.Chest, Vector3.forward); yield return WaitDown(150); Check("會戰中倒下，沒被俘", Safe(HUD.LastTitle) && G.money >= 333, $"{HUD.LastTitle} {G.money} 大洋"); HUD.Close();
    }

    IEnumerator PartH()
    {
        World.Hour = 10; var field = Wild(); P.Teleport(field); P.TestLook(180, 6); yield return W(1.5f); Check("沒戴帽子時是呢帽", P.Looks("GearHat")); yield return Shot("h0_plain");
        foreach (int k in new[] { 2, 5, 9, 12, 14 }) P.Wear(k); yield return W(.4f); Check("穿上裝備外觀會變", new[] { 2, 5, 9, 12, 14 }.All(k => P.Looks("Gear" + k)) && !P.Looks("GearHat")); yield return Shot("h1_gear");
        foreach (int k in new[] { 0, 3, 7, 10, 13 }) P.Wear(k); yield return W(.4f); yield return Shot("h1b_gear"); foreach (int k in new[] { 1, 6, 8, 11, 15 }) P.Wear(k); yield return W(.4f); yield return Shot("h1c_gear");
        P.MoveItem(1, 1, 2); Check("脫下後外觀恢復", !P.Looks("Gear6") && P.Looks("Gear1")); P.ClearGear(); Check("全部脫光回到原樣", P.Looks("GearHat"));
        // 十三個派系排成一列
        P.TestLook(0, 5); var row = new System.Collections.Generic.List<Npc>(); for (int i = 1; i <= 13; i++) { var n = G.Soldier((Fac)i, field + new Vector3((i - 7) * 1.25f, 0, 6.5f), null); n.enabled = false; n.transform.position = World.At(field.x + (i - 7) * 1.25f, field.z + 6.5f); n.transform.rotation = Quaternion.Euler(0, 180, 0); row.Add(n); }
        yield return W(.6f); yield return Shot("h2_factions"); foreach (var n in row) Destroy(n.gameObject); yield return null;
        // 特色：日軍攻高防低、晉系最硬、桂系血最多、滇系最快
        var one = new System.Collections.Generic.Dictionary<Fac, Npc>(); for (var f = Fac.Zhi; f <= Fac.Bandit; f++) { do { if (one.TryGetValue(f, out var ex) && ex) Destroy(ex.gameObject); one[f] = G.Soldier(f, field + new Vector3(0, 0, 40), null); one[f].enabled = false; } while (one[f].Mounted); }      // 只比步兵：騎兵血比較多，隨機抽到會不公平
        Fac Top(System.Func<Npc, float> k) => one.OrderByDescending(x => k(x.Value)).First().Key;
        Check("日軍整體最強", Top(n => n.dmgMul * n.maxHp / n.armor / n.aimMul) == Fac.Japan && Top(n => n.dmgMul) == Fac.Japan); Check("晉系防禦最硬", Top(n => -n.armor) == Fac.Jin); Check("桂系體力最多", Top(n => n.maxHp) == Fac.Gui); Check("滇系跑最快", Top(n => n.speedMul) == Fac.Dian); Check("西北軍近戰最強", Top(n => n.meleeMul) == Fac.Xibei); Check("皖系槍法最準", Top(n => -n.aimMul) == Fac.Wan);
        foreach (var n in one.Values) Destroy(n.gameObject); yield return null;
        // 新武器：每一把都拿得起來、打得中
        for (int i = 20; i < Weapon.All.Length; i++)
        {
            var w = Weapon.All[i]; P.Teleport(field); Arm(w); P.TestLook(0, 5); var foe = Npc.Make("Bandit", Fac.Bandit, field + Vector3.forward * 1.8f, Weapon.Dadao); foe.enabled = false; foe.maxHp = foe.hp = 5000; foe.transform.position = P.transform.position + Vector3.forward * (w.ranged ? 7 : 1.7f); yield return W(.25f);
            if (w.ranged) for (int q = 0; q < 3; q++) P.TestFire(foe.Chest); else { yield return W(1); P.TestAttack(w.pole ? 3 : 0); yield return W(.3f); P.TestRelease(); yield return W(.6f); }
            Check($"{w.name}可以用", P.w == w && foe.hp < 5000, $"造成 {5000 - foe.hp:0}"); if (i == 20 || i == 23 || i == 26 || i == 27) { P.TestLook(150, 4); yield return W(.2f); yield return Shot("h3_" + w.model); } Destroy(foe.gameObject); yield return null;
        }
        P.bag.Clear(); for (int i = 20; i < 30; i++) P.bag.Add(i); P.Wear(2); P.Wear(5); P.Wear(9); P.Wear(12); P.Wear(14); HUD.OpenBag(); yield return W(.2f); yield return Shot("h4_icons"); HUD.Close();
        // 特產只有當地買得到；存讀檔保留新武器與外觀
        var town = World.Sites.First(s => s.kind == SiteKind.Town && s.owner == Fac.Yue); P.Teleport(town.Pos + new Vector3(18, 0, -4)); var shop = Role1(town, Role.Merchant); yield return null; G.money = 9000; P.slots[2] = null; P.bag.Clear(); G.Talk(shop); Pick("買賣"); yield return W(.2f); yield return Shot("h5_shop"); HUD.InvClick(HUD.WareAt(26), 0, 1, true); G.Settle(); Check("在粵系買到花機關", P.slots[2] == Weapon.All[26] && G.money == 7500); HUD.Close();
        G.Save(); P.ClearGear(); P.slots[2] = null; G.Load(); yield return null; Check("新武器與外觀會存檔", P.slots[2] == Weapon.All[26] && P.Looks("Gear5") && P.Looks("Gear2"));
        // 畫風：不同時間與地點
        P.Teleport(Wild(-30, 0)); P.TestLook(35, 6); World.Hour = 9; yield return W(1.5f); yield return Shot("h6_wild"); World.Hour = 17.4f; yield return W(.5f); yield return Shot("h7_dusk"); World.Hour = 23; yield return W(.5f); yield return Shot("h8_night");
        var vil = World.Sites.First(s => s.kind == SiteKind.Village); World.Hour = 10; P.Teleport(vil.Pos + new Vector3(4, 0, -14)); P.TestLook(10, 8); yield return W(2.5f); yield return Shot("h9_village");
    }

    IEnumerator PartI()
    {
        yield return W(.5f); World.Hour = 10; int N = World.Sites.Count;
        // 送信：抽很多次，檢查隨機、距離、價格、不連續重複
        var seen = new HashSet<int>(); float dmin = 1e9f, dmax = 0; int pmin = 9999, pmax = 0, none = 0; bool near = false, repeat = false, price = true, self = false; int prev = -1;
        for (int i = 0; i < 650; i++)
        {
            var from = World.Sites[i % N]; G.offer = new Game.Letter(); var l = G.LetterOffer(from); if (l.to < 0) { if (from.isle == 0) none++; continue; }
            float d = Game.WalkDist(from, World.Sites[l.to]), b = Game.LetterBase(d); seen.Add(l.to); if (l.to == prev) repeat = true; if (World.Sites[l.to] == from) self = true; prev = G.lastLetter = l.to;
            near |= d < Game.LetterMin; price &= l.pay >= Mathf.Floor(b * .85f) && l.pay <= Mathf.Ceil(b * 1.15f) && Mathf.Abs(l.dist - d) <= 6; dmin = Mathf.Min(dmin, d); dmax = Mathf.Max(dmax, d); pmin = Mathf.Min(pmin, l.pay); pmax = Mathf.Max(pmax, l.pay);
            if (i % 40 == 0) yield return null;
        }
        Check("所有據點都可能是目的地", World.Sites.Where((s, q) => s.isle == 0 && !seen.Contains(q)).Count() <= 6 && none == 0, $"{seen.Count}/{N}"); Check("不選太近、不選自己", !near && !self, $"路程 {dmin:0}~{dmax:0} 公尺"); Check("不連續去同一個地方", !repeat); Check("按距離計價並浮動 15%", price && pmin >= 51 && pmin < 100 && pmax > 330 && pmax <= 460, $"{pmin}~{pmax} 大洋");
        Check("越遠底價越高", Game.LetterBase(300) < Game.LetterBase(900) && Game.LetterBase(900) < Game.LetterBase(1400) && Game.LetterBase(0) == 60 && Game.LetterBase(9999) == 400);
        // 接任務前看得到，完成時照數付錢
        var vil = G_Site("青石村"); P.Teleport(vil.Pos + Vector3.right * 6); var el = Role1(vil, Role.Elder); yield return null; G.lastLetter = -1; G.Talk(el); var o = G.offer; string name = World.Sites[o.to].name; yield return Shot("i1_offer");
        Check("接之前顯示目的地、距離、報酬", HUD.Find($"送密信到{name}") >= 0 && HUD.Find($"約 {o.dist} 公尺，{o.pay} 大洋") >= 0, $"{name} {o.dist} 公尺 {o.pay} 大洋"); HUD.Close(); G.Talk(el); Check("重開選單不會重抽", G.offer == o); int pay = o.pay, to = o.to; Pick("送密信到"); Check("接下的就是顯示的那封", G.quest == Game.Quest.Letter && G.LetterTo == to && G.questReward == pay && G.questText.Contains(name)); HUD.Close(); yield return null; yield return Shot("i2_quest");
        G.Save(); G.CancelQuest(); G.lastLetter = -1; G.Load(); yield return null; Check("進行中的送信會存檔", G.quest == Game.Quest.Letter && G.LetterTo == to && G.questReward == pay && G.lastLetter == to && Vector3.Distance(G.questPos, World.Sites[to].Pos) < 1);
        P.maxHp = P.hp = 1e6f; int m = G.money; P.Teleport(World.Sites[to].Pos + Vector3.right * 4); yield return new WaitForSeconds(2.2f); Check("完成時照顯示的金額發", G.quest == Game.Quest.None && G.money == m + pay, $"+{G.money - m}");
        P.Teleport(vil.Pos + Vector3.right * 6); el = Role1(vil, Role.Elder); yield return null; G.Talk(el); Check("下一封換地方", G.offer.to != to && G.offer.to >= 0, World.Sites[G.offer.to].name); int o2 = G.offer.to, p2 = G.offer.pay; HUD.Close(); G.Save(); G.offer = new Game.Letter(); G.lastLetter = -1; G.Load(); yield return null; Check("未接的委託與上次地點會存檔", G.offer.to == o2 && G.offer.pay == p2 && G.lastLetter == to);
        string js = File.ReadAllText(Game.SlotPath(G.slot)); File.WriteAllText(Game.SlotPath(G.slot), System.Text.RegularExpressions.Regex.Replace(js, "\"letter\":\\[[^\\]]*\\],", "")); G.money = 1; G.Load(); yield return null; Check("沒有這段資料的舊存檔也能讀", G.money != 1 && G.quest == Game.Quest.None && G.lastLetter == -1);
        // 碰撞
        P.maxHp = P.hp = 1e6f; int z = (int)Fac.Zhi; var field = A(90, 3.5f); foreach (var q in Vehicle.All.ToArray()) Destroy(q.gameObject); P.Teleport(field); yield return null; yield return new WaitForSeconds(1.2f);
        Npc Man(Fac f, Vector3 at) { var n = Npc.Make(f == Fac.Civil ? "CivMan" : "Warlord", f, at, null); n.enabled = false; n.maxHp = n.hp = 400; return n; }
        void Calm() { for (int i = 0; i < G.heat.Length; i++) G.heat[i] = 0; G.rel[z] = 5; }
        // 走路
        Calm(); var civ = Man(Fac.Civil, field + Vector3.right * 3); P.TestLook(90, 8); P.testWalk = true; float close = 9, t0 = Time.time; while (Time.time - t0 < 2) { close = Mathf.Min(close, Vector3.Distance(P.transform.position, civ.transform.position)); yield return null; } P.testWalk = false; Check("走路撞人：沒傷害、不漲通緝", close < 1.1f && civ.hp == 400 && G.heat[z] == 0, $"最近 {close:0.0} 公尺 血 {civ.hp} 通緝 {G.heat[z]}"); Destroy(civ.gameObject);
        // 騎馬
        P.Teleport(field); yield return null; var h = Horse.Make(field, 90, true); h.transform.rotation = Quaternion.Euler(0, 90, 0); P.Ride(h); civ = Man(Fac.Civil, field + Vector3.right * 16); var sol = Man(Fac.Zhi, field + Vector3.right * 24); Calm(); P.testRide = true; t0 = Time.time; while (Time.time - t0 < 5 && h.bumps < 2) yield return null; P.testRide = false; yield return new WaitForSeconds(.3f);
        Check("騎馬撞人：沒傷害、不漲通緝、不結仇", h.bumps >= 2 && civ.hp == 400 && sol.hp == 400 && G.heat[z] == 0 && !sol.angry && G.rel[z] == 5, $"撞到 {h.bumps} 次 血 {civ.hp}/{sol.hp} 通緝 {G.heat[z]}"); Destroy(civ.gameObject); Destroy(sol.gameObject);
        // 騎馬揮刀照常有傷害、算犯案
        h.speed = 0; h.transform.rotation = Quaternion.Euler(0, 90, 0); yield return new WaitForSeconds(.5f); P.TestLook(90, 15); civ = Man(Fac.Civil, h.transform.position + Vector3.right * 1.9f); civ.transform.position = h.transform.position + new Vector3(1.6f, 0, -.6f); Calm(); P.slots[0] = Weapon.Dadao; P.SetSlot(0); for (int q = 0; q < 4 && civ.hp >= 400; q++) { yield return W(.7f); P.TestAttack(q % 3); yield return W(.35f); P.TestRelease(); yield return W(.4f); }
        Check("騎馬用武器：照常有傷害、會通緝", civ.hp < 400 && G.heat.Sum() > 0, $"血 {civ.hp:0} 通緝 {G.heat.Sum()} {Factions.Name[(int)G.Juris]}"); Destroy(civ.gameObject); P.Dismount(false); yield return null;
        // 開車
        foreach (var q in Vehicle.All.ToArray()) Destroy(q.gameObject); P.Teleport(A(75, 5)); var car = Vehicle.Make("Car", A(75, -1.7f), 90, false); yield return W(1); P.EnterVehicle(car); civ = Man(Fac.Civil, A(91, -1.7f)); sol = Man(Fac.Zhi, A(99, -1.7f)); var pal = Man(Fac.Player, A(95, -1.7f)); var weak = Man(Fac.Civil, A(107, -1.7f)); weak.hp = 10; Calm(); float carHp = car.hp; drive = car; t0 = Time.time; while (Time.time - t0 < 12 && weak.hp >= 10) yield return null; drive = null;
        Check("開車撞到自己人：不受傷", pal && pal.hp == 400, $"血 {pal.hp:0}"); Destroy(pal.gameObject); Check("開車撞人：只有擦傷、撞不死", civ.hp < 400 && sol.hp < 400 && civ.hp > 370 && sol.hp > 370 && weak.hp < 10 && !weak.dead, $"血 {civ.hp:0}/{sol.hp:0}/{weak.hp:0}"); Check("撞人會損車", car.hp < carHp - 30 && !car.wreck, $"車況 {carHp:0} → {car.hp:0}"); Check("開車撞人：不漲通緝、不結仇", G.heat[z] == 0 && !sol.angry && G.rel[z] == 5, $"通緝 {G.heat[z]} 關係 {G.rel[z]}"); P.ExitVehicle(); yield return null;
        Calm(); civ.Damage(5, P, civ.Chest, Vector3.forward); Check("主動攻擊仍會通緝", G.heat[z] > 0, $"{G.heat[z]}");
        // 騎手死掉留下的馬可以直接騎；馬廄裡的馬照樣算偷
        P.Teleport(World.Sites[0].Pos + new Vector3(4, 0, 25)); yield return null; yield return new WaitForSeconds(1.2f); var rid = Npc.Make("Japan", Fac.Japan, P.transform.position + Vector3.forward * 6, Weapon.Dadao, true); rid.enabled = false; var had = new HashSet<Horse>(Horse.All); rid.Damage(9999, null, rid.Chest + Vector3.up * 3, Vector3.forward); yield return null;
        var free = Horse.All.FirstOrDefault(x => !had.Contains(x)); Man(Fac.Civil, P.transform.position + Vector3.right * 3); Calm(); Check("騎手死後留下無主的馬", free && free.loose && G.InSettlement(free.transform.position)); if (free) { P.Ride(free); Check("騎無主的馬不會通緝", P.horse == free && free.owned && G.heat[z] == 0, $"通緝 {G.heat[z]}"); P.Dismount(false); }
        yield return null; var stab = Horse.Make(P.transform.position + Vector3.left * 3, 0, false); Calm(); P.Ride(stab); Check("牽走別人的馬也不通緝", P.horse == stab && G.heat[z] == 0, $"{G.heat[z]}"); P.Dismount(false); Calm(); yield return null;
        var vic = Man(Fac.Civil, P.transform.position + Vector3.right * 2); G.Rob(vic); Check("搶劫路人會通緝", G.heat[z] > 0, $"{G.heat[z]}"); Calm();
        // 機槍連射會不會卡
        P.Teleport(field); yield return new WaitForSeconds(1); for (int i = 0; i < 14; i++) { var e = Man(Fac.Japan, field + new Vector3(18 + i % 5 * 2, 0, i % 7 * 2 - 6)); e.maxHp = e.hp = 9000; } Arm(Weapon.All[27]); P.TestLook(90, 4); yield return W(1);
        float Med(List<float> l) { l.Sort(); return l[l.Count / 2] * 1000; } var idle = new List<float>(); var gun = new List<float>(); for (float t = 0; t < 2; t += Time.unscaledDeltaTime) { yield return null; idle.Add(Time.unscaledDeltaTime); }
        float next = 0; int shots = 0; for (float t = 0; t < 4; t += Time.unscaledDeltaTime) { if (t >= next) { next += .13f; shots++; P.ammo[2] = 20; P.TestFire(P.Chest + new Vector3(20, Random.Range(-1f, 1f), Random.Range(-6f, 6f))); } yield return null; gun.Add(Time.unscaledDeltaTime); } float worst = gun.Max() * 1000, a0 = Med(idle), a1 = Med(gun);
        Check("機槍連射不卡", a1 < a0 * 1.6f + 3 && worst < 120, $"{shots} 發　平常 {a0:0.0} 毫秒 連射 {a1:0.0} 毫秒 最慢一格 {worst:0} 毫秒");
        File.Delete(Game.SlotPath(G.slot));
    }

    IEnumerator PartJ()
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; var town = G_Site("瀋陽"); bool Inside(Vector3 q) => World.Sites.Any(s => s.kind == SiteKind.Town && Mathf.Max(Mathf.Abs(q.x - s.c.x), Mathf.Abs(q.z - s.c.y)) < s.half + 2);
        Check("路線不進任何縣城", Enumerable.Range(0, ChinaData.Highways).All(z => Vehicle.Route(z).All(q => !Inside(new Vector3(q.x, 0, q.y)))));
        foreach (var v in Vehicle.All.Where(v => v.traffic).ToArray()) Destroy(v.gameObject); yield return null;
        // 玩家站在城裡，看五分鐘（遊戲時間）車流
        P.Teleport(town.Pos + new Vector3(4, 0, 25)); P.TestLook(180, 6); Time.timeScale = 8; float t0 = Time.time, worst = 0; int inside = 0, sum = 0, n = 0; var seen = new HashSet<Vehicle>(); var dist = new Dictionary<Vehicle, float>(); var last = new Dictionary<Vehicle, Vector3>();
        while (Time.time - t0 < 300)
        {
            yield return new WaitForSeconds(1); n++;
            foreach (var v in Vehicle.All) if (v.traffic) { seen.Add(v); sum++; worst = Mathf.Max(worst, v.Still); if (Inside(v.transform.position)) inside++; if (last.TryGetValue(v, out var q)) { dist.TryGetValue(v, out float d); dist[v] = d + Vector3.Distance(q, v.transform.position); } last[v] = v.transform.position; }
        }
        Time.timeScale = 1; float avg = dist.Values.Sum() / Mathf.Max(1, sum); Check("五分鐘內沒有車進城", inside == 0, $"{inside} 次"); Check("車流持續前進不堵塞", seen.Count >= 4 && avg > 3 && worst < 45, $"{seen.Count} 輛 平均時速 {avg * 3.6f:0} 公里 最久停 {worst:0} 秒 平均同時 {sum / (float)n:0.0} 輛");
        // 兩端迴轉：每種車都要轉得回來，而且不進城
        int rk = Straight(out int e0); var rt = Vehicle.Route(rk); int half = rt.Length / 2; Vector3 At(int i) => World.At(rt[i % rt.Length].x, rt[i % rt.Length].y);
        foreach (var m in new[] { "Car", "Truck" })
        {
            foreach (var v in Vehicle.All.Where(v => v.traffic).ToArray()) Destroy(v.gameObject); yield return null; int from = half - 6, to = half + 4; P.Teleport(At(half - 2) + Vector3.Cross(Vector3.up, At(half - 1) - At(half - 2)).normalized * 20); P.TestLook(Quaternion.LookRotation(At(half - 3) - P.transform.position).eulerAngles.y, 14); yield return null;
            var c = Vehicle.Traffic(m, rk, from); bool ok = false, wet = false; Time.timeScale = 4; t0 = Time.time; float shot = 0; while (Time.time - t0 < 90 && c && !ok) { ok = Vector3.Distance(c.transform.position, At(to)) < 9; wet |= Inside(c.transform.position); if (m == "Car" && shot == 0 && Time.time - t0 > 3) { shot = 1; Time.timeScale = 1; yield return W(.2f); yield return Shot("j1_bypass"); Time.timeScale = 4; } yield return null; }
            Time.timeScale = 1; Check((m == "Car" ? "汽車" : "卡車") + "在路口迴轉", ok && !wet, $"{Time.time - t0:0} 秒 {(c ? $"{c.transform.position:0} 停 {c.Still:0} 秒" : "車不見了")}"); if (c) Destroy(c.gameObject); yield return null;
        }
        // 停在車道上的車、迎面卡住的車都要繞得過去
        var fwd = (At(e0 + 5) - At(e0)).normalized; float Along(Vector3 q) => Vector3.Dot(q - At(e0), fwd);
        foreach (bool facing in new[] { false, true })
        {
            P.Teleport(At(e0) - fwd * 20 + Vector3.Cross(Vector3.up, fwd) * 14); yield return null; foreach (var v in Vehicle.All.Where(v => v.traffic).ToArray()) Destroy(v.gameObject); yield return null; var c = Vehicle.Traffic("Truck", rk, e0); var spot = At(e0 + 2);
            Vehicle o; if (facing) { int k = 0; float bd = 1e9f; for (int i = half; i < rt.Length; i++) { float d = Vector3.Distance(At(i), spot); if (d < bd) { bd = d; k = i; } } o = Vehicle.Traffic("Truck", rk, k); o.transform.position = new Vector3(spot.x, o.transform.position.y, spot.z); } else o = Vehicle.Make("Car", spot, Quaternion.LookRotation(fwd).eulerAngles.y, false);
            float x1 = Along(spot) + 14; bool ok = false; Time.timeScale = 3; t0 = Time.time; while (Time.time - t0 < 60 && c && o && !ok) { ok = Along(c.transform.position) > x1 && (!facing || Along(o.transform.position) < 5); yield return null; } Time.timeScale = 1;
            Check(facing ? "迎面兩車會錯開" : "會繞過停在路上的車", ok, $"{Time.time - t0:0} 秒 {(c ? Along(c.transform.position).ToString("0") : "")} {(o ? Along(o.transform.position).ToString("0") : "")}"); if (c) Destroy(c.gameObject); if (o) Destroy(o.gameObject); yield return null;
        }
    }

    /// <summary>找一段夠直、夠平的公路，回傳公路編號與環線上的起點。</summary>
    IEnumerator PartY()      // 開快車跨省
    {
        yield return W(.5f); HUD.Close(); World.Hour = 10; P.maxHp = P.hp = 1e6f; int no2 = 0;
        // 玩家開車跨省：在公路上要比馬快很多，而且不翻車、不撞爛
        {
            int far = Enumerable.Range(0, ChinaData.Highways).Where(z => Vehicle.Route(z).Length > 0).OrderByDescending(z => Vehicle.Route(z).Length).First(); var r = Vehicle.Route(far); int last2 = r.Length / 2 - 3; Vector3 A(int i) => World.At(r[i].x, r[i].y); P.Teleport(A(1) + Vector3.up); yield return W(.5f); foreach (var v in Vehicle.All.Where(v => v.traffic).ToArray()) Destroy(v.gameObject);
            foreach (var m in new[] { "Car", "Truck" })
            {
                P.Teleport(A(1) + Vector3.Cross(Vector3.up, (A(2) - A(1)).normalized) * 5); yield return W(.6f); var c = Vehicle.Make(m, A(1), Quaternion.LookRotation(A(2) - A(1)).eulerAngles.y, false); yield return W(.6f); HUD.Close(); P.EnterVehicle(c); float hp0 = c.hp, top = 0, len = 0; int way = 2; float t0 = Time.time, tick = 0; var was = c.transform.position; bool flip = false; string trace = "";
                while (way < last2 && Time.time - t0 < 40 && P.car)
                {
                    foreach (var v in Vehicle.All.Where(v => v.traffic).ToArray()) Destroy(v.gameObject); var me = c.transform.position; while (way < last2 && Flat(A(way), me) < 7 + c.Speed * .4f) way++; float ang = Vector3.SignedAngle(new Vector3(c.transform.forward.x, 0, c.transform.forward.z), new Vector3(A(way).x - me.x, 0, A(way).z - me.z), Vector3.up); int look = Mathf.Min(last2, way + 3); float bend = Vector3.Angle(A(way) - A(way - 1), A(look) - A(look - 1)), lim = 99; for (int q = Mathf.Max(1, way - 2); q < Mathf.Min(last2, way + 8); q++) { float rad = Vector3.Angle(A(q) - A(q - 1), A(q + 2) - A(q + 1)) * Mathf.Deg2Rad, vc = Mathf.Sqrt(12 * 28 / Mathf.Max(.02f, rad)); lim = Mathf.Min(lim, Mathf.Sqrt(vc * vc + 10 * Mathf.Max(0, Flat(A(q), me) - 10))); }
                    P.testDrive = new Vector2(c.Speed > lim + 2 ? -.49f : c.Speed > lim ? 0 : 1, Mathf.Clamp(ang / 14, -1, 1)); top = Mathf.Max(top, c.Speed); len += Flat(me, was); was = me; flip |= c.transform.up.y < .4f; if (c.lastHit != null) { trace += $"[撞 {c.lastHit}] "; c.lastHit = null; } if (m == "Car" && c.Speed > 28 && no2 == 0) { no2 = 1; yield return Shot("j4_fast"); } if (Time.time - t0 > tick) { tick += 2; if (c.Speed < 1 && tick > 3 && tick < 9) trace += "[擋住：" + string.Join("，", Physics.OverlapBox(c.transform.position + Vector3.up * 1.2f, new Vector3(1.6f, 1.6f, 4), c.transform.rotation).Where(q => !q.transform.IsChildOf(c.transform)).Select(q => q.name + "/" + q.transform.root.name).Distinct()) + $" 睡 {c.rb.IsSleeping()} 動 {c.rb.isKinematic} 傾 {c.transform.up.y:0.00} 高 {c.transform.position.y - World.H(c.transform.position.x, c.transform.position.z):0.0}] "; trace += $"{c.Speed:0}/{ang:0}/{bend:0}/{World.RoadDist(me.x, me.z):0} "; } if (Time.time - t0 > tick) { tick += 2; if (c.Speed < 1 && tick > 3 && tick < 9) trace += "[擋住：" + string.Join("，", Physics.OverlapBox(c.transform.position + Vector3.up * 1.2f, new Vector3(1.6f, 1.6f, 4), c.transform.rotation).Where(q => !q.transform.IsChildOf(c.transform)).Select(q => q.name + "/" + q.transform.root.name).Distinct()) + $" 睡 {c.rb.IsSleeping()} 動 {c.rb.isKinematic} 傾 {c.transform.up.y:0.00} 高 {c.transform.position.y - World.H(c.transform.position.x, c.transform.position.z):0.0}] "; trace += $"{c.Speed:0}/{ang:0}/{bend:0}/{World.RoadDist(me.x, me.z):0} "; } yield return null;
                }
                float mean = len / Mathf.Max(1, Time.time - t0); P.testDrive = null; Check((m == "Car" ? "汽車" : "卡車") + "跨省開得快又穩", way >= last2 && mean > 18 && !flip && c.hp > hp0 * .7f, $"{len:0} 公尺 平均 {mean * 3.6f:0} 最高 {top * 3.6f:0} 公里／時 車況 {c.hp:0}/{hp0:0}{(flip ? " 翻車" : "")} 點 {way}/{last2}"); if (P.car) P.ExitVehicle(); log.Add("INFO 每兩秒 車速/偏角/彎度/離路 " + trace); Destroy(c.gameObject); yield return null;
            }
        }
    }

    IEnumerator Part1()      // 高畫質士兵：動作、精細度、近照與大隊人馬
    {
        yield return W(.5f); HUD.Close(); P.maxHp = P.hp = 1e6f; var w = Wild(); World.Hour = 15.6f; P.Teleport(w); yield return W(2.5f); HUD.Close(); P.enabled = false; var hud = FindFirstObjectByType<HUD>(); if (hud) hud.enabled = false; foreach (var r in P.GetComponentsInChildren<Renderer>()) r.enabled = false;
        var cam = Camera.main; Vector3 At(float x, float z) { var q = w + new Vector3(x, 0, z); q.y = World.Ground(q); return q; }
        void Look(Vector3 from, float h, Vector3 to, float th, float fov) { cam.transform.position = from + Vector3.up * h; cam.transform.LookAt(to + Vector3.up * th); cam.fieldOfView = fov; }
        Trooper Put(float x, float z, float yaw, string c, float at) { var t = Trooper.Spawn(At(x, z), yaw); t.Freeze(c, at); return t; }
        var all = new List<Trooper>(); float f0 = cam.fieldOfView;
        var one = Put(0, 6, 200, "Idle", .3f); all.Add(one); var need = "Idle Walk Run Sprint Crouch Aim CrouchAim Shoot Bolt Stab Hit Death Slash SwordIdle Sit".Split(' '); var have = one.Clips.ToList();
        Check("士兵動作齊全", need.All(have.Contains), string.Join(" ", have)); Check("三級精細度", one.Tris(0) > one.Tris(1) && one.Tris(1) > one.Tris(2) && one.Tris(2) > 0, $"{one.Tris(0)}/{one.Tris(1)}/{one.Tris(2)}");
        var sk = one.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name.EndsWith("LOD0")); var mm = new Mesh(); sk.BakeMesh(mm, true); var ys = mm.vertices.Select(v => sk.transform.TransformPoint(v).y - At(0, 6).y).ToList(); Check("身高正常、腳踩在地上", ys.Max() > 1.55f && ys.Max() < 1.95f && Mathf.Abs(ys.Min()) < .06f, $"{ys.Max():0.00} 公尺 腳底 {ys.Min():0.00}");
        Look(At(-.7f, 3.2f), 1.35f, At(0, 6), .95f, 42); yield return W(1); yield return Shot("s1_soldier"); Look(At(-.35f, 4.9f), 1.62f, At(0, 6), 1.52f, 32); yield return W(.6f); yield return Shot("s2_face");
        all.Add(Put(-1.5f, 7.2f, 180, "Aim", .2f)); all.Add(Put(1.3f, 6.6f, 185, "CrouchAim", .2f)); all.Add(Put(2.7f, 8.2f, 175, "Run", .2f)); all.Add(Put(-3.1f, 8.6f, 190, "Stab", .35f)); all.Add(Put(.4f, 10, 180, "Sprint", .3f));
        Look(At(-1.2f, 1.2f), 1.5f, At(0, 8), .9f, 48); yield return W(1); yield return Shot("s3_squad");
        foreach (var t in all) Destroy(t.gameObject); all.Clear(); var kinds = Enumerable.Range(0, 22).Where(k => Uniform.Hat[k] >= 0).ToArray();      // 各派軍服一字排開
        for (int i = 0; i < kinds.Length; i++) { var t = Trooper.Spawn(At((i % 7 - 3) * 1.05f, 6 + i / 7 * 40), 180, kinds[i]); t.Freeze("Idle", .3f); all.Add(t); }
        Check("二十一種軍服各有顏色與帽徽", kinds.Length == 21 && kinds.Select(k => Uniform.Mats(k, (Fac)k).body.GetColor("_Cloth")).Distinct().Count() == 21 && kinds.All(k => Uniform.Mats(k, (Fac)k).badge.mainTexture)); Check("身上有帽子和帽徽", all.All(t => t.GetComponentsInChildren<MeshRenderer>(true).Any(r => r.name == "Hat") && t.GetComponentsInChildren<MeshRenderer>(true).Any(r => r.name == "Badge")));
        for (int k = 0; k < 3; k++) { Look(At(-.8f, 40 * k + .8f), 1.55f, At(0, 40 * k + 6), 1.0f, 50); yield return W(.6f); yield return Shot("s5_line" + (k + 1)); for (int h = 0; h < 2; h++) { float cx = h == 0 ? -1.6f : 1.6f; Look(At(cx - .3f, 40 * k + 3.6f), 1.72f, At(cx, 40 * k + 6), 1.60f, h == 0 ? 36 : 36); yield return W(.4f); yield return Shot("s6_hat" + (k * 2 + h + 1)); } }
        foreach (var t in all) Destroy(t.gameObject); all.Clear();
        // 真正的士兵：各種武器、騎馬、倒地
        var men = new List<Npc>(); Npc Man(Fac f, int wid, float x, float z, float yaw, bool cav = false) { var z1 = Npc.Make(Factions.Model[(int)f], f, At(x, z), Weapon.All[wid], cav); z1.enabled = false; z1.transform.SetPositionAndRotation(At(x, z), Quaternion.Euler(0, yaw, 0)); men.Add(z1); return z1; }
        void Act(Npc q1, float spd, bool aim = false, float wind = -1, float strike = -1, int dir = 0, bool block = false, bool reload = false, bool dead = false) => q1.Suit.Drive(spd, q1.w, dead, q1.Mounted, aim, block, reload, wind, strike, dir, 0, 0);
        var m0 = Man(Fac.Zhi, 2, -3, 7, 170); var m1 = Man(Fac.Feng, 0, -1.8f, 6.4f, 180); var m2 = Man(Fac.Jin, 1, -.5f, 7, 190); var m3 = Man(Fac.Red, 3, .7f, 6.4f, 180); var m4 = Man(Fac.Japan, 24, 1.9f, 7, 185); var m5 = Man(Fac.Yue, 27, 3.1f, 6.6f, 190); var m6 = Man(Fac.Ma, 0, -2.6f, 11, 160, true); var m7 = Man(Fac.Xibei, 2, .6f, 11, 200, true); var m8 = Man(Fac.Bandit, 25, 3.6f, 10, 180);
        void All1(int k) { Act(m0, 0, k > 0); Act(m1, 0, false, k == 1 ? .5f : -1, k == 2 ? .45f : -1); Act(m2, k == 0 ? 0 : 1.4f, false, k == 1 ? .5f : -1, k == 2 ? .45f : -1, 3); Act(m3, 0, k > 0); Act(m4, 0, false, -1, -1, 0, false, k > 0); Act(m5, k == 0 ? 0 : 3.6f, k == 2); Act(m6, 0, false, k == 1 ? .5f : -1, k == 2 ? .45f : -1, 1); Act(m7, 0, k > 0); Act(m8, 0, false, -1, -1, 0, k == 1, false, k == 2); }
        for (int k = 0; k < 3; k++) { for (float e = 0; e < 1.2f; e += Time.deltaTime) { All1(k); yield return null; } Look(At(-1.5f, .8f), 1.9f, At(.2f, 8), 1.05f, 56); yield return null; All1(k); yield return Shot("s7_act" + k); }
        Check("士兵都換成新模型", men.All(x => x.Suit)); var fm = Npc.Make("Farmer", Fac.Civil, At(0, 20), null); Check("平民維持原樣", !fm.Suit); Destroy(fm.gameObject); m0.fac = Fac.Player; var mb = m0.Suit.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name.EndsWith("LOD0")).sharedMaterial; m0.Band(); Check("加入後換上義軍臂章與帽徽", m0.Suit.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name.EndsWith("LOD0")).sharedMaterial != mb);
        foreach (var x in men) Destroy(x.gameObject); string[] cs = { "Idle1", "Run", "Sprint", "CrouchAim", "Walk", "Idle" };
        for (int i = 0; i < 300; i++) { var t = Trooper.Spawn(At((i % 25 - 12) * 1.7f + Random.value * .8f, 9 + i / 25 * 2.6f + Random.value), 180 + Random.Range(-9f, 9), kinds[i / 60 * 4]); t.Play(cs[i / 25 % 6], 0, Random.value); all.Add(t); }
        Look(At(-6, 1), 2.6f, At(2, 22), .8f, 55); yield return W(1.5f); yield return Shot("s4_company"); int n = 0; float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t0 < 3) { n++; yield return null; } float v = n / (Time.realtimeSinceStartup - t0); Check("三百名高畫質士兵幀率", v > 50, $"{v:0} fps {Screen.width}x{Screen.height}");
        foreach (var t in all) Destroy(t.gameObject); Check("城牆換上新石材", Stonework.Dressed > 200, Stonework.Dressed + " 件"); var nj = G_Site("南昌"); World.Hour = 15.6f; P.transform.position = nj.Pos + new Vector3(24, 1, nj.half + 14); yield return W(1.5f); Look(nj.Pos + new Vector3(24, 0, nj.half + 11), 2, nj.Pos + new Vector3(2, 0, nj.half), 3.6f, 58); yield return W(1); yield return Shot("w1_wall"); Look(nj.Pos + new Vector3(3, 0, nj.half + 24), 3, nj.Pos + new Vector3(0, 0, nj.half), 4.2f, 55); yield return W(1); yield return Shot("w2_gate"); cam.fieldOfView = f0; P.enabled = true; if (hud) hud.enabled = true;
    }
    IEnumerator PartZ()      // 高畫質：各種光線下拍照、量幀率
    {
        yield return W(.5f); HUD.Close(); P.maxHp = P.hp = 1e6f; IEnumerator Fps(string n) { int f = 0; float t = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t < 1.5f) { f++; yield return null; } float v = f / (Time.realtimeSinceStartup - t); Check("幀率 " + n, v > 60, $"{v:0} fps {Screen.width}x{Screen.height}"); }
        IEnumerator At(string n, Vector3 q, float hour, float yaw, float pitch) { World.Hour = hour; P.Teleport(q); P.TestLook(yaw, pitch); yield return W(2.2f); HUD.Close(); P.TestLook(yaw, pitch); yield return W(.8f); yield return Shot(n); yield return Fps(n); }
        var bj = G_Site("北京"); var sea = G_Site("泉州漁村"); var w = Wild();
        yield return At("z1_town", bj.Pos + new Vector3(4, 0, 20), 9.5f, 200, 4); yield return At("z2_field", w, 17.1f, 285, 2); yield return At("z3_noon", w, 12, 100, 8);
        var d = sea.PierAt(30); yield return At("z4_sea", new Vector3(d.x, World.PierY, d.y), 16.2f, Mathf.Atan2(sea.sea.x, sea.sea.y) * Mathf.Rad2Deg + 40, 6); yield return At("z5_night", bj.Pos + new Vector3(4, 0, 20), 21, 200, 4);
        World.Hour = 8; G.StartBattle(Fac.Wan, Fac.Zhi, null, 2); var b = G.battle; P.Teleport(b.pos + Vector3.Cross(b.dir, Vector3.up) * 34); yield return W(9); HUD.Close(); b.muster = .1f; yield return W(9); HUD.Close(); P.TestLook(Quaternion.LookRotation(b.pos - P.transform.position).eulerAngles.y, 7); yield return W(.6f); yield return Shot("z6_battle"); yield return Fps("z6_battle");
    }
    static int Straight(out int at)
    {
        int bk = 0; at = 0; float best = 1e9f;
        for (int k = 0; k < ChinaData.Highways; k++)
        {
            var r = Vehicle.Route(k); for (int i = 1; i + 6 < r.Length / 2 - 4; i++) { float s = 0; for (int j = 1; j < 6; j++) s += Vector2.Angle(r[i + j] - r[i + j - 1], r[i + j + 1] - r[i + j]) + Mathf.Abs(World.H(r[i + j].x, r[i + j].y) - World.H(r[i].x, r[i].y)) * 2; if (World.RiverDist(r[i + 3].x, r[i + 3].y) < 60) s += 99; if (s < best) { best = s; bk = k; at = i; } }
        }
        return bk;
    }

    /// <summary>不在預設清單：跑久了的世界裡再測一次行人。</summary>
    IEnumerator PartL() { yield return PartJ(); yield return PartK(); }

    IEnumerator PartK()
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; int rk = Straight(out int e0); var rt = Vehicle.Route(rk); var fwd = new Vector3(rt[e0 + 5].x - rt[e0].x, 0, rt[e0 + 5].y - rt[e0].y).normalized; var side = Vector3.Cross(Vector3.up, fwd); var b0 = World.At(rt[e0].x, rt[e0].y); int good = 0, clean = 0, rounds = 8; var log = new List<string>();
        for (int r = 0; r < rounds; r++)      // 有人一直站在路中間：等一下就慢慢開過去，而且不會撞傷人
        {
            P.Teleport(b0 - fwd * 20 - side * 26); foreach (var v in Vehicle.All.Where(v => v.traffic).ToArray()) Destroy(v.gameObject); yield return null; var men = new List<Actor>();
            for (int i = 0; i < 4; i++) { var x = Npc.Make("CivMan", Fac.Civil, World.At((b0 + fwd * 30 + side * (i - 1.5f)).x, (b0 + fwd * 30 + side * (i - 1.5f)).z), null); x.enabled = false; x.hp = x.maxHp = 100; men.Add(x); }
            var c = Vehicle.Traffic(r % 2 == 0 ? "Car" : "Truck", rk, e0); int hits = 0; Actor.Hurt = (a, dmg, by) => { if (!men.Contains(a)) return; if (Vehicle.bumping) hits++; log.Add($"第{r + 1}輪 {(Vehicle.bumping ? "車撞" : by ? "被" + Factions.Name[(int)by.fac] + "打" : "其他")} {dmg:0} 本車速 {(c ? c.Speed : 0):0.0} 距 {(c ? Vector3.Distance(c.transform.position, a.transform.position) : 0):0} 路上 {Vehicle.All.Count(v => v.traffic)} 輛"); };
            bool ok = false; Time.timeScale = 3; float t0 = Time.time; while (Time.time - t0 < 45 && c && !ok) { ok = Vector3.Dot(c.transform.position - b0, fwd) > 38; yield return null; }
            Time.timeScale = 1; Actor.Hurt = null; if (ok) good++; if (hits == 0) clean++; foreach (var x in men) if (x) Destroy(x.gameObject); if (c) Destroy(c.gameObject); yield return null;
        }
        Check("有人擋路會慢慢通過", good == rounds, $"{good}/{rounds}"); Check("車輛不撞傷擋路的人", clean == rounds, $"{clean}/{rounds} " + string.Join("；", log.Take(12)));
    }

    /// <summary>各地風景，以及人、馬、車都進不了深海。</summary>
    IEnumerator PartQ()
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f;
        IEnumerator Look(string n, Vector3 at, Vector3 to) { P.Teleport(at); P.TestLook(Quaternion.LookRotation(to - P.transform.position).eulerAngles.y, 6); yield return W(1.2f); yield return Shot(n); }
        var b = World.Bridges.OrderBy(x => Vector2.Distance(new Vector2(x.x, x.z), G_Site("武漢").c)).First(); var bd = Quaternion.Euler(0, b.y, 0) * Vector3.forward; {   // 地面到處都要有碰撞、導航不能鑽到地底
            int hole = 0, deep = 0, tot = 0; for (float x = -1960; x < 3360; x += 15) for (float z = -1960; z < 1960; z += 15) { if (World.Shore(x, z) < -30) continue; float h = World.H(x, z); tot++; if (!Physics.Raycast(new Vector3(x, h + 60, z), Vector3.down, out var hit, 140, Art.StaticMask) || hit.point.y < h - 3) { if (hole++ < 6) log.Add($"DIAG 沒有碰撞 {x:0},{z:0} 高{h:0.0}"); } if (h > World.Wade && World.OnNav(new Vector3(x, h, z), 12, out var np) && np.y < World.H(np.x, np.z) - 4) { if (deep++ < 8) log.Add($"DIAG 導航在地底 {np} 地面{World.H(np.x, np.z):0.0}"); } }
            Check("地面沒有破洞", hole == 0, $"{hole}/{tot}"); Check("導航都在地面上", deep <= 3, $"{deep}/{tot}");
        }
        yield return Look("q1_bridge", World.At(b.x, b.z) - bd * 45 + Quaternion.Euler(0, 90, 0) * bd * 16, World.At(b.x, b.z)); log.Add($"INFO 橋 {b} 地面 {World.H(b.x, b.z):0.0} 人 {P.transform.position} 地面 {World.H(P.transform.position.x, P.transform.position.z):0.0} 鏡頭 {Camera.main.transform.position}");
        var sh = G_Site("上海").Pos; float sx = sh.x; while (World.Shore(sx, sh.z) > 26) sx += 2; yield return Look("q2_sea", World.At(sx, sh.z), World.At(sx + 80, sh.z + 40));
        yield return Look("q3_desert", G_Site("哈密").Pos + new Vector3(30, 0, 60), G_Site("吐魯番村").Pos); yield return Look("q4_snow", G_Site("哈爾濱").Pos + new Vector3(10, 0, -85), G_Site("哈爾濱").Pos + new Vector3(80, 0, -200)); yield return Look("q5_south", G_Site("石橋村").Pos + new Vector3(30, 0, 40), G_Site("石橋村").Pos); yield return Look("q6_west", G_Site("打箭爐").Pos + new Vector3(0, 0, 60), G_Site("打箭爐").Pos + new Vector3(-300, 0, 60));
        P.Teleport(World.At(sx, sh.z)); P.TestLook(90, 6); P.testWalk = true; Time.timeScale = 4; yield return new WaitForSeconds(25); P.testWalk = false; Time.timeScale = 1; var q = P.transform.position; Check("人走不進深海", World.H(q.x, q.z) > World.Wade - .4f, $"離岸 {World.Shore(q.x, q.z):0} 水深 {World.Water - World.H(q.x, q.z):0.0}"); yield return Shot("q7_wade");
        P.Teleport(World.At(sx - 6, sh.z)); yield return null; var car = Vehicle.Make("Car", P.transform.position + Vector3.forward * 4, 90, false); yield return W(.5f); P.EnterVehicle(car); drive = car; yield return new WaitForSeconds(9); drive = null; q = car.transform.position; Check("車開不進深海", World.H(q.x, q.z) > World.Wade - .4f && q.y > -6, $"{q:0} 離岸 {World.Shore(q.x, q.z):0}"); P.ExitVehicle(); yield return null; Check("在海邊下車站得住", World.H(P.transform.position.x, P.transform.position.z) > World.Wade - .4f);
        int bad = 0; foreach (var s in World.Sites) { float slope = 0; for (int i = 0; i < 8; i++) { var d = Quaternion.Euler(0, i * 45, 0) * Vector3.forward * (s.r * .8f); slope = Mathf.Max(slope, Mathf.Abs(World.H(s.c.x + d.x, s.c.y + d.z) - s.h)); } if (slope > 1) { bad++; log.Add($"DIAG {s.name} 地面差 {slope:0.0}"); } } Check("每座城的地面都是平的", bad == 0);
    }

    /// <summary>首城後取名立旗、各國旗幟、舊地圖存檔搬家。環境變數 MINGUO_OLD 可以指定舊存檔的資料夾（只讀取，不改動）。</summary>
    IEnumerator PartP()
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; var fort = G_Site("居庸關");
        P.Teleport(A(1, 26)); P.TestLook(200, -12); yield return W(.6f); yield return Shot("p1_flag"); P.Teleport(Game.Seat(Fac.Nra).FlagPos + new Vector3(4, 0, 12)); P.TestLook(200, -14); yield return W(.6f); yield return Shot("p2_nra");
        P.Teleport(fort.Pos + new Vector3(5, 0, -12)); G.Load(fort, true); yield return null; G.DeclareWar(Fac.Zhi); Check("還沒打下城時沒有名號", !G.Named && Factions.Name[0] == "義軍"); G.Capture(fort, Fac.Player); HUD.Close();
        HUD.OpenBrand(true); yield return W(.4f); yield return Shot("p3_brand"); Check("取名畫面會暫停遊戲", HUD.BrandOpen && HUD.Modal); HUD.BrandDone("測試<b>", "山河軍", new[] { 4, 1, 2, 1 }); yield return W(.3f);
        Check("名字、系名、旗幟套用", G.heroName == "測試b" && Factions.Name[0] == "山河軍" && Banner.Data(0)[0] == 4 && HUD.BadgeChar[0] == "山" && !HUD.BrandOpen, G.heroName); Check("城樓換上自己的旗", fort.cloth.GetComponentInChildren<Renderer>().sharedMaterial == Banner.Mat(0)); P.TestLook(-22, -16); yield return W(.6f); yield return Shot("p4_mine");
        G.Codex(); Check("資料庫可以再改", HUD.Find("名號與旗幟") >= 0); yield return Shot("p5_codex"); HUD.Close(); G.Save(); G.SetBrand("", "", null); Check("可以還原成預設", !G.Named && Factions.Name[0] == "義軍"); G.Load(); HUD.Close(); yield return null; Check("名號與旗幟會存檔", G.heroName == "測試b" && Factions.Name[0] == "山河軍" && Banner.Data(0)[1] == 1);
        G.NewGame(2); HUD.Close(); Check("開新遊戲回到無名", !G.Named && Factions.Name[0] == "義軍" && Banner.Data(0)[0] == 0);
        string old = Environment.GetEnvironmentVariable("MINGUO_OLD"); if (old != null) foreach (var f in Directory.GetFiles(old, "*.json"))
        {
            string js = File.ReadAllText(f), nm = Path.GetFileName(f); int Num(string k) => int.Parse(System.Text.RegularExpressions.Regex.Match(js, "\"" + k + "\":(-?\\d+)").Groups[1].Value); if (js.Length < 3000) continue; File.WriteAllText(Game.SlotPath(3), js); File.Delete(Game.SlotPath(3) + ".oldmap"); G.LoadMenu(); Check(nm + " 列在讀檔清單", HUD.Find("舊地圖") >= 0); G.Load(3); yield return null; yield return null;
            Check(nm + " 錢與部隊還在", G.money >= Num("money") && G.party.Count(n => n.hero == null) == Num("soldiers") && G.kills == Num("kills"), $"大洋 {Num("money")}→{G.money} 士兵 {Num("soldiers")}→{G.party.Count(n => n.hero == null)} 軍籍 {Factions.Name[(int)G.allegiance]} 部隊 {string.Join("、", G.party.Where(n => n.unit != null).GroupBy(n => Factions.Name[(int)n.origin]).Select(x => x.Key + x.Count()))}");
            Check(nm + " 從青石村出發", Vector3.Distance(P.transform.position, G_Site("青石村").Pos) < 30 && !P.dead); HUD.Close(); G.slot = 3; G.Save(); Check(nm + " 舊檔有備份、新檔可再讀", File.Exists(Game.SlotPath(3) + ".oldmap") && File.ReadAllText(Game.SlotPath(3) + ".oldmap") == js); int m = G.money; G.money = 0; G.Load(3); Check(nm + " 存成新格式", G.money == m && HUD.LastTitle != "換到新地圖"); HUD.Close(); yield return null;
        }
        for (int k = 0; k <= Game.SlotCount; k++) foreach (var x in new[] { "", ".bak", ".tmp", ".oldmap" }) File.Delete(Game.SlotPath(k) + x);
    }

    /// <summary>出海：漁村碼頭、全隊上船、渡海到台灣登陸、日本本島。</summary>
    IEnumerator PartR()
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; var ports = World.Sites.Where(s => s.dock.HasValue).ToList(); int badPier = 0, badSea = 0, badDir = 0; Vector3 Pier(Site s, float d) { var q = s.PierAt(d); return new Vector3(q.x, World.PierY, q.y); }
        bool Walk(Vector3 a, Vector3 b) { var np = new UnityEngine.AI.NavMeshPath(); return World.OnNav(a, 4, out var u) && World.OnNav(b, 2, out var v) && UnityEngine.AI.NavMesh.CalculatePath(u, v, UnityEngine.AI.NavMesh.AllAreas, np) && np.status == UnityEngine.AI.NavMeshPathStatus.PathComplete; }
        foreach (var s in ports) if (!Walk(s.Pos + Vector3.right * 4, Pier(s, 40))) { badPier++; log.Add($"DIAG {s.name} 走不到碼頭 {s.dock} 朝 {s.sea}"); } Check("每座漁村都走得到碼頭", ports.Count == 14 && badPier == 0, $"{ports.Count} 座");
        // 用腳把每座碼頭從岸上走到船邊，再從碼頭側邊跳海會回到橋上
        int stuck = 0, mute = 0; HUD.Close(); Time.timeScale = 4; foreach (var s in ports)
        {
            P.Teleport(World.At(s.PierAt(-5).x, s.PierAt(-5).y)); P.TestLook(Mathf.Atan2(s.sea.x, s.sea.y) * Mathf.Rad2Deg, 8); G.BoatTick(); yield return null; P.testWalk = true; float ws = Time.time; while (Time.time - ws < 16 && Flat(P.transform.position, Pier(s, 38)) > 2.5f) yield return null; P.testWalk = false; yield return null; yield return null;
            float left = Flat(P.transform.position, Pier(s, 38)); if (left > 3) { stuck++; log.Add($"DIAG {s.name} 走到一半卡住，離船邊還有 {left:0.0} 公尺，高 {P.transform.position.y:0.0}"); } if (P.prompt == null || !P.prompt.Contains("上船")) { mute++; log.Add($"DIAG {s.name} 沒有上船提示 {P.prompt}"); }
        }
        Check("每座碼頭都能用走的走到船邊", stuck == 0, $"{ports.Count - stuck}/{ports.Count}"); Check("走到船邊都能上船", mute == 0); { var s = ports[0]; P.Teleport(Pier(s, 30)); P.TestLook(Mathf.Atan2(s.sea.y, -s.sea.x) * Mathf.Rad2Deg, 8); P.testWalk = true; yield return new WaitForSeconds(5); P.testWalk = false; yield return new WaitForSeconds(1); Check("從碼頭掉下海會回到橋上", P.transform.position.y > -.6f, $"{P.transform.position:0.0}"); } Time.timeScale = 1;
        var o = World.Sites.First(s => s.name == "泉州漁村"); P.Teleport(Pier(o, 4)); G.BoatTick(); foreach (var s in ports) if (s != o) { G.SetWaypoint(s.Pos); bool wet = G.route.Any(q => World.Shore(q.x, q.z) < -4); if (G.route.Count < 3 || s.isle != o.isle && !wet) { badSea++; log.Add($"DIAG 到不了 {s.name} {G.route.Count}"); } } Check("每座漁村都有路線可到", badSea == 0);
        foreach (var s in World.Sites.Where(s => s.Capturable)) for (int i = 0; i < 8; i++) { var d = Game.LandDirTest(s, Quaternion.Euler(0, i * 45, 0) * Vector3.forward); var q = s.Pos + d * (s.kind == SiteKind.Town ? s.half + 48 : 108); if (World.Shore(q.x, q.z) < 14 || !World.OnNav(World.At(q.x, q.z), 6, out _)) { badDir++; log.Add($"DIAG {s.name} 攻方會站在海裡 {World.Shore(q.x, q.z):0}"); break; } } Check("攻城部隊都站在陸地上", badDir == 0);
        for (int i = 0; i < 12; i++) G.Recruit(Fac.Nra, i < 3 ? 1 : 0); G.JoinHero(G.Heroes[0]); yield return W(.3f); foreach (var n in G.party) n.JumpTo(P.transform.position); var horse = Horse.Make(o.Pos, 0, true); World.OnNav(o.PierAt(-8).x * Vector3.right + o.PierAt(-8).y * Vector3.forward + Vector3.up * World.H(o.PierAt(-8).x, o.PierAt(-8).y), 6, out var hp0); horse.JumpTo(hp0); horse.bag.Add(1);
        P.Teleport(Pier(o, 38)); P.TestLook(Mathf.Atan2(-o.sea.x, -o.sea.y) * Mathf.Rad2Deg, 8); yield return W(1); yield return Shot("r1_pier"); var boat = Boat.All.OrderBy(b => b.Gap(P.transform.position)).First(); Check("碼頭邊有船、提示可以上船", P.prompt != null && P.prompt.Contains("上船"), P.prompt); int men = G.party.Count;
        G.Board(boat); yield return W(.6f); Check("全隊人馬都上船", boat.crew.Count == men && men == 13 && G.party.All(n => n.aboard && Vector3.Distance(n.transform.position, boat.transform.position) < 14) && horse.transform.parent == boat.transform, $"{boat.crew.Count}/{men}");
        P.TestLook(boat.transform.eulerAngles.y + 35, 14); yield return W(1); yield return Shot("r2_aboard"); var tw = World.Sites.First(s => s.name == "鹿港漁村"); G.SetWaypoint(tw.Pos); Check("海上也有導航路線", G.route.Count > 3, $"{G.route.Count} 點 {G.RouteLength:0} 公尺"); var path = G.route.ToList();
        var foe = G.Soldier(Fac.Japan, o.Pos, null); foe.target = P; float hpB = P.hp; Time.timeScale = 3; float t0 = Time.time; bool shot = false, wetOk = true; int leg = 1; while (Time.time - t0 < 160)
        {
            var me = boat.transform.position; while (leg < path.Count - 1 && Flat(path[leg], me) < 32) leg++; if (World.Shore(path[leg].x, path[leg].z) > -4 && Flat(path[leg], me) < 60 || leg >= path.Count - 1) break; var to = path[leg] - me; float a = Vector3.SignedAngle(boat.transform.forward, new Vector3(to.x, 0, to.z), Vector3.up); sailTurn = Mathf.Clamp(a / 20, -1, 1); sailGas = Mathf.Abs(a) > 60 ? .3f : 1; sailing = boat; boat.auto = true; wetOk &= World.Shore(me.x, me.z) < -4;
            if (!shot && Time.time - t0 > 14) { shot = true; Time.timeScale = 1; yield return Shot("r3_sea"); G.Save(); Time.timeScale = 3; } yield return null;
        }
        sailing = null; boat.auto = false; Time.timeScale = 1; log.Add($"INFO 渡海 {Time.time - t0:0} 秒"); var bp = boat.transform.position; Check("開得到台灣外海、沒有穿過陸地", wetOk && Flat(bp, tw.Pos) < 160, $"離鹿港 {Flat(bp, tw.Pos):0} 公尺"); Check("船上的人不會被打", P.hp >= hpB - 1 && G.party.All(n => !n.dead)); yield return W(2.5f);
        Check("靠岸有登陸提示", P.prompt != null && P.prompt.Contains("登陸"), P.prompt); var at = boat.Landing; if (at.HasValue) { boat.Leave(at.Value); yield return W(.6f); }
        Check("全隊在台灣登陸", !P.boat && World.Isle(P.transform.position.x, P.transform.position.z) == tw.isle || World.Shore(P.transform.position.x, P.transform.position.z) > -26 && P.transform.position.y > World.Water, $"{P.transform.position:0}"); Check("部下和馬都在身邊", G.party.Count == men && G.party.All(n => !n.aboard && Vector3.Distance(n.transform.position, P.transform.position) < 30) && Vector3.Distance(horse.transform.position, P.transform.position) < 40 && horse.bag.Count == 1, $"馬 {Vector3.Distance(horse.transform.position, P.transform.position):0}m"); P.TestLook(Mathf.Atan2(-tw.sea.x, -tw.sea.y) * Mathf.Rad2Deg, 8); yield return W(1.5f); yield return Shot("r4_landed"); Check("登陸後走得進村", Walk(P.transform.position, tw.Pos + Vector3.right * 4)); if (foe) Destroy(foe.gameObject);
        G.Load(); HUD.Close(); yield return null; yield return null; Check("在海上存檔，讀回來在出發的碼頭", !P.boat && Flat(P.transform.position, o.Pos) < 100 && G.party.Count == men && G.party.All(n => !n.aboard), $"{P.transform.position:0} 部下 {G.party.Count}"); G.BoatTick(); Check("碼頭還有船", Boat.All.Any(b => b.Gap(P.transform.position) < 26));
        {
            G.money = 777; G.Save(); string js = File.ReadAllText(Game.SlotPath(G.slot)); foreach (var k in new[] { "owners", "loyalty", "tax", "recruits", "troops", "vaultAt", "cash" }) js = System.Text.RegularExpressions.Regex.Replace(js, "(\"" + k + "\":\\[)([^\\]]*)\\]", m => m.Groups[1].Value + string.Join(",", m.Groups[2].Value.Split((char)44).Take(85)) + "]"); File.WriteAllText(Game.SlotPath(3), js); G.money = 0; G.Load(3); HUD.Close(); yield return null; Check("昨天的新地圖存檔可以接著玩", G.money == 777 && G.party.Count == men && World.Sites.First(s => s.name == "東京").owner == Fac.Japan && World.Sites.First(s => s.name == "塘沽漁村").owner == Fac.Zhi, $"大洋 {G.money} 部下 {G.party.Count}");
        }
        // 台灣的攻城戰與各地風景
        P.maxHp = P.hp = 1e6f; var isle = World.Sites.First(s => s.name == "台南"); P.Teleport(isle.Pos + new Vector3(4, 0, 0)); G.StartBattle(Fac.Nra, Fac.Japan, isle); var g = G.battle; float wt = Time.time; while (!g.live && Time.time - wt < 8) yield return null; yield return W(.8f); Check("台灣的攻城戰兩軍都在陸地上", g.live && g.ua.Count > 10 && g.ua.All(n => World.Shore(n.transform.position.x, n.transform.position.z) > 4), $"攻 {g.ua.Count} 守 {g.ub.Count}"); HUD.Close(); G.Capture(isle, Fac.Player); HUD.Close(); Check("台灣可以攻佔", isle.owner == Fac.Player); yield return null;
        IEnumerator Look(string n, Vector3 from, Vector3 to, float pitch) { World.Hour = 10; P.maxHp = P.hp = 1e6f; P.Teleport(from); HUD.Close(); P.TestLook(Quaternion.LookRotation(to - P.transform.position).eulerAngles.y, pitch); yield return W(1.3f); yield return Shot(n); }
        var tk = World.Sites.First(s => s.name == "東京"); yield return Look("r5_tokyo", tk.Pos + new Vector3(5, 0, 58), tk.Pos + new Vector3(-37, 0, 30), -6); yield return Look("r6_fuji", World.At(2990, 225), World.At(2901, 256), -14); yield return Look("r7_taipei", World.Sites.First(s => s.name == "台北").Pos + new Vector3(-8, 0, 30), World.Sites.First(s => s.name == "台北").Pos + new Vector3(-37, 0, 36), -8); var yk = World.Sites.First(s => s.name == "橫濱漁港"); yield return Look("r8_yokohama", yk.Pos, Pier(yk, 30), 6);
        HUD.ClearLog(); HUD.OpenMap(1); yield return W(.4f); yield return Shot("r9_map"); HUD.Close(); for (int k = 0; k <= Game.SlotCount; k++) foreach (var x in new[] { "", ".bak", ".tmp", ".oldmap" }) File.Delete(Game.SlotPath(k) + x);
    }
    Boat sailing; float sailTurn, sailGas; static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }

    IEnumerator PartU()      // 直接攻打據點：街壘、補兵、拿下中心
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; G.rel[(int)Fac.Feng] = -80;
        foreach (var name in new[] { "瀋陽", "山海關" })
        {
            var s = G_Site(name); bool town = s.kind == SiteKind.Town; float t0; if (s.live) G.Unload(s); s.troops = 10; P.Teleport(s.Pos + Vector3.forward * (town ? 90 : 60)); G.Load(s, true); while (s.filling) yield return null; yield return W(1); HUD.Close(); Check(name + "備戰時擺出掩體", s.works && s.works.childCount > (town ? 45 : 8), $"{(s.works ? s.works.childCount : 0)} 件");
            var np = new UnityEngine.AI.NavMeshPath(); World.OnNav(s.Pos, 6, out var mid); foreach (var d in town ? new[] { Vector3.forward, Vector3.right, Vector3.left } : new[] { Vector3.forward, Vector3.right, Vector3.left, Vector3.back }) { bool ok = World.OnNav(s.Pos + d * (town ? 75 : 40), 10, out var from) && UnityEngine.AI.NavMesh.CalculatePath(from, mid, UnityEngine.AI.NavMesh.AllAreas, np) && np.status == UnityEngine.AI.NavMeshPathStatus.PathComplete; float len = 0; for (int i = 1; i < np.corners.Length; i++) len += Vector3.Distance(np.corners[i - 1], np.corners[i]); Check($"{name}繞過街壘走得到中心 {d.x:0}/{d.z:0}", ok && (!town || len > 78), $"{len:0} 公尺"); }
            P.Teleport(s.Pos + Vector3.forward * (town ? 53 : 34)); P.TestLook(180, 6); yield return W(.5f); yield return Shot(town ? "u1_street" : "u3_fort"); P.Teleport(s.Pos + Vector3.forward * (town ? 90 : 60)); yield return null;
            int g0 = s.garrison.Count; foreach (var n in s.garrison.Take(4).ToList()) n.Damage(9999, P, n.Chest + Vector3.up * 3, Vector3.forward); Time.timeScale = 4; yield return new WaitForSeconds(45); Check(name + "沒攻進去就一直補兵", s.fight > 0 && !s.seized && s.garrison.Count > g0 - 4, $"{g0} → 殺 4 人 → {s.garrison.Count}");
            P.Teleport(s.Pos + new Vector3(3, 0, 3)); t0 = Time.time; bool cut = false; int left = 0; Time.timeScale = 3; while (Time.time - t0 < 90 && s.owner == Fac.Feng) { if (s.seized && !cut) { cut = true; left = s.garrison.Count; } foreach (var n in Actor.All.OfType<Npc>().Where(n => !n.dead && n.fac == Fac.Feng && Flat(n.transform.position, s.Pos) < 32).Take(1).ToList()) n.Damage(9999, P, n.Chest + Vector3.up * 3, Vector3.forward); if (!cut && P.transform.position.y > -50 && Flat(P.transform.position, s.Pos) > 12) P.Teleport(s.Pos + new Vector3(3, 0, 3)); yield return null; } Time.timeScale = 1;
            Check(name + "拿下中心後斷援", cut, $"當時守軍 {left}"); Check(name + "清完守軍就佔領", s.owner == Fac.Player, $"{Time.time - t0:0} 秒 守軍 {s.garrison.Count}"); yield return null; Check(name + "佔領後掩體撤掉", !s.works); HUD.Close(); yield return Shot(town ? "u2_taken" : "u4_taken");
        }
        for (int k = 0; k <= Game.SlotCount; k++) File.Delete(Game.SlotPath(k));
    }

    IEnumerator Part2()      // F1 指揮棋盤：分隊、站位、派到格子、衝鋒走在玩家前面
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; var field = Wild(); P.Teleport(field); P.TestLook(0, 10); yield return W(1); P.transform.rotation = Quaternion.identity; HUD.OpenCommand(); Check("沒有部下時打不開棋盤", !HUD.CommandOpen);
        for (int i = 0; i < 10; i++) G.Recruit(Fac.Zhi, i < 3 ? 1 : 0); yield return null; int bl = 0; foreach (var n in G.party) if (!n.Mounted) n.Equip(bl++ < 4 ? Weapon.Dadao : Weapon.Rifle); foreach (var n in G.party) n.JumpTo(field + new Vector3(Random.Range(-6f, 6f), 0, -8)); G.Regroup(true); Check("分成步兵、槍兵、騎兵三隊", G.squadN[0] == 4 && G.squadN.Sum() == G.party.Count && G.squadN[1] > 0, string.Join("/", G.squadN));
        Vector3 Rel(Npc n) { var d = n.transform.position - P.transform.position; return Quaternion.Euler(0, -P.CamYaw, 0) * d; }      // 以鏡頭方向為準，不是身體
        IEnumerator Do(int mask, int m, float sec) { G.Command(mask, m); Time.timeScale = 4; yield return new WaitForSeconds(sec); Time.timeScale = 1; }
        yield return Do(7, Game.Front, 16); Check("走在我前面", G.party.All(n => Rel(n).z > 4), string.Join(" ", G.party.Select(n => $"{Rel(n).z:0}"))); yield return Shot("k1_front"); P.TestLook(90, 10); Time.timeScale = 4; yield return new WaitForSeconds(20); Time.timeScale = 1; Check("轉頭後隊伍跟著換到新的前方", G.party.All(n => Rel(n).z > 4), string.Join(" ", G.party.Select(n => $"{Rel(n).z:0}"))); P.TestLook(0, 10); yield return W(.8f);
        yield return Do(7, Game.Follow, 16); float Back(Npc n) => Vector3.Dot(n.transform.position - P.transform.position, P.transform.forward); Check("跟在我後面", G.party.All(n => Back(n) < 1), string.Join(" ", G.party.Select(n => $"{Back(n):0}")));      // 跟隨是排在身體後面，轉鏡頭不會讓他們繞圈
        yield return Do(7, Game.Left, 16); Check("守左翼", G.party.All(n => Rel(n).x < -4), string.Join(" ", G.party.Select(n => $"{Rel(n).x:0}"))); yield return Do(7, Game.Guard, 16); Check("圍著我保護", G.party.All(n => Rel(n).magnitude < 9) && G.party.Any(n => Rel(n).z > 2) && G.party.Any(n => Rel(n).z < -2)); yield return Shot("k2_guard");
        HUD.OpenCommand(); yield return W(.2f); Check("F1 棋盤打得開", HUD.CommandOpen && HUD.Modal); HUD.PickSquad(1); HUD.SendTo(3, 8); HUD.PickSquad(2); HUD.SendTo(9, 7); yield return W(.2f); yield return Shot("k3_board"); var goal = G.spot[0]; HUD.Close(); Time.timeScale = 4; yield return new WaitForSeconds(24); Time.timeScale = 1;
        Check("步兵走到指定的格子", G.mode[0] == Game.GoTo && G.party.Where(n => n.squadId == 0).All(n => Flat(n.transform.position, goal) < 12), string.Join(" ", G.party.Where(n => n.squadId == 0).Select(n => $"{Flat(n.transform.position, goal):0}"))); Check("沒被點名的隊伍命令不變", G.mode[2] == Game.Guard && G.party.Where(n => n.squadId == 2).All(n => Rel(n).magnitude < 12));
        HUD.OpenCommand(); yield return W(.2f); HUD.TestDrag(0, 5, 6); HUD.TestDrag(1, 7, 6); yield return W(.6f); yield return Shot("k6_drag"); HUD.Close(); var cell = G.spot[0]; Time.timeScale = 4; yield return new WaitForSeconds(20); Time.timeScale = 1; Check("拖旗子就派隊伍過去", G.mode[0] == Game.GoTo && G.flags[0] && G.flags[0].gameObject.activeSelf && Flat(G.flags[0].transform.position, cell) < 1 && G.party.Where(n => n.squadId == 0).All(n => Flat(n.transform.position, cell) < 12)); P.TestLook(0, 8); yield return W(.4f); yield return Shot("k7_flag"); HUD.PickSquad(7); P.TestLook(60, 8); yield return W(.4f); G.PlantFlag(); yield return W(.3f); float ang = Vector3.Angle(G.spot[0] - P.transform.position, Quaternion.Euler(0, 60, 0) * Vector3.forward); Check("按 B 把旗插在看著的地方", G.order == Game.GoTo && G.flags.All(f => f && f.gameObject.activeSelf) && ang < 25, $"{ang:0} 度，{Flat(G.spot[0], P.transform.position):0} 公尺"); var back0 = P.transform.position; var fl = G.flags[0].transform; P.Teleport(fl.position - fl.forward * 1.5f + fl.right * .3f); P.TestLook(fl.eulerAngles.y, -8); yield return W(.6f); yield return Shot("k8_near"); P.Teleport(fl.position + fl.forward * 1.5f + fl.right * .3f); P.TestLook(fl.eulerAngles.y + 180, -8); yield return W(.6f); yield return Shot("k9_back"); P.Teleport(back0); P.TestLook(0, 10); yield return Do(7, Game.Follow, 14); Check("換命令後旗子收起來", G.flags.All(f => !f.gameObject.activeSelf)); var foe = G.Soldier(Fac.Bandit, World.At(field.x, field.z + 170), null); foe.enabled = false; foe.maxHp = foe.hp = 1e6f; G.rel[(int)Fac.Bandit] = -80; foe.squad = true; float far = G.party.Average(n => Flat(n.transform.position, foe.transform.position)); yield return Do(7, Game.Charge, 14); float now = G.party.Average(n => Flat(n.transform.position, foe.transform.position)); Check("衝鋒會主動往遠處的敵人推進", now < far - 40 && G.party.Average(n => Rel(n).z) > 30, $"{far:0} → {now:0} 公尺"); yield return Shot("k4_charge");
        yield return Do(7, Game.Hold, 1); var was = G.party.ToDictionary(n => n, n => n.transform.position); Destroy(foe.gameObject); Time.timeScale = 3; yield return new WaitForSeconds(5); Time.timeScale = 1; Check("固守時不亂跑", G.party.All(n => Flat(n.transform.position, was[n]) < 5)); G.order = 0; Check("舊的全軍命令還能用", G.mode.All(m => m == 0) && G.order == 0); yield return Pals();
    }

    IEnumerator Pals()      // 幫過日軍之後，那批日軍不會回頭打你
    {
        const Fac J = Fac.Japan; IEnumerable<Npc> Near() => Actor.All.OfType<Npc>().Where(n => !n.dead && !n.follower && n.fac == J && Flat(n.transform.position, P.transform.position) < 160); foreach (var n in G.party.ToArray()) if (n) Destroy(n.gameObject); G.party.Clear();
        foreach (int win in new[] { 0, 1, -1 })      // 野戰：打贏、打輸、不了了之
        {
            G.rel[(int)J] = -80; Game.SetWarPublic(J, Fac.Zhi); G.StartBattle(J, Fac.Zhi, null, 0); var b = G.battle; P.Teleport(b.pos + b.dir * 75); for (int i = 0; i < 40 && b.ua.Count == 0; i++) yield return W(.25f); HUD.Close(); bool foe = Near().Any(n => Game.Hostile(n, P)); G.TakeSide(0); G.EndBattle(win); yield return W(1.5f);
            Check($"幫日軍野戰後不會被打（結果 {win}）", foe && Near().Any() && G.rel[(int)J] <= -20 && Near().All(n => !Game.Hostile(n, P)), $"日軍 {Near().Count()} 人"); foreach (var n in Actor.All.OfType<Npc>().ToArray()) if (!n.follower) Destroy(n.gameObject); yield return null;
        }
        var s = G_Site("山海關"); Game.SetWarPublic(J, s.owner); G.rel[(int)J] = -80; G.StartBattle(J, s.owner, s); var g = G.battle; P.Teleport(s.Pos + g.dir * 90); for (int i = 0; i < 40 && g.ua.Count == 0; i++) yield return W(.25f); HUD.Close(); G.TakeSide(0); yield return W(.5f);
        foreach (var n in g.ua) n.JumpTo(s.Pos + new Vector3(Random.Range(-9f, 9f), 0, Random.Range(-9f, 9f))); foreach (var n in Actor.All.OfType<Npc>().Where(n => n.fac == s.home && !n.follower).ToArray()) Destroy(n.gameObject); yield return null; G.Capture(s, J); P.Teleport(s.Pos + new Vector3(4, 0, 12)); yield return W(3);
        Check("幫日軍攻下據點後，守軍不會翻臉", s.owner == J && G.battle == null && s.garrison.Count > 3 && Near().All(n => !Game.Hostile(n, P)), $"守軍 {s.garrison.Count}，附近日軍 {Near().Count()}"); float hp = P.hp; Time.timeScale = 3; yield return new WaitForSeconds(25); Time.timeScale = 1; HUD.Close();
        Check("站在他們中間也不會掉血", P.hp >= hp - 1 && Near().All(n => !Game.Hostile(n, P)), $"{hp - P.hp:0}，守軍 {s.garrison.Count}"); yield return Shot("k5_pals");
        var m = Near().OrderBy(n => Flat(n.transform.position, P.transform.position)).First(); foreach (var n in Near()) n.palUntil = 0; m.maxHp = m.hp = 900; m.Damage(10, P, m.Chest, Vector3.forward); Check("第一下只是警告", !Game.Hostile(m, P) && m.hp == 900); yield return W(1); m.Damage(10, P, m.Chest, Vector3.forward); Check("再打就翻臉", Game.Hostile(m, P) && m.hp < 900 && !s.pal);
    }

    IEnumerator Part3()      // 沙漠、叢林、會戰場地的廢墟、長城、士兵找掩體
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; HUD.Close();
        IEnumerator See(string n, Vector3 at, Vector3 to, float pitch) { P.Teleport(at); HUD.ClearLog(); HUD.Close(); P.TestLook(Quaternion.LookRotation(to - at).eulerAngles.y, pitch); yield return W(1.6f); HUD.ClearLog(); yield return Shot(n); int f = 0; float t = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t < 1.5f) { f++; yield return null; } float v = f / (Time.realtimeSinceStartup - t); Check("地形幀率 " + n, v > 45, $"{v:0} fps"); }
        Vector3 Field(int i, float dx, float dz) => World.At(World.Fields[i].x + dx, World.Fields[i].y + dz); int F0(FieldKind k) => System.Array.IndexOf(World.Kinds, k);
        Check("每個會戰場地都有種類", World.Kinds.Length == World.Fields.Length && World.FieldName.Length == World.Fields.Length); Check("長城蓋好了", World.WallTop.Count > 400 && World.Ramps.Count > 10, $"{World.WallTop.Count * 2} 公尺，{World.Ramps.Count} 個斜坡");
        var bad = new List<string>(); var np = new UnityEngine.AI.NavMeshPath(); for (int i = 0; i < World.Fields.Length; i++) for (int k = 0; k < 4; k++) { float an = k * Mathf.PI / 4; var d = new Vector3(Mathf.Sin(an), 0, Mathf.Cos(an)) * 62; var c = Field(i, 0, 0); bool ok = World.OnNav(World.At(c.x + d.x, c.z + d.z), 8, out var u) & World.OnNav(World.At(c.x - d.x, c.z - d.z), 8, out var v) && UnityEngine.AI.NavMesh.CalculatePath(u, v, -1, np) && np.status == UnityEngine.AI.NavMeshPathStatus.PathComplete; if (!ok) bad.Add(World.FieldName[i] + k * 45); }
        Check("每個戰場四面都走得通", bad.Count == 0, string.Join("、", bad)); var few = Enumerable.Range(0, World.Fields.Length).Where(i => World.Kinds[i] != FieldKind.Woods && World.Covers[i].Count < (World.Kinds[i] == FieldKind.Jungle ? 2 : 10)).Select(i => World.FieldName[i] + World.Covers[i].Count); Check("廢墟裡有足夠的掩體", !few.Any(), string.Join("、", few));
        var gone = new List<string>(); foreach (var rd in new[] { ("北京", "張家口"), ("北京", "承德"), ("大同", "歸綏"), ("蘭州", "嘉峪關") }) { World.OnNav(G_Site(rd.Item1).Pos + Vector3.forward * (G_Site(rd.Item1).half + 12), 10, out var u); World.OnNav(G_Site(rd.Item2).Pos + Vector3.back * (G_Site(rd.Item2).half + 14), 12, out var v); var at = u; bool ok = false; for (int q = 0; q < 14 && !ok; q++) { UnityEngine.AI.NavMesh.CalculatePath(at, v, -1, np); if (np.corners.Length == 0) break; var e = np.corners[np.corners.Length - 1]; ok = Flat(e, v) < 6; if (Flat(e, at) < 3) break; at = e; } if (!ok) gone.Add($"{rd.Item1}到{rd.Item2} 剩 {Flat(at, v):0} 公尺"); } Check("長城沒有擋死路", gone.Count == 0, string.Join("、", gone));
        // 走上長城
        var rp = World.Ramps[World.Ramps.Count / 3]; P.Teleport(rp.at - rp.dir * 2); yield return W(.4f); P.TestLook(Quaternion.LookRotation(rp.dir).eulerAngles.y, 8); float y0 = World.H(rp.at.x, rp.at.z), up = 0; P.testWalk = true; float t0 = Time.time; while (Time.time - t0 < 9 && up < 5) { up = P.transform.position.y - World.H(P.transform.position.x, P.transform.position.z); yield return null; } P.testWalk = false; Check("從坍塌處走得上長城", up > 5, $"離地 {up:0.0}"); yield return W(.3f); yield return Shot("n1_walltop");
        int mid = World.WallTop.Count / 4; var wt = World.WallTop[mid]; var wd = (World.WallTop[mid + 4] - wt).normalized; yield return See("n2_wall", World.WallTop[mid] - wd * 6, wt + wd * 40, 4); var west = World.WallTop[World.WallTop.Count - 60]; yield return See("n3_westwall", World.At(west.x + 22, west.z - 34), west, 2);
        yield return See("n4_desert", World.At(-1430, 1010), World.At(-1300, 1060), 4); var js = World.Fields[F0(FieldKind.Jungle)]; yield return See("n5_jungle", World.At(js.x - 40, js.y - 36), World.At(js.x, js.y), 4);
        Vector2 deep = default; float dj = -1; for (float x = -700; x < 800; x += 37) for (float z = -1700; z < -900; z += 37) if (!World.Sites.Any(q => Vector2.Distance(q.c, new Vector2(x, z)) < 140) && World.Shore(x, z) > 80 && World.RiverDist(x, z) > 60) { float j = World.Jungle(x, z) + World.Jungle(x + 25, z) + World.Jungle(x, z + 25); if (j > dj) { dj = j; deep = new Vector2(x, z); } } yield return See("n6_forest", World.At(deep.x, deep.y), World.At(deep.x + 20, deep.y + 20), 3); Check("野外也有叢林", dj > 1.8f, $"{dj / 3:0.00}");
        int st = F0(FieldKind.Street); yield return See("n7_street", Field(st, 0, -52), Field(st, 0, 0), 6); yield return See("n8_ruins", Field(F0(FieldKind.Ruins), 44, -44), Field(F0(FieldKind.Ruins), 0, 0), 6); yield return See("n9_mud", Field(16, -48, -44), Field(16, 0, 0), 6);
        // 巷戰和遺跡：打得完，而且士兵會用掩體
        foreach (int k in new[] { st, 16 })
        {
            foreach (var n in Actor.All.OfType<Npc>().Where(n => !n.follower).ToArray()) Destroy(n.gameObject); yield return null; Game.SetWarPublic(Fac.Zhi, Fac.Wan); G.StartBattle(Fac.Zhi, Fac.Wan, null, 1); var b = G.battle; b.pos = Field(k, 0, 0); b.name = World.FieldName[k]; b.asked = true; var side = Vector3.Cross(b.dir, Vector3.up); P.Teleport(b.pos + side * 58); HUD.Close(); int tc = Npc.TookCover; for (int q = 0; q < 40 && !b.live; q++) yield return W(.25f); yield return W(1); b.muster = 1; b.ra = b.rb = 14; Time.timeScale = 6; t0 = Time.time; bool shot = false; int n0 = b.Na, m0 = b.Nb;
            while (G.battle == b && Time.time - t0 < 400) { if (!shot && Time.time - t0 > 24) { shot = true; Time.timeScale = 1; P.TestLook(Quaternion.LookRotation(b.pos - P.transform.position).eulerAngles.y, 9); yield return W(.6f); HUD.Close(); HUD.ClearLog(); yield return Shot(k == st ? "o1_streetfight" : "o2_mudfight"); Time.timeScale = 6; } yield return null; } Time.timeScale = 1;
            if (G.battle == b) foreach (var u in b.ua.Take(5).Concat(b.ub.Take(5))) if (u) log.Add("DIAG " + u.Doing); Check($"{World.FieldName[k]}的仗打得完", G.battle != b, $"{Time.time - t0:0} 秒，{n0}:{m0} 剩 {b.Na}:{b.Nb}"); Check($"{World.FieldName[k]}士兵會找掩體", Npc.TookCover - tc > 8, $"{Npc.TookCover - tc} 次"); G.battle = null;
        }
        // 叢林看不遠
        foreach (var n in Actor.All.OfType<Npc>().ToArray()) Destroy(n.gameObject);
    }

    IEnumerator Tour()      // 世界知識四頁
    {
        HUD.Close(); G.Codex(); Pick("世界知識"); Check("世界知識打得開", HUD.LoreOpen); yield return W(.3f); yield return Shot("y1_rel"); HUD.OpenLore(1, (int)Fac.Feng); yield return W(.3f); yield return Shot("y2_nations"); HUD.OpenLore(1, 0); yield return W(.3f); yield return Shot("y3_me"); HUD.OpenLore(2, (int)Fac.Nra); yield return W(.3f); yield return Shot("y4_people"); HUD.OpenLore(2, 0); yield return W(.3f); yield return Shot("y5_heroes"); HUD.OpenLore(3, (int)Fac.Japan); yield return W(.3f); yield return Shot("y6_troops"); HUD.OpenLore(3, (int)Fac.Chuan); yield return W(.3f); yield return Shot("y7_troops");
        Check("民國紀年", Chronicle.Date(1) == "民國十一年一月" && Chronicle.Date(187) == "民國二十六年七月", Chronicle.Date(187)); { int d0 = G.day; float odds = Chronicle.Odds; int n0 = System.Array.FindIndex(Chronicle.All, e => e.name == "東北戰事"), at = Chronicle.All[n0].At; Chronicle.Load(null);
            Chronicle.Odds = 0; G.day = at - 1; World.Hour = 23.999f; yield return W(1.5f); Check("戰事不一定發生", G.day == at && Chronicle.Began.All(q => q == 0) && Chronicle.Era(Fac.Feng) == 1);
            Chronicle.Odds = 1; G.day = at - 1; World.Hour = 23.999f; var own = World.Sites.Select(s => s.owner).ToArray(); int men = G.armies.Where(r => !r.live && (r.fac == Fac.Feng || r.fac == Fac.Japan)).Sum(r => r.n); yield return W(1.5f);
            Check("戰事開打：雙方交戰、增兵一樣多", Game.AtWar(Fac.Feng, Fac.Japan) && Chronicle.Era(Fac.Feng) == Chronicle.Boost && Chronicle.Era(Fac.Japan) == Chronicle.Boost && Chronicle.Era(Fac.Dian) == 1); Check("開打時城池不變", World.Sites.Select(s => s.owner).SequenceEqual(own)); int men2 = G.armies.Where(r => !r.live && (r.fac == Fac.Feng || r.fac == Fac.Japan)).Sum(r => r.n); Check("將領部隊補了兵", men2 > men, $"{men} → {men2}");
            Check("將領接到進攻對手的命令", G.armies.Any(r => r.fac == Fac.Feng && r.target.owner == Fac.Japan) && G.armies.Any(r => r.fac == Fac.Japan && r.target.owner == Fac.Feng)); G.day = at + Chronicle.Span; Check("戰事結束後恢復平常", Chronicle.Era(Fac.Feng) == 1); Chronicle.Load(null); Chronicle.Odds = odds; G.day = d0; World.Hour = 10; }
        {   // 從軍時常常輪到自己的部隊打仗；小部隊會互相迎戰，地圖上看得到
            HUD.Close(); G.battle = null; G.allegiance = Fac.Nra; G.waypoint = null; int mine = 0; for (int i = 0; i < 20; i++) { var bt = G.SimBattle(); if (bt != null && (bt.a == Fac.Nra || bt.b == Fac.Nra)) mine++; } Check("從軍時多半打自己部隊的仗", mine >= 12, $"{mine}/20"); Check("收到軍令並標出戰場", G.waypoint.HasValue);
            var keep = (bool[,])Game.WarTable.Clone(); for (var f = Fac.Zhi; f <= Fac.Japan; f++) Game.WarTable[(int)Fac.Nra, (int)f] = Game.WarTable[(int)f, (int)Fac.Nra] = false; G.SimBattle(); Check("部隊沒有敵人時會開戰", Enumerable.Range((int)Fac.Zhi, (int)Fac.Japan).Any(f => Game.AtWar(Fac.Nra, (Fac)f))); System.Array.Copy(keep, Game.WarTable, keep.Length); G.battle = null; G.SetWaypoint(null);
            Game.SetWarPublic(Fac.Zhi, Fac.Wan); var u = G.armies.First(q => q.fac == Fac.Zhi && !q.live); var v = G.armies.First(q => q.fac == Fac.Wan && !q.live); var spot = P.transform.position + new Vector3(0, 0, 260); foreach (var q in G.armies) if (q != u && q != v && !q.live && Flat(q.pos, spot) < 400) q.pos += new Vector3(900, 0, 0); u.n = v.n = 12; u.pos = spot; v.pos = spot + new Vector3(110, 0, 0); int ticks = 0, met = -1; while (ticks < 200 && u.n > 0 && v.n > 0) { G.SimTick(); ticks++; if (met < 0 && u.Fighting && v.Fighting) { met = ticks; HUD.OpenMap(6); yield return W(.3f); yield return Shot("y7_war"); HUD.Close(); yield return W(.2f); yield return Shot("y8_mini"); } }
            Check("兩軍相遇會交戰、分得出勝負", met > 0 && (u.n == 0 || v.n == 0) && ticks - met >= 8, $"第 {met} 秒相遇，打了 {ticks - met} 秒，剩 {u.n}:{v.n}"); G.allegiance = Fac.Player;
        }
        G.OpenFaction(Fac.Zhi); Check("從好感頁進外交", HUD.LastTitle != null && HUD.back != null); HUD.back(); Check("返回世界知識", HUD.LoreOpen); HUD.Close(); Check("人物資料齊全", Lore.Lords.Length == Factions.Nations.Length && Lore.Lords.All(x => x.Length == 2) && Lore.Rulers.All(l => l.a != l.b));
    }

    IEnumerator PartX()      // 日軍好感、當領主、扛著逃、不在敵城醒來、各種差事
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; G.money = 5000; const Fac J = Fac.Japan; float R(Fac f) => G.rel[(int)f];
        Check("奉系、皖系開局不打日軍", !Game.AtWar(Fac.Feng, J) && !Game.AtWar(Fac.Wan, J) && Game.AtWar(Fac.Nra, J)); Check("紅軍改叫共軍", Factions.Name[(int)Fac.Red].Contains("共"));
        yield return Tour();
        // 日軍好感只能靠戰場
        float r0 = R(J); G.AddRel(J, 50); Check("一般方法加不了日軍好感", R(J) == r0, $"{r0} → {R(J)}"); Check("好感不夠不能投靠日軍", !G.Swear(J)); G.Aid(J, 200); Check("戰場幫忙才加好感", G.JapanFriend && !Game.AtWar(Fac.Player, J), $"{R(J)}");
        Check("投靠日軍當領主", G.Swear(J) && G.vassal && G.allegiance == J && G.Fiefs == 1 && G.Lord, G.Rank); HUD.Close(); for (int i = 0; i < 3; i++) G.Recruit(J); G.Recruit(Fac.Zhi); yield return null; int jn = G.party.Count(n => n.unit != null && n.unit[0] == (int)J); Check("招得到日軍", jn == 3, $"{jn}");
        var t = G_Site("鎮南關"); G.Capture(t, Fac.Player); HUD.Close(); Check("打下的城歸日本、由你管", t.owner == J && t.fief && G.Fiefs == 2, Factions.Name[(int)t.owner]); G.Save(); G.Leave(false); G.Load(); yield return null; HUD.Close(); Check("封地與效忠會存檔", G.vassal && G.allegiance == J && t.fief && G.Fiefs == 2);
        G.Leave(true); yield return null; HUD.Close(); Check("離開日軍，日軍士兵消失", G.party.All(n => n.unit == null || n.unit[0] != (int)J) && G.party.Any(n => n.unit != null && n.unit[0] == (int)Fac.Zhi), $"剩 {G.party.Count} 人"); Check("帶封地自立", G.allegiance == Fac.Player && t.owner == Fac.Player && G.Owned == 2 && !t.fief && Game.AtWar(Fac.Player, J));
        G.rel[(int)Fac.Dian] = 60; Check("別派也能投靠", G.Swear(Fac.Dian) && t.owner == Fac.Dian && t.fief); G.Leave(false); HUD.Close();
        // 倒下後不會在敵人的城裡醒來
        int bad = 0, tried = 0; foreach (var c in World.Sites.Where(s => s.kind == SiteKind.Town).ToArray())
        {
            var own = c.owner; if (own == Fac.Player || !Factions.Military(own)) continue; tried++; foreach (var u in G.party.ToArray()) Destroy(u.gameObject); G.party.Clear(); System.Array.Clear(G.heat, 0, G.heat.Length); G.heat[(int)own] = 200; P.maxHp = 100; P.hp = 1; P.Teleport(c.Pos + new Vector3(4, 0, 20)); yield return null;
            P.Unsafe(); P.Damage(9999, null, P.Chest, Vector3.forward); if (!P.dead) { log.Add("DIAG 沒倒下 " + c.name); continue; } if (tried % 2 == 0) G.Rescue(); else G.Revive(); HUD.Close(); var at = World.Sites.OrderBy(s => Flat(s.Pos, P.transform.position)).First(); if (Flat(at.Pos, P.transform.position) < at.r + 20 && (at.owner == own || at.owner == Fac.Bandit || Game.AtWar(Fac.Player, at.owner))) { bad++; log.Add($"DIAG 在{c.name}倒下，卻在{at.name}醒來"); }
        }
        Check("不會在敵對的城醒來", bad == 0 && tried > 15, $"{bad}/{tried}");
        // 扛著逃
        foreach (var u in Actor.All.OfType<Npc>().Where(n => n.fac == Fac.Bandit).ToArray()) Destroy(u.gameObject); P.maxHp = P.hp = 100; P.Teleport(Wild()); yield return null; for (int i = 0; i < 4; i++) G.Recruit(Fac.Zhi); G.money = 432; foreach (var u in G.party) u.maxHp = u.hp = 5000; yield return W(.5f);
        var foes = new List<Npc>(); for (int i = 0; i < 12; i++) { var f = Npc.Make("Bandit", Fac.Bandit, Wild(16 + i % 4 * 2, i / 4 * 2), Weapon.Dadao); f.maxHp = f.hp = 1e6f; foes.Add(f); } P.Unsafe(); P.Damage(9999, foes[0], P.Chest, Vector3.forward); var fell = P.transform.position; for (int i = 0; i < 40 && !G.Carried; i++) yield return W(.25f);
        Check("隊友把你扛起來", G.Carried && P.watch == G.carrier, G.refuge?.name); yield return W(2.5f); yield return Shot("x1_carry"); var first = G.carrier; Check("扛著跑", G.Carried && Flat(P.transform.position, fell) > 6 && Flat(P.transform.position, first.transform.position) < 2, $"{Flat(P.transform.position, fell):0} 公尺");
        first.Damage(1e7f, null, first.Chest, Vector3.forward); for (int i = 0; i < 60 && !(G.Carried && G.carrier != first); i++) yield return W(.25f); Check("扛的人倒了會換人", G.Carried && G.carrier != first); yield return WaitDown(200); Check("逃到不敵對的地方", !P.dead && HUD.LastTitle == "逃出來了" && G.money > 200 && G.party.Count > 0, $"{HUD.LastTitle} {G.money} 大洋 {G.party.Count} 人 {World.Sites.OrderBy(s => Flat(s.Pos, P.transform.position)).First().name}"); yield return Shot("x2_escaped"); HUD.Close();
        foreach (var f in foes) if (f) Destroy(f.gameObject); P.Teleport(Wild()); P.Unsafe(); yield return null; foreach (var u in G.party) { u.JumpTo(P.transform.position + Vector3.right * 3); u.maxHp = u.hp = 50; } var last = Npc.Make("Bandit", Fac.Bandit, Wild(20, 0), Weapon.Dadao); last.maxHp = last.hp = 1e6f; P.Damage(9999, last, P.Chest, Vector3.forward); for (int i = 0; i < 40 && !G.Carried; i++) yield return W(.25f); foreach (var u in G.party.ToArray()) u.Damage(9999, last, u.Chest, Vector3.forward); yield return WaitDown(60); Check("扛的人全倒就被俘", HUD.LastTitle == "你被俘了" && G.money == 0, HUD.LastTitle); HUD.Close(); Destroy(last.gameObject);
        // 差事
        P.maxHp = P.hp = 1e6f; var v = World.Sites.First(s => s.kind == SiteKind.Village && s.isle == 0 && s.owner == Fac.Zhi); void Home() => P.Teleport(v.Pos + Vector3.right * 4); Home(); G.Load(v, true); while (v.filling) yield return null; yield return W(.3f); var el = Role1(v, Role.Elder);
        G.Talk(el); Pick("更多差事"); Check("每天有三件差事", HUD.LastTitle.Contains("差事") && G.Today(v).Distinct().Count() == 3 && Enumerable.Range(0, World.Sites.Count).SelectMany(i => G.Today(World.Sites[i])).Distinct().Count() == 8); yield return W(.2f); yield return Shot("x3_quests"); HUD.Close();
        bool Paid(int m) => G.quest == Game.Quest.None && G.money > m; int m0 = G.money; G.Begin(Game.Quest.Hunt, el); yield return W(1); Check("大盜躲在野外", G.rival && Flat(G.questPos, v.Pos) > 100, $"{G.rival?.title} {Flat(G.questPos, v.Pos):0} 公尺"); var boss = G.rival; boss.Damage(9999, P, boss.Chest, Vector3.forward); for (int i = 0; i < 16 && G.quest != Game.Quest.None; i++) yield return W(.5f); Check("緝拿大盜", Paid(m0), $"{m0} → {G.money} 倒下 {(boss ? boss.dead.ToString() : "消失")} 騎馬 {(boss ? boss.Mounted : false)} {G.quest}");
        m0 = G.money; G.Begin(Game.Quest.Hostage, el); yield return W(.5f); P.Teleport(G.questPos); var held = G.cast.Where(c => c.captive > 0).ToList(); foreach (var c in G.cast.Where(c => c.questTarget).ToList()) c.Damage(9999, P, c.Chest, Vector3.forward); yield return W(2); yield return Shot("x4_hostage"); Check("人質獲救會跟著走", held.Count == 3 && held.All(c => c.captive == 2)); Home(); yield return W(2); Check("營救人質", Paid(m0));
        m0 = G.money; Home(); G.Begin(Game.Quest.Scout, el); P.Teleport(G.questPos + Vector3.right * 30); for (int i = 0; i < 50 && G.quest == Game.Quest.Scout && !G.questText.Contains("報告"); i++) yield return W(.5f); string seen = $"{G.quest} {G.questText} 死{P.dead} 離{Flat(P.transform.position, G.questPos):0}"; Home(); yield return W(1.5f); Check("偵察敵情", Paid(m0), seen);
        m0 = G.money; Home(); G.Begin(Game.Quest.Supply, el); yield return W(1.2f); bool wait = G.quest == Game.Quest.Supply; for (int i = 0; i < 3; i++) G.cargo[i] = 5; yield return W(1.5f); Check("採買", wait && Paid(m0) && G.cargo.Sum() == 10); System.Array.Clear(G.cargo, 0, 3);
        m0 = G.money; G.Begin(Game.Quest.Race, el); int legs = G.gates2.Count; var mount = Horse.Make(G.questPos, 0, false); mount.owned = true; P.Teleport(G.questPos); yield return null; P.Ride(mount); for (int i = 0; i < 12 && G.quest == Game.Quest.Race; i++) { P.Teleport(G.questPos); mount.JumpTo(P.transform.position); P.Ride(mount); yield return W(1.3f); } Check("賽馬", legs >= 3 && Paid(m0), $"{legs} 站 騎馬 {P.horse != null}"); if (P.horse) P.Dismount(false);
        m0 = G.money; G.Begin(Game.Quest.Race, el); P.Teleport(v.Pos); var stay = G.quest; G.EndQuest(); Check("差事可以放棄", stay == Game.Quest.Race && G.quest == Game.Quest.None && G.money == m0);
        Home(); G.Begin(Game.Quest.Duel, el); yield return W(.5f); Check("練家子只跟你打", Game.Hostile(G.rival, P)); m0 = G.money; float ht = G.heat.Sum(); var duel = G.rival; P.Equip(Weapon.Dadao); duel.Damage(230, P, duel.Chest, Vector3.forward); yield return null; Check("比武點到為止", Paid(m0) && !duel.dead && G.heat.Sum() <= ht);
        m0 = G.money; Home(); G.Begin(Game.Quest.Waves, el); for (int w = 0; w < 3; w++) { yield return W(1); foreach (var c in G.cast.ToList()) if (c) c.Damage(9999, P, c.Chest, Vector3.forward); yield return W(1.5f); } Check("守夜三波", Paid(m0));
        m0 = G.money; Home(); G.Begin(Game.Quest.Stray, el); var lost = G.stray; P.Teleport(lost.transform.position + Vector3.right * 2); yield return null; P.Ride(lost); yield return W(1.2f); Home(); lost.JumpTo(P.transform.position); P.Ride(lost); yield return W(1.5f); Check("尋馬", Paid(m0) && !P.horse);
        // 會戰打到一邊輸光
        G.StartBattle(Fac.Zhi, Fac.Wan, null); var b = G.battle; P.Teleport(b.pos + Vector3.Cross(b.dir, Vector3.up) * 60); float bt = Time.time; while (!b.live && Time.time - bt < 10) yield return null; yield return W(1); b.ra = b.rb = 0; b.muster = 1; foreach (var u in b.ub.Skip(2)) if (u) Destroy(u.gameObject); yield return W(3); Check("剩兩個人還在打", b.live && G.battle == b, $"{b.Na} 對 {b.Nb}"); foreach (var u in b.ub.ToArray()) if (u) u.Damage(9999, null, u.Chest, Vector3.forward); yield return W(3); Check("一邊輸光才結束", !b.live || G.battle != b, $"{b.Na} 對 {b.Nb}");
        foreach (var x in new[] { "", ".bak", ".tmp", ".oldmap" }) for (int k = 0; k <= Game.SlotCount; k++) File.Delete(Game.SlotPath(k) + x);
    }

    IEnumerator PartW()      // 夥伴帶兵、鎮守、昏倒失散；英雄與兵種各有特色
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; var hs = G.Heroes; G.money = 50000; G.skill[2] = 10;
        // 特色
        Check("每位英雄的本事都不同", hs.Select(h => h.hp0).Distinct().Count() == 6 && hs.Select(h => string.Join(",", h.cap)).Distinct().Count() == 6 && hs.Select(h => h.Held).Distinct().Count() == 6 && hs.Select(h => string.Join(",", h.worn)).Distinct().Count() == 6, string.Join("、", hs.Select(h => $"{h.name}{h.role}{h.hp0}")));
        { var m3 = Enumerable.Range(0, 19).Select(f => f * 100 + 30 + Trait.TopRank(f)).ToList(); var v = m3.Select(Trait.Might).ToList(); Check("各派練到最高的兵強弱不同", v.Distinct().Count() >= 17 && v.Max() > v.Min() * 1.6f, string.Join("、", m3.Select((k, i) => $"{Game.UnitName(k)}{v[i]}"))); Check("雜牌軍練不到王牌", !Game.CanUp(new[] { (int)Fac.Chuan, 0, 2, 999, 2, 0 }) && Game.CanUp(new[] { (int)Fac.Nra, 0, 2, 999, 2, 0 })); }
        Check("兵種底子不同", Trait.Might(100) < Trait.Might(110) && Trait.Might(110) < Trait.Might(120) && Trait.Might(120) < Trait.Might(130), $"{Trait.Might(100)} {Trait.Might(110)} {Trait.Might(120)} {Trait.Might(130)}");
        P.Teleport(Wild()); yield return null; var gu = hs[3]; var tie = hs[0]; var bai = hs[5]; foreach (var h in new[] { gu, tie, bai }) G.JoinHero(h); gu.points = tie.points = bai.points = 60; int cap0 = Game.CapOf(gu); foreach (var h in new[] { gu, tie, bai }) for (int i = 0; i < 30; i++) G.HeroLearn(h, 3);
        Check("統帥上限跟著角色", gu.skill[3] == 25 && tie.skill[3] == 10 && bai.skill[3] == 4 && Game.CapOf(gu) >= 70 && Game.CapOf(bai) < 15, $"顧文彬 {cap0} → {Game.CapOf(gu)}　沈鐵山 {Game.CapOf(tie)}　白老九 {Game.CapOf(bai)}");
        Check("英雄能力真的不同", tie.npc.maxHp > gu.npc.maxHp + 60 && tie.npc.meleeMul > gu.npc.meleeMul + .3f && bai.npc.dmgMul > gu.npc.dmgMul * 1.4f && gu.npc.aimMul < tie.npc.aimMul);
        // 帶兵
        for (int i = 0; i < 20; i++) G.Recruit(Fac.Zhi); yield return null; int room = G.PartyMax; foreach (var k in G.party.Where(n => n.unit != null).Select(n => Game.KeyOf(n.unit)).Distinct().ToList()) G.Assign(gu, k, 12); Check("撥兵給英雄，不佔名額", G.MenOf(gu).Count() == 12 && G.PartyMax == room + 12, $"{G.MenOf(gu).Count()} 人 名額 {room} → {G.PartyMax}");
        G.HeroMenu(gu); yield return W(.2f); yield return Shot("w1_hero"); HUD.Close(); HUD.OpenParty(); yield return W(.2f); yield return Shot("w2_party"); HUD.Close();
        gu.npc.JumpTo(P.transform.position + Vector3.right * 30); G.order = 1; gu.free = true; yield return null; Time.timeScale = 3; yield return new WaitForSeconds(8); float gap = G.MenOf(gu).Average(n => Flat(n.transform.position, gu.npc.transform.position)); Check("他的兵跟著他走", gap < 14, $"平均 {gap:0.0} 公尺");
        var foe = G.Soldier(Fac.Bandit, gu.npc.transform.position + Vector3.right * 70, null); foe.maxHp = foe.hp = 1e6f; foe.speedMul = 0; foe.dmgMul = 0; float far0 = Flat(gu.npc.transform.position, foe.transform.position); yield return new WaitForSeconds(9); float far1 = foe ? Flat(gu.npc.transform.position, foe.transform.position) : 0; Check("英雄會自己帶隊找敵人", far1 < far0 - 20, $"{far0:0} → {far1:0} 公尺"); if (foe) Destroy(foe.gameObject); gu.free = false; G.order = 0; Time.timeScale = 1;
        // 存檔
        G.Save(); foreach (var n in G.party) n.lead = null; gu.skill[3] = 0; gu.free = false; G.Load(); yield return null; Check("帶兵與統帥會存檔", G.MenOf(gu).Count() == 12 && gu.skill[3] == 25, $"{G.MenOf(gu).Count()} 人");
        // 鎮守
        var fort = G_Site("居庸關"); G.Capture(fort, Fac.Player); HUD.Close(); int pn = G.party.Count; G.Station(gu, fort); Check("帶兵去鎮守", gu.guard == fort && gu.squad.Count == 12 && G.party.Count == pn - 13 && gu.joined); Check("要到當地才能叫回", !G.CallBack(gu) && gu.guard == fort);
        G.Save(); gu.guard = null; gu.squad.Clear(); G.Load(); yield return null; Check("鎮守會存檔", gu.guard == fort && gu.squad.Count == 12, $"{gu.squad.Count} 人");
        fort.troops = 0; Check("城被圍時手下頂上", G.GuardHolds(fort) && gu.squad.Count == 11 && fort.troops == 1);
        P.Teleport(fort.Pos + Vector3.right * 6); G.Load(fort, true); yield return W(1.5f); int here = Actor.All.OfType<Npc>().Count(n => !n.dead && n.ward == fort); Check("鎮守的人在城裡", here == 12 && gu.npc && gu.npc.fac == Fac.Player, $"{here} 人"); HUD.OpenParty(); yield return W(.2f); yield return Shot("w3_guard"); HUD.Close();
        int p1 = G.party.Count; Check("到當地叫得回來", G.CallBack(gu) && gu.guard == null && G.party.Count == p1 + 12 && G.MenOf(gu).Count() == 11, $"{G.MenOf(gu).Count()} 人");
        // 昏倒：不掉裝備、流落酒館、歸隊免費
        yield return null; tie.worn[0] = 2; tie.arm = Weapon.All[21]; G.Refit(tie); int drops = Pickup.All.Count; tie.npc.Damage(1e7f, null, tie.npc.Chest, Vector3.forward); yield return null; Check("英雄昏倒不掉裝備", !tie.joined && Pickup.All.Count == drops && tie.worn[0] == 2 && tie.Held == Weapon.All[21], tie.tavern.name);
        P.Teleport(tie.tavern.tavern.Value + Vector3.right * 3); G.Load(tie.tavern, true); yield return null; G.money = 0; Check("裝備還在他身上", tie.npc && tie.npc.w == Weapon.All[21]); G.Talk(tie.npc); yield return W(.2f); yield return Shot("w4_again"); Pick("歸隊吧"); Check("再招募不用錢", tie.joined && G.money == 0 && tie.npc.w == Weapon.All[21] && tie.worn[0] == 2); HUD.Close();
        // 失守
        G.Station(gu, fort); G.Capture(fort, Fac.Zhi); HUD.Close(); Check("城失守英雄失散", gu.guard == null && !gu.joined && gu.squad.Count == 0 && gu.tavern != null); File.Delete(Game.SlotPath(G.slot));
    }

    IEnumerator PartV()      // 機槍的取得、城牆石階、摔落
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f;
        // 捷克式機槍要難拿到，但威力不變
        { var mg = Npc.Make("Nra", Fac.Nra, P.transform.position + Vector3.right * 5, Weapon.All[Weapon.Mg]); mg.enabled = false; int got = 0; for (int i = 0; i < 4000; i++) if (Game.LootOf(mg).Id == Weapon.Mg) got++; Destroy(mg.gameObject); var nj = G_Site("南京"); var nc = G_Site("南昌"); float r0 = G.rel[(int)Fac.Nra]; G.rel[(int)Fac.Nra] = 0; bool no = !G.SellsMg(nj); G.rel[(int)Fac.Nra] = 45; bool yes = G.SellsMg(nj) && !G.SellsMg(nc); G.rel[(int)Fac.Nra] = r0; { var home = G_Site("旅順").Pos; int a0 = 0, b0 = 0; for (int i = 0; i < 1500; i++) { if (Game.ArmsFor(Fac.Japan, home, false).Id == Weapon.Mg) a0++; if (Game.ArmsFor(Fac.Japan, G_Site("青石村").Pos, false).Id == Weapon.Mg) b0++; } Check("日軍機槍只在自己的領地", a0 > 40 && b0 == 0, $"領地 {a0} 村莊 {b0}"); } Check("捷克機槍很難撿到", got > 100 && got < 400, $"{got / 40f:0.0}%"); Check("捷克機槍要大城加交情才買得到", no && yes && Weapon.All[Weapon.Mg].dmg == 38); }
        // 三種大小的城：城門左右都有石階
        foreach (var name in new[] { "瑞金", "瀋陽", "南京" })
        {
            var s = G_Site(name); int ok = 0, all = 0; string miss = ""; foreach (var d in new[] { Vector3.forward, Vector3.right, Vector3.left }) foreach (float o in Game.StairAt) { all++; var w = Game.StairWay(s, d, o); var mid = (w[2] + w[3]) / 2; bool Hit(Vector3 q, float y) => Physics.Raycast(q + Vector3.up * 3, Vector3.down, out var h, 8, Art.StaticMask) && Mathf.Abs(h.point.y - s.Pos.y - y) < .45f; bool nav = World.OnNav(w[3], 3, out _); if (Hit(w[1], 5.87f) && Hit(mid, 2.95f) && nav) ok++; else miss += $" {d.x:0}/{d.z:0}/{o:0}"; } Check($"{name}石階都通", ok == all, $"{ok}/{all}{miss} 半寬 {s.half}");
            var way = Game.StairWay(s, Vector3.forward, Game.StairAt[0]); P.Teleport(way[3]); P.Place(way[3] + (way[3] - way[2]).normalized * .5f - Vector3.up * 0); yield return W(.3f); var up = way[2] - way[3]; P.TestLook(Quaternion.LookRotation(new Vector3(up.x, 0, up.z)).eulerAngles.y, 8); P.testWalk = true; float t1 = Time.time, top = 0; while (Time.time - t1 < 5 && top < 5.6f) { top = P.transform.position.y - s.Pos.y; yield return null; } P.testWalk = false; yield return W(.2f); Check($"{name}玩家走石階上得了城牆", top > 5.5f, $"高 {top:0.0}"); yield return Shot(name == "南京" ? "u6_stairs" : "u5_" + s.half);
            if (name == "南京") { P.Place(s.Pos + new Vector3(30, 26, 40)); P.TestLook(225, 24); yield return Shot("u7_big"); }
        }
        { var s = G_Site("瀋陽"); var way = Game.StairWay(s, Vector3.forward, Game.StairAt[0]); P.Teleport(way[3]); P.Place(way[1]); yield return W(.6f); bool alive = !P.dead; P.TestLook(180, 8); P.testWalk = true; float t1 = Time.time; while (Time.time - t1 < 4 && !P.dead) yield return null; P.testWalk = false; Check("不走石階掉下城牆會摔死", alive && P.dead, $"站著{alive} 倒下{P.dead} 高 {P.transform.position.y - s.Pos.y:0.0}"); yield return WaitDown(100); HUD.Close(); }
        for (int k = 0; k <= Game.SlotCount; k++) File.Delete(Game.SlotPath(k));
    }

    IEnumerator PartT()      // 兩百人的大部隊
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; G.skill[2] = Game.SkillCap[2]; P.Teleport(Wild()); yield return null; for (int i = 0; i < 200; i++) { G.Recruit(Fac.Zhi, i % 10 == 0 ? 1 : 0); if (i % 20 == 0) yield return null; } Check("帶得了兩百人", G.party.Count == 200 && G.PartyMax == 200, $"{G.party.Count}/{G.PartyMax}"); HUD.ClearLog(); G.order = 0;
        IEnumerator Fps(string n, float min) { int f = 0; float t = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t < 3) { f++; yield return null; } float v = f / (Time.realtimeSinceStartup - t); Check(n, v > min, $"{v:0} fps {Actor.All.Count} 人"); }
        P.testWalk = true; yield return new WaitForSeconds(8); P.testWalk = false; yield return new WaitForSeconds(6); float far = G.party.Where(n => n).Select(n => Flat(n.transform.position, P.transform.position)).OrderBy(d => d).ElementAt(180); Check("兩百人跟得上、不會拉太長", far < 45, $"九成在 {far:0} 公尺內"); P.TestLook(P.transform.eulerAngles.y + 180, 14); yield return W(.6f); yield return Shot("t1_army"); yield return Fps("兩百人行軍幀率", 30);
        G.StartBattle(Fac.Wan, Fac.Zhi, null); var b = G.battle; P.Teleport(b.pos - b.dir * 40); foreach (var n in G.party) if (n) n.JumpTo(P.transform.position + new Vector3(Random.Range(-15f, 15f), 0, Random.Range(-15f, 15f))); Time.timeScale = 2; yield return new WaitForSeconds(3); HUD.Close(); if (G.battle == b) { G.TakeSide(1); b.muster = 1; } G.order = 2; yield return new WaitForSeconds(10); Time.timeScale = 1; P.TestLook(Quaternion.LookRotation(b.dir).eulerAngles.y, 10); yield return Shot("t2_battle"); yield return Fps("兩百人會戰幀率", 25);
        // 規模有大有小；數百人的決戰
        var roll = Enumerable.Range(0, 2000).Select(_ => Battle.RollSize()).ToList(); var ms = roll.Select(k => Battle.RollMen(k, Random.value, 1)).ToList(); Check("野外會戰有大有小", Enumerable.Range(0, 4).All(k => roll.Count(x => x == k) > 100) && ms.Min() < 20 && ms.Max() > 300, $"一邊 {ms.Min()}–{ms.Max()} 人");
        G.battle = null; foreach (var u in Actor.All.OfType<Npc>().Where(n => n.battle != null).ToArray()) Destroy(u.gameObject); yield return null; G.StartBattle(Fac.Wan, Fac.Zhi, null, 3); b = G.battle; int na = b.Na, nb = b.Nb; Check("決戰是數百人對數百人", na > 150 && nb > 150, $"{b.name} {na} 對 {nb}");
        var keep = G.party.ToList(); G.party.Clear(); foreach (var n in keep) if (n) n.gameObject.SetActive(false); P.Teleport(b.pos + Vector3.Cross(b.dir, Vector3.up) * 70 - b.dir * 20); yield return new WaitForSeconds(3); HUD.Close(); yield return new WaitForSeconds(13); int up = b.ua.Count + b.ub.Count; Check("大軍分批列陣到齊", up > 180, $"場上 {up} 人"); void Close() { var c = Vector3.zero; int k = 0; foreach (var u in b.ua.Concat(b.ub)) if (u && !u.dead) { c += u.transform.position; k++; } c /= Mathf.Max(1, k); P.Teleport(c + Vector3.Cross(b.dir, Vector3.up) * 34); P.TestLook(Quaternion.LookRotation(c - P.transform.position).eulerAngles.y, 12); } Close(); yield return W(.6f); yield return Shot("t4_lines"); yield return Fps("決戰列陣幀率", 30); b.muster = Mathf.Min(b.muster, 1); yield return new WaitForSeconds(14); HUD.Close(); Close(); yield return W(.6f); yield return Shot("t5_clash"); yield return Fps("決戰交戰幀率", 25); Check("倒下的由後備補上", b.Na + b.Nb < na + nb && b.ua.Count > 40 && b.ub.Count > 40, $"場上 {b.ua.Count} 對 {b.ub.Count}，總共 {b.Na} 對 {b.Nb}");
        G.battle = null; foreach (var u in b.ua.Concat(b.ub).ToArray()) if (u) Destroy(u.gameObject); foreach (var n in keep) if (n) { n.gameObject.SetActive(true); G.party.Add(n); } yield return null;
        G.Save(); int alive = G.party.Count; G.Load(); yield return null; yield return null; Check("大部隊會存檔", G.party.Count == alive, $"{G.party.Count}/{alive}"); HUD.Close(); G.battle = null;
        var o = World.Sites.First(s => s.name == "泉州漁村"); var q = o.PierAt(38); P.Teleport(new Vector3(q.x, World.PierY, q.y)); G.BoatTick(); yield return W(.5f); var boat = Boat.All.OrderBy(x => x.Gap(P.transform.position)).First(); int men = G.party.Count; G.Board(boat); yield return W(.6f); Check("大部隊一船載得走", boat.crew.Count == men && G.party.All(n => n.aboard), $"{boat.crew.Count}/{men}"); yield return Shot("t3_boat"); boat.Leave(o.Pos); yield return W(1); Check("大部隊全員下船", G.party.Count == men && G.party.All(n => !n.aboard && !n.below), $"{G.party.Count(n => !n.aboard)}/{men}"); for (int k = 0; k <= Game.SlotCount; k++) File.Delete(Game.SlotPath(k));
    }

    IEnumerator PartS()      // 戰後搶戰利品
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; var at = Wild(); P.Teleport(at); yield return null; HUD.Close(); var my = new HashSet<Pickup>(); var had = new HashSet<Pickup>(Pickup.All); var hadH = new HashSet<Horse>(Horse.All);
        var win = new List<Npc>(); for (int i = 0; i < 4; i++) { var n = G.Soldier(Fac.Zhi, at + new Vector3(-6 + i * 2, 0, 12), null); n.wander = 3; win.Add(n); } var dead = new List<Npc>(); for (int i = 0; i < 12; i++) { var n = Npc.Make("Warlord", Fac.Wan, at + new Vector3(-8 + i * 1.5f, 0, 6), Weapon.Rifle, i < 2); n.enabled = false; dead.Add(n); }
        foreach (var n in dead) n.Damage(9999, win[0], n.Chest + Vector3.up * 3, Vector3.forward); yield return null; my.UnionWith(Pickup.All.Where(k => k && !had.Contains(k))); var mine = Horse.All.Where(h => !hadH.Contains(h) && h.loose).ToList(); int n0 = my.Count; Check("戰死者留下武器和無主的馬", n0 > 0 && my.All(k => k.spoils) && mine.Count == 2 && mine.All(h => h.loose), $"{n0} 件 {mine.Count} 匹");
        Time.timeScale = 3; yield return new WaitForSeconds(18); Check("剛打完是無主狀態，沒人動", my.Count(k => k) == n0 && mine.All(h => h && h.loose && !h.led) && win.All(n => n.haul.Count == 0), $"{my.Count(k => k)}/{n0}");
        P.Ride(mine[0]); Check("趁現在可以把馬騎走", P.horse == mine[0] && mine[0].owned); P.Dismount(false); var first = my.First(k => k); P.Take(first); yield return null; Check("趁現在可以撿裝備", !first); int n1 = my.Count(k => k);
        float t0 = Time.time, some = -1; while (Time.time - t0 < 90 && (my.Any(k => k) || !mine[1].led)) { if (some < 0 && my.Count(k => k) < n1) { some = Time.time - t0; } yield return null; } Time.timeScale = 1; int got = win.Sum(n => n.haul.Count);
        Check("時間到後勝方把武器收走", my.All(k => !k) && got == n1, $"{got}/{n1} 件，第一件在 {some:0} 秒後，全部 {Time.time - t0:0} 秒"); Check("無主的馬被牽走，玩家的馬沒事", mine[1] && mine[1].led && !mine[1].loose && mine[0].owned && !mine[0].led); yield return Shot("s1_sweep");
        var lead = mine[1].led; if (lead) { lead.march = lead.transform.position + Vector3.right * 40; yield return W(6); Check("馬會跟著牽牠的人走", mine[1] && Flat(mine[1].transform.position, lead.transform.position) < 9 && Flat(mine[1].transform.position, at) > 8, $"相距 {Flat(mine[1].transform.position, lead.transform.position):0.0}"); P.Teleport(lead.transform.position - Vector3.right * 6); yield return null; yield return Shot("s2_lead"); var bag = win.OrderByDescending(n => n.haul.Count).First(); int hn = bag.haul.Count, pn = Pickup.All.Count; bag.Damage(9999, null, bag.Chest + Vector3.up * 3, Vector3.forward); if (lead != bag) lead.Damage(9999, null, lead.Chest + Vector3.up * 3, Vector3.forward); yield return null; Check("打倒他們，東西會掉回來", hn > 0 && Pickup.All.Count >= pn + hn, $"{hn} 件"); Check("牽馬的人倒下，馬又無主", mine[1] && mine[1].loose && !mine[1].led); }
        // 真正的會戰：勝方留下、敗方撤走
        foreach (var n in win) if (n) Destroy(n.gameObject); G.battle = null; G.StartBattle(Fac.Zhi, Fac.Wan, null); var b = G.battle; P.Teleport(b.pos + Vector3.Cross(b.dir, Vector3.up) * 45); Time.timeScale = 3; yield return new WaitForSeconds(3); HUD.Close(); b.muster = 1; yield return new WaitForSeconds(20); b.rb = 0; foreach (var n in b.ub.Skip(5).ToList()) if (n && !n.dead) n.Damage(9999, null, n.Chest + Vector3.up * 3, Vector3.forward); var ua = b.ua.ToList(); t0 = Time.time; while (G.battle == b && Time.time - t0 < 80) yield return null; ua = ua.Concat(b.ua).Distinct().Where(n => n && !n.dead).ToList(); var pile = Pickup.All.Where(k => k.spoils).ToList(); int left = pile.Count; bool stay = ua.Count > 0 && ua.All(n => !n.routed && n.leaveAt > 0); Check("會戰勝方留下來清理戰場", G.battle != b && stay && left > 0, $"勝方 {ua.Count} 人 地上 {left} 件"); HUD.Close();
        yield return new WaitForSeconds(70); Time.timeScale = 1; int now = pile.Count(k => k), took = ua.Where(n => n).Sum(n => n.haul.Count + (n.led ? 1 : 0)); Check("會戰後戰場慢慢被收走", took > 0 && now < left, $"地上 {left} → {now} 件，收走 {took}"); yield return Shot("s3_after"); File.Delete(Game.SlotPath(G.slot));
    }

    IEnumerator PartM()
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; void Diag(Battle q) { if (G.battle == q) foreach (var u in q.ua.Take(8).Concat(q.ub.Take(8))) if (u && !u.dead) log.Add($"DIAG {(q.ua.Contains(u) ? "攻" : "守")} {u.Doing}"); } var s0 = G_Site("瀋陽"); G.StartBattle(Fac.Jin, Fac.Feng, s0); var b = G.battle; bool Path() { var np = new UnityEngine.AI.NavMeshPath(); World.OnNav(s0.Pos + b.dir * 90, 6, out var u); World.OnNav(s0.Pos + b.dir * 30, 6, out var v); return UnityEngine.AI.NavMesh.CalculatePath(u, v, UnityEngine.AI.NavMesh.AllAreas, np) && np.status == UnityEngine.AI.NavMeshPathStatus.PathComplete; }
        Check("平時城門開著", G.gates.Count == 0 && Path()); P.Teleport(s0.Pos + b.dir * 96); float wt = Time.time; while (!b.live && Time.time - wt < 10) yield return null; yield return W(.6f); G.TakeSide(0); HUD.Close();
        Check("開戰時三座城門都關上", G.Shut && G.gates.Count == 3 && !Path()); var guards = b.ub.Where(n => n && n.onWall).ToList(); Check("守軍站上城牆", guards.Count >= 6 && guards.All(n => n.transform.position.y > s0.Pos.y + 4 && n.w.ranged), $"{guards.Count} 人 高 {(guards.Count > 0 ? guards.Average(n => n.transform.position.y) - s0.Pos.y : 0):0.0} 公尺");
        P.Teleport(s0.Pos + b.dir * 82); yield return W(.3f); P.TestLook(Quaternion.LookRotation(-b.dir).eulerAngles.y, -4); yield return Shot("m1_gate");
        P.Equip(Weapon.Rifle); var gate = G.MainGate; float h0 = gate.hp; for (int i = 0; i < 5; i++) { P.TestFire(gate.transform.position + Vector3.up * 1.6f + gate.transform.forward * .7f); yield return W(.1f); } Check("用槍打得傷城門", gate.hp < h0 - 100, $"{h0:0} → {gate.hp:0}");
        G.battle.side = 1; h0 = gate.hp; P.TestFire(gate.transform.position + Vector3.up * 1.6f); Check("守方打不壞自己的門", gate.hp == h0); G.TakeSide(0); P.Equip(Weapon.Dadao); P.Teleport(gate.transform.position + b.dir * 2.4f); yield return W(.2f); P.TestLook(Quaternion.LookRotation(-b.dir).eulerAngles.y, 0); h0 = gate.hp; P.TestAttack(2); yield return W(.3f); P.TestRelease(); yield return W(.5f); Check("用刀也能砍城門", gate.hp < h0, $"{h0:0} → {gate.hp:0}");
        // 開打：守軍從牆上還擊，攻方打門
        P.Teleport(s0.Pos + b.dir * 100 + Vector3.Cross(Vector3.up, b.dir) * 22); P.TestLook(Quaternion.LookRotation(-b.dir - Vector3.Cross(Vector3.up, b.dir) * .5f).eulerAngles.y, 2); b.muster = 1; int down = 0, up = 0; Actor.Hurt = (a, d, by) => { if (by is Npc n && n.onWall) down++; if (a is Npc m && m.onWall) up++; };
        h0 = gate.hp; Time.timeScale = 3; float t0 = Time.time; bool shot = false, leak = false; while (G.battle == b && gate && !gate.Broken && Time.time - t0 < 300) { if (!shot && gate.hp < 3000) { shot = true; Time.timeScale = 1; yield return Shot("m2_wall"); Time.timeScale = 3; } leak |= b.ua.Any(n => n && !n.dead && Mathf.Max(Mathf.Abs(n.transform.position.x - s0.c.x), Mathf.Abs(n.transform.position.z - s0.c.y)) < 56); yield return null; }
        Time.timeScale = 1; float took = Time.time - t0; Actor.Hurt = null; Check("城牆上的人會反擊", down > 5, $"命中 {down} 次"); Check("攻方會打城牆上的人", up > 0, $"命中 {up} 次"); Check("門破之前沒人進城", !leak); bool open = gate && gate.Broken; Check("攻方打得破城門", open, $"{took:0} 秒 門剩 {(gate ? gate.hp : -1):0} 攻方剩 {b.Na} 對 {b.Nb}");
        if (open)
        {
            P.TestLook(Quaternion.LookRotation(-b.dir - Vector3.Cross(Vector3.up, b.dir) * .5f).eulerAngles.y, 4); yield return W(1); yield return Shot("m3_broken"); Check("門破後可以進城", Path()); { bool stairs = false; float t1 = Time.time; Time.timeScale = 3; while (Time.time - t1 < 26 && G.battle == b) { stairs |= b.ub.Any(n => n && !n.dead && n.Climbing && n.velocity.magnitude > 1); yield return null; } Time.timeScale = 1; Check("守軍走石階下來", stairs); } Check("守軍下城牆巷戰", G.battle != b || !b.ub.Any(n => n && !n.dead && (n.onWall || n.transform.position.y > s0.Pos.y + 4)));
            P.Teleport(s0.Pos + b.dir * 100);
        }
        int inside = 0; bool cut = false, core = false; float cutAt = 0; Time.timeScale = 5; t0 = Time.time; while (G.battle == b && Time.time - t0 < 300) { inside = Mathf.Max(inside, b.ua.Count(n => n && Vector3.Distance(n.transform.position, s0.Pos) < 50)); if (Time.time - t0 > 40) { if (!cut) { cut = true; cutAt = Time.time; P.Teleport(s0.Pos + b.dir * 6); } core |= s0.seized; foreach (var n in Actor.All.OfType<Npc>().Where(n => !n.dead && n.fac == Fac.Feng && Flat(n.transform.position, P.transform.position) < 40).Take(1).ToList()) n.Damage(400, P, n.Chest, Vector3.forward); } yield return null; } if (cut && (core || Time.time - cutAt > 30)) Check("攻進中心會斷掉援兵", core); Time.timeScale = 1; HUD.Close(); Diag(b); Check("攻城分出勝負", G.battle != b, $"又 {Time.time - t0:0} 秒 剩 {b.Na} 對 {b.Nb} 進城 {inside} 人 現屬{Factions.Name[(int)s0.owner]}"); yield return W(.6f); Check("戰後城門復原打開", G.gates.Count == 0 && Path());
    }

    IEnumerator PartN()
    {
        yield return W(.5f); var town = World.Sites[0]; P.Teleport(town.Pos + new Vector3(18, 0, -18)); G.Load(town, true); while (town.filling) yield return null; var shop = Role1(town, Role.Merchant); var hs = P.NearHorse; if (!hs) { hs = Horse.Make(P.transform.position + Vector3.right * 2, 0, true); yield return null; }
        // 買賣：拖曳、Ctrl＋點、買回
        P.bag.Clear(); hs.bag.Clear(); G.money = 1000; G.Talk(shop); Pick("買賣"); yield return W(.2f); Check("商人有貨", G.stock.Count >= 24 && HUD.BagOpen, $"{G.stock.Count} 樣"); Check("賣出一定比買進便宜", G.stock.All(k => Item.IsWare(k.item) ? Item.Price(k.item) < k.price : Item.Price(k.item) <= k.price / 2 + 1), string.Join("、", G.stock.Take(6).Select(k => $"{Item.Name(k.item)} 買{k.price} 賣{Item.Price(k.item)}")));
        HUD.InvDrag(HUD.WareAt(0), HUD.CellCenter(2, 5)); HUD.InvDrag(HUD.WareAt(1), HUD.CellCenter(3, 0)); Check("拖過來先不收錢", P.bag.Count == 1 && P.bag[0] == 0 && hs.bag.Count == 1 && hs.bag[0] == 1 && G.money == 1000 && G.Taking == 70, $"{G.Taking}");
        P.bag.Add(2); HUD.InvDrag(HUD.CellCenter(2, 1), HUD.CellCenter(5, 7)); Check("拖過去也先不給錢", !P.bag.Contains(2) && G.Giving == 60 && G.stock[0].back && G.money == 1000); G.extra[0]++; yield return W(.2f); yield return Shot("n1_trade"); Check("成交只結差額", G.Settle() && G.money == 1000 - 70 + 60 - 15, $"{G.money}");
        int m0 = G.money; HUD.WareAt(0); HUD.InvClick(HUD.CellCenter(5, 0), 0, 1, true); G.Settle(); Check("照原價買回", (P.bag.Contains(2) || P.slots[2] != null) && G.money == m0 - 60 && !G.stock[0].back); m0 = G.money; HUD.InvClick(HUD.WareAt(106), 0, 1, true); int gi0 = P.bag.IndexOf(106); HUD.InvDrag(HUD.CellCenter(2, gi0), HUD.CellCenter(5, 3)); Check("拿了再退回不虧錢", !G.Dealing && G.money == m0 && !G.stock[0].back);
        P.bag.Clear(); G.Mark(); P.bag.Add(8); G.Mark(); HUD.InvClick(HUD.CellCenter(2, 0), 0, 1, true); Check("Ctrl 不會誤賣傳奇", P.bag.Contains(8)); HUD.InvDrag(HUD.CellCenter(2, 0), HUD.CellCenter(5, 3)); G.Settle(); Check("拖過去可以賣傳奇", !P.bag.Contains(8) && G.money == m0 + 600);
        // 各地差價的貨物也在同一個視窗
        G.money = 1000; int wp = G.WarePrice(town, 1); HUD.InvDrag(HUD.WareAt(201), HUD.CellCenter(2, 0)); HUD.InvClick(HUD.WareAt(201), 0, 1, true); Check("貨物拖過來 5 份、Ctrl 點 1 份", G.cargo[1] == 6 && G.Taking == wp * 6 && G.money == 1000, $"{G.cargo[1]} 份"); yield return W(.2f); yield return Shot("n1b_goods"); G.Settle(); Check("貨物照本地價付錢", G.money == 1000 - wp * 6);
        HUD.InvDrag(HUD.CellCenter(6, 1), HUD.CellCenter(5, 3)); Check("貨物拖過去全賣", G.cargo[1] == 0 && G.Giving == G.SellPrice(town, 1) * 6); HUD.Close(); Check("關掉視窗貨物還在", G.cargo[1] == 6 && G.money == 1000 - wp * 6 && !G.Dealing); G.Talk(shop); Check("商人只剩一個買賣選項", HUD.Find("貨物") < 0 && HUD.Find("子彈") < 0); Pick("買賣"); HUD.InvDrag(HUD.CellCenter(6, 1), HUD.CellCenter(5, 3)); G.Settle(); Check("賣掉貨物收到錢", G.cargo[1] == 0 && G.money == 1000 - wp * 6 + G.SellPrice(town, 1) * 6);
        G.money = 5; int bc = P.bag.Count; HUD.InvClick(HUD.WareAt(106), 0, 1, true); Check("錢不夠不能成交", !G.Settle() && G.money == 5); G.CallOff(); G.money = 5000; P.bag.Clear(); while (P.bag.Count < Player.BagMax) P.bag.Add(0); G.Mark(); HUD.InvDrag(HUD.WareAt(106), HUD.CellCenter(2, 0)); Check("背包滿了拿不過來", !G.Dealing && P.bag.Count == Player.BagMax); P.bag.Clear(); G.Mark(); HUD.Close();
        P.bag.Add(105); HUD.OpenBag(); yield return null; HUD.InvClick(HUD.CellCenter(2, 0), 0, 1, true); Check("平時 Ctrl＋點一下穿上", P.worn[1] == 5 && G.stock.Count == 0); HUD.InvDrag(HUD.CellCenter(1, 1), HUD.CellCenter(2, 3)); Check("拖到背包＝脫下", P.worn[1] < 0 && P.bag.Contains(105)); HUD.Close(); P.bag.Clear();
        // 經驗與技能
        Check("一開始可帶 10 人", G.level == 1 && G.points == 0 && G.PartyMax == 10); P.Teleport(Wild()); yield return null; var foe = G.Soldier(Fac.Bandit, P.transform.position + Vector3.forward * 3, null); foe.enabled = false; int x0 = G.xp; foe.Damage(9999, P, foe.Chest, Vector3.forward); int own = G.xp - x0; Check("親手殺敵得經驗", own >= 10, $"+{own}");
        var pal = G.Recruit(Fac.Zhi); foe = G.Soldier(Fac.Bandit, P.transform.position + Vector3.forward * 3, null); foe.enabled = false; x0 = G.xp; foe.Damage(9999, pal, foe.Chest, Vector3.forward); Check("部下殺敵分四分之一", G.xp > x0 && G.xp - x0 <= own / 2, $"+{G.xp - x0}"); var other = G.Soldier(Fac.Zhi, P.transform.position + Vector3.right * 4, null); foe = G.Soldier(Fac.Bandit, P.transform.position + Vector3.forward * 3, null); foe.enabled = false; x0 = G.xp; foe.Damage(9999, other, foe.Chest, Vector3.forward); Check("別人殺的沒有經驗", G.xp == x0);
        G.GainXp(Game.Need(1) + Game.Need(2) + Game.Need(3)); Check("升級得技能點", G.level == 4 && G.points == 3, $"等級 {G.level} 點 {G.points}"); yield return W(.3f); yield return Shot("n2_level"); float hp0 = P.maxHp, d0 = P.dmgMul; G.Codex(); Pick("技能"); yield return W(.2f); yield return Shot("n3_skills"); Pick("生命"); Pick("攻擊"); Pick("統帥"); Check("三種技能都有效", P.maxHp == hp0 + 15 && P.dmgMul > d0 + .05f && G.PartyMax == 15 && G.points == 0, $"生命 {P.maxHp} 傷害 {P.dmgMul:0.00} 帶兵 {G.PartyMax}"); Pick("統帥"); Check("沒點數不能加", G.PartyMax == 15); HUD.Close();
        {
            int l0 = G.level, s0 = G.skill[0], s1 = G.skill[1], s2 = G.skill[2]; Check("越後面越難升、技能越貴", Game.Need(60) > Game.Need(30) * 2 && Game.Need(30) > Game.Need(10) * 3 && Game.SkillCost(0, 0) == 1 && Game.SkillCost(0, 15) == 4 && Game.SkillCost(2, 24) == 4, $"升級 {Game.Need(10)}/{Game.Need(30)}/{Game.Need(60)}"); while (G.level < 60) G.GainXp(Game.Need(G.level)); Check("等級沒有上限", G.level == 60 && G.points == 60 - l0, $"{G.level} 級 {G.points} 點");
            G.points = 999; for (int i = 0; i < 4; i++) while (G.Learn(i)) { } Check("技能各有上限，統帥可帶 200 人", G.PartyMax == 200 && G.skill[0] == 20 && G.skill[1] == 15 && G.skill[3] == 15 && P.maxHp == 450 && Mathf.Abs(P.armor - .7f) < .01f, $"用掉 {999 - G.points} 點 生命 {P.maxHp} 減傷 {(1 - P.armor) * 100:0}% 傷害 {P.dmgMul:0.0}"); G.SkillMenu(); yield return W(.2f); yield return Shot("n4_maxskill"); HUD.Close(); G.Save(); G.skill[3] = 0; G.Load(); yield return null; Check("防禦技能會存檔", G.skill[3] == 15); G.skill[0] = s0; G.skill[1] = s1; G.skill[2] = s2; G.skill[3] = 0; G.points = 0; P.RecalcGear();
        }
        P.Wear(5); Check("換裝備不會洗掉技能", P.maxHp == hp0 + 35 && P.dmgMul > d0 + .05f, $"{P.maxHp}"); G.Save(); int lv = G.level; G.level = 9; G.skill[2] = 7; G.points = 5; G.Load(); yield return null; Check("技能存得進存檔", G.level == lv && G.skill[2] == 1 && G.points == 0 && P.maxHp == hp0 + 35); HUD.Close();
    }

    IEnumerator PartO()
    {
        yield return W(.5f); var vil = G_Site("青石村"); P.Teleport(vil.Pos + new Vector3(7, 0, -6)); G.Load(vil, true); yield return null; G.money = 5000; for (int i = 0; i < 4; i++) G.Learn(2); G.points = 5; for (int i = 0; i < 5; i++) G.Learn(2);
        // 士兵升級
        for (int i = 0; i < 6; i++) G.Recruit(Fac.Zhi); var a = G.party[0]; int key = Game.KeyOf(a.unit); float hp0 = a.maxHp, d0 = a.dmgMul; Check("沒經驗不能升級", G.Upgrade(key) == 0 && G.money == 5000);
        int before = a.unit[3]; var foe = G.Soldier(Fac.Bandit, P.transform.position + Vector3.forward * 3, null); foe.enabled = false; foe.Damage(9999, a, foe.Chest, Vector3.forward); Check("部下殺敵自己得經驗", a.unit[3] > before, $"+{a.unit[3] - before}");
        foreach (var n in G.party) n.unit[3] = 400; G.JoinHero(G.Heroes[0]); G.JoinHero(G.Heroes[3]); G.Heroes[0].points = 2; HUD.OpenParty(); yield return W(.3f); yield return Shot("o1_party");
        Check("升一級", G.Upgrade(key) == 1 && a.unit[2] == 1 && a.maxHp > hp0 && a.dmgMul > d0 && G.money == 4975, Game.UnitName(Game.KeyOf(a.unit))); Check("其他人一次升", G.Upgrade(key, 99) == 5); int k1 = Game.KeyOf(a.unit); G.Upgrade(k1, 99); Check("精銳換上精良武器", G.party.Where(n => n.unit != null).All(n => n.unit[2] == 2 && n.w.Id == n.unit[4]) && G.party.Any(n => n.unit != null && n.w.tier >= 1), string.Join("、", G.party.Where(n => n.unit != null).Select(n => n.w.name))); key = Game.KeyOf(a.unit);
        // 留守
        int m = G.party.Count, pay0 = G.Upkeep; Check("留下部隊", G.Leave(key, 4) == 4 && vil.stash.Count == 4 && G.party.Count == m - 4); Check("守軍只領半餉", G.Upkeep < pay0); yield return W(.3f); yield return Shot("o2_garrison"); HUD.Close(); var guard = Actor.All.OfType<Npc>().Where(n => n.post == vil).ToList(); Check("守軍站在村裡、不跟著走", guard.Count == 4 && guard.All(n => !n.follower && n.fac == Fac.Player));
        guard[0].Damage(99999, null, guard[0].Chest, Vector3.forward); Check("守軍陣亡會扣掉", vil.stash.Count == 3); P.Teleport(Wild()); yield return null; yield return null; Check("離開村莊領不回", G.Camp == null && G.Fetch(key) == 0 && vil.stash.Count == 3); HUD.OpenParty(); yield return W(.2f); yield return Shot("o3_away"); HUD.Close(); Check("離開村莊留不下", G.Leave(key) == 0);
        var red = World.Sites.First(s => s.kind == SiteKind.Village && s.owner != vil.owner); var keep = red.owner; red.owner = Fac.Japan; P.Teleport(red.Pos + Vector3.right * 4); yield return null; Check("敵方村莊不能留", G.Leave(key) == 0); red.owner = keep;
        // 存檔、走遠再回來
        yield return new WaitForSeconds(2); G.Save(); vil.stash.Clear(); foreach (var h in G.Heroes) h.points = 0; G.Load(); yield return null; Check("守軍與部隊會存檔", vil.stash.Count == 3 && vil.stash.All(u => u[2] == 2) && G.party.Count(n => n.unit != null) == 2 && G.party.Where(n => n.unit != null).All(n => n.unit[2] == 2 && n.w.Id == n.unit[4]) && G.Heroes[0].points == 2, $"守軍 {vil.stash.Count} 部下 {G.party.Count}");
        P.Teleport(vil.Pos + new Vector3(7, 0, -6)); G.Load(vil, true); yield return new WaitForSeconds(2); int seen = Actor.All.OfType<Npc>().Count(n => n.post == vil && !n.dead); Check("回來時守軍還在", seen == 3, $"{seen} 人"); m = G.party.Count; Check("回到當地領回", G.Fetch(key, 99) == 3 && vil.stash.Count == 0 && G.party.Count == m + 3 && !Actor.All.OfType<Npc>().Any(n => n.post == vil) && G.party.All(n => n.follower)); m = G.party.Count; G.Dismiss(key); Check("解散一人", G.party.Count == m - 1);
        // 夥伴
        var q = G.Heroes[3]; foe = G.Soldier(Fac.Bandit, P.transform.position + Vector3.forward * 3, null); foe.enabled = false; int x0 = q.xp; foe.Damage(9999, q.npc, foe.Chest, Vector3.forward); Check("夥伴殺敵得經驗", q.xp > x0 || q.level > 1); q.points = 3; float qh = q.npc.maxHp, qd = q.npc.dmgMul, qa = q.npc.aimMul; G.HeroMenu(q); yield return W(.2f); yield return Shot("o4_hero"); Pick("生命"); Pick("攻擊"); Pick("槍法"); Check("夥伴三種技能", q.npc.maxHp == qh + 20 && q.npc.dmgMul > qd && q.npc.aimMul < qa && q.points == 0); Pick("攻擊"); Check("夥伴沒點數不能加", q.skill[1] == 1);
        P.bag.Clear(); P.bag.AddRange(new[] { 102, 105, 26 }); Pick("換裝備"); Check("打開夥伴的裝備", HUD.Fit == q); var old = q.Held; HUD.InvClick(HUD.CellCenter(2, 0), 0, 1, true); HUD.InvDrag(HUD.CellCenter(2, 0), HUD.CellCenter(1, 1)); HUD.InvClick(HUD.CellCenter(2, 0), 0, 1, true); yield return W(.2f); yield return Shot("o5_fit"); Check("給夥伴穿戴與換槍", q.worn[0] == 2 && q.worn[1] == 5 && q.npc.w == Weapon.All[26] && q.npc.armor < .7f && P.bag.Count == 1 && P.bag[0] == old.Id && P.worn[1] < 0, string.Join(",", P.bag)); HUD.InvClick(HUD.CellCenter(0, 0), 0, 1, true); Check("夥伴不會變空手", q.npc.w == Weapon.All[26]); HUD.InvDrag(HUD.CellCenter(1, 1), HUD.CellCenter(2, 4)); Check("可以脫下來", q.worn[1] < 0 && P.bag.Contains(105)); HUD.Close();
        q.npc.JumpTo(P.transform.position + P.CamForward * 2.5f); yield return W(1); yield return Shot("o6_herolook"); G.Save(); q.worn[0] = -1; q.arm = null; q.skill[1] = 0; G.Load(); yield return null; Check("夥伴的技能裝備會存檔", q.worn[0] == 2 && q.npc.w == Weapon.All[26] && q.skill[1] == 1 && q.npc.maxHp == qh + 20);
        // 捏臉
        P.Teleport(vil.Pos + new Vector3(7, 0, -12)); foreach (var n in G.party) n.JumpTo(P.transform.position + new Vector3(0, 0, -14)); World.Hour = 11; yield return W(.4f); G.EditFace(); yield return W(.4f); yield return Shot("o7_face");
        int no = 8; foreach (var (f, s) in new[] { (new[] { 1, 1, 4, 0, 0, 0 }, new[] { -.6f, -.8f, 0, -.5f, .8f }), (new[] { 0, 3, 3, 0, 1, 0 }, new[] { 1, 1, -.6f, 1, -.4f }), (new[] { 0, 2, 2, 3, 3, 0 }, new[] { -1, .2f, 1, .6f, 0f }), (new[] { 1, 4, 5, 4, 0, 0 }, new[] { 0, -.4f, .3f, -.2f, .5f }), (new[] { 0, 0, 0, 2, 2, 0 }, new[] { .4f, .3f, 0, .4f, 0f }) }) { P.SetFace(f, s); HUD.faceYaw = no % 2 == 0 ? 25 : -40; yield return W(.15f); yield return Shot("o" + no++ + "_face"); }
        for (int i = 0; i < 20; i++) P.RandomFace(); P.SetFace(new[] { 1, 2, 4, 1, 0, 1 }, new[] { .5f, -.5f, .2f, 0, 1f }); HUD.FaceDone(); Check("捏完臉戴回帽子", !HUD.FaceOpen && P.Looks("GearHat")); G.Save(); P.SetFace(null, null); G.Load(); yield return null; Check("容貌會存檔", P.face.SequenceEqual(new[] { 1, 2, 4, 1, 0, 1 }) && Mathf.Abs(P.shape[4] - 1) < .01f); P.TestLook(P.transform.eulerAngles.y + 180, 8); yield return W(.5f); yield return Shot("o13_body");
        // 主角近照：男女、各種裝備，走路時手腳真的有在動
        float hy = P.Suit.Bones["hand_r"].position.y - P.transform.position.y; Check("主角站著時手是放下的", hy < 1.25f, $"手高 {hy:0.00}"); var hudO = FindFirstObjectByType<HUD>(); if (hudO) hudO.enabled = false;
        var eye = Camera.main; int shot = 0; foreach (var n in G.party) n.gameObject.SetActive(false); P.Teleport(Wild());
        foreach (var (f, gear, arm) in new[] { (new[] { 0, 1, 1, 0, 0, 1 }, new int[0], Weapon.Dadao), (new[] { 1, 1, 3, 0, 0, 0 }, new int[0], Weapon.Dadao), (new[] { 0, 2, 2, 0, 1, 0 }, new[] { 3, 7, 10, 13 }, Weapon.All[24]), (new[] { 1, 0, 4, 1, 0, 0 }, new[] { 1, 4, 8, 11, 14 }, Weapon.All[27]), (new[] { 0, 3, 1, 0, 3, 0 }, new[] { 2, 5, 9, 12, 15 }, Weapon.Dadao), (new[] { 1, 2, 5, 3, 0, 0 }, new[] { 0, 6, 8, 11, 13 }, Weapon.Dadao) })
        {
            P.ClearGear(); P.SetFace(f, new float[5]); foreach (int g in gear) P.Wear(g); P.slots[0] = arm; P.SetSlot(1); P.SetSlot(0); yield return W(.8f); P.enabled = false; float fov = eye.fieldOfView; eye.fieldOfView = 38; var fw = P.transform.forward; var c = P.transform.position + Vector3.up * .95f; eye.transform.position = c + Quaternion.Euler(0, shot % 2 == 0 ? 28 : -32, 0) * fw * 3.1f + Vector3.up * .35f; eye.transform.LookAt(c); yield return null; yield return Shot("u" + ++shot + "_hero"); eye.fieldOfView = fov; P.enabled = true;
        }
        var foot = P.Suit.Bones["foot_l"]; P.testWalk = true; float lo = 9, hi = -9; for (float e = 0; e < 1.5f; e += Time.deltaTime) { float q2 = Vector3.Dot(foot.position - P.transform.position, P.transform.forward); lo = Mathf.Min(lo, q2); hi = Mathf.Max(hi, q2); yield return null; } P.testWalk = false; Check("主角走路時腳會動", hi - lo > .25f, $"步幅 {hi - lo:0.00}"); if (hudO) hudO.enabled = true;
    }
}
