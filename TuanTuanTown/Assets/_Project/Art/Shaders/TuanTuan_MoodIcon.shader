Shader "TuanTuanTown/MoodIcon"
{
    Properties
    {
        [MainTexture] _BaseMap ("Mood Icon Atlas (4x2)", 2D) = "white" {}
        [MainColor] _BaseColor ("Icon Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+26"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "MoodIconForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(half4, _BaseColor)
                UNITY_DEFINE_INSTANCED_PROP(float4, _BaseMap_ST)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float4 tileBounds : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float4 st = UNITY_ACCESS_INSTANCED_PROP(Props, _BaseMap_ST);
                float2 scale = (abs(st.x) < 1e-4 && abs(st.y) < 1e-4) ? float2(0.25, 0.5) : st.xy;
                float2 offset = st.zw;

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = posInputs.positionCS;
                output.uv = input.uv * scale + offset;
                output.tileBounds = float4(
                    offset.x + 0.004,
                    offset.y + 0.004,
                    offset.x + scale.x - 0.004,
                    offset.y + scale.y - 0.004
                );
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float2 safeUV = clamp(input.uv, input.tileBounds.xy, input.tileBounds.zw);
                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, safeUV);
                half4 tint = UNITY_ACCESS_INSTANCED_PROP(Props, _BaseColor);

                half alpha = texCol.a * tint.a;
                clip(alpha - 0.02h);

                half3 rgb = texCol.rgb * tint.rgb;
                rgb = MixFog(rgb, input.fogFactor);
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Unlit"
}
