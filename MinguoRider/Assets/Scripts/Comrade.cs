using System.Linq;
using UnityEngine;

/// <summary>並肩作戰過的友軍：你幫過的那一方，不論輸贏，打完仗都不會對你開火；除非你自己先動手。</summary>
public partial class Game
{
    const float Grace = 20; float warnAt = -99;

    /// <summary>這場仗你幫的是哪一派；沒幫誰就是 null。</summary>
    static Fac? Backed(Battle g) { if (g == null || g.side < 0) return null; var f = g.side == 0 ? g.a : g.b; return f == Fac.Player ? (Fac?)null : f; }

    static void Befriend(Npc n) { n.ally = true; n.angry = false; n.palUntil = Time.time + Grace; if (n.target && n.target.fac == Fac.Player) n.target = null; }

    /// <summary>仗打完：你那一邊活著的人和他們占著的據點都認得你。</summary>
    void Comrades(Battle g)
    {
        var f = Backed(g); if (g.side >= 0) Served();
        foreach (var n in g.ua.Concat(g.ub)) if (n) { n.battle = null; n.angry = n.ally = false; if (f.HasValue && n.fac == f.Value) Befriend(n); }
        if (g.site == null) return; foreach (var n in g.site.garrison) if (n) n.ally = n.angry = false;
        g.site.pal = f.HasValue && g.site.owner == f.Value; Greet(g.site);
    }

    /// <summary>據點後來補進來的守軍也算友軍；你離開這一帶或主動翻臉後就不算了。</summary>
    void Greet(Site s) { if (s.pal) foreach (var n in s.garrison) if (n && !n.ally && n.fac == s.owner) Befriend(n); }

    /// <summary>玩家打到友軍：會戰中和剛打完時不算數；之後第一下是警告，再打就翻臉。回傳 true 表示這一下照樣算傷害。</summary>
    public bool Betray(Npc n)
    {
        if (n.battle != null || Time.time < n.palUntil || Vehicle.bumping) return false;
        if (Time.time - warnAt > 8 || Time.time - warnAt < .4f) { if (Time.time - warnAt > 8) { warnAt = Time.time; HUD.Toast("他們剛和你並肩作戰，再動手就會翻臉！"); } return false; }
        warnAt = -99; if (n.site != null) n.site.pal = false; HUD.Toast($"你對{Factions.Name[(int)n.fac]}的友軍動手，他們翻臉了！");
        foreach (var a in Actor.All) if (a is Npc m && m.ally && m.battle == null && m.fac == n.fac && Flat(m.transform.position, n.transform.position) < 120) { m.ally = false; m.angry = true; if (m.site != null) m.site.pal = false; }
        return true;
    }

    /// <summary>測試用：直接結束眼前這場仗。</summary>
    public void EndBattle(int win) { if (battle != null) FinishBattle(battle, win); }
}