using System;
using UnityEngine;

namespace TuanTuanTown.TuanziAI
{
    /// <summary>
    /// Data-driven configuration for Tuanzi AI navigation, three needs (Satiety/Stamina/Mood),
    /// GDD efficiency multipliers, slack-sleep triggers, and bubble cooldowns.
    /// </summary>
    [CreateAssetMenu(fileName = "TuanziNeedsConfig", menuName = "TuanTuanTown/TuanziAI/Needs & AI Config")]
    public class TuanziNeedsConfigSO : ScriptableObject
    {
        [Header("Navigation & Road Bonus")]
        public float baseMoveSpeed = 2.35f;
        public float roadSpeedMultiplier = 1.35f;
        public float wanderRadius = 11.5f;
        public Vector2 playableBoundsMin = new Vector2(-27.4f, -27.4f);
        public Vector2 playableBoundsMax = new Vector2(27.4f, 27.4f);

        [Header("Three Needs Thresholds (0 - 100)")]
        public float energeticThreshold = 70f;
        public float hungryThreshold = 25f;
        public float exhaustedThreshold = 20f;
        public float poutThreshold = 25f;

        [Header("Efficiency & Speed Modifiers (GDD 2.2)")]
        public float energeticWorkMultiplier = 1.20f;
        public float hungryMoveMultiplier = 0.50f;
        public float hungryWorkMultiplier = 0.50f;

        [Header("Drain Rates (per simulated second)")]
        public float workSatietyDrain = 1.10f;
        public float workStaminaDrain = 1.35f;
        public float workMoodDrain = 0.80f;
        public float moveSatietyDrain = 0.45f;
        public float moveStaminaDrain = 0.40f;
        public float idleMoodDrain = 0.22f;

        [Header("Recovery Rates & Targets")]
        public float eatRecoveryPerSec = 26f;
        public float eatTargetSatiety = 88f;
        public float cottageRestStaminaPerSec = 20f;
        public float cottageRestMoodPerSec = 10f;
        public float restTargetStamina = 90f;
        public float slackSleepStaminaPerSec = 8.5f;
        public float slackMinDuration = 5.5f;
        public float slackWakeStamina = 65f;
        public float grabWakeMinStamina = 45f;
        public float grabWakeGraceSeconds = 8.0f;
        public float poutStrikeDuration = 15.0f;
        public float poutRecoverMood = 60f;
        public float plazaCheerMoodPerSec = 22f;

        [Header("Playful Slacking & Quip Cadence")]
        public float slackCheckInterval = 11.0f;
        [Range(0f, 1f)] public float slackChanceBelowHalfStamina = 0.32f;
        public float ambientQuipIntervalMin = 6.5f;
        public float ambientQuipIntervalMax = 13.5f;
        public float bubbleDefaultDuration = 3.2f;
    }

    /// <summary>Mutable runtime 3-need container for a single Tuanzi (Satiety, Stamina, Mood 0..100).</summary>
    [Serializable]
    public class TuanziNeedsState
    {
        [Range(0f, 100f)] public float satiety = 88f;
        [Range(0f, 100f)] public float stamina = 88f;
        [Range(0f, 100f)] public float mood = 88f;

        /// <summary>Clamps satiety, stamina, and mood within [0, 100].</summary>
        public void ClampAll()
        {
            satiety = Mathf.Clamp(satiety, 0f, 100f);
            stamina = Mathf.Clamp(stamina, 0f, 100f);
            mood = Mathf.Clamp(mood, 0f, 100f);
        }

        /// <summary>Returns true when all three needs meet or exceed the energetic bonus threshold.</summary>
        public bool IsEnergetic(TuanziNeedsConfigSO cfg)
        {
            float th = cfg != null ? cfg.energeticThreshold : 70f;
            return satiety >= th && stamina >= th && mood >= th;
        }

        /// <summary>Returns true when satiety falls below the hungry slowdown threshold.</summary>
        public bool IsHungry(TuanziNeedsConfigSO cfg)
        {
            float th = cfg != null ? cfg.hungryThreshold : 25f;
            return satiety < th;
        }

        /// <summary>Returns true when stamina falls below the exhaustion slack-sleep threshold.</summary>
        public bool IsExhausted(TuanziNeedsConfigSO cfg)
        {
            float th = cfg != null ? cfg.exhaustedThreshold : 20f;
            return stamina < th;
        }

        /// <summary>Returns true when mood falls below the pout-strike threshold.</summary>
        public bool IsPouting(TuanziNeedsConfigSO cfg)
        {
            float th = cfg != null ? cfg.poutThreshold : 25f;
            return mood < th;
        }

        /// <summary>Returns the GDD work speed/efficiency multiplier (0.5x hungry, 1.2x energetic, or 1.0x).</summary>
        public float GetWorkEfficiencyMultiplier(TuanziNeedsConfigSO cfg)
        {
            if (IsHungry(cfg)) return cfg != null ? cfg.hungryWorkMultiplier : 0.50f;
            if (IsEnergetic(cfg)) return cfg != null ? cfg.energeticWorkMultiplier : 1.20f;
            return 1.0f;
        }

        /// <summary>Returns the movement speed multiplier from satiety (0.5x when hungry).</summary>
        public float GetMoveSpeedMultiplier(TuanziNeedsConfigSO cfg)
        {
            if (IsHungry(cfg)) return cfg != null ? cfg.hungryMoveMultiplier : 0.50f;
            return 1.0f;
        }
    }
}
