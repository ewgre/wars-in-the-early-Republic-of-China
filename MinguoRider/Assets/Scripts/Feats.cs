using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>成就：每秒看一次目前的進度，達成就記進存檔。順序就是存檔編號，只能往後加。</summary>
public partial class Game
{
    public class Feat { public string name, text; public Func<Game, int> now; public int goal = 1; public int[] gift; }
    static Feat F(string name, string text, int goal, Func<Game, int> now, params int[] gift) => new Feat { name = name, text = text, goal = goal, now = now, gift = gift };
    static int B(bool x) => x ? 1 : 0;
    int LegendsFound => Enumerable.Range(8, 12).Count(Found);
    static bool Beach(Game g, int island) => g.pacificState[island * 4 + 1] == 1 && g.allegiance != Fac.Japan;
    public const int SteelGear = 28, FatigueGear = 29;

    public static readonly Feat[] Feats =
    {
        F("初次交鋒", "打倒第一個敵人", 1, g => g.kills),
        F("百人斬", "打倒 100 個敵人", 100, g => g.kills),
        F("千人斬", "打倒 1000 個敵人", 1000, g => g.kills),
        F("招兵買馬", "手下有 10 名士兵", 10, g => g.OwnMen),
        F("一呼百應", "手下有 100 名士兵", 100, g => g.OwnMen),
        F("桃園結義", "同時有 3 名夥伴", 3, g => g.Heroes.Count(h => h.joined)),
        F("一城之主", "擁有第一座據點", 1, g => g.Owned),
        F("割據一方", "擁有 5 座據點", 5, g => g.Owned),
        F("半壁江山", "擁有 15 座據點", 15, g => g.Owned),
        F("一統天下", "統一全國", 1, g => B(g.unified)),
        F("步步高升", "在一個勢力裡升到最高軍階", 4, g => g.allegiance == Fac.Player ? 0 : g.GradeIndex),
        F("家財萬貫", "身上有 10000 塊大洋", 10000, g => g.money),
        F("駿馬成群", "馬廄裡有 5 匹馬", 5, g => g.steeds.Count),
        F("神兵在手", "取得一件傳奇武器", 1, g => g.LegendsFound),
        F("神兵譜", "取得全部傳奇武器", 12, g => g.LegendsFound),
        F("下南洋", "踏上呂宋、北婆羅洲或硫磺島", 1, g => B(World.Pacific.Any(p => Vector3.Distance(Player.I.transform.position, p) < 120))),
        F("灘頭堡", "和盟軍一起拿下呂宋或硫磺島的灘頭", 1, g => B(Beach(g, 0) || Beach(g, 2)), SteelGear, FatigueGear),
        F("橫掃太平洋", "和盟軍一起拿下三座島的灘頭", 3, g => B(Beach(g, 0)) + B(Beach(g, 1)) + B(Beach(g, 2)))
    };

    readonly HashSet<int> feats = new HashSet<int>(); float featT; bool featQuiet;
    public int FeatCount => feats.Count;
    public bool HasFeat(int i) => feats.Contains(i);
    int[] FeatIds() => feats.OrderBy(i => i).ToArray();
    void LoadFeats(int[] d) { feats.Clear(); featT = 0; featQuiet = d == null; if (d != null) foreach (int i in d) if (i >= 0 && i < Feats.Length) feats.Add(i); }

    /// <summary>舊存檔第一次讀進來時，早就做到的一次補上，只提示總數。</summary>
    internal void FeatTick(bool force = false)
    {
        if (Coop.Guest || title || over || !Player.I || !force && Time.time < featT) return;
        featT = Time.time + 1; int filled = 0;
        for (int i = 0; i < Feats.Length; i++)
        {
            var f = Feats[i]; if (feats.Contains(i) || f.now(this) < f.goal) continue;
            feats.Add(i); filled++;
            if (!featQuiet) { HUD.Toast($"達成成就：{f.name}"); Sfx.Play("gong", Player.I.transform.position, .5f); }
            if (f.gift.Length == 0) continue;
            foreach (int k in f.gift) Player.I.Receive(Item.GearBase + k);
            HUD.Toast("獲得美軍迷彩鋼盔和太平洋野戰服，打開庫存就能穿上");
        }
        if (featQuiet && filled > 0) HUD.Toast($"已補上 {filled} 項成就");
        featQuiet = false;
    }

    public void FeatMenu()
    {
        FeatTick(true); var o = new List<(string, Action)>();
        for (int i = 0; i < Feats.Length; i++)
        {
            var f = Feats[i]; bool done = feats.Contains(i); int now = Mathf.Clamp(f.now(this), 0, f.goal);
            string tail = done || f.goal == 1 ? "" : $"　{now}/{f.goal}";
            o.Add(((done ? "已達成　" : "未達成　") + Lang.T(f.name) + tail, () =>
            {
                HUD.Menu(f.name, f.text + (f.gift.Length > 0 ? "\n\n獎勵：美軍迷彩鋼盔、太平洋野戰服" : ""), ("返回", FeatMenu)); HUD.back = FeatMenu;
            }));
        }
        o.Add(("返回", LordMenu)); HUD.Menu("成就", $"已達成 {FeatCount}/{Feats.Length}", o.ToArray()); HUD.back = LordMenu;
    }
}

public partial class Player { public void Receive(int item) => PutAway(item); }

public partial class AutoTest
{
    /// <summary>兩個程式：朋友看得到房主那邊的軍艦、美軍和沉船。</summary>
    IEnumerator<object> PartSea(bool host)
    {
        yield return W(1); HUD.Close(); WipeAll(); P.hp = P.maxHp = 1e6f; float t = Time.realtimeSinceStartup; var isle = World.Pacific[2];
        if (host)
        {
            G.day = (34 - Chronicle.Start) * 12 + 2; World.Hour = 10; P.Teleport(World.At(isle.x, isle.z - 13)); G.PacificTick(); Coop.Open();
            foreach (var n in Actor.All.OfType<Npc>().Where(n => n && n.ocean > 0)) n.hp = n.maxHp = 1e6f;
            while (!Coop.AnyFriend && Time.realtimeSinceStartup - t < 60) yield return null; Check("朋友到了", Coop.AnyFriend); if (!Coop.AnyFriend) yield break;
            G.pacificState[10] = G.pacificState[11] = 100; yield return W(12); G.pacificState[10] = 0; yield return W(9); Coop.Stop();
        }
        else
        {
            while (!Coop.Guest && Time.realtimeSinceStartup - t < 60) { Coop.Join("127.0.0.1"); yield return W(1); }
            float s = Time.realtimeSinceStartup; while (G.ShipsSeen < 2 && Time.realtimeSinceStartup - s < 10) yield return null; HUD.Close(); P.hp = P.maxHp = 1e6f;
            Check("朋友看得到兩艘軍艦", G.ShipsSeen == 2, $"{G.ShipsSeen} 艘　{(G.friendOcean == null ? "沒收到" : string.Join(",", G.friendOcean))}　月 {G.day} 階段 {Game.PacificPhase(G.day, 2)}　離島 {Vector3.Distance(P.transform.position, isle):0}"); int gi = Coop.Puppets.Count(n => n && n.Suit && n.Suit.PacificKit); Check("朋友看得到美軍軍服", gi > 0, $"{gi} 人");
            P.TestLook(0, 6); yield return W(2.5f); yield return Shot("sea_friend"); s = Time.realtimeSinceStartup; while (G.ShipsSeen > 1 && Time.realtimeSinceStartup - s < 14) yield return null;
            Check("沉船同步", G.ShipsSeen == 1, $"{G.ShipsSeen} 艘"); Coop.Leave("測試結束");
        }
    }

    IEnumerator<object> PartFeats()
    {
        yield return W(.6f); HUD.Close(); WipeAll(); G.slot = 4; string file = Game.SlotPath(4); if (!System.IO.Path.GetFileName(file).StartsWith("test_feats_")) throw new InvalidOperationException("test slot only"); P.maxHp = P.hp = 1e6f; P.ClearGear(); G.kills = 0; G.money = 0;
        G.FeatTick(true); int zero = G.FeatCount; Check("一開始沒有戰果成就", !G.HasFeat(0) && !G.HasFeat(11));
        G.kills = 100; G.FeatTick(true); Check("打倒一百人", G.HasFeat(0) && G.HasFeat(1) && !G.HasFeat(2));
        G.money = 10000; G.FeatTick(true); G.money = 5; G.FeatTick(true); Check("花掉錢後成就還在", G.HasFeat(11));
        var isle = World.Pacific[2]; G.day = (34 - Chronicle.Start) * 12 + 2; P.Teleport(World.At(isle.x, isle.z - 13)); G.PacificTick(); foreach (var n in Actor.All.OfType<Npc>().Where(n => n && n.ocean == 2).ToArray()) UnityEngine.Object.Destroy(n.gameObject); World.Hour = 10; yield return W(.4f); G.FeatTick(true);
        Check("踏上南洋", G.HasFeat(15)); G.pacificState[9] = 0; Check("仗沒打完沒有獎勵", !G.HasFeat(16) && !P.HasGear(Game.SteelGear));
        G.pacificState[9] = 1; G.FeatTick(true); Check("拿下灘頭得到美軍軍服", G.HasFeat(16) && P.HasGear(Game.SteelGear) && P.HasGear(Game.FatigueGear));
        int bagN = P.bag.Count; G.FeatTick(true); Check("獎勵只給一次", P.bag.Count == bagN);
        P.bag.Remove(Item.GearBase + Game.SteelGear); P.bag.Remove(Item.GearBase + Game.FatigueGear); P.Wear(Game.SteelGear); P.Wear(Game.FatigueGear); P.maxHp = P.hp = 1e6f; Check("穿得上", P.worn[0] == 28 && P.worn[1] == 29, G.GearSummary());
        Check("商店不賣", World.Sites.All(s => !Gear.All[28].Sold(s) && !Gear.All[29].Sold(s)));
        G.FeatMenu(); yield return W(.3f); Check("成就選單", HUD.Find("已達成　" + Lang.T("灘頭堡")) >= 0, HUD.LastTitle); yield return Shot("feats_menu"); HUD.Close();
        for (int s = 0; s < 2; s++)
        {
            P.face[0] = s; P.Reshape(); yield return W(.3f); P.TestLook(155, 4); yield return W(.6f); yield return Shot("feats_player" + s);
        }
        P.TestLook(-20, 4); yield return W(.6f); yield return Shot("feats_player_back"); P.face[0] = 0; P.Reshape();
        var us = Actor.All.OfType<Npc>().Where(n => n && n.ocean == 1 && !n.dead && n.Suit).ToArray(); Check("美軍穿太平洋軍服", us.Length > 0 && us.All(n => n.Suit.PacificKit), $"{us.Length} 人");
        if (us.Length > 0)
        {
            var hud = UnityEngine.Object.FindFirstObjectByType<HUD>(); if (hud) hud.enabled = false; P.enabled = false; var man = us[0]; man.enabled = false; var legs = man.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (legs) legs.enabled = false; man.Suit.Freeze("Idle", .3f); var b = man.Suit.transform.position; var cam = Camera.main; cam.fieldOfView = 36;
            foreach (var (yaw, tag) in new[] { (180, "front"), (150, "side"), (20, "back") }) { man.Suit.transform.rotation = Quaternion.Euler(0, yaw, 0); cam.transform.position = b + new Vector3(-.4f, 1.5f, -2.5f); cam.transform.LookAt(b + Vector3.up * 1.2f); yield return W(.4f); yield return Shot("feats_gi_" + tag); }
            P.enabled = true; if (hud) hud.enabled = true;
        }
        G.Save(); G.Load(4); yield return W(.6f); HUD.Close(); Check("成就存讀", G.HasFeat(1) && G.HasFeat(16) && P.worn[0] == 28);
        string saved = System.IO.File.ReadAllText(file), old = System.Text.RegularExpressions.Regex.Replace(saved, "\\\"feats\\\":\\[[^\\]]*\\],?", ""); Check("模擬沒有成就的舊檔", old != saved);
        System.IO.File.WriteAllText(file, old); G.Load(4); HUD.Close(); G.FeatTick(true); Check("舊檔照進度補上", G.HasFeat(1) && !G.HasFeat(2) && !G.HasFeat(11));
    }
}
