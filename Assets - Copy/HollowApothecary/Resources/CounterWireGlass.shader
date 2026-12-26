Shader "HollowApothecary/CounterWireGlass"
{
    Properties { _MainTex ("Embedded wire RGBA", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
        Cull Back
        ZWrite On
        CGPROGRAM
        #pragma surface surf Lambert fullforwardshadows noambient novertexlights nolightmap exclude_path:deferred
        #pragma target 3.0
        sampler2D _MainTex;
        float _WireMains;
        float4 _WireBeamPosition, _WireBeamDirection;
        struct Input { float2 uv_MainTex; float3 worldPos; };
        void surf(Input IN, inout SurfaceOutput o)
        {
            fixed4 tex = tex2D(_MainTex, IN.uv_MainTex);
            clip(tex.a - .38);
            // No emission, reflections, ambient or unattenuated vertex lights.
            float3 offset = IN.worldPos - _WireBeamPosition.xyz;
            float alignment = dot(normalize(offset + float3(0.00001,0,0)), _WireBeamDirection.xyz);
            float beam = _WireBeamPosition.w * smoothstep(_WireBeamDirection.w,
                min(1.0, _WireBeamDirection.w + .09), alignment);
            float available = saturate(max(_WireMains, beam));
            o.Albedo = lerp(half3(.065,.061,.057), half3(.15,.14,.13),
                saturate(dot(tex.rgb, half3(.333,.333,.333)))) * available;
            o.Emission = 0;
            o.Specular = 0;
            o.Gloss = 0;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack Off
}
