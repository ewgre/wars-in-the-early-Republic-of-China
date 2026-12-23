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