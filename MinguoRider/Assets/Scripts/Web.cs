using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using E = UnityEngine.Input;

/// <summary>網頁版：瀏覽器與手機跑不動高畫質版，所以換成輕量的光影、較短的視野、較少的士兵。
/// 在電腦上用 -web 或 -web -phone 啟動 Windows 版也能看到同樣的畫面，方便測試。</summary>
public static class Web
{
    public static readonly bool On, Phone, App;      // App：裝在 Android 手機上的版本，畫面和操作跟手機網頁版一樣
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern int MinguoPhone();
    [DllImport("__Internal")] static extern int MinguoLocked(); [DllImport("__Internal")] static extern int MinguoZone();
    /// <summary>和世界標準時間差多少；瀏覽器裡的 .NET 不知道時區，要問網頁。</summary>
    public static TimeSpan Zone => TimeSpan.FromMinutes(MinguoZone());
    [DllImport("__Internal")] static extern void MinguoReady();
    [DllImport("__Internal")] static extern string MinguoAsk(string title, string now);
    public static bool Locked => MinguoLocked() != 0; public static void Ready() => MinguoReady();
    public static string Ask(string title, string now) => MinguoAsk(title, now);
    [DllImport("__Internal")] static extern void MinguoPixels(float millions); [DllImport("__Internal")] static extern string MinguoLang(); /// <summary>瀏覽器的語言；網址寫了 ?lang= 就是「!en」這種樣子。</summary>
    public static string Wish => MinguoLang(); [DllImport("__Internal")] static extern void MinguoSetLang(string id); public static void Tell(string lang) => MinguoSetLang(lang);
    [DllImport("__Internal")] static extern int MinguoSupport(int open); [DllImport("__Internal")] static extern void MinguoDownload(); [DllImport("__Internal")] static extern void MinguoBuzz(int ms); public static void Buzz(int ms) { if (Phone) MinguoBuzz(ms); }
    /// <summary>網頁有設定收款網址時才會出現贊助選項；電腦版不放，因為 Steam 不允許外部收款。</summary>
    public static bool HasSupport => MinguoSupport(0) != 0; public static void Support() => MinguoSupport(1); public static void Download() => MinguoDownload(); [DllImport("__Internal")] static extern int MinguoPortal(); [DllImport("__Internal")] static extern void MinguoBreak(string at);
    /// <summary>放在遊戲平台（Y8）上的版本：不能有外部連結，廣告由平台提供。</summary>
    public static bool Portal => MinguoPortal() != 0; /// <summary>玩家按了按鈕、不在戰鬥中的空檔；平台版在這裡放廣告，其他版本什麼都不做。</summary>
    public static void Break(string at) { if (Portal) MinguoBreak(at); }
    [DllImport("__Internal")] static extern string MinguoTest(); static string[] args; public static string[] Args { get { if (args == null) { string t = MinguoTest(); args = t == "" ? new string[0] : new[] { "-autotest", "-part", t }; } return args; } }      // 只有在本機網址才會收到測試參數
#else
#if UNITY_ANDROID && !UNITY_EDITOR
    static string[] args; /// <summary>只有開發用的版本才收得到測試參數。</summary>
    public static string[] Args { get { if (args == null) { string t = null; if (Debug.isDebugBuild) try { using (var c = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) using (var a = c.GetStatic<AndroidJavaObject>("currentActivity")) using (var i = a.Call<AndroidJavaObject>("getIntent")) t = i.Call<string>("getStringExtra", "part"); } catch (Exception) { } args = string.IsNullOrEmpty(t) ? new string[0] : new[] { "-autotest", "-part", t }; } return args; } }
    static AndroidJavaObject shaker; public static void Buzz(int ms) { try { if (shaker == null) using (var c = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) using (var a = c.GetStatic<AndroidJavaObject>("currentActivity")) shaker = a.Call<AndroidJavaObject>("getSystemService", "vibrator"); shaker?.Call("vibrate", (long)ms); } catch (Exception) { } }
#else
    public static void Buzz(int ms) { } public static string[] Args => Environment.GetCommandLineArgs();
#endif
    public static TimeSpan Zone => TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow); public static bool Locked => true; public static void Ready() { } public static string Ask(string title, string now) => now;
    public static string Wish => ""; public static void Tell(string lang) { } public static bool HasSupport => false; public static void Support() { } public static void Download() { } public static bool Portal => false; public static void Break(string at) { }
#endif
    static Web()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        On = true; Phone = MinguoPhone() != 0;
#elif UNITY_ANDROID && !UNITY_EDITOR
        On = Phone = App = true;
#else
        On = Args.Contains("-web"); Phone = On && Args.Contains("-phone"); App = Phone && Args.Contains("-app");
#endif
    }

    /// <summary>看得多遠。</summary>
    public static float Far => Phone ? 230 : Level == 0 ? 400 : Level == 1 ? 320 : 240;
    /// <summary>電腦瀏覽器的畫質：0 精細、1 標準、2 流暢。自動從精細開始，低於 45 FPS 逐步降低光影，再降解析度。</summary>
    public static int Level { get; private set; } static int wish = -1; static float span, idle; static int frames; static bool lean;
    public static string LevelName => wish < 0 ? "自動" : new[] { "精細", "標準", "流暢" }[wish];
    public static void NextLevel() { wish = wish == 2 ? -1 : wish + 1; Level = wish < 0 ? 0 : wish; lean = false; PlayerPrefs.SetInt("webq", wish); PlayerPrefs.Save(); idle = 0; Apply(); }
    /// <summary>測試用：直接指定畫質與畫面像素（百萬）。</summary>
    public static void Force(int k) { Level = k; if (On) Apply(); }
    public static void Pixels(float m)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        MinguoPixels(m);
#endif
    }
    static void Apply()
    {
        var cam = Camera.main; if (cam) { cam.farClipPlane = Far + 20; cam.allowMSAA = Level == 0; } int k = Level; QualitySettings.antiAliasing = k == 0 ? 2 : 0; QualitySettings.shadowDistance = k == 0 ? 65 : 28; QualitySettings.shadowCascades = k == 0 ? 2 : 0; QualitySettings.shadowResolution = ShadowResolution.Medium; QualitySettings.shadows = k == 2 ? ShadowQuality.Disable : k == 1 ? ShadowQuality.HardOnly : ShadowQuality.All;      // 光影最吃效能（量過：關掉省兩成多），所以標準只算身邊的，流暢改成腳下一圈影子
        QualitySettings.lodBias = k == 0 ? .8f : k == 1 ? .65f : .5f; foreach (var s in own2) if (s) s.maximumLOD = Fancy ? 600 : 200;
        Pixels(k == 0 ? 2.1f : lean ? .8f : 1.3f);
    }
    /// <summary>每五秒看一次平均張數；剛進遊戲、開著選單時不算。</summary>
    public static void Watch(bool play) { if (!On || Phone || wish >= 0 || lean) return; if (!play) { idle = 0; return; } if ((idle += Time.unscaledDeltaTime) < 6) { span = 0; frames = 0; return; } span += Time.unscaledDeltaTime; frames++; if (span < 5) return; float fps = frames / span; span = 0; frames = 0; if (fps < 45) { if (Level < 2) Level++; else lean = true; Apply(); } }
    public static int Pick(int pc, int web, int phone) => Phone ? phone : On ? web : pc;
    /// <summary>手機上字太小，選單與狀態列放大。</summary>
    public static float Big => Phone ? 1.4f : 1;

    /// <summary>瀏覽器的介面是在線性空間混色，顏色會偏白、半透明會偏淡；先換算成看起來一樣的值。</summary>
    public static Color Gui(Color c)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        float dark = 1 - Mathf.Clamp01(c.grayscale * 2.5f); var l = c.linear; l.a = Mathf.Lerp(c.a, 1 - Mathf.Pow(1 - Mathf.Clamp01(c.a), 2.2f), dark); return l;
#else
        return c;
#endif
    }

    static readonly List<Shader> own2 = new List<Shader>(); /// <summary>電腦瀏覽器的精細和標準用 PBR 打光，手機和「流暢」用便宜的。</summary>
    static bool Fancy => !Phone && Level < 2; /// <summary>測試用：暫時換成便宜的打光。</summary>
    public static void Cheap(bool on) { foreach (var s in own2) if (s) s.maximumLOD = !on && Fancy ? 600 : 200; }
    /// <summary>有網頁專用的就用網頁專用的。</summary>
    public static Shader Shader(string n) { var s = On ? Resources.Load<Shader>("Shaders/Web/" + n) : null; if (s && !own2.Contains(s)) { own2.Add(s); s.maximumLOD = Fancy ? 600 : 200; } return s ? s : Resources.Load<Shader>("Shaders/" + n); }

    public static void View(Camera cam)
    {
        cam.renderingPath = RenderingPath.Forward; cam.farClipPlane = Far + 20; cam.allowMSAA = !Phone; cam.allowHDR = true; cam.gameObject.AddComponent<Grade>();
        QualitySettings.pixelLightCount = 0; QualitySettings.shadowDistance = Phone ? 26 : 65; QualitySettings.shadowCascades = Phone ? 0 : 2; QualitySettings.shadowProjection = ShadowProjection.StableFit; QualitySettings.shadowResolution = Phone ? ShadowResolution.Low : ShadowResolution.Medium; QualitySettings.shadows = Phone ? ShadowQuality.HardOnly : ShadowQuality.All;
        QualitySettings.antiAliasing = Phone ? 0 : 2; QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable; QualitySettings.lodBias = Phone ? .45f : .8f; QualitySettings.softParticles = false; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; if (App) Fit(); if (!Phone) { wish = AutoTest.Running ? -1 : Mathf.Clamp(PlayerPrefs.GetInt("webq", -1), -1, 2); Level = wish < 0 ? 0 : wish; Apply(); cam.gameObject.AddComponent<Feet>(); }
    }

    /// <summary>手機螢幕的像素很多，全畫會又燙又慢；短邊最多畫 720，和手機網頁版一樣。</summary>
    static void Fit()
    {
        Screen.sleepTimeout = SleepTimeout.NeverSleep; if (AutoTest.Running) return; Application.targetFrameRate = 60;
#if UNITY_ANDROID && !UNITY_EDITOR
        int a = Display.main.systemWidth, b = Display.main.systemHeight, w = Mathf.Max(a, b), h = Mathf.Min(a, b); if (h > 720) Screen.SetResolution(Mathf.RoundToInt(w * 720f / h), 720, true);
#endif
    }

    static readonly Dictionary<string, Font> own = new Dictionary<string, Font>(); static Font Own(string n) => own.TryGetValue(n, out var f) && f ? f : own[n] = Resources.Load<Font>("Web/" + n);
    /// <summary>旗子和徽章上的字永遠用中文字型。</summary>
    public static Font Flag(int size, params string[] os) => On ? Own("Serif") : UnityEngine.Font.CreateDynamicFontFromOSFont(os, size);
    /// <summary>瀏覽器裡沒有系統中文字型，用自己帶的 Noto（tools/make_font.ps1 抽出來的）。</summary>
    public static Font Font(bool title, int size, params string[] os)
    {
        if (On) return Own(Lang.File(title));
        return UnityEngine.Font.CreateDynamicFontFromOSFont(Lang.Os(title, os), size);
    }
}

/// <summary>網頁沒有多執行緒，改成一個一個做；電腦版照舊。</summary>
public static class Parallel
{
    public static void For(int a, int b, Action<int> f)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        for (int i = a; i < b; i++) f(i);
#else
        System.Threading.Tasks.Parallel.For(a, b, f);
#endif
    }
}

/// <summary>擋在 UnityEngine.Input 前面：把手機上的虛擬按鈕混進來，其他程式完全不用改。</summary>
public static class Input
{
    static readonly HashSet<KeyCode> hold = new HashSet<KeyCode>(), down = new HashSet<KeyCode>(), next = new HashSet<KeyCode>();
    public static Vector2 Move, Look;
    public static void Tap(KeyCode k) => next.Add(k);
    public static void Hold(KeyCode k, bool on) { if (on) { if (hold.Add(k)) next.Add(k); } else hold.Remove(k); }
    public static void Step() { down.Clear(); foreach (var k in next) down.Add(k); next.Clear(); Look = Vector2.zero; }
    public static void Release() { hold.Clear(); Move = Vector2.zero; }

    /// <summary>測試用：假裝鍵盤滑鼠上這些鍵被按著、剛按下。</summary>
    public static readonly HashSet<KeyCode> FakeHeld = new HashSet<KeyCode>(), FakeDown = new HashSet<KeyCode>(); public static float FakeWheel;
    static bool Phys(KeyCode k) => FakeHeld.Contains(k) || E.GetKey(k); static bool PhysDown(KeyCode k) => FakeDown.Contains(k) || E.GetKeyDown(k);
    /// <summary>不理會自訂按鍵，直接看這個鍵；選單的數字鍵、指揮盤的 F1 到 F9 用這個。</summary>
    public static bool RawDown(KeyCode k) => down.Contains(k) || PhysDown(k);
    public static bool GetKey(KeyCode k) => hold.Contains(k) || Phys(Keys.At(k));
    public static bool GetKeyDown(KeyCode k) => down.Contains(k) || PhysDown(Keys.At(k));
    static KeyCode Mb(int i) => KeyCode.Mouse0 + i;
    public static bool GetMouseButton(int i) => hold.Contains(Mb(i)) || !Web.Phone && Phys(Keys.At(Mb(i)));      // 手機上碰螢幕也會被當成滑鼠左鍵，不能算
    public static bool GetMouseButtonDown(int i) => down.Contains(Mb(i)) || !Web.Phone && PhysDown(Keys.At(Mb(i)));
    static float Pair(KeyCode a, KeyCode b, KeyCode a2, KeyCode b2) { bool On(KeyCode k, KeyCode arrow) => Phys(Keys.At(k)) || Phys(arrow) && !Keys.Taken(arrow); return (On(a, a2) ? 1 : 0) - (On(b, b2) ? 1 : 0); }
    public static float GetAxisRaw(string n)
    {
        if (n == "Mouse X") return Web.Phone ? Look.x : E.GetAxisRaw(n); if (n == "Mouse Y") return Web.Phone ? Look.y : E.GetAxisRaw(n);
        if (n == "Horizontal") return Move.x != 0 ? Move.x : Pair(KeyCode.D, KeyCode.A, KeyCode.RightArrow, KeyCode.LeftArrow); if (n == "Vertical") return Move.y != 0 ? Move.y : Pair(KeyCode.W, KeyCode.S, KeyCode.UpArrow, KeyCode.DownArrow); return E.GetAxisRaw(n);
    }
    public static Vector2 mouseScrollDelta => FakeWheel != 0 ? new Vector2(0, FakeWheel) : E.mouseScrollDelta;
    public static string compositionString => E.compositionString;
    public static IMECompositionMode imeCompositionMode { get => E.imeCompositionMode; set => E.imeCompositionMode = value; }
}

/// <summary>手機的觸控操作：左邊搖桿，右邊滑動轉視角，加上按鈕。畫面高度當作 600。</summary>
[DefaultExecutionOrder(-500)]
public class Pad : MonoBehaviour
{
    public static Pad I; const float Stick = 62; float VH = 600;
    class Btn { public float x, y, r; public string s; public KeyCode key; public bool hold, on, draw = true, wide; public Color c = new Color(.1f, .085f, .07f, .62f); }
    readonly List<Btn> now = new List<Btn>(); class Finger { public int id; public Btn b; public bool stick, look, map; public float at; public Vector2 from, last; }
    readonly List<Finger> fingers = new List<Finger>(); int turn; bool scope; float u, vw, x0, x1; GUIStyle st; Texture2D disc, ring; float pinch, wasLocked, dragY; int dragId = -1; bool modalWas;
    static readonly bool Mouse = Web.Phone && !E.touchSupported;      // 在電腦上測試手機版時用滑鼠當手指

    void Awake() => I = this;

    /// <summary>測試用：假裝手指按在這裡。</summary>
    public static Vector2? FakeTouch; bool fakeOn; Vector2 fakeAt; public Vector2 TestHome => Home; public void TestScope(bool on) => scope = on;
    struct T { public int id; public Vector2 p; public TouchPhase ph; }
    List<T> Touches()
    {
        if (FakeTouch.HasValue || fakeOn) { var q = FakeTouch ?? fakeAt; var ph = !fakeOn ? TouchPhase.Began : FakeTouch.HasValue ? TouchPhase.Moved : TouchPhase.Ended; fakeOn = FakeTouch.HasValue; fakeAt = q; return new List<T> { new T { id = 77, p = new Vector2(q.x * u, Screen.height - q.y * u), ph = ph } }; }
        var l = new List<T>(); for (int i = 0; i < E.touchCount; i++) { var t = E.GetTouch(i); l.Add(new T { id = t.fingerId, p = t.position, ph = t.phase }); }
        if (l.Count == 0 && Mouse && (E.GetMouseButton(0) || E.GetMouseButtonUp(0))) l.Add(new T { id = 99, p = E.mousePosition, ph = E.GetMouseButtonDown(0) ? TouchPhase.Began : E.GetMouseButtonUp(0) ? TouchPhase.Ended : TouchPhase.Moved }); return l;
    }
    /// <summary>移動鍵固定時的位置；不固定時是還沒按下時畫的提示圈。</summary>
    Vector2 Home => Fix ? new Vector2(x0 + new[] { 104, 140, 190 }[Opt.At(Opt.StickAt)], VH - new[] { 112, 130, 150 }[Opt.At(Opt.StickAt)]) : new Vector2(x0 + 130, VH - 130); static bool Fix => Opt.At(Opt.Stick) == 1;
    Vector2 V(Vector2 px) => new Vector2(px.x / u, (Screen.height - px.y) / u);

    void Update()
    {
        Input.Step(); var p = Player.I; var g = Game.I; if (!p || !g) return;
        if (!Web.Phone)      // 電腦瀏覽器：按 Esc 會先放開滑鼠，遊戲收不到那個按鍵，所以改成看到滑鼠被放開就打開選單
        {
            Web.Watch(!HUD.Modal && !g.title && Application.isFocused); bool lk = Web.Locked; if (lk) wasLocked = Time.unscaledTime; else if (wasLocked > 0 && !HUD.Modal && !HUD.Live && !g.title && !g.over && !p.dead && Application.isFocused) { wasLocked = 0; g.PauseMenu(); } else if (HUD.Modal) wasLocked = 0; return;
        }
        u = HUD.Scale * 1.8f; VH = Screen.height / u; vw = Screen.width / u; var sa = Screen.safeArea; x0 = sa.xMin / u; x1 = vw - (Screen.width - sa.xMax) / u; bool modal = HUD.Modal;
        if (modal != modalWas) { modalWas = modal; foreach (var f in fingers) if (f.b != null && f.b.hold) Input.Hold(f.b.key, false); fingers.Clear(); Input.Release(); scope = false; dragId = -1; }
        Layout(p, g, modal); var ts = Touches();
        if (modal) { Panels(ts); }
        foreach (var t in ts)
        {
            var q = V(t.p); var f = fingers.Find(k => k.id == t.id);
            if (t.ph == TouchPhase.Began)
            {
                if (f != null) fingers.Remove(f); Btn hit = null; float best = 1e9f; foreach (var b in now) { float d = b.wide ? Mathf.Abs(q.y - b.y) < 26 && Mathf.Abs(q.x - b.x) < b.r ? 1 : 1e9f : (new Vector2(b.x, b.y) - q).magnitude - b.r; if (d < (b.wide ? 2 : 9) && d < best) { best = d; hit = b; } }
                f = new Finger { id = t.id, b = hit, from = q, last = q }; if (hit != null) Press(hit); else if (!modal) { f.map = !p.dead && !g.over && !g.title && !HUD.Live && HUD.OnMini(q * 1.8f); f.at = Time.unscaledTime; if (!p.dead && !f.map && (Fix ? (q - Home).magnitude < Stick * 2 : q.x < vw * .42f && q.y > VH * .36f)) { f.stick = true; if (Fix) f.from = Home; } else f.look = true; } fingers.Add(f);
            }
            else if (f != null)
            {
                var d = q - f.last; f.last = q; if (!modal && (f.look || f.b != null && (f.b.key == KeyCode.Mouse0 || f.b.key == KeyCode.Q))) Input.Look += new Vector2(d.x, -d.y) / VH * (p.Aiming ? 60 : 80);
                if (f.stick) { var o = q - f.from; if (!Fix && o.magnitude > Stick * 1.5f) f.from = q - o.normalized * Stick * 1.5f; o = Vector2.ClampMagnitude(o / Stick, 1.5f); Input.Move = o.magnitude < .22f ? Vector2.zero : new Vector2(Mathf.Clamp(o.x, -1, 1), -Mathf.Clamp(o.y, -1, 1)); Input.Hold(KeyCode.LeftShift, o.magnitude > 1.15f && o.y < .5f); }
                if (t.ph == TouchPhase.Ended || t.ph == TouchPhase.Canceled) { Up(f); fingers.Remove(f); if (f.map && !modal && t.ph == TouchPhase.Ended && Time.unscaledTime - f.at < .5f && (q - f.from).magnitude < 14) { HUD.OpenMap(); break; } }
            }
        }
        for (int i = fingers.Count - 1; i >= 0; i--) if (!ts.Any(t => t.id == fingers[i].id)) { Up(fingers[i]); fingers.RemoveAt(i); }
        if (!modal) { bool gun = p.w != null && p.w.ranged && !p.Driving; if (!gun) { if (scope) { scope = false; Input.Hold(KeyCode.Mouse1, false); } } else Input.Hold(KeyCode.Mouse1, scope); }
    }

    void Press(Btn b)
    {
        if (b.s == "瞄") { scope = !scope; return; }
        if (b.hold) Input.Hold(b.key, true); else Input.Tap(b.key);
    }
    void Up(Finger f) { if (f.b != null && f.b.hold) Input.Hold(f.b.key, false); if (f.stick) { Input.Move = Vector2.zero; Input.Hold(KeyCode.LeftShift, false); } }

    /// <summary>面板開著時：單指在清單上拖曳捲動，兩指縮放。</summary>
    void Panels(List<T> ts)
    {
        if (ts.Count >= 2) { float d = (ts[0].p - ts[1].p).magnitude; if (pinch > 0 && d > 0) HUD.Pinch(d / pinch, V((ts[0].p + ts[1].p) / 2)); pinch = d; dragId = -1; GUIUtility.hotControl = 0; return; } pinch = 0; if (ts.Count == 0) { dragId = -1; return; }
        var t = ts[0]; if (dragId != t.id) { dragId = t.id; dragY = t.p.y; return; } float dy = (t.p.y - dragY) / Screen.height; if (Mathf.Abs(dy) > .012f || HUD.Dragging) { dragY = t.p.y; HUD.DragList(dy); }
    }

    void Add(float x, float y, float r, string s, KeyCode k, bool hold = false, bool on = false, bool draw = true) => now.Add(new Btn { x = x, y = y, r = r, s = s, key = k, hold = hold, on = on, draw = draw });

    void Layout(Player p, Game g, bool modal)
    {
        now.Clear(); float R = x1; if (g.over) return;
        if (modal) { if (!g.title || HUD.WardOpen || HUD.back != null && HUD.LastTitle != "民國亂世") Add(R - 40, 42, 28, "×", KeyCode.Escape); return; }
        if (g.title) return;
        if (p.dead && Coop.Guest) { if (Coop.Sitting) Add(R - 90, VH - 90, 46, "換人", KeyCode.Mouse0); return; }
        if (p.dead)
        {
            if (g.Waiting) { Add(R - 90, VH - 90, 46, "換人", KeyCode.Mouse0); Add(R - 200, VH - 70, 40, "加快", KeyCode.LeftShift, true); } if (!g.Carried) Add(R - 300, VH - 70, 40, "不等", KeyCode.Space); return;
        }
        // 右上：選單列
        var m = new[] { ("選單", KeyCode.Escape), ("地圖", KeyCode.M), ("庫存", KeyCode.E), ("部隊", KeyCode.P), ("資料", KeyCode.I), ("指揮", KeyCode.F1), ("領地", KeyCode.L) };
        if (!HUD.Live) for (int i = 0; i < m.Length; i++) if (i < 6 || g.Lord) Add(R - 38 - i * 58, 152, 25, m[i].Item1, m[i].Item2);
        if (HUD.Live)
        {
            float k = 1 / 1.8f, cx = vw / 2, cy = VH - 270 * k; for (int i = 0; i < HUD.LiveKey.Length; i++) { float a = i * 360f / HUD.LiveKey.Length * Mathf.Deg2Rad; Add(cx + Mathf.Sin(a) * HUD.RingR * k, cy - Mathf.Cos(a) * HUD.RingR * k, 26, "", HUD.LiveKey[i], false, false, false); }
            for (int i = 0; i < 3; i++) Add(vw / 2 + (i - 1) * 152 * k, 220 * k, 40, "", KeyCode.Alpha1 + i, false, false, false); Add(vw / 2 + 150, 122, 27, "全軍", KeyCode.Alpha4); Add(vw / 2 + 212, 122, 27, "隊形", KeyCode.V); Add(R - 40, 42, 28, "×", KeyCode.Escape); return;
        }
        if (p.prompt != null) { bool rob = p.prompt.Contains("[G]"), can = rob || p.prompt.Contains("[F]"); if (rob && p.prompt.Contains("[U]")) { now.Add(new Btn { x = vw / 2 - 96, y = VH - 118, r = 88, s = "搶劫", key = KeyCode.G, wide = true, c = new Color(.42f, .14f, .09f, .85f) }); now.Add(new Btn { x = vw / 2 + 96, y = VH - 118, r = 88, s = "偷竊", key = KeyCode.U, wide = true, c = new Color(.16f, .24f, .34f, .85f) }); } else if (can && p.alt != null)
            {
                float Half(string s) => Mathf.Max(66, Lang.T(Clean(s)).Length * (Lang.Zh ? 11 : 6) + 22); float a = Half(p.prompt), b = Half(p.alt), x0 = vw / 2 - a - b - 6;
                now.Add(new Btn { x = x0 + a, y = VH - 118, r = a, s = Clean(p.prompt), key = KeyCode.F, wide = true, c = new Color(.42f, .14f, .09f, .85f) }); now.Add(new Btn { x = x0 + a * 2 + 12 + b, y = VH - 118, r = b, s = Clean(p.alt), key = KeyCode.J, wide = true, c = new Color(.16f, .24f, .34f, .85f) });
            }
            else if (can) now.Add(new Btn { x = vw / 2, y = VH - 118, r = Mathf.Max(80, Lang.T(Clean(p.prompt)).Length * (Lang.Zh ? 11 : 6) + 26), s = Clean(p.prompt), key = rob ? KeyCode.G : KeyCode.F, wide = true, c = new Color(.42f, .14f, .09f, .85f) }); }
        if (HUD.AlarmOn) now.Add(new Btn { x = vw / 2, y = 202, r = 78, s = "標出位置", key = KeyCode.Y, wide = true, c = new Color(.5f, .1f, .06f, .9f) });
        if (g.OnDuty) {
            Add(R-90,VH-100,43,"視角",KeyCode.Space);
            if(g.post==1)Add(R-190,VH-90,46,"主砲",KeyCode.Mouse0);
            return;
        }
        if (p.boat) { Add(R - 90, VH - 100, 48, "張帆", KeyCode.LeftShift, true); return; }
        if (p.car) { Add(R - 90, VH - 100, 48, "煞車", KeyCode.Space, true); Add(R - 200, VH - 70, 38, p.car.tank ? "開砲" : "喇叭", p.car.tank ? KeyCode.Mouse0 : KeyCode.H, p.car.tank); if (p.car.tank) Add(R - 200, VH - 165, 36, "機槍", KeyCode.Mouse1, true); return; }
        bool gun = p.w != null && p.w.ranged;
        Add(R - 92, VH - 104, 56, gun ? "開火" : "攻擊", KeyCode.Mouse0, true); if (gun) { Add(R - 208, VH - 66, 40, "瞄", KeyCode.Mouse1, false, scope); Add(R - 196, VH - 162, 33, "換彈", KeyCode.R); } else Add(R - 208, VH - 72, 42, "格擋", KeyCode.Mouse1, true);
        Add(R - 74, VH - 212, 34, p.horse ? "跳欄" : "跳", KeyCode.Space); if (!p.horse) Add(R - 74, VH - 282, 27, "蹲", KeyCode.C, false, p.low); Add(R - 300, VH - 56, 32, "投彈", KeyCode.Q, true); Add(R - 300, VH - 126, 22, "換", KeyCode.Z); Add(R - 376, VH - 52, 28, "藥", KeyCode.T);
        if (p.horse) Add(R - 156, VH - 226, 32, "疾馳", KeyCode.LeftShift, true); else Add(R - 156, VH - 226, 25, "哨", KeyCode.J); if (!p.horse && g.auto != null) Add(R - 216, VH - 226, 25, "車", KeyCode.K);
        for (int i = 0; i < 4; i++) if (p.slots[i] != null) Add(R - 38 - (3 - i) * 58, 212, 25, new[] { "刀", "槍", "步槍", "短槍" }[i], KeyCode.Alpha1 + i, false, p.slot == i);
        if (g.autoLoot) Add(R - 38 - 4 * 58, 212, 25, "拾取", KeyCode.N, false, g.autoOn);
    }
    public static string Clean(string s) => s.Replace("[F] ", "").Replace("[G] ", "").Replace("[F]", "").Replace("[G]", "");

    static Texture2D Round(bool ring) { const int n = 128; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var q = new Color[n * n]; for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { float d = n / 2f - new Vector2(i - n / 2f + .5f, j - n / 2f + .5f).magnitude; q[j * n + i] = new Color(1, 1, 1, ring ? Mathf.Clamp01(d) * Mathf.Clamp01(5 - d) : Mathf.Clamp01(d)); } t.SetPixels(q); t.Apply(); return t; }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return; var g = Game.I; if (!g || !Player.I) return; GUI.depth = -10;
        if (st == null || turn != Lang.Turn) { turn = Lang.Turn; st = new GUIStyle(GUI.skin.label) { font = Web.Font(false, 18), alignment = TextAnchor.MiddleCenter, wordWrap = false }; disc = Round(false); ring = Round(true); }
        if (!Web.Phone)
        {
            if (!Web.Locked && !HUD.Modal && !g.title && !g.over) { float s = HUD.Scale * 1.8f; GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1)); st.fontSize = 20; float w = Screen.width / s; GUI.color = Web.Gui(new Color(.1f, .08f, .06f, .8f)); GUI.DrawTexture(new Rect(w / 2 - 150, 330, 300, 44), Texture2D.whiteTexture); GUI.color = Color.white; GUI.Label(new Rect(w / 2 - 150, 330, 300, 44), "點一下畫面開始操作", st); } return;
        }
        if (u <= 0) return; GUI.matrix = Matrix4x4.Scale(new Vector3(u, u, 1));
        foreach (var f in fingers) if (f.stick) { Round(f.from, Stick * 1.3f, new Color(1, 1, 1, .16f), disc); Round(f.from, Stick * 1.3f, new Color(1, 1, 1, .5f), ring); Round(f.from + Vector2.ClampMagnitude(f.last - f.from, Stick * 1.2f), 26, new Color(1, .96f, .87f, .7f), disc); }
        if (now.Any(b => b.key == KeyCode.Space && !Player.I.dead) && !fingers.Any(f => f.stick) && !HUD.Modal && !HUD.Live) { var o = Home; Round(o, Stick * (Fix ? 1.3f : 1.1f), new Color(1, 1, 1, .10f), disc); Round(o, Stick * (Fix ? 1.3f : 1.1f), new Color(1, 1, 1, .35f), ring); st.fontSize = 14; st.normal.textColor = new Color(1, 1, 1, .5f); GUI.Label(new Rect(o.x - 60, o.y - 12, 120, 24), "移動", st); }
        foreach (var b in now)
        {
            if (!b.draw) continue; bool hot = b.on || fingers.Any(f => f.b != null && f.b.key == b.key); st.normal.textColor = new Color(1, .96f, .87f, .95f);
            if (b.wide) { GUI.color = Web.Gui(b.c); GUI.DrawTexture(new Rect(b.x - b.r, b.y - 24, b.r * 2, 48), Texture2D.whiteTexture); GUI.color = Color.white; st.fontSize = 20; GUI.Label(new Rect(b.x - b.r, b.y - 24, b.r * 2, 48), b.s, st); continue; }
            Round(new Vector2(b.x, b.y), b.r, hot ? new Color(.62f, .3f, .12f, .8f) : b.c, disc); Round(new Vector2(b.x, b.y), b.r, new Color(1, .9f, .7f, .55f), ring); st.fontSize = b.s.Length > 1 ? Mathf.RoundToInt(Mathf.Clamp(b.r * .5f, 14, 22)) : Mathf.RoundToInt(Mathf.Clamp(b.r * .72f, 17, 26)); GUI.Label(new Rect(b.x - 60, b.y - 20, 120, 40), b.s, st);
        }
    }
    void Round(Vector2 c, float r, Color k, Texture t) { GUI.color = Web.Gui(k); GUI.DrawTexture(new Rect(c.x - r, c.y - r, r * 2, r * 2), t); GUI.color = Color.white; }
}

public partial class HUD
{
    /// <summary>手機指揮盤放大一點才按得到。</summary>
    public const float RingBig = 1.35f; static float listDrag; public static bool Dragging => Mathf.Abs(listDrag) > .02f; float panZoom = 1; Vector2 panAt;

    public static void DragList(float dy)
    {
        if (!I) return; if (I.opts != null) { listDrag += dy; I.scroll.y = Mathf.Max(0, I.scroll.y + dy * 1080 / Web.Big); GUIUtility.hotControl = 0; }
        else if (I.troops) { listDrag += dy; if (Dragging) { I.scA.y = Mathf.Max(0, I.scA.y + dy * 1080); I.scB.y = Mathf.Max(0, I.scB.y + dy * 1080); GUIUtility.hotControl = 0; } }
    }
    /// <summary>兩指縮放：地圖改比例，其他面板整個放大，手指中間的地方不動。</summary>
    public static void Pinch(float k, Vector2 mid)
    {
        if (!I) return; I.drag = false; if (I.map) { I.zoom = Mathf.Clamp(I.zoom * k, 1, 16); return; } if (I.opts != null) return;
        float s = HUD.Scale * 1.8f, z = Mathf.Clamp(I.panZoom * k, 1, 2.4f); var px = mid * s; I.panAt = px - (px - I.panAt) * (z / I.panZoom); I.panZoom = z; float mx = Screen.width * (1 - z), my = Screen.height * (1 - z); I.panAt = new Vector2(Mathf.Clamp(I.panAt.x, mx, 0), Mathf.Clamp(I.panAt.y, my, 0));
    }
    void TouchTick() { if (E.touchCount == 0) listDrag = 0; if (!(inv || troops || loreOn || cmd || faceOn || wardOn || brandOn)) { panZoom = 1; panAt = Vector2.zero; } }
    Matrix4x4 PanelMatrix(float s) => Matrix4x4.TRS(panAt, Quaternion.identity, new Vector3(s * panZoom, s * panZoom, 1));
    /// <summary>把介面座標的方框換算成螢幕像素；直接畫貼圖（小地圖、指揮盤）時用。</summary>
    static Rect OnScreen(Matrix4x4 m, Rect r) { Vector2 a = m.MultiplyPoint3x4(new Vector3(r.x, r.y)), b = m.MultiplyPoint3x4(new Vector3(r.xMax, r.yMax)); return new Rect(a, b - a); }
    /// <summary>手機上把一塊狀態列放大並搬到別的地方：原本的 (x, y) 搬到 (tx, ty)。</summary>
    static Matrix4x4 Move(float x, float y, float tx, float ty) { var keep = GUI.matrix; if (Web.Phone) GUI.matrix = keep * Matrix4x4.TRS(new Vector3(tx, ty), Quaternion.identity, new Vector3(Web.Big, Web.Big, 1)) * Matrix4x4.Translate(new Vector3(-x, -y)); return keep; }

    public static readonly string TouchHelp = "民國初年，軍閥割據、列強環伺。你有一匹馬、一把大刀、一支駁殼槍。\n\n左邊拖曳＝移動，推到底＝奔跑　　右邊滑動＝轉視角\n攻擊鍵按住蓄力、放開出手；拿槍時按住「開火」並滑動可以邊打邊瞄\n連點三下是連招，第三下最重；快被砍中時才按格擋，可以把對方彈開\n「投彈」按住再滑動可以瞄準，放開就丟\n走近人、馬、車、掉落物時，畫面中間會出現按鈕\n「指揮」選隊伍再點命令　　地圖與面板可以用兩指縮放\n「選單」可以存檔，也會每五分鐘自動存檔。";
}

public partial class World
{
    // ------------------------------------------------------------ 網頁版的地面：走到哪裡做到哪裡
    readonly Dictionary<int, GameObject> land = new Dictionary<int, GameObject>(); System.Collections.IEnumerator job; static int[] landTri; const int LandX = (int)(HalfX * 2 / 100), LandZ = (int)(HalfZ * 2 / 100);
    public static UnityEngine.AI.NavMeshData NavData; public static float[] ShoreData => shore;

    static T[] Blob<T>(string n) where T : struct { var b = Resources.Load<TextAsset>("Web/" + n); var raw = b.bytes; var o = new T[raw.Length / Marshal.SizeOf<T>()]; Buffer.BlockCopy(raw, 0, o, 0, raw.Length); Resources.UnloadAsset(b); return o; }
    /// <summary>地圖底圖與各省位置是先算好的。</summary>
    static void LoadChart() { MapTex = Resources.Load<Texture2D>("Web/map"); var p = Blob<float>("prov"); ProvPos = new Vector2[p.Length / 2]; for (int i = 0; i < ProvPos.Length; i++) ProvPos[i] = V(p[i * 2], p[i * 2 + 1]); }
    static int LandId(float x, float z) { int i = Mathf.FloorToInt((x - MidX + HalfX) / 100), j = Mathf.FloorToInt((z + HalfZ) / 100); return i < 0 || j < 0 || i >= LandX || j >= LandZ ? -1 : i * LandZ + j; }
    static Vector2 LandMid(int q) => V(q / LandZ * 100 + 50 + MidX - HalfX, q % LandZ * 100 + 50 - HalfZ);

    System.Collections.IEnumerator MakeLand(int q)
    {
        int n = Web.Phone ? 16 : 32, w = n + 1; float step = 100f / n, ox = q / LandZ * 100 + MidX - HalfX, oz = q % LandZ * 100 - HalfZ; var mid = LandMid(q); if (Shore(mid.x, mid.y) < -140) { land[q] = null; yield break; }
        var hs = new float[(n + 3) * (n + 3)]; for (int i = 0; i < n + 3; i++) { for (int j = 0; j < n + 3; j++) hs[i * (n + 3) + j] = H((i - 1) * step + ox, (j - 1) * step + oz); yield return null; }
        var v = new Vector3[w * w]; var nn = new Vector3[w * w]; var c = new Color32[w * w]; var mix = new Vector4[w * w];
        for (int i = 0; i <= n; i++)
        {
            for (int j = 0; j <= n; j++)
            {
                int k = i * w + j, a = (i + 1) * (n + 3) + j + 1; float x = i * step + ox, z = j * step + oz, h = hs[a]; v[k] = new Vector3(x, h, z); nn[k] = new Vector3(hs[a - n - 3] - hs[a + n + 3], 2 * step, hs[a - 1] - hs[a + 1]).normalized; c[k] = Col(x, z, h, 1 - nn[k].y + (nn[k].y < .85f ? .3f : 0), out mix[k]);
            }
            yield return null;
        }
        if (landTri == null || landTri.Length != n * n * 6) { landTri = new int[n * n * 6]; for (int i = 0, t = 0; i < n; i++) for (int j = 0; j < n; j++, t += 6) { int a = i * w + j, b = a + w; landTri[t] = a; landTri[t + 1] = a + 1; landTri[t + 2] = b; landTri[t + 3] = b; landTri[t + 4] = a + 1; landTri[t + 5] = b + 1; } }
        var m = new Mesh { name = "Ground" }; m.vertices = v; m.normals = nn; m.colors32 = c; m.SetUVs(0, mix); m.triangles = landTri; m.RecalculateBounds(); var go = new GameObject("Ground"); go.transform.SetParent(root); go.layer = Art.StaticLayer; go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<MeshRenderer>().sharedMaterial = Style.Ground; go.AddComponent<MeshCollider>().sharedMesh = m;
        if (land.TryGetValue(q, out var old) && old) Drop(old); land[q] = go;
    }
    static void Drop(GameObject g) { Destroy(g.GetComponent<MeshFilter>().sharedMesh); Destroy(g); }

    /// <summary>立刻把這附近的地面做好；傳送、讀檔時用，人才不會掉下去。</summary>
    public static void LandNow(Vector3 p, float r = 70)
    {
        if (!Web.On || !I) return; for (float x = -r; x <= r; x += r) for (float z = -r; z <= r; z += r) { int q = LandId(p.x + x, p.z + z); if (q < 0 || I.land.ContainsKey(q)) continue; var e = I.MakeLand(q); while (e.MoveNext()) { } } Physics.SyncTransforms();
    }

    readonly System.Diagnostics.Stopwatch landT = new System.Diagnostics.Stopwatch(); readonly List<int> landOld = new List<int>();
    void LandTick()
    {
        var cam = Camera.main; if (!cam) return; var p = cam.transform.position; float R = Web.Far + 60; landT.Restart(); double budget = land.Count < 20 ? 12 : Web.Phone ? 2.5 : 3;
        while (landT.Elapsed.TotalMilliseconds < budget)
        {
            if (job != null) { if (job.MoveNext()) continue; job = null; }
            int best = -1; float bd = R; for (float x = -R; x <= R; x += 100) for (float z = -R; z <= R; z += 100) { int q = LandId(p.x + x, p.z + z); if (q < 0 || land.ContainsKey(q)) continue; var o = LandMid(q) - V(p.x, p.z); float d = o.magnitude; if (d < bd) { bd = d; best = q; } }
            if (best < 0) break; job = MakeLand(best);
        }
        if (Time.frameCount % 90 != 0) return; landOld.Clear(); foreach (var k in land) if ((LandMid(k.Key) - V(p.x, p.z)).magnitude > R + 160) landOld.Add(k.Key); foreach (int q in landOld) { if (land[q]) Drop(land[q]); land.Remove(q); }
    }
}

/// <summary>沒有開光影時，在人和馬腳下畫一圈淡淡的影子，不然看起來會飄在空中。全部合成一個模型，只畫一次。</summary>
public class Feet : MonoBehaviour
{
    const int Max = 90; Mesh m; Material mat; readonly Vector3[] v = new Vector3[Max * 4]; readonly Color[] c = new Color[Max * 4]; int n;
    void Awake()
    {
        m = new Mesh { name = "Feet" }; m.MarkDynamic(); var uv = new Vector2[Max * 4]; var t = new int[Max * 6]; for (int i = 0; i < Max; i++) { uv[i * 4 + 1] = Vector2.right; uv[i * 4 + 2] = Vector2.one; uv[i * 4 + 3] = Vector2.up; int a = i * 4, q = i * 6; t[q] = a; t[q + 1] = a + 2; t[q + 2] = a + 1; t[q + 3] = a; t[q + 4] = a + 3; t[q + 5] = a + 2; }
        m.vertices = v; m.uv = uv; m.colors = c; m.triangles = t; m.bounds = new Bounds(Vector3.zero, Vector3.one * 9999); mat = new Material(Resources.Load<Shader>("Shaders/Fx")); mat.SetFloat("_Soft", 1);
    }
    void Put(Vector3 p, Vector3 f, float wide, float len)
    {
        if (n >= Max || (p - transform.position).sqrMagnitude > 45 * 45) return; f.y = 0; f = f.normalized * len; var r = new Vector3(f.z, 0, -f.x) / len * wide; p.y += .05f; int i = n++ * 4; float X(Vector3 q) { return World.H(q.x, q.z) - World.H(p.x, p.z); }
        bool flat = Mathf.Abs(p.y - World.H(p.x, p.z)) > .4f; void At(int k, Vector3 q) { if (!flat) q.y += X(q); v[i + k] = q; c[i + k] = new Color(0, 0, 0, .5f); } At(0, p - r - f); At(1, p + r - f); At(2, p + r + f); At(3, p - r + f);
    }
    void LateUpdate()
    {
        if (Web.Level != 2 || QualitySettings.shadows != ShadowQuality.Disable) return; int was = n; n = 0;
        foreach (var a in Actor.All) if (a && !a.dead && !a.Mounted) Put(a.transform.position, a.transform.forward, .55f, .55f); foreach (var h in Horse.All) if (h) Put(h.transform.position, h.transform.forward, .75f, 1.5f); foreach (var h in Vehicle.All) if (h) Put(h.transform.position, h.transform.forward, 1.5f, 2.9f);
        for (int i = n * 4; i < was * 4; i++) v[i] = Vector3.zero; m.vertices = v; m.colors = c; Graphics.DrawMesh(m, Matrix4x4.identity, mat, 0, null, 0, null, false, false);
    }
}