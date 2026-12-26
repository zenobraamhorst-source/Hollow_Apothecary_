Shader "HollowApothecary/BleedingWalls"
{
    Properties
    {
        _Progress ("Coverage", Range(0,1)) = 0
        _FlowTime ("Flow time", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Geometry+10" "RenderType"="Opaque" }
        Offset -1, -1
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows noshadow
        #pragma target 3.0
        float _Progress, _FlowTime;
        struct Input { float3 worldPos; };

        float wallRandom83(float n)
        {
            float a = frac(n * .1031);
            a *= a + 33.33;
            return frac(a * (a + a));
        }

        float wallNoise83(float x)
        {
            float f = frac(x);
            float i = floor(x);
            return lerp(wallRandom83(i), wallRandom83(i+1.), f*f*(3.-2.*f));
        }

        // Negative inside the fluid. Each lane is bounded so that shifting the
        // centre cannot cut the rounded end off at a neighbouring lane.
        float run83(float u, float y, float edge, float time01, float spacing, float seed)
        {
            float coord = u / spacing + seed;
            float cell = floor(coord);
            float id = cell + seed * 13.17;
            float a = wallRandom83(id);
            float b = wallRandom83(id+19.21);
            float c = wallRandom83(id+42.51);
            float d = wallRandom83(id+7.82);
            float start = .012 + b*.31;
            float grow = smoothstep(start, start + .07 + d*.18, time01);
            float surge = smoothstep(.34 + .30*c, .78 + .17*c, time01);
            float run = (.08 + a*a*.64 + .14*surge) * grow * (1.-smoothstep(.76,1.,time01));
            float centre = .30 + .40*c;
            float meander = .046*sin(y*(4.1 + 6.*b) + a*38.) + .019*sin(y*17.+c*11.);
            float dx = (frac(coord) - centre - meander)*spacing;
            float radius = spacing*(.049 + .076*d)*grow;
            float tip = edge - run;
            float dy = tip - y;
            float neck = radius*(.78 + .12*sin(14.*y+21.*a) + .1*sin(y*27. + 8.*d));
            float stem = length(float2(dx, max(dy,0.))) - neck;
            float bead = length(float2(dx, dy*.84)) - radius*1.37;
            float k = max(.0001, .52*radius);
            float join = max(k-abs(stem-bead),0.);
            float flow = min(stem,bead) - join*join*(.25/k);
            return flow + (1.-smoothstep(.0,.12,grow))*.08;
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 p = IN.worldPos;
            float t = saturate(_Progress);
            float u = p.x + 1.037*p.z;
            float broad = wallNoise83(u*1.81+27.1);
            float jitter = wallNoise83(u*6.37+3.09);
            float edge = 3.27 - 3.63*t + (.43*(broad-.5) + .114*(jitter-.5)
                         + .026*(wallNoise83(21.3*u)-.5))*saturate(t*16.);
            // Stable horizontal lanes and independent, accelerating downward tips.
            float wide = run83(u,p.y,edge,t,.231,15.7);
            float narrow = run83(u,p.y,edge,t,.117,63.4);
            float body = edge-p.y;
            float trail = min(wide,narrow);
            float blend = max(.032-abs(trail-body),0.);
            float dist = min(body,trail)-blend*blend*(.25/.032);
            clip(-dist);
            float warp = .007*sin(p.y*6.7+u*1.83) + .003*sin(p.y*12.1+u*3.71);
            float grain = wallNoise83((u+warp)*43.7);
            float flow = wallNoise83((u+warp)*12.83 + .11*sin((p.y+_FlowTime*.29)*4.7));
            float band = saturate(.34 + .29*flow + .18*grain + .12*broad);
            float meniscus = 1.-smoothstep(.0,.016,-dist);
            float wet = saturate(band+.19*meniscus);
            o.Albedo = lerp(float3(.092,.0018,.004),float3(.43,.012,.018),wet);
            o.Metallic = 0;
            o.Smoothness = saturate(.54+.24*grain+.13*meniscus);
            o.Emission = float3(.009,.0002,.0004);
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack Off
}
