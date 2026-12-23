Shader "Minguo/Ground"
{
    // 地面：頂點色是底色，第一組 UV 是泥土、岩石、石板的比例，其餘是草地
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.5
        UNITY_DECLARE_TEX2DARRAY(_Surf);
        struct Input { float4 color : COLOR; float4 wt; float3 worldPos; };
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.wt = v.texcoord; v.tangent = float4(1, 0, 0, -1);
        }
        float4 S(float2 p, float id)      // 兩種比例、不同角度疊在一起，避免看出重複
        {
            float2 r = float2(p.x * .8 - p.y * .6, p.x * .6 + p.y * .8);
            return UNITY_SAMPLE_TEX2DARRAY(_Surf, float3(p, id)) * .62 + UNITY_SAMPLE_TEX2DARRAY(_Surf, float3(r * .23, id)) * .38;
        }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float2 p = IN.worldPos.xz;
            float4 g = S(p * .3, 13), d = S(p * .28, 14), r = S(p * .2, 15), c = UNITY_SAMPLE_TEX2DARRAY(_Surf, float3(p * .5, 9));
            float4 w = float4(saturate(1 - IN.wt.x - IN.wt.y - IN.wt.z), IN.wt.xyz);
            w *= .25 + float4(g.r, d.r * 1.1, r.r * 1.2, c.r); w = pow(max(w, 0), 2.2); w /= dot(w, 1);
            float4 s = g * w.x + d * w.y + r * w.z + c * w.w;
            float m = UNITY_SAMPLE_TEX2DARRAY(_Surf, float3(p * .012, 14)).r;
            float3 col = GammaToLinearSpace(IN.color.rgb) * (.12 + s.r * 1.85) * (.72 + m * .56);
            col *= lerp(1, lerp(float3(1.1, .98, .82), float3(.9, 1.03, .9), saturate(m * 2 - .5)), w.x * .8);
            o.Albedo = col;
            float2 n = s.yz * 2 - 1; o.Normal = normalize(float3(n * .8, 1));
            o.Smoothness = s.a; o.Metallic = 0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
