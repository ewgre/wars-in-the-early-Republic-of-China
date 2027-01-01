using System.Linq;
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
        // 竹木與葉瓦使用既有單層漫反射，減少長屋大面積取樣。
        var village=Web.On?Art.Static:new Material(Resources.Load<Shader>("Shaders/Web/Vertex")){enableInstancing=true};
        foreach(var p in Pacific)
        {
            Put("Pillbox",p.x-15,p.z+24,0,0);
            Put("Pillbox",p.x+15,p.z+24,0,0);
            if(p==Pacific[2]) {Put("Barracks",p.x,p.z-24,0);continue;}
            bool longhouse=p==Pacific[1];
            // 長屋沿街共用長廊，呂宋保留分戶，中央道路與碉堡不動。
            for(int k=0;k<(longhouse?2:6);k++)
            {
                float x=p.x+(k%2==0?-25:25), z=p.z+(longhouse?-18:-34+k/2*16);
                var house=new IslandMesh();
                var origin=At(x,z);var facing=Quaternion.Euler(0,x<p.x?90:-90,0);
                float Land(float a,float b){
                    var q=origin+facing*new Vector3(a,0,b);
                    return At(q.x,q.z).y-origin.y;
                }
                Color timber=new Color32(104,68,43,255), bamboo=new Color32(185,143,86,255);
                Color dark=new Color32(59,40,28,255), palm=new Color32(152,115,65,255);
                float deck=longhouse?2.1f:1.15f;
                int bays=longhouse?5:1;
                float width=bays*6;
                void Plank(float a,float b,float c,float w,float h,float d,Color col,float angle=0)
                    =>house.Box(new Vector3(a,b,c),new Vector3(w,h,d),col,angle);
                Plank(0,deck,0,width+1,.23f,6,timber);
                for(int i=0;i<=bays*2;i++)for(int j=-1;j<=1;j++)
                {
                    float a=i*3-width/2,b=j*2.6f,foot=Mathf.Min(0,Land(a,b))-.4f;
                    Plank(a,(deck+foot)*.5f,b,.24f,deck-foot,.24f,timber);
                }
                if(longhouse)Plank(0,deck+2.9f,-.65f,width,.56f,4.1f,palm);
                Plank(0,deck+2.72f,2.75f,width+.45f,.21f,.23f,timber);
                for(int bay=0;bay<bays;bay++)
                {
                    float cx=6*bay+3-width/2;
                    Plank(cx,deck+1.38f,-.65f,6,2.6f,4.1f,bamboo);
                    for(int i=-1;i<=1;i++){
                        float a=cx+i*2;
                        Plank(a,deck+1.3f,1.43f,1.24f,i==0?2.42f:1.1f,.12f,dark);
                        if(i!=0){
                            Plank(a,deck+1.92f,1.77f,1.52f,.09f,.78f,timber);
                            for(int v=-1;v<=1;v++)Plank(a+.32f*v,deck+1.3f,1.51f,.045f,1.1f,.06f,bamboo);
                        }
                    }
                    for(int i=-2;i<=2;i++)Plank(cx+i*.217f,deck+1.29f,1.51f,.203f,2.28f,.08f,i%2==0?timber:palm);
                    Plank(cx,deck+1.29f,1.57f,1.1f,.105f,.065f,timber);
                    for(int i=-3;i<=3;i++)Plank(cx+i*.86f,deck+.1f,2.22f,.82f,.07f,1.52f,palm);
                    for(int i=-1;i<=1;i+=2){
                        Plank(cx+i*2.91f,deck+1.46f,2.75f,.14f,2.8f,.14f,timber);
                        Plank(cx+i*1.94f,deck+.88f,2.75f,2.05f,.12f,.12f,timber);
                        Plank(cx+i*1.94f,deck+.49f,2.75f,2.05f,.08f,.08f,bamboo);
                        Plank(cx+i*.92f,deck+.51f,2.75f,.11f,1,.11f,timber);
                    }
                    if(!longhouse||bay%2==0){
                        int steps=longhouse?10:6;
                        float end=3.15f+(steps-1)*.32f;
                        float foot=Land(cx,end);
                        for(int i=0;i<steps;i++){
                            float top=Mathf.Lerp(deck+.11f,foot+.09f,(i+1f)/steps);
                            Plank(cx,top-.1f,3.15f+i*.32f,1.6f,.2f,.34f,timber);
                        }
                        for(int i=-1;i<=1;i+=2){
                            float run=end-3+.2f,drop=deck-foot;
                            house.Box(new Vector3(cx+i*.66f,(deck+foot)*.5f-.12f,(3+end)*.5f),new Vector3(.14f,.22f,Mathf.Sqrt(run*run+drop*drop)),timber,0,Mathf.Atan2(drop,run)*Mathf.Rad2Deg);
                            float low=Mathf.Min(foot,Land(cx+i*.66f,end))-.4f;
                            Plank(cx+i*.66f,(foot+low)*.5f,end,.16f,foot-low,.2f,timber);
                        }
                    }else Plank(cx,deck+.88f,2.75f,1.84f,.12f,.12f,timber);
                }
                for(int side=-1;side<=1;side+=2){
                    // 長屋屋脊順著長廊延伸，分戶竹屋屋脊朝街。
                    if(longhouse)house.Box(new Vector3(0,deck+3.82f,side*1.93f),new Vector3(width+1.7f,.24f,4.65f),palm,0,side*32.7f);
                    else Plank(side*1.93f,deck+3.82f,0,4.65f,.24f,7.4f,palm,-side*32.7f);
                    for(int layer=1;layer<=5;layer++){
                        float offset=.64f*layer+.08f,h=deck+5.144f-layer*.411f;
                        if(longhouse)house.Box(new Vector3(0,h,side*offset),new Vector3(width+1.7f,.023f,.12f),bamboo,0,side*32.7f);
                        else Plank(side*offset,h,0,.12f,.023f,7.4f,bamboo,-side*32.7f);
                    }
                    for(int i=0;i<6;i++){
                        float span=6.45f-i*1.03f;
                        if(longhouse)Plank(side*width/2,deck+2.87f+i*.33f,0,.18f,.35f,span,palm);
                        else Plank(0,deck+2.87f+i*.33f,side*2.74f,span,.35f,.18f,bamboo);
                    }
                }
                Plank(0,deck+5.06f,0,longhouse?width+2:.34f,.22f,longhouse?.34f:7.55f,timber);
                var go=MeshObject(longhouse?"北婆羅洲長屋":"呂宋竹屋",house.v.ToArray(),null,house.c.ToArray(),house.t.ToArray(),village,true);
                go.transform.SetPositionAndRotation(origin,facing);
            }

        }
    }
}
class IslandMesh
{
    public readonly List<Vector3> v=new List<Vector3>();
    public readonly List<int> t=new List<int>();
    public readonly List<Color> c=new List<Color>();
    public void Box(Vector3 p,Vector3 size,Color colour,float tilt=0,float pitch=0)
    {
        var rot=Quaternion.Euler(pitch,0,tilt);
        var x=rot*Vector3.right*size.x*.5f;var y=rot*Vector3.up*size.y*.5f;var z=rot*Vector3.forward*size.z*.5f;
        void Face(Vector3 o, Vector3 a, Vector3 b){
            int n=v.Count;v.Add(o-a-b);v.Add(o+a-b);v.Add(o+a+b);v.Add(o-a+b);
            for(int i=0;i<4;i++)c.Add(colour);
            t.Add(n);t.Add(n+1);t.Add(n+2);t.Add(n);t.Add(n+2);t.Add(n+3);
        }
        Face(p+z,x,y);Face(p-z,-x,y);Face(p+x,y,z);Face(p-x,-y,z);Face(p+y,z,x);Face(p-y,-z,x);
    }
}

public partial class Trooper
{
    static Mesh steel, distantSteel;
    static readonly Dictionary<Material,Material> pacificCloth=new Dictionary<Material,Material>();
    public bool PacificKit { get; private set; }
    public void DressPacific()
    {
        if(PacificKit || !hatR)return;
        PacificKit=true; Realistic(Fac.Player);
        hatR.GetComponent<MeshFilter>().sharedMesh=SteelHat;
        farR.GetComponent<MeshFilter>().sharedMesh=distantSteel;
        hatR.sharedMaterial=farR.sharedMaterial=Art.Static;
        badgeR.gameObject.SetActive(false);
        foreach(var f in GetComponentsInChildren<MeshFilter>(true))if(f.name=="TravelKit")f.sharedMesh=TravelKit.Haversack(PackRest);
        for(int i=0;i<skin.Length;i++){
            var r=skin[i];if(r.name.StartsWith("Brow"))continue;
            bool armed=r.sharedMesh==full[i];full[i]=Mark(full[i],r.bones);
            r.sharedMesh=armed?full[i]:Without(full[i],System.Array.FindIndex(r.bones,b=>b.name=="weapon"));
            var src=r.sharedMaterial;
            if(!pacificCloth.TryGetValue(src,out var mat)||!mat){
                mat=new Material(src){name="Pacific OD"};
                mat.SetColor("_Cloth",new Color32(104,110,72,255));
                mat.SetColor("_Accent",Uniform.Fine?new Color32(104,120,44,255):new Color32(118,125,80,255));
                mat.SetColor("_Canvas",new Color32(150,133,92,255));
                if(Uniform.Fine)mat.SetColor("_Rest",new Color(1,.95f,.76f));      // 子彈袋偏卡其；網頁的著色器會連皮膚一起染，不套
                pacificCloth[src]=mat;
            }
            r.sharedMaterial=mat;
        }
    }
    /// <summary>迷彩布盔罩的鋼盔，士兵和玩家共用。</summary>
    public static Mesh SteelHat
    {
        get
        {
            if(steel)return steel;
            // 由原頭部綁定座標定位獨立盔殼，所有人共用兩級網格。
            var reference=HatMesh(Mathf.Max(0,Uniform.Hat[(int)Fac.Nra]));
            var box=new Bounds(HeadUp*reference.vertices[0],Vector3.zero);
            foreach(var v in reference.vertices)box.Encapsulate(HeadUp*v);
            distantSteel=Shell(box,10,5);
            return steel=Shell(box,Web.Phone?26:Web.On?40:64,Web.Phone?9:Web.On?14:22);
        }
    }
    static readonly Dictionary<Mesh,Mesh> marked=new Dictionary<Mesh,Mesh>();
    /// <summary>頂點色：步槍白、其餘黑。著色器只把黑色部分的皮件換成帆布，木托維持木色。</summary>
    static Mesh Mark(Mesh m,Transform[] b)
    {
        if(marked.TryGetValue(m,out var x)&&x)return x;
        x=Instantiate(m);x.name=m.name+"_GI";int bone=System.Array.FindIndex(b,t=>t.name=="weapon");
        x.colors32=m.boneWeights.Select(w=>w.boneIndex0==bone?new Color32(255,255,255,255):new Color32(0,0,0,255)).ToArray();
        return marked[m]=x;
    }
    static Color Camo(Vector3 q)
    {
        float N(float k,float s)=>Mathf.PerlinNoise(q.x*k+s+q.y*k*.6f,q.z*k+s*1.7f-q.y*k*.8f);
        float a=N(17,31.3f),b=N(21,74.9f),c=N(33,12.1f);
        Color col=a>.60f?new Color32(92,68,44,255):b>.57f?new Color32(74,84,50,255):c>.68f?new Color32(118,92,58,255):new Color32(142,132,92,255);
        return col*(.93f+.14f*N(95,5.5f));
    }
    static Mesh Shell(Bounds box,int steps,int rows)
    {
        var pts=new List<Vector3>();var cols=new List<Color>();var tris=new List<int>();
        var inv=Quaternion.Inverse(HeadUp);
        // 半徑、高度：盔底內側、盔緣，再沿盔面往頂端收
        var line=new List<Vector2>{new Vector2(.78f,-.160f),new Vector2(.985f,-.166f),new Vector2(1,-.160f),new Vector2(.965f,-.150f)};
        for(int i=0;i<rows;i++){float t=i/(rows-1f)*Mathf.PI*.5f;line.Add(new Vector2(.925f*Mathf.Pow(Mathf.Cos(t),.82f),-.139f+.151f*Mathf.Pow(Mathf.Sin(t),1.06f)));}
        for(int k=0;k<line.Count;k++){
            int start=pts.Count;float r=k==line.Count-1?0:line[k].x,h=line[k].y;
            for(int i=0;i<steps;i++){
                float t=i*2*Mathf.PI/steps;var dir=new Vector3(Mathf.Sin(t)*.132f,0,Mathf.Cos(t)*.166f);
                // 前緣略低，布罩有淺淺的皺褶
                var q=dir*r+Vector3.up*(h+.008f+Mathf.Cos(t)*.033f*r);
                float fold=k<3?0:(Mathf.PerlinNoise(t*5.1f+3,h*42)-.5f)*.0055f*Mathf.Min(1,r*1.6f);
                q+=(dir.normalized+Vector3.up*.5f)*fold;
                pts.Add(inv*(new Vector3(box.center.x,box.max.y,box.center.z)+q));
                cols.Add(k==0?(Color)new Color32(52,52,40,255):Camo(q));
                if(start==0)continue;
                int a=start+i,b=start+(i+1)%steps;
                tris.Add(a-steps);tris.Add(b-steps);tris.Add(a);
                tris.Add(a);tris.Add(b-steps);tris.Add(b);
            }
        }
        var m=new Mesh{name="Pacific steel shell"};m.SetVertices(pts);m.SetColors(cols);m.SetTriangles(tris,0);m.RecalculateNormals();m.RecalculateBounds();return m;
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
    // 第二欄沿用 0 未決、1 盟軍、2 日軍。3 玩家領地，4 清場待占領。
    const int IslandOwned=3, IslandVacant=4;
    int IslandScene(int zone) => day>=MonthNo(34,9)?3:PacificPhase(day,zone);
    static int GarrisonSide(int zone,int scene) => scene==3 || zone!=2 ? 1 : 2;
    internal string IslandLabel(int zone,out Color tint)
    {
        int k=zone*4;
        var state=Coop.Guest?friendOcean:pacificState;
        tint=Color.white;
        if(state==null)return "同步中";
        int scene=Coop.Guest?state[k]:IslandScene(zone);
        int result=state[k+1];
        if(result==IslandOwned){tint=Factions.Color[(int)Fac.Player];return Factions.Name[(int)Fac.Player];}
        if(state[k]!=scene)result=0;
        if(result==IslandVacant)return "可占領";
        if(result==0 && (scene==1 || scene==2)){tint=new Color(1,.75f,.25f);return "交戰中";}
        int side=result==0?GarrisonSide(zone,scene):result;
        if(side==2){tint=Factions.Color[(int)Fac.Japan];return "日軍";}
        tint=new Color(.45f,.8f,1);return zone==1?"盟軍":"美軍";
    }
    void IslandFallen(Npc n)
    {
        if(Coop.Guest || oceanZone<0 || !shoreMen.Contains(n) || shoreMen.Exists(m=>m && !m.dead))return;
        int k=4*oceanZone;
        if(OnDuty && !drill)Disembark();
        pacificState[k+1]=IslandVacant;
        for(int i=0;i<2;i++){if(fleet[i])Destroy(fleet[i]);fleet[i]=null;}
        HUD.Toast(World.PacificNames[oceanZone]+"　守軍已清除，步行到島心占領");
    }
    internal bool CanClaimIsland()
    {
        var p=Player.I;
        if(Coop.Guest || oceanZone<0 || !p || p.dead || p.boat || p.car || p.horse)return false;
        if(pacificState[oceanZone*4+1]!=IslandVacant || oceanPhase!=IslandScene(oceanZone))return false;
        var d=p.transform.position-World.Pacific[oceanZone];
        return d.x*d.x+d.z*d.z<=25*25 && !shoreMen.Exists(n=>n && !n.dead);
    }
    internal void ClaimIsland()
    {
        if(!CanClaimIsland())return;
        pacificState[oceanZone*4+1]=IslandOwned;
        string msg=Factions.Name[(int)Fac.Player]+" 已占領 "+World.PacificNames[oceanZone];
        HUD.Toast(msg);Coop.Share(msg);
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
    readonly GameObject[] wrecks=new GameObject[2];
    void SinkFleet(int slot)
    {
        if(wrecks[slot])Destroy(wrecks[slot]);
        wrecks[slot]=fleet[slot];
        fleet[slot]=null;
        wrecks[slot].GetComponent<Battleship>().Sink();
    }
    void ClearOcean()
    {
        Disembark();readyAt=0;
        foreach(var n in shoreMen) if(n) Destroy(n.gameObject);
        shoreMen.Clear();
        for(int i=0;i<2;i++){
            if(fleet[i])Destroy(fleet[i]);
            if(wrecks[i])Destroy(wrecks[i]);
            fleet[i]=wrecks[i]=null;
        }
        oceanZone=-1;salvo=0;
    }
    void ResetOcean(int[] data)
    {
        ClearOcean();friendOcean=null;pacificState=data!=null && data.Length==12?(int[])data.Clone():new int[12];
    }
    internal void PacificTick()
    {
        if(Coop.Guest){FriendOcean();return;}
        int zone=-1;
        for(int i=0;i<3;i++) if(Vector3.Distance(Player.I.transform.position,World.Pacific[i])<340){zone=i;break;}
        if(OnDuty)zone=oceanZone;
        if(zone<0){if(oceanZone>=0)ClearOcean();return;}
        int phase=PacificPhase(day,zone),k=4*zone;
        var p=World.Pacific[zone];

        int scene=IslandScene(zone);
        if(zone!=oceanZone || scene!=oceanPhase)
        {
            ClearOcean();oceanZone=zone;oceanPhase=scene;
            if(pacificState[k+1]==IslandOwned){
                HUD.Toast(World.PacificNames[zone]+"　我方領地");return;
            }
            if(pacificState[k]!=scene){
                pacificState[k]=scene;pacificState[k+1]=0;
                pacificState[k+2]=pacificState[k+3]=100;
            }
            for(int side=1;side<=2;side++){
                if(phase==0 && side!=GarrisonSide(zone,scene))continue;
                if(pacificState[k+1]!=0 && pacificState[k+1]!=side)continue;
                bool landing=phase!=0 && side!=phase && pacificState[k+1]==0;
                for(int i=0;i<Web.Pick(8,6,5);i++){
                    float x=p.x+(i-3)*3,z=p.z+5+i%2*3;
                    if(landing){while(z<p.z+205 && World.Shore(x,z)>23)z+=2;}
                    if(!World.OnNav(World.At(x,z),8,out var q))continue;
                    Fac f=side==1?Fac.Nra:Fac.Japan;
                    var n=Npc.Make(Factions.Model[(int)f],f,q,Weapon.Rifle);
                    n.ocean=side;n.title=i==0?(side==2?"日軍":zone==1?"盟軍":"美軍"):null;
                    if(side==1 && zone!=1 && n.Suit)n.Suit.DressPacific();
                    if(pacificState[k+1+side]==0 && phase!=0)n.reloadMul*=1.4f;
                    if(landing)n.march=World.At(x,p.z+9);
                    shoreMen.Add(n);
                }
                if(ShipPresent(pacificState,k,side))fleet[side-1]=Warship(p,side);
            }
            AimFleet();
            HUD.Toast(World.PacificNames[zone]+"　"+IslandLabel(zone,out _)+(pacificState[k+1]==IslandVacant?"　步行到島心占領":""));
        }
        if(phase==0 || pacificState[k+1]!=0)return;
        bool us=shoreMen.Exists(n=>n&&!n.dead&&n.ocean==1),jp=shoreMen.Exists(n=>n&&!n.dead&&n.ocean==2);
        if(us!=jp && !(OnDuty && !drill && fleet[0] && fleet[1])){
            pacificState[k+1]=us?1:2;
            int retreat=us?1:0;
            if(OnDuty && flagship.gameObject==fleet[retreat])Disembark();
            if(fleet[retreat]){Destroy(fleet[retreat]);fleet[retreat]=null;}
            string result=World.PacificNames[zone]+(us?"　盟軍控制灘頭":"　日軍控制灘頭");
            HUD.Toast(result);Coop.Share(result);
            return;
        }
        if(++salvo%3!=0 || !fleet[0] || !fleet[1])return;
        int target=salvo/3%2;
        if(OnDuty && 1-target==assigned){
            if(post==1 || Time.time<readyAt || !Broadside)return;
            readyAt=Time.time+4;
        }
        StartCoroutine(OceanShell(fleet[1-target],fleet[target],k+2+target));
    }
    /// <summary>朋友這邊：軍艦照房主的戰況擺出來，砲彈只有畫面。</summary>
    internal int[] friendOcean;
    internal int ShipsSeen => fleet.Count(x=>x);
    void AimFleet()
    {
        if(!fleet[0] || !fleet[1])return;
        for(int i=0;i<2;i++){
            var b=fleet[i].GetComponent<Battleship>();
            if(b.foe!=fleet[1-i].transform)b.Face(fleet[1-i].transform);
        }
    }
    internal static bool ShipPresent(int[] state,int k,int side) =>
        (state[k]==1 || state[k]==2) && (state[k+1]==0 || state[k+1]==side) && state[k+1+side]>0;
    void FriendOcean()
    {
        int zone=-1;
        for(int i=0;i<3;i++) if(Vector3.Distance(Player.I.transform.position,World.Pacific[i])<340){zone=i;break;}
        if(zone<0 || friendOcean==null){if(oceanZone>=0)ClearOcean();return;}
        if(zone!=oceanZone){ClearOcean();oceanZone=zone;}
        int k=4*zone;
        bool on=friendOcean[k+1]<IslandOwned && (friendOcean[k]==1 || friendOcean[k]==2);      // 月份以房主為準
        for(int side=1;side<=2;side++)
        {
            bool want=ShipPresent(friendOcean,k,side);
            if(want && !fleet[side-1])fleet[side-1]=Warship(World.Pacific[zone],side);
            else if(!want && fleet[side-1]){
                if(on && friendOcean[k+1+side]==0)SinkFleet(side-1);
                else {Destroy(fleet[side-1]);fleet[side-1]=null;}
            }
        }
        AimFleet();
        if(!on || friendOcean[k+1]!=0 || ++salvo%3!=0 || !fleet[0] || !fleet[1])return;
        int target=salvo/3%2;
        StartCoroutine(OceanShell(fleet[1-target],fleet[target],0));
    }
    /// <summary>一次齊射：一發命中，其他落在船邊激起水柱。飛行一秒，傷害只算一次。</summary>
    System.Collections.IEnumerator OceanShell(GameObject from,GameObject ship,int idx)
    {
        var gun=from.GetComponent<Battleship>();var goal=ship.GetComponent<Battleship>();gun.foe=ship.transform;goal.foe=from.transform;
        bool large=gun.big;var a=gun.Salvo();var b=goal.HitPoint(a[0]);Sfx.Play("boom",a[0],.65f);
        int n=Mathf.Min(a.Count,Web.Pick(6,4,2));var end=new Vector3[n];var way=(b-a[0]);way.y=0;way.Normalize();var along=new Vector3(way.z,0,-way.x);
        for(int i=0;i<n;i++)end[i]=i==0?b:new Vector3(b.x,World.Water,b.z)+way*(i%2==0?Random.Range(14f,24f):-Random.Range(5f,13f))+along*Random.Range(-22f,22f);
        for(float t=0;t<1;t+=Time.deltaTime){
            if(!ship)yield break;
            for(int i=0;i<n;i++)Art.Puff(Vector3.Lerp(a[i*a.Count/n],end[i],t)+Vector3.up*(48*t*(1-t)),new Color(1,.86f,.55f,1),1,.55f,0,.07f);
            yield return null;
        }
        if(!ship)yield break;
        // 飛行期間可能已沉沒或切換戰場。訪客的 idx=0 永遠只能播特效。
        if(idx>0 && (Coop.Guest || fleet[idx%4-2]!=ship || pacificState[idx]<=0))yield break;
        for(int i=1;i<n;i++)Battleship.Column(end[i],large?1:.6f);
        goal.Struck(b);
        if(idx<0){PracticeHit(goal);yield break;}
        if(idx==0)yield break;      // 傷害由房主算
        Boom.Blast(b,5,30,0,null);
        pacificState[idx]=Mathf.Max(0,pacificState[idx]-25);
        if(pacificState[idx]==0){
            if(goal==flagship)Disembark();
            HUD.Toast(ship.name+"沉沒");Coop.Share(ship.name+"沉沒");SinkFleet(idx%4-2);
            foreach(var m in shoreMen)if(m && m.ocean==(idx%4)-1)m.reloadMul*=1.4f;
        }
    }
    GameObject Warship(Vector3 p,int side)
    {
        float x=p.x+(side==1?70:-70),z=p.z+(p==World.Pacific[2]?170:230);
        bool fine=Battleship.Fine(side);
        while(z< -500 && (World.Shore(x,z)>-36 || fine && (World.Shore(x,z-44)>-14 || World.Shore(x,z+44)>-14)))z+=10;
        if(fine){
            var hd=Battleship.Make(side);hd.name=side==1?"美軍戰艦":"日軍戰艦";hd.AddComponent<OceanHull>();var foam=hd.AddComponent<Wake>();foam.bow=41;foam.side=5.6f;
            hd.transform.SetPositionAndRotation(new Vector3(x,World.Water,z),Quaternion.Euler(0,side==1?180:0,0));return hd;
        }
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
        var go=new GameObject(side==1?"美軍戰艦":"日軍戰艦");
        var mesh=new Mesh();mesh.SetVertices(h.v);mesh.SetColors(h.c);mesh.SetTriangles(h.t,0);mesh.RecalculateNormals();
        go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=Art.Static;
        go.AddComponent<OceanHull>().owned=mesh;var wash=go.AddComponent<Wake>();wash.bow=18;wash.side=3.6f;go.AddComponent<Battleship>();
        go.transform.SetPositionAndRotation(new Vector3(x,World.Water,z),Quaternion.Euler(0,side==1?180:0,0));return go;
    }
}
public class OceanHull : MonoBehaviour
{
    public Mesh owned;
    void OnDestroy(){if(owned)Destroy(owned);}
}
