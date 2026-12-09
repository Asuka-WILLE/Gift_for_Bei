using System;
using System.Text;
using TuanTuanTown.Core;
using Unity.AI.Navigation;
using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    public partial class GridBuildingController
    {
        private float _nextZoneFeedbackTime = float.NegativeInfinity;
        private bool _zoneUnlockInProgress;
        private Transform[] _zoneStakes;

        private GridBuildingConfigSO ZoneConfig => catalog != null ? catalog.config : null;
        private bool UsesZones => ZoneConfig != null && ZoneConfig.HasZoneTiers;
        public int UnlockedZoneTier { get; private set; } = 1;
        public int UnlockedTier => UnlockedZoneTier;
        public int MaxTier => UsesZones ? Mathf.Min(3, ZoneConfig.zoneTiers.Length) : 1;
        public Vector2 CurrentWorldMin => PrimaryCornerToWorld(_grid.UnlockedPrimaryRect.min);
        public Vector2 CurrentWorldMax => PrimaryCornerToWorld(_grid.UnlockedPrimaryRect.max);

        private Vector2 PrimaryCornerToWorld(Vector2Int point)
        {
            return new Vector2(_grid.Origin.x, _grid.Origin.z) + (Vector2)point * GridConstants.PrimaryCellSize;
        }

        private void OnEnable()
        {
            EnsureInitialized();
            if (UsesZones && TownZoneServiceRegistry.Current != this) PublishZoneBounds();
        }

        private void OnDisable() => UnregisterServices();
        private void OnDestroy() => UnregisterServices();

        private void UnregisterServices()
        {
            TownZoneServiceRegistry.Unregister(this);
            TownSaveServiceRegistry.Unregister(this);
            EventBus.Unsubscribe<GameWillRestoreEvent>(OnGameWillRestore);
        }

        public string GetZoneDisplayName(int tier)
        {
            return UsesZones && tier >= 1 && tier <= MaxTier ? ZoneConfig.zoneTiers[tier - 1].displayName : string.Empty;
        }

        public bool CanUnlockNextZone(out int nextTier, out string reason)
        {
            EnsureInitialized();
            return CanUnlockNextZone(TownEconomyServiceRegistry.Current, out nextTier, out reason);
        }

        private bool CanUnlockNextZone(IEconomyService economy, out int nextTier, out string reason)
        {
            nextTier = 0;
            if (!UsesZones || UnlockedTier >= MaxTier)
            {
                reason = "所有片区均已解锁";
                return false;
            }
            nextTier = UnlockedTier + 1;
            if (_zoneUnlockInProgress)
            {
                reason = "片区正在解锁";
                return false;
            }
            if (!TownEconomyServiceRegistry.IsAlive(economy))
            {
                reason = "小镇经济服务尚未就绪";
                return false;
            }
            return economy.CanAffordZoneUnlock(nextTier, out _, out _, out reason);
        }

        public bool TryUnlockNextZone(out string message)
        {
            EnsureInitialized();
            var economy = TownEconomyServiceRegistry.Current;
            if (!CanUnlockNextZone(economy, out int nextTier, out message)) return false;

            _zoneUnlockInProgress = true;
            try
            {
                if (!economy.TrySpendForZoneUnlock(nextTier, out message)) return false;
                SetUnlockedZoneTier(nextTier);
                message = $"已解锁{GetZoneDisplayName(nextTier)}";
                return true;
            }
            finally
            {
                _zoneUnlockInProgress = false;
            }
        }

        public void SetUnlockedZoneTier(int tier, bool rebuildNavMesh = true)
        {
            EnsureInitialized();
            tier = Mathf.Clamp(tier, 1, MaxTier);
            if (!UsesZones || tier == UnlockedTier) return;

            ApplyZoneRect(tier);
            SyncZoneBoundaries();
            if (isActiveAndEnabled && !_isRestoringState) PublishZoneBounds();
            if (rebuildNavMesh)
            {
                // Keep cold builds and EditMode probes synchronous; live expansions reuse the incremental queue.
                var surface = navMeshManager.Surface;
                if (Application.isPlaying && surface != null && surface.navMeshData != null) navMeshManager.RequestIncrementalUpdate();
                else navMeshManager.ForceRebuildImmediate();
            }
        }

        private void ApplyZoneRect(int tier)
        {
            _grid.SetUnlockedPrimaryRect(ZoneConfig.zoneTiers[tier - 1].PrimaryRect);
            UnlockedZoneTier = tier;
            _nextZoneFeedbackTime = float.NegativeInfinity;
        }

        private void SyncZoneBoundaries()
        {
            Vector2 min = CurrentWorldMin;
            Vector2 max = CurrentWorldMax;
            if (UsesZones) groundPaintController.SetUnlockedWorldBounds(min, max);
            bool hasLockedZones = UsesZones && UnlockedTier < MaxTier;
            navMeshManager.SetUnlockedWorldBounds(min, max, hasLockedZones);
            UpdateZoneStakes(min, max, hasLockedZones);
        }

        private void PublishZoneBounds()
        {
            TownZoneServiceRegistry.Register(this);
            EventBus.Publish(new MapBoundsChangedEvent(UnlockedTier, GetZoneDisplayName(UnlockedTier),
                CurrentWorldMin, CurrentWorldMax, _grid.UnlockedPrimaryRect));
        }

        private void UpdateZoneStakes(Vector2 min, Vector2 max, bool visible)
        {
            Material material = UsesZones ? ZoneConfig.constructionFenceMaterial : null;
            if (UsesZones && material == null) material = ZoneConfig.sharedPaletteMaterial;
            if (_zoneStakes == null && visible && material != null) _zoneStakes = new Transform[4];
            if (_zoneStakes == null) return;

            for (int i = 0; i < _zoneStakes.Length; i++)
            {
                if (!visible || material == null)
                {
                    if (_zoneStakes[i] != null) _zoneStakes[i].gameObject.SetActive(false);
                    continue;
                }
                if (_zoneStakes[i] == null)
                {
                    var stake = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    stake.name = $"ZoneBoundaryStake_{i + 1}";
                    stake.transform.SetParent(transform, false);
                    stake.GetComponent<Collider>().enabled = false;
                    stake.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                    stake.transform.localScale = new Vector3(0.32f, 0.9f, 0.32f);
                    _zoneStakes[i] = stake.transform;
                }
                float x = (i & 1) == 0 ? min.x : max.x;
                float z = (i & 2) == 0 ? min.y : max.y;
                _zoneStakes[i].position = new Vector3(x, _grid.Origin.y + 0.45f, z);
                _zoneStakes[i].GetComponent<Renderer>().sharedMaterial = material;
                _zoneStakes[i].gameObject.SetActive(true);
            }
        }

        private byte[] RemapLegacyZoneSave(GridSavePayload payload, byte[] cells)
        {
            if (!UsesZones || payload.unlockedZoneTier > 0 || cells == null) return cells;
            RectInt core = _grid.UnlockedPrimaryRect;
            if (cells.Length != core.width * core.height || core.position == Vector2Int.zero) return cells;

            // Early S7 catalogs used the 28x28 S4 grid centered at the same world position.
            var expanded = new byte[_grid.PrimaryWidth * _grid.PrimaryHeight];
            for (int row = 0; row < core.height; row++)
                Array.Copy(cells, row * core.width, expanded, (row + core.y) * _grid.PrimaryWidth + core.x, core.width);

            if (payload.buildings != null)
            {
                foreach (var building in payload.buildings)
                {
                    building.px += core.x;
                    building.pz += core.y;
                }
            }
            if (payload.roads != null)
            {
                foreach (var road in payload.roads)
                {
                    road.px += core.x;
                    road.pz += core.y;
                }
            }
            if (payload.decorations != null)
            {
                foreach (var decor in payload.decorations)
                {
                    decor.sx += core.x * GridConstants.SubCellsPerPrimary;
                    decor.sz += core.y * GridConstants.SubCellsPerPrimary;
                }
            }
            return expanded;
        }

        private void ReportLockedZone(PlacementFailReason reason, Vector2Int origin, Vector2Int size, bool subCells = false)
        {
            if (reason != PlacementFailReason.ZoneLocked || _isRestoringState || Time.unscaledTime < _nextZoneFeedbackTime) return;
            _nextZoneFeedbackTime = Time.unscaledTime + 1.2f;

            int tier = UnlockedTier + 1;
            int scale = subCells ? GridConstants.SubCellsPerPrimary : 1;
            while (tier < MaxTier)
            {
                RectInt rect = ZoneConfig.zoneTiers[tier - 1].PrimaryRect;
                if (TownGridData.ContainsRect(new RectInt(rect.position * scale, rect.size * scale), origin, size)) break;
                tier++;
            }

            var message = new StringBuilder(GetZoneDisplayName(tier)).Append("尚未解锁");
            var economy = TownEconomyServiceRegistry.Current;
            if (TownEconomyServiceRegistry.IsAlive(economy) && economy.MultiStarProgressionEnabled)
            {
                economy.CanAffordZoneUnlock(tier, out int star, out var cost, out _);
                message.Append($"，解锁条件：小镇达到 {star}★");
                foreach (var item in cost)
                    message.Append($"、{ResourceAmount.GetDisplayName(item.resource)}×{item.amount}");
            }
            if (tier > UnlockedTier + 1) message.Append($"，请先解锁{GetZoneDisplayName(UnlockedTier + 1)}");
            if (!TownEconomyServiceRegistry.IsAlive(economy)) message.Append("，解锁需要小镇经济服务");

            Vector3 center = subCells ? _grid.GetSubFootprintWorldCenter(origin, size) : _grid.GetPrimaryFootprintWorldCenter(origin, size);
            EventBus.Publish(new EconomyActionFeedbackEvent(message.ToString(), true, center, true));
        }
    }
}
