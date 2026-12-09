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
    /// with full backward compatibility for older v1 (S7) saves.
    /// </summary>
    [DisallowMultipleComponent]
    public class WorldLoopManager : MonoBehaviour, IWorldLoopModifiers, ISaveable
    {
        [Serializable]
        private sealed class WorldLoopSavePayload
        {
            public int dayIndex = 1;
            public float normalizedTime = 0.22f;
            public int currentWeather;
            public float weatherTimeRemaining = 100f;
            public int activeEvent;
            public float eventTimeRemaining;
            public bool visitorActive;
            public Vector3 visitorPosition;
            public string visitorName;
            public int visitorHat;
            public int totalVisitorsRecruited;
            public int[] unlockedTechs = Array.Empty<int>();
            public bool autoScheduleEnabled = true;
            public float wakeupCooldownRemaining;
        }

        [Header("Configuration & References")]
        [SerializeField] private WorldLoopConfigSO config;
        [SerializeField] private DayNightCycleController dayNight;
        [SerializeField] private WeatherController weather;
        [SerializeField] private RandomEventController randomEvents;
        [SerializeField] private TechTreeController techTree;
        [SerializeField] private bool autoStepInUpdate = true;

        private bool _initialized;
        private bool _registered;

        public WorldLoopConfigSO Config => config;
        public DayNightCycleController DayNight => dayNight;
        public WeatherController Weather => weather;
        public RandomEventController RandomEvents => randomEvents;
        public TechTreeController TechTree => techTree;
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
        public float SatietyDrainMultiplier => randomEvents != null ? randomEvents.SatietyDrainMultiplier : 1f;
        public float WellFedWorkMultiplier => randomEvents != null ? randomEvents.WellFedWorkMultiplier : 1f;
        public bool LockMoodFull => randomEvents != null && randomEvents.LockMoodFull;

        public float GetBuildingProductionSpeedMultiplier(string buildingId)
        {
            float w = weather != null ? weather.GetWeatherProductionSpeedMultiplier(buildingId) : 1f;
            float e = randomEvents != null ? randomEvents.GetEventProductionSpeedMultiplier(buildingId) : 1f;
            return w * e;
        }

        public float GetBuildingOutputQuantityMultiplier(string buildingId)
        {
            if (techTree == null || string.IsNullOrEmpty(buildingId)) return 1f;
            // Handcart boosts gathering & workshop production output (not retail currency conversion)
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

            dayNight.Initialize(config, sunLight, mainCamera);
            weather.Initialize(config, workforce);
            randomEvents.Initialize(config, workforce, economy, tuanziPrefab, tuanziRoot);
            techTree.Initialize(config, economy, workforce);

            RegisterServices();
            SyncLightingVisualContext();
            _initialized = true;
        }

        private void OnEnable()
        {
            if (_initialized || Application.isPlaying)
            {
                RegisterServices();
            }
        }

        private void OnDisable()
        {
            UnregisterServices();
            DayNightCycleController.ResetShaderGlobals();
        }

        private void OnDestroy()
        {
            UnregisterServices();
            DayNightCycleController.ResetShaderGlobals();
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
            weather.StepSimulation(simDt);
            randomEvents.StepSimulation(simDt);
            techTree.StepSimulation(simDt);
            SyncLightingVisualContext();
        }

        public void SyncLightingVisualContext()
        {
            if (dayNight == null) return;
            dayNight.SetWeatherVisualContext(CurrentWeather, ActiveEvent == WorldEventType.RainbowHarvestFestival);
        }

        // Convenience pass-through APIs for UI / Sandbox / Verification
        public void SetTimeOfDay(float normalizedTime, int? dayIndex = null)
        {
            if (!_initialized) EnsureInitialized();
            dayNight.SetTimeOfDay(normalizedTime, dayIndex);
            SyncLightingVisualContext();
        }

        public bool SkipNight(out string message)
        {
            if (!_initialized) EnsureInitialized();
            bool ok = dayNight.SkipNight(out message);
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
        // ISaveable (Full round-trip + backward compatibility for S7 v1 saves)
        // -------------------------------------------------------------------

        public string CaptureStateJson()
        {
            if (!_initialized) EnsureInitialized();
            randomEvents.CaptureSaveData(
                out int activeEvent,
                out float eventRemain,
                out bool visitorActive,
                out Vector3 visitorPos,
                out string visitorName,
                out int visitorHat,
                out int totalVisitors);

            var payload = new WorldLoopSavePayload
            {
                dayIndex = dayNight.DayIndex,
                normalizedTime = dayNight.NormalizedTime,
                currentWeather = (int)weather.CurrentWeather,
                weatherTimeRemaining = weather.WeatherRemainingSeconds,
                activeEvent = activeEvent,
                eventTimeRemaining = eventRemain,
                visitorActive = visitorActive,
                visitorPosition = visitorPos,
                visitorName = visitorName,
                visitorHat = visitorHat,
                totalVisitorsRecruited = totalVisitors,
                unlockedTechs = techTree.CaptureUnlockedIds(),
                autoScheduleEnabled = techTree.AutoScheduleEnabled,
                wakeupCooldownRemaining = techTree.WakeupCooldownRemaining
            };

            return JsonUtility.ToJson(payload);
        }

        public void RestoreStateJson(string json)
        {
            if (!_initialized) EnsureInitialized();

            // Backward compatibility: older v1 (S7) saves have empty/null worldLoopStateJson -> reset cleanly.
            if (string.IsNullOrWhiteSpace(json))
            {
                ResetToDefaults();
                return;
            }

            WorldLoopSavePayload payload;
            try
            {
                payload = JsonUtility.FromJson<WorldLoopSavePayload>(json);
            }
            catch (ArgumentException)
            {
                ResetToDefaults();
                return;
            }

            if (payload == null)
            {
                ResetToDefaults();
                return;
            }

            dayNight.SetTimeOfDay(payload.normalizedTime, Mathf.Max(1, payload.dayIndex), publishEvent: true);

            WorldWeatherType restoredWeather = Enum.IsDefined(typeof(WorldWeatherType), payload.currentWeather)
                ? (WorldWeatherType)payload.currentWeather
                : WorldWeatherType.Sunny;
            weather.RestoreWeatherState(restoredWeather, payload.weatherTimeRemaining);

            techTree.RestoreSaveData(payload.unlockedTechs, payload.autoScheduleEnabled, payload.wakeupCooldownRemaining);

            WorldEventType restoredEvent = Enum.IsDefined(typeof(WorldEventType), payload.activeEvent)
                ? (WorldEventType)payload.activeEvent
                : WorldEventType.None;
            randomEvents.RestoreSaveData(
                restoredEvent,
                payload.eventTimeRemaining,
                payload.visitorActive,
                payload.visitorPosition,
                payload.visitorName,
                payload.visitorHat,
                payload.totalVisitorsRecruited);

            SyncLightingVisualContext();
        }

        public void ResetToDefaults()
        {
            if (!_initialized) EnsureInitialized();
            dayNight.SetTimeOfDay(config != null ? config.initialNormalizedTime : 0.22f, 1, publishEvent: true);
            weather.RestoreWeatherState(WorldWeatherType.Sunny, config != null ? config.weatherDurationMin : 100f);
            techTree.RestoreSaveData(Array.Empty<int>(), true, 0f);
            randomEvents.EndActiveEvent(false, null, silent: true);
            SyncLightingVisualContext();
        }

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
