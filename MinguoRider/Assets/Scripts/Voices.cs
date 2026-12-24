using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>聲音與喊話：各地弟兄喊自己的家鄉話、街上小販的響器、茶樓裡的戲、遠處的砲聲。</summary>
public partial class Game
{
    // 每一組：衝鋒、潰逃、叫好
    static readonly string[][] Dialect =
    {
        new[] { "衝啊！", "頂不住了，快撤！", "打得好！" }, new[] { "整死他們！", "媽呀，扛不住了！", "老帶勁了！" }, new[] { "兄弟們，上啊！", "俺的娘，快跑！", "中！打得好！" }, new[] { "往前圪衝！", "不行啦，快走哇！", "美得太！" },
        new[] { "殺過去！", "額的娘呀，快撤！", "嘹咂咧！" }, new[] { "衝嘛，莫慫！", "惱火得很，快梭！", "巴適得板！" }, new[] { "頂硬上！", "頂唔順啦，走人！", "好嘢！" }, new[] { "衝呀，勿要怕！", "吃勿消哉，快點跑！", "蠻好，蠻好！" },
        new[] { "霸得蠻，衝！", "搞不贏噠，快走！", "要得！" }, new[] { "突擊！", "撤退，撤退！", "萬歲！" }, new[] { "搶他娘的！", "風緊，扯呼！", "痛快！" }
    };
    static int Tongue(Fac f) => f switch { Fac.Feng => 1, Fac.Lu => 2, Fac.Jin => 3, Fac.Xibei => 4, Fac.Ma => 4, Fac.Xin => 4, Fac.Chuan => 5, Fac.Dian => 5, Fac.Qian => 5, Fac.Yue => 6, Fac.Gui => 6, Fac.Su => 7, Fac.Wan => 7, Fac.Xiang => 8, Fac.Red => 8, Fac.Japan => 9, Fac.Bandit => 10, _ => 0 };
    /// <summary>kind：0 衝鋒 1 潰逃 2 叫好。</summary>
    public static string Cry(Npc n, int kind) => Dialect[Tongue(n.fac == Fac.Player && n.unit != null ? (Fac)n.unit[0] : n.fac)][kind];

    /// <summary>下令衝鋒時，附近幾個弟兄跟著喊。</summary>
    void Shouts(int kind, int most = 3)
    {
        int k = 0; foreach (var n in party.OrderBy(_ => Random.value)) { if (!n || n.dead || k >= most || Flat(n.transform.position, Player.I.transform.position) > 40) continue; k++; HUD.Say(n, Cry(n, kind)); } if (k > 0) Sfx.Play("shout", Player.I.transform.position, .6f, true);
    }

    // ============================================================ 街上與遠方
    static readonly (string cry, string sound)[] Hawk = { ("磨剪子嘞，鏹菜刀！", "hawkiron"), ("賣糖葫蘆，又酸又甜！", "hawkdrum"), ("熱包子，剛出籠的！", "hawkclap"), ("針頭線腦，胭脂水粉！", "hawkdrum"), ("號外！號外！", "hawkbell"), ("豆腐腦，熱的！", "hawkclap"), ("算命測字，不準不收錢！", "hawkbell"), ("修鍋補碗！", "hawkiron") };
    float hawkT = 6, gunT = 4; AudioSource showAt; public int Hawks, FarGuns; public bool Opera => showAt && showAt.isPlaying;
    void VoiceTick()
    {
        var at = Player.I.transform.position; var s = Local; bool town = s.kind == SiteKind.Town && Flat(s.Pos, at) < s.r + 10, fight = battle != null && battle.live && Flat(battle.pos, at) < 260 || Sfx.heat > 3; float h = World.Hour;
        // 小販：白天在城裡，隔一陣子喊一聲
        if (town && !fight && Stars == 0 && h > 6.5f && h < 19.5f && (hawkT -= 1) <= 0)
        {
            hawkT = Random.Range(9f, 20f); var who = Actor.All.OfType<Npc>().Where(n => !n.dead && n.fac == Fac.Civil && !n.legend && n.w == null && Flat(n.transform.position, at) is float d && d > 5 && d < 38).OrderBy(_ => Random.value).FirstOrDefault();
            if (who) { var c = Hawk[Random.Range(0, Hawk.Length)]; HUD.Say(who, c.cry, 4.5f); Sfx.Play(c.sound, who.transform.position, .55f); Hawks++; }
        }
        // 茶樓傍晚有戲
        bool sing = town && !fight && s.tavern.HasValue && (h > 16.5f && h < 22.5f) && Flat(s.tavern.Value, at) < 70; if (!showAt) { var go = new GameObject("Stage"); showAt = go.AddComponent<AudioSource>(); showAt.clip = Sfx.Get("opera"); showAt.loop = true; showAt.spatialBlend = 1; showAt.minDistance = 7; showAt.maxDistance = 70; showAt.rolloffMode = AudioRolloffMode.Linear; showAt.playOnAwake = false; showAt.volume = 0; }
        if (sing) { showAt.transform.position = s.tavern.Value + Vector3.up * 2; showAt.volume = Mathf.MoveTowards(showAt.volume, .42f, .12f); if (!showAt.isPlaying) showAt.Play(); } else if (showAt.isPlaying && (showAt.volume = Mathf.MoveTowards(showAt.volume, 0, .15f)) <= 0) showAt.Stop();
        // 遠處有會戰：悶悶的砲聲從那個方向傳來
        if (battle != null && battle.muster <= 0 && Flat(battle.pos, at) is float far && far > 210 && far < 1500 && (gunT -= 1) <= 0) { gunT = Random.Range(3f, 9f); var cam = Camera.main.transform.position; Sfx.Play("farboom", cam + (battle.pos - cam).normalized * 14, Mathf.Lerp(.5f, .16f, far / 1500)); FarGuns++; }
    }
}

public partial class HUD
{
    static readonly List<(Npc n, string s, float t)> says = new List<(Npc, string, float)>(); public static int Says => says.Count;
    /// <summary>在頭上冒出一句話。</summary>
    public static void Say(Npc n, string s, float hold = 2.6f) { if (!n || !I) return; says.RemoveAll(x => !x.n || x.n == n || x.t < Time.time); if (says.Count > 5) says.RemoveAt(0); says.Add((n, s, Time.time + hold)); }
    void SayMarks(Player p)
    {
        if (says.Count == 0) return; var cam = Camera.main; float s = Scale;
        var used = new List<Rect>(); for (int i = says.Count - 1; i >= 0; i--)
        {
            var (n, t, till) = says[i]; if (!n || n.dead || Time.time > till) { says.RemoveAt(i); continue; } if (Vector3.Distance(n.transform.position, p.transform.position) > 48) continue; var v = cam.WorldToScreenPoint(n.transform.position + Vector3.up * (n.Mounted ? 3.5f : 2.6f)); if (v.z < 0) continue;
            float a = Mathf.Clamp01((till - Time.time) * 2.5f), w = txt.CalcSize(new GUIContent(t)).x + 26, x = v.x / s - w / 2, y = H - v.y / s - 40; for (int q = 0; q < 6 && used.Any(u => u.Overlaps(new Rect(x, y, w, 40))); q++) y -= 42; used.Add(new Rect(x, y, w, 40)); Box(x, y, w, 36, new Color(Paper.r, Paper.g, Paper.b, .9f * a)); Box(x + w / 2 - 4, y + 36, 8, 7, new Color(Paper.r, Paper.g, Paper.b, .9f * a)); var old = txt.normal.textColor; txt.normal.textColor = Web.Gui(new Color(Ink.r, Ink.g, Ink.b, a)); txt.alignment = TextAnchor.MiddleCenter; GUI.Label(new Rect(x, y, w, 34), t, txt); txt.alignment = TextAnchor.UpperLeft; txt.normal.textColor = old;
        }
    }
    static float slowTill; /// <summary>重擊打死人的那一瞬間，整個畫面頓一下。</summary>
    public static void Freeze(float s) { if (!Coop.On) slowTill = Time.unscaledTime + s; }
    public static float Slow => Time.unscaledTime < slowTill ? .22f : 1;
    public static readonly KeyCode[] LiveKey = { KeyCode.F1, KeyCode.F2, KeyCode.F3, KeyCode.F4, KeyCode.F5, KeyCode.F6, KeyCode.F7, KeyCode.F8, KeyCode.F9, KeyCode.X, KeyCode.C }; public static float RingR => Web.Phone ? 206 : 188;
}
