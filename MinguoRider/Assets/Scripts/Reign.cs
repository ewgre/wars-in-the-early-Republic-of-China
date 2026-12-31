using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>坐天下：派縣長、修鐵路、防部下叛變，最後選一種結局。</summary>
public partial class Game
{
    // ============================================================ 縣長
    public static readonly string[] GovName = { "還沒派人", "清官", "能吏", "老部下" }; const int GovCost = 100; public static bool testReign;
    static float GovTax(Site s) => s.gov == 1 ? .85f : s.gov == 2 ? 1.3f : s.gov == 3 ? 1.05f : 1; static int GovLove(Site s) => s.gov == 1 ? 5 : s.gov == 2 ? -1 : s.gov == 3 ? 2 : 0;
    string GovText(Site s) => s.gov == 3 && s.govUnit != null ? MateName(s.govUnit) : GovName[s.gov];

    void GovMenu()
    {
        var o = new List<(string, Action)>(); foreach (var x in World.Sites.Where(s => s.Capturable && Mine(s))) { var s = x; o.Add(($"{s.name}　縣長：{GovText(s)}　每日 {TaxOf(s)}　民心 {s.loyalty:0}", () => GovPick(s))); } o.Add(("返回", LordMenu));
        HUD.Menu("派縣長", "縣長沒有任期。城池失守或密報中撤換縣長後，需重新指派。\n清官：稅收少一成半，民心每月 +5\n能吏：稅收多三成，民心慢慢下降，有時會貪污，也比較容易有二心\n老部下：稅收多半成，民心每月 +2，絕不背叛；但他要離開隊伍", o.ToArray()); HUD.back = LordMenu;
    }
    void GovPick(Site s)
    {
        var o = new List<(string, Action)>(); void Hire(int k) => o.Add(($"聘請{GovName[k]}　{GovCost} 大洋", () => { if (Pay(GovCost)) Appoint(s, k); GovMenu(); })); if (s.gov != 1) Hire(1); if (s.gov != 2) Hire(2);
        if (s.gov != 3) foreach (var n in party.Where(n => n && !n.dead && n.unit != null).OrderByDescending(n => MateOf(n.unit)[3]).ThenByDescending(n => n.unit[2]).Take(5)) { var k = n; o.Add(($"派老部下：{MateLine(n.unit)}", () => { Appoint(s, 3, k); GovMenu(); })); }
        if (s.gov > 0) o.Add((s.gov == 3 ? "叫他回來歸隊" : "撤掉現在的縣長", () => { Appoint(s, 0); GovMenu(); })); o.Add(("返回", GovMenu)); HUD.Menu(s.name, $"現在的縣長：{GovText(s)}　每日 {TaxOf(s)}　民心 {s.loyalty:0}", o.ToArray()); HUD.back = GovMenu;
    }
    /// <summary>換縣長；原本是老部下的話會回到隊伍。</summary>
    public void Appoint(Site s, int k, Npc man = null)
    {
        if (s.govUnit != null) { var u = s.govUnit; s.govUnit = null; if (OwnMen < PartyMax) { var n = Raise(u, Player.I.transform.position + Vector3.right * 2); Enlist(n); } else ward.Add(new Hurt2 { unit = u, back = day }); }
        s.gov = k; s.plot = 0; if (k == 3) { if (!man || man.unit == null) { s.gov = 0; return; } s.govUnit = man.unit; MateOf(man.unit); party.Remove(man); Destroy(man.gameObject); }
        HUD.Toast(k == 0 ? $"{s.name}的縣長撤了" : $"{GovText(s)}到{s.name}上任"); Sfx.Play("coin", Player.I.transform.position);
    }
    /// <summary>城丟了：老部下多半逃得出來，過一陣子歸隊。</summary>
    void GovLost(Site s)
    {
        s.plot = 0; s.gov = 0; if (s.govUnit == null) return; var u = s.govUnit; s.govUnit = null; if (Random.value < .7f) { ward.Add(new Hurt2 { unit = u, back = day + 2 }); HUD.Toast($"{s.name}失守，{MateName(u)}帶傷突圍，正在趕回來"); return; }
        var m = MateOf(u); mates.Remove(u); fallen.Add(new[] { m[0], m[1], m[2], m[3], KeyOf(u), World.Sites.IndexOf(s), day, 0 }); HUD.Toast($"{s.name}失守，縣長{FullName(m[0], m[1])}殉職");
    }

    // ============================================================ 叛變
    static Fac Lure(Site s) => World.Sites.Where(k => k.Capturable && Factions.Military(k.owner) && k.owner != Fac.Japan && k.owner != Fac.Player && !I.defeated[(int)k.owner]).OrderBy(k => Flat(k.Pos, s.Pos)).Select(k => k.owner).DefaultIfEmpty(Fac.Bandit).First();
    /// <summary>每月：貪污、密報、真的反了。地盤越大、民心越低越危險。</summary>
    void ReignMonth()
    {
        mood = mood > 0 ? mood - 1 : mood < 0 ? mood + 1 : 0; RailMonth(); if (AutoTest.Running && !testReign) return;
        foreach (var s in World.Sites.Where(s => s.Capturable && Mine(s)).ToList())
        {
            if (s.gov == 2 && Random.value < .1f) { int m = Mathf.Min(money, Random.Range(40, 110)); money -= m; s.loyalty = Mathf.Max(0, s.loyalty - 6); HUD.Toast($"查帳發現{s.name}的縣長貪了 {m} 大洋"); }
            if (s.owner != Fac.Player) continue; if (s.plot > 0) { if (day - s.plot >= 2) { if (Random.value < .65f) Rebel(s); else s.plot = 0; } else Tip(s); continue; }
            if (Owned < 4 || s.gov == 3 || World.Sites.Any(x => x.plot > 0)) continue; float risk = .02f + (s.gov == 2 ? .025f : 0) + (s.loyalty < 40 ? .06f : 0) + (Spirit < 0 ? .02f : 0) - (karma > 30 ? .015f : 0) + (Hist ? .02f : 0); if (Random.value < risk * Steady(s)) Suspect(s);
        }
    }
    public void Suspect(Site s) { s.plot = day; Tip(s); }
    /// <summary>密報：用大警報，不會一閃就過；沒處理的話下個月再提醒一次。</summary>
    void Tip(Site s) => Warn(s, $"密報：{s.name}有人私通{Factions.Name[(int)Lure(s)]}，準備獨立", "兩個月內可能叛變，按 L 處理");
    /// <summary>兵營和精練守軍鎮得住人心：都升滿時，出事的機會只剩三分之一。</summary>
    public static float Steady(Site s) => 1 - (s.def[Barrack] + s.def[Drill]) / (2f * WorkMax) * 2 / 3;
    public void Rebel(Site s) { var f = Lure(s); s.plot = 0; int m = Mathf.Min(money, 80); money -= m; HUD.Toast($"{s.name}叛變，投向{Factions.Name[(int)f]}！帶走了 {m} 大洋"); AddRel(f, -10); if (s.gov == 3) s.gov = 0; why = $"{s.name}叛變，投向{Factions.Name[(int)f]}"; Capture(s, f); why = null; }
    void PlotMenu(Site s)
    {
        HUD.Menu($"密報：{s.name}", $"有人看見{s.name}的人半夜和{Factions.Name[(int)Lure(s)]}的使者見面。\n縣長：{GovText(s)}　民心 {s.loyalty:0}\n\n再拖下去，兩個月內可能就反了。",
            ("連夜換人　100 大洋", () => { if (!Pay(100)) { PlotMenu(s); return; } s.gov = 0; s.plot = 0; s.loyalty = Mathf.Max(0, s.loyalty - 5); HUD.Menu(s.name, "原任縣長已撤職，職位暫時懸缺。記得再派一位縣長。", ("知道了", LordMenu)); }),
            ("請他來喝酒，當面問清楚", () => { if (Random.value < .55f + karma / 200f) { s.plot = 0; s.loyalty = Mathf.Min(100, s.loyalty + 15); HUD.Menu(s.name, "三杯下肚，他把信拿出來燒了：「大人待我不薄，是我糊塗。」", ("知道了", LordMenu)); } else { Rebel(s); HUD.Menu(s.name, "他沒有來。天亮時，城頭已經換了旗。", ("知道了", LordMenu)); } }),
            ($"調兵進城鎮著　60 大洋", () => { if (!Pay(60)) { PlotMenu(s); return; } s.plot = 0; s.loyalty = Mathf.Max(0, s.loyalty - 8); if (s.live) for (int i = 0; i < 6; i++) Soldier(Fac.Player, Near(s, 8), s); else s.troops += 6; HUD.Menu(s.name, "一隊兵連夜進了城。沒有人再提那件事，百姓看你的眼神卻變了。", ("知道了", LordMenu)); }),
            ("空穴來風，不必理會", LordMenu)); HUD.back = LordMenu;
    }

    /// <summary>測試用：清掉通緝。</summary>
    public void Stars0() => ClearHeat();

    // ============================================================ 鐵路
    /// <summary>自己修的鐵路：0、1 是兩頭的城，2 是哪一天通車。</summary>
    public readonly List<int[]> rails = new List<int[]>(); public const int RailCost = 600, RailPay1 = 35, RideCost = 10;
    bool RailOk(int[] r) => day >= r[2] && Mine(World.Sites[r[0]]) && Mine(World.Sites[r[1]]); public int RailPay => rails.Count(RailOk) * RailPay1;
    void RailMonth() { foreach (var r in rails) if (r[2] <= day && r[2] > day - Pace) { HUD.Toast($"{World.Sites[r[0]].name}到{World.Sites[r[1]].name}的鐵路通車了！"); Sfx.Play("horn", Player.I.transform.position, .6f); } }
    public List<(int a, int b)> RailPlans()
    {
        var t = Enumerable.Range(0, World.Sites.Count).Where(i => World.Sites[i].kind == SiteKind.Town && Mine(World.Sites[i])).ToList(); var l = new List<(int a, int b)>(); for (int i = 0; i < t.Count; i++) for (int j = i + 1; j < t.Count; j++) if (World.Sites[t[i]].isle == World.Sites[t[j]].isle && !rails.Any(r => r[0] == t[i] && r[1] == t[j] || r[0] == t[j] && r[1] == t[i])) l.Add((t[i], t[j]));
        return l.OrderBy(x => Flat(World.Sites[x.a].Pos, World.Sites[x.b].Pos)).Take(8).ToList();
    }
    public bool Lay(int a, int b) { if (!Pay(RailCost)) return false; rails.Add(new[] { a, b, day + 3 }); HUD.Toast($"{World.Sites[a].name}到{World.Sites[b].name}的鐵路動工了，三個月後通車"); return true; }
    /// <summary>從這座城坐火車到得了哪些地方。</summary>
    public List<int> Reachable(int from) { var seen = new List<int> { from }; for (int i = 0; i < seen.Count; i++) foreach (var r in rails.Where(RailOk)) { int o = r[0] == seen[i] ? r[1] : r[1] == seen[i] ? r[0] : -1; if (o >= 0 && !seen.Contains(o)) seen.Add(o); } seen.RemoveAt(0); return seen; }
    public void RailMenu()
    {
        var o = new List<(string, Action)>(); int me = World.Sites.IndexOf(Local);
        foreach (var x in RailPlans()) { var q = x; o.Add(($"修鐵路：{World.Sites[x.a].name}—{World.Sites[x.b].name}　{RailCost} 大洋", () => { Lay(q.a, q.b); RailMenu(); })); }
        if (InSettlement(Player.I.transform.position)) { var l = Reachable(me); if (l.Count > 0) o.Add(($"搭火車：在地圖上選城市　{RideCost} 大洋", () => HUD.PickSite(l, k => $"搭火車到{World.Sites[k].name}　{RideCost} 大洋", k => { if (Ride(k)) HUD.Close(); else RailMenu(); }, RailMenu))); }
        o.Add(("返回", LordMenu)); string t = $"每通一條鐵路，每日多收 {RailPay1} 大洋；人在城裡就能和全隊一起搭火車過去。\n兩頭有一座城丟了，那條線就停駛。\n"; string intro = t; t = ""; string Line(int[] r) => $"{World.Sites[r[0]].name}—{World.Sites[r[1]].name}"; void Many(string say, IEnumerable<int[]> l) { var a = l.Select(Line).ToArray(); if (a.Length > 0) t += $"\n{say}　{string.Join("、", a)}"; }
        foreach (var g in rails.Where(r => day < r[2]).GroupBy(r => r[2] - day).OrderBy(g => g.Key)) Many($"施工中，還要 {g.Key} 個月", g); Many("停駛", rails.Where(r => day >= r[2] && !RailOk(r))); Many("通車", rails.Where(r => day >= r[2] && RailOk(r))); if (rails.Count == 0 && RailPlans().Count == 0) t += "\n要先有兩座自己的城。";
        HUD.Menu("鐵路", intro, o.ToArray()); HUD.SetFooter(t.Trim()); HUD.back = LordMenu;
    }
    public bool Ride(int to)
    {
        var at = Player.I.transform.position; if (battle != null && battle.live && Flat(battle.pos, at) < 300) { HUD.Toast("附近正在打仗，火車不開"); return false; } if (Actor.All.Any(a => a is Npc n && !n.dead && n.target is Player)) { HUD.Toast("有人在追你，上不了車"); return false; } if (!Pay(RideCost)) return false;
        var s = World.Sites[to]; float far = Flat(at, s.Pos); Player.I.Teleport(s.Pos + new Vector3(8, 0, -8)); foreach (var n in party) if (n && !n.dead) n.JumpTo(Player.I.transform.position + new Vector3(Random.Range(-6f, 6f), 0, Random.Range(-6f, 6f))); World.Hour = Mathf.Min(23.9f, World.Hour + far / 500); Sfx.Play("horn", Player.I.transform.position, .8f); HUD.Toast($"火車到了{s.name}"); return true;
    }

    // ============================================================ 結局
    public static readonly string[] FateName = { "一統天下", "割據一方", "驅逐外敵", "下野歸隱" }; public int fates;
    public bool FateOpen(int k) => k == 0 ? unified : k == 1 ? Owned >= 6 && World.Sites.Where(s => s.Capturable && s.owner == Fac.Player).Average(s => s.loyalty) >= 55 : k == 2 ? defeated[(int)Fac.Japan] || World.Sites.All(s => s.isle != 0 || !s.Capturable || s.owner != Fac.Japan) : Lord && money >= 500;
    static readonly string[] FateNeed = { "消滅其餘各國，統一全境", "有六座據點，而且平均民心 55 以上", "把日軍趕出大陸，一座據點都不留", "有自己的地盤，手上有 500 大洋" };
    void FateMenu()
    {
        var o = new List<(string, Action)>(); for (int i = 0; i < 4; i++) { int k = i; o.Add(($"{FateName[k]}{((fates >> k & 1) == 1 ? "　【看過】" : "")}　{(FateOpen(k) ? "可以選了" : FateNeed[k])}", () => { if (FateOpen(k)) Fate(k); else { HUD.Toast("還沒到那一步：" + FateNeed[k]); FateMenu(); } })); }
        o.Add(("返回", LordMenu)); HUD.Menu("歸宿", $"這一仗打到最後，你想變成什麼樣的人？\n看完結局還能接著玩。\n\n名聲　{KarmaWord(karma)}", o.ToArray()); HUD.back = LordMenu;
    }
    public static readonly string[] FateTale =
    {
        "最後一面別人的旗子降下來的那天，下著小雨。你站在城樓上，忽然想起當年只有一匹馬、一把刀。",
        "你沒有去爭天下。外面打得天昏地暗，你這幾座城裡，集市照開，學堂照樣響著讀書聲。",
        "最後一艘運兵船離開碼頭時，岸上的人一句話都沒說，過了很久才有人哭出聲來。",
        "你把印信放在桌上，換了一身布衣，從後門走了。天亮以後，才有人發現大帥不見了。"
    };
    public string FateText(int k)
    {
        string t = FateTale[k] + "\n\n" + (karma >= 30 ? "老百姓提起你，都說那幾年吃得上飽飯。" : karma > -20 ? "有人罵你，也有人念你的好。" : "幾十年後，鄉下的老人還拿你的名字嚇唬小孩。");
        t += "\n" + (fallen.Count == 0 ? "跟著你的弟兄，一個都沒有少。" : $"跟著你倒下的弟兄有 {fallen.Count} 人，{fallen.Count(f => f[7] == 1)} 戶領到了撫卹金。"); var v = party.Where(n => n && n.unit != null).OrderByDescending(n => MateOf(n.unit)[3]).FirstOrDefault(); if (v) t += $"\n{MateName(v.unit)}（{HomeName(MateOf(v.unit)[2])}人）活到了最後，每年清明都去給弟兄們掃墓。";
        int r = rails.Count(x => day >= x[2]); if (r > 0) t += $"\n你修的 {r} 條鐵路，後來一直有火車在跑。"; var d = deeds.LastOrDefault(x => x[0] >= 0 && x[6] >= 10); if (d != null) t += $"\n{World.Sites[d[2]].name}的人還記得你當年做過的事。";
        return t + $"\n\n{Chronicle.Date(day)}　據點 {Owned}　擊倒 {kills} 人　名聲 {KarmaWord(karma)}";
    }
    public void Fate(int k) { fates |= 1 << k; Sfx.Play("gong", Player.I.transform.position); HUD.Menu("結局：" + FateName[k], FateText(k), ("接著玩下去", null)); HUD.BeginEnding(k); }

    void ReignOptions(List<(string, Action)> o)
    {
        foreach (var x in World.Sites.Where(s => s.plot > 0 && Mine(s))) { var s = x; o.Insert(0, ($"密報：{s.name}可能叛變", () => PlotMenu(s))); } if (!Lord) return; o.Add(($"派縣長　{World.Sites.Count(s => s.Capturable && Mine(s) && s.gov > 0)}/{World.Sites.Count(s => s.Capturable && Mine(s))}", GovMenu)); o.Add(($"鐵路　{rails.Count} 條", RailMenu)); o.Add(("歸宿：選擇你的結局", FateMenu));
    }
    void SaveReign(SaveData d)
    {
        d.gov = World.Sites.Select(s => s.gov).ToArray(); d.plot = World.Sites.Select(s => s.plot).ToArray(); d.govUnits = Flat6(World.Sites.Where(s => s.gov == 3 && s.govUnit != null).Select(s => s.govUnit)); d.govMates = MatesFor(World.Sites.Where(s => s.gov == 3 && s.govUnit != null).Select(s => s.govUnit)); d.rails = Flat6(rails); d.fates = fates;
    }
    void LoadReign(SaveData d)
    {
        rails.Clear(); fates = d.fates; int at = 0; bool ok = d.gov != null; for (int i = 0; i < World.Sites.Count; i++)
        {
            var s = World.Sites[i]; s.gov = ok && i < d.gov.Length ? d.gov[i] : 0; s.plot = d.plot != null && i < d.plot.Length ? d.plot[i] : 0; s.govUnit = null; if (s.gov != 3) continue; if (d.govUnits == null || d.govUnits.Length < (at + 1) * UnitLen) { s.gov = 0; continue; } s.govUnit = Cut(d.govUnits, at); mates[s.govUnit] = d.govMates.Skip(at * MateLen).Take(MateLen).ToArray(); at++;
        }
        if (d.rails != null) for (int i = 0; i < d.rails.Length / 3; i++) rails.Add(d.rails.Skip(i * 3).Take(3).ToArray());
    }
}
