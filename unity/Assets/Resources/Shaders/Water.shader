// Flowing water for the lake and the hunt rivers: drifting layered ripples with bright sun glints, a sky tint at grazing angles,
// deeper colour away from the shore and a soft foam line along the edge of the lake. A negative radius makes it the open sea round an island. No textures; everything is made from world position and time.
Shader "TT/Water" {
Properties { _Center("Lake centre xz and radius", Vector) = (0,0,0,0) _Flow("Flow direction xz", Vector) = (.35,.12,0,0) }
SubShader {
 Tags{"RenderType"="Opaque"}
 Pass{
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  float4 _Center,_Flow;
  struct v2f{float4 pos:SV_POSITION;float3 w:TEXCOORD0;};
  v2f vert(appdata_base v){ v2f o; o.w=mul(unity_ObjectToWorld,v.vertex).xyz; o.pos=UnityObjectToClipPos(v.vertex); return o; }
  float hash(float2 p){ return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
  float vnoise(float2 p){ float2 i=floor(p),f=frac(p); f=f*f*(3.-2.*f);
   return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+float2(1,1)),f.x),f.y); }
  float height(float2 p,float t){
   p+=_Flow.xy*t;
   float h=sin(dot(p,float2(.9,.4))*1.3+t*1.1)*.5+sin(dot(p,float2(-.3,1.))*2.1+t*1.6)*.3+sin(dot(p,float2(.6,-.8))*3.7-t*2.1)*.15;
   h+=(vnoise(p*2.2+float2(t*.35,-t*.2))-.5)*.5+(vnoise(p*5.+float2(-t*.5,t*.3))-.5)*.22;
   return h; }
  float4 frag(v2f i):SV_Target{
   float t=_Time.y; float2 p=i.w.xz; float e=.08;
   float h0=height(p,t); float hx=height(p+float2(e,0),t)-h0, hz=height(p+float2(0,e),t)-h0;
   float3 n=normalize(float3(-hx/e*.16,1.,-hz/e*.16));
   float3 v=normalize(_WorldSpaceCameraPos-i.w); float3 L=normalize(float3(.4,.8,.3));
   float edge=0., d=0.;
   if(_Center.w>0.){ d=length(p-_Center.xy); edge=smoothstep(_Center.w-2.6,_Center.w,d); }
   if(_Center.w<0.){ d=length(p-_Center.xy); edge=1.-smoothstep(-_Center.w,-_Center.w+11.,d); }
   float3 deep=float3(.08,.33,.5), shallow=float3(.22,.68,.74), sky=float3(.72,.88,.98);
   float3 c=lerp(deep,shallow,saturate(.38+h0*.18+edge*.7));
   float caus=pow(abs(sin((p.x+h0*.6)*3.1+t*.6)*sin((p.y-h0*.5)*3.4-t*.5)),4.)*.25; c+=caus*float3(.55,.85,.9);
   float fres=pow(1.-saturate(dot(n,v)),3.)*.55+.05; c=lerp(c,sky,fres);
   float spec=pow(saturate(dot(reflect(-L,n),v)),70.)*1.1; c+=spec*float3(1,.97,.88);
   if(_Center.w>0.){ float foam=edge*saturate(.55+.45*sin(d*8.-t*1.6+vnoise(p*3.)*4.))*smoothstep(_Center.w-.45,_Center.w-.05,d); c=lerp(c,float3(.93,.98,1.),saturate(foam*.8)); }
   if(_Center.w<0.){ // waves rolling in on the beach, and the far sea melting into the horizon
    float s=d+_Center.w, w=vnoise(p*.35+t*.12)*2.4+vnoise(p*2.)*.5, roll=pow(saturate(.5+.5*sin(s*1.15+t*.9+w)),7.);
    float foam=max(roll*edge*.75,1.-smoothstep(.3,1.3+.7*sin(t*.9+w),s)); c=lerp(c,float3(.84,.89,.90),saturate(foam));
    c=lerp(c,float3(.66,.74,.78),saturate((d-75.)/190.)); }
   return float4(GammaToLinearSpace(saturate(c)),1); }
  ENDCG
 }
}
}
