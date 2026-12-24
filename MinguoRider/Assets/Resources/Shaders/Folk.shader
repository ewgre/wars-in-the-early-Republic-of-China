Shader "Minguo/Folk"
{
    // 平民的衣服：顏色由部位決定，皺褶用主角衣服烘好的貼圖，再疊一層實拍布紋。頂點色 r = 原圖亮度（0 表示新裁的布）、g = 遮蔽、a = 部位
    Properties { _MainTex ("Albedo", 2D) = "white" {} _BumpMap ("Normal", 2D) = "bump" {} _C1 ("Main", Color) = (.2,.25,.35,1) _C2 ("Lower", Color) = (.1,.1,.1,1) _C3 ("Trim", Color) = (.4,.1,.1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
        #pragma target 3.5
        #include "Surf.cginc"
        sampler2D _MainTex, _BumpMap; fixed4 _C1, _C2, _C3;
        struct Input { float2 tc; float2 me; float4 col; float face : VFACE; };
        void vert (inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.tc = v.texcoord.xy; o.me = v.texcoord1.xy; o.col = v.color; }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            int k = (int)floor(IN.col.a * 8); float base = IN.col.r / 4; float3 t = k == 0 ? _C1.rgb : k == 1 ? _C2.rgb : k == 2 ? _C3.rgb : k == 3 ? float3(.36, .25, .10) : k == 4 ? float3(.018, .017, .017) : k == 5 ? float3(.50, .46, .38) : k == 6 ? float3(.10, .045, .02) : float3(.55, .36, .10);
            float id = k == 3 ? 11 : k == 4 || k == 6 ? 3 : 1, s = k == 3 ? 2.2 : k == 7 ? 1 : 3.4; float3 a = UNITY_SAMPLE_TEX2DARRAY(_SurfA, float3(IN.me * s, id)).rgb * 2.5, n = UNITY_SAMPLE_TEX2DARRAY(_SurfN, float3(IN.me * s, id)).rgb;
            float has = step(.003, base); float l = lerp(1, clamp(dot(tex2D(_MainTex, IN.tc).rgb, float3(.3, .59, .11)) / max(base, .003), .3, 1.7), has); float3 nb = lerp(float3(0, 0, 1), UnpackNormal(tex2D(_BumpMap, IN.tc)), has);
            float dirt = n3(float3(IN.me * 5, k)) * .6 + n3(float3(IN.me * 17, k)) * .4; float grey = dot(a, .333);
            o.Albedo = t * l * lerp(1, grey, k == 3 ? 1 : .75) * lerp(.80, 1.12, dirt) * lerp(.35, 1, IN.col.g); o.Normal = normalize(float3(nb.xy * 1.25 + (n.xy * 2 - 1) * .55, nb.z)) * float3(1, 1, IN.face > 0 ? 1 : -1);
            o.Smoothness = k == 4 || k == 6 ? .42 : k == 7 ? .6 : .13; o.Metallic = k == 7 ? .8 : 0; o.Occlusion = lerp(.6, 1, IN.col.g);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
