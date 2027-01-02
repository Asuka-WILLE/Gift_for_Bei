using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    /// <summary>
    /// Core orchestrator of M4_GridBuilding:
    ///   - Manages the dual-precision 2.0m primary / 1.0m sub-grid occupancy layer
    ///   - Drives ghost placement preview (Green/Red), R-key 90 deg rotation, placement,
    ///     in-place Lv1->Lv4 upgrades, A/B/C/D style switching, free relocation, and demolition
    ///   - Drives 10-style 4-neighbor bitmask road auto-tiling + incremental NavMesh updates
    ///   - Strictly decoupled via M0_Core EventBus and ISaveable
    /// </summary>
    [DisallowMultipleComponent]
    public partial class GridBuildingController : MonoBehaviour, ISaveable, ISaveableValidator, ITownZoneService
    {
        [Header("Catalog & References")]
        [SerializeField] private GridBuildingCatalogSO catalog;
        [SerializeField] private UnityEngine.Camera raycastCamera;
        [SerializeField] private TownNavMeshManager navMeshManager;
        [SerializeField] private PlacementPreviewController previewController;
        [SerializeField] private TownGroundPaintController groundPaintController;
        [SerializeField] private MeadowFoliageScatter meadowFoliage;

        [Header("Scene Containers")]
        [SerializeField] private Transform buildingsContainer;
        [SerializeField] private Transform roadsContainer;
        [SerializeField] private Transform decorationsContainer;

        private TownGridData _grid;
        private int _nextInstanceId = 1;

        private readonly Dictionary<int, PlacedBuildingInstance> _buildings = new Dictionary<int, PlacedBuildingInstance>();
        private readonly Dictionary<Vector2Int, PlacedRoadInstance> _roads = new Dictionary<Vector2Int, PlacedRoadInstance>();
        private readonly Dictionary<int, PlacedDecorInstance> _decorations = new Dictionary<int, PlacedDecorInstance>();

        // Active tool state
        private BuildToolMode _mode = BuildToolMode.None;
        private BuildingDefinitionSO _activeBuildingDef;
        private int _activePlaceLevel = 1;
        private int _activePlaceVariant = 0;
        private RoadStyleDefinitionSO _activeRoadStyle;
        private DecorDefinitionSO _activeDecorDef;
        private GroundMaterialEntry _activeGroundMaterial;
        private int _groundBrushSize = 1;
        private int _previewRotationSteps;
        private Vector2Int? _lastBuildingPreviewCell;
        private int _urbanPlanDepth;
        private bool _urbanPlanNavMeshDirty;
        private PlacedBuildingInstance _selectedBuilding;
        private PlacedBuildingInstance _relocatingBuilding;

        // Input tracking (keeps clicks distinct from camera drags)
        private const float ClickTravelThresholdSquared = 6f * 6f;
        private Vector2? _selectionDownPos;
        private bool _isPaintingRoads;
        private Vector2Int _lastPaintedRoadCell = new Vector2Int(int.MinValue, int.MinValue);
        private bool _isPaintingGround;
        private Vector2Int _lastPaintedGroundCell = new Vector2Int(int.MinValue, int.MinValue);
        private Vector2? _rightDownPos;
        private bool _gridVisibilitySynced;

        public Func<Vector2, bool> PointerOverUIChecker { get; set; }
        public bool InputEnabled { get; set; } = true;
        public bool AllowEscapeHandling { get; set; } = true;
        public bool AutoOrientBuildingToRoad { get; set; } = true;

        /// <summary>When true (and an IEconomyService is registered and not in free-build mode), build/upgrade/demolish go through M6 economy costs.</summary>
        public bool EnforceEconomyCosts { get; set; } = false;

        private bool _isRestoringState;

        // Deliverable 4/5: juice VFX + full build undo/redo history + 12-combo Building Synergy
        private TownBuildJuiceVfx _juiceVfx;
        private TownBuildUndoManager _undoManager;
        private BuildingSynergyController _synergyController;
        private bool _isReplayingHistory;

        internal bool IsReplayingHistory
        {
            get => _isReplayingHistory;
            set => _isReplayingHistory = value;
        }

        private bool ShouldEnforceEconomy(out IEconomyService econ)
        {
            econ = TownEconomyServiceRegistry.Current;
            return EnforceEconomyCosts && !_isRestoringState && !_isReplayingHistory &&
                   TownEconomyServiceRegistry.IsAlive(econ) && !econ.FreeBuildMode;
        }

        public GridBuildingCatalogSO Catalog => catalog;
        public TownGridData Grid => _grid;
        public TownNavMeshManager NavMeshManager => navMeshManager;
        public PlacementPreviewController PreviewController => previewController;
        public TownGroundPaintController GroundPaintController => groundPaintController;
        public MeadowFoliageScatter MeadowFoliage => meadowFoliage;
        public BuildToolMode CurrentMode => _mode;
        public int PreviewRotationSteps => _previewRotationSteps;
        public PlacedBuildingInstance SelectedBuilding => _selectedBuilding;
        public PlacedBuildingInstance RelocatingBuilding => _relocatingBuilding;
        public BuildingDefinitionSO ActiveBuildingDef => _activeBuildingDef;
        public RoadStyleDefinitionSO ActiveRoadStyle => _activeRoadStyle;
        public DecorDefinitionSO ActiveDecorDef => _activeDecorDef;
        public GroundMaterialEntry ActiveGroundMaterial => _activeGroundMaterial;
        public int GroundBrushSize { get => _groundBrushSize; set => _groundBrushSize = Mathf.Clamp(value, 1, 3); }
        public int ActivePlaceLevel { get => _activePlaceLevel; set => _activePlaceLevel = Mathf.Clamp(value, 1, 4); }
        public int ActivePlaceVariant { get => _activePlaceVariant; set => _activePlaceVariant = Mathf.Clamp(value, 0, 3); }

        public int BuildingCount => _buildings.Count;
        public int RoadCount => _roads.Count;
        public int RoadRevision { get; private set; }
        public int DecorCount => _decorations.Count;

        public TownBuildUndoManager UndoManager => _undoManager;
        public TownBuildJuiceVfx JuiceVfx => _juiceVfx;
        public BuildingSynergyController SynergyController => _synergyController;
        public bool CanUndo => _undoManager != null && _undoManager.CanUndo;
        public bool CanRedo => _undoManager != null && _undoManager.CanRedo;

        public bool TryUndo(out string label)
        {
            label = null;
            return _undoManager != null && _undoManager.TryUndo(out label);
        }

        public bool TryRedo(out string label)
        {
            label = null;
            return _undoManager != null && _undoManager.TryRedo(out label);
        }

        public string SaveKey => TownSaveServiceRegistry.GridKey;

        private static readonly Vector2Int[] CardinalOffsets =
        {
            new Vector2Int(0, 1),  // North (+Z)
            new Vector2Int(1, 0),  // East (+X)
            new Vector2Int(0, -1), // South (-Z)
            new Vector2Int(-1, 0)  // West (-X)
        };

        private static readonly RoadNeighborMask[] CardinalBits =
        {
            RoadNeighborMask.North,
            RoadNeighborMask.East,
            RoadNeighborMask.South,
            RoadNeighborMask.West
        };

        private void Awake()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (isActiveAndEnabled && !ReferenceEquals(TownSaveServiceRegistry.GetSaveable(SaveKey), this))
            {
                TownSaveServiceRegistry.Register(this);
                EventBus.Subscribe<GameWillRestoreEvent>(OnGameWillRestore);
                EventBus.Subscribe<WonderVisualSyncRequestEvent>(OnWonderVisualSyncRequested);
            }
            bool createdGrid = _grid == null;
            if (createdGrid)
            {
                if (Application.isPlaying) EnsureFestivalCatalog();
                var cfg = catalog != null ? catalog.config : null;
                int pw = cfg != null ? cfg.primaryGridWidth : GridConstants.DefaultPrimaryWidth;
                int ph = cfg != null ? cfg.primaryGridHeight : GridConstants.DefaultPrimaryHeight;
                Vector3 org = cfg != null ? cfg.gridOrigin : new Vector3(-28f, 0f, -28f);
                _grid = new TownGridData(pw, ph, org);
                if (UsesZones) ApplyZoneRect(UnlockedTier);
                RehydrateFromHierarchy();
            }

            if (raycastCamera == null) raycastCamera = UnityEngine.Camera.main;
            EnsureContainers();

            if (navMeshManager == null)
            {
                navMeshManager = GetComponentInChildren<TownNavMeshManager>();
                if (navMeshManager == null) navMeshManager = gameObject.AddComponent<TownNavMeshManager>();
            }
            navMeshManager.Initialize(navMeshManager.Surface, catalog != null ? catalog.config : null);

            if (previewController == null)
            {
                previewController = GetComponentInChildren<PlacementPreviewController>();
                if (previewController == null) previewController = gameObject.AddComponent<PlacementPreviewController>();
            }
            previewController.Initialize(catalog != null ? catalog.config : null);

            if (groundPaintController == null)
            {
                groundPaintController = GetComponentInChildren<TownGroundPaintController>();
                if (groundPaintController == null) groundPaintController = gameObject.AddComponent<TownGroundPaintController>();
            }
            if (catalog != null) catalog.EnsureDefaultGroundMaterials();
            groundPaintController.Initialize(null, catalog != null ? catalog.config : null);

            if (meadowFoliage == null)
            {
                meadowFoliage = GetComponentInChildren<MeadowFoliageScatter>();
                if (meadowFoliage == null) meadowFoliage = gameObject.AddComponent<MeadowFoliageScatter>();
            }
            meadowFoliage.Initialize(this);

            if (_undoManager == null) _undoManager = new TownBuildUndoManager(this);
            if (_juiceVfx == null)
            {
                _juiceVfx = GetComponent<TownBuildJuiceVfx>();
                if (_juiceVfx == null) _juiceVfx = gameObject.AddComponent<TownBuildJuiceVfx>();
                _juiceVfx.CellCenterResolver = cell =>
                    _grid != null ? _grid.GetPrimaryFootprintWorldCenter(cell, Vector2Int.one) : Vector3.zero;
            }
            if (_synergyController == null)
            {
                _synergyController = GetComponent<BuildingSynergyController>();
                if (_synergyController == null) _synergyController = gameObject.AddComponent<BuildingSynergyController>();
                _synergyController.Initialize(this);
            }

            // Initial build-grid state follows the active tool (None = default view = hidden).
            if (!_gridVisibilitySynced)
            {
                _gridVisibilitySynced = true;
                SyncBuildGridVisibility();
            }
            if (createdGrid && UsesZones)
            {
                SyncZoneBoundaries();
                navMeshManager.RequestIncrementalUpdate();
                if (isActiveAndEnabled) PublishZoneBounds();
            }
        }

        private void RehydrateFromHierarchy()
        {
            _buildings.Clear();
            _roads.Clear();
            RoadRevision++;
            _decorations.Clear();
            _grid.ClearAll();
            int maxId = 0;

            var cfg = catalog != null ? catalog.config : null;

            foreach (var b in GetComponentsInChildren<PlacedBuildingInstance>(true))
            {
                if (b == null || b.Definition == null) continue;
                int id = b.InstanceId > 0 ? b.InstanceId : ++maxId;
                if (id > maxId) maxId = id;
                b.RehydrateRuntime(id, cfg, OnBuildingConstructionFinished);
                b.RefreshLibraryModel(catalog);
                _buildings[id] = b;
                _grid.OccupyPrimary(b.PrimaryOrigin, b.RotatedPrimarySize, GridOccupantKind.Building, id);
            }

            foreach (var r in GetComponentsInChildren<PlacedRoadInstance>(true))
            {
                if (r == null || r.Style == null) continue;
                int id = r.InstanceId > 0 ? r.InstanceId : ++maxId;
                if (id > maxId) maxId = id;
                r.RehydrateRuntime(id);
                _roads[r.PrimaryCell] = r;
                _grid.OccupyPrimary(r.PrimaryCell, Vector2Int.one, GridOccupantKind.Road, id);
            }

            foreach (var d in GetComponentsInChildren<PlacedDecorInstance>(true))
            {
                if (d == null || d.Definition == null) continue;
                int id = d.InstanceId > 0 ? d.InstanceId : ++maxId;
                if (id > maxId) maxId = id;
                d.RehydrateRuntime(id);
                _decorations[id] = d;
                _grid.OccupySubRect(d.SubOrigin, d.RotatedSubSize, GridOccupantKind.Decor, id, asRoadOverlay: d.Definition.allowOverRoad);
            }

            _nextInstanceId = Mathf.Max(_nextInstanceId, maxId + 1);
        }

        private void EnsureContainers()
        {
            if (buildingsContainer == null)
            {
                var go = new GameObject("Placed_Buildings");
                go.transform.SetParent(transform, false);
                buildingsContainer = go.transform;
            }
            if (roadsContainer == null)
            {
                var go = new GameObject("Placed_Roads");
                go.transform.SetParent(transform, false);
                roadsContainer = go.transform;
            }
            if (decorationsContainer == null)
            {
                var go = new GameObject("Placed_Decorations");
                go.transform.SetParent(transform, false);
                decorationsContainer = go.transform;
            }
        }

        public void EnsureFestivalCatalog()
        {
            if (catalog == null || catalog.FindBuilding(FestivalCatalog.Wheel) == null ||
                catalog.FindBuilding(FestivalCatalog.All[0].Id) != null) return;
            catalog = Instantiate(catalog);
            FestivalModels.Expand(catalog, transform);
            foreach(var placed in _buildings.Values)
                if(placed) placed.RefreshLibraryModel(catalog);
        }

        public void SetCatalog(GridBuildingCatalogSO newCatalog)
        {
            bool hadZones = UsesZones;
            TownZoneServiceRegistry.Unregister(this);
            catalog = newCatalog;
            UnlockedZoneTier = 1;
            _grid = null;
            EnsureInitialized();
            if (hadZones && !UsesZones)
            {
                SyncZoneBoundaries();
                navMeshManager.RequestIncrementalUpdate();
            }
        }

        // -------------------------------------------------------------------
        // Mode Switching API
        // -------------------------------------------------------------------
        public void EnterPlaceBuildingMode(string buildingId, int level = 1, int variant = 0)
        {
            EnsureInitialized();
            var def = catalog != null ? catalog.FindBuilding(buildingId) : null;
            if (def == null) return;

            CancelActiveRelocation();
            SelectBuilding(null);
            _mode = BuildToolMode.PlaceBuilding;
            _activeBuildingDef = def;
            _lastBuildingPreviewCell = null;
            _activePlaceLevel = Mathf.Clamp(level, 1, 4);
            _activePlaceVariant = Mathf.Clamp(variant, 0, 3);
            PublishModeChanged();
        }

        public void EnterPlaceRoadMode(string styleId)
        {
            EnsureInitialized();
            var style = catalog != null ? catalog.FindRoadStyle(styleId) : null;
            if (style == null) return;

            CancelActiveRelocation();
            SelectBuilding(null);
            _mode = BuildToolMode.PlaceRoad;
            _activeRoadStyle = style;
            PublishModeChanged();
        }

        public void EnterEraseRoadMode()
        {
            EnsureInitialized();
            CancelActiveRelocation();
            SelectBuilding(null);
            _mode = BuildToolMode.EraseRoad;
            PublishModeChanged();
        }

        public void EnterPlaceDecorMode(string decorId)
        {
            EnsureInitialized();
            var def = catalog != null ? catalog.FindDecoration(decorId) : null;
            if (def == null) return;

            CancelActiveRelocation();
            SelectBuilding(null);
            _mode = BuildToolMode.PlaceDecor;
            _activeDecorDef = def;
            PublishModeChanged();
        }

        public void EnterRelocateMode(PlacedBuildingInstance building)
        {
            EnsureInitialized();
            if (building == null) return;
            CancelActiveRelocation();
            SelectBuilding(building);
            _relocatingBuilding = building;
            _relocatingBuilding.SetHiddenForRelocation(true);
            _previewRotationSteps = building.RotationSteps;
            _mode = BuildToolMode.Relocate;
            PublishModeChanged();
        }

        public bool DecorOnly { get; private set; }

        public void EnterDemolishMode(bool decorOnly = false)
        {
            DecorOnly = decorOnly;
            EnsureInitialized();
            CancelActiveRelocation();
            SelectBuilding(null);
            _mode = BuildToolMode.Demolish;
            PublishModeChanged();
        }

        public void EnterPaintGroundMode(string groundId)
        {
            EnsureInitialized();
            var entry = catalog != null ? catalog.FindGroundMaterial(groundId) : null;
            if (entry == null) return;

            CancelActiveRelocation();
            SelectBuilding(null);
            _mode = BuildToolMode.PaintGround;
            _activeGroundMaterial = entry;
            PublishModeChanged();
        }

        public void SetGroundBrushSize(int size)
        {
            _groundBrushSize = Mathf.Clamp(size, 1, 3);
        }

        public void ExitBuildMode()
        {
            CancelActiveRelocation();
            _mode = BuildToolMode.None;
            _isPaintingRoads = false;
            _lastPaintedRoadCell = new Vector2Int(int.MinValue, int.MinValue);
            _isPaintingGround = false;
            _lastPaintedGroundCell = new Vector2Int(int.MinValue, int.MinValue);
            if (previewController != null) previewController.Hide();
            if (_synergyController != null) _synergyController.ClearPreviewArcs();
            PublishModeChanged();
        }

        public void SelectBuilding(PlacedBuildingInstance building)
        {
            if (_selectedBuilding == building) return;
            if (_selectedBuilding != null) _selectedBuilding.SetSelected(false);
            _selectedBuilding = building;
            if (_selectedBuilding != null) _selectedBuilding.SetSelected(true);
            EventBus.Publish(new BuildingSelectedEvent(building != null ? building.gameObject : null, building));
        }

        public void RotatePreview90()
        {
            if (_mode == BuildToolMode.None && _selectedBuilding != null)
            {
                int nextRot = GridMath.NormalizeRotationSteps(_selectedBuilding.RotationSteps + 1);
                Vector2Int rotatedSize = GridMath.GetRotatedSize(_selectedBuilding.Definition.primaryFootprint, nextRot);
                if (_grid.CanPlaceBuilding(_selectedBuilding.PrimaryOrigin, rotatedSize, _selectedBuilding.InstanceId, out _))
                {
                    TryRelocateBuilding(_selectedBuilding, _selectedBuilding.PrimaryOrigin, nextRot, out _);
                }
                return;
            }
            _previewRotationSteps = GridMath.NormalizeRotationSteps(_previewRotationSteps + 1);
            if (_mode == BuildToolMode.PlaceBuilding && _activeBuildingDef != null && _grid != null &&
                TryGetMouseGroundPoint(out var groundPoint))
            {
                var rotSize = GridMath.GetRotatedSize(_activeBuildingDef.primaryFootprint, _previewRotationSteps);
                _lastBuildingPreviewCell = _grid.WorldToPrimaryOriginForCenter(groundPoint, rotSize);
            }
        }

        private void CancelActiveRelocation()
        {
            if (_relocatingBuilding != null)
            {
                _relocatingBuilding.SetHiddenForRelocation(false);
                _relocatingBuilding = null;
            }
        }

        private void PublishModeChanged()
        {
            SyncBuildGridVisibility();
            EventBus.Publish(new BuildModeChangedEvent(_mode != BuildToolMode.None, _mode.ToString()));
        }

        private static bool IsEditingMode(BuildToolMode mode)
        {
            switch (mode)
            {
                case BuildToolMode.PlaceBuilding:
                case BuildToolMode.PlaceRoad:
                case BuildToolMode.EraseRoad:
                case BuildToolMode.PlaceDecor:
                case BuildToolMode.PaintGround:
                case BuildToolMode.Relocate:
                case BuildToolMode.Demolish:
                case BuildToolMode.Template:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// The radial build grid only appears while an editing tool is active.
        /// Explicit external calls to SetBuildGridVisible() are never overridden here.
        /// </summary>
        private void SyncBuildGridVisibility()
        {
            if (groundPaintController == null) return;
            groundPaintController.SetGridVisible(IsEditingMode(_mode));
        }

        public int RunAutoConnectFrontDoorRoads() => TownUrbanPlanner.AutoConnectFrontDoorRoads(this);

        public int RunAutoEquidistantStreetlamps(int subCellInterval = 6) =>
            TownUrbanPlanner.AutoPlaceEquidistantStreetlamps(this, subCellInterval);

        public int RunAutoBeautifyDistricts() => TownUrbanPlanner.AutoBeautifyDistricts(this);

        public UrbanPlanAuditReport AuditUrbanPlan() => TownUrbanPlanner.Audit(this);

        internal T ApplyUrbanPlan<T>(Func<T> apply)
        {
            _urbanPlanDepth++;
            try
            {
                return apply();
            }
            finally
            {
                if (--_urbanPlanDepth == 0 && _urbanPlanNavMeshDirty)
                {
                    _urbanPlanNavMeshDirty = false;
                    navMeshManager?.RequestIncrementalUpdate();
                }
            }
        }

        private void RequestPlacementNavMeshUpdate()
        {
            if (_urbanPlanDepth > 0) _urbanPlanNavMeshDirty = true;
            else navMeshManager?.RequestIncrementalUpdate();
        }

        // -------------------------------------------------------------------
        // Core Building / Road / Decor Operations (Public + Testable)
        // -------------------------------------------------------------------
        public bool TryPlaceBuilding(
            string buildingId,
            int level,
            int variantIndex,
            Vector2Int primaryOrigin,
            int rotationSteps,
            bool startUnderConstruction,
            out PlacedBuildingInstance placed,
            out PlacementFailReason failReason)
        {
            return TryPlaceBuildingInternal(buildingId, level, variantIndex, primaryOrigin, rotationSteps, startUnderConstruction, out placed, out failReason);
        }

        private bool TryPlaceBuildingInternal(
            string buildingId,
            int level,
            int variantIndex,
            Vector2Int primaryOrigin,
            int rotationSteps,
            bool startUnderConstruction,
            out PlacedBuildingInstance placed,
            out PlacementFailReason failReason,
            BuildingSaveItem saved = null)
        {
            EnsureInitialized();
            placed = null;
            if (!_isRestoringState && !_isReplayingHistory && MarketCatalog.Locked(buildingId))
            {
                failReason = PlacementFailReason.ZoneLocked;
                return false;
            }
            var def = catalog != null ? catalog.FindBuilding(buildingId) : null;
            if (def == null)
            {
                failReason = PlacementFailReason.MissingCatalog;
                return false;
            }

            int normRot = GridMath.NormalizeRotationSteps(rotationSteps);
            Vector2Int rotSize = GridMath.GetRotatedSize(def.primaryFootprint, normRot);
            if (!_grid.CanPlaceBuilding(primaryOrigin, rotSize, 0, out failReason))
            {
                ReportLockedZone(failReason, primaryOrigin, rotSize);
                return false;
            }

            Vector3 costCenter = _grid.GetPrimaryFootprintWorldCenter(primaryOrigin, rotSize);
            bool economyCharged = ShouldEnforceEconomy(out var spendEcon);
            if (economyCharged &&
                !spendEcon.TrySpendForBuild(def.buildingId, Mathf.Clamp(level, 1, 4), out string spendFailMsg))
            {
                failReason = PlacementFailReason.InsufficientResources;
                EventBus.Publish(new EconomyActionFeedbackEvent(spendFailMsg, true, costCenter, true));
                return false;
            }

            int id = saved != null && saved.instanceId > 0 && !_buildings.ContainsKey(saved.instanceId)
                ? saved.instanceId
                : _nextInstanceId++;
            Vector3 worldCenter = costCenter;
            var go = new GameObject($"Building_{def.buildingId}_{id}");
            go.transform.SetParent(buildingsContainer, false);

            placed = go.AddComponent<PlacedBuildingInstance>();
            placed.Initialize(
                id, def, primaryOrigin, normRot, level, variantIndex,
                worldCenter, startUnderConstruction, catalog != null ? catalog.config : null,
                OnBuildingConstructionFinished);
            if (saved != null && startUnderConstruction)
                placed.RestoreConstructionProgress(saved.constructionDuration, saved.constructionProgress);

            _buildings[id] = placed;
            _grid.OccupyPrimary(primaryOrigin, rotSize, GridOccupantKind.Building, id);
            RequestPlacementNavMeshUpdate();

            EventBus.Publish(new BuildingPlacedEvent(go, def.buildingId, placed.CurrentLevel, placed.CurrentVariant, primaryOrigin, normRot));
            if (!_isRestoringState && _urbanPlanDepth == 0 && !_isReplayingHistory && _undoManager != null)
            {
                _undoManager.RecordPlaceBuilding(def.buildingId, id, level, variantIndex, primaryOrigin, normRot,
                    startUnderConstruction, economyCharged, def.displayName);
            }
            return true;
        }

        public bool TryUpgradeBuilding(PlacedBuildingInstance building, int targetLevel, bool withConstructionFence)
        {
            if (building == null) return false;
            int oldLv = building.CurrentLevel;
            int clampedTarget = Mathf.Clamp(targetLevel, 1, 4);
            if (clampedTarget > oldLv && ShouldEnforceEconomy(out var upEcon) &&
                !upEcon.TrySpendForUpgrade(building.Definition.buildingId, oldLv, clampedTarget, out string upFailMsg))
            {
                EventBus.Publish(new EconomyActionFeedbackEvent(upFailMsg, true, building.WorldCenter, true));
                return false;
            }
            if (!building.SetLevelAndVariant(clampedTarget, building.CurrentVariant, withConstructionFence, catalog != null ? catalog.config : null))
            {
                return false;
            }
            EventBus.Publish(new BuildingUpgradedEvent(building.gameObject, building.Definition.buildingId, oldLv, clampedTarget, building.CurrentVariant));
            return true;
        }

        public bool TrySetBuildingVariant(PlacedBuildingInstance building, int variantIndex)
        {
            if (building == null) return false;
            int oldVar = building.CurrentVariant;
            int clampedVar = Mathf.Clamp(variantIndex, 0, 3);
            if (!building.TrySetVariant(clampedVar))
            {
                return false;
            }
            EventBus.Publish(new BuildingVariantChangedEvent(building.gameObject, building.Definition.buildingId, building.CurrentLevel, oldVar, clampedVar));
            return true;
        }

        public bool TryRelocateBuilding(PlacedBuildingInstance building, Vector2Int newPrimaryOrigin, int newRotationSteps, out PlacementFailReason failReason)
        {
            EnsureInitialized();
            if (building == null || building.Definition == null)
            {
                failReason = PlacementFailReason.MissingCatalog;
                return false;
            }

            int normRot = GridMath.NormalizeRotationSteps(newRotationSteps);
            Vector2Int rotSize = GridMath.GetRotatedSize(building.Definition.primaryFootprint, normRot);
            if (!_grid.CanPlaceBuilding(newPrimaryOrigin, rotSize, building.InstanceId, out failReason))
            {
                ReportLockedZone(failReason, newPrimaryOrigin, rotSize);
                return false;
            }

            Vector2Int oldOrigin = building.PrimaryOrigin;
            _grid.ClearInstance(building.InstanceId);
            _grid.OccupyPrimary(newPrimaryOrigin, rotSize, GridOccupantKind.Building, building.InstanceId);

            Vector3 newCenter = _grid.GetPrimaryFootprintWorldCenter(newPrimaryOrigin, rotSize);
            building.SetHiddenForRelocation(false);
            building.UpdatePlacement(newPrimaryOrigin, normRot, newCenter);
            navMeshManager.RequestIncrementalUpdate();

            EventBus.Publish(new BuildingRelocatedEvent(building.gameObject, building.Definition.buildingId, oldOrigin, newPrimaryOrigin, normRot));
            return true;
        }

        public bool TryDemolishBuilding(PlacedBuildingInstance building)
        {
            if (building == null) return false;
            EnsureInitialized();
            if (_selectedBuilding == building) SelectBuilding(null);
            if (_relocatingBuilding == building) _relocatingBuilding = null;

            string bId = building.Definition != null ? building.Definition.buildingId : building.name;
            Vector2Int cell = building.PrimaryOrigin;
            int id = building.InstanceId;

            if (ShouldEnforceEconomy(out var refundEcon))
            {
                refundEcon.GrantDemolishRefund(bId, building.CurrentLevel);
            }

            _grid.ClearInstance(id);
            _buildings.Remove(id);
            TownBuildingRegistry.Unregister(building);

            if (Application.isPlaying) Destroy(building.gameObject);
            else DestroyImmediate(building.gameObject);

            navMeshManager.RequestIncrementalUpdate();
            EventBus.Publish(new BuildingDemolishedEvent(null, bId, cell));
            return true;
        }

        public bool TryPaintRoad(Vector2Int primaryCell, string styleId, out PlacementFailReason failReason)
        {
            EnsureInitialized();
            var style = catalog != null ? catalog.FindRoadStyle(styleId) : null;
            if (style == null)
            {
                failReason = PlacementFailReason.MissingCatalog;
                return false;
            }

            if (!_grid.CanPlaceRoad(primaryCell, out failReason))
            {
                ReportLockedZone(failReason, primaryCell, Vector2Int.one);
                return false;
            }

            string previousRoadStyleId = null;
            if (_roads.TryGetValue(primaryCell, out var prevRoadInstance) &&
                prevRoadInstance != null && prevRoadInstance.Style != null)
            {
                previousRoadStyleId = prevRoadInstance.Style.styleId;
            }

            if (_roads.TryGetValue(primaryCell, out var existing))
            {
                if (existing.Style == style)
                {
                    failReason = PlacementFailReason.NoChange;
                    return false;
                }
                existing.Initialize(existing.InstanceId, primaryCell, existing.transform.position, style);
            }
            else
            {
                int id = _nextInstanceId++;
                Vector3 center = _grid.GetPrimaryFootprintWorldCenter(primaryCell, Vector2Int.one);
                var go = new GameObject($"Road_{primaryCell.x}_{primaryCell.y}");
                go.transform.SetParent(roadsContainer, false);
                var road = go.AddComponent<PlacedRoadInstance>();
                road.Initialize(id, primaryCell, center, style);
                _roads[primaryCell] = road;
                RoadRevision++;
                _grid.OccupyPrimary(primaryCell, Vector2Int.one, GridOccupantKind.Road, id);
            }

            RefreshRoadAndNeighbors(primaryCell);
            RequestPlacementNavMeshUpdate();
            EventBus.Publish(new RoadNetworkChangedEvent(primaryCell, style.styleId, true));
            if (!_isRestoringState && _urbanPlanDepth == 0 && !_isReplayingHistory && _undoManager != null)
            {
                _undoManager.RecordPaintRoad(primaryCell, previousRoadStyleId, style.styleId);
            }
            failReason = PlacementFailReason.None;
            return true;
        }

        public bool TryEraseRoad(Vector2Int primaryCell)
        {
            EnsureInitialized();
            if (!_roads.TryGetValue(primaryCell, out var existing)) return false;

            string styleId = existing.Style != null ? existing.Style.styleId : "";
            _grid.ClearInstance(existing.InstanceId);
            _roads.Remove(primaryCell);
            RoadRevision++;

            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);

            RefreshRoadNeighborsOnly(primaryCell);
            navMeshManager.RequestIncrementalUpdate();
            EventBus.Publish(new RoadNetworkChangedEvent(primaryCell, styleId, false));
            if (!_isRestoringState && _urbanPlanDepth == 0 && !_isReplayingHistory && _undoManager != null)
            {
                _undoManager.RecordEraseRoad(primaryCell, styleId);
            }
            return true;
        }

        public bool TryPlaceDecor(
            string decorId,
            Vector2Int subOrigin,
            int rotationSteps,
            out PlacedDecorInstance placed,
            out PlacementFailReason failReason)
        {
            EnsureInitialized();
            placed = null;
            var def = catalog != null ? catalog.FindDecoration(decorId) : null;
            if (!_isRestoringState && !_isReplayingHistory && MarketCatalog.Locked(decorId))
            {
                failReason = PlacementFailReason.ZoneLocked;
                return false;
            }
            if (def == null)
            {
                failReason = PlacementFailReason.MissingCatalog;
                return false;
            }

            int normRot = GridMath.NormalizeRotationSteps(rotationSteps);
            Vector2Int rotSubSize = GridMath.GetRotatedSize(def.subFootprint, normRot);
            if (!_grid.CanPlaceDecor(subOrigin, rotSubSize, def.allowOverRoad, 0, out failReason))
            {
                ReportLockedZone(failReason, subOrigin, rotSubSize, subCells: true);
                return false;
            }

            int id = _nextInstanceId++;
            Vector3 worldCenter = _grid.GetSubFootprintWorldCenter(subOrigin, rotSubSize);
            var go = new GameObject($"Decor_{def.decorId}_{id}");
            go.transform.SetParent(decorationsContainer, false);

            placed = go.AddComponent<PlacedDecorInstance>();
            placed.Initialize(id, def, subOrigin, normRot, worldCenter);

            _decorations[id] = placed;
            _grid.OccupySubRect(subOrigin, rotSubSize, GridOccupantKind.Decor, id, asRoadOverlay: def.allowOverRoad);

            if (placed.BlocksNavigation || _urbanPlanDepth > 0)
            {
                RequestPlacementNavMeshUpdate();
            }

            EventBus.Publish(new DecorChangedEvent(go, def.decorId, subOrigin, true));
            if (!_isRestoringState && _urbanPlanDepth == 0 && !_isReplayingHistory && _undoManager != null)
            {
                _undoManager.RecordPlaceDecor(def.decorId, subOrigin, normRot, def.displayName);
            }
            return true;
        }

        public bool TryRemoveDecor(PlacedDecorInstance decor)
        {
            if (decor == null) return false;
            EnsureInitialized();
            if (!_decorations.TryGetValue(decor.InstanceId, out var registered) || registered != decor) return false;
            string dId = decor.Definition != null ? decor.Definition.decorId : decor.name;
            Vector2Int cell = decor.SubOrigin;
            bool blockedNav = decor.BlocksNavigation;

            _grid.ClearInstance(decor.InstanceId);
            _decorations.Remove(decor.InstanceId);

            DestroyGridObject(decor.gameObject);
            if (blockedNav) RequestPlacementNavMeshUpdate();
            EventBus.Publish(new DecorChangedEvent(null, dId, cell, false));
            return true;
        }

        public void ClearAll(bool rebuildNavMesh = true)
        {
            EnsureInitialized();
            _undoManager?.Clear();
            CancelActiveRelocation();
            SelectBuilding(null);

            foreach (var kv in _buildings)
            {
                if (kv.Value != null)
                {
                    TownBuildingRegistry.Unregister(kv.Value);
                    DestroyGridObject(kv.Value.gameObject);
                }
            }
            foreach (var kv in _roads)
            {
                if (kv.Value != null)
                {
                    DestroyGridObject(kv.Value.gameObject);
                }
            }
            foreach (var kv in _decorations)
            {
                if (kv.Value != null)
                {
                    DestroyGridObject(kv.Value.gameObject);
                }
            }

            _buildings.Clear();
            _roads.Clear();
            RoadRevision++;
            _decorations.Clear();
            _grid.ClearAll();

            if (meadowFoliage != null) meadowFoliage.MarkDirty();
            if (rebuildNavMesh) navMeshManager.RequestIncrementalUpdate();
        }

        private static void DestroyGridObject(GameObject instance)
        {
            // Exclude the old geometry when restoring and rebuilding the NavMesh in this frame.
            instance.SetActive(false);
            if (Application.isPlaying) Destroy(instance);
            else DestroyImmediate(instance);
        }

        public bool TryPaintGroundBrush(Vector2Int centerPrimaryCell, string groundId, int brushSize = 1)
        {
            return TryPaintGroundBrush(centerPrimaryCell, groundId, brushSize, out _);
        }

        public bool TryPaintGroundBrush(Vector2Int centerPrimaryCell, string groundId, int brushSize, out PlacementFailReason failReason)
        {
            EnsureInitialized();
            var entry = catalog != null ? catalog.FindGroundMaterial(groundId) : null;
            failReason = PlacementFailReason.MissingCatalog;
            if (entry == null) return false;

            int size = Mathf.Clamp(brushSize, 1, 3);
            Vector2Int origin = centerPrimaryCell - Vector2Int.one * (size / 2);
            failReason = UsesZones ? GetGroundBrushBoundsFailure(centerPrimaryCell, origin, size) : PlacementFailReason.None;
            if (failReason != PlacementFailReason.None)
            {
                ReportLockedZone(failReason, origin, new Vector2Int(size, size));
                return false;
            }

            int changed = 0;
            bool canRecordHistory = !_isRestoringState && _urbanPlanDepth == 0 && !_isReplayingHistory &&
                                    _undoManager != null && groundPaintController != null;
            var pendingDeltas = canRecordHistory ? new List<TownBuildUndoManager.GroundCellDelta>(9) : null;
            byte newMat = (byte)Mathf.Clamp(entry.shaderIndex, 0, 255);
            if (canRecordHistory)
            {
                // Capture (cell, oldMat, newMat) BEFORE the brush mutates anything.
                int half = size / 2;
                for (int dz = 0; dz < size; dz++)
                {
                    for (int dx = 0; dx < size; dx++)
                    {
                        var cell = new Vector2Int(centerPrimaryCell.x - half + dx, centerPrimaryCell.y - half + dz);
                        if (!groundPaintController.IsInBounds(cell)) continue;
                        byte oldMat = groundPaintController.GetCellMaterial(cell);
                        if (oldMat != newMat) pendingDeltas.Add(new TownBuildUndoManager.GroundCellDelta(cell, oldMat, newMat));
                    }
                }
            }

            changed = groundPaintController.PaintBrush(centerPrimaryCell, size, newMat);
            if (changed > 0)
            {
                if (canRecordHistory && pendingDeltas.Count > 0)
                {
                    // Keep only the cells the brush actually changed (respects locked-zone skips).
                    pendingDeltas.RemoveAll(d => groundPaintController.GetCellMaterial(d.cell) != d.newMat);
                    if (pendingDeltas.Count > 0) _undoManager.RecordPaintGround(pendingDeltas, entry.groundId);
                }
                EventBus.Publish(new GroundMaterialChangedEvent(centerPrimaryCell, entry.groundId, size, filledAll: false));
                return true;
            }
            failReason = PlacementFailReason.NoChange;
            return false;
        }

        private PlacementFailReason GetGroundBrushBoundsFailure(Vector2Int cell, Vector2Int origin, int size)
        {
            if (UsesZones) return _grid.GetPrimaryBoundsFailure(origin, new Vector2Int(size, size));
            return groundPaintController.IsInBounds(cell) ? PlacementFailReason.None : PlacementFailReason.OutOfBounds;
        }

        public bool TryFillGroundRect(Vector2Int origin, Vector2Int size, string groundId)
        {
            EnsureInitialized();
            if (groundPaintController == null || catalog == null) return false;
            var entry = catalog.FindGroundMaterial(groundId);
            if (entry == null) return false;

            if (UsesZones)
            {
                var reason = _grid.GetPrimaryBoundsFailure(origin, size);
                if (reason != PlacementFailReason.None)
                {
                    ReportLockedZone(reason, origin, size);
                    return false;
                }
            }
            groundPaintController.FillRect(origin, size, (byte)Mathf.Clamp(entry.shaderIndex, 0, 255));
            // FillRect does not publish an event: refresh the instanced foliage directly.
            if (meadowFoliage != null) meadowFoliage.MarkDirty();
            return true;
        }

        public bool TryFillAllGround(string groundId)
        {
            EnsureInitialized();
            if (groundPaintController == null || catalog == null) return false;
            var entry = catalog.FindGroundMaterial(groundId);
            if (entry == null) return false;

            groundPaintController.FillAll((byte)Mathf.Clamp(entry.shaderIndex, 0, 255));
            EventBus.Publish(new GroundMaterialChangedEvent(Vector2Int.zero, entry.groundId, _grid.PrimaryWidth, filledAll: true));
            return true;
        }

        public void ResetGroundToDefault()
        {
            EnsureInitialized();
            if (groundPaintController == null) return;
            groundPaintController.ResetToDefault();
            EventBus.Publish(new GroundMaterialChangedEvent(Vector2Int.zero, "PastelMeadow", _grid.PrimaryWidth, filledAll: true));
        }

        // -------------------------------------------------------------------
        // Undo / Redo replay helpers (executed exclusively by TownBuildUndoManager
        // while IsReplayingHistory suppresses new recording & double economy charges)
        // -------------------------------------------------------------------
        internal bool RemoveBuildingForUndo(Vector2Int primaryOrigin, string buildingId, int targetInstanceId, bool refundFullBuildCost, int level)
        {
            PlacedBuildingInstance target = null;
            if (targetInstanceId > 0 && _buildings.TryGetValue(targetInstanceId, out var byId) &&
                byId != null && byId.BuildingId == buildingId && byId.PrimaryOrigin == primaryOrigin)
            {
                target = byId;
            }
            else if (targetInstanceId <= 0)
            {
                foreach (var kv in _buildings)
                {
                    var candidate = kv.Value;
                    if (candidate != null && candidate.BuildingId == buildingId && candidate.PrimaryOrigin == primaryOrigin)
                    {
                        target = candidate;
                        break;
                    }
                }
            }
            if (target == null) return false;
            // Never destroy an upgraded building or advanced wonder while only refunding Lv1!
            if (target.CurrentLevel != Mathf.Clamp(level, 1, 4)) return false;

            if (_selectedBuilding == target) SelectBuilding(null);
            if (_relocatingBuilding == target) _relocatingBuilding = null;

            if (refundFullBuildCost)
            {
                var econ = TownEconomyServiceRegistry.Current;
                if (TownEconomyServiceRegistry.IsAlive(econ) && !econ.FreeBuildMode)
                {
                    econ.RefundFullBuildCost(buildingId, Mathf.Clamp(level, 1, 4));
                }
            }

            int id = target.InstanceId;
            _grid.ClearInstance(id);
            _buildings.Remove(id);
            TownBuildingRegistry.Unregister(target);

            if (Application.isPlaying) Destroy(target.gameObject);
            else DestroyImmediate(target.gameObject);

            navMeshManager.RequestIncrementalUpdate();
            EventBus.Publish(new BuildingDemolishedEvent(null, buildingId, primaryOrigin));
            return true;
        }

        internal bool ReplayPlaceBuilding(string buildingId, int level, int variant, Vector2Int primaryOrigin,
            int rotationSteps, bool startUnderConstruction, bool chargeEconomy, out int placedInstanceId)
        {
            placedInstanceId = 0;
            BuildingDefinitionSO def = catalog != null ? catalog.FindBuilding(buildingId) : null;
            if (def == null) return false;
            int normRot = GridMath.NormalizeRotationSteps(rotationSteps);
            Vector2Int rotSize = GridMath.GetRotatedSize(def.primaryFootprint, normRot);
            if (!_grid.CanPlaceBuilding(primaryOrigin, rotSize, 0, out var preFail))
            {
                EventBus.Publish(new EconomyActionFeedbackEvent("重做失败：" + preFail, true, Vector3.zero, false));
                return false;
            }

            bool didCharge = false;
            if (chargeEconomy)
            {
                var econ = TownEconomyServiceRegistry.Current;
                if (TownEconomyServiceRegistry.IsAlive(econ) && !econ.FreeBuildMode)
                {
                    if (!econ.TrySpendForBuild(buildingId, Mathf.Clamp(level, 1, 4), out string replayFailMsg))
                    {
                        EventBus.Publish(new EconomyActionFeedbackEvent(replayFailMsg, true, Vector3.zero, false));
                        return false;
                    }
                    didCharge = true;
                }
            }

            // IsReplayingHistory keeps ShouldEnforceEconomy() false so the cost is never charged twice.
            bool ok = TryPlaceBuildingInternal(buildingId, level, variant, primaryOrigin, rotationSteps,
                startUnderConstruction, out var placed, out var failReason);
            if (!ok)
            {
                if (didCharge)
                {
                    var econ = TownEconomyServiceRegistry.Current;
                    if (TownEconomyServiceRegistry.IsAlive(econ) && !econ.FreeBuildMode)
                        econ.RefundFullBuildCost(buildingId, Mathf.Clamp(level, 1, 4));
                }
                EventBus.Publish(new EconomyActionFeedbackEvent("重做失败：" + failReason, true, Vector3.zero, false));
                return false;
            }
            placedInstanceId = placed != null ? placed.InstanceId : 0;
            return true;
        }

        internal bool RemoveDecorForUndo(Vector2Int subOrigin, string decorId)
        {
            PlacedDecorInstance target = null;
            foreach (var kv in _decorations)
            {
                var candidate = kv.Value;
                if (candidate != null && candidate.Definition != null && candidate.Definition.decorId == decorId &&
                    candidate.SubOrigin == subOrigin)
                {
                    target = candidate;
                    break;
                }
            }
            return TryRemoveDecor(target);
        }

        internal void ApplyGroundCellsForHistory(IReadOnlyList<TownBuildUndoManager.GroundCellDelta> deltas, bool useNewValue)
        {
            if (deltas == null || groundPaintController == null) return;
            for (int i = 0; i < deltas.Count; i++)
            {
                var delta = deltas[i];
                groundPaintController.PaintCell(delta.cell, useNewValue ? delta.newMat : delta.oldMat);
            }
            groundPaintController.UploadTextureAndApply();
            meadowFoliage?.MarkDirty();
        }

        public void SetBuildGridVisible(bool visible)
        {
            EnsureInitialized();
            if (groundPaintController != null) groundPaintController.SetGridVisible(visible);
        }

        public PlacedRoadInstance GetRoadAt(Vector2Int primaryCell)
        {
            _roads.TryGetValue(primaryCell, out var road);
            return road;
        }

        public IEnumerable<PlacedBuildingInstance> GetAllBuildings() => _buildings.Values;
        public IEnumerable<PlacedRoadInstance> GetAllRoads() => _roads.Values;
        public IEnumerable<PlacedDecorInstance> GetAllDecorations() => _decorations.Values;

        private void RefreshRoadAndNeighbors(Vector2Int cell)
        {
            UpdateRoadTileVisual(cell);
            RefreshRoadNeighborsOnly(cell);
        }

        private void RefreshRoadNeighborsOnly(Vector2Int cell)
        {
            for (int i = 0; i < CardinalOffsets.Length; i++)
            {
                UpdateRoadTileVisual(cell + CardinalOffsets[i]);
            }
        }

        private void UpdateRoadTileVisual(Vector2Int cell)
        {
            if (!_roads.TryGetValue(cell, out var road) || road == null) return;
            RoadNeighborMask mask = ComputeNeighborMask(cell);
            var match = RoadAutoTiler.Resolve(mask, catalog != null ? catalog.config : null);
            road.ApplyTile(road.Style, match.Shape, match.YawDegrees);
        }

        public RoadNeighborMask ComputeNeighborMask(Vector2Int cell)
        {
            RoadNeighborMask mask = RoadNeighborMask.None;
            for (int i = 0; i < CardinalOffsets.Length; i++)
            {
                if (_roads.ContainsKey(cell + CardinalOffsets[i]))
                {
                    mask |= CardinalBits[i];
                }
            }
            return mask;
        }

        private void OnBuildingConstructionFinished(PlacedBuildingInstance b)
        {
            navMeshManager.RequestIncrementalUpdate();
            if (b != null)
            {
                EventBus.Publish(new BuildingConstructionCompletedEvent(
                    b.gameObject,
                    b.BuildingId,
                    b.CurrentLevel,
                    b.PrimaryOrigin));
            }
        }

        // -------------------------------------------------------------------
        // Interactive Update Loop
        // -------------------------------------------------------------------
        private void Update()
        {
            if (!Application.isPlaying || !InputEnabled)
            {
                _selectionDownPos = null;
                _rightDownPos = null;
                return;
            }
            EnsureInitialized();

            if (AllowEscapeHandling && Input.GetKeyDown(KeyCode.Escape))
            {
                _selectionDownPos = null;
                if (_mode != BuildToolMode.None) ExitBuildMode();
                else SelectBuilding(null);
                return;
            }

            bool overUi = IsPointerOverUi();
            if (Input.GetKeyDown(KeyCode.R) && !overUi)
            {
                RotatePreview90();
            }

            HandleShortRightClickCancel(overUi);

            if (_mode == BuildToolMode.None)
            {
                if (previewController != null) previewController.Hide();
                UpdateIdleSelectionClick(overUi);
                return;
            }
            _selectionDownPos = null;

            if (!overUi && IsEditingMode(_mode) && TryGetMouseGroundPoint(out Vector3 cursorGroundPoint))
            {
                // Radial build-grid halo follows the mouse (keeps the last valid point when over UI).
                groundPaintController?.SetCursorWorldPos(cursorGroundPoint);
            }

            if (overUi)
            {
                if (previewController != null) previewController.Hide();
                if (Input.GetMouseButtonUp(0))
                {
                    _isPaintingRoads = false;
                    _isPaintingGround = false;
                }
                return;
            }

            if (!TryGetMouseGroundPoint(out Vector3 groundPoint))
            {
                if (previewController != null) previewController.Hide();
                return;
            }

            switch (_mode)
            {
                case BuildToolMode.PlaceBuilding:
                    UpdatePlaceBuildingPreviewAndClick(groundPoint);
                    break;
                case BuildToolMode.Relocate:
                    UpdateRelocatePreviewAndClick(groundPoint);
                    break;
                case BuildToolMode.PlaceRoad:
                    UpdatePlaceRoadPreviewAndDrag(groundPoint);
                    break;
                case BuildToolMode.EraseRoad:
                    UpdateEraseRoadClick(groundPoint);
                    break;
                case BuildToolMode.PlaceDecor:
                    UpdatePlaceDecorPreviewAndClick(groundPoint);
                    break;
                case BuildToolMode.Demolish:
                    UpdateDemolishClick();
                    break;
                case BuildToolMode.PaintGround:
                    UpdatePaintGroundPreviewAndDrag(groundPoint);
                    break;
            }
        }

        private void UpdatePlaceBuildingPreviewAndClick(Vector3 groundPoint)
        {
            if (_activeBuildingDef == null) { previewController.Hide(); return; }
            var footprint = _activeBuildingDef.primaryFootprint;
            Vector2Int rotSize = GridMath.GetRotatedSize(footprint, _previewRotationSteps);
            Vector2Int origin = _grid.WorldToPrimaryOriginForCenter(groundPoint, rotSize);
            if (AutoOrientBuildingToRoad && _lastBuildingPreviewCell != origin)
            {
                var evenOrigin = _grid.WorldToPrimaryOriginForCenter(groundPoint, footprint);
                var oddOrigin = _grid.WorldToPrimaryOriginForCenter(groundPoint, GridMath.GetRotatedSize(footprint, 1));
                _previewRotationSteps = TownUrbanPlanner.ChooseBestRotationFacingRoad(
                    this, _activeBuildingDef, evenOrigin, oddOrigin, _previewRotationSteps);
                rotSize = GridMath.GetRotatedSize(footprint, _previewRotationSteps);
                origin = _previewRotationSteps % 2 == 0 ? evenOrigin : oddOrigin;
            }
            _lastBuildingPreviewCell = origin;
            Vector3 center = _grid.GetPrimaryFootprintWorldCenter(origin, rotSize);
            bool valid = _grid.CanPlaceBuilding(origin, rotSize, 0, out var failReason);
            bool canAfford = true;
            string affordMsg = null;
            if (ShouldEnforceEconomy(out var previewEcon))
            {
                canAfford = previewEcon.CanAffordBuild(_activeBuildingDef.buildingId, _activePlaceLevel, out affordMsg);
            }

            var previewPrefab = _activeBuildingDef.GetPrefab(_activePlaceLevel, _activePlaceVariant);
            previewController.Show(
                previewPrefab,
                _activeBuildingDef.meshYawOffset,
                center,
                _previewRotationSteps,
                new Vector2(_activeBuildingDef.primaryFootprint.x * GridConstants.PrimaryCellSize, _activeBuildingDef.primaryFootprint.y * GridConstants.PrimaryCellSize),
                valid && canAfford,
                showFrontArrow: true);
            if (_synergyController != null) _synergyController.ShowPreviewArcs(_activeBuildingDef.buildingId, center);

            if (Input.GetMouseButtonDown(0)) ReportLockedZone(failReason, origin, rotSize);

            if (Input.GetMouseButtonDown(0) && valid && !canAfford)
            {
                EventBus.Publish(new EconomyActionFeedbackEvent(affordMsg ?? "资源不足", true, center, true));
            }

            if (Input.GetMouseButtonDown(0) && valid && canAfford)
            {
                if (TryPlaceBuilding(_activeBuildingDef.buildingId, _activePlaceLevel, _activePlaceVariant, origin, _previewRotationSteps, startUnderConstruction: true, out var placed, out _))
                {
                    SelectBuilding(placed);
                }
            }
        }

        private void UpdateRelocatePreviewAndClick(Vector3 groundPoint)
        {
            if (_relocatingBuilding == null || _relocatingBuilding.Definition == null)
            {
                ExitBuildMode();
                return;
            }

            var def = _relocatingBuilding.Definition;
            Vector2Int rotSize = GridMath.GetRotatedSize(def.primaryFootprint, _previewRotationSteps);
            Vector2Int origin = _grid.WorldToPrimaryOriginForCenter(groundPoint, rotSize);
            Vector3 center = _grid.GetPrimaryFootprintWorldCenter(origin, rotSize);
            bool valid = _grid.CanPlaceBuilding(origin, rotSize, _relocatingBuilding.InstanceId, out var failReason);

            var previewPrefab = def.GetPrefab(_relocatingBuilding.CurrentLevel, _relocatingBuilding.CurrentVariant);
            previewController.Show(
                previewPrefab,
                def.meshYawOffset,
                center,
                _previewRotationSteps,
                new Vector2(def.primaryFootprint.x * GridConstants.PrimaryCellSize, def.primaryFootprint.y * GridConstants.PrimaryCellSize),
                valid,
                showFrontArrow: true);

            if (Input.GetMouseButtonDown(0)) ReportLockedZone(failReason, origin, rotSize);
            if (Input.GetMouseButtonDown(0) && valid)
            {
                var moved = _relocatingBuilding;
                _relocatingBuilding = null;
                TryRelocateBuilding(moved, origin, _previewRotationSteps, out _);
                _mode = BuildToolMode.None;
                previewController.Hide();
                SelectBuilding(moved);
                PublishModeChanged();
            }
        }

        private void UpdatePlaceRoadPreviewAndDrag(Vector3 groundPoint)
        {
            if (_activeRoadStyle == null) { previewController.Hide(); return; }
            Vector2Int cell = _grid.WorldToPrimaryCell(groundPoint);
            Vector3 center = _grid.GetPrimaryFootprintWorldCenter(cell, Vector2Int.one);
            bool valid = _grid.CanPlaceRoad(cell, out _);

            var match = RoadAutoTiler.Resolve(ComputeNeighborMask(cell), catalog != null ? catalog.config : null);
            var previewPrefab = _activeRoadStyle.GetPrefab(match.Shape);
            previewController.Show(
                previewPrefab,
                match.YawDegrees,
                center,
                rotationSteps: 0,
                new Vector2(GridConstants.PrimaryCellSize, GridConstants.PrimaryCellSize),
                valid,
                showFrontArrow: false);

            if (Input.GetMouseButtonDown(0))
            {
                _isPaintingRoads = true;
                _lastPaintedRoadCell = new Vector2Int(int.MinValue, int.MinValue);
            }
            if (Input.GetMouseButtonUp(0))
            {
                _isPaintingRoads = false;
            }

            if (_isPaintingRoads && Input.GetMouseButton(0) && cell != _lastPaintedRoadCell)
            {
                _lastPaintedRoadCell = cell;
                TryPaintRoad(cell, _activeRoadStyle.styleId, out _);
            }
        }

        private void UpdateEraseRoadClick(Vector3 groundPoint)
        {
            Vector2Int cell = _grid.WorldToPrimaryCell(groundPoint);
            Vector3 center = _grid.GetPrimaryFootprintWorldCenter(cell, Vector2Int.one);
            bool hasRoad = _roads.ContainsKey(cell);
            previewController.Show(
                catalog != null ? catalog.grassTile2mPrefab : null,
                0f,
                center,
                0,
                new Vector2(GridConstants.PrimaryCellSize, GridConstants.PrimaryCellSize),
                isValid: !hasRoad,
                showFrontArrow: false);

            if (Input.GetMouseButton(0) && hasRoad)
            {
                TryEraseRoad(cell);
            }
        }

        private void UpdatePlaceDecorPreviewAndClick(Vector3 groundPoint)
        {
            if (_activeDecorDef == null) { previewController.Hide(); return; }
            Vector2Int rotSubSize = GridMath.GetRotatedSize(_activeDecorDef.subFootprint, _previewRotationSteps);
            Vector2Int subOrigin;
            if (_activeDecorDef.snapToPrimaryGrid)
            {
                Vector2Int priSize = new Vector2Int(
                    Mathf.Max(1, Mathf.CeilToInt(rotSubSize.x / 2f)),
                    Mathf.Max(1, Mathf.CeilToInt(rotSubSize.y / 2f)));
                subOrigin = _grid.WorldToPrimaryOriginForCenter(groundPoint, priSize) * GridConstants.SubCellsPerPrimary;
            }
            else
            {
                subOrigin = _grid.WorldToSubOriginForCenter(groundPoint, rotSubSize);
            }

            Vector3 center = _grid.GetSubFootprintWorldCenter(subOrigin, rotSubSize);
            bool valid = _grid.CanPlaceDecor(subOrigin, rotSubSize, _activeDecorDef.allowOverRoad, 0, out var failReason);

            previewController.Show(
                _activeDecorDef.prefab,
                _activeDecorDef.meshYawOffset,
                center,
                _previewRotationSteps,
                new Vector2(_activeDecorDef.subFootprint.x * GridConstants.SubCellSize, _activeDecorDef.subFootprint.y * GridConstants.SubCellSize),
                valid,
                showFrontArrow: false);

            if (Input.GetMouseButtonDown(0)) ReportLockedZone(failReason, subOrigin, rotSubSize, subCells: true);
            if (Input.GetMouseButtonDown(0) && valid)
            {
                TryPlaceDecor(_activeDecorDef.decorId, subOrigin, _previewRotationSteps, out _, out _);
            }
        }

        private void UpdatePaintGroundPreviewAndDrag(Vector3 groundPoint)
        {
            if (_activeGroundMaterial == null || groundPaintController == null)
            {
                previewController.Hide();
                return;
            }

            Vector2Int cell = _grid.WorldToPrimaryCell(groundPoint);
            int size = Mathf.Clamp(_groundBrushSize, 1, 3);
            int half = size / 2;
            Vector2Int origin = new Vector2Int(cell.x - half, cell.y - half);
            Vector3 center = _grid.GetPrimaryFootprintWorldCenter(origin, new Vector2Int(size, size));
            bool inBounds = GetGroundBrushBoundsFailure(cell, origin, size) == PlacementFailReason.None;

            previewController.Show(
                null,
                0f,
                center,
                0,
                new Vector2(size * GridConstants.PrimaryCellSize, size * GridConstants.PrimaryCellSize),
                inBounds,
                showFrontArrow: false);

            if (Input.GetMouseButtonDown(0))
            {
                _isPaintingGround = true;
                _lastPaintedGroundCell = new Vector2Int(int.MinValue, int.MinValue);
            }
            if (Input.GetMouseButtonUp(0))
            {
                _isPaintingGround = false;
            }

            if (_isPaintingGround && Input.GetMouseButton(0) && (UsesZones || inBounds) && cell != _lastPaintedGroundCell)
            {
                _lastPaintedGroundCell = cell;
                TryPaintGroundBrush(cell, _activeGroundMaterial.groundId, size);
            }
        }

        private void UpdateDemolishClick()
        {
            previewController.Hide();
            if (!Input.GetMouseButtonDown(0) || raycastCamera == null) return;

            Ray ray = raycastCamera.ScreenPointToRay(Input.mousePosition);
            if (!TryGetMouseGroundPoint(out Vector3 gp)) return;
            DemolishAt(ray, gp);
        }

        private void DemolishAt(Ray ray, Vector3 gp)
        {
            // In decor-only mode a footprint can be targeted even under a canopy or through a gate.
            bool only = _mode == BuildToolMode.Demolish && DecorOnly;
            _decorations.TryGetValue(_grid.GetOccupantAtWorld(gp), out var atBase);
            if (only && atBase != null)
            {
                TryRemoveDecor(atBase);
                return;
            }
            float closest = Vector3.Distance(ray.origin, gp) + .025f;
            Component selected = null;

            // Prefer the visible triangle. Keep a separate tolerant hit for narrow street furniture.
            PlacedDecorInstance narrow = null;
            float narrowDistance = closest;
            bool Slim(PlacedDecorInstance d)
            {
                var def = d.Definition;
                return def != null && (def.decorId.Contains("Fence") ||
                    (def.category == DecorCategory.Lamps && def.decorId != "E_Lamp_FestivalArch" &&
                     def.decorId != "E_Lamp_CommercialString"));
            }
            // Only cook meshes whose world bounds overlap this one click.
            void Test(Component owner)
            {
                if (owner == null || !owner.gameObject.activeInHierarchy) return;
                foreach (var r in owner.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!r.enabled || r.forceRenderingOff || (raycastCamera.cullingMask & (1 << r.gameObject.layer)) == 0 ||
                        !r.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null) continue;
                    var bounds = r.bounds;
                    if (owner is PlacedDecorInstance item && (only || Slim(item)))
                    {
                        var padded = bounds;
                        // Roughly four screen pixels at normal zoom. Cap the world-space tolerance
                        // so an adjacent decoration cannot steal a click at maximum zoom.
                        float depth = Vector3.Distance(ray.origin,bounds.center);
                        float margin = Mathf.Clamp(8f * depth * Mathf.Tan(raycastCamera.fieldOfView * Mathf.Deg2Rad * .5f)
                            / Mathf.Max(1,raycastCamera.pixelHeight), .045f, .19f);
                        padded.Expand(margin * 2);
                        if (padded.IntersectRay(ray,out float near) && near < narrowDistance)
                        {
                            narrow = item;
                            narrowDistance = near;
                        }
                    }
                    if (!bounds.IntersectRay(ray, out float entry) || entry > closest) continue;
                    var probe = new GameObject("DemolishPick") { hideFlags = HideFlags.HideAndDontSave };
                    probe.transform.SetParent(r.transform, false);
                    var mesh = probe.AddComponent<MeshCollider>();
                    mesh.sharedMesh = filter.sharedMesh;
                    if (mesh.Raycast(ray, out var hit, closest))
                    {
                        closest = hit.distance;
                        selected = owner;
                    }
                    probe.SetActive(false);
                    if (Application.isPlaying) Destroy(probe);
                    else DestroyImmediate(probe);
                }
            }
            if (!only) foreach (var building in _buildings.Values) Test(building);
            foreach (var decor in _decorations.Values) Test(decor);
            if (selected is PlacedDecorInstance d) { TryRemoveDecor(d); return; }
            // A gap between fence slats should not demolish the house behind the fence.
            if (narrow != null && narrowDistance < closest)
            {
                TryRemoveDecor(narrow);
                return;
            }
            if (only) return;
            if (selected is PlacedBuildingInstance b) { TryDemolishBuilding(b); return; }
            // Empty space between meshes still belongs to the decoration, including road overlays.
            if (atBase != null && atBase.gameObject.activeInHierarchy)
            {
                TryRemoveDecor(atBase);
                return;
            }
            Vector2Int cell = _grid.WorldToPrimaryCell(gp);
            if (!TryEraseRoad(cell)) TryPaintGroundBrush(cell, "PastelMeadow", 1);
        }

        private readonly RaycastHit[] _clickHits = new RaycastHit[32];

        private bool IsRayOverFollowTarget(Ray ray)
        {
            int count = Physics.RaycastNonAlloc(ray, _clickHits, 250f, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                Collider col = _clickHits[i].collider;
                if (col != null && col.GetComponentInParent<ICameraFollowTarget>() != null) return true;
            }

            int sphereCount = Physics.SphereCastNonAlloc(ray, 0.36f, _clickHits, 250f, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < sphereCount; i++)
            {
                Collider col = _clickHits[i].collider;
                if (col == null) continue;
                var target = col.GetComponentInParent<ICameraFollowTarget>();
                if (target == null || target.FollowTransform == null) continue;
                Vector3 center = target.FollowTransform.position + Vector3.up * 0.52f;
                Vector3 toCenter = center - ray.origin;
                float along = Vector3.Dot(toCenter, ray.direction);
                if (along > 0f && (toCenter - ray.direction * along).magnitude <= 0.65f) return true;
            }
            return false;
        }

        private void UpdateIdleSelectionClick(bool overUi)
        {
            Vector2 mousePos = Input.mousePosition;
            if (Input.GetMouseButtonDown(0))
            {
                _selectionDownPos = null;
                if (overUi || raycastCamera == null) return;
                Ray downRay = raycastCamera.ScreenPointToRay(mousePos);
                if (IsRayOverFollowTarget(downRay)) return;
                _selectionDownPos = mousePos;
            }

            if (!_selectionDownPos.HasValue) return;
            if ((mousePos - _selectionDownPos.Value).sqrMagnitude > ClickTravelThresholdSquared)
                _selectionDownPos = null;
            if (!Input.GetMouseButtonUp(0)) return;

            bool select = _selectionDownPos.HasValue && !overUi && raycastCamera != null;
            _selectionDownPos = null;
            if (!select) return;

            Ray ray = raycastCamera.ScreenPointToRay(mousePos);
            if (IsRayOverFollowTarget(ray))
            {
                // Clicking / grabbing a Tuanzi (including working Tuanzis beside buildings) must not hijack into building selection.
                return;
            }
            if (Physics.Raycast(ray, out RaycastHit hit, 250f))
            {
                var b = hit.collider.GetComponentInParent<PlacedBuildingInstance>();
                if (b != null)
                {
                    SelectBuilding(b);
                    return;
                }
            }
            SelectBuilding(null);
        }

        private void HandleShortRightClickCancel(bool overUi)
        {
            Vector2 mousePos = Input.mousePosition;
            if (Input.GetMouseButtonDown(1))
                _rightDownPos = overUi ? (Vector2?)null : mousePos;

            if (!_rightDownPos.HasValue) return;
            if ((mousePos - _rightDownPos.Value).sqrMagnitude >= ClickTravelThresholdSquared)
                _rightDownPos = null;
            if (!Input.GetMouseButtonUp(1)) return;

            bool cancel = _rightDownPos.HasValue && !overUi && _mode != BuildToolMode.None;
            _rightDownPos = null;
            if (cancel) ExitBuildMode();
        }

        private bool IsPointerOverUi()
        {
            if (PointerOverUIChecker != null && PointerOverUIChecker(Input.mousePosition))
            {
                return true;
            }
            return false;
        }

        private bool TryGetMouseGroundPoint(out Vector3 worldPos)
        {
            worldPos = Vector3.zero;
            if (raycastCamera == null) return false;
            float groundY = catalog != null && catalog.config != null ? catalog.config.gridOrigin.y : 0f;
            Plane plane = new Plane(Vector3.up, new Vector3(0f, groundY, 0f));
            Ray ray = raycastCamera.ScreenPointToRay(Input.mousePosition);
            if (plane.Raycast(ray, out float enter) && enter > 0f)
            {
                worldPos = ray.GetPoint(enter);
                return true;
            }
            return false;
        }

        // -------------------------------------------------------------------
        // ISaveable (S7 JSON Save/Load Readiness)
        // -------------------------------------------------------------------
        [Serializable]
        private class GridSavePayload
        {
            public int unlockedZoneTier;
            public List<BuildingSaveItem> buildings = new List<BuildingSaveItem>();
            public List<RoadSaveItem> roads = new List<RoadSaveItem>();
            public List<DecorSaveItem> decorations = new List<DecorSaveItem>();
            public string groundCellsBase64;
        }

        [Serializable]
        private class BuildingSaveItem
        {
            public string id;
            public int px;
            public int pz;
            public int rot;
            public int lv;
            public int variant;
            public int instanceId;
            public float constructionDuration;
            public float constructionProgress;
        }

        [Serializable]
        private class RoadSaveItem
        {
            public string styleId;
            public int px;
            public int pz;
        }

        [Serializable]
        private class DecorSaveItem
        {
            public string id;
            public int sx;
            public int sz;
            public int rot;
        }

        public string CaptureStateJson()
        {
            var payload = new GridSavePayload { unlockedZoneTier = UnlockedTier };
            foreach (var b in _buildings.Values)
            {
                if (b == null || b.Definition == null) continue;
                payload.buildings.Add(new BuildingSaveItem
                {
                    id = b.Definition.buildingId,
                    px = b.PrimaryOrigin.x,
                    pz = b.PrimaryOrigin.y,
                    rot = b.RotationSteps,
                    lv = b.CurrentLevel,
                    variant = b.CurrentVariant,
                    instanceId = b.InstanceId,
                    constructionDuration = b.SavedConstructionDuration,
                    constructionProgress = b.ConstructionProgress
                });
            }
            foreach (var r in _roads.Values)
            {
                if (r == null || r.Style == null) continue;
                payload.roads.Add(new RoadSaveItem
                {
                    styleId = r.Style.styleId,
                    px = r.PrimaryCell.x,
                    pz = r.PrimaryCell.y
                });
            }
            foreach (var d in _decorations.Values)
            {
                if (d == null || d.Definition == null) continue;
                payload.decorations.Add(new DecorSaveItem
                {
                    id = d.Definition.decorId,
                    sx = d.SubOrigin.x,
                    sz = d.SubOrigin.y,
                    rot = d.RotationSteps
                });
            }
            if (groundPaintController != null)
            {
                payload.groundCellsBase64 = Convert.ToBase64String(groundPaintController.ExportCells());
            }
            return JsonUtility.ToJson(payload);
        }

        public void ValidateStateJson(string json)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(json))
                throw new InvalidOperationException("存档网格数据为空。");
            if (catalog == null)
                throw new InvalidOperationException("建筑目录缺失。");

            GridSavePayload payload;
            try
            {
                payload = JsonUtility.FromJson<GridSavePayload>(json);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"存档网格 JSON 解析失败: {ex.Message}", ex);
            }

            if (payload == null)
                throw new InvalidOperationException("存档网格内容无效。");

            byte[] groundCells = null;
            if (!string.IsNullOrEmpty(payload.groundCellsBase64))
            {
                try
                {
                    groundCells = Convert.FromBase64String(payload.groundCellsBase64);
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException($"存档地表编码无效: {ex.Message}", ex);
                }
            }

            int targetTier = UsesZones ? Mathf.Clamp(payload.unlockedZoneTier <= 0 ? 1 : payload.unlockedZoneTier, 1, MaxTier) : 1;
            var simGrid = new TownGridData(_grid.PrimaryWidth, _grid.PrimaryHeight, _grid.Origin);
            if (UsesZones)
            {
                simGrid.SetUnlockedPrimaryRect(ZoneConfig.zoneTiers[targetTier - 1].PrimaryRect);
            }

            // Apply legacy grid remapping (e.g. 28x28 or 56x44 S7/S8 -> 68x56 S9/S10) to this temporary payload copy before bounds validation
            RemapLegacyZoneSave(payload, groundCells, simGrid.UnlockedPrimaryRect);

            int simInstanceId = 1;
            var buildings = payload.buildings ?? new List<BuildingSaveItem>();
            for (int i = 0; i < buildings.Count; i++)
            {
                if (buildings[i] != null) simInstanceId = Mathf.Max(simInstanceId, buildings[i].instanceId + 1);
            }

            var roads = payload.roads ?? new List<RoadSaveItem>();
            for (int i = 0; i < roads.Count; i++)
            {
                var r = roads[i];
                if (r == null || catalog.FindRoadStyle(r.styleId) == null)
                    throw new InvalidOperationException($"存档包含未知道路样式 ({r?.styleId})。");
                var cell = new Vector2Int(r.px, r.pz);
                if (!simGrid.CanPlaceRoad(cell, out var roadFail))
                    throw new InvalidOperationException($"存档道路位置无效 ({r.styleId} @ {r.px},{r.pz}: {roadFail})。");
                simGrid.OccupyPrimary(cell, Vector2Int.one, GridOccupantKind.Road, simInstanceId++);
            }

            for (int i = 0; i < buildings.Count; i++)
            {
                var b = buildings[i];
                var def = b != null ? catalog.FindBuilding(b.id) : null;
                if (def == null)
                    throw new InvalidOperationException($"存档包含未知建筑 ({b?.id})。");
                int normRot = GridMath.NormalizeRotationSteps(b.rot);
                Vector2Int rotSize = GridMath.GetRotatedSize(def.primaryFootprint, normRot);
                var origin = new Vector2Int(b.px, b.pz);
                if (!simGrid.CanPlaceBuilding(origin, rotSize, 0, out var bldFail))
                    throw new InvalidOperationException($"存档建筑位置冲突或越界 ({b.id} @ {b.px},{b.pz}: {bldFail})。");
                int id = b.instanceId > 0 ? b.instanceId : simInstanceId++;
                simGrid.OccupyPrimary(origin, rotSize, GridOccupantKind.Building, id);
            }

            var decorations = payload.decorations ?? new List<DecorSaveItem>();
            for (int i = 0; i < decorations.Count; i++)
            {
                var d = decorations[i];
                var def = d != null ? catalog.FindDecoration(d.id) : null;
                if (def == null)
                    throw new InvalidOperationException($"存档包含未知装饰 ({d?.id})。");
                int normRot = GridMath.NormalizeRotationSteps(d.rot);
                Vector2Int rotSubSize = GridMath.GetRotatedSize(def.subFootprint, normRot);
                var subOrigin = new Vector2Int(d.sx, d.sz);
                if (!simGrid.CanPlaceDecor(subOrigin, rotSubSize, def.allowOverRoad, 0, out var decorFail))
                    throw new InvalidOperationException($"存档装饰位置冲突或越界 ({d.id} @ {d.sx},{d.sz}: {decorFail})。");
                simGrid.OccupySubRect(subOrigin, rotSubSize, GridOccupantKind.Decor, simInstanceId++, asRoadOverlay: def.allowOverRoad);
            }
        }

        public void RestoreStateJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            _undoManager?.Clear();
            var payload = JsonUtility.FromJson<GridSavePayload>(json);
            if (payload == null) return;

            byte[] groundCells = string.IsNullOrEmpty(payload.groundCellsBase64)
                ? null
                : Convert.FromBase64String(payload.groundCellsBase64);
            _isRestoringState = true;
            try
            {
                RestoreStateInternal(payload, groundCells);
            }
            finally
            {
                _isRestoringState = false;
            }
        }

        private void RestoreStateInternal(GridSavePayload payload, byte[] groundCells)
        {
            ClearAll(rebuildNavMesh: false);
            SetUnlockedZoneTier(payload.unlockedZoneTier, rebuildNavMesh: false);
            groundPaintController.ImportCells(RemapLegacyZoneSave(payload, groundCells));

            var buildings = payload.buildings ?? new List<BuildingSaveItem>();
            // Reserve saved building IDs before roads and legacy buildings allocate fresh IDs.
            foreach (var b in buildings)
                _nextInstanceId = Mathf.Max(_nextInstanceId, b.instanceId + 1);
            foreach (var r in payload.roads ?? new List<RoadSaveItem>())
            {
                if (!TryPaintRoad(new Vector2Int(r.px, r.pz), r.styleId, out var roadFail))
                    throw new InvalidOperationException($"存档道路还原失败 ({r.styleId} @ {r.px},{r.pz}: {roadFail})。");
            }
            foreach (var b in buildings)
            {
                if (!TryPlaceBuildingInternal(b.id, b.lv, b.variant, new Vector2Int(b.px, b.pz), b.rot,
                    startUnderConstruction: b.constructionDuration > 0f && b.constructionProgress < 1f, out _, out var bldFail, b))
                {
                    throw new InvalidOperationException($"存档建筑还原失败 ({b.id} @ {b.px},{b.pz}: {bldFail})。");
                }
            }
            foreach (var d in payload.decorations ?? new List<DecorSaveItem>())
            {
                if (!TryPlaceDecor(d.id, new Vector2Int(d.sx, d.sz), d.rot, out _, out var decorFail))
                {
                    throw new InvalidOperationException($"存档装饰还原失败 ({d.id} @ {d.sx},{d.sz}: {decorFail})。");
                }
            }

            navMeshManager.ForceRebuildImmediate();
            if (meadowFoliage != null) meadowFoliage.MarkDirty();
            if (UsesZones && isActiveAndEnabled) PublishZoneBounds();
        }

        private void OnGameWillRestore(GameWillRestoreEvent evt) => ExitBuildMode();

        private void OnWonderVisualSyncRequested(WonderVisualSyncRequestEvent evt)
        {
            int targetLevel = Mathf.Clamp(evt.TargetStage, 1, 4);
            var cfg = catalog != null ? catalog.config : null;
            foreach (var b in _buildings.Values)
            {
                if (b == null || !FestivalCatalog.IsWonder(b.BuildingId)) continue;
                if (b.InstanceId != evt.BuildingInstanceId) continue;
                int desiredLevel = Mathf.Max(targetLevel, b.CurrentLevel >= 4 ? 4 : targetLevel);
                if (b.CurrentLevel != desiredLevel || !b.IsConstructed)
                {
                    b.SetLevelAndVariant(desiredLevel, b.CurrentVariant, withConstructionFence: false, cfg);
                    if (!evt.PlayBounce && b.transform.Find("VisualRoot") is Transform vr)
                        vr.localScale = Vector3.one;
                }
            }
        }
    }
}
