Shader "HollowApothecary/Schim134"
{
    Properties
    {
        _MainTex ("Anatomical base color", 2D) = "white" {}
        _BumpMap ("Baked skin normal", 2D) = "bump" {}
        _RoughnessMap ("Regional roughness", 2D) = "white" {}
        _OcclusionMap ("Cavity occlusion", 2D) = "white" {}
        _Reveal ("Light on the shape", Range(0,1)) = 0
        _GlimpseShade ("Quiet encounter skin", Range(0.12,1)) = 1
        _Surface ("Skin, oral tissue, eye points or enamel", Float) = 0
        _ClipPlane ("Barrier plane", Vector) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull Back
        LOD 300
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf StandardSpecular fullforwardshadows addshadow
        sampler2D _MainTex, _BumpMap, _RoughnessMap, _OcclusionMap;
        float _Reveal, _Surface, _GlimpseShade;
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
            o.Albedo = skin * lerp(.48, 1, ao) * _GlimpseShade;
            o.Emission = skin * (.12 * saturate(_Reveal)) * _GlimpseShade;
            // Avoid shiny eyeball-like highlights in the dark eye sockets and oral crevices.
            float litSurface = smoothstep(.004, .045, max(skin.r, max(skin.g, skin.b)));
            o.Specular = float3(.0192,.0192,.0192) * lerp(.12, 1, litSurface) * lerp(.25, 1, ao) * lerp(.35, 1, _GlimpseShade);
            o.Smoothness = saturate(.80 * (1 - rough)) * lerp(.08, 1, litSurface);
            o.Occlusion = lerp(.35,1,ao);
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
