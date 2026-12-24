#ifndef MINGUO_LIT
#define MINGUO_LIT
// Baked light: per place 2 layers of 256x256. Layer 0 rgba + layer 1 rgb = sun visibility at 7 hours, layer 1 a = sky visibility.
UNITY_DECLARE_TEX2DARRAY(_Lit);
float4 _LitA, _LitB, _LitSite; float _LitOn, _LitSun;
#ifdef SHADER_TARGET_SURFACE_ANALYSIS
#define LITS(p) UNITY_SAMPLE_TEX2DARRAY(_Lit, p)
#else
#define LITS(p) _Lit.SampleLevel(sampler_Lit, p, 0)
#endif
// x = sun, y = sky
float2 LitMix(float4 a, float4 b) { return float2(lerp(1, saturate(dot(a, _LitA) + dot(b.rgb, _LitB.rgb)), _LitSun), b.a); }
float2 LitAt(float2 xz)
{
    float2 uv = (xz - _LitSite.xy) * _LitSite.z + .5; float2 e = saturate((.5 - abs(uv - .5)) * 14); float k = e.x * e.y * _LitOn; uv = saturate(uv);
    return lerp(1, LitMix(LITS(float3(uv, _LitSite.w)), LITS(float3(uv, _LitSite.w + 1))), k);
}
#endif