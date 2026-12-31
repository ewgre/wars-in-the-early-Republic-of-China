using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>酒館裡可以說服入隊的有名有姓的夥伴。</summary>
public class Hero
{
    /// <summary>角色特色：cap 是四種技能各自的上限（生命、攻擊、槍法、統帥），start 是出場時的穿戴，lead 是一開始能帶多少兵。</summary>
    public string role, forte; public float hp0 = 260, melee = 1, aim = 1, speed = 1, tough = 1, reload = 1; public int lead = 8; public int[] cap, start;
    public string name, model, intro, hint; public Weapon w; public bool mounted, joined; public int cost, likes;   // likes：0 義氣 1 志向 2 銀錢
    public float dmg = 1.5f; public Fac from; public Site tavern; public Npc npc; public bool metBefore; public int xp, level = 1, points, extra; public readonly int[] skill = new int[4], worn = { -1, -1, -1, -1, -1 }; public readonly List<int[]> squad = new List<int[]>(); public Site guard; public bool free, roam, tired; public Vector3 at, goal; public float clash = -99, rest; public readonly List<Npc> band = new List<Npc>(); public int steed; public Weapon arm; public Weapon Held => arm ?? w;
}

public class Power { public string name; public int str; public int state; }   // 0 對立 1 同盟 2 臣服

/// <summary>法規與通緝、被俘、夥伴、領主稅收、外國貿易、世界爭霸。</summary>
public partial class Game
{
    // ============================================================ 法規與通緝（各勢力分開計算）
    [Flags] public enum Law { None = 0, Curfew = 1, Gallop = 2, Arms = 4 }
    // 依陣營順序：義軍 直 奉 皖 桂 滇 晉 西北 川 粵 魯 東南 湘 黔 馬 新 國 紅 日
    static readonly Law[] Laws = { Law.None, Law.Curfew, Law.Gallop, Law.Arms, Law.Arms, Law.Curfew | Law.Gallop, Law.Curfew | Law.Arms, Law.None, Law.Arms, Law.Gallop, Law.Curfew, Law.Arms, Law.Gallop, Law.None, Law.Gallop, Law.Curfew | Law.Arms, Law.Curfew | Law.Arms, Law.Gallop, Law.Curfew | Law.Gallop | Law.Arms, Law.None, Law.None, Law.None };
    public readonly float[] heat = new float[Factions.N]; public float lastSeen = -99; public Vector3 lastSeenPos; public readonly bool[] declared = new bool[Factions.N]; float lawT; Site lastLocal;
    public Site Local { get { Site b = null; float d = 1e9f; foreach (var s in World.Sites) { float q = Flat(s.Pos, Player.I.transform.position); if (q < d) { d = q; b = s; } } return b; } }
    Fac juris; int jurisFrame = -1;
    /// <summary>玩家目前所在轄區的統治者。</summary>
    public Fac Juris { get { if (jurisFrame != Time.frameCount) { jurisFrame = Time.frameCount; juris = Local.owner;  } return juris; } }
    public int Stars => Juris == Fac.Player || Juris == Fac.Bandit ? 0 : Mathf.Clamp(Mathf.CeilToInt(heat[(int)Juris] / 100), 0, 5);
    public void ClearHeat() { heat[(int)Juris] = 0; Forget(); HUD.Toast("通緝已撤銷"); }

    /// <summary>所有人忘記玩家：不再追殺，追兵收隊。會戰與任務目標例外。</summary>
    public void Forget()
    {
        foreach (var a in Actor.All)
        {
            if (!(a is Npc n) || n.follower || n.questTarget || n.battle != null) continue;
            if (n.legend) continue; n.angry = false; if (n.target is Player) n.target = null;
            if (n.fac == Fac.Police && n.squad && n.homeSite != null) n.march = n.homeSite.Pos;
        }
    }

    /// <summary>換了地方：舊地的通緝與臨時結下的仇恨一筆勾銷；正式宣戰、替別人打仗的敵人、日軍與土匪不算。</summary>
    void LeaveArea(Site from)
    {
        bool had = heat[(int)from.owner] > 0 && !declared[(int)from.owner]; if (had) heat[(int)from.owner] = 0;
        Forget(); had |= CalmNations(); if (had) HUD.Toast($"離開{from.name}，先前的恩怨一筆勾銷");
    }

    /// <summary>沒有正式宣戰的國家不再敵視玩家。</summary>
    bool CalmNations()
    {
        bool had = false;
        for (var f = Fac.Zhi; f <= Fac.Red; f++)
            if (!declared[(int)f] && rel[(int)f] <= -20 && !(allegiance != Fac.Player && war[(int)allegiance, (int)f])) { rel[(int)f] = -15; had = true; }
        return had;
    }

    bool Enemy(Fac f) => declared[(int)f] || AtWar(Fac.Player, f);

    /// <summary>倒下那一刻所有和你敵對、通緝你的勢力；之後就算恩怨取消，也不會在他們的地盤醒來。</summary>
    readonly HashSet<int> shun = new HashSet<int>();
    void Shun() { shun.Clear(); for (int f = 1; f < (int)Fac.Civil; f++) if (Enemy((Fac)f) || heat[f] > 0) shun.Add(f); if (downSide > 0) shun.Add(downSide); if (battle != null && battle.side >= 0) shun.Add((int)(battle.side == 0 ? battle.b : battle.a)); shun.Add((int)Fac.Bandit); shun.Remove((int)Fac.Player); shun.Remove((int)allegiance); }
    /// <summary>能不能在這裡醒來：主人不敵對，旁邊也沒有敵方的城。</summary>
    bool Shelter(Site s) => !Enemy(s.owner) && !shun.Contains((int)s.owner);
    float Peril(Site s) => World.Sites.Any(k => k != s && k.Capturable && !Shelter(k) && Flat(k.Pos, s.Pos) < k.r + s.r + 50) ? 1500 : 0;

    /// <summary>這附近有沒有活著的敵人；有就不能在這裡醒來，不然會一復活就被打死。</summary>
    public bool FoeNear(Vector3 p, float r = 150) => Actor.All.Any(a => a is Npc n && !n.dead && !n.follower && !n.ally && n.w != null && n.fac < Fac.Civil && n.fac != Fac.Player && (n.questTarget || Enemy(n.fac)) && Flat(n.transform.position, p) < r);

    /// <summary>醒來的地方：最近的安全村莊，絕不在宣戰國境內；到處都是敵國時，就在離敵人最遠的路邊茶棚。</summary>
    (Vector3 pos, string name) WakePlace(Npc cap)
    {
        var at = Player.I.transform.position;
        var v = World.Sites.Where(s => s.kind == SiteKind.Village && Shelter(s)).OrderBy(s => Flat(s.Pos, at) + Peril(s)
            + (cap != null && cap.legend && Flat(s.Pos, cap.transform.position) < 140 ? 5000 : 0)                                   // 不在仇家家門口或戰場醒來
            + (FoeNear(s.Pos) ? 4000 : 0) + (battle != null && Flat(s.Pos, battle.pos) < 260 ? 1000 : 0) + (armies.Any(a => a.n > 0 && Enemy(a.fac) && Flat(a.pos, s.Pos) < 120) ? 800 : 0)).FirstOrDefault();
        if (v != null) return (v.Pos + new Vector3(3, 0, -6), v.name);
        var foes = World.Sites.Where(s => !Shelter(s)).ToList();
        var hut = World.Huts.Select(h => World.At(h.x, h.z) + Quaternion.Euler(0, h.y, 0) * Vector3.forward * 7).OrderByDescending(p => foes.Min(s => Flat(s.Pos, p))).First();
        return (hut, "路邊茶棚");
    }
    public bool InSettlement(Vector3 p) => World.Sites.Any(s => Vector2.Distance(s.c, new Vector2(p.x, p.z)) < s.r);

    public static string LawText(Fac f)
    {
        if (f == Fac.Player) return "你就是這裡的法律";
        if (f == Fac.Bandit) return "無法無天";
        var l = Laws[(int)f]; var s = new List<string> { "嚴禁傷人、搶劫、偷竊" };
        if ((l & Law.Curfew) != 0) s.Add("夜間 22 時至 5 時宵禁"); if ((l & Law.Gallop) != 0) s.Add("聚落內不得疾馳"); if ((l & Law.Arms) != 0) s.Add("聚落內不得亮出槍械");
        return string.Join("；", s);
    }

    /// <summary>通緝只來自主動侵犯別人：打人、殺人、襲警、搶劫、搶車。違反地方法令只會被勸告。</summary>
    public void Crime(float h, string what)
    {
        var p = Player.I.transform.position;
        if (Juris == Fac.Bandit || battle != null && battle.live && Flat(battle.pos, p) < 140) return;      // 兵荒馬亂，沒人管
        if (Juris == Fac.Player) { var s = Local; s.loyalty = Mathf.Max(0, s.loyalty - 8); HUD.Toast($"{what}！{s.name}民心下降"); return; }
        bool witness = Actor.All.Any(a => a is Npc n && !n.dead && (n.fac == Fac.Civil || n.fac == Fac.Police) && Vector3.Distance(p, n.transform.position) < 45);
        if (!witness) { HUD.Toast(what + "……沒有人看見"); return; }
        int b = Stars; heat[(int)Juris] = Mathf.Min(500, heat[(int)Juris] + h); lastSeen = Time.time; lastSeenPos = p;
        if (Stars > b) { HUD.Toast($"{what}！{Factions.Name[(int)Juris]}轄區通緝等級 {Stars}"); Sfx.Play("whistle", p); }
    }

    /// <summary>每個人搶過一次就沒錢了，要過十分鐘才會再有。</summary>
    public void Rob(Npc n)
    {
        if (n.Broke) { HUD.Toast("這個人身上一塊錢都沒有了"); return; }
        n.robbed = Time.time; int m = Random.Range(8, 34); money += m; Sfx.Play("coin", n.transform.position); HUD.Toast($"搶得 {m} 塊大洋");
        if (n.legend) { n.angry = true; n.target = Player.I; HUD.Toast($"你搶錯人了！「{n.title}」出手了！"); } else n.Flee(Player.I.transform.position);
        Crime(55, "搶劫");
    }

    /// <summary>偷：不傷人、不用嚇人。站在背後慢慢靠近最容易得手，被抓到才算犯案。</summary>
    public float StealOdds(Npc n)
    {
        var p = Player.I; var d = p.transform.position - n.transform.position; d.y = 0; float face = Vector3.Dot(n.transform.forward, d.normalized), v = new Vector2(p.velocity.x, p.velocity.z).magnitude; return Mathf.Clamp((face < -.2f ? .85f : face < .4f ? .55f : .2f) - (v > 3.5f ? .3f : 0) + (World.Hour >= 21 || World.Hour < 5 ? .1f : 0) - (n.legend ? .5f : 0), .05f, .95f);
    }
    public bool Steal(Npc n, float luck = -1)
    {
        if (n.Broke) { HUD.Toast("這個人身上一塊錢都沒有了"); return false; }
        if ((luck < 0 ? Random.value : luck) < StealOdds(n))
        {
            n.robbed = Time.time; int m = Random.Range(3, 16); money += m; Sfx.Play("coin", n.transform.position, .4f); bool med = Random.value < .12f; if (med) Player.I.meds++; HUD.Toast($"摸走 {m} 塊大洋，沒有人發現" + (med ? "，還順手拿了一包金創藥" : "")); return true;
        }
        HUD.Toast("失手了！他大喊抓小偷"); if (n.legend) { n.angry = true; n.target = Player.I; } else n.Flee(Player.I.transform.position); Crime(25, "偷竊"); return false;
    }

    void LawTick()
    {
        var s = Local; var p = Player.I;
        if(World.OceanName(p.transform.position)!=null){lawT=0;return;}
        if (s != lastLocal) { if (lastLocal != null) LeaveArea(lastLocal); lastLocal = s; HUD.Toast($"進入{Factions.Name[(int)s.owner]}轄區（{s.Prov}・{s.name}）"); }
        if (Stars > 0 || p.dead || s.owner == Fac.Player || !InSettlement(p.transform.position)) { lawT = 0; return; }
        var l = Laws[(int)s.owner]; string bad = null;
        if ((l & Law.Curfew) != 0 && (World.Hour >= 22 || World.Hour < 5)) bad = "違反宵禁";
        if ((l & Law.Gallop) != 0 && new Vector2(p.velocity.x, p.velocity.z).magnitude > 9.5f) bad = "聚落內疾馳";
        if ((l & Law.Arms) != 0 && p.w.ranged && !p.Driving) bad = "公然持槍";
        bool cop = bad != null && Actor.All.Any(a => a is Npc n && n.fac == Fac.Police && !n.dead && Vector3.Distance(n.transform.position, p.transform.position) < 32);
        if (!cop) { lawT = Mathf.Max(0, lawT - 1); return; }
        if (lawT == 0) HUD.Toast($"巡警勸告：{bad}，請遵守本地法令");
        if (++lawT >= 30) lawT = 0;      // 只勸告，不會漲通緝
    }

    void PoliceTick()
    {
        var pl = Player.I; var site = Local;
        var chase = Actor.All.OfType<Npc>().Where(n => n.fac == Fac.Police && !n.dead && n.squad).ToList();
        if (Stars == 0)
        {
            foreach (var c in chase) if (Vector3.Distance(c.transform.position, pl.transform.position) > 60) Destroy(c.gameObject);
            return;
        }
        if (pl.dead) return;
        if (Time.time - lastSeen > 5) { heat[(int)Juris] = Mathf.Max(0, heat[(int)Juris] - 18); if (Stars == 0) { Forget(); HUD.Toast("你甩掉了追捕，他們已經忘記你了"); } return; }     // 躲起來就不再增派人手
        int near = Actor.All.Count(a => a is Npc c && c.fac == Fac.Police && !c.dead && Vector3.Distance(c.transform.position, pl.transform.position) < 130);
        if (pl.dead || near >= Stars * 2 + 1) return;
        for (int i = 0; i < 12; i++)
        {
            var d = Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * Random.Range(45, 75);
            var p = pl.transform.position + d;
            if (Vector3.Dot(d.normalized, pl.CamForward) > .4f || !World.OnNav(p, 6, out p)) continue;
            bool cav = Stars >= 3 && Random.value < .6f;
            var n = Cop(site, p, Stars == 1 ? Weapon.Dadao : cav ? Weapon.Rifle : Weapon.Pistol, cav);
            n.squad = true; n.target = pl; n.maxHp = n.hp = 70 + Stars * 10;
            return;
        }
    }

    // ============================================================ 戰敗被俘：資產與軍隊歸零，夥伴四散
    public void Revive()
    {
        var p = Player.I; downT = -1; var cap = captor as Npc; if (battle != null && battle.a != Fac.Player && battle.b != Fac.Player) battle.side = -1;
        string who = captor is Npc n ? (n.fac == Fac.Police ? "巡警" : n.legend ? n.title : Factions.Name[(int)n.fac]) : "敵人";
        var pawn = LoseGear(p.transform.position, out int pieces); int lost = money, men = party.Count(x => x.hero == null) + rear.Count; money = 0;
        foreach (var x in party.ToArray()) { if (x.hero != null) Scatter(x.hero); else if (x) Destroy(x.gameObject); }
        party.Clear(); rear.Clear(); foreach (var r in raiders) if (r) Destroy(r.gameObject); EndQuest(); shipments.Clear(); for (int i = 0; i < 3; i++) cargo[i] = 0;
        for (int i = 0; i < 4; i++) { p.ammo[i] = p.reserve[i] = 0; p.slots[i] = null; }
        p.slots[0] = Weapon.Dadao; p.SetSlot(0); p.meds = 0; p.ClearGear(); for (int i = 0; i < heat.Length; i++) if (!declared[i]) heat[i] = 0;      // 死後通緝歸零，宣戰國除外
        CalmNations();
        foreach (var a in Actor.All) if (a is Npc m && !m.follower) { m.angry = m.ally = false; m.target = null; if (m.legend && !m.dead) m.hp = m.maxHp; }
        SteedsFlee(); foreach (var h in Horse.All.ToArray()) if (h.owned && h.steed == null) { h.owned = false; h.bag.Clear(); }
        var v = WakePlace(cap);
        p.Respawn(v.pos); Rest(); lastLocal = null; World.Hour = (World.Hour + 10) % 24; lastHour = World.Hour;
        HUD.Menu("你被俘了", $"{who}把你關了一夜。\n\n・{lost} 塊大洋被沒收\n{(pawn != null ? $"・你的 {pieces} 件武器裝備流落到{pawn.name}的雜貨鋪，可以花錢贖回\n" : "")}・{men} 名士兵全數潰散\n・通緝已經一筆勾銷（你宣戰的國家除外）\n・夥伴們四散各地，可到各處酒館打聽、說服他們歸隊\n" + (World.Sites.Any(x => x.vault) ? $"・物品庫裡的 {World.Sites.Sum(x => x.cash)} 大洋與 {World.Sites.Sum(x => x.store.Count)} 件東西都還在，要到當地去領：{string.Join("、", World.Sites.Where(x => x.vault).Select(x => x.name))}\n" : "・在城裡或村莊買一座物品庫，存進去的錢和東西死掉也不會不見\n") + (World.Sites.Any(x => x.stash.Count > 0) ? $"・留在村莊的 {World.Sites.Sum(x => x.stash.Count)} 名守軍還在等你\n" : "") + (Owned > 0 ? $"・你仍保有 {Owned} 座據點，明日稅收會助你東山再起" : "・你被丟在" + v.name + "外，只剩一把大刀"), ("從頭再來", () => Web.Break("restart")));
    }

    // ============================================================ 夥伴與酒館
    public Hero[] Heroes =
    {
        new Hero { name = "沈鐵山", role = "力士", forte = "力氣最大，一刀掃倒一片；槍打不準", hp0 = 320, dmg = 1.7f, melee = 1.35f, aim = 1.35f, speed = .95f, lead = 10, cap = new[] { 16, 20, 4, 10 }, start = new[] { -1, 4, 9, -1, -1 }, model = "Bandit", w = Weapon.All[23], cost = 90, likes = 0, intro = "前鎮遠鏢局鏢頭，鏢局被軍閥抄了。", hint = "他把兄弟情義看得比命重" },
        new Hero { name = "陸青禾", role = "神射手", forte = "槍法最準、腳程快，但身子單薄", hp0 = 190, dmg = 1.65f, melee = .8f, aim = .5f, speed = 1.14f, lead = 6, cap = new[] { 8, 12, 20, 6 }, start = new[] { 0, -1, -1, 10, 14 }, model = "CivWoman", w = Weapon.All[6], cost = 130, likes = 1, intro = "獵戶之女，百步之外不失手。", hint = "她一心想看到太平日子" },
        new Hero { name = "馬三刀", role = "騎將", forte = "馬上衝殺又快又狠，也帶得動一隊人", hp0 = 260, dmg = 1.5f, melee = 1.25f, aim = 1.1f, speed = 1.18f, lead = 12, cap = new[] { 12, 15, 6, 14 }, start = new[] { 1, 4, -1, 11, -1 }, model = "Fengtian", w = Weapon.All[20], mounted = true, cost = 150, likes = 2, intro = "關外馬匪出身，馬背上長大。", hint = "這人只認現大洋" },
        new Hero { name = "顧文彬", role = "統帥", forte = "最會帶兵，練滿能帶七十多人；自己不太能打", hp0 = 200, dmg = 1.1f, melee = .85f, aim = .85f, lead = 20, cap = new[] { 8, 6, 8, 25 }, start = new[] { -1, -1, -1, 12, 15 }, model = "CivGent", w = Weapon.All[7], cost = 120, likes = 1, intro = "留洋歸來的軍校生，懂戰術也懂帳本。", hint = "他滿腦子救國圖存" },
        new Hero { name = "韋阿虎", role = "鐵壁", forte = "最能扛，適合守城；走得慢、傷害普通", hp0 = 420, dmg = 1.25f, melee = 1.1f, aim = 1.15f, speed = .92f, tough = .8f, lead = 10, cap = new[] { 25, 8, 6, 12 }, start = new[] { 2, 5, -1, -1, -1 }, model = "Guangxi", w = Weapon.All[5], cost = 100, likes = 0, intro = "桂軍老兵，全連只剩他一個。", hint = "他敬重不丟下弟兄的人" },
        new Hero { name = "白老九", role = "快槍手", forte = "出手快、裝彈快、傷害高，但不耐打也不會帶兵", hp0 = 210, dmg = 1.8f, melee = .9f, aim = .8f, speed = 1.1f, reload = .6f, lead = 4, cap = new[] { 8, 18, 14, 4 }, start = new[] { -1, 3, 8, -1, 14 }, model = "CivMan", w = Weapon.All[28], cost = 140, likes = 2, intro = "江湖老千，消息靈通，槍法也快。", hint = "先看錢，再談別的" }
    };

    void InitHeroes() { for (int i = 0; i < Heroes.Length; i++) { Heroes[i].start.CopyTo(Heroes[i].worn, 0); Scatter(Heroes[i], i); } }

    /// <summary>把夥伴放到某間酒館等待招募。</summary>
    public void Scatter(Hero h, int at = -1)
    {
        Relieve(h); var t = World.Sites.Where(s => s.tavern != null && s.isle == 0).ToList();      // 夥伴不會流落到海外
        if (h.npc && !h.npc.dead) Destroy(h.npc.gameObject);
        h.joined = false; h.tavern = t[at >= 0 ? at % t.Count : Random.Range(0, t.Count)];
        h.npc = null; if (h.tavern.live) PlaceHero(h);
    }

    void PlaceHero(Hero h)
    {
        var p = h.tavern.tavern.Value + new Vector3(Random.Range(-2.5f, 2.5f), 0, Random.Range(-2.5f, 2.5f));
        h.npc = Npc.Make(h.model, Fac.Civil, p, h.Held, false, null, true); var n = h.npc;
        n.hero = h; n.role = Role.Hero; n.title = h.name; n.site = h.tavern; n.wander = 0; n.maxHp = n.hp = 260; h.tavern.npcs.Add(n); Refit(h);
    }

    public void JoinHero(Hero h)
    {
        var p = h.npc ? h.npc.transform.position : Player.I.transform.position; if (h.npc) Destroy(h.npc.gameObject);
        h.npc = Npc.Make(h.model, Fac.Player, p, h.Held, h.mounted, null, true); h.npc.hero = h; h.npc.title = h.name; h.npc.maxHp = h.npc.hp = 260; h.npc.dmgMul = h.dmg;
        h.joined = true; h.metBefore = true; Enlist(h.npc); Refit(h);
        if (Vector3.Distance(p, Player.I.transform.position) > 40) h.npc.JumpTo(Player.I.transform.position);
    }

    void KeeperTalk(Npc n, List<(string, Action)> o, ref string text, Action<string, int, Action> Buy)
    {
        text = "「南來北往的好漢都在我這兒歇腳。打聽消息？先來一壺。」\n";
        foreach (var h in Heroes) if (!h.joined) text += h.tavern == n.site ? $"\n・{h.name}就坐在那邊" : "";
        Buy("打聽夥伴下落", 5, () =>
        {
            var away = Heroes.Where(h => !h.joined).ToList();
            HUD.Toast(away.Count == 0 ? "你的夥伴都在身邊" : string.Join("、", away.Select(h => $"{h.name}在{h.tavern.name}")));
            foreach (var h in away.Where(h => h.tavern == n.site)) HUD.Toast($"{h.name}：{h.hint}");
        });
        Buy("打聽江湖傳奇", 10, () => { var l = legends.Where(a => !a.dead).OrderBy(a => Flat(a.site.Pos, Player.I.transform.position)).Take(3).ToList(); if (l.Count == 0) HUD.Toast("江湖上已無敵手"); foreach (var a in l) HUD.Toast($"聽說「{a.name}」隱居在{Factions.Name[(int)a.site.owner]}的{a.site.name}，身上有{Weapon.All[a.weapon].name}{(a.weapon == BossGun ? "。此人一槍炸倒一片，沒有一百多人別去惹他" : "")}"); });
        if (SleepIn > 0) o.Add(($"睡覺（再過 {SleepIn} 小時才會睏）", Sleep)); else Buy("睡覺 8 小時", 8, Sleep);
        TradeOptions(n, o); KnotOption(n, o);
        if (OwnMen < PartyMax) Buy("招募散兵", 24, () => { Fac f; do f = (Fac)Random.Range(0, (int)Fac.Japan); while (Asleep(f)); Recruit(f); }); TrainOption(n, o);
    }

    void HeroTalk(Npc n)
    {
        var h = n.hero; if (h.metBefore) { HUD.Menu(h.name, "「大人！總算又見到你了。上回一醒來就在這裡，弟兄都散了。」\n\n老夥伴歸隊不用花錢，裝備也都還在他身上。", ("歸隊吧", () => { JoinHero(h); HUD.Toast($"{h.name}歸隊了！"); }), ("再等等", null)); return; }
        string again = "「聽說過你。找我有什麼事？」";
        void Try(int k)
        {
            if (OwnMen >= PartyMax) { HUD.Toast("隊伍已滿"); return; }
            int c = k == h.likes ? h.cost / 2 : h.cost;
            if (k == h.likes && k != 2) c = 0;             // 初次見面說中心事，免費入隊
            HUD.Menu(h.name, (k == h.likes ? "「……這話說到我心坎裡了。」" : "「話是好聽，可我也得吃飯。」") + (c == 0 ? "\n\n他願意追隨你，不收分文。" : $"\n\n安家費：{c} 大洋（你有 {money}）"),
                (c == 0 ? "歡迎入隊" : $"付 {c} 大洋", () => { if (money < c) { HUD.Toast("大洋不夠"); return; } money -= c; JoinHero(h); HUD.Toast($"{h.name}加入了隊伍！"); }), ("再考慮", null));
        }
        HUD.Menu($"{h.name}（{h.role}）", h.intro + "\n特長：" + h.forte + "\n" + again + "\n\n你打算怎麼說服他？", ("講義氣：「我絕不丟下任何一個弟兄。」", () => Try(0)), ("談志向：「跟我一起結束這亂世。」", () => Try(1)), ("談銀錢：「跟著我，大洋少不了你的。」", () => Try(2)), ("告辭", null));
    }

    // ============================================================ 領主：地位、稅收
    public bool beatWarlord, unified, worldLeader; public float gear = 1;
    static readonly string[] TaxName = { "輕稅", "常稅", "重稅" }; static readonly float[] TaxMul = { .6f, 1, 1.6f };
    public string Rank => worldLeader ? "世界領導者" : unified ? "一方霸主" : beatWarlord ? "新軍閥" : Owned > 0 ? "領主" : vassal ? Factions.Name[(int)allegiance] + "領主" : allegiance != Fac.Player ? Factions.Name[(int)allegiance] + "軍官" : party.Count >= 5 ? "義軍首領" : "江湖遊俠";
    static int TaxOf(Site s) => Mathf.RoundToInt((s.Size == 2 ? 210 : s.Size == 1 ? 130 : s.Size == 0 ? 95 : 75) * TaxMul[s.tax] * (.35f + s.loyalty / 100) * GovTax(s));
    public int Upkeep => party.Sum(n => n.hero != null ? 6 : n.elite ? 5 : n.Mounted ? 5 : 3) + rear.Sum(r => r.u[1] >= 2 || r.u[5] == 1 ? 5 : 3) + World.Sites.Sum(s => s.stash.Count) * 2 + Heroes.Where(h => h.guard != null || h.roam).Sum(h => 6 + h.squad.Count * 2) + WorksPay + Supply + Interest;      // 駐守的弟兄只領半餉
    public int Income => World.Sites.Where(s => s.Capturable && s.owner == Fac.Player).Sum(TaxOf) + Mathf.RoundToInt(World.Sites.Where(s => s.fief).Sum(TaxOf) * FiefShare) + deals.Count(d => d) * 45 + DuesAll(0) + DuesAll(1) + DuesAll(2) + RailPay + SoldierPay + Powers.Sum(p => p.state == 2 ? p.str / 3 : p.state == 1 ? p.str / 8 : 0);

    void NewDay()
    {
        autoT = 300; for (int m = 0; m < Pace; m++) { day++; SagaMonth(); HistoryTick(); WorksMonth(); } WorldNews(); int inc = Income, pay = Upkeep; money += inc - pay;
        HUD.Toast($"{Chronicle.Date(day)}　稅收與貿易 +{inc}　軍餉 -{pay}");
        foreach (var s in World.Sites)
        {
            s.recruits = Mathf.Min(10, s.recruits + 3 + (karma >= 30 ? 1 : karma <= -30 ? -2 : 0)); s.levied = false;
            if (!Mine(s)) continue;
            s.loyalty = Mathf.Clamp(s.loyalty + new[] { 8, 1, -9 }[s.tax] + Splendour + GovLove(s), 0, 100);
            if (s.loyalty < 25 && Random.value < .5f)
            {
                HUD.Toast($"{s.name}民怨沸騰，爆發民變！");
                if (!s.live) { s.troops -= 4; s.loyalty += 15; if (s.troops <= 0) { why = $"{s.name}爆發民變，落入土匪手中"; Capture(s, Fac.Bandit); why = null; } continue; }
                foreach (var r in March(Fac.Bandit, s.Pos + new Vector3(22, 0, 12), s.Pos, 6)) r.questTarget = true;
                s.loyalty += 15;
            }
        }
        ArsenalDay(); RosterMonth(); PactMonth(); ReignMonth(); if (Hist && money < 0 && party.Any(n => n && n.hero == null)) { Mutiny(); money = 0; }
        RollPrices();
        for (int c = 0; c < 4; c++) for (int g = 0; g < 3; g++) price[c, g] = Random.Range(.75f, 1.75f);
        while (money < 0 && rear.Count > 0) { mates.Remove(rear[rear.Count - 1].u); rear.RemoveAt(rear.Count - 1); money += 12; HUD.Toast("發不出軍餉，有人離隊了"); }
        while (money < 0 && party.Count > 0)
        { var n = party[party.Count - 1]; party.RemoveAt(party.Count - 1); if (n.hero != null) Scatter(n.hero); else Destroy(n.gameObject); money += 12; HUD.Toast("發不出軍餉，有人離隊了"); }
        money = Mathf.Max(0, money);
    }

    public void CancelQuest() => EndQuest();

    public void LordMenu()
    {
        var o = new List<(string, Action)>();
        if (Lord) { o.Add(("稅率與徵稅", TaxMenu)); o.Add(("對外貿易", TradeMenu)); o.Add(("防禦工事", WorksMenu)); }
        o.Add(("進攻與外交", () => DiplomacyMenu(2)));
        if (vassal) o.Add(($"離開{Factions.Name[(int)allegiance]}，自立門戶", () => LeaveMenu(LordMenu))); if (Lord && battle == null) o.Add(("調集大軍攻城　300 大洋", () => RaiseArmy())); if (battle != null && battle.side >= 0 && battle.site != null) { foreach (var f in Helpers(battle.side == 0 ? battle.b : battle.a)) { var x = f; o.Add(($"請{Factions.Name[(int)f]}出兵相助　{OddsWord(AidOdds(f, battle.side == 0 ? battle.b : battle.a))}", () => { if (CallAlly(x)) HUD.Close(); else LordMenu(); })); } if (Flat(battle.pos, Player.I.transform.position) < 260) o.Add(("帶隊撤退", () => { HUD.Close(); Withdraw(battle.pos); })); }
        if (Mine(Local) && InSettlement(Player.I.transform.position)) o.Add((SleepIn > 0 ? $"睡覺（再過 {SleepIn} 小時才會睏）" : "回府睡覺 8 小時", Sleep));
        if (captives.Count > 0) o.Add(($"俘虜的敵將　{captives.Count} 人", CaptivesMenu)); ReignOptions(o); o.Add(("武器與裝備圖鑑", () => Arsenal())); if (!Coop.Guest) o.Add(($"成就　{FeatCount}/{Feats.Length}", () => FeatMenu())); if (unified) o.Add(("天下大勢：世界爭霸", WorldMenu));
        o.Add(("關閉", null));
        HUD.Menu("地位：" + Rank + (allegiance != Fac.Player ? $"　{Commission}　戰功 {service}" : ""), $"據點 {Owned}{(vassal ? $"　封地 {Fiefs}（稅收六成歸你）" : "")}　部隊 {OwnMen}/{PartyMax}　大洋 {money}\n每日收入 {Income}　每日軍餉 {Upkeep}" +
            (!Lord ? "\n\n攻下任一據點就能成為領主，開始收稅與對外貿易。" : unified ? $"\n國軍實力 {army}" : ""), o.ToArray());
    }

    void TaxMenu()
    {
        var o = new List<(string, Action)>(); string t = "重稅收入高但失民心；民心低於 25 可能爆發民變。\n";
        foreach (var x in World.Sites.Where(s => s.Capturable && Mine(s)))
        {
            var s = x; t += $"\n{s.name}　{TaxName[s.tax]}　每日 {TaxOf(s)}　民心 {s.loyalty:0}{string.Concat(Enumerable.Range(0, 3).Where(k => Dues(s, k) > 0).Select(k => $"　{DueName[k]} {Dues(s, k)}"))}{(ArsenalAt(s) is string w ? "　" + w : "")}";
            o.Add(($"{s.name}：稅率改為{TaxName[(s.tax + 1) % 3]}", () => { s.tax = (s.tax + 1) % 3; TaxMenu(); }));
            if (!s.levied) o.Add(($"{s.name}：臨時徵稅（+{TaxOf(s) * 3 / 2}，民心 -20）", () => { Levy(s); TaxMenu(); }));
        }
        o.Add(("返回", LordMenu)); HUD.Menu("稅收", t, o.ToArray());
    }

    public void Levy(Site s) { money += TaxOf(s) * 3 / 2; s.loyalty = Mathf.Max(0, s.loyalty - 20); s.levied = true; Sfx.Play("coin", Player.I.transform.position); }

    // ============================================================ 對外貿易
    static readonly string[] Country = { "英國", "德國", "美國", "蘇聯" }, Good = { "茶葉", "絲綢", "桐油" };
    static readonly int[] GoodCost = { 80, 160, 110 };
    readonly float[,] price = { { 1.4f, 1, 1.1f }, { 1, 1.1f, 1.6f }, { 1.1f, 1.5f, 1.3f }, { 1.5f, .9f, 1 } };
    public readonly bool[] deals = new bool[4];
    class Shipment { public float left; public int value, c, g, n = 1; }
    readonly List<Shipment> shipments = new List<Shipment>(); public int Ships => shipments.Count;
    /// <summary>海上同時能有多少箱貨：20 箱，每座據點再多 10 箱，最多 120 箱。</summary>
    public int LoadMax => Mathf.Min(120, 20 + World.Sites.Count(s => s.Capturable && Mine(s)) * 10); public int Loads => shipments.Sum(k => k.n); public bool shipAgain; int lot = 1; static readonly int[] Lots = { 1, 5, 10, 20, 50 };

    void TradeMenu()
    {
        var o = new List<(string, Action)>(); string t = "把土產賣到外國，貨船約半天後帶回貨款。行情每天變動。\n日軍仍在時，貨船可能在海上被劫。\n";
        for (int c = 0; c < 4; c++) { t += $"\n{Country[c]}："; for (int g = 0; g < 3; g++) t += $"{Good[g]} {price[c, g] * 100:0}%　"; if (deals[c]) t += "【通商】"; int k = c; o.Add(("與" + Country[c] + "交易", () => CountryMenu(k))); }
        t += $"\n\n航行中貨船：{shipments.Count}　　海上的貨 {Loads}/{LoadMax} 箱（據點越多，能運越多）"; o.Add((shipAgain ? "貨船回來後　自動再出航" : "貨船回來後　停在港口", () => { shipAgain = !shipAgain; TradeMenu(); })); o.Add(("返回", LordMenu)); HUD.Menu("對外貿易", t, o.ToArray());
    }

    void CountryMenu(int c)
    {
        var o = new List<(string, Action)>(); var p = Player.I;
        void Pay(string s, int cost, Action a) => o.Add(($"{s}　{cost} 大洋", () => { if (money < cost) HUD.Toast("大洋不夠"); else { money -= cost; a(); } CountryMenu(c); }));
        for (int g = 0; g < 3; g++) { int k = g; o.Add(($"出口{Good[g]} ×{lot}（預計收回 {Worth(c, g, lot)}）　{GoodCost[g] * lot} 大洋", () => { Export(c, k, lot); CountryMenu(c); })); }
        o.Add(($"每次裝 {lot} 箱", () => { lot = Lots[(Array.IndexOf(Lots, lot) + 1) % Lots.Length]; CountryMenu(c); }));
        if (c == 0) Pay("進口步槍子彈 100 發", 55, () => p.reserve[2] += 100);
        if (c == 1 && gear < 1.45f) Pay("進口德造軍械（全軍傷害 +15%）", 260, () => { gear *= 1.15f; foreach (var n in party) n.dmgMul *= 1.15f; HUD.Toast("部隊換上德造軍械"); });
        if (c == 2) Pay("進口西藥 5 份", 70, () => p.meds += 5);
        if (c == 3) Pay("聘請軍事顧問（全隊體力 +30）", 200, () => { foreach (var n in party) { n.maxHp += 30; n.hp += 30; if (n.hero != null) n.hero.extra += 30; } HUD.Toast("部隊完成整訓"); });
        if (!deals[c]) Pay("簽訂通商條約（每日 +45）", 400, () => { deals[c] = true; HUD.Toast($"與{Country[c]}簽訂通商條約"); });
        if (debt[c] + LoanSize <= LoanMax) o.Add(($"借款 {LoanSize} 大洋（每月利息 {LoanSize * Rate:0}，民心 -12）", () => { Borrow(c); CountryMenu(c); })); if (debt[c] > 0) Pay("還款", Mathf.Min(LoanSize, debt[c]), () => { money += Mathf.Min(LoanSize, debt[c]); Repay(c); });
        o.Add(("返回", TradeMenu)); HUD.Menu("與" + Country[c] + "交易", $"大洋 {money}　　海上的貨 {Loads}/{LoadMax} 箱" + (debt[c] > 0 ? $"　　欠款 {debt[c]}" : ""), o.ToArray());
    }

    int Worth(int c, int g, int n) => Mathf.RoundToInt(GoodCost[g] * price[c, g] * (deals[c] ? 1.15f : 1) * n);
    /// <summary>花錢裝船；海上的貨滿了就裝剩下能裝的。</summary>
    public bool Export(int c, int g, int n)
    {
        n = Mathf.Min(n, LoadMax - Loads); if (n <= 0) { HUD.Toast("貨船都出海了，等一批回來再裝"); return false; } if (money < GoodCost[g] * n) { HUD.Toast("大洋不夠"); return false; }
        money -= GoodCost[g] * n; Ship(c, g, n); return true;
    }
    public void Ship(int c, int g, int n = 1) { shipments.Add(new Shipment { left = 240, value = Worth(c, g, n), c = c, g = g, n = n }); HUD.Toast($"{Good[g]} {n} 箱已裝船運往{Country[c]}"); }

    /// <summary>測試用：海上的貨船馬上到港。</summary>
    public void LandShips() { foreach (var s in shipments) s.left = 0; ShipTick(); }
    void ShipTick()
    {
        for (int i = shipments.Count - 1; i >= 0; i--)
        {
            var s = shipments[i]; if ((s.left -= 1) > 0) continue; shipments.RemoveAt(i);
            if (!defeated[(int)Fac.Japan] && Random.value < .12f) HUD.Toast("壞消息：貨船在海上被日軍劫走了"); else { money += s.value; HUD.Toast($"收到{Country[s.c]}的{Good[s.g]}貨款 {s.value} 大洋"); Sfx.Play("coin", Player.I.transform.position); }
            if (shipAgain && Lord && price[s.c, s.g] >= 1.05f && money >= GoodCost[s.g] * s.n) Export(s.c, s.g, s.n);      // 行情太差就先不出航
        }
    }

    // ============================================================ 外交
    public const string CodexTitle = "資料庫";
    /// <summary>按 I：看任務與局勢，並從這裡進攻、宣戰、和解、投降、管理領地。</summary>
    public void Codex()
    {
        var p = Player.I.transform.position; var o = new List<(string, Action)>(); var foes = Enumerable.Range((int)Fac.Zhi, (int)Fac.Japan - (int)Fac.Zhi + 1).Where(k => !defeated[k] && AtWar(Fac.Player, (Fac)k)).Select(k => Factions.Name[k]).ToList();
        string t = "目標　" + StepText() + "\n任務　" + (Coop.Guest ? Coop.TaskAt.HasValue ? $"{Coop.TaskText}\n　　　獎金 {Coop.TaskPay} 大洋，距離 {Flat(Coop.TaskAt.Value, p):0} 公尺" : "目前沒有，可以找村長或將領接" : quest != Quest.None ? $"{questText}\n　　　獎金 {questReward} 大洋，距離 {Flat(questPos, p):0} 公尺" : "目前沒有，可以找村長或將領接") + (battle != null ? $"\n會戰　{battle.name}（{battle.Who(true)}對{battle.Who(false)}，{battle.Na} 人對 {battle.Nb} 人）" : "")
            + $"\n\n身分　{(Named ? $"{Factions.Name[0]}　{heroName}　" : "")}{Rank}　　等級 {level}　　大洋 {money}　　部隊 {OwnMen}/{PartyMax}　　據點 {Owned}\n收支　每日收入 {Income}，軍餉 {Upkeep}\n交戰中　{(foes.Count > 0 ? string.Join("、", foes) : "無")}";
        o.Add(("進攻、宣戰、和解、投降", () => DiplomacyMenu())); o.Add(($"技能{(points > 0 ? $"　【{points} 點可用】" : "")}", SkillMenu)); o.Add(("部隊", HUD.OpenParty)); if (CanRecall) o.Add(("召回：夥伴、馬、車", RecallMenu)); if (captives.Count > 0) o.Add(($"俘虜的敵將　{captives.Count} 人", CaptivesMenu)); o.Add(("容貌", () => EditFace())); o.Add(("領地、稅收與貿易", () => LordMenu())); if (Named || Owned > 0) o.Add(("名號與旗幟", () => HUD.OpenBrand(false))); o.Add(("世界知識", () => HUD.OpenLore())); o.Add(($"往事　名聲 {KarmaWord(karma)}", PastMenu)); o.Add(("地圖與各地戰報", () => HUD.OpenMap()));
        if (battle != null) o.Add(("前往" + battle.name, () => SetWaypoint(battle.pos))); o.Add(("關閉", null)); HUD.Menu(CodexTitle, t, o.ToArray());
    }

    /// <summary>和解金看玩家等級：兩千起跳，每升一級多五百，最多五萬。</summary>
    public int PeaceCost => Mathf.Min(50000, 1500 + level * 500);
    /// <summary>選一個勢力，再選進攻、宣戰、和解或投降。from：0 從資料庫 1 從大地圖 2 從領地選單。</summary>
    public void DiplomacyMenu(int from = 0)
    {
        var o = new List<(string, Action)>(); string gone = "", later = "";
        for (var x = Fac.Zhi; x <= Fac.Japan; x++)
        {
            var f = x; string n = Factions.Name[(int)f]; if (Asleep(f)) { later += "　" + n; continue; } if (defeated[(int)f]) { gone += "　" + n; continue; }
            o.Add(($"{n}　{State(f)}　據點 {World.Sites.Count(k => k.Capturable && k.owner == f)}　關係 {rel[(int)f]:0}", () => FactionMenu(f, from)));
        }
        Action exit = from == 1 ? () => HUD.OpenMap() : from == 2 ? LordMenu : (Action)Codex; o.Add((from == 1 ? "返回地圖" : "返回", exit));
        HUD.Menu("進攻與外交", $"選一個勢力，再決定進攻、宣戰、和解還是投降。　　大洋 {money}" + (gone != "" ? "\n已覆滅：" + gone.Trim() : "") + (later != "" ? "\n尚未登場：" + later.Trim() : ""), o.ToArray()); HUD.back = exit;
    }

    string State(Fac f) => AtWar(Fac.Player, f) ? "【交戰中】" : allegiance == f ? vassal ? "【你的主公】" : "【你的部隊】" : pact[(int)f] ? "【盟友】" : "【和平】";

    void FactionMenu(Fac f, int from)
    {
        string n = Factions.Name[(int)f]; bool war = AtWar(Fac.Player, f); var o = new List<(string, Action)>(); Action list = () => DiplomacyMenu(from), again = () => FactionMenu(f, from);
        o.Add((war ? "進攻據點" : "宣戰並進攻", () => AttackMenu(f, from)));
        if (!war) o.Add(("宣戰", () => { DeclareWar(f); again(); }));
        else if (f == Fac.Japan) o.Add(("日軍不接受和解或投降，只能在戰場上幫他們換好感", again)); else { o.Add(($"付錢和解　{PeaceCost} 大洋", () => { MakePeace(f); again(); })); o.Add(("投降", () => AskSurrender(f, from))); }
        if (pact[(int)f]) o.Insert(0, ("邀請出兵，一起打敵人", () => JoinMenu(f, again))); if (f != Fac.Japan) o.Add((pact[(int)f] ? "給盟友寫信" : "寫信", () => LetterMenu(f, again))); if (!war) SwearOption(f, o, again); if (allegiance == f && !vassal) o.Add(("離開部隊，自立門戶", () => LeaveMenu(again)));
        o.Add(("返回", list));
        HUD.Menu(n, $"{State(f)}　關係 {rel[(int)f]:0}{(f != Fac.Japan ? "　心情 " + Mood(f) : "")}　據點 {World.Sites.Count(k => k.Capturable && k.owner == f)}\n{Trait.Of(f).note}{(f == Fac.Chuan && saga > 0 ? "\n防區：" + Turfs : "")}\n你有 {money} 大洋、{Heads} 名部下。" + (war ? "" : $"\n\n宣戰後，{n}的軍隊和巡警見到你就會開打" + (allegiance == f ? "，你也等於離開了部隊。" : "。")), o.ToArray()); HUD.back = list;
    }

    void AttackMenu(Fac f, int from)
    {
        var p = Player.I.transform.position; bool lord = Lord; var o = new List<(string, Action)>();
        foreach (var x in World.Sites.Where(k => k.Capturable && k.owner == f).OrderBy(k => Flat(k.Pos, p)))
        {
            var s = x; o.Add(($"{s.name}　{(s.kind == SiteKind.Town ? s.Size == 2 ? "大城" : s.Size == 1 ? "省城" : "小城" : "營寨")}　{GuessText(s, lord)}　距離 {Flat(s.Pos, p):0} 公尺", () =>
            {
                if (lord && battle != null) { HUD.Toast("眼下已有一場大會戰，等它結束再出兵"); AttackMenu(f, from); return; }
                if (lord && money < 300) { HUD.Toast("大洋不夠，調集大軍要 300 大洋"); AttackMenu(f, from); return; }
                if (!AtWar(Fac.Player, f)) DeclareWar(f); if (lord) RaiseArmy(s); else { SetWaypoint(s.Pos); HUD.Toast($"目標{s.name}，已標在地圖上。清空守軍後站在旗下就能佔領"); }
            }));
        }
        o.Add(("返回", () => FactionMenu(f, from))); HUD.Menu("進攻" + Factions.Name[(int)f], lord ? $"調集大軍攻城要 300 大洋，約兩分鐘後開戰。你有 {money} 大洋。" : "你還沒有領地，調不動大軍，要帶自己的部隊去打。\n選好之後會在地圖上標出來。", o.ToArray()); HUD.back = () => FactionMenu(f, from);
    }

    /// <summary>投降時割讓的據點：離對方最近的一座。</summary>
    Site Ceded(Fac f) { var c = CenterOf(f); return World.Sites.Where(k => k.Capturable && k.owner == Fac.Player).OrderBy(k => Flat(k.Pos, c)).FirstOrDefault(); }

    void AskSurrender(Fac f, int from)
    {
        var s = Ceded(f); string n = Factions.Name[(int)f];
        HUD.Menu($"向{n}投降？", $"・交出一半的錢：{money / 2} 大洋\n" + (s != null ? $"・割讓{s.name}給{n}\n" : "") + "・部隊、裝備和物品庫都保留\n・雙方停戰",
            ("投降", () => { Surrender(f); FactionMenu(f, from); }), ("算了", () => FactionMenu(f, from))); HUD.back = () => FactionMenu(f, from);
    }

    public void Surrender(Fac f)
    {
        if (!AtWar(Fac.Player, f) || f == Fac.Japan) return; var s = Ceded(f); int m = money / 2; money -= m;
        if (battle != null && (battle.a == Fac.Player && battle.b == f || battle.b == Fac.Player && battle.a == f)) FinishBattle(battle, -1);
        if (s != null) { why = $"{s.name}割讓給{Factions.Name[(int)f]}"; Capture(s, f); why = null; } Truce(f); HUD.Toast($"你向{Factions.Name[(int)f]}投降，交出 {m} 大洋" + (s != null ? $"，割讓{s.name}" : "")); Sfx.Play("gong", Player.I.transform.position, .6f);
    }

    void Truce(Fac f) { rel[(int)f] = 0; declared[(int)f] = false; foreach (var a in Actor.All) if (a is Npc m && m.fac == f) { m.angry = false; if (m.target is Player || m.target && m.target.fac == Fac.Player) m.target = null; } }
    public void MakePeace(Fac f)
    {
        if (f == Fac.Japan) { HUD.Toast("日軍不接受和解，只能在戰場上幫他們換好感"); return; }
        if (money < PeaceCost) { HUD.Toast($"大洋不夠，議和要 {PeaceCost} 大洋"); return; }
        money -= PeaceCost; if (battle != null && (battle.a == Fac.Player && battle.b == f || battle.b == Fac.Player && battle.a == f)) FinishBattle(battle, -1); Truce(f); HUD.Toast($"與{Factions.Name[(int)f]}停戰，付出 {PeaceCost} 大洋"); Sfx.Play("coin", Player.I.transform.position);
    }
    // ============================================================ 世界爭霸（消滅境內各國後開放）
    public int army = 100;
    public readonly Power[] Powers =
    {
        new Power { name = "南洋諸邦", str = 120 }, new Power { name = "日本本土", str = 300 },
        new Power { name = "法蘭西", str = 260 }, new Power { name = "大英帝國", str = 340 }, new Power { name = "蘇維埃聯邦", str = 380 }, new Power { name = "美利堅", str = 420 }
    };

    void CheckUnified()
    {
        if (unified) return; for (var f = Fac.Zhi; f <= Fac.Japan; f++) if (World.Sites.Any(s => s.Capturable && s.owner == f)) return;
        if (Owned == 0) return;
        unified = true; army += Heads * 4;
        HUD.Menu("一統天下諸侯", "全境各國都升起你的旗幟，各路殘軍改編為你的國軍。\n\n天下的目光開始投向這裡。\n按 L 進入「天下大勢」，以出兵或結盟讓世界列強承認你。", ("放眼天下", null), ("回頭看看這一路", () => Fate(0)));
    }

    static float WinChance(int a, int b) => Mathf.Clamp(a / (b * 1.6f), .05f, .95f);

    void WorldMenu()
    {
        var o = new List<(string, Action)>(); string t = $"國軍實力 {army}　大洋 {money}\n";
        o.Add(("擴充國軍 +40　150 大洋", () => { if (money < 150) HUD.Toast("大洋不夠"); else { money -= 150; army += 40; } WorldMenu(); }));
        foreach (var x in Powers)
        {
            var p = x; t += $"\n{p.name}　實力 {p.str}　{new[] { "未歸附", "同盟", "臣服" }[p.state]}";
            if (p.state != 0) continue;
            o.Add(($"出兵{p.name}（勝算 {WinChance(army, p.str) * 100:0}%）", () => { Expedition(p, Random.value); if (!worldLeader) WorldMenu(); }));
            o.Add(($"與{p.name}結盟　{p.str * 3} 大洋", () => { if (money < p.str * 3) HUD.Toast("大洋不夠"); else { money -= p.str * 3; p.state = 1; CheckWorld(); } if (!worldLeader) WorldMenu(); }));
        }
        o.Add(("返回", LordMenu)); HUD.Menu("天下大勢", t, o.ToArray());
    }

    public bool Expedition(Power p, float roll)
    {
        bool win = roll < WinChance(army, p.str);
        if (win) { p.state = 2; army = Mathf.RoundToInt(army * .88f) + p.str / 4; money += p.str; HUD.Toast($"遠征大捷！{p.name}臣服，賠款 {p.str} 大洋"); CheckWorld(); }
        else { army = Mathf.RoundToInt(army * .6f); HUD.Toast($"遠征{p.name}失利，折損四成兵力"); }
        return win;
    }

    void CheckWorld()
    {
        if (worldLeader || Powers.Any(p => p.state == 0)) return;
        worldLeader = true; Sfx.Play("gong", Player.I.transform.position);
        HUD.Menu("世界的領導者", $"從一匹馬、一把刀開始，你走到了世界之巔。\n\n{Chronicle.Date(day)}　歷時 {day} 個月　擊倒 {kills} 人\n結盟 {Powers.Count(p => p.state == 1)} 國　臣服 {Powers.Count(p => p.state == 2)} 國", ("繼續遊玩", null), ("離開遊戲", () => Application.Quit()));
    }
}
