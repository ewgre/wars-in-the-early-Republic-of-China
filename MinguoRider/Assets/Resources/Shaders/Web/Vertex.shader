Shader "Minguo/Web/Vertex"
{
    // 網頁版：頂點色加一次貼圖（取法線最朝向的那一面），沒有法線貼圖
    Properties { _Tint ("Tint", Color) = (1,1,1,1) _Noise ("Weathering", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert vertex:vert noforwardadd nolightmap
        #pragma target 3.5
        #pragma multi_compile_instancing
        UNITY_DECLARE_TEX2DARRAY(_Surf);
        #ifdef SHADER_TARGET_SURFACE_ANALYSIS
        #define TEXG(p, a, b) UNITY_SAMPLE_TEX2DARRAY(_Surf, p)
        #else
        #define TEXG(p, a, b) _Surf.SampleGrad(sampler_Surf, p, a, b)
        #endif
        struct Input { float4 color : COLOR; float3 p; float3 n; };
        float _MinguoNight; half _Noise;
        UNITY_INSTANCING_BUFFER_START(Props)
            UNITY_DEFINE_INSTANCED_PROP(fixed4, _Tint)
        UNITY_INSTANCING_BUFFER_END(Props)
        static const float TS[16] = { .5, 1.7, 2.5, 2, 2, .7, .9, .6, .33, .42, 1.2, 1, 1.6, .25, .25, .5 };
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o); float3 sc = float3(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21), length(unity_ObjectToWorld._m02_m12_m22));
            o.p = v.vertex.xyz * sc; o.n = abs(v.normal);
        }
        void surf (Input IN, inout SurfaceOutput o)
        {
            float3 c = GammaToLinearSpace(IN.color.rgb) * UNITY_ACCESS_INSTANCED_PROP(Props, _Tint).rgb; float glow = IN.color.a < .5 ? 1 : 0; int id = glow > .5 ? 0 : clamp((int)round((1 - IN.color.a) * 255 / 8), 0, 15);
            float3 q = IN.p * TS[id], n = IN.n; float2 uv = n.x > n.y && n.x > n.z ? q.zy : n.y > n.z ? q.xz : q.xy; float2 dx = fwidth(q.xz) + fwidth(q.yy); float s = TEXG(float3(uv, id), float2(dx.x, 0), float2(0, dx.y)).r;
            if (glow < .5) { c *= lerp(1, s * 2, .92); if (_Noise > .001) c *= lerp(float3(.72, .67, .6), 1, saturate(IN.p.y / 1.4 + .25)); }
            o.Albedo = lerp(c, lerp(float3(.05, .065, .075), c, _MinguoNight * .6), glow * step(IN.color.r, .95)); o.Emission = c * glow * (.03 + _MinguoNight * 1.5);
        }
        ENDCG
    }
    FallBack "Diffuse"
}