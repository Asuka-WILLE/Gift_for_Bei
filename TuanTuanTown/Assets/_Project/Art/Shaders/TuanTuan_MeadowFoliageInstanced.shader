Shader "TuanTuanTown/MeadowFoliageInstanced"
{
    Properties
    {
        _BladeTipBoost ("Blade Tip Boost", Range(0.8, 1.6)) = 1.12
        _BladeRootShade ("Blade Root Shade", Range(0.4, 1.0)) = 0.84
        _WindStrength ("Wind Sway Strength (m)", Range(0.0, 0.4)) = 0.085
        _WindSpeed ("Wind Sway Speed", Range(0.0, 6.0)) = 1.55
        _FlowerWhite ("Flower White", Color) = (0.99, 0.98, 0.90, 1)
        _FlowerYellow ("Flower Yellow", Color) = (0.98, 0.86, 0.44, 1)
        _FlowerPink ("Flower Pink", Color) = (1.00, 0.74, 0.82, 1)

        _GrassColorA ("Biome Grass A (synced from MeadowGridS4)", Color) = (0.62, 0.80, 0.38, 1)
        _GrassColorB ("Biome Grass B (synced from MeadowGridS4)", Color) = (0.44, 0.67, 0.34, 1)
        _ShadowColor ("Cast Shadow Tint", Color) = (0.36, 0.52, 0.46, 1)
        _ShadowStrength ("Shadow Strength", Range(0.0, 1.0)) = 0.60
        _GlobalTint ("Day Night Global Tint", Color) = (1, 1, 1, 1)

        [NoScaleOffset] _GroundMap ("Ground Material Index Map (R = ID/255)", 2D) = "black" {}
        _GridOrigin ("Grid Origin XZ", Vector) = (-28, -28, 28, 28)
        _UseGroundMap ("Use Ground Index Map", Range(0.0, 1.0)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            #include "TownSurfaces.hlsl"
            TEXTURE2D(_GroundMap);
            SAMPLER(sampler_GroundMap);

            half _BladeTipBoost;
            half _BladeRootShade;
            half _WindStrength;
            half _WindSpeed;
            half4 _FlowerWhite;
            half4 _FlowerYellow;
            half4 _FlowerPink;
            half4 _GrassColorA;
            half4 _GrassColorB;
            half4 _ShadowColor;
            half _ShadowStrength;
            half4 _GlobalTint;
            float4 _GridOrigin;
            half _UseGroundMap;
            half _TTT_WorldLoopActive;
            half4 _TTT_DayNightTint;
            half _TTT_WindBoost;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv         : TEXCOORD1;
                float  kind       : TEXCOORD2;
                float  instRnd    : TEXCOORD3;
                float  fogFactor  : TEXCOORD4;
                float  biome      : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float Fbm2(float2 p)
            {
                return ValueNoise(p) * 0.65 + ValueNoise(p * 2.17 + 13.7) * 0.35;
            }

            #include "TownPaintBlend.hlsl"

            // Mirrors the MeadowGridS4 grass biomes so tufts always blend into the painted ground.
            half3 EvalBiomeColor(int id, float2 wp)
            {
                float nSlow = Fbm2(wp * 0.55);
                float nBig  = Fbm2(wp * 0.12);
                if (id == 1) return lerp(half3(.066,.34,.092),half3(.36,.62,.129),nSlow);
                if (id == 2) return lerp(half3(.21,.39,.125),half3(.58,.64,.247),nSlow);
                if (id == 4) return lerp(half3(.072,.248,.083),half3(.339,.558,.111),nSlow);
                if (id == 3) return lerp(half3(.56,.18,.018),half3(.81,.51,.07),nSlow);
                return lerp(_GrassColorB.rgb, _GrassColorA.rgb, (half)smoothstep(0.28, 0.72, nBig));
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 instanceOrigin = TransformObjectToWorld(float3(0,0,0));
                float instRnd = frac(sin(dot(instanceOrigin.xz, float2(12.9898, 78.233))) * 43758.5453);

                // Classify the root once for the whole tuft. Blades can bend across
                // a bank without changing tint or appearing to grow from the water.
                int4 ids;
                float4 weights;
                TTPaintBlend(instanceOrigin.xz,ids,weights);
                float turf = dot(weights,1.-step(4.5,float4(ids)));
                int first = weights.x>weights.y ? 0 : 1;
                int second = weights.z>weights.w ? 2 : 3;
                int dominant = ids[weights[first]>weights[second] ? first : second];
                output.biome = dominant;
                float growth = smoothstep(.56,.93,turf)*(dominant==4 ? .53 : 1.);
                positionWS = lerp(instanceOrigin,positionWS,growth);

                // Gentle micro wind sway, weighted by the blade height stored in vertex color G.
                float swayWeight = input.color.g;
                float windMul = _TTT_WorldLoopActive > 0.5h ? max(1.0, (float)_TTT_WindBoost) : 1.0;
                float t = _Time.y * _WindSpeed;
                float phase = instanceOrigin.x * 0.35 + instanceOrigin.z * 0.27 + instRnd * 1.1;
                float2 wind = float2(sin(t + phase), cos(t * 0.83 + phase * 1.3)) * ((float)_WindStrength * windMul);
                float pressure = TTFoot(instanceOrigin.xz);
                wind.x += (windMul-1.) * (.047+.021*sin(phase-t));
                positionWS.y = lerp(positionWS.y, instanceOrigin.y, _TTT_Snow*.68);
                positionWS.xz += (wind*.58 + float2(.096,-.048)*pressure) * swayWeight * growth;
                positionWS.y = lerp(positionWS.y, instanceOrigin.y, pressure*.81);

                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS;
                output.uv = input.uv;
                output.kind = input.color.r;
                output.instRnd = instRnd;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float2 wp = input.positionWS.xz;
                int id = (int)round(input.biome);
                half3 biome = id == 0 ? TTMeadow(wp,.055) : EvalBiomeColor(id, wp);
                float rnd = input.instRnd;

                half3 col = lerp(biome * _BladeRootShade, biome * _BladeTipBoost + half3(0.02h, 0.04h, 0.0h), (half)input.uv.y);
                col *= lerp(.86h, 1.19h, (half)rnd);
                col *= lerp(half3(.66,.85,.77), half3(1.33,1.18,1.03),input.uv.y);
                col *= .92+.16*input.uv.x;

                if (input.kind > 0.5h)
                {
                    // Occasional tiny blossom: round petal disc with a warm yellow heart
                    float2 c = input.uv - 0.5;
                    float d = length(c);
                    float angle = atan2(c.y,c.x);
                    float edge = .399 + .092*cos(angle*5.);
                    clip(edge - d);
                    half3 petal = rnd < 0.50 ? _FlowerWhite.rgb : (rnd < 0.82 ? _FlowerYellow.rgb : _FlowerPink.rgb);
                    if (id == 2) petal = lerp(half3(1.,.29,.47),half3(1.,.83,.91),rnd);
                    col = lerp(half3(1., .52, .054), petal * (.88+.28*d), (half)smoothstep(.105, .166, d));
                }

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half3 sunTint = lerp(half3(1.0h, 1.0h, 1.0h), saturate((half3)mainLight.color), 0.35h);
                half3 litBase = col * sunTint;
                half shadowTerm = lerp(1.0h, mainLight.shadowAttenuation, saturate(_ShadowStrength*1.55h));
                half3 worldTint = _TTT_WorldLoopActive > 0.5h ? _TTT_DayNightTint.rgb : half3(1.0h, 1.0h, 1.0h);
                half3 litCol = lerp(litBase * _ShadowColor.rgb, litBase, shadowTerm) * _GlobalTint.rgb * worldTint;

                // Soft SSAO settle only (no DepthNormals pass here on purpose: avoids high-frequency turf noise).
                AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(input.positionCS));
                litCol *= lerp(1.0h, aoFactor.indirectAmbientOcclusion, 0.45h);

                half night = _TTT_WorldLoopActive * saturate((_TTT_NightGlowFactor-.1h)*.49h);
                litCol *= 1.-TTCanopy(wp)*half3(.20,.14,.045)*(1.-night);
                litCol *= 1.-_TTT_Rain*.18;
                litCol = TTSnowLayer(litCol,wp,worldTint,shadowTerm,0,TTFoot(wp));
                litCol = TTSettle(litCol,TTGroundContact(wp),TTFoot(wp),night,.6);
                litCol = MixFog(litCol, input.fogFactor);
                return half4(litCol, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
