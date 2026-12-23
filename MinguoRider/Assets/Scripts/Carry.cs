using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>玩家昏倒後，隊友把他扛起來往最近的友好城池逃；扛的人倒了就換人接手，沒人接手才會被俘。</summary>
public partial class Game
{
    public Npc carrier; public bool lifted; public Site refuge; Vector3 downAt; readonly HashSet<Npc> hunters = new HashSet<Npc>();
    public bool Carried => Down && lifted && carrier && !carrier.dead;
    public bool IsCarrier(Npc n) => Down && carrier == n;
    /// <summary>追兵全部倒下或潰逃，才算打贏；只是甩掉不算。</summary>
    bool HuntersGone => hunters.All(n => !n || n.dead || n.routed);

    void CarryReset() { carrier = null; lifted = false; refuge = null; hunters.Clear(); downAt = Player.I.transform.position; }

    /// <summary>最近的友好城池；附近一座都沒有就找村莊。</summary>
    Site FindRefuge()
    {
        var at = Player.I.transform.position; int isle = World.Isle(at.x, at.z);
        return World.Sites.Where(s => s.isle == isle && Shelter(s)).OrderBy(s => Flat(s.Pos, at) + (s.Capturable ? 0 : 600) + (FoeNear(s.Pos) ? 4000 : 0) + (battle != null && Flat(s.Pos, battle.pos) < 200 ? 3000 : 0)).FirstOrDefault();
    }

    void CarryTick()
    {
        var p = Player.I; if (carrier && !carrier.dead && !carrier.routed) { if (refuge == null || !Shelter(refuge)) refuge = FindRefuge(); return; }
        bool again = lifted; if (lifted) p.LieDown(); lifted = false; var at = p.transform.position;
        carrier = downList.Where(n => n && !n.dead && !n.onWall && !n.posting && !n.Climbing && !n.aboard && !n.routed && n.site == null && Flat(n.transform.position, at) < 80).OrderBy(n => (n.fac == Fac.Player ? 0 : 60) + Flat(n.transform.position, at) / (n.Mounted ? 1.5f : 1)).FirstOrDefault();
        if (!carrier) return; refuge = FindRefuge(); p.watch = carrier; if (again) HUD.Toast($"{NameOf(carrier)}接手把你扛起來");
    }

    static string NameOf(Npc n) => n.hero != null ? n.hero.name : n.title ?? "一名弟兄";
    public void LiftUp(Npc n) { if (lifted || carrier != n) return; lifted = true; Player.I.watch = n; HUD.Toast($"{NameOf(n)}把你扛了起來" + (refuge != null ? $"，往{refuge.name}撤退！" : "，撤退！")); Sfx.Play("whistle", n.transform.position, .5f); }

    void Escape()
    {
        string who = carrier ? NameOf(carrier) : "弟兄們"; Rescue(refuge ?? FindRefuge(), who);
    }
}

public partial class Npc
{
    void CarryThink()
    {
        target = null; errand = null; aiming = blocking = false; var g = Game.I; var pl = Player.I.transform.position;
        if (!g.lifted) { if (Flat2(pl - transform.position) < (Mounted ? 3 : 2)) g.LiftUp(this); else if (World.OnNav(pl, 5, out var a)) Go(a, Mounted ? 10 : 6.4f); return; }
        if (g.refuge != null && World.OnNav(g.refuge.Pos + Vector3.right * 4, 12, out var b)) Go(b, Mounted ? 9 : 6); else Halt();
    }
    /// <summary>肩膀（或馬背）的位置。</summary>
    public Vector3 Shoulder => transform.position + Vector3.up * (Mounted ? 1.5f : 1.42f) + (Mounted ? transform.forward * .55f : Vector3.zero);
}

public partial class Player
{
    /// <summary>橫趴在隊友肩上，跟著他走。</summary>
    void CarryPose()
    {
        if (!Game.I.Carried) return; var c = Game.I.carrier; cc.enabled = false; var r = Quaternion.Euler(0, c.transform.eulerAngles.y + 90, 0);
        transform.SetPositionAndRotation(c.Shoulder + r * Vector3.forward * .95f, r);
    }
    public void LieDown() { var p = transform.position; if (World.OnNav(new Vector3(p.x, World.H(p.x, p.z), p.z), 6, out var q)) p = q; transform.position = p; }
}