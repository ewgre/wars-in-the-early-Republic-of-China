Shader "Minguo/FolkHead"
{
    // 平民的頭：皮膚、眼睛、頭髮、眉毛和鬍子合成一張圖。頂點色 r：0 皮膚、0.5 眼睛、1 毛髮
    Properties { _MainTex ("Albedo", 2D) = "white" {} _Skin ("Skin", Color) = (1,1,1,1) _Hair ("Hair", Color) = (.08,.07,.06,1) }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Lit fullforwardshadows addshadow finalcolor:air nofog
        #pragma target 3.0
        #include "Air.cginc"
        sampler2D _MainTex; fixed4 _Skin, _Hair;
        struct Input { float2 uv_MainTex; float4 color : COLOR; float face : VFACE; float3 worldPos; };
        void air (Input IN, SurfaceOutputStandard o, inout fixed4 c) { AIR(IN, o, c); }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float4 c = tex2D(_MainTex, IN.uv_MainTex); float hair = step(.75, IN.color.r), eye = step(.25, IN.color.r) * (1 - hair); clip(c.a - .34 * hair);
            float3 skin = c.rgb * _Skin.rgb; float l = LinearToGammaSpace(c.rgb).g * 2; o.Albedo = lerp(lerp(skin, c.rgb, eye), _Hair.rgb * l, hair);
            o.Normal = float3(0, 0, IN.face > 0 ? 1 : -1); o.Smoothness = lerp(lerp(.32, .8, eye), .4, hair); o.Metallic = 0; o.Occlusion = 1;
        }
        ENDCG
    }
    FallBack "Transparent/Cutout/Diffuse"
}
