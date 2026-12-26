Shader "Hollow Apothecary/Forest Foliage"
{
    Properties
    {
        _MainTex ("Leaf veins", 2D) = "white" {}
        _Color ("Leaf tint", Color) = (.27,.30,.21,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard fullforwardshadows
        sampler2D _MainTex;
        half4 _Color;
        struct Input { float2 uv_MainTex; float facing : VFACE; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            o.Albedo = tex2D(_MainTex, IN.uv_MainTex).rgb * _Color.rgb;
            o.Normal = fixed3(0, 0, IN.facing >= 0 ? 1 : -1);
            o.Smoothness = .19;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
