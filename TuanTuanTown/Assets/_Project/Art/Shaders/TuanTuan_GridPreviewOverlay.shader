Shader "TuanTuanTown/GridPreviewOverlay"
{
    Properties
    {
        _BaseColor ("Tint Color", Color) = (0.22, 0.94, 0.56, 0.52)
        _RimColor ("Rim Highlight", Color) = (0.65, 1.0, 0.80, 0.90)
        _RimPower ("Rim Power", Range(0.5, 6.0)) = 2.0
        _PulseSpeed ("Pulse Speed", Range(0.0, 10.0)) = 3.2
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+20"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "GhostPreview"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            half _RimPower;
            half _PulseSpeed;

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(half4, _BaseColor)
                UNITY_DEFINE_INSTANCED_PROP(half4, _RimColor)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normInputs.normalWS;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                half4 baseCol = UNITY_ACCESS_INSTANCED_PROP(Props, _BaseColor);
                half4 rimCol = UNITY_ACCESS_INSTANCED_PROP(Props, _RimColor);

                float3 N = normalize(input.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));
                half fresnel = pow(1.0h - saturate(dot(N, V)), _RimPower);
                half pulse = 0.85h + 0.15h * sin(_Time.y * _PulseSpeed);

                half3 rgb = lerp(baseCol.rgb, rimCol.rgb, saturate(fresnel * 0.85h)) * pulse;
                half alpha = saturate((baseCol.a + fresnel * 0.35h) * pulse);
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
}
