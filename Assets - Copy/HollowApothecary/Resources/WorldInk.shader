Shader "HollowApothecary/WorldInk"
{
    Properties
    {
        _MainTex ("Font Atlas", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest+25" "RenderType"="TransparentCutout" }
        Lighting Off
        Cull Off
        ZTest LEqual
        ZWrite On
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            #define INK_LIGHT_COUNT 13
            float4 _InkLights[INK_LIGHT_COUNT], _InkDirections[INK_LIGHT_COUNT], _InkFalloff[INK_LIGHT_COUNT];
            struct Input
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 ink : COLOR;
            };
            struct Varying
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 ink : COLOR;
                float3 world : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };
            Varying vert(Input v)
            {
                Varying o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.ink = v.ink;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                UNITY_TRANSFER_FOG(o, o.position);
                return o;
            }
            fixed4 frag(Varying i) : SV_Target
            {
                fixed4 color = i.ink;
                color.a *= tex2D(_MainTex, i.uv).a;
                clip(color.a - 0.17);
                float level = .012;
                [unroll] for (int n = 0; n < INK_LIGHT_COUNT; n++)
                {
                    float3 offset = i.world - _InkLights[n].xyz;
                    float distance = max(.01, length(offset));
                    float edge = dot(offset / distance, _InkDirections[n].xyz);
                    float spread = smoothstep(_InkDirections[n].w, max(_InkDirections[n].w + .01, _InkFalloff[n].x), edge);
                    float range = 1 - smoothstep(.23, .99, distance / max(.01, _InkLights[n].w));
                    level += spread * range * _InkFalloff[n].y / (1 + distance * .27);
                }
                color.rgb *= saturate(level);
                UNITY_APPLY_FOG(i.fogCoord, color);
                return color;
            }
            ENDCG
        }
    }
    Fallback Off
}
