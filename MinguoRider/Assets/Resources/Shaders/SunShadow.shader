Shader "Minguo/SunShadow"
{
    // 0 柔和陰影（越遠離遮蔽物越模糊）＋貼地接觸陰影＋雲影；1 體積光；2 複製陰影圖
    Properties { _MainTex ("", 2D) = "white" {} }
    CGINCLUDE
    #pragma target 4.5
    #include "Cine.cginc"
    UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
    Texture2D _HdCascades; SamplerState sampler_point_clamp, sampler_linear_clamp; float4 _HdCascades_TexelSize; float4x4 _HdView, _HdProj; float _HdShadowDist;

    float4 Cascade(float3 wp)
    {
        float3 a = wp - unity_ShadowSplitSpheres[0].xyz, b = wp - unity_ShadowSplitSpheres[1].xyz, c = wp - unity_ShadowSplitSpheres[2].xyz, d = wp - unity_ShadowSplitSpheres[3].xyz;
        float4 w = float4(float4(dot(a, a), dot(b, b), dot(c, c), dot(d, d)) < unity_ShadowSplitSqRadii); w.yzw = saturate(w.yzw - w.xyz); return w;
    }
    float3 ShadowPos(float3 wp, float4 w) { return mul(unity_WorldToShadow[0], float4(wp, 1)).xyz * w.x + mul(unity_WorldToShadow[1], float4(wp, 1)).xyz * w.y + mul(unity_WorldToShadow[2], float4(wp, 1)).xyz * w.z + mul(unity_WorldToShadow[3], float4(wp, 1)).xyz * w.w; }
    float Raw(float2 uv) { return _HdCascades.SampleLevel(sampler_point_clamp, uv, 0).r; }
    // 1 表示照得到
    float Lit(float2 uv, float z)
    {
        #if defined(UNITY_REVERSED_Z)
        return Raw(uv) <= z ? 1 : 0;
        #else
        return Raw(uv) >= z ? 1 : 0;
        #endif
    }
    static const float2 Disk[16] = { float2(-.94, -.40), float2(.95, -.77), float2(-.09, -.93), float2(.34, .29), float2(-.92, .46), float2(-.82, -.88), float2(-.38, .28), float2(.97, .76), float2(.44, -.98), float2(.54, -.47), float2(-.26, -.42), float2(.79, .19), float2(-.24, 1), float2(-.81, .91), float2(.2, .79), float2(.14, -.14) };
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex HdFull
            #pragma fragment frag
            float4 frag (hd_v2f i) : SV_Target
            {
                float raw = SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(i.uv, 0, 0)), d01 = Linear01Depth(raw); if (d01 > .999) return 1;
                float3 ray = HdRay(i.uv), wp = _WorldSpaceCameraPos + ray * d01; float dist = length(wp - _WorldSpaceCameraPos), noise = HdNoise(i.pos.xy), s = 1;
                float4 w = Cascade(wp);
                if (dot(w, 1) > .5)
                {
                    float3 sp = ShadowPos(wp, w); float grow = dot(w, float4(1, .5, .22, .1)), a = noise * 6.2832; float2x2 R = float2x2(cos(a), -sin(a), sin(a), cos(a));
                    float wide = .0024 * grow, block = 0, cnt = 0;
                    [loop] for (int k = 0; k < 12; k++) { float z = Raw(sp.xy + mul(R, Disk[k]) * wide);
                        #if defined(UNITY_REVERSED_Z)
                        bool hit = z > sp.z + .00008;
                        #else
                        bool hit = z < sp.z - .00008;
                        #endif
                        if (hit) { block += abs(z - sp.z); cnt++; } }
                    if (cnt > .5)
                    {
                        float pen = clamp(block / cnt * .02, .00012, .0024) * lerp(1, grow, .85), sum = 0;
                        [loop] for (int q = 0; q < 16; q++) sum += Lit(sp.xy + mul(R, Disk[q]) * pen, sp.z);
                        s = sum / 16;
                    }
                    s = lerp(s, 1, saturate((dist - _HdShadowDist * .82) / (_HdShadowDist * .16)));
                }
                // 接觸陰影：沿著光線在深度圖上走一小段，補上陰影圖漏掉的細縫
                if (s > .02 && dist < 70)
                {
                    float3 l = normalize(_SunDir.xyz); float len = .16 + dist * .012, hit = 0;
                    [loop] for (int c = 1; c <= 10; c++)
                    {
                        float3 p = wp + l * len * ((c - 1 + noise) / 10 + .06); float4 v = mul(_HdView, float4(p, 1)), cp = mul(_HdProj, v); float2 uv = cp.xy / cp.w * .5 + .5; if (any(uv < 0) || any(uv > 1)) break;
                        float zs = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv, 0, 0))), dz = -v.z - zs; if (dz > .012 + dist * .0012 && dz < .22 + dist * .01) { hit = 1; break; }
                    }
                    s *= 1 - hit * .75 * saturate((70 - dist) / 20);
                }
                return s * HdCloudShadow(wp);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex HdFull
            #pragma fragment frag
            float4 frag (hd_v2f i) : SV_Target
            {
                float d01 = Linear01Depth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(i.uv, 0, 0))); float3 ray = HdRay(i.uv); float len = length(ray), dist = len * d01, end = min(dist, 150); ray /= len;
                float c = dot(ray, normalize(_SunDir.xyz)), ph = HdPhase(c, .72) * .8 + HdPhase(c, .2) * .3, sum = 0; const int N = 26; float j = HdNoise(i.pos.xy), last = 0, T = 1;
                [loop] for (int k = 0; k < N; k++)
                {
                    float t = (k + j) / N; t = t * t * end; float dt = t - last; last = t; float3 p = _WorldSpaceCameraPos + ray * t; float4 w = Cascade(p); float s = 1;
                    if (dot(w, 1) > .5) { float3 sp = ShadowPos(p, w); s = Lit(sp.xy, sp.z); }
                    float den = .0085 * exp(-max(p.y, 0) / 26) + .0016; T *= exp(-den * dt * .6); sum += s * den * dt * T;
                }
                return sum * ph * (_HdFogK);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex HdFull
            #pragma fragment frag
            Texture2D _HdShadowSrc;
            float4 frag (hd_v2f i) : SV_Target { return _HdShadowSrc.SampleLevel(sampler_point_clamp, i.uv, 0).r; }
            ENDCG
        }
    }
}
