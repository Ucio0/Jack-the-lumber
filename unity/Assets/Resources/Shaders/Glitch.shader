// Calmer version: slower, smaller flicker and softer colours. The corrupted districts' glitch material from index.html: blocky jitter in world space and a
// flickering palette of cyan, magenta, black, white and green. Time comes from _TTGlitch.
Shader "TT/Glitch" {
Properties { _Cell("Cell scale", Float) = 1 _Jit("Jitter", Float) = 1 }
SubShader {
 Tags{"RenderType"="Opaque"}
 Pass{
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  float _TTGlitch,_Cell,_Jit;
  struct v2f{float4 pos:SV_POSITION;float3 p:TEXCOORD0;};
  v2f vert(appdata_base v){
   v2f o;float t=_TTGlitch;float4 w=mul(unity_ObjectToWorld,v.vertex);float q=.16;float3 g=floor(w.xyz/q)*q;
   float k=step(.965,frac(sin(dot(floor(g.xy*2.+t*2.),float2(12.9,78.2)))*43758.5));
   w.xyz+=k*float3(sin(t*14.+g.y)*.1*_Jit,0.,cos(t*12.+g.x)*.1*_Jit);
   o.p=g;o.pos=mul(UNITY_MATRIX_VP,w);return o;}
  float4 frag(v2f i):SV_Target{
   float t=_TTGlitch;float h=frac(sin(dot(floor(i.p*5.*_Cell+floor(t*2.5)),float3(12.9,78.2,37.7)))*43758.5);
   float3 c=h<.2?float3(0,.62,.6):h<.4?float3(.6,.08,.5):h<.6?float3(.05,.03,.09):h<.8?float3(.7,.7,.76):float3(.28,.62,.2);
   return float4(GammaToLinearSpace(c),1);}
  ENDCG
 }
}
}
