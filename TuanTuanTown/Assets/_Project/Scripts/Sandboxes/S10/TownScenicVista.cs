using System;
using TuanTuanTown.Core;
using TuanTuanTown.GridBuilding;
using UnityEngine;

namespace TuanTuanTown.Sandbox.S10
{
    /// <summary>
    /// Animates distant countryside windmills and drifting clouds, and automatically hides
    /// decorative small earthen mounds inside expansion zones whenever the player builds over them.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TownScenicVista : MonoBehaviour
    {
        [SerializeField] private Transform[] windmillBlades = Array.Empty<Transform>();
        [SerializeField] private Transform[] driftingClouds = Array.Empty<Transform>();
        [SerializeField] private GameObject[] clearableMounds = Array.Empty<GameObject>();
        [SerializeField] private Vector2[] moundWorldCenters = Array.Empty<Vector2>();
        [SerializeField] private float[] moundRadii = Array.Empty<float>();
        [SerializeField] private ParticleSystem[] waterfallMists = Array.Empty<ParticleSystem>();

        [SerializeField] private Transform[] balloons = Array.Empty<Transform>();
        [SerializeField] private GameObject[] meadowGroves = Array.Empty<GameObject>();
        private Vector3[] _origins;
        private float _flightTime;

        public void ConfigureCountryside(Transform[] blades, Transform[] parade, GameObject[] groves)
        {
            windmillBlades = blades;
            balloons = parade;
            meadowGroves = groves;
            _origins = null;
        }

        private void OnMapBoundsChanged(MapBoundsChangedEvent evt) => ShowLockedGroves(evt.UnlockedTier);

        private void ShowLockedGroves(int tier)
        {
            for (int i = 0; i < meadowGroves.Length; i++)
                if (meadowGroves[i] != null) meadowGroves[i].SetActive(tier < i + 2);
        }

        private GridBuildingController _grid;
        private bool _eventsBound;

        public int WindmillCount => windmillBlades != null ? windmillBlades.Length : 0;
        public int CloudCount => driftingClouds != null ? driftingClouds.Length : 0;
        public int ClearableMoundCount => clearableMounds != null ? clearableMounds.Length : 0;

        public void Configure(
            Transform[] blades,
            Transform[] clouds,
            GameObject[] mounds,
            Vector2[] centers,
            float[] radii,
            ParticleSystem[] mists)
        {
            windmillBlades = blades ?? Array.Empty<Transform>();
            driftingClouds = clouds ?? Array.Empty<Transform>();
            clearableMounds = mounds ?? Array.Empty<GameObject>();
            moundWorldCenters = centers ?? Array.Empty<Vector2>();
            moundRadii = radii ?? Array.Empty<float>();
            waterfallMists = mists ?? Array.Empty<ParticleSystem>();
        }

        public void BindToGrid(GridBuildingController grid)
        {
            _grid = grid;
            BindEvents();
            RefreshClearableMounds(grid);
        }

        private void OnEnable()
        {
            BindEvents();
            if (waterfallMists != null)
            {
                for (int i = 0; i < waterfallMists.Length; i++)
                {
                    if (waterfallMists[i] != null && !waterfallMists[i].isPlaying)
                    {
                        waterfallMists[i].Play();
                    }
                }
            }
        }

        private void OnDisable()
        {
            UnbindEvents();
        }

        private void BindEvents()
        {
            if (_eventsBound) return;
            _eventsBound = true;
            EventBus.Subscribe<MapBoundsChangedEvent>(OnMapBoundsChanged);
            EventBus.Subscribe<BuildingPlacedEvent>(OnBuildingPlaced);
            EventBus.Subscribe<BuildingDemolishedEvent>(OnBuildingDemolished);
            EventBus.Subscribe<BuildingRelocatedEvent>(OnBuildingRelocated);
            EventBus.Subscribe<RoadNetworkChangedEvent>(OnRoadChanged);
            EventBus.Subscribe<GameRestoredEvent>(OnGameRestored);
        }

        private void UnbindEvents()
        {
            if (!_eventsBound) return;
            _eventsBound = false;
            EventBus.Unsubscribe<MapBoundsChangedEvent>(OnMapBoundsChanged);
            EventBus.Unsubscribe<BuildingPlacedEvent>(OnBuildingPlaced);
            EventBus.Unsubscribe<BuildingDemolishedEvent>(OnBuildingDemolished);
            EventBus.Unsubscribe<BuildingRelocatedEvent>(OnBuildingRelocated);
            EventBus.Unsubscribe<RoadNetworkChangedEvent>(OnRoadChanged);
            EventBus.Unsubscribe<GameRestoredEvent>(OnGameRestored);
        }

        private void OnBuildingPlaced(BuildingPlacedEvent evt) => RefreshClearableMounds(_grid);
        private void OnBuildingDemolished(BuildingDemolishedEvent evt) => RefreshClearableMounds(_grid);
        private void OnBuildingRelocated(BuildingRelocatedEvent evt) => RefreshClearableMounds(_grid);
        private void OnRoadChanged(RoadNetworkChangedEvent evt) => RefreshClearableMounds(_grid);
        private void OnGameRestored(GameRestoredEvent evt)
        {
            if (evt.Success) RefreshClearableMounds(_grid);
        }

        public void RefreshClearableMounds(GridBuildingController grid)
        {
            if (grid != null) _grid = grid;
            if (_grid != null) ShowLockedGroves(_grid.UnlockedTier);
            if (clearableMounds == null || clearableMounds.Length == 0) return;

            for (int i = 0; i < clearableMounds.Length; i++)
            {
                GameObject mound = clearableMounds[i];
                if (mound == null) continue;
                if (_grid == null || i >= moundWorldCenters.Length || i >= moundRadii.Length)
                {
                    mound.SetActive(true);
                    continue;
                }

                Vector2 center = moundWorldCenters[i];
                float radius = Mathf.Max(1.0f, moundRadii[i]);
                bool blocked = false;

                foreach (var b in _grid.GetAllBuildings())
                {
                    if (b == null || b.IsHiddenForRelocation) continue;
                    Vector3 bCenter = b.WorldCenter;
                    Vector3 bHalf = b.WorldFootprintSize * 0.5f;
                    float dx = Mathf.Max(0f, Mathf.Abs(center.x - bCenter.x) - bHalf.x);
                    float dz = Mathf.Max(0f, Mathf.Abs(center.y - bCenter.z) - bHalf.z);
                    if (dx * dx + dz * dz < radius * radius)
                    {
                        blocked = true;
                        break;
                    }
                }

                if (!blocked)
                {
                    foreach (var r in _grid.GetAllRoads())
                    {
                        if (r == null) continue;
                        Vector3 rp = r.transform.position;
                        float dx = Mathf.Max(0f, Mathf.Abs(center.x - rp.x) - 1.0f);
                        float dz = Mathf.Max(0f, Mathf.Abs(center.y - rp.z) - 1.0f);
                        if (dx * dx + dz * dz < radius * radius)
                        {
                            blocked = true;
                            break;
                        }
                    }
                }

                if (!blocked && _grid.GroundPaintController != null)
                {
                    var paint = _grid.GroundPaintController;
                    Vector2Int cell = _grid.Grid.WorldToPrimaryCell(new Vector3(center.x, 0f, center.y));
                    if (paint.GetCellMaterial(cell) == 11) // ShallowLagoon river overlaps mound
                    {
                        blocked = true;
                    }
                }

                if (mound.activeSelf == blocked)
                {
                    mound.SetActive(!blocked);
                }
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            var worldLoop = TownWorldLoopRegistry.Current;
            float windBoost = (worldLoop != null && worldLoop.CurrentWeather == WorldWeatherType.PlayfulWind) ? 2.15f : 1.0f;

            if (windmillBlades != null)
            {
                float deg = 24f * windBoost * dt;
                for (int i = 0; i < windmillBlades.Length; i++)
                {
                    if (windmillBlades[i] != null)
                    {
                        windmillBlades[i].Rotate(0f, 0f, deg, Space.Self);
                    }
                }
            }

            if (balloons.Length > 0)
            {
                if (_origins == null)
                {
                    _origins = new Vector3[balloons.Length];
                    for (int i = 0; i < balloons.Length; i++)
                        if (balloons[i] != null) _origins[i] = balloons[i].localPosition;
                }
                _flightTime += dt * windBoost;
                for (int i = 0; i < balloons.Length; i++)
                {
                    if (balloons[i] == null) continue;
                    float phase = i * 1.6f;
                    float bob = Mathf.Sin(phase + _flightTime * .21f);
                    balloons[i].localPosition = _origins[i] +
                        new Vector3(12 * Mathf.Sin(phase + _flightTime * .048f), 2 * bob, 0);
                    balloons[i].localRotation = Quaternion.Euler(0, _flightTime * 1.4f, bob * 2);
                }
            }

            if (driftingClouds != null)
            {
                float moveX = 2.6f * windBoost * dt;
                for (int i = 0; i < driftingClouds.Length; i++)
                {
                    Transform c = driftingClouds[i];
                    if (c == null) continue;
                    Vector3 pos = c.localPosition;
                    pos.x += moveX * (0.75f + (i % 3) * 0.22f);
                    if (pos.x > 340f) pos.x = -340f;
                    c.localPosition = pos;
                }
            }
        }
    }
}
