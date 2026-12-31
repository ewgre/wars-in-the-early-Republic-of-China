Shader "Minguo/Water"
{
    // 高畫質海面與河水：折射、隨深度變色、畫面空間反射、太陽波光、岸邊浪花。自己合成底圖，所以不用混色
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Cine.cginc"
            #include "Ripple.cginc"
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture); sampler2D _HdOpaque; float4x4 _HdView, _HdProj; float _HdSsrOff;
            struct a { float4 v : POSITION; float4 c : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float4 c : COLOR; float3 w : TEXCOORD0; float4 s : TEXCOORD1; };
            v2f vert (a i) { v2f o; o.pos = UnityObjectToClipPos(i.v); o.c = i.c; o.w = mul(unity_ObjectToWorld, i.v).xyz; o.s = ComputeScreenPos(o.pos); return o; }
            float Eye(float2 uv) { return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv, 0, 0))); }

            // 長浪加上兩層細波，遠處收掉細波避免閃爍
            float Height(float2 p, float fine)
            {
                float t = _Time.y, h = sin(dot(p, float2(.16, .09)) + t * .9) * .20 + sin(dot(p, float2(-.11, .23)) + t * 1.15) * .13;
                h += (HdVal(p * .55 + t * float2(.35, .22)) - .5) * .34 + (HdVal(p * 1.3 - t * float2(.42, .3)) - .5) * .17 * fine;
                return h + (HdVal(p * 3.4 + t * float2(.7, -.6)) - .5) * .06 * fine;
            }
            float3 SkyAt(float3 d)
            {
                float3 c = lerp(_SkyHor.rgb, _SkyTop.rgb, pow(saturate(d.y), .55)); float2 p = _WorldSpaceCameraPos.xz + d.xz * (900 / max(d.y, .08));
                return lerp(c, _SkyHor.rgb * 1.1 + _SkySun.rgb * .12, HdCover(p) * .6 * saturate(d.y * 6));
            }
            float4 frag (v2f i) : SV_Target
            {
                float2 uv = i.s.xy / i.s.w; float3 v = i.w - _WorldSpaceCameraPos; float dist = length(v); v /= dist;
                float fine = saturate(1 - dist / 140), e = .12 + dist * .004, h0 = Height(i.w.xz, fine);
                float2 g = float2(Height(i.w.xz + float2(e, 0), fine) - h0, Height(i.w.xz + float2(0, e), fine) - h0) / e;
                float2 wk = Wake(i.w.xz); g += (float2(Wake(i.w.xz + float2(e, 0)).x, Wake(i.w.xz + float2(0, e)).x) - wk.x) / e; h0 += wk.x;      // 船尾流與漣漪
                if (_RainK > .01 && dist < 60) g += (float2(Rain(i.w.xz + float2(.03, 0)), Rain(i.w.xz + float2(0, .03))) - Rain(i.w.xz)) / .03;
                float3 n = normalize(float3(-g.x, 1 / (.55 + fine * .45), -g.y)); if (v.y > 0) n = -n;

                // 折射：偏移後若取到水面前方的東西就退回原位
                float ez = i.s.w; float2 ru = uv + n.xz * .035 * saturate(3 / dist + .15); if (Eye(ru) < ez) ru = uv;
                float thick = max(Eye(ru) - ez, 0), column = thick * max(abs(v.y), .06);
                float3 body = GammaToLinearSpace(i.c.rgb) * saturate(_SkyHor.g * 1.3 + .06), under = tex2Dlod(_HdOpaque, float4(ru, 0, 0)).rgb;
                float3 T = exp(-column * float3(1.1, .42, .3)); float3 c = lerp(body, under, T * saturate(1.15 - i.c.a * .6));
                float crest = saturate(h0 * 1.6 + .1); c += body * _SkySun.rgb * crest * pow(saturate(dot(v, normalize(_SunDir.xyz))), 3) * 1.2;      // 浪尖透光

                // 反射：沿反射方向在深度圖上找，找不到就用天空
                float3 r = reflect(v, n); r.y = abs(r.y) + .01; r = normalize(r); float3 sky = SkyAt(r), refl = sky; float j = HdNoise(i.pos.xy), last = 0;
                [loop] for (int k = 0; k < 28; k++)
                {
                    float q = (k + j + .3) / 28, t = q * q * 220; float4 vp = mul(_HdView, float4(i.w + r * t, 1)), cp = mul(_HdProj, vp); if (cp.w <= .1 || _HdSsrOff > .5) break;
                    float2 su = cp.xy / cp.w * .5 + .5; if (any(su < 0) || any(su > 1)) break; float dz = -vp.z - Eye(su);
                    if (dz > 0 && dz < (t - last) * 1.6 + .4)
                    {
                        float lo = last, hi = t;
                        [loop] for (int b = 0; b < 5; b++) { float mid = (lo + hi) * .5; float4 mv = mul(_HdView, float4(i.w + r * mid, 1)), mc = mul(_HdProj, mv); su = mc.xy / mc.w * .5 + .5; if (-mv.z > Eye(su)) hi = mid; else lo = mid; }
                        float2 m = smoothstep(0, .1, su) * smoothstep(0, .1, 1 - su); refl = lerp(sky, tex2Dlod(_HdOpaque, float4(su, 0, 0)).rgb, m.x * m.y); break;
                    }
                    last = t;
                }
                float f = .02 + .98 * pow(1 - saturate(abs(dot(v, n))), 5); c = lerp(c, refl, saturate(f));

                float3 l = normalize(_SunDir.xyz), hv = normalize(l - v); float sp = pow(saturate(dot(n, hv)), lerp(220, 900, fine)); c += _SkySun.rgb * sp * lerp(3, 11, fine) * (1 - HdCover(i.w.xz + l.xz * 900 / max(l.y, .12)) * .8) * lerp(1, .25, _MinguoNight);

                // 岸邊與船身旁的浪花
                float edge = saturate(1 - max(Eye(uv) - ez, 0) * max(abs(v.y), .06) / .30), fn = HdFbm(i.w.xz * 1.4 + _Time.y * .16), wave = sin(edge * 9 - _Time.y * 1.6) * .5 + .5;
                float foam = saturate(edge * 1.5 - fn * 1.1 + wave * edge * .35) * saturate(1.4 - dist / 160); foam = max(foam, saturate(wk.y * 1.5 - fn * .55)); c = lerp(c, (_SkyHor.rgb * .75 + _SkySun.rgb * .3) * .85, saturate(foam) * .62);
                return float4(HdFog(max(c, 0), i.w), 1);
            }
            ENDCG
        }
    }
}
