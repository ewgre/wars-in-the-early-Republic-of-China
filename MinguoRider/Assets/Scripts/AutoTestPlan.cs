using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class AutoTest
{
    /// <summary>攻城前的選單、兵力預估、撤退、請盟友，以及守軍是不是都從城裡出來。</summary>
    IEnumerator PartPlan()
    {
        yield return W(.5f); HUD.Close(); World.Hour = 11; P.maxHp = P.hp = 1e6f; WipeAll(); G.skill[2] = 10; G.money = 99999;
        foreach (var name in new[] { "保定", "北京" })
        {
            var s = G_Site(name); var foe = s.owner; Fac pal = name == "保定" ? Fac.Jin : Fac.Gui; if (pal == foe) pal = Fac.Yue; if (!Game.AtWar(Fac.Player, foe)) G.DeclareWar(foe); G.rel[(int)pal] = 60; G.pact[(int)pal] = true;
            P.Teleport(World.At(s.c.x + 8, s.c.y - s.half - 150)); yield return W(.5f); while (G.Heads < 14) G.Recruit(Fac.Gui); foreach (var n in G.party) { n.maxHp = n.hp = 9999; } G.Load(s, true); yield return W(1.5f);
            var (lo, hi) = G.Guess(s, false); var (lo2, hi2) = G.Guess(s, true); log.Add($"INFO {s.name} 自己攻 {lo}～{hi}　大軍攻 {lo2}～{hi2}"); Check(s.name + "預估合理", lo >= 20 && hi > lo && hi <= 260);
            G.testAsk = G.testAssault = true; P.Teleport(World.At(s.c.x + 8, s.c.y - s.half - 46)); foreach (var n in G.party) n.JumpTo(P.transform.position + new Vector3(Random.Range(-6f, 6f), 0, -4 - Random.Range(0f, 6f))); P.TestLook(0, 8); float t0 = Time.time; while (!HUD.Modal && Time.time - t0 < 6) yield return null; Check("逼近時先跳選單", HUD.Modal && HUD.Find("攻城") >= 0 && HUD.Find("撤退") >= 0 && HUD.Find("出兵相助") >= 0 && G.battle == null, HUD.LastTitle); yield return Shot("plan_menu_" + s.Size);
            Pick("撤退"); yield return W(.5f); float away = Flat(P.transform.position, s.Pos); Check("撤退離得夠遠", away > 190 && !HUD.Modal && G.battle == null, $"{away:0} 公尺"); Check("弟兄跟著撤", G.party.Where(n => n && !n.dead).All(n => Flat(n.transform.position, P.transform.position) < 40), $"最遠 {G.party.Max(n => Flat(n.transform.position, P.transform.position)):0}");
            P.Teleport(World.At(s.c.x + 8, s.c.y - s.half - 46)); foreach (var n in G.party) n.JumpTo(P.transform.position + new Vector3(Random.Range(-6f, 6f), 0, -4 - Random.Range(0f, 6f))); var seen = new HashSet<Npc>(Actor.All.OfType<Npc>()); Check("開打", G.Assault(s) && G.battle != null && G.battle.site == s, G.battle?.name); int nb = G.battle.Nb; Check("實際守軍在預估裡", nb >= lo - 10 && nb <= hi + 10, $"{nb}"); Check("盟友出兵", G.CallAlly(pal) && !G.CallAlly(pal));
            int inn = 0, outs = 0, near = 0, mates = 0; string bad = ""; float step = Time.realtimeSinceStartup, close = 1e9f; int kills = 0; Time.timeScale = 2; t0 = Time.time;
            while (G.battle != null && Time.time - t0 < 75)
            {
                foreach (var n in Actor.All.OfType<Npc>().ToArray()) { if (!seen.Add(n)) continue; if (n.fac == pal) { mates++; continue; } if (n.fac != foe || n.dead) continue; var q = n.transform.position; bool io = Mathf.Abs(q.x - s.c.x) < s.half + 3 && Mathf.Abs(q.z - s.c.y) < s.half + 3; if (io) inn++; else { outs++; bad += $" ({q.x - s.c.x:0},{q.z - s.c.y:0})"; } float d = Flat(q, P.transform.position); close = Mathf.Min(close, d); if (d < 20) near++; }
                if (Time.time - step > .5f) { step = Time.time; var e = Actor.All.OfType<Npc>().Where(n => n.fac == foe && !n.dead && Flat(n.transform.position, s.Pos) < s.half + 60).OrderBy(n => Flat(n.transform.position, P.transform.position)).FirstOrDefault(); if (e) { e.Damage(99999, P, e.Chest, Vector3.forward); kills++; } }
                yield return null;
            }
            Time.timeScale = 1; Check(s.name + "守軍都從城裡出來", inn > 5 && outs == 0, $"城內 {inn} 城外 {outs}{bad}　最近 {close:0} 公尺　打倒 {kills}"); Check("沒有貼著臉冒出來", near == 0, $"{near}"); Check("盟友到場", mates >= 8, $"{mates}"); yield return Shot("plan_fight_" + s.Size);
            if (G.battle != null) { G.Withdraw(s.Pos); Check("打到一半也能撤", G.battle == null && Flat(P.transform.position, s.Pos) > 190); } HUD.Close(); G.testAsk = G.testAssault = false; WipeAll(); G.Unload(s); yield return W(.5f);
        }
        G.testAsk = G.testAssault = false;
    }

    /// <summary>寫信、心情、結盟、毀約、存檔。</summary>
    IEnumerator PartPact()
    {
        yield return W(.5f); HUD.Close(); G.money = 5000; var f = Fac.Jin; int i = (int)f; for (int k = 1; k < G.rel.Length; k++) G.rel[k] = 0; G.temper[i] = 50; float a = G.PactOdds(f); G.rel[i] = 40; float b = G.PactOdds(f); G.temper[i] = 95; float c = G.PactOdds(f); G.temper[i] = 5; float d = G.PactOdds(f); Check("交情越好把握越大", b > a && c > b && d < b, $"{a:0.00} {b:0.00} {c:0.00} {d:0.00}"); Check("日本不結盟", G.PactOdds(Fac.Japan) == 0);
        G.temper[i] = 80; Check("寄得出信", G.SendMail(f, 1) && G.money == 4880); Check("一次一封", !G.SendMail(Fac.Gui, 0)); float r0 = G.rel[i]; yield return null; G.Reply(); yield return W(.2f); yield return Shot("pact_reply"); Check("送禮加好感", G.rel[i] > r0 && G.temper[i] > 80, $"{G.rel[i]:0}"); HUD.Close();
        G.SendMail(f, 2); G.Save(); G.mailTo = -1; G.temper[i] = 10; G.Load(); HUD.Close(); Check("信和心情存得住", G.mailTo == i && G.mailKind == 2 && G.temper[i] > 80, $"{G.mailTo} {G.temper[i]:0}"); r0 = G.rel[i]; Check("運氣不好會被拒絕", !G.Reply(.99f) && !G.pact[i] && G.rel[i] < r0); HUD.Close(); G.SendMail(f, 2); Check("答應結盟", G.Reply(0) && G.pact[i]); HUD.Close(); G.Save(); G.pact[i] = false; G.Load(); HUD.Close(); Check("盟約存得住", G.pact[i]);
        G.SendMail(Fac.Gui, 0); float cl = G.mailAt; Check("回信要等", cl > G.Clock); float t0 = Time.time; Time.timeScale = 20; while (G.mailTo >= 0 && Time.time - t0 < 900) { P.hp = P.maxHp; yield return null; } Time.timeScale = 1; Check("時間到就回信", G.mailTo < 0 && HUD.Modal, $"{Time.time - t0:0} 秒"); HUD.Close(); G.OpenFaction(f); yield return W(.2f); yield return Shot("pact_list"); HUD.Close(); G.rel[i] = 50; G.pact[i] = true; G.DeclareWar(f); Check("宣戰就毀約", !G.pact[i] && Game.AtWar(Fac.Player, f)); Check("開戰寄不出去也結不了盟", G.PactOdds(f) == 0); G.pact[(int)Fac.Gui] = true; G.rel[(int)Fac.Gui] = -5; yield return W(2.5f); Check("交情沒了就散夥", !G.pact[(int)Fac.Gui]); HUD.Close();
    }

    /// <summary>偷和搶分開：偷要看站位，失手才犯案。</summary>
    IEnumerator PartTheft()
    {
        yield return W(.5f); HUD.Close(); World.Hour = 11; WipeAll(); G.money = 100; var s = G_Site("保定"); P.Teleport(s.Pos + new Vector3(9, 0, -9)); G.Load(s, true); yield return W(1);
        Npc Civ() => Actor.All.OfType<Npc>().Where(n => n.fac == Fac.Civil && n.role == Role.None && !n.dead && !n.Broke).OrderBy(n => Flat(n.transform.position, P.transform.position)).First();
        var v = Civ(); P.Teleport(v.transform.position - v.transform.forward * 1.6f); yield return null; float back = G.StealOdds(v); P.Teleport(v.transform.position + v.transform.forward * 1.6f); yield return null; float face = G.StealOdds(v); Check("背後比較容易", back > face + .3f, $"{back:0.00} {face:0.00}");
        P.Teleport(v.transform.position - v.transform.forward * 1.4f); P.TestLook(Quaternion.LookRotation(v.transform.position - P.transform.position).eulerAngles.y, 8); yield return null; yield return null; string pr = P.prompt; yield return Shot("theft_prompt"); Check("提示有搶和偷", pr != null && pr.Contains("搶劫") && pr.Contains("偷竊"), pr);
        float h0 = G.heat.Sum(); int m0 = G.money; Check("偷到錢沒人知道", G.Steal(v, 0) && G.money > m0 && G.heat.Sum() <= h0, $"+{G.money - m0}"); Check("同一個人不能再偷", !G.Steal(v, 0)); var w = Civ(); m0 = G.money; Check("失手會被通緝", !G.Steal(w, 1) && G.money == m0 && G.heat.Sum() > h0, $"{G.heat.Sum():0}"); float h1 = G.heat.Sum() - h0; for (int k = 0; k < G.heat.Length; k++) G.heat[k] = 0; G.Rob(Civ()); Check("搶劫罪比較重", G.heat.Sum() > h1, $"{h1:0} / {G.heat.Sum():0}"); HUD.Close();
    }

    /// <summary>買車、叫車、存檔、撞毀後修好。</summary>
    IEnumerator PartAuto()
    {
        yield return W(.5f); HUD.Close(); World.Hour = 11; P.maxHp = P.hp = 1e6f; WipeAll(); G.money = 3000; var s = G_Site("保定"); P.Teleport(s.Pos + new Vector3(9, 0, -9)); G.Load(s, true); Npc k = null; float w0 = Time.time; while (!k && Time.time - w0 < 20) { yield return null; k = Actor.All.OfType<Npc>().FirstOrDefault(n => n.role == Role.Dealer && n.site == s); } Check("城裡有車行", k); if (!k) yield break;
        P.Teleport(k.transform.position + k.transform.forward * 2); P.TestLook(Quaternion.LookRotation(k.transform.position - P.transform.position).eulerAngles.y, 6); yield return W(.3f); yield return Shot("auto_dealer"); G.Talk(k); yield return W(.2f); yield return Shot("auto_menu"); Pick("買轎車"); Check("可以選顏色", HUD.Find("墨綠") >= 0); Pick("墨綠"); Check("買到車", G.auto != null && G.auto.paint == 3 && G.money == 2400, $"{G.money}");
        P.Teleport(Wild()); P.TestLook(0, 8); yield return W(.5f); float t0 = Time.time; G.CallCar(); while ((G.auto.obj == null || G.auto.obj.coming) && Time.time - t0 < 60) yield return null; Check("野外叫得到車", G.auto.obj && Flat(G.auto.obj.transform.position, P.transform.position) < 12, $"{Time.time - t0:0} 秒 {(G.auto.obj ? Flat(G.auto.obj.transform.position, P.transform.position) : -1):0.0} 公尺"); yield return W(1); P.TestLook(Quaternion.LookRotation(G.auto.obj.transform.position - P.transform.position).eulerAngles.y, 8); yield return W(.5f); yield return Shot("auto_here");
        float h0 = G.heat.Sum(); P.EnterVehicle(G.auto.obj); yield return W(.5f); Check("開自己的車不犯法", P.car == G.auto.obj && G.heat.Sum() <= h0); P.ExitVehicle(); yield return W(.3f); G.auto.obj.hp = 200; yield return null; G.Save(); G.auto = null; G.Load(); HUD.Close(); yield return W(.5f); Check("車存得住", G.auto != null && G.auto.paint == 3 && Mathf.Abs(G.auto.obj.hp - 200) < 2 && G.auto.obj, $"{G.auto?.hp}");
        for (int j = 0; j < 2; j++) { P.Teleport(Wild() + new Vector3(j * 300 + 200, 0, j * 260)); yield return W(1.5f); G.CallCar(); t0 = Time.time; while ((G.auto.obj == null || G.auto.obj.coming || Flat(G.auto.obj.transform.position, P.transform.position) > 30) && Time.time - t0 < 60) yield return null; Check($"換地方再叫 {j + 1}", G.auto.obj && Flat(G.auto.obj.transform.position, P.transform.position) < 14, $"{Time.time - t0:0} 秒 {P.transform.position}"); }
        G.auto.obj.Damage(99999, null); yield return W(1.5f); Check("毀了送修", G.auto != null && G.auto.until > G.Clock); G.CallCar(); yield return W(1); Check("修好前叫不到", G.auto.obj == null); G.auto.until = 0; int m0 = G.money; Check("換卡車有折抵", G.BuyAuto(1, 0) && m0 - G.money == 550 && G.auto.kind == 1, $"{m0 - G.money}"); t0 = Time.time; while ((G.auto.obj == null || G.auto.obj.coming) && Time.time - t0 < 50) yield return null; Check("卡車開得來", G.auto.obj && Flat(G.auto.obj.transform.position, P.transform.position) < 14, $"{Time.time - t0:0} 秒"); yield return Shot("auto_truck"); HUD.Close();
    }
}
