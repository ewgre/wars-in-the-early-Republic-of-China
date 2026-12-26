using System.Linq;
using UnityEngine;

/// <summary>最強的傳奇人物：拿榴彈槍，要帶一百多人才打得死。以及自動拾取與日曆快慢。</summary>
public partial class Game
{
    public const int BossGun = 14; public const float BossHp = 3000;
    public static bool Boss(Npc n) => n && n.legend && n.w != null && n.w.lob;
    public Npc PlaceBossTest(LegendInfo l, Vector3 p) { l.dead = false; PlaceLegend(l); l.npc.home = p; return l.npc; }
    static void MakeBoss(Npc n) { n.maxHp = n.hp = BossHp; n.armor = .2f; n.dmgMul = .45f; n.wander = 10; }
    public Npc BossNear(float r) { foreach (var l in legends) if (!l.dead && l.npc && !l.npc.dead && l.npc.angry && Boss(l.npc) && Flat(l.npc.transform.position, Player.I.transform.position) < r) return l.npc; return null; }

    // ============================================================ 自動拾取：統帥 10 級才能學
    public const int LootNeed = 10, LootCost = 5; public bool autoLoot, autoOn; float lootT, fullTold = -99;
    public bool LearnLoot()
    {
        if (autoLoot) { ToggleLoot(); return true; } if (skill[2] < LootNeed) { HUD.Toast($"統帥要先練到 {LootNeed} 級（目前 {skill[2]}）"); return false; } if (points < LootCost) { HUD.Toast($"技能點不夠，要 {LootCost} 點"); return false; }
        points -= LootCost; autoLoot = autoOn = true; Sfx.Play("coin", Player.I.transform.position); HUD.Toast("學會自動拾取！走過去就會撿，按 N 開關"); return true;
    }
    public void ToggleLoot() { if (!autoLoot) { HUD.Toast($"還沒學會自動拾取：統帥 {LootNeed} 級後，按 I 到技能裡學"); return; } autoOn = !autoOn; HUD.Toast(autoOn ? "自動拾取：開" : "自動拾取：關"); }
    public void LootTick()
    {
        if (!autoLoot || !autoOn || Time.time < lootT || HUD.Modal || Player.I.dead || Player.I.Driving) return; lootT = Time.time + .3f; var p = Player.I; Pickup best = null; float d = 6;
        foreach (var k in Pickup.All) { if (!k || k.spent) continue; float q = Vector3.Distance(k.transform.position, p.transform.position); if (q < d) { d = q; best = k; } }      // 自己丟掉的不會再撿回來
        if (!best) return; if (!p.HasRoom && (best.gear >= 0 || best.w.tier < 2)) { if (Time.time - fullTold > 40) { fullTold = Time.time; HUD.Toast("背包滿了，自動拾取先停下來"); } return; } p.Take(best);
    }

    // ============================================================ 日曆快慢：一天跨過幾個月
    public static readonly int[] Paces = { 1, 3, 6 }; public static readonly string[] PaceName = { "慢（一天＝一個月）", "標準（一天＝三個月）", "快（一天＝半年）" }; static int pace = -1;
    public static int Pace { get { if (AutoTest.Running && pace < 0) return 1; if (pace < 0) pace = Mathf.Clamp(PlayerPrefs.GetInt("pace", 1), 0, 2); return Paces[pace]; } }
    public static int PaceAt { get { _ = Pace; return Mathf.Max(0, pace); } set { pace = value; if (!AutoTest.Running) { PlayerPrefs.SetInt("pace", value); PlayerPrefs.Save(); } } }
}

public partial class Player { public bool HasRoom => bag.Count < BagMax || NearHorse is Horse h && h && h.bag.Count < h.Space; }