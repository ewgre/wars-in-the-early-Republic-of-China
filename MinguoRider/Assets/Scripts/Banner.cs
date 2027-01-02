using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>各派旗幟。資料是四個數字：樣式、主色、副色、有沒有字。</summary>
public static class Banner
{
    public const int W = 256, H = 160;
    public static readonly string[] Pattern = { "純色", "橫三條", "五色", "十字", "圓日", "斜分", "左上角", "鑲邊" };
    public static readonly string[] ColorName = { "紅", "藍", "白", "黃", "黑", "綠", "青", "紫", "棕", "橙" };
    public static readonly Color[] Colors = { new Color(.74f, .12f, .1f), new Color(.1f, .2f, .5f), new Color(.93f, .91f, .85f), new Color(.93f, .74f, .16f), new Color(.1f, .09f, .09f), new Color(.12f, .42f, .22f), new Color(.2f, .55f, .62f), new Color(.4f, .22f, .5f), new Color(.42f, .27f, .15f), new Color(.93f, .5f, .13f) };
    static readonly int[][] Of =      // 依陣營順序，第一個由玩家決定
    {
        new[] { 0, 9, 2, 1 }, new[] { Five, 7, 2, 1 }, new[] { Five, 5, 2, 1 }, new[] { Five, 1, 2, 1 }, new[] { Five, 8, 2, 1 }, new[] { Five, 0, 2, 1 }, new[] { Five, 4, 2, 1 }, new[] { Five, 8, 2, 1 }, new[] { Five, 6, 2, 1 }, new[] { Party, 1, 2, 1 },
        new[] { Five, 0, 2, 1 }, new[] { Five, 6, 2, 1 }, new[] { Five, 0, 2, 1 }, new[] { Five, 5, 2, 1 }, new[] { Five, 5, 2, 1 }, new[] { Five, 6, 2, 1 }, new[] { Nation, 0, 2, 1 }, new[] { Star, 0, 2, 1 }, new[] { 4, 2, 0, 0 }, new[] { 0, 4, 0, 1 }
    };
    /// <summary>各勢力的旗：五色國旗、青天白日滿地紅、青天白日、紅旗鐮刀錘子。靠旗桿一條白布，寫這一派的字（主色就是字的顏色）。</summary>
    const int Five = 8, Nation = 9, Party = 10, Star = 11, Strip = 62;
    /// <summary>東北易幟以後，掛五色旗的都改掛青天白日滿地紅。</summary>
    static bool turned; public static bool Turned => turned;
    static int[] Now(int f) => turned && Of[f][0] == Five ? new[] { Nation, Of[f][1], Of[f][2], Of[f][3] } : Of[f];
    public static int Style(int f) => Now(f)[0];
    public static void Turn(bool on) { if (on == turned) return; turned = on; for (int f = 0; f < Of.Length; f++) if (mat[f] && Of[f][0] == Five) stale[f] = true; }
    static readonly bool[] stale = new bool[Of.Length];
    static void Fresh(int f) { stale[f] = false; Paint((Texture2D)mat[f].mainTexture, Now(f), HUD.BadgeChar[f]); }
    /// <summary>換旗時每一格重畫一面，才不會頓一下。</summary>
    public static bool Pending => stale.Contains(true);
    public static void Tick() { for (int f = 0; f < stale.Length; f++) if (stale[f]) { Fresh(f); return; } }

    static bool Sun(float x, float y, float R)
    {
        float r = Mathf.Sqrt(x * x + y * y) / R; if (r < .5f) return true; if (r < .567f || r > 1) return false;
        float a = Mathf.Abs(Mathf.Repeat(Mathf.Atan2(x, y) * Mathf.Rad2Deg + 15, 30) - 15) * Mathf.Deg2Rad; return r * Mathf.Sin(a) < (1 - r * Mathf.Cos(a)) * .26795f;
    }
    static bool Tools(float x, float y)
    {
        float s = (x - y) * .7071f, t = (x + y) * .7071f; bool sickle = x * x + y * y < 40 * 40 && (x + 11) * (x + 11) + (y - 5) * (y - 5) > 32 * 32 && (x > -20 || y < 0), grip = Mathf.Abs(t + 27) < 0; { float gx = x + 33, gy = y + 33, gs = (gx + gy) * .7071f, gt = (gx - gy) * .7071f; grip = Mathf.Abs(gs) < 12 && Mathf.Abs(gt) < 5; }
        return sickle || grip || Mathf.Abs(t) < 4.5f && s > -30 && s < 40 || Mathf.Abs(t) < 15 && s > -36 && s < -21;
    }
    static readonly Color[][] cloth = new Color[4][];      // 同一種旗面只算一次
    static Color Cloth(int[] d, float x, float y)
    {
        if (x < Strip) return Colors[2]; float w = W - Strip; x -= Strip;
        switch (d[0])
        {
            case Five: return Colors[new[] { 0, 3, 1, 2, 4 }[Mathf.Clamp((int)((1 - y / H) * 5), 0, 4)]];
            case Nation: return x < w / 2 && y > H / 2 ? Sun(x - w / 4, y - H * .75f, 33) ? Colors[2] : Colors[1] : Colors[0];
            case Party: return Sun(x - w / 2, y - H / 2f, 60) ? Colors[2] : Colors[1];
            default: return Tools(x - w / 2, y - H / 2f) ? Colors[3] : Colors[0];
        }
    }

    static readonly Material[] mat = new Material[Of.Length]; static Font font; static Mesh mesh;

    public static Color Ink(Color c) => c.r * .3f + c.g * .6f + c.b * .1f > .5f ? new Color(.12f, .07f, .05f) : new Color(1, .96f, .86f);

    static Color Base(int[] d, float u, float v)
    {
        Color a = Colors[d[1]], b = Colors[d[2]]; float x = (u - .5f) * W, y = (v - .5f) * H, r = Mathf.Sqrt(x * x + y * y);
        switch (d[0])
        {
            case 1: return Mathf.Abs(v - .5f) < 1 / 6f ? b : a;
            case 2: return r < 44 ? a : Colors[new[] { 0, 3, 1, 2, 4 }[Mathf.Clamp((int)((1 - v) * 5), 0, 4)]];
            case 3: return Mathf.Abs(x) < 17 || Mathf.Abs(y) < 17 ? b : a;
            case 4: return r < 50 ? b : a;
            case 5: return v > u ? a : b;
            case 6: return u < .5f && v > .5f ? b : a;
            case 7: return Mathf.Abs(x) > W / 2 - 16 || Mathf.Abs(y) > H / 2 - 16 ? b : a;
            default: return a;
        }
    }

    /// <summary>把一個字畫成黑底白字的遮罩。</summary>
    public static Color[] Glyph(char ch, float cx, float cy, float size)
    {
        // 有些字的字框比筆畫大，畫出來會偏小、偏一邊：量一次真正的筆畫範圍再補正
        var p = Draw(ch, cx, cy, size); int x0 = W, x1 = -1, y0 = H, y1 = -1; for (int i = 0; i < p.Length; i++) if (p[i].r > .4f) { int x = i % W, y = i / W; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
        if (x1 < 0) return p; float ink = Mathf.Max(x1 - x0, y1 - y0) + 1, mx = (x0 + x1 + 1) / 2f, my = (y0 + y1 + 1) / 2f; if (ink > size * .92f && Mathf.Abs(mx - cx) < 3 && Mathf.Abs(my - cy) < 3) return p;
        float k = Mathf.Clamp(size / ink, 1, 2.2f); return Draw(ch, cx - (mx - cx) * k, cy - (my - cy) * k, size * k);
    }
    static Color[] Draw(char ch, float cx, float cy, float size)
    {
        if (!font) font = Web.Flag(96, "DFKai-SB", "KaiTi", "Microsoft JhengHei", "Noto Serif CJK TC", "Noto Sans CJK TC");
        font.RequestCharactersInTexture(ch.ToString(), 96); font.GetCharacterInfo(ch, out var c, 96);
        var rt = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); var old = RenderTexture.active; RenderTexture.active = rt;
        GL.PushMatrix(); GL.LoadPixelMatrix(0, W, 0, H); GL.Clear(true, true, Color.black); font.material.SetPass(0); GL.Begin(GL.QUADS); GL.Color(Color.white);
        float k = size / Mathf.Max(1, Mathf.Max(c.maxX - c.minX, c.maxY - c.minY)), w = (c.maxX - c.minX) * k / 2, h = (c.maxY - c.minY) * k / 2;
        void P(Vector2 uv, float x, float y) { GL.TexCoord2(uv.x, uv.y); GL.Vertex3(cx + x, cy + y, 0); }
        P(c.uvBottomLeft, -w, -h); P(c.uvTopLeft, -w, h); P(c.uvTopRight, w, h); P(c.uvBottomRight, w, -h); GL.End(); GL.PopMatrix();
        var t = new Texture2D(W, H, TextureFormat.RGBA32, false, true); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt); var p = t.GetPixels(); UnityEngine.Object.Destroy(t); return p;
    }

    static void Paint(Texture2D t, int[] d, string word)
    {
        Color[] px0 = null; bool made = d[0] >= Five; if (made && cloth[d[0] - Five] != null) { px0 = cloth[d[0] - Five]; } var px = px0 != null ? (Color[])px0.Clone() : new Color[W * H]; if (px0 == null) for (int j = 0; j < H; j++) for (int i = 0; i < W; i++) px[j * W + i] = d[0] < Five ? Base(d, (i + .5f) / W, (j + .5f) / H) : (Cloth(d, i + .25f, j + .25f) + Cloth(d, i + .75f, j + .25f) + Cloth(d, i + .25f, j + .75f) + Cloth(d, i + .75f, j + .75f)) / 4;
        if (made && px0 == null) cloth[d[0] - Five] = (Color[])px.Clone(); var back = new Color[px.Length]; for (int i = 0; i < px.Length; i++) back[i / W * W + W - 1 - i % W] = px[i]; Word(px, d, word, false); Word(back, d, word, true); t.SetPixels(0, 0, W, H, px); t.SetPixels(W, 0, W, H, back); t.Apply();
    }

    /// <summary>寫字。背面的布左右相反，字還是正的。</summary>
    static Color[] front;
    static void Word(Color[] px, int[] d, string word, bool back)
    {
        if (d[3] == 1 && !string.IsNullOrEmpty(word))
        {
            bool corner = d[0] == 6, strip = d[0] >= Five; float cx = strip ? Strip / 2f : corner ? W * .25f : W / 2f, cy = corner ? H * .75f : H / 2f, size = strip ? 56 : corner ? 58 : d[0] == 1 ? 50 : d[0] == 2 || d[0] == 4 ? 66 : 96;
            Color[] m; if (!back) m = front = Glyph(word[0], cx, cy, size); else { int go = Mathf.RoundToInt(W - 2 * cx); cx = W - cx; m = go == 0 ? front : new Color[px.Length]; if (go != 0) for (int i = 0; i < px.Length; i++) { int x = i % W - go; if (x >= 0 && x < W) m[i] = front[i - go]; } } var ink = strip ? Color.Lerp(Colors[d[1]], Color.black, .3f) : Ink(d[0] == 5 ? Colors[d[1]] : px[(int)cy * W + (int)cx]); bool edge = d[0] == 5 || d[0] == 3; var rim = Ink(ink);
            for (int i = 0; i < px.Length; i++)
            {
                if (edge) { float s = 0; for (int y = -2; y <= 2; y += 2) for (int x = -2; x <= 2; x += 2) { int q = i + y * W + x; if (q >= 0 && q < px.Length) s = Mathf.Max(s, m[q].r); } px[i] = Color.Lerp(px[i], rim, s); }      // 底色不單純時描邊
                px[i] = Color.Lerp(px[i], ink, m[i].r);
            }
        }
    }

    /// <summary>步兵、槍兵、騎兵的隊旗：隊伍顏色、深色邊、中間一個字。</summary>
    public static Texture2D SquadTex(Color c, char ch)
    {
        var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 }; var m = Glyph(ch, W / 2f, H / 2f, 96); var px = new Color[W * H]; var bg = Color.Lerp(c, new Color(.12f, .08f, .05f), .42f); bg.a = 1;
        for (int i = 0; i < px.Length; i++) { int x = i % W, y = i / W; px[i] = Color.Lerp(Mathf.Min(Mathf.Min(x, W - 1 - x), Mathf.Min(y, H - 1 - y)) < 7 ? new Color(.2f, .12f, .07f) : bg, new Color(1, .96f, .87f), m[i].r); } t.SetPixels(px); t.Apply(); return t;
    }

    public static int[] Data(int f) => Of[f];
    public static Texture Tex(int f) => Mat(f).mainTexture;
    public static Material Mat(int f)
    {
        if (mat[f]) { if (stale[f]) Fresh(f); return mat[f]; } var t = new Texture2D(W * 2, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 }; Paint(t, Now(f), HUD.BadgeChar[f]);
        return mat[f] = new Material(Resources.Load<Shader>("Shaders/Flag")) { mainTexture = t };
    }
    /// <summary>玩家改了旗子：直接重畫同一張貼圖，所有插著的旗一起更新。</summary>
    public static void Redraw() { if (mat[0]) Paint((Texture2D)mat[0].mainTexture, Of[0], HUD.BadgeChar[0]); }

    /// <summary>把模型的素色旗面換成可以貼圖的版本。貼圖左半是正面、右半是背面。</summary>
    public static void Dress(Transform flag, Transform cloth)
    {
        var mf = cloth.GetComponentInChildren<MeshFilter>();
        if (!mesh)
        {
            var src = mf.sharedMesh; var v = src.vertices; var n = src.normals; var toRoot = flag.worldToLocalMatrix * mf.transform.localToWorldMatrix; var p = v.Select(x => toRoot.MultiplyPoint3x4(x)).ToArray();
            var dir = Vector3.zero; foreach (var x in p) dir += new Vector3(x.x, 0, x.z); dir.Normalize(); float len = p.Max(x => Vector3.Dot(x, dir)), lo = p.Min(x => x.y), hi = p.Max(x => x.y); var uv = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++) { float u = Mathf.Clamp01(Vector3.Dot(p[i], dir) / len); var right = Vector3.Cross(Vector3.up, -toRoot.MultiplyVector(n[i])); uv[i] = new Vector2(Vector3.Dot(right, dir) < 0 ? 1 - u / 2 : u / 2, (p[i].y - lo) / (hi - lo)); }
            mesh = new Mesh { name = "FlagCloth", vertices = v, normals = n, uv = uv, triangles = src.triangles }; mesh.RecalculateBounds();
        }
        mf.sharedMesh = mesh;
    }
}

public partial class Game
{
    /// <summary>玩家自己的名字；空字串代表還沒取名。系名放在 Factions.Name[0]。</summary>
    public string heroName = ""; public bool Named => heroName != ""; float brandT = -1;
    public static readonly string DefaultClan = "義軍";

    public void SetBrand(string name, string clan, int[] flag)
    {
        heroName = Clean(name, ""); Factions.Name[0] = Clean(clan, DefaultClan); HUD.SetBadge(0, Factions.Name[0].Substring(0, 1));
        var d = Banner.Data(0); var from = flag != null && flag.Length == 4 ? flag : new[] { 0, 9, 2, 1 }; int[] max = { Banner.Pattern.Length, Banner.Colors.Length, Banner.Colors.Length, 2 }; for (int i = 0; i < 4; i++) d[i] = Mathf.Clamp(from[i], 0, max[i] - 1);
        Factions.Color[0] = Named ? Banner.Colors[d[1]] : new Color(.95f, .65f, .15f); Banner.Redraw();
    }
    public static int NameMax => Lang.Zh || Lang.Id == "ja" ? 8 : 24; public static string Clean(string s, string other) { s = new string((s ?? "").Where(c => !char.IsControl(c) && c != '<' && c != '>').ToArray()).Trim(); if (s.Length > NameMax) s = s.Substring(0, NameMax); return s == "" ? other : s; }

    /// <summary>打下第一座城後，等戰鬥畫面收掉再請玩家取名。</summary>
    void BrandTick() { if (brandT >= 0 && !HUD.Modal && !over && !Player.I.dead && (brandT -= 1) < 0) HUD.OpenBrand(true); }
    public void FirstCity() { if (!Named && !AutoTest.Running) brandT = 3; }
}

public partial class HUD
{
    bool brandOn, brandFirst; string bName = "", bClan = ""; int[] bFlag; bool bDirty; GUIStyle field; public static bool BrandOpen => I && I.brandOn;
    static readonly string[] Sur = { "趙", "陸", "沈", "顧", "秦", "韓", "江", "宋", "霍", "方", "蕭", "葉" }, Giv = { "振邦", "定山", "雲起", "長風", "望北", "平川", "靖安", "懷遠", "鎮海", "青野" }, Clans = { "定國軍", "靖難軍", "新民系", "鐵血軍", "山河軍", "復興系", "長風軍", "護民軍" };

    public static void SetBadge(int f, string s) { BadgeChar[f] = s; if (I && I.badge[f]) { Destroy(I.badge[f]); I.badge[f] = null; } }
    public static void OpenBrand(bool first)
    {
        Shut(); var g = Game.I; I.brandOn = true; I.brandFirst = first; I.bFlag = (int[])Banner.Data(0).Clone(); I.bName = g.Named ? g.heroName : Lang.T(Pick1(Sur) + Pick1(Giv)); I.bClan = g.Named ? Factions.Name[0] : Lang.T(Pick1(Clans)); Input.imeCompositionMode = IMECompositionMode.On; I.Preview();
    }
    static string Pick1(string[] a) => a[UnityEngine.Random.Range(0, a.Length)];
    static readonly int[] tryFlag = new int[4];

    /// <summary>編輯時先把草稿畫到旗上看效果；取消會還原。</summary>
    void Preview() { var d = Banner.Data(0); d.CopyTo(tryFlag, 0); bFlag.CopyTo(d, 0); string old = BadgeChar[0]; BadgeChar[0] = Game.Clean(bClan, Game.DefaultClan).Substring(0, 1); Banner.Mat(0); Banner.Redraw(); BadgeChar[0] = old; tryFlag.CopyTo(d, 0); }
    void EndBrand() { brandOn = false; Input.imeCompositionMode = IMECompositionMode.Auto; Banner.Redraw(); }
    public static void BrandDone(string name, string clan, int[] flag)
    {
        var g = Game.I; bool first = !g.Named; Close(); g.SetBrand(name == "" ? "無名氏" : name, clan, flag); Toast(first ? $"{g.heroName}立起旗號，從今天起號稱「{Factions.Name[0]}」" : "名號與旗幟已更新"); Sfx.Play("gong", Player.I.transform.position, .6f);
    }

    void BrandTick() { if (bDirty) { bDirty = false; Preview(); } }

    void BrandPanel()
    {
        if (field == null) { field = new GUIStyle(btn) { alignment = TextAnchor.MiddleLeft, fontSize = 26 }; var n = new Texture2D(1, 1); n.SetPixel(0, 0, new Color(.93f, .88f, .77f)); n.Apply(); field.normal.background = field.hover.background = field.focused.background = n; field.normal.textColor = field.hover.textColor = field.focused.textColor = new Color(.12f, .08f, .05f); }
        const float w = 1180, h = 820; float x = W / 2 - w / 2, y = H / 2 - h / 2; Box(0, 0, W, H, new Color(0, 0, 0, .5f)); Box(x, y, w, h, new Color(Ink.r, Ink.g, Ink.b, .97f)); Box(x, y, 6, h, Red);
        Label(x + 36, y + 20, 900, 60, brandFirst ? "自立旗號" : "名號與旗幟", big, Gold); Label(x + 36, y + 84, 1080, 34, brandFirst ? "你打下了第一座城。給自己、給這支隊伍取個響亮的名字，再立一面旗。" : "改好之後，所有城樓上的旗會一起更換。", txt, Paper);
        Label(x + 36, y + 150, 120, 40, "名字", txt, Gold); GUI.SetNextControlName("bn"); string a = GUI.TextField(new Rect(x + 150, y + 142, 330, 50), bName, Game.NameMax, field);
        Label(x + 36, y + 218, 120, 40, "系名", txt, Gold); GUI.SetNextControlName("bc"); string b = GUI.TextField(new Rect(x + 150, y + 210, 330, 50), bClan, Game.NameMax, field); if (Web.On && !Web.App) { if (GUI.Button(new Rect(x + 494, y + 270, 110, 44), "打名字", btn)) { a = Web.Ask(Lang.T("你的名字（最多八個字）"), a); b = Web.Ask(Lang.T("你的系名、軍名（最多八個字）"), b); GUI.FocusControl(null); } } if (b != bClan) bDirty = true; bName = a; bClan = b;
        if (GUI.Button(new Rect(x + 494, y + 142, 110, 50), "換一個", btn)) { bName = Lang.T(Pick1(Sur) + Pick1(Giv)); GUI.FocusControl(null); } if (GUI.Button(new Rect(x + 494, y + 210, 110, 50), "換一個", btn)) { bClan = Lang.T(Pick1(Clans)); bDirty = true; GUI.FocusControl(null); }
        Box(x + 640, y + 142, 12, 440, new Color(.42f, .3f, .2f)); GUI.DrawTextureWithTexCoords(new Rect(x + 652, y + 150, 470, 294), Banner.Tex(0), new Rect(0, 0, .5f, 1)); Label(x + 652, y + 456, 470, 40, Game.Clean(bClan, Game.DefaultClan) + "　" + Game.Clean(bName, "無名氏"), Center(txt), Gold); txt.alignment = TextAnchor.UpperLeft;
        Label(x + 36, y + 290, 200, 34, "旗面樣式", txt, Gold);
        for (int i = 0; i < Banner.Pattern.Length; i++) { var r = new Rect(x + 36 + i % 4 * 138, y + 330 + i / 4 * 56, 130, 48); if (GUI.Button(r, Banner.Pattern[i], btn)) { bFlag[0] = i; bDirty = true; } if (bFlag[0] == i) Box(r.x, r.y, 5, r.height, Gold); }
        for (int k = 1; k <= 2; k++)
        {
            float cy = y + 462 + (k - 1) * 84; Label(x + 36, cy, 300, 34, k == 1 ? "主色" : "副色", txt, Gold);
            for (int i = 0; i < Banner.Colors.Length; i++) { var r = new Rect(x + 110 + i * 47, cy - 4, 40, 40); if (bFlag[k] == i) Box(r.x - 4, r.y - 4, 48, 48, Gold); else Box(r.x - 1, r.y - 1, 42, 42, new Color(1, 1, 1, .3f)); Box(r.x, r.y, 40, 40, Banner.Colors[i]); if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { bFlag[k] = i; bDirty = true; } }
        }
        if (GUI.Button(new Rect(x + 36, y + 626, 260, 48), bFlag[3] == 1 ? "旗上寫系名第一字：是" : "旗上寫系名第一字：否", btn)) { bFlag[3] ^= 1; bDirty = true; }
        if (GUI.Button(new Rect(x + 310, y + 626, 180, 48), "隨機旗幟", btn)) { bFlag[0] = UnityEngine.Random.Range(0, 8); bFlag[1] = UnityEngine.Random.Range(0, 10); bFlag[2] = (bFlag[1] + UnityEngine.Random.Range(1, 10)) % 10; bDirty = true; }
        if (GUI.Button(new Rect(x + 36, y + 716, 260, 56), "就用這面旗", btn)) { BrandDone(bName, bClan, bFlag); return; }
        if (GUI.Button(new Rect(x + 310, y + 716, 180, 56), brandFirst ? "以後再說" : "取消", btn)) { Close(); return; }
        Label(x + 510, y + 730, 640, 34, "之後可以按 I 打開資料庫，選「名號與旗幟」再改", small, new Color(1, 1, 1, .6f));
    }
}