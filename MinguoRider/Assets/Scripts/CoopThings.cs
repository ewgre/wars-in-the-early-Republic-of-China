using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>多人連線的車和攻城木梯。都由房主保管：房主把附近的車和梯子傳給朋友；朋友可以爬梯子，也可以開走沒主人的車，開車時由他自己的電腦算，下車再交還。</summary>
public static partial class Coop
{
    /// <summary>房主那邊是第幾個月；朋友的畫面要顯示這個，不是自己存檔的。</summary>
    public static int Day; public static int Today => Guest && Day > 0 ? Day : Game.I.day;
    const int CarMost = 14, RungMost = 6; static int carId, rungId; static Vehicle myCar;
    static readonly Dictionary<int, Vehicle> cars = new Dictionary<int, Vehicle>(); static readonly Dictionary<int, Ladder> rungs = new Dictionary<int, Ladder>();

    // ============================================================ 房主這邊
    static bool Lend(Vehicle v) => !v.tank && !v.traffic && !v.cargo && !v.owned && !v.wreck && !v.crew && !v.coming && !v.driver;
    static void Angles(BinaryWriter w, Quaternion q) { var e = q.eulerAngles; for (int i = 0; i < 3; i++) w.Write((ushort)(Mathf.Repeat(e[i], 360) / 360 * 65535)); }
    static Quaternion Angles(BinaryReader r) { float a = r.ReadUInt16(), b = r.ReadUInt16(), c = r.ReadUInt16(); return Quaternion.Euler(a / 65535 * 360, b / 65535 * 360, c / 65535 * 360); }
    static void Roll(BinaryWriter w, Vehicle v) { V(w, v.transform.position); Angles(w, v.transform.rotation); w.Write((sbyte)Mathf.Clamp(Mathf.RoundToInt(v.Speed * 2), -127, 127)); w.Write((sbyte)Mathf.Clamp(Mathf.RoundToInt(v.Steering), -60, 60)); }

    static void SendCars(Link l)
    {
        var at = l.body.transform.position; var near = Vehicle.All.Where(v => v && (v.driver == l.body || (v.transform.position - at).sqrMagnitude < See * See)).OrderBy(v => v.driver ? -1 : (v.transform.position - at).sqrMagnitude).Take(CarMost).ToList();
        l.Send(Pack(M.Cars, w =>
        {
            w.Write((byte)near.Count);
            foreach (var v in near)
            {
                if (v.netId == 0) v.netId = carId = carId % 65000 + 1; bool his = v.driver && v.driver == l.body; w.Write((ushort)v.netId); w.Write((byte)(v.tank ? 2 : v.truck ? 1 : 0)); w.Write((byte)v.paint);
                w.Write((byte)((v.wreck ? 1 : 0) | (Lend(v) ? 2 : 0) | (his ? 4 : 0) | (v.driver || v.traffic || v.coming || v.crew ? 8 : 0) | (v.crew ? 16 : 0))); w.Write((ushort)(v.driver && !his ? Id(v.driver) : 0)); Roll(w, v); w.Write((byte)(Mathf.Repeat(v.Turret, 360) / 360 * 255)); w.Write((ushort)Mathf.Clamp(v.hp, 0, 60000));
            }
        }));
    }
    static void SendRungs(Link l)
    {
        var at = l.body.transform.position; var near = Ladder.All.Where(k => k && (k.transform.position - at).sqrMagnitude < See * See).OrderBy(k => (k.transform.position - at).sqrMagnitude).Take(RungMost).ToList();
        l.Send(Pack(M.Rungs, w => { w.Write((byte)near.Count); foreach (var k in near) { if (k.netId == 0) k.netId = rungId = rungId % 65000 + 1; w.Write((ushort)k.netId); w.Write((byte)k.State); V(w, k.dir); V(w, k.Foot); V(w, k.Edge); V(w, k.Top); V(w, k.transform.position); Angles(w, k.transform.rotation); } }));
    }
    /// <summary>朋友斷線、讀檔、車毀了：把車收回來。</summary>
    static void CarTick() { foreach (var v in Vehicle.All) if (v && v.remote && (!v.driver || v.wreck)) Release(v); }
    static void Release(Vehicle v) { if (v.driver is Npc n && n) n.NetCar(false); v.driver = null; v.Borrowed(false); }
    static Vehicle Driven(Link l, int id) => Vehicle.All.FirstOrDefault(v => v && v.netId == id && v.remote && v.driver && v.driver == l.body);
    static void HearBoard(Link l, int id)
    {
        var v = Vehicle.All.FirstOrDefault(x => x && x.netId == id); if (!v || !l.body || l.body.dead || l.body.Mounted || !Lend(v) || Vehicle.All.Any(x => x && x.remote && x.driver == l.body) || (v.transform.position - l.body.transform.position).sqrMagnitude > 12 * 12) return;
        v.driver = l.body; v.used = true; v.Borrowed(true); l.body.NetCar(true); l.Send(Pack(M.Keys, w => w.Write((ushort)id)));
    }
    static void HearWheel(Link l, BinaryReader r, bool park)
    {
        int id = r.ReadUInt16(); var p = V(r); var q = Angles(r); float spd = r.ReadSByte() / 2f, steer = r.ReadSByte(); var v = Driven(l, id); if (!v) return; v.NetMove(p, q, spd, steer, 0, park); if (park) Release(v);
    }
    static void HearDent(Link l, BinaryReader r)
    {
        int id = r.ReadUInt16(); float d = F(r, 0, 900); bool shell = r.ReadBoolean(); var v = Vehicle.All.FirstOrDefault(x => x && x.netId == id); if (!v || !l.body || (v.transform.position - l.body.transform.position).sqrMagnitude > 260 * 260) return; if (shell) v.Shelled(d, l.body); else v.Damage(d, l.body);
    }

    // ============================================================ 朋友這邊
    static void ReadCars(BinaryReader r)
    {
        int n = r.ReadByte(); var have = new HashSet<int>(); var inside = new HashSet<Npc>(); var me = Player.I;
        for (int i = 0; i < n; i++)
        {
            int id = r.ReadUInt16(), kind = Mathf.Clamp(r.ReadByte(), 0, 2), paint = Mathf.Clamp(r.ReadByte(), 0, 4), f = r.ReadByte(), who = r.ReadUInt16(); var p = V(r); var q = Angles(r); float spd = r.ReadSByte() / 2f, steer = r.ReadSByte(), gun = r.ReadByte() / 255f * 360; int hp = r.ReadUInt16(); have.Add(id); if (who > 0 && puppets.TryGetValue(who, out var h) && h) inside.Add(h);
            if (!cars.TryGetValue(id, out var v) || !v)
            {
                v = kind == 2 ? Vehicle.Panzer(p, q.eulerAngles.y, false) : Vehicle.Make(kind == 1 ? "Truck" : "Car", p, q.eulerAngles.y, false); v.mine = false; v.netId = id; if (kind == 0) v.Coat(paint); v.Ghost(true); v.NetMove(p, q, spd, steer, gun, true); cars[id] = v;
            }
            bool mine = (f & 4) != 0; v.lend = (f & 2) != 0; v.running = (f & 8) != 0; v.crew = (f & 16) != 0; v.hp = hp; if (v.lent && !mine) Return(v); if ((f & 1) != 0 && !v.wreck) { if (v.lent) Return(v); v.NetWreck(); } if (v.net && !mine) v.NetMove(p, q, spd, steer, gun, false);
        }
        foreach (int id in cars.Keys.Where(k => !have.Contains(k)).ToArray()) { var v = cars[id]; if (v) { if (v.lent) Return(v); UnityEngine.Object.Destroy(v.gameObject); } cars.Remove(id); }
        foreach (var p in puppets.Values) if (p) p.NetCar(inside.Contains(p));
    }
    static void ReadRungs(BinaryReader r)
    {
        int n = r.ReadByte(); var have = new HashSet<int>();
        for (int i = 0; i < n; i++)
        {
            int id = r.ReadUInt16(), s = Mathf.Clamp(r.ReadByte(), 0, 4); Vector3 dir = V(r), foot = V(r), edge = V(r), top = V(r), p = V(r); var q = Angles(r); have.Add(id); if (dir.sqrMagnitude < .1f) dir = Vector3.forward; bool fresh = !rungs.TryGetValue(id, out var k) || !k; if (fresh) { k = Ladder.Copy(); k.netId = id; rungs[id] = k; } k.NetSet(s, dir, foot, edge, top, p, q, fresh);
        }
        foreach (int id in rungs.Keys.Where(k => !have.Contains(k)).ToArray()) { Scrap(rungs[id]); rungs.Remove(id); }
    }
    static void Scrap(Ladder k) { if (!k) return; if (Player.I.rung == k) Player.I.LetGo(); UnityEngine.Object.Destroy(k.gameObject); }
    /// <summary>朋友要開這輛車。</summary>
    public static void AskCar(int id) { if (Time.realtimeSinceStartup - askT < .4f) return; askT = Time.realtimeSinceStartup; up?.Send(Pack(M.Board, w => w.Write((ushort)id))); }
    /// <summary>房主把鑰匙交過來：這輛車改由自己的電腦算。</summary>
    static void ReadKeys(int id) { if (!cars.TryGetValue(id, out var v) || !v) return; var me = Player.I; v.Ghost(false); v.lent = true; myCar = v; if (!me.dead && !me.horse && !me.Driving && !me.rung) me.EnterVehicle(v); }
    static void Return(Vehicle v) { if (Player.I.car == v) Player.I.ExitVehicle(); v.lent = false; v.Ghost(true); if (myCar == v) myCar = null; }
    /// <summary>開著就一直回報位置；下車了就交還房主。</summary>
    static void DriveTick()
    {
        if (ReferenceEquals(myCar, null)) return; if (!myCar) { myCar = null; return; } var v = myCar; bool on = Player.I.car == v; if (!on) Return(v); up.Send(Pack(on ? M.Wheel : M.Park, w => { w.Write((ushort)v.netId); Roll(w, v); }));
    }
    public static void Dent(Vehicle v, float d, bool shell, Actor from) { if (up == null || from != null && !(from is Player) || from == null && !v.lent) return; up.Send(Pack(M.Dent, w => { w.Write((ushort)v.netId); w.Write(d); w.Write(shell); })); }
    static void ClearThings()
    {
        foreach (var v in cars.Values) if (v) { if (Player.I.car == v) Player.I.ExitVehicle(); UnityEngine.Object.Destroy(v.gameObject); } cars.Clear(); myCar = null;
        foreach (var k in rungs.Values) Scrap(k); rungs.Clear();
    }
    /// <summary>測試用。</summary>
    public static Vehicle[] Cars => cars.Values.Where(v => v).ToArray(); public static Ladder[] Rungs => rungs.Values.Where(k => k).ToArray();
}

public partial class Vehicle
{
    // net：朋友電腦上，房主那邊的車；lent：朋友正在開的；remote：房主電腦上，朋友正在開的
    public int netId, paint; public bool net, lend, lent, remote, running; Vector3 netPos; Quaternion netRot = Quaternion.identity; float netSpd, netSteer, netAt; bool Led => net || remote;
    public float Steering => Led ? netSteer : steerNow; public float Turret => turretYaw;
    public void Ghost(bool on) { net = on; Hold(on); }
    public void Borrowed(bool on) { remote = on; running = on; Hold(on); }
    void Hold(bool on)
    {
        rb.interpolation = on ? RigidbodyInterpolation.None : RigidbodyInterpolation.Interpolate; netPos = transform.position; netRot = transform.rotation; netAt = Time.time; netSpd = netSteer = 0; throttle = steer = 0; brake = !on; if (on == rb.isKinematic) return;
        if (on) rb.linearVelocity = rb.angularVelocity = Vector3.zero; rb.isKinematic = on;
    }
    public void NetMove(Vector3 p, Quaternion q, float spd, float turn, float gun, bool snap)
    {
        netPos = p; netRot = q; netSpd = spd; netSteer = turn; netAt = Time.time; if (tank) turretYaw = gun; if (snap || (p - transform.position).sqrMagnitude > 25 * 25) transform.SetPositionAndRotation(p, q);
    }
    public void NetWreck()
    {
        wreck = true; running = false; var p = transform.position + Vector3.up; Sfx.Play("boom", p); Art.Puff(p, new Color(1, .55f, .15f, .95f), 40, 2.2f, 7, .7f); Art.Puff(p, new Color(.15f, .14f, .13f, .7f), 40, 3, 4, 3); Art.Tint(body.gameObject, new Color(.12f, .11f, .1f));
    }
    /// <summary>別人開的車：兩次消息之間照原本的速度往前推，看起來才順。</summary>
    void Update()
    {
        if (!Led) return; float dt = Time.deltaTime, k = 1 - Mathf.Exp(-dt * 12); var to = netPos + netRot * Vector3.forward * (netSpd * Mathf.Min(Time.time - netAt, .25f));
        transform.SetPositionAndRotation(Vector3.Lerp(transform.position, to, k), Quaternion.Slerp(transform.rotation, netRot, k)); spin = Mathf.Repeat(spin + netSpd * dt / radius * Mathf.Rad2Deg, 360);
        for (int i = 0; i < 4; i++) { wheel[i].position = transform.TransformPoint(wp[i]); wheel[i].rotation = transform.rotation * Quaternion.Euler(0, i < 2 ? netSteer : 0, 0) * Quaternion.Euler(spin, 0, 0) * wrest[i]; }
        if (tank) { TrackTick(dt); if (turret) turret.rotation = transform.rotation * Quaternion.Euler(0, turretYaw, 0) * turretRest; }
        bool on = running && !wreck; if (on != eng.isPlaying) { if (on) eng.Play(); else eng.Stop(); } eng.pitch = .8f + 2.1f * (1 - Mathf.Exp(-Mathf.Abs(netSpd) / 20));
        if (hp < 120 && !wreck && UnityEngine.Random.value < dt * 8) Art.Puff(transform.TransformPoint(0, 1.2f, 1.4f), new Color(.2f, .2f, .2f, .5f), 1, .6f, 1, 1.4f);
    }
}

public partial class Ladder
{
    public int netId; public bool net; Vector3 netPos; Quaternion netRot = Quaternion.identity; public int State => state;
    /// <summary>朋友電腦上的梯子：樣子和位置都照房主的。</summary>
    public static Ladder Copy() { var l = Art.Spawn("Ladder", Vector3.zero).AddComponent<Ladder>(); l.net = true; All.Add(l); return l; }
    public void NetSet(int s, Vector3 d, Vector3 foot, Vector3 edge, Vector3 top, Vector3 p, Quaternion q, bool snap)
    {
        if (!snap && s != state) { if (s == Rising) Sfx.Play("thud", foot, .7f); else if (s == Standing) Sfx.Play("hit", edge, .8f); else if (s == Falling) Sfx.Play("thud", edge, .8f); else if (s == Lying && state == Falling) Sfx.Play("thud", foot, 1); }
        state = s; dir = d; Foot = foot; Edge = edge; Top = top; netPos = p; netRot = q; if (snap) transform.SetPositionAndRotation(p, q);
    }
    void NetTick() { float k = 1 - Mathf.Exp(-Time.deltaTime * 10); transform.SetPositionAndRotation(Vector3.Lerp(transform.position, netPos, k), Quaternion.Slerp(transform.rotation, netRot, k)); }
}

public partial class Npc
{
    bool inCar; public bool InCar => inCar;
    /// <summary>這個朋友坐在車裡：人先藏起來，看車就好。</summary>
    public void NetCar(bool on) { if (on == inCar) return; inCar = on; body.gameObject.SetActive(!on); hitbox.enabled = !on && !dead; }
}
public partial class Game { public void DropLadders() => ClearLadders(); }
