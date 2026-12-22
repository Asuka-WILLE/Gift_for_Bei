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
        public int MaxTier => UsesZones ? ZoneConfig.zoneTiers.Length : 1;
        public Vector2 CurrentWorldMin => PrimaryCornerToWorld(_grid.UnlockedPrimaryRect.min);
        public Vector2 CurrentWorldMax => PrimaryCornerToWorld(_grid.UnlockedPrimaryRect.max);

        private Vector2 PrimaryCornerToWorld(Vector2Int point)
        {
            return new Vector2(_grid.Origin.x, _grid.Origin.z) + (Vector2)point * GridConstants.PrimaryCellSize;
        }

        private void OnEnable()
        {
            EnsureInitialized();
            if (UsesZones && !ReferenceEquals(TownZoneServiceRegistry.Current, this)) PublishZoneBounds();
        }

        private void OnDisable() => UnregisterServices();
        private void OnDestroy() => UnregisterServices();

        private void UnregisterServices()
        {
            TownZoneServiceRegistry.Unregister(this);
            TownSaveServiceRegistry.Unregister(this);
            EventBus.Unsubscribe<GameWillRestoreEvent>(OnGameWillRestore);
            EventBus.Unsubscribe<WonderVisualSyncRequestEvent>(OnWonderVisualSyncRequested);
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
                    var stake = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    stake.name = $"ZoneBoundaryStake_{i + 1}";
                    stake.transform.SetParent(transform, false);
                    stake.transform.localScale = new Vector3(0.18f, 0.38f, 0.18f);
                    stake.GetComponent<Collider>().enabled = false;
                    stake.AddComponent<NavMeshModifier>().ignoreFromBuild = true;

                    var cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    cap.name = "Finial";
                    cap.transform.SetParent(stake.transform, false);
                    cap.transform.localPosition = new Vector3(0f, 1.05f, 0f);
                    cap.transform.localScale = new Vector3(1.35f, 0.45f, 1.35f);
                    var capCol = cap.GetComponent<Collider>();
                    if (capCol != null)
                    {
                        if (Application.isPlaying) Destroy(capCol);
                        else DestroyImmediate(capCol);
                    }

                    _zoneStakes[i] = stake.transform;
                }
                float x = (i & 1) == 0 ? min.x : max.x;
                float z = (i & 2) == 0 ? min.y : max.y;
                _zoneStakes[i].position = new Vector3(x, _grid.Origin.y + 0.38f, z);
                foreach (var r in _zoneStakes[i].GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterial = material;
                _zoneStakes[i].gameObject.SetActive(true);
            }
        }

        private byte[] RemapLegacyZoneSave(GridSavePayload payload, byte[] cells, RectInt? unlockedRectOverride = null)
        {
            if (!UsesZones || cells == null) return cells;

            int curW = _grid.PrimaryWidth;
            int curH = _grid.PrimaryHeight;
            int curLen = curW * curH;
            if (cells.Length == curLen) return cells;

            int oldW = 0;
            int oldH = 0;
            int offsetX = 0;
            int offsetZ = 0;

            RectInt activeRect = unlockedRectOverride ?? _grid.UnlockedPrimaryRect;
            if (payload.unlockedZoneTier <= 0 && cells.Length == activeRect.width * activeRect.height)
            {
                // Early S4/S6/early-S7 28x28 grid centered at world origin
                RectInt core = activeRect;
                oldW = core.width;
                oldH = core.height;
                offsetX = core.x;
                offsetZ = core.y;
            }
            else if (cells.Length == 148 * 124 && curW >= 148 && curH >= 124)
            {
                oldW = 148;
                oldH = 124;
                offsetX = (curW - oldW) / 2;
                offsetZ = (curH - oldH) / 2;
            }
            else if (cells.Length == 108 * 92 && curW >= 108 && curH >= 92)
            {
                // Previous Release 108x92 grid (origin -108,-92) loaded into Mega Release 148x124 grid (origin -148,-124) -> (+20, +16) main cells
                oldW = 108;
                oldH = 92;
                offsetX = (curW - oldW) / 2;
                offsetZ = (curH - oldH) / 2;
            }
            else if (cells.Length == 68 * 56 && curW >= 68 && curH >= 56)
            {
                // Formal S9/S10 68x56 grid (origin -68,-56) loaded into Mega Release 148x124 grid (origin -148,-124) -> (+40, +34) main cells
                oldW = 68;
                oldH = 56;
                offsetX = (curW - oldW) / 2;
                offsetZ = (curH - oldH) / 2;
            }
            else if (cells.Length == 56 * 44 && curW >= 56 && curH >= 44)
            {
                // P0-01: Formal S7/S8 56x44 grid (origin -56,-44) loaded into S9 68x56 grid (origin -68,-56) -> (+6, +6) main cells
                oldW = 56;
                oldH = 44;
                offsetX = (curW - oldW) / 2;
                offsetZ = (curH - oldH) / 2;
            }
            else if (cells.Length == 28 * 28 && curW >= 28 && curH >= 28)
            {
                oldW = 28;
                oldH = 28;
                offsetX = (curW - oldW) / 2;
                offsetZ = (curH - oldH) / 2;
            }
            else
            {
                return cells;
            }

            var expanded = new byte[curLen];
            for (int row = 0; row < oldH; row++)
                Array.Copy(cells, row * oldW, expanded, (row + offsetZ) * curW + offsetX, oldW);

            if (offsetX != 0 || offsetZ != 0)
            {
                if (payload.buildings != null)
                {
                    foreach (var building in payload.buildings)
                    {
                        building.px += offsetX;
                        building.pz += offsetZ;
                    }
                }
                if (payload.roads != null)
                {
                    foreach (var road in payload.roads)
                    {
                        road.px += offsetX;
                        road.pz += offsetZ;
                    }
                }
                if (payload.decorations != null)
                {
                    foreach (var decor in payload.decorations)
                    {
                        decor.sx += offsetX * GridConstants.SubCellsPerPrimary;
                        decor.sz += offsetZ * GridConstants.SubCellsPerPrimary;
                    }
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
