Shader "TuanTuanTown/MeadowGridS4"
{
    Properties
    {
        _GrassColorA ("Grass Light Pastel", Color) = (0.64, 0.86, 0.56, 1)
        _GrassColorB ("Grass Soft Meadow", Color) = (0.58, 0.82, 0.52, 1)
        _OuterMeadowTint ("Outer Skirt Tint", Color) = (0.50, 0.72, 0.46, 1)
        _PrimaryGridColor ("2m Primary Grid Color", Color) = (0.98, 1.0, 0.96, 1)
        _PrimaryGridOpacity ("2m Primary Grid Opacity", Range(0.0, 0.8)) = 0.24
        _SubGridColor ("1m Sub-Grid Color", Color) = (0.94, 0.99, 0.92, 1)
        _SubGridOpacity ("1m Sub-Grid Opacity", Range(0.0, 0.6)) = 0.08
        _BorderColor ("Playable Border Color", Color) = (1.0, 0.94, 0.62, 1)
        _PlayableHalfExtent ("1-Star Half Extent (28m)", Float) = 28.0
        _ShadowColor ("Cast Shadow Tint", Color) = (0.44, 0.64, 0.46, 1)
        _ShadowStrength ("Shadow Strength", Range(0.0, 1.0)) = 0.44
        _GlobalTint ("Day Night Global Tint", Color) = (1, 1, 1, 1)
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
            half4 _OuterMeadowTint;
            half4 _PrimaryGridColor;
            half _PrimaryGridOpacity;
            half4 _SubGridColor;
            half _SubGridOpacity;
            half4 _BorderColor;
            float _PlayableHalfExtent;
            half4 _ShadowColor;
            half _ShadowStrength;
            half4 _GlobalTint;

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

                // Subtle 2.0m checkerboard matching primary build grid
                float2 pCell = floor(wp * 0.5);
                float checker = fmod(abs(pCell.x + pCell.y), 2.0);
                half3 baseGrass = lerp(_GrassColorA.rgb, _GrassColorB.rgb, checker * 0.45h);

                float edgeDist = max(abs(wp.x), abs(wp.y));
                float insidePlayable = 1.0 - smoothstep(_PlayableHalfExtent - 0.08, _PlayableHalfExtent + 0.08, edgeDist);

                // Crisp 1.0m sub-grid & 2.0m primary grid lines inside playable 56x56m core
                float subMask = ComputeGridLineMask(wp, 1.0, 0.75) * insidePlayable;
                float priMask = ComputeGridLineMask(wp, 2.0, 1.15) * insidePlayable;

                baseGrass = lerp(baseGrass, _SubGridColor.rgb, subMask * _SubGridOpacity);
                baseGrass = lerp(baseGrass, _PrimaryGridColor.rgb, priMask * _PrimaryGridOpacity);

                // Outer non-buildable meadow skirt + warm border frame at +-28m
                baseGrass = lerp(_OuterMeadowTint.rgb, baseGrass, insidePlayable);
                float borderBand = 1.0 - smoothstep(0.06, 0.22, abs(edgeDist - _PlayableHalfExtent));
                baseGrass = lerp(baseGrass, _BorderColor.rgb, borderBand * 0.65);

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half shadowTerm = lerp(1.0h, mainLight.shadowAttenuation, _ShadowStrength);
                half3 litCol = lerp(_ShadowColor.rgb, baseGrass, shadowTerm) * _GlobalTint.rgb;

                litCol = MixFog(litCol, input.fogFactor);
                return half4(litCol, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
