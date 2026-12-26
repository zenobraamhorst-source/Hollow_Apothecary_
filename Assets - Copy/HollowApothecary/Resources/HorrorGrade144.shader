Shader "Hidden/HollowApothecary/HorrorGrade144"
{
    Properties { _MainTex ("Source", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 frag(v2f_img i) : SV_Target
            {
                float4 source = tex2D(_MainTex, i.uv);
                float3 c = max(source.rgb, 0.0);
                #ifndef UNITY_COLORSPACE_GAMMA
                c = LinearToGammaSpace(c);
                #endif
                float luma = dot(c, float3(.2126, .7152, .0722));
                // Muted film palette, slightly cold shadows, warm lamp highlights.
                // Keep black black; do not lower the exposure of the midtones.
                float shadow = (1.0 - smoothstep(.08, .58, luma)) * smoothstep(.0, .08, luma);
                float highlight = smoothstep(.4, .94, luma);
                // Retain distinct symptom colours (especially eyes and skin).
                c = lerp(c, luma.xxx, .16 + .10 * shadow);
                c *= 1.0 + shadow * float3(-.12, .035, .12)
                         + highlight * float3(.055, .012, -.064);
                // Open the midtones without turning unlit exteriors grey.
                c += c * (1.0 - saturate(c)) * .025;
                float2 edge = (i.uv - .5) * 2.0;
                float vignette = smoothstep(.70, 1.40, length(edge));
                c *= 1.0 - .037 * vignette;
                c = max(c, 0.0);
                #ifndef UNITY_COLORSPACE_GAMMA
                c = GammaToLinearSpace(c);
                #endif
                return float4(c, source.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
