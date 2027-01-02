using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>高畫質主角：借用士兵的骨架與動作，換上自己的臉、頭髮、衣服和裝備。零件在 blender/hd/hd_hero_parts.py 做好。</summary>
public class HeroLook : MonoBehaviour
{
    class Kit { public readonly Dictionary<string, (Mesh mesh, string[] bones)> part = new Dictionary<string, (Mesh, string[])>(); }
    static readonly Kit[] kits = new Kit[2], extra = new Kit[2]; static readonly Material[] cloth = new Material[2], fancy = new Material[2];
    static readonly string[] Morph = { "Wide", "Chin", "Long", "Nose", "Eye" }; static readonly int[] HatOf = { 6, 12, 2 };
    Trooper body; int sex = -1; readonly Dictionary<string, SkinnedMeshRenderer> on = new Dictionary<string, SkinnedMeshRenderer>(); Material skin, hair, eyes, brow, beard; Dictionary<string, Transform> bone; MeshRenderer hat; int[] face = global::Face.Plain(); float[] shape = new float[5]; int[] worn = { -1, -1, -1, -1, -1 }; bool plainHat;

    static Kit Load(int s) => Load(s, kits, cloth, "HD/Hero/Hero");
    static Kit Load(int s, Kit[] kits, Material[] cloth, string from)
    {
        if (kits[s] != null) return kits[s]; var k = new Kit(); var p = Resources.Load<GameObject>(from + "mf"[s]); foreach (var r in p.GetComponentsInChildren<SkinnedMeshRenderer>(true)) k.part[r.name] = (r.sharedMesh, r.bones.Select(b => b.name).ToArray());
        var c = cloth[s] = new Material(Resources.Load<Shader>("Shaders/Uniform")) { name = "HeroCloth" + s }; string h = from + "mf"[s]; c.mainTexture = Resources.Load<Texture>(h + "_A"); c.SetTexture("_BumpMap", Resources.Load<Texture>(h + "_N")); c.SetTexture("_Pbr", Resources.Load<Texture>(h + "_M")); return kits[s] = k;
    }
    static readonly (int hat, int cloth, Fac band)[] FineHat = { (0, 0, Fac.Player), (0, 3, Fac.Red), (3, 14, Fac.Zhi), (6, 0, Fac.Player), (1, 14, Fac.Ma) };
    bool npc, only; Color coat = Color.white; float tall = 1; LODGroup group;      // npc：別人用的；only：只要頭，身體穿軍服
    public static HeroLook On(Trooper t, bool head) { var h = On(t); h.npc = true; h.only = head; return h; }
    public void Looks(Persona p) { coat = p.coat; tall = p.tall; Looks(p.face, p.shape, global::Face.SkinTone(p.face[1]), global::Face.HairTone(p.face[3])); }
    public Renderer[] Parts => on.Values.Where(r => r && r.gameObject.activeSelf).Cast<Renderer>().Concat(hat && hat.gameObject.activeSelf ? new Renderer[] { hat } : new Renderer[0]).ToArray();
    public static HeroLook On(Trooper t)
    {
        var h = t.gameObject.AddComponent<HeroLook>(); h.body = t; var sh = Resources.Load<Shader>("Shaders/Skin"); Material M(string tex, float cut, float hair, float gloss) { var m = new Material(sh); if (tex != null) m.mainTexture = Resources.Load<Texture>("HD/Hero/" + tex); m.SetFloat("_Cut", cut); m.SetFloat("_Hair", hair); m.SetFloat("_Gloss", gloss); return m; }
        h.skin = M(null, 0, 0, .34f); h.eyes = M("Eyes", 0, 0, .82f); h.brow = M("HeroBrow", .10f, 1, .2f); h.hair = M(null, .38f, 1, .42f); h.beard = M(null, 0, 1, .3f); h.bone = t.Bones; return h;
    }

    /// <summary>容貌：0 性別 1 膚色 2 髮型 3 髮色 4 鬍子；shape 是五個臉型滑桿。</summary>
    public void Looks(int[] f, float[] s, Color skinTone, Color hairTone)
    {
        face = (int[])f.Clone(); shape = (float[])s.Clone(); if (sex != f[0]) { foreach (var r in on.Values) if (r) Destroy(r.gameObject); on.Clear(); sex = f[0]; transform.localScale = Vector3.one * (sex == 1 ? .99f : 1.05f) * tall; skin.mainTexture = Resources.Load<Texture>("HD/Hero/Skin" + "mf"[sex]); }
        skin.color = skinTone; hair.color = brow.color = beard.color = hairTone; if (f[2] > 0) hair.mainTexture = Resources.Load<Texture>("HD/Hero/Hair" + f[2]); Refresh();
    }
    public void Wear(int[] w, bool usual) { worn = (int[])w.Clone(); plainHat = usual; Refresh(); }

    void Refresh()
    {
        if (sex < 0) return; var cap = worn[0] >= 0 ? Gear.All[worn[0]] : null; int hk = cap != null ? cap.hat >= 0 ? cap.hat : HatOf[worn[0]] : plainHat ? 11 : -1; bool gi = worn[1] >= 0 && Gear.All[worn[1]].fatigue; int top = gi ? -1 : Gear.Shape(worn[1]), hand = worn[2], foot = worn[3], extra = worn[4]; var want = new List<string> { "Skin", "Eyes", "Brow", "Scarf", "Belt", "Legs" }; if (npc || hk == 5) want.Remove("Scarf");      // 日式帽的布簾會跟圍巾打架
        if (only) { want = new List<string> { "Skin", "Eyes", "Brow" }; hk = 0; }
        if (face[2] > 0) want.Add("Hair" + face[2]); if (face[4] > 0) want.Add("Beard" + face[4]); if (!only && top != 3) want.Add("Coat"); if (!only && foot != 11) want.Add("Wraps"); if (!only && foot < 0) want.Add("Shoes"); if (!only) foreach (int k in new[] { top, hand, foot, extra }) if (k >= 0) want.Add("G" + k);
        // 付費外觀：整套換掉衣服和帽子；沒戴帽子的人照樣不戴
        int fine = npc || only ? 0 : Skins.At(Skins.Cloth); bool over = fine > 0; if (over) { want.RemoveAll(n => n == "Scarf" || n == "Belt" || n == "Legs" || n == "Coat" || n == "Wraps" || n == "Shoes" || n[0] == 'G'); want.Add("K" + fine); want.Add("K" + fine + "L"); if (hk >= 0) { hk = FineHat[fine].hat; cap = null; } top = -1; }
        bool xmas = !npc && !only && Skins.At(Skins.Hat) > 0; if (xmas) { hk = Trooper.Santa; cap = null; }
        foreach (var r in on) if (!want.Contains(r.Key)) r.Value.gameObject.SetActive(false);
        foreach (var n in want) { var r = Part(n); r.gameObject.SetActive(true); Bend(r); }
        if (top >= 0) on["G" + top].sharedMaterial = Dye(sex, Gear.All[worn[1]].tint);
        if (!npc) foreach (var n in new[] { "Coat", "Legs", "Wraps" }) if (on.TryGetValue(n, out var gr) && gr) gr.sharedMaterial = gi ? Dye(sex, n == "Wraps" ? new Color(4.1f, 3.1f, 1.75f) : new Color(2.75f, 2.35f, 1.2f), true) : cloth[sex];
        var dye = npc || over || gi ? null : Skins.Now(Skins.Cloth); if (dye != null) foreach (var n in new[] { "Coat", "Legs" }) if (on.TryGetValue(n, out var dr) && dr) dr.sharedMaterial = Dye(sex, dye.tint, true);
        if (npc && on.TryGetValue("Coat", out var cr) && cr) cr.sharedMaterial = Dye(sex, coat, true); if (only) { var r = on["Skin"]; r.sharedMesh = Trooper.HeadOnly(Load(sex).part["Skin"].mesh, r.bones); Bend(r); return; }
        if (hk < 0) { if (hat) hat.gameObject.SetActive(false); Tuck(null, Vector3.zero); Far(); return; }
        if (!hat) { var g = new GameObject("Hat"); g.layer = gameObject.layer; g.transform.SetParent(bone["head"], false); g.AddComponent<MeshFilter>(); hat = g.AddComponent<MeshRenderer>(); }
        hat.gameObject.SetActive(true); hat.GetComponent<MeshFilter>().sharedMesh = Trooper.HatMesh(hk); hat.sharedMaterial = xmas ? Santa() : over ? Uniform.HatMat(FineHat[fine].cloth, FineHat[fine].band) : hk == Gear.SteelHat ? Art.Static : (cap?.from != null ? Uniform.HatMat((int)cap.from[0], cap.from[0]) : Uniform.HatMat(hk == 2 ? 16 : 0, Fac.Player)); Tuck(Trooper.HatMesh(hk), Vector3.zero); Far();
    }
    static readonly Dictionary<(Mesh, Mesh, Vector3), Mesh> tucked = new Dictionary<(Mesh, Mesh, Vector3), Mesh>();
    /// <summary>戴上帽子時，把頭髮和頭皮收進帽子裡；null 是脫帽，還原原本的形狀。</summary>
    public void Tuck(Mesh cap, Vector3 shift)
    {
        foreach (var x in on)
        {
            var r = x.Value; string n = x.Key; if (!r || !r.gameObject.activeSelf || n != "Skin" && !n.StartsWith("Hair")) continue; var src = Load(sex).part[n].mesh; if (only && n == "Skin") src = Trooper.HeadOnly(src, r.bones);
            if (!cap) { if (r.sharedMesh != src) { r.sharedMesh = src; Bend(r); } continue; }
            if (!tucked.TryGetValue((src, cap, shift), out var m) || !m) m = tucked[(src, cap, shift)] = Press(src, cap, shift, n == "Skin" ? .005f : .012f); if (r.sharedMesh != m) { r.sharedMesh = m; Bend(r); }
        }
    }
    /// <summary>從頭的中心往每個頂點看，比帽子內側還外面的就縮到內側。</summary>
    Mesh Press(Mesh src, Mesh cap, Vector3 shift, float gap)
    {
        var skull = Load(sex).part["Skin"]; var bind = skull.mesh.bindposes[System.Array.IndexOf(skull.bones, "head")]; var back = bind.inverse; float u = transform.lossyScale.x / bone["head"].lossyScale.x; var mid = Quaternion.Inverse(Trooper.HeadUp) * Vector3.up * .10f * u;
        var g = new GameObject("Press") { layer = 31 }; g.transform.position = new Vector3(0, -5000, 0); var shell = Instantiate(cap); var t = shell.triangles; shell.subMeshCount = 1; shell.triangles = t.Concat(t.Reverse()).ToArray(); var col = g.AddComponent<MeshCollider>(); col.sharedMesh = shell; Physics.SyncTransforms();
        var m = Instantiate(src); m.name = src.name + "_Tuck"; var v = m.vertices; var o = g.transform.position; const float K = 10;      // 放大十倍量，小網格才準
        g.transform.localScale = Vector3.one * (K / u); Physics.SyncTransforms(); for (int i = 0; i < v.Length; i++) { var p = bind.MultiplyPoint3x4(v[i]) - mid; float d = p.magnitude / u; if (d < .03f || d > .30f) continue; var dir = p.normalized; float lim = 9; var s1 = Vector3.Cross(dir, Mathf.Abs(dir.y) < .9f ? Vector3.up : Vector3.right).normalized * .09f; var s2 = Vector3.Cross(dir, s1); for (int k = 0; k < 9; k++) { var q = k == 0 ? dir : dir + s1 * Mathf.Cos(k * .785f) + s2 * Mathf.Sin(k * .785f); if (col.Raycast(new Ray(o + (mid - shift) * (K / u), q.normalized), out var h, .32f * K)) lim = Mathf.Min(lim, h.distance / K); } if (lim > 1) continue; lim -= gap;      // 連旁邊一圈一起看，帽子的接縫和邊緣才不會漏
            if (d > lim) v[i] = back.MultiplyPoint3x4(mid + dir * lim * u); }
        m.vertices = v; col.sharedMesh = null; DestroyImmediate(g); Destroy(shell); return m;
    }
    /// <summary>別人：太遠就不畫。</summary>
    void Far() { if (!npc) return; if (!group) { group = gameObject.AddComponent<LODGroup>(); group.localReferencePoint = Vector3.up * .9f; group.size = 1.9f; } group.SetLODs(new[] { new LOD(.012f, Parts) }); }

    static Material santa; static Material Santa() { if (santa) return santa; santa = new Material(Resources.Load<Shader>("Shaders/Uniform")) { name = "Santa", mainTexture = Resources.Load<Texture>("HD/Hero/Santa_A") }; santa.SetTexture("_BumpMap", Resources.Load<Texture>("HD/Hero/Santa_N")); santa.SetTexture("_Pbr", Resources.Load<Texture>("HD/Hero/Santa_M")); return santa; }
    static readonly Dictionary<(int, Color, bool), Material> dyed = new Dictionary<(int, Color, bool), Material>();
    static Material Dye(int s, Color c, bool full = false) { if (c == Color.white) return cloth[s]; if (!dyed.TryGetValue((s, c, full), out var m) || !m) { m = dyed[(s, c, full)] = new Material(cloth[s]); m.SetColor("_Rest", c); m.SetFloat("_Dye", full ? 1 : 0); } return m; }
    SkinnedMeshRenderer Part(string n)
    {
        if (on.TryGetValue(n, out var r) && r) return r; bool over = n[0] == 'K'; var (m, b) = (over ? Load(sex, extra, fancy, "HD/Hero/Skins") : Load(sex)).part[n]; var g = new GameObject(n); g.layer = gameObject.layer; g.transform.SetParent(transform, false); r = g.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = m; r.bones = b.Select(x => bone[x]).ToArray(); r.rootBone = bone["pelvis"]; r.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.6f); r.quality = SkinQuality.Bone4;
        r.sharedMaterial = n == "Skin" ? skin : n == "Eyes" ? eyes : n == "Brow" ? brow : n.StartsWith("Hair") ? hair : n.StartsWith("Beard") ? beard : over ? fancy[sex] : cloth[sex]; return on[n] = r;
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