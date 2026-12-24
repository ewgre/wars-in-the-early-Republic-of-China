using UnityEngine;

/// <summary>近戰與射擊的手感：誰打中誰之後要發生什麼。Actor 只管判定，這裡管感覺。</summary>
public abstract partial class Actor
{
    /// <summary>刀砍進去時卡住的時間；power 是這一下的力道倍數。</summary>
    protected float stick, power = 1;
    protected virtual float SwingTime => .32f;
    protected virtual float Recover => w.rate;
    protected virtual void OnSwing() { }
    /// <summary>自己這一下打中了人。</summary>
    protected virtual void Landed(Actor a, Vector3 pt, Vector3 dir, bool gun, bool head) { }
    /// <summary>自己這一下被擋住了。</summary>
    protected virtual void Parried(Actor by, Vector3 pt) { }
    /// <summary>自己擋下了別人的一刀；回傳 true 代表時機剛好，對方會被彈開。</summary>
    protected virtual bool Guard(Actor from, Vector3 pt) => false;
    /// <summary>被推開、打斷動作。</summary>
    public virtual void Shove(Vector3 v, float stun) { }
}

public partial class Npc
{
    Vector3 push;
    public override void Shove(Vector3 v, float stun)
    {
        if (legend) { v *= .35f; stun *= .35f; } if (Mounted) return;
        v.y = 0; push = v; flinch = Mathf.Max(flinch, 1 + stun); if (dead) return;
        if (stun > .2f) { wind = strike = -1; blocking = aiming = false; } shot = Mathf.Max(shot, stun);
    }
    /// <summary>別人打死人也有倒下的樣子：被槍打中往後仰，被刀砍翻的飛得遠一點。</summary>
    protected override void Landed(Actor a, Vector3 pt, Vector3 dir, bool gun, bool head) { if (!a.dead || !(a is Npc)) return; a.Shove(dir * (gun ? 2 : 3.6f), 0); if (!gun) Sfx.Play("thud", pt, .5f); }
    void PushTick(float dt)
    {
        if (push.sqrMagnitude < .05f) return; if (dead) { if (!Physics.Raycast(transform.position + Vector3.up * .5f, push.normalized, .6f, Art.StaticMask)) { var p = transform.position + push * dt; p.y = World.H(p.x, p.z) > transform.position.y - .3f && World.H(p.x, p.z) < transform.position.y + .3f ? World.H(p.x, p.z) : transform.position.y; transform.position = p; } } else if (ag.enabled && ag.isOnNavMesh) ag.Move(push * dt);
        push = Vector3.Lerp(push, Vector3.zero, 1 - Mathf.Exp(-9 * dt));
    }
}

public partial class Player
{
    // ------------------------------------------------------------ 出刀：先按先記著、連招、蓄力、自動貼上去
    float askAt = -9, strikeEnd = -9, blockAt = -9, lungeT, shake, punch; int askDir, chain; Vector3 lunge; Vector2 kick; Actor prey; TrailRenderer trail; GameObject trailOf;
    public const float Full = .75f;      // 按住多久算蓄滿
    public int Chain => chain; public float Shake => shake;
    protected override float SwingTime => .3f;
    protected override float Recover { get { strikeEnd = Time.time; return w.rate * (chain < 2 ? .35f : 1); } }

    void Melee()
    {
        if (Input.GetMouseButtonDown(1)) blockAt = Time.time;
        if (Input.GetMouseButtonDown(0))
        {
            askAt = Time.time; bool still = mouseAcc.magnitude < .25f; int next = Time.time - strikeEnd < .6f || Attacking ? (chain + 1) % 3 : 0;
            askDir = w.pole ? 3 : still ? next == 0 ? 0 : next == 1 ? 1 : 2 : Mathf.Abs(mouseAcc.x) > Mathf.Abs(mouseAcc.y) ? mouseAcc.x > 0 ? 0 : 1 : mouseAcc.y >= 0 ? 2 : 3;
        }
        if (Time.time - askAt < .45f && !Attacking && Time.time >= nextAtk) { chain = Time.time - strikeEnd < .6f ? (chain + 1) % 3 : 0; askAt = -9; StartWind(askDir); }      // 早一點按也算數，不會被吃掉
        if (wind >= .07f && !Input.GetMouseButton(0)) Release();
    }
    /// <summary>蓄力 0～1。</summary>
    public float Charge => wind < .2f ? 0 : Mathf.Clamp01((wind - .2f) / (Full - .2f));

    Vector3 MeleeAim { get { if (!prey || prey.dead) return CamForward; var d = prey.transform.position - transform.position; d.y = 0; return d.sqrMagnitude < .01f ? CamForward : d.normalized; } }

    protected override void OnSwing()
    {
        power = (1 + .5f * Charge) * (chain == 2 ? 1.15f : 1); prey = null; float far = w.reach + (Mounted ? .9f : 1.5f), best = 1e9f;
        foreach (var a in All)      // 面前最近、最正對的敵人；只認真的敵人，不會自動去砍路人
        {
            if (a == this || a.dead || !Game.Hostile(a, this) || a is Npc n && n.ally) continue; var d = a.transform.position - transform.position; if (Mathf.Abs(d.y) > 2.2f) continue; d.y = 0;
            float m = d.magnitude, g = Vector3.Angle(d, CamForward); if (m > far || g > (Mounted ? 75 : 50)) continue; float s = m + g * .03f; if (s < best) { best = s; prey = a; }
        }
        if (Mounted) return; float gap = prey ? Vector3.Distance(prey.transform.position, transform.position) - w.reach * .62f : 0;
        lunge = prey ? MeleeAim * Mathf.Clamp(gap / .12f, 0, 14) : velocity.sqrMagnitude > 4 ? CamForward * 1.5f : Vector3.zero; lungeT = .12f;
    }

    // ------------------------------------------------------------ 打中、被擋、擋下
    protected override void Landed(Actor a, Vector3 pt, Vector3 dir, bool gun, bool head)
    {
        HUD.Mark(a.dead ? 2 : head ? 1 : 0); if (gun) { if (a.dead) { Sfx.Play("thud", pt, .5f, true); a.Shove(dir * (w.pellets > 1 ? 6 : 3), 0); } return; }
        bool big = a.dead || power > 1.3f || chain == 2; stick = big ? .1f : .06f; shake = Mathf.Max(shake, big ? .55f : .32f); punch = big ? 4.5f : 2.5f;
        kick += atkDir == 0 ? new Vector2(.4f, 2) : atkDir == 1 ? new Vector2(.4f, -2) : atkDir == 2 ? new Vector2(2.2f, 0) : new Vector2(-1, 0);
        var side = Vector3.Cross(Vector3.up, dir) * (atkDir == 0 ? -1 : atkDir == 1 ? 1 : 0);
        for (int i = 0; i < 4; i++) Art.Puff(pt + (side * .22f + dir * .1f) * i, new Color(.5f, .05f, .04f, .9f), big ? 5 : 3, .07f + i * .015f, 2.6f, .38f);
        Sfx.Play("slash", pt, big ? 1 : .8f, true); if (big) Sfx.Play("thud", pt, 1, true); if (a.dead) HUD.Freeze(big && Charge > .5f ? .11f : .075f); Web.Buzz(big ? 35 : 18);
        a.Shove(dir * (big ? 5.5f : 3), big ? .75f : .42f);
    }
    protected override void Parried(Actor by, Vector3 pt)
    {
        stick = .12f; shake = Mathf.Max(shake, .4f); kick += new Vector2(-1.5f, 0); HUD.Mark(3); Art.Puff(pt, new Color(1, .8f, .35f, 1), 14, .05f, 5, .28f); Web.Buzz(25); chain = 2;
    }
    protected override bool Guard(Actor from, Vector3 pt)
    {
        bool perfect = Time.time - blockAt < .28f; shake = Mathf.Max(shake, perfect ? .5f : .3f); kick += new Vector2(-1.2f, 0); Web.Buzz(25); if (!perfect) return false;
        HUD.Mark(4); Sfx.Play("parry", pt, 1, true); Art.Puff(pt, new Color(1, .92f, .6f, 1), 22, .06f, 6.5f, .3f); stick = 0; nextAtk = 0; punch = 3; from.Shove((from.transform.position - transform.position).normalized * 5, 1.2f); return true;
    }
    /// <summary>自己挨打：鏡頭往打來的方向甩一下。</summary>
    void Struck(float d, Vector3 dir) { float k = Mathf.Clamp01(d / 45); shake = Mathf.Max(shake, .35f + k * .5f); kick += new Vector2(1 + k * 2, Vector3.Dot(dir, cam.transform.right) * (2 + k * 3)); Web.Buzz(40); }

    // ------------------------------------------------------------ 每一格
    Vector3 LungeStep(float dt)
    {
        if (lungeT <= 0) return Vector3.zero; lungeT -= dt; if (prey && !prey.dead) { var d = prey.transform.position - transform.position; d.y = 0; if (d.magnitude < 1.15f) return Vector3.zero; }
        return lunge * dt;
    }
    /// <summary>刀尖的殘影。</summary>
    void TrailTick()
    {
        if (trailOf != weaponGo)
        {
            trailOf = weaponGo; if (trail) Destroy(trail.gameObject); trail = null; if (!weaponGo || w == null || w.ranged) return;
            Vector3 tip = Vector3.zero; foreach (var f in weaponGo.GetComponentsInChildren<MeshFilter>()) { var b = f.sharedMesh.bounds; for (int i = 0; i < 6; i++) { var q = b.center; q[i / 2] += b.extents[i / 2] * (i % 2 == 0 ? 1 : -1); q = weaponGo.transform.InverseTransformPoint(f.transform.TransformPoint(q)); if (q.sqrMagnitude > tip.sqrMagnitude) tip = q; } }
            var go = new GameObject("Trail"); go.layer = Art.ActorLayer; go.transform.SetParent(weaponGo.transform, false); go.transform.localPosition = tip * .86f; trail = go.AddComponent<TrailRenderer>(); trail.sharedMaterial = Art.Line; trail.time = .13f; trail.minVertexDistance = .04f; trail.widthCurve = AnimationCurve.EaseInOut(0, .3f, 1, .02f);
            trail.startColor = new Color(1, .97f, .9f, .42f); trail.endColor = new Color(1, .97f, .9f, 0); trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; trail.emitting = false;
        }
        if (trail) trail.emitting = strike >= 0 && strike < .85f;
    }
    /// <summary>鏡頭的晃動；回傳要疊上去的角度。用遊戲時間，暫停時不會晃。</summary>
    Quaternion Jolt(float dt)
    {
        shake = Mathf.MoveTowards(shake, 0, dt * 2.6f); kick = Vector2.Lerp(kick, Vector2.zero, 1 - Mathf.Exp(-11 * dt)); punch = Mathf.Lerp(punch, 0, 1 - Mathf.Exp(-12 * dt)); float s = shake * shake * 3.2f, t = Time.time * 31;
        return Quaternion.Euler(kick.x + (Mathf.PerlinNoise(t, 0) - .5f) * s, kick.y + (Mathf.PerlinNoise(0, t) - .5f) * s, -kick.y * .6f + (Mathf.PerlinNoise(t, t) - .5f) * s);
    }
}
