using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>身上穿戴的裝備。slot：0 頭 1 身 2 手 3 腳 4 配件。順序就是存檔編號，只能往後加。</summary>
public class Gear
{
    public string name; public int slot, price, hp; public float guard, melee, speed, aim, reload;
    public static readonly string[] Slot = { "頭部", "身體", "手部", "腳部", "配件" };
    static Gear G(int slot, string name, int price, float guard = 0, int hp = 0, float melee = 0, float speed = 0, float aim = 0, float reload = 0) =>
        new Gear { slot = slot, name = name, price = price, guard = guard, hp = hp, melee = melee, speed = speed, aim = aim, reload = reload };
    /// <summary>hat：頭上戴哪一頂；look：身上借用哪一件的版型，tint 換顏色；from：哪幾派的地盤才有賣。</summary>
    public int hat = -1, look = -1; public Color tint = Color.white; public Fac[] from;
    static Gear Local(int hat, int look, Color tint, Gear g, params Fac[] from) { g.hat = hat; g.look = look; g.tint = tint; g.from = from; return g; }
    public const int SteelHat = 13; public bool fatigue;
    static Gear Fatigue(Gear g) { g.look = 3; g.fatigue = true; g.from = new Fac[0]; return g; }
    public bool Sold(Site s) => from == null || s != null && (from.Contains(s.owner) || s.owner == Fac.Player && from.Contains(s.home));
    /// <summary>借用哪個舊編號的模型（舊骨架與圖示用）。</summary>
    public static int Shape(int k) => k < 0 || All[k].from == null ? k : All[k].look;
    public static readonly Gear[] All =
    {
        G(0, "斗笠", 15, .03f), G(0, "牛皮帽", 45, .06f), G(0, "德式鋼盔", 150, .12f),
        G(1, "棉襖", 30, .06f, 10), G(1, "牛皮甲", 90, .14f, 15), G(1, "護心鐵甲", 170, .25f, 20), G(1, "防彈絲甲", 320, .32f, 40),
        G(2, "布護腕", 20, 0, 0, .06f), G(2, "皮手套", 60, 0, 0, .1f, 0, .1f, .1f), G(2, "鐵護手", 140, .05f, 0, .22f),
        G(3, "草鞋", 12, 0, 0, 0, .04f), G(3, "馬靴", 55, .02f, 0, 0, .08f), G(3, "軍靴", 120, .04f, 0, 0, .13f),
        G(4, "平安符", 40, 0, 20), G(4, "子彈帶", 90, 0, 0, 0, 0, 0, .3f), G(4, "望遠鏡", 130, 0, 0, 0, 0, .4f),
        // 16 起：各地才買得到的
        Local(1, 3, new Color(.55f, .42f, .32f), G(0, "關外狗皮帽", 60, .07f, 10), Fac.Feng, Fac.Xin),
        Local(10, 1, Color.white, G(0, "英式托尼盔", 140, .11f), Fac.Yue, Fac.Su),
        Local(7, 1, Color.white, G(0, "白氈帽", 40, .04f, 0, .05f), Fac.Ma),
        Local(9, 1, Color.white, G(0, "法式軍帽", 70, .05f, 0, 0, 0, .1f), Fac.Dian),
        Local(4, 1, Color.white, G(0, "八角帽", 30, .04f, 15), Fac.Red),
        Local(5, 1, Color.white, G(0, "日式戰鬥帽", 90, .06f, 0, 0, 0, .12f), Fac.Japan),
        Local(0, 1, Color.white, G(0, "大盤軍帽", 65, .06f, 5), Fac.Zhi, Fac.Wan, Fac.Lu, Fac.Jin),
        Local(8, 1, Color.white, G(0, "纏頭布", 18, .03f, 8), Fac.Chuan, Fac.Qian, Fac.Gui),
        Local(-1, 3, new Color(1.05f, 1.25f, 1.6f), G(1, "羊皮襖", 75, .10f, 25), Fac.Ma, Fac.Xin, Fac.Xibei),
        Local(-1, 3, new Color(.5f, .36f, .28f), G(1, "貂皮大襖", 160, .15f, 45), Fac.Feng),
        Local(-1, 4, new Color(.95f, 1.2f, 1.1f), G(1, "藤甲", 80, .17f, 0, 0, .03f), Fac.Gui, Fac.Qian, Fac.Dian),
        Local(-1, 5, new Color(.85f, .8f, .55f), G(1, "九二式胸甲", 260, .29f, 25), Fac.Japan),
        // 28 起：商店不賣，達成成就才有
        Local(SteelHat, 1, Color.white, G(0, "美軍迷彩鋼盔", 180, .13f)),
        Fatigue(G(1, "太平洋野戰服", 240, .2f, 35, 0, .04f))
    };
    public string Text
    {
        get
        {
            var l = new List<string>();
            if (guard > 0) l.Add($"減傷 {guard * 100:0}%"); if (hp > 0) l.Add($"生命 +{hp}"); if (melee > 0) l.Add($"近戰 +{melee * 100:0}%");
            if (speed > 0) l.Add($"腳程 +{speed * 100:0}%"); if (aim > 0) l.Add($"準度 +{aim * 100:0}%"); if (reload > 0) l.Add($"換彈快 {reload * 100:0}%");
            return string.Join("、", l);
        }
    }
}

public partial class Game
{
    // 依武器編號 0-7：普通刀槍便宜，火器昂貴
    static readonly int[] WeaponPrice = { 25, 45, 450, 300, 130, 160, 1200, 850 };

    void MerchantTalk(Npc n, List<(string, Action)> o, Action<string, int, Action> Buy)
    {
        o.Add((!Coop.Guest && n.site != null && n.site.lost.Count > 0 ? $"買賣（有你的 {n.site.lost.Count} 件東西）" : "買賣", () => HUD.OpenBag(n)));
        TradeOptions(n, o);
    }

    public bool Spend(int c) => Pay(c);
    bool Pay(int c) { if (money < c) { HUD.Toast($"大洋不夠，還差 {c - money}"); return false; } money -= c; Sfx.Play("coin", Player.I.transform.position); return true; }

    public string GearSummary() { var p = Player.I; return $"減傷 {(1 - p.armor) * 100:0}%　生命上限 {p.maxHp:0}　近戰 +{(p.meleeMul - 1) * 100:0}%　腳程 +{(p.moveMul - 1) * 100:0}%"; }

    /// <summary>睡一覺：自己、部下和馬匹全部恢復。</summary>
    public void Rest()
    {
        var p = Player.I; p.hp = p.maxHp; p.stamina = 100; foreach (var n in party) if (n) n.hp = n.maxHp;
        foreach (var h in Horse.All) if (h.owned) { h.hp = h.maxHp; h.stamina = 100; }
    }

    /// <summary>睡醒後要過這麼多個小時才會再睏；不然連著睡就能一直跳日子、收稅。</summary>
    public const float Tire = 12; public float awake = 99; public int SleepIn => Mathf.Max(0, Mathf.CeilToInt(Tire - awake));
    public void Sleep() { if (SleepIn > 0) { HUD.Toast($"你才剛睡醒，再過 {SleepIn} 小時才會睏"); return; } awake = -8; Rest(); World.Hour += 8; if (World.Hour >= 24) World.Hour -= 24; HUD.Toast("你好好睡了一覺，生命與體力全滿"); }
}
