Shader "Minguo/Web/Stone"
{
    // 網頁版石牆：貼圖、法線、牆腳泥汙和大片色差。電腦瀏覽器用 PBR，手機和「流暢」用便宜的打光
    Properties { _MainTex ("Albedo+Height", 2D) = "white" {} _BumpMap ("Normal", 2D) = "bump" {} _Tint ("Tint", Color) = (1,1,1,1) _Depth ("Depth", Float) = .03 _Top ("Top", Float) = 5.3 _Rel ("Height in uv2", Float) = 0 }
    CGINCLUDE
    #include "../Air.cginc"
    sampler2D _MainTex, _BumpMap; float _Top, _Rel; fixed4 _Tint; struct Input { float2 uv_MainTex; float h; float3 worldPos; };
    void vert (inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.h = _Rel > .5 ? v.texcoord1.y : v.vertex.y; }
    float3 Paint (Input IN, out float ht)
    {
        float4 c = tex2D(_MainTex, IN.uv_MainTex); float3 q = IN.worldPos * .21; float big = sin(q.x * 1.7 + sin(q.y * 2.3) + q.z) * sin(q.z * 1.3 + q.y) * .5 + .5; ht = saturate(c.a * 2.2);
        return lerp(c.rgb * _Tint.rgb * lerp(.78, 1.18, big) * lerp(.7, 1, ht), float3(.105, .078, .045), saturate(1 - IN.h / (.7 + big * 1.5)) * .6);
    }
    ENDCG
    SubShader
    {
        LOD 400
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lit vertex:vert finalcolor:air noforwardadd nolightmap nofog exclude_path:deferred
        #pragma target 3.5
        #pragma multi_compile_instancing
        void air (Input IN, SurfaceOutputStandard o, inout fixed4 c) { AIR(IN, o, c); }
        void surf (Input IN, inout SurfaceOutputStandard o) { float h; o.Albedo = Paint(IN, h); o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex)); o.Smoothness = .10 + h * .12; o.Occlusion = lerp(.55, 1, h); }
        ENDCG
    }
    SubShader
    {
        LOD 100
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Soft vertex:vert finalcolor:air noforwardadd nolightmap nofog exclude_path:deferred
        #pragma target 3.5
        #pragma multi_compile_instancing
        void air (Input IN, SurfaceOutput o, inout fixed4 c) { AIR(IN, o, c); }
        void surf (Input IN, inout SurfaceOutput o) { float h; o.Albedo = Paint(IN, h); o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex)); o.Gloss = .12; }
        ENDCG
    }
    FallBack "Diffuse"
}
