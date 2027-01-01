using UnityEngine;

// 乘員與補給留在原船。演練用獨立的兩艘船，不動正式戰役的耐久或歸屬。
public partial class Game
{
    internal Battleship flagship, opponent;
    internal bool drill;
    internal int post; // 0 艦橋、1 主砲、2 前甲板
    internal float navalSpeed, readyAt;
    int assigned, practiceHp, practiceEnemy;
    float incoming;
    internal bool OnDuty => flagship;
    internal int OwnHull => drill ? practiceHp : pacificState[4*oceanZone+2+assigned];
    internal int TheirHull => drill ? practiceEnemy : pacificState[4*oceanZone+3-assigned];
    internal bool DrillAvailable => oceanZone>=0 && !fleet[0] && !fleet[1];
    internal bool CanEnlist()
    {
        var p=Player.I;
        if(Coop.On || oceanZone<0 || flagship || !p.boat || p.boat.auto || p.dead || p.boat.helm!=p)return false;
        if((p.boat.transform.position-World.Pacific[oceanZone]).sqrMagnitude>335*335)return false;
        return DrillAvailable || (fleet[0] && fleet[1] && pacificState[4*oceanZone+1]==0);
    }
    internal void Enlist() => EnlistAs(allegiance==Fac.Japan?1:0);
    internal void EnlistAs(int side)
    {
        if(!CanEnlist())return;
        var p=Player.I;
        assigned=DrillAvailable?Mathf.Clamp(side,0,1):allegiance==Fac.Japan?1:0;
        drill=DrillAvailable;
        var center=World.Pacific[oceanZone];
        flagship=(drill?Warship(center,assigned+1):fleet[assigned]).GetComponent<Battleship>();
        opponent=(drill?Warship(center,2-assigned):fleet[1-assigned]).GetComponent<Battleship>();
        flagship.Face(opponent.transform);opponent.Face(flagship.transform);
        practiceHp=practiceEnemy=100;incoming=Time.time+10;
        p.boat.speed=0;p.boat.Steer(0,0,false);navalSpeed=0;
        if(drill)readyAt=Time.time;
        ChangePost(0);
        HUD.Quiet();
    }
    internal void ChangePost(int next)
    {
        if(!flagship)return;
        post=next;Player.I.StationView(flagship,opponent,post);
    }
    internal void Disembark()
    {
        if(!dutyActive)return;
        if(drill){
            if(flagship)Destroy(flagship.gameObject);
            if(opponent)Destroy(opponent.gameObject);
        }
        drill=false;flagship=opponent=null;navalSpeed=0;post=0;
        Player.I.EndStation();
    }
    bool dutyActive => drill || !ReferenceEquals(flagship,null);
    internal void Sail(float gas,float turn,float dt)
    {
        if(!flagship || post!=0)return;
        var t=flagship.transform;
        navalSpeed=Mathf.MoveTowards(navalSpeed,gas*(gas<0?4:10),dt*3);
        var q=Quaternion.Euler(0,t.eulerAngles.y+turn*dt*13,0);
        var next=t.position+q*Vector3.forward*(navalSpeed*dt);
        bool ok=(next-World.Pacific[oceanZone]).sqrMagnitude<410*410;
        for(int i=-4;ok && i<=4;i++){
            var point=next+q*Vector3.forward*(10*i);
            ok=World.Shore(point.x,point.z)<-8 && Mathf.Abs(point.z)<World.HalfZ-10 && Mathf.Abs(point.x-World.MidX)<World.HalfX-10;
            if(opponent){
                var gap=opponent.transform.InverseTransformPoint(point);
                if(Mathf.Abs(gap.x)<15 && Mathf.Abs(gap.z)<49)ok=false;
            }
        }
        if(ok)t.SetPositionAndRotation(next,q);else navalSpeed=0;
    }
    internal float BearingError(float angle)
    {
        if(!opponent || !flagship)return 180;
        var v=opponent.transform.position-flagship.transform.position;
        return Mathf.DeltaAngle(angle,Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg);
    }
    internal bool Broadside => Mathf.Abs(Mathf.Cos(BearingError(flagship.transform.eulerAngles.y)*Mathf.Deg2Rad))<.51f;
    internal bool FireBattery(float angle)
    {
        if(!flagship || !opponent || post!=1 || Time.time<readyAt || TheirHull<=0)return false;
        if(!Broadside){HUD.Toast("回艦橋轉向，讓船側朝向敵艦");return false;}
        if(!Player.I.GunElevation || Mathf.Abs(BearingError(angle))>7){HUD.Toast("將準星移向敵艦");return false;}
        readyAt=Time.time+4;
        flagship.Face(opponent.transform);
        StartCoroutine(OceanShell(flagship.gameObject,opponent.gameObject,drill?-1:4*oceanZone+3-assigned));
        return true;
    }
    void PracticeHit(Battleship target)
    {
        if(!drill)return;
        if(target==opponent){
            practiceEnemy=Mathf.Max(0,practiceEnemy-25);
            if(practiceEnemy==0){opponent.Sink();HUD.Toast("演練成功，敵艦沉沒。可繼續操船或返回帆船");}
        }else if(target==flagship){
            practiceHp-=25;
            if(practiceHp<=0){Disembark();HUD.Toast("演練結束，已返回帆船");}
        }
    }
    internal void DutyTick()
    {
        if(!dutyActive)return;
        if(!flagship || !Player.I.boat || Player.I.dead || Coop.On){Disembark();return;}
        if(drill && opponent && practiceEnemy>0 && Time.time>=incoming){
            incoming=Time.time+9;
            StartCoroutine(OceanShell(opponent.gameObject,flagship.gameObject,-1));
        }
    }
}

public partial class Player
{
    internal bool GunElevation => pitch>=-4 && pitch<=9;
    Transform suite,handwheel;
    Vector2 deck;
    bool outside;
    Transform Fixture(string model,Vector3 offset)
    {
        var t=Art.Spawn(model,Vector3.zero,0).transform;
        t.SetParent(suite,false);t.localPosition=offset;return t;
    }
    void ClearStation()
    {
        if(suite){suite.gameObject.SetActive(false);Destroy(suite.gameObject);}
        suite=handwheel=null;
    }
    internal void EndStation()
    {
        ClearStation();Ghost(false);
        if(boat){transform.SetPositionAndRotation(boat.HelmAt,boat.transform.rotation);yaw=boat.transform.eulerAngles.y;pitch=12;camDist=19;}
    }
    internal void StationView(Battleship ship,Battleship foe,int role)
    {
        ClearStation();outside=false;
        yaw=ship.transform.eulerAngles.y;pitch=role==0?5:role==1?2:6;
        if(role==1 && foe)yaw+=Game.I.BearingError(yaw);
        if(role==2){deck=new Vector2(0,30);yaw+=180;return;}
        suite=new GameObject("艦上儀器").transform;suite.SetParent(cam.transform,false);
        if(role==0){
            Fixture("NavalBridge",Vector3.zero);
            handwheel=Fixture("NavalWheel",new Vector3(0,-.32f,.63f));
        }else Fixture("NavalSight",Vector3.zero);
    }
    void StationPrompt()
    {
        var g=Game.I;
        prompt=g.post==0?"[F] 前往主砲":g.post==1?"[F] 前往甲板":"[F] 前往艦橋";
        use=()=>g.ChangePost((g.post+1)%3);
        alt="[F] 返回帆船";altUse=g.Disembark;
    }
    void StationMove(float x,float z,bool ui,float dt)
    {
        var g=Game.I;var t=g.flagship.transform;
        boat.Steer(0,0,false);
        if(!ui && Input.GetKeyDown(KeyCode.Space))outside=!outside;
        if(suite)suite.gameObject.SetActive(!outside);
        if(g.post==0){
            float last=t.eulerAngles.y;
            g.Sail(z,x,dt);yaw+=Mathf.DeltaAngle(last,t.eulerAngles.y);
            if(!outside){yaw=t.eulerAngles.y+Mathf.Clamp(Mathf.DeltaAngle(t.eulerAngles.y,yaw),-65,65);pitch=Mathf.Clamp(pitch,-12,22);}
            if(handwheel)handwheel.localRotation=Quaternion.Lerp(handwheel.localRotation,Quaternion.Euler(0,0,-x*110),dt*5);
        }else{
            g.navalSpeed=0;
            if(g.post==1){
                pitch=Mathf.Clamp(pitch,-15,22);
                if(!ui && Input.GetMouseButtonDown(0) && g.FireBattery(yaw)){recoil=3;punch=3;}
            }else{
                var step=Quaternion.Euler(0,yaw-t.eulerAngles.y,0)*new Vector3(x,0,z)*dt*3.8f;
                deck.y=Mathf.Clamp(deck.y+step.z,26,34);
                float width=Mathf.Lerp(2.1f,.85f,(deck.y-26)/8);
                deck.x=Mathf.Clamp(deck.x+step.x,-width,width);
            }
        }
        Vector3 local=g.post==0?new Vector3(0,11,9):g.post==1?new Vector3(0,6,15):
            new Vector3(deck.x,Mathf.Lerp(2.77f,3.14f,(deck.y-26)/8),deck.y);
        transform.SetPositionAndRotation(t.TransformPoint(local),Quaternion.Euler(0,yaw,0));
        velocity=Vector3.zero;Animate(g.post==2?Mathf.Clamp01(Mathf.Abs(x)+Mathf.Abs(z))*3:0,dt);
    }
    void StationCamera()
    {
        var g=Game.I;
        Ghost(!(outside && g.post==2));
        var rot=Quaternion.Euler(outside?Mathf.Clamp(pitch,12,65):pitch-recoil,yaw,0);
        var at=outside ? g.post==2 ? transform.position+Vector3.up*1.6f-rot*Vector3.forward*3.5f :
            g.flagship.transform.position+Vector3.up*6-rot*Vector3.forward*68 : transform.position+Vector3.up*1.64f;
        cam.transform.SetPositionAndRotation(at,rot);
        cam.fieldOfView=outside?62:g.post==1?43:68;
        punch=0;
    }
}
