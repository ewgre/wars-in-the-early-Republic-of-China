using UnityEngine;

/// <summary>玩家蹲下：身體變矮、比較難打中，可以躲在矮牆和壕溝後面；走得慢，照樣能開槍和揮刀。再按一次、跳躍或疾跑就站起來。</summary>
public partial class Player
{
    public bool low; float eye = 1.6f; public const float LowSpeed = 2.2f;
    /// <summary>頭上有東西擋著就先不站起來。</summary>
    bool Roofed => Physics.CheckSphere(transform.position + Vector3.up * 1.55f, .28f, Art.StaticMask);
    public bool Crouch(bool on, bool force = false)
    {
        if (on == low) return true; if (!on && !force && Roofed) return false; low = kneel = on; if (suit) suit.Sneak = on;
        hitbox.height = on ? 1.32f : 1.85f; hitbox.center = Vector3.up * (on ? .66f : .93f); cc.height = on ? 1.25f : 1.8f; cc.center = Vector3.up * (on ? .705f : .98f); return true;
    }
    /// <summary>每格看要蹲還是要站；蹲著按跳躍只會站起來，不會跳。</summary>
    void CrouchTick(bool ui, bool run, ref bool jump)
    {
        if (Driving || horse || rung || hauling || emplacement) { Crouch(false, true); return; }
        if (!ui && !HUD.Live && Input.GetKeyDown(KeyCode.C)) Crouch(!low); else if (low && (jump || run && !aiming && !blocking && stamina > 1)) { Crouch(false); jump = false; }
    }
    float EyeAt(float dt) => eye = Mathf.Lerp(eye, low ? 1.12f : 1.6f, 1 - Mathf.Exp(-dt * 12));
}

public partial class Trooper
{
    public bool Sneak; float sneakK, leanK; bool aimNow; Transform pelvis; readonly Transform[] thigh = new Transform[2], calf = new Transform[2], foot = new Transform[2]; Vector3 squatted;
    /// <summary>蹲姿不用另外做動作：照常播走路、瞄準、揮刀，再把腰放低，兩條腿自己彎起來，腳留在原地。</summary>
    void Squat(float dt)
    {
        sneakK = Mathf.MoveTowards(sneakK, Sneak ? 1 : 0, dt * 5); leanK = Mathf.MoveTowards(leanK, aimNow ? 0 : 1, dt * 5); if (sneakK <= 0) return;
        if (!pelvis) { var b = Bones; pelvis = b["pelvis"]; for (int i = 0; i < 2; i++) { string s = i == 0 ? "_l" : "_r"; thigh[i] = b["thigh" + s]; calf[i] = b["calf" + s]; foot[i] = b["foot" + s]; } }
        if (pelvis.localPosition == squatted) return;      // 動作這一格沒有更新，已經彎過了
        float k = Mathf.SmoothStep(0, 1, sneakK), size = transform.lossyScale.y; var at0 = foot[0].position; var at1 = foot[1].position; var q0 = foot[0].rotation; var q1 = foot[1].rotation;
        pelvis.position += (Vector3.down * .36f - transform.forward * .05f) * (k * size); squatted = pelvis.localPosition; spine.rotation = Quaternion.AngleAxis(16 * k * leanK, transform.right) * spine.rotation; Bend(0, at0, q0); Bend(1, at1, q1);
    }
    void Bend(int i, Vector3 to, Quaternion q)
    {
        Vector3 a = thigh[i].position, b = calf[i].position, c = foot[i].position; float u = (b - a).magnitude, v = (c - b).magnitude, d = Mathf.Clamp((to - a).magnitude, Mathf.Abs(u - v) + .01f, u + v - .002f); var dir = (to - a).normalized;
        float x = (u * u + d * d - v * v) / (2 * d), h = Mathf.Sqrt(Mathf.Max(0, u * u - x * x)); var pole = Vector3.ProjectOnPlane(transform.forward + transform.right * (i == 0 ? -.28f : .28f), dir).normalized; var knee = a + dir * x + pole * h;
        thigh[i].rotation = Quaternion.FromToRotation(b - a, knee - a) * thigh[i].rotation; calf[i].rotation = Quaternion.FromToRotation(foot[i].position - calf[i].position, a + dir * d - calf[i].position) * calf[i].rotation; foot[i].rotation = q;
    }
}
