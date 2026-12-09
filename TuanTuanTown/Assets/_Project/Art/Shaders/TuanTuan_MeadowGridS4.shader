Shader "TuanTuanTown/MeadowGridS4"
{
    Properties
    {
        _GrassColorA ("Grass Sunlit Warm Yellow-Green", Color) = (0.62, 0.80, 0.38, 1)
        _GrassColorB ("Grass Shaded Soft Green", Color) = (0.44, 0.67, 0.34, 1)
        _OuterMeadowTint ("Outer Skirt Tint", Color) = (0.50, 0.74, 0.46, 1)
        _PrimaryGridColor ("2m Primary Grid Color", Color) = (0.98, 1.0, 0.96, 1)
        _PrimaryGridOpacity ("2m Primary Grid Opacity", Range(0.0, 0.8)) = 0.22
        _SubGridColor ("1m Sub-Grid Color", Color) = (0.94, 0.99, 0.92, 1)
        _SubGridOpacity ("1m Sub-Grid Opacity", Range(0.0, 0.6)) = 0.08
        _GridVisible ("Show Build Grid", Range(0.0, 1.0)) = 0.0
        _CursorWorldPos ("Build Cursor World XZ", Vector) = (0, 0, 0, 0)
        _GridFadeRadius ("Build Grid Fade Radius", Float) = 8.5
        _BorderColor ("Playable Border Color", Color) = (1.0, 0.94, 0.62, 1)
        _PlayableHalfExtent ("1-Star Half Extent (28m)", Float) = 28.0
        _PlayableBoundsMinMax ("Playable Bounds Min XZ, Max XZ", Vector) = (-28, -28, 28, 28)
        _UseBoundsRect ("Use Playable Bounds Rectangle", Float) = 0.0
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

            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_GroundMap);
            SAMPLER(sampler_GroundMap);

            half4 _GrassColorA;
            half4 _GrassColorB;
            half4 _OuterMeadowTint;
            half4 _PrimaryGridColor;
            half _PrimaryGridOpacity;
            half4 _SubGridColor;
            half _SubGridOpacity;
            half _GridVisible;
            float4 _CursorWorldPos;
            float _GridFadeRadius;
            half4 _BorderColor;
            float _PlayableHalfExtent;
            float4 _PlayableBoundsMinMax;
            half _UseBoundsRect;
            half4 _ShadowColor;
            half _ShadowStrength;
            half4 _GlobalTint;
            float4 _GridOrigin; // xy = originXZ (-28,-28), zw = primaryDims (28,28)
            half _UseGroundMap;
            half _TTT_WorldLoopActive;
            half4 _TTT_DayNightTint;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normInputs.normalWS;
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float2 Hash22(float2 p)
            {
                float n = Hash21(p);
                return float2(n, Hash21(p + n + 17.3));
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

            // Scattered cute rounded dots (flowers, petals, pebbles, sparkles)
            void ScatterDot(float2 wp, float freq, float density, float radius, out float mask, out float seed)
            {
                float2 g = wp * freq;
                float2 cell = floor(g);
                float2 f = frac(g);
                float2 rnd = Hash22(cell);
                seed = Hash21(cell + 7.13);
                float present = step(1.0 - density, seed);
                float2 center = 0.22 + rnd * 0.56;
                float dist = length(f - center);
                mask = present * (1.0 - smoothstep(radius * 0.65, radius, dist));
            }

            // Evaluates 12 distinct cozy healing diorama ground styles
            // (no checkerboard anywhere: every biome is a continuous organic gradient)
            half3 EvalGroundSurface(int id, float2 wp)
            {
                float nSlow = Fbm2(wp * 0.55);
                float nMed  = Fbm2(wp * 1.95);

                // 0: PastelMeadow - Sunlit warm yellow-green <-> shaded soft green in large soft patches
                if (id == 0)
                {
                    float nBig   = Fbm2(wp * 0.12);
                    float nBrush = Fbm2(wp * 0.75);
                    float nFine  = ValueNoise(wp * 4.5);

                    half3 col = lerp(_GrassColorB.rgb, _GrassColorA.rgb, (half)smoothstep(0.28, 0.72, nBig));
                    // Mid-frequency painterly brush layering
                    col = lerp(col, col * 1.07h, (half)(smoothstep(0.34, 0.78, nBrush) * 0.55));
                    col = lerp(col, col * 0.94h, (half)((1.0 - smoothstep(0.30, 0.62, nBrush)) * 0.35));
                    // High-frequency blade grain
                    col *= 1.0h + (half)((nFine - 0.5) * 0.10);

                    // Very sparse tiny wildflowers (density strictly 0.12 ~ 0.18)
                    float dotM, seed;
                    ScatterDot(wp, 1.15, 0.15, 0.085, dotM, seed);
                    half3 flowerCol = seed < 0.56 ? half3(0.99, 0.98, 0.90) : half3(0.98, 0.86, 0.44);
                    col = lerp(col, flowerCol, (half)dotM * 0.88h);
                    return col;
                }
                // 1: CloverWildflower - Lush emerald clover meadow with tiny wildflowers
                if (id == 1)
                {
                    half3 col = lerp(half3(0.45, 0.77, 0.44), half3(0.38, 0.70, 0.39), (half)nSlow);
                    col = lerp(col, half3(0.54, 0.83, 0.48), (half)smoothstep(0.55, 0.80, nMed) * 0.45h);
                    float dotM, seed;
                    ScatterDot(wp, 1.85, 0.46, 0.16, dotM, seed);
                    half3 flowerCol = seed < 0.72 ? half3(1.00, 0.99, 0.90) : (seed < 0.86 ? half3(1.00, 0.87, 0.42) : half3(1.00, 0.70, 0.76));
                    col = lerp(col, flowerCol, (half)dotM * 0.92h);
                    return col;
                }
                // 2: SakuraGrass - Spring mint-pastel lawn sprinkled with fallen sakura petals
                if (id == 2)
                {
                    float nBig  = Fbm2(wp * 0.12 + 4.7);
                    float nFine = ValueNoise(wp * 4.5);
                    half3 col = lerp(half3(0.68, 0.87, 0.65), half3(0.76, 0.86, 0.74), (half)smoothstep(0.25, 0.75, nSlow * 0.55 + nBig * 0.45));
                    col = lerp(col, col * 1.05h, (half)(smoothstep(0.38, 0.80, nMed) * 0.45));
                    col *= 1.0h + (half)((nFine - 0.5) * 0.08);
                    float p1, s1, p2, s2;
                    ScatterDot(wp, 1.95, 0.64, 0.21, p1, s1);
                    ScatterDot(wp + 0.37, 2.75, 0.50, 0.17, p2, s2);
                    col = lerp(col, half3(1.00, 0.68, 0.82), (half)p1 * 0.90h);
                    col = lerp(col, half3(1.00, 0.84, 0.92), (half)p2 * 0.86h);
                    return col;
                }
                // 3: AutumnGolden - Warm golden autumn meadow with maple leaf flecks
                if (id == 3)
                {
                    float nBig  = Fbm2(wp * 0.12 + 9.1);
                    float nFine = ValueNoise(wp * 4.5);
                    half3 col = lerp(half3(0.90, 0.79, 0.47), half3(0.84, 0.70, 0.39), (half)smoothstep(0.25, 0.75, nSlow * 0.55 + nBig * 0.45));
                    col = lerp(col, col * 1.05h, (half)(smoothstep(0.38, 0.80, nMed) * 0.45));
                    col *= 1.0h + (half)((nFine - 0.5) * 0.08);
                    float leafM, seed;
                    ScatterDot(wp, 1.9, 0.50, 0.17, leafM, seed);
                    half3 leafCol = seed < 0.75 ? half3(0.90, 0.50, 0.28) : half3(0.82, 0.36, 0.24);
                    col = lerp(col, leafCol, (half)leafM * 0.82h);
                    return col;
                }
                // 4: MossyForest - Soft woodland moss floor with velvet moss pillows
                if (id == 4)
                {
                    half3 col = lerp(half3(0.34, 0.57, 0.37), half3(0.28, 0.49, 0.33), (half)nSlow);
                    float pillow = smoothstep(0.45, 0.78, ValueNoise(wp * 1.45));
                    col = lerp(col, half3(0.47, 0.69, 0.44), (half)pillow * 0.60h);
                    float dotM, seed;
                    ScatterDot(wp, 2.2, 0.30, 0.14, dotM, seed);
                    col = lerp(col, half3(0.23, 0.40, 0.27), (half)dotM * 0.50h);
                    return col;
                }
                // 5: WarmBeachSand - Creamy sunlit sand with soft wind ripples
                if (id == 5)
                {
                    float ripple = sin(wp.x * 2.6 + wp.y * 1.9 + nSlow * 3.2) * 0.5 + 0.5;
                    half3 col = lerp(half3(0.92, 0.84, 0.65), half3(0.97, 0.91, 0.75), (half)(ripple * 0.65 + nMed * 0.35));
                    float shellM, seed;
                    ScatterDot(wp, 2.1, 0.22, 0.11, shellM, seed);
                    col = lerp(col, half3(1.00, 0.97, 0.92), (half)shellM * 0.75h);
                    return col;
                }
                // 6: RichFarmSoil - Cozy warm tilled farmland with neat furrows
                if (id == 6)
                {
                    float furrow = sin(wp.y * 9.42477 + nSlow * 0.55) * 0.5 + 0.5;
                    furrow = smoothstep(0.18, 0.82, furrow);
                    half3 darkLoam = half3(0.49, 0.34, 0.22);
                    half3 warmRidge = half3(0.65, 0.48, 0.33);
                    half3 col = lerp(darkLoam, warmRidge, (half)furrow);
                    col = lerp(col, col * 1.07h, (half)(nMed * 0.4));
                    return col;
                }
                // 7: SoftDirtPath - Gentle warm countryside earth with small pebbles
                if (id == 7)
                {
                    half3 col = lerp(half3(0.79, 0.66, 0.50), half3(0.72, 0.58, 0.43), (half)nSlow);
                    float pebM, seed;
                    ScatterDot(wp, 2.4, 0.38, 0.14, pebM, seed);
                    half3 pebCol = seed < 0.76 ? half3(0.87, 0.81, 0.72) : half3(0.64, 0.55, 0.45);
                    col = lerp(col, pebCol, (half)pebM * 0.68h);
                    return col;
                }
                // 8: CreamCourtyard - Staggered warm cream flagstones with neat mortar
                if (id == 8)
                {
                    float row = floor(wp.y * 1.5);
                    float2 st = float2(wp.x * 1.0 + fmod(abs(row), 2.0) * 0.5, wp.y * 1.5);
                    float2 tileId = floor(st);
                    float2 f = frac(st);
                    float mortarX = smoothstep(0.035, 0.075, min(f.x, 1.0 - f.x));
                    float mortarY = smoothstep(0.050, 0.100, min(f.y, 1.0 - f.y));
                    float mortar = mortarX * mortarY;
                    float tint = Hash21(tileId);
                    half3 stoneCol = lerp(half3(0.91, 0.87, 0.78), half3(0.97, 0.94, 0.87), (half)tint);
                    half3 groutCol = half3(0.78, 0.73, 0.64);
                    return lerp(groutCol, stoneCol, (half)mortar);
                }
                // 9: MintCeramicTile - Crisp mint & cream pastel cafe mosaic tiles
                if (id == 9)
                {
                    float2 st = wp * 1.5;
                    float2 tid = floor(st);
                    float2 f = frac(st);
                    float chk = fmod(abs(tid.x + tid.y), 2.0);
                    float grout = smoothstep(0.04, 0.085, min(min(f.x, 1.0 - f.x), min(f.y, 1.0 - f.y)));
                    half3 tileCol = lerp(half3(0.69, 0.90, 0.85), half3(0.96, 0.96, 0.91), (half)chk);
                    half3 groutCol = half3(0.81, 0.86, 0.82);
                    return lerp(groutCol, tileCol, (half)grout);
                }
                // 10: SnowFluffy - Soft powdery winter snow with subtle ice sparkles
                if (id == 10)
                {
                    float drift = ValueNoise(wp * 0.45 + float2(0.0, wp.x * 0.25));
                    half3 col = lerp(half3(0.85, 0.91, 0.98), half3(0.96, 0.98, 1.00), (half)smoothstep(0.25, 0.78, drift));
                    float spk, seed;
                    ScatterDot(wp, 3.2, 0.28, 0.09, spk, seed);
                    col = lerp(col, half3(1.00, 1.00, 1.00), (half)spk * 0.70h);
                    return col;
                }
                // 11: ShallowLagoon - Animated pastel turquoise lagoon water with soft rippling bands
                {
                    float t = _Time.y * 0.75;
                    float w1 = sin(wp.x * 1.4 + wp.y * 2.8 + nSlow * 3.2 + t) * 0.5 + 0.5;
                    float w2 = sin(wp.x * 2.6 - wp.y * 1.3 + nMed * 2.4 - t * 0.8) * 0.5 + 0.5;
                    float band = smoothstep(0.62, 0.92, w1 * 0.62 + w2 * 0.38);
                    float glint = smoothstep(0.84, 0.98, w1 * w2 + nMed * 0.25);
                    half3 deepPastel = half3(0.35, 0.77, 0.90);
                    half3 brightAqua = half3(0.54, 0.89, 0.96);
                    half3 col = lerp(deepPastel, brightAqua, (half)(band * 0.65 + nSlow * 0.35));
                    col = lerp(col, half3(0.90, 0.99, 1.00), (half)glint * 0.65h);
                    return col;
                }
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

            half3 SampleBlendedGround(float2 wp)
            {
                if (_UseGroundMap < 0.5h)
                {
                    return EvalGroundSurface(0, wp);
                }

                float2 cellF = (wp - _GridOrigin.xy) * 0.5;
                // Noise-warped organic borders: kills the rectangular "smeared brush" look
                float2 warp = float2(Fbm2(wp * 0.65) - 0.5, Fbm2(wp * 0.65 + float2(19.3, 7.1)) - 0.5) * 0.48;
                float2 s = cellF + warp - 0.5;
                int2 baseCell = (int2)floor(s);
                float2 f = frac(s);
                // Height-blend style sharpening with high-frequency breakup
                float edgeNoise = (Fbm2(wp * 2.4) - 0.5) * 0.32;
                float2 w = smoothstep(0.36, 0.64, f + edgeNoise);

                int id00 = SampleGroundId(baseCell.x,     baseCell.y);
                int id10 = SampleGroundId(baseCell.x + 1, baseCell.y);
                int id01 = SampleGroundId(baseCell.x,     baseCell.y + 1);
                int id11 = SampleGroundId(baseCell.x + 1, baseCell.y + 1);

                // Fast path when all 4 corners share the same material
                if (id00 == id10 && id00 == id01 && id00 == id11)
                {
                    return EvalGroundSurface(id00, wp);
                }

                half3 c00 = EvalGroundSurface(id00, wp);
                half3 c10 = (id10 == id00) ? c00 : EvalGroundSurface(id10, wp);
                half3 c01 = (id01 == id00) ? c00 : ((id01 == id10) ? c10 : EvalGroundSurface(id01, wp));
                half3 c11 = (id11 == id00) ? c00 : ((id11 == id10) ? c10 : ((id11 == id01) ? c01 : EvalGroundSurface(id11, wp)));

                half3 bx0 = lerp(c00, c10, (half)w.x);
                half3 bx1 = lerp(c01, c11, (half)w.x);
                return lerp(bx0, bx1, (half)w.y);
            }

            float ComputeGridLineMask(float2 wp, float cellSize, float lineWidthPixels)
            {
                float2 coord = wp / cellSize;
                float2 grid = abs(frac(coord - 0.5) - 0.5) / max(fwidth(coord), 1e-4);
                float d = min(grid.x, grid.y);
                return 1.0 - saturate(d - lineWidthPixels);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 wp = input.positionWS.xz;
                half3 baseGround = SampleBlendedGround(wp);

                float edgeDist = max(abs(wp.x), abs(wp.y));
                float insidePlayable = 1.0 - smoothstep(_PlayableHalfExtent - 0.08, _PlayableHalfExtent + 0.08, edgeDist);
                float borderDistance = abs(edgeDist - _PlayableHalfExtent);
                if (_UseBoundsRect > 0.5h)
                {
                    float2 edge = max(_PlayableBoundsMinMax.xy - wp, wp - _PlayableBoundsMinMax.zw);
                    float signedDistance = length(max(edge, 0.0)) + min(max(edge.x, edge.y), 0.0);
                    insidePlayable = 1.0 - smoothstep(-0.22, 0.0, signedDistance);
                    borderDistance = abs(signedDistance);
                }

                // Dynamic mouse-radial build grid: only visible around the cursor while editing
                if (_GridVisible > 0.01h)
                {
                    float cursorDist = length(wp - _CursorWorldPos.xz);
                    float radialFade = 1.0 - smoothstep(_GridFadeRadius * 0.45, _GridFadeRadius, cursorDist);
                    float gridFade = radialFade * insidePlayable * saturate(_GridVisible);
                    float subMask = ComputeGridLineMask(wp, 1.0, 0.75) * gridFade;
                    float priMask = ComputeGridLineMask(wp, 2.0, 1.15) * gridFade;
                    baseGround = lerp(baseGround, _SubGridColor.rgb, subMask * _SubGridOpacity);
                    baseGround = lerp(baseGround, _PrimaryGridColor.rgb, priMask * _PrimaryGridOpacity);
                }

                // Harmonized outer non-buildable skirt (natural darker soft green + fog), no hard frame
                half3 outerCol = lerp(baseGround * 0.87h, _OuterMeadowTint.rgb, 0.18h);
                if (_UseBoundsRect > 0.5h)
                {
                    half mist = (half)Fbm2(wp * 0.13);
                    outerCol = lerp(_OuterMeadowTint.rgb * 0.57h, half3(0.47, 0.56, 0.48), mist * 0.6h);
                }
                baseGround = lerp(outerCol, baseGround, (half)insidePlayable);

                // Buildable boundary hint: only a faint hint while in build mode (no solid yellow frame)
                float borderBand = 1.0 - smoothstep(0.06, 0.22, borderDistance);
                baseGround = lerp(baseGround, _BorderColor.rgb, (half)(borderBand * 0.28 * saturate(_GridVisible)));

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half3 sunTint = lerp(half3(1.0h, 1.0h, 1.0h), saturate((half3)mainLight.color), 0.35h);
                half3 litBase = baseGround * sunTint;
                half shadowTerm = lerp(1.0h, mainLight.shadowAttenuation, _ShadowStrength);
                half3 worldTint = _TTT_WorldLoopActive > 0.5h ? _TTT_DayNightTint.rgb : half3(1.0h, 1.0h, 1.0h);
                half3 litCol = lerp(litBase * _ShadowColor.rgb, litBase, shadowTerm) * _GlobalTint.rgb * worldTint;

                #if defined(_ADDITIONAL_LIGHTS)
                if (_TTT_WorldLoopActive > 0.5h)
                {
                    uint pixelLightCount = GetAdditionalLightsCount();
                    for (uint lightIndex = 0u; lightIndex < pixelLightCount; ++lightIndex)
                    {
                        Light addLight = GetAdditionalLight(lightIndex, input.positionWS);
                        half addNdl = saturate(dot(half3(0.0h, 1.0h, 0.0h), addLight.direction) * 0.5h + 0.5h);
                        litCol += baseGround * addLight.color * (addLight.distanceAttenuation * addNdl * 0.72h);
                    }
                }
                #endif

                // Contact SSAO: soft miniature-model grounding around building feet / props.
                AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(input.positionCS));
                half aoGround = lerp(aoFactor.indirectAmbientOcclusion, aoFactor.directAmbientOcclusion, shadowTerm * 0.65h);
                litCol *= lerp(1.0h, aoGround, 0.85h);

                litCol = MixFog(litCol, input.fogFactor);
                return half4(litCol, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings DepthOnlyVertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 DepthOnlyFragment(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings DepthNormalsVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = NormalizeNormalPerVertex(GetVertexNormalInputs(input.normalOS).normalWS);
                return output;
            }

            half4 DepthNormalsFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                #if defined(_GBUFFER_NORMALS_OCT)
                    float3 normalWS = normalize(input.normalWS);
                    float2 octNormalWS = PackNormalOctQuadEncode(normalWS);
                    float2 remappedOctNormalWS = saturate(octNormalWS * 0.5 + 0.5);
                    half3 packedNormalWS = PackFloat2To888(remappedOctNormalWS);
                    return half4(packedNormalWS, 0.0);
                #else
                    return half4(NormalizeNormalPerPixel(input.normalWS), 0.0);
                #endif
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
