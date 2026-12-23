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
    public static readonly Gear[] All =
    {
        G(0, "斗笠", 15, .03f), G(0, "牛皮帽", 45, .06f), G(0, "德式鋼盔", 150, .12f),
        G(1, "棉襖", 30, .06f, 10), G(1, "牛皮甲", 90, .14f, 15), G(1, "護心鐵甲", 170, .25f, 20), G(1, "防彈絲甲", 320, .32f, 40),
        G(2, "布護腕", 20, 0, 0, .06f), G(2, "皮手套", 60, 0, 0, .1f, 0, .1f, .1f), G(2, "鐵護手", 140, .05f, 0, .22f),
        G(3, "草鞋", 12, 0, 0, 0, .04f), G(3, "馬靴", 55, .02f, 0, 0, .08f), G(3, "軍靴", 120, .04f, 0, 0, .13f),
        G(4, "平安符", 40, 0, 20), G(4, "子彈帶", 90, 0, 0, 0, 0, 0, .3f), G(4, "望遠鏡", 130, 0, 0, 0, 0, .4f)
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
        var p = Player.I;
        o.Add(("購買武器", () => WeaponShop(n))); o.Add(("購買裝備", () => GearShop(n))); o.Add(("賣東西（打開物品欄）", () => HUD.OpenBag(n)));
        Buy("步槍子彈 20 發", 15, () => p.reserve[2] += 20); Buy("駁殼槍子彈 40 發", 14, () => p.reserve[3] += 40); Buy("金創藥", 18, () => p.meds++);
        TradeOptions(n, o);
    }

    bool Pay(int c) { if (money < c) { HUD.Toast($"大洋不夠，還差 {c - money}"); return false; } money -= c; Sfx.Play("coin", Player.I.transform.position); return true; }

    public void WeaponShop(Npc n)
    {
        var o = new List<(string, Action)>(); var p = Player.I; string t = $"「刀槍好辦，火器可是稀罕貨，價錢沒得商量。」\n大洋 {money}\n\n目前武器：" + string.Join("、", p.slots.Where(x => x != null).Select(x => x.name));
        void Row(int i, int c, bool local)
        {
            var w = Weapon.All[i]; var now = p.slots[w.kind]; if (now == w || !local && now != null && now.tier >= w.tier) return;
            o.Add(($"{(local ? "【本地特產】" : "")}{w.name}（傷害 {w.dmg:0}{(w.pellets > 1 ? "×" + w.pellets : "")}{(w.auto ? "、連發" : "")}）　{c} 大洋", () => { if (Pay(c)) { p.Buy(w); HUD.Toast($"買下{w.name}（按 {w.kind + 1} 使用）"); } WeaponShop(n); }));
        }
        for (int i = 0; i < WeaponPrice.Length; i++) Row(i, WeaponPrice[i], false);
        if (n.site != null) { foreach (int i in Trait.Of(n.site.owner).goods) Row(i, Weapon.All[i].price, true); t += "\n每個國家的特產武器都不一樣，可以到別國的城裡看看。"; }
        if (o.Count == 0) t += "\n\n你的武器已經比店裡的都好。";
        o.Add(("返回", () => Talk(n))); HUD.Menu("武器", t, o.ToArray());
    }

    public void GearShop(Npc n)
    {
        var o = new List<(string, Action)>(); var p = Player.I;
        for (int i = 0; i < Gear.All.Length; i++)
        {
            int k = i; var g = Gear.All[i]; if (p.HasGear(i)) continue;
            o.Add(($"{Gear.Slot[g.slot]}・{g.name}（{g.Text}）　{g.price} 大洋", () => { if (Pay(g.price)) { p.Wear(k); HUD.Toast($"買下並穿上{g.name}"); } GearShop(n); }));
        }
        o.Add(("返回", () => Talk(n))); HUD.Menu("裝備", $"大洋 {money}　{GearSummary()}\n買下後會直接穿上，按 I 可以更換。", o.ToArray());
    }

    public string GearSummary() { var p = Player.I; return $"減傷 {(1 - p.armor) * 100:0}%　生命上限 {p.maxHp:0}　近戰 +{(p.meleeMul - 1) * 100:0}%　腳程 +{(p.moveMul - 1) * 100:0}%"; }

    /// <summary>睡一覺：自己、部下和馬匹全部恢復。</summary>
    public void Rest()
    {
        var p = Player.I; p.hp = p.maxHp; p.stamina = 100; foreach (var n in party) if (n) n.hp = n.maxHp;
        foreach (var h in Horse.All) if (h.owned) { h.hp = Mathf.Max(h.hp, 220); h.stamina = 100; }
    }

    public void Sleep() { Rest(); World.Hour += 8; if (World.Hour >= 24) World.Hour -= 24; HUD.Toast("你好好睡了一覺，生命與體力全滿"); }
}
