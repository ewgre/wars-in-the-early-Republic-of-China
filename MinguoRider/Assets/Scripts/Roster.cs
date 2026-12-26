using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>老兵名冊：每一名弟兄都有名字、籍貫和戰功；會負傷、會陣亡，陣亡的人要不要撫卹由你決定。</summary>
public partial class Game
{
    // 一名弟兄的來歷：0 姓 1 名 2 籍貫（據點編號，-1 是日本） 3 殺敵 4 打過幾場仗 5 負傷次數 6 哪一天入伍 7 是不是隊長
    public const int MateLen = 8, FallenLen = 8, CaptainMax = 3, CaptainCost = 40; const int JapanName = 100;
    static readonly string[] Sur = "趙,Zhao,錢,Qian,孫,Sun,李,Li,周,Zhou,吳,Wu,鄭,Zheng,王,Wang,馮,Feng,陳,Chen,楊,Yang,朱,Zhu,秦,Qin,許,Xu,何,He,呂,Lü,張,Zhang,孔,Kong,曹,Cao,嚴,Yan,魏,Wei,姜,Jiang,謝,Xie,潘,Pan,范,Fan,彭,Peng,魯,Lu,馬,Ma,方,Fang,袁,Yuan,柳,Liu,唐,Tang,薛,Xue,雷,Lei,羅,Luo,郝,Hao,常,Chang,于,Yu,傅,Fu,康,Kang,黃,Huang,林,Lin,梁,Liang,宋,Song,韓,Han,高,Gao,石,Shi,田,Tian".Split(',');
    static readonly string[] Giv = "大柱,Dazhu,二牛,Erniu,鐵蛋,Tiedan,長貴,Changgui,有田,Youtian,滿倉,Mancang,根生,Gensheng,水生,Shuisheng,春生,Chunsheng,冬生,Dongsheng,石頭,Shitou,虎子,Huzi,三喜,Sanxi,德勝,Desheng,福貴,Fugui,來福,Laifu,進財,Jincai,守業,Shouye,守義,Shouyi,玉成,Yucheng,占奎,Zhankui,占彪,Zhanbiao,金山,Jinshan,保國,Baoguo,振華,Zhenhua,振武,Zhenwu,國棟,Guodong,志遠,Zhiyuan,文彬,Wenbin,青山,Qingshan,長河,Changhe,永年,Yongnian,永福,Yongfu,鳳山,Fengshan,鴻恩,Hong'en,天佑,Tianyou,家興,Jiaxing,家旺,Jiawang,狗剩,Gousheng,黑娃,Heiwa,栓柱,Shuanzhu,滿囤,Mantun,傳寶,Chuanbao,世昌,Shichang,景堂,Jingtang,樹林,Shulin,土根,Tugen,阿福,Afu,阿水,Ashui,阿炳,Abing,火旺,Huowang,木生,Musheng,連升,Liansheng,喜順,Xishun,萬年,Wannian,學文,Xuewen,正雄,Zhengxiong,小六,Xiaoliu".Split(',');
    static readonly string[] JSur = "佐藤,Sato,鈴木,Suzuki,田中,Tanaka,山本,Yamamoto,渡邊,Watanabe,小林,Kobayashi,加藤,Kato,吉田,Yoshida,松本,Matsumoto,井上,Inoue".Split(','), JGiv = "一郎,Ichiro,次郎,Jiro,三郎,Saburo,清,Kiyoshi,正雄,Masao,茂,Shigeru,勇,Isamu,武,Takeshi,實,Minoru,弘,Hiroshi".Split(',');
    static readonly string[] Quirk = { "愛唱家鄉小曲", "話不多，槍打得準", "怕打雷，不怕子彈", "會修槍", "寫得一手好字，常替弟兄寫家書", "飯量特別大", "想攢錢回家娶親", "口袋裡總放著一包老家的土", "愛講笑話", "每天早上第一個起來燒水" };

    readonly Dictionary<int[], int[]> mates = new Dictionary<int[], int[]>();
    /// <summary>陣亡名冊：姓、名、籍貫、殺敵、兵種階級、陣亡地點、哪一天、撫卹了沒有。</summary>
    public readonly List<int[]> fallen = new List<int[]>();
    public class Hurt2 { public int[] unit; public int back; } public readonly List<Hurt2> ward = new List<Hurt2>();
    readonly List<int[]> kin = new List<int[]>();      // 領了撫卹金、過陣子可能有弟弟來投軍的人家

    static string Pair(string[] a, int i) => a[i % (a.Length / 2) * 2 + (Lang.Zh || Lang.Id == "ja" ? 0 : 1)];
    static string FullName(int s, int g) { bool j = s >= JapanName; string a = Pair(j ? JSur : Sur, j ? s - JapanName : s), b = Pair(j ? JGiv : Giv, g); return Lang.Zh || Lang.Id == "ja" ? a + b : a + " " + b; }
    public static string HomeName(int h) => h < 0 || h >= World.Sites.Count ? "日本" : World.Sites[h].name;

    /// <summary>這名士兵的來歷；第一次問到時才編出來。</summary>
    public int[] MateOf(int[] u)
    {
        if (u == null) return null; if (mates.TryGetValue(u, out var m)) return m; m = new int[MateLen]; m[6] = day;
        if (u[0] == (int)Fac.Japan) { m[0] = JapanName + Random.Range(0, JSur.Length / 2); m[1] = Random.Range(0, JGiv.Length / 2); m[2] = -1; }
        else { m[0] = Random.Range(0, Sur.Length / 2); m[1] = Random.Range(0, Giv.Length / 2); var l = World.Sites.Where(s => s.home == (Fac)u[0]).ToList(); if (l.Count == 0) l = World.Sites.Where(s => s.home != Fac.Japan).ToList(); m[2] = World.Sites.IndexOf(l[Random.Range(0, l.Count)]); }
        return mates[u] = m;
    }
    public string MateName(int[] u) { var m = MateOf(u); return FullName(m[0], m[1]); }
    public static bool IsCaptain(Npc n) => n && n.unit != null && I.mates.TryGetValue(n.unit, out var m) && m[7] == 1;
    public int Captains => Units.Count(Leads); bool Leads(int[] u) => mates.TryGetValue(u, out var m) && m[7] == 1;

    /// <summary>頭上顯示名字：隊長和殺敵十人以上的老兵。</summary>
    void Nameplate(Npc n) { var m = MateOf(n.unit); if (m[7] == 1) n.title = "隊長 " + FullName(m[0], m[1]); else if (m[3] >= 10) n.title = FullName(m[0], m[1]); }
    static void Boost(Npc n) { n.maxHp = Mathf.Round(n.maxHp * 1.3f); n.hp = n.maxHp; n.dmgMul *= 1.15f; }
    /// <summary>提拔成隊長：血更厚、同隊的人士氣更穩；他要是陣亡，全隊會動搖。</summary>
    public bool Promote(Npc n)
    {
        return n && Promote(n.unit, n);
    }
    bool Promote(int[] u, Npc n)
    {
        if (u == null || Leads(u)) return false; if (Captains >= CaptainMax) { HUD.Toast($"最多只能有 {CaptainMax} 名隊長"); return false; } if (!Pay(CaptainCost)) return false;
        MateOf(u)[7] = 1; FitArm(u, n); if (n) { Boost(n); Nameplate(n); } HUD.Toast($"{MateName(u)}升任隊長，配發{Weapon.All[u[4]].name}"); return true;
    }

    /// <summary>部下打倒一名敵人。</summary>
    void Merit(Npc n) { var m = MateOf(n.unit); m[3]++; if (m[3] == 10 || m[3] % 25 == 0) { Nameplate(n); HUD.Toast($"{MateName(n.unit)}（{HomeName(m[2])}人）累計殺敵 {m[3]} 人"); } }
    /// <summary>打完一場仗，在場的人都記一筆。</summary>
    void Served() { foreach (var u in Units.ToList()) MateOf(u)[4]++; }

    float lossTold = -99;
    /// <summary>部下倒下：可能只是重傷，抬下去養一個月就回來；救不回來的記進陣亡名冊。</summary>
    void Lost(Npc n)
    {
        var u = n.unit; var m = MateOf(u); string who = MateName(u); bool known = m[7] == 1 || m[3] >= 5 || u[2] > 0; n.unit = null; mates.Remove(u);
        if (n.fac == Fac.Player && Random.value < (known ? .5f : .3f)) { m[5]++; mates[u] = m; ward.Add(new Hurt2 { unit = u, back = day + 2 }); if (known) HUD.Toast($"{who}受了重傷，被抬下去養傷"); return; }
        fallen.Add(new[] { m[0], m[1], m[2], m[3], KeyOf(u), World.Sites.IndexOf(Local), day, 0 }); if (fallen.Count > 300) fallen.RemoveAt(0);
        if (known || Time.time - lossTold > 25) { lossTold = Time.time; HUD.Toast(m[7] == 1 ? $"隊長{who}（{HomeName(m[2])}人）陣亡！" : $"{who}（{HomeName(m[2])}人）陣亡，生前殺敵 {m[3]} 人"); }
    }

    public int Unpaid => fallen.Count(f => f[7] == 0); public static int PensionOf(int[] f) => 15 + f[4] % 10 * 10;
    /// <summary>軍心：撫卹給得勤快大家就肯拚命，拖著不給就寒心。影響全軍士氣的底子。</summary>
    public int Spirit { get { int late = fallen.Count(f => f[7] == 0 && day - f[6] >= 2), paid = fallen.Count(f => f[7] == 1 && day - f[6] < 12); return Mathf.Clamp(Mathf.Min(12, paid * 2) - Mathf.Min(24, late * 2) + mood, -26, 16); } }

    public bool Pension(int[] f)
    {
        if (f[7] == 1 || !Pay(PensionOf(f))) return false; f[7] = 1; if (f[2] >= 0) { var s = World.Sites[f[2]]; s.recruits = Mathf.Min(10, s.recruits + 1); if (Mine(s)) s.loyalty = Mathf.Min(100, s.loyalty + 3); if (Random.value < .25f) kin.Add(new[] { f[0], f[2] }); }
        return true;
    }
    /// <summary>每月自動發撫卹金；發到大洋不夠為止。</summary>
    public bool autoPension; int nagDay = -99, nagLate;
    public int PensionAll() { int k = 0; foreach (var f in fallen.Where(f => f[7] == 0).ToList()) { if (money < PensionOf(f)) break; if (Pension(f)) k++; } if (k > 0) HUD.Toast($"{k} 戶人家收到了撫卹金，弟兄們心裡踏實"); return k; }

    /// <summary>每月：傷兵歸隊、陣亡者的弟弟來投軍、撫卹拖太久會有人抱怨。</summary>
    void RosterMonth()
    {
        foreach (var h in ward.Where(h => day >= h.back).ToList())
        {
            if (OwnMen >= PartyMax) break; ward.Remove(h); var n = Raise(h.unit, Player.I.transform.position + new Vector3(Random.Range(-4f, 4f), 0, Random.Range(-4f, 4f))); Enlist(n); Nameplate(n); HUD.Toast($"{MateName(h.unit)}傷好了，回到隊伍");
        }
        foreach (var k in kin) if (OwnMen < PartyMax) { var n = Recruit(Fac.Player); var m = MateOf(n.unit); m[0] = k[0]; m[2] = k[1]; HUD.Toast($"{HomeName(k[1])}來信：收到撫卹金，{MateName(n.unit)}替哥哥來投軍"); } kin.Clear();
        if (autoPension && Unpaid > 0) PensionAll();
        int late = fallen.Count(f => f[7] == 0 && day - f[6] >= 2); if (late == 0) nagLate = 0; else if (late > nagLate + 4 || day - nagDay >= 6 || day < nagDay) { nagLate = late; nagDay = day; HUD.Toast($"{late} 名陣亡弟兄還沒撫卹，軍心下降。打開部隊，按「撫卹」"); }      // 半年提醒一次，又多欠五人以上才提早說
    }

    // ============================================================ 名冊畫面（按 P 進部隊，再按「名冊」）
    string MateLine(int[] u) { var m = MateOf(u); return $"{(m[7] == 1 ? "【隊長】" : "")}{MateName(u)}　{HomeName(m[2])}人　{UnitName(KeyOf(u))}　殺敵 {m[3]}"; }
    public void Roster(int page = 0)
    {
        const int per = 12; var l = Units.ToList().OrderByDescending(u => MateOf(u)[7]).ThenByDescending(u => MateOf(u)[3]).ThenByDescending(u => u[2]).ToList(); int pages = Mathf.Max(1, (l.Count + per - 1) / per); page = Mathf.Clamp(page, 0, pages - 1);
        var o = new List<(string, Action)> { ($"陣亡名冊　{fallen.Count} 人{(Unpaid > 0 ? $"　還有 {Unpaid} 人沒有撫卹" : "")}", () => Memorial()) };
        foreach (var u in l.Skip(page * per).Take(per)) { var k = u; int pg = page; o.Add((MateLine(u), () => MateMenu(k, pg))); }
        if (pages > 1) { int pg = page; o.Add(("下一頁", () => Roster((pg + 1) % pages))); } o.Add(("返回部隊", HUD.OpenParty));
        string sp = Spirit >= 4 ? "高昂" : Spirit <= -10 ? "低落" : Spirit < 0 ? "有怨言" : "平穩";
        HUD.Menu("老兵名冊", $"隨身弟兄 {l.Count} 人　　隊長 {Captains}/{CaptainMax}　　養傷中 {ward.Count} 人　　軍心 {sp}\n點一個名字可以看他的來歷、提拔他當隊長。{(pages > 1 ? $"\n第 {page + 1}/{pages} 頁" : "")}", o.ToArray()); HUD.back = HUD.OpenParty;
    }
    void MateMenu(int[] u, int page)
    {
        var n = party.FirstOrDefault(x => x && !x.dead && x.unit == u); if (!n && rear.All(r => r.u != u)) { Roster(page); return; } var m = MateOf(u); var o = new List<(string, Action)>();
        if (m[7] == 0) o.Add(($"提拔為隊長　{CaptainCost} 大洋", () => { Promote(u, n); MateMenu(u, page); })); o.Add(($"給他盤纏，讓他平安回鄉　{RetireCost} 大洋", () => { Retire(u, n); Roster(page); })); o.Add(("返回名冊", () => Roster(page)));
        HUD.Menu(MateName(u), $"{HomeName(m[2])}人　{UnitName(KeyOf(u))}{(m[7] == 1 ? "　隊長" : "")}\n{Chronicle.Date(m[6])}入伍\n打過 {m[4]} 場仗　殺敵 {m[3]} 人　負傷 {m[5]} 次\n{Quirk[(m[0] * 7 + m[1]) % Quirk.Length]}\n\n隊長的血更厚，同隊的人士氣更穩；但他要是陣亡，全隊都會動搖。", o.ToArray()); HUD.back = () => Roster(page);
    }
    public const int RetireCost = 30;
    /// <summary>送老兵回鄉：他會在家鄉替你說好話，那裡多幾個人願意投軍。</summary>
    public bool Retire(Npc n) => n && Retire(n.unit, n);
    bool Retire(int[] u, Npc n)
    {
        if (!Pay(RetireCost)) return false; var m = MateOf(u); string who = MateName(u); if (n) { party.Remove(n); Destroy(n.gameObject); } else rear.RemoveAll(r => r.u == u); mates.Remove(u); if (m[2] >= 0) { var s = World.Sites[m[2]]; s.recruits = Mathf.Min(10, s.recruits + 1 + m[3] / 10); if (Mine(s)) s.loyalty = Mathf.Min(100, s.loyalty + 4); }
        HUD.Toast($"{who}回{HomeName(m[2])}去了，逢人就說你的好話"); return true;
    }
    public void Memorial(int page = 0)
    {
        const int per = 12; var l = fallen.AsEnumerable().Reverse().OrderBy(f => f[7]).ToList(); int pages = Mathf.Max(1, (l.Count + per - 1) / per); page = Mathf.Clamp(page, 0, pages - 1); int due = l.Where(f => f[7] == 0).Sum(PensionOf); var o = new List<(string, Action)>();
        if (due > 0) o.Add(($"全部撫卹　{Unpaid} 戶　{due} 大洋", () => { if (PensionAll() == 0) HUD.Toast("大洋不夠"); Memorial(); }));
        o.Add((autoPension ? "每月自動撫卹　開" : "每月自動撫卹　關", () => { autoPension = !autoPension; Memorial(); }));
        foreach (var x in l.Skip(page * per).Take(per)) { var f = x; o.Add(($"{FullName(f[0], f[1])}　{HomeName(f[2])}人　殺敵 {f[3]}　{(f[7] == 1 ? "已撫卹" : $"撫卹 {PensionOf(f)} 大洋")}", () => { int pg = page; if (f[7] == 0 && Pension(f)) HUD.Toast($"撫卹金送到了{HomeName(f[2])}"); Epitaph(f, pg); })); }
        if (pages > 1) { int pg = page; o.Add(("下一頁", () => Memorial((pg + 1) % pages))); } o.Add(("返回名冊", () => Roster()));
        HUD.Menu("陣亡名冊", l.Count == 0 ? "還沒有人陣亡。" : "撫卹金會送到他們的家鄉：那裡的人更願意跟你走，弟兄們也更肯拚命。\n拖超過兩個月不給，全軍士氣會下降。", o.ToArray()); HUD.back = () => Roster();
    }
    void Epitaph(int[] f, int page) { HUD.Menu(FullName(f[0], f[1]), $"{HomeName(f[2])}人　{UnitName(f[4])}\n{Chronicle.Date(f[6])}在{HomeName(f[5])}附近陣亡　殺敵 {f[3]} 人\n{(f[7] == 1 ? "撫卹金已經送到他家裡。" : "撫卹金還沒有給。")}", ("返回", () => Memorial(page))); HUD.back = () => Memorial(page); }

    // ============================================================ 存檔
    int[] MatesFor(IEnumerable<int[]> us) => us.SelectMany(MateOf).ToArray();
    void SaveMates(SaveData d)
    {
        d.mates = MatesFor(Units.ToList()); d.stashMates = MatesFor(World.Sites.SelectMany(s => s.stash)); d.guardMates = MatesFor(Heroes.SelectMany(h => h.squad));
        d.fallen = Flat6(fallen); d.hurt = Flat6(ward.Select(h => h.unit)); d.hurtMates = MatesFor(ward.Select(h => h.unit)); d.hurtBack = ward.Select(h => h.back).ToArray(); d.kin = Flat6(kin);
    }
    /// <summary>舊存檔沒有這些資料：每個人的來歷在第一次用到時補上。</summary>
    void LoadMates(SaveData d)
    {
        mates.Clear(); fallen.Clear(); ward.Clear(); kin.Clear(); int[] Part(int[] a, int i, int n) => a.Skip(i * n).Take(n).ToArray();
        void Give(List<int[]> us, int[] a) { if (a == null || a.Length != us.Count * MateLen) return; for (int i = 0; i < us.Count; i++) mates[us[i]] = Part(a, i, MateLen); }
        var men = party.Where(n => n.unit != null).ToList(); Give(Units.ToList(), d.mates); foreach (var n in men) { if (IsCaptain(n)) Boost(n); Nameplate(n); } Give(World.Sites.SelectMany(s => s.stash).ToList(), d.stashMates); Give(Heroes.SelectMany(h => h.squad).ToList(), d.guardMates);
        if (d.fallen != null) for (int i = 0; i < d.fallen.Length / FallenLen; i++) fallen.Add(Part(d.fallen, i, FallenLen)); if (d.kin != null) for (int i = 0; i < d.kin.Length / 2; i++) kin.Add(Part(d.kin, i, 2));
        if (d.hurtBack != null && d.hurt != null && d.hurt.Length == d.hurtBack.Length * UnitLen) { for (int i = 0; i < d.hurtBack.Length; i++) ward.Add(new Hurt2 { unit = Cut(d.hurt, i), back = d.hurtBack[i] }); Give(ward.Select(h => h.unit).ToList(), d.hurtMates); }
    }
}
