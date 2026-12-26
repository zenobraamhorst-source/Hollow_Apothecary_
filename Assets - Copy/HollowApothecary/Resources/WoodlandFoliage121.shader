Shader "Hollow Apothecary/Volumetric Woodland 121"
{
    Properties
    {
        _MainTex ("Leaf veins",2D) = "white" {}
        _Color ("Leaf tint",Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard fullforwardshadows
        sampler2D _MainTex;
        fixed4 _Color;
        struct Input { float2 uv_MainTex; float facing : VFACE; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            // Standard handles the actual flashlight, forward/deferred and point lamps.
            // Back faces of the more distant legacy canopy still receive correct lighting.
            o.Albedo = saturate(tex2D(_MainTex,IN.uv_MainTex).rgb * _Color.rgb * 1.65h);
            o.Normal = fixed3(0,0,IN.facing>=0 ? 1 : -1);
            o.Smoothness = .24;
            o.Metallic = 0;
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
