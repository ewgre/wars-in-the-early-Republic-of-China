using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>一匹登記過的馬。四項能力 0 到 100，50 是普通馬。</summary>
public class Steed
{
    public const int Home = 0, Out = 1, Hurt = 2, Mating = 3, Carrying = 4, Foal = 5, Unborn = 6, Len = 15;
    public int cash;
    public int CashMax => Space * 100;
    public int id, breed, coat, hp, spd, sta, bty, home, state, mom, dad, name, sack = 1; public bool male; public float until; public Horse obj;

    public static readonly string[] Breeds = { "蒙古馬", "河曲馬", "伊犁馬", "三河馬", "汗血馬", "川馬" };
    public static readonly string[] Note = { "耐力好，跑得久", "骨架粗壯，最耐打", "腿長，跑得最快", "各方面都均衡", "毛色漂亮，又快又名貴", "個子小，便宜耐操" };
    static readonly int[,] Base = { { 55, 45, 75, 36 }, { 78, 43, 56, 45 }, { 47, 72, 55, 58 }, { 58, 58, 58, 55 }, { 40, 68, 50, 80 }, { 45, 40, 65, 30 } };
    public static readonly string[] Names = { "追風", "踏雪", "烏騅", "赤電", "奔雷", "流雲", "逐日", "照夜", "飛霜", "紫燕", "黃驃", "青驄", "白義", "驚帆", "絕影", "凌霄", "破陣", "鐵蹄", "晚霞", "小滿", "金鬃", "墨玉", "長風", "驪珠" };
    public static readonly string[] Grades = { "凡馬", "良馬", "駿馬", "寶馬", "神駒" };

    public string Name => Names[name % Names.Length]; public string Breed => Breeds[breed]; public string Sex => male ? "公" : "母";
    public float Mean => (hp + spd + sta + bty) / 4f; public int Grade => Mean >= 85 ? 4 : Mean >= 72 ? 3 : Mean >= 60 ? 2 : Mean >= 48 ? 1 : 0;
    public bool Adult => state < Foal; public int Value => Mathf.RoundToInt(30 * Mathf.Exp((Mean - 30) / 13.5f) * (1 + bty / 200f) / 5) * 5;
    /// <summary>神駒：跑得比汽車快，挨得住幾十發子彈。</summary>
    public bool Divine => Grade == 4; public float Life => (120 + hp * 2) * (Divine ? 10 : 1); public float Top => Divine ? Mathf.Max(26, 22 + spd * .05f) : 11.5f + spd * .06f;
    public string Title => $"{Name}　{Grades[Grade]}　{Breed}（{Sex}）"; public string Stats => $"體格 {hp}　速度 {spd}　耐力 {sta}　品相 {bty}　置物 {sack} 級";

    /// <summary>置物空間等級 1 到 5：馬鞍袋放得下幾件，最多 50。</summary>
    public static readonly int[] Spaces = { 16, 24, 32, 40, 50 }; public int Space => Spaces[sack - 1]; public int SackCost => sack * sack * 100;
    public static Steed Roll(int breed, int lo, int hi)
    {
        int S(int k) => Mathf.Clamp(Base[breed, k] + Random.Range(lo, hi + 1), 5, 100);
        var k = new Steed { breed = breed, male = Random.value < .5f, coat = breed == 4 ? (Random.value < .6f ? 2 : 3) : Random.Range(0, 4), hp = S(0), spd = S(1), sta = S(2), bty = S(3), name = Random.Range(0, Names.Length) }; k.sack = k.hp >= 70 ? 2 : 1; return k;
    }
    /// <summary>小馬：每一項在父母的平均值上下浮動，略為偏好；不同品種混血更壯，近親會退化。</summary>
    public static Steed Child(Steed mare, Steed sire)
    {
        bool kin = mare.id == sire.mom || sire.id == mare.dad || mare.mom > 0 && mare.mom == sire.mom || mare.dad > 0 && mare.dad == sire.dad; int bonus = kin ? -8 : mare.breed != sire.breed ? 2 : 0;
        int S(int a, int b) => Mathf.Clamp(Mathf.RoundToInt((a + b) / 2f + Random.Range(-5f, 9f) + (Random.value < .08f && !kin ? 10 : 0)) + bonus, 5, 100);
        var like = Random.value < .5f ? mare : sire; return new Steed { breed = like.breed, coat = (Random.value < .5f ? mare : sire).coat, male = Random.value < .5f, hp = S(mare.hp, sire.hp), spd = S(mare.spd, sire.spd), sta = S(mare.sta, sire.sta), bty = S(mare.bty, sire.bty), mom = mare.id, dad = sire.id, name = Random.Range(0, Names.Length), state = Unborn, home = mare.home, sack = Mathf.Max(mare.sack, sire.sack) };
    }
    public int[] Pack() => new[] { id, breed, coat, hp, spd, sta, bty, home, state, mom, dad, name, male ? 1 : 0, Mathf.RoundToInt(until * 100), sack };
    public static Steed Read(int[] a, int i) => new Steed { id = a[i], breed = Mathf.Clamp(a[i + 1], 0, Breeds.Length - 1), coat = Mathf.Clamp(a[i + 2], 0, 3), hp = a[i + 3], spd = a[i + 4], sta = a[i + 5], bty = a[i + 6], home = a[i + 7], state = a[i + 8], mom = a[i + 9], dad = a[i + 10], name = Mathf.Abs(a[i + 11]), male = a[i + 12] == 1, until = a[i + 13] / 100f, sack = Mathf.Clamp(a[i + 14], 1, 5) };
}

/// <summary>馬廄：各城分開買房間；買馬、登記野馬、配種、死後復活、吹哨叫馬。</summary>
public partial class Game
{
    public const int Stall = 0, Mate = 1, Nursery = 2; public const float MateDays = .5f, CarryDays = 1.5f, FoalDays = 2, HurtDays = .5f; const int BreedFee = 50, MarkFee = 30; static readonly int[] RoomMax = { 8, 3, 3 };
    static readonly string[] RoomName = { "馬欄", "配種房", "產駒房" };
    public readonly List<Steed> steeds = new List<Steed>(); readonly Dictionary<int, int[]> rooms = new Dictionary<int, int[]>(); int nextSteed = 1; public int marked; public readonly List<Horse> feral = new List<Horse>(); float feralT = 70, steedT, callAt = -1;
    public float Clock => day + World.Hour / 24;
    static int Ix(Site s) => World.Sites.IndexOf(s);
    public int[] Rooms(Site s) { int i = Ix(s); if (!rooms.TryGetValue(i, out var r)) rooms[i] = r = new int[3]; return r; }
    /// <summary>同一座城、同一種房間，第 n 間要 100 × n 平方。</summary>
    public int RoomCost(Site s, int kind) { int n = Rooms(s)[kind] + 1; return 100 * n * n; }
    public int InUse(Site s, int kind) { int i = Ix(s); return steeds.Count(x => x.home == i && (kind == Stall ? x.Adult : kind == Mate ? x.state == Steed.Mating && !x.male : x.state == Steed.Foal)); }
    public bool Vacant(Site s, int kind) => InUse(s, kind) < Rooms(s)[kind];
    Steed ById(int id) => steeds.FirstOrDefault(x => x.id == id); static string Hours(float days) => $"{Mathf.Max(1, Mathf.CeilToInt(days * 24))} 小時";

    public Steed Enroll(Steed k, Site s, int state = Steed.Home) { k.id = nextSteed++; k.home = Ix(s); k.state = state; steeds.Add(k); if (marked == 0 && k.Adult) marked = k.id; return k; }

    /// <summary>把登記過的馬放到場上。</summary>
    public Horse Bring(Steed k, Vector3 p, float yaw = 0) { if (k.obj) Destroy(k.obj.gameObject); k.obj = Horse.Make(p, yaw, true, k); return k.obj; }
    /// <summary>牽回馬廄；鞍袋裡的東西交回給你，放不下的留在地上。</summary>
    void PutAway(Steed k)
    {
        var h = k.obj; if (h) { if (h.rider) Player.I.Dismount(false); foreach (int it in h.bag) if (Player.I.bag.Count < Player.BagMax) Player.I.bag.Add(it); else Pickup.DropItem(it, Player.I.transform.position + Vector3.right); h.bag.Clear(); Destroy(h.gameObject); k.obj = null; }
        if (k.state == Steed.Out) k.state = Steed.Home;
    }
    public void SteedDown(Steed k) { k.state = Steed.Hurt; k.until = Clock + HurtDays; k.obj = null; HUD.Toast($"「{k.Name}」倒下了，會被送回{World.Sites[k.home].name}馬廄休養，{Hours(HurtDays)}後復原"); }
    /// <summary>被俘時：登記過的馬自己跑回馬廄，其他的就沒了。</summary>
    void SteedsFlee() { foreach (var k in steeds) if (k.state == Steed.Out) { if (k.obj) { k.obj.bag.Clear(); Destroy(k.obj.gameObject); k.obj = null; } k.state = Steed.Home; } callAt = -1; }

    // ------------------------------------------------------------ 時間
    public void SteedTick()
    {
        foreach (var k in steeds.ToArray())
        {
            var s = World.Sites[k.home]; bool due = Clock >= k.until;
            if (due) switch (k.state)
            {
                case Steed.Hurt: k.state = Steed.Home; HUD.Toast(Holder(k) != null ? $"「{k.Name}」養好傷，回到{Holder(k).name}身邊了" : $"「{k.Name}」在{s.name}馬廄養好傷了，可以吹哨叫牠"); break;
                case Steed.Mating: if (k.male) k.state = Steed.Home; else { k.state = Steed.Carrying; k.until = Clock + CarryDays; HUD.Toast($"「{k.Name}」懷了小馬"); } break;
                case Steed.Carrying:
                    if (!Vacant(s, Nursery)) break; var f = steeds.FirstOrDefault(x => x.state == Steed.Unborn && x.mom == k.id); k.state = Steed.Home; if (f == null) break; f.state = Steed.Foal; f.until = Clock + FoalDays; HUD.Toast($"{s.name}馬廄添了一匹小馬：{f.Title}"); break;
                case Steed.Foal: if (!Vacant(s, Stall)) break; k.state = Steed.Home; HUD.Toast($"「{k.Name}」長大了，可以騎了"); break;
            }
            bool show = s.live && !s.filling && (k.state == Steed.Home || k.state == Steed.Foal);      // 人在城裡時，看得到自己養的馬
            if (k.state != Steed.Out && k.obj && !k.obj.rider && (!show || k.obj.young != (k.state == Steed.Foal))) { Destroy(k.obj.gameObject); k.obj = null; }
            if (show && !k.obj) { int n = steeds.Where(x => x.home == k.home).ToList().IndexOf(k); if (n < 9) { float a = n * .7f + .4f; if (World.OnNav(Loc(s, -21 + Mathf.Cos(a) * (4 + n % 2 * 1.6f), -20 + Mathf.Sin(a) * (4 + n % 2 * 1.6f)), 4, out var spot)) Bring(k, spot, n * 97); } }
        }
        HeroSteeds(); if (callAt >= 0 && Time.time >= callAt) Arrive(); FeralTick();
    }

    // ------------------------------------------------------------ 吹哨
    public void Whistle()
    {
        var p = Player.I; if (p.boat || p.car || InRing) return; Sfx.Play("whistle", p.transform.position); if (p.horse) return;
        var plain = Horse.All.Where(h => h && h.owned && h.steed == null && !h.dead).OrderBy(h => Flat(h.transform.position, p.transform.position)).FirstOrDefault(); var k = ById(marked);
        if (k == null || !k.Adult) { if (plain) { Send(plain); return; } HUD.Toast(steeds.Count == 0 ? "你還沒有登記過的馬，到城裡找馬販子" : "先到馬廄選一匹馬，哨子才知道要叫誰"); return; }
        if (k.state == Steed.Hurt) { HUD.Toast($"「{k.Name}」還在{World.Sites[k.home].name}休養，再等 {Hours(k.until - Clock)}"); if (plain && Flat(plain.transform.position, p.transform.position) < 200) Send(plain); return; }
        if (k.state == Steed.Mating || k.state == Steed.Carrying) { HUD.Toast($"「{k.Name}」現在不能離開馬廄"); return; }
        if (Holder(k) != null) { HUD.Toast($"「{k.Name}」現在由{Holder(k).name}騎著"); return; } if (callAt >= 0) { HUD.Toast($"「{k.Name}」正在路上，約 {Mathf.Max(1, callAt - Time.time):0} 秒後到"); return; }
        var from = k.obj ? k.obj.transform.position : World.Sites[k.home].Pos; float d = Flat(from, p.transform.position); if (k.obj && d < 160) { if (k.state == Steed.Home) k.state = Steed.Out; Send(k.obj); return; }
        float wait = Mathf.Clamp(d / 25, 6, 60); callAt = Time.time + wait; calling = k.id; HUD.Toast($"「{k.Name}」聽到哨聲，正從{(k.obj ? "遠處" : World.Sites[k.home].name)}趕來，約 {wait:0} 秒後到");
    }
    int calling;
    void Arrive()
    {
        callAt = -1; var k = ById(calling); var p = Player.I; if (k == null || Holder(k) != null || p.dead || p.boat || k.state != Steed.Home && k.state != Steed.Out || k.obj && k.obj.rider) return;
        var at = Behind(p, 42); if (!k.obj) Bring(k, at); else k.obj.JumpTo(at); k.state = Steed.Out; Send(k.obj); HUD.Toast($"「{k.Name}」跑來了");
    }
    static Vector3 Behind(Player p, float r) { for (int i = 0; i < 12; i++) { var at = p.transform.position + Quaternion.Euler(0, 180 + (i % 2 == 0 ? 1 : -1) * i * 14, 0) * p.CamForward * (r - i * 2); if (World.OnNav(at, 5, out var q)) return q; } return p.transform.position + p.transform.right * 3; }
    void Send(Horse h) { if (Flat(h.transform.position, Player.I.transform.position) > 60) h.JumpTo(Behind(Player.I, 42)); h.Call(); }

    // ------------------------------------------------------------ 野馬：少見，跑步或騎馬靠近會嚇跑
    void FeralTick()
    {
        var p = Player.I.transform.position; feral.RemoveAll(h => !h || h.dead || !h.Wild); foreach (var h in feral.ToArray()) if (!h.rider && Flat(h.transform.position, p) > 230) { Destroy(h.gameObject); feral.Remove(h); }
        if (AutoTest.Running || feral.Count > 0 || battle != null && battle.live || Player.I.boat || World.Sites.Any(s => Flat(s.Pos, p) < s.r + 90) || (feralT -= 1) > 0) return;
        feralT = Random.Range(150, 330); Herd(Random.value < .3f ? 2 : 1);
    }
    public Horse Herd(int n)
    {
        var p = Player.I; Horse last = null; var cl = World.Climate(p.transform.position.x, p.transform.position.z); int breed = cl.x > .4f ? (Random.value < .75f ? 2 : 4) : cl.y > .4f ? (Random.value < .6f ? 0 : 3) : Random.value < .5f ? 1 : 5;
        for (int i = 0; i < n; i++)
        {
            var at = p.transform.position + Quaternion.Euler(0, Random.Range(-40f, 40f), 0) * p.CamForward * Random.Range(55f, 80f); if (World.RiverDist(at.x, at.z) < 16 || World.Shore(at.x, at.z) < 26 || !World.OnNav(at, 6, out at)) continue;
            last = Horse.Make(at, Random.value * 360, false, Steed.Roll(breed, -8, 14)); feral.Add(last);
        }
        if (last) HUD.Toast("附近有野馬。慢慢走過去，跑步或開槍會把牠嚇跑"); return last;
    }

    // ------------------------------------------------------------ 馬廄選單
    readonly Dictionary<int, (int day, List<Steed> list)> forSale = new Dictionary<int, (int, List<Steed>)>();
    public List<Steed> ForSale(Site s)
    {
        int i = Ix(s), d = day / 2; if (forSale.TryGetValue(i, out var q) && q.day == d) return q.list; var l = new List<Steed>(); var was = Random.state; Random.InitState(i * 7919 + d * 104729 + 17); var cl = World.Climate(s.c.x, s.c.y);
        for (int k = 0; k < 4; k++) { int b = Random.value < .45f ? cl.x > .35f ? (Random.value < .7f ? 2 : 4) : cl.y > .35f ? (Random.value < .5f ? 0 : 3) : Random.value < .5f ? 1 : 5 : Random.Range(0, 6); bool fine = k == 3; l.Add(Steed.Roll(b, k == 0 ? -20 : fine ? 0 : -12, k == 0 ? -4 : fine ? 14 : 8)); }
        Random.state = was; forSale[i] = (d, l); return l;
    }

    void Pay(int c, Action ok, Action back) { if (money < c) { HUD.Toast("大洋不夠"); back(); return; } money -= c; Sfx.Play("coin", Player.I.transform.position); ok(); back(); }

    public void StableMenu(Npc n)
    {
        var s = n.site; var r = Rooms(s); var o = new List<(string, Action)>(); Action me = () => StableMenu(n); int i = Ix(s); var here = steeds.Where(x => x.home == i && x.state != Steed.Unborn).ToList();
        o.Add(("買馬", () => BuyHorseMenu(n))); if (here.Count > 0) o.Add(($"我的馬（{here.Count}）", () => MyHorses(n))); if (r[Mate] > 0) o.Add(("配種", () => MateMenu(n)));
        foreach (var h in Horse.All.Where(h => h && !h.dead && Flat(h.transform.position, n.transform.position) < 40).ToArray())
        {
            var q = h; if (h.steed != null && h.owned) { if (h.steed.state == Steed.Out) o.Add(($"把「{h.steed.Name}」牽進馬廄", () => { Lodge(q.steed, s); me(); })); }
            else if (h.owned || h.tamed) o.Add(($"登記{(h.owned ? "你的馬" : "這匹野馬")}　{MarkFee} 大洋", () => { if (!Vacant(s, Stall)) { HUD.Toast("馬欄滿了，先多買一間"); me(); return; } Pay(MarkFee, () => MarkHorse(q, s), me); }));
        }
        for (int k = 0; k < 3; k++) { int kind = k; if (r[k] < RoomMax[k]) o.Add(($"買一間{RoomName[k]}　{RoomCost(s, k)} 大洋", () => Pay(RoomCost(s, kind), () => { r[kind]++; HUD.Toast($"{s.name}多了一間{RoomName[kind]}"); }, me))); }
        o.Add(("怎麼養馬", () => { HUD.Menu("養馬", "・馬欄：每匹馬要一間。登記在馬欄裡的馬死了也會回來，休養半天就好。\n・配種房：一公一母住同一座城，就能配種。\n・產駒房：小馬在這裡出生、長大，大約四天。\n・每座城的馬廄分開算，同一種房間越買越貴。\n・小馬大多比父母的平均好一點；不同品種混血更壯，近親會退化。\n・野外偶爾有野馬。慢慢走近、騎上去，再騎到馬廄登記。\n・置物空間最高 5 級，馬鞍袋能放 50 件。等級會傳給小馬。\n・戰場上撿到的馬只能暫時騎，不能登記。\n・吹哨子可以叫馬過來，離得越遠要等越久。", ("返回", me)); HUD.back = me; }));
        o.Add(("告辭", null)); HUD.Menu($"{s.name}馬廄", $"「養馬先要有馬欄。馬登記在我這兒，就丟不了。」\n\n馬欄 {InUse(s, Stall)}/{r[0]}　　配種房 {InUse(s, Mate)}/{r[1]}　　產駒房 {InUse(s, Nursery)}/{r[2]}　　大洋 {money}", o.ToArray());
    }
    /// <summary>登記：野馬或自己原本的馬從此是資產，死了會回馬廄。</summary>
    public Steed MarkHorse(Horse h, Site s)
    {
        var k = h.steed ?? new Steed { breed = 0, male = Random.value < .5f, coat = h.coat, hp = 50, spd = 50, sta = 50, bty = 45, name = Random.Range(0, Steed.Names.Length) }; Enroll(k, s, Steed.Out); marked = k.id; feral.Remove(h); h.owned = true; h.tamed = h.loose = h.lent = false; h.steed = k; k.obj = h; h.Fit(); HUD.Toast($"登記好了：{k.Title}"); return k;
    }
    public bool Lodge(Steed k, Site s)
    {
        int i = Ix(s); if (k.home != i && !Vacant(s, Stall)) { HUD.Toast("馬欄滿了，先多買一間"); return false; } if (k.obj && k.obj.bag.Count > Player.BagMax - Player.I.bag.Count) { HUD.Toast("背包放不下馬鞍袋裡的東西，先清一清"); return false; } bool moved = k.home != i; k.home = i; PutAway(k); HUD.Toast(moved ? $"「{k.Name}」改住{s.name}馬廄" : $"「{k.Name}」回到馬欄了"); return true;
    }
    void BuyHorseMenu(Npc n)
    {
        var s = n.site; var o = new List<(string, Action)>(); Action me = () => BuyHorseMenu(n);
        foreach (var x in ForSale(s)) { var k = x; o.Add(($"{k.Title}　{k.Value} 大洋\n{k.Stats}", () => { if (!Vacant(s, Stall)) { HUD.Toast("馬欄滿了，先多買一間"); me(); return; } Pay(k.Value, () => { ForSale(s).Remove(k); Enroll(k, s); if (InUse(s, Stall) == 1) marked = k.id; HUD.Toast($"「{k.Name}」是你的了，已經牽進馬欄"); }, me); })); }
        o.Add(("返回", () => StableMenu(n))); HUD.Menu("買馬", $"空的馬欄 {Rooms(s)[Stall] - InUse(s, Stall)} 間　　大洋 {money}\n體格決定耐打，速度決定跑多快，耐力決定能疾馳多久；品相好的馬值錢，騎著牠領地的民心也會上升。", o.ToArray()); HUD.back = () => StableMenu(n);
    }
    string StateText(Steed k) => k.state == Steed.Home ? "在馬欄" : k.state == Steed.Out ? Holder(k) != null ? Holder(k).name + "騎著" : "在外面" : k.state == Steed.Hurt ? $"休養中，還要 {Hours(k.until - Clock)}" : k.state == Steed.Mating ? $"配種中，還要 {Hours(k.until - Clock)}" : k.state == Steed.Carrying ? (Clock >= k.until ? "要生了，等空的產駒房" : $"懷孕中，還要 {Hours(k.until - Clock)}") : Clock >= k.until ? "長大了，等空的馬欄" : $"小馬，還要 {Hours(k.until - Clock)} 長大";
    void MyHorses(Npc n)
    {
        int i = Ix(n.site); var o = new List<(string, Action)>(); foreach (var x in steeds.Where(x => x.home == i && x.state != Steed.Unborn)) { var k = x; o.Add(($"{(k.id == marked ? "★ " : "")}{k.Title}\n{StateText(k)}", () => HorseMenu(n, k))); }
        o.Add(("返回", () => StableMenu(n))); HUD.Menu("我的馬", "★ 是吹哨子會叫來的馬。", o.ToArray()); HUD.back = () => StableMenu(n);
    }
    void HorseMenu(Npc n, Steed k)
    {
        var o = new List<(string, Action)>(); Action me = () => HorseMenu(n, k); int price = k.Value / 2;
        if (k.state == Steed.Home) o.Add(("牽出來騎", () => { Saddle(k); HUD.Close(); })); if (k.state == Steed.Home) o.Add(("給夥伴騎", () => RiderPick(n, k))); if (Holder(k) != null) o.Add(($"從{Holder(k).name}那裡牽回來", () => { TakeSteed(Holder(k)); me(); })); if (k.Adult && k.id != marked && Holder(k) == null) o.Add(("吹哨子時叫牠", () => { marked = k.id; HUD.Toast($"以後吹哨子會叫「{k.Name}」"); me(); }));
        if (k.Adult && k.sack < Steed.Spaces.Length) o.Add(($"加大置物空間：{k.Space} 件變 {Steed.Spaces[k.sack]} 件　{k.SackCost} 大洋", () => Pay(k.SackCost, () => { k.sack++; HUD.Toast($"「{k.Name}」現在能馱 {k.Space} 件東西"); }, me)));
        if (k.state == Steed.Home || k.state == Steed.Foal) o.Add(($"賣掉　得 {price} 大洋", () => { HUD.Menu("賣馬", $"把{k.Title}賣掉，換 {price} 大洋？", ("賣掉", () => { SellSteed(k); MyHorses(n); }), ("返回", me)); HUD.back = me; }));
        o.Add(("返回", () => MyHorses(n))); HUD.Menu(k.Title, $"{Steed.Note[k.breed]}{(k.Divine ? "\n神駒：跑得比汽車快，挨得住幾十發子彈" : "")}\n{k.Stats}\n{StateText(k)}", o.ToArray()); HUD.back = () => MyHorses(n);
    }
    public void Saddle(Steed k) { var p = Player.I; if (p.horse) p.Dismount(false); if (!k.obj) Bring(k, p.transform.position + p.transform.right * 2); k.state = Steed.Out; marked = k.id; p.Ride(k.obj); }
    public void SellSteed(Steed k) { if (!steeds.Contains(k)) return; PutAway(k); steeds.Remove(k); money += k.Value / 2 + k.cash; k.cash = 0; if (marked == k.id) marked = steeds.FirstOrDefault(x => x.Adult)?.id ?? 0; Sfx.Play("coin", Player.I.transform.position); }

    void MateMenu(Npc n, Steed mare = null)
    {
        var s = n.site; int i = Ix(s); var o = new List<(string, Action)>(); Action back = () => { if (mare == null) StableMenu(n); else MateMenu(n); };
        foreach (var x in steeds.Where(x => x.home == i && x.state == Steed.Home && x.male == (mare != null))) { var k = x; o.Add(($"{k.Title}\n{k.Stats}", () => { if (mare == null) { MateMenu(n, k); return; } string no = Pair(mare, k, s); if (no != null) { HUD.Toast(no); MateMenu(n); } else StableMenu(n); })); }
        o.Add(("返回", back)); HUD.Menu("配種", (o.Count == 1 ? mare == null ? "這裡沒有空閒的母馬。" : "這裡沒有空閒的公馬。" : mare == null ? "先選母馬。" : $"替「{mare.Name}」選公馬。") + $"\n每次 {BreedFee} 大洋。配種半天、懷胎一天半，小馬兩天長大。", o.ToArray()); HUD.back = back;
    }
    /// <summary>配種；成功回傳 null，否則回傳原因。</summary>
    public string Pair(Steed mare, Steed sire, Site s)
    {
        int i = Ix(s); if (mare.male || !sire.male || mare.home != i || sire.home != i || mare.state != Steed.Home || sire.state != Steed.Home) return "這兩匹馬現在不能配種"; if (!Vacant(s, Mate)) return "配種房滿了"; if (Rooms(s)[Nursery] == 0) return "還沒有產駒房，小馬沒地方出生"; if (money < BreedFee) return "大洋不夠";
        money -= BreedFee; var f = Steed.Child(mare, sire); f.id = nextSteed++; steeds.Add(f); mare.state = sire.state = Steed.Mating; mare.until = sire.until = Clock + MateDays; HUD.Toast($"「{mare.Name}」和「{sire.Name}」進了配種房"); return null;
    }
    /// <summary>騎著漂亮的馬，自己的領地民心每天多漲一點。</summary>
    int Splendour { get { var k = ById(marked); return k == null || k.state != Steed.Out ? 0 : k.bty >= 88 ? 3 : k.bty >= 74 ? 2 : k.bty >= 60 ? 1 : 0; } }

    // ------------------------------------------------------------ 存檔
    int[] RoomState() => rooms.Where(r => r.Value.Any(x => x > 0)).SelectMany(r => new[] { r.Key, r.Value[0], r.Value[1], r.Value[2] }).ToArray();
    void LoadSteeds(SaveData d)
    {
        steeds.Clear(); rooms.Clear(); forSale.Clear(); feral.Clear(); callAt = -1; nextSteed = 1; marked = d.marked; feralT = 70;
        if (d.rooms != null) for (int i = 0; i + 3 < d.rooms.Length; i += 4) if (d.rooms[i] >= 0 && d.rooms[i] < World.Sites.Count) rooms[d.rooms[i]] = new[] { d.rooms[i + 1], d.rooms[i + 2], d.rooms[i + 3] };
        if (d.steeds != null) for (int i = 0; i + Steed.Len <= d.steeds.Length; i += Steed.Len) { var k = Steed.Read(d.steeds, i); if (k.home < 0 || k.home >= World.Sites.Count) continue; steeds.Add(k); nextSteed = Mathf.Max(nextSteed, k.id + 1); if (k.state == Steed.Out && k.id != marked && k.id != d.rode) k.state = Steed.Home; }
        if (d.steedCash != null)
            for (int i = 0; i + 1 < d.steedCash.Length; i += 2)
            {
                var horse = ById(d.steedCash[i]);
                if (horse != null) horse.cash = Mathf.Max(0, d.steedCash[i + 1]);
            }
    }
    void LoadMounts(SaveData d)
    {
        var p = Player.I; Vector3 Side(float x) { World.OnNav(d.pos + new Vector3(x, 0, 2), 8, out var q); return q; } var k = d.rode > 0 ? ById(d.rode) : null; bool plain = d.horse && k == null && !d.lent;
        if (k != null) { k.state = Steed.Out; p.Ride(Bring(k, d.pos)); } else if (d.horse) p.Ride(Horse.Make(d.pos, 0, !d.lent)); if (!plain && (d.ownHorse || d.ver < 2)) Horse.Make(Side(4), -40, true); var m = ById(marked); if (m != null && m != k && m.state == Steed.Out) Bring(m, Side(-4));
    }
}
