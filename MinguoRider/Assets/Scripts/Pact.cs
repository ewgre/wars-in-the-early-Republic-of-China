using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>寫信給軍閥：問候、送禮、結盟。成不成看交情，也看他這陣子的心情。盟友可以請來一起攻城或守城。</summary>
public partial class Game
{
    public const int PactMax = 3, AidCost = 8; public readonly float[] temper = NewTemper(); public readonly bool[] pact = new bool[Factions.N]; readonly int[] aidDay = new int[Factions.N];
    public int mailTo = -1, mailKind; public float mailAt; static readonly string[] MailName = { "問候", "附上厚禮", "提議結盟", "邀請出兵" }; static readonly int[] MailCost = { 10, 120, 30, 30 };
    static float[] NewTemper() { var t = new float[Factions.N]; for (int i = 0; i < t.Length; i++) t[i] = 50; return t; }

    public string Mood(Fac f) { float t = temper[(int)f]; return t < 20 ? "暴怒" : t < 40 ? "煩悶" : t < 60 ? "平靜" : t < 80 ? "不錯" : "春風得意"; }
    /// <summary>結盟的把握：交情為主，心情為輔。交情太淺，心情再好也沒用。</summary>
    public float PactOdds(Fac f) { float r = rel[(int)f]; if (AtWar(Fac.Player, f) || f == Fac.Japan) return 0; return Mathf.Clamp((r - 5) / 60 + (temper[(int)f] - 50) / 110, .02f, r < 10 ? .1f : .95f); }
    static string OddsWord(float k) => k >= .7f ? "很有把握" : k >= .4f ? "一半一半" : k >= .15f ? "希望不大" : "幾乎不可能";

    void LetterMenu(Fac f, Action back)
    {
        int i = (int)f; string n = Factions.Name[i], who = Factions.Of(f).ruler; var o = new List<(string, Action)>(); Action me = () => LetterMenu(f, back); string t = $"關係 {rel[i]:0}　　心情 {Mood(f)}\n\n";
        if (AtWar(Fac.Player, f)) t += "兩軍正在交戰，信使過不去。先談和，再寫信。";
        else if (mailTo >= 0) t += $"給{Factions.Of((Fac)mailTo).ruler}的信還在路上，等他回信再寫下一封。";
        else
        {
            for (int k = 0; k < 3; k++) { int q = k; if (k == 2 && (pact[i] || allegiance == f)) continue; o.Add(($"{MailName[k]}　{MailCost[k]} 大洋", () => { if (SendMail(f, q)) back(); else me(); })); }
            t += pact[i] ? "你們是盟友。可以邀他一起去打共同的敵人；攻城或守城時，也可以請他相助。" : $"結盟的把握　{OddsWord(PactOdds(f))}\n\n交情越深越容易答應；他心情差的時候，別急著開口。\n盟友不會跟你開戰，攻城或守城時可以請他出兵。";
        }
        if (pact[i]) o.Insert(0, ("邀請他一起出兵", () => JoinMenu(f, me))); if (pact[i]) o.Add(("解除盟約", () => { EndPact(f, $"你和{n}解除了盟約"); AddRel(f, -15); back(); })); o.Add(("返回", back)); HUD.Menu("寫信給" + who, t, o.ToArray()); HUD.back = back;
    }

    public bool SendMail(Fac f, int kind)
    {
        if (mailTo >= 0) return false; if (kind == 2 && pact.Count(x => x) >= PactMax) { HUD.Toast($"最多只能有 {PactMax} 個盟友"); return false; } if (money < MailCost[kind]) { HUD.Toast("大洋不夠"); return false; }
        money -= MailCost[kind]; mailTo = (int)f; mailKind = kind; mailAt = Clock + .2f; Sfx.Play("coin", Player.I.transform.position); HUD.Toast($"信使出發了，等{Factions.Of(f).ruler}回信"); return true;
    }

    /// <summary>每秒：信到了沒、盟約還在不在。</summary>
    void MailTick()
    {
        for (int i = 0; i < pact.Length; i++) if (pact[i]) { if (defeated[i]) pact[i] = false; else if (rel[i] <= -20) EndPact((Fac)i, $"{Factions.Name[i]}撕毀了盟約"); else if (rel[i] < 0 || AtWar(Fac.Player, (Fac)i)) EndPact((Fac)i, $"交情淡了，{Factions.Name[i]}不再是你的盟友"); }
        if (mailTo < 0 || Clock < mailAt || HUD.Modal || Player.I.dead || battle != null && battle.live) return; Reply();
    }
    public bool Reply(float luck = -1)
    {
        var f = (Fac)mailTo; int i = mailTo, kind = mailKind; mailTo = -1; if (i < 0 || defeated[i]) return false; string n = Factions.Name[i], who = Factions.Of(f).ruler, say; bool ok = true; float t = temper[i];
        if (AtWar(Fac.Player, f)) { HUD.Toast($"兩軍開戰，給{who}的信被退了回來"); return false; }
        if (kind == JoinSay) return JoinReply(f, luck);
        if (kind == 0) { ok = t >= 20; AddRel(f, ok ? t >= 60 ? 6 : 4 : -2); temper[i] = Mathf.Min(100, t + 4); say = ok ? "「來信收到，多謝記掛。得空到我這裡喝茶。」" : "「老子正煩著，少來這套！」信被揉成一團退了回來。"; }
        else if (kind == 1) { AddRel(f, 10); temper[i] = Mathf.Min(100, t + 15); say = "「這份禮我很喜歡。你這個朋友，我記住了。」"; }
        else if (ok = (luck < 0 ? Random.value : luck) < PactOdds(f))
        {
            pact[i] = true; rel[i] = Mathf.Max(rel[i], 30); temper[i] = Mathf.Min(100, t + 8); declared[i] = false; for (var e = Fac.Zhi; e <= Fac.Red; e++) if (e != f && !defeated[(int)e] && war[(int)e, i] && rel[(int)e] > -10) rel[(int)e] = Mathf.Max(-10, rel[(int)e] - 6); say = $"「好！從今天起，你的事就是我的事。」\n\n你和{n}結為盟友。你可以邀他一起去打共同的敵人；攻城或守城時，也可以請他相助。"; Sfx.Play("gong", Player.I.transform.position, .7f);
        }
        else { AddRel(f, -3); temper[i] = Mathf.Max(0, t - 6); say = rel[i] < 25 ? "「你我交情還不到這一步。先把朋友做好，再談結盟。」" : t < 40 ? "「我這裡一堆爛事，沒心情談這個。過陣子再說。」" : "「結盟是大事，容我再想想。」"; }
        HUD.Menu(who + "的回信", say + $"\n\n關係 {rel[i]:0}　　心情 {Mood(f)}", ("收下", null)); return ok;
    }
    void EndPact(Fac f, string say) { pact[(int)f] = false; HUD.Toast(say); }

    /// <summary>每個月心情都會變；打了勝仗高興，丟了地盤就煩。</summary>
    void PactMonth() { for (int i = 1; i < (int)Fac.Japan; i++) temper[i] = Mathf.Clamp(Mathf.Lerp(temper[i], 50, .2f) + Random.Range(-18f, 18f), 0, 100); }
    void TemperOf(Fac won, Fac lost) { temper[(int)won] = Mathf.Min(100, temper[(int)won] + 10); temper[(int)lost] = Mathf.Max(0, temper[(int)lost] - 16); }

    // ============================================================ 請盟友出兵
    /// <summary>這一仗誰能來幫忙：盟友、沒有和對手同一陣營、這兩個月沒請過。</summary>
    public IEnumerable<Fac> Helpers(Fac foe) => Enumerable.Range(1, (int)Fac.Japan - 1).Select(i => (Fac)i).Where(f => pact[(int)f] && f != foe && f != allegiance && !Allied(f, foe) && !Chronicle.AtPeace(f, foe) && day >= aidDay[(int)f] && (battle == null || battle.help <= 0));
    /// <summary>打仗時臨時請盟友，他也是自己決定來不來；拒絕了這個月就別再問。</summary>
    public float AidOdds(Fac f, Fac foe) { float k = JoinOdds(f, foe); return k > 0 ? k : .2f; }
    public bool CallAlly(Fac f, float luck = -1)
    {
        var g = battle; if (g == null || g.side < 0 || g.site == null) return false; var foe = g.side == 0 ? g.b : g.a; if (!Helpers(foe).Contains(f)) return false; if ((luck < 0 ? Random.value : luck) >= AidOdds(f, foe)) { aidDay[(int)f] = day + 1; AddRel(f, -1); HUD.Toast($"{Factions.Of(f).ruler}不肯出兵，下個月才能再請"); return false; } g.aid = f; g.help = g.site.Size == 2 ? 24 : 16; aidDay[(int)f] = day + 2; AddRel(f, -AidCost); if (Factions.Military(foe)) SetWar(f, foe, true); HUD.Toast($"{Factions.Name[(int)f]}派了 {g.help} 人來助陣"); Sfx.Play("gong", Player.I.transform.position, .6f); return true;
    }

    void SavePact(SaveData d) { d.temper = temper.Select(x => Mathf.RoundToInt(x)).ToArray(); d.pact = pact.Select(x => x ? 1 : 0).ToArray(); d.aidDay = (int[])aidDay.Clone(); d.mail = new[] { mailTo, mailKind, Mathf.RoundToInt(mailAt * 100), mailAim }; d.joins = SaveJoin(); d.auto = AutoState(); d.inside = SaveInside(); }
    /// <summary>舊存檔沒有這些：心情都是平靜，沒有盟友。</summary>
    void LoadPact(SaveData d)
    {
        for (int i = 0; i < Factions.N; i++) { temper[i] = d.temper != null && i < d.temper.Length ? d.temper[i] : 50; pact[i] = d.pact != null && i < d.pact.Length && d.pact[i] == 1; aidDay[i] = d.aidDay != null && i < d.aidDay.Length ? d.aidDay[i] : 0; }
        bool m = d.mail != null && d.mail.Length >= 3; mailTo = m ? d.mail[0] : -1; mailKind = m ? Mathf.Clamp(d.mail[1], 0, 3) : 0; mailAim = m && d.mail.Length > 3 ? d.mail[3] : -1; LoadJoin(d.joins); mailAt = m ? d.mail[2] / 100f : 0; LoadAuto(d.auto); LoadInside(d.inside);
    }
}
