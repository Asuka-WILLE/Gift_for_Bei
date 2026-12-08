using System.Collections.Generic;
using UnityEngine;

namespace TuanTuanTown.Core
{
    /// <summary>
    /// Decoupled registry for all active IGrabDropZone targets (S2 test rings and M5 building drop zones),
    /// allowing M3_GrabPhysics to detect and adsorb Tuanzis onto any module's drop zone via interface only.
    /// </summary>
    public static class GrabDropZoneRegistry
    {
        private static readonly List<IGrabDropZone> ActiveZonesList = new List<IGrabDropZone>(32);

        public static IReadOnlyList<IGrabDropZone> ActiveZones
        {
            get
            {
                PruneDead();
                return ActiveZonesList;
            }
        }

        public static void Register(IGrabDropZone zone)
        {
            if (!IsAlive(zone)) return;
            PruneDead();
            if (!ContainsReference(zone))
            {
                ActiveZonesList.Add(zone);
            }
        }

        public static void Unregister(IGrabDropZone zone)
        {
            if (ReferenceEquals(zone, null)) return;
            for (int i = ActiveZonesList.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(ActiveZonesList[i], zone))
                {
                    ActiveZonesList.RemoveAt(i);
                }
            }
        }

        private static bool ContainsReference(IGrabDropZone zone)
        {
            for (int i = 0; i < ActiveZonesList.Count; i++)
            {
                if (ReferenceEquals(ActiveZonesList[i], zone)) return true;
            }
            return false;
        }

        public static IGrabDropZone FindBestZoneAt(Vector3 worldPos, GameObject grabbable, float edgeForgiveness = 0.20f)
        {
            PruneDead();
            IGrabDropZone best = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < ActiveZonesList.Count; i++)
            {
                var z = ActiveZonesList[i];
                if (!IsAlive(z) || !z.CanAccept(grabbable)) continue;
                float effectiveR = z.CaptureRadius + edgeForgiveness;
                Vector3 center = z.CenterPosition;
                Vector2 d = new Vector2(worldPos.x - center.x, worldPos.z - center.z);
                float distSq = d.sqrMagnitude;
                if (distSq <= effectiveR * effectiveR && distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    best = z;
                }
            }
            return best;
        }

        public static void Clear()
        {
            ActiveZonesList.Clear();
        }

        public static bool IsAlive(IGrabDropZone zone)
        {
            if (zone == null) return false;
            return !(zone is UnityEngine.Object uo) || uo != null;
        }

        private static void PruneDead()
        {
            for (int i = ActiveZonesList.Count - 1; i >= 0; i--)
            {
                if (!IsAlive(ActiveZonesList[i]))
                {
                    ActiveZonesList.RemoveAt(i);
                }
            }
        }
    }
}
