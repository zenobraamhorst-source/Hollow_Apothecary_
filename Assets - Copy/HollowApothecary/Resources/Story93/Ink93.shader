Shader "Hollow/Ink93" {
 Properties { _MainTex("Ink",2D)="white"{} }
 SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent"}
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 Cull Off ZWrite Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
 sampler2D _MainTex;
 V vert(appdata_base a){V o;o.p=UnityObjectToClipPos(a.vertex);o.uv=a.texcoord.xy;return o;}
 fixed4 frag(V i):SV_Target {fixed4 v=tex2D(_MainTex,i.uv);v.rgb*=.72;return v;}
 ENDCG
 }
 }
}
