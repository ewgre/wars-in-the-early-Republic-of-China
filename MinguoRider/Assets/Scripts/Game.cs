using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>核心規則：敵我關係、據點攻防、部隊、對話、任務、存檔。領主與世界經營在 Realm.cs。</summary>
public partial class Game : MonoBehaviour
{
    public static Game I;
    static bool[,] war;
    public readonly float[] rel = new float[Factions.N];
    public readonly bool[] defeated = new bool[Factions.N];
    public Fac allegiance = Fac.Player;
    public int money = 120, kills, day = 1;
    public bool truce, over;
    public readonly List<Npc> party = new List<Npc>();
    public int Owned => World.Sites.Count(s => s.Capturable && s.owner == Fac.Player);

    public enum Quest { None, Letter, Bandits, Truck, Raid, Campaign, Caravan, Hunt, Hostage, Scout, Supply, Race, Duel, Waves, Stray, Stand, Train }
    public Quest quest; public Vector3 questPos; public int questCount, questReward; public string questText = ""; Fac questFac; Vehicle questTruck; Site questSite;
    public int step;
    readonly List<Npc> raiders = new List<Npc>();
    float tick, trafficTimer, lastHour, downT = -1; Actor captor;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        Actor.All.Clear(); Horse.All.Clear(); Vehicle.All.Clear(); Vehicle.ClearRoutes(); Pickup.All.Clear();
        new GameObject("Game").AddComponent<Game>();
    }

    void Awake()
    {
        I = this;
        
        QualitySettings.vSyncCount = 1; QualitySettings.pixelLightCount = 4; if (Web.On) gameObject.AddComponent<Pad>();
        war = new bool[Factions.N, Factions.N];
        rel[(int)Fac.Japan] = -60; rel[(int)Fac.Bandit] = -50;
        UnityEngine.AI.NavMesh.pathfindingIterationsPerFrame = Web.Pick(700, 300, 160);      // 地圖大，額度太少時幾十個人會排隊等路線、站著不動
        Opt.Load(); Art.Init(); Sfx.Init();
        gameObject.AddComponent<World>().Build();
        gameObject.AddComponent<HUD>();
        var home = SiteOf("青石村"); Player.Make(home.Pos + new Vector3(7, 0, -12));
        RollPrices(); InitNations(); InitClans(); Titles(); InitHeroes(); Load(home, true); StreamTick();
        Horse.Make(home.Pos + new Vector3(11, 0, -10), -40, true).hp = 220;
        lastHour = World.Hour;
        if (Web.Args.Contains("-autotest")) gameObject.AddComponent<AutoTest>();
#if !UNITY_WEBGL && !UNITY_ANDROID
        if (Web.Args.Contains("-film")) gameObject.AddComponent<Film>();
#endif
        pristine = JsonUtility.ToJson(Snapshot()); if (!AutoTest.Running) { Title(); Coop.Invited(); } Web.Ready();
    }

    public static bool[,] WarTable => war;
    // SetWar 在 Saga.cs：主子開戰，部屬跟著開戰
    public static void SetWarPublic(Fac a, Fac b) => SetWar(a, b, true);
    public static Site SiteOf(string n) => World.Sites.First(s => s.name == n);

    // ------------------------------------------------------------ 敵我
    /// <summary>巡警屬於所在地的統治者。</summary>
    static Fac Side(Actor a) => a is Npc n && n.fac == Fac.Police && n.homeSite != null ? n.homeSite.owner : a.fac;

    public static bool Hostile(Actor a, Actor b)
    {
        if (a == b || a.dead || b.dead || a is Npc { spared: true } || b is Npc { spared: true }) return false; if (Coop.Guest) { int s = a is Npc p ? p.netSide : 2, t = b is Npc q ? q.netSide : 2; return s + t == 3; }      // 在朋友的世界：敵我由房主決定
        if (a is Npc ca && (ca.captive > 0 || ca.duel && !(b is Player)) || b is Npc cb && (cb.captive > 0 || cb.duel && !(a is Player))) return false; if (a is Npc da && da.duel || b is Npc db && db.duel) return true;
        if(a.fac==Fac.Player && b.fac==Fac.Player)return Coop.Rival(a,b);
        if (a is Npc { ocean: > 0 } || b is Npc { ocean: > 0 }) return OceanEnemy(a,b);
        if (a is Npc ga && b is Npc gb && ga.clan >= 0 && gb.clan >= 0) return ga.clan != gb.clan;      // 川軍各部互打
        bool na = a is Npc xa && xa.neutral, nb = b is Npc xb && xb.neutral;     // 商隊只有土匪與日軍會打
        if (na || nb) { var e = na ? b : a; return e.fac == Fac.Bandit || e.fac == Fac.Japan; }
        if (a.fac == Fac.Player || b.fac == Fac.Player)
        {
            if (a.fac == b.fac) return false;
            var o = (a.fac == Fac.Player ? b : a) as Npc; bool isPl = a is Player || b is Player; if (o && o.battle != null && o.battle.foe != null && o.battle.side < 0 && o.fac == o.battle.b && !o.angry && I.allegiance != Fac.Japan) return false;      // 還沒選邊：抗日的人不會打路過的你
            if (!o) return false;
            if (o.ally) return false;
            if (o.questTarget || o.angry) return true;
            if (o.fac == Fac.Police) return o.homeSite != null && I.Juris == o.homeSite.owner && I.Stars > 0 && (isPl || o.target != null || I.Down);
            if (o.fac == Fac.Civil) return false;
            return I.rel[(int)o.fac] <= -20;
        }
        if (a.fac == Fac.Police && b.fac == Fac.Civil || a.fac == Fac.Civil && b.fac == Fac.Police) return false;      // 租界的巡警也不打百姓
        return AtWar(Side(a), Side(b));
    }

    public static bool AtWar(Fac a, Fac b)
    {
        if (a == b) return false;
        if (a == Fac.Player || b == Fac.Player) return I.rel[(int)(a == Fac.Player ? b : a)] <= -20;
        return war[(int)a, (int)b];
    }

    public void AddRel(Fac f, float v)
    {
        if (f == Fac.Japan && v > 0 && !aiding) return; float r = rel[(int)f]; rel[(int)f] = Mathf.Clamp(r + v, -100, 100);      // 日軍的好感只能靠戰場上幫忙
        if (f == Fac.Japan && r > -20 && rel[(int)f] <= -20) JapanGone();
    }

    bool LocalCrime(Npc n)
    {
        if (n.fac >= Fac.Civil || n.fac == Fac.Player || n.battle != null || declared[(int)n.fac] || AtWar(Fac.Player, n.fac)) return false;
        var site = Local;
        return site != null && site.kind == SiteKind.Town && site.owner == n.fac && Flat(site.Pos, Player.I.transform.position) < site.r;
    }

    public void OnPlayerSideHit(Npc n, bool byPlayer, bool lethal)
    {
        if (byPlayer) Player.I.Unsafe(); if(n.ocean>0){if(byPlayer)n.angry=true;return;} if (n.duel) return; if (n.battle != null && n.fac != Fac.Player && lethal && n.battle.side >= 0) n.battle.kills++;
        if (Vehicle.bumping || !byPlayer || n.battle != null && n.angry) return;      // 開車撞到人不算犯案，也不結仇
        if (n.legend && !n.angry) { n.angry = true; HUD.Toast($"此人深藏不露！「{n.title}」出手了！"); Sfx.Play("gong", n.transform.position); }
        if (n.clan >= 0 && feud != null && feud.side >= 0) { if (lethal) feud.kills++; return; } if (n.questTarget && quest == Quest.Train) return;      // 川軍內鬥、劫車的對手不另外結仇
        if (n.legend) return; // 比試傳奇高手不視為傷害路人
        if (n.fac == Fac.Civil) Crime(lethal ? 90 : 45, lethal ? "殺人" : "傷害百姓");
        else if (n.fac == Fac.Police) Crime(lethal ? 120 : 70, "襲警");
        else if (n.fac != Fac.Player && rel[(int)n.fac] > -20)
        {
            if (LocalCrime(n))
            {
                Crime(lethal ? 120 : 70, "襲擊守軍"); n.angry = true; return;
            }
            AddRel(n.fac, -12); n.angry = true;      // 自己部隊的人不會走到這裡，見 Npc.Damage
            foreach (var a in Actor.All) if (a is Npc m && m.fac == n.fac && Vector3.Distance(m.transform.position, n.transform.position) < 40) m.angry = true;
            HUD.Toast($"{Factions.Name[(int)n.fac]}視你為敵！");
        }
    }

    /// <summary>死者掉的武器：偶爾是精良貨；捷克式機槍多半打壞了，很少撿得到完好的。</summary>
    public static Weapon LootOf(Npc n) => n.legend ? n.w : n.w.flame ? Weapon.All[24] : n.w.Heavy ? Random.value < .06f ? n.w : n.w.Id == Weapon.Mg ? Weapon.Rifle : Weapon.All[24] : Random.value < .1f && n.w.Id < 4 ? Weapon.All[n.w.kind + 4] : n.w;
    /// <summary>捷克式機槍只有超大城或首府有貨，而且只賣給自己人或交情夠深的人。</summary>
    public bool SellsMg(Site s) => (s.Size == 2 || Seat(s.home) == s) && (s.owner == Fac.Player || allegiance == s.owner || rel[(int)s.owner] >= 40);

    static int Haul(Npc n) => Boss(n) ? 5000 : n.legend ? 300 : Random.Range(3, 14);
    public void OnKill(Npc n, Actor from)
    {
        if(n.ocean>0) IslandFallen(n);
        Shock(n); if (n.pal) Coop.Fallen(n); if (from is Npc fk && !fk.pal && fk.unit != null && fk.fac == Fac.Player && n.fac != Fac.Civil) Merit(fk); SpillHaul(n); party.Remove(n); if (n.post != null) { n.post.stash.Remove(n.unit); HUD.Toast($"{n.post.name}的一名守軍陣亡"); }
        if (n.lead != null && (n.ward != null || n.lead.roam)) n.lead.squad.Remove(n.unit); if (n.hero != null) { HUD.Toast($"{n.hero.name}被打暈了，身上的裝備都還在。按 {Keys.Name(KeyCode.I)} 打開「召回」可以叫回來"); Scatter(n.hero); }
        if (raiders.Remove(n) && quest == Quest.Raid) { questText = $"擊退掃蕩隊：剩 {raiders.Count} 人"; if (raiders.Count == 0) QuestDone(); }
        if (from != null && from.fac == Fac.Player && !LocalCrime(n)) Rouse(n); LordDown(n, from); if (from != null && from.fac == Fac.Player && n.fac != Fac.Player) { if (from is Npc fs && fs.pal) Coop.MenKill(fs, XpOf(n)); else KillXp(n, from); }
        if (n.unit != null) Lost(n); var lg = legends.Find(l => l.npc == n); if (lg != null) lg.dead = true; if (n.outlaw >= 0) ChiefFell(n, from);
        if (from == null || from.fac != Fac.Player)      // 別人打仗留下的東西，玩家也可以撿
        {
            if (n.w != null && !n.legend && n.fac < Fac.Civil && n.fac != Fac.Player) { if (Random.value < .4f) Spoil(Pickup.Drop(LootOf(n), n.transform.position)); if (Random.value < .12f) Spoil(Pickup.DropGear(n.transform.position + Vector3.right * .8f, n.fac)); }
            return;
        }
        // 掉落：持械者必掉；路人有機率掉東西
        if (n.fac != Fac.Player && n.hero == null)
        {
            bool sp = n.fac < Fac.Civil; void Fell(Pickup k) { if (sp) Spoil(k); }
            if (n.w != null && n.hero == null) Fell(Pickup.Drop(LootOf(n), n.transform.position));
            if (n.w != null && Random.value < .2f) Fell(Pickup.DropGear(n.transform.position + Vector3.right * .8f, n.fac));
            if (n.w == null && Random.value < .3f) Pickup.Drop(Weapon.All[Random.value < .12f ? Random.Range(4, 8) : Random.Range(0, 4)], n.transform.position);
        }
        if (n.legend) HUD.Toast($"你擊敗了傳奇高手「{n.title}」！");
        if (from is Player)
        {
            kills++; int loot = Haul(n); money += loot;
            HUD.Toast($"搜得 {loot} 塊大洋");
        }
        else if (n.fac != Fac.Player && from is Npc pal && pal.netBack != null) Coop.Reward(pal, XpOf(n), Haul(n));
        if (n.fac >= Fac.Civil || n.fac == Fac.Player) return;
        if (n.clan >= 0 && feud != null && feud.side >= 0 || n.questTarget && quest == Quest.Train) return; Bounty(n); HelpJapan(n); if (n.battle != null) return;
        if (LocalCrime(n)) return;
        if (!Vehicle.bumping) AddRel(n.fac, -3);
        for (var f = Fac.Zhi; f <= Fac.Red; f++) if (war[(int)f, (int)n.fac]) AddRel(f, rel[(int)f] <= -20 ? 0 : 1.2f);
        if (n.fac == Fac.Bandit && quest == Quest.Bandits) { questCount--; questText = $"剿匪：還差 {questCount} 人"; if (questCount <= 0) QuestDone(); }
    }

    public static void Noise(Vector3 p, float r = 38)
    {
        foreach (var h in I.feral) if (h && Vector3.Distance(p, h.transform.position) < r * 1.6f) h.Scare();
        foreach (var a in Actor.All) if (a is Npc n && n.fac == Fac.Civil && !n.legend && !n.dead && Vector3.Distance(p, n.transform.position) < r) n.Flee(p);
    }

    // ------------------------------------------------------------ 人口
    /// <summary>日軍的機槍只留在自己的領地；登陸掃蕩、在外行軍的部隊改拿三八式步槍。</summary>
    public static Weapon ArmsFor(Fac f, Vector3 p, bool cav)
    {
        var k = Trait.Of(f); var w = cav ? k.PickMounted() : k.Pick(); if (f != Fac.Japan || !w.Heavy) return w;
        var at = World.Sites.Where(s => s.Capturable).OrderBy(s => Flat(s.Pos, p)).First(); return at.owner == Fac.Japan && Flat(at.Pos, p) < at.r + 60 ? w : Weapon.All[24];
    }

    public Npc Soldier(Fac f, Vector3 p, Site s, bool cavalry = false, Weapon arm = null)
    {
        var k = Trait.Of(f); bool cav = cavalry || Random.value < k.cav;
        var n = Npc.Make(Factions.Model[(int)f], f, p, arm ?? ArmsFor(f, p, cav), cav); var (bh, bd) = Trait.Base(cav ? 1 : 0); k.Apply(n, bh, bd);
        n.dmgMul *= FrontFactor(f,p);
        if (arm == null && f == Fac.Japan && !cav && Random.value < .05f) { n.Arm(Weapon.All[Weapon.Flamer]); n.FuelTank(); }
        if (s != null && Mine(s)) { Toughen(n, s); Corps(n); }
        n.site = s; if (s != null) { s.garrison.Add(n); s.npcs.Add(n); n.wander = Mathf.Min(24, s.r * .6f); }
        return n;
    }

    Npc Special(string model, Fac f, Site s, Vector3 p, Role r, string title)
    {
        var n = Npc.Make(model, f, p, f == Fac.Civil ? null : Weapon.Pistol);
        n.role = r; n.title = title; n.site = s; n.wander = 0; n.maxHp = n.hp = 160; if (f == Fac.Police) n.homeSite = s; if (r == Role.Officer) n.Become(title); s.npcs.Add(n); return n;
    }

    /// <summary>這個地方招得到哪一派的兵：玩家的領地沿用原本那一派。</summary>
    public static Fac LocalTroops(Site s) => Factions.Military(s.owner) ? s.owner : s.owner == Fac.Player && Factions.Military(s.home) && (s.home != Fac.Japan || I.JapanFriend) ? s.home : Fac.Player;

    /// <summary>自己領地的代理領主：招當地派系的兵、管理領地。</summary>
    void StewardTalk(Npc n, List<(string, Action)> o, ref string text, Action<string, int, Action> Buy)
    {
        var s = n.site; var f = LocalTroops(s); var k = Trait.Of(f); string name = Factions.Name[(int)f];
        text = $"「大人不在的時候，{s.name}由我代管。要調兵還是查帳，儘管吩咐。」\n可招兵種：{name}（{k.note}）\n民心 {s.loyalty:0}　守軍 {s.garrison.Count(x => x && !x.dead)}　隊伍：{OwnMen}/{PartyMax}";
        if (OwnMen < PartyMax)
        {
            int c1 = Mathf.RoundToInt(30 * k.cost), c2 = Mathf.RoundToInt(55 * k.cost); Buy($"招募{name}步兵", c1, () => Recruit(f)); Ten(Buy, $"招募{name}步兵", c1, () => Recruit(f)); Buy($"招募{name}騎兵", c2, () => Recruit(f, 1)); Ten(Buy, $"招募{name}騎兵", c2, () => Recruit(f, 1));
            if (Factions.Warlord(f) && s.kind == SiteKind.Town) Buy("招募" + GuardName(f), 160, () => Recruit(f, 2));
        }
        o.Add(($"防禦工事（守軍 {s.garrison.Count(x => x && !x.dead)}）", () => WorksAt(s))); o.Add(("管理領地", LordMenu));
    }

    void EnsureOfficer(Site s)
    {
        if (!s.Capturable || !Factions.Military(s.owner) && s.owner != Fac.Player ) return;
        if (Actor.All.Any(a => a is Npc n && !n.dead && n.role == Role.Officer && n.site == s && n.fac == s.owner)) return;
        if (s.owner == Fac.Player) { Special(Factions.Model[(int)LocalTroops(s)], Fac.Player, s, s.kind == SiteKind.Town ? World.At(s.c.x + 9, s.c.y + 3) : World.At(s.c.x + 5, s.c.y + 6), Role.Officer, s.name + "代理領主"); return; }
        Special(Factions.Model[(int)s.owner], s.owner, s, s.kind == SiteKind.Town ? World.At(s.c.x + 9, s.c.y + 3) : World.At(s.c.x + 5, s.c.y + 6), Role.Officer, OfficerTitle(s));
    }

    Npc Cop(Site s, Vector3 p, Weapon w, bool cav = false)
    {
        if (w == Weapon.Pistol) w = s.owner == Fac.Japan ? Weapon.All[29] : Random.value < .4f ? Weapon.All[39] : w; var n = Npc.Make("Police", Fac.Police, p, w, cav); n.homeSite = s; n.wander = s.kind == SiteKind.Town ? 28 : 18; s.npcs.Add(n); return n;
    }

    Npc GuardRider(Fac f, Vector3 p)
    {
        var n = Npc.Make(Factions.Model[(int)f], f, p, Random.value < .7f ? Weapon.Pistol : Weapon.Dadao, true, "HorseWhite");
        Trait.Of(f).Apply(n, 170, 1.25f); return n;
    }

    /// <summary>kind：0 步兵 1 騎兵 2 傘騎衛隊 3 村莊精兵</summary>
    public Npc Recruit(Fac f, int kind = 0)
    {
        var p = Player.I.transform.position + new Vector3(Random.Range(-4f, 4f), 0, Random.Range(-4f, 4f));
        var n = kind == 2 ? GuardRider(f, p) : Soldier(f, p, null, kind == 1, Weapon.Rifle);
        if (kind == 3) { Trait.Of(f).Apply(n, 175, 1.3f); }
        n.elite = kind >= 2; n.origin = f; n.kind = kind; n.unit = new[] { (int)f, kind, 0, 0, n.w.Id, n.Mounted ? 1 : 0 }; n.unit[4] = Trait.ArmOf((int)f, kind, 0, n.Mounted); n.Arm(Weapon.All[n.unit[4]]); if (Coop.Serving) { n.JumpTo(Coop.ServeAt + new Vector3(Random.Range(-4f, 4f), 0, Random.Range(-4f, 4f))); Coop.Take(n); } else Enlist(n); return n;
    }

    void Enlist(Npc n)
    {
        n.fac = Fac.Player; n.site = null; n.follower = true; n.role = Role.None; n.angry = false; n.target = null;
        n.dmgMul *= gear; Corps(n); party.Add(n); n.Band();
    }

    // ------------------------------------------------------------ 據點攻防
    internal bool CanOccupyTown(Site s)
    {
        // 正式攻城由戰役結算。其他戰鬥進行時，不能繞過關門與守軍判定。
        if (battle != null && (battle.site == s || battle.live || battle.side >= 0)) return false;
        if (Mine(s) || s.filling || s.garrison.Any(n => n && !n.dead && n.fac == s.owner)) return false;
        return s.owner == Fac.Bandit || declared[(int)s.owner] ||
            (allegiance != Fac.Player && AtWar(allegiance, s.owner));
    }

    void SiteTick(Site s, float dt)
    {
        if (!s.live || !s.Capturable) return;
        var count = new int[Factions.N]; bool alarm = false; int cops = 0, atk = 0, def = 0;
        foreach (var a in Actor.All)
        {
            if (a.dead) continue;
            float d = Vector3.Distance(a.transform.position, s.Pos);
            if (a is Npc c && c.fac == Fac.Police && c.homeSite == s && !c.squad && c.role == Role.None) cops++;
            if (a.fac >= Fac.Civil) continue; if (d < CoreR) { if (a.fac == s.owner) def++; else if (a.fac == Fac.Player || a is Npc y && y.ally) atk++; }
            if (d < 48 && AtWar(a.fac, s.owner)) alarm = true;
            if (d < 26) count[(int)a.fac]++;
        }
        Greet(s); Defend(s, atk, def, dt); Fac top = s.owner; int best = 0;
        for (var f = Fac.Player; f <= Fac.Bandit; f++) if (AtWar(f, s.owner) && count[(int)f] > best) { best = count[(int)f]; top = f; }
        if (top == Fac.Player && s.kind == SiteKind.Town && !CanOccupyTown(s))
        {
            if (s.capturer == Fac.Player) s.progress = 0;
            best = 0;
        }
        if (best > 0 && count[(int)s.owner] == 0)
        {
            if (s.capturer != top) { s.capturer = top; s.progress = 0; }
            s.progress += dt / 14;
            if (s.progress >= 1) { if (MayTake(s, top)) Capture(s, top); else s.progress = .95f; }
        }
        else s.progress = Mathf.Max(0, s.progress - dt / 10);
        s.nextSpawn -= dt;
        Alert(s, alarm); if (alarm || s.nextSpawn > 0) return;
        s.nextSpawn = 24;
        if (s.garrison.Count < (Mine(s) ? 10 + s.def[Barrack] * 9 : 9 + (s.Size == 2 ? 8 : 0))) Soldier(s.owner, World.At(s.c.x + Random.Range(-14f, 14f), s.c.y + Random.Range(-14f, 14f)), s);
        if (s.owner != Fac.Bandit && cops < (s.kind == SiteKind.Town ? 4 + s.Size * 2 : 2)) Cop(s, World.At(s.c.x + Random.Range(-14f, 14f), s.c.y + Random.Range(-14f, 14f)), Weapon.Pistol);
        EnsureOfficer(s);
    }

    public void Capture(Site s, Fac f)
    {
        if (allegiance != Fac.Player && !granting && (f == Fac.Player || f == allegiance && battle != null && battle.site == s && battle.side == 0)) { Grant(s); return; }
        bool was = Mine(s); s.calm = f == Fac.Player || granting ? CalmTime : 0; var old = s.owner; if (old != f) TemperOf(f, old); s.inside = s.ban = 0; s.drinks = 0; s.fief = false; s.owner = f; s.hold = Random.Range(240, 480); if (f != Fac.Player && old != Fac.Player) fallCd = 150; if (f == Fac.Player) declared[(int)old] = true; s.clan = -1; if (f == Fac.Chuan) AssignClan(s); foreach (var v in World.Sites) if (v.parent == s) { v.owner = f; v.clan = s.clan; }
        void Say(string x) { if (f == Fac.Player || old == Fac.Player || s.live) HUD.Toast(x); else HUD.News(x); } s.progress = 0; s.nextSpawn = 8; s.loyalty = 50; s.tax = 1; World.SetFlag(s); if (s.live || f == Fac.Player) Sfx.Play("gong", Player.I.transform.position, .8f);
        if (f != Fac.Player && !s.fief) { GuardsLost(s); if (!granting) GovLost(s); } if (!granting && old != f) Wreck(s); s.alert = 0; Unfortify(s); s.fight = s.seize = 0; s.seized = false; foreach (var n in s.garrison) n.site = null;
        s.garrison.Clear();
        foreach (var a in Actor.All.ToArray())
        {
            if (!(a is Npc n) || n.dead) continue;
            if (n.role == Role.Officer && n.site == s) { Destroy(n.gameObject); continue; }
            if (n.fac == f && n.squad && n.army == null && !n.follower && Vector3.Distance(n.transform.position, s.Pos) < 45) { n.site = s; n.squad = false; n.home = s.Pos; n.wander = 18; n.march = null; s.garrison.Add(n); s.npcs.Add(n); }
        }
        s.pal = battle != null && battle.site == s && Backed(battle) == f; Say($"{Factions.Name[(int)f]}佔領了{s.name}！"); if (was && f != Fac.Player && !granting) Fallen(s, f);
        string before = Rank;
        if (!s.live) s.troops = f == Fac.Player ? 8 : 5; else if (f != Fac.Player) for (int i = 0; i < 3; i++) Soldier(f, s.Pos + new Vector3(Random.Range(-6f, 6f), 0, Random.Range(-6f, 6f)), s);
        if (f == Fac.Player)
        {
            money += 150; HUD.Toast("繳獲軍餉 150 塊大洋");
            if (s.live) for (int i = 0; i < 6; i++) Soldier(Fac.Player, s.Pos + new Vector3(Random.Range(-6f, 6f), 0, Random.Range(-6f, 6f)), s);
            if (s.live) { EnsureOfficer(s); HUD.Toast($"{s.name}派駐了代理領主，可以找他招募{Factions.Name[(int)LocalTroops(s)]}士兵"); }
            if (old == Fac.Japan) for (var k = Fac.Zhi; k <= Fac.Red; k++) AddRel(k, 15);
        }
        if (Factions.Military(old) && !defeated[(int)old] && Holds(old) == 0) Fell(old, f == Fac.Player);
        else if (f == Fac.Player && before != Rank) HUD.Toast($"你的地位提升為「{Rank}」（按 L 管理領地）");
        if (f == Fac.Player && s.Capturable) FirstCity(); CheckUnified();
    }

    /// <summary>一派沒有城了就算覆滅；剩下的村莊歸附近的城。</summary>
    void Fell(Fac old, bool mine)
    {
        defeated[(int)old] = true; Hamlets(); HUD.Toast($"號外：{Factions.Name[(int)old]}覆滅！");
        if (mine)
        {
            if (Factions.Warlord(old)) beatWarlord = true;
            money += 400; int k = 0; while (k < 5 && OwnMen < PartyMax && old != Fac.Japan) { Recruit(old); k++; }
            HUD.Menu($"打倒{Factions.Name[(int)old]}", $"你接收了他們的軍火庫與 400 塊大洋，{k} 名殘部改投你的麾下。\n\n如今人們稱你為——{Rank}", ("繼續征戰", null));
        }
    }

    List<Npc> March(Fac f, Vector3 a, Vector3 b, int n)
    {
        var l = new List<Npc>();
        for (int i = 0; i < n; i++)
        {
            var s = Soldier(f, a + new Vector3(i % 4 * 2 - 3, 0, i / 4 * 2), null, i == 0);
            s.squad = true; s.march = b + new Vector3(Random.Range(-5f, 5f), 0, Random.Range(-5f, 5f)); l.Add(s);
        }
        return l;
    }

    // ------------------------------------------------------------ 對話
    public void Talk(Npc n)
    {
        if (Coop.Guest && n.role != Role.Merchant) { Coop.Talk(n); return; }      // 在朋友的世界：由房主那邊回話
        var o = new List<(string, Action)>(); var s = n.site; var p = Player.I;
        void Buy(string t, int c, Action a) => o.Add(($"{t}　{c} 大洋", () => { if (money < c) { HUD.Toast("大洋不夠"); Talk(n); return; } money -= c; Sfx.Play("coin", p.transform.position); a(); Talk(n); }));
        string text = "";
        switch (n.role)
        {
            case Role.Merchant:
                text = $"「兵荒馬亂的，貨是越來越難進了。客官要點什麼？」\n大洋 {money}"; MerchantTalk(n, o, Buy); o.Add(("爆破器材", () => BombShop(n)));
                break;
            case Role.Dealer: DealerMenu(n); return;
            case Role.Porter: PorterMenu(n); return;
            case Role.Stable:
                StableMenu(n); return;
            case Role.Chief:
                text = (Stars == 0 ? "「最近縣城不太平，你最好安分點。」" : "「你的案底我都看到了……不過，事情總是可以商量的。」") + "\n本地法令：" + LawText(Juris);
                if (Stars > 0) Buy("繳罰款銷案", Stars * 40, ClearHeat);
                break;
            case Role.Keeper: KeeperTalk(n, o, ref text, Buy); VaultOption(n, o); break;
            case Role.Hero: HeroTalk(n); return;
            case Role.Elder:
                var lf = LocalTroops(s); string ln = lf == Fac.Player ? "" : Factions.Name[(int)lf];
                text = $"「壯士，村裡的年輕人都願意跟你走，只求保一方平安。」\n本村可招精兵：{s.recruits} 人　隊伍：{OwnMen}/{PartyMax}"; if (Regard(s) >= 10) text = $"「您是咱們村的恩人，有什麼用得著的儘管說。」\n本村可招精兵：{s.recruits} 人　隊伍：{OwnMen}/{PartyMax}";
                if (lf == Fac.Japan && !JapanFriend) text += $"\n日軍只跟著信得過的人：好感要到 {FriendRel}（目前 {rel[(int)lf]:0}）"; else if (Regard(s) <= -10) { text += "\n村民還記得你做過的事，沒有人願意跟你走。"; Buy("向村民賠禮", 80, () => Atone(s)); } else if (s.recruits > 0 && OwnMen < PartyMax) Buy($"招募{ln}精兵", Mathf.RoundToInt(40 * Trait.Of(lf).cost), () => { s.recruits--; Recruit(lf, 3); });
                if (Factions.Warlord(lf) && OwnMen < PartyMax) { if (s.owner == Fac.Player || rel[(int)s.owner] >= 15) Buy("招募" + GuardName(lf), 160, () => Recruit(lf, 2)); else o.Add((GuardName(lf) + "（關係需達 15）", () => Talk(n))); }
                if (OwnMen < PartyMax) { Buy("招募鄉勇", 18, () => Recruit(Fac.Player)); Ten(Buy, "招募鄉勇", 18, () => Recruit(Fac.Player)); }
                o.Add(("留下或領回守軍", HUD.OpenParty)); KnotOption(n, o); AddQuests(n, o); VaultOption(n, o); break;
            case Role.Officer: if (n.fac == Fac.Player) StewardTalk(n, o, ref text, Buy); else OfficerTalk(n, o, ref text, Buy); VaultOption(n, o); break;
        }
        o.Add(("告辭", null)); o = o.OrderBy(q => Sort(q.Item1)).ToList();
        HUD.Menu(n.title, text, o.ToArray()); HUD.Group(o.Select(q => Sort(q.Item1)).ToArray());
        if (step == 1 && n.role == Role.Elder) step = 2;
    }

    /// <summary>選項分三類：0 賺錢、1 花錢、2 其他。</summary>
    public static int Sort(string t)
    {
        if (t.StartsWith("任務") || t.StartsWith("更多差事") || t.StartsWith("入伍當兵") || t.StartsWith("隨軍出征") || t.StartsWith("加入商隊") || t.StartsWith("參加")) return 0;
        return t.StartsWith("買賣") || t.StartsWith("爆破器材") || t.EndsWith(" 大洋") ? 1 : 2;
    }

    void OfficerTalk(Npc n, List<(string, Action)> o, ref string text, Action<string, int, Action> Buy)
    {
        var f = n.fac; float r = rel[(int)f]; string name = Factions.Name[(int)f]; bool mine = allegiance == f;
        text = Factions.Of(f).motto;
        if (mine) text += $"\n你的軍階：{GradeName}　日餉 {SoldierPay}　軍功 {service}";
        text += $"\n關係：{r:0}　隊伍：{OwnMen}/{PartyMax}";
        if (Stars > 0) Buy("繳罰款銷案", Stars * 40, ClearHeat);
        if (f == Fac.Japan && !JapanFriend) text += $"\n好感要到 {FriendRel} 才能招募日軍。用錢和任務都換不到，只能在戰場上幫他們。";
        else if (OwnMen < PartyMax)
        {
            float c = Trait.Of(f).cost; int c1 = Mathf.RoundToInt((mine ? 35 : 50) * c), c2 = Mathf.RoundToInt((mine ? 65 : 90) * c); Buy($"招募{name}步兵", c1, () => Recruit(f)); Ten(Buy, $"招募{name}步兵", c1, () => Recruit(f)); Buy($"招募{name}騎兵", c2, () => Recruit(f, 1)); Ten(Buy, $"招募{name}騎兵", c2, () => Recruit(f, 1));
        }
        if (battle != null && battle.side < 0 && (battle.a == f || battle.b == f)) o.Add(($"參加{battle.name}", () => { TakeSide(battle.a == f ? 0 : 1); SetWaypoint(battle.pos); }));
        SoldierOptions(n, o); if (f == Fac.Japan && mine && !HasTank) Buy("領用一輛戰車", 3000, IssueTank);
        if (n.site.kind == SiteKind.Town) o.Add(("打聽他的來歷", () => RulerTalk(n)));
        if (n.site.fief) o.Add(("管理領地", LordMenu)); SwearOption(f, o, () => Talk(n)); if (mine && !vassal) o.Add(("離開部隊，自立門戶", () => LeaveMenu(() => Talk(n))));
        if (!truce && (f == Fac.Nra || f == Fac.Red))
            o.Add(("提議國共停戰、一致抗日", () =>
            {
                if (rel[(int)Fac.Nra] >= 25 && rel[(int)Fac.Red] >= 25) { truce = true; SetWar(Fac.Nra, Fac.Red, false); money += 200; HUD.Toast("國共停戰！雙方同意一致抗日，贈軍費 200 大洋"); Sfx.Play("gong", Player.I.transform.position); }
                else HUD.Toast($"需要國軍與共軍關係都達 25（目前 {rel[(int)Fac.Nra]:0}／{rel[(int)Fac.Red]:0}）");
            }));
        if (f != Fac.Japan) AddQuests(n, o);
    }

    public void DeclareWar(Fac f)
    {
        if (pact[(int)f]) { EndPact(f, $"你撕毀了和{Factions.Name[(int)f]}的盟約，其他人都看在眼裡"); for (var k = Fac.Zhi; k <= Fac.Red; k++) if (k != f && rel[(int)k] > -10) AddRel(k, -5); } if (allegiance == f) Leave(false); if (f == Fac.Japan) JapanGone();
        rel[(int)f] = Mathf.Min(rel[(int)f], -60); declared[(int)f] = true;
        for (var k = Fac.Zhi; k <= Fac.Red; k++) if (k != f && war[(int)k, (int)f] && rel[(int)k] > -20) AddRel(k, 6);
        HUD.Toast($"你向{Factions.Name[(int)f]}宣戰了！攻下他們所有據點就能取而代之"); Sfx.Play("gong", Player.I.transform.position);
    }

    void Join(Fac f)
    {
        if (allegiance != f && allegiance != Fac.Player) Leave(false); allegiance = f; AddRel(f, 15); if (war[(int)f, (int)Fac.Japan]) JapanGone();
        for (var e = Fac.Zhi; e <= Fac.Bandit; e++) if (war[(int)e, (int)f]) rel[(int)e] = Mathf.Min(rel[(int)e], -30);
        HUD.Toast($"你加入了{Factions.Name[(int)f]}，它的敵人也成了你的敵人");
    }

    // ------------------------------------------------------------ 任務
    void AddQuests(Npc n, List<(string, Action)> o)
    {
        if (quest != Quest.None) { o.Add(("放棄目前任務", () => { EndQuest(); HUD.Toast("任務已放棄"); })); return; }
        TrainOption(n, o); o.Add(("更多差事", () => OddMenu(n))); var l = LetterOffer(n.site); if (l.to >= 0) o.Add((LetterLabel(l), () => Begin(Quest.Letter, n))); o.Add(("任務：剿匪（110 大洋）", () => Begin(Quest.Bandits, n)));
        bool foes = !Factions.Military(n.site.owner) || war[(int)n.site.owner, (int)Fac.Japan]; if (n.role == Role.Officer && !Coop.Serving && !defeated[(int)Fac.Japan] && foes) o.Add(("任務：奪取日軍軍火車（200 大洋）", () => Begin(Quest.Truck, n)));
        if (n.role == Role.Elder && foes && n.site.owner != Fac.Japan) o.Add(("任務：抵抗日軍掃蕩（180 大洋）", () => Begin(Quest.Raid, n)));
    }

    public void Begin(Quest q, Npc n)
    {
        Coop.Taken(); quest = q; questFac = n.fac; questSite = n.site; Sfx.Play("gong", Player.I.transform.position, .5f);
        if (q >= Quest.Hunt) { BeginOdd(q); return; }
        switch (q)
        {
            case Quest.Letter:
                var l = LetterOffer(n.site); if (l.to < 0) { quest = Quest.None; HUD.Toast("眼下沒有信要送"); break; }
                BeginLetter(l); break;
            case Quest.Bandits: questPos = World.Sites.Where(k => k.owner == Fac.Bandit).OrderBy(k => Flat(k.Pos, n.site.Pos)).Select(k => k.Pos).DefaultIfEmpty(n.site.Pos).First(); questReward = 110; questCount = 6; questText = "剿匪：還差 6 人"; break;
            case Quest.Truck:
                var j = World.Sites.Where(k => k.owner == Fac.Japan && k.Capturable).OrderBy(k => Flat(k.Pos, n.site.Pos)).First(); questReward = 200 + Mathf.RoundToInt(Flat(j.Pos, n.site.Pos) / 200) * 20;
                questTruck = Vehicle.Make("Truck", World.At(j.c.x - 9, j.c.y - 9), -45, false); questTruck.cargo = true;
                questPos = questTruck.transform.position; questText = "潛入日軍據點，開走軍火車"; break;
            case Quest.Raid:
                questReward = 180; questPos = n.site.Pos; var c = n.site.c; var a = World.At(c.x + 60, c.y + 40);
                for (int i = 0; i < 40; i++) { float g = Random.value * 6.28f; a = World.At(c.x + Mathf.Cos(g) * 75, c.y + Mathf.Sin(g) * 75); if (World.RiverDist(a.x, a.z) > 16 && World.Shore(a.x, a.z) > 30 && World.OnNav(a, 6, out a)) break; }
                raiders.Clear(); raiders.AddRange(March(Fac.Japan, a, questPos, 7)); foreach (var r in raiders) r.questTarget = true;
                questText = "擊退掃蕩隊：剩 7 人"; HUD.Toast("日軍掃蕩隊正朝村子逼近！"); break;
        }
    }

    public void TruckTaken(Vehicle v) { if (v == questTruck) { questPos = questSite.Pos; questText = "把軍火車開回" + questSite.name; HUD.Toast("得手了！快開回去"); } }

    void QuestDone()
    {
        money += questReward; if (quest == Quest.Campaign) Aid(questFac, 14); else AddRel(questFac, 14);
        if (quest == Quest.Raid) { AddRel(Fac.Nra, 5); AddRel(Fac.Red, 5); questSite.recruits += 4; if (step < 4) step = 4; }
        Coop.PayTask(questReward); HUD.Toast($"任務完成！獲得 {questReward} 塊大洋"); Sfx.Play("coin", Player.I.transform.position);
        EndQuest();
    }

    public void EndQuest()
    {
        quest = Quest.None; questText = "";
        if (questTruck) { questTruck.cargo = false; questTruck = null; }
        foreach (var r in raiders) if (r) r.questTarget = false;
        raiders.Clear(); EndJobs(); EndOdd();
    }

    void QuestTick()
    {
        var p = Player.I.transform.position;
        if (quest == Quest.Letter) { float reach = LetterReach; if (reach > 20) questText = $"{World.Sites[letterTo].name}成了敵營，接頭的人在外圍等你"; if (Flat(Coop.Closest(questPos), questPos) < reach) QuestDone(); }
        if (quest >= Quest.Hunt) { if (!Player.I.dead) OddTick(); return; }
        if (quest != Quest.Truck) return;
        if (!questTruck || questTruck.wreck) { HUD.Toast("軍火車毀了，任務失敗"); EndQuest(); }
        else if (Player.I.car == questTruck && questPos == questSite.Pos && Vector3.Distance(p, questPos) < 24) QuestDone();
    }

    public string StepText()
    {
        switch (step)
        {
            case 0: return "騎上你的馬（靠近按 F）";
            case 1: return "找青石村村長談話";
            case 2: return "招募至少 2 名部下：村莊招精兵，城內招夥伴與普通兵";
            case 3: return "賺錢練兵：入伍、跑商、接任務，並守住一次日軍掃蕩";
            case 4: return "向一派勢力宣戰，清空守軍後站在旗下佔領據點";
            case 5: return "徹底打倒一派軍閥，取而代之";
            case 6: return "消滅其餘各國，統一全境";
            default: return worldLeader ? "你已是世界的領導者" : "按 L 開啟「天下大勢」，成為世界領導者";
        }
    }

    // ------------------------------------------------------------ 主迴圈
    void Update()
    {
        Coop.Tick(Time.deltaTime); if (Coop.Guest) { NavTick(Time.deltaTime); if ((tick -= Time.deltaTime) <= 0) { tick = 1; PacificTick(); } return; }      // 在朋友的世界：世界由房主算
        NavTick(Time.deltaTime); TrainRoll(Time.deltaTime); RingTick(); RampTick(); FlagTick(); RearTick(Time.deltaTime); Trap.Tick(); Bunker.Tick();
        if (downT > 0) DownTick(Time.deltaTime);
        if (Time.time >= catalogueAt) { catalogueAt = Time.time + .4f; ObserveKit(); }
        LootTick(); if (!HUD.Modal && !HUD.Live && !over && !Player.I.dead)
        {
            if (Input.GetKeyDown(KeyCode.N)) ToggleLoot(); if (Input.GetKeyDown(KeyCode.J) && Player.I.alt == null) Whistle(); if (Input.GetKeyDown(KeyCode.K)) CallCar();
            if (Input.GetKeyDown(KeyCode.B)) PlantFlag(); if (Input.GetKeyDown(KeyCode.F2)) Command(7, Follow); if (Input.GetKeyDown(KeyCode.F3)) Command(7, Charge); if (Input.GetKeyDown(KeyCode.F4)) Maneuver(7, 0); if (Input.GetKeyDown(KeyCode.F6)) Command(7, Hold);
            if (Input.GetKeyDown(KeyCode.F5)) Save();
            if (Input.GetKeyDown(KeyCode.F9)) Load();
            if (Input.GetKeyDown(KeyCode.L)) LordMenu();
        }
        awake = Mathf.Min(99, awake + Mathf.Repeat(World.Hour - lastHour, 24)); if (World.Hour < lastHour) NewDay();
        lastHour = World.Hour;
        if ((tick -= Time.deltaTime) > 0) return;
        tick = 1;
        if (InRing && !Coop.Host) { QuestTick(); return; }      // 比武時外面的世界先停著
        StreamTick(); ArmyTick(); RoamTick(); AlarmTick(); TrafficTick(); WildTick(); AssaultTick(); StormTick(); BattleTick(); FellTick(); FeudTick(); TankTick(); SpoilTick(); SteedTick(); AutoTick(); MailTick(); BoatTick(); BrandTick(); MoraleTick(); FlankTick(); VoiceTick(); EchoTick(); AutoSave();
        foreach (var s in World.Sites) SiteTick(s, 1);
        QuestTick(); JobTick(); PoliceTick(); LawTick(); ShipTick(); PacificTick(); FeatTick();
        if (step == 0 && Player.I.horse) step = 1;
        if ((step == 1 || step == 2) && party.Count >= 2) step = 3;
        if ((step == 3 || step == 4) && Lord) step = 5;
        if (step == 5 && beatWarlord) step = 6;
        if (step == 6 && unified) step = 7;
    }

    // ------------------------------------------------------------ 存檔
    [Serializable] class SaveData
    {
        public int[] steedCash, discoveries, feats;
        public int lastDispatch; public int[] pacificState;
        public int[] events, works, bombs; public float[] calm; public int[] ships; public bool shipAgain, autoPension; public bool tank;
        public Vector3 pos; public int money, kills, day, soldiers, step, meds, all, army; public float hp, hour, armor, gear; public float awake = 99;
        public float[] rel, heat, loyalty; public int[] ammo, reserve, owners, tax, weapons, powers; public bool[] heroes, defeated, deals; public int[] cargo, troops; public int service; public bool[] legends, wars, own, declared; public int[] worn, bag, saddle, vault; public int vaultMoney; public bool[] vaultAt; public int[] troopFac, troopKind, recruits, armyN; public Vector3[] armyPos; public int[] letter, skills, units, stash, stashAt, storeItem, storeAt, lostItem, lostAt, cash, heroLv, face, lead, guard, guardUnits, guardN; public bool[] met, heroFree, fief; public bool vassal; public float[] shape; public int rule; public int[] debt; public bool truce, horse, ownHorse, beat, unified, leader; public int slot, ver; public string hero, clan; public float[] boats; public int[] flag; public int[] steeds, rooms, heroSteed; public int rode, marked; public bool lent; [NonSerialized] public bool moved; public int[] mates, stashMates, guardMates, fallen, hurt, hurtMates, hurtBack, kin; public int karma, mood, fates; public int saga, dormant, chiefs; public bool[] roam; public Vector3[] roamAt; public int[] locked; public bool trainDone; public int[] temper, pact, aidDay, mail, auto, inside, joins, genFac, capInfo, lordDay; public string[] genName, capName, lordName; public int[] clans, deeds, gov, plot, govUnits, govMates, rails;
    }
    SaveData Snapshot()
    {
        var p = Player.I;
        var d = new SaveData
        {
            pos = InRing ? ringBack : p.boat ? p.boat.shore : p.transform.position, boats = BoatState(), money = money, kills = kills, day = day, soldiers = party.Count(n => n.hero == null) + rear.Count, works = WorksState(), ships = shipments.SelectMany(k => new[] { Mathf.CeilToInt(k.left), k.value, k.c, k.g, k.n }).ToArray(), shipAgain = shipAgain, autoPension = autoPension, calm = World.Sites.Select(s => s.calm).ToArray(), bombs = p.bombs, tank = HasTank, step = step, meds = p.meds, all = (int)allegiance, army = army,
            hp = p.hp, hour = World.Hour, awake = awake, armor = p.armor, gear = gear, rel = rel, heat = heat, loyalty = World.Sites.Select(s => s.loyalty).ToArray(), ammo = p.ammo, reserve = p.reserve,
            owners = World.Sites.Select(s => (int)s.owner).ToArray(), tax = World.Sites.Select(s => s.tax).ToArray(), weapons = p.slots.Select(w => w == null ? -1 : w.Id).ToArray(),
            powers = Powers.Select(x => x.state).ToArray(), heroes = Heroes.Select(h => h.joined).ToArray(), defeated = defeated, deals = deals, troops = World.Sites.Select(s => s.live && !s.filling ? s.garrison.Count(n => n && !n.dead) : s.troops).ToArray(), legends = legends.Select(l => l.dead).ToArray(), wars = war.Cast<bool>().ToArray(), worn = p.worn, vaultAt = World.Sites.Select(s => s.vault).ToArray(), bag = p.bag.ToArray(), locked = p.locked.ToArray(), saddle = Horse.All.Where(h => h && h.owned && !h.dead).SelectMany(h => h.bag).ToArray(), declared = declared, vassal = vassal, fief = World.Sites.Select(s => s.fief).ToArray(), troopFac = party.Where(n => n.hero == null).Select(n => (int)n.origin).Concat(rear.Select(r => r.u[0])).ToArray(), troopKind = party.Where(n => n.hero == null).Select(n => n.kind).Concat(rear.Select(r => r.u[1])).ToArray(), recruits = World.Sites.Select(s => s.recruits).ToArray(), armyN = armies.Select(a => a.n).ToArray(), armyPos = armies.Select(a => a.pos).ToArray(),
            rule = rule, debt = debt, cargo = cargo, service = service, truce = truce, horse = p.horse, beat = beatWarlord, unified = unified, leader = worldLeader, ownHorse = Horse.All.Any(h => h && h.owned && h.steed == null && !h.dead), steedCash = steeds.SelectMany(k => new[] { k.id, k.cash }).ToArray(), steeds = steeds.SelectMany(k => k.Pack()).ToArray(), rooms = RoomState(), marked = marked, rode = p.horse && p.horse.owned && p.horse.steed != null ? p.horse.steed.id : 0, lent = p.horse && !p.horse.owned, slot = slot, letter = LetterState(), skills = SkillState(), events = (int[])Chronicle.Began.Clone(), ver = 5, hero = heroName, clan = Factions.Name[0], flag = Banner.Data(0)
        };
        ObserveKit(); d.discoveries=foundGear.OrderBy(i=>i).ToArray(); d.feats=FeatIds(); d.lastDispatch=lastDispatch; d.pacificState=(int[])pacificState.Clone();
        SaveParty(d); SaveMates(d); SaveDeeds(d); SaveReign(d); SaveSaga(d); SavePact(d); SaveGenerals(d); return d;
    }

    void Apply(SaveData d)
    {
        GunFx.ResetWorld();
        ResetOcean(d.pacificState); fellIn = 4; CloseRing(false); LoadGenerals(d); Chronicle.Load(d.events); LoadWorks(d.works, d.owners.Length); for (int i = 0; i < World.Sites.Count; i++) World.Sites[i].calm = d.calm != null && i < d.calm.Length ? d.calm[i] : 0; threats.Clear(); HUD.Quiet(); for (int i = 0; i < 4; i++) Player.I.bombs[i] = d.bombs != null && d.bombs.Length == 4 ? d.bombs[i] : i == 0 ? 2 : 0;
        var p = Player.I; ClearField(); brandT = -1; SetBrand(d.hero, d.clan, d.flag);
        for (int i = 0; i < legends.Count; i++) legends[i].dead = d.legends[i];
        rule = Mathf.Clamp(d.rule, 0, 1); for (int i = 0; i < 4; i++) debt[i] = d.debt != null && i < d.debt.Length ? d.debt[i] : 0;
        money = d.money; kills = d.kills; day = d.day; step = d.step; truce = d.truce; allegiance = (Fac)d.all; vassal = d.vassal; World.Hour = lastHour = d.hour; awake = d.awake; army = d.army; gear = d.gear;
        beatWarlord = d.beat; unified = d.unified; worldLeader = d.leader;
        d.rel.CopyTo(rel, 0); d.heat.CopyTo(heat, 0); d.defeated.CopyTo(defeated, 0); d.deals.CopyTo(deals, 0); d.cargo.CopyTo(cargo, 0); service = d.service; d.ammo.CopyTo(p.ammo, 0); d.reserve.CopyTo(p.reserve, 0);
        for (int i = 0; i < 4; i++) p.slots[i] = d.weapons[i] < 0 ? null : Weapon.All[d.weapons[i]];
        for (int i = 0; i < Powers.Length; i++) Powers[i].state = d.powers[i];
        p.SetSlot(Mathf.Max(0, Array.FindIndex(p.slots, x => x != null))); p.meds = d.meds; p.ClearGear();
        if (d.worn != null && d.worn.Length == p.worn.Length) d.worn.CopyTo(p.worn, 0); else if (d.armor < .8f) p.worn[1] = 5;      // 舊存檔的護心鐵甲
        if (d.ver >= 3) p.bag.AddRange(d.bag); else if (d.own != null) for (int i = 0; i < d.own.Length; i++) if (d.own[i] && !p.worn.Contains(i)) p.bag.Add(Item.GearBase + i);
        LoadSkills(d.skills); p.RecalcGear(); p.locked.Clear(); if (d.locked != null) p.locked.UnionWith(d.locked);
        for (int i = 0; i < World.Sites.Count; i++) World.Sites[i].vault = d.vaultAt != null && i < d.vaultAt.Length && d.vaultAt[i]; LoadParty(d);
        p.hp = Mathf.Min(d.hp, p.maxHp); battle = null; OpenGates(); SetWaypoint(null); lastLocal = null;
        for (int i = 0; i < declared.Length; i++) declared[i] = d.declared != null && d.declared.Length == declared.Length ? d.declared[i] : rel[i] <= -20;
        for (int i = 0; i < d.wars.Length; i++) war[i / Factions.N, i % Factions.N] = d.wars[i]; LoadSaga(d);
        Muster(d.armyN.Length - ArmyBase); for (int i = 0; i < armies.Count; i++) { var a = armies[i]; foreach (var u in a.units) if (u) Destroy(u.gameObject); a.units.Clear(); a.live = false; a.n = d.armyN[i]; a.pos = d.armyPos[i]; }
        p.Teleport(d.pos); LoadBoats(d.boats); if (d.tank && allegiance == Fac.Japan) IssueTank();
        ClearGuards(); foreach (var n in party.ToArray()) if (n.hero == null) Destroy(n.gameObject);
        party.RemoveAll(n => n.hero == null); rear.Clear();
        for (int i = 0; i < Heroes.Length; i++) if (d.heroes[i] && !Heroes[i].joined) JoinHero(Heroes[i]); else if (!d.heroes[i] && Heroes[i].joined) { party.Remove(Heroes[i].npc); Scatter(Heroes[i]); }
        bool rec = d.units != null && d.units.Length == d.soldiers * UnitLen;
        for (int i = 0; i < d.soldiers; i++) if (rec && party.Count >= BodyMax) rear.Add(new Rear { u = Cut(d.units, i) }); else if (rec) Enlist(Raise(Cut(d.units, i), d.pos + new Vector3(Random.Range(-4f, 4f), 0, Random.Range(-4f, 4f)))); else Recruit((Fac)d.troopFac[i], d.troopKind[i]);
        for (int i = 0; i < d.owners.Length; i++)
        {
            var s = World.Sites[i]; s.loyalty = d.loyalty[i]; s.tax = d.tax[i]; s.recruits = d.recruits[i]; s.troops = d.troops[i]; s.owner = (Fac)d.owners[i]; s.fief = d.vassal && d.fief != null && i < d.fief.Length && d.fief[i]; World.SetFlag(s);
        }
        foreach (var a in armies) a.target = World.Sites.Where(s => s.owner == a.fac).OrderBy(s => Flat(s.Pos, a.pos)).FirstOrDefault() ?? a.target;
        LoadSteeds(d); StreamTick();
        LoadMounts(d);
        if (d.saddle != null && d.saddle.Length > 0) { var h = p.horse && p.horse.Mine ? p.horse : Horse.All.LastOrDefault(x => x && x.Mine); (h ? h.bag : p.bag).AddRange(d.saddle); }
        service=Mathf.Max(0,d.service); lastDispatch=d.lastDispatch; foundGear.Clear(); if(d.discoveries!=null) foundGear.UnionWith(d.discoveries); LoadFeats(d.feats);
        LoadGuards(d); LoadHeroSteeds(d); LoadLetter(d.letter); LoadMates(d); LoadDeeds(d); LoadReign(d); LoadPact(d); LoadLords(d); FitAll(); shipments.Clear(); shipAgain = d.shipAgain; autoPension = d.autoPension; nagDay = -99; nagLate = 0; for (int i = 0; d.ships != null && i + 4 < d.ships.Length; i += 5) shipments.Add(new Shipment { left = d.ships[i], value = d.ships[i + 1], c = d.ships[i + 2], g = d.ships[i + 3], n = d.ships[i + 4] });
    }
}
