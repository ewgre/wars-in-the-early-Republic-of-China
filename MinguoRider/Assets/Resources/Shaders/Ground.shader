Shader "Minguo/Ground"
{
    // 地面：八種實拍材質依權重與高低混合。頂點色是底色；第一組 UV = 泥土、岩石、石板；第二組 = 沙、雪、林地、枯草；剩下的是草地
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.5
        #include "Surf.cginc"
        struct Input { float4 color : COLOR; float4 wa; float4 wb; float3 worldPos; };
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.wa = v.texcoord; o.wb = v.texcoord1; v.tangent = float4(1, 0, 0, -1);
        }
        static const float4 L[8] = { float4(13, .32, 1, 0), float4(14, .30, 1, 0), float4(15, .16, 1.5, 0), float4(21, .30, 1.1, 0), float4(23, .22, .9, 0), float4(24, .2, .5, 0), float4(22, .3, 1.1, 0), float4(16, .3, 1, 0) };   // 層、比例、法線強度
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float2 p = IN.worldPos.xz; float dist = distance(IN.worldPos, _WorldSpaceCameraPos), far = saturate(dist / 70);
            float big = n3(float3(p * .035, 1)) * .6 + n3(float3(p * .13, 4)) * .4, mid = n3(float3(p * .45, 9));
            float4 a = IN.wa, b = IN.wb;
            float w[8]; w[1] = a.x; w[2] = a.y; w[3] = a.z; float rest = saturate(1 - a.x - a.y - a.z);
            w[4] = a.x * b.x; w[1] -= w[4];                                      // 沙地是乾燥地區的泥土
            w[5] = saturate(b.y * (.7 + big * .6)); w[6] = rest * saturate(b.z * (.35 + big * 1.3)); w[7] = rest * (1 - saturate(b.z)) * saturate(b.w * .55 + (big - .5) * 1.7 + (mid - .5) * .7); w[0] = saturate(rest - w[6] - w[7]);
            for (int j = 0; j < 8; j++) if (j != 5) w[j] *= 1 - w[5];
            float2 pr = float2(p.x * .8 - p.y * .6, p.x * .6 + p.y * .8), dx = ddx(p), dy = ddy(p), rx = ddx(pr), ry = ddy(pr);
            float3 col = 0, nn = 0; float tot = 0;
            [loop] for (int i = 0; i < 8; i++)
            {
                [branch] if (w[i] > .015)
                {
                    float s = L[i].y, id = L[i].x, s2 = s * .21;
                    float3 c1 = SAG(float3(p * s, id), dx * s, dy * s).rgb, c2 = SAG(float3(pr * s2, id), rx * s2, ry * s2).rgb;      // 近看細節、遠看大塊，兩個角度看不出重複
                    float3 m1 = SNG(float3(p * s, id), dx * s, dy * s).rgb, m2 = SNG(float3(pr * s2, id), rx * s2, ry * s2).rgb;
                    float3 c = i == 3 ? c1 * 2.5 * (.75 + dot(c2, .83) * .3) : lerp(c1, c2, .3 + far * .45) * 2.5; float h = dot(c, .333);
                    float k = pow(w[i], 1.3) * pow(saturate(.18 + h * .55), 2.6);
                    col += c * k; float2 xy = (m1.xy * 2 - 1) * (1 - far * .6) + (m2.xy * 2 - 1) * .5; nn += float3(xy * L[i].z, lerp(m1.z, m2.z, .3)) * k; tot += k;
                }
            }
            tot = max(tot, 1e-5); col /= tot; nn /= tot;
            float3 tint = GammaToLinearSpace(IN.color.rgb); tint = lerp(tint, dot(tint, float3(.3, .6, .1)) * float3(.92, .80, .64), saturate(a.x) * .72 * (1 - b.x * .75));      // 泥土不要那麼黃
            tint = lerp(dot(tint, float3(.3, .6, .1)) * float3(1.04, 1, .84), tint, .66); tint = lerp(tint, float3(.72, .76, .83), w[5]) * lerp(.74, 1.2, big);
            tint *= lerp(1, lerp(float3(1.12, .97, .76), float3(.9, 1.02, .88), saturate(big * 2.4 - .7)), rest * .8 * (1 - w[5]));
            tint *= lerp(1, float3(1.28, 1.05, .8), saturate(w[7])); tint *= lerp(1, float3(.86, .74, .62), saturate(w[6]));
            float3 al = col * tint; al = lerp(al, dot(al, float3(.3, .6, .1)) * float3(1.12, 1, .74), rest * .42 * (1 - w[5])) * lerp(1, .82, rest * (1 - w[5])); o.Albedo = al; o.Normal = normalize(float3(nn.xy, 1));
            o.Smoothness = (1 - nn.z) * .75; o.Metallic = 0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
