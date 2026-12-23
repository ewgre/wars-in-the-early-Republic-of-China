Shader "Minguo/Grade"
{
    // 全畫面調色：柔和的亮部、低飽和、暖色、輕微暗角
    Properties { _MainTex ("", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float _MinguoNight;
            float4 frag (v2f_img i) : SV_Target
            {
                float3 c = max(0, tex2D(_MainTex, i.uv).rgb);
                c = pow(c / .18, 1.06) * .18;
                c = (1 - exp(-c * 1.45)) * 1.12;
                float l = dot(c, float3(.2126, .7152, .0722));
                c = lerp(l.xxx, c, .84);
                c *= lerp(float3(1.03, 1, .93), float3(.98, 1, 1.05), _MinguoNight);
                float2 q = i.uv - .5; c *= 1 - dot(q, q) * .42;
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
