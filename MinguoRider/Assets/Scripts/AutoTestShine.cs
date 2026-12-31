using System.Collections;
using System.Linq;
using UnityEngine;

/// <summary>畫面測試：PBR 反射、大氣透視、逆光、船尾流、涉水漣漪、雨點；每個場景量張數並拍一張。</summary>
public partial class AutoTest
{
    IEnumerator ShineShot(string n)
    {
        int f0 = Time.frameCount; float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t0 < 2) yield return null;
        Debug.Log($"PERF {n} {(Time.frameCount - f0) / (Time.realtimeSinceStartup - t0):0} FPS 波紋 {Ripples.Count}"); Debug.Log("SHOT " + n); yield return Shot("shine_" + n);
        if (Web.On) for (float t = 0; t < 1.2f; t += Time.unscaledDeltaTime) yield return null;
    }
    IEnumerator PartShine()
    {
        yield return W(.6f); HUD.Close(); WipeAll(); P.maxHp = P.hp = 1e6f;
        Check("反射用的天空已建立", RenderSettings.customReflectionTexture != null && RenderSettings.defaultReflectionMode == UnityEngine.Rendering.DefaultReflectionMode.Custom);
        foreach (var n in new[] { "Uniform", "Folk", "FolkHead", "Skin", "Flag", "Fx", "Ripple" }) { var s = Resources.Load<Shader>("Shaders/" + n); Check("著色器可用 " + n, s && s.isSupported); if (!Web.On && n != "Fx" && n != "Ripple") Check("仍走延遲打光 " + n, new Material(s).FindPass("DEFERRED") >= 0); }
        if (Web.On) foreach (var n in new[] { "Vertex", "Stone", "Ground", "Leaf", "Sky", "Water" }) { var s = Resources.Load<Shader>("Shaders/Web/" + n); Check("網頁著色器可用 " + n, s && s.isSupported); }

        // 遠山與大氣透視、傍晚逆光
        P.Teleport(Wild(-30, 0)); World.Hour = 10; P.TestLook(35, 3); yield return W(1.6f); yield return ShineShot("1_far");
        World.Hour = 17.1f; P.TestLook(296, 3); for (int i = 0; i < 10; i++) G.Recruit(Fac.Zhi); yield return W(1.6f); yield return ShineShot("2_backlight");
        var town = G_Site("瀋陽"); P.Teleport(new Vector3(town.c.x, 0, town.c.y - town.half - 34)); World.Hour = 16.6f; P.TestLook(330, 0); yield return W(2); yield return ShineShot("3_wall");

        // 同一個畫面輪流用 PBR 和便宜的打光，看差多少
        if (Web.On) { float full = 0, lite = 0; for (int k = 0; k < 4; k++) { Web.Cheap(k % 2 == 1); yield return null; yield return null; int f0 = Time.frameCount; float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t0 < 1.2f) yield return null; float ms = (Time.realtimeSinceStartup - t0) * 1000 / (Time.frameCount - f0); if (k % 2 == 1) lite += ms / 2; else full += ms / 2; } Web.Cheap(false); Debug.Log($"PERF 對照 PBR {full:0.0} 毫秒，便宜打光 {lite:0.0} 毫秒"); }

        // 涉水：找一處及腰的河
        var river = Vector3.zero; for (float x = World.MidX - 900; x < World.MidX + 900 && river == Vector3.zero; x += 6) for (float z = -900; z < 900; z += 6) { if (World.Shore(x, z) < 60) continue; float h = World.H(x, z); if (h < World.Water - .35f && h > World.Water - .8f) { river = new Vector3(x, h, z); break; } }
        Check("找到淺水", river != Vector3.zero); World.Hour = 9; P.Teleport(river); P.TestLook(20, 16); yield return W(.8f); P.testWalk = true; yield return W(1.6f); int waded = Ripples.Count; yield return ShineShot("4_wade"); P.testWalk = false; Check("涉水有漣漪", waded > 0 || Ripples.Count > 0, $"{waded}");
        Showers.Force = true; yield return W(2.5f); Check("下雨時水面有雨點", Ripples.Rain > .9f, $"{Ripples.Rain:0.00}"); yield return ShineShot("5_rain"); Showers.Force = false; for (float w = 0; w < 8 && Ripples.Rain > .02f; w += Time.unscaledDeltaTime) yield return null; Check("雨停就沒有", Ripples.Rain < .05f, $"{Ripples.Rain:0.00}");

        // 出海
        Vector2 q = Vector2.zero; float best = -1e9f; for (float x = 900; x < 1900; x += 25) for (float z = -1300; z < -300; z += 25) { float v = -Mathf.Abs(World.Shore(x, z) + 90); if (v > best) { best = v; q = new Vector2(x, z); } }
        World.Hour = 9.4f; var b = Boat.Make(q, 40, null); yield return null; G.Board(b); b.auto = true; for (float t = 0; t < 6; t += Time.deltaTime) { b.Steer(1, 0, true); yield return null; }
        Check("行船有尾流", Ripples.Count > (Web.Phone ? 15 : 40), $"{Ripples.Count} 個波，船速 {b.speed:0.0}"); float e0 = Time.realtimeSinceStartup; P.TestLook(40, 24); while (Time.realtimeSinceStartup - e0 < .5f) { b.Steer(1, 0, true); yield return null; } yield return ShineShot("6_wake");
        World.Hour = 17.1f; P.TestLook(296, 8); yield return W(.5f); yield return ShineShot("7_seadusk");
        Ripples.Splash(new Vector3(b.transform.position.x + 20, World.Water, b.transform.position.z), 5); Check("砲彈落水有水花", Ripples.Count >= 3);
    }
}
