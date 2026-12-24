#ifndef MINGUO_SURF
#define MINGUO_SURF
// ???????32 ??_SurfA ???????????? .4??_SurfN ??? xy ????
UNITY_DECLARE_TEX2DARRAY(_SurfA);
UNITY_DECLARE_TEX2DARRAY(_SurfN);
#ifdef SHADER_TARGET_SURFACE_ANALYSIS
#define SAG(p, a, b) UNITY_SAMPLE_TEX2DARRAY(_SurfA, p)
#define SNG(p, a, b) UNITY_SAMPLE_TEX2DARRAY(_SurfN, p)
#else
#define SAG(p, a, b) _SurfA.SampleGrad(sampler_SurfA, p, a, b)
#define SNG(p, a, b) _SurfN.SampleGrad(sampler_SurfN, p, a, b)
#endif
float h3(float3 p) { p = frac(p * .3183 + .1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float n3(float3 x)
{
    float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
    return lerp(lerp(lerp(h3(i), h3(i + float3(1,0,0)), f.x), lerp(h3(i + float3(0,1,0)), h3(i + float3(1,1,0)), f.x), f.y),
                lerp(lerp(h3(i + float3(0,0,1)), h3(i + float3(1,0,1)), f.x), lerp(h3(i + float3(0,1,1)), h3(i + float3(1,1,1)), f.x), f.y), f.z);
}
#endif
