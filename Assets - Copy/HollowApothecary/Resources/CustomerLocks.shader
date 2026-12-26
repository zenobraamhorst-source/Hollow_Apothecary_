Shader "HollowApothecary/Customer Locks"
{
    Properties
    {
        _MainTex ("Hair fibres", 2D) = "white" {}
        _Color ("Hair pigment", Color) = (1,1,1,1)
        _Cutoff ("Strand coverage", Range(0,1)) = .41
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf StandardSpecular alphatest:_Cutoff addshadow fullforwardshadows
        sampler2D _MainTex;
        fixed4 _Color;
        struct Input { float2 uv_MainTex; float facing : VFACE; };
        void surf(Input i, inout SurfaceOutputStandardSpecular o)
        {
            fixed4 fibres = tex2D(_MainTex, i.uv_MainTex);
            o.Albedo = fibres.rgb * _Color.rgb;
            o.Normal = float3(0, 0, i.facing >= 0 ? 1 : -1);
            o.Specular = float3(.016,.014,.012);
            o.Smoothness = .12;
            o.Alpha = fibres.a;
        }
        ENDCG
    }
    FallBack "Transparent/Cutout/Diffuse"
}
