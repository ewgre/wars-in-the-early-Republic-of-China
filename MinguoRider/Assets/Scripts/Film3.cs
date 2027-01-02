#if !UNITY_WEBGL && !UNITY_ANDROID
using System.Collections;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>每日實機影片：壕溝戰、倒下被弟兄扛走。</summary>
public partial class Film
{
    Vector3 z1;
    IEnumerator E8b()
    {
        World.Hour = 7.8f; var d = World.Digs.First(q => World.FieldName[q.field] == "四平街"); var ax = d.Axis; var al = new Vector3(d.al.x, 0, d.al.y); var c = World.At(d.c.x, d.c.y); Game.SetWarPublic(Fac.Zhi, Fac.Feng); G.StartBattle(Fac.Zhi, Fac.Feng, null, 3); var g = G.battle; g.asked = true; g.pos = c; g.dir = ax; g.shell = 999; g.whistle = 999; Hide(true); P.Teleport(c + al * 60);
        for (float t = 0; t < 16; t += Time.deltaTime) { g.muster = 9; yield return null; } int k0 = 0; foreach (var n in g.ua.Concat(g.ub)) if (n && !n.dead && n.dug.HasValue) { n.JumpTo(n.dug.Value); k0++; } log.Add($"INFO 壕溝 {k0} 人就位"); yield return Wait(.5f); g.muster = 0; float bang = .3f;
        void Bombs(float t, float every) { if (t > bang) { bang = t + Random.Range(every * .6f, every * 1.4f); Bang(G0(c + al * Random.Range(-24f, 24f) + ax * Random.Range(-9f, 9f), .3f), 4, 25); } }
        var s0 = d.slots[0].OrderBy(q => Mathf.Abs(Vector3.Dot(q - c, al) + 6)).First();
        yield return Roll("8d_trench", 6, t => { float k = S(-.5f, 6, t); g.whistle = 999; Look(s0 + al * (8 - k * 3) + ax * 2.6f + Up(2.5f), s0 - al * 7 - ax * 1 + Up(.9f), 50, Mathf.Sin(t * 8) * .2f); Bombs(t, 1.1f); });
        G.Whistle(1); bang = .4f; Npc lead = null; z1 = default; yield return Wait(.5f);
        yield return Roll("8e_over", 6, t => { float k = S(0, 6, t); if (!lead || lead.dead) lead = g.ub.Where(n => n && !n.dead && n.over && !n.Mounted).OrderBy(n => Mathf.Abs(Vector3.Dot(n.transform.position - c, al))).FirstOrDefault(); if (lead) z1 = t < .03f || z1 == default ? lead.transform.position : Vector3.Lerp(z1, lead.transform.position, .12f); Look(H(z1 + ax * (7.5f - k) + al * (3.5f - k * 2), 1.5f + k * .5f), H(z1, 1.1f), 50, Mathf.Sin(t * 9) * .3f); Bombs(t, .9f); });
        G.Whistle(0); bang = .2f;
        yield return Roll("8f_high", 6, t => { float k = S(-1, 6, t); Look(H(c + al * (34 - k * 14) + ax * (4 - k * 8), 17 - k * 5), H(c - al * 4, 0), 48); Bombs(t, .8f); });
    }
    /// <summary>士兵定裝照：檢查模型用。</summary>
    IEnumerator Model()
    {
        World.Hour = 9; var o = AutoTest.Wild(60, 200); P.Teleport(o - Vector3.forward * 15); yield return Wait(.6f); Drop(n => n.site == null); Hide(true); var fs = new[] { Fac.Zhi, Fac.Feng, Fac.Japan, Fac.Nra, Fac.Red, Fac.Wan, Fac.Yue }; for (int i = 0; i < 7; i++) { var tr = Trooper.Spawn(World.At(o.x + (i - 3) * .95f, o.z), i == 4 ? 150 : 0, (int)fs[i], fs[i]); tr.ShowRifle(true); tr.Freeze(i == 2 ? "Aim" : "Idle", .3f); } yield return Wait(.6f);
        yield return Roll("m1", .4f, t => Look(H(o + new Vector3(0, 0, 5), 1.3f), H(o, .95f), 42)); yield return Roll("m2", .4f, t => Look(H(o + new Vector3(-.35f, 0, 1.1f), 1.62f), H(o, 1.5f), 34)); yield return Roll("m3", .4f, t => Look(H(o + new Vector3(2.3f, 0, 2.1f), 1.35f), H(o + new Vector3(.95f, 0, 0), 1.05f), 40)); yield return Roll("m4", .4f, t => Look(H(o + new Vector3(0, 0, -2.6f), 1.5f), H(o, 1), 44));
    }
    IEnumerator E1r()
    {
        World.Hour = 15.6f; var o = AutoTest.Wild(60, 200); Game.SetWarPublic(Fac.Player, Fac.Bandit); P.Teleport(o); yield return Wait(.5f); Drop(n => n.site == null); Dress(); P.TestLook(0, 5); Men(14, Fac.Zhi, o + new Vector3(0, 0, -4), 7); G.order = Game.Charge; for (int i = 0; i < 22; i++) { var n = Npc.Make("Bandit", Fac.Bandit, World.At(o.x + (i % 11 - 5) * 2.4f, o.z + 24 + i / 11 * 3), i % 2 == 0 ? Weapon.Rifle : Weapon.Dadao); n.maxHp = n.hp = 400; } yield return Wait(1.4f);
        bool fell = false; Vector3 eye = o + new Vector3(4, 0, 4.5f), aim = P.transform.position;
        yield return Roll("1r_rescue", 7, t => { if (!fell && t > .8f) { fell = true; P.Unsafe(); P.maxHp = P.hp = 1; P.Damage(9999, Actor.All.OfType<Npc>().First(n => n.fac == Fac.Bandit && !n.dead), P.Chest, Vector3.forward); } var to = G.Carried ? G.carrier.transform.position : P.transform.position; aim = Vector3.Lerp(aim, to, .08f); eye = Vector3.Lerp(eye, aim + new Vector3(5.2f, 0, -5.2f), t > 1.5f ? .06f : 0); Look(H(eye, 2.3f), aim + Up(1.1f), 46, Mathf.Sin(t * 8) * .25f); });
        G.Revive();
    }
}
#endif