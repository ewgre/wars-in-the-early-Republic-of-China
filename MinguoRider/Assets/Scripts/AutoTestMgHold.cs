using System.Collections;
using System.Linq;
using UnityEngine;

/// <summary>手上拿機槍的樣子：待命、走、跑、瞄準、開火、跪姿、換彈匣，左右兩邊都拍，量左手有沒有扶到槍。</summary>
public partial class AutoTest
{
    IEnumerator PartMgHold()
    {
        yield return W(.6f); HUD.Close(); WipeAll(); P.maxHp = P.hp = 1e6f; World.Hour = 10; var cam = Camera.main; var hud = FindFirstObjectByType<HUD>(); yield return W(.5f); if (hud) hud.enabled = false; P.enabled = false;
        string[] k = { "idle", "walk", "run", "aim", "shoot", "kneel", "reload" }; float[] spd = { 0, 1.4f, 4, 0, 0, 0, 0 }; var at = P.transform.position + Vector3.forward * 6;
        foreach (var wp in new[] { Weapon.All[Weapon.Mg], Weapon.All.First(x => x.model == "Type11"), Weapon.Rifle })
        {
            var men = k.Select((n, i) => { var q = at + Vector3.right * (i * 1.7f - 5.1f); if (Physics.Raycast(q + Vector3.up * 30, Vector3.down, out var gh, 90, 1 << 0)) q = gh.point; var m = Npc.Make("Nra", Fac.Nra, q, wp); m.enabled = false; m.transform.rotation = Quaternion.identity; return m; }).ToArray(); float t = 0;
            IEnumerator Run(float s) { for (float e = t + s; t < e; t += Time.deltaTime) { for (int i = 0; i < men.Length; i++) { var u = men[i].Suit; if (i == 4) u.Shot(); u.Kneel = i == 5; u.Drive(spd[i], wp, false, false, i >= 3 && i < 6, false, i == 6, -1, -1, 0, 0, 0); } yield return null; } }
            yield return Run(1);
            foreach (int a in new[] { 0, 1 }) for (int g = 0; g < 2; g++) { var mid = at + Vector3.right * (g * 5.1f - 3.4f + (g == 0 ? 0 : .8f)) + Vector3.up * 1.05f; mid.y = men[3].transform.position.y + 1.05f; cam.transform.position = mid + new Vector3(a == 0 ? 2.6f : -2.6f, .35f, 4.6f); cam.transform.LookAt(mid); cam.fieldOfView = 46; yield return Run(.15f); yield return Shot($"mgh_{wp.model}_{(a == 0 ? "r" : "l")}{g}"); }
            foreach (int i in new[] { 3, 5 }) for (int a = 0; a < 3; a++) { var mid = men[i].transform.position + Vector3.up * (i == 3 ? 1.25f : .8f); for (int j = 0; j < men.Length; j++) if (j != i) men[j].gameObject.SetActive(false); cam.transform.position = mid + (a == 0 ? new Vector3(1.9f, .15f, .9f) : a == 1 ? new Vector3(-1.9f, .15f, .9f) : new Vector3(.5f, .5f, -2)); cam.transform.LookAt(mid); cam.fieldOfView = 48; yield return Run(.1f); yield return Shot($"mgz_{wp.model}_{i}{a}"); for (int j = 0; j < men.Length; j++) if (j != i) men[j].gameObject.SetActive(true); }
            for (int i = 0; i < men.Length; i++) { var bn = men[i].Suit.Bones; Check($"{wp.model} {k[i]}", true, $"兩手距離 {Vector3.Distance(bn["hand_l"].position, bn["hand_r"].position) * 100:0} 公分"); Destroy(men[i].gameObject); } yield return null;
        }
        Check("拍完", true); P.enabled = true; if (hud) hud.enabled = true;
    }
}
