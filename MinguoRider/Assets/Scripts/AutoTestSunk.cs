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
}
