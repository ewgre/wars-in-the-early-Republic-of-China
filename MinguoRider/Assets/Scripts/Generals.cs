using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>敵將：打倒後成為俘虜，可以招降、換贖金、放走或處決。招降要答對三題，題目問的是他心裡在想什麼。少了將領的勢力，下個月會提拔一位新人。</summary>
public partial class Game
{
    public class Captive { public string name; public Fac fac; public int army, ask; public bool fresh; }
    public readonly List<Captive> captives = new List<Captive>(); public const int HeroBase = 6, GeneralMax = 6, CaptiveMax = 8, Ransom = 200; const string Acting = "代理將領"; public int quizRight;      // quizRight：測試用，正確的是第幾個
    public int GeneralCount => Heroes.Length - HeroBase;
    static int Seed(string s) { int k = 7; foreach (char c in s) k = (k * 31 + c) & 0xffffff; return k; }

    // ------------------------------------------------------------ 他在想什麼：0 一統中國 1 替百姓討公道 2 天下太平 3 自己的前程
    static int Ideal(Captive c) => c.fac == Fac.Red ? 1 : c.fac == Fac.Nra ? 0 : Seed(c.name) / 7 % 4;
    static readonly string[] IdealHint = { "他盯著你帳裡的地圖，說：「一塊一塊的，看了就難受。」", "他被押走時，還叫你的人別踩壞路邊的莊稼。", "他看著戰場上的死傷，嘆了一口氣，很久沒有說話。", "他一坐下就問，你手下的將軍一個月領多少大洋。" };
    static readonly string[][] Quiz =
    {
        new[] { "「你說說看，我打了這麼多年仗，為的是什麼？」", "把分裂的中國合成一個", "替受欺負的人討個公道", "讓天下人都不用再打仗", "闖出自己的一番名堂" },
        new[] { "「要是明天就不打仗了，你猜我第一件事會做什麼？」", "去看看統一的國家長什麼樣子", "把被搶走的田還給種田的人", "把槍埋了，從此不碰", "給自己蓋一座氣派的大宅子" },
        new[] { "「弟兄問我為什麼要拼命，我是怎麼回答的？」", "國家不能四分五裂", "我們要替老百姓撐腰", "打完這一仗，子孫就不用再打", "跟著我，升官發財少不了你" },
        new[] { "「你覺得哪一種人，我最看不起？」", "割據一方、只顧地盤的人", "欺負百姓的人", "愛打仗、不把人命當回事的人", "有本事卻不敢出頭的人" },
        new[] { "「我要是跟了你，你打算給我什麼？」", "一張統一中國的地圖，一起把它填滿", "一支不搶百姓一粒米的軍隊", "一個不用再打仗的將來", "官職、兵權和大洋" },
        new[] { "「將來別人怎麼說我，我聽了才會高興？」", "他幫忙把國家合了起來", "他是替百姓出頭的好漢", "他讓天下太平了", "他是當代最威風的將軍" }
    };

    /// <summary>打倒敵方部隊的將領就擒住他。</summary>
    void LordDown(Npc n, Actor from)
    {
        if (n.army == null || n.title != n.army.lord || from == null || from.fac != Fac.Player) return; if (RoamerOf(from) != null) { HUD.Toast($"{RoamerOf(from).name}打退了{n.title}，把他放了回去"); return; } int at = armies.IndexOf(n.army); Sfx.Play("gong", Player.I.transform.position, .6f);
        if (at < 0 || at >= ArmyBase || n.army.lord == Acting || captives.Count >= CaptiveMax) { money += Ransom; HUD.Toast($"擒獲敵將{n.title}！換得贖金 {Ransom} 大洋"); return; }
        captives.Add(new Captive { name = n.title, fac = n.army.fac, army = at, fresh = true }); n.army.lord = Acting; n.army.vacant = day + 1; HUD.Toast($"擒獲敵將{n.title}！打完這一仗再處置他");
    }

    /// <summary>每秒：打完了就帶俘虜來見你；缺將領的部隊到了下個月就提拔新人。</summary>
    void GeneralTick()
    {
        foreach (var a in armies) if (a.vacant > 0 && day >= a.vacant) { a.vacant = 0; if (defeated[(int)a.fac]) continue; a.lord = NewLord(a.fac); a.wait = Mathf.Min(a.wait, 60); foreach (var u in a.units) if (u && !u.dead) { u.title = a.lord; break; } HUD.News($"{Factions.Name[(int)a.fac]}提拔{a.lord}為新將領"); }
        var c = captives.FirstOrDefault(x => x.fresh); if (c == null || HUD.Modal || Player.I.dead || battle != null && battle.live || FoeNear(Player.I.transform.position, 60)) return; c.fresh = false; CaptiveMenu(c);
    }
    string NewLord(Fac f) { for (int k = 0; ; k++) { string n = f == Fac.Japan ? FullName(JapanName + Random.Range(0, JSur.Length / 2), Random.Range(0, JGiv.Length / 2)) : FullName(Random.Range(0, Sur.Length / 2), Random.Range(0, Giv.Length / 2)); if (k > 40 || !armies.Any(a => a.lord == n) && !captives.Any(c => c.name == n) && !Heroes.Any(h => h.name == n)) return n; } }
    static string FirstLord(int i) => Factions.Of((Fac)(i / 2 + 1)).lords[i % 2];

    // ------------------------------------------------------------ 處置俘虜
    public void CaptivesMenu()
    {
        var o = captives.Select(x => { var c = x; return ($"{c.name}　{Factions.Name[(int)c.fac]}將領", (Action)(() => CaptiveMenu(c))); }).ToList(); o.Add(("返回", Codex)); HUD.Menu("俘虜的敵將", captives.Count == 0 ? "現在沒有俘虜。" : "選一個人，決定怎麼處置他。", o.ToArray()); HUD.back = Codex;
    }
    public void CaptiveMenu(Captive c)
    {
        c.fresh = false; int i = (int)c.fac; var o = new List<(string, Action)>(); Action me = () => CaptiveMenu(c);
        o.Add((day < c.ask ? "招降：他還在氣頭上，下個月再談" : GeneralCount >= GeneralMax ? $"招降：你手下已經有 {GeneralMax} 名降將" : "招降：和他談談", () => { if (day < c.ask || GeneralCount >= GeneralMax) me(); else Persuade(c); }));
        o.Add(($"換贖金　{Ransom} 大洋", () => { money += Ransom; Sfx.Play("coin", Player.I.transform.position); Free(c); HUD.Toast($"{c.name}被贖了回去，收到 {Ransom} 大洋"); HUD.Close(); }));
        o.Add(("放他走　他那一派會記得這份人情", () => { AddRel(c.fac, 12); Kar(3); Free(c); HUD.Toast($"你放走了{c.name}"); HUD.Close(); }));
        o.Add(("處決", () => { HUD.Menu(c.name, $"處決{c.name}？\n\n他再也不會回來。{Factions.Name[i]}會更恨你，你的名聲也會變差。", ("處決", () => { AddRel(c.fac, -20); Kar(-8); captives.Remove(c); HUD.Toast($"{c.name}被處決了"); HUD.News($"{Factions.Name[i]}將領{c.name}被處決"); HUD.Close(); }), ("再想想", me)); HUD.back = me; }));
        o.Add(("先關著", null)); HUD.Menu(c.name, $"{Factions.Name[i]}將領，現在是你的俘虜。\n\n{IdealHint[Ideal(c)]}\n\n招降要答對三題，答錯就得等下個月。", o.ToArray());
    }
    /// <summary>他回到原本的部隊，頂替他的人讓位。</summary>
    void Free(Captive c) { captives.Remove(c); if (defeated[(int)c.fac] || c.army >= armies.Count) return; var a = armies[c.army]; a.lord = c.name; a.vacant = 0; a.wait = Mathf.Max(a.wait, 120); }

    /// <summary>連問三題，每題三個選項，全部說中他的心思才肯加入。</summary>
    void Persuade(Captive c)
    {
        c.ask = day + 1; var q = Enumerable.Range(0, Quiz.Length).OrderBy(_ => Random.value).Take(3).ToArray(); int own = Ideal(c); Ask(0);      // 一開口就算談過了，中途走開也要等下個月
        void Ask(int k)
        {
            var t = Quiz[q[k]]; var l = Enumerable.Range(0, 4).Where(x => x != own).OrderBy(_ => Random.value).Take(2).Append(own).OrderBy(_ => Random.value).ToArray(); quizRight = Array.IndexOf(l, own);
            HUD.Menu(c.name, $"第 {k + 1} 題，共 3 題\n\n{t[0]}", l.Select(x => (t[x + 1], (Action)(() => { if (x != own) No(); else if (k < 2) Ask(k + 1); else Yes(); }))).ToArray());
        }
        void No() => HUD.Menu(c.name, "「你根本不懂我。」\n\n他轉過頭，不再說話。下個月可以再談。", ("知道了", null));
        void Yes()
        {
            captives.Remove(c); var h = AddGeneral(c.name, c.fac); JoinHero(h); Sfx.Play("gong", Player.I.transform.position, .7f); HUD.News($"{Factions.Name[(int)c.fac]}將領{c.name}歸順了你");
            HUD.Menu(c.name, $"「這世上，總算有人懂我。這條命，以後就交給你了。」\n\n{c.name}加入了隊伍。他可以帶兵打仗，也可以派去守城；有他鎮守的城，守軍會多 {GuardPlus} 人。", ("歡迎", null), ("看看他的本事", () => HeroMenu(h)));
        }
    }

    // ------------------------------------------------------------ 降將：和夥伴一樣帶兵、守城、升級
    static int GuardPlus => Web.Pick(8, 6, 4);
    static int GeneralGuard(Site s) { if (!I || I.Heroes.Length <= HeroBase) return 0; for (int i = HeroBase; i < I.Heroes.Length; i++) if (I.Heroes[i].guard == s) return GuardPlus; return 0; }
    Hero AddGeneral(string name, Fac f)
    {
        int k = Seed(name) % 3; var h = new Hero
        {
            name = name, from = f, role = "降將", model = Factions.Model[(int)f], cost = 60, likes = 1, intro = "原本是敵軍的將領，後來歸順了你。", hint = "他只服懂他的人", forte = new[] { "會帶兵，一開始就能帶不少人", "衝鋒在前，馬上功夫了得", "守城老手，挨得住打" }[k],
            hp0 = new[] { 280, 300, 400 }[k], dmg = new[] { 1.4f, 1.6f, 1.35f }[k], melee = new[] { 1, 1.25f, 1.1f }[k], aim = new[] { .85f, 1.05f, 1 }[k], speed = k == 1 ? 1.1f : 1, tough = new[] { .85f, .8f, .6f }[k], lead = new[] { 16, 10, 12 }[k],
            cap = new[] { new[] { 10, 10, 10, 20 }, new[] { 12, 18, 6, 12 }, new[] { 20, 8, 8, 14 } }[k], start = new[] { new[] { -1, -1, -1, 12, 15 }, new[] { -1, -1, -1, 11, -1 }, new[] { -1, -1, -1, 12, -1 } }[k], w = Weapon.All[new[] { 7, 20, 5 }[k]], mounted = k == 1, metBefore = true
        };
        h.start.CopyTo(h.worn, 0); h.arm = h.w; Heroes = Heroes.Append(h).ToArray(); return h;
    }
    void DropGeneral(Hero h)
    {
        int at = Array.IndexOf(Heroes, h); if (at < HeroBase) return; Relieve(h, true); foreach (var r in rear) if (r.lead == h) r.lead = null; if (h.npc) { party.Remove(h.npc); if (h.npc.site != null) h.npc.site.npcs.Remove(h.npc); Destroy(h.npc.gameObject); } h.npc = null; Heroes = Heroes.Where(x => x != h).ToArray();
    }
    void DismissMenu(Hero h) { HUD.Menu(h.name, $"讓{h.name}離開？他帶的兵會留給你，但他不會再回來。", ("讓他走", () => { DropGeneral(h); HUD.Toast($"{h.name}離開了隊伍"); HUD.OpenParty(); }), ("再想想", () => HeroMenu(h))); HUD.back = () => HeroMenu(h); }

    /// <summary>世界知識裡的將領現況。</summary>
    public string LordNow(int nation, int i, Lore.Bond bond) { string n = Factions.Nations[nation].lords[i]; if (captives.Any(c => c.name == n)) return "被你俘虜"; if (Heroes.Skip(HeroBase).Any(h => h.name == n)) return "已歸順你"; var a = armies[nation * 2 + i]; return a.lord == n ? "將領・" + bond : a.vacant > 0 ? "職位空缺" : "現任　" + a.lord; }

    void SaveGenerals(SaveData d)
    {
        d.genName = Heroes.Skip(HeroBase).Select(h => h.name).ToArray(); d.genFac = Heroes.Skip(HeroBase).Select(h => (int)h.from).ToArray(); d.capName = captives.Select(c => c.name).ToArray(); d.capInfo = captives.SelectMany(c => new[] { (int)c.fac, c.army, c.ask }).ToArray(); d.lordName = armies.Take(ArmyBase).Select(a => a.lord).ToArray(); d.lordDay = armies.Take(ArmyBase).Select(a => a.vacant).ToArray();
    }
    /// <summary>降將的人數要先對上，後面照順序讀夥伴的資料才不會錯位。</summary>
    void LoadGenerals(SaveData d) { foreach (var h in Heroes.Skip(HeroBase).ToArray()) DropGeneral(h); if (d.genName != null && d.genFac != null && d.heroes.Length == HeroBase + d.genName.Length) for (int i = 0; i < d.genName.Length; i++) Scatter(AddGeneral(d.genName[i], (Fac)d.genFac[i])); }
    /// <summary>舊存檔沒有俘虜，將領都還是原來的人。</summary>
    void LoadLords(SaveData d)
    {
        captives.Clear(); if (d.capName != null && d.capInfo != null) for (int i = 0; i < d.capName.Length && i * 3 + 2 < d.capInfo.Length; i++) captives.Add(new Captive { name = d.capName[i], fac = (Fac)d.capInfo[i * 3], army = d.capInfo[i * 3 + 1], ask = d.capInfo[i * 3 + 2] });
        bool ok = d.lordName != null && d.lordName.Length == ArmyBase && d.lordDay != null; for (int i = 0; i < ArmyBase && i < armies.Count; i++) { armies[i].lord = ok && !string.IsNullOrEmpty(d.lordName[i]) ? d.lordName[i] : FirstLord(i); armies[i].vacant = ok ? d.lordDay[i] : 0; }
    }
}
