using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>高畫質主角：借用士兵的骨架與動作，換上自己的臉、頭髮、衣服和裝備。零件在 blender/hd/hd_hero_parts.py 做好。</summary>
public class HeroLook : MonoBehaviour
{
    class Kit { public readonly Dictionary<string, (Mesh mesh, string[] bones)> part = new Dictionary<string, (Mesh, string[])>(); }
    static readonly Kit[] kits = new Kit[2]; static Material[] cloth = new Material[2];
    static readonly string[] Morph = { "Wide", "Chin", "Long", "Nose", "Eye" }; static readonly int[] HatOf = { 6, 12, 2 };
    Trooper body; int sex = -1; readonly Dictionary<string, SkinnedMeshRenderer> on = new Dictionary<string, SkinnedMeshRenderer>(); Material skin, hair, eyes, brow, beard; Dictionary<string, Transform> bone; MeshRenderer hat; int[] face = global::Face.Plain(); float[] shape = new float[5]; int[] worn = { -1, -1, -1, -1, -1 }; bool plainHat;

    static Kit Load(int s)
    {
        if (kits[s] != null) return kits[s]; var k = new Kit(); var p = Resources.Load<GameObject>("HD/Hero/Hero" + "mf"[s]); foreach (var r in p.GetComponentsInChildren<SkinnedMeshRenderer>(true)) k.part[r.name] = (r.sharedMesh, r.bones.Select(b => b.name).ToArray());
        var c = cloth[s] = new Material(Resources.Load<Shader>("Shaders/Uniform")) { name = "HeroCloth" + s }; string h = "HD/Hero/Hero" + "mf"[s]; c.mainTexture = Resources.Load<Texture>(h + "_A"); c.SetTexture("_BumpMap", Resources.Load<Texture>(h + "_N")); c.SetTexture("_Pbr", Resources.Load<Texture>(h + "_M")); return kits[s] = k;
    }
    public static HeroLook On(Trooper t)
    {
        var h = t.gameObject.AddComponent<HeroLook>(); h.body = t; var sh = Resources.Load<Shader>("Shaders/Skin"); Material M(string tex, float cut, float hair, float gloss) { var m = new Material(sh); if (tex != null) m.mainTexture = Resources.Load<Texture>("HD/Hero/" + tex); m.SetFloat("_Cut", cut); m.SetFloat("_Hair", hair); m.SetFloat("_Gloss", gloss); return m; }
        h.skin = M(null, 0, 0, .34f); h.eyes = M("Eyes", 0, 0, .82f); h.brow = M("HeroBrow", .10f, 1, .2f); h.hair = M(null, .38f, 1, .42f); h.beard = M(null, 0, 1, .3f); h.bone = t.Bones; return h;
    }

    /// <summary>容貌：0 性別 1 膚色 2 髮型 3 髮色 4 鬍子；shape 是五個臉型滑桿。</summary>
    public void Looks(int[] f, float[] s, Color skinTone, Color hairTone)
    {
        face = (int[])f.Clone(); shape = (float[])s.Clone(); if (sex != f[0]) { foreach (var r in on.Values) if (r) Destroy(r.gameObject); on.Clear(); sex = f[0]; transform.localScale = Vector3.one * (sex == 1 ? .99f : 1.05f); skin.mainTexture = Resources.Load<Texture>("HD/Hero/Skin" + "mf"[sex]); }
        skin.color = skinTone; hair.color = brow.color = beard.color = hairTone; if (f[2] > 0) hair.mainTexture = Resources.Load<Texture>("HD/Hero/Hair" + f[2]); Refresh();
    }
    public void Wear(int[] w, bool usual) { worn = (int[])w.Clone(); plainHat = usual; Refresh(); }

    void Refresh()
    {
        if (sex < 0) return; var cap = worn[0] >= 0 ? Gear.All[worn[0]] : null; int hk = cap != null ? cap.hat >= 0 ? cap.hat : HatOf[worn[0]] : plainHat ? 11 : -1; int top = Gear.Shape(worn[1]), hand = worn[2], foot = worn[3], extra = worn[4]; var want = new List<string> { "Skin", "Eyes", "Brow", "Scarf", "Belt", "Legs" };
        if (face[2] > 0) want.Add((hk >= 0 ? "HairH" : "Hair") + face[2]); if (face[4] > 0) want.Add("Beard" + face[4]); if (top != 3) want.Add("Coat"); if (foot != 11) want.Add("Wraps"); if (foot < 0) want.Add("Shoes"); foreach (int k in new[] { top, hand, foot, extra }) if (k >= 0) want.Add("G" + k);
        foreach (var r in on) if (!want.Contains(r.Key)) r.Value.gameObject.SetActive(false);
        foreach (var n in want) { var r = Part(n); r.gameObject.SetActive(true); Bend(r); }
        if (top >= 0) on["G" + top].sharedMaterial = Dye(sex, Gear.All[worn[1]].tint);
        if (hk < 0) { if (hat) hat.gameObject.SetActive(false); return; }
        if (!hat) { var g = new GameObject("Hat"); g.layer = gameObject.layer; g.transform.SetParent(bone["head"], false); g.AddComponent<MeshFilter>(); hat = g.AddComponent<MeshRenderer>(); }
        hat.gameObject.SetActive(true); hat.GetComponent<MeshFilter>().sharedMesh = Trooper.HatMesh(hk); hat.sharedMaterial = (cap?.from != null ? Uniform.Mats((int)cap.from[0], cap.from[0]) : Uniform.Mats(hk == 2 ? 16 : 0, Fac.Player)).hat;
    }

    static readonly Dictionary<(int, Color), Material> dyed = new Dictionary<(int, Color), Material>();
    static Material Dye(int s, Color c) { if (c == Color.white) return cloth[s]; if (!dyed.TryGetValue((s, c), out var m) || !m) { m = dyed[(s, c)] = new Material(cloth[s]); m.SetColor("_Rest", c); } return m; }
    SkinnedMeshRenderer Part(string n)
    {
        if (on.TryGetValue(n, out var r) && r) return r; var (m, b) = Load(sex).part[n]; var g = new GameObject(n); g.layer = gameObject.layer; g.transform.SetParent(transform, false); r = g.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = m; r.bones = b.Select(x => bone[x]).ToArray(); r.rootBone = bone["pelvis"]; r.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.6f); r.quality = SkinQuality.Bone4;
        r.sharedMaterial = n == "Skin" ? skin : n == "Eyes" ? eyes : n == "Brow" ? brow : n.StartsWith("Hair") ? hair : n.StartsWith("Beard") ? beard : cloth[sex]; return on[n] = r;
    }
    void Bend(SkinnedMeshRenderer r)
    {
        var m = r.sharedMesh; if (m.blendShapeCount == 0) return;
        for (int i = 0; i < 5; i++) { int p = Index(m, Morph[i] + "P"), q = Index(m, Morph[i] + "M"); if (p >= 0) r.SetBlendShapeWeight(p, Mathf.Max(0, shape[i]) * 100); if (q >= 0) r.SetBlendShapeWeight(q, Mathf.Max(0, -shape[i]) * 100); }
    }
    static int Index(Mesh m, string n) { for (int i = 0; i < m.blendShapeCount; i++) if (m.GetBlendShapeName(i).EndsWith(n)) return i; return -1; }
    /// <summary>測試用：現在看得到哪些零件。</summary>
    public string[] Shown => on.Where(x => x.Value && x.Value.gameObject.activeSelf).Select(x => x.Key).ToArray();
    void OnDestroy() { foreach (var m in new[] { skin, hair, eyes, brow, beard }) if (m) Destroy(m); }
}