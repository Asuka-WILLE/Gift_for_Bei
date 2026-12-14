using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.TuanziVisual;
using UnityEngine;

namespace TuanTuanTown.WorldLoop
{
    /// <summary>
    /// 3 Healing Weathers controller (GDD 5.1):
    /// - Sunny: standard cozy lighting baseline.
    /// - SunShower: +50% farm/orchard production speed, gentle sunlit rain particles, and cute lotus-leaf umbrellas
    ///   cleanly mounted above outdoor Tuanzis (retracted cleanly when rain ends).
    /// - PlayfulWind: swirling gust visuals, +35% workshop processing speed, spinning waterwheels, and periodic safe
    ///   playful gusts that send outdoor Tuanzis tumbling head-over-heels within walkable bounds.
    /// </summary>
    [DisallowMultipleComponent]
    public class WeatherController : MonoBehaviour
    {
        private static readonly int RainId = Shader.PropertyToID("_TTT_Rain");
        private static readonly int WindBoostId = Shader.PropertyToID("_TTT_WindBoost");

        [SerializeField] private WorldLoopConfigSO config;
        [SerializeField] private TownWorkforceCoordinator workforce;

        private readonly Dictionary<int, GameObject> _lotusUmbrellas = new Dictionary<int, GameObject>();
        private readonly List<int> _pruneKeys = new List<int>(16);
        private readonly List<Transform> _waterwheels = new List<Transform>();

        private ParticleSystem _rainParticles;
        private ParticleSystem _windParticles;
        private WorldWeatherType _currentWeather = WorldWeatherType.Sunny;
        private float _weatherRemainingSeconds = 110f;
        private float _windGustTimer = 5f;
        private float _umbrellaSyncTimer;
        private float _rainQuipTimer = 6f;
        private int _windGustCounter;
        private bool _initialized;

        public WorldWeatherType CurrentWeather => _currentWeather;
        public float WeatherRemainingSeconds => _weatherRemainingSeconds;
        public float WindGustTimerRemaining => _windGustTimer;
        public int ActiveUmbrellaCount => _lotusUmbrellas.Count;
        public int TotalWindTumblesTriggered { get; private set; }
        public bool IsRainActive => _currentWeather == WorldWeatherType.SunShower;
        public bool IsWindActive => _currentWeather == WorldWeatherType.PlayfulWind;

        public static string GetWeatherDisplayName(WorldWeatherType weather)
        {
            switch (weather)
            {
                case WorldWeatherType.Sunny: return "晴朗微风";
                case WorldWeatherType.SunShower: return "太阳小雨";
                case WorldWeatherType.PlayfulWind: return "顽皮大风";
                default: return "晴天";
            }
        }

        public static string GetWeatherEffectSummary(WorldWeatherType weather)
        {
            switch (weather)
            {
                case WorldWeatherType.SunShower: return "农田/果园产出 +50% · 户外团子顶荷叶伞";
                case WorldWeatherType.PlayfulWind: return "工坊加工提效 +35% · 阵风吹得团子骨碌碌滚";
                default: return "阳光明媚 · 小镇日常运转顺畅";
            }
        }

        public void Initialize(WorldLoopConfigSO loopConfig, TownWorkforceCoordinator coordinator = null)
        {
            if (loopConfig != null) config = loopConfig;
            if (coordinator != null) workforce = coordinator;
            else if (workforce == null) workforce = FindObjectOfType<TownWorkforceCoordinator>();

            EnsureParticleSystems();
            RefreshWaterwheels();

            if (!_initialized)
            {
                _initialized = true;
                _currentWeather = WorldWeatherType.Sunny;
                _weatherRemainingSeconds = config != null ? config.weatherDurationMin : 100f;
                _windGustTimer = config != null ? config.windGustIntervalSeconds * 0.5f : 4f;
            }

            ApplyWeatherVisualsImmediate();
        }

        private void OnDisable()
        {
            CleanupWeatherVisuals();
        }

        private void OnDestroy()
        {
            CleanupWeatherVisuals();
        }

        public void CleanupWeatherVisuals()
        {
            Shader.SetGlobalFloat(WindBoostId, 1f);
            Shader.SetGlobalFloat(RainId, 0f);
            if (_rainParticles != null) _rainParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (_windParticles != null) _windParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ClearAllUmbrellas();
        }

        public void StepSimulation(float simDt)
        {
            if (!_initialized) Initialize(config);
            FollowActiveCamera();
            if (simDt <= 0f) return;

            if (config == null || config.autoCycleWeather)
            {
                _weatherRemainingSeconds -= simDt;
                if (_weatherRemainingSeconds <= 0f)
                {
                    WorldWeatherType next = PickNextWeather(_currentWeather);
                    SetWeather(next, durationOverride: null, announce: true);
                }
            }

            if (_currentWeather == WorldWeatherType.SunShower)
            {
                _umbrellaSyncTimer -= simDt;
                if (_umbrellaSyncTimer <= 0f)
                {
                    _umbrellaSyncTimer = 0.6f;
                    SyncLotusUmbrellas();
                }

                _rainQuipTimer -= simDt;
                if (_rainQuipTimer <= 0f)
                {
                    _rainQuipTimer = 11f;
                    PopWeatherQuip("顶着大荷叶躲太阳小雨~", BubbleIcon.Sparkle, BubbleTone.Happy);
                }
            }
            else if (_currentWeather == WorldWeatherType.PlayfulWind)
            {
                SpinWaterwheels(simDt);
                _windGustTimer -= simDt;
                if (_windGustTimer <= 0f)
                {
                    _windGustTimer = config != null ? Mathf.Max(3.5f, config.windGustIntervalSeconds) : 7.5f;
                    TriggerWindGustNow(maxAffected: 3);
                }
            }
        }

        public void SetWeather(WorldWeatherType newWeather, float? durationOverride = null, bool announce = true)
        {
            if (!_initialized) Initialize(config);
            WorldWeatherType oldWeather = _currentWeather;
            _currentWeather = newWeather;

            float minDur = config != null ? config.weatherDurationMin : 95f;
            float maxDur = config != null ? config.weatherDurationMax : 150f;
            _weatherRemainingSeconds = durationOverride.HasValue
                ? Mathf.Max(5f, durationOverride.Value)
                : Random.Range(minDur, Mathf.Max(minDur, maxDur));

            if (newWeather == WorldWeatherType.PlayfulWind)
            {
                _windGustTimer = 1.6f;
                RefreshWaterwheels();
            }

            ApplyWeatherVisualsImmediate();

            if (oldWeather != newWeather)
            {
                EventBus.Publish(new WeatherChangedEvent(oldWeather, newWeather));
                if (announce)
                {
                    string msg = $"天气变化：{GetWeatherDisplayName(newWeather)} · {GetWeatherEffectSummary(newWeather)}";
                    EventBus.Publish(new EconomyActionFeedbackEvent(msg, false, Vector3.zero, false));
                }
            }
        }

        public void RestoreWeatherState(WorldWeatherType weather, float remainingSeconds, float? windGustTimer = null)
        {
            if (!_initialized) Initialize(config);
            WorldWeatherType old = _currentWeather;
            _currentWeather = weather;
            _weatherRemainingSeconds = Mathf.Max(0.01f, remainingSeconds);
            if (windGustTimer.HasValue)
            {
                _windGustTimer = Mathf.Max(0.05f, windGustTimer.Value);
            }
            ApplyWeatherVisualsImmediate();
            if (old != weather)
            {
                EventBus.Publish(new WeatherChangedEvent(old, weather));
            }
        }

        /// <summary>Immediately triggers a safe playful wind gust on outdoor Tuanzis.</summary>
        public int TriggerWindGustNow(int maxAffected = 4)
        {
            if (!_initialized) Initialize(config);
            if (workforce == null) workforce = FindObjectOfType<TownWorkforceCoordinator>();
            if (workforce == null) return 0;

            var workers = workforce.Workers;
            if (workers == null || workers.Count == 0) return 0;

            float angleDeg = (_windGustCounter++ * 47f) % 360f;
            Vector3 windDir = new Vector3(Mathf.Cos(angleDeg * Mathf.Deg2Rad), 0f, Mathf.Sin(angleDeg * Mathf.Deg2Rad)).normalized;
            float dur = config != null ? config.windTumbleDurationSeconds : 2.1f;
            float spd = config != null ? config.windTumbleSpeed : 4.2f;

            // Prefer road/walking/idle Tuanzis first, then any outdoor non-grabbed Tuanzi
            var candidates = new List<TuanziAIController>(workers.Count);
            for (int i = 0; i < workers.Count; i++)
            {
                var w = workers[i];
                if (w == null || !w.gameObject.activeInHierarchy) continue;
                if (w.CurrentState == TuanziAIState.GrabbedInterrupted || w.IsWindTumbling) continue;
                candidates.Add(w);
            }

            candidates.Sort((a, b) =>
            {
                int scoreA = (a.IsOnRoad ? 0 : 1) * 10 + (a.CurrentState == TuanziAIState.Working ? 2 : 0);
                int scoreB = (b.IsOnRoad ? 0 : 1) * 10 + (b.CurrentState == TuanziAIState.Working ? 2 : 0);
                return scoreA.CompareTo(scoreB);
            });

            int triggered = 0;
            int limit = Mathf.Clamp(maxAffected, 1, candidates.Count);
            for (int i = 0; i < limit; i++)
            {
                var w = candidates[i];
                Vector3 variedDir = Quaternion.Euler(0f, Random.Range(-18f, 18f), 0f) * windDir;
                if (w.TriggerWindTumble(variedDir, dur, spd, i % 2 == 0 ? "呜哇~ 大风把团子吹得骨碌碌滚!" : "停不下来啦~ 滚成小汤圆啦!"))
                {
                    triggered++;
                    TotalWindTumblesTriggered++;
                }
            }

            return triggered;
        }

        public float GetWeatherProductionSpeedMultiplier(string buildingId)
        {
            if (string.IsNullOrEmpty(buildingId)) return 1f;
            if (_currentWeather == WorldWeatherType.SunShower && IsFarmOrOrchard(buildingId))
            {
                return config != null ? Mathf.Max(1f, config.sunShowerFarmSpeedMultiplier) : 1.50f;
            }
            if (_currentWeather == WorldWeatherType.PlayfulWind && IsWorkshopOrMill(buildingId))
            {
                return config != null ? Mathf.Max(1f, config.playfulWindWorkshopSpeedMultiplier) : 1.35f;
            }
            return 1f;
        }

        public static bool IsFarmOrOrchard(string buildingId)
        {
            return buildingId == "B_WheatFarm" || buildingId == "B_StrawberryOrchard";
        }

        public static bool IsWorkshopOrMill(string buildingId)
        {
            return buildingId == "B_CozyBakery" ||
                   buildingId == "B_MaterialWorkshop" ||
                   buildingId == "B_CraftWorkshop" ||
                   buildingId == "B_MilkTeaShop" ||
                   buildingId == "B_WarmCanteen";
        }

        public void SyncLotusUmbrellas()
        {
            if (_currentWeather != WorldWeatherType.SunShower)
            {
                ClearAllUmbrellas();
                return;
            }

            if (workforce == null) workforce = FindObjectOfType<TownWorkforceCoordinator>();
            var workers = workforce != null ? workforce.Workers : null;
            var activeIds = new HashSet<int>();

            if (workers != null)
            {
                for (int i = 0; i < workers.Count; i++)
                {
                    var w = workers[i];
                    if (w == null || !w.gameObject.activeInHierarchy) continue;
                    int id = w.GetInstanceID();
                    bool shouldShow = w.CurrentState != TuanziAIState.GrabbedInterrupted;
                    if (!shouldShow) continue;

                    activeIds.Add(id);
                    if (_lotusUmbrellas.TryGetValue(id, out var existing) && existing != null)
                    {
                        existing.SetActive(true);
                        continue;
                    }

                    Transform mount = ResolveUmbrellaSocket(w);
                    if (mount == null) continue;
                    var umbrella = WorldLoopProceduralVisuals.CreateLotusUmbrella(mount);
                    // Clean offset so the lotus leaf floats nicely above hats & default sprouts without clipping
                    umbrella.transform.localPosition = new Vector3(0f, 0.24f, 0f);
                    umbrella.transform.localRotation = Quaternion.identity;
                    _lotusUmbrellas[id] = umbrella;
                }
            }

            _pruneKeys.Clear();
            foreach (var kv in _lotusUmbrellas)
            {
                if (!activeIds.Contains(kv.Key) || kv.Value == null)
                {
                    _pruneKeys.Add(kv.Key);
                }
            }

            for (int i = 0; i < _pruneKeys.Count; i++)
            {
                int key = _pruneKeys[i];
                if (_lotusUmbrellas.TryGetValue(key, out var obj) && obj != null)
                {
                    DestroySafe(obj);
                }
                _lotusUmbrellas.Remove(key);
            }
        }

        private static Transform ResolveUmbrellaSocket(TuanziAIController worker)
        {
            if (worker == null) return null;
            var facade = worker.VisualFacade;
            if (facade != null && facade.SocketRig != null)
            {
                facade.SocketRig.AutoBindSockets();
                if (facade.SocketRig.SocketHead != null) return facade.SocketRig.SocketHead;
                if (facade.SocketRig.SocketSprout != null) return facade.SocketRig.SocketSprout;
            }
            return worker.transform;
        }

        private void ClearAllUmbrellas()
        {
            foreach (var kv in _lotusUmbrellas)
            {
                if (kv.Value != null) DestroySafe(kv.Value);
            }
            _lotusUmbrellas.Clear();
        }

        private void ApplyWeatherVisualsImmediate()
        {
            EnsureParticleSystems();

            bool rain = _currentWeather == WorldWeatherType.SunShower;
            bool wind = _currentWeather == WorldWeatherType.PlayfulWind;

            if (_rainParticles != null)
            {
                if (rain)
                {
                    if (!_rainParticles.isPlaying) _rainParticles.Play();
                    _rainParticles.Simulate(0.6f, true, false);
                    _rainParticles.Play();
                }
                else
                {
                    _rainParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }

            if (_windParticles != null)
            {
                if (wind)
                {
                    if (!_windParticles.isPlaying) _windParticles.Play();
                    _windParticles.Simulate(0.6f, true, false);
                    _windParticles.Play();
                }
                else
                {
                    _windParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }

            Shader.SetGlobalFloat(RainId, rain ? 1f : 0f);
            Shader.SetGlobalFloat(WindBoostId, wind ? 2.65f : 1.0f);

            if (rain) SyncLotusUmbrellas();
            else ClearAllUmbrellas();
        }

        private void FollowActiveCamera()
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 forward = cam.transform.forward;
            float dist = cam.transform.position.y / Mathf.Max(0.22f, -forward.y);
            Vector3 target = cam.transform.position + forward * Mathf.Clamp(dist, 4f, 95f);
            if (_rainParticles != null)
            {
                _rainParticles.transform.position = new Vector3(target.x, 16f, target.z);
            }
            if (_windParticles != null)
            {
                _windParticles.transform.position = new Vector3(target.x - 28f, 3.2f, target.z);
            }
        }

        private void EnsureParticleSystems()
        {
            if (_rainParticles == null)
            {
                _rainParticles = WorldLoopProceduralVisuals.CreateRainSystem(transform);
            }
            if (_windParticles == null)
            {
                _windParticles = WorldLoopProceduralVisuals.CreateWindSystem(transform);
            }
        }

        private void RefreshWaterwheels()
        {
            _waterwheels.Clear();
            var all = FindObjectsOfType<Transform>();
            for (int i = 0; i < all.Length; i++)
            {
                var tr = all[i];
                if (tr != null && tr.name == "E_Prop_FarmWaterwheel")
                {
                    _waterwheels.Add(tr);
                }
            }
        }

        private void SpinWaterwheels(float simDt)
        {
            for (int i = _waterwheels.Count - 1; i >= 0; i--)
            {
                var wheel = _waterwheels[i];
                if (wheel == null)
                {
                    _waterwheels.RemoveAt(i);
                    continue;
                }
                wheel.Rotate(Vector3.up, 75f * simDt, Space.Self);
            }
        }

        private void PopWeatherQuip(string text, BubbleIcon icon, BubbleTone tone)
        {
            if (workforce == null || workforce.Workers == null || workforce.Workers.Count == 0) return;
            var worker = workforce.Workers[Random.Range(0, workforce.Workers.Count)];
            if (worker != null && worker.CurrentState != TuanziAIState.GrabbedInterrupted)
            {
                worker.ShowWorldQuip(text, icon, tone);
            }
        }

        private static WorldWeatherType PickNextWeather(WorldWeatherType current)
        {
            if (current == WorldWeatherType.Sunny)
            {
                return Random.value < 0.55f ? WorldWeatherType.SunShower : WorldWeatherType.PlayfulWind;
            }
            return Random.value < 0.65f
                ? WorldWeatherType.Sunny
                : (current == WorldWeatherType.SunShower ? WorldWeatherType.PlayfulWind : WorldWeatherType.SunShower);
        }

        private static void DestroySafe(GameObject go)
        {
            if (go == null) return;
            if (Application.isPlaying) Destroy(go);
            else DestroyImmediate(go);
        }
    }
}
