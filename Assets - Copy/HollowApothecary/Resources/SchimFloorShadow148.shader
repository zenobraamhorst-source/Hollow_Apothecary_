Shader "HollowApothecary/SchimFloorShadow148"
{
    Properties { _Opacity("Opacity", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent+15" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Opacity;
            struct V { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct F { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            F vert(V v) { F o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; return o; }
            fixed4 frag(F i):SV_Target
            {
                float x=(i.uv.x-.5)*2;
                float z=i.uv.y;
                float width=lerp(.82,.31,z);
                float penumbra=1-smoothstep(width*.32,width,abs(x+.14*z));
                float lengthFade=(1-smoothstep(.22,1,z))*smoothstep(0,.085,z);
                return fixed4(0,0,0,_Opacity*penumbra*lengthFade);
            }
            ENDCG
        }
    }
}
