using System.Linq;
using UnityEngine;

/// <summary>碉堡裡的重機槍：日軍用九二式，其他人用二四式馬克沁。槍架和椅子鎖在地上，人坐下來才能打。</summary>
public partial class Bunker
{
    public const float Arc = 55, Up = 22, Down = 26;
    public Transform Gun { get; private set; } public Transform Rig { get; private set; } public Npc gunner; Npc sitter; string model;
    float Front => big ? 4.3f : 3.1f; public Vector3 SeatAt => transform.TransformPoint(new Vector3(0, .06f, Pivot - .72f)); float Pivot => big ? 3.22f : 2.22f;

    void Mount()
    {
        string m = site != null && site.owner == Fac.Japan ? "Type92" : "Maxim"; if (m == model || !Kit.Has(m + "Gun")) return; if (Rig) Destroy(Rig.gameObject); model = m;
        Rig = new GameObject("Emplacement").transform; Rig.SetParent(transform, false); Rig.localPosition = new Vector3(0, 1.42f, Pivot); Kit.Spawn(m + "Base", Rig); Gun = new GameObject("Gun").transform; Gun.SetParent(Rig, false); Kit.Spawn(m + "Gun", Gun);
        var c = Rig.gameObject.AddComponent<BoxCollider>(); c.center = new Vector3(0, -.88f, -.06f); c.size = new Vector3(.96f, .98f, .62f); Art.SetLayer(Rig.gameObject, gameObject.layer);
    }

    /// <summary>槍轉向 dir，最多左右各 55 度。</summary>
    public void Aim(Vector3 dir, float dt = 1)
    {
        if (!Gun) return; var q = transform.InverseTransformDirection(dir); float y = Mathf.Clamp(Mathf.Atan2(q.x, q.z) * Mathf.Rad2Deg, -Arc, Arc), p = Mathf.Clamp(-Mathf.Atan2(q.y, new Vector2(q.x, q.z).magnitude) * Mathf.Rad2Deg, -Up, Down);
        Gun.localRotation = Quaternion.Slerp(Gun.localRotation, Quaternion.Euler(p, y, 0), dt); 
    }
    /// <summary>子彈從哪裡出去：沿著槍管的方向、剛出射口的那一點。</summary>
    Vector3 Exit(Vector3 dir) { var q = transform.InverseTransformDirection(dir); return transform.TransformPoint(new Vector3(0, 1.42f, Pivot) + q * Mathf.Max(.85f, (Front - Pivot) / Mathf.Max(.3f, q.z))); }
    public Vector3? Muzzle(Vector3 at) { var d = (at - transform.TransformPoint(0, 1.42f, Pivot)).normalized; return Vector3.Angle(Vector3.ProjectOnPlane(d, Vector3.up), transform.forward) > Arc + 3 ? (Vector3?)null : Exit(d); }
    public Vector3 Barrel(out Vector3 dir) { dir = Gun ? Gun.forward : transform.forward; return Exit(dir); }
    public bool Manned => gunner && !gunner.dead && gunner.bunker == this && gunner.onWall && gunner.Suit;

    void Update()
    {
        var want = Gun && Manned && Player.I.Emplaced != this ? gunner : null;
        if (want != sitter) { if (sitter) sitter.Sit(null, transform.TransformPoint(Small[0])); sitter = want; if (want) want.Sit(this, SeatAt); }
        if (sitter) { var t = sitter.target; Aim(t && !t.dead ? t.Chest - Gun.position : transform.forward, 1 - Mathf.Exp(-7 * Time.deltaTime)); }
    }
    void OnDisable() { if (sitter) sitter.Sit(null, sitter.transform.position); sitter = null; }
}

public abstract partial class Actor
{
    protected bool stowed;
    /// <summary>兩手要握機槍，隨身的武器先收起來。</summary>
    protected void Stow(bool on) { stowed = on; if (weaponGo) weaponGo.SetActive(!on); if (suit) suit.ShowRifle(!on && w != null && w.model == "Rifle"); }
}

public partial class Npc
{
    Bunker station;
    public void Sit(Bunker b, Vector3 at) { station = b; if (suit) suit.Gunner = b; Stow(b); if (!dead) { transform.position = at; home = at; } }
}

public partial class Player
{
    Bunker emplacement; public Bunker Emplaced => emplacement;
    /// <summary>坐上機槍：人固定在椅子上，只能轉槍；再按一次才起身。</summary>
    void Man(Bunker b)
    {
        if (b == emplacement) return; var old = emplacement; emplacement = b; aiming = false;
        if (old) { if (suit) suit.Gunner = null; Stow(false); cc.enabled = true; }
        if (!b) return; Crouch(false, true); velocity = Vector3.zero; cc.enabled = false; transform.SetPositionAndRotation(b.SeatAt, b.transform.rotation); yaw = b.transform.eulerAngles.y; pitch = 2; if (suit) suit.Gunner = b; Stow(true);
    }
    void StandUp() { var b = emplacement; if (!b) return; var p = b.SeatAt - b.transform.forward * .65f; Man(null); Place(p); }
    void Traverse() { if (!emplacement) return; float y = emplacement.transform.eulerAngles.y; yaw = y + Mathf.Clamp(Mathf.DeltaAngle(y, yaw), -Bunker.Arc, Bunker.Arc); pitch = Mathf.Clamp(pitch, -Bunker.Up, Bunker.Down); }

    internal bool GunPrompt()
    {
        if (Coop.Guest || Game.I.InRing) return false;
        if (emplacement && !AtPort(emplacement)) Man(null);
        foreach (var b in Bunker.All)
        {
            if (!AtPort(b) || emplacement && emplacement != b || !emplacement && b.Manned && Game.Hostile(this, b.gunner)) continue;
            prompt = emplacement ? $"[F] 離開機槍　{b.belt}/150" : "[F] 使用碉堡機槍";
            use = () => { if (emplacement) StandUp(); else Man(b); };
            return true;
        }
        return false;
    }
    internal void FixedGun(bool fire)
    {
        var b = emplacement; if (!b) return;
        if (!AtPort(b) || (transform.position - b.SeatAt).sqrMagnitude > .25f) { Man(null); return; }
        // 準星指到哪裡，槍口就轉向哪裡：從射口外面開始找，不會被碉堡自己的牆擋到
        var c = cam.transform; float out_ = (b.big ? 4.4f : 3.2f) - b.transform.InverseTransformPoint(c.position).z; var o = c.position + c.forward * (out_ / Mathf.Max(.3f, Vector3.Dot(c.forward, b.transform.forward)));
        var at = Physics.Raycast(o, c.forward, out var h, 190, ~0, QueryTriggerInteraction.Collide) ? h.point : o + c.forward * 190; GunAt(at, fire);
    }
    /// <summary>把槍轉向 at，扣著扳機就連射。</summary>
    public void GunAt(Vector3 at, bool fire)
    {
        var b = emplacement; if (!b) return; b.Aim(at - b.transform.TransformPoint(0, 1.42f, b.big ? 3.22f : 2.22f), 1 - Mathf.Exp(-22 * Time.deltaTime));
        if (b.belt <= 0 && Time.time >= b.reloadAt) b.belt = 150;
        if (!fire || b.belt <= 0 || Time.time < cycleAt) return;
        var old = w; try { w = Weapon.All[Weapon.Mg]; var m = b.Barrel(out var dir); Fire(m + dir * 190, 0, m); } finally { w = old; }
        cycleAt = Time.time + .075f; if (--b.belt == 0) b.reloadAt = Time.time + 2.7f;
    }
}

public partial class Trooper
{
    public Bunker Gunner { get => gunAt; set { gunAt = value; if (!value) { transform.localRotation = Quaternion.identity; now = null; } } } Bunker gunAt;
    Transform[] gb; Quaternion[] gripOf; float[] palmOf; Vector3 satAt;
    /// <summary>坐在高腳椅上，兩隻手握住機槍後面的握把；槍轉到哪裡，身體和手就跟到哪裡。</summary>
    void GunPose()
    {
        var b = gunAt; if (!b.Gun) return;
        if (gb == null)
        {
            var d = Bones; gb = new[] { "upperarm_l", "lowerarm_l", "hand_l", "upperarm_r", "lowerarm_r", "hand_r" }.Select(n => d[n]).ToArray(); gripOf = new Quaternion[2]; palmOf = new float[2];
            for (int i = 0; i < 2; i++) { string s = i == 0 ? "_l" : "_r"; var h = gb[i * 3 + 2]; var m = d["middle_01" + s].position - h.position; gripOf[i] = Quaternion.Inverse(Quaternion.Inverse(h.rotation) * Quaternion.LookRotation(m, d["index_01" + s].position - d["pinky_01" + s].position)); palmOf[i] = m.magnitude; }
            if (!pelvis) { pelvis = d["pelvis"]; for (int i = 0; i < 2; i++) { string s = i == 0 ? "_l" : "_r"; thigh[i] = d["thigh" + s]; calf[i] = d["calf" + s]; foot[i] = d["foot" + s]; } }
        }
        if (pelvis.localPosition == satAt) return; var rig = b.Rig; var gun = b.Gun; float y = Mathf.DeltaAngle(0, gun.localEulerAngles.y), p = Mathf.DeltaAngle(0, gun.localEulerAngles.x);
        float f0 = foot[0].position.y, f1 = foot[1].position.y; transform.rotation = rig.rotation * Quaternion.Euler(0, y * .55f, 0); var q0 = foot[0].rotation; var q1 = foot[1].rotation;
        pelvis.position += rig.TransformPoint(-.20f * Mathf.Sin(y * Mathf.Deg2Rad), -.52f, -.74f + .10f * Mathf.Abs(y) / Bunker.Arc) - (thigh[0].position + thigh[1].position) / 2; satAt = pelvis.localPosition; var a = rig.TransformPoint(-.25f, 0, -.52f); a.y = f0; var c = rig.TransformPoint(.25f, 0, -.52f); c.y = f1; Bend(0, a, q0); Bend(1, c, q1);
        spine.rotation = Quaternion.AngleAxis(y * .25f, Vector3.up) * Quaternion.AngleAxis(12 + p * .3f + Mathf.Abs(y) * .22f, gun.right) * spine.rotation;
        float kick = Time.time - shotT < .05f ? .012f : 0; gun.GetChild(0).localPosition = Vector3.back * kick;
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? 1 : -1; var palm = gun.right * side; var fwd = (gun.forward * .9f + palm * .35f).normalized; var rot = Quaternion.LookRotation(fwd, gun.up) * gripOf[i]; Vector3 to = gun.TransformPoint(-side * .065f, .004f, -.42f - kick) - fwd * (palmOf[i] * .92f) - palm * .030f;
            Transform u = gb[i * 3], l = gb[i * 3 + 1], h = gb[i * 3 + 2]; Vector3 s = u.position; float m = (l.position - s).magnitude, n = (h.position - l.position).magnitude, k = Mathf.Clamp((to - s).magnitude, Mathf.Abs(m - n) + .01f, m + n - .002f); var dir = (to - s).normalized;
            float x = (m * m + k * k - n * n) / (2 * k); var pole = Vector3.ProjectOnPlane(Vector3.down - palm * .55f, dir).normalized; var elbow = s + dir * x + pole * Mathf.Sqrt(Mathf.Max(0, m * m - x * x));
            u.rotation = Quaternion.FromToRotation(l.position - s, elbow - s) * u.rotation; l.rotation = Quaternion.FromToRotation(h.position - l.position, s + dir * k - l.position) * l.rotation; h.rotation = rot;
        }
        head.rotation = Quaternion.AngleAxis(y * .2f, Vector3.up) * Quaternion.AngleAxis(p * .5f - 8, transform.right) * head.rotation;
    }
}
