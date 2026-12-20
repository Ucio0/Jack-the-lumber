// The web game's post chain: bright pass, small blur, then bloom + filmic curve + grade + vignette.
Shader "TT/Post" {
Properties { _MainTex("Tex",2D)="white"{} _Bloom("Bloom",2D)="black"{} _D("Dir",Vector)=(0,0,0,0) }
CGINCLUDE
#include "UnityCG.cginc"
sampler2D _MainTex,_Bloom;float4 _D;
struct v2f{float4 pos:SV_POSITION;float2 u:TEXCOORD0;};
v2f vert(appdata_img v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.u=v.texcoord;return o;}
ENDCG
SubShader {
 ZTest Always Cull Off ZWrite Off
 Pass{ CGPROGRAM
  #pragma vertex vert
  #pragma fragment f
  float4 f(v2f i):SV_Target{float3 c=tex2D(_MainTex,i.u).rgb;float l=max(c.r,max(c.g,c.b));return float4(min(c*smoothstep(.85,1.8,l),float3(6.,6.,6.)),1.);}
 ENDCG }
 Pass{ CGPROGRAM
  #pragma vertex vert
  #pragma fragment f
  float4 f(v2f i):SV_Target{float2 d=_D.xy;float3 c=tex2D(_MainTex,i.u).rgb*.227;c+=(tex2D(_MainTex,i.u+d*1.385).rgb+tex2D(_MainTex,i.u-d*1.385).rgb)*.316;c+=(tex2D(_MainTex,i.u+d*3.23).rgb+tex2D(_MainTex,i.u-d*3.23).rgb)*.07;return float4(c,1.);}
 ENDCG }
 Pass{ CGPROGRAM
  #pragma vertex vert
  #pragma fragment f
  float4 f(v2f i):SV_Target{float3 c=tex2D(_MainTex,i.u).rgb+tex2D(_Bloom,i.u).rgb*.75;c*=1.18;
   c=saturate((c*(2.51*c+.03))/(c*(2.43*c+.59)+.14));c=pow(max(c,float3(0,0,0)),float3(1./2.2,1./2.2,1./2.2));
   float l=dot(c,float3(.299,.587,.114));c=lerp(float3(l,l,l),c,1.12);c*=lerp(float3(.96,.98,1.05),float3(1.04,1.,.94),smoothstep(.15,.8,l));
   c*=1.-.45*pow(length(i.u-.5)*1.25,2.5);
   c=pow(saturate(c),float3(2.2,2.2,2.2)); // back to linear: Unity encodes to sRGB on the way out
   return float4(c,1.);}
 ENDCG }
 Pass{ CGPROGRAM
  #pragma vertex vert
  #pragma fragment f
  #pragma target 3.0
  // pass 3: ambient occlusion from the depth buffer (normal rebuilt from depth, 12 hemisphere samples)
  sampler2D_float _CameraDepthTexture; float4 _AO; // x radius in metres, y strength, z fade distance
  float3 P(float2 u){float d=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,u));return float3((u*2-1)/float2(unity_CameraProjection._m00,unity_CameraProjection._m11)*d,d);}
  float3 H3(float2 u,float k){return frac(sin(float3(dot(u,float2(12.9898,78.233))+k*7.13,dot(u,float2(39.346,11.135))+k*3.71,dot(u,float2(73.156,52.235))+k*5.37))*43758.5453);}
  float4 f(v2f i):SV_Target{
   float3 p=P(i.u);if(p.z>_AO.z)return 1;
   float3 n=normalize(cross(ddy(p),ddx(p)));if(dot(n,p)>0)n=-n;
   float o=0;
   [unroll] for(int k=0;k<12;k++){
    float3 d=normalize(H3(i.u,k)*2-1);if(dot(d,n)<0)d=-d;float s=(k+1)/12.;
    float3 q=p+(d*lerp(.1,1,s*s)+n*.05)*_AO.x;
    float2 u=q.xy*float2(unity_CameraProjection._m00,unity_CameraProjection._m11)/q.z*.5+.5;
    float sd=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,u));
    o+=(sd<q.z-.02?1:0)*smoothstep(0,1,_AO.x/abs(p.z-sd));
   }
   float a=1-o/12*_AO.y*(1-smoothstep(_AO.z*.6,_AO.z,p.z));
   return float4(a,a,a,1);}
 ENDCG }
 Pass{ CGPROGRAM
  #pragma vertex vert
  #pragma fragment f
  // pass 4: darken the lit image by the blurred occlusion
  float4 f(v2f i):SV_Target{float4 c=tex2D(_MainTex,i.u);c.rgb*=tex2D(_Bloom,i.u).r;return c;}
 ENDCG }
}
}
