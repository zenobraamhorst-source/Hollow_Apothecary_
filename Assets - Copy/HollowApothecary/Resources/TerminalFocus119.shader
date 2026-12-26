Shader "Hidden/HollowApothecary/TerminalFocus119"
{
    Properties
    {
        _MainTex ("Live camera image", 2D) = "white" {}
        _FocusDepth ("Computer distance", Float) = 0.8
        _Strength ("Focus pull", Range(0, 1)) = 1
        _Radius ("Background blur radius", Float) = 12
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float _FocusDepth, _Strength, _Radius;

            // Built-in forward rendering can flip the depth texture relative to
            // the colour image with MSAA on Direct3D.
            float EyeDepth(float2 uv)
            {
                #if UNITY_UV_STARTS_AT_TOP
                if (_MainTex_TexelSize.y < 0.0) uv.y = 1.0 - uv.y;
                #endif
                return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv));
            }

            float BackgroundMask(float depth)
            {
                // Screen housing and objects lying in front of it are in focus.
                return smoothstep(_FocusDepth + 0.24, _FocusDepth + 0.84, depth);
            }

            void Tap(float2 uv, float2 offset, inout half3 sum, inout half weight)
            {
                float2 halfTexel = abs(_MainTex_TexelSize.xy) * 0.5;
                float2 at = clamp(uv + offset, halfTexel, 1.0 - halfTexel);
                // Don't smear sharp green screen text or the monitor casing into
                // the soft background along the computer's silhouette.
                half w = smoothstep(_FocusDepth + 0.15, _FocusDepth + 0.31, EyeDepth(at));
                sum += tex2D(_MainTex, at).rgb * w;
                weight += w;
            }

            half4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                half4 center = tex2D(_MainTex, uv);
                float soft = BackgroundMask(EyeDepth(uv)) * saturate(_Strength);
                if (soft < 0.003) return center;

                float2 radius = abs(_MainTex_TexelSize.xy) * _Radius * soft;
                half3 sum = center.rgb * 1.35h;
                half weight = 1.35h;

                // Two staggered rings: live, smooth blur without downsampling
                // the physical CRT. Background silhouettes remain recognizable.
                Tap(uv, radius * float2( 0.92, 0.00), sum, weight);
                Tap(uv, radius * float2( 0.65, 0.65), sum, weight);
                Tap(uv, radius * float2( 0.00, 0.92), sum, weight);
                Tap(uv, radius * float2(-0.65, 0.65), sum, weight);
                Tap(uv, radius * float2(-0.92, 0.00), sum, weight);
                Tap(uv, radius * float2(-0.65,-0.65), sum, weight);
                Tap(uv, radius * float2( 0.00,-0.92), sum, weight);
                Tap(uv, radius * float2( 0.65,-0.65), sum, weight);
                Tap(uv, radius * float2( 0.39, 0.16), sum, weight);
                Tap(uv, radius * float2(-0.16, 0.39), sum, weight);
                Tap(uv, radius * float2(-0.39,-0.16), sum, weight);
                Tap(uv, radius * float2( 0.16,-0.39), sum, weight);

                return half4(lerp(center.rgb, sum / max(weight, 0.001h), soft), center.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
