Shader "Minguo/Map"
{
    // 小地圖：以玩家為中心旋轉取樣，畫面上方永遠是鏡頭前方
    Properties { _MainTex ("Map", 2D) = "white" {} _View ("center uv, half size, yaw", Vector) = (0.5, 0.5, 0.1, 0) _Asp ("height / width", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Overlay" }
        ZTest Always ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _View; float _Asp;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata_img i) { v2f o; o.pos = UnityObjectToClipPos(i.vertex); o.uv = i.texcoord; return o; }
            float4 frag (v2f i) : SV_Target
            {
                float2 q = (i.uv - 0.5) * 2 * _View.z; float s = sin(_View.w), c = cos(_View.w);
                return float4(tex2D(_MainTex, _View.xy + (float2(c, -s) * q.x + float2(s, c) * q.y) * float2(_Asp, 1)).rgb, 1);
            }
            ENDCG
        }
    }
}
