// Transparent variant (alpha map uses the colour map's uv transform, as in three r128) of TT/Std (dirt patches, gravel): colour alpha times the alpha map's green channel.
Shader "TT/Fade" {
Properties {
 _Color("Color",Color)=(1,1,1,1) _MainTex("Map",2D)="white"{} _BumpMap("Normal",2D)="bump"{} _AlphaMap("Alpha map",2D)="white"{}
 _Glossiness("Smoothness",Range(0,1))=0 _Metallic("Metallic",Range(0,1))=0
 _EmissionColor("Emissive",Color)=(0,0,0,1) _EmissionMap("Emissive map",2D)="white"{}
 _Cull("Cull",Float)=2 _OffF("Offset factor",Float)=0 _OffU("Offset units",Float)=0 _ZWrite("ZWrite",Float)=0
 _Cutoff("unused",Float)=0 _VCol("unused",Float)=0 _Wind("unused",Float)=0
}
SubShader {
 Tags{"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"} Cull [_Cull] Offset [_OffF],[_OffU] ZWrite [_ZWrite]
 CGPROGRAM
 #pragma surface surf Standard alpha:fade
 #pragma target 3.0
 sampler2D _MainTex,_BumpMap,_EmissionMap,_AlphaMap; fixed4 _Color,_EmissionColor; half _Glossiness,_Metallic;
 struct Input{float2 uv_MainTex;};
 void surf(Input IN,inout SurfaceOutputStandard o){
  fixed4 c=tex2D(_MainTex,IN.uv_MainTex)*_Color;
  o.Albedo=c.rgb;o.Alpha=c.a*tex2D(_AlphaMap,IN.uv_MainTex).g;
  o.Normal=UnpackNormal(tex2D(_BumpMap,IN.uv_MainTex));
  o.Metallic=_Metallic;o.Smoothness=_Glossiness;
  o.Emission=_EmissionColor.rgb*tex2D(_EmissionMap,IN.uv_MainTex).rgb;
 }
 ENDCG
}
}
