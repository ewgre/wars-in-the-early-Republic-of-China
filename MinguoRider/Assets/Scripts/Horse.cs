using System.Collections.Generic;
using UnityEngine;

/// <summary>可騎的馬：有慣性、轉彎半徑隨速度變大、會跳躍、有體力。</summary>
public class Horse : MonoBehaviour
{
    public static readonly List<Horse> All = new List<Horse>();
    public Npc led; public float calm; bool tow; public Player rider; public float hp = 160, speed, stamina = 100; public bool owned, dead, loose;     // loose：騎手已死的無主馬，騎走不算偷
    public readonly List<int> bag = new List<int>();     // 馬鞍袋
    CharacterController cc; Rig rig; Transform body; float vy, deadT, bob;
    public Vector3 Velocity => transform.forward * speed;
    public Vector3 Seat => body.position + transform.up * .62f;

    public static readonly string[] Coats = { "Horse", "HorseBlack", "HorseGold", "HorseWhite" };
    public static string AnyCoat => Coats[Random.Range(0, 4)]; public Site site;

    public static Horse Make(Vector3 p, float yaw, bool owned)
    {
        World.OnNav(p, 6, out p);
        var go = new GameObject("Horse"); go.transform.SetPositionAndRotation(p + Vector3.up * .1f, Quaternion.Euler(0, yaw, 0));
        var h = go.AddComponent<Horse>();
        h.owned = owned;
        h.body = Art.Spawn(AnyCoat, go.transform.position, yaw, go.transform).transform;
        Art.SetLayer(go, Art.VehicleLayer);
        h.rig = Rig.Horse(h.body);
        h.cc = go.AddComponent<CharacterController>();
        h.cc.radius = .55f; h.cc.height = 2.1f; h.cc.center = Vector3.up * 1.13f; h.cc.slopeLimit = 48; h.cc.stepOffset = .5f;
        All.Add(h);
        return h;
    }

    void OnDestroy() => All.Remove(this);
    /// <summary>牽馬的人死了或不見了：重新無主。</summary>
    public void Freed() { if (led) led.led = null; led = null; tow = false; loose = !owned; calm = 0; }
    void Follow(float dt)
    {
        tow = true; var to = led.transform.position - transform.position; to.y = 0; float d = to.magnitude; if (d > 30) { JumpTo(led.transform.position - led.transform.forward * 3); return; }
        speed = Mathf.MoveTowards(speed, d > 2.6f ? Mathf.Min(12, (d - 2.2f) * 2.5f) : 0, dt * 12); if (d > .5f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), dt * 160);
    }
    bool stowed;
    public void Stow(Transform ship, Vector3 at) { stowed = true; speed = vy = 0; cc.enabled = false; transform.SetParent(ship); transform.localPosition = at; transform.localRotation = Quaternion.identity; body.localRotation = Quaternion.identity; body.localPosition = Vector3.zero; }
    public void Unstow(Vector3 at) { stowed = false; transform.SetParent(null); transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0); JumpTo(at); }
    public void JumpTo(Vector3 p) { World.OnNav(p, 8, out p); cc.enabled = false; transform.position = p + Vector3.up * .1f; cc.enabled = true; speed = vy = 0; }

    public void Damage(float d, Actor from)
    {
        if (dead) return;
        hp -= d; Sfx.Play("hit", transform.position + Vector3.up, .8f);
        Art.Puff(transform.position + Vector3.up * 1.2f, new Color(.42f, .06f, .05f, .8f), 5, .15f, 1.5f, .4f);
        if (hp > 0) return;
        dead = true; All.Remove(this);
        if (rider) { HUD.Toast("你的馬倒下了！"); rider.Dismount(true); }
        if (bag.Count > 0) { foreach (int it in bag) { var c = Random.insideUnitCircle * 2.5f; Pickup.DropItem(it, transform.position + new Vector3(c.x, 0, c.y)); } bag.Clear(); HUD.Toast("馬鞍袋裡的東西散落一地"); }
        cc.enabled = false; Destroy(gameObject, 25);
    }

    /// <summary>throttle -1..1、turn -1..1</summary>
    public void Drive(float throttle, float turn, bool gallop, bool jump, float dt)
    {
        bool can = gallop && stamina > 1 && throttle > 0;
        stamina = Mathf.Clamp(stamina + (can && speed > 8 ? -7 : 9) * dt, 0, 100);
        float target = throttle > 0 ? (can ? 14.5f : 8f) : throttle < 0 ? (speed > .5f ? 0 : -1.8f) : Mathf.MoveTowards(speed, 0, 1);
        bool water = transform.position.y < -.9f;
        if (water) target = Mathf.Min(target, 5);
        speed = Mathf.MoveTowards(speed, target, dt * (throttle < 0 ? 13 : target > speed ? 4.6f : 3.5f));
        transform.Rotate(0, turn * Mathf.Lerp(125, 62, Mathf.Abs(speed) / 14) * dt, 0);
        if (cc.isGrounded) { vy = -3; if (jump && speed > 3) vy = 6.4f; }
        if (speed > 4)
        {
            Trample();
            if (!water && Random.value < dt * speed) Art.Puff(transform.position - transform.forward, new Color(.62f, .55f, .43f, .3f), 1, .5f, .5f, .9f);
            if (water && Random.value < dt * 14) Art.Puff(transform.position + Vector3.up * .5f, new Color(.8f, .88f, .9f, .4f), 2, .4f, 1.5f, .5f);
        }
    }

    readonly Dictionary<Actor, float> trampled = new Dictionary<Actor, float>();
    public int bumps;
    /// <summary>馬撞到人：對方踉蹌、馬會慢下來，但沒有傷害、也不算犯案。</summary>
    void Trample()
    {
        if (!rider) return;
        var p = transform.position + transform.forward * 1.2f;
        foreach (var a in Actor.All.ToArray())
        {
            if (a == rider || a.dead || a.Mounted || (a.transform.position - p).sqrMagnitude > 1.1f) continue;
            if (trampled.TryGetValue(a, out float t) && Time.time - t < 1.2f) continue;
            if (a.fac == Fac.Player) continue;
            trampled[a] = Time.time;
            a.Stagger(); bumps++;
            speed *= .82f;
        }
    }

    void Update()
    {
        float dt = Time.deltaTime; if (stowed && !dead) { rig.Gait(0, dt, transform.position); return; }
        if (dead)
        {
            deadT = Mathf.Min(1, deadT + dt * 1.6f);
            body.localRotation = Quaternion.Euler(0, 0, 86 * deadT); body.localPosition = Vector3.up * .25f * deadT;
            return;
        }
        float cam = Camera.main ? (Camera.main.transform.position - transform.position).sqrMagnitude : 0;
        if (!rider)
        {
            if (led) Follow(dt); else { if (tow) { if (cam > 60 * 60) { Destroy(gameObject); return; } Freed(); } speed = Mathf.MoveTowards(speed, 0, dt * 6); }      // 牽走牠的部隊離開了，馬也跟著離開
            if (cam > 150 * 150) return;
        }
        vy -= 18 * dt;
        var before = transform.position;
        if (rider || speed > .1f || !cc.isGrounded) cc.Move((Velocity + Vector3.up * vy) * dt); if (rider is Player rp) rp.FallCheck(transform.position, cc.isGrounded);
        if (cc.isGrounded && vy < 0) vy = -3;
        if (rider && Mathf.Abs(speed) > 1 && dt > 0)     // 撞牆會停下
        {
            var m = transform.position - before; m.y = 0;
            if (m.magnitude / dt < Mathf.Abs(speed) * .35f) speed = Mathf.MoveTowards(speed, 0, dt * 30);
        }
        float b = rig.Gait(speed, dt, transform.position);
        bob = Mathf.Lerp(bob, b, dt * 20);
        var f = transform.forward * 1.1f;
        float slope = Mathf.Atan2(World.Ground(transform.position - f) - World.Ground(transform.position + f), 2.2f) * Mathf.Rad2Deg;
        body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.Euler(cc.isGrounded ? Mathf.Clamp(slope, -30, 30) : -vy * 1.5f, 0, 0), dt * 8);
        body.localPosition = Vector3.up * bob;
    }
}
