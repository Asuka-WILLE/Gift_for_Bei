using System.IO;
using System.Linq;
using TuanTuanTown.Core;
using TuanTuanTown.WorldLoop;
using UnityEngine;

namespace TuanTuanTown.Sandbox.S9
{
    /// <summary>
    /// Interactive Test_S9_WonderAndPack3 sandbox controller (displays the dedicated S9 test console).
    /// Formal Town_S9 uses TownS9Controller where the sandbox console is absent and DevDebugOverlay is hidden.
    /// </summary>
    public sealed class S9WonderSandboxController : TownS9Controller
    {
        protected override bool ShowS9SandboxConsoleByDefault => true;

        protected override void OnAfterInitialized()
        {
            base.OnAfterInitialized();
            // Test_S9_WonderAndPack3 pre-places the Pack3 Showcase Boulevard & Wonder Highlands in Zone 4,
            // so start the sandbox with Zone 4 unlocked (formal Town_S9 still begins at Zone 1).
            if (GridBuilding != null && GridBuilding.UnlockedTier < GridBuilding.MaxTier)
            {
                GridBuilding.SetUnlockedZoneTier(GridBuilding.MaxTier);
            }
            Hud?.Refresh();
            WonderHud?.Refresh();
        }

        protected override TownSaveStorage CreateStorage()
        {
            return new TownSaveStorage(Path.Combine(Application.persistentDataPath, "S9Sandbox", "Saves"));
        }

        public bool RunS9Probe(out string detail)
        {
            int bathers = SendTuanzisToOnsenForShowcase(4);
            GrantS9MaterialsForDebug();
            Economy.TrySetStarLevelAtLeast(4, out _);
            GridBuilding.SetUnlockedZoneTier(GridBuilding.MaxTier);

            while (Wonder.IsWonderPlaced && Wonder.WonderStage < 3)
            {
                if (!Wonder.TryAdvanceWonderStage(out string err))
                {
                    detail = $"奇观推进失败: {err}";
                    Feedback(false, detail);
                    return false;
                }
            }

            Wonder.StepSimulation(0.8f);
            bool wheelSpun = Wonder.WheelAngleDegrees > 1f;
            bool fireworksActive = Wonder.IsCelebrationActive && Wonder.Vfx != null && Wonder.Vfx.ActiveSparkCount > 0;
            detail = $"S9 探针通过：温泉泡汤 {bathers} 只、片区 {GridBuilding.UnlockedTier}/{GridBuilding.MaxTier}、摩天轮 Stage {Wonder.WonderStage}/3（旋转 {Wonder.WheelAngleDegrees:0.0}°）、烟花火花 {Wonder.Vfx?.ActiveSparkCount ?? 0}。";
            Feedback(wheelSpun && fireworksActive, detail);
            WonderHud?.Refresh();
            return wheelSpun && fireworksActive;
        }
    }
}
