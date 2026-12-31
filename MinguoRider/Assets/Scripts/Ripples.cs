using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>水面的船尾流和漣漪：船、涉水的人馬和車、落水的砲彈留下一圈圈會擴大的波，合成一張跟著鏡頭走的俯視圖給水面讀。</summary>
[RequireComponent(typeof(Camera))]
public class Ripples : MonoBehaviour
{
    struct Drop { public Vector2 p, go; public float born, life, r, grow, len, high, foam, seed; }
    static readonly List<Drop> all = new List<Drop>(); static int Max => Web.Phone ? 110 : 420; const float Size = 128;
    /// <summary>目前水面上有幾個波；測試用。</summary>
    public static int Count => all.Count; public static float Rain;
    Camera cam; RenderTexture map; Material mat; Mesh mesh; CommandBuffer cmd; float scan; int beat; bool blank; Vector2 org;
    readonly List<Vector3> v = new List<Vector3>(); readonly List<Color> c = new List<Color>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<Vector4> k = new List<Vector4>(); readonly List<int> t = new List<int>();

    /// <summary>一圈波：起始半徑、每秒擴大、波長、高度、壽命、波前的白沫。</summary>
    public static void Ring(Vector3 p, float r, float grow, float len, float high, float life, float foam = 0) => Add(new Drop { p = new Vector2(p.x, p.z), r = r, grow = grow, len = len, high = high, life = life, foam = foam });
    /// <summary>一團白沫：半徑、每秒擴大、濃度、壽命、漂移。</summary>
    public static void Foam(Vector3 p, float r, float grow, float foam, float life, Vector3 go = default) => Add(new Drop { p = new Vector2(p.x, p.z), go = new Vector2(go.x, go.z), r = r, grow = grow, foam = foam, life = life });
    static void Add(Drop d) { if (all.Count >= Max) all.RemoveAt(0); d.born = Time.time; d.seed = Random.value; all.Add(d); }
    /// <summary>砲彈落水。</summary>
    public static void Splash(Vector3 p, float r) { if (p.y > World.Water + 2.5f || World.H(p.x, p.z) > World.Water - .15f) return; Ring(p, r * .3f, 4.5f, 1.6f, .30f, 3.5f, .5f); Ring(p, r * .1f, 3.2f, 1.2f, .22f, 4, .2f); Foam(p, r * .7f, .7f, .9f, 4.5f); }

    void Awake()
    {
        all.Clear(); cam = GetComponent<Camera>(); int n = Web.Phone ? 256 : Web.On ? 512 : 1024; var sh = Resources.Load<Shader>("Shaders/Ripple"); if (!sh || !sh.isSupported) { enabled = false; return; }
        map = new RenderTexture(n, n, 0, Web.On ? RenderTextureFormat.ARGB32 : RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Ripples" }; map.Create(); mat = new Material(sh); mesh = new Mesh(); mesh.MarkDynamic(); cmd = new CommandBuffer { name = "Ripples" }; Shader.SetGlobalTexture("_WakeTex", map);
    }
    void OnDestroy() { Shader.SetGlobalVector("_WakeAt", Vector4.zero); if (map) map.Release(); cmd?.Release(); if (mesh) Destroy(mesh); if (mat) Destroy(mat); }

    /// <summary>站在水裡：腳在水面下、頭還在水面上。</summary>
    static bool In(Vector3 p) => p.y < World.Water - .05f && p.y > World.Water - 2.2f;
    void Wade(Transform a, float wide, int id)
    {
        var p = a.position; if (!In(p) || (p - cam.transform.position).sqrMagnitude > 50 * 50) return; if (!last.TryGetValue(id, out var o)) o = p; last[id] = p; float s = new Vector2(p.x - o.x, p.z - o.z).magnitude / .12f; if (s > 40) s = 0;
        if (s > .4f) { if ((beat + id) % 2 == 0) { Ring(p, wide * .5f, .6f + s * .16f, .5f + wide * .25f, .05f + Mathf.Min(s, 9) * .012f, 2.2f); if (s > 1.4f) Foam(p, wide * .5f, .35f, Mathf.Min(.65f, s * .1f), 1.5f); } }
        else if ((beat + id) % 11 == 0) Ring(p, wide * .4f, .55f, .5f, .035f, 2.6f);
    }
    readonly Dictionary<int, Vector3> last = new Dictionary<int, Vector3>();

    void LateUpdate()
    {
        Shader.SetGlobalFloat("_RainK", Rain); if ((scan -= Time.deltaTime) <= 0)
        {
            scan = .12f; beat++; if (beat % 400 == 0) last.Clear();
            foreach (var a in Actor.All) if (a && !a.dead && !a.Mounted) Wade(a.transform, .6f, a.GetInstanceID() & 0xffff); foreach (var h in Horse.All) if (h) Wade(h.transform, 1.1f, h.GetInstanceID() & 0xffff); foreach (var q in Vehicle.All) if (q) Wade(q.transform, 2, q.GetInstanceID() & 0xffff);
        }
        float now = Time.time; for (int i = all.Count - 1; i >= 0; i--) if (now - all[i].born > all[i].life) all.RemoveAt(i);
        if (all.Count == 0) { if (!blank) { blank = true; Shader.SetGlobalVector("_WakeAt", Vector4.zero); } return; } if (Web.Phone && !blank && Time.frameCount % 2 == 0) return;
        blank = false; var f = cam.transform.forward; f.y = 0; f = f.sqrMagnitude > .01f ? f.normalized : Vector3.zero; float step = Size / map.width; var mid = cam.transform.position + f * (Size * .3f); org = new Vector2(Mathf.Floor((mid.x - Size / 2) / step) * step, Mathf.Floor((mid.z - Size / 2) / step) * step);
        v.Clear(); c.Clear(); uv.Clear(); k.Clear(); t.Clear();
        foreach (var d in all)
        {
            float age = now - d.born, q = age / d.life, front = d.r + d.grow * age, r = d.len > 0 ? front + d.len * 1.3f : front, fade = (1 - q) * (d.len > 0 ? Mathf.Clamp01(age * 5) : Mathf.Clamp01(age * 8 + .2f)); var p = (d.p + d.go * age - org) / Size * 2 - Vector2.one; float h = r / Size * 2;
            if (p.x + h < -1 || p.x - h > 1 || p.y + h < -1 || p.y - h > 1) continue; int o = v.Count; for (int e = 0; e < 4; e++) { float x = e == 1 || e == 2 ? 1 : -1, y = e > 1 ? 1 : -1; v.Add(new Vector3(p.x + x * h, p.y + y * h, 0)); uv.Add(new Vector2(x, y)); k.Add(new Vector4(r, front, Mathf.Max(d.len, .01f), d.len > 0 ? 0 : 1)); c.Add(new Color(d.high * fade, d.foam * fade, d.seed, 1)); }
            t.Add(o); t.Add(o + 1); t.Add(o + 2); t.Add(o); t.Add(o + 2); t.Add(o + 3);
        }
        mesh.Clear(); mesh.SetVertices(v); mesh.SetColors(c); mesh.SetUVs(0, uv); mesh.SetUVs(1, k); mesh.SetTriangles(t, 0, false); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 9999);
        cmd.Clear(); cmd.SetRenderTarget(map); cmd.ClearRenderTarget(false, true, Color.clear); if (v.Count > 0) cmd.DrawMesh(mesh, Matrix4x4.identity, mat); Graphics.ExecuteCommandBuffer(cmd); Shader.SetGlobalVector("_WakeAt", new Vector4(org.x, org.y, 1 / Size, 1));
    }
}

/// <summary>掛在船上：照實際移動的距離留下 V 字形的船首波、船身兩側的浪花和船尾的白沫。朋友的船也一樣，因為只看位置變化。</summary>
public class Wake : MonoBehaviour
{
    public float bow = 10, side = 2.6f; Vector3 was; float run, rest, speed;
    void Start() => was = transform.position;
    void Update()
    {
        var p = transform.position; var d = p - was; was = p; d.y = 0; float m = d.magnitude, dt = Mathf.Max(Time.deltaTime, 1e-4f); var cam = Camera.main; if (!cam || (p - cam.transform.position).sqrMagnitude > 130 * 130 || m > 20) return;
        speed = Mathf.Lerp(speed, m / dt, 1 - Mathf.Exp(-dt * 4)); var f = transform.forward; f.y = 0; f.Normalize(); var r = new Vector3(f.z, 0, -f.x); float back = Vector3.Dot(d, f) < 0 ? -1 : 1;
        if (speed < .5f) { if ((rest -= dt) <= 0) { rest = 1.5f; Ripples.Ring(p + f * (Random.Range(-.8f, .8f) * bow) + r * (side * (Random.value < .5f ? -1 : 1)), .4f, .8f, .8f, .05f, 3.2f); } return; }
        run += m; float gap = Web.Phone ? 2.4f : 1.15f; if (run < gap) return; run = Mathf.Min(run - gap, gap); float s = Mathf.Clamp01(speed / 14), life = Web.Phone ? 3.6f : 5.2f; var head = p + f * (bow * back);
        Ripples.Ring(head, .3f, speed * .33f, 1.5f + s, .10f + .16f * s, life); Ripples.Ring(p - f * (bow * .9f * back), .5f, speed * .26f, 1.3f + s * .7f, .07f + .09f * s, life * .8f);
        Ripples.Foam(p - f * (bow * back), side * .55f, .32f, .35f + .5f * s, life * 1.25f); for (int i = -1; i <= 1; i += 2) Ripples.Foam(head + r * (i * side * .35f) - f * (back * 1.2f), .55f + s * .5f, .4f, .25f + .55f * s, 1.7f, r * (i * (.8f + speed * .16f)));
    }
}

/// <summary>PBR 反射用的天空：把目前的天色算成一張小的環境圖，越粗糙的層越糊。一幀只算一面。</summary>
public static class Shine
{
    const int N = 32; static Cubemap map; static int face; static readonly Vector3[][] dirs = new Vector3[6][]; static readonly ushort[][] buf = new ushort[6][];
    public static void Reset() { if (map) Object.Destroy(map); map = null; }
    public static void Tick(Color top, Color hor, Color sunC, Vector3 sun, float day)
    {
        int todo = 1; if (!map)
        {
            map = new Cubemap(N, TextureFormat.RGBAHalf, true) { name = "SkyShine", filterMode = FilterMode.Trilinear }; face = 0; todo = 6; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = map; RenderSettings.reflectionIntensity = Web.On ? .7f : .6f;
        }
        else if (Time.frameCount % (Web.Phone ? 24 : 8) != 0) return;
        top = top.linear; hor = hor.linear; sunC = sunC.linear; var soil = new Color(.16f, .135f, .10f) * (hor.grayscale * .9f + sunC.grayscale * .25f);
        while (todo-- > 0)
        {
            for (int m = 0, n = N; n >= 1; m++, n /= 2)
            {
                var px = new ushort[n * n * 4]; float rough = m / 5f, edge = Mathf.Lerp(.04f, .9f, rough), pow = Mathf.Lerp(90, 2, Mathf.Sqrt(rough)), glow = Mathf.Lerp(3.2f, .22f, Mathf.Sqrt(rough)) * (.25f + .75f * day);
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    var d = Dir(face, (x + .5f) / n * 2 - 1, (y + .5f) / n * 2 - 1); var s = Color.Lerp(hor, top, Mathf.Pow(Mathf.Clamp01(d.y), .55f)); s = Color.Lerp(soil, s, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-edge, edge, d.y)));
                    s += sunC * (Mathf.Pow(Mathf.Clamp01(Vector3.Dot(d, sun)), pow) * glow); int i = (y * n + x) * 4; px[i] = Mathf.FloatToHalf(s.r); px[i + 1] = Mathf.FloatToHalf(s.g); px[i + 2] = Mathf.FloatToHalf(s.b); px[i + 3] = Mathf.FloatToHalf(1);
                }
                map.SetPixelData(px, m, (CubemapFace)face);
            }
            face = (face + 1) % 6; if (face == 0) map.Apply(false);
        }
    }
    static Vector3 Dir(int f, float u, float v) => (f == 0 ? new Vector3(1, -v, -u) : f == 1 ? new Vector3(-1, -v, u) : f == 2 ? new Vector3(u, 1, v) : f == 3 ? new Vector3(u, -1, -v) : f == 4 ? new Vector3(u, -v, 1) : new Vector3(-u, -v, -1)).normalized;
}
