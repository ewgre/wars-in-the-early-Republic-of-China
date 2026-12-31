Shader "Minguo/UniformFine"
{
    // 電腦版高階軍服：布料換色＋斜紋布紋＋灰塵；_Pbr 的 B 是皮膚（1）與眼睛（.5），皮膚有毛孔、油光，並在法線緩衝標成皮膚讓光照透紅
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {} _BumpMap ("Normal", 2D) = "bump" {} _Pbr ("Metal/AO/Skin/Smooth", 2D) = "black" {} _Mask ("Mask", 2D) = "black" {} _Weave ("Weave", 2D) = "bump" {} _Pore ("Pore", 2D) = "bump" {} _Detail ("Detail", 2D) = "gray" {}
        _Cloth ("Cloth", Color) = (.4,.4,.4,1) _Accent ("Accent", Color) = (.6,.2,.2,1) _Rest ("Rest", Color) = (1,1,1,1) _Dust ("Dust", Color) = (.36,.29,.20,.6) _Canvas ("Canvas", Color) = (0,0,0,0)
        _WeaveK ("Weave tiling", Float) = 34 _PoreK ("Pore tiling", Float) = 46
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows finalgbuffer:mark
        #pragma target 3.5
        #pragma multi_compile_instancing
        sampler2D _MainTex, _BumpMap, _Pbr, _Mask, _Weave, _Pore, _Detail; fixed4 _Cloth, _Accent, _Rest, _Dust, _Canvas; float _WeaveK, _PoreK;
        struct Input { float2 uv_MainTex; float3 viewDir; float4 tint : COLOR; };
        void mark (Input IN, SurfaceOutputStandard o, inout half4 diffuse, inout half4 specSmooth, inout half4 normal, inout half4 emission)
        {
            float b = tex2D(_Pbr, IN.uv_MainTex).b; if (b > .75) normal.a = .67;
        }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float2 uv = IN.uv_MainTex; float3 c = tex2D(_MainTex, uv).rgb; float4 k = saturate(tex2D(_Mask, uv)), p = tex2D(_Pbr, uv); float3 m = k.rgb; float l = dot(c, float3(.3, .5, .2)), soft = saturate(m.r + m.g + m.b);
            float skin = saturate(p.b * 4 - 3), eye = saturate(1 - abs(p.b - .5) * 5) * (1 - soft), hard = saturate(1 - soft - skin - eye);
            float4 dt = tex2D(_Detail, uv * _WeaveK), dl = tex2D(_Detail, uv * 5.3); float pores = tex2D(_Detail, uv * _PoreK).b;
            float3 dye = lerp(dot(_Cloth.rgb, float3(.3, .5, .2)) * float3(1.10, 1, .86), _Cloth.rgb, .62) * lerp(.86, 1.10, dl.g), cloth = dye * max(l / .133, .30), acc = lerp(dot(_Accent.rgb, float3(.3, .5, .2)), _Accent.rgb, .72) * .85 * min(1.6, c.r / .32), wrap = lerp(c, dye * l / .12, .45), rest = lerp(c * _Rest.rgb, c, skin + eye);
            rest = lerp(rest, _Canvas.rgb * clamp(l / .06, .45, 1.7), _Canvas.a * (1 - IN.tint.r) * smoothstep(.17, .09, l) * smoothstep(1.35, 1.9, c.r / max(c.b, .004)) * hard);
            float3 n = UnpackNormal(tex2D(_BumpMap, uv)), w = UnpackNormal(tex2D(_Weave, uv * _WeaveK)), q = UnpackNormal(tex2D(_Pore, uv * _PoreK)); n = normalize(float3(n.xy + w.xy * .55 * soft + q.xy * .16 * skin, n.z));
            float d = saturate(k.a * 1.25 - .12 + (1 - p.g) * .18) * _Dust.a * lerp(.55, 1.25, dl.g) * (1 - eye) * (1 - skin * .55);
            float3 a = rest * saturate(1 - soft) + cloth * m.r + acc * m.g + wrap * m.b;
            a *= lerp(1, .72 + .46 * dt.r, soft) * lerp(1, .80 + .40 * dl.g, soft + hard * .6) * lerp(1, .90 + .16 * pores, skin);      // 線的明暗、褪色不均、毛孔
            float scr = dl.a * hard; a = lerp(a, a * 1.7 + .03, scr * .24); a = lerp(a, _Dust.rgb * (.55 + l), d);
            float rim = pow(1 - saturate(dot(normalize(IN.viewDir), n)), 3); a *= 1 + rim * .5 * soft;
            float sm = lerp(p.a * .8, .06, max(soft * .75, d)); sm = lerp(sm, p.a * lerp(.78, 1.12, pores) * lerp(.85, 1.1, dl.g) - d * .3, skin); sm = lerp(sm, .94, eye); sm += scr * .12 - (dl.g - .5) * .18 * hard;
            o.Albedo = saturate(a); o.Normal = n; o.Metallic = p.r * (1 - d); o.Occlusion = p.g; o.Smoothness = saturate(sm);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
