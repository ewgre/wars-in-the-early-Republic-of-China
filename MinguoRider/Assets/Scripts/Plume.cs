using UnityEngine;

/// <summary>大型的煙、火球和水柱：有雲霧紋理、受太陽照亮、會翻滾散開。小的塵土還是用 Art.Puff。</summary>
public class Plume : MonoBehaviour
{
    static Plume me; ParticleSystem smoke, fire, spray; Material ms, mw; static Texture2D tex;
    static Plume I { get { if (!me) me = new GameObject("Plume").AddComponent<Plume>(); return me; } }

    static float Noise(float x, float y, int oct) { float s = 0, a = .5f; for (int i = 0; i < oct; i++) { s += a * Mathf.PerlinNoise(x, y); x = x * 2.03f + 7.1f; y = y * 2.03f + 3.7f; a *= .5f; } return s / (1 - Mathf.Pow(.5f, oct)); }
    /// <summary>2x2 四種煙團。</summary>
    static Texture2D Tex()
    {
        if (tex) return tex; const int N = 128; var d = new float[N, N]; var px = new Color32[N * N * 4];
        for (int k = 0; k < 4; k++)
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float u = (x + .5f) / N * 2 - 1, v = (y + .5f) / N * 2 - 1, r = Mathf.Sqrt(u * u + v * v), n = Noise(u * 2.1f + 11 * k + 5, v * 2.1f + 17 * k + 5, 5); d[x, y] = Mathf.Clamp01((1.02f - r + (n - .5f) * 1.5f) * 1.25f) * Mathf.Clamp01((1 - r) * 6) * Mathf.Lerp(.55f, 1.15f, n);
            }
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float gy = d[x, Mathf.Max(0, y - 3)] - d[x, Mathf.Min(N - 1, y + 3)], gx = d[Mathf.Max(0, x - 3), y] - d[Mathf.Min(N - 1, x + 3), y]; float lit = Mathf.Clamp01(.42f + gy * 1.7f + gx * .7f + (y / (float)N - .5f) * .35f);
                px[(y + k / 2 * N) * N * 2 + x + k % 2 * N] = new Color32((byte)(Mathf.Clamp01(d[x, y]) * 255), (byte)(lit * 255), 0, 255);
            }
        }
        tex = new Texture2D(N * 2, N * 2, TextureFormat.RGBA32, true, true) { name = "Plume", wrapMode = TextureWrapMode.Clamp }; tex.SetPixels32(px); tex.Apply(true, true); return tex;
    }
    ParticleSystem Sys(string n, Material m, float gravity, float drag, float s0, int max, int order)
    {
        var go = new GameObject(n); go.transform.SetParent(transform); var p = go.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var mn = p.main; mn.playOnAwake = false; mn.loop = true; mn.simulationSpace = ParticleSystemSimulationSpace.World; mn.maxParticles = max; mn.gravityModifier = gravity; var em = p.emission; em.enabled = false; var sh = p.shape; sh.enabled = false;
        var sz = p.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, s0, 0, 2.6f), new Keyframe(.35f, .78f, .7f, .7f), new Keyframe(1, 1, .2f, 0)));
        var co = p.colorOverLifetime; co.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.85f, .3f), new GradientAlphaKey(0, 1) }); co.color = g;
        var lv = p.limitVelocityOverLifetime; lv.enabled = drag > 0; lv.limit = 1000; lv.drag = drag; lv.multiplyDragByParticleSize = false; lv.multiplyDragByParticleVelocity = false;
        var ro = p.rotationOverLifetime; ro.enabled = true; ro.z = new ParticleSystem.MinMaxCurve(-.35f, .35f); var ts = p.textureSheetAnimation; ts.enabled = true; ts.numTilesX = ts.numTilesY = 2; ts.frameOverTime = 0; ts.startFrame = new ParticleSystem.MinMaxCurve(0, .999f);
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.maxParticleSize = 3; r.sortingOrder = order; r.sortMode = ParticleSystemSortMode.Distance; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; p.Play(); return p;
    }
    void Awake()
    {
        var sh = Resources.Load<Shader>("Shaders/Plume"); Material M(float f) { var m = new Material(sh) { mainTexture = Tex() }; m.SetFloat("_Fire", f); return m; }
        ms = M(0); mw = M(0); ms.SetFloat("_Soft", .30f); mw.SetFloat("_Soft", .72f); smoke = Sys("Smoke", ms, -.02f, 1.5f, .35f, Web.Pick(700, 260, 120), 0); spray = Sys("Spray", mw, 1.15f, .25f, .45f, Web.Pick(700, 260, 120), 0); fire = Sys("Fire", M(1), -.05f, 2.5f, .45f, Web.Pick(400, 160, 80), 1); LateUpdate();
    }
    void LateUpdate()
    {
        var sun = World.I ? World.I.sun : null; if (!sun) return; Color s = (sun.color * sun.intensity).linear * .42f, a = RenderSettings.ambientSkyColor.linear + s * .08f; foreach (var m in new[] { ms, mw }) { bool wet = m == mw; m.SetVector("_Sun", wet ? Color.Lerp(s, Color.white * s.grayscale, .7f) : Color.Lerp(s, Color.white * s.grayscale, .45f)); m.SetVector("_Amb", wet ? Color.Lerp(a, Color.white * a.grayscale, .6f) * .85f : a); }
    }
    static void Emit(ParticleSystem p, Vector3 at, float scatter, Color c, int n, float size, Vector3 vel, float wild, float life)
    {
        var e = new ParticleSystem.EmitParams { startColor = c };
        for (int i = 0; i < n; i++) { e.position = at + Random.insideUnitSphere * scatter; e.velocity = vel * Random.Range(.35f, 1.15f) + Random.insideUnitSphere * wild; e.startSize = size * Random.Range(.65f, 1.25f); e.startLifetime = life * Random.Range(.65f, 1.2f); e.rotation = Random.Range(0, 360f); p.Emit(e, 1); }
    }
    /// <summary>vel 是主要方向，wild 是亂飄的速度。</summary>
    public static void Smoke(Vector3 p, Color c, int n, float size, Vector3 vel, float wild, float life) => Emit(I.smoke, p, size * .12f, c, n, size, vel, wild, life);
    public static void Fire(Vector3 p, int n, float size, Vector3 vel, float wild, float life) => Emit(I.fire, p, size * .1f, Color.white, n, size, vel, wild, life);
    /// <summary>砲彈落水：中間一根高水柱，底下一圈水霧。</summary>
    public static void Column(Vector3 p, float k)
    {
        p.y = World.Water; var c = new Color(.93f, .96f, .98f, 1); int n = Web.Pick(38, 16, 9); for (int i = 0; i < n; i++) { float t = (i + 1f) / n; Emit(I.spray, p + Vector3.up * .5f, .5f * k, c, 1, Mathf.Lerp(5.4f, 3.2f, t) * k, Vector3.up * (31 * t * Mathf.Sqrt(k)), 1.0f * k, 2.8f); }
        Emit(I.spray, p, 1.6f * k, c, n / 3, 5.5f * k, Vector3.up * 5, 4 * k, 1.5f); Ripples.Splash(p, 4 * k);
    }
}
