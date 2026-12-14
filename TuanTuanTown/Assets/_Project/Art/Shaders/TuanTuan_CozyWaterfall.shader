Shader "TuanTuanTown/CozyWaterfall"
{
    Properties
    {
        _WaterColor ("Cascade Turquoise", Color) = (0.36, 0.90, 0.96, 1)
        _FoamColor ("Cascade Foam White", Color) = (0.98, 0.99, 1.0, 1)
        _FallSpeed ("Cascade Speed", Range(0.2, 5.0)) = 2.1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "CozyWaterfall"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "TownSurfaces.hlsl"

            half4 _WaterColor;
            half4 _FoamColor;
            float _FallSpeed;
            half _TTT_WorldLoopActive;
            half4 _TTT_DayNightTint;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv         : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 posOS = input.positionOS.xyz;
                float pulse = sin(_Time.y * 5.2 - input.uv.y * 10.0 + input.uv.x * 6.0) * 0.06;
                posOS += input.normalOS * pulse * sin(input.uv.y * 3.14159);
                VertexPositionInputs posInputs = GetVertexPositionInputs(posOS);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float t = _Time.y * _FallSpeed;
                float2 uvA = float2(input.uv.x * 6.5, input.uv.y * 3.4 + t);
                float2 uvB = float2(input.uv.x * 11.5 + 3.1, input.uv.y * 5.8 + t * 1.45);
                float streakA = TTNoise(uvA);
                float streakB = TTNoise(uvB);

                // Crisp stylized cel-shaded turquoise core + sharp whitewater cascade ribbons
                float combined = streakA * 0.62 + streakB * 0.38;
                float ribbons = smoothstep(0.46, 0.58, combined);
                float deepStreak = smoothstep(0.28, 0.42, combined);
                float crestFoam = smoothstep(0.84, 0.95, input.uv.y + (streakA - 0.5) * 0.16);
                float plungeFoam = smoothstep(0.28, 0.04, input.uv.y - (streakB - 0.5) * 0.18);
                float whiteAmount = saturate(ribbons * 0.85 + crestFoam * 1.0 + plungeFoam * 1.0);

                half3 deepAqua = _WaterColor.rgb * half3(0.62h, 0.84h, 1.02h);
                half3 midAqua = _WaterColor.rgb;
                half3 waterBase = lerp(deepAqua, midAqua, (half)deepStreak);

                half3 worldTint = _TTT_WorldLoopActive > 0.5h ? _TTT_DayNightTint.rgb : half3(1.0h, 1.0h, 1.0h);
                half3 col = lerp(waterBase, _FoamColor.rgb, (half)whiteAmount) * lerp(worldTint, half3(1.0h, 1.0h, 1.0h), 0.38h);

                float sideFeather = smoothstep(0.0, 0.11, min(input.uv.x, 1.0 - input.uv.x));
                float alpha = saturate((0.82 + whiteAmount * 0.18) * sideFeather);
                col = MixFog(col, input.fogFactor);
                return half4(col, (half)alpha);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Unlit"
}
