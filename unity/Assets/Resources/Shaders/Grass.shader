// Grass clumps: vertex colours, Lambert, both sides, drawn instanced; the tips sway with the wind
// using each clump's position (in the web game's coordinates, so z is flipped back).
Shader "TT/Grass" {
Properties { _Color("Color",Color)=(1,1,1,1) }
SubShader {
 Tags{"RenderType"="Opaque"} Cull Off
 CGPROGRAM
 #pragma surface surf Lambert vertex:vert
 #pragma target 3.0
 fixed4 _Color;float _TTWind;float4 _TTHero;
 struct Input{float4 color:COLOR;};
 void vert(inout appdata_full v){
  float3 o=float3(unity_ObjectToWorld[0].w,unity_ObjectToWorld[1].w,unity_ObjectToWorld[2].w);
  v.vertex.x+=sin(_TTWind*1.8+o.x*.6-o.z*.4)*v.vertex.y*v.vertex.y*.35;
  float2 d=o.xz-_TTHero.xz;float l=length(d);float k=saturate(1-l/1.6);
  v.vertex.xz+=(d/max(l,.05))*k*k*v.vertex.y*v.vertex.y*.9;
 }
 void surf(Input IN,inout SurfaceOutput o){o.Albedo=IN.color.rgb*_Color.rgb;o.Alpha=1;}
 ENDCG
}
}
