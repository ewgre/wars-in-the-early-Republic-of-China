using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>第二代建築與街道擺設（只有電腦版）：讀 HD2/Arch 裡的壓縮網格，三級細節。既有建築只換外觀，碰撞仍用舊模型。</summary>
public static class Arch
{
    public class Set { public Mesh[] lod; public Bounds b; }
    static readonly Dictionary<string, Set> cache = new Dictionary<string, Set>(); static Dictionary<string, List<string>> names; static Material mat, plant; static readonly HashSet<string> flora = new HashSet<string>(); public static int Dressed; public static Material Plant { get { if (!plant) { plant = new Material(Resources.Load<Shader>("Shaders/Flora")) { enableInstancing = true }; plant.SetTexture("_LeafA", Resources.Load<Texture>("HD2/Leaf_A")); } return plant; } }
    /// <summary>樹、灌木、石頭：可以放大縮小。</summary>
    public static bool Flora(string model) => Has(model) && flora.Contains(model);
    static readonly VertexAttributeDescriptor[] Layout = { new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4) };
    const int Stride = 36;

    static string dir; /// <summary>網頁版讀的是抽掉最細一級的版本。</summary>
    static string Dir => dir ??= Web.On && Resources.Load<TextAsset>("Web/Arch/index") ? "Web/Arch/" : "HD2/Arch/";
    public static void Reset() { cache.Clear(); Folk.Reset(); names = null; mat = plant = null; flora.Clear(); Dressed = 0; }
    /// <summary>這個模型有哪幾種樣子；null 表示沒有新版。</summary>
    public static List<string> Looks(string model)
    {
        if (Web.On && !Web.Rich) return null;
        if (names == null)
        {
            names = new Dictionary<string, List<string>>(); foreach (var f in Web.On ? new[] { "index" } : new[] { "index", "flora", "forts" }) { var ix = Resources.Load<TextAsset>(Dir + f);
            if (ix) foreach (var n in ix.text.Split(new[] { '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries)) { var k = n.Split('_')[0]; if (f == "flora") flora.Add(k); if (!names.TryGetValue(k, out var l)) names[k] = l = new List<string>(); l.Add(n); } }
        }
        return names.TryGetValue(model, out var r) ? r : null;
    }
    public static bool Has(string model) => Looks(model) != null;

    static Set Load(string file)
    {
        if (cache.TryGetValue(file, out var s) && s.lod[0]) return s;
        var ta = Resources.Load<TextAsset>(Dir + file); byte[] d; using (var ms = new MemoryStream(ta.bytes)) using (var z = new DeflateStream(ms, CompressionMode.Decompress)) using (var o = new MemoryStream()) { z.CopyTo(o); d = o.ToArray(); }
        Resources.UnloadAsset(ta);
        int p = 0; int I() { int v = System.BitConverter.ToInt32(d, p); p += 4; return v; }
        int n = I(); s = new Set { lod = new Mesh[n] };
        for (int i = 0; i < n; i++)
        {
            int nv = I(), ni = I(); var m = new Mesh { name = file + "_" + i }; s.lod[i] = m; if (nv == 0) continue;
            m.SetVertexBufferParams(nv, Layout); m.SetVertexBufferData(d, p, 0, nv * Stride, 0, MeshUpdateFlags.DontValidateIndices); p += nv * Stride;
            m.SetIndexBufferParams(ni, IndexFormat.UInt32); m.SetIndexBufferData(d, p, 0, ni * 4, MeshUpdateFlags.DontValidateIndices); p += ni * 4; m.subMeshCount = 1; m.SetSubMesh(0, new SubMeshDescriptor(0, ni), MeshUpdateFlags.DontValidateIndices); m.RecalculateBounds(); m.UploadMeshData(true);
        }
        s.b = (s.lod[0].vertexCount > 0 ? s.lod[0] : s.lod[1]).bounds; return cache[file] = s;
    }
    static int Hash(Vector3 p) => ((Mathf.RoundToInt(p.x * 7.3f) * 73856093 ^ Mathf.RoundToInt(p.z * 5.1f) * 19349663) & 0x7fffffff) >> 3;

    /// <summary>幫已經擺好的舊模型換上新外觀。</summary>
    public static void Dress(GameObject go, string model)
    {
        var l = Looks(model); if (l == null) return; foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) r.enabled = false;
        Attach(go, l[Hash(go.transform.position) % l.Count]); Dressed++;
    }
    static Bounds Attach(GameObject go, string file)
    {
        if (!mat) mat = new Material(Web.Shader("Build")) { enableInstancing = true };
        var s = Load(file); var lods = new List<LOD>(); float size = Mathf.Max(s.b.size.x, Mathf.Max(s.b.size.y, s.b.size.z)), k = Mathf.InverseLerp(1.5f, 12, size); var far = new[] { Mathf.Lerp(16, 34, k), Mathf.Lerp(48, 120, k), size < 4 ? 130f : 520f };      // 大房子遠一點才換簡單版
        for (int i = 0; i < 3; i++)
        {
            if (s.lod[i].vertexCount == 0 || Web.On && i == 0 && s.lod[1].vertexCount > 0) continue; var g = new GameObject("Arch" + i) { layer = go.layer }; g.transform.SetParent(go.transform, false); g.AddComponent<MeshFilter>().sharedMesh = s.lod[i]; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = flora.Contains(file.Split('_')[0]) ? Plant : mat; if (i == 2) r.shadowCastingMode = ShadowCastingMode.Off;
            lods.Add(new LOD(Mathf.Min(.98f - i * .01f, size / (1.2f * far[i]) * QualitySettings.lodBias), new Renderer[] { r }));
        }
        for (int i = 1; i < lods.Count; i++) { var a = lods[i]; a.screenRelativeTransitionHeight = Mathf.Min(a.screenRelativeTransitionHeight, lods[i - 1].screenRelativeTransitionHeight - .005f); lods[i] = a; }
        var lg = go.AddComponent<LODGroup>(); lg.SetLODs(lods.ToArray()); lg.localReferencePoint = s.b.center; lg.size = size; return s.b;
    }
    /// <summary>擺一件新道具；solid 會擋人、擋子彈。look 指定款式。</summary>
    public static GameObject Prop(string model, Vector3 p, float yaw, Transform parent, bool solid = true, int look = -1, float scale = 1)
    {
        var l = Looks(model); if (l == null) return null; var go = new GameObject(model) { layer = Art.StaticLayer }; go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); go.transform.localScale = Vector3.one * scale;
        var b = Attach(go, l[(look < 0 ? Hash(p) : look) % l.Count]); if (solid) { var c = go.AddComponent<BoxCollider>(); c.center = b.center; c.size = Vector3.Scale(b.size, new Vector3(.86f, 1, .86f)); }
        return go;
    }
}
