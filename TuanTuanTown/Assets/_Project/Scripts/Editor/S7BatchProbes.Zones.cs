using System;
using System.Collections.Generic;
using System.Linq;
using TuanTuanTown.Camera;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.GrabPhysics;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.TuanziAI;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using static TuanTuanTown.Core.TownResourceType;

namespace TuanTuanTown.Editor
{
    public static partial class S7BatchProbes
    {
        public static void VerifyS7ZoneUnlockFromBatchMode()
        {
            // A single-scene load can unload assets held only by local variables.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            VerifyAssembly("M0_Core", "Core");
            VerifyAssembly("M1_Camera", "Camera", "TuanTuanTown.Core");
            VerifyAssembly("M3_GrabPhysics", "GrabPhysics", "TuanTuanTown.Core", "TuanTuanTown.TuanziVisual");
            VerifyAssembly("M4_GridBuilding", "GridBuilding", "TuanTuanTown.Core", "Unity.AI.Navigation");
            VerifyAssembly("M5_TuanziAI", "TuanziAI", "TuanTuanTown.Core", "TuanTuanTown.TuanziVisual");
            VerifyAssembly("M6_EconomyProd", "EconomyProd", "TuanTuanTown.Core");
            Pass("All six zone module assembly reference allowlists");

            const string assets = "Assets/_Project/ScriptableObjects/";
            var config = AssetDatabase.LoadAssetAtPath<GridBuildingConfigSO>(assets + "GridBuildingConfig_S7.asset");
            var catalog = AssetDatabase.LoadAssetAtPath<GridBuildingCatalogSO>(assets + "Pack2/GridBuildingCatalog_S7.asset");
            var legacy = AssetDatabase.LoadAssetAtPath<GridBuildingConfigSO>(assets + "Pack1/GridBuildingConfig_S4.asset");
            var economyConfig = AssetDatabase.LoadAssetAtPath<EconomyConfigSO>(ConfigPath);
            Require(config != null && catalog != null && catalog.config == config && economyConfig != null &&
                config.HasZoneTiers && config.zoneTiers.Length == 3 && config.primaryGridWidth == 56 && config.primaryGridHeight == 44 &&
                config.gridOrigin == new Vector3(-56f, 0f, -44f) && config.navBoundsSize == new Vector3(124f, 8f, 100f), "S7 zone assets");
            Require(legacy != null && !legacy.enableMultiZoneUnlocks && legacy.primaryGridWidth == 28 && legacy.primaryGridHeight == 28 &&
                config.previewGhostMaterial == legacy.previewGhostMaterial && config.footprintQuadMaterial == legacy.footprintQuadMaterial &&
                config.sharedPaletteMaterial == legacy.sharedPaletteMaterial && config.constructionFenceMaterial == legacy.constructionFenceMaterial,
                "S4 grid dimensions and shared material references");
            var rules = economyConfig.zoneUnlockRules;
            Require(rules != null && rules.Length == 3 && rules.Select(rule => rule.zoneName).SequenceEqual(config.zoneTiers.Select(tier => tier.displayName)) &&
                rules.Select(rule => rule.requiredStar).SequenceEqual(new[] { 1, 2, 3 }) && rules[0].unlockCost.Length == 0 &&
                rules[1].unlockCost.SequenceEqual(new[] { new ResourceAmount(Wood, 24), new ResourceAmount(Stone, 12), new ResourceAmount(Gold, 60) }) &&
                rules[2].unlockCost.SequenceEqual(new[] { new ResourceAmount(Plank, 18), new ResourceAmount(Brick, 14), new ResourceAmount(Gold, 120) }),
                "S7 economy zone names, stars and prices");
            Pass("S7 grid, merged catalog and economy assets");

            var root = new GameObject("S7 zone probe");
            var feedback = new List<EconomyActionFeedbackEvent>();
            var mapEvents = new List<MapBoundsChangedEvent>();
            EventBus.Subscribe<EconomyActionFeedbackEvent>(feedback.Add);
            EventBus.Subscribe<MapBoundsChangedEvent>(mapEvents.Add);
            try
            {
                VerifyZoneTown(root, catalog, economyConfig, feedback, mapEvents);
            }
            finally
            {
                EventBus.Unsubscribe<EconomyActionFeedbackEvent>(feedback.Add);
                EventBus.Unsubscribe<MapBoundsChangedEvent>(mapEvents.Add);
                var economy = root.GetComponent<TownEconomyManager>();
                if (economy != null) economy.UnbindEvents();
                TownEconomyServiceRegistry.Unregister(economy);
                TownZoneServiceRegistry.Unregister(root.GetComponent<GridBuildingController>());
                UnityEngine.Object.DestroyImmediate(root);
            }
            Pass("All S7 zone unlock probes passed");
        }

        private static void VerifyZoneTown(GameObject root, GridBuildingCatalogSO catalog, EconomyConfigSO config,
            List<EconomyActionFeedbackEvent> feedback, List<MapBoundsChangedEvent> mapEvents)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.SetParent(root.transform, false);
            ground.transform.position = new Vector3(0f, -0.1f, 0f);
            ground.transform.localScale = new Vector3(124f, 0.2f, 100f);
            var renderer = ground.GetComponent<Renderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(S4AssetImporter.MeadowS4MatPath);

            var economy = root.AddComponent<TownEconomyManager>();
            economy.SetConfig(config);
            economy.BindEvents();
            var cameraObject = new GameObject("Probe camera");
            cameraObject.transform.SetParent(root.transform, false);
            cameraObject.AddComponent<UnityEngine.Camera>();
            var camera = cameraObject.AddComponent<TownCameraController>();
            camera.EnsureInitialized();
            var grabber = cameraObject.AddComponent<GodHandGrabber>();
            grabber.BindEvents();

            var grid = root.AddComponent<GridBuildingController>();
            grid.SetCatalog(catalog);
            grid.GroundPaintController.Initialize(renderer, catalog.config);
            grid.NavMeshManager.ForceRebuildImmediate();
            Vector3 navSize = grid.NavMeshManager.Surface.size;
            Require(navSize == catalog.config.navBoundsSize, $"S7 NavMesh volume size {navSize}, expected {catalog.config.navBoundsSize}");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(S5SandboxSetup.S5PrefabPath);
            var workerObject = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
            var ai = workerObject.GetComponent<TuanziAIController>();
            var grabbable = workerObject.GetComponent<TuanziGrabbable>();
            ai.EnsureInitialized();
            grabbable.BindEvents();
            Require(ReferenceEquals(TownZoneServiceRegistry.Current, grid) && grid.MaxTier == 3 && !grid.EnforceEconomyCosts &&
                grid.Grid.UnlockedPrimaryRect.Equals(new RectInt(14, 8, 28, 28)), "Tier 1 startup and registry");
            VerifyZoneBounds(grid, mapEvents.Last(), renderer, new Vector2(28f, 28f));
            VerifyZoneConsumers(camera, grabber, grabbable, ai, new Vector2(28f, 28f), 42f);
            VerifyZoneObstacles(grid, 4);

            var tier2Cell = new Vector2Int(9, 16);
            var tier2Point = new Vector3(-37f, 0f, 0f);
            var tier3Point = new Vector3(-51f, 0f, 0f);
            Vector2Int subCell = tier2Cell * GridConstants.SubCellsPerPrimary;
            Require(!grid.TryPlaceBuilding("B_LumberCamp", 1, 0, tier2Cell, 0, false, out _, out var reason) &&
                reason == PlacementFailReason.ZoneLocked && feedback.Count == 1 && feedback[0].IsWarning && feedback[0].HasWorldPosition &&
                feedback[0].Message.Contains(grid.GetZoneDisplayName(2)) && feedback[0].Message.Contains("2★") &&
                feedback[0].Message.Contains("原木×24"), "Tier 1 locked building and unlock feedback");
            Require(!grid.TryPaintRoad(tier2Cell, catalog.roadStyles[0].styleId, out reason) && reason == PlacementFailReason.ZoneLocked &&
                !grid.TryPlaceDecor(catalog.decorations[0].decorId, subCell, 0, out _, out reason) && reason == PlacementFailReason.ZoneLocked &&
                !grid.Grid.CanPlaceDecor(new Vector2Int(27, 32), new Vector2Int(2, 1), true, 0, out reason) && reason == PlacementFailReason.ZoneLocked &&
                !grid.TryPaintGroundBrush(new Vector2Int(14, 16), "RichFarmSoil", 3, out reason) && reason == PlacementFailReason.ZoneLocked &&
                !grid.TryPlaceBuilding("B_LumberCamp", 1, 0, new Vector2Int(-1, 5), 0, false, out _, out reason) &&
                reason == PlacementFailReason.OutOfBounds && feedback.Count == 1, "Road, decor, brush edges, physical bounds and feedback cooldown");
            grid.TryFillAllGround("RichFarmSoil");
            Require(grid.GroundPaintController.GetCellMaterial(tier2Cell) == 0 &&
                grid.GroundPaintController.GetCellMaterial(new Vector2Int(14, 16)) != 0, "Bulk ground paint stays within the unlocked rectangle");
            Require(CanWalkTo(Vector3.zero) && !CanWalkTo(tier2Point) && !CanWalkTo(tier3Point), "Tier 1 NavMesh blocks the outer zones");
            economy.FreeBuildMode = true;
            Require(!grid.TryUnlockNextZone(out string message) && message.Contains("2★"), "Tier 2 requires 2★ in free build mode");
            economy.FreeBuildMode = false;
            Pass("Tier 1 placement, feedback, visuals, NavMesh and 2★ gate");

            SetProbeStar(economy, 2);
            string beforeReject = economy.CaptureStateJson();
            Require(!grid.CanUnlockNextZone(out int nextTier, out message) && nextTier == 2 && message.Contains("资源不足") &&
                !grid.TryUnlockNextZone(out _) && economy.CaptureStateJson() == beforeReject && grid.UnlockedTier == 1,
                "Tier 2 resource gate is atomic");
            int rebuilds = grid.NavMeshManager.RebuildCount;
            UnlockWithStock(grid, economy, config.FindZoneUnlockRule(2));
            Require(grid.Grid.UnlockedPrimaryRect.Equals(new RectInt(6, 4, 44, 36)) &&
                grid.Grid.CanPlaceBuilding(tier2Cell, new Vector2Int(3, 3), 0, out _) && grid.NavMeshManager.RebuildCount == rebuilds + 1 &&
                CanWalkTo(tier2Point) && !CanWalkTo(tier3Point), "Tier 2 rebuilt path and expanded grid");
            VerifyZoneBounds(grid, mapEvents.Last(), renderer, new Vector2(44f, 36f));
            VerifyZoneConsumers(camera, grabber, grabbable, ai, new Vector2(44f, 36f), 54f);
            VerifyZoneObstacles(grid, 4);
            var startThrow = new Vector3(26f, 1.5f, 0f);
            var launch = new Vector3(11f, 4f, 0f);
            Require(grabber.PredictLandingPosition(startThrow, launch).x > 28f, "Tier 2 throw preview crosses the former boundary");
            grabbable.transform.position = startThrow;
            grabbable.BeginGrab(startThrow);
            grabbable.ReleaseAndThrow(launch);
            for (int i = 0; i < 5; i++) grabbable.StepSimulation(0.05f);
            Require(grabbable.transform.position.x > 28f, "Tier 2 airborne physics crosses the former boundary");
            Require(TuanziAIController.TryFindNearestWalkablePosition(tier2Point, ai.BoundsMin, ai.BoundsMax, out var target) &&
                Vector3.Distance(target, tier2Point) < 0.5f, "AI samples a destination in the newly unlocked zone");
            Pass("Tier 2 costs, navigation, camera, throw and AI bounds, stakes and ground shader MPB");

            SetProbeStar(economy, 3);
            economy.FreeBuildMode = true;
            Require(economy.GetAmount(Plank) == 0 && economy.TrySpendForZoneUnlock(3, out _) && economy.GetAmount(Plank) == 0,
                "Free build skips zone resource costs");
            economy.FreeBuildMode = false;
            UnlockWithStock(grid, economy, config.FindZoneUnlockRule(3));
            Require(grid.Grid.UnlockedPrimaryRect.Equals(new RectInt(0, 0, 56, 44)) && CanWalkTo(tier3Point) &&
                !grid.TryUnlockNextZone(out _), "Tier 3 full grid, path and progression cap");
            VerifyZoneBounds(grid, mapEvents.Last(), renderer, new Vector2(56f, 44f));
            VerifyZoneObstacles(grid, 0);

            var newRoadCell = new Vector2Int(2, 16);
            Require(grid.TryPaintRoad(newRoadCell, catalog.roadStyles[0].styleId, out _), "Place road in Tier 3");
            ISaveable saveable = grid;
            string saved = saveable.CaptureStateJson();
            saveable.RestoreStateJson("{}");
            Require(grid.UnlockedTier == 1 && grid.GetRoadAt(newRoadCell) == null && !CanWalkTo(tier3Point), "Old payload defaults to Tier 1");

            var oldPaint = new byte[28 * 28];
            oldPaint[4 * 28 + 3] = 6;
            string roadStyle = catalog.roadStyles[0].styleId;
            saveable.RestoreStateJson($"{{\"roads\":[{{\"styleId\":\"{roadStyle}\",\"px\":3,\"pz\":4}}],\"groundCellsBase64\":\"{Convert.ToBase64String(oldPaint)}\"}}");
            var remappedCell = new Vector2Int(17, 12);
            Require(grid.UnlockedTier == 1 && grid.GetRoadAt(remappedCell) != null && grid.GroundPaintController.GetCellMaterial(remappedCell) == 6,
                "Legacy 28x28 road and ground cells keep their world position");

            saveable.RestoreStateJson(saved);
            Require(grid.UnlockedTier == 3 && grid.GetRoadAt(newRoadCell) != null && saveable.CaptureStateJson() == saved && CanWalkTo(tier3Point),
                "Grid ISaveable Tier 3 state and placement round trip");
            Pass("Tier 3 costs, full bounds, removed barriers and ISaveable round trip");
        }

        private static void SetProbeStar(TownEconomyManager economy, int tier)
        {
            string snapshot = economy.CaptureStateJson().Replace($"\"currentStarLevel\":{economy.CurrentStarLevel}", $"\"currentStarLevel\":{tier}");
            Require(economy.TryRestoreStateJson(snapshot) && economy.CurrentStarLevel == tier, $"Set probe economy to {tier}★");
        }

        private static void UnlockWithStock(GridBuildingController grid, TownEconomyManager economy, ZoneUnlockRule rule)
        {
            foreach (var item in rule.unlockCost) economy.Inventory.Add(item.resource, item.amount, "Zone probe", countAsProduced: false);
            var stock = rule.unlockCost.ToDictionary(item => item.resource, item => economy.GetAmount(item.resource));
            Require(grid.CanUnlockNextZone(out int next, out _) && next == rule.tier && grid.TryUnlockNextZone(out _) &&
                grid.UnlockedTier == rule.tier && rule.unlockCost.All(item => economy.GetAmount(item.resource) == stock[item.resource] - item.amount),
                $"Unlock Tier {rule.tier} and debit configured cost");
        }

        private static bool CanWalkTo(Vector3 target)
        {
            var path = new NavMeshPath();
            return NavMesh.SamplePosition(target, out var hit, 0.5f, NavMesh.AllAreas) &&
                NavMesh.CalculatePath(Vector3.zero, hit.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        private static void VerifyZoneBounds(GridBuildingController grid, MapBoundsChangedEvent evt, Renderer renderer, Vector2 max)
        {
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            Require(evt.UnlockedTier == grid.UnlockedTier && evt.UnlockedPrimaryRect.Equals(grid.Grid.UnlockedPrimaryRect) &&
                evt.ZoneDisplayName == grid.GetZoneDisplayName(grid.UnlockedTier) && evt.WorldMin == -max && evt.WorldMax == max &&
                block.GetFloat("_UseBoundsRect") == 1f && block.GetVector("_PlayableBoundsMinMax") == new Vector4(-max.x, -max.y, max.x, max.y),
                $"Tier {grid.UnlockedTier} map event and MPB");
        }

        private static void VerifyZoneConsumers(TownCameraController camera, GodHandGrabber grabber, TuanziGrabbable grabbable,
            TuanziAIController ai, Vector2 max, float maxDistance)
        {
            camera.SetTargetPivot(new Vector3(100f, 0f, -100f));
            camera.SetZoomNormalized(1f);
            camera.SnapImmediate();
            Vector2 insetMax = max - Vector2.one * 0.6f;
            Require(camera.PivotPosition == new Vector3(max.x - 2f, 0f, -max.y + 2f) && Mathf.Approximately(camera.CurrentDistance, maxDistance),
                $"Camera pan range and zoom limit {maxDistance}m");
            Require(grabber.BoundsMin == -insetMax && grabber.BoundsMax == insetMax &&
                grabbable.BoundsMin == -insetMax && grabbable.BoundsMax == insetMax &&
                ai.BoundsMin == -insetMax && ai.BoundsMax == insetMax, "Grab preview, body and AI receive the map bounds");
        }

        private static void VerifyZoneObstacles(GridBuildingController grid, int expectedCount)
        {
            var volumes = grid.GetComponentsInChildren<NavMeshModifierVolume>().Where(volume => volume.enabled).ToArray();
            var stakes = grid.GetComponentsInChildren<NavMeshModifier>().Where(mod => mod.name.StartsWith("ZoneBoundaryStake_", StringComparison.Ordinal)).ToArray();
            Require(volumes.Length == expectedCount && volumes.All(volume => volume.area == GridConstants.NotWalkableAreaIndex) &&
                stakes.Length == expectedCount && stakes.All(stake => stake.ignoreFromBuild &&
                    stake.GetComponent<Renderer>().sharedMaterial == grid.Catalog.config.constructionFenceMaterial &&
                    Mathf.Approximately(Mathf.Abs(stake.transform.position.x), grid.CurrentWorldMax.x) &&
                    Mathf.Approximately(Mathf.Abs(stake.transform.position.z), grid.CurrentWorldMax.y)), "Locked volumes and shared corner stakes");
        }
    }
}
