Shader "Minguo/Fx"
{
    // 粒子、彈道線與河水共用：頂點色 + 透明；_Water=1 時加上波紋
    Properties { _Water ("Water", Float) = 0  _Soft ("Soft round", Float) = 0 }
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
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            float _Water, _Soft;
            float4 _SkyHor;
            struct a { float4 v : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; UNITY_FOG_COORDS(2) };
            v2f vert (a i)
            {
                v2f o; o.pos = UnityObjectToClipPos(i.v); o.c = i.c; o.uv = i.uv;
                o.w = mul(unity_ObjectToWorld, i.v).xyz; UNITY_TRANSFER_FOG(o, o.pos); return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                float4 c = i.c;
                #ifndef UNITY_COLORSPACE_GAMMA
                c.rgb = GammaToLinearSpace(c.rgb);
                #endif
                if (_Soft > 0.5) c.a *= saturate(1 - length(i.uv - 0.5) * 2);
                if (_Water > 0.5)
                {
                    float t = _Time.y;
                    float r = sin(i.w.x * 1.7 + t * 1.3 + sin(i.w.z * 0.9 + t)) * sin(i.w.z * 1.3 - t * 1.1 + sin(i.w.x * 0.6));
                    float3 v = normalize(_WorldSpaceCameraPos - i.w);
                    float f = pow(1 - saturate(v.y), 3);
                    c.rgb = lerp(c.rgb * saturate(_SkyHor.g * 1.4 + 0.1), _SkyHor.rgb, saturate(f * 0.8 + 0.1) * (1 - 0.5 * saturate((i.c.a - 0.8) / 0.15))) + smoothstep(0.6, 1, r) * 0.08 * _SkyHor.rgb;
                    c.a = max(lerp(0.72, 0.95, f), i.c.a);
                }
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
}
