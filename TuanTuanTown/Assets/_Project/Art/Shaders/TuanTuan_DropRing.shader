Shader "TuanTuanTown/DropRing"
{
    Properties
    {
        _BaseColor ("Ring Color", Color) = (0.35, 0.92, 0.72, 0.85)
        _HighlightColor ("Highlight Color", Color) = (1.0, 0.88, 0.32, 0.96)
        _HighlightAmount ("Highlight Amount", Range(0, 1)) = 0
        _RingRadius ("Ring Radius", Range(0.2, 0.49)) = 0.43
        _RingThickness ("Ring Thickness", Range(0.01, 0.15)) = 0.055
        _FillOpacity ("Inner Glow Fill", Range(0, 0.5)) = 0.18
        _DashCount ("Dash Count (0=Solid)", Range(0, 32)) = 0
        _PulseSpeed ("Pulse Speed", Range(0, 8)) = 2.6
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+5"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "DropRingForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            Offset -3, -3

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            half _RingRadius;
            half _RingThickness;
            half _FillOpacity;
            half _DashCount;
            half _PulseSpeed;

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(half4, _BaseColor)
                UNITY_DEFINE_INSTANCED_PROP(half4, _HighlightColor)
                UNITY_DEFINE_INSTANCED_PROP(half, _HighlightAmount)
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
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float2 centered = input.uv - float2(0.5, 0.5);
                float dist = length(centered);

                half4 baseCol = UNITY_ACCESS_INSTANCED_PROP(Props, _BaseColor);
                half4 hiCol = UNITY_ACCESS_INSTANCED_PROP(Props, _HighlightColor);
                half hiAmt = UNITY_ACCESS_INSTANCED_PROP(Props, _HighlightAmount);
                half4 col = lerp(baseCol, hiCol, hiAmt);

                float pulse = sin(_Time.y * _PulseSpeed) * 0.5 + 0.5;
                float radius = _RingRadius + lerp(0.0, 0.014, pulse) + hiAmt * 0.012;
                float halfThick = _RingThickness * (0.5 + hiAmt * 0.22);

                // Crisp anti-aliased outer ring
                float ringDist = abs(dist - radius);
                float ringMask = 1.0 - smoothstep(halfThick * 0.6, halfThick * 1.15, ringDist);

                // Optional animated dashes for dynamic landing reticle
                if (_DashCount > 0.5)
                {
                    float angle = atan2(centered.y, centered.x) + _Time.y * 0.85;
                    float dashWave = sin(angle * _DashCount);
                    float dashMask = smoothstep(-0.15, 0.25, dashWave);
                    ringMask *= lerp(0.28, 1.0, dashMask);
                }

                // Soft translucent inner meadow pad + gentle center pip
                float insideMask = 1.0 - smoothstep(radius - halfThick, radius, dist);
                float radialSoft = saturate(dist / max(radius, 0.01));
                float fillAlpha = insideMask * (_FillOpacity + hiAmt * 0.14) * lerp(0.45, 1.0, radialSoft * radialSoft);
                float centerDot = (1.0 - smoothstep(0.045, 0.075, dist)) * (0.45 + hiAmt * 0.45);

                half finalAlpha = saturate((ringMask + fillAlpha + centerDot) * col.a);
                clip(finalAlpha - 0.005h);

                half3 finalRgb = col.rgb * (1.0h + ringMask * (0.18h + hiAmt * 0.25h));
                return half4(finalRgb, finalAlpha);
            }
            ENDHLSL
        }
    }
}
