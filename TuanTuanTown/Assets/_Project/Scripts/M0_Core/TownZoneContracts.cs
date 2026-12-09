using UnityEngine;

namespace TuanTuanTown.Core
{
    public readonly struct MapBoundsChangedEvent
    {
        public readonly int UnlockedTier;
        public readonly string ZoneDisplayName;
        public readonly Vector2 WorldMin;
        public readonly Vector2 WorldMax;
        public readonly RectInt UnlockedPrimaryRect;

        public MapBoundsChangedEvent(int unlockedTier, string zoneDisplayName, Vector2 worldMin, Vector2 worldMax,
            RectInt unlockedPrimaryRect)
        {
            UnlockedTier = unlockedTier;
            ZoneDisplayName = zoneDisplayName;
            WorldMin = worldMin;
            WorldMax = worldMax;
            UnlockedPrimaryRect = unlockedPrimaryRect;
        }
    }

    public interface ITownZoneService
    {
        int UnlockedTier { get; }
        int MaxTier { get; }
        Vector2 CurrentWorldMin { get; }
        Vector2 CurrentWorldMax { get; }
        string GetZoneDisplayName(int tier);
        bool CanUnlockNextZone(out int nextTier, out string reason);
        bool TryUnlockNextZone(out string message);
    }

    public static class TownZoneServiceRegistry
    {
        private static ITownZoneService _current;

        public static ITownZoneService Current => _current is Object owner && owner == null ? null : _current;

        public static void Register(ITownZoneService service) => _current = service;

        public static void Unregister(ITownZoneService service)
        {
            if (ReferenceEquals(_current, service)) _current = null;
        }
    }
}
