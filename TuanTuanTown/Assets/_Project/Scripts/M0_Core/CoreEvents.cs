using UnityEngine;

namespace TuanTuanTown.Core
{
    /// <summary>Published when a system or UI requests the camera to follow a target.</summary>
    public readonly struct CameraFollowRequestedEvent
    {
        public readonly ICameraFollowTarget Target;

        public CameraFollowRequestedEvent(ICameraFollowTarget target)
        {
            Target = target;
        }
    }

    /// <summary>Published when the camera exits follow mode.</summary>
    public readonly struct CameraFollowClearedEvent
    {
    }

    /// <summary>Published when the camera begins following a target.</summary>
    public readonly struct CameraFollowStartedEvent
    {
        public readonly ICameraFollowTarget Target;

        public CameraFollowStartedEvent(ICameraFollowTarget target)
        {
            Target = target;
        }
    }

    /// <summary>Published by M3_GrabPhysics when the player lifts a Tuanzi.</summary>
    public readonly struct TuanziGrabbedEvent
    {
        public readonly GameObject TuanziObject;

        public TuanziGrabbedEvent(GameObject tuanziObject)
        {
            TuanziObject = tuanziObject;
        }
    }

    /// <summary>Published by M3_GrabPhysics when the player releases/throws a Tuanzi.</summary>
    public readonly struct TuanziReleasedEvent
    {
        public readonly GameObject TuanziObject;
        public readonly Vector3 LaunchVelocity;

        public TuanziReleasedEvent(GameObject tuanziObject, Vector3 launchVelocity)
        {
            TuanziObject = tuanziObject;
            LaunchVelocity = launchVelocity;
        }
    }

    /// <summary>Published by M3_GrabPhysics when a thrown Tuanzi first impacts the ground.</summary>
    public readonly struct TuanziLandedEvent
    {
        public readonly GameObject TuanziObject;
        public readonly Vector3 LandingPosition;
        public readonly float ImpactSpeed;

        public TuanziLandedEvent(GameObject tuanziObject, Vector3 landingPosition, float impactSpeed)
        {
            TuanziObject = tuanziObject;
            LandingPosition = landingPosition;
            ImpactSpeed = impactSpeed;
        }
    }

    /// <summary>Published by M3_GrabPhysics after dizzy recovery and GetUp finish.</summary>
    public readonly struct TuanziRecoveredEvent
    {
        public readonly GameObject TuanziObject;

        public TuanziRecoveredEvent(GameObject tuanziObject)
        {
            TuanziObject = tuanziObject;
        }
    }

    /// <summary>Published by M3_GrabPhysics when a Tuanzi lands inside and is adsorbed by an IGrabDropZone.</summary>
    public readonly struct TuanziDroppedInZoneEvent
    {
        public readonly GameObject TuanziObject;
        public readonly IGrabDropZone Zone;

        public TuanziDroppedInZoneEvent(GameObject tuanziObject, IGrabDropZone zone)
        {
            TuanziObject = tuanziObject;
            Zone = zone;
        }
    }

    // -------------------------------------------------------------------
    // S4: M4_GridBuilding Decoupled Lifecycle Events
    // -------------------------------------------------------------------

    /// <summary>Published by M4_GridBuilding when build/edit mode enters, switches, or exits.</summary>
    public readonly struct BuildModeChangedEvent
    {
        public readonly bool IsActive;
        public readonly string ModeName;

        public BuildModeChangedEvent(bool isActive, string modeName)
        {
            IsActive = isActive;
            ModeName = modeName;
        }
    }

    /// <summary>Published by M4_GridBuilding when a building is placed on the grid.</summary>
    public readonly struct BuildingPlacedEvent
    {
        public readonly GameObject BuildingObject;
        public readonly string BuildingId;
        public readonly int Level;
        public readonly int VariantIndex;
        public readonly Vector2Int PrimaryCell;
        public readonly int RotationSteps;

        public BuildingPlacedEvent(GameObject buildingObject, string buildingId, int level, int variantIndex, Vector2Int primaryCell, int rotationSteps)
        {
            BuildingObject = buildingObject;
            BuildingId = buildingId;
            Level = level;
            VariantIndex = variantIndex;
            PrimaryCell = primaryCell;
            RotationSteps = rotationSteps;
        }
    }

    /// <summary>Published by M4_GridBuilding when a placed building upgrades in-place (Lv1->Lv4).</summary>
    public readonly struct BuildingUpgradedEvent
    {
        public readonly GameObject BuildingObject;
        public readonly string BuildingId;
        public readonly int OldLevel;
        public readonly int NewLevel;
        public readonly int VariantIndex;

        public BuildingUpgradedEvent(GameObject buildingObject, string buildingId, int oldLevel, int newLevel, int variantIndex)
        {
            BuildingObject = buildingObject;
            BuildingId = buildingId;
            OldLevel = oldLevel;
            NewLevel = newLevel;
            VariantIndex = variantIndex;
        }
    }

    /// <summary>Published by M4_GridBuilding when a building switches style variant (A/B/C/D) at its current level.</summary>
    public readonly struct BuildingVariantChangedEvent
    {
        public readonly GameObject BuildingObject;
        public readonly string BuildingId;
        public readonly int Level;
        public readonly int OldVariantIndex;
        public readonly int NewVariantIndex;

        public BuildingVariantChangedEvent(GameObject buildingObject, string buildingId, int level, int oldVariantIndex, int newVariantIndex)
        {
            BuildingObject = buildingObject;
            BuildingId = buildingId;
            Level = level;
            OldVariantIndex = oldVariantIndex;
            NewVariantIndex = newVariantIndex;
        }
    }

    /// <summary>Published by M4_GridBuilding when a building is relocated for free to a new grid cell.</summary>
    public readonly struct BuildingRelocatedEvent
    {
        public readonly GameObject BuildingObject;
        public readonly string BuildingId;
        public readonly Vector2Int OldCell;
        public readonly Vector2Int NewCell;
        public readonly int RotationSteps;

        public BuildingRelocatedEvent(GameObject buildingObject, string buildingId, Vector2Int oldCell, Vector2Int newCell, int rotationSteps)
        {
            BuildingObject = buildingObject;
            BuildingId = buildingId;
            OldCell = oldCell;
            NewCell = newCell;
            RotationSteps = rotationSteps;
        }
    }

    /// <summary>Published by M4_GridBuilding when a building is demolished and its footprint cleared.</summary>
    public readonly struct BuildingDemolishedEvent
    {
        public readonly GameObject BuildingObject;
        public readonly string BuildingId;
        public readonly Vector2Int PrimaryCell;

        public BuildingDemolishedEvent(GameObject buildingObject, string buildingId, Vector2Int primaryCell)
        {
            BuildingObject = buildingObject;
            BuildingId = buildingId;
            PrimaryCell = primaryCell;
        }
    }

    /// <summary>Published by M4_GridBuilding when a 2m road tile is painted or erased.</summary>
    public readonly struct RoadNetworkChangedEvent
    {
        public readonly Vector2Int PrimaryCell;
        public readonly string StyleId;
        public readonly bool Added;

        public RoadNetworkChangedEvent(Vector2Int primaryCell, string styleId, bool added)
        {
            PrimaryCell = primaryCell;
            StyleId = styleId;
            Added = added;
        }
    }

    /// <summary>Published by M4_GridBuilding when a 1m/2m decoration is placed or removed.</summary>
    public readonly struct DecorChangedEvent
    {
        public readonly GameObject DecorObject;
        public readonly string DecorId;
        public readonly Vector2Int SubCell;
        public readonly bool Added;

        public DecorChangedEvent(GameObject decorObject, string decorId, Vector2Int subCell, bool added)
        {
            DecorObject = decorObject;
            DecorId = decorId;
            SubCell = subCell;
            Added = added;
        }
    }

    /// <summary>Published by M4_GridBuilding after an incremental NavMesh update completes.</summary>
    public readonly struct NavMeshUpdatedEvent
    {
        public readonly int RebuildCount;
        public readonly float DurationMs;

        public NavMeshUpdatedEvent(int rebuildCount, float durationMs)
        {
            RebuildCount = rebuildCount;
            DurationMs = durationMs;
        }
    }

    /// <summary>Published by M4_GridBuilding when non-road terrain ground materials are painted or filled.</summary>
    public readonly struct GroundMaterialChangedEvent
    {
        public readonly Vector2Int PrimaryCell;
        public readonly string GroundId;
        public readonly int BrushSize;
        public readonly bool FilledAll;

        public GroundMaterialChangedEvent(Vector2Int primaryCell, string groundId, int brushSize, bool filledAll)
        {
            PrimaryCell = primaryCell;
            GroundId = groundId;
            BrushSize = brushSize;
            FilledAll = filledAll;
        }
    }
}
