using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>寫實畫風：載入材質貼圖、全畫面調色。</summary>
public static class Style
{
    public static Material Ground, Leaf, Grass;

    public static void Init()
    {
        const int n = 512, layers = 16;
        var raw = Resources.Load<TextAsset>("Textures/surface"); var data = raw.bytes; Resources.UnloadAsset(raw);
        var arr = new Texture2DArray(n, n, layers, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 6 };
        for (int i = 0; i < layers; i++) arr.SetPixelData(data, 0, i, i * n * n * 4);
        arr.Apply(true, true); Shader.SetGlobalTexture("_Surf", arr);
        raw = Resources.Load<TextAsset>("Textures/leaves"); data = raw.bytes; Resources.UnloadAsset(raw);
        var leaf = new Texture2D(1024, 1024, TextureFormat.RGBA32, true, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 2 };
        leaf.SetPixelData(data, 0); leaf.Apply(true, true); Shader.SetGlobalTexture("_Leaves", leaf); Shader.SetGlobalVector("_Leaves_TexelSize", new Vector4(1f / 1024, 1f / 1024, 1024, 1024));
        Ground = new Material(Resources.Load<Shader>("Shaders/Ground"));
        var ls = Resources.Load<Shader>("Shaders/Leaf"); Leaf = new Material(ls) { enableInstancing = true }; Grass = new Material(ls); Grass.SetFloat("_Fade", GrassField.R);
    }
}

public class Grade : MonoBehaviour
{
    Material m;
    void Awake() => m = new Material(Resources.Load<Shader>("Shaders/Grade"));
    void OnRenderImage(RenderTexture a, RenderTexture b) => Graphics.Blit(a, b, m);
}

/// <summary>鏡頭附近的草叢：一格一格產生，走遠就回收。</summary>
public class GrassField : MonoBehaviour
{
    public const float R = 68; const float Cell = 8; const int Per = 150;
    readonly Dictionary<Vector2Int, GameObject> live = new Dictionary<Vector2Int, GameObject>(); readonly Stack<GameObject> pool = new Stack<GameObject>(); readonly List<Vector2Int> drop = new List<Vector2Int>(), order = new List<Vector2Int>();
    readonly List<Vector3> v = new List<Vector3>(), nn = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<Color> col = new List<Color>(); readonly List<int> tri = new List<int>();

    void Awake()
    {
        int k = Mathf.CeilToInt(R / Cell);
        for (int i = -k; i <= k; i++) for (int j = -k; j <= k; j++) if (new Vector2(i, j).magnitude * Cell < R + 2) order.Add(new Vector2Int(i, j));
        order.Sort((a, b) => a.sqrMagnitude.CompareTo(b.sqrMagnitude));
    }

    void LateUpdate()
    {
        var c = transform.position; var at = new Vector2Int(Mathf.FloorToInt(c.x / Cell), Mathf.FloorToInt(c.z / Cell));
        drop.Clear(); foreach (var k in live) if ((k.Key - at).magnitude * Cell > R + 14) drop.Add(k.Key);
        foreach (var k in drop) { var g = live[k]; live.Remove(k); if (g) { g.SetActive(false); pool.Push(g); } }
        int left = live.Count < order.Count / 2 ? 12 : 3;      // 剛傳送過來時快一點鋪滿
        foreach (var o in order) { var k = at + o; if (live.ContainsKey(k)) continue; live[k] = Make(k); if (--left <= 0) break; }
    }

    GameObject Make(Vector2Int k)
    {
        var r = new System.Random(k.x * 7919 + k.y * 104729); float F(float a, float b) => a + (float)r.NextDouble() * (b - a);
        v.Clear(); nn.Clear(); uv.Clear(); col.Clear(); tri.Clear(); var mid = new Vector2((k.x + .5f) * Cell, (k.y + .5f) * Cell); var cl = World.Climate(mid.x, mid.y); float bare = Mathf.Clamp01(cl.x * 1.05f); Site near = null; foreach (var s in World.Sites) if (Vector2.Distance(s.c, mid) < s.r + 12) near = s;
        for (int i = 0; i < Per; i++)
        {
            float x = (k.x + F(0, 1)) * Cell, z = (k.y + F(0, 1)) * Cell, keep = F(0, 1);
            if (Mathf.Abs(x - World.MidX) > World.HalfX - 5 || Mathf.Abs(z) > World.HalfZ - 5 || World.RiverDist(x, z) < 12 || World.Shore(x, z) < 24 || keep < bare) continue;
            if (near != null)
            {
                if (near.kind == SiteKind.Town && Mathf.Max(Mathf.Abs(x - near.c.x), Mathf.Abs(z - near.c.y)) < near.half + 4) continue;
                if (keep > Mathf.InverseLerp(near.r * .55f, near.r, Vector2.Distance(near.c, new Vector2(x, z))) + .08f) continue;
            }
            if (World.RoadDist(x, z) < 3.4f + keep * 1.4f) continue;
            float pn = Mathf.PerlinNoise(x * .05f + 3, z * .05f + 7), h = F(.3f, .62f) * (.7f + Mathf.PerlinNoise(x * .13f, z * .13f) * .8f), w = F(.38f, .62f), a = F(0, 3.14f);
            var p = World.At(x, z) + Vector3.down * .03f; var tint = Color.Lerp(Color.Lerp(Color.Lerp(new Color(.36f, .43f, .28f), new Color(.47f, .47f, .31f), pn), Color.Lerp(new Color(.27f, .41f, .2f), new Color(.38f, .47f, .25f), pn), cl.z), new Color(.68f, .68f, .6f), cl.y * .7f) * F(.85f, 1.12f); tint.a = 1;
            for (int q = 0; q < 2; q++)
            {
                float b = a + q * 1.57f; var side = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * w; int o = v.Count;
                v.Add(p - side); v.Add(p + side); v.Add(p + side + Vector3.up * h); v.Add(p - side + Vector3.up * h);
                uv.Add(new Vector2(.503f, .503f)); uv.Add(new Vector2(.997f, .503f)); uv.Add(new Vector2(.997f, .997f)); uv.Add(new Vector2(.503f, .997f));
                for (int e = 0; e < 4; e++) { nn.Add(Vector3.up); col.Add(tint); }
                tri.Add(o); tri.Add(o + 2); tri.Add(o + 1); tri.Add(o); tri.Add(o + 3); tri.Add(o + 2);
            }
        }
        if (v.Count == 0) return null;
        GameObject g; if (pool.Count > 0) { g = pool.Pop(); g.SetActive(true); }
        else { g = new GameObject("GrassCell"); g.AddComponent<MeshFilter>().sharedMesh = new Mesh(); var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = Style.Grass; mr.shadowCastingMode = ShadowCastingMode.Off; }
        var m = g.GetComponent<MeshFilter>().sharedMesh; m.Clear(); m.SetVertices(v); m.SetNormals(nn); m.SetUVs(0, uv); m.SetColors(col); m.SetTriangles(tri, 0); return g;
    }
}
