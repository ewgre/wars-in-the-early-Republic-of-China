using UnityEngine;

public partial class Player
{
    float tapTime=-10, rollTime, readyAt;
    Vector3 rollDir;
    const float RollDuration=.54f;
    float cycleAt;
    public bool Rolling => rollTime>0;
    internal bool BeginRoll(Vector3 dir)
    {
        if (Time.time<readyAt || stamina<22 || !cc.isGrounded || dead || horse || car || boat || rung || hauling || AimBomb || Attacking || emplacement || Game.I.InRing) return false;
        rollDir=dir.sqrMagnitude>.01f ? dir.normalized : transform.forward;
        transform.rotation=Quaternion.LookRotation(rollDir);
        Crouch(true); aiming=blocking=false; rollTime=RollDuration; readyAt=Time.time+1.25f; stamina-=22;
        return true;
    }
    void EndRoll()
    {
        if (!Rolling) return;
        rollTime=0; body.localRotation=Quaternion.identity; body.localPosition=Vector3.zero;
        Crouch(false);
    }
    void RollStep(float dt)
    {
        if (dt<=0) return;
        float step=Mathf.Min(dt,rollTime), k=1-(rollTime-step)/RollDuration;
        velocity=rollDir*(4+5*Mathf.Sin(Mathf.PI*k));
        vy=cc.isGrounded ? -3 : vy-17*step;
        cc.Move((velocity+Vector3.up*vy)*step);
        FallCheck(transform.position,cc.isGrounded);
        Animate(0,dt);
        if (rollTime<=dt || dead) { EndRoll(); return; }
        rollTime-=dt;
        var pivot=Vector3.up*.69f;
        body.localRotation=Quaternion.Euler(360*k,0,0);
        body.localPosition=pivot-body.localRotation*pivot+Vector3.up*(.12f*Mathf.Sin(k*Mathf.PI));
    }
    internal bool AtPort(Bunker b)
    {
        if (!b || !b.isActiveAndEnabled || b.Broken || horse || boat || car || dead || rung || hauling) return false;
        var local=b.transform.InverseTransformPoint(transform.position);
        return Mathf.Abs(local.x)<(b.big?3.4f:2.2f) && Mathf.Abs(local.z)<(b.big?3.7f:2.4f) && local.y>-.45f && local.y<1.05f;
    }
}
