using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum Role { None, Merchant, Stable, Chief, Officer, Elder, Keeper, Hero, Dealer, Porter }

/// <summary>NPC：平民、駐軍、行軍隊伍、巡警、玩家部下共用一套行為。</summary>
public partial class Npc : Actor
{
    public Role role; public Bunker bunker; public Site site; public Vector3 home; public float wander = 8;
    public Vector3? march; public bool follower, squad, questTarget, angry, legend; public string title; public Site homeSite; public Hero hero;
    public Actor target;
    NavMeshAgent ag; HorseRig horse; Transform horseBody; float horseHp, think, shot, reload, fleeUntil, bob, seen, talk; int ammo; Vector3 fleeFrom;
    Renderer[] rends; public float goredAt;
    public override bool Mounted => horse != null; protected override bool Reloading => reload > 0;

    bool shaded = true; static int made; readonly int slotId = made++;
    public bool neutral, elite, ally; public Battle battle; public Fac origin; public int kind; public float speedMul = 1; int burst; public SiegeGate gate; public int slot; public bool onWall, posting; readonly List<Vector3> climb = new List<Vector3>(); float climbWait; Vector3 postAt, postDir; List<GameObject> band; public Army army; public Component errand; public float errandUntil, leaveAt, palUntil; public Vector3 leaveTo; public bool routed; public Horse led; public readonly List<int> haul = new List<int>();
    public int[] unit; public Site post; public float reloadMul = 1;      // 士兵的經驗紀錄（見 Party.cs）、駐守的村莊
    readonly List<GameObject> kit = new List<GameObject>(); Mesh ownHead;

    /// <summary>換武器並裝滿子彈。</summary>
    public void Arm(Weapon x) { Equip(x); ammo = x != null ? x.mag : 0; reload = 0; rends = GetComponentsInChildren<Renderer>(); }

    /// <summary>夥伴穿戴的外觀；戴上帽子時換成沒有帽子的頭，兩頂才不會疊在一起。</summary>
    public void Dress(int[] worn, bool woman)
    {
        if (look) { look.Wear(worn, false); Art.SetLayer(gameObject, Art.ActorLayer); rends = GetComponentsInChildren<Renderer>(); return; }
        if (suit) return; foreach (var g in kit) Destroy(g); kit.Clear(); var head = rig.bone[Rig.Head].GetComponent<MeshFilter>(); if (!ownHead) ownHead = head.sharedMesh;
        foreach (int k in worn) if (k >= 0) kit.AddRange(Attach("Gear" + Gear.Shape(k)));
        bool hat = worn[0] >= 0; head.sharedMesh = hat ? global::Face.Source("HeadBald", "Head").sharedMesh : ownHead; if (hat) kit.AddRange(Attach(woman ? "Hair4" : "Hair1"));
        rends = GetComponentsInChildren<Renderer>();
    }

    public static Npc Make(string model, Fac f, Vector3 pos, Weapon w, bool mounted = false, string coat = null, bool own = false)
    {
        if (!World.OnNav(pos, 12, out pos)) World.OnNav(pos, 40, out pos);
        var go = new GameObject(model); go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, Random.value * 360, 0));
        var n = go.AddComponent<Npc>();
        n.Setup(model, f, w, own ? Web.Phone ? -1 : -2 : Uniform.Of(model, f)); if (own) n.Become(null);      // own：夥伴、高手、商隊有自己的臉
        n.home = pos; n.ammo = w != null ? w.mag : 0;
        n.ag = go.AddComponent<NavMeshAgent>();
        n.ag.radius = .4f; n.ag.height = 1.9f; n.ag.acceleration = 14; n.ag.angularSpeed = 400; n.ag.updateRotation = false; n.ag.stoppingDistance = .4f;
        n.ag.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance; n.ag.avoidancePriority = Random.Range(30, 70);
        if (mounted) n.Mount(coat ?? Horse.AnyCoat);
        n.rends = go.GetComponentsInChildren<Renderer>(); n.Band();
        n.think = Random.value * .4f;
        return n;
    }

    /// <summary>左臂的臂章，顏色就是所屬派系；加入玩家後換成義軍的橘色。</summary>
    public void Band()
    {
        if (suit) { if (suit.Kind >= 0) suit.Wear(fac); return; }
        if (fac > Fac.Bandit || fac == Fac.Bandit) return;
        if (band == null) { band = Attach("Armband"); rends = GetComponentsInChildren<Renderer>(); }
        foreach (var b in band) if (b) Art.Tint(b, Factions.Color[(int)fac] * .8f);
    }

    public bool aboard, below;      // below：甲板站不下，待在船艙裡
    /// <summary>上船：站在甲板的位置上，跟著船走。</summary>
    public void Aboard(Transform ship, Vector3 at, bool hold = false) { aboard = true; below = hold; target = null; march = null; aiming = blocking = false; wind = -1; ag.enabled = false; ag.baseOffset = 0; hitbox.enabled = false; velocity = Vector3.zero; transform.SetParent(ship); transform.localPosition = at; transform.localRotation = Quaternion.identity; }
    public void Ashore(Vector3 at) { transform.SetParent(null); transform.SetPositionAndRotation(at, Quaternion.Euler(0, transform.eulerAngles.y, 0)); ag.enabled = true; ag.Warp(at); hitbox.enabled = !dead; aboard = below = false; }

    /// <summary>站上城牆：牆頂沒有導航網格，守在原地射擊。</summary>
    public void Post(Vector3 p, int k, Vector3 face, bool now = true)
    {
        if (Mounted) { DestroyImmediate(horseBody.gameObject); horse = null; horseBody = null; seated = false; hitbox.height = 1.85f; hitbox.center = Vector3.up * .93f; hitbox.radius = .36f; body.localPosition = Vector3.zero; ag.radius = .4f; ag.acceleration = 14; rends = GetComponentsInChildren<Renderer>(); }      // 馬留在城下
        if (w == null || w.kind != 2 || w.flame) { Equip(Weapon.Rifle); ammo = w.mag; rends = GetComponentsInChildren<Renderer>(); }
        slot = k; march = null; target = null; wallSite = null; postAt = p; postDir = face; if (!now) { posting = true; return; }
        ag.baseOffset = 0; ag.enabled = false; transform.SetPositionAndRotation(p, Quaternion.LookRotation(face)); onWall = true; home = p;
    }

    float Lateral(Vector3 p) => Vector3.Dot(p - PostSite.Pos, Vector3.Cross(Vector3.up, postDir));
    /// <summary>城門破了，走石階下來巷戰。</summary>
    public void Unpost(Vector3 dir, float delay)
    {
        posting = false; target = null; if (!onWall) return; var way = Game.StairWay(PostSite, postDir, Lateral(transform.position)); int from = climb.Count == 0 ? 0 : climb.Count > 3 ? 3 : climb.Count > 1 ? 1 : 0; climb.Clear(); for (int i = from; i < way.Length; i++) climb.Add(way[i]); climbWait = delay * 2; postAt = way[way.Length - 1]; home = postAt; down = true;
    }
    bool down; public bool Climbing => climb.Count > 0;

    void ClimbStep(float dt)
    {
        aiming = blocking = false; wind = -1; if ((climbWait -= dt) > 0) { Animate(0, dt); return; }
        var d = climb[0] - transform.position; float sp = Mathf.Abs(d.y) > new Vector2(d.x, d.z).magnitude * 1.5f ? storm ? 3.4f : 2.4f : 3.8f, m = sp * dt; if (d.magnitude <= m) { transform.position = climb[0]; climb.RemoveAt(0); } else transform.position += d.normalized * m; velocity = d.normalized * 3.8f; Face(d, dt); Animate(3.8f, dt);
        if (climb.Count > 0) return; velocity = Vector3.zero;
        if (down) { down = onWall = false; wallSite = null; ag.enabled = true; if (World.OnNav(transform.position, 4, out var p)) ag.Warp(p); Saddle(); } else { home = postAt; transform.rotation = Quaternion.LookRotation(postDir); }
    }

    /// <summary>補上城牆：先跑到階底，再一級一級走上去。</summary>
    void GoPost()
    {
        target = null; var s = PostSite; if (Crew ? !Game.I.WallSpot(this).HasValue || Game.I.rampSite != wallSite || Game.I.rampDir != postDir : s == null || !Game.I.Shut) { posting = false; wallSite = null; return; } if (Crew && Time.time - wallTry > 30) { posting = false; wallSite = null; wallBan = Time.time + 25; return; }      // 走不到石階就算了
        var way = Game.StairWay(s, postDir, Lateral(postAt)); var foot = way[way.Length - 1];
        if (Game.WallGap(s, postDir, Lateral(way[0]), Lateral(postAt))) { posting = false; wallSite = null; return; }
        if (Flat2(foot - transform.position) > 2.2f) { Go(foot, 4.6f); return; }
        if (Crew && Mounted) Park(); posting = false; onWall = true; down = false; ag.baseOffset = 0; ag.enabled = false; climb.Clear(); for (int i = way.Length - 1; i >= 0; i--) climb.Add(way[i]); climb.Add(postAt); climbWait = 0;
    }
    static float Flat2(Vector3 d) { d.y = 0; return d.magnitude; }

    /// <summary>城門關著時：走到位置上，用槍打門、用刀砍門。</summary>
    void GateWork(float dt)
    {
        blocking = false; shot -= dt; var p = gate.Spot(slot, w); var to = gate.transform.position - transform.position; to.y = 0; float d = Vector3.Distance(new Vector3(p.x, transform.position.y, p.z), transform.position);
        bool there = d < (w.ranged ? 4 : 1.2f) || !w.ranged && to.magnitude < 4;
        if (d > 1.2f) Go(p, Mounted ? 7 : 4.6f); else Halt();
        if (reload > 0) { reload -= dt; aiming = false; if (reload <= 0) ammo = w.mag; }
        if (!there) { aiming = false; wind = -1; if (velocity.sqrMagnitude > .1f) Face(velocity, dt); return; }
        Face(to, dt); aimPitch = 0;
        if (!w.ranged) { if (wind >= 0) { if (wind > .5f) Release(); } else if (shot <= 0) { StartWind(2); shot = Random.Range(1, 1.7f); } return; }
        if (reload > 0) return; Halt(); aiming = true; if (shot > 0) return;
        shot = w.auto && ++burst % 5 != 0 ? w.rate * 1.2f : (w.auto ? .7f : w.rate) * Random.Range(1.5f, 2.6f) + .4f; Fire(gate.AimAt, .4f); if (--ammo <= 0) reload = w.reload * reloadMul;
    }

    /// <summary>測試用：這個人現在在做什麼。</summary>
    public float robbed = -9999; public const float Poor = 600; public bool Broke => Time.time - robbed < Poor;
    public string Doing => $"{(follower ? "部下" : "")}{w?.name} 血{hp:0} 位置{transform.position.x:0}/{transform.position.y:0.0}/{transform.position.z:0} 目標{(target ? $"{(target is Player ? "玩家" : target is Npc tn && tn.follower ? "部下" : "士兵")}高差{target.transform.position.y - transform.position.y:0.0} {Vector3.Distance(target.transform.position, transform.position):0}m 看得到{See(target)}" : "無")} 走{velocity.magnitude:0.0} 導航{(ag.enabled ? ag.isOnNavMesh + "/" + ag.pathStatus + "/剩" + (ag.isOnNavMesh ? ag.remainingDistance : -1).ToString("0") : "關")} 行軍{(march.HasValue ? Vector3.Distance(march.Value, transform.position).ToString("0") : "無")} 換彈{reload:0.0} 騎馬{Mounted}";
    bool High(Actor a) => a.transform.position.y - transform.position.y > 3 && (a is Npc n ? n.onWall : !NavMesh.SamplePosition(a.transform.position, out _, 2, NavMesh.AllAreas));      // 在城牆上，刀槍搆不著；山坡上的人走得到，不算

    void Mount(string coat)
    {
        Coat = coat;
        horseBody = Art.Spawn(coat, transform.position, transform.eulerAngles.y, transform).transform;
        Art.SetLayer(horseBody.gameObject, Art.ActorLayer);
        horse = new HorseRig(horseBody); horseHp = 130; seated = true;
        hitbox.height = 2.7f; hitbox.center = Vector3.up * 1.35f; hitbox.radius = .5f;
        ag.radius = .7f; ag.acceleration = 7;
        body.localPosition = Vector3.up * .62f;
    }

    void Unhorse(bool horseDies)
    {
        var p = horseBody.position; float y = transform.eulerAngles.y;
        Destroy(horseBody.gameObject); horse = null; horseBody = null; seated = false;
        hitbox.height = 1.85f; hitbox.center = Vector3.up * .93f; hitbox.radius = .36f;
        body.localPosition = Vector3.zero; ag.radius = .4f; ag.acceleration = 14;
        var own = mountId > 0 ? Game.I.SteedOf(mountId) : null; mountId = 0; mountMul = 1; if (own != null && !horseDies) { if (own.state == Steed.Out) own.state = Steed.Home; rends = GetComponentsInChildren<Renderer>(); return; } if (own != null) Game.I.SteedDown(own);      // 馬廄的馬不會留在戰場上
        var h = Horse.Make(p, y, false); h.loose = true;
        if (horseDies) h.Damage(999, null);
        if (horseDies && fac == Fac.Player && !net && (own == null || hero != null && hero.mounted)) { RideAt = Time.time + Random.Range(RideMin, RideMax); if (Time.time > lostT) { lostT = Time.time + 300; HUD.Toast("弟兄的馬倒了，過幾分鐘會再牽一匹回來"); } }
        rends = GetComponentsInChildren<Renderer>();
    }

    // 自己的騎兵失去馬以後，3～5 分鐘再騎上同樣毛色的馬
    public const float RideMin = 180, RideMax = 300; public float RideAt; static float lostT, backT;
    void RideBack()
    {
        if (fac != Fac.Player || Mounted) { RideAt = 0; return; }
        if (onWall || posting || lad || parked || dug.HasValue || !ag.enabled || !ag.isOnNavMesh || Game.I.IsCarrier(this) || target && !target.dead && (target.transform.position - transform.position).sqrMagnitude < 15 * 15) { RideAt = Time.time + 2; return; }      // 正在爬牆、蹲壕溝或貼身打，等一下再上馬
        RideAt = 0; if (suit) SetKneel(false); Mount(Coat ?? Horse.AnyCoat); rends = GetComponentsInChildren<Renderer>(); foreach (var r in rends) if (r) r.enabled = visible;
        if (Time.time > backT) { backT = Time.time + 20; HUD.Toast("弟兄的馬回來了"); }
    }

    public override void Damage(float d, Actor from, Vector3 point, Vector3 dir)
    {
        if (net) { if (!dead) Coop.Hit(this, d, from, point, dir); return; }
        if (spared && from != null && from.fac == Fac.Player) return;
        if (dead || ally && from is Player && !Game.I.Betray(this)) return;      // 會戰中不會誤傷友軍
        if (from is Player && !duel && !angry && fac != Fac.Player && Game.I.allegiance == fac) return;      // 從軍時打不傷自己部隊的人，也不會被逐出
        if (Game.I.IsCarrier(this)) d *= .3f;      // 救你的人咬著牙撐住，不會一碰就倒
        if (duel && from is Player dp) { if (dp.w != null && dp.w.ranged) { Game.I.DuelOver(false, "比武不能開槍"); return; } if (d >= hp - maxHp * .2f) { Game.I.DuelOver(true, ""); return; } }
        if (from != null && from.fac == Fac.Player && from != this) Game.I.OnPlayerSideHit(this, from is Player, d >= hp);
        if (from != null) Flanked(from); if (from != null && from != this && !Fleeing && Game.Hostile(this, from) && (w != null && w.ranged || !High(from))) target = from;
        if (fac == Fac.Civil && !legend) Flee(from ? from.transform.position : point);
        if (FuelHit(from, point, dir)) d = 9999;
        if (Mounted && point.y < transform.position.y + 1.45f)
        {
            horseHp -= d; Sfx.Play("hit", point, .7f);
            if (horseHp <= 0) { Unhorse(true); base.Damage(15, from, Chest, dir); }
            return;
        }
        base.Damage(d, from, point, dir);
    }

    protected override void Die(Actor from)
    {
        if (suit) SetKneel(false);
        if (Mounted) Unhorse(false); if (parked) { var q = parked.position; Destroy(parked.gameObject); parked = null; Horse.Make(q, 0, false).loose = true; }
        if (ag.enabled) ag.enabled = false;
        if (site != null) site.garrison.Remove(this);
        Game.I.OnKill(this, from);
        Destroy(gameObject, 14);
    }

    public void Flee(Vector3 from) { fleeFrom = from; fleeUntil = Time.time + 9; think = 0; }

    Vector3 goal; float safeT; public static bool oldFeet;      // 測試用：用舊的貼地方式
    /// <summary>腳貼著看得到的地面。沙丘很陡的地方，走路用的面和地面可以差好幾公尺，要一路補到貼地。</summary>
    void Feel()
    {
        var p = transform.position; bool near = Physics.Raycast(p + Vector3.up, Vector3.down, out var gr, 3, Art.StaticMask); if (!near && (oldFeet || !Physics.Raycast(p + Vector3.up * 5, Vector3.down, out gr, 12, Art.StaticMask) || gr.collider.name != "Ground")) return;
        float to = ag.baseOffset + (gr.point.y - p.y) * .6f; if (to < -1 || to > .6f) to = !oldFeet && gr.collider.name == "Ground" ? Mathf.Clamp(to, -5, 5) : Mathf.Clamp(to, -1, .6f); ag.baseOffset = to;
    }
    void Go(Vector3 p, float speed)
    {
        if (!ag.enabled || !ag.isOnNavMesh) return;
        if (InGap()) return; ag.speed = speed * speedMul * Snag * (Mounted ? mountMul : 1); ag.isStopped = false;
        if ((goal - p).sqrMagnitude > .6f || !ag.hasPath && !ag.pathPending) { goal = p; ag.SetDestination(p); }      // 不能拿 ag.destination 來比：只算出半條路時它會變成半路的點，結果每次都重算
    }
    void Halt() { if (ag.enabled && ag.isOnNavMesh && !InGap()) ag.isStopped = true; }
    /// <summary>正在穿過城牆缺口：先走完再說，停在中間會堵住後面的人。</summary>
    bool InGap() { if (!ag.isOnOffMeshLink) return false; ag.isStopped = false; ag.speed = Mathf.Max(ag.speed, 4.5f); return true; }

    bool See(Actor a) => !Physics.Linecast(Chest + Vector3.up * .3f, a.Chest, Art.StaticMask);

    Actor Search(float range)
    {
        Actor best = null; float bd = range;
        foreach (var a in All)
        {
            if (a == this || a.dead || a is Npc s && s.aboard || a is Player u && (u.boat || u.Safe) || !Game.Hostile(this, a) || leaveAt > 0 && a is Npc rt && rt.routed || High(a) && (w == null || !w.ranged)) continue;
            float d = Vector3.Distance(a.transform.position, transform.position) * (a.fac == Fac.Civil ? 2 : 1) * (a == target ? .75f : 1) * (a is Npc cr && Game.I.IsCarrier(cr) ? 1.7f : 1);
            if (d < bd && (d < 9 && !Game.I.Shut && !onWall || See(a))) { bd = d; best = a; }
        }
        return best;
    }

    public void JumpTo(Vector3 p) { if (World.OnNav(p, 8, out p)) ag.Warp(p); }

    public void GiveParasol()
    {
        var p = Art.Spawn("Parasol", body.position, 0, suit ? suit.Back : rig.bone[Rig.Torso]); p.transform.position = body.TransformPoint(new Vector3(-.34f, .55f, .1f)); p.transform.rotation = body.rotation;
        Art.SetLayer(p, Art.ActorLayer); rends = GetComponentsInChildren<Renderer>();
    }

    void Think()
    {
        think = Random.Range(.3f, .5f); if (StormThink()) return; if (posting) { GoPost(); return; } if (RoutThink()) return; if (WallThink()) return; if (SapperThink() || GunThink()) return;
        var pl = Player.I;
        if (legend && angry && Vector3.Distance(pl.transform.position, transform.position) > (w != null && w.lob ? 170 : 110)) { angry = false; target = null; hp = maxHp; }   // 跑遠了就不追究
        if (captive > 0) { CaptiveThink(); return; }
        if (Game.I.IsCarrier(this)) { CarryThink(); return; }
        if (fac == Fac.Civil && !(legend && angry))
        {
            if (Time.time < fleeUntil)
            {
                var d = transform.position - fleeFrom; d.y = 0;
                if (World.OnNav(transform.position + (d.normalized + Random.insideUnitSphere * .5f) * 12, 8, out var p)) Go(p, 5.4f);
            }
            else if (role != Role.None) { if ((transform.position - home).magnitude > 1.5f) Go(home, 1.7f); }
            else Wander();
            return;
        }
        if (fac == Fac.Police && !pl.dead && homeSite != null && Game.I.Juris == homeSite.owner && Game.I.Stars > 0)
        {
            float d = Vector3.Distance(pl.transform.position, transform.position);
            if (!pl.dead && d < 50 && See(pl)) { Game.I.lastSeen = Time.time; Game.I.lastSeenPos = pl.transform.position; if (Time.time - seen > 12) { seen = Time.time; Sfx.Play("whistle", transform.position); } }
            target = !pl.dead && d < 130 && Time.time - Game.I.lastSeen < 3 ? pl : null;
            if (target) return;
            if (d < 170)                                                          // 跟丟了：只會到最後看見你的地方搜索
            {
                if ((!ag.hasPath || ag.remainingDistance < 2) && World.OnNav(Game.I.lastSeenPos + Random.insideUnitSphere * 16, 8, out var sp)) Go(sp, 4);
                return;
            }
        }
        if (gate && Game.I.Shut) { target = Search(w.ranged && slot % 2 == 1 ? 40 : 7); return; }      // 一半的槍手壓制城牆，其他人打門
        if (follower && Game.I.InRing) { target = Search(36); if (!target) Halt(); return; } if (follower) { Game.I.Regroup(); if (Marching(Ord)) return; } if (pal && PalMarch()) return; if (DugThink()) return;
        float range = onWall ? 48 : legend ? 60 : pal ? PalRange : follower ? (Ord == 2 ? 70 : Ord == 0 ? 26 : Ord == Game.Guard ? 18 : 45) : squad ? 42 : 36; if (follower && Game.I.Down) range = Mathf.Max(range, 45);      // 你倒下時弟兄們主動擋住追兵
        if (!onWall && !legend) range *= Sight;
        if (target && (target.dead || !Game.Hostile(this, target) || Vector3.Distance(target.transform.position, transform.position) > range * 1.6f)) target = null;
        target = Search(range);
        if (target) { errand = null; return; }
        if (onWall && follower) return; if (dug.HasValue) { Halt(); return; }
        if (errand)      // 清理戰場
        {
            var at = errand.transform.position; if (errand is Horse eh && (eh.owned || eh.rider || eh.dead || eh.led)) { errand = null; return; }
            if (new Vector2(at.x - transform.position.x, at.z - transform.position.z).magnitude < (errand is Horse ? 2.6f : 1.8f)) { Halt(); Game.I.Collect(this); return; }
            if (Time.time > errandUntil || !World.OnNav(at, 4, out var ep)) { if (errand is Pickup ek) ek.calm = -60; else ((Horse)errand).calm = -60; errand = null; return; }
            Go(ep, 3); return;
        }
        if (pal) { PalMove(); return; } if (leaveAt > 0 && Time.time > leaveAt) { leaveAt = 0; march = leaveTo; }
        if (follower)
        {
            if (Captain()) return;
            int om = Ord; var post = Game.I.Post(this, om); if (post.HasValue) ToPost(post.Value);
            else if (om == 0)
            {
                int k = Game.I.party.IndexOf(this);
                var t = pl.transform; int wide = Game.Wide(Game.I.party.Count); var slot = pl.transform.position - t.forward * (3 + k / wide * 2.2f) + t.right * ((k % wide - (wide - 1) / 2f) * 2);
                float d = Vector3.Distance(slot, transform.position);
                if (d > 85 && World.OnNav(pl.transform.position - pl.CamForward * 22, 10, out var tp)) { ag.Warp(tp); return; }
                if (d > 1.6f && World.OnNav(slot, 4, out var s)) Go(s, d > 14 ? (Mounted ? 13 : 7.5f) : d > 5 ? 5 : 2.6f); else Halt();
            }
            else Halt();
        }
        else if (march.HasValue)
        {
            if (Vector3.Distance(march.Value, transform.position) > 5) Go(march.Value, Mounted ? 6 : 3.4f);
            else { home = march.Value; march = null; wander = 10; }
        }
        else Wander();
    }

    void Wander()
    {
        if (ag.isOnNavMesh && ag.hasPath && ag.remainingDistance > .8f && !ag.isStopped) return;
        if (Random.value < .06f && World.OnNav(home + Random.insideUnitSphere * wander, 4, out var p)) Go(p, 1.5f);
    }

    bool wantKneel; float standT;
    /// <summary>跪姿：空地上停下來開槍、換彈時蹲低，目標變小。看不到敵人就站起來。</summary>
    bool MayKneel => suit && suit.CanKneel && !Mounted && !dug.HasValue && !onWall && !posting && !High(target) && w.kind == 2 && !w.flame && !w.lob && !aboard && Time.time > standT && (w.Heavy || GetInstanceID() % 5 != 0);
    void SetKneel(bool on)
    {
        if (on == kneel) return; kneel = on; suit.Kneel = on; hitbox.height = on ? 1.32f : 1.85f; hitbox.center = Vector3.up * (on ? .66f : .93f);
    }

    void Combat(float dt)
    {
        var to = target.Chest - Chest; float d = new Vector2(to.x, to.z).magnitude;
        Face(to, dt);
        aimPitch = -Mathf.Asin(Mathf.Clamp(to.normalized.y, -.9f, .9f)) * Mathf.Rad2Deg;
        shot -= dt;
        bool hold = dug.HasValue || follower && (Ord == Game.Hold || Ord == Game.GoTo) || pal && (palMode == Game.Hold || palMode == Game.GoTo);
        if (w.ranged && follower && Ord == Game.Charge && d > 9 && Game.I.Way(this) is Vector3 way) { aiming = false; wantKneel = false; if (reload > 0 && (reload -= dt) <= 0) ammo = w.mag; Go(way, Mounted ? 9 : 5.2f); return; }      // 城門開了又下令衝鋒：先衝進城再打
        if (w.ranged)
        {
            bool run = TakeCover(dt, hold); if (reload > 0) { reload -= dt; aiming = false; if (reload <= 0) ammo = w.mag; if (!run) { Halt(); wantKneel = MayKneel; } return; } if (run) return;
            float best = w.flame ? 11 : w.lob ? 55 : onWall ? 46 : High(target) ? 34 : w.pellets > 1 ? 15 : w.auto && w.range < 100 ? 24 : w.kind == 2 ? 34 : 17;
            bool see = d < best && See(target);
            if (!see && kneel) { standT = Time.time + 5; return; }      // 蹲著看不到：先站起來再看一次
            if (!see) { aiming = false; if (High(target)) { if (gate && Game.I.Shut) Go(gate.Spot(slot, w), Mounted ? 9 : 4.6f); else Halt(); } else if (!hold) Go(target is Npc tb && tb.bunker ? tb.bunker.Near(transform.position) : target.transform.position, Mounted ? 9 : 4.6f); return; }
            Halt(); aiming = true; wantKneel = d > 12 && MayKneel;
            if (shot > 0) return;
            shot = w.auto && ++burst % 5 != 0 ? w.rate * 1.2f : ((w.auto ? .7f : w.rate) * Random.Range(1.5f, 2.6f) + .4f) * (legend ? .4f : fac == Fac.Japan && target is Player ? .75f : 1); if (w.flame) shot = w.rate;      // 連發槍打短點射
            float miss = 1.1f + d * .045f + target.velocity.magnitude * .28f; if (w.auto) miss *= 1.3f; if (onWall) miss *= follower ? 1.1f : 1.7f; else if (High(target)) miss *= .6f; miss *= AimMood; if (Game.I.Smoked(target)) miss *= 2.6f; if (target is Npc up && up.storm && up.Climbing) miss *= 1.8f;      // 爬梯的人有城下的弟兄壓著對面打      // 居高臨下射得急，攻方有時間瞄準垛口
            Fire(target.Chest + Vector3.down * .15f, miss, station ? station.Muzzle(target.Chest) : null);
            if (--ammo <= 0) reload = w.reload * reloadMul;
            return;
        }
        float reach = w.reach + (Mounted ? .6f : -.15f);
        if (d > reach) { if (!hold || d < 7) Go(target.transform.position, Mounted ? 10 : legend ? 6.8f : 4.9f); } else if (!Mounted) Halt();
        if (wind >= 0) { if (wind > (legend ? .2f : .55f)) Release(); }
        else if (d < reach + 1.2f && shot <= 0)
        {
            if (Random.value < .35f) { blocking = true; shot = Random.Range(.5f, 1.1f); }
            else { blocking = false; StartWind(Random.Range(0, w.pole ? 4 : 3)); if (w.pole) atkDir = 3; shot = Random.Range(.9f, 1.7f) * (legend ? .3f : 1); }
        }
    }

    void Face(Vector3 d, float dt)
    {
        d.y = 0;
        if (d.sqrMagnitude > .02f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), dt * (Mounted ? 170 : 400));
    }

    void Update()
    {
        float dt = Time.deltaTime;
        float cd = (Camera.main.transform.position - transform.position).sqrMagnitude;
        bool vis = cd < 170 * 170 && !below;
        if (vis != visible) { visible = vis; foreach (var r in rends) if (r) r.enabled = vis; }
        bool shade = cd < (All.Count > 120 ? 38 * 38 : 110 * 110); if (shade != shaded) { shaded = shade; foreach (var r in rends) if (r) r.shadowCastingMode = shade ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; }      // 人多時遠處的人不算影子
        if (net) { NetTick(dt); return; }
        PushTick(dt); if (dead) { FlyTick(dt); if (vis) Animate(0, dt); return; }
        if (aboard) { if (vis) Animate(0, dt); return; }
        if (climb.Count > 0) { ClimbStep(dt); return; }
        if (RideAt > 0 && Time.time >= RideAt) RideBack();
        if ((think -= dt) <= 0) Think(); if (Game.I.IsCarrier(this)) { target = null; think = Mathf.Min(think, .12f); } else DashEnd();
        velocity = !ag.enabled ? Vector3.zero : ag.isOnOffMeshLink ? (ag.currentOffMeshLinkData.endPos - transform.position).normalized * ag.speed : ag.velocity; wantKneel = false;
        if (lad && LadWork(dt)) { }
        else if (!posting && target && !target.dead && w != null && (fac != Fac.Civil || legend)) Combat(dt);
        else if (gate && Game.I.Shut && w != null) GateWork(dt);
        else
        {
            target = null; aiming = blocking = false; wind = -1;
            if (velocity.sqrMagnitude > .1f) Face(velocity, dt);
            else if (role != Role.None && Vector3.Distance(Player.I.transform.position, transform.position) < 5) Face(Player.I.transform.position - transform.position, dt);
            if (hp < maxHp) hp += dt * 1.5f;
        }
        if (suit && !dead) { SetKneel(wantKneel && !Mounted && velocity.sqrMagnitude < .3f); suit.Low = target && !Mounted; }
        if (w != null) TickMelee(dt, transform.forward); HeroBomb(dt);
        if (Time.time > safeT) { safeT = Time.time + 1.5f + Random.value; if (ag.enabled && !InGap()) { var q = transform.position; q.y = World.H(q.x, q.z); if ((!ag.isOnNavMesh || transform.position.y < q.y - 1.8f) && (World.OnNav(q, 12, out var up) || World.OnNav(q, 40, out up))) { ag.baseOffset = 0; ag.Warp(up); } } }      // 埋在地下或卡在不能走的地方，拉回地面
        if (!vis) return;
        // 導航網格是粗略近似，會比地面高；把腳貼回真正的地面
        if (ag.enabled && (cd < 400 || (Time.frameCount + slotId) % 4 == 0)) Feel();
        float spd = velocity.magnitude;
        if (Mounted)
        {
            bob = horse.Gait(spd, dt, transform.position);
            horseBody.localPosition = Vector3.zero; body.localPosition = Vector3.up * (.62f + bob);
        }
        Animate(Mounted ? 0 : spd, dt);
    }
}
