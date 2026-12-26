using System.Collections;
using System.Linq;
using UnityEngine;

public partial class AutoTest
{
    IEnumerator PartMount()      // 神駒、夥伴騎馬廄的馬、獨立時不自動攻城
    {
        yield return W(.5f); HUD.Close(); World.Hour = 10; P.maxHp = P.hp = 1e6f; foreach (var a in G.armies) { a.n = 0; a.wait = 1e6f; }
        Steed New(int v, int breed = 4) => new Steed { breed = breed, coat = 2, hp = v, spd = v, sta = v, bty = v, name = 3 };
        // 神駒對汽車：先比野地，再比公路
        int far = Enumerable.Range(0, ChinaData.Highways).Where(z => Vehicle.Route(z).Length > 0).OrderByDescending(z => Vehicle.Route(z).Length).First(); var r = Vehicle.Route(far); Vector3 A(int i) => World.At(r[i].x, r[i].y); float[] top = new float[4]; float fell = 1e6f;
        for (int k = 0; k < 4; k++)
        {
            bool road = k >= 2, car = k % 2 == 1; var at = road ? A(1) : Wild(); P.Teleport(at + Vector3.right * 2); yield return W(.5f); foreach (var v in Vehicle.All.Where(v => v.traffic).ToArray()) Destroy(v.gameObject); var dir = road ? Quaternion.LookRotation(A(2) - A(1)).eulerAngles.y : 0; Vehicle c = null; Horse h = null;
            if (car) { c = Vehicle.Make("Car", at, dir, false); yield return W(.4f); P.EnterVehicle(c); } else { h = Horse.Make(at, dir, true, New(90)); P.Ride(h); P.testRide = true; }
            int way = 2; float t0 = Time.time; P.hp = 1e6f; bool shot = false;
            while (Time.time - t0 < (road ? 12 : 7))
            {
                foreach (var v in Vehicle.All.Where(v => v.traffic).ToArray()) Destroy(v.gameObject); var t = car ? c.transform : h ? h.transform : null; if (!t) break; var me = t.position; float spd = car ? c.Speed : h.speed; while (road && way < r.Length / 2 - 3 && Flat(A(way), me) < 7 + spd * .3f) way++;
                float want = road ? Quaternion.LookRotation(new Vector3(A(way).x - me.x, 0, A(way).z - me.z)).eulerAngles.y : 0; if (car) P.testDrive = new Vector2(1, Mathf.Clamp(Mathf.DeltaAngle(t.eulerAngles.y, want) / 14, -1, 1)); else { t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.Euler(0, want, 0), 90 * Time.deltaTime); P.TestLook(want, 8); }
                top[k] = Mathf.Max(top[k], spd); if (k == 2 && !shot && spd > 45) { shot = true; yield return Shot("mount_road"); } yield return null;
            }
            P.testDrive = null; P.testRide = false; fell = Mathf.Min(fell, P.hp); if (car) { P.ExitVehicle(); Destroy(c.gameObject); } else { if (P.horse) P.Dismount(false); if (h) Destroy(h.gameObject); } yield return W(.2f);
        }
        Check("神駒在野地比汽車快", top[0] > top[1] + 2, $"馬 {top[0]:0.0} 車 {top[1]:0.0}"); Check("神駒在公路比汽車快", top[2] > top[3] + 1, $"馬 {top[2]:0.0} 車 {top[3]:0.0}"); Check("騎神駒快跑不會摔傷", fell > 1e6f - 50, $"少了 {1e6f - fell:0}");
        P.Teleport(Wild()); yield return W(.3f); var god = Horse.Make(P.transform.position + Vector3.right * 3, 0, true, New(90)); int n = 0; while (!god.dead && n < 200) { god.Damage(62, null); n++; } var plain = Horse.Make(P.transform.position + Vector3.right * 6, 0, true, New(70)); int m = 0; while (!plain.dead && m < 200) { plain.Damage(62, null); m++; } Check("神駒體力是十倍", Mathf.Approximately(god.maxHp, 3000) && Mathf.Approximately(plain.maxHp, 260) && n >= 48, $"步槍 {n} 發，普通好馬 {m} 發"); HUD.Close();

        // 夥伴騎馬廄的馬
        var s = World.Sites.First(x => x.kind == SiteKind.Town && x.isle == 0); G.Rooms(s)[0] = 5; var h0 = G.Heroes.First(x => !x.mounted); G.JoinHero(h0); yield return W(.4f); var k1 = G.Enroll(New(90), s); var k2 = G.Enroll(New(60, 1), s); G.marked = k2.id;
        G.HeroMenu(h0); Pick("從馬廄挑一匹馬給他騎"); yield return W(.2f); yield return Shot("mount_pick"); Pick(k1.Stats); yield return W(.3f); Check("夥伴騎上馬廄的馬", h0.steed == k1.id && k1.state == Steed.Out && h0.npc.Mounted && h0.npc.mountId == k1.id && h0.npc.MountHp > 2900, $"馬的體力 {h0.npc.MountHp:0}"); HUD.Close(); yield return W(.3f); yield return Shot("mount_hero");
        G.marked = k1.id; G.Whistle(); yield return W(1.3f); Check("夥伴的馬吹哨子叫不走", !k1.obj && h0.npc.Mounted); G.marked = k2.id; HUD.Close();
        G.Save(); G.Load(); yield return W(1.6f); k1 = G.steeds.First(x => x.id == k1.id); h0 = G.Heroes.First(x => x.name == h0.name); Check("存檔讀回來，夥伴還騎著同一匹", h0.steed == k1.id && k1.state == Steed.Out && h0.npc && h0.npc.mountId == k1.id && h0.npc.Mounted); P.maxHp = P.hp = 1e6f; h0.npc.maxHp = h0.npc.hp = 1e5f;
        h0.npc.Damage(9999, null, h0.npc.transform.position + Vector3.up * .6f, Vector3.forward); yield return W(.3f); Check("馬倒了送回馬廄休養，人沒事", k1.state == Steed.Hurt && !h0.npc.Mounted && !h0.npc.dead); G.day += 1; yield return W(2.4f); Check("養好傷自己回到夥伴身邊", k1.state == Steed.Out && h0.npc.Mounted && h0.npc.mountId == k1.id);
        G.HeroMenu(h0); Pick("坐騎"); yield return W(.3f); Check("可以把馬收回馬廄", h0.steed == 0 && k1.state == Steed.Home && !h0.npc.Mounted); HUD.Close();
        // 降將也一樣
        var ar = G.armies.First(x => x.fac == Fac.Jin); string who = "測試將"; var cap = new Game.Captive { name = who, fac = Fac.Jin, army = G.armies.IndexOf(ar) }; ar.vacant = G.day + 1; ar.lord = "代理將領"; G.captives.Add(cap); G.CaptiveMenu(cap); Pick("招降"); for (int i = 0; i < 3; i++) { HUD.Choose(G.quizRight); yield return null; } HUD.Close(); var gen = G.Heroes.Last(); G.GiveSteed(gen, k1); yield return W(1.3f); Check("招降的將領變成夥伴，也能騎馬廄的馬", gen.name == who && gen.joined && gen.npc && gen.npc.follower && gen.npc.mountId == k1.id, gen.name);
        G.day += 1; yield return W(2.2f); Check("敵國提拔新將領", ar.lord != who && ar.lord != "代理將領" && ar.vacant == 0, ar.lord);

        // 獨立時不自動攻城，投靠別人才會
        HUD.Close(); G.allegiance = Fac.Player; foreach (var x in World.Sites.Where(x => x.Capturable && x.owner == Fac.Jin).Take(2)) { x.owner = Fac.Player; x.calm = 0; } for (var f = Fac.Zhi; f < Fac.Japan; f++) G.SetWarTest(Fac.Player, f); int mine = 0, own = 0, field = 0; for (int i = 0; i < 300; i++) { var b = G.SimBattle(); if (b == null) continue; if (b.a == Fac.Player) { if (b.site != null) mine++; else field++; } } G.battle = null; Check("獨立時不會自動攻打別人的城", mine == 0, $"攻城 {mine} 野戰 {field}");
        G.allegiance = Fac.Zhi; for (int i = 0; i < 300; i++) { var b = G.SimBattle(); if (b != null && b.a == Fac.Zhi && b.site != null) own++; } G.battle = null; Check("投靠別人後，那一派會主動攻城", own > 0, $"{own} 次"); G.allegiance = Fac.Player;
    }
}
