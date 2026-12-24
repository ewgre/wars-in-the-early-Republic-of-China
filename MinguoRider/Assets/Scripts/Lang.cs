using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using U = UnityEngine.GUI;

/// <summary>多國語言。程式裡一律寫繁體中文（勢力名、選單比對、存檔都靠它），只有要畫到螢幕上時才換成玩家選的語言。
/// 對照表在 Resources/Lang，由 tools/lang/build.py 產生；找不到的句子會記在 Miss 裡。</summary>
public static class Lang
{
    public static readonly (string id, string name)[] All = { ("tw", "繁體中文"), ("cn", "简体中文"), ("en", "English"), ("ja", "日本語"), ("ko", "한국어"), ("ru", "Русский"), ("es", "Español"), ("pt", "Português (Brasil)"), ("de", "Deutsch"), ("fr", "Français") };
    public static int At { get; private set; }
    public static string Id => All[At].id;
    /// <summary>中文（繁或簡）：字的寬度和原本一樣，不用縮。</summary>
    public static bool Zh => At < 2;
    /// <summary>字和字之間要空格的語言。</summary>
    static bool Spaced => At > 1 && Id != "ja";
    /// <summary>換語言的次數；存著字型的地方看到數字變了就重做。</summary>
    public static int Turn { get; private set; }
    /// <summary>畫徽章這種「字就是圖案」的東西時打開，不翻譯。</summary>
    public static bool Raw;
    public static readonly HashSet<string> Miss = new HashSet<string>();

    class Tpl { public string key, to; public string[] part; public int len; public bool nl, gap; }
    static readonly Dictionary<string, string> exact = new Dictionary<string, string>(), said = new Dictionary<string, string>(); static readonly Dictionary<string, Tpl> hint = new Dictionary<string, Tpl>(); static readonly List<Tpl> tpl = new List<Tpl>(); static int longest; static Dictionary<char, char> simp;

    static Lang()
    {
        int i = -1; var a = Web.Args; int k = Array.IndexOf(a, "-lang"); if (k >= 0 && k + 1 < a.Length) i = Find(a[k + 1]);
        if (i < 0 && Web.Wish.StartsWith("!")) i = Find(Web.Wish.Substring(1)); if (i < 0 && !AutoTest.Running) { i = Find(PlayerPrefs.GetString("lang", "")); if (i < 0) i = System(); }
        Use(Mathf.Max(0, i));
    }
    static int Find(string id) => Array.FindIndex(All, x => x.id == id);
    /// <summary>第一次開遊戲時跟著電腦或瀏覽器的語言。</summary>
    static int System()
    {
        string w = Web.Wish.ToLowerInvariant(); if (w != "") return w.StartsWith("zh") ? w.Contains("cn") || w.Contains("hans") || w.Contains("sg") ? 1 : 0 : Mathf.Max(0, Array.FindIndex(All, x => w.StartsWith(x.id))) is int q && q > 0 ? q : 2;
        switch (Application.systemLanguage)
        {
            case SystemLanguage.Chinese: case SystemLanguage.ChineseTraditional: return 0; case SystemLanguage.ChineseSimplified: return 1; case SystemLanguage.Japanese: return 3; case SystemLanguage.Korean: return 4; case SystemLanguage.Russian: case SystemLanguage.Ukrainian: case SystemLanguage.Belarusian: return 5;
            case SystemLanguage.Spanish: return 6; case SystemLanguage.Portuguese: return 7; case SystemLanguage.German: return 8; case SystemLanguage.French: return 9; default: return 2;
        }
    }
    public static void Set(int i) { Use(i); if (AutoTest.Running) return; PlayerPrefs.SetString("lang", Id); PlayerPrefs.Save(); Web.Tell(Id); }

    static void Use(int i)
    {
        At = i; Turn++; exact.Clear(); said.Clear(); hint.Clear(); tpl.Clear(); longest = 0; fit.Clear(); if (At == 0) return;
        if (At == 1) { if (simp == null) { simp = new Dictionary<char, char>(); var l = Resources.Load<TextAsset>("Lang/cn").text.Split('\n'); for (int k = 0; k < l[0].Length; k++) simp[l[0][k]] = l[1][k]; } return; }
        foreach (var line in Resources.Load<TextAsset>("Lang/" + Id).text.Split('\n'))
        {
            int t = line.IndexOf('\t'); if (t < 0) continue; string a = Plain(line.Substring(0, t)), b = Plain(line.Substring(t + 1));
            if (a.IndexOf('{') < 0) { exact[a] = b; if (a.Length > longest) longest = a.Length; continue; }
            var q = new Tpl { key = a, to = b, part = Cut(a) }; q.len = q.part.Sum(x => x.Length); q.nl = q.part.Any(x => x.Contains('\n')); q.gap = q.part.Any(x => x.Contains('　')); tpl.Add(q);
        }
        foreach (var x in exact.ToList()) { string k = x.Key.Trim('\n', '　'); if (k != "" && k != x.Key && !exact.ContainsKey(k)) exact[k] = x.Value.Trim('\n', '　', ' '); }      // 接在別句後面的，前面的換行和空格常常已經被切掉
        tpl.Sort((x, y) => y.len.CompareTo(x.len)); foreach (var x in All) exact[x.name] = x.name;
    }
    static string Plain(string s) => s.IndexOf('\\') < 0 ? s : s.Replace("\\\\", "\u0001").Replace("\\n", "\n").Replace("\\t", "\t").Replace('\u0001', '\\');
    /// <summary>「{0}佔領{1}」切成「」「佔領」「」；編號一定是從 0 開始依序出現。</summary>
    static string[] Cut(string s) { var o = new List<string>(); int at = 0; while (true) { int a = s.IndexOf('{', at); if (a < 0) { o.Add(s.Substring(at)); return o.ToArray(); } o.Add(s.Substring(at, a - at)); at = s.IndexOf('}', a) + 1; } }

    static bool Han(char c) => c >= '\u4e00' && c <= '\u9fff';
    static bool HasHan(string s) { foreach (char c in s) if (Han(c)) return true; return false; }

    /// <summary>翻成玩家選的語言。</summary>
    public static string T(string s)
    {
        if (At == 0 || string.IsNullOrEmpty(s) || Raw) return s; if (said.TryGetValue(s, out var o)) return o;
        if (At == 1) { bool own = false; foreach (var x in All) if (x.name == s) own = true; if (own) o = s; else { var b = new StringBuilder(s); for (int i = 0; i < b.Length; i++) if (simp.TryGetValue(b[i], out char c)) b[i] = c; o = b.ToString(); } }
        else o = HasHan(s) ? Go(s, 0) : Marks(s);
        if (said.Count > 4000) said.Clear(); return said[s] = o;
    }
    /// <summary>要顯示的樣子：先翻譯，再把提示裡的按鍵換成玩家自訂的。</summary>
    public static string Show(string s) => Raw ? s : Keys.Text(T(s));

    static string Go(string s, int deep)
    {
        if (s == "" || !HasHan(s)) return Marks(s); if (exact.TryGetValue(s, out var o)) return o;
        int d = Date(s, 0, out string when); if (d == s.Length) return when; if (d > 0 && s[d] == '　') return when + "  " + Go(s.Substring(d + 1), deep);
        if (deep < 8)
        {
            string shape = Shape(s); if (hint.TryGetValue(shape, out var h) && Fill(h, s, deep, out o)) return o;
            foreach (var t in tpl) if (Fill(t, s, deep, out o)) { if (hint.Count > 3000) hint.Clear(); hint[shape] = t; return o; }
        }
        foreach (string cut in cuts) if (s.Contains(cut)) { var p = s.Split(new[] { cut }, StringSplitOptions.None); for (int i = 0; i < p.Length; i++) p[i] = Go(p[i], deep + 1); return string.Join(cut == "\n" || !Spaced ? cut : cut == "　" ? "  " : cut == "　　" ? "    " : cut == "；" ? "; " : cut == "：" ? ": " : ", ", p); }
        int a = 0, z = s.Length; while (a < z && s[a] == ' ') a++; while (z > a && s[z - 1] == ' ') z--; if (z - a < s.Length) return s.Substring(0, a) + Go(s.Substring(a, z - a), deep) + s.Substring(z);
        return Words(s);
    }
    static readonly string[] cuts = { "\n", "　　", "　", "；", "：", "、" };

    static readonly StringBuilder sb = new StringBuilder();
    static string Shape(string s) { sb.Clear(); bool was = false; foreach (char c in s) { bool n = c >= '0' && c <= '9'; if (n && was) continue; sb.Append(n ? '0' : c); was = n; } return sb.ToString(); }

    static bool Fill(Tpl t, string s, int deep, out string o)
    {
        o = null; var p = t.part; int n = p.Length - 1; if (t.len > s.Length || !s.StartsWith(p[0], StringComparison.Ordinal) || !s.EndsWith(p[n], StringComparison.Ordinal)) return false;
        int at = p[0].Length, end = s.Length - p[n].Length; if (at > end) return false; var got = new string[n];
        for (int i = 1; i <= n; i++)
        {
            int q = i == n ? end : p[i].Length == 0 ? at : s.IndexOf(p[i], at, end - at, StringComparison.Ordinal); if (q < 0) return false; got[i - 1] = s.Substring(at, q - at); at = q + p[i].Length;
            string g = got[i - 1]; if (!t.nl && t.len < 6 && g.IndexOf('\n') >= 0 || !t.gap && t.len < 3 && g.IndexOf('　') >= 0 || t.len < 3 && g != "" && HasHan(g) && !exact.ContainsKey(g)) return false;      // 太短的句型不要一口吞掉好幾段
        }
        for (int i = 0; i < n; i++) got[i] = Go(got[i], deep + 1);
        var b = new StringBuilder(); string to = t.to; for (int i = 0; i < to.Length; i++) { if (to[i] == '{') { int e = to.IndexOf('}', i); if (e > 0 && int.TryParse(to.Substring(i + 1, e - i - 1), out int k) && k < n) { b.Append(got[k]); i = e; continue; } } b.Append(to[i]); }
        o = b.ToString(); return true;
    }

    /// <summary>整句都沒有對到時，把認得的詞一個一個換掉；玩家自己取的名字會原樣留著。</summary>
    static string Words(string s)
    {
        var b = new StringBuilder(); bool word = false; void Add(string x, bool w) { if (Spaced && x != "" && b.Length > 0 && (w || word) && char.IsLetterOrDigit(x[0]) && (char.IsLetterOrDigit(b[b.Length - 1]) || b[b.Length - 1] == '%')) b.Append(' '); b.Append(x); word = w; }
        string left = ""; for (int i = 0; i < s.Length;)
        {
            int d = Date(s, i, out string when); if (d > 0) { Add(when, true); i += d; continue; } int n = Mathf.Min(longest, s.Length - i); string hit = null;
            if (Han(s[i]) || s[i] == '「' || s[i] == '（') for (; n >= 2; n--) if (exact.TryGetValue(s.Substring(i, n), out hit)) break;
            if (hit == null && i == 0 && s.Length == 3 && exact.ContainsKey(s.Substring(1)) && exact.TryGetValue(s.Substring(0, 1), out hit)) n = 1;      // 姓一個字、名兩個字
            if (hit != null) { Add(hit, true); i += n; continue; } if (Han(s[i])) left += s[i]; Add(Marks(s[i].ToString()), false); i++;
        }
        if (left != "" && Miss.Count < 500 && Miss.Add(s) && AutoTest.Running) Debug.Log("LANGMISS " + Id + " " + s.Replace("\n", "\\n")); return b.ToString();
    }

    /// <summary>全形標點換成那個語言習慣的樣子。</summary>
    static string Marks(string s)
    {
        if (!Spaced) return s; bool any = false; foreach (char c in s) if (c >= '\u3000' && c < '\u3020' || c >= '\uff00' && c < '\uff60') { any = true; break; } if (!any) return s;
        return s.Replace("　", "  ").Replace("（", " (").Replace("）", ")").Replace("，", ", ").Replace("、", ", ").Replace("：", ": ").Replace("。", ". ").Replace("！", "! ").Replace("？", "? ").Replace("／", "/").Replace("「", "“").Replace("」", "”").Replace("；", "; ").Replace("【", " [").Replace("】", "]");
    }

    const string Digit = "〇一二三四五六七八九"; static readonly Dictionary<string, string> Months = new Dictionary<string, string>
    {
        ["en"] = "Jan,Feb,Mar,Apr,May,Jun,Jul,Aug,Sep,Oct,Nov,Dec", ["ru"] = "янв.,февр.,март,апр.,май,июнь,июль,авг.,сент.,окт.,нояб.,дек.", ["es"] = "ene,feb,mar,abr,may,jun,jul,ago,sep,oct,nov,dic", ["pt"] = "jan,fev,mar,abr,mai,jun,jul,ago,set,out,nov,dez", ["de"] = "Jan.,Feb.,März,Apr.,Mai,Juni,Juli,Aug.,Sept.,Okt.,Nov.,Dez.", ["fr"] = "janv.,févr.,mars,avr.,mai,juin,juil.,août,sept.,oct.,nov.,déc."
    };
    static int Num(string s, ref int i) { int v = 0, u = 0; bool any = false; for (; i < s.Length; i++) { int d = Digit.IndexOf(s[i]); if (d >= 0) u = d; else if (s[i] == '十') { v += (u == 0 ? 1 : u) * 10; u = 0; } else break; any = true; } return any ? v + u : -1; }
    /// <summary>「民國十一年一月」換成西元年月；傳回用掉幾個字，不是日期就是 0。</summary>
    static int Date(string s, int at, out string o)
    {
        o = null; if (string.CompareOrdinal(s, at, "民國", 0, 2) != 0) return 0; int i = at + 2; int y = Num(s, ref i); if (y < 0 || i >= s.Length || s[i] != '年') return 0; i++; y += 1911; int m = Num(s, ref i); if (m < 1 || m > 12 || i >= s.Length || s[i] != '月') return 0; i++;
        o = Id == "ja" ? $"{y}年{m}月" : Id == "ko" ? $"{y}년 {m}월" : Months[Id].Split(',')[m - 1] + " " + y; return i - at;
    }

    // ------------------------------------------------------------ 字型
    static readonly Dictionary<string, (string[] text, string[] title)> Fonts = new Dictionary<string, (string[], string[])>
    {
        ["cn"] = (new[] { "Microsoft YaHei UI", "Microsoft YaHei", "Microsoft JhengHei" }, new[] { "KaiTi", "STKaiti", "FangSong", "Microsoft YaHei" }), ["ja"] = (new[] { "Yu Gothic UI", "Meiryo", "Microsoft JhengHei" }, new[] { "Yu Mincho", "MS Mincho", "Yu Gothic", "Microsoft JhengHei" }), ["ko"] = (new[] { "Malgun Gothic", "Microsoft JhengHei" }, new[] { "Batang", "Malgun Gothic", "Microsoft JhengHei" })
    };
    static readonly string[] EuText = { "Segoe UI", "Tahoma", "Arial", "Microsoft JhengHei" }, EuTitle = { "Palatino Linotype", "Georgia", "Times New Roman", "Microsoft JhengHei" };
    /// <summary>只列這台電腦真的有的；清單第一個沒裝的話，Unity 會把字畫錯位置。</summary>
    public static string[] Os(bool title, string[] zh) { if (At == 0) return zh; if (have == null) have = new HashSet<string>(Font.GetOSInstalledFontNames()); var o = Want(title, zh).Where(have.Contains).ToArray(); return o.Length > 0 ? o : zh; }
    static HashSet<string> have; static string[] Want(bool title, string[] zh) => Fonts.TryGetValue(Id, out var f) ? title ? f.title : f.text : title ? EuTitle : EuText;
    /// <summary>三個兵隊的記號：步兵、槍兵、騎兵。</summary>
    public static string Squad(int i) => (Zh || Id == "ja" ? "步槍騎" : Id == "ko" ? "보총기" : Id == "ru" ? "ПСК" : "IRC")[i].ToString();
    /// <summary>網頁版自己帶的字型檔。</summary>
    public static string File(bool title) => At == 0 ? title ? "Serif" : "Sans" : Id == "cn" ? "Cn" : Id == "ja" ? "Ja" : Id == "ko" ? "Ko" : title ? "EuTitle" : "Eu";

    // ------------------------------------------------------------ 字太長時縮小
    static readonly Dictionary<(string, int, int, int, bool), int> fit = new Dictionary<(string, int, int, int, bool), int>();
    /// <summary>外文通常比中文長：一行放不下就縮小字，多行的就縮到整段放得進去。畫完要用 Back 還原。</summary>
    public static (int size, bool wrap, int left, int right) Fit(Rect r, UnityEngine.GUIContent c, GUIStyle st)
    {
        var keep = (st.fontSize, st.wordWrap, st.padding.left, st.padding.right); if (Zh || Raw || string.IsNullOrEmpty(c.text) || r.width < 8) return keep;
        int fs = st.fontSize; bool one = r.height < fs * 2.35f && c.text.IndexOf('\n') < 0; var key = (c.text, (int)r.width, (int)r.height, fs, st.wordWrap); if (one) st.wordWrap = false;
        if (!fit.TryGetValue(key, out int v))
        {
            v = fs; if (one) { float w = st.CalcSize(c).x; if (w > r.width) { w -= st.padding.horizontal; v = -Mathf.Clamp(Mathf.FloorToInt(fs * (r.width - 8) / Mathf.Max(1, w)), 8, fs); } }      // 負數：連左右留白也縮小
            else if (st.wordWrap) { while (v > 9 && st.CalcHeight(c, r.width) > r.height + 3) st.fontSize = --v; }
            if (fit.Count > 4000) fit.Clear(); fit[key] = v;
        }
        if (v < 0) { v = -v; if (st.padding.left > 4) st.padding.left = 4; if (st.padding.right > 4) st.padding.right = 4; } st.fontSize = v; return keep;
    }
    public static void Back(GUIStyle st, (int size, bool wrap, int left, int right) k) { st.fontSize = k.size; st.wordWrap = k.wrap; if (st.padding.left != k.left) st.padding.left = k.left; if (st.padding.right != k.right) st.padding.right = k.right; }

    // ------------------------------------------------------------ 選單
    public static void Menu(Action back)
    {
        var o = All.Select((x, i) => ((i == At ? "● " : "") + x.name, (Action)(() => { Set(i); Menu(back); }))).ToList(); o.Add(("返回", back)); HUD.Menu("語言", "選擇遊戲文字的語言，馬上生效。", o.ToArray()); HUD.back = back;
    }
}

/// <summary>擋在 UnityEngine.GUIContent 前面：量文字大小時量的是翻譯後的字。</summary>
public class GUIContent : UnityEngine.GUIContent
{
    public static new readonly UnityEngine.GUIContent none = UnityEngine.GUIContent.none;
    public GUIContent(string s) : base(Lang.Show(s)) { }
}

/// <summary>擋在 UnityEngine.GUI 前面：畫字之前先翻譯，其他程式不用改。</summary>
public static class GUI
{
    public static Color color { get => U.color; set => U.color = value; }
    public static Matrix4x4 matrix { get => U.matrix; set => U.matrix = value; }
    public static bool enabled { get => U.enabled; set => U.enabled = value; }
    public static int depth { get => U.depth; set => U.depth = value; }
    public static GUISkin skin { get => U.skin; set => U.skin = value; }
    static readonly UnityEngine.GUIContent tmp = new UnityEngine.GUIContent(); static UnityEngine.GUIContent C(string s) { tmp.text = Lang.Show(s); return tmp; }
    public static void Label(Rect r, string s, GUIStyle st) { var c = C(s); var k = Lang.Fit(r, c, st); U.Label(r, c, st); Lang.Back(st, k); }
    public static bool Button(Rect r, string s, GUIStyle st) { var c = C(s); var k = Lang.Fit(r, c, st); bool hit = U.Button(r, c, st); Lang.Back(st, k); return hit; }
    /// <summary>已經翻好、量好的內容，照原樣畫。</summary>
    public static bool Button(Rect r, UnityEngine.GUIContent c, GUIStyle st) => U.Button(r, c, st);
    public static string TextField(Rect r, string s, int max, GUIStyle st) => U.TextField(r, s, max, st);
    public static float HorizontalSlider(Rect r, float v, float a, float b) => U.HorizontalSlider(r, v, a, b);
    public static void DrawTexture(Rect r, Texture t) => U.DrawTexture(r, t);
    public static void DrawTextureWithTexCoords(Rect r, Texture t, Rect uv) => U.DrawTextureWithTexCoords(r, t, uv);
    public static void BeginGroup(Rect r) => U.BeginGroup(r); public static void EndGroup() => U.EndGroup();
    public static Vector2 BeginScrollView(Rect r, Vector2 at, Rect view) => U.BeginScrollView(r, at, view); public static void EndScrollView() => U.EndScrollView();
    public static void SetNextControlName(string s) => U.SetNextControlName(s); public static void FocusControl(string s) => U.FocusControl(s);
}
