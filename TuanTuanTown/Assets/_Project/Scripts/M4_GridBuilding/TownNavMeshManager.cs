using System.Diagnostics;
using TuanTuanTown.Core;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace TuanTuanTown.GridBuilding
{
    /// <summary>
    /// Manages incremental tiled NavMesh updates on the town ground when buildings,
    /// roads, or blocking decorations are placed, relocated, or demolished.
    /// </summary>
    [DisallowMultipleComponent]
    public class TownNavMeshManager : MonoBehaviour
    {
        [SerializeField] private NavMeshSurface navMeshSurface;
        [SerializeField] private GridBuildingConfigSO config;

        private bool _dirty;
        private AsyncOperation _activeAsyncUpdate;
        private NavMeshData _activeUpdateData;
        private NavMeshData _ownedNavMeshData;
        private bool _runtimeNavMeshAdopted;
        private readonly Stopwatch _asyncStopwatch = new Stopwatch();
        private bool _initialized;
        private readonly NavMeshModifierVolume[] _lockedVolumes = new NavMeshModifierVolume[4];

        public NavMeshSurface Surface => navMeshSurface;
        public int RebuildCount { get; private set; }
        public float LastRebuildDurationMs { get; private set; }
        public bool IsUpdating => _activeAsyncUpdate != null && !_activeAsyncUpdate.isDone;

        public void Initialize(NavMeshSurface surface, GridBuildingConfigSO cfg)
        {
            if (surface != null) navMeshSurface = surface;
            config = cfg;
            EnsureSurfaceConfigured();
        }

        private void Awake()
        {
            EnsureSurfaceConfigured();
        }

        private void OnDisable()
        {
            // Requeue an interrupted build so a re-enabled manager still catches up.
            if (IsUpdating) _dirty = true;
            CancelActiveUpdate();
        }

        private void OnDestroy()
        {
            CancelActiveUpdate();
            _dirty = false;
            ReleaseOwnedNavMeshData();
        }

        public void EnsureSurfaceConfigured()
        {
            if (navMeshSurface == null)
            {
                navMeshSurface = GetComponent<NavMeshSurface>();
                if (navMeshSurface == null) navMeshSurface = gameObject.AddComponent<NavMeshSurface>();
            }

            if (_ownedNavMeshData != null && !ReferenceEquals(navMeshSurface.navMeshData, _ownedNavMeshData))
                ReleaseOwnedNavMeshData();

            navMeshSurface.agentTypeID = 0;
            navMeshSurface.collectObjects = CollectObjects.Volume;
            navMeshSurface.center = new Vector3(0f, 1.0f, 0f);
            Vector3 size = config != null ? config.navBoundsSize : Vector3.zero;
            navMeshSurface.size = size.x > 0f && size.y > 0f && size.z > 0f ? size : new Vector3(64f, 8f, 64f);
            if (config != null && config.HasZoneTiers)
            {
                Vector3 center = config.gridOrigin + new Vector3(config.primaryGridWidth * GridConstants.PrimaryCellSize * 0.5f,
                    1f, config.primaryGridHeight * GridConstants.PrimaryCellSize * 0.5f);
                navMeshSurface.center = Quaternion.Inverse(navMeshSurface.transform.rotation) * (center - navMeshSurface.transform.position);
            }
            navMeshSurface.layerMask = ~0;
            navMeshSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            navMeshSurface.defaultArea = GridConstants.WalkableAreaIndex;
            navMeshSurface.ignoreNavMeshAgent = true;
            navMeshSurface.ignoreNavMeshObstacle = true;
            navMeshSurface.overrideTileSize = true;
            navMeshSurface.tileSize = config != null ? Mathf.Clamp(config.navTileSize, 16, 256) : 48;
            navMeshSurface.overrideVoxelSize = true;
            navMeshSurface.voxelSize = config != null ? Mathf.Clamp(config.navVoxelSize, 0.06f, 0.4f) : 0.14f;
            navMeshSurface.minRegionArea = 0.4f;

            float walkCost = config != null ? Mathf.Max(1.0f, config.walkableAreaCost) : 2.8f;
            float roadCost = config != null ? Mathf.Max(1.0f, config.roadAreaCost) : 1.0f;
            NavMesh.SetAreaCost(GridConstants.WalkableAreaIndex, walkCost);
            NavMesh.SetAreaCost(GridConstants.RoadAreaIndex, roadCost);
            _initialized = true;
            AdoptBakedNavMeshDataForRuntime();
        }

        internal void SetUnlockedWorldBounds(Vector2 min, Vector2 max, bool hasLockedZones)
        {
            if (!hasLockedZones)
            {
                foreach (var volume in _lockedVolumes)
                {
                    if (volume != null) volume.enabled = false;
                }
                return;
            }

            var surface = navMeshSurface.transform;
            Vector3 center = surface.position + surface.rotation * navMeshSurface.center;
            Vector3 halfSize = navMeshSurface.size * 0.5f;
            float left = center.x - halfSize.x;
            float right = center.x + halfSize.x;
            float bottom = center.z - halfSize.z;
            float top = center.z + halfSize.z;

            SetLockedVolume(0, "North", left, max.y, right, top, center.y);
            SetLockedVolume(1, "South", left, bottom, right, min.y, center.y);
            SetLockedVolume(2, "East", max.x, min.y, right, max.y, center.y);
            SetLockedVolume(3, "West", left, min.y, min.x, max.y, center.y);
        }

        private void SetLockedVolume(int index, string side, float minX, float minZ, float maxX, float maxZ, float centerY)
        {
            var volume = _lockedVolumes[index];
            if (volume == null)
            {
                var go = new GameObject($"LockedZone_{side}");
                go.transform.SetParent(transform, false);
                volume = go.AddComponent<NavMeshModifierVolume>();
                volume.area = GridConstants.NotWalkableAreaIndex;
                volume.center = Vector3.zero;
                _lockedVolumes[index] = volume;
            }

            volume.transform.SetPositionAndRotation(new Vector3((minX + maxX) * 0.5f, centerY, (minZ + maxZ) * 0.5f), Quaternion.identity);
            Vector3 scale = volume.transform.lossyScale;
            float width = maxX - minX;
            float depth = maxZ - minZ;
            volume.size = new Vector3(width / Mathf.Abs(scale.x), navMeshSurface.size.y / Mathf.Abs(scale.y), depth / Mathf.Abs(scale.z));
            volume.enabled = width > 0f && depth > 0f;
        }

        public void RequestIncrementalUpdate()
        {
            if (!_initialized) EnsureSurfaceConfigured();
            // Keep this pending while an async pass runs so LateUpdate follows up with the latest geometry.
            _dirty = true;
        }

        public void ForceRebuildImmediate()
        {
            EnsureSurfaceConfigured();
            _dirty = false;
            CancelActiveUpdate();
            ReleaseOwnedNavMeshData();

            var sw = Stopwatch.StartNew();
            Physics.SyncTransforms();
            navMeshSurface.BuildNavMesh();
            sw.Stop();
            if (Application.isPlaying && config != null && config.HasZoneTiers)
                _ownedNavMeshData = navMeshSurface.navMeshData;

            RebuildCount++;
            LastRebuildDurationMs = (float)sw.Elapsed.TotalMilliseconds;
            EventBus.Publish(new NavMeshUpdatedEvent(RebuildCount, LastRebuildDurationMs));
        }

        private void LateUpdate()
        {
            if (_activeAsyncUpdate != null)
            {
                if (_activeAsyncUpdate.isDone)
                {
                    _asyncStopwatch.Stop();
                    RebuildCount++;
                    LastRebuildDurationMs = (float)_asyncStopwatch.Elapsed.TotalMilliseconds;
                    _activeAsyncUpdate = null;
                    _activeUpdateData = null;
                    EventBus.Publish(new NavMeshUpdatedEvent(RebuildCount, LastRebuildDurationMs));
                }
                else
                {
                    return;
                }
            }

            if (!_dirty || navMeshSurface == null) return;
            _dirty = false;

            if (navMeshSurface.navMeshData == null)
            {
                ForceRebuildImmediate();
                return;
            }

            NavMesh.SetAreaCost(GridConstants.WalkableAreaIndex, config != null ? Mathf.Max(1.0f, config.walkableAreaCost) : 2.8f);
            NavMesh.SetAreaCost(GridConstants.RoadAreaIndex, config != null ? Mathf.Max(1.0f, config.roadAreaCost) : 1.0f);
            _activeUpdateData = navMeshSurface.navMeshData;
            _asyncStopwatch.Restart();
            Physics.SyncTransforms();
            _activeAsyncUpdate = navMeshSurface.UpdateNavMesh(_activeUpdateData);
        }

        private void AdoptBakedNavMeshDataForRuntime()
        {
            if (_runtimeNavMeshAdopted || !Application.isPlaying || config == null || !config.HasZoneTiers || navMeshSurface == null)
                return;

            var source = navMeshSurface.navMeshData;
            _runtimeNavMeshAdopted = true;
            if (source == null || ReferenceEquals(source, _ownedNavMeshData)) return;

            CancelActiveUpdate();
            var runtimeData = UnityEngine.Object.Instantiate(source);
            if (runtimeData == null)
            {
                UnityEngine.Debug.LogError("TownNavMeshManager could not duplicate the baked NavMeshData for runtime use.", this);
                return;
            }

            runtimeData.name = source.name + " (Runtime)";
            ReleaseOwnedNavMeshData();
            navMeshSurface.RemoveData();
            navMeshSurface.navMeshData = runtimeData;
            _ownedNavMeshData = runtimeData;
            if (navMeshSurface.isActiveAndEnabled) navMeshSurface.AddData();
        }

        private void ReleaseOwnedNavMeshData()
        {
            if (_ownedNavMeshData == null) return;

            CancelActiveUpdate();
            var data = _ownedNavMeshData;
            _ownedNavMeshData = null;
            if (navMeshSurface != null && ReferenceEquals(navMeshSurface.navMeshData, data))
            {
                navMeshSurface.RemoveData();
                navMeshSurface.navMeshData = null;
            }
            if (Application.isPlaying) Destroy(data);
            else DestroyImmediate(data);
        }

        private void CancelActiveUpdate()
        {
            if (_activeAsyncUpdate == null) return;
            if (IsUpdating && _activeUpdateData != null)
                NavMeshBuilder.Cancel(_activeUpdateData);
            _activeAsyncUpdate = null;
            _activeUpdateData = null;
            _asyncStopwatch.Reset();
        }
    }
}
