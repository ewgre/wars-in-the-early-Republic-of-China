Shader "Minguo/DeferredShading"
{
    // 取代 Unity 的延遲光照：樹葉與草會透光，皮膚的明暗交界偏紅。種類寫在法線緩衝的 alpha（2 位元）：1 一般、0.67 皮膚、0.33 植物
    Properties { _LightTexture0 ("", any) = "" {} _LightTextureB0 ("", 2D) = "" {} _ShadowMapTexture ("", any) = "" {} _SrcBlend ("", Float) = 1 _DstBlend ("", Float) = 1 }
    SubShader
    {
        Pass
        {
            ZWrite Off Blend [_SrcBlend] [_DstBlend]
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_deferred
            #pragma fragment frag
            #pragma multi_compile_lightpass
            #pragma multi_compile ___ UNITY_HDR_ON
            #include "UnityCG.cginc"
            #include "UnityDeferredLibrary.cginc"
            #include "UnityPBSLighting.cginc"
            #include "UnityStandardUtils.cginc"
            #include "UnityGBuffer.cginc"
            #include "UnityStandardBRDF.cginc"
            float4 _SunDir; sampler2D _CameraGBufferTexture0, _CameraGBufferTexture1, _CameraGBufferTexture2;
            half4 Calc (unity_v2f_deferred i)
            {
                float3 wpos; float2 uv; float atten, fade; UnityLight light; UNITY_INITIALIZE_OUTPUT(UnityLight, light);
                UnityDeferredCalculateLightParams (i, wpos, uv, light.dir, atten, fade); light.color = _LightColor.rgb * atten;
                half4 g0 = tex2D(_CameraGBufferTexture0, uv), g1 = tex2D(_CameraGBufferTexture1, uv), g2 = tex2D(_CameraGBufferTexture2, uv);
                UnityStandardData d = UnityStandardDataFromGbuffer(g0, g1, g2); float3 eye = normalize(wpos - _WorldSpaceCameraPos); half omr = 1 - SpecularStrength(d.specularColor.rgb);
                UnityIndirect ind; ind.diffuse = 0; ind.specular = 0;
                half4 r = UNITY_BRDF_PBS(d.diffuseColor, d.specularColor, omr, d.smoothness, d.normalWorld, -eye, light, ind); float nl = dot(d.normalWorld, light.dir);
                if (g2.a < .5) { float back = pow(saturate(dot(eye, light.dir)), 5); r.rgb += d.diffuseColor * light.color * (saturate(nl * .5 + .5) * .3 + back * 1.5) * half3(1.02, 1.08, .55); }
                else if (g2.a < .85) { float wrap = saturate((nl + .35) / 1.35) - saturate(nl); r.rgb += d.diffuseColor * light.color * wrap * half3(.62, .30, .20); }
                #if defined(DIRECTIONAL) || defined(DIRECTIONAL_COOKIE)
                if (g2.a > .5) { float b = saturate(dot(eye, light.dir)), e = 1 - saturate(dot(d.normalWorld, -eye)); e *= e; r.rgb += (d.diffuseColor * .8 + .035) * light.color * (e * e * b * b * saturate(nl * .7 + .5) * (.5 + 1.9 * (1 - smoothstep(.16, .62, _SunDir.y)))); }      // 逆光的輪廓
                #endif
                return r;
            }
            #ifdef UNITY_HDR_ON
            half4
            #else
            fixed4
            #endif
            frag (unity_v2f_deferred i) : SV_Target
            {
                half4 c = Calc(i);
                #ifdef UNITY_HDR_ON
                return c;
                #else
                return exp2(-c);
                #endif
            }
            ENDCG
        }
        Pass
        {
            ZTest Always Cull Off ZWrite Off Stencil { ref [_StencilNonBackground] readmask [_StencilNonBackground] compback equal compfront equal }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _LightBuffer; struct v2f { float4 vertex : SV_POSITION; float2 texcoord : TEXCOORD0; };
            v2f vert (float4 vertex : POSITION, float2 texcoord : TEXCOORD0) { v2f o; o.vertex = UnityObjectToClipPos(vertex); o.texcoord = texcoord.xy; return o; }
            fixed4 frag (v2f i) : SV_Target { return -log2(tex2D(_LightBuffer, i.texcoord)); }
            ENDCG
        }
    }
    Fallback Off
}
