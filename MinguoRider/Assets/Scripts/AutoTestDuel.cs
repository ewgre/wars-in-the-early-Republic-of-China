using System.Collections;
using System.Linq;
using UnityEngine;

public partial class AutoTest
{
    [System.Serializable] class PosOnly { public Vector3 pos; }
    IEnumerator PartDuel()
    {
        yield return W(.5f); HUD.Close(); World.Hour = 10; var v = World.Sites.First(s => s.kind == SiteKind.Village && s.isle == 0 && s.owner == Fac.Zhi); P.Teleport(v.Pos + Vector3.right * 4); G.Load(v, true); while (v.filling) yield return null; yield return W(.3f);
        for (int i = 0; i < 4; i++) G.Recruit(Fac.Zhi, 0); yield return W(.5f); yield return Duels(Role1(v, Role.Elder));
    }

    IEnumerator Out() { for (int i = 0; i < 40 && G.InRing; i++) yield return W(.2f); yield return W(.3f); }
    IEnumerator Duels(Npc el)
    {
        bool Paid(int m) => G.quest == Game.Quest.None && G.money > m; bool full = part == "duel"; float hp0 = P.maxHp; P.Teleport(el.transform.position + Vector3.right * 2); yield return W(.3f); var from = P.transform.position; int m0 = G.money; float ht = G.heat.Sum(); var men = G.party.ToList(); P.maxHp = P.hp = 100;
        G.Begin(Game.Quest.Duel, el); var r = G.rival; yield return W(.8f); if (full) yield return Shot("duel_count");
        bool alone = !Actor.All.Any(a => a && !a.dead && a != P && a != r && Vector3.Distance(a.transform.position, P.transform.position) < 60); float gap = Vector3.Distance(r.transform.position, P.transform.position);
        Check("進到比武場，只有兩個人", G.InRing && alone && Vector3.Distance(P.transform.position, from) > 200 && gap < 14, $"離原地 {Vector3.Distance(P.transform.position, from):0} 離對手 {gap:0.0}");
        float r0 = r.hp; r.Damage(50, P, r.Chest, Vector3.forward); Check("倒數時誰都打不到誰", r.hp == r0 && !Game.Hostile(r, P) && G.RingCount > 0, $"倒數 {G.RingCount}");
        for (int i = 0; i < 40 && G.RingCount > 0; i++) yield return W(.2f); yield return W(.2f); Check("倒數完開打", Game.Hostile(r, P) && G.RingCount == 0); P.Equip(Weapon.Dadao); P.maxHp = P.hp = 5000; float d0 = 99; for (int i = 0; i < 24 && P.hp >= 5000; i++) { yield return W(.25f); d0 = Mathf.Min(d0, Vector3.Distance(r.transform.position, P.transform.position)); } Check("對手會走過來動手", P.hp < 5000 && d0 < 4, $"最近 {d0:0.0} 體力 {P.hp:0}"); if (full) yield return Shot("duel_fight");
        var cc = P.GetComponent<CharacterController>(); float top = 0; for (int k = 0; k < 4; k++) { for (int i = 0; i < 80; i++) cc.Move(Quaternion.Euler(0, k * 90, 0) * Vector3.forward * .3f); top = Mathf.Max(top, Mathf.Abs(P.transform.position.x - G.RingMid.x), Mathf.Abs(P.transform.position.z - G.RingMid.z)); P.Teleport(G.RingMid); } Check("走不出比武場", G.InRing && top > 9 && top < 13.5f, $"最遠 {top:0.0}");
        Check("比武時存檔記的是原來的地方", Vector3.Distance(JsonUtility.FromJson<PosOnly>(G.FileText).pos, from) < 3);
        var oldSide = G.allegiance; G.allegiance = r.fac; r.angry = false;
        float beforeHit = r.hp; r.Damage(10, P, r.Chest, Vector3.forward); G.allegiance = oldSide;
        Check("同勢力比武也能受傷", r.hp < beforeHit);
        P.maxHp = P.hp = 100; r.Damage(9999, P, r.Chest, Vector3.forward); yield return null; Check("比武點到為止", Paid(m0) && !r.dead && G.heat.Sum() <= ht);
        float dh = r.hp; foreach (var gun in new[] { false, true }) { if (gun) P.Equip(Weapon.Pistol); for (int i = 0; i < 3; i++) r.Damage(60, P, r.Chest, Vector3.forward); } yield return W(.4f); Check("認輸後多打幾下沒事", !r.dead && r.hp >= dh && G.heat.Sum() <= ht && !Actor.All.OfType<Npc>().Any(n => !n.dead && n.target == P), $"通緝 {G.heat.Sum() - ht:0}");
        yield return Out(); Check("打完回到原來的地方", !G.InRing && !r && Vector3.Distance(P.transform.position, from) < 5 && !GameObject.Find("Ring"), $"差 {Vector3.Distance(P.transform.position, from):0.0}"); Check("弟兄都還在原地等", men.All(n => n && !n.dead && Vector3.Distance(n.transform.position, from) < 60), men.Count + " 人"); if (full) yield return Shot("duel_back");
        m0 = G.money; P.hp = 100; G.Begin(Game.Quest.Duel, el); r = G.rival; for (int i = 0; i < 40 && G.RingCount > 0; i++) yield return W(.2f); yield return W(.2f); P.Damage(9999, r, P.Chest, Vector3.back); yield return null; Check("輸了只是被打趴，不會死", !P.dead && G.quest == Game.Quest.None && G.money == m0); r.Damage(60, P, r.Chest, Vector3.forward); r.Damage(9999, P, r.Chest, Vector3.forward); yield return Out(); Check("輸了也會回來，不算犯法", !G.InRing && Vector3.Distance(P.transform.position, from) < 5 && G.heat.Sum() <= ht);
        G.Begin(Game.Quest.Duel, el); yield return W(.5f); G.EndQuest(); yield return Out(); Check("中途放棄也會回來", !G.InRing && Vector3.Distance(P.transform.position, from) < 5);
        if (full) { G.Save(); G.Begin(Game.Quest.Duel, el); yield return W(.5f); G.Load(); yield return W(1.5f); Check("比武中讀檔不會卡在場裡", !G.InRing && G.quest == Game.Quest.None && Vector3.Distance(P.transform.position, from) < 12, $"差 {Vector3.Distance(P.transform.position, from):0.0}"); }
        P.maxHp = P.hp = hp0;
    }
}
