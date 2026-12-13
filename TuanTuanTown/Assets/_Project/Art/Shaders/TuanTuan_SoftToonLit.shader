Shader "TuanTuanTown/SoftToonLit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1, 1, 1, 1)

        [HideInInspector] _InlaidBase ("Pack 1 lawn underlay", Float) = 0

        [Header(Soft Toon Shading)]
        _ShadowColor ("Shadow Tint (Milky Clean)", Color) = (0.85, 0.87, 0.94, 1)
        _ShadowThreshold ("Shadow Threshold", Range(-0.5, 0.8)) = 0.08
        _ShadowFeather ("Shadow Feather", Range(0.01, 0.6)) = 0.28
        _ShadowReceiveStrength ("Cast Shadow Strength", Range(0, 1)) = 0.45

        [Header(Plush Vinyl Sheen and Rim)]
        _RimColor ("Rim Color", Color) = (1.0, 0.99, 0.96, 1)
        _RimPower ("Rim Power", Range(1.0, 8.0)) = 3.2
        _RimIntensity ("Rim Intensity", Range(0.0, 1.0)) = 0.24
        _SpecColorSoft ("Soft Specular Color", Color) = (1.0, 1.0, 1.0, 1)
        _SpecPower ("Specular Tightness", Range(4.0, 64.0)) = 18.0
        _SpecIntensity ("Specular Intensity", Range(0.0, 0.5)) = 0.08

        [Header(Ambient Lift)]
        _AmbientLift ("Milky Ambient Floor", Range(0.0, 0.5)) = 0.16
    }

    HLSLINCLUDE
    float _InlaidBase;
    // Swatch 16 in the 8x8 Pack 1 palette is a solid green backing below paving and houses.
    // Sink only that backing into the meadow. Extend the low stone edges to meet the turf.
    // Apply the same displacement to color, shadow and depth, leaving colliders untouched.
    float3 TTSeatBase(float3 ws, float2 uv)
    {
        if (_InlaidBase > .5 && ws.y < .201 && ws.y >= -.015)
        {
            bool backing = abs(uv.x-.0625)<.002 && uv.y>.625 && uv.y<.75;
            if (backing) ws.y = -.022 + ws.y*.05;
            else if (ws.y < .08) ws.y *= smoothstep(.022,.081,ws.y);
        }
        return ws;
    }
    ENDHLSL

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
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "TownSurfaces.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            float4 _BaseMap_ST;
            half4 _ShadowColor;
            half _ShadowThreshold;
            half _ShadowFeather;
            half _ShadowReceiveStrength;
            half4 _RimColor;
            half _RimPower;
            half _RimIntensity;
            half4 _SpecColorSoft;
            half _SpecPower;
            half _SpecIntensity;
            half _AmbientLift;
            half _TTT_WorldLoopActive;
            half4 _TTT_DayNightTint;

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(half4, _BaseColor)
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
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                float3 localPosition : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionWS = TTSeatBase(posInputs.positionWS,input.uv);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.localPosition = input.positionOS.xyz;
                output.normalWS = normInputs.normalWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                half4 baseColorProp = UNITY_ACCESS_INSTANCED_PROP(Props, _BaseColor);
                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 albedo = texCol.rgb * baseColorProp.rgb;

                float3 N = normalize(input.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 L = normalize(mainLight.direction);

                float2 wp = input.positionWS.xz;
                float y = input.positionWS.y;
                float pixel = max(length(ddx(wp)),length(ddy(wp)));
                half3 contact = TTGroundContact(wp);
                half groundFace = smoothstep(.55,.95,N.y)*(1.-smoothstep(.119,.18,y));
                // Object-space pigment stays put on a moving prop. Pavers share a continuous fine grain.
                float2 surfaceUV = lerp(input.localPosition.xz + input.localPosition.y*float2(.51,.87),wp,groundFace);
                float grain = TTNoise(surfaceUV*19.)-.5;
                float wash = TTNoise(surfaceUV*3.9)-.5;
                half pigment = smoothstep(.12,.39,max(albedo.r,max(albedo.g,albedo.b))-min(albedo.r,min(albedo.g,albedo.b)));
                // Atlas indices identify material, including wood with different stain colours.
                int swatch = (int)floor(input.uv.x*8.)+8*(7-(int)floor(input.uv.y*8.));
                half timber = ((swatch>=2 && swatch<=6) && _InlaidBase>.5) ? 1. : 0.;
                half wood = max(timber, smoothstep(.04,.16,albedo.r-albedo.g) * smoothstep(.012,.06,albedo.g-albedo.b)
                          * (1.-smoothstep(.44,.64,albedo.r)) * (1.-groundFace));
                half clay = ((swatch==12 || swatch==54 || swatch==7) && _InlaidBase>.5) ? 1. : 0.;
                half rock = groundFace*(1.-wood);
                float fine = 1.-smoothstep(.016,.073,pixel);
                float2 plank = input.localPosition.xz+input.localPosition.y*float2(.25,.92);
                float bend = TTNoise(plank*float2(1.8,4.1));
                float lineUV = plank.y*38.+bend*3.9+wash*.75;
                float fiber = sin(lineUV)+.44*sin(lineUV*2.03);
                float rings = TTNoise(float2(plank.x*2.1,plank.y*31.+bend*1.3))-.5;
                float flake = TTNoise(surfaceUV*8.3+wash*.54)-.5;
                float pits = smoothstep(.24,.48,grain)*fine;
                float strata = wash*.24+flake*.24+fine*(grain*.185-pits*.18);
                float lumber = wash*.19+fiber*.049*fine+rings*.22;
                albedo *= 1.+lerp(strata*max(rock,pigment*.49),lumber,wood);
                albedo *= lerp(1.,float3(1.05,.94,.89),clay);
                albedo *= lerp(1.,float3(1.03,1.,.96),rock*wash+.22*wood);
                // Surface gradient in world units, with the original mesh normal as the reference.
                float h = rock*(.016*flake+.009*wash+.006*grain*fine-.004*pits)+wood*lumber*.015;
                float3 dx = ddx(input.positionWS), dy = ddy(input.positionWS);
                float3 tx = cross(dy,N), ty = cross(N,dx);
                float area = dot(dx,tx);
                float3 grad = (ddx(h)*tx+ddy(h)*ty)*sign(area)/max(abs(area),1e-8);
                N = normalize(N-clamp(grad,-.38,.38));
                half matte = saturate(max(max(wood,groundFace),pigment*.75));

                // Soft half-Lambert ramp so white mochi stays creamy & luminous while keeping silky 3D spherical volume
                half ndl = dot(N, L);
                half halfLambert = ndl * 0.5h + 0.5h;
                half litFactor = smoothstep(_ShadowThreshold - _ShadowFeather, _ShadowThreshold + _ShadowFeather, ndl);
                half shadowAtten = lerp(1.0h, mainLight.shadowAttenuation, _ShadowReceiveStrength);
                half lightTerm = saturate(litFactor * shadowAtten);

                // Gentle spherical top/chin volume gradient matching v1.3 blind-box studio render
                half hemi = saturate(N.y * 0.45h + 0.55h);
                half3 litColor = lerp(half3(0.92h, 0.93h, 0.96h), half3(0.985h, 0.982h, 0.975h), hemi);
                half3 shadowSide = _ShadowColor.rgb * lerp(0.92h, 1.02h, hemi);
                half3 shadeRamp = lerp(shadowSide, litColor, lightTerm);
                // Cool skylight on shaded walls and a broad falloff under the roof.
                shadeRamp *= lerp(half3(.79,.83,.91),half3(1.08,1.055,1.0),saturate(ndl*.69+.48));
                shadeRamp *= 1.-(1.-mainLight.shadowAttenuation)*half3(.50,.43,.32);
                shadeRamp *= 1.-(1.-hemi)*half3(.13,.10,.05);

                // Keep ambient clean & soft without blowing out pure white into flat #FFFFFF
                half3 lightTint = lerp(half3(1.0h, 1.0h, 1.0h), saturate(mainLight.color), 0.35h);

                // SSAO (DepthNormals source): only softly settles creases / contact seams.
                // Preserve the contact occlusion under the eaves.
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(screenUV);
                half aoDirect = lerp(aoFactor.indirectAmbientOcclusion, aoFactor.directAmbientOcclusion, lightTerm);

                half3 diffuse = albedo * shadeRamp * lightTint * lerp(1.0h, aoDirect, 0.72h)
                              + albedo * (_AmbientLift * 0.15h * hemi) * aoFactor.indirectAmbientOcclusion;

                half3 worldTint = _TTT_WorldLoopActive > 0.5h ? _TTT_DayNightTint.rgb : half3(1.0h, 1.0h, 1.0h);
                diffuse *= worldTint;

                #if defined(_ADDITIONAL_LIGHTS)
                if (_TTT_WorldLoopActive > 0.5h)
                {
                    uint pixelLightCount = GetAdditionalLightsCount();
                    for (uint lightIndex = 0u; lightIndex < pixelLightCount; ++lightIndex)
                    {
                        Light addLight = GetAdditionalLight(lightIndex, input.positionWS);
                        half addNdl = saturate(dot(N, addLight.direction) * 0.5h + 0.5h);
                        diffuse += albedo * addLight.color * (addLight.distanceAttenuation * addNdl * 0.55h);
                    }
                }
                #endif

                // Keep a soft highlight on the characters and diffuse reflections on dry paving.
                float3 H = normalize(L + V);
                half spec = pow(saturate(dot(N, H)), _SpecPower) * _SpecIntensity * lightTerm * lerp(.68h,.085h,matte);

                // Soft warm plush Fresnel rim light (gentle so highlights never clip flat)
                half fresnel = pow(1.0h - saturate(dot(N, V)), _RimPower);
                half rimMask = saturate(halfLambert * 0.65h + 0.35h);
                half3 rim = _RimColor.rgb * (fresnel * _RimIntensity * rimMask * lerp(.92h,.34h,matte)) * worldTint;

                // Soft filmic shoulder prevents blown-out flat white while keeping snow-mochi brightness
                half3 rawCol = diffuse + _SpecColorSoft.rgb * spec + rim;
                half3 finalCol = rawCol / (1.0h + max(rawCol - 0.85h, 0.0h) * 0.45h);
                half night = _TTT_WorldLoopActive * saturate((_TTT_NightGlowFactor-.1h)*.49h);
                finalCol *= 1.-TTCanopy(wp)*half3(.20,.14,.045)*(1.-night);
                half facing = saturate(N.y);
                half wet = _TTT_Rain * facing * max(groundFace, pigment*.25);
                finalCol = TTRainFilm(finalCol,wp,worldTint*half3(.56,.74,.92),wet);
                half nearFloor = 1.-smoothstep(.08,.54,y);
                half foot = TTFoot(wp)*groundFace;
                half ao = nearFloor*lerp(.95,.13,groundFace);
                // Cool contact at the foot of a stone, fading toward the exposed top.
                half edgeShade = _InlaidBase * (1.-smoothstep(.008,.081,y)) * (1.-.6*groundFace);
                finalCol *= 1.-half3(.33,.285,.21)*edgeShade;
                finalCol = TTSettle(finalCol, contact, foot, night*(1.-smoothstep(.1,2.,y)), ao);
                finalCol = MixFog(finalCol, input.fogFactor);
                return half4(finalCol, 1.0h);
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
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings ShadowPassVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 positionWS = TTSeatBase(TransformObjectToWorld(input.positionOS.xyz),input.uv);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif

                output.positionCS = positionCS;
                return output;
            }

            half4 ShadowPassFragment(Varyings input) : SV_Target
            {
                return 0;
            }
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
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings DepthOnlyVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionCS = TransformWorldToHClip(TTSeatBase(TransformObjectToWorld(input.positionOS.xyz),input.uv));
                return output;
            }

            half4 DepthOnlyFragment(Varyings input) : SV_Target
            {
                return 0;
            }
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
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings DepthNormalsVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                output.positionCS = TransformWorldToHClip(TTSeatBase(TransformObjectToWorld(input.positionOS.xyz),input.uv));
                output.normalWS = NormalizeNormalPerVertex(GetVertexNormalInputs(input.normalOS).normalWS);
                return output;
            }

            half4 DepthNormalsFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                #if defined(_GBUFFER_NORMALS_OCT)
                    float3 normalWS = normalize(input.normalWS);
                    float2 octNormalWS = PackNormalOctQuadEncode(normalWS);
                    float2 remappedOctNormalWS = saturate(octNormalWS * 0.5 + 0.5);
                    half3 packedNormalWS = PackFloat2To888(remappedOctNormalWS);
                    return half4(packedNormalWS, 0.0);
                #else
                    return half4(NormalizeNormalPerPixel(input.normalWS), 0.0);
                #endif
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
