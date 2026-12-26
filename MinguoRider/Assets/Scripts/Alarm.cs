using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>領地警報：敵軍朝自己的據點出發、開始圍攻、或據點丟了，都在畫面中央跳出來，按一個鍵就能標出位置。</summary>
public partial class Game
{
    public class Threat { public Site site; public string who; public int n, eta; public bool here; }
    /// <summary>現在正衝著自己領地來的敵軍，近的排前面。</summary>
    public readonly List<Threat> threats = new List<Threat>(); Battle toldFight; public Site alarmAt;
    public bool Threatened(Site s) => threats.Any(t => t.site == s);

    public void AlarmTick()
    {
        threats.Clear();
        foreach (var a in armies)
        {
            var s = a.target; if (a.n <= 0 || s == null || !s.Capturable || !Mine(s) || !AtWar(a.fac, s.owner)) { a.told = null; a.hit = false; continue; }
            float d = Flat(a.pos, s.Pos); var t = new Threat { site = s, who = Factions.Name[(int)a.fac] + a.lord, n = a.n, here = d < 60, eta = Mathf.Max(5, Mathf.CeilToInt((d - 24) / 6 / 5) * 5) }; threats.Add(t);
            if (a.told != s) { a.told = s; a.hit = t.here; Warn(s, t.here ? $"{t.who}正在圍攻{s.name}" : $"{t.who}正朝{s.name}殺來", t.here ? $"敵軍 {t.n} 人　守軍 {Guards(s)} 人" : $"敵軍 {t.n} 人，約 {t.eta} 秒後到　守軍 {Guards(s)} 人"); }
            else if (t.here && !a.hit) { a.hit = true; Warn(s, $"{t.who}正在圍攻{s.name}", $"敵軍 {t.n} 人　守軍 {Guards(s)} 人"); }
        }
        var g = battle;
        if (g != null && g.site != null && Mine(g.site) && g.side != 0)
        {
            string w = Factions.Name[(int)g.a] + "大軍"; threats.Add(new Threat { site = g.site, who = w, n = g.Na, here = g.muster <= 0, eta = Mathf.CeilToInt(g.muster / 5) * 5 });
            if (toldFight != g) { toldFight = g; Warn(g.site, $"{w}要攻打{g.site.name}", $"敵軍約 {g.Na} 人，約 {Mathf.CeilToInt(g.muster / 5) * 5} 秒後開戰　守軍 {g.Nb} 人"); }
        }
        threats.Sort((x, y) => (x.here ? 0 : x.eta).CompareTo(y.here ? 0 : y.eta));
    }

    void Warn(Site s, string head, string body) { alarmAt = s; HUD.Alarm(head, body, s, false); Sfx.Play("gong", Player.I.transform.position, .7f); Web.Buzz(60); }
    string why;      // 城是怎麼丟的；沒寫就是被攻下
    void Fallen(Site s, Fac f) { threats.RemoveAll(t => t.site == s); alarmAt = s; HUD.Alarm($"{s.name}失守！", why ?? $"{s.name}被{Factions.Name[(int)f]}攻下", s, true); why = null; Web.Buzz(120); }

    /// <summary>把最近一次警報的地點標在地圖上。</summary>
    public void GoAlarm() { var s = HUD.AlarmSite ?? (threats.Count > 0 ? threats[0].site : alarmAt); if (s == null) return; SetWaypoint(s.Pos); HUD.Toast($"已標出{s.name}"); HUD.AlarmDone(); }
}

public partial class HUD
{
    class Alert1 { public string head, body; public Site site; public bool lost; public float left = 9; }
    readonly List<Alert1> alarms = new List<Alert1>();
    public static int Alarmed; public static bool AlarmOn => I && I.alarms.Count > 0 && !Modal; public static Site AlarmSite => I && I.alarms.Count > 0 ? I.alarms[0].site : null; public static string AlarmText => I && I.alarms.Count > 0 ? I.alarms[0].head : "";
    public static void Alarm(string head, string body, Site s, bool lost)
    {
        Alarmed++; if (!I) return; News(head); I.alarms.RemoveAll(a => a.site == s); var x = new Alert1 { head = head, body = body, site = s, lost = lost }; if (lost) I.alarms.Insert(0, x); else I.alarms.Add(x); while (I.alarms.Count > 4) I.alarms.RemoveAt(I.alarms.Count - 1);
    }
    public static string AlarmBody => I && I.alarms.Count > 0 ? I.alarms[0].body : "";
    public static void AlarmDone() { if (I && I.alarms.Count > 0) I.alarms.RemoveAt(0); }
    public static void Quiet() { if (I) I.alarms.Clear(); }

    /// <summary>警報橫幅的上緣；提示文字往下讓。</summary>
    const float AlarmH = 104; float AlarmY => live ? 312 : Web.Phone ? 210 : 150;
    void AlarmTime() { if (alarms.Count > 0 && !Modal && (alarms[0].left -= Time.unscaledDeltaTime) <= 0) alarms.RemoveAt(0); }
    void DrawAlarm()
    {
        var a = alarms[0]; float k = Mathf.Clamp01((9 - a.left) * 6) * Mathf.Clamp01(a.left * 2), beat = .75f + .25f * Mathf.Sin(Time.unscaledTime * 7), w = 700, x = W / 2 - w / 2, y = AlarmY;
        Box(x, y, w, AlarmH - 8, new Color(a.lost ? .3f : .42f, .05f, .03f, .92f * k)); Box(x, y, w, 4, new Color(1, .4f, .25f, k * beat)); Box(x, y + AlarmH - 12, w, 4, new Color(1, .4f, .25f, k * beat));
        center.fontSize = 32; Label(x + 10, y + 8, w - 20, 44, a.head, center, new Color(1, .88f, .5f, k)); center.fontSize = 22; Label(x + 10, y + 54, w - 20, 32, a.body + (Web.Phone ? "" : $"　　[{K(KeyCode.Y)}] 標出位置"), center, new Color(Paper.r, Paper.g, Paper.b, k));
    }
    /// <summary>左上角一直留著的告急名單，打完才消失。</summary>
    void DrawThreats(Game g)
    {
        float y = 70; foreach (var t in g.threats.Take(2)) { bool on = t.here && Time.unscaledTime % 1 < .5f; Box(40, y + 3, 4, 26, on ? new Color(1, .75f, .3f) : new Color(.9f, .2f, .12f)); Label(56, y, 700, 30, t.here ? $"{t.site.name}告急！{t.who} {t.n} 人正在圍攻" : $"{t.who} {t.n} 人往{t.site.name}，約 {t.eta} 秒", small, on ? new Color(1, .75f, .3f) : new Color(1, .55f, .45f)); y += 32; }
    }
}
