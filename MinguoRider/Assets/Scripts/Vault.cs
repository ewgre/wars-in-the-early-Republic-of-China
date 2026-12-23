using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>物品庫（錢莊）與倒下後的勝負判定。</summary>
public partial class Game
{
    // ============================================================ 物品庫：每一座各自獨立，一定要到當地才能存取；死亡與被俘都不受影響
    public const int VaultMax = 40; Site vaultSite; readonly List<int> noVault = new List<int>();
    /// <summary>目前打開的那一座物品庫。</summary>
    public List<int> vault => vaultSite != null ? vaultSite.store : noVault; public int vaultMoney { get => vaultSite != null ? vaultSite.cash : 0; set { if (vaultSite != null) vaultSite.cash = value; } }
    public void UseVault(Site s) => vaultSite = s; public string VaultName => vaultSite != null ? vaultSite.name : "";
    static int VaultCost(Site s) => s.kind == SiteKind.Town ? 200 : 100;

    void VaultOption(Npc n, List<(string, Action)> o)
    {
        var s = n.site; if (s == null || s.kind == SiteKind.Fort) return;
        if (s.vault) { o.Add(($"打開物品庫（存有 {s.cash} 大洋、{s.store.Count} 件東西）", () => HUD.OpenBag(n, true))); return; }
        o.Add(($"購買{s.name}的物品庫，可存錢存東西　{VaultCost(s)} 大洋", () => BuyVault(n)));
    }

    void BuyVault(Npc n)
    {
        if (!Pay(VaultCost(n.site))) return;
        n.site.vault = true; HUD.Toast($"買下{n.site.name}的物品庫！東西和錢只能在這裡存取，死掉也不會不見"); HUD.OpenBag(n, true);
    }

    /// <summary>正數存入，負數取出；超過就有多少算多少。</summary>
    public void Bank(int m)
    {
        m = m > 0 ? Mathf.Min(m, money) : -Mathf.Min(-m, vaultMoney); if (m == 0) { HUD.Toast("沒有錢可以存取"); return; }
        money -= m; vaultMoney += m; Sfx.Play("coin", Player.I.transform.position); HUD.Toast(m > 0 ? $"存入 {m} 大洋" : $"取出 {-m} 大洋");
    }

    // ============================================================ 倒下：昏迷時弟兄們繼續打，打贏就被送到旅館，打輸才被俘
    public int downFriends, downFoes; public readonly List<Npc> downList = new List<Npc>(); float downFor, downCheck; int verdict;
    public bool Down => downT > 0; public bool Waiting => downT > 0 && downFriends > 0;

    public void PlayerDown(Actor from) { captor = from; downT = 1; downFor = downCheck = 0; verdict = 0; downFriends = downFoes = 0; downList.Clear(); HUD.Toast("你倒下了……"); }

    void CountDown()
    {
        var at = Player.I.transform.position; var friends = downList; friends.Clear(); downFoes = 0;
        foreach (var a in Actor.All) if (a is Npc n && !n.dead && Flat(n.transform.position, at) < 120 && (n.fac == Fac.Player || n.ally || allegiance != Fac.Player && n.fac == allegiance)) friends.Add(n);
        foreach (var a in Actor.All) if (a is Npc n && !n.dead && n.w != null && !friends.Contains(n) && Flat(n.transform.position, at) < 90 && friends.Any(f => Hostile(n, f))) downFoes++;
        downFriends = friends.Count;
    }

    void DownTick(float dt)
    {
        downFor += dt; bool skip = Waiting && Input.GetKeyDown(KeyCode.Space);
        if (!skip && (downCheck -= dt) > 0) return;
        downCheck = 1; CountDown();
        if (verdict != 0) { if (verdict > 0) Rescue(); else Revive(); return; }
        if (downFor < 3.5f && !skip) return;
        bool big = battle != null && battle.live && battle.side >= 0 && Flat(battle.pos, Player.I.transform.position) < 200;
        int us = big ? battle.side == 0 ? battle.Na : battle.Nb : downFriends, them = big ? battle.side == 0 ? battle.Nb : battle.Na : downFoes;
        if (!big && downFriends == 0) Revive();
        else if (!big && downFoes == 0) Rescue();
        else if (skip || downFor > (big ? 300 : 75)) { if (us >= them) Rescue(); else Revive(); }
    }

    /// <summary>自己人打贏了：在最近的安全旅館醒來，錢、裝備、部隊與馬都還在。</summary>
    public void Rescue()
    {
        var p = Player.I; var at = p.transform.position; downT = -1;
        for (int i = 0; i < heat.Length; i++) if (!declared[i]) heat[i] = 0;
        CalmNations(); Forget(); foreach (var l in legends) if (l.npc && !l.npc.dead) { l.npc.angry = false; l.npc.target = null; l.npc.hp = l.npc.maxHp; }
        var s = World.Sites.Where(x => x.tavern != null && !Enemy(x.owner)).OrderBy(x => Flat(x.Pos, at) + (battle != null && Flat(x.Pos, battle.pos) < 260 ? 1000 : 0)).FirstOrDefault();
        var wake = s != null ? s.tavern.Value + new Vector3(2, 0, 2) : WakePlace(captor as Npc).pos; string name = s != null ? s.name + "的旅館" : "路邊茶棚";
        var h = Horse.All.Where(x => x && x.owned && !x.dead && Flat(x.transform.position, at) < 150).OrderBy(x => Flat(x.transform.position, at)).FirstOrDefault();
        p.Respawn(wake); if (h) h.JumpTo(p.transform.position + new Vector3(4, 0, 3));
        int k = 0; foreach (var n in party) if (n && !n.dead) { float a = k++ * .9f; n.target = null; n.JumpTo(p.transform.position + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (3 + k * .25f)); }
        Rest(); lastLocal = null; World.Hour += 6; if (World.Hour >= 24) World.Hour -= 24;
        HUD.Menu("在旅館醒來", $"你昏迷後，弟兄們打贏了，把你抬到{name}養傷。\n\n・生命與體力全滿\n・{money} 大洋、裝備和物品都還在\n・還有 {party.Count} 名部下跟著你", ("繼續", null));
    }
}
