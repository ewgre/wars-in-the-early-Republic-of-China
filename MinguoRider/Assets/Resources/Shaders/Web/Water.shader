Shader "Minguo/Web/Water"
{
    // 網頁版水面：波紋法線、菲涅耳反射天空、太陽波光、船尾流與漣漪。_Lite = 1（手機）少算一層細波
    Properties { _Lite ("Lite", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "../Air.cginc"
            #include "../Ripple.cginc"
            float _Lite, _MinguoNight;
            struct a { float4 v : POSITION; float4 c : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float4 c : COLOR; float3 w : TEXCOORD0; };
            v2f vert (a i) { v2f o; o.pos = UnityObjectToClipPos(i.v); o.c = i.c; o.w = mul(unity_ObjectToWorld, i.v).xyz; return o; }
            float h2(float2 p) { p = frac(p * float2(.1031, .1130)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 7.13); }
            float n2(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(h2(i), h2(i + float2(1, 0)), f.x), lerp(h2(i + float2(0, 1)), h2(i + 1), f.x), f.y); }
            float Height(float2 p, float fine)
            {
                float t = _Time.y, h = sin(dot(p, float2(.16, .09)) + t * .9) * .16 + sin(dot(p, float2(-.23, .31)) + t * 1.2) * .08 + sin(dot(p, float2(.71, -.52)) + t * 1.7) * .035 * fine;
                h += (n2(p * .6 + t * float2(.35, .22)) - .5) * .24 * fine; if (_Lite < .5 && fine > .05) h += (n2(p * 1.9 - t * float2(.5, .36)) - .5) * .09 * fine;
                return h;
            }
            float4 frag (v2f i) : SV_Target
            {
                float3 v = i.w - _WorldSpaceCameraPos; float dist = length(v); v /= dist; float fine = saturate(1 - dist / 110), e = .16 + dist * .005; float2 p = i.w.xz, ex = float2(e, 0);
                float h0 = Height(p, fine); float2 g = float2(Height(p + ex, fine), Height(p + ex.yx, fine)) - h0;
                float2 w0 = Wake(p); g += float2(Wake(p + ex).x, Wake(p + ex.yx).x) - w0.x; if (_RainK > .01 && dist < 45) g += (float2(Rain(p + ex * .3), Rain(p + ex.yx * .3)) - Rain(p)) * 3;
                float3 n = normalize(float3(-g.x / e, 1.5, -g.y / e)); if (v.y > 0) n = -n;
                float3 r = reflect(v, n); r.y = abs(r.y); float nv = 1 - saturate(abs(dot(v, n))), f = nv * nv; f = .02 + .98 * f * f * nv; float far = saturate(dist / 200); f = lerp(f, min(f, .62), far);
                float3 body = GammaToLinearSpace(i.c.rgb) * saturate(_SkyHor.g * 1.4 + .08), l = _SunDir.xyz; float crest = saturate(h0 * 2 + .1 + w0.x * 1.5);
                body += body * _SkySun.rgb * crest * pow(saturate(dot(v, l)), 3) * 1.4;      // 逆光時浪尖透光
                float3 c = lerp(body, AirSky(r), f); float sp = saturate(dot(n, normalize(l - v))); c += _SkySun.rgb * pow(sp, lerp(90, 420, fine)) * lerp(1.1, 4.5, fine) * lerp(1, .3, _MinguoNight);
                float foam = saturate(w0.y); c = lerp(c, _SkyHor.rgb * .72 + _SkySun.rgb * .22, foam * .85);
                float a = max(max(lerp(.72, .97, f), i.c.a), foam);
                return float4(AirFog(c, i.w), a);
            }
            ENDCG
        }
    }
}
