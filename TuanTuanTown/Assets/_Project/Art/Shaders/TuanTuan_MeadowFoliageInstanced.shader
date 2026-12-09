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

            int SampleGroundId(int cx, int cz)
            {
                int gw = max(1, (int)round(_GridOrigin.z));
                int gh = max(1, (int)round(_GridOrigin.w));
                int x = clamp(cx, 0, gw - 1);
                int z = clamp(cz, 0, gh - 1);
                float2 uv = (float2(x, z) + 0.5) / float2(gw, gh);
                half r = SAMPLE_TEXTURE2D(_GroundMap, sampler_GroundMap, uv).r;
                return (int)round(r * 255.0h);
            }

            // Mirrors the MeadowGridS4 grass biomes so tufts always blend into the painted ground.
            half3 EvalBiomeColor(int id, float2 wp)
            {
                float nSlow = Fbm2(wp * 0.55);
                float nBig  = Fbm2(wp * 0.12);
                if (id == 1) return lerp(half3(0.45, 0.77, 0.44), half3(0.38, 0.70, 0.39), (half)nSlow);
                if (id == 2) return lerp(half3(0.68, 0.87, 0.65), half3(0.76, 0.86, 0.74), (half)(nSlow * 0.55 + nBig * 0.45));
                if (id == 3) return lerp(half3(0.90, 0.79, 0.47), half3(0.84, 0.70, 0.39), (half)(nSlow * 0.55 + nBig * 0.45));
                return lerp(_GrassColorB.rgb, _GrassColorA.rgb, (half)smoothstep(0.28, 0.72, nBig));
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 instanceOrigin = UNITY_MATRIX_M[3].xyz;
                float instRnd = frac(sin(dot(instanceOrigin.xz, float2(12.9898, 78.233))) * 43758.5453);

                // Gentle micro wind sway, weighted by the blade height stored in vertex color G.
                float swayWeight = input.color.g;
                float windMul = _TTT_WorldLoopActive > 0.5h ? max(1.0, (float)_TTT_WindBoost) : 1.0;
                float t = _Time.y * _WindSpeed * lerp(1.0, 1.85, saturate(windMul - 1.0));
                float phase = instanceOrigin.x * 0.35 + instanceOrigin.z * 0.27 + instRnd * 6.2831;
                float2 wind = float2(sin(t + phase), cos(t * 0.83 + phase * 1.3)) * ((float)_WindStrength * windMul);
                positionWS.xz += wind * swayWeight;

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
                int id = 0;
                if (_UseGroundMap > 0.5h)
                {
                    float2 cellF = (wp - _GridOrigin.xy) * 0.5;
                    id = SampleGroundId((int)floor(cellF.x), (int)floor(cellF.y));
                }

                half3 biome = EvalBiomeColor(id, wp);
                float rnd = input.instRnd;

                half3 col = lerp(biome * _BladeRootShade, biome * _BladeTipBoost + half3(0.02h, 0.04h, 0.0h), (half)input.uv.y);
                col *= lerp(0.93h, 1.07h, (half)rnd);

                if (input.kind > 0.5h)
                {
                    // Occasional tiny blossom: round petal disc with a warm yellow heart
                    float2 c = input.uv - 0.5;
                    float d = length(c);
                    clip(0.48 - d);
                    half3 petal = rnd < 0.50 ? _FlowerWhite.rgb : (rnd < 0.82 ? _FlowerYellow.rgb : _FlowerPink.rgb);
                    col = lerp(half3(0.99, 0.84, 0.34), petal, (half)smoothstep(0.09, 0.22, d));
                }

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half3 sunTint = lerp(half3(1.0h, 1.0h, 1.0h), saturate((half3)mainLight.color), 0.35h);
                half3 litBase = col * sunTint;
                half shadowTerm = lerp(1.0h, mainLight.shadowAttenuation, _ShadowStrength);
                half3 worldTint = _TTT_WorldLoopActive > 0.5h ? _TTT_DayNightTint.rgb : half3(1.0h, 1.0h, 1.0h);
                half3 litCol = lerp(litBase * _ShadowColor.rgb, litBase, shadowTerm) * _GlobalTint.rgb * worldTint;

                // Soft SSAO settle only (no DepthNormals pass here on purpose: avoids high-frequency turf noise).
                AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(input.positionCS));
                litCol *= lerp(1.0h, aoFactor.indirectAmbientOcclusion, 0.45h);

                litCol = MixFog(litCol, input.fogFactor);
                return half4(litCol, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
