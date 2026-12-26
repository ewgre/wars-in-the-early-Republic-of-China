using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>自己的車：在城裡的車行買，之後在哪裡都能按喇叭叫司機開過來；撞毀了車行會拖回去修。</summary>
public partial class Game
{
    public class Auto { public int kind, paint; public float hp, until; public Vehicle obj; }
    public static readonly string[] AutoName = { "轎車", "卡車" }, PaintName = { "黑色", "暗紅", "深藍", "墨綠", "米黃" }; public static readonly int[] AutoCost = { 600, 850 }; static readonly float[] AutoHp = { 320, 520 }; public Auto auto; float carAt = -1;

    void DealerMenu(Npc n)
    {
        var o = new List<(string, Action)>(); Action me = () => DealerMenu(n); int back = auto == null ? 0 : AutoCost[auto.kind] / 2;
        for (int i = 0; i < 2; i++) { int k = i; o.Add(($"買{AutoName[i]}　{AutoCost[i] - back} 大洋", () => { if (k == 1) { BuyAuto(1, 0, n); return; } var c = PaintName.Select((x, j) => (x, (Action)(() => BuyAuto(0, j, n)))).ToList(); c.Add(("返回", me)); HUD.Menu("選一個顏色", "", c.ToArray()); HUD.back = me; })); }
        if (auto != null && auto.until <= Clock && Worn > 5) o.Add(($"修車　{Mathf.CeilToInt(Worn * .3f)} 大洋", () => { int c = Mathf.CeilToInt(Worn * .3f); if (money < c) HUD.Toast("大洋不夠"); else { money -= c; auto.hp = AutoHp[auto.kind]; if (auto.obj) auto.obj.hp = auto.hp; HUD.Toast("車修好了"); } me(); }));
        o.Add(("告辭", null)); HUD.Menu(n.title, "「洋人的車，加滿油一天能跑幾百里。買了我的車，還附一位司機。」\n\n轎車跑得快，卡車慢一點但耐撞。\n按 " + Keys.Name(KeyCode.K) + " 叫車，在哪裡都會開過來。車毀了，我們會拖回來修，半天後就好。\n\n" + (auto != null ? $"你現在有一輛{(auto.kind == 0 ? PaintName[auto.paint] : "")}{AutoName[auto.kind]}，換車可以折抵 {back} 大洋。\n" : "") + $"大洋 {money}", o.ToArray());
    }
    float Worn => auto == null ? 0 : AutoHp[auto.kind] - (auto.obj ? auto.obj.hp : auto.hp);
    public bool BuyAuto(int kind, int paint, Npc n = null)
    {
        int c = AutoCost[kind] - (auto == null ? 0 : AutoCost[auto.kind] / 2); if (money < c) { HUD.Toast("大洋不夠"); if (n) DealerMenu(n); return false; } money -= c; Sfx.Play("coin", Player.I.transform.position);
        if (auto != null && auto.obj) { if (Player.I.car == auto.obj) Player.I.ExitVehicle(); Destroy(auto.obj.gameObject); } auto = new Auto { kind = kind, paint = paint, hp = AutoHp[kind] }; HUD.Close(); carAt = Time.time + 2; HUD.Toast($"買下一輛{AutoName[kind]}，司機去開過來了"); return true;
    }

    /// <summary>按喇叭叫車：離得越遠等越久。</summary>
    public void CallCar()
    {
        var p = Player.I; if (p.boat || p.car || p.dead || InRing) return; if (auto == null) { HUD.Toast("你還沒有車，到城裡找車行老闆買一輛"); return; }
        if (auto.until > Clock) { HUD.Toast($"車還在修，再等 {Hours(auto.until - Clock)}"); return; } if (carAt >= 0) { HUD.Toast($"車正在路上，約 {Mathf.Max(1, carAt - Time.time):0} 秒後到"); return; }
        float d = auto.obj ? Flat(auto.obj.transform.position, p.transform.position) : 700; if (d < 12) { HUD.Toast("車就在旁邊"); return; } Sfx.Play("horn", p.transform.position, .5f); if (d < 110) { auto.obj.Come(); HUD.Toast("司機把車開過來了"); return; }
        float t = Mathf.Clamp(d / 35, 5, 25); carAt = Time.time + t; HUD.Toast($"司機出發了，約 {t:0} 秒後到");
    }
    void AutoTick()
    {
        var p = Player.I; if (auto == null) return; if (carAt >= 0 && Time.time >= carAt) { if (p.boat || p.dead) carAt = Time.time + 3; else { carAt = -1; PutCar(Behind(p, 46)); auto.obj.Come(); HUD.Toast("你的車來了"); } }
        if (auto.obj && auto.obj.wreck) { auto.obj = null; auto.hp = AutoHp[auto.kind]; auto.until = Clock + .5f; HUD.Toast("你的車毀了，車行會拖回去修，半天後就好"); } else if (auto.obj) { auto.hp = auto.obj.hp; if (!auto.obj.driver && Flat(auto.obj.transform.position, p.transform.position) > 420) { Destroy(auto.obj.gameObject); auto.obj = null; } }
    }
    void PutCar(Vector3 at)
    {
        if (auto.obj) Destroy(auto.obj.gameObject); var d = Player.I.transform.position - at; auto.obj = Vehicle.Make(auto.kind == 1 ? "Truck" : "Car", at, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, false); auto.obj.owned = auto.obj.used = true; auto.obj.hp = auto.hp; if (auto.kind == 0) auto.obj.Coat(auto.paint);
    }
    int[] AutoState() => auto == null ? new int[0] : new[] { auto.kind, auto.paint, Mathf.RoundToInt(auto.obj && !auto.obj.wreck ? auto.obj.hp : auto.hp), Mathf.RoundToInt(auto.until * 100), auto.obj && Flat(auto.obj.transform.position, Player.I.transform.position) < 40 ? 1 : 0 };
    void LoadAuto(int[] a) { auto = null; carAt = -1; if (a == null || a.Length != 5) return; auto = new Auto { kind = Mathf.Clamp(a[0], 0, 1), paint = Mathf.Clamp(a[1], 0, 4), hp = Mathf.Max(60, a[2]), until = a[3] / 100f }; if (a[4] == 1) PutCar(Behind(Player.I, 7)); }
}

public partial class Vehicle
{
    public bool owned, coming; float comeT, comeStuck, comeBack;
    static readonly Color[] kitPaint = { new Color(.045f, .047f, .05f), new Color(.24f, .035f, .032f), new Color(.035f, .06f, .13f), new Color(.045f, .10f, .065f), new Color(.40f, .33f, .22f) }, plainPaint = { new Color(.35f, .36f, .4f), new Color(1.1f, .4f, .38f), new Color(.45f, .65f, 1.2f), new Color(.5f, 1, .65f), new Color(1.3f, 1.15f, .8f) };
    public void Coat(int k) { paint = k; if (Kit.Has("Car")) Kit.Paint(body.gameObject, "Car", k, kitPaint[k]); else Art.Tint(body.gameObject, plainPaint[k]); }
    /// <summary>司機把車開到你旁邊。</summary>
    public void Come() { coming = true; comeT = comeStuck = comeBack = 0; }
    void Fetch()
    {
        float dt = Time.fixedDeltaTime; var p = Player.I; var d = p.transform.position - transform.position; d.y = 0; float r = d.magnitude; if ((comeT += dt) > 22 && r > 9) { World.OnNav(p.transform.position - p.CamForward * 7, 6, out var q); transform.SetPositionAndRotation(q + Vector3.up * .5f, Quaternion.LookRotation(new Vector3(p.CamForward.x, 0, p.CamForward.z))); rb.linearVelocity = rb.angularVelocity = Vector3.zero; r = 5; }
        if (r < 6.5f || driver || p.car || p.boat || p.dead) { coming = false; Input(0, 0, true); Sfx.Play("horn", transform.position, .6f); return; }
        float ang = Vector3.SignedAngle(new Vector3(transform.forward.x, 0, transform.forward.z), d, Vector3.up), want = Mathf.Min(r > 24 ? 13 : 5, Mathf.Lerp(13, 4, Mathf.Abs(ang) / 50)); if (comeBack > 0) { comeBack -= dt; Input(-.7f, -Mathf.Sign(ang) * .7f, false); return; }
        bool people = false; foreach (var a in Actor.All) if (!a.dead && !(a is Player) && Ahead(a.transform.position, 5 + Mathf.Max(0, Speed), 1.4f, 0)) people = true; if (people) want = Mathf.Min(want, 2.2f); comeStuck = Mathf.Abs(Speed) < .5f ? comeStuck + dt : 0; if (comeStuck > 2) { comeStuck = 0; comeBack = 1.4f; } Input(Mathf.Clamp((want - Speed) * .5f, -1, 1), Mathf.Clamp(ang / 32, -1, 1), want < Speed - 5);
    }
}
