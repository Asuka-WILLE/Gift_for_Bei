using System.Collections.Generic;
using UnityEngine;

namespace TuanTuanTown.Core
{
    // Optional animation clock for scenery that reacts to a specific worker.
    public interface IStationMotion
    {
        bool IsAtOutdoorStation { get; }
        bool IsInsideBuildingInterior { get; }
        float WorkPhaseSeconds { get; }
        Transform RightWorkGrip { get; }
        Transform LeftWorkGrip { get; }
        float Recline { get; }
    }

    /// <summary>Read-only view of a worker (Tuanzi) exposed by M5_TuanziAI to M6_EconomyProd / UI.</summary>
    public interface ITownWorkerInfo
    {
        int WorkerId { get; }
        string DisplayName { get; }
        GameObject GameObject { get; }
        string ProfessionId { get; }
        string AIStateName { get; }
        bool IsActivelyWorking { get; }
        float WorkEfficiencyMultiplier { get; }
        ITownBuilding AssignedBuilding { get; }
        float Satiety { get; }
        float Stamina { get; }
        float Mood { get; }
    }

    /// <summary>
    /// Workforce contract implemented by M5_TuanziAI.TownWorkforceCoordinator. Used by the M6 dual-track
    /// panel (+/-) scheduling so it never needs to reference M5 directly.
    /// </summary>
    public interface IWorkforceService
    {
        int TotalWorkerCount { get; }
        void GetAllWorkers(List<ITownWorkerInfo> results);
        void GetWorkersAtBuilding(ITownBuilding building, List<ITownWorkerInfo> results);
        int GetAssignedWorkerCount(ITownBuilding building);
        int GetActiveWorkingCount(ITownBuilding building);

        bool TryAssignNextAvailableWorker(
            ITownBuilding building,
            bool allowReassignFromOtherBuilding,
            int maxSlots,
            out ITownWorkerInfo assignedWorker,
            out string failReason);

        bool TryUnassignOneWorker(ITownBuilding building, out ITownWorkerInfo unassignedWorker, out string failReason);
        bool TryAssignSpecificWorker(ITownWorkerInfo worker, ITownBuilding building, int maxSlots, out string failReason);
        bool TryUnassignSpecificWorker(ITownWorkerInfo worker, out string failReason);
        void RallyAndCheerAllWorkers(ITownBuilding plazaBuilding);
    }

    /// <summary>Static locator for the active IWorkforceService.</summary>
    public static class TownWorkforceServiceRegistry
    {
        public static IWorkforceService Current { get; private set; }

        public static void Register(IWorkforceService service)
        {
            if (!IsAlive(service)) return;
            Current = service;
        }

        public static void Unregister(IWorkforceService service)
        {
            if (ReferenceEquals(Current, service)) Current = null;
        }

        public static bool IsAlive(IWorkforceService s)
        {
            if (ReferenceEquals(s, null)) return false;
            return !(s is UnityEngine.Object uo) || uo != null;
        }

        public static void Clear()
        {
            Current = null;
        }
    }
}
