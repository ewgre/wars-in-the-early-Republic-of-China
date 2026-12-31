Shader "Minguo/Film"
{
    // 後製：0 霧與體積光 1 時域反鋸齒 2 亮部 3 縮小 4 放大 5 沖印（曝光、光暈、電影色調、銳化）6 平均亮度
    Properties { _MainTex ("", 2D) = "white" {} }
    CGINCLUDE
    #pragma target 4.5
    #include "Cine.cginc"
    sampler2D _MainTex, _HdVol, _HdOld, _HdBloom, _HdLuma, _CameraMotionVectorsTexture; float4 _MainTex_TexelSize, _HdVol_TexelSize; UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
    float2 _HdJitter; float _HdFresh, _HdExpo, _HdAim, _HdDt;
    float3 T2(float2 uv) { return tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb; }
    float Lum(float3 c) { return dot(c, float3(.2126, .7152, .0722)); }
    float3 ToY(float3 c) { return float3(dot(c, float3(.25, .5, .25)), dot(c, float3(.5, 0, -.5)), dot(c, float3(-.25, .5, -.25))); }
    float3 FromY(float3 c) { return float3(c.x + c.y - c.z, c.x + c.z, c.x - c.y - c.z); }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex HdVert
            #pragma fragment frag
            float4 frag (hd_v2f i) : SV_Target
            {
                float3 c = T2(i.uv); float d01 = Linear01Depth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(i.uv, 0, 0)));
                if (d01 < .999) c = HdFog(c, _WorldSpaceCameraPos + HdRay(i.uv) * d01);
                float v = 0, w = 0, d = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(i.uv, 0, 0)));      // 體積光是半解析度，依深度放大才不會在邊緣漏光
                for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) { float2 uv = i.uv + float2(x, y) * _HdVol_TexelSize.xy; float q = 1 / (.05 + abs(LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv, 0, 0))) - d) / d); v += tex2Dlod(_HdVol, float4(uv, 0, 0)).r * q; w += q; }
                return float4(c + _SkySun.rgb * (v / w) * lerp(lerp(2.6, 3.2, _HdLook), .5, _MinguoNight), 1);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex HdVert
            #pragma fragment frag
            float3 Old(float2 uv)      // 銳利的雙三次取樣，移動時不會糊
            {
                float2 sz = _MainTex_TexelSize.zw, p = uv * sz, c = floor(p - .5) + .5, f = p - c, w0 = f * (-.5 + f * (1 - .5 * f)), w1 = 1 + f * f * (-2.5 + 1.5 * f), w2 = f * (.5 + f * (2 - 1.5 * f)), w3 = f * f * (-.5 + .5 * f), w12 = w1 + w2, u0 = (c - 1) / sz, u3 = (c + 2) / sz, u12 = (c + w2 / w12) / sz;
                float4 s = float4(tex2Dlod(_HdOld, float4(u12.x, u0.y, 0, 0)).rgb, 1) * (w12.x * w0.y) + float4(tex2Dlod(_HdOld, float4(u0.x, u12.y, 0, 0)).rgb, 1) * (w0.x * w12.y) + float4(tex2Dlod(_HdOld, float4(u12, 0, 0)).rgb, 1) * (w12.x * w12.y) + float4(tex2Dlod(_HdOld, float4(u3.x, u12.y, 0, 0)).rgb, 1) * (w3.x * w12.y) + float4(tex2Dlod(_HdOld, float4(u12.x, u3.y, 0, 0)).rgb, 1) * (w12.x * w3.y);
                return max(0, s.rgb / s.a);
            }
            float4 frag (hd_v2f i) : SV_Target
            {
                float2 e = _MainTex_TexelSize.xy, best = i.uv; float zb = 1e9; float3 m1 = 0, m2 = 0, c = 0; float wc = 0;
                for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++)
                {
                    float2 uv = i.uv + float2(x, y) * e; float z = Linear01Depth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv, 0, 0))); if (z < zb) { zb = z; best = uv; }
                    float3 s = T2(uv); s /= 1 + Lum(s); float3 k = ToY(s); m1 += k; m2 += k * k; float2 o = float2(x, y) - _HdJitter; float w = exp(-2.29 * dot(o, o)); c += k * w; wc += w;
                }
                c /= wc; m1 /= 9; float3 sd = sqrt(abs(m2 / 9 - m1 * m1)); float2 mv = tex2Dlod(_CameraMotionVectorsTexture, float4(best, 0, 0)).xy, was = i.uv - mv;
                float3 h = Old(was); h /= 1 + Lum(h); h = ToY(h); float3 lo = m1 - sd * 1.25, hi = m1 + sd * 1.25, mid = (lo + hi) / 2, ext = (hi - lo) / 2 + 1e-4, dl = h - mid; float a = max(abs(dl.x / ext.x), max(abs(dl.y / ext.y), abs(dl.z / ext.z))); if (a > 1) h = mid + dl / a;
                float k0 = _HdFresh > .5 || any(was < 0) || any(was > 1) ? 1 : lerp(.055, .16, saturate(length(mv * _MainTex_TexelSize.zw) / 24)); float3 r = max(0, FromY(lerp(h, c, k0))); return float4(r / max(1 - Lum(r), .02), 1);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex HdVert
            #pragma fragment frag
            float4 frag (hd_v2f i) : SV_Target
            {
                float2 e = _MainTex_TexelSize.xy; float3 s = 0; float w = 0;
                for (int k = 0; k < 4; k++) { float3 c = T2(i.uv + float2(k % 2 ? 1 : -1, k / 2 ? 1 : -1) * e); float q = 1 / (1 + Lum(c)); s += c * q; w += q; }      // 壓住單點閃爍
                s /= w; float l = Lum(s) * _HdExpo; return float4(min(s * smoothstep(.55, 1.9, l), 40), 1);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex HdVert
            #pragma fragment frag
            float4 frag (hd_v2f i) : SV_Target
            {
                float2 e = _MainTex_TexelSize.xy; float3 s = T2(i.uv) * 4; for (int k = 0; k < 4; k++) s += T2(i.uv + float2(k % 2 ? 1 : -1, k / 2 ? 1 : -1) * e); return float4(s / 8, 1);
            }
            ENDCG
        }
        Pass
        {
            Blend One One
            CGPROGRAM
            #pragma vertex HdVert
            #pragma fragment frag
            float4 frag (hd_v2f i) : SV_Target
            {
                float2 e = _MainTex_TexelSize.xy; float3 s = 0; for (int k = 0; k < 4; k++) s += T2(i.uv + float2(k % 2 ? .5 : -.5, k / 2 ? .5 : -.5) * e) * 2; s += T2(i.uv + float2(e.x, 0)) + T2(i.uv - float2(e.x, 0)) + T2(i.uv + float2(0, e.y)) + T2(i.uv - float2(0, e.y)); return float4(s / 12 * .82, 1);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex HdVert
            #pragma fragment frag
            float3 Aces(float3 c)
            {
                c = mul(float3x3(.59719, .35458, .04823, .07600, .90834, .01566, .02840, .13383, .83777), c); float3 a = c * (c + .0245786) - .000090537, b = c * (.983729 * c + .4329510) + .238081; c = a / b;
                return saturate(mul(float3x3(1.60475, -.53108, -.07367, -.10208, 1.10813, -.00605, -.00327, -.07276, 1.07602), c));
            }
            float4 frag (hd_v2f i) : SV_Target
            {
                float2 e = _MainTex_TexelSize.xy, q = i.uv - .5; float r2 = dot(q, q); float3 c;
                c = T2(i.uv); float3 n = T2(i.uv + float2(e.x, 0)) + T2(i.uv - float2(e.x, 0)) + T2(i.uv + float2(0, e.y)) + T2(i.uv - float2(0, e.y)); float3 k = c / (1 + Lum(c)), nk = n / 4 / (1 + Lum(n / 4)); k = clamp(k + (k - nk) * .55, 0, .97); c = k / max(1 - Lum(k), .03);      // 銳化
                if (_HdAim > .01) { float z = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(i.uv, 0, 0))), blur = saturate((r2 - .05) * 3) * _HdAim * .006; float3 b = 0; for (int t = 0; t < 12; t++) { float a = t * 2.39996; b += T2(i.uv + float2(cos(a) * .5625, sin(a)) * blur * sqrt((t + .5) / 12)); } c = lerp(c, b / 12, saturate(blur * 900)); }      // 瞄準時四周失焦
                c += tex2Dlod(_HdBloom, float4(i.uv, 0, 0)).rgb * lerp(.085, .06, _HdLook); c *= _HdExpo;
                c = Aces(c * 1.12); float l = Lum(c);
                c = lerp(c, lerp(l * float3(.93, 1, 1.08), c, .9), .75 * (1 - l)); c *= lerp(float3(1.02, 1, .965), float3(.93, .99, 1.09), _MinguoNight); c = lerp(l.xxx, c, lerp(1.16, 1.02, _HdLook)); c = .18 * pow(max(c, 0) / .18, lerp(1, 1.04, _HdLook));      // 暗部偏冷、亮部偏暖
                c *= 1 - smoothstep(.1, .62, r2) * lerp(.5, .42, _HdLook); c += (HdHash(i.uv * 913 + frac(_Time.y)) - .5) * lerp(.012, .02, _HdLook) * (1 - l);
                return float4(max(c, 0), 1);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex HdVert
            #pragma fragment frag
            float4 frag (hd_v2f i) : SV_Target
            {
                float s = 0; for (int x = 0; x < 8; x++) for (int y = 0; y < 8; y++) s += log(max(Lum(tex2Dlod(_HdBloom, float4((x + .5) / 8, (y + .5) / 8, 0, 0)).rgb), .002)); s = exp(s / 64); float old = tex2Dlod(_HdLuma, float4(.5, .5, 0, 0)).r; return _HdFresh > .5 || !(old > 0) ? s : lerp(old, s, 1 - exp(-_HdDt * 1.6));
            }
            ENDCG
        }
    }
}
