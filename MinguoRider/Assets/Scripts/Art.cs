using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>載入 Blender 模型、材質、特效、音效。</summary>
public static class Art
{
    public const int StaticLayer = 8, ActorLayer = 9, VehicleLayer = 10;
    public const int StaticMask = 1 << StaticLayer;
    public static Material Static, Dynamic, Water, Line;
    static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();
    static ParticleSystem ps;
    static readonly Dictionary<Color, Material> tints = new Dictionary<Color, Material>();

    public static void Init()
    {
        cache.Clear();
        var vs = Web.Shader("Vertex");
        var fx = Resources.Load<Shader>("Shaders/Fx");
        Static = new Material(vs) { enableInstancing = true };
        Static.SetFloat("_Noise", .24f); Style.Init();
        Dynamic = new Material(vs) { enableInstancing = true };
        Water = new Material(Web.Shader(Web.On ? "Fx" : "Water")); if (Web.On) Water.SetFloat("_Water", 1);
        Line = new Material(fx);
        tints.Clear();

        var go = new GameObject("Particles");
        ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main; m.loop = false; m.playOnAwake = false; m.maxParticles = 1500;
        m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = .25f;
        var em = ps.emission; em.enabled = false;
        var sh = ps.shape; sh.enabled = false;
        var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .6f, 1, 1.6f));
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
        col.color = g;
        var soft = new Material(fx); soft.SetFloat("_Soft", 1);
        go.GetComponent<ParticleSystemRenderer>().material = soft;
    }

    /// <summary>外層空物件 + 內層 FBX，外層的 +Z 就是模型正面。</summary>
    public static GameObject Spawn(string model, Vector3 pos, float yaw = 0, Transform parent = null, bool isStatic = false)
    {
        if (System.Array.IndexOf(Horse.Coats, model) >= 0 && Kit.Has("Horse")) return Kit.Horse(model, pos, yaw, parent);
        if (model.StartsWith("Hat") && model.Contains("_")) { var q = model.Substring(3).Split('_'); var h = new GameObject(model); h.transform.SetParent(parent, false); h.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0)); var hm = new GameObject("Mesh"); hm.transform.SetParent(h.transform, false); hm.transform.localRotation = Trooper.HeadUp; hm.AddComponent<MeshFilter>().sharedMesh = Trooper.HatMesh(int.Parse(q[0])); int u = int.Parse(q[1]); hm.AddComponent<MeshRenderer>().sharedMaterial = Uniform.Mats(u, (Fac)u).hat; return h; }
        if (Kit.Has(model)) { var k = new GameObject(model); Kit.Spawn(model, k.transform); k.transform.SetParent(parent, false); k.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0)); return k; }
        if (!cache.TryGetValue(model, out var prefab))
        {
            prefab = Resources.Load<GameObject>("Models/" + model);
            if (prefab == null) throw new Exception("缺少模型 " + model);
            cache[model] = prefab;
        }
        var w = new GameObject(model);
        var inst = UnityEngine.Object.Instantiate(prefab, w.transform);
        inst.name = "Mesh";
        foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.sharedMaterial = r.name == "Fronds" ? Style.Jungle : r.name == "Leaves" || model == "Crop" ? Style.Leaf : isStatic ? Static : Dynamic;
        w.transform.SetParent(parent, false);
        w.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        return w;
    }

    public static void Tint(GameObject go, Color c)
    {
        var hd = go.GetComponentsInChildren<Renderer>().Where(r => r.sharedMaterial && r.sharedMaterial.HasProperty("_Rest")).ToArray();      // 高級模型：保留貼圖，只疊顏色
        if (hd.Length > 0) { foreach (var r in hd) r.sharedMaterial = Kit.Shade(r.sharedMaterial, c); return; }
        // 每種顏色共用一份材質
        if (!tints.TryGetValue(c, out var m)) { m = new Material(Dynamic) { enableInstancing = false }; m.SetColor("_Tint", c); tints[c] = m; }
        foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = m;
    }

    public static Transform Find(Transform t, string n)
    {
        if (t.name == n) return t;
        for (int i = 0; i < t.childCount; i++) { var r = Find(t.GetChild(i), n); if (r) return r; }
        return null;
    }

    public static void SetLayer(GameObject go, int layer)
    {
        foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
    }

    public static void Puff(Vector3 p, Color c, int n, float size, float speed, float life)
    {
        var e = new ParticleSystem.EmitParams();
        for (int i = 0; i < n; i++)
        {
            e.position = p + UnityEngine.Random.insideUnitSphere * size * .3f;
            e.velocity = UnityEngine.Random.insideUnitSphere * speed + Vector3.up * speed * .4f;
            e.startColor = c; e.startSize = size * UnityEngine.Random.Range(.6f, 1.3f);
            e.startLifetime = life * UnityEngine.Random.Range(.6f, 1.2f);
            ps.Emit(e, 1);
        }
    }

    public static void Tracer(Vector3 a, Vector3 b)
    {
        var go = new GameObject("Tracer");
        var l = go.AddComponent<LineRenderer>();
        l.sharedMaterial = Line; l.positionCount = 2; l.SetPosition(0, a); l.SetPosition(1, b);
        l.startWidth = .015f; l.endWidth = .03f;
        l.startColor = new Color(1, .9f, .6f, .1f); l.endColor = new Color(1, .9f, .6f, .7f);
        l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        UnityEngine.Object.Destroy(go, .06f);
        Puff(a, new Color(1, .8f, .4f, .9f), 2, .18f, .6f, .07f);
        Puff(a, new Color(.8f, .8f, .78f, .35f), 3, .3f, .7f, .7f);
    }
}

/// <summary>程式合成音效，不需要外部音檔。</summary>
public static class Sfx
{
    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    const int SR = 22050;

    static void Make(string n, float len, Func<float, float> f)
    {
        var d = new float[(int)(len * SR)];
        for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(f(i / (float)SR), -1, 1);
        var c = AudioClip.Create(n, d.Length, 1, SR, false);
        c.SetData(d, 0);
        clips[n] = c;
    }

    public static void Init()
    {
        clips.Clear();
        var r = new System.Random(5);
        Func<float> N = () => (float)r.NextDouble() * 2 - 1;
        float lp = 0;
        Make("rifle", .7f, t => { lp = Mathf.Lerp(lp, N(), t < .03f ? .9f : .22f); return lp * (Mathf.Exp(-t * 28) * 1.6f + Mathf.Exp(-t * 6) * .5f); });
        Make("flame", .3f, t => { lp = Mathf.Lerp(lp, N(), .3f); return lp * Mathf.Sin(t / .3f * Mathf.PI) * .8f; });
        Make("pistol", .35f, t => { lp = Mathf.Lerp(lp, N(), .55f); return lp * Mathf.Exp(-t * 18) * 1.3f; });
        Make("boom", 1.6f, t => { lp = Mathf.Lerp(lp, N(), .06f); return lp * Mathf.Exp(-t * 2.6f) * 5; });
        Make("swing", .25f, t => { lp = Mathf.Lerp(lp, N(), .25f); return lp * Mathf.Sin(t / .25f * Mathf.PI) * .5f; });
        Make("clang", .5f, t => (Mathf.Sin(t * 13800) + Mathf.Sin(t * 20900) * .7f + Mathf.Sin(t * 8700) * .5f) * Mathf.Exp(-t * 11) * .3f);
        Make("hit", .2f, t => { lp = Mathf.Lerp(lp, N(), .12f); return (lp * 2 + Mathf.Sin(t * 500) * .4f) * Mathf.Exp(-t * 24); });
        Make("hoof", .12f, t => { lp = Mathf.Lerp(lp, N(), .16f); return (lp * 1.5f + Mathf.Sin(t * 620) * .5f) * Mathf.Exp(-t * 45) * .7f; });
        Make("step", .09f, t => { lp = Mathf.Lerp(lp, N(), .2f); return lp * Mathf.Exp(-t * 45) * .6f; });
        Make("coin", .4f, t => (Mathf.Sin(t * 15700) + Mathf.Sin(t * 23500 + 1) * .6f) * Mathf.Exp(-(t % .13f) * 26) * .25f);
        Make("whistle", .9f, t => Mathf.Sin(t * 15400 + Mathf.Sin(t * 150) * 3) * Mathf.Min(1, (.9f - t) * 6) * .22f);
        Make("horn", .6f, t => (Mathf.Sin(t * 2300) + Mathf.Sin(t * 2900) * .7f + Mathf.Sin(t * 4600) * .4f) * Mathf.Min(1, (.6f - t) * 12) * .25f);
        Make("gong", 2.2f, t => (Mathf.Sin(t * 900) + Mathf.Sin(t * 1370) * .6f + Mathf.Sin(t * 2110) * .4f) * Mathf.Exp(-t * 2.2f) * .35f);
        Make("engine", 1f, t => (Mathf.Sin(t * Mathf.PI * 2 * 40) + Mathf.Sin(t * Mathf.PI * 2 * 80) * .6f + Mathf.Sin(t * Mathf.PI * 2 * 20) * .7f) * .22f);
    }

    public static AudioClip Get(string n) => clips[n];

    /// <summary>拍片時記下哪一刻響了什麼。</summary>
    public static Action<string, Vector3, float> Heard;
    public static void Play(string n, Vector3 p, float vol = 1)
    {
        Heard?.Invoke(n, p, vol); var cam = Camera.main;
        if (!cam || (cam.transform.position - p).sqrMagnitude > 160 * 160) return;
        var go = new GameObject("Sfx");
        go.transform.position = p;
        var s = go.AddComponent<AudioSource>();
        s.clip = clips[n]; s.volume = vol; s.pitch = UnityEngine.Random.Range(.93f, 1.08f);
        s.spatialBlend = 1; s.minDistance = 6; s.maxDistance = 160; s.rolloffMode = AudioRolloffMode.Logarithmic;
        s.Play();
        UnityEngine.Object.Destroy(go, clips[n].length + .1f);
    }
}

/// <summary>剛性關節骨架。角度以角色座標表示（+Z 前、+Y 上），所以不受 FBX 軸向影響。</summary>
public class Rig
{
    public readonly Transform root;
    public readonly Transform[] bone;
    public readonly Vector3[] e;       // 目標角度
    readonly Vector3[] cur;
    readonly Quaternion[] rest, cum;
    readonly int[] par;

    public Rig(Transform root, string[] names, int[] parents)
    {
        this.root = root; par = parents;
        int n = names.Length;
        bone = new Transform[n]; e = new Vector3[n]; cur = new Vector3[n]; rest = new Quaternion[n]; cum = new Quaternion[n];
        for (int i = 0; i < n; i++)
        {
            bone[i] = Art.Find(root, names[i]);
            if (!bone[i]) throw new Exception(root.name + " 缺少關節 " + names[i]);
            rest[i] = Quaternion.Inverse(root.rotation) * bone[i].rotation;
        }
        for (int i = 0; i < n; i++) if (par[i] >= 0) bone[i].SetParent(bone[par[i]], true);
    }

    public void Apply(float dt, float sharp)
    {
        float k = 1 - Mathf.Exp(-sharp * dt);
        for (int i = 0; i < bone.Length; i++)
        {
            cur[i] = Vector3.Lerp(cur[i], e[i], k);
            var q = Quaternion.Euler(cur[i]);
            cum[i] = par[i] < 0 ? q : cum[par[i]] * q;
            bone[i].rotation = root.rotation * cum[i] * rest[i];
        }
    }

    // 人
    public const int Torso = 0, Head = 1, ArmL = 2, ForeL = 3, ArmR = 4, ForeR = 5, LegL = 6, ShinL = 7, LegR = 8, ShinR = 9;
    public static Rig Human(Transform t) => new Rig(t,
        new[] { "Torso", "Head", "ArmL", "ForeL", "ArmR", "ForeR", "LegL", "ShinL", "LegR", "ShinR" },
        new[] { -1, 0, 0, 2, 0, 4, -1, 6, -1, 8 });

    // 馬
    public static Rig Horse(Transform t) => new Rig(t,
        new[] { "Body", "Neck", "HeadH", "Tail", "LegFL", "CannonFL", "LegFR", "CannonFR", "LegHL", "CannonHL", "LegHR", "CannonHR" },
        new[] { -1, 0, 1, 0, 0, 4, 0, 6, 0, 8, 0, 10 });

    float phase; int lastBeat;
    /// <summary>馬的步態；回傳身體起伏高度。</summary>
    public float Gait(float speed, float dt, Vector3 soundPos)
    {
        float s = Mathf.Abs(speed), run = Mathf.InverseLerp(5, 11, s);
        phase += dt * Mathf.Sign(speed) * (s < .1f ? 0 : 1.6f + s * .95f);
        float amp = Mathf.Clamp01(s / 1.5f) * Mathf.Lerp(20, 42, run);
        float[] walk = { 0, .5f, .75f, .25f }, gal = { .1f, .22f, .55f, .67f };
        for (int i = 0; i < 4; i++)
        {
            float p = phase + Mathf.Lerp(walk[i], gal[i], run) * Mathf.PI * 2;
            e[4 + i * 2] = new Vector3(Mathf.Sin(p) * amp, 0, 0);
            float bend = Mathf.Max(0, Mathf.Cos(p)) * amp * 1.5f;
            e[5 + i * 2] = new Vector3(bend, 0, 0);
        }
        float bob = Mathf.Sin(phase * (run > .5f ? 1 : 2));
        e[0] = new Vector3(bob * run * 4, 0, 0);
        e[1] = new Vector3(Mathf.Lerp(0, 16, run) + bob * Mathf.Clamp01(s / 3) * 5, 0, 0);
        e[2] = new Vector3(-Mathf.Lerp(0, 10, run), 0, 0);
        e[3] = new Vector3(Mathf.Lerp(0, 45, run) + Mathf.Sin(Time.time * 1.7f) * 4, Mathf.Sin(Time.time * 2.3f) * 9, 0);
        Apply(dt, 18);
        int beat = Mathf.FloorToInt(phase / Mathf.PI);
        if (beat != lastBeat && s > .5f) { lastBeat = beat; Sfx.Play("hoof", soundPos, .25f + run * .35f); }
        return bob * run * .07f;
    }
}
