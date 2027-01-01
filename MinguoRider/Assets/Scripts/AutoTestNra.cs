using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>國民政府軍新外觀：近照、各種動作、收編後換回、整隊效能。</summary>
public partial class AutoTest
{
    IEnumerator PartNra()
    {
        yield return W(.6f); HUD.Close(); WipeAll(); P.maxHp = P.hp = 1e6f; foreach (var n in Actor.All.OfType<Npc>().Where(n => n.site == null).ToArray()) Destroy(n.gameObject); var hud = FindFirstObjectByType<HUD>(); if (hud) hud.enabled = false;
        var at = Wild(-30, 0); P.Teleport(at); World.Hour = 8.2f; yield return W(2); P.enabled = false; foreach (var r in P.GetComponentsInChildren<Renderer>()) r.enabled = false; var cam = Camera.main; int nra = (int)Fac.Nra; var all = new List<Trooper>();
        Vector3 At(float x, float z) { var q = at + new Vector3(x, 0, z); q.y = World.Ground(q); return q; }
        Trooper Put(float x, float z, float yaw, string c, float t, int kind = -9) { var s = Trooper.Spawn(At(x, z), yaw, kind == -9 ? nra : kind); s.Freeze(c, t); all.Add(s); return s; }
        IEnumerator Snap(string n, Vector3 from, float h, Vector3 to, float th, float fov) { cam.transform.position = from + Vector3.up * h; cam.transform.LookAt(to + Vector3.up * th); cam.fieldOfView = fov; yield return W(.8f); yield return Shot("nra_" + n); }
        var a = Put(0, 6, 200, "Idle", .3f); Check("國民政府軍換上新外觀", a.Real, $"{a.RealTris(0)}/{a.RealTris(1)}/{a.RealTris(2)} 面"); Check("其他派系不變", !Put(1.2f, 6.4f, 190, "Idle", .3f, (int)Fac.Zhi).Real);
        yield return null; var sk = a.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name == "Nra_LOD0"); var mm = new Mesh(); sk.BakeMesh(mm, true); var ys = mm.vertices.Select(v => (sk.transform.TransformPoint(v).y - At(0, 6).y) / a.transform.lossyScale.y).ToList(); Check("身高正常、腳踩在地上", ys.Max() > 1.55f && ys.Max() < 1.95f && Mathf.Abs(ys.Min()) < .07f, $"{ys.Max():0.00} 公尺 腳底 {ys.Min():0.00}");
        yield return Snap("1_front", At(-.7f, 3.2f), 1.35f, At(.4f, 6), .95f, 44); yield return Snap("2_face", At(-.35f, 4.9f), 1.62f, At(0, 6), 1.5f, 32); yield return Snap("3_back", At(1.2f, 8.4f), 1.5f, At(0, 6), 1.05f, 42);
        Put(-1.5f, 7.2f, 180, "Aim", .2f); Put(-3.1f, 8.6f, 190, "Stab", .35f); Put(2.7f, 8.2f, 175, "Run", .2f); Put(3.9f, 7f, 185, "CrouchAim", .2f); Put(.6f, 10, 180, "Sprint", .3f); yield return Snap("4_squad", At(-.6f, 1.2f), 1.5f, At(.3f, 8), .9f, 52);
        a.ShowRifle(false); yield return Snap("5_norifle", At(-.9f, 3.6f), 1.35f, At(0, 6), .95f, 40); a.ShowRifle(true); a.Wear(Fac.Player); Check("收編後換回可換臂章的軍服", !a.Real && !a.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r => r.name.StartsWith("Nra"))); a.Wear(Fac.Nra); Check("換回國民政府軍", a.Real);
        a.DressPacific(); Check("太平洋軍服不混穿", a.PacificKit && !a.Real); var man = Npc.Make(Factions.Model[nra], Fac.Nra, At(0, 30), Weapon.Rifle); Check("場上的士兵也換上", man.Suit && man.Suit.Real); yield return W(1.2f); Destroy(man.gameObject);
        foreach (var t in all) Destroy(t.gameObject); all.Clear(); string[] cs = { "Idle1", "Run", "Sprint", "Aim", "Walk", "Idle" }; float[] ms = new float[2]; int vs = QualitySettings.vSyncCount, tf = Application.targetFrameRate; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; cam.transform.position = At(-6, 1) + Vector3.up * 2.6f; cam.transform.LookAt(At(2, 22)); cam.fieldOfView = 55;
        for (int k = 0; k < 4; k++)
        {
            Trooper.PlainNra = k % 2 == 1; for (int i = 0; i < 200; i++) { var t = Trooper.Spawn(At((i % 25 - 12) * 1.7f, 9 + i / 25 * 2.6f), 180, nra); t.Play(cs[i / 25 % 6], 0, i * .37f % 1); all.Add(t); }
            yield return W(1); if (k == 0) yield return Shot("nra_6_company"); float t0 = Time.realtimeSinceStartup; int n = 0; while (Time.realtimeSinceStartup - t0 < 2) { n++; yield return null; } ms[k % 2] += (Time.realtimeSinceStartup - t0) / n * 500; foreach (var t in all) Destroy(t.gameObject); all.Clear(); yield return null;
        }
        Trooper.PlainNra = false; QualitySettings.vSyncCount = vs; Application.targetFrameRate = tf; Check("兩百名士兵不變慢", ms[0] < ms[1] * 1.15f + .5f, $"新 {ms[0]:0.00} 毫秒　原本 {ms[1]:0.00} 毫秒　{Screen.width}x{Screen.height}");
    }
}
