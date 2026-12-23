Shader "Minguo/Sky"
{
    // 高畫質天空：大氣漸層、有厚度與受光面的雲、太陽、月亮、星星。雲的位置和地面雲影是同一份
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Cine.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            v2f vert (float4 v : POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.d = v.xyz; return o; }
            float4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.d), l = normalize(_SunDir.xyz); float up = saturate(d.y), s = saturate(dot(d, l)), day = 1 - _MinguoNight;
                float3 c = lerp(_SkyHor.rgb, _SkyTop.rgb, 1 - exp(-up * 3.6)); c = lerp(c, HdHaze(d), exp(-up * 9) * .8);
                c += _SkySun.rgb * (pow(s, 8) * .16 + pow(s, 90) * .5) * lerp(.25, 1, day);
                float disc = smoothstep(.99985, .99993, s) * lerp(1.6, 38, day);
                float2 g = floor(d.xz / (d.y + .3) * 260); float star = step(.9965, HdHash(g)) * _MinguoNight * .7 * saturate(d.y * 6);
                float cl = 0;
                if (d.y > .015)
                {
                    float2 p = _WorldSpaceCameraPos.xz + d.xz * (900 / (d.y + .03)); float den = HdCover(p), toward = 0;
                    if (den > .001)
                    {
                        [loop] for (int k = 1; k <= 4; k++) toward += HdCover(p + l.xz / max(l.y, .25) * k * 48);      // 往太陽方向累積厚度，算出受光面和暗面
                        float lit = exp(-toward * .62), silver = pow(s, 10) * (1 - den) * 1.6;
                        float3 dark = lerp(_SkyHor.rgb, _SkyTop.rgb, .35) * .78, bright = _SkyHor.rgb * .55 + _SkySun.rgb * lerp(.3, .95, day);
                        cl = saturate(den * 1.35) * smoothstep(.015, .16, d.y); c = lerp(c, lerp(dark, bright, lit) + _SkySun.rgb * silver * day, cl * .94);
                    }
                }
                c += (_SkySun.rgb * disc + star) * (1 - cl);
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
