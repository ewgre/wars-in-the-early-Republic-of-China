using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

// 好友房獨立計分。房主核定軍閥、敵我與佔領，不改單人領地。
public static partial class Coop
{
    static readonly string[] Houses={"休戰","直系","奉系","桂系","滇系"};
    internal static int House {get;private set;}
    internal static int RoomScore(int id)=>points[id];
    internal static Vector3 PostPosition=>World.Sites[objective].Pos;
    static readonly int[] points=new int[5];
    static int objective=-1, occupier;
    static float held, sendScore;
    static void ResetHouses()
    {
        House=0;objective=-1;occupier=0;held=sendScore=0;Array.Clear(points,0,points.Length);
        foreach(var l in links)l.house=0;
    }
    static int Team(Actor a)
    {
        if(!a || a.fac!=Fac.Player)return 0;
        if(a is Npc n){
            var leader=n.pal?n.pal:n;
            if(leader.netBack is Link l)return l.house;
        }
        return House;
    }
    public static bool Rival(Actor a,Actor b)
    {
        if(!Host || !a || !b || a.fac!=Fac.Player || b.fac!=Fac.Player)return false;
        int i=Team(a),j=Team(b);return i>0 && j>0 && i!=j;
    }
    internal static void PickHouse(int id)
    {
        if(Guest)up.Send(Pack(M.House,w=>w.Write((byte)id)));
        else if(Host)SetHouse(null,id);
    }
    static void SetHouse(Link l,int id)
    {
        if(id<0 || id>=Houses.Length || (l==null?House:l.house)==id)return;
        if(id!=0 && (id==House || links.Any(x=>x.house==id))){
            if(l==null)HUD.Toast("該軍閥已有人選擇");else Tell(l,"該軍閥已有人選擇");return;
        }
        if(l==null)House=id;else l.house=id;
        Say((l==null?"房主":l.name)+(id==0?"退出軍閥戰":"率領"+Houses[id]+"軍參戰"));
        if(id!=0 && objective<0)NextPost(Player.I.transform.position);
        if(id==0 && !HasTeams()){held=0;occupier=0;}
        SendScore();
    }
    static void NextPost(Vector3 from)
    {
        var site=World.Sites.Where(s=>s.kind==SiteKind.Village && s.isle==World.Isle(from.x,from.z) && (objective<0 || s!=World.Sites[objective]))
            .OrderBy(s=>(from-s.Pos).sqrMagnitude).FirstOrDefault();
        if(site==null)site=World.Sites.Where(s=>s.kind==SiteKind.Village).OrderBy(s=>(from-s.Pos).sqrMagnitude).First();
        objective=World.Sites.IndexOf(site);held=0;occupier=0;
        Say("軍閥爭奪："+site.name+"。在村中心 25 公尺內獨守 12 秒得一分。");
    }
    static bool HasTeams()=>links.Count(l=>l.ready && l.house>0)+(House>0?1:0)>=2;
    static void HouseTick(float dt)
    {
        if(objective<0)return;
        if(!HasTeams() && occupier==0)return;
        int count=House==0?0:1,side=0;
        var at=World.Sites[objective].Pos;
        void Visit(Actor a,int id){
            if(id==0 || !a || a.dead || Vector3.Distance(a.transform.position,at)>25)return;
            side=side==0||side==id?id:-1;
        }
        Visit(Player.I,House);
        foreach(var l in links)if(l.ready && l.house!=0){count++;Visit(l.body,l.house);}
        if(count<2 || side<=0){held=0;occupier=0;}
        else{
            if(occupier!=side){occupier=side;held=0;}
            held+=Mathf.Min(.25f,dt);
            if(held>=12){points[side]++;Say(Houses[side]+"軍拿下"+World.Sites[objective].name);NextPost(at);}
        }
        if((sendScore-=dt)<=0){sendScore=1;SendScore();}
    }
    static void SendScore()
    {
        foreach(var l in links)if(l.ready)l.Send(Pack(M.House,w=>{
            w.Write((byte)l.house);w.Write((short)objective);w.Write((byte)occupier);w.Write((byte)held);
            for(int i=1;i<=4;i++)w.Write(points[i]);
        }));
    }
    static void ReadScore(System.IO.BinaryReader r)
    {
        House=Mathf.Clamp((int)r.ReadByte(),0,4);objective=r.ReadInt16();
        if(objective>=World.Sites.Count)objective=-1;
        occupier=Mathf.Clamp((int)r.ReadByte(),0,4);held=r.ReadByte();
        for(int i=1;i<=4;i++)points[i]=r.ReadInt32();
    }
    static void HouseMenu(Action back)
    {
        var opts=new List<(string,Action)>();
        for(int i=1;i<=4;i++){
            int id=i;opts.Add((Houses[i]+"軍　"+points[i]+" 分"+(House==i?"　我方":""),()=>{PickHouse(id);HUD.Close();}));
        }
        if(objective>=0)opts.Add(("標記爭奪地點",()=>{if(objective>=0)Game.I.SetWaypoint(World.Sites[objective].Pos);HUD.Close();}));
        if(House>0)opts.Add(("退出軍閥戰",()=>{PickHouse(0);HUD.Close();}));
        opts.Add(("返回",back));
        string target=objective<0?"等待選軍閥":"爭奪 "+World.Sites[objective].name+(occupier>0?"　"+Houses[occupier]+"軍 "+(int)held+" / 12 秒":"");
        HUD.Menu("軍閥爭霸",target+"\n選擇不同軍閥後，參戰玩家與各自部下可互相攻擊。兩軍以上參戰，獨守村中心 25 公尺內 12 秒得一分。只計本房戰果，不轉移城池。",opts.ToArray());HUD.back=back;
    }
}
