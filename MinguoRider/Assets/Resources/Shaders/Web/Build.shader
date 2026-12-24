Shader "Minguo/Web/Build"
{
    // 網頁版第二代建築：共用材質圖集＋模型裡烘好的明暗＋據點的烘焙光照。種類 1 窗紙 2 玻璃 3 燈籠 4 布
    Properties { _Tint ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lit vertex:vert noforwardadd nolightmap
        #pragma target 3.5
        #pragma multi_compile_instancing
        #include "Lit.cginc"
        UNITY_DECLARE_TEX2DARRAY(_SurfA); UNITY_DECLARE_TEX2DARRAY(_SurfN);
        struct Input { float4 color : COLOR; float2 tc; float4 ex; float3 worldPos; };
        float _MinguoNight; fixed4 _Tint;
        half4 LightingLit(SurfaceOutput s, half3 l, half atten) { return half4(s.Albedo * _LightColor0.rgb * saturate(dot(s.Normal, l)) * atten * s.Gloss, 1); }
        float h3(float3 p) { p = frac(p * .3183 + .1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o); UNITY_SETUP_INSTANCE_ID(v); float4 x = v.texcoord1; float kind = floor(x.y * 255 + .5); float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz, n = UnityObjectToWorldNormal(v.normal);
            if (kind == 4) v.vertex.xyz += v.normal * sin(_Time.y * 2.1 + wp.x * 1.3 + wp.z * .9 + wp.y * 1.7) * .035;
            float2 lit = LitAt(wp.xz + n.xz * .9); float low = saturate(1 - v.vertex.y / 5) * saturate(1 - n.y);      // 牆腳跟著地上的影子一起暗
            o.tc = v.texcoord.xy; o.ex = float4(x.x * lerp(1, lit.y, low * .7), kind + v.vertex.y * .001, floor(x.z * 255 + .5), lerp(1, lit.x, low));
        }
        void surf (Input IN, inout SurfaceOutput o)
        {
            float3 c = GammaToLinearSpace(IN.color.rgb) * _Tint.rgb; float ao = IN.ex.x, h = frac(IN.ex.y + .001) * 1000; int kind = (int)floor(IN.ex.y + .001); float id = round(IN.ex.z); o.Gloss = IN.ex.w;
            if (kind > 0 && kind < 4)
            {
                float lit = kind == 3 ? 1 : step(.34, h3(floor(IN.worldPos * float3(.42, .33, .42) + .5)));
                o.Albedo = (kind == 1 ? float3(.40, .34, .24) * .9 : kind == 2 ? float3(.05, .065, .075) : c * .55) * lerp(.45, 1, ao); o.Emission = kind == 3 ? c * (.05 + _MinguoNight * 1.6) : float3(1, .56, .22) * _MinguoNight * lit * .7; return;
            }
            float3 a = UNITY_SAMPLE_TEX2DARRAY(_SurfA, float3(IN.tc, id)).rgb * 2.5; float2 nr = UNITY_SAMPLE_TEX2DARRAY(_SurfN, float3(IN.tc, id)).xy; float3 q = IN.worldPos;
            float big = UNITY_SAMPLE_TEX2DARRAY(_SurfA, float3((q.xz + q.y * .7) * .045, 8)).g * 1.6;
            c *= a * lerp(.78, 1.16, saturate(big)); c = lerp(c, float3(.10, .077, .048) * (.6 + a.r * .4), saturate(1 - h / (.4 + big * .8)) * .55 * (kind == 4 ? 0 : 1));
            o.Albedo = c * lerp(.36, 1.04, smoothstep(.08, .95, ao)); o.Normal = normalize(float3((nr * 2 - 1) * (id < 1.5 ? .6 : 1.1), 1));
        }
        ENDCG
    }
    FallBack "Diffuse"
}