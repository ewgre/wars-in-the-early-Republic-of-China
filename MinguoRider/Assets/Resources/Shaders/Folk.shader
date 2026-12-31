Shader "Minguo/Folk"
{
    // 平民的衣服：顏色由部位決定，皺褶用主角衣服烘好的貼圖，再疊一層實拍布紋。頂點色 r = 原圖亮度（0 表示新裁的布）、g = 遮蔽、a = 部位
    Properties { _Weave ("Fabric pattern", Float) = 0  _MainTex ("Albedo", 2D) = "white" {} _BumpMap ("Normal", 2D) = "bump" {} _C1 ("Main", Color) = (.2,.25,.35,1) _C2 ("Lower", Color) = (.1,.1,.1,1) _C3 ("Trim", Color) = (.4,.1,.1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Lit fullforwardshadows addshadow vertex:vert finalcolor:air nofog
        #pragma target 3.5
        #include "Surf.cginc"
        #include "Air.cginc"
        sampler2D _MainTex, _BumpMap; float _Weave; fixed4 _C1, _C2, _C3;
        struct Input { float2 tc; float2 me; float4 col; float face : VFACE; float3 worldPos; };
        void air (Input IN, SurfaceOutputStandard o, inout fixed4 c) { AIR(IN, o, c); }
        void vert (inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.tc = v.texcoord.xy; o.me = v.texcoord1.xy; o.col = v.color; }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            int k = (int)floor(IN.col.a * 8); float base = IN.col.r / 4; float3 t = k == 0 ? _C1.rgb : k == 1 ? _C2.rgb : k == 2 ? _C3.rgb : k == 3 ? float3(.36, .25, .10) : k == 4 ? float3(.018, .017, .017) : k == 5 ? float3(.50, .46, .38) : k == 6 ? float3(.10, .045, .02) : float3(.55, .36, .10); if (k < 3) t = lerp(dot(t, float3(.3, .55, .15)) * float3(1.10, 1, .84), t, .66);      // 洗舊的布，不要鮮豔
            float id = k == 3 ? 11 : k == 4 || k == 6 ? 3 : 1, s = k == 3 ? 2.2 : k == 7 ? 1 : 3.4; float3 a = UNITY_SAMPLE_TEX2DARRAY(_SurfA, float3(IN.me * s, id)).rgb * 2.5, n = UNITY_SAMPLE_TEX2DARRAY(_SurfN, float3(IN.me * s, id)).rgb;
            float has = step(.003, base); float l = lerp(1, clamp(dot(tex2D(_MainTex, IN.tc).rgb, float3(.3, .59, .11)) / max(base, .003), .3, 1.7), has); float3 nb = lerp(float3(0, 0, 1), UnpackNormal(tex2D(_BumpMap, IN.tc)), has);
            float dirt = n3(float3(IN.me * 5, k)) * .72 + saturate(a.g) * .28; float grey = dot(a, .333);
            o.Albedo = t * l * lerp(1, grey, k == 3 ? 1 : .75) * lerp(.80, 1.12, dirt) * lerp(.35, 1, IN.col.g); o.Normal = normalize(float3(nb.xy * .86 + (n.xy * 2 - 1) * .32, nb.z)) * float3(1, 1, IN.face > 0 ? 1 : -1);

            // 以衣片原始公尺座標織出暗紋，遠處依像素覆蓋寬度淡出。
            float2 uv = IN.me * 28;
            float2 fw = max(fwidth(uv), .001);
            float2 stripe = (1-smoothstep(.025, .065+fw, abs(frac(uv)-.5))) * (1-smoothstep(.12,.42,fw));
            if(k==0 || k==1 || k==2 || k==5) {
                float yarn = _Weave > 1.5 ? stripe.x : _Weave > .5 ? max(stripe.x,stripe.y) : 0;
                float fade = smoothstep(.48,.92,dirt);
                float wear = _Weave < .5 ? .20 : .08;
                float3 dye = lerp(o.Albedo, float3(.19,.155,.115), wear*fade);
                o.Albedo = lerp(dye, float3(.38,.32,.24), yarn*(k==0?.115:.038));

            }
            o.Smoothness = k == 4 || k == 6 ? .32 : k == 7 ? .52 : lerp(.11,.20,dirt); o.Metallic = k == 7 ? .8 : 0; o.Occlusion = lerp(.6, 1, IN.col.g);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
