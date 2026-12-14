Shader "TuanTuanTown/SpeechBubble"
{
    Properties
    {
        [MainColor] _BaseColor ("Bubble Fill Color", Color) = (1.0, 0.99, 0.96, 0.96)
        _BorderColor ("Bubble Border Color", Color) = (0.45, 0.34, 0.28, 0.95)
        _Aspect ("Pill Aspect Ratio (W/H)", Range(1.0, 12.0)) = 3.4
        _CornerRadius ("Corner Radius", Range(0.05, 0.48)) = 0.34
        _BorderThickness ("Border Thickness", Range(0.01, 0.12)) = 0.045
        _TailSize ("Bottom Tail Size", Range(0.0, 0.25)) = 0.14
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+25"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "SpeechBubbleForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(half4, _BaseColor)
                UNITY_DEFINE_INSTANCED_PROP(half4, _BorderColor)
                UNITY_DEFINE_INSTANCED_PROP(half, _Aspect)
                UNITY_DEFINE_INSTANCED_PROP(half, _CornerRadius)
                UNITY_DEFINE_INSTANCED_PROP(half, _BorderThickness)
                UNITY_DEFINE_INSTANCED_PROP(half, _TailSize)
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
                float  fogFactor  : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float SdRoundBox(float2 p, float2 b, float r)
            {
                float2 q = abs(p) - b + r;
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
            }

            float SdTriangleIsosceles(float2 p, float2 q)
            {
                p.x = abs(p.x);
                float2 a = p - q * clamp(dot(p, q) / dot(q, q), 0.0, 1.0);
                float2 b = p - q * float2(clamp(p.x / q.x, 0.0, 1.0), 1.0);
                float s = -sign(q.y);
                float2 d = min(float2(dot(a, a), s * (p.x * q.y - p.y * q.x)),
                               float2(dot(b, b), s * (p.y - q.y)));
                return -sqrt(d.x) * sign(d.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = posInputs.positionCS;
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float aspect = max(1.0, (float)UNITY_ACCESS_INSTANCED_PROP(Props, _Aspect));
                float cornerRadius = (float)UNITY_ACCESS_INSTANCED_PROP(Props, _CornerRadius);
                float borderThickness = (float)UNITY_ACCESS_INSTANCED_PROP(Props, _BorderThickness);
                float tailSize = (float)UNITY_ACCESS_INSTANCED_PROP(Props, _TailSize);

                // Center UV, lift pill body slightly so bottom tail fits cleanly inside [0..1]
                float2 p = (input.uv - float2(0.5, 0.56)) * float2(aspect, 1.0);

                float pillDist = SdRoundBox(p, float2(aspect * 0.47, 0.38), min(0.36, cornerRadius));
                float tailDist = 10.0;
                if (tailSize > 0.005)
                {
                    // Pointing down at tipY; base stays tucked inside the pill bottom (-0.34)
                    float tailHeight = min(0.18, tailSize * 1.25);
                    float tipY = -0.36 - tailHeight;
                    float2 tp = p - float2(0.0, tipY);
                    tailDist = SdTriangleIsosceles(tp, float2(tailSize, tailHeight + 0.02));
                }

                float d = min(pillDist, tailDist);
                float aa = max(fwidth(d), 0.008);

                half4 fillCol = UNITY_ACCESS_INSTANCED_PROP(Props, _BaseColor);
                half4 borderCol = UNITY_ACCESS_INSTANCED_PROP(Props, _BorderColor);

                half shapeAlpha = 1.0h - (half)smoothstep(0.0, aa, d);
                clip(shapeAlpha - 0.15h);

                half innerMask = 1.0h - (half)smoothstep(-borderThickness, -borderThickness + aa, d);
                // Soft pastel top sheen inside bubble
                half topGlow = saturate((input.uv.y - 0.35h) * 0.12h);
                half3 innerRgb = saturate(fillCol.rgb + topGlow);
                half3 finalRgb = lerp(borderCol.rgb, innerRgb, innerMask);
                half finalAlpha = lerp(borderCol.a, fillCol.a, innerMask) * shapeAlpha;

                finalRgb = MixFog(finalRgb, input.fogFactor);
                return half4(finalRgb, finalAlpha);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Unlit"
}
