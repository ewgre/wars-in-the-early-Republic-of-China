using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>主角的帽子：每一頂配每一種髮型，量頭髮和頭皮有沒有穿出帽子，並拍近照。</summary>
public partial class AutoTest
{
    IEnumerator PartHats()
    {
        yield return W(.6f); HUD.Close(); WipeAll(); P.maxHp = P.hp = 1e6f; foreach (var n in Actor.All.OfType<Npc>().Where(n => n.site == null).ToArray()) Destroy(n.gameObject); var hud = FindFirstObjectByType<HUD>(); if (hud) hud.enabled = false;
        var at = Wild(-30, 0); P.Teleport(at); World.Hour = 8.2f; yield return W(1.5f); P.enabled = false; foreach (var r in P.GetComponentsInChildren<Renderer>()) r.enabled = false; var cam = Camera.main;
        var caps = Enumerable.Range(0, Gear.All.Length).Where(i => Gear.All[i].slot == 0).GroupBy(i => Gear.All[i].hat >= 0 ? Gear.All[i].hat : 100 + i).Select(x => x.First()).ToList(); caps.Insert(0, -1);      // -1：平常戴的帽子
        string Nm(int c) => c < 0 ? "平時" : Gear.All[c].name; var worst = new List<(float, string)>(); int bad = 0, total = 0;
        Vector3 At(float x, float z) { var q = at + new Vector3(x, 0, z); q.y = World.Ground(q); return q; }
        for (int sex = 0; sex < 2; sex++)
        {
            var t = Trooper.Spawn(At(0, 6), 180, -1); var h = HeroLook.On(t); t.Freeze("Idle1", .3f); yield return null;
            for (int c = 0; c < caps.Count; c++) for (int hair = 0; hair < 6; hair++)
            {
                h.Looks(new[] { sex, 0, hair, 0, 0, 0 }, new float[5], Color.white, Color.black); h.Wear(new[] { caps[c], -1, -1, -1, -1 }, true); t.Freeze("Idle1", .3f); float p = Poke(t, h, out int cnt); total++; if (cnt > 0) { bad++; worst.Add((p, $"{"男女"[sex]} {Nm(caps[c])}＋{Face.Choice[2][hair]} {cnt} 條 {p * 1000:0} 毫米")); }
            }
            Destroy(t.gameObject);
        }
        foreach (var (_, s) in worst.OrderByDescending(x => x.Item1)) Debug.Log("CAP " + s); Check("頭髮和頭皮不穿出帽子", bad == 0, $"{bad}/{total} 組穿出　最嚴重 {(worst.Count > 0 ? worst.Max(x => x.Item1) * 1000 : 0):0} 毫米");
        for (int pg = 0; pg < 2; pg++)
        {
            var ts = new List<Trooper>(); for (int c = 0; c < caps.Count; c++) { var t = Trooper.Spawn(At((c - caps.Count / 2f) * .8f, 6), 180, -1); var h = HeroLook.On(t); h.Looks(new[] { pg, 0, pg == 0 ? 1 + c % 2 : 5, 0, 0, 0 }, new float[5], Color.white, new Color(.2f, .14f, .10f)); h.Wear(new[] { caps[c], -1, -1, -1, -1 }, true); t.ShowRifle(false); t.Freeze("Idle1", .3f); ts.Add(t); }
            yield return W(.4f); for (int c = 0; c < caps.Count; c++) for (int v = 0; v < 2; v++) { var hp = ts[c].HeadAt + Vector3.up * .10f; cam.transform.position = hp + (v == 0 ? new Vector3(-.35f, .12f, -.72f) : new Vector3(.45f, .34f, .62f)); cam.transform.LookAt(hp); cam.fieldOfView = 30; yield return W(.15f); yield return Shot($"hats_{"mf"[pg]}{c:00}{"ab"[v]}"); }
            foreach (var t in ts) Destroy(t.gameObject);
        }
        int z = 0; foreach (Fac f in new[] { Fac.Zhi, Fac.Feng, Fac.Nra, Fac.Red, Fac.Japan, Fac.Ma })
        {
            var n = Npc.Make(Factions.Model[(int)f], f, At(z * 3, 22), Weapon.Pistol); n.Become(Factions.Of(f).ruler); n.enabled = false; yield return W(.3f); var t = n.Suit; if (t) { t.Freeze("Idle1", .3f); yield return W(.2f); var hp = t.HeadAt + Vector3.up * .08f; var fw = t.transform.forward; cam.transform.position = hp + fw * .85f + t.transform.right * .35f + Vector3.up * .08f; cam.transform.LookAt(hp - Vector3.up * .05f); cam.fieldOfView = 36; yield return W(.15f); yield return Shot($"hats_r{z}a"); cam.transform.position = hp - fw * 1.6f + t.transform.right * 1.1f + Vector3.up * .1f; cam.transform.LookAt(hp - Vector3.up * .25f); cam.fieldOfView = 45; yield return W(.15f); yield return Shot($"hats_r{z}b"); float p = t.Beheaded ? Poke(t, n.Look, out int cnt) * 1000 : 0; Debug.Log($"CAP 首領 {f} {p:0} 毫米"); }
            Destroy(n.gameObject); z++;
        }
    }

    /// <summary>從外面往頭打線，帽子蓋住的方向上，頭髮或頭皮比帽子還外面就是穿模。</summary>
    static float Poke(Trooper t, HeroLook h, out int n)
    {
        n = 0; var hr = t.GetComponentsInChildren<MeshRenderer>().FirstOrDefault(r => r.name == "Hat" && r.gameObject.activeInHierarchy); if (!hr) return 0; var hm = hr.GetComponent<MeshFilter>().sharedMesh; var up = t.transform.up; var tmp = new List<GameObject>(); const int layer = 31;
        Collider Col(Mesh m, Transform at) { var g = new GameObject("poke"); g.layer = layer; g.transform.SetPositionAndRotation(at.position, at.rotation); g.transform.localScale = at.lossyScale; var c = g.AddComponent<MeshCollider>(); var q = Instantiate(m); var tr = q.triangles; q.subMeshCount = 1; q.triangles = tr.Concat(tr.Reverse()).ToArray(); c.sharedMesh = q; tmp.Add(g); return c; }      // 正反兩面都擋得到
        var hat = Col(hm, hr.transform); var others = new List<Collider>(); foreach (var r in t.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.gameObject.activeInHierarchy && (r.name == "Skin" || r.name.StartsWith("Hair")))) { var m = new Mesh(); r.BakeMesh(m, true); others.Add(Col(m, r.transform)); }
        Physics.SyncTransforms(); var b = hat.bounds; var center = t.HeadAt + t.Head.rotation * Quaternion.Inverse(Trooper.HeadUp) * Vector3.up * .10f; float deep = 0;
        for (int e = -5; e <= 17; e++) for (int a = 0; a < 72; a++)
        {
            float el = e * 5 * Mathf.Deg2Rad, az = a * 5 * Mathf.Deg2Rad; var d = new Vector3(Mathf.Cos(el) * Mathf.Cos(az), Mathf.Sin(el), Mathf.Cos(el) * Mathf.Sin(az)); var ray = new Ray(center + d, -d); if (!hat.Raycast(ray, out var hh, .98f)) continue;
            float near = 9; foreach (var o in others) if (o.Raycast(ray, out var x, .98f)) near = Mathf.Min(near, x.distance); float p = hh.distance - near; if (p > .0035f && p < .12f) { n++; deep = Mathf.Max(deep, p); }
        }
        foreach (var g in tmp) { Destroy(g.GetComponent<MeshCollider>().sharedMesh); g.SetActive(false); Destroy(g); } return deep;
    }
}
