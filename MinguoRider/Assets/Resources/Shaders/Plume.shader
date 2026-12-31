Shader "Minguo/Plume"
{
    // 大爆炸用的煙、火、水花。貼圖 R 是濃度、G 是受光（上亮下暗）；越老的粒子從邊緣開始散掉
    Properties { _MainTex ("", 2D) = "white" {} _Fire ("Fire", Float) = 0 _Soft ("Soft", Float) = 0 _Sun ("Sun", Color) = (1,1,1,1) _Amb ("Ambient", Color) = (.5,.5,.5,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Air.cginc"
            sampler2D _MainTex; float _Fire, _Soft; float4 _Sun, _Amb;
            struct a { float4 v : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; };
            v2f vert (a i) { v2f o; o.pos = UnityObjectToClipPos(i.v); o.c = i.c; o.uv = i.uv; o.w = mul(unity_ObjectToWorld, i.v).xyz; return o; }
            float4 frag (v2f i) : SV_Target
            {
                float2 t = tex2D(_MainTex, i.uv).rg; float age = 1 - i.c.a, d = saturate((t.r - age * .62) / (.10 + _Soft + .42 * age)) * saturate(t.r * lerp(5, 2, _Soft));
                if (_Fire > .5)
                {
                    float h = saturate(t.r * 1.25 - age * .75); float3 f = float3(1, .22, .035) * smoothstep(.02, .3, h) * 1.6 + float3(1, .55, .14) * smoothstep(.25, .6, h) * 2.2 + float3(1, .85, .6) * smoothstep(.55, .95, h) * 3;
                    return float4(f * d, d * .55 * (1 - h * .6));
                }
                float3 c = GammaToLinearSpace(i.c.rgb) * (_Amb.rgb + _Sun.rgb * lerp(t.g, .62, _Soft)); float k = d * saturate(i.c.a * 1.6) * .92; return float4(AirFog(c, i.w) * k, k);
            }
            ENDCG
        }
    }
}
