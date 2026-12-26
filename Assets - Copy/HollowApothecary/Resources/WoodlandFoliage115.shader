Shader "Hollow Apothecary/Woodland Foliage 115"
{
    Properties
    {
        _MainTex ("Leaf texture", 2D) = "white" {}
        _Color ("Leaf tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf ForestSoft fullforwardshadows exclude_path:deferred
        sampler2D _MainTex;
        half4 _Color;
        struct Input { float2 uv_MainTex; };

        // Thin leaves receive light on either side. Use the actual light color
        // and attenuation: there is no always-on emissive glow in darkness.
        half4 LightingForestSoft(SurfaceOutput s, half3 lightDir, half atten)
        {
            half wrapped = .32h + .68h * abs(dot(normalize(s.Normal), normalize(lightDir)));
            return half4(s.Albedo * _LightColor0.rgb * (wrapped * atten), s.Alpha);
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            fixed3 tex = tex2D(_MainTex, IN.uv_MainTex).rgb * _Color.rgb;
            o.Albedo = saturate(tex * 1.65h);
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
