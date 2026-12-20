// Ground with texture splatting: the grass map blends into a dirt map through a turbulence mask
// (fractal |noise| in world space), plus a slow tint so big flat areas never look tiled.
Shader "TT/Ground" {
Properties {
 _Color("Color",Color)=(1,1,1,1) _MainTex("Grass",2D)="white"{} _BumpMap("Normal",2D)="bump"{} _Tex2("Dirt",2D)="white"{}
 _Glossiness("Smoothness",Range(0,1))=0 _Metallic("Metallic",Range(0,1))=0
}
SubShader {
 Tags{"RenderType"="Opaque"}
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows
 #pragma target 3.0
 sampler2D _MainTex,_BumpMap,_Tex2; fixed4 _Color; half _Glossiness,_Metallic;
 struct Input{float2 uv_MainTex;float2 uv_Tex2;float3 worldPos;};
 float hh(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float vn(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hh(i),hh(i+float2(1,0)),f.x),lerp(hh(i+float2(0,1)),hh(i+float2(1,1)),f.x),f.y);}
 float turb(float2 p){float s=0,a=.5;for(int i=0;i<4;i++){s+=a*abs(vn(p)*2-1);p*=2.03;a*=.5;}return s;}
 void surf(Input IN,inout SurfaceOutputStandard o){
  fixed3 g=tex2D(_MainTex,IN.uv_MainTex).rgb, d=tex2D(_Tex2,IN.uv_Tex2).rgb;
  float t=turb(IN.worldPos.xz*.09);
  float m=smoothstep(.27,.5,t)*.55;
  float tint=.88+.24*vn(IN.worldPos.xz*.035);
  o.Albedo=lerp(g,d,m)*_Color.rgb*tint;
  o.Normal=UnpackNormal(tex2D(_BumpMap,IN.uv_MainTex));
  o.Metallic=_Metallic;o.Smoothness=_Glossiness;o.Alpha=1;
 }
 ENDCG
}
FallBack "Diffuse"
}
