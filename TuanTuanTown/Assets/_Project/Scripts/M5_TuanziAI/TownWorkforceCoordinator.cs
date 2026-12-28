using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;

namespace TuanTuanTown.TuanziAI
{
    /// <summary>
    /// Town-wide coordinator for M5_TuanziAI. Tracks active ITownBuilding sites via TownBuildingRegistry
    /// and EventBus, manages per-building BuildingDropZone instances, and propagates relocation,
    /// construction completion, demolition, and NavMesh updates to assigned TuanziAIController workers.
    /// </summary>
    [DisallowMultipleComponent]
    public class TownWorkforceCoordinator : MonoBehaviour, IWorkforceService, ITownPopulationSaveBridge, ITownPopulationSaveValidator
    {
        private const string DefaultDemolishReason = "咦? 工坊被拆掉啦!";

        [Serializable]
        public sealed class BuildingRecord
        {
            public ITownBuilding Building;
            public int InstanceId;
            public string BuildingId;
            public Vector2Int LastPrimaryCell;
            public BuildingDropZone DropZone;
        }

        [Header("Catalog & Visuals")]
        [SerializeField] private TuanziProfessionCatalogSO professionCatalog;
        [SerializeField] private TuanziNeedsConfigSO needsConfig;
        [SerializeField] private Material dropZoneRingMaterial;
        [SerializeField] private Transform dropZonesContainer;

        [Header("Population Persistence")]
        [SerializeField] private TuanziAIController tuanziPrefab;
        [SerializeField] private Transform tuanziRoot;

        private readonly Dictionary<int, BuildingRecord> _buildingRecords = new Dictionary<int, BuildingRecord>();
        private readonly List<TuanziAIController> _workers = new List<TuanziAIController>();
        private readonly Dictionary<int, ITownBuilding> _lastDemolishedBuildingByWorker = new Dictionary<int, ITownBuilding>();
        private readonly List<int> _scratchKeys = new List<int>(16);
        private TuanziSocialController _socialController;
        private TuanziSpecialPlayController _specialPlayController;
        private bool _eventsBound;
        private bool _hasStarted;

        public TuanziProfessionCatalogSO ProfessionCatalog => professionCatalog;
        public TuanziNeedsConfigSO NeedsConfig => needsConfig;
        public Material DropZoneRingMaterial => dropZoneRingMaterial;
        public IReadOnlyDictionary<int, BuildingRecord> BuildingRecords => _buildingRecords;
        public int DropZoneCount => _buildingRecords.Count;
        public IReadOnlyList<TuanziAIController> Workers => _workers;
        public TuanziSocialController SocialController => _socialController;
        public TuanziSpecialPlayController SpecialPlayController => _specialPlayController;
        public int RecruitCounter { get; set; }

        private void Awake()
        {
            EnsureContainer();
            EnsureDepthControllers();
            SyncAllBuildingsInternal(pruneOrphans: false);
        }

        public void EnsureDepthControllers()
        {
            if (_socialController == null)
            {
                _socialController = GetComponent<TuanziSocialController>() ?? gameObject.AddComponent<TuanziSocialController>();
                _socialController.Initialize(this);
            }
            if (_specialPlayController == null)
            {
                _specialPlayController = GetComponent<TuanziSpecialPlayController>() ?? gameObject.AddComponent<TuanziSpecialPlayController>();
                _specialPlayController.Initialize(this);
            }
        }

        private void Start()
        {
            _hasStarted = true;
            SyncAllBuildingsInternal(pruneOrphans: true);
        }

        private void OnEnable()
        {
            BindEvents();
            SyncAllBuildingsInternal(pruneOrphans: _hasStarted);
        }

        private void OnDisable()
        {
            UnbindEvents();
        }

        private void OnDestroy()
        {
            UnbindEvents();
        }

        /// <summary>Sets coordinator asset references for runtime or EditMode setup scripts.</summary>
        public void Configure(TuanziProfessionCatalogSO catalog, TuanziNeedsConfigSO config = null, Material ringMaterial = null)
        {
            if (catalog != null) professionCatalog = catalog;
            if (config != null) needsConfig = config;
            if (ringMaterial != null) dropZoneRingMaterial = ringMaterial;
            SyncAllBuildingsInternal(pruneOrphans: _hasStarted);
        }

        /// <summary>Subscribes to M0_Core EventBus and TownBuildingRegistry events (idempotent for EditMode/PlayMode).</summary>
        public void BindEvents()
        {
            if (_eventsBound) return;
            _eventsBound = true;
            EnsureDepthControllers();
            TownWorkforceServiceRegistry.Register(this);
            TownSaveServiceRegistry.RegisterPopulation(this);

            EventBus.Subscribe<BuildingPlacedEvent>(OnBuildingPlaced);
            EventBus.Subscribe<BuildingConstructionCompletedEvent>(OnBuildingConstructionCompleted);
            EventBus.Subscribe<BuildingRelocatedEvent>(OnBuildingRelocated);
            EventBus.Subscribe<BuildingDemolishedEvent>(OnBuildingDemolished);
            EventBus.Subscribe<RoadNetworkChangedEvent>(OnRoadNetworkChanged);
            EventBus.Subscribe<NavMeshUpdatedEvent>(OnNavMeshUpdated);

            TownBuildingRegistry.OnRegistered += OnTownBuildingRegistered;
            TownBuildingRegistry.OnUnregistered += OnTownBuildingUnregistered;
        }

        /// <summary>Unsubscribes from all M0_Core EventBus and TownBuildingRegistry events.</summary>
        public void UnbindEvents()
        {
            if (!_eventsBound) return;
            _eventsBound = false;
            TownWorkforceServiceRegistry.Unregister(this);
            TownSaveServiceRegistry.UnregisterPopulation(this);

            EventBus.Unsubscribe<BuildingPlacedEvent>(OnBuildingPlaced);
            EventBus.Unsubscribe<BuildingConstructionCompletedEvent>(OnBuildingConstructionCompleted);
            EventBus.Unsubscribe<BuildingRelocatedEvent>(OnBuildingRelocated);
            EventBus.Unsubscribe<BuildingDemolishedEvent>(OnBuildingDemolished);
            EventBus.Unsubscribe<RoadNetworkChangedEvent>(OnRoadNetworkChanged);
            EventBus.Unsubscribe<NavMeshUpdatedEvent>(OnNavMeshUpdated);

            TownBuildingRegistry.OnRegistered -= OnTownBuildingRegistered;
            TownBuildingRegistry.OnUnregistered -= OnTownBuildingUnregistered;
        }

        public void ConfigurePopulationPersistence(TuanziAIController prefab, Transform root)
        {
            tuanziPrefab = prefab;
            tuanziRoot = root;
        }

        public void CapturePopulation(List<TownTuanziSaveRecord> destination)
        {
            RefreshActiveWorkersList();
            foreach (var worker in _workers)
            {
                if (worker != null && !worker.IsTemporaryVisitor && worker.gameObject.activeInHierarchy)
                    destination.Add(worker.CapturePopulationRecord());
            }
        }

        [Serializable]
        private sealed class GridBuildingsEnvelopeView
        {
            public List<GridBuildingRefItem> buildings = new List<GridBuildingRefItem>();
        }

        [Serializable]
        private sealed class GridBuildingRefItem
        {
            public string id;
            public int instanceId;
        }

        public void ValidatePopulationRecords(IReadOnlyList<TownTuanziSaveRecord> records, string gridStateJson)
        {
            if (records == null || records.Count == 0) return;

            Dictionary<int, string> plannedBuildings = null;
            if (!string.IsNullOrEmpty(gridStateJson))
            {
                try
                {
                    var gridView = JsonUtility.FromJson<GridBuildingsEnvelopeView>(gridStateJson);
                    plannedBuildings = new Dictionary<int, string>();
                    if (gridView != null && gridView.buildings != null)
                    {
                        for (int i = 0; i < gridView.buildings.Count; i++)
                        {
                            var b = gridView.buildings[i];
                            if (b != null && b.instanceId > 0)
                            {
                                plannedBuildings[b.instanceId] = b.id;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException($"无法校验团子岗位建筑列表: {ex.Message}", ex);
                }
            }

            for (int i = 0; i < records.Count; i++)
            {
                var record = records[i];
                if (record == null || string.IsNullOrEmpty(record.stateJson))
                    throw new InvalidOperationException($"团子记录 #{i} 缺少状态数据。");

                TuanziAIController.TuanziSavePayload payload;
                try
                {
                    payload = JsonUtility.FromJson<TuanziAIController.TuanziSavePayload>(record.stateJson);
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException($"团子「{record.displayName}」状态 JSON 无效: {ex.Message}", ex);
                }

                if (payload == null)
                    throw new InvalidOperationException($"团子「{record.displayName}」缺少状态。");

                if (float.IsNaN(payload.position.x) || float.IsNaN(payload.position.y) || float.IsNaN(payload.position.z) ||
                    float.IsInfinity(payload.position.x) || float.IsInfinity(payload.position.y) || float.IsInfinity(payload.position.z) ||
                    float.IsNaN(payload.yaw) || float.IsInfinity(payload.yaw))
                    throw new InvalidOperationException($"团子「{record.displayName}」坐标或朝向无效。");

                if (payload.assignedBuildingInstanceId != 0)
                {
                    bool matched;
                    if (plannedBuildings != null)
                    {
                        matched = plannedBuildings.TryGetValue(payload.assignedBuildingInstanceId, out var bId) &&
                                  string.Equals(bId, payload.assignedBuildingId, StringComparison.Ordinal);
                    }
                    else
                    {
                        matched = _buildingRecords.TryGetValue(payload.assignedBuildingInstanceId, out var workplace) &&
                                  string.Equals(workplace.BuildingId, payload.assignedBuildingId, StringComparison.Ordinal);
                    }

                    if (!matched)
                        throw new InvalidOperationException($"团子「{record.displayName}」的岗位建筑不存在或类型不匹配 ({payload.assignedBuildingId}#{payload.assignedBuildingInstanceId})。");
                }
            }
        }

        public bool CanRestorePopulation(int expectedCount, out string reason)
        {
            reason = null;
            var root = tuanziRoot != null ? tuanziRoot : transform;
            if (expectedCount > 0 && (tuanziPrefab == null || tuanziPrefab.gameObject.scene.IsValid()))
                reason = "尚未配置团子预制体资源。";
            else if (!root.gameObject.activeInHierarchy || root.GetComponentInParent<TuanziAIController>(true) != null)
                reason = "团子容器必须处于启用状态且不能位于团子对象下。";
            return reason == null;
        }

        public void ClearAllPopulationImmediate()
        {
            var sceneWorkers = new HashSet<TuanziAIController>(FindObjectsOfType<TuanziAIController>(true));
            sceneWorkers.UnionWith(_workers);
            foreach (var worker in sceneWorkers)
            {
                if (worker == null || worker.IsTemporaryVisitor) continue;
                // Remove subscriptions and work slots before any building demolition can publish.
                worker.gameObject.SetActive(false);
                worker.UnbindEvents();
                UnregisterWorker(worker);
                DestroyImmediate(worker.gameObject);
            }
            _workers.Clear();
            _lastDemolishedBuildingByWorker.Clear();
            _lastWorkerRefreshTime = float.NegativeInfinity;
        }

        public bool TryRestorePopulation(IReadOnlyList<TownTuanziSaveRecord> records, int recruitCounter, float simSpeed, out string error)
        {
            if (!CanRestorePopulation(records.Count, out error)) return false;
            SyncAllBuildingsFromRegistry();
            var parent = tuanziRoot != null ? tuanziRoot : transform;
            var spawned = new List<TuanziAIController>(records.Count);
            Vector2 min = tuanziPrefab != null ? tuanziPrefab.BoundsMin : Vector2.zero;
            Vector2 max = tuanziPrefab != null ? tuanziPrefab.BoundsMax : Vector2.zero;
            var zones = TownZoneServiceRegistry.Current;
            if (zones != null)
            {
                Vector2 inset = Vector2.Min(Vector2.one * 0.6f, (zones.CurrentWorldMax - zones.CurrentWorldMin) * 0.5f);
                min = zones.CurrentWorldMin + inset;
                max = zones.CurrentWorldMax - inset;
            }
            try
            {
                foreach (var record in records)
                {
                    var payload = JsonUtility.FromJson<TuanziAIController.TuanziSavePayload>(record.stateJson);
                    if (payload == null) throw new InvalidOperationException($"团子「{record.displayName}」缺少状态。");
                    if (payload.assignedBuildingInstanceId != 0 &&
                        (!_buildingRecords.TryGetValue(payload.assignedBuildingInstanceId, out var workplace) ||
                         workplace.BuildingId != payload.assignedBuildingId))
                        throw new InvalidOperationException($"团子「{record.displayName}」的岗位建筑不存在。");

                    if (!TuanziAIController.TryFindNearestWalkablePosition(payload.position, min, max, out var position))
                        throw new InvalidOperationException($"团子「{record.displayName}」附近没有可行走区域。");

                    var worker = Instantiate(tuanziPrefab, position, Quaternion.Euler(0f, payload.yaw, 0f), parent);
                    spawned.Add(worker);
                    worker.SimulationSpeedMultiplier = simSpeed;
                    worker.EnsureInitialized(professionCatalog, needsConfig, this);
                    worker.gameObject.SetActive(true);
                    RegisterWorker(worker);

                    payload.position = position;
                    payload.persistentId = record.persistentId;
                    payload.instanceId = record.instanceId;
                    payload.displayName = record.displayName;
                    if (record.hasBodyTint)
                    {
                        payload.bodyTint = record.bodyTint;
                        payload.hasBodyTint = true;
                    }
                    worker.RestoreSavePayload(payload);
                    EventBus.Publish(new TuanziRecoveredEvent(worker.gameObject, fromSaveRestore: true));
                }
                RecruitCounter = recruitCounter;
                return true;
            }
            catch (Exception ex)
            {
                foreach (var worker in spawned)
                {
                    UnregisterWorker(worker);
                    worker.UnbindEvents();
                    DestroyImmediate(worker.gameObject);
                }
                error = ex.Message;
                return false;
            }
        }

        /// <summary>Registers a TuanziAIController with the coordinator if not already tracked.</summary>
        public void RegisterWorker(TuanziAIController worker)
        {
            if (worker == null || worker.IsTemporaryVisitor) return;
            PruneDeadWorkers();
            if (!_workers.Contains(worker))
            {
                _workers.Add(worker);
            }
        }

        /// <summary>Unregisters a TuanziAIController and releases any building slot it held.</summary>
        public void UnregisterWorker(TuanziAIController worker)
        {
            if (worker == null) return;
            ReleaseWorkerFromAllZones(worker.GetInstanceID());
            _workers.Remove(worker);
            _lastDemolishedBuildingByWorker.Remove(worker.GetInstanceID());
        }

        /// <summary>Synchronizes BuildingRecords and BuildingDropZones with TownBuildingRegistry.Buildings and prunes destroyed entries.</summary>
        public void SyncAllBuildingsFromRegistry()
        {
            SyncAllBuildingsInternal(pruneOrphans: true);
        }

        private void SyncAllBuildingsInternal(bool pruneOrphans)
        {
            EnsureContainer();

            var activeBuildings = TownBuildingRegistry.Buildings;
            var activeIds = new HashSet<int>();

            for (int i = 0; i < activeBuildings.Count; i++)
            {
                var building = activeBuildings[i];
                if (!TownBuildingRegistry.IsAlive(building)) continue;
                activeIds.Add(building.InstanceId);
                EnsureAndSyncRecord(building);
            }

            _scratchKeys.Clear();
            foreach (var kv in _buildingRecords)
            {
                BuildingRecord rec = kv.Value;
                if (rec == null || !TownBuildingRegistry.IsAlive(rec.Building) || !activeIds.Contains(kv.Key))
                {
                    _scratchKeys.Add(kv.Key);
                }
            }

            for (int i = 0; i < _scratchKeys.Count; i++)
            {
                int key = _scratchKeys[i];
                if (_buildingRecords.TryGetValue(key, out var deadRecord))
                {
                    RemoveAndCleanupRecord(deadRecord, notifyWorkers: true);
                }
            }

            if (pruneOrphans)
            {
                PruneOrphanedDropZones();
            }
        }

        /// <summary>Returns the BuildingDropZone bound to the given building, or null if not tracked.</summary>
        public BuildingDropZone GetDropZoneForBuilding(ITownBuilding building)
        {
            if (!TownBuildingRegistry.IsAlive(building)) return null;
            return _buildingRecords.TryGetValue(building.InstanceId, out var record) ? record.DropZone : null;
        }

        /// <summary>Finds the nearest active building matching optional buildingId, role, and constructed filters.</summary>
        public ITownBuilding FindNearestBuilding(
            Vector3 fromPos,
            string buildingId = null,
            TownBuildingRole? role = null,
            bool requireConstructed = true)
        {
            var buildings = TownBuildingRegistry.Buildings;
            ITownBuilding best = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < buildings.Count; i++)
            {
                var b = buildings[i];
                if (!TownBuildingRegistry.IsAlive(b) || b.IsHiddenForRelocation) continue;
                if (requireConstructed && !b.IsConstructed) continue;
                if (!string.IsNullOrEmpty(buildingId) && b.BuildingId != buildingId && FestivalCatalog.FamilyOf(b.BuildingId) != buildingId) continue;
                if (role.HasValue && b.BuildingRole != role.Value) continue;

                Vector3 entrance = b.EntranceWorldPosition;
                float dx = entrance.x - fromPos.x;
                float dz = entrance.z - fromPos.z;
                float distSq = dx * dx + dz * dz;
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    best = b;
                }
            }

            return best;
        }

        /// <summary>Assigns a worker to a building, resolving the appropriate profession (or Lumber while under construction).</summary>
        public void AssignWorkerToBuilding(TuanziAIController worker, ITownBuilding building, bool announceBubble = true, string source = "Direct")
        {
            if (worker == null) return;

            RegisterWorker(worker);
            _lastDemolishedBuildingByWorker.Remove(worker.GetInstanceID());
            worker.EnsureInitialized(professionCatalog, needsConfig, this);

            if (!TownBuildingRegistry.IsAlive(building))
            {
                UnassignWorker(worker, null, source);
                return;
            }

            if (TownBuildingRegistry.IsAlive(worker.AssignedBuilding) && worker.AssignedBuilding.InstanceId != building.InstanceId)
            {
                var prevZone = GetDropZoneForBuilding(worker.AssignedBuilding);
                if (prevZone != null)
                {
                    prevZone.ReleaseWorkSlot(worker.GetInstanceID());
                }
            }

            EnsureAndSyncRecord(building);
            var profession = TuanziProfessionCatalogSO.ResolveProfessionForBuilding(building.BuildingId, building.IsConstructed);
            worker.SetProfession(profession, building, announceBubble, source);
        }

        /// <summary>Unassigns a worker from its workplace and releases its reserved work slot.</summary>
        public void UnassignWorker(TuanziAIController worker, string reason = null, string source = "Direct")
        {
            if (worker == null) return;

            RegisterWorker(worker);
            ReleaseWorkerFromAllZones(worker.GetInstanceID());

            if (!string.IsNullOrEmpty(reason))
            {
                worker.OnBuildingDemolished(reason);
                if (!ReferenceEquals(worker.AssignedBuilding, null))
                {
                    worker.SetProfession(TuanziProfessionId.Citizen, null, false);
                }
            }
            else
            {
                worker.SetProfession(TuanziProfessionId.Citizen, null, true, source);
            }
        }

        // ---------------------------------------------------------------------
        // IWorkforceService (M0_Core decoupled dual-track panel scheduling API)
        // ---------------------------------------------------------------------

        private float _lastWorkerRefreshTime = -100f;

        private void RefreshWorkersThrottled()
        {
            PruneDeadWorkers();
            float now = Time.realtimeSinceStartup;
            if (now - _lastWorkerRefreshTime < 1.0f) return;
            _lastWorkerRefreshTime = now;
            RefreshActiveWorkersList();
        }

        private static bool IsAssignedToBuilding(TuanziAIController w, ITownBuilding b)
        {
            if (w == null || !TownBuildingRegistry.IsAlive(b)) return false;
            var a = w.AssignedBuilding;
            if (ReferenceEquals(a, null) || !TownBuildingRegistry.IsAlive(a)) return false;
            return ReferenceEquals(a, b) || a.InstanceId == b.InstanceId;
        }

        public int TotalWorkerCount
        {
            get
            {
                RefreshWorkersThrottled();
                return _workers.Count;
            }
        }

        public void GetAllWorkers(List<ITownWorkerInfo> results)
        {
            if (results == null) return;
            results.Clear();
            RefreshWorkersThrottled();
            foreach (var worker in _workers)
            {
                if (worker != null) results.Add(worker);
            }
        }

        public void GetWorkersAtBuilding(ITownBuilding building, List<ITownWorkerInfo> results)
        {
            if (results == null) return;
            results.Clear();
            RefreshWorkersThrottled();
            for (int i = 0; i < _workers.Count; i++)
            {
                var w = _workers[i];
                if (IsAssignedToBuilding(w, building)) results.Add(w);
            }
        }

        public int GetAssignedWorkerCount(ITownBuilding building)
        {
            RefreshWorkersThrottled();
            int n = 0;
            for (int i = 0; i < _workers.Count; i++)
            {
                if (IsAssignedToBuilding(_workers[i], building)) n++;
            }
            return n;
        }

        public int GetActiveWorkingCount(ITownBuilding building)
        {
            RefreshWorkersThrottled();
            int n = 0;
            for (int i = 0; i < _workers.Count; i++)
            {
                var w = _workers[i];
                if (IsAssignedToBuilding(w, building) && w.IsActivelyWorking) n++;
            }
            return n;
        }

        public bool TryAssignNextAvailableWorker(
            ITownBuilding building,
            bool allowReassignFromOtherBuilding,
            int maxSlots,
            out ITownWorkerInfo assignedWorker,
            out string failReason)
        {
            assignedWorker = null;
            failReason = null;

            if (!TownBuildingRegistry.IsAlive(building))
            {
                failReason = "建筑不可用";
                return false;
            }

            int count = GetAssignedWorkerCount(building);
            if (maxSlots > 0 && count >= maxSlots)
            {
                failReason = $"岗位已满 ({count}/{maxSlots})";
                return false;
            }

            Vector3 entrance = building.EntranceWorldPosition;
            TuanziAIController best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < _workers.Count; i++)
            {
                var w = _workers[i];
                if (w == null || w.CurrentState == TuanziAIState.GrabbedInterrupted) continue;
                if (IsAssignedToBuilding(w, building)) continue;
                if (!ReferenceEquals(w.AssignedBuilding, null) && TownBuildingRegistry.IsAlive(w.AssignedBuilding)) continue;

                float dx = w.transform.position.x - entrance.x;
                float dz = w.transform.position.z - entrance.z;
                float score = dx * dx + dz * dz;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = w;
                }
            }

            if (best == null && allowReassignFromOtherBuilding)
            {
                for (int i = 0; i < _workers.Count; i++)
                {
                    var w = _workers[i];
                    if (w == null || w.CurrentState == TuanziAIState.GrabbedInterrupted) continue;
                    if (IsAssignedToBuilding(w, building)) continue;
                    var a = w.AssignedBuilding;
                    if (ReferenceEquals(a, null) || !TownBuildingRegistry.IsAlive(a)) continue;

                    int otherCount = GetAssignedWorkerCount(a);
                    float dx = w.transform.position.x - entrance.x;
                    float dz = w.transform.position.z - entrance.z;
                    // Prefer taking from crowded buildings (count > 1), then nearest.
                    float score = (otherCount > 1 ? 0f : 100000f) + dx * dx + dz * dz;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        best = w;
                    }
                }
            }

            if (best == null)
            {
                failReason = allowReassignFromOtherBuilding ? "没有可调派的团子" : "没有空闲团子，可点「从他岗调派」或招募新团子";
                return false;
            }

            AssignWorkerToBuilding(best, building, true, "Panel");
            assignedWorker = best;
            return true;
        }

        public bool TryUnassignOneWorker(ITownBuilding building, out ITownWorkerInfo unassignedWorker, out string failReason)
        {
            unassignedWorker = null;
            failReason = null;
            RefreshWorkersThrottled();

            TuanziAIController pick = null;
            for (int i = _workers.Count - 1; i >= 0; i--)
            {
                var w = _workers[i];
                if (!IsAssignedToBuilding(w, building)) continue;
                if (w.CurrentState == TuanziAIState.GrabbedInterrupted) continue;
                // Prefer removing a worker that is not actively working (stuck / walking / resting).
                if (pick == null || (pick.IsActivelyWorking && !w.IsActivelyWorking)) pick = w;
            }

            if (pick == null)
            {
                failReason = "该建筑没有在岗团子";
                return false;
            }

            UnassignWorker(pick, null, "Panel");
            unassignedWorker = pick;
            return true;
        }

        public bool TryAssignSpecificWorker(ITownWorkerInfo worker, ITownBuilding building, int maxSlots, out string failReason)
        {
            failReason = null;
            var w = worker as TuanziAIController;
            if (w == null || !TownBuildingRegistry.IsAlive(building))
            {
                failReason = "团子或建筑不可用";
                return false;
            }

            if (!IsAssignedToBuilding(w, building))
            {
                int count = GetAssignedWorkerCount(building);
                if (maxSlots > 0 && count >= maxSlots)
                {
                    failReason = $"岗位已满 ({count}/{maxSlots})";
                    return false;
                }
            }

            AssignWorkerToBuilding(w, building, true, "Panel");
            return true;
        }

        public bool TryUnassignSpecificWorker(ITownWorkerInfo worker, out string failReason)
        {
            failReason = null;
            var w = worker as TuanziAIController;
            if (w == null)
            {
                failReason = "团子不可用";
                return false;
            }

            UnassignWorker(w, null, "Panel");
            return true;
        }

        public void RallyAndCheerAllWorkers(ITownBuilding plazaBuilding)
        {
            RestoreAllNeedsFull();
        }

        /// <summary>Triggers playful slack-sleep across all active Tuanzi workers.</summary>
        public void TriggerAllSlackSleep()
        {
            RefreshActiveWorkersList();
            for (int i = 0; i < _workers.Count; i++)
            {
                if (_workers[i] != null)
                {
                    _workers[i].ForceSlackSleep();
                }
            }
        }

        /// <summary>Restores needs and cheers up all active Tuanzi workers.</summary>
        public void RestoreAllNeedsFull()
        {
            RefreshActiveWorkersList();
            for (int i = 0; i < _workers.Count; i++)
            {
                if (_workers[i] != null)
                {
                    _workers[i].CheerUpAndRestoreNeeds();
                }
            }
        }

        private void OnTownBuildingRegistered(ITownBuilding building)
        {
            if (!TownBuildingRegistry.IsAlive(building)) return;
            EnsureAndSyncRecord(building);
        }

        private void OnTownBuildingUnregistered(ITownBuilding building)
        {
            if (ReferenceEquals(building, null)) return;

            BuildingRecord matched = FindRecordForBuilding(building);
            if (matched != null)
            {
                RemoveAndCleanupRecord(matched, notifyWorkers: true);
            }
        }

        private void OnBuildingPlaced(BuildingPlacedEvent evt)
        {
            if (evt.BuildingObject != null)
            {
                var building = evt.BuildingObject.GetComponent<ITownBuilding>();
                if (TownBuildingRegistry.IsAlive(building))
                {
                    var record = EnsureAndSyncRecord(building);
                    if (record != null)
                    {
                        record.LastPrimaryCell = evt.PrimaryCell;
                    }
                    return;
                }
            }

            SyncAllBuildingsInternal(pruneOrphans: _hasStarted);
        }

        private void OnBuildingConstructionCompleted(BuildingConstructionCompletedEvent evt)
        {
            BuildingRecord record = ResolveRecordFromEvent(evt.BuildingObject, evt.BuildingId, evt.PrimaryCell);
            if (record == null) return;

            record.LastPrimaryCell = evt.PrimaryCell;
            if (record.DropZone != null)
            {
                record.DropZone.SyncFromBuilding();
            }

            TuanziProfessionId completedProfession = TuanziProfessionCatalogSO.ResolveProfessionForBuilding(evt.BuildingId, true);
            RefreshActiveWorkersList();

            for (int i = 0; i < _workers.Count; i++)
            {
                var worker = _workers[i];
                if (!IsWorkerAssignedTo(worker, record)) continue;

                if (worker.CurrentProfession != completedProfession)
                {
                    worker.SetProfession(completedProfession, record.Building, true);
                }
                worker.OnBuildingUpdatedOrRelocated();
            }
        }

        private void OnBuildingRelocated(BuildingRelocatedEvent evt)
        {
            BuildingRecord record = ResolveRecordFromEvent(evt.BuildingObject, evt.BuildingId, evt.OldCell);
            if (record == null)
            {
                record = FindRecordByIdAndCell(evt.BuildingId, evt.NewCell);
            }
            if (record == null) return;

            record.LastPrimaryCell = evt.NewCell;
            if (record.DropZone != null)
            {
                record.DropZone.SyncFromBuilding();
            }

            RefreshActiveWorkersList();
            for (int i = 0; i < _workers.Count; i++)
            {
                var worker = _workers[i];
                if (IsWorkerAssignedTo(worker, record))
                {
                    worker.OnBuildingUpdatedOrRelocated();
                }
            }
        }

        private void OnBuildingDemolished(BuildingDemolishedEvent evt)
        {
            _scratchKeys.Clear();
            foreach (var kv in _buildingRecords)
            {
                var rec = kv.Value;
                if (rec == null)
                {
                    _scratchKeys.Add(kv.Key);
                    continue;
                }

                bool matchesEvt = string.Equals(rec.BuildingId, evt.BuildingId, StringComparison.Ordinal) &&
                                  rec.LastPrimaryCell == evt.PrimaryCell;
                if (!TownBuildingRegistry.IsAlive(rec.Building) || matchesEvt)
                {
                    _scratchKeys.Add(kv.Key);
                }
            }

            for (int i = 0; i < _scratchKeys.Count; i++)
            {
                if (_buildingRecords.TryGetValue(_scratchKeys[i], out var rec))
                {
                    RemoveAndCleanupRecord(rec, notifyWorkers: true);
                }
            }

            // Also notify any worker whose AssignedBuilding became a destroyed Unity object
            // or still matches the demolished event without an active BuildingRecord.
            RefreshActiveWorkersList();
            for (int i = 0; i < _workers.Count; i++)
            {
                var worker = _workers[i];
                if (worker == null) continue;

                var assigned = worker.AssignedBuilding;
                if (ReferenceEquals(assigned, null)) continue;

                bool deadObject = assigned is UnityEngine.Object uo && uo == null;
                bool matchesLive = !deadObject &&
                                   string.Equals(assigned.BuildingId, evt.BuildingId, StringComparison.Ordinal) &&
                                   assigned.PrimaryCell == evt.PrimaryCell;

                if (deadObject || matchesLive)
                {
                    NotifyWorkerBuildingDemolishedOnce(worker, assigned);
                }
            }
        }

        private void OnRoadNetworkChanged(RoadNetworkChangedEvent evt)
        {
            NotifyAllWorkersNavMeshUpdated();
        }

        private void OnNavMeshUpdated(NavMeshUpdatedEvent evt)
        {
            foreach (var kv in _buildingRecords)
            {
                BuildingRecord rec = kv.Value;
                if (rec != null && rec.DropZone != null && TownBuildingRegistry.IsAlive(rec.Building))
                {
                    rec.DropZone.SyncFromBuilding();
                }
            }

            NotifyAllWorkersNavMeshUpdated();
        }

        private void NotifyAllWorkersNavMeshUpdated()
        {
            RefreshActiveWorkersList();
            for (int i = 0; i < _workers.Count; i++)
            {
                if (_workers[i] != null)
                {
                    _workers[i].OnNavMeshUpdated();
                }
            }
        }

        private BuildingRecord EnsureAndSyncRecord(ITownBuilding building)
        {
            if (!TownBuildingRegistry.IsAlive(building)) return null;

            if (!_buildingRecords.TryGetValue(building.InstanceId, out var record) || record == null)
            {
                record = new BuildingRecord
                {
                    Building = building,
                    InstanceId = building.InstanceId,
                    BuildingId = building.BuildingId,
                    LastPrimaryCell = building.PrimaryCell
                };
                _buildingRecords[building.InstanceId] = record;
            }
            else
            {
                record.Building = building;
                record.InstanceId = building.InstanceId;
                record.BuildingId = building.BuildingId;
                record.LastPrimaryCell = building.PrimaryCell;
            }

            if (record.DropZone == null)
            {
                var existingZone = FindExistingDropZone(building.InstanceId);
                record.DropZone = existingZone != null ? existingZone : CreateDropZoneForBuilding(building);
            }

            record.DropZone.Initialize(building, dropZoneRingMaterial);
            return record;
        }

        private BuildingDropZone CreateDropZoneForBuilding(ITownBuilding building)
        {
            EnsureContainer();
            var go = new GameObject($"DropZone_{building.BuildingId}_{building.InstanceId}");
            go.transform.SetParent(dropZonesContainer, false);
            return go.AddComponent<BuildingDropZone>();
        }

        private BuildingDropZone FindExistingDropZone(int buildingInstanceId)
        {
            if (dropZonesContainer == null) return null;
            var zones = dropZonesContainer.GetComponentsInChildren<BuildingDropZone>(true);
            for (int i = 0; i < zones.Length; i++)
            {
                if (zones[i] != null && zones[i].gameObject.activeInHierarchy && zones[i].BuildingInstanceId == buildingInstanceId)
                {
                    return zones[i];
                }
            }
            return null;
        }

        private void PruneOrphanedDropZones()
        {
            if (dropZonesContainer == null) return;
            var zones = dropZonesContainer.GetComponentsInChildren<BuildingDropZone>(true);
            for (int i = 0; i < zones.Length; i++)
            {
                var zone = zones[i];
                if (zone == null) continue;
                bool isTracked = _buildingRecords.TryGetValue(zone.BuildingInstanceId, out var rec) && rec.DropZone == zone;
                if (!isTracked)
                {
                    GrabDropZoneRegistry.Unregister(zone);
                    TuanziAIInternalUtil.DestroySafe(zone.gameObject);
                }
            }
        }

        private void RemoveAndCleanupRecord(BuildingRecord record, bool notifyWorkers)
        {
            if (record == null) return;

            _buildingRecords.Remove(record.InstanceId);

            if (notifyWorkers)
            {
                RefreshActiveWorkersList();
                for (int i = 0; i < _workers.Count; i++)
                {
                    var worker = _workers[i];
                    if (IsWorkerAssignedTo(worker, record))
                    {
                        NotifyWorkerBuildingDemolishedOnce(worker, record.Building);
                    }
                }
            }

            if (record.DropZone != null)
            {
                record.DropZone.ClearWorkSlots();
                GrabDropZoneRegistry.Unregister(record.DropZone);
                record.DropZone.gameObject.SetActive(false);
                TuanziAIInternalUtil.DestroySafe(record.DropZone.gameObject);
                record.DropZone = null;
            }
        }

        private void NotifyWorkerBuildingDemolishedOnce(TuanziAIController worker, ITownBuilding demolishedBuilding)
        {
            if (worker == null) return;
            int workerId = worker.GetInstanceID();

            if (!ReferenceEquals(demolishedBuilding, null) &&
                _lastDemolishedBuildingByWorker.TryGetValue(workerId, out var lastNotified) &&
                ReferenceEquals(lastNotified, demolishedBuilding))
            {
                return;
            }

            _lastDemolishedBuildingByWorker[workerId] = demolishedBuilding;
            worker.OnBuildingDemolished(DefaultDemolishReason);
        }

        private BuildingRecord ResolveRecordFromEvent(GameObject buildingObj, string buildingId, Vector2Int cell)
        {
            if (buildingObj != null)
            {
                var b = buildingObj.GetComponent<ITownBuilding>();
                if (TownBuildingRegistry.IsAlive(b))
                {
                    return EnsureAndSyncRecord(b);
                }
            }

            return FindRecordByIdAndCell(buildingId, cell);
        }

        private BuildingRecord FindRecordForBuilding(ITownBuilding building)
        {
            if (TownBuildingRegistry.IsAlive(building) && _buildingRecords.TryGetValue(building.InstanceId, out var direct))
            {
                return direct;
            }

            foreach (var kv in _buildingRecords)
            {
                BuildingRecord rec = kv.Value;
                if (rec != null && ReferenceEquals(rec.Building, building))
                {
                    return rec;
                }
            }

            return null;
        }

        private BuildingRecord FindRecordByIdAndCell(string buildingId, Vector2Int cell)
        {
            foreach (var kv in _buildingRecords)
            {
                var rec = kv.Value;
                if (rec != null &&
                    string.Equals(rec.BuildingId, buildingId, StringComparison.Ordinal) &&
                    rec.LastPrimaryCell == cell)
                {
                    return rec;
                }
            }
            return null;
        }

        private void ReleaseWorkerFromAllZones(int workerInstanceId)
        {
            foreach (var kv in _buildingRecords)
            {
                BuildingRecord rec = kv.Value;
                if (rec != null && rec.DropZone != null)
                {
                    rec.DropZone.ReleaseWorkSlot(workerInstanceId);
                }
            }
        }

        private void RefreshActiveWorkersList()
        {
            PruneDeadWorkers();
            var sceneWorkers = FindObjectsOfType<TuanziAIController>();
            for (int i = 0; i < sceneWorkers.Length; i++)
            {
                var w = sceneWorkers[i];
                if (w != null && !w.IsTemporaryVisitor && w.enabled && !_workers.Contains(w))
                {
                    _workers.Add(w);
                }
            }
        }

        private void PruneDeadWorkers()
        {
            for (int i = _workers.Count - 1; i >= 0; i--)
            {
                if (_workers[i] == null || _workers[i].IsTemporaryVisitor)
                {
                    _workers.RemoveAt(i);
                }
            }
        }

        private void EnsureContainer()
        {
            if (dropZonesContainer != null) return;

            var existing = transform.Find("BuildingDropZones");
            if (existing != null)
            {
                dropZonesContainer = existing;
                return;
            }

            var go = new GameObject("BuildingDropZones");
            go.transform.SetParent(transform, false);
            dropZonesContainer = go.transform;
        }

        private static bool IsWorkerAssignedTo(TuanziAIController worker, BuildingRecord record)
        {
            if (worker == null || record == null) return false;
            var assigned = worker.AssignedBuilding;
            if (ReferenceEquals(assigned, null)) return false;
            if (ReferenceEquals(assigned, record.Building)) return true;
            if (!TownBuildingRegistry.IsAlive(assigned)) return false;
            return assigned.InstanceId == record.InstanceId;
        }
    }
}
