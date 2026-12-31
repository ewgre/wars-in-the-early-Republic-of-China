Shader "Minguo/Fx"
{
    // 粒子與彈道線共用：頂點色 + 透明
    Properties { _Soft ("Soft round", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            
            #include "Air.cginc"
            float _Soft;
            
            struct a { float4 v : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; };
            v2f vert (a i)
            {
                v2f o; o.pos = UnityObjectToClipPos(i.v); o.c = i.c; o.uv = i.uv;
                o.w = mul(unity_ObjectToWorld, i.v).xyz; return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                float4 c = i.c;
                #ifndef UNITY_COLORSPACE_GAMMA
                c.rgb = GammaToLinearSpace(c.rgb);
                #endif
                if (_Soft > 0.5) c.a *= saturate(1 - length(i.uv - 0.5) * 2);
                c.rgb = AirFog(c.rgb, i.w);
                return c;
            }
            ENDCG
        }
    }
}
