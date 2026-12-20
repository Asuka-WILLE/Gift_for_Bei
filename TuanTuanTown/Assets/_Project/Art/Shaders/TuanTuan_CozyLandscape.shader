Shader "TuanTuanTown/CozyLandscape"
{
    Properties
    {
        _CliffColor ("Slope Cliff Color", Color) = (0.74, 0.70, 0.62, 1)
        _CliffDark ("Slope Cliff Shade", Color) = (0.50, 0.48, 0.45, 1)
        _ShadowColor ("Cast Shadow Tint", Color) = (0.36, 0.52, 0.46, 1)
        _ShadowStrength ("Shadow Strength", Range(0.0, 1.0)) = 0.55
        _RimIntensity ("Soft Rim Intensity", Range(0.0, 0.5)) = 0.08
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
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "TownSurfaces.hlsl"

            half4 _CliffColor;
            half4 _CliffDark;
            half4 _ShadowColor;
            half _ShadowStrength;
            half _RimIntensity;
            half _TTT_WorldLoopActive;
            half4 _TTT_DayNightTint;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  color      : COLOR;
                float2 terrainMask : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                half4  color      : COLOR;
                float  fogFactor  : TEXCOORD2;
                float2 terrainMask : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normInputs.normalWS;
                output.color = input.color;
                output.terrainMask = input.terrainMask;
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 wp = input.positionWS.xz;
                float pixel = max(length(ddx(wp)), length(ddy(wp)));
                float3 N = normalize(input.normalWS);

                // Crisp painterly grass brushwork shared across playable meadow & rolling hills
                half3 meadow = TTMeadow(wp, pixel);
                float n1 = TTNoise(wp * 0.18);
                float n2 = TTNoise(wp * 0.65 + 4.3);
                float hillGrassFade = 1.0 - smoothstep(14.0, 26.0, input.positionWS.y);

                // Match y < 0.36m skirts 100% into TTMeadow; blend brushwork texture across green slopes (y = 0..24m)
                half3 vcol = input.color.rgb * (0.94h + 0.12h * (half)n2);
                half3 texturedHill = lerp(vcol, vcol * (0.52h + 0.72h * meadow), (half)(hillGrassFade * (0.45 + 0.55 * saturate(input.color.a))));
                float baseSkirt = 1.0 - smoothstep(0.02, 0.36, input.positionWS.y);
                float flatStitch = 1.0 - smoothstep(0.25, 1.85, abs(input.positionWS.y));
                half stitchWeight = (half)saturate(max(baseSkirt, flatStitch * saturate(input.color.a)));
                half3 baseAlbedo = lerp(texturedHill, meadow, stitchWeight);

                // Crisp 3-band stylized stepped limestone cliffs on steep mountain faces (y > 2.6m)
                float slope = 1.0 - saturate(N.y);
                float cliffMask = saturate(smoothstep(0.30, 0.52, slope) * smoothstep(2.6, 8.2, input.positionWS.y) * (1.0 - saturate(input.color.a) * 0.55));
                float strataCoord = input.positionWS.y * 0.34 + TTNoise(wp * 0.14) * 2.6;
                float strataWave = frac(strataCoord) + (n1 - 0.5) * 0.32;
                float fissure = smoothstep(0.64, 0.80, TTNoise(wp * 0.38 + float2(input.positionWS.y * 0.14, 0.0)));
                half3 rockLight = half3(0.815h, 0.780h, 0.718h);
                half3 rockMid   = half3(0.686h, 0.655h, 0.604h);
                half3 rockCrev  = half3(0.460h, 0.465h, 0.490h);
                half bandStep = (half)smoothstep(0.22, 0.58, strataWave);
                half3 cliffCol = lerp(rockMid, rockLight, bandStep);
                cliffCol = lerp(cliffCol, rockCrev, (half)(fissure * 0.72));
                cliffCol *= (0.95h + 0.10h * (half)n2);
                half3 albedo = lerp(baseAlbedo, cliffCol, (half)cliffMask);

                // Broad alpine faces read as blue shadow and snow, even below the sun.
                float altitude = input.positionWS.y;
                half alpine = smoothstep(14.,32.,altitude);
                albedo = lerp(albedo, input.color.rgb, alpine);

                // Paint both winding tracks into the ground, without elevated slabs.
                float along = -136.0 - wp.y;
                float track = abs(abs(wp.x + 8.) - (60. + .44*along + 5.*sin(.068*along)));
                half road = smoothstep(-.2, 2., along) * (1.-smoothstep(89.,104.,along))
                          * (1. - smoothstep(1.35,2.48,track + (n2-.5)*.76));
                albedo = lerp(albedo, half3(.73,.50,.25)*(.88+.20*n1),road);
                half wetSand = smoothstep(.14,.80, input.terrainMask.y + .17*(n1-.5));
                albedo = lerp(albedo, half3(.88,.69,.37)*(.86+.18*n2), wetSand);
                albedo *= 1. - input.terrainMask.x*half3(.55,.39,.22);
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half3 sunTint = lerp(half3(1.0h, 1.0h, 1.0h), saturate((half3)mainLight.color), 0.35h);
                float3 L = normalize(mainLight.direction);
                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));

                // Flat meadow skirt keeps wrap lighting to match MeadowGridS4 identically; hills get crisp soft-toon shading
                half wrap = clamp(1.0h + (dot(N, L) - L.y) * 0.93h, 0.54h, 1.38h);
                half hillToon = lerp(0.66h, 1.16h, (half)smoothstep(-0.08, 0.24, dot(N, L)));
                half lightScalar = lerp(hillToon, wrap, (half)baseSkirt);
                half facing = saturate(.28 + dot(N,L)*.65 + .16*N.x);
                half3 mountainLight = lerp(half3(.46,.59,.81),half3(1.12,1.08,.99),facing);
                half3 litBase = albedo * sunTint * lerp(lightScalar.xxx, mountainLight, alpine);

                half shadowTerm = lerp(1.0h, mainLight.shadowAttenuation, saturate(_ShadowStrength));
                half3 worldTint = _TTT_WorldLoopActive > 0.5h ? _TTT_DayNightTint.rgb : half3(1.0h, 1.0h, 1.0h);
                half3 litCol = lerp(litBase * _ShadowColor.rgb, litBase, shadowTerm) * worldTint;

                // Soft atmospheric rim on distant hills & gentle drifting cloud shadows
                half hemi = saturate(N.y * 0.4h + 0.6h);
                half fres = pow(1.0h - saturate(dot(N, V)), 3.2h);
                litCol += sunTint * (fres * _RimIntensity * hemi * (1.0h - baseSkirt)) * worldTint;

                half night = _TTT_WorldLoopActive * saturate((_TTT_NightGlowFactor - 0.1h) * 0.49h);
                litCol *= 1.0h - TTCanopy(wp) * half3(0.16h, 0.11h, 0.035h) * (1.0h - night);
                half movingShade = smoothstep(.35,.69, TTNoise(wp*.023 + _Time.y*float2(.014,.008)));
                litCol *= 1.-movingShade*smoothstep(1.,9.,altitude)*half3(.19,.12,.035);
                litCol = MixFog(litCol, input.fogFactor);
                // Preserve moonlit ridges instead of a black fog silhouette.
                litCol += half3(.009,.021,.066)*night*smoothstep(305.,740.,length(wp));
                return half4(litCol, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowPassVertex(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                output.positionCS = positionCS;
                return output;
            }

            half4 ShadowPassFragment(Varyings input) : SV_Target { return 0; }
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

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings DepthOnlyVertex(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return o;
            }

            half4 DepthOnlyFragment(Varyings input) : SV_Target { return 0; }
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
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };

            Varyings DepthNormalsVertex(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.normalWS = NormalizeNormalPerVertex(GetVertexNormalInputs(input.normalOS).normalWS);
                return o;
            }

            half4 DepthNormalsFragment(Varyings input) : SV_Target
            {
                #if defined(_GBUFFER_NORMALS_OCT)
                    float3 n = normalize(input.normalWS);
                    float2 oct = PackNormalOctQuadEncode(n) * 0.5 + 0.5;
                    return half4(PackFloat2To888(saturate(oct)), 0.0);
                #else
                    return half4(NormalizeNormalPerPixel(input.normalWS), 0.0);
                #endif
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
