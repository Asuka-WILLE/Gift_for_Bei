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
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            #include "TownSurfaces.hlsl"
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

            #include "TownGroundPalette.hlsl"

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
                float pixel = max(length(ddx(wp)),length(ddy(wp)));
                half3 contact = TTGroundContact(wp);
                half foot = TTFoot(wp);
                float2 finish;
                float4 surface = SampleBlendedGround(wp,pixel,finish);
                half3 baseGround = TTVerge(surface.rgb,wp,contact);
                float3 pos = input.positionWS + float3(0,surface.w,0);
                float3 relief = cross(ddy(pos),ddx(pos));
                relief *= (relief.y < 0. ? -1. : 1.);
                float3 N = normalize(float3(clamp(relief.x/max(relief.y,1e-9),-.66,.66),
                                            1.,clamp(relief.z/max(relief.y,1e-9),-.66,.66)));

                float edgeDist = max(abs(wp.x), abs(wp.y));
                float distanceToTown = edgeDist - _PlayableHalfExtent;
                if (_UseBoundsRect > 0.5h)
                {
                    float2 edge = max(_PlayableBoundsMinMax.xy - wp, wp - _PlayableBoundsMinMax.zw);
                    distanceToTown = length(max(edge,0.)) + min(max(edge.x,edge.y),0.);
                }
                // The exact rectangular limit belongs to the editing guides, not the landscape.
                float insidePlayable = 1.-smoothstep(-.08,.08,distanceToTown);
                float borderDistance = abs(distanceToTown);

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

                // Keep a grassy apron beyond the buildable area and recede into mist.
                // Attenuate micro-relief and specular as well as pigment at the far edge.
                float haze = smoothstep(.12,5.7,distanceToTown+(TTNoise(wp*.43)-.5)*1.35);
                half mist = TTNoise(wp*.13);
                half3 outerCol = lerp(_OuterMeadowTint.rgb*.79,half3(.49,.72,.56),mist*.6);
                baseGround = lerp(baseGround,outerCol,haze);
                N = normalize(lerp(N,float3(0,1,0),haze));
                finish *= 1.-haze;

                // Buildable boundary hint: only a faint hint while in build mode (no solid yellow frame)
                float borderBand = 1.0 - smoothstep(0.06, 0.22, borderDistance);
                baseGround = lerp(baseGround, _BorderColor.rgb, (half)(borderBand * 0.28 * saturate(_GridVisible)));

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half3 sunTint = lerp(half3(1.0h, 1.0h, 1.0h), saturate((half3)mainLight.color), 0.35h);
                float3 L = mainLight.direction;
                float3 H = SafeNormalize(L+GetWorldSpaceNormalizeViewDir(input.positionWS));
                half highlight = pow(saturate(dot(N,H)),42.)*(finish.x*.52+finish.y*.064);
                half wrap = clamp(1.+(dot(N,L)-L.y)*.93,.54,1.38);
                half3 litBase = baseGround * sunTint * wrap + mainLight.color*highlight*mainLight.shadowAttenuation;
                half shadowTerm = lerp(1.0h, mainLight.shadowAttenuation, saturate(_ShadowStrength*1.55h));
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

                half night = _TTT_WorldLoopActive * saturate((_TTT_NightGlowFactor-.1h)*.49h);
                litCol *= 1.-TTCanopy(wp)*half3(.20,.14,.045)*(1.-night);
                litCol = TTRainFilm(litCol,wp,worldTint*half3(.56,.74,.92),_TTT_Rain);
                litCol = TTSettle(litCol,contact,foot,night,1.);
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
