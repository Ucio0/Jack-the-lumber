// The web game's sky dome: gradient, sun glow, fbm clouds and two ridges of far hills.
Shader "TT/Sky" {
Properties { _S("Sun dir",Vector)=(-.7,.4,-.3,0) _H("Horizon",Vector)=(.86,.70,.52,0) _Z("Zenith",Vector)=(.22,.36,.60,0) _Cov("Cover",Float)=.45 }
SubShader {
 Tags{"Queue"="Background" "RenderType"="Background"} Cull Front ZWrite Off
 Pass{
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  float4 _S,_H,_Z;float _Cov;
  struct v2f{float4 pos:SV_POSITION;float3 d:TEXCOORD0;};
  v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.d=normalize(v.vertex.xyz);return o;}
  float n(float2 p){return frac(sin(dot(p,float2(12.9,78.2)))*43758.5);}
  float vn(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3.-2.*f);return lerp(lerp(n(i),n(i+float2(1,0)),f.x),lerp(n(i+float2(0,1)),n(i+1.),f.x),f.y);}
  float fb(float2 p){float a=.5,r=0.;for(int i=0;i<5;i++){r+=a*vn(p);p=p*2.03+7.;a*=.5;}return r;}
  float4 frag(v2f i):SV_Target{
   float3 d=normalize(i.d),s=normalize(_S.xyz);float h=max(d.y,0.),a=max(dot(d,s),0.);
   float3 c=lerp(_H.xyz,_Z.xyz,pow(h,.45));
   c=lerp(c,float3(1.,.66,.36),pow(a,3.)*(1.-h)*.7);
   float2 p=d.xz/(d.y+.12)*1.6;float cl=smoothstep(_Cov,_Cov+.35,fb(p));
   c=lerp(c,lerp(float3(.55,.45,.50),float3(1.,.80,.60),pow(a,2.)*.8+.2),cl*smoothstep(.02,.18,h)*.85);
   float ang=atan2(d.z,d.x);
   for(int k0=0;k0<2;k0++){float k=(float)k0,m=.075-k*.03+fb(float2(ang*(5.+k*4.)+k*9.,k))*(.16-k*.06);
    c=lerp(c,lerp(float3(.55,.50,.56),float3(.36,.36,.36),k),1.-smoothstep(m-.002,m+.002,d.y));}
   c+=float3(1.,.82,.5)*(smoothstep(.9993,.9997,a)*5.+pow(a,40.)*.45);
   return float4(pow(max(c,float3(0,0,0)),float3(2.2,2.2,2.2)),1.);
  }
  ENDCG
 }
}
}
