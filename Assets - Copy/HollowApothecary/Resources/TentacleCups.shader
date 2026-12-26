Shader "HollowApothecary/TentacleCups"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        struct Input { float4 tint; };
        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input,o);
            o.tint = v.color;
        }
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            o.Albedo = i.tint.rgb;
            o.Metallic = 0;
            o.Smoothness = .79;
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
