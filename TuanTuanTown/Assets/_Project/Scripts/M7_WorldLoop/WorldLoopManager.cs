using System;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.TuanziAI;
using UnityEngine;

namespace TuanTuanTown.WorldLoop
{
    /// <summary>
    /// Top-level S8 M7_WorldLoop orchestrator:
    /// Unifies DayNightCycleController, WeatherController, RandomEventController, and TechTreeController,
    /// exposes IWorldLoopModifiers through M0_Core.TownWorldLoopRegistry, and implements ISaveable
    /// with strict v2 validation and clean v1 (S7) backward compatibility.
    /// </summary>
    [DisallowMultipleComponent]
    public class WorldLoopManager : MonoBehaviour, IWorldLoopModifiers, ISaveable, ISaveableValidator
    {
        [Serializable]
        private sealed class WorldLoopSavePayload
        {
            public int dayIndex = 1;
            public float normalizedTime = 0.22f;
            public int currentWeather;
            public float wetness, snowCover;
            public float weatherTimeRemaining = 100f;
            public float windGustTimer = 4f;
            public int activeEvent;
            public float eventTimeRemaining;
            public float eventDurationTotal;
            public float nextAutoEventCooldown = 120f;
            public int nextEventCursor;
            public bool visitorActive;
            public Vector3 visitorPosition;
            public string visitorName;
            public int visitorHat;
            public int totalVisitorsRecruited;
            public string[] sleepyTargetIds = Array.Empty<string>();
            public int activeTech;
            public float researchRemaining;
            public int[] unlockedTechs = Array.Empty<int>();
            public bool autoScheduleEnabled = true;
            public bool autoDelivery, autoWake;
            public float wakeupCooldownRemaining;
            public float autoScheduleTimer = 0.5f;
        }

        [Header("Configuration & References")]
        [SerializeField] private WorldLoopConfigSO config;
        [SerializeField] private DayNightCycleController dayNight;
        [SerializeField] private WeatherController weather;
        [SerializeField] private RandomEventController randomEvents;
        [SerializeField] private TechTreeController techTree;
        [SerializeField] private TownSeasonController seasonController;
        [SerializeField] private bool autoStepInUpdate = true;

        private bool _initialized;
        private bool _registered;

        public WorldLoopConfigSO Config => config;
        public DayNightCycleController DayNight => dayNight;
        public WeatherController Weather => weather;
        public RandomEventController RandomEvents => randomEvents;
        public TechTreeController TechTree => techTree;
        public TownSeasonController Season => seasonController;
        public bool AutoStepInUpdate { get => autoStepInUpdate; set => autoStepInUpdate = value; }
        public float SimulationSpeedMultiplier { get; set; } = 1f;
        public string SaveKey => TownSaveServiceRegistry.WorldLoopKey;

        // IWorldLoopModifiers
        public int DayIndex => dayNight != null ? dayNight.DayIndex : 1;
        public float NormalizedTimeOfDay => dayNight != null ? dayNight.NormalizedTime : 0.22f;
        public bool IsNightTime => dayNight != null && dayNight.IsNight;
        public WorldWeatherType CurrentWeather => weather != null ? weather.CurrentWeather : WorldWeatherType.Sunny;
        public WorldEventType ActiveEvent => randomEvents != null ? randomEvents.ActiveEvent : WorldEventType.None;
        public float RoadSpeedBonusMultiplier => techTree != null ? techTree.RoadSpeedBonusMultiplier : 1f;
        public float SatietyDrainMultiplier => (randomEvents != null ? randomEvents.SatietyDrainMultiplier : 1f) *
            (IsTechUnlocked(TownTechId.Nutrition) ? .85f : 1f);
        public float WellFedWorkMultiplier => randomEvents != null ? randomEvents.WellFedWorkMultiplier : 1f;
        public bool LockMoodFull => randomEvents != null && randomEvents.LockMoodFull;

        public float GetBuildingProductionSpeedMultiplier(string buildingId)
        {
            float w = weather != null ? weather.GetWeatherProductionSpeedMultiplier(buildingId) : 1f;
            float e = randomEvents != null ? randomEvents.GetEventProductionSpeedMultiplier(buildingId) : 1f;
            float f = seasonController != null ? seasonController.GetFestivalSpeedMultiplier(buildingId) : 1f;
            return w * e * f * IndustryBonus(buildingId);
        }

        private float IndustryBonus(string id)
        {
            switch (id)
            {
                case "B_WheatFarm": return IsTechUnlocked(TownTechId.CropRotation) ? 1.15f : 1f;
                case "B_StrawberryOrchard": return IsTechUnlocked(TownTechId.Orchard) ? 1.2f : 1f;
                case "B_DairyRanch": return IsTechUnlocked(TownTechId.Pasture) ? 1.2f : 1f;
                case "B_LumberCamp": return IsTechUnlocked(TownTechId.Forestry) ? 1.15f : 1f;
                case "B_StoneQuarry": return IsTechUnlocked(TownTechId.Quarrying) ? 1.2f : 1f;
                default: return 1f;
            }
        }

        public float GetBuildingOutputQuantityMultiplier(string buildingId)
        {
            if (techTree == null || string.IsNullOrEmpty(buildingId)) return 1f;
            if (buildingId == "B_ConvenienceStore") return 1f;
            return techTree.OutputQuantityMultiplier;
        }

        public bool IsTechUnlocked(TownTechId techId) => techTree != null && techTree.IsUnlocked(techId);

        public void SetConfig(WorldLoopConfigSO newConfig)
        {
            config = newConfig;
        }

        public void EnsureInitialized(
            TownWorkforceCoordinator workforce = null,
            TownEconomyManager economy = null,
            TuanziAIController tuanziPrefab = null,
            Transform tuanziRoot = null,
            Light sunLight = null,
            Camera mainCamera = null)
        {
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<WorldLoopConfigSO>();
                config.hideFlags = HideFlags.DontSave;
                config.PopulateDefaults();
            }
            else if (config.techs == null || config.techs.Length == 0)
            {
                config.PopulateDefaults();
            }

            if (dayNight == null) dayNight = GetComponent<DayNightCycleController>() ?? gameObject.AddComponent<DayNightCycleController>();
            if (weather == null) weather = GetComponent<WeatherController>() ?? gameObject.AddComponent<WeatherController>();
            if (randomEvents == null) randomEvents = GetComponent<RandomEventController>() ?? gameObject.AddComponent<RandomEventController>();
            if (techTree == null) techTree = GetComponent<TechTreeController>() ?? gameObject.AddComponent<TechTreeController>();
            if (seasonController == null) seasonController = GetComponent<TownSeasonController>() ?? gameObject.AddComponent<TownSeasonController>();

            seasonController.Initialize();
            dayNight.Initialize(config, sunLight, mainCamera);
            weather.Initialize(config, workforce);
            randomEvents.Initialize(config, workforce, economy, tuanziPrefab, tuanziRoot);
            techTree.Initialize(config, economy, workforce);
            seasonController.SyncWithDay(dayNight.DayIndex, publish: false);

            RegisterServices();
            SyncLightingVisualContext();
            _initialized = true;
        }

        private void OnEnable()
        {
            if (_initialized || Application.isPlaying)
            {
                RegisterServices();
                if (_initialized) SyncLightingVisualContext();
            }
        }

        private void OnDisable()
        {
            UnregisterServices();
            // P1-04: Unified clean shutdown across lighting, weather umbrellas/particles, and active event props/orders
            if (dayNight != null) dayNight.DisableAndRestoreSceneLighting();
            else DayNightCycleController.ResetShaderGlobals();
            if (weather != null) weather.CleanupWeatherVisuals();
            if (randomEvents != null) randomEvents.CleanupForShutdown();
        }

        private void OnDestroy()
        {
            UnregisterServices();
            if (dayNight != null) dayNight.DisableAndRestoreSceneLighting();
            else DayNightCycleController.ResetShaderGlobals();
            if (weather != null) weather.CleanupWeatherVisuals();
            if (randomEvents != null) randomEvents.CleanupForShutdown();
        }

        private void Update()
        {
            if (!Application.isPlaying || !autoStepInUpdate || !_initialized) return;
            StepSimulation(Time.deltaTime);
        }

        public void StepSimulation(float dt)
        {
            if (!_initialized) EnsureInitialized();
            if (dt <= 0f) return;

            float simDt = dt * Mathf.Max(0f, SimulationSpeedMultiplier);
            dayNight.StepSimulation(simDt);
            seasonController?.SyncWithDay(dayNight.DayIndex, publish: true);
            seasonController?.FollowCamera(Camera.main, CurrentWeather);
            weather.StepSimulation(simDt);
            randomEvents.StepSimulation(simDt);
            randomEvents.UpdateTornado(weather, simDt);
            techTree.StepSimulation(simDt);
            SyncLightingVisualContext();
        }

        public void SyncLightingVisualContext()
        {
            if (dayNight == null) return;
            dayNight.SetWeatherVisualContext(weather != null ? weather.Atmosphere : Vector3.zero, ActiveEvent == WorldEventType.RainbowHarvestFestival);
        }

        public void SetTimeOfDay(float normalizedTime, int? dayIndex = null)
        {
            if (!_initialized) EnsureInitialized();
            dayNight.SetTimeOfDay(normalizedTime, dayIndex);
            seasonController?.SyncWithDay(dayNight.DayIndex, publish: true);
            SyncLightingVisualContext();
        }

        public bool SkipNight(out string message)
        {
            if (!_initialized) EnsureInitialized();
            bool ok = dayNight.SkipNight(out message);
            seasonController?.SyncWithDay(dayNight.DayIndex, publish: true);
            SyncLightingVisualContext();
            return ok;
        }

        public void SetWeather(WorldWeatherType newWeather, bool announce = true)
        {
            if (!_initialized) EnsureInitialized();
            weather.SetWeather(newWeather, durationOverride: null, announce: announce);
            SyncLightingVisualContext();
        }

        public int TriggerWindGustNow(int maxAffected = 4)
        {
            if (!_initialized) EnsureInitialized();
            return weather.TriggerWindGustNow(maxAffected);
        }

        public bool TriggerEvent(WorldEventType type, bool announce = true)
        {
            if (!_initialized) EnsureInitialized();
            bool ok = randomEvents.TriggerEvent(type, announce);
            SyncLightingVisualContext();
            return ok;
        }

        public void EndActiveEvent()
        {
            if (!_initialized) EnsureInitialized();
            randomEvents.EndActiveEvent(false, "已结束当前随机事件");
            SyncLightingVisualContext();
        }

        public bool TryUnlockTech(TownTechId id, out string message)
        {
            if (!_initialized) EnsureInitialized();
            return techTree.TryUnlockTech(id, out message);
        }

        public bool TryTriggerWakeupBroadcast(out int wokenCount, out string message)
        {
            if (!_initialized) EnsureInitialized();
            return techTree.TryTriggerWakeupBroadcast(out wokenCount, out message);
        }

        // -------------------------------------------------------------------
        // ISaveable (Strict v2 validation + clean v1 legacy migration)
        // -------------------------------------------------------------------

        public string CaptureStateJson()
        {
            if (!_initialized) EnsureInitialized();
            randomEvents.CaptureSaveData(
                out int activeEvent,
                out float eventRemain,
                out float eventDurationTotal,
                out float nextCooldown,
                out int nextCursor,
                out bool visitorActive,
                out Vector3 visitorPos,
                out string visitorName,
                out int visitorHat,
                out int totalVisitors,
                out string[] sleepyTargetIds);

            var payload = new WorldLoopSavePayload
            {
                dayIndex = dayNight.DayIndex,
                normalizedTime = dayNight.NormalizedTime,
                currentWeather = (int)weather.CurrentWeather,
                wetness = weather.Wetness, snowCover = weather.SnowCover,
                weatherTimeRemaining = weather.WeatherRemainingSeconds,
                windGustTimer = weather.WindGustTimerRemaining,
                activeEvent = activeEvent,
                eventTimeRemaining = eventRemain,
                eventDurationTotal = eventDurationTotal,
                nextAutoEventCooldown = nextCooldown,
                nextEventCursor = nextCursor,
                visitorActive = visitorActive,
                visitorPosition = visitorPos,
                visitorName = visitorName,
                visitorHat = visitorHat,
                totalVisitorsRecruited = totalVisitors,
                sleepyTargetIds = sleepyTargetIds ?? Array.Empty<string>(),
                activeTech = (int)techTree.ActiveTech,
                researchRemaining = techTree.ResearchRemaining,
                unlockedTechs = techTree.CaptureUnlockedIds(),
                autoScheduleEnabled = techTree.AutoScheduleEnabled,
                autoDelivery = techTree.AutoDeliveryEnabled, autoWake = techTree.AutoWakeEnabled,
                wakeupCooldownRemaining = techTree.WakeupCooldownRemaining,
                autoScheduleTimer = techTree.AutoScheduleTimerRemaining
            };

            return JsonUtility.ToJson(payload);
        }

        public void ValidateStateJson(string json)
        {
            if (json == null) return; // v1 legacy reset
            ParseAndValidatePayload(json);
        }

        private static WorldLoopSavePayload ParseAndValidatePayload(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new InvalidOperationException("世界循环存档数据为空。");

            WorldLoopSavePayload payload;
            try
            {
                payload = JsonUtility.FromJson<WorldLoopSavePayload>(json);
            }
            catch (ArgumentException ex)
            {
                throw new InvalidOperationException($"世界循环存档 JSON 解析失败：{ex.Message}", ex);
            }

            if (payload == null)
                throw new InvalidOperationException("世界循环存档内容为空对象。");

            if (!IsFinite(payload.researchRemaining) || payload.researchRemaining < 0 ||
                (payload.researchRemaining > 0 && (!Enum.IsDefined(typeof(TownTechId), payload.activeTech) ||
                 Array.IndexOf(payload.unlockedTechs ?? Array.Empty<int>(), payload.activeTech) >= 0)) ||
                payload.dayIndex < 1 || !IsFinite(payload.normalizedTime) || !IsFinite(payload.weatherTimeRemaining) ||
                !IsFinite(payload.wetness) || !IsFinite(payload.snowCover) ||
                !IsFinite(payload.eventTimeRemaining) || !IsFinite(payload.wakeupCooldownRemaining) ||
                !Enum.IsDefined(typeof(WorldWeatherType), payload.currentWeather) ||
                !Enum.IsDefined(typeof(WorldEventType), payload.activeEvent))
            {
                throw new InvalidOperationException("世界循环存档包含非法枚举或无效数值。");
            }

            if (payload.unlockedTechs != null)
            {
                for (int i = 0; i < payload.unlockedTechs.Length; i++)
                {
                    if (!Enum.IsDefined(typeof(TownTechId), payload.unlockedTechs[i]))
                        throw new InvalidOperationException($"世界循环存档包含未知科技 ID: {payload.unlockedTechs[i]}");
                }
            }
            return payload;
        }

        public void RestoreStateJson(string json)
        {
            if (!_initialized) EnsureInitialized();

            // Explicit v1 legacy migration signal (SaveLoadManager passes null for saveVersion == 1)
            if (json == null)
            {
                ResetToDefaults();
                return;
            }

            WorldLoopSavePayload payload = ParseAndValidatePayload(json);

            dayNight.SetTimeOfDay(payload.normalizedTime, payload.dayIndex, publishEvent: true);
            weather.RestoreWeatherState((WorldWeatherType)payload.currentWeather, payload.weatherTimeRemaining, payload.windGustTimer, payload.wetness, payload.snowCover);
            techTree.RestoreSaveData(payload.unlockedTechs, payload.autoScheduleEnabled, payload.wakeupCooldownRemaining, payload.autoScheduleTimer,
                payload.activeTech, payload.researchRemaining, payload.autoDelivery, payload.autoWake);

            randomEvents.RestoreSaveData(
                (WorldEventType)payload.activeEvent,
                payload.eventTimeRemaining,
                payload.eventDurationTotal,
                payload.nextAutoEventCooldown,
                payload.nextEventCursor,
                payload.visitorActive,
                payload.visitorPosition,
                payload.visitorName,
                payload.visitorHat,
                payload.totalVisitorsRecruited,
                payload.sleepyTargetIds);

            SyncLightingVisualContext();
        }

        public void ResetToDefaults()
        {
            if (!_initialized) EnsureInitialized();
            dayNight.SetTimeOfDay(config != null ? config.initialNormalizedTime : 0.22f, 1, publishEvent: true);
            weather.RestoreWeatherState(WorldWeatherType.Sunny, config != null ? config.weatherDurationMin : 100f);
            techTree.RestoreSaveData(Array.Empty<int>(), true, 0f);
            randomEvents.ResetSchedulerDefaults();
            SyncLightingVisualContext();
        }

        private static bool IsFinite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);

        private void RegisterServices()
        {
            if (_registered) return;
            _registered = true;
            TownWorldLoopRegistry.Register(this);
            TownSaveServiceRegistry.Register(this);
        }

        private void UnregisterServices()
        {
            if (!_registered) return;
            _registered = false;
            TownWorldLoopRegistry.Unregister(this);
            TownSaveServiceRegistry.Unregister(this);
        }
    }
}
