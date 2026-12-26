using System.Linq;
using UnityEngine;

/// <summary>即時指揮：按 F1 叫出來，遊戲不暫停。1 2 3 選隊，F1 到 F8 下命令，準星處有大旗，小綠旗預覽每個人站哪裡。</summary>
public partial class Game
{
    public static readonly string[] FormName = { "橫隊", "密集", "散開" };
    public readonly int[] form = new int[3], width = new int[3];      // 每隊的隊形，以及一排幾人（0 是自動）
    static readonly float[] gapOf = { 2, 1.25f, 3.6f };
    public int WideOf(int i) => width[i] > 0 ? Mathf.Clamp(width[i], 2, Mathf.Max(2, squadN[i])) : Wide(Mathf.Max(1, squadN[i]));
    /// <summary>第 i 隊第 k 個人在隊伍裡的位置：x 是橫向，y 是往後幾公尺。</summary>
    Vector2 Slot(int i, int k) { int w = WideOf(i); float g = gapOf[form[i]]; return new Vector2((k % w - (w - 1) / 2f) * g, k / w * g * 1.1f); }

    /// <summary>幾隊一起派到同一點時各自站哪裡：步兵在前、槍兵在後、騎兵在側面。</summary>
    void Layout(int mask, Vector3 at, Vector3[] to, Vector3[] dir)
    {
        var d = at - Player.I.transform.position; d.y = 0; d = d.sqrMagnitude > 9 ? d.normalized : Ahead; var side = new Vector3(d.z, 0, -d.x); int busy = 0; for (int i = 0; i < 3; i++) if ((mask >> i & 1) != 0 && squadN[i] > 0) busy++;
        float back = -4, half = 0; for (int i = 0; i < 3; i++)
        {
            if ((mask >> i & 1) == 0) continue; dir[i] = d; to[i] = at; if (busy < 2 || squadN[i] == 0) continue; float g = gapOf[form[i]], w = WideOf(i) * g / 2;
            if (i == 2) { to[i] += side * (Mathf.Max(6, half) + w + 3); continue; } to[i] -= d * back; back += ((squadN[i] - 1) / WideOf(i) + 1) * g * 1.1f + 3; half = Mathf.Max(half, w);
        }
    }

    readonly Vector3[] pTo = new Vector3[3], pDir = new Vector3[3];
    /// <summary>命令的預覽：每個人會站在哪裡。</summary>
    public void Preview(int mask, Vector3 at, System.Collections.Generic.List<Vector3> l)
    {
        l.Clear(); Layout(mask, at, pTo, pDir); for (int i = 0; i < 3; i++) if ((mask >> i & 1) != 0) for (int k = 0; k < squadN[i] && l.Count < 260; k++) { var o = Slot(i, k); var d = pDir[i]; var p = pTo[i] + new Vector3(d.z, 0, -d.x) * o.x - d * o.y; p.y = World.Ground(p + Vector3.up * 3); l.Add(p); }
    }

    /// <summary>看著的地面。</summary>
    public static bool AimSpot(out Vector3 q)
    {
        var c = Camera.main.transform; Vector3 p; if (Physics.Raycast(c.position, c.forward, out var h, 220, Art.StaticMask)) p = h.point; else { var f = c.forward; f.y = 0; p = Player.I.transform.position + f.normalized * 60; }
        return World.OnNav(World.At(p.x, p.z), 12, out q);
    }

    /// <summary>前進到敵人前面三十公尺、後退二十公尺、撤退九十公尺；隊伍都面向敵人。</summary>
    public void Maneuver(int mask, int kind)
    {
        Regroup(true); bool any = false; for (int i = 0; i < 3; i++)
        {
            if ((mask >> i & 1) == 0 || squadN[i] == 0) continue; any = true; var d = foeAt[i].HasValue ? foeAt[i].Value - squadAt[i] : Ahead; d.y = 0; float far = d.magnitude; d.Normalize(); float go = kind == 0 ? foeAt[i].HasValue ? Mathf.Min(far - 30, 60) : 25 : kind == 1 ? -20 : -90;
            if (kind == 0 && go < 5) { mode[i] = Hold; continue; } var p = squadAt[i] + d * go; if (!World.OnNav(World.At(p.x, p.z), 20, out var q)) continue; mode[i] = GoTo; spot[i] = q; spotDir[i] = d;
        }
        if (!any) return; foreach (var n in party) if (n) n.Rethink(); HUD.Toast($"{Who(mask)}：{new[] { "前進", "後退", "撤退" }[kind]}！"); Sfx.Play("whistle", Player.I.transform.position, .4f);
    }
    static string Who(int mask) => mask == 7 ? "全軍" : string.Join("、", Enumerable.Range(0, 3).Where(i => (mask >> i & 1) != 0).Select(i => SquadName[i]));
}

public partial class HUD
{
    bool live; int liveEnd = -1; Texture2D disc; Mesh pin; Material pinMat; readonly SquadFlag[] aimFlag = new SquadFlag[3]; readonly System.Collections.Generic.List<Vector3> pins = new System.Collections.Generic.List<Vector3>(); Vector3 aimAt; bool aimOk; float pinT;
    /// <summary>指揮介面開著（剛關掉的那一格也算，免得同一下按鍵又觸發別的功能）。</summary>
    public static bool Live => I && (I.live || I.liveEnd == Time.frameCount);
    public static int PinCount => I.pins.Count;
    static readonly string[] LiveName = { "就位", "隨我來", "衝鋒", "前進", "後退", "立定", "撤退", "走前面", "棋盤", "繞後", "佔高地" }, LiveChar = { "旗", "隨", "衝", "進", "退", "停", "撤", "前", "盤", "繞", "高" };

    public static void OpenLive() { if (Coop.Guest) { Coop.MenMenu(); return; } if (!Game.I.party.Any(n => n && !n.dead)) { Toast("你還沒有部下可以指揮"); return; } Game.I.Regroup(true); I.live = true; I.pinT = 0; if (I.cmdPick == 0) I.cmdPick = 7; }
    void EndLive() { if (live) liveEnd = Time.frameCount; live = false; pins.Clear(); foreach (var f in aimFlag) if (f) f.gameObject.SetActive(false); }

    /// <summary>k 是第幾個命令，0 到 8 對應 F1 到 F9。下完就收起來。</summary>
    public static void Order(int k)
    {
        var g = Game.I; int m = I.cmdPick; if (k == 0) { if (!I.aimOk) { Toast("那裡走不過去"); return; } g.Command(m, Game.GoTo, I.aimAt); }
        else if (k == 1) g.Command(m, Game.Follow); else if (k == 2) g.Command(m, Game.Charge); else if (k == 3) g.Maneuver(m, 0); else if (k == 4) g.Maneuver(m, 1); else if (k == 5) g.Command(m, Game.Hold); else if (k == 6) g.Maneuver(m, 2); else if (k == 7) g.Command(m, Game.Front); else if (k == 9) g.Flank(m); else if (k == 10) g.HighGround(m);
        I.EndLive(); if (k == 8) OpenCommand();
    }
    public static void Reform(int by) { var g = Game.I; for (int i = 0; i < 3; i++) if ((I.cmdPick >> i & 1) != 0) g.form[i] = (g.form[i] + by) % 3; I.pinT = 0; }
    public static void Widen(int by) { var g = Game.I; for (int i = 0; i < 3; i++) if ((I.cmdPick >> i & 1) != 0 && g.squadN[i] > 0) g.width[i] = Mathf.Clamp(g.WideOf(i) + by, 2, Mathf.Max(2, g.squadN[i])); I.pinT = 0; }

    void LiveTick()
    {
        var g = Game.I; if (Modal || Player.I.dead || g.over || g.title || !g.party.Any(n => n && !n.dead)) { EndLive(); return; }
        g.Regroup(); for (int i = 0; i < 4; i++) if (Input.RawDown(KeyCode.Alpha1 + i)) { cmdPick = i == 3 ? 7 : Input.GetKey(KeyCode.LeftControl) && cmdPick != 7 ? cmdPick ^ 1 << i : 1 << i; if (cmdPick == 0) cmdPick = 7; pinT = 0; }
        if (Input.RawDown(KeyCode.V)) Reform(1); float w = Input.mouseScrollDelta.y; if (w != 0) Widen(w > 0 ? 2 : -2);
        for (int k = 0; k < LiveKey.Length; k++) if (Input.RawDown(LiveKey[k])) { Order(k); return; } if (Input.GetMouseButtonDown(0)) { Order(0); return; }
        if ((pinT -= Time.unscaledDeltaTime) <= 0) { pinT = .08f; aimOk = Game.AimSpot(out aimAt); if (aimOk) g.Preview(cmdPick, aimAt, pins); else pins.Clear(); }
        int top = Enumerable.Range(0, 3).FirstOrDefault(i => (cmdPick >> i & 1) != 0 && g.squadN[i] > 0); for (int i = 0; i < 3; i++) { bool on = aimOk && i == top; if (on && !aimFlag[i]) aimFlag[i] = SquadFlag.Make(i); if (aimFlag[i]) { aimFlag[i].gameObject.SetActive(on); if (on) aimFlag[i].Hover(aimAt); } }
        if (!pin) MakePin(); foreach (var p in pins) Graphics.DrawMesh(pin, Matrix4x4.TRS(p, Quaternion.Euler(0, 25, 0), Vector3.one), pinMat, 0, null, 0, null, false, false);
    }

    /// <summary>預覽用的小綠旗：細木桿加一面三角旗。</summary>
    void MakePin()
    {
        pin = new Mesh(); var v = new System.Collections.Generic.List<Vector3>(); var uv = new System.Collections.Generic.List<Vector2>(); var t = new System.Collections.Generic.List<int>();
        void Tri(Vector3 a, Vector3 b, Vector3 c, float u) { foreach (var q in new[] { a, b, c, c, b, a }) { t.Add(v.Count); v.Add(q); uv.Add(new Vector2(u, .5f)); } }
        foreach (var o in new[] { Vector3.right, Vector3.forward }) { var a = -o * .025f; var c = o * .025f; var h = Vector3.up * 1.7f; Tri(a, a + h, c, .25f); Tri(c, a + h, c + h, .25f); } Tri(new Vector3(0, 1.7f, 0), new Vector3(.62f, 1.48f, 0), new Vector3(0, 1.26f, 0), .75f);
        pin.SetVertices(v); pin.SetUVs(0, uv); pin.SetTriangles(t, 0); pin.RecalculateNormals(); pin.RecalculateBounds(); var x = new Texture2D(2, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; x.SetPixels(new[] { new Color(.16f, .1f, .05f), new Color(.12f, .5f, .14f) }); x.Apply(); pinMat = new Material(Resources.Load<Shader>("Shaders/Flag")) { mainTexture = x };
    }

    void Disc(float x, float y, float r, Color c)
    {
        if (!disc) { const int n = 96; disc = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var q = new Color[n * n]; for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) q[j * n + i] = new Color(1, 1, 1, Mathf.Clamp01(n / 2f - new Vector2(i - n / 2f + .5f, j - n / 2f + .5f).magnitude)); disc.SetPixels(q); disc.Apply(); }
        GUI.color = Web.Gui(c); GUI.DrawTexture(new Rect(x - r, y - r, r * 2, r * 2), disc); GUI.color = Color.white;
    }

    void LivePanel(Player p, Game g)
    {
        // 上方：三隊的卡片
        float x0 = W / 2 - 222, y0 = 150; for (int i = 0; i < 3; i++)
        {
            float x = x0 + i * 152; bool on = (cmdPick >> i & 1) != 0 && g.squadN[i] > 0; Box(x - 4, y0 - 4, 148, 148, on ? Gold : new Color(0, 0, 0, .6f)); Box(x, y0, 140, 140, on ? new Color(.36f, .33f, .29f, .97f) : new Color(.15f, .14f, .13f, .92f)); Box(x + 112, y0, 28, 28, Paper); Label(x + 112, y0 - 2, 28, 28, (i + 1).ToString(), center, Ink);
            center.fontSize = 40; Label(x, y0 + 14, 140, 54, Lang.Squad(i), center, g.squadN[i] > 0 ? SquadC[i] : new Color(1, 1, 1, .3f)); center.fontSize = 28; Label(x, y0 + 64, 140, 38, g.squadN[i].ToString(), center, Paper); center.fontSize = 17; Label(x, y0 + 104, 140, 30, g.squadN[i] > 0 ? Game.OrderName[g.mode[i]] : "沒有人", center, new Color(1, .96f, .87f, .8f)); center.fontSize = 22; if (g.squadN[i] > 0) { Box(x + 8, y0 + 132, 124, 5, new Color(0, 0, 0, .6f)); Box(x + 8, y0 + 132, 124 * Mathf.Clamp01(g.squadNerve[i] / 85), 5, Game.NerveColor(g.squadNerve[i])); }
        }
        // 左下：一圈命令
        float cx = Web.Phone ? W / 2 : 640, cy = H - 270, R = RingR; Disc(cx, cy, R + 52, new Color(0, 0, 0, .42f)); Label(cx - 70, cy - 18, 140, 36, Game.FormName[g.form[Mathf.Max(0, Enumerable.Range(0, 3).FirstOrDefault(i => (cmdPick >> i & 1) != 0))]], center, Gold);
        for (int k = 0; k < LiveKey.Length; k++)
        {
            float a = k * 360f / LiveKey.Length * Mathf.Deg2Rad, x = cx + Mathf.Sin(a) * R, y = cy - Mathf.Cos(a) * R; Disc(x, y, 33, new Color(.95f, .9f, .8f, .9f)); Disc(x, y, 30, new Color(.1f, .09f, .08f, .97f)); center.fontSize = 26; Label(x - 33, y - 22, 66, 42, LiveChar[k], center, Paper); center.fontSize = 22;
            small.alignment = TextAnchor.MiddleCenter; Box(x - 16, y - 47, 32, 21, Paper); small.normal.textColor = Ink; GUI.Label(new Rect(x - 20, y - 49, 40, 24), k < 9 ? "F" + (k + 1) : LiveKey[k].ToString(), small); Label(x - 50, y + 27, 100, 26, LiveName[k], small, Paper); small.alignment = TextAnchor.UpperLeft;
        }
        // 下方：說明
        string tip = "[1][2][3] 選隊　[4] 全軍　[V] 換隊形　[滾輪] 寬窄　[左鍵] 就位　[Esc] 收起"; float tw = txt.CalcSize(new GUIContent(tip)).x + 40; if (!Web.Phone) Box(W / 2 - tw / 2 + 130, H - 60, tw, 42, new Color(0, 0, 0, .55f)); if (!Web.Phone) Label(W / 2 - tw / 2 + 130, H - 60, tw, 40, tip, center, Paper);
        // 戰場上：各隊在哪裡
        var cam = Camera.main; float s = Scale; for (int i = 0; i < 3; i++) { if (g.squadN[i] == 0) continue; var v = cam.WorldToScreenPoint(g.squadAt[i] + Vector3.up * 3.4f); if (v.z < 1) continue; float x = v.x / s, y = H - v.y / s; Disc(x, y, 19, (cmdPick >> i & 1) != 0 ? Gold : Ink); Disc(x, y, 16, Color.Lerp(SquadC[i], Color.black, .45f)); Label(x - 20, y - 18, 40, 34, Lang.Squad(i), center, Color.white); small.alignment = TextAnchor.MiddleCenter; Label(x - 60, y + 17, 120, 24, $"{g.squadN[i]} 人　{Vector3.Distance(g.squadAt[i], p.transform.position):0} 公尺", small, Paper); small.alignment = TextAnchor.UpperLeft; }
    }
}