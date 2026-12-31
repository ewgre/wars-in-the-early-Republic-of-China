#ifndef MINGUO_RIPPLE
#define MINGUO_RIPPLE
// 船尾流、涉水漣漪、雨點：Ripples.cs 每幀把附近的水波畫成一張俯視圖，水面在這裡讀
sampler2D _WakeTex; float4 _WakeAt; float _RainK;      // _WakeAt：左下角 xz、1/邊長、開關
// x 水面起伏（公尺），y 白沫
float2 Wake(float2 p)
{
    float2 uv = (p - _WakeAt.xy) * _WakeAt.z; if (_WakeAt.w < .5 || any(uv < 0) || any(uv > 1)) return 0;
    float4 t = tex2Dlod(_WakeTex, float4(uv, 0, 0)); float2 e = saturate(min(uv, 1 - uv) * 12); return float2(t.r - t.g, t.b) * e.x * e.y;
}
float RainCell(float2 p, float k)
{
    float2 i = floor(p), f = frac(p) - .5; float2 h = frac(sin(float2(dot(i, float2(127.1, 311.7)), dot(i, float2(269.5, 183.3)))) * 43758.5453); float t = frac(_Time.y * (.9 + h.x * .5) + h.y);
    float d = length(f - (h - .5) * .5) - t * .42; return sin(d * 42) * exp(-d * d * 420) * (1 - t) * k;
}
float Rain(float2 p) { return _RainK < .01 ? 0 : (RainCell(p * 1.9, .016) + RainCell(p * 2.7 + 17.3, .011)) * _RainK; }
#endif
