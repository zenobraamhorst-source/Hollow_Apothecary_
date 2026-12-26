Shader "HollowApothecary/FrontLettering"
{
    Properties { _MainTex ("Font atlas", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="AlphaTest+30" "RenderType"="TransparentCutout" }
        Cull Off
        ZTest LEqual
        ZWrite On
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 tint : COLOR; };
            struct Output
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 tint : COLOR;
                float front : TEXCOORD1;
            };
            Output vert(Input v)
            {
                Output o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.tint = v.tint;
                float3 from = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 front = UnityObjectToWorldNormal(float3(0, 0, -1));
                o.front = dot(front, _WorldSpaceCameraPos - from);
                return o;
            }
            fixed4 frag(Output i) : SV_Target
            {
                clip(i.front - .001);
                fixed4 color = i.tint;
                color.a *= tex2D(_MainTex, i.uv).a;
                clip(color.a - .17);
                return color;
            }
            ENDCG
        }
    }
}
