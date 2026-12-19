// three.js MeshBasicMaterial: unlit colour times map, blend set from script.
Shader "TT/Basic" {
Properties { _Color("Color",Color)=(1,1,1,1) _MainTex("Map",2D)="white"{} _Cull("Cull",Float)=2 _Src("Src",Float)=1 _Dst("Dst",Float)=0 _ZWrite("ZWrite",Float)=1 _Fog("Fog",Float)=1 _OffF("Offset factor",Float)=0 _OffU("Offset units",Float)=0 }
SubShader {
 Tags{"RenderType"="Transparent"} Cull [_Cull] Blend [_Src] [_Dst] ZWrite [_ZWrite] Offset [_OffF],[_OffU]
 Pass{
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile_fog
  #include "UnityCG.cginc"
  sampler2D _MainTex;float4 _MainTex_ST;float4 _Color;float _Fog;
  struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;UNITY_FOG_COORDS(1)};
  v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=TRANSFORM_TEX(v.texcoord,_MainTex);UNITY_TRANSFER_FOG(o,o.pos);return o;}
  float4 frag(v2f i):SV_Target{float4 c=tex2D(_MainTex,i.uv)*_Color;if(_Fog>0){UNITY_APPLY_FOG(i.fogCoord,c);}return c;}
  ENDCG
 }
}
}
