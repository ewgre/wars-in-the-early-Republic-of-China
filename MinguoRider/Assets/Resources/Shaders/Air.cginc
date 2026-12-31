#ifndef MINGUO_AIR
#define MINGUO_AIR
// 模型共用的光：PBR（GGX、菲涅耳反射）加上低角度逆光；網頁版另外在這裡算大氣透視（電腦版在 Cine.cginc 的後製做）
#include "UnityCG.cginc"
#include "Lighting.cginc"
#include "UnityPBSLighting.cginc"
float4 _SkyTop, _SkyHor, _SkySun, _SunDir, _AirK;      // _AirK：開始距離、1/(結束-開始)、開關、白天

// 太陽越低越明顯
float AirLow() { return 1 - smoothstep(.16, .62, _SunDir.y); }
// 這個方向的天色；最遠的山就是溶進這個顏色，所以要和天空同一條式子
float3 AirSky(float3 d)
{
    float s = saturate(dot(d, _SunDir.xyz)); s *= s; s *= s;
    return lerp(_SkyHor.rgb, _SkyTop.rgb, pow(saturate(d.y), .55)) + _SkySun.rgb * (s * s * s * .25 + s * .10 * AirLow());
}
float AirAmount(float3 wp) { return _AirK.z * saturate((distance(wp, _WorldSpaceCameraPos) - _AirK.x) * _AirK.y); }
// 大氣透視：藍光先被散射，中景偏藍，越遠越接近天色，朝太陽的方向發亮
float3 AirFog(float3 c, float3 wp)
{
    float f = AirAmount(wp); if (f <= 0) return c;
    float3 k = 1 - pow(1 - f, float3(.78, 1, 1.3)); float3 far = AirSky(normalize(wp - _WorldSpaceCameraPos)); far = lerp(lerp(far, _SkyTop.rgb * 1.25 + far * .3, .42 * _AirK.w), far, f);
    return lerp(c, far, k);
}
#ifdef UNITY_PASS_FORWARDADD
#define AIR(IN, o, c) c.rgb *= 1 - AirAmount(IN.worldPos)
#else
#define AIR(IN, o, c) c.rgb = AirFog(c.rgb, IN.worldPos)
#endif

// 逆光時輪廓發亮：布料、毛髮、塵土的邊緣把背後的陽光往前散
half3 AirRim(half3 albedo, half3 n, half3 v, UnityLight l)
{
    half b = saturate(dot(-v, l.dir)), r = 1 - saturate(dot(n, v)); r *= r;
    return (albedo * .8 + .035) * l.color * (r * r * b * b * saturate(dot(n, l.dir) * .7 + .5) * (.5 + 1.9 * AirLow()));
}
inline half4 LightingLit(SurfaceOutputStandard s, half3 v, UnityGI gi)
{
    half4 c = LightingStandard(s, v, gi);
    #if defined(DIRECTIONAL) || defined(DIRECTIONAL_COOKIE)
    c.rgb += AirRim(s.Albedo, s.Normal, v, gi.light);
    #endif
    return c;
}
inline half4 LightingLit_Deferred(SurfaceOutputStandard s, half3 v, UnityGI gi, out half4 a, out half4 b, out half4 n) { return LightingStandard_Deferred(s, v, gi, a, b, n); }
inline void LightingLit_GI(SurfaceOutputStandard s, UnityGIInput d, inout UnityGI gi) { LightingStandard_GI(s, d, gi); }

// 手機用的：漫反射加逆光，另外用一次便宜的菲涅耳把天色反射到邊緣
inline half4 LightingSoft(SurfaceOutput s, half3 v, UnityGI gi)
{
    half4 c = 0; half nl = saturate(dot(s.Normal, gi.light.dir)); c.rgb = s.Albedo * (gi.light.color * nl + gi.indirect.diffuse);
    half r = 1 - saturate(dot(s.Normal, v)), r2 = r * r; c.rgb += _SkyHor.rgb * (r2 * r2 * r * s.Gloss) + s.Albedo * gi.light.color * (r2 * saturate(dot(-v, gi.light.dir)) * AirLow() * .8); return c;
}
inline void LightingSoft_GI(SurfaceOutput s, UnityGIInput d, inout UnityGI gi) { gi = UnityGlobalIllumination(d, 1, s.Normal); }
#endif
