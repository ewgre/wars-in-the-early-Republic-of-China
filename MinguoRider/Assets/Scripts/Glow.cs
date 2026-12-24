using System.Collections.Generic;
using UnityEngine;

/// <summary>掉在地上的東西會發光：武器紅、裝備綠、精良藍、傳奇金。整批共用網格與材質，手機也不吃力。</summary>
public class Glow : MonoBehaviour
{
    public static readonly Color Arms = new Color(1, .27f, .2f), Gear = new Color(.42f, 1, .5f), Fine = new Color(.4f, .75f, 1), Epic = new Color(1, .78f, .28f);
    static readonly Dictionary<Color, Mesh> made = new Dictionary<Color, Mesh>(); MeshRenderer r; float tick, tall, seed;

    public static void Add(GameObject go, Color c, float tall)
    {
        var g = new GameObject("Glow").AddComponent<Glow>(); g.tall = tall; g.seed = Random.value * 6; var t = g.transform; t.SetParent(go.transform, false); var p = go.transform.position; t.position = new Vector3(p.x, World.Ground(p) + .04f, p.z);
        var k = go.transform.lossyScale; t.localScale = new Vector3(1 / k.x, tall / k.y, 1 / k.z);
        g.gameObject.AddComponent<MeshFilter>().sharedMesh = Shape(c); g.r = g.gameObject.AddComponent<MeshRenderer>(); g.r.sharedMaterial = Art.Line; g.r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; g.r.receiveShadows = false; g.tick = Random.value * .3f;
    }

    /// <summary>三片交叉的光柱（中間亮、兩邊和頂端淡掉）加地上一圈光。</summary>
    public static Mesh Shape(Color c)
    {
        if (made.TryGetValue(c, out var m) && m) return m; var v = new List<Vector3>(); var q = new List<Color>(); var t = new List<int>(); Color A(float a) => new Color(c.r, c.g, c.b, a); var hot = Color.Lerp(c, Color.white, .45f);
        for (int k = 0; k < 3; k++)
        {
            float a = k * Mathf.PI / 3; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .3f; int o = v.Count;
            foreach (float y in new[] { 0f, .35f, 1f }) foreach (int x in new[] { -1, 0, 1 }) { v.Add(d * x * (1 - y * .45f) + Vector3.up * y); float f = y == 0 ? .5f : y < 1 ? .3f : 0; q.Add(x == 0 ? new Color(hot.r, hot.g, hot.b, f) : A(0)); }
            for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++) { int b = o + j * 3 + i; t.AddRange(new[] { b, b + 3, b + 1, b + 1, b + 3, b + 4 }); }
        }
        int n = v.Count; const int S = 20; v.Add(Vector3.zero); q.Add(A(.6f)); for (int i = 0; i <= S; i++) { float a = i * Mathf.PI * 2 / S; v.Add(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .75f); q.Add(A(0)); if (i > 0) t.AddRange(new[] { n, n + i, n + i + 1 }); }
        m = new Mesh { name = "Glow" }; m.SetVertices(v); m.SetColors(q); m.SetUVs(0, new List<Vector2>(new Vector2[v.Count])); m.SetTriangles(t, 0); m.RecalculateBounds(); return made[c] = m;
    }

    void Update()
    {
        if ((tick -= Time.deltaTime) <= 0) { tick = .35f; var cam = Camera.main; r.enabled = cam && (cam.transform.position - transform.position).sqrMagnitude < (tall > 5 ? 160 * 160 : Web.Phone ? 45 * 45 : 70 * 70); }
        if (!r.enabled) return; var s = transform.localScale; var k = transform.parent.lossyScale; s.y = tall * (1 + .12f * Mathf.Sin(Time.time * 2.4f + seed)) / k.y; transform.localScale = s;
    }
}