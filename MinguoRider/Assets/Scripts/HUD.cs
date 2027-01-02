using System.Linq;
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>介面：狀態列、通緝星、小地圖、對話選單、大地圖、說明。</summary>
public partial class HUD : MonoBehaviour
{
    public static float sens = 2.2f, hurt; static float markT; static int mark;
    /// <summary>打中的記號：0 打中 1 爆頭 2 打倒 3 被擋 4 完美格擋。</summary>
    public static void Mark(int kind) { if (Time.unscaledTime - markT < .12f && kind < mark) return; mark = kind; markT = Time.unscaledTime; }
    public static int LastMark => mark;
    void DrawMark(float cx, float cy)
    {
        float t = (Time.unscaledTime - markT) / (mark == 2 || mark == 4 ? .42f : .24f); if (markT <= 0 || t >= 1) return; float a = 1 - t * t, r = (mark == 2 || mark == 4 ? 15 : 11) + (1 - t) * 7; int n = mark == 2 || mark == 4 ? 7 : 5;
        var c = mark == 2 ? new Color(1, .22f, .14f, a) : mark == 1 ? new Color(1, .62f, .2f, a) : mark >= 3 ? new Color(1, .86f, .35f, a) : new Color(1, 1, 1, a); for (int i = 0; i < n; i++) { float d = r + i * 2; foreach (int x in new[] { -1, 1 }) foreach (int y in new[] { -1, 1 }) { Box(cx + x * d - 2, cy + y * d - 2, 4, 4, new Color(0, 0, 0, a * .4f)); Box(cx + x * d - 1.5f, cy + y * d - 1.5f, 3, 3, c); } }
    }
    static HUD I;
    GUIStyle give; string title, body, footer; (string t, Action a)[] opts; Vector2 scroll; bool map;
    readonly List<(string s, float t)> toasts = new List<(string, float)>();
    public static bool Modal => I && (I.opts != null || I.map || I.inv || I.troops || I.faceOn || I.wardOn || I.brandOn || I.loreOn || I.cmd);
    /// <summary>關掉所有畫面。</summary>
    static void Shut() { if (page2 != null) { page2.opts = null; return; } I.ending=-1; EndTrade(); bool f = I.faceOn; if (I.brandOn) I.EndBrand(); if (I.wardOn) I.EndWard(); back = null; I.opts = null; I.pick = null; I.map = I.inv = I.troops = I.faceOn = I.loreOn = I.cmd = false; I.EndLive(); I.dragSrc = -1; if (f) Player.I.RecalcGear(); }
    public static string LastTitle => I.opts == null ? null : I.title;
    public static string OptionAt(int i) => I.opts[i].t;
    public static int OptionCount => I.opts == null ? 0 : I.opts.Length;
    int turn; GUIStyle txt, big, btn, center, small; Texture2D dot; float W, H;
    static readonly Color Ink = new Color(.09f, .075f, .06f, .9f), Paper = new Color(1, .96f, .87f), Gold = new Color(1, .83f, .47f), Red = new Color(.75f, .2f, .15f);

    void Awake() { I = this; dot = Texture2D.whiteTexture; }

    public static int Toasted; public static void Toast(string s)
    { Toasted++; if (page2 != null) { page2.said.Add(s); return; }
        if (!I) return; if (Coop.Host && s.StartsWith("號外")) Coop.Share(s);
        I.toasts.Add((s, Time.unscaledTime)); if (I.toasts.Count > 3) I.toasts.RemoveAt(0);
        Log.Add(s);
    }
    static readonly List<string> news = new List<string>();
    /// <summary>遠方戰報：只記在大地圖旁，不打擾畫面。</summary>
    public static void News(string s) { news.Insert(0, Chronicle.Date(Game.I.day) + "　" + s); if (news.Count > 14) news.RemoveAt(14); }
    public static readonly List<string> Log = new List<string>();

    /// <summary>按 Esc 時要回去的上一層；沒有就直接關閉。</summary>
    public static Action back;
    public static void ClearLog() { news.Clear(); I.toasts.Clear(); }
    int[] kind; public static void Group(int[] k) { if (page2 != null) { page2.grouped = true; return; } if (k.Any(q => q != 2)) I.kind = k; }
    public static void Menu(string t, string b, params (string, Action)[] o) { if (page2 != null) { page2.title = t; page2.body = b; page2.opts = o; page2.grouped = false; return; } Shut(); I.kind = null; I.title = t; I.footer = null; I.body = b; I.opts = o; I.scroll = Vector2.zero; }
    /// <summary>選單捲到第幾項附近。</summary>
    public static void ScrollTo(int i) => I.scroll.y = page2 != null ? I.scroll.y : Mathf.Max(0, (i - 4) * 52);
    public static void Choose(int i) { var a = I.opts[i].a; I.opts = null; a?.Invoke(); }
    public static int Find(string s) => I.opts == null ? -1 : Array.FindIndex(I.opts, o => o.t.Contains(s));
    public static void Close() => Shut();
    public static void OpenMap(float z = 3.4f) { Shut(); I.map = true; I.realm = false; I.drag = false; I.zoom = z; var p = Player.I.transform.position; I.mapC = new Vector2(p.x, p.z); }
    Vector2 mapC, dragAt; float zoom = 2.2f, dragged; bool drag; Material mapMat; Texture2D tri;

    List<int> pick; int pickAt = -1; Func<int, string> pickSay; Action<int> pickGo; Action pickBack;
    /// <summary>在大地圖上挑一座城：只有亮著金框的點得到。</summary>
    public static void PickSite(List<int> l, Func<int, string> say, Action<int> go, Action exit)
    {
        OpenMap(); I.pick = l; I.pickAt = -1; I.pickSay = say; I.pickGo = go; I.pickBack = exit; var p = Player.I.transform.position; float x0 = p.x, x1 = p.x, z0 = p.z, z1 = p.z; foreach (int k in l) { var c = World.Sites[k].c; x0 = Mathf.Min(x0, c.x); x1 = Mathf.Max(x1, c.x); z0 = Mathf.Min(z0, c.y); z1 = Mathf.Max(z1, c.y); }
        I.mapC = new Vector2((x0 + x1) / 2, (z0 + z1) / 2); I.zoom = Mathf.Clamp(Mathf.Min(World.HalfX * 2 / (x1 - x0 + 500), World.HalfZ * 2 / (z1 - z0 + 500)), 1, 6);
    }
    public static bool Picking => I && I.map && I.pick != null; public static int PickedSite => Picking ? I.pickAt : -1; public static void PickOk() { int k = I.pickAt; if (k >= 0) I.pickGo(k); }

    static string K(KeyCode k) => Keys.Of(k);
    /// <summary>開新遊戲只講三句話，其餘邊玩邊提示。</summary>
    public static void Intro() => Menu("民國亂世", "民國初年，軍閥割據、列強環伺。\n你有一匹馬、一把大刀、一支駁殼槍。\n\n跟著黃色光柱走。", ("開始", null), (Web.Phone ? "按鍵說明" : "操作說明", () => ShowHelp()));
    // 只在有變化時出現幾秒，之後淡掉
    readonly Dictionary<string, (string s, float t)> shown = new Dictionary<string, (string, float)>();
    float Fresh(string key, string now, float hold) { if (!shown.TryGetValue(key, out var v) || v.s != now) shown[key] = v = (now, Time.unscaledTime); return Mathf.Clamp01(hold - (Time.unscaledTime - v.t)); }
    static Color Fade(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);
    Texture2D edge; Texture2D Edge { get { if (edge) return edge; const int n = 64; edge = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var c = new Color[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float u = Mathf.Abs(x / (n - 1f) * 2 - 1), v = Mathf.Abs(y / (n - 1f) * 2 - 1); c[y * n + x] = new Color(1, 1, 1, Mathf.SmoothStep(0, 1, Mathf.Clamp01((Mathf.Sqrt(u * u + v * v) - .62f) / .75f))); } edge.SetPixels(c); edge.Apply(); return edge; } }
    void Rim(Color c) { GUI.color = Web.Gui(c); GUI.DrawTexture(new Rect(0, 0, W, H), Edge); GUI.color = Color.white; }

    /// <summary>目標直接標在畫面上：菱形加距離；看不到時貼在邊上指方向。</summary>
    void Marker(Player p, Game g)
    {
        var t = g.RouteTarget; if (!t.HasValue || p.dead || g.InRing) return; var d = t.Value - p.transform.position; d.y = 0; float far = d.magnitude; if (far < (g.Guiding ? 3 : 8)) return; float s = Scale;
        var v = Camera.main.WorldToScreenPoint(t.Value + Vector3.up * (g.Guiding ? 2.7f : 3.4f)); float x = v.x / s, y = H - v.y / s; if (v.z < 0) { x = W - x; y = H; } x = Mathf.Clamp(x, 70, W - 70); y = Mathf.Clamp(y, 150, H - 300); var c = g.RouteColor; float z = 13 + 2 * Mathf.Sin(Time.unscaledTime * 4);
        var m = GUI.matrix; GUI.matrix = m * Matrix4x4.TRS(new Vector3(x, y), Quaternion.Euler(0, 0, 45), Vector3.one); Box(-z / 2 - 2, -z / 2 - 2, z + 4, z + 4, new Color(0, 0, 0, .7f)); Box(-z / 2, -z / 2, z, z, c); GUI.matrix = m;
        center.fontSize = 18; Label(x - 100, y + 12, 200, 26, $"{far:0} 公尺", center, Paper); if (g.Guiding) { center.fontSize = 22; Label(x - 100, y - 44, 200, 30, g.GuideWord, center, c); } center.fontSize = 22;
    }
    public static void ShowHelp(string label = "開始", Action then = null) => Menu("民國亂世", Web.Phone ? TouchHelp : "民國初年，軍閥割據、列強環伺。你有一匹馬、一把大刀、一支駁殼槍。\n\n" +
        $"移動　{K(KeyCode.W)} {K(KeyCode.A)} {K(KeyCode.S)} {K(KeyCode.D)}　　疾跑／疾馳　{K(KeyCode.LeftShift)}　　跳躍／手煞車　{K(KeyCode.Space)}　　蹲下／站起　{K(KeyCode.C)}（連按兩次翻滾）\n撿東西、上馬、搶車、交談　{K(KeyCode.F)}　　搶劫路人　{K(KeyCode.G)}　　偷竊　{K(KeyCode.U)}　　喇叭　{K(KeyCode.H)}　　吹哨叫馬　{K(KeyCode.J)}　　叫車　{K(KeyCode.K)}\n出海　到漁村的碼頭按 F，全隊一起上船；同樣的方向鍵開船，按住 Shift 張滿帆，靠岸按 F 登陸\n" +
        $"攻擊　{K(KeyCode.Mouse0)}，壓住蓄力、放開出手；按下前滑鼠甩的方向決定劈砍方向\n連點三下是連招，第三下最重；快被砍中時才按格擋，可以把對方彈開\n格擋／瞄準　{K(KeyCode.Mouse1)}　　換彈　{K(KeyCode.R)}　　金創藥　{K(KeyCode.T)}\n手榴彈　按住 {K(KeyCode.Q)} 瞄準、放開丟出　　換手榴彈、反坦克手雷、地雷、炸藥包　{K(KeyCode.Z)}\n" +
        $"武器　滾輪切換，或 {K(KeyCode.Alpha1)} 大刀　{K(KeyCode.Alpha2)} 長槍　{K(KeyCode.Alpha3)} 步槍　{K(KeyCode.Alpha4)} 駁殼槍\n指揮　{K(KeyCode.F1)} 打開指揮（打開後 1 2 3 選隊，F1 就位、F2 隨我來、F3 衝鋒、F4 前進、F5 後退、F6 立定、F7 撤退、F9 棋盤、X 繞後、C 佔高地）\n不打開也能命令全軍　{K(KeyCode.F2)} 隨我來　{K(KeyCode.F3)} 衝鋒　{K(KeyCode.F4)} 前進　{K(KeyCode.F6)} 立定　　{K(KeyCode.B)} 把旗插在你看著的地方　　{K(KeyCode.N)} 自動拾取\n庫存　{K(KeyCode.E)}　　部隊　{K(KeyCode.P)}（升級、留守、夥伴）　　資料庫　{K(KeyCode.I)}（任務、外交、技能、領地）　　地圖　{K(KeyCode.M)}（點一下標記目的地）\n存檔 {K(KeyCode.F5)}　讀檔 {K(KeyCode.F9)}　　選單 Esc（自訂按鍵、開新遊戲、換存檔）\n\n城裡和村莊的酒館可以買物品庫，存進去的錢與東西死掉也不會不見，但只能回到那個地方領。", (label, then));

    void Update()
    {
        Sfx.Tick(gameObject);
        if (!AutoTest.Running && Application.runInBackground != Coop.On) Application.runInBackground = Coop.On;      // 開著好友房時，切到別的視窗也繼續跑，不然其他人會跟著停住
        if (Keys.Waiting) { if (opts == null) Keys.Cancel(); else { Keys.Listen(); Cursor.lockState = CursorLockMode.None; Cursor.visible = true; return; } }
        Banner.Tick(); if (brandOn) { BrandTick(); if (Input.GetKeyDown(KeyCode.Escape) && Input.compositionString == "") Close(); else { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; if (!AutoTest.Running) Time.timeScale = Coop.On ? 1 : 0; return; } }      // 正在打字，其他快捷鍵都不動作
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (live) EndLive(); else if (faceOn) FaceDone(); else if (wardOn) WardDone(); else if (loreOn) Game.I.Codex(); else if (map && pick != null) pickBack(); else if (back != null && opts != null) back(); else if (Modal) Close(); else Game.I.PauseMenu();
        }
        if (live) LiveTick(); else if (Input.GetKeyDown(KeyCode.F1)) { if (cmd) Close(); else if (!Modal && !Player.I.dead && !Game.I.over && !Game.I.title) OpenLive(); }
        if (Input.GetKeyDown(KeyCode.E)) { if (inv) Close(); else if (!Modal && !Player.I.dead && !Game.I.over) OpenBag(); }
        if (Input.GetKeyDown(KeyCode.P)) { if (troops) Close(); else if (!Modal && !Player.I.dead && !Game.I.over) OpenParty(); }
        if (Input.GetKeyDown(KeyCode.I)) { if (LastTitle == Game.CodexTitle || loreOn) Close(); else if (opts == null && !faceOn && !wardOn && !cmd && !Player.I.dead && !Game.I.over) Game.I.Codex(); }
        if (Input.GetKeyDown(KeyCode.M) && opts == null && !faceOn && !wardOn && !loreOn && !cmd) { if (map) map = false; else OpenMap(); }
        if (opts != null) for (int i = 0; i < Mathf.Min(10, opts.Length); i++) if (Input.RawDown(i == 9 ? KeyCode.Alpha0 : KeyCode.Alpha1 + i)) { Choose(i); break; }
        if (!AutoTest.Running) Time.timeScale = Modal && !Coop.On ? 0 : Game.I.Waiting && Input.GetKey(KeyCode.LeftShift) ? 3 : Slow;      // 昏迷等勝負時，按住 Shift 加快
        bool free = Modal || Web.Phone; var want = free ? CursorLockMode.None : CursorLockMode.Locked; if (Cursor.lockState != want || !Web.On) Cursor.lockState = want; Cursor.visible = free; if (Web.On) TouchTick();
        hurt = Mathf.MoveTowards(hurt, 0, Time.unscaledDeltaTime * 1.5f); AlarmTime(); if (!Modal && !Game.I.title && Input.GetKeyDown(KeyCode.Y)) Game.I.GoAlarm();
    }

    /// <summary>介面以 1080 高為準；螢幕比較方（平板、4:3）時改用寬度縮小，兩邊的面板才放得下。</summary>
    public static float Scale => Mathf.Min(Screen.height / 1080f, Screen.width / 1780f);
    void Box(float x, float y, float w, float h, Color c) { GUI.color = Web.Gui(c); GUI.DrawTexture(new Rect(x, y, w, h), dot); GUI.color = Color.white; }
    void Bar(float x, float y, float w, float h, float v, Color c) { Box(x - 2, y - 2, w + 4, h + 4, Ink); Box(x, y, w * Mathf.Clamp01(v), h, c); }
    void Label(float x, float y, float w, float h, string s, GUIStyle st, Color c)
    {
        st.normal.textColor = new Color(0, 0, 0, .75f * c.a); GUI.Label(new Rect(x + 1.5f, y + 1.5f, w, h), s, st);
        st.normal.textColor = Web.Gui(c); GUI.Label(new Rect(x, y, w, h), s, st);
    }

    /// <summary>白色三角箭頭（尾端內凹），代表玩家自己。</summary>
    static Texture2D MakeTri()
    {
        const int n = 64; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var c = new Color[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float a = 0;
            for (int s = 0; s < 9; s++) { float u = Mathf.Abs((x + (s % 3 + .5f) / 3) / n - .5f), v = (y + (s / 3 + .5f) / 3) / n; if (u < (.98f - v) * .46f && v > .04f + (.5f - u) * .42f) a += 1 / 9f; }
            c[y * n + x] = new Color(1, 1, 1, a);
        }
        t.SetPixels(c); t.Apply(); return t;
    }

    void Arrow(Vector2 at, float size, float yaw)
    {
        var m = GUI.matrix; GUI.matrix = m * Matrix4x4.TRS(at, Quaternion.Euler(0, 0, yaw), Vector3.one) * Matrix4x4.Translate(-at);
        foreach (int k in new[] { 6, 0 }) { GUI.color = k > 0 ? Color.black : Color.white; GUI.DrawTexture(new Rect(at.x - (size + k) / 2, at.y - (size + k) / 2, size + k, size + k), tri); }
        GUI.color = Color.white; GUI.matrix = m;
    }

    /// <summary>沿路線每隔幾公尺畫一點，連成一條線。</summary>
    void DrawRoute(Game g, float step, float size, Func<Vector3, Vector2?> to)
    {
        var c = g.RouteColor; float left = 0;
        for (int i = 0; i + 1 < g.route.Count; i++)
        {
            Vector3 a = g.route[i], b = g.route[i + 1]; a.y = b.y = 0; float len = Vector3.Distance(a, b);
            for (; left < len; left += step) { var q = to(Vector3.Lerp(a, b, left / len)); if (q.HasValue) Box(q.Value.x - size / 2, q.Value.y - size / 2, size, size, c); }
            left -= len;
        }
    }

    void Styles()
    {
        tri = MakeTri(); mapMat = new Material(Resources.Load<Shader>("Shaders/Map"));
        var f = Web.Font(false, 22, "Microsoft JhengHei UI", "Microsoft JhengHei", "Microsoft YaHei");
        var k = Web.Font(true, 44, "DFKai-SB", "KaiTi", "Microsoft JhengHei");
        txt = new GUIStyle(GUI.skin.label) { font = f, fontSize = 22, wordWrap = true }; small = new GUIStyle(txt) { fontSize = 17, wordWrap = false };
        center = new GUIStyle(txt) { alignment = TextAnchor.MiddleCenter }; big = new GUIStyle(txt) { font = k, fontSize = 44, alignment = TextAnchor.MiddleLeft, wordWrap = false };
        btn = new GUIStyle(txt) { alignment = TextAnchor.MiddleLeft, padding = new RectOffset(16, 10, 7, 7) };
        var n = new Texture2D(1, 1); n.SetPixel(0, 0, new Color(.2f, .16f, .12f, .95f)); n.Apply(); var h = new Texture2D(1, 1); h.SetPixel(0, 0, new Color(.48f, .16f, .11f, 1)); h.Apply();
        btn.normal.background = n; btn.hover.background = btn.active.background = h; btn.normal.textColor = btn.hover.textColor = btn.active.textColor = Web.Gui(Paper);
    }

    void OnGUI()
    {
        if (txt == null || turn != Lang.Turn) { turn = Lang.Turn; field = null; Styles(); }
        float s = Scale; H = Screen.height / s; W = Screen.width / s; GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
        var p = Player.I; var g = Game.I; if (!p || !g) return;
        if (Event.current.type == EventType.Repaint) { { float k = 1 - (Time.unscaledTime - curtain) / .9f; if (k > 0) Box(0, 0, W, H, new Color(0, 0, 0, Mathf.Min(1, k * 1.6f))); } if (hurt > 0) Rim(new Color(.62f, .03f, .02f, Mathf.Min(1, hurt * .9f))); float life = p.hp / p.maxHp; if (!p.dead && life < .4f && !g.title) Rim(new Color(.5f, 0, 0, (.4f - life) * 2 * (.75f + .25f * Mathf.Sin(Time.unscaledTime * 5)))); if (wardOn) { } else if (g.title) Box(0, 0, W, H, new Color(.05f, .035f, .025f, .55f)); else if (!map && !faceOn) Status(p, g); }
        if (map) BigMap(g);
        var flat = GUI.matrix; if (panZoom > 1) GUI.matrix = PanelMatrix(s); if (inv) Inventory(p, g); else if (troops) PartyPanel(g); else if (faceOn) FacePanel(p); else if (wardOn) WardPanel(p); else if (brandOn) BrandPanel(); else if (loreOn) LorePanel(g); else if (cmd) CommandPanel(p, g); GUI.matrix = flat;
        if (opts != null && EndScene()) return;
        if (opts != null) { float bs = s * Web.Big; H = Screen.height / bs; W = Screen.width / bs; GUI.matrix = Matrix4x4.Scale(new Vector3(bs, bs, 1)); Dialog(); H = Screen.height / s; W = Screen.width / s; GUI.matrix = flat; }
        if (Event.current.type != EventType.Repaint || g.title || faceOn || wardOn || brandOn || loreOn || cmd) return;
        bool low = inv || troops; float y = low ? 996 : live ? 312 : Web.Phone ? 210 : 150;      // 開著物品欄時只在面板下方顯示最新的兩則
        if (alarms.Count > 0 && !Modal) { DrawAlarm(); y += AlarmH; }
        for (int i = low ? Mathf.Max(0, toasts.Count - 2) : 0; i < toasts.Count; i++)
        {
            float a = Mathf.Clamp01(4.2f - (Time.unscaledTime - toasts[i].t)); if (a <= 0) continue;
            float lim = Modal && !low ? 460 : 900, w = Mathf.Min(lim, txt.CalcSize(new GUIContent(toasts[i].s)).x + 36), h = txt.CalcHeight(new GUIContent(toasts[i].s), w - 30) + 8;
            float x = Modal && !low ? W - 20 - w : W / 2 - w / 2;      // 開著選單或地圖時改放右側，不遮內容
            Box(x, y, w, h, new Color(Ink.r, Ink.g, Ink.b, .72f * a)); Label(x + 14, y + 3, w - 28, h, toasts[i].s, center, new Color(Paper.r, Paper.g, Paper.b, a)); y += h + 5;
        }
    }

    void Status(Player p, Game g)
    {
        if(g.OnDuty){
            string mode=g.post==0?$"艦橋　{g.navalSpeed*1.944f:0} 節":g.post==1?"主砲":"前甲板";
            string hint=g.post==0?"前進／後退　左右轉舵":g.post==2?"移動巡視甲板":!g.opponent || g.TheirHull<=0?"敵艦已沉":!g.Broadside?"請轉舵，讓船側對敵":Time.time<g.readyAt?$"裝填 {g.readyAt-Time.time:0.0} 秒":!p.GunElevation?"瞄準水線":Mathf.Abs(g.BearingError(p.CamYaw))<=7?(Web.Phone?"按主砲齊射":"左鍵齊射"):g.BearingError(p.CamYaw)>0?"向右瞄準 →":"← 向左瞄準";
            Box(W/2-245,94,490,68,Ink);
            Label(W/2-245,95,490,32,(g.drill?"演練　":"")+g.flagship.name+"　"+mode+$"　耐久 {g.OwnHull}　敵 {g.TheirHull}",center,Paper);
            Label(W/2-245,126,490,32,hint+(Web.Phone?"":"　空白鍵切換視角"),center,Gold);
            if(g.post==1){Box(W/2-18,H/2,36,2,Gold);Box(W/2,H/2-14,2,30,Gold);}
        }
        FlagMarks(g, p); Marker(p, g);      // 左下：體力
        var keep = Move(30, H - 178, 330, 134); Label(40, H - 172, 600, 34, g.LedMen > 0 ? $"大洋 {g.money}　　部隊 {g.OwnMen}/{g.PartyMax}　　將領帶 {g.LedMen}" : $"大洋 {g.money}　　部隊 {g.OwnMen}/{g.PartyMax}", txt, Paper);
        Bar(42, H - 130, 320, 16, p.hp / p.maxHp, Red);
        if (p.horse) { Bar(42, H - 106, 320, 8, p.horse.hp / p.horse.maxHp, new Color(.6f, .4f, .2f)); if (p.horse.stamina < 98) Bar(42, H - 90, 320, 6, p.horse.stamina / 100, Gold); }
        else if (p.car) Bar(42, H - 106, 320, 8, p.car.hp / (p.car.truck ? 520f : 320f), new Color(.5f, .55f, .6f)); else if (!p.boat && p.stamina < 98) Bar(42, H - 106, 320, 6, p.stamina / 100, Gold);
        Label(40, H - 78, Lang.Zh ? 500 : 400, 28, $"金創藥 {p.meds} [T]　{Player.BombName[p.bombSel]} {p.bombs[p.bombSel]} [Q]", small, Paper); { float a = g.points > 0 ? Fresh("skill", g.points + "", 8) : 0; if (a > 0) Label(40, H - 212, 420, 30, $"有 {g.points} 點技能點可用 [I]", txt, Fade(Gold, a)); } GUI.matrix = keep;
        // 右下：武器
        string am = p.w.ranged ? (p.reloadT > 0 ? "裝填中…" : $"{p.ammo[p.slot]} / {p.reserve[p.slot]}") : "";
        float wa = g.OnDuty ? 0 : Fresh("weapon", p.slot + p.w.name, 3.5f); keep = Move(W - 40, H - 130, W - 40, 116); if (wa > 0) Label(W - 640, H - 130, 600, 56, p.w.name, Right(big), Fade(p.w.tier == 2 ? new Color(1, .75f, .25f) : p.w.tier == 1 ? new Color(.6f, .85f, 1) : Paper, wa)); Label(Web.Phone ? W - 1080 : W - 440, Web.Phone ? H - 118 : H - 76, 400, 40, g.OnDuty?"":am, Right(txt), Paper); GUI.matrix = keep;
        big.alignment = TextAnchor.MiddleLeft; txt.alignment = TextAnchor.UpperLeft;
        // 右上：時間、轄區、通緝
        int hr = (int)World.Hour, mi = (int)((World.Hour - hr) * 60);
        Label(W - 540, 30, 500, 34, $"{hr:00}:{mi:00}", Right(txt), Paper); { float a = Fresh("date", Coop.Today + "/" + (int)g.Juris, 7); Label(W - 540, 60, 500, 30, Chronicle.Date(Coop.Today), Right(small), Paper); { if (g.Stars == 0 && a > 0) Label(W - (Lang.Zh ? 540 : 292), 86, Lang.Zh ? 500 : 252, 30, World.OceanName(Player.I.transform.position) ?? $"{Factions.Name[(int)g.Juris]}轄區", Right(small), Fade(Gold, a)); } } txt.alignment = small.alignment = TextAnchor.UpperLeft;
        int st = g.Stars;
        if (st > 0) for (int i = 0; i < 5; i++) Label(W - 240 + i * 40, 90, 44, 50, i < st ? "★" : "☆", big, i < st ? (Time.time - g.lastSeen > 3 && Time.unscaledTime % .6f < .3f ? new Color(1, 1, 1, .5f) : Gold) : new Color(1, 1, 1, .35f));
        // 左上：目標
        string goal = g.OnDuty ? "" : Coop.Guest ? Coop.TaskText : g.quest != Game.Quest.None ? g.questText : g.StepText(); float ga = Fresh("goal", goal, 9); if (ga > 0 && goal != "") { Box(40, 34, 4, 32, Fade(Gold, ga)); Label(56, 32, 760, 34, goal, txt, Fade(g.quest != Game.Quest.None || Coop.Guest ? Gold : Paper, ga)); }
        DrawThreats(g); foreach (var x in World.Sites) if (x.Capturable && x.progress > 0 && Vector3.Distance(x.Pos, p.transform.position) < 80)
        { Label(W / 2 - 250, 60, 500, 34, $"{Factions.Name[(int)x.capturer]}正在佔領{x.name}", center, Paper); Bar(W / 2 - 180, 98, 360, 14, x.progress, Factions.Color[(int)x.capturer]); }
        var bt = g.battle;
        if (bt != null && (bt.live || bt.side >= 0) && Vector3.Distance(bt.pos, p.transform.position) < 320)
        {
            float m = 46, na = bt.muster > 0 ? 1 : Fresh("battle", bt.name, 8); if (na > 0) Label(W / 2 - 300, 12, 600, 34, bt.muster > 0 ? $"{bt.name}　{bt.muster:0}" : bt.name, center, Fade(Gold, na));
            foreach (int q in new[] { 0, 1 }) { float x = q == 0 ? W / 2 - 310 : W / 2 + 20; var f = q == 0 ? bt.a : bt.b; int left = q == 0 ? bt.Na : bt.Nb; Bar(x, 54, 290, 14, left / m, Factions.Color[(int)f]); if (bt.side == q) Box(x - 2, 72, 294, 3, Gold); Label(x, 74, 290, 28, $"{bt.Who(q == 0)} {left}", small, bt.side == q ? Gold : Paper); if (bt.live && bt.muster <= 0) Label(x, 74, 290, 28, "士氣" + Game.NerveWord(g.sideNerve[q]), Right(small), Game.NerveColor(g.sideNerve[q])); small.alignment = TextAnchor.UpperLeft; }
        }
        if (g.Shut && g.battle != null && g.gates.Any(x => x) && Vector3.Distance(g.battle.pos, p.transform.position) < 320) { float k = g.gates.Where(x => x).Min(x => x.hp) / SiegeGate.Full; Box(W / 2 - 180, 98, 360, 40, new Color(0, 0, 0, .5f)); Label(W / 2 - 170, 100, 90, 34, "城門", small, Gold); Bar(W / 2 - 90, 112, 255, 12, k, new Color(.7f, .45f, .2f)); }
        // 準心
        if (!p.dead && !p.Driving)
        {
            float cx = W / 2, cy = H / 2; if (Event.current.type == EventType.Repaint) DrawMark(cx, cy); if (p.AimBomb) Label(cx - 300, cy + 190, 600, 34, Web.Phone ? "滑動瞄準，放開就丟出去" : $"放開 {K(KeyCode.Q)} 丟出去", center, Gold); if (!p.w.ranged && p.Charge > 0) { Box(cx - 41, cy + 62, 82, 7, new Color(0, 0, 0, .5f)); Bar(cx - 40, cy + 63, 80, 5, p.Charge, p.Charge >= 1 ? new Color(1, .5f, .15f) : Gold); }
            if (p.w.ranged) { float r = p.Aiming ? 7 : 16; foreach (int q in new[] { -1, 1 }) { Box(cx + q * r - (q < 0 ? 9 : 0), cy - 1, 9, 2, Paper); Box(cx - 1, cy + q * r - (q < 0 ? 9 : 0), 2, 9, Paper); } }
            else { Box(cx - 2, cy - 2, 4, 4, Paper); if (p.WindTime >= 0) Label(cx - 60, cy + 26, 120, 34, new[] { "右劈", "左劈", "上劈", "突刺" }[p.atkDir], center, Gold); }
        }
        if (p.prompt != null && !(Web.Phone && (p.prompt.Contains("[F]") || p.prompt.Contains("[G]")))) { bool raw = Lang.Raw; string say = p.prompt; if (p.alt != null) { say = Lang.Show(p.prompt) + "　　" + Keys.Text(Lang.T(p.alt).Replace("[F]", "[J]")); Lang.Raw = true; } float w = txt.CalcSize(new GUIContent(say)).x + 50; Box(W / 2 - w / 2, H - 250, w, 44, Ink); Label(W / 2 - w / 2, H - 250, w, 42, say, center, Paper); Lang.Raw = raw; }
        if (p.dead && Coop.Guest)
        {
            string see = p.watch ? "正在看　" + (p.watch.title ?? "弟兄") : ""; Box(W / 2 - 430, H - 236, 860, 150, new Color(0, 0, 0, .6f)); Label(W / 2 - 420, H - 232, 840, 56, "昏迷中", Center(big), new Color(1, .42f, .34f));
            Label(W / 2 - 420, H - 174, 840, 36, (Coop.Sitting ? "這場會戰打完就回來" : "等一下就回到房主身邊") + (see != "" ? "　　" + see : ""), center, Paper); if (Coop.Sitting && p.watch && !Web.Phone) Label(W / 2 - 420, H - 134, 840, 34, "[左鍵／右鍵] 換人看　[滑鼠] 轉視角", center, Gold);
        }
        else if (p.dead && g.Waiting)
        {
            string who = p.watch ? "正在看　" + (p.watch.title ?? (p.watch.elite ? "精兵" : "弟兄")) + "　" + (p.watch.w != null ? p.watch.w.name : "") : "";
            Box(W / 2 - 430, H - 236, 860, 176, new Color(0, 0, 0, .6f)); Label(W / 2 - 420, H - 232, 840, 56, g.Carried ? "弟兄扛著你撤退" : g.carrier ? "弟兄正趕來救你" : "昏迷中", Center(big), new Color(1, .42f, .34f));
            Label(W / 2 - 420, H - 174, 840, 36, $"自己人 {g.downFriends}　追兵 {g.downFoes}　　{(g.Carried && g.refuge != null ? $"前往{g.refuge.name}　還有 {Vector3.Distance(p.transform.position, g.refuge.Pos):0} 公尺" : who)}", center, Paper); if (p.watch) Bar(W / 2 - 160, H - 136, 320, 8, p.watch.hp / p.watch.maxHp, Red);
            if (!Web.Phone) Label(W / 2 - 420, H - 122, 840, 34, "[左鍵／右鍵] 換人看　[滑鼠] 轉視角　[Shift] 加快" + (g.Carried ? "" : "　[空白鍵] 不等了"), center, Gold);
        }
        else if (p.dead) { Label(0, H / 2 - 60, W, 120, "昏迷中", Center(big), Red); if (!Web.Phone) Label(0, H / 2 + 40, W, 34, "[空白鍵] 不等了", center, Paper); } big.alignment = TextAnchor.MiddleLeft;
        var boss = g.BossNear(130); if (boss) { Box(W / 2 - 330, 98, 660, 50, new Color(0, 0, 0, .55f)); Label(W / 2 - 320, 96, 640, 30, $"傳奇　{boss.title}　{Mathf.Max(0, boss.hp):0} / {boss.maxHp:0}", center, Gold); Bar(W / 2 - 310, 130, 620, 11, boss.hp / boss.maxHp, Red); }
        Badges(p); if (g.InRing) RingBar(p, g); else MiniMap(p, g); Names(p); SayMarks(p); if (live) LivePanel(p, g);
    }

    void Names(Player p)
    {
        var cam = Camera.main; float s = Scale;
        foreach (var a in Actor.All)
        {
            if (!(a is Npc n) || n.dead || n.title == null || n.legend && !n.angry) continue;
            float d = Vector3.Distance(n.transform.position, p.transform.position); if (d > (n.army != null ? 110 : 22)) continue;
            var v = cam.WorldToScreenPoint(n.transform.position + Vector3.up * ((n.Mounted ? 3.1f : 2.15f) + (n.army != null ? .6f : 0))); if (v.z < 0) continue;
            string t = n.army != null ? $"{Factions.Name[(int)n.fac]}・將領 {n.title}　{Game.Force(n.battle != null ? Mathf.Max(1, n.battle.Na) : n.army.n)}" : n.title;
            Label(v.x / s - 200, H - v.y / s - 15, 400, 30, t, center, n.army != null && Game.Hostile(n, p) ? new Color(1, .4f, .35f) : n.legend ? Gold : Paper);
        }
    }

    static GUIStyle Right(GUIStyle s) { s.alignment = TextAnchor.UpperRight; return s; }
    static GUIStyle Center(GUIStyle s) { s.alignment = TextAnchor.MiddleCenter; return s; }

    static string Icon(Npc n) => n.legend ? "俠" : new[] { "", "商", "馬", "警", "官", "長", "酒", "友", "車", "門" }[(int)n.role];

    /// <summary>GTA 式小地圖：自己是中央的三角形，地圖隨鏡頭旋轉，上方就是你面對的方向。</summary>
    static readonly Color MateC = new Color(.35f, .9f, 1); const float MiniS = 270, MiniX = 40, MiniY = 160; /// <summary>手機：手指是不是點在小地圖上（介面座標）。</summary>
    public static bool MapOpen => I && I.map; public static bool OnMini(Vector2 q) => q.x > MiniX - 4 && q.x < MiniX + MiniS + 4 && q.y > MiniY - 4 && q.y < MiniY + MiniS + 4;
    static float curtain = -9; public static void Curtain() => curtain = Time.unscaledTime;
    void RingBar(Player p, Game g)
    {
        var n = g.RingMan; if (!n || !n.duel) return; Label(W / 2 - 300, 12, 600, 34, "比武", center, Gold);
        Bar(W / 2 - 310, 54, 290, 14, p.hp / p.maxHp, Red); Label(W / 2 - 310, 74, 290, 28, "你", small, Gold); Bar(W / 2 + 20, 54, 290, 14, Mathf.Clamp01((n.hp / n.maxHp - .2f) / .8f), new Color(.75f, .55f, .2f)); Label(W / 2 + 20, 74, 290, 28, n.title, small, Paper);
        int c = g.RingCount; if (c > 0) { center.fontSize = 90; Label(W / 2 - 200, Web.Phone ? 300 : 234, 400, 112, c + "", center, Gold); center.fontSize = 22; }
    }
    void MiniMap(Player p, Game g)
    {
        const float S = MiniS, R = 95; float x0 = MiniX, y0 = Web.Phone ? MiniY : H - 470; var c = p.transform.position; float yaw = p.CamYaw * Mathf.Deg2Rad, sn = Mathf.Sin(yaw), cs = Mathf.Cos(yaw);
        Box(x0 - 4, y0 - 4, S + 8, S + 8, Ink);
        mapMat.SetVector("_View", new Vector4(((c.x - World.MidX) / World.HalfX + 1) / 2, (c.z / World.HalfZ + 1) / 2, R / World.HalfZ / 2, yaw)); mapMat.SetFloat("_Asp", World.HalfZ / World.HalfX);
        var keep = GUI.matrix; float k0 = Screen.height / 1080f; bool srgb = GL.sRGBWrite; GUI.matrix = Matrix4x4.identity; GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
        Graphics.DrawTexture(OnScreen(keep, new Rect(x0, y0, S, S)), World.MapTex, mapMat); GL.sRGBWrite = srgb; GUI.matrix = keep;
        Vector2? To(Vector3 q, bool clamp)
        {
            float wx = (q.x - c.x) / R, wz = (q.z - c.z) / R, dx = wx * cs - wz * sn, dy = wx * sn + wz * cs, m = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
            if (m > .95f) { if (!clamp) return null; dx *= .95f / m; dy *= .95f / m; }
            return new Vector2(x0 + S / 2 + dx * S / 2, y0 + S / 2 - dy * S / 2);
        }
        void Dot(Vector3 q, Color k, float z, bool clamp = false) { var v = To(q, clamp); if (!v.HasValue) return; Box(v.Value.x - z / 2 - 1, v.Value.y - z / 2 - 1, z + 2, z + 2, new Color(0, 0, 0, .7f)); Box(v.Value.x - z / 2, v.Value.y - z / 2, z, z, k); }
        void Char(Vector3 q, string s, Color k, bool clamp = false) { var v = To(q, clamp); if (!v.HasValue) return; Box(v.Value.x - 11, v.Value.y - 11, 22, 22, new Color(0, 0, 0, .65f)); center.fontSize = 16; Label(v.Value.x - 20, v.Value.y - 13, 40, 26, s, center, k); center.fontSize = 22; }
        DrawRoute(g, 3, 6, q => To(q, false));
        foreach (var s in World.Sites) if (s.Capturable) Dot(s.FlagPos, Factions.Color[(int)s.owner], 11);
        foreach (var b in Boat.All) if (!b.helm) Char(b.transform.position, "船", new Color(.62f, .86f, 1));
        foreach (var h in Horse.All) if (h.Mine && !h.rider) Char(h.transform.position, "騎", new Color(1, .8f, .55f));
        if (g.auto != null && g.auto.obj && !g.auto.obj.driver) Char(g.auto.obj.transform.position, "車", new Color(.62f, .86f, 1));
        foreach (var a in Actor.All)
        {
            if (a.dead || a == p) continue; var n = a as Npc;
            if (Game.Hostile(a, p)) Dot(a.transform.position, new Color(1, .2f, .15f), 6); else if (n && n.mine) Dot(a.transform.position, SquadC[0], 6); else if (a.fac == Fac.Player || n.ally) Dot(a.transform.position, new Color(.4f, 1, .4f), 5); else if (n.role != Role.None) Char(a.transform.position, Icon(n), Gold);
        }
        foreach (var a in g.armies) if (a.n > 0 && !a.live) { if (a.Fighting) Char(a.pos, "戰", new Color(1, .7f, .3f)); else Dot(a.pos, Game.AtWar(Fac.Player, a.fac) ? new Color(1, .35f, .3f) : Color.white, 9); }
        foreach (var h in g.Heroes) if (h.roam && !h.npc) { if (Time.time - h.clash < 4) Char(h.at, "戰", new Color(.45f, 1, .45f)); else Dot(h.at, new Color(.45f, 1, .45f), 9); }
        { Vector3? hot = null; float hd = 700; foreach (var a in g.armies) if (a.Fighting) { float q = Vector3.Distance(a.pos, c); if (q < hd) { hd = q; hot = a.pos; } } if (hot.HasValue) Char(hot.Value, "戰", new Color(1, .7f, .3f), true); }      // 最近的一場交戰貼在邊上指方向
        foreach (var r in g.threats) if (Time.unscaledTime % 1 < .6f) Char(r.site.Pos, "危", new Color(1, .3f, .2f), true); if (g.battle != null) Char(g.battle.pos, "戰", new Color(1, .4f, .3f), true); if (g.feud != null) Char(g.feud.pos, "戰", new Color(1, .7f, .3f), true);
        foreach (var m in Coop.Mates) Char(m.at, "友", m.down ? new Color(1, .45f, .35f) : MateC, true); var t = g.RouteTarget; if (t.HasValue) Dot(t.Value, g.RouteColor, 14, true);
        Char(c + Vector3.forward * 9999, "北", Color.white, true);
        Arrow(new Vector2(x0 + S / 2, y0 + S / 2), 26, p.transform.eulerAngles.y - p.CamYaw); if (Web.Phone) { Box(x0 + S - 44, y0 + S - 44, 40, 40, new Color(0, 0, 0, .6f)); Box(x0 + S - 35, y0 + S - 26, 22, 4, Paper); Box(x0 + S - 26, y0 + S - 35, 4, 22, Paper); }      // 右下角的加號：點了會放大
    }

    static int railsOn = -1;
    /// <summary>大地圖要不要畫鐵路；鐵路多的時候很亂，讓玩家自己關，下次開遊戲還記得。</summary>
    public static bool RailsOn { get { if (railsOn < 0) railsOn = AutoTest.Running ? 1 : PlayerPrefs.GetInt("mapRails", 1); return railsOn == 1; } set { railsOn = value ? 1 : 0; if (!AutoTest.Running) { PlayerPrefs.SetInt("mapRails", railsOn); PlayerPrefs.Save(); } } }
    /// <summary>大地圖：滾輪縮放、拖曳移動、點一下標記目的地、右鍵清除。</summary>
    void BigMap(Game g)
    {
        const float Asp = World.HalfX / World.HalfZ; float S = 940, T = S * Asp, x0 = W / 2 - T / 2, y0 = 70, e = World.HalfZ / zoom; var ev = Event.current; var area = new Rect(x0, y0, T, S); var me = Player.I.transform.position;
        Vector2 World2(Vector2 m) => new Vector2(mapC.x + ((m.x - x0) / S * 2 - Asp) * e, mapC.y - ((m.y - y0) / S * 2 - 1) * e);
        Vector2 P(Vector3 q) => new Vector2(((q.x - mapC.x) / e + Asp) / 2 * S, (1 - (q.z - mapC.y) / e) / 2 * S);
        void Clamp() { float k = 1 - 1 / zoom, kx = World.HalfX * k, kz = World.HalfZ * k; mapC = new Vector2(Mathf.Clamp(mapC.x, World.MidX - kx, World.MidX + kx), Mathf.Clamp(mapC.y, -kz, kz)); }
        Clamp();
        if (ev.type == EventType.ScrollWheel && area.Contains(ev.mousePosition))
        {
            var at = World2(ev.mousePosition); zoom = Mathf.Clamp(zoom * (ev.delta.y < 0 ? 1.2f : 1 / 1.2f), 1, 16); e = World.HalfZ / zoom; mapC += at - World2(ev.mousePosition); Clamp(); ev.Use();
        }
        if (ev.type == EventType.MouseDown && area.Contains(ev.mousePosition)) { if (ev.button == 1) { if (pick == null) g.SetWaypoint(null); } else if (ev.button == 0) { drag = true; dragged = 0; dragAt = ev.mousePosition; } }
        if (ev.type == EventType.MouseDrag && drag) { var d = ev.mousePosition - dragAt; dragAt = ev.mousePosition; dragged += d.magnitude; if (dragged > 8) { mapC += new Vector2(-d.x, d.y) * 2 * e / S; Clamp(); } }
        if (ev.type == EventType.MouseUp && drag) { drag = false; if (dragged <= 8) ClickMap(World2(ev.mousePosition), 18 * 2 * e / S); }
        if (ev.type == EventType.Repaint)
        {
            Box(0, 0, W, H, new Color(.05f, .04f, .03f, .85f)); float u = (mapC.x - World.MidX - e * Asp) / World.HalfX / 2 + .5f, v = (mapC.y - e) / World.HalfZ / 2 + .5f;
            GUI.DrawTextureWithTexCoords(area, World.MapTex, new Rect(u, v, 1 / zoom, 1 / zoom)); if (realm) DrawRealm(area, new Rect(u, v, 1 / zoom, 1 / zoom)); GUI.BeginGroup(area);
            DrawRoute(g, 4 * e / S, 6, q => { var w = P(q); return w.x < 0 || w.y < 0 || w.x > T || w.y > S ? (Vector2?)null : w; });
            center.fontSize = zoom < 1.5f ? 15 : 18;
            if (!realm && (Lang.Zh || zoom >= 1.5f)) for (int i = 0; i < World.Fields.Length; i++) { var q = P(new Vector3(World.Fields[i].x, 0, World.Fields[i].y)); Label(q.x - 80, q.y - 12, 160, 24, $"{World.FieldName[i]}・{World.KindName[(int)World.Kinds[i]]}", center, new Color(.75f, .9f, .65f, .8f)); }
            center.fontSize = zoom < 1.5f ? 26 : zoom < 4 ? 40 : 56; for (int i = 0; i < World.ProvPos.Length; i++) { var q = P(new Vector3(World.ProvPos[i].x, 0, World.ProvPos[i].y)); Label(q.x - 199, q.y - 39, 400, 80, ChinaData.Prov[i], center, new Color(0, 0, 0, .45f)); Label(q.x - 200, q.y - 40, 400, 80, ChinaData.Prov[i], center, new Color(1, .95f, .8f, .5f)); }
            center.fontSize = zoom < 1.5f ? 13 : 18;
            for(int j=0;j<World.Pacific.Length;j++) {
                var point=P(World.Pacific[j]); var owner=g.IslandLabel(j,out var tint);
                Box(point.x-5,point.y-5,10,10,Ink); Box(point.x-4,point.y-4,8,8,tint);
                Label(point.x-90,point.y-29,180,24,owner,center,tint);
                Label(point.x-110,point.y+2,220,26,World.PacificNames[j],center,Paper);
            }      // 據點多，縮到最小時只寫城名
            foreach (var s in World.Sites)
            {
                if (realm && zoom < 1.5f && !s.Capturable) continue; var q = P(s.Pos); float z = s.kind == SiteKind.Town ? zoom < 1.5f ? 7 : 9 : zoom < 1.5f ? 3 : 5; if (g.Threatened(s) && Time.unscaledTime % .8f < .5f) { Box(q.x - z - 9, q.y - z - 9, z * 2 + 18, z * 2 + 18, new Color(1, .2f, .1f, .95f)); Label(q.x - 60, q.y - z - 38, 120, 28, "告急", center, new Color(1, .45f, .35f)); } Box(q.x - z - 2, q.y - z - 2, z * 2 + 4, z * 2 + 4, Ink); Box(q.x - z, q.y - z, z * 2, z * 2, Factions.Color[(int)s.owner]);
                if (zoom < 1.5f && s.kind != SiteKind.Town && !s.dock.HasValue) continue; Label(q.x - 100, q.y + z, 200, 26, s.kind == SiteKind.Town && zoom >= 1.5f ? $"{s.name}・{Factions.Name[(int)s.owner]}" : s.name, center, s.kind == SiteKind.Town ? Gold : s.dock.HasValue ? new Color(.62f, .86f, 1) : Paper);
            }
            if (RailsOn) foreach (var r in g.rails) { Vector2 a0 = P(World.Sites[r[0]].Pos), b0 = P(World.Sites[r[1]].Pos); int m = Mathf.Max(2, (int)((b0 - a0).magnitude / 9)); bool on = g.day >= r[2]; for (int i = 0; i <= m; i++) { var q = Vector2.Lerp(a0, b0, i / (float)m); if (q.x < 0 || q.y < 0 || q.x > T || q.y > S) continue; Box(q.x - 3, q.y - 3, 6, 6, Ink); Box(q.x - 2, q.y - 2, 4, 4, on ? i % 2 == 0 ? Paper : Ink : new Color(.6f, .6f, .6f, .8f)); } }
            foreach (var b in Boat.All) if (b.used && !b.helm) { var q = P(b.transform.position); Label(q.x - 40, q.y - 13, 80, 26, "船", center, new Color(.62f, .86f, 1)); }
            if (pick != null) foreach (int k in pick) { var s = World.Sites[k]; var q = P(s.Pos); bool on = k == pickAt; float z = on ? 17 : 13 + 2 * Mathf.Sin(Time.unscaledTime * 5); foreach (var (x, y, w, h) in new[] { (-z, -z, z * 2, 3f), (-z, z - 3, z * 2, 3f), (-z, -z, 3f, z * 2), (z - 3, -z, 3f, z * 2) }) Box(q.x + x, q.y + y, w, h, on ? new Color(.35f, 1, .35f) : Color.white); if (on || zoom < 1.5f) { Box(q.x - 60, q.y + 16, 120, 28, new Color(0, 0, 0, .75f)); Label(q.x - 100, q.y + 16, 200, 28, s.name, center, on ? new Color(.35f, 1, .35f) : Color.white); } }
            foreach (var h in g.Heroes) if ((h.roam || h.guard != null) && pick == null) { var q = P(h.guard != null ? h.guard.Pos : h.npc ? h.npc.transform.position : h.at); var k = new Color(.45f, 1, .45f); Box(q.x - 5, q.y - 5, 10, 10, Ink); Box(q.x - 4, q.y - 4, 8, 8, k); Label(q.x - 80, q.y - 30, 160, 24, $"{h.name} {h.squad.Count + 1}", center, k); }
            if (pick == null && zoom >= 1.5f)
                foreach (var n in g.party) if (n && !n.dead)
                {
                    var q = P(n.transform.position);
                    float r = n.hero != null ? 5 : 2;
                    Box(q.x - r, q.y - r, r * 2, r * 2, n.hero != null ? Gold : Color.green);
                }
            var tags = new List<Vector2>();
            foreach (var a in g.armies) if (a.n > 0 && (!realm || zoom >= 1.5f)) { var q = P(a.pos); var k = Game.AtWar(Fac.Player, a.fac) ? new Color(1, .35f, .3f) : Color.white; Box(q.x - 4, q.y - 4, 8, 8, Ink); Box(q.x - 3, q.y - 3, 6, 6, k); Label(q.x - 80, q.y - 28, 160, 24, Lang.Zh || zoom >= 1.5f ? $"{a.lord} {a.n}" : $"{a.n}", center, k); if (a.Fighting && !tags.Any(v => (v - (Vector2)q).magnitude < 60)) { tags.Add(q); Box(q.x - 28, q.y + 8, 56, 24, new Color(.6f, .3f, .05f, .9f)); Label(q.x - 28, q.y + 7, 56, 24, "交戰", center, Color.white); } }
            center.fontSize = 20;
            if (g.battle != null) { var q = P(g.battle.pos); Box(q.x - 110, q.y - 62, 220, 30, new Color(.5f, .08f, .05f, .9f)); Label(q.x - 110, q.y - 62, 220, 30, $"{g.battle.name} {g.battle.Na}:{g.battle.Nb}", center, Color.white); } if (g.feud != null) { var q = P(g.feud.pos); Box(q.x - 120, q.y - 62, 240, 30, new Color(.6f, .3f, .05f, .9f)); Label(q.x - 120, q.y - 62, 240, 30, $"{g.feud.Title} {g.feud.A}:{g.feud.B}", center, Color.white); }
            foreach (var m in Coop.Mates) { var q = P(m.at); var k = m.down ? new Color(1, .45f, .35f) : MateC; Box(q.x - 9, q.y - 9, 18, 18, Ink); Box(q.x - 6, q.y - 6, 12, 12, k); Box(q.x - 70, q.y + 11, 140, 28, new Color(0, 0, 0, .7f)); Label(q.x - 90, q.y + 10, 180, 28, m.name, center, k); }
            if (g.quest != Game.Quest.None) { var q = P(g.questPos); Box(q.x - 8, q.y - 8, 16, 16, Ink); Box(q.x - 6, q.y - 6, 12, 12, new Color(1, .85f, .1f)); }
            if (g.waypoint.HasValue) { var q = P(g.waypoint.Value); Box(q.x - 9, q.y - 9, 18, 18, Color.white); Box(q.x - 6, q.y - 6, 12, 12, g.RouteColor); }
            center.fontSize = 22; GUI.EndGroup();
            var w0 = P(me) + new Vector2(x0, y0); if (area.Contains(w0)) Arrow(w0, 30, Player.I.transform.eulerAngles.y);
            Label(x0, 20, T, 40, pick != null ? "點一座白框的城市" : Web.Phone ? "點一下標記目的地　兩指縮放　拖曳移動　藍字漁村可以上船出海" : "點一下標記目的地　滾輪縮放　拖曳移動　右鍵清除　藍字漁村可以上船出海　[I] 資料庫　[M] 關閉", center, Paper);
            if (!realm) Label(30, 70, x0 - 50, 34, "各地戰報", txt, Gold); float ny = 112; if (!realm) foreach (var s in news) { float h = txt.CalcHeight(new GUIContent(s), x0 - 60); Label(30, ny, x0 - 60, h, s, txt, Paper); ny += h + 6; }
        }
        float bx = x0 + T + 20, by = H - 514, bw = Mathf.Min(400, W - bx - 20);
        if (realm && ev.type == EventType.Repaint) RealmList(30, 74, Mathf.Min(300, x0 - 60));
        void Go(string s, Action a) { if (GUI.Button(new Rect(bx, by, bw, 46), s, btn)) a(); by += 54; }
        if (pick != null) { if (pickAt >= 0) Go(pickSay(pickAt), PickOk); if (g.rails.Count > 0) Go(RailsOn ? "隱藏鐵路" : "顯示鐵路", () => RailsOn = !RailsOn); Go("返回", pickBack); return; }
        Go("進攻、宣戰、和解、投降", () => g.DiplomacyMenu(1)); Go("前往最近的雜貨鋪", () => g.SetWaypoint(g.NearestShop())); Go("前往最近的酒館", () => g.SetWaypoint(g.NearestTavern())); Go("前往最近的村莊", () => g.SetWaypoint(g.NearestSite(SiteKind.Village))); Go("前往最近的漁村（出海）", () => g.SetWaypoint(g.NearestPort()));
        if (g.battle != null) Go("前往" + g.battle.name, () => g.SetWaypoint(g.battle.pos)); if (g.feud != null) Go("前往川軍內鬥的地方", () => g.SetWaypoint(g.feud.pos));
        if (g.waypoint.HasValue) Go("清除標記", () => g.SetWaypoint(null)); if (g.rails.Count > 0) Go(RailsOn ? "隱藏鐵路" : "顯示鐵路", () => RailsOn = !RailsOn);
    }

    /// <summary>點在據點或會戰附近時自動吸附上去。</summary>
    public static void ClickMap(Vector2 at, float snap)
    {
        var g = Game.I; float d = snap; var to = new Vector3(at.x, 0, at.y); if (I.pick != null) { int hit = -1; d *= Web.Phone ? 3.4f : 2.2f; foreach (int k in I.pick) { float q = Vector2.Distance(World.Sites[k].c, at); if (q < d) { d = q; hit = k; } } if (hit >= 0) { I.pickAt = hit; Sfx.Play("step", Player.I.transform.position); } return; }
        foreach (var s in World.Sites) { float q = Vector2.Distance(s.c, at); if (q < d) { d = q; to = s.Pos + Vector3.right * 4; } }
        if (g.battle != null && Vector2.Distance(new Vector2(g.battle.pos.x, g.battle.pos.z), at) < d) to = g.battle.pos;
        g.SetWaypoint(to);
    }
    public static float ListRoom;      // 測試用：選項區看得到的高度
    static float Row(string t) => t.Contains("\n") ? 80 : 52;      // 兩行的選項要高一點
    public static void SetFooter(string value) { if (page2 == null) I.footer = value; }
    void Dialog()
    {
        float w = 900, bodyH = txt.CalcHeight(new GUIContent(body), w - 100), lead = 0; if (bodyH > H * .45f) { lead = bodyH + 14; bodyH = 0; }      // 說明太長：放進捲動區，選項才不會被擠出畫面
        var tail = footer;
        float tailHeight = string.IsNullOrEmpty(tail) ? 0 : txt.CalcHeight(new GUIContent(Lang.Show(tail)), w - 130) + 24;
        float rows = tailHeight + lead + opts.Sum(q => Row(q.t)) + (kind == null ? 0 : kind.Distinct().Count() * 40), list = Mathf.Min(rows, Web.Phone ? 470 : 600), h = Mathf.Min(140 + bodyH + list + 30, H - 40), x = W / 2 - w / 2, y = Mathf.Max(20, H / 2 - h / 2);
        Box(0, 0, W, H, new Color(0, 0, 0, .35f)); Box(x, y, w, h, Ink); Box(x, y, 6, h, Red);
        Label(x + 48, y + 24, w - 90, 62, title, big, Gold); if (lead == 0) Label(x + 50, y + 104, w - 100, bodyH + 8, body, txt, Paper);
        if (Game.I.title && title == "民國亂世" && Web.HasSupport) { var r = new Rect(x + w - 338, y + 28, 300, 62); Box(r.x, r.y, r.width, r.height, new Color(.95f, .71f, .2f)); if (give == null) { give = new GUIStyle(txt) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 25 }; foreach (var q in new[] { give.normal, give.hover, give.active, give.focused }) q.textColor = new Color(.14f, .09f, .02f); } var gc = new UnityEngine.GUIContent(Lang.Show("贊助 AI token 費")); give.fontSize = 25; float gw = give.CalcSize(gc).x; if (gw > 280) give.fontSize = (int)(25 * 280 / gw); if (GUI.Button(r, gc, give)) Web.Support(); }
        float ly = y + 122 + bodyH; var o = opts;
        scroll = GUI.BeginScrollView(new Rect(x + 40, ly, w - 80, h - (ly - y) - 20), scroll, new Rect(0, 0, w - 110, rows)); float at = lead; ListRoom = h - (ly - y) - 20; if (lead > 0) Label(10, 0, w - 130, lead, body, txt, Paper);
        for (int i = 0; i < o.Length; i++)
        {
            int kd = kind != null && i < kind.Length ? kind[i] : -1; var kc = kd == 0 ? new Color(.45f, .9f, .5f) : kd == 1 ? new Color(1, .45f, .35f) : new Color(.75f, .7f, .6f); if (kd >= 0 && (i == 0 || kind[i - 1] != kd)) { Box(2, at + 8, 20, 20, kc); Label(32, at + 2, 400, 32, new[] { "賺錢", "花錢", "其他" }[kd], txt, kc); at += 40; }
            var c = new UnityEngine.GUIContent($"{i + 1}　" + Lang.Show(o[i].t)); btn.wordWrap = false; float need = btn.CalcSize(c).x; if (need > w - 112) btn.fontSize = Mathf.Max(13, (int)(22 * (w - 112) / need));      // 太長的一行縮小字，不要換行被切掉
            bool hit = GUI.Button(new Rect(0, at, w - 112, Row(o[i].t) - 6), c, btn); if (kd >= 0) Box(0, at, 6, Row(o[i].t) - 6, kc); at += Row(o[i].t); btn.fontSize = 22; btn.wordWrap = true; if (hit) { Choose(i); break; }
        }
        if (tailHeight > 0) Label(10, at + 10, w - 130, tailHeight, tail, txt, Paper);
        GUI.EndScrollView();
    }
}
