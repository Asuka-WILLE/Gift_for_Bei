Shader "TuanTuanTown/Weather"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+12" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _Climate, _Funnel;
            half4 _TTT_DayNightTint;
            half _TTT_WorldLoopActive;

            struct Output
            {
                float4 pos : SV_POSITION;
                float3 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Output Vert(float3 seed : POSITION, float2 uv : TEXCOORD0)
            {
                Output o = (Output)0;
                float kind = seed.x, a = seed.y, b = seed.z;
                float strength = kind < .5 ? _Climate.x : kind < 1.5 ? _Climate.y : kind < 3.5 ? _Climate.z : _Funnel.w;
                if (strength <= 0) { o.pos = float4(2,2,2,1); return o; }
                float t = _Climate.w, u = uv.x, v = uv.y;
                float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                float3 view = -UNITY_MATRIX_V[2].xyz;
                float2 focus = _WorldSpaceCameraPos.xz + view.xz * clamp(_WorldSpaceCameraPos.y/max(.25,-view.y),3.,72.);
                float phase = a*6.283 + b*37.;
                float2 origin = float2(a,b)*48.;
                float3 p = 0;
                float3 tint = float3(.73,.91,1.);
                float alpha = 1;
                float spin = phase + t*(1.+a*2.);
                float size = .035+.055*frac(a*13.);
                float3 axis = right*cos(spin)+up*sin(spin);
                float3 perp = up*cos(spin)-right*sin(spin);
                float3 card = (axis*(2*u-1)+perp*v)*size;

                if (kind < .5)
                {
                    float cycle = frac(t*(1.04+.42*a)+b*41.);
                    origin.x += 1.85*t;
                    // End each flight with a tiny rebound, anchored at the impact point.
                    float rebound = saturate((cycle-.9)*10.);
                    float fall = saturate(cycle/.9);
                    float3 streak = right*v*(.015+.015*a) + float3(-.126,1,0)*u*(.14+.23*frac(b*37.));
                    float3 splash = (right*v + up*(2*u-1))*.033;
                    origin.x -= rebound*.185/(1.04+.42*a);
                    origin.y += (a-.5)*rebound*.36;
                    p = float3(0,12.*(1.-fall)+.13*sin(rebound*3.14159),0) +
                        lerp(streak,splash,saturate(rebound*14.));
                    alpha = (.33+.39*a)*smoothstep(0.,.12,cycle)*(1.-rebound);
                    tint = lerp(float3(.39,.68,.88),float3(.88,.97,1.),a);
                }
                else if (kind < 2.5)
                {
                    bool flake = kind < 1.5;
                    float cycle = frac(t*(.078+.09*a)+b*11.);
                    origin += float2((flake ? .68 : 6.3)*t+.48*sin(spin),.56*cos(spin*.75));
                    p = card * (flake ? 1. : 1.64) + float3(0,flake ? 11.*(1.-cycle) : .58+3.*frac(a*51.)+.44*sin(spin),0);
                    alpha = flake ? smoothstep(0.,.12,cycle)*(1.-smoothstep(.94,1.,cycle)) : .86;
                    tint = float3(.86,.94,1.);
                }
                else if (kind < 3.5)
                {
                    float age = frac(t*.39+a*7.);
                    origin.x += 7.*t;
                    float wave = phase+t*2.+u*5.;
                    p = float3(u*(2.4+3.*a),.85+b*3.+.26*sin(wave),.44*cos(wave)) + up*v*.054;
                    alpha = .44*sin(age*3.14159);
                }
                else
                {
                    bool band = kind < 4.5;
                    float h = band ? .04+b*.82+.12*u : frac(t*.34+b);
                    float angle = phase+t*(4.6-1.9*b)+(band ? u*(4.+6.*a) : 0.);
                    float radius = (.32+1.82*h*h+.82*h)*(band ? .81+.26*a : .88+.52*a);
                    float3 spiral = float3(radius*cos(angle)+.52*h*sin(t+3.*h),6.2*h,radius*sin(angle));
                    p = _Funnel.xyz + strength*(spiral + (band ? float3(0,v*(.105+.22*a),0) : card*1.6));
                    alpha = band ? .34+.28*a : .94;
                    tint = lerp(float3(.19,.46,.57),float3(.96,.99,1.),a);
                }
                if (kind < 3.5)
                {
                    float2 offset = (frac((origin-focus)/48.+.5)-.5)*48.;
                    p.xz += focus + offset;
                    alpha *= 1.-smoothstep(19.,24.,max(abs(offset.x),abs(offset.y)));
                }
                if (kind == 2 || kind == 5)
                    tint = lerp(float3(.29,.52,.06),float3(1.,.56,.09),frac(a*23.));
                o.pos = TransformWorldToHClip(p);
                o.uv = float3(uv,kind);
                alpha *= smoothstep(.7,3.4,distance(p,_WorldSpaceCameraPos));
                o.color = half4(tint*lerp(1.,_TTT_DayNightTint.rgb,_TTT_WorldLoopActive*.78),alpha*strength);
                return o;
            }

            half4 Frag(Output i) : SV_Target
            {
                float u=i.uv.x, v=i.uv.y, k=i.uv.z;
                float2 q=float2(u*2.-1.,v);
                float mask;
                if (k < .5)
                {
                    // Rounded bead with a translucent, narrowing wake.
                    float bead = 1.-smoothstep(.25,1.,length(float2((u-.13)*7.,v)));
                    mask = max(bead,(1.-smoothstep(0.,.79,abs(v)+u*.48))*(1.-u)*smoothstep(0.,.11,u));
                }
                else if (k < 1.5)
                {
                    float r=length(q);
                    float petals=pow(abs(cos(3.*atan2(q.y,q.x+.0001))),6.);
                    mask = 1.-smoothstep(.21,.73+.25*petals,r);
                }
                else if (k < 2.5 || k > 4.5)
                {
                    float vein = v+.28*q.x*q.x;
                    mask = 1.-smoothstep(.78,1.,abs(vein)*2.2+q.x*q.x);
                    i.color.rgb *= vein > 0 ? 1. : .69;
                }
                else mask = sin(u*3.14159)*(1.-smoothstep(.0,1.,abs(v)));
                return half4(i.color.rgb,i.color.a*mask);
            }
            ENDHLSL
        }
    }
}
