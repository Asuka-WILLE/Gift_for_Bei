using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.TuanziVisual;
using UnityEngine;
using UnityEngine.AI;

namespace TuanTuanTown.WorldLoop
{
    /// <summary>
    /// Five gentle, comedic random events with zero destructive penalties (GDD 5.2):
    /// 1. AfternoonSleepyWave (午后集体犯困潮)
    /// 2. LostCaravan (迷路商队)
    /// 3. BigAppetiteDay (团子大胃王日)
    /// 4. RainbowHarvestFestival (彩虹丰收节)
    /// 5. MysteriousVisitor (神秘隐藏团子来访)
    /// </summary>
    [DisallowMultipleComponent]
    public class RandomEventController : MonoBehaviour
    {
        public const string LostCaravanOrderId = "event_lost_caravan";

        private static readonly string[] VisitorNames = { "星芒旅团", "云朵怪盗", "铃兰漫游者", "彩虹帽团子" };
        private static readonly TuanziProfessionId[] VisitorHats =
        {
            TuanziProfessionId.Merchant,
            TuanziProfessionId.Scholar,
            TuanziProfessionId.Mayor,
            TuanziProfessionId.Artisan
        };

        [SerializeField] private WorldLoopConfigSO config;
        [SerializeField] private TownWorkforceCoordinator workforce;
        [SerializeField] private TownEconomyManager economy;
        [SerializeField] private TuanziAIController tuanziPrefab;
        [SerializeField] private Transform tuanziRoot;

        private readonly List<TuanziAIController> _sleepyWaveTargets = new List<TuanziAIController>();
        private readonly List<string> _sleepyWaveTargetIds = new List<string>();
        private WorldEventType _activeEvent = WorldEventType.None;
        private float _eventTimeRemaining;
        private float _eventDurationTotal;
        private float _nextAutoEventCooldown = 90f;
        private int _nextEventCursor;
        private bool _eventsBound;
        private bool _initialized;

        // Visuals / active event payloads
        private GameObject _doubleRainbowGo;
        private GameObject _caravanCartGo;
        private GameObject _eventPropGo;
        private GameObject _visitorGo;
        private GameObject _visitorHaloGo;
        private string _visitorName = string.Empty;
        private TuanziProfessionId _visitorHat = TuanziProfessionId.Merchant;
        private float _visitorBobPhase;
        private float _eventEffectPulseTimer;
        private int _visitorCounter;
        private bool _visitorGrabbed;
        private bool _visitorPendingPlazaRecruit;

        public WorldEventType ActiveEvent => _activeEvent;
        public float EventTimeRemaining => _eventTimeRemaining;
        public float EventDurationTotal => _eventDurationTotal;
        public float NextAutoEventCooldown => _nextAutoEventCooldown;
        public int NextEventCursor => _nextEventCursor;
        public bool HasActiveEvent => _activeEvent != WorldEventType.None;
        public bool HasActiveRainbow => _doubleRainbowGo != null && _doubleRainbowGo.activeInHierarchy;
        public bool HasActiveVisitor => _visitorGo != null && _visitorGo.activeInHierarchy;
        public GameObject ActiveVisitorObject => _visitorGo;
        public string ActiveVisitorName => _visitorName;
        public int SleepyWaveInitialCount { get; private set; }
        public int TotalEventsTriggered { get; private set; }
        public int TotalVisitorsRecruited { get; private set; }
        public int TotalLostCaravansCompleted { get; private set; }

        public float SatietyDrainMultiplier => _activeEvent == WorldEventType.BigAppetiteDay
            ? (config != null ? config.bigAppetiteSatietyDrainMultiplier : 2.0f)
            : 1.0f;

        public float WellFedWorkMultiplier => _activeEvent == WorldEventType.BigAppetiteDay
            ? (config != null ? config.bigAppetiteWellFedWorkMultiplier : 2.0f)
            : 1.0f;

        public bool LockMoodFull => _activeEvent == WorldEventType.RainbowHarvestFestival ||
                                      _activeEvent == WorldEventType.TuanziTugOfWar ||
                                      _activeEvent == WorldEventType.MeteorShowerWish;

        public float GetEventProductionSpeedMultiplier(string buildingId)
        {
            if (string.IsNullOrEmpty(buildingId)) return 1f;
            if (_activeEvent == WorldEventType.RainbowHarvestFestival && IsHarvestOrWorkshopBuilding(buildingId))
            {
                return config != null ? Mathf.Max(1f, config.rainbowFestivalProductionMultiplier) : 2.0f;
            }
            return WorldEventCatalogExtensions.GetProductionSpeedMultiplier(_activeEvent, buildingId);
        }

        public static bool IsHarvestOrWorkshopBuilding(string buildingId)
        {
            return buildingId == "B_WheatFarm" ||
                   buildingId == "B_StrawberryOrchard" ||
                   buildingId == "B_DairyRanch" ||
                   buildingId == "B_LumberCamp" ||
                   buildingId == "B_StoneQuarry" ||
                   buildingId == "B_CozyBakery" ||
                   buildingId == "B_MaterialWorkshop" ||
                   buildingId == "B_CraftWorkshop" ||
                   buildingId == "B_MilkTeaShop" ||
                   buildingId == "B_WarmCanteen";
        }

        public static string GetEventTitle(WorldEventType type)
        {
            switch (type)
            {
                case WorldEventType.AfternoonSleepyWave: return "午后集体犯困潮";
                case WorldEventType.LostCaravan: return "迷路旅行商队";
                case WorldEventType.BigAppetiteDay: return "团子大胃王日";
                case WorldEventType.RainbowHarvestFestival: return "彩虹丰收节";
                case WorldEventType.MysteriousVisitor: return "神秘隐藏团子来访";
                case WorldEventType.None: return "风平浪静";
                default:
                    string ext = WorldEventCatalogExtensions.GetTitle(type);
                    return string.IsNullOrEmpty(ext) ? "风平浪静" : ext;
            }
        }

        public static string GetEventDescription(WorldEventType type)
        {
            switch (type)
            {
                case WorldEventType.AfternoonSleepyWave: return "半数干活团子原地打盹啦！可拎起摇醒或用早操广播一键唤醒。";
                case WorldEventType.LostCaravan: return "迷路商队停在镇口，限时特惠单给予丰厚金币与额外爱心奖励！";
                case WorldEventType.BigAppetiteDay: return "全镇团子饱食消耗翻倍，但吃饱后干活效率翻倍（×2）！";
                case WorldEventType.RainbowHarvestFestival: return "天空挂出双彩虹！全镇心情锁满 100%，农田与工坊全线双倍产出！";
                case WorldEventType.MysteriousVisitor: return "戴着稀奇帽子的流浪团子逛进广场！抓去广场或点击喂食即可免费收编！";
                case WorldEventType.None: return string.Empty;
                default: return WorldEventCatalogExtensions.GetDescription(type);
            }
        }

        public void Initialize(
            WorldLoopConfigSO loopConfig,
            TownWorkforceCoordinator coordinator,
            TownEconomyManager economyManager,
            TuanziAIController prefab,
            Transform residentsRoot)
        {
            if (loopConfig != null) config = loopConfig;
            if (coordinator != null) workforce = coordinator;
            else if (workforce == null) workforce = FindObjectOfType<TownWorkforceCoordinator>();
            if (economyManager != null) economy = economyManager;
            else if (economy == null) economy = FindObjectOfType<TownEconomyManager>();
            if (prefab != null) tuanziPrefab = prefab;
            if (residentsRoot != null) tuanziRoot = residentsRoot;

            if (!_initialized)
            {
                _initialized = true;
                _nextAutoEventCooldown = config != null ? config.eventCooldownMin : 120f;
            }

            BindEvents();
        }

        private void OnEnable()
        {
            if (_initialized) BindEvents();
        }

        private void OnDisable()
        {
            UnbindEvents();
            CleanupForShutdown();
        }

        private void OnDestroy()
        {
            UnbindEvents();
            CleanupForShutdown();
        }

        public void CleanupForShutdown()
        {
            if (_activeEvent == WorldEventType.LostCaravan && economy != null)
            {
                economy.RemoveSpecialCaravanOrder(LostCaravanOrderId);
            }
            CleanupAllEventVisuals();
            _sleepyWaveTargets.Clear();
            _sleepyWaveTargetIds.Clear();
            _visitorGrabbed = false;
            _visitorPendingPlazaRecruit = false;
        }

        private void BindEvents()
        {
            if (_eventsBound) return;
            _eventsBound = true;
            EventBus.Subscribe<CaravanOrderFulfilledEvent>(OnCaravanOrderFulfilled);
            EventBus.Subscribe<TuanziGrabbedEvent>(OnTuanziGrabbed);
            EventBus.Subscribe<TuanziDroppedInZoneEvent>(OnTuanziDroppedInZone);
            EventBus.Subscribe<TuanziRecoveredEvent>(OnTuanziRecovered);
            EventBus.Subscribe<GameWillRestoreEvent>(OnGameWillRestore);
        }

        private void UnbindEvents()
        {
            if (!_eventsBound) return;
            _eventsBound = false;
            EventBus.Unsubscribe<CaravanOrderFulfilledEvent>(OnCaravanOrderFulfilled);
            EventBus.Unsubscribe<TuanziGrabbedEvent>(OnTuanziGrabbed);
            EventBus.Unsubscribe<TuanziDroppedInZoneEvent>(OnTuanziDroppedInZone);
            EventBus.Unsubscribe<TuanziRecoveredEvent>(OnTuanziRecovered);
            EventBus.Unsubscribe<GameWillRestoreEvent>(OnGameWillRestore);
        }

        /// <summary>Silently clears transient event visuals and unrecruited visitor BEFORE SaveLoadManager restores state (P0-02/P1-02).</summary>
        private void OnGameWillRestore(GameWillRestoreEvent _)
        {
            _activeEvent = WorldEventType.None;
            _eventTimeRemaining = 0f;
            _eventDurationTotal = 0f;
            _sleepyWaveTargets.Clear();
            _sleepyWaveTargetIds.Clear();
            SleepyWaveInitialCount = 0;
            _visitorGrabbed = false;
            _visitorPendingPlazaRecruit = false;
            CleanupAllEventVisuals();
        }

        public void StepSimulation(float simDt)
        {
            if (!_initialized) return;
            if (simDt <= 0f) return;

            if (_activeEvent == WorldEventType.None)
            {
                if (config == null || config.autoTriggerEvents)
                {
                    _nextAutoEventCooldown -= simDt;
                    if (_nextAutoEventCooldown <= 0f)
                    {
                        WorldEventType next = PickNextAutoEvent();
                        TriggerEvent(next, announce: true);
                    }
                }
                return;
            }

            _eventTimeRemaining = Mathf.Max(0f, _eventTimeRemaining - simDt);

            if (_activeEvent == WorldEventType.AfternoonSleepyWave)
            {
                if (AreAllSleepyTargetsAwake())
                {
                    EndActiveEvent(completedByPlayer: true, summary: "犯困团子全被叫醒啦！大家元气满满继续开工~");
                    return;
                }
            }
            else if (_activeEvent == WorldEventType.LostCaravan)
            {
                // Keep event synchronized if the special caravan order expired on the economy side
                if (economy != null && !economy.HasCaravanOrder(LostCaravanOrderId))
                {
                    EndActiveEvent(completedByPlayer: false, summary: "迷路旅行商队踏上新旅程啦~");
                    return;
                }
            }
            else if (_activeEvent == WorldEventType.RainbowHarvestFestival)
            {
                EnsureMoodLockedFull();
            }
            else if (_activeEvent == WorldEventType.MysteriousVisitor && _visitorHaloGo != null)
            {
                _visitorBobPhase += simDt * 3.2f;
                _visitorHaloGo.transform.localPosition = new Vector3(0f, 1.44f + Mathf.Sin(_visitorBobPhase) * 0.09f, 0f);
                _visitorHaloGo.transform.Rotate(Vector3.up, 95f * simDt, Space.Self);
            }
            else if ((int)_activeEvent >= 6)
            {
                StepExtendedEventEffects(simDt);
            }

            if (_eventTimeRemaining <= 0f)
            {
                EndActiveEvent(completedByPlayer: false, summary: $"随机事件「{GetEventTitle(_activeEvent)}」圆满结束~");
            }
        }

        public bool TriggerEvent(WorldEventType type, bool announce = true, float? durationOverride = null)
        {
            if (type == WorldEventType.None)
            {
                EndActiveEvent(false, "已结束当前随机事件");
                return true;
            }

            if (_activeEvent != WorldEventType.None)
            {
                EndActiveEvent(false, null, silent: true);
            }

            _activeEvent = type;
            _eventDurationTotal = durationOverride ?? GetDefaultDuration(type);
            _eventTimeRemaining = _eventDurationTotal;
            TotalEventsTriggered++;

            switch (type)
            {
                case WorldEventType.AfternoonSleepyWave:
                    StartSleepyWave();
                    break;
                case WorldEventType.LostCaravan:
                    StartLostCaravan(_eventDurationTotal);
                    break;
                case WorldEventType.BigAppetiteDay:
                    StartBigAppetiteDay();
                    break;
                case WorldEventType.RainbowHarvestFestival:
                    StartRainbowHarvestFestival();
                    break;
                case WorldEventType.MysteriousVisitor:
                    StartMysteriousVisitor(null, null, null);
                    break;
                default:
                    if ((int)type >= 6) StartExtendedEvent(type);
                    break;
            }

            string title = GetEventTitle(type);
            string desc = GetEventDescription(type);
            EventBus.Publish(new WorldEventStartedEvent(type, title, desc, _eventDurationTotal));
            if (announce)
            {
                EventBus.Publish(new EconomyActionFeedbackEvent($"【随机事件】{title}：{desc}", false, Vector3.zero, false));
            }
            return true;
        }

        public void EndActiveEvent(bool completedByPlayer, string summary = null, bool silent = false)
        {
            if (_activeEvent == WorldEventType.None) return;

            WorldEventType ended = _activeEvent;
            _activeEvent = WorldEventType.None;
            _eventTimeRemaining = 0f;
            _eventDurationTotal = 0f;

            // P1-06: Gently wake only the sleepers put to sleep by AfternoonSleepyWave when the event exits
            if (ended == WorldEventType.AfternoonSleepyWave)
            {
                for (int i = 0; i < _sleepyWaveTargets.Count; i++)
                {
                    var w = _sleepyWaveTargets[i];
                    if (w != null && w.CurrentState == TuanziAIState.SlackSleep)
                    {
                        w.WakeFromSlackOrStrike("犯困潮过去啦，伸个懒腰继续干活~");
                    }
                }
            }

            _sleepyWaveTargets.Clear();
            _sleepyWaveTargetIds.Clear();
            SleepyWaveInitialCount = 0;
            _visitorGrabbed = false;
            _visitorPendingPlazaRecruit = false;

            if (ended == WorldEventType.LostCaravan && economy != null)
            {
                economy.RemoveSpecialCaravanOrder(LostCaravanOrderId);
            }

            CleanupAllEventVisuals();
            ResetAutoEventCooldown();

            if (!silent)
            {
                string title = GetEventTitle(ended);
                string finalSummary = string.IsNullOrEmpty(summary) ? $"事件「{title}」已结束" : summary;
                EventBus.Publish(new WorldEventEndedEvent(ended, title, completedByPlayer, finalSummary));
                EventBus.Publish(new EconomyActionFeedbackEvent(finalSummary, false, Vector3.zero, false));
            }
        }

        /// <summary>Recruits the active mysterious visitor for free by feeding a treat (consumes 1 bread if stocked, or free treat).</summary>
        public bool TryRecruitVisitorByFeeding(out string message)
        {
            if (_activeEvent != WorldEventType.MysteriousVisitor || _visitorGo == null)
            {
                message = "当前没有神秘隐藏团子在访。";
                return false;
            }

            // P1-10: Never race with M3 mid-air grab/throw physics
            if (_visitorGrabbed)
            {
                message = "请先等神秘团子落地站稳后再喂食哦~";
                return false;
            }

            string treatNote = "用爱心小点心招待了";
            if (economy != null && economy.GetAmount(TownResourceType.Bread) > 0)
            {
                economy.Inventory.TrySpend(TownResourceType.Bread, 1, "喂食神秘团子");
                treatNote = "用 1 份软绵面包招待了";
            }

            return ConvertVisitorIntoResident("Feed", treatNote, out message);
        }

        /// <summary>Shortcut to fulfill the active Lost Caravan special order directly from the event banner.</summary>
        public bool TryDeliverLostCaravanOrder(out string message)
        {
            if (_activeEvent != WorldEventType.LostCaravan || economy == null)
            {
                message = "当前没有迷路商队特惠订单。";
                return false;
            }

            return economy.TryFulfillOrder(LostCaravanOrderId, out _, out message);
        }

        public void ResetSchedulerDefaults()
        {
            EndActiveEvent(false, null, silent: true);
            TotalVisitorsRecruited = 0;
            TotalLostCaravansCompleted = 0;
            _nextEventCursor = 0;
            _visitorCounter = 0;
            _nextAutoEventCooldown = config != null ? config.eventCooldownMin : 120f;
        }

        public void CaptureSaveData(
            out int activeEvent,
            out float remainingSeconds,
            out float durationTotal,
            out float nextCooldown,
            out int nextCursor,
            out bool visitorActive,
            out Vector3 visitorPos,
            out string visitorName,
            out int visitorHat,
            out int totalVisitorsRecruited,
            out string[] sleepyTargetIds)
        {
            activeEvent = (int)_activeEvent;
            remainingSeconds = _eventTimeRemaining;
            durationTotal = _eventDurationTotal;
            nextCooldown = _nextAutoEventCooldown;
            nextCursor = _nextEventCursor;
            visitorActive = HasActiveVisitor;
            visitorPos = _visitorGo != null ? _visitorGo.transform.position : Vector3.zero;
            visitorName = _visitorName ?? string.Empty;
            visitorHat = (int)_visitorHat;
            totalVisitorsRecruited = TotalVisitorsRecruited;
            sleepyTargetIds = _sleepyWaveTargetIds.ToArray();
        }

        public void RestoreSaveData(
            WorldEventType savedEvent,
            float remainingSeconds,
            float durationTotal,
            float nextCooldown,
            int nextCursor,
            bool visitorActive,
            Vector3 visitorPos,
            string visitorName,
            int visitorHat,
            int totalVisitorsRecruited,
            string[] sleepyTargetIds)
        {
            // P1-02: Clear visuals/local state WITHOUT calling EndActiveEvent (so we NEVER delete the LostCaravan order just restored by M6!)
            CleanupAllEventVisuals();
            _sleepyWaveTargets.Clear();
            _sleepyWaveTargetIds.Clear();
            SleepyWaveInitialCount = 0;
            _visitorGrabbed = false;
            _visitorPendingPlazaRecruit = false;
            _activeEvent = WorldEventType.None;
            _eventTimeRemaining = 0f;
            _eventDurationTotal = 0f;

            TotalVisitorsRecruited = Mathf.Max(0, totalVisitorsRecruited);
            _nextEventCursor = Mathf.Max(0, nextCursor);
            _nextAutoEventCooldown = nextCooldown > 0f ? nextCooldown : (config != null ? config.eventCooldownMin : 120f);

            if (savedEvent == WorldEventType.None || remainingSeconds <= 0f)
            {
                return;
            }

            _activeEvent = savedEvent;
            _eventDurationTotal = durationTotal > 0f ? durationTotal : GetDefaultDuration(savedEvent);
            _eventTimeRemaining = Mathf.Max(0.01f, remainingSeconds);

            switch (savedEvent)
            {
                case WorldEventType.AfternoonSleepyWave:
                    RestoreSleepyWaveTargets(sleepyTargetIds);
                    break;
                case WorldEventType.LostCaravan:
                    // P1-02: Bind directly to the exact order restored by TownEconomyManager without altering/extending it!
                    if (economy != null && !economy.HasCaravanOrder(LostCaravanOrderId))
                    {
                        StartLostCaravan(_eventTimeRemaining);
                    }
                    else
                    {
                        SpawnCaravanCartVisual();
                    }
                    break;
                case WorldEventType.BigAppetiteDay:
                    break;
                case WorldEventType.RainbowHarvestFestival:
                    StartRainbowHarvestFestival();
                    break;
                case WorldEventType.MysteriousVisitor:
                    if (visitorActive)
                    {
                        TuanziProfessionId hat = Enum.IsDefined(typeof(TuanziProfessionId), visitorHat)
                            ? (TuanziProfessionId)visitorHat
                            : TuanziProfessionId.Merchant;
                        StartMysteriousVisitor(visitorPos, visitorName, hat);
                    }
                    break;
            }

            EventBus.Publish(new WorldEventStartedEvent(_activeEvent, GetEventTitle(_activeEvent), GetEventDescription(_activeEvent), _eventTimeRemaining));
        }

        // -------------------------------------------------------------------
        // Event Implementations
        // -------------------------------------------------------------------

        private void StartSleepyWave()
        {
            _sleepyWaveTargets.Clear();
            _sleepyWaveTargetIds.Clear();
            if (workforce == null) workforce = FindObjectOfType<TownWorkforceCoordinator>();
            if (workforce == null) return;

            var working = new List<TuanziAIController>();
            var others = new List<TuanziAIController>();
            for (int i = 0; i < workforce.Workers.Count; i++)
            {
                var w = workforce.Workers[i];
                if (w == null || w.IsTemporaryVisitor || !w.gameObject.activeInHierarchy || w.CurrentState == TuanziAIState.GrabbedInterrupted) continue;
                if (TownBuildingRegistry.IsAlive(w.AssignedBuilding)) working.Add(w);
                else others.Add(w);
            }

            var pool = working.Count > 0 ? working : others;
            int targetCount = pool.Count > 0 ? Mathf.Max(1, Mathf.CeilToInt(pool.Count * 0.5f)) : 0;
            for (int i = 0; i < targetCount; i++)
            {
                var w = pool[i];
                w.ForceSlackSleep("哈欠~ 午后犯困潮来袭 zzz");
                _sleepyWaveTargets.Add(w);
                _sleepyWaveTargetIds.Add(w.PersistentId);
            }
            SleepyWaveInitialCount = _sleepyWaveTargets.Count;
        }

        private void RestoreSleepyWaveTargets(string[] savedIds)
        {
            _sleepyWaveTargets.Clear();
            _sleepyWaveTargetIds.Clear();
            if (workforce == null) workforce = FindObjectOfType<TownWorkforceCoordinator>();
            if (workforce == null) return;

            var idSet = savedIds != null && savedIds.Length > 0
                ? new HashSet<string>(savedIds, StringComparer.Ordinal)
                : null;

            for (int i = 0; i < workforce.Workers.Count; i++)
            {
                var w = workforce.Workers[i];
                if (w == null || w.IsTemporaryVisitor) continue;
                if (idSet != null && idSet.Contains(w.PersistentId))
                {
                    if (w.CurrentState != TuanziAIState.SlackSleep) w.ForceSlackSleep("哈欠~ 午后犯困潮还在继续 zzz");
                    _sleepyWaveTargets.Add(w);
                    _sleepyWaveTargetIds.Add(w.PersistentId);
                }
                else if (idSet == null && w.CurrentState == TuanziAIState.SlackSleep)
                {
                    _sleepyWaveTargets.Add(w);
                    _sleepyWaveTargetIds.Add(w.PersistentId);
                }
            }
            SleepyWaveInitialCount = _sleepyWaveTargets.Count;
        }

        private bool AreAllSleepyTargetsAwake()
        {
            if (SleepyWaveInitialCount <= 0 || _sleepyWaveTargets.Count == 0) return false;
            for (int i = 0; i < _sleepyWaveTargets.Count; i++)
            {
                var w = _sleepyWaveTargets[i];
                // P1-06: Still pending while sleeping OR mid-grab before recovery finishes
                if (w != null && (w.CurrentState == TuanziAIState.SlackSleep || w.CurrentState == TuanziAIState.GrabbedInterrupted))
                {
                    return false;
                }
            }
            return true;
        }

        private void StartLostCaravan(float duration)
        {
            if (economy == null) economy = FindObjectOfType<TownEconomyManager>();
            if (economy != null)
            {
                int star = Mathf.Clamp(economy.CurrentStarLevel, 1, 3);
                ResourceAmount[] reqs = star >= 2
                    ? new[] { new ResourceAmount(TownResourceType.Wood, 4), new ResourceAmount(TownResourceType.Bread, 2) }
                    : new[] { new ResourceAmount(TownResourceType.Wood, 3), new ResourceAmount(TownResourceType.Wheat, 4) };
                int goldReward = 44 * star;
                int heartReward = 6 * star;
                economy.AddSpecialCaravanOrder(
                    LostCaravanOrderId,
                    "迷路胡萝卜商队特惠单",
                    "迷路胡萝卜商队",
                    reqs,
                    goldReward,
                    heartReward,
                    duration);
            }
            SpawnCaravanCartVisual();
        }

        private void SpawnCaravanCartVisual()
        {
            if (_caravanCartGo != null) DestroySafe(_caravanCartGo);
            Vector3 pos = ResolvePlazaSpot(new Vector3(4.5f, 0f, -5.5f));
            _caravanCartGo = WorldLoopProceduralVisuals.CreateCaravanMarker(transform, pos);
        }

        private void StartBigAppetiteDay()
        {
            if (workforce == null) workforce = FindObjectOfType<TownWorkforceCoordinator>();
            if (workforce == null) return;
            for (int i = 0; i < workforce.Workers.Count; i++)
            {
                var w = workforce.Workers[i];
                if (w == null || w.IsTemporaryVisitor) continue;
                if (i < 3) w.ShowWorldQuip("大胃王日！吃饱干活双倍效率!", BubbleIcon.Bread, BubbleTone.Happy);
            }
        }

        private void StartRainbowHarvestFestival()
        {
            if (_doubleRainbowGo != null) DestroySafe(_doubleRainbowGo);
            _doubleRainbowGo = WorldLoopProceduralVisuals.CreateDoubleRainbow(transform);
            EnsureMoodLockedFull();

            if (workforce != null)
            {
                for (int i = 0; i < workforce.Workers.Count; i++)
                {
                    var w = workforce.Workers[i];
                    if (w == null || w.IsTemporaryVisitor) continue;
                    if (w.CurrentState == TuanziAIState.PoutStrike) w.WakeFromSlackOrStrike("双彩虹太美啦！心情满分!");
                    else if (i < 3) w.ShowWorldQuip("快看双彩虹！丰收双倍产出啦~", BubbleIcon.Sparkle, BubbleTone.Happy);
                }
            }
        }

        private void EnsureMoodLockedFull()
        {
            if (workforce == null) return;
            for (int i = 0; i < workforce.Workers.Count; i++)
            {
                var w = workforce.Workers[i];
                if (w != null && !w.IsTemporaryVisitor && w.Needs != null)
                {
                    w.Needs.mood = 100f;
                }
            }
        }

        private void ResolveUnlockedWorldBounds(out Vector2 min, out Vector2 max)
        {
            var zones = TownZoneServiceRegistry.Current;
            if (zones != null)
            {
                Vector2 inset = Vector2.Min(Vector2.one * 0.6f, (zones.CurrentWorldMax - zones.CurrentWorldMin) * 0.5f);
                min = zones.CurrentWorldMin + inset;
                max = zones.CurrentWorldMax - inset;
                return;
            }
            min = new Vector2(-27.4f, -27.4f);
            max = new Vector2(27.4f, 27.4f);
        }

        private void StartMysteriousVisitor(Vector3? overridePos, string overrideName, TuanziProfessionId? overrideHat)
        {
            CleanupVisitorVisual();
            _visitorGrabbed = false;
            _visitorPendingPlazaRecruit = false;

            if (workforce == null) workforce = FindObjectOfType<TownWorkforceCoordinator>();
            ResolveUnlockedWorldBounds(out Vector2 boundsMin, out Vector2 boundsMax);
            Vector3 spawnPos = overridePos ?? ResolvePlazaSpot(new Vector3(-3.2f, 0f, -3.5f));
            if (TuanziAIController.TryFindNearestWalkablePosition(spawnPos, boundsMin, boundsMax, out Vector3 walkable))
            {
                spawnPos = walkable;
            }

            int pick = _visitorCounter++;
            _visitorName = string.IsNullOrEmpty(overrideName) ? VisitorNames[pick % VisitorNames.Length] : overrideName;
            _visitorHat = overrideHat ?? VisitorHats[pick % VisitorHats.Length];

            if (tuanziPrefab == null)
            {
                Debug.LogWarning("[RandomEventController] Missing tuanziPrefab; cannot spawn MysteriousVisitor.");
                return;
            }

            Transform parent = tuanziRoot != null ? tuanziRoot : transform;
            var ai = Instantiate(tuanziPrefab, spawnPos, Quaternion.Euler(0f, 180f, 0f), parent);
            // P0-02: Mark explicit temporary visitor identity so workforce/population/save strictly exclude it until recruited!
            ai.IsTemporaryVisitor = true;
            if (workforce != null) workforce.UnregisterWorker(ai);
            ai.UnbindEvents();
            ai.enabled = false;
            var agent = ai.GetComponent<NavMeshAgent>();
            if (agent != null) agent.enabled = false;

            _visitorGo = ai.gameObject;
            var facade = ai.GetComponent<TuanziVisualFacade>();
            if (facade != null)
            {
                facade.ConfigureAppearance(
                    _visitorName,
                    TuanziExpressionController.TuanziExpression.Happy,
                    TuanziExpressionController.CandyTintPreset.LavenderMochi,
                    TuanziVisualFacade.TuanziAnimState.Idle,
                    0f);
            }

            var wardrobe = ai.GetComponent<TuanziWardrobe>();
            if (wardrobe != null)
            {
                wardrobe.EnsureInitialized(facade, workforce != null ? workforce.ProfessionCatalog : null);
                wardrobe.EquipProfession(_visitorHat, forceRefresh: true);
                wardrobe.EquipPlant(TuanziPlantId.Daisy, forceRefresh: true);
            }

            _visitorHaloGo = WorldLoopProceduralVisuals.CreateVisitorSparkleHalo(_visitorGo.transform);

            var bubble = ai.GetComponent<TuanziMoodBubble3D>();
            if (bubble == null) bubble = _visitorGo.AddComponent<TuanziMoodBubble3D>();
            bubble.ShowQuip("神秘旅人来访！抓进广场或点喂食免费收编~", BubbleIcon.Sparkle, BubbleTone.Happy, 12f);
        }

        private void OnCaravanOrderFulfilled(CaravanOrderFulfilledEvent evt)
        {
            if (_activeEvent == WorldEventType.LostCaravan && evt.OrderId == LostCaravanOrderId)
            {
                TotalLostCaravansCompleted++;
                EndActiveEvent(
                    completedByPlayer: true,
                    summary: $"成功交付迷路商队特惠单！获得 +{evt.GoldReward} 金币、+{evt.HeartReward} 快乐爱心！");
            }
        }

        private void OnTuanziGrabbed(TuanziGrabbedEvent evt)
        {
            if (_visitorGo != null && evt.TuanziObject == _visitorGo)
            {
                _visitorGrabbed = true;
                _visitorPendingPlazaRecruit = false;
            }
        }

        private void OnTuanziDroppedInZone(TuanziDroppedInZoneEvent evt)
        {
            if (_activeEvent != WorldEventType.MysteriousVisitor || _visitorGo == null) return;
            if (evt.TuanziObject != _visitorGo) return;

            bool isPlaza = false;
            if (evt.Zone is BuildingDropZone bdz && TownBuildingRegistry.IsAlive(bdz.Building) && bdz.Building.BuildingId == "B_TownPlaza")
            {
                isPlaza = true;
            }
            else if (evt.Zone != null && evt.Zone.ZoneId != null && evt.Zone.ZoneId.Contains("TownPlaza"))
            {
                isPlaza = true;
            }

            if (!isPlaza) return;

            // P1-10: During real M3 grab/throw flight, wait for TuanziRecoveredEvent so M3 bounce/dizzy/getup finishes cleanly!
            if (_visitorGrabbed)
            {
                _visitorPendingPlazaRecruit = true;
            }
            else
            {
                ConvertVisitorIntoResident("GrabToPlaza", "把神秘旅人抱进了镇长广场，成功免费收编", out _);
            }
        }

        private void OnTuanziRecovered(TuanziRecoveredEvent evt)
        {
            if (evt.FromSaveRestore || _visitorGo == null || evt.TuanziObject != _visitorGo) return;
            _visitorGrabbed = false;
            if (_activeEvent == WorldEventType.MysteriousVisitor && _visitorPendingPlazaRecruit)
            {
                _visitorPendingPlazaRecruit = false;
                ConvertVisitorIntoResident("GrabToPlaza", "把神秘旅人抱进了镇长广场，成功免费收编", out _);
            }
        }

        private bool ConvertVisitorIntoResident(string method, string prefix, out string message)
        {
            if (_visitorGo == null)
            {
                message = "神秘团子已经离开了。";
                return false;
            }

            GameObject go = _visitorGo;
            string recruitedName = _visitorName;
            TuanziProfessionId recruitedHat = _visitorHat;
            _visitorGo = null; // Detach so EndActiveEvent won't destroy the newly recruited resident!
            _visitorGrabbed = false;
            _visitorPendingPlazaRecruit = false;

            if (_visitorHaloGo != null)
            {
                DestroySafe(_visitorHaloGo);
                _visitorHaloGo = null;
            }

            ResolveUnlockedWorldBounds(out Vector2 boundsMin, out Vector2 boundsMax);
            var ai = go.GetComponent<TuanziAIController>();
            var agent = go.GetComponent<NavMeshAgent>();
            if (TuanziAIController.TryFindNearestWalkablePosition(go.transform.position, boundsMin, boundsMax, out Vector3 safePos))
            {
                go.transform.position = safePos;
            }
            if (agent != null)
            {
                agent.enabled = true;
                if (agent.isOnNavMesh) agent.Warp(go.transform.position);
            }

            if (ai != null)
            {
                // P0-02: Single atomic flip from temporary visitor to permanent resident
                ai.IsTemporaryVisitor = false;
                ai.enabled = true;
                ai.EnsureInitialized(workforce != null ? workforce.ProfessionCatalog : null,
                                     workforce != null ? workforce.NeedsConfig : null,
                                     workforce);
                ai.SetProfession(recruitedHat, null, showBubble: false, assignmentSource: "MysteriousVisitor");
                ai.SetPlant(TuanziPlantId.Daisy);
                ai.SimulationSpeedMultiplier = economy != null ? economy.SimulationSpeedMultiplier : 1f;
                ai.BindEvents();
                ai.CheerUpAndRestoreNeeds();
                ai.ShowWorldQuip("太开心啦！以后我也住团团镇啦~", BubbleIcon.Sparkle, BubbleTone.Happy);
                if (workforce != null)
                {
                    workforce.RegisterWorker(ai);
                    workforce.RecruitCounter++;
                }
            }

            TotalVisitorsRecruited++;
            if (economy != null) economy.RefreshDerived();
            EventBus.Publish(new MysteriousVisitorRecruitedEvent(recruitedName, method, go));

            message = $"{prefix}「{recruitedName}」加入小镇！";
            EndActiveEvent(completedByPlayer: true, summary: message);
            return true;
        }

        private Vector3 ResolvePlazaSpot(Vector3 fallbackOffset)
        {
            ITownBuilding plaza = workforce != null
                ? workforce.FindNearestBuilding(Vector3.zero, "B_TownPlaza", null, requireConstructed: false)
                : null;
            if (TownBuildingRegistry.IsAlive(plaza))
            {
                return plaza.EntranceWorldPosition + new Vector3(fallbackOffset.x * 0.55f, 0f, -1.8f);
            }
            return fallbackOffset;
        }

        private float _tornadoPulse;
        private bool _tornadoVisible;

        internal void UpdateTornado(WeatherController weather, float dt)
        {
            if (_activeEvent != WorldEventType.Tornado)
            {
                if (_tornadoVisible) weather.SetTornado(Vector3.zero, 0);
                _tornadoVisible = false;
                _tornadoPulse = 0;
                return;
            }

            _tornadoVisible = true;
            float t = 1 - _eventTimeRemaining / Mathf.Max(.01f, _eventDurationTotal);
            float strength = Mathf.SmoothStep(0, 1, Mathf.Min(t, 1-t) * 6);
            var center = ResolvePlazaSpot(Vector3.zero) + new Vector3(12*t-6, 0, -3.5f+1.6f*Mathf.Sin(t*6.28f));
            weather.SetTornado(center, strength);
            _tornadoPulse -= dt;
            if (_tornadoPulse > 0 || strength < .5f || workforce == null) return;
            _tornadoPulse = 1.8f;
            foreach (var worker in workforce.Workers)
            {
                if (worker == null || !worker.isActiveAndEnabled || worker.IsWindTumbling ||
                    worker.IsRecoveringFromWind || worker.IsInsideOrTransitioningInterior || worker.OnOuting || worker.IsSoakingInOnsen ||
                    worker.CurrentState == TuanziAIState.GrabbedInterrupted || worker.CurrentState == TuanziAIState.Working) continue;
                var offset = worker.transform.position - center;
                if (offset.sqrMagnitude > 10 || offset.sqrMagnitude < .01f) continue;
                worker.TriggerWindTumble(Vector3.Cross(offset, Vector3.up).normalized, 1.2f, 2.5f, "跟着落叶转一圈~");
            }
        }

        private float GetDefaultDuration(WorldEventType type)
        {
            if (config == null) return 60f;
            switch (type)
            {
                case WorldEventType.AfternoonSleepyWave: return Mathf.Max(15f, config.sleepyWaveDuration);
                case WorldEventType.LostCaravan: return Mathf.Max(20f, config.lostCaravanDuration);
                case WorldEventType.BigAppetiteDay: return Mathf.Max(20f, config.bigAppetiteDuration);
                case WorldEventType.RainbowHarvestFestival: return Mathf.Max(20f, config.rainbowFestivalDuration);
                case WorldEventType.MysteriousVisitor: return Mathf.Max(20f, config.mysteriousVisitorDuration);
                default: return WorldEventCatalogExtensions.GetDefaultDuration(type);
            }
        }

        private WorldEventType PickNextAutoEvent()
        {
            WorldEventType[] order =
            {
                WorldEventType.AfternoonSleepyWave,
                WorldEventType.HarvestMarket,
                WorldEventType.LostCaravan,
                WorldEventType.MilkTeaBogo,
                WorldEventType.BigAppetiteDay,
                WorldEventType.SakuraPetalsDrift,
                WorldEventType.RainbowHarvestFestival,
                WorldEventType.KiteWindDay,
                WorldEventType.MysteriousVisitor,
                WorldEventType.MeteorShowerWish,
                WorldEventType.TuanziTugOfWar,
                WorldEventType.FoodCriticVisit,
                WorldEventType.GoldenSunbeam,
                WorldEventType.BlindBoxCraze,
                WorldEventType.OnsenFreePass,
                WorldEventType.FireflyEvening,
                WorldEventType.BakerMidnightOven,
                WorldEventType.MochiVolleyContest,
                WorldEventType.WoodFair,
                WorldEventType.GemRush,
                WorldEventType.BuilderRelay,
                WorldEventType.SoupNight,
                WorldEventType.GlassDay,
                WorldEventType.BerrySwap,
                WorldEventType.Tornado
            };
            // A saved cursor reproduces a shuffled season without touching Unity's global RNG.
            var rng = new System.Random(7919 + _nextEventCursor / order.Length);
            for (int i = order.Length - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var temp = order[i];
                order[i] = order[j];
                order[j] = temp;
            }
            WorldEventType chosen = order[_nextEventCursor % order.Length];
            _nextEventCursor++;
            return chosen;
        }

        private void StartExtendedEvent(WorldEventType type)
        {
            _eventEffectPulseTimer = 1.5f;
            Vector3 plaza = ResolvePlazaSpot(Vector3.zero);
            if (_eventPropGo != null) { DestroySafe(_eventPropGo); _eventPropGo = null; }

            switch (type)
            {
                case WorldEventType.MeteorShowerWish:
                    EnsureMoodLockedFull();
                    EventBus.Publish(new TownSpecialPlayVfxEvent("Confetti", plaza + Vector3.up * 4.5f, 16));
                    if (economy != null) economy.Inventory.Add(TownResourceType.HappyHeart, 5, "流星雨许愿");
                    PopEventQuips("流星来啦! 快闭眼许愿!", BubbleIcon.Sparkle);
                    break;
                case WorldEventType.MilkTeaBogo:
                    EventBus.Publish(new TownSpecialPlayVfxEvent("Note", plaza + Vector3.up * 1.4f, 10));
                    PopEventQuips("奶茶买一送一! 冲鸭~", BubbleIcon.Sparkle);
                    break;
                case WorldEventType.KiteWindDay:
                    _eventPropGo = CreateFloatingKiteProp(plaza + new Vector3(-2.5f, 6.2f, 2f));
                    PopEventQuips("风筝飞高高! 抓稳别被吹飞!", BubbleIcon.RoadBoost);
                    break;
                case WorldEventType.FoodCriticVisit:
                    _eventPropGo = CreateGoldenBannerProp(plaza + new Vector3(1.5f, 0f, -1f), new Color(1f, 0.80f, 0.25f, 1f));
                    if (economy != null) economy.Inventory.Add(TownResourceType.Gold, 45, "美食评论家打赏");
                    PopEventQuips("听说有美食评论家来微服私访!", BubbleIcon.Bread);
                    break;
                case WorldEventType.TuanziTugOfWar:
                    EnsureMoodLockedFull();
                    _eventPropGo = CreateTugOfWarRopeProp(plaza);
                    EventBus.Publish(new TownSpecialPlayVfxEvent("Confetti", plaza + Vector3.up * 1.6f, 14));
                    if (economy != null) economy.Inventory.Add(TownResourceType.HappyHeart, 4, "拔河赛欢呼");
                    PopEventQuips("嘿咻嘿咻! 团子拔河加油!", BubbleIcon.Work);
                    break;
                case WorldEventType.SakuraPetalsDrift:
                    EventBus.Publish(new TownSpecialPlayVfxEvent("Heart", plaza + Vector3.up * 2.2f, 12));
                    PopEventQuips("哇~ 樱花瓣落到芽芽上啦!", BubbleIcon.Sparkle);
                    break;
                case WorldEventType.FireflyEvening:
                    EventBus.Publish(new TownSpecialPlayVfxEvent("Note", plaza + Vector3.up * 2.0f, 12));
                    PopEventQuips("萤火虫一闪一闪像小星星~", BubbleIcon.Sparkle);
                    break;
                case WorldEventType.HarvestMarket:
                    if (economy != null) economy.Inventory.Add(TownResourceType.Gold, 30, "丰收集市开幕礼");
                    _eventPropGo = CreateGoldenBannerProp(plaza + new Vector3(-1.5f, 0f, -1f), new Color(0.95f, 0.56f, 0.24f, 1f));
                    PopEventQuips("丰收集市开张啦! 超热闹~", BubbleIcon.Sparkle);
                    break;
                case WorldEventType.OnsenFreePass:
                    EventBus.Publish(new TownSpecialPlayVfxEvent("SteamBubble", plaza + Vector3.up * 1.2f, 14));
                    PopEventQuips("今天温泉免票! 冲去泡汤啦~", BubbleIcon.Sleep);
                    break;
                case WorldEventType.WoodFair:
                    EventBus.Publish(new TownSpecialPlayVfxEvent("Note", plaza + Vector3.up * 2, 12));
                    PopEventQuips("木屑像雪花一样飞！", BubbleIcon.Sparkle);
                    break;
                case WorldEventType.GemRush:
                    EventBus.Publish(new TownSpecialPlayVfxEvent("Confetti", plaza + Vector3.up * 2, 12));
                    PopEventQuips("这块石头像星星！", BubbleIcon.Sparkle);
                    break;
                case WorldEventType.BuilderRelay:
                    EventBus.Publish(new TownSpecialPlayVfxEvent("CheerRing", plaza + Vector3.up * 2, 12));
                    PopEventQuips("下一块，接稳喽！", BubbleIcon.Sparkle);
                    break;
                case WorldEventType.SoupNight:
                    EventBus.Publish(new TownSpecialPlayVfxEvent("SteamBubble", plaza + Vector3.up * 2, 12));
                    PopEventQuips("给你多舀一颗丸子～", BubbleIcon.Sparkle);
                    break;
                case WorldEventType.GlassDay:
                    EventBus.Publish(new TownSpecialPlayVfxEvent("Heart", plaza + Vector3.up * 2, 12));
                    PopEventQuips("帮我找一块湖蓝色！", BubbleIcon.Sparkle);
                    break;
                case WorldEventType.BerrySwap:
                    EventBus.Publish(new TownSpecialPlayVfxEvent("Confetti", plaza + Vector3.up * 2, 12));
                    PopEventQuips("用大草莓换你的心形莓！", BubbleIcon.Sparkle);
                    break;
                case WorldEventType.MochiVolleyContest:
                    EventBus.Publish(new TownSpecialPlayVfxEvent("Confetti", plaza + Vector3.up * 2.2f, 12));
                    PopEventQuips("广场弹弹乐开赛! 接住小球!", BubbleIcon.Sparkle);
                    break;
                default:
                    EventBus.Publish(new TownSpecialPlayVfxEvent("CheerRing", plaza + Vector3.up * 1.2f, 10));
                    PopEventQuips($"「{GetEventTitle(type)}」开始啦~", BubbleIcon.Sparkle);
                    break;
            }
        }

        private void StepExtendedEventEffects(float simDt)
        {
            _eventEffectPulseTimer -= simDt;
            if (_eventPropGo != null)
            {
                _visitorBobPhase += simDt * 2.4f;
                if (_activeEvent == WorldEventType.KiteWindDay)
                {
                    _eventPropGo.transform.position += new Vector3(Mathf.Sin(_visitorBobPhase) * 0.6f, Mathf.Cos(_visitorBobPhase * 1.5f) * 0.25f, 0f) * simDt;
                    _eventPropGo.transform.rotation = Quaternion.Euler(10f, _visitorBobPhase * 18f, Mathf.Sin(_visitorBobPhase) * 14f);
                }
                else if (_activeEvent == WorldEventType.TuanziTugOfWar)
                {
                    _eventPropGo.transform.position += new Vector3(Mathf.Sin(_visitorBobPhase * 4f) * 0.45f, 0f, 0f) * simDt;
                }
            }

            if (_eventEffectPulseTimer > 0f) return;
            _eventEffectPulseTimer = 4.5f;
            Vector3 plaza = ResolvePlazaSpot(Vector3.zero);
            if (_activeEvent == WorldEventType.SakuraPetalsDrift || _activeEvent == WorldEventType.FireflyEvening)
            {
                if (workforce != null)
                {
                    for (int i = 0; i < workforce.Workers.Count; i++)
                    {
                        var w = workforce.Workers[i];
                        if (w != null && !w.IsTemporaryVisitor && w.Needs != null)
                            w.Needs.mood = Mathf.Min(100f, w.Needs.mood + 6f);
                    }
                }
                EventBus.Publish(new TownSpecialPlayVfxEvent(_activeEvent == WorldEventType.SakuraPetalsDrift ? "Heart" : "Note", plaza + Vector3.up * 2.6f, 6));
            }
            else if (_activeEvent == WorldEventType.OnsenFreePass && workforce != null)
            {
                for (int i = 0; i < workforce.Workers.Count; i++)
                {
                    var w = workforce.Workers[i];
                    if (w != null && !w.IsTemporaryVisitor && w.Needs != null)
                    {
                        w.Needs.stamina = Mathf.Min(100f, w.Needs.stamina + 8f);
                        w.Needs.mood = Mathf.Min(100f, w.Needs.mood + 5f);
                    }
                }
            }
            else if (_activeEvent == WorldEventType.MeteorShowerWish)
            {
                EnsureMoodLockedFull();
                EventBus.Publish(new TownSpecialPlayVfxEvent("Confetti", plaza + Vector3.up * 4.8f, 6));
            }
            else if (_activeEvent == WorldEventType.TuanziTugOfWar)
            {
                EnsureMoodLockedFull();
            }
        }

        private void PopEventQuips(string line, BubbleIcon icon)
        {
            if (workforce == null) return;
            int shown = 0;
            for (int i = 0; i < workforce.Workers.Count && shown < 2; i++)
            {
                var w = workforce.Workers[i];
                if (w != null && !w.IsTemporaryVisitor)
                {
                    w.ShowWorldQuip(line, icon, BubbleTone.Happy);
                    shown++;
                }
            }
        }

        private GameObject CreateFloatingKiteProp(Vector3 pos)
        {
            var root = new GameObject("_Event_Kite");
            root.transform.SetParent(transform, false);
            root.transform.position = pos;
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(1.1f, 0.08f, 1.1f);
            body.transform.localRotation = Quaternion.Euler(25f, 45f, 0f);
            StripColAndTint(body, new Color(1f, 0.56f, 0.68f, 1f));
            var tail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tail.transform.SetParent(root.transform, false);
            tail.transform.localPosition = new Vector3(0f, -0.9f, -0.9f);
            tail.transform.localScale = new Vector3(0.12f, 0.06f, 1.6f);
            StripColAndTint(tail, new Color(1f, 0.88f, 0.36f, 1f));
            return root;
        }

        private GameObject CreateTugOfWarRopeProp(Vector3 plaza)
        {
            var root = new GameObject("_Event_TugOfWar");
            root.transform.SetParent(transform, false);
            root.transform.position = plaza + Vector3.up * 0.42f;
            var rope = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rope.transform.SetParent(root.transform, false);
            rope.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            rope.transform.localScale = new Vector3(0.10f, 2.2f, 0.10f);
            StripColAndTint(rope, new Color(0.84f, 0.65f, 0.38f, 1f));
            var ribbon = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ribbon.transform.SetParent(root.transform, false);
            ribbon.transform.localScale = new Vector3(0.18f, 0.42f, 0.12f);
            StripColAndTint(ribbon, new Color(1f, 0.38f, 0.44f, 1f));
            return root;
        }

        private GameObject CreateGoldenBannerProp(Vector3 pos, Color color)
        {
            var root = new GameObject("_Event_Banner");
            root.transform.SetParent(transform, false);
            root.transform.position = pos;
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.transform.SetParent(root.transform, false);
            pole.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            pole.transform.localScale = new Vector3(0.10f, 1.2f, 0.10f);
            StripColAndTint(pole, new Color(0.62f, 0.44f, 0.28f, 1f));
            var flag = GameObject.CreatePrimitive(PrimitiveType.Cube);
            flag.transform.SetParent(root.transform, false);
            flag.transform.localPosition = new Vector3(0.55f, 1.95f, 0f);
            flag.transform.localScale = new Vector3(1.1f, 0.62f, 0.08f);
            StripColAndTint(flag, color);
            return root;
        }

        private static void StripColAndTint(GameObject go, Color c)
        {
            var col = go.GetComponent<Collider>();
            if (col != null) { if (Application.isPlaying) Destroy(col); else DestroyImmediate(col); }
            var r = go.GetComponent<Renderer>();
            if (r != null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Unlit");
                var mat = new Material(sh) { hideFlags = HideFlags.DontSave };
                mat.SetColor("_BaseColor", c);
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        private void ResetAutoEventCooldown()
        {
            float min = config != null ? config.eventCooldownMin : 110f;
            float max = config != null ? config.eventCooldownMax : 180f;
            _nextAutoEventCooldown = UnityEngine.Random.Range(min, Mathf.Max(min, max));
        }

        private void CleanupAllEventVisuals()
        {
            if (_doubleRainbowGo != null)
            {
                DestroySafe(_doubleRainbowGo);
                _doubleRainbowGo = null;
            }
            if (_caravanCartGo != null)
            {
                DestroySafe(_caravanCartGo);
                _caravanCartGo = null;
            }
            if (_eventPropGo != null)
            {
                DestroySafe(_eventPropGo);
                _eventPropGo = null;
            }
            CleanupVisitorVisual();
        }

        private void CleanupVisitorVisual()
        {
            if (_visitorHaloGo != null)
            {
                DestroySafe(_visitorHaloGo);
                _visitorHaloGo = null;
            }
            if (_visitorGo != null)
            {
                var ai = _visitorGo.GetComponent<TuanziAIController>();
                if (ai != null && workforce != null) workforce.UnregisterWorker(ai);
                DestroySafe(_visitorGo);
                _visitorGo = null;
            }
        }

        private static void DestroySafe(GameObject go)
        {
            if (go == null) return;
            if (Application.isPlaying) Destroy(go);
            else DestroyImmediate(go);
        }
    }
}
