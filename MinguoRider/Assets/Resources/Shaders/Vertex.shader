Shader "Minguo/Vertex"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Noise ("Noise", Range(0,1)) = 0
        _Smooth ("Smoothness", Range(0,1)) = 0.12
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        struct Input { float4 color : COLOR; float3 worldPos; };
        float _MinguoNight;
        half _Noise, _Smooth;
        UNITY_INSTANCING_BUFFER_START(Props)
            UNITY_DEFINE_INSTANCED_PROP(fixed4, _Tint)
        UNITY_INSTANCING_BUFFER_END(Props)

        float hash(float3 p) { p = frac(p * 0.3183 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
        float noise(float3 x)
        {
            float3 i = floor(x), f = frac(x);
            f = f * f * (3 - 2 * f);
            return lerp(lerp(lerp(hash(i), hash(i + float3(1,0,0)), f.x), lerp(hash(i + float3(0,1,0)), hash(i + float3(1,1,0)), f.x), f.y),
                        lerp(lerp(hash(i + float3(0,0,1)), hash(i + float3(1,0,1)), f.x), lerp(hash(i + float3(0,1,1)), hash(i + float3(1,1,1)), f.x), f.y), f.z);
        }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 c = IN.color.rgb;
            #ifndef UNITY_COLORSPACE_GAMMA
            c = GammaToLinearSpace(c);
            #endif
            c *= UNITY_ACCESS_INSTANCED_PROP(Props, _Tint).rgb;
            if (_Noise > 0.001)
            {
                float n = noise(IN.worldPos * 0.7) * 0.5 + noise(IN.worldPos * 3.1) * 0.3 + noise(IN.worldPos * 11.0) * 0.2;
                c *= 1 + (n - 0.5) * 2 * _Noise;
            }
            float glow = IN.color.a < 0.5 ? 1 : 0;
            o.Albedo = lerp(c, lerp(float3(0.05, 0.065, 0.075), c, _MinguoNight * 0.6), glow * step(IN.color.r, 0.95));
            o.Emission = c * glow * (0.03 + _MinguoNight * 1.5);
            o.Smoothness = _Smooth;
            o.Metallic = 0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
