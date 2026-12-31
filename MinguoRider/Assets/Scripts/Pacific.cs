using UnityEngine;
using System.Collections.Generic;

// 海外戰區獨立於國內據點索引，舊檔不需要重編。
public partial class World
{
    public static readonly Vector3[] Pacific={new Vector3(2020,0,-1740),new Vector3(1290,0,-1800),new Vector3(2990,0,-960)};
    public static readonly string[] PacificNames={"菲律賓・呂宋","北婆羅洲","硫磺島"};
    public static string OceanName(Vector3 p){for(int i=0;i<3;i++) if(Vector3.Distance(p,Pacific[i])<270)return PacificNames[i];return null;}
    static bool PacificGround(float x,float z) =>
        (x>1820 && x<2300 && z< -1500 && z< -1600+(x-1820)*.45f) ||
        (x>990 && x<1550 && z< -1570) ||
        (x>2760 && z< -690);
    static void PacificSurvey()
    {
        islands.Add(Line(new float[]{1960,-1540,2060,-1565,2115,-1650,2080,-1730,2180,-1840,2150,-1890,2020,-1815,1960,-1900,1920,-1840,1950,-1760,1910,-1660}));
        islands.Add(Line(new float[]{1080,-1870,1220,-1730,1330,-1710,1430,-1620,1490,-1680,1440,-1750,1510,-1810,1420,-1920,1240,-1960,1120,-1930}));
        islands.Add(Line(new float[]{2880,-1070,2905,-995,2945,-935,2950,-850,3030,-845,3100,-915,3060,-990,2980,-1010,2920,-1080}));
    }
    void PacificBuild()
    {
        foreach(var p in Pacific)
        {
            Put("Pillbox",p.x-15,p.z+24,0,0);
            Put("Pillbox",p.x+15,p.z+24,0,0);
            if(p==Pacific[2]) {Put("Barracks",p.x,p.z-24,0);continue;}
            for(int k=0;k<6;k++)
            {
                float x=p.x+(k%2==0?-25:25), z=p.z-34+k/2*16;
                var house=new IslandMesh();
                var wood=new Color32(127,77,42,255); var straw=new Color32(203,159,88,255);
                float deck=p==Pacific[1]?2.1f:1.1f;
                for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)
                    house.Box(new Vector3(i*3,deck/2-1,j*2),new Vector3(.27f,deck+3,.27f),wood);
                house.Box(new Vector3(0,deck,0),new Vector3(8,.3f,6),wood);
                house.Box(new Vector3(0,deck+1.45f,-.45f),new Vector3(6,2.7f,4),straw);
                for(int i=-1;i<=1;i++){
                    house.Box(new Vector3(i*2,deck+1.35f,1.58f),new Vector3(1,i==0?2.4f:1,.1f),wood);
                    house.Box(new Vector3(i*3,deck+1.5f,2.7f),new Vector3(.18f,3,.18f),wood);
                }
                for(int i=-1;i<=1;i+=2)
                    house.Box(new Vector3(i*2,deck+3.6f,0),new Vector3(4.9f,.33f,6.8f),p==Pacific[1]?straw:wood,-i*29);
                for(int i=0;i<7;i++)house.Box(new Vector3(1.5f,deck*(1-i/7f)-.15f,3+i*.38f),new Vector3(1.6f,.3f,.4f),wood);
                var go=MeshObject("南洋高腳屋",house.v.ToArray(),null,house.c.ToArray(),house.t.ToArray(),Art.Static,true);
                go.transform.SetPositionAndRotation(At(x,z),Quaternion.Euler(0,x<p.x?90:-90,0));
            }
        }
    }
}
class IslandMesh
{
    public readonly List<Vector3> v=new List<Vector3>();
    public readonly List<int> t=new List<int>();
    public readonly List<Color> c=new List<Color>();
    public void Box(Vector3 p,Vector3 size,Color colour,float tilt=0)
    {
        var rot=Quaternion.AngleAxis(tilt,Vector3.forward);
        var x=rot*Vector3.right*size.x*.5f;var y=rot*Vector3.up*size.y*.5f;var z=Vector3.forward*size.z*.5f;
        void Face(Vector3 o, Vector3 a, Vector3 b){
            int n=v.Count;v.Add(o-a-b);v.Add(o+a-b);v.Add(o+a+b);v.Add(o-a+b);
            for(int i=0;i<4;i++)c.Add(colour);
            t.Add(n);t.Add(n+1);t.Add(n+2);t.Add(n);t.Add(n+2);t.Add(n+3);
        }
        Face(p+z,x,y);Face(p-z,-x,y);Face(p+x,y,z);Face(p-x,-y,z);Face(p+y,z,x);Face(p-y,-z,x);
    }
}

public partial class Npc { public int ocean; }

public partial class Game
{
    // 每島四欄：戰役、守方結果、美日兩艦剩餘耐久。非戰役月份只駐防。
    internal int[] pacificState=new int[12];
    readonly List<Npc> shoreMen=new List<Npc>();
    readonly GameObject[] fleet=new GameObject[2];
    int oceanZone=-1, oceanPhase, salvo;
    static int MonthNo(int y,int m)=>(y-Chronicle.Start)*12+m;
    public static int PacificPhase(int d,int island)
    {
        if(d>=MonthNo(34,9)) return 0;
        if(island==2) return d>=MonthNo(34,2)?2:0;
        if(island==1) return d>=MonthNo(34,6)?2:0;
        return d>=MonthNo(34,1)?2:d>=MonthNo(30,12)?1:0;
    }
    void PacificNews()
    {
        if(day==MonthNo(30,12)) HUD.Toast("太平洋戰爭爆發，日軍進攻呂宋。可由臺灣乘船南下參戰。");
        if(day==MonthNo(34,1)) HUD.Toast("盟軍登陸呂宋，向島內推進。");
        if(day==MonthNo(34,2)) HUD.Toast("硫磺島戰役打響。東南外海的灘頭爆發激戰。");
        if(day==MonthNo(34,6)) HUD.Toast("盟軍在北婆羅洲展開登陸作戰。");
        if(day==MonthNo(34,9)) HUD.Toast("太平洋停戰，交戰艦隊撤離。");
    }
    static bool OceanEnemy(Actor a,Actor b)
    {
        var n=a is Npc x && x.ocean>0?x:b as Npc;
        var other=n==a?b:a;
        if(other is Npc m && m.ocean>0) return m.ocean!=n.ocean;
        if(other.fac!=Fac.Player) return false;
        return n.angry || (n.ocean==1?I.allegiance==Fac.Japan:I.allegiance!=Fac.Japan);
    }
    void ClearOcean()
    {
        foreach(var n in shoreMen) if(n) Destroy(n.gameObject);
        shoreMen.Clear();
        for(int i=0;i<2;i++){if(fleet[i]) Destroy(fleet[i]);fleet[i]=null;}
        oceanZone=-1;salvo=0;
    }
    void ResetOcean(int[] data)
    {
        ClearOcean();pacificState=data!=null && data.Length==12?(int[])data.Clone():new int[12];
    }
    internal void PacificTick()
    {
        if(Coop.Guest)return;
        int zone=-1;
        for(int i=0;i<3;i++) if(Vector3.Distance(Player.I.transform.position,World.Pacific[i])<340){zone=i;break;}
        if(zone<0){if(oceanZone>=0)ClearOcean();return;}
        int phase=PacificPhase(day,zone),k=4*zone;
        var p=World.Pacific[zone];
        bool after=day>=MonthNo(34,9);
        int scene=after?3:phase;
        if(zone!=oceanZone || scene!=oceanPhase)
        {
            ClearOcean();oceanZone=zone;oceanPhase=scene;
            if(pacificState[k]!=scene){
                pacificState[k]=scene;pacificState[k+1]=0;
                pacificState[k+2]=pacificState[k+3]=100;
            }
            for(int side=1;side<=2;side++){
                if(phase==0 && (after?side==2:zone==2?side==1:zone==1||side==2))continue;
                if(pacificState[k+1]!=0 && pacificState[k+1]!=side)continue;
                bool landing=phase!=0 && side!=phase && pacificState[k+1]==0;
                for(int i=0;i<Web.Pick(8,6,5);i++){
                    float x=p.x+(i-3)*3,z=p.z+5+i%2*3;
                    if(landing){while(z<p.z+205 && World.Shore(x,z)>23)z+=2;}
                    if(!World.OnNav(World.At(x,z),8,out var q))continue;
                    Fac f=side==1?Fac.Nra:Fac.Japan;
                    var n=Npc.Make(Factions.Model[(int)f],f,q,Weapon.Rifle);
                    n.ocean=side;n.title=i==0?(side==2?"日軍":zone==1?"盟軍":"美軍"):null;
                    if(pacificState[k+1+side]==0 && phase!=0)n.reloadMul*=1.4f;
                    if(landing)n.march=World.At(x,p.z+9);
                    shoreMen.Add(n);
                }
                if(phase!=0 && pacificState[k+side+1]>0)fleet[side-1]=Warship(p,side);
            }
            HUD.Toast(World.PacificNames[zone]+(phase==0?"":pacificState[k+1]==0?"　登陸戰進行中":"　灘頭戰已結束"));
        }
        if(phase==0 || pacificState[k+1]!=0)return;
        bool us=shoreMen.Exists(n=>n&&!n.dead&&n.ocean==1),jp=shoreMen.Exists(n=>n&&!n.dead&&n.ocean==2);
        if(us!=jp){
            pacificState[k+1]=us?1:2;
            HUD.Toast(World.PacificNames[zone]+(us?"　盟軍控制灘頭":"　日軍控制灘頭"));
            return;
        }
        if(++salvo%3!=0 || !fleet[0] || !fleet[1])return;
        int target=salvo/3%2;
        var gun=fleet[1-target].transform.position+Vector3.up*4;
        var hit=fleet[target].transform.position+Vector3.up*2;
        Art.Puff(gun,Color.yellow,8,1,4,.4f);
        StartCoroutine(OceanShell(gun,hit,fleet[target],k+2+target));
    }
    System.Collections.IEnumerator OceanShell(Vector3 a,Vector3 b,GameObject ship,int idx)
    {
        Sfx.Play("boom",a,.65f);
        for(float t=0;t<1;t+=Time.deltaTime){
            if(!ship)yield break;
            Art.Puff(Vector3.Lerp(a,b,t)+Vector3.up*(48*t*(1-t)),Color.yellow,1,.38f,0,.14f);
            yield return null;
        }
        if(!ship)yield break;
        Boom.Blast(b,5,30,0,null);
        pacificState[idx]=Mathf.Max(0,pacificState[idx]-25);
        if(pacificState[idx]==0){
            HUD.Toast(ship.name+"沉沒");Destroy(ship);
            foreach(var n in shoreMen)if(n && n.ocean==(idx%4)-1)n.reloadMul*=1.4f;
        }
    }
    GameObject Warship(Vector3 p,int side)
    {
        float x=p.x+(side==1?70:-70),z=p.z+(p==World.Pacific[2]?170:230);
        while(z< -500 && World.Shore(x,z)>-36)z+=10;
        var h=new IslandMesh();
        var metal=new Color(.32f,.4f,.44f);var hull=new Color(.19f,.23f,.26f);
        h.Box(Vector3.zero,new Vector3(7,3,36),hull);
        for(int i=0;i<5;i++) h.Box(new Vector3(0,0,18+i),new Vector3(6-i,3,1),hull);
        h.Box(new Vector3(0,2,0),new Vector3(6,1,32),metal);
        h.Box(new Vector3(0,4,2),new Vector3(5,4,7),metal);
        h.Box(new Vector3(0,6,3),new Vector3(6,1,4),hull);
        h.Box(new Vector3(0,6,-4),new Vector3(2,9,2),hull);
        h.Box(new Vector3(0,9,2),new Vector3(.25f,10,.25f),metal);
        h.Box(new Vector3(1.5f,13,2),new Vector3(3,1.6f,.15f),side==1?Color.blue:Color.red);
        for(int i=-1;i<=1;i+=2){
            h.Box(new Vector3(0,3,i*12),new Vector3(4,2,4),hull);
            for(int j=-1;j<=1;j+=2)h.Box(new Vector3(4,4,i*12+j),new Vector3(7,.45f,.45f),metal,8);
        }
        var go=new GameObject(side==1?"美軍巡洋艦":"日軍巡洋艦");
        var mesh=new Mesh();mesh.SetVertices(h.v);mesh.SetColors(h.c);mesh.SetTriangles(h.t,0);mesh.RecalculateNormals();
        go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=Art.Static;
        go.AddComponent<OceanHull>().owned=mesh;
        go.transform.SetPositionAndRotation(new Vector3(x,World.Water,z),Quaternion.Euler(0,side==1?180:0,0));return go;
    }
}
public class OceanHull : MonoBehaviour
{
    public Mesh owned;
    void OnDestroy(){if(owned)Destroy(owned);}
}
