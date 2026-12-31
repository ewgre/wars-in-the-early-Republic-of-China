#ifndef MINGUO_CINE
#define MINGUO_CINE
// 高畫質版共用：世界座標還原、大氣、雲影、霧
#include "UnityCG.cginc"

float4 _HdBL, _HdBR, _HdTL, _HdTR;      // 畫面四角在遠平面上的方向（世界座標，未正規化）
float4 _SkyTop, _SkyHor, _SkySun, _SunDir;
float _HdLook, _MinguoNight, _HdFrame, _HdFogK, _HdCloud;

float3 HdRay(float2 uv) { return lerp(lerp(_HdBL.xyz, _HdBR.xyz, uv.x), lerp(_HdTL.xyz, _HdTR.xyz, uv.x), uv.y); }
float HdNoise(float2 px) { px += 5.588238 * fmod(_HdFrame, 64); return frac(52.9829189 * frac(dot(px, float2(0.06711056, 0.00583715)))); }      // 交錯梯度雜訊，每幀換位，交給 TAA 平均
float HdHash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
float HdVal(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(HdHash(i), HdHash(i + float2(1, 0)), f.x), lerp(HdHash(i + float2(0, 1)), HdHash(i + 1), f.x), f.y);
}
float HdFbm(float2 p) { float s = 0, a = .5; for (int k = 0; k < 5; k++) { s += HdVal(p) * a; p = float2(p.x * 1.6 - p.y * 1.2, p.x * 1.2 + p.y * 1.6) + 7.3; a *= .5; } return s; }

// 雲層厚度；p 是雲層平面上的位置（公尺）
float HdCover(float2 p)
{
    p = p / 620 + _Time.y * float2(.0075, .004);
    float n = HdFbm(p) * .72 + HdFbm(p * .31 + 40) * .42;
    return saturate((n - (.66 - _HdCloud * .22)) * 3.4);
}
// 地面上的雲影
float HdCloudShadow(float3 wp)
{
    float3 l = normalize(_SunDir.xyz); float2 p = wp.xz + l.xz * ((900 - wp.y) / max(l.y, .12));
    return 1 - HdCover(p) * .62 * (1 - _MinguoNight);
}

// 太陽越低越明顯
float HdLow() { return 1 - smoothstep(.16, .62, _SunDir.y); }
float HdPhase(float c, float g) { float k = 1 + g * g - 2 * g * c; return (1 - g * g) / (12.566 * k * sqrt(k)); }

// 遠景的大氣：越遠越接近天色，朝太陽的方向偏暖
float3 HdHaze(float3 dir)
{
    float s = saturate(dot(dir, normalize(_SunDir.xyz)));
    float3 c = lerp(_SkyHor.rgb, _SkyTop.rgb, saturate(dir.y * 1.2) * .5);
    return c * .92 + _SkySun.rgb * (pow(s, 6) * .22 + pow(s, 40) * .3) * (1 + HdLow() * .25) * (1 - _MinguoNight * .8);
}
float HdOptical(float3 wp)
{
    float3 v = wp - _WorldSpaceCameraPos; float d = length(v), H = 34, h0 = max(_WorldSpaceCameraPos.y, -2), dy = v.y;
    float ground = .0026 * exp(-h0 / H) * (abs(dy) > .5 ? (1 - exp(-dy / H)) * H / dy : 1);      // 貼地的薄霧
    return (ground * lerp(.75, .9, _HdLook) + .0008) * d * _HdFogK;
}
float3 HdFog(float3 c, float3 wp)
{
    float od = HdOptical(wp); float3 T = exp(-od * float3(.72, 1, 1.4)), h = HdHaze(normalize(wp - _WorldSpaceCameraPos));
    h = lerp(lerp(h, _SkyTop.rgb * 1.3 + h * .3, .45 * (1 - _MinguoNight)), h, saturate(od * 1.1));      // 中景先染上散射的藍，最遠處才接到天邊的顏色
    return c * T + h * (1 - T);
}

struct hd_v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
hd_v2f HdVert(appdata_img i) { hd_v2f o; o.pos = UnityObjectToClipPos(i.vertex); o.uv = i.texcoord; return o; }
// 直接畫滿整個目標（光源事件裡沒有攝影機矩陣可用）
hd_v2f HdFull(appdata_img i)
{
    hd_v2f o; o.pos = float4(i.vertex.xy, 0, 1); o.uv = i.vertex.xy * .5 + .5;
    #if UNITY_UV_STARTS_AT_TOP
    o.uv.y = 1 - o.uv.y;
    #endif
    return o;
}
#endif
