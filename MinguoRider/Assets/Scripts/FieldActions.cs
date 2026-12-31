using UnityEngine;

public partial class Player
{
    float tapTime=-10, rollTime, readyAt;
    Vector3 rollDir;
    const float RollDuration=.54f;
    Bunker emplacement;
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
    internal bool GunPrompt()
    {
        if (Coop.Guest || Game.I.InRing) return false;
        if (emplacement && !AtPort(emplacement)) emplacement=null;
        foreach(var b in Bunker.All)
        {
            if (!AtPort(b)) continue;
            if (emplacement && emplacement!=b) continue;
            prompt=emplacement ? $"[F] 離開機槍　{b.belt}/150" : "[F] 使用碉堡機槍";
            use=()=>{ emplacement=emplacement ? null : b; aiming=false; };
            return true;
        }
        return false;
    }
    internal void FixedGun(bool fire)
    {
        var b=emplacement;
        if (!AtPort(b)) { emplacement=null; return; }
        if (b.belt<=0 && Time.time>=b.reloadAt) b.belt=150;
        if (!fire || b.belt<=0 || Time.time<cycleAt) return;
        var dir=cam.transform.forward;
        if (Vector3.Dot(dir,b.transform.forward)<.48f) { HUD.Toast("朝正面射口瞄準"); return; }
        var old=w;
        try
        {
            w=Weapon.All[Weapon.Mg];
            var muzzle=b.transform.TransformPoint(0,1.42f,b.big?4.3f:3.1f);
            Fire(muzzle+dir*190,0,muzzle);
        }
        finally { w=old; }
        cycleAt=Time.time+.075f;
        if (--b.belt==0) b.reloadAt=Time.time+2.7f;
    }
}
