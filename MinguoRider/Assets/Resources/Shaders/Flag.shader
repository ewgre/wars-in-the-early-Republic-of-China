Shader "Minguo/Flag"
{
    // 旗面：貼圖加一點布紋
    Properties { _MainTex ("Flag", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert fullforwardshadows addshadow
        sampler2D _MainTex; float4 _MainTex_TexelSize;
        struct Input { float2 uv_MainTex; };
        void surf (Input IN, inout SurfaceOutput o)
        {
            float2 q = IN.uv_MainTex * _MainTex_TexelSize.zw * 1.63; float w = .93 + .07 * sin(q.x) * sin(q.y);
            o.Albedo = tex2D(_MainTex, IN.uv_MainTex).rgb * w * .92;
        }
        ENDCG
    }
    FallBack "Diffuse"
}