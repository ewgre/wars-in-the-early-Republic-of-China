using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>部隊：士兵的經驗與升級、留在村莊當守軍、夥伴的技能與裝備。</summary>
public partial class Game
{
    // ============================================================ 士兵。unit：0 派系 1 兵種 2 階級 3 經驗 4 武器 5 騎馬
    public const int RankMax = 3, UnitLen = 6, StashMax = 20;
    static readonly int[] RankXp = { 50, 120, 260 }, RankCost = { 25, 60, 120 };
    static readonly string[] RankName = { "新兵", "老兵", "精銳", "王牌" }, KindName = { "步兵", "騎兵", "衛隊", "精兵" };
    public static int KeyOf(int[] u) => u[0] * 100 + u[1] * 10 + u[2];
    public static string UnitName(int key) => Factions.Name[key / 100] + KindName[key / 10 % 10] + "・" + (key % 10 > 0 && key % 10 >= Trait.TopRank(key / 100) ? Trait.Ace(key / 100) : RankName[key % 10]);
    public static bool CanUp(int[] u) => u[2] < Trait.TopRank(u[0]) && u[3] >= RankXp[u[2]];
    public static int UpCost(int key) => key % 10 < Trait.TopRank(key / 100) ? RankCost[key % 10] : 0;
    public IEnumerable<Npc> Men(int key) => party.Where(n => n && n.unit != null && KeyOf(n.unit) == key);

    public static int NextXp(int key) => key % 10 < Trait.TopRank(key / 100) ? RankXp[key % 10] : 0;
    /// <summary>兵種和階級決定武器。以前隨機拿到比較好的連發槍就留著，不收回。</summary>
    void FitArm(int[] u, Npc n)
    {
        var now = Weapon.All[u[4]]; int id = Trait.ArmOf(u[0], u[1], u[2], u[5] == 1, Leads(u)); var w = Weapon.All[id]; if (now.auto && (!w.auto || now.Heavy && !w.Heavy)) return; u[4] = id; if (n && n.w != w) n.Arm(w);
    }
    /// <summary>讀檔後，把舊紀錄裡隨機的武器換成固定的。</summary>
    void FitAll() { foreach (var n in party) if (n && n.unit != null) FitArm(n.unit, n); foreach (var r in rear) FitArm(r.u, null); foreach (var s in World.Sites) foreach (var u in s.stash) FitArm(u, null); foreach (var h in Heroes) foreach (var u in h.squad) FitArm(u, null); }
    public static string ArmName(int key, int up = 0) => Weapon.All[Trait.ArmOf(key / 100, key / 10 % 10, key % 10 + up, key / 10 % 10 == 1 || key / 10 % 10 == 2)].name;
    static void RankStats(Npc n, int f) { Trait.Of((Fac)f).Grow(ref n.maxHp, ref n.dmgMul, ref n.armor, ref n.aimMul, ref n.meleeMul); n.maxHp = Mathf.Round(n.maxHp); n.hp = n.maxHp; }

    /// <summary>依紀錄把一名士兵重新做出來：兵種、階級、武器與馬都一樣。</summary>
    Npc Raise(int[] u, Vector3 p)
    {
        FitArm(u, null); var f = (Fac)u[0]; Npc n;
        if (u[1] == 2) { n = GuardRider(f, p); n.Arm(Weapon.All[u[4]]); } else { n = Npc.Make(Factions.Model[u[0]], f, p, Weapon.All[u[4]], u[5] == 1); var (bh, bd) = Trait.Base(u[1] == 0 && u[5] == 1 ? 1 : u[1]); Trait.Of(f).Apply(n, bh, bd); }
        for (int i = 0; i < u[2]; i++) RankStats(n, u[0]); n.elite = u[1] >= 2; n.origin = f; n.kind = u[1]; n.unit = u; if (mates.ContainsKey(u)) { if (IsCaptain(n)) Boost(n); Nameplate(n); } return n;
    }

    /// <summary>人越多排得越寬：十幾人四人一排，兩百人二十人一排。</summary>
    public static int Wide(int n) => Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(n * 2)), 4, 20);

    /// <summary>帶得多時一次招十名。</summary>
    void Ten(Action<string, int, Action> buy, string t, int c, Action a) { int k = Mathf.Min(10, PartyMax - OwnMen); if (PartyMax >= 30 && k >= 5) buy($"{t} ×{k}", c * k, () => { for (int i = 0; i < k; i++) a(); }); }

    float hintAt = -99;
    void UnitXp(Npc n, int k)
    {
        if (n.hero != null) { HeroXp(n.hero, k); return; }
        if (n.unit == null) return; bool was = CanUp(n.unit); n.unit[3] += k; if (was || !CanUp(n.unit) || Time.time - hintAt < 20) return; hintAt = Time.time; HUD.Toast("有弟兄練出本事了，按 P 打開部隊幫他升級");
    }

    /// <summary>花錢讓經驗足夠的士兵升一階，最多 max 人。</summary>
    public int Upgrade(int key, int max = 1)
    {
        int k = 0; foreach (var n in Men(key).Where(x => CanUp(x.unit)).ToList())
        {
            if (k >= max || !Pay(UpCost(key))) break; var u = n.unit; u[3] -= RankXp[u[2]]; u[2]++; RankStats(n, u[0]); k++;
            FitArm(u, n);      // 每升一階換上那一階的武器
        }
        foreach (var u in rear.Select(r => r.u).Where(x => KeyOf(x) == key && CanUp(x)).ToList()) { if (k >= max || !Pay(UpCost(key))) break; u[3] -= RankXp[u[2]]; u[2]++; FitArm(u, null); k++; }
        if (k > 0) HUD.Toast($"{k} 名{UnitName(key)}升為{UnitName(key + 1)}，戰力 {Trait.Might(key)} → {Trait.Might(key + 1)}"); else if (!Units.Any(x => KeyOf(x) == key && CanUp(x))) HUD.Toast("經驗還不夠，讓他們多殺幾個敵人"); return k;
    }

    /// <summary>全軍一次升完要多少錢、有幾個人升得了；經驗夠升好幾階的一起算。</summary>
    public (int men, int cost) UpPlan() { int m = 0, c = 0; foreach (var u in Units) { if (!CanUp(u)) continue; m++; int xp = u[3], top = Trait.TopRank(u[0]); for (int r = u[2]; r < top && xp >= RankXp[r]; r++) { xp -= RankXp[r]; c += RankCost[r]; } } return (m, c); }
    /// <summary>全軍升級：經驗夠的全部升，能升幾階就升幾階。從低階開始，錢不夠時最多人升得到。傳回升了幾人。</summary>
    public int UpgradeAll()
    {
        int had = money; var done = new HashSet<int[]>(); var all = party.Where(n => n && !n.dead && n.unit != null).Select(n => (u: n.unit, n)).Concat(rear.Select(r => (u: r.u, n: (Npc)null))).ToList(); if (!all.Any(x => CanUp(x.u))) { HUD.Toast("經驗還不夠，讓他們多殺幾個敵人"); return 0; }
        for (int r = 0; r < RankMax; r++) foreach (var (u, n) in all) if (u[2] == r && CanUp(u) && money >= RankCost[r]) { money -= RankCost[r]; u[3] -= RankXp[r]; u[2]++; if (n) RankStats(n, u[0]); done.Add(u); }
        foreach (var (u, n) in all) if (done.Contains(u)) FitArm(u, n); int left = all.Count(x => CanUp(x.u)); if (done.Count > 0) { Sfx.Play("coin", Player.I.transform.position); HUD.Toast($"全軍升級：{done.Count} 人升級，花了 {had - money} 大洋"); } if (left > 0) HUD.Toast($"大洋不夠，還有 {left} 人等著升級"); return done.Count;
    }

    // ============================================================ 留守村莊
    /// <summary>人在哪一座村莊裡；不在村莊就是 null。</summary>
    public Site Camp { get { var s = Local; return s.kind == SiteKind.Village && Flat(s.Pos, Player.I.transform.position) < 45 ? s : null; } }

    void Settle(Npc n, Site s) { n.lead = null; n.fac = Fac.Player; n.post = n.site = s; n.follower = false; n.target = null; n.home = s.Pos; n.wander = 14; s.npcs.Add(n); }

    /// <summary>把部下留在目前的村莊當守軍，只有友軍或中立的村莊可以。</summary>
    public int Leave(int key, int max = 1)
    {
        var s = Camp; if (s == null) { HUD.Toast("要走進村莊才能把部隊留下"); return 0; }
        if (AtWar(Fac.Player, s.owner)) { HUD.Toast($"{s.name}是敵方的村莊，不能把部隊留在這裡"); return 0; }
        int k = 0; foreach (var n in Men(key).Where(x => !x.dead).ToList()) { if (k >= max) break; if (s.stash.Count >= StashMax) { HUD.Toast($"{s.name}最多駐守 {StashMax} 人"); break; } party.Remove(n); s.stash.Add(n.unit); Settle(n, s); k++; }
        foreach (var r in rear.Where(x => KeyOf(x.u) == key).ToList()) { if (k >= max || s.stash.Count >= StashMax) break; rear.Remove(r); s.stash.Add(r.u); k++; }
        if (k > 0) HUD.Toast($"{k} 名{UnitName(key)}留在{s.name}當守軍"); return k;
    }

    /// <summary>領回駐守的部隊：一定要人在那座村莊。</summary>
    public int Fetch(int key, int max = 1)
    {
        var s = Camp; if (s == null) { HUD.Toast("要到部隊駐守的村莊才能領回"); return 0; } int k = 0;
        foreach (var u in s.stash.Where(x => KeyOf(x) == key).ToList())
        {
            if (k >= max) break; if (OwnMen >= PartyMax) { HUD.Toast(skill[2] >= CapOf(2) ? "隊伍已滿" : "隊伍已滿，提升統帥技能可以帶更多人"); break; }
            s.stash.Remove(u); var n = s.npcs.FirstOrDefault(x => x && !x.dead && x.unit == u); k++;
            if (n) { s.npcs.Remove(n); n.site = n.post = null; n.follower = true; n.target = null; party.Add(n); } else Enlist(Raise(u, Player.I.transform.position + new Vector3(Random.Range(-4f, 4f), 0, Random.Range(-4f, 4f))));
        }
        if (k > 0) HUD.Toast($"{k} 名{UnitName(key)}歸隊"); return k;
    }

    public void Dismiss(int key) { var b = rear.Where(r => KeyOf(r.u) == key).OrderBy(r => r.u[3]).FirstOrDefault(); if (b != null) { rear.Remove(b); mates.Remove(b.u); HUD.Toast($"一名{UnitName(key)}領了路費回鄉"); return; } var n = Men(key).OrderBy(x => x.unit[3]).FirstOrDefault(); if (!n) return; party.Remove(n); mates.Remove(n.unit); Destroy(n.gameObject); HUD.Toast($"一名{UnitName(key)}領了路費回鄉"); }

    /// <summary>據點載入時，讓駐守的弟兄出現在村裡。</summary>
    void FillStash(Site s) { foreach (var u in s.stash) if (!s.npcs.Any(x => x && x.unit == u)) { var n = Raise(u, Near(s, 10)); Settle(n, s); n.dmgMul *= gear; Corps(n); n.Band(); } }

    // ============================================================ 夥伴：技能與裝備
    public static readonly string[] HeroSkill = { "生命", "攻擊", "槍法", "統帥" }; static readonly string[] HeroText = { "生命上限 +20", "傷害 +7%", "準度 +6%", "多帶 2 名士兵" };

    void HeroXp(Hero h, int k)
    {
        h.xp += k; bool up = false; while (h.xp >= Need(h.level)) { h.xp -= Need(h.level); h.level++; h.points++; up = true; }
        if (up) HUD.Toast($"{h.name}升到 {h.level} 級！按 P 幫他分配技能點");
    }

    /// <summary>依技能與穿戴重算夥伴的能力與外觀。</summary>
    public void Refit(Hero h)
    {
        var n = h.npc; if (!n || n.dead) return; float r = n.maxHp > 0 ? n.hp / n.maxHp : 1;
        n.maxHp = h.hp0 + h.extra + h.skill[0] * 20; n.armor = h.tough; n.meleeMul = h.melee; n.speedMul = h.speed; n.reloadMul = h.reload; n.aimMul = h.aim * Mathf.Pow(.94f, h.skill[2]); n.dmgMul = h.dmg * gear * (1 + h.skill[1] * .07f);
        foreach (int k in h.worn) { if (k < 0) continue; var g = Gear.All[k]; n.maxHp += g.hp; n.armor *= 1 - g.guard; n.meleeMul += g.melee; n.speedMul += g.speed; n.aimMul *= 1 - g.aim; n.reloadMul *= 1 - g.reload; }
        n.hp = n.maxHp * r; if (n.w != h.Held) n.Arm(h.Held); if (n.Known != h.name) n.Become(h.name); n.Dress(h.worn, h.model == "CivWoman");
    }

    public bool HeroLearn(Hero h, int i) { if (h.points <= 0 || h.skill[i] >= h.cap[i]) return false; h.points--; h.skill[i]++; Refit(h); Sfx.Play("coin", Player.I.transform.position); return true; }
    public static string HeroSummary(Hero h) { var n = h.npc; return $"減傷 {(1 - n.armor) * 100:0}%　生命 {n.hp:0}/{n.maxHp:0}　傷害 ×{n.dmgMul:0.00}　近戰 +{(n.meleeMul - 1) * 100:0}%　腳程 +{(n.speedMul - 1) * 100:0}%　準度 +{(1 - n.aimMul) * 100:0}%"; }

    public void HeroMenu(Hero h)
    {
        if (h.guard != null) { GuardMenu(h); return; } if (h.roam) { RoamMenu(h); return; } if (!h.joined || !h.npc) { HUD.OpenParty(); return; } var o = new List<(string, Action)> { ("換裝備與武器", () => HUD.OpenFit(h)) }; HeroOrders(h, o);
        for (int i = 0; i < 4; i++) { int k = i; o.Add(($"{HeroSkill[i]}　{h.skill[i]}/{h.cap[i]}　{(h.skill[i] >= h.cap[i] ? "已滿" : "加一點：" + HeroText[i])}", () => { if (!HeroLearn(h, k)) HUD.Toast(h.skill[k] >= h.cap[k] ? HeroSkill[k] + "已經練滿了" : $"{h.name}沒有技能點，讓他多殺敵"); HeroMenu(h); })); }
        if (Array.IndexOf(Heroes, h) >= HeroBase) o.Add(("讓他離開", () => DismissMenu(h))); o.Add(("返回部隊", HUD.OpenParty)); HUD.Menu($"{h.name}（{h.role}）", $"{h.forte}\n等級 {h.level}　　經驗 {h.xp}/{Need(h.level)}　　可用技能點 {h.points}\n武器　{h.Held.name}\n{HeroSummary(h)}", o.ToArray()); HUD.back = HUD.OpenParty;
    }

    // ============================================================ 存檔
    static int[] Flat6(IEnumerable<int[]> l) => l.SelectMany(u => u).ToArray();
    static int[] Cut(int[] a, int i) => a.Skip(i * UnitLen).Take(UnitLen).ToArray();
    void SaveParty(SaveData d)
    {
        d.units = Flat6(Units); d.stash = Flat6(World.Sites.SelectMany(s => s.stash)); d.stashAt = World.Sites.SelectMany((s, i) => s.stash.Select(_ => i)).ToArray();
        d.storeItem = World.Sites.SelectMany(s => s.store).ToArray(); d.storeAt = World.Sites.SelectMany((s, i) => s.store.Select(_ => i)).ToArray(); d.cash = World.Sites.Select(s => s.cash).ToArray();
        d.lostItem = World.Sites.SelectMany(s => s.lost).ToArray(); d.lostAt = World.Sites.SelectMany((s, i) => s.lost.Select(_ => i)).ToArray();
        d.heroLv = Heroes.SelectMany(h => new[] { h.xp, h.level, h.points, h.skill[0], h.skill[1], h.skill[2], h.Held.Id, h.extra }.Concat(h.worn).Append(h.skill[3])).ToArray(); d.face = Player.I.face; d.shape = Player.I.shape; SaveGuards(d); SaveHeroSteeds(d);
    }

    /// <summary>先還原各地的物品庫、守軍與夥伴的成長；沒有這些資料的舊存檔會自動換算。</summary>
    void LoadParty(SaveData d)
    {
        foreach (var s in World.Sites) { s.stash.Clear(); s.store.Clear(); s.lost.Clear(); s.cash = 0; } vaultSite = null; if (d.lostAt != null && d.lostItem != null) for (int i = 0; i < d.lostAt.Length; i++) World.Sites[d.lostAt[i]].lost.Add(d.lostItem[i]);
        if (d.stashAt != null && d.stash != null) for (int i = 0; i < d.stashAt.Length; i++) World.Sites[d.stashAt[i]].stash.Add(Cut(d.stash, i));
        if (d.cash != null && d.cash.Length == World.Sites.Count) { for (int i = 0; i < d.cash.Length; i++) World.Sites[i].cash = d.cash[i]; for (int i = 0; i < d.storeAt.Length; i++) World.Sites[d.storeAt[i]].store.Add(d.storeItem[i]); }
        else if (d.vaultMoney > 0 || d.vault != null && d.vault.Length > 0)      // 以前各地互通，全部放到離你最近的那一座
        {
            var s = World.Sites.Where(x => x.vault).OrderBy(x => Flat(x.Pos, d.pos)).FirstOrDefault(); if (s != null) { s.cash = d.vaultMoney; s.store.AddRange(d.vault); HUD.Toast($"物品庫改為各地獨立，你原本的庫存都在{s.name}"); }
        }
        for (int i = 0; i < Heroes.Length; i++)
        {
            var h = Heroes[i]; int L = d.heroLv != null && d.heroLv.Length == Heroes.Length * 13 ? 13 : 14; bool ok = d.heroLv != null && d.heroLv.Length == Heroes.Length * L; int[] a = ok ? d.heroLv.Skip(i * L).Take(L).ToArray() : new[] { 0, 1, 0, 0, 0, 0, h.w.Id, 0 }.Concat(h.start).ToArray(); h.skill[3] = a.Length > 13 ? a[13] : 0;
            h.xp = a[0]; h.level = a[1]; h.points = a[2]; for (int k = 0; k < 3; k++) h.skill[k] = a[3 + k]; h.arm = Weapon.All[a[6]]; h.extra = a[7]; for (int k = 0; k < 5; k++) h.worn[k] = a[8 + k];
        }
        Player.I.SetFace(d.face, d.shape);
    }
}

/// <summary>部隊畫面：左邊是跟著你的人，右邊是這座村莊的守軍。</summary>
public partial class HUD
{
    bool troops, selHere; int selKey = -1; Vector2 scA, scB; public static bool PartyOpen => I && I.troops;
    internal static IEnumerable<Site> GuardOrder(Game g) => World.Sites.Where(s => s.stash.Count > 0).OrderByDescending(g.Threatened);
    public static void OpenParty() { if (Coop.Guest) { Coop.MenMenu(); return; } Shut(); I.troops = true; I.selKey = -1; }

    void PartyPanel(Game g)
    {
        const float w = 1400, h = 900, cw = 655; float x = W / 2 - w / 2, y = 90; var camp = g.Camp; Box(0, 0, W, H, new Color(0, 0, 0, .45f)); Box(x, y, w, h, new Color(Ink.r, Ink.g, Ink.b, .96f)); Box(x, y, 6, h, Red);
        Label(x + 30, y + 18, 300, 60, "部隊", big, Gold); if (g.LedMen > 0) Label(x + 200, y + 64, 1100, 30, $"將領帶 {g.LedMen}（不佔名額）", txt, Gold); Label(x + 200, y + 34, 1100, 34, $"人數 {g.OwnMen}/{g.PartyMax}{(g.rear.Count > 0 ? $"（後備 {g.rear.Count}）" : "")}　　大洋 {g.money}　　每日軍餉 {g.Upkeep}", txt, Paper);
        bool Row(float ry, string a, string b, bool sel, Color c) { bool hit = GUI.Button(new Rect(0, ry, cw - 24, 46), a, btn); if (sel) Box(0, ry, 5, 46, Gold); Label(cw - 330, ry + 9, 292, 30, b, Right(small), c); small.alignment = TextAnchor.UpperLeft; return hit; }
        // 左：跟著你的人
        Label(x + 30, y + 100, cw, 34, "跟著你的人", txt, Gold); var heroes = g.party.Where(n => n && n.hero != null).ToList(); var mine = g.Units.GroupBy(Game.KeyOf).OrderByDescending(k => k.Key % 10).ThenBy(k => k.Key).ToList();
        scA = GUI.BeginScrollView(new Rect(x + 30, y + 140, cw, 600), scA, new Rect(0, 0, cw - 20, (heroes.Count + mine.Count + g.Heroes.Count(k => k.guard != null || k.roam)) * 52)); float ly = 0;
        foreach (var n in heroes) { var e = n.hero; if (Row(ly, $"{e.name}・{e.role}　等級 {e.level}", e.points > 0 ? $"{e.points} 點技能點可用" : $"帶兵 {g.LedBy(e)} 人", false, e.points > 0 ? Gold : Paper)) { g.HeroMenu(e); GUI.EndScrollView(); return; } ly += 52; }
        foreach (var e in g.Heroes) if (e.guard != null || e.roam) { if (Row(ly, e.roam ? $"{e.name}　在外巡邏" : $"{e.name}　鎮守{e.guard.name}", $"手下 {e.squad.Count} 人", false, e.roam ? new Color(.6f, 1, .6f) : new Color(.7f, .85f, 1))) { g.HeroMenu(e); GUI.EndScrollView(); return; } ly += 52; }
        foreach (var k in mine) { int up = k.Count(Game.CanUp); if (Row(ly, $"{Game.UnitName(k.Key)}　× {k.Count()}　戰力 {Trait.Might(k.Key)}", up > 0 ? $"{up} 人可升級" : Game.NextXp(k.Key) == 0 ? "已是最高階" : $"平均經驗 {k.Average(u => u[3]):0}/{Game.NextXp(k.Key)}", !selHere && selKey == k.Key, up > 0 ? Gold : Paper)) { selKey = k.Key; selHere = false; } ly += 52; }
        GUI.EndScrollView(); if (ly == 0) Label(x + 30, y + 160, cw - 40, 70, "還沒有部下。去村莊招兵，或到酒館找夥伴。", txt, new Color(1, 1, 1, .5f));
        var (upMen, upCost) = g.UpPlan(); if (upMen > 0 && GUI.Button(new Rect(x + 30 + cw - 24 - 420, y + 92, 420, 44), $"全軍升級　{upMen} 人　{upCost} 大洋", btn)) { g.UpgradeAll(); selKey = -1; }
        // 右：守軍
        float rx = x + 30 + cw + 25; Label(rx, y + 100, cw, 34, camp != null ? $"{camp.name}的守軍　{camp.stash.Count}/{Game.StashMax}" : "留守各地的部隊", txt, Gold);
        if (camp != null)
        {
            var here = camp.stash.GroupBy(Game.KeyOf).OrderByDescending(k => k.Key % 10).ToList(); scB = GUI.BeginScrollView(new Rect(rx, y + 140, cw, 600), scB, new Rect(0, 0, cw - 20, here.Count * 52)); ly = 0;
            foreach (var k in here) { if (Row(ly, $"{Game.UnitName(k.Key)}　× {k.Count()}", "", selHere && selKey == k.Key, Paper)) { selKey = k.Key; selHere = true; } ly += 52; } GUI.EndScrollView();
            if (here.Count == 0) Label(rx, y + 160, cw - 40, 100, Game.AtWar(Fac.Player, camp.owner) ? "這是敵方的村莊，不能把部隊留在這裡。" : "這裡還沒有你的守軍。選左邊的部隊，再按「留守」。", txt, new Color(1, 1, 1, .5f));
        }
        else
        {
            ly = y + 146; foreach (var s in GuardOrder(g)) { Label(rx, ly, cw, 34, $"{s.name}　{s.stash.Count} 人", txt, Paper); ly += 38; }
            Label(rx, ly + 10, cw - 40, 100, "走進友軍或中立的村莊，就能把部隊留下當守軍。\n要領回，也得回到那一座村莊。", txt, new Color(1, 1, 1, .5f));
        }
        // 下方動作
        float bx = x + 30, by = y + 770; int key = selKey; int many = key < 0 ? 0 : selHere ? camp != null ? camp.stash.Count(u => Game.KeyOf(u) == key) : 0 : g.CountOf(key); if (many == 0) selKey = key = -1;
        void B(string t, float bw, Action a) { if (GUI.Button(new Rect(bx, by + 44, bw, 46), t, btn)) { a(); Sfx.Play("step", Player.I.transform.position); } bx += bw + 8; }
        Label(bx, by, 1300, 34, key < 0 ? "點一列士兵可以升級、留守或解散；點夥伴可以分配技能點、換裝備。　[P] 關閉" : $"{Game.UnitName(key)}　{many} 人　　武器　{Game.ArmName(key)}" + (Game.NextXp(key) > 0 ? $"　升級後　{Game.ArmName(key, 1)}" : ""), txt, key < 0 ? new Color(1, 1, 1, .6f) : Gold);
        if (key < 0 && heroes.Count > 0 && g.OwnMen > 0) B("全員分兵", 180, g.AssignAll);
        if (key >= 0 && selHere) { B("帶走一人", 140, () => g.Fetch(key)); B("全部帶走", 140, () => g.Fetch(key, 99)); }
        else if (key >= 0)
        {
            if (key % 10 < Game.RankMax) { int c = Game.UpCost(key); B($"升級一人　{c} 大洋", 220, () => { if (g.Upgrade(key) > 0 && g.CountOf(key) == 0) selKey = key + 1; }); B("能升的全升", 160, () => { if (g.Upgrade(key, 99) > 0 && g.CountOf(key) == 0) selKey = key + 1; }); }
            if (camp != null) { B("留守一人", 140, () => g.Leave(key)); B("全部留守", 140, () => g.Leave(key, 99)); } B("解散一人", 140, () => g.Dismiss(key));
        }
        if (g.Unpaid > 0) { bx = x + w - 456; B($"撫卹 {g.Unpaid} 人", 180, () => g.Memorial()); }
        bx = x + w - 268; B("名冊", 130, () => g.Roster()); B("關閉", 100, Close);
    }

    // ------------------------------------------------------------ 幫夥伴換裝：物品欄左邊換成他的裝備
    Hero fit; public static Hero Fit => I && I.inv && I.fit != null && I.fit.joined && I.fit.npc ? I.fit : null;
    public static void OpenFit(Hero h) { OpenBag(); I.fit = h; }
    int fitPage;
    void FitTabs(Game g, float x, float y)
    {
        if (Wide) return; var l = g.party.Where(n => n && n.hero != null).Select(n => n.hero).ToList(); if (l.Count == 0) return;
        void Tab(string t, Hero h) { if (GUI.Button(new Rect(x, y, 132, 42), t, btn)) { fit = h; selSrc = -1; } if (fit == h) Box(x, y + 40, 132, 4, Gold); x += 138; }
        int slots = Mathf.Max(1, Mathf.FloorToInt((PanelW - 60 - 138 - 112) / 138));
        int lastPage = (l.Count - 1) / slots;
        fitPage = Mathf.Clamp(fitPage, 0, lastPage);
        Tab("自己", null);
        if (lastPage > 0) {
            if (GUI.Button(new Rect(x,y,48,42), "<", btn)) fitPage = fitPage == 0 ? lastPage : fitPage - 1;
            x += 56;
            if (GUI.Button(new Rect(x + slots * 138,y,48,42), ">", btn)) fitPage = (fitPage + 1) % (lastPage + 1);
        }
        foreach (var h in l.Skip(fitPage * slots).Take(slots)) Tab(h.name, h);
    }
}
