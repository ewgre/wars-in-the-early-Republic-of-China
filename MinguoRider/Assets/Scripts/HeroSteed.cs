using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>把馬廄的馬交給夥伴騎：夥伴騎著時馬算在外面，馬倒了照樣回馬廄休養，養好會自己回到夥伴身邊。</summary>
public partial class Game
{
    /// <summary>哪位夥伴正騎著這匹馬。</summary>
    public Hero Holder(Steed k) => k == null ? null : Heroes.FirstOrDefault(h => h.steed == k.id);
    public Steed SteedOf(int id) => ById(id);
    public void GiveSteed(Hero h, Steed k)
    {
        if (k == null || k.state != Steed.Home || !h.joined) return; if (h.steed > 0 && !TakeSteed(h)) return; if (k.obj) { Destroy(k.obj.gameObject); k.obj = null; }
        h.steed = k.id; k.state = Steed.Out; if (marked == k.id) marked = steeds.FirstOrDefault(x => x != k && x.Adult && Holder(x) == null)?.id ?? 0; HeroSteeds(); HUD.Toast($"{h.name}騎上了「{k.Name}」");
    }
    public bool TakeSteed(Hero h)
    {
        if (h.npc && !h.npc.dead && !h.npc.CanMount) { HUD.Toast($"{h.name}現在不方便下馬"); return false; } var k = ById(h.steed); h.steed = 0; if (k != null && k.state == Steed.Out) k.state = Steed.Home; if (h.npc && !h.npc.dead && h.npc.mountId > 0) h.npc.Swap(null); return true;
    }
    /// <summary>每秒：讓夥伴和自己的馬對上；剛歸隊、上岸或馬養好傷，都會重新騎上去。</summary>
    void HeroSteeds()
    {
        foreach (var h in Heroes)
        {
            if (h.steed == 0) continue; var k = ById(h.steed); if (k == null || !h.joined) { if (k != null && k.state == Steed.Out) k.state = Steed.Home; h.steed = 0; continue; }
            if (k.state == Steed.Home) { if (k.obj) { Destroy(k.obj.gameObject); k.obj = null; } k.state = Steed.Out; } if (k.state == Steed.Out && h.npc && h.npc.mountId != k.id && h.npc.CanMount) h.npc.Swap(k);
        }
    }
    void SteedPick(Hero h)
    {
        var l = steeds.Where(k => k.state == Steed.Home).OrderByDescending(k => k.Mean).Take(10).ToList(); if (l.Count == 0) { HUD.Toast("馬廄裡沒有空閒的馬"); HeroMenu(h); return; }
        var o = l.Select(x => { var k = x; return ($"{k.Title}　在{World.Sites[k.home].name}\n{k.Stats}", (Action)(() => { GiveSteed(h, k); HeroMenu(h); })); }).ToList(); o.Add(("返回", () => HeroMenu(h))); HUD.Menu($"給{h.name}挑一匹馬", "馬會馬上送到他身邊。倒下了會回馬廄休養，養好再回來。", o.ToArray()); HUD.back = () => HeroMenu(h);
    }
    void RiderPick(Npc n, Steed k)
    {
        Action back = () => HorseMenu(n, k); var l = Heroes.Where(h => h.joined).ToList(); if (l.Count == 0) { HUD.Toast("你還沒有夥伴"); back(); return; }
        var o = l.Select(x => { var h = x; var now = ById(h.steed); return ($"{h.name}{(now != null ? $"　現在騎「{now.Name}」" : "")}", (Action)(() => { GiveSteed(h, k); MyHorses(n); })); }).ToList(); o.Add(("返回", back)); HUD.Menu($"把「{k.Name}」給誰騎？", k.Stats, o.ToArray()); HUD.back = back;
    }
    /// <summary>測試用：讓兩派開戰。</summary>
    public void SetWarTest(Fac a, Fac b) { SetWar(a, b, true); declared[(int)b] = true; }
    void SaveHeroSteeds(SaveData d) => d.heroSteed = Heroes.Select(h => h.steed).ToArray();
    void LoadHeroSteeds(SaveData d) { for (int i = 0; i < Heroes.Length; i++) { var h = Heroes[i]; h.steed = d.heroSteed != null && i < d.heroSteed.Length ? d.heroSteed[i] : 0; if (h.npc && h.npc.mountId > 0) h.npc.Swap(null); } HeroSteeds(); }
}

public partial class Npc
{
    public int mountId; float mountMul = 1; public float MountHp => horseHp;
    public bool CanMount => !dead && !onWall && !posting && !lad && !parked && !dug.HasValue && !aboard && climb.Count == 0 && ag.enabled && ag.isOnNavMesh && !Game.I.IsCarrier(this);
    /// <summary>換坐騎；null 是還回去，原本就有馬的夥伴會換回自己的馬。</summary>
    public void Swap(Steed k)
    {
        if (Mounted) { DestroyImmediate(horseBody.gameObject); horse = null; horseBody = null; seated = false; hitbox.height = 1.85f; hitbox.center = Vector3.up * .93f; hitbox.radius = .36f; body.localPosition = Vector3.zero; ag.radius = .4f; ag.acceleration = 14; }
        mountId = k?.id ?? 0; mountMul = k == null ? 1 : Mathf.Clamp(k.Top / 14.5f, .8f, 1.9f); RideAt = 0; if (suit) SetKneel(false);
        if (k != null) { Mount(global::Horse.Coats[k.coat]); horseHp = k.Life; if (k.Divine) ag.acceleration = 16; } else if (hero != null && hero.mounted) Mount(global::Horse.AnyCoat);
        rends = GetComponentsInChildren<Renderer>(); foreach (var r in rends) if (r) r.enabled = visible;
    }
}
