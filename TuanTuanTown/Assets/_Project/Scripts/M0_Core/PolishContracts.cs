using System;
using UnityEngine;

namespace TuanTuanTown.Core
{
    /// <summary>
    /// Cross-scene session launch request handed from MainMenu to Town_Release without tight coupling.
    /// </summary>
    public static class TownSessionLaunchRequest
    {
        private static int _seedSalt;

        public static string PendingLoadSlotKey { get; private set; }
        public static bool StartFreshNewGame { get; private set; }
        public static string SaveDirectoryOverride { get; private set; }
        public static int PendingMapSeed { get; private set; }

        public static int GenerateFreshRandomSeed()
        {
            unchecked
            {
                _seedSalt++;
                int h = Guid.NewGuid().GetHashCode() ^ Environment.TickCount ^ (_seedSalt * 7919);
                int positive = (h & 0x7FFFFFFF) % 899999 + 100000;
                return positive;
            }
        }

        public static void RequestNewGame(string saveDirectoryOverride = null, int mapSeed = 0)
        {
            PendingLoadSlotKey = null;
            StartFreshNewGame = true;
            SaveDirectoryOverride = saveDirectoryOverride;
            PendingMapSeed = mapSeed > 0 ? mapSeed : GenerateFreshRandomSeed();
        }

        public static void RequestLoadSlot(string slotKey, string saveDirectoryOverride = null)
        {
            PendingLoadSlotKey = string.IsNullOrWhiteSpace(slotKey) ? null : slotKey.Trim();
            StartFreshNewGame = false;
            SaveDirectoryOverride = saveDirectoryOverride;
            PendingMapSeed = 0;
        }

        public static void Consume(out string loadSlotKey, out bool startFresh, out string saveDirOverride)
        {
            Consume(out loadSlotKey, out startFresh, out saveDirOverride, out _);
        }

        public static void Consume(out string loadSlotKey, out bool startFresh, out string saveDirOverride, out int mapSeed)
        {
            loadSlotKey = PendingLoadSlotKey;
            startFresh = StartFreshNewGame;
            saveDirOverride = SaveDirectoryOverride;
            mapSeed = PendingMapSeed;
            PendingLoadSlotKey = null;
            StartFreshNewGame = false;
            SaveDirectoryOverride = null;
            PendingMapSeed = 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            PendingLoadSlotKey = null;
            StartFreshNewGame = false;
            SaveDirectoryOverride = null;
            PendingMapSeed = 0;
        }
    }

    /// <summary>Published when any Cozy UI button is clicked so M8 audio plays a soft tap.</summary>
    public readonly struct UiButtonClickAudioEvent
    {
        public readonly float PitchScale;

        public UiButtonClickAudioEvent(float pitchScale = 1f)
        {
            PitchScale = pitchScale;
        }
    }

    /// <summary>Published by M7 fireworks VFX when a rocket launches into the night sky.</summary>
    public readonly struct FireworkLaunchAudioEvent
    {
        public readonly Vector3 WorldPosition;

        public FireworkLaunchAudioEvent(Vector3 worldPosition)
        {
            WorldPosition = worldPosition;
        }
    }

    /// <summary>Published by M7 fireworks VFX when a firework bursts into sparks.</summary>
    public readonly struct FireworkBurstAudioEvent
    {
        public readonly Vector3 WorldPosition;

        public FireworkBurstAudioEvent(Vector3 worldPosition)
        {
            WorldPosition = worldPosition;
        }
    }

    /// <summary>Published when the player customizes a Tuanzi's name, head plant, or candy body tint.</summary>
    public readonly struct TuanziCustomizedEvent
    {
        public readonly GameObject TuanziObject;
        public readonly string NewName;
        public readonly int PlantId;
        public readonly int TintPresetIndex;

        public TuanziCustomizedEvent(GameObject tuanziObject, string newName, int plantId, int tintPresetIndex)
        {
            TuanziObject = tuanziObject;
            NewName = newName;
            PlantId = plantId;
            TintPresetIndex = tintPresetIndex;
        }
    }

    /// <summary>Published when Photo Mode saves a clean screenshot to disk.</summary>
    public readonly struct PhotoCapturedEvent
    {
        public readonly string FilePath;

        public PhotoCapturedEvent(string filePath)
        {
            FilePath = filePath;
        }
    }

    /// <summary>Published by M8_UI_Audio_Polish when a healing achievement is unlocked.</summary>
    public readonly struct AchievementUnlockedEvent
    {
        public readonly string AchievementId;
        public readonly string Title;
        public readonly string Description;

        public AchievementUnlockedEvent(string achievementId, string title, string description)
        {
            AchievementId = achievementId;
            Title = title;
            Description = description;
        }
    }

    /// <summary>Published when a lightweight new-player tutorial step completes.</summary>
    public readonly struct TutorialStepCompletedEvent
    {
        public readonly int StepIndex;
        public readonly string StepTitle;
        public readonly bool AllCompleted;

        public TutorialStepCompletedEvent(int stepIndex, string stepTitle, bool allCompleted)
        {
            StepIndex = stepIndex;
            StepTitle = stepTitle;
            AllCompleted = allCompleted;
        }
    }

    /// <summary>Published when a player opens a major HUD panel (e.g. Overview, Warehouse, Milestones).</summary>
    public readonly struct HudPanelOpenedEvent
    {
        public readonly string PanelName;

        public HudPanelOpenedEvent(string panelName)
        {
            PanelName = panelName;
        }
    }

    /// <summary>Emotional flavor of a Tuanzi gibberish mumble utterance, analyzed by M8 procedural voice.</summary>
    public enum TuanziVoiceTone
    {
        Neutral = 0,
        Happy = 1,
        Curious = 2,
        Exclaim = 3,
        Work = 4,
        Hungry = 5,
        Sleepy = 6,
        Pout = 7,
        Panic = 8,
        Dizzy = 9,
        Cheer = 10
    }

    /// <summary>Published when a Tuanzi wants to babble its cute gibberish voice; consumed by M8_UI_Audio_Polish.</summary>
    public readonly struct TuanziVoiceUtteranceEvent
    {
        public readonly GameObject TuanziObject;
        public readonly int VoiceSeed;
        public readonly string Text;
        public readonly TuanziVoiceTone Tone;
        public readonly Vector3 WorldPosition;
        public readonly float Priority;
        public readonly float PitchOffset;
        public readonly float TempoMultiplier;

        public TuanziVoiceUtteranceEvent(GameObject tuanziObject, int voiceSeed, string text,
            TuanziVoiceTone tone, Vector3 worldPosition, float priority = 0.5f,
            float pitchOffset = 0f, float tempoMultiplier = 1f)
        {
            TuanziObject = tuanziObject;
            VoiceSeed = voiceSeed;
            Text = text;
            Tone = tone;
            WorldPosition = worldPosition;
            Priority = priority;
            PitchOffset = pitchOffset;
            TempoMultiplier = tempoMultiplier > 0.25f ? tempoMultiplier : 1f;
        }
    }
}
