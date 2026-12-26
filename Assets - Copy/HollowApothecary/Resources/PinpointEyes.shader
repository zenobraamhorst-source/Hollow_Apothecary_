Shader "HollowApothecary/PinpointEyes"
{
    Properties { _Beam ("Flashlight intensity", Float) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            Cull Back
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            float _Beam;
            struct Input { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct Output
            {
                float4 vertex : SV_POSITION;
                float3 eye : TEXCOORD0;
                float3 n : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };
            Output vert(Input v)
            {
                Output o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.eye = _WorldSpaceCameraPos - mul(unity_ObjectToWorld,v.vertex).xyz;
                o.n = UnityObjectToWorldNormal(v.normal);
                UNITY_TRANSFER_FOG(o,o.vertex);
                return o;
            }
            fixed4 frag(Output i) : SV_Target
            {
                float facing = saturate(dot(normalize(i.n),normalize(i.eye)));
                float value = (.14 + _Beam * .78) * smoothstep(.12,.77,facing) * (1-smoothstep(7,11,length(i.eye)));
                fixed4 tint = fixed4(value * float3(.92,.97,1),1);
                UNITY_APPLY_FOG(i.fogCoord,tint);
                return tint;
            }
            ENDCG
        }
    }
    Fallback Off
}
