using System.Collections;
using System.Linq;
using UnityEngine;

/// <summary>近拍人、馬、草、樹，檢查寫實程度；每次改完用同樣的鏡頭比較。</summary>
public partial class AutoTest
{
    IEnumerator PartStyle()
    {
        yield return W(.6f); HUD.Close(); WipeAll(); P.maxHp = P.hp = 1e6f; foreach (var n in Actor.All.OfType<Npc>().Where(n => n.site == null).ToArray()) Destroy(n.gameObject); var hud = FindFirstObjectByType<HUD>(); if (hud) hud.enabled = false;
        var at = Wild(-30, 0); P.Teleport(at); World.Hour = 7.6f; yield return W(2); P.enabled = false; var cam = Camera.main; var fwd = Quaternion.Euler(0, 60, 0) * Vector3.forward; var right = Vector3.Cross(Vector3.up, fwd); P.transform.position = at - fwd * 40;
        Npc Man(string m, Fac f, Vector3 off, float yaw) { var p = at + off; p.y = World.H(p.x, p.z); var n = Npc.Make(m, f, p, Weapon.Rifle); n.enabled = false; if (n.Suit) { n.Suit.transform.rotation = Quaternion.Euler(0, yaw, 0); n.Suit.Freeze("Idle", .3f); } return n; }
        float back = Quaternion.LookRotation(-fwd).eulerAngles.y; var a = Man(Factions.Model[(int)Fac.Zhi], Fac.Zhi, Vector3.zero, back + 18); Man(Factions.Model[(int)Fac.Japan], Fac.Japan, right * 1.3f + fwd * .8f, back - 12); Man(Factions.Model[(int)Fac.Nra], Fac.Nra, -right * 1.3f + fwd * .9f, back + 8);
        foreach (var x in Horse.All.ToArray()) if (x && !x.rider) { Horse.All.Remove(x); Destroy(x.gameObject); }
        for (int c = 0; c < Horse.Coats.Length; c++) { var q = at + right * (4.2f + c * 1.9f) + fwd * (1.5f + c * .9f); q.y = World.H(q.x, q.z); Horse.Make(q, Quaternion.LookRotation(-fwd + right * .8f).eulerAngles.y, false, null, c).enabled = false; }
        int ci = 0; foreach (var m in new[] { "Farmer", "Merchant", "Worker", "Farmer" }) if (Resources.Load<GameObject>("Models/" + m) || m == "Farmer") { Man(m, Fac.Civil, -right * (6 + ci * 1.1f) + fwd * (ci % 2), back + 25 - ci * 14); ci++; }
        yield return W(.5f); var g = a.Suit ? a.Suit.transform.position : a.transform.position; IEnumerator Snap(string n, Vector3 from, Vector3 to, float fov) { cam.transform.position = from; cam.transform.LookAt(to); cam.fieldOfView = fov; yield return W(.8f); yield return Shot("style_" + n); }
        yield return Snap("1_face", g - fwd * 1.25f + Vector3.up * 1.42f + right * .35f, g + Vector3.up * 1.44f, 30); yield return Snap("2_men", g - fwd * 3.4f + Vector3.up * 1.45f, g + Vector3.up * 1.05f + fwd * .5f, 46);
        yield return Snap("3_horse", g + right * 2.0f - fwd * 2.2f + Vector3.up * 1.5f, g + right * 4.2f + fwd * 1.5f + Vector3.up * 1.1f, 44);
        var e = at - fwd * 9 + right * 2; e.y = World.H(e.x, e.z); yield return Snap("4_grass", e + Vector3.up * .55f, e + fwd * 6 + Vector3.up * .35f, 55); yield return Snap("5_field", e + Vector3.up * 1.9f, e + fwd * 30 + Vector3.up * 1.2f, 60);
        float ms = 0, bareMs = 0; int vs = QualitySettings.vSyncCount, tf = Application.targetFrameRate; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; var gr = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.name == "GrassCell").ToArray();
        for (int k = 0; k < 4; k++) { foreach (var r in gr) if (r) r.enabled = k % 2 == 0; yield return W(.4f); float t0 = Time.realtimeSinceStartup; for (int i = 0; i < 90; i++) yield return null; float d = (Time.realtimeSinceStartup - t0) / 90 * 1000; if (k % 2 == 0) ms += d / 2; else bareMs += d / 2; }
        foreach (var r in gr) if (r) r.enabled = true; QualitySettings.vSyncCount = vs; Application.targetFrameRate = tf; log.Add($"DIAG 草 {gr.Length} 格　有草 {ms:0.00} 毫秒　沒草 {bareMs:0.00} 毫秒");
        Vector3 best = at; float bd = 1e9f; foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { var b = r.bounds; if (b.size.y < 5 || b.size.y > 22 || b.size.x > 16 || !r.sharedMaterial || !r.sharedMaterial.shader.name.Contains("Flora")) continue; float d = (b.center - at).sqrMagnitude; if (d < bd) { bd = d; best = b.center; } }
        best.y = World.H(best.x, best.z); log.Add("DIAG 樹 " + (bd < 1e9f ? $"{Mathf.Sqrt(bd):0} 公尺" : "沒找到")); yield return Snap("6_tree", best - fwd * 12 + Vector3.up * 1.7f, best + Vector3.up * 4.2f, 55); yield return Snap("7_trunk", best - fwd * 3 + Vector3.up * 1.6f, best + Vector3.up * 1.7f, 50);
        World.Hour = 16.9f; yield return W(1.5f); yield return Snap("8_dusk_men", g - fwd * 3.2f + right * .8f + Vector3.up * 1.4f, g + Vector3.up * 1.15f + fwd * .5f, 46); yield return Snap("b_folk", g - right * 7.4f - fwd * 3 + Vector3.up * 1.45f, g - right * 7.4f + fwd * .5f + Vector3.up * 1.1f, 50); yield return Snap("9_dusk_field", e + Vector3.up * 1.5f, e + fwd * 30 + right * 6 + Vector3.up * 1.6f, 58); yield return Snap("a_dusk_horse", g + right * 2.6f - fwd * 3.4f + Vector3.up * 1.6f, g + right * 6 + fwd * 2.5f + Vector3.up * 1.1f, 50); Check("近照拍好", true);
    }
}
