using System.Collections.Generic;
using TuanTuanTown.Core;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace TuanTuanTown.GridBuilding
{
    /// <summary>
    /// Runtime instance of a placed Pack1 building on the 2.0m primary grid.
    /// Supports fixed-footprint Lv1->Lv4 upgrades, A/B/C/D style switching, 90 deg rotation,
    /// construction fence phase, Q-elastic bounce pop-in, and NavMesh carving.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlacedBuildingInstance : MonoBehaviour, ITownBuilding, ITownBuildingDropZoneVisual, ITownBuildingInterior
    {
        [SerializeField, HideInInspector] private int instanceId;
        [SerializeField, HideInInspector] private BuildingDefinitionSO definition;
        [SerializeField, HideInInspector] private Vector2Int primaryOrigin;
        [SerializeField, HideInInspector] private int rotationSteps;
        [SerializeField, HideInInspector] private int currentLevel = 1;
        [SerializeField, HideInInspector] private int currentVariant;
        [SerializeField, HideInInspector] private BuildingBuildState buildState = BuildingBuildState.Completed;
        [SerializeField, HideInInspector] private Transform _visualRoot;
        [SerializeField, HideInInspector] private Transform _fenceRoot;
        [SerializeField, HideInInspector] private GameObject _activeModelGo;
        [SerializeField, HideInInspector] private GameObject _selectionRing;
        [SerializeField, HideInInspector] private BoxCollider _pickCollider;
        [SerializeField, HideInInspector] private NavMeshModifierVolume _navObstacle;
        [SerializeField, HideInInspector] private BuildingInteriorView _interiorView;

        public int InstanceId { get => instanceId; private set => instanceId = value; }
        public BuildingDefinitionSO Definition { get => definition; private set => definition = value; }
        public Vector2Int PrimaryOrigin { get => primaryOrigin; private set => primaryOrigin = value; }
        public int RotationSteps { get => rotationSteps; private set => rotationSteps = value; }
        public int CurrentLevel { get => currentLevel; private set => currentLevel = value; }
        public int CurrentVariant { get => currentVariant; private set => currentVariant = value; }
        public BuildingBuildState BuildState { get => buildState; private set => buildState = value; }
        public float ConstructionProgress { get; private set; } = 1f;

        // ITownBuilding implementation (M0_Core decoupled contract)
        public string BuildingId => definition != null ? definition.buildingId : string.Empty;
        public string DisplayName => definition != null ? definition.displayName : gameObject.name;
        public TownBuildingRole BuildingRole => definition != null ? (TownBuildingRole)(int)definition.category : TownBuildingRole.Residence;
        public int Level => currentLevel;
        public bool IsConstructed => buildState == BuildingBuildState.Completed;
        public bool IsHiddenForRelocation => _hiddenForRelocation;
        public Vector2Int PrimaryCell => primaryOrigin;
        public Vector3 WorldCenter => transform.position;
        public Vector3 EntranceWorldPosition
        {
            get
            {
                Vector3 pos = definition != null
                    ? transform.TransformPoint(definition.dropZoneLocalOffset)
                    : transform.position + transform.forward * -3.5f;
                pos.y = 0f;
                return pos;
            }
        }
        public float DropZoneRadius => definition != null ? Mathf.Max(0.8f, definition.dropZoneRadius) : 1.25f;
        public float DropZoneRingMaxDiameter => definition != null ? definition.dropZoneRingMaxDiameter : 0f;
        public Vector3 FootprintWorldSize => WorldFootprintSize;
        public GameObject GameObject => gameObject;

        private static readonly Dictionary<Color32, Material> s_fallbackColorMats = new Dictionary<Color32, Material>(8);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetFallbackMaterialCache()
        {
            s_fallbackColorMats.Clear();
        }

        // ITownBuildingInterior implementation (M0_Core decoupled contract)
        public bool HasVacantBed => EnsureInteriorView().HasVacantBed;
        public BuildingInteriorView InteriorView => EnsureInteriorView();
        public Vector3 DoorThresholdWorldPosition => EnsureInteriorView().DoorThresholdWorldPosition;
        public Vector3 DoorThresholdSurfaceWorldPosition => EnsureInteriorView().DoorThresholdSurfaceWorldPosition;
        public Vector3 DoorOuterStandWorldPosition => EnsureInteriorView().DoorOuterStandWorldPosition;
        public Vector3 DoorOuterStepStandWorldPosition => EnsureInteriorView().DoorOuterStepStandWorldPosition;
        public Vector3 DoorOuterYieldWorldPosition => EnsureInteriorView().DoorOuterYieldWorldPosition;
        public Vector3 DoorInnerFoyerWorldPosition => EnsureInteriorView().DoorInnerFoyerWorldPosition;
        public Vector3 DoorInnerWaitWorldPosition => EnsureInteriorView().DoorInnerWaitWorldPosition;
        public Vector3 DoorHandleWorldPosition => EnsureInteriorView().DoorHandleWorldPosition;
        public bool DoorHingeOnRight => EnsureInteriorView().DoorHingeOnRight;
        public bool DoorSwingsOutward => EnsureInteriorView().DoorSwingsOutward;
        public float DoorFloorHeightY => EnsureInteriorView().DoorFloorHeightY;
        public bool HasAnimatedDoor => IsConstructed && !_hiddenForRelocation && EnsureInteriorView().HasAnimatedDoor;
        public bool IsDoorClearForPassage => !HasAnimatedDoor || (_interiorView != null && _interiorView.IsDoorClearForPassage);
        public int InteriorLayoutVersion => EnsureInteriorView().InteriorLayoutVersion;
        public float DoorOpenFraction => _interiorView != null ? _interiorView.DoorOpenFraction : 0f;
        public bool HasVisibleInterior => IsConstructed && !_hiddenForRelocation && EnsureInteriorView().HasVisibleInterior;
        public int WorkerInsideCount => _interiorView != null ? _interiorView.WorkerInsideCount : 0;

        public bool TryAcquireDoorPassage(object requester)
        {
            return EnsureInteriorView().TryAcquireDoorPassage(requester);
        }

        public void ReleaseDoorPassage(object requester)
        {
            if (_interiorView != null) _interiorView.ReleaseDoorPassage(requester);
        }

        public void RequestDoorOpen(object requester)
        {
            EnsureInteriorView().RequestDoorOpen(requester);
        }

        public void ReleaseDoorOpen(object requester)
        {
            if (_interiorView != null) _interiorView.ReleaseDoorOpen(requester);
        }

        public void SnapDoorState(float openFraction)
        {
            EnsureInteriorView().SnapDoorState(openFraction);
        }

        public void StepDoorAnimation(float dt)
        {
            if (_interiorView != null) _interiorView.StepDoorAnimation(dt);
        }

        public bool TryReserveWorkStation(object worker, out WorkStationSlot slot, bool visitor = false)
        {
            return EnsureInteriorView().TryReserveWorkStation(worker, out slot, visitor);
        }

        public void ReleaseWorkStation(object worker)
        {
            if (_interiorView != null) _interiorView.ReleaseWorkStation(worker);
        }

        public void NotifyWorkerEnteredInterior(object worker)
        {
            EnsureInteriorView().NotifyWorkerEnteredInterior(worker);
        }

        public void NotifyWorkerExitedInterior(object worker)
        {
            if (_interiorView != null) _interiorView.NotifyWorkerExitedInterior(worker);
        }

        public void SetWorkerInsideCount(int count)
        {
            EnsureInteriorView().SetWorkerInsideCount(count);
        }

        public void SetInspectCutaway(bool active)
        {
            EnsureInteriorView().SetInspectCutaway(active);
        }

        private BuildingInteriorView EnsureInteriorView()
        {
            if (_interiorView == null)
            {
                _interiorView = gameObject.GetComponent<BuildingInteriorView>();
                if (_interiorView == null) _interiorView = gameObject.AddComponent<BuildingInteriorView>();
                _interiorView.Initialize(this);
                if (_activeModelGo != null) _interiorView.BindExteriorModel(_activeModelGo);
            }
            return _interiorView;
        }

        private void Start()
        {
            if (definition != null)
            {
                var iv = EnsureInteriorView();
                iv.Initialize(this);
                if (_activeModelGo != null) iv.BindExteriorModel(_activeModelGo);
            }
        }

        private void OnEnable()
        {
            if (definition != null && instanceId > 0)
            {
                TownBuildingRegistry.Register(this);
            }
        }

        private void OnDisable()
        {
            TownBuildingRegistry.Unregister(this);
        }

        private void OnDestroy()
        {
            TownBuildingRegistry.Unregister(this);
        }

        private float _constructionDuration;
        private float _constructionElapsed;
        private float _bounceElapsed = 99f;
        private float _bounceDuration = 0.44f;
        private float _bounceOvershoot = 1.15f;
        private bool _isSelected;
        private bool _hiddenForRelocation;
        private System.Action<PlacedBuildingInstance> _onConstructionCompleted;

        public Vector2Int RotatedPrimarySize =>
            Definition != null
                ? GridMath.GetRotatedSize(Definition.primaryFootprint, RotationSteps)
                : new Vector2Int(3, 3);

        public Vector3 WorldFootprintSize =>
            new Vector3(
                RotatedPrimarySize.x * GridConstants.PrimaryCellSize,
                Definition != null ? Definition.visualHeightEstimate : 4.5f,
                RotatedPrimarySize.y * GridConstants.PrimaryCellSize);

        public void Initialize(
            int instanceId,
            BuildingDefinitionSO definition,
            Vector2Int primaryOrigin,
            int rotationSteps,
            int level,
            int variantIndex,
            Vector3 worldCenter,
            bool startUnderConstruction,
            GridBuildingConfigSO config,
            System.Action<PlacedBuildingInstance> onCompleted = null)
        {
            InstanceId = instanceId;
            Definition = definition;
            PrimaryOrigin = primaryOrigin;
            RotationSteps = GridMath.NormalizeRotationSteps(rotationSteps);
            CurrentLevel = Mathf.Clamp(level, 1, 4);
            CurrentVariant = Mathf.Clamp(variantIndex, 0, 3);
            _onConstructionCompleted = onCompleted;

            if (config != null)
            {
                _bounceDuration = Mathf.Max(0.15f, config.buildBounceDuration);
                _bounceOvershoot = Mathf.Max(1.02f, config.buildBounceOvershoot);
            }

            EnsureStructure(config);
            ApplyTransform(worldCenter, RotationSteps);
            UpdatePhysicsAndNavBounds();

            if (startUnderConstruction)
            {
                var lvEntry = definition.GetLevelEntry(CurrentLevel);
                float baseDur = lvEntry != null ? lvEntry.buildDurationSeconds : 1.4f;
                float scale = config != null ? config.constructionDurationScale : 1.0f;
                BeginConstruction(Mathf.Max(0.25f, baseDur * scale));
            }
            else
            {
                CompleteImmediately(playBounce: true);
            }

            if (isActiveAndEnabled && definition != null && instanceId > 0)
            {
                TownBuildingRegistry.Register(this);
            }
        }

        private void EnsureStructure(GridBuildingConfigSO config)
        {
            if (_visualRoot == null)
            {
                var vr = new GameObject("VisualRoot");
                vr.transform.SetParent(transform, false);
                _visualRoot = vr.transform;

                var mod = vr.AddComponent<NavMeshModifier>();
                mod.ignoreFromBuild = true;
                mod.applyToChildren = true;
            }

            if (_fenceRoot == null)
            {
                _fenceRoot = BuildConstructionFenceVisual(config);
                _fenceRoot.SetParent(transform, false);
                _fenceRoot.gameObject.SetActive(false);

                var mod = _fenceRoot.gameObject.AddComponent<NavMeshModifier>();
                mod.ignoreFromBuild = true;
                mod.applyToChildren = true;
            }

            if (_pickCollider == null)
            {
                _pickCollider = gameObject.GetComponent<BoxCollider>();
                if (_pickCollider == null) _pickCollider = gameObject.AddComponent<BoxCollider>();
            }

            var rootNavMod = gameObject.GetComponent<NavMeshModifier>();
            if (rootNavMod == null)
            {
                rootNavMod = gameObject.AddComponent<NavMeshModifier>();
                rootNavMod.ignoreFromBuild = true;
                rootNavMod.applyToChildren = false;
            }

            if (_navObstacle == null)
            {
                _navObstacle = gameObject.GetComponent<NavMeshModifierVolume>();
                if (_navObstacle == null) _navObstacle = gameObject.AddComponent<NavMeshModifierVolume>();
                _navObstacle.area = GridConstants.NotWalkableAreaIndex;
            }

            if (_selectionRing == null)
            {
                _selectionRing = BuildSelectionFrameVisual(config);
                _selectionRing.transform.SetParent(transform, false);
                _selectionRing.SetActive(false);
            }

            var interior = EnsureInteriorView();
            interior.Initialize(this);
        }

        public void ApplyTransform(Vector3 worldCenter, int rotationSteps)
        {
            RotationSteps = GridMath.NormalizeRotationSteps(rotationSteps);
            transform.position = worldCenter;
            transform.rotation = Quaternion.Euler(0f, GridMath.StepsToYawDegrees(RotationSteps), 0f);
        }

        public void UpdatePlacement(Vector2Int newPrimaryOrigin, int newRotationSteps, Vector3 worldCenter)
        {
            PrimaryOrigin = newPrimaryOrigin;
            ApplyTransform(worldCenter, newRotationSteps);
            UpdatePhysicsAndNavBounds();
            if (_interiorView != null) _interiorView.OnBuildingPlacementUpdated();
            PlayBouncePop();
        }

        public bool SetLevelAndVariant(int newLevel, int newVariant, bool withConstructionFence, GridBuildingConfigSO config)
        {
            int clampedLv = Mathf.Clamp(newLevel, 1, 4);
            int clampedVar = Mathf.Clamp(newVariant, 0, 3);
            if (clampedLv == CurrentLevel && clampedVar == CurrentVariant && BuildState == BuildingBuildState.Completed)
            {
                return false;
            }

            CurrentLevel = clampedLv;
            CurrentVariant = clampedVar;

            if (withConstructionFence)
            {
                var lvEntry = Definition != null ? Definition.GetLevelEntry(CurrentLevel) : null;
                float dur = (lvEntry != null ? lvEntry.buildDurationSeconds * 0.75f : 1.0f) *
                            (config != null ? config.constructionDurationScale : 1.0f);
                BeginConstruction(Mathf.Max(0.25f, dur));
            }
            else
            {
                CompleteImmediately(playBounce: true);
            }
            return true;
        }

        public bool TrySetVariant(int variant)
        {
            int clamped = Mathf.Clamp(variant, 0, 3);
            if (clamped == CurrentVariant) return false;

            CurrentVariant = clamped;
            if (IsConstructed) CompleteImmediately(playBounce: true);
            return true;
        }

        internal float SavedConstructionDuration => IsConstructed ? 0f : _constructionDuration;

        internal void RestoreConstructionProgress(float duration, float progress)
        {
            _constructionDuration = duration;
            ConstructionProgress = Mathf.Clamp01(progress);
            _constructionElapsed = ConstructionProgress * duration;
            UpdateConstructionFence();
        }

        private void UpdateConstructionFence()
        {
            if (_fenceRoot == null) return;
            float scaleY = Mathf.Lerp(0.45f, 1.0f, Mathf.Sin(ConstructionProgress * Mathf.PI * 0.5f));
            _fenceRoot.localScale = new Vector3(1f, scaleY, 1f);
        }

        public void CompleteImmediately(bool playBounce)
        {
            BuildState = BuildingBuildState.Completed;
            ConstructionProgress = 1f;
            if (_fenceRoot != null) _fenceRoot.gameObject.SetActive(false);
            RebuildModelVisual();
            if (playBounce) PlayBouncePop();
            else _visualRoot.localScale = Vector3.one;
        }

        public void BeginConstruction(float durationSeconds)
        {
            BuildState = BuildingBuildState.UnderConstruction;
            _constructionDuration = Mathf.Max(0.15f, durationSeconds);
            _constructionElapsed = 0f;
            ConstructionProgress = 0f;

            if (_activeModelGo != null)
            {
                if (Application.isPlaying) Destroy(_activeModelGo);
                else DestroyImmediate(_activeModelGo);
                _activeModelGo = null;
            }

            if (_fenceRoot != null)
            {
                _fenceRoot.gameObject.SetActive(true);
                _fenceRoot.localScale = new Vector3(1f, 0.25f, 1f);
            }
            if (_interiorView != null) _interiorView.OnBuildingHiddenOrUnderConstruction();
        }

        public void SetSelected(bool selected)
        {
            _isSelected = selected;
            if (_selectionRing != null) _selectionRing.SetActive(selected && !_hiddenForRelocation);
            if (_interiorView != null) _interiorView.SetInspectCutaway(selected && !_hiddenForRelocation && IsConstructed);
        }

        public void SetHiddenForRelocation(bool hidden)
        {
            _hiddenForRelocation = hidden;
            if (_visualRoot != null) _visualRoot.gameObject.SetActive(!hidden);
            if (_fenceRoot != null) _fenceRoot.gameObject.SetActive(!hidden && BuildState == BuildingBuildState.UnderConstruction);
            if (_pickCollider != null) _pickCollider.enabled = !hidden;
            if (_navObstacle != null) _navObstacle.enabled = !hidden;
            if (_selectionRing != null) _selectionRing.SetActive(_isSelected && !hidden);
            if (_interiorView != null)
            {
                if (hidden) _interiorView.OnBuildingHiddenOrUnderConstruction();
                else
                {
                    _interiorView.Initialize(this);
                    if (_activeModelGo != null) _interiorView.BindExteriorModel(_activeModelGo);
                }
            }
        }

        internal void RefreshLibraryModel(GridBuildingCatalogSO library)
        {
            if(!library || !Definition || !FestivalModels.HasCustomModel(BuildingId)) return;
            var current=library.FindBuilding(BuildingId);
            if(!current || !current.models || current==Definition) return;
            Definition=current;
            if(IsConstructed) RebuildModelVisual();
        }

        public void RehydrateRuntime(int assignedId, GridBuildingConfigSO config, System.Action<PlacedBuildingInstance> onCompleted)
        {
            InstanceId = assignedId;
            _onConstructionCompleted = onCompleted;
            if (config != null)
            {
                _bounceDuration = Mathf.Max(0.15f, config.buildBounceDuration);
                _bounceOvershoot = Mathf.Max(1.02f, config.buildBounceOvershoot);
            }
            EnsureStructure(config);
            UpdatePhysicsAndNavBounds();
            if (BuildState == BuildingBuildState.Completed)
            {
                ConstructionProgress = 1f;
                if (_fenceRoot != null) _fenceRoot.gameObject.SetActive(false);
                if (_visualRoot != null) _visualRoot.localScale = Vector3.one;
                if (_interiorView != null && _activeModelGo != null)
                {
                    _interiorView.BindExteriorModel(_activeModelGo);
                }
            }
            if (isActiveAndEnabled && definition != null && instanceId > 0)
            {
                TownBuildingRegistry.Register(this);
            }
        }

        public void PlayBouncePop()
        {
            _bounceElapsed = 0f;
        }

        private void Update()
        {
            if (BuildState == BuildingBuildState.UnderConstruction)
            {
                _constructionElapsed += Time.deltaTime;
                ConstructionProgress = Mathf.Clamp01(_constructionElapsed / Mathf.Max(0.05f, _constructionDuration));

                UpdateConstructionFence();

                if (ConstructionProgress >= 1f)
                {
                    CompleteImmediately(playBounce: true);
                    _onConstructionCompleted?.Invoke(this);
                }
            }

            if (_bounceElapsed < _bounceDuration && _visualRoot != null)
            {
                _bounceElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_bounceElapsed / _bounceDuration);
                Vector3 squashStretch = EvaluateQBounceScale(t, _bounceOvershoot);
                _visualRoot.localScale = squashStretch;
                if (t >= 1f)
                {
                    _visualRoot.localScale = Vector3.one;
                }
            }
        }

        public static Vector3 EvaluateQBounceScale(float t, float overshoot = 1.15f)
        {
            if (t >= 1f) return Vector3.one;
            // Smooth Q-elastic pop: rises quickly from squash to peak overshoot at t=0.22, then damped cosine settle
            float y;
            if (t < 0.22f)
            {
                float u = Mathf.Sin((t / 0.22f) * Mathf.PI * 0.5f);
                y = Mathf.Lerp(0.20f, overshoot, u);
            }
            else
            {
                float s = (t - 0.22f) / 0.78f;
                float env = Mathf.Exp(-4.6f * s) * (1f - s);
                y = 1f + (overshoot - 1f) * env * Mathf.Cos(s * Mathf.PI * 2.5f);
            }
            float xz = 1f / Mathf.Sqrt(Mathf.Max(0.45f, y));
            xz = Mathf.Lerp(xz, 1f, t * 0.45f);
            return new Vector3(xz, y, xz);
        }

        private void RebuildModelVisual()
        {
            if (_activeModelGo != null)
            {
                if (Application.isPlaying) Destroy(_activeModelGo);
                else DestroyImmediate(_activeModelGo);
                _activeModelGo = null;
            }

            if (Definition == null) return;
            var prefab = Definition.GetPrefab(CurrentLevel, CurrentVariant);
            if (prefab == null) return;

            _activeModelGo = Instantiate(prefab, _visualRoot, false);
            _activeModelGo.name = $"{Definition.buildingId}_Lv{CurrentLevel}_{(BuildingVariant)CurrentVariant}";
            _activeModelGo.transform.localPosition = Vector3.zero;
            _activeModelGo.transform.localRotation = Quaternion.Euler(0f, Definition.meshYawOffset, 0f);
            _activeModelGo.transform.localScale = Vector3.one;

            // Ensure visual model child has no stray colliders interfering with root pick collider
            var childColliders = _activeModelGo.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < childColliders.Length; i++)
            {
                childColliders[i].enabled = false;
            }

            if (CurrentLevel>=3 && FestivalModels.RideNames.ContainsKey(BuildingId))
                _activeModelGo.AddComponent<FestivalRide>().BindBlueprint(BuildingId,CurrentVariant);
            if (BuildingId=="B_MintMill")
                _activeModelGo.AddComponent<FestivalRide>().BindBlueprint(BuildingId);
            var interior = EnsureInteriorView();
            interior.Initialize(this);
            LeisureModels.Vehicles(_activeModelGo,this);
            if(BuildingId==MarketCatalog.Station && Definition.models!=null)
                _activeModelGo.AddComponent<ExchangeBelt>().Bind();
            if(BuildingId=="B_HoneyHaven" && Definition.models!=null)
                _activeModelGo.AddComponent<HavenBee>().Bind(CurrentLevel);
            if(BuildingId=="B_StrawberryOrchard" && Definition.models!=null)
                _activeModelGo.AddComponent<OrchardYard>().Bind(interior,CurrentLevel);
            if(BuildingId=="B_DairyRanch" && Definition.models!=null)
                _activeModelGo.AddComponent<RanchYard>().Bind(interior);
            if(BuildingId=="B_WheatFarm" && Definition.models!=null)
                _activeModelGo.AddComponent<HarvestYard>().Bind(interior,CurrentVariant,CurrentLevel);
            if((BuildingId==MarketCatalog.Mill || BuildingId=="B_MaterialWorkshop") && Definition.models!=null)
                _activeModelGo.AddComponent<BuildingSupplies>().Bind(interior);
            if(BuildingId=="B_GlazeKiln" && Definition.models!=null)
                _activeModelGo.AddComponent<GlazeStudio>().Bind(interior);
            if(BuildingId=="B_TownPlaza" && Definition.models!=null)
                _activeModelGo.AddComponent<PlazaChime>().Bind(interior);
            if((BuildingId=="B_TuanziWarehouse" || FestivalModels.WarehouseNames.ContainsKey(BuildingId)) && Definition.models!=null)
                _activeModelGo.AddComponent<LoadingDock>().Bind(interior);
            if(BuildingId=="B_BerryKitchen" && Definition.models!=null)
                _activeModelGo.AddComponent<PastryShift>().Bind(interior,true);
            if(BuildingId=="B_StoneQuarry" && Definition.models!=null)
                _activeModelGo.AddComponent<QuarryShift>().Bind(interior,CurrentVariant,CurrentLevel);
            if(BuildingId=="B_LumberCamp" && Definition.models!=null)
                _activeModelGo.AddComponent<TimberBench>().Bind(interior);
            if(BuildingId=="B_ConvenienceStore" && Definition.models!=null)
                _activeModelGo.AddComponent<StockKeeper>().Bind(interior);
            if((FestivalModels.IsShopModel(BuildingId) || BuildingId=="B_LumberCamp" || BuildingId=="B_ConvenienceStore" || BuildingId=="B_MushroomCottage" || BuildingId=="B_CraftWorkshop" || BuildingId=="B_WarmCanteen" || BuildingId=="B_ResearchInstitute" || BuildingId=="B_FineCraftFactory" || (BuildingId==MarketCatalog.Mill || BuildingId=="B_MaterialWorkshop") || BuildingId=="B_GlazeKiln" || BuildingId=="B_ClawArcade" || BuildingId=="B_TownPlaza" || (BuildingId=="B_TuanziWarehouse" || FestivalModels.WarehouseNames.ContainsKey(BuildingId)) || BuildingId=="B_BerryKitchen" || FestivalModels.ManorNames.ContainsKey(BuildingId) || BuildingId=="B_GardenVilla" || FestivalModels.ResidenceNames.ContainsKey(BuildingId) || BuildingId=="B_CreamApartment") && Definition.models!=null)
                Definition.models.FurnishShop(_activeModelGo,BuildingId);
            interior.BindExteriorModel(_activeModelGo);
        }

        private void UpdatePhysicsAndNavBounds()
        {
            if (Definition == null) return;
            // Use unrotated local footprint since transform itself is rotated by RotationSteps * 90 deg
            float w = Definition.primaryFootprint.x * GridConstants.PrimaryCellSize;
            float d = Definition.primaryFootprint.y * GridConstants.PrimaryCellSize;
            float h = Mathf.Max(2.5f, Definition.visualHeightEstimate);

            if (_pickCollider != null)
            {
                _pickCollider.center = new Vector3(0f, h * 0.5f, 0f);
                _pickCollider.size = new Vector3(w - 0.12f, h, d - 0.12f);
            }

            if (_navObstacle != null)
            {
                float margin = Mathf.Clamp(Definition.navObstacleMargin, 0.08f, 0.18f);
                _navObstacle.center = new Vector3(0f, 1.45f, 0f);
                _navObstacle.size = new Vector3(Mathf.Max(1.0f, w - margin), 4.1f, Mathf.Max(1.0f, d - margin));
            }
        }

        private Transform BuildConstructionFenceVisual(GridBuildingConfigSO config)
        {
            var root = new GameObject("ConstructionFence").transform;
            float w = Definition != null ? Definition.primaryFootprint.x * GridConstants.PrimaryCellSize : 6f;
            float d = Definition != null ? Definition.primaryFootprint.y * GridConstants.PrimaryCellSize : 6f;
            float hw = w * 0.5f - 0.25f;
            float hd = d * 0.5f - 0.25f;

            Material fenceMat = config != null && config.constructionFenceMaterial != null
                ? config.constructionFenceMaterial
                : CreateFallbackColorMaterial(new Color(0.88f, 0.66f, 0.34f, 1f));
            Material coneMat = CreateFallbackColorMaterial(new Color(0.98f, 0.52f, 0.24f, 1f));

            // 4 corner posts
            Vector3[] corners =
            {
                new Vector3(-hw, 0f, -hd),
                new Vector3( hw, 0f, -hd),
                new Vector3( hw, 0f,  hd),
                new Vector3(-hw, 0f,  hd),
            };

            for (int i = 0; i < 4; i++)
            {
                var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                post.name = $"FencePost_{i}";
                post.transform.SetParent(root, false);
                post.transform.localPosition = corners[i] + new Vector3(0f, 0.52f, 0f);
                post.transform.localScale = new Vector3(0.22f, 0.52f, 0.22f);
                DestroySafeCollider(post);
                post.GetComponent<Renderer>().sharedMaterial = coneMat;

                Vector3 a = corners[i];
                Vector3 b = corners[(i + 1) % 4];
                Vector3 mid = (a + b) * 0.5f;
                float len = Vector3.Distance(a, b);
                Quaternion rot = Quaternion.LookRotation((b - a).normalized, Vector3.up);

                for (int r = 0; r < 2; r++)
                {
                    var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    rail.name = $"FenceRail_{i}_{r}";
                    rail.transform.SetParent(root, false);
                    rail.transform.localPosition = mid + new Vector3(0f, r == 0 ? 0.36f : 0.76f, 0f);
                    rail.transform.localRotation = rot;
                    rail.transform.localScale = new Vector3(0.11f, 0.14f, len);
                    DestroySafeCollider(rail);
                    rail.GetComponent<Renderer>().sharedMaterial = fenceMat;
                }
            }

            // Central cute wooden workbench crate during construction
            var crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.name = "BuildScaffoldCrate";
            crate.transform.SetParent(root, false);
            crate.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            crate.transform.localScale = new Vector3(1.55f, 1.1f, 1.55f);
            DestroySafeCollider(crate);
            crate.GetComponent<Renderer>().sharedMaterial = fenceMat;

            return root;
        }

        private GameObject BuildSelectionFrameVisual(GridBuildingConfigSO config)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "SelectionFootprint";
            DestroySafeCollider(go);

            float w = Definition != null ? Definition.primaryFootprint.x * GridConstants.PrimaryCellSize : 6f;
            float d = Definition != null ? Definition.primaryFootprint.y * GridConstants.PrimaryCellSize : 6f;
            go.transform.localPosition = new Vector3(0f, 0.055f, 0f);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(w + 0.16f, d + 0.16f, 1f);

            var rend = go.GetComponent<Renderer>();
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
            if (config != null && config.footprintQuadMaterial != null)
            {
                rend.sharedMaterial = config.footprintQuadMaterial;
            }
            else
            {
                rend.sharedMaterial = CreateFallbackColorMaterial(new Color(1f, 0.86f, 0.25f, 0.40f));
            }
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", new Color(1f, 0.88f, 0.28f, 0.36f));
            mpb.SetColor("_RimColor", new Color(1f, 0.96f, 0.55f, 0.95f));
            rend.SetPropertyBlock(mpb);
            return go;
        }

        private static void DestroySafeCollider(GameObject go)
        {
            var c = go.GetComponent<Collider>();
            if (c == null) return;
            if (Application.isPlaying) Destroy(c);
            else DestroyImmediate(c);
        }

        private static Material CreateFallbackColorMaterial(Color col)
        {
            Color32 key = (Color32)col;
            if (s_fallbackColorMats.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }
            var sh = Shader.Find("TuanTuanTown/SoftToonLit") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(sh) { hideFlags = HideFlags.DontSave };
            m.SetColor("_BaseColor", col);
            m.enableInstancing = true;
            s_fallbackColorMats[key] = m;
            return m;
        }
    }
}
