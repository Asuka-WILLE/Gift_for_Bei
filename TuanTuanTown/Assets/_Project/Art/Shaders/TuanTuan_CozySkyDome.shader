Shader "TuanTuanTown/CozySkyDome"
{
    Properties
    {
        _SunColor ("Sun Core Color", Color) = (1.0, 0.96, 0.82, 1)
        _MoonColor ("Moon Disc Color", Color) = (0.95, 0.97, 1.0, 1)
        _StarIntensity ("Star Brightness", Range(0.0, 2.5)) = 1.35
        _MilkyWayIntensity ("Milky Way Brightness", Range(0.0, 2.5)) = 1.25
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        ZWrite Off
        ZTest LEqual

        Pass
        {
            Name "CozySky"
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            half4 _SunColor;
            half4 _MoonColor;
            half _StarIntensity;
            half _MilkyWayIntensity;

            half _TTT_WorldLoopActive;
            float4 _TTT_SkySunDir;
            float4 _TTT_SkyMoonDir;
            float _TTT_SkyNightWeight;
            float _TTT_SkyDuskWeight;
            float _TTT_SkyCloudCover;
            float _TTT_SkyWindSpeed;

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 rayDir     : TEXCOORD0;
            };

            float SkyHash21(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float SkyHash31(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float3 SkyHash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            float SkyNoise2(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = SkyHash21(i);
                float b = SkyHash21(i + float2(1.0, 0.0));
                float c = SkyHash21(i + float2(0.0, 1.0));
                float d = SkyHash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float SkyFbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                float2x2 rot = float2x2(0.80, 0.60, -0.60, 0.80);
                for (int i = 0; i < 4; i++)
                {
                    v += a * SkyNoise2(p);
                    p = mul(rot, p) * 2.03 + float2(13.1, 7.7);
                    a *= 0.5;
                }
                return v;
            }

            // Spherical grid star layer returning intensity + star color tint
            half3 EvalStarLayer(float3 dir, float scale, float threshold, float sizeScale, float twinkleRate)
            {
                float3 p = dir * scale;
                float3 cell = floor(p);
                float3 f = frac(p) - 0.5;
                float3 rnd = SkyHash33(cell);
                if (rnd.x < threshold) return 0.0h;

                float3 offset = (rnd - 0.5) * 0.62;
                float d = length(f - offset);
                float core = 1.0 - smoothstep(0.012 * sizeScale, 0.068 * sizeScale, d);
                float halo = 1.0 - smoothstep(0.0, 0.24 * sizeScale, d);

                // Subtle 4-point cross sparkle for hero stars
                float2 local = abs((f - offset).xy + (f - offset).zy * 0.35);
                float crossSpike = exp(-min(local.x, local.y) * 32.0) * exp(-max(local.x, local.y) * 8.0);

                float phase = rnd.y * 6.28318 + _Time.y * (twinkleRate + rnd.z * 1.4);
                float twinkle = 0.72 + 0.28 * sin(phase);
                float brightness = (core * 1.35 + halo * 0.26 + crossSpike * 0.65 * step(0.965, rnd.x)) * twinkle;

                half3 warmStar = half3(1.0h, 0.90h, 0.72h);
                half3 coolStar = half3(0.76h, 0.88h, 1.00h);
                half3 whiteStar = half3(0.98h, 0.99h, 1.00h);
                half3 tint = rnd.z < 0.32 ? warmStar : (rnd.z < 0.66 ? coolStar : whiteStar);
                return tint * (half)brightness;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.rayDir = mul((float3x3)GetObjectToWorldMatrix(), input.positionOS.xyz);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.rayDir);
                float y = dir.y;
                float elev = saturate(y);

                float active = step(0.5h, _TTT_WorldLoopActive);
                float nightW = active > 0.5 ? saturate(_TTT_SkyNightWeight) : 0.0;
                float duskW = active > 0.5 ? saturate(_TTT_SkyDuskWeight) : 0.0;
                float cloudCover = active > 0.5 ? saturate(_TTT_SkyCloudCover) : 0.28;
                float windSpd = active > 0.5 ? max(0.5, _TTT_SkyWindSpeed) : 1.0;

                float3 sunDir = active > 0.5 && dot(_TTT_SkySunDir.xyz, _TTT_SkySunDir.xyz) > 0.01
                    ? normalize(_TTT_SkySunDir.xyz)
                    : normalize(float3(0.45, 0.62, 0.64));
                float3 moonDir = active > 0.5 && dot(_TTT_SkyMoonDir.xyz, _TTT_SkyMoonDir.xyz) > 0.01
                    ? normalize(_TTT_SkyMoonDir.xyz)
                    : normalize(float3(-0.28, 0.36, 0.89));

                // -----------------------------------------------------------------
                // 1. Sky Base Gradient (Linear space for rich URP ACES output)
                // -----------------------------------------------------------------
                half3 dayZenith  = half3(0.065h, 0.305h, 0.820h);
                half3 dayMid     = half3(0.115h, 0.473h, 0.96h);
                half3 dayHoriz   = half3(0.620h, 0.855h, 0.995h);

                half3 duskZenith = half3(0.105h, 0.165h, 0.510h);
                half3 duskMid    = half3(0.58h, 0.34h, 0.54h);
                half3 duskHoriz  = half3(1.000h, 0.720h, 0.390h);

                half3 nightZenith = half3(0.008h, 0.016h, 0.068h);
                half3 nightMid    = half3(0.018h, 0.038h, 0.125h);
                half3 nightHoriz  = half3(0.038h, 0.078h, 0.205h);

                half3 zenith = lerp(lerp(dayZenith, nightZenith, (half)nightW), duskZenith, (half)(duskW * 0.82));
                half3 midSky = lerp(lerp(dayMid, nightMid, (half)nightW), duskMid, (half)(duskW * 0.85));
                half3 horiz  = lerp(lerp(dayHoriz, nightHoriz, (half)nightW), duskHoriz, (half)(duskW * 0.85));

                float tMid = smoothstep(-0.025, 0.208, y);
                float tTop = smoothstep(0.12, 0.81, y);
                half3 sky = lerp(horiz, midSky, (half)tMid);
                sky = lerp(sky, zenith, (half)tTop);

                // Warm horizon glow around sun azimuth at day & dusk
                float sunHoriz = saturate(dot(normalize(float3(dir.x, 0.0, dir.z) + 1e-5), normalize(float3(sunDir.x, 0.0, sunDir.z) + 1e-5)));
                float horizBand = exp(-abs(y) * 6.0);
                sky += half3(0.28h, 0.16h, 0.06h) * (half)(pow(sunHoriz, 4.0) * horizBand * (0.25 + duskW * 0.85) * (1.0 - nightW));

                // -----------------------------------------------------------------
                // 2. Sunny Sun Disc & Mie Halo
                // -----------------------------------------------------------------
                float sunVis = (1.0 - smoothstep(0.55, 0.95, nightW)) * smoothstep(-0.12, 0.06, sunDir.y);
                if (sunVis > 0.001)
                {
                    float cosSun = dot(dir, sunDir);
                    float angSun = acos(clamp(cosSun, -1.0, 1.0));
                    float sunDisc = 1.0 - smoothstep(0.030, 0.046, angSun);
                    float sunGlow = exp(-angSun * 14.0) * 0.65 + exp(-angSun * 4.0) * 0.18;
                    half3 sCol = lerp(_SunColor.rgb, half3(1.0h, 0.64h, 0.32h), (half)(duskW * 0.7));
                    sky += sCol * (half)((sunDisc * 2.2 + sunGlow) * sunVis);
                }

                // -----------------------------------------------------------------
                // 3. Night Sky: Milky Way (银河) + Multi-Layer Twinkling Stars + Shooting Star
                // -----------------------------------------------------------------
                float starVis = smoothstep(0.48, 0.92, nightW) * smoothstep(0.0, 0.12, y);
                if (starVis > 0.001)
                {
                    // Tilted galactic basis arching gracefully beside the Moon across the northern sky
                    float3 gAxis = normalize(float3(-0.72, 0.66, -0.20));
                    float3 gRight = normalize(cross(float3(0.0, 1.0, 0.0), gAxis));
                    float3 gForward = cross(gAxis, gRight);

                    float galLat = dot(dir, gAxis);
                    float galLon = atan2(dot(dir, gForward), dot(dir, gRight));

                    // Isotropic nebula UV so Milky Way forms a silky dreamy veil without stretched spots
                    float2 galUV = float2(galLon * 3.8, galLat * 3.8);
                    float nebA = SkyFbm(galUV * 1.25 + float2(3.1, 7.4));
                    float nebB = SkyFbm(galUV * 2.45 - float2(5.7, 2.3));
                    float nebFine = SkyFbm(galUV * 4.80 + float2(nebA, nebB) * 1.2);

                    float bandDist = abs(galLat + (nebA - 0.5) * 0.13);
                    float bandCore = exp(-bandDist * bandDist * 30.0);
                    float bandWide = exp(-bandDist * bandDist * 8.5);
                    // Cosmic dust rift down the Milky Way centerline
                    float dustLane = smoothstep(0.015, 0.085, abs(galLat + (nebB - 0.5) * 0.065)) * 0.62 + 0.38;

                    half3 mwCool = half3(0.08h, 0.19h, 0.48h);
                    half3 mwWarm = half3(0.34h, 0.22h, 0.56h);
                    half3 mwCore = half3(0.54h, 0.68h, 0.96h);
                    half3 milky = lerp(mwCool, mwWarm, (half)smoothstep(0.35, 0.78, nebB));
                    milky = lerp(milky, mwCore, (half)(bandCore * nebFine * 0.68));

                    float mwDensity = (bandWide * (0.35 + 0.65 * nebA) + bandCore * (0.40 + 0.60 * nebFine)) * dustLane;
                    sky += milky * (half)(mwDensity * 0.28) * _MilkyWayIntensity * (half)starVis;

                    // Four scales of crisp pinpoint stars (dense pinpoint clusters concentrated along Milky Way)
                    half3 stars = 0.0h;
                    stars += EvalStarLayer(dir, 34.0, 0.945, 0.72, 1.3);
                    stars += EvalStarLayer(dir + float3(0.37, 0.19, 0.51), 70.0, 0.915, 0.62, 2.1) * 0.75h;
                    stars += EvalStarLayer(dir + float3(0.71, 0.43, 0.13), 125.0, 0.875, 0.52, 2.9) * 0.48h;
                    stars += EvalStarLayer(dir + float3(0.19, 0.63, 0.41), 190.0, 0.855, 0.44, 3.4) * (half)(0.35 + bandCore * 1.45);
                    sky += stars * _StarIntensity * (half)starVis;

                    // Occasional gentle shooting star in the upper night sky
                    float cycle = floor(_Time.y / 14.0);
                    float phaseT = frac(_Time.y / 14.0);
                    if (phaseT < 0.085)
                    {
                        float seed = SkyHash21(float2(cycle, 19.3));
                        float3 startDir = normalize(float3(lerp(-0.55, 0.55, seed), lerp(0.34, 0.62, frac(seed * 7.1)), 0.72));
                        float3 velDir = normalize(float3(lerp(-0.45, 0.45, frac(seed * 3.7)), -0.35, 0.05));
                        float prog = phaseT / 0.085;
                        float3 head = normalize(startDir + velDir * prog * 0.24);
                        float3 seg = dir - head;
                        float along = clamp(dot(seg, -velDir), 0.0, 0.085);
                        float perp = length(seg + velDir * along);
                        float streak = (1.0 - smoothstep(0.001, 0.007, perp)) * (1.0 - along / 0.085) * sin(prog * 3.14159);
                        sky += half3(1.0h, 0.97h, 0.88h) * (half)(streak * 2.2 * starVis);
                    }
                }

                // -----------------------------------------------------------------
                // 4. Stylized Painterly Cumulus Clouds (crisp sculpted puffs by day, barely perceptible veil at night)
                // -----------------------------------------------------------------
                float cloudMask = smoothstep(0.01, 0.14, y);
                if (cloudMask > 0.001)
                {
                    float2 skyUV = dir.xz / max(0.11, y + 0.13);
                    float2 drift = float2(_Time.y * 0.014 * windSpd, _Time.y * 0.006 * windSpd);
                    float cBase = SkyFbm(skyUV * 0.62 + drift);
                    float cDetail = SkyFbm(skyUV * 1.48 - drift * 0.5 + float2(cBase, cBase) * 0.42);
                    float cBillow = SkyFbm(skyUV * 2.90 + float2(cDetail, cBase) * 0.55);
                    float shape = cBase * 0.58 + cDetail * 0.28 + cBillow * 0.14;

                    float threshold = lerp(0.603, 0.43, cloudCover);
                    float density = smoothstep(threshold, threshold + 0.09, shape) * cloudMask;
                    float puffShade = smoothstep(threshold + 0.01, threshold + 0.14, cDetail * 0.65 + cBillow * 0.35);

                    half3 cloudDayLit   = half3(1.00h, 0.995h, 0.97h);
                    half3 cloudDayShade = half3(0.68h, 0.82h, 0.98h);
                    half3 cloudDuskLit  = half3(1.00h, 0.86h, 0.68h);
                    half3 cloudDuskShd  = half3(0.64h, 0.48h, 0.62h);
                    half3 cloudNight    = half3(0.035h, 0.065h, 0.145h);

                    half3 cLit   = lerp(lerp(cloudDayLit, cloudNight * 1.25h, (half)nightW), cloudDuskLit, (half)(duskW * 0.82));
                    half3 cShade = lerp(lerp(cloudDayShade, cloudNight, (half)nightW), cloudDuskShd, (half)(duskW * 0.82));
                    half3 cloudCol = lerp(cShade, cLit, (half)puffShade);

                    // Low banks of sunlit cumulus in the gaps between ridges.
                    // Wrap the angular cells at the seam, and drift with the weather.
                    float az = atan2(dir.z,dir.x) * (18. / 6.2831853) + _Time.y*.009*windSpd;
                    float cell = floor(az);
                    float seed = SkyHash21(float2(cell - 18.*floor(cell/18.),12.7));
                    float variant = frac(seed*19.38);
                    float2 q = float2(frac(az)-.5, (y-.105-variant*.14)*2.86);
                    float scale = lerp(.47,1.11,frac(seed*8.29));
                    q /= scale;
                    q.y *= lerp(.97,1.58,frac(seed*51.4));
                    q.x *= variant > .52 ? -1. : 1.;
                    float base = length(q*float2(.49,2.65))-.144;
                    float lobes = min(length(q-float2(-.13,.045))-.105, length(q-float2(.025,.048+.07*variant))-(.108+.044*variant));
                    lobes = min(lobes, length(q-float2(.172,.04))-(.073+.045*frac(seed*24.64)));
                    float puff = min(base,lobes) + .045*(cBillow-.5) + .022*(cDetail-.5);
                    float cotton = (1.-smoothstep(-.009,.005,puff))*smoothstep(.13,.34,seed);
                    float bright = smoothstep(-.03,.12,q.y+.14*puff+.042*cDetail);
                    cloudCol = lerp(cloudCol,lerp(cShade*.90,cLit,bright),cotton*.92);
                    density = max(density,cotton);
                    float cloudOpacity = density * lerp(0.94, 0.075, nightW);
                    sky = lerp(sky, cloudCol, (half)cloudOpacity);
                }

                // -----------------------------------------------------------------
                // 5. Crisp Glowing Moon with Visible Lunar Maria & Limb Illumination
                // -----------------------------------------------------------------
                float moonVis = smoothstep(0.18, 0.62, nightW) * smoothstep(-0.08, 0.05, moonDir.y);
                if (moonVis > 0.001)
                {
                    float cosMoon = dot(dir, moonDir);
                    float angMoon = acos(clamp(cosMoon, -1.0, 1.0));
                    float moonRadius = 0.048;
                    float disc = 1.0 - smoothstep(moonRadius * 0.93, moonRadius * 1.03, angMoon);

                    float3 mRight = normalize(cross(float3(0.0, 1.0, 0.0), moonDir));
                    float3 mUp = cross(moonDir, mRight);
                    float2 mUV = float2(dot(dir, mRight), dot(dir, mUp)) / moonRadius;
                    float maria = SkyFbm(mUV * 2.3 + float2(4.2, 1.7));
                    float limb = sqrt(saturate(1.0 - dot(mUV, mUV)));
                    half3 discCol = _MoonColor.rgb * (half)(lerp(0.76, 1.05, maria) * lerp(0.84, 1.06, limb * (0.65 + 0.35 * mUV.x)));

                    float aura = exp(-angMoon * 16.0) * 0.48 + exp(-angMoon * 4.5) * 0.15;
                    half3 auraCol = half3(0.56h, 0.74h, 1.00h) * (half)(aura * moonVis);

                    sky = lerp(sky, discCol * 1.08h, (half)(disc * moonVis));
                    sky += auraCol;
                }

                return half4(max(sky, 0.0h), 1.0h);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
