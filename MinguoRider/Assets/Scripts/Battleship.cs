using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>戰艦：電腦版用大和級、愛荷華級的高階模型，網頁版用簡單模型。砲塔轉向、齊射、水柱、起火和沉沒都在這裡；傷害由 Pacific 算。</summary>
public class Battleship : MonoBehaviour
{
    const float K = 3.2f;      // 模型 1 單位是實際 10 公尺，遊戲裡縮成 84 公尺長
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    public bool big; public float half = 3.6f, len = 14; public Transform foe;
    readonly List<(Transform t, Quaternion rest, Vector3 fwd, bool main)> guns = new List<(Transform, Quaternion, Vector3, bool)>(); readonly List<Vector3> burn = new List<Vector3>(); Light flash; float flashT, smokeT, sinkT = -1, yaw0; int salvo;

    /// <summary>高階模型在不在：網頁版和沒有模型檔的電腦都會用簡單版。</summary>
    public static bool Fine(int side) => !Web.On && Resources.Load<GameObject>("HD2/Ship/" + Name(side));
    static string Name(int side) => side == 1 ? "Iowa" : "Yamato";
    public static GameObject Make(int side)
    {
        string n = Name(side), h = "HD2/Ship/" + n; var root = new GameObject(); var g = Instantiate(Resources.Load<GameObject>(h), root.transform); g.transform.localScale *= K;
        if (!mats.TryGetValue(n, out var m) || !m) { m = mats[n] = new Material(Resources.Load<Shader>("Shaders/Uniform")) { name = n, mainTexture = Resources.Load<Texture>(h + "_A") }; m.SetTexture("_BumpMap", Resources.Load<Texture>(h + "_N")); m.SetTexture("_Pbr", Resources.Load<Texture>(h + "_M")); m.SetColor("_Rest", side == 1 ? new Color(.52f, .56f, .62f) : new Color(.64f, .64f, .62f)); }
        var b = root.AddComponent<Battleship>(); b.big = true; b.half = side == 1 ? 5.3f : 6.2f; b.len = 24; var all = g.GetComponentsInChildren<MeshRenderer>(); foreach (var r in all) r.sharedMaterial = m;
        var far = all.Where(r => r.name.EndsWith("_L1")).ToArray(); foreach (var r in far) { var near = all.First(q => q.name == r.name.Substring(0, r.name.Length - 3)); r.transform.SetParent(near.transform, true); }
        foreach (var r in all) if (r.name.StartsWith("Turret") && !r.name.EndsWith("_L1")) { int i = r.name[6] - '0'; bool aft = i == 3 || i == 5; b.guns.Add((r.transform, r.transform.localRotation, aft ? Vector3.back : Vector3.forward, i <= 3)); }
        var lod = root.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(.20f, all.Except(far).Cast<Renderer>().ToArray()), new LOD(.004f, far) }); lod.RecalculateBounds(); return root;
    }

    Vector3 Dir(Vector3 fwd, float yaw) => Quaternion.AngleAxis(yaw, Vector3.up) * fwd;
    /// <summary>砲塔最多轉 125 度，不會朝自己的艦橋開砲。</summary>
    void Aim(float step)
    {
        if (!foe) return; var to = transform.InverseTransformPoint(foe.position);
        for (int i = 0; i < guns.Count; i++)
        {
            var (t, rest, fwd, _) = guns[i]; var o = transform.InverseTransformPoint(t.position); float want = Mathf.Clamp(Vector3.SignedAngle(fwd, new Vector3(to.x - o.x, 0, to.z - o.z), Vector3.up), -125, 125);
            var q = Quaternion.AngleAxis(want, t.parent.InverseTransformDirection(transform.up)) * rest; t.localRotation = step < 0 ? q : Quaternion.RotateTowards(t.localRotation, q, step);
        }
    }
    void Muzzles(List<(Vector3 p, Vector3 d)> o)
    {
        if (!big) { foreach (int z in new[] { 12, -12 }) o.Add((transform.TransformPoint(8f, 4.4f, z), transform.right)); return; }
        foreach (var (t, rest, fwd, main) in guns) if (main) { var d = transform.TransformDirection(Quaternion.Inverse(transform.rotation) * (t.rotation * Quaternion.Inverse(rest) * fwd)); d.y = 0; d.Normalize(); var side = Vector3.Cross(Vector3.up, d); for (int i = -1; i <= 1; i++) o.Add((t.position + d * (2.4f * K) + Vector3.up * (.42f * K) + side * (i * .295f * K), (d + Vector3.up * .1f).normalized)); }
    }

    /// <summary>齊射：回傳砲彈的起點。火光和煙從砲口出來。</summary>
    public List<Vector3> Salvo()
    {
        var m = new List<(Vector3 p, Vector3 d)>(); Muzzles(m); int n = Web.Pick(4, 3, 2); float k = big ? 1 : .6f; salvo++;
        foreach (var (p, d) in m)
        {
            Plume.Fire(p + d * (1.5f * k), n, 3.2f * k, d * 26 * k, 2, .20f); Plume.Fire(p + d * (4 * k), n, 5.2f * k, d * 20 * k, 4, .34f);
            Plume.Smoke(p + d * (4 * k), new Color(.60f, .57f, .54f, 1), n, 7 * k, d * 20 * k, 3, 3.2f); Plume.Smoke(p + d * (7 * k), new Color(.74f, .73f, .71f, .9f), n, 10 * k, d * 13 * k, 3, 4.6f);
        }
        var c = m[m.Count / 2]; Ripples.Foam(new Vector3(c.p.x, World.Water, c.p.z) + c.d * 5, 3 * k, 1.6f, .5f, 2.2f);      // 砲風壓在海面上
        if (!Web.On) { if (!flash) { flash = new GameObject("Flash").AddComponent<Light>(); flash.transform.SetParent(transform); flash.type = LightType.Point; flash.range = 70; flash.color = new Color(1, .66f, .32f); } flash.transform.position = c.p + c.d * 4 + Vector3.up * 5; flash.intensity = 5; flash.enabled = true; flashT = .16f; }
        return m.Select(x => x.p).ToList();
    }
    /// <summary>這一發會打在靠敵人那一側的哪裡。</summary>
    public Vector3 HitPoint(Vector3 from)
    {
        var s = transform.InverseTransformPoint(from).x > 0 ? 1 : -1; float z = Random.Range(-.6f, .6f) * len; return transform.TransformPoint(new Vector3(s * half * (big ? .75f : 1.02f), big ? Random.Range(3.4f, 6.5f) : 3.2f, z));
    }
    /// <summary>沒打中的砲彈：海面炸起一根水柱。</summary>
    public static void Column(Vector3 p, float k)
    {
        Plume.Column(p, k);
    }
    public void Struck(Vector3 p)
    {
        float k = big ? 1 : .6f; int n = Web.Pick(12, 7, 5); n /= 2; Plume.Fire(p, n, 7 * k, Vector3.up * 5, 9 * k, .55f); Plume.Fire(p + Vector3.up * 2 * k, n, 9 * k, Vector3.up * 7, 6 * k, .85f); Plume.Smoke(p + Vector3.up * 3 * k, new Color(.36f, .345f, .335f, 1), n + 2, 12 * k, Vector3.up * 9, 6 * k, 5); Art.Puff(p, new Color(1, .75f, .35f, 1), n * 2, .22f, 16, .7f);
        burn.Add(transform.InverseTransformPoint(p)); if (burn.Count > 3) burn.RemoveAt(0);
    }
    public void Sink() { if (sinkT >= 0) return; sinkT = 0; foe = null; var o = GetComponent<OceanHull>(); if (o) { var mesh = o.owned; o.owned = null; Destroy(o); if (mesh) Destroy(mesh, 14); } var w = GetComponent<Wake>(); if (w) Destroy(w); name = "沉船"; Struck(transform.position + Vector3.up * 5); }

    void Update()
    {
        float dt = Time.deltaTime; Aim(dt * 9); if (flash && flash.enabled && (flashT -= dt) <= 0) flash.enabled = false; else if (flash && flash.enabled) flash.intensity = 5 * flashT / .16f;
        if (burn.Count > 0 && (smokeT -= dt) <= 0)
        {
            smokeT = Web.Pick(14, 26, 40) * .01f; var p = transform.TransformPoint(burn[Random.Range(0, burn.Count)]); if (p.y > World.Water) { float k = big ? 1 : .6f; Plume.Fire(p, 1, 3.2f * k, Vector3.up * 3, 1.2f, .7f); Plume.Smoke(p + Vector3.up * 2 * k, new Color(.35f, .335f, .325f, 1), 1, 9 * k, new Vector3(1.5f, 7, 1), 1.4f, 6); }
        }
        if (sinkT < 0) return; float a = sinkT; sinkT += dt; float e(float t) => Mathf.SmoothStep(0, 1, t / 13); float g = e(sinkT) - e(a);
        transform.Rotate(new Vector3(-9 * g, 0, 24 * g), Space.Self); transform.position += Vector3.down * ((big ? 21 : 13) * g); if (Random.value < dt * 3) Ripples.Foam(transform.position + transform.forward * Random.Range(-len, len), 3, 1.2f, .8f, 3); if (sinkT > 13) Destroy(gameObject);
    }
    void Start() => Aim(-1);
    public void Face(Transform f) { foe = f; Aim(-1); }
}
