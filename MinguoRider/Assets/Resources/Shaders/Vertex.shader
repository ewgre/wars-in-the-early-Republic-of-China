Shader "Minguo/Vertex"
{
    // 頂點色決定顏色，alpha 裡的編號決定用哪一層材質貼圖（見 build_models.py 的 MAT_OF）；alpha < 0.5 是夜間發光
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Noise ("Weathering", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
        #pragma target 3.5
        UNITY_DECLARE_TEX2DARRAY(_Surf);
        struct Input { float4 color : COLOR; float3 p; float3 n; float3 t; };
        float _MinguoNight;
        half _Noise;
        UNITY_INSTANCING_BUFFER_START(Props)
            UNITY_DEFINE_INSTANCED_PROP(fixed4, _Tint)
        UNITY_INSTANCING_BUFFER_END(Props)
        static const float TS[16] = { .5, 1.7, 2.5, 2, 2, .7, .9, .6, .33, .42, 1.2, 1, 1.6, .25, .25, .5 };

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 sc = float3(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21), length(unity_ObjectToWorld._m02_m12_m22));
            float3 t = normalize(cross(v.normal, abs(v.normal.y) > .95 ? float3(0,0,1) : float3(0,1,0)));
            v.tangent = float4(t, 1);
            o.p = v.vertex.xyz * sc; o.n = v.normal; o.t = t;
        }
        float h3(float3 p) { p = frac(p * .3183 + .1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
        float n3(float3 x)
        {
            float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
            return lerp(lerp(lerp(h3(i), h3(i + float3(1,0,0)), f.x), lerp(h3(i + float3(0,1,0)), h3(i + float3(1,1,0)), f.x), f.y),
                        lerp(lerp(h3(i + float3(0,0,1)), h3(i + float3(1,0,1)), f.x), lerp(h3(i + float3(0,1,1)), h3(i + float3(1,1,1)), f.x), f.y), f.z);
        }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 c = GammaToLinearSpace(IN.color.rgb) * UNITY_ACCESS_INSTANCED_PROP(Props, _Tint).rgb;
            float glow = IN.color.a < .5 ? 1 : 0;
            int id = glow > .5 ? 0 : clamp((int)round((1 - IN.color.a) * 255 / 8), 0, 15);
            float3 n = normalize(IN.n), w = pow(abs(n), 5); w /= w.x + w.y + w.z;
            float3 q = IN.p * TS[id];
            float4 sx = UNITY_SAMPLE_TEX2DARRAY(_Surf, float3(q.zy, id)), sy = UNITY_SAMPLE_TEX2DARRAY(_Surf, float3(q.xz, id)), sz = UNITY_SAMPLE_TEX2DARRAY(_Surf, float3(q.xy, id));
            float4 s = sx * w.x + sy * w.y + sz * w.z;
            float2 bx = sx.yz * 2 - 1, by = sy.yz * 2 - 1, bz = sz.yz * 2 - 1;
            float3 d = float3(0, bx.y, bx.x) * w.x + float3(by.x, 0, by.y) * w.y + float3(bz.x, bz.y, 0) * w.z;
            float3 t = normalize(IN.t - n * dot(IN.t, n));
            o.Normal = glow > .5 ? float3(0, 0, 1) : normalize(float3(dot(d, t), dot(d, cross(n, t)), 1));
            if (glow < .5)
            {
                c *= lerp(1, s.r * 2, .92);
                if (_Noise > .001)      // 建築：大片髒汙、牆腳泥水
                {
                    float g = n3(IN.p * .55) * .6 + n3(IN.p * 2.3) * .4;
                    c *= 1 + (g - .5) * 2 * _Noise;
                    c *= lerp(float3(.66, .6, .52), 1, saturate(IN.p.y / 1.1 + g * .6));
                }
            }
            o.Albedo = lerp(c, lerp(float3(.05, .065, .075), c, _MinguoNight * .6), glow * step(IN.color.r, .95));
            o.Emission = c * glow * (.03 + _MinguoNight * 1.5);
            o.Smoothness = glow > .5 ? .6 : s.a;
            o.Metallic = id == 4 ? .35 : 0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
