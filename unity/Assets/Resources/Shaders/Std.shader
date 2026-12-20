// three.js MeshStandardMaterial look-alike: map, normal map, emissive map,
// optional vertex colours, alpha test, two sides, polygon offset and leaf wind.
Shader "TT/Std" {
Properties {
 _Color("Color",Color)=(1,1,1,1) _MainTex("Map",2D)="white"{} _BumpMap("Normal",2D)="bump"{}
 _Glossiness("Smoothness",Range(0,1))=0 _Metallic("Metallic",Range(0,1))=0
 _EmissionColor("Emissive",Color)=(0,0,0,1) _EmissionMap("Emissive map",2D)="white"{}
 _Cutoff("Alpha test",Float)=0 _VCol("Vertex colours",Float)=0 _Wind("Wind",Float)=0
 _SSS("Leaf translucency",Float)=0 _Cull("Cull",Float)=2 _OffF("Offset factor",Float)=0 _OffU("Offset units",Float)=0
}
SubShader {
 Tags{"RenderType"="Opaque"} Cull [_Cull] Offset [_OffF],[_OffU]
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
 #pragma target 3.0
 sampler2D _MainTex,_BumpMap,_EmissionMap; fixed4 _Color,_EmissionColor; half _Glossiness,_Metallic,_Cutoff,_VCol,_Wind,_SSS; float _TTWind;
 struct Input{float2 uv_MainTex;float4 color:COLOR;float3 worldPos;};
 void vert(inout appdata_full v){
  if(_Wind>0){float3 p=v.vertex.xyz;v.vertex.x+=sin(_TTWind*1.4+p.y*1.7+p.z)*.05;v.vertex.z+=cos(_TTWind*1.1+p.x*1.9)*.04;}
 }
 void surf(Input IN,inout SurfaceOutputStandard o){
  fixed4 c=tex2D(_MainTex,IN.uv_MainTex)*_Color;
  if(_VCol>0)c.rgb*=IN.color.rgb;
  clip(c.a-_Cutoff+(_Cutoff>0?0:1));
  o.Albedo=c.rgb;o.Alpha=1;
  o.Normal=UnpackNormal(tex2D(_BumpMap,IN.uv_MainTex));
  o.Metallic=_Metallic;o.Smoothness=_Glossiness;
  o.Emission=_EmissionColor.rgb*tex2D(_EmissionMap,IN.uv_MainTex).rgb;
  // subsurface scattering fake: leaves glow when you look at them against the sun
  if(_SSS>0){float3 v=normalize(_WorldSpaceCameraPos-IN.worldPos);float b=pow(saturate(-dot(v,normalize(_WorldSpaceLightPos0.xyz))),2.5);o.Emission+=c.rgb*_LightColor0.rgb*b*_SSS*.35;}
 }
 ENDCG
}
FallBack "Diffuse"
}
