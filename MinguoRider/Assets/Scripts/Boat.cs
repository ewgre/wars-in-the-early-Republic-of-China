using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>漁村的帆船：全隊人馬一起上船，渡海到台灣或日本登陸。</summary>
public class Boat : MonoBehaviour
{
    public static readonly List<Boat> All = new List<Boat>();
    public const float DeckY = 1.22f; const float Bow = 10.5f, Side = 3;
    public Player helm; public Site port; public bool used, auto; public float speed; public Vector3 shore;      // shore：上船前站的地方，海上存檔就記在這裡
    public readonly List<Npc> crew = new List<Npc>(); readonly List<Horse> stock = new List<Horse>();
    Transform body; float steer, look; Vector3? land; float yaw, thrust, turn;

    public static Boat Make(Vector2 at, float yaw, Site port)
    {
        var go = new GameObject("Boat"); go.transform.SetPositionAndRotation(new Vector3(at.x, World.Water, at.y), Quaternion.Euler(0, yaw, 0)); var b = go.AddComponent<Boat>(); b.port = port; b.yaw = yaw;
        b.body = Art.Spawn("Junk", go.transform.position, yaw, go.transform).transform; Art.SetLayer(go, Art.VehicleLayer); All.Add(b); go.AddComponent<Wake>(); return b;
    }
    void OnDestroy() => All.Remove(this);

    /// <summary>海圖的盡頭。</summary>
    static bool Edge(Vector3 p) => Mathf.Abs(p.x - World.MidX) > World.HalfX - 14 || Mathf.Abs(p.z) > World.HalfZ - 14; float edgeTold = -99;
    static bool OnPier(Vector3 q) { foreach (var s in World.Sites) if (s.dock.HasValue) { var d = new Vector2(q.x, q.z) - s.dock.Value; float k = Vector2.Dot(d, s.sea); if (k > 0 && k < 45 && Mathf.Abs(d.x * s.sea.y - d.y * s.sea.x) < 3.4f) return true; } return false; }      // 不撞進棧橋
    /// <summary>船身四周都要有夠深的水。</summary>
    internal static bool Floats(Vector3 p, float yaw, float way = 0)
    {
        var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var r = new Vector3(f.z, 0, -f.x); if (Mathf.Abs(p.x - World.MidX) > World.HalfX - 12 || Mathf.Abs(p.z) > World.HalfZ - 12) return false;
        foreach (float k in new[] { -1f, 0, 1 }) foreach (float s in new[] { -1f, 1 }) { var q = p + f * (Bow * k) + r * (Side * s); if (World.Shore(q.x, q.z) > -5 || way != 0 && k == Mathf.Sign(way) && OnPier(q)) return false; }
        return true;
    }

    /// <summary>gas -1..1、turn -1..1；shift 張滿帆。</summary>
    public void Steer(float gas, float side, bool full) { thrust = gas * (full && gas > 0 ? 16 : 9); turn = side; }

    void Update()
    {
        float dt = Time.deltaTime; if (!helm) thrust = turn = 0;
        speed = Mathf.MoveTowards(speed, thrust < 0 ? Mathf.Max(thrust, -4) : thrust, dt * (Mathf.Abs(thrust) > Mathf.Abs(speed) ? 3.5f : 4.5f)); steer = Mathf.MoveTowards(steer, turn, dt * 2);
        if (Mathf.Abs(speed) > .02f || Mathf.Abs(steer) > .02f)
        {
            float ny = yaw + steer * dt * Mathf.Lerp(16, 34, Mathf.Abs(speed) / 9) * (speed < -.2f ? -1 : 1); var to = transform.position + Quaternion.Euler(0, ny, 0) * Vector3.forward * (speed * dt); to.y = World.Water;
            if (helm && Edge(to + (to - transform.position).normalized * 3) && Time.time - edgeTold > 12) { edgeTold = Time.time; HUD.Toast("再過去是外洋，船上的水和糧不夠，掉頭吧"); }
            if (Floats(to, ny, speed)) { transform.position = to; yaw = ny; }
            else if (Floats(transform.position, ny)) { yaw = ny; speed = Mathf.MoveTowards(speed, 0, dt * 14); }      // 擱淺：停下來，但還能掉頭或倒退
            else if (Floats(to, yaw, speed)) transform.position = to; else speed = Mathf.MoveTowards(speed, 0, dt * 14);
        }
        float t = Time.time, wave = .5f + Mathf.Abs(speed) * .05f; transform.position = new Vector3(transform.position.x, World.Water + Mathf.Sin(t * .9f) * .12f * wave, transform.position.z);
        transform.rotation = Quaternion.Euler(Mathf.Sin(t * .8f) * 1.3f * wave, yaw, Mathf.Sin(t * .63f + 1) * 1.9f * wave - steer * Mathf.Abs(speed) * .35f);
        if (Mathf.Abs(speed) > 3 && Random.value < dt * 14) Art.Puff(transform.TransformPoint(Random.Range(-1.5f, 1.5f), .1f, Bow * Mathf.Sign(speed)), new Color(.85f, .91f, .93f, .4f), 2, .7f, 1.6f, .9f);
        if (helm && (look -= dt) <= 0) { look = .25f; land = Spot(); }
    }

    public Vector3 HelmAt => transform.TransformPoint(0, DeckY, 5.2f);

    // ------------------------------------------------------------ 靠岸
    /// <summary>附近能下船的地方；在自己的碼頭邊就下到棧橋上。</summary>
    Vector3? Spot() => SpotFacing(Camera.main ? Camera.main.transform.forward : transform.forward);
    internal Vector3? SpotFacing(Vector3 face)
    {
        var me = transform.position;
        foreach (var s in World.Sites) if (s.dock.HasValue) { var e = s.PierAt(39); if (Vector2.Distance(e, new Vector2(me.x, me.z)) < 26 && World.OnNav(new Vector3(e.x, World.PierY, e.y), 1.5f, out var q) && q.y > World.Water + .4f) return q; }
        // 第一輪只找前方左右 45 度，另一岸再近也不搶走選擇。
        face.y = 0; face = face.sqrMagnitude < .01f ? transform.forward : face.normalized;
        for (int pass = 0; pass < 2; pass++)
        for (float r = 6; r <= 50; r += 4)
            for (int i = pass==0 ? 0 : 7; i < (pass==0 ? 7 : 24); i++)
            {
                var d = Quaternion.Euler(0, ((i + 1) / 2) * (i % 2 == 0 ? -15 : 15), 0) * face * r; float x = me.x + d.x, z = me.z + d.z; if (World.Shore(x, z) < 15) continue; float h = World.H(x, z);
                if (h > World.Water - .3f && World.OnNav(new Vector3(x, h, z), 3, out var q) && World.Shore(q.x, q.z) > 8 && Mathf.Abs(q.y - h) < 2) return q;
            }
        return null;
    }
    public Vector3? Landing { get { if (look < -1 || land == null) land = Spot(); return land; } }
    /// <summary>船頭、船尾或船舷離這個人多近。</summary>
    public float Gap(Vector3 p) { var l = transform.InverseTransformPoint(p); l.y = 0; l.x = Mathf.Max(0, Mathf.Abs(l.x) - Side); l.z = Mathf.Max(0, Mathf.Abs(l.z) - Bow); return l.magnitude; }

    static Vector3 Slot(int i) => new Vector3((i % 4 - 1.5f) * 1.15f, DeckY, 4.2f - i / 4 * 1.25f);

    public void Board(Player p, IEnumerable<Npc> men)
    {
        if (p.horse) p.Dismount(false); shore = p.transform.position; used = true; helm = p; look = 0; crew.Clear(); stock.Clear(); int i = 0;
        foreach (var n in men) { if (!n || n.dead) continue; n.Aboard(transform, Slot(i % 24), i >= 24); i++; crew.Add(n); }
        foreach (var h in Horse.All.Where(h => h && h.Mine && !h.rider && Vector3.Distance(h.transform.position, p.transform.position) < 70).Take(2).ToList()) { h.Stow(transform, new Vector3(stock.Count * 2 - 1, DeckY, 6.4f)); stock.Add(h); }
        p.TakeHelm(this);
    }

    /// <summary>全員下船。at 是登陸點，隊伍在後方列隊。</summary>
    public void Leave(Vector3 at)
    {
        var p = helm; helm = null; speed = 0; var d = at - transform.position; d.y = 0; d.Normalize(); var side = new Vector3(d.z, 0, -d.x); p.LeaveHelm(at); int i = 0, wide = Mathf.Min(12, Game.Wide(crew.Count));
        foreach (var n in crew)
        {
            if (!n) continue; var q = at + d * (1.5f + i / wide * 1.8f) + side * ((i % wide - (wide - 1) / 2f) * 1.6f); q.y = World.Ground(q + Vector3.up * 2); i++;
            if (!World.OnNav(q, 5, out var o) || World.Shore(o.x, o.z) < 8 && Vector3.Distance(o, at) > 12) o = at; n.Ashore(o);
        }
        foreach (var h in stock) if (h) h.Unstow(at + d * 4 + side * 4); crew.Clear(); stock.Clear();
    }
}

public partial class Player
{
    public Boat boat;
    public void TakeHelm(Boat b) { boat = b; cc.enabled = false; hitbox.enabled = false; aiming = blocking = false; wind = -1; velocity = Vector3.zero; yaw = b.transform.eulerAngles.y; }
    public void LeaveHelm(Vector3 at) { boat = null; hitbox.enabled = !dead; transform.SetPositionAndRotation(at + Vector3.up * .15f, Quaternion.Euler(0, yaw, 0)); dry = transform.position; cc.enabled = true; vy = 0; }
}

public partial class Game
{
    readonly List<Boat> spare = new List<Boat>();
    /// <summary>碼頭邊隨時有一艘船；開走後會再補一艘，玩家用過的船最多留三艘。</summary>
    public void BoatTick()
    {
        var p = Player.I.transform.position;
        foreach (var s in World.Sites)
        {
            if (!s.dock.HasValue) continue; var m = s.PierAt(49); var at = new Vector3(m.x, World.Water, m.y); float d = Flat(at, p); if (d > 300) continue;
            if (!Boat.All.Any(b => Flat(b.transform.position, at) < 30)) Boat.Make(m, Mathf.Atan2(s.sea.x, s.sea.y) * Mathf.Rad2Deg + 90, s);
        }
        foreach (var b in Boat.All.ToArray()) if (!b.used && Flat(b.transform.position, p) > 420) Destroy(b.gameObject);
        spare.Clear(); spare.AddRange(Boat.All.Where(b => b.used && !b.helm).OrderBy(b => Flat(b.transform.position, p))); for (int i = 3; i < spare.Count; i++) Destroy(spare[i].gameObject);
    }

    public void Board(Boat b)
    {
        if (Stars > 0) HUD.Toast("趁追兵還沒到，趕快開船"); var men = party.Where(n => n && !n.dead).ToList(); b.Board(Player.I, men);
        HUD.Toast(men.Count > 0 ? $"全隊 {men.Count} 人上船。方向鍵開船，靠岸 F 登陸。太平洋三島近海可登戰艦" : "方向鍵開船，Shift 張帆，靠岸 F 登陸。到呂宋、北婆羅洲或硫磺島近海可登戰艦"); Sfx.Play("whistle", Player.I.transform.position, .4f);
    }

    /// <summary>離開港口的船也要存檔，免得讀檔後困在島上。</summary>
    float[] BoatState() => Boat.All.Where(b => b.used).SelectMany(b => new[] { b.transform.position.x, b.transform.position.z, b.transform.eulerAngles.y }).ToArray();
    void LoadBoats(float[] d)
    {
        foreach (var b in Boat.All.ToArray()) { Boat.All.Remove(b); Destroy(b.gameObject); }
        if (d != null) for (int i = 0; i + 2 < d.Length; i += 3) Boat.Make(new Vector2(d[i], d[i + 1]), d[i + 2], null).used = true; BoatTick();
    }

    /// <summary>兩派最接近的一對據點。</summary>
    bool Closest(Fac a, Fac b, out Vector3 pa, out Vector3 pb)
    {
        pa = pb = Vector3.zero; float best = 1e9f; foreach (var s in World.Sites) if (s.Capturable && s.owner == a) foreach (var t in World.Sites) if (t.Capturable && t.owner == b) { float d = (s.c - t.c).sqrMagnitude; if (d < best) { best = d; pa = s.Pos; pb = t.Pos; } }
        return best < 1e9f;
    }

    public static Vector3 LandDirTest(Site s, Vector3 want) => LandDir(s, want);
    /// <summary>攻方列陣的方向：盡量朝自己的地盤，但不能列在海裡。</summary>
    static Vector3 LandDir(Site s, Vector3 want)
    {
        var all = s.kind == SiteKind.Town ? new[] { Vector3.forward, Vector3.right, Vector3.left } : Enumerable.Range(0, 24).Select(i => Quaternion.Euler(0, i * 15, 0) * want).ToArray();      // 縣城要對準城門
        float Dry(Vector3 d) { float m = 99; float b = s.kind == SiteKind.Town ? s.half : 60; foreach (float r in new[] { b, b + 20, b + 44, b + 54 }) foreach (float q in new[] { -11f, 0, 11 }) { var p = s.Pos + d * r + new Vector3(d.z, 0, -d.x) * q; m = Mathf.Min(m, World.Shore(p.x, p.z)); } var e = s.Pos + d * (s.kind == SiteKind.Town ? s.half + 48 : 108); if (!World.OnNav(World.At(e.x, e.z), 6, out _)) m = Mathf.Min(m, 0) - 40; return m; }      // 陡坡上也站不住
        return all.OrderByDescending(d => Mathf.Min(0, Dry(d) - 20) * 10 + Vector3.Dot(d, want)).First();
    }
}
