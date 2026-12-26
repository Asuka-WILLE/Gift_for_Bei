using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    /// <summary>
    /// Computes all 12 Building Adjacency Synergies in real time, caches per-building bonuses
    /// for M6_EconomyProd & M5_TuanziAI (zero asmdef violations via BuildingSynergyRegistry),
    /// publishes BuildingSynergyActivatedEvent when new pairs form, and renders cute soft glowing
    /// golden-mint arc lines between partnered buildings during placement preview or inspection!
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BuildingSynergyController : MonoBehaviour, IBuildingSynergyService
    {
        private struct SynergyArcVisual
        {
            public LineRenderer Line;
            public GameObject Badge;
        }

        private GridBuildingController _grid;
        private readonly Dictionary<int, List<BuildingSynergyMatch>> _matchesByBuilding = new Dictionary<int, List<BuildingSynergyMatch>>();
        private readonly List<PlacedBuildingInstance> _buildingScratch = new List<PlacedBuildingInstance>(64);
        private readonly HashSet<string> _knownPairKeys = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<BuildingSynergyId> _activeTypes = new HashSet<BuildingSynergyId>();
        private readonly List<SynergyArcVisual> _arcPool = new List<SynergyArcVisual>(8);
        private Material _arcMat;
        private bool _initialized;
        private bool _dirty = true;
        private float _pulseTime;
        private int _activeVisualCount;
        private bool _isPreviewingVisuals;
        private float _activationHighlightTimer;
        private Vector3 _lastActivatedA, _lastActivatedB;

        public int ActiveSynergyPairCount { get; private set; }
        public int DistinctActiveSynergyTypeCount => _activeTypes.Count;
        public int VisibleArcLineCount => _activeVisualCount;

        public void Initialize(GridBuildingController grid)
        {
            _grid = grid;
            if (!_initialized)
            {
                _initialized = true;
                BuildingSynergyRegistry.Register(this);
                BindEvents();
            }
            MarkDirty();
            RebuildIfDirty();
        }

        private void OnEnable()
        {
            if (_initialized)
            {
                BuildingSynergyRegistry.Register(this);
                BindEvents();
            }
        }

        private void OnDisable()
        {
            UnbindEvents();
            BuildingSynergyRegistry.Unregister(this);
            HideAllArcs();
        }

        private void OnDestroy()
        {
            UnbindEvents();
            BuildingSynergyRegistry.Unregister(this);
            ClearArcPool();
            if (_arcMat != null)
            {
                if (Application.isPlaying) Destroy(_arcMat);
                else DestroyImmediate(_arcMat);
            }
        }

        private void BindEvents()
        {
            EventBus.Subscribe<BuildingPlacedEvent>(OnWorldLayoutChanged);
            EventBus.Subscribe<BuildingDemolishedEvent>(OnWorldLayoutChanged);
            EventBus.Subscribe<BuildingRelocatedEvent>(OnWorldLayoutChanged);
            EventBus.Subscribe<BuildingConstructionCompletedEvent>(OnWorldLayoutChanged);
            EventBus.Subscribe<DecorChangedEvent>(OnDecorChanged);
            EventBus.Subscribe<BuildingSelectedEvent>(OnBuildingSelected);
            EventBus.Subscribe<GameRestoredEvent>(OnGameRestored);
        }

        private void UnbindEvents()
        {
            EventBus.Unsubscribe<BuildingPlacedEvent>(OnWorldLayoutChanged);
            EventBus.Unsubscribe<BuildingDemolishedEvent>(OnWorldLayoutChanged);
            EventBus.Unsubscribe<BuildingRelocatedEvent>(OnWorldLayoutChanged);
            EventBus.Unsubscribe<BuildingConstructionCompletedEvent>(OnWorldLayoutChanged);
            EventBus.Unsubscribe<DecorChangedEvent>(OnDecorChanged);
            EventBus.Unsubscribe<BuildingSelectedEvent>(OnBuildingSelected);
            EventBus.Unsubscribe<GameRestoredEvent>(OnGameRestored);
        }

        private void OnWorldLayoutChanged<T>(T _) { MarkDirty(); RebuildIfDirty(); }
        private void OnDecorChanged(DecorChangedEvent _) { MarkDirty(); }
        private void OnGameRestored(GameRestoredEvent _) { _knownPairKeys.Clear(); MarkDirty(); RebuildIfDirty(); }

        private void OnBuildingSelected(BuildingSelectedEvent evt)
        {
            RebuildIfDirty();
            if (!_isPreviewingVisuals)
            {
                if (evt.Building != null) ShowArcsForBuilding(evt.Building);
                else HideAllArcs();
            }
        }

        public void MarkDirty() => _dirty = true;

        private void Update()
        {
            if (!_initialized) return;
            if (_dirty) RebuildIfDirty();

            if (_activationHighlightTimer > 0f)
            {
                _activationHighlightTimer -= Time.unscaledDeltaTime;
                if (_activationHighlightTimer <= 0f && !_isPreviewingVisuals)
                {
                    if (_grid != null && _grid.SelectedBuilding != null) ShowArcsForBuilding(_grid.SelectedBuilding);
                    else HideAllArcs();
                }
            }

            if (_activeVisualCount > 0)
            {
                _pulseTime += Time.unscaledDeltaTime * 4.0f;
                float glow = 0.65f + 0.35f * Mathf.Sin(_pulseTime);
                for (int i = 0; i < _activeVisualCount && i < _arcPool.Count; i++)
                {
                    var badge = _arcPool[i].Badge;
                    if (badge != null && badge.activeSelf)
                    {
                        float s = 0.36f + 0.08f * glow;
                        badge.transform.localScale = new Vector3(s, s, s);
                    }
                }
            }
        }

        public void RebuildIfDirty()
        {
            if (!_dirty || _grid == null) return;
            _dirty = false;

            _matchesByBuilding.Clear();
            _activeTypes.Clear();
            var newKeys = new HashSet<string>(StringComparer.Ordinal);
            _buildingScratch.Clear();
            foreach (var inst in _grid.GetAllBuildings()) _buildingScratch.Add(inst);
            var buildings = _buildingScratch;
            int pairCount = 0;

            for (int i = 0; i < buildings.Count; i++)
            {
                var a = buildings[i];
                if (!TownBuildingRegistry.IsAlive(a) || a.IsHiddenForRelocation) continue;

                // Building <-> Building synergies
                for (int j = i + 1; j < buildings.Count; j++)
                {
                    var b = buildings[j];
                    if (!TownBuildingRegistry.IsAlive(b) || b.IsHiddenForRelocation) continue;

                    float dist = XZDist(a.WorldCenter, b.WorldCenter);
                    for (int s = 0; s < BuildingSynergyCatalog.All.Length; s++)
                    {
                        var def = BuildingSynergyCatalog.All[s];
                        if (dist > def.MaxDistanceMeters) continue;

                        bool ab = def.MatchesA(a.BuildingId) && def.MatchesB(b.BuildingId);
                        bool ba = !ab && def.MatchesA(b.BuildingId) && def.MatchesB(a.BuildingId);
                        if (!ab && !ba) continue;

                        string pairKey = MakePairKey(def.Code, a.InstanceId, b.InstanceId);
                        if (!newKeys.Add(pairKey)) continue;

                        pairCount++;
                        _activeTypes.Add(def.Id);
                        AddMatch(a.InstanceId, def, b.DisplayName, b.InstanceId, b.WorldCenter, false, dist);
                        AddMatch(b.InstanceId, def, a.DisplayName, a.InstanceId, a.WorldCenter, false, dist);

                        if (!_knownPairKeys.Contains(pairKey))
                        {
                            _lastActivatedA = a.WorldCenter;
                            _lastActivatedB = b.WorldCenter;
                            _activationHighlightTimer = 3.2f;
                            EventBus.Publish(new BuildingSynergyActivatedEvent(
                                a.BuildingId, b.BuildingId, def.Code, def.Title, def.BonusSummary, a.WorldCenter, b.WorldCenter));
                        }
                    }
                }

                // Building <-> Decor synergies (e.g., HealingLivable)
                foreach (var decor in _grid.GetAllDecorations())
                {
                    if (decor == null || decor.Definition == null) continue;
                    string decorId = decor.Definition.decorId;
                    Vector3 dPos = decor.transform.position;
                    float dist = XZDist(a.WorldCenter, dPos);

                    for (int s = 0; s < BuildingSynergyCatalog.All.Length; s++)
                    {
                        var def = BuildingSynergyCatalog.All[s];
                        if (def.DecorPrefixesB.Length == 0 || dist > def.MaxDistanceMeters) continue;
                        if (!def.MatchesA(a.BuildingId) || !def.MatchesDecorB(decorId)) continue;

                        string key = $"{def.Code}_b{a.InstanceId}_decor";
                        if (!newKeys.Add(key)) continue;
                        pairCount++;
                        _activeTypes.Add(def.Id);
                        AddMatch(a.InstanceId, def, decor.Definition.displayName, -1, dPos, true, dist);

                        if (!_knownPairKeys.Contains(key))
                        {
                            EventBus.Publish(new BuildingSynergyActivatedEvent(
                                a.BuildingId, decorId, def.Code, def.Title, def.BonusSummary, a.WorldCenter, dPos));
                        }
                    }
                }
            }

            _knownPairKeys.Clear();
            foreach (var k in newKeys) _knownPairKeys.Add(k);
            ActiveSynergyPairCount = pairCount;
        }

        private void AddMatch(int ownerId, BuildingSynergyDef def, string partnerName, int partnerId,
            Vector3 partnerPos, bool isDecor, float dist)
        {
            if (!_matchesByBuilding.TryGetValue(ownerId, out var list))
            {
                list = new List<BuildingSynergyMatch>(4);
                _matchesByBuilding[ownerId] = list;
            }
            list.Add(new BuildingSynergyMatch
            {
                Def = def,
                PartnerName = partnerName,
                PartnerInstanceId = partnerId,
                PartnerWorldPos = partnerPos,
                IsDecorPartner = isDecor,
                Distance = dist
            });
        }

        private static string MakePairKey(string code, int idA, int idB)
            => idA < idB ? $"{code}_{idA}_{idB}" : $"{code}_{idB}_{idA}";

        private static float XZDist(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // -------------------------------------------------------------------
        // IBuildingSynergyService
        // -------------------------------------------------------------------

        public float GetProductionSpeedMultiplier(ITownBuilding building)
        {
            if (building == null) return 1f;
            if (_dirty) RebuildIfDirty();
            if (!_matchesByBuilding.TryGetValue(building.InstanceId, out var list)) return 1f;
            float bonus = 0f;
            var seen = new HashSet<BuildingSynergyId>();
            for (int i = 0; i < list.Count; i++)
            {
                if (seen.Add(list[i].Def.Id)) bonus += list[i].Def.ProdSpeedBonus;
            }
            return 1f + Mathf.Min(0.85f, bonus);
        }

        public float GetSaleValueMultiplier(ITownBuilding building)
        {
            if (building == null) return 1f;
            if (_dirty) RebuildIfDirty();
            if (!_matchesByBuilding.TryGetValue(building.InstanceId, out var list)) return 1f;
            float bonus = 0f;
            var seen = new HashSet<BuildingSynergyId>();
            for (int i = 0; i < list.Count; i++)
            {
                if (seen.Add(list[i].Def.Id)) bonus += list[i].Def.SaleValueBonus;
            }
            return 1f + Mathf.Min(0.85f, bonus);
        }

        public float GetHeartBonusMultiplier(ITownBuilding building)
        {
            if (building == null) return 1f;
            if (_dirty) RebuildIfDirty();
            if (!_matchesByBuilding.TryGetValue(building.InstanceId, out var list)) return 1f;
            float bonus = 0f;
            var seen = new HashSet<BuildingSynergyId>();
            for (int i = 0; i < list.Count; i++)
            {
                if (seen.Add(list[i].Def.Id)) bonus += list[i].Def.HeartBonus;
            }
            return 1f + Mathf.Min(0.85f, bonus);
        }

        public float GetRestRecoveryMultiplier(ITownBuilding building)
        {
            if (building == null) return 1f;
            if (_dirty) RebuildIfDirty();
            if (!_matchesByBuilding.TryGetValue(building.InstanceId, out var list)) return 1f;
            float bonus = 0f;
            var seen = new HashSet<BuildingSynergyId>();
            for (int i = 0; i < list.Count; i++)
            {
                if (seen.Add(list[i].Def.Id)) bonus += list[i].Def.RestRecoveryBonus;
            }
            return 1f + Mathf.Min(0.85f, bonus);
        }

        public void GetSynergiesForBuilding(ITownBuilding building, List<BuildingSynergyMatch> results)
        {
            results?.Clear();
            if (building == null || results == null) return;
            if (_dirty) RebuildIfDirty();
            if (_matchesByBuilding.TryGetValue(building.InstanceId, out var list))
            {
                results.AddRange(list);
            }
        }

        public void PreviewSynergiesAt(string buildingId, Vector3 worldPos, List<BuildingSynergyMatch> results)
        {
            results?.Clear();
            if (string.IsNullOrEmpty(buildingId) || results == null || _grid == null) return;
            foreach (var other in _grid.GetAllBuildings())
            {
                if (!TownBuildingRegistry.IsAlive(other) || other.IsHiddenForRelocation) continue;
                float dist = XZDist(worldPos, other.WorldCenter);
                for (int s = 0; s < BuildingSynergyCatalog.All.Length; s++)
                {
                    var def = BuildingSynergyCatalog.All[s];
                    if (dist > def.MaxDistanceMeters) continue;
                    bool hit = (def.MatchesA(buildingId) && def.MatchesB(other.BuildingId)) ||
                               (def.MatchesA(other.BuildingId) && def.MatchesB(buildingId));
                    if (!hit) continue;
                    results.Add(new BuildingSynergyMatch
                    {
                        Def = def,
                        PartnerName = other.DisplayName,
                        PartnerInstanceId = other.InstanceId,
                        PartnerWorldPos = other.WorldCenter,
                        IsDecorPartner = false,
                        Distance = dist
                    });
                }
            }
        }

        // -------------------------------------------------------------------
        // Glowing Arc Connector Visuals
        // -------------------------------------------------------------------

        public void ShowPreviewArcs(string buildingId, Vector3 worldPos)
        {
            var matches = new List<BuildingSynergyMatch>(6);
            PreviewSynergiesAt(buildingId, worldPos, matches);
            _isPreviewingVisuals = matches.Count > 0;
            RenderArcs(worldPos, matches);
        }

        public void ClearPreviewArcs()
        {
            _isPreviewingVisuals = false;
            if (_grid != null && _grid.SelectedBuilding != null) ShowArcsForBuilding(_grid.SelectedBuilding);
            else HideAllArcs();
        }

        public void ShowArcsForBuilding(ITownBuilding building)
        {
            if (building == null) { HideAllArcs(); return; }
            var matches = new List<BuildingSynergyMatch>(6);
            GetSynergiesForBuilding(building, matches);
            RenderArcs(building.WorldCenter, matches);
        }

        public void ShowAllActiveSynergyArcs(int maxLines = 8)
        {
            RebuildIfDirty();
            EnsureArcMaterial();
            HideAllArcs();
            if (_grid == null) return;
            var drawn = new HashSet<string>(StringComparer.Ordinal);
            int idx = 0;
            foreach (var b in _grid.GetAllBuildings())
            {
                if (idx >= maxLines) break;
                if (!_matchesByBuilding.TryGetValue(b.InstanceId, out var list)) continue;
                for (int j = 0; j < list.Count && idx < maxLines; j++)
                {
                    var m = list[j];
                    string key = MakePairKey(m.Def.Code, b.InstanceId, m.PartnerInstanceId);
                    if (!drawn.Add(key)) continue;
                    SetArcVisual(idx++, b.WorldCenter, m.PartnerWorldPos);
                }
            }
            _activeVisualCount = idx;
        }

        public void HideAllArcs()
        {
            for (int i = 0; i < _arcPool.Count; i++)
            {
                if (_arcPool[i].Line != null) _arcPool[i].Line.enabled = false;
                if (_arcPool[i].Badge != null) _arcPool[i].Badge.SetActive(false);
            }
            _activeVisualCount = 0;
        }

        private void RenderArcs(Vector3 origin, List<BuildingSynergyMatch> matches)
        {
            EnsureArcMaterial();
            HideAllArcs();
            int limit = Mathf.Min(matches.Count, 8);
            for (int i = 0; i < limit; i++)
            {
                SetArcVisual(i, origin, matches[i].PartnerWorldPos);
            }
            _activeVisualCount = limit;
        }

        private void SetArcVisual(int index, Vector3 posA, Vector3 posB)
        {
            while (_arcPool.Count <= index) _arcPool.Add(CreateArcVisual(_arcPool.Count));
            var visual = _arcPool[index];
            Vector3 p0 = new Vector3(posA.x, 1.95f, posA.z);
            Vector3 p2 = new Vector3(posB.x, 1.95f, posB.z);
            float dist = XZDist(posA, posB);
            Vector3 mid = (p0 + p2) * 0.5f + Vector3.up * Mathf.Clamp(dist * 0.30f, 1.8f, 4.4f);

            const int segs = 20;
            visual.Line.positionCount = segs;
            for (int i = 0; i < segs; i++)
            {
                float t = i / (float)(segs - 1);
                float inv = 1f - t;
                visual.Line.SetPosition(i, inv * inv * p0 + 2f * inv * t * mid + t * t * p2);
            }
            visual.Line.enabled = true;
            visual.Badge.transform.position = mid;
            visual.Badge.SetActive(true);
        }

        private SynergyArcVisual CreateArcVisual(int index)
        {
            var go = new GameObject($"_SynergyArc_{index}");
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = _arcMat;
            lr.useWorldSpace = true;
            lr.numCapVertices = 4;
            lr.numCornerVertices = 4;
            lr.startWidth = 0.09f;
            lr.endWidth = 0.09f;
            lr.startColor = new Color(1.00f, 0.84f, 0.36f, 0.72f);
            lr.endColor = new Color(0.42f, 0.88f, 0.72f, 0.72f);
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.enabled = false;

            var badge = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            badge.name = $"_SynergyBadge_{index}";
            badge.transform.SetParent(transform, false);
            var col = badge.GetComponent<Collider>();
            if (col != null) { if (Application.isPlaying) Destroy(col); else DestroyImmediate(col); }
            var rend = badge.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.sharedMaterial = _arcMat;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
            }
            badge.transform.localScale = Vector3.one * 0.24f;
            badge.SetActive(false);

            return new SynergyArcVisual { Line = lr, Badge = badge };
        }

        private void EnsureArcMaterial()
        {
            if (_arcMat != null) return;
            Shader sh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            _arcMat = new Material(sh) { hideFlags = HideFlags.DontSave };
            _arcMat.color = new Color(1.00f, 0.90f, 0.56f, 0.76f);
            _arcMat.renderQueue = 3100;
        }

        private void ClearArcPool()
        {
            for (int i = 0; i < _arcPool.Count; i++)
            {
                if (_arcPool[i].Line != null)
                {
                    if (Application.isPlaying) Destroy(_arcPool[i].Line.gameObject);
                    else DestroyImmediate(_arcPool[i].Line.gameObject);
                }
                if (_arcPool[i].Badge != null)
                {
                    if (Application.isPlaying) Destroy(_arcPool[i].Badge);
                    else DestroyImmediate(_arcPool[i].Badge);
                }
            }
            _arcPool.Clear();
            _activeVisualCount = 0;
        }
    }
}
