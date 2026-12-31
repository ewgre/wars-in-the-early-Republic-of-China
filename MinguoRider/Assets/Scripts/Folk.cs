using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>高畫質平民（只有電腦版）：借用士兵的骨架與動作，換上長衫、短褂、襖裙和真人的臉。模型在 blender/hd/hd2_folk.py 做好。</summary>
public class Folk : MonoBehaviour
{
    class Look { public Mesh[] lod = new Mesh[3]; public string[] bones; public bool fem; }
    static readonly Dictionary<string, Look> looks = new Dictionary<string, Look>(); static readonly Dictionary<int, Material> mats = new Dictionary<int, Material>();
    public static void Reset() { looks.Clear(); mats.Clear(); }
    static Color C(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);
    // 每種人的樣子、衣服顏色（主色）、下身或外罩、配色
    static readonly Dictionary<string, string[]> Kinds = new Dictionary<string, string[]> { { "CivMan", new[] { "Gent", "Porter", "Clerk", "Farmer", "Porter" } }, { "CivGent", new[] { "Merchant", "Gent", "Elder", "Clerk", "Merchant" } }, { "CivWoman", new[] { "Lady", "Wife", "Student", "Wife", "Villager" } }, { "Farmer", new[] { "Farmer", "Porter", "Farmer", "Elder" } } };
    static readonly Color[] Rich = { C(38, 48, 74), C(58, 62, 66), C(70, 44, 38), C(44, 62, 54), C(86, 82, 74), C(30, 32, 38) }, Plain = { C(74, 84, 98), C(96, 90, 78), C(58, 70, 86), C(110, 100, 84), C(66, 62, 58), C(84, 96, 92) }, Bright = { C(112, 48, 58), C(62, 92, 100), C(126, 110, 92), C(70, 62, 98), C(150, 134, 112), C(52, 84, 74), C(128, 78, 60) }, Dark = { C(34, 34, 38), C(44, 40, 38), C(30, 38, 52), C(56, 50, 44) }, Trim = { C(120, 34, 30), C(58, 34, 24), C(36, 44, 60), C(140, 120, 88) };
    static readonly Color[] Skins = { new Color(1, .95f, .9f), new Color(.94f, .86f, .78f), new Color(.86f, .75f, .65f), new Color(.98f, .91f, .85f) }, Hairs = { C(20, 17, 16), C(28, 23, 20), C(16, 15, 17) };

    public static bool Fits(string model) => Kinds.ContainsKey(model) && Load();
    static bool Load()
    {
        if (looks.Count > 0) return true;
        foreach (var s in new[] { "m", "f" }) { var p = Resources.Load<GameObject>("HD2/Folk/Folk" + s); if (!p) return false; foreach (var r in p.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { var n = r.name.Split('_'); if (!looks.TryGetValue(n[0], out var l)) looks[n[0]] = l = new Look { fem = s == "f" }; l.lod[r.name[r.name.Length - 1] - '0'] = r.sharedMesh; l.bones = r.bones.Select(b => b.name).ToArray(); } }
        return true;
    }
    static Material Mat(string sh, bool fem, int key, System.Action<Material> set)
    {
        key = key * 2 + (fem ? 1 : 0); if (mats.TryGetValue(key, out var m) && m) return m; m = mats[key] = new Material(Resources.Load<Shader>("Shaders/" + sh)); string s = fem ? "f" : "m";
        if (sh == "FolkHead") m.mainTexture = Resources.Load<Texture>("HD2/Folk/Folk" + s + "_H"); else { m.mainTexture = Resources.Load<Texture>("HD/Hero/Hero" + s + "_A"); m.SetTexture("_BumpMap", Resources.Load<Texture>("HD/Hero/Hero" + s + "_N")); }
        set(m); return m;
    }

    LODGroup group; Renderer[] rs; Animation anim; float next;
    public static Folk On(Trooper t, string model)
    {
        var f = t.gameObject.AddComponent<Folk>(); var ks = Kinds[model]; string k = ks[Random.Range(0, ks.Length)]; var l = looks[k]; var bones = t.Bones; int sk = Random.Range(0, Skins.Length), hr = k == "Elder" ? 9 : Random.Range(0, Hairs.Length);
        var top = k == "Merchant" || k == "Gent" || k == "Elder" || k == "Clerk" ? Rich : k == "Farmer" || k == "Porter" || k == "Villager" ? Plain : Bright; int a = Random.Range(0, top.Length), b = Random.Range(0, Dark.Length), c = Random.Range(0, Trim.Length); if (k == "Student") a = Random.value < .5f ? 1 : 4;
        var head = Mat("FolkHead", l.fem, 100000 + sk * 100 + hr, m => { m.SetColor("_Skin", Skins[sk]); m.SetColor("_Hair", hr == 9 ? C(150, 146, 140) : Hairs[hr]); });
        int weave=k=="Student" || k=="Lady" ? 1 : k=="Clerk" || k=="Merchant" || k=="Gent" ? 2 : 0;
        var cloth = Mat("Folk", l.fem, weave*4000+(top == Rich ? 0 : top == Plain ? 1 : 2) * 1000 + a * 100 + b * 10 + c, m => { m.SetFloat("_Weave", weave); m.SetColor("_C1", top[a]); m.SetColor("_C2", Dark[b]); m.SetColor("_C3", Trim[c]); });
        var lods = new LOD[3]; var all = new List<Renderer>();
        for (int i = 0; i < 3; i++)
        {
            var g = new GameObject("Folk" + i); g.transform.SetParent(t.transform, false); var r = g.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = l.lod[i]; r.bones = l.bones.Select(n => bones[n]).ToArray(); r.rootBone = bones["pelvis"]; r.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.4f); r.quality = i == 0 ? SkinQuality.Bone4 : i == 1 ? SkinQuality.Bone2 : SkinQuality.Bone1;
            r.sharedMaterials = l.lod[i].subMeshCount > 1 ? new[] { head, cloth } : new[] { cloth }; if (i == 2) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lods[i] = new LOD(i == 0 ? .30f : i == 1 ? .085f : .006f, new Renderer[] { r }); all.Add(r);
        }
        f.group = t.gameObject.AddComponent<LODGroup>(); f.group.SetLODs(lods);
        if (k == "Porter" || k == "Student" || k == "Merchant" || k == "Clerk") TravelKit.Add(t.Back, Trooper.PackRest, f.group, 2 + (l.fem ? 1 : 0)); f.group.localReferencePoint = Vector3.up * .9f; f.group.size = 1.9f; f.rs = all.ToArray(); f.anim = t.GetComponentInChildren<Animation>();
        t.transform.localScale = Vector3.one * (l.fem ? Random.Range(.95f, 1.01f) : Random.Range(.99f, 1.06f)); f.next = Random.value; return f;
    }
    /// <summary>看不到的人不算動作，省處理器。</summary>
    void Update() { if ((next -= Time.deltaTime) > 0) return; next = .25f; bool see = false; foreach (var r in rs) see |= r.isVisible; if (anim.enabled != see) anim.enabled = see; }
}
