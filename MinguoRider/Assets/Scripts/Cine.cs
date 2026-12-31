using UnityEngine;
using UnityEngine.Rendering;

/// <summary>高畫質版的攝影機：延遲光照、柔和陰影、體積光、環境遮蔽、反彈光、時域反鋸齒、光暈、電影色調。</summary>
[RequireComponent(typeof(Camera))]
public class Cine : MonoBehaviour
{
    public const float Far = 1150; public static float ShadowDist = 150; static int MapSize = 4096;
    /// <summary>設定裡改陰影時重建陰影圖。</summary>
    public static void Fit(float dist, int map) { if (dist == ShadowDist && map == MapSize) return; ShadowDist = dist; MapSize = map; QualitySettings.shadowDistance = dist; if (I) I.Drop(); }
    public static bool Off; public static float Expo = 1, Mood = 1; public static Cine I; /// <summary>測試用：0 舊的調色與光照，1 新的。</summary>
    public static float Look = 0; static int skip; /// <summary>測試用：1 不算體積光，2 不算環境遮蔽。</summary>
    public static void Skip(int k) { skip = k; if (I) I.Drop(); }
    Camera cam; Material film, occ, sunM; Light sun; CommandBuffer ao, copy, mask; RenderTexture vol, casc, hist, luma; Mesh full; int frame; bool fresh = true; Vector2 jitter; int w, h;

    void Awake()
    {
        I = this; cam = GetComponent<Camera>(); cam.renderingPath = RenderingPath.DeferredShading; cam.allowHDR = true; cam.allowMSAA = false; cam.farClipPlane = Far; cam.depthTextureMode = DepthTextureMode.Depth | DepthTextureMode.MotionVectors;
        film = Load("Film"); occ = Load("Occlusion"); sunM = Load("SunShadow"); GraphicsSettings.SetShaderMode(BuiltinShaderType.DeferredShading, BuiltinShaderMode.UseCustom); GraphicsSettings.SetCustomShader(BuiltinShaderType.DeferredShading, Resources.Load<Shader>("Shaders/Deferred"));
        QualitySettings.shadowDistance = ShadowDist; QualitySettings.shadowCascades = 4; QualitySettings.shadowProjection = ShadowProjection.StableFit; QualitySettings.shadowResolution = ShadowResolution.VeryHigh; QualitySettings.antiAliasing = 0; QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        full = new Mesh { vertices = new[] { new Vector3(-1, -1), new Vector3(-1, 3), new Vector3(3, -1) }, triangles = new[] { 0, 1, 2 } }; full.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f); gameObject.AddComponent<CineAir>().cine = this;
    }
    static Material Load(string n) => new Material(Resources.Load<Shader>("Shaders/" + n));
    static readonly int Occ = Shader.PropertyToID("_HdOcc"), Tmp = Shader.PropertyToID("_HdOccTmp");

    void Setup()
    {
        if (!sun) sun = World.I ? World.I.sun : null; if (!sun) return; bool sized = cam.pixelWidth == w && cam.pixelHeight == h && hist; if (sized && ao != null) return;
        Drop(); w = cam.pixelWidth; h = cam.pixelHeight; fresh = true;
        vol = new RenderTexture(w / 2, h / 2, 0, RenderTextureFormat.RHalf) { filterMode = FilterMode.Bilinear }; hist = new RenderTexture(w, h, 0, RenderTextureFormat.ARGBHalf); luma = new RenderTexture(1, 1, 0, RenderTextureFormat.RHalf); casc = new RenderTexture(MapSize, MapSize, 0, RenderTextureFormat.RFloat) { filterMode = FilterMode.Point }; vol.Create(); hist.Create(); luma.Create(); casc.Create();
        foreach (var t in new[] { hist, luma, vol }) { var keep = RenderTexture.active; RenderTexture.active = t; GL.Clear(false, true, Color.clear); RenderTexture.active = keep; }
        sun.shadowCustomResolution = MapSize; sun.shadowBias = .03f; sun.shadowNormalBias = .35f; Shader.SetGlobalTexture("_HdCascades", casc); Shader.SetGlobalTexture("_HdVol", vol); Shader.SetGlobalTexture("_HdHistory", hist);
        // 陰影圖做好後複製一份原始深度，之後做柔和陰影與體積光
        copy = new CommandBuffer { name = "HD Cascades" }; copy.SetShadowSamplingMode(BuiltinRenderTextureType.CurrentActive, ShadowSamplingMode.RawDepth); copy.SetGlobalTexture("_HdShadowSrc", BuiltinRenderTextureType.CurrentActive); copy.SetRenderTarget(casc); copy.DrawMesh(full, Matrix4x4.identity, sunM, 0, 2); sun.AddCommandBuffer(LightEvent.AfterShadowMap, copy);
        mask = new CommandBuffer { name = "HD Sun" }; mask.DrawMesh(full, Matrix4x4.identity, sunM, 0, 0); if (skip != 1) { mask.SetRenderTarget(vol); mask.DrawMesh(full, Matrix4x4.identity, sunM, 0, 1); } sun.AddCommandBuffer(LightEvent.AfterScreenspaceMask, mask);
        ao = new CommandBuffer { name = "HD Occlusion" }; if (skip != 2) { int aw = w / 2, ah = h / 2; ao.SetGlobalVector("_HdOccSize", new Vector4(aw, ah)); ao.GetTemporaryRT(Occ, aw, ah, 0, FilterMode.Bilinear, RenderTextureFormat.ARGBHalf); ao.GetTemporaryRT(Tmp, aw, ah, 0, FilterMode.Bilinear, RenderTextureFormat.ARGBHalf);
        ao.SetRenderTarget(Occ); ao.DrawMesh(full, Matrix4x4.identity, occ, 0, 0);
        ao.SetGlobalTexture("_MainTex", Occ); ao.SetGlobalVector("_HdStep", new Vector2(1f / aw, 0)); ao.SetRenderTarget(Tmp); ao.DrawMesh(full, Matrix4x4.identity, occ, 0, 1); ao.SetGlobalTexture("_MainTex", Tmp); ao.SetGlobalVector("_HdStep", new Vector2(0, 1f / ah)); ao.SetRenderTarget(Occ); ao.DrawMesh(full, Matrix4x4.identity, occ, 0, 1);
        ao.SetGlobalTexture("_HdOcc", Occ); ao.SetRenderTarget(new RenderTargetIdentifier[] { BuiltinRenderTextureType.GBuffer0, BuiltinRenderTextureType.CameraTarget }, BuiltinRenderTextureType.CameraTarget); ao.DrawMesh(full, Matrix4x4.identity, occ, 0, 2); ao.SetRenderTarget(BuiltinRenderTextureType.CameraTarget); ao.DrawMesh(full, Matrix4x4.identity, occ, 0, 3); } cam.AddCommandBuffer(CameraEvent.BeforeLighting, ao);
    }

    void Drop()
    {
        if (ao != null) { cam.RemoveCommandBuffer(CameraEvent.BeforeLighting, ao); ao.Release(); ao = null; } if (copy != null && sun) sun.RemoveCommandBuffer(LightEvent.AfterShadowMap, copy); if (mask != null && sun) sun.RemoveCommandBuffer(LightEvent.AfterScreenspaceMask, mask); copy = mask = null;
        foreach (var t in new[] { vol, casc, hist, luma }) if (t) t.Release(); vol = casc = hist = luma = null;
    }
    void OnDestroy() => Drop();

    static float Halton(int i, int b) { float f = 1, r = 0; while (i > 0) { f /= b; r += f * (i % b); i /= b; } return r; }
    void OnPreCull()
    {
        Setup(); if (ao == null) return; frame++; cam.ResetProjectionMatrix(); cam.nonJitteredProjectionMatrix = cam.projectionMatrix;
        int k = frame % 8 + 1; jitter = new Vector2(Halton(k, 2) - .5f, Halton(k, 3) - .5f); var p = cam.projectionMatrix; p.m02 += jitter.x * 2 / w; p.m12 += jitter.y * 2 / h; cam.projectionMatrix = p; cam.useJitteredProjectionMatrixForTransparentRendering = true;
        Vector4 Ray(float x, float y) { var q = cam.nonJitteredProjectionMatrix; var v = new Vector3((x * 2 - 1) / q.m00, (y * 2 - 1) / q.m11, -1) * cam.farClipPlane; return cam.cameraToWorldMatrix.MultiplyVector(v); }
        Shader.SetGlobalVector("_HdBL", Ray(0, 0)); Shader.SetGlobalVector("_HdBR", Ray(1, 0)); Shader.SetGlobalVector("_HdTL", Ray(0, 1)); Shader.SetGlobalVector("_HdTR", Ray(1, 1)); Shader.SetGlobalFloat("_HdFrame", frame); Shader.SetGlobalFloat("_HdFocal", cam.nonJitteredProjectionMatrix.m11 * .5f);
        Shader.SetGlobalMatrix("_HdView", cam.worldToCameraMatrix); Shader.SetGlobalMatrix("_HdProj", cam.nonJitteredProjectionMatrix); Shader.SetGlobalFloat("_HdShadowDist", ShadowDist); Shader.SetGlobalFloat("_HdFogK", 1); Shader.SetGlobalFloat("_HdLook", Look); Expo = Mathf.Lerp(.74f, 1, Shader.GetGlobalFloat("_MinguoNight")) * Mood; Shader.SetGlobalFloat("_HdBounce", 1); Shader.SetGlobalFloat("_HdCloud", .45f + .3f * Mathf.Sin(World.Hour * .7f));
    }
    void OnPostRender() { cam.ResetProjectionMatrix(); }

    /// <summary>不透明物件畫完、水面之前：加上霧與體積光，並留一份給水面做折射與反射。</summary>
    public void Air(RenderTexture a, RenderTexture b)
    {
        if (ao == null) { Graphics.Blit(a, b); return; } Graphics.Blit(a, b, film, 0); Shader.SetGlobalTexture("_HdOpaque", opaque ? opaque : opaque = new RenderTexture(w, h, 0, RenderTextureFormat.ARGBHalf)); if (opaque.width != w || opaque.height != h) { opaque.Release(); opaque = new RenderTexture(w, h, 0, RenderTextureFormat.ARGBHalf); Shader.SetGlobalTexture("_HdOpaque", opaque); } Graphics.Blit(b, opaque);
    }
    RenderTexture opaque; readonly RenderTexture[] mip = new RenderTexture[7];

    void OnRenderImage(RenderTexture a, RenderTexture b)
    {
        if (ao == null) { Graphics.Blit(a, b); return; } var f = RenderTextureFormat.ARGBHalf; var t = RenderTexture.GetTemporary(w, h, 0, f);
        film.SetTexture("_HdOld", hist); film.SetVector("_HdJitter", jitter); film.SetFloat("_HdFresh", fresh ? 1 : 0); film.SetFloat("_HdDt", Time.unscaledDeltaTime); Graphics.Blit(a, t, film, 1); Graphics.Blit(t, hist);
        film.SetFloat("_HdExpo", Expo); int n = 0; var src = t; for (; n < mip.Length; n++) { int mw = w >> (n + 1), mh = h >> (n + 1); if (mh < 6) break; mip[n] = RenderTexture.GetTemporary(mw, mh, 0, f); mip[n].filterMode = FilterMode.Bilinear; Graphics.Blit(src, mip[n], film, n == 0 ? 2 : 3); src = mip[n]; }
        for (int i = n - 1; i > 0; i--) Graphics.Blit(mip[i], mip[i - 1], film, 4);
        film.SetTexture("_HdBloom", mip[0]); var pl = Player.I; aim = Mathf.MoveTowards(aim, pl && pl.Aiming && !pl.dead ? 1 : 0, Time.unscaledDeltaTime * 5); film.SetFloat("_HdAim", aim); Graphics.Blit(t, b, film, 5);
        for (int i = 0; i < n; i++) RenderTexture.ReleaseTemporary(mip[i]); RenderTexture.ReleaseTemporary(t); fresh = false;
    }
    float aim;
}

public class CineAir : MonoBehaviour
{
    public Cine cine;
    [ImageEffectOpaque] void OnRenderImage(RenderTexture a, RenderTexture b) => cine.Air(a, b);
}
