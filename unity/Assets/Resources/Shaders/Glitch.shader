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
   float k=step(.995,frac(sin(dot(floor(g.xy*2.+t*.6),float2(12.9,78.2)))*43758.5));
   w.xyz+=k*float3(sin(t*5.+g.y)*.03*_Jit,0.,cos(t*4.+g.x)*.03*_Jit);
   o.p=g;o.pos=mul(UNITY_MATRIX_VP,w);return o;}
  float4 frag(v2f i):SV_Target{
   float t=_TTGlitch;float h=frac(sin(dot(floor(i.p*5.*_Cell+floor(t*.35)),float3(12.9,78.2,37.7)))*43758.5);
   float3 c=h<.2?float3(0,.34,.33):h<.4?float3(.34,.05,.28):h<.6?float3(.04,.025,.07):h<.8?float3(.36,.36,.4):float3(.15,.34,.11);
   return float4(GammaToLinearSpace(c),1);}
  ENDCG
 }
}
}
