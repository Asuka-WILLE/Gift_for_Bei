using System;
using UnityEngine;

namespace TuanTuanTown.Core
{
    /// <summary>Healing weather states managed by M7_WorldLoop.</summary>
    public enum WorldWeatherType
    {
        Sunny = 0,
        SunShower = 1,
        PlayfulWind = 2,
        Snowfall = 3
    }

    /// <summary>Gentle comedic random events (zero destructive penalties) managed by M7_WorldLoop. 0..5 are original S8 baseline IDs.</summary>
    public enum WorldEventType
    {
        None = 0,
        AfternoonSleepyWave = 1,
        LostCaravan = 2,
        BigAppetiteDay = 3,
        RainbowHarvestFestival = 4,
        MysteriousVisitor = 5,
        HarvestMarket = 6,
        MeteorShowerWish = 7,
        MilkTeaBogo = 8,
        KiteWindDay = 9,
        FoodCriticVisit = 10,
        TuanziTugOfWar = 11,
        SakuraPetalsDrift = 12,
        GoldenSunbeam = 13,
        BakerMidnightOven = 14,
        BlindBoxCraze = 15,
        OnsenFreePass = 16,
        FireflyEvening = 17,
        MochiVolleyContest = 18,
        WoodFair = 19,
        GemRush = 20,
        BuilderRelay = 21,
        SoupNight = 22,
        GlassDay = 23,
        BerrySwap = 24,
        Tornado = 25
    }

    /// <summary>Practical Research Institute technologies unlocked with Gold + HappyHeart.</summary>
    public enum TownTechId
    {
        PavedRoadBoost = 0,
        HandcartHaul = 1,
        WakeupMegaphone = 2,
        SmartAutoSchedule = 3,
        Shelving = 4, NightFreight = 5, ExpressRoad = 6,
        CropRotation = 7, Orchard = 8, Pasture = 9, Baking = 10, TeaBlending = 11,
        Forestry = 12, Quarrying = 13, Handcraft = 14, Kiln = 15, Precision = 16,
        Nutrition = 17, WellFed = 18, FastDispatch = 19
    }

    /// <summary>
    /// Decoupled read-only modifier bridge exposed by M7_WorldLoop through M0_Core so
    /// M5_TuanziAI and M6_EconomyProd can react to weather, events, and tech without referencing M7.
    /// </summary>
    public interface IWorldLoopModifiers
    {
        int DayIndex { get; }
        float NormalizedTimeOfDay { get; }
        bool IsNightTime { get; }
        WorldWeatherType CurrentWeather { get; }
        WorldEventType ActiveEvent { get; }

        /// <summary>Extra multiplier applied on top of road movement speed (1.0 default, 1.30 with PavedRoadBoost).</summary>
        float RoadSpeedBonusMultiplier { get; }

        /// <summary>Multiplier applied to Tuanzi satiety drain (1.0 default, 2.0 during BigAppetiteDay).</summary>
        float SatietyDrainMultiplier { get; }

        /// <summary>Extra work efficiency multiplier when Tuanzi is well-fed (1.0 default, 2.0 during BigAppetiteDay).</summary>
        float WellFedWorkMultiplier { get; }

        /// <summary>When true (RainbowHarvestFestival), Tuanzi mood is locked at 100.</summary>
        bool LockMoodFull { get; }

        /// <summary>Returns production speed multiplier for a building from active weather &amp; events.</summary>
        float GetBuildingProductionSpeedMultiplier(string buildingId);

        /// <summary>Returns per-cycle output quantity multiplier (1.0 default, 2.0 with HandcartHaul).</summary>
        float GetBuildingOutputQuantityMultiplier(string buildingId);

        /// <summary>Returns true if the specified Research Institute technology has been unlocked.</summary>
        bool IsTechUnlocked(TownTechId techId);
    }

    /// <summary>Static locator for the active M7_WorldLoop modifier service.</summary>
    public static class TownWorldLoopRegistry
    {
        public static IWorldLoopModifiers Current { get; private set; }

        public static void Register(IWorldLoopModifiers service)
        {
            if (!IsAlive(service)) return;
            Current = service;
        }

        public static void Unregister(IWorldLoopModifiers service)
        {
            if (ReferenceEquals(Current, service)) Current = null;
        }

        public static bool IsAlive(IWorldLoopModifiers service)
        {
            if (ReferenceEquals(service, null)) return false;
            return !(service is UnityEngine.Object uo) || uo != null;
        }

        public static void Clear()
        {
            Current = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Current = null;
        }
    }

    // -------------------------------------------------------------------
    // S8: M7_WorldLoop Decoupled Lifecycle Events
    // -------------------------------------------------------------------

    public readonly struct DayNightChangedEvent
    {
        public readonly int DayIndex;
        public readonly float NormalizedTime;
        public readonly bool IsNight;
        public readonly string PhaseName;

        public DayNightChangedEvent(int dayIndex, float normalizedTime, bool isNight, string phaseName)
        {
            DayIndex = dayIndex;
            NormalizedTime = normalizedTime;
            IsNight = isNight;
            PhaseName = phaseName;
        }
    }

    public readonly struct WeatherChangedEvent
    {
        public readonly WorldWeatherType OldWeather;
        public readonly WorldWeatherType NewWeather;

        public WeatherChangedEvent(WorldWeatherType oldWeather, WorldWeatherType newWeather)
        {
            OldWeather = oldWeather;
            NewWeather = newWeather;
        }
    }

    public readonly struct WorldEventStartedEvent
    {
        public readonly WorldEventType EventType;
        public readonly string Title;
        public readonly string Description;
        public readonly float DurationSeconds;

        public WorldEventStartedEvent(WorldEventType eventType, string title, string description, float durationSeconds)
        {
            EventType = eventType;
            Title = title;
            Description = description;
            DurationSeconds = durationSeconds;
        }
    }

    public readonly struct WorldEventEndedEvent
    {
        public readonly WorldEventType EventType;
        public readonly string Title;
        public readonly bool CompletedByPlayer;
        public readonly string Summary;

        public WorldEventEndedEvent(WorldEventType eventType, string title, bool completedByPlayer, string summary)
        {
            EventType = eventType;
            Title = title;
            CompletedByPlayer = completedByPlayer;
            Summary = summary;
        }
    }

    public readonly struct TechUnlockedEvent
    {
        public readonly TownTechId TechId;
        public readonly string Title;

        public TechUnlockedEvent(TownTechId techId, string title)
        {
            TechId = techId;
            Title = title;
        }
    }

    public readonly struct WakeupBroadcastTriggeredEvent
    {
        public readonly int WokenCount;

        public WakeupBroadcastTriggeredEvent(int wokenCount)
        {
            WokenCount = wokenCount;
        }
    }

    public readonly struct MysteriousVisitorRecruitedEvent
    {
        public readonly string VisitorName;
        public readonly string Method;
        public readonly GameObject ResidentObject;

        public MysteriousVisitorRecruitedEvent(string visitorName, string method, GameObject residentObject)
        {
            VisitorName = visitorName;
            Method = method;
            ResidentObject = residentObject;
        }
    }

    // -------------------------------------------------------------------
    // S9: 5★ Wonder, Fireworks Celebration, Camera Orbit & Endless Sandbox
    // -------------------------------------------------------------------

    public interface ITownWonderService
    {
        int WonderStage { get; }
        bool IsWonderPlaced { get; }
        bool IsWonderComplete { get; }
        bool IsCelebrationActive { get; }
        bool HasGraduated { get; }
        bool IsEndlessSandbox { get; }
        int CelebrationCount { get; }
        Vector3 WonderWorldCenter { get; }
    }

    public static class TownWonderServiceRegistry
    {
        public static ITownWonderService Current { get; private set; }

        public static void Register(ITownWonderService service)
        {
            if (!IsAlive(service)) return;
            Current = service;
        }

        public static void Unregister(ITownWonderService service)
        {
            if (ReferenceEquals(Current, service)) Current = null;
        }

        public static bool IsAlive(ITownWonderService service)
        {
            if (ReferenceEquals(service, null)) return false;
            return !(service is UnityEngine.Object uo) || uo != null;
        }

        public static void Clear() => Current = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Current = null;
    }

    public readonly struct WonderStageAdvancedEvent
    {
        public readonly int OldStage;
        public readonly int NewStage;
        public readonly Vector3 WonderCenter;
        public readonly bool IsComplete;

        public WonderStageAdvancedEvent(int oldStage, int newStage, Vector3 wonderCenter, bool isComplete)
        {
            OldStage = oldStage;
            NewStage = newStage;
            WonderCenter = wonderCenter;
            IsComplete = isComplete;
        }
    }

    public readonly struct WonderVisualSyncRequestEvent
    {
        public readonly int TargetStage;
        public readonly bool PlayBounce;
        public readonly int BuildingInstanceId;

        public WonderVisualSyncRequestEvent(int targetStage, bool playBounce = true, int buildingInstanceId = 0)
        {
            TargetStage = targetStage;
            PlayBounce = playBounce;
            BuildingInstanceId = buildingInstanceId;
        }
    }

    public readonly struct FireworksCelebrationStartedEvent
    {
        public readonly Vector3 WonderCenter;
        public readonly bool IsFirstGraduation;

        public FireworksCelebrationStartedEvent(Vector3 wonderCenter, bool isFirstGraduation)
        {
            WonderCenter = wonderCenter;
            IsFirstGraduation = isFirstGraduation;
        }
    }

    public readonly struct FireworksCelebrationEndedEvent
    {
        public readonly bool ShowGraduationCard;
        public readonly bool EndlessSandboxActive;

        public FireworksCelebrationEndedEvent(bool showGraduationCard, bool endlessSandboxActive)
        {
            ShowGraduationCard = showGraduationCard;
            EndlessSandboxActive = endlessSandboxActive;
        }
    }

    public readonly struct EndlessSandboxEnteredEvent
    {
        public readonly int StarLevel;

        public EndlessSandboxEnteredEvent(int starLevel)
        {
            StarLevel = starLevel;
        }
    }

    public readonly struct CameraCinematicOrbitRequestEvent
    {
        public readonly bool Active;
        public readonly Vector3 Pivot;
        public readonly float Distance;
        public readonly float Pitch;
        public readonly float AngularSpeedDegPerSec;

        public CameraCinematicOrbitRequestEvent(bool active, Vector3 pivot, float distance = 26f, float pitch = 24f, float angularSpeedDegPerSec = 18f)
        {
            Active = active;
            Pivot = pivot;
            Distance = distance;
            Pitch = pitch;
            AngularSpeedDegPerSec = angularSpeedDegPerSec;
        }
    }
}
