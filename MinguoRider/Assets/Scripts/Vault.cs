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
        if (s.vault) { o.Add(($"打開物品庫（{s.name}獨立存放，存有 {s.cash} 大洋、{s.store.Count} 件東西）", () => HUD.OpenBag(n, true))); return; }
        o.Add(($"購買{s.name}的物品庫　{VaultCost(s)} 大洋", () => BuyVault(n)));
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
    public int downFriends, downFoes; public readonly List<Npc> downList = new List<Npc>(); float downFor, downCheck; int verdict, downQuiet, downSide = -1; const float DownR = 170;      // downSide：打倒你的那一派
    public bool Down => downT > 0; public bool Waiting => downT > 0 && downFriends > 0; int downAlone;

    public void PlayerDown(Actor from) { captor = from; downT = 1; downFor = downCheck = 0; verdict = downQuiet = downAlone = 0; downSide = from is Npc c && !c.ally && c.fac != Fac.Player && (c.fac < Fac.Civil || c.fac == Fac.Police) ? (int)Side(c) : -1; downFriends = downFoes = 0; downList.Clear(); Shun(); CarryReset(); HUD.Toast("你倒下了……"); }

    void CountDown()
    {
        var at = Player.I.transform.position; var friends = downList; friends.Clear(); downFoes = 0;
        foreach (var a in Actor.All) if (a is Npc n && !n.dead && Flat(n.transform.position, at) < 120 && (n.fac == Fac.Player || n.ally || allegiance != Fac.Player && n.fac == allegiance)) friends.Add(n);
        foreach (var a in Actor.All)       // 還沒動手的敵軍、站得遠的槍手都要算，不然人家大軍還在就說打贏了
        {
            if (!(a is Npc n) || n.dead || n.w == null || n.routed || n.neutral || friends.Contains(n)) continue; var q = n.transform.position; if (Flat(q, at) > DownR && !friends.Any(f => Flat(q, f.transform.position) < 70)) continue;
            if ((n.fac < Fac.Civil || n.fac == Fac.Police) && (int)Side(n) == downSide || friends.Any(f => Hostile(n, f))) { downFoes++; hunters.Add(n); }
        }
        downFriends = friends.Count;
    }

    void DownTick(float dt)
    {
        downFor += dt; if ((swapT -= dt) <= 0) { swapT = .2f; if (!carrier || carrier.dead) CarryTick(); SmokeTick(); } bool skip = downFor > 1 && Input.GetKeyDown(KeyCode.Space);
        if (!skip && (downCheck -= dt) > 0) return;
        downCheck = 1; CountDown(); CarryTick(); downQuiet = downFoes == 0 ? downQuiet + 1 : 0; downAlone = downFriends == 0 ? downAlone + 1 : 0;
        if (verdict > 0) { Rescue(); return; } if (verdict < 0 && !carrier) { Revive(); return; }
        if (downFor < 3.5f && !skip) return;
        if (Carried)      // 正被扛著逃：到了城裡，或甩掉所有追兵
        {
            var me = Player.I.transform.position; if (refuge != null && Flat(me, refuge.Pos) < refuge.r * .6f) Escape(); else if (downQuiet >= 4) { if (HuntersGone) Rescue(); else if (Flat(me, downAt) > 60) Escape(); }
            else if (downFor > 240) Revive(); return;
        }
        bool big = battle != null && battle.live && battle.side >= 0 && Flat(battle.pos, Player.I.transform.position) < 200;
        int us = big ? battle.side == 0 ? battle.Na : battle.Nb : downFriends, them = big ? battle.side == 0 ? battle.Nb : battle.Na : downFoes;
        if (!big && downFriends == 0) Revive(); else if (downAlone >= 4) { if (us > them) Rescue(); else Revive(); }      // 大軍還在打，但身邊一個自己人都沒有：沒人可看，不要讓玩家對著畫面乾等
        else if (!big && downQuiet >= 4) Rescue();      // 連續幾秒都沒有敵人才算打贏
        else if (skip || downFor > (big ? 300 : 75)) { if (us > them) Rescue(); else Revive(); }
    }

    /// <summary>自己人打贏了：在最近的安全旅館醒來，錢、裝備、部隊與馬都還在。</summary>
    public void Rescue(Site to = null, string who = null)
    {
        var p = Player.I; var at = p.transform.position; downT = -1; bool war = verdict > 0;
        for (int i = 0; i < heat.Length; i++) if (!declared[i]) heat[i] = 0;
        CalmNations(); Forget(); foreach (var l in legends) if (l.npc && !l.npc.dead) { l.npc.angry = false; l.npc.target = null; l.npc.hp = l.npc.maxHp; }
        var s = World.Sites.Where(x => x.tavern != null && Shelter(x)).OrderBy(x => Flat(x.Pos, at) + Peril(x) + (FoeNear(x.Pos) ? 4000 : 0) + (battle != null && Flat(x.Pos, battle.pos) < 260 ? 1000 : 0)).FirstOrDefault();
        if (to != null) s = to; var wake = to != null ? to.Pos + (to.kind == SiteKind.Town ? new Vector3(4, 0, 14) : new Vector3(5, 0, -5)) : s != null ? s.tavern.Value + new Vector3(2, 0, 2) : WakePlace(captor as Npc).pos; string name = s != null ? s.name + "的旅館" : "路邊茶棚";
        var h = Horse.All.Where(x => x && x.Mine && Mathf.Min(Flat(x.transform.position, at), Flat(x.transform.position, downAt)) < 150).OrderBy(x => Flat(x.transform.position, at)).FirstOrDefault();
        p.Respawn(wake); if (h) h.JumpTo(p.transform.position + new Vector3(4, 0, 3));
        int k = 0; foreach (var n in party) if (n && !n.dead) { float a = k++ * 2.4f; n.target = null; n.JumpTo(p.transform.position + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (3 + Mathf.Sqrt(k) * 1.2f)); }
        Rest(); lastLocal = null; World.Hour += 6; if (World.Hour >= 24) World.Hour -= 24;
        if (to != null) HUD.Menu("逃出來了", $"{who}扛著你一路殺出重圍，逃進了{to.name}。\n\n・生命與體力全滿\n・{money} 大洋、裝備和物品都還在\n・還有 {Heads} 名部下跟著你", ("繼續", () => Web.Break("wake")));
        else HUD.Menu("在旅館醒來", $"你昏迷後，{(war ? "我方大軍打贏了這場會戰" : downFoes == 0 ? "弟兄們打退了敵人" : "弟兄們占了上風，把你搶了出來")}，送你到{name}養傷。\n\n・生命與體力全滿\n・{money} 大洋、裝備和物品都還在\n・還有 {Heads} 名部下跟著你", ("繼續", () => Web.Break("wake")));
    }
}
