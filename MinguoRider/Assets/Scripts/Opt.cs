using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>設定：戰場人數、陰影、畫面細節、解析度、張數上限。依電腦好壞自己調。</summary>
public static class Opt
{
    /// <summary>戰場人數、陰影、細節、解析度、張數。</summary>
    public const int Men = 0, Shade = 1, Detail = 2, Res = 3, Fps = 4, Stick = 5, StickAt = 6; static readonly int[] at = { 1, 2, 1, 0, 0, 0, 1 }; static readonly string[] key = { "men", "shade", "detail", "res", "fps", "stick", "stickat" }, title = { "戰場人數", "陰影", "遠景細節", "解析度", "畫面張數", "移動鍵", "移動鍵位置" };
    static readonly string[][] name = { new[] { "少", "標準", "多", "最多" }, new[] { "低", "中", "高" }, new[] { "低", "標準", "高" }, new[] { "100%", "85%", "70%", "50%" }, new[] { "跟著螢幕", "最高 60", "最高 30", "不限" }, new[] { "跟著手指", "固定" }, new[] { "靠邊", "標準", "靠中間" } };
    static readonly string[] preset = { "流暢", "均衡", "精緻", "極致" }; static readonly int[][] kit = { new[] { 0, 0, 0, 2 }, new[] { 1, 1, 1, 1 }, new[] { 1, 2, 1, 0 }, new[] { 2, 2, 2, 0 } };
    static float lod;
    /// <summary>場景細節的切換距離以這個為準，玩家調整的倍數另外乘。</summary>
    public static float LodBase => Web.On || lod == 0 ? QualitySettings.lodBias : lod;
    public static float Crowd => new[] { .6f, 1, 1.3f, 1.6f }[at[Men]]; public static int At(int k) => at[k];
    public static int Scale(int n) => Mathf.Max(6, Mathf.RoundToInt(n * Crowd));

    public static void Load()
    {
        if (lod == 0) lod = QualitySettings.lodBias; for (int i = 0; i < at.Length; i++) at[i] = Mathf.Clamp(AutoTest.Running || Array.IndexOf(Web.Args, "-autotest") >= 0 || Array.IndexOf(Web.Args, "-film") >= 0 ? at[i] : PlayerPrefs.GetInt("opt_" + key[i], at[i]), 0, name[i].Length - 1);
        Apply();
    }
    public static void Set(int k, int v) { at[k] = v; if (!AutoTest.Running) { PlayerPrefs.SetInt("opt_" + key[k], v); PlayerPrefs.Save(); } Apply(k == Res); }
    static void Apply(bool size = true)
    {
        if (Web.On) return; Cine.Fit(new[] { 60f, 100, 150 }[at[Shade]], new[] { 1024, 2048, 4096 }[at[Shade]]); QualitySettings.lodBias = lod * new[] { .55f, 1, 1.5f }[at[Detail]];
        if (!AutoTest.Running) { QualitySettings.vSyncCount = at[Fps] == 0 ? 1 : 0; Application.targetFrameRate = at[Fps] == 1 ? 60 : at[Fps] == 2 ? 30 : -1; }
        if (size && Screen.fullScreen && !AutoTest.Running && (at[Res] > 0 || Screen.width != Display.main.systemWidth)) { float k = new[] { 1, .85f, .7f, .5f }[at[Res]]; Screen.SetResolution(Mathf.RoundToInt(Display.main.systemWidth * k), Mathf.RoundToInt(Display.main.systemHeight * k), FullScreenMode.FullScreenWindow); }
    }
    static int Now() => Array.FindIndex(kit, q => { for (int i = 0; i < 4; i++) if (at[i] != q[i]) return false; return true; });

    public static void Menu(Action back)
    {
        var o = new List<(string, Action)>(); int p = Now(); void Me() => Menu(back);
        if (!Web.On) o.Add(($"整體　{(p < 0 ? "自訂" : preset[p])}", () => { int q = (p + 1) % kit.Length; for (int i = 0; i < 4; i++) Set(i, kit[q][i]); Me(); }));
        for (int i = 0; i < at.Length; i++) { if (i >= Stick ? !Web.Phone || i == StickAt && at[Stick] == 0 : Web.On && i != Men) continue; int k = i; o.Add(($"{title[i]}　{name[i][at[i]]}", () => { Set(k, (at[k] + 1) % name[k].Length); Me(); })); }
        if (Web.On && !Web.Phone) o.Add(($"畫質　{Web.LevelName}", () => { Web.NextLevel(); Me(); }));
        o.Add(("雨天　" + new[] { "關閉", "隨天氣", "持續" }[Showers.Mode], () => { Showers.Mode = (Showers.Mode + 1) % 3; Showers.SaveOptions(); Me(); }));
        if (!Web.Phone && Showers.Mode > 0) o.Add(("積水倒影　" + (Showers.Mirrors ? "開啟" : "關閉"), () => { Showers.Mirrors = !Showers.Mirrors; Showers.SaveOptions(); Me(); }));
        o.Add(("返回", back)); HUD.Menu("設定", "遊戲跑得慢時，可以把人數和畫質調低。", o.ToArray()); HUD.back = back;
    }
}