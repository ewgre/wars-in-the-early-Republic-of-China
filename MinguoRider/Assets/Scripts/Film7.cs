#if !UNITY_WEBGL && !UNITY_ANDROID
using System.Collections;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>養馬長片加拍：抓野馬、神駒追過汽車、頂著子彈衝、騎馬走遍各地。</summary>
public partial class Film
{
    static Steed God(int coat) => new Steed { breed = 4, coat = coat, hp = 92, spd = 95, sta = 92, bty = 96, name = 6 };

    IEnumerator E13()
    {
        // 公路上追過汽車
        World.Hour = 16.4f; int road = AutoTest.Straight(out int e0); var rt0 = Vehicle.Route(road); Vector3 R(int i) => World.At(rt0[Mathf.Clamp(i, 0, rt0.Length - 1)].x, rt0[Mathf.Clamp(i, 0, rt0.Length - 1)].y);
        for (int take = 0; take < 1; take++)
        {
            int i0 = Mathf.Max(1, e0 - 5); var d = (R(i0 + 1) - R(i0)).normalized; P.Teleport(R(i0) + Side(d) * 4); yield return Wait(1); Dress(); Drop(n => n.site == null); foreach (var v in Vehicle.All.ToArray()) Destroy(v.gameObject); yield return null;
            var h = Horse.Make(R(i0), Quaternion.LookRotation(d).eulerAngles.y, true, God(2)); yield return null; P.Ride(h); int way = i0 + 1; Vehicle car = null; float ahead = take == 0 ? 34 : 60;
            void Steer() { var me = h.transform.position; while (way < rt0.Length - 2 && (Vector3.Dot(R(way) - me, d) < 0 || Vector3.Distance(new Vector3(R(way).x, 0, R(way).z), new Vector3(me.x, 0, me.z)) < 7 + h.speed * .3f)) { way++; d = (R(way) - R(way - 1)).normalized; } var to = R(way) - Side(d) * 2.6f - me; to.y = 0; float yaw = Quaternion.LookRotation(to).eulerAngles.y; h.transform.rotation = Quaternion.RotateTowards(h.transform.rotation, Quaternion.Euler(0, yaw, 0), 70 * Time.deltaTime); P.TestLook(yaw, 8); }
            P.testRide = true; for (float t = 0; t < 1.6f; t += Time.deltaTime) { Steer(); yield return null; }
            int ci = way; while (ci < rt0.Length - 3 && Vector3.Distance(R(ci), h.transform.position) < ahead) ci++; car = Vehicle.Traffic("Car", road, ci); yield return Wait(.1f); log.Add($"INFO 車在前面 {Vector3.Distance(car.transform.position, h.transform.position):0} 公尺");
            Vector3 eye = Vector3.zero; if (take == 0) yield return Roll("4h_race", 6, t => { Steer(); var p = h.transform.position; var f = h.transform.forward; float k = S(2.4f, 5.6f, t); var from = p + f * Mathf.Lerp(-6.5f, 6.5f, k) - Side(f) * Mathf.Lerp(2.2f, 3.4f, k); from.y = Mathf.Max(World.H(from.x, from.z) + .8f, p.y + Mathf.Lerp(2.4f, 1.3f, k)); Look(from, p + Up(1.4f) + f * Mathf.Lerp(6, -3, k), 54, Mathf.Sin(t * 11) * .4f); }, .75f);
            else yield return Roll("4i_pass", 5, t => { Steer(); var c = car.transform.position; var f = car.transform.forward; f.y = 0; f.Normalize(); var from = c + f * 8.5f + Side(f) * 3.2f; from.y = World.H(from.x, from.z) + 1.1f; Look(from, c + Up(1.2f) - f * 2 - Side(f) * 1.4f, 50, Mathf.Sin(t * 13) * .3f); });
            log.Add($"INFO 馬 {h.speed:0} 車 {(car ? car.Speed : 0):0}"); P.testRide = false; P.Dismount(false); Destroy(h.gameObject); if (car) Destroy(car.gameObject); yield return Wait(.4f);
        }
        // 頂著子彈衝
        World.Hour = 8.4f; var o = AutoTest.Wild(60, 200); Game.SetWarPublic(Fac.Player, Fac.Feng); P.Teleport(o); yield return Wait(.6f); Drop(n => n.site == null); var g = Horse.Make(o + Vector3.right, 0, true, God(3)); yield return null; P.slots[0] = Weapon.All[0]; P.SetSlot(0); P.Ride(g); P.TestLook(0, 6);
        for (int i = 0; i < 18; i++) { var n = Npc.Make("Warlord", Fac.Feng, World.At(o.x + (i % 9 - 4) * 2.1f, o.z + 54 + i / 9 * 2.6f), Weapon.Rifle); n.maxHp = n.hp = 60; n.target = P; } yield return Wait(.6f); foreach (var n in Actor.All.OfType<Npc>()) if (n.fac == Fac.Feng && n.site == null) n.target = P; yield return Wait(.6f); P.testRide = true; float hp0 = g.hp;
        yield return Roll("4j_bullets", 7, t => { var p = g.transform.position; foreach (var n in Actor.All.OfType<Npc>()) if (n.fac == Fac.Feng && n.site == null && !n.dead) n.target = P; float k = S(.4f, 4.6f, t); Look(H(p + new Vector3(Mathf.Lerp(2.4f, 5.6f, k), 0, Mathf.Lerp(-5.5f, -1.5f, k)), 2.1f - k * .7f), p + new Vector3(0, 1.4f, Mathf.Lerp(9, 3, k)), 50, Mathf.Sin(t * 12) * .5f); }, .5f); log.Add($"INFO 槍聲 {heard.Count(x => x.Contains("rifle"))}"); log.Add($"INFO 神駒 {hp0:0} → {g.hp:0}"); P.testRide = false; P.Dismount(false); Destroy(g.gameObject);
    }
    IEnumerator E13b()
    {
        // 騎馬走遍各地
        foreach (var (n, city, hour, coat, side) in new[] { ("4k_snow", "哈爾濱", 9f, 1, 1f), ("4l_desert", "哈密", 17f, 2, -1f), ("4m_green", "成都", 8.2f, 3, 1f) })
        {
            World.Hour = hour; var s = Game.SiteOf(city); Vector3 o = s.Pos; float yaw = 0, best = -1; for (int i = 0; i < 24; i++) { var dir = Yaw(i * 15) * Vector3.forward; var a = s.Pos + dir * (s.half + 45); float sc = 0; for (int q = 0; q < 14; q++) { var x = a + dir * q * 9; if (World.RiverDist(x.x, x.z) > 18 && World.Shore(x.x, x.z) > 24 && Mathf.Abs(World.H(x.x, x.z) - World.H(a.x, a.z)) < 6) sc++; else break; } if (sc > best) { best = sc; o = a; yaw = i * 15; } }
            var f = Yaw(yaw) * Vector3.forward; P.Teleport(H(o, .2f)); yield return Wait(1.6f); Dress(); Drop(x => x.site == null); foreach (var v in Vehicle.All.ToArray()) Destroy(v.gameObject); var h = Horse.Make(H(o, .2f) + Side(f), yaw, true, new Steed { breed = 2, coat = coat, hp = 80, spd = 80, sta = 90, bty = 80 }); yield return null; P.Ride(h); P.TestLook(yaw, 6); P.testRide = true; yield return Wait(1.5f); log.Add($"INFO {city} {best}");
            yield return Roll(n, 4.5f, t => { P.TestLook(yaw, 6); var p = h.transform.position; float k = S(0, 4.5f, t); Look(H(p + Side(f) * side * Mathf.Lerp(5, 7.5f, k) + f * Mathf.Lerp(6.5f, 2.5f, k), Mathf.Lerp(1.1f, 2.6f, k)), p + Up(1.45f), 48, 0, 1.1f); }); P.testRide = false; P.Dismount(false); Destroy(h.gameObject); yield return Wait(.3f);
        }
    }
    // 帶介面：慢慢走近野馬，騎上去
    IEnumerator U13()
    {
        World.Hour = 8.2f; var o = AutoTest.Wild(60, 200); P.Teleport(o); yield return Wait(1); Dress(); Drop(n => n.site == null); foreach (var x in Horse.All.ToArray()) Destroy(x.gameObject); yield return null; Horse w = null; for (int i = 0; i < 20 && !w; i++) { P.TestLook(i * 40, 5); w = G.Herd(1); } if (!w) { log.Add("MISS 野馬"); yield break; }
        w.JumpTo(World.At(o.x, o.z + 8.5f)); w.transform.rotation = Yaw(90); w.Settle(); P.Teleport(o); P.TestLook(0, 8); yield return Wait(1); HUD.Close(); HUD.ClearLog(); int st = 0;
        yield return Roll("4u_catch", 8, t => { if (st == 0) { w.Settle(); var to = w.transform.position - P.transform.position; to.y = 0; P.TestLook(Quaternion.LookRotation(to).eulerAngles.y, 8); P.testWalk = to.magnitude > 1.7f; if (to.magnitude <= 1.8f && t > 1) { P.testWalk = false; if (P.prompt != null && P.prompt.Contains("野馬")) { P.TestUse(); st = 1; log.Add($"INFO 上馬 {t:0.0}"); } } } else if (st == 1 && t > 4.6f) { st = 2; P.testRide = true; } if (st == 2) P.TestLook(P.transform.eulerAngles.y, 8); }); if (!P.horse) log.Add("MISS 沒騎上去"); P.testRide = P.testWalk = false; HUD.Close();
    }
}
#endif
