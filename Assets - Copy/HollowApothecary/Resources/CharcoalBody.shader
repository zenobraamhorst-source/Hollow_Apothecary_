Shader "HollowApothecary/CharcoalBody"
{
    Properties
    {
        _MainTex ("Anatomical base color", 2D) = "white" {}
        _BumpMap ("Baked skin normal", 2D) = "bump" {}
        _RoughnessMap ("Regional roughness", 2D) = "white" {}
        _OcclusionMap ("Cavity occlusion", 2D) = "white" {}
        _Reveal ("Light on the shape", Range(0,1)) = 0
        _Surface ("Skin, oral tissue, eye points or enamel", Float) = 0
        _ClipPlane ("Barrier plane", Vector) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 300
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf StandardSpecular fullforwardshadows addshadow
        sampler2D _MainTex, _BumpMap, _RoughnessMap, _OcclusionMap;
        float _Reveal, _Surface;
        float4 _ClipPlane;
        struct Input
        {
            float2 uv_MainTex;
            float2 uv_BumpMap;
            float3 worldPos;
        };
        void surf(Input i, inout SurfaceOutputStandardSpecular o)
        {
            clip(dot(float4(i.worldPos,1),_ClipPlane));
            float3 skin = tex2D(_MainTex, i.uv_MainTex).rgb;
            float rough = tex2D(_RoughnessMap, i.uv_MainTex).r;
            float ao = tex2D(_OcclusionMap, i.uv_MainTex).r;
            o.Normal = UnpackNormal(tex2D(_BumpMap, i.uv_BumpMap));
            o.Albedo = skin * lerp(.28, 1, ao);
            o.Specular = float3(.0192,.0192,.0192) * lerp(.25, 1, ao);
            o.Smoothness = saturate(1 - rough);
            o.Occlusion = lerp(.35,1,ao);
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
