Shader "Minguo/Web/Leaf"
{
    // 樹葉與草叢：貼圖鏤空、雙面、隨風擺動。_Fade > 0 時是草，超過這個距離就淡出
    Properties { [NoScaleOffset] _Leaves ("Leaves", 2D) = "white" {} _Fade ("Fade distance", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Wrap vertex:vert finalcolor:air noforwardadd nolightmap nofog exclude_path:deferred
        #pragma target 3.5
        #include "../Air.cginc"
        sampler2D _Leaves; float4 _Leaves_TexelSize; float _Fade;
        struct Input { float4 color : COLOR; float2 tc; float fade; float3 worldPos; };
        void air (Input IN, SurfaceOutput o, inout fixed4 c) { AIR(IN, o, c); }
        half4 LightingWrap(SurfaceOutput s, half3 l, half3 v, half atten)
        {
            half d = saturate(dot(s.Normal, l) * .62 + .38), b = saturate(dot(-v, l)); b *= b; b *= b;      // 逆光時葉子透亮
            return half4(s.Albedo * _LightColor0.rgb * (d + b * (.5 + 1.2 * AirLow()) * half3(1.02, 1.08, .55)) * atten, 1);
        }
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz; o.tc = v.texcoord.xy;
            float k = _Fade > 0 ? saturate((v.texcoord.y - .5) * 2) * .16 : .07;
            float3 off = float3(sin(_Time.y * 1.7 + wp.x * .35 + wp.z * .2), 0, cos(_Time.y * 1.3 + wp.z * .4)) * k + sin(_Time.y * 5 + wp.x * 3 + wp.y * 2) * k * .15;
            v.vertex.xyz += mul((float3x3)unity_WorldToObject, off);
            o.fade = _Fade > 0 ? saturate((_Fade - distance(wp, _WorldSpaceCameraPos)) / 12) : 1;
        }
        void surf (Input IN, inout SurfaceOutput o)
        {
            float4 t = tex2D(_Leaves, IN.tc);
            float2 dx = ddx(IN.tc) * _Leaves_TexelSize.z, dy = ddy(IN.tc) * _Leaves_TexelSize.w;
            float mip = max(0, .5 * log2(max(dot(dx, dx), dot(dy, dy))));      // 遠處的葉子不會因為縮圖而消失
            clip(t.a * (1 + mip * .3) * IN.fade - .42);
            o.Albedo = t.rgb * GammaToLinearSpace(IN.color.rgb) * 2.1;
        }
        ENDCG
    }
    FallBack Off
}
