using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.EconomyProd;
using UnityEngine;
using static TuanTuanTown.Core.TownResourceType;

namespace TuanTuanTown.Editor
{
    public static partial class S10AutomatedReview
    {
        private sealed class TestArtisan : ITownWorkerInfo
        {
            public int WorkerId => 1;
            public string DisplayName => "Test";
            public GameObject GameObject => null;
            public string ProfessionId => "Chef";
            public string AIStateName => "Working";
            public bool IsActivelyWorking => true;
            public float WorkEfficiencyMultiplier => 1;
            public ITownBuilding AssignedBuilding => null;
            public float Satiety => 100;
            public float Stamina => 100;
            public float Mood => 100;
        }

        public static void VerifyWorkshops()
        {
            var town = OpenReleaseTown(Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N")));
            town.Progression.SkipTutorial();
            town.S10Hud.ClearFadeImmediate();
            var grid = town.GridBuilding;
            var econ = town.Economy;
            var world = town.WorldLoop;
            var tech = world.TechTree;
            var stock = econ.Inventory;
            var orders = new List<CaravanOrderEntry>();
            var all = ResearchNode.All.Select(n => (int)n.Id).ToArray();
            var goals = new List<MilestoneGoalEntry>();
            bool Ready(int star)
            {
                econ.GetGoalsForStar(star, goals);
                return goals.Single(g => g.Kind == MilestoneKind.Research).Done;
            }

            foreach (int star in new[] { 2, 3, 4 })
            {
                int target = star == 2 ? 4 : star == 3 ? 9 : 15;
                var available = ResearchNode.All.Where(n => n.Star <= star).OrderBy(n => n.Star)
                    .ThenBy(n => n.Id == TownTechId.Precision ? 0 : 1).Select(n => (int)n.Id).ToList();
                if (star == 4)
                {
                    available.Remove((int)TownTechId.Precision);
                    available.Insert(12, (int)TownTechId.Precision);
                }
                tech.RestoreSaveData(available.Take(target - 1).ToArray(), false, 0);
                Require(!Ready(star), "under threshold " + star);
                tech.RestoreSaveData(available.Take(target).ToArray(), false, 0);
                Require(Ready(star), "reachable " + star);
            }
            tech.RestoreSaveData(Array.Empty<int>(), false, 0);
            var snapshot = econ.CaptureStateJson().Replace("\"currentStarLevel\":1", "\"currentStarLevel\":4");
            econ.RestoreStateJson(snapshot.Replace("\"researchRulesVersion\":1", "\"researchRulesVersion\":0"));
            Require(econ.HasRecipeResearch("B_MilkTeaShop") && !econ.RequiredBlueprint("B_FineCraftFactory").HasValue, "legacy rights");
            econ.RestoreStateJson(snapshot);
            Require(econ.CurrentStarLevel == 4 && !econ.HasRecipeResearch("B_MilkTeaShop"), "new save");
            town.Hud.SetPanelOpen(TuanTuanTown.Sandbox.S7.TownS7Hud.Panel.Milestones, true);
            town.Hud.Tick(5);
            town.Hud.Refresh();
            town.S10Hud.Refresh();
            Directory.CreateDirectory(Path.GetFullPath("../ReviewCaptures/TownPlanning"));
            Capture(town.CameraController.ControlledCamera, Path.GetFullPath("../ReviewCaptures/TownPlanning/Graduation.png"), 1280, 720);
            town.Hud.SetPanelOpen(TuanTuanTown.Sandbox.S7.TownS7Hud.Panel.Milestones, false);
            Require(econ.TryRefreshOrders(out _), "refresh");
            econ.GetCaravanOrders(orders);
            Require(orders.Count == 3 && orders.All(o => o.minStarLevel <= 3 &&
                o.requirements.All(c => c.resource != BlindBox)), "fallback orders");

            foreach (var r in new[] { Plank, Brick, Gold, CraftGoods, Wheat, Wood, Stone, Strawberry, Milk, Bread, MilkTea, WarmMeal })
                stock.Add(r, 80, "test");
            grid.SetUnlockedZoneTier(3, false);
            foreach (var id in new[] { "B_GlazeKiln", "B_BerryKitchen", "B_FineCraftFactory" })
                Require(!econ.CanAffordBuild(id, 1, out var reason) && reason.Contains("研究"), "locked " + id);
            int gold = stock.GetAmount(Gold);
            Require(!TownUrbanPlanner.PlanDistrict(grid, 3, DistrictWorks.Building, 3, out _, out _) &&
                stock.GetAmount(Gold) == gold, "planner lock");

            var workers = new List<ITownWorkerInfo> { new TestArtisan() };
            void Cycle(string id, TownResourceType product, bool expected)
            {
                var building = grid.GetAllBuildings().First(b => b.BuildingId == id);
                int before = stock.GetTotalProduced(product);
                new BuildingProductionState(building).Step(120, econ.Config, stock, workers, 4, econ.HasRecipeResearch(id));
                Require((stock.GetTotalProduced(product) > before) == expected, "recipe " + id + " expected " + expected);
            }
            void TestRecipes(bool unlocked)
            {
                Cycle("B_CraftWorkshop", BlindBox, unlocked);
                Cycle("B_MilkTeaShop", CreamCake, unlocked);
                Cycle("B_WarmCanteen", DeluxeBento, unlocked);
            }
            TestRecipes(false);
            tech.RestoreSaveData(all, false, 0);
            TestRecipes(true);
            Require(econ.CanAffordBuild("B_FineCraftFactory", 1, out _), "factory blueprint");
            Vector3 focus = default;
            for (int i = 3; i <= 4; i++)
            {
                Require(TownUrbanPlanner.PlanDistrict(grid, 3, DistrictWorks.Building | DistrictWorks.Garden |
                    DistrictWorks.Ground, i, out string msg, out focus), msg);
                var b = grid.GetAllBuildings().First(v => v.BuildingId == TownUrbanPlanner.DistrictBuilding(3, i));
                b.CompleteImmediately(false);
                Require(econ.GetMaxWorkers(b) >= 2 && b.Definition.GetPrefab(1, 0) != null, "new workplace");
            }
            Cycle("B_GlazeKiln", StainedGlass, true);
            Cycle("B_BerryKitchen", HappyHeart, true);
            grid.ValidateStateJson(grid.CaptureStateJson());
            world.SetTimeOfDay(.31f);
            town.Hud.Tick(5);
            FrameCamera(town, focus, 67, 37, 0);
            Capture(town.CameraController.ControlledCamera, Path.GetFullPath("../ReviewCaptures/TownPlanning/Workshops.png"), 1280, 720);

            econ.AddSpecialCaravanOrder("event_keep", "test", "test", new[] { new ResourceAmount(Wood, 1) }, 1, 1, 60);
            int completed = econ.TotalOrdersCompleted;
            tech.AutoDeliveryEnabled = tech.AutoWakeEnabled = true;
            world.RestoreStateJson(world.CaptureStateJson());
            Require(tech.AutoDeliveryEnabled && tech.AutoWakeEnabled, "save switches");
            town.Tuanzis[0].ForceSlackSleep();
            int broadcasts = tech.TotalWakeupBroadcasts;
            tech.StepSimulation(20);
            Require(tech.TotalWakeupBroadcasts > broadcasts, "auto wake");
            Require(econ.TotalOrdersCompleted == completed + 1 && econ.HasCaravanOrder("event_keep"), "auto delivery");
            foreach (TownResourceType resource in Enum.GetValues(typeof(TownResourceType)))
                if (stock.GetAmount(resource) > 5) stock.TrySpend(resource, stock.GetAmount(resource) - 5, "reserve");
            tech.StepSimulation(20);
            Require(econ.TotalOrdersCompleted == completed + 1, "reserve protected");
            Debug.Log("[Workshop] PASS: blueprint gates, recipes, milestones, delivery, wake, migration");
        }
    }
}
