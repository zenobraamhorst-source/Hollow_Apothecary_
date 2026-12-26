Shader "Hollow Apothecary/Night Glass"
{
    Properties { _MainTex ("Rain", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct Vertex { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct Pixel { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float height : TEXCOORD1; };
            Pixel vert(Vertex v)
            {
                Pixel o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.height = mul(unity_ObjectToWorld, v.vertex).y;
                return o;
            }
            fixed4 frag(Pixel p) : SV_Target
            {
                fixed4 drops = tex2D(_MainTex, p.uv);
                float upper = smoothstep(1.02, 1.80, p.height);
                float edge = smoothstep(.32,.50,max(abs(p.uv.x - .5),abs(p.uv.y - .5)));
                float ripple = sin(p.uv.x * 41 + p.uv.y * 10) * .027;
                fixed3 glass = lerp(fixed3(.003,.004,.0045), fixed3(.048,.066,.067), drops.a * .70 + edge * .21);
                return fixed4(glass, saturate(.13 + upper * .48 + edge * .12 + drops.a * .34 + ripple));
            }
            ENDCG
        }
    }
}
