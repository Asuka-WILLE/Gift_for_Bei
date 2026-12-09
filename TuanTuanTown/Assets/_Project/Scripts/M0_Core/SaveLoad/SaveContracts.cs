using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuanTuanTown.Core
{
    public readonly struct GameWillSaveEvent { }

    public readonly struct GameWillRestoreEvent
    {
        public readonly string SlotKey;

        public GameWillRestoreEvent(string slotKey) => SlotKey = slotKey;
    }

    public readonly struct GameRestoredEvent
    {
        public readonly string SlotKey;
        public readonly bool Success;
        public readonly string Message;

        public GameRestoredEvent(string slotKey, bool success, string message)
        {
            SlotKey = slotKey;
            Success = success;
            Message = message;
        }
    }

    [Serializable]
    public sealed class TownTuanziSaveRecord
    {
        public string persistentId;
        public int instanceId;
        public string displayName;
        public Color bodyTint;
        public bool hasBodyTint;
        public string stateJson;
    }

    [Serializable]
    public struct TownCameraSavePose
    {
        public bool hasPose;
        public Vector3 pivot;
        public float distance;
        public float yaw;
        public float pitch;
    }

    [Serializable]
    public sealed class TownSaveEnvelope
    {
        public int saveVersion = TownSaveStorage.CurrentSaveVersion;
        public string slotKey;
        public string slotLabel;
        public string savedAtUtc;
        public float playTimeSeconds;
        public int starLevel;
        public int unlockedZoneTier;
        public int buildingCount;
        public int populationCount;
        public int populationCap;
        public float simSpeed = 1f;
        public int recruitCounter;
        public TownCameraSavePose cameraPose;
        public string gridStateJson;
        public string economyStateJson;
        public string worldLoopStateJson;
        public string wonderStateJson;
        public string polishStateJson;
        public List<TownTuanziSaveRecord> tuanzis = new List<TownTuanziSaveRecord>();
        public string payloadHash;
    }

    [Serializable]
    public sealed class TownSaveSlotSummary
    {
        public string slotKey;
        public string slotLabel;
        public string filePath;
        public bool exists;
        public bool isCorrupted;
        public string errorMessage;
        public int saveVersion;
        public string savedAtUtc;
        public int starLevel;
        public int unlockedZoneTier;
        public int buildingCount;
        public int populationCount;
        public int populationCap;
        public float playTimeSeconds;
    }

    public interface ITownPopulationSaveBridge
    {
        int RecruitCounter { get; set; }
        void CapturePopulation(List<TownTuanziSaveRecord> destination);
        bool CanRestorePopulation(int expectedCount, out string reason);
        void ClearAllPopulationImmediate();
        bool TryRestorePopulation(IReadOnlyList<TownTuanziSaveRecord> records, int recruitCounter, float simSpeed, out string error);
    }

    public interface ITownCameraSaveBridge
    {
        TownCameraSavePose CaptureCameraPose();
        void RestoreCameraPose(TownCameraSavePose pose);
    }

    public interface ITownEconomySaveInfo
    {
        int CurrentStarLevel { get; }
        int PopulationCapacity { get; }
        float SimulationSpeedMultiplier { get; set; }
    }

    /// <summary>
    /// Optional pre-validation contract implemented by ISaveable services so SaveLoadManager
    /// rejects malformed payloads BEFORE mutating any live scene state (preserving running cutscenes/animations).
    /// </summary>
    public interface ISaveableValidator
    {
        void ValidateStateJson(string json);
    }

    /// <summary>
    /// Optional pre-validation contract implemented by ITownPopulationSaveBridge so SaveLoadManager
    /// cross-validates population records against gridStateJson BEFORE mutating any live scene state.
    /// </summary>
    public interface ITownPopulationSaveValidator
    {
        void ValidatePopulationRecords(IReadOnlyList<TownTuanziSaveRecord> records, string gridStateJson);
    }

    public static class TownSaveServiceRegistry
    {
        public const string GridKey = "M4_GridBuilding";
        public const string EconomyKey = "M6_EconomyProd";
        public const string WorldLoopKey = "M7_WorldLoop";
        public const string WonderKey = "M7_WonderFireworks";
        public const string PolishKey = "M8_UI_Audio_Polish";

        private static readonly Dictionary<string, ISaveable> Saveables = new Dictionary<string, ISaveable>(StringComparer.Ordinal);
        private static ITownPopulationSaveBridge _population;
        private static ITownCameraSaveBridge _camera;

        public static ITownPopulationSaveBridge Population => GetLive(ref _population);
        public static ITownCameraSaveBridge Camera => GetLive(ref _camera);

        public static void Register(ISaveable saveable)
        {
            if (IsAlive(saveable)) Saveables[saveable.SaveKey] = saveable;
        }

        public static void Unregister(ISaveable saveable)
        {
            if (ReferenceEquals(saveable, null)) return;
            string key = saveable.SaveKey;
            if (ReferenceEquals(GetSaveable(key), saveable)) Saveables.Remove(key);
        }

        public static ISaveable GetSaveable(string key)
        {
            if (!Saveables.TryGetValue(key, out var saveable)) return null;
            if (IsAlive(saveable)) return saveable;
            Saveables.Remove(key);
            return null;
        }

        public static void RegisterPopulation(ITownPopulationSaveBridge bridge)
        {
            if (!IsAlive(bridge) || ReferenceEquals(Population, bridge)) return;
            _population = bridge;
            SaveLoadManager.BeginPlaySession();
        }

        public static void UnregisterPopulation(ITownPopulationSaveBridge bridge)
        {
            if (ReferenceEquals(_population, bridge)) _population = null;
        }

        public static void RegisterCamera(ITownCameraSaveBridge bridge)
        {
            if (IsAlive(bridge)) _camera = bridge;
        }

        public static void UnregisterCamera(ITownCameraSaveBridge bridge)
        {
            if (ReferenceEquals(_camera, bridge)) _camera = null;
        }

        private static T GetLive<T>(ref T service) where T : class
        {
            if (!IsAlive(service)) service = null;
            return service;
        }

        private static bool IsAlive(object service) => service != null && (!(service is UnityEngine.Object obj) || obj != null);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Saveables.Clear();
            _population = null;
            _camera = null;
        }
    }
}
