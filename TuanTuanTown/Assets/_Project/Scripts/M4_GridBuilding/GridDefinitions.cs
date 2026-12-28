using System;
using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    /// <summary>Core constants, enums, and coordinate utilities for M4_GridBuilding.</summary>
    public static class GridConstants
    {
        public const float PrimaryCellSize = 2.0f;
        public const int SubCellsPerPrimary = 2;
        public const float SubCellSize = 1.0f;

        public const int DefaultPrimaryWidth = 28;
        public const int DefaultPrimaryHeight = 28;

        public const int WalkableAreaIndex = 0;
        public const int NotWalkableAreaIndex = 1;
        public const int RoadAreaIndex = 3;
    }

    public enum BuildingVariant
    {
        A = 0,
        B = 1,
        C = 2,
        D = 3
    }

    public enum BuildingCategory
    {
        CoreManagement = 0,
        Residence = 1,
        Gathering = 2,
        Workshop = 3,
        Commerce = 4,
        Entertainment = 5
    }

    public enum DecorCategory
    {
        Lamps = 0,
        Greenery = 1,
        Flowers = 2,
        StreetProps = 3,
        Terrain = 4,
        Animals = 5
    }

    public enum CritterMotionStyle
    {
        None = 0,
        BirdHop = 1,
        PetBreatheAndWiggle = 2,
        FarmGentleGraze = 3
    }

    public enum RoadShape
    {
        Straight = 0,
        Corner = 1,
        T = 2,
        Cross = 3,
        End = 4
    }

    public enum BuildToolMode
    {
        None = 0,
        PlaceBuilding = 1,
        PlaceRoad = 2,
        EraseRoad = 3,
        PlaceDecor = 4,
        Relocate = 5,
        Demolish = 6,
        PaintGround = 7, Template = 8
    }

    public enum BuildingBuildState
    {
        UnderConstruction = 0,
        Completed = 1
    }

    public enum GridOccupantKind
    {
        Empty = 0,
        Building = 1,
        Road = 2,
        Decor = 3
    }

    public enum PlacementFailReason
    {
        None = 0,
        OutOfBounds = 1,
        Occupied = 2,
        MissingCatalog = 3,
        NoChange = 4,
        InsufficientResources = 5,
        ZoneLocked = 6
    }

    [Flags]
    public enum RoadNeighborMask
    {
        None = 0,
        North = 1 << 0, // +Z (0, +1)
        East = 1 << 1,  // +X (+1, 0)
        South = 1 << 2, // -Z (0, -1)
        West = 1 << 3   // -X (-1, 0)
    }

    public static class GridMath
    {
        public static int NormalizeRotationSteps(int steps)
        {
            return ((steps % 4) + 4) % 4;
        }

        public static Vector2Int GetRotatedSize(Vector2Int baseSize, int rotationSteps)
        {
            int s = NormalizeRotationSteps(rotationSteps);
            return (s % 2 == 1) ? new Vector2Int(baseSize.y, baseSize.x) : baseSize;
        }

        public static float StepsToYawDegrees(int rotationSteps)
        {
            return NormalizeRotationSteps(rotationSteps) * 90f;
        }
    }
}
