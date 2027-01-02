using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.TuanziVisual;
using UnityEngine;
using UnityEngine.AI;

namespace TuanTuanTown.TuanziAI
{
    /// <summary>
    /// Autonomous NavMesh-driven Tuanzi AI controller managing 3-need simulation (Satiety/Stamina/Mood),
    /// FSM state transitions, road-speed detection, multi-worker slot locking, grab/drop recovery,
    /// expression/animation synchronization, and ISaveable persistence.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TuanziVisualFacade))]
    [RequireComponent(typeof(TuanziWardrobe))]
    [RequireComponent(typeof(NavMeshAgent))]
    public partial class TuanziAIController : MonoBehaviour, ISaveable, ITownWorkerInfo, IStationMotion
    {
        [Serializable]
        internal sealed class TuanziSavePayload
        {
            public string persistentId;
            public int instanceId;
            public string displayName;
            public Color bodyTint;
            public bool hasBodyTint;
            public Vector3 position;
            public float yaw;
            public int professionId;
            public int plantId;
            public bool preferCustomPlant;
            public float satiety;
            public float stamina;
            public float mood;
            public string assignedBuildingId;
            public int assignedBuildingInstanceId;
            public int homeInstanceId;
            public bool nappedThisShift;
            public string homeBuildingId;
            public int workCyclesCompleted;
            public float workCycleProgress;
            public int primaryTrait;
            public int secondaryTrait;
        }

        private static int _lastSavedInstanceId;
        private const float DefaultArrivalDistance = 0.72f;
        private const float RoadSampleRadius = 0.40f;
        private const float RoadBoostQuipCooldown = 4.5f;
        private const float WorkCycleDuration = 5.0f;
        private const float StuckNearArrivalSeconds = 1.5f;
        private const float StuckFarFailSeconds = 2.8f;
        private const float StuckSpeedThreshold = 0.25f;
        private const float NearBuildingExtraRadius = 1.25f;
        private const int DefaultRoadAreaIndex = 3;
        private const int DefaultNotWalkableAreaIndex = 1;

        private static readonly float[] WalkableSampleRadii = { 0.6f, 3.0f, 6.0f, 12.0f, 24.0f };

        [Header("Configuration & Coordinator")]
        [SerializeField] private TuanziProfessionCatalogSO professionCatalog;
        [SerializeField] private TuanziNeedsConfigSO needsConfig;
        [SerializeField] private TownWorkforceCoordinator coordinator;

        [Header("Identity & Needs")]
        [SerializeField] private TuanziProfessionId initialProfession = TuanziProfessionId.Citizen;
        [SerializeField] private TuanziPlantId initialPlant = TuanziPlantId.Default;
        [SerializeField] private TuanziNeedsState needs = new TuanziNeedsState();
        [SerializeField, HideInInspector] private UnityEngine.Object serializedAssignedBuilding;

        // Cached component & scene references
        private TuanziVisualFacade _facade;
        private TuanziWardrobe _wardrobe;
        private TuanziMoodBubble3D _moodBubble;
        private NavMeshAgent _agent;
        private ITownBuilding _assignedBuilding;
        private ITownBuilding _home;
        private BuildingDropZone _reservedDropZone;
        private ITownBuilding _targetNeedBuilding;
        private ITownBuilding _pendingDropBuilding;

        // Runtime FSM & timers
        private TuanziAIState _state = TuanziAIState.Idle;
        private float _stateTimer;
        private float _idleDuration = 2.0f;
        private float _slackCheckTimer;
        private float _grabWakeGraceTimer;
        private float _roadQuipCooldownTimer;
        private float _ambientQuipTimer = 7.5f;
        private float _hungryReminderTimer;
        private float _workCycleProgress;
        private float _stuckTimer;
        private Vector3 _prevFramePos;
        private Vector3 _currentMoveTarget;
        private Vector3 _lastSafePosition;
        private bool _needActionArrived;
        private float _mealBonus;
        private float _careSeconds;
        private float _careWait;
        private bool _patioVisit;
        private Vector3 _patioPosition;
        private bool _replanned;
        private Vector3 _bypassPoint;
        private float _bypassSeconds;
        private bool _waitingForMesh;
        private bool _pendingDropIsCareVisit;
        private bool _initialized;
        private bool _eventsBound;
        private bool _isRestoringState;
        private string _persistentId;
        private int _savedInstanceId;

        // Navigation area caching
        private int _roadAreaIndex = DefaultRoadAreaIndex;
        private int _walkableAreaMask = NavMesh.AllAreas;

        // Post-recovery Animator resync state
        private bool _pendingAnimResync;
        private TuanziVisualFacade.TuanziAnimState _desiredAnimState = TuanziVisualFacade.TuanziAnimState.Idle;
        private int _animResyncFramesLeft;
        private TuanziVisualFacade.TuanziAnimState _lastRequestedAnim = TuanziVisualFacade.TuanziAnimState.Idle;

        // S8: Playful Wind safe tumbling state
        private float _windTumbleTimer;
        private float _windTumbleDuration;
        private Vector3 _windTumbleDir = Vector3.right;
        private Vector3 _windRollAxis;
        private float _windRecovery;
        public bool IsRecoveringFromWind => _windRecovery > 0;
        private float _windTumbleSpeed;
        private float _windTumbleRollAngle;
        private float _windTumbleLandingAngle;
        private float _windTumbleBaseYaw;
        private Vector3 _windTumbleGroundPos;

        // S9: Open-Air Onsen Bathhouse soaking & 5★ Celebration cheering state
        private static readonly Vector3[] OnsenLocalSeats =
        {
            new Vector3(1.55f, 0.22f, -1.05f),
            new Vector3(3.05f, 0.22f, -1.05f),
            new Vector3(1.55f, 0.22f,  0.35f),
            new Vector3(3.05f, 0.22f,  0.35f)
        };
        private static readonly Dictionary<int, TuanziAIController[]> OnsenSeatOccupancy = new Dictionary<int, TuanziAIController[]>();

        private ITownBuilding _onsenBuilding;
        private int _onsenSeatIndex = -1;
        private float _onsenSoakTimer;
        private TuanziProfessionId _preOnsenProfession;
        private string _preOnsenBuildingId;
        private bool _hasPreOnsenProfession;

        private float _celebrationCheerTimer;
        private Vector3 _celebrationFaceTarget;
        private float _celebrationBaseY;
        private bool _celebrationEquippedCrown;
        private TuanziProfessionId _preCelebrationProfession;
        private string _preCelebrationBuildingId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticOnsenOccupancy() => OnsenSeatOccupancy.Clear();

        public bool IsSoakingInOnsen => _onsenBuilding != null && _onsenSeatIndex >= 0;
        public bool IsCelebrationCheering => _celebrationCheerTimer > 0f;
        public ITownBuilding ActiveOnsenBuilding => _onsenBuilding;

        // Public API properties
        public TuanziAIState CurrentState => _state;
        public TuanziProfessionId CurrentProfession => _wardrobe != null ? _wardrobe.CurrentProfession : initialProfession;
        public TuanziPlantId CurrentPlant => _wardrobe != null ? _wardrobe.CurrentPlant : initialPlant;
        public TuanziNeedsState Needs => needs;
        public ITownBuilding AssignedBuilding => _assignedBuilding;
        public bool IsOnRoad { get; private set; }
        public float CurrentSpeed { get; private set; }
        public TuanziWalkGaitStyle WalkGaitStyle { get { EnsureLocomotionProfile(); return _walkGaitStyle; } }
        public float PersonalMoveSpeedMultiplier { get { EnsureLocomotionProfile(); return _personalMoveSpeedMultiplier; } }
        public int WorkCyclesCompleted { get; private set; }

        // Individualized locomotion personality (deterministic per Tuanzi)
        private TuanziWalkGaitStyle _walkGaitStyle = TuanziWalkGaitStyle.BouncyHop;
        private float _personalMoveSpeedMultiplier = 1.0f;
        private bool _locomotionProfileAssigned;
        public bool WasInterruptedFromSlack { get; private set; }
        public TuanziVisualFacade VisualFacade => _facade;
        Transform IStationMotion.RightWorkGrip => _facade ? _facade.HandRPropPivot : null;
        Transform IStationMotion.LeftWorkGrip => _facade ? _facade.HandLPropPivot : null;
        float IStationMotion.Recline => _recline;
        float IStationMotion.WorkPhaseSeconds => _facade?.WorkMotionDriver?.CurrentWorkPhase ?? 0f;
        public TuanziWardrobe Wardrobe => _wardrobe;
        public TuanziMoodBubble3D MoodBubble => _moodBubble;
        public NavMeshAgent Agent => _agent;
        public float SimulationSpeedMultiplier { get; set; } = 1f;
        public string SaveKey => $"M5_Tuanzi_{PersistentId}";
        public string PersistentId { get { EnsurePersistentIdentity(); return _persistentId; } }
        public int SavedInstanceId { get { EnsurePersistentIdentity(); return _savedInstanceId; } }
        public Color BodyTint => _facade?.ExpressionController != null ? _facade.ExpressionController.BodyTint : Color.white;
        public float WorkCycleProgress => _workCycleProgress;

        // ITownWorkerInfo (M0_Core decoupled worker view for M6_EconomyProd / UI)
        public int WorkerId => GetInstanceID();
        public string DisplayName => _facade != null && !string.IsNullOrEmpty(_facade.DisplayName) ? _facade.DisplayName : gameObject.name;
        public GameObject GameObject => gameObject;
        public string ProfessionId => CurrentProfession.ToString();
        public string AIStateName => _state.ToString();
        public bool IsActivelyWorking => _state == TuanziAIState.Working && !IsWindTumbling && !IsSoakingInOnsen && !IsCelebrationCheering && !IsTransitioningInterior;
        public bool IsWindTumbling => _windTumbleTimer > 0f;
        /// <summary>True for unrecruited S8 Mysterious Visitors so workforce/population/save strictly exclude them.</summary>
        public bool IsTemporaryVisitor { get; set; }
        public float WorkEfficiencyMultiplier
        {
            get
            {
                float baseEff = needs != null ? needs.GetWorkEfficiencyMultiplier(needsConfig) : 1f;
                var wl = GetWorldLoopModifiers();
                if (wl != null && wl.WellFedWorkMultiplier > 1f && needs != null && needs.satiety >= 60f)
                {
                    baseEff *= wl.WellFedWorkMultiplier;
                }
                baseEff *= ComputeTraitWorkMultiplier();
                return baseEff;
            }
        }
        public float Satiety => needs != null ? needs.satiety : 0f;
        public float Stamina => needs != null ? needs.stamina : 0f;
        public float Mood => needs != null ? needs.mood : 0f;

        // S6 meal tracking (real bread consumption / dry-ration fallback)
        private bool _mealEvaluatedForVisit;
        private bool _mealUsedFallback;
        private bool _homeAfterMeal;
        private bool _nappedThisShift;
        private float _mealMoodGainRemaining;

        // Null-safe config shortcuts
        private float BaseMoveSpeed => needsConfig != null ? needsConfig.baseMoveSpeed : 2.35f;
        private float RoadSpeedMultiplier => needsConfig != null ? needsConfig.roadSpeedMultiplier : 1.35f;
        private float WanderRadius => needsConfig != null ? needsConfig.wanderRadius : 11.5f;
        private Vector2? _boundsMinOverride;
        private Vector2? _boundsMaxOverride;

        public Vector2 BoundsMin => _boundsMinOverride ?? (needsConfig != null ? needsConfig.playableBoundsMin : new Vector2(-27.4f, -27.4f));
        public Vector2 BoundsMax => _boundsMaxOverride ?? (needsConfig != null ? needsConfig.playableBoundsMax : new Vector2(27.4f, 27.4f));
        private float ExhaustedThreshold => needsConfig != null ? needsConfig.exhaustedThreshold : 20f;
        private float WorkSatietyDrain => needsConfig != null ? needsConfig.workSatietyDrain : 1.10f;
        private float WorkStaminaDrain => needsConfig != null ? needsConfig.workStaminaDrain : 1.35f;
        private float WorkMoodDrain => needsConfig != null ? needsConfig.workMoodDrain : 0.80f;
        private float MoveSatietyDrain => needsConfig != null ? needsConfig.moveSatietyDrain : 0.45f;
        private float MoveStaminaDrain => needsConfig != null ? needsConfig.moveStaminaDrain : 0.40f;
        private float IdleMoodDrain => needsConfig != null ? needsConfig.idleMoodDrain : 0.22f;
        private float EatRecoveryPerSec => needsConfig != null ? needsConfig.eatRecoveryPerSec : 26f;
        private float EatTargetSatiety => needsConfig != null ? needsConfig.eatTargetSatiety : 88f;
        private float CottageRestStaminaPerSec => needsConfig != null ? needsConfig.cottageRestStaminaPerSec : 20f;
        private float CottageRestMoodPerSec => needsConfig != null ? needsConfig.cottageRestMoodPerSec : 10f;
        private float RestTargetStamina => needsConfig != null ? needsConfig.restTargetStamina : 90f;
        private float SlackSleepStaminaPerSec => needsConfig != null ? needsConfig.slackSleepStaminaPerSec : 8.5f;
        private float SlackMinDuration => needsConfig != null ? needsConfig.slackMinDuration : 5.5f;
        private float SlackWakeStamina => needsConfig != null ? needsConfig.slackWakeStamina : 65f;
        private float GrabWakeMinStamina => needsConfig != null ? needsConfig.grabWakeMinStamina : 45f;
        private float GrabWakeGraceSeconds => needsConfig != null ? needsConfig.grabWakeGraceSeconds : 8.0f;
        private float PoutStrikeDuration => needsConfig != null ? needsConfig.poutStrikeDuration : 15.0f;
        private float PoutRecoverMood => needsConfig != null ? needsConfig.poutRecoverMood : 60f;
        private float PlazaCheerMoodPerSec => needsConfig != null ? needsConfig.plazaCheerMoodPerSec : 22f;
        private float SlackCheckInterval => needsConfig != null ? needsConfig.slackCheckInterval : 11.0f;
        private float SlackChanceBelowHalfStamina => needsConfig != null ? needsConfig.slackChanceBelowHalfStamina : 0.32f;
        private float AmbientQuipIntervalMin => needsConfig != null ? needsConfig.ambientQuipIntervalMin : 6.5f;
        private float AmbientQuipIntervalMax => needsConfig != null ? needsConfig.ambientQuipIntervalMax : 13.5f;
        private float BubbleDefaultDuration => needsConfig != null ? needsConfig.bubbleDefaultDuration : 3.2f;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            RegisterForIndoorOccupancyScan();
            if (_initialized || Application.isPlaying)
            {
                EnsureInitialized();
                BindEvents();
                if (coordinator != null && !IsTemporaryVisitor)
                {
                    coordinator.RegisterWorker(this);
                }
                if (Application.isPlaying && IsWorkState(_state) && IsBuildingOperational(_assignedBuilding))
                {
                    _currentMoveTarget = ReserveOrGetDestination(_assignedBuilding, reserveSlot: true);
                }
            }
        }

        private void OnDisable()
        {
            ResetBedPose();
            LeaveOuting();
            EndTakeaway();
            UnregisterForIndoorOccupancyScan();
            ReleaseOnsenSeatOnly();
            ReleaseInteriorOnDisableOrDestroy();
            UnbindEvents();
            ReleaseReservedWorkSlot();
            if (coordinator != null)
            {
                coordinator.UnregisterWorker(this);
            }
        }

        private void OnDestroy()
        {
            UnregisterForIndoorOccupancyScan();
            ReleaseOnsenSeatOnly();
            ReleaseInteriorOnDisableOrDestroy();
            UnbindEvents();
            ReleaseReservedWorkSlot();
            if (coordinator != null)
            {
                coordinator.UnregisterWorker(this);
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            if (!_initialized)
            {
                EnsureInitialized();
            }
            if (_waitingForMesh)
            {
                if (!TryFindNearestWalkablePosition(transform.position, BoundsMin, BoundsMax, out var startPoint)) return;
                transform.position = _prevFramePos = _lastSafePosition = startPoint;
                ApplyAgentModeForState(_state);
            }
            StepSimulation(Time.deltaTime);
        }

        /// <summary>Initializes visual/wardrobe/NavMesh/mood-bubble dependencies and initial profession safely.</summary>
        public void EnsureInitialized(
            TuanziProfessionCatalogSO catalog = null,
            TuanziNeedsConfigSO config = null,
            TownWorkforceCoordinator coordinator = null)
        {
            if (coordinator != null) this.coordinator = coordinator;
            else if (this.coordinator == null) this.coordinator = FindObjectOfType<TownWorkforceCoordinator>();

            if (_facade == null) _facade = GetComponent<TuanziVisualFacade>();
            if (_facade != null) _facade.AutoBindComponents();

            if (_wardrobe == null) _wardrobe = GetComponent<TuanziWardrobe>();
            if (_agent == null) _agent = GetComponent<NavMeshAgent>();

            if (catalog != null) professionCatalog = catalog;
            else if (professionCatalog == null && this.coordinator != null) professionCatalog = this.coordinator.ProfessionCatalog;
            else if (professionCatalog == null && _wardrobe != null) professionCatalog = _wardrobe.Catalog;

            if (config != null) needsConfig = config;
            else if (needsConfig == null && this.coordinator != null) needsConfig = this.coordinator.NeedsConfig;

            EnsureMoodBubbleComponent();
            ConfigureNavAgent();
            ResolveNavAreas();

            if (_wardrobe != null)
            {
                _wardrobe.EnsureInitialized(_facade, professionCatalog);
            }

            if (needs == null)
            {
                needs = new TuanziNeedsState();
            }
            needs.ClampAll();

            if (ReferenceEquals(_assignedBuilding, null) &&
                serializedAssignedBuilding is ITownBuilding restoredAssigned &&
                TownBuildingRegistry.IsAlive(restoredAssigned))
            {
                _assignedBuilding = restoredAssigned;
            }

            if (!_initialized)
            {
                _initialized = true;
                _lastSafePosition = transform.position;
                _prevFramePos = transform.position;
                _idleDuration = UnityEngine.Random.Range(1.4f, 2.8f);
                ResetAmbientQuipTimer();
                EnsureLocomotionProfile(forceRefresh: true);

                if (_wardrobe != null)
                {
                    TuanziProfessionId startProf = _wardrobe.CurrentProfession != TuanziProfessionId.Citizen
                        ? _wardrobe.CurrentProfession
                        : initialProfession;
                    initialProfession = startProf;
                    if (professionCatalog != null)
                    {
                        _wardrobe.EquipProfession(startProf, _assignedBuilding?.BuildingId);
                    }

                    TuanziPlantId startPlant = _wardrobe.CurrentPlant != TuanziPlantId.Default
                        ? _wardrobe.CurrentPlant
                        : initialPlant;
                    initialPlant = startPlant;
                    if (professionCatalog != null || startPlant == TuanziPlantId.Default)
                    {
                        _wardrobe.EquipPlant(startPlant, false);
                    }
                }

                if (IsBuildingOperational(_assignedBuilding) && _state == TuanziAIState.Idle)
                {
                    Vector3 slotPos = ReserveOrGetDestination(_assignedBuilding, reserveSlot: true);
                    _currentMoveTarget = slotPos;
                    float distToSlot = XZDistance(transform.position, slotPos);
                    float distToEntrance = XZDistance(transform.position, _assignedBuilding.EntranceWorldPosition);
                    _state = (distToSlot <= Mathf.Max(DefaultArrivalDistance, _assignedBuilding.DropZoneRadius * 0.75f) ||
                              distToEntrance <= _assignedBuilding.DropZoneRadius + 0.35f)
                        ? TuanziAIState.Working
                        : TuanziAIState.GoToWork;
                }

                ApplyAgentModeForState(_state);
                RefreshExpressionAndAnim(_state, forceImmediate: true);
            }

            if (isActiveAndEnabled)
            {
                RegisterForIndoorOccupancyScan();
            }

            if (isActiveAndEnabled && !IsTemporaryVisitor)
            {
                if (this.coordinator != null) this.coordinator.RegisterWorker(this);
                BindEvents();
            }
        }

        /// <summary>Subscribes to M0_Core grab/drop/building/NavMesh events (idempotent).</summary>
        public void BindEvents()
        {
            if (_eventsBound) return;
            _eventsBound = true;

            EventBus.Subscribe<TuanziGrabbedEvent>(OnTuanziGrabbed);
            EventBus.Subscribe<TuanziLandedEvent>(OnTuanziLanded);
            EventBus.Subscribe<TuanziDroppedInZoneEvent>(OnTuanziDroppedInZone);
            EventBus.Subscribe<TuanziRecoveredEvent>(OnTuanziRecovered);
            EventBus.Subscribe<BuildingRelocatedEvent>(OnBuildingRelocated);
            EventBus.Subscribe<BuildingUpgradedEvent>(OnBuildingUpgraded);
            EventBus.Subscribe<BuildingConstructionCompletedEvent>(OnBuildingConstructionCompleted);
            EventBus.Subscribe<BuildingDemolishedEvent>(OnBuildingDemolishedEvent);
            EventBus.Subscribe<NavMeshUpdatedEvent>(OnNavMeshUpdatedEvent);
            EventBus.Subscribe<MapBoundsChangedEvent>(OnMapBoundsChanged);
            var zones = TownZoneServiceRegistry.Current;
            if (zones != null) ApplyZoneBounds(zones.CurrentWorldMin, zones.CurrentWorldMax);
        }

        /// <summary>Unsubscribes from all M0_Core events.</summary>
        public void UnbindEvents()
        {
            if (!_eventsBound) return;
            _eventsBound = false;

            EventBus.Unsubscribe<TuanziGrabbedEvent>(OnTuanziGrabbed);
            EventBus.Unsubscribe<TuanziLandedEvent>(OnTuanziLanded);
            EventBus.Unsubscribe<TuanziDroppedInZoneEvent>(OnTuanziDroppedInZone);
            EventBus.Unsubscribe<TuanziRecoveredEvent>(OnTuanziRecovered);
            EventBus.Unsubscribe<BuildingRelocatedEvent>(OnBuildingRelocated);
            EventBus.Unsubscribe<BuildingUpgradedEvent>(OnBuildingUpgraded);
            EventBus.Unsubscribe<BuildingConstructionCompletedEvent>(OnBuildingConstructionCompleted);
            EventBus.Unsubscribe<BuildingDemolishedEvent>(OnBuildingDemolishedEvent);
            EventBus.Unsubscribe<NavMeshUpdatedEvent>(OnNavMeshUpdatedEvent);
            EventBus.Unsubscribe<MapBoundsChangedEvent>(OnMapBoundsChanged);
        }

        public void SetPlayableBounds(Vector2 min, Vector2 max)
        {
            _boundsMinOverride = min;
            _boundsMaxOverride = max;
        }

        private void OnMapBoundsChanged(MapBoundsChangedEvent evt) => ApplyZoneBounds(evt.WorldMin, evt.WorldMax);

        private void ApplyZoneBounds(Vector2 min, Vector2 max)
        {
            Vector2 inset = Vector2.Min(Vector2.one * 0.6f, (max - min) * 0.5f);
            SetPlayableBounds(min + inset, max - inset);
        }

        /// <summary>Assigns profession/workplace, equips accessories, and announces the role switch if enabled.</summary>
        public void SetProfession(TuanziProfessionId professionId, ITownBuilding workplace = null, bool showBubble = true, string assignmentSource = null)
        {
            EnsureInitialized();

            if(workplace!=null || professionId!=TuanziProfessionId.Citizen) LeaveOuting();
            TuanziProfessionId oldProfession = CurrentProfession;
            ITownBuilding oldWorkplace = _assignedBuilding;

            if (!ReferenceEquals(_assignedBuilding, workplace))
            {
                if (IsInsideOrTransitioningInterior && ReferenceEquals(_indoorBuilding, oldWorkplace) &&
                    (_isRestoringState || _state == TuanziAIState.GrabbedInterrupted))
                {
                    ForceExitInteriorImmediate(snapToNav: false);
                }
                ReleaseReservedWorkSlot();
                _assignedBuilding = workplace;
                serializedAssignedBuilding = workplace as UnityEngine.Object;

                EventBus.Publish(new WorkforceAssignmentChangedEvent(
                    gameObject,
                    TownBuildingRegistry.IsAlive(oldWorkplace) ? oldWorkplace.GameObject : null,
                    TownBuildingRegistry.IsAlive(workplace) ? workplace.GameObject : null,
                    string.IsNullOrEmpty(assignmentSource) ? "Direct" : assignmentSource));
            }

            initialProfession = professionId;
            if (_wardrobe != null)
            {
                _wardrobe.EquipProfession(professionId, workplace?.BuildingId);
            }

            if (oldProfession != professionId || !ReferenceEquals(oldWorkplace, workplace))
            {
                EventBus.Publish(new TuanziProfessionChangedEvent(
                    gameObject,
                    oldProfession.ToString(),
                    professionId.ToString(),
                    TownBuildingRegistry.IsAlive(workplace) ? workplace.GameObject : null));
            }

            if (showBubble && !_isRestoringState)
            {
                string quip = PickAssignedQuip(professionId, workplace);
                ShowQuipInternal(quip, BubbleIcon.Work, BubbleTone.Work);
            }

            if (_isRestoringState || _state == TuanziAIState.GrabbedInterrupted)
            {
                return;
            }

            if (_state == TuanziAIState.PoutStrike ||
                _state == TuanziAIState.SlackSleep ||
                _state == TuanziAIState.SeekFood ||
                _state == TuanziAIState.SeekRest)
            {
                return;
            }

            if (IsBuildingOperational(_assignedBuilding))
            {
                EnterGoToWorkOrWorking(_assignedBuilding, "AssignedWorkplace");
            }
            else if (_state == TuanziAIState.GoToWork || _state == TuanziAIState.Working)
            {
                EnterState(TuanziAIState.Idle, "UnassignedWorkplace");
            }
        }

        /// <summary>Equips the specified head plant accessory on Socket_Sprout.</summary>
        public void SetPlant(TuanziPlantId plantId)
        {
            EnsureInitialized();
            initialPlant = plantId;
            if (_wardrobe != null)
            {
                _wardrobe.EquipPlant(plantId, false);
            }
        }

        /// <summary>Forces this Tuanzi into SlackSleep with a sleepy bubble.</summary>
        public void ForceSlackSleep(string customQuip = null)
        {
            EnsureInitialized();

            if (needs.stamina >= SlackWakeStamina)
            {
                needs.stamina = Mathf.Min(needs.stamina, Mathf.Max(0f, ExhaustedThreshold - 2f));
            }
            needs.ClampAll();
            _grabWakeGraceTimer = 0f;

            string quip = string.IsNullOrEmpty(customQuip) ? PickCategoryQuip(QuipCategory.Sleepy, new[] { "呼噜... 偷懒打个盹~" }) : customQuip;
            if (_state != TuanziAIState.GrabbedInterrupted)
            {
                _targetNeedBuilding = null;
                _needActionArrived = false;
                EnterState(TuanziAIState.SlackSleep, "ForcedSlackSleep");
            }
            ShowQuipInternal(quip, BubbleIcon.Sleep, BubbleTone.Sleep);
        }

        /// <summary>Drops satiety to trigger hungry slowdown and bread-seeking behavior.</summary>
        public void ForceHungry(float satiety = 12f)
        {
            EnsureInitialized();

            needs.satiety = Mathf.Clamp(satiety, 0f, 100f);
            needs.ClampAll();
            ShowQuipInternal(PickCategoryQuip(QuipCategory.Hungry, new[] { "肚子咕咕叫了... 想吃面包!" }), BubbleIcon.Bread, BubbleTone.Hungry);

            if (_state != TuanziAIState.GrabbedInterrupted &&
                _state != TuanziAIState.PoutStrike &&
                _state != TuanziAIState.SlackSleep)
            {
                if (!TryStartSeekFood("ForcedHungry"))
                {
                    RefreshExpressionAndAnim(_state, forceImmediate: false);
                }
            }
        }

        /// <summary>Drops mood to trigger the PoutStrike state and puffed-cheek quip.</summary>
        public void ForcePoutStrike(float mood = 10f)
        {
            EnsureInitialized();

            needs.mood = Mathf.Clamp(mood, 0f, 100f);
            needs.ClampAll();

            if (_state != TuanziAIState.GrabbedInterrupted)
            {
                _targetNeedBuilding = null;
                _needActionArrived = false;
                EnterState(TuanziAIState.PoutStrike, "ForcedPoutStrike");
            }
            ShowQuipInternal(PickCategoryQuip(QuipCategory.PoutStrike, new[] { "哼! 不开心了要罢工!" }), BubbleIcon.Pout, BubbleTone.Pout);
        }

        /// <summary>Restores all needs high and resumes assigned work or Idle.</summary>
        public void CheerUpAndRestoreNeeds()
        {
            EnsureInitialized();

            needs.satiety = 92f;
            needs.stamina = 92f;
            needs.mood = 92f;
            needs.ClampAll();

            _grabWakeGraceTimer = Mathf.Max(_grabWakeGraceTimer, GrabWakeGraceSeconds);
            _slackCheckTimer = 0f;
            _targetNeedBuilding = null;
            _needActionArrived = false;

            ShowQuipInternal("元气满满啦! (^‿^)", BubbleIcon.Sparkle, BubbleTone.Happy);

            if (_state == TuanziAIState.GrabbedInterrupted) return;

            if (_state == TuanziAIState.SlackSleep ||
                _state == TuanziAIState.PoutStrike ||
                _state == TuanziAIState.SeekFood ||
                _state == TuanziAIState.SeekRest)
            {
                if (IsBuildingOperational(_assignedBuilding))
                {
                    EnterGoToWorkOrWorking(_assignedBuilding, "CheeredUp");
                }
                else
                {
                    EnterState(TuanziAIState.Idle, "CheeredUp");
                }
            }
            else
            {
                RefreshExpressionAndAnim(_state, forceImmediate: false);
            }
        }

        /// <summary>Wakes a slacking or pouting Tuanzi (used by the S8 Wakeup Megaphone tech).</summary>
        public bool WakeFromSlackOrStrike(string customQuip = null)
        {
            EnsureInitialized();
            if (_state != TuanziAIState.SlackSleep && _state != TuanziAIState.PoutStrike) return false;

            needs.stamina = Mathf.Max(needs.stamina, Mathf.Max(GrabWakeMinStamina, 58f));
            needs.mood = Mathf.Max(needs.mood, Mathf.Max(PoutRecoverMood, 65f));
            needs.ClampAll();
            _grabWakeGraceTimer = Mathf.Max(_grabWakeGraceTimer, GrabWakeGraceSeconds);
            _slackCheckTimer = 0f;
            _targetNeedBuilding = null;
            _needActionArrived = false;

            string quip = string.IsNullOrEmpty(customQuip) ? "早操广播响啦! 元气开工~" : customQuip;
            ShowQuipInternal(quip, BubbleIcon.Sparkle, BubbleTone.Happy);

            if (IsBuildingOperational(_assignedBuilding))
            {
                EnterGoToWorkOrWorking(_assignedBuilding, "WakeupBroadcast");
            }
            else
            {
                EnterState(TuanziAIState.Idle, "WakeupBroadcast");
            }
            return true;
        }

        /// <summary>Triggers a safe comedic wind-rolling tumble within walkable NavMesh bounds (S8 PlayfulWind).</summary>
        public bool TriggerWindTumble(Vector3 direction, float duration = 2.0f, float speed = 4.2f, string customQuip = null)
        {
            EndTakeaway();
            ResetBedPose();
            LeaveOuting();
            EnsureInitialized();
            if (_state == TuanziAIState.GrabbedInterrupted || _windTumbleTimer > 0f) return false;
            if (IsInsideOrTransitioningInterior)
            {
                bool externallyMoved = XZDistance(transform.position, _indoorLastTrackedPos) > IndoorExternalTeleportThreshold;
                ForceExitInteriorImmediate(snapToNav: !externallyMoved);
            }

            Vector3 dir = new Vector3(direction.x, 0f, direction.z);
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.right;
            dir.Normalize();

            _windTumbleDir = dir;
            // A wall bounce changes travel, not the instantaneous rotation of the body.
            _windRollAxis = Vector3.Cross(Vector3.up, dir);
            _windTumbleDuration = Mathf.Clamp(duration, 0.6f, 4.0f);
            _windTumbleTimer = _windTumbleDuration;
            _windTumbleSpeed = Mathf.Clamp(speed, 1.5f, 8.0f);
            float expectedRoll = _windTumbleSpeed * _windTumbleDuration * ((1.18f + .35f) * .5f) * 220f;
            _windTumbleLandingAngle = Mathf.Round(expectedRoll / 360f) * 360f;
            _windTumbleRollAngle = 0f;
            _windTumbleBaseYaw = transform.eulerAngles.y;
            _windTumbleGroundPos = transform.position;
            _lastSafePosition = transform.position;
            _wasWindAirborne = true;

            if (_agent != null && _agent.enabled)
            {
                if (_agent.isOnNavMesh)
                {
                    _agent.ResetPath();
                    _agent.isStopped = true;
                }
                _agent.updatePosition = false;
                _agent.updateRotation = false;
            }

            if (_facade != null)
            {
                _facade.StopWorkMotionImmediate();
                if (_facade.Animator != null) _facade.Animator.speed = 1f;
                _facade.ExpressionController?.SetExpression(TuanziExpressionController.TuanziExpression.Dizzy);
            }
            string quip = string.IsNullOrEmpty(customQuip) ? "呜哇~ 被大风吹得骨碌碌滚!" : customQuip;
            ShowQuipInternal(quip, BubbleIcon.Dizzy, BubbleTone.Panic);
            return true;
        }

        /// <summary>Cancels any active wind tumble and safely restores upright pose.</summary>
        public void EndWindTumble(bool snapToNav = true)
        {
            if (_windTumbleTimer <= 0f && !snapToNav) return;
            _windRecovery = 12f;
            _windTumbleTimer = 0f;
            _windTumbleRollAngle = 0f;

            Vector3 uprightPos = _windTumbleGroundPos.sqrMagnitude > 0.0001f ? _windTumbleGroundPos : transform.position;
            uprightPos.y = 0f;
            if (snapToNav)
            {
                if (TryFindNearestWalkablePosition(uprightPos, BoundsMin, BoundsMax, out Vector3 safePos, _lastSafePosition))
                {
                    uprightPos = safePos;
                }
                else
                {
                    uprightPos = ClampToPlayableXZ(uprightPos, BoundsMin, BoundsMax);
                }
                transform.position = uprightPos;
                _lastSafePosition = uprightPos;
                _prevFramePos = uprightPos;
                if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
                {
                    _agent.Warp(uprightPos);
                }
            }

            transform.rotation = Quaternion.Euler(0f, _windTumbleBaseYaw, 0f);
            if (snapToNav && _state != TuanziAIState.GrabbedInterrupted)
            {
                _indoorRetryTimer = Mathf.Max(_indoorRetryTimer, 4.0f);
                if (_state == TuanziAIState.Working && IsBuildingOperational(_assignedBuilding) &&
                    XZDistance(uprightPos, GetWorkApproachDestination(_assignedBuilding)) > 1.5f)
                {
                    EnterState(TuanziAIState.GoToWork, "ReturnAfterWindTumble");
                    return;
                }
                ApplyAgentModeForState(_state);
                if (IsMovingState(_state))
                {
                    MoveAgentToward(_currentMoveTarget);
                }
                RefreshExpressionAndAnim(_state, forceImmediate: true);
            }
        }

        /// <summary>Displays a world-loop themed 3D speech bubble on this Tuanzi.</summary>
        public void ShowWorldQuip(string text, BubbleIcon icon = BubbleIcon.Sparkle, BubbleTone tone = BubbleTone.Happy)
        {
            EnsureInitialized();
            if (!string.IsNullOrEmpty(text)) ShowQuipInternal(text, icon, tone);
        }

        // ---------------------------------------------------------------------
        // S9: Open-Air Onsen Bathhouse Soaking & 5★ Fireworks Celebration Cheer
        // ---------------------------------------------------------------------

        public static int GetOnsenBatherCount(ITownBuilding onsen)
        {
            if (!TownBuildingRegistry.IsAlive(onsen)) return 0;
            if (!OnsenSeatOccupancy.TryGetValue(onsen.InstanceId, out var seats) || seats == null) return 0;
            int n = 0;
            for (int i = 0; i < seats.Length; i++)
            {
                if (seats[i] != null && seats[i].IsSoakingInOnsen) n++;
                else seats[i] = null;
            }
            return n;
        }

        public static bool HasFreeOnsenSeat(ITownBuilding onsen) => GetOnsenBatherCount(onsen) < OnsenLocalSeats.Length;

        /// <summary>Enters an open-air Onsen hot-spring bath seat directly (or via SeekRest arrival).</summary>
        public bool TryEnterOnsenSoak(ITownBuilding onsen, bool showQuip = true)
        {
            LeaveOuting();
            EnsureInitialized();
            if (_state == TuanziAIState.GrabbedInterrupted || !IsBuildingOperational(onsen) || onsen.BuildingId != "B_OnsenBathhouse")
                return false;
            if (IsSoakingInOnsen && ReferenceEquals(_onsenBuilding, onsen)) return true;
            if (IsSoakingInOnsen) EndOnsenSoak(snapToNav: false);
            if (IsInsideOrTransitioningInterior) ForceExitInteriorImmediate(snapToNav: false);
            if (_windTumbleTimer > 0f) EndWindTumble(snapToNav: false);
            if (_celebrationCheerTimer > 0f) EndCelebrationCheer(restorePose: false);

            if (!OnsenSeatOccupancy.TryGetValue(onsen.InstanceId, out var seats) || seats == null)
            {
                seats = new TuanziAIController[OnsenLocalSeats.Length];
                OnsenSeatOccupancy[onsen.InstanceId] = seats;
            }

            int chosen = -1;
            for (int i = 0; i < seats.Length; i++)
            {
                if (seats[i] == null || !seats[i].IsSoakingInOnsen || seats[i] == this)
                {
                    chosen = i;
                    break;
                }
            }
            if (chosen < 0) return false;

            seats[chosen] = this;
            _onsenBuilding = onsen;
            _onsenSeatIndex = chosen;
            _onsenSoakTimer = 0f;
            _lastSafePosition = onsen.EntranceWorldPosition;

            if (!_hasPreOnsenProfession)
            {
                _preOnsenProfession = CurrentProfession;
                _preOnsenBuildingId = TownBuildingRegistry.IsAlive(_assignedBuilding) ? _assignedBuilding.BuildingId : null;
                _hasPreOnsenProfession = true;
            }

            if (_agent != null && _agent.enabled)
            {
                if (_agent.isOnNavMesh)
                {
                    _agent.ResetPath();
                    _agent.isStopped = true;
                }
                _agent.updatePosition = false;
                _agent.updateRotation = false;
            }

            Transform bt = onsen.GameObject != null ? onsen.GameObject.transform : null;
            Vector3 seatWorld = bt != null
                ? bt.TransformPoint(OnsenLocalSeats[chosen])
                : onsen.WorldCenter + OnsenLocalSeats[chosen];
            transform.position = seatWorld;
            // Face gently toward front of bathhouse (-Z local = smiling toward camera!)
            Vector3 lookForward = bt != null ? -bt.forward : Vector3.back;
            lookForward.y = 0f;
            if (lookForward.sqrMagnitude > 0.001f)
            {
                float yawJitter = (chosen % 2 == 0) ? -14f : 14f;
                transform.rotation = Quaternion.LookRotation(lookForward.normalized, Vector3.up) * Quaternion.Euler(0f, yawJitter, 0f);
            }

            if (_wardrobe != null)
            {
                _wardrobe.EquipProfession(TuanziProfessionId.OnsenGuest, "B_OnsenBathhouse", forceRefresh: false);
            }
            if (_facade != null)
            {
                _facade.StopWorkMotionImmediate();
                if (_facade.Animator != null) _facade.Animator.speed = 1f;
                _facade.ExpressionController?.SetExpression(TuanziExpressionController.TuanziExpression.Happy);
                ForcePlayAnimatorImmediate(TuanziVisualFacade.TuanziAnimState.Idle);
            }
            if (showQuip)
            {
                ShowQuipInternal(PickCategoryQuip(QuipCategory.OnsenSoak, new[] { "泡露天温泉太舒服啦~ (^▽^)" }), BubbleIcon.Sparkle, BubbleTone.Happy, durationOverride: 3.4f);
            }
            return true;
        }

        /// <summary>Cleanly exits the Onsen pool onto walkable NavMesh and restores previous profession attire.</summary>
        public void EndOnsenSoak(bool snapToNav = true)
        {
            ITownBuilding oldOnsen = _onsenBuilding;
            ReleaseOnsenSeatOnly();
            _onsenSoakTimer = 0f;

            if (_hasPreOnsenProfession)
            {
                if (_wardrobe != null)
                {
                    _wardrobe.EquipProfession(_preOnsenProfession, _preOnsenBuildingId, forceRefresh: false);
                }
                _hasPreOnsenProfession = false;
            }

            if (snapToNav)
            {
                Vector3 exitTarget = TownBuildingRegistry.IsAlive(oldOnsen) ? oldOnsen.EntranceWorldPosition : _lastSafePosition;
                exitTarget.y = 0f;
                if (TryFindNearestWalkablePosition(exitTarget, BoundsMin, BoundsMax, out Vector3 safePos, _lastSafePosition))
                {
                    exitTarget = safePos;
                }
                else
                {
                    exitTarget = ClampToPlayableXZ(exitTarget, BoundsMin, BoundsMax);
                }
                transform.position = exitTarget;
                _lastSafePosition = exitTarget;
                _prevFramePos = exitTarget;
                if (_agent != null)
                {
                    if (!_agent.enabled) _agent.enabled = true;
                    if (_agent.isOnNavMesh)
                    {
                        _agent.Warp(exitTarget);
                        _agent.ResetPath();
                        _agent.isStopped = false;
                    }
                    else
                    {
                        _agent.nextPosition = exitTarget;
                    }
                    _agent.updatePosition = true;
                    _agent.updateRotation = true;
                }
                if (_state != TuanziAIState.GrabbedInterrupted)
                {
                    ApplyAgentModeForState(_state);
                    RefreshExpressionAndAnim(_state, forceImmediate: true);
                }
            }
        }

        private void ReleaseOnsenSeatOnly()
        {
            if (_onsenBuilding != null && _onsenSeatIndex >= 0 &&
                OnsenSeatOccupancy.TryGetValue(_onsenBuilding.InstanceId, out var seats) &&
                seats != null && _onsenSeatIndex < seats.Length && seats[_onsenSeatIndex] == this)
            {
                seats[_onsenSeatIndex] = null;
            }
            _onsenBuilding = null;
            _onsenSeatIndex = -1;
        }

        private void StepOnsenSoak(float dt, float simDt)
        {
            if (!IsBuildingOperational(_onsenBuilding))
            {
                EndOnsenSoak(snapToNav: true);
                EnterState(TuanziAIState.Idle, "OnsenRemoved");
                return;
            }

            _onsenSoakTimer += simDt;
            CurrentSpeed = 0f;
            IsOnRoad = false;

            Transform bt = _onsenBuilding.GameObject != null ? _onsenBuilding.GameObject.transform : null;
            Vector3 baseSeat = bt != null
                ? bt.TransformPoint(OnsenLocalSeats[_onsenSeatIndex])
                : _onsenBuilding.WorldCenter + OnsenLocalSeats[_onsenSeatIndex];
            float bob = Mathf.Sin((_onsenSoakTimer + _onsenSeatIndex * 0.8f) * 2.6f) * 0.024f;
            transform.position = baseSeat + Vector3.up * bob;

            // Rapidly restore BOTH Mood (+28/s) and Stamina (+24/s) while beaming (^▽^)
            needs.mood += 28f * simDt;
            needs.stamina += 24f * simDt;
            needs.ClampAll();

            if (_facade != null && _facade.ExpressionController != null)
            {
                _facade.ExpressionController.SetExpression(TuanziExpressionController.TuanziExpression.Happy);
            }

            if (_onsenSoakTimer >= 3.5f && needs.stamina >= 92f && needs.mood >= 92f)
            {
                EndOnsenSoak(snapToNav: true);
                FinishRestAndResume("泡完温泉元气满满! (^▽^)");
            }
        }

        /// <summary>Triggers joyful cheering facing the 5★ Wonder during the Fireworks Celebration.</summary>
        public void TriggerCelebrationCheer(Vector3 faceTarget, float duration = 8f, bool equipCrown = false, string customQuip = null)
        {
            LeaveOuting();
            EnsureInitialized();
            if (_state == TuanziAIState.GrabbedInterrupted) return;
            if (IsSoakingInOnsen) EndOnsenSoak(snapToNav: true);
            if (IsInsideOrTransitioningInterior) ForceExitInteriorImmediate(snapToNav: true);
            if (_windTumbleTimer > 0f) EndWindTumble(snapToNav: true);

            _celebrationFaceTarget = faceTarget;
            _celebrationCheerTimer = Mathf.Clamp(duration, 1.5f, 30f);
            _celebrationBaseY = transform.position.y;
            needs.mood = 100f;
            needs.ClampAll();

            if (equipCrown && !_celebrationEquippedCrown && _wardrobe != null)
            {
                _preCelebrationProfession = CurrentProfession;
                _preCelebrationBuildingId = TownBuildingRegistry.IsAlive(_assignedBuilding) ? _assignedBuilding.BuildingId : null;
                _wardrobe.EquipProfession(TuanziProfessionId.CelebrationStar, "B_DreamFerrisWheel", forceRefresh: false);
                _celebrationEquippedCrown = true;
            }

            if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            {
                _agent.ResetPath();
                _agent.isStopped = true;
            }
            FacePositionXZ(faceTarget, 0f);
            if (_facade != null)
            {
                _facade.StopWorkMotionImmediate();
                if (_facade.Animator != null) _facade.Animator.speed = 1f;
                _facade.ExpressionController?.SetExpression(TuanziExpressionController.TuanziExpression.Happy);
                ForcePlayAnimatorImmediate(TuanziVisualFacade.TuanziAnimState.Idle);
            }
            if (!string.IsNullOrEmpty(customQuip))
            {
                ShowQuipInternal(customQuip, BubbleIcon.Sparkle, BubbleTone.Happy, durationOverride: 3.5f);
            }
        }

        public void EndCelebrationCheer(bool restorePose = true)
        {
            if (_celebrationCheerTimer <= 0f && !_celebrationEquippedCrown) return;
            _celebrationCheerTimer = 0f;
            if (_celebrationEquippedCrown)
            {
                if (_wardrobe != null) _wardrobe.EquipProfession(_preCelebrationProfession, _preCelebrationBuildingId, forceRefresh: false);
                _celebrationEquippedCrown = false;
            }
            if (restorePose)
            {
                Vector3 p = transform.position;
                p.y = _celebrationBaseY;
                transform.position = p;
                if (_state != TuanziAIState.GrabbedInterrupted)
                {
                    ApplyAgentModeForState(_state);
                    RefreshExpressionAndAnim(_state, forceImmediate: true);
                }
            }
        }

        private void StepCelebrationCheer(float dt)
        {
            _celebrationCheerTimer = Mathf.Max(0f, _celebrationCheerTimer - dt);
            CurrentSpeed = 0f;
            needs.mood = 100f;
            FacePositionXZ(_celebrationFaceTarget, dt);
            float hop = Mathf.Abs(Mathf.Sin((_celebrationCheerTimer + (GetInstanceID() & 7) * 0.35f) * 6.5f)) * 0.16f;
            Vector3 p = transform.position;
            p.y = _celebrationBaseY + hop;
            transform.position = p;
            if (_facade != null && _facade.ExpressionController != null)
            {
                _facade.ExpressionController.SetExpression(TuanziExpressionController.TuanziExpression.Happy);
            }
            if (_celebrationCheerTimer <= 0f)
            {
                EndCelebrationCheer(restorePose: true);
            }
        }

        private static IWorldLoopModifiers GetWorldLoopModifiers()
        {
            var wl = TownWorldLoopRegistry.Current;
            return TownWorldLoopRegistry.IsAlive(wl) ? wl : null;
        }

        private void StepWindTumble(float dt)
        {
            if (dt <= 0f) return;
            TickSpecialCareTimer(dt);
            _windTumbleTimer = Mathf.Max(0f, _windTumbleTimer - dt);
            float progress = _windTumbleDuration > 0.001f ? 1f - (_windTumbleTimer / _windTumbleDuration) : 1f;
            float curSpeed = _windTumbleSpeed * Mathf.Lerp(1.18f, 0.35f, progress);

            Vector3 currentGround = _windTumbleGroundPos;
            Vector3 candidate = currentGround + _windTumbleDir * (curSpeed * dt);
            candidate = ClampToPlayableXZ(candidate, BoundsMin, BoundsMax);

            // Keep strictly inside walkable NavMesh and away from buildings/boundaries.
            if (NavMesh.Raycast(currentGround, candidate, out NavMeshHit hitEdge, _walkableAreaMask))
            {
                Vector3 normal = new Vector3(hitEdge.normal.x, 0f, hitEdge.normal.z);
                if (normal.sqrMagnitude > 0.0001f)
                {
                    normal.Normalize();
                    _windTumbleDir = Vector3.Reflect(_windTumbleDir, normal);
                    _windTumbleDir.y = 0f;
                    if (_windTumbleDir.sqrMagnitude > 0.0001f) _windTumbleDir.Normalize();
                }
                else
                {
                    _windTumbleDir = -_windTumbleDir;
                }
                candidate = Vector3.Lerp(currentGround, hitEdge.position, 0.5f);
            }

            if (NavMesh.SamplePosition(candidate, out NavMeshHit navHit, 0.45f, _walkableAreaMask))
            {
                Vector3 clamped = ClampToPlayableXZ(navHit.position, BoundsMin, BoundsMax);
                if (NavMesh.SamplePosition(clamped, out NavMeshHit verifiedHit, 0.45f, _walkableAreaMask))
                {
                    Vector3 verifiedPos = verifiedHit.position;
                    if (verifiedPos.x >= BoundsMin.x && verifiedPos.x <= BoundsMax.x &&
                        verifiedPos.z >= BoundsMin.y && verifiedPos.z <= BoundsMax.y)
                    {
                        _windTumbleGroundPos = verifiedPos;
                        _lastSafePosition = verifiedPos;
                    }
                    else
                    {
                        _windTumbleDir = -_windTumbleDir;
                    }
                }
                else
                {
                    _windTumbleDir = -_windTumbleDir;
                }
            }
            else
            {
                _windTumbleDir = -_windTumbleDir;
            }

            float hopY = Mathf.Abs(Mathf.Sin(progress * Mathf.PI * 3.0f)) * 0.92f;
            Vector3 rollAxis = _windRollAxis;
            if (rollAxis.sqrMagnitude < 0.0001f) rollAxis = Vector3.forward;
            rollAxis.Normalize();
            _windTumbleRollAngle += curSpeed * dt * 220f;
            // Ease the body back upright before restoring agent control at ground level.
            float settle = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.78f, 1f, progress));
            float angle = Mathf.Lerp(_windTumbleRollAngle, _windTumbleLandingAngle, settle);
            Quaternion rollRot = Quaternion.AngleAxis(angle, rollAxis) * Quaternion.Euler(0f, _windTumbleBaseYaw, 0f);
            // Roll around the Tuanzi's body center (y=0.48m) so head/sprout never dips below the ground plane.
            const float bodyCenterHeight = 0.48f;
            transform.rotation = rollRot;
            transform.position = _windTumbleGroundPos + Vector3.up * (bodyCenterHeight + hopY) - rollRot * (Vector3.up * bodyCenterHeight);
            CurrentSpeed = curSpeed;

            if (_windTumbleTimer <= 0f)
            {
                EndWindTumble(snapToNav: true);
                ShowQuipInternal(PickCategoryQuip(QuipCategory.Dizzy, new[] { "呼~ 骨碌碌转晕啦 @_@" }), BubbleIcon.Dizzy, BubbleTone.Neutral);
            }
        }

        /// <summary>Monotonic count of single EditMode animation phase advances performed by StepSimulation (P1-14).</summary>
        public int EditModeMotionStepCount { get; private set; }

        private void StepWorkMotionEditModeOnce(float editDt)
        {
            if (Application.isPlaying || editDt <= 0f || _facade == null) return;
            _facade.StepWorkMotionEditMode(editDt);
            EditModeMotionStepCount++;
        }

        /// <summary>Advances the autonomous AI, needs drain/recovery, navigation, and bubble animations by dt seconds.</summary>
        public void StepSimulation(float dt)
        {
            if (!_initialized)
            {
                EnsureInitialized();
            }

            if (dt <= 0f) return;
            TickSpecialCareTimer(dt);

            if (_pendingAnimResync)
            {
                ResyncRecoveredAnimation();
            }

            if (_moodBubble != null)
            {
                _moodBubble.StepVisual(dt);
            }

            if (_grabWakeGraceTimer > 0f)
            {
                _grabWakeGraceTimer = Mathf.Max(0f, _grabWakeGraceTimer - dt);
            }
            if (_roadQuipCooldownTimer > 0f)
            {
                _roadQuipCooldownTimer = Mathf.Max(0f, _roadQuipCooldownTimer - dt);
            }
            if (_hungryReminderTimer > 0f)
            {
                _hungryReminderTimer = Mathf.Max(0f, _hungryReminderTimer - dt);
            }

            if (_state == TuanziAIState.GrabbedInterrupted)
            {
                CurrentSpeed = 0f;
                IsOnRoad = false;
                return;
            }

            var worldLoop = GetWorldLoopModifiers();
            if (worldLoop != null && worldLoop.LockMoodFull)
            {
                needs.mood = 100f;
            }

            ValidateRuntimeBuildings();
            ValidateIndoorBuildingState();
            ResetEditModeDoorStepGuard();

            float simDt = dt * Mathf.Max(0f, SimulationSpeedMultiplier);
            _windRecovery = Mathf.Max(0f, _windRecovery - simDt);
            FirstPersonViewContext.ActiveSimulationTimeScale = Mathf.Max(0f, SimulationSpeedMultiplier);
            _serveTime=Mathf.Max(0,_serveTime-simDt);
            _nextOuting-=simDt;
            if(OnOuting)
            {
                // In edit mode the released door still needs its remaining closing ticks.
                StepEditModeClosingDoorIfNeeded(simDt);
                StepOuting(dt,simDt);
                needs.ClampAll();
                _prevFramePos=transform.position;
                return;
            }

            if (_windTumbleTimer > 0f)
            {
                float remainingStep = simDt;
                while (remainingStep > 0.0001f && _windTumbleTimer > 0f)
                {
                    float sub = Mathf.Min(remainingStep, 0.05f);
                    StepWindTumble(sub);
                    remainingStep -= sub;
                }
                if (worldLoop != null && worldLoop.LockMoodFull) needs.mood = 100f;
                needs.ClampAll();
                _prevFramePos = transform.position;
                return;
            }

            if (IsSoakingInOnsen)
            {
                StepOnsenSoak(dt, simDt);
                if (worldLoop != null && worldLoop.LockMoodFull) needs.mood = 100f;
                needs.ClampAll();
                _prevFramePos = transform.position;
                return;
            }

            if (_celebrationCheerTimer > 0f)
            {
                StepCelebrationCheer(dt);
                needs.ClampAll();
                _prevFramePos = transform.position;
                return;
            }

            if (_indoorPhase == IndoorPhase.WalkingOut)
            {
                _stateTimer += simDt;
                bool stillWalkingOut = StepIndoorWalkOut(dt, simDt);
                if (stillWalkingOut)
                {
                    if (worldLoop != null && worldLoop.LockMoodFull) needs.mood = 100f;
                    needs.ClampAll();
                    RefreshExpressionAndAnim(_state, forceImmediate: false);
                    StepEditModeClosingDoorIfNeeded(simDt);
                    StepWorkMotionEditModeOnce(simDt > 0f ? dt : 0f);
                    _prevFramePos = transform.position;
                    return;
                }
            }

            _stateTimer += simDt;

            switch (_state)
            {
                case TuanziAIState.Idle:
                    StepIdle(simDt);
                    break;
                case TuanziAIState.Wander:
                    StepWander(dt, simDt);
                    break;
                case TuanziAIState.GoToWork:
                    StepGoToWork(dt, simDt);
                    break;
                case TuanziAIState.Working:
                    StepWorking(dt, simDt);
                    break;
                case TuanziAIState.SeekFood:
                    StepSeekFood(dt, simDt);
                    break;
                case TuanziAIState.SeekRest:
                    StepSeekRest(dt, simDt);
                    break;
                case TuanziAIState.SlackSleep:
                    StepSlackSleep(simDt);
                    break;
                case TuanziAIState.PoutStrike:
                    StepPoutStrike(simDt);
                    break;
            }

            if (worldLoop != null && worldLoop.LockMoodFull)
            {
                needs.mood = 100f;
            }

            needs.ClampAll();

            if (_state != TuanziAIState.GrabbedInterrupted)
            {
                RefreshExpressionAndAnim(_state, forceImmediate: false);
                StepEditModeClosingDoorIfNeeded(simDt);
                StepWorkMotionEditModeOnce(simDt > 0f ? dt : 0f);
            }

            _prevFramePos = transform.position;
        }

        /// <summary>Re-evaluates tracked workplace and need targets when buildings move, finish, or upgrade.</summary>
        public void OnBuildingUpdatedOrRelocated()
        {
            if (!_initialized) EnsureInitialized();

            if (!ReferenceEquals(_targetNeedBuilding, null) &&
                (!TownBuildingRegistry.IsAlive(_targetNeedBuilding) || _targetNeedBuilding.IsHiddenForRelocation))
            {
                if (IsInsideOrTransitioningInterior && ReferenceEquals(_indoorBuilding, _targetNeedBuilding))
                {
                    ForceExitInteriorImmediate(snapToNav: true);
                }
                _targetNeedBuilding = null;
                _needActionArrived = false;
                if (_state == TuanziAIState.SeekFood || _state == TuanziAIState.SeekRest)
                {
                    EnterState(TuanziAIState.Idle, "NeedBuildingRelocating");
                }
            }

            if (ReferenceEquals(_assignedBuilding, null)) return;

            if (!TownBuildingRegistry.IsAlive(_assignedBuilding))
            {
                OnBuildingDemolished("AssignedBuildingDestroyed");
                return;
            }

            if (_assignedBuilding.IsHiddenForRelocation)
            {
                if (IsInsideOrTransitioningInterior && ReferenceEquals(_indoorBuilding, _assignedBuilding))
                {
                    ForceExitInteriorImmediate(snapToNav: true);
                }
                else if (IsInsideOrTransitioningInterior && _indoorBuilding != null && !ReferenceEquals(_indoorBuilding, _assignedBuilding))
                {
                    ForceExitInteriorImmediate(snapToNav: true);
                }
                ReleaseReservedWorkSlot();
                if (_state == TuanziAIState.GoToWork || _state == TuanziAIState.Working)
                {
                    EnterState(TuanziAIState.Idle, "BuildingRelocating");
                }
                return;
            }

            if (IsInsideOrTransitioningInterior && (ReferenceEquals(_indoorBuilding, _assignedBuilding) || (_state == TuanziAIState.Working && _indoorBuilding != null)))
            {
                // Re-acquire fresh interior workstation coordinates after building relocation, reassignment, or level upgrade.
                ForceExitInteriorImmediate(snapToNav: true);
            }

            TuanziProfessionId resolved = TuanziProfessionCatalogSO.ResolveProfessionForBuilding(
                _assignedBuilding.BuildingId,
                _assignedBuilding.IsConstructed);

            if (resolved != CurrentProfession)
            {
                SetProfession(resolved, _assignedBuilding, showBubble: false);
            }

            if (_state == TuanziAIState.GoToWork || _state == TuanziAIState.Working || _state == TuanziAIState.Idle)
            {
                Vector3 slotPos = ReserveOrGetDestination(_assignedBuilding, reserveSlot: true);
                float distToSlot = XZDistance(transform.position, slotPos);
                float distToEntrance = XZDistance(transform.position, _assignedBuilding.EntranceWorldPosition);
                bool withinArrival = distToSlot <= Mathf.Max(DefaultArrivalDistance, _assignedBuilding.DropZoneRadius * 0.75f) ||
                                     distToEntrance <= _assignedBuilding.DropZoneRadius + 0.35f;

                if (_state == TuanziAIState.Working && withinArrival)
                {
                    _currentMoveTarget = slotPos;
                    return;
                }

                EnterGoToWorkOrWorking(_assignedBuilding, "BuildingUpdated");
            }
        }

        /// <summary>Clears workplace assignment when the assigned building is demolished or unassigned.</summary>
        public void OnBuildingDemolished(string reason)
        {
            bool hadAssignment = !ReferenceEquals(_assignedBuilding, null) ||
                                 _state == TuanziAIState.GoToWork ||
                                 _state == TuanziAIState.Working;

            if (IsInsideOrTransitioningInterior &&
                (ReferenceEquals(_indoorBuilding, _assignedBuilding) ||
                 _indoorBuilding == null ||
                 !TownBuildingRegistry.IsAlive(_indoorBuilding)))
            {
                ForceExitInteriorImmediate(snapToNav: true);
            }
            ReleaseReservedWorkSlot();
            _assignedBuilding = null;
            serializedAssignedBuilding = null;
            _pendingDropBuilding = null;
            _pendingDropIsCareVisit = false;

            if (!hadAssignment)
            {
                return;
            }

            if (CurrentProfession != TuanziProfessionId.Citizen)
            {
                SetProfession(TuanziProfessionId.Citizen, null, showBubble: false);
            }

            if (_state == TuanziAIState.GoToWork || _state == TuanziAIState.Working)
            {
                string quip = !string.IsNullOrEmpty(reason) ? reason : "咦? 房子不见啦!";
                ShowQuipInternal(quip, BubbleIcon.Sparkle, BubbleTone.Neutral);
                EnterState(TuanziAIState.Idle, string.IsNullOrEmpty(reason) ? "BuildingDemolished" : reason);
            }
        }

        /// <summary>Refreshes NavMesh position and pathing when roads or walkable surfaces update.</summary>
        public void OnNavMeshUpdated()
        {
            if (_state == TuanziAIState.GrabbedInterrupted) return;
            _bypassSeconds = 0f;
            if (_boarded || _seatedMeal) return;
            if (IsInsideOrTransitioningInterior || IsSoakingInOnsen || _windTumbleTimer > 0f)
            {
                RefreshIndoorSafeAnchorOnNavMeshUpdate();
                return;
            }
            if (_agent == null || !_agent.enabled) return;

            if (!_agent.isOnNavMesh || !NavMesh.SamplePosition(transform.position, out _, 0.6f, _walkableAreaMask))
            {
                if (TryFindNearestWalkablePosition(transform.position, BoundsMin, BoundsMax, out Vector3 safePos, _lastSafePosition))
                {
                    _agent.Warp(safePos);
                }
            }

            if (_agent.isOnNavMesh && IsMovingState(_state) && !_needActionArrived)
            {
                if (TryFindNearestWalkablePosition(_currentMoveTarget, BoundsMin, BoundsMax, out Vector3 targetSafe, _lastSafePosition))
                {
                    _agent.SetDestination(targetSafe);
                }
            }
        }

        public static bool TryFindNearestWalkablePosition(
            Vector3 desiredPos,
            Vector2 boundsMin,
            Vector2 boundsMax,
            out Vector3 safePos,
            Vector3? fallbackHint = null)
        {
            int walkableMask = BuildWalkableMask();
            Vector3 clampedDesired = ClampToPlayableXZ(desiredPos, boundsMin, boundsMax);

            if (TrySampleWithinBounds(clampedDesired, boundsMin, boundsMax, walkableMask, out safePos))
            {
                return true;
            }

            if (fallbackHint.HasValue)
            {
                Vector3 clampedHint = ClampToPlayableXZ(fallbackHint.Value, boundsMin, boundsMax);
                if (TrySampleWithinBounds(clampedHint, boundsMin, boundsMax, walkableMask, out safePos))
                {
                    return true;
                }
            }

            safePos = clampedDesired;
            return false;
        }

        public void SetPersistentIdentity(string persistentId, int instanceId, string displayName)
        {
            if (!string.IsNullOrEmpty(persistentId)) _persistentId = persistentId;
            if (instanceId != 0)
            {
                _savedInstanceId = instanceId;
                _lastSavedInstanceId = Mathf.Max(_lastSavedInstanceId, instanceId);
            }
            EnsurePersistentIdentity();
            if (!string.IsNullOrEmpty(displayName))
            {
                if (_facade == null) _facade = GetComponent<TuanziVisualFacade>();
                _facade?.SetDisplayName(displayName);
            }
            EnsureLocomotionProfile(forceRefresh: true);
        }

        private void EnsurePersistentIdentity()
        {
            if (string.IsNullOrEmpty(_persistentId)) _persistentId = Guid.NewGuid().ToString("N");
            if (_savedInstanceId == 0) _savedInstanceId = checked(++_lastSavedInstanceId);
        }

        public string CaptureStateJson() => JsonUtility.ToJson(CaptureSavePayload());

        internal TownTuanziSaveRecord CapturePopulationRecord()
        {
            var payload = CaptureSavePayload();
            // Record the surface position, including when a NavMesh rebuild has shifted it slightly.
            if (TryFindNearestWalkablePosition(payload.position, BoundsMin, BoundsMax, out Vector3 position, _lastSafePosition))
                payload.position = position;
            return new TownTuanziSaveRecord
            {
                persistentId = payload.persistentId,
                instanceId = payload.instanceId,
                displayName = payload.displayName,
                bodyTint = payload.bodyTint,
                hasBodyTint = payload.hasBodyTint,
                stateJson = JsonUtility.ToJson(payload)
            };
        }

        private TuanziSavePayload CaptureSavePayload()
        {
            EnsureInitialized();
            Vector3 savePos = _seatedMeal ? _mealGround : _boarded ? _returnSpot : (IsSoakingInOnsen || IsInsideOrTransitioningInterior) ? _lastSafePosition : transform.position;
            TuanziProfessionId saveProf = _hasPreOnsenProfession
                ? _preOnsenProfession
                : (_celebrationEquippedCrown ? _preCelebrationProfession : CurrentProfession);
            return new TuanziSavePayload
            {
                persistentId = PersistentId,
                instanceId = SavedInstanceId,
                displayName = DisplayName,
                bodyTint = BodyTint,
                hasBodyTint = _facade?.ExpressionController != null,
                position = savePos,
                yaw = transform.eulerAngles.y,
                professionId = (int)saveProf,
                plantId = (int)CurrentPlant,
                preferCustomPlant = _wardrobe != null && _wardrobe.PreferCustomPlant,
                satiety = needs.satiety,
                stamina = needs.stamina,
                mood = needs.mood,
                assignedBuildingId = TownBuildingRegistry.IsAlive(_assignedBuilding) ? _assignedBuilding.BuildingId : string.Empty,
                assignedBuildingInstanceId = TownBuildingRegistry.IsAlive(_assignedBuilding) ? _assignedBuilding.InstanceId : 0,
                nappedThisShift = _nappedThisShift,
                homeInstanceId = TownBuildingRegistry.IsAlive(_home) ? _home.InstanceId : 0,
                homeBuildingId = TownBuildingRegistry.IsAlive(_home) ? _home.BuildingId : string.Empty,
                workCyclesCompleted = WorkCyclesCompleted,
                workCycleProgress = _workCycleProgress,
                primaryTrait = (int)PrimaryTrait,
                secondaryTrait = (int)SecondaryTrait
            };
        }

        public void RestoreStateJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            var payload = JsonUtility.FromJson<TuanziSavePayload>(json);
            if (payload == null) return;
            RestoreSavePayload(payload);
        }

        internal void RestoreSavePayload(TuanziSavePayload payload)
        {
            LeaveOuting();
            EnsureInitialized();
            if (_windTumbleTimer > 0f) EndWindTumble(snapToNav: false);
            if (IsSoakingInOnsen) EndOnsenSoak(snapToNav: false);
            if (IsInsideOrTransitioningInterior) ForceExitInteriorImmediate(snapToNav: false);
            if (_celebrationCheerTimer > 0f || _celebrationEquippedCrown) EndCelebrationCheer(restorePose: false);
            _isRestoringState = true;
            try
            {
                SetPersistentIdentity(payload.persistentId, payload.instanceId, payload.displayName);
                if (payload.hasBodyTint) _facade?.ExpressionController?.SetBodyTint(payload.bodyTint);
                bool onMesh = TryFindNearestWalkablePosition(payload.position, BoundsMin, BoundsMax, out Vector3 safePos);
                transform.position = safePos;
                _lastSafePosition = safePos;
                _prevFramePos = safePos;

                if (onMesh && _agent != null && _agent.enabled && _agent.Warp(safePos)) _agent.ResetPath();
                transform.rotation = Quaternion.Euler(0f, payload.yaw, 0f);

                needs.satiety = payload.satiety;
                needs.stamina = payload.stamina;
                needs.mood = payload.mood;
                needs.ClampAll();

                WorkCyclesCompleted = Mathf.Max(0, payload.workCyclesCompleted);
                _workCycleProgress = Mathf.Max(0f, payload.workCycleProgress);
                if (payload.primaryTrait > 0 && Enum.IsDefined(typeof(TuanziTraitId), payload.primaryTrait))
                {
                    TuanziTraitId sec = (payload.secondaryTrait > 0 && Enum.IsDefined(typeof(TuanziTraitId), payload.secondaryTrait))
                        ? (TuanziTraitId)payload.secondaryTrait
                        : TuanziTraitId.None;
                    SetTraits((TuanziTraitId)payload.primaryTrait, sec);
                }
                else
                {
                    EnsureTraitsAssigned();
                }

                TuanziPlantId restoredPlant = Enum.IsDefined(typeof(TuanziPlantId), payload.plantId)
                    ? (TuanziPlantId)payload.plantId
                    : TuanziPlantId.Default;
                if (_wardrobe != null)
                {
                    _wardrobe.PreferCustomPlant = payload.preferCustomPlant || restoredPlant != TuanziPlantId.Default;
                }
                SetPlant(restoredPlant);

                _nappedThisShift = payload.nappedThisShift;
                _homeAfterMeal = false;
                _home = payload.homeInstanceId > 0 ? TownBuildingRegistry.FindByInstanceId(payload.homeInstanceId) : null;
                if (!TownBuildingRegistry.IsAlive(_home) || _home.BuildingId != payload.homeBuildingId ||
                    _home.BuildingRole != TownBuildingRole.Residence) _home = null;

                ITownBuilding restoredBuilding = ResolveRestoredBuilding(
                    payload.assignedBuildingInstanceId,
                    payload.assignedBuildingId);

                TuanziProfessionId restoredProf = Enum.IsDefined(typeof(TuanziProfessionId), payload.professionId)
                    ? (TuanziProfessionId)payload.professionId
                    : TuanziProfessionId.Citizen;
                SetProfession(restoredProf, restoredBuilding, showBubble: false);
                if (_wardrobe != null && _wardrobe.PreferCustomPlant)
                {
                    _wardrobe.ClearHeadHat();
                }
            }
            finally
            {
                _isRestoringState = false;
            }

            if (_state != TuanziAIState.GrabbedInterrupted)
            {
                if (!EvaluateImmediateNeedTransitions())
                {
                    if (IsBuildingOperational(_assignedBuilding))
                    {
                        EnterGoToWorkOrWorking(_assignedBuilding, "RestoredState");
                    }
                    else
                    {
                        EnterState(TuanziAIState.Idle, "RestoredState");
                    }
                }
                RefreshExpressionAndAnim(_state, forceImmediate: true);
            }
        }

        // ---------------------------------------------------------------------
        // FSM State Stepping
        // ---------------------------------------------------------------------

        private void StepIdle(float simDt)
        {
            CurrentSpeed = 0f;
            SyncStationaryNavPosition();

            needs.mood -= IdleMoodDrain * simDt;
            needs.ClampAll();

            if (EvaluateImmediateNeedTransitions()) return;
            if (TryTriggerPlayfulSlack(simDt)) return;

            if (IsBuildingOperational(_assignedBuilding))
            {
                EnterGoToWorkOrWorking(_assignedBuilding, "ResumeAssignedWork");
                return;
            }

            if (_playTime>0) { _playTime-=simDt; return; }
            if (_stateTimer >= _idleDuration)
            {
                if(IsFreeResident && _nextOuting<=0 && LeisureSeat.All.Count>0)
                {
                    _nextOuting=UnityEngine.Random.Range(3f,8f);
                    if(TryPlanOuting())return;
                }
                EnterWander();
            }
        }

        private void StepWander(float dt, float simDt)
        {
            UpdateRoadAndSpeed(allowQuip: true);

            float satDrainMul = GetWorldLoopModifiers()?.SatietyDrainMultiplier ?? 1f;
            needs.satiety -= MoveSatietyDrain * satDrainMul * simDt;
            needs.stamina -= MoveStaminaDrain * simDt;
            needs.mood -= IdleMoodDrain * 0.5f * simDt;
            needs.ClampAll();

            if (EvaluateImmediateNeedTransitions()) return;
            if (TryTriggerPlayfulSlack(simDt)) return;

            if (IsBuildingOperational(_assignedBuilding))
            {
                EnterGoToWorkOrWorking(_assignedBuilding, "AssignedWhileWandering");
                return;
            }

            UpdateStuckProgress(dt);

            bool arrived = XZDistance(transform.position, _currentMoveTarget) <= DefaultArrivalDistance ||
                           (_agent != null && _agent.enabled && _agent.isOnNavMesh &&
                            !_agent.pathPending && _agent.hasPath &&
                            _agent.remainingDistance <= _agent.stoppingDistance + 0.15f);

            if (arrived || _stuckTimer > StuckFarFailSeconds || _stateTimer >= 12.0f)
            {
                _idleDuration = UnityEngine.Random.Range(1.4f, 3.0f);
                EnterState(TuanziAIState.Idle, arrived ? "WanderCompleted" : "WanderTimeout");
                return;
            }

            StepAmbientQuip(simDt);
        }

        private void StepGoToWork(float dt, float simDt)
        {
            if (!IsBuildingOperational(_assignedBuilding))
            {
                EnterState(TuanziAIState.Idle, "NoOperationalWorkplace");
                return;
            }

            UpdateRoadAndSpeed(allowQuip: true);

            float satDrainMul = GetWorldLoopModifiers()?.SatietyDrainMultiplier ?? 1f;
            needs.satiety -= MoveSatietyDrain * satDrainMul * simDt;
            needs.stamina -= MoveStaminaDrain * simDt;
            needs.ClampAll();

            if (EvaluateImmediateNeedTransitions()) return;

            Vector3 slotPos = GetWorkApproachDestination(_assignedBuilding);
            MoveAgentToward(slotPos);

            float distToSlot = XZDistance(transform.position, slotPos);
            float distToEntrance = XZDistance(transform.position, _assignedBuilding.EntranceWorldPosition);
            bool hasInterior = HasOperationalInterior(_assignedBuilding, out _);
            float arrivalDist = hasInterior ? Mathf.Max(DefaultArrivalDistance, 0.72f) : DefaultArrivalDistance;
            bool reachedSlot = distToSlot <= arrivalDist ||
                               (_agent != null && _agent.enabled && _agent.isOnNavMesh &&
                                !_agent.pathPending && _agent.hasPath &&
                                _agent.remainingDistance <= _agent.stoppingDistance + 0.18f &&
                                distToSlot <= (hasInterior ? 0.95f : 1.25f));

            if (reachedSlot)
            {
                EnterState(TuanziAIState.Working, "ArrivedAtWorkSlot");
                return;
            }

            UpdateStuckProgress(dt);
            if (!hasInterior && _stuckTimer > StuckNearArrivalSeconds &&
                distToEntrance <= _assignedBuilding.DropZoneRadius + NearBuildingExtraRadius)
            {
                EnterState(TuanziAIState.Working, "ArrivedNearCrowdedSlot");
                return;
            }

            if (_stuckTimer > StuckFarFailSeconds)
            {
                EnterState(TuanziAIState.Idle, "WorkPathStalled");
            }
        }

        private void StepWorking(float dt, float simDt)
        {
            if (!IsBuildingOperational(_assignedBuilding))
            {
                EnterState(TuanziAIState.Idle, "WorkplaceUnavailable");
                return;
            }

            StepIndoorWorkAtWorkplace(dt, simDt);

            if (!IsTransitioningInterior)
            {
                float eff = WorkEfficiencyMultiplier;
                _workCycleProgress += simDt * eff;
                while (_workCycleProgress >= WorkCycleDuration)
                {
                    _workCycleProgress -= WorkCycleDuration;
                    WorkCyclesCompleted++;
                }

                float satDrainMul = (GetWorldLoopModifiers()?.SatietyDrainMultiplier ?? 1f) * ComputeTraitSatietyDrainMul();
                needs.satiety -= WorkSatietyDrain * satDrainMul * simDt;
                needs.stamina -= WorkStaminaDrain * ComputeTraitStaminaDrainMul() * simDt;
                needs.mood -= WorkMoodDrain * ComputeTraitMoodDrainMul() * simDt;
                needs.ClampAll();
            }

            if (EvaluateImmediateNeedTransitions()) return;
            if (TryTriggerPlayfulSlack(simDt)) return;

            if (needs.IsHungry(needsConfig) && _hungryReminderTimer <= 0f)
            {
                _hungryReminderTimer = 7.0f;
                ShowQuipInternal(PickCategoryQuip(QuipCategory.Hungry, new[] { "好饿呀... 要是有面包就好了..." }), BubbleIcon.Bread, BubbleTone.Hungry);
            }
            else
            {
                StepAmbientQuip(simDt);
            }
        }

        private void StepSeekFood(float dt, float simDt)
        {
            if (!IsBuildingOperational(_targetNeedBuilding))
            {
                EndTakeaway();
                _patioVisit = false;
                _targetNeedBuilding = FindFoodBuilding();
                _needActionArrived = false;
                _mealBonus = 0f;
                _mealEvaluatedForVisit = false;
                _mealUsedFallback = false;
                _mealMoodGainRemaining = 0f;
                if (!IsBuildingOperational(_targetNeedBuilding))
                {
                    EnterState(IsBuildingOperational(_assignedBuilding) ? TuanziAIState.GoToWork : TuanziAIState.Idle, "NoBakeryAvailable");
                    return;
                }
            }

            if (!_needActionArrived && !_collected)
            {
                StepApproachNeedBuilding(
                    dt,
                    simDt,
                    satietyDrainMul: 1.0f,
                    staminaDrainMul: 1.0f,
                    TuanziAIState.SeekFood,
                    TuanziAIState.Idle,
                    "SeekFoodStalled");
                return;
            }

            var econ = TownEconomyServiceRegistry.Current;
            bool hasEconomy = TownEconomyServiceRegistry.IsAlive(econ);

            if (hasEconomy && !_mealEvaluatedForVisit)
            {
                _mealEvaluatedForVisit = true;
                if (econ.TryConsumeCareAtBuilding(gameObject, _targetNeedBuilding, out float satietyGain, out float staminaGain,
                        out float moodGain, out var consumedResource, out int consumedAmount, out string feedback))
                {
                    _mealUsedFallback = false;
                    _mealMoodGainRemaining = moodGain;
                    if (econ.MultiStarProgressionEnabled)
                    {
                        _mealBonus = satietyGain;
                        needs.stamina += staminaGain;
                    }
                    string food = ResourceAmount.GetDisplayName(consumedResource);
                    ShowQuipInternal($"{food}真好吃! (^▽^)", BubbleIcon.Bread, BubbleTone.Happy);
                    EventBus.Publish(new TuanziConsumedFoodEvent(gameObject, _targetNeedBuilding.GameObject, consumedResource, consumedAmount, false));
                }
                else
                {
                    _mealUsedFallback = true;
                    _mealMoodGainRemaining = 0f;
                    ShowQuipInternal(PickCategoryQuip(QuipCategory.FoodSoldOut, new[] { "食物卖光啦... 先啃点干粮垫垫!" }), BubbleIcon.Bread, BubbleTone.Hungry);
                    EventBus.Publish(new EconomyActionFeedbackEvent(
                        string.IsNullOrEmpty(feedback) ? "团子先吃干粮垫垫肚子" : feedback,
                        true,
                        _targetNeedBuilding.WorldCenter + Vector3.up * 2.2f,
                        true));
                    EventBus.Publish(new TuanziConsumedFoodEvent(gameObject, _targetNeedBuilding.GameObject, consumedResource, 0, true));
                }
            }

            _wardrobe?.SetSnackInHand(true, _mealUsedFallback ? null : _targetNeedBuilding.BuildingId);
            if (!StepTakeaway(dt, simDt)) return;
            _wardrobe?.SetBiteProgress(_careSeconds);
            if (_facade?.WorkMotionDriver != null) _facade.WorkMotionDriver.MealSeconds = _careSeconds;

            float eatTarget = EatTargetSatiety;
            if (hasEconomy && _mealUsedFallback)
            {
                needs.satiety += EatRecoveryPerSec * 0.48f * simDt;
                eatTarget = Mathf.Min(EatTargetSatiety, 55f);
            }
            else
            {
                float portion = _mealBonus * Mathf.Clamp01(simDt / Mathf.Max(simDt, 3.6f - _careSeconds + simDt));
                _mealBonus -= portion;
                needs.satiety += EatRecoveryPerSec * simDt + portion;
                if (_mealMoodGainRemaining > 0f)
                {
                    float give = Mathf.Min(_mealMoodGainRemaining, 8f * simDt);
                    needs.mood += give;
                    _mealMoodGainRemaining -= give;
                }
            }
            needs.ClampAll();

            if (_careSeconds >= 3.6f && needs.satiety >= eatTarget && Mathf.Repeat(_careSeconds,1.2f) < simDt + .001f)
            {
                if (_mealMoodGainRemaining > 0f)
                {
                    needs.mood += _mealMoodGainRemaining;
                    _mealMoodGainRemaining = 0f;
                    needs.ClampAll();
                }

                _targetNeedBuilding = null;
                _needActionArrived = false;
                ShowQuipInternal(PickCategoryQuip(QuipCategory.FullHappy, new[] { "吃饱饱! 又有力气啦!" }), BubbleIcon.Sparkle, BubbleTone.Happy);

                if (_homeAfterMeal && IsBuildingOperational(_home) &&
                    HasOperationalInterior(_home, out var bedroom) && bedroom.HasVacantBed)
                {
                    StartRestVisit(_home, "HomeAfterMeal");
                }
                else if (needs.IsPouting(needsConfig))
                {
                    EnterState(TuanziAIState.PoutStrike, "StillPoutingAfterMeal");
                }
                else if (needs.IsExhausted(needsConfig) && _grabWakeGraceTimer <= 0f)
                {
                    if (!TryStartSeekRest("ExhaustedAfterMeal"))
                    {
                        EnterState(TuanziAIState.SlackSleep, "ExhaustedAfterMeal");
                    }
                }
                else if (IsBuildingOperational(_assignedBuilding))
                {
                    EnterGoToWorkOrWorking(_assignedBuilding, "FinishedEating");
                }
                else
                {
                    EnterState(TuanziAIState.Idle, "FinishedEating");
                }
            }
        }

        private void StepSeekRest(float dt, float simDt)
        {
            if (!IsBuildingOperational(_targetNeedBuilding))
            {
                _targetNeedBuilding = FindRestBuilding();
                _needActionArrived = false;
                if (!IsBuildingOperational(_targetNeedBuilding))
                {
                    EnterState(TuanziAIState.SlackSleep, "NoCottageFallbackSlack");
                    return;
                }
            }

            if (!_needActionArrived)
            {
                StepApproachNeedBuilding(
                    dt,
                    simDt,
                    satietyDrainMul: 0.5f,
                    staminaDrainMul: 0f,
                    TuanziAIState.SeekRest,
                    TuanziAIState.SlackSleep,
                    "SeekRestStalled");
                return;
            }

            if (!StepCareAtDestination(dt, simDt)) return;

            var econ = TownEconomyServiceRegistry.Current;
            bool hasEconomy = TownEconomyServiceRegistry.IsAlive(econ);
            if (_targetNeedBuilding.BuildingId == "B_CornerCafe")
            {
                if (hasEconomy && econ.TryConsumeCareAtBuilding(gameObject, _targetNeedBuilding, out float satietyGain,
                    out float staminaGain, out float moodGain, out _, out _, out string feedback))
                {
                    needs.satiety += satietyGain;
                    needs.stamina += staminaGain;
                    needs.mood += moodGain;
                    needs.ClampAll();
                    EventBus.Publish(new EconomyActionFeedbackEvent(feedback, false, _targetNeedBuilding.WorldCenter + Vector3.up * 2.2f, true));
                    if (!needs.IsExhausted(needsConfig) && !needs.IsPouting(needsConfig))
                    {
                        FinishRestAndResume("喝杯咖啡，精神好多啦!");
                        return;
                    }
                }
                _targetNeedBuilding = FindRestBuilding(allowCafe: false);
                _needActionArrived = false;
                if (!IsBuildingOperational(_targetNeedBuilding)) EnterState(TuanziAIState.SlackSleep, "CafeUnavailable");
                return;
            }

            if (_targetNeedBuilding.BuildingId == "B_OnsenBathhouse")
            {
                if (TryEnterOnsenSoak(_targetNeedBuilding, showQuip: true))
                {
                    return;
                }
                _targetNeedBuilding = FindRestBuilding(allowCafe: true, allowOnsen: false);
                _needActionArrived = false;
                if (!IsBuildingOperational(_targetNeedBuilding)) EnterState(TuanziAIState.SlackSleep, "OnsenFullFallback");
                return;
            }

            bool isPlaza = _targetNeedBuilding.BuildingId == "B_TownPlaza";
            if (isPlaza)
            {
                bool plazaStaminaRecovery = hasEconomy && econ.MultiStarProgressionEnabled;
                if (plazaStaminaRecovery) needs.stamina += CottageRestStaminaPerSec * 0.5f * simDt;
                needs.mood += PlazaCheerMoodPerSec * simDt;
                needs.ClampAll();

                if (needs.mood >= Mathf.Max(PoutRecoverMood, 78f) && (!plazaStaminaRecovery || !needs.IsExhausted(needsConfig)))
                {
                    FinishRestAndResume("心情变好啦! (^‿^)");
                }
            }
            else
            {
                float cottageLevelBonus = 1f + 0.15f * Mathf.Max(0, _targetNeedBuilding.Level - 1);
                float residenceBonus = hasEconomy ? econ.GetResidenceStaminaBonusMultiplier(_targetNeedBuilding) : 1f;
                float synergyRestMul = BuildingSynergyRegistry.IsAlive(BuildingSynergyRegistry.Current)
                    ? BuildingSynergyRegistry.Current.GetRestRecoveryMultiplier(_targetNeedBuilding) : 1f;
                float seasonRestMul = TownSeasonServiceRegistry.IsAlive(TownSeasonServiceRegistry.Current)
                    ? TownSeasonServiceRegistry.Current.RestRecoveryMultiplier : 1f;
                float traitRestMul = ComputeTraitRestRecoveryMul();
                float totalRestMul = cottageLevelBonus * residenceBonus * synergyRestMul * seasonRestMul * traitRestMul;
                float villaMoodBonus = hasEconomy ? econ.GetResidenceMoodBonus(_targetNeedBuilding) : 0f;
                float moodRateMul = villaMoodBonus > 0f ? 2.2f : 1f;
                needs.stamina += CottageRestStaminaPerSec * totalRestMul * simDt;
                needs.mood += CottageRestMoodPerSec * moodRateMul * synergyRestMul * seasonRestMul * simDt;
                needs.ClampAll();

                if (_careSeconds >= 6f && needs.stamina >= RestTargetStamina && !needs.IsPouting(needsConfig))
                    _gettingUp = true;
                if (AtBed)
                {
                    // Remember a real stay, never an attempted visit or a temporary overflow bed.
                    if (!TownBuildingRegistry.IsAlive(_home)) _home = _targetNeedBuilding;
                    _nappedThisShift = false;
                    _recline = Mathf.MoveTowards(_recline, _gettingUp ? 0 : 1, simDt / 1.15f);
                    PoseOnBed();
                }
                if (_gettingUp && _recline <= 0f)
                {
                    if (villaMoodBonus > 0f)
                    {
                        needs.mood += villaMoodBonus;
                        needs.ClampAll();
                        FinishRestAndResume("在花园别墅睡得好香，心情满分! (^▽^)");
                    }
                    else
                    {
                        FinishRestAndResume("睡醒啦! 精神百倍!");
                    }
                }
            }
        }

        private void StepApproachNeedBuilding(
            float dt,
            float simDt,
            float satietyDrainMul,
            float staminaDrainMul,
            TuanziAIState activeState,
            TuanziAIState stalledFallbackState,
            string stalledReason)
        {
            if (IsInsideOrTransitioningInterior && ReferenceEquals(_targetNeedBuilding, _indoorBuilding))
            {
                BeginNeedCareAtTarget(activeState);
                return;
            }

            UpdateRoadAndSpeed(allowQuip: true);
            float satDrainMul = GetWorldLoopModifiers()?.SatietyDrainMultiplier ?? 1f;
            needs.satiety -= MoveSatietyDrain * satietyDrainMul * satDrainMul * simDt;
            needs.stamina -= MoveStaminaDrain * staminaDrainMul * simDt;
            needs.ClampAll();

            Vector3 targetPos = _patioVisit ? _patioPosition : GetNeedApproachDestination(_targetNeedBuilding, activeState);
            MoveAgentToward(targetPos);

            float distToEntrance = XZDistance(transform.position, _targetNeedBuilding.EntranceWorldPosition);
            bool arrived = XZDistance(transform.position, targetPos) <= Mathf.Max(DefaultArrivalDistance, _targetNeedBuilding.DropZoneRadius * 0.85f) ||
                           (_agent != null && _agent.enabled && _agent.isOnNavMesh &&
                            !_agent.pathPending && _agent.hasPath &&
                            _agent.remainingDistance <= _agent.stoppingDistance + 0.25f &&
                            distToEntrance <= _targetNeedBuilding.DropZoneRadius + 0.65f);

            UpdateStuckProgress(dt);
            if ((UsesCareRoom || _patioVisit ? XZDistance(transform.position, targetPos) <= 0.65f : arrived) || (!UsesCareRoom && !_patioVisit && _stuckTimer > StuckNearArrivalSeconds &&
                            distToEntrance <= _targetNeedBuilding.DropZoneRadius + NearBuildingExtraRadius))
            {
                BeginNeedCareAtTarget(activeState);
            }
            else if (_stuckTimer > StuckFarFailSeconds)
            {
                _targetNeedBuilding = null;
                EnterState(stalledFallbackState, stalledReason);
            }
        }

        private void StepSlackSleep(float simDt)
        {
            CurrentSpeed = 0f;
            SyncStationaryNavPosition();

            needs.stamina += SlackSleepStaminaPerSec * simDt;
            needs.ClampAll();

            if (_stateTimer >= SlackMinDuration && needs.stamina >= SlackWakeStamina)
            {
                _grabWakeGraceTimer = Mathf.Max(_grabWakeGraceTimer, GrabWakeGraceSeconds * 0.5f);
                ShowQuipInternal(PickCategoryQuip(QuipCategory.WakeUp, new[] { "睡饱啦! 继续加油~" }), BubbleIcon.Sparkle, BubbleTone.Happy);

                if (IsBuildingOperational(_assignedBuilding))
                {
                    EnterGoToWorkOrWorking(_assignedBuilding, "WokeFromSlackSleep");
                }
                else
                {
                    EnterState(TuanziAIState.Idle, "WokeFromSlackSleep");
                }
            }
        }

        private void StepPoutStrike(float simDt)
        {
            CurrentSpeed = 0f;
            SyncStationaryNavPosition();

            if (_stateTimer >= PoutStrikeDuration)
            {
                needs.mood = Mathf.Max(needs.mood, PoutRecoverMood);
                needs.ClampAll();
                ShowQuipInternal(PickCategoryQuip(QuipCategory.Forgive, new[] { "好吧... 原谅你啦~" }), BubbleIcon.Sparkle, BubbleTone.Happy);

                if (IsBuildingOperational(_assignedBuilding))
                {
                    EnterGoToWorkOrWorking(_assignedBuilding, "PoutStrikeEnded");
                }
                else
                {
                    EnterState(TuanziAIState.Idle, "PoutStrikeEnded");
                }
            }
        }

        // ---------------------------------------------------------------------
        // Needs Evaluation & Transition Helpers
        // ---------------------------------------------------------------------

        private bool EvaluateImmediateNeedTransitions()
        {
            if (needs.IsPouting(needsConfig))
            {
                if (_state != TuanziAIState.PoutStrike &&
                    _state != TuanziAIState.SeekFood &&
                    _state != TuanziAIState.SeekRest)
                {
                    var cafe = FindAvailableCafe();
                    if (IsBuildingOperational(cafe))
                    {
                        StartRestVisit(cafe, "LowMood");
                        return true;
                    }
                    EnterState(TuanziAIState.PoutStrike, "LowMood");
                    ShowQuipInternal(PickCategoryQuip(QuipCategory.PoutStrike, new[] { "哼! 不开心了要罢工!" }), BubbleIcon.Pout, BubbleTone.Pout);
                    return true;
                }
                return false;
            }

            if (needs.IsExhausted(needsConfig) && _grabWakeGraceTimer <= 0f)
            {
                if (_state != TuanziAIState.SeekRest && _state != TuanziAIState.SlackSleep)
                {
                    if (_state == TuanziAIState.Working && TryEatBeforeLongWalkHome()) return true;
                    if (!TryStartSeekRest("LowStamina"))
                    {
                        EnterState(TuanziAIState.SlackSleep, "ExhaustedSlackSleep");
                        ShowQuipInternal(PickCategoryQuip(QuipCategory.Sleepy, new[] { "好困呀... 原地眯一会 zzz" }), BubbleIcon.Sleep, BubbleTone.Sleep);
                    }
                    return true;
                }
                return false;
            }

            if (needs.IsHungry(needsConfig))
            {
                if (_state != TuanziAIState.SeekFood && _state != TuanziAIState.SeekRest)
                {
                    if (TryStartSeekFood("LowSatiety"))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool TryTriggerPlayfulSlack(float simDt)
        {
            // A nap during doorway traversal aborts entry. Repeated workplace naps
            // can also refill stamina indefinitely and prevent the trip home.
            if (_grabWakeGraceTimer > 0f || IsTransitioningInterior) return false;
            bool onShift = _state == TuanziAIState.Working && IsBuildingOperational(_home);
            if (onShift && _nappedThisShift) return false;
            _slackCheckTimer += simDt;
            if (_slackCheckTimer < SlackCheckInterval) return false;

            _slackCheckTimer = 0f;
            if (needs.stamina < 50f && UnityEngine.Random.value < SlackChanceBelowHalfStamina * ComputeTraitSlackChanceMul())
            {
                if (onShift) _nappedThisShift = true;
                EnterState(TuanziAIState.SlackSleep, "PlayfulSlacking");
                ShowQuipInternal(PickCategoryQuip(QuipCategory.Sleepy, new[] { "偷偷打个盹~ zzz" }), BubbleIcon.Sleep, BubbleTone.Sleep);
                return true;
            }
            return false;
        }

        // On very long routes the hungry speed penalty can double the walk.
        // Use the ordinary food service before leaving if it is close and stocked.
        private bool TryEatBeforeLongWalkHome()
        {
            if (!IsBuildingOperational(_home) || !HasOperationalInterior(_home, out var room) ||
                !room.HasVacantBed || !IsBuildingOperational(_assignedBuilding)) return false;
            float distance = XZDistance(transform.position, _home.EntranceWorldPosition);
            float hungry = needsConfig != null ? needsConfig.hungryThreshold : 25f;
            float walkSeconds = distance / Mathf.Max(.1f, BaseMoveSpeed * PersonalMoveSpeedMultiplier * .78f);
            float cost = walkSeconds * MoveSatietyDrain * .5f * (GetWorldLoopModifiers()?.SatietyDrainMultiplier ?? 1f);
            if (needs.satiety - cost >= hungry || cost < hungry * .5f) return false;
            var service = TownEconomyServiceRegistry.Current;
            var food = FindFoodBuilding();
            if (!IsBuildingOperational(food) || XZDistance(transform.position, food.EntranceWorldPosition) > distance * .2f ||
                !TownEconomyServiceRegistry.IsAlive(service) || !service.CanConsumeCareAtBuilding(food)) return false;
            if (!TryStartSeekFood("MealBeforeCommute", food)) return false;
            _homeAfterMeal = true;
            return true;
        }

        private bool TryStartSeekFood(string reason, ITownBuilding foodBuilding = null)
        {
            foodBuilding ??= FindFoodBuilding();
            if (!IsBuildingOperational(foodBuilding)) return false;

            _targetNeedBuilding = foodBuilding;
            _needActionArrived = false;
            EnterState(TuanziAIState.SeekFood, reason);
            ShowQuipInternal($"好饿呀! 去{foodBuilding.DisplayName}恰饭!", BubbleIcon.Bread, BubbleTone.Hungry);
            return true;
        }

        private bool TryStartSeekRest(string reason)
        {
            var restBuilding = FindRestBuilding();
            if (!IsBuildingOperational(restBuilding)) return false;

            StartRestVisit(restBuilding, reason);
            return true;
        }

        private void StartRestVisit(ITownBuilding building, string reason)
        {
            _targetNeedBuilding = building;
            _needActionArrived = false;
            EnterState(TuanziAIState.SeekRest, reason);
            ShowQuipInternal($"去{building.DisplayName}歇会儿~", BubbleIcon.Sleep, BubbleTone.Sleep);
        }

        private ITownBuilding FindFoodBuilding()
        {
            var econ = TownEconomyServiceRegistry.Current;
            if (!TownEconomyServiceRegistry.IsAlive(econ) || !econ.MultiStarProgressionEnabled)
                return FindNearestBuildingSafe("B_CozyBakery");

            ITownBuilding nearest = null;
            ITownBuilding nearestStocked = null;
            float nearestDistance = float.MaxValue;
            float stockedDistance = float.MaxValue;
            foreach (var building in TownBuildingRegistry.Buildings)
            {
                if (!IsBuildingOperational(building) || !IsFoodBuilding(building.BuildingId)) continue;
                float distance = XZDistance(transform.position, building.EntranceWorldPosition);
                if (distance < nearestDistance)
                {
                    nearest = building;
                    nearestDistance = distance;
                }
                if (distance >= stockedDistance || !econ.CanConsumeCareAtBuilding(building)) continue;
                nearestStocked = building;
                stockedDistance = distance;
            }
            return nearestStocked ?? nearest;
        }

        private ITownBuilding FindRestBuilding(bool allowCafe = true, bool allowOnsen = true)
        {
            // A returning resident prefers their own house. Never reserve a bed while away.
            if (needs.IsExhausted(needsConfig) && IsBuildingOperational(_home) &&
                HasOperationalInterior(_home, out var homeRoom) && homeRoom.HasVacantBed)
                return _home;
            ITownBuilding cottage = null, vacant = null;
            float closest = float.MaxValue, available = float.MaxValue;
            foreach (var house in TownBuildingRegistry.Buildings)
            {
                if (!IsBuildingOperational(house) || house.BuildingRole != TownBuildingRole.Residence ||
                    !HasOperationalInterior(house, out var room)) continue;
                float distance = XZDistance(transform.position, house.EntranceWorldPosition);
                if (distance < closest) { closest = distance; cottage = house; }
                if (distance < available && room.HasVacantBed) { available = distance; vacant = house; }
            }
            if (vacant != null && needs.IsExhausted(needsConfig)) return vacant;
            var econ = TownEconomyServiceRegistry.Current;
            if (!TownEconomyServiceRegistry.IsAlive(econ) || !econ.MultiStarProgressionEnabled) return vacant ?? cottage;

            if (allowOnsen)
            {
                var onsen = FindAvailableOnsen();
                if (IsBuildingOperational(onsen)) return onsen;
            }
            var cafe = allowCafe ? FindAvailableCafe() : null;
            if (IsBuildingOperational(cafe)) return cafe;

            return vacant ?? cottage;
        }

        private ITownBuilding FindAvailableOnsen()
        {
            ITownBuilding nearest = null;
            float nearestDistance = float.MaxValue;
            foreach (var building in TownBuildingRegistry.Buildings)
            {
                if (!IsBuildingOperational(building) || building.BuildingId != "B_OnsenBathhouse" || !HasFreeOnsenSeat(building)) continue;
                float distance = XZDistance(transform.position, building.EntranceWorldPosition);
                if (distance >= nearestDistance) continue;
                nearest = building;
                nearestDistance = distance;
            }
            return nearest;
        }

        private ITownBuilding FindAvailableCafe()
        {
            var econ = TownEconomyServiceRegistry.Current;
            if (!TownEconomyServiceRegistry.IsAlive(econ) || !econ.MultiStarProgressionEnabled) return null;
            ITownBuilding nearest = null;
            float nearestDistance = float.MaxValue;
            foreach (var building in TownBuildingRegistry.Buildings)
            {
                if (!IsBuildingOperational(building) || building.BuildingId != "B_CornerCafe" || !econ.CanConsumeCareAtBuilding(building)) continue;
                float distance = XZDistance(transform.position, building.EntranceWorldPosition);
                if (distance >= nearestDistance) continue;
                nearest = building;
                nearestDistance = distance;
            }
            return nearest;
        }

        private static bool IsFoodBuilding(string buildingId)
            => buildingId == "B_CozyBakery" || buildingId == "B_WarmCanteen" || buildingId == "B_MilkTeaShop";

        private bool UsesCareRoom => !_patioVisit && _targetNeedBuilding != null &&
            (_state == TuanziAIState.SeekRest && _targetNeedBuilding.BuildingRole == TownBuildingRole.Residence) &&
            HasOperationalInterior(_targetNeedBuilding, out _);

        private bool StepCareAtDestination(float dt, float simDt)
        {
            if (UsesCareRoom)
            {
                if (_indoorPhase == IndoorPhase.None)
                {
                    _careWait += simDt;
                    _indoorRetryTimer -= simDt;
                    if (_indoorRetryTimer > 0f || !TryBeginIndoorWorkForBuilding(_targetNeedBuilding, true))
                    {
                        if (_careWait >= 2f)
                        {
                            _careWait = 0;
                            var other = FindRestBuilding(false, false);
                            if (other != null && !ReferenceEquals(other, _targetNeedBuilding))
                            {
                                _targetNeedBuilding = other;
                                _needActionArrived = false;
                                ApplyAgentModeForState(_state);
                            }
                        }
                        return false;
                    }
                }
                StepIndoorCare(dt, simDt);
                if (_indoorPhase != IndoorPhase.AtStation) return false;
            }
            else
            {
                CurrentSpeed = 0f;
                SyncStationaryNavPosition();
                FacePositionXZ(_targetNeedBuilding.WorldCenter, dt);
            }
            _careSeconds += simDt;
            return true;
        }

        private void BeginNeedCareAtTarget(TuanziAIState state)
        {
            _needActionArrived = true;
            _stuckTimer = 0f;

            _careSeconds = _careWait = 0f;
            bool enteredCareRoom = UsesCareRoom && TryBeginIndoorWorkForBuilding(_targetNeedBuilding, true);
            if (!enteredCareRoom) ApplyStationaryLock();

            if (state == TuanziAIState.SeekFood)
            {
                ShowQuipInternal(PickCategoryQuip(QuipCategory.Hungry, new[] { "开饭啦~" }), BubbleIcon.Bread, BubbleTone.Hungry);
            }
            else if (_targetNeedBuilding != null && _targetNeedBuilding.BuildingId == "B_TownPlaza")
            {
                ShowQuipInternal(PickCategoryQuip(QuipCategory.RelaxPlaza, new[] { "来广场吹吹风心情好多啦~" }), BubbleIcon.Sparkle, BubbleTone.Happy);
            }
            else
            {
                ShowQuipInternal(PickCategoryQuip(QuipCategory.Sleepy, new[] { enteredCareRoom ? "回屋里躺床上歇会儿~" : "坐下来歇一会儿~" }), BubbleIcon.Sleep, BubbleTone.Sleep);
            }

            RefreshExpressionAndAnim(state, forceImmediate: false);
        }

        private void FinishRestAndResume(string quip)
        {
            _targetNeedBuilding = null;
            _needActionArrived = false;
            _grabWakeGraceTimer = Mathf.Max(_grabWakeGraceTimer, GrabWakeGraceSeconds * 0.5f);
            ShowQuipInternal(quip, BubbleIcon.Sparkle, BubbleTone.Happy);

            if (needs.IsHungry(needsConfig) && TryStartSeekFood("HungryAfterRest"))
            {
                return;
            }

            if (IsBuildingOperational(_assignedBuilding))
            {
                EnterGoToWorkOrWorking(_assignedBuilding, "FinishedRest");
            }
            else
            {
                EnterState(TuanziAIState.Idle, "FinishedRest");
            }
        }

        private void EnterWander()
        {
            Vector3 randomOffset = UnityEngine.Random.insideUnitSphere * WanderRadius;
            randomOffset.y = 0f;
            Vector3 candidate = transform.position + randomOffset;
            TryFindNearestWalkablePosition(candidate, BoundsMin, BoundsMax, out Vector3 targetPos, transform.position);
            _currentMoveTarget = targetPos;
            EnterState(TuanziAIState.Wander, "AutonomousWander");
            MoveAgentToward(_currentMoveTarget);
        }

        private void EnterGoToWorkOrWorking(ITownBuilding building, string reason)
        {
            if (!IsBuildingOperational(building))
            {
                EnterState(TuanziAIState.Idle, "WorkplaceUnavailable");
                return;
            }

            if (IsEnteringOrInsideInterior && ReferenceEquals(_indoorBuilding, building))
            {
                EnterState(TuanziAIState.Working, reason);
                return;
            }

            Vector3 slotPos = GetWorkApproachDestination(building);
            _currentMoveTarget = slotPos;
            float distToSlot = XZDistance(transform.position, slotPos);
            float distToEntrance = XZDistance(transform.position, building.EntranceWorldPosition);

            if (HasOperationalInterior(building, out _) ? distToSlot <= 0.72f :
                distToSlot <= Mathf.Max(DefaultArrivalDistance, building.DropZoneRadius * 0.75f) ||
                distToEntrance <= building.DropZoneRadius + 0.35f)
            {
                EnterState(TuanziAIState.Working, reason);
            }
            else
            {
                EnterState(TuanziAIState.GoToWork, reason);
                if (!IsInsideOrTransitioningInterior)
                {
                    MoveAgentToward(slotPos);
                }
            }
        }

        private void EnterState(TuanziAIState newState, string reason)
        {
            LeaveOuting(newState!=TuanziAIState.GrabbedInterrupted);
            ResetBedPose();
            _playTime=0;
            TuanziAIState oldState = _state;
            _state = newState;
            _patioVisit = false;
            _stateTimer = 0f;
            _bypassSeconds = 0f;
            _stuckTimer = 0f;
            _replanned = false;
            _pendingAnimResync = false;
            _prevFramePos = transform.position;

            if (newState != TuanziAIState.SeekFood) _homeAfterMeal = false;
            if (oldState == TuanziAIState.SeekFood || newState == TuanziAIState.SeekFood)
            {
                EndTakeaway();
                _mealBonus = 0f;
                _mealEvaluatedForVisit = false;
                _mealUsedFallback = false;
                _mealMoodGainRemaining = 0f;
            }

            if (oldState != newState && !IsWorkState(newState))
            {
                ReleaseReservedWorkSlot();
            }

            HandleIndoorTransitionOnStateChange(oldState, newState);
            ApplyAgentModeForState(newState);
            RefreshExpressionAndAnim(newState, forceImmediate: false);

            if (oldState != newState)
            {
                EventBus.Publish(new TuanziAIStateChangedEvent(
                    gameObject,
                    oldState.ToString(),
                    newState.ToString(),
                    reason ?? string.Empty));
            }
        }

        // ---------------------------------------------------------------------
        // EventBus Handlers (Grab / Drop / Recover / Building / NavMesh)
        // ---------------------------------------------------------------------

        private void OnTuanziGrabbed(TuanziGrabbedEvent e)
        {
            if (e.TuanziObject != gameObject) return;
            EnsureInitialized();
            bool wasInIndoorOrOnsen = IsSoakingInOnsen || IsInsideOrTransitioningInterior || _boarded;
            if (_windTumbleTimer > 0f) EndWindTumble(snapToNav: false);
            if (IsSoakingInOnsen) EndOnsenSoak(snapToNav: false);
            if (IsInsideOrTransitioningInterior) ForceExitInteriorImmediate(snapToNav: false);
            if (_celebrationCheerTimer > 0f) EndCelebrationCheer(restorePose: false);

            WasInterruptedFromSlack = (_state == TuanziAIState.SlackSleep);
            _pendingDropBuilding = null;
            _pendingDropIsCareVisit = false;
            _targetNeedBuilding = null;
            _needActionArrived = false;
            if (!wasInIndoorOrOnsen)
            {
                _lastSafePosition = transform.position;
            }
            _pendingAnimResync = false;

            ReleaseReservedWorkSlot();

            if (_agent != null)
            {
                if (_agent.enabled && _agent.isOnNavMesh)
                {
                    _agent.ResetPath();
                }
                _agent.enabled = false;
            }

            _facade?.StopWorkMotionImmediate();
            EnterState(TuanziAIState.GrabbedInterrupted, WasInterruptedFromSlack ? "GrabbedFromSlack" : "Grabbed");

            if (!ConsumeJustRescuedFromWind())
            {
                string panicQuip = PickCategoryQuip(QuipCategory.PanicGrab, new[] { WasInterruptedFromSlack ? "呜哇! 摸鱼被抓包啦!" : "救命呀! 要起飞啦!" });
                ShowQuipInternal(panicQuip, BubbleIcon.Panic, BubbleTone.Panic);
            }
        }

        private void OnTuanziLanded(TuanziLandedEvent e)
        {
            if (e.TuanziObject != gameObject) return;
            ShowQuipInternal(PickCategoryQuip(QuipCategory.Dizzy, new[] { "天旋地转 @_@..." }), BubbleIcon.Dizzy, BubbleTone.Panic);
        }

        private void OnTuanziDroppedInZone(TuanziDroppedInZoneEvent e)
        {
            if (e.TuanziObject != gameObject) return;

            if (e.Zone is BuildingDropZone bdz && bdz.isActiveAndEnabled && IsBuildingOperational(bdz.Building))
            {
                _pendingDropBuilding = bdz.Building;

                string buildingId = bdz.Building.BuildingId;
                var econ = TownEconomyServiceRegistry.Current;
                bool multiStar = TownEconomyServiceRegistry.IsAlive(econ) && econ.MultiStarProgressionEnabled;
                bool tired = needs.IsExhausted(needsConfig);
                bool pouting = needs.IsPouting(needsConfig);
                bool sleepyOrStrike = _state == TuanziAIState.SlackSleep || _state == TuanziAIState.PoutStrike || WasInterruptedFromSlack;
                bool specialCafe = (buildingId == "B_CornerCafe") && (sleepyOrStrike || tired || pouting || needs.stamina < 55f);
                bool specialOnsen = (buildingId == "B_OnsenBathhouse") && (sleepyOrStrike || tired || pouting || needs.stamina < 60f);
                if (specialCafe || specialOnsen)
                {
                    _pendingDropIsCareVisit = true;
                    _pendingSpecialCafeDrop = specialCafe;
                    _pendingSpecialOnsenDrop = specialOnsen;
                    ActivateSpecialDropBuff(specialCafe ? "Cafe" : "Onsen", bdz.Building);
                    if (specialOnsen) TryEnterOnsenSoak(bdz.Building, showQuip: false);
                    return;
                }
                bool isHungryAtFood = needs.IsHungry(needsConfig) && (multiStar ? IsFoodBuilding(buildingId) : buildingId == "B_CozyBakery");
                bool isCareAtRest = (tired || pouting) && (buildingId == "B_MushroomCottage" ||
                    (multiStar && (FestivalCatalog.FamilyOf(buildingId) == FestivalCatalog.Flat || FestivalCatalog.FamilyOf(buildingId) == FestivalCatalog.Villa || buildingId == "B_CornerCafe" || buildingId == "B_OnsenBathhouse")));
                bool isCheerAtPlaza = buildingId == "B_TownPlaza" && (pouting || (multiStar && tired));

                if (isHungryAtFood || isCareAtRest || isCheerAtPlaza)
                {
                    _pendingDropIsCareVisit = true;
                    if (isHungryAtFood)
                    {
                        ShowQuipInternal(PickCategoryQuip(QuipCategory.Hungry, new[] { buildingId == "B_CozyBakery" ? "哇! 有面包吃啦!" : "哇! 开饭啦!" }), BubbleIcon.Bread, BubbleTone.Hungry);
                    }
                    else if (isCheerAtPlaza)
                    {
                        ShowQuipInternal(PickCategoryQuip(QuipCategory.RelaxPlaza, new[] { "去广场散散心~" }), BubbleIcon.Sparkle, BubbleTone.Happy);
                    }
                    else
                    {
                        ShowQuipInternal($"到{bdz.Building.DisplayName}休息啦~", BubbleIcon.Sleep, BubbleTone.Sleep);
                    }
                    return;
                }

                _pendingDropIsCareVisit = false;
                TuanziProfessionId newProf = TuanziProfessionCatalogSO.ResolveProfessionForBuilding(
                    bdz.Building.BuildingId,
                    bdz.Building.IsConstructed);
                if (coordinator != null)
                {
                    coordinator.AssignWorkerToBuilding(this, bdz.Building, !WasInterruptedFromSlack, "DropZone");
                }
                else
                {
                    SetProfession(newProf, bdz.Building, showBubble: !WasInterruptedFromSlack, assignmentSource: "DropZone");
                }
            }
        }

        private void OnTuanziRecovered(TuanziRecoveredEvent e)
        {
            if (e.FromSaveRestore || e.TuanziObject != gameObject) return;
            EnsureInitialized();

            TryFindNearestWalkablePosition(transform.position, BoundsMin, BoundsMax, out Vector3 safePos, _lastSafePosition);
            transform.position = safePos;
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            _lastSafePosition = safePos;
            _prevFramePos = safePos;

            if (_agent != null)
            {
                _agent.enabled = true;
                _agent.updatePosition = true;
                _agent.updateRotation = true;
                if (_agent.isOnNavMesh)
                {
                    _agent.Warp(safePos);
                    _agent.ResetPath();
                    _agent.isStopped = false;
                }
            }

            ITownBuilding droppedBuilding = _pendingDropBuilding;
            bool isCareVisit = _pendingDropIsCareVisit;
            bool wasSpecialCafeOrOnsen = _pendingSpecialCafeDrop || _pendingSpecialOnsenDrop;
            _pendingDropBuilding = null;
            _pendingDropIsCareVisit = false;
            _pendingSpecialCafeDrop = false;
            _pendingSpecialOnsenDrop = false;
            bool hasOperationalDrop = IsBuildingOperational(droppedBuilding);
            if (wasSpecialCafeOrOnsen && hasOperationalDrop && !IsSoakingInOnsen)
            {
                EnterState(TuanziAIState.Idle, "SpecialDropRefreshed");
                return;
            }

            if (WasInterruptedFromSlack)
            {
                needs.stamina = Mathf.Max(needs.stamina, GrabWakeMinStamina);
                needs.ClampAll();
                _grabWakeGraceTimer = GrabWakeGraceSeconds;
                if (hasOperationalDrop && isCareVisit)
                {
                    bool foodVisit = IsFoodBuilding(droppedBuilding.BuildingId);
                    string careQuip = foodVisit ? "吓醒了! 先垫垫肚子~" : "吓醒了! 去屋里歇会儿~";
                    BubbleIcon careIcon = foodVisit ? BubbleIcon.Bread : BubbleIcon.Sleep;
                    BubbleTone careTone = foodVisit ? BubbleTone.Hungry : BubbleTone.Sleep;
                    ShowQuipInternal(careQuip, careIcon, careTone);
                }
                else
                {
                    ShowQuipInternal("吓醒了! 马上干活!", BubbleIcon.Work, BubbleTone.Work);
                }
            }

            if (hasOperationalDrop)
            {
                if (isCareVisit)
                {
                    _targetNeedBuilding = droppedBuilding;
                    TuanziAIState careState = IsFoodBuilding(droppedBuilding.BuildingId)
                        ? TuanziAIState.SeekFood
                        : TuanziAIState.SeekRest;

                    _needActionArrived = false;
                    EnterState(careState, "RecoveredIntoCareDropZone");
                    MoveAgentToward(GetNeedApproachDestination(droppedBuilding, careState));
                }
                else
                {
                    TuanziProfessionId resolved = TuanziProfessionCatalogSO.ResolveProfessionForBuilding(
                        droppedBuilding.BuildingId,
                        droppedBuilding.IsConstructed);
                    if (CurrentProfession != resolved || !ReferenceEquals(_assignedBuilding, droppedBuilding))
                    {
                        SetProfession(resolved, droppedBuilding, showBubble: !WasInterruptedFromSlack);
                    }
                    EnterGoToWorkOrWorking(droppedBuilding, "RecoveredIntoWorkDropZone");
                }
            }
            else
            {
                if (!EvaluateImmediateNeedTransitions())
                {
                    if (IsBuildingOperational(_assignedBuilding))
                    {
                        EnterGoToWorkOrWorking(_assignedBuilding, "RecoveredResumeWork");
                    }
                    else
                    {
                        EnterState(TuanziAIState.Idle, "Recovered");
                    }
                }
            }

            // Override TuanziGrabbable.FinishRecovery's 0.22s CrossFade cleanly and re-sync on next Update if still transitioning
            TuanziVisualFacade.TuanziAnimState targetAnim = GetDesiredAnimForState(_state);
            ForcePlayAnimatorImmediate(targetAnim);
            _desiredAnimState = targetAnim;
            _pendingAnimResync = true;
            _animResyncFramesLeft = 4;
        }

        private void OnBuildingRelocated(BuildingRelocatedEvent e)
        {
            if (IsEventForTrackedBuilding(e.BuildingObject))
            {
                OnBuildingUpdatedOrRelocated();
            }
        }

        private void OnBuildingUpgraded(BuildingUpgradedEvent e)
        {
            if (IsEventForTrackedBuilding(e.BuildingObject))
            {
                OnBuildingUpdatedOrRelocated();
            }
        }

        private void OnBuildingConstructionCompleted(BuildingConstructionCompletedEvent e)
        {
            if (IsEventForTrackedBuilding(e.BuildingObject))
            {
                OnBuildingUpdatedOrRelocated();
            }
        }

        private void OnBuildingDemolishedEvent(BuildingDemolishedEvent e)
        {
            if (IsDemolishedTarget(_assignedBuilding, e))
            {
                OnBuildingDemolished("咦? 房子不见啦!");
            }

            if (IsDemolishedTarget(_targetNeedBuilding, e))
            {
                if (IsInsideOrTransitioningInterior && ReferenceEquals(_indoorBuilding, _targetNeedBuilding))
                {
                    ForceExitInteriorImmediate(snapToNav: true);
                }
                _targetNeedBuilding = null;
                _needActionArrived = false;
                if (_state == TuanziAIState.SeekFood || _state == TuanziAIState.SeekRest)
                {
                    EnterState(TuanziAIState.Idle, $"NeedBuildingDemolished_{e.BuildingId}");
                }
            }

            if (IsDemolishedTarget(_pendingDropBuilding, e))
            {
                _pendingDropBuilding = null;
                _pendingDropIsCareVisit = false;
            }

            if (IsInsideOrTransitioningInterior && IsDemolishedTarget(_indoorBuilding, e))
            {
                ForceExitInteriorImmediate(snapToNav: true);
            }
        }

        private void OnNavMeshUpdatedEvent(NavMeshUpdatedEvent e)
        {
            OnNavMeshUpdated();
        }

        // ---------------------------------------------------------------------
        // Navigation, Road Detection, Expression & Visual Helpers
        // ---------------------------------------------------------------------

        private void ConfigureNavAgent()
        {
            if (_agent == null) return;
            _agent.radius = 0.34f;
            _agent.height = 1.05f;
            _agent.speed = BaseMoveSpeed;
            _agent.angularSpeed = 520f;
            _agent.acceleration = 16f;
            _agent.stoppingDistance = 0.25f;
            _agent.autoBraking = true;
            _agent.obstacleAvoidanceType = UnityEngine.AI.ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            _agent.areaMask = NavMesh.AllAreas;
        }

        private void ResolveNavAreas()
        {
            _roadAreaIndex = NavMesh.GetAreaFromName("Road");
            if (_roadAreaIndex < 0)
            {
                _roadAreaIndex = DefaultRoadAreaIndex;
            }
            _walkableAreaMask = BuildWalkableMask();
        }

        private static int BuildWalkableMask()
        {
            int notWalkable = NavMesh.GetAreaFromName("Not Walkable");
            if (notWalkable < 0)
            {
                notWalkable = DefaultNotWalkableAreaIndex;
            }
            return NavMesh.AllAreas & ~(1 << notWalkable);
        }

        private void ApplyAgentModeForState(TuanziAIState state)
        {
            if (_agent == null) return;

            if (state == TuanziAIState.GrabbedInterrupted)
            {
                _waitingForMesh = false;
                if (_agent.enabled && _agent.isOnNavMesh)
                {
                    _agent.ResetPath();
                }
                _agent.enabled = false;
                CurrentSpeed = 0f;
                IsOnRoad = false;
                return;
            }

            _waitingForMesh = false;
            if (!_agent.enabled)
            {
                // Scene residents can awaken before the runtime NavMeshSurface is registered.
                if (Application.isPlaying && !NavMesh.SamplePosition(transform.position, out _, 1.5f, _walkableAreaMask))
                {
                    _waitingForMesh = true;
                    return;
                }
                _agent.enabled = true;
            }

            if (IsInsideOrTransitioningInterior)
            {
                LockNavAgentForIndoorControl();
                return;
            }

            if (state == TuanziAIState.Working ||
                state == TuanziAIState.SlackSleep ||
                state == TuanziAIState.PoutStrike ||
                ((state == TuanziAIState.SeekFood || state == TuanziAIState.SeekRest) && _needActionArrived))
            {
                ApplyStationaryLock();
                return;
            }

            if (state == TuanziAIState.Idle)
            {
                _agent.avoidancePriority = 60;
                if (_agent.isOnNavMesh)
                {
                    _agent.ResetPath();
                    _agent.isStopped = true;
                    _agent.nextPosition = transform.position;
                }
                _agent.updatePosition = false;
                _agent.updateRotation = false;
                CurrentSpeed = 0f;
                return;
            }

            // Moving states: GoToWork, SeekFood, SeekRest, Wander
            if (_agent.isOnNavMesh)
            {
                _agent.Warp(transform.position);
                _agent.isStopped = false;
            }
            _agent.updatePosition = true;
            _agent.updateRotation = true;
            _agent.avoidancePriority = state == TuanziAIState.Wander ? 75 : 50;
            UpdateRoadAndSpeed(allowQuip: false);
        }

        private void ApplyStationaryLock()
        {
            if (_agent == null) return;
            _agent.avoidancePriority = 20;
            if (_agent.enabled && _agent.isOnNavMesh)
            {
                _agent.ResetPath();
                _agent.isStopped = true;
                _agent.nextPosition = transform.position;
            }
            _agent.updatePosition = false;
            _agent.updateRotation = false;
            CurrentSpeed = 0f;
        }

        private void SyncStationaryNavPosition()
        {
            if (IsInsideOrTransitioningInterior) return;
            if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            {
                _agent.nextPosition = transform.position;
            }
        }

        private void UpdateRoadAndSpeed(bool allowQuip)
        {
            bool wasOnRoad = IsOnRoad;
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, RoadSampleRadius, NavMesh.AllAreas))
            {
                IsOnRoad = (hit.mask & (1 << _roadAreaIndex)) != 0;
            }
            else
            {
                IsOnRoad = false;
            }

            EnsureLocomotionProfile();
            float profSpeedMul = GetProfessionSpeedMultiplier();
            float personalSpeedMul = _personalMoveSpeedMultiplier;
            float stateSpeedMul = GetStateSpeedMultiplier();
            float needsSpeedMul = needs.GetMoveSpeedMultiplier(needsConfig);
            float techRoadBonus = GetWorldLoopModifiers()?.RoadSpeedBonusMultiplier ?? 1f;
            float roadMul = IsOnRoad ? RoadSpeedMultiplier * techRoadBonus : 1f;
            float simSpeed = Mathf.Max(0f, SimulationSpeedMultiplier);

            float finalSpeed = BaseMoveSpeed * profSpeedMul * personalSpeedMul * stateSpeedMul * needsSpeedMul * roadMul * simSpeed;
            CurrentSpeed = finalSpeed;
            if (_agent != null && _agent.enabled)
            {
                _agent.speed = finalSpeed;
            }

            if (allowQuip && !wasOnRoad && IsOnRoad && _roadQuipCooldownTimer <= 0f)
            {
                _roadQuipCooldownTimer = RoadBoostQuipCooldown;
                ShowQuipInternal(PickCategoryQuip(QuipCategory.RoadBoost, new[] { "大路走起来好快~" }), BubbleIcon.RoadBoost, BubbleTone.Road);
            }
        }

        private float GetStateSpeedMultiplier()
        {
            switch (_state)
            {
                case TuanziAIState.Wander:
                    // Postmen patrol roads purposefully (preserves S5 roadSpeed > 2.8m/s); citizens stroll leisurely.
                    return CurrentProfession == TuanziProfessionId.Postman ? 1.00f : 0.82f;
                case TuanziAIState.GoToWork:
                    return 1.04f;
                case TuanziAIState.SeekFood:
                case TuanziAIState.SeekRest:
                    return (needs != null && needs.stamina < 28f) ? 0.78f : 1.08f;
                default:
                    return 1.00f;
            }
        }

        private void EnsureLocomotionProfile(bool forceRefresh = false)
        {
            if (_locomotionProfileAssigned && !forceRefresh) return;
            _locomotionProfileAssigned = true;

            EnsurePersistentIdentity();

            int idHash = StableStringHash(_persistentId);
            int nameHash = StableStringHash(DisplayName);
            int gaitIndex = _savedInstanceId > 0
                ? (_savedInstanceId - 1) % 6
                : (Mathf.Abs(transform.GetSiblingIndex() + nameHash) % 6);
            _walkGaitStyle = (TuanziWalkGaitStyle)gaitIndex;

            float t01 = (Mathf.Abs(idHash ^ (nameHash * 31)) % 1000) / 999f;
            switch (_walkGaitStyle)
            {
                case TuanziWalkGaitStyle.LeisureStroll: _personalMoveSpeedMultiplier = Mathf.Lerp(0.80f, 0.90f, t01); break;
                case TuanziWalkGaitStyle.WaddleDuck:    _personalMoveSpeedMultiplier = Mathf.Lerp(0.85f, 0.96f, t01); break;
                case TuanziWalkGaitStyle.TiptoeSneak:   _personalMoveSpeedMultiplier = Mathf.Lerp(0.92f, 1.02f, t01); break;
                case TuanziWalkGaitStyle.MarchProud:    _personalMoveSpeedMultiplier = Mathf.Lerp(0.98f, 1.08f, t01); break;
                case TuanziWalkGaitStyle.BouncyHop:     _personalMoveSpeedMultiplier = Mathf.Lerp(1.04f, 1.16f, t01); break;
                case TuanziWalkGaitStyle.BriskHustle:   _personalMoveSpeedMultiplier = Mathf.Lerp(1.12f, 1.24f, t01); break;
                default:                                _personalMoveSpeedMultiplier = 1.00f; break;
            }

            float phaseOffset = (Mathf.Abs(idHash ^ (gaitIndex * 97)) % 360) * (Mathf.PI / 180f);
            if (_facade != null)
            {
                _facade.SetWalkGaitStyle(_walkGaitStyle, phaseOffset);
            }
        }

        private static int StableStringHash(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            unchecked
            {
                int hash = (int)2166136261;
                for (int i = 0; i < s.Length; i++)
                {
                    hash = (hash ^ s[i]) * 16777619;
                }
                return hash;
            }
        }

        private float GetProfessionSpeedMultiplier()
        {
            if (professionCatalog == null) return 1.0f;
            TuanziProfessionSpec spec = professionCatalog.GetSpec(CurrentProfession);
            return spec != null ? Mathf.Max(0.25f, spec.moveSpeedMultiplier) : 1.0f;
        }

        private void MoveAgentToward(Vector3 desiredTarget)
        {
            _currentMoveTarget = desiredTarget;
            if (IsInsideOrTransitioningInterior) return;
            if (_agent == null || !_agent.enabled || !_agent.isOnNavMesh) return;

            Vector3 targetOnNav = desiredTarget;
            if (TryFindNearestWalkablePosition(desiredTarget, BoundsMin, BoundsMax, out Vector3 sampled, _lastSafePosition))
            {
                targetOnNav = sampled;
            }

            if (_bypassSeconds > 0f)
            {
                if (XZDistance(transform.position, _bypassPoint) > .38f) targetOnNav = _bypassPoint;
                else _bypassSeconds = 0f;
            }
            if (!_agent.pathPending && (!_agent.hasPath || (targetOnNav - _agent.destination).sqrMagnitude > 0.09f))
            {
                _agent.SetDestination(targetOnNav);
            }
        }

        // A complete NavMesh path can still be blocked by a stationary resident.
        // Walk around the queue on the mesh, then resume the original destination.
        private void TryBypassQueue()
        {
            Vector3 here = transform.position;
            Vector3 forward = Vector3.ProjectOnPlane(_agent.steeringTarget - here, Vector3.up);
            if (forward.sqrMagnitude < .01f) forward = Vector3.ProjectOnPlane(_currentMoveTarget - here, Vector3.up);
            if (forward.sqrMagnitude < .01f) return;
            forward.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, forward);
            for (int i = 0; i < 6; i++)
            {
                Vector3 probe = here + side * (i % 2 == 0 ? 1.25f : -1.25f) + forward * (1.1f - i / 2);
                if (!NavMesh.SamplePosition(probe, out var hit, .45f, _walkableAreaMask) ||
                    !IsInsideBoundsXZ(hit.position, BoundsMin, BoundsMax) ||
                    NavMesh.Raycast(here, hit.position, out _, _walkableAreaMask)) continue;
                _bypassPoint = hit.position;
                _bypassSeconds = Mathf.Clamp(2.2f / Mathf.Max(.1f, _agent.speed), .45f, 2f);
                break;
            }
        }

        private void UpdateStuckProgress(float dt)
        {
            if (!Application.isPlaying || _agent == null || SimulationSpeedMultiplier <= 0f) return;
            if (!_agent.enabled || !_agent.isOnNavMesh)
            {
                // A rebuild can detach an otherwise valid agent on a road boundary.
                _stuckTimer += dt;
                if (_stuckTimer >= 0.2f && NavMesh.SamplePosition(transform.position, out var near, 1.2f, _walkableAreaMask))
                {
                    _agent.enabled = true;
                    if (_agent.Warp(near.position))
                    {
                        _agent.isStopped = false;
                        _agent.updatePosition = true;
                        MoveAgentToward(_currentMoveTarget);
                    }
                }
                return;
            }

            _bypassSeconds = Mathf.Max(0f, _bypassSeconds - dt);
            float movedSpeed = dt > 0.0001f ? XZDistance(transform.position, _prevFramePos) / dt : 0f;
            if (movedSpeed < Mathf.Min(StuckSpeedThreshold, _agent.speed * 0.35f) || _agent.isStopped || !_agent.updatePosition)
            {
                _stuckTimer += dt;
                if (!_replanned && _stuckTimer >= 0.65f)
                {
                    _replanned = true;
                    if (_bypassSeconds <= 0 && _agent.hasPath && !_agent.pathPending) TryBypassQueue();
                    _agent.ResetPath();
                    _agent.updatePosition = true;
                    _agent.isStopped = false;
                    _agent.avoidancePriority = 30 + Mathf.Abs(GetInstanceID() % 35);
                    MoveAgentToward(_currentMoveTarget);
                }
            }
            else
            {
                _stuckTimer = 0f;
                _replanned = false;
                _lastSafePosition = transform.position;
            }
        }

        private void RefreshExpressionAndAnim(TuanziAIState state, bool forceImmediate)
        {
            if (_facade == null) return;
            if (state == TuanziAIState.GrabbedInterrupted)
            {
                _facade.StopWorkMotionImmediate();
                _facade.SetLocomotionMotion(false, 0f, BaseMoveSpeed, false);
                if (_facade.Animator != null) _facade.Animator.speed = 1f;
                return;
            }

            if (_facade.ExpressionController != null)
            {
                var targetExpr = GetDesiredExpressionForState(state);
                if (forceImmediate || _facade.ExpressionController.CurrentExpression != targetExpr)
                {
                    _facade.ExpressionController.SetExpression(targetExpr);
                }
            }

            var targetAnim = GetDesiredAnimForState(state);
            if (forceImmediate)
            {
                ForcePlayAnimatorImmediate(targetAnim);
            }
            else if (!_pendingAnimResync && _lastRequestedAnim != targetAnim)
            {
                _lastRequestedAnim = targetAnim;
                _facade.PlayAnimation(targetAnim, 0f, 0.14f);
            }

            bool isRunningAnim = targetAnim == TuanziVisualFacade.TuanziAnimState.Run;
            if (_facade.Animator != null)
            {
                if (isRunningAnim)
                {
                    float refSpeed = Mathf.Max(0.5f, BaseMoveSpeed);
                    float speedForAnim = CurrentSpeed > 0.05f ? CurrentSpeed : (BaseMoveSpeed * PersonalMoveSpeedMultiplier);
                    _facade.Animator.speed = Mathf.Clamp(speedForAnim / refSpeed, 0.72f, 1.45f);
                }
                else
                {
                    _facade.Animator.speed = 1f;
                }
            }

            bool isTiredWalking = needs != null && needs.stamina < 28f;
            float locSpeed = CurrentSpeed > 0.05f ? CurrentSpeed : (BaseMoveSpeed * PersonalMoveSpeedMultiplier);
            _facade.SetLocomotionMotion(isRunningAnim, locSpeed, BaseMoveSpeed, isTiredWalking);

            if (IsHoldingIndoorStance)
            {
                _facade.SetWorkMotion(false, TuanziWorkMotionStyle.HammerStrike);
                _facade.SetIndoorWalkStep(false, 0f);
            }
            else if (IsTransitioningInterior)
            {
                _facade.SetWorkMotion(false, TuanziWorkMotionStyle.HammerStrike);
                _facade.SetIndoorWalkStep(true, _indoorHopPhase);
            }
            else
            {
                _facade.SetIndoorWalkStep(false, 0f);
                if (state == TuanziAIState.Working)
                {
                    float speedMul = Mathf.Clamp(WorkEfficiencyMultiplier * SimulationSpeedMultiplier, 0.7f, 2.2f);
                    if (FoodDuty == "售货员")
                    {
                        _facade.SetWorkMotion(true,TuanziWorkMotionStyle.ClerkWave,_serveTime > 0 ? 1.6f : .8f);
                    }
                    else if (_indoorPhase == IndoorPhase.AtStation && _reservedStationSlot.IsValid)
                    {
                        _facade.SetWorkStationMotion(
                            true,
                            _reservedStationSlot.WorkStationKind,
                            ResolveWorkMotionStyle(),
                            speedMul,
                            _reservedStationSlot.PropAnchorWorldPos);
                    }
                    else
                    {
                        _facade.SetWorkMotion(true, ResolveWorkMotionStyle(), speedMul);
                    }
                }
                else if (state == TuanziAIState.SeekFood && _collected && _careSeconds > 0f)
                {
                    _facade.SetWorkMotion(true, TuanziWorkMotionStyle.EatSnack, Mathf.Clamp(SimulationSpeedMultiplier, 0.7f, 2f));
                }
                else if (state == TuanziAIState.SeekRest &&
                         _needActionArrived &&
                         _indoorPhase == IndoorPhase.AtStation &&
                         _reservedStationSlot.IsValid)
                {
                    float restSpeed = Mathf.Clamp(SimulationSpeedMultiplier, 0.7f, 2.0f);
                    _facade.SetWorkStationMotion(
                        true,
                        _reservedStationSlot.WorkStationKind,
                        TuanziWorkMotionStyle.CozySleepBed,
                        restSpeed,
                        _reservedStationSlot.PropAnchorWorldPos);
                }
                else
                {
                    _facade.SetWorkMotion(false, TuanziWorkMotionStyle.HammerStrike);
                }
            }
        }

        /// <summary>Selects the most fitting 3D work animation style from the Tuanzi's assigned workplace or profession.</summary>
        public TuanziWorkMotionStyle ResolveWorkMotionStyle()
        {
            string bId = TownBuildingRegistry.IsAlive(_assignedBuilding) ? _assignedBuilding.BuildingId : null;
            switch (FestivalCatalog.FamilyOf(bId))
            {
                case "B_LumberCamp":
                case "B_GlazeKiln":
                case TuanTuanTown.Core.MarketCatalog.Mill:
                case "B_MaterialWorkshop":
                    return TuanziWorkMotionStyle.HammerStrike;
                case "B_StoneQuarry":
                    return TuanziWorkMotionStyle.QuarryMine;
                case "B_TuanziWarehouse":
                    return TuanziWorkMotionStyle.WarehouseCarry;
                case "B_BerryKitchen":
                case "B_CozyBakery":
                    return TuanziWorkMotionStyle.OvenBake;
                case "B_WarmCanteen":
                    return TuanziWorkMotionStyle.WokCook;
                case "B_WheatFarm":
                    return TuanziWorkMotionStyle.HoeHarvest;
                case "B_StrawberryOrchard":
                    return TuanziWorkMotionStyle.OrchardPick;
                case "B_DairyRanch":
                    return TuanziWorkMotionStyle.RanchTend;
                case "B_MilkTeaShop":
                    return TuanziWorkMotionStyle.ShakeBrew;
                case "B_CornerCafe":
                    return TuanziWorkMotionStyle.CafePour;
                case "B_CraftWorkshop":
                case "B_FineCraftFactory":
                    return TuanziWorkMotionStyle.CraftPolish;
                case "B_ConvenienceStore":
                    return TuanziWorkMotionStyle.ShopShelfSort;
                case "B_TownPlaza":
                    return TuanziWorkMotionStyle.ClerkWave;
                case "B_ResearchInstitute":
                    return TuanziWorkMotionStyle.ResearchObserve;
                case "B_ClawArcade":
                    return TuanziWorkMotionStyle.ArcadeOperate;
                case "B_OnsenBathhouse":
                case "B_DreamFerrisWheel":
                    return TuanziWorkMotionStyle.CheerPlay;
            }

            switch (CurrentProfession)
            {
                case TuanziProfessionId.Lumber:
                    return TuanziWorkMotionStyle.HammerStrike;
                case TuanziProfessionId.Miner:
                    return TuanziWorkMotionStyle.QuarryMine;
                case TuanziProfessionId.Chef:
                    return TuanziWorkMotionStyle.KneadBake;
                case TuanziProfessionId.Farmer:
                    return TuanziWorkMotionStyle.HoeHarvest;
                case TuanziProfessionId.Gardener:
                    return TuanziWorkMotionStyle.OrchardPick;
                case TuanziProfessionId.Cowboy:
                    return TuanziWorkMotionStyle.RanchTend;
                case TuanziProfessionId.Patissier:
                    return TuanziWorkMotionStyle.CafePour;
                case TuanziProfessionId.Artisan:
                case TuanziProfessionId.CraftMaster:
                    return TuanziWorkMotionStyle.CraftPolish;
                case TuanziProfessionId.Clerk:
                    return TuanziWorkMotionStyle.ShopShelfSort;
                case TuanziProfessionId.Merchant:
                    return TuanziWorkMotionStyle.WarehouseCarry;
                case TuanziProfessionId.Mayor:
                    return TuanziWorkMotionStyle.ClerkWave;
                case TuanziProfessionId.Scholar:
                    return TuanziWorkMotionStyle.ResearchObserve;
                case TuanziProfessionId.OnsenGuest:
                case TuanziProfessionId.CelebrationStar:
                    return TuanziWorkMotionStyle.CheerPlay;
                default:
                    return TuanziWorkMotionStyle.HammerStrike;
            }
        }

        private TuanziExpressionController.TuanziExpression GetDesiredExpressionForState(TuanziAIState state)
        {
            switch (state)
            {
                case TuanziAIState.SlackSleep:
                    return TuanziExpressionController.TuanziExpression.SlackSleep;
                case TuanziAIState.PoutStrike:
                    return TuanziExpressionController.TuanziExpression.Pout;
                case TuanziAIState.SeekFood:
                    if (_needActionArrived) return TuanziExpressionController.TuanziExpression.Happy;
                    return needs.IsHungry(needsConfig)
                        ? TuanziExpressionController.TuanziExpression.Cry
                        : TuanziExpressionController.TuanziExpression.Default;
                case TuanziAIState.SeekRest:
                    if (_needActionArrived)
                    {
                        bool isPlaza = _targetNeedBuilding != null && _targetNeedBuilding.BuildingId == "B_TownPlaza";
                        if (isPlaza || needs.stamina >= RestTargetStamina * 0.85f)
                        {
                            return TuanziExpressionController.TuanziExpression.Happy;
                        }
                        return TuanziExpressionController.TuanziExpression.SlackSleep;
                    }
                    if (needs.IsPouting(needsConfig)) return TuanziExpressionController.TuanziExpression.Pout;
                    if (needs.IsExhausted(needsConfig)) return TuanziExpressionController.TuanziExpression.SlackSleep;
                    return TuanziExpressionController.TuanziExpression.Default;
                case TuanziAIState.Working:
                    if (needs.IsHungry(needsConfig)) return TuanziExpressionController.TuanziExpression.Cry;
                    if (needs.IsEnergetic(needsConfig)) return TuanziExpressionController.TuanziExpression.Happy;
                    return TuanziExpressionController.TuanziExpression.Work;
                default:
                    if (needs.IsHungry(needsConfig)) return TuanziExpressionController.TuanziExpression.Cry;
                    if (needs.IsEnergetic(needsConfig)) return TuanziExpressionController.TuanziExpression.Happy;
                    return TuanziExpressionController.TuanziExpression.Default;
            }
        }

        private TuanziVisualFacade.TuanziAnimState GetDesiredAnimForState(TuanziAIState state)
        {
            if (IsHoldingIndoorStance || (_needActionArrived && UsesCareRoom && _indoorPhase == IndoorPhase.None) ||
                (!IsInsideOrTransitioningInterior && _stuckTimer > 0.35f))
            {
                return TuanziVisualFacade.TuanziAnimState.Idle;
            }
            if (IsTransitioningInterior)
            {
                return TuanziVisualFacade.TuanziAnimState.Run;
            }

            switch (state)
            {
                case TuanziAIState.Working:
                    return TuanziVisualFacade.TuanziAnimState.Work;
                case TuanziAIState.SlackSleep:
                    return TuanziVisualFacade.TuanziAnimState.Slack_Sleep;
                case TuanziAIState.GoToWork:
                case TuanziAIState.Wander:
                    return TuanziVisualFacade.TuanziAnimState.Run;
                case TuanziAIState.SeekFood:
                    return _needActionArrived
                        ? TuanziVisualFacade.TuanziAnimState.Idle
                        : TuanziVisualFacade.TuanziAnimState.Run;
                case TuanziAIState.SeekRest:
                    if (!_needActionArrived) return TuanziVisualFacade.TuanziAnimState.Run;
                    return (!AtBed || (_targetNeedBuilding != null && _targetNeedBuilding.BuildingId == "B_TownPlaza"))
                        ? TuanziVisualFacade.TuanziAnimState.Idle
                        : TuanziVisualFacade.TuanziAnimState.Slack_Sleep;
                case TuanziAIState.PoutStrike:
                case TuanziAIState.Idle:
                default:
                    return TuanziVisualFacade.TuanziAnimState.Idle;
            }
        }

        private void ForcePlayAnimatorImmediate(TuanziVisualFacade.TuanziAnimState anim)
        {
            if (_facade == null) return;
            _facade.AutoBindComponents();
            var animator = _facade.Animator;
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.Play(anim.ToString(), 0, 0f);
            }
            else
            {
                _facade.PlayAnimation(anim, 0f, 0f);
            }
            _lastRequestedAnim = anim;
        }

        private void ResyncRecoveredAnimation()
        {
            if (_facade == null)
            {
                _pendingAnimResync = false;
                return;
            }

            var animator = _facade.Animator;
            if (animator == null || animator.runtimeAnimatorController == null)
            {
                _pendingAnimResync = false;
                return;
            }

            string targetName = _desiredAnimState.ToString();
            if (animator.IsInTransition(0) || !animator.GetCurrentAnimatorStateInfo(0).IsName(targetName))
            {
                animator.Play(targetName, 0, 0f);
            }

            _animResyncFramesLeft--;
            if (_animResyncFramesLeft <= 0 &&
                !animator.IsInTransition(0) &&
                animator.GetCurrentAnimatorStateInfo(0).IsName(targetName))
            {
                _pendingAnimResync = false;
            }
            else if (_animResyncFramesLeft <= -4)
            {
                _pendingAnimResync = false;
            }
        }

        // ---------------------------------------------------------------------
        // Building / DropZone / MoodBubble Helpers
        // ---------------------------------------------------------------------

        private void EnsureMoodBubbleComponent()
        {
            if (_moodBubble == null)
            {
                _moodBubble = GetComponent<TuanziMoodBubble3D>();
                if (_moodBubble == null)
                {
                    _moodBubble = GetComponentInChildren<TuanziMoodBubble3D>(true);
                }
                if (_moodBubble == null)
                {
                    _moodBubble = gameObject.AddComponent<TuanziMoodBubble3D>();
                }
            }

            if (_moodBubble != null && _moodBubble.transform != transform)
            {
                TuanziAIInternalUtil.DisableCollidersInHierarchy(_moodBubble.gameObject, destroy: false);
            }
        }

        private void ValidateRuntimeBuildings()
        {
            if (!ReferenceEquals(_assignedBuilding, null) && !TownBuildingRegistry.IsAlive(_assignedBuilding))
            {
                OnBuildingDemolished("AssignedBuildingDestroyed");
            }

            if (!ReferenceEquals(_targetNeedBuilding, null) &&
                (!TownBuildingRegistry.IsAlive(_targetNeedBuilding) || _targetNeedBuilding.IsHiddenForRelocation))
            {
                _targetNeedBuilding = null;
                _needActionArrived = false;
                if (_state == TuanziAIState.SeekFood || _state == TuanziAIState.SeekRest)
                {
                    EnterState(TuanziAIState.Idle, "TargetBuildingUnavailable");
                }
            }
        }

        private bool IsEventForTrackedBuilding(GameObject buildingObj)
        {
            if (buildingObj == null) return false;
            return (TownBuildingRegistry.IsAlive(_assignedBuilding) && _assignedBuilding.GameObject == buildingObj) ||
                   (TownBuildingRegistry.IsAlive(_targetNeedBuilding) && _targetNeedBuilding.GameObject == buildingObj);
        }

        private Vector3 ReserveOrGetDestination(ITownBuilding building, bool reserveSlot)
        {
            if (!TownBuildingRegistry.IsAlive(building)) return transform.position;

            if (reserveSlot)
            {
                BuildingDropZone dz = coordinator != null
                    ? coordinator.GetDropZoneForBuilding(building)
                    : (building.GameObject != null ? building.GameObject.GetComponentInChildren<BuildingDropZone>(true) : null);

                if (dz != null)
                {
                    int workerId = GetInstanceID();
                    if (_reservedDropZone != null && !ReferenceEquals(_reservedDropZone, dz))
                    {
                        _reservedDropZone.ReleaseWorkSlot(workerId);
                    }
                    _reservedDropZone = dz;
                    return dz.ReserveOrGetWorkSlotWorldPosition(workerId);
                }
            }

            return building.EntranceWorldPosition;
        }

        private void ReleaseReservedWorkSlot()
        {
            if (_reservedDropZone != null)
            {
                _reservedDropZone.ReleaseWorkSlot(GetInstanceID());
                _reservedDropZone = null;
            }
        }

        private ITownBuilding FindNearestBuildingSafe(string buildingId = null, TownBuildingRole? role = null, bool requireConstructed = true)
        {
            if (coordinator != null)
            {
                return coordinator.FindNearestBuilding(transform.position, buildingId, role, requireConstructed);
            }

            var buildings = TownBuildingRegistry.Buildings;
            ITownBuilding best = null;
            float bestDistSq = float.MaxValue;
            Vector3 pos = transform.position;

            for (int i = 0; i < buildings.Count; i++)
            {
                ITownBuilding b = buildings[i];
                if (!TownBuildingRegistry.IsAlive(b) || b.IsHiddenForRelocation) continue;
                if (requireConstructed && !b.IsConstructed) continue;
                if (!string.IsNullOrEmpty(buildingId) && b.BuildingId != buildingId && FestivalCatalog.FamilyOf(b.BuildingId) != buildingId) continue;
                if (role.HasValue && b.BuildingRole != role.Value) continue;

                Vector3 diff = b.EntranceWorldPosition - pos;
                diff.y = 0f;
                float distSq = diff.sqrMagnitude;
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    best = b;
                }
            }

            return best;
        }

        private ITownBuilding ResolveRestoredBuilding(int instanceId, string buildingId)
        {
            if (instanceId > 0)
            {
                ITownBuilding exact = TownBuildingRegistry.FindByInstanceId(instanceId);
                if (TownBuildingRegistry.IsAlive(exact) &&
                    (string.IsNullOrEmpty(buildingId) || exact.BuildingId == buildingId))
                {
                    return exact;
                }
            }

            if (!string.IsNullOrEmpty(buildingId))
            {
                return FindNearestBuildingSafe(buildingId, null, requireConstructed: false);
            }

            return null;
        }

        private void StepAmbientQuip(float simDt)
        {
            _ambientQuipTimer -= simDt;
            if (_ambientQuipTimer > 0f) return;

            ResetAmbientQuipTimer();
            string quip = PickWorkQuip(CurrentProfession);
            bool isWorking = _state == TuanziAIState.Working;
            ShowQuipInternal(
                quip,
                isWorking ? BubbleIcon.Work : BubbleIcon.Sparkle,
                isWorking ? BubbleTone.Work : BubbleTone.Happy);
        }

        private void ResetAmbientQuipTimer()
        {
            float min = Mathf.Max(1.0f, AmbientQuipIntervalMin);
            float max = Mathf.Max(min, AmbientQuipIntervalMax);
            _ambientQuipTimer = UnityEngine.Random.Range(min, max);
        }

        private string PickAssignedQuip(TuanziProfessionId prof, ITownBuilding workplace)
        {
            string roleName = TuanziProfessionCatalogSO.GetDefaultDisplayName(prof);
            if (workplace != null && !workplace.IsConstructed)
            {
                return $"收到! 去帮{workplace.DisplayName}施工!";
            }
            if (workplace != null && !string.IsNullOrEmpty(workplace.DisplayName))
            {
                return $"上岗{roleName}! 前往{workplace.DisplayName}~";
            }
            return PickWorkQuip(prof);
        }

        private string PickWorkQuip(TuanziProfessionId prof)
        {
            string[] customLines = null;
            if (professionCatalog != null)
            {
                TuanziProfessionSpec spec = professionCatalog.GetSpec(prof);
                if (spec != null && spec.workQuips != null && spec.workQuips.Length > 0)
                {
                    customLines = spec.workQuips;
                }
            }

            string[] fallbackLines = customLines;
            if (fallbackLines == null || fallbackLines.Length == 0)
            {
                fallbackLines = TuanziProfessionCatalogSO.GetDefaultWorkQuips(prof);
            }

            string picked = TuanziQuipLibrary.PickNonRepeating(
                TuanziQuipLibrary.GetProfessionQuips(prof),
                fallbackLines,
                text => TuanziMoodBubble3D.IsPhraseRecentlyUsed(text),
                GetInstanceID());
            return string.IsNullOrEmpty(picked) ? "今天也是元气满满的一天~" : picked;
        }

        /// <summary>Picks a non-repeating ambient line from a shared category pool with optional custom fallbacks.</summary>
        private string PickCategoryQuip(QuipCategory category, string[] fallbackLines = null)
        {
            return TuanziQuipLibrary.PickNonRepeating(
                TuanziQuipLibrary.GetCategoryQuips(category),
                fallbackLines,
                text => TuanziMoodBubble3D.IsPhraseRecentlyUsed(text),
                GetInstanceID());
        }

        /// <summary>Stable per-Tuanzi voice seed for TuanziVoiceUtteranceEvent (persistent id hash, instance id fallback).</summary>
        private int ResolveVoiceSeed()
        {
            EnsurePersistentIdentity();
            return !string.IsNullOrEmpty(_persistentId) ? StableStringHash(_persistentId) : GetInstanceID();
        }

        /// <summary>Maps bubble icon/tone (then punctuation contour) to the M8 procedural gibberish voice tone.</summary>
        private static TuanziVoiceTone ResolveVoiceTone(BubbleIcon icon, BubbleTone tone, string text)
        {
            if (tone == BubbleTone.Panic || icon == BubbleIcon.Panic) return TuanziVoiceTone.Panic;
            if (icon == BubbleIcon.Dizzy) return TuanziVoiceTone.Dizzy;
            if (tone == BubbleTone.Sleep || icon == BubbleIcon.Sleep) return TuanziVoiceTone.Sleepy;
            if (tone == BubbleTone.Pout || icon == BubbleIcon.Pout) return TuanziVoiceTone.Pout;
            if (tone == BubbleTone.Hungry || icon == BubbleIcon.Bread) return TuanziVoiceTone.Hungry;
            if (tone == BubbleTone.Work || icon == BubbleIcon.Work) return TuanziVoiceTone.Work;
            if (text != null && (text.IndexOf('?') >= 0 || text.IndexOf('？') >= 0)) return TuanziVoiceTone.Curious;
            if (text != null && (text.IndexOf('!') >= 0 || text.IndexOf('！') >= 0)) return TuanziVoiceTone.Exclaim;
            if (tone == BubbleTone.Happy) return TuanziVoiceTone.Happy;
            return TuanziVoiceTone.Neutral;
        }

        private void ShowQuipInternal(string text, BubbleIcon icon, BubbleTone tone, float durationOverride = -1f)
        {
            if (string.IsNullOrEmpty(text)) return;

            float duration = durationOverride > 0f ? durationOverride : BubbleDefaultDuration;

            // Panic/dizzy/grabbed reactions, explicit timed messages, and emotionally committed states
            // bypass ambient dedup/cooldown/cap culling; pure ambient chatter is budgeted.
            bool highPriority = tone == BubbleTone.Panic || icon == BubbleIcon.Panic || icon == BubbleIcon.Dizzy ||
                                durationOverride > 0f ||
                                _state == TuanziAIState.GrabbedInterrupted ||
                                _windTumbleTimer > 0f ||
                                _state == TuanziAIState.PoutStrike ||
                                _state == TuanziAIState.SlackSleep ||
                                (_facade != null && _facade.ExpressionController != null &&
                                 _facade.ExpressionController.CurrentExpression == TuanziExpressionController.TuanziExpression.Dizzy);

            bool shown = _moodBubble != null && _moodBubble.TryShowCoordinatedQuip(text, icon, tone, duration, highPriority);
            if (!shown) return;

            int exprIdx = _facade != null && _facade.ExpressionController != null
                ? (int)_facade.ExpressionController.CurrentExpression
                : 0;
            EventBus.Publish(new TuanziQuipEvent(gameObject, text, exprIdx, _state.ToString()));
            GetTraitVoiceTuning(out float traitPitch, out float traitTempo);
            EventBus.Publish(new TuanziVoiceUtteranceEvent(
                gameObject,
                ResolveVoiceSeed(),
                text,
                ResolveVoiceTone(icon, tone, text),
                transform.position,
                highPriority ? 0.9f : 0.45f,
                traitPitch,
                traitTempo));
        }

        private void FacePositionXZ(Vector3 worldTarget, float dt)
        {
            Vector3 dir = worldTarget - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0004f) return;

            Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            if (dt > 0f && Application.isPlaying)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-10f * dt));
            }
            else
            {
                transform.rotation = targetRot;
            }
        }

        private static bool TrySampleWithinBounds(
            Vector3 probePos,
            Vector2 boundsMin,
            Vector2 boundsMax,
            int walkableMask,
            out Vector3 safePos)
        {
            for (int i = 0; i < WalkableSampleRadii.Length; i++)
            {
                if (!NavMesh.SamplePosition(probePos, out NavMeshHit hit, WalkableSampleRadii[i], walkableMask))
                {
                    continue;
                }

                Vector3 p = hit.position;
                if (IsInsideBoundsXZ(p, boundsMin, boundsMax))
                {
                    safePos = p;
                    return true;
                }

                Vector3 clamped = ClampToPlayableXZ(p, boundsMin, boundsMax);
                if (NavMesh.SamplePosition(clamped, out NavMeshHit clampedHit, 0.75f, walkableMask) &&
                    IsInsideBoundsXZ(clampedHit.position, boundsMin, boundsMax))
                {
                    safePos = clampedHit.position;
                    return true;
                }
            }

            safePos = probePos;
            return false;
        }

        private static bool IsInsideBoundsXZ(Vector3 p, Vector2 min, Vector2 max)
        {
            return p.x >= min.x && p.x <= max.x && p.z >= min.y && p.z <= max.y;
        }

        private static Vector3 ClampToPlayableXZ(Vector3 p, Vector2 min, Vector2 max)
        {
            return new Vector3(
                Mathf.Clamp(p.x, min.x, max.x),
                0f,
                Mathf.Clamp(p.z, min.y, max.y));
        }

        private static float XZDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static bool IsWorkState(TuanziAIState state)
        {
            return state == TuanziAIState.GoToWork || state == TuanziAIState.Working;
        }

        private static bool IsMovingState(TuanziAIState state)
        {
            return state == TuanziAIState.GoToWork ||
                   state == TuanziAIState.SeekFood ||
                   state == TuanziAIState.SeekRest ||
                   state == TuanziAIState.Wander;
        }

        private static bool IsBuildingOperational(ITownBuilding b)
        {
            return TownBuildingRegistry.IsAlive(b) && !b.IsHiddenForRelocation;
        }

        private static bool IsDemolishedTarget(ITownBuilding b, BuildingDemolishedEvent e)
        {
            if (ReferenceEquals(b, null)) return false;
            if (!TownBuildingRegistry.IsAlive(b)) return true;
            if (e.BuildingObject != null && b.GameObject == e.BuildingObject) return true;
            return string.Equals(b.BuildingId, e.BuildingId, StringComparison.Ordinal) &&
                   b.PrimaryCell == e.PrimaryCell;
        }
    }
}
