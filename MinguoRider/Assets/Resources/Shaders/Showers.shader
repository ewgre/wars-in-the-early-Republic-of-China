Shader "Minguo/Showers"
{
 Properties { _MainTex ("", 2D) = "white" {} }
 SubShader
 {
  Cull Off ZWrite Off ZTest Always
  Pass
  {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #pragma target 3.5
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
   float4 _MainTex_TexelSize;
   float _Amount, _Mirror;
   float4x4 _Eye, _ToClip;
   float hash(float2 p) { float3 h = frac(p.xyx * float3(.1031,.103,.0973)); h += dot(h,h.yzx + 33.33); return frac((h.x+h.y)*h.z); }
   float noise(float2 x)
   {
      float2 p=floor(x), f=frac(x); f=f*f*(3-2*f);
      return lerp(lerp(hash(p),hash(p+float2(1,0)),f.x),lerp(hash(p+float2(0,1)),hash(p+1),f.x),f.y);
   }
   float depthAt(float2 uv) { return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv,0,0))); }
   float2 colourUV(float2 p)
   {
      #if UNITY_UV_STARTS_AT_TOP
      if (_MainTex_TexelSize.y < 0) p.y=1-p.y;
      #endif
      return p;
   }
   float4 _LampL, _LampR;
   float lampSpot(float4 lamp,float3 world,float3 reflectedRay,float ripple)
   {
       float3 delta=lamp.xyz-world;
       float along=dot(delta,reflectedRay);
       if(lamp.w<=0 || along<=0 || delta.y<.12) return 0;
       float3 miss=delta-reflectedRay*along;
       miss.y*=.58;
       float d2=dot(miss,miss);
       if(d2>.16) return 0;
       float3 lightEye=mul(transpose((float3x3)_Eye),lamp.xyz-_WorldSpaceCameraPos);
       float4 clip=mul(_ToClip,float4(lightEye,1));
       float2 st=clip.xy/clip.w*.5+.5;
       float visible=saturate((depthAt(st)+lightEye.z+.28)*6);
       return visible*lamp.w*(.9+.1*ripple)*(exp2(-65*d2)+.22*exp2(-25*d2));
   }
   half4 frag(v2f_img i) : SV_Target
   {
      float2 uv=colourUV(i.uv);
      float3 base=tex2D(_MainTex,i.uv).rgb;
      float depth=depthAt(uv);
      float3 view=float3((uv*2-1)/float2(_ToClip[0][0],_ToClip[1][1]),-1);
      float3 ray=mul((float3x3)_Eye,view);
      float3 world=_WorldSpaceCameraPos + depth*ray;
      float3 normal=normalize(cross(ddy(world),ddx(world)));
      float floorMask=smoothstep(.92,.99,abs(normal.y))*saturate((48-depth)/20);
      float2 cell=world.xz*2.4;
      float phase=frac(_Time.y*1.8+hash(floor(cell)));
      float radius=length(frac(cell)-.5);
      float ripple=(1-smoothstep(0,.025,abs(radius-phase*.44)))*(1-phase);
      if(floorMask>.05)
      {
          float wet=smoothstep(.35,.7,noise(world.xz*.43)+.14*noise(world.xz*3));
          float3 reflected=float3(.28,.34,.39);
          if(_Mirror>.5 && wet>.08)
          {
              float3 stepRay=mul(transpose((float3x3)_Eye),reflect(normalize(ray),float3(0,1,0)));
              float3 p=view*depth;
              float last=0;
              [loop] for(int j=1;j<=12;j++)
              {
                  float travel=.065*j*j + .06*j;
                  float3 eyePos=p+stepRay*travel;
                  if(eyePos.z>-.15) break;
                  float4 clip=mul(_ToClip,float4(eyePos,1));
                  float2 sampleUV=clip.xy/clip.w*.5+.5;
                  if(any(sampleUV<0)||any(sampleUV>1)) break;
                  float gap=-eyePos.z-depthAt(sampleUV);
                  if(gap>0 && gap<.12+travel-last)
                  {
                      float2 shift=float2(.0015,.0025)*(ripple+noise(world.xz*18)-.5);
                      float3 c=tex2Dlod(_MainTex,float4(colourUV(sampleUV)+shift,0,0)).rgb;
                      float2 border=min(sampleUV,1-sampleUV);
                      reflected=lerp(reflected,c,saturate(min(border.x,border.y)*14));
                      break;
                  }
                  last=travel;
              }
          }
          if(_LampL.w+_LampR.w>0 && wet>.08)
          {
              float3 bounce=reflect(normalize(ray),float3(0,1,0));
              reflected+=float3(1,.81,.53)*(lampSpot(_LampL,world,bounce,ripple)+lampSpot(_LampR,world,bounce,ripple));
          }
          float fresnel=pow(1-saturate(abs(normalize(ray).y)),3);
          base=lerp(base,lerp(base*.76,reflected,wet*(.28+.47*fresnel))+ripple*.11*wet,floorMask*_Amount);
      }
      float2 rain=(i.uv*float2(_ScreenParams.x/_ScreenParams.y,1)+float2(i.uv.y*.09,_Time.y*1.15))*float2(155,12);
      rain.y += hash(float2(floor(rain.x), 7))*13;
      float streak=step(.83,hash(floor(rain)))*saturate(1-abs(frac(rain.x)-.5)*6)*saturate(1-abs(frac(rain.y)-.5)*3);
      return half4(base*lerp(1,float3(.88,.92,.97),_Amount)+streak*.16*_Amount,1);
   }
   ENDCG
  }
 }
}
