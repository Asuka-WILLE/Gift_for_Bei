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
        private GameObject _visitorGo;
        private GameObject _visitorHaloGo;
        private string _visitorName = string.Empty;
        private TuanziProfessionId _visitorHat = TuanziProfessionId.Merchant;
        private float _visitorBobPhase;
        private int _visitorCounter;

        public WorldEventType ActiveEvent => _activeEvent;
        public float EventTimeRemaining => _eventTimeRemaining;
        public float EventDurationTotal => _eventDurationTotal;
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

        public bool LockMoodFull => _activeEvent == WorldEventType.RainbowHarvestFestival;

        public float GetEventProductionSpeedMultiplier(string buildingId)
        {
            if (_activeEvent != WorldEventType.RainbowHarvestFestival || string.IsNullOrEmpty(buildingId)) return 1f;
            if (IsHarvestOrWorkshopBuilding(buildingId))
            {
                return config != null ? Mathf.Max(1f, config.rainbowFestivalProductionMultiplier) : 2.0f;
            }
            return 1f;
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
                default: return "风平浪静";
            }
        }

        public static string GetEventDescription(WorldEventType type)
        {
            switch (type)
            {
                case WorldEventType.AfternoonSleepyWave: return "半数干活团子原地打盹啦！可拎起摇醒或用早操广播一键唤醒。";
                case WorldEventType.LostCaravan: return "迷路商队停在镇口，限时特惠单给予双倍金币与额外爱心奖励！";
                case WorldEventType.BigAppetiteDay: return "全镇团子饱食消耗翻倍，但吃饱后干活效率翻倍（×2）！";
                case WorldEventType.RainbowHarvestFestival: return "天空挂出双彩虹！全镇心情锁满 100%，农田与工坊全线双倍产出！";
                case WorldEventType.MysteriousVisitor: return "戴着稀奇帽子的流浪团子逛进广场！抓去广场或点击喂食即可免费收编！";
                default: return string.Empty;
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
        }

        private void OnDestroy()
        {
            UnbindEvents();
            CleanupAllEventVisuals();
        }

        private void BindEvents()
        {
            if (_eventsBound) return;
            _eventsBound = true;
            EventBus.Subscribe<CaravanOrderFulfilledEvent>(OnCaravanOrderFulfilled);
            EventBus.Subscribe<TuanziDroppedInZoneEvent>(OnTuanziDroppedInZone);
        }

        private void UnbindEvents()
        {
            if (!_eventsBound) return;
            _eventsBound = false;
            EventBus.Unsubscribe<CaravanOrderFulfilledEvent>(OnCaravanOrderFulfilled);
            EventBus.Unsubscribe<TuanziDroppedInZoneEvent>(OnTuanziDroppedInZone);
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
            _sleepyWaveTargets.Clear();
            SleepyWaveInitialCount = 0;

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

            bool ok = economy.TryFulfillOrder(LostCaravanOrderId, out _, out message);
            return ok;
        }

        public void CaptureSaveData(
            out int activeEvent,
            out float remainingSeconds,
            out bool visitorActive,
            out Vector3 visitorPos,
            out string visitorName,
            out int visitorHat,
            out int totalVisitorsRecruited)
        {
            activeEvent = (int)_activeEvent;
            remainingSeconds = _eventTimeRemaining;
            visitorActive = HasActiveVisitor;
            visitorPos = _visitorGo != null ? _visitorGo.transform.position : Vector3.zero;
            visitorName = _visitorName ?? string.Empty;
            visitorHat = (int)_visitorHat;
            totalVisitorsRecruited = TotalVisitorsRecruited;
        }

        public void RestoreSaveData(
            WorldEventType savedEvent,
            float remainingSeconds,
            bool visitorActive,
            Vector3 visitorPos,
            string visitorName,
            int visitorHat,
            int totalVisitorsRecruited)
        {
            EndActiveEvent(false, null, silent: true);
            TotalVisitorsRecruited = Mathf.Max(0, totalVisitorsRecruited);

            if (savedEvent == WorldEventType.None || remainingSeconds <= 0.1f)
            {
                return;
            }

            _activeEvent = savedEvent;
            _eventDurationTotal = GetDefaultDuration(savedEvent);
            _eventTimeRemaining = Mathf.Clamp(remainingSeconds, 1f, Mathf.Max(_eventDurationTotal, remainingSeconds));

            switch (savedEvent)
            {
                case WorldEventType.AfternoonSleepyWave:
                    // Re-collect any currently sleeping workers as targets
                    _sleepyWaveTargets.Clear();
                    if (workforce != null)
                    {
                        for (int i = 0; i < workforce.Workers.Count; i++)
                        {
                            var w = workforce.Workers[i];
                            if (w != null && w.CurrentState == TuanziAIState.SlackSleep) _sleepyWaveTargets.Add(w);
                        }
                    }
                    SleepyWaveInitialCount = _sleepyWaveTargets.Count;
                    break;
                case WorldEventType.LostCaravan:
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
            if (workforce == null) workforce = FindObjectOfType<TownWorkforceCoordinator>();
            if (workforce == null) return;

            var working = new List<TuanziAIController>();
            var others = new List<TuanziAIController>();
            for (int i = 0; i < workforce.Workers.Count; i++)
            {
                var w = workforce.Workers[i];
                if (w == null || !w.gameObject.activeInHierarchy || w.CurrentState == TuanziAIState.GrabbedInterrupted) continue;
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
            }
            SleepyWaveInitialCount = _sleepyWaveTargets.Count;
        }

        private bool AreAllSleepyTargetsAwake()
        {
            if (SleepyWaveInitialCount <= 0 || _sleepyWaveTargets.Count == 0) return false;
            for (int i = 0; i < _sleepyWaveTargets.Count; i++)
            {
                var w = _sleepyWaveTargets[i];
                if (w != null && w.CurrentState == TuanziAIState.SlackSleep) return false;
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
                int goldReward = 44 * star; // 2x standard caravan gold payout!
                int heartReward = 6 * star;
                economy.AddSpecialCaravanOrder(
                    LostCaravanOrderId,
                    "迷路胡萝卜商队特惠单 (2×金币)",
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
                if (w == null) continue;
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
                    if (w == null) continue;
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
                if (w != null && w.Needs != null)
                {
                    w.Needs.mood = 100f;
                }
            }
        }

        private void StartMysteriousVisitor(Vector3? overridePos, string overrideName, TuanziProfessionId? overrideHat)
        {
            CleanupVisitorVisual();

            if (workforce == null) workforce = FindObjectOfType<TownWorkforceCoordinator>();
            Vector3 spawnPos = overridePos ?? ResolvePlazaSpot(new Vector3(-3.2f, 0f, -3.5f));
            if (TuanziAIController.TryFindNearestWalkablePosition(spawnPos, new Vector2(-24f, -24f), new Vector2(24f, 24f), out Vector3 walkable))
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
            // Temporarily keep visitor unregistered until player drags to plaza or feeds to recruit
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

            if (isPlaza)
            {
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
            if (_visitorHaloGo != null)
            {
                DestroySafe(_visitorHaloGo);
                _visitorHaloGo = null;
            }

            var ai = go.GetComponent<TuanziAIController>();
            var agent = go.GetComponent<NavMeshAgent>();
            if (TuanziAIController.TryFindNearestWalkablePosition(go.transform.position, new Vector2(-24f, -24f), new Vector2(24f, 24f), out Vector3 safePos))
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
                default: return 60f;
            }
        }

        private WorldEventType PickNextAutoEvent()
        {
            WorldEventType[] order =
            {
                WorldEventType.AfternoonSleepyWave,
                WorldEventType.LostCaravan,
                WorldEventType.BigAppetiteDay,
                WorldEventType.RainbowHarvestFestival,
                WorldEventType.MysteriousVisitor
            };
            WorldEventType chosen = order[_nextEventCursor % order.Length];
            _nextEventCursor++;
            return chosen;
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
