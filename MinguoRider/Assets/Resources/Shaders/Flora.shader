Shader "Minguo/Flora"
{
    // 第二代樹木、灌木、石頭（電腦版）。x = 遮蔽、種類、材質層、擺動；種類 5 是鏤空的葉叢，其他是樹皮和石頭
    Properties { [NoScaleOffset] _LeafA ("Leaves", 2D) = "white" {} _Fade ("Fade distance", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard addshadow vertex:vert finalgbuffer:mark exclude_path:forward
        #pragma target 3.5
        #pragma multi_compile_instancing
        #include "UnityPBSLighting.cginc"
        #include "Surf.cginc"
        sampler2D _LeafA; float4 _LeafA_TexelSize; float _Fade;
        struct Input { float4 color : COLOR; float2 tc; float4 ex; float3 worldPos; float3 up; float fade; };
        void mark (Input IN, SurfaceOutputStandard o, inout half4 g0, inout half4 g1, inout half4 g2, inout half4 g3) { if (IN.ex.y > 2.5) g2.a = .33; }      // 告訴光照：葉子會透光
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o); UNITY_SETUP_INSTANCE_ID(v);
            float4 x = v.texcoord1; float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz, at = _Fade > 0 ? wp : float3(unity_ObjectToWorld._m03, 0, unity_ObjectToWorld._m23); float k = x.w, leaf = step(4.5, x.y * 255);
            float gust = .6 + .4 * sin(_Time.y * .37 + at.x * .02 + at.z * .03);
            float3 off = float3(sin(_Time.y * 1.3 + at.x * .35 + at.z * .2), 0, cos(_Time.y * 1.05 + at.z * .4)) * k * k * .13 * gust + leaf * k * .022 * gust * float3(sin(_Time.y * 4.3 + wp.x * 2.3 + wp.y * 1.7), sin(_Time.y * 3.7 + wp.z * 2.9), cos(_Time.y * 4.9 + wp.z * 2.1 + wp.y));
            v.vertex.xyz += mul((float3x3)unity_WorldToObject, off);
            o.tc = v.texcoord.xy; o.ex = float4(x.x, leaf * 5, floor(x.z * 255 + .5), 0); o.up = UnityObjectToWorldNormal(v.normal); o.fade = _Fade > 0 ? saturate((_Fade - distance(wp, _WorldSpaceCameraPos)) / 12) : 1;
        }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 c = GammaToLinearSpace(IN.color.rgb); float ao = IN.ex.x; o.Metallic = 0;
            if (IN.ex.y > 2.5)
            {
                float2 dx = ddx(IN.tc) * _LeafA_TexelSize.z, dy = ddy(IN.tc) * _LeafA_TexelSize.w; float mip = max(0, .5 * log2(max(dot(dx, dx), dot(dy, dy))));
                float4 t = tex2Dbias(_LeafA, float4(IN.tc, 0, -.4)); clip(t.a * (1 + mip * .28) * IN.fade - .42);
                float3 g = t.rgb * c; float2 seat = floor(IN.worldPos.xz * .09); float odd = frac(sin(dot(seat, float2(12.98, 78.23))) * 43758.5); g = lerp(dot(g, float3(.3, .6, .1)) * float3(1.07, 1, .80), g, .62) * lerp(float3(.84, .88, .90), float3(1.06, .98, .84), odd);      // 褪掉鮮綠，每一帶顏色略有不同
                g *= lerp(1, .72, saturate(distance(IN.worldPos, _WorldSpaceCameraPos) / 90 - .35) * (1 - step(.5, _Fade)));      // 遠處葉片少、縫隙看不見，補回陰影
                o.Albedo = g * lerp(.38, 1.05, ao); o.Smoothness = .24; o.Occlusion = lerp(.35, 1, ao); return;
            }
            float id = round(IN.ex.z); float3 a = UNITY_SAMPLE_TEX2DARRAY(_SurfA, float3(IN.tc, id)).rgb * 2.5, nr = UNITY_SAMPLE_TEX2DARRAY(_SurfN, float3(IN.tc, id)).rgb; float3 q = IN.worldPos; float big = n3(q * .7) * .6 + n3(q * 2.3) * .4;
            c *= a * lerp(.74, 1.2, big); float moss = saturate(IN.up.y * 1.3 - .25) * saturate(big * 2.6 - 1) * (id == 15 ? .55 : .3); c = lerp(c, float3(.075, .095, .035) * (.5 + a.g * .6), moss);
            o.Albedo = c * lerp(.4, 1, ao); o.Normal = normalize(float3((nr.xy * 2 - 1) * 1.2, 1)); o.Smoothness = saturate(1 - nr.z) * .6; o.Occlusion = ao;
        }
        ENDCG
    }
    FallBack Off
}
