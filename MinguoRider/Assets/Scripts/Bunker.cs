using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>碉堡：子彈打不穿，守軍躲在裡面從射口開槍；繞到背後的門，或用手榴彈、炸藥包、砲把它炸掉。</summary>
public partial class Bunker : MonoBehaviour
{
    public static readonly List<Bunker> All = new List<Bunker>(); public static int Blown; public Site site; public bool big; public float hp; public bool Broken => hp <= 0; GameObject ruin; public readonly List<Npc> men = new List<Npc>(); static float tick; static Site told;
    public int belt=150; public float reloadAt;
    public float MaxHp => big ? 1100 : 600; public Vector3 Door => transform.TransformPoint(big ? new Vector3(2.4f, .1f, -6.4f) : new Vector3(0, .1f, -4.2f)); float Size => big ? 4.2f : 3;
    // 位置與面向，都是碉堡自己的座標；最後兩個大碉堡的位置在屋頂
    static readonly Vector3[] Small = { new Vector3(1.4f, .06f, 1.25f), new Vector3(-1.4f, .06f, 1.25f) }, Large = { new Vector3(1.9f, .06f, 2.8f), new Vector3(-1.9f, .06f, 2.8f), new Vector3(2.8f, .06f, 0), new Vector3(-2.8f, .06f, 0), new Vector3(2, 3.04f, 3.1f), new Vector3(-2, 3.04f, 3.1f) };
    public int Posts => (big ? Large : Small).Length;

    public static Bunker Make(GameObject go, Site s, bool big) { var b = go.AddComponent<Bunker>(); b.site = s; b.big = big; b.hp = b.MaxHp; All.Add(b); b.Mount(); return b; }
    void OnDestroy() => All.Remove(this);
    public void Restore() { belt=150; reloadAt=0; hp = MaxHp; men.Clear(); if (ruin) Destroy(ruin); ruin = null; gameObject.SetActive(true); gunner = null; Mount(); }

    public void Man(Npc n, int k)
    {
        var q = (big ? Large : Small)[k]; var face = big && (k == 2 || k == 3) ? new Vector3(Mathf.Sign(q.x), 0, 0) : Vector3.forward;
        n.Post(transform.TransformPoint(q), k, transform.TransformDirection(face)); n.wander = 0; n.bunker = this; men.Add(n);
    }
    /// <summary>據點載入時：碉堡修好，先把機槍堡站滿一個人，再依序補其他位置，留四個人在外面巡邏。</summary>
    public static void Garrison(Site s)
    {
        var bs = All.Where(b => b.site == s).ToList(); if (bs.Count == 0) return; foreach (var b in bs) b.Restore();
        var free = s.garrison.Where(n => n && !n.dead && !n.follower && !n.Mounted && !n.onWall && n.role == Role.None && !(n.w != null && (n.w.flame || n.w.lob))).OrderBy(n => n.w != null && n.w.kind == 2 ? 0 : 1).ToList(); int can = free.Count - 4, guns = 0;
        for (int k = 0; k < 6; k++) foreach (var b in bs) { if (can <= 0) return; if (k >= b.Posts) continue; var n = free[0]; free.RemoveAt(0); can--; b.Man(n, k); if (k == 0 && !b.big && guns++ % 2 == 0) { b.gunner = n; n.Arm(s.owner == Fac.Japan ? Weapon.All.First(x => x.model == "Type11") : Weapon.All[Weapon.Mg]); } }
    }

    /// <summary>圍攻的人站的位置：射口外十來公尺。</summary>
    public Vector3 Near(Vector3 from) { var d = from - transform.position; d.y = 0; return World.OnNav(transform.position + d.normalized * 13, 5, out var p) ? p : from; }
    bool Foe(Actor from) { if (from == null) return true; foreach (var n in men) if (n && !n.dead && Game.Hostile(from, n)) return true; return false; }
    /// <summary>爆炸波及：離牆越近傷越重。</summary>
    public static void Shock(Vector3 p, float r, float power, Actor from)
    {
        if (All.Count == 0 || power <= 0) return;
        foreach (var b in All.ToArray()) { if (b.Broken) continue; var q = b.transform.InverseTransformPoint(p); if (q.y < -2 || q.y > 6) continue; q.y = 0; float d = Mathf.Max(0, q.magnitude - b.Size); if (d > r * .5f || !b.Foe(from)) continue; b.Hit(power * (1 - .7f * d / (r * .5f)), from); }
    }
    public void Hit(float d, Actor from)
    {
        if (Broken) return; hp -= d; Art.Puff(transform.position + Vector3.up * 2.4f, new Color(.6f, .58f, .53f, .8f), 14, 1.2f, 4, 1); if (hp > 0) return;
        hp = 0; Blown++; var p = transform.position; Sfx.Play("boom", p, 1); Art.Puff(p + Vector3.up * 1.5f, new Color(1, .55f, .15f, .9f), 30, 2.4f, 8, .6f); Art.Puff(p + Vector3.up * 2, new Color(.3f, .28f, .26f, .85f), 40, 3.4f, 6, 3);
        foreach (var n in men.ToArray()) if (n && !n.dead) { n.bunker = null; n.Damage(9999, from, n.Chest, Vector3.up); } men.Clear();
        gameObject.SetActive(false); ruin = World.I.Put("BunkerRuin", p.x, p.z, transform.eulerAngles.y, 0, true); ruin.transform.localScale = Vector3.one * (big ? 1.45f : 1); if (Vector3.Distance(p, Player.I.transform.position) < 150) HUD.Toast("碉堡炸毀了！");
    }

    public static void Tick()
    {
        if (All.Count == 0 || Time.time < tick) return; tick = Time.time + .7f; var pl = Player.I; if (pl.dead) return;
        foreach (var b in All) if (!b.Broken && b.site != told && (b.transform.position - pl.transform.position).sqrMagnitude < 65 * 65 && b.Foe(pl)) { told = b.site; HUD.Toast("前面有敵軍碉堡，子彈打不穿。繞到後門，或用手榴彈、炸藥包、砲炸掉它"); break; }
        if (told != null && Vector3.Distance(told.Pos, pl.transform.position) > 260) told = null;
    }
}
