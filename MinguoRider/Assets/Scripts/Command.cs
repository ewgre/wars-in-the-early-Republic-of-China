using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>戰場指揮：把部下分成步兵、槍兵、騎兵三隊，各自下命令。按 F1 打開棋盤。</summary>
public partial class Game
{
    public const int Follow = 0, Hold = 1, Charge = 2, GoTo = 3, Guard = 4, Front = 5, Left = 6, Right = 7;
    public static readonly string[] OrderName = { "跟在我後面", "原地固守", "衝鋒", "前往指定位置", "圍著我保護", "走在我前面", "守我左翼", "守我右翼" }, SquadName = { "步兵", "槍兵", "騎兵" };
    public readonly int[] mode = new int[3], squadN = new int[3]; public readonly Vector3[] spot = new Vector3[3], spotDir = new Vector3[3], squadAt = new Vector3[3]; readonly Vector3?[] foeAt = new Vector3?[3]; float regroupAt = -1, faceYaw;
    /// <summary>三隊同一道命令時的命令；不一致時是 -1。設定時三隊一起改。</summary>
    public int order { get => mode[0] == mode[1] && mode[1] == mode[2] ? mode[0] : -1; set { for (int i = 0; i < 3; i++) mode[i] = value; } }
    public static int SquadOf(Npc n) => n.Mounted ? 2 : n.w != null && n.w.ranged ? 1 : 0;

    /// <summary>隊形的前方：你看的方向。小幅轉頭不算，免得部下跟著鏡頭跑來跑去。</summary>
    Vector3 Ahead => Quaternion.Euler(0, faceYaw, 0) * Vector3.forward;

    /// <summary>重新編隊：誰在哪一隊、排第幾、隊伍在哪裡、最近的敵人在哪個方向。</summary>
    public void Regroup(bool now = false)
    {
        if (!now && Time.time < regroupAt) return; regroupAt = Time.time + .6f; if (now || Mathf.Abs(Mathf.DeltaAngle(faceYaw, Player.I.CamYaw)) > 35) faceYaw = Player.I.CamYaw; for (int i = 0; i < 3; i++) { squadN[i] = 0; squadAt[i] = Vector3.zero; foeAt[i] = null; } Npc any = null;
        foreach (var n in party) { if (!n || n.dead) continue; int k = SquadOf(n); n.squadId = k; n.rank = squadN[k]++; squadAt[k] += n.transform.position; any = n; } if (!any) return;
        var best = new[] { 260f, 260f, 260f }; for (int i = 0; i < 3; i++) if (squadN[i] > 0) squadAt[i] /= squadN[i];
        foreach (var a in Actor.All) if (a is Npc e && !e.dead && !e.follower && e.w != null && e.fac != Fac.Civil && !e.onWall && Hostile(any, e)) for (int i = 0; i < 3; i++) if (squadN[i] > 0) { float d = Flat(e.transform.position, squadAt[i]); if (d < best[i]) { best[i] = d; foeAt[i] = e.transform.position; } }
    }

    /// <summary>下命令：mask 的第 0、1、2 位元代表步兵、槍兵、騎兵。</summary>
    public void Command(int mask, int m, Vector3? at = null)
    {
        Regroup(true); var pl = Player.I.transform.position; int busy = 0; for (int i = 0; i < 3; i++) if ((mask >> i & 1) != 0 && squadN[i] > 0) busy++; int j = 0;
        for (int i = 0; i < 3; i++)
        {
            if ((mask >> i & 1) == 0) continue; mode[i] = m; if (m != GoTo || !at.HasValue) continue; var d = at.Value - pl; d.y = 0; spotDir[i] = d.sqrMagnitude > 9 ? d.normalized : Ahead; var side = new Vector3(spotDir[i].z, 0, -spotDir[i].x);
            spot[i] = at.Value; if (busy > 1 && squadN[i] > 0) spot[i] += i == 2 ? side * 14 : spotDir[i] * (j++ == 0 ? 4 : -5);      // 幾隊一起去時，步兵在前、槍兵在後、騎兵在側面
        }
        foreach (var n in party) if (n) n.Rethink(); string who = mask == 7 ? "全軍" : string.Join("、", Enumerable.Range(0, 3).Where(i => (mask >> i & 1) != 0).Select(i => SquadName[i])); HUD.Toast($"{who}：{OrderName[m]}！"); Sfx.Play("whistle", pl, .4f);
    }

    /// <summary>這名部下現在該站的位置；衝鋒是朝敵人推進，固守沒有位置。</summary>
    public Vector3? Post(Npc n, int m)
    {
        var c = Player.I.transform.position; Vector3 fw = Ahead, rt = new Vector3(fw.z, 0, -fw.x); int k = n.rank, all = Mathf.Max(1, squadN[n.squadId]), wide = Wide(all); float col = (k % wide - (wide - 1) / 2f) * 2, row = k / wide * 2.2f;
        switch (m)
        {
            case Charge: if (foeAt[n.squadId].HasValue) { var f = foeAt[n.squadId].Value; var d = f - n.transform.position; d.y = 0; d.Normalize(); return f + new Vector3(d.z, 0, -d.x) * col; } return c + fw * (16 - row + (n.squadId == 0 ? 5 : 0)) + rt * col;
            case GoTo: { var d = spotDir[n.squadId]; return spot[n.squadId] + new Vector3(d.z, 0, -d.x) * col - d * row; }
            case Guard: { int i = party.IndexOf(n), total = Mathf.Max(1, party.Count), per = Mathf.Min(12, total), ring = i / 12; float a = (i % 12) * 2 * Mathf.PI / per + ring * .26f; return c + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (4 + ring * 2.4f); }
            case Front: return c + fw * ((n.squadId == 0 ? 17 : n.squadId == 1 ? 12 : 15) - row * .5f) + rt * (col + (n.squadId == 2 ? 12 : 0));
            case Left: case Right: { float s = m == Left ? -1 : 1; return c + rt * s * (9 + row + n.squadId * 5) + fw * (col + 2); }
        }
        return null;
    }
}

public partial class Npc
{
    /// <summary>所屬的隊（0 步兵 1 槍兵 2 騎兵）與隊裡的順位。</summary>
    public int squadId, rank;
    public void Rethink() { think = Random.Range(0, .25f); }
    float Gap(Vector3 p) => new Vector2(p.x - transform.position.x, p.z - transform.position.z).magnitude;

    /// <summary>還沒走到指定位置：先專心趕路，只理會衝到面前的敵人。</summary>
    bool Marching(int m)
    {
        if (m < Game.GoTo) return false; var p = Game.I.Post(this, m); if (!p.HasValue || Gap(p.Value) < (m == Game.GoTo ? 5 : 26)) return false;
        target = Search(9); if (target) return true; ToPost(p.Value); return true;
    }
    void ToPost(Vector3 p)
    {
        float d = Gap(p); if (d > 1.6f && World.OnNav(p, 6, out var s)) Go(s, d > 12 ? (Mounted ? 13 : 7.5f) : d > 5 ? 5.2f : 2.8f); else Halt();
    }
}

public partial class HUD
{
    bool cmd; int cmdPick = 7; float cmdCell = 12, cmdYaw; Vector3 cmdMid; const int CmdN = 13; const float CmdS = 845;
    public static readonly Color[] SquadC = { new Color(.45f, .75f, 1), new Color(.55f, 1, .55f), new Color(1, .75f, .35f) };
    public static bool CommandOpen => I.cmd;
    public static void OpenCommand() { if (!Game.I.party.Any(n => n && !n.dead)) { Toast("你還沒有部下可以指揮"); return; } Shut(); Game.I.Regroup(true); I.cmd = true; I.dragSq = -1; I.cmdYaw = Player.I.CamYaw; I.Center(); }
    void Center() => cmdMid = Player.I.transform.position + Quaternion.Euler(0, cmdYaw, 0) * Vector3.forward * cmdCell * 3;      // 自己放在棋盤下方，前面看得比較遠
    /// <summary>棋盤第幾欄、第幾列（從左下算起）的格子中心在世界的哪裡。</summary>
    public static Vector3 CmdCell(int x, int y) => I.cmdMid + Quaternion.Euler(0, I.cmdYaw, 0) * new Vector3((x - (CmdN - 1) / 2f) * I.cmdCell, 0, (y - (CmdN - 1) / 2f) * I.cmdCell);

    void CommandPanel(Player p, Game g)
    {
        float x0 = W / 2 - 690, y0 = 130, cs = CmdS / CmdN, half = cmdCell * CmdN / 2; var ev = Event.current; var area = new Rect(x0, y0, CmdS, CmdS); var inv = Quaternion.Euler(0, -cmdYaw, 0);
        Vector2 To(Vector3 q) { var d = inv * (q - cmdMid); return new Vector2(x0 + CmdS / 2 + d.x / half * CmdS / 2, y0 + CmdS / 2 - d.z / half * CmdS / 2); }
        bool In(Vector2 v) => v.x > x0 + 4 && v.x < x0 + CmdS - 4 && v.y > y0 + 4 && v.y < y0 + CmdS - 4;
        if (ev.type == EventType.ScrollWheel && area.Contains(ev.mousePosition)) { cmdCell = Mathf.Clamp(cmdCell + (ev.delta.y > 0 ? 4 : -4), 8, 24); Center(); ev.Use(); }
        Box(0, 0, W, H, new Color(0, 0, 0, .45f)); Box(x0 - 30, 40, 1440, 990, new Color(Ink.r, Ink.g, Ink.b, .97f)); Box(x0 - 30, 40, 6, 990, Red); Label(x0, 54, 400, 60, "戰場指揮", big, Gold); Label(x0 + 230, 72, 1000, 34, "拖棋子或木旗到格子，就會插旗派他們過去　　滾輪縮放　[F1] 關閉", txt, Paper);
        if (ev.type == EventType.Repaint)
        {
            mapMat.SetVector("_View", new Vector4(((cmdMid.x - World.MidX) / World.HalfX + 1) / 2, (cmdMid.z / World.HalfZ + 1) / 2, half / World.HalfZ / 2, cmdYaw * Mathf.Deg2Rad)); mapMat.SetFloat("_Asp", World.HalfZ / World.HalfX);
            var keep = GUI.matrix; float k0 = Screen.height / 1080f; bool srgb = GL.sRGBWrite; GUI.matrix = Matrix4x4.identity; GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear; Graphics.DrawTexture(new Rect(x0 * k0, y0 * k0, CmdS * k0, CmdS * k0), World.MapTex, mapMat); GL.sRGBWrite = srgb; GUI.matrix = keep;
        }
        int hx = Mathf.FloorToInt((ev.mousePosition.x - x0) / cs), hy = CmdN - 1 - Mathf.FloorToInt((ev.mousePosition.y - y0) / cs); bool over = area.Contains(ev.mousePosition);
        for (int i = 0; i < CmdN; i++) for (int j = 0; j < CmdN; j++) { bool hot = over && i == hx && j == hy; Box(x0 + i * cs + 1, y0 + (CmdN - 1 - j) * cs + 1, cs - 2, cs - 2, hot ? new Color(1, .85f, .3f, .5f) : (i + j) % 2 == 0 ? new Color(0, 0, 0, .28f) : new Color(1, 1, 1, .10f)); }
        // 棋子：敵軍、友軍、自己人
        void Dot(Vector3 q, Color c, float z) { var v = To(q); if (!In(v)) return; Box(v.x - z / 2 - 1, v.y - z / 2 - 1, z + 2, z + 2, new Color(0, 0, 0, .8f)); Box(v.x - z / 2, v.y - z / 2, z, z, c); }
        foreach (var s in World.Sites) { var v = To(s.Pos); if (In(v)) Label(v.x - 100, v.y - 15, 200, 30, s.name, center, Gold); }
        foreach (var a in Actor.All) if (a is Npc n && !n.dead && n.w != null) { if (n.follower) Dot(n.transform.position, SquadC[Game.SquadOf(n)], 8); else if (Game.Hostile(n, p)) Dot(n.transform.position, new Color(1, .2f, .15f), 9); else if (n.ally) Dot(n.transform.position, Color.white, 7); }
        var chip = Chips(To); for (int i = 0; i < 3; i++)
        {
            if (g.squadN[i] == 0) continue; var a = chip[i];
            if (g.mode[i] == Game.GoTo) { var b = To(g.spot[i]); for (float t = 0; t < 1; t += .05f) { var q = Vector2.Lerp(a, b, t); if (In(q)) Box(q.x - 2, q.y - 2, 4, 4, SquadC[i]); } if (In(b)) { FlagIcon(b, i); } }
            if (!In(a)) continue; bool on = (cmdPick >> i & 1) != 0; Box(a.x - 27, a.y - 27, 54, 54, on ? Gold : Ink); Box(a.x - 23, a.y - 23, 46, 46, new Color(.16f, .1f, .07f)); center.fontSize = 28; Label(a.x - 27, a.y - 24, 54, 40, "步槍騎"[i].ToString(), center, SquadC[i]); center.fontSize = 22; Label(a.x - 40, a.y + 25, 80, 28, g.squadN[i].ToString(), center, Paper);
        }
        var me = To(p.transform.position); if (In(me)) Arrow(me, 34, p.transform.eulerAngles.y - cmdYaw);
        // 右側：選隊伍、下命令
        float bx = x0 + CmdS + 30, bw = 485, y = y0; bool B(float x, float yy, float w, string t, bool sel) { bool hit = GUI.Button(new Rect(x, yy, w, 46), t, btn); if (sel) Box(x, yy, 6, 46, Gold); return hit; }
        Label(bx, y, bw, 34, "選擇隊伍", txt, Gold); y += 40; if (B(bx, y, bw, $"全軍　{g.squadN.Sum()} 人", cmdPick == 7)) cmdPick = 7; y += 52;
        for (int i = 0; i < 3; i++) { if (B(bx, y, bw, $"{Game.SquadName[i]}　{g.squadN[i]} 人　　{(g.squadN[i] > 0 ? Game.OrderName[g.mode[i]] : "—")}", cmdPick == 1 << i)) cmdPick = 1 << i; y += 52; }
        y += 18; Label(bx, y, bw, 34, "下命令", txt, Gold); y += 40; foreach (int m in new[] { Game.Charge, Game.Front, Game.Follow, Game.Guard, Game.Left, Game.Right, Game.Hold }) { bool sel = Enumerable.Range(0, 3).Where(i => (cmdPick >> i & 1) != 0).All(i => g.mode[i] == m); if (B(bx, y, bw, Game.OrderName[m], sel)) g.Command(cmdPick, m); y += 52; }
        Label(bx, y + 14, bw, 100, "快捷鍵　B 插旗　F2 固守　F3 衝鋒　F4 歸隊\n紅點敵軍　白點友軍　彩色點是你的人", small, new Color(1, 1, 1, .7f));
        if (dragSq >= 0 && over) FlagIcon(ev.mousePosition, dragSq);
        if (ev.type == EventType.MouseDown && ev.button == 0 && over) { ClickBoard(ev.mousePosition, To); ev.Use(); }
        else if (ev.rawType == EventType.MouseUp && dragSq >= 0) { DropFlag(ev.mousePosition); if (ev.type == EventType.MouseUp) ev.Use(); }
    }

    /// <summary>三隊棋子在棋盤上的位置；靠太近時往旁邊排開，不互相蓋住。</summary>
    Vector2[] Chips(System.Func<Vector3, Vector2> to)
    {
        var g = Game.I; var l = new Vector2[3]; var used = new List<Vector2> { to(Player.I.transform.position) };
        for (int i = 0; i < 3; i++) { if (g.squadN[i] == 0) continue; var a = to(g.squadAt[i]); for (int k = 0; k < 6 && used.Any(u => Mathf.Abs(u.x - a.x) < 58 && Mathf.Abs(u.y - a.y) < 78); k++) a.x += 60; used.Add(a); l[i] = a; }
        return l;
    }

    void ClickBoard(Vector2 at, System.Func<Vector3, Vector2> to)
    {
        var g = Game.I; for (int i = 0; i < 3; i++) if (g.squadN[i] > 0 && ((Chips(to)[i] - at).magnitude < 27 || g.mode[i] == Game.GoTo && new Rect(to(g.spot[i]).x - 10, to(g.spot[i]).y - 48, 52, 54).Contains(at))) { cmdPick = 1 << i; dragSq = i; flagFrom = at; return; }      // 按住棋子或旗子：選那一隊，拖開就是派過去
        float x0 = W / 2 - 690, cs = CmdS / CmdN; SendTo(Mathf.FloorToInt((at.x - x0) / cs), CmdN - 1 - Mathf.FloorToInt((at.y - 130) / cs));
    }
    void DropFlag(Vector2 at) { int i = dragSq; dragSq = -1; if ((at - flagFrom).magnitude < 18) return; float x0 = W / 2 - 690, cs = CmdS / CmdN; int x = Mathf.FloorToInt((at.x - x0) / cs), y = CmdN - 1 - Mathf.FloorToInt((at.y - 130) / cs); if (x < 0 || y < 0 || x >= CmdN || y >= CmdN) return; cmdPick = 1 << i; SendTo(x, y); }
    /// <summary>棋盤上的小木旗：木桿、隊伍顏色的旗面和隊名。b 是桿腳。</summary>
    void FlagIcon(Vector2 b, int i) { Box(b.x - 4, b.y - 46, 8, 48, Ink); Box(b.x - 2, b.y - 45, 4, 46, new Color(.62f, .41f, .22f)); Box(b.x + 2, b.y - 46, 38, 29, Ink); Box(b.x + 3, b.y - 45, 35, 27, Color.Lerp(SquadC[i], Color.black, .4f)); small.alignment = TextAnchor.MiddleCenter; Label(b.x + 3, b.y - 46, 35, 28, SquadChar[i].ToString(), small, Paper); small.alignment = TextAnchor.UpperLeft; }
    /// <summary>測試用：模擬把第 i 隊的旗拖到某一格。</summary>
    public static void TestDrag(int i, int x, int y) { float cs = CmdS / CmdN; I.dragSq = i; I.flagFrom = Vector2.zero; I.DropFlag(new Vector2(I.W / 2 - 690 + (x + .5f) * cs, 130 + (CmdN - .5f - y) * cs)); }
    public static void PickSquad(int mask) => I.cmdPick = mask;
    public static void SendTo(int x, int y) { var q = CmdCell(x, y); if (!World.OnNav(World.At(q.x, q.z), I.cmdCell, out var p)) { Toast("那裡走不過去"); return; } Game.I.Command(I.cmdPick, Game.GoTo, p); }
}