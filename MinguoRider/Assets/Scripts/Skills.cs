using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>經驗、等級與技能點。殺敵得經驗，每升一級得一點；等級沒有上限，越後面越難升，技能也越後面越貴。</summary>
public partial class Game
{
    public int xp, level = 1, points; public readonly int[] skill = new int[4];      // 0 生命 1 攻擊 2 統帥 3 防禦
    public static readonly string[] SkillName = { "生命", "攻擊", "統帥", "防禦" }; public static readonly int[] SkillCap = { 20, 15, 30, 15 };
    /// <summary>從第 n 點升到下一點要幾點技能點：一開始 1 點，後面漲到 4 點。</summary>
    public static int SkillCost(int i, int n) => Mathf.Min(4, 1 + n / (i == 2 ? 8 : 5));
    string SkillText(int i) => i == 0 ? "生命上限 +15" : i == 1 ? "所有武器傷害 +6%" : i == 2 ? $"多帶 {(skill[2] < 10 ? 5 : 7)} 名部下" : "減傷 +2%";
    /// <summary>瀏覽器最多帶 60 人，統帥 10 級剛好帶滿；再往上沒有用，所以到 10 級就算練滿，不收點數。</summary>
    public static int CapOf(int i) => i == 2 && Web.On ? 10 : SkillCap[i];
    /// <summary>從這一級升到下一級要多少經驗。</summary>
    public static int Need(int lv) => 60 + (lv - 1) * 45 + (lv - 1) * (lv - 1);
    public int SkillHp => skill[0] * 15; public float SkillDmg => 1 + skill[1] * .06f; public float SkillGuard => skill[3] * .02f;
    /// <summary>部隊規模只看統帥技能：10 人起，練滿可帶 200 人。</summary>
    public int PartyMax => Coop.Squad >= 0 ? Coop.SquadMax : Mathf.Min(Web.Pick(260, 60, 60), BaseMax); public int BaseMax => 10 + CommandBonus + Mathf.Min(skill[2], 10) * 5 + Mathf.Max(0, skill[2] - 10) * 7;

    /// <summary>越強的敵人經驗越多；平民幾乎沒有。</summary>
    static int XpOf(Npc n) => Boss(n) ? 4000 : n.legend ? 300 : n.fac == Fac.Civil ? 2 : Mathf.RoundToInt(n.maxHp / 5 * (n.army != null && n.title == n.army.lord ? 2 : 1));

    float share;
    void KillXp(Npc n, Actor from)
    {
        if (from is Npc m && n.fac != Fac.Civil) UnitXp(m, XpOf(n));
        if (from is Player) GainXp(XpOf(n));
        else if (n.fac != Fac.Civil) { share += XpOf(n) * .25f; int k = (int)share; share -= k; GainXp(k); }      // 部下殺敵，主將分四分之一
    }

    public void GainXp(int k)
    {
        xp += k; bool up = false;
        while (xp >= Need(level)) { xp -= Need(level); level++; points++; up = true; }
        if (up) { HUD.Toast($"升到 {level} 級！有 {points} 點技能點（按 I 分配）"); Sfx.Play("gong", Player.I.transform.position, .5f); }
    }

    public bool Learn(int i)
    {
        if (skill[i] >= CapOf(i) || points < SkillCost(i, skill[i])) return false; points -= SkillCost(i, skill[i]); skill[i]++; var p = Player.I; float before = p.maxHp; p.RecalcGear(); p.hp += p.maxHp - before; Sfx.Play("coin", p.transform.position); return true;
    }

    public void SkillMenu()
    {
        var o = new List<(string, Action)>(); string[] now = { $"生命上限 {Player.I.maxHp:0}", $"傷害 +{(SkillDmg - 1) * 100:0}%", $"可帶 {BaseMax} 人", $"減傷 {(1 - Player.I.armor) * 100:0}%" };
        foreach (int i in new[] { 0, 3, 1, 2 }) { int k = i, c = SkillCost(i, skill[i]); bool full = skill[i] >= CapOf(i); o.Add(($"{SkillName[i]}　{skill[i]}/{CapOf(i)}　目前{now[i]}　{(full ? "已練滿" : $"升一級要 {c} 點：{SkillText(i)}")}", () => { if (!Learn(k)) HUD.Toast(full ? SkillName[k] + "已經練滿了" : $"技能點不夠，要 {c} 點，多殺敵升級"); SkillMenu(); })); }
        o.Add((autoLoot ? $"自動拾取　已學會　目前{(autoOn ? "開" : "關")}（按 N 開關）" : $"自動拾取　走過去就會撿戰利品　{(skill[2] < LootNeed ? $"統帥 {LootNeed} 級才能學" : $"學習要 {LootCost} 點")}", () => { LearnLoot(); SkillMenu(); }));
        o.Add(($"強化自己的兵　{corps.Sum()}/{CorpsMax * 3}　{(CorpsOpen ? "把技能點用在部隊身上" : "要先有自己的地盤")}", CorpsMenu)); o.Add(("返回", () => Codex())); HUD.Menu("技能", $"等級 {level}（沒有上限）　　經驗 {xp}/{Need(level)}　　可用技能點 {points}\n每升一級得 1 點。技能越高，升級要的點數越多。\n親手殺敵得全額經驗，部下殺敵你分四分之一。", o.ToArray()); HUD.back = () => Codex();
    }

    /// <summary>測試用。</summary>
    public int[] TestSkills(int[] d = null) { if (d != null) { LoadSkills(d); Player.I.RecalcGear(); } return SkillState(); }
    public int TotalXp() { int t = xp; for (int i = 1; i < level; i++) t += Need(i); return t; }
    int[] SkillState() => new[] { xp, level, points, skill[0], skill[1], skill[2], skill[3], autoLoot ? 1 : 0, autoOn ? 1 : 0, corps[0], corps[1], corps[2] };
    /// <summary>舊存檔沒有技能，用擊殺數補發經驗。</summary>
    void LoadSkills(int[] d)
    {
        xp = points = 0; level = 1; share = 0; Array.Clear(skill, 0, 4); for (int i = 0; i < 3; i++) corps[i] = d != null && d.Length > 9 + i ? Mathf.Clamp(d[9 + i], 0, CorpsMax) : 0; autoLoot = d != null && d.Length > 8 && d[7] == 1; autoOn = autoLoot && d[8] == 1;
        if (d != null && d.Length >= 6) { xp = d[0]; level = Mathf.Max(1, d[1]); points = d[2]; for (int i = 0; i < d.Length - 3 && i < 4; i++) skill[i] = d[3 + i]; } else GainXp(kills * 18);
        int back = 0; while (skill[2] > CapOf(2)) back += SkillCost(2, --skill[2]); if (back > 0) { points += back; HUD.Toast($"統帥已練滿，退回 {back} 點技能點"); }      // 以前在網頁上多花的點數
    }
}
