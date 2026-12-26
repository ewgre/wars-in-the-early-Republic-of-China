using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>邀請盟友一起出兵：挑一個共同的敵人和一座城，寫信去問。答不答應看交情、心情、他和對方的恩怨，還有他自己守不守得住。</summary>
public partial class Game
{
    public int mailAim = -1; const int JoinSay = 3; const float JoinDays = 4; static int JoinMen => Web.Pick(18, 14, 12);

    static bool Weak(Fac f) => World.Sites.Count(s => s.Capturable && s.owner == f) <= 2;
    /// <summary>對方答應一起打的機會；不是盟友、或和對手同一陣營就不可能。</summary>
    public float JoinOdds(Fac f, Fac foe)
    {
        int i = (int)f; if (!pact[i] || f == foe || defeated[i] || !Factions.Military(foe) || Allied(f, foe) || Chronicle.AtPeace(f, foe)) return 0;
        float k = .5f + (rel[i] - 40) / 120 + (temper[i] - 50) / 160 + (AtWar(f, foe) ? .15f : -.15f) - (Weak(f) ? .25f : 0); if (foe == Fac.Japan && (f == Fac.Feng || f == Fac.Wan) && !AtWar(f, foe)) k -= .25f;      // 這兩派靠日本撐腰，不太願意翻臉
        return Mathf.Clamp(k * .25f, .05f, .3f);      // 一般盟友大約兩成
    }
    IEnumerable<Site> JoinSites(Fac f) { var p = Player.I.transform.position; return World.Sites.Where(s => s.Capturable && s.calm <= 0 && AtWar(Fac.Player, s.owner) && JoinOdds(f, s.owner) > 0 && !LastStand(s)).OrderBy(s => Flat(s.Pos, p)); }
    bool Joining(Fac f) => armies.Any(a => a.fac == f && a.join != null);
    bool JoinTakes(Site s, Fac f) => armies.Any(a => a.fac == f && a.join == s);
    /// <summary>盟友正在幫你打這一派，這段時間他們不會忽然議和。</summary>
    bool Joined(Fac a, Fac b) => armies.Any(x => x.join != null && (x.fac == a && x.join.owner == b || x.fac == b && x.join.owner == a));

    /// <summary>先選打誰，再選打哪一座城。</summary>
    void JoinMenu(Fac f, Action back)
    {
        int i = (int)f; string n = Factions.Name[i]; var o = new List<(string, Action)>(); string t = $"關係 {rel[i]:0}　　心情 {Mood(f)}\n\n"; Action me = () => JoinMenu(f, back);
        if (Joining(f)) t += $"{n}的部隊正在替你打{armies.First(a => a.fac == f && a.join != null).join.name}。";
        else if (mailTo >= 0) t += $"給{Factions.Of((Fac)mailTo).ruler}的信還在路上，等他回信再寫下一封。";
        else if (day < aidDay[i]) t += $"他的部隊需要休整，還要 {aidDay[i] - day} 個月才能再請。";
        else
        {
            foreach (var g in JoinSites(f).GroupBy(s => s.owner)) { var foe = g.Key; o.Add(($"一起打{Factions.Name[(int)foe]}　{OddsWord(JoinOdds(f, foe))}", () => JoinPick(f, foe, me))); }
            t += o.Count == 0 ? "現在沒有可以一起打的敵人。先和對方宣戰。" : "想請他一起打誰？\n\n他多半會拒絕。交情深、心情好、本來就和對方有仇，機會大一點。\n他打下的城歸他，你打下的歸你。";
        }
        o.Add(("返回", back)); HUD.Menu($"邀請{n}出兵", t, o.ToArray()); HUD.back = back;
    }
    void JoinPick(Fac f, Fac foe, Action back)
    {
        var o = new List<(string, Action)>(); foreach (var x in JoinSites(f).Where(s => s.owner == foe).Take(8)) { var s = x; o.Add(($"{s.name}　{GuessText(s, false)}", () => { if (Invite(f, s)) HUD.Close(); else JoinPick(f, foe, back); })); }
        o.Add(("返回", back)); HUD.Menu($"一起打{Factions.Name[(int)foe]}", $"請{Factions.Name[(int)f]}打哪一座城？　信使 {MailCost[JoinSay]} 大洋\n離你近的排在前面。你也帶兵過去，他們會加入你的攻城。", o.ToArray()); HUD.back = back;
    }
    public bool Invite(Fac f, Site s) { if (day < aidDay[(int)f] || Joining(f) || JoinOdds(f, s.owner) <= 0 || !SendMail(f, JoinSay)) return false; mailAim = World.Sites.IndexOf(s); return true; }

    bool JoinReply(Fac f, float luck)
    {
        int i = (int)f; string n = Factions.Name[i], who = Factions.Of(f).ruler, say; var s = mailAim >= 0 && mailAim < World.Sites.Count ? World.Sites[mailAim] : null; mailAim = -1; if (s == null) return false;
        if (Mine(s) || !AtWar(Fac.Player, s.owner) || !pact[i]) { HUD.Toast($"情況變了，{who}沒有出兵"); return false; }
        float k = JoinOdds(f, s.owner); bool ok = (luck < 0 ? Random.value : luck) < k;
        if (ok)
        {
            aidDay[i] = day + 2; AddRel(f, -AidCost); SetWar(f, s.owner, true); int c = 0; foreach (var a in armies.Where(a => a.fac == f)) { if (!a.live) { if (a.n <= 0) a.pos = JoinHome(f, s); a.n = Mathf.Max(a.n, Mathf.RoundToInt(JoinMen * Chronicle.Era(f))); } a.join = s; a.joinTill = Clock + JoinDays; a.joinNear = false; Head(a, s); c += a.n; }
            say = $"「好，{s.name}這一仗，算我一份！」\n\n{n}派出 {c} 人，正往{s.name}前進。你帶兵過去攻城，他們到了就會加入。"; Sfx.Play("gong", Player.I.transform.position, .7f);
        }
        else
        {
            aidDay[i] = day + 1; AddRel(f, -1); say = temper[i] < 40 ? "「我這裡一堆爛事，走不開。這次就別算我了。」" : Weak(f) ? "「我自己的地盤都快守不住了，哪還有兵借你？」" : !AtWar(f, s.owner) ? $"「我和{Factions.Name[(int)s.owner]}沒仇，犯不著為你結這個怨。」" : rel[i] < 45 ? "「你我交情還沒到替你拼命的地步。」" : "「弟兄們剛打完仗，讓他們喘口氣。下回吧。」"; say += "\n\n下個月可以再請一次。";
        }
        var o = new List<(string, Action)>(); if (ok) o.Add(($"在地圖標記{s.name}", () => { SetWaypoint(s.Pos); HUD.Close(); })); o.Add(("收下", null)); HUD.Menu(who + "的回信", say, o.ToArray()); return ok;
    }
    static Vector3 JoinHome(Fac f, Site t) { var p = Player.I.transform.position; var h = World.Sites.Where(s => s.owner == f && s.Capturable).OrderBy(s => Flat(s.Pos, t.Pos) + (Flat(s.Pos, p) < LoadR ? 5000 : 0)).FirstOrDefault() ?? Seat(f); return h.Pos + new Vector3(12, 0, -18); }
    void Head(Army a, Site s) { if (a.live && World.Isle(a.pos.x, a.pos.z) != s.isle || a.target == s) return; a.target = s; foreach (var u in a.units) if (u) { u.march = Spot(s); u.home = s.Pos; } }

    /// <summary>每秒：盟友的部隊往約好的城去；到了就打，你也在攻城就併進來。</summary>
    void JoinTick()
    {
        foreach (var a in armies)
        {
            var s = a.join; if (s == null) continue; string n = Factions.Name[(int)a.fac] + a.lord; string end = null;
            if (s.owner == a.fac) end = $"{Factions.Name[(int)a.fac]}打下了{s.name}"; else if (Mine(s)) end = $"{s.name}到手了，{n}帶兵回去了"; else if (!pact[(int)a.fac] || !AtWar(a.fac, s.owner)) end = $"{n}不再幫你打{s.name}，撤兵了"; else if (a.n <= 3) end = $"{n}在{s.name}打光了人馬，撤了"; else if (Clock > a.joinTill) end = $"{n}久攻不下{s.name}，撤兵了";
            if (end != null) { foreach (var b in armies) if (b != a && b.fac == a.fac && (s.owner == a.fac || Mine(s))) b.join = null; a.join = null; a.wait = 60; HUD.Toast(end); continue; }
            var g = battle; if (g != null && g.site == s && g.side == 0 && !a.live && Flat(a.pos, s.Pos) < 330 && (g.help <= 0 || g.aid == a.fac)) { g.aid = a.fac; g.help += a.n; HUD.Toast($"{n}帶 {a.n} 人趕到，和你一起攻城"); Sfx.Play("gong", Player.I.transform.position, .6f); a.n = 0; a.wait = 150; a.join = null; continue; }
            if (!a.joinNear && Flat(a.pos, s.Pos) < 60) { a.joinNear = true; HUD.Toast($"{n}的 {a.n} 人到了{s.name}城外"); } Head(a, s);
        }
    }
    int[] SaveJoin() => armies.Select((a, i) => (a, i)).Where(x => x.a.join != null).SelectMany(x => new[] { x.i, World.Sites.IndexOf(x.a.join), Mathf.RoundToInt(x.a.joinTill * 100) }).ToArray();
    void LoadJoin(int[] d) { foreach (var a in armies) { a.join = null; a.joinNear = false; } for (int i = 0; d != null && i + 2 < d.Length; i += 3) if (d[i] >= 0 && d[i] < armies.Count && d[i + 1] >= 0 && d[i + 1] < World.Sites.Count) { var a = armies[d[i]]; a.join = World.Sites[d[i + 1]]; a.joinTill = d[i + 2] / 100f; Head(a, a.join); } }
}
