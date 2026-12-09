using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuanTuanTown.Core
{
    /// <summary>
    /// Lightweight static registry of active ITownBuilding instances so M5_TuanziAI and
    /// M6_EconomyProd can discover placed/starter buildings with zero direct reference to M4_GridBuilding.
    /// </summary>
    public static class TownBuildingRegistry
    {
        private static readonly List<ITownBuilding> ActiveBuildings = new List<ITownBuilding>(32);

        public static IReadOnlyList<ITownBuilding> Buildings
        {
            get
            {
                PruneDead();
                return ActiveBuildings;
            }
        }

        public static event Action<ITownBuilding> OnRegistered;
        public static event Action<ITownBuilding> OnUnregistered;

        public static void Register(ITownBuilding building)
        {
            if (!IsAlive(building)) return;
            PruneDead();
            if (!ContainsReference(building))
            {
                ActiveBuildings.Add(building);
                NotifyBuildingChanged(ref OnRegistered, building);
            }
        }

        public static void Unregister(ITownBuilding building)
        {
            if (ReferenceEquals(building, null)) return;
            bool removed = false;
            for (int i = ActiveBuildings.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(ActiveBuildings[i], building))
                {
                    ActiveBuildings.RemoveAt(i);
                    removed = true;
                }
            }
            if (removed)
            {
                NotifyBuildingChanged(ref OnUnregistered, building);
            }
        }

        public static ITownBuilding FindByInstanceId(int instanceId)
        {
            PruneDead();
            for (int i = 0; i < ActiveBuildings.Count; i++)
            {
                if (ActiveBuildings[i].InstanceId == instanceId) return ActiveBuildings[i];
            }
            return null;
        }

        public static ITownBuilding FindByGameObject(GameObject go)
        {
            if (go == null) return null;
            PruneDead();
            for (int i = 0; i < ActiveBuildings.Count; i++)
            {
                if (ActiveBuildings[i].GameObject == go) return ActiveBuildings[i];
            }
            return null;
        }

        public static ITownBuilding FindByPrimaryCell(Vector2Int cell)
        {
            PruneDead();
            for (int i = 0; i < ActiveBuildings.Count; i++)
            {
                if (ActiveBuildings[i].PrimaryCell == cell) return ActiveBuildings[i];
            }
            return null;
        }

        public static void Clear()
        {
            ActiveBuildings.Clear();
        }

        private static void NotifyBuildingChanged(ref Action<ITownBuilding> handlers, ITownBuilding building)
        {
            if (handlers == null) return;
            foreach (Action<ITownBuilding> handler in handlers.GetInvocationList())
            {
                // EditMode verification can replace the scene after manually binding its listeners.
                if (handler.Target is UnityEngine.Object target && target == null)
                {
                    handlers -= handler;
                    continue;
                }
                handler(building);
            }
        }

        private static bool ContainsReference(ITownBuilding building)
        {
            for (int i = 0; i < ActiveBuildings.Count; i++)
            {
                if (ReferenceEquals(ActiveBuildings[i], building)) return true;
            }
            return false;
        }

        public static bool IsAlive(ITownBuilding b)
        {
            if (ReferenceEquals(b, null)) return false;
            return !(b is UnityEngine.Object uo) || uo != null;
        }

        private static void PruneDead()
        {
            for (int i = ActiveBuildings.Count - 1; i >= 0; i--)
            {
                if (!IsAlive(ActiveBuildings[i]))
                {
                    ActiveBuildings.RemoveAt(i);
                }
            }
        }
    }
}
