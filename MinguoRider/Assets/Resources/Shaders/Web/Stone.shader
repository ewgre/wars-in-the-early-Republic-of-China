Shader "Minguo/Web/Stone"
{
    // 網頁版石牆：只有貼圖、牆腳泥汙和大片色差
    Properties { _MainTex ("Albedo+Height", 2D) = "white" {} _BumpMap ("Normal", 2D) = "bump" {} _Tint ("Tint", Color) = (1,1,1,1) _Depth ("Depth", Float) = .03 _Top ("Top", Float) = 5.3 _Rel ("Height in uv2", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert vertex:vert noforwardadd nolightmap
        #pragma target 3.5
        #pragma multi_compile_instancing
        sampler2D _MainTex, _BumpMap; float _Top, _Rel; fixed4 _Tint; struct Input { float2 uv_MainTex; float h; float3 worldPos; };
        void vert (inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.h = _Rel > .5 ? v.texcoord1.y : v.vertex.y; }
        void surf (Input IN, inout SurfaceOutput o)
        {
            float4 c = tex2D(_MainTex, IN.uv_MainTex); float3 q = IN.worldPos * .21; float big = sin(q.x * 1.7 + sin(q.y * 2.3) + q.z) * sin(q.z * 1.3 + q.y) * .5 + .5;
            float3 col = c.rgb * _Tint.rgb * lerp(.78, 1.18, big) * lerp(.7, 1, saturate(c.a * 2.2)); o.Albedo = lerp(col, float3(.105, .078, .045), saturate(1 - IN.h / (.7 + big * 1.5)) * .6); o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex));
        }
        ENDCG
    }
    FallBack "Diffuse"
}