Shader "Minguo/Stone"
{
    // 高畫質石牆：視差凹凸、大片色差、牆腳泥汙、垛口往下的雨痕。_MainTex 的 alpha 是高度
    Properties { _MainTex ("Albedo+Height", 2D) = "white" {} _BumpMap ("Normal", 2D) = "bump" {} _Tint ("Tint", Color) = (1,1,1,1) _Depth ("Depth", Float) = .03 _Top ("Top", Float) = 5.3 _Rel ("Height in uv2", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.5
        #pragma multi_compile_instancing
        sampler2D _MainTex, _BumpMap; float _Depth, _Top, _Rel; fixed4 _Tint;
        struct Input { float2 uv_MainTex; float3 viewDir; float3 worldPos; float3 lp; float up; };
        void vert (inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.lp = v.vertex.xyz; if (_Rel > .5) o.lp.y = v.texcoord1.y; o.up = UnityObjectToWorldNormal(v.normal).y; }
        float h3(float3 p) { p = frac(p * .3183 + .1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
        float n3(float3 x)
        {
            float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
            return lerp(lerp(lerp(h3(i), h3(i + float3(1,0,0)), f.x), lerp(h3(i + float3(0,1,0)), h3(i + float3(1,1,0)), f.x), f.y),
                        lerp(lerp(h3(i + float3(0,0,1)), h3(i + float3(1,0,1)), f.x), lerp(h3(i + float3(0,1,1)), h3(i + float3(1,1,1)), f.x), f.y), f.z);
        }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float2 uv = IN.uv_MainTex, dx = ddx(uv), dy = ddy(uv); float dist = distance(IN.worldPos, _WorldSpaceCameraPos), k = saturate(1 - dist / 45);
            if (k > .01)
            {
                float3 v = normalize(IN.viewDir); float2 st = v.xy / max(v.z, .28) * _Depth * k / 10; float h = 1, s = tex2Dgrad(_MainTex, uv, dx, dy).a; float2 pu = uv; float ps = s, ph = 1;
                [loop] for (int i = 0; i < 10; i++) { if (s >= h) break; pu = uv; ps = s; ph = h; h -= .1; uv -= st; s = tex2Dgrad(_MainTex, uv, dx, dy).a; }
                float a = ph - ps, b = s - h; uv = lerp(pu, uv, saturate(a / max(a + b, 1e-4)));
            }
            fixed4 c = tex2Dgrad(_MainTex, uv, dx, dy); float3 q = IN.worldPos; float big = n3(q * .22) * .6 + n3(q * .9) * .4;
            float3 col = c.rgb * _Tint.rgb * lerp(.72, 1.22, big); col = lerp(col, col * float3(.92, 1.0, .86), saturate(n3(q * .35 + 9) * 2 - 1));
            float n = n3(q * float3(2.4, .35, 2.4)) * .65 + n3(q * float3(7, .8, 7)) * .35, wall = saturate(1 - abs(IN.up) * 1.4);
            float run = smoothstep(.46, .78, n) * saturate((IN.lp.y - _Top + 3.6) / 3.6) * step(IN.lp.y, _Top + .1) * wall; col *= lerp(1, float3(.42, .40, .37), run * .75);
            float mud = saturate(1 - IN.lp.y / (.7 + big * 1.5)); col = lerp(col, float3(.105, .078, .045), mud * .62);
            float moss = saturate(n3(q * 1.3 + 4) * 1.8 - .85) * saturate(1.6 - IN.lp.y * .45) + saturate(IN.up) * saturate(n3(q * 2.1) * 2 - .9) * .7; col = lerp(col, float3(.085, .105, .035), saturate(moss) * .45);
            o.Albedo = col; o.Normal = UnpackScaleNormal(tex2Dgrad(_BumpMap, uv, dx, dy), 1.25); o.Smoothness = .10 + run * .12; o.Occlusion = lerp(.55, 1, saturate(c.a * 2.2)); o.Metallic = 0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}