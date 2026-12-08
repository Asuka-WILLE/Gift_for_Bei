using UnityEngine;

namespace TuanTuanTown.Core
{
    // -------------------------------------------------------------------
    // S6: M6_EconomyProd / Workforce / UI Decoupled Lifecycle Events
    // -------------------------------------------------------------------

    /// <summary>Published by M4_GridBuilding when the selected building changes (null when deselected).</summary>
    public readonly struct BuildingSelectedEvent
    {
        public readonly GameObject BuildingObject;
        public readonly ITownBuilding Building;

        public BuildingSelectedEvent(GameObject buildingObject, ITownBuilding building)
        {
            BuildingObject = buildingObject;
            Building = building;
        }
    }

    /// <summary>Published by M6_EconomyProd whenever a resource stock changes.</summary>
    public readonly struct ResourceChangedEvent
    {
        public readonly TownResourceType Resource;
        public readonly int OldAmount;
        public readonly int NewAmount;
        public readonly int Delta;
        public readonly int Capacity;
        public readonly string Reason;

        public ResourceChangedEvent(TownResourceType resource, int oldAmount, int newAmount, int delta, int capacity, string reason)
        {
            Resource = resource;
            OldAmount = oldAmount;
            NewAmount = newAmount;
            Delta = delta;
            Capacity = capacity;
            Reason = reason;
        }
    }

    /// <summary>Published by M6_EconomyProd when a building finishes one production cycle.</summary>
    public readonly struct ProductionCompletedEvent
    {
        public readonly GameObject BuildingObject;
        public readonly string BuildingId;
        public readonly int BuildingInstanceId;
        public readonly TownResourceType OutputResource;
        public readonly int OutputAmount;
        public readonly int WorkerCount;
        public readonly float EffectiveMultiplier;

        public ProductionCompletedEvent(
            GameObject buildingObject,
            string buildingId,
            int buildingInstanceId,
            TownResourceType outputResource,
            int outputAmount,
            int workerCount,
            float effectiveMultiplier)
        {
            BuildingObject = buildingObject;
            BuildingId = buildingId;
            BuildingInstanceId = buildingInstanceId;
            OutputResource = outputResource;
            OutputAmount = outputAmount;
            WorkerCount = workerCount;
            EffectiveMultiplier = effectiveMultiplier;
        }
    }

    /// <summary>Published by M6_EconomyProd when population or population capacity changes.</summary>
    public readonly struct PopulationChangedEvent
    {
        public readonly int CurrentPopulation;
        public readonly int PopulationCapacity;
        public readonly string Reason;

        public PopulationChangedEvent(int currentPopulation, int populationCapacity, string reason)
        {
            CurrentPopulation = currentPopulation;
            PopulationCapacity = populationCapacity;
            Reason = reason;
        }
    }

    /// <summary>Published by any module to surface a clear toast / floating-text message.</summary>
    public readonly struct EconomyActionFeedbackEvent
    {
        public readonly string Message;
        public readonly bool IsWarning;
        public readonly Vector3 WorldPosition;
        public readonly bool HasWorldPosition;

        public EconomyActionFeedbackEvent(string message, bool isWarning, Vector3 worldPosition, bool hasWorldPosition)
        {
            Message = message;
            IsWarning = isWarning;
            WorldPosition = worldPosition;
            HasWorldPosition = hasWorldPosition;
        }
    }

    /// <summary>Published by M5_TuanziAI when a Tuanzi eats at a bakery (real bread or dry-ration fallback).</summary>
    public readonly struct TuanziConsumedFoodEvent
    {
        public readonly GameObject TuanziObject;
        public readonly GameObject BuildingObject;
        public readonly TownResourceType FoodType;
        public readonly int AmountConsumed;
        public readonly bool FallbackDryRation;

        public TuanziConsumedFoodEvent(GameObject tuanziObject, GameObject buildingObject, TownResourceType foodType, int amountConsumed, bool fallbackDryRation)
        {
            TuanziObject = tuanziObject;
            BuildingObject = buildingObject;
            FoodType = foodType;
            AmountConsumed = amountConsumed;
            FallbackDryRation = fallbackDryRation;
        }
    }

    /// <summary>Published by M5_TuanziAI when a worker's assigned building changes (Panel / DropZone / Direct).</summary>
    public readonly struct WorkforceAssignmentChangedEvent
    {
        public readonly GameObject WorkerObject;
        public readonly GameObject OldBuildingObject;
        public readonly GameObject NewBuildingObject;
        public readonly string Source;

        public WorkforceAssignmentChangedEvent(GameObject workerObject, GameObject oldBuildingObject, GameObject newBuildingObject, string source)
        {
            WorkerObject = workerObject;
            OldBuildingObject = oldBuildingObject;
            NewBuildingObject = newBuildingObject;
            Source = source;
        }
    }

    /// <summary>Published by M6_EconomyProd when the star-level milestone goal progress changes.</summary>
    public readonly struct MilestoneGoalUpdatedEvent
    {
        public readonly int StarLevel;
        public readonly int CompletedCount;
        public readonly int TotalCount;
        public readonly bool AllCompleted;

        public MilestoneGoalUpdatedEvent(int starLevel, int completedCount, int totalCount, bool allCompleted)
        {
            StarLevel = starLevel;
            CompletedCount = completedCount;
            TotalCount = totalCount;
            AllCompleted = allCompleted;
        }
    }
}
