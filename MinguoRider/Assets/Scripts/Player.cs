using System.Collections.Generic;
using UnityEngine;

/// <summary>玩家：步行、騎馬、開車、近戰、射擊、鏡頭。</summary>
public partial class Player : Actor
{
    public static Player I;
    public Horse horse; public Vehicle car; public float stamina = 100; public int meds = 3;
    public readonly int[] ammo = { 0, 0, 0, 10 }; public readonly int[] reserve = { 0, 0, 0, 50 };
    public readonly Weapon[] slots = { Weapon.Dadao, null, null, Weapon.Pistol };
    public readonly int[] worn = { -1, -1, -1, -1, -1 }; public float moveMul = 1, reloadMul = 1;
    public int slot; public float reloadT; public string prompt, alt; System.Action altUse;      // alt：和掉落物疊在一起的馬或車，按 J
    CharacterController cc; Vector3 dry; float vy, yaw, pitch = 12, camDist = 4.4f, hurtAt; Vector2 mouseAcc; Camera cam; Vector3 camPos; float recoil, recoilX, fov = 62;
    System.Action use;
    public override bool Mounted => horse; protected override bool Reloading => reloadT > 0; HeroLook hero; public HeroLook Look => hero;
    public bool Driving => car || boat;
    public Vector3 CamForward => Quaternion.Euler(0, yaw, 0) * Vector3.forward;
    public float CamYaw => yaw; public bool Aiming => aiming; public float WindTime => wind;

    public static Player Make(Vector3 pos)
    {
        World.OnNav(pos, 10, out pos); World.LandNow(pos);
        var go = new GameObject("Player"); go.transform.position = pos + Vector3.up * .1f;
        var p = go.AddComponent<Player>();
        I = p; p.maxHp = p.hp = 150;
        p.Setup("Hero", Fac.Player, Weapon.Dadao, -2); p.hero = HeroLook.On(p.suit);
        p.cc = go.AddComponent<CharacterController>();
        p.cc.radius = .32f; p.cc.height = 1.8f; p.cc.center = Vector3.up * .98f; p.cc.stepOffset = .45f; p.cc.slopeLimit = 50;
        var c = new GameObject("Main Camera") { tag = "MainCamera" };
        p.cam = c.AddComponent<Camera>(); p.cam.nearClipPlane = .1f; p.cam.farClipPlane = 490; p.cam.fieldOfView = 62; p.cam.allowHDR = true; if (Web.On) Web.View(p.cam); else c.AddComponent<Cine>(); c.AddComponent<GrassField>(); c.AddComponent<Showers>(); c.AddComponent<Ripples>(); p.Reshape();
        c.AddComponent<AudioListener>();
        c.transform.position = pos + new Vector3(0, 3, -5); p.camPos = c.transform.position;
        return p;
    }

    public void Wear(int k) { int old = worn[Gear.All[k].slot]; worn[Gear.All[k].slot] = k; RecalcGear(); if (old >= 0) PutAway(Item.GearBase + old); }
    public void ClearGear() { bag.Clear(); for (int i = 0; i < worn.Length; i++) worn[i] = -1; RecalcGear(); }
    public void RecalcGear()
    {
        armor = meleeMul = moveMul = aimMul = reloadMul = 1; maxHp = 150 + Game.I.SkillHp; dmgMul = Game.I.SkillDmg; armor *= 1 - Game.I.SkillGuard;
        foreach (int k in worn)
        {
            if (k < 0) continue; var g = Gear.All[k];
            armor *= 1 - g.guard; maxHp += g.hp; meleeMul += g.melee; moveMul += g.speed; aimMul *= 1 - g.aim; reloadMul *= 1 - g.reload;
        }
        armor = Mathf.Max(armor, .25f); hp = Mathf.Min(hp, maxHp); Dress();      // 減傷最多 75%
    }

    // ------------------------------------------------------------ 外觀：穿什麼就看得到什麼
    readonly string[] look = new string[5];
    public bool Looks(string model) => System.Array.IndexOf(look, model) >= 0;
    void Dress()
    {
        if (!hero) return; bool bare = HUD.FaceOpen;      // 捏臉時不戴帽子
        for (int i = 0; i < 5; i++) look[i] = i == 0 && bare ? null : worn[i] >= 0 ? "Gear" + Gear.Shape(worn[i]) : i == 0 && face[5] == 1 ? "GearHat" : null;
        var w5 = (int[])worn.Clone(); if (bare) w5[0] = -1; hero.Wear(w5, face[5] == 1 && !bare);
    }

    protected override bool CanHit(Actor a) => a.fac != Fac.Player || Game.Hostile(this,a);   // 玩家可以攻擊任何人（後果自負）

    public override void Damage(float d, Actor from, Vector3 point, Vector3 dir)
    {
        if (dead || Game.I.over || from != null && d < 9000 && (Safe || Rolling && rollTime > .12f && rollTime < .45f)) return;
        if (Mounted && from != null && Random.value < (horse.Divine ? .5f : .3f)) { horse.Damage(d, from); return; }
        if (Game.I.InRing) { if (Game.I.quest != Game.Quest.Duel) return; if (d >= hp - 15) { hp = Mathf.Min(hp, 15); Game.I.DuelOver(false, "你被打趴了"); return; } }
        hurtAt = Time.time; HUD.hurt = 1; if (from != null) Struck(d, dir);
        if (from != null && from.fac == Fac.Japan) d *= 1.7f;      // 日軍對玩家特別致命
        base.Damage(d * (Driving ? .4f : 1), from, point, dir);
    }

    protected override void Die(Actor from)
    {
        if (horse) Dismount(true);
        if (car) ExitVehicle(); Crouch(false, true);
        watch = null; watchPos = transform.position; aiming = false; if (Coop.Guest) { Coop.Fell(); return; }
        Game.I.PlayerDown(from);
    }

    float safeUntil;
    /// <summary>剛醒來的十秒內敵人不會找上你；選單開著不算時間，自己先動手就失效。</summary>
    public bool Safe { get { if (Time.time >= safeUntil) return false; if (HUD.Modal) safeUntil = Time.time + 10; return true; } }
    public void Unsafe() => safeUntil = 0;

    public void Respawn(Vector3 p)
    {
        safeUntil = Time.time + 10; dead = false; watch = null; hp = maxHp; stamina = 100; hitbox.enabled = true; body.localRotation = Quaternion.identity; body.localPosition = Vector3.zero;
        Teleport(p);
    }

    public void Teleport(Vector3 p)
    {
        Game.I.Disembark(); EndRoll(); Man(null); if (horse) Dismount(false); if (car) ExitVehicle(); if (boat) { boat.Leave(p); boat = null; }
        if (!World.OnNav(p, 12, out var q) && !World.OnNav(World.At(p.x, p.z), 30, out q)) q = World.At(p.x, p.z); p = q; World.LandNow(p);      // 找不到落腳點也要放在地面上，不能掉到地底
        high = false; cc.enabled = false; transform.position = dry = p + Vector3.up * .1f; cc.enabled = true; vy = 0;
    }

    public void LookTo(float to) { yaw = to; pitch = 10; transform.rotation = Quaternion.Euler(0, to, 0); }
    public void SetSlot(int s)
    {
        if (slots[s] == null) { HUD.Toast("還沒有" + Weapon.All[s].name + "，可以向商人買，或從敵人身上撿"); return; }
        slot = s; reloadT = 0; aiming = false; Equip(slots[s]);
    }

    float wheelAt;
    /// <summary>滾輪往下換下一把、往上換上一把，跳過還沒有的。觸控板一次會送很多格，所以隔一下才換。</summary>
    void WheelTick()
    {
        float y = Input.mouseScrollDelta.y; if (Mathf.Abs(y) < .01f || Time.unscaledTime < wheelAt) return; wheelAt = Time.unscaledTime + .14f;
        for (int k = 1, d = y < 0 ? 1 : 3; k < 4; k++) { int s = (slot + d * k) % 4; if (slots[s] != null) { SetSlot(s); return; } }
    }

    // ------------------------------------------------------------ 上下馬、車
    public void Ride(Horse h)
    {
        if (!h.owned)
        {
            if (h.led) h.Freed(); if (h.Wild) { if (!h.tamed) HUD.Toast("騎上野馬了！騎到城裡的馬廄登記，牠才會是你的"); h.tamed = true; } else if (!h.lent) { h.lent = h.loose = true; HUD.Toast("這匹馬不是你的，只能暫時騎，也不能登記"); }
        }
        if (h.steed != null && h.steed.id > 0) { h.steed.state = Steed.Out; Game.I.marked = h.steed.id; }
        horse = h; h.rider = this; cc.enabled = false; seated = true; blocking = false;
        yaw = h.transform.eulerAngles.y;
    }

    public void Dismount(bool thrown)
    {
        var h = horse; horse = null; h.rider = null; seated = false; if (h.Wild) h.Settle();
        var p = h.transform.position - h.transform.right * 1.3f; World.OnNav(p, 5, out p);
        transform.SetPositionAndRotation(p + Vector3.up * .15f, Quaternion.Euler(0, h.transform.eulerAngles.y, 0));
        body.localPosition = Vector3.zero; body.localRotation = Quaternion.identity; cc.enabled = true; vy = 0;
        if (thrown && !dead) { hp -= 10; if (hp < 1) hp = 1; }
    }

    public void EnterVehicle(Vehicle v)
    {
        if (v.traffic)
        {
            v.traffic = false; Game.I.Crime(80, "搶車");
            var n = Npc.Make("CivGent", Fac.Civil, v.transform.position - v.transform.right * 2, null); n.wander = 20; n.Flee(v.transform.position);
        }
        else if (v.cargo) Game.I.TruckTaken(v);
        car = v; v.used = true; v.driver = this; cc.enabled = false; seated = true; aiming = blocking = false; wind = -1; hitbox.enabled = false;
        body.gameObject.SetActive(false);
    }

    public void ExitVehicle()
    {
        var v = car; car = null; v.driver = null; seated = false; body.gameObject.SetActive(true); hitbox.enabled = !dead;
        var p = v.transform.position - v.transform.right * 2; World.OnNav(p, 6, out p);
        transform.SetPositionAndRotation(p + Vector3.up * .15f, Quaternion.Euler(0, v.transform.eulerAngles.y, 0));
        body.localPosition = Vector3.zero; cc.enabled = true; vy = 0;
    }

    /// <summary>直接放到某一點，不貼導航網格（上下城牆）。</summary>
    public void Place(Vector3 p) { World.LandNow(p); high = false; cc.enabled = false; transform.position = p + Vector3.up * .1f; cc.enabled = true; vy = 0; }

    // ------------------------------------------------------------ 互動
    void FindUse()
    {
        prompt = null; use = null; alt = null; altUse = null; if (Game.I.InRing || GunPrompt()) return;
        if (Game.I.OnDuty) { StationPrompt();return; }
        if (boat && Game.I.CanEnlist()) {
            prompt=Game.I.DrillAvailable?"[F] 登艦演練":"[F] 登上戰艦";use=Game.I.Enlist;
            if(Game.I.DrillAvailable && !boat.Landing.HasValue){
                prompt="[F] 愛荷華演練";use=()=>Game.I.EnlistAs(0);
                alt="[F] 大和演練";altUse=()=>Game.I.EnlistAs(1);
            }
            if(boat.Landing.HasValue && Mathf.Abs(boat.speed)<5){
                var landing=boat.Landing.Value;alt="[F] 登陸";altUse=()=>boat.Leave(landing);
            }
            return;
        }
        if (boat) { var at = boat.Landing; bool slow = Mathf.Abs(boat.speed) < 5; prompt = at.HasValue ? slow ? "[F] 登陸" : "可以靠岸了，先慢下來" : null; if (at.HasValue && slow) { var b = boat; use = () => { b.Leave(at.Value); HUD.Toast("全隊上岸，船會停在這裡等你"); }; } return; }
        if (car) { prompt = "[F] 下車"; use = ExitVehicle; return; }
        void Off() { if (horse && horse.speed < 3) { alt = "[F] 下馬"; altUse = () => { if (horse && horse.speed < 3) Dismount(false); }; } }
        float nt = 3.8f; Npc who = null; if (horse && horse.speed < 4) foreach (var a in All) if (a is Npc n && !n.dead && n.role != Role.None && !Game.Hostile(n, this)) { var v = n.transform.position - transform.position; v.y *= .5f; if (v.magnitude < nt) { nt = v.magnitude; who = n; } }      // 騎在馬上也能跟人說話
        if (horse && horse.speed < 4 && Room)                                      // 騎在馬上也能撿，直接放進馬鞍袋
        {
            Pickup near = null; float nd = 3.4f;
            foreach (var k in Pickup.All) { var v = k.transform.position - transform.position; v.y *= .5f; if (v.magnitude < nd) { nd = v.magnitude; near = k; } }
            if (near && nd < nt) { prompt = "[F] 撿起 " + near.Name; use = () => Take(near); Off(); return; }
        }
        if (who) { prompt = "[F] 與「" + who.title + "」交談"; use = () => Game.I.Talk(who); Off(); return; }
        if (horse) { prompt = horse.speed < 3 ? "[F] 下馬" : null; use = () => { if (horse.speed < 3) Dismount(false); }; return; }
        if(Game.I.CanClaimIsland()){prompt="[F] 占領島嶼";use=Game.I.ClaimIsland;return;}
        float best = 3.2f; var me = transform.position; if (LadderUse(me)) return; System.Action talk = null;
        foreach (var a in All)
            if (a is Npc n && !n.dead && n.role != Role.None && !Game.Hostile(n, this))
            {
                float d = Vector3.Distance(me, n.transform.position);
                if (d < best) { best = d; var k = n; prompt = "[F] 與「" + n.title + "」交談"; use = talk = () => Game.I.Talk(k); }
            }
        foreach (var h in Horse.All)
        {
            float d = Vector3.Distance(me, h.transform.position);
            if (d < best && h.net && !h.young) { best = d; var q = h; prompt = h.free ? "[F] 上馬" : "這是房主的馬"; use = () => { if (q && q.free) Coop.AskHorse(q.netId); }; continue; }
            if (d < best && !h.rider && !h.young) { best = d; var k = h; prompt = h.owned ? "[F] 上馬" : h.Wild ? "[F] 騎上野馬" : h.loose ? "[F] 騎上無主的馬" : h.led ? "[F] 搶走被牽著的馬" : "[F] 牽走這匹馬"; use = () => Ride(k); }
        }
        foreach (var v in Vehicle.All)
        {
            float d = Vector3.Distance(me, v.transform.position) - 1.3f;
            if (v.net) { if (d < best && !v.wreck && !v.running) { best = d; var q = v; prompt = v.lend ? v.truck ? "[F] 開走卡車" : "[F] 上車" : "這是房主的車"; use = () => { if (q && q.lend) Coop.AskCar(q.netId); }; } continue; }
            if (d < best && !v.wreck && v.tank && (v.crew || Game.I.allegiance != Fac.Japan)) { best = d; prompt = "日軍的戰車，只有日軍開得走"; use = () => HUD.Toast("這是日軍的戰車，你開不走"); continue; }
            if (d < best && !v.wreck) { best = d; var k = v; prompt = v.tank ? "[F] 進入戰車" : prompt; if (v.tank) { use = () => EnterVehicle(k); continue; } prompt = v.traffic ? "[F] 搶車" : v.owned ? "[F] 開自己的車" : v.truck ? "[F] 開走卡車" : "[F] 上車"; use = () => EnterVehicle(k); }
        }
        var mount = use != talk ? use : null; float grab = 2.4f;      // 掉落物和馬、車疊在一起：兩個都給選，不會被馬擋住撿不到
        foreach (var g in AtGun.All) { float d = Vector3.Distance(me, g.transform.position); if (d < Mathf.Min(best, 2.8f) && !Game.AtWar(Fac.Player, g.fac)) { best = d; var q = g; prompt = g.Ready ? "[F] 開砲" : "正在裝填……"; use = () => { if (q.Ready) q.Shoot(AimPoint(), this); }; } }
        foreach (var k in Pickup.All)
        {
            float d = Vector3.Distance(me, k.transform.position);
            if (d < grab && (d < best || mount != null && (use == mount || altUse == mount))) { if (use == mount && mount != null) { alt = prompt.Contains("[F]") ? prompt : null; altUse = mount; } grab = d; best = Mathf.Min(best, d); var q = k; prompt = "[F] 撿起 " + q.Name; use = () => Take(q); }
        }
        if (use != null) return;
        foreach (var b in Boat.All) if (b.Gap(me) < (World.Shore(me.x, me.z) < 6 ? 14 : 26)) { int men = Game.I.party.FindAll(n => n && !n.dead).Count + Game.I.rear.Count; prompt = men > 0 ? $"[F] 上船出海（全隊 {men} 人一起）" : "[F] 上船出海"; use = () => Game.I.Board(b); return; }
        foreach (var a in All)
            if (a is Npc n && !n.dead && n.fac == Fac.Civil && n.role == Role.None && Vector3.Distance(me, n.transform.position) < 2.4f)
            { if (n.Broke) { prompt = "他身上沒錢了"; continue; } prompt = Game.I.StealOdds(n) < .4f ? "[G] 搶劫　　[U] 偷竊（容易被發現）" : "[G] 搶劫　　[U] 偷竊"; if (Input.GetKeyDown(KeyCode.G)) Game.I.Rob(n); else if (Input.GetKeyDown(KeyCode.U)) Game.I.Steal(n); return; }
    }

    public void TestUse() => use?.Invoke();
    // ------------------------------------------------------------ 每幀
    void Update()
    {
        float dt = Time.deltaTime;
        Game.I.DutyTick();
        if (dead) { EndRoll(); Man(null); if (AimBomb) BombOff(); rung = null; if (hauling) { hauling.Drop(); hauling = null; } Spectate(); Animate(0, dt); return; }
        bool ui = HUD.Modal || Game.I.over;
        if (Rolling) { if (ui) EndRoll(); else { RollStep(dt); return; } }
        if (!ui)
        {
            float sens = HUD.sens * (aiming ? .55f : 1);
            yaw += Input.GetAxisRaw("Mouse X") * sens; pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * sens, -45, 65); Traverse();
            mouseAcc = Vector2.Lerp(mouseAcc, Vector2.zero, dt * 9) + new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
            for (int i = 0; i < 4; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i) && !Driving && !HUD.Live) SetSlot(i); if (!Driving && !HUD.Live) WheelTick();
            if (rung) prompt = alt = null; else FindUse();
            if (!rung && Input.GetKeyDown(KeyCode.F)) use?.Invoke(); else if (alt != null && Input.GetKeyDown(KeyCode.J)) altUse?.Invoke();
            if (Input.GetKeyDown(KeyCode.T)) UseMed(); if (!emplacement) BombKeys();
        }
        else { prompt = alt = null; if (AimBomb) BombOff(); }
        if (Time.time - hurtAt > 9) hp = Mathf.Min(maxHp, hp + dt * 2);

        float x = ui ? 0 : Input.GetAxisRaw("Horizontal"), z = ui ? 0 : Input.GetAxisRaw("Vertical");
        if (!ui && !HUD.Live && Input.GetKeyDown(KeyCode.C))
        {
            bool twice = Time.time-tapTime<.32f; tapTime=Time.time;
            if (twice && BeginRoll(Quaternion.Euler(0,yaw,0)*new Vector3(x,0,z))) { tapTime=-10; RollStep(dt); return; }
        }
        bool shift = !ui && Input.GetKey(KeyCode.LeftShift), jump = !ui && Input.GetKeyDown(KeyCode.Space); CrouchTick(ui, shift && (x != 0 || z != 0), ref jump);
        if (boat)
        {
            if(Game.I.OnDuty){StationMove(x,z,ui,dt);return;}
            if (!boat.auto) boat.Steer(z, x, shift); transform.SetPositionAndRotation(boat.HelmAt, boat.transform.rotation); velocity = Vector3.zero; aimPitch = 0; Animate(0, dt); return;
        }
        if (car)
        {
            TankKeys(ui, dt);
            if (testDrive.HasValue) { var td = testDrive.Value; car.Input(td.x, td.y, td.x < -.5f); } else car.Input(z, x, !ui && Input.GetKey(KeyCode.Space));
            if (!ui && Input.GetKeyDown(KeyCode.H)) { Sfx.Play("horn", car.transform.position); Game.Noise(car.transform.position, 9); }
            transform.SetPositionAndRotation(car.transform.position + Vector3.up * .3f, car.transform.rotation); velocity = car.rb.linearVelocity;
            return;
        }
        if (emplacement) { aiming=true; FixedGun(!ui && !HUD.Live && !AimBomb && Input.GetMouseButton(0)); }
        else if (!ui && !HUD.Live && !rung && !hauling && !AimBomb) Fight(dt); else { aiming = blocking = false; wind = -1; }
        TickMelee(dt, MeleeAim); TrailTick();
        if (reloadT > 0 && (reloadT -= dt) <= 0) { int need = Mathf.Min(w.mag - ammo[slot], reserve[slot]); ammo[slot] += need; reserve[slot] -= need; }
        if (horse)
        {
            horse.Drive(testRide ? 1 : z, x, testRide || shift, jump, dt); velocity = horse.Velocity;
            transform.SetPositionAndRotation(horse.transform.position, horse.transform.rotation);
        }
        else if (rung) Climb(testWalk ? 1 : z, jump, dt); else if (emplacement) velocity = Vector3.zero; else Walk(x, testWalk ? 1 : z, shift && !hauling, jump, dt);
        aimPitch = pitch;
        Animate(horse ? 0 : new Vector2(velocity.x, velocity.z).magnitude * (Vector3.Dot(velocity, transform.forward) < -.5f ? -1 : 1), dt);
    }

    // ------------------------------------------------------------ 倒下後：看自己人的視角
    public Npc watch; Vector3 watchPos;
    void Spectate()
    {
        prompt = null; aiming = blocking = false;
        if (!HUD.Modal) { yaw += Input.GetAxisRaw("Mouse X") * HUD.sens; pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * HUD.sens, -20, 65); }
        bool lost = !watch || watch.dead; if (lost) { watch = null; if (Game.I.downList.Count > 0) NextWatch(0); }
        else if (!HUD.Modal) { if (Input.GetMouseButtonDown(0)) NextWatch(1); else if (Input.GetMouseButtonDown(1)) NextWatch(-1); }
        if (watch) watchPos = watch.transform.position;
    }

    /// <summary>0 挑離剛才鏡頭最近、正在交戰的人；1 下一位；-1 上一位。</summary>
    public void NextWatch(int step)
    {
        var l = Game.I.downList.FindAll(n => n && !n.dead); if (l.Count == 0) { watch = null; return; }
        if (step != 0) { int i = l.IndexOf(watch); watch = l[((i < 0 ? 0 : i + step) + l.Count) % l.Count]; watchPos = watch.transform.position; return; }
        float best = 1e9f; foreach (var n in l) { float d = Vector3.Distance(n.transform.position, watchPos) + (n.target ? 0 : 60); if (d < best) { best = d; watch = n; } }
        if (Mathf.Abs(pitch) > 25) pitch = 14;
        if (watch.target) yaw = Quaternion.LookRotation(watch.target.transform.position - watch.transform.position).eulerAngles.y;
    }

    void LateUpdate()
    {
        if (horse && !dead)
        {
            // 騎馬時上半身轉向瞄準方向
            body.position = horse.Seat;
            float rel = Mathf.DeltaAngle(horse.transform.eulerAngles.y, yaw);
            float turn = aiming || Attacking || blocking ? Mathf.Clamp(rel, -110, 110) : 0;
            body.rotation = Quaternion.Slerp(body.rotation, horse.SaddleRotation * Quaternion.Euler(0, turn, 0), Time.deltaTime * 14);
        }
        CameraTick();
    }

    Vector3 ledge; bool high; float peak = -999; const float FallSafe = 2, FallDead = 5;
    /// <summary>沒走石階、直接從城牆上掉下來：從牆頂掉到地上剛好摔死，從石階中間掉下來只扣血，兩公尺以內沒事；騎著馬也一樣。</summary>
    public void FallCheck(Vector3 p, bool ground)
    {
        if (!ground) { peak = Mathf.Max(peak, p.y); return; }
        float fall = Mathf.Max(peak, ledge.y) - p.y; bool hurt = high && fall > FallSafe && (ledge - p).magnitude < 25; peak = p.y; ledge = p; high = Game.ByRampart(p); if (!hurt) return;
        float f = (fall - FallSafe) / (FallDead - FallSafe); var h = horse;
        if (f >= 1) { if (h) { Dismount(false); h.Damage(9999, null); } HUD.Toast("從城牆上摔了下來……"); hp = Mathf.Min(hp, 1); Damage(9999, null, Chest, Vector3.down); return; }
        hurtAt = Time.time; Sfx.Play("hit", p, .8f); if (h) h.Damage(h.maxHp * f, null); hp -= maxHp * f; HUD.Toast(hp > 0 ? "摔了一下，受了傷" : "從城牆上摔了下來……"); if (hp <= 0) { hp = 1; Damage(9999, null, Chest, Vector3.down); }
    }

    void Walk(float x, float z, bool shift, bool jump, float dt)
    {
        var dir = Quaternion.Euler(0, yaw, 0) * new Vector3(x, 0, z).normalized;
        bool run = shift && stamina > 1 && dir != Vector3.zero && !aiming && !blocking;
        stamina = Mathf.Clamp(stamina + (run ? -11 : 15) * dt, 0, 100);
        float sp = aiming || blocking ? 2 : Attacking ? 3.4f : run ? 7 : 4.2f; if (low) sp = Mathf.Min(sp, LowSpeed); sp *= moveMul * Snag;
        if (transform.position.y < -1.3f) sp *= .6f;
        foreach (var a in All)     // 不要和人重疊
        {
            var d = transform.position - a.transform.position; d.y = 0;
            if (a != this && !a.dead && d.sqrMagnitude < .45f && d.sqrMagnitude > .001f) dir += d.normalized * .5f;
        }
        var want = dir * sp; float k = 1 - Mathf.Exp(-(dir == Vector3.zero ? 22 : 17) * dt);      // 起步和停下都要俐落
        var flat = Vector3.Lerp(new Vector3(velocity.x, 0, velocity.z), want, k);
        if (cc.isGrounded) { vy = -3; if (jump) vy = 6; } else vy -= 17 * dt;
        velocity = flat; cc.Move((flat + Vector3.up * vy) * dt + LungeStep(dt)); FallCheck(transform.position, cc.isGrounded);
        if (transform.position.y < -40) Teleport(World.At(transform.position.x, transform.position.z));
        if (World.Drown(transform.position)) Place(dry); else if (cc.isGrounded) dry = transform.position;      // 不會游泳，走不進深海
        var face = Attacking && strike >= 0 ? MeleeAim : aiming || AimBomb || Attacking || blocking ? CamForward : flat;
        if (face.sqrMagnitude > .2f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(face), 1 - Mathf.Exp(-(Attacking ? 26 : 18) * dt));
    }

    void Fight(float dt)
    {
        if (w.ranged)
        {
            aiming = reloadT <= 0 && (Input.GetMouseButton(1) || Time.time < nextAtk + .25f && Input.GetMouseButton(0));
            blocking = false;
            if (Input.GetKeyDown(KeyCode.R)) Reload();
            if ((w.auto ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0)) && Time.time > nextAtk && reloadT <= 0)
            {
                if (ammo[slot] <= 0) { Reload(); return; }
                aiming = true; ammo[slot]--; nextAtk = Time.time + w.rate;
                float move = velocity.magnitude * (Mounted ? .16f : .25f);
                var at = AimPoint(); Fire(at, (Input.GetMouseButton(1) ? 0 : 1.5f) + move, Lean(at));
                if (ammo[slot] == 0 && reserve[slot] > 0) Reload();
                recoil += w.auto ? .7f : w.kind == 2 ? 2.4f : 1.2f; shake = Mathf.Max(shake, w.auto ? .2f : w.kind == 2 ? .34f : .24f); if (!GunFx.Off) { recoilX += Random.Range(-1f, 1f) * (w.auto ? .35f : .5f); punch = Mathf.Max(punch, w.auto ? .5f : 1.6f); }
            }
            return;
        }
        aiming = false;
        blocking = Input.GetMouseButton(1) && strike < 0 && wind < 0;
        Melee();
    }

    void Reload()
    {
        if (reloadT > 0 || ammo[slot] >= w.mag) return;
        if (reserve[slot] <= 0) { HUD.Toast("沒有子彈了，去城裡的雜貨鋪補給"); return; }
        reloadT = w.reload * reloadMul; aiming = false;
    }

    void UseMed()
    {
        if (meds <= 0) { HUD.Toast("沒有金創藥了"); return; }
        if (hp >= maxHp) return;
        meds--; hp = Mathf.Min(maxHp, hp + 60); HUD.Toast("使用金創藥，恢復 60 點體力");
    }

    Vector3 AimPoint()
    {
        var r = new Ray(cam.transform.position, cam.transform.forward);
        float best = 200; float skip = Vector3.Distance(cam.transform.position, Chest) * .8f;
        foreach (var h in Physics.RaycastAll(r, 200))
        {
            if (h.distance < skip || h.distance > best) continue;
            if (h.collider.GetComponentInParent<Player>() || (horse && h.collider.GetComponentInParent<Horse>() == horse)) continue;
            best = h.distance;
        }
        if (Web.Phone) { float ang = 5; Actor to = null; foreach (var a in All) { if (a == this || a.dead || !Game.Hostile(a, this)) continue; var v = a.Chest - r.origin; float d = v.magnitude, q = Vector3.Angle(v, r.direction); if (d > 120 || q > ang || Physics.Linecast(r.origin, a.Chest, Art.StaticMask)) continue; ang = q; to = a; } if (to) return to.Chest; }      // 手機不好瞄，準心靠近敵人就算瞄到
        return r.GetPoint(best);
    }

    /// <summary>槍口被身邊的掩體擋住、但準心看得到目標時，改從探頭的位置開槍。真的隔著牆就不行。</summary>
    Vector3? Lean(Vector3 at)
    {
        if (w.flame || w.lob || Driving) return null; bool Blocked(Vector3 a) { var v = at - a; float d = v.magnitude - .25f; return d > 0 && Physics.Raycast(a, v.normalized, d, Art.StaticMask); }
        if (!Blocked(Chest + Vector3.up * .2f + (at - Chest).normalized * .7f)) return null; var c = cam.transform.position; var f = cam.transform.forward; var head = Chest + Vector3.up * .35f; float t = Mathf.Max(0, Vector3.Dot(Chest - c, f));
        for (int i = 2; i >= 0; i--) { var q = c + f * (t * i / 2); if (!Physics.Linecast(head, q, Art.StaticMask) && !Blocked(q)) return q; } return null;
    }

    bool ghost; float shoulder = .48f;
    /// <summary>鏡頭貼到身上時把自己藏起來，不擋視線。</summary>
    void Ghost(bool on) { if (!on && !ghost || on && ghost && Time.frameCount % 10 != 0) return; ghost = on; foreach (var r in body.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = on; }

    void CameraTick()
    {
        if (dead) CarryPose(); if (FaceCam() || WardCam()) { Ghost(false); return; }
        float dt = Time.deltaTime;
        float settle = dt * (GunFx.Off ? 8 : 6); recoil = Mathf.Lerp(recoil, 0, settle); recoilX = Mathf.Lerp(recoilX, 0, settle);
        if(Game.I.OnDuty){StationCamera();return;}
        if (boat) transform.SetPositionAndRotation(boat.HelmAt, boat.transform.rotation);
        var focus = boat ? new Vector3(boat.transform.position.x, World.Water + 5.5f, boat.transform.position.z) : car ? car.transform.position + Vector3.up * 1.9f : horse ? horse.transform.position + Vector3.up * 2.35f : transform.position + Vector3.up * EyeAt(dt);
        if (car && !car.tank && Mathf.Abs(car.Speed) > 3 && Mathf.Abs(Input.GetAxisRaw("Mouse X")) < .05f && !HUD.Modal) yaw = Mathf.LerpAngle(yaw, car.transform.eulerAngles.y, dt * 1.4f);
        if (boat && Mathf.Abs(boat.speed) > 2 && Mathf.Abs(Input.GetAxisRaw("Mouse X")) < .05f && !HUD.Modal) yaw = Mathf.LerpAngle(yaw, boat.transform.eulerAngles.y, dt * .9f);
        bool spec = dead && watch; if (spec) focus = watch.transform.position + Vector3.up * (watch.Mounted ? 2.4f : 1.65f);
        float want = spec ? (watch.Mounted ? 6 : 4.6f) : dead ? 5.5f : boat ? 19 : car ? (car.truck || car.tank ? 10 : 7.5f) : horse ? (aiming ? 3.2f : 5.6f) : aiming ? 1.9f : AimBomb ? 2.8f : 4;
        camDist = Mathf.Lerp(camDist, want, dt * 8);
        fov = Mathf.Lerp(fov, emplacement ? 54 : aiming ? (w.kind == 2 ? 40 : 50) : 62 + Mathf.Clamp(velocity.magnitude - 7, 0, 14) * .9f, dt * 7); var jolt = Jolt(dt); cam.fieldOfView = fov - punch;
        var rot = Quaternion.Euler(pitch - recoil, yaw + recoilX, 0);
        camPos = (camPos - focus).sqrMagnitude > 400 ? focus : Vector3.Lerp(camPos, focus, 1 - Mathf.Exp(-22 * dt));
        if (!Driving && !horse && !dead)      // 走路：鏡頭在肩膀旁邊，右邊有牆就換到左肩
        {
            var right = rot * Vector3.right; float want2 = Mathf.Lerp(aiming ? .68f : .48f, .8f * camDist, Mathf.InverseLerp(-12, -40, pitch)); float Room(Vector3 v) => Physics.SphereCast(focus, .18f, v, out var q, want2, Art.StaticMask) ? q.distance : want2;
            float r = Room(right), l = r < Mathf.Min(.45f, want2) ? Room(-right) : want2; bool swap = r < .45f && l > r + .1f; shoulder = Mathf.Clamp(Mathf.Lerp(shoulder, swap ? -l : r, 1 - Mathf.Exp(-14 * dt)), -l, r);
            var side = right * shoulder; float back = Physics.SphereCast(focus + side, .18f, rot * Vector3.back, out var hb, camDist, Art.StaticMask) ? Mathf.Max(.12f, hb.distance) : camDist; var eye = camPos + side - rot * Vector3.forward * back;
            cam.transform.SetPositionAndRotation(eye, rot * jolt); Ghost((eye - focus).magnitude < (ghost ? .72f : .6f) || aiming && Mathf.Abs(shoulder) < .3f); return;
        }
        Ghost(false); var dir = rot * new Vector3(Driving ? 0 : Mathf.Lerp(aiming ? .3f : .12f, .8f, Mathf.InverseLerp(-12, -40, pitch)), 0, -1);      // 抬頭時鏡頭會貼近地面，往旁邊讓開才不會被自己的腿擋住
        float dist = camDist;
        if (Physics.SphereCast(focus, .22f, dir.normalized, out var h, camDist, Art.StaticMask)) dist = Mathf.Max(.5f, h.distance);
        cam.transform.SetPositionAndRotation(camPos + dir.normalized * dist, rot * jolt);
    }

    // 自動測試用
    public bool testRide, testWalk; public Vector2? testDrive;
    public void JumpNear(Vector3 p) { if (Vector3.Distance(p, transform.position) > 12) Teleport(p + Vector3.right * 4); }
    public void TestLook(float y, float p) { yaw = y; pitch = p; }
    public void Ghost2(bool on) => Ghost(on); public void TestAttack(int dir) { StartWind(dir); }
    public void TestRelease() => Release();
    public void TestFire(Vector3 at) { ammo[slot]--; aiming = true; Fire(at, 0, Lean(at)); } public Vector3 TestAim() => AimPoint(); public bool Ghosted => ghost; public float Shoulder => shoulder;
}
