using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>Android 版（-web -phone -app）：不該出現的選項有沒有藏好、切到別的 App 會不會自動存檔。</summary>
public partial class AutoTest
{
    IEnumerator PartApp()
    {
        yield return W(.6f); HUD.Close(); Check("是手機 App 模式", Web.App && Web.Phone && Web.On); string[] no = { "一起玩", "贊助", "檔案" }; bool None() => no.All(n => HUD.Find(n) < 0);
        G.PauseMenu(); yield return W(.2f); Check("暫停選單", None() && HUD.Find("存檔") >= 0); yield return Shot("app_pause"); G.SaveMenu(); Check("存檔選單沒有匯出", None()); G.LoadMenu(); Check("讀檔選單沒有匯入", None()); HUD.Close(); yield return W(.3f); yield return Shot("app_play");
        string f = Game.SlotPath(0); if (File.Exists(f)) File.Delete(f); G.testKeep = true; G.money = 4321; G.SendMessage("OnApplicationPause", true); Check("切走時自動存檔", File.Exists(f) && File.ReadAllText(f).Contains("4321")); G.SendMessage("OnApplicationPause", false); yield return W(.2f); Check("回來時停在選單", HUD.Modal); HUD.Close(); G.testKeep = false;
        G.Title(); yield return W(.2f); Check("標題選單", None() && HUD.Find("離開遊戲") >= 0 && HUD.Find("開新遊戲") >= 0); yield return Shot("app_title"); G.title = false; HUD.Close(); if (File.Exists(f)) File.Delete(f);
    }
}
