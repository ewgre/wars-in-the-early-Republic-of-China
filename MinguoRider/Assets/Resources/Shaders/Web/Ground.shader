Shader "Minguo/Web/Ground"
{
    // 網頁版地面：每種材質只取樣一次，不算法線貼圖
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lit vertex:vert noforwardadd nolightmap
        #pragma target 3.5
        #include "Lit.cginc"
        UNITY_DECLARE_TEX2DARRAY(_Surf);
        struct Input { float4 color : COLOR; float4 wt; float3 lit; float3 worldPos; };
        half4 LightingLit(SurfaceOutput s, half3 l, half atten) { return half4(s.Albedo * _LightColor0.rgb * saturate(dot(s.Normal, l)) * atten * s.Gloss, 1); }
        void vert (inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.wt = v.texcoord; o.lit = v.texcoord1.xyz; }
        void surf (Input IN, inout SurfaceOutput o)
        {
            float2 p = IN.worldPos.xz; float g = UNITY_SAMPLE_TEX2DARRAY(_Surf, float3(p * .3, 13)).r, d = UNITY_SAMPLE_TEX2DARRAY(_Surf, float3(p * .28, 14)).r, r = UNITY_SAMPLE_TEX2DARRAY(_Surf, float3(p * .2, 15)).r, c = UNITY_SAMPLE_TEX2DARRAY(_Surf, float3(p * .5, 9)).r;
            float4 w = float4(saturate(1 - IN.wt.x - IN.wt.y - IN.wt.z), IN.wt.xyz); w *= .25 + float4(g, d * 1.1, r * 1.2, c); w *= w; w /= max(dot(w, 1), 1e-4);
            float s = dot(w, float4(g, d, r, c)), m = UNITY_SAMPLE_TEX2DARRAY(_Surf, float3(p * .012, 14)).r;
            float3 col = GammaToLinearSpace(IN.color.rgb) * (.12 + s * 1.85) * (.72 + m * .56);
            o.Albedo = col * lerp(1, lerp(float3(1.1, .98, .82), float3(.9, 1.03, .9), saturate(m * 2 - .5)), w.x * .8); o.Gloss = 1;
            if (IN.lit.z > -.5 && _LitOn > .5) { float2 uv = saturate(IN.lit.xy), e = saturate((.5 - abs(IN.lit.xy - .5)) * 14); float k = round(IN.lit.z); float2 q = lerp(1, LitMix(LITS(float3(uv, k)), LITS(float3(uv, k + 1))), e.x * e.y); o.Gloss = q.x; o.Albedo *= lerp(.42, 1, q.y); }
        }
        ENDCG
    }
    FallBack "Diffuse"
}