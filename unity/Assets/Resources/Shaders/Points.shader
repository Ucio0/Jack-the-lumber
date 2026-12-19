// three.js Points: camera-facing squares, sized like PointsMaterial with size attenuation.
Shader "TT/Points" {
Properties { _Color("Color",Color)=(1,1,1,1) _MainTex("Map",2D)="white"{} _Size("Size",Float)=.2 _Opacity("Opacity",Float)=1 _Src("Src",Float)=5 _Dst("Dst",Float)=10 _Fog("Fog",Float)=0 _K("Size factor",Float)=.7265 }
SubShader {
 Tags{"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"} Cull Off ZWrite Off Blend [_Src] [_Dst]
 Pass{
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile_fog
  #include "UnityCG.cginc"
  sampler2D _MainTex;float4 _Color;float _Size,_Opacity,_Fog,_K;
  struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;UNITY_FOG_COORDS(1)};
  v2f vert(appdata_base v){v2f o;float3 vp=UnityObjectToViewPos(v.vertex);float2 c=v.texcoord.xy*2-1;vp.xy+=c*_Size*_K*.5;
   o.pos=mul(UNITY_MATRIX_P,float4(vp,1));o.uv=v.texcoord.xy;UNITY_TRANSFER_FOG(o,o.pos);return o;}
  float4 frag(v2f i):SV_Target{float4 c=tex2D(_MainTex,i.uv)*_Color;c.a*=_Opacity;if(_Fog>0){UNITY_APPLY_FOG(i.fogCoord,c);}return c;}
  ENDCG
 }
}
}
