Shader "Minguo/Occlusion"
{
    // 環境遮蔽與一次反彈光：0 取樣 1 模糊 2 壓暗環境光 3 加上反彈光
    Properties { _MainTex ("", 2D) = "white" {} }
    CGINCLUDE
    #pragma target 4.5
    #include "Cine.cginc"
    UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture); sampler2D _CameraGBufferTexture0, _CameraGBufferTexture2, _MainTex, _HdOcc, _HdHistory; float4 _HdOccSize; float2 _HdStep; float _HdFocal, _HdBounce;
    float Eye(float2 uv) { return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv, 0, 0))); }
    float3 Pos(float2 uv) { return HdRay(uv) * Linear01Depth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv, 0, 0))); }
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
                float3 p = Pos(i.uv); float d = Eye(i.uv); if (d > 260) return float4(0, 0, 0, 1);
                float3 n = normalize(tex2Dlod(_CameraGBufferTexture2, float4(i.uv, 0, 0)).xyz * 2 - 1); p += n * d * .0015;
                float j = HdNoise(i.pos.xy), occ = 0; float3 gi = 0; const int N = 14; float aspect = _HdOccSize.x / _HdOccSize.y;
                float R = 1.7, px = min(R * _HdFocal / d, .22);      // 半徑 1.7 公尺換成畫面比例
                [loop] for (int k = 0; k < N; k++)
                {
                    float t = (k + j) / N, a = k * 2.39996 + j * 6.2832; float2 uv = i.uv + float2(cos(a) / aspect, sin(a)) * px * t * t; if (any(uv < 0) || any(uv > 1)) continue;
                    float3 v = Pos(uv) - p; float l2 = dot(v, v), c = dot(v, n) / sqrt(l2 + .0004), f = saturate(1 - l2 / (R * R)); f *= f;
                    occ += saturate(c - .06) * f; gi += min(tex2Dlod(_HdHistory, float4(uv, 0, 0)).rgb, 4) * saturate(c) * f;
                }
                return float4(gi / N * 2.2, pow(saturate(1 - occ / N * 2.5), 1.35));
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
                float d = Eye(i.uv), w = 1; float3 n = tex2Dlod(_CameraGBufferTexture2, float4(i.uv, 0, 0)).xyz; float4 s = tex2Dlod(_MainTex, float4(i.uv, 0, 0));
                [loop] for (int k = -3; k <= 3; k++)
                {
                    if (k == 0) continue; float2 uv = i.uv + _HdStep * k; float q = exp(-k * k * .16) * exp(-abs(Eye(uv) - d) / (.03 * d + .02) * 2) * saturate(1 - 4 * length(tex2Dlod(_CameraGBufferTexture2, float4(uv, 0, 0)).xyz - n)); s += tex2Dlod(_MainTex, float4(uv, 0, 0)) * q; w += q;
                }
                return s / w;
            }
            ENDCG
        }
        Pass
        {
            Blend Zero OneMinusSrcColor, Zero OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex HdFull
            #pragma fragment frag
            struct o2 { float4 a : SV_Target0; float4 b : SV_Target1; };
            o2 frag (hd_v2f i) { float k = 1 - tex2Dlod(_HdOcc, float4(i.uv, 0, 0)).a; o2 o; o.a = float4(0, 0, 0, k); o.b = float4(k, k, k, 0); return o; }
            ENDCG
        }
        Pass
        {
            Blend One One
            CGPROGRAM
            #pragma vertex HdFull
            #pragma fragment frag
            float4 frag (hd_v2f i) : SV_Target { return float4(tex2Dlod(_HdOcc, float4(i.uv, 0, 0)).rgb * tex2Dlod(_CameraGBufferTexture0, float4(i.uv, 0, 0)).rgb * _HdBounce, 0); }
            ENDCG
        }
    }
}
