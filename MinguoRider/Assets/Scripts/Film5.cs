#if !UNITY_WEBGL && !UNITY_ANDROID
using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>玩法介紹長片：炸城牆、內應開門、跟守門官談。</summary>
public partial class Film
{
    // 炸城牆：外面看爆炸、從缺口衝進去
    IEnumerator E11()
    {
        World.Hour = 8.2f; var s = Game.SiteOf("南京"); G.StartBattle(Fac.Wan, s.owner == Fac.Wan ? Fac.Zhi : s.owner, s); var g = G.battle; g.asked = true; Hide(true); P.Teleport(s.Pos + g.dir * (s.half + 50)); for (float t = 0; t < 30 && !g.live; t += Time.deltaTime) yield return null; yield return Wait(1.5f); G.TakeSide(0); g.muster = 0;
        var seg = s.segs.Where(x => x.dir == g.dir).OrderBy(x => Mathf.Abs(Mathf.Abs(x.o) - 16)).FirstOrDefault(G.Fits) ?? s.segs.FirstOrDefault(G.Fits); if (seg == null) { log.Add("MISS 沒有能炸的牆"); yield break; }
        var d = seg.dir; var r = Side(d); var f = seg.Face; f.y = World.H(f.x, f.z); log.Add($"INFO 牆 {seg.o:0}"); for (int i = 0; i < 46; i++) g.ua.Add(G.Soldier(Fac.Wan, World.At(f.x, f.z) + d * 30, null)); int j = 0;
        foreach (var n in g.ua.Where(n => n && !n.dead)) { var q = f + d * (20 + j / 10 * 2.6f) + r * ((j % 10 - 4.5f) * 1.7f + Random.Range(-.4f, .4f)); n.JumpTo(World.At(q.x, q.z)); n.ally = true; n.maxHp = n.hp = 900; j++; }
        OnFoot(); void Line() { int k = 0; foreach (var n in g.ua) if (n && !n.dead && n.enabled) { n.speedMul = 0; k++; } } bool boom = false;
        yield return Roll("11a_blast", 5.5f, t => { float k = S(0, 5.5f, t); if (!boom) Line(); Look(H(f + d * (21 - k * 3) - r * (11 - k * 3), 1.7f + k * 1.6f), f + Up(3.2f), 50, t > 1.6f && t < 2.6f ? Mathf.Sin(t * 60) * (2.6f - t) : 0); if (!boom && t > 1.6f) { boom = true; for (int i = 0; i < 4; i++) Bang(f + r * (i * 2 - 3) + Up(.8f + i % 2 * 1.6f), 2, 5); G.Collapse(seg); foreach (var n in g.ua) if (n) n.speedMul = 1.5f; } }, .8f);
        yield return Roll("11b_rush", 5.5f, t => { float k = S(0, 5.5f, t); Look(H(f - d * (14 + k * 5) + r * (5 - k * 3), 1.7f + k * 3), f + Up(1.8f), 54, Mathf.Sin(t * 8) * .25f); });
        yield return Roll("11c_top", 5, t => { float k = S(-1, 5, t); Look(f + d * (24 - k * 4) + r * (16 - k * 10) + Up(17 - k * 3), f - d * 5, 48); });
    }

    // 夜裡內應開門
    IEnumerator E12()
    {
        World.Hour = 20.3f; var s = Game.SiteOf("武漢"); G.StartBattle(Fac.Wan, s.owner == Fac.Wan ? Fac.Zhi : s.owner, s); var g = G.battle; g.asked = true; Hide(true); P.Teleport(s.Pos + g.dir * (s.half + 50)); for (float t = 0; t < 30 && !g.live; t += Time.deltaTime) yield return null; yield return Wait(1.5f); G.TakeSide(0); g.muster = 0;
        var d = g.dir; var r = Side(d); var gate = G.MainGate; var gp = gate.transform.position; gp.y = World.H(gp.x, gp.z); for (int i = 0; i < 40; i++) g.ua.Add(G.Soldier(Fac.Wan, World.At(gp.x, gp.z) + d * 40, null)); int j = 0;
        foreach (var n in g.ua.Where(n => n && !n.dead)) { var q = gp + d * (9 + j / 6 * 2.3f) + r * ((j % 6 - 2.5f) * 1.3f); n.JumpTo(World.At(q.x, q.z)); n.ally = true; n.maxHp = n.hp = 900; n.speedMul = 0; j++; } OnFoot(); bool open = false; World.Hour = 20.3f;
        yield return Roll("12a_gate", 6, t => { World.Hour = 20.3f; float k = S(0, 6, t); if (!open) foreach (var n in g.ua) if (n) n.speedMul = 0; Look(H(gp - d * (12 + k * 5) + r * (3.5f - k * 2), 1.6f + k * 1.3f), gp + Up(2), 50); if (!open && t > 1.3f) { open = true; gate.Unbar(); foreach (var n in g.ua) if (n) n.speedMul = 1.4f; } });
    }

    // 帶介面：請守門官喝酒、買通他
    IEnumerator U11()
    {
        World.Hour = 18.2f; var s = Game.SiteOf("武漢"); yield return Enter(s, World.At(s.c.x + 8.5f, s.c.y + s.half - 14)); Dress(); G.money = 5000; if (s.owner == Fac.Player) log.Add("MISS 城是自己的"); var man = Who(s, Role.Porter); if (!man) { log.Add("MISS 守門官"); yield break; }
        P.Teleport(man.transform.position + man.transform.forward * 2.8f); P.TestLook(Quaternion.LookRotation(man.transform.position - P.transform.position).eulerAngles.y, 6); G.temper[(int)s.owner] = 0; G.karma = 50; yield return Wait(1); HUD.Close(); HUD.ClearLog(); G.Talk(man); int st = 0;
        yield return Roll("11u_porter", 7, t => { void On(int k, float at, Action a) { if (st == k && t > at) { st++; a(); } } On(0, 2.2f, () => Pick("請他喝酒")); On(1, 4.6f, () => G.Turncoat(man, true, 0)); }); HUD.Close();
    }
}
#endif
