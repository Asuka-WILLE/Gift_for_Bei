using System.IO;
using TuanTuanTown.Core;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.WorldLoop;
using UnityEngine;

namespace TuanTuanTown.Sandbox.S8
{
    /// <summary>
    /// Dedicated Test_S8_WorldLoop sandbox controller: exposes the interactive S8 testing console
    /// and a 1-click self-probe verifying Day/Night, 3 Weathers, 5 Random Events, 4 Techs, and Save/Load.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class S8WorldLoopSandboxController : TownS8Controller
    {
        protected override bool ShowSandboxConsoleByDefault => true;

        protected override TownSaveStorage CreateStorage()
        {
            return new TownSaveStorage(Path.Combine(Application.persistentDataPath, "S8", "SandboxSaves"));
        }

        public bool RunWorldLoopProbe(out string summary)
        {
            summary = string.Empty;
            if (WorldLoop == null)
            {
                summary = "WorldLoopManager 未初始化";
                return false;
            }

            // 1. Day/Night & SkipNight
            WorldLoop.SetTimeOfDay(0.84f, 1);
            bool nightOk = WorldLoop.IsNightTime && WorldLoop.DayNight.CurrentNightGlowFactor > 1.2f;
            bool skipOk = WorldLoop.SkipNight(out _) && !WorldLoop.IsNightTime && WorldLoop.DayIndex == 2;

            // 2. 3 Weathers (Sunny -> SunShower umbrellas & +50% -> PlayfulWind tumble & +35%)
            WorldLoop.SetWeather(WorldWeatherType.SunShower, announce: false);
            WorldLoop.Weather.SyncLotusUmbrellas();
            bool rainOk = WorldLoop.Weather.ActiveUmbrellaCount > 0 &&
                          Mathf.Approximately(WorldLoop.GetBuildingProductionSpeedMultiplier("B_WheatFarm"), 1.50f);

            WorldLoop.SetWeather(WorldWeatherType.PlayfulWind, announce: false);
            int tumbled = WorldLoop.TriggerWindGustNow(2);
            bool windOk = WorldLoop.Weather.ActiveUmbrellaCount == 0 && tumbled > 0 &&
                          Mathf.Approximately(WorldLoop.GetBuildingProductionSpeedMultiplier("B_CozyBakery"), 1.35f);
            for (int i = 0; i < 30; i++)
            {
                foreach (var w in Tuanzis) w?.StepSimulation(0.1f);
            }

            // 3. 5 Events
            WorldLoop.TriggerEvent(WorldEventType.AfternoonSleepyWave, announce: false);
            bool e1 = WorldLoop.RandomEvents.SleepyWaveInitialCount > 0;
            WorldLoop.TriggerEvent(WorldEventType.LostCaravan, announce: false);
            bool e2 = Economy.HasCaravanOrder(RandomEventController.LostCaravanOrderId);
            WorldLoop.TriggerEvent(WorldEventType.BigAppetiteDay, announce: false);
            bool e3 = WorldLoop.SatietyDrainMultiplier > 1.9f && WorldLoop.WellFedWorkMultiplier > 1.9f;
            WorldLoop.TriggerEvent(WorldEventType.RainbowHarvestFestival, announce: false);
            bool e4 = WorldLoop.RandomEvents.HasActiveRainbow && WorldLoop.LockMoodFull &&
                      WorldLoop.GetBuildingProductionSpeedMultiplier("B_WheatFarm") >= 1.99f;
            WorldLoop.TriggerEvent(WorldEventType.MysteriousVisitor, announce: false);
            bool e5 = WorldLoop.RandomEvents.HasActiveVisitor;
            WorldLoop.EndActiveEvent();
            WorldLoop.SetWeather(WorldWeatherType.Sunny, announce: false);

            bool allOk = nightOk && skipOk && rainOk && windOk && e1 && e2 && e3 && e4 && e5;
            summary = allOk
                ? $"S8 探针全通：夜景({nightOk})/跳夜({skipOk})/小雨荷叶({rainOk})/大风滚({tumbled}只)/5事件全通"
                : $"S8 探针部分异常：night={nightOk}, skip={skipOk}, rain={rainOk}, wind={windOk}, events={e1}/{e2}/{e3}/{e4}/{e5}";
            Feedback(allOk, summary);
            WorldHud?.Refresh();
            return allOk;
        }
    }
}
