Shader "Minguo/Skin"
{
    // 皮膚、眼睛、頭髮共用。_Hair = 1 時只取貼圖的明暗，顏色由 _Color 決定
    Properties { _MainTex ("Albedo", 2D) = "white" {} _Color ("Color", Color) = (1,1,1,1) _Cut ("Cutoff", Float) = 0 _Hair ("Hair", Float) = 0 _Gloss ("Gloss", Float) = .3 }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Lit fullforwardshadows addshadow finalcolor:air nofog
        #pragma target 3.0
        #include "Air.cginc"
        sampler2D _MainTex; fixed4 _Color; float _Cut, _Hair, _Gloss;
        struct Input { float2 uv_MainTex; float face : VFACE; float3 worldPos; };
        void air (Input IN, SurfaceOutputStandard o, inout fixed4 c) { AIR(IN, o, c); }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float4 c = tex2D(_MainTex, IN.uv_MainTex); clip(c.a - _Cut); float3 w = float3(.3, .5, .2); float l = dot(c.rgb, w), m = dot(tex2Dlod(_MainTex, float4(IN.uv_MainTex, 0, 9)).rgb, w);
            o.Albedo = lerp(c.rgb, clamp(l / max(m, .004), .35, 1.9), _Hair) * _Color.rgb; o.Normal = float3(0, 0, IN.face > 0 ? 1 : -1); o.Smoothness = _Gloss; o.Metallic = 0; o.Occlusion = 1;
        }
        ENDCG
    }
    FallBack "Transparent/Cutout/Diffuse"
}