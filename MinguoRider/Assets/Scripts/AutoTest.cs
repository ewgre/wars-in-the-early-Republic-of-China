using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>自動測試：MinguoRider.exe -autotest -out 資料夾 [-part a|b|c|d|e|f|g|h|i|j|k|m|n|o]。a 測操作與畫面，b 測招兵、法規與謀生，c 測傳奇、存檔、征戰與統一，d 測復活、裝備、導航、仇恨、國力平衡，e 測大會戰，f 測存檔欄位與開新遊戲，g 測昏迷獲救與物品庫，h 測換裝外觀、派系特色與新武器，i 測送信與碰撞，j 測車流，k 測車輛禮讓行人，m 測攻城的城門與城牆，n 測買賣介面與技能點，o 測部隊、留守、夥伴與捏臉。</summary>
public partial class AutoTest : MonoBehaviour
{
    public static bool Running;
    readonly List<string> log = new List<string>(); string dir = "."; int fail, errors; string part { get => Part; set => Part = value; } public static string Part = "a";

    void Awake()
    {
        Running = true; Application.runInBackground = true; QualitySettings.vSyncCount = 0;
        var a = Web.Args; int i = Array.IndexOf(a, "-out"); if (i >= 0) dir = a[i + 1]; i = Array.IndexOf(a, "-part"); if (i >= 0) part = a[i + 1];
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Exception || t == LogType.Error) { if (errors++ < 12) log.Add("ERROR " + m + " | " + st.Split('\n').FirstOrDefault()); } };
        StartCoroutine(Guard(part=="skins" ? PartSkins() : part=="app" ? PartApp() : part=="nra" ? PartNra() : part=="hats" ? PartHats() : part=="mghold" ? PartMgHold() : part=="port" ? PartPort() : part=="tower" ? PartTower() : part=="style" ? PartStyle() : part=="naval" ? PartNaval() : part=="fleet" ? PartFleet() : part=="island" ? PartIsland() : part=="seareset" ? PartSeaReset() : part=="ships" ? PartShips() : part=="grade" ? PartGrade() : part=="proof" ? PartProof() : part=="cost" ? PartCost() : part=="shine" ? PartShine() : part=="reel" ? PartReel() : part=="feats" ? PartFeats() : part=="seahost" ? PartSea(true) : part=="seaguest" ? PartSea(false) : part=="tropic" ? PartTropic() : part=="archive" ? PartArchive() : part=="frontier" ? PartFrontier() : part=="lamps" ? PartLamps() : part=="spray" ? PartSpray() : part=="grudge" ? PartGrudge() : part=="banks" ? PartBanks() : part=="passage" ? PartPassage() : part=="audit" ? PartAudit() : part=="belt" ? PartBelt() : part=="portraits" ? PartPortraits() : part=="lordhost" ? PartLordRoom(true) : part=="lordguest" ? PartLordRoom(false) : part == "ocean" ? PartOcean() : part == "field" ? PartFieldRecord() : part == "rain" ? PartRain() : part == "general" ? PartGeneral() : part == "fell" ? PartFell() : part == "storm" ? PartStorm() : part == "roam" ? PartRoam() : part == "recall" ? PartRecall() : part == "kit" ? PartKit() : part == "nade" ? PartNade() : part == "keephost" ? PartKeepHost() : part == "keepguest" || part == "newguest" ? PartKeepGuest() : part == "east" ? PartEast() : part == "file" ? PartFile() : part == "skirmish" ? PartSkirmish() : part == "duel" ? PartDuel() : part == "mount" ? PartMount() : part == "space" ? PartSpace() : part == "taskhost" ? PartTaskHost() : part == "taskguest" ? PartTaskGuest() : part.StartsWith("dune") ? PartDune() : part == "invite" ? PartInvite() : part == "realm" ? PartRealm() : part == "heap" ? PartHeap() : part == "sunk" ? PartSunk() : part == "alarm" ? PartAlarm() : part == "aim" ? PartAim() : part == "trade" ? PartTrade() : part == "flank" ? PartFlank() : part == "remount" ? PartRemount() : part == "look" ? PartLook() : part == "guide" ? PartGuide() : part == "kneel" ? PartKneel() : part == "arms" ? PartArms() : part == "near" ? PartNear() : part == "host" ? PartHost() : part == "guest" ? PartGuest() : part == "faces" ? PartFaces() : part == "warlord" ? PartWarlord() : part == "roster" ? PartRoster() : part == "edge" ? PartEdge() : part == "warhost" ? PartWarHost() : part == "warguest" ? PartWarGuest() : part == "thinghost" ? PartThingHost() : part == "thingguest" ? PartThingGuest() : part == "crouch" ? PartCrouch() : part == "upall" ? PartUpAll() : part == "squadhost" ? PartSquadHost() : part == "squadguest" ? PartSquadGuest() : part == "mini" ? PartMini() : part == "cohost" ? PartCoHost() : part == "coguest" ? PartCoGuest() : part == "morale" ? PartMorale() : part == "choice" ? PartChoice() : part == "reign" ? PartReign() : part == "saga" ? PartSaga() : part == "train" ? PartTrain() : part == "voice" ? PartVoice(): part == "ladder" ? PartLadder() : part == "cap" ? PartCap() : part == "rear" ? PartRear() : part == "plan" ? PartPlan() : part == "breach" ? PartBreach() : part == "inside" ? PartInside() : part == "pact" ? PartPact() : part == "theft" ? PartTheft() : part == "auto" ? PartAuto() : part == "flag" ? PartFlag() : part == "perf" ? PartPerf() : part == "feel" ? PartFeel() : part == "gait" ? PartGait() : part == "bunker" ? PartBunker() : part == "rescue" ? PartRescue() : part == "trench" ? PartTrench() : part == "stable" ? PartStable() : part == "a" ? PartA() : part == "b" ? PartB() : part == "c" ? PartC() : part == "d" ? PartD() : part == "e" ? PartE() : part == "f" ? PartF() : part == "g" ? PartG() : part == "h" ? PartH() : part == "i" ? PartI() : part == "j" ? PartJ() : part == "k" ? PartK() : part == "l" ? PartL() : part == "y" ? PartY() : part == "z" ? PartZ() : part == "1" ? Part1() : part == "2" ? Part2() : part == "3" ? Part3() : part == "4" ? Part4() : part == "5" ? Part5() : part == "6" ? Part6() : part == "7" ? Part7() : part == "8" ? Part8() : part == "9" ? Part9() : part == "0" ? Part0() : part == "m" ? PartM() : part == "n" ? PartN() : part == "p" ? PartP() : part == "q" ? PartQ() : part == "r" ? PartR() : part == "s" ? PartS() : part == "t" ? PartT() : part == "u" ? PartU() : part == "v" ? PartV() : part == "w" ? PartW() : part == "x" ? PartX() : PartO()));
    }

    IEnumerator Guard(IEnumerator e)
    {
        float t0 = Time.realtimeSinceStartup;
        while (true)
        {
            object cur;
            try { if (!e.MoveNext()) break; cur = e.Current; } catch (Exception x) { log.Add("CRASH " + x); fail++; break; }
            if (Time.realtimeSinceStartup - t0 > (Web.Phone ? 200 : 100)) { log.Add("TIMEOUT"); fail++; break; }
            yield return cur;
        }
        log.Add($"RESULT part={part} fail={fail} errors={errors} seconds={Time.realtimeSinceStartup - t0:0}");
        if (Application.platform == RuntimePlatform.WebGLPlayer) { Debug.Log("AUTOTEST\n" + string.Join("\n", log)); yield break; }
        File.WriteAllLines(Path.Combine(dir, $"test_{part}.txt"), log); Application.Quit(fail + errors > 0 ? 1 : 0);
    }

    void Check(string n, bool ok, string d = "") { log.Add((ok ? "PASS " : "FAIL ") + n + "  " + d); if (!ok) fail++; }
    IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); if (Application.platform == RuntimePlatform.WebGLPlayer) yield break; ScreenCapture.CaptureScreenshot(Path.Combine(dir, n + ".png")); yield return null; yield return null; }
    static WaitForSecondsRealtime W(float s) => new WaitForSecondsRealtime(s);
    static Vector3 A(float x, float z) { var s = World.Sites[0]; float k = s.half - 60; if (Mathf.Abs(x) >= 60) x += Mathf.Sign(x) * k; if (Mathf.Abs(z) >= 60) z += Mathf.Sign(z) * k; return World.At(s.c.x + x, s.c.y + z); }      // 城外的點跟著城牆往外移
    /// <summary>最近一條公路往外 50 公尺的那一點。</summary>
    static Vector3 RoadOut(Vector3 p) { var q = new Vector2(p.x, p.z); Vector2[] b = null; float d = 1e9f; for (int k = 0; k < ChinaData.Highways; k++) foreach (var l in new[] { World.Roads[k], World.Roads[k].Reverse().ToArray() }) if ((l[0] - q).magnitude < d) { d = (l[0] - q).magnitude; b = l; } float left = 50; for (int i = 0; i + 1 < b.Length; i++) { float m = (b[i + 1] - b[i]).magnitude; if (left < m) { var e = Vector2.Lerp(b[i], b[i + 1], left / m); return World.At(e.x, e.y); } left -= m; } return World.At(b[b.Length - 1].x, b[b.Length - 1].y); }
    static Vector2? open;
    /// <summary>野外的一塊平地：離據點、道路、河、海都遠。</summary>
    public static Vector3 Wild(float dx = 0, float dz = 0)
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
        G.money = 5000; var el = Actor.All.OfType<Npc>().First(n => n.role == Role.Elder); G.Talk(el); Pick("系精兵"); Check("村莊招精兵", G.party.Last().elite && G.party.Last().maxHp > 150, G.party.Last().w.name); G.AddRel(Fac.Zhi, 40); G.Talk(el); int pi = HUD.Find("招募衛隊旅"); if (pi >= 0) HUD.Choose(pi); Check("村莊招傘騎衛隊", G.party.Last().kind == 2 && G.party.Last().Mounted); HUD.Close();
        Check("18 國與傳奇分散", G.legends.Count == 18 && G.legends.Select(l => l.site.owner).Distinct().Count() == 18); Check("各國將領部隊", G.armies.Count == 36);
        P.Teleport(Wild()); yield return null; Check("城外遭遇", G.Encounter(true) && G.Encounter(false)); foreach (var x in Actor.All.OfType<Npc>().Where(n => n.fac == Fac.Bandit).ToArray()) Destroy(x.gameObject);
        // 法規與通緝分開計算
        P.Teleport(A(4, 25)); yield return null; yield return null; var town = World.Sites[0]; G.StopBattle(); G.Load(town, true); Check("轄區", G.Juris == Fac.Zhi); World.Hour = 23.5f; HUD.Close();
        var cop = Actor.All.OfType<Npc>().First(n => n.fac == Fac.Police && n.homeSite == town && n.role == Role.None); P.Teleport(cop.transform.position + Vector3.right * 6);
        Time.timeScale = 4; yield return new WaitForSeconds(14); Check("違反宵禁只勸告、不通緝", G.Stars == 0 && HUD.Log.Any(s => s.Contains("巡警勸告")), "星數 " + G.Stars); G.Crime(200, "測試"); yield return new WaitForSeconds(12); Time.timeScale = 1;
        Check("警察前來追捕", Actor.All.OfType<Npc>().Count(n => n.fac == Fac.Police && n.target == P) >= 2, "追捕人數 " + Actor.All.OfType<Npc>().Count(n => n.fac == Fac.Police && n.target == P) + $" 星 {G.Stars} 警 " + string.Join(" ", Actor.All.OfType<Npc>().Where(n => n.fac == Fac.Police && !n.dead).Select(n => $"{Flat(n.transform.position, P.transform.position):0}m/{(n.target ? n.target.name : "-")}")) + $" 戰 {G.battle?.name}");
        P.Teleport(G_Site("鎮南關").Pos + Vector3.forward * 60); yield return null; yield return null; Check("離開轄區不再被追", G.Stars == 0); World.Hour = 9; G.heat[(int)Fac.Zhi] = 0;
        // 前期謀生：跑商、入伍、出征、商隊
        var v1 = World.Sites[0]; var v2 = World.Sites.Where(s => s.tavern != null).OrderByDescending(s => G.WarePrice(s, 0)).First(); var v0 = World.Sites.Where(s => s.tavern != null).OrderBy(s => G.WarePrice(s, 0)).First();
        int w0 = G.money; Check("低買高賣有利潤", G.SellPrice(v2, 0) > G.WarePrice(v0, 0), $"{v0.name} {G.WarePrice(v0, 0)} → {v2.name} {G.SellPrice(v2, 0)}");
        var of = OfficerOf(Fac.Feng); Game.SetWarPublic(Fac.Feng, Fac.Japan); G.Talk(of); int oi = HUD.Find("入伍當兵"); if (oi >= 0) HUD.Choose(oi); Check("入伍當兵", G.allegiance == Fac.Feng && G.SoldierPay == 30);
        OfficerlessLoad(Fac.Japan); w0 = G.money; var en = Actor.All.OfType<Npc>().First(n => n.fac == Fac.Japan && n.role == Role.None); en.Damage(9999, P, en.Chest + Vector3.up * 3, Vector3.up); Check("殺敵領賞", G.service == 1 && G.money > w0);
        G.Talk(of); oi = HUD.Find("隨軍出征"); if (oi >= 0) HUD.Choose(oi); Check("隨軍出征", G.quest == Game.Quest.Campaign, G.questText); G.CancelQuest();
        G.StopBattle(); G.StartCaravan(v1); Time.timeScale = 6; float ct = Time.time; while (G.quest == Game.Quest.Caravan && Time.time - ct < 150) { if (G.Shut) G.StopBattle(); P.JumpNear(G.questPos); foreach (var b in Actor.All.OfType<Npc>().Where(n => n.questTarget && !n.dead).ToArray()) b.Damage(999, P, b.Chest + Vector3.up * 3, Vector3.up); yield return new WaitForSeconds(1); } Time.timeScale = 1; Check("護送商隊完成", HUD.Log.Any(s => s.Contains("任務完成")), $"{Time.time - ct:0} 遊戲秒");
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
            Check("交戰時可選進攻、和解、投降", HUD.Find("進攻") >= 0 && HUD.Find("付錢和解") >= 0 && HUD.Find("投降") >= 0); G.money = G.PeaceCost + 400; Pick("付錢和解"); Check("付錢和解", !Game.AtWar(Fac.Player, yf) && G.money == 400);
            G.DeclareWar(yf); G.money = 50; G.DiplomacyMenu(); Pick(yn + "　"); Pick("付錢和解"); Check("錢不夠不能和解", Game.AtWar(Fac.Player, yf) && G.money == 50);
            // 投降：先確認；交一半錢、割一座據點
            G.money = 1000; int own = G.Owned, men = G.party.Count; Pick("投降"); bool ask = Game.AtWar(Fac.Player, yf) && G.money == 1000 && HUD.LastTitle.Contains("投降？"); yield return W(.2f); yield return Shot("c5_surrender"); Pick("投降"); Check("投降：交一半錢、割一座據點、停戰", ask && !Game.AtWar(Fac.Player, yf) && G.money == 500 && G.Owned == own - 1 && G.party.Count == men, $"錢 {G.money} 據點 {own} → {G.Owned}");
            // 進攻：有領地就調大軍，沒領地就標記目標
            HUD.Close(); if (G.Owned == 0) G.Capture(gui, Fac.Player); HUD.Close(); G.battle = null; G.money = 1000; G.DiplomacyMenu(); Pick(yn + "　"); Pick("進攻"); yield return W(.2f); yield return Shot("c6_attack"); HUD.Choose(0); Check("進攻：宣戰並調大軍攻打選定據點", G.battle != null && G.battle.a == Fac.Player && G.battle.b == yf && G.battle.site.owner == yf && G.money == 700 && Game.AtWar(Fac.Player, yf), G.battle?.name); G.money = G.PeaceCost + 400; G.MakePeace(yf); Check("和解後那場會戰取消", G.battle == null && G.money == 400);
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
        Time.timeScale = 4; yield return new WaitForSeconds(6); Check("復活後生命全滿", !P.dead && P.hp >= P.maxHp && P.stamina >= 99, $"{P.hp}/{P.maxHp}"); Check("不在她面前復活", Vector3.Distance(P.transform.position, liu.Pos) > 150, $"{Vector3.Distance(P.transform.position, liu.Pos):0} 公尺 {G.Local.name}"); float off = Vector3.Distance(P.transform.position, G.Local.Pos); Check("不在宣戰國復活", off > G.Local.r + 60 || G.Local.owner != Fac.Wan && !Game.AtWar(Fac.Player, G.Local.owner), $"離{G.Local.name} {off:0} 公尺"); Check("死後通緝歸零（宣戰國除外）", Enumerable.Range(0, G.heat.Length).All(k => G.heat[k] == (k == (int)Fac.Wan ? 300 : 0)) && G.Stars == 0 && G.rel[(int)Fac.Nra] > -20 && !Actor.All.OfType<Npc>().Any(n => n.fac == Fac.Police && n.target == P)); Check("她已消氣", !lg || !lg.angry);
        HUD.Close(); yield return new WaitForSeconds(10); Time.timeScale = 1; Check("復活後沒有再被打", !P.dead && P.hp >= P.maxHp - 1, $"{P.hp:0}");
        // 睡覺
        P.hp = 12; P.stamina = 5; G.money = 5000; var inn = World.Sites.Where(s => s.tavern != null && !Game.AtWar(Fac.Player, s.owner)).OrderBy(s => Flat(s.Pos, P.transform.position)).First(); P.Teleport(inn.Pos + Vector3.right * 4); P.hp = 12; var keeper = Role1(inn, Role.Keeper); G.Talk(keeper); Pick("睡覺"); Check("睡覺補滿生命與體力", P.hp == P.maxHp && P.stamina == 100, $"{P.hp}/{P.maxHp}"); HUD.Close(); yield return null; yield return null; int cash = G.money = 5000, day0 = G.day; float h0 = World.Hour; G.Talk(keeper); Check("剛睡醒不能再睡", G.SleepIn == Mathf.CeilToInt(Game.Tire) && HUD.Find("睡覺（再過") >= 0, $"還要 {G.SleepIn} 小時"); if (HUD.Find("睡覺（再過") >= 0) Pick("睡覺（再過"); Check("連按不會跳時間、不扣錢", G.money == cash && G.day == day0 && Mathf.Abs(World.Hour - h0) < .5f, $"{h0:0.0} → {World.Hour:0.0}"); HUD.Close(); for (int i = 0; i < 6; i++) { World.Hour = (World.Hour + 2.1f) % 24; yield return null; yield return null; } Check("醒著十二小時就能再睡", G.SleepIn == 0, $"還要 {G.SleepIn} 小時");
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
        P.bag.Add(8); P.bag.Add(100); P.bag.Add(106); P.bag.Add(4); G.Load(town, true); HUD.OpenBag(); HUD.InvClick(HUD.CellCenter(2, 1), 0, 1); yield return null; yield return Shot("d3_bag"); int full = P.bag.Count; while (P.bag.Count < Player.BagMax) P.bag.Add(0); while (hs.bag.Count < hs.Space) hs.bag.Add(0); var left = Pickup.Drop(Weapon.Dadao, P.transform.position); Check("滿了就留在地上", !P.Take(left) && Pickup.All.Contains(left)); Destroy(left.gameObject); P.bag.RemoveRange(full, P.bag.Count - full); hs.bag.RemoveRange(5, hs.bag.Count - 5);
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
        var s0 = G_Site("瀋陽"); foreach (var u in G.party) if (u) Destroy(u.gameObject); G.party.Clear(); G.StartBattle(Fac.Jin, Fac.Feng, s0); b = G.battle; P.Teleport(s0.Pos + b.dir * 84); Time.timeScale = 2; yield return new WaitForSeconds(4); if (HUD.LastTitle != null) Pick("幫助晉系"); Check("攻城方在城外集結", b.live && b.ua.Count > Web.Pick(15, 12, 7) && b.ua.All(n => Mathf.Max(Mathf.Abs(n.transform.position.x - s0.c.x), Mathf.Abs(n.transform.position.z - s0.c.y)) > 62), b.name);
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
        G.StartBattle(Fac.Zhi, Fac.Wan, null); P.Teleport(G.battle.pos + Vector3.Cross(G.battle.dir, Vector3.up) * 30); Time.timeScale = 2; yield return new WaitForSeconds(3); HUD.Close(); Pickup.DropGear(P.transform.position); Check("會戰進行中", G.battle != null && G.battle.live && Actor.All.OfType<Npc>().Count(n => n.battle != null) > Web.Pick(30, 24, 14));
        // 開新遊戲必須乾淨
        Time.timeScale = 1; G.PauseMenu(); yield return Shot("f3_pause"); Pick("開新遊戲"); Pick("存檔 1"); HUD.Close(); yield return null; yield return null;
        Check("新遊戲全部重來", G.money == 120 && G.day == day0 && G.Owned == 0 && G.heat.All(h => h == 0) && !G.declared.Any(x => x) && !G.legends[0].dead && P.worn.All(x => x < 0) && P.bag.Count == 0 && P.maxHp == 150 && G.Ships == 0 && !G.Heroes[1].joined && P.slots[2] == null && !P.horse && World.Hour < 8.5f && G.step == 0, $"大洋 {G.money} 第 {G.day} 天 {World.Hour:0.0} 時");
        Check("沒有上一局的人與物", G.battle == null && G.party.Count == 0 && Pickup.All.Count == 0 && !Actor.All.OfType<Npc>().Any(n => n.battle != null || n.fac == Fac.Player) && Horse.All.Count(h => h && h.owned) == 1); Check("各國回到開局", Mathf.Abs(G.armies.Sum(x => x.n) - army0) <= 10 && fort.owner == Fac.Zhi && G.armies.All(x => x.target.owner == x.fac), $"{army0}->{G.armies.Sum(x => x.n)}");
        P.TestLook(150, 10); yield return W(1.5f); Check("村莊人口正常", Actor.All.OfType<Npc>().Count(n => n.role == Role.Elder && n.site == G_Site("青石村")) == 1, $"{Actor.All.Count} 人"); yield return Shot("f4_new");
        // 讀取舊的
        G.LoadMenu(); yield return Shot("f5_load"); Check("只列出有進度的欄位", HUD.OptionCount == 5, $"{HUD.OptionCount - 2} 份"); Pick("存檔 2"); yield return null; yield return null;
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
        P.bag.Clear(); for (int i = 20; i < 31; i++) P.bag.Add(i); P.Wear(2); P.Wear(5); P.Wear(9); P.Wear(12); P.Wear(14); HUD.OpenBag(); yield return W(.2f); yield return Shot("h4_icons"); HUD.Close();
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
            var from = World.Sites[i % N]; G.offer = new Game.Letter(); var l = G.LetterOffer(from); if (l.to < 0) { if (from.isle == 0 && from.owner != Fac.Bandit && !Game.AtWar(Fac.Player, from.owner)) none++; continue; }
            float d = Game.WalkDist(from, World.Sites[l.to]), b = Game.LetterBase(d); seen.Add(l.to); if (l.to == prev) repeat = true; if (World.Sites[l.to] == from) self = true; prev = G.lastLetter = l.to;
            near |= d < Game.LetterMin; price &= l.pay >= Mathf.Floor(b * .85f) && l.pay <= Mathf.Ceil(b * 1.15f) && Mathf.Abs(l.dist - d) <= 6; dmin = Mathf.Min(dmin, d); dmax = Mathf.Max(dmax, d); pmin = Mathf.Min(pmin, l.pay); pmax = Mathf.Max(pmax, l.pay);
            if (i % 40 == 0) yield return null;
        }
        Check("所有據點都可能是目的地", World.Sites.Where((s, q) => s.isle == 0 && s.owner != Fac.Bandit && !Game.AtWar(Fac.Player, s.owner) && !seen.Contains(q) && World.Sites.Count(f => f != s && f.isle == 0 && Flat(f.Pos, s.Pos) < 1000 && !Game.AtWar(f.owner, s.owner)) > 25).Count() <= 6 && none == 0, $"{seen.Count}/{N} 找不到的 {none} 漏掉 " + string.Join("、", World.Sites.Where((s, q) => s.isle == 0 && !seen.Contains(q)).Select(s => s.name + Factions.Name[(int)s.owner]))); Check("不選太近、不選自己", !near && !self, $"路程 {dmin:0}~{dmax:0} 公尺"); Check("不連續去同一個地方", !repeat); Check("按距離計價並浮動 15%", price && pmin >= 51 && pmin < 100 && pmax > 330 && pmax <= 460, $"{pmin}~{pmax} 大洋");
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
        Check("開車撞到自己人：不受傷", pal && pal.hp == 400, $"血 {pal.hp:0}"); Destroy(pal.gameObject); Check("開車撞人：只有擦傷、撞不死", civ.hp < 400 && sol.hp < 400 && civ.hp > 370 && sol.hp > 370 && weak.hp < 10 && !weak.dead, $"血 {civ.hp:0}/{sol.hp:0}/{weak.hp:0}"); Check("撞人不損車", Mathf.Approximately(car.hp, carHp) && !car.wreck, $"車況 {carHp:0} → {car.hp:0}"); Check("開車撞人：不漲通緝、不結仇", G.heat[z] == 0 && !sol.angry && G.rel[z] == 5, $"通緝 {G.heat[z]} 關係 {G.rel[z]}"); P.ExitVehicle(); yield return null;
        Calm(); civ.Damage(5, P, civ.Chest, Vector3.forward); Check("主動攻擊仍會通緝", G.heat[z] > 0, $"{G.heat[z]}");
        // 騎手死掉留下的馬可以直接騎；馬廄裡的馬照樣算偷
        P.Teleport(World.Sites[0].Pos + new Vector3(4, 0, 25)); yield return null; yield return new WaitForSeconds(1.2f); var rid = Npc.Make("Japan", Fac.Japan, P.transform.position + Vector3.forward * 6, Weapon.Dadao, true); rid.enabled = false; var had = new HashSet<Horse>(Horse.All); rid.Damage(9999, null, rid.Chest + Vector3.up * 3, Vector3.forward); yield return null;
        var free = Horse.All.FirstOrDefault(x => !had.Contains(x)); Man(Fac.Civil, P.transform.position + Vector3.right * 3); Calm(); Check("騎手死後留下無主的馬", free && free.loose && G.InSettlement(free.transform.position)); if (free) { P.Ride(free); Check("騎無主的馬不會通緝", P.horse == free && !free.owned && G.heat[z] == 0, $"通緝 {G.heat[z]}"); P.Dismount(false); }
        yield return null; var stab = Horse.Make(P.transform.position + Vector3.left * 3, 0, false); Calm(); P.Ride(stab); Check("牽走別人的馬也不通緝", P.horse == stab && G.heat[z] == 0, $"{G.heat[z]}"); P.Dismount(false); Calm(); yield return null;
        var vic = Man(Fac.Civil, P.transform.position + Vector3.right * 2); G.Rob(vic); Check("搶劫路人會通緝", G.heat[z] > 0, $"{G.heat[z]}"); Calm(); { int m0 = G.money; for (int i = 0; i < 20; i++) G.Rob(vic); Check("同一個人不能一直搶", G.money == m0 && vic.Broke); vic.robbed -= Npc.Poor + 1; G.Rob(vic); Check("過一陣子又有錢", G.money > m0, $"{m0} → {G.money} 距離 {Flat(vic.transform.position, P.transform.position):0.0} 倒 {vic.dead} 跑 {vic.robbed:0}"); Calm(); }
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
        Look(At(1.4f, 8.15f), 1.6f, At(0, 6), 1.24f, 33); yield return W(1); yield return Shot("s0_pack");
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
        Check("士兵都換成新模型", men.All(x => x.Suit)); var fm = Npc.Make("Farmer", Fac.Civil, At(0, 20), null); Check("平民也換成新模型", fm.Suit && fm.Suit.GetComponent<Folk>()); Destroy(fm.gameObject); m0.fac = Fac.Player; var mb = m0.Suit.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name.EndsWith("LOD0")).sharedMaterial; m0.Band(); Check("加入後換上義軍臂章與帽徽", m0.Suit.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name.EndsWith("LOD0")).sharedMaterial != mb);
        foreach (var x in men) Destroy(x.gameObject); string[] cs = { "Idle1", "Run", "Sprint", "CrouchAim", "Walk", "Idle" };
        for (int i = 0; i < 300; i++) { var t = Trooper.Spawn(At((i % 25 - 12) * 1.7f + Random.value * .8f, 9 + i / 25 * 2.6f + Random.value), 180 + Random.Range(-9f, 9), kinds[i / 60 * 4]); t.Play(cs[i / 25 % 6], 0, Random.value); all.Add(t); }
        Look(At(-6, 1), 2.6f, At(2, 22), .8f, 55); yield return W(1.5f); yield return Shot("s4_company"); int n = 0; float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t0 < 3) { n++; yield return null; } float v = n / (Time.realtimeSinceStartup - t0); Check("三百名高畫質士兵幀率", v > 50, $"{v:0} fps {Screen.width}x{Screen.height}");
        foreach (var t in all) Destroy(t.gameObject); Check("城牆換上新石材", Stonework.Dressed > 200, Stonework.Dressed + " 件"); var nj = G_Site("南昌"); World.Hour = 15.6f; P.transform.position = nj.Pos + new Vector3(24, 1, nj.half + 14); yield return W(1.5f); Look(nj.Pos + new Vector3(24, 0, nj.half + 11), 2, nj.Pos + new Vector3(2, 0, nj.half), 3.6f, 58); yield return W(1); yield return Shot("w1_wall"); Look(nj.Pos + new Vector3(3, 0, nj.half + 24), 3, nj.Pos + new Vector3(0, 0, nj.half), 4.2f, 55); yield return W(1); yield return Shot("w2_gate"); cam.fieldOfView = f0; P.enabled = true; if (hud) hud.enabled = true;
    }






    // 對照 1e40f26 的登岸搜尋，兩版注入相同船位與鏡頭向量。
    Vector3? OldBank(Vector3 me,Vector3 face)
    {

        foreach (var s in World.Sites) if (s.dock.HasValue) { var e = s.PierAt(39); if (Vector2.Distance(e, new Vector2(me.x, me.z)) < 26 && World.OnNav(new Vector3(e.x, World.PierY, e.y), 1.5f, out var q) && q.y > World.Water + .4f) return q; }

        face.y = 0; face = face.sqrMagnitude < .01f ? transform.forward : face.normalized;
        for (float r = 6; r <= 50; r += 4)
            for (int i = 0; i < 24; i++)
            {
                var d = Quaternion.Euler(0, ((i + 1) / 2) * (i % 2 == 0 ? -15 : 15), 0) * face * r; float x = me.x + d.x, z = me.z + d.z; if (World.Shore(x, z) < 15) continue; float h = World.H(x, z);
                if (h > World.Water - .3f && World.OnNav(new Vector3(x, h, z), 3, out var q) && World.Shore(q.x, q.z) > 8 && Mathf.Abs(q.y - h) < 2) return q;
            }
        return null;
    }
    IEnumerator PartGrudge()
    {
        yield return W(.5f); HUD.Close(); WipeAll();
        var o=Wild(); P.Teleport(o); yield return W(.4f);
        var home=Fac.Zhi;
        var third=Enumerable.Range((int)Fac.Zhi,(int)Fac.Red-(int)Fac.Zhi+1).Select(i=>(Fac)i)
            .First(f=>f!=home && f!=Fac.Player && f!=Fac.Japan && !Game.AtWar(home,f) && !Game.AtWar(f,home));
        G.allegiance=home; G.rel[(int)third]=0; G.declared[(int)third]=false;
        var guard=G.Soldier(home,o+Vector3.right*3,null);
        var target=G.Soldier(third,o+Vector3.forward*4,null);
        var witness=G.Soldier(third,o+Vector3.forward*7,null);
        Check("投靠勢力與第三方原為中立", !Game.Hostile(target,P)&&!Game.Hostile(guard,target), $"{home} / {third}");
        float hp=target.hp;
        target.Damage(5,P,target.Chest,Vector3.forward);
        Check("第三方受傷後反擊本人",target.hp<hp && Game.Hostile(target,P) && Game.Hostile(witness,P),$"{hp} → {target.hp} 關係 {G.rel[(int)third]}");
        Check("私人衝突未正式宣戰",!G.declared[(int)third] && G.allegiance==home);
        Check("雙方軍隊不因私人衝突交戰",!Game.Hostile(guard,target)&&!Game.Hostile(target,guard)&&!Game.AtWar(home,third)&&!Game.AtWar(third,home));
        G.DeclareWar(third);
        Check("玩家宣戰仍不拖累所屬勢力",Game.AtWar(Fac.Player,third)&&G.declared[(int)third]&&G.allegiance==home&&!Game.AtWar(home,third)&&!Game.AtWar(third,home));
    }
    IEnumerator PartBanks()
    {
        yield return W(.5f);HUD.Close();WipeAll();P.hp=P.maxHp=1e6f;
        var boat=Boat.Make(new Vector2(1340,668),135,null);
        int before=0,after=0,valid=0;
        var rows=new List<string>{"x,z,face_x,face_z,old_x,old_z,new_x,new_z,old_forward_m,new_forward_m"};
        for(int x=1332;x<=1348;x+=2)for(int z=660;z<=676;z+=2){
            var me=new Vector3(x,World.Water,z);
            if(!Boat.Floats(me,135))continue;
            boat.transform.position=me;
            for(int angle=0;angle<180;angle+=15){
                var dir=Quaternion.Euler(0,angle,0)*Vector3.forward;
                bool Bank(Vector3 d){
                    for(int k=6;k<=50;k+=4){
                        var p=me+d*k;
                        if(World.Shore(p.x,p.z)<15)continue;
                        p=World.At(p.x,p.z);
                        if(p.y>World.Water-.3f && World.OnNav(p,3,out var q) && World.Shore(q.x,q.z)>8 && Mathf.Abs(q.y-p.y)<2)return true;
                    }
                    return false;
                }
                if(!Bank(dir)||!Bank(-dir))continue;
                foreach(var f in new[]{dir,-dir}){
                    var old=OldBank(me,f);var now=boat.SpotFacing(f);
                    float Project(Vector3? q)=>q.HasValue?Vector3.Dot(q.Value-me,f):-999;
                    rows.Add(FormattableString.Invariant($"{x},{z},{f.x:F6},{f.z:F6},{old?.x:F3},{old?.z:F3},{now?.x:F3},{now?.z:F3},{Project(old):F3},{Project(now):F3}"));
                    valid++;if(Project(old)>0)before++;if(Project(now)>0)after++;
                    if(x==1340 && z==668)Check("固定船位",Project(now)>0,$"方向 {f} 舊 {old} 新 {now} 舊投影 {Project(old):F2} 新投影 {Project(now):F2}");
                }
            }
        }
        if(!Web.On)System.IO.File.WriteAllLines(System.IO.Path.Combine(this.dir,"banks.csv"),rows);
        Check("兩側均可登岸的方向",valid>0 && after==valid && after>before,$"樣本 {valid} 舊版朝前 {before} 新版朝前 {after}");
        Destroy(boat.gameObject);
    }
    IEnumerator PartPassage()
    {
        yield return W(.6f);HUD.Close();WipeAll();P.hp=P.maxHp=1e6f;
        foreach(int fps in new[]{20,30,60,144}){
            var goal=new Vector3(71,11,38);float left=goal.magnitude/46;
            var v=Bomb.ShellVelocity(goal,left);var at=Vector3.zero;
            while(left>0){float dt=Mathf.Min(left,1f/fps);at+=Bomb.Advance(ref v,dt,true);left-=dt;}
            Check("榴彈落點 "+fps+" FPS",Vector3.Distance(at,goal)<.002f,Vector3.Distance(at,goal).ToString("F6"));
        }
        var sh=G_Site("上海");sh.owner=Fac.Nra;Game.SetWarPublic(Fac.Nra,Fac.Japan);
        var dest=G.CampaignTarget(sh);
        Check("上海不渡海追擊",dest==null || dest.isle==sh.isle && dest!=G_Site("東京"),dest==null?"無陸路":dest.name);
        var close=World.Sites.Where(s=>s!=sh && s.Capturable && s.isle==sh.isle).OrderBy(s=>Vector3.Distance(sh.Pos,s.Pos)).First();
        close.owner=Fac.Japan;dest=G.CampaignTarget(sh);
        Check("有陸路時可改攻同島",dest!=null && dest.isle==sh.isle,dest==null?"無":dest.name);
        var boat=Boat.Make(new Vector2(2500,-800),0,null);bool both=false;
        for(int x=-1980;x<3380 && !both;x+=8){
            for(int z=-1980;z<1980 && !both;z+=8){
                float shore=World.Shore(x,z);if(shore> -7 || shore< -28)continue;
                for(int i=0;i<4;i++){
                    var d=Quaternion.Euler(0,i*45,0)*Vector3.forward;var p=new Vector3(x,World.Water,z);
                    float ShoreAt(float k)=>World.Shore(x+d.x*k,z+d.z*k);
                    if(ShoreAt(50)<16 || ShoreAt(-50)<16 || !Boat.Floats(p,90+i*45))continue;
                    boat.transform.position=p;var a=boat.SpotFacing(d);var b=boat.SpotFacing(-d);
                    if(!a.HasValue || !b.HasValue || Vector3.Dot(a.Value-p,d)<12 || Vector3.Dot(b.Value-p,d)>-12)continue;
                    if(Mathf.Abs((a.Value-p).magnitude-(b.Value-p).magnitude)<3)continue;
                    both=true;Check("同船位可面向遠近兩岸登陸",true,$"{p} {a.Value} {b.Value}");break;
                }
            }
        }
        if(!both)Check("找到狹水道",false);
        var dock=World.Sites.First(s=>s.dock.HasValue);var end=dock.PierAt(39);
        boat.transform.position=new Vector3(end.x,World.Water,end.y);
        var landing=boat.SpotFacing(Vector3.right);
        Check("靠泊時保留碼頭優先",landing.HasValue && Vector3.Distance(landing.Value,boat.transform.position)<3);
        Destroy(boat.gameObject);
        Vector3 slope=Vector3.zero;float grade=0;
        for(int x=-1100;x<900 && grade<.71f;x+=13)
        for(int z=-900;z<1000 && grade<.71f;z+=13){
            var p=World.At(x,z);if(p.y<10 || !World.OnNav(p,1,out var q))continue;
            float g=(World.Ground(q+Vector3.forward*1.1f)-World.Ground(q-Vector3.forward*1.1f))/2.2f;
            if(g>grade && g<.85f && Mathf.Abs(q.y-p.y)<.5f){grade=g;slope=q;}
        }
        P.Teleport(slope);var horse=Horse.Make(slope,0,true);P.Ride(horse);P.TestLook(0,6);
        yield return W(1.4f);yield return new WaitForEndOfFrame();
        var body=P.transform.Find("Body");
        Check("陡坡騎手貼合坐鞍",grade>.48f && horse.Grounded && body && Vector3.Distance(body.position,horse.Seat)<.02f && Quaternion.Angle(horse.SaddleRotation,body.rotation)<6,$"{slope} 坡度 {Mathf.Atan(grade)*Mathf.Rad2Deg:0} 接地 {horse.Grounded}");
        yield return Shot("passage_horse");
        P.TestLook(90,5);yield return W(.55f);yield return Shot("passage_side");
    }
    IEnumerator PartAudit()
    {
        yield return W(.7f);HUD.Close();WipeAll();P.hp=P.maxHp=1e6f;
        P.Teleport(Wild());P.slots[3]=Weapon.Rifle;P.SetSlot(3);P.ammo[3]=1;P.reserve[3]=2;
        yield return W(1);HUD.Close();yield return Tap(KeyCode.Mouse0);
        Check("最後一發自動裝填",P.ammo[3]==0 && P.reloadT>0);
        yield return W(P.reloadT+.35f);
        Check("只補剩餘備彈",P.ammo[3]==2 && P.reserve[3]==0);
        var a=G_Site("北京");var b=G_Site("天津");var c=G_Site("濟南");
        foreach(var city in new[]{a,b,c}){G.Capture(city,Fac.Player);HUD.Close();city.def[0]=0;city.building=-1;}

        G.Mark();G.money=1000;int meds=P.meds,rifle=P.reserve[2],pistol=P.reserve[3];
        Check("拒絕無效份數",!HUD.AddSupply(G,0,"0") && !HUD.AddSupply(G,1,"-1") && !HUD.AddSupply(G,2,"1000"));
        HUD.AddSupply(G,0,"3");HUD.AddSupply(G,1,"4");HUD.AddSupply(G,2,"5");
        Check("藥品彈藥合併結帳",G.Taking==191 && G.Settle() && G.money==809 && P.meds==meds+5 && P.reserve[2]==rifle+60 && P.reserve[3]==pistol+160);
        var sampleCities=World.Sites.Where(s=>s==a || s==b || s==c).ToList();var alert=sampleCities.Last();
        G.threats.Clear();G.threats.Add(new Game.Threat{site=alert});G.WorksMenu();
        Check("遇襲城市在工事清單最前",HUD.Find(alert.name)==1);HUD.Close();
        foreach(var place in sampleCities)place.stash.Add(new int[6]);
        Check("遇襲城市在守軍清單最前",HUD.GuardOrder(G).First()==alert);
        foreach(var place in sampleCities)place.stash.RemoveAt(place.stash.Count-1);G.threats.Clear();
        G.money=5000;G.Lay(World.Sites.IndexOf(a),World.Sites.IndexOf(b));G.day+=3;
        P.Teleport(a.Pos+new Vector3(8,0,-8));yield return W(1);G.RailMenu();
        Check("修路優先於搭車",HUD.Find("修鐵路")==0 && HUD.Find("搭火車")>0);
        yield return W(.3f);yield return Shot("audit_rail");HUD.Close();
        c.building=1;c.buildLeft=2;G.money=1599;G.WorksMenu();Pick("批量修建工事");
        int k=HUD.Find("加固城牆　2 座　共 1600 大洋");Check("排除施工中的城市並顯示總價",k>=0);
        if(k>=0)HUD.Choose(k);
        Check("錢不足不扣款不動工",G.money==1599 && a.building<0 && b.building<0);
        HUD.Close();G.money=1600;G.WorksMenu();Pick("批量修建工事");Pick("加固城牆");
        Check("兩城同時動工",G.money==0 && a.building==0 && b.building==0 && c.building==1);
        HUD.Close();var h=G.Heroes.First(x=>!x.mounted);G.JoinHero(h);
        var n=G.Recruit(Fac.Zhi);G.Assign(h,Game.KeyOf(n.unit),1);G.Station(h,b);
        yield return W(.5f);HUD.OpenParty();yield return W(.4f);
        Check("只剩鎮守將領",!G.Units.Any() && h.guard==b && h.squad.Count==1);
        yield return Shot("audit_party");HUD.Close();HUD.OpenMap(2);yield return W(.3f);yield return Shot("audit_map");HUD.Close();
    }
    IEnumerator PartBelt()
    {
        yield return W(.7f);HUD.Close();WipeAll();P.hp=P.maxHp=1e6f;
        Check("各派首領和將領名冊",Factions.Nations.All(n=>n.ruler.Length>0 && n.lords.Length>=2));
        var b=Bunker.All.First(x=>x && !x.Broken);
        P.Place(b.transform.position);P.TestLook(b.transform.eulerAngles.y,0);
        yield return W(.4f);HUD.Close();
        Check("射口可操作",P.GunPrompt());P.TestUse();
        var weapon=P.w;var ammo=P.ammo.ToArray();var reserve=P.reserve.ToArray();
        float until=Time.time+24;
        while(b.belt>0 && Time.time<until){P.FixedGun(true);yield return null;}
        Check("連射耗盡150發",b.belt==0,$"餘 {b.belt}");
        yield return W(2);P.FixedGun(true);Check("裝填期間無法開火",b.belt==0);
        yield return W(1);P.FixedGun(true);
        Check("換帶後可再開火",b.belt==149);
        Check("保留隨身武器彈藥",P.w==weapon && ammo.SequenceEqual(P.ammo) && reserve.SequenceEqual(P.reserve));
        P.Place(b.Door);P.FixedGun(true);Check("出門不能繼續開火",!P.AtPort(b)&&b.belt==149);
    }
    IEnumerator PartPortraits()
    {
        yield return W(.6f);HUD.Close();WipeAll();P.maxHp=P.hp=1e6f;
        var w=Wild();World.Hour=15.6f;P.Teleport(w);P.TestLook(180,0);yield return W(2);
        HUD.Close(); P.enabled=false;var hud=FindFirstObjectByType<HUD>();if(hud)hud.enabled=false;
        var cam=Camera.main;
        Vector3 At(float x,float z){var q=w+new Vector3(x,0,z);q.y=World.Ground(q);return q;}
        IEnumerator Frame(string title,Vector3 at,float x,float z,float h,float focus,float fov){
            cam.transform.position=at+new Vector3(x,h,z);cam.transform.LookAt(at+Vector3.up*focus);cam.fieldOfView=fov;
            yield return W(.65f);yield return Shot(title);
        }
        var body=P.transform.Find("Body");var front=body?body.forward:Vector3.back;
        yield return Frame("player_front",P.transform.position,front.x*3+.45f,front.z*3,1.25f,.96f,40);
        yield return Frame("player_detail",P.transform.position,front.x*1.8f-.3f,front.z*1.8f,1.55f,1.41f,35);
        foreach(var r in P.GetComponentsInChildren<Renderer>())r.enabled=false;
        var one=Trooper.Spawn(At(0,6),200);one.Freeze("Idle",.3f);
        yield return Frame("soldier_front",At(0,6),-.7f,-2.8f,1.35f,.95f,42);
        yield return Frame("soldier_pack",At(0,6),1.4f,2.15f,1.6f,1.24f,33);
        yield return Frame("soldier_head",At(0,6),-.35f,-1.25f,1.62f,1.51f,34);Destroy(one.gameObject);
        for(int i=0;i<3;i++){
            string key=new[]{"CivGent","CivWoman","CivMan"}[i];
            Random.InitState(781+i);if(!Folk.Fits(key))continue;
            for(int j=0;j<32;j++){
                var t=Trooper.Spawn(At((i-1)*1.14f,6),180+(i-1)*12,-3,Fac.Civil);Folk.On(t,key);
                if(j<31 && !t.GetComponentsInChildren<MeshFilter>().Any(f=>f.name=="TravelKit")){Destroy(t.gameObject);continue;}
                t.ShowRifle(false);t.Freeze("Idle1",.27f+i*.14f);break;
            }
        }
        yield return Frame("folk_front",At(0,6),0,-3.3f,1.3f,.96f,37);
        int frames=Time.frameCount;float start=Time.realtimeSinceStartup;
        while(Time.realtimeSinceStartup-start<4)yield return null;
        Check("近景平民",FindObjectsOfType<Folk>().Length>=3,$"{(Time.frameCount-frames)/(Time.realtimeSinceStartup-start):0.0} fps");
        yield return Frame("folk_back",At(0,6),.1f,3.1f,1.45f,1.03f,38);
        yield return Frame("folk_detail",At(0,6),-.25f,-2.05f,1.48f,1.32f,35);
    }
    IEnumerator PartLordRoom(bool host)
    {
        yield return W(1);HUD.Close();WipeAll();P.hp=P.maxHp=200;
        float t=Time.realtimeSinceStartup;
        if(host){
            P.Teleport(Wild());Coop.Open();
            while(!Coop.AnyFriend && Time.realtimeSinceStartup-t<95)yield return null;
            var n=Coop.AnyFriend;Check("朋友連線",n);if(!n)yield break;
            Check("預設合作",!Game.Hostile(P,n));Coop.PickHouse(1);
            while(!Game.Hostile(P,n) && Time.realtimeSinceStartup-t<105)yield return null;
            Check("雙方參戰",Game.Hostile(P,n));yield return W(1);
            n.Damage(25,P,n.Chest,Vector3.forward);
            yield return W(4);Check("房主受傷",P.hp<200);
            P.hp=P.maxHp=1e6f;P.Teleport(Coop.PostPosition);yield return W(14);
            Check("房主守點得分",Coop.RoomScore(1)==1);
            Coop.PickHouse(0);Check("退出後休戰",!Game.Hostile(P,n));yield return W(4);Coop.Stop();
        }else{
            while(!Coop.Guest && Time.realtimeSinceStartup-t<95){Coop.Join("127.0.0.1");yield return W(1);}
            yield return W(1);HUD.Close();P.hp=P.maxHp=200;Coop.PickHouse(2);yield return W(2);
            var n=Coop.Puppets.FirstOrDefault(x=>x.netHost);
            Check("選擇不同軍閥",Coop.House==2 && n && Game.Hostile(P,n));
            if(n)n.Damage(25,P,n.Chest,Vector3.forward);
            yield return W(1);Check("朋友受傷",P.hp<200);yield return W(16);
            Check("朋友分數同步",Coop.RoomScore(1)==1);yield return W(1.6f);
            Check("休戰同步",n && !Game.Hostile(P,n));Coop.Leave("測試結束");
        }
    }

    IEnumerator PartTropic()
    {
        yield return W(.6f); HUD.Close(); WipeAll(); P.maxHp=P.hp=1e6f;
        G.day=(30-Chronicle.Start)*12+10;
        World.Hour=15; var cam=Camera.main;
        var hud=FindFirstObjectByType<HUD>(); if(hud)hud.enabled=false;
        for(int i=0;i<2;i++)
        {
            var p=World.Pacific[i];var center=World.At(p.x,p.z-18);
            P.enabled=true;P.Teleport(center);G.PacificTick();yield return W(.8f);P.enabled=false;
            var at=World.At(p.x-25,p.z-18);
            string building=i==0?"呂宋竹屋":"北婆羅洲長屋";
            Check(building+" 數量",FindObjectsOfType<MeshCollider>().Count(x=>x.name==building)==(i==0?6:2));
            var col=FindObjectsOfType<MeshCollider>().First(x=>x.name==building && x.transform.position.x<p.x);
            int hits=0;
            for(int j=-36;j<=36;j++){
                var local=i==0?new Vector3(j*.10f,10,0):new Vector3(0,10,j*.10f);
                if(col.Raycast(new Ray(col.transform.TransformPoint(local),Vector3.down),out var roof,10) && roof.point.y-col.transform.position.y>(i==0?3.5f:4.45f) && roof.normal.y>.6f)hits++;
                else log.Add($"DIAG {building} x{j} 高 {roof.point.y-col.transform.position.y:F3} 法線 {roof.normal.y:F3}");
            }
            Check(building+" 屋頂連續",hits==73,$"{hits}/73");
            cam.transform.position=at+new Vector3(13,3.2f,-6);
            cam.transform.LookAt(at+Vector3.up*2.4f);cam.fieldOfView=46;
            yield return W(.6f);yield return Shot("island"+i);
            int frames=0;float start=Time.realtimeSinceStartup;
            while(Time.realtimeSinceStartup-start<3){frames++;yield return null;}
            float fps=frames/(Time.realtimeSinceStartup-start);
            Check(World.PacificNames[i]+" 聚落",fps>(Web.Phone?20:30),$"{fps:F1} FPS");
            if(i==1){
                cam.transform.position=at+new Vector3(18,6,-18);cam.transform.LookAt(at+Vector3.up*2);cam.fieldOfView=54;
                yield return W(.4f);yield return Shot("borneo_wide");
            }
            if(i==0){
                var us=Actor.All.OfType<Npc>().Where(n=>n&&n.ocean==1&&!n.dead).ToArray();
                Check("呂宋戰前美軍駐防",us.Length>0 && us.Any(n=>n.title=="美軍"),$"{us.Length} 人");
                Check("呂宋全隊獨立制服",us.Length>0 && us.All(n=>n.Suit && n.Suit.PacificKit));
                var man=us.First(n=>n.Suit);
                man.enabled=false;man.Suit.transform.rotation=Quaternion.Euler(0,180,0);man.Suit.Freeze("Idle",.3f);
                var b=man.Suit.transform.position;
                cam.transform.position=b+new Vector3(-.55f,1.52f,-2.3f);cam.transform.LookAt(b+Vector3.up*1.24f);cam.fieldOfView=36;
                yield return W(.6f);yield return Shot("luzon_guard");
            }
        }
    }
    IEnumerator PartIsland()
    {
        yield return W(.6f); HUD.Close(); WipeAll(); P.hp=P.maxHp=1e6f; G.day=1;
        for(int i=0;i<3;i++){
            var p=World.Pacific[i]; string name=World.PacificNames[i]; P.hp=P.maxHp=1e6f;
            P.Teleport(World.At(p.x,p.z-13)); G.PacificTick(); yield return W(.6f);
            var guards=Actor.All.OfType<Npc>().Where(n=>n && n.ocean>0 && !n.dead).ToArray();
            Check(name+" 駐軍",guards.Length>0 && guards.All(n=>n.ocean==(i==2?2:1)),guards.Length+" 人");
            Check(name+" 不能偷占",P.prompt?.Contains("占領")!=true);
            foreach(var n in guards)n.Damage(100000,P,n.Chest,Vector3.forward);
            G.PacificTick(); yield return W(.4f);
            Check(name+" 清場",guards.All(n=>!n || n.dead));
            if(i==1){
                G.Save();G.Load();HUD.Close();yield return W(.6f);
                // 讀檔會清空活動戰區，等每秒的 PacificTick 自行載入，最多兩秒。
                float until=Time.time+2f;
                while(P.prompt?.Contains("占領")!=true && Time.time<until)yield return null;
                Check("清場待占領可讀回",G.pacificState[5]==4);
            }
            Check(name+" 互動",P.prompt?.Contains("占領")==true,$"{P.prompt} hp={P.hp} dead={P.dead} pos={P.transform.position} ui={HUD.Modal} state={G.pacificState[i*4+1]} claim={G.CanClaimIsland()}");
            if(P.prompt?.Contains("占領")==true)P.TestUse();
            Check(name+" 歸屬",G.pacificState[i*4+1]==3);
            Check(name+" 地圖勢力",G.IslandLabel(i,out _)==Factions.Name[0]);
        }
        G.Save(); G.Load(); HUD.Close(); yield return W(.4f);
        Check("讀檔保留三島",Enumerable.Range(0,3).All(i=>G.pacificState[i*4+1]==3));
        G.day=(34-Chronicle.Start)*12+6;
        G.PacificTick(); yield return W(.4f);
        Check("已占領島嶼不重生敵軍",G.pacificState[9]==3 && G.ShipsSeen==0 && !Actor.All.OfType<Npc>().Any(n=>n && n.ocean>0 && !n.dead));
    }

    IEnumerator PartOcean()
    {
        yield return W(.6f); HUD.Close(); WipeAll(); P.maxHp=P.hp=1e6f;
        G.day=(34-Chronicle.Start)*12+6;
        for(int i=0;i<3;i++)
        {
            var p=World.Pacific[i];var at=World.At(p.x,p.z);
            Check(World.PacificNames[i]+" 海島導航", World.Isle(p.x,p.z)>6 && World.OnNav(at,6,out _));
            P.Teleport(World.At(p.x,p.z-13)); P.TestLook(0,6); G.PacificTick();
            yield return W(1);
            var troops=Actor.All.OfType<Npc>().Where(n=>n && n.ocean>0 && !n.dead).ToList();
            Check("海島制服隔離"+i,troops.All(n=>n.Suit && n.Suit.PacificKit==(n.ocean==1 && i!=1)));
            Check("登陸守軍交戰"+i,troops.Any(a=>a.ocean==1 && troops.Any(b=>b.ocean==2 && Game.Hostile(a,b))));
            Check("軍艦在海上"+i,FindObjectsOfType<OceanHull>().Count(t=>World.Sea(t.transform.position.x,t.transform.position.z))==2);
            yield return Shot("ocean"+i);
            float z=p.z;while(z<p.z+250 && World.Shore(p.x,z)>-15)z+=2;
            var vessel=Boat.Make(new Vector2(p.x,z),180,null);
            Check("小船可登陸"+i,vessel.Landing.HasValue);Destroy(vessel.gameObject);
        }
        yield return W(6); Check("艦砲傷害",G.pacificState[10]+G.pacificState[11]<200);
        int hp=G.pacificState[10]+G.pacificState[11];G.Save(); G.pacificState[11]=999;G.Load();HUD.Close();
        Check("讀回艦隊耐久",G.pacificState[10]+G.pacificState[11]==hp);
        Check("開戰與停戰",Game.PacificPhase(1,0)==0 && Game.PacificPhase((30-Chronicle.Start)*12+12,0)==1 && Game.PacificPhase((34-Chronicle.Start)*12+9,2)==0);
    }

    IEnumerator PartFieldRecord()
    {
        yield return W(.6f); HUD.Close(); WipeAll();
        P.Teleport(Wild()); yield return W(1);
        int cap=G.PartyMax; G.service=12;
        Check("軍階增加帶兵上限", G.PartyMax>=cap && G.GradeIndex==2);
        P.bag.Add(14); G.Save(); G.service=0; G.Load(); yield return W(1); HUD.Close();
        Check("讀回戰功與傳奇圖鑑",G.service==12 && G.Found(14));
        G.Arsenal(); yield return W(.2f); yield return Shot("field_book"); HUD.Close();
        yield return W(.5f);
        float stamina=P.stamina;
        bool roll=P.BeginRoll(Vector3.right);
        Check("翻滾消耗體力",roll && P.Rolling && P.stamina<stamina);
        yield return W(.7f); Check("翻滾結束與冷卻",!P.Rolling && !P.BeginRoll(Vector3.left));
        var fort=Bunker.All.FirstOrDefault(b=>b && !b.Broken);
        if(fort) {
            P.Place(fort.transform.position);
            Check("碉堡內可用機槍",P.AtPort(fort) && fort.belt==150);
            P.Place(fort.Door); Check("門外不能使用機槍",!P.AtPort(fort));
        }
        int today=G.day;
        G.day=(35-Chronicle.Start)*12+1;
        float power=Chronicle.Era(Fac.Japan);
        Check("日軍在大陸削弱兩成，本島不變", Mathf.Approximately(Game.LocalStrength(Fac.Japan,G_Site("北京").Pos),power*.8f) && Mathf.Approximately(Game.LocalStrength(Fac.Japan,G_Site("東京").Pos),power));
        G.day=today;
        G.Fate(3); yield return W(2.4f); yield return Shot("field_ending"); HUD.Close();
    }

    IEnumerator PartArchive()
    {
        yield return W(.6f); HUD.Close(); WipeAll();
        G.slot=4; string file=Game.SlotPath(4);
        if(!Path.GetFileName(file).StartsWith("test_archive_")) throw new InvalidOperationException("test slot only");
        P.bag.Clear(); G.money=5000;
        int rare=14, regional=20, gear=Item.GearBase+1;
        int[] ids={rare,regional,gear};
        G.stock.Clear(); G.stock.Add(new Game.Goods{item=regional,price=10});G.Mark();
        Check("交易取消前未登錄", G.TakeWare(0) && !G.Found(regional)); G.CallOff(false);
        Check("取消交易不解鎖",!G.Found(regional)&&!P.bag.Contains(regional));
        Check("結帳立即登錄地方武器",G.TakeWare(0)&&G.Settle()&&G.Found(regional));
        Check("拾取傳奇武器與裝備立即登錄",P.PickUp(Weapon.All[rare])&&P.PickUpGear(1)&&G.Found(rare)&&G.Found(gear));
        for(int k=0;k<3;k++){
            G.Arsenal(k); Check("圖鑑顯示已取得 "+Item.Name(ids[k]),HUD.Find("已取得　"+Item.Name(ids[k]))>=0,HUD.LastTitle);
            yield return W(.2f); yield return Shot("archive_"+k);HUD.Close();
        }
        int sold=21; P.bag.Add(sold);G.Arsenal(1);HUD.Close();G.Mark();
        int cash=G.money;bool done=G.GiveWare(2,P.bag.IndexOf(sold))&&G.Settle();
        Check("出售背包武器",done && !P.bag.Contains(sold)&&G.money>cash);
        P.bag.Add(15);G.Save(); string saved=File.ReadAllText(file);
        G.Load(4);yield return W(.5f);HUD.Close();
        Check("已售武器讀檔保留圖鑑",G.Found(sold)&&!P.bag.Contains(sold)&&ids.All(G.Found));
        string old=System.Text.RegularExpressions.Regex.Replace(saved,"\\\"discoveries\\\":\\[[^\\]]*\\],","");
        Check("模擬舊版缺少圖鑑欄位",old!=saved&&!old.Contains("\"discoveries\""));
        File.WriteAllText(file,old);G.Load(4);HUD.Close();G.Arsenal();
        Check("舊檔由背包回填且不沿用上一份紀錄",G.Found(15)&&!G.Found(sold)&&HUD.Find("已取得　"+Item.Name(15))>=0);
        HUD.Close();G.Save();G.Load(4);Check("回填後再次存讀",G.Found(15)&&!G.Found(sold));
        G.NewGame(5);HUD.FaceDone();HUD.Close();yield return W(.5f);
        Check("新局與舊局互相獨立",!G.Found(15)&&!G.Found(rare)&&!G.Found(sold));
    }

    IEnumerator PartFrontier()
    {
        yield return W(.6f);HUD.Close(); WipeAll();
        var bj=G_Site("北京"); var tokyo=G_Site("東京");
        G.day=(35-Chronicle.Start)*12;
        float Ratio(Site s)=>Game.LocalStrength(Fac.Japan,s.Pos)/Chronicle.Era(Fac.Japan);
        Check("民國34年12月尚未減弱",Chronicle.Year(G.day)==34 && Mathf.Approximately(Ratio(bj),1));
        G.day++;
        foreach(var s in World.Sites.Where(t=>new[]{"北京","上海","南京","廣州","哈爾濱","瀋陽","烏魯木齊","東京","大阪","京都","首爾","漢城","京城","平壤","釜山","馬尼拉"}.Contains(t.name))){
            bool china=new[]{"北京","上海","南京","廣州","哈爾濱","瀋陽","烏魯木齊"}.Contains(s.name);
            Check("民國35年 "+s.name,Mathf.Approximately(Ratio(s),china ? .8f : 1),$"倍率 {Ratio(s)} 座標 {s.Pos}");
        }
        var patrol=new Army{fac=Fac.Japan,pos=tokyo.Pos};
        float homeOdds=G.PatrolOdds(3,patrol); patrol.pos=bj.Pos;
        Check("巡邏遭遇戰採用同一地區倍率",Mathf.Approximately(G.PatrolOdds(3,patrol)*.8f,homeOdds),$"北京 {G.PatrolOdds(3,patrol)} 東京 {homeOdds}");
        var outside=new Vector3(1790,0,900);
        Check("大陸邊界以東不套用減益",Mathf.Approximately(Game.LocalStrength(Fac.Japan,outside),Chronicle.Era(Fac.Japan)));
        var a=G.Soldier(Fac.Japan,bj.Pos,null,true,Weapon.Rifle);var b=G.Soldier(Fac.Japan,tokyo.Pos,null,true,Weapon.Rifle);
        Check("相同日軍實兵傷害只在大陸降兩成",Mathf.Approximately(a.dmgMul,b.dmgMul*.8f),$"{a.dmgMul} / {b.dmgMul}");
        Check("其他派系不受影響",Mathf.Approximately(Game.LocalStrength(Fac.Zhi,bj.Pos),Chronicle.Era(Fac.Zhi)));
        G.day=Chronicle.All.Max(e=>e.At)+Chronicle.Span;
        int end=G.day;
        int dispatch()=>JsonUtility.FromJson<ArchiveFields>(File.ReadAllText(Game.SlotPath(4))).lastDispatch;
        G.slot=4;G.Save();Check("史實結束前未出隨機調令",dispatch()==0);
        foreach(var s in World.Sites.Where(s=>s.Capturable&&!s.live))s.troops=7;
        var counts=World.Sites.Select(s=>s.troops).ToArray();G.SimMonth();G.Save();
        Check("史實結束後出現守軍事件",dispatch()==end+1&&World.Sites.Where((s,i)=>s.troops!=counts[i]).Any(),$"日 {G.day} 調令 {dispatch()}");
        G.Load(4);HUD.Close();G.SimMonth();G.SimMonth();G.Save();
        Check("讀檔後兩個月不重發",dispatch()==end+1);G.SimMonth();G.Save();
        Check("第三個月恢復調令",dispatch()==end+4);
        foreach(var army in G.armies){army.n=0;army.wait=9999;}
        // 讀檔後 120 個軍隊更新步內，非原主不能直接擴張。照常推演到可攻佔為止。
        for(int i=0;i<120;i++)G.SimTick();
        var force=G.armies.FirstOrDefault(x=>x.fac==Fac.Zhi&&!x.live);
        if(force==null){Check("直系仍有可調派部隊",false);yield break;}
        var target=World.Sites.FirstOrDefault(s=>s.Capturable&&!s.live&&s.owner!=Fac.Zhi&&s.owner!=Fac.Player&&s.owner<Fac.Japan&&Vector3.Distance(P.transform.position,s.Pos)>400&&G.MayTake(s,Fac.Zhi));
        if(target==null){Check("冷卻後可選攻佔目標",false);yield break;}
        var owner=target.owner;Game.SetWarPublic(Fac.Zhi,owner);
        force.target=target;force.pos=target.Pos;force.n=60;force.wait=0;force.duel=-99;target.troops=1;target.nextSpawn=99;
        for(int i=0;i<80&&target.owner==owner;i++)G.SimTick();
        Check("史實結束後軍閥仍能攻佔",target.owner==Fac.Zhi,$"{target.name} {owner} → {target.owner}");
    }
    [Serializable] class ArchiveFields { public int lastDispatch=-1; }

    IEnumerator PartLamps()
    {
        yield return W(.5f); HUD.Close(); P.maxHp=P.hp=1e6f; World.Hour=21;
        var town=G_Site("北京");
        Showers.Force=true;
        var gate=town.Pos+Vector3.forward*town.half;
        P.Teleport(gate+Vector3.forward*11);P.TestLook(180,7);
        yield return W(3);
        foreach (var angle in new[]{0,1}){
            if(angle==1){
                P.Teleport(gate+new Vector3(4,0,7));P.TestLook(205,11);
                yield return W(1);
            }
            Time.timeScale=0;
            foreach (bool on in new[]{false,true}){
                Showers.Mirrors=on;yield return null;yield return null;
                yield return Shot("gate"+angle+(on?"_on":"_off"));
            }
            Time.timeScale=1;
        }
        Check("雨夜北京北門取景",Vector3.Distance(P.transform.position,gate)<15 && World.Hour>20);
        Showers.Force=false;
    }
    IEnumerator PartSpray()
    {
        yield return W(.6f); HUD.Close(); P.hp=P.maxHp=1e6f;
        P.Teleport(A(70,3)); P.TestLook(90,14); World.Hour=21;
        var car=Vehicle.Make("Car",A(75,-1.7f),270,false);
        yield return W(1);
        Check("晴天無雨滴", Showers.drops==0);
        Showers.Force=true; yield return W(2.5f);
        Check("雨滴落地且靜止無腳步水花",Showers.drops>0 && Showers.steps==0,$"雨滴 {Showers.drops} 腳步 {Showers.steps}");
        foreach(bool mirror in new[]{false,true,false,true}){
            Showers.Mirrors=mirror; yield return W(.4f);
            float start=Time.realtimeSinceStartup; int frames=0;
            while(Time.realtimeSinceStartup-start<2){frames++;yield return null;}
            float fps=frames/(Time.realtimeSinceStartup-start);
            Check("雨夜反射"+(mirror?"開":"關"),fps>30,$"{fps:F1} fps");
        }
        Time.timeScale=0;
        foreach(bool mirror in new[]{false,true}){
            Showers.Mirrors=mirror; yield return null; yield return null;
            yield return Shot(mirror?"reflect_on":"reflect_off");
        }
        Time.timeScale=1;
        P.testWalk=true; yield return W(1);yield return Shot("s_foot");P.testWalk=false;
        Check("步行濺水",Showers.steps>0,$"{Showers.steps} 次");
        var h=Horse.Make(A(74,5),90,false); P.Ride(h);P.testRide=true;yield return W(1.7f);
        yield return Shot("s_horse");P.testRide=false;
        Check("馬蹄濺水",Showers.hooves>0,$"{Showers.hooves} 次");P.Dismount(false);
        P.Teleport(car.transform.position+Vector3.right*2);yield return W(.3f);
        car.transform.rotation=Quaternion.Euler(0,90,0);
        P.EnterVehicle(car);car.enabled=true;drive=car;yield return W(1.6f);
        yield return Shot("s_car");Check("行車濺水",Showers.tires>0,$"{Showers.tires} 次");
        car.rb.position+=Vector3.up*6; car.rb.angularVelocity=Vector3.zero;
        car.rb.rotation=Quaternion.Euler(0,90,0); car.rb.linearVelocity=Vector3.right*7;
        yield return W(.45f);
        Check("車輪離地不濺水",Showers.airborne==0 && car.Speed>1.5f,$"高空誤觸 {Showers.airborne} 速度 {car.Speed:F1}");
        drive=null;Showers.Force=false;
    }
    IEnumerator PartRain()
    {
        yield return W(.5f); HUD.Close(); World.Hour = 17; P.maxHp = P.hp = 1e6f;
        var town = G_Site("北京");
        P.Teleport(town.Pos + new Vector3(4,0,20)); P.TestLook(200,10);
        yield return W(3);
        float dry = 0;
        foreach (bool active in new[] { false,true })
        {
            Showers.Force = active;
            yield return W(2.6f); HUD.Close(); P.TestLook(200,10);
            int frames = 0; float start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < 3) { frames++; yield return null; }
            float fps = frames/(Time.realtimeSinceStartup-start);
            if (!active) dry = fps;
            Check(active ? "雨天" : "晴天", fps >= (Web.Phone ? 20 : 30), $"{fps:0.0} fps，晴天 {dry:0.0}，記憶體 {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576} MB");
            yield return Shot(active ? "rain_wet" : "rain_dry");
        }
        World.Hour = 21; Showers.Force = true; yield return W(2); yield return Shot("rain_night");
        Showers.Force = false;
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
    public static int Straight(out int at)
    {
        int bk = 0; at = 0; float best = 1e9f;
        for (int k = 0; k < ChinaData.Highways; k++)
        {
            var r = Vehicle.Route(k); for (int i = 1; i + 6 < r.Length / 2 - 4; i++) { float s = 0; for (int j = 1; j < 6; j++) s += Vector2.Angle(r[i + j] - r[i + j - 1], r[i + j + 1] - r[i + j]) + Mathf.Abs(World.H(r[i + j].x, r[i + j].y) - World.H(r[i].x, r[i].y)) * 2; if (World.RiverDist(r[i + 3].x, r[i + 3].y) < 60) s += 99; if (s < best) { best = s; bk = k; at = i; } }
        }
        return bk;
    }

    /// <summary>不在預設清單：跑久了的世界裡再測一次行人。</summary>
    IEnumerator PartPerf()      // 找出哪一項最吃效能：每次只關掉一樣，量每一格花多少毫秒
    {
        yield return W(.5f); HUD.Close(); P.maxHp = P.hp = 1e6f; World.Hour = 9; var cam = Camera.main; var gs = FindFirstObjectByType<GrassField>();
        IEnumerator Meter(string n) { yield return W(.7f); var l = new List<float>(); float t = 0; while (t < 2.2f) { yield return null; float d = Time.unscaledDeltaTime; l.Add(d); t += d; } l.Sort(); Debug.Log($"PERF {n}  平均 {t / l.Count * 1000:0.0} ms  最慢百分之五 {l[(int)(l.Count * .95f)] * 1000:0.0} ms  最慢一格 {l[l.Count - 1] * 1000:0} ms  {l.Count / t:0} fps  {Screen.width}x{Screen.height} {Actor.All.Count} 人"); }
        IEnumerator Scene(string n)
        {
            for (int k = 0; k < 3; k++) { Web.Force(k); yield return Meter(n + new[] { " 精細", " 標準", " 流暢" }[k]); }
            Web.Force(1); QualitySettings.shadows = ShadowQuality.Disable; yield return Meter(n + " 標準但關光影"); Web.Force(1);
        }
        var town = World.Sites[0]; P.Teleport(town.Pos + new Vector3(18, 0, -18)); G.Load(town, true); while (town.filling) yield return null; P.TestLook(45, 4); yield return W(2.5f); HUD.Close(); yield return Scene("城裡");
        P.Teleport(Wild()); yield return W(1); G.StartBattle(Fac.Wan, Fac.Zhi, null, 2); var b = G.battle; P.Teleport(b.pos + Vector3.Cross(b.dir, Vector3.up) * 34); yield return W(5); b.muster = .1f; yield return W(5); HUD.Close(); P.TestLook(Quaternion.LookRotation(b.pos - P.transform.position).eulerAngles.y, 4); yield return Scene("會戰");
        G.battle = null; foreach (var n in Actor.All.OfType<Npc>().Where(n => n.site == null).ToArray()) Destroy(n.gameObject); var rt0 = Vehicle.Route(Straight(out int e0)); int i0 = Mathf.Max(1, e0 - 6), leg = i0; Vector3 Rd(int i) { var q = rt0[Mathf.Clamp(i, 0, rt0.Length - 1)]; return World.At(q.x, q.y); } P.Teleport(Rd(i0)); yield return W(1); var car = Vehicle.Make("Car", Rd(i0) + Vector3.up * .3f, Quaternion.LookRotation(Rd(i0 + 1) - Rd(i0)).eulerAngles.y, false); yield return W(.5f); P.EnterVehicle(car);
        IEnumerator Steer() { while (car) { var p = car.transform.position; while (leg < rt0.Length - 2 && Flat(p, Rd(leg)) < 13) leg++; var to = Rd(leg) - p; to.y = 0; P.testDrive = new Vector2(1, Mathf.Clamp(Vector3.SignedAngle(car.transform.forward, to, Vector3.up) / 22, -1, 1)); yield return null; } } var co = StartCoroutine(Steer()); yield return W(2); yield return Scene("開車"); StopCoroutine(co); P.testDrive = null;
    }
    // 美術檢查：-spots "名稱:城號:x:z:看向x:看向z:俯仰:幾點[:高度];…" 逐點拍照，沒有介面
    IEnumerator PartLook()
    {
        yield return W(.5f); HUD.Close(); P.maxHp = P.hp = 1e6f; var a = Web.Args; int i = Array.IndexOf(a, "-spots"); var cam = Camera.main; var hud = FindFirstObjectByType<HUD>(); if (hud) hud.enabled = false;
        foreach (var sp in a[i + 1].Split((char)59))
        {
            var q = sp.Split((char)58); float F(int k) => float.Parse(q[k], System.Globalization.CultureInfo.InvariantCulture); int si = (int)F(1); var c = si < 0 ? World.Fields[-1 - si] : World.Sites[si].c; float x = c.x + F(2), z = c.y + F(3), h = q.Length > 8 ? F(8) : 1.7f; World.Hour = F(7);
            P.enabled = true; P.Teleport(World.At(x, z)); yield return W(1f); P.enabled = false; foreach (var r in P.GetComponentsInChildren<Renderer>()) r.enabled = false;
            var at = World.At(x, z) + Vector3.up * h; var rot = Quaternion.Euler(F(6), Quaternion.LookRotation(World.At(c.x + F(4), c.y + F(5)) - World.At(x, z)).eulerAngles.y, 0); float t = 0, t0 = Time.realtimeSinceStartup; int n = 0;
            while (Time.realtimeSinceStartup - t0 < 2.6f) { cam.transform.SetPositionAndRotation(at, rot); yield return null; if (Time.realtimeSinceStartup - t0 > 1.4f) { t += Time.unscaledDeltaTime; n++; } }
            log.Add($"LOOK {q[0]} {n / Mathf.Max(.01f, t):0} fps"); cam.transform.SetPositionAndRotation(at, rot); yield return Shot("look_" + q[0]);
        }
        Check("拍完", true);
    }
    IEnumerator PartGait()      // 馬的步態：踩在地上的蹄子不能滑，左右腿的長度不能變；另外拍一張連續動作
    {
        HUD.Close(); World.Hour = 10; var o = Wild(); P.Teleport(o + Vector3.right * 60); yield return null; Physics.SyncTransforms(); o = World.At(o.x, o.z) + Vector3.up * 60; var body = Art.Spawn("Horse", o, 0, null).transform; var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.transform.position = o - Vector3.up * .05f; floor.transform.localScale = new Vector3(30, .1f, 60); Art.Tint(floor, new Color(.45f, .42f, .36f));
        foreach (var lg in body.GetComponentsInChildren<LODGroup>()) lg.ForceLOD(0); var rig = new HorseRig(body); var cam = new GameObject("GaitCam").AddComponent<Camera>(); cam.enabled = false; cam.fieldOfView = 20; int W = 480, H = 400; var rt = new RenderTexture(W, H, 24); cam.targetTexture = rt; cam.renderingPath = RenderingPath.Forward; string[] names = { "站", "走", "小跑", "慢跑", "狂奔", "吃草" }; float[] sp = { 0, 1.5f, 3.8f, 7.5f, 13, 0 };
        var sheet = new Texture2D(W * 8, H * 6, TextureFormat.RGB24, false); var hoof = new[] { "FL", "FR", "HL", "HR" }; const float dt = 1 / 60f;
        for (int g = 0; g < 6; g++)
        {
            rig.graze = g == 5 ? 1 : 0; for (int i = 0; i < 240; i++) { rig.Gait(sp[g], dt, o + Vector3.up * 900); if (i % 60 == 0) yield return null; }
            float slip = 0, low = 9, high = 0; int n = 0, air = 0; var last = new Vector3[4]; var on = new bool[4]; int per = g == 0 || g == 5 ? 20 : Mathf.Max(1, Mathf.RoundToInt(rig.Period / 8 / dt)); int shots = 0;
            for (int i = 0; i < Mathf.Max(per * 8, 150); i++)
            {
                rig.Gait(sp[g], dt, o + Vector3.up * 900); bool any = false; for (int k = 0; k < 4; k++) { var p = rig.Sole(k) - o; low = Mathf.Min(low, p.y); high = Mathf.Max(high, p.y); bool st = rig.Down(k); any |= st; if (st && on[k]) { float want = -sp[g] * dt; slip += Mathf.Abs(p.z - last[k].z - want); n++; } on[k] = st; last[k] = p; } if (!any) air++;
                if (i % per == 0 && shots < 8) { cam.transform.position = o + new Vector3(g == 5 ? 6.5f : 8.2f, 1.5f, g == 5 ? 6.5f : 0); cam.transform.LookAt(o + new Vector3(0, 1.05f, .15f)); yield return new WaitForEndOfFrame(); cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), shots * W, (5 - g) * H); RenderTexture.active = null; shots++; }
            }
            float ms = n > 0 ? slip / n / dt : 0; Check("馬步態：" + names[g], ms < .12f + sp[g] * .05f && low > -.05f && (g == 0 || g == 5 || high > .06f) && (g < 4 || air > 3), $"滑動 {ms:0.00} 公尺／秒 蹄高 {low:0.00}～{high:0.00} 騰空 {air}");
        }
        foreach (var r in body.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var bm = new Mesh(); r.BakeMesh(bm); var bv = bm.vertices; var bn = bm.normals; var bt = bm.tangents; var tri = bm.triangles; int bad = 0, w = 0; float tn = 0; for (int i = 0; i < tri.Length; i += 3) { var gn = Vector3.Cross(bv[tri[i + 1]] - bv[tri[i]], bv[tri[i + 2]] - bv[tri[i]]); if (Vector3.Dot(gn, bn[tri[i]]) < 0) bad++; }
            if (r.name == "Skin0") { var buv = bm.uv; var M = r.transform; int c = 0; for (int i = 0; i < bv.Length && c < 14; i += 7) { var q = M.TransformPoint(bv[i]) - o; if (buv[i].y > .79f || Mathf.Abs(q.x) > .06f || Mathf.Abs(q.z) > .3f) continue; c++; log.Add($"INFO  點 {q} 法 {bn[i].normalized} 切 {((Vector3)bt[i]).normalized} w {bt[i].w} uv {buv[i].x:0.000},{buv[i].y:0.000}"); } }
            for (int i = 0; i < bt.Length; i++) { if (bt[i].w > 0) w++; tn += Mathf.Abs(Vector3.Dot(bt[i], bn[i])); } log.Add($"INFO {r.name} 面 {tri.Length / 3} 反 {bad} 切線正 {w}/{bt.Length} 斜 {tn / Mathf.Max(1, bt.Length):0.000} 法線長 {bn.Average(q => q.magnitude):0.00} 點0 {bn[0]} {r.sharedMaterial.GetTexture("_BumpMap")}");
        }
        // 近照：四種毛色
        rig.graze = 0; var big = new RenderTexture(1200, 900, 24) { antiAliasing = 4 }; cam.targetTexture = big; var four = new Texture2D(2400, 1800, TextureFormat.RGB24, false);
        for (int i = 0; i < 4; i++)
        {
            var b2 = Art.Spawn(Horse.Coats[i], o, 0, null).transform; foreach (var lg in b2.GetComponentsInChildren<LODGroup>()) lg.ForceLOD(0); if (i == 2) Kit.Tack(b2, false); var g2 = new HorseRig(b2); body.gameObject.SetActive(false); for (int k = 0; k < 200; k++) g2.Gait(i == 1 ? 11 : i == 3 ? 1.5f : 0, dt, o + Vector3.up * 900);
            cam.fieldOfView = i == 0 ? 16 : 24; cam.transform.position = o + (i == 0 ? new Vector3(3.2f, 1.9f, 4) : i == 3 ? new Vector3(-5, 1.8f, -4) : new Vector3(5.6f, 1.6f, 3)); cam.transform.LookAt(o + (i == 0 ? new Vector3(0, 1.6f, .9f) : new Vector3(0, 1.05f, .15f))); yield return new WaitForEndOfFrame(); cam.Render(); RenderTexture.active = big; four.ReadPixels(new Rect(0, 0, 1200, 900), i % 2 * 1200, (1 - i / 2) * 900); RenderTexture.active = null; Destroy(b2.gameObject); yield return null;
        }
        four.Apply(); File.WriteAllBytes(Path.Combine(dir, "gait4.jpg"), four.EncodeToJPG(90)); body.gameObject.SetActive(true);
        sheet.Apply(); File.WriteAllBytes(Path.Combine(dir, "gait.png"), sheet.EncodeToPNG()); Destroy(cam.gameObject); Destroy(body.gameObject); Destroy(floor);
        var t0 = System.Diagnostics.Stopwatch.StartNew(); var many = Art.Spawn("Horse", o, 0, null).transform; var r2 = new HorseRig(many); for (int i = 0; i < 6000; i++) r2.Gait(8, dt, o + Vector3.up * 900); log.Add($"INFO 100 匹馬每格 {t0.Elapsed.TotalMilliseconds / 60:0.00} 毫秒"); Destroy(many.gameObject);
    }

    IEnumerator PartStable()      // 馬廄：房間價格、買馬、死後復活、吹哨、撿來的馬、野馬登記、配種、存檔
    {
        yield return W(.5f); HUD.Close(); World.Hour = 9; P.maxHp = P.hp = 1e6f; Site Near(int k) => World.Sites.Where(x => x.kind == SiteKind.Town && !Game.AtWar(Fac.Player, x.owner)).OrderBy(x => Flat(x.Pos, P.transform.position)).Skip(k).First(); var s = Near(0); var s2 = Near(1); Npc Keep() { var q = Actor.All.OfType<Npc>().FirstOrDefault(n => n.role == Role.Stable && n.site == s && !n.dead); if (q) return q; if (s.live) G.Unload(s); return Role1(s, Role.Stable); }
        var man = Keep(); P.Teleport(man.transform.position + new Vector3(3, 0, 1)); yield return W(1.3f); G.money = 20000; Check("新遊戲沒有馬廄", G.steeds.Count == 0 && G.Rooms(s).Sum() == 0);
        G.Talk(man); yield return W(.2f); yield return Shot("st_menu"); var first = G.ForSale(s)[1]; Pick("買馬"); yield return W(.2f); yield return Shot("st_buy"); int m = G.money; Pick(first.Stats); Check("沒有馬欄不能買馬", G.steeds.Count == 0 && G.money == m, HUD.LastTitle); G.StableMenu(man);
        var paid = new List<int>(); for (int i = 0; i < 3; i++) { m = G.money; Pick("買一間馬欄"); paid.Add(m - G.money); } Check("馬欄越買越貴，是平方", string.Join(",", paid) == "100,400,900", string.Join(",", paid)); Check("每座城分開算", G.RoomCost(s2, 0) == 100 && G.Rooms(s2)[0] == 0 && G.RoomCost(s, 1) == 100);
        m = G.money; Pick("買馬"); Pick(first.Stats); HUD.Close(); yield return W(1.3f); Check("買到馬，住進馬欄", G.steeds.Count == 1 && G.steeds[0] == first && first.state == Steed.Home && m - G.money == first.Value, $"{first.Title} {m - G.money}"); Check("在城裡看得到自己養的馬", first.obj);
        P.Ride(first.obj); Check("騎上去就算牽出來", first.state == Steed.Out && P.horse == first.obj && P.horse.Mine); Check("速度和體力照能力算", Mathf.Abs(P.horse.top - (11.5f + first.spd * .06f)) < .01f && Mathf.Abs(P.horse.maxHp - (120 + first.hp * 2)) < .1f, $"{P.horse.top:0.0} {P.horse.maxHp:0}");
        // 死了會回馬廄
        P.horse.bag.Add(2); P.horse.Damage(9999, null); yield return W(1.2f); Check("登記的馬死了去休養", first.state == Steed.Hurt && G.steeds.Contains(first) && !P.horse); G.Whistle(); Check("休養時叫不來", HUD.Log.Any(x => x.Contains("休養，再等"))); G.day++; yield return W(1.3f); Check("過一陣子復原", first.state == Steed.Home);
        var o = Wild(); P.Teleport(o); yield return W(1.5f); G.Whistle(); Check("離得遠要等", first.state == Steed.Home && HUD.Log.Any(x => x.Contains("趕來"))); Time.timeScale = 8; float t0 = Time.time; while (Time.time - t0 < 110 && !(first.obj && first.state == Steed.Out && Flat(first.obj.transform.position, P.transform.position) < 5)) yield return null; Time.timeScale = 1; Check("吹哨後會跑到身邊", first.obj && Flat(first.obj.transform.position, P.transform.position) < 5, $"{Time.time - t0:0} 秒"); yield return W(.4f); yield return Shot("st_come");
        first.obj.JumpTo(P.transform.position + Vector3.forward * 50); G.Whistle(); t0 = Time.time; Time.timeScale = 3; while (Time.time - t0 < 20 && Flat(first.obj.transform.position, P.transform.position) > 5) yield return null; Time.timeScale = 1; Check("在附近馬上跑過來", Flat(first.obj.transform.position, P.transform.position) <= 5, $"{Time.time - t0:0.0} 秒");
        // 戰場上撿的馬
        var found = Horse.Make(P.transform.position + Vector3.left * 3, 0, false); found.loose = true; P.Ride(found); yield return null; Check("撿來的馬可以騎，但不是自己的", P.horse == found && !found.owned && !found.Mine && found.lent); P.Teleport(man ? man.transform.position + Vector3.right * 3 : s.Pos); yield return W(2.5f); man = Keep(); found = Horse.Make(man.transform.position + Vector3.right * 4, 0, false); P.Teleport(man.transform.position + Vector3.right * 2); P.Ride(found); P.Dismount(false); yield return null; G.StableMenu(man); Check("撿來的馬不能登記", HUD.Find("登記") < 0); HUD.Close(); if (found) Destroy(found.gameObject);
        // 野馬
        P.Teleport(o); yield return W(1.5f); foreach (var n in Actor.All.OfType<Npc>().ToArray()) Destroy(n.gameObject); Horse w = null; for (int i = 0; i < 20 && !w; i++) { P.TestLook(i * 40, 5); w = G.Herd(1); } Check("野外有野馬", w && w.Wild && !w.owned, w ? w.steed.Title : ""); yield return W(.3f);
        if (w) { P.TestLook(Quaternion.LookRotation(w.transform.position - P.transform.position).eulerAngles.y, 4); yield return Shot("st_wild"); w.transform.position = P.transform.position + P.transform.forward * 4 + P.transform.right * 2; w.transform.rotation = P.transform.rotation * Quaternion.Euler(0, 75, 0); yield return null; yield return Shot("st_bare"); w.JumpTo(P.transform.position + Vector3.forward * 14); yield return W(1.2f); Check("站著不動不會嚇到野馬", !w.Spooked); float d0 = Flat(w.transform.position, P.transform.position); Game.Noise(P.transform.position); yield return W(2); Check("開槍會把野馬嚇跑", Flat(w.transform.position, P.transform.position) > d0 + 8, $"{d0:0} → {Flat(w.transform.position, P.transform.position):0}");
            w.JumpTo(P.transform.position + Vector3.right * 2.4f); yield return null; P.Ride(w); Check("騎得上野馬，還不是自己的", P.horse == w && !w.owned && w.tamed && G.steeds.Count == 1); yield return W(.3f); yield return Shot("st_tame"); P.Dismount(false); G.Load(s, true); man = Keep(); P.Teleport(man.transform.position + Vector3.right * 2); w.JumpTo(man.transform.position + Vector3.right * 5); P.Ride(w); yield return null; m = G.money; G.StableMenu(man); Pick("登記這匹野馬"); Check("在馬廄登記後變成自己的", w.owned && w.steed.id > 0 && G.steeds.Count == 2 && m - G.money == 30, $"{G.steeds.Count} 匹"); Pick("牽進馬廄"); yield return W(.1f); Check("牽進馬欄", G.steeds[1].state == Steed.Home && !P.horse); HUD.Close(); }
        // 配種
        var mare = G.Enroll(new Steed { breed = 2, hp = 70, spd = 80, sta = 60, bty = 70 }, s); G.Rooms(s)[0] = 6; var sire = G.Enroll(new Steed { breed = 1, male = true, hp = 80, spd = 60, sta = 70, bty = 60, name = 3 }, s); Check("沒有配種房不能配種", G.Pair(mare, sire, s) != null); G.StableMenu(man); Pick("買一間配種房"); Check("沒有產駒房也不行", G.Pair(mare, sire, s) != null); Pick("買一間產駒房"); Check("兩匹公馬不能配種", G.Pair(sire, sire, s) != null);
        int before = G.steeds.Count; Pick("配種"); Pick(mare.Title); yield return W(.2f); yield return Shot("st_mate"); Pick(sire.Title); Check("公母馬進配種房", mare.state == Steed.Mating && sire.state == Steed.Mating && G.InUse(s, 1) == 1 && G.steeds.Count == before + 1, $"{mare.state} {sire.state}"); HUD.Close(); G.day++; yield return W(1.3f); Check("公馬回來、母馬懷孕", sire.state == Steed.Home && mare.state == Steed.Carrying);
        G.Save(); G.money = 1; G.Load(); yield return W(1.5f); mare = G.steeds.First(x => x.hp == 70 && x.spd == 80); sire = G.steeds.First(x => x.id == sire.id); var foal = G.steeds.Last(); Check("馬廄會存檔", G.steeds.Count == before + 1 && G.Rooms(s)[0] == 6 && G.Rooms(s)[1] == 1 && G.Rooms(s)[2] == 1 && mare.state == Steed.Carrying && foal.state == Steed.Unborn && G.money > 1, $"{G.steeds.Count} 匹");
        G.day += 2; yield return W(1.4f); Check("小馬出生在產駒房", foal.state == Steed.Foal && mare.state == Steed.Home && G.InUse(s, 2) == 1, foal.Title + " " + foal.Stats); Check("小馬的能力在父母附近", foal.spd >= 60 && foal.spd <= 95 && foal.hp >= 65 && foal.hp <= 97 && foal.mom == mare.id && foal.dad == sire.id); Keep(); yield return W(1.3f); Check("小馬不能騎", foal.obj && foal.obj.young); man = Keep(); P.Teleport(man.transform.position + new Vector3(8, 0, 3)); P.TestLook(Quaternion.LookRotation(man.transform.position - P.transform.position).eulerAngles.y, 8); yield return W(.8f); yield return Shot("st_yard");
        G.day += 2; yield return W(1.4f); Check("小馬長大搬進馬欄", foal.state == Steed.Home && G.InUse(s, 0) == G.steeds.Count && !(foal.obj && foal.obj.young), $"{G.InUse(s, 0)}"); G.StableMenu(man); Pick("我的馬"); yield return W(.2f); yield return Shot("st_mine"); HUD.Close(); float kin = 0, fresh = 0; for (int i = 0; i < 300; i++) { kin += Steed.Child(foal, sire).Mean; fresh += Steed.Child(mare, sire).Mean; } Check("近親會退化、一般會進步", fresh / 300 > (mare.Mean + sire.Mean) / 2 + 1 && kin / 300 < (foal.Mean + sire.Mean) / 2, $"{fresh / 300:0.0} {kin / 300:0.0}");
        G.Saddle(foal); Check("牽出來就騎上", P.horse && P.horse.steed == foal && foal.state == Steed.Out); G.Save(); G.Load(); yield return W(1.2f); Check("騎著存檔，讀回來還騎著同一匹", P.horse && P.horse.steed != null && P.horse.steed.id == foal.id && P.horse.steed.Stats == foal.Stats); int cnt = G.steeds.Count; m = G.money; var sell = G.steeds.First(x => x.id == foal.id); int half = sell.Value / 2; G.SellSteed(sell); Check("可以賣馬", G.steeds.Count == cnt - 1 && G.money == m + half && !P.horse, $"+{half}");
        var fast = G.steeds.OrderByDescending(x => x.spd).First(); G.Saddle(fast); G.Revive(); yield return W(1.2f); Check("被俘後登記的馬回到馬廄", G.steeds.Contains(fast) && fast.state == Steed.Home); HUD.Close(); yield return Tap(KeyCode.J); Check("按鍵吹得響", HUD.Log.Any(x => x.Contains("趕來"))); G.NewGame(3); yield return null; Check("開新遊戲會清掉馬廄", G.steeds.Count == 0 && G.Rooms(s).Sum() == 0 && Horse.All.Count(h => h && h.owned) == 1);
    }
    IEnumerator PartFeel()      // 手感：點一下就出刀、早按也算、連招、貼上去、卡刀、推開、完美格擋、蓄力
    {
        yield return W(.5f); HUD.Close(); World.Hour = 10; P.Teleport(Wild()); yield return W(1.5f); foreach (var a in Actor.All.OfType<Npc>().ToArray()) Destroy(a.gameObject); yield return null; P.maxHp = P.hp = 1e6f; P.slots[0] = Weapon.Dadao; P.SetSlot(0); P.TestLook(0, 8); yield return W(.5f);
        var at = P.transform.position; Npc Foe(float z, Fac f = Fac.Japan, float x = 0) { var n = Npc.Make(f == Fac.Civil ? "CivMan" : "Japan", f, P.transform.position + new Vector3(x, 0, z), f == Fac.Civil ? null : Weapon.Dadao); n.transform.position = P.transform.position + new Vector3(x, 0, z); n.maxHp = n.hp = 5000; n.enabled = false; return n; }
        IEnumerator Rest() { foreach (var a in Actor.All.OfType<Npc>().ToArray()) Destroy(a.gameObject); P.Teleport(at); P.TestLook(0, 8); yield return W(1.3f); }
        const KeyCode L = KeyCode.Mouse0, RB = KeyCode.Mouse1; void Press(KeyCode k, bool on) { if (Web.Phone) Input.Hold(k, on); else if (on) { Input.FakeHeld.Add(k); Input.FakeDown.Add(k); } else Input.FakeHeld.Remove(k); }      // 手機走觸控按鈕那條路
        IEnumerator Hit() { Press(L, true); yield return null; Input.FakeDown.Remove(L); Press(L, false); yield return null; }
        // 點一下
        var foe = Foe(1.6f); yield return null; float t0 = Time.time; yield return Hit(); while (foe.hp >= 5000 && Time.time - t0 < 2) yield return null; float d1 = 5000 - foe.hp; Check("點一下就出刀，很快砍到", foe.hp < 5000 && Time.time - t0 < .35f, $"{(Time.time - t0) * 1000:0} 毫秒 傷害 {d1:0}"); Check("砍到有記號和鏡頭震動", HUD.LastMark == 0 && P.Shake > .1f, $"{HUD.LastMark} {P.Shake:0.00}"); yield return Shot("feel_hit");
        // 早按、連招
        yield return Rest(); foe = Foe(1.6f); yield return null; int hits = 0, top = 0; float was = foe.hp, last = 0; t0 = Time.time; float press = -1; while (Time.time - t0 < 2.6f && hits < 3) { if (Time.time - press > .2f) { press = Time.time; yield return Hit(); } else yield return null; top = Mathf.Max(top, P.Chain); if (foe.hp < was) { hits++; last = was - foe.hp; was = foe.hp; } } Check("連點三下是連招，中間不會漏掉", hits == 3 && top == 2, $"{hits} 刀 {Time.time - t0:0.00} 秒 第三刀 {last:0}");
        // 自動貼上去；只貼敵人
        yield return Rest(); foe = Foe(3.3f); float z0 = P.transform.position.z; yield return null; yield return Hit(); yield return W(.8f); Check("差一步會自己踏上去砍到", foe.hp < 5000 && P.transform.position.z > z0 + .4f, $"往前 {P.transform.position.z - z0:0.0} 公尺 血 {foe.hp:0}");
        yield return Rest(); var civ = Foe(3.3f, Fac.Civil); z0 = P.transform.position.z; yield return null; yield return Hit(); yield return W(.8f); Check("不會自動去砍路人", civ.hp >= 5000 && P.transform.position.z < z0 + .3f, $"血 {civ.hp:0} 往前 {P.transform.position.z - z0:0.0}");
        // 推開
        yield return Rest(); foe = Foe(1.6f); yield return null; foe.enabled = true; yield return null; float far = 0; for (int i = 0; i < 6 && foe.hp >= 5000; i++) { var p0 = foe.transform.position; yield return Hit(); t0 = Time.time; while (Time.time - t0 < .8f) { if (foe.hp < 5000) far = Mathf.Max(far, Flat(p0, foe.transform.position)); yield return null; } } Check("砍中會把人推開", foe.hp < 5000 && far > .2f, $"{far:0.00} 公尺");
        // 蓄力
        yield return Rest(); foe = Foe(1.6f); yield return null; Press(L, true); yield return null; Input.FakeDown.Remove(L); yield return W(.85f); float ch = P.Charge; yield return Shot("feel_charge"); Press(L, false); yield return W(.6f); Check("壓住蓄力，砍得更重", ch >= 1 && 5000 - foe.hp > Weapon.Dadao.dmg * P.dmgMul * 1.2f, $"蓄力 {ch:0.0} 傷害 {5000 - foe.hp:0}");
        // 格擋：一直壓著是普通格擋，被砍中前才按是完美格擋
        yield return Rest(); foe = Foe(1.6f); foe.enabled = true; float hp = P.hp; HUD.Mark(0); Press(RB, true); yield return null; Input.FakeDown.Remove(RB); yield return W(.4f); hp = P.hp; t0 = Time.time; bool perfect = false; while (Time.time - t0 < 6) { perfect |= HUD.LastMark == 4; yield return null; } Check("壓著格擋：擋得住，不算完美", P.hp >= hp && !perfect, $"血少 {hp - P.hp:0}"); Press(RB, false);
        yield return Rest(); foe = Foe(1.6f); foe.enabled = true; hp = P.hp; t0 = Time.time; perfect = false; while (Time.time - t0 < 12 && !perfect) { Press(RB, false); yield return null; Press(RB, true); yield return null; Input.FakeDown.Remove(RB); float t1 = Time.time; while (Time.time - t1 < .2f && !perfect) { perfect = HUD.LastMark == 4; yield return null; } } Press(RB, false); Check("剛好擋下會把對方彈開", perfect && !foe.Attacking, $"{Time.time - t0:0.0} 秒"); yield return Shot("feel_parry");
        // 打倒、開槍
        yield return Rest(); foe = Foe(1.6f); foe.hp = 1; yield return null; yield return Hit(); yield return W(.35f); Check("打倒有紅色記號", foe.dead && HUD.LastMark == 2, $"{HUD.LastMark}"); yield return Shot("feel_kill");
        yield return Rest(); foe = Foe(9); P.SetSlot(3); P.ammo[3] = 10; yield return W(.3f); float hp0 = foe.hp; for (int i = 0; i < 6 && foe.hp >= hp0; i++) { P.TestFire(foe.Chest); yield return null; } Check("開槍打中有記號", foe.hp < hp0 && HUD.LastMark <= 1); Check("沒有卡住", !P.Attacking && Time.timeScale == 1);
    }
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
            int g0 = s.garrison.Count; foreach (var n in s.garrison.Take(4).ToList()) n.Damage(9999, P, n.Chest + Vector3.up * 3, Vector3.forward); Time.timeScale = 4; yield return new WaitForSeconds(45); Check(name + "沒攻進去就一直補兵", G.battle != null && G.battle.own && G.battle.site == s ? !s.seized && G.battle.Nb > 60 : s.fight > 0 && !s.seized && s.garrison.Count > g0 - 4, $"{g0} → 殺 4 人 → {s.garrison.Count}　會戰守軍 {G.battle?.Nb}");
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
        int mid = World.WallTop.Count / 4; var wt = World.WallTop[mid]; var wd = (World.WallTop[mid + 4] - wt).normalized; yield return See("n2_wall", World.At(wt.x - wd.z * 26, wt.z + wd.x * 26), wt + wd * 24 + Vector3.up * 3, -4); var west = World.WallTop[World.WallTop.Count - 60]; yield return See("n3_westwall", World.At(west.x + 22, west.z - 34), west, 2);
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

    void Wipe() { foreach (var n in Actor.All.OfType<Npc>().Where(n => !n.follower).ToArray()) Destroy(n.gameObject); foreach (var v in Vehicle.All.ToArray()) Destroy(v.gameObject); }
    IEnumerator Part4()      // 防禦工事、自己帶兵攻城、歷史時間線
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; HUD.Close(); float t0; var s = G_Site("居庸關"); G.Capture(s, Fac.Player); HUD.Close(); G.money = 100000; G.LordMenu(); Pick("防禦工事"); Check("領主選單有防禦工事", HUD.LastTitle == "防禦工事"); Pick("居庸關"); yield return W(.2f); yield return Shot("v1_works");
        int m0 = G.money; Pick("城外地刺"); Check("動工要花錢，也要等", G.money == m0 - Game.CostOf(Game.Spike, 0) && s.def[Game.Spike] == 0 && s.building == Game.Spike); Check("一次只能蓋一樣", !G.Construct(s, Game.Mine0)); HUD.Close(); int d0 = G.day; for (int i = 0; i < Game.TimeOf(Game.Spike, 0); i++) { World.Hour = 23.999f; yield return W(1.3f); } Check("時間到了完工", s.def[Game.Spike] == 1 && s.building < 0, $"{G.day - d0} 個月");
        s.def[Game.Mine0] = 2; s.def[Game.Barrack] = 2; s.def[Game.Gun] = 1; s.def[Game.Wall] = 0; int men = s.garrison.Count(n => n && !n.dead); World.Hour = 23.999f; yield return W(1.3f); HUD.Close(); int men2 = s.live ? s.garrison.Count(n => n && !n.dead) : s.troops; Check("兵營每月自己招守軍", men2 >= men + 3, $"{men} → {men2}");
        G.money = 777; G.Save(); s.def[Game.Mine0] = 0; s.def[Game.Barrack] = 0; P.bombs[1] = 4; G.Load(); yield return W(.5f); Check("工事會存檔", s.def[Game.Mine0] == 2 && s.def[Game.Barrack] == 2 && s.def[Game.Gun] == 1 && P.bombs[1] == 0); HUD.Close();
        // 平時踩到地雷不會炸，開戰才會
        P.maxHp = P.hp = 1e6f; P.Teleport(s.Pos + new Vector3(0, 0, 8)); if (!s.live) G.Load(s, true); while (s.filling) yield return null; foreach (var n in Actor.All.OfType<Npc>().Where(n => !n.follower && n.site != s).ToArray()) Destroy(n.gameObject); yield return null; Trap.Lay(Art.Spawn("MineMound", s.Pos + new Vector3(0, 0, 45), 0), s, Trap.Buried, Vector3.right); int bl = Trap.Blown; var foe = G.Soldier(Fac.Zhi, s.Pos + new Vector3(0, 0, 45), null); foe.transform.position = World.At(s.c.x, s.c.y + 45); foe.enabled = false; Game.SetWarPublic(Fac.Player, Fac.Zhi); G.rel[(int)Fac.Zhi] = -80; float tm = Time.time; while (Time.time - tm < .6f) { s.alert = 0; s.fight = 0; yield return null; } Check("平常踩到地雷不會炸", Trap.Blown == bl && !foe.dead); tm = Time.time; while (Time.time - tm < .6f) { s.alert = 30; yield return null; } Check("開戰時踩到地雷會炸", Trap.Blown == bl + 1 && foe.dead); s.alert = 0; if (foe) Destroy(foe.gameObject);
        // 敵人來攻：地刺、地雷、砲都擺出來
        Wipe(); yield return null; G.Load(s, true); bl = Trap.Blown; G.StartBattle(Fac.Zhi, Fac.Player, s); var b = G.battle; P.Teleport(s.Pos + b.dir * 6); t0 = Time.time; while (!b.live && Time.time - t0 < 10) yield return null; yield return W(1); HUD.Close(); Check("守城時擺出地刺和地雷", Trap.All.Count(t => t.kind == Trap.Stake) >= 5 && Trap.All.Count(t => t.kind == Trap.Buried) >= 12, $"地刺 {Trap.All.Count(t => t.kind == Trap.Stake)}、地雷 {Trap.All.Count(t => t.kind == Trap.Buried)}"); Check("反坦克砲有人操作", AtGun.All.Count == 1 && Actor.All.OfType<Npc>().Count(n => n.gun) == 2, $"{AtGun.All.Count} 門 {Actor.All.OfType<Npc>().Count(n => n.gun)} 人"); P.Teleport(s.Pos + b.dir * 60 + Vector3.Cross(b.dir, Vector3.up) * 26); P.TestLook(Quaternion.LookRotation(s.Pos + b.dir * 48 - P.transform.position).eulerAngles.y, 8); yield return W(.6f); HUD.ClearLog(); yield return Shot("v2_field"); P.Teleport(s.Pos); b.muster = 1; Time.timeScale = 5; t0 = Time.time; while (G.battle == b && Time.time - t0 < 260) yield return null; Time.timeScale = 1; Check("攻方踩到地雷", Trap.Blown > bl, $"{Trap.Blown - bl} 顆，{(G.battle != b ? "已分勝負" : $"{b.Na}:{b.Nb}")}，現屬{Factions.Name[(int)s.owner]}"); G.battle = null; HUD.Close();
        // 帶三十五人直接攻城：城門會關，打不下來
        Wipe(); yield return null; var tw = World.Sites.First(k => k.kind == SiteKind.Town && k.Size <= 1 && k.owner != Fac.Player && k.owner != Fac.Japan); var tf = tw.owner; G.rel[(int)tf] = -80; Game.SetWarPublic(Fac.Player, tf); foreach (var u in G.party.ToArray()) if (u) Destroy(u.gameObject); G.party.Clear(); P.Teleport(tw.Pos + Vector3.forward * (tw.half + 90)); if (!tw.live) G.Load(tw, true); while (tw.filling) yield return null; for (int i = 0; i < 35; i++) G.Recruit(Fac.Zhi); foreach (var u in G.party) u.JumpTo(P.transform.position + new Vector3(Random.Range(-9f, 9f), 0, Random.Range(-4f, 9f))); G.testAssault = true; P.Teleport(tw.Pos + Vector3.forward * (tw.half + 50)); foreach (var u in G.party) u.JumpTo(P.transform.position + new Vector3(Random.Range(-9f, 9f), 0, Random.Range(0f, 9f))); yield return W(5); b = G.battle; Check("帶兵逼近，守軍關上城門", b != null && b.own && b.site == tw && G.Shut, $"我方 {b?.Na} 守軍 {b?.Nb}"); HUD.Close(); yield return Shot("v3_assault");
        for (int k = 0; k < 3; k++) G.mode[k] = Game.Charge; P.Teleport(tw.Pos + Vector3.forward * (tw.half + 34)); Time.timeScale = 5; t0 = Time.time; while (G.battle == b && Time.time - t0 < 300 && G.party.Count(n => n && !n.dead) > 0) yield return null; Time.timeScale = 1; int left = G.party.Count(n => n && !n.dead); Check("三十五個新兵攻不下一座城", tw.owner == tf, $"{Time.time - t0:0} 秒，剩 {left} 人，守軍 {b.Nb}"); G.testAssault = false; HUD.Close(); for (int k = 0; k < 3; k++) G.mode[k] = Game.Follow; foreach (var u in G.party.ToArray()) if (u) Destroy(u.gameObject); G.party.Clear(); G.battle = null; Wipe(); yield return null;
    }

    IEnumerator Part8()      // 即時指揮、自動拾取、日曆快慢
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; HUD.Close(); var o = Wild(); P.Teleport(o); P.TestLook(0, 12); yield return W(.5f); HUD.OpenLive(); Check("沒有部下時叫不出指揮", !HUD.Live);
        G.skill[2] = 30; for (int i = 0; i < 40; i++) G.Recruit(Fac.Zhi, i < 6 ? 1 : 0); yield return null; int bl = 0; foreach (var n in G.party) if (!n.Mounted) n.Equip(bl++ < 14 ? Weapon.Dadao : Weapon.Rifle); foreach (var n in G.party) n.JumpTo(o + new Vector3(Random.Range(-9f, 9f), 0, -6 - Random.Range(0f, 9f))); yield return W(.4f);
        HUD.OpenLive(); HUD.PickSquad(7); yield return W(.5f); Check("F1 叫出指揮，遊戲不暫停", HUD.Live && !HUD.Modal && Time.timeScale > 0); Check("每個人都有預覽的小旗", HUD.PinCount == G.party.Count, $"{HUD.PinCount} 面，{G.party.Count} 人"); HUD.ClearLog(); yield return W(.2f); yield return Shot("x1_live");
        HUD.Order(0); yield return null; yield return null; Check("下完命令就收起來", !HUD.Live && G.order == Game.GoTo); var g0 = G.spot[0]; Time.timeScale = 4; yield return new WaitForSeconds(28); Time.timeScale = 1; Check("步兵到了插旗的地方", G.party.Where(n => n.squadId == 0).Average(n => Flat(n.transform.position, g0)) < 14, $"{G.party.Where(n => n.squadId == 0).Average(n => Flat(n.transform.position, g0)):0} 公尺"); yield return Shot("x2_formed");
        float Wd(int i) { var l = G.party.Where(n => n.squadId == i).Select(n => Vector3.Dot(n.transform.position - G.spot[i], new Vector3(G.spotDir[i].z, 0, -G.spotDir[i].x))).ToList(); return l.Max() - l.Min(); } float w0 = Wd(1); HUD.OpenLive(); HUD.PickSquad(2); HUD.Widen(6); yield return W(.3f); HUD.Order(0); Time.timeScale = 4; yield return new WaitForSeconds(20); Time.timeScale = 1; float w1 = Wd(1); Check("滾輪能把隊伍拉寬", w1 > w0 + 4, $"{w0:0} → {w1:0} 公尺"); HUD.PickSquad(2); HUD.Reform(1); G.Command(2, Game.GoTo, G.spot[1]); Time.timeScale = 4; yield return new WaitForSeconds(14); Time.timeScale = 1; Check("密集隊形比較窄", Wd(1) < w1 - 3, $"{w1:0} → {Wd(1):0}"); for (int i = 0; i < 3; i++) { G.form[i] = 0; G.width[i] = 0; }
        HUD.PickSquad(7); var foe = G.Soldier(Fac.Bandit, World.At(o.x, o.z + 120), null); foe.enabled = false; foe.maxHp = foe.hp = 1e6f; G.rel[(int)Fac.Bandit] = -80; foreach (var n in G.party) n.JumpTo(o + new Vector3(Random.Range(-9f, 9f), 0, -Random.Range(0f, 9f))); yield return W(.7f); float Far() => G.party.Average(n => Flat(n.transform.position, foe.transform.position)); float d0 = Far(); HUD.OpenLive(); HUD.Order(3); Time.timeScale = 4; yield return new WaitForSeconds(14); float d1 = Far(); Check("前進：逼近敵人", d1 < d0 - 25, $"{d0:0} → {d1:0}"); HUD.OpenLive(); HUD.Order(4); yield return new WaitForSeconds(12); float d2 = Far(); Check("後退：退開一段", d2 > d1 + 8, $"{d1:0} → {d2:0}"); HUD.OpenLive(); HUD.Order(6); yield return new WaitForSeconds(16); Check("撤退：離得更遠", Far() > d2 + 30, $"{d2:0} → {Far():0}"); HUD.OpenLive(); HUD.Order(2); Check("F1 F3 全軍衝鋒", G.order == Game.Charge); HUD.OpenLive(); HUD.Order(5); Check("F1 F6 立定", G.order == Game.Hold); HUD.OpenLive(); HUD.Order(1); Check("F1 F2 隨我來", G.order == Game.Follow); Time.timeScale = 1; HUD.OpenLive(); HUD.Order(8); yield return null; Check("F1 F9 打開棋盤", HUD.CommandOpen); HUD.Close(); Destroy(foe.gameObject); foreach (var u in G.party.ToArray()) if (u) Destroy(u.gameObject); G.party.Clear();
        // 自動拾取
        foreach (var k in Pickup.All.ToArray()) Destroy(k.gameObject); G.skill[2] = 9; G.points = 20; Check("統帥不到十級學不了", !G.LearnLoot() && !G.autoLoot && G.points == 20); G.skill[2] = 10; G.SkillMenu(); yield return W(.2f); yield return Shot("x3_skill"); Pick("自動拾取"); Check("統帥十級可以學", G.autoLoot && G.autoOn && G.points == 20 - Game.LootCost); HUD.Close(); P.bag.Clear(); P.Teleport(o); yield return W(.3f); for (int i = 0; i < 4; i++) Pickup.DropItem(100 + i, o + new Vector3(i - 1.5f, 0, 2)).spent = false; yield return W(2.4f); Check("走過去就撿起來", Pickup.All.All(k => k.spoils || Vector3.Distance(k.transform.position, o) > 12), $"背包 {P.bag.Count} 地上 {string.Join("、", Pickup.All.Select(k => k.Name + (int)Vector3.Distance(k.transform.position, P.transform.position)))}"); var mine = Pickup.DropItem(100, o + Vector3.forward); yield return W(1); Check("自己丟的不會撿回來", mine); Destroy(mine.gameObject); G.ToggleLoot(); var left = Pickup.DropItem(101, o + Vector3.forward); left.spent = false; yield return W(1); Check("關掉就不撿", left); P.bag.Clear(); while (P.HasRoom && P.bag.Count < 40) P.bag.Add(2); foreach (var h in Horse.All.ToArray()) Destroy(h.gameObject); yield return null; G.ToggleLoot(); yield return W(1); Check("背包滿了不會亂撿", left && P.bag.Count <= 12); Destroy(left.gameObject);
        G.money = 4321; G.Save(); G.autoLoot = G.autoOn = false; G.Load(); yield return W(.3f); Check("自動拾取會存檔", G.autoLoot && G.autoOn); HUD.Close();
        // 日曆
        int day = G.day; Game.PaceAt = 1; World.Hour = 23.999f; yield return W(1.3f); Check("標準：一天過三個月", G.day == day + 3, $"{G.day - day}"); Game.PaceAt = 2; World.Hour = 23.999f; yield return W(1.3f); Check("快：一天過半年", G.day == day + 9, $"{G.day - day}"); int wi = System.Array.FindIndex(Chronicle.All, e => e.name == "全面抗戰"); G.day = Chronicle.All[wi].At - 2; World.Hour = 23.999f; yield return W(1.3f); Check("跳月也不會漏掉歷史事件", Chronicle.JapanWar && Chronicle.Began[wi] == Chronicle.All[wi].At); HUD.Close(); G.PauseMenu(); yield return W(.2f); yield return Shot("x4_pause"); HUD.Close(); for (int k = 0; k <= Game.SlotCount; k++) File.Delete(Game.SlotPath(k));
    }

    IEnumerator Part0()      // 高級模型展示、各地武器與裝備
    {
        yield return W(.5f); World.Hour = 10; HUD.Close(); P.maxHp = P.hp = 1e6f; Check("武器全部是高級模型", Weapon.All.All(w => Kit.Has(w.model)), string.Join("、", Weapon.All.Where(w => !Kit.Has(w.model)).Select(w => w.model).Distinct()));
        Check("每一派至少有一把本地武器", Enumerable.Range((int)Fac.Zhi, (int)Fac.Japan - (int)Fac.Zhi + 1).All(f => Trait.All[f].goods.Length >= 2 && Trait.All[f].goods.All(i => i < Weapon.All.Length))); Check("各派賣的武器組合不同", Trait.All.Skip(1).Take(18).Select(t => string.Join(",", t.goods)).Distinct().Count() >= 15);
        Check("機槍兵：日軍歪把子、國軍捷克式", Trait.Of(Fac.Japan).arms.Contains(38) && !Trait.Of(Fac.Japan).arms.Contains(27) && Trait.Of(Fac.Nra).arms.Contains(27) && Weapon.All[38].Heavy && Weapon.All[27].Heavy);
        var o = Wild(); P.Teleport(o); P.TestLook(0, 6); yield return W(1); foreach (var h in Horse.All.ToArray()) Destroy(h.gameObject); foreach (var n in Actor.All.OfType<Npc>().ToArray()) Destroy(n.gameObject); yield return null; Vector3 At(float x, float z) => World.At(o.x + x, o.z + z);
        var show = new System.Collections.Generic.List<GameObject>(); for (int i = 0; i < 4; i++) { var h = Horse.Make(At(i * 2.2f - 3.3f, 7), i % 2 == 0 ? 120 : 235, false); show.Add(h.gameObject); }
        yield return W(1); Check("馬是蒙皮網格", show.All(g => g.GetComponentsInChildren<SkinnedMeshRenderer>().Length >= 1), $"{show[0].GetComponentsInChildren<SkinnedMeshRenderer>().Length}"); yield return Shot("k1_horses"); P.Teleport(At(0, 3)); P.TestLook(-20, 3); yield return W(.6f); yield return Shot("k1_close"); foreach (var g in show) Destroy(g); show.Clear(); P.Teleport(o); P.TestLook(0, 6); yield return null;
        { var h = Horse.Make(At(2, 2), 0, true); yield return null; P.Ride(h); yield return W(.6f); P.TestLook(60, 6); yield return W(.6f); yield return Shot("k2_ride"); for (float t = 0; t < 2.2f; t += Time.deltaTime) { h.Drive(1, 0, true, false, Time.deltaTime); yield return null; } yield return Shot("k2_gallop"); P.Dismount(false); Destroy(h.gameObject); P.Teleport(o); yield return null; }
        for (int i = 0; i < 4; i++) { var v = Vehicle.Make(i == 3 ? "Truck" : "Car", At(i * 3.6f - 5.4f, 11), 150, false); show.Add(v.gameObject); } P.TestLook(0, 8); yield return W(1.5f); yield return Shot("k3_cars"); foreach (var g in show) Destroy(g); show.Clear(); yield return null;
        for (int row = 0; row < 2; row++)
        {
            for (int i = 0; i < 9; i++) { var f = (Fac)(row * 9 + i + 1); var id = Trait.Of(f).goods[0]; var n = Npc.Make(Factions.Model[(int)f], f, At(i * 1.05f - 4.2f, 5.5f), Weapon.All[id]); n.enabled = false; n.transform.SetPositionAndRotation(At(i * 1.05f - 4.2f, 5.5f), Quaternion.Euler(0, 215, 0)); show.Add(n.gameObject); }
            P.TestLook(0, 5); yield return W(1); yield return Shot("k4_arms" + row); foreach (var g in show) Destroy(g); show.Clear(); yield return null;
        }
        for (int i = 16; i < Gear.All.Length; i++) P.Wear(i); Check("本地裝備穿得上", P.worn[0] == 28 && P.worn[1] == 29); foreach (var (h, b, w) in new[] { (16, 25, 32), (17, 26, 41), (18, 24, 37), (21, 27, 38), (23, 26, 36), (20, 24, 35) }) { P.Wear(h); P.Wear(b); P.slots[Weapon.All[w].kind] = Weapon.All[w]; P.SetSlot(Weapon.All[w].kind); P.ammo[2] = 5; P.TestLook(155, 4); yield return W(.7f); yield return Shot("k5_hero" + h); }
        P.bag.Clear(); for (int i = 16; i < 28; i++) P.bag.Add(Item.GearBase + i); for (int i = 31; i < 42; i++) P.bag.Add(i); HUD.OpenBag(); yield return W(.4f); yield return Shot("k6_bag"); HUD.Close(); G.slot = 3; G.Save(); P.ClearGear(); G.Load(3); yield return null; Check("新裝備會存檔", P.worn[0] == 20 && P.worn[1] == 24 && P.bag.Contains(41)); HUD.Close();
        var feng = World.Sites.First(k => k.kind == SiteKind.Town && k.owner == Fac.Feng); var yue = World.Sites.First(k => k.kind == SiteKind.Town && k.owner == Fac.Yue); bool Has(Site s, int it) { if (!s.live) G.Load(s, true); G.Restock(Role1(s, Role.Merchant)); return G.stock.Any(q => q.item == it); }
        P.Teleport(feng.Pos + new Vector3(18, 0, -14)); yield return W(1); Check("奉天賣遼十三式和貂皮大襖", Has(feng, 32) && Has(feng, 125) && !Has(feng, 117)); P.Teleport(yue.Pos + new Vector3(18, 0, -14)); yield return W(1); Check("廣東賣英七七和托尼盔", Has(yue, 41) && Has(yue, 117) && !Has(yue, 125)); foreach (var x in new[] { "", ".bak", ".tmp" }) File.Delete(Game.SlotPath(3) + x);
    }

    IEnumerator Part9()      // 拿榴彈槍的傳奇頭目
    {
        yield return W(.5f); World.Hour = 10; HUD.Close(); P.maxHp = P.hp = 1e7f; G.skill[2] = 30; var l = G.legends.First(k => k.weapon == Game.BossGun); Check("頭目拿榴彈槍", Weapon.All[l.weapon].lob && Weapon.All[l.weapon].tier == 2, $"{l.name} 在{l.site.name}"); var o = Wild();
        foreach (int men in new[] { 60, 180 })
        {
            foreach (var n in Actor.All.OfType<Npc>().ToArray()) Destroy(n.gameObject); G.party.Clear(); foreach (var k in Pickup.All.ToArray()) Destroy(k.gameObject); yield return null; P.Teleport(o); var b = G.PlaceBossTest(l, o + Vector3.forward * 60); yield return null; b.JumpTo(o + Vector3.forward * 60); yield return null; log.Add($"INFO 頭目位置離戰場 {Flat(b.transform.position, o):0} 公尺"); while (G.party.Count < men) G.Recruit(Fac.Zhi); foreach (var n in G.party) n.JumpTo(o + new Vector3(Random.Range(-28f, 28f), 0, -Random.Range(0f, 22f))); P.Teleport(o - Vector3.forward * 45); yield return W(.5f); b.Damage(5, P, b.Chest, Vector3.forward); yield return null; Check("頭目有血條", G.BossNear(130) == b, $"{Flat(b.transform.position, P.transform.position):0} 公尺 {b.angry}"); G.Command(7, Game.Charge); int sh = Bomb.Thrown; Time.timeScale = 5; float t0 = Time.time; bool pic = men == 60; while (Time.time - t0 < 130 && b && !b.dead && G.party.Count(n => n && !n.dead) > 0) { if (!pic && Time.time - t0 > 12) { pic = true; Time.timeScale = 1; P.Teleport(b.transform.position - Vector3.forward * 14 + Vector3.right * 4); P.TestLook(Quaternion.LookRotation(b.transform.position - P.transform.position).eulerAngles.y, 8); HUD.ClearLog(); yield return W(.5f); yield return Shot("y1_boss" + men); P.Teleport(o - Vector3.forward * 45); Time.timeScale = 5; } yield return null; }
            Time.timeScale = 1; int left = G.party.Count(n => n && !n.dead); bool won = !b || b.dead; string info = $"{Time.time - t0:0} 秒，{(won ? "打贏" : $"頭目剩 {b.hp:0}")}，剩 {left}/{men} 人，{Bomb.Thrown - sh} 發"; log.Add($"INFO {men} 人：{info}"); if (men == 60) Check("六十人打不過", !won, info); if (men == 180) Check("一百八十人打得過，但死傷慘重", won && left < men * .9f, info);
        }
        var drop = Pickup.All.FirstOrDefault(k => k.gear < 0 && k.w.lob); Check("掉下榴彈槍", drop); foreach (var n in G.party.ToArray()) if (n) Destroy(n.gameObject); G.party.Clear(); if (drop) P.PickUp(drop.w); P.SetSlot(2); Check("撿得到、拿得起來", P.w.lob); P.Teleport(o); P.TestLook(0, 6); foreach (var h in Horse.All.ToArray()) Destroy(h.gameObject); yield return W(.4f);
        var foes = new List<Npc>(); for (int i = 0; i < 5; i++) { var n = G.Soldier(Fac.Bandit, o + new Vector3(i * 1.4f - 2.8f, 0, 30), null); n.enabled = false; n.transform.position = World.At(o.x + i * 1.4f - 2.8f, o.z + 30); foes.Add(n); } yield return W(.2f); P.TestFire(foes[2].Chest); yield return W(.25f); yield return Shot("y2_fire"); yield return W(1); Check("一發炸倒一片", foes.Count(n => !n || n.dead) >= 3, $"{foes.Count(n => !n || n.dead)}/5　" + string.Join(" ", foes.Select(n => n ? $"{n.hp:0}/{n.maxHp:0}@{Flat(n.transform.position, P.transform.position):0}" : "x"))); P.maxHp = P.hp = 150; l.dead = false;
    }

    IEnumerator Part7()      // 歷史：抗戰前日軍不動，抗戰後大舉進攻，國共停戰
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; HUD.Close();
        Chronicle.Load(null); G.day = 5; P.Teleport(Wild()); int raid = 0; for (int i = 0; i < 1500; i++) { G.SimTick(); if (i % 25 == 0) foreach (var r in G.armies) if (r.fac == Fac.Japan && r.target.owner != Fac.Japan) raid++; } Check("抗戰前日軍只防守巡邏", raid == 0, $"{raid}"); int jb = 0; for (int i = 0; i < 40; i++) { var q = G.SimBattle(); if (q != null && q.a == Fac.Japan) jb++; } Check("抗戰前日軍不發起會戰", jb == 0); G.battle = null;
        int wi = System.Array.FindIndex(Chronicle.All, e => e.name == "全面抗戰"); Game.SetWarPublic(Fac.Nra, Fac.Red); int own = World.Sites.Count(k => k.owner == Fac.Japan), jn = G.armies.Where(r => r.fac == Fac.Japan).Sum(r => r.n); float odds = Chronicle.Odds; Chronicle.Odds = .01f; G.day = Chronicle.All[wi].At - 1; World.Hour = 23.999f; yield return W(1.5f); HUD.Close(); Check("民國二十六年七月一定爆發抗戰", Chronicle.JapanWar); Check("日軍人數與部隊大增", Chronicle.Era(Fac.Japan) > 1.5f && G.armies.Count == Game.ArmyBase + Chronicle.JapanArmies && G.armies.Where(r => r.fac == Fac.Japan).Sum(r => r.n) > jn + 40, $"{jn} → {G.armies.Where(r => r.fac == Fac.Japan).Sum(r => r.n)} 人"); Check("國共停戰一致抗日", !Game.AtWar(Fac.Nra, Fac.Red));
        G.Save(); G.Load(); yield return W(.3f); HUD.Close(); Check("抗戰進度會存檔", Chronicle.JapanWar && G.armies.Count == Game.ArmyBase + Chronicle.JapanArmies); P.maxHp = P.hp = 1e6f; P.Teleport(Wild()); string run = ""; int peak = 0; for (int i = 0; i < 6000; i++) { G.SimTick(); if (i % 500 == 499) { int c = World.Sites.Count(k => k.owner == Fac.Japan); peak = Mathf.Max(peak, c); if (i % 1500 == 1499) run += $" {c}"; } } int own2 = World.Sites.Count(k => k.owner == Fac.Japan); Check("日軍攻城掠地", peak > own + 10 && own2 >= own, $"據點 {own} →{run}"); Check("各派仍未滅國", Enumerable.Range((int)Fac.Zhi, (int)Fac.Japan - (int)Fac.Zhi + 1).All(f => World.Sites.Any(k => k.owner == (Fac)f)));
        int bi = System.Array.FindIndex(Chronicle.All, e => e.name == "全面反攻"); G.day = Chronicle.All[bi].At - 1; World.Hour = 23.999f; yield return W(1.5f); HUD.Close(); Check("全面反攻後日軍退回平常", !Chronicle.JapanWar && Chronicle.Era(Fac.Japan) == Chronicle.Boost && G.armies.Count == Game.ArmyBase); Check("反攻期間國共仍停戰", !Game.AtWar(Fac.Nra, Fac.Red)); G.day = Chronicle.All[bi].At + Chronicle.TruceTail - 1; World.Hour = 23.999f; yield return W(1.5f); HUD.Close(); Check("民國三十五年六月內戰爆發", Game.AtWar(Fac.Nra, Fac.Red)); Chronicle.Load(null); Chronicle.Odds = odds; for (int k = 0; k <= Game.SlotCount; k++) File.Delete(Game.SlotPath(k));
    }

    IEnumerator Part5()      // 手榴彈、戰車、反坦克武器、噴火兵
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; HUD.Close(); var o = Wild(); P.Teleport(o); yield return W(.5f); Wipe(); foreach (var h in Horse.All.ToArray()) Destroy(h.gameObject); yield return null; float t0; G.rel[(int)Fac.Japan] = -80;
        Npc Dummy(Fac f, Vector3 p, float hp = 100) { var n = G.Soldier(f, p, null); n.enabled = false; n.transform.position = World.At(p.x, p.z); n.maxHp = n.hp = hp; n.armor = 1; return n; }
        var a1 = Dummy(Fac.Bandit, o + new Vector3(0, 0, 14)); var a2 = Dummy(Fac.Bandit, o + new Vector3(1.6f, 0, 14.5f)); P.bombs[0] = 3; P.bombSel = 0; P.TestLook(0, 5); yield return null; Check("主角丟得出手榴彈", P.UseBomb(a1.transform.position) && P.bombs[0] == 2); yield return W(.35f); yield return Shot("w1_grenade"); yield return W(3.4f); Check("手榴彈炸死一群人", a1.dead && a2.dead); int bt = Bomb.Thrown; P.UseBomb(); Check("也可以朝看著的方向丟", Bomb.Thrown == bt + 1); yield return W(3.5f);
        var he = G.Heroes.First(h => !h.joined); G.JoinHeroTest(he); yield return null; var tg = Dummy(Fac.Bandit, o + new Vector3(0, 0, 18), 5000); he.npc.JumpTo(o + new Vector3(2, 0, 0)); bt = Bomb.Thrown; Time.timeScale = 3; t0 = Time.time; while (Time.time - t0 < 25 && Bomb.Thrown == bt) yield return null; Time.timeScale = 1; Check("夥伴會丟手榴彈", Bomb.Thrown > bt); Destroy(tg.gameObject); foreach (var u in G.party.ToArray()) if (u) Destroy(u.gameObject); G.party.Clear(); yield return W(3);
        // 戰車：槍打不動，爆炸物才有用；不能搶
        P.Teleport(o); var v = Vehicle.Panzer(World.At(o.x + 5, o.z + 14), 200, true); yield return W(1); P.slots[2] = Weapon.All[24]; P.SetSlot(2); P.ammo[2] = 5; float h0 = v.hp; for (int i = 0; i < 4; i++) P.TestFire(v.transform.position + Vector3.up * 1.2f); Check("槍打不動戰車", v.hp == h0); P.TestLook(Quaternion.LookRotation(v.transform.position - P.transform.position).eulerAngles.y, 6); yield return W(.3f); yield return Shot("w2_tank"); v.Shelled(95, P); Check("手榴彈能傷戰車", v.hp < h0); int shots = 0; while (!v.wreck && shots < 8) { P.bombs[1] = 1; P.bombSel = 1; Boom.Blast(v.transform.position + Vector3.up, 3.4f, 0, 340, P); shots++; } Check("三顆左右的反坦克手雷炸毀戰車", v.wreck && shots <= 4, $"{shots} 顆"); Destroy(v.gameObject); yield return null;
        v = Vehicle.Panzer(World.At(o.x, o.z + 20), 180, true); yield return W(1); P.bombSel = 2; P.bombs[2] = 1; P.UseBomb(); var tr = Trap.All.Last(); h0 = v.hp; var pr = P.transform.position; P.Teleport(pr + Vector3.right * 14); yield return W(.6f); Check("人踩到反坦克地雷不會炸", tr); v.rb.position = tr.transform.position + Vector3.up * .5f; yield return W(.6f); Check("戰車壓到地雷會炸", !tr && v.hp < h0 - 200, $"{h0:0} → {v.hp:0}"); Destroy(v.gameObject); yield return null;
        v = Vehicle.Panzer(World.At(o.x, o.z + 40), 180, true); P.Teleport(o); for (int i = 0; i < 3; i++) G.Recruit(Fac.Zhi); P.bombSel = 3; P.bombs[3] = 1; yield return W(.5f); h0 = v.hp; int mates = G.party.Count; Check("派得出敢死隊員", P.UseBomb() && P.bombs[3] == 0); t0 = Time.time; while (Time.time - t0 < 25 && v && v.hp > h0 - 300) yield return null; Check("炸藥包重創戰車", !v || v.hp < h0 - 300, $"{(v ? v.hp : 0):0}"); foreach (var u in G.party.ToArray()) if (u) Destroy(u.gameObject); G.party.Clear(); if (v) Destroy(v.gameObject); yield return null;
        v = Vehicle.Panzer(World.At(o.x, o.z + 55), 180, true); P.Teleport(o + Vector3.right * 40); var gun = AtGun.Place(World.At(o.x, o.z), Vector3.forward, Fac.Zhi, null, null); Game.SetWarPublic(Fac.Zhi, Fac.Japan); h0 = v.hp; int s0 = AtGun.Shots; Time.timeScale = 2; t0 = Time.time; while (Time.time - t0 < 45 && v && !v.wreck) yield return null; Time.timeScale = 1; Check("反坦克砲自己打戰車", AtGun.Shots > s0 && (!v || v.hp < h0), $"{AtGun.Shots - s0} 砲，戰車剩 {(v ? v.hp : 0):0}"); P.Teleport(gun ? gun.transform.position - Vector3.forward * 6 + Vector3.right * 3 : o); P.TestLook(-25, 8); foreach (var h in Horse.All.ToArray()) Destroy(h.gameObject); yield return W(.6f); yield return Shot("w3_gun"); if (gun) Destroy(gun.gameObject); if (v) Destroy(v.gameObject); Wipe(); yield return null;
        // 只有日軍能開；離開日軍就收回
        G.allegiance = Fac.Japan; P.Teleport(o); G.IssueTank(); yield return W(1); v = Vehicle.All.First(k => k.tank); Check("當日軍可以領用戰車", G.HasTank && v.mine); P.EnterVehicle(v); P.testDrive = new Vector2(1, 0); var from = v.transform.position; yield return W(4); P.testDrive = Vector2.zero; float gone = Flat(from, v.transform.position); Check("戰車開得動", gone > 8, $"{gone:0} 公尺"); var jt = Dummy(Fac.Bandit, v.transform.position + v.transform.forward * 25, 200); t0 = Time.time; while (Time.time - t0 < 9 && !jt.dead) { P.testAim = jt.transform.position + Vector3.up * .3f; yield return null; } P.testAim = null; Check("主砲炸得到人", jt.dead); P.TestLook(v.transform.eulerAngles.y + 15, 12); yield return W(.5f); yield return Shot("w4_drive"); G.Leave(false); yield return W(1.6f); Check("離開日軍，戰車就收回", !G.HasTank && !P.car && !Vehicle.All.Any(k => k.tank)); HUD.Close(); G.rel[(int)Fac.Japan] = -80;
        // 噴火兵
        P.Teleport(o); yield return W(.3f); foreach (var h in Horse.All.ToArray()) Destroy(h.gameObject); foreach (var k in Pickup.All.ToArray()) Destroy(k.gameObject); var fl = Dummy(Fac.Japan, o + new Vector3(1.2f, 0, 5), 200); fl.Arm(Weapon.All[Weapon.Flamer]); fl.FuelTank(); fl.transform.rotation = Quaternion.LookRotation(Vector3.back); var pal = Dummy(Fac.Japan, o + new Vector3(3, 0, 6.5f), 100); P.TestLook(0, 6); yield return W(.5f); yield return Shot("w5_flamer"); fl.Damage(10, P, fl.Chest, Vector3.forward); Check("正面打中噴火兵不會爆", !fl.dead); fl.transform.rotation = Quaternion.LookRotation(Vector3.forward); yield return W(.3f); yield return Shot("w6_back"); fl.Damage(10, P, fl.Chest, Vector3.forward); yield return null; Check("打中背後的燃料罐就爆炸", fl.dead); Check("旁邊的日軍也被炸傷", pal.dead || pal.hp < 90, $"{pal.hp:0}"); Check("撿不到噴火槍", Game.LootOf(fl).Id != Weapon.Flamer); Wipe(); yield return null;
        var f2 = G.Soldier(Fac.Japan, o + new Vector3(0, 0, 9), null); f2.Arm(Weapon.All[Weapon.Flamer]); f2.maxHp = f2.hp = 1e6f; P.Teleport(o); P.hp = 5000; float ph = P.hp; yield return W(1.5f); yield return Shot("w7_fire"); yield return W(2); Check("噴火兵燒得到人", P.hp < ph - 40, $"{ph - P.hp:0}"); P.hp = 1e6f; Wipe(); yield return null;
        var town = World.Sites.First(k => k.kind == SiteKind.Town && k.owner == Fac.Zhi); G.rel[(int)Fac.Zhi] = 30; P.Teleport(town.Pos + new Vector3(18, 0, -14)); if (!town.live) G.Load(town, true); while (town.filling) yield return null; HUD.Close(); G.Restock(Role1(town, Role.Merchant)); Check("商店賣噴火槍，一萬大洋", G.stock.Any(k => k.item == Weapon.Flamer && k.price == 10000)); G.money = 1000; G.Talk(Role1(town, Role.Merchant)); Pick("爆破器材"); int g0 = P.bombs[0]; Pick("手榴彈 ×5"); Check("買得到手榴彈", P.bombs[0] == g0 + 5 && G.money == 875); yield return W(.2f); yield return Shot("w8_shop"); HUD.Close();
        float hp0 = 1000; P.maxHp = P.hp = hp0; var j1 = Dummy(Fac.Japan, P.transform.position + Vector3.forward * 3); var z1 = Dummy(Fac.Bandit, P.transform.position + Vector3.right * 3); P.Damage(50, z1, P.Chest, Vector3.back); float dz = hp0 - P.hp; P.hp = hp0; P.Damage(50, j1, P.Chest, Vector3.back); Check("日軍打玩家更痛", hp0 - P.hp > dz * 1.6f, $"{dz:0} 對 {hp0 - P.hp:0}"); P.maxHp = P.hp = 1e6f; Wipe(); yield return null;
    }

    IEnumerator Part6()      // 日軍會戰：戰車、反坦克砲、敢死隊都上場
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; HUD.Close(); float t0;
        Game.SetWarPublic(Fac.Japan, Fac.Zhi); G.StartBattle(Fac.Japan, Fac.Zhi, null, 2); var b = G.battle; b.asked = true; P.Teleport(b.pos + Vector3.Cross(b.dir, Vector3.up) * 60); t0 = Time.time; while (!b.live && Time.time - t0 < 10) yield return null; yield return W(2); HUD.Close(); var tk = Vehicle.All.Where(k => k.tank).ToList(); Check("日軍會戰帶戰車", tk.Count == 2, $"{tk.Count}"); Check("對手有反坦克砲和敢死隊", AtGun.All.Count >= 1 && Actor.All.OfType<Npc>().Count(n => n.charge) >= 2, $"{AtGun.All.Count} 門 {Actor.All.OfType<Npc>().Count(n => n.charge)} 人"); var p0 = tk.Select(k => k.transform.position).ToArray(); int fd = tk.Sum(k => k.Fired); b.muster = 1; Time.timeScale = 4; t0 = Time.time; bool shot = false; float moved = 0; while (G.battle == b && Time.time - t0 < 420) { for (int i = 0; i < tk.Count; i++) if (tk[i]) moved = Mathf.Max(moved, Flat(tk[i].transform.position, p0[i])); if (!shot && Time.time - t0 > 14) { shot = true; Time.timeScale = 1; var k = tk.FirstOrDefault(q => q); if (k) { P.Teleport(k.transform.position + new Vector3(9, 0, 7)); P.TestLook(Quaternion.LookRotation(k.transform.position - P.transform.position).eulerAngles.y, 8); } yield return W(.7f); HUD.Close(); HUD.ClearLog(); yield return Shot("w9_battle"); P.Teleport(b.pos + Vector3.Cross(b.dir, Vector3.up) * 60); Time.timeScale = 4; } yield return null; }
        Time.timeScale = 1; Check("戰車會開動也會開砲", moved > 12 && tk.Where(k => k).Sum(k => k.Fired) > fd, $"最遠 {moved:0} 公尺，開火 {tk.Where(k => k).Sum(k => k.Fired) - fd}"); Check("日軍會戰分得出勝負", G.battle != b, $"{Time.time - t0:0} 秒 剩 {b.Na}:{b.Nb}，戰車毀 {tk.Count(k => !k || k.wreck)}/2，砲 {AtGun.Shots} 發"); G.battle = null; yield return new WaitForSeconds(24); Check("打完仗戰車會離開", !Vehicle.All.Any(k => k.tank && k.crew && !k.wreck)); Wipe();
    }

    IEnumerator Tour()      // 世界知識四頁
    {
        HUD.Close(); G.Codex(); Pick("世界知識"); Check("世界知識打得開", HUD.LoreOpen); yield return W(.3f); yield return Shot("y1_rel"); HUD.OpenLore(1, (int)Fac.Feng); yield return W(.3f); yield return Shot("y2_nations"); HUD.OpenLore(1, 0); yield return W(.3f); yield return Shot("y3_me"); HUD.OpenLore(2, (int)Fac.Nra); yield return W(.3f); yield return Shot("y4_people"); HUD.OpenLore(2, 0); yield return W(.3f); yield return Shot("y5_heroes"); HUD.OpenLore(3, (int)Fac.Japan); yield return W(.3f); yield return Shot("y6_troops"); HUD.OpenLore(3, (int)Fac.Chuan); yield return W(.3f); yield return Shot("y7_troops");
        Check("民國紀年", Chronicle.Date(1) == "民國十一年一月" && Chronicle.Date(187) == "民國二十六年七月", Chronicle.Date(187)); { int d0 = G.day; float odds = Chronicle.Odds; int n0 = System.Array.FindIndex(Chronicle.All, e => e.name == "東北戰事"), at = Chronicle.All[n0].At; Chronicle.Load(null);
            Chronicle.Odds = 0; G.day = at - 1; World.Hour = 20; yield return W(1.3f); World.Hour = 23.999f; yield return W(1.8f); Check("戰事不一定發生", G.day == at && Chronicle.Began.All(q => q == 0) && Chronicle.Era(Fac.Feng) == 1);
            Chronicle.Odds = 1; G.day = at - 1; World.Hour = 20; var own = World.Sites.Select(s => s.owner).ToArray(); int men = G.armies.Where(r => !r.live && (r.fac == Fac.Feng || r.fac == Fac.Japan)).Sum(r => r.n); yield return W(1.2f); World.Hour = 23.999f; yield return W(1.8f);
            Check("戰事開打：雙方交戰、增兵一樣多", Game.AtWar(Fac.Feng, Fac.Japan) && Chronicle.Era(Fac.Feng) == Chronicle.Boost && Chronicle.Era(Fac.Japan) == Chronicle.Boost && Chronicle.Era(Fac.Dian) == 1); Check("開打時城池不變", World.Sites.Select(s => s.owner).SequenceEqual(own)); int men2 = G.armies.Where(r => !r.live && (r.fac == Fac.Feng || r.fac == Fac.Japan)).Sum(r => r.n); Check("將領部隊補了兵", men2 > men, $"{men} → {men2}");
            Check("將領接到進攻對手的命令", G.armies.Any(r => r.fac == Fac.Feng && r.target.owner == Fac.Japan) && G.armies.Any(r => r.fac == Fac.Japan && r.target.owner == Fac.Feng)); G.day = at + Chronicle.Span; Check("戰事結束後恢復平常", Chronicle.Era(Fac.Feng) == 1); Chronicle.Load(null); Chronicle.Odds = odds; G.day = d0; World.Hour = 10; }
        {   // 從軍時常常輪到自己的部隊打仗；小部隊會互相迎戰，地圖上看得到
            HUD.Close(); G.battle = null; G.allegiance = Fac.Nra; G.waypoint = null; int mine = 0; for (int i = 0; i < 20; i++) { var bt = G.SimBattle(); if (bt != null && (bt.a == Fac.Nra || bt.b == Fac.Nra)) mine++; } Check("從軍時多半打自己部隊的仗", mine >= 12, $"{mine}/20"); Check("收到軍令並標出戰場", G.waypoint.HasValue);
            var keep = (bool[,])Game.WarTable.Clone(); for (var f = Fac.Zhi; f <= Fac.Japan; f++) Game.WarTable[(int)Fac.Nra, (int)f] = Game.WarTable[(int)f, (int)Fac.Nra] = false; G.SimBattle(); Check("部隊沒有敵人時會開戰", Enumerable.Range((int)Fac.Zhi, (int)Fac.Japan).Any(f => Game.AtWar(Fac.Nra, (Fac)f))); System.Array.Copy(keep, Game.WarTable, keep.Length); G.battle = null; G.SetWaypoint(null);
            Game.SetWarPublic(Fac.Zhi, Fac.Wan); var u = G.armies.First(q => q.fac == Fac.Zhi && !q.live); var v = G.armies.First(q => q.fac == Fac.Wan && !q.live); var spot = P.transform.position + new Vector3(0, 0, 260); foreach (var q in G.armies) if (q != u && q != v && !q.live && Flat(q.pos, spot) < 400) q.pos += new Vector3(900, 0, 0); u.n = v.n = 12; u.pos = spot; v.pos = spot + new Vector3(110, 0, 0); int ticks = 0, met = -1; while (ticks < 200 && u.n > 0 && v.n > 0) { G.SimTick(); ticks++; if (met < 0 && u.Fighting && v.Fighting) { met = ticks; HUD.OpenMap(6); yield return W(.3f); yield return Shot("y7_war"); HUD.Close(); yield return W(.2f); yield return Shot("y8_mini"); } }
            Check("兩軍相遇會交戰、分得出勝負", met > 0 && (u.n == 0 || v.n == 0) && ticks - met >= 4, $"第 {met} 秒相遇，打了 {ticks - met} 秒，剩 {u.n}:{v.n}"); G.allegiance = Fac.Player;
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
        m0 = G.money; Home(); G.Begin(Game.Quest.Supply, el); yield return W(1.2f); bool wait = G.quest == Game.Quest.Supply; for (int i = 0; i < 3; i++) G.cargo[i] = 5; yield return W(1.5f); Check("採買", wait && Paid(m0) && G.cargo.Sum() == 10, $"接到 {wait} 錢 {m0}→{G.money} 貨 {G.cargo.Sum()}"); System.Array.Clear(G.cargo, 0, 3);
        m0 = G.money; G.Begin(Game.Quest.Race, el); int legs = G.gates2.Count; var mount = Horse.Make(G.questPos, 0, false); mount.owned = true; P.Teleport(G.questPos); yield return null; P.Ride(mount); for (int i = 0; i < 12 && G.quest == Game.Quest.Race; i++) { P.Teleport(G.questPos); mount.JumpTo(P.transform.position); P.Ride(mount); yield return W(1.3f); } Check("賽馬", legs >= 3 && Paid(m0), $"{legs} 站 騎馬 {P.horse != null}"); if (P.horse) P.Dismount(false);
        m0 = G.money; G.Begin(Game.Quest.Race, el); P.Teleport(v.Pos); var stay = G.quest; G.EndQuest(); Check("差事可以放棄", stay == Game.Quest.Race && G.quest == Game.Quest.None && G.money == m0);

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
        for (int i = 0; i < 20; i++) G.Recruit(Fac.Zhi); yield return null; int room = G.PartyMax; foreach (var k in G.party.Where(n => n.unit != null).Select(n => Game.KeyOf(n.unit)).Distinct().ToList()) G.Assign(gu, k, 12); Check("撥兵給英雄，不佔名額", G.MenOf(gu).Count() == 12 && G.PartyMax == room && G.LedMen == 12 && G.OwnMen == G.Heads - 12, $"{G.MenOf(gu).Count()} 人 自己 {G.OwnMen} 名額 {G.PartyMax}");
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
        { var mg = Npc.Make("Nra", Fac.Nra, P.transform.position + Vector3.right * 5, Weapon.All[Weapon.Mg]); mg.enabled = false; int got = 0; for (int i = 0; i < 4000; i++) if (Game.LootOf(mg).Id == Weapon.Mg) got++; Destroy(mg.gameObject); var nj = G_Site("南京"); var nc = G_Site("南昌"); float r0 = G.rel[(int)Fac.Nra]; G.rel[(int)Fac.Nra] = 0; bool no = !G.SellsMg(nj); G.rel[(int)Fac.Nra] = 45; bool yes = G.SellsMg(nj) && !G.SellsMg(nc); G.rel[(int)Fac.Nra] = r0; { var home = G_Site("旅順").Pos; int a0 = 0, b0 = 0; for (int i = 0; i < 1500; i++) { if (Game.ArmsFor(Fac.Japan, home, false).Heavy) a0++; if (Game.ArmsFor(Fac.Japan, G_Site("青石村").Pos, false).Heavy) b0++; } Check("日軍機槍只在自己的領地", a0 > 40 && b0 == 0, $"領地 {a0} 村莊 {b0}"); } Check("捷克機槍很難撿到", got > 100 && got < 400, $"{got / 40f:0.0}%"); Check("捷克機槍要大城加交情才買得到", no && yes && Weapon.All[Weapon.Mg].dmg == 38); }
        // 三種大小的城：城門左右都有石階
        foreach (var name in new[] { "瑞金", "瀋陽", "南京" })
        {
            var s = G_Site(name); int ok = 0, all = 0; string miss = ""; foreach (var d in new[] { Vector3.forward, Vector3.right, Vector3.left }) foreach (float o in Game.StairAt) { all++; var w = Game.StairWay(s, d, o); var mid = (w[2] + w[3]) / 2; bool Hit(Vector3 q, float y) => Physics.Raycast(q + Vector3.up * 3, Vector3.down, out var h, 8, Art.StaticMask) && Mathf.Abs(h.point.y - s.Pos.y - y) < .45f; bool nav = World.OnNav(w[3], 3, out _); if (Hit(w[1], 5.87f) && Hit(mid, 2.95f) && nav) ok++; else { string at(Vector3 q) => Physics.Raycast(q + Vector3.up * 3, Vector3.down, out var h, 8, Art.StaticMask) ? $"{h.collider.transform.root.name}>{h.collider.name}@{h.point.y - s.Pos.y:0.0}" : "空"; miss += $" {d.x:0}/{d.z:0}/{o:0} 頂 {at(w[1])} 中 {at(mid)} 導航 {nav} 腳下 {string.Join(",", Physics.OverlapSphere(w[3] + Vector3.up, 2.5f, Art.StaticMask).Select(c => c.name + c.transform.position))}"; } } Check($"{name}石階都通", ok == all, $"{ok}/{all}{miss} 半寬 {s.half}");
            var way = Game.StairWay(s, Vector3.forward, Game.StairAt[0]); P.Teleport(way[3]); P.Place(way[3] + (way[3] - way[2]).normalized * .5f - Vector3.up * 0); yield return W(.3f); var up = way[2] - way[3]; P.TestLook(Quaternion.LookRotation(new Vector3(up.x, 0, up.z)).eulerAngles.y, 8); P.testWalk = true; float t1 = Time.time, top = 0; while (Time.time - t1 < 5 && top < 5.6f) { top = P.transform.position.y - s.Pos.y; yield return null; } P.testWalk = false; yield return W(.2f); Check($"{name}玩家走石階上得了城牆", top > 5.5f, $"高 {top:0.0}"); yield return Shot(name == "南京" ? "u6_stairs" : "u5_" + s.half);
            if (name == "南京") { P.Place(s.Pos + new Vector3(30, 26, 40)); P.TestLook(225, 24); yield return Shot("u7_big"); }
        }
        { var s = G_Site("瀋陽"); var way = Game.StairWay(s, Vector3.forward, Game.StairAt[0]); P.Teleport(way[3]); P.Place(way[1]); yield return W(.6f); bool alive = !P.dead; P.TestLook(180, 8); P.testWalk = true; float t1 = Time.time; while (Time.time - t1 < 4 && !P.dead) yield return null; P.testWalk = false; Check("不走石階掉下城牆會摔死", alive && P.dead, $"站著{alive} 倒下{P.dead} 高 {P.transform.position.y - s.Pos.y:0.0}"); yield return WaitDown(100); HUD.Close(); }
        // 從石階中間掉下來只扣血
        { var s = G_Site("瀋陽"); var way = Game.StairWay(s, Vector3.forward, Game.StairAt[0]); P.maxHp = P.hp = 150; var mid = Vector3.Lerp(way[2], way[3], .42f); P.Teleport(way[3]); P.Place(mid + Vector3.up * .3f); yield return W(.5f); float y0 = P.transform.position.y - s.Pos.y, hp0 = P.hp; P.TestLook(180, 8); P.testWalk = true; float t1 = Time.time; while (Time.time - t1 < 3 && P.hp >= hp0) yield return null; P.testWalk = false; yield return W(.2f); Check("從石階中間掉下來只扣血", !P.dead && P.hp < hp0 - 5, $"高 {y0:0.0} 體力 {hp0:0}→{P.hp:0}"); P.maxHp = P.hp = 1e6f; }
        // 弟兄跟著上城牆、跟著下來
        {
            var s = G_Site("瀋陽"); G.StopBattle(); var way = Game.StairWay(s, Vector3.forward, Game.StairAt[0]); P.Teleport(way[3]); for (int i = 0; i < 10; i++) G.Recruit(Fac.Zhi, i < 3 ? 1 : 0); G.money = 99999; int riders = G.party.Count(n => n.Mounted); World.Hour = 10; G.order = Game.Follow; foreach (var n in G.party) { n.JumpTo(P.transform.position + new Vector3(Random.Range(-4f, 4f), 0, Random.Range(-6f, -2f))); n.hp = n.maxHp = 1e5f; } var guns = G.party.ToList(); yield return W(1); P.Place(Game.TopPoint(s, Vector3.forward, 17) - Vector3.forward * .8f); HUD.ClearLog();
            Time.timeScale = 3; float t1 = Time.time; while (Time.time - t1 < 45 && guns.Count(n => n.onWall && !n.Climbing) < 10) yield return null; int up = guns.Count(n => n.onWall && !n.Climbing); Check("弟兄跟著上城牆", up >= 9, $"{up}/10 花 {Time.time - t1:0} 秒 " + string.Join("；", guns.Where(n => !n.onWall).Select(n => n.Doing))); Time.timeScale = 1; P.TestLook(60, 12); yield return Shot("v_wall");
            var foe = Npc.Make("Bandit", Fac.Bandit, World.At(s.c.x + 17, s.c.y + s.half + 22), Weapon.Rifle); foe.hp = foe.maxHp = 3000; float t2 = Time.time; Time.timeScale = 2; while (Time.time - t2 < 14 && foe && !foe.dead) yield return null; Check("弟兄在城牆上往下打", !foe || foe.dead || foe.hp < 2900, foe ? $"剩 {foe.hp:0} " + string.Join("；", guns.Where(n => n).Select(n => n.Doing)) : ""); if (foe) Destroy(foe.gameObject);
            P.Place(Game.TopPoint(s, Vector3.forward, 40) - Vector3.forward * .8f); t1 = Time.time; yield return W(16); float far = guns.Max(n => Flat(n.transform.position, P.transform.position)); Check("你沿著城牆走，弟兄也跟過來", far < 24, $"最遠 {far:0} 公尺");
            P.Teleport(way[3] - Vector3.forward * 6); Time.timeScale = 3; t1 = Time.time; while (Time.time - t1 < 45 && guns.Any(n => n.onWall)) yield return null; yield return W(6); Check("騎兵下來又騎回馬上", guns.Count(n => n && n.Mounted) == riders, $"{guns.Count(n => n && n.Mounted)}/{riders}"); Check("你下來，弟兄也下來", guns.All(n => !n.onWall) && guns.Max(n => Flat(n.transform.position, P.transform.position)) < 30, $"還在牆上 {guns.Count(n => n.onWall)} 最遠 {guns.Max(n => Flat(n.transform.position, P.transform.position)):0}"); Time.timeScale = 1;
        }
        for (int k = 0; k <= Game.SlotCount; k++) File.Delete(Game.SlotPath(k));
    }


    IEnumerator PartFaces()      // 夥伴、高手、首領各有自己的臉
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; var at = Wild(); P.Teleport(at); P.TestLook(180, 6); yield return W(1); HUD.Close(); var eye = Camera.main;
        IEnumerator Row(string name, List<Npc> l, float up, float dist, float fov)
        {
            yield return W(.8f); P.enabled = false; float f0 = eye.fieldOfView; eye.fieldOfView = fov; var c = l.Aggregate(Vector3.zero, (a, n) => a + n.transform.position) / l.Count; eye.transform.position = c + Vector3.back * dist + Vector3.up * up; eye.transform.LookAt(c + Vector3.up * up); yield return null; foreach (var r in P.GetComponentsInChildren<Renderer>()) r.enabled = false; var hud = FindFirstObjectByType<HUD>(); hud.enabled = false; yield return Shot(name); hud.enabled = true; foreach (var r in P.GetComponentsInChildren<Renderer>()) r.enabled = true; eye.fieldOfView = f0; P.enabled = true; foreach (var n in l) Destroy(n.gameObject); yield return null;
        }
        Npc Stand(Npc n, int i, int of) { n.enabled = false; n.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = false; var p = at + new Vector3((i - (of - 1) / 2f) * 1.05f, 0, 9); p.y = World.Ground(p); n.transform.SetPositionAndRotation(p, Quaternion.Euler(0, 180, 0)); n.Suit.Freeze(n.w != null && (n.w.kind == 1 || n.w.kind == 2) ? "Idle" : "Idle1", .3f); return n; }
        var g = G.Heroes.Select((h, i) => { var n = Npc.Make(h.model, Fac.Civil, at, h.Held, false, null, true); n.hero = h; var was = h.npc; h.npc = n; G.Refit(h); h.npc = was; return Stand(n, i, 6); }).ToList(); Check("夥伴都有新外觀", g.All(n => n.Look && n.Look.Shown.Contains("Skin") && !n.Look.Shown.Contains("Scarf"))); yield return Row("p1_heroes", g, .95f, 7, 40);
        for (int k = 0; k < 2; k++) { var l = G.legends.Skip(k * 9).Take(9).Select((x, i) => { var n = Npc.Make(x.model, Fac.Civil, at, Weapon.All[x.weapon], false, null, true); n.Become(x.name); return Stand(n, i, 9); }).ToList(); Check("高手都有自己的臉", l.All(n => n.Look) && G.legends.All(x => Persona.Of(x.name) != null)); yield return Row("p2_legends" + k, l, .95f, 9, 40); }
        for (int k = 0; k < 3; k++) { var l = Enumerable.Range(1 + k * 6, 6).Select((f, i) => { var n = Npc.Make(Factions.Model[f], (Fac)f, at, Weapon.Pistol); n.Become(Factions.Of((Fac)f).ruler); return Stand(n, i, 6); }).ToList(); Check("首領都有自己的臉", l.All(n => Persona.Of(Factions.Of(n.fac).ruler) != null && (n.Look || !Uniform.Fine))); yield return Row("p3_rulers" + k, l, 1.45f, 5.6f, 26); }
        { var n = Npc.Make(Factions.Model[1], Fac.Zhi, at, Weapon.Pistol); n.Become("吳佩孚"); Stand(n, 0, 1); yield return Row("p4_wu", new List<Npc> { n }, 1.55f, 1.6f, 34); }
    }

    IEnumerator PartNear()      // 人物近照：臉、上半身、全身、背面。改模型前後用同一組鏡頭比
    {
        yield return W(.5f); World.Hour = 9.5f; P.maxHp = P.hp = 1e6f; var at = Wild(); P.Teleport(at); P.TestLook(180, 6); yield return W(1); HUD.Close(); var eye = Camera.main; P.enabled = false; foreach (var r in P.GetComponentsInChildren<Renderer>()) r.enabled = false; FindFirstObjectByType<HUD>().enabled = false;
        var sun = -World.I.sun.transform.forward; sun.y = 0; var face = Quaternion.AngleAxis(38, Vector3.up) * sun.normalized; var side = Vector3.Cross(Vector3.up, face); Fac[] who = { Fac.Nra, Fac.Zhi, Fac.Japan }; var l = new List<Npc>(); Random.InitState(7);
        for (int i = 0; i < 3; i++) { var n = Npc.Make(Factions.Model[(int)who[i]], who[i], at, Weapon.Rifle); n.enabled = false; n.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = false; var p = at + face * 8 + side * (i - 1) * 1.15f; p.y = World.Ground(p); n.transform.SetPositionAndRotation(p, Quaternion.LookRotation(face)); n.Suit.Pose(i, who[i]); n.Suit.Freeze("Idle", .3f); l.Add(n); }
        IEnumerator Snap(string name, Vector3 c, Vector3 dir, float dist, float fov) { eye.fieldOfView = fov; eye.transform.position = c + dir * dist; eye.transform.LookAt(c); for (int k = 0; k < 12; k++) yield return null; yield return Shot(name); }
        yield return W(.6f); for (int i = 0; i < 3; i++) { var h = l[i].Suit.HeadAt; yield return Snap("near_face" + i, h + Vector3.up * .06f, (face + side * .35f + Vector3.up * .03f).normalized, 1.5f, 16); }
        var m = l[1].transform.position; yield return Snap("near_bust", l[1].Suit.HeadAt - Vector3.up * .22f, (face + side * .3f).normalized, 2.2f, 26); yield return Snap("near_full", m + Vector3.up * .95f, (face + side * .15f).normalized, 5.4f, 26); yield return Snap("near_back", m + Vector3.up * .95f, (-face + side * .4f).normalized, 5.4f, 26); Check("拍完近照", l.All(n => n)); P.enabled = true;
    }

    IEnumerator PartArms()      // 舉槍時腋下、肩膀、手肘的衣服不能對折
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; var at = Wild(); P.Teleport(at); P.TestLook(180, 6); yield return W(1); HUD.Close(); var eye = Camera.main; P.enabled = false; foreach (var r in P.GetComponentsInChildren<Renderer>()) r.enabled = false; FindFirstObjectByType<HUD>().enabled = false; eye.fieldOfView = 34;
        var hero = G.Heroes[0]; string[] pose = { "Aim", "CrouchAim", "PAim", "Run", "Slash" };
        foreach (var ang in new[] { 180f, 115f, 245f })
        {
            var l = new List<Npc>(); for (int i = 0; i < 6; i++) { var n = i == 5 ? Npc.Make(hero.model, Fac.Civil, at, Weapon.Rifle, false, null, true) : Npc.Make(Factions.Model[(int)Fac.Nra], Fac.Nra, at, i == 2 ? Weapon.Pistol : i == 4 ? hero.Held : Weapon.Rifle); if (i == 5) n.Become(hero.name); n.enabled = false; n.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = false; var p = at + new Vector3((i - 2.5f) * 1.25f, 0, 9); p.y = World.Ground(p); n.transform.SetPositionAndRotation(p, Quaternion.Euler(0, ang, 0)); n.Suit.Freeze(i == 5 ? "Aim" : pose[i], .3f); l.Add(n); }
            yield return W(.6f); var c = l.Aggregate(Vector3.zero, (a, n) => a + n.transform.position) / l.Count; eye.transform.position = c + Vector3.back * 6.6f + Vector3.up * 1.15f; eye.transform.LookAt(c + Vector3.up * 1.05f); yield return null; Check("姿勢都擺得出來", l.All(n => n.Suit)); yield return Shot("m_arms" + (int)ang); foreach (var n in l) Destroy(n.gameObject); yield return null;
        }
        P.enabled = true;
    }

    IEnumerator PartKneel()      // 跪姿射擊、壓低身子跑
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; var at = Wild(); P.Teleport(at - Vector3.forward * 16); P.TestLook(0, 7); HUD.Close(); var a = new List<Npc>(); var b = new List<Npc>(); int kn = 0; float rate = 0; bool low = false;
        for (int i = 0; i < 9; i++) { a.Add(Npc.Make(Factions.Model[(int)Fac.Nra], Fac.Nra, at + new Vector3(i * 2 - 8, 0, 0), i == 4 ? Weapon.All[Weapon.Mg] : Weapon.Rifle)); b.Add(Npc.Make(Factions.Model[(int)Fac.Japan], Fac.Japan, at + new Vector3(i * 2 - 8, 0, 45), Weapon.Rifle)); } foreach (var n in a.Concat(b)) { n.squad = true; n.maxHp = n.hp = 400; } for (int i = 0; i < 9; i++) { a[i].target = b[i]; b[i].target = a[i]; }
        float t0 = Time.time; bool shot = false; while (Time.time - t0 < 12) { int k = a.Concat(b).Count(n => n && n.Kneeling); kn = Mathf.Max(kn, k); low |= a.Concat(b).Any(n => n && n.Suit.Low && n.velocity.magnitude > 3); if (k >= 6 && !shot && Time.time - t0 > 6) { shot = true; yield return Shot("k1_kneel"); } yield return null; } rate = a.Concat(b).Sum(n => n ? n.maxHp - Mathf.Max(0, n.hp) : 400);
        Check("停下來會跪姿射擊", kn >= 8, $"最多 {kn} 人"); Check("跪著打得到人", rate > 300, $"總傷害 {rate:0}"); Check("往前衝時壓低身子", low); var g = a.FirstOrDefault(n => n && !n.dead && n.Kneeling); if (g) { P.Teleport(g.transform.position + new Vector3(4, 0, 2.5f)); yield return W(.2f); P.TestLook(Quaternion.LookRotation(g.transform.position - P.transform.position).eulerAngles.y, 6); yield return W(.3f); yield return Shot("k2_close"); }
    }

    IEnumerator PartHost()      // 多人連線的房主：和 guest 同時跑
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; P.Teleport(Wild()); HUD.Close(); Check("開得了房間", Coop.Open()); float t0 = Time.realtimeSinceStartup; if (Web.On) { while (!Room.State.StartsWith("open:") && Time.realtimeSinceStartup - t0 < 30) yield return null; Check("拿到房號", Room.State.StartsWith("open:"), Room.State); Coop.Menu(null); yield return W(.3f); yield return Shot("n0_room"); HUD.Close(); } while (!Coop.AnyFriend && Time.realtimeSinceStartup - t0 < 100) yield return null; var f = Coop.AnyFriend; Check("朋友加入了", f && f.title != ""); if (!f) yield break; var gen = Npc.Make(Factions.Model[(int)Fac.Nra], Fac.Nra, P.transform.position + new Vector3(-7, 0, 3), Weapon.Pistol); gen.Become("蔣中正"); gen.title = "總司令蔣中正"; gen.role = Role.Officer; gen.enabled = false; var gift = Pickup.DropItem(103, P.transform.position + new Vector3(4, 0, -4));
        var foe = Npc.Make("Bandit", Fac.Bandit, P.transform.position + Vector3.forward * 14, null); foe.maxHp = foe.hp = 200; foe.wander = 0; foe.enabled = false; var from = f.transform.position; t0 = Time.realtimeSinceStartup; float far = 0; while (Time.realtimeSinceStartup - t0 < 9) { if (f) far = Mathf.Max(far, Vector3.Distance(from, f.transform.position)); yield return null; }
        Check("看得到朋友走動", far > 3, $"{far:0.0} 公尺"); Check("朋友打的傷害算數", foe.dead || foe.hp < 200, $"{foe.hp:0}"); P.TestLook(Quaternion.LookRotation(f.transform.position - P.transform.position).eulerAngles.y, 8); yield return W(.4f); yield return Shot("n1_host");
        float h0 = f.hp; f.Damage(40, foe, f.Chest, Vector3.forward); yield return W(1.2f); Check("朋友受傷會回報", f.hp < h0 - 5, $"{h0:0}→{f.hp:0}"); var g = G.Recruit(Fac.Zhi, 2); G.testHole = true; G.Collapse(G_Site("保定").segs.First(G.Fits)); yield return W(5); t0 = Time.realtimeSinceStartup; bool got6 = false; while (Coop.AnyFriend && Time.realtimeSinceStartup - t0 < 40) { var k6 = Pickup.All.FirstOrDefault(k => k && k.gear < 0 && k.w.Id == 6 && k.spent); if (k6 && !got6) { yield return W(1.5f); yield return Shot("n4_loot"); got6 = k6 && P.Take(k6); } yield return null; } Check("朋友撿走了地上的東西", !gift); Check("朋友丟的東西房主撿得到", got6); Check("朋友離開後收乾淨", !Coop.AnyFriend && Coop.Count == 0); Coop.Stop(); Check("關得了房間", !Coop.On);
    }
    IEnumerator PartGuest()      // 多人連線的朋友
    {
        yield return W(1); P.maxHp = P.hp = 150; float t0 = Time.realtimeSinceStartup; while (!Coop.Guest && Time.realtimeSinceStartup - t0 < 90) { if (Web.On) Coop.JoinRoom(Room.Invite); else Coop.Join("127.0.0.1"); yield return W(1); } Check("連得上房主", Coop.Guest); if (!Coop.Guest) yield break; yield return W(2); HUD.Close();
        var host = Coop.Puppets.FirstOrDefault(n => n.netHost); Check("看得到房主", host && Vector3.Distance(host.transform.position, P.transform.position) < 12); var foe = Coop.Puppets.FirstOrDefault(n => n.fac == Fac.Bandit); Check("看得到敵人", foe);
        if (host) { P.TestLook(Quaternion.LookRotation(host.transform.position - P.transform.position).eulerAngles.y, 8); yield return W(.3f); yield return Shot("n2_guest"); } if (foe) for (int i = 0; i < 4; i++) { foe.Damage(60, P, foe.Chest, Vector3.forward); yield return W(.3f); } yield return W(.5f); Check("敵人倒下兩邊一致", !foe || foe.dead || foe.hp < 5);
        P.Teleport(P.transform.position + Vector3.right * 6); yield return W(1); t0 = Time.realtimeSinceStartup; while (P.hp > 148 && Time.realtimeSinceStartup - t0 < 14) yield return null; Check("房主那邊挨的打會痛", P.hp < 148, $"{P.hp:0}"); yield return W(2); var rider = Coop.Puppets.FirstOrDefault(n => n.Mounted); Check("看得到騎馬的士兵", rider); yield return Shot("n3_guest"); Check("在朋友的世界不能存檔", !G.Save()); t0 = Time.realtimeSinceStartup; while (G.holes.Count == 0 && Time.realtimeSinceStartup - t0 < 6) yield return null; Check("城牆缺口跟房主一樣", G.holes.Count == 1 && G.holes[0].site.name == "保定" && G.holes[0].heap);
        bool Boss() => Coop.Puppets.Any(n => n.Known == "蔣中正" && n.title == "總司令蔣中正" && n.transform.position.y > -50); Check("看得到蔣中正", Boss()); var here = P.transform.position; P.Teleport(here + new Vector3(330, 0, 0)); yield return W(3); Check("走遠了就收掉", !Boss()); P.Teleport(here); t0 = Time.realtimeSinceStartup; while (!Boss() && Time.realtimeSinceStartup - t0 < 5) yield return null; Check("走回來又看得到蔣中正", Boss(), $"{Time.realtimeSinceStartup - t0:0.0} 秒"); yield return Shot("n6_boss");
        Pickup Net(int id) => Pickup.All.FirstOrDefault(k => k && k.net && k.Id == id); t0 = Time.realtimeSinceStartup; while (!Net(103) && Time.realtimeSinceStartup - t0 < 6) yield return null; var g0 = Net(103); Check("看得到房主地上的東西", g0);
        if (g0) { P.Teleport(g0.transform.position + Vector3.right); P.TestLook(270, 20); yield return W(.8f); yield return Shot("n5_loot"); P.Take(g0); yield return W(1); Check("撿得起來，地上就沒了", P.HasGear(3) && !Net(103) && Coop.Gained.Contains(103)); }
        P.bag.Add(6); P.DropItem(2, P.bag.LastIndexOf(6)); yield return W(1); Check("丟在地上，兩邊都看得到", Net(6) && !P.bag.Contains(6) && Coop.Given.Contains(6)); t0 = Time.realtimeSinceStartup; while (Net(6) && Time.realtimeSinceStartup - t0 < 10) yield return null; Check("房主撿走後這邊也消失", !Net(6));
        P.bag.Add(8); int all = Pickup.All.Count; P.Discard(2, P.bag.LastIndexOf(8)); yield return W(.6f); Check("刪除不會留在地上", !P.bag.Contains(8) && !Net(8) && Pickup.All.Count == all);
        Coop.Leave("離開"); yield return W(.5f); P.bag.Clear(); P.bag.Add(6); P.Settle(new System.Collections.Generic.List<int> { 103 }, new System.Collections.Generic.List<int> { 6 }); Check("帶回撿到的、送出的不會重複", P.bag.Count == 1 && P.bag[0] == 103 && Pickup.All.Count(k => k && k.net) == 0, string.Join(",", P.bag)); Check("離開後替身清掉", !Coop.On && !Actor.All.OfType<Npc>().Any(n => n.net));
    }

    IEnumerator PartRoster()      // 老兵名冊：名字、戰功、隊長、重傷、陣亡、撫卹、存檔
    {
        yield return W(.5f); HUD.Close(); World.Hour = 10; P.maxHp = P.hp = 1e6f; G.money = 9000; G.skill[2] = 12; P.Teleport(Wild()); yield return W(1); for (int k = 0; k <= Game.SlotCount; k++) foreach (var x in new[] { "", ".bak", ".tmp" }) File.Delete(Game.SlotPath(k) + x);
        G.party.Clear(); for (int i = 0; i < 30; i++) G.Recruit(i < 20 ? Fac.Zhi : Fac.Feng, i % 7 == 0 ? 1 : 0); yield return W(.5f); var names = G.party.Select(n => G.MateName(n.unit)).ToList(); Check("人人有名有姓", names.All(x => x.Length >= 2) && names.Distinct().Count() > 22, string.Join("、", names.Take(4)));
        Check("籍貫是自己那一派的地方", G.party.All(n => World.Sites[G.MateOf(n.unit)[2]].home == (Fac)n.unit[0])); var a = G.party[0]; for (int i = 0; i < 12; i++) { var f = G.Soldier(Fac.Bandit, a.transform.position + a.transform.forward * 4, null); f.Damage(9999, a, f.Chest, Vector3.forward); } yield return null; Check("殺敵算在本人頭上", G.MateOf(a.unit)[3] == 12 && a.title == G.MateName(a.unit), $"{G.MateOf(a.unit)[3]} {a.title}");
        float h0 = a.maxHp; int m0 = G.money; Check("提拔隊長", G.Promote(a) && a.maxHp > h0 * 1.25f && G.money == m0 - Game.CaptainCost && a.title.StartsWith("隊長")); G.Promote(G.party[1]); G.Promote(G.party[2]); Check("最多三名隊長", !G.Promote(G.party[3]) && G.Captains == 3); HUD.OpenParty(); yield return W(.3f); yield return Shot("r1_party"); G.Roster(); yield return W(.2f); yield return Shot("r2_roster"); Check("名冊排頭是隊長", HUD.OptionAt(1).Contains("【隊長】") && HUD.OptionAt(1).Contains("殺敵 12")); HUD.Choose(1); yield return W(.2f); yield return Shot("r3_man"); HUD.Close();
        string nm = G.MateName(a.unit); foreach (var n in G.party.Skip(6).ToList()) n.Damage(9999, null, n.Chest, Vector3.forward); yield return null; Check("倒下的不是重傷就是陣亡", G.ward.Count + G.fallen.Count == 24 && G.ward.Count > 1 && G.fallen.Count > 8, $"重傷 {G.ward.Count} 陣亡 {G.fallen.Count}"); G.day += 2; Check("拖著不撫卹，軍心下降", G.Spirit <= -10, $"{G.Spirit}");
        G.slot = 3; int w0 = G.ward.Count, d0 = G.fallen.Count; G.Save(); G.fallen.Clear(); G.ward.Clear(); G.Load(3); yield return W(.5f); var b = G.party.FirstOrDefault(n => n.unit != null && G.MateName(n.unit) == nm); Check("名冊跟著存檔", b && G.MateOf(b.unit)[3] == 12 && Game.IsCaptain(b) && b.maxHp > h0 * 1.25f && G.ward.Count == w0 && G.fallen.Count == d0 && G.Captains == 3, $"{nm} {b} 重傷 {G.ward.Count}/{w0} 陣亡 {G.fallen.Count}/{d0} 隊長 {G.Captains}");
        G.Roster(); Pick("陣亡名冊"); yield return W(.2f); yield return Shot("r4_fallen"); int r0 = World.Sites.Sum(s => s.recruits), s0 = G.Spirit; Pick("全部撫卹"); Check("撫卹後家鄉多了願意投軍的人、軍心回升", G.Unpaid == 0 && World.Sites.Sum(s => s.recruits) >= r0 && G.Spirit > 0, $"{s0}→{G.Spirit}"); HUD.Close();
        int p0 = G.party.Count; World.Hour = 23.99f; float t0 = Time.time; int day = G.day; while (G.day == day && Time.time - t0 < 20) yield return null; Check("傷兵養好歸隊", G.ward.Count == 0 && G.party.Count >= p0 + w0, $"{p0}→{G.party.Count}"); var old = G.party.Last(n => n.unit != null); p0 = G.party.Count; Check("老兵可以回鄉", G.Retire(old) && G.party.Count == p0 - 1); HUD.Close();
        G.Save(); int men0 = G.party.Count; string js = File.ReadAllText(Game.SlotPath(3)); foreach (var f in new[] { "mates", "stashMates", "guardMates", "fallen", "hurt", "hurtMates", "hurtBack", "kin", "deeds", "gov", "plot", "govUnits", "govMates", "rails" }) js = System.Text.RegularExpressions.Regex.Replace(js, ",?\"" + f + "\":\\[[^\\]]*\\]", ""); foreach (var f in new[] { "karma", "mood", "fates" }) js = System.Text.RegularExpressions.Regex.Replace(js, ",?\"" + f + "\":-?\\d+", ""); bool cut = !js.Contains("\"mates\"") && !js.Contains("\"rails\"") && !js.Contains("\"karma\""); File.WriteAllText(Game.SlotPath(3), js); G.Load(3); yield return W(.5f);
        Check("以前的存檔讀得進來，弟兄補上名字", cut && G.party.Count == men0 && G.party.Where(n => n.unit != null).All(n => G.MateName(n.unit).Length >= 2) && G.fallen.Count == 0 && G.rails.Count == 0 && G.karma == 0 && World.Sites.All(s => s.gov == 0), $"{men0}→{G.party.Count} {cut}");
        for (int k = 0; k <= Game.SlotCount; k++) foreach (var x in new[] { "", ".bak", ".tmp" }) File.Delete(Game.SlotPath(k) + x);
    }

    IEnumerator PartMorale()      // 士氣：動搖、潰逃、收攏、帶隊官、繞後、高地、會戰裡的比例
    {
        yield return W(.5f); HUD.Close(); World.Hour = 10; P.maxHp = P.hp = 1e7f; G.skill[2] = 20; var o = Wild(); P.Teleport(o); yield return W(1); foreach (var a in Actor.All.OfType<Npc>().ToArray()) Destroy(a.gameObject); G.party.Clear(); yield return null; G.rel[(int)Fac.Bandit] = -80;
        var l = new List<Npc>(); for (int i = 0; i < 12; i++) { var n = G.Soldier(Fac.Bandit, World.At(o.x + i % 6 * 2, o.z + 30 + i / 6 * 2), null); n.transform.rotation = Quaternion.identity; l.Add(n); } l[0].chief = true; yield return W(.3f); float v0 = l[5].nerve; l[5].Damage(1, P, l[5].Chest, Vector3.forward); float back = v0 - l[5].nerve; l[6].transform.rotation = Quaternion.LookRotation(P.transform.position - l[6].transform.position); v0 = l[6].nerve; l[6].Damage(1, P, l[6].Chest, Vector3.forward); Check("背後挨打比正面更嚇人", back > (v0 - l[6].nerve) * 2 && back > 5, $"{back:0} {v0 - l[6].nerve:0}");
        l[0].Damage(9999, P, l[0].Chest, Vector3.forward); Check("帶隊官倒下全隊動搖", l.Skip(1).Average(n => n.nerve) < 48, $"{l.Skip(1).Average(n => n.nerve):0}"); for (int i = 1; i < 5; i++) l[i].Damage(9999, P, l[i].Chest, Vector3.forward); yield return W(.6f); int run = l.Count(n => n && !n.dead && n.Fleeing); var q0 = l.Where(n => n && n.Fleeing).ToDictionary(n => n, n => Flat(n.transform.position, P.transform.position)); Check("撐不住的人掉頭就跑", run >= 3, $"{run}/7"); yield return Shot("m1_rout"); yield return W(3); Check("越跑越遠", q0.Count(k => k.Key && Flat(k.Key.transform.position, P.transform.position) > k.Value + 8) >= q0.Count * .7f, $"{q0.Count}"); foreach (var n in l) if (n) Destroy(n.gameObject); yield return null;
        P.Teleport(o); for (int i = 0; i < 24; i++) G.Recruit(Fac.Zhi, i % 3 == 0 ? 1 : 0); foreach (var n in G.party) n.JumpTo(o + new Vector3(Random.Range(-9f, 9f), 0, Random.Range(-9f, 9f))); yield return W(1); foreach (var n in G.party) n.Spook(200); yield return W(.3f); int f0 = G.party.Count(n => n.Fleeing); G.Command(7, Game.Follow); Check("叫一聲就收攏", f0 > 18 && G.party.All(n => !n.Fleeing), $"{f0}"); foreach (var n in G.party) n.nerve = 70;
        var foes = new List<Npc>(); for (int i = 0; i < 8; i++) { var n = G.Soldier(Fac.Bandit, World.At(o.x - 7 + i * 2, o.z + 85), null); n.maxHp = n.hp = 1e6f; n.enabled = false; foes.Add(n); } HUD.OpenLive(); yield return W(.3f); yield return Shot("m2_ring"); HUD.Order(9); Check("繞後只派騎兵", G.mode[2] == Game.GoTo && G.mode[0] != Game.GoTo && G.mode[1] != Game.GoTo); var sp = G.spot[2]; Check("繞到側面", Mathf.Abs(sp.x - o.x) > 20, $"{sp.x - o.x:0},{sp.z - o.z:0}"); Time.timeScale = 4; float t0 = Time.time; while (G.mode[2] != Game.Charge && Time.time - t0 < 40) yield return null; Time.timeScale = 1; Check("到位後自動衝鋒", G.mode[2] == Game.Charge, $"{Time.time - t0:0} 秒 離 {Flat(G.squadAt[2], sp):0}"); yield return Shot("m3_flank");
        G.squadAt[1] = o; bool hill = false; for (int i = 0; i < 12 && !hill; i++) { var c = Wild(i * 90 - 500, i * 60 - 300); P.Teleport(c); foreach (var n in G.party) n.JumpTo(c + new Vector3(Random.Range(-6f, 6f), 0, Random.Range(-6f, 6f))); yield return W(.7f); hill = G.HighGround(2); } Check("找得到高地", hill && G.mode[1] == Game.GoTo && G.spot[1].y > World.H(G.squadAt[1].x, G.squadAt[1].z), $"{G.spot[1].y - G.squadAt[1].y:0.0}"); foreach (var n in foes) if (n) Destroy(n.gameObject);
        // 一場野戰：潰逃的人占多少
        foreach (var n in G.party.ToArray()) Destroy(n.gameObject); G.party.Clear(); yield return null; G.battle = null; Game.SetWarPublic(Fac.Zhi, Fac.Wan); G.StartBattle(Fac.Zhi, Fac.Wan, null, 1); var g = G.battle; g.asked = true; P.Teleport(g.pos + Vector3.Cross(g.dir, Vector3.up) * 60); HUD.Close(); int r0 = G.Routs, all = g.ra + g.rb; Time.timeScale = 5; t0 = Time.time; g.muster = 3; while (G.battle == g && Time.time - t0 < 330) { if (Time.time - t0 > 45 && Time.time - t0 < 45.4f) yield return Shot("m4_battle"); yield return null; } Time.timeScale = 1; int gone = all - g.Na - g.Nb; Check("會戰裡有人潰逃，但不是一哄而散", G.Routs - r0 > all * .03f && G.Routs - r0 < all * .8f, $"{G.Routs - r0} 人次 / {all} 人，{Time.time - t0:0} 秒，剩 {g.Na}/{g.Nb}，結束 {G.battle != g}");
    }

    IEnumerator PartChoice()      // 兩難：每個選項都能選、有後果、過幾個月有下文、村民會記得、存檔
    {
        yield return W(.5f); HUD.Close(); World.Hour = 10; P.maxHp = P.hp = 1e6f; G.skill[2] = 20; Game.testEcho = true; for (int k = 0; k <= Game.SlotCount; k++) foreach (var x in new[] { "", ".bak", ".tmp" }) File.Delete(Game.SlotPath(k) + x);
        int seen = 0; for (int d = 1; d < 40; d += 3) { G.day = d; seen += World.Sites.Count(s => s.kind == SiteKind.Village && G.KnotAt(s, false) >= 0); } G.day = 1; Check("很多村子有事要你拿主意", seen > World.Sites.Count(s => s.kind == SiteKind.Village) * 4, $"{seen}");
        var v = World.Sites.First(s => s.kind == SiteKind.Village && G.KnotAt(s, false) >= 0 && s.owner != Fac.Japan); G.Load(v, true); P.Teleport(v.Pos + new Vector3(8, 0, -8)); yield return W(1); var el = Actor.All.OfType<Npc>().First(n => n.role == Role.Elder && n.site == v); G.Talk(el); yield return W(.2f); yield return Shot("c1_elder"); Pick("任務：" + G.KnotName(el.site)); yield return W(.2f); yield return Shot("c2_knot"); HUD.Close();
        var town = World.Sites.First(s => s.kind == SiteKind.Town && s.Size >= 1 && Factions.Warlord(s.owner)); for (int i = 0; i < 6; i++) G.Recruit(Fac.Zhi); yield return W(.3f); int bad = 0; for (int k = 0; k < 8; k++) for (int c = 0; c < 3; c++) { if (k == 0 && c == 2) continue; G.money = 2000; var s = k == 1 || k == 2 || k == 4 || k == 6 ? town : v; int n0 = G.deeds.Count; if (!G.Decide(k, c, s) || G.deeds.Count != n0 + 1 || HUD.LastTitle == null) { bad++; log.Add($"INFO 選項 {k}-{c} 失敗"); } HUD.Close(); } Check("二十三個選項都能選", bad == 0); Check("名聲會變", G.karma != 0, $"{G.karma} {Game.KarmaWord(G.karma)}");
        int due = G.deeds.Count(d => d[5] == 0); G.day += 6; float t0 = Time.time; int told = 0; bool shot = false; while ((G.deeds.Any(d => d[5] == 0) || HUD.LastTitle == "往事") && Time.time - t0 < 60) { if (HUD.LastTitle == "往事") { told++; if (!shot) { shot = true; yield return Shot("c3_echo"); } HUD.Close(); foreach (var a in Actor.All.OfType<Npc>().Where(n => n.questTarget).ToArray()) Destroy(a.gameObject); } yield return null; } Check("每件事都有下文", told == due && due > 14, $"{told}/{due}");
        G.deeds.Clear(); G.karma = 0; G.money = 500; G.Decide(0, 0, v); HUD.Close(); G.Talk(el); Check("得罪了村民就招不到精兵", HUD.Find("精兵") < 0 && HUD.Find("賠禮") >= 0); Pick("賠禮"); Check("賠禮之後和好", G.Regard(v) >= 10 && HUD.Find("賠禮") < 0, $"{G.Regard(v)}"); HUD.Close(); G.slot = 3; G.karma = 33; G.mood = -4; G.Save(); G.karma = G.mood = 0; G.deeds.Clear(); G.Load(3); yield return W(.3f); Check("決定和名聲跟著存檔", G.karma == 33 && G.mood == -4 && G.deeds.Count == 2 && G.deeds[0][5] == 0); G.PastMenu(); yield return W(.2f); yield return Shot("c4_past"); HUD.Close();
        G.deeds.Clear(); P.Teleport(v.Pos + new Vector3(8, 0, -8)); yield return W(.8f); foreach (var n in G.party) n.dmgMul = 20; float r0 = G.rel[(int)v.owner]; Check("可以動手趕走催糧隊", G.Decide(0, 2, v) && G.quest == Game.Quest.Stand && G.cast.Count == 6); HUD.Close(); yield return W(.5f); foreach (var c in G.cast) if (c) c.JumpTo(v.Pos + new Vector3(Random.Range(10f, 18f), 0, Random.Range(10f, 18f))); Time.timeScale = 3; t0 = Time.time; while (G.quest == Game.Quest.Stand && Time.time - t0 < 90) yield return null; Time.timeScale = 1; Check("打贏了才算數", G.quest == Game.Quest.None && G.deeds.Count == 1 && G.rel[(int)v.owner] < r0 - 15 && G.Regard(v) >= 15, $"{Time.time - t0:0} 秒 {r0:0}→{G.rel[(int)v.owner]:0}");
        for (int k = 0; k <= Game.SlotCount; k++) foreach (var x in new[] { "", ".bak", ".tmp" }) File.Delete(Game.SlotPath(k) + x);
    }

    IEnumerator PartReign()      // 縣長、叛變、鐵路、結局、存檔
    {
        yield return W(.5f); HUD.Close(); World.Hour = 10; P.maxHp = P.hp = 1e6f; G.skill[2] = 20; for (int k = 0; k <= Game.SlotCount; k++) foreach (var x in new[] { "", ".bak", ".tmp" }) File.Delete(Game.SlotPath(k) + x); G.money = 9000; for (int i = 0; i < 6; i++) G.Recruit(Fac.Zhi); G.MateOf(G.party[2].unit)[3] = 30;
        string[] own = { "北京", "天津", "濟南", "洛陽", "開封", "徐州" }; foreach (var n in own) { G.Capture(G_Site(n), Fac.Player); HUD.Close(); } G.LordMenu(); yield return W(.2f); yield return Shot("g1_lord"); var bj = G_Site("北京"); var tj = G_Site("天津"); int i0 = G.Income; Pick("派縣長"); yield return W(.2f); yield return Shot("g2_gov"); HUD.Close();
        G.Appoint(bj, 2); int i1 = G.Income; G.Appoint(bj, 1); int i2 = G.Income; Check("能吏收得多、清官收得少", i1 > i0 && i2 < i0, $"{i0} 能吏 {i1} 清官 {i2}"); var man = G.party[2]; string nm = G.MateName(man.unit); int c0 = G.party.Count; G.Appoint(tj, 3, man); Check("老部下去當縣長", tj.gov == 3 && G.party.Count == c0 - 1);
        float l0 = bj.loyalty = 40; G.money = 9000; World.Hour = 23.99f; int day = G.day; float t0 = Time.time; while (G.day == day && Time.time - t0 < 20) yield return null; Check("清官讓民心上升", bj.loyalty >= l0 + 5, $"{l0:0}→{bj.loyalty:0}"); World.Hour = 10;
        int a = World.Sites.IndexOf(bj), b = World.Sites.IndexOf(tj), jn = World.Sites.IndexOf(G_Site("濟南")); Check("規劃得出鐵路", G.RailPlans().Count >= 6); G.money = 3000; i0 = G.Income; Check("動工", G.Lay(a, b) && G.Lay(b, jn) && G.money == 1800 && G.RailPay == 0); G.day += 3; Check("三個月後通車有收入", G.RailPay == 70 && G.Income >= i0 + 70); Check("轉一次車也到得了", G.Reachable(a).Contains(jn)); P.Teleport(bj.Pos + new Vector3(8, 0, -8)); yield return W(1.2f); foreach (var n in Actor.All.OfType<Npc>()) if (n.target is Player) n.target = null; HUD.OpenMap(6); yield return W(.3f); yield return Shot("g3_map"); HUD.Close();
        G.Stars0(); bool rode = G.Ride(jn); yield return W(1.2f); Check("搭火車全隊一起到", rode && Flat(P.transform.position, G_Site("濟南").Pos) < 40 && G.party.Where(n => n.unit != null).All(n => Flat(n.transform.position, P.transform.position) < 40)); G.Capture(tj, Fac.Zhi); HUD.Close(); Check("城丟了鐵路就停駛、老部下有下落", G.RailPay == 0 && tj.gov == 0 && (G.ward.Any(h => G.MateName(h.unit) == nm) || G.fallen.Count > 0));
        var zz = G_Site("開封"); G.Suspect(zz); G.LordMenu(); Check("密報排在最前面", HUD.OptionAt(0).Contains("密報")); HUD.Choose(0); yield return W(.2f); yield return Shot("g4_plot"); HUD.Close(); G.slot = 3; G.Appoint(G_Site("洛陽"), 3, G.party.First(n => n.unit != null)); string gm = G.MateName(G_Site("洛陽").govUnit); G.Suspect(zz); G.Save(); G.rails.Clear(); bj.gov = 0; zz.plot = 0; G.Load(3); yield return W(.4f); Check("縣長、鐵路、密報跟著存檔", G.rails.Count == 2 && bj.gov == 1 && zz.plot > 0 && G_Site("洛陽").gov == 3 && G.MateName(G_Site("洛陽").govUnit) == gm);
        HUD.Quiet(); G.Suspect(zz); Check("密報用大警報", HUD.AlarmSite == zz && HUD.AlarmText.Contains("私通"), HUD.AlarmText); yield return W(.3f); yield return Shot("g4_tip"); for (int k = 0; k < Game.WorkKinds; k++) zz.def[k] = 0; float r0 = Game.Steady(zz); zz.def[Game.Barrack] = zz.def[Game.Drill] = Game.WorkMax; Check("工事升滿，叛變機會剩三分之一", r0 == 1 && Mathf.Abs(Game.Steady(zz) - 1 / 3f) < .01f, $"{Game.Steady(zz):0.00}"); HUD.Quiet(); G.Rebel(zz); Check("失守警報寫出原因", HUD.AlarmText.Contains("失守") && HUD.AlarmBody.Contains("叛變"), HUD.AlarmBody); yield return W(.3f); yield return Shot("g4_lost"); HUD.Quiet(); { var fz = G_Site("上海"); foreach (var x in G.armies) { x.n = 0; x.wait = 1e6f; } P.Teleport(bj.Pos + new Vector3(8, 0, -8)); yield return W(1); if (fz.live) G.Unload(fz); fz.owner = fz.home == Fac.Zhi ? Fac.Feng : Fac.Zhi; fz.fief = true; var fo = fz.owner; for (int i = 0; i < 60; i++) { fz.hold = 0; G.SimTick(); } Check("封地不會被原主直接收回", fz.owner == fo, Factions.Name[(int)fz.owner]); fz.fief = false; for (int i = 0; i < 60 && fz.owner == fo; i++) { fz.hold = 0; G.SimTick(); } log.Add($"INFO 不是封地的話：{Factions.Name[(int)fz.owner]}"); } HUD.Close(); Check("叛變就換了旗", zz.owner != Fac.Player && zz.plot == 0, Factions.Name[(int)zz.owner]); G.Capture(tj, Fac.Player); G.Capture(zz, Fac.Player); HUD.Close(); foreach (var n in own) G_Site(n).loyalty = 80; G.money = 800; Check("割據和下野可以選、統一還不行", G.FateOpen(1) && G.FateOpen(3) && !G.FateOpen(0) && !G.FateOpen(2)); G.Fate(3); yield return W(.2f); yield return Shot("g5_fate"); Check("結局頁寫到弟兄", HUD.LastTitle.Contains("下野歸隱") && G.FateText(3).Contains("掃墓")); HUD.Close();
        for (int k = 0; k <= Game.SlotCount; k++) foreach (var x in new[] { "", ".bak", ".tmp" }) File.Delete(Game.SlotPath(k) + x);
    }

    IEnumerator PartVoice()      // 聲音：小販、戲、遠方砲聲、方言
    {
        yield return W(.5f); HUD.Close(); P.maxHp = P.hp = 1e6f; foreach (var n in new[] { "opera", "hawkiron", "hawkdrum", "hawkclap", "hawkbell", "farboom" }) Check("有聲音檔 " + n, Sfx.Get(n) && Sfx.Get(n).length > 1); var c = G_Site("北京"); World.Hour = 10; G.Load(c, true); P.Teleport(c.Pos + new Vector3(8, 0, -14)); var heard = new List<string>(); Sfx.Heard = (n, p, v) => heard.Add(n); Time.timeScale = 4; float t0 = Time.time; while (G.Hawks == 0 && Time.time - t0 < 90) yield return null; Time.timeScale = 1; yield return W(.15f); yield return Shot("v1_hawker"); Check("城裡有小販叫賣", G.Hawks > 0 && heard.Any(n => n.StartsWith("hawk")) && HUD.Says > 0, $"{Time.time - t0:0} 秒");
        World.Hour = 19; if (c.tavern.HasValue) P.Teleport(c.tavern.Value); yield return W(3); Check("傍晚茶樓有戲", G.Opera); P.Teleport(Wild()); World.Hour = 12; Time.timeScale = 3; yield return new WaitForSeconds(9); Check("離開就聽不到", !G.Opera); Game.SetWarPublic(Fac.Zhi, Fac.Wan); G.battle = null; G.StartBattle(Fac.Zhi, Fac.Wan, null); G.battle.pos = P.transform.position + Vector3.forward * 600; G.battle.asked = true; G.battle.muster = 0; yield return new WaitForSeconds(20); Time.timeScale = 1; Check("遠方有砲聲", G.FarGuns > 0 && heard.Contains("farboom"), $"{G.FarGuns}"); G.battle = null; Sfx.Heard = null;
        for (int i = 0; i < 6; i++) G.Recruit(i < 3 ? Fac.Feng : Fac.Yue); yield return W(.6f); G.Command(7, Game.Charge); yield return W(.2f); yield return Shot("v2_cry"); Check("喊自己的家鄉話", HUD.Says > 0 && Game.Cry(G.party.First(n => n.unit != null && n.unit[0] == (int)Fac.Feng), 0) != Game.Cry(G.party.First(n => n.unit != null && n.unit[0] == (int)Fac.Yue), 0));
    }

    IEnumerator PartWarlord()      // 兵工廠、稅源、借款、兵變、模式存檔、來歷
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; for (int k = 0; k <= Game.SlotCount; k++) foreach (var x in new[] { "", ".bak", ".tmp" }) File.Delete(Game.SlotPath(k) + x);
        var of = OfficerOf(Fac.Zhi); G.Talk(of); Check("首領有來歷可問", HUD.Find("來歷") >= 0); Pick("來歷"); yield return W(.2f); yield return Shot("w1_ruler"); HUD.Close(); Check("每一派都有出身經歷", Factions.Past.Length == Factions.Nations.Length && Factions.Past.All(x => x.Length > 5));
        Check("四座兵工廠都在地圖上", World.Sites.Count(s => Game.ArsenalAt(s) != null) == 4); var sy = G_Site("瀋陽"); float f0 = Game.Forge(Fac.Feng); Check("有兵工廠的派系火力高", f0 > 1 && Game.Forge(Fac.Gui) == 1, $"{f0}");
        G.Capture(sy, Fac.Player); HUD.Close(); G.money = 5000; int r0 = P.reserve[2]; World.Hour = 23.99f; float t0 = Time.time; int day = G.day; while (G.day == day && Time.time - t0 < 20) yield return null; Check("佔下兵工廠每月送子彈", P.reserve[2] >= r0 + 60, $"{r0}→{P.reserve[2]}"); Check("鐵路有收入", G.DuesAll(2) >= 25);
        float l0 = sy.loyalty; int m0 = G.money; Check("借得到款", G.Borrow(0) && G.money == m0 + 1000 && G.Debt == 1000 && sy.loyalty < l0); int i0 = G.Interest; G.rule = 1; Check("史實模式利息加倍、糧彈要錢", G.Interest == i0 * 2 && i0 == 50); G.Borrow(0); G.Borrow(0); Check("同一國最多借三千", !G.Borrow(0) && G.Debt == 3000); G.Repay(0); Check("可以還款", G.Debt == 2000);
        G.slot = 3; G.Save(); G.rule = 0; for (int i = 0; i < 4; i++) G.debt[i] = 0; G.Load(3); yield return null; Check("模式和欠款跟著存檔", G.rule == 1 && G.Debt == 2000);
        G.party.Clear(); for (int i = 0; i < 10; i++) G.Recruit(Fac.Feng); yield return W(.3f); int k0 = G.Mutiny(); yield return null; Check("欠餉會有人倒戈", k0 == 4 && G.party.Count == 6 && Actor.All.OfType<Npc>().Count(n => n.fac == Fac.Bandit && Flat(n.transform.position, P.transform.position) < 60) >= 4); yield return Shot("w2_mutiny");
        G.NewMenu(); Pick("模式"); Check("開新遊戲可以選模式", HUD.Find("史實") >= 0); yield return W(.2f); yield return Shot("w3_mode"); Pick("存檔 2"); HUD.FaceDone(); HUD.Close(); Check("新遊戲是史實模式、沒有欠款", G.rule == 1 && G.Debt == 0); var rider = G.Recruit(Fac.Feng, 2); yield return W(.5f); P.TestLook(Quaternion.LookRotation(rider.transform.position - P.transform.position).eulerAngles.y, 6); yield return Shot("w4_guard");
        for (int k = 0; k <= Game.SlotCount; k++) foreach (var x in new[] { "", ".bak", ".tmp" }) File.Delete(Game.SlotPath(k) + x);
    }

    IEnumerator PartGuide()      // 新手指引、選單分類、掉落物發光、設定、木刺傷馬
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; G.testGuide = true; G.step = 0; var home = G_Site("青石村"); var mine = Horse.All.First(h => h && h.owned); P.Teleport(mine.transform.position + new Vector3(16, 0, 6)); P.TestLook(Quaternion.LookRotation(mine.transform.position - P.transform.position).eulerAngles.y, 6); yield return W(.8f);
        Check("一開始指向自己的馬", G.Guiding && G.RouteTarget.HasValue && Flat(G.RouteTarget.Value, mine.transform.position) < 2); yield return Shot("g1_horse"); P.Ride(mine); yield return W(1.8f); var elder = Actor.All.OfType<Npc>().First(n => n.role == Role.Elder && n.site == home); Check("上馬後改指村長", G.step == 1 && Flat(G.RouteTarget.Value, elder.transform.position) < 2.5f, $"步驟 {G.step}"); P.Dismount(false);
        G.SetWaypoint(home.Pos + Vector3.right * 90); Check("自己標的地點優先", !G.Guiding); G.SetWaypoint(null); G.money = 500; G.Talk(elder); var k = Enumerable.Range(0, HUD.OptionCount).Select(i => Game.Sort(HUD.OptionAt(i))).ToArray(); Check("賺錢在前、花錢在後、其他最後", k.SequenceEqual(k.OrderBy(x => x)) && k.Contains(0) && k.Contains(1), string.Join("", k)); yield return W(.2f); yield return Shot("g2_talk"); HUD.Close();
        var o = Wild(); P.Teleport(o); yield return W(1); var a = Pickup.Drop(Weapon.Rifle, o + new Vector3(-3, 0, 7)); var b = Pickup.DropItem(Item.GearBase + 2, o + new Vector3(0, 0, 7)); var c = Pickup.Drop(Weapon.All.First(w => w.tier == 2), o + new Vector3(4, 0, 9)); var e = Pickup.Drop(Weapon.All.First(w => w.tier == 1), o + new Vector3(2, 0, 6)); P.TestLook(0, 8); yield return W(.8f);
        Check("每件掉落物都有光", new[] { a, b, c, e }.All(x => x.GetComponentsInChildren<Glow>().Length == 1)); yield return Shot("g3_glow"); World.Hour = 22; yield return W(.8f); yield return Shot("g4_night"); World.Hour = 10; foreach (var x in new[] { a, b, c, e }) Destroy(x.gameObject);
        // 木刺：慢慢走沒事，衝過去會傷馬
        var wall = G_Site("瀋陽"); var stake = Art.Spawn("Spikes", o + Vector3.forward * 25, 0, null, true); Trap.Lay(stake, wall, Trap.Stake, Vector3.right); var h = Horse.Make(o, 0, true); yield return null; P.Ride(h); h.speed = 10; float hp0 = h.hp; P.testRide = true; P.TestLook(0, 8); float t0 = Time.time; while (Time.time - t0 < 5 && h && !h.dead && h.hp >= hp0) yield return null; P.testRide = false; Check("騎馬衝過木刺會受傷", !h || h.dead || h.hp < hp0 - 15, h ? $"{hp0:0}→{h.hp:0}" : "馬死了"); if (P.horse) P.Dismount(false); Destroy(stake);
        // 設定
        int fps(int f, float s) => Mathf.RoundToInt(f / s); foreach (int q in new[] { 0, 1, 2 }) { Opt.Set(Opt.Shade, q); yield return W(.6f); int f0 = Time.frameCount; float r0 = Time.realtimeSinceStartup; yield return W(1); log.Add($"DIAG 陰影 {q}：{fps(Time.frameCount - f0, Time.realtimeSinceStartup - r0)} fps"); yield return Shot("g5_shade" + q); }
        Opt.Menu(() => HUD.Close()); Check("設定有戰場人數", HUD.Find("戰場人數") >= 0 && (Web.On || HUD.Find("陰影") >= 0)); yield return W(.2f); yield return Shot("g6_opt"); int n0 = Opt.Scale(24); Pick("戰場人數"); Check("人數調得動", Opt.Scale(24) > n0 && HUD.LastTitle == "設定", $"{n0}→{Opt.Scale(24)}"); Opt.Set(Opt.Men, 1); HUD.Close();
        HUD.Intro(); yield return W(.2f); yield return Shot("g7_intro"); HUD.Close(); P.maxHp = 150; P.hp = 30; yield return W(.3f); yield return Shot("g8_low");
    }

    IEnumerator PartLadder()      // 攻城木梯：扛、架、爬、推倒、從裡面開門
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; var s = G_Site("瀋陽"); foreach (var u in G.party) if (u) Destroy(u.gameObject); G.party.Clear(); Ladder.Scaled = Ladder.Topped = 0; float shut = -1;
        G.StartBattle(Fac.Jin, Fac.Feng, s); var b = G.battle; P.Teleport(s.Pos + b.dir * (s.half + 60)); Time.timeScale = 2; yield return new WaitForSeconds(4); if (HUD.LastTitle != null) Pick("幫助晉系"); Check("城外擺好木梯", Ladder.All.Count >= Web.Pick(3, 2, 1), $"{Ladder.All.Count} 架"); b.muster = 1; var side = Vector3.Cross(Vector3.up, b.dir);
        P.Place(World.At(s.Pos.x + b.dir.x * (s.half + 34) + side.x * 40, s.Pos.z + b.dir.z * (s.half + 34) + side.z * 40)); P.TestLook(Quaternion.LookRotation(-b.dir - side * .7f).eulerAngles.y, 6); yield return Shot("l0_field"); bool carried = false, up = false, on = false; float t0 = Time.time; Time.timeScale = 3; int shot = 0;
        while (Time.time - t0 < 110 && G.battle == b && !(Ladder.Scaled >= 4 && on)) { carried |= Ladder.All.Any(l => l.Moving); up |= Ladder.All.Any(l => l.Up); on |= Ladder.Topped > 0; if (shut < 0 && !G.Shut) shut = Time.time - t0; if (shot == 0 && carried) { shot = 1; var l = Ladder.All.First(q => q.Moving); P.Place(l.transform.position + side * 7 + b.dir * 4); P.TestLook(Quaternion.LookRotation(l.transform.position - P.transform.position).eulerAngles.y, 6); yield return W(.4f); yield return Shot("l1_carry"); } if (shot == 1 && Ladder.All.Any(q => q.Up && q.Climbed)) { shot = 2; var l = Ladder.All.First(q => q.Up && q.Climbed); P.Place(l.Foot + b.dir * 9 + side * 6); P.TestLook(Quaternion.LookRotation(l.Foot - P.transform.position).eulerAngles.y, -8); yield return W(.3f); yield return Shot("l2_climb"); } yield return null; }
        Check("有人扛梯子、架起來、爬上城牆", carried && up && on && Ladder.Scaled >= 4, $"扛 {carried} 立 {up} 站上牆 {Ladder.Topped} 爬 {Ladder.Scaled} 次 花 {Time.time - t0:0} 秒 城門在第 {shut:0} 秒破"); foreach (var u in b.ua.Where(n => n && !n.dead).Take(4)) log.Add("DIAG " + u.Doing);
        // 推倒：梯子上的人會摔
        if (G.battle == b && G.Shut) { var l = Ladder.All.FirstOrDefault(q => q.Up); float t1 = Time.time; while (l == null && Time.time - t1 < 30) { yield return null; l = Ladder.All.FirstOrDefault(q => q.Up); } if (l) { l.Topple(); t1 = Time.time; while (!l.Down && Time.time - t1 < 6) yield return null; Check("梯子推得倒", l.Down); } else Check("梯子推得倒", false, "沒有立著的梯子"); }
        t0 = Time.time; bool inside = false, broke = false; while (Time.time - t0 < 90 && G.battle == b && !broke) { inside |= b.ua.Any(n => n && !n.dead && !n.onWall && Game.Within(s, n.transform.position)); broke = !G.Shut; yield return null; } log.Add($"DIAG 翻進城 {inside} 門開 {broke} 門耐久 {(G.gates.Count > 0 ? G.MainGate.hp : 0):0} 剩 {b.Na} 對 {b.Nb}"); Time.timeScale = 1;
        // 玩家自己：扛、架、爬
        G.StopBattle(); HUD.Close(); yield return W(.3f); Check("打完梯子收掉", Ladder.All.Count == 0); foreach (var n in Actor.All.OfType<Npc>().Where(n => n.fac == Fac.Jin && Flat(n.transform.position, s.Pos) < 200).ToArray()) Destroy(n.gameObject); G.DeclareWar(s.owner); P.Teleport(s.Pos + Vector3.forward * (s.half + 40)); yield return W(.3f); Check("自己帶兵也有梯子", G.Assault(s)); float t2 = Time.time; while (Ladder.All.Count == 0 && Time.time - t2 < 8) yield return null; HUD.Close(); foreach (var n in Actor.All.OfType<Npc>().Where(n => n.fac == s.owner && Flat(n.transform.position, s.Pos) < 200).ToArray()) Destroy(n.gameObject);
        if (Ladder.All.Count > 0)
        {
            var l = Ladder.All[0]; P.Place(l.transform.position + l.transform.up * 3 + Vector3.up * .2f); yield return W(.3f); yield return null; Check("提示可以扛梯子", P.prompt != null && P.prompt.Contains("扛起"), P.prompt); P.TestUse(); yield return W(.3f); Check("玩家扛起梯子", P.hauling == l); P.Place(l.Foot + l.dir * 2); yield return W(.3f); yield return null; P.TestUse(); yield return W(2.6f); Check("玩家架起梯子", l.Up && !P.hauling, $"{l.Up}"); P.Place(l.Foot + l.dir * .4f); yield return W(.3f); yield return null; P.TestUse(); P.testWalk = true;
            var joints=P.Suit.GetComponentsInChildren<Transform>(true);
            Transform Bone(string key)=>joints.First(t=>t.name==key);
            var lh=Bone("hand_l");var rh=Bone("hand_r");var lf=Bone("foot_l");var rf=Bone("foot_r");
            float begin=Time.time, hmin=1,hmax=-1,fmin=1,fmax=-1; int frames=0;
            while(Time.time-begin<1.6f){
                yield return null;
                if(!P.rung || !P.Suit.OnLadder)continue;
                float h=lh.position.y-rh.position.y, f=lf.position.y-rf.position.y;
                hmin=Mathf.Min(hmin,h);hmax=Mathf.Max(hmax,h);fmin=Mathf.Min(fmin,f);fmax=Mathf.Max(fmax,f);frames++;
            }
            Check("爬梯雙手輪流上舉",frames>3 && hmin<-.1f && hmax>.1f,$"{frames} 幀 左減右 {hmin:F3} 至 {hmax:F3} m");
            Check("爬梯雙腳輪流抬起",fmin<-.05f && fmax>.05f,$"左減右 {fmin:F3} 至 {fmax:F3} m");
            P.TestLook(Quaternion.LookRotation(-l.dir).eulerAngles.y, -5); yield return Shot("l3_player"); t2 = Time.time; while (P.rung && Time.time - t2 < 6) yield return null; P.testWalk = false; yield return W(.4f); Check("玩家爬上城牆", Game.OnRampart(P.transform.position) && !P.dead, $"高 {P.transform.position.y - s.Pos.y:0.0}"); P.TestLook(Quaternion.LookRotation(l.dir).eulerAngles.y, 24); yield return Shot("l4_top");
        }
        G.StopBattle();
        // 被炸飛
        var o = Wild(); P.Teleport(o); yield return W(.8f); var foe = Npc.Make("Bandit", Fac.Bandit, o + Vector3.forward * 12, Weapon.Rifle); foe.hp = 20; yield return W(.3f); var at = foe.transform.position; Boom.Blast(at + new Vector3(.8f, .3f, 0), 4.6f, 105, 0, null); float top = 0, t3 = Time.time; while (Time.time - t3 < 2.5f) { if (foe) top = Mathf.Max(top, foe.transform.position.y - at.y); yield return null; } Check("炸死的人會飛出去再落地", foe && top > .5f && Mathf.Abs(foe.transform.position.y - World.H(foe.transform.position.x, foe.transform.position.z)) < .5f, foe ? $"飛高 {top:0.0} 遠 {Flat(foe.transform.position, at):0.0}" : "不見了");
    }

    IEnumerator PartRescue()      // 兩百多人混戰時倒下：多久被扛起來、扛起來多久開始跑、撐不撐得住
    {
        yield return W(.5f); World.Hour = 10; HUD.Close(); G.skill[2] = 30; var o = Wild(); P.Teleport(o); G.money = 99999; yield return W(.5f); Wipe(); float worst = 0, slow = 0; int kept = 0, swaps = 0; const int Rounds = 4;
        for (int r = 0; r < Rounds; r++)
        {
            foreach (var u in G.party.ToArray()) if (u) Destroy(u.gameObject); G.party.Clear(); Wipe(); P.Teleport(o); yield return null; for (int i = 0; i < 40; i++) { var u = G.Recruit(Fac.Zhi); u.JumpTo(World.At(o.x + (i % 10 - 5) * 2, o.z - 5 - i / 10 * 2)); } Game.SetWarPublic(Fac.Player, Fac.Bandit); Game.SetWarPublic(Fac.Wan, Fac.Bandit);
            for (int i = 0; i < 24; i++) { var f = Npc.Make("Bandit", Fac.Bandit, World.At(o.x + (i % 12 - 6) * 2.4f, o.z + 20 + i / 12 * 3), i % 2 == 0 ? Weapon.Rifle : Weapon.Dadao); f.squad = true; } for (int i = 0; i < 90; i++) { var f = G.Soldier(Fac.Wan, World.At(o.x + 60 + i % 15 * 2, o.z - 60 + i / 15 * 3), null); f.march = World.At(o.x - 300 + i * 7, o.z + 260); }
            yield return W(1.5f); P.maxHp = P.hp = 100; P.Unsafe(); var hit = Actor.All.OfType<Npc>().First(n => n.fac == Fac.Bandit && !n.dead); P.Damage(9999, hit, P.Chest, Vector3.forward); float t0 = Time.time; var at = P.transform.position; while (Time.time - t0 < 15 && !G.Carried) yield return null; float up = Time.time - t0; var who = G.carrier; at = P.transform.position; float t1 = Time.time; while (Time.time - t1 < 12 && Flat(P.transform.position, at) < 4) yield return null; float go = Time.time - t1; if (r == 0) yield return Shot("rs_smoke"); while (Time.time - t1 < 8 && G.Down) yield return null; if (who && !who.dead) kept++; else swaps++; worst = Mathf.Max(worst, up); slow = Mathf.Max(slow, go); log.Add($"INFO 第 {r + 1} 次：{up:0.0} 秒扛起、再 {go:0.0} 秒跑出四公尺，八秒後扛的人{(who && !who.dead ? "還在" : "倒了")}"); G.Revive(); HUD.Close(); yield return W(.3f);
        }
        Check("倒下後很快有人扛起來", worst < 5, $"最慢 {worst:0.0} 秒"); Check("扛起來馬上就跑", slow < 1.6f, $"最慢 {slow:0.0} 秒"); Check("扛的人大多撐得住", kept >= Rounds - 1, $"{kept}/{Rounds}"); Check("有煙幕掩護", Game.Smokes > 0); P.maxHp = P.hp = 1e6f;
    }
    IEnumerator PartTrench()      // 壕溝戰場
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; HUD.Close(); Check("有壕溝戰場", World.Digs.Count == 3 && World.Digs.All(d => d.slots.All(s => s.Count >= 14)), string.Join("、", World.Digs.Select(d => $"{World.FieldName[d.field]} {d.slots[0].Count}/{d.slots[1].Count}"))); var np = new UnityEngine.AI.NavMeshPath();
        foreach (var d in World.Digs) { int ok = 0, all = 0; foreach (var l in d.slots) foreach (var q in l) { all++; if (World.OnNav(q, 1.3f, out var u) && Mathf.Abs(u.y - q.y) < .7f && World.OnNav(World.At(d.c.x + d.ax.x * 62, d.c.y + d.ax.y * 62), 8, out var v) && UnityEngine.AI.NavMesh.CalculatePath(u, v, -1, np) && np.status == UnityEngine.AI.NavMeshPathStatus.PathComplete) ok++; } Check($"{World.FieldName[d.field]}的射擊位都走得到", ok >= all * .95f, $"{ok}/{all}"); }
        var dg = World.Digs[0]; var ax = dg.Axis; var al = new Vector3(dg.al.x, 0, dg.al.y); var c = World.At(dg.c.x, dg.c.y); IEnumerator See(string n, Vector3 at, Vector3 to, float pitch) { at.y = Mathf.Max(at.y, World.H(at.x, at.z) + .2f); P.Place(at); P.TestLook(Quaternion.LookRotation(to - at).eulerAngles.y, pitch); yield return W(1.3f); HUD.ClearLog(); yield return Shot(n); }
        P.Teleport(c); yield return W(1); var s0 = dg.slots[0][dg.slots[0].Count / 2]; yield return See("tr_in", s0 + Vector3.up * .2f, s0 + al * 5, 6); yield return See("tr_over", s0 + ax * 6 + al * 3 + Vector3.up * 1.5f, c, 14); yield return See("tr_mid", c + al * 20 + Vector3.up * .5f, c - al * 10 + ax * 10, 8);
        P.Place(s0 + ax * 1.1f - Vector3.up * .35f); yield return W(.4f); float y0 = P.transform.position.y; P.TestLook(Quaternion.LookRotation(al).eulerAngles.y, 5); P.testWalk = true; float t0 = Time.time, top = y0; while (Time.time - t0 < 14 && top < y0 + 1) { top = Mathf.Max(top, P.transform.position.y); yield return null; } P.testWalk = false; Check("玩家在壕溝裡走得動、走得出來", top >= y0 + 1, $"高 {top - y0:0.0}");
        Wipe(); yield return null; Game.SetWarPublic(Fac.Zhi, Fac.Wan); G.StartBattle(Fac.Zhi, Fac.Wan, null, 1); var b = G.battle; b.pos = c; b.dir = ax; b.asked = true; P.Teleport(c + al * 52); for (int q = 0; q < 40 && !b.live; q++) yield return W(.25f); b.ra = b.rb = 14; b.muster = 14; Time.timeScale = Web.On ? 1 : 4; yield return new WaitForSeconds(13); int inside = b.ua.Concat(b.ub).Count(n => n && !n.dead && n.dug.HasValue && Flat(n.transform.position, n.dug.Value) < 1.6f), men = b.ua.Concat(b.ub).Count(n => n && !n.dead); Check("開戰前士兵進壕溝就位", inside >= men * .6f, $"{inside}/{men}"); log.Add("DIAG 就位 " + string.Join("；", b.ua.Concat(b.ub).Where(n => n && !n.dead).GroupBy(n => (n.Mounted ? "騎馬" : n.gun ? "砲手" : n.dug.HasValue ? "有位" : "沒位") + (n.dug.HasValue ? $"差{Flat(n.transform.position, n.dug.Value) / 4:0}" : "")).Select(q => q.Key + "×" + q.Count()))); foreach (var n in b.ua.Concat(b.ub).Where(n => n && n.dug.HasValue && Flat(n.transform.position, n.dug.Value) > 3).Take(4)) log.Add("DIAG " + n.Doing); Time.timeScale = 1; HUD.Close(); var s1 = dg.slots[0][dg.slots[0].Count / 3]; yield return See("tr_ready", s1 + al * 6 + ax * 5 + Vector3.up * 1.4f, s1 - al * 6, 10); P.Teleport(c + al * 52);
        int c0 = Game.Charges; Time.timeScale = 6; t0 = Time.time; bool shot = false; int na = b.Na, nb = b.Nb; while (G.battle == b && Time.time - t0 < 500) { if (!shot && Game.Charges > c0) { shot = true; yield return new WaitForSeconds(3); Time.timeScale = 1; yield return See("tr_charge", c + al * 26 + Vector3.up * 1.5f, c, 8); P.Teleport(c + al * 52); Time.timeScale = 6; } yield return null; } Time.timeScale = 1; if (G.battle == b) foreach (var u in b.ua.Take(5).Concat(b.ub.Take(5))) if (u) log.Add("DIAG " + u.Doing); Check("吹哨衝鋒", Game.Charges - c0 >= 2, $"{Game.Charges - c0} 次"); Check("壕溝戰打得完", G.battle != b, $"{Time.time - t0:0} 秒 {na}:{nb} → {b.Na}:{b.Nb}"); G.battle = null;
    }
    static Vector3 Side(int i) => new Vector3(i * 1.6f - 6, 0, i % 2 * 1.5f);
    IEnumerator PartBunker()      // 碉堡據點
    {
        yield return W(.5f); World.Hour = 10; P.maxHp = P.hp = 1e6f; var sites = World.Sites.Where(s => s.Pill).ToList(); string bad = ""; foreach (var s in sites) { int n = Bunker.All.Count(b => b.site == s); if (n < 4 || !Bunker.All.Any(b => b.site == s && b.big)) bad += $" {s.name}{n}"; }
        Check("十一個據點都有碉堡", sites.Count == 11 && Bunker.All.Count >= 54, $"{sites.Count} 個據點 {Bunker.All.Count} 座{bad}");
        var y = G_Site("雁門關"); G.StopBattle(); G.declared[(int)y.owner] = true; G.rel[(int)y.owner] = -80; var big = Bunker.All.First(b => b.site == y && b.big); var small = Bunker.All.First(b => b.site == y && !b.big); P.Teleport(y.Pos + new Vector3(3, 0, 5)); G.Load(y, true); yield return W(.5f); int men = Bunker.All.Where(b => b.site == y).Sum(b => b.men.Count); Check("守軍進了碉堡", men >= 8, $"{men} 人，全部 {y.garrison.Count}");
        P.Teleport(big.transform.position + big.transform.forward * 26); P.TestLook(big.transform.eulerAngles.y + 180, 4); yield return W(.8f); Check("靠近會提示", HUD.Log.Any(q => q.Contains("碉堡"))); yield return Shot("bk_front"); float hurtBy = 0, hpWas = P.hp, tw = Time.time; while (Time.time - tw < 7) { hurtBy += Mathf.Max(0, hpWas - P.hp); hpWas = P.hp; yield return null; } Check("守軍從射口打得到你", hurtBy > 0, $"共扣 {hurtBy:0}");
        P.Place(big.Door + Vector3.up * .2f - big.transform.forward * 5 + big.transform.right * 3); P.TestLook(big.transform.eulerAngles.y - 20, 8); yield return Shot("bk_back"); P.Teleport(small.transform.position + small.transform.forward * 9 + small.transform.right * 4); P.TestLook(small.transform.eulerAngles.y + 204, 8); yield return Shot("bk_small"); P.Place(small.transform.position + Vector3.up * .3f - small.transform.forward * .8f); P.TestLook(small.transform.eulerAngles.y, 2); yield return Shot("bk_in");
        var m0 = small.men.Where(n => n && !n.dead).ToList(); float hp0 = small.hp; int blown = Bunker.Blown; P.Place(small.transform.position - small.transform.forward * 14); Boom.Blast(small.transform.position + small.transform.forward * 3.4f, 6.2f, 170, 95, P); bool hurt = small.hp < hp0 && !small.Broken; for (int i = 0; i < 9 && !small.Broken; i++) Boom.Blast(small.transform.position + small.transform.forward * 3.2f, 3.4f, 70, 340, P); yield return W(.4f);
        Check("手榴彈炸得傷、反坦克手雷炸得掉", hurt && small.Broken && Bunker.Blown == blown + 1); Check("碉堡裡的人一起陣亡", m0.Count > 0 && m0.All(n => !n || n.dead), $"{m0.Count}"); P.TestLook(small.transform.eulerAngles.y, 8); yield return W(2); yield return Shot("bk_ruin");
        // 屋頂走得上去
        P.Place(big.transform.TransformPoint(new Vector3(-5.2f, .3f, -4.72f))); P.TestLook(big.transform.eulerAngles.y + 90, 5); P.testWalk = true; float t1 = Time.time, top = 0; while (Time.time - t1 < 4 && top < 2.9f) { top = Mathf.Max(top, P.transform.position.y - big.transform.position.y); yield return null; } P.testWalk = false; Check("走石階上得了碉堡屋頂", top > 2.9f, $"高 {top:0.0}");
        // 從後門走進去、弟兄會丟手榴彈
        var s2 = Bunker.All.First(b => b.site == y && !b.big && !b.Broken); foreach (var n in y.npcs) if (n) n.enabled = false; P.Teleport(s2.Door); P.Place(s2.Door + Vector3.up * .3f); P.TestLook(s2.transform.eulerAngles.y, 2); P.testWalk = true; t1 = Time.time; float near = 9; while (Time.time - t1 < 4 && near > 1) { near = Mathf.Min(near, Flat(P.transform.position, s2.transform.position)); yield return null; } P.testWalk = false; Check("玩家從後門走得進碉堡", near <= 1, $"離中心 {near:0.0}"); yield return Shot("bk_in"); foreach (var n in y.npcs) if (n) n.enabled = true;
        G.money = 99999; P.Teleport(s2.transform.position + s2.transform.forward * 30); for (int i = 0; i < 8; i++) { var n = G.Recruit(Fac.Zhi, 0); n.Arm(Weapon.Rifle); n.hp = n.maxHp = 1e5f; n.JumpTo(s2.transform.position + s2.transform.forward * 17 + Side(i)); } foreach (var m in s2.men) if (m && !m.dead) m.maxHp = m.hp = 1e6f; int thrown = Bomb.Thrown; G.order = Game.Charge; float b0 = Bunker.All.Where(b => b.site == y).Sum(b => b.hp); Time.timeScale = 3; t1 = Time.time; while (Time.time - t1 < 45 && Bunker.All.Where(b => b.site == y).Sum(b => b.hp) > b0 - 150) yield return null; Time.timeScale = 1; Check("弟兄會用手榴彈炸碉堡", Bunker.All.Where(b => b.site == y).Sum(b => b.hp) <= b0 - 150, $"{b0:0}→{Bunker.All.Where(b => b.site == y).Sum(b => b.hp):0} 丟 {Bomb.Thrown - thrown} 碉堡裡還有 {Bunker.All.Where(b => b.site == y).Sum(b => b.men.Count(n => n && !n.dead))} 人 " + string.Join("；", G.party.Where(n => n).Take(4).Select(n => n.Doing))); foreach (var n in G.party.ToArray()) if (n) Destroy(n.gameObject); G.party.Clear();
        G.Unload(y); G.Load(y, true); yield return null; Check("重新進入據點後碉堡修好", !small.Broken && small.gameObject.activeSelf && small.men.Count > 0); for (int k = 0; k <= Game.SlotCount; k++) File.Delete(Game.SlotPath(k));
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
        var keep = G.party.ToList(); G.party.Clear(); foreach (var n in keep) if (n) n.gameObject.SetActive(false); P.Teleport(b.pos + Vector3.Cross(b.dir, Vector3.up) * 70 - b.dir * 20); yield return new WaitForSeconds(3); HUD.Close(); yield return new WaitForSeconds(13); int up = b.ua.Count + b.ub.Count; Check("大軍分批列陣到齊", up > (Opt.Scale(70) + Opt.Scale(46)) && up >= 135, $"場上 {up} 人"); void Close() { var c = Vector3.zero; int k = 0; foreach (var u in b.ua.Concat(b.ub)) if (u && !u.dead) { c += u.transform.position; k++; } c /= Mathf.Max(1, k); P.Teleport(c + Vector3.Cross(b.dir, Vector3.up) * 34); P.TestLook(Quaternion.LookRotation(c - P.transform.position).eulerAngles.y, 12); } Close(); yield return W(.6f); yield return Shot("t4_lines"); yield return Fps("決戰列陣幀率", 30); b.muster = Mathf.Min(b.muster, 1); yield return new WaitForSeconds(14); HUD.Close(); Close(); yield return W(.6f); yield return Shot("t5_clash"); yield return Fps("決戰交戰幀率", 25); for (float w0 = Time.time; b.Na + b.Nb >= na + nb && Time.time - w0 < 40;) yield return null;      /* 壕溝戰要等哨音才會有死傷 */ yield return new WaitForSeconds(3); Check("倒下的由後備補上", b.Na + b.Nb < na + nb && b.ua.Count > 40 && b.ub.Count > 40, $"場上 {b.ua.Count} 對 {b.ub.Count}，總共 {b.Na} 對 {b.Nb}");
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
        P.Ride(mine[0]); Check("趁現在可以把馬騎走", P.horse == mine[0] && mine[0].lent); P.Dismount(false); var first = my.First(k => k); P.Take(first); yield return null; Check("趁現在可以撿裝備", !first); int n1 = my.Count(k => k);
        float t0 = Time.time, some = -1; while (Time.time - t0 < 90 && (my.Any(k => k) || !mine[1].led)) { if (some < 0 && my.Count(k => k) < n1) { some = Time.time - t0; } yield return null; } Time.timeScale = 1; int got = win.Sum(n => n.haul.Count);
        Check("時間到後勝方把武器收走", my.All(k => !k) && got == n1, $"{got}/{n1} 件，第一件在 {some:0} 秒後，全部 {Time.time - t0:0} 秒"); Check("無主的馬被牽走，玩家騎過的沒事", mine[1] && mine[1].led && !mine[1].loose && mine[0] && !mine[0].led); yield return Shot("s1_sweep");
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
        P.Equip(Weapon.Rifle); var gate = G.MainGate; float h0 = gate.hp; for (int i = 0; i < 5; i++) { P.TestFire(gate.transform.position + Vector3.up * 1.6f + gate.transform.forward * .7f); yield return W(.1f); } Check("用槍打得傷城門", gate.hp < h0 - 50 && gate.hp > h0 - 200, $"{h0:0} → {gate.hp:0}");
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

    static IEnumerator Tap(KeyCode k) { Input.FakeDown.Add(k); yield return null; Input.FakeDown.Remove(k); yield return null; }
    /// <summary>自訂按鍵與滾輪：從假的鍵盤滑鼠一路走到遊戲反應。</summary>
    IEnumerator KeyTest()
    {
        var had = (Weapon[])P.slots.Clone(); for (int i = 0; i < 4; i++) P.slots[i] = Weapon.All[i]; P.SetSlot(0); IEnumerator Roll(float y) { Input.FakeWheel = y; yield return null; Input.FakeWheel = 0; yield return W(.2f); }
        yield return Roll(-1); Check("滾輪往下換下一把", P.slot == 1, $"{P.slot}"); yield return Roll(1); yield return Roll(1); Check("滾輪往上換上一把、會繞回去", P.slot == 3, $"{P.slot}"); P.slots[0] = null; yield return Roll(-1); Check("滾輪跳過沒有的武器", P.slot == 1, $"{P.slot}"); P.slots[0] = Weapon.All[0];
        HUD.OpenMap(); yield return null; yield return Roll(-1); Check("開著地圖時滾輪不換武器", P.slot == 1); HUD.Close(); yield return null;
        // 從選單改：庫存 E 改成 K
        G.PauseMenu(); Pick("自訂按鍵"); Check("選單列出所有按鍵", HUD.OptionCount == Keys.All.Length + 2, $"{HUD.OptionCount}"); yield return W(.2f); yield return Shot("n0_keys"); Pick("庫存"); yield return null; yield return null; yield return null; Check("等著按新的鍵", Keys.Waiting); yield return Shot("n0_wait"); yield return Tap(KeyCode.K); Check("改成 K", Keys.At(KeyCode.E) == KeyCode.K && !Keys.Waiting && HUD.LastTitle == "自訂按鍵"); HUD.Close(); yield return null;
        yield return Tap(KeyCode.E); Check("舊的鍵沒反應", !HUD.BagOpen); yield return Tap(KeyCode.K); Check("新的鍵打開庫存", HUD.BagOpen); yield return Tap(KeyCode.K); Check("新的鍵關閉庫存", !HUD.BagOpen);
        // 撞鍵互換、文字跟著換、方向鍵
        Keys.Bind(KeyCode.F, KeyCode.G); Check("撞鍵會互換", Keys.At(KeyCode.F) == KeyCode.G && Keys.At(KeyCode.G) == KeyCode.F); Check("提示文字跟著換", !Lang.Zh || Keys.Text("[F] 上馬") == "[G] 上馬" && Keys.Text("[G] 搶劫路人") == "[F] 搶劫路人" && Keys.Text("（靠近按 F）") == "（靠近按 G）" && Keys.Text("按 F5 會存") == "按 F5 會存", Keys.Text("[F] 上馬，按 F5"));
        Keys.Bind(KeyCode.W, KeyCode.UpArrow); Input.FakeHeld.Add(KeyCode.W); float a0 = Input.GetAxisRaw("Vertical"); Input.FakeHeld.Clear(); Input.FakeHeld.Add(KeyCode.UpArrow); float a1 = Input.GetAxisRaw("Vertical"); Input.FakeHeld.Clear(); Check("前進改到方向鍵", a0 == 0 && a1 == 1, $"{a0} {a1}");
        Keys.Bind(KeyCode.Mouse0, KeyCode.Mouse1); Input.FakeHeld.Add(KeyCode.Mouse1); Check("滑鼠左右鍵互換", Input.GetMouseButton(0) && !Input.GetMouseButton(1)); Input.FakeHeld.Clear();
        string s = Keys.Write(); Keys.Reset(); Check("恢復原狀", Keys.At(KeyCode.E) == KeyCode.E && Keys.Write() == ""); Keys.Read(s); Check("存讀一致", Keys.Write() == s && Keys.At(KeyCode.E) == KeyCode.K, s); Keys.Read("102=103"); Check("壞掉的設定不採用", Keys.At(KeyCode.F) == KeyCode.F); Keys.Reset();
        G.PauseMenu(); Pick("自訂按鍵"); Pick("地圖"); yield return null; yield return null; yield return null; yield return Tap(KeyCode.Escape); Check("Esc 取消不改", !Keys.Waiting && Keys.At(KeyCode.M) == KeyCode.M); HUD.Close(); HUD.ShowHelp(); yield return W(.2f); yield return Shot("n0_help"); HUD.Close(); for (int i = 0; i < 4; i++) P.slots[i] = had[i]; P.SetSlot(Enumerable.Range(0, 4).First(i => had[i] != null));
    }

    /// <summary>用同一場模擬會戰（每秒 26 槍、連打 8 秒）比較舊的播法和新的播法，存成兩個 wav 可以自己聽。</summary>
    void SoundTest()
    {
        const int SR = Sfx.SR, Sec = 10; var r = new System.Random(3); var shots = new List<(float t, float d, bool mg)>(); for (int i = 0; i < 26 * 8; i++) shots.Add(((float)r.NextDouble() * 8, 7 + (float)r.NextDouble() * 85, r.Next(4) == 0)); shots.Sort((x, y) => x.t.CompareTo(y.t)); float lp = 0; var old = new float[SR * 7 / 10]; for (int i = 0; i < old.Length; i++) { float t = i / (float)SR; lp = Mathf.Lerp(lp, (float)r.NextDouble() * 2 - 1, t < .03f ? .9f : .22f); old[i] = Mathf.Clamp(lp * (Mathf.Exp(-t * 28) * 1.6f + Mathf.Exp(-t * 6) * .5f), -1, 1); }
        float[] a = new float[SR * Sec], b = new float[SR * Sec]; void Mix(float[] to, float[] c, float at, float g) { int o = (int)(at * SR); for (int i = 0; i < c.Length && o + i < to.Length; i++) to[o + i] += c[i] * g; } float[] Data(string n) { var c = Sfx.Get(n); var q = new float[c.samples]; c.GetData(q, 0); if (c.frequency == SR) return q; int step = c.frequency / SR; var h = new float[q.Length / step]; for (int i = 0; i < h.Length; i++) { for (int j = 0; j < step; j++) h[i] += q[i * step + j] / step; } return h; }
        int solo = 0, muted = 0, most = 0; var live = new List<float>(); float baseT = Time.time + 1000, bedNow = 0; var war = Data("war"); int k = 0; for (int i = 0; i < SR * Sec; i++) { float t = i / (float)SR; while (k < shots.Count && shots[k].t <= t) { var s = shots[k++]; Mix(a, old, s.t, Mathf.Min(1, 6 / s.d)); string n = Sfx.Pick(s.mg ? "pistol" : "rifle", s.d, false, baseT + s.t, out float v, out float near); if (n == null) { muted++; continue; } solo++; live.RemoveAll(x => x < s.t); live.Add(s.t + Sfx.Get(n).length); most = Mathf.Max(most, live.Count); Mix(b, Data(n), s.t, v * Sfx.guns * Mathf.Min(1, near / s.d)); } bedNow = Mathf.MoveTowards(bedNow, Sfx.Bed * Sfx.guns, .15f / SR); b[i] += war[i % war.Length] * bedNow; }
        var mine = Data(Sfx.Pick("rifle", 0, true, baseT + 5, out float mv, out _)); float Rms(float[] x, int from, int n) { double q = 0; for (int i = from; i < from + n; i++) q += x[i] * x[i]; return Mathf.Sqrt((float)(q / n)); } float Sharp(float[] x) { double hi = 0, al = 1e-9; for (int i = 1; i < x.Length; i++) { hi += (x[i] - x[i - 1]) * (x[i] - x[i - 1]); al += x[i] * x[i]; } return (float)(hi / al); }
        float ra = Rms(a, SR, SR * 7), rb = Rms(b, SR, SR * 7), me = Rms(mine, 0, SR / 10) * mv * Sfx.guns, db = 20 * Mathf.Log10(rb / ra); Check("會戰槍聲比以前小很多", db < -7 && db > -22, $"{db:0.0} 分貝"); Check("還是聽得出在打仗", solo > 25 && rb > .01f, $"單獨響 {solo} 槍、併入背景 {muted} 槍，同時最多 {most} 聲，響度 {rb:0.000}"); Check("沒有以前那麼刺耳", Sharp(b) < Sharp(a) * .6f, $"高頻 {Sharp(a):0.00} → {Sharp(b):0.00}"); Check("自己開槍比整場槍聲清楚", me > rb * 2, $"{me:0.000} 對 {rb:0.000}"); Check("新的不會爆音", b.Max(x => Mathf.Abs(x)) < 1, $"舊 {a.Max(x => Mathf.Abs(x)):0.0} 新 {b.Max(x => Mathf.Abs(x)):0.00}");
        if (Application.platform != RuntimePlatform.WebGLPlayer) foreach (var (n, x) in new[] { ("sound_old", a), ("sound_new", b) }) using (var w = new BinaryWriter(File.Create(Path.Combine(dir, n + ".wav")))) { w.Write(new[] { (byte)82, (byte)73, (byte)70, (byte)70 }); w.Write(36 + x.Length * 2); w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(SR); w.Write(SR * 2); w.Write((short)2); w.Write((short)16); w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(x.Length * 2); foreach (float q in x) w.Write((short)(Mathf.Clamp(q, -1, 1) * 32000)); }
    }

    IEnumerator PartN()
    {
        yield return W(.5f); if (!Web.On) SoundTest(); G.PauseMenu(); Pick("聲音"); yield return W(.2f); yield return Shot("n0_sound"); float g0 = Sfx.guns; Pick("槍聲小一點"); Check("選單調得動槍聲音量", Sfx.guns < g0 && HUD.LastTitle == "聲音", $"{g0} → {Sfx.guns}"); Pick("聲音小一點"); Check("總音量可以調小", Mathf.Abs(Sfx.all - .9f) < .01f); Pick("關閉聲音"); Check("聲音可以整個關掉", Sfx.all == 0 && AudioListener.volume == 0); Pick("打開聲音"); Check("再打開會回到原本的音量", Mathf.Abs(Sfx.all - .9f) < .01f); Sfx.Set(1, g0); HUD.Close(); yield return KeyTest(); var town = World.Sites[0]; P.Teleport(town.Pos + new Vector3(18, 0, -18)); G.Load(town, true); while (town.filling) yield return null; var shop = Role1(town, Role.Merchant); var hs = P.NearHorse; if (!hs) { hs = Horse.Make(P.transform.position + Vector3.right * 2, 0, true); yield return null; }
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
