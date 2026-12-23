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
        int g = GradeIdx, b = 8 + g * 3; money += b; service++; AddRel(allegiance, .5f);
        HUD.Toast(GradeIdx > g ? $"戰功卓著，升任{GradeName}！" : $"軍功賞金 {b} 大洋");
    }

    void SoldierOptions(Npc n, List<(string, Action)> o)
    {
        var f = n.fac;
        if (allegiance != f) { o.Add(($"入伍當兵（日餉 30，殺敵有賞）", () => { service = 0; Join(f); })); return; }
        if (quest == Quest.None) o.Add(("隨軍出征（150 大洋）", () => Campaign(n.site)));
    }

    void Campaign(Site from)
    {
        var to = World.Sites.Where(s => s.Capturable && s.owner != Fac.Player && AtWar(from.owner, s.owner)).OrderBy(s => Vector2.Distance(s.c, from.c)).FirstOrDefault();
        if (to == null) { HUD.Toast("眼下沒有可打的敵人"); return; }
        quest = Quest.Campaign; questFac = from.owner; questSite = to; campaignOld = to.owner; questPos = to.Pos; questReward = 150;
        questText = $"隨軍攻下{to.name}"; comrades.Clear(); comrades.AddRange(March(from.owner, from.Pos + new Vector3(0, 0, -12), to.Pos, 10));
        HUD.Toast($"大軍開拔，目標{to.name}！");
    }

    // ============================================================ 跑商
    static readonly string[] Ware = { "茶葉", "絲綢", "桐油" }; static readonly int[] WareBase = { 8, 24, 14 };
    public readonly int[] cargo = new int[3]; public const int CargoMax = 20; public int CargoCount => cargo.Sum();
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

    public void MarketMenu(Site s)
    {
        var o = new List<(string, Action)>(); string t = $"大洋 {money}　貨物 {CargoCount}/{CargoMax}\n\n各地行情（每天變動）";
        foreach (var x in local.Keys.OrderBy(k => Flat(k.Pos, s.Pos)).Take(6)) t += $"\n{x.name}：" + string.Join("　", Enumerable.Range(0, 3).Select(g => $"{Ware[g]} {WarePrice(x, g)}"));
        for (int i = 0; i < 3; i++)
        {
            int g = i, c = WarePrice(s, g);
            o.Add(($"買 5 份{Ware[g]}　{c * 5} 大洋（持有 {cargo[g]}）", () => { BuyWare(s, g, 5); MarketMenu(s); }));
            if (cargo[g] > 0) o.Add(($"賣出全部{Ware[g]}　收 {SellPrice(s, g) * cargo[g]} 大洋", () => { SellWare(s, g); MarketMenu(s); }));
        }
        o.Add(("離開", null)); HUD.Menu(s.name + "市集", t, o.ToArray());
    }

    int SellPrice(Site s, int g) => Mathf.Max(1, Mathf.RoundToInt(WarePrice(s, g) * .95f));

    public bool BuyWare(Site s, int g, int n)
    {
        int c = WarePrice(s, g) * n;
        if (CargoCount + n > CargoMax) { HUD.Toast("背不動了"); return false; }
        if (money < c) { HUD.Toast("大洋不夠"); return false; }
        money -= c; cargo[g] += n; return true;
    }

    public void SellWare(Site s, int g) { int v = SellPrice(s, g) * cargo[g]; money += v; cargo[g] = 0; HUD.Toast($"賣得 {v} 大洋"); Sfx.Play("coin", Player.I.transform.position); }

    // ============================================================ 商隊
    readonly List<Npc> caravan = new List<Npc>(); bool ambushed; Vector3 caravanFrom;

    void TradeOptions(Npc n, List<(string, Action)> o)
    {
        o.Add(("買賣貨物（各地價差）", () => MarketMenu(n.site)));
        if (quest == Quest.None) o.Add(("加入商隊當護衛（100 大洋）", () => StartCaravan(n.site)));
    }

    public void StartCaravan(Site from)
    {
        var to = World.Sites.Where(s => s.tavern != null && s != from).OrderBy(s => Flat(s.Pos, from.Pos)).Take(3).OrderBy(_ => Random.value).First();
        quest = Quest.Caravan; questFac = Fac.Civil; questSite = to; questPos = to.Pos; questReward = 100; ambushed = false; caravanFrom = from.tavern.Value;
        questText = $"護送商隊到{to.name}"; caravan.Clear();
        for (int i = 0; i < 3; i++)
        {
            var c = Npc.Make(i == 0 ? "CivGent" : "Farmer", Fac.Player, caravanFrom + new Vector3(i * 2 - 2, 0, 2), i == 0 ? Weapon.Pistol : Weapon.Rifle, true);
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
            questPos = c.transform.position; float left = Vector3.Distance(c.transform.position, questSite.Pos);
            if (!ambushed && left < Vector3.Distance(caravanFrom, questSite.Pos) * .5f)
            {
                ambushed = true; HUD.Toast("土匪埋伏！保護商隊！");
                var side = Vector3.Cross(questSite.Pos - c.transform.position, Vector3.up).normalized;
                foreach (var b in March(Fac.Bandit, c.transform.position + side * 32, c.transform.position, 4)) b.questTarget = true;
            }
            if (left < 14) { if (Vector3.Distance(c.transform.position, Player.I.transform.position) < 70) QuestDone(); else { HUD.Toast("你沒跟上商隊，拿不到酬勞"); EndQuest(); } }
        }
    }

    // ============================================================ 城外遭遇：土匪攔路、行商
    float wild = 50; readonly List<Npc> wildlings = new List<Npc>();
    void WildTick()
    {
        var p = Player.I.transform.position; wildlings.RemoveAll(n => !n || n.dead);
        foreach (var n in wildlings.ToArray()) if (Flat(n.transform.position, p) > 200) { Destroy(n.gameObject); wildlings.Remove(n); }
        if (InSettlement(p) || AutoTest.Running || (wild -= 1) > 0) return;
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
