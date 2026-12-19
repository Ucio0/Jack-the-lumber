// The corrupted districts' glitch material from index.html: blocky jitter in world space and a
// flickering palette of cyan, magenta, black, white and green. Time comes from _TTGlitch.
Shader "TT/Glitch" {
SubShader {
 Tags{"RenderType"="Opaque"}
 Pass{
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  float _TTGlitch;
  struct v2f{float4 pos:SV_POSITION;float3 p:TEXCOORD0;};
  v2f vert(appdata_base v){
   v2f o;float t=_TTGlitch;float4 w=mul(unity_ObjectToWorld,v.vertex);float q=.16;float3 g=floor(w.xyz/q)*q;
   float k=step(.9,frac(sin(dot(floor(g.xy*2.+t*7.),float2(12.9,78.2)))*43758.5));
   w.xyz+=k*float3(sin(t*40.+g.y)*.35,0.,cos(t*37.+g.x)*.35);
   o.p=g;o.pos=mul(UNITY_MATRIX_VP,w);return o;}
  float4 frag(v2f i):SV_Target{
   float t=_TTGlitch;float h=frac(sin(dot(floor(i.p*5.+floor(t*9.)),float3(12.9,78.2,37.7)))*43758.5);
   float3 c=h<.2?float3(0,1,.95):h<.4?float3(1,0,.8):h<.6?float3(.02,.02,.02):h<.8?float3(.95,.95,.95):float3(.4,1,.2);
   return float4(GammaToLinearSpace(c),1);}
  ENDCG
 }
}
}
