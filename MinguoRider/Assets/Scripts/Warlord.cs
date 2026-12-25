using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>軍閥怎麼活下來：兵工廠、關稅鹽稅鐵路、外國借款、欠餉兵變、部隊編制。史實模式把難的那一半打開。</summary>
public partial class Game
{
    /// <summary>0 標準；1 史實：糧彈要錢、欠餉會兵變、利息加倍、敵軍機槍與砲兵更多。開局時選，跟著存檔。</summary>
    public int rule; public bool Hist => rule == 1; int newMode; public static readonly string[] ModeName = { "標準", "史實（較難）" };

    // ============================================================ 兵工廠
    static readonly Dictionary<string, string> Works4 = new Dictionary<string, string> { { "武漢", "漢陽兵工廠" }, { "瀋陽", "奉天兵工廠" }, { "太原", "太原兵工廠" }, { "洛陽", "鞏縣兵工廠" } };
    public static string ArsenalAt(Site s) => Works4.TryGetValue(s.name, out var n) ? n : null;
    public static int Arsenals(Fac f) { int k = 0; foreach (var s in World.Sites) if (s.owner == f && Works4.ContainsKey(s.name)) k++; return k; }
    /// <summary>有自己兵工廠的一派，槍砲彈藥都好一點。</summary>
    public static float Forge(Fac f) => I && Arsenals(f) > 0 ? 1.08f : 1;
    /// <summary>手上有兵工廠時招兵便宜一成五。</summary>
    void ArsenalDay() { int k = Arsenals(Fac.Player); if (k == 0) return; var p = Player.I; p.reserve[2] += 60 * k; p.reserve[3] += 60 * k; HUD.Toast($"兵工廠送來子彈 {120 * k} 發"); }

    // ============================================================ 稅源：關稅、鹽稅、鐵路
    static readonly HashSet<string> Rail = new HashSet<string> { "瀋陽", "北京", "天津", "洛陽", "鄭州", "濟南", "徐州", "南京", "上海", "武漢", "太原", "長沙", "廣州", "昆明", "張家口", "長春", "哈爾濱" }, Salt = new HashSet<string> { "天津", "揚州", "成都", "自貢", "青島", "鹽城", "重慶" };
    /// <summary>一座城除了田賦還收什麼。</summary>
    public static int Dues(Site s, int kind) => kind == 0 ? s.dock.HasValue ? 30 : 0 : kind == 1 ? Salt.Contains(s.name) ? 30 : 0 : Rail.Contains(s.name) ? 25 : 0;
    public int DuesAll(int kind) => World.Sites.Where(s => s.Capturable && s.owner == Fac.Player).Sum(s => Dues(s, kind)); static readonly string[] DueName = { "關稅", "鹽稅", "鐵路" };

    // ============================================================ 外國借款
    public readonly int[] debt = new int[4]; public const int LoanSize = 1000, LoanMax = 3000; public float Rate => Hist ? .1f : .05f; public int Interest => Mathf.RoundToInt(debt.Sum() * Rate); public int Debt => debt.Sum();
    public bool Borrow(int c)
    {
        if (!Lord || debt[c] + LoanSize > LoanMax) return false; debt[c] += LoanSize; money += LoanSize; foreach (var s in World.Sites.Where(Mine)) s.loyalty = Mathf.Max(0, s.loyalty - 12); Sfx.Play("coin", Player.I.transform.position); HUD.Toast($"向{Country[c]}借到 {LoanSize} 大洋，消息傳開，民心下降"); return true;
    }
    public bool Repay(int c) { int m = Mathf.Min(LoanSize, debt[c]); if (m == 0 || money < m) return false; money -= m; debt[c] -= m; HUD.Toast(debt[c] == 0 ? $"還清了{Country[c]}的借款" : $"還了 {m} 大洋，還欠 {debt[c]}"); return true; }

    // ============================================================ 每月開銷與兵變
    /// <summary>史實模式：隊伍的糧食和子彈也要錢。</summary>
    public int Supply => Hist ? Heads * 2 + World.Sites.Where(Mine).Sum(s => s.live ? s.garrison.Count(n => n && !n.dead) : s.troops) : 0;
    /// <summary>發不出餉：三成多的人當場倒戈。</summary>
    public int Mutiny()
    {
        var men = party.Where(n => n && !n.dead && n.hero == null).OrderBy(_ => Random.value).ToList(); int k = Mathf.CeilToInt(men.Count * .35f), b = Mathf.FloorToInt(rear.Count * .35f); if (k + b == 0) return 0; for (int i = 0; i < b; i++) rear.RemoveAt(Random.Range(0, rear.Count)); var pl = Player.I;
        foreach (var n in men.Take(k)) { var at = n.transform.position; bool near = Flat(at, pl.transform.position) < 120; party.Remove(n); var w = n.w; Destroy(n.gameObject); if (!near) continue; var r = Soldier(Fac.Bandit, at, null); if (w != null && !r.Mounted) r.Arm(w); r.questTarget = true; r.squad = true; r.target = pl; }
        HUD.Toast($"欠餉兵變！{k + b} 人倒戈"); Sfx.Play("gong", pl.transform.position); foreach (var s in World.Sites.Where(Mine)) s.loyalty = Mathf.Max(0, s.loyalty - 10); return k + b;
    }

    // ============================================================ 編制
    /// <summary>多少人算什麼番號。</summary>
    public static string Force(int n) => n < 8 ? "一個排" : n < 16 ? "一個連" : n < 32 ? "一個營" : n < 80 ? "一個團" : "一個旅";
    public static string GuardName(Fac f) => f == Fac.Xibei || f == Fac.Jin ? "手槍隊" : "衛隊旅";
    /// <summary>正規軍帶著機槍連上陣；有兵工廠的一派多一挺，史實模式再多一挺。</summary>
    void Support(Battle g)
    {
        if (g.own) return; foreach (bool A in new[] { true, false })
        {
            var f = A ? g.a : g.b; if (!Factions.Warlord(f) && f != Fac.Nra) continue; int k = (g.site == null ? Mathf.Min(2, g.size) : 1) + (Arsenals(f) > 0 ? 1 : 0) + (Hist ? 1 : 0);
            foreach (var u in A ? g.ua : g.ub) if (k > 0 && u && !u.dead && !u.Mounted && !u.onWall && !u.posting && u.gun == null && u.w != null && u.w.kind == 2 && !u.w.Heavy) { u.Arm(Weapon.All[Weapon.Mg]); k--; }
        }
    }

    void RulerTalk(Npc n) { HUD.Menu(n.title, Factions.Past[(int)n.fac - 1], ("返回", () => Talk(n))); HUD.back = () => Talk(n); }
}