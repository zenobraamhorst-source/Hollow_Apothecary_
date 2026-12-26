Shader "HollowApothecary/ObscuredShape"
{
    Properties
    {
        _Color ("Shade", Color) = (0.1,0.1,0.1,1)
        _Eyes ("Eye surface", Float) = 0
        _Mottle ("Silhouette grain", Range(0,1)) = 0
        _Reveal ("Reveal", Range(0,1)) = 0
        _Plane ("Keep plane", Vector) = (0,0,0,1)
        _WindowFragment ("Window fragment mode", Float) = 0
        _Glint ("Eye reflection", Range(0,1)) = 0
        _PeekEyes ("Window eye line", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            ZTest LEqual
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _Eyes, _Reveal, _WindowFragment, _Glint, _Mottle;
            float4 _Plane, _PeekEyes;
            struct Vertex
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
            };
            struct Pixel
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };
            Pixel vert(Vertex v)
            {
                Pixel o;
                o.position = UnityObjectToClipPos(v.position);
                o.world = mul(unity_ObjectToWorld, v.position).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                UNITY_TRANSFER_FOG(o, o.position);
                return o;
            }
            fixed4 frag(Pixel p) : SV_Target
            {
                clip(dot(float4(p.world, 1), _Plane));
                float3 look = normalize(_WorldSpaceCameraPos - p.world);
                float front = saturate(dot(normalize(p.normal), look));
                float edge = pow(1 - front, 3);
                fixed4 color = fixed4(_Color.rgb * (.65 + .18 * edge + _Reveal * (.34 + .8 * edge)), 1);
                if (_Eyes > .5)
                    color = fixed4(_Color.rgb * (.18 + .36 * smoothstep(.18,.90,front)),1);
                if (_WindowFragment > .5)
                {
                    if (_Eyes > .5)
                    {
                        clip(_Glint - .04);
                        color = _WindowFragment > 1.5 ? fixed4(.88, .91, .86, 1) : fixed4(.82, .79, .69, 1);
                        color.rgb *= _Glint * (.48 + .50 * smoothstep(.08, .73, front));
                    }
                    else
                    {
                        clip(_Reveal - .015);
                        float belowEyes = _PeekEyes.y - p.world.y;
                        float shoulderFalloff = 1 - smoothstep(.19, .62, belowEyes);
                        float edgeLight = smoothstep(.18, .42, edge);
                        color = fixed4(_Color.rgb * (.36 + _Reveal * (1.55 + edgeLight * 3.15) * shoulderFalloff), 1);
                    }
                }
                float grain = frac(sin(dot(floor(p.world * 49), float3(11.13, 61.53, 17.07))) * 23471.713);
                color.rgb *= 1 + _Mottle * ((grain - .48) * .24 + front * _Reveal * .38);
                UNITY_APPLY_FOG(p.fogCoord, color);
                return color;
            }
            ENDCG
        }
    }
    Fallback Off
}
