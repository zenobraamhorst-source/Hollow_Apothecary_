Shader "Hollow Apothecary/Eye Surface"
{
    Properties
    {
        _DemonReveal ("Throat inspection", Range(0,1)) = 0
        _Iris ("Iris", Color) = (.27,.29,.22,1)
        _MedialSide ("Towards nose", Float) = 1
        _EyeState ("Gaze XY and pupil radius", Vector) = (0,0,.004,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 180
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        half4 _Iris;
        float4 _EyeState;
        float _MedialSide;
        half _DemonReveal;
        struct Input { float2 eye; };
        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.eye = v.texcoord.xy;
        }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 coords = IN.eye - _EyeState.xy;
            coords.y /= max(1, _EyeState.w);
            float radius = length(coords);
            float angle = atan2(coords.y, coords.x);
            half fibers = .82 + .1 * sin(angle * 36 + radius * 1700) + .07 * sin(angle * 53);
            half ring = 1 - smoothstep(.0056, .0069, radius);
            // The inspected eye retains a longer pupil when light constricts it.
            // Limit the dark-adapted size to keep a visible rim of iris.
            float reveal = saturate(_DemonReveal);
            float pupilSize = max(_EyeState.z, .0001);
            float2 ovalAxes = float2(min(.78 * pupilSize, .00215),
                                    min(2.04 * pupilSize, .00495));
            float2 axes = lerp(float2(pupilSize, pupilSize), ovalAxes, reveal);
            float2 q = coords / axes;
            q.x *= 1.0 + .09 * reveal * saturate(q.y * q.y);
            // Estimate distance in eye space so the long tips stay softly rounded.
            float radial = length(q);
            float localScale = radial / max(length(q / axes), .00001);
            float edge = (radial - 1.0) * max(localScale, min(axes.x, axes.y));
            half pupil = 1 - smoothstep(-.0004, .0003, edge);
            float corner = saturate(length(IN.eye * float2(58,105)));
            half3 sclera = lerp(half3(.34,.25,.21), half3(.64,.58,.49), 1 - corner);
            half tearDuct = smoothstep(.010, .0165, IN.eye.x * _MedialSide);
            sclera = lerp(sclera, half3(.39,.21,.19), .56 * tearDuct);
            half3 pigment = _Iris.rgb * fibers * lerp(.6, 1, 1 - smoothstep(.0047,.007,radius));
            o.Albedo = lerp(lerp(sclera, pigment, ring), half3(.014,.012,.009), pupil);
            o.Smoothness = .51;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
