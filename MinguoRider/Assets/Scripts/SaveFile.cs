using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>把進度存成一個檔案，帶到別台裝置接著玩。線上版和電腦版用同一種檔案。</summary>
public partial class Game
{
    const string FileTail = ".sav"; const int FileMax = 8 << 20; public static string TestDir; string carry; static readonly Guid DownloadsId = new Guid("374DE290-123F-4565-9164-39C4925E467B");
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void MinguoFileUi(string name, string text, string title, string ok, string no); [DllImport("__Internal")] static extern int MinguoFileState(); [DllImport("__Internal")] static extern string MinguoFileText();
    static bool Shell(string path) => false; static string Downloads => Dir;
#else
    static void MinguoFileUi(string name, string text, string title, string ok, string no) { } static int MinguoFileState() => 2; static string MinguoFileText() => "";
    [DllImport("shell32.dll")] static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, uint flags, IntPtr token, out IntPtr path);
    /// <summary>瀏覽器下載的檔案會放在這裡。</summary>
    static string Downloads
    {
        get
        {
            if (TestDir != null) return TestDir; string p = null; try { if (SHGetKnownFolderPath(DownloadsId, 0, IntPtr.Zero, out var q) == 0) { p = Marshal.PtrToStringUni(q); Marshal.FreeCoTaskMem(q); } } catch (Exception) { }
            return p != null && Directory.Exists(p) ? p : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        }
    }
    static bool Shell(string args) { if (AutoTest.Running) return true; try { System.Diagnostics.Process.Start("explorer.exe", args); return true; } catch (Exception) { return false; } }
#endif

    public string FileText => JsonUtility.ToJson(Snapshot());
    public string FileName => $"民國亂世_{Chronicle.Year(day)}年{Chronicle.Month(day)}月_{DateTime.UtcNow.Add(Web.Zone):MMdd-HHmmss}{FileTail}";

    /// <summary>把現在的進度存成檔案；不會動到存檔欄位。</summary>
    public void SaveFile()
    {
        if (Coop.Guest) { HUD.Toast("在朋友的世界不能存檔"); return; } if (Player.I.dead) { HUD.Toast("倒下時不能存檔"); return; }
        if (Web.On) { StartCoroutine(Hand(FileName, FileText, "你的進度已經做成檔案。\n下載後帶到電腦版或別台裝置，選「從檔案讀取進度」就能接著玩。", "下載存檔", _ => { })); return; }
        try
        {
            string dir = Downloads, path = Path.Combine(dir, FileName); Directory.CreateDirectory(dir); File.WriteAllText(path, FileText);
            HUD.Menu("進度已存成檔案", "檔案放在電腦的「下載」資料夾：\n" + Path.GetFileName(path) + "\n\n到線上版或別台電腦，選「從檔案讀取進度」就能接著玩。", ("打開資料夾", () => { Shell($"/select,\"{path}\""); SaveMenu(); }), ("返回", SaveMenu)); HUD.back = SaveMenu;
        }
        catch (Exception e) { HUD.Toast("存檔失敗：" + e.Message); }
    }

    /// <summary>從檔案讀取進度。網頁讓玩家自己選檔案，電腦版直接列出「下載」資料夾裡的。</summary>
    public void OpenFile()
    {
        if (Web.On) { StartCoroutine(Hand("", "", "選擇從別台裝置帶來的存檔檔案。", "選擇檔案", TakeFile)); return; }
        string dir = Downloads; var o = new List<(string, Action)>();
        try
        {
            foreach (var f in new DirectoryInfo(dir).GetFiles("*" + FileTail).Where(f => f.Length < FileMax).OrderByDescending(f => f.LastWriteTimeUtc).Take(20))
            { string text; try { text = File.ReadAllText(f.FullName); } catch (Exception) { continue; } var d = Parse(text); if (d != null) o.Add(($"{Chronicle.Date(d.day)}　{StandOf(d)}　大洋 {d.money}　{HoldOf(d)}　{f.LastWriteTimeUtc.Add(Web.Zone):M/d HH:mm}", () => TakeFile(text))); }
        }
        catch (Exception e) { Debug.LogWarning("讀不到下載資料夾 " + e.Message); }
        bool none = o.Count == 0; o.Add(("打開「下載」資料夾", () => { Shell($"\"{dir}\""); OpenFile(); })); o.Add(("重新找一次", OpenFile)); o.Add(("返回", Root));
        HUD.Menu("從檔案讀取進度", none ? "「下載」資料夾裡沒有找到存檔檔案。\n\n在線上版的「存檔」選「存成檔案」，下載後放進這台電腦的「下載」資料夾，再按「重新找一次」。" : "在「下載」資料夾找到這些進度，選一個。", o.ToArray()); HUD.back = Root;
    }

    /// <summary>檢查檔案內容，再讓玩家選要放進哪一個存檔欄位。</summary>
    public void TakeFile(string text)
    {
        var d = Parse(text); if (d == null) { HUD.Menu("讀不到這個檔案", "這不是《民國亂世》的存檔，或是檔案壞掉了。\n如果檔案是比較新的版本存的，請先更新遊戲。", ("返回", Root)); HUD.back = Root; return; }
        carry = text; SlotMenu("從檔案讀取進度", $"讀到的進度　{Brief(d)}\n\n選一個欄位放進去，就會接著這份進度玩。" + Unsaved, false, false, k => Overwrite(k, true, () => { try { File.WriteAllText(SlotPath(k), carry); } catch (Exception e) { HUD.Toast("存檔失敗：" + e.Message); return; } carry = null; Load(k); }));
    }

    /// <summary>網頁：蓋一層有真按鈕的小視窗，瀏覽器才准下載和選檔案。</summary>
    IEnumerator Hand(string name, string text, string say, string ok, Action<string> done)
    {
        MinguoFileUi(name, text, Lang.T(say), Lang.T(ok), Lang.T("返回")); while (MinguoFileState() == 0) yield return null;
        if (MinguoFileState() == 1) done(MinguoFileText());
    }
}
