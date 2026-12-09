Shader "TuanTuanTown/StylizedGround"
{
    Properties
    {
        _GrassColorA ("Grass Light Pastel", Color) = (0.64, 0.86, 0.56, 1)
        _GrassColorB ("Grass Soft Meadow", Color) = (0.56, 0.80, 0.50, 1)
        _GridLineColor ("1m Grid Line Color", Color) = (0.96, 0.99, 0.94, 1)
        _GridOpacity ("1m Grid Opacity", Range(0.0, 0.5)) = 0.14
        _GridLineWidth ("Grid Line Width", Range(0.005, 0.08)) = 0.024
        _ShadowColor ("Cast Shadow Tint", Color) = (0.42, 0.62, 0.44, 1)
        _ShadowStrength ("Shadow Strength", Range(0.0, 1.0)) = 0.48
        _MeadowRadius ("Soft Meadow Radius", Range(4.0, 60.0)) = 18.0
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
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            half4 _GrassColorA;
            half4 _GrassColorB;
            half4 _GridLineColor;
            half _GridOpacity;
            half _GridLineWidth;
            half4 _ShadowColor;
            half _ShadowStrength;
            half _MeadowRadius;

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

            half4 frag(Varyings input) : SV_Target
            {
                float2 wp = input.positionWS.xz;

                // Subtle 1m checkerboard grass variation for cute toybox scale clarity
                float2 cell = floor(wp);
                float checker = fmod(abs(cell.x + cell.y), 2.0);
                half3 baseGrass = lerp(_GrassColorA.rgb, _GrassColorB.rgb, checker * 0.45h);

                // Gentle warm sunlit center gradient
                float distRatio = saturate(length(wp) / max(1.0, _MeadowRadius));
                baseGrass = lerp(baseGrass * 1.03h, baseGrass * 0.94h, distRatio * distRatio);

                // Crisp anti-aliased 1.0m x 1.0m grid lines
                float2 gridFrac = abs(frac(wp - 0.5) - 0.5) / max(fwidth(wp), 1e-4);
                float lineDist = min(gridFrac.x, gridFrac.y);
                float gridMask = 1.0 - saturate(lineDist - (_GridLineWidth * 35.0));
                baseGrass = lerp(baseGrass, _GridLineColor.rgb, gridMask * _GridOpacity);

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half shadowTerm = lerp(1.0h, mainLight.shadowAttenuation, _ShadowStrength);
                half3 litCol = lerp(_ShadowColor.rgb, baseGrass, shadowTerm);

                // Gentle contact SSAO so Tuanzis / props sit softly on the S1-S2 meadow.
                AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(input.positionCS));
                half aoGround = lerp(aoFactor.indirectAmbientOcclusion, aoFactor.directAmbientOcclusion, shadowTerm * 0.65h);
                litCol *= lerp(1.0h, aoGround, 0.70h);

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
