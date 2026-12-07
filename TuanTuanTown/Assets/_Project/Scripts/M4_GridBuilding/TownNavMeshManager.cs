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
        private readonly Stopwatch _asyncStopwatch = new Stopwatch();
        private bool _initialized;

        public NavMeshSurface Surface => navMeshSurface;
        public int RebuildCount { get; private set; }
        public float LastRebuildDurationMs { get; private set; }
        public bool IsUpdating => _activeAsyncUpdate != null && !_activeAsyncUpdate.isDone;

        public void Initialize(NavMeshSurface surface, GridBuildingConfigSO cfg)
        {
            if (surface != null) navMeshSurface = surface;
            if (cfg != null) config = cfg;
            EnsureSurfaceConfigured();
        }

        private void Awake()
        {
            EnsureSurfaceConfigured();
        }

        public void EnsureSurfaceConfigured()
        {
            if (navMeshSurface == null)
            {
                navMeshSurface = GetComponent<NavMeshSurface>();
                if (navMeshSurface == null) navMeshSurface = gameObject.AddComponent<NavMeshSurface>();
            }

            navMeshSurface.agentTypeID = 0;
            navMeshSurface.collectObjects = CollectObjects.Volume;
            navMeshSurface.center = new Vector3(0f, 1.0f, 0f);
            navMeshSurface.size = new Vector3(64f, 8f, 64f);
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
        }

        public void RequestIncrementalUpdate()
        {
            if (!_initialized) EnsureSurfaceConfigured();
            _dirty = true;
        }

        public void ForceRebuildImmediate()
        {
            EnsureSurfaceConfigured();
            _dirty = false;
            _activeAsyncUpdate = null;

            var sw = Stopwatch.StartNew();
            if (navMeshSurface.navMeshData == null)
            {
                navMeshSurface.BuildNavMesh();
            }
            else
            {
                // Ensure immediate synchronous update with fresh sources
                navMeshSurface.BuildNavMesh();
            }
            sw.Stop();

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
            _asyncStopwatch.Restart();
            _activeAsyncUpdate = navMeshSurface.UpdateNavMesh(navMeshSurface.navMeshData);
        }
    }
}
