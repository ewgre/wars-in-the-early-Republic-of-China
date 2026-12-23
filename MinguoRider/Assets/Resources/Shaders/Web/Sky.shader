Shader "Minguo/Web/Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _SkyTop, _SkyHor, _SkySun;
            float4 _SunDir;
            float _MinguoNight;
            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            v2f vert (float4 v : POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.d = v.xyz; return o; }
            float h2(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float n2(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(h2(i), h2(i + float2(1,0)), f.x), lerp(h2(i + float2(0,1)), h2(i + 1), f.x), f.y);
            }
            float4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.d);
                float up = saturate(d.y);
                float3 c = lerp(_SkyHor.rgb, _SkyTop.rgb, pow(up, 0.55));
                float s = saturate(dot(d, _SunDir.xyz));
                c += _SkySun.rgb * (pow(s, 900) * 6 + pow(s, 12) * 0.25);
                if (d.y > 0.02)
                {
                    float2 uv = d.xz / (d.y + 0.15) * 1.6 + _Time.y * 0.006;
                    float n = n2(uv) * 0.5 + n2(uv * 2.1) * 0.3 + n2(uv * 4.7) * 0.2;
                    float cl = smoothstep(0.5, 0.8, n) * saturate(d.y * 5);
                    c = lerp(c, _SkyHor.rgb * 1.12 + _SkySun.rgb * 0.1, cl * 0.7);
                    float2 g = floor(d.xz / (d.y + 0.3) * 260);
                    c += step(0.9965, h2(g)) * _MinguoNight * (1 - cl) * 0.7;
                }
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
