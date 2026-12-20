Shader "TuanTuanTown/CozyWater"
{
    Properties
    {
        _ShallowColor ("Shallow Turquoise", Color) = (0.28, 0.88, 0.84, 1)
        _DeepColor ("Deep Cerulean", Color) = (0.06, 0.52, 0.78, 1)
        _FoamColor ("Foam Color", Color) = (0.96, 0.99, 1.0, 1)
        _FlowSpeed ("Flow Speed", Range(0.0, 3.0)) = 0.85
        _Alpha ("Base Water Opacity", Range(0.4, 1.0)) = 0.86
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
            Name "CozyWater"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "TownSurfaces.hlsl"

            half4 _ShallowColor;
            half4 _DeepColor;
            half4 _FoamColor;
            float _FlowSpeed;
            half _Alpha;
            half _TTT_WorldLoopActive;
            half4 _TTT_DayNightTint;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                half4  color      : COLOR;
                float  fogFactor  : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 posOS = input.positionOS.xyz;
                float wave = sin(_Time.y * 2.1 + posOS.x * 0.45 + posOS.z * 0.35) * 0.018;
                posOS.y += wave;

                VertexPositionInputs posInputs = GetVertexPositionInputs(posOS);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normInputs.normalWS;
                output.uv = input.uv;
                output.color = input.color;
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 wp = input.positionWS.xz;
                float t = _Time.y * _FlowSpeed;

                // Dual scrolled ripples along river UV.y (downstream) and world coordinates
                float2 flowA = float2(input.uv.x * 3.4, input.uv.y * 1.15 - t * 0.65);
                float2 flowB = float2(wp.x * 0.38 + t * 0.14, wp.y * 0.38 - t * 0.28);
                float n1 = TTNoise(flowA * 3.2);
                float n2 = TTNoise(flowB * 2.4 + n1 * 0.6);
                float ripple = abs(n1 - n2);

                // Bank edge distance from uv.x (0..1 across river width, or 0.5 center for lakes)
                float edgeDist = min(input.uv.x, 1.0 - input.uv.x) * 2.0;
                float depthFactor = smoothstep(0.06, 0.72, edgeDist);
                half3 waterCol = lerp(_ShallowColor.rgb, _DeepColor.rgb, (half)(depthFactor * 0.85 + n1 * 0.15));

                // Shimmering bright wave crests + bank foam + vertexColor.r plunge turbulence foam
                float caustic = (1.0 - smoothstep(0.02, 0.11, ripple)) * 0.42;
                float bankFoam = (1.0 - smoothstep(0.02, 0.18, edgeDist + (n2 - 0.5) * 0.10)) * 0.72;
                float crestFoam = smoothstep(0.55, 0.92, input.color.r + (n1 - 0.5) * 0.28) * 0.85;
                float farWater = smoothstep(45.,145.,distance(input.positionWS,_WorldSpaceCameraPos));
                float glint = TTNoise(wp*float2(.24,.78) + float2(-t*.3,t*.32));
                caustic = lerp(caustic, smoothstep(.73,.84,glint)*.54, farWater);
                float foam = saturate(caustic + bankFoam + crestFoam);

                Light mainLight = GetMainLight();
                float3 N = normalize(input.normalWS + float3((n1 - 0.5) * 0.14, 0.0, (n2 - 0.5) * 0.14));
                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));
                float3 H = normalize(normalize(mainLight.direction) + V);
                half fresnel = pow(1.0h - saturate(dot(N, V)), 3.0h);
                half spec = pow(saturate(dot(N, H)), 54.0h);

                half3 worldTint = _TTT_WorldLoopActive > 0.5h ? _TTT_DayNightTint.rgb : half3(1.0h, 1.0h, 1.0h);
                half3 skyReflect = lerp(half3(0.45h, 0.78h, 1.00h), half3(0.24h, 0.36h, 0.68h),
                    saturate((_TTT_NightGlowFactor - 0.1h) * 0.49h));

                half3 col = lerp(waterCol, _FoamColor.rgb, (half)(foam * 0.78));
                col = lerp(col, skyReflect, fresnel * 0.35h);
                col *= worldTint;
                col += saturate((half3)mainLight.color) * (spec * 0.65h);

                float alpha = saturate(_Alpha * smoothstep(0.0, 0.09, edgeDist + 0.03) + foam * 0.25);
                alpha *= smoothstep(0.,.032,edgeDist);
                col = MixFog(col, input.fogFactor);
                return half4(col, (half)alpha);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Unlit"
}
