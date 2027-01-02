using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>開始畫面、五個存檔欄位與自動存檔。欄位 0 是自動存檔，1 沿用舊的 save.json。</summary>
public partial class Game
{
    public const int SlotCount = 5; public int slot = 1; public bool title; string pristine; float autoT;
    static string dir; /// <summary>瀏覽器的存檔位置跟著網址走；平台每次更新網址可能不同，所以平台版固定放在同一個資料夾。</summary>
    static string Dir { get { if (dir == null) { dir = Web.Portal ? "/idbfs/minguo" : Application.persistentDataPath; if (Web.Portal) System.IO.Directory.CreateDirectory(dir); } return dir; } }
    public static string SlotPath(int k) => Path.Combine(Dir, (AutoTest.Running ? "test_" + AutoTest.Part + "_" : "") + (k == 0 ? "save_auto.json" : k == 1 ? "save.json" : $"save{k}.json"));
    static string SlotName(int k) => k == 0 ? "自動存檔" : "存檔 " + k;

    /// <summary>讀出存檔內容；檔案不存在、毀損或版本不符時回傳 null。</summary>
    static SaveData ReadSlot(int k)
    {
        try
        {
            return File.Exists(SlotPath(k)) ? Parse(File.ReadAllText(SlotPath(k))) : null;
        }
        catch (Exception e) { Debug.LogWarning("存檔無法讀取 " + e.Message); return null; }
    }
    static SaveData Parse(string text)
    {
        try
        {
            var d = JsonUtility.FromJson<SaveData>(text);
            if (OldMap(d)) return Move(d); Grow(d); Stretch(d);
            return d != null && d.owners != null && d.owners.Length == World.Sites.Count && d.rel != null && d.rel.Length == Factions.N && d.wars != null && d.wars.Length == war.Length ? d : null;
        }
        catch (Exception e) { Debug.LogWarning("存檔無法讀取 " + e.Message); return null; }
    }

    /// <summary>後來才加的據點（漁村、台灣、日本，再來是各省省城）接在名單最後，舊進度補上它們的開局狀態。</summary>
    static void Grow(SaveData d)
    {
        int n = World.Sites.Count; int had = d?.owners?.Length ?? 0; if (had != 85 && had != 108 && had != 149 || n <= had) return; var f = JsonUtility.FromJson<SaveData>(I.pristine); T[] Pad<T>(T[] a, T[] b) => a == null || a.Length != had ? b : a.Concat(b.Skip(had)).ToArray();
        d.owners = Pad(d.owners, f.owners); d.loyalty = Pad(d.loyalty, f.loyalty); d.tax = Pad(d.tax, f.tax); d.recruits = Pad(d.recruits, f.recruits); d.troops = Pad(d.troops, f.troops); if (d.vaultAt != null) d.vaultAt = Pad(d.vaultAt, f.vaultAt); if (d.cash != null) d.cash = Pad(d.cash, f.cash); if (d.gov != null) d.gov = Pad(d.gov, f.gov); if (d.plot != null) d.plot = Pad(d.plot, f.plot);
    }

    /// <summary>第 5 版把地圖放大了：人在據點附近就留在據點旁的同一個位置，其他地方照比例換算。</summary>
    static void Stretch(SaveData d)
    {
        if (d == null || d.ver >= 5 || d.owners == null || d.owners.Length != World.Sites.Count) return; Vector3 Put(Vector3 p)
        {
            var s = World.Sites.OrderBy(k => (k.c / World.Big - new Vector2(p.x, p.z)).sqrMagnitude).First(); var off = new Vector2(p.x, p.z) - s.c / World.Big; if (off.magnitude < s.r + 20) return World.At(s.c.x + off.x, s.c.y + off.y); return World.At(p.x * World.Big, p.z * World.Big);
        }
        d.pos = Put(d.pos); if (d.armyPos != null) for (int i = 0; i < d.armyPos.Length; i++) d.armyPos[i] = Put(d.armyPos[i]); d.boats = null;
        if (d.wars != null && d.wars.Length == Factions.N * Factions.N) foreach (var f in new[] { Fac.Feng, Fac.Wan }) d.wars[(int)f * Factions.N + (int)Fac.Japan] = d.wars[(int)Fac.Japan * Factions.N + (int)f] = false; d.ver = 5;
    }

    static bool OldMap(SaveData d) => d != null && d.rel != null && d.rel.Length == 16 && d.owners != null && d.owners.Length == 40 && d.wars != null && d.wars.Length == 256;

    /// <summary>舊地圖的進度：人、錢、裝備、部隊、夥伴照搬；領土與各國局勢用新地圖的開局。舊地圖上的城折成現金。</summary>
    static SaveData Move(SaveData o)
    {
        int F(int f) => f >= 10 ? f + 6 : f; int[] Units(int[] u) { var r = (int[])u.Clone(); for (int i = 0; i < r.Length; i += UnitLen) r[i] = F(r[i]); return r; }
        var d = JsonUtility.FromJson<SaveData>(I.pristine); int home = World.Sites.FindIndex(s => s.name == "青石村"), own = o.owners.Count(x => x == 0);
        d.money = o.money + own * 200; d.kills = o.kills; d.day = o.day; d.hour = o.hour; d.step = Mathf.Min(o.step, 4); d.meds = o.meds; d.all = F(o.all); d.service = o.service; d.beat = o.beat; d.hp = o.hp; d.armor = o.armor; d.gear = o.gear; d.ammo = o.ammo; d.reserve = o.reserve; d.weapons = o.weapons;
        d.heroes = o.heroes; d.heroLv = o.heroLv; d.worn = o.worn; d.own = o.own; d.bag = o.bag; d.saddle = o.saddle; d.skills = o.skills; d.face = o.face; d.shape = o.shape; d.deals = o.deals; d.cargo = o.cargo; d.horse = false; d.ownHorse = o.horse || o.ownHorse; d.ver = o.ver; d.slot = o.slot;
        for (int i = 0; i < o.rel.Length; i++) if (F(i) != (int)Fac.Japan && F(i) != (int)Fac.Bandit) d.rel[F(i)] = Mathf.Max(o.rel[i], -15);
        if (o.legends != null) for (int i = 0; i < o.legends.Length; i++) d.legends[F(i + 1) - 1] = o.legends[i];
        d.soldiers = o.soldiers; d.units = o.units == null ? null : Units(o.units); d.troopKind = o.troopKind; d.troopFac = o.troopFac?.Select(F).ToArray();
        d.stash = o.stash == null ? new int[0] : Units(o.stash); d.stashAt = o.stashAt == null ? new int[0] : o.stashAt.Select(_ => home).ToArray();      // 各地的守軍與庫存都集中到青石村
        d.storeItem = o.storeItem ?? o.vault ?? new int[0]; d.storeAt = d.storeItem.Select(_ => home).ToArray(); d.cash = new int[World.Sites.Count]; d.cash[home] = o.cash != null && o.cash.Length > 0 ? o.cash.Sum() : o.vaultMoney; d.vaultAt = new bool[World.Sites.Count]; d.vaultAt[home] = o.vaultAt != null && o.vaultAt.Any(x => x) || d.cash[home] > 0 || d.storeItem.Length > 0;
        d.moved = true; return d;
    }

    static string Describe(int k)
    {
        if (!File.Exists(SlotPath(k))) return SlotName(k) + "　（空的）";
        var d = ReadSlot(k); if (d == null) return SlotName(k) + "　（舊版或損壞，無法讀取）";
        return $"{SlotName(k)}　{Chronicle.Date(d.day)}　{StandOf(d)}　大洋 {d.money}　{HoldOf(d)}　{File.GetLastWriteTimeUtc(SlotPath(k)).Add(Web.Zone):M/d HH:mm}";
    }
    static string StandOf(SaveData d) { int own = d.owners.Count(x => x == (int)Fac.Player); return d.leader ? "世界領導者" : d.unified ? "一方霸主" : d.beat ? "新軍閥" : own > 0 ? "領主" : "江湖遊俠"; }
    static string HoldOf(SaveData d) => d.moved ? "舊地圖（讀取後搬到新地圖）" : $"據點 {d.owners.Count(x => x == (int)Fac.Player)}";
    static string Brief(SaveData d)
    {
        string rank = StandOf(d);
        return $"{Chronicle.Date(d.day)}　{rank}　大洋 {d.money}　{HoldOf(d)}";
    }

    static int Latest() => Enumerable.Range(0, SlotCount + 1).Where(k => ReadSlot(k) != null).OrderByDescending(k => File.GetLastWriteTimeUtc(SlotPath(k))).DefaultIfEmpty(-1).First();

    // ============================================================ 選單
    public void Title()
    {
        Coop.Quit(); title = true; int last = Latest(); var o = new List<(string, Action)>();
        if (last >= 0) o.Add(("繼續　" + Describe(last), () => Load(last)));
        o.Add(("開新遊戲", NewMenu)); if (last >= 0) o.Add(("讀取存檔", LoadMenu)); else if (!Web.App) o.Add(("從檔案讀取進度", OpenFile));
        if (!Web.App) o.Add(("一起玩", () => Coop.Menu(Title))); o.Add(("操作說明", () => { HUD.ShowHelp("返回", Title); HUD.back = Title; })); if (Skins.Ready) { Store.Open(); o.Add(("衣櫃", () => HUD.OpenWard(Title))); } o.Add(("設定", () => Opt.Menu(Title))); o.Add(("聲音", Sfx.Menu)); o.Add(("語言　Language", () => Lang.Menu(Title)));  if (!Web.On || Web.App) o.Add(("離開遊戲", Application.Quit));
        HUD.Menu("民國亂世", "民國初年，軍閥割據、列強環伺。\n從一匹馬、一把大刀開始，打出自己的天下。", o.ToArray()); HUD.back = Title;
    }

    public void PauseMenu()
    {
        var o = new List<(string, Action)> { ("繼續遊戲", null), ("勢力圖", HUD.OpenRealm), ("存檔", SaveMenu), ("讀取存檔", LoadMenu), ("開新遊戲", NewMenu), ("一起玩", () => Coop.Menu(PauseMenu)), ("操作說明", () => HUD.ShowHelp()), (Web.Phone ? "按鍵說明" : "自訂按鍵", () => { if (Web.Phone) HUD.ShowHelp(); else Keys.Menu(); }), ("設定", () => Opt.Menu(PauseMenu)), ("聲音", Sfx.Menu), ("語言　Language", () => Lang.Menu(PauseMenu)), ($"時間快慢　{PaceName[PaceAt]}", () => { PaceAt = (PaceAt + 1) % 3; PauseMenu(); }),
            ("靈敏度 +", () => { HUD.sens = Mathf.Min(6, HUD.sens + .4f); PauseMenu(); }), ("靈敏度 -", () => { HUD.sens = Mathf.Max(.4f, HUD.sens - .4f); PauseMenu(); }),
            ("存檔並回到開始畫面", () => { if (Save()) Title(); }), (Web.On ? "不存檔，回到開始畫面" : "存檔並離開遊戲", () => { if (Web.On) Title(); else if (Save()) Application.Quit(); }), (Web.On ? "返回遊戲" : "不存檔，直接離開", () => { if (!Web.On) Application.Quit(); }) };
        if (Web.App) o.RemoveAll(q => q.Item1 == "一起玩"); if (Skins.Ready) o.Insert(8, ("衣櫃", () => HUD.OpenWard(PauseMenu))); if (Web.HasSupport) o.Insert(o.Count - 3, ("贊助 AI token 費", () => { Web.Support(); PauseMenu(); }));
        HUD.Menu("暫停", $"目前使用：{SlotName(slot)}　　滑鼠靈敏度　{HUD.sens:0.0}", o.ToArray());
    }

    /// <summary>接著最近的進度玩；沒有存檔就回 false。</summary>
    public bool Resume() { int k = Latest(); if (k < 0) return false; Load(k); return !title; }
    public void Root() { if (title) Title(); else PauseMenu(); }
    string Unsaved => title ? "" : "\n目前還沒存檔的進度會消失。";

    void SlotMenu(string head, string text, bool auto, bool filled, Action<int> pick, (string, Action)? first = null, (string, Action)? last = null)
    {
        var o = new List<(string, Action)>(); if (first.HasValue) o.Add(first.Value);
        for (int i = auto ? 0 : 1; i <= SlotCount; i++) { int k = i; if (filled && ReadSlot(k) == null) continue; o.Add((Describe(k), () => pick(k))); }
        if (last.HasValue) o.Add(last.Value); o.Add(("返回", Root)); HUD.Menu(head, text, o.ToArray()); HUD.back = Root;
    }

    public void SaveMenu() => SlotMenu("存檔", "選一個欄位存檔。之後按 F5 會存到同一個欄位。", false, false, k => Overwrite(k, k != slot, () => { slot = k; Save(); }), null, Web.App ? ((string, Action)?)null : ("存成檔案，帶到別台裝置", SaveFile));
    public void LoadMenu() => SlotMenu("讀取存檔", "選擇要讀取的進度。" + Unsaved, true, true, k => Load(k), null, Web.App ? ((string, Action)?)null : ("從檔案讀取進度", OpenFile));
    /// <summary>手機切到別的 App 就先自動存檔，系統隨時可能把遊戲關掉；回來時停在選單。</summary>
    void OnApplicationPause(bool off)
    {
        if (!Web.App || title || over || AutoTest.Running && !testKeep || !Player.I || Player.I.dead) return; if (!off) { if (!HUD.Modal) PauseMenu(); return; }
        if (battle != null && battle.live) return; autoT = 0; try { Write(0); } catch (Exception e) { Debug.LogWarning("自動存檔失敗 " + e.Message); }
    }
    public void NewMenu() => SlotMenu("開新遊戲", (newMode == 0 ? "標準：照平常的難度。" : "史實：糧彈要花錢、欠餉會兵變、借款利息加倍、敵軍機槍與大砲更多。\n開局照民國十一年的版圖：孫傳芳、張宗昌、國民革命軍、共軍要到那一年才登場。") + "\n選一個欄位開始。" + Unsaved, false, false, k => Overwrite(k, true, () => NewGame(k)), ("模式　" + ModeName[newMode], () => { newMode = 1 - newMode; NewMenu(); }));

    void Overwrite(int k, bool ask, Action go)
    {
        if (!ask || !File.Exists(SlotPath(k))) { go(); return; }
        HUD.Menu("蓋掉舊進度？", Describe(k) + "\n\n這個欄位已經有進度，繼續的話會被新的蓋掉。", ("確定蓋掉", () => { File.Copy(SlotPath(k), SlotPath(k) + ".bak", true); go(); }), ("返回", Root)); HUD.back = Root;
    }

    public void NewGame(int k)
    {
        Coop.Quit(); DropOwe(k); slot = k; Apply(JsonUtility.FromJson<SaveData>(pristine)); rule = newMode; if (Hist) StartHist(); foreach (var h in Heroes) h.metBefore = false;
        title = false; Write(k); EditFace(() => { Write(k); HUD.Intro(); });
    }

    // ============================================================ 存與讀
    void Write(int k)
    {
        string keep = SlotPath(k) + ".oldmap"; if (File.Exists(SlotPath(k)) && !File.Exists(keep)) { bool was = false; try { was = OldMap(JsonUtility.FromJson<SaveData>(File.ReadAllText(SlotPath(k)))); } catch (Exception) { } if (was) File.Copy(SlotPath(k), keep); }      // 舊地圖的進度先留底
        string tmp = SlotPath(k) + ".tmp"; File.WriteAllText(tmp, JsonUtility.ToJson(Snapshot())); File.Copy(tmp, SlotPath(k), true); File.Delete(tmp);   // 先寫暫存檔，寫到一半當機也不會毀掉舊進度
    }

    public bool Save()
    {
        if (Coop.Guest) { HUD.Toast("在朋友的世界不能存檔"); return false; } if (Player.I.dead) { HUD.Toast("倒下時不能存檔"); return false; }
        try { Write(slot); } catch (Exception e) { HUD.Toast("存檔失敗：" + e.Message); return false; }
        HUD.Toast($"已存到{SlotName(slot)}（F9 讀取）"); return true;
    }

    public void Load() => Load(slot);
    public void Load(int k)
    {
        var d = ReadSlot(k); if (d == null) { HUD.Toast(File.Exists(SlotPath(k)) ? "存檔版本不符或損壞，無法讀取" : "沒有存檔"); if (title) Title(); return; }
        if (Coop.Guest) Coop.Quit(); slot = k > 0 ? k : Mathf.Clamp(d.slot, 1, SlotCount); title = false; Apply(d); HUD.Toast("讀檔完成：" + SlotName(k)); TakeOwe(); if (d.moved) HUD.Menu("換到新地圖", "這是舊地圖的進度，已經搬到中國大地圖。\n\n・錢、武器、裝備、技能、部隊和夥伴都還在\n・你從青石村重新出發，以前的據點每座折成 200 大洋\n・各地物品庫和留守的士兵都集中到青石村\n・各國的領土和戰爭重新開始\n\n舊檔另外留了一份備份，不會被蓋掉。", ("知道了", null));
    }

    /// <summary>每五分鐘與每天早上自動存一次；倒下或大會戰進行中先不存。</summary>
    void AutoSave()
    {
        if (AutoTest.Running || Coop.Guest || (autoT += 1) < 300 || Player.I.dead || battle != null && battle.live) return;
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
        Pickup.All.Clear(); wildlings.Clear(); shipments.Clear(); battle = null; feud = null; if (train != null) { train.Clear(); train = null; } battleCd = 100; fallCd = 120; autoT = 0; order = 0; lastSeen = -99; p.stamina = 100; HUD.ClearLog();
        foreach (var a in armies) a.wait = UnityEngine.Random.Range(20, 120);
    }
}
