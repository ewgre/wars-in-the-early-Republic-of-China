using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>經驗、等級與技能點。殺敵得經驗，每升一級得一點。</summary>
public partial class Game
{
    public const int SkillMax = 10, LevelMax = 31; public int xp, level = 1, points; public readonly int[] skill = new int[3];      // 0 生命 1 攻擊 2 統帥
    public static readonly string[] SkillName = { "生命", "攻擊", "統帥" };
    static readonly string[] SkillText = { "生命上限 +15", "所有武器傷害 +6%", "多帶 3 名部下" };
    /// <summary>從這一級升到下一級要多少經驗。</summary>
    public static int Need(int lv) => 60 + (lv - 1) * 45;
    public int SkillHp => skill[0] * 15; public float SkillDmg => 1 + skill[1] * .06f;
    /// <summary>部隊規模只看統帥技能。</summary>
    public int PartyMax => 10 + skill[2] * 3;

    /// <summary>越強的敵人經驗越多；平民幾乎沒有。</summary>
    static int XpOf(Npc n) => n.legend ? 300 : n.fac == Fac.Civil ? 2 : Mathf.RoundToInt(n.maxHp / 5 * (n.army != null && n.title == n.army.lord ? 2 : 1));

    float share;
    void KillXp(Npc n, Actor from)
    {
        if (from is Npc m && n.fac != Fac.Civil) UnitXp(m, XpOf(n));
        if (from is Player) GainXp(XpOf(n));
        else if (n.fac != Fac.Civil) { share += XpOf(n) * .25f; int k = (int)share; share -= k; GainXp(k); }      // 部下殺敵，主將分四分之一
    }

    public void GainXp(int k)
    {
        if (level >= LevelMax) return; xp += k; bool up = false;
        while (level < LevelMax && xp >= Need(level)) { xp -= Need(level); level++; points++; up = true; }
        if (level >= LevelMax) xp = 0; if (up) { HUD.Toast($"升到 {level} 級！有 {points} 點技能點（按 I 分配）"); Sfx.Play("gong", Player.I.transform.position, .5f); }
    }

    public bool Learn(int i)
    {
        if (points <= 0 || skill[i] >= SkillMax) return false; points--; skill[i]++; var p = Player.I; float before = p.maxHp; p.RecalcGear(); p.hp += p.maxHp - before; Sfx.Play("coin", p.transform.position); return true;
    }

    public void SkillMenu()
    {
        var o = new List<(string, Action)>(); string[] now = { $"生命上限 {Player.I.maxHp:0}", $"傷害 +{(SkillDmg - 1) * 100:0}%", $"可帶 {PartyMax} 人" };
        for (int i = 0; i < 3; i++) { int k = i; o.Add(($"{SkillName[i]}　{skill[i]}/{SkillMax}　目前{now[i]}　{(skill[i] >= SkillMax ? "已滿" : "加一點：" + SkillText[i])}", () => { if (!Learn(k)) HUD.Toast(skill[k] >= SkillMax ? SkillName[k] + "已經練滿了" : "沒有技能點，多殺敵升級"); SkillMenu(); })); }
        o.Add(("返回", () => Codex())); HUD.Menu("技能", $"等級 {level}　　{(level >= LevelMax ? "已滿級" : $"經驗 {xp}/{Need(level)}")}　　可用技能點 {points}\n親手殺敵得全額經驗，部下殺敵你分四分之一。", o.ToArray()); HUD.back = () => Codex();
    }

    int[] SkillState() => new[] { xp, level, points, skill[0], skill[1], skill[2] };
    /// <summary>舊存檔沒有技能，用擊殺數補發經驗。</summary>
    void LoadSkills(int[] d)
    {
        xp = points = 0; level = 1; share = 0; Array.Clear(skill, 0, 3);
        if (d != null && d.Length == 6) { xp = d[0]; level = Mathf.Max(1, d[1]); points = d[2]; for (int i = 0; i < 3; i++) skill[i] = d[3 + i]; } else GainXp(kills * 18);
    }
}
