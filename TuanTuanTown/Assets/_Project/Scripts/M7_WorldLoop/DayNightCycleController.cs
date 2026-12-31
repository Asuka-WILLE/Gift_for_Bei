using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace TuanTuanTown.WorldLoop
{
    /// <summary>
    /// Light Day/Night cycle controller (GDD 5.1):
    /// Smoothly blends sun direction/color, ambient trilight, fog, camera backdrop, global shader
    /// day/night tint &amp; window/streetlamp glow scale, and warm runtime streetlamp PointLights.
    /// Zero mutation of shared Pack1/Pack2 material assets; resets shader globals cleanly on disable.
    /// </summary>
    [DisallowMultipleComponent]
    public class DayNightCycleController : MonoBehaviour
    {
        private static readonly int WorldLoopActiveId = Shader.PropertyToID("_TTT_WorldLoopActive");
        private static readonly int NightGlowFactorId = Shader.PropertyToID("_TTT_NightGlowFactor");
        private static readonly int DayNightTintId = Shader.PropertyToID("_TTT_DayNightTint");
        private static readonly int SkySunDirId = Shader.PropertyToID("_TTT_SkySunDir");
        private static readonly int SkyMoonDirId = Shader.PropertyToID("_TTT_SkyMoonDir");
        private static readonly int SkyNightWeightId = Shader.PropertyToID("_TTT_SkyNightWeight");
        private static readonly int SkyDuskWeightId = Shader.PropertyToID("_TTT_SkyDuskWeight");
        private static readonly int SkyCloudCoverId = Shader.PropertyToID("_TTT_SkyCloudCover");
        private static readonly int SkyWindSpeedId = Shader.PropertyToID("_TTT_SkyWindSpeed");

        [SerializeField] private WorldLoopConfigSO config;
        [SerializeField] private Light sunLight;
        [SerializeField] private Camera mainCamera;

        private readonly List<Light> _lampLights = new List<Light>();
        private float _normalizedTime = 0.22f;
        private int _dayIndex = 1;
        private int _lastDayIndex = 1;
        private bool _lastIsNight;
        private string _lastPhaseName = "晴朗白天";
        private float _lampRescanTimer;
        private Vector3 _atmosphere;
        private float _cloudTime;
        private bool _rainbowBoostActive;
        private bool _initialized;

        // Baseline lighting snapshot restored cleanly on OnDisable / OnDestroy (P1-04)
        private bool _hasBaselineSnapshot;
        private AmbientMode _baseAmbientMode;
        private Color _baseAmbientSky;
        private Color _baseAmbientEq;
        private Color _baseAmbientGround;
        private bool _baseFog;
        private Color _baseFogColor;
        private float _baseFogStart;
        private float _baseFogEnd;
        private Material _baseSkybox;
        private Color _baseCamBg;
        private Color _baseSunColor;
        private float _baseSunIntensity;
        private float _baseSunShadowStrength;
        private Quaternion _baseSunRotation;

        public int DayIndex => _dayIndex;
        public float NormalizedTime => _normalizedTime;
        public bool IsNight => EvaluateIsNight(_normalizedTime);
        public bool CanSkipNight => _normalizedTime >= (config != null ? config.duskStartTime : 0.62f) ||
                                    _normalizedTime < (config != null ? config.dawnEndTime : 0.08f);
        public string PhaseName => EvaluatePhaseName(_normalizedTime);
        public string ShortPhaseName
        {
            get
            {
                float dusk = config != null ? config.duskStartTime : 0.62f;
                float night = config != null ? config.nightStartTime : 0.74f;
                float dawn = config != null ? config.dawnEndTime : 0.08f;
                if (_normalizedTime >= night || _normalizedTime < dawn * 0.5f) return "夜晚";
                if (_normalizedTime >= dusk) return "黄昏";
                if (_normalizedTime < dawn * 1.6f) return "清晨";
                return "白天";
            }
        }
        public float CurrentNightGlowFactor { get; private set; }
        public int RegisteredLampLightCount => _lampLights.Count;
        public int ActiveLampLightCount
        {
            get
            {
                int lit = 0;
                for (int i = 0; i < _lampLights.Count; i++)
                {
                    if (_lampLights[i] != null && _lampLights[i].enabled && _lampLights[i].intensity > 0.04f) lit++;
                }
                return lit;
            }
        }
        public Color CurrentDayNightTint { get; private set; } = Color.white;

        public string FormattedClockText
        {
            get
            {
                // Map normalized 0.00 -> 06:00 AM, wrapping 24h smoothly.
                float hours24 = Mathf.Repeat(_normalizedTime * 24f + 6f, 24f);
                int hh = Mathf.FloorToInt(hours24);
                int mm = Mathf.FloorToInt((hours24 - hh) * 60f);
                return $"第 {_dayIndex} 天  {hh:00}:{mm:00} · {PhaseName}";
            }
        }

        public string ShortClockText
        {
            get
            {
                float hours24 = Mathf.Repeat(_normalizedTime * 24f + 6f, 24f);
                int hh = Mathf.FloorToInt(hours24);
                int mm = Mathf.FloorToInt((hours24 - hh) * 60f);
                return $"第{_dayIndex}天 {hh:00}:{mm:00}";
            }
        }

        public void Initialize(WorldLoopConfigSO loopConfig, Light directionalSun = null, Camera cam = null)
        {
            if (loopConfig != null) config = loopConfig;
            if (directionalSun != null) sunLight = directionalSun;
            if (cam != null) mainCamera = cam;

            AutoBindSceneLighting();
            CaptureBaselineLightingOnce();
            if (!_initialized)
            {
                _initialized = true;
                _normalizedTime = config != null ? Mathf.Repeat(config.initialNormalizedTime, 1f) : 0.22f;
                _dayIndex = 1;
                _lastDayIndex = 1;
                _lastIsNight = IsNight;
                _lastPhaseName = PhaseName;
            }

            RefreshStreetLampLights(force: true);
            ApplyLightingImmediate();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<DecorChangedEvent>(OnDecorChanged);
            if (_initialized) ApplyLightingImmediate();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<DecorChangedEvent>(OnDecorChanged);
            DisableAndRestoreSceneLighting();
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<DecorChangedEvent>(OnDecorChanged);
            DisableAndRestoreSceneLighting();
            CleanupLampLights();
        }

        public void DisableAndRestoreSceneLighting()
        {
            ResetShaderGlobals();
            for (int i = 0; i < _lampLights.Count; i++)
            {
                if (_lampLights[i] != null)
                {
                    _lampLights[i].intensity = 0f;
                    _lampLights[i].enabled = false;
                }
            }
            if (_hasBaselineSnapshot)
            {
                RenderSettings.ambientMode = _baseAmbientMode;
                RenderSettings.ambientSkyColor = _baseAmbientSky;
                RenderSettings.ambientEquatorColor = _baseAmbientEq;
                RenderSettings.ambientGroundColor = _baseAmbientGround;
                RenderSettings.fog = _baseFog;
                RenderSettings.fogColor = _baseFogColor;
                RenderSettings.fogStartDistance = _baseFogStart;
                RenderSettings.fogEndDistance = _baseFogEnd;
                RenderSettings.skybox = _baseSkybox;
                if (mainCamera != null) mainCamera.backgroundColor = _baseCamBg;
                if (sunLight != null)
                {
                    sunLight.color = _baseSunColor;
                    sunLight.intensity = _baseSunIntensity;
                    sunLight.shadowStrength = _baseSunShadowStrength;
                    sunLight.transform.rotation = _baseSunRotation;
                }
            }
        }

        private void CaptureBaselineLightingOnce()
        {
            if (_hasBaselineSnapshot) return;
            _hasBaselineSnapshot = true;
            _baseAmbientMode = RenderSettings.ambientMode;
            _baseAmbientSky = RenderSettings.ambientSkyColor;
            _baseAmbientEq = RenderSettings.ambientEquatorColor;
            _baseAmbientGround = RenderSettings.ambientGroundColor;
            _baseFog = RenderSettings.fog;
            _baseFogColor = RenderSettings.fogColor;
            _baseFogStart = RenderSettings.fogStartDistance;
            _baseFogEnd = RenderSettings.fogEndDistance;
            _baseSkybox = RenderSettings.skybox;
            if (mainCamera != null) _baseCamBg = mainCamera.backgroundColor;
            if (sunLight != null)
            {
                _baseSunColor = sunLight.color;
                _baseSunIntensity = sunLight.intensity;
                _baseSunShadowStrength = sunLight.shadowStrength;
                _baseSunRotation = sunLight.transform.rotation;
            }
        }

        public static void ResetShaderGlobals()
        {
            Shader.SetGlobalFloat(WorldLoopActiveId, 0f);
            Shader.SetGlobalFloat(NightGlowFactorId, 1f);
            Shader.SetGlobalColor(DayNightTintId, Color.white);
            Vector3 defSun = new Vector3(0.45f, 0.62f, 0.64f).normalized;
            Vector3 defMoon = new Vector3(-0.28f, 0.36f, 0.89f).normalized;
            Shader.SetGlobalVector(SkySunDirId, new Vector4(defSun.x, defSun.y, defSun.z, 0f));
            Shader.SetGlobalVector(SkyMoonDirId, new Vector4(defMoon.x, defMoon.y, defMoon.z, 0f));
            Shader.SetGlobalFloat(SkyNightWeightId, 0f);
            Shader.SetGlobalFloat(SkyDuskWeightId, 0f);
            Shader.SetGlobalFloat(SkyCloudCoverId, 0.28f);
            Shader.SetGlobalFloat(SkyWindSpeedId, 1f);
        }

        public void SetWeatherVisualContext(Vector3 weather, bool rainbowBoost)
        {
            _atmosphere = weather;
            _rainbowBoostActive = rainbowBoost;
            ApplyLightingImmediate();
        }

        public void StepSimulation(float simDt)
        {
            if (!_initialized) Initialize(config);
            if (simDt <= 0f) return;

            _cloudTime += simDt * (1 + 1.6f * _atmosphere.z);
            float daySec = config != null ? Mathf.Max(30f, config.dayDurationSeconds) : 360f;
            float next = _normalizedTime + (simDt / daySec);
            if (next >= 1f)
            {
                int wrappedDays = Mathf.FloorToInt(next);
                _dayIndex += Mathf.Max(1, wrappedDays);
                next = Mathf.Repeat(next, 1f);
            }

            _normalizedTime = next;
            _lampRescanTimer -= simDt;
            if (_lampRescanTimer <= 0f)
            {
                _lampRescanTimer = 5f;
                RefreshStreetLampLights(force: false);
            }

            ApplyLightingImmediate();
            PublishPhaseChangeIfNeeded();
        }

        public void SetTimeOfDay(float normalizedTime, int? dayIndex = null, bool publishEvent = true)
        {
            if (!_initialized) Initialize(config);
            _normalizedTime = Mathf.Repeat(normalizedTime, 1f);
            if (dayIndex.HasValue) _dayIndex = Mathf.Max(1, dayIndex.Value);
            RefreshStreetLampLights(force: false);
            ApplyLightingImmediate();
            if (publishEvent)
            {
                _lastDayIndex = _dayIndex;
                _lastIsNight = IsNight;
                _lastPhaseName = PhaseName;
                EventBus.Publish(new DayNightChangedEvent(_dayIndex, _normalizedTime, _lastIsNight, _lastPhaseName));
            }
        }

        public bool SkipNight(out string message)
        {
            if (!_initialized) Initialize(config);
            float target = config != null ? Mathf.Clamp01(config.skipNightTargetTime) : 0.14f;
            if (!CanSkipNight)
            {
                message = "现在还是白天，黄昏或夜晚才可以跳过黑夜哦~";
                return false;
            }

            if (_normalizedTime >= (config != null ? config.duskStartTime : 0.62f))
            {
                _dayIndex++;
            }
            _normalizedTime = target;
            ApplyLightingImmediate();
            _lastDayIndex = _dayIndex;
            _lastIsNight = IsNight;
            _lastPhaseName = PhaseName;
            EventBus.Publish(new DayNightChangedEvent(_dayIndex, _normalizedTime, _lastIsNight, _lastPhaseName));
            message = $"天亮啦！欢迎来到第 {_dayIndex} 天清晨~";
            EventBus.Publish(new EconomyActionFeedbackEvent(message, false, Vector3.zero, false));
            return true;
        }

        public void RefreshStreetLampLights(bool force)
        {
            int maxLights = Mathf.Clamp(config != null ? Mathf.Max(config.maxDynamicLampLights, 12) : 16, 0, 16);
            if (!force && _lampLights.Count > 0)
            {
                // Prune any destroyed lamp lights
                for (int i = _lampLights.Count - 1; i >= 0; i--)
                {
                    if (_lampLights[i] == null) _lampLights.RemoveAt(i);
                }
                if (_lampLights.Count >= maxLights) return;
            }

            var allTransforms = FindObjectsOfType<Transform>();
            var existingOwners = new HashSet<Transform>();
            for (int i = 0; i < _lampLights.Count; i++)
            {
                if (_lampLights[i] != null && _lampLights[i].transform.parent != null)
                {
                    existingOwners.Add(_lampLights[i].transform.parent);
                }
            }

            var candidates = new List<Transform>(32);
            for (int i = 0; i < allTransforms.Length; i++)
            {
                Transform tr = allTransforms[i];
                if (tr == null || !tr.gameObject.activeInHierarchy) continue;
                string n = tr.name;
                if (!n.StartsWith("E_Lamp_", System.StringComparison.Ordinal)) continue;
                if (existingOwners.Contains(tr)) continue;
                if (tr.parent != null && tr.parent.name.StartsWith("E_Lamp_", System.StringComparison.Ordinal)) continue;
                candidates.Add(tr);
            }

            Vector3 refPos = mainCamera != null ? mainCamera.transform.position : Vector3.zero;
            candidates.Sort((a, b) => (a.position - refPos).sqrMagnitude.CompareTo((b.position - refPos).sqrMagnitude));

            for (int i = 0; i < candidates.Count && _lampLights.Count < maxLights; i++)
            {
                Transform tr = candidates[i];
                var lightGo = new GameObject("_S8_LampPointLight");
                lightGo.transform.SetParent(tr, false);
                lightGo.transform.localPosition = new Vector3(0f, 2.35f, 0f);

                var pt = lightGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = new Color(1.0f, 0.78f, 0.44f, 1f);
                pt.range = config != null ? config.streetLampLightRange : 8.5f;
                pt.intensity = 0f;
                pt.shadows = LightShadows.None;
                pt.renderMode = LightRenderMode.Auto;
                _lampLights.Add(pt);
                existingOwners.Add(tr);
            }
        }

        private void OnDecorChanged(DecorChangedEvent evt)
        {
            if (evt.DecorId != null && evt.DecorId.StartsWith("E_Lamp_", System.StringComparison.Ordinal))
            {
                RefreshStreetLampLights(force: true);
                ApplyLightingImmediate();
            }
        }

        private void AutoBindSceneLighting()
        {
            if (sunLight == null)
            {
                var lights = FindObjectsOfType<Light>();
                for (int i = 0; i < lights.Length; i++)
                {
                    if (lights[i] != null && lights[i].type == LightType.Directional)
                    {
                        sunLight = lights[i];
                        break;
                    }
                }
            }

            if (mainCamera == null)
            {
                mainCamera = Camera.main;
                if (mainCamera == null) mainCamera = FindObjectOfType<Camera>();
            }
        }

        private void PublishPhaseChangeIfNeeded()
        {
            bool night = IsNight;
            string phase = PhaseName;
            if (_dayIndex != _lastDayIndex || night != _lastIsNight || phase != _lastPhaseName)
            {
                _lastDayIndex = _dayIndex;
                _lastIsNight = night;
                _lastPhaseName = phase;
                EventBus.Publish(new DayNightChangedEvent(_dayIndex, _normalizedTime, night, phase));
            }
        }

        private bool EvaluateIsNight(float t)
        {
            float nightStart = config != null ? config.nightStartTime : 0.74f;
            float dawnEnd = config != null ? config.dawnEndTime : 0.08f;
            return t >= nightStart || t < dawnEnd * 0.6f;
        }

        private string EvaluatePhaseName(float t)
        {
            float dusk = config != null ? config.duskStartTime : 0.62f;
            float night = config != null ? config.nightStartTime : 0.74f;
            float dawn = config != null ? config.dawnEndTime : 0.08f;
            if (t >= night || t < dawn * 0.5f) return "温馨夜晚";
            if (t >= dusk) return "温柔黄昏";
            if (t < dawn * 1.6f) return "元气清晨";
            return "晴朗白天";
        }

        /// <summary>Computes smooth [0..1] night weight (0 = bright daytime, 1 = full cozy night).</summary>
        private float EvaluateNightWeight(float t)
        {
            float dusk = config != null ? config.duskStartTime : 0.62f;
            float night = config != null ? config.nightStartTime : 0.74f;
            float dawn = config != null ? config.dawnEndTime : 0.08f;

            if (t >= dusk && t <= night)
            {
                return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(dusk, night, t));
            }
            if (t > night || t < 0.01f)
            {
                return 1f;
            }
            if (t < dawn)
            {
                return Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.01f, dawn, t));
            }
            return 0f;
        }

        /// <summary>Computes smooth [0..1] golden-dusk/sunrise warmth weight.</summary>
        private float EvaluateDuskWeight(float t)
        {
            float dusk = config != null ? config.duskStartTime : 0.62f;
            float night = config != null ? config.nightStartTime : 0.74f;
            float dawn = config != null ? config.dawnEndTime : 0.08f;

            if (t >= dusk - 0.05f && t <= night + 0.03f)
            {
                float mid = (dusk + night) * 0.5f;
                float half = Mathf.Max(0.02f, (night - dusk) * 0.5f + 0.04f);
                return Mathf.Clamp01(1f - Mathf.Abs(t - mid) / half);
            }
            if (t >= 0.01f && t <= dawn + 0.04f)
            {
                float mid = dawn * 0.65f;
                return Mathf.Clamp01(1f - Mathf.Abs(t - mid) / 0.06f) * 0.75f;
            }
            return 0f;
        }

        public void ApplyLightingImmediate()
        {
            float nightWeight = EvaluateNightWeight(_normalizedTime);
            float duskWeight = EvaluateDuskWeight(_normalizedTime);

            // Keyframe palettes (sunny crystal-clear day, warm golden dusk, clear starry night)
            Color daySun = new Color(1.00f, 0.96f, 0.89f, 1f);
            Color duskSun = new Color(1.00f, 0.68f, 0.38f, 1f);
            Color nightMoon = new Color(0.50f, 0.65f, 0.98f, 1f);

            Color sunCol = Color.Lerp(daySun, nightMoon, nightWeight);
            sunCol = Color.Lerp(sunCol, duskSun, duskWeight * 0.85f);

            float sunIntensity = Mathf.Lerp(1.54f, 0.68f, nightWeight);
            sunIntensity = Mathf.Lerp(sunIntensity, 1.08f, duskWeight * 0.5f);

            Color daySky = new Color(0.557f, 0.792f, 1.00f, 1f);
            Color duskSky = new Color(0.92f, 0.72f, 0.64f, 1f);
            Color nightSky = new Color(0.118f, 0.173f, 0.314f, 1f);

            Color dayEq = new Color(1.00f, 0.965f, 0.902f, 1f);
            Color duskEq = new Color(0.98f, 0.78f, 0.60f, 1f);
            Color nightEq = new Color(0.149f, 0.204f, 0.329f, 1f);

            Color dayGround = new Color(0.345f, 0.478f, 0.275f, 1f);
            Color nightGround = new Color(0.075f, 0.102f, 0.173f, 1f);

            Color dayFog = new Color(0.659f, 0.871f, 1.00f, 1f);
            Color duskFog = new Color(0.96f, 0.78f, 0.64f, 1f);
            Color nightFog = new Color(0.047f, 0.090f, 0.196f, 1f);

            Color ambSky = Color.Lerp(Color.Lerp(daySky, nightSky, nightWeight), duskSky, duskWeight * 0.75f);
            Color ambEq = Color.Lerp(Color.Lerp(dayEq, nightEq, nightWeight), duskEq, duskWeight * 0.75f);
            Color ambGround = Color.Lerp(dayGround, nightGround, nightWeight);
            Color fogCol = Color.Lerp(Color.Lerp(dayFog, nightFog, nightWeight), duskFog, duskWeight * 0.72f);

            Color dayTint = new Color(1.13f, 1.095f, 1.045f, 1f);
            Color duskTint = new Color(1.16f, 0.91f, 0.75f, 1f);
            Color nightTint = new Color(0.47f, 0.56f, 0.84f, 1f);
            Color worldTint = Color.Lerp(Color.Lerp(dayTint, nightTint, nightWeight), duskTint, duskWeight * 0.7f);

            bool hasSky = RenderSettings.skybox != null;
            float fogStart = Mathf.Lerp(hasSky ? 88f : 115f, hasSky ? 78f : 120f, nightWeight);
            float fogEnd = Mathf.Lerp(hasSky ? 855f : 320f, hasSky ? 700f : 340f, nightWeight);
            fogStart = Mathf.Lerp(fogStart, hasSky ? 70f : 95f, duskWeight * 0.6f);
            fogEnd = Mathf.Lerp(fogEnd, hasSky ? 740f : 290f, duskWeight * 0.6f);
            float cloudCover = 0.28f;
            float skyWindSpeed = 1.0f;

            // Follow precipitation, including the short overlap when weather changes.
            float rain = _atmosphere.x, snow = _atmosphere.y, wind = _atmosphere.z;
            fogCol = Color.Lerp(fogCol, new Color(.68f,.84f,.96f), .30f * rain);
            fogCol = Color.Lerp(fogCol, new Color(.77f,.85f,.97f), .35f * snow);
            fogCol = Color.Lerp(fogCol, new Color(.76f,.92f,.99f), .16f * wind);
            worldTint *= Color.Lerp(Color.white, new Color(.95f,.98f,1.02f), rain);
            worldTint *= Color.Lerp(Color.white, new Color(.92f,.96f,1.02f), snow);
            sunIntensity *= 1 - .08f * rain - .16f * snow;
            cloudCover = Mathf.Clamp01(cloudCover + .34f * rain + .54f * snow + .14f * wind);
            skyWindSpeed += 1.6f * wind;
            fogStart = Mathf.Lerp(Mathf.Lerp(fogStart, hasSky ? 62 : 80, rain), hasSky ? 38 : 56, snow);
            fogEnd = Mathf.Lerp(Mathf.Lerp(fogEnd, hasSky ? 585 : 220, rain), hasSky ? 360 : 155, snow);

            if (_rainbowBoostActive)
            {
                worldTint = Color.Lerp(worldTint, new Color(1.04f, 1.03f, 0.99f, 1f), 0.28f);
                sunIntensity *= 1.06f;
            }

            var seasonSvc = TownSeasonServiceRegistry.Current;
            if (TownSeasonServiceRegistry.IsAlive(seasonSvc))
            {
                Color sTint = seasonSvc.LightingTintOffset;
                worldTint *= new Color(sTint.r, sTint.g, sTint.b, 1f);
                if (seasonSvc.CurrentSeason == TownSeason.Winter)
                {
                    fogCol = Color.Lerp(fogCol, new Color(0.84f, 0.92f, 0.99f, 1f), 0.22f);
                }
                else if (seasonSvc.CurrentSeason == TownSeason.Autumn)
                {
                    fogCol = Color.Lerp(fogCol, new Color(0.97f, 0.86f, 0.72f, 1f), 0.16f);
                }
                else if (seasonSvc.CurrentSeason == TownSeason.Spring && seasonSvc.ActiveFestival == TownFestivalType.CherryBlossomPicnic)
                {
                    fogCol = Color.Lerp(fogCol, new Color(0.99f, 0.89f, 0.93f, 1f), 0.14f);
                }
            }

            if (sunLight != null)
            {
                sunLight.color = sunCol;
                sunLight.intensity = sunIntensity;
                sunLight.shadowStrength = Mathf.Lerp(0.74f, 0.44f, nightWeight);

                // Smooth continuous arc without wrap discontinuity
                float pitch = Mathf.Lerp(48f, 34f, nightWeight) - duskWeight * 16f;
                float yaw = -12f + Mathf.Sin((_normalizedTime - 0.25f) * Mathf.PI * 2f) * 67f;
                sunLight.transform.rotation = Quaternion.Euler(Mathf.Clamp(pitch, 20f, 65f), yaw, 0f);
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambSky;
            RenderSettings.ambientEquatorColor = ambEq;
            RenderSettings.ambientGroundColor = ambGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fogCol;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;

            if (mainCamera != null)
            {
                mainCamera.backgroundColor = fogCol;
            }

            // Global shader uniforms for shared Pack1/Pack2 materials, terrain & CozySkyDome
            float dayGlow = config != null ? config.dayNightGlowStrength : 0.08f;
            float nightGlow = config != null ? Mathf.Max(2.45f, config.nightGlowStrength) : 2.45f;
            float glowStrength = Mathf.Lerp(dayGlow, nightGlow, Mathf.Clamp01(nightWeight * 1.15f + duskWeight * 0.45f));
            CurrentNightGlowFactor = glowStrength;
            CurrentDayNightTint = worldTint;

            Vector3 sunDir = sunLight != null ? -sunLight.transform.forward.normalized : new Vector3(0.45f, 0.62f, 0.64f).normalized;
            float moonAz = -10f + (_normalizedTime - 0.85f) * 28f;
            Vector3 moonDir = (Quaternion.Euler(-14.5f, moonAz, 0f) * Vector3.forward).normalized;

            Shader.SetGlobalFloat(WorldLoopActiveId, 1f);
            Shader.SetGlobalFloat(NightGlowFactorId, glowStrength);
            Shader.SetGlobalColor(DayNightTintId, worldTint);
            Shader.SetGlobalVector(SkySunDirId, new Vector4(sunDir.x, sunDir.y, sunDir.z, 0f));
            Shader.SetGlobalVector(SkyMoonDirId, new Vector4(moonDir.x, moonDir.y, moonDir.z, 0f));
            Shader.SetGlobalFloat(SkyNightWeightId, nightWeight);
            Shader.SetGlobalFloat(SkyDuskWeightId, duskWeight);
            Shader.SetGlobalFloat(SkyCloudCoverId, cloudCover);
            Shader.SetGlobalFloat(SkyWindSpeedId, skyWindSpeed);
            Shader.SetGlobalFloat("_TTT_CloudTime", _cloudTime);

            // Streetlamp warm PointLights fade smoothly in at dusk/night
            float lampTargetIntensity = Mathf.Max(3.4f, config != null ? config.streetLampLightIntensity : 3.4f) *
                                        Mathf.Clamp01(nightWeight * 1.05f + duskWeight * 0.35f);
            for (int i = _lampLights.Count - 1; i >= 0; i--)
            {
                var pt = _lampLights[i];
                if (pt == null)
                {
                    _lampLights.RemoveAt(i);
                    continue;
                }
                pt.intensity = lampTargetIntensity;
                pt.enabled = lampTargetIntensity > 0.04f;
            }
        }

        private void CleanupLampLights()
        {
            for (int i = 0; i < _lampLights.Count; i++)
            {
                if (_lampLights[i] != null)
                {
                    if (Application.isPlaying) Destroy(_lampLights[i].gameObject);
                    else DestroyImmediate(_lampLights[i].gameObject);
                }
            }
            _lampLights.Clear();
        }
    }
}
