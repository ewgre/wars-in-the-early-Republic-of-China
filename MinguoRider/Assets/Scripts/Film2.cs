#if !UNITY_WEBGL && !UNITY_ANDROID
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>每日實機影片：一集一兩個場景，同一個場景用好幾個鏡頭拍。-list e1,e2 選集數；名字最後是 u 的是帶介面的遊玩畫面，要另外加 -ui 跑。</summary>
public partial class Film
{
    bool ui; HUD hud;
    IEnumerator Ep(string n) => n switch
    {
        "e1" => E1(), "e1b" => E1b(), "e2" => E2(), "e2b" => E2b(), "e3" => E3(), "e4" => E4(), "e4b" => E4b(), "e5" => E5(), "e5b" => E5b(), "e6" => E6(), "e7" => E7(), "e7b" => E7b(), "e8" => E8(), "e8b" => E8b(), "e8c" => E8c(), "model" => Model(), "e1r" => E1r(), "e9" => E9(), "e9b" => E9b(), "e10" => E10(), "e10b" => E10b(),
        "e11" => E11(), "e12" => E12(), "e20" => E20(), "e13" => E13(), "e13b" => E13b(), "u13" => U13(), "u11" => U11(), "live" => Live(), "y8" => Y8(), "u4" => U4(), "u5" => U5(), "u6" => U6(), "u7" => U7(), "u8" => U8(), "u10" => U10(), _ => throw new Exception("沒有 " + n)
    };

    // ------------------------------------------------------------ 共用
    static Vector3 H(Vector3 p, float up) { p.y = World.H(p.x, p.z) + up; return p; }
    static Quaternion Yaw(float a) => Quaternion.Euler(0, a, 0);
    void Drop(Func<Npc, bool> who) { foreach (var n in Actor.All.OfType<Npc>().Where(who).ToArray()) { G.party.Remove(n); Destroy(n.gameObject); } }
    IEnumerator Enter(Site s, Vector3 at) { P.Teleport(at); G.Load(s, true); while (s.filling) yield return null; yield return Wait(1.5f); }
    List<Npc> Men(int n, Fac f, Vector3 at, int wide = 8, bool horse = false) { G.skill[2] = 30; G.money = 99999; var l = new List<Npc>(); for (int i = 0; i < n; i++) { var x = G.Recruit(f, horse ? 1 : 0); if (!x) continue; x.maxHp = x.hp = 9999; x.JumpTo(World.At(at.x + (i % wide - (wide - 1) / 2f) * (horse ? 2.6f : 1.6f), at.z - i / wide * (horse ? 3.6f : 2))); l.Add(x); } return l; }
    static readonly int[] Outfit = { 1, 4, 8, 11, 14 };
    void Dress(params int[] g) { P.ClearGear(); foreach (int k in g.Length > 0 ? g : Outfit) P.Wear(k); }
    void Pick(string s) { int i = HUD.Find(s); if (i < 0) log.Add($"MISS 選單沒有「{s}」（{HUD.LastTitle}）"); else HUD.Choose(i); }
    Npc Who(Site s, Role r) => Actor.All.OfType<Npc>().FirstOrDefault(n => n.role == r && n.site == s && !n.dead);

    // ------------------------------------------------------------ 第一集：會戰
    IEnumerator E1()
    {
        World.Hour = 8.1f; var o = AutoTest.Wild(120, 60); yield return Fight(Fac.Zhi, Fac.Feng, 3, o, 40); var g = G.battle; g.muster = 0; float bang = .8f; foreach (var n in g.ua) if (n && n.w != null && n.w.ranged && Random.value < .6f) n.Equip(Weapon.All[0]);
        void Bombs(float t, float every) { if (t > bang) { bang = t + Random.Range(every * .6f, every * 1.3f); Bang(G0(o + new Vector3(Random.Range(-22f, 22f), 0, Random.Range(-14f, 14f)), .3f), 4, 45); } }
        Vector3 Front() { var A = g.ua.Where(n => n && !n.dead).Select(n => n.transform.position).ToList(); var B = g.ub.Where(n => n && !n.dead).Select(n => n.transform.position).ToList(); if (A.Count == 0 || B.Count == 0) return o; Vector3 M(List<Vector3> l, Vector3 q) { var c = l.OrderBy(p => (p - q).sqrMagnitude).Take(10).ToList(); return c.Aggregate((x, y) => x + y) / c.Count; } var a0 = M(A, B.Aggregate((x, y) => x + y) / B.Count); return (a0 + M(B, a0)) / 2; }
        for (float w = 0; w < 25; w += Time.deltaTime) { Rush(g); var q = Front(); if (g.ua.Any(n => n && !n.dead && g.ub.Any(m => m && !m.dead && Vector3.Distance(n.transform.position, m.transform.position) < 9))) break; yield return null; }
        var fr = Front(); yield return Roll("1a_clash", 6, t => { Rush(g); fr = Vector3.Lerp(fr, Front(), .02f); float k = S(0, 6, t); Look(H(fr + Yaw(250 + k * 25) * Vector3.forward * (13 - k * 3), 2.1f + k * .8f), H(fr, 1.2f), 52, Mathf.Sin(t * 8) * .3f, 1.15f); Bombs(t, 1); });
        bang = .5f; yield return Roll("1b_sky", 6, t => { float k = S(-1, 6, t); Look(H(o + Yaw(200 + k * 50) * Vector3.forward * 34, 22 - k * 6), H(o, 0), 46); Bombs(t, .7f); });
        bang = 0; void NoHorse() { foreach (var h in Horse.All.Where(h => h.loose || h.dead).ToArray()) Destroy(h.gameObject); } yield return Roll("1c_slow", 5, t => { NoHorse(); if (t < .03f) fr = Front(); fr = Vector3.Lerp(fr, Front(), .02f); Look(H(fr + Yaw(40 + t * 5) * Vector3.forward * 8.5f, 1.5f), H(fr, 1.3f), 46); Bombs(t * 1.5f, 1.4f); }, .35f);
    }
    IEnumerator E1b()
    {
        // 騎兵衝鋒
        World.Hour = 16.2f; var o = AutoTest.Wild(60, 200); Game.SetWarPublic(Fac.Player, Fac.Feng); P.Teleport(o); yield return Wait(.5f); Drop(n => n.site == null); Dress(); var h = Horse.Make(o + Vector3.right, 0, true); yield return null; P.slots[0] = Weapon.All[0]; P.SetSlot(0); P.Ride(h); var l = Men(26, Fac.Feng, o + new Vector3(0, 0, -5), 8, true); yield return Wait(.5f);
        for (int i = 0; i < 26; i++) { var n = Npc.Make("Warlord", Fac.Feng, World.At(o.x + (i % 13 - 6) * 1.9f, o.z + 78 + i / 13 * 2.5f), Weapon.Dadao); n.maxHp = n.hp = 45; } P.TestLook(0, 6); P.testRide = true; foreach (var n in l) n.speedMul = 2.4f; G.order = Game.Charge; yield return Wait(.9f);
        yield return Roll("1d_horse", 6, t => { var p = h.transform.position; float k = S(0, 6, t); Look(H(p + new Vector3(Mathf.Lerp(6, -5, k), 0, Mathf.Lerp(12, 10, k)), Mathf.Lerp(1.1f, 3.4f, k)), p + new Vector3(0, 1.6f, -1.5f), 46, Mathf.Sin(t * 9) * .4f); }); P.testRide = false;
    }

    // ------------------------------------------------------------ 第二集：攻城，弟兄上城牆
    IEnumerator E2()
    {
        World.Hour = 8.3f; var s = Game.SiteOf("南京"); G.StartBattle(Fac.Wan, s.owner == Fac.Wan ? Fac.Zhi : s.owner, s); var g = G.battle; g.asked = true; Hide(true); P.Teleport(s.Pos + g.dir * (s.half + 50)); while (!g.live) yield return null; yield return Wait(1.5f); G.TakeSide(0); var d = g.dir; var r = Side(d); var gate = G.MainGate; var gp = gate.transform.position;
        for (int i = 0; i < 60; i++) g.ua.Add(G.Soldier(Fac.Wan, World.At(gp.x, gp.z) + d * 40, null)); g.muster = 0; int j = 0; foreach (var n in g.ua.Where(n => n && !n.dead)) { var q = gp + d * (30 + j / 12 * 3.2f) + r * ((j % 12 - 5.5f) * 2.2f + Random.Range(-.5f, .5f)); n.JumpTo(World.At(q.x, q.z)); n.ally = true; n.maxHp = n.hp = 500; n.speedMul = 1.2f; j++; } yield return Wait(1); float bang = .6f; bool open = false;
        void Bombs(float t) { if (t > bang) { bang = t + Random.Range(.5f, 1f); Bang(G0(gp + d * Random.Range(6f, 28f) + r * (Random.value < .5f ? -1 : 1) * Random.Range(6f, 16f), .3f), 3, 30); } }
        var top = Game.TopPoint(s, d, 13); yield return Roll("2a_wall", 6, t => { float k = S(0, 6, t); Look(top - d * 2.4f + r * (-3 + k * 5) + Up(2.5f), gp + d * 20 + Up(0), 58, 0, 1.15f); Bombs(t); });
        bang = .3f; yield return Roll("2b_gate", 7, t => { float k = S(0, 7, t); var from = gp + d * Mathf.Lerp(12, 24, k) - r * Mathf.Lerp(9, 11, k); from.y = World.H(from.x, from.z) + Mathf.Lerp(1.4f, 5, k); Look(from, gp + Up(3), 54, Mathf.Sin(t * 8) * .2f); Bombs(t); if (!open && t > 2.6f) { open = true; for (int i = 0; i < 4; i++) Bang(gp + d * 1.3f + r * (i * 1.6f - 2.4f) + Up(1.2f + i % 2), 2, 5); gate.Hit(1e7f, gp + Up(2)); } });
        foreach (var n in g.ua) if (n && !n.dead && Vector3.Distance(n.transform.position, gp) < 50) n.speedMul = 1.5f; { int q = 0; foreach (var n in g.ua.Where(n => n && !n.dead && !n.Mounted).Take(30)) { n.JumpTo(G0(gp - d * (2 - q / 5 * 1.9f) + r * (q % 5 - 2) * 1.25f, 0)); n.speedMul = 1.3f; q++; } } foreach (var h in Horse.All.ToArray()) if (!h.rider) Destroy(h.gameObject); yield return Roll("2c_in", 5, t => { float k = S(0, 5, t); Look(gp - d * (14 + k * 6) + r * 4 + Up(1.7f + k * 3), gp + Up(2), 52); });
    }
    IEnumerator E2b()
    {
        World.Hour = 15.4f; var s = Game.SiteOf("瀋陽"); var z = Vector3.forward; var way = Game.StairWay(s, z, Game.StairAt[0]); G.Capture(s, Fac.Player); HUD.Close(); yield return Enter(s, way[3]); Dress(); var l = Men(16, Fac.Zhi, P.transform.position - z * 3); G.order = Game.Follow; yield return Wait(.6f); P.Place(Game.TopPoint(s, z, 17) - z * .8f); P.TestLook(0, 6);
        var foot = way[3]; var head = way[1]; float t0 = 0; while (t0 < 8 && !l.Any(n => n && n.Climbing)) { t0 += Time.deltaTime; yield return null; }
        yield return Roll("2d_climb", 6, t => { float k = S(0, 6, t); var side = Vector3.Cross(Vector3.up, (way[2] - way[3]).normalized); if (Vector3.Dot(side, z) > 0) side = -side; Look(foot + side * (9 - k * 2) + Up(2 + k * 5), Vector3.Lerp(foot, head, .35f + k * .4f) + Up(.8f), 50); });
        for (float t = 0; t < 14 && l.Count(n => n && n.onWall && !n.Climbing) < 12; t += Time.deltaTime) yield return null; Game.SetWarPublic(Fac.Player, Fac.Bandit);
        for (int i = 0; i < 30; i++) { var n = Npc.Make("Bandit", Fac.Bandit, World.At(s.c.x + 17 + (i % 10 - 4.5f) * 2.2f, s.c.y + s.half + 24 + i / 10 * 3), i % 2 == 0 ? Weapon.Dadao : Weapon.Rifle); n.maxHp = n.hp = 260; } P.slots[2] = Weapon.All[24]; P.SetSlot(2); yield return Wait(1);
        var c = P.transform.position; yield return Roll("2e_top", 6, t => { float k = S(0, 6, t); Look(c + new Vector3(-9 + k * 3, 2.4f, -1.2f), c + new Vector3(5, .2f, 4), 52); });
        yield return Roll("2f_out", 5, t => { float k = S(0, 5, t); Look(c + new Vector3(-4 + k * 6, .6f, 10 + k * 2), c + new Vector3(0, .7f, 0), 44); });
    }

    // ------------------------------------------------------------ 第三集：碉堡
    IEnumerator E3()
    {
        World.Hour = 7.6f; var y = Game.SiteOf("雁門關"); G.declared[(int)y.owner] = true; G.rel[(int)y.owner] = -80; var big = Bunker.All.First(b => b.site == y && b.big); var small = Bunker.All.Where(b => b.site == y && !b.big).OrderByDescending(b => Vector3.Dot(b.transform.position - big.transform.position, big.transform.right)).First(); Dress(); yield return Enter(y, y.Pos + new Vector3(3, 0, 5)); var f = big.transform.forward; var r = big.transform.right; var bp = big.transform.position; Hide(true); P.Teleport(bp + f * 60);
        yield return Roll("3a_fort", 6, t => { float k = S(-1, 6, t); Look(bp + Quaternion.AngleAxis(-40 + k * 55, Vector3.up) * f * (34 - k * 10) + Up(16 - k * 12), bp + Up(1.5f) - f * 4 * (1 - k), 50); });
        P.Teleport(bp + f * 27 - r * 9); var l = new List<Npc>(); for (int i = 0; i < 18; i++) { var n = G.Recruit(Fac.Zhi, 0); if (!n) continue; n.Arm(Weapon.Rifle); n.maxHp = n.hp = 9999; n.JumpTo(G0(bp + f * (18 + i / 9 * 2.4f) + r * (i % 9 - 4) * 1.8f)); n.transform.rotation = Quaternion.LookRotation(-f); l.Add(n); } G.order = Game.Hold; yield return Wait(1.5f);
        yield return Roll("3b_slit", 5, t => { float k = S(0, 5, t); Look(bp + f * (9.5f - k * 2) + r * (4.5f - k * 2) + Up(1.3f), bp + Up(1.7f), 42); });
        G.order = Game.Charge; yield return Roll("3c_attack", 6, t => { float k = S(0, 6, t); Look(bp + f * (25 - k * 3) + r * (5 - k * 3) + Up(1.8f + k), bp + Up(1.6f) + f * 5, 48, Mathf.Sin(t * 8) * .25f); if (t > .8f && l.Count > 0 && (int)(t / 1.1f) != (int)((t - 1f / fps) / 1.1f)) { var n = l[Random.Range(0, l.Count)]; if (n && !n.dead) Bomb.Throw(n, bp + f * 4.5f + r * Random.Range(-4f, 4f), false); } });
        var sp = small.transform.position; var sf = small.transform.forward; var sr = small.transform.right; bool gone = false; Vector3 q0 = sp + sf * 13 + sr * 5; yield return Wait(.4f);
        yield return Roll("3d_blow", 5, t => { Look(H(q0 + sf * t * .5f, 1.6f), sp + Up(1.6f), 46, t > 1.4f && t < 2.2f ? Mathf.Sin(t * 60) * (2.2f - t) : 0); if (!gone && t > 1.4f) { gone = true; Bang(sp + sf * 2 + Up(1), 3, 60); Bang(sp - sf * 1 + Up(2), 3, 60); Bang(sp + sr * 2 + Up(1.4f), 3, 60); small.Hit(99999, P); } }, .6f);
        var in1 = Bunker.All.First(b => b.site == y && !b.big && !b.Broken); foreach (var n in y.npcs) if (n) n.maxHp = n.hp = 9999; var ip = in1.transform.position; var fr = in1.transform.forward; Drop(n => n.follower); for (int i = 0; i < 10; i++) { var n = Npc.Make("Bandit", Fac.Bandit, G0(ip + fr * (22 + i % 3 * 3) + in1.transform.right * (i - 4.5f) * 2), Weapon.Dadao); n.maxHp = n.hp = 120; } P.Teleport(ip + fr * 50); yield return Wait(.5f);
        yield return Roll("3e_inside", 5, t => { float k = S(0, 5, t); Look(ip - fr * (1.5f - k * .3f) + in1.transform.right * (.5f - k * .5f) + Up(1.75f), ip + fr * 14 + Up(1.2f), 60, 0, 1.1f); });
    }

    // ------------------------------------------------------------ 第四集：馬
    IEnumerator E4()
    {
        World.Hour = 7.8f; var o = AutoTest.Wild(60, 200); P.Teleport(o); yield return Wait(1); Drop(n => n.site == null); foreach (var x in Horse.All.ToArray()) Destroy(x.gameObject); yield return null; Horse w = null; for (int i = 0; i < 20 && !w; i++) { P.TestLook(i * 40, 5); w = G.Herd(6); } var herd = Horse.All.Where(x => x && x.Wild).ToList(); for (int i = 0; i < herd.Count; i++) { herd[i].JumpTo(World.At(o.x + (i - 2.5f) * 3.4f, o.z + 16 + i % 2 * 3)); herd[i].transform.rotation = Yaw(70 + i * 25); } yield return Wait(1.2f); Hide(true);
        yield return Roll("4a_wild", 5, t => { float k = S(0, 5, t); Look(H(o + new Vector3(-6 + k * 5, 0, 8), 1.4f), H(o + new Vector3(0, 0, 17), 1.2f), 46); });
        foreach (var x in herd) if (x) { x.transform.rotation = Yaw(90); x.Scare(); } var one = herd.First(x => x); float hx = 0; yield return Roll("4b_run", 5, t => { var c = one.transform.position; var v = one.transform.forward; v.y = 0; v.Normalize(); Look(H(c + v * (3.5f - t * .9f) + Side(v) * 7.5f, 1.5f), c + v * (.8f) + Up(1.1f), 44); if (t > 1.5f && t < 1.55f) foreach (var x in herd) if (x) x.Scare(); });
        foreach (var x in herd) if (x) Destroy(x.gameObject); Hide(false); Dress(); var o2 = AutoTest.Wild(260, 100); P.Teleport(o2); World.Hour = 16.7f; yield return Wait(1); Drop(n => n.site == null); var h = Horse.Make(o2 + Vector3.right, 0, true, new Steed { breed = 2, hp = 90, spd = 95, sta = 90, bty = 95 }); yield return null; P.Ride(h); P.TestLook(0, 6); P.testRide = true; yield return Wait(1.4f);
        yield return Roll("4c_gallop", 6, t => { var p = h.transform.position; float k = S(0, 6, t); Look(H(p + new Vector3(Mathf.Lerp(5.2f, 4.2f, k), 0, Mathf.Lerp(1, 4.5f, k)), 1.05f + k * .4f), p + Up(1.25f), 42); });
        yield return Roll("4d_legs", 4, t => { var p = h.transform.position; Look(H(p + new Vector3(-3, 0, 1.6f), .55f), p + Up(.85f), 44); }, .4f); P.testRide = false; yield return Wait(1);
        // 吹哨
        P.Dismount(false); h.JumpTo(P.transform.position + new Vector3(3, 0, 42)); yield return Wait(.3f); h.Call(); yield return Roll("4e_call", 5.5f, t => { var p = P.transform.position; float k = S(0, 5, t); Look(H(p + new Vector3(-1.1f - k * .8f, 0, -2.6f - k), 1.9f), H(p + new Vector3(1.4f, 0, 10), 1.2f), 46, 0, 1.1f); });
    }
    IEnumerator E4b()
    {
        World.Hour = 9; var s = Game.SiteOf("北京"); yield return Enter(s, s.Pos + new Vector3(18, 0, -18)); G.money = 99999; G.Rooms(s)[0] = 9; G.Rooms(s)[1] = G.Rooms(s)[2] = 3; Steed mare = null, sire = null; for (int i = 0; i < 6; i++) { var k = G.Enroll(new Steed { breed = i % 4, male = i % 2 == 1, coat = i % 4, hp = 70 + i * 3, spd = 75 + i * 3, sta = 70, bty = 80, name = i }, s); if (i == 0) mare = k; if (i == 1) sire = k; } G.Pair(mare, sire, s); G.day++; yield return Wait(1.4f); G.day += 2; yield return Wait(1.4f); G.Unload(s); yield return Enter(s, s.Pos + new Vector3(18, 0, -18)); var man = Who(s, Role.Stable); if (!man) { log.Add("MISS 馬夫"); yield break; } P.Teleport(man.transform.position + Vector3.forward * 20); Hide(true); yield return Wait(1);
        var hs = G.steeds.Where(x => x.obj).Select(x => x.obj).ToList(); log.Add($"INFO 馬廄 {hs.Count} 匹、小馬 {hs.Count(x => x.young)}"); var foal = hs.FirstOrDefault(x => x.young); var c = hs.Count > 0 ? new Vector3(hs.Average(x => x.transform.position.x), 0, hs.Average(x => x.transform.position.z)) : man.transform.position; var to = man.transform.position - c; to.y = 0; var dir = to.sqrMagnitude > 1 ? to.normalized : Vector3.forward;
        yield return Roll("4f_yard", 5, t => { float k = S(0, 5, t); Look(H(c + Quaternion.AngleAxis(-25 + k * 50, Vector3.up) * dir * (10 - k * 2), 2.4f - k * .7f), H(c, 1.1f), 48); });
        if (foal) { var fp = foal.transform.position; yield return Roll("4g_foal", 4.5f, t => { float k = S(0, 4.5f, t); Look(H(fp + Quaternion.AngleAxis(16 + k * 34, Vector3.up) * dir * 3.4f, 1.1f), fp + Up(.8f), 40); }); }
    }

    // ------------------------------------------------------------ 第五集：開車、通緝
    IEnumerator E5()
    {
        World.Hour = 17.1f; var rt0 = Vehicle.Route(AutoTest.Straight(out int e0)); int i0 = Mathf.Max(1, e0 - 6); Vector3 At(int i) => World.At(rt0[Mathf.Clamp(i, 0, rt0.Length - 1)].x, rt0[Mathf.Clamp(i, 0, rt0.Length - 1)].y); var d = (At(i0 + 1) - At(i0)).normalized; P.Teleport(At(i0) + Side(d) * 9); yield return Wait(1); Dress(); var car = Vehicle.Make("Car", At(i0) + Up(.3f), Quaternion.LookRotation(d).eulerAngles.y, false); yield return Wait(.6f);
        // 上車
        P.Teleport(At(i0) + Side(d) * 2.6f); yield return Wait(.3f); P.EnterVehicle(car); int leg = i0; void Steer() { var p = car.transform.position; while (leg < rt0.Length - 2 && Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(At(leg).x, 0, At(leg).z)) < 13) leg++; var to = At(leg) - p; to.y = 0; var f = car.transform.forward; f.y = 0; P.testDrive = new Vector2(1, Mathf.Clamp(Vector3.SignedAngle(f, to, Vector3.up) / 22, -1, 1)); }
        yield return Roll("5a_start", 4.5f, t => { if (t > .5f) Steer(); Look(H(At(i0) + d * 17 - Side(d) * 3.4f, .7f), t < 3 ? car.transform.position + Up(.9f) : car.transform.position + Up(.9f), 38); });
        yield return Roll("5b_chase", 5, t => { Steer(); var p = car.transform.position; var f = car.transform.forward; f.y = 0; f.Normalize(); float k = S(0, 5, t); var from = p - f * (6.5f + k * 3) + Side(f) * (1.5f - k * 3); from.y = Mathf.Max(World.H(from.x, from.z) + .6f, p.y + 1.1f + k * 2.2f); Look(from, p + f * 5 + Up(1), 56, Mathf.Sin(t * 9) * .3f, 1.15f); });
        yield return Roll("5c_wheel", 4, t => { Steer(); var p = car.transform.position; var f = car.transform.forward; var r = Side(f); Look(H(p + f * (6.2f - t * .3f) + r * 2.4f, .7f), p + Up(1), 46, Mathf.Sin(t * 13) * .4f); }); P.testDrive = null; P.ExitVehicle(); yield return Wait(.3f);
    }
    IEnumerator E5b()
    {
        World.Hour = 19.6f; var s = Game.SiteOf("上海"); var o = World.At(s.c.x, s.c.y + s.half * .7f); yield return Enter(s, o); Dress(); P.Teleport(o); P.TestLook(180, 4); P.transform.rotation = Yaw(180); var l = new List<Npc>(); for (int i = 0; i < 12; i++) { var n = Npc.Make("Police", Fac.Police, World.At(o.x + (i % 4 - 1.5f) * 2.1f, o.z + 8 + i / 4 * 2.6f), Weapon.All[0]); n.homeSite = s; l.Add(n); } G.Crime(300, "搶劫"); P.testWalk = true; Input.FakeHeld.Add(KeyCode.LeftShift); yield return Wait(.6f);
        yield return Roll("5d_night", 6, t => { foreach (var n in l) if (n && !n.dead) { n.target = P; n.speedMul = Vector3.Distance(n.transform.position, P.transform.position) < 5 ? 1 : 1.7f; } P.TestLook(180, 4); var p = P.transform.position; float k = S(0, 6, t); Look(p + new Vector3(Mathf.Lerp(2.4f, -1.6f, k), Mathf.Lerp(1.9f, .8f, k), Mathf.Lerp(-6.4f, -4.4f, k)), p + new Vector3(0, 1.2f, 2), 48, Mathf.Sin(t * 10) * .4f, 1.15f); });
        P.testWalk = false; Input.FakeHeld.Clear(); for (int i = 0; i < l.Count; i++) if (l[i]) l[i].JumpTo(P.transform.position + Yaw(i * 30) * Vector3.forward * (4.5f + i % 2)); yield return Wait(.3f); foreach (var n in l) if (n) n.target = P;
        yield return Roll("5e_ring", 4.5f, t => { float k = S(0, 4.5f, t); var p = P.transform.position; Look(p + Yaw(150 + k * 70) * Vector3.forward * (6.5f + k * 1.5f) + Up(3.2f + k * 1.5f), p + Up(.9f), 46, 0, 1.15f); });
        for (int i = 0; i < G.heat.Length; i++) G.heat[i] = 0;
    }

    // ------------------------------------------------------------ 第六集：做生意、出海
    IEnumerator E6()
    {
        World.Hour = 8.8f; var s = Game.SiteOf("廣州"); yield return Enter(s, s.Pos + new Vector3(14, 0, -14)); Hide(true); yield return Roll("6a_shop", 5, t => { float k = S(-1, 5, t); float z = s.c.y - s.half * .62f + k * 9; Look(H(World.At(s.c.x - 3.5f, z), 1.75f), H(World.At(s.c.x + 12, z + 5), 3.1f), 56); });
        yield return Roll("6b_street", 5, t => { float k = S(-1, 5, t); Look(H(World.At(s.c.x + 1.5f, s.c.y - s.half * .75f + k * 26), 1.9f), H(World.At(s.c.x, s.c.y - s.half * .75f + k * 26 + 20), 2.6f), 54); });
        // 商隊
        World.Hour = 16.2f; var rt0 = Vehicle.Route(AutoTest.Straight(out int e0)); Vector3 R(int i) => World.At(rt0[Mathf.Clamp(i, 0, rt0.Length - 1)].x, rt0[Mathf.Clamp(i, 0, rt0.Length - 1)].y); var d = (R(e0 + 3) - R(e0)).normalized; P.Teleport(R(e0) + Side(d) * 30); yield return Wait(1); var tr = new List<Vehicle>(); for (int i = 0; i < 3; i++) tr.Add(Vehicle.Traffic("Truck", AutoTest.Straight(out _), Mathf.Max(0, e0 - i * 2))); yield return Wait(2.2f); var lead = tr[0];
        yield return Roll("6c_convoy", 5, t => { if (!lead) return; var p = lead.transform.position; var f = lead.transform.forward; f.y = 0; f.Normalize(); float k = S(0, 5, t); Look(H(p + f * (13 - k * 5) + Side(f) * (4 + k * 3), 1.2f + k * 1.6f), p + Up(1.2f) - f * 3, 46); });
        // 出海
        World.Hour = 9.4f; Vector2 q = Vector2.zero; float best = -1e9f; for (float x = 900; x < 1900; x += 25) for (float z = -1300; z < -300; z += 25) { float v = -Mathf.Abs(World.Shore(x, z) + 90); if (v > best) { best = v; q = new Vector2(x, z); } } Hide(false); var b = Boat.Make(q, 40, World.Sites[0]); yield return null; Men(12, Fac.Yue, P.transform.position); G.Board(b); b.auto = true; for (float t = 0; t < 4; t += Time.deltaTime) { b.Steer(1, 0, true); yield return null; }
        yield return Roll("6d_sail", 6, t => { b.Steer(1, .15f, true); var p = b.transform.position; p.y = World.Water; var f = b.transform.forward; f.y = 0; f.Normalize(); float k = S(0, 6, t); Look(p + Quaternion.AngleAxis(150 - k * 60, Vector3.up) * f * (19 + k * 14) + Up(1.6f + k * 11), p + Up(4.5f), 52); });
        yield return Roll("6e_deck", 5, t => { b.Steer(1, 0, true); var p = b.transform.position; var f = b.transform.forward; Look(p - f * (7 - t * .3f) + Side(f) * 1.6f + Up(7.4f), p + f * 9 + Up(1.6f), 62, Mathf.Sin(t * 1.4f) * 1.5f, 1.15f); });
    }

    // ------------------------------------------------------------ 第七集：招兵帶兵
    IEnumerator E7()
    {
        World.Hour = 8.2f; var o = AutoTest.Wild(80, -120); P.Teleport(o); yield return Wait(.6f); Drop(n => n.site == null); Dress(); var l = Men(80, Fac.Zhi, o + new Vector3(0, 0, -4), 8); OnFoot(); G.order = Game.Follow; P.TestLook(0, 6); yield return Wait(1); P.testWalk = true; yield return Wait(1.5f);
        yield return Roll("7a_march", 6, t => { var p = P.transform.position; float k = S(0, 6, t); Look(H(p + new Vector3(Mathf.Lerp(3, -9, k), 0, Mathf.Lerp(6, 8, k)), Mathf.Lerp(1, 7.5f, k)), H(p + new Vector3(0, 0, -5 - k * 6), 1), 50); }); P.testWalk = false;
        foreach (var n in G.party) if (n) n.Arm(Weapon.All[33]); G.Command(7, Game.Hold); P.TestLook(0, 6); yield return Wait(1.5f); for (int i = 0; i < 26; i++) { var n = Npc.Make("Bandit", Fac.Bandit, World.At(P.transform.position.x + (i % 13 - 6) * 2.3f, P.transform.position.z + 46 + i / 13 * 4), Weapon.Dadao); n.maxHp = n.hp = 70; } yield return Wait(.8f); var gl = G.party.Where(n => n && !n.dead).Select(n => n.transform.position).ToList(); var c = gl.Count > 0 ? gl.Aggregate((x, y) => x + y) / gl.Count : P.transform.position;
        yield return Roll("7b_line", 6, t => { float k = S(0, 6, t); Look(H(c + new Vector3(-12 + k * 7, 0, 8 - k * 1), 1.7f + k * 1.4f), H(c + new Vector3(1, 0, 0), 1.1f), 48, 0, 1.12f); });
    }
    IEnumerator E7b()
    {
        World.Hour = 16.9f; var o = AutoTest.Wild(-140, 30); P.Teleport(o); yield return Wait(.6f); Drop(n => n.site == null); G.skill[2] = 30; for (int i = 0; i < Mathf.Min(8, G.Heroes.Count()); i++) if (!G.Heroes[i].joined) { try { G.JoinHeroTest(G.Heroes[i]); } catch (Exception x) { log.Add("MISS 夥伴 " + x.Message); } } yield return Wait(.5f); foreach (var h in Horse.All.Where(h => h != P.horse).ToArray()) Destroy(h.gameObject); int j = 0; foreach (var n in G.party.ToArray()) { if (!n) continue; var q = World.At(o.x + (j - (G.party.Count - 1) / 2f) * 1.25f, o.z - Mathf.Abs(j - 3.5f) * .35f); n.JumpTo(q); n.enabled = false; n.transform.position = q; n.transform.rotation = Quaternion.identity; j++; } Hide(true); P.Teleport(o - Vector3.forward * 14); yield return Wait(1);
        yield return Roll("7c_heroes", 6, t => { float k = S(-.4f, 6.2f, t); float x = Mathf.Lerp(-4.2f, 4.2f, k); Look(H(o + new Vector3(x, 0, 3), 1.55f), H(o + new Vector3(x * .92f, 0, -.6f), 1.38f), 40); });
    }

    // ------------------------------------------------------------ 第八集：領地與防禦工事
    IEnumerator E8()
    {
        World.Hour = 9.4f; var s = Game.SiteOf("居庸關"); G.Capture(s, Fac.Player); HUD.Close(); s.def[Game.Spike] = 3; s.def[Game.Mine0] = 3; s.def[Game.Gun] = 2; s.def[Game.Barrack] = 2; yield return Enter(s, s.Pos + new Vector3(0, 0, 8)); Hide(true); var c = s.Pos;
        yield return Roll("8a_fort", 6, t => { float k = S(-1, 6, t); Look(c + Yaw(30 + k * 80) * Vector3.forward * (46 - k * 8) + Up(20 - k * 9), c + Up(2), 48); });
        G.StartBattle(Fac.Zhi, Fac.Player, s); var b = G.battle; b.asked = true; var d = b.dir; var r = Side(d); P.Teleport(s.Pos + d * 6); for (float t = 0; t < 10 && !b.live; t += Time.deltaTime) yield return null; yield return Wait(1); HUD.Close(); Hide(true); b.muster = 0; var tr = Trap.All.Where(t => t).ToList(); log.Add($"INFO 陷阱 {tr.Count} 砲 {AtGun.All.Count}"); var stakes = tr.Where(t => t.kind == Trap.Stake && Vector3.Distance(t.transform.position, c) < 95).OrderBy(t => Vector3.Dot(t.transform.position - c, -d)).FirstOrDefault(); var sp = stakes ? stakes.transform.position : c + d * 45;
        int j = 0; foreach (var n in b.ua) if (n && !n.dead) { var q = c + d * (64 + j / 10 * 3) + r * ((j % 10 - 4.5f) * 2.4f); n.JumpTo(World.At(q.x, q.z)); j++; } float bang = 1;
        yield return Roll("8b_stakes", 6, t => { float k = S(0, 6, t); Look(H(sp - d * 5 + r * (6 - k * 5), .9f + k * .5f), H(sp + d * 12, 1.3f), 48, Mathf.Sin(t * 8) * .2f); if (t > bang) { bang += Random.Range(.6f, 1.1f); var q = c + d * Random.Range(46f, 62f) + r * Random.Range(-12f, 12f); Bang(G0(q, .2f), 4, 120); } });
        var gun = AtGun.All.FirstOrDefault(); if (gun) { var gp = gun.transform.position; var gf = gun.transform.forward; bang = .8f; yield return Roll("8c_gun", 5, t => { float k = S(0, 5, t); Look(H(gp - gf * 4.4f + Side(gf) * (2.6f - k), 1.9f), gp + gf * 9 + Up(1), 48); if (t > bang) { bang += 1.7f; var foe = b.ua.FirstOrDefault(n => n && !n.dead); gun.Shoot((foe ? foe.transform.position : gp + gf * 40) + Up(.5f), P); } }); }
    }

    /// <summary>坐在碉堡裡打重機槍。</summary>
    IEnumerator E8c()
    {
        World.Hour = 9; var s = Game.SiteOf("雁門關"); G.Capture(s, Fac.Player); HUD.Close(); yield return Enter(s, s.Pos + new Vector3(3, 0, 5)); HUD.Close(); var b = Bunker.All.Where(x => x.site == s && !x.big && !x.Broken).OrderByDescending(x => x.Manned ? 1 : 0).First(); var o = b.transform; var f = o.forward; var r = o.right; P.maxHp = P.hp = 1e6f;
        P.Place(o.TransformPoint(0, .1f, 1)); yield return Wait(.5f); P.GunPrompt(); P.TestUse(); yield return Wait(.5f); var foes = new List<Npc>(); for (int i = 0; i < 26; i++) { var q = o.position + f * (44 + i / 9 * 4) + r * ((i % 9 - 4) * 2.6f); foes.Add(Npc.Make("Japan", Fac.Japan, World.At(q.x, q.z), Weapon.Rifle)); } foreach (var n in foes) { n.maxHp = n.hp = 90; n.target = P; } Vector3 aim = default; log.Add("INFO 坐上 " + (P.Emplaced == b));
        void Shoot(float t) { P.hp = P.maxHp; b.belt = 150; var n = foes.Where(x => x && !x.dead).OrderBy(x => Vector3.Distance(x.transform.position, o.position) + Mathf.Abs(Vector3.Dot(x.transform.position - o.position, r)) * .5f).FirstOrDefault(); var to = n ? n.Chest : o.position + f * 50 + Up(1); aim = aim == default ? to : Vector3.Lerp(aim, to, .10f); P.GunAt(aim + r * Mathf.Sin(t * 5) * .6f, t > .4f && t % 1.9f < 1.45f); }
        yield return Roll("8g_mg", 5, t => { float k = S(0, 5, t); Shoot(t); Look(o.TransformPoint(.95f - k * .25f, 1.78f, .25f + k * .15f), o.TransformPoint(-.1f, 1.32f, 3), 52, Mathf.Sin(t * 31) * .12f); });
        foreach (var n in foes) if (n && n.dead) { } for (int i = 0; i < 14; i++) { var q = o.position + f * (40 + i / 7 * 4) + r * ((i % 7 - 3) * 2.6f); var n = Npc.Make("Japan", Fac.Japan, World.At(q.x, q.z), Weapon.Rifle); n.maxHp = n.hp = 90; n.target = P; foes.Add(n); }
        yield return Roll("8h_mgout", 4, t => { float k = S(0, 4, t); Shoot(t); Look(o.TransformPoint(1.7f - k * .5f, 1.75f, 5.6f - k * .7f), o.TransformPoint(0, 1.45f, 2.3f), 44, Mathf.Sin(t * 31) * .12f); });
    }

    // ------------------------------------------------------------ 第九集：戰車與爆破
    IEnumerator E9()
    {
        World.Hour = 16.4f; G.day = 190; var o = AutoTest.Wild(60, 200); yield return Fight(Fac.Japan, Fac.Nra, 2, o, 80); OnFoot(); var g = G.battle; g.muster = 0; foreach (var v in Vehicle.All.ToArray()) Destroy(v.gameObject); yield return null; var tk = new List<Vehicle>(); for (int i = 0; i < 3; i++) tk.Add(Vehicle.Panzer(World.At(o.x + (i - 1) * 12, o.z + 30 + Mathf.Abs(i - 1) * 6), 180, true)); yield return Wait(2); float bang = .4f; var a = tk[0]; bool hit = false; Vector3 ap = a.transform.position;
        yield return Roll("9a_line", 6, t => { float k = S(0, 6, t); var c = tk.Where(v => v).Select(v => v.transform.position).DefaultIfEmpty(o).Aggregate((x, y) => x + y) / Mathf.Max(1, tk.Count(v => v)); Look(H(c + new Vector3(-17 + k * 5, 0, -13), 1.3f + k * 2.6f), H(c, 1.2f), 48, Mathf.Sin(t * 10) * .3f); if (t > bang) { bang += Random.Range(.5f, .9f); Bang(G0(c + new Vector3(Random.Range(-18f, 18f), 0, Random.Range(-14f, 8f)), .3f), 3, 25); } });
        if (a) ap = a.transform.position; yield return Roll("9b_kill", 5, t => { if (a) ap = a.transform.position; Look(H(ap + new Vector3(7.5f - t * .6f, 0, -8), 1.5f), ap + Up(1.3f), 42); if (!hit && t > 1.1f) { hit = true; for (int i = 0; i < 3; i++) Bang(ap + new Vector3(i - 1, 1.2f, 0), 2, 20); for (int i = 0; i < 12 && a && !a.wreck; i++) a.Shelled(340, P); } }, .7f);
    }
    IEnumerator E9b()
    {
        World.Hour = 10.5f; var o = AutoTest.Wild(-200, 60); P.Teleport(o); yield return Wait(.6f); Drop(n => n.site == null); Dress(); Game.SetWarPublic(Fac.Player, Fac.Japan); G.rel[(int)Fac.Japan] = -80;
        // 反坦克砲
        Hide(true); P.Teleport(o + new Vector3(20, 0, -12)); var gun = AtGun.Place(World.At(o.x, o.z), Vector3.forward, Fac.Zhi, null, null); Game.SetWarPublic(Fac.Zhi, Fac.Japan); var v = Vehicle.Panzer(World.At(o.x + 1, o.z + 36), 180, true); yield return Wait(1.5f); OnFoot(); float next = .9f; yield return Roll("9c_atgun", 5, t => { float k = S(0, 5, t); Look(H(o + new Vector3(.9f - k * .5f, 0, -5.2f), 2.3f), H(o + new Vector3(-.1f, 0, 12), 1.0f), 46); foreach (var h in Horse.All.ToArray()) if (h) Destroy(h.gameObject); if (t > next && gun) { next += 1.8f; gun.Shoot((v ? v.transform.position : o + Vector3.forward * 40) + Up(1), P); } }); if (gun) Destroy(gun.gameObject); if (v) Destroy(v.gameObject); Drop(n => n.site == null); yield return null;
        // 噴火兵
        var o2 = o + new Vector3(0, 0, -60); P.Teleport(o2 + new Vector3(0, 0, -20)); yield return Wait(.4f); for (int i = 0; i < 3; i++) { var n = G.Soldier(Fac.Japan, World.At(o2.x + (i - 1) * 4, o2.z + 9), null); n.Arm(Weapon.All[Weapon.Flamer]); n.FuelTank(); n.maxHp = n.hp = 9999; } for (int i = 0; i < 10; i++) { var n = G.Soldier(Fac.Zhi, World.At(o2.x + (i % 5 - 2) * 2.2f, o2.z + 2 - i / 5 * 2.5f), null); n.maxHp = n.hp = 220; } OnFoot(); World.Hour = 17.3f; yield return Wait(.9f);
        yield return Roll("9d_flame", 5, t => { float k = S(0, 5, t); Look(H(o2 + new Vector3(-9 + k * 3, 0, 4 - k * 2), 1.5f), H(o2 + new Vector3(1, 0, 6), 1.2f), 48, Mathf.Sin(t * 9) * .3f); }); Drop(n => n.site == null); yield return null;
        // 自己丟手榴彈
        World.Hour = 9.8f; Hide(false); var o3 = o + new Vector3(60, 0, 0); P.Teleport(o3); P.TestLook(0, 6); P.bombs[0] = 9; P.bombSel = 0; for (int i = 0; i < 9; i++) { var n = G.Soldier(Fac.Bandit, World.At(o3.x + (i % 3 - 1) * 1.6f, o3.z + 27 + i / 3 * 1.7f), null); n.maxHp = n.hp = 40; n.Arm(Weapon.Dadao); } OnFoot(); yield return Wait(.6f); bool threw = false;
        yield return Roll("9e_bomb", 5.5f, t => { P.TestLook(0, 6); if (!threw && t > .4f) { threw = true; P.UseBomb(World.At(o3.x, o3.z + 13)); } float k = S(0, 5.5f, t); Look(H(o3 + new Vector3(1.0f - k * .3f, 0, -3.8f), 2.1f), H(o3 + new Vector3(-.2f, 0, 12), 1.3f), 38); });
    }

    // ------------------------------------------------------------ 第十集：整張大地圖
    IEnumerator E10()
    {
        IEnumerator Fly(string n, string city, float hour, float a0, float a1, float r0, float r1, float h0, float h1, float ty = 3) { World.Hour = hour; var s = Game.SiteOf(city); Hide(true); yield return Enter(s, s.Pos + new Vector3(10, 0, -10)); yield return Roll(n, 4.5f, t => { float k = S(-.8f, 5.2f, t); Look(s.Pos + Yaw(Mathf.Lerp(a0, a1, k)) * Vector3.forward * Mathf.Lerp(r0, r1, k) + Up(Mathf.Lerp(h0, h1, k)), s.Pos + Up(ty), 52); }); }
        yield return Fly("0a_beijing", "北京", 17.3f, 150, 200, 95, 60, 40, 24); yield return Fly("0b_snow", "哈爾濱", 9, 20, 60, 80, 55, 9, 22); yield return Fly("0c_desert", "哈密", 16.8f, 200, 240, 85, 60, 7, 20); yield return Fly("0d_west", "打箭爐", 8.4f, 60, 100, 85, 60, 10, 26); yield return Fly("0e_night", "南京", 20, 170, 215, 70, 48, 26, 12);
    }
    IEnumerator E10b()
    {
        World.Hour = 17.2f; int m = World.WallTop.Count / 2; Vector3 T(float i) { int k = Mathf.Clamp((int)i, 0, World.WallTop.Count - 2); return Vector3.Lerp(World.WallTop[k], World.WallTop[k + 1], i - k); } Vector3 Sm(float i) { var v = Vector3.zero; for (int k = -6; k <= 6; k++) v += T(i + k); return v / 13; }
        Hide(true); P.Teleport(T(m + 25) + Side(T(m + 26) - T(m + 25)) * 14); yield return Wait(2); yield return Roll("0f_wall", 5, t => { float i = m + t * 6; var f = (Sm(i + 9) - Sm(i)).normalized; Look(Sm(i) - Side(f) * (3 + t * 1.6f) + Up(4 + t * 1.4f), Sm(i + 16) + Up(1.5f), 54); });
        World.Hour = 7.4f; var c = Game.SiteOf("武漢").c; var b = World.Bridges.OrderBy(x => Vector2.Distance(new Vector2(x.x, x.z), c)).First(); var bp = World.At(b.x, b.z); var bd = Yaw(b.y) * Vector3.forward; P.Teleport(bp - bd * 45); yield return Wait(2); yield return Roll("0g_bridge", 4.5f, t => { float k = S(-.5f, 5, t); var from = bp + Quaternion.AngleAxis(60 + k * 40, Vector3.up) * bd * (38 - k * 8); from.y = Mathf.Max(World.H(from.x, from.z), World.Water) + 3 + k * 5; Look(from, new Vector3(bp.x, World.Water + 3, bp.z), 48); });
    }

    // ------------------------------------------------------------ 帶介面的遊玩畫面（-ui）
    /// <summary>平台要的實機影片：一鏡到底 24 秒，帶騎兵衝過去，下馬近戰。畫面就是玩家看到的樣子。</summary>
    IEnumerator Y8()
    {
        World.Hour = 9.4f; var o = AutoTest.Wild(60, 200); Game.SetWarPublic(Fac.Player, Fac.Feng); P.Teleport(o); yield return Wait(.8f); Drop(n => n.site == null); Dress(); P.slots[0] = Weapon.All[20]; P.SetSlot(0); G.money = 860;
        var h = Horse.Make(o + Vector3.right, 0, true); yield return null; P.Ride(h); P.TestLook(0, 9); var men = Men(16, Fac.Zhi, o - Vector3.forward * 5, 6, true); foreach (var n in men) n.maxHp = n.hp = 260; G.order = Game.Follow; var foes = new List<Npc>();
        for (int i = 0; i < 30; i++) { var q = World.At(o.x + (i % 10 - 4.5f) * 2.4f + Random.Range(-.6f, .6f), o.z + 92 + i / 10 * 3.2f); var n = Npc.Make("Warlord", Fac.Feng, q, i % 4 == 0 ? Weapon.Rifle : Weapon.Dadao); n.JumpTo(q); n.maxHp = n.hp = 70; foes.Add(n); }
        yield return Wait(.6f); HUD.Close(); HUD.ClearLog(); bool down = false; float next = 0, yaw = 0; P.testRide = true;
        yield return Roll("y8_play", 24, t =>
        {
            Input.FakeDown.Clear(); var foe = foes.Where(n => n && !n.dead).OrderBy(n => Vector3.Distance(n.transform.position, P.transform.position)).FirstOrDefault(); if (!foe) { P.testWalk = false; return; }
            var d = foe.transform.position - P.transform.position; d.y = 0; if (!down && (d.magnitude < 13 || t > 9)) { down = true; P.testRide = false; P.Dismount(false); G.order = Game.Charge; foreach (var n in foes) if (n && !n.dead) n.target = P; }
            if (!down) { P.TestLook(0, 9); return; }
            yaw = Mathf.LerpAngle(yaw, Quaternion.LookRotation(d).eulerAngles.y, .07f); P.TestLook(yaw, 9); P.testWalk = d.magnitude > 2.8f; if (t > next && d.magnitude < 3.6f) { next = t + .3f; Input.FakeDown.Add(KeyCode.Mouse0); }
        }); Input.FakeDown.Clear(); P.testWalk = P.testRide = false; log.Add($"INFO 剩 {foes.Count(n => n && !n.dead)} 敵 {men.Count(n => n && !n.dead)} 友");
    }
    IEnumerator U4()
    {
        World.Hour = 9; var s = Game.SiteOf("北京"); yield return Enter(s, s.Pos + new Vector3(18, 0, -18)); G.money = 20000; var man = Who(s, Role.Stable); if (!man) { log.Add("MISS 馬夫"); yield break; } P.Teleport(man.transform.position + man.transform.forward * 3); P.TestLook(Quaternion.LookRotation(man.transform.position - P.transform.position).eulerAngles.y, 6); yield return Wait(1); HUD.Close(); HUD.ClearLog(); G.Talk(man); var first = G.ForSale(s)[1]; int st = 0;
        yield return Roll("4u_buy", 8, t => { void On(int k, float at, Action a) { if (st == k && t > at) { st++; a(); } } On(0, 1.5f, () => Pick("買一間馬欄")); On(1, 2.6f, () => Pick("買一間馬欄")); On(2, 3.8f, () => Pick("買馬")); On(3, 6, () => Pick(first.Stats)); }); HUD.Close();
        G.Rooms(s)[0] = 9; G.Rooms(s)[1] = G.Rooms(s)[2] = 2; var mare = G.Enroll(new Steed { breed = 2, hp = 78, spd = 88, sta = 70, bty = 80, name = 2 }, s); var sire = G.Enroll(new Steed { breed = 1, male = true, hp = 85, spd = 80, sta = 75, bty = 70, name = 3 }, s); G.StableMenu(man); st = 0; yield return Roll("4u_breed", 6.5f, t => { void On(int k, float at, Action a) { if (st == k && t > at) { st++; a(); } } On(0, 1.2f, () => Pick("配種")); On(1, 2.8f, () => Pick(mare.Title)); On(2, 4.4f, () => Pick(sire.Title)); }); HUD.Close();
    }
    IEnumerator U5()
    {
        World.Hour = 10; var s = Game.SiteOf("天津"); if (s == null) s = Game.SiteOf("上海"); var o = World.At(s.c.x, s.c.y + s.half * .7f); yield return Enter(s, o); Dress(); P.TestLook(180, 6); P.transform.rotation = Yaw(180); HUD.Close(); HUD.ClearLog(); for (int i = 0; i < 9; i++) { var n = Npc.Make("Police", Fac.Police, World.At(o.x + (i % 3 - 1) * 2.2f, o.z + 9 + i / 3 * 2.6f), Weapon.All[0]); n.homeSite = s; } yield return Wait(.5f); bool did = false;
        yield return Roll("5u_wanted", 7, t => { if (!did && t > .8f) { did = true; G.Crime(300, "搶劫"); P.testWalk = true; Input.FakeHeld.Add(KeyCode.LeftShift); foreach (var n in Actor.All.OfType<Npc>().Where(n => n.fac == Fac.Police)) n.target = P; } P.TestLook(180 + Mathf.Sin(t * .8f) * 12, 7); }); P.testWalk = false; Input.FakeHeld.Clear(); for (int i = 0; i < G.heat.Length; i++) G.heat[i] = 0;
    }
    IEnumerator U6()
    {
        World.Hour = 9; var s = Game.SiteOf("廣州"); yield return Enter(s, s.Pos + new Vector3(14, 0, -14)); G.money = 3000; var m = Who(s, Role.Merchant); if (!m) { log.Add("MISS 商人"); yield break; } P.Teleport(m.transform.position + m.transform.forward * 3); HUD.Close(); HUD.ClearLog(); G.Talk(m); yield return Wait(.3f); int st = 0;
        yield return Roll("6u_trade", 8, t => { void On(int k, float at, Action a) { if (st == k && t > at) { st++; a(); } } On(0, 1.3f, () => Pick("買賣")); On(1, 3, () => HUD.InvDrag(HUD.WareAt(0), HUD.CellCenter(2, 5))); On(2, 4.2f, () => HUD.InvDrag(HUD.WareAt(201), HUD.CellCenter(2, 0))); On(3, 6.4f, () => G.Settle()); }); HUD.Close();
    }
    IEnumerator U7()
    {
        World.Hour = 10; var s = Game.SiteOf("青石村"); var o = s.Pos + new Vector3(7, 0, -26); yield return Enter(s, o); Dress(); var l = Men(45, Fac.Zhi, P.transform.position - Vector3.forward * 3); foreach (var n in l) if (n.unit != null) n.unit[3] = 400; for (int i = 0; i < 4; i++) if (!G.Heroes[i].joined) G.JoinHeroTest(G.Heroes[i]); yield return Wait(1); HUD.Close(); HUD.ClearLog(); int key = Game.KeyOf(l[0].unit), st = 0; HUD.OpenParty();
        yield return Roll("7u_party", 6, t => { void On(int k, float at, Action a) { if (st == k && t > at) { st++; a(); } } On(0, 2, () => G.Upgrade(key)); On(1, 3.6f, () => G.Upgrade(key, 99)); }); HUD.Close(); G.order = Game.Follow; yield return Wait(.5f); HUD.OpenCommand(); st = 0;
        yield return Roll("7u_board", 6, t => { void On(int k, float at, Action a) { if (st == k && t > at) { st++; a(); } } On(0, 1.5f, () => HUD.SendTo(3, 5)); On(1, 3.4f, () => HUD.SendTo(6, 3)); }); HUD.Close();
    }
    IEnumerator U8()
    {
        World.Hour = 10; var s = Game.SiteOf("居庸關"); G.Capture(s, Fac.Player); HUD.Close(); G.money = 100000; yield return Enter(s, s.Pos + new Vector3(3, 0, 8)); Dress(); P.TestLook(200, 6); yield return Wait(.6f); HUD.Close(); HUD.ClearLog(); G.LordMenu(); int st = 0;
        yield return Roll("8u_works", 7, t => { void On(int k, float at, Action a) { if (st == k && t > at) { st++; a(); } } On(0, 1.4f, () => Pick("防禦工事")); On(1, 2.8f, () => Pick("居庸關")); On(2, 5, () => Pick("城外地刺")); }); HUD.Close(); G.DiplomacyMenu(1); st = 0; string yn = Factions.Name[(int)Fac.Dian];
        yield return Roll("8u_talks", 6, t => { void On(int k, float at, Action a) { if (st == k && t > at) { st++; a(); } } On(0, 1.8f, () => Pick(yn + "　")); On(1, 4, () => Pick("宣戰")); }); HUD.Close();
    }
    IEnumerator U10()
    {
        World.Hour = 10; var s = Game.SiteOf("北京"); yield return Enter(s, s.Pos + new Vector3(18, 0, -18)); HUD.Close(); HUD.ClearLog(); int st = 0; HUD.OpenMap(1);
        yield return Roll("0u_map", 6, t => { void On(int k, float at, Action a) { if (st == k && t > at) { st++; a(); } } On(0, 3, () => HUD.OpenMap(3.4f)); }); HUD.Close(); G.EditFace(); yield return Wait(.6f); st = 0; var fs = new[] { new[] { 1, 1, 4, 0, 0, 0 }, new[] { 0, 3, 3, 0, 1, 0 }, new[] { 1, 4, 5, 4, 0, 0 }, new[] { 0, 2, 2, 3, 3, 0 } };
        yield return Roll("0u_face", 6, t => { int k = Mathf.Min(3, (int)(t / 1.5f)); if (k >= st) { st = k + 1; P.SetFace(fs[k], new float[5]); } HUD.faceYaw = Mathf.Sin(t * 1.1f) * 32; });
    }
}
#endif