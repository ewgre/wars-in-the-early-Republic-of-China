using System.Collections;
using System.Linq;
using UnityEngine;
/// <summary>手機 App 的衣櫃（-web -phone -app，而且要帶 android_assets 的素材）。</summary>
public partial class AutoTest
{
#if UNITY_ANDROID      // Android 版接的是真商店，不跑這段
    IEnumerator PartSkins() { yield break; }
#else
    IEnumerator PartSkins()
    {
        yield return W(.6f); HUD.Close(); Check("衣櫃有打開", Skins.Ready); Skins.Forget(true); Store.Bought.Clear(); Store.Deny = false; World.Hour = 10.5f; P.maxHp = P.hp = 1e6f;
        var o = Wild(40, 120); P.Teleport(o); yield return W(.8f); foreach (var n in Actor.All.OfType<Npc>().ToArray()) Destroy(n.gameObject);
        G.Title(); yield return W(.2f); Check("標題有衣櫃", HUD.Find("衣櫃") >= 0); Pick("衣櫃"); yield return W(.4f); Check("打得開", HUD.WardOpen && HUD.Modal); yield return Shot("sk_title"); HUD.WardDone(); Check("完成後回標題", !HUD.WardOpen && HUD.LastTitle == "民國亂世"); G.title = false; HUD.Close();
        G.PauseMenu(); Check("暫停選單有衣櫃", HUD.Find("衣櫃") >= 0); Pick("衣櫃"); var it = Skins.All; bool Has(string n) => P.Look.Shown.Contains(n); float hp0 = P.maxHp, arm = P.armor;
        // 免費換色、試穿、買不成、買成
        HUD.WardPick(it[0]); Check("免費的直接換上", Skins.Using(0) == it[0] && Has("Coat")); yield return W(.3f); yield return Shot("sk_green"); HUD.WardPick(it[1]); yield return W(.3f); yield return Shot("sk_ochre");
        HUD.WardPick(it[2]); yield return W(.2f); Check("沒買的只能試穿", Skins.Now(0) == it[2] && Skins.Using(0) == it[1] && Has("K1") && Has("K1L") && !Has("Coat")); Check("能力不變", P.armor == arm && P.maxHp <= hp0);
        HUD.WardDone(); Check("關掉就脫下試穿的", Has("Coat") && !Has("K1") && Skins.Using(0) == it[1]); HUD.OpenWard(null); HUD.WardPick(it[2]); Store.Deny = true; HUD.WardBuy(it[2].id); Check("沒買成就沒有", !Skins.Owned(it[2]) && HUD.WardNote.Contains("沒有扣款")); Store.Deny = false; HUD.WardBuy(it[2].id); Check("買成就穿上", Skins.Owned(it[2]) && Skins.Using(0) == it[2] && Has("K1"));
        Skins.Forget(false); Check("重開還記得", Skins.Using(0) == it[2] && Has("K1")); Skins.Forget(true); Check("換手機是空的", !Skins.Owned(it[2]) && Has("Coat")); Store.Restore(); Check("恢復購買拿得回來", Skins.Owned(it[2]) && !Skins.Owned(it[3])); Store.Bought.Clear(); Store.Restore(); Check("退款後收回", !Skins.Owned(it[2]));
        // 每一套的樣子
        for (int g = 0; g < 2; g++) { P.SetFace(new[] { g, 0, g == 0 ? 1 : 4, 0, 0, 1 }, null); for (int k = 2; k < 6; k++) { HUD.WardPick(it[k]); HUD.wardYaw = k % 2 == 0 ? 20 : 200; yield return W(.25f); yield return Shot($"sk_{"mf"[g]}{it[k].at}"); HUD.wardYaw += 180; yield return W(.1f); yield return Shot($"sk_{"mf"[g]}{it[k].at}b"); } }
        HUD.WardTab(1); for (int k = 6; k < 9; k++) { HUD.WardPick(it[k]); yield return W(.25f); yield return Shot("sk_h" + it[k].at); } HUD.WardTab(2); HUD.WardPick(null); yield return W(.25f); yield return Shot("sk_g0"); for (int k = 9; k < 11; k++) { HUD.WardPick(it[k]); yield return W(.25f); yield return Shot("sk_g" + it[k].at); }
        // 聖誕帽：免費，配原本的衣服和付費的衣服都能戴
        HUD.WardTab(3); HUD.WardPick(it[11]); Check("聖誕帽免費戴上", Skins.Using(3) == it[11]); for (int g = 0; g < 2; g++) { P.SetFace(new[] { g, 0, g == 0 ? 1 : 4, 0, 0, 1 }, null); foreach (int a in new[] { 20, 110, 200, 290 }) { HUD.wardYaw = a; yield return W(.15f); yield return Shot($"sk_x{"mf"[g]}{a}"); } }
        Skins.Forget(false); Check("重開還戴著聖誕帽", Skins.Using(3) == it[11]); HUD.WardTab(0); HUD.WardPick(it[2]); yield return W(.25f); yield return Shot("sk_x_marshal"); Skins.EndTry(); Skins.Wear(3, null); Check("帽子拿得下來", Skins.At(3) == 0);
        HUD.WardDone(); HUD.WardBuy(Skins.Pack); Check("全套包全部有", Skins.OwnAll); HUD.Close();
        // 在遊戲裡：走、蹲、騎馬、拿槍
        var cam = new GameObject("SkinCam").AddComponent<Camera>(); cam.depth = 50; cam.nearClipPlane = .1f; cam.farClipPlane = 400; cam.fieldOfView = 36; Web.View(cam); cam.allowHDR = true; Vector3 off = new Vector3(2.2f, .5f, 2.6f); float up = 1; void Aim() { var c = (P.horse ? P.horse.transform : P.transform); cam.transform.position = c.TransformPoint(off) ; cam.transform.LookAt(c.position + Vector3.up * up); }
        IEnumerator Run(float sec) { for (float t0 = 0; t0 < sec; t0 += Time.deltaTime) { yield return new WaitForEndOfFrame(); Aim(); } }
        var mount = Horse.Make(o + Vector3.right * 3, 0, true); var wild = Horse.Make(o + Vector3.right * 30, 0, false); yield return W(.2f);
        for (int k = 1; k < 5; k++)
        {
            Skins.Wear(0, it[k + 1]); Skins.Wear(1, k < 4 ? it[k + 5] : null); Skins.Wear(2, it[9 + k % 2]); P.Teleport(o); P.slots[2] = Weapon.All[k % 2 == 0 ? 2 : 24]; P.SetSlot(k == 1 ? 3 : 2); P.TestLook(0, 5); off = new Vector3(2.2f, 1, 2.6f); up = 1; P.testWalk = true; yield return Run(1.15f); yield return Shot($"sk_walk{k}"); P.testWalk = false; yield return Run(.3f);
            P.Crouch(true); off = new Vector3(-2.4f, .9f, 1.9f); up = .7f; yield return Run(.8f); yield return Shot($"sk_low{k}"); P.Crouch(false); mount.JumpTo(P.transform.position + Vector3.right * 2); yield return null; P.Ride(mount); off = new Vector3(3.6f, 1.9f, 4.2f); up = 1.35f; for (float t1 = 0; t1 < .9f; t1 += Time.deltaTime) { mount.Drive(1, 0, true, false, Time.deltaTime); yield return new WaitForEndOfFrame(); Aim(); } yield return Shot($"sk_ride{k}");
            bool dressed = mount.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r => r.name == "Barding"); Check("自己的馬有馬飾 " + k, dressed == k < 4); P.Dismount(false); yield return null;
        }
        Check("別人的馬沒有", !wild.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r => r.name == "Barding")); Check("別人的槍沒有換", !Skins.Paints(Weapon.Dadao));
        Skins.Wear(0, null); Skins.Wear(1, null); Skins.Wear(2, null); P.SetSlot(2); yield return null; Check("換回原本的樣子", Has("Coat") && !P.Look.Shown.Any(x => x[0] == 'K') && !mount.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r => r.name == "Barding"));
        Destroy(cam.gameObject); Skins.Forget(true);
    }
#endif
}
