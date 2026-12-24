using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>寫實畫風：載入材質貼圖、全畫面調色。</summary>
public static class Style
{
    public static Material Ground, Leaf, Grass, Jungle, Fern, Meadow;

    public static void Init()
    {
        const int layers = 16;
        var raw = Resources.Load<TextAsset>("Textures/surface"); var data = raw.bytes; Resources.UnloadAsset(raw); int n = Mathf.RoundToInt(Mathf.Sqrt(data.Length / 4 / layers)), L; int Side() => Mathf.RoundToInt(Mathf.Sqrt(data.Length / 4));      // 網頁版的貼圖比較小
        var arr = new Texture2DArray(n, n, layers, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 6 };
        for (int i = 0; i < layers; i++) arr.SetPixelData(data, 0, i, i * n * n * 4);
        arr.Apply(true, true); Shader.SetGlobalTexture("_Surf", arr);
        raw = Resources.Load<TextAsset>("Textures/leaves"); data = raw.bytes; Resources.UnloadAsset(raw);
        L = Side(); var leaf = new Texture2D(L, L, TextureFormat.RGBA32, true, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 2 };
        leaf.SetPixelData(data, 0); leaf.Apply(true, true); Shader.SetGlobalTexture("_Leaves", leaf); Shader.SetGlobalVector("_Leaves_TexelSize", new Vector4(1f / L, 1f / L, L, L));
        if (!Web.On) { Shader.SetGlobalTexture("_SurfA", Resources.Load<Texture>("HD2/Surf_A")); Shader.SetGlobalTexture("_SurfN", Resources.Load<Texture>("HD2/Surf_N")); }      // 電腦版：實拍材質圖集
        else if (Web.Rich) { var ta = Resources.Load<Texture>("Web/Surf_A"); bool own = ta; Shader.SetGlobalTexture("_SurfA", own ? ta : Resources.Load<Texture>("HD2/Surf_A")); Shader.SetGlobalTexture("_SurfN", Resources.Load<Texture>(own ? "Web/Surf_N" : "HD2/Surf_N")); }
        Lit.Init(); Ground = new Material(Web.Shader("Ground"));
        var ls = Web.Shader("Leaf"); Leaf = new Material(ls) { enableInstancing = true }; Grass = new Material(ls); Grass.SetFloat("_Fade", GrassField.R); Leaf.SetTexture("_Leaves", leaf); Grass.SetTexture("_Leaves", leaf); if (!Web.On) { Meadow = new Material(Arch.Plant); Meadow.SetFloat("_Fade", GrassField.R); }
        raw = Resources.Load<TextAsset>("Textures/jungle"); data = raw.bytes; Resources.UnloadAsset(raw); L = Side(); var wild = new Texture2D(L, L, TextureFormat.RGBA32, true, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 2 };
        wild.SetPixelData(data, 0); wild.Apply(true, true); Jungle = new Material(ls) { enableInstancing = true }; Jungle.SetTexture("_Leaves", wild); Fern = new Material(ls); Fern.SetTexture("_Leaves", wild); Fern.SetFloat("_Fade", GrassField.R);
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
    public const float R = 48; const float Cell = 8; const int Per = 70;
    readonly Dictionary<Vector2Int, GameObject> live = new Dictionary<Vector2Int, GameObject>(); readonly Stack<GameObject> pool = new Stack<GameObject>(); readonly List<Vector2Int> drop = new List<Vector2Int>(), order = new List<Vector2Int>();
    readonly List<Vector3> v = new List<Vector3>(), nn = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<Color> col = new List<Color>(); readonly List<int> tri = new List<int>(), wild = new List<int>(); readonly List<Vector4> ex = new List<Vector4>();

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
        v.Clear(); nn.Clear(); uv.Clear(); col.Clear(); tri.Clear(); wild.Clear(); ex.Clear(); bool hd = !Web.On; var mid = new Vector2((k.x + .5f) * Cell, (k.y + .5f) * Cell); var cl = World.Climate(mid.x, mid.y); float bare = Mathf.Clamp01(cl.x * 1.05f), jun = mid.y < -600 ? World.Jungle(mid.x, mid.y) : 0; int fd = World.FieldAt(new Vector3(mid.x, 0, mid.y), 48); if (fd >= 0 && World.BuiltAt(fd)) bare = Mathf.Max(bare, .72f); Site near = null; foreach (var s in World.Sites) if (Vector2.Distance(s.c, mid) < s.r + 12) near = s;
        for (int i = 0, per = Web.Pick(34, 34, 14); i < per; i++)
        {
            float x = (k.x + F(0, 1)) * Cell, z = (k.y + F(0, 1)) * Cell, keep = F(0, 1);
            if (Mathf.Abs(x - World.MidX) > World.HalfX - 5 || Mathf.Abs(z) > World.HalfZ - 5 || World.RiverDist(x, z) < 12 || World.Shore(x, z) < 24 || keep < bare) continue;
            if (near != null)
            {
                if (near.kind == SiteKind.Town && Mathf.Max(Mathf.Abs(x - near.c.x), Mathf.Abs(z - near.c.y)) < near.half + 4) continue;
                if (keep > Mathf.InverseLerp(near.r * .55f, near.r, Vector2.Distance(near.c, new Vector2(x, z))) + .08f) continue;
            }
            if (World.RoadDist(x, z) < 3.4f + keep * 1.4f) continue;
            float pn = Mathf.PerlinNoise(x * .05f + 3, z * .05f + 7), h = F(.26f, .52f) * (.7f + Mathf.PerlinNoise(x * .13f, z * .13f) * .8f), w = F(.38f, .62f), a = F(0, 3.14f);
            var p = World.At(x, z) + Vector3.down * .03f; var tint = Color.Lerp(Color.Lerp(Color.Lerp(new Color(.36f, .43f, .28f), new Color(.47f, .47f, .31f), pn), Color.Lerp(new Color(.27f, .41f, .2f), new Color(.38f, .47f, .25f), pn), cl.z), new Color(.68f, .68f, .6f), cl.y * .7f) * F(.85f, 1.12f); tint.a = 1;
            bool dry = cl.x > .4f && F(0, 1) < cl.x * 1.6f - .3f, fern = !dry && jun > .25f && i % 4 == 0 && F(0, 1) < jun; float u0 = fern ? .003f : .503f; var into = dry || fern ? wild : tri;      // 沙漠長乾草，叢林長半人高的蕨叢
            if (fern) { h = F(.75f, 1.45f); w = F(.7f, 1.15f); tint = Color.Lerp(new Color(.34f, .47f, .24f), new Color(.47f, .60f, .30f), pn) * F(.8f, 1.12f); tint.a = 1; } else if (dry) { if (i % 3 > 0) continue; h *= 1.15f; tint = Color.Lerp(new Color(.66f, .58f, .40f), new Color(.78f, .68f, .46f), pn); }
            float e0 = 0, e1 = 0; if (hd) { bool snow = cl.y > .45f; float patch = Mathf.PerlinNoise(x * .11f + 31, z * .11f + 17); if (!fern && !dry && (patch < .42f || snow && i % 3 > 0)) continue; int cell = fern ? 10 : dry ? 13 : snow || cl.x > .3f && pn > .5f || patch < .47f ? 13 : i % 17 == 0 ? 15 : 12; e0 = cell % 4 / 4f + .002f; e1 = 1 - cell / 4 / 4f - .248f; float lush = Mathf.InverseLerp(.4f, .7f, patch); w *= fern ? 1 : cell == 15 ? .7f : .8f + .25f * lush; h *= fern ? .85f : .6f + .4f * lush; tint = Color.Lerp(tint * 1.8f, new Color(1, .97f, .78f), .4f) * F(.86f, 1.12f); tint.a = 1; }
            for (int q = 0; q < 2; q++)
            {
                float b = a + q * 1.57f; var side = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * w; int o = v.Count;
                v.Add(p - side); v.Add(p + side); v.Add(p + side + Vector3.up * h); v.Add(p - side + Vector3.up * h);
                if (hd) { uv.Add(new Vector2(e0, e1)); uv.Add(new Vector2(e0 + .246f, e1)); uv.Add(new Vector2(e0 + .246f, e1 + .246f)); uv.Add(new Vector2(e0, e1 + .246f)); for (int e = 0; e < 4; e++) ex.Add(new Vector4(e < 2 ? .45f : 1, 5 / 255f, 0, e < 2 ? 0 : .75f)); }
                else { uv.Add(new Vector2(u0, .503f)); uv.Add(new Vector2(u0 + .494f, .503f)); uv.Add(new Vector2(u0 + .494f, .997f)); uv.Add(new Vector2(u0, .997f)); }
                for (int e = 0; e < 4; e++) { nn.Add(Vector3.up); col.Add(tint); }
                into.Add(o); into.Add(o + 2); into.Add(o + 1); into.Add(o); into.Add(o + 3); into.Add(o + 2);
            }
        }
        if (v.Count == 0) return null;
        GameObject g; if (pool.Count > 0) { g = pool.Pop(); g.SetActive(true); }
        else { g = new GameObject("GrassCell"); g.AddComponent<MeshFilter>().sharedMesh = new Mesh(); var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterials = Web.On ? new[] { Style.Grass, Style.Fern } : new[] { Style.Meadow, Style.Meadow }; mr.shadowCastingMode = ShadowCastingMode.Off; }
        var m = g.GetComponent<MeshFilter>().sharedMesh; m.Clear(); m.SetVertices(v); m.SetNormals(nn); m.SetUVs(0, uv); if (hd) m.SetUVs(1, ex); m.SetColors(col); m.subMeshCount = 2; m.SetTriangles(tri, 0); m.SetTriangles(wild, 1); return g;
    }
}
