using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.TuanziAI;
using UnityEngine;

namespace TuanTuanTown.WorldLoop
{
    /// <summary>
    /// S9 Endgame Wonder, Continuous Ferris Wheel Rotation, Grand Fireworks Celebration Cutscene,
    /// and Endless Sandbox Mode orchestrator inside M7_WorldLoop (strict zero .asmdef violation).
    ///
    /// Implements ITownWonderService (via TownWonderServiceRegistry) and ISaveable (WonderKey -> v3 JSON save),
    /// with clean v1/v2 backward-compatible reset and strict validation for atomic rollback.
    /// </summary>
    [DisallowMultipleComponent]
    public class WonderAndCelebrationController : MonoBehaviour, ITownWonderService, ISaveable, ISaveableValidator
    {
        public const string WonderBuildingId = "B_DreamFerrisWheel";

        [Serializable]
        private sealed class WonderSavePayload
        {
            public int wonderStage;
            public bool hasGraduated;
            public bool isEndlessSandbox;
            public int celebrationCount;
            public float wheelAngleDeg;
        }

        private static readonly ResourceAmount[] Stage2Cost =
        {
            new ResourceAmount(TownResourceType.StainedGlass, 8),
            new ResourceAmount(TownResourceType.FineComponent, 8),
            new ResourceAmount(TownResourceType.Plank, 16),
            new ResourceAmount(TownResourceType.Gold, 220)
        };

        private static readonly ResourceAmount[] Stage3Cost =
        {
            new ResourceAmount(TownResourceType.StainedGlass, 12),
            new ResourceAmount(TownResourceType.FineComponent, 12),
            new ResourceAmount(TownResourceType.FireworkPack, 8),
            new ResourceAmount(TownResourceType.Gold, 350),
            new ResourceAmount(TownResourceType.HappyHeart, 40)
        };

        private static readonly string[] CheerQuips =
        {
            "五星期观建成啦! (^▽^)",
            "奇观和烟花好漂亮呀!",
            "梦想团团镇万岁~ (^▽^)",
            "哇塞! 烟花在头顶绽放啦!"
        };

        [Header("Tuning")]
        [SerializeField] private float wheelNormalDegPerSec = 14f;
        [SerializeField] private float wheelCelebrationDegPerSec = 24f;
        [SerializeField] private float celebrationDurationSeconds = 11f;
        [SerializeField] private bool autoStepInUpdate = true;

        private WorldLoopManager _worldLoop;
        private TownEconomyManager _economy;
        private TownWorkforceCoordinator _workforce;
        private WonderFireworksVfx _vfx;

        private ITownBuilding _cachedWonder;
        private readonly List<ITownBuilding> _wonders = new List<ITownBuilding>();
        private readonly Dictionary<ITownBuilding, WheelMotion> _wheels = new Dictionary<ITownBuilding, WheelMotion>();
        private ITownBuilding _celebrationHost;

        private bool _hasGraduated;
        private bool _isEndlessSandbox;
        private int _celebrationCount;
        private float _wheelAngleDeg;

        private bool _isCelebrationActive;
        private bool _currentCelebrationIsFirstGraduation;
        private float _celebrationTimer;
        private float _preCelebrationTimeOfDay = 0.24f;
        private bool _hasPreCelebrationTime;
        private WorldWeatherType _preCelebrationWeather = WorldWeatherType.Sunny;
        private float _preCelebrationWeatherRemaining = 100f;
        private bool _hasPreCelebrationWeather;
        private bool _advanceInProgress;

        private bool _initialized;
        private bool _registered;

        public string SaveKey => TownSaveServiceRegistry.WonderKey;
        public bool HasMultipleWonders => _wonders.Count > 1;
        public ITownBuilding SelectedWonder => FindWonderBuilding();
        public int WonderStage => StageOf(SelectedWonder);
        public int HighestWonderStage
        {
            get
            {
                int best = 0;
                foreach (var building in _wonders)
                    best = Mathf.Max(best, StageOf(building));
                return best;
            }
        }

        // Town milestones use the most advanced project regardless of the open panel.
        int ITownWonderService.WonderStage => HighestWonderStage;
        bool ITownWonderService.IsWonderComplete => HighestWonderStage >= 3;
        public bool IsWonderPlaced => TownBuildingRegistry.IsAlive(FindWonderBuilding());
        public bool IsWonderComplete => WonderStage >= 3;
        public bool IsCelebrationActive => _isCelebrationActive;
        public bool HasGraduated => _hasGraduated;
        public bool IsEndlessSandbox => _isEndlessSandbox;
        public int CelebrationCount => _celebrationCount;
        public float WheelAngleDegrees => _wheelAngleDeg;
        public float CelebrationTimeRemaining => _celebrationTimer;
        public WonderFireworksVfx Vfx => _vfx;
        public bool AutoStepInUpdate { get => autoStepInUpdate; set => autoStepInUpdate = value; }
        public float SimulationSpeedMultiplier { get; set; } = 1f;

        public Vector3 WonderWorldCenter
        {
            get
            {
                var w = FindWonderBuilding();
                return TownBuildingRegistry.IsAlive(w) ? w.WorldCenter : Vector3.zero;
            }
        }

        public static ResourceAmount[] GetNextStageCost(int currentStage)
        {
            if (currentStage == 1) return (ResourceAmount[])Stage2Cost.Clone();
            if (currentStage == 2) return (ResourceAmount[])Stage3Cost.Clone();
            return Array.Empty<ResourceAmount>();
        }

        public static string GetStageTitle(int stage)
        {
            switch (stage)
            {
                case 0: return "尚未奠基";
                case 1: return "阶段 1/3 · 场地奠基";
                case 2: return "阶段 2/3 · 主体成形";
                default: return "阶段 3/3 · 盛大开幕";
            }
        }

        public void EnsureInitialized(WorldLoopManager worldLoop = null, TownEconomyManager economy = null, TownWorkforceCoordinator workforce = null)
        {
            if (worldLoop != null) _worldLoop = worldLoop;
            else if (_worldLoop == null) _worldLoop = GetComponent<WorldLoopManager>() ?? FindObjectOfType<WorldLoopManager>();

            if (economy != null) _economy = economy;
            else if (_economy == null) _economy = FindObjectOfType<TownEconomyManager>();

            if (workforce != null) _workforce = workforce;
            else if (_workforce == null) _workforce = FindObjectOfType<TownWorkforceCoordinator>();

            if (_vfx == null)
            {
                _vfx = new WonderFireworksVfx(transform);
            }

            RegisterServices();
            _initialized = true;
        }

        private void OnEnable()
        {
            if (_initialized || Application.isPlaying) RegisterServices();
        }

        private void OnDisable()
        {
            if (_isCelebrationActive) StopFireworksCelebration(showGraduationCard: false, clearVfxImmediate: true);
            UnregisterServices();
        }

        private void OnDestroy()
        {
            if (_isCelebrationActive) StopFireworksCelebration(showGraduationCard: false, clearVfxImmediate: true);
            UnregisterServices();
            _vfx?.Cleanup();
            _vfx = null;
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


            // Smooth continuous Ferris Wheel rotation once Stage 3 (complete) is reached
            if (HighestWonderStage >= 3)
            {
                float speed = _isCelebrationActive ? wheelCelebrationDegPerSec : wheelNormalDegPerSec * Mathf.Max(0.5f, Mathf.Min(SimulationSpeedMultiplier, 3f));
                _wheelAngleDeg = Mathf.Repeat(_wheelAngleDeg + speed * dt, 360f);
                ApplyWheelRotationImmediate();
            }

            // Step fireworks & open-air Onsen rising steam puffs
            _vfx?.Step(dt);

            if (_isCelebrationActive)
            {
                _celebrationTimer -= dt;
                if (_celebrationTimer <= 0f)
                {
                    StopFireworksCelebration(showGraduationCard: _currentCelebrationIsFirstGraduation);
                }
            }
        }

        // -------------------------------------------------------------------
        // 3-Stage Wonder Construction
        // -------------------------------------------------------------------

        public bool CanAdvanceWonderStage(out string reason)
        {
            EnsureInitialized();

            if (!IsWonderPlaced)
            {
                reason = "请先在地图上放置「奇观」（地基阶段 1/3）";
                return false;
            }
            if (!SelectedWonder.IsConstructed)
            {
                reason = "奇观地基仍在施工中";
                return false;
            }
            if (IsWonderComplete)
            {
                reason = "这座奇观已建成！";
                return false;
            }
            if (_economy == null)
            {
                reason = "经济系统尚未就绪";
                return false;
            }
            if (_economy.FreeBuildMode)
            {
                reason = string.Empty;
                return true;
            }
            return _economy.CanAffordResources(GetNextStageCost(WonderStage), out reason);
        }

        public bool TryAdvanceWonderStage(out string message, bool bypassCostForDebug = false)
        {
            EnsureInitialized();
            if (_advanceInProgress)
            {
                message = "奇观正在推进中，请稍候。";
                return false;
            }

            var wonder = FindWonderBuilding();

            if (!TownBuildingRegistry.IsAlive(wonder))
            {
                message = "请先放置「奇观」地基！";
                return false;
            }
            if (!wonder.IsConstructed)
            {
                message = "奇观地基仍在施工中，请待地基完工后再推进阶段！";
                return false;
            }
            int oldStage = StageOf(wonder);
            if (oldStage >= 3)
            {
                message = "「奇观」已达最高 3/3 建成阶段！";
                return false;
            }

            _advanceInProgress = true;
            try
            {
                int targetStage = oldStage + 1;
                ResourceAmount[] cost = GetNextStageCost(oldStage);
                if (!bypassCostForDebug && _economy != null && !_economy.FreeBuildMode)
                {
                    if (!_economy.TrySpendResources(cost, $"奇观阶段 {targetStage} 建造", out message))
                    {
                        EventBus.Publish(new EconomyActionFeedbackEvent(message, true, WonderWorldCenter + Vector3.up * 4f, true));
                        return false;
                    }
                }

                EventBus.Publish(new WonderVisualSyncRequestEvent(targetStage, playBounce: true, buildingInstanceId: wonder.InstanceId));
                _wheels.Remove(wonder);
                ApplyWheelRotationImmediate();

                bool complete = targetStage >= 3;
                EventBus.Publish(new WonderStageAdvancedEvent(oldStage, targetStage, WonderWorldCenter, complete));

                if (complete)
                {
                    message = "小镇奇观竣工！全镇烟花庆典开幕！";
                    if (_economy != null)
                    {
                        _economy.TrySetStarLevelAtLeast(5, out _);
                        _economy.RefreshDerived();
                    }
                    StartFireworksCelebration(isFirstGraduation: !_hasGraduated);
                }
                else
                {
                    message = $"奇观推进至 {GetStageTitle(targetStage)}！";
                    EventBus.Publish(new EconomyActionFeedbackEvent(message, false, WonderWorldCenter + Vector3.up * 5f, true));
                    _economy?.RefreshDerived();
                }

                return true;
            }
            finally
            {
                _advanceInProgress = false;
            }
        }

        // -------------------------------------------------------------------
        // Grand Fireworks Celebration Cutscene & Endless Sandbox
        // -------------------------------------------------------------------

        public bool StartFireworksCelebration(bool isFirstGraduation = false)
        {
            EnsureInitialized();

            if (_isCelebrationActive)
            {
                _celebrationTimer = Mathf.Max(_celebrationTimer, celebrationDurationSeconds * 0.6f);
                return true;
            }

            _celebrationHost = SelectedWonder;
            _isCelebrationActive = true;
            _currentCelebrationIsFirstGraduation = isFirstGraduation;
            _celebrationTimer = Mathf.Max(4f, celebrationDurationSeconds);
            _celebrationCount++;
            if (isFirstGraduation) _hasGraduated = true;

            // Transition gracefully to starry twilight/night sky so fireworks & Ferris Wheel fairy lights sparkle!
            if (_worldLoop != null && _worldLoop.DayNight != null)
            {
                if (!_hasPreCelebrationTime)
                {
                    _preCelebrationTimeOfDay = _worldLoop.DayNight.NormalizedTime;
                    _hasPreCelebrationTime = true;
                }
                if (!_hasPreCelebrationWeather && _worldLoop.Weather != null)
                {
                    _preCelebrationWeather = _worldLoop.Weather.CurrentWeather;
                    _preCelebrationWeatherRemaining = _worldLoop.Weather.WeatherRemainingSeconds;
                    _hasPreCelebrationWeather = true;
                }
                _worldLoop.SetTimeOfDay(0.80f);
                _worldLoop.SetWeather(WorldWeatherType.Sunny, announce: false);
            }

            Vector3 center = WonderWorldCenter;
            _vfx?.BeginFireworksShow(center, spawnImmediateSalvo: true);

            // Request M1_Camera smooth cinematic orbit around the Wonder via M0_Core EventBus (0 .asmdef coupling!)
            EventBus.Publish(new CameraCinematicOrbitRequestEvent(
                active: true,
                pivot: center + Vector3.up * 5.2f,
                distance: 27f,
                pitch: 20f,
                angularSpeedDegPerSec: 15f));

            // Make all Tuanzis in town cheer joyfully (^▽^) toward the Ferris Wheel!
            TriggerTownWideCheering(center);

            EventBus.Publish(new FireworksCelebrationStartedEvent(center, isFirstGraduation));
            return true;
        }

        public bool TryReplayFireworksCelebration(out string message)
        {
            EnsureInitialized();
            if (!IsWonderComplete && !_hasGraduated && !_isEndlessSandbox)
            {
                message = "请先建成 5★ 奇观（阶段 3/3）后再举办烟花庆典~";
                return false;
            }
            if (_isCelebrationActive)
            {
                message = "全镇烟花庆典正在精彩上演中！";
                return false;
            }
            StartFireworksCelebration(isFirstGraduation: false);
            message = "已开启全镇烟花庆典！";
            return true;
        }

        /// <summary>Launches a joyful mini fireworks burst over the town square anytime (zero graduation side effects).</summary>
        public void TriggerCozyMiniFireworks(Vector3 center)
        {
            EnsureInitialized();
            if (_vfx == null) return;
            _vfx.BeginFireworksShow(center, spawnImmediateSalvo: true);
            TriggerTownWideCheering(center);
            if (!_isCelebrationActive)
            {
                _celebrationTimer = 6.5f;
                _celebrationHost = SelectedWonder;
            _isCelebrationActive = true;
            }
        }

        public void StopFireworksCelebration(bool showGraduationCard = false, bool clearVfxImmediate = false)
        {
            if (!_isCelebrationActive)
            {
                if (clearVfxImmediate) _vfx?.EndFireworksShow(clearImmediate: true);
                return;
            }
            _isCelebrationActive = false;
            _celebrationTimer = 0f;

            _vfx?.EndFireworksShow(clearImmediate: clearVfxImmediate);
            EventBus.Publish(new CameraCinematicOrbitRequestEvent(active: false, Vector3.zero));

            if (_hasPreCelebrationTime && _worldLoop != null && _worldLoop.DayNight != null)
            {
                _worldLoop.SetTimeOfDay(_preCelebrationTimeOfDay);
                _hasPreCelebrationTime = false;
            }
            if (_hasPreCelebrationWeather && _worldLoop != null && _worldLoop.Weather != null)
            {
                _worldLoop.Weather.RestoreWeatherState(_preCelebrationWeather, _preCelebrationWeatherRemaining);
                _hasPreCelebrationWeather = false;
            }

            EventBus.Publish(new FireworksCelebrationEndedEvent(showGraduationCard, _isEndlessSandbox));
        }

        public void EnterEndlessSandbox()
        {
            EnsureInitialized();
            if (!_hasGraduated && HighestWonderStage < 3)
            {
                EventBus.Publish(new EconomyActionFeedbackEvent("请先完成 5★ 奇观毕业后再进入无尽沙盒模式~", true, Vector3.zero, false));
                return;
            }
            if (_isCelebrationActive) StopFireworksCelebration(showGraduationCard: false, clearVfxImmediate: true);
            _hasGraduated = true;
            _isEndlessSandbox = true;
            if (_economy != null)
            {
                _economy.TrySetStarLevelAtLeast(5, out _);
                _economy.RefreshDerived();
            }
            EventBus.Publish(new EndlessSandboxEnteredEvent(_economy != null ? _economy.CurrentStarLevel : 5));
            EventBus.Publish(new EconomyActionFeedbackEvent("已进入无尽沙盒模式！可自由造景并随时重放烟花庆典~", false, Vector3.zero, false));
        }

        // -------------------------------------------------------------------
        // Wheel Rotation & Town Cheering Internals
        // -------------------------------------------------------------------

        private void TriggerTownWideCheering(Vector3 wonderCenter)
        {
            var all = FindObjectsOfType<TuanziAIController>();
            int crownCount = 0;
            for (int i = 0; i < all.Length; i++)
            {
                var t = all[i];
                if (t == null || !t.isActiveAndEnabled || t.IsTemporaryVisitor) continue;
                bool giveCrown = crownCount < 4;
                if (giveCrown) crownCount++;
                string quip = (i % 3 == 0) ? CheerQuips[i % CheerQuips.Length] : null;
                t.TriggerCelebrationCheer(wonderCenter, celebrationDurationSeconds, equipCrown: giveCrown, customQuip: quip);
            }
        }

        private static int StageOf(ITownBuilding building) =>
            TownBuildingRegistry.IsAlive(building) && !building.IsHiddenForRelocation
                ? Mathf.Clamp(building.Level, 1, 3) : 0;

        private void TrackWonder(ITownBuilding building)
        {
            if (!FestivalCatalog.IsWonder(building.BuildingId) || _wonders.Contains(building)) return;
            _wonders.Add(building);
        }

        private void ForgetWonder(ITownBuilding building)
        {
            if (!_wonders.Remove(building)) return;
            _wheels.Remove(building);
            if (ReferenceEquals(_cachedWonder, building)) _cachedWonder = null;
            if (ReferenceEquals(_celebrationHost, building) && _isCelebrationActive)
                StopFireworksCelebration(showGraduationCard: false, clearVfxImmediate: true);
        }

        public void SelectWonder(ITownBuilding building)
        {
            if (StageOf(building) == 0 || !_wonders.Contains(building)) return;
            _cachedWonder = building;
        }

        public void NextWonder()
        {
            int start = _wonders.IndexOf(SelectedWonder);
            for (int i = 1; i <= _wonders.Count; i++)
            {
                var next = _wonders[(start + i) % _wonders.Count];
                if (StageOf(next) == 0) continue;
                SelectWonder(next);
                return;
            }
        }

        private ITownBuilding FindWonderBuilding()
        {
            if (StageOf(_cachedWonder) > 0) return _cachedWonder;
            _cachedWonder = null;
            foreach (var building in _wonders)
                if (StageOf(building) > StageOf(_cachedWonder)) _cachedWonder = building;
            return _cachedWonder;
        }

        private sealed class WheelMotion
        {
            private Transform _cachedWheelRotor;
            private Quaternion _rotorRestLocalRot = Quaternion.identity;
            private Vector3 _rotorLocalAxle = Vector3.forward;
            private readonly List<Transform> _cachedGondolas = new List<Transform>(12);
            private readonly List<Quaternion> _gondolaRestLocalRots = new List<Quaternion>(12);
            private readonly List<Vector3> _gondolaLocalAxles = new List<Vector3>(12);

            public bool Valid => _cachedWheelRotor != null;

            public WheelMotion(ITownBuilding wonder)
            {
                var transforms = wonder.GameObject.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < transforms.Length; i++)
                {
                    Transform tr = transforms[i];
                    if (tr != null && tr.name.StartsWith("WheelRotor", StringComparison.Ordinal))
                    {
                        _cachedWheelRotor = tr;
                        break;
                    }
                }

                if (_cachedWheelRotor != null)
                {
                    _rotorRestLocalRot = _cachedWheelRotor.localRotation;
                    // Compute true wheel axle from the Wonder root's forward axis so Blender FBX (-90° X)
                    // and any 90°/180°/270° building placement rotation spin strictly in the wheel plane!
                    Vector3 worldAxle = wonder.GameObject.transform.forward;
                    Vector3 localAxle = _cachedWheelRotor.InverseTransformDirection(worldAxle);
                    _rotorLocalAxle = localAxle.sqrMagnitude > 0.0001f ? localAxle.normalized : Vector3.up;

                    for (int i = 0; i < _cachedWheelRotor.childCount; i++)
                    {
                        Transform ch = _cachedWheelRotor.GetChild(i);
                        if (ch != null && ch.name.StartsWith("Gondola_", StringComparison.Ordinal))
                        {
                            _cachedGondolas.Add(ch);
                            _gondolaRestLocalRots.Add(ch.localRotation);
                            Vector3 gAxle = ch.InverseTransformDirection(worldAxle);
                            _gondolaLocalAxles.Add(gAxle.sqrMagnitude > 0.0001f ? gAxle.normalized : _rotorLocalAxle);
                        }
                    }
                }
            }

            public void Apply(float _wheelAngleDeg)
            {
                _cachedWheelRotor.localRotation = _rotorRestLocalRot * Quaternion.AngleAxis(_wheelAngleDeg, _rotorLocalAxle);
                for (int i = 0; i < _cachedGondolas.Count; i++)
                {
                    Transform gondola = _cachedGondolas[i];
                    if (gondola != null)
                    {
                        gondola.localRotation = _gondolaRestLocalRots[i] * Quaternion.AngleAxis(-_wheelAngleDeg, _gondolaLocalAxles[i]);
                    }
                }
            }

        }

        public void ApplyWheelRotationImmediate()
        {
            foreach (var building in _wonders)
            {
                if (StageOf(building) < 3 || building.BuildingId != WonderBuildingId) continue;
                if (!_wheels.TryGetValue(building, out var wheel) || !wheel.Valid)
                {
                    wheel = new WheelMotion(building);
                    _wheels[building] = wheel;
                }
                if (wheel.Valid) wheel.Apply(_wheelAngleDeg);
            }
        }

        // -------------------------------------------------------------------
        // ISaveable (Strict v3 JSON validation + clean v1/v2 legacy reset)
        // -------------------------------------------------------------------

        public string CaptureStateJson()
        {
            EnsureInitialized();
            var payload = new WonderSavePayload
            {
                wonderStage = HighestWonderStage,
                hasGraduated = _hasGraduated,
                isEndlessSandbox = _isEndlessSandbox,
                celebrationCount = Mathf.Max(0, _celebrationCount),
                wheelAngleDeg = Mathf.Repeat(_wheelAngleDeg, 360f)
            };
            return JsonUtility.ToJson(payload);
        }

        public void ValidateStateJson(string json)
        {
            if (json == null) return; // v1/v2 legacy reset
            ParseAndValidatePayload(json);
        }

        private static WonderSavePayload ParseAndValidatePayload(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new InvalidOperationException("奇观终局存档数据为空。");

            WonderSavePayload payload;
            try
            {
                payload = JsonUtility.FromJson<WonderSavePayload>(json);
            }
            catch (ArgumentException ex)
            {
                throw new InvalidOperationException($"奇观终局存档 JSON 解析失败：{ex.Message}", ex);
            }
            if (payload == null)
                throw new InvalidOperationException("奇观终局存档内容为空对象。");

            if (payload.wonderStage < 0 || payload.wonderStage > 3 ||
                payload.celebrationCount < 0 ||
                float.IsNaN(payload.wheelAngleDeg) || float.IsInfinity(payload.wheelAngleDeg))
            {
                throw new InvalidOperationException("奇观终局存档包含非法阶段或无效数值。");
            }
            return payload;
        }

        public void RestoreStateJson(string json)
        {
            EnsureInitialized();
            // Do not restore old celebration time/weather after worldLoop already loaded the target save!
            if (_isCelebrationActive)
            {
                _hasPreCelebrationTime = false;
                _hasPreCelebrationWeather = false;
                StopFireworksCelebration(showGraduationCard: false, clearVfxImmediate: true);
            }

            // Explicit v1/v2 legacy save signal -> reset cleanly to defaults & sync from placed building
            if (json == null)
            {
                ResetToDefaults();
                return;
            }

            WonderSavePayload payload = ParseAndValidatePayload(json);

            _hasGraduated = payload.hasGraduated;
            _isEndlessSandbox = payload.isEndlessSandbox;
            _celebrationCount = payload.celebrationCount;
            _wheelAngleDeg = Mathf.Repeat(payload.wheelAngleDeg, 360f);

            // Grid saves carry each instance's level. Never copy one town-wide stage to its neighbours.
            _cachedWonder = null;
            ApplyWheelRotationImmediate();
            _economy?.RefreshDerived();
        }

        public void ResetToDefaults()
        {
            if (_isCelebrationActive)
            {
                _hasPreCelebrationTime = false;
                _hasPreCelebrationWeather = false;
                StopFireworksCelebration(showGraduationCard: false, clearVfxImmediate: true);
            }
            _hasGraduated = false;
            _isEndlessSandbox = false;
            _celebrationCount = 0;
            _wheelAngleDeg = 0f;
            _hasPreCelebrationTime = false;
            _hasPreCelebrationWeather = false;
            _cachedWonder = null;
            _economy?.RefreshDerived();
        }

        private void RegisterServices()
        {
            if (_registered) return;
            _registered = true;
            TownBuildingRegistry.OnRegistered += TrackWonder;
            TownBuildingRegistry.OnUnregistered += ForgetWonder;
            _wonders.Clear();
            _wheels.Clear();
            _cachedWonder = null;
            foreach (var building in TownBuildingRegistry.Buildings) TrackWonder(building);
            TownWonderServiceRegistry.Register(this);
            TownSaveServiceRegistry.Register(this);
            EventBus.Subscribe<GameWillRestoreEvent>(OnGameWillRestore);
            EventBus.Subscribe<BuildingConstructionCompletedEvent>(OnBuildingCompleted);
            EventBus.Subscribe<BuildingDemolishedEvent>(OnBuildingDemolished);
        }

        private void UnregisterServices()
        {
            if (!_registered) return;
            _registered = false;
            TownBuildingRegistry.OnRegistered -= TrackWonder;
            TownBuildingRegistry.OnUnregistered -= ForgetWonder;
            TownWonderServiceRegistry.Unregister(this);
            TownSaveServiceRegistry.Unregister(this);
            EventBus.Unsubscribe<GameWillRestoreEvent>(OnGameWillRestore);
            EventBus.Unsubscribe<BuildingConstructionCompletedEvent>(OnBuildingCompleted);
            EventBus.Unsubscribe<BuildingDemolishedEvent>(OnBuildingDemolished);
        }

        private void OnGameWillRestore(GameWillRestoreEvent evt)
        {
            if (_isCelebrationActive)
            {
                _hasPreCelebrationTime = false;
                _hasPreCelebrationWeather = false;
                StopFireworksCelebration(showGraduationCard: false, clearVfxImmediate: true);
            }
        }

        private void OnBuildingCompleted(BuildingConstructionCompletedEvent evt)
        {
            if (!FestivalCatalog.IsWonder(evt.BuildingId)) return;
            ApplyWheelRotationImmediate();
            _economy?.RefreshDerived();
        }

        private void OnBuildingDemolished(BuildingDemolishedEvent evt)
        {
            if (!FestivalCatalog.IsWonder(evt.BuildingId)) return;
            _economy?.RefreshDerived();
        }
    }
}
