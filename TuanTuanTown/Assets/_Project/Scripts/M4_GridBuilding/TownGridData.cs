using System;
using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    /// <summary>
    /// Pure C# dual-precision grid occupancy layer (2.0m primary cells + 1.0m sub-cells).
    /// Supports buildings, auto-tiled roads, sub-grid decor, and road-spanning arch overlays.
    /// </summary>
    public sealed class TownGridData
    {
        public struct SubCellData
        {
            public GridOccupantKind BaseKind;
            public int BaseInstanceId;
            public int RoadOverlayInstanceId;
        }

        public readonly int PrimaryWidth;
        public readonly int PrimaryHeight;
        public readonly int SubWidth;
        public readonly int SubHeight;
        public readonly Vector3 Origin;
        public RectInt UnlockedPrimaryRect { get; private set; }

        private readonly SubCellData[,] _cells;

        public TownGridData(int primaryWidth, int primaryHeight, Vector3 origin)
        {
            PrimaryWidth = Mathf.Max(1, primaryWidth);
            PrimaryHeight = Mathf.Max(1, primaryHeight);
            SubWidth = PrimaryWidth * GridConstants.SubCellsPerPrimary;
            SubHeight = PrimaryHeight * GridConstants.SubCellsPerPrimary;
            Origin = origin;
            _cells = new SubCellData[SubWidth, SubHeight];
            UnlockedPrimaryRect = new RectInt(0, 0, PrimaryWidth, PrimaryHeight);
        }

        public void SetUnlockedPrimaryRect(RectInt rect)
        {
            if (!IsPrimaryInBounds(rect.position, rect.size))
                throw new ArgumentOutOfRangeException(nameof(rect));
            UnlockedPrimaryRect = rect;
        }

        public PlacementFailReason GetPrimaryBoundsFailure(Vector2Int origin, Vector2Int size)
        {
            if (!IsPrimaryInBounds(origin, size)) return PlacementFailReason.OutOfBounds;
            return ContainsRect(UnlockedPrimaryRect, origin, size) ? PlacementFailReason.None : PlacementFailReason.ZoneLocked;
        }

        private PlacementFailReason GetSubBoundsFailure(Vector2Int origin, Vector2Int size)
        {
            if (!IsSubInBounds(origin, size)) return PlacementFailReason.OutOfBounds;
            int scale = GridConstants.SubCellsPerPrimary;
            var unlocked = new RectInt(UnlockedPrimaryRect.position * scale, UnlockedPrimaryRect.size * scale);
            return ContainsRect(unlocked, origin, size) ? PlacementFailReason.None : PlacementFailReason.ZoneLocked;
        }

        internal static bool ContainsRect(RectInt rect, Vector2Int origin, Vector2Int size)
        {
            return rect.Contains(origin) && rect.Contains(origin + size - Vector2Int.one);
        }

        public void ClearAll()
        {
            Array.Clear(_cells, 0, _cells.Length);
        }

        public bool IsPrimaryInBounds(Vector2Int primaryOrigin, Vector2Int primarySize)
        {
            return primaryOrigin.x >= 0 &&
                   primaryOrigin.y >= 0 &&
                   primarySize.x > 0 &&
                   primarySize.y > 0 &&
                   primaryOrigin.x + primarySize.x <= PrimaryWidth &&
                   primaryOrigin.y + primarySize.y <= PrimaryHeight;
        }

        public bool IsSubInBounds(Vector2Int subOrigin, Vector2Int subSize)
        {
            return subOrigin.x >= 0 &&
                   subOrigin.y >= 0 &&
                   subSize.x > 0 &&
                   subSize.y > 0 &&
                   subOrigin.x + subSize.x <= SubWidth &&
                   subOrigin.y + subSize.y <= SubHeight;
        }

        public Vector2Int WorldToPrimaryCell(Vector3 worldPos)
        {
            int px = Mathf.FloorToInt((worldPos.x - Origin.x) / GridConstants.PrimaryCellSize);
            int pz = Mathf.FloorToInt((worldPos.z - Origin.z) / GridConstants.PrimaryCellSize);
            return new Vector2Int(px, pz);
        }

        public Vector2Int WorldToSubCell(Vector3 worldPos)
        {
            int sx = Mathf.FloorToInt((worldPos.x - Origin.x) / GridConstants.SubCellSize);
            int sz = Mathf.FloorToInt((worldPos.z - Origin.z) / GridConstants.SubCellSize);
            return new Vector2Int(sx, sz);
        }

        public Vector2Int WorldToPrimaryOriginForCenter(Vector3 worldPos, Vector2Int rotatedPrimarySize)
        {
            int px = Mathf.RoundToInt((worldPos.x - Origin.x) / GridConstants.PrimaryCellSize - rotatedPrimarySize.x * 0.5f);
            int pz = Mathf.RoundToInt((worldPos.z - Origin.z) / GridConstants.PrimaryCellSize - rotatedPrimarySize.y * 0.5f);
            return new Vector2Int(px, pz);
        }

        public Vector2Int WorldToSubOriginForCenter(Vector3 worldPos, Vector2Int rotatedSubSize)
        {
            int sx = Mathf.RoundToInt((worldPos.x - Origin.x) / GridConstants.SubCellSize - rotatedSubSize.x * 0.5f);
            int sz = Mathf.RoundToInt((worldPos.z - Origin.z) / GridConstants.SubCellSize - rotatedSubSize.y * 0.5f);
            return new Vector2Int(sx, sz);
        }

        public Vector3 GetPrimaryFootprintWorldCenter(Vector2Int primaryOrigin, Vector2Int rotatedPrimarySize)
        {
            float x = Origin.x + (primaryOrigin.x + rotatedPrimarySize.x * 0.5f) * GridConstants.PrimaryCellSize;
            float z = Origin.z + (primaryOrigin.y + rotatedPrimarySize.y * 0.5f) * GridConstants.PrimaryCellSize;
            return new Vector3(x, Origin.y, z);
        }

        public Vector3 GetSubFootprintWorldCenter(Vector2Int subOrigin, Vector2Int rotatedSubSize)
        {
            float x = Origin.x + (subOrigin.x + rotatedSubSize.x * 0.5f) * GridConstants.SubCellSize;
            float z = Origin.z + (subOrigin.y + rotatedSubSize.y * 0.5f) * GridConstants.SubCellSize;
            return new Vector3(x, Origin.y, z);
        }

        public SubCellData GetSubCell(int sx, int sz)
        {
            if (sx < 0 || sx >= SubWidth || sz < 0 || sz >= SubHeight) return default;
            return _cells[sx, sz];
        }

        public bool CanPlaceBuilding(Vector2Int primaryOrigin, Vector2Int primarySize, int ignoreInstanceId, out PlacementFailReason reason)
        {
            reason = GetPrimaryBoundsFailure(primaryOrigin, primarySize);
            if (reason != PlacementFailReason.None) return false;

            Vector2Int subOrigin = primaryOrigin * GridConstants.SubCellsPerPrimary;
            Vector2Int subSize = primarySize * GridConstants.SubCellsPerPrimary;
            return CanPlaceSolidSubRect(subOrigin, subSize, ignoreInstanceId, out reason);
        }

        public bool CanPlaceSolidSubRect(Vector2Int subOrigin, Vector2Int subSize, int ignoreInstanceId, out PlacementFailReason reason)
        {
            reason = GetSubBoundsFailure(subOrigin, subSize);
            if (reason != PlacementFailReason.None) return false;

            for (int x = subOrigin.x; x < subOrigin.x + subSize.x; x++)
            {
                for (int z = subOrigin.y; z < subOrigin.y + subSize.y; z++)
                {
                    SubCellData cell = _cells[x, z];
                    bool baseFree = cell.BaseKind == GridOccupantKind.Empty ||
                                    (ignoreInstanceId != 0 && cell.BaseInstanceId == ignoreInstanceId);
                    bool overlayFree = cell.RoadOverlayInstanceId == 0 ||
                                       (ignoreInstanceId != 0 && cell.RoadOverlayInstanceId == ignoreInstanceId);
                    if (!baseFree || !overlayFree)
                    {
                        reason = PlacementFailReason.Occupied;
                        return false;
                    }
                }
            }

            reason = PlacementFailReason.None;
            return true;
        }

        public bool CanPlaceRoad(Vector2Int primaryCell, out PlacementFailReason reason)
        {
            reason = GetPrimaryBoundsFailure(primaryCell, Vector2Int.one);
            if (reason != PlacementFailReason.None) return false;

            Vector2Int subOrigin = primaryCell * GridConstants.SubCellsPerPrimary;
            for (int x = subOrigin.x; x < subOrigin.x + GridConstants.SubCellsPerPrimary; x++)
            {
                for (int z = subOrigin.y; z < subOrigin.y + GridConstants.SubCellsPerPrimary; z++)
                {
                    SubCellData cell = _cells[x, z];
                    if (cell.BaseKind != GridOccupantKind.Empty && cell.BaseKind != GridOccupantKind.Road)
                    {
                        reason = PlacementFailReason.Occupied;
                        return false;
                    }
                }
            }

            reason = PlacementFailReason.None;
            return true;
        }

        public bool CanPlaceDecor(Vector2Int subOrigin, Vector2Int subSize, bool allowOverRoad, int ignoreInstanceId, out PlacementFailReason reason)
        {
            if (!allowOverRoad)
            {
                return CanPlaceSolidSubRect(subOrigin, subSize, ignoreInstanceId, out reason);
            }

            reason = GetSubBoundsFailure(subOrigin, subSize);
            if (reason != PlacementFailReason.None) return false;

            for (int x = subOrigin.x; x < subOrigin.x + subSize.x; x++)
            {
                for (int z = subOrigin.y; z < subOrigin.y + subSize.y; z++)
                {
                    SubCellData cell = _cells[x, z];
                    bool baseCompatible = cell.BaseKind == GridOccupantKind.Empty || cell.BaseKind == GridOccupantKind.Road;
                    bool overlayFree = cell.RoadOverlayInstanceId == 0 ||
                                       (ignoreInstanceId != 0 && cell.RoadOverlayInstanceId == ignoreInstanceId);
                    if (!baseCompatible || !overlayFree)
                    {
                        reason = PlacementFailReason.Occupied;
                        return false;
                    }
                }
            }

            reason = PlacementFailReason.None;
            return true;
        }

        public void OccupyPrimary(Vector2Int primaryOrigin, Vector2Int primarySize, GridOccupantKind kind, int instanceId)
        {
            OccupySubRect(
                primaryOrigin * GridConstants.SubCellsPerPrimary,
                primarySize * GridConstants.SubCellsPerPrimary,
                kind,
                instanceId,
                asRoadOverlay: false);
        }

        public void OccupySubRect(Vector2Int subOrigin, Vector2Int subSize, GridOccupantKind kind, int instanceId, bool asRoadOverlay)
        {
            for (int x = subOrigin.x; x < subOrigin.x + subSize.x; x++)
            {
                for (int z = subOrigin.y; z < subOrigin.y + subSize.y; z++)
                {
                    if (x < 0 || x >= SubWidth || z < 0 || z >= SubHeight) continue;
                    if (asRoadOverlay)
                    {
                        _cells[x, z].RoadOverlayInstanceId = instanceId;
                    }
                    else
                    {
                        _cells[x, z].BaseKind = kind;
                        _cells[x, z].BaseInstanceId = instanceId;
                    }
                }
            }
        }

        public void ClearInstance(int instanceId)
        {
            if (instanceId == 0) return;
            for (int x = 0; x < SubWidth; x++)
            {
                for (int z = 0; z < SubHeight; z++)
                {
                    if (_cells[x, z].BaseInstanceId == instanceId)
                    {
                        _cells[x, z].BaseInstanceId = 0;
                        _cells[x, z].BaseKind = GridOccupantKind.Empty;
                    }
                    if (_cells[x, z].RoadOverlayInstanceId == instanceId)
                    {
                        _cells[x, z].RoadOverlayInstanceId = 0;
                    }
                }
            }
        }

        public int GetOccupantAtWorld(Vector3 worldPos)
        {
            Vector2Int sc = WorldToSubCell(worldPos);
            SubCellData cell = GetSubCell(sc.x, sc.y);
            if (cell.RoadOverlayInstanceId != 0) return cell.RoadOverlayInstanceId;
            return cell.BaseInstanceId;
        }
    }
}
