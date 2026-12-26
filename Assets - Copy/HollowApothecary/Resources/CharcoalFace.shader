Shader "HollowApothecary/CharcoalFace"
{
    Properties
    {
        _MainTex ("Charcoal portrait", 2D) = "black" {}
        _Beam ("Flashlight intensity", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Beam;
            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 off = (i.uv - .5) * 2;
                float oval = 1 - smoothstep(.60, 1.15, length(off));
                fixed3 photo = tex2D(_MainTex, i.uv).rgb;
                float left = 1 - smoothstep(.002, .010, distance(i.uv, float2(.297, .608)));
                float right = 1 - smoothstep(.002, .009, distance(i.uv, float2(.659, .722)));
                float eyes = max(left, right);
                return fixed4(photo * (.17 + _Beam * 3.14) + eyes * (.44 + .26 * _Beam),
                    oval * saturate(eyes * .72 + _Beam * 1.20));
            }
            ENDCG
        }
    }
}
