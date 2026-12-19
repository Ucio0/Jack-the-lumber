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
}
}
