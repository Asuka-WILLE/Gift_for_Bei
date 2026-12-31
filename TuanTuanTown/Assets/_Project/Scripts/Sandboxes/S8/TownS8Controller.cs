using System.Collections.Generic;
using System.IO;
using TuanTuanTown.Core;
using TuanTuanTown.Sandbox.S7;
using TuanTuanTown.UIAudioPolish;
using TuanTuanTown.WorldLoop;
using UnityEngine;

namespace TuanTuanTown.Sandbox.S8
{
    /// <summary>
    /// Formal playable S8 Town controller (extends TownS7Controller with M7_WorldLoop:
    /// Light Day/Night, 3 healing weathers, 5 gentle comedic random events, and 4 Research Institute techs).
    /// Debug triggers are tucked inside the hidden-by-default DevDebugOverlay so the player HUD stays clean.
    /// </summary>
    [DisallowMultipleComponent]
    public class TownS8Controller : TownS7Controller
    {
        [SerializeField] private WorldLoopManager worldLoop;
        [SerializeField] private WorldLoopConfigSO worldLoopConfig;

        private TownS8HudOverlay _worldHud;

        public WorldLoopManager WorldLoop => worldLoop;
        public TownS8HudOverlay WorldHud => _worldHud;

        public void ConfigureWorldLoop(WorldLoopManager manager, WorldLoopConfigSO config)
        {
            worldLoop = manager;
            worldLoopConfig = config;
        }

        protected override TownSaveStorage CreateStorage()
        {
            return new TownSaveStorage(Path.Combine(Application.persistentDataPath, "S8", "Saves"));
        }

        protected virtual bool ShowSandboxConsoleByDefault => false;

        protected override void OnAfterInitialized()
        {
            if (worldLoop == null)
            {
                worldLoop = FindObjectOfType<WorldLoopManager>();
            }
            if (worldLoop == null)
            {
                var go = new GameObject("WorldLoop");
                worldLoop = go.AddComponent<WorldLoopManager>();
            }

            if (worldLoopConfig != null)
            {
                worldLoop.SetConfig(worldLoopConfig);
            }

            Light sun = FindDirectionalSun();
            worldLoop.EnsureInitialized(
                Workforce,
                Economy,
                TuanziPrefab,
                TuanziRootTransform,
                sun,
                CameraController != null ? CameraController.ControlledCamera : null);
            worldLoop.SimulationSpeedMultiplier = SimSpeed;

            _worldHud = gameObject.AddComponent<TownS8HudOverlay>();
            _worldHud.Build(this, Hud, UiIconSet, includeSandboxConsole: ShowSandboxConsoleByDefault);

            RegisterWorldDebugEntries();
        }

        protected override void OnSimSpeedChanged(float speed)
        {
            if (worldLoop != null)
            {
                worldLoop.SimulationSpeedMultiplier = speed;
            }
        }

        public bool SkipNight()
        {
            if (worldLoop == null) return false;
            bool ok = worldLoop.SkipNight(out string msg);
            if (!ok) Feedback(false, msg);
            _worldHud?.Refresh();
            return ok;
        }

        public bool UnlockTech(TownTechId techId)
        {
            if (worldLoop == null) return false;
            bool ok = worldLoop.TryUnlockTech(techId, out _);
            _worldHud?.Refresh();
            return ok;
        }

        public bool TriggerWakeupBroadcast()
        {
            if (worldLoop == null) return false;
            bool ok = worldLoop.TryTriggerWakeupBroadcast(out _, out _);
            _worldHud?.Refresh();
            return ok;
        }

        public override bool HasSmartSchedule => worldLoop != null && worldLoop.TechTree != null && worldLoop.IsTechUnlocked(TownTechId.SmartAutoSchedule);
        public override bool SmartScheduleActive => HasSmartSchedule && worldLoop.TechTree.AutoScheduleEnabled;

        public override bool ToggleAutoSchedule()
        {
            if (worldLoop == null || worldLoop.TechTree == null || !worldLoop.IsTechUnlocked(TownTechId.SmartAutoSchedule))
                return false;
            worldLoop.TechTree.AutoScheduleEnabled = !worldLoop.TechTree.AutoScheduleEnabled;
            Feedback(true, worldLoop.TechTree.AutoScheduleEnabled ? "智能自动排班表已开启" : "智能自动排班表已暂停");
            _worldHud?.Refresh();
            return true;
        }

        public bool FeedAndRecruitVisitor()
        {
            if (worldLoop == null || worldLoop.RandomEvents == null) return false;
            bool ok = worldLoop.RandomEvents.TryRecruitVisitorByFeeding(out string msg);
            if (!ok) Feedback(false, msg);
            _worldHud?.Refresh();
            return ok;
        }

        public bool DeliverLostCaravan()
        {
            if (worldLoop == null || worldLoop.RandomEvents == null) return false;
            bool ok = worldLoop.RandomEvents.TryDeliverLostCaravanOrder(out string msg);
            if (!ok) Feedback(false, msg);
            _worldHud?.Refresh();
            return ok;
        }

        public void GrantResearchFundsForDebug()
        {
            Economy.Inventory.Add(TownResourceType.Gold, 300, "S8 科研测试补给", countAsProduced: false);
            Economy.Inventory.Add(TownResourceType.HappyHeart, 35, "S8 科研测试补给", countAsProduced: false);
            Feedback(true, "已补给 +300 金币、+35 快乐爱心");
            _worldHud?.Refresh();
        }

        private void RegisterWorldDebugEntries()
        {
            if (Hud == null || worldLoop == null) return;
            var entries = new List<DevDebugEntry>
            {
                new DevDebugEntry { Label = "切白天", Invoke = () => { worldLoop.SetTimeOfDay(0.24f); _worldHud?.Refresh(); }, IsActive = () => !worldLoop.IsNightTime },
                new DevDebugEntry { Label = "切夜景", Invoke = () => { worldLoop.SetTimeOfDay(0.84f); _worldHud?.Refresh(); }, IsActive = () => worldLoop.IsNightTime },
                new DevDebugEntry { Label = "晴天", Invoke = () => { worldLoop.SetWeather(WorldWeatherType.Sunny); _worldHud?.Refresh(); }, IsActive = () => worldLoop.CurrentWeather == WorldWeatherType.Sunny },
                new DevDebugEntry { Label = "太阳小雨", Invoke = () => { worldLoop.SetWeather(WorldWeatherType.SunShower); _worldHud?.Refresh(); }, IsActive = () => worldLoop.CurrentWeather == WorldWeatherType.SunShower },
                new DevDebugEntry { Label = "飘雪", Invoke = () => { worldLoop.SetWeather(WorldWeatherType.Snowfall); _worldHud?.Refresh(); }, IsActive = () => worldLoop.CurrentWeather == WorldWeatherType.Snowfall },
                new DevDebugEntry { Label = "小龙卷风", Invoke = () => { worldLoop.TriggerEvent(WorldEventType.Tornado); _worldHud?.Refresh(); }, IsActive = () => worldLoop.ActiveEvent == WorldEventType.Tornado },
                new DevDebugEntry { Label = "顽皮大风", Invoke = () => { worldLoop.SetWeather(WorldWeatherType.PlayfulWind); worldLoop.TriggerWindGustNow(); _worldHud?.Refresh(); }, IsActive = () => worldLoop.CurrentWeather == WorldWeatherType.PlayfulWind },
                new DevDebugEntry { Label = "犯困潮", Invoke = () => { worldLoop.TriggerEvent(WorldEventType.AfternoonSleepyWave); _worldHud?.Refresh(); }, IsActive = () => worldLoop.ActiveEvent == WorldEventType.AfternoonSleepyWave },
                new DevDebugEntry { Label = "迷路商队", Invoke = () => { worldLoop.TriggerEvent(WorldEventType.LostCaravan); _worldHud?.Refresh(); }, IsActive = () => worldLoop.ActiveEvent == WorldEventType.LostCaravan },
                new DevDebugEntry { Label = "大胃王日", Invoke = () => { worldLoop.TriggerEvent(WorldEventType.BigAppetiteDay); _worldHud?.Refresh(); }, IsActive = () => worldLoop.ActiveEvent == WorldEventType.BigAppetiteDay },
                new DevDebugEntry { Label = "彩虹丰收", Invoke = () => { worldLoop.TriggerEvent(WorldEventType.RainbowHarvestFestival); _worldHud?.Refresh(); }, IsActive = () => worldLoop.ActiveEvent == WorldEventType.RainbowHarvestFestival },
                new DevDebugEntry { Label = "神秘团子", Invoke = () => { worldLoop.TriggerEvent(WorldEventType.MysteriousVisitor); _worldHud?.Refresh(); }, IsActive = () => worldLoop.ActiveEvent == WorldEventType.MysteriousVisitor },
                new DevDebugEntry { Label = "补科研费", Invoke = GrantResearchFundsForDebug },
                new DevDebugEntry { Label = "跳过黑夜", Invoke = () => SkipNight() }
            };
            Hud.AppendDebugOverlayEntries(entries);
        }

        private static Light FindDirectionalSun()
        {
            var lights = FindObjectsOfType<Light>();
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].type == LightType.Directional) return lights[i];
            }
            return null;
        }
    }
}
