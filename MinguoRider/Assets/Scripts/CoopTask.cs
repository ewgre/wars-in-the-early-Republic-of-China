using System.IO;
using UnityEngine;

/// <summary>好友房裡的任務：房主這邊算，目的地和進度傳給朋友，讓朋友也有路線；朋友自己走到也算數。</summary>
public static partial class Coop
{
    // ------------------------------------------------------------ 房主
    static Link taker;
    /// <summary>剛接下的任務是誰接的；房主自己接就是 null。</summary>
    public static void Taken() { taker = serving; }
    /// <summary>離目標最近的玩家在哪裡：房主或任何一位朋友。</summary>
    public static Vector3 Closest(Vector3 to)
    {
        var at = Player.I.transform.position; if (!Host) return at; float D(Vector3 a) { a -= to; a.y = 0; return a.sqrMagnitude; } float best = Player.I.dead ? 1e12f : D(at);
        foreach (var l in links) if (l.ready && l.body && !l.body.dead) { var p = l.body.transform.position; float d = D(p); if (d < best) { best = d; at = p; } } return at;
    }
    static void SendTask(Link l)
    {
        var g = Game.I; bool on = g.quest != Game.Quest.None; l.Send(Pack(M.Task, w => { w.Write((byte)(on ? 1 : 0)); if (!on) return; V(w, g.questPos); w.Write(g.questReward); w.Write(g.questText ?? ""); }));
    }
    /// <summary>任務是朋友接的：他也拿一份獎金。</summary>
    public static void PayTask(int pay) { var l = taker; taker = null; if (l != null && !l.dead && links.Contains(l)) l.Send(Pack(M.Task, w => { w.Write((byte)2); w.Write(pay); })); }

    // ------------------------------------------------------------ 朋友
    public static Vector3? TaskAt; public static string TaskText = ""; public static int TaskPay;
    static void NoTask() { TaskAt = null; TaskText = ""; TaskPay = 0; }
    static void ReadTask(BinaryReader r)
    {
        int k = r.ReadByte(); if (k == 0) { if (TaskAt.HasValue) { NoTask(); Game.I.PlanRoute(); } return; }
        if (k == 2) { int pay = Mathf.Clamp(r.ReadInt32(), 0, 6000); Cash += pay; Game.I.money += pay; HUD.Toast($"任務完成！獲得 {pay} 塊大洋"); Sfx.Play("coin", Player.I.transform.position); return; }
        var at = V(r); int prize = Mathf.Clamp(r.ReadInt32(), 0, 9999); string text = S(r, 160); bool fresh = !TaskAt.HasValue || (TaskAt.Value - at).sqrMagnitude > 900; TaskAt = at; TaskPay = prize; TaskText = text; if (fresh) Game.I.PlanRoute();
    }
}
