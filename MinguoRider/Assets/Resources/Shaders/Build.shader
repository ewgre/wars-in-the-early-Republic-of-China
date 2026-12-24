Shader "Minguo/Build"
{
    // 第二代建築與街道擺設：一次取樣的實拍材質。x = 遮蔽、種類、材質層；種類 1 窗紙 2 玻璃 3 燈籠 4 會飄的布
    Properties { _Tint ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
        #pragma target 3.5
        #pragma multi_compile_instancing
        #include "Surf.cginc"
        struct Input { float4 color : COLOR; float2 tc; float4 ex; float3 worldPos; float3 up; float h; };
        float _MinguoNight;
        fixed4 _Tint;
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o); UNITY_SETUP_INSTANCE_ID(v);
            float4 x = v.texcoord1; float kind = floor(x.y * 255 + .5);
            float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
            if (kind == 4) { float a = sin(_Time.y * 2.1 + wp.x * 1.3 + wp.z * .9 + wp.y * 1.7) * .035 + sin(_Time.y * 5.3 + wp.x * 3 + wp.y * 4) * .012; v.vertex.xyz += v.normal * a; }
            o.tc = v.texcoord.xy; o.ex = float4(x.x, kind, floor(x.z * 255 + .5), 0); o.h = v.vertex.y; o.up = UnityObjectToWorldNormal(v.normal);
        }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 c = GammaToLinearSpace(IN.color.rgb) * _Tint.rgb; float ao = IN.ex.x; int kind = (int)round(IN.ex.y); float id = round(IN.ex.z);
            if (kind > 0 && kind < 4)
            {
                float3 cell = floor(IN.worldPos * float3(.42, .33, .42) + .5); float lit = kind == 3 ? 1 : step(.34, h3(cell)) * (.55 + .45 * h3(cell + 7));      // 不是每一戶都點燈
                float n = n3(IN.worldPos * 3) * .5 + n3(IN.worldPos * 14) * .5;
                float3 day = kind == 1 ? float3(.40, .34, .24) * (.6 + n * .6) : kind == 2 ? float3(.035, .045, .05) * (.7 + n * .6) : c * .55;
                o.Albedo = day * lerp(.45, 1, ao); o.Emission = (kind == 3 ? c * (.05 + _MinguoNight * 1.6) : float3(1, .56, .22) * (kind == 1 ? .75 : .9) * _MinguoNight * lit * (.6 + n * .5)); o.Smoothness = kind == 2 ? .82 : .15; o.Metallic = 0; o.Occlusion = ao; return;
            }
            float3 a = UNITY_SAMPLE_TEX2DARRAY(_SurfA, float3(IN.tc, id)).rgb * 2.5, nr = UNITY_SAMPLE_TEX2DARRAY(_SurfN, float3(IN.tc, id)).rgb;
            c *= a; float3 q = IN.worldPos; float big = n3(q * .4) * .6 + n3(q * 1.7) * .4, wall = saturate(1 - abs(IN.up.y) * 1.5), top = saturate(IN.up.y);
            c *= lerp(.76, 1.2, big);
            float run = smoothstep(.5, .82, n3(q * float3(2.8, .3, 2.8)) * .65 + n3(q * float3(9, .9, 9)) * .35) * wall; c *= lerp(1, float3(.55, .52, .47), run * .55);      // 雨水流過的痕跡
            float mud = saturate(1 - IN.h / (.35 + big * .9)); c = lerp(c, float3(.10, .077, .048) * (.6 + a.r * .4), mud * .6 * (kind == 4 ? 0 : 1));
            float dust = top * saturate(n3(q * 1.1 + 3) * 1.6 - .45); c = lerp(c, c * float3(.8, .86, .62) + float3(.012, .014, .003), dust * .7);
            float cav = lerp(.42, 1, smoothstep(.1, .95, ao)); o.Albedo = c * cav;
            o.Normal = normalize(float3((nr.xy * 2 - 1) * (id == 0 || id == 1 ? .6 : 1.15), 1));
            o.Smoothness = saturate((1 - nr.z) * (id == 5 || id == 31 ? 1.1 : .85)) * (1 - mud * .6); o.Metallic = id == 4 ? .55 : 0; o.Occlusion = ao;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
