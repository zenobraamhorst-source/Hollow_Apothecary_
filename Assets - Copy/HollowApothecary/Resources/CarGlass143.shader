Shader "HollowApothecary/CarGlass143"
{
    Properties { _Tint ("Glass tint and alpha", Color) = (.31,.43,.50,.15) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            fixed4 _Tint;
            struct V { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct F { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; UNITY_FOG_COORDS(2) };
            F vert(V v) { F o; o.pos=UnityObjectToClipPos(v.vertex); o.world=mul(unity_ObjectToWorld,v.vertex).xyz; o.normal=UnityObjectToWorldNormal(v.normal); UNITY_TRANSFER_FOG(o,o.pos); return o; }
            fixed4 frag(F i) : SV_Target
            {
                float3 view=normalize(_WorldSpaceCameraPos-i.world);
                float grazing=pow(1-saturate(abs(dot(normalize(i.normal),view))),3);
                fixed4 c=fixed4(_Tint.rgb*(.18+.23*grazing),saturate(_Tint.a+.27*grazing));
                UNITY_APPLY_FOG(i.fogCoord,c);
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
