using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

/// <summary>攻城時關上的城門：擋人也擋子彈，耐久打完才會倒下。本物件的 +Z 朝城外。</summary>
public class SiegeGate : MonoBehaviour
{
    public const float Full = 4500;
    public float hp = Full; public bool Broken => hp <= 0;
    readonly List<Transform> leaf = new List<Transform>(); NavMeshObstacle ob; float fall = -1;

    public static SiegeGate Make(Vector3 at, Vector3 dir, float hp)
    {
        var g = new GameObject("SiegeGate").AddComponent<SiegeGate>(); g.transform.SetPositionAndRotation(at, Quaternion.LookRotation(dir)); g.hp = hp;
        foreach (int s in new[] { -1, 1 })
        {
            var hinge = new GameObject("Leaf").transform; hinge.SetParent(g.transform, false); hinge.localPosition = new Vector3(s * 1.48f, -.05f, .6f); g.leaf.Add(hinge);
            Part(hinge, new Vector3(0, 2.75f, 0), new Vector3(2.93f, 5.5f, .26f), new Color(.36f, .17f, .1f), true);
            foreach (float y in new[] { .7f, 2.4f, 4.1f }) Part(hinge, new Vector3(0, y, .15f), new Vector3(2.9f, .2f, .06f), new Color(.17f, .17f, .18f), false);      // 鐵箍與門釘
            for (int i = 0; i < 4; i++) for (int j = 0; j < 2; j++) Part(hinge, new Vector3(-1.05f + i * .7f, 1.55f + j * 1.7f, .16f), new Vector3(.17f, .17f, .1f), new Color(.72f, .55f, .22f), false);
        }
        g.ob = g.gameObject.AddComponent<NavMeshObstacle>(); g.ob.shape = NavMeshObstacleShape.Box; g.ob.center = new Vector3(0, 2, .6f); g.ob.size = new Vector3(7, 6, 1); g.ob.carving = true; g.ob.carveOnlyStationary = false;
        if (hp <= 0) g.Break(true);
        return g;
    }

    static void Part(Transform p, Vector3 at, Vector3 size, Color c, bool solid)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Cube); q.layer = Art.StaticLayer; if (!solid) DestroyImmediate(q.GetComponent<Collider>());
        q.transform.SetParent(p, false); q.transform.localPosition = at; q.transform.localScale = size; Art.Tint(q, c);
    }

    /// <summary>攻方各人的位置：近戰貼著門，手槍在前、步槍在後。</summary>
    public Vector3 Spot(int slot, Weapon w)
    {
        bool gun = w != null && w.ranged; int wide = gun ? 7 : 4; float x = (slot % wide - (wide - 1) / 2f) * 1.45f, z = gun ? (w.kind == 2 ? 17 : 12) + slot / wide * 2.2f : 2 + slot / wide % 4 * 1.5f;
        var p = transform.TransformPoint(x, 0, z); p.y = World.H(p.x, p.z); return p;
    }
    public Vector3 AimAt => transform.TransformPoint(Random.Range(-1.6f, 1.6f), Random.Range(.8f, 3), .7f);

    public void Hit(float d, Vector3 at)
    {
        if (Broken) return; hp -= d; Art.Puff(at, new Color(.45f, .3f, .18f, .8f), 4, .2f, 1.6f, .5f); if (Random.value < .5f) Sfx.Play("hit", at, .5f);
        if (hp <= 0) Break(false);
    }

    void Break(bool quiet)
    {
        hp = 0; fall = quiet ? 1 : 0; ob.enabled = false; foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        if (quiet) { Lay(1); return; }
        var p = transform.position + Vector3.up * 2; Sfx.Play("boom", p); Art.Puff(p, new Color(.5f, .42f, .32f, .8f), 30, 1.8f, 5, 1.8f); HUD.Toast("城門被攻破了！"); Game.I.Breached();
    }

    void Update() { if (fall < 0 || fall >= 1) return; fall = Mathf.Min(1, fall + Time.deltaTime * 1.3f); Lay(fall * fall); }
    void Lay(float k) { foreach (var l in leaf) l.localRotation = Quaternion.Euler(-88 * k, l.localPosition.x * 5 * k, 0); }
}

public partial class Game
{
    public readonly List<SiegeGate> gates = new List<SiegeGate>(); const int WallMen = 8;
    /// <summary>城門全部完好，城內城外不通。</summary>
    public bool Shut => gates.Count > 0 && gates.All(g => g && !g.Broken);
    public SiegeGate MainGate => gates.Count > 0 ? gates[0] : null;
    /// <summary>守城的一方打不壞自己的門。</summary>
    public bool MayBreach(Actor a) => battle != null && (a is Npc n && !n.follower ? n.fac == battle.a : battle.side != 1);
    static bool Walled(Battle g) => g != null && g.site != null && g.site.kind == SiteKind.Town;

    void CloseGates(Battle g)
    {
        OpenGates(); if (!Walled(g)) return;
        foreach (var d in new[] { Vector3.forward, Vector3.right, Vector3.left }.OrderByDescending(k => Vector3.Dot(k, g.dir)))
            gates.Add(SiegeGate.Make(World.At(g.pos.x + d.x * 60, g.pos.z + d.z * 60), d, gates.Count == 0 ? g.gateHp : SiegeGate.Full));
        if (Shut) ManWall(g);
    }

    void OpenGates() { foreach (var g in gates) if (g) Destroy(g.gameObject); gates.Clear(); }

    /// <summary>城牆頂上的位置；o 是離城門的橫向距離。</summary>
    public static bool WallTop(Site s, Vector3 dir, float o, out Vector3 p)
    {
        p = s.Pos + dir * 59.9f + Vector3.Cross(Vector3.up, dir) * o; bool ok = Physics.Raycast(new Vector3(p.x, s.Pos.y + 16, p.z), Vector3.down, out var h, 20, Art.StaticMask) && h.point.y > s.Pos.y + 3.5f; if (ok) p = h.point; return ok;
    }

    /// <summary>守軍優先挑步兵上城牆，不夠時騎兵下馬；倒下的由城內的人補上。</summary>
    void ManWall(Battle g)
    {
        var up = g.ub.Where(n => n && !n.dead && n.onWall).ToList(); var free = g.ub.Where(n => n && !n.dead && !n.onWall).OrderBy(n => (n.Mounted ? 2 : 0) + (n.w.kind == 2 ? 0 : 1)).ToList();
        for (int i = 0; i < WallMen && free.Count > 0; i++)
        {
            if (up.Any(n => n.slot == i)) continue;
            if (!WallTop(g.site, g.dir, (i % 2 == 0 ? 1 : -1) * (10.5f + i / 2 * 3.1f), out var p)) continue;
            free[0].Post(p, i, g.dir); free.RemoveAt(0);
        }
    }

    /// <summary>城門關著時的部署：攻方打門、壓制城牆；守方補滿城牆。</summary>
    void SiegeOrders(Battle g)
    {
        int gun = 0, blade = 0; foreach (var n in g.side == 0 ? g.ua.Concat(party.Where(u => u && !u.dead && order == 2 && Flat(u.transform.position, MainGate.transform.position) < 140)) : g.ua) { n.gate = MainGate; n.slot = n.w != null && n.w.ranged ? gun++ : blade++; }
        ManWall(g);
    }

    public void Breached()
    {
        if (battle == null) return; if (MainGate) battle.gateHp = MainGate.hp; int i = 0;
        foreach (var n in battle.ub) if (n && !n.dead && n.onWall) n.Unpost(battle.dir, i++ * .25f);
        battle.wave = 0;
    }

    /// <summary>攻城戰時玩家在城牆邊可以上下城牆。</summary>
    public string WallUse(out System.Action use)
    {
        use = null; if (!Walled(battle) || !battle.live) return null; var pl = Player.I; var s = battle.site; var q = pl.transform.position - s.Pos;
        bool x = Mathf.Abs(q.x) > Mathf.Abs(q.z); var d = x ? Vector3.right * Mathf.Sign(q.x) : Vector3.forward * Mathf.Sign(q.z); float depth = Vector3.Dot(q, d), o = Vector3.Dot(q, Vector3.Cross(Vector3.up, d));
        if (q.y > 4 && depth > 58 && depth < 62) { if (!World.OnNav(s.Pos + d * 55 + Vector3.Cross(Vector3.up, d) * o, 6, out var down)) return null; use = () => pl.Place(down); return "[F] 下城牆"; }
        if (q.y > 3 || depth < 51 || depth > 59.5f) return null;
        o = Mathf.Sign(o) * Mathf.Clamp(Mathf.Abs(o), 9, 55); if (!WallTop(s, d, o, out var up)) return null; use = () => pl.Place(up); return "[F] 上城牆";
    }
}
