Shader "TuanTuanTown/FaceDecal"
{
    Properties
    {
        [MainTexture] _BaseMap ("Face Atlas (4x2)", 2D) = "white" {}
        [MainColor] _BaseColor ("Face Tint", Color) = (1, 1, 1, 1)
        _LightInfluence ("Soft Light Influence", Range(0.0, 0.35)) = 0.12
        _AlphaCutoff ("Alpha Clip Floor", Range(0.0, 0.1)) = 0.005
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+10"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "FaceDecalForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back
            // Gentle negative depth bias eliminates any Z-fighting or body-surface clipping at all distances
            Offset -2, -2

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            half _LightInfluence;
            half _AlphaCutoff;

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(half4, _BaseColor)
                UNITY_DEFINE_INSTANCED_PROP(float4, _BaseMap_ST)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                float2 uv         : TEXCOORD1;
                float4 tileBounds : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float4 st = UNITY_ACCESS_INSTANCED_PROP(Props, _BaseMap_ST);
                // Safe fallback if st.xy is zeroed
                float2 scale = (abs(st.x) < 1e-4 && abs(st.y) < 1e-4) ? float2(1.0, 1.0) : st.xy;
                float2 offset = st.zw;

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.normalWS = normInputs.normalWS;
                output.uv = input.uv * scale + offset;

                // Base mesh UVs live in Tile (0,0): U in [0..0.25], V in [0.5..1.0].
                // Clamp sampling inside active tile with small inset to prevent neighbor-tile mip bleed!
                float uMin = offset.x + 0.002;
                float uMax = offset.x + 0.25 * scale.x - 0.002;
                float vMin = 0.5 * scale.y + offset.y + 0.004;
                float vMax = 1.0 * scale.y + offset.y - 0.004;
                output.tileBounds = float4(uMin, vMin, uMax, vMax);
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float2 safeUV = clamp(input.uv, input.tileBounds.xy, input.tileBounds.zw);
                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, safeUV);
                half4 baseTint = UNITY_ACCESS_INSTANCED_PROP(Props, _BaseColor);

                half alpha = texCol.a * baseTint.a;
                clip(alpha - _AlphaCutoff);

                // Keep kaomoji crisp & rosy blushes vibrant while gently respecting main directional light
                float3 N = normalize(input.normalWS);
                Light mainLight = GetMainLight();
                half ndl = saturate(dot(N, normalize(mainLight.direction)) * 0.5h + 0.5h);
                half lightMul = lerp(1.0h - _LightInfluence, 1.0h, ndl);

                half3 col = texCol.rgb * baseTint.rgb * lightMul;
                col = MixFog(col, input.fogFactor);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Unlit"
}
