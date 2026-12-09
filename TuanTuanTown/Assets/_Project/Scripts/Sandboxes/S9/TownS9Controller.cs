using System.Collections.Generic;
using System.IO;
using System.Linq;
using TuanTuanTown.Core;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.Sandbox.S8;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.UIAudioPolish;
using TuanTuanTown.WorldLoop;
using UnityEngine;

namespace TuanTuanTown.Sandbox.S9
{
    /// <summary>
    /// Formal playable S9 Town controller (extends TownS8Controller with 4★~5★ Pack3 buildings,
    /// Zone 4 Commercial &amp; Wonder Highlands, Open-Air Onsen soaking, 3-Stage Dream Ferris Wheel Wonder,
    /// Grand Fireworks Celebration cutscene, 5★ Graduation Card, and Endless Sandbox Mode).
    /// </summary>
    [DisallowMultipleComponent]
    public class TownS9Controller : TownS8Controller
    {
        [SerializeField] private WonderAndCelebrationController wonderController;

        private TownS9HudOverlay _wonderHud;

        public WonderAndCelebrationController Wonder => wonderController;
        public TownS9HudOverlay WonderHud => _wonderHud;

        public void ConfigureWonder(WonderAndCelebrationController controller)
        {
            wonderController = controller;
        }

        protected override TownSaveStorage CreateStorage()
        {
            return new TownSaveStorage(Path.Combine(Application.persistentDataPath, "S9", "Saves"));
        }

        protected virtual bool ShowS9SandboxConsoleByDefault => false;

        protected override void OnAfterInitialized()
        {
            base.OnAfterInitialized();

            if (wonderController == null)
            {
                wonderController = FindObjectOfType<WonderAndCelebrationController>();
            }
            if (wonderController == null && WorldLoop != null)
            {
                wonderController = WorldLoop.gameObject.AddComponent<WonderAndCelebrationController>();
            }
            if (wonderController == null)
            {
                wonderController = new GameObject("WonderAndCelebration").AddComponent<WonderAndCelebrationController>();
            }

            wonderController.EnsureInitialized(WorldLoop, Economy, Workforce);
            wonderController.SimulationSpeedMultiplier = SimSpeed;

            _wonderHud = gameObject.AddComponent<TownS9HudOverlay>();
            _wonderHud.Build(this, Hud, UiIconSet, includeSandboxConsole: ShowS9SandboxConsoleByDefault);

            RegisterWonderDebugEntries();
        }

        protected override void OnSimSpeedChanged(float speed)
        {
            base.OnSimSpeedChanged(speed);
            if (wonderController != null)
            {
                wonderController.SimulationSpeedMultiplier = speed;
            }
        }

        public bool AdvanceWonderStage(bool bypassCost = false)
        {
            if (wonderController == null) return false;
            bool ok = wonderController.TryAdvanceWonderStage(out string msg, bypassCostForDebug: bypassCost);
            if (!ok) Feedback(false, msg);
            _wonderHud?.Refresh();
            Hud?.Refresh();
            return ok;
        }

        public bool ReplayFireworksCelebration()
        {
            if (wonderController == null) return false;
            bool ok = wonderController.TryReplayFireworksCelebration(out string msg);
            if (!ok) Feedback(false, msg);
            _wonderHud?.Refresh();
            return ok;
        }

        public void FinishCelebrationAndShowCard()
        {
            if (wonderController == null) return;
            bool showCard = !wonderController.IsEndlessSandbox;
            wonderController.StopFireworksCelebration(showGraduationCard: showCard);
            if (showCard) _wonderHud?.SetGraduationCardOpen(true);
            _wonderHud?.Refresh();
        }

        public void EnterEndlessSandbox()
        {
            if (wonderController == null) return;
            wonderController.EnterEndlessSandbox();
            _wonderHud?.SetGraduationCardOpen(false);
            _wonderHud?.Refresh();
            Hud?.Refresh();
        }

        public int SendTuanzisToOnsenForShowcase(int maxCount = 4)
        {
            var onsen = TownBuildingRegistry.Buildings.FirstOrDefault(b =>
                TownBuildingRegistry.IsAlive(b) && b.IsConstructed && b.BuildingId == "B_OnsenBathhouse");
            if (!TownBuildingRegistry.IsAlive(onsen))
            {
                Feedback(false, "小镇还没有建成露天温泉汤屋哦~");
                return 0;
            }
            int entered = 0;
            for (int i = 0; i < Tuanzis.Count && entered < maxCount; i++)
            {
                var t = Tuanzis[i];
                if (t == null || t.IsTemporaryVisitor) continue;
                if (t.TryEnterOnsenSoak(onsen, showQuip: entered < 2)) entered++;
            }
            wonderController?.Vfx?.SeedOnsenSteamImmediate();
            if (entered > 0) Feedback(true, $"{entered} 只团子正美滋滋泡露天温泉~ (^▽^)");
            return entered;
        }

        public void GrantS9MaterialsForDebug()
        {
            Economy.Inventory.Add(TownResourceType.Plank, 60, "S9 测试补给", countAsProduced: false);
            Economy.Inventory.Add(TownResourceType.Brick, 60, "S9 测试补给", countAsProduced: false);
            Economy.Inventory.Add(TownResourceType.StainedGlass, 40, "S9 测试补给", countAsProduced: false);
            Economy.Inventory.Add(TownResourceType.FineComponent, 40, "S9 测试补给", countAsProduced: false);
            Economy.Inventory.Add(TownResourceType.FireworkPack, 30, "S9 测试补给", countAsProduced: false);
            Economy.Inventory.Add(TownResourceType.CreamCake, 20, "S9 测试补给", countAsProduced: false);
            Economy.Inventory.Add(TownResourceType.DeluxeBento, 20, "S9 测试补给", countAsProduced: false);
            Economy.Inventory.Add(TownResourceType.Gold, 1500, "S9 测试补给", countAsProduced: false);
            Economy.Inventory.Add(TownResourceType.HappyHeart, 120, "S9 测试补给", countAsProduced: false);
            Feedback(true, "已补给全套 4★~5★ 彩绘玻璃/构件/烟花包/金币/爱心");
            _wonderHud?.Refresh();
            Hud?.Refresh();
        }

        private void RegisterWonderDebugEntries()
        {
            if (Hud == null || wonderController == null) return;
            var entries = new List<DevDebugEntry>
            {
                new DevDebugEntry { Label = "补 S9 建材", Invoke = GrantS9MaterialsForDebug },
                new DevDebugEntry { Label = "开片区 4", Invoke = () => { Economy.TrySetStarLevelAtLeast(4, out _); GridBuilding.SetUnlockedZoneTier(GridBuilding.MaxTier); _wonderHud?.Refresh(); Hud?.Refresh(); } },
                new DevDebugEntry { Label = "泡温泉体验", Invoke = () => SendTuanzisToOnsenForShowcase(4) },
                new DevDebugEntry { Label = "推进奇观", Invoke = () => AdvanceWonderStage(bypassCost: false) },
                new DevDebugEntry { Label = "放烟花庆典", Invoke = () => wonderController.StartFireworksCelebration(isFirstGraduation: !wonderController.HasGraduated) },
                new DevDebugEntry { Label = "无尽沙盒", Invoke = EnterEndlessSandbox }
            };
            Hud.AppendDebugOverlayEntries(entries);
        }
    }
}
