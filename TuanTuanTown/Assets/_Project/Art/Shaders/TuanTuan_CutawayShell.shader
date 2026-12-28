Shader "TuanTuanTown/CutawayShell"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1, 1, 1, 1)

        [HideInInspector] _InlaidBase ("Pack 1 lawn underlay", Float) = 1

        [Header(Soft Toon Shading)]
        _ShadowColor ("Shadow Tint (Milky Clean)", Color) = (0.80, 0.84, 0.91, 1)
        _ShadowThreshold ("Shadow Threshold", Range(-0.5, 0.8)) = 0.12
        _ShadowFeather ("Shadow Feather", Range(0.01, 0.6)) = 0.36
        _ShadowReceiveStrength ("Cast Shadow Strength", Range(0, 1)) = 0.38

        [Header(Plush Vinyl Sheen and Rim)]
        _RimColor ("Rim Color", Color) = (1.0, 0.99, 0.97, 1)
        _RimPower ("Rim Power", Range(1.0, 8.0)) = 3.3
        _RimIntensity ("Rim Intensity", Range(0.0, 1.0)) = 0.14
        _SpecColorSoft ("Soft Specular Color", Color) = (1.0, 1.0, 1.0, 1)
        _SpecPower ("Specular Tightness", Range(4.0, 64.0)) = 20.0
        _SpecIntensity ("Specular Intensity", Range(0.0, 0.5)) = 0.045
        _AmbientLift ("Milky Ambient Floor", Range(0.0, 0.5)) = 0.10

        [Header(Optional Glow Mode)]
        [HDR] _EmissionColor ("Emission Color", Color) = (1.0, 0.84, 0.42, 1)
        _EmissionStrength ("Emission Strength", Range(0.0, 5.0)) = 0.0

        [Header(Dollhouse Translucent Roof Cutaway)]
        _CutawayAmount ("Cutaway Amount", Range(0.0, 1.0)) = 0.0
        _RoofAlpha ("Translucent Roof Base Alpha", Range(0.05, 0.8)) = 0.11
        _RoofRimAlpha ("Translucent Roof Fresnel Rim Alpha", Range(0.05, 0.9)) = 0.23
        _CutawayCenterWS ("Cutaway Center WS", Vector) = (0, 0, 0, 0)
        _CutawayForwardWS ("Cutaway Back Axis WS", Vector) = (0, 0, 1, 0)
        _CutawayRightWS ("Cutaway Right Axis WS (w=MinFrontCutY)", Vector) = (1, 0, 0, 0.42)
        _CutawayParams ("HalfW, CutWallH, HalfD, BuildH", Vector) = (3.0, 2.2, 3.0, 5.5)
        _CutawayWallColor ("Interior Wall Plaster", Color) = (0.97, 0.92, 0.82, 1)
        _CutawayEdgeColor ("Cut Cross-Section Trim", Color) = (0.85, 0.65, 0.43, 1)
        _InteriorFloorY ("Interior Floor World Y", Float) = 0.22
        _InteriorMidCapCutY ("Optional Internal Horizontal Cap Discard Y", Float) = -10.0
        _DoorCutoutPos ("Door Local Pos (xyz, w=active)", Vector) = (0, 0.22, -1.5, 0)
        _DoorCutoutSize ("Door Size (halfW, height, halfD, arch)", Vector) = (0.46, 1.38, 0.72, 1)
    }

    HLSLINCLUDE
    float _InlaidBase;

    float3 TTSeatBaseCutaway(float3 ws, float2 uv)
    {
        if (_InlaidBase > 0.5 && ws.y < 0.201 && ws.y >= -0.015)
        {
            bool backing = abs(uv.x - 0.0625) < 0.002 && uv.y > 0.625 && uv.y < 0.75;
            if (backing) ws.y = -0.022 + ws.y * 0.05;
            else if (ws.y < 0.08) ws.y *= smoothstep(0.022, 0.081, ws.y);
        }
        return ws;
    }

    // Signed vertical distance relative to the smooth architectural cutaway plane:
    //   <= 0 : opaque lower shell (foundation plinth, lower rear/side walls)
    //   >  0 : silky semi-transparent roof & upper front facade
    float4 _TTFollowPoint;
    float4 _TTFollowEye;

    float EvaluateCutawaySignedDist(float3 positionWS, float amount, float3 center, float3 backAxis, float minFrontCutY, float4 params)
    {
        if (amount <= 0.001)
            return -10.0;

        // Route the sight corridor through the existing translucent shell passes.
        if (_TTFollowPoint.w > 0.5 && positionWS.y > center.y + 0.18)
        {
            float3 axis = _TTFollowEye.xyz - _TTFollowPoint.xyz;
            float3 relTarget = positionWS - _TTFollowPoint.xyz;
            float t = dot(relTarget, axis) / max(0.001, dot(axis,axis));
            float3 side = relTarget - axis * t;
            if (t >= -0.015 && t <= 1.0 && dot(side,side) < 1.44)
                return 0.35;
        }
        float minCutY = max(0.38, minFrontCutY);
        float cutWallH = max(minCutY, params.y);
        float halfD = max(1.0, params.z);

        float3 rel = positionWS - center;
        float ly = rel.y;
        // Protect exterior stone plinths, foundations, and patios as permanently opaque
        if (ly < minCutY - 0.005)
            return -10.0;

        float lz = dot(rel, backAxis);
        float ramp = smoothstep(-halfD * 0.08, halfD * 0.34, lz);
        float targetCutY = lerp(minCutY, cutWallH, ramp);
        return ly - targetCutY;
    }

    bool IsInsideDoorwayPortal(
        float3 positionWS,
        float3 center,
        float3 backAxis,
        float3 rightAxis,
        float4 doorPos,
        float4 doorSize)
    {
        if (doorPos.w <= 0.01)
            return false;

        float3 rel = positionWS - center;
        float lx = dot(rel, rightAxis);
        float ly = rel.y;
        float lz = dot(rel, backAxis);

        float dx = abs(lx - doorPos.x);
        float dz = abs(lz - doorPos.z);
        float dy = ly - doorPos.y;

        if (dy < -0.005 || dy > doorSize.y)
            return false;
        if (dz > doorSize.z)
            return false;

        float halfW = doorSize.x;
        if (doorSize.w > 0.5 && dy > doorSize.y * 0.65)
        {
            float archSpan = max(0.05, doorSize.y * 0.35);
            float u = saturate((dy - doorSize.y * 0.65) / archSpan);
            halfW *= sqrt(max(0.0, 1.0 - u * u));
        }

        return dx < halfW;
    }
    ENDHLSL

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
        }

        // =========================================================================
        // PASS 1: Opaque Lower Shell (clipDist <= 0)
        // Renders plinth, foundation, and lower back/side walls solidly opaque with
        // warm cream plaster on interior backfaces.
        // =========================================================================
        Pass
        {
            Name "CutawayOpaqueBase"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Cull Off
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _SHADOWS_SOFT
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
            half4 _CutawayWallColor;
            half4 _CutawayEdgeColor;
            half _TTT_WorldLoopActive;
            half4 _TTT_DayNightTint;

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(half4, _BaseColor)
                UNITY_DEFINE_INSTANCED_PROP(half4, _EmissionColor)
                UNITY_DEFINE_INSTANCED_PROP(half, _EmissionStrength)
                UNITY_DEFINE_INSTANCED_PROP(float, _CutawayAmount)
                UNITY_DEFINE_INSTANCED_PROP(float4, _CutawayCenterWS)
                UNITY_DEFINE_INSTANCED_PROP(float4, _CutawayForwardWS)
                UNITY_DEFINE_INSTANCED_PROP(float4, _CutawayRightWS)
                UNITY_DEFINE_INSTANCED_PROP(float4, _CutawayParams)
                UNITY_DEFINE_INSTANCED_PROP(float, _InteriorFloorY)
                UNITY_DEFINE_INSTANCED_PROP(float, _InteriorMidCapCutY)
                UNITY_DEFINE_INSTANCED_PROP(float4, _DoorCutoutPos)
                UNITY_DEFINE_INSTANCED_PROP(float4, _DoorCutoutSize)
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
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionWS = TTSeatBaseCutaway(posInputs.positionWS, input.uv);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = normInputs.normalWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input, FRONT_FACE_TYPE frontFace : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float cutAmount = UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayAmount);
                float3 cutCenter = UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayCenterWS).xyz;
                float3 cutBack = UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayForwardWS).xyz;
                float4 rightProp = UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayRightWS);
                float minFrontCutY = rightProp.w;
                float4 cutParams = UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayParams);

                if (IsInsideDoorwayPortal(
                    input.positionWS,
                    cutCenter,
                    cutBack,
                    rightProp.xyz,
                    UNITY_ACCESS_INSTANCED_PROP(Props, _DoorCutoutPos),
                    UNITY_ACCESS_INSTANCED_PROP(Props, _DoorCutoutSize)))
                {
                    discard;
                }

                float clipDist = EvaluateCutawaySignedDist(input.positionWS, cutAmount, cutCenter, cutBack, minFrontCutY, cutParams);
                clip(-clipDist);

                half4 baseColorProp = UNITY_ACCESS_INSTANCED_PROP(Props, _BaseColor);
                half4 emissiveProp = UNITY_ACCESS_INSTANCED_PROP(Props, _EmissionColor);
                half emissiveStrength = UNITY_ACCESS_INSTANCED_PROP(Props, _EmissionStrength);

                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 albedo = texCol.rgb * baseColorProp.rgb;

                float faceSign = IS_FRONT_VFACE(frontFace, 1.0, -1.0);
                bool isInsideBackface = faceSign < 0.0;
                float3 N = normalize(input.normalWS) * faceSign;
                float midCapCutY = UNITY_ACCESS_INSTANCED_PROP(Props, _InteriorMidCapCutY);
                if (midCapCutY > -1.0 && abs(input.positionWS.y - midCapCutY) < 0.025 && abs(N.y) > 0.96)
                {
                    float3 relCap = input.positionWS - cutCenter;
                    float capLx = abs(dot(relCap, rightProp.xyz));
                    float capLz = abs(dot(relCap, cutBack));
                    if (capLx < cutParams.x && capLz < cutParams.z)
                    {
                        discard;
                    }
                }
                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));

                half3 worldTint = _TTT_WorldLoopActive > 0.5h ? _TTT_DayNightTint.rgb : half3(1.0h, 1.0h, 1.0h);

                if (emissiveStrength > 0.01h)
                {
                    half ndv = saturate(dot(N, V));
                    half centerGlow = lerp(0.82h, 1.15h, ndv);
                    half glowScale = _TTT_WorldLoopActive > 0.5h ? _TTT_NightGlowFactor : 1.0h;
                    half3 glowCol = albedo * 0.45h * worldTint + emissiveProp.rgb * (emissiveStrength * centerGlow * glowScale);
                    glowCol = MixFog(glowCol, input.fogFactor);
                    return half4(glowCol, 1.0h);
                }

                half interiorAo = 1.0h;
                if (isInsideBackface)
                {
                    float interiorFloorY = UNITY_ACCESS_INSTANCED_PROP(Props, _InteriorFloorY);
                    float relFloorH = input.positionWS.y - interiorFloorY;
                    float3 relRoom = input.positionWS - cutCenter;
                    float wallHoriz = dot(relRoom, rightProp.xyz) + dot(relRoom, cutBack);

                    // Cozy cottage vertical beadboard wainscoting + crisp chair rail + warm plaster micro-grain
                    half wainscot = smoothstep(0.46h, 0.54h, (half)relFloorH);
                    half beadGroove = (half)(sin(wallHoriz * 28.0) * 0.045);
                    half chairRail = smoothstep(0.45h, 0.50h, (half)relFloorH) * (1.0h - smoothstep(0.51h, 0.56h, (half)relFloorH));
                    half baseboard = 1.0h - smoothstep(0.06h, 0.11h, (half)relFloorH);
                    half plasterGrain = (half)((TTNoise(float2(wallHoriz * 9.5, relFloorH * 9.5)) - 0.5) * 0.055);
                    half3 timberTrim = _CutawayEdgeColor.rgb * half3(0.92h, 0.85h, 0.76h) * (1.0h + beadGroove);
                    half3 upperPlaster = _CutawayWallColor.rgb * (1.0h + plasterGrain);
                    albedo = lerp(timberTrim, upperPlaster, wainscot);
                    albedo = lerp(albedo, _CutawayEdgeColor.rgb * half3(0.76h, 0.64h, 0.52h), saturate(chairRail * 0.75h + baseboard * 0.55h));

                    // Subtle architectural interior AO (floor baseboard, ceiling cove, vertical wall corners)
                    float roomH = max(1.8, cutParams.y - interiorFloorY + 0.35);
                    half floorAo = lerp(0.83h, 1.0h, smoothstep(0.0h, 0.24h, (half)relFloorH));
                    half ceilProx = smoothstep((half)(roomH * 0.72), (half)(roomH * 1.15), (half)relFloorH);
                    half downwardCeil = saturate(-(half)N.y);
                    half ceilAo = lerp(1.0h, 0.82h, saturate(ceilProx * 0.65h + downwardCeil * 0.45h));
                    float absLx = abs(dot(relRoom, rightProp.xyz));
                    float absLz = abs(dot(relRoom, cutBack));
                    half cornerX = smoothstep((half)(cutParams.x * 0.55), (half)(cutParams.x * 0.98), (half)absLx);
                    half cornerZ = smoothstep((half)(cutParams.z * 0.55), (half)(cutParams.z * 0.98), (half)absLz);
                    half cornerAo = lerp(1.0h, 0.85h, cornerX * cornerZ);
                    interiorAo = floorAo * ceilAo * cornerAo;
                }

                // Subtle soft cream edge softening at the lower boundary (no bright orange wireframe)
                float edgeDist = abs(clipDist);
                if (cutAmount > 0.02 && edgeDist < 0.04)
                {
                    half verticalWall = saturate(1.0h - abs((half)N.y) * 1.6h);
                    half softBlend = (1.0h - smoothstep(0.01h, 0.04h, (half)edgeDist)) * verticalWall * 0.25h * (half)cutAmount;
                    albedo = lerp(albedo, _CutawayWallColor.rgb, softBlend);
                }

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 L = normalize(mainLight.direction);

                half ndl = dot(N, L);
                half halfLambert = ndl * 0.5h + 0.5h;
                half litFactor = smoothstep(_ShadowThreshold - _ShadowFeather, _ShadowThreshold + _ShadowFeather, ndl);
                half shadowAtten = lerp(1.0h, mainLight.shadowAttenuation, _ShadowReceiveStrength);
                half lightTerm = saturate(litFactor * shadowAtten);

                half hemi = saturate(N.y * 0.45h + 0.55h);
                half3 litColor = lerp(half3(0.93h, 0.94h, 0.96h), half3(0.99h, 0.985h, 0.975h), hemi);
                half3 shadowSide = _ShadowColor.rgb * lerp(0.92h, 1.02h, hemi);
                half3 shadeRamp = lerp(shadowSide, litColor, lightTerm);

                if (isInsideBackface)
                {
                    shadeRamp = lerp(shadeRamp, half3(1.02h, 0.97h, 0.89h), 0.55h);
                }

                half3 lightTint = lerp(half3(1.0h, 1.0h, 1.0h), saturate(mainLight.color), 0.35h);
                half3 diffuse = albedo * shadeRamp * lightTint + albedo * (_AmbientLift * 0.20h * hemi);
                diffuse *= worldTint;

                if (isInsideBackface)
                {
                    diffuse *= interiorAo;
                    half nightBoost = _TTT_WorldLoopActive > 0.5h ? saturate(_TTT_NightGlowFactor * 0.45h) : 0.14h;
                    half boostWeight = lerp(0.28h, 0.35h, smoothstep(0.0h, 1.0h, saturate((half)cutAmount)));
                    diffuse += albedo * half3(1.0h, 0.86h, 0.62h) * (nightBoost * boostWeight) * interiorAo;
                }

                float3 H = normalize(L + V);
                half spec = pow(saturate(dot(N, H)), _SpecPower) * _SpecIntensity * lightTerm;
                half fresnel = pow(1.0h - saturate(dot(N, V)), _RimPower);
                half rimMask = saturate(halfLambert * 0.65h + 0.35h);
                half3 rim = _RimColor.rgb * (fresnel * _RimIntensity * rimMask) * worldTint;

                half3 rawCol = diffuse + _SpecColorSoft.rgb * spec + rim;
                half3 finalCol = rawCol / (1.0h + max(rawCol - 0.85h, 0.0h) * 0.45h);
                finalCol = MixFog(finalCol, input.fogFactor);
                return half4(finalCol, 1.0h);
            }
            ENDHLSL
        }

        // =========================================================================
        // PASS 2: Translucent Roof Depth Prepass (clipDist > 0)
        // Writes ONLY the front-most roof/upper-facade surface depth so Pass 3
        // shades a single clean silky translucent silhouette with ZERO self-overlap.
        // =========================================================================
        Pass
        {
            Name "CutawayRoofDepthPrepass"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ColorMask 0
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float, _CutawayAmount)
                UNITY_DEFINE_INSTANCED_PROP(float4, _CutawayCenterWS)
                UNITY_DEFINE_INSTANCED_PROP(float4, _CutawayForwardWS)
                UNITY_DEFINE_INSTANCED_PROP(float4, _CutawayRightWS)
                UNITY_DEFINE_INSTANCED_PROP(float4, _CutawayParams)
                UNITY_DEFINE_INSTANCED_PROP(float, _InteriorFloorY)
                UNITY_DEFINE_INSTANCED_PROP(float, _InteriorMidCapCutY)
                UNITY_DEFINE_INSTANCED_PROP(float4, _DoorCutoutPos)
                UNITY_DEFINE_INSTANCED_PROP(float4, _DoorCutoutSize)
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
                float3 positionWS : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionWS = TTSeatBaseCutaway(TransformObjectToWorld(input.positionOS.xyz), input.uv);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 cutCenter = UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayCenterWS).xyz;
                float3 cutBack = UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayForwardWS).xyz;
                float4 rightProp = UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayRightWS);
                if (IsInsideDoorwayPortal(
                    input.positionWS,
                    cutCenter,
                    cutBack,
                    rightProp.xyz,
                    UNITY_ACCESS_INSTANCED_PROP(Props, _DoorCutoutPos),
                    UNITY_ACCESS_INSTANCED_PROP(Props, _DoorCutoutSize)))
                {
                    discard;
                }
                float clipDist = EvaluateCutawaySignedDist(
                    input.positionWS,
                    UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayAmount),
                    cutCenter,
                    cutBack,
                    rightProp.w,
                    UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayParams));
                clip(clipDist - 0.0005);
                return 0;
            }
            ENDHLSL
        }

        // =========================================================================
        // PASS 3: Silky Semi-Transparent Roof Ghost (clipDist > 0, ZTest Equal)
        // Shades ONLY the front-most roof surface written by Pass 2 with soft-toon
        // lighting, pastel Fresnel rim readability, and smooth 8cm boundary blend.
        // =========================================================================
        Pass
        {
            Name "CutawayRoofTranslucent"
            Tags { "LightMode" = "UniversalForwardOnly" }

            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Equal

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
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
            half _AmbientLift;
            half _RoofAlpha;
            half _RoofRimAlpha;
            half _TTT_WorldLoopActive;
            half4 _TTT_DayNightTint;

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(half4, _BaseColor)
                UNITY_DEFINE_INSTANCED_PROP(half4, _EmissionColor)
                UNITY_DEFINE_INSTANCED_PROP(half, _EmissionStrength)
                UNITY_DEFINE_INSTANCED_PROP(float, _CutawayAmount)
                UNITY_DEFINE_INSTANCED_PROP(float4, _CutawayCenterWS)
                UNITY_DEFINE_INSTANCED_PROP(float4, _CutawayForwardWS)
                UNITY_DEFINE_INSTANCED_PROP(float4, _CutawayRightWS)
                UNITY_DEFINE_INSTANCED_PROP(float4, _CutawayParams)
                UNITY_DEFINE_INSTANCED_PROP(float, _InteriorFloorY)
                UNITY_DEFINE_INSTANCED_PROP(float, _InteriorMidCapCutY)
                UNITY_DEFINE_INSTANCED_PROP(float4, _DoorCutoutPos)
                UNITY_DEFINE_INSTANCED_PROP(float4, _DoorCutoutSize)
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
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionWS = TTSeatBaseCutaway(posInputs.positionWS, input.uv);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = normInputs.normalWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float cutAmount = UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayAmount);
                float3 cutCenter = UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayCenterWS).xyz;
                float3 cutBack = UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayForwardWS).xyz;
                float4 rightProp = UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayRightWS);
                float minFrontCutY = rightProp.w;
                float4 cutParams = UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayParams);

                if (IsInsideDoorwayPortal(
                    input.positionWS,
                    cutCenter,
                    cutBack,
                    rightProp.xyz,
                    UNITY_ACCESS_INSTANCED_PROP(Props, _DoorCutoutPos),
                    UNITY_ACCESS_INSTANCED_PROP(Props, _DoorCutoutSize)))
                {
                    discard;
                }

                float clipDist = EvaluateCutawaySignedDist(input.positionWS, cutAmount, cutCenter, cutBack, minFrontCutY, cutParams);
                clip(clipDist - 0.0005);

                half4 baseColorProp = UNITY_ACCESS_INSTANCED_PROP(Props, _BaseColor);
                half4 emissiveProp = UNITY_ACCESS_INSTANCED_PROP(Props, _EmissionColor);
                half emissiveStrength = UNITY_ACCESS_INSTANCED_PROP(Props, _EmissionStrength);

                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 albedo = texCol.rgb * baseColorProp.rgb;

                float3 N = normalize(input.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));
                half ndv = saturate(dot(N, V));
                half ghostFresnel = pow(1.0h - ndv, 2.2h);

                // Smoothly dissolve from opaque (1.0) to silky translucent (_RoofAlpha.._RoofRimAlpha)
                // with a gentle 8cm transition band right above the lower opaque shell so there is no hard seam.
                half smoothT = smoothstep(0.0h, 1.0h, saturate((half)cutAmount));
                half seamFade = smoothstep(0.0h, 0.08h, (half)clipDist);
                half targetRoofAlpha = lerp(_RoofAlpha, _RoofRimAlpha, ghostFresnel);
                half finalAlpha = lerp(1.0h, targetRoofAlpha, smoothT * seamFade);

                half3 worldTint = _TTT_WorldLoopActive > 0.5h ? _TTT_DayNightTint.rgb : half3(1.0h, 1.0h, 1.0h);

                // Translucent window-glow path (never floats opaque over cutaway interior)
                if (emissiveStrength > 0.01h)
                {
                    half centerGlow = lerp(0.82h, 1.15h, ndv);
                    half glowScale = _TTT_WorldLoopActive > 0.5h ? _TTT_NightGlowFactor : 1.0h;
                    half3 glowCol = albedo * 0.45h * worldTint + emissiveProp.rgb * (emissiveStrength * centerGlow * glowScale);
                    glowCol = MixFog(glowCol, input.fogFactor);
                    return half4(glowCol, finalAlpha);
                }

                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);

                half ndl = dot(N, L);
                half halfLambert = ndl * 0.5h + 0.5h;
                half litFactor = smoothstep(_ShadowThreshold - _ShadowFeather, _ShadowThreshold + _ShadowFeather, ndl);
                half hemi = saturate(N.y * 0.45h + 0.55h);
                half3 litColor = lerp(half3(0.94h, 0.95h, 0.97h), half3(1.0h, 0.995h, 0.985h), hemi);
                half3 shadowSide = _ShadowColor.rgb * lerp(0.94h, 1.04h, hemi);
                half3 shadeRamp = lerp(shadowSide, litColor, litFactor);

                half3 lightTint = lerp(half3(1.0h, 1.0h, 1.0h), saturate(mainLight.color), 0.35h);
                half3 diffuse = albedo * shadeRamp * lightTint + albedo * (_AmbientLift * 0.25h * hemi);
                diffuse *= worldTint;

                // Soft pastel Fresnel rim highlight keeps roof silhouette charming & readable
                half3 rim = _RimColor.rgb * (ghostFresnel * (0.28h + _RimIntensity) * saturate(halfLambert * 0.65h + 0.35h)) * worldTint;
                half3 rawCol = diffuse + rim;
                half3 finalCol = rawCol / (1.0h + max(rawCol - 0.88h, 0.0h) * 0.40h);
                finalCol = MixFog(finalCol, input.fogFactor);
                return half4(finalCol, finalAlpha);
            }
            ENDHLSL
        }

        // =========================================================================
        // PASS 4: ShadowCaster (clips translucent roof zone when cutaway > 0.25
        // so bright sunlight cleanly illuminates Tuanzis & furniture inside!)
        // =========================================================================
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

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

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float, _CutawayAmount)
                UNITY_DEFINE_INSTANCED_PROP(float4, _CutawayCenterWS)
                UNITY_DEFINE_INSTANCED_PROP(float4, _CutawayForwardWS)
                UNITY_DEFINE_INSTANCED_PROP(float4, _CutawayRightWS)
                UNITY_DEFINE_INSTANCED_PROP(float4, _CutawayParams)
                UNITY_DEFINE_INSTANCED_PROP(float, _InteriorFloorY)
                UNITY_DEFINE_INSTANCED_PROP(float, _InteriorMidCapCutY)
                UNITY_DEFINE_INSTANCED_PROP(float4, _DoorCutoutPos)
                UNITY_DEFINE_INSTANCED_PROP(float4, _DoorCutoutSize)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings ShadowPassVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 positionWS = TTSeatBaseCutaway(TransformObjectToWorld(input.positionOS.xyz), input.uv);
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
                output.positionWS = positionWS;
                return output;
            }

            half4 ShadowPassFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 cutCenter = UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayCenterWS).xyz;
                float3 cutBack = UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayForwardWS).xyz;
                float4 rightProp = UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayRightWS);
                if (IsInsideDoorwayPortal(
                    input.positionWS,
                    cutCenter,
                    cutBack,
                    rightProp.xyz,
                    UNITY_ACCESS_INSTANCED_PROP(Props, _DoorCutoutPos),
                    UNITY_ACCESS_INSTANCED_PROP(Props, _DoorCutoutSize)))
                {
                    discard;
                }
                float cutAmount = UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayAmount);
                if (cutAmount > 0.25)
                {
                    float clipDist = EvaluateCutawaySignedDist(
                        input.positionWS,
                        cutAmount,
                        cutCenter,
                        cutBack,
                        rightProp.w,
                        UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayParams));
                    clip(-clipDist);
                }
                return 0;
            }
            ENDHLSL
        }

        // =========================================================================
        // PASS 5 & 6: DepthOnly & DepthNormals (solid lower shell only, keeping
        // SSAO crisp on the interior without darkening through the ghost roof)
        // =========================================================================
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float, _CutawayAmount)
                UNITY_DEFINE_INSTANCED_PROP(float4, _CutawayCenterWS)
                UNITY_DEFINE_INSTANCED_PROP(float4, _CutawayForwardWS)
                UNITY_DEFINE_INSTANCED_PROP(float4, _CutawayRightWS)
                UNITY_DEFINE_INSTANCED_PROP(float4, _CutawayParams)
                UNITY_DEFINE_INSTANCED_PROP(float, _InteriorFloorY)
                UNITY_DEFINE_INSTANCED_PROP(float, _InteriorMidCapCutY)
                UNITY_DEFINE_INSTANCED_PROP(float4, _DoorCutoutPos)
                UNITY_DEFINE_INSTANCED_PROP(float4, _DoorCutoutSize)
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
                float3 positionWS : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings DepthOnlyVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionWS = TTSeatBaseCutaway(TransformObjectToWorld(input.positionOS.xyz), input.uv);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half4 DepthOnlyFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 cutCenter = UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayCenterWS).xyz;
                float3 cutBack = UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayForwardWS).xyz;
                float4 rightProp = UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayRightWS);
                if (IsInsideDoorwayPortal(
                    input.positionWS,
                    cutCenter,
                    cutBack,
                    rightProp.xyz,
                    UNITY_ACCESS_INSTANCED_PROP(Props, _DoorCutoutPos),
                    UNITY_ACCESS_INSTANCED_PROP(Props, _DoorCutoutSize)))
                {
                    discard;
                }
                float clipDist = EvaluateCutawaySignedDist(
                    input.positionWS,
                    UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayAmount),
                    cutCenter,
                    cutBack,
                    rightProp.w,
                    UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayParams));
                clip(-clipDist);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float, _CutawayAmount)
                UNITY_DEFINE_INSTANCED_PROP(float4, _CutawayCenterWS)
                UNITY_DEFINE_INSTANCED_PROP(float4, _CutawayForwardWS)
                UNITY_DEFINE_INSTANCED_PROP(float4, _CutawayRightWS)
                UNITY_DEFINE_INSTANCED_PROP(float4, _CutawayParams)
                UNITY_DEFINE_INSTANCED_PROP(float, _InteriorFloorY)
                UNITY_DEFINE_INSTANCED_PROP(float, _InteriorMidCapCutY)
                UNITY_DEFINE_INSTANCED_PROP(float4, _DoorCutoutPos)
                UNITY_DEFINE_INSTANCED_PROP(float4, _DoorCutoutSize)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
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

            Varyings DepthNormalsVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                output.positionWS = TTSeatBaseCutaway(TransformObjectToWorld(input.positionOS.xyz), input.uv);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = NormalizeNormalPerVertex(GetVertexNormalInputs(input.normalOS).normalWS);
                return output;
            }

            half4 DepthNormalsFragment(Varyings input, FRONT_FACE_TYPE frontFace : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 cutCenter = UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayCenterWS).xyz;
                float3 cutBack = UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayForwardWS).xyz;
                float4 rightProp = UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayRightWS);
                if (IsInsideDoorwayPortal(
                    input.positionWS,
                    cutCenter,
                    cutBack,
                    rightProp.xyz,
                    UNITY_ACCESS_INSTANCED_PROP(Props, _DoorCutoutPos),
                    UNITY_ACCESS_INSTANCED_PROP(Props, _DoorCutoutSize)))
                {
                    discard;
                }
                float clipDist = EvaluateCutawaySignedDist(
                    input.positionWS,
                    UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayAmount),
                    cutCenter,
                    cutBack,
                    rightProp.w,
                    UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayParams));
                clip(-clipDist);

                float faceSign = IS_FRONT_VFACE(frontFace, 1.0, -1.0);
                float3 normalWS = normalize(input.normalWS) * faceSign;
                float midCapCutY = UNITY_ACCESS_INSTANCED_PROP(Props, _InteriorMidCapCutY);
                if (midCapCutY > -1.0 && abs(input.positionWS.y - midCapCutY) < 0.025 && abs(normalWS.y) > 0.96)
                {
                    float3 relCap = input.positionWS - cutCenter;
                    float4 cutParams = UNITY_ACCESS_INSTANCED_PROP(Props, _CutawayParams);
                    float capLx = abs(dot(relCap, rightProp.xyz));
                    float capLz = abs(dot(relCap, cutBack));
                    if (capLx < cutParams.x && capLz < cutParams.z)
                    {
                        discard;
                    }
                }
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 octNormalWS = PackNormalOctQuadEncode(normalWS);
                    float2 remappedOctNormalWS = saturate(octNormalWS * 0.5 + 0.5);
                    half3 packedNormalWS = PackFloat2To888(remappedOctNormalWS);
                    return half4(packedNormalWS, 0.0);
                #else
                    return half4(normalWS, 0.0);
                #endif
            }
            ENDHLSL
        }
    }
    FallBack "TuanTuanTown/SoftToonLit"
}
