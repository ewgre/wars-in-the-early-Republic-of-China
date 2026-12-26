using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>自訂按鍵。程式裡一律用「原本的鍵」問 Input，由這裡換成玩家設定的鍵，所以其他程式不用知道有沒有改過。
/// 改到已經有人用的鍵時，兩個功能互換，不會有一個鍵做兩件事。</summary>
public static class Keys
{
    public static readonly (KeyCode key, string what)[] All =
    {
        (KeyCode.W, "前進"), (KeyCode.S, "後退"), (KeyCode.A, "向左"), (KeyCode.D, "向右"), (KeyCode.LeftShift, "疾跑、疾馳"), (KeyCode.Space, "跳躍、手煞車"), (KeyCode.C, "蹲下、站起來"),
        (KeyCode.Mouse0, "攻擊、開火"), (KeyCode.Mouse1, "格擋、瞄準"), (KeyCode.R, "換彈"), (KeyCode.T, "金創藥"), (KeyCode.Q, "投手榴彈"), (KeyCode.Z, "換一種手榴彈"),
        (KeyCode.Alpha1, "武器一　刀"), (KeyCode.Alpha2, "武器二　長兵器"), (KeyCode.Alpha3, "武器三　長槍械"), (KeyCode.Alpha4, "武器四　手槍"),
        (KeyCode.F, "互動、上馬、上車"), (KeyCode.G, "搶劫路人"), (KeyCode.U, "偷竊"), (KeyCode.H, "喇叭"), (KeyCode.J, "吹哨叫馬"), (KeyCode.K, "叫車"), (KeyCode.N, "自動拾取開關"),
        (KeyCode.E, "庫存"), (KeyCode.P, "部隊"), (KeyCode.I, "資料庫"), (KeyCode.M, "地圖"), (KeyCode.Y, "標出告急的據點"), (KeyCode.L, "領地"),
        (KeyCode.F1, "打開指揮"), (KeyCode.F2, "全軍隨我來"), (KeyCode.F3, "全軍衝鋒"), (KeyCode.F4, "全軍前進"), (KeyCode.F6, "全軍立定"), (KeyCode.B, "插旗"),
        (KeyCode.F5, "快速存檔"), (KeyCode.F9, "快速讀檔"),
    };
    static Dictionary<KeyCode, KeyCode> map; static Regex find; static readonly Dictionary<string, string> said = new Dictionary<string, string>(); static KeyCode? wait;
    /// <summary>正在等玩家按下新的鍵；這時其他快捷鍵都不能動作。</summary>
    public static bool Waiting => wait.HasValue;

    static Dictionary<KeyCode, KeyCode> Map
    {
        get
        {
            if (map != null) return map; map = new Dictionary<KeyCode, KeyCode>(); if (AutoTest.Running) return map;
            Read(PlayerPrefs.GetString("keys", "")); return map;
        }
    }
    /// <summary>存的是「原本的鍵=新的鍵」，只存改過的。內容壞掉就整份不用，免得有功能按不到。</summary>
    public static void Read(string s)
    {
        map = new Dictionary<KeyCode, KeyCode>(); said.Clear();
        foreach (var q in s.Split(';')) { var k = q.Split('='); if (k.Length == 2 && int.TryParse(k[0], out int a) && int.TryParse(k[1], out int b) && All.Any(x => (int)x.key == a) && Allowed((KeyCode)b)) map[(KeyCode)a] = (KeyCode)b; }
        if (map.ContainsValue(KeyCode.C) && !map.ContainsKey(KeyCode.C)) map[KeyCode.C] = new[] { KeyCode.X, KeyCode.O, KeyCode.V, KeyCode.LeftAlt, KeyCode.CapsLock }.First(k => !map.ContainsValue(k));      // 蹲下是後來才加的，C 已經被玩家改給別的功能就換一個
        if (All.Select(x => At(x.key)).Distinct().Count() != All.Length) map.Clear();
    }
    public static string Write() => string.Join(";", Map.Select(k => (int)k.Key + "=" + (int)k.Value));
    static void Store() { said.Clear(); if (AutoTest.Running) return; PlayerPrefs.SetString("keys", Write()); PlayerPrefs.Save(); }

    public static KeyCode At(KeyCode k) => Map.Count > 0 && Map.TryGetValue(k, out var v) ? v : k;
    public static bool Taken(KeyCode real) => Map.Count > 0 && Map.ContainsValue(real);
    static bool Allowed(KeyCode k) => k != KeyCode.None && k != KeyCode.Escape && k < KeyCode.JoystickButton0 && Enum.IsDefined(typeof(KeyCode), k);
    public static void Bind(KeyCode what, KeyCode to)
    {
        if (!Allowed(to)) return; var old = At(what); var other = All.FirstOrDefault(x => x.key != what && At(x.key) == to); void Put(KeyCode a, KeyCode b) { if (a == b) Map.Remove(a); else Map[a] = b; }
        if (other.what != null) Put(other.key, old); Put(what, to); Store();
    }
    public static void Reset() { Map.Clear(); Store(); }

    /// <summary>一個鍵叫什麼名字。</summary>
    public static string Name(KeyCode real)
    {
        if (real >= KeyCode.Alpha0 && real <= KeyCode.Alpha9) return ((int)real - (int)KeyCode.Alpha0).ToString();
        switch (real)
        {
            case KeyCode.LeftShift: return "Shift"; case KeyCode.RightShift: return "右 Shift"; case KeyCode.LeftControl: return "Ctrl"; case KeyCode.RightControl: return "右 Ctrl"; case KeyCode.LeftAlt: return "Alt"; case KeyCode.RightAlt: return "右 Alt";
            case KeyCode.Space: return "空白鍵"; case KeyCode.Return: return "Enter"; case KeyCode.BackQuote: return "`"; case KeyCode.CapsLock: return "Caps"; case KeyCode.Mouse0: return "左鍵"; case KeyCode.Mouse1: return "右鍵"; case KeyCode.Mouse2: return "滑鼠中鍵"; case KeyCode.Mouse3: return "滑鼠側鍵一"; case KeyCode.Mouse4: return "滑鼠側鍵二";
            case KeyCode.UpArrow: return "上鍵"; case KeyCode.DownArrow: return "下鍵"; case KeyCode.LeftArrow: return "左方向鍵"; case KeyCode.RightArrow: return "右方向鍵"; case KeyCode.Minus: return "-"; case KeyCode.Equals: return "="; case KeyCode.LeftBracket: return "["; case KeyCode.RightBracket: return "]"; case KeyCode.Semicolon: return ";"; case KeyCode.Quote: return "'"; case KeyCode.Comma: return ","; case KeyCode.Period: return "."; case KeyCode.Slash: return "/"; case KeyCode.Backslash: return "\\";
        }
        return real.ToString().Replace("Keypad", "數字盤 ");
    }
    static int turn; static string Say(KeyCode k) => Lang.T(Name(k));
    /// <summary>這個功能現在要按什麼。</summary>
    public static string Of(KeyCode what) => Name(At(what));

    /// <summary>把提示文字裡的 [F]、「按 F」換成玩家自己的鍵。沒改過按鍵時原封不動。</summary>
    public static string Text(string s)
    {
        if (s == null || Map.Count == 0) return s; if (turn != Lang.Turn) { turn = Lang.Turn; find = null; said.Clear(); } if (said.TryGetValue(s, out var o)) return o;
        if (find == null) find = new Regex((Lang.At == 0 ? @"(?<=\[|按 |按住 )" : @"(?<=\[|/ ?|按 |按住 )") + "(" + string.Join("|", All.Where(x => x.key < KeyCode.Alpha1 || x.key > KeyCode.Alpha4).Select(x => Regex.Escape(Say(x.key))).OrderByDescending(x => x.Length)) + (Lang.Zh ? @")(?=\]|[^A-Za-z0-9\]]|$)" : @")(?=\]| ?/)"));
        o = find.Replace(s, m => Lang.T(Of(All.First(x => Say(x.key) == m.Value).key))); if (said.Count > 400) said.Clear(); return said[s] = o;
    }

    // ------------------------------------------------------------ 選單
    public static void Menu(int at = 0)
    {
        var o = new List<(string, Action)>(); for (int i = 0; i < All.Length; i++) { int k = i; var x = All[i]; o.Add(($"{x.what}　　{Of(x.key)}{(At(x.key) == x.key ? "" : "　（已改）")}", () => Ask(k))); }
        o.Add(("全部恢復原本的按鍵", () => { Reset(); Menu(); HUD.Toast("按鍵恢復原狀"); })); o.Add(("返回", () => Game.I.PauseMenu()));
        HUD.Menu("自訂按鍵", "點一個功能，再按下你想用的鍵或滑鼠鍵。\n那個鍵已經有別的功能時，兩個會互換。滾輪固定是換武器。", o.ToArray()); HUD.back = () => Game.I.PauseMenu(); HUD.ScrollTo(at);
    }
    static int row; static int since;
    static void Ask(int k) { row = k; since = Time.frameCount; HUD.Menu("自訂按鍵", $"「{All[k].what}」要用哪個鍵？\n\n現在是　{Of(All[k].key)}\n請按下新的鍵，按 Esc 取消。"); wait = All[k].key; }
    public static void Listen()
    {
        if (Input.RawDown(KeyCode.Escape)) { wait = null; Menu(row); return; } if (Time.frameCount <= since + 1) return;
        foreach (KeyCode k in Enum.GetValues(typeof(KeyCode))) if (Allowed(k) && Input.RawDown(k)) { var w = wait.Value; wait = null; Bind(w, k); Menu(row); HUD.Toast($"{All[row].what}　改成　{Of(w)}"); return; }
    }
    public static void Cancel() => wait = null;
}
