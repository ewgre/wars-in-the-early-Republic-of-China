Shader "Minguo/UniformFine"
{
    // 電腦版高階軍服：在 Uniform 的規則上加斜紋布紋、絨毛邊光、灰塵（_Mask 的 A 是容易髒的地方）
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {} _BumpMap ("Normal", 2D) = "bump" {} _Pbr ("Metal/AO/Smooth", 2D) = "black" {} _Mask ("Mask", 2D) = "black" {} _Weave ("Weave", 2D) = "bump" {}
        _Cloth ("Cloth", Color) = (.4,.4,.4,1) _Accent ("Accent", Color) = (.6,.2,.2,1) _Rest ("Rest", Color) = (1,1,1,1) _Dust ("Dust", Color) = (.36,.29,.20,.6)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        #pragma multi_compile_instancing
        sampler2D _MainTex, _BumpMap, _Pbr, _Mask, _Weave; fixed4 _Cloth, _Accent, _Rest, _Dust;
        struct Input { float2 uv_MainTex; float3 viewDir; };
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float2 uv = IN.uv_MainTex; float3 c = tex2D(_MainTex, uv).rgb; float4 k = saturate(tex2D(_Mask, uv)), p = tex2D(_Pbr, uv); float3 m = k.rgb; float l = dot(c, float3(.3, .5, .2)), soft = saturate(m.r + m.g + m.b);
            float3 cloth = _Cloth.rgb * max(l / .133, .30), acc = _Accent.rgb * min(1.6, c.r / .32), wrap = lerp(c, _Cloth.rgb * l / .12, .45), rest = c * _Rest.rgb;
            float3 n = UnpackNormal(tex2D(_BumpMap, uv)), w = UnpackNormal(tex2D(_Weave, uv * 88)); n = normalize(float3(n.xy + w.xy * .45 * soft, n.z));
            float blot = tex2D(_Weave, uv * 3.1).b, d = saturate(k.a * 1.25 - .12 + (1 - p.g) * .18) * _Dust.a * lerp(.75, 1.1, blot);
            float3 a = rest * saturate(1 - m.r - m.g - m.b) + cloth * m.r + acc * m.g + wrap * m.b; a = lerp(a, _Dust.rgb * (.55 + l), d);
            float rim = pow(1 - saturate(dot(normalize(IN.viewDir), n)), 3); a *= 1 + rim * .55 * soft;
            o.Albedo = saturate(a); o.Normal = n; o.Metallic = p.r * (1 - d); o.Occlusion = p.g; o.Smoothness = lerp(p.a * .8, .06, max(soft * .7, d));
        }
        ENDCG
    }
    FallBack "Diffuse"
}
