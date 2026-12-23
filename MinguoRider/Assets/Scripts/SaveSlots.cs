using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>開始畫面、五個存檔欄位與自動存檔。欄位 0 是自動存檔，1 沿用舊的 save.json。</summary>
public partial class Game
{
    public const int SlotCount = 5; public int slot = 1; public bool title; string pristine; float autoT;
    static string Dir => Application.persistentDataPath;
    public static string SlotPath(int k) => Path.Combine(Dir, (AutoTest.Running ? "test_" + AutoTest.Part + "_" : "") + (k == 0 ? "save_auto.json" : k == 1 ? "save.json" : $"save{k}.json"));
    static string SlotName(int k) => k == 0 ? "自動存檔" : "存檔 " + k;

    /// <summary>讀出存檔內容；檔案不存在、毀損或版本不符時回傳 null。</summary>
    static SaveData ReadSlot(int k)
    {
        try
        {
            if (!File.Exists(SlotPath(k))) return null; var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(SlotPath(k)));
            return d != null && d.owners != null && d.owners.Length == World.Sites.Count && d.rel != null && d.rel.Length == Factions.N && d.wars != null && d.wars.Length == war.Length ? d : null;
        }
        catch (Exception e) { Debug.LogWarning("存檔無法讀取 " + e.Message); return null; }
    }

    static string Describe(int k)
    {
        if (!File.Exists(SlotPath(k))) return SlotName(k) + "　（空的）";
        var d = ReadSlot(k); if (d == null) return SlotName(k) + "　（舊版或損壞，無法讀取）";
        int own = d.owners.Count(x => x == (int)Fac.Player); string rank = d.leader ? "世界領導者" : d.unified ? "一方霸主" : d.beat ? "新軍閥" : own > 0 ? "領主" : "江湖遊俠";
        return $"{SlotName(k)}　第 {d.day} 天　{rank}　大洋 {d.money}　據點 {own}　{File.GetLastWriteTime(SlotPath(k)):M/d HH:mm}";
    }

    static int Latest() => Enumerable.Range(0, SlotCount + 1).Where(k => ReadSlot(k) != null).OrderByDescending(k => File.GetLastWriteTimeUtc(SlotPath(k))).DefaultIfEmpty(-1).First();

    // ============================================================ 選單
    public void Title()
    {
        title = true; int last = Latest(); var o = new List<(string, Action)>();
        if (last >= 0) o.Add(("繼續　" + Describe(last), () => Load(last)));
        o.Add(("開新遊戲", NewMenu)); if (last >= 0) o.Add(("讀取存檔", LoadMenu));
        o.Add(("操作說明", () => { HUD.ShowHelp("返回", Title); HUD.back = Title; })); o.Add(("離開遊戲", Application.Quit));
        HUD.Menu("民國亂世", "民國初年，軍閥割據、列強環伺。\n從一匹馬、一把大刀開始，打出自己的天下。", o.ToArray()); HUD.back = Title;
    }

    public void PauseMenu()
    {
        HUD.Menu("暫停", $"目前使用：{SlotName(slot)}　　滑鼠靈敏度　{HUD.sens:0.0}", ("繼續遊戲", null), ("存檔", SaveMenu), ("讀取存檔", LoadMenu), ("開新遊戲", NewMenu), ("操作說明", () => HUD.ShowHelp()),
            ("靈敏度 +", () => { HUD.sens = Mathf.Min(6, HUD.sens + .4f); PauseMenu(); }), ("靈敏度 -", () => { HUD.sens = Mathf.Max(.4f, HUD.sens - .4f); PauseMenu(); }),
            ("存檔並回到開始畫面", () => { if (Save()) Title(); }), ("存檔並離開遊戲", () => { if (Save()) Application.Quit(); }), ("不存檔，直接離開", Application.Quit));
    }

    void Root() { if (title) Title(); else PauseMenu(); }
    string Unsaved => title ? "" : "\n目前還沒存檔的進度會消失。";

    void SlotMenu(string head, string text, bool auto, bool filled, Action<int> pick)
    {
        var o = new List<(string, Action)>();
        for (int i = auto ? 0 : 1; i <= SlotCount; i++) { int k = i; if (filled && ReadSlot(k) == null) continue; o.Add((Describe(k), () => pick(k))); }
        o.Add(("返回", Root)); HUD.Menu(head, text, o.ToArray()); HUD.back = Root;
    }

    public void SaveMenu() => SlotMenu("存檔", "選一個欄位存檔。之後按 F5 會存到同一個欄位。", false, false, k => Overwrite(k, k != slot, () => { slot = k; Save(); }));
    public void LoadMenu() => SlotMenu("讀取存檔", "選擇要讀取的進度。" + Unsaved, true, true, k => Load(k));
    public void NewMenu() => SlotMenu("開新遊戲", "選一個欄位，從頭開始新的人生。" + Unsaved, false, false, k => Overwrite(k, true, () => NewGame(k)));

    void Overwrite(int k, bool ask, Action go)
    {
        if (!ask || !File.Exists(SlotPath(k))) { go(); return; }
        HUD.Menu("蓋掉舊進度？", Describe(k) + "\n\n這個欄位已經有進度，繼續的話會被新的蓋掉。", ("確定蓋掉", () => { File.Copy(SlotPath(k), SlotPath(k) + ".bak", true); go(); }), ("返回", Root)); HUD.back = Root;
    }

    public void NewGame(int k)
    {
        slot = k; Apply(JsonUtility.FromJson<SaveData>(pristine)); foreach (var h in Heroes) h.metBefore = false;
        title = false; Write(k); EditFace(() => { Write(k); HUD.ShowHelp(); });
    }

    // ============================================================ 存與讀
    void Write(int k)
    {
        string tmp = SlotPath(k) + ".tmp"; File.WriteAllText(tmp, JsonUtility.ToJson(Snapshot())); File.Copy(tmp, SlotPath(k), true); File.Delete(tmp);   // 先寫暫存檔，寫到一半當機也不會毀掉舊進度
    }

    public bool Save()
    {
        if (Player.I.dead) { HUD.Toast("倒下時不能存檔"); return false; }
        try { Write(slot); } catch (Exception e) { HUD.Toast("存檔失敗：" + e.Message); return false; }
        HUD.Toast($"已存到{SlotName(slot)}（F9 讀取）"); return true;
    }

    public void Load() => Load(slot);
    public void Load(int k)
    {
        var d = ReadSlot(k); if (d == null) { HUD.Toast(File.Exists(SlotPath(k)) ? "存檔版本不符或損壞，無法讀取" : "沒有存檔"); if (title) Title(); return; }
        slot = k > 0 ? k : Mathf.Clamp(d.slot, 1, SlotCount); title = false; Apply(d); HUD.Toast("讀檔完成：" + SlotName(k));
    }

    /// <summary>每五分鐘與每天早上自動存一次；倒下或大會戰進行中先不存。</summary>
    void AutoSave()
    {
        if (AutoTest.Running || (autoT += 1) < 300 || Player.I.dead || battle != null && battle.live) return;
        autoT = 0; try { Write(0); HUD.Toast("已自動存檔"); } catch (Exception e) { HUD.Toast("自動存檔失敗：" + e.Message); }
    }

    /// <summary>清空上一局留在場上的東西，避免混進另一份進度。</summary>
    void ClearField()
    {
        var p = Player.I; downT = -1; over = false; if (p.dead) p.Respawn(p.transform.position); else p.Teleport(p.transform.position);
        EndQuest(); foreach (var s in World.Sites) { if (s.live) Unload(s); s.progress = 0; s.hold = UnityEngine.Random.Range(180, 420); }
        foreach (var a in Actor.All.ToArray()) if (a is Npc n && !n.follower) Destroy(n.gameObject);
        foreach (var h in Horse.All.ToArray()) Destroy(h.gameObject);
        foreach (var v in Vehicle.All.ToArray()) Destroy(v.gameObject);
        foreach (var k in Pickup.All.ToArray()) Destroy(k.gameObject);
        Pickup.All.Clear(); wildlings.Clear(); shipments.Clear(); battle = null; battleCd = 100; fallCd = 120; autoT = 0; order = 0; lastSeen = -99; p.stamina = 100; HUD.ClearLog();
        foreach (var a in armies) a.wait = UnityEngine.Random.Range(20, 120);
    }
}
