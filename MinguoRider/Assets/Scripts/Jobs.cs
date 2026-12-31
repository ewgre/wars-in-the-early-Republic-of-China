using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>前期謀生：入伍領餉、隨軍出征、各地低買高賣、護送商隊。</summary>
public partial class Game
{
    // ============================================================ 當兵
    public int service;                                                    // 為所屬部隊擊倒的敵人數
    static readonly string[] Grade = { "新兵", "班長", "排長", "連長", "營長" };
    int GradeIdx => Mathf.Min(4, service / 6);
    public string GradeName => Grade[GradeIdx];
    public int SoldierPay => allegiance == Fac.Player ? 0 : 30 + GradeIdx * 20;
    readonly List<Npc> comrades = new List<Npc>(); Fac campaignOld;

    /// <summary>服役期間擊倒敵軍可領賞金。</summary>
    void Bounty(Npc n)
    {
        if (allegiance == Fac.Player || n.fac >= Fac.Civil || !war[(int)allegiance, (int)n.fac]) return;
        int g = GradeIdx, b = 8 + g * 3; money += b; service++; Aid(allegiance, .5f);
        HUD.Toast(GradeIdx > g ? $"戰功卓著，升任{GradeName}！" : $"軍功賞金 {b} 大洋");
    }

    void SoldierOptions(Npc n, List<(string, Action)> o)
    {
        var f = n.fac;
        if (allegiance != f) { if (Owned == 0 && f != Fac.Japan) o.Add(($"入伍當兵（日餉 30，殺敵有賞）", () => { service = 0; Join(f); })); return; }
        if (quest == Quest.None) o.Add(("隨軍出征（150 大洋）", () => Campaign(n.site)));
    }

    internal Site CampaignTarget(Site from)
    {
        var start = from.Pos + new Vector3(0, 0, -12);
        var path = new UnityEngine.AI.NavMeshPath();
        bool Reach(Site site) => World.OnNav(start, 12, out var a) && World.OnNav(site.Pos, 12, out var b)
            && UnityEngine.AI.NavMesh.CalculatePath(a, b, UnityEngine.AI.NavMesh.AllAreas, path)
            && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
        var to = World.Sites.Where(s => s.Capturable && s.isle == from.isle && s.owner != Fac.Player && AtWar(from.owner, s.owner))
            .OrderBy(s => Vector2.Distance(s.c, from.c)).FirstOrDefault(Reach);
        return to;
    }
    void Campaign(Site from)
    {
        var start = from.Pos + new Vector3(0,0,-12);
        var to = CampaignTarget(from);
        if (to == null) { HUD.Toast("眼下沒有可打的敵人"); return; }
        quest = Quest.Campaign; questFac = from.owner; questSite = to; campaignOld = to.owner; questPos = to.Pos; questReward = 150;
        questText = $"隨軍攻下{to.name}"; comrades.Clear(); comrades.AddRange(March(from.owner, start, to.Pos, 10));
        HUD.Toast($"大軍開拔，目標{to.name}！");
    }

    // ============================================================ 跑商
    public static readonly string[] Ware = { "茶葉", "絲綢", "桐油" }; static readonly int[] WareBase = { 8, 24, 14 };
    public readonly int[] cargo = new int[3]; /// <summary>一趟能帶的貨：自己 40 份，每名弟兄再多背一份，最多 120 份。</summary>
    public int CargoMax => Mathf.Min(120, 40 + Heads); public int CargoCount => cargo.Sum();
    readonly Dictionary<Site, float[]> local = new Dictionary<Site, float[]>();

    /// <summary>各地行情：產地便宜、外地貴，每天浮動。</summary>
    void RollPrices()
    {
        int k = 0;
        foreach (var s in World.Sites.Where(s => s.tavern != null))
        {
            var m = new float[3];
            for (int g = 0; g < 3; g++) m[g] = (k % 4 == g ? .6f : 1.15f) * Random.Range(.85f, 1.25f);
            local[s] = m; k++;
        }
    }

    public int WarePrice(Site s, int g) => Mathf.Max(1, Mathf.RoundToInt(WareBase[g] * local[s][g]));

    /// <summary>附近幾座城的行情，看哪裡賣得貴。</summary>
    public string Quotes(int g) { var p = Player.I.transform.position; return "行情　" + string.Join("　", local.Keys.Where(k => k != shop).OrderBy(k => Flat(k.Pos, p)).Take(6).Select(k => $"{k.name} {WarePrice(k, g)}")); }

    public int SellPrice(Site s, int g) => Mathf.Max(1, Mathf.Min(WarePrice(s, g) - 1, Mathf.RoundToInt(WarePrice(s, g) * .95f)));

    // ============================================================ 商隊
    readonly List<Npc> caravan = new List<Npc>(); bool ambushed; Vector3 caravanFrom;

    void TradeOptions(Npc n, List<(string, Action)> o)
    {
        if (n.role == Role.Keeper) o.Add((n.site != null && n.site.lost.Count > 0 ? $"買賣（有你的 {n.site.lost.Count} 件東西）" : "買賣", () => HUD.OpenBag(n)));
        if (quest == Quest.None && !Coop.Guest) o.Add(("加入商隊當護衛（100 大洋）", () => StartCaravan(n.site)));
    }

    bool penned; bool Pent(Vector3 p) => battle.site != null && Mathf.Max(Mathf.Abs(p.x - battle.site.c.x), Mathf.Abs(p.z - battle.site.c.y)) < battle.site.half + 2;
    public void StartCaravan(Site from)
    {
        var to = World.Sites.Where(s => s.tavern != null && s != from).OrderBy(s => Flat(s.Pos, from.Pos)).Take(3).OrderBy(_ => Random.value).First();
        quest = Quest.Caravan; questFac = Fac.Civil; questSite = to; questPos = to.Pos; questReward = 100; ambushed = false; caravanFrom = from.tavern.Value;
        questText = $"護送商隊到{to.name}"; caravan.Clear();
        for (int i = 0; i < 3; i++)
        {
            var c = Npc.Make(i == 0 ? "CivGent" : "Farmer", Fac.Player, caravanFrom + new Vector3(i * 2 - 2, 0, 2), i == 0 ? Weapon.Pistol : Weapon.Rifle, true, null, true);
            c.squad = true; c.neutral = true; c.maxHp = c.hp = 160; c.title = i == 0 ? "商隊東家" : "商隊夥計"; c.march = to.Pos + new Vector3(i * 2, 0, 4); caravan.Add(c);
        }
        HUD.Toast($"商隊出發前往{to.name}，跟緊並保護他們");
    }

    void JobTick()
    {
        if (quest == Quest.Campaign)
        {
            if (questSite.owner == questFac || questSite.owner == Fac.Player) QuestDone();
            else if (comrades.All(c => !c || c.dead)) { HUD.Toast("出征部隊全軍覆沒，任務失敗"); EndQuest(); }
        }
        else if (quest == Quest.Caravan)
        {
            var c = caravan[0];
            if (!c || c.dead) { HUD.Toast("商隊東家遇害，任務失敗"); EndQuest(); return; }
            if (Shut && battle != null && (Pent(c.transform.position) || Pent(questSite.Pos))) { if (!penned) { penned = true; HUD.Toast($"{battle.site.name}正在打仗，城門關著，商隊要等開門才能走"); } } else penned = false;
            questPos = c.transform.position; float left = Vector3.Distance(c.transform.position, questSite.Pos);
            if (!ambushed && left < Vector3.Distance(caravanFrom, questSite.Pos) * .5f)
            {
                ambushed = true; HUD.Toast("土匪埋伏！保護商隊！");
                var side = Vector3.Cross(questSite.Pos - c.transform.position, Vector3.up).normalized;
                foreach (var b in March(Fac.Bandit, c.transform.position + side * 32, c.transform.position, 4)) b.questTarget = true;
            }
            if (left < 14) { if (Vector3.Distance(c.transform.position, Coop.Closest(c.transform.position)) < 70) QuestDone(); else { HUD.Toast("你沒跟上商隊，拿不到酬勞"); EndQuest(); } }
        }
    }

    // ============================================================ 城外遭遇：土匪攔路、行商
    float wild = 50; readonly List<Npc> wildlings = new List<Npc>();
    void WildTick()
    {
        var p = Player.I.transform.position; wildlings.RemoveAll(n => !n || n.dead);
        foreach (var n in wildlings.ToArray()) if (Flat(n.transform.position, p) > 200) { Destroy(n.gameObject); wildlings.Remove(n); }
        if (InRing || InSettlement(p) || AutoTest.Running || (wild -= 1) > 0) return;
        wild = Random.Range(60, 130); Encounter(Random.value < .6f);
    }

    public bool Encounter(bool bandits)
    {
        var p = Player.I.transform.position; var at = p + Quaternion.Euler(0, Random.Range(-50f, 50f), 0) * Player.I.CamForward * 60;
        if (!World.OnNav(at, 8, out at)) return false;
        if (bandits) { foreach (var b in March(Fac.Bandit, at, p, Random.Range(3, 6))) wildlings.Add(b); HUD.Toast("前方有土匪攔路！"); return true; }
        var m = Npc.Make("CivGent", Fac.Civil, at, null); m.role = Role.Merchant; m.title = "行腳商人"; m.site = World.Sites.Where(s => s.tavern != null).OrderBy(s => Flat(s.Pos, at)).First();
        wildlings.Add(m); HUD.Toast("路旁有位行腳商人"); return true;
    }

    void EndJobs()
    {
        foreach (var c in caravan) if (c && !c.dead) Destroy(c.gameObject, 20);
        caravan.Clear(); comrades.Clear();
    }
}
