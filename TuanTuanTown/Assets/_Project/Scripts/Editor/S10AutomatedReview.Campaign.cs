using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TuanTuanTown.Core;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.Sandbox.S7;
using UnityEngine;
using UnityEngine.UI;

namespace TuanTuanTown.Editor
{
    public static partial class S10AutomatedReview
    {
        public static void BuildCampaign() => BuildJournalPlayer("TownPlanning_Win64");

        public static void BuildWorkshopPlayer() => BuildJournalPlayer("Workshop_Win64");

        public static void BuildResearchPlayer() => BuildJournalPlayer("ResearchTree_Win64");

        public static void VerifyResearch()
        {
            var town = OpenReleaseTown(Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N")));
            town.Progression.SkipTutorial();
            var economy = town.Economy;
            var world = town.WorldLoop;
            var tech = world.TechTree;
            Require(ResearchNode.All.Select(n => n.Id).Distinct().Count() == Enum.GetValues(typeof(TownTechId)).Length &&
                tech.GetAllDefinitions().Count == 20, "catalog");
            tech.RestoreSaveData(new[] { 0, 1, 2, 3 }, false, 0);
            Require(tech.IsUnlocked(TownTechId.SmartAutoSchedule) && !tech.AutoScheduleEnabled &&
                tech.OutputQuantityMultiplier == 2 && tech.UnlockedCount == 4, "legacy save");
            tech.RestoreSaveData(Array.Empty<int>(), true, 0);
            economy.Inventory.Add(TownResourceType.Gold, 5000, "test");
            economy.Inventory.Add(TownResourceType.HappyHeart, 500, "test");
            Require(!tech.CanUnlockTech(TownTechId.HandcartHaul, out _) && !tech.CanUnlockTech(TownTechId.Orchard, out _), "locked");
            economy.RestoreStateJson(economy.CaptureStateJson().Replace("\"currentStarLevel\":1", "\"currentStarLevel\":4"));
            tech.RestoreSaveData(new[] { (int)TownTechId.WakeupMegaphone }, true, 0);
            Require(!tech.CanUnlockTech(TownTechId.SmartAutoSchedule, out _), "cross branch");
            tech.RestoreSaveData(Array.Empty<int>(), true, 0);
            world.SetTimeOfDay(.31f);
            float farm = world.GetBuildingProductionSpeedMultiplier("B_WheatFarm");
            float kiln = world.GetBuildingProductionSpeedMultiplier("B_MaterialWorkshop");
            int storage = economy.GetCapacity(TownResourceType.Wood);
            foreach (var node in ResearchNode.All)
            {
                Require(node.Parents.All(tech.IsUnlocked), "parent order " + node.Name);
                Require(tech.TryUnlockTech(node.Id, out var msg), msg);
                Require(tech.Busy && !tech.IsUnlocked(node.Id), "must not apply early");
                tech.StepSimulation(tech.ResearchRemaining / 2);
                var mid = world.CaptureStateJson();
                world.ValidateStateJson(mid);
                world.RestoreStateJson(mid);
                Require(tech.Busy && tech.ActiveTech == node.Id, "project resume");
                tech.StepSimulation(tech.ResearchRemaining);
                Require(tech.IsUnlocked(node.Id), "completion " + node.Name);
            }
            economy.RefreshDerived();
            Require(economy.GetCapacity(TownResourceType.Wood) == storage + 30, "warehouse");
            Require(Mathf.Approximately(world.GetBuildingProductionSpeedMultiplier("B_WheatFarm"), farm * 1.15f) &&
                Mathf.Approximately(world.GetBuildingProductionSpeedMultiplier("B_MaterialWorkshop"), kiln), "industry bonuses");
            Require(Mathf.Approximately(world.RoadSpeedBonusMultiplier, 1.45f) &&
                Mathf.Approximately(world.SatietyDrainMultiplier, .85f) && Mathf.Approximately(world.WellFedWorkMultiplier, 1f), "resident bonuses");
            world.SetTimeOfDay(.02f);
            Require(Mathf.Approximately(world.GetBuildingProductionSpeedMultiplier("B_WheatFarm"), farm * 1.15f), "no obsolete night modifier");
            Require(tech.UnlockedCount == 20 && town.Progression.DiscoveredTechCount == 20, "encyclopedia");
            Debug.Log("[Research] PASS: 20 nodes, prerequisites, legacy save, resume, effects and encyclopedia");
        }

        public static void BuildPlannerPlayer() => BuildJournalPlayer("AutoPlanner_Win64");

        public static void CampaignViews()
        {
            string dir = Path.GetFullPath("../ReviewCaptures/TownPlanning");
            Directory.CreateDirectory(dir);
            var town = OpenReleaseTown(Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N")));
            town.S10Hud.ClearFadeImmediate();
            town.Progression.SkipTutorial();
            town.WorldLoop.SetTimeOfDay(.31f, 1);
            void Shot(string name)
            {
                town.Hud.Tick(5f);
                town.Hud.Refresh();
                town.S10Hud.Refresh();
                town.WorldHud.Refresh();
                Capture(town.CameraController.ControlledCamera, Path.Combine(dir, name + ".png"), 1280, 720);
            }
            void Click(string name)
            {
                var button = town.Hud.RootRect.GetComponentsInChildren<Button>().First(b => b.name == name);
                Require(button.IsInteractable(), name);
                button.onClick.Invoke();
            }
            var economy = town.Economy;
            Shot("Entry");
            Click("自动建造");
            Shot("StarterPlan");
            Click("返回目标");
            economy.RestoreStateJson(economy.CaptureStateJson().Replace("\"currentStarLevel\":1", "\"currentStarLevel\":2"));
            economy.CanAffordZoneUnlock(2, out _, out var unlock, out _);
            foreach (var item in unlock) economy.Inventory.Add(item.resource, item.amount, "test");
            town.Hud.SetPanelOpen(TownS7Hud.Panel.Milestones, true);
            town.Hud.Tick(5);
            town.Hud.Refresh();
            Click("解锁下一片区");
            Require(town.GridBuilding.UnlockedTier == 2, "unlock");
            Shot("SmartPlan");
            Click("单项施工");
            Shot("Free");
            Click("建筑");
            var costs = economy.GetBuildCost(TownUrbanPlanner.DistrictBuilding(2), 1);
            var stock = economy.Inventory.CaptureSnapshot();
            foreach (var item in costs.Where(i => i.resource != TownResourceType.Gold))
                economy.Inventory.TrySpend(item.resource, economy.GetAmount(item.resource) - item.amount / 2, "test");
            Shot("Shortage");
            Require(!town.Hud.RootRect.GetComponentsInChildren<Button>().First(b => b.name == "一键建造").IsInteractable(), "shortage enabled");
            economy.Inventory.RestoreSnapshot(stock);
            foreach (var item in costs) economy.Inventory.Add(item.resource, item.amount, "test");
            var paid = costs.ToDictionary(item => item.resource, item => economy.GetAmount(item.resource) - item.amount);
            Shot("Options");
            int count = town.GridBuilding.BuildingCount;
            Click("一键建造");
            Require(town.GridBuilding.BuildingCount == count + 1 && paid.All(p => economy.GetAmount(p.Key) == p.Value), "building costs");
            Shot("AlreadyBuilt");
            Require(!town.Hud.RootRect.GetComponentsInChildren<Button>().First(b => b.name == "一键建造").IsInteractable(), "duplicate enabled");
            Require(town.GridBuilding.BuildingCount == count + 1 && paid.All(p => economy.GetAmount(p.Key) == p.Value), "repeat costs");
            Click("换建筑");
            FrameCamera(town, new Vector3(-37, 0, -71), 50, 42, 0);
            Shot("District");
            Click("返回目标");
            Click("一键规划");
            Click("返回目标");
            town.Hud.SetPanelOpen(TownS7Hud.Panel.Milestones, false);
            town.Hud.ToggleBuildBar();
            Shot("BuildEntry");
            Click("自动建造");
            Require(!town.Hud.BuildBarExpanded && town.Hud.IsOpen(TownS7Hud.Panel.Milestones), "build entry");
            Click("单项施工");
            Click("建筑");
            Shot("Duplicate");
            Click("返回目标");
            town.Hud.SetPanelOpen(TownS7Hud.Panel.Milestones, false);
            town.Economy.Inventory.Add(TownResourceType.Gold, 200, "test");
            town.Economy.Inventory.Add(TownResourceType.HappyHeart, 30, "test");
            town.WorldHud.SetTechPanelOpen(true);
            town.WorldHud.Refresh();
            Click("研究");
            town.WorldLoop.TechTree.StepSimulation(17);
            Shot("Research");
            Click("课题_智能排班");
            Shot("Prerequisites");
            Click("查看前置1");
            Require(town.WorldHud.TechPanel.GetComponentsInChildren<Text>().Any(t => t.text.Contains("搬运推车    ·")), "cross-tree jump");
            Click("当前课题");
            var tech = town.WorldLoop.TechTree;
            tech.StepSimulation(tech.ResearchRemaining);
            Click("课题_立体货架");
            Click("研究");
            Require(tech.Busy && tech.ActiveTech == TownTechId.Shelving, "new node selection");
            tech.StepSimulation(tech.ResearchRemaining);
            Click("课题_麦田轮作");
            Shot("Branches");
            town.WorldHud.SetTechPanelOpen(false);
            town.Hud.SelectCategory(2);
            if (!town.Hud.BuildBarExpanded) town.Hud.ToggleBuildBar();
            Shot("BuildResearch");
            Click("卡片" + (town.Hud.BuildChoiceCount(2) - 1));
            Require(town.WorldHud.IsTechPanelOpen && !town.Hud.BuildBarExpanded &&
                town.WorldHud.TechPanel.GetComponentsInChildren<Text>().Any(t => t.text.Contains("节能窑炉    ·")), "blueprint link");
            Shot("Blueprint");
            Click("自动化管理");
            Click("管理_自动配送");
            Require(town.WorldHud.TechPanel.GetComponentsInChildren<Text>().Any(t => t.text.Contains("自动配送    ·")), "automation link");
            tech.RestoreSaveData(ResearchNode.All.Select(n => (int)n.Id).ToArray(), true, 0);
            Click("自动化管理");
            Click("管理_自动配送");
            Click("管理_值班广播");
            Require(tech.AutoDeliveryEnabled && tech.AutoWakeEnabled, "automation controls");
            Shot("Automation");
            Click("返回科技树");
            Debug.Log("[Campaign] UI PASS");
        }

        public static void VerifyCampaign()
        {
            string dir = Path.Combine(Path.GetTempPath(), "Campaign-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            var town = OpenReleaseTown(dir);
            var grid = town.GridBuilding;
            var economy = town.Economy;
            var world = town.WorldLoop;
            var tech = world.TechTree;
            town.Progression.SkipTutorial();
            Require(economy.CampaignResearch && !economy.FreeBuildMode && tech.HasConstructedResearchInstitute(), "campaign setup");
            Require(TownUrbanPlanner.Audit(grid).Passed, "starter layout");
            Require(!tech.CanUnlockTech(TownTechId.HandcartHaul, out _), "prerequisite");
            economy.Inventory.Add(TownResourceType.Gold, 200, "test");
            economy.Inventory.Add(TownResourceType.HappyHeart, 30, "test");
            int gold = economy.GetAmount(TownResourceType.Gold);
            Require(town.UnlockTech(TownTechId.PavedRoadBoost) && tech.Busy, "start");
            Require(!tech.CanUnlockTech(TownTechId.WakeupMegaphone, out _), "single project");
            int duration = tech.Duration(TownTechId.PavedRoadBoost);
            tech.StepSimulation(duration - 30);
            var save = world.CaptureStateJson();
            tech.StepSimulation(40);
            Require(tech.UnlockedCount == 1, "completion");
            world.RestoreStateJson(save);
            Require(tech.UnlockedCount == 0 && tech.ResearchRemaining == 30, "resume");
            tech.StepSimulation(30);
            Require(tech.UnlockedCount == 1 && economy.GetAmount(TownResourceType.Gold) == gold - tech.GetDefinition(TownTechId.PavedRoadBoost).goldCost, "charge once");
            var goals = new List<MilestoneGoalEntry>();
            economy.GetGoalsForStar(2, goals);
            Require(!goals.Single(g => g.Kind == MilestoneKind.Research).Done, "research goal");
            economy.GetGoalsForStar(3, goals);
            Require(!goals.Single(g => g.Kind == MilestoneKind.Research).Done, "research progression");
            town.Hud.SetPanelOpen(TownS7Hud.Panel.Milestones, true);
            town.Hud.Refresh();
            for (int tier = 2; tier <= 4; tier++)
            {
                grid.SetUnlockedZoneTier(tier, false);
                int before = grid.RoadCount;
                var works = DistrictWorks.Road | DistrictWorks.Garden | DistrictWorks.Ground;
                int decor = grid.DecorCount, paint = grid.GroundPaintController.PaintRevision;
                var plan = TownUrbanPlanner.PreviewDistrict(grid, tier, works, 0);
                Require(grid.RoadCount == before && grid.DecorCount == decor && grid.GroundPaintController.PaintRevision == paint, "preview mutated grid");
                Require(TownUrbanPlanner.PlanDistrict(grid, tier, works, out string info), info);
                Require(grid.RoadCount == before + plan.Roads.Count && grid.DecorCount == decor + plan.Garden.Count &&
                    plan.Ground.All(c => grid.GroundPaintController.GetCellMaterial(c) == plan.Material.shaderIndex), "preview mismatch");
                Debug.Log("[Campaign] " + info);
                Require(grid.RoadCount > before, "road missing");
                Require(!TownUrbanPlanner.PlanDistrict(grid, tier, works, out _), "duplicate");
                int count = grid.BuildingCount;
                Require(!TownUrbanPlanner.PlanDistrict(grid, tier, DistrictWorks.Building, out _), "locked building");
                economy.FreeBuildMode = true;
                Require(TownUrbanPlanner.PlanDistrict(grid, tier, DistrictWorks.Building, out info), info);
                for (int slot = 1; slot < TownUrbanPlanner.DistrictLotCount(tier); slot++)
                    Require(TownUrbanPlanner.PlanDistrict(grid, tier, DistrictWorks.Building, slot, out info, out _), info);
                economy.FreeBuildMode = false;
                Require(grid.BuildingCount == count + TownUrbanPlanner.DistrictLotCount(tier) && TownUrbanPlanner.Audit(grid).Passed, "road connectivity");
            }
            grid.ValidateStateJson(grid.CaptureStateJson());
            var plaza = grid.GetAllBuildings().First(b => b.BuildingId == "B_TownPlaza").WorldCenter;
            var legacy = JsonUtility.FromJson<LegacyGridSaveProbe>(grid.CaptureStateJson());
            foreach (var b in legacy.buildings) { b.px -= 4; b.pz -= 4; }
            foreach (var r in legacy.roads) { r.px -= 4; r.pz -= 4; }
            foreach (var d in legacy.decorations) { d.sx -= 8; d.sz -= 8; }
            legacy.groundCellsBase64 = Convert.ToBase64String(new byte[148 * 124]);
            grid.RestoreStateJson(JsonUtility.ToJson(legacy));
            Require(Vector3.Distance(plaza, grid.GetAllBuildings().First(b => b.BuildingId == "B_TownPlaza").WorldCenter) < .01f, "legacy position");
            economy.FreeBuildMode = true;
            foreach (int seed in new[] { 42, 12345, int.MinValue, int.MaxValue })
            {
                grid.SetUnlockedZoneTier(1, false);
                var generated = TownUrbanPlanner.PopulateRandomPlannedStarterTown(grid, seed);
                Debug.Log($"[Campaign] {seed} {generated.BiomeName} {generated.TopologyName} {generated.Audit.TotalBuildings}");
                Require(generated.Succeeded && generated.Audit.TotalBuildings >= 19 && tech.HasConstructedResearchInstitute(), "random town");
                for (int tier = 2; tier <= 4; tier++)
                {
                    grid.SetUnlockedZoneTier(tier, false);
                    Require(TownUrbanPlanner.PlanDistrict(grid, tier, DistrictWorks.Building | DistrictWorks.Ground |
                        DistrictWorks.Garden, out string info), info);
                    Require(TownUrbanPlanner.Audit(grid).Passed, "random district audit");
                }
            }
            Debug.Log("[Campaign] PASS");
        }
    }
}
