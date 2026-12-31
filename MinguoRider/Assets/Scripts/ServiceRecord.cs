using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class Game
{

    public int GradeIndex => GradeIdx;
    public int CommandBonus => GradeIndex * 4;
    public string Commission => GradeName;
    readonly HashSet<int> foundGear = new HashSet<int>();
    internal void Discover(int id) { if (id>=0 && id<Item.WareBase && !Coop.Guest) foundGear.Add(id); }
    internal bool Found(int id) => foundGear.Contains(id);
    float catalogueAt;
    void ObserveKit()
    {
        var p = Player.I;
        if (!p || title || Coop.Guest || shop != null && Dealing) return;
        foreach (var w in p.slots) if (w != null && w.Id >= 0) foundGear.Add(w.Id);
        foreach (int id in p.worn) if (id >= 0) foundGear.Add(Item.GearBase + id);
        foreach (int id in p.bag) foundGear.Add(id);
        foreach (var h in Horse.All) if (h && h.Mine) foreach (int id in h.bag) foundGear.Add(id);
    }
    public void Arsenal(int category = 0)
    {
        ObserveKit();
        var options = new List<(string,Action)>();
        string[] sections = { "傳奇武器", "各地武器", "裝備" };
        for (int i=0;i<3;i++) { int tab=i; if (tab!=category) options.Add((sections[tab],()=>Arsenal(tab))); }
        int begin = category==0 ? 8 : category==1 ? 20 : Item.GearBase;
        int end = category==0 ? 20 : category==1 ? Weapon.All.Length : Item.GearBase+Gear.All.Length;
        int total = 0;
        for (int i=begin;i<end;i++)
        {
            int key=i;
            bool have=foundGear.Contains(i);
            if(have) total++;
            options.Add(((have ? "已取得　" : "未取得　")+Item.Name(key),()=>{
                HUD.Menu(Item.Name(key), Item.Text(key), ("返回",()=>Arsenal(category)));
                HUD.back=()=>Arsenal(category);
            }));
        }
        options.Add(("返回",LordMenu));
        HUD.Menu(sections[category], $"已取得 {total}/{end-begin}", options.ToArray()); HUD.back=LordMenu;
    }
    static bool MainlandFront(Vector3 at) => World.Isle(at.x,at.z)==0 && !(at.x>1850 && at.z>450);
    public static float LocalStrength(Fac side, Vector3 at)
    {
        float strength = Chronicle.Era(side);
        if(side==Fac.Japan && Chronicle.Year(I.day)>34 && MainlandFront(at))
            strength *= .8f;
        return strength;
    }
    int lastDispatch;
    void LateDispatch()
    {
        if(day <= Chronicle.All.Max(e=>e.At)+Chronicle.Span || day-lastDispatch<3) return;
        lastDispatch=day;
        var choices = World.Sites.Where(s=>s.Capturable && !s.live && !Mine(s) && Factions.Military(s.owner) &&
            !defeated[(int)s.owner] && s!=battle?.site).ToList();
        if(choices.Count==0) return;
        var site=choices[UnityEngine.Random.Range(0,choices.Count)];
        if(UnityEngine.Random.value < .5f && site.troops>5)
        {
            site.troops-=3;
            HUD.News($"{site.name}糧道受阻，三名守軍離隊");
        }
        else if (site.troops<TroopCap(site))
        {
            site.troops=Mathf.Min(TroopCap(site),site.troops+4);
            HUD.News($"{site.name}新兵抵達，守軍增至 {site.troops} 人");
        }
        WorldNews();
    }
}
