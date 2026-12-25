using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

/// <summary>各地的差事：緝拿大盜、救人質、偵察、採買、賽馬、比武、守村、尋馬。每個地方每天輪流出三件。</summary>
public partial class Game
{
    static readonly Quest[] Odd = { Quest.Hunt, Quest.Hostage, Quest.Scout, Quest.Supply, Quest.Race, Quest.Duel, Quest.Waves, Quest.Stray };
    public readonly List<Npc> cast = new List<Npc>(); public readonly List<Vector3> gates2 = new List<Vector3>(); public Npc rival; public Horse stray; int stage, ware; float until;
    static readonly string[] Crook = { "滾地雷", "座山虎", "獨眼龍", "鐵算盤", "過山風", "一枝花" };

    public List<Quest> Today(Site s) { var r = new System.Random(day * 131 + World.Sites.IndexOf(s) * 7); return Odd.OrderBy(_ => r.Next()).Take(3).ToList(); }
    static string OddName(Quest q) => q switch { Quest.Hunt => "緝拿大盜：打倒躲在野外的匪首", Quest.Hostage => "營救人質：打退綁匪，把人帶回來", Quest.Scout => "偵察敵情：摸近據點看清楚，再回報", Quest.Supply => "採買：弄五箱貨物送來", Quest.Race => "賽馬：騎馬在時限內跑完全程", Quest.Duel => "比武：只用刀槍，和高手單挑", Quest.Waves => "守夜：擋下三波土匪", _ => "尋馬：把走失的馬騎回來" };
    static int OddPay(Quest q) => q switch { Quest.Hunt => 170, Quest.Hostage => 180, Quest.Scout => 140, Quest.Supply => 0, Quest.Race => 130, Quest.Duel => 110, Quest.Waves => 230, _ => 90 };

    void OddMenu(Npc n)
    {
        var o = Today(n.site).Select(q => ($"{OddName(q)}{(OddPay(q) > 0 ? $"　{OddPay(q)} 大洋" : "　報酬是市價的兩倍多")}", (Action)(() => Begin(q, n)))).ToList(); o.Add(("返回", () => Talk(n)));
        HUD.Menu($"{n.site.name}今天的差事", "「有幾件事正缺人手，你看看哪件合意。」", o.ToArray()); HUD.back = () => Talk(n);
    }

    static bool Reach(Vector3 a, Vector3 b) { var p = new NavMeshPath(); return World.OnNav(a, 6, out var u) && World.OnNav(b, 4, out var v) && NavMesh.CalculatePath(u, v, NavMesh.AllAreas, p) && p.status == NavMeshPathStatus.PathComplete; }
    /// <summary>離據點一段距離、走得到的野外空地。</summary>
    static Vector3 WildSpot(Site s, float min, float max)
    {
        for (int i = 0; i < 120; i++)
        {
            float a = Random.value * 6.28f, r = Random.Range(min, max), x = s.c.x + Mathf.Cos(a) * r, z = s.c.y + Mathf.Sin(a) * r;
            if (World.Shore(x, z) < 40 || World.RiverDist(x, z) < 26 || World.Sites.Any(k => Vector2.Distance(k.c, new Vector2(x, z)) < k.r + 25)) continue; var p = World.At(x, z); if (World.OnNav(p, 4, out p) && Reach(s.Pos + Vector3.right * 4, p)) return p;
        }
        return s.Pos + new Vector3(s.r + 14, 0, 0);
    }
    Npc Cast(Npc n, bool foe) { n.questTarget = foe; n.wander = 5; cast.Add(n); return n; }

    void BeginOdd(Quest q)
    {
        var s = questSite; cast.Clear(); gates2.Clear(); rival = null; stray = null; stage = 0; questReward = OddPay(q);
        switch (q)
        {
            case Quest.Train: BeginTrain(); break;
            case Quest.Hunt:
                questPos = WildSpot(s, 170, 320); rival = Cast(Npc.Make("Bandit", Fac.Bandit, questPos, Weapon.All[Random.value < .5f ? 21 : 25]), true); rival.title = "匪首「" + Crook[Random.Range(0, Crook.Length)] + "」"; rival.maxHp = rival.hp = 420; rival.dmgMul = 1.3f;
                for (int i = 0; i < 5; i++) Cast(Soldier(Fac.Bandit, questPos + new Vector3(i * 2 - 4, 0, 4), null), true); questText = $"緝拿{rival.title}"; break;
            case Quest.Hostage:
                questPos = WildSpot(s, 150, 280); for (int i = 0; i < 4; i++) Cast(Soldier(Fac.Bandit, questPos + new Vector3(i * 3 - 5, 0, 5), null), true);
                for (int i = 0; i < 3; i++) { var c = Cast(Npc.Make(i == 1 ? "CivWoman" : "CivMan", Fac.Civil, questPos + new Vector3(i * 1.6f - 1.6f, 0, -2), null), false); c.captive = 1; } questText = "打退綁匪，救出三名人質"; break;
            case Quest.Scout:
                var t = World.Sites.Where(k => k.Capturable && k != s && k.owner != s.owner && k.isle == s.isle && Flat(k.Pos, s.Pos) > 200).OrderBy(k => Flat(k.Pos, s.Pos)).Take(3).OrderBy(_ => Random.value).First();
                questPos = t.Pos; questCount = 10; gates2.Add(t.Pos); ware = World.Sites.IndexOf(t); questText = $"摸近{t.name}，待十秒看清楚佈防"; break;
            case Quest.Supply: ware = Random.Range(0, 3); questPos = s.Pos; questReward = Mathf.RoundToInt(WareBase[ware] * 5 * 2.2f) + 40; questText = $"弄五箱{Ware[ware]}送到{s.name}（{questReward} 大洋）"; break;
            case Quest.Race:
                float a0 = Random.value * 6.28f; for (int i = 0; i < 6; i++) { float r = s.r + 60; for (int k = 0; k < 8; k++, r -= 8) { var p = World.At(s.c.x + Mathf.Cos(a0 + i * 1.05f) * r, s.c.y + Mathf.Sin(a0 + i * 1.05f) * r); if (World.Shore(p.x, p.z) < 30 || !World.OnNav(p, 5, out p) || !Reach(s.Pos + Vector3.right * 4, p)) continue; gates2.Add(p); break; } }
                if (gates2.Count < 3) gates2.Add(s.Pos); questPos = gates2[0]; questText = $"騎馬到起點就開始計時，一共 {gates2.Count} 站"; break;
            case Quest.Duel:
                questPos = s.Pos + new Vector3(8, 0, -(s.kind == SiteKind.Town ? 16 : 10)); var f = Factions.Military(s.owner) ? s.owner : Fac.Zhi; rival = Cast(Npc.Make(Factions.Model[(int)f], f, questPos, Weapon.All[new[] { 0, 1, 23, 20 }[Random.Range(0, 4)]]), false);
                rival.title = "練家子"; rival.maxHp = rival.hp = 260; rival.dmgMul = .8f; rival.duel = true; rival.wander = 0; questText = "和練家子單挑，只能用刀槍棍棒"; break;
            case Quest.Waves: questPos = s.Pos; NextWave(); break;
            case Quest.Stray: questPos = WildSpot(s, 140, 260); stray = Horse.Make(questPos, Random.value * 360, false); questText = "找到走失的馬，騎回" + s.name; break;
        }
        HUD.Toast("接下差事：" + questText); HUD.Close();
    }

    void NextWave()
    {
        stage++; cast.Clear(); var at = WildSpot(questSite, questSite.r + 45, questSite.r + 75); foreach (var b in March(Fac.Bandit, at, questSite.Pos, 3 + stage)) Cast(b, true);
        questText = $"擋下土匪：第 {stage}/3 波"; HUD.Toast($"第 {stage} 波土匪來了！"); Sfx.Play("gong", Player.I.transform.position, .6f);
    }

    void OddTick()
    {
        var p = Player.I; var at = p.transform.position; bool home = questSite != null && Flat(at, questSite.Pos) < Mathf.Max(20, questSite.r * .6f);
        switch (quest)
        {
            case Quest.Hunt: if (!rival || rival.dead) QuestDone(); else questPos = rival.transform.position; break;
            case Quest.Hostage:
                var held = cast.Where(c => c && !c.dead && c.captive > 0).ToList(); if (held.Count == 0) { Fail("人質都沒了"); break; }
                if (stage == 0 && !cast.Any(c => c && !c.dead && c.questTarget) && Flat(at, held[0].transform.position) < 10) { stage = 1; foreach (var c in held) c.captive = 2; questPos = questSite.Pos; questText = $"把 {held.Count} 名人質帶回{questSite.name}"; HUD.Toast("人質得救了，帶他們回去"); }
                else if (stage == 1 && home) { questReward = questReward * held.Count / 3; QuestDone(); }
                break;
            case Quest.Scout:
                if (stage == 0) { var t = World.Sites[ware]; if (Flat(at, t.Pos) < t.r + 45) { if (--questCount <= 0) { stage = 1; questPos = questSite.Pos; questText = "看清楚了，回" + questSite.name + "報告"; HUD.Toast("佈防都記下了，回去報告"); } else questText = $"觀察{t.name}的佈防：還要 {questCount} 秒"; } }
                else if (home) QuestDone(); break;
            case Quest.Supply: if (home && cargo[ware] >= 5) { cargo[ware] -= 5; QuestDone(); } break;
            case Quest.Race:
                if (stage > 0 && Time.time > until) { Fail("時間到，沒跑完"); break; }
                if (stage > 0) questText = $"賽馬：第 {stage}/{gates2.Count} 站　剩 {until - Time.time:0} 秒";
                if (!p.horse || Flat(at, questPos) > 17) break; if (stage == 0) { float len = 0; for (int i = 1; i < gates2.Count; i++) len += Flat(gates2[i - 1], gates2[i]); until = Time.time + len / 6 + 14; HUD.Toast("開跑！"); }
                Sfx.Play("coin", at); if (++stage >= gates2.Count) QuestDone(); else questPos = gates2[stage]; break;
            case Quest.Stand: StandTick(); break; case Quest.Train: TrainTick(); break;
            case Quest.Duel: if (!rival || rival.dead) QuestDone(); else if (Flat(at, rival.transform.position) > 90) Fail("你離開了擂台"); break;
            case Quest.Waves: if (Flat(at, questSite.Pos) > 230) Fail("你丟下村子跑了"); else if (cast.All(c => !c || c.dead)) { if (stage >= 3) QuestDone(); else NextWave(); } break;
            case Quest.Stray: if (!stray || stray.dead) Fail("馬死了"); else if (p.horse == stray) { questPos = questSite.Pos; if (home) { var h = stray; p.Dismount(false); QuestDone(); Destroy(h.gameObject); } } else questPos = stray.transform.position; break;
        }
    }

    void Fail(string why) { HUD.Toast(why + "，差事失敗"); EndQuest(); }

    /// <summary>比武分出勝負：點到為止，不會死人。</summary>
    public void DuelOver(bool win, string why)
    {
        if (quest != Quest.Duel) return; if (rival) { rival.duel = false; rival.target = null; rival.hp = rival.maxHp; } if (win) { HUD.Toast("「好身手，我認輸！」"); QuestDone(); } else Fail(why);
    }

    void EndOdd()
    {
        foreach (var c in cast) if (c) { c.questTarget = c.duel = false; if (c.captive > 0) c.captive = 1; if (!c.dead) Destroy(c.gameObject, 15); } cast.Clear(); gates2.Clear(); rival = null; stray = null;
    }
}

public partial class Npc
{
    /// <summary>captive：1 被綁著 2 已獲救，跟著玩家走。duel：只和玩家單挑。</summary>
    public int captive; public bool duel;
    void CaptiveThink()
    {
        target = null; if (captive == 1) { Halt(); return; } var at = Player.I.transform.position; float d = Flat2(at - transform.position);
        if (d > 85) JumpTo(at - Player.I.CamForward * 12); else if (d > 4) Go(at, d > 12 ? 7.5f : 4.5f); else Halt();
    }
}