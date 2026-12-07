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

                litCol = MixFog(litCol, input.fogFactor);
                return half4(litCol, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
