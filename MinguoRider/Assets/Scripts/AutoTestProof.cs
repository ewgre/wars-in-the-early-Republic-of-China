using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>對照實驗：開槍表現、調色、各項畫面功能的耗時。同一局裡新舊交替跑，數字寫進 proof.csv。</summary>
public partial class AutoTest
{
    Color32[] seen; int seenW, seenH; readonly List<string> csv = new List<string>();
    IEnumerator Grab(string save = null)
    {
        yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); seen = t.GetPixels32(); seenW = t.width; seenH = t.height; if (save != null) File.WriteAllBytes(Path.Combine(dir, "proof_" + save + ".png"), t.EncodeToPNG()); Destroy(t); yield return null;
    }
    static float Lum(Color32 c) => (.2126f * c.r + .7152f * c.g + .0722f * c.b) / 255;
    void Row(string a, string b, string c, float v) { csv.Add(a + "," + b + "," + c + "," + v.ToString("0.#####", System.Globalization.CultureInfo.InvariantCulture)); }
    /// <summary>左下角的小地圖和狀態列、最上面的提示不算。</summary>
    IEnumerable<int> Scene() { for (int y = seenH / 3; y < seenH * 8 / 10; y += 2) for (int x = seenW / 5; x < seenW * 95 / 100; x += 2) yield return y * seenW + x; }

    IEnumerator PartProof()
    {
        yield return W(.6f); HUD.Close(); WipeAll(); P.maxHp = P.hp = 1e6f; QualitySettings.vSyncCount = 0; foreach (var n in Actor.All.OfType<Npc>().Where(n => n.site == null).ToArray()) Destroy(n.gameObject);
        var town = G_Site("瀋陽"); var spot = new Vector3(town.c.x - town.half * .55f, 0, town.c.y - town.half - 7); P.Teleport(spot); Arm(Weapon.Rifle); P.ammo[2] = 9999; yield return W(2);

        // 一、夜裡開槍，周圍有沒有被照亮
        for (int k = 0; k < 12; k++)
        {
            GunFx.Off = k % 2 == 0; World.Hour = 23; P.TestLook(0, 4); Input.FakeHeld.Add(KeyCode.Mouse1); yield return W(1.3f); World.Hour = 23; yield return Grab(k == 0 ? "night_before" : null); float a = Scene().Average(i => Lum(seen[i])); var old = seen;
            P.TestFire(P.Chest + Vector3.forward * 30 + Vector3.up * .6f); yield return null; yield return Grab(k == 0 ? "night_old" : k == 1 ? "night_new" : null); float b = Scene().Average(i => Lum(seen[i])); int lit = Scene().Count(i => Lum(seen[i]) > Lum(old[i]) + .03f), all = Scene().Count();
            Row("flash", GunFx.Off ? "old" : "new", "亮度增加%", (b / a - 1) * 100); Row("flash", GunFx.Off ? "old" : "new", "變亮的畫面%", 100f * lit / all);
        }
        // 二、白天打牆，煙散掉以後還有沒有彈孔
        World.Hour = 10; var ui = FindFirstObjectByType<HUD>(); ui.enabled = false; for (int k = 0; k < 2; k++)
        {
            GunFx.Off = k == 0; P.TestLook(0, 2); yield return W(2); World.Hour = 10; yield return Grab(); var old = seen; int h0 = GunFx.HoleCount, s0 = GunFx.ShellCount;
            for (int i = 0; i < 12; i++) { P.TestFire(P.Chest + Vector3.forward * 30 + new Vector3((i % 6 - 2.5f) * 1.6f + 3, (i / 6) * 2.2f + 1.5f, 0)); yield return W(.12f); }
            yield return Grab(k == 0 ? "wall_smoke_old" : "wall_smoke_new"); yield return W(3); World.Hour = 10; yield return Grab(k == 0 ? "wall_old" : "wall_new"); Row("holes", GunFx.Off ? "old" : "new", "12 發留下彈孔", GunFx.HoleCount - h0); Row("holes", GunFx.Off ? "old" : "new", "12 發拋出彈殼", GunFx.ShellCount - s0);
            Row("holes", GunFx.Off ? "old" : "new", "3 秒後變暗的像素", Scene().Count(i => Lum(seen[i]) < Lum(old[i]) - .12f));
        }
        ui.enabled = true;
        // 三、打不同東西反應不同
        GunFx.Off = false; GunFx.LastKind = -1; P.TestFire(P.Chest + new Vector3(0, -3, 4)); Check("打地面是泥土", GunFx.LastKind == 0, $"{GunFx.LastKind}"); P.TestFire(P.Chest + Vector3.forward * 30 + Vector3.up); Check("打牆是磚石", GunFx.LastKind == 1, $"{GunFx.LastKind}");
        var car = Vehicle.All.FirstOrDefault(q => q && !q.wreck); if (car) { P.Teleport(car.transform.position - car.transform.right * 5); yield return W(.4f); GunFx.LastKind = -1; P.TestFire(car.transform.position + Vector3.up * .9f); Check("打車是金屬", GunFx.LastKind == 2, $"{GunFx.LastKind}"); } else Check("打車是金屬", false, "附近沒有車");

        // 四、連發時準心往左右跑多少
        P.Teleport(spot); Arm(Weapon.All.First(q => q.model == "Smg")); int slot = 2; for (int k = 0; k < 6; k++)
        {
            GunFx.Off = k % 2 == 0; P.TestLook(0, 2); P.ammo[slot] = 999; yield return W(1); var c = Camera.main.transform; var yaw = new List<float>(); var up = new List<float>(); Input.FakeHeld.Add(KeyCode.Mouse0);
            for (float t = 0; t < 1.6f; t += Time.deltaTime) { yield return new WaitForEndOfFrame(); yaw.Add(Mathf.DeltaAngle(0, c.eulerAngles.y)); up.Add(-Mathf.DeltaAngle(0, c.eulerAngles.x)); yield return null; }
            Input.FakeHeld.Remove(KeyCode.Mouse0); float m = yaw.Average(); Row("recoil", GunFx.Off ? "old" : "new", "左右晃動標準差（度）", Mathf.Sqrt(yaw.Average(v => (v - m) * (v - m)))); Row("recoil", GunFx.Off ? "old" : "new", "上抬平均（度）", up.Average() + 2);
        }
        Input.FakeHeld.Clear(); GunFx.Off = false;
        File.WriteAllLines(Path.Combine(dir, "proof.csv"), csv, new System.Text.UTF8Encoding(true)); Check("開槍數據寫好", csv.Count > 30, $"{csv.Count} 列");
    }

    /// <summary>新舊調色與光照在四個地方輪流切換，各三次。</summary>
    IEnumerator PartGrade()
    {
        yield return W(.6f); HUD.Close(); WipeAll(); P.maxHp = P.hp = 1e6f; csv.Clear(); foreach (var n in Actor.All.OfType<Npc>().Where(n => n.site == null).ToArray()) Destroy(n.gameObject); var town = G_Site("瀋陽"); var spot = new Vector3(town.c.x - town.half * .55f, 0, town.c.y - town.half - 7); FindFirstObjectByType<HUD>().enabled = false;

        // 五、調色與光照
        var spots = new (string n, Vector3 p, float hour, float yaw)[] { ("field", Wild(-30, 0), 11, 35), ("wall", spot + Vector3.back * 28, 15.6f, 20), ("street", World.At(town.c.x + 2, town.c.y - town.half * .45f), 12, 180), ("dusk", Wild(-30, 0), 17.4f, 296) };
        foreach (var s in spots)
        {
            P.Teleport(s.p); P.TestLook(s.yaw, 3); World.Hour = s.hour; yield return W(2); for (int r = 0; r < 6; r++)
            {
                int k = r % 2; Cine.Look = k; World.Hour = s.hour; yield return W(1.8f); World.Hour = s.hour; yield return null; yield return null; yield return Grab($"{s.n}_{(k == 0 ? "old" : "new")}"); var id = Scene().ToArray(); var l = id.Select(i => Lum(seen[i])).OrderBy(v => v).ToArray(); string w = k == 0 ? "old" : "new"; float lo = l[l.Length / 4], hi = l[l.Length * 3 / 4], mean = l.Average();
                Row("look_" + s.n, w, "飽和度%", id.Average(i => { var c = seen[i]; float mx = Mathf.Max(c.r, c.g, c.b), mn = Mathf.Min(c.r, c.g, c.b); return mx < 1 ? 0 : (mx - mn) / mx; }) * 100); Row("look_" + s.n, w, "亮度標準差", Mathf.Sqrt(l.Average(v => (v - mean) * (v - mean)))); Row("look_" + s.n, w, "平均亮度", mean);
                Row("look_" + s.n, w, "亮部偏暖(R-B)", id.Where(i => Lum(seen[i]) >= hi).Average(i => (float)seen[i].r - seen[i].b)); Row("look_" + s.n, w, "暗部偏暖(R-B)", id.Where(i => Lum(seen[i]) <= lo).Average(i => (float)seen[i].r - seen[i].b)); Row("look_" + s.n, w, "死黑像素%", 100f * l.Count(v => v < .02f) / l.Length);
            }
        }
        Cine.Look = 0; File.WriteAllLines(Path.Combine(dir, "grade.csv"), csv, new System.Text.UTF8Encoding(true)); Check("數據寫好", csv.Count > 50, $"{csv.Count} 列");
    }

    /// <summary>逐項關掉畫面功能，看一格畫面省下幾毫秒。每次都和旁邊的「全開」比，抵掉溫度和背景的影響。</summary>
    IEnumerator PartCost()
    {
        yield return W(.6f); HUD.Close(); WipeAll(); P.maxHp = P.hp = 1e6f; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; float ms = 0; csv.Clear();
        IEnumerator Time1(float sec) { yield return null; yield return null; yield return null; int f = Time.frameCount; float t = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t < sec) yield return null; ms = (Time.realtimeSinceStartup - t) * 1000 / (Time.frameCount - f); }
        var sun = World.I.sun; var lamp = new GameObject("lamp").AddComponent<Light>(); lamp.type = LightType.Point; lamp.range = 9; lamp.intensity = 3; lamp.enabled = false;
        var set = new (string n, System.Action off, System.Action on)[] {
            ("太陽陰影（全部）", () => sun.shadows = LightShadows.None, () => sun.shadows = LightShadows.Soft), ("陰影 4096→2048", () => Cine.Fit(150, 2048), () => Cine.Fit(150, 4096)), ("陰影距離 150→75", () => Cine.Fit(75, 4096), () => Cine.Fit(150, 4096)),
            ("體積光", () => Cine.Skip(1), () => Cine.Skip(0)), ("環境遮蔽與反彈光", () => Cine.Skip(2), () => Cine.Skip(0)), ("水面反射 28 步→0", () => Shader.SetGlobalFloat("_HdSsrOff", 1), () => Shader.SetGlobalFloat("_HdSsrOff", 0)),
            ("加一盞無陰影燈", () => { lamp.shadows = LightShadows.None; lamp.enabled = true; }, () => lamp.enabled = false), ("加一盞有陰影燈", () => { lamp.shadows = LightShadows.Soft; lamp.enabled = true; }, () => lamp.enabled = false) };
        Vector2 q = Vector2.zero; float best = -1e9f; for (float x = 900; x < 1900; x += 25) for (float z = -1300; z < -300; z += 25) { float v = -Mathf.Abs(World.Shore(x, z) - 6); if (v > best) { best = v; q = new Vector2(x, z); } } var town = G_Site("瀋陽");
        foreach (var s in new (string n, Vector3 p, float yaw)[] { ("街上", World.At(town.c.x + 2, town.c.y - town.half * .7f), 0), ("海邊", World.At(q.x, q.y), 0) })
        {
            P.Teleport(s.p); World.Hour = 10; yield return W(2.5f); if (s.n == "海邊") { float bw = -1; for (int a = 0; a < 360; a += 15) { var d = Quaternion.Euler(0, a, 0) * Vector3.forward * 60; float w = -World.Shore(s.p.x + d.x, s.p.z + d.z); if (w > bw) { bw = w; P.TestLook(a, 14); } } } else P.TestLook(s.yaw, 4); yield return W(.6f); lamp.transform.position = P.transform.position + new Vector3(1.5f, 1.8f, 1.5f);
            foreach (var c in set) for (int r = 0; r < 3; r++) { yield return Time1(.35f); float a = ms; c.off(); yield return Time1(.35f); float b = ms; c.on(); yield return Time1(.35f); a = (a + ms) / 2; Row(s.n, c.n, "全開毫秒", a); Row(s.n, c.n, "差毫秒", b - a); }
        }
        File.WriteAllLines(Path.Combine(dir, "cost.csv"), csv, new System.Text.UTF8Encoding(true)); Check("耗時寫好", csv.Count > 50, $"{Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceName}");
    }
}
