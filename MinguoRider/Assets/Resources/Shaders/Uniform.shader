Shader "Minguo/Uniform"
{
    // 軍服：同一套貼圖，依遮罩換成各派顏色。_Mask：R 布料、G 識別色（臂章、領章、帽圈）、B 綁腿
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {} _BumpMap ("Normal", 2D) = "bump" {} _Pbr ("Metal/AO/Smooth", 2D) = "black" {} _Mask ("Mask", 2D) = "black" {}
        _Cloth ("Cloth", Color) = (.4,.4,.4,1) _Accent ("Accent", Color) = (.6,.2,.2,1) _Rest ("Rest", Color) = (1,1,1,1) _Dye ("Dye", Float) = 0 _Wash ("Wash", Float) = 0 _Canvas ("Canvas", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lit fullforwardshadows finalcolor:air nofog
        #pragma target 3.0
        #pragma multi_compile_instancing
        #include "Air.cginc"
        sampler2D _MainTex, _BumpMap, _Pbr, _Mask; fixed4 _Cloth, _Accent, _Rest, _Canvas; float _Dye, _Wash;      // _Dye：整件染色，只留明暗，縫線和扣子不會變成一點一點的雜色
        struct Input { float2 uv_MainTex; float4 tint : COLOR; float3 worldPos; };
        void air (Input IN, SurfaceOutputStandard o, inout fixed4 c) { AIR(IN, o, c); }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 c = tex2D(_MainTex, IN.uv_MainTex).rgb, m = saturate(tex2D(_Mask, IN.uv_MainTex).rgb); float4 p = tex2D(_Pbr, IN.uv_MainTex); float l = dot(c, float3(.3, .5, .2));
            float3 cloth = _Cloth.rgb * max(l / .133, .55), acc = _Accent.rgb * min(1.6, c.r / .32), wrap = lerp(c, _Cloth.rgb * l / .12, .45), rest = lerp(c, float3(.0144, .0222, .0482) * min(1.6, l / .0251), _Dye) * _Rest.rgb;
            rest = lerp(rest, _Canvas.rgb * clamp(l / .06, .45, 1.7), _Canvas.a * (1 - IN.tint.r) * smoothstep(.17, .09, l) * smoothstep(1.35, 1.9, c.r / max(c.b, .004)));
            rest = lerp(rest, dot(rest, float3(.3, .5, .2)) * float3(1.16, .98, .78), _Wash);
            o.Albedo = saturate(rest * saturate(1 - m.r - m.g - m.b) + cloth * m.r + acc * m.g + wrap * m.b); o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex)); o.Metallic = p.r; o.Occlusion = p.g; o.Smoothness = p.a * .8;
        }
        ENDCG
    }
    FallBack "Diffuse"
}