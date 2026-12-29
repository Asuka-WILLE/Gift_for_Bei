using System;
using TuanTuanTown.Core;
using UnityEngine;

namespace TuanTuanTown.WorldLoop
{
    [Serializable]
    public sealed class TechDefinition
    {
        public TownTechId techId;
        public string title;
        public string summary;
        public string detail;
        public int goldCost;
        public int heartCost;

        public ResourceAmount[] BuildCosts()
        {
            return new[]
            {
                new ResourceAmount(TownResourceType.Gold, Mathf.Max(0, goldCost)),
                new ResourceAmount(TownResourceType.HappyHeart, Mathf.Max(0, heartCost))
            };
        }
    }

    /// <summary>
    /// Data-driven configuration for S8 M7_WorldLoop:
    /// Light Day/Night cycle, 3 healing weathers, 5 gentle comedic random events, and 4 Research Institute techs.
    /// </summary>
    [CreateAssetMenu(fileName = "WorldLoopConfig_S8", menuName = "TuanTuanTown/WorldLoop/World Loop Config")]
    public class WorldLoopConfigSO : ScriptableObject
    {
        [Header("Light Day / Night Cycle (GDD 5.1)")]
        [Tooltip("Full game day duration in simulated seconds (GDD: ~360s = 4.5m day + 1.5m dusk/night).")]
        public float dayDurationSeconds = 360f;
        [Range(0f, 1f)] public float initialNormalizedTime = 0.22f;
        [Range(0f, 1f)] public float duskStartTime = 0.62f;
        [Range(0f, 1f)] public float nightStartTime = 0.74f;
        [Range(0f, 1f)] public float dawnEndTime = 0.08f;
        [Range(0f, 1f)] public float skipNightTargetTime = 0.14f;
        public float dayNightGlowStrength = 0.08f;
        public float nightGlowStrength = 1.95f;
        public float streetLampLightIntensity = 2.6f;
        public float streetLampLightRange = 8.5f;
        public int maxDynamicLampLights = 8;

        [Header("3 Healing Weathers")]
        public bool autoCycleWeather = true;
        public float weatherDurationMin = 95f;
        public float weatherDurationMax = 150f;
        public float sunShowerFarmSpeedMultiplier = 1.50f;
        public float playfulWindWorkshopSpeedMultiplier = 1.35f;
        public float windGustIntervalSeconds = 7.5f;
        public float windTumbleDurationSeconds = 2.1f;
        public float windTumbleSpeed = 4.2f;

        [Header("5 Gentle Comedic Random Events")]
        public bool autoTriggerEvents = true;
        public float eventCooldownMin = 110f;
        public float eventCooldownMax = 180f;
        public float sleepyWaveDuration = 45f;
        public float lostCaravanDuration = 90f;
        public float bigAppetiteDuration = 60f;
        public float rainbowFestivalDuration = 60f;
        public float mysteriousVisitorDuration = 90f;
        public float bigAppetiteSatietyDrainMultiplier = 2.0f;
        public float bigAppetiteWellFedWorkMultiplier = 2.0f;
        public float rainbowFestivalProductionMultiplier = 2.0f;

        [Header("Research Institute Tech Tree")]
        public bool requireResearchInstitute = true;
        public float pavedRoadBonusMultiplier = 1.30f;
        public float handcartOutputMultiplier = 2.0f;
        public float wakeupMegaphoneCooldownSeconds = 12f;
        public float smartAutoScheduleIntervalSeconds = 3.0f;
        public TechDefinition[] techs = Array.Empty<TechDefinition>();

        public TechDefinition FindTech(TownTechId id)
        {
            if (techs != null)
            {
                for (int i = 0; i < techs.Length; i++)
                {
                    if (techs[i] != null && techs[i].techId == id) return techs[i];
                }
            }
            return null;
        }

        public void PopulateDefaults()
        {
            dayDurationSeconds = 360f;
            initialNormalizedTime = 0.22f;
            duskStartTime = 0.62f;
            nightStartTime = 0.74f;
            dawnEndTime = 0.08f;
            skipNightTargetTime = 0.14f;
            dayNightGlowStrength = 0.08f;
            nightGlowStrength = 1.95f;
            streetLampLightIntensity = 2.6f;
            streetLampLightRange = 8.5f;
            maxDynamicLampLights = 8;

            autoCycleWeather = true;
            weatherDurationMin = 95f;
            weatherDurationMax = 150f;
            sunShowerFarmSpeedMultiplier = 1.50f;
            playfulWindWorkshopSpeedMultiplier = 1.35f;
            windGustIntervalSeconds = 7.5f;
            windTumbleDurationSeconds = 2.1f;
            windTumbleSpeed = 4.2f;

            autoTriggerEvents = true;
            eventCooldownMin = 110f;
            eventCooldownMax = 180f;
            sleepyWaveDuration = 45f;
            lostCaravanDuration = 90f;
            bigAppetiteDuration = 60f;
            rainbowFestivalDuration = 60f;
            mysteriousVisitorDuration = 90f;
            bigAppetiteSatietyDrainMultiplier = 2.0f;
            bigAppetiteWellFedWorkMultiplier = 2.0f;
            rainbowFestivalProductionMultiplier = 2.0f;

            requireResearchInstitute = true;
            pavedRoadBonusMultiplier = 1.30f;
            handcartOutputMultiplier = 2.0f;
            wakeupMegaphoneCooldownSeconds = 12f;
            smartAutoScheduleIntervalSeconds = 3.0f;

            techs = new[]
            {
                new TechDefinition
                {
                    techId = TownTechId.PavedRoadBoost,
                    title = "铺路提速",
                    summary = "道路移速额外 +30%",
                    detail = "改良路面铺装工艺，团子在道路上奔跑更轻快，通勤效率大幅提升。",
                    goldCost = 40,
                    heartCost = 4
                },
                new TechDefinition
                {
                    techId = TownTechId.HandcartHaul,
                    title = "搬运小推车",
                    summary = "单次产出与运量 ×2",
                    detail = "为工坊与农田配备软萌木质小推车，每次产出周期可多搬运一倍成品。",
                    goldCost = 65,
                    heartCost = 6
                },
                new TechDefinition
                {
                    techId = TownTechId.WakeupMegaphone,
                    title = "早操唤醒广播喇叭",
                    summary = "一键唤醒全镇摸鱼/犯困团子",
                    detail = "在广场架设元气早操喇叭，按下即可一键叫醒全镇打盹与鼓腮小罢工的团子。",
                    goldCost = 80,
                    heartCost = 8
                },
                new TechDefinition
                {
                    techId = TownTechId.SmartAutoSchedule,
                    title = "智能自动排班表",
                    summary = "自动补位，保留约两成自由镇民",
                    detail = "启用研究院自动排班系统，每 3 秒自动把空闲团子补位到有空缺的产线岗位。",
                    goldCost = 110,
                    heartCost = 12
                }
            };
        }
    }
}
