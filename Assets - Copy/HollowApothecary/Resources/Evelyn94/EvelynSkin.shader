Shader "Hollow/EvelynPortrait94" {
 Properties {
  _MainTex ("Portrait",2D) = "white" {}
  _Skin ("Skin",Color)=(.85,.59,.46,1)
  _Identity ("Identity", Range(0,1))=1
  _Visible ("Visible", Range(0,1))=1
 }
 SubShader {
 Tags { "RenderType"="Opaque" }
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows addshadow
 #pragma target 3.0
 sampler2D _MainTex;
 fixed4 _Skin;
 half _Identity, _Visible;
 struct Input { float2 uv_MainTex; float4 color : COLOR; };
 void surf(Input IN, inout SurfaceOutputStandard o)
 {
    clip(_Visible-.5);
    fixed3 detail=tex2D(_MainTex,IN.uv_MainTex).rgb;
    o.Albedo=lerp(_Skin.rgb,detail,saturate(IN.color.a * _Identity));
    o.Smoothness=.17;
    o.Metallic=0;
    o.Alpha=1;
 }
 ENDCG
 }
 FallBack "Diffuse"
}
