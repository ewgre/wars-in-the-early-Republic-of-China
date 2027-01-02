using System.Collections.Generic;
using UnityEngine;

/// <summary>kind：0 刀 1 槍 2 步槍 3 手槍。tier：0 普通 1 精良 2 傳奇。</summary>
public class Weapon
{
    public string name, model, sound; public int kind, tier, sweep = 2, mag; public bool ranged, pole, auto, flame, lob; public int pellets = 1, price; public float dmg, reach, rate, spread, reload, range;
    public static readonly Weapon Dadao = new Weapon { kind = 0, name = "大刀", model = "Dadao", dmg = 38, reach = 2.1f, rate = .55f };
    public static readonly Weapon Spear = new Weapon { kind = 1, name = "長槍", model = "Spear", dmg = 32, reach = 3.1f, rate = .7f, pole = true };
    public static readonly Weapon Rifle = new Weapon { kind = 2, name = "步槍", model = "Rifle", sound = "rifle", ranged = true, dmg = 62, rate = 1.15f, spread = .35f, mag = 5, reload = 2.4f, range = 190 };
    public static readonly Weapon Pistol = new Weapon { kind = 3, name = "駁殼槍", model = "Pistol", sound = "pistol", ranged = true, dmg = 24, rate = .2f, spread = 1.5f, mag = 10, reload = 1.7f, range = 80 };
    static readonly Weapon[] basic = { Dadao, Spear, Rifle, Pistol };
    static Weapon Fine(int k) { var w = (Weapon)basic[k].MemberwiseClone(); w.tier = 1; w.name = "精良" + w.name; w.dmg *= 1.3f; w.rate *= .85f; w.spread *= .7f; return w; }
    static Weapon Epic(int k, string n, float dmg, float rate, int sweep, float reach, int mag)
    { var w = (Weapon)basic[k].MemberwiseClone(); w.tier = 2; w.name = n; w.dmg *= dmg; w.rate *= rate; w.sweep = sweep; w.reach += reach; if (mag > 0) w.mag = mag; w.spread *= .4f; w.reload *= .6f; return w; }
    static Weapon Look(string model, Weapon w) { w.model = model; return w; }
    /// <summary>最強的傳奇武器：榴彈槍，打到哪裡炸到哪裡。</summary>
    static Weapon Launcher() { var w = Epic(2, "傳奇・破軍榴彈槍", 1, 1, 2, 0, 6); w.lob = true; w.model = "Launcher"; w.dmg = 150; w.rate = 1.2f; w.reload = 3.6f; w.range = 130; return w; }
    /// <summary>編號 0-3 普通、4-7 精良、8-19 傳奇；存檔用編號。</summary>
    public static readonly Weapon[] All =
    {
        Dadao, Spear, Rifle, Pistol, Fine(0), Fine(1), Fine(2), Fine(3),
        Look("Miaodao", Epic(0, "傳奇・斬馬", 3.2f, .5f, 8, .7f, 0)), Epic(1, "傳奇・龍膽", 3.4f, .5f, 6, .9f, 0), Look("Mosin", Epic(2, "傳奇・百步穿楊", 3, .4f, 2, 0, 10)), Epic(3, "傳奇・雙喜", 2.6f, .6f, 2, 0, 20),
        Epic(0, "傳奇・鬼頭", 4, .7f, 5, .4f, 0), Epic(1, "傳奇・瀝泉", 3, .35f, 6, .7f, 0), Launcher(), Epic(3, "傳奇・火蓮", 2, .4f, 2, 0, 30),
        Epic(0, "傳奇・龍雀", 2.8f, .3f, 10, .6f, 0), Epic(1, "傳奇・丈八", 3.8f, .6f, 8, 1.4f, 0), Look("Smle", Epic(2, "傳奇・驚雷", 2.6f, .25f, 2, 0, 15)), Epic(3, "傳奇・追魂", 3.4f, .8f, 2, 0, 16),
        // 20 起：各地的特色武器
        new Weapon { kind = 0, tier = 1, price = 190, name = "太刀", model = "Katana", dmg = 46, reach = 2.25f, rate = .4f },
        new Weapon { kind = 0, price = 110, name = "大斧", model = "Axe", dmg = 64, reach = 2, rate = .95f, sweep = 3 },
        new Weapon { kind = 1, price = 60, name = "鐵頭棍", model = "Staff", dmg = 30, reach = 2.7f, rate = .48f, sweep = 3, pole = true },
        new Weapon { kind = 1, tier = 1, price = 210, name = "關刀", model = "Guandao", dmg = 50, reach = 3, rate = .85f, sweep = 5, pole = true },
        new Weapon { kind = 2, tier = 1, price = 950, name = "三八式步槍", model = "Type38", sound = "rifle", ranged = true, dmg = 72, rate = 1.1f, spread = .18f, mag = 5, reload = 2.1f, range = 230 },
        new Weapon { kind = 2, price = 380, name = "雙管獵槍", model = "Shotgun", sound = "rifle", ranged = true, dmg = 17, pellets = 8, rate = .45f, spread = 4, mag = 2, reload = 2.2f, range = 48 },
        new Weapon { kind = 2, tier = 1, price = 1500, name = "花機關", model = "Smg", sound = "pistol", ranged = true, auto = true, dmg = 19, rate = .1f, spread = 2.2f, mag = 32, reload = 2.6f, range = 90 },
        new Weapon { kind = 2, tier = 1, price = 6500, name = "捷克式機槍", model = "Lmg", sound = "rifle", ranged = true, auto = true, dmg = 38, rate = .13f, spread = 1.1f, mag = 20, reload = 3, range = 190 },
        new Weapon { kind = 3, price = 360, name = "左輪手槍", model = "Revolver", sound = "pistol", ranged = true, dmg = 42, rate = .38f, spread = 1, mag = 6, reload = 2.2f, range = 80 },
        new Weapon { kind = 3, price = 330, name = "南部手槍", model = "Nambu", sound = "pistol", ranged = true, dmg = 30, rate = .24f, spread = .7f, mag = 8, reload = 1.5f, range = 95 },
        new Weapon { kind = 2, tier = 1, price = 10000, name = "噴火槍", model = "Flamer", sound = "flame", ranged = true, auto = true, flame = true, dmg = 6, rate = .12f, spread = 0, mag = 60, reload = 4.5f, range = 15 },
        // 31 起：按歷史分給各地的武器
        new Weapon { kind = 2, price = 700, name = "水連珠步槍", model = "Mosin", sound = "rifle", ranged = true, dmg = 70, rate = 1.25f, spread = .22f, mag = 5, reload = 2.5f, range = 225 },
        new Weapon { kind = 2, price = 720, name = "遼十三式步槍", model = "Liao13", sound = "rifle", ranged = true, dmg = 68, rate = 1.1f, spread = .24f, mag = 5, reload = 2.2f, range = 215 },
        new Weapon { kind = 2, tier = 1, price = 980, name = "中正式步槍", model = "Zhongzheng", sound = "rifle", ranged = true, dmg = 71, rate = 1, spread = .2f, mag = 5, reload = 2, range = 220 },
        new Weapon { kind = 2, price = 480, name = "法造步槍", model = "Berthier", sound = "rifle", ranged = true, dmg = 60, rate = .95f, spread = .28f, mag = 3, reload = 1.6f, range = 200 },
        new Weapon { kind = 2, tier = 1, price = 1900, name = "晉造湯姆生", model = "Thompson", sound = "pistol", ranged = true, auto = true, dmg = 21, rate = .09f, spread = 2.5f, mag = 50, reload = 3.2f, range = 80 },
        new Weapon { kind = 2, price = 260, name = "抬槍", model = "Jingal", sound = "rifle", ranged = true, dmg = 135, rate = 1, spread = .9f, mag = 1, reload = 4.6f, range = 150 },
        new Weapon { kind = 0, price = 150, name = "馬刀", model = "Sabre", dmg = 43, reach = 2.3f, rate = .46f },
        new Weapon { kind = 2, tier = 1, price = 7000, name = "歪把子機槍", model = "Type11", sound = "rifle", ranged = true, auto = true, dmg = 36, rate = .125f, spread = 1, mag = 30, reload = 3.2f, range = 200 },
        new Weapon { kind = 3, price = 220, name = "槍牌擼子", model = "Browning", sound = "pistol", ranged = true, dmg = 27, rate = .2f, spread = 1.1f, mag = 7, reload = 1.2f, range = 70 },
        new Weapon { kind = 0, tier = 1, price = 240, name = "苗刀", model = "Miaodao", dmg = 52, reach = 2.6f, rate = .6f, sweep = 4 },
        new Weapon { kind = 2, tier = 1, price = 860, name = "英七七步槍", model = "Smle", sound = "rifle", ranged = true, dmg = 64, rate = .85f, spread = .24f, mag = 10, reload = 2.6f, range = 210 }
    };
    /// <summary>機槍：捷克式、歪把子。</summary>
    public bool Heavy => model == "Lmg" || model == "Type11";
    public int Id => System.Array.IndexOf(All, this); public const int Mg = 27, Flamer = 30;      // 捷克式機槍
}
/// <summary>玩家與 NPC 共用：血量、武器、近戰方向、動作。</summary>
public abstract partial class Actor : MonoBehaviour
{
    public static readonly List<Actor> All = new List<Actor>();
    public Fac fac; public float hp = 100, maxHp = 100, armor = 1; public bool dead;
    public Weapon w; public bool blocking, aiming; public float dmgMul = 1, meleeMul = 1, aimMul = 1;
    public Vector3 velocity;
    protected Transform body, holder; protected Rig rig; protected CapsuleCollider hitbox;
    protected GameObject weaponGo; protected Trooper suit; protected virtual bool Reloading => false; public Trooper Suit => suit; Quaternion gripPerp, gripAlong;
    protected float speed01, phase, deadT, flinch; int lastStep;
    protected bool seated, visible = true; protected float aimPitch;
    // 近戰：0 右劈 1 左劈 2 上劈 3 突刺
    public int atkDir; protected float wind = -1, strike = -1; bool struck; protected float nextAtk;
    public bool Attacking => wind >= 0 || strike >= 0;
    public virtual bool Mounted => false;
    public Vector3 Chest => body.position + Vector3.up * (kneel ? .92f : 1.25f); protected bool kneel; public bool Kneeling => kneel;

    protected void Setup(string model, Fac f, Weapon wp, int uniform = -1)
    {
        fac = f;
        if (uniform == -1 && !Web.On && Folk.Fits(model)) uniform = -3;      // 平民：真人比例的新模型
        if (uniform != -1)      // 軍人，-2 是主角：高畫質模型，動作由片段驅動
        {
            body = new GameObject("Body").transform; body.SetParent(transform, false); suit = Trooper.Spawn(body.position, transform.eulerAngles.y, uniform, f, body); if (uniform == -3) Folk.On(suit, model); Art.SetLayer(gameObject, Art.ActorLayer);
        }
        else
        {
            body = Art.Spawn(model, transform.position, transform.eulerAngles.y, transform).transform;
            Art.SetLayer(gameObject, Art.ActorLayer);
            rig = Rig.Human(body);
            holder = new GameObject("Hand").transform;
            holder.SetParent(rig.bone[Rig.ForeR]);
            holder.position = body.TransformPoint(new Vector3(.247f, .84f, .03f));
            var inv = Quaternion.Inverse(rig.bone[Rig.ForeR].rotation);
            gripPerp = inv * (body.rotation * Quaternion.LookRotation(Vector3.forward, Vector3.up));
            gripAlong = inv * (body.rotation * Quaternion.LookRotation(Vector3.down, Vector3.forward));
        }
        hitbox = gameObject.AddComponent<CapsuleCollider>();
        hitbox.isTrigger = true; hitbox.radius = .36f; hitbox.height = 1.85f; hitbox.center = Vector3.up * .93f;
        Equip(wp);
        All.Add(this);
    }

    protected virtual void OnDestroy() => All.Remove(this);

    public void Equip(Weapon wp)
    {
        if (weaponGo) Destroy(weaponGo); weaponGo = null;
        w = wp; wind = strike = -1;
        if (suit) { bool own = wp != null && wp.model == "Rifle" && !(this is Player && Skins.Paints(wp)); suit.ShowRifle(own && !stowed); if (own) return; holder = wp != null && (wp.kind == 1 || wp.kind == 2) ? suit.LongGrip : wp != null && wp.ranged && !wp.lob ? suit.PistolGrip : suit.ShortGrip; }
        if (wp == null) return;
        weaponGo = Art.Spawn(wp.model, holder.position, 0, holder);
        weaponGo.transform.localPosition = Vector3.zero; weaponGo.transform.localRotation = Quaternion.identity; if (this is Player) Skins.Paint(weaponGo, wp);
        Art.SetLayer(weaponGo, Art.ActorLayer); if (stowed) weaponGo.SetActive(false);
    }

    /// <summary>把穿戴模型的各個零件掛到同名的關節上，會跟著身體動。</summary>
    protected List<GameObject> Attach(string model)
    {
        var l = new List<GameObject>(); var go = Art.Spawn(model, body.position); Art.SetLayer(go, Art.ActorLayer);
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
        {
            var b = System.Array.Find(rig.bone, x => x.name == mf.name); if (!b) continue;
            var t = mf.transform; t.SetParent(b, false); t.localPosition = Vector3.zero; t.localRotation = Quaternion.identity; t.localScale = Vector3.one; l.Add(t.gameObject);
        }
        Destroy(go); return l;
    }

    // ------------------------------------------------------------ 傷害
    public static System.Action<Actor, float, Actor> Hurt;      // 測試用：誰傷了誰
    public void Stagger() => flinch = 1;
    public virtual void Damage(float d, Actor from, Vector3 point, Vector3 dir)
    {
        if (dead) return; Hurt?.Invoke(this, d, from);
        hp -= d * armor; flinch = 1;
        Art.Puff(point, new Color(.42f, .06f, .05f, .8f), 5, .13f, 1.6f, .4f);
        Sfx.Play("hit", point, .7f);
        if (hp <= 0) { dead = true; deadT = 0; wind = strike = -1; blocking = aiming = false; hitbox.enabled = false; Die(from); }
    }

    protected abstract void Die(Actor from);

    // ------------------------------------------------------------ 近戰
    protected void StartWind(int dir) { if (Time.time < nextAtk || Attacking) return; atkDir = dir; wind = 0; blocking = false; }
    protected void Release() { if (wind < 0) return; power = 1; OnSwing(); wind = -1; strike = 0; struck = false; stick = 0; Sfx.Play("swing", Chest, this is Player ? .75f : .5f, this is Player); }

    protected void TickMelee(float dt, Vector3 aim)
    {
        if (wind >= 0) wind += dt;
        if (strike < 0) return; if (stick > 0) { stick -= dt; return; }      // 砍進去的那一下刀會頓住
        strike += dt / SwingTime;
        if (!struck && strike > .4f) { struck = true; HitArc(aim); }
        if (strike >= 1) { strike = -1; nextAtk = Mathf.Max(nextAtk, Time.time + Recover); }
    }

    void HitArc(Vector3 aim)
    {
        aim.y = 0; aim.Normalize();
        float reach = w.reach + (Mounted ? .9f : 0);
        float cos = atkDir == 3 ? .82f : atkDir == 2 ? .6f : .15f;
        int left = atkDir == 3 ? Mathf.Max(1, w.sweep / 2) : w.sweep;
        foreach (var a in All.ToArray())
        {
            if (a == this || a.dead || left == 0 || !CanHit(a)) continue;
            var d = a.transform.position - transform.position; float dy = d.y; d.y = 0;
            if (d.magnitude > reach + (a.Mounted ? .6f : 0) || Mathf.Abs(dy) > 2.6f || (d.magnitude > .5f && Vector3.Dot(d.normalized, aim) < cos)) continue;
            // 騎砍式速度加成：相對速度越快傷害越高
            float rel = Mathf.Max(0, Vector3.Dot(velocity - a.velocity, d.normalized));
            float dmg = w.dmg * dmgMul * meleeMul * Random.Range(.85f, 1.15f) * (1 + rel * (w.pole && atkDir == 3 ? .17f : .08f)) * (atkDir == 2 ? 1.15f : 1) * power;
            var pt = a.Chest - d.normalized * .2f;
            if (a.blocking && Vector3.Dot(a.body.forward, -d.normalized) > .3f)
            {
                Sfx.Play("clang", pt); Art.Puff(pt, new Color(1, .85f, .4f, 1), 6, .06f, 3, .2f);
                nextAtk = Time.time + .9f; left = 0; Parried(a, pt); if (a.Guard(this, pt)) continue;
                if (rel > 7) a.Damage(dmg * .3f, this, pt, d);
                continue;
            }
            float was = a.hp; a.Damage(dmg, this, pt, d.normalized); if (a.hp < was || a.dead) Landed(a, pt, d.normalized, false, false);
            if (this is Player && rel > 5) HUD.Toast($"速度加成！傷害 {dmg:0}");
            left--;
        }
        foreach (var g in Game.I.gates)      // 砍城門，力道只有打人的一半
        {
            if (!g || g.Broken || !Game.I.MayBreach(this)) continue; var q = g.transform.InverseTransformPoint(transform.position);
            if (Mathf.Abs(q.x) < 3.4f && q.z > 0 && q.z < reach + 1.6f && Mathf.Abs(q.y) < 3 && Vector3.Dot(aim, -g.transform.forward) > .4f) g.Hit(w.dmg * dmgMul * meleeMul * .5f, g.transform.TransformPoint(Mathf.Clamp(q.x, -2.6f, 2.6f), 1.4f, .8f));
        }
        if (this is Player)
            foreach (var h in Horse.All.ToArray())
            {
                var d = h.transform.position - transform.position;
                if (left > 0 && h.rider == null && d.magnitude < reach + .6f && Vector3.Dot(d.normalized, aim) > .5f) { h.Damage(w.dmg, this); left--; }
            }
    }

    protected virtual bool CanHit(Actor a) => Game.Hostile(this, a);

    // ------------------------------------------------------------ 射擊
    protected void Fire(Vector3 target, float extraSpread, Vector3? from = null)
    {
        shots++; if (w.flame) { Flame(target); return; } if (w.lob) { Bomb.Shell(this, target, w.dmg * dmgMul); return; }
        var o = from ?? Chest + Vector3.up * .2f + (target - Chest).normalized * .7f;
        for (int s = 0; s < w.pellets; s++)      // 獵槍一次打出多顆彈丸
        {
            var dir = Quaternion.LookRotation(target - o) * Quaternion.Euler(Random.insideUnitCircle * ((w.spread + extraSpread) * aimMul)) * Vector3.forward;
            var end = o + dir * w.range;
            var hits = Physics.RaycastAll(o, dir, w.range);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits)
            {
                var a = h.collider.GetComponentInParent<Actor>();
                var hr = h.collider.GetComponentInParent<Horse>();
                var v = h.collider.GetComponentInParent<Vehicle>();
                if (a == this || (hr && hr.rider == this) || (v && v.driver == this)) continue;
                if (a)
                {
                    if (a.dead || !(this is Player || CanHit(a))) continue;
                    bool head = h.point.y > a.body.position.y + (a.kneel ? 1.12f : 1.5f);
                    a.Damage(w.dmg * dmgMul * Random.Range(.85f, 1.15f) * (head ? 2.2f : 1), this, h.point, dir); if (s == 0 || a.dead) Landed(a, h.point, dir, true, head);
                    if (head && s == 0 && this is Player) HUD.Toast("爆頭！");
                }
                else if (hr) hr.Damage(w.dmg, this);
                else if (v) { v.Damage(w.dmg * .6f, this); GunFx.Hit(h.point, h.normal, 2); }
                else if (h.collider.GetComponentInParent<SiegeGate>() is SiegeGate sg && sg) { if (Game.I.MayBreach(this)) sg.Hit(w.dmg * dmgMul * (this is Player || this is Npc fn && fn.follower ? .35f : 1), h.point); }
                else GunFx.Hit(h.point, h.normal, GunFx.Kind(h.point), w.pellets > 1);
                end = h.point;
                break;
            }
            Art.Tracer(o, end);
        }
        GunFx.Fire(o, (target - o).normalized, w.auto, this is Player); Sfx.Play(w.sound, o, 1, this is Player); if (suit) suit.Shot();
        Game.Noise(transform.position);
    }

    // ------------------------------------------------------------ 動作
    /// <summary>丟手榴彈：tossUp 是舉起來瞄準，toss 是揮出去的那一下。丟的時候手上的武器先收起來。</summary>
    protected float toss = -1, tossHold; protected bool tossUp; bool tossed; GameObject nade; public bool Tossing => tossUp || toss >= 0; public void Toss() { if (!dead) toss = 0; }
    protected void Animate(float spd, float dt)
    {
        if (toss >= 0 && (toss += dt / .55f) >= 1) toss = -1; bool on = Tossing && !dead; if (on != tossed) { tossed = on; if (suit) suit.Toss = on; if (weaponGo) weaponGo.SetActive(!on); }
        if (tossUp && on && !nade && weaponGo) { nade = Art.Spawn("Grenade", weaponGo.transform.parent.position, 0, weaponGo.transform.parent); nade.transform.localPosition = Vector3.zero; nade.transform.localScale *= 1.5f; Art.SetLayer(nade, Art.ActorLayer); } if (nade && !(tossUp && on)) { Destroy(nade); nade = null; }
        if (!on) { Act(spd, dt); return; } tossHold = tossUp ? Mathf.Min(.35f, tossHold + dt * 1.6f) : 0; var (w0, s0, d0, a0, b0) = (wind, strike, atkDir, aiming, blocking); wind = tossUp ? tossHold : -1; strike = tossUp ? -1 : toss; atkDir = 2; aiming = blocking = false; Act(spd, dt); (wind, strike, atkDir, aiming, blocking) = (w0, s0, d0, a0, b0);
    }
    void Act(float spd, float dt)
    {
        if (suit)
        {
            suit.OnLadder = !dead && (this is Player pl && pl.rung || this is Npc climber && climber.storm && climber.Climbing && Mathf.Abs(velocity.y) > .5f);
            flinch = Mathf.MoveTowards(flinch, 0, dt * 4); suit.Drive(spd, w, dead, seated, aiming, blocking, Reloading, wind, strike, atkDir, flinch, aimPitch); if (!seated) body.localPosition = Vector3.zero;
            if (this is Player && !seated && !dead) { float q = Mathf.Abs(spd); phase += dt * (q < .15f ? 0 : 3.2f + q * 1.35f); int f = Mathf.FloorToInt(phase / Mathf.PI); if (f != lastStep && q > .6f) { lastStep = f; Sfx.Play("step", transform.position, .3f + Mathf.InverseLerp(2.2f, 5.5f, q) * .3f); } }
            return;
        }
        var e = rig.e;
        for (int i = 0; i < e.Length; i++) e[i] = Vector3.zero;
        flinch = Mathf.MoveTowards(flinch, 0, dt * 4);
        if (dead)
        {
            deadT += dt;
            e[Rig.ArmL] = new Vector3(-60, -40, 0); e[Rig.ArmR] = new Vector3(-100, 50, 0); e[Rig.LegL] = new Vector3(-25, -10, 0); e[Rig.ShinL] = new Vector3(40, 0, 0);
            float k = Mathf.Clamp01(deadT * 2.2f); k *= k;
            body.localRotation = Quaternion.Euler(-88 * k, 0, 0); body.localPosition = Vector3.up * .12f * k;
            rig.Apply(dt, 10);
            return;
        }
        float s = Mathf.Abs(spd), run = Mathf.InverseLerp(2.2f, 5.5f, s);
        phase += dt * (s < .15f ? 0 : 3.2f + s * 1.35f) * (spd < 0 ? -1 : 1);
        float sn = Mathf.Sin(phase), amp = Mathf.Clamp01(s / 1.4f) * Mathf.Lerp(26, 48, run);
        float breath = Mathf.Sin(Time.time * 1.8f + GetInstanceID()) * 1.2f;
        e[Rig.Torso] = new Vector3(run * 9 + breath + flinch * 14, sn * amp * .12f, 0);
        if (seated)
        {
            e[Rig.LegL] = new Vector3(-62, -34, 0); e[Rig.LegR] = new Vector3(-62, 34, 0);
            e[Rig.ShinL] = e[Rig.ShinR] = new Vector3(68, 0, 0);
            e[Rig.ArmL] = new Vector3(-38, 12, 0); e[Rig.ForeL] = new Vector3(-48, 18, 0);
            e[Rig.ArmR] = new Vector3(-20, 8, 0); e[Rig.ForeR] = new Vector3(-55, 0, 0);
        }
        else
        {
            e[Rig.LegL] = new Vector3(-sn * amp, 0, 0); e[Rig.LegR] = new Vector3(sn * amp, 0, 0);
            float c = Mathf.Cos(phase);
            e[Rig.ShinL] = new Vector3(Mathf.Max(0, -c) * amp * 1.5f + run * 12, 0, 0);
            e[Rig.ShinR] = new Vector3(Mathf.Max(0, c) * amp * 1.5f + run * 12, 0, 0);
            e[Rig.ArmL] = new Vector3(sn * amp * .85f, -6, 0); e[Rig.ArmR] = new Vector3(-sn * amp * .6f - 8, 6, 0);
            e[Rig.ForeL] = new Vector3(-14 - run * 55, 0, 0); e[Rig.ForeR] = new Vector3(-24 - run * 40, 0, 0);
            int st = Mathf.FloorToInt(phase / Mathf.PI);
            if (st != lastStep && s > .6f) { lastStep = st; if (this is Player) Sfx.Play("step", transform.position, .3f + run * .3f); }
        }
        bool squat = kneel && !seated; if (squat) { e[Rig.LegL].x -= 62; e[Rig.LegR].x -= 62; e[Rig.ShinL].x += 104; e[Rig.ShinR].x += 104; }
        float ext = w != null && w.ranged ? 1 : 0, sharp = 14;
        if (w != null && w.pole) ext = .15f;
        if (aiming && w != null && w.ranged)
        {
            sharp = 22;
            float p = aimPitch;
            if (w.kind == 2)
            {
                e[Rig.Torso] += new Vector3(4, 12, 0);
                e[Rig.ArmR] = new Vector3(-46 + p, -8, 0); e[Rig.ForeR] = new Vector3(-48, -12, 0);
                e[Rig.ArmL] = new Vector3(-74 + p, 26, 0); e[Rig.ForeL] = new Vector3(-22, 12, 0);
            }
            else { e[Rig.ArmR] = new Vector3(-88 + p, -4, 0); e[Rig.ForeR] = Vector3.zero; }
        }
        else if (blocking)
        {
            e[Rig.ArmR] = new Vector3(-72, -42, 0); e[Rig.ForeR] = new Vector3(-42, -30, 0);
            e[Rig.ArmL] = new Vector3(-58, 22, 0); e[Rig.ForeL] = new Vector3(-62, 24, 0); sharp = 24;
        }
        else if (wind >= 0)
        {
            sharp = 18;
            switch (atkDir)
            {
                case 0: e[Rig.ArmR] = new Vector3(-88, 100, 0); e[Rig.ForeR] = new Vector3(-28, 0, 0); e[Rig.Torso] += new Vector3(0, 26, 0); break;
                case 1: e[Rig.ArmR] = new Vector3(-88, -72, 0); e[Rig.ForeR] = new Vector3(-55, 0, 0); e[Rig.Torso] += new Vector3(0, -28, 0); break;
                case 2: e[Rig.ArmR] = new Vector3(-172, 6, 0); e[Rig.ForeR] = new Vector3(-46, 0, 0); e[Rig.Torso] += new Vector3(-8, 0, 0); break;
                default: e[Rig.ArmR] = new Vector3(38, 12, 0); e[Rig.ForeR] = new Vector3(-112, 0, 0); e[Rig.Torso] += new Vector3(0, 22, 0); ext = 1; break;
            }
        }
        else if (strike >= 0)
        {
            sharp = 34; float t = Mathf.SmoothStep(0, 1, strike * 1.5f); ext = .85f;
            switch (atkDir)
            {
                case 0: e[Rig.ArmR] = new Vector3(-82, Mathf.Lerp(100, -72, t), 0); e[Rig.Torso] += new Vector3(4, Mathf.Lerp(26, -30, t), 0); break;
                case 1: e[Rig.ArmR] = new Vector3(-82, Mathf.Lerp(-72, 100, t), 0); e[Rig.Torso] += new Vector3(4, Mathf.Lerp(-28, 30, t), 0); break;
                case 2: e[Rig.ArmR] = new Vector3(Mathf.Lerp(-172, -28, t), 0, 0); e[Rig.Torso] += new Vector3(Mathf.Lerp(-8, 22, t), 0, 0); break;
                default: e[Rig.ArmR] = new Vector3(Mathf.Lerp(38, -88, t), 0, 0); e[Rig.ForeR] = new Vector3(Mathf.Lerp(-112, 0, t), 0, 0); e[Rig.Torso] += new Vector3(10, -18, 0); ext = 1; break;
            }
        }
        e[Rig.Head] = -e[Rig.Torso] * .7f + new Vector3(aiming ? aimPitch * .5f : 0, 0, 0);
        rig.Apply(dt, sharp);
        holder.localRotation = Quaternion.Slerp(holder.localRotation, Quaternion.Slerp(gripPerp, gripAlong, ext), 1 - Mathf.Exp(-sharp * dt));
        if (!seated) body.localPosition = Vector3.up * (-Mathf.Abs(sn) * .035f * run - (squat ? .32f : 0));
    }
}
