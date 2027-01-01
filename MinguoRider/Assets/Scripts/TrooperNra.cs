using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>國民政府軍的寫實外觀（只有電腦版、素材在本機時才有）。骨架、動作、步槍和雙手沿用原本的士兵，身體換成新模型。</summary>
public partial class Trooper
{
    static GameObject nraPrefab; static int nraState; static readonly Material[] nraMats = new Material[3]; static readonly Dictionary<Mesh, Mesh> gripOnly = new Dictionary<Mesh, Mesh>();
    public static bool PlainNra;      // 測試用：關掉新外觀，比較效能
    SkinnedMeshRenderer[] real; Mesh[] plainFull; public bool Real { get; private set; }
    static bool NraReady { get { if (nraState == 0) { nraPrefab = Uniform.Fine ? Resources.Load<GameObject>("HD2/Soldier/Nra") : null; nraState = nraPrefab ? 1 : 2; } return nraState == 1; } }

    static Material NraMat(int face)
    {
        int k = face / 3; if (nraMats[k]) return nraMats[k]; Texture T(string n) => Resources.Load<Texture>("HD2/Soldier/" + n);
        var m = new Material(Resources.Load<Shader>("Shaders/UniformFine")) { name = "Nra" + k, mainTexture = T("Nra_A"), enableInstancing = true }; m.SetTexture("_BumpMap", T("Nra_N")); m.SetTexture("_Pbr", T("Nra_M")); m.SetTexture("_Mask", Texture2D.blackTexture);
        m.SetTexture("_Weave", T("Weave_N")); m.SetTexture("_Pore", T("Pore_N")); m.SetTexture("_Detail", T("Detail_C")); m.SetFloat("_WeaveK", 34); float w = .92f + k * .06f; m.SetColor("_Rest", new Color(w, w, w * (1.02f - k * .03f))); m.SetColor("_Dust", new Color(.36f, .29f, .20f, .10f + k * .14f)); return nraMats[k] = m;
    }

    /// <summary>還屬於國民政府軍才穿；被收編、當上首領或改穿太平洋軍服就換回原本的。</summary>
    void Realistic(Fac side)
    {
        bool want = Kind == (int)Fac.Nra && side == Fac.Nra && !PacificKit && !Beheaded && !PlainNra && NraReady; if (want == Real) return; Real = want;
        if (real == null)
        {
            var b = Bones; real = nraPrefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderBy(r => r.name).Select(s =>
            {
                var g = new GameObject(s.name); g.layer = gameObject.layer; g.transform.SetParent(skin[0].transform.parent, false); var r = g.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = s.sharedMesh; r.bones = s.bones.Select(x => b[x.name]).ToArray(); r.rootBone = b["pelvis"]; r.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.4f);
                r.quality = s.name.EndsWith("2") ? SkinQuality.Bone1 : s.name.EndsWith("1") ? SkinQuality.Bone2 : SkinQuality.Auto; r.sharedMaterial = NraMat(face); return r;
            }).ToArray(); plainFull = (Mesh[])full.Clone();
        }
        for (int i = 0; i < skin.Length; i++)
        {
            if (skin[i].name.StartsWith("Brow")) { skin[i].gameObject.SetActive(!want); continue; }
            bool armed = skin[i].sharedMesh == full[i]; full[i] = want ? Grip(plainFull[i], skin[i].bones) : plainFull[i]; skin[i].sharedMesh = armed ? full[i] : Without(full[i], System.Array.FindIndex(skin[i].bones, x => x.name == "weapon"));
        }
        foreach (var r in real) r.gameObject.SetActive(want); hatR.gameObject.SetActive(!want); farR.gameObject.SetActive(!want); badgeR.gameObject.SetActive(!want); foreach (var f in GetComponentsInChildren<MeshFilter>(true)) if (f.name == "TravelKit") f.gameObject.SetActive(!want);
        var lg = GetComponent<LODGroup>(); var lods = lg.GetLODs(); for (int i = 0; i < lods.Length && i < real.Length; i++) lods[i].renderers = lods[i].renderers.Where(r => r && !real.Contains(r)).Concat(want ? new Renderer[] { real[i] } : new Renderer[0]).ToArray(); lg.SetLODs(lods);
    }
    /// <summary>原本的士兵只留步槍和雙手。</summary>
    static Mesh Grip(Mesh m, Transform[] b)
    {
        if (gripOnly.TryGetValue(m, out var x) && x) return x; var keep = new[] { "weapon", "hand", "index", "middle", "ring", "pinky", "thumb" };
        return gripOnly[m] = Cut(m, new HashSet<int>(Enumerable.Range(0, b.Length).Where(i => keep.Any(k => b[i].name.StartsWith(k)))), true);
    }
    public int RealTris(int lod) => real == null ? 0 : real[lod].sharedMesh.triangles.Length / 3;
}
