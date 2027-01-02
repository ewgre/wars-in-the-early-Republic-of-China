#if !UNITY_WEBGL && !UNITY_ANDROID
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>畫面樣張：城門夜戰。手電筒光束、火把、塵霧、城門炸開後火光湧出。</summary>
public partial class Film
{
    /// <summary>永遠面向鏡頭的光束：中間亮、兩側和遠端淡掉。</summary>
    class Beam
    {
        readonly Mesh m = new Mesh(); readonly GameObject go; readonly Light l; readonly Vector3[] v = new Vector3[15]; readonly Color[] c = new Color[15];
        public Beam(Color col, float range, float angle, float power, bool shadow)
        {
            go = new GameObject("Beam"); m.MarkDynamic(); go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = Art.Line; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l = new GameObject("BeamLight").AddComponent<Light>(); l.type = LightType.Spot; l.color = col; l.range = range; l.spotAngle = angle; l.intensity = power; l.shadows = shadow ? LightShadows.Soft : LightShadows.None; l.shadowBias = .04f;
            var t = new List<int>(); for (int y = 0; y < 4; y++) for (int x = 0; x < 2; x++) { int b = y * 3 + x; t.AddRange(new[] { b, b + 3, b + 1, b + 1, b + 3, b + 4 }); } m.vertices = v; m.colors = c; m.uv = new Vector2[15]; m.triangles = t.ToArray();
        }
        public void Aim(Vector3 from, Vector3 to, Vector3 eye, float len, float a)
        {
            l.transform.position = from; l.transform.rotation = Quaternion.LookRotation(to - from); var d = (to - from).normalized; var s = Vector3.Cross(d, eye - (from + d * len * .4f)).normalized; float w = Mathf.Tan(l.spotAngle * .5f * Mathf.Deg2Rad) * .8f;
            for (int y = 0; y < 5; y++) { float k = y / 4f, q = k * k; for (int x = 0; x < 3; x++) { v[y * 3 + x] = from + d * (len * q) + s * ((x - 1) * (.05f + len * q * w)); var h = l.color; h.a = x == 1 ? a * Mathf.Pow(1 - k, 1.4f) : 0; c[y * 3 + x] = h; } }
            m.vertices = v; m.colors = c; m.RecalculateBounds();
        }
        public void End() { UnityEngine.Object.Destroy(go); UnityEngine.Object.Destroy(l.gameObject); }
    }

    static Light Lamp(Vector3 p, Color c, float range, float power) { var l = new GameObject("Lamp").AddComponent<Light>(); l.transform.position = p; l.color = c; l.range = range; l.intensity = power; return l; }

    IEnumerator E20()
    {
        World.Hour = 22.4f; var s = Game.SiteOf("武漢"); G.StartBattle(Fac.Wan, s.owner == Fac.Wan ? Fac.Zhi : s.owner, s); var g = G.battle; g.asked = true; Hide(true); P.Teleport(s.Pos + g.dir * (s.half + 50)); for (float t = 0; t < 30 && !g.live; t += Time.deltaTime) yield return null; yield return Wait(1.5f); G.TakeSide(0); g.muster = 0;
        var d = g.dir; var r = Side(d); var gate = G.MainGate; var gp = gate.transform.position; gp.y = World.H(gp.x, gp.z); for (int i = 0; i < 16; i++) g.ua.Add(G.Soldier(Fac.Wan, World.At(gp.x, gp.z) + d * 40, null)); OnFoot();
        var men = g.ua.Where(n => n && !n.dead).ToList(); var spot = new[] { new Vector2(-1.15f, 9.1f), new Vector2(1.55f, 8.2f), new Vector2(-3.1f, 6.2f), new Vector2(3.4f, 5.4f), new Vector2(-2.2f, 3.6f), new Vector2(2.4f, 3.2f) };
        for (int i = 0; i < men.Count; i++) { var n = men[i]; var o = i < spot.Length ? spot[i] : new Vector2((i % 6 - 2.5f) * 1.7f, 17 + i / 6 * 2.4f); var q = gp + r * o.x + d * o.y; n.JumpTo(World.At(q.x, q.z)); n.transform.rotation = Quaternion.LookRotation(-d); n.ally = true; n.maxHp = n.hp = 900; n.speedMul = 0; }
        var white = new Color(1, .93f, .8f); var fire = new Color(1, .5f, .17f); var beams = new[] { new Beam(white, 24, 26, 3.4f, true), new Beam(white, 24, 23, 3.4f, true), new Beam(white, 20, 22, 2.4f, false) };
        var lamps = new List<Light> { Lamp(gp + d * 4.4f - r * 3.7f + Up(2.7f), fire, 10, .8f), Lamp(gp + d * 4.4f + r * 3.7f + Up(2.7f), fire, 10, .8f), Lamp(gp + d * 4 - r * 9 + Up(7), new Color(.35f, .55f, 1), 20, 1.6f) };
        var street = FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l != World.I.sun && l.name != "Lamp" && l.name != "BeamLight").ToArray();      // 路燈沒有陰影，會穿牆照亮外牆，壓暗
        bool open = false; float puff = 0, bang = 99; Light glow = null;
        yield return Roll("20_gate", 7, t =>
        {
            World.Hour = 22.4f; RenderSettings.ambientSkyColor = new Color(.075f, .1f, .16f); RenderSettings.ambientEquatorColor = new Color(.05f, .06f, .09f); RenderSettings.ambientGroundColor = new Color(.03f, .03f, .035f); World.I.sun.intensity = .2f; foreach (var l in street) if (l) l.intensity = .1f; Cine.Mood = .5f; float k = S(-.5f, 7, t), kick = t > 3.2f && t < 4.4f ? Mathf.Sin(t * 55) * (4.4f - t) * .9f : 0; var eye = H(gp + d * (12.6f - k * 1.9f) + r * (.5f - k * .4f), 1.5f + k * .15f); Look(eye, gp + Up(1.95f), 46, kick);
            for (int i = 0; i < 2; i++) { lamps[i].intensity = 1.1f + Mathf.PerlinNoise(t * 9, i * 7) * .8f; if (t >= puff) { var p = lamps[i].transform.position; for (int q = 0; q < 4; q++) Art.Puff(p + Up(q * .13f), new Color(1, .5f + q * .02f, .16f, .5f), 2, .26f - q * .05f, .25f, .3f); Art.Puff(p, new Color(1, .93f, .62f, .9f), 2, .13f, .2f, .25f); Art.Puff(p + Up(.4f), new Color(1, .85f, .4f, 1), 2, .03f, 1.8f, 1.1f); } }
            if (t >= puff) { puff = t + .06f; var q = gp + d * Random.Range(1f, 9f) + r * Random.Range(-6f, 6f); q = H(q, Random.Range(.1f, .5f)); Art.Puff(q, new Color(.5f, .5f, .55f, .09f), 1, 3.2f, .3f, 3); Art.Puff(q + Up(Random.Range(.5f, 2.6f)), new Color(1, .93f, .8f, .5f), 2, .018f, .25f, 2.4f); }
            for (int i = 0; i < 3; i++) { var n = men[i]; if (!n) continue; var f = n.transform; var from = f.position + Up(1.42f) + f.forward * .5f + f.right * .28f; var to = gp + r * ((i == 0 ? 1.4f : i == 1 ? -1.3f : .4f) + Mathf.Sin(t * .8f + i * 2) * .9f) + Up(2.2f + Mathf.Sin(t * .6f + i) * .6f); if (open) to = from + f.forward * 9 + Up(-.3f); beams[i].Aim(from, to, eye, 8.5f, .62f); }
            if (!open) { foreach (var n in men) if (n) { n.speedMul = 0; n.transform.rotation = Quaternion.LookRotation(-d); } if (t > 3.2f) { open = true; bang = t; for (int i = 0; i < 4; i++) Bang(gp - d * .6f + r * (i * 1.3f - 2) + Up(1 + i % 2 * 1.3f), 1.5f, 3); Art.Puff(gp + Up(2), new Color(1, .75f, .3f, 1), 90, .06f, 11, 1.7f); gate.Hit(1e7f, gp + Up(2)); glow = Lamp(gp - d * 5 + Up(2.6f), fire, 20, 4); lamps.Add(glow); } }
            else { float u = t - bang; foreach (var n in men) if (n) n.speedMul = u > .7f ? 1.4f : 0; glow.intensity = 3.2f + Mathf.PerlinNoise(t * 7, 3) * 2; }
        });
        Cine.Mood = 1; foreach (var b in beams) b.End(); foreach (var l in lamps) Destroy(l.gameObject);
    }
}
#endif