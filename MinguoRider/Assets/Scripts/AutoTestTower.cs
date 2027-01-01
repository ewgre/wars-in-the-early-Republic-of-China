using System.Collections;
using System.Linq;
using UnityEngine;

/// <summary>村莊碉樓：從大門走進去，沿著樓梯一層一層走到頂樓。</summary>
public partial class AutoTest
{
    IEnumerator PartTower()
    {
        yield return W(.6f); HUD.Close(); WipeAll(); P.maxHp = P.hp = 1e6f; World.Hour = 10; var all = FindObjectsOfType<MeshCollider>().Where(c => c.transform.root.GetComponentInChildren<MeshCollider>() && (c.name == "Diaolou" || c.transform.parent && c.transform.parent.name == "Diaolou")).Select(c => c.transform).Distinct().ToList(); Check("地圖上有碉樓", all.Count > 0, $"{all.Count} 座");
        var homes = all.Where(t => World.Sites.Any(s => !s.Capturable && Flat(s.Pos, t.position) < 30)).ToList(); var o = (homes.Count > 0 ? homes : all)[0]; Check("村莊裡有碉樓", homes.Count > 0, $"{homes.Count} 座"); P.Teleport(o.TransformPoint(0, 0, 9)); yield return W(1.5f); HUD.Close();
        Vector3 L(float x, float y, float z = 0) => o.TransformPoint(-x, z, -y); P.Place(L(0, -6.5f, .6f)); yield return W(.5f); P.TestLook(o.eulerAngles.y + 180, -6); yield return W(.8f); yield return Shot("tw_0door");
        var path = new (float x, float y, string pic)[] { (0, -2.75f, "tw_1in"), (2.65f, -2.8f, null), (2.65f, 2.7f, "tw_2floor"), (-2.65f, 2.7f, null), (-2.65f, -2.7f, "tw_3floor"), (2.65f, -2.7f, null), (2.65f, 2.7f, "tw_4floor"), (-2.65f, 2.7f, null), (-2.65f, -2.7f, "tw_5top"), (0, -3.1f, null) }; float[] floor = { 1, 1, 4.9f, 4.9f, 7.5f, 7.5f, 10.1f, 10.1f, 13.2f, 13.2f };
        for (int i = 0; i < path.Length; i++)
        {
            var to = L(path[i].x, path[i].y); float t0 = Time.time; P.testWalk = true; while (Flat(P.transform.position, to) > .3f && Time.time - t0 < 7) { var d = to - P.transform.position; P.TestLook(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 6); yield return null; }
            P.testWalk = false; yield return W(.3f); float up = o.InverseTransformPoint(P.transform.position).y; Check($"走到第 {i + 1} 點", Flat(P.transform.position, to) < .6f && Mathf.Abs(up - floor[i]) < .25f, $"高 {up:0.00}，應為 {floor[i]}"); if (Mathf.Abs(up - floor[i]) > 1) { yield return Shot("tw_fail" + i); break; }
            if (path[i].pic != null) { P.TestLook(Quaternion.LookRotation(L(0, 0) - L(path[i].x, path[i].y)).eulerAngles.y, 8); yield return W(.7f); yield return Shot(path[i].pic); }
        }
        P.TestLook(o.eulerAngles.y, 12); yield return W(.8f); yield return Shot("tw_6view"); P.Place(L(1.9f, -2.75f, 7.6f)); P.TestLook(o.eulerAngles.y, 4); yield return W(.8f); yield return Shot("tw_7window");
        var eye = L(1.9f, -2.9f, 8.8f); Check("窗戶打得出去", !Physics.Raycast(eye, o.forward, 2, Art.StaticMask)); Check("牆擋得住", Physics.Raycast(L(1, -2.9f, 8.8f), o.forward, 2, Art.StaticMask));
    }
}
