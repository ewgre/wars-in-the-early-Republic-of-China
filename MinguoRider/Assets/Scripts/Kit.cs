using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>高級道具模型（blender/hd 做的）：有掉漆、灰塵、木紋的烘焙材質，遠處自動換成省面數的版本。名稱結尾 _L1 的是遠景用。</summary>
public static partial class Kit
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

    /// <summary>野馬和小馬不上鞍：毛色換了也不變色的地方就是馬具（HorseTack 是那些地方的遮罩），把那些三角形拿掉；眼睛、耳朵、蹄子留著。</summary>
    static Mesh Strip(Mesh m, Matrix4x4 at)
    {
        var mask = Resources.Load<TextAsset>("HD/Kit/HorseTack").bytes; var uv = m.uv; var v = m.vertices; var t = m.triangles; var keep = new List<int>(t.Length); var a = new Vector3(.05f, 1.985f, 1.005f); var b = new Vector3(.066f, 2.135f, 1.045f);
        for (int i = 0; i < t.Length; i += 3)
        {
            var c = (uv[t[i]] + uv[t[i + 1]] + uv[t[i + 2]]) / 3; int k = Mathf.Clamp((int)(c.y * 1024), 0, 1023) * 1024 + Mathf.Clamp((int)(c.x * 1024), 0, 1023); bool tack = (mask[k >> 3] >> (k & 7) & 1) == 1;
            if (tack) { var p = at.MultiplyPoint3x4((v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3); p.x = Mathf.Abs(p.x); if (p.y < .2f || (p - new Vector3(.069f, 1.893f, 1.163f)).magnitude < .034f || p.y > 2 && (p - a - Vector3.Project(p - a, b - a)).magnitude < .04f) tack = false; }
            if (!tack) { keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]); }
        }
        var n = Object.Instantiate(m); n.name = m.name + "Bare"; n.SetTriangles(keep, 0); n.UploadMeshData(true); return n;
    }
    public static void Tack(Transform body, bool on) { if (Fine) { foreach (var r in body.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.name.StartsWith("Tack")) r.gameObject.SetActive(on); return; } foreach (var r in body.GetComponentsInChildren<SkinnedMeshRenderer>(true)) for (int i = 0; i < 3; i++) if (r.name == "Skin" + i) r.sharedMesh = on ? horse[i] : bare[i]; }
    static readonly Mesh[] bare = new Mesh[3]; static Mesh[] horse; static readonly string[] HorseBone = { "Body", "Neck", "HeadH", "Tail", "LegFL", "CannonFL", "LegFR", "CannonFR", "LegHL", "CannonHL", "LegHR", "CannonHR" };
    /// <summary>高級的馬：骨架沿用原本的關節，外皮是一整張會跟著彎的網格；比重存在第二、三組 UV。</summary>
    public static GameObject Horse(string coat, Vector3 pos, float yaw, Transform parent)
    {
        if (Fine) return FineHorse(coat, pos, yaw, parent);
        var w = new GameObject(coat); var old = Object.Instantiate(Resources.Load<GameObject>("Models/" + coat), w.transform); old.name = "Mesh"; var bones = HorseBone.Select(n => Art.Find(old.transform, n)).ToArray(); foreach (var r in old.GetComponentsInChildren<MeshRenderer>()) { Object.DestroyImmediate(r.GetComponent<MeshFilter>()); Object.DestroyImmediate(r); }
        if (horse == null)
        {
            var src = Object.Instantiate(Prefab("Horse"), w.transform); horse = Enumerable.Range(0, 3).Select(i =>
            {
                var f = src.GetComponentsInChildren<MeshFilter>().First(x => x.name == "Skin" + i); var m = Object.Instantiate(f.sharedMesh); m.name = "Horse" + i; var a = new List<Vector2>(); var b = new List<Vector2>(); m.GetUVs(1, a); m.GetUVs(2, b);
                m.boneWeights = a.Select((q, k) => new BoneWeight { boneIndex0 = Mathf.RoundToInt(q.x), weight0 = q.y, boneIndex1 = Mathf.RoundToInt(b[k].x), weight1 = b[k].y }).ToArray(); m.bindposes = bones.Select(t => t.worldToLocalMatrix * f.transform.localToWorldMatrix).ToArray(); m.SetUVs(1, (List<Vector2>)null); m.SetUVs(2, (List<Vector2>)null); bare[i] = Strip(m, f.transform.localToWorldMatrix); m.UploadMeshData(true); return m;
            }).ToArray(); rest = bones.Select(t => t.worldToLocalMatrix).ToArray(); Object.DestroyImmediate(src);
        }
        var mat = coat == "Horse" ? Mat("Horse") : Mat("Horse", coat.Substring(5), "HD/Kit/" + coat + "_A"); var lods = new LOD[3];
        for (int i = 0; i < 3; i++)
        {
            var g = new GameObject("Skin" + i); g.transform.SetParent(w.transform, false); var r = g.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = horse[i]; r.bones = bones; r.rootBone = bones[0]; r.sharedMaterial = mat; r.quality = i == 2 ? SkinQuality.Bone1 : SkinQuality.Bone2; r.updateWhenOffscreen = false;
            var inv = bones[0].worldToLocalMatrix; var bd = new Bounds(inv.MultiplyPoint3x4(new Vector3(0, 1.1f, .2f)), Vector3.zero); for (int k = 0; k < 8; k++) bd.Encapsulate(inv.MultiplyPoint3x4(new Vector3((k & 1) == 0 ? -.7f : .7f, (k & 2) == 0 ? -.1f : 2.6f, (k & 4) == 0 ? -1.5f : 2.1f))); r.localBounds = bd; lods[i] = new LOD(new[] { .28f, .09f, .006f }[i], new Renderer[] { r });
        }
        var lg = w.AddComponent<LODGroup>(); lg.SetLODs(lods); lg.localReferencePoint = new Vector3(0, 1.1f, .2f); lg.size = 2.6f; w.transform.SetParent(parent, false); w.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0)); return w;
    }

    // ---- 更高階的馬（blender/hd2_horse*.py）：檔案只放在電腦上，沒有的時候自動用上面那一匹
    static GameObject finePrefab; static int fineState; static bool Fine { get { if (fineState == 0) { finePrefab = Web.On ? null : Resources.Load<GameObject>("HD2/Horse/HorseX"); fineState = finePrefab ? 1 : 2; } return fineState == 1; } }
    static Mesh[] fine; static Vector3 J(float x, float y, float z) => new Vector3(-x, z, -y);      // Blender 的座標換成 Unity 的
    static readonly (string n, Vector3 at)[] FineBone = FineBones();
    static (string, Vector3)[] FineBones()
    {
        var l = new List<(string, Vector3)> { ("Body", J(0, 0, 1.2f)), ("Loin", J(0, .36f, 1.3f)), ("Neck", J(0, -.52f, 1.27f)), ("Neck2", J(0, -.8f, 1.6f)), ("HeadH", J(0, -1, 1.845f)), ("EarL", J(.04f, -1.1f, 1.94f)), ("EarR", J(-.04f, -1.1f, 1.94f)), ("Tail", J(0, .865f, 1.385f)), ("Tail2", J(0, 1, 1.1f)), ("Tail3", J(0, 1.01f, .8f)) };
        foreach (var id in new[] { "FL", "FR", "HL", "HR" }) { float s = id[1] == 'L' ? 1 : -1; bool f = id[0] == 'F'; l.Add(("Upper" + id, f ? J(.14f * s, -.42f, 1.42f) : J(.13f * s, .5f, 1.32f))); l.Add(("Leg" + id, f ? J(.155f * s, -.44f, .93f) : J(.17f * s, .33f, .96f))); l.Add(("Cannon" + id, f ? J(.139f * s, -.474f, .5f) : J(.14f * s, .67f, .575f))); l.Add(("Hoof" + id, f ? J(.135f * s, -.47f, .165f) : J(.135f * s, .645f, .17f))); }
        return l.ToArray();
    }
    static Material FineMat(string key, string h, string albedo) { if (mats.TryGetValue(key, out var m) && m) return m; m = mats[key] = new Material(Resources.Load<Shader>("Shaders/Uniform")) { name = key, enableInstancing = true, mainTexture = Resources.Load<Texture>(albedo) }; m.SetTexture("_BumpMap", Resources.Load<Texture>(h + "_N")); m.SetTexture("_Pbr", Resources.Load<Texture>(h + "_M")); return m; }
    static GameObject FineHorse(string coat, Vector3 pos, float yaw, Transform parent)
    {
        var w = new GameObject(coat); var bones = FineBone.Select(b => { var t = new GameObject(b.n).transform; t.SetParent(w.transform, false); t.localPosition = b.at; return t; }).ToArray(); string[] part = { "Skin", "Tack" };
        if (fine == null)
        {
            var src = Object.Instantiate(finePrefab, w.transform); var fs = src.GetComponentsInChildren<MeshFilter>(); fine = Enumerable.Range(0, 6).Select(i =>
            {
                var f = fs.First(x => x.name == part[i / 3] + i % 3); var m = Object.Instantiate(f.sharedMesh); m.name = "Horse" + part[i / 3] + i % 3; var u = new List<Vector2>[4]; for (int k = 0; k < 4; k++) m.GetUVs(k + 1, u[k] = new List<Vector2>()); int I(int k, int v) => Mathf.RoundToInt(u[k][v].x);
                m.boneWeights = Enumerable.Range(0, m.vertexCount).Select(v => new BoneWeight { boneIndex0 = I(0, v), weight0 = u[0][v].y, boneIndex1 = I(1, v), weight1 = u[1][v].y, boneIndex2 = I(2, v), weight2 = u[2][v].y, boneIndex3 = I(3, v), weight3 = u[3][v].y }).ToArray();
                m.bindposes = bones.Select(t => t.worldToLocalMatrix * f.transform.localToWorldMatrix).ToArray(); for (int k = 1; k < 5; k++) m.SetUVs(k, (List<Vector2>)null); m.UploadMeshData(true); return m;
            }).ToArray(); Object.DestroyImmediate(src);
        }
        var hide = FineMat("HorseX" + coat, "HD2/Horse/HorseX", "HD2/Horse/HorseX" + coat.Substring(5) + "_A"); hide.SetFloat("_Wash", .5f); if (!coat.EndsWith("Black")) hide.SetColor("_Rest", new Color(.80f, .80f, .80f)); var lods = new LOD[3];
        for (int i = 0; i < 3; i++) lods[i] = new LOD(new[] { .24f, .08f, .006f }[i], Enumerable.Range(0, 2).Select(k =>
        {
            var g = new GameObject(part[k] + i); g.transform.SetParent(w.transform, false); var r = g.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = fine[k * 3 + i]; r.bones = bones; r.rootBone = bones[0]; r.sharedMaterial = k == 0 ? hide : Mat("Horse"); r.quality = i == 0 ? SkinQuality.Bone4 : i == 1 ? SkinQuality.Bone2 : SkinQuality.Bone1; r.updateWhenOffscreen = false; r.localBounds = new Bounds(new Vector3(0, -.1f, .15f), new Vector3(1.6f, 2.9f, 3.8f)); return (Renderer)r;
        }).ToArray());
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
        Share("ArmsRifles", "Rifle", "Type38", "Mosin", "Liao13", "Zhongzheng", "Berthier", "Smle"); Share("ArmsHeavy", "MaximGun", "MaximTurn", "MaximBase", "Type92Gun", "Type92Turn", "Type92Base"); Share("ArmsAutos", "Smg", "Thompson", "Lmg", "Type11", "Shotgun", "Jingal", "Launcher", "Flamer");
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