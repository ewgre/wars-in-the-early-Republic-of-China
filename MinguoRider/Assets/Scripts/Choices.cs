using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>兩難：沒有標準答案的事。選了就有後果，過幾個月還會回來找你，那個地方的人也會記得。</summary>
public partial class Game
{
    /// <summary>karma：名聲，-100 到 100。mood：弟兄們最近的心情，每月慢慢淡掉。</summary>
    public int karma, mood;
    /// <summary>做過的決定：0 哪一件事 1 選了哪個 2 在哪裡 3 哪一天 4 哪一天有下文（0 沒有） 5 下文發生了沒有 6 當地人記的帳。</summary>
    public readonly List<int[]> deeds = new List<int[]>(); public const int DeedLen = 7; public static bool testEcho;
    public static string KarmaWord(int k) => k >= 40 ? "仁義之師" : k >= 15 ? "名聲不錯" : k > -15 ? "還沒有定評" : k > -40 ? "惹人議論" : "人人畏懼";
    void Kar(int v) => karma = Mathf.Clamp(karma + v, -100, 100);
    /// <summary>這個地方的人怎麼看你。</summary>
    public int Regard(Site s) { int i = World.Sites.IndexOf(s); return deeds.Where(d => d[2] == i).Sum(d => d[6]); }
    public bool Atone(Site s) { deeds.Add(new[] { -1, 0, World.Sites.IndexOf(s), day, 0, 1, 12 - Mathf.Min(0, Regard(s)) }); HUD.Toast($"{s.name}的人收下了你的賠禮"); return true; }

    class Pick3 { public string say, end, echo; public int due, regard, cost; public Func<bool> can; public Action<Site> now, later; public bool fight; }
    class Knot { public string name, tale; public bool keeper; public Func<Site, bool> when; public Pick3[] pick; }
    Knot[] knots; Knot[] Knots => knots ?? (knots = MakeKnots());

    static Fac Rival(Site s) => World.Sites.Where(k => Factions.Warlord(k.owner) && k.owner != s.owner).OrderBy(k => Flat(k.Pos, s.Pos)).Select(k => k.owner).DefaultIfEmpty(Fac.Nra).First();
    int Join3(Fac f, int kind, int n) { int k = 0; while (k < n && party.Count < PartyMax) { Recruit(f, kind); k++; } return k; }
    void Ambush(Fac f, int n) { var p = Player.I.transform.position; for (int i = 0; i < 12; i++) { var at = p + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * 48; if (!World.OnNav(at, 8, out at)) continue; foreach (var b in March(f, at, p, n)) { b.questTarget = true; wildlings.Add(b); } return; } }
    static bool Ruled(Site s) => Factions.Military(s.owner) && s.owner != Fac.Japan;

    Knot[] MakeKnots() => new[]
    {
        new Knot { name = "催糧", when = Ruled, tale = "「長官，{1}來催糧，一口人要交三斗。今年歉收，交了糧，全村就得啃樹皮。求您說句話吧！」", pick = new[] {
            new Pick3 { say = "照令收糧，我來押送　得 120 大洋", end = "糧車一輛接一輛出了村，沒有人說話。", regard = -14, due = 4, echo = "那年冬天，{0}餓死了十幾口人。活下來的年輕人上山當了土匪，放話要找你算帳。", now = s => { money += 120; AddRel(s.owner, 10); Kar(-12); }, later = s => { s.recruits = 0; Ambush(Fac.Bandit, 6); } },
            new Pick3 { say = "我替村民墊這筆糧　100 大洋", cost = 100, end = "老人家當場要跪下來，你趕緊把人扶住。", regard = 12, due = 3, echo = "{0}今年收成不錯，村民湊了 60 大洋，還有三個壯丁指名要跟你。", now = s => { AddRel(s.owner, 4); Kar(12); }, later = s => { money += 60; Join3(LocalTroops(s), 3, 3); } },
            new Pick3 { say = "把催糧的人打回去", fight = true, end = "催糧隊來了，他們不打算講道理。", regard = 15, due = 4, echo = "{1}一直記著{0}那件事，和你的關係更差了。村裡的年輕人倒是都想跟你走。", now = s => { AddRel(s.owner, -25); Kar(15); }, later = s => { AddRel(s.owner, -10); s.recruits = 10; } } } },
        new Knot { name = "柴堆後的孩子", keeper = true, when = Ruled, tale = "掌櫃把你拉到後廚：一個十六歲的孩子縮在柴堆後面，是從{1}跑出來的逃兵。追兵就在街口，開價 60 大洋。", pick = new[] {
            new Pick3 { say = "把人交出去　得 60 大洋", end = "孩子被綁走時，一直回頭看你。", due = 2, echo = "聽說{0}那個孩子被押回去，隔天就槍斃了。弟兄們吃飯時都不說話。", now = s => { money += 60; AddRel(s.owner, 6); Kar(-8); }, later = s => mood -= 10 },
            new Pick3 { say = "藏進隊伍裡帶走", can = () => party.Count < PartyMax, end = "你給他換了身衣服，混在弟兄中間出了城。", due = 5, echo = "你在{0}救下的那個孩子，如今是隊裡最準的槍手之一。", now = s => { Recruit(s.owner); AddRel(s.owner, -6); Kar(8); }, later = s => { var n = party.Where(x => x && !x.dead && x.unit != null && x.unit[2] < 2).OrderBy(x => x.unit[2]).LastOrDefault(); if (n) { n.unit[2]++; RankStats(n, n.unit[0]); } mood += 4; } },
            new Pick3 { say = "給他盤纏，讓他回家　20 大洋", cost = 20, end = "他把錢攥得緊緊的，從後門跑了。", due = 3, echo = "那孩子的母親託人捎來一雙新布鞋，還有兩個同鄉來投軍。", now = s => Kar(6), later = s => Join3(Fac.Player, 0, 2) } } },
        new Knot { name = "三車煙土", keeper = true, when = s => true, tale = "一個穿綢衫的商人壓低聲音：「三車煙土要過路。抽您兩成，您就當沒看見。」", pick = new[] {
            new Pick3 { say = "放行抽成　得 250 大洋", end = "騾車趁夜過了城門。", regard = -6, due = 3, echo = "煙館開到了營門口。有弟兄抽上了癮，夜裡跑了。", now = s => { money += 250; Kar(-15); }, later = s => { foreach (var n in party.Where(x => x && x.unit != null).OrderBy(x => x.unit[2]).ThenBy(x => x.unit[3]).Take(2).ToList()) { party.Remove(n); mates.Remove(n.unit); Destroy(n.gameObject); } mood -= 5; } },
            new Pick3 { say = "當街燒掉", end = "濃煙燒了一下午，圍觀的人越聚越多，有人開始鼓掌。", regard = 12, due = 2, echo = "省城的報紙登了你在{0}燒煙土的事，幾位鄉紳湊了 150 大洋勞軍。", now = s => Kar(15), later = s => money += 150 },
            new Pick3 { say = "扣下來自己賣　得 400 大洋", end = "三車貨換了旗子，照樣賣到了下一座城。", regard = -10, due = 4, echo = "{0}那批煙土的貨主找上門來了！", now = s => { money += 400; AddRel(s.owner, -10); Kar(-25); }, later = s => Ambush(Fac.Bandit, 7) } } },
        new Knot { name = "地窖裡的傷兵", when = s => Rival(s) != s.owner, tale = "村裡的地窖關著四個負傷的{2}士兵。村民問你怎麼處置，其中一個還在喊娘。", pick = new[] {
            new Pick3 { say = "給藥治傷，放他們走", end = "他們互相攙著走了，最後一個回頭敬了個禮。", regard = 4, due = 3, echo = "你在{0}放走的兵，把事情講給長官聽。{2}派人送來 150 大洋，說欠你一個情。", now = s => { Kar(10); AddRel(Rival(s), 6); }, later = s => { money += 150; AddRel(Rival(s), 8); } },
            new Pick3 { say = "問他們願不願意跟你", can = () => party.Count + 1 < PartyMax, end = "兩個點了頭，另外兩個只想回家。", now = s => { Kar(2); Join3(Rival(s), 0, 2); } },
            new Pick3 { say = "拉出去槍斃", end = "四聲槍響之後，村子裡安靜得很。", regard = -10, due = 3, echo = "{2}的兵互相傳話：落到你手裡沒有活路，不如拚到底。", now = s => { Kar(-20); AddRel(Rival(s), -15); }, later = s => { AddRel(Rival(s), -8); mood -= 4; } } } },
        new Knot { name = "學生遊行", keeper = true, when = s => Ruled(s) && s.Size >= 1, tale = "三百多個學生舉著白布標語往領事館走。巡警頭子抹著汗來找你：「帶人幫我攔一攔，{1}不會虧待你。」", pick = new[] {
            new Pick3 { say = "帶人驅散　得 120 大洋", end = "槍托落下去的時候，有個女學生還在唱歌。", regard = -15, due = 3, echo = "被打傷的學生裡，有一個沒能救回來。{0}的牆上到處貼著寫你名字的標語。", now = s => { money += 120; AddRel(s.owner, 8); Kar(-15); }, later = s => { Kar(-5); s.loyalty = Mathf.Max(0, s.loyalty - 12); } },
            new Pick3 { say = "讓弟兄們走在兩旁護送", end = "巡警看看你的兵，把路讓開了。", regard = 12, due = 3, echo = "當初在{0}遊行的學生裡，有三個穿上了軍裝，指名要跟你。", now = s => { AddRel(s.owner, -6); Kar(12); }, later = s => Join3(Fac.Player, 3, 3) },
            new Pick3 { say = "這不關我的事", end = "你把窗子關上，歌聲還是聽得見。", now = s => Kar(-2) } } },
        new Knot { name = "兩個莊子爭水", when = s => true, tale = "上莊把渠堵了，下莊的田都裂了。兩邊各捧著 40 大洋，要你主持公道。", pick = new[] {
            new Pick3 { say = "判給上莊　得 40 大洋", end = "上莊的人放起了鞭炮。", regard = -4, due = 3, echo = "{0}下莊有三戶人家賣了地，逃荒去了。", now = s => { money += 40; Kar(-3); }, later = s => s.recruits = Mathf.Max(0, s.recruits - 3) },
            new Pick3 { say = "判給下莊　得 40 大洋", end = "下莊的人連夜把渠挖開了。", regard = -4, due = 3, echo = "{0}上莊的人半夜又把渠堵了，兩邊打傷了七個人。", now = s => { money += 40; Kar(-3); }, later = s => s.recruits = Mathf.Max(0, s.recruits - 3) },
            new Pick3 { say = "出錢另挖一條渠　150 大洋", cost = 150, end = "兩邊的人扛著鋤頭站在一起，頭一回沒有吵架。", regard = 15, due = 4, echo = "新渠通了水，{0}的人給你立了塊碑。", now = s => Kar(14), later = s => { s.recruits = 10; s.loyalty = Mathf.Min(100, s.loyalty + 12); Kar(4); } } } },
        new Knot { name = "洋行的茶", keeper = true, when = s => Ruled(s) && !defeated[(int)Fac.Japan], tale = "日本洋行的經理請你喝茶，桌上放著 300 大洋：「只想知道附近駐軍換防的日子，小事一樁。」", pick = new[] {
            new Pick3 { say = "收下錢，告訴他　得 300 大洋", end = "他鞠了個很深的躬。茶已經涼了。", regard = -12, due = 2, echo = "報紙把{0}洋行的事捅了出來，滿街都在罵你是漢奸。", now = s => { money += 300; Kar(-25); foreach (var f in new[] { Fac.Nra, Fac.Red, s.owner }) AddRel(f, -10); }, later = s => { Kar(-10); AddRel(Fac.Nra, -8); AddRel(Fac.Red, -8); mood -= 8; } },
            new Pick3 { say = "把茶杯摔在他面前", end = "弟兄們在門外聽見了，都笑出聲來。", regard = 6, now = s => { Kar(8); mood += 6; } },
            new Pick3 { say = "拿錢，報個假日子　得 150 大洋", end = "你一本正經地說了一個根本不存在的日子。", regard = 4, due = 2, echo = "洋行的人發現上了當，派了刺客來！", now = s => { money += 150; Kar(6); AddRel(s.owner, 8); }, later = s => Ambush(Fac.Japan, 4) } } },
        new Knot { name = "劉家的牛", when = s => party.Count(n => n && n.unit != null) >= 3, tale = "寡婦劉氏拉著你的馬不放：昨夜你的兵牽走了她家唯一的耕牛。弟兄們把人推了出來，他低著頭不敢看你。", pick = new[] {
            new Pick3 { say = "軍法處置，把牛還給她", end = "二十軍棍打完，他自己把牛牽了回去。", regard = 12, due = 2, echo = "{0}的人逢人就說：這支隊伍不拿百姓一針一線。", now = s => { Kar(10); mood -= 3; }, later = s => { s.recruits = Mathf.Min(10, s.recruits + 5); mood += 5; } },
            new Pick3 { say = "賠她錢，這次不追究　30 大洋", cost = 30, end = "劉氏收了錢，沒說謝謝。", regard = 3, now = s => Kar(3) },
            new Pick3 { say = "「賣命的人吃頭牛怎麼了？」", end = "弟兄們哄笑起來，劉氏一個人走回了村裡。", regard = -14, due = 3, echo = "弟兄們學會了伸手，又有三戶人家來告狀。", now = s => { Kar(-12); mood += 4; }, later = s => { Kar(-8); mood -= 4; } } } }
    };
    static string Told(string t, Site s) => t.Replace("{0}", s.name).Replace("{1}", Factions.Name[(int)s.owner]).Replace("{2}", Factions.Name[(int)Rival(s)]);

    public string KnotName(Site s) => Knots[KnotAt(s, false)].name;
    /// <summary>這個地方現在有沒有事要你拿主意：一處最多半年一件，同一件事一年內不重複。</summary>
    public int KnotAt(Site s, bool keeper)
    {
        int i = World.Sites.IndexOf(s); if (deeds.Any(d => d[0] >= 0 && d[2] == i && day - d[3] < 6)) return -1; var r = new System.Random((day / 3) * 977 + i * 31 + (keeper ? 5 : 0)); if (r.NextDouble() > .7) return -1;
        var l = Enumerable.Range(0, Knots.Length).Where(k => Knots[k].keeper == keeper && Knots[k].when(s) && !deeds.Any(d => d[0] == k && day - d[3] < 12)).ToList(); return l.Count == 0 ? -1 : l[r.Next(l.Count)];
    }
    void KnotOption(Npc n, List<(string, Action)> o) { int k = KnotAt(n.site, n.role == Role.Keeper); if (k >= 0) o.Add(($"任務：{Knots[k].name}", () => KnotMenu(k, n))); }
    public void KnotMenu(int k, Npc n)
    {
        var s = n.site; var q = Knots[k]; var o = new List<(string, Action)>(); for (int i = 0; i < q.pick.Length; i++) { int c = i; o.Add((q.pick[i].say, () => { if (!Decide(k, c, s)) KnotMenu(k, n); })); } o.Add(("讓我再想想", () => Talk(n)));
        HUD.Menu(q.name, Told(q.tale, s) + "\n\n每個選擇都有後果，有些要過幾個月才看得到。", o.ToArray()); HUD.back = () => Talk(n);
    }
    /// <summary>做決定。錢不夠或隊伍滿了會回傳 false。</summary>
    public bool Decide(int k, int c, Site s)
    {
        var p = Knots[k].pick[c]; if (p.can != null && !p.can()) { HUD.Toast("隊伍已滿"); return false; } if (p.fight && quest != Quest.None) { HUD.Toast("先把手上的任務辦完"); return false; } if (p.cost > 0 && !Pay(p.cost)) return false;
        void Mark() { deeds.Add(new[] { k, c, World.Sites.IndexOf(s), day, p.due > 0 ? day + p.due : 0, p.due > 0 ? 0 : 1, p.regard }); if (deeds.Count > 120) deeds.RemoveAt(0); p.now?.Invoke(s); }
        if (p.fight) { quest = Quest.Stand; questFac = Fac.Civil; questSite = s; questReward = 40; cast.Clear(); gates2.Clear(); stage = 0; var at = WildSpot(s, s.r + 40, s.r + 70); questPos = s.Pos; foreach (var b in March(s.owner, at, s.Pos, 6)) Cast(b, true); questText = "把催糧隊打回去"; stood = Mark; } else Mark();
        HUD.Menu(Knots[k].name, Told(p.end, s), ("離開", null)); Sfx.Play("gong", Player.I.transform.position, .4f); return true;
    }
    Action stood;
    void StandTick() { if (Flat(Player.I.transform.position, questSite.Pos) > 230) { stood = null; Fail("你丟下村子走了"); return; } if (!cast.All(c => !c || c.dead || c.Fleeing)) return; foreach (var c in cast) if (c && !c.dead) { c.questTarget = false; c.angry = false; Destroy(c.gameObject, 25); } var f = stood; stood = null; HUD.Toast("催糧的人跑了，村民都出來了"); f?.Invoke(); QuestDone(); }

    /// <summary>以前的決定有了下文；挑沒在打仗的時候告訴你。</summary>
    void EchoTick()
    {
        if (AutoTest.Running && !testEcho || HUD.Modal || HUD.Live || Down || Player.I.dead || Player.I.boat || Player.I.car) return; var d = deeds.Find(x => x[5] == 0 && x[4] > 0 && day >= x[4]); if (d == null) return;
        var at = Player.I.transform.position; if (battle != null && Flat(battle.pos, at) < 260 || Actor.All.Any(a => a is Npc n && !n.dead && n.target is Player)) return;
        d[5] = 1; var s = World.Sites[d[2]]; var p = Knots[d[0]].pick[d[1]]; string t = Told(p.echo, s); p.later?.Invoke(s); HUD.Menu("往事", $"{Chronicle.Date(d[3])}，{s.name}，{Knots[d[0]].name}。\n\n{t}", ("知道了", null)); Sfx.Play("gong", at, .35f);
    }

    public void PastMenu()
    {
        var o = new List<(string, Action)> { ("返回", () => Codex()) }; var l = deeds.Where(d => d[0] >= 0).Reverse().Take(8).ToList(); string t = $"名聲　{KarmaWord(karma)}\n";
        foreach (var d in l) { var p = Knots[d[0]].pick[d[1]]; t += $"\n{Chronicle.Date(d[3])}　{World.Sites[d[2]].name}　{Knots[d[0]].name}\n{p.say}" + (d[5] == 1 && p.echo != null ? "\n" + Told(p.echo, World.Sites[d[2]]) : "") + "\n"; }
        HUD.Menu("往事", l.Count == 0 ? t + "\n還沒有什麼值得一提的往事。" : t, o.ToArray()); HUD.back = () => Codex();
    }
    void SaveDeeds(SaveData d) { d.karma = karma; d.mood = mood; d.deeds = Flat6(deeds); }
    void LoadDeeds(SaveData d) { karma = d.karma; mood = d.mood; deeds.Clear(); if (d.deeds != null) for (int i = 0; i < d.deeds.Length / DeedLen; i++) deeds.Add(d.deeds.Skip(i * DeedLen).Take(DeedLen).ToArray()); }
}
