using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>高級道具模型（blender/hd 做的）：有掉漆、灰塵、木紋的烘焙材質，遠處自動換成省面數的版本。名稱結尾 _L1 的是遠景用。</summary>
public static class Kit
{
    static readonly Dictionary<string, GameObject> prefab = new Dictionary<string, GameObject>(); static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    /// <summary>哪個模型用哪一組貼圖；沒列出來的就是同名。</summary>
    static readonly Dictionary<string, string> set = new Dictionary<string, string>();
    public static void Share(string tex, params string[] models) { foreach (var m in models) set[m] = tex; }
    public static bool Has(string model) => Prefab(model);
    static GameObject Prefab(string m) { if (!prefab.TryGetValue(m, out var p)) prefab[m] = p = Resources.Load<GameObject>("HD/Kit/" + m); return p; }

    /// <summary>key 不同就是另一份材質（例如不同顏色的車）。</summary>
    public static Material Mat(string tex, string key = "", string albedo = null)
    {
        if (mats.TryGetValue(tex + key, out var m) && m) return m; string h = "HD/Kit/" + tex; Texture T(string p) => Resources.Load<Texture>(p); m = mats[tex + key] = new Material(Resources.Load<Shader>("Shaders/Uniform")) { name = tex + key, enableInstancing = true };
        m.mainTexture = T(albedo ?? h + "_A"); m.SetTexture("_BumpMap", T(h + "_N")); m.SetTexture("_Pbr", T(h + "_M")); var c = T(h + "_C"); if (c) m.SetTexture("_Mask", c); return m;
    }

    public static GameObject Spawn(string model, Transform parent)
    {
        var g = Object.Instantiate(Prefab(model), parent); g.name = "Mesh"; var m = Mat(set.TryGetValue(model, out var s) ? s : model); var all = g.GetComponentsInChildren<MeshRenderer>(); foreach (var r in all) r.sharedMaterial = m;
        var far = all.Where(r => r.name.EndsWith("_L1")).ToArray(); if (far.Length == 0) return g;
        foreach (var r in far) { var near = all.FirstOrDefault(q => q.name == r.name.Substring(0, r.name.Length - 3)); if (near) r.transform.SetParent(near.transform, true); }
        var lod = g.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(.16f, all.Except(far).Cast<Renderer>().ToArray()), new LOD(.006f, far) }); lod.RecalculateBounds(); return g;
    }

    static Mesh[] horse; static readonly string[] HorseBone = { "Body", "Neck", "HeadH", "Tail", "LegFL", "CannonFL", "LegFR", "CannonFR", "LegHL", "CannonHL", "LegHR", "CannonHR" };
    /// <summary>高級的馬：骨架沿用原本的關節，外皮是一整張會跟著彎的網格；比重存在第二、三組 UV。</summary>
    public static GameObject Horse(string coat, Vector3 pos, float yaw, Transform parent)
    {
        var w = new GameObject(coat); var old = Object.Instantiate(Resources.Load<GameObject>("Models/" + coat), w.transform); old.name = "Mesh"; var bones = HorseBone.Select(n => Art.Find(old.transform, n)).ToArray(); foreach (var r in old.GetComponentsInChildren<MeshRenderer>()) { Object.DestroyImmediate(r.GetComponent<MeshFilter>()); Object.DestroyImmediate(r); }
        if (horse == null)
        {
            var src = Object.Instantiate(Prefab("Horse"), w.transform); horse = Enumerable.Range(0, 3).Select(i =>
            {
                var f = src.GetComponentsInChildren<MeshFilter>().First(x => x.name == "Skin" + i); var m = Object.Instantiate(f.sharedMesh); m.name = "Horse" + i; var a = new List<Vector2>(); var b = new List<Vector2>(); m.GetUVs(1, a); m.GetUVs(2, b);
                m.boneWeights = a.Select((q, k) => new BoneWeight { boneIndex0 = Mathf.RoundToInt(q.x), weight0 = q.y, boneIndex1 = Mathf.RoundToInt(b[k].x), weight1 = b[k].y }).ToArray(); m.bindposes = bones.Select(t => t.worldToLocalMatrix * f.transform.localToWorldMatrix).ToArray(); m.SetUVs(1, (List<Vector2>)null); m.SetUVs(2, (List<Vector2>)null); m.UploadMeshData(true); return m;
            }).ToArray(); Object.DestroyImmediate(src);
        }
        var mat = coat == "Horse" ? Mat("Horse") : Mat("Horse", coat.Substring(5), "HD/Kit/" + coat + "_A"); var lods = new LOD[3];
        for (int i = 0; i < 3; i++)
        {
            var g = new GameObject("Skin" + i); g.transform.SetParent(w.transform, false); var r = g.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = horse[i]; r.bones = bones; r.rootBone = bones[0]; r.sharedMaterial = mat; r.quality = i == 2 ? SkinQuality.Bone1 : SkinQuality.Bone2; r.updateWhenOffscreen = false;
            var inv = bones[0].worldToLocalMatrix; var bd = new Bounds(inv.MultiplyPoint3x4(new Vector3(0, 1.1f, .2f)), Vector3.zero); for (int k = 0; k < 8; k++) bd.Encapsulate(inv.MultiplyPoint3x4(new Vector3((k & 1) == 0 ? -.7f : .7f, (k & 2) == 0 ? -.1f : 2.6f, (k & 4) == 0 ? -1.5f : 2.1f))); r.localBounds = bd; lods[i] = new LOD(new[] { .28f, .09f, .006f }[i], new Renderer[] { r });
        }
        var lg = w.AddComponent<LODGroup>(); lg.SetLODs(lods); lg.localReferencePoint = new Vector3(0, 1.1f, .2f); lg.size = 2.6f; w.transform.SetParent(parent, false); w.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0)); return w;
    }

    static readonly Dictionary<(Material, Color), Material> shades = new Dictionary<(Material, Color), Material>();
    /// <summary>整個模型疊一層顏色（精良、傳奇、燒毀）。</summary>
    public static Material Shade(Material m, Color c)
    {
        if (m.name.EndsWith("*")) return m; if (!shades.TryGetValue((m, c), out var s) || !s) { s = shades[(m, c)] = new Material(m) { name = m.name + "*" }; s.SetColor("_Rest", m.GetColor("_Rest") * c); s.SetColor("_Cloth", m.GetColor("_Cloth") * c); } return s;
    }
    static Kit()
    {
        Share("ArmsRifles", "Rifle", "Type38", "Mosin", "Liao13", "Zhongzheng", "Berthier", "Smle"); Share("ArmsAutos", "Smg", "Thompson", "Lmg", "Type11", "Shotgun", "Jingal", "Launcher", "Flamer");
        Share("ArmsSmall", "Pistol", "Revolver", "Nambu", "Browning", "Grenade", "AtGrenade", "Satchel", "FuelTank"); Share("ArmsBlades", "Dadao", "Miaodao", "Katana", "Sabre", "Spear", "Guandao", "Staff", "Axe"); Share("Works", "AtGun", "Spikes", "AtMine", "MineMound");
    }

    public static void Paint(GameObject go, string tex, int k, Color c) { var m = Mat(tex, "#" + k); m.SetColor("_Cloth", c); foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = m; }
}

public partial class Vehicle
{
    MeshFilter[] tracks; static Mesh[] trackMesh; static float trackStep; float trackAt, trackTurn;
    /// <summary>履帶有四格動畫：左右兩條，走多遠就換到哪一格。</summary>
    void Tracks()
    {
        var t = Art.Find(body, "Track0"); if (!t) return; var all = body.GetComponentsInChildren<MeshFilter>().Where(f => f.name.StartsWith("Track") && !f.name.EndsWith("_L1")).OrderBy(f => f.name).ToArray(); trackMesh = all.Select(f => f.sharedMesh).ToArray(); trackStep = .1124f / trackMesh.Length; tracks = new[] { all[0], all[1] };
        for (int i = 0; i < 2; i++) { tracks[i].sharedMesh = trackMesh[0]; tracks[i].transform.position = t.parent.position + transform.right * (i == 0 ? -1.05f : 1.05f); }
        foreach (var f in all.Skip(2)) Destroy(f.gameObject); var g = body.GetComponentInChildren<LODGroup>(); var l = g.GetLODs(); l[0].renderers = l[0].renderers.Where(r => r && !all.Skip(2).Any(f => f.gameObject == r.gameObject)).ToArray(); g.SetLODs(l);
    }
    void TrackTick(float dt)
    {
        if (tracks == null || wreck) return; float yawV = rb.angularVelocity.y * 1.05f, v = Speed; trackAt += (v + yawV) * dt; trackTurn += (v - yawV) * dt;
        for (int i = 0; i < 2; i++) { int k = Mathf.FloorToInt((i == 0 ? trackAt : trackTurn) / trackStep) % trackMesh.Length; var m = trackMesh[(k + trackMesh.Length) % trackMesh.Length]; if (tracks[i].sharedMesh != m) tracks[i].sharedMesh = m; }
    }
}