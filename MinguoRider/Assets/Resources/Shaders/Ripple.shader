Shader "Minguo/Ripple"
{
    // 把水波畫進俯視圖：頂點直接給畫面座標。uv = 圓內位置，uv2 = 半徑、波前半徑、波長、種類（0 圓波 1 白沫），顏色 r 起伏、g 白沫、b 亂數
    SubShader
    {
        Cull Off ZWrite Off ZTest Always Blend One One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct a { float4 v : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float4 k : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float4 k : TEXCOORD1; };
            v2f vert (a i)
            {
                v2f o; o.pos = float4(i.v.xy, .5, 1);
                #if UNITY_UV_STARTS_AT_TOP
                o.pos.y = -o.pos.y;
                #endif
                o.c = i.c; o.uv = i.uv; o.k = i.k; return o;
            }
            float h2(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float n2(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(h2(i), h2(i + float2(1, 0)), f.x), lerp(h2(i + float2(0, 1)), h2(i + 1), f.x), f.y); }
            float4 frag (v2f i) : SV_Target
            {
                float d = length(i.uv); if (d > 1) return 0;
                if (i.k.w > .5) { float n = n2(i.uv * i.k.x * 1.7 + i.c.b * 91) * .6 + n2(i.uv * i.k.x * 4.1 + i.c.b * 37) * .4; float s = 1 - d; return float4(0, 0, saturate(s * 1.7) * smoothstep(.25, .7, n + s * .3) * i.c.g, 0); }
                float x = (d * i.k.x - i.k.y) / i.k.z, h = cos(x * 6.2832) * exp(-x * x * 1.6) * i.c.r * saturate((1 - d) * 6);
                return float4(max(h, 0), max(-h, 0), i.c.g * exp(-x * x * 9), 0);
            }
            ENDCG
        }
    }
}
