Shader "Minguo/Web/Ground"
{
    // 網頁版地面：每種材質只取樣一次。電腦瀏覽器用 PBR，手機和「流暢」用便宜的打光
    CGINCLUDE
    #include "../Air.cginc"
    UNITY_DECLARE_TEX2DARRAY(_Surf);
    struct Input { float4 color : COLOR; float4 wt; float3 worldPos; };
    void vert (inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.wt = v.texcoord; }
    float3 Paint (Input IN, out float gloss)
    {
        float2 p = IN.worldPos.xz; float g = UNITY_SAMPLE_TEX2DARRAY(_Surf, float3(p * .3, 13)).r, d = UNITY_SAMPLE_TEX2DARRAY(_Surf, float3(p * .28, 14)).r, r = UNITY_SAMPLE_TEX2DARRAY(_Surf, float3(p * .2, 15)).r, c = UNITY_SAMPLE_TEX2DARRAY(_Surf, float3(p * .5, 9)).r;
        float4 w = float4(saturate(1 - IN.wt.x - IN.wt.y - IN.wt.z), IN.wt.xyz); w *= .25 + float4(g, d * 1.1, r * 1.2, c); w *= w; w /= max(dot(w, 1), 1e-4);
        float s = dot(w, float4(g, d, r, c)), m = UNITY_SAMPLE_TEX2DARRAY(_Surf, float3(p * .012, 14)).r; gloss = dot(w, float4(.07, .10, .20, .28)) * (.5 + s);
        float3 col = GammaToLinearSpace(IN.color.rgb) * (.12 + s * 1.85) * (.72 + m * .56);
        return col * lerp(1, lerp(float3(1.1, .98, .82), float3(.9, 1.03, .9), saturate(m * 2 - .5)), w.x * .8);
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
        void surf (Input IN, inout SurfaceOutputStandard o) { float g; o.Albedo = Paint(IN, g); o.Smoothness = g; o.Occlusion = .8; }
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
        void surf (Input IN, inout SurfaceOutput o) { float g; o.Albedo = Paint(IN, g); o.Gloss = g * .4; }
        ENDCG
    }
    FallBack "Diffuse"
}
