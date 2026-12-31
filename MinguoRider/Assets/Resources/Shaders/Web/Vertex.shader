Shader "Minguo/Web/Vertex"
{
    // 網頁版：頂點色加一次貼圖（取法線最朝向的那一面）。電腦瀏覽器用 PBR，手機和「流暢」用便宜的打光
    Properties { _Tint ("Tint", Color) = (1,1,1,1) _Noise ("Weathering", Range(0,1)) = 0 }
    CGINCLUDE
    #include "../Air.cginc"
    UNITY_DECLARE_TEX2DARRAY(_Surf);
    #ifdef SHADER_TARGET_SURFACE_ANALYSIS
    #define TEXG(p, a, b) UNITY_SAMPLE_TEX2DARRAY(_Surf, p)
    #else
    #define TEXG(p, a, b) _Surf.SampleGrad(sampler_Surf, p, a, b)
    #endif
    struct Input { float4 color : COLOR; float3 p; float3 n; float3 worldPos; };
    float _MinguoNight; half _Noise;
    UNITY_INSTANCING_BUFFER_START(Props)
        UNITY_DEFINE_INSTANCED_PROP(fixed4, _Tint)
    UNITY_INSTANCING_BUFFER_END(Props)
    static const float TS[16] = { .5, 1.7, 2.5, 2, 2, .7, .9, .6, .33, .42, 1.2, 1, 1.6, .25, .25, .5 };
    static const float SM[16] = { .14, .10, .24, .42, .52, .20, .30, .16, .22, .26, .16, .12, .12, .08, .10, .20 };      // 每種材質的光滑度；4 是鐵、3 是皮革
    void vert (inout appdata_full v, out Input o)
    {
        UNITY_INITIALIZE_OUTPUT(Input, o); float3 sc = float3(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21), length(unity_ObjectToWorld._m02_m12_m22));
        o.p = v.vertex.xyz * sc; o.n = abs(v.normal);
    }
    // g 發光、s 光滑度、m 金屬
    float3 Paint (Input IN, out float g, out float s, out float m, out float3 e)
    {
        float3 c = GammaToLinearSpace(IN.color.rgb) * UNITY_ACCESS_INSTANCED_PROP(Props, _Tint).rgb; g = IN.color.a < .5 ? 1 : 0; int id = g > .5 ? 0 : clamp((int)round((1 - IN.color.a) * 255 / 8), 0, 15);
        float3 q = IN.p * TS[id], n = IN.n; float2 uv = n.x > n.y && n.x > n.z ? q.zy : n.y > n.z ? q.xz : q.xy; float2 dx = fwidth(q.xz) + fwidth(q.yy); float t = TEXG(float3(uv, id), float2(dx.x, 0), float2(0, dx.y)).r;
        if (g < .5) { c *= lerp(1, t * 2, .92); if (_Noise > .001) c *= lerp(float3(.72, .67, .6), 1, saturate(IN.p.y / 1.4 + .25)); }
        s = g > .5 ? .6 : saturate(SM[id] * (.55 + t * .9)); m = id == 4 ? .4 : 0; e = c * g * (.03 + _MinguoNight * 1.5);
        return lerp(c, lerp(float3(.05, .065, .075), c, _MinguoNight * .6), g * step(IN.color.r, .95));
    }
    ENDCG
    SubShader
    {
        LOD 400
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lit vertex:vert finalcolor:air noforwardadd nolightmap nofog exclude_path:deferred
        #pragma target 3.5
        #pragma multi_compile_instancing
        void air (Input IN, SurfaceOutputStandard o, inout fixed4 c) { AIR(IN, o, c); }
        void surf (Input IN, inout SurfaceOutputStandard o) { float g, s, m; float3 e; o.Albedo = Paint(IN, g, s, m, e); o.Emission = e; o.Smoothness = s; o.Metallic = m; }
        ENDCG
    }
    SubShader
    {
        LOD 100
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Soft vertex:vert finalcolor:air noforwardadd nolightmap nofog exclude_path:deferred
        #pragma target 3.5
        #pragma multi_compile_instancing
        void air (Input IN, SurfaceOutput o, inout fixed4 c) { AIR(IN, o, c); }
        void surf (Input IN, inout SurfaceOutput o) { float g, s, m; float3 e; o.Albedo = Paint(IN, g, s, m, e); o.Emission = e; o.Gloss = s; }
        ENDCG
    }
    FallBack "Diffuse"
}
