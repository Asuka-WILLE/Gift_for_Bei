using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TuanTuanTown.Camera;
using TuanTuanTown.Core;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.Sandbox.S10;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.TuanziVisual;
using TuanTuanTown.WorldLoop;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TuanTuanTown.Editor
{
    public static partial class S10AutomatedReview
    {
        [Serializable]
        private sealed class LegacyGridSaveProbe
        {
            public int unlockedZoneTier;
            public List<LegacyBuildingItem> buildings = new List<LegacyBuildingItem>();
            public List<LegacyRoadItem> roads = new List<LegacyRoadItem>();
            public List<LegacyDecorItem> decorations = new List<LegacyDecorItem>();
            public string groundCellsBase64;
        }

        [Serializable]
        private sealed class LegacyBuildingItem
        {
            public string id;
            public int px;
            public int pz;
            public int rot;
            public int lv;
            public int variant;
            public int instanceId;
            public float constructionDuration;
            public float constructionProgress;
        }

        [Serializable]
        private sealed class LegacyRoadItem
        {
            public string styleId;
            public int px;
            public int pz;
        }

        [Serializable]
        private sealed class LegacyDecorItem
        {
            public string id;
            public int sx;
            public int sz;
            public int rot;
        }

        [MenuItem("TuanTuanTown/S10/6. Verify & Capture World Upgrade Showcase", false, 125)]
        public static void CaptureWorldUpgradeShowcase()
        {
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "ReviewCaptures", "WorldUpgrade"));
            Directory.CreateDirectory(output);
            string temp = Path.Combine(Path.GetTempPath(), "WorldUpgrade-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);

            try
            {
                // 1. Validate all 6 custom world & cutaway shaders compile cleanly without errors
                foreach (string shName in new[] { "CozySkyDome", "CozyLandscape", "CozyWater", "CozyWaterfall", "CozyVistaLit", "CutawayShell" })
                {
                    Shader sh = Shader.Find("TuanTuanTown/" + shName);
                    Require(sh != null && !ShaderUtil.ShaderHasError(sh), $"新着色器编译或加载异常: {shName}");
                }

                // 2. Verify Pack4 interior registry loads cleanly from Resources (ensures zero Standalone stripping)
                BuildingInteriorView.InvalidateRegistryCache();
                var pack4Registry = Resources.Load<Pack4InteriorRegistrySO>(Pack4InteriorRegistrySO.ResourcesLoadPath);
                Require(pack4Registry != null, "Resources/Pack4InteriorRegistry.asset 缺失，请先运行 Pack4InteriorAssetBuilder.BuildAllPack4Assets()");
                Require(pack4Registry.interiorLitMaterial != null && pack4Registry.interiorGlowMaterial != null &&
                        pack4Registry.cutawayLitMaterial != null && pack4Registry.cutawayGlowMaterial != null,
                    "Pack4InteriorRegistry 缺少共享室内/剖切材质");
                Require(pack4Registry.interiorStages != null && pack4Registry.interiorStages.Count >= 19 &&
                        pack4Registry.interiorStages.All(e => e != null && !string.IsNullOrEmpty(e.interiorKey) && e.prefab != null),
                    $"Pack4InteriorRegistry 室内舞台 Prefab 数量异常: {pack4Registry.interiorStages?.Count ?? 0}");
                Require(pack4Registry.villageLandmarks != null && pack4Registry.villageLandmarks.Count >= 6 &&
                        pack4Registry.villageLandmarks.All(e => e != null && !string.IsNullOrEmpty(e.landmarkId) && e.prefab != null),
                    $"Pack4InteriorRegistry 村落地标 Prefab 数量异常: {pack4Registry.villageLandmarks?.Count ?? 0}");

                // 3. Open Town_Release and verify 148x124 mega map, Tier 1 64x56 rect, 19+ village buildings, skybox & farClipPlane
                var town = OpenReleaseTown(temp);
                town.S10Hud.ClearFadeImmediate();
                town.Progression.SkipTutorial();

                var grid = town.GridBuilding;
                var cam = town.CameraController.ControlledCamera;
                Require(grid.Grid.PrimaryWidth == 148 && grid.Grid.PrimaryHeight == 124,
                    $"正式地图网格尺寸应为 148x124，实际 {grid.Grid.PrimaryWidth}x{grid.Grid.PrimaryHeight}");
                Require(grid.Grid.UnlockedPrimaryRect.Equals(new RectInt(42, 34, 64, 56)),
                    $"1★ 初始核心区域应为 (42,34,64,56)，实际 {grid.Grid.UnlockedPrimaryRect}");
                Require(grid.BuildingCount >= 19,
                    $"初始故事村落建筑数应 >= 19，实际 {grid.BuildingCount}");
                Require(cam != null && cam.clearFlags == CameraClearFlags.Skybox && cam.farClipPlane >= 1200f,
                    $"主相机 Skybox 或 FarClipPlane 配置异常: clear={cam?.clearFlags}, far={cam?.farClipPlane}");
                Require(RenderSettings.skybox != null && RenderSettings.skybox.shader != null &&
                        RenderSettings.skybox.shader.name == "TuanTuanTown/CozySkyDome",
                    "RenderSettings.skybox 未绑定 TuanTuanTown/CozySkyDome");

                // 3b. Run 3D geometric indoor clearance check across ALL interior buildings in Town_Release
                VerifyIndoorGeometricClearance(grid);

                // 3c. Verify all 20 profession work styles, 22 station mappings, 6 walking gaits & non-uniform speeds
                VerifyProfessionsAndGaits(town);

                // 4. Verify BOTH legacy 68x56 AND previous 108x92 save remapping into 148x124 preserve exact world coordinates
                Vector3 expectedPlazaPos = grid.GetAllBuildings().First(b => b.BuildingId == "B_TownPlaza").WorldCenter;
                string fullSaveJson = grid.CaptureStateJson();

                void VerifyLegacySaveRemap(int oldW, int oldH, int offsetPrimaryX, int offsetPrimaryZ, string label)
                {
                    var legacyPayload = JsonUtility.FromJson<LegacyGridSaveProbe>(fullSaveJson);
                    for (int i = 0; i < legacyPayload.buildings.Count; i++)
                    {
                        legacyPayload.buildings[i].px -= offsetPrimaryX;
                        legacyPayload.buildings[i].pz -= offsetPrimaryZ;
                    }
                    for (int i = 0; i < legacyPayload.roads.Count; i++)
                    {
                        legacyPayload.roads[i].px -= offsetPrimaryX;
                        legacyPayload.roads[i].pz -= offsetPrimaryZ;
                    }
                    for (int i = 0; i < legacyPayload.decorations.Count; i++)
                    {
                        legacyPayload.decorations[i].sx -= offsetPrimaryX * 2;
                        legacyPayload.decorations[i].sz -= offsetPrimaryZ * 2;
                    }
                    legacyPayload.groundCellsBase64 = Convert.ToBase64String(new byte[oldW * oldH]);
                    string legacyJson = JsonUtility.ToJson(legacyPayload);
                    grid.ValidateStateJson(legacyJson);
                    grid.RestoreStateJson(legacyJson);
                    Vector3 restoredPlazaPos = grid.GetAllBuildings().First(b => b.BuildingId == "B_TownPlaza").WorldCenter;
                    Require(Vector3.Distance(expectedPlazaPos, restoredPlazaPos) < 0.05f,
                        $"{label} 存档重映射后广场坐标偏移: {expectedPlazaPos} -> {restoredPlazaPos}");
                }

                VerifyLegacySaveRemap(68, 56, 40, 34, "旧 68x56");
                VerifyLegacySaveRemap(108, 92, 20, 16, "旧 108x92");

                // 5. Reload clean Town_Release & step Tuanzis so workers walk through doorways into Pack4 interior workstations
                town = OpenReleaseTown(Path.Combine(temp, "Clean"));
                town.S10Hud.ClearFadeImmediate();
                town.Progression.SkipTutorial();
                grid = town.GridBuilding;
                cam = town.CameraController.ControlledCamera;

                void StepIndoorWork(float totalSeconds, float dt = 0.05f)
                {
                    int steps = Mathf.Max(1, Mathf.RoundToInt(totalSeconds / dt));
                    for (int s = 0; s < steps; s++)
                    {
                        for (int i = 0; i < town.Tuanzis.Count; i++)
                        {
                            var tz = town.Tuanzis[i];
                            if (tz != null) tz.StepSimulation(dt);
                        }
                    }
                    foreach (var b in grid.GetAllBuildings())
                    {
                        var iv = b != null ? b.GetComponent<BuildingInteriorView>() : null;
                        if (iv != null) iv.SnapCutawayImmediate();
                    }
                }

                // Encourage both free citizens to rest in a MushroomCottage so we can visually verify CottageBed mattress seating!
                var freeCitizens = town.Tuanzis.Where(t => t != null && t.AssignedBuilding == null).ToList();
                var cottages = grid.GetAllBuildings().Where(b => b.BuildingId == "B_MushroomCottage").ToList();
                var heroCottage = cottages.First();
                if (freeCitizens.Count > 0)
                {
                    var sleeper = freeCitizens[0];
                    Vector3 cottageDoor = ((ITownBuildingInterior)heroCottage).DoorThresholdWorldPosition;
                    if (TuanziAIController.TryFindNearestWalkablePosition(cottageDoor, grid.CurrentWorldMin, grid.CurrentWorldMax, out var nearCottage))
                    {
                        if (sleeper.Agent != null && sleeper.Agent.isOnNavMesh) sleeper.Agent.Warp(nearCottage);
                        else sleeper.transform.position = nearCottage;
                    }
                    sleeper.Needs.satiety = 95f;
                    sleeper.Needs.mood = 95f;
                    sleeper.Needs.stamina = 4f;
                }

                StepIndoorWork(11.0f, 0.05f);
                var occupiedCottage = cottages.FirstOrDefault(c => c.GetComponent<BuildingInteriorView>()?.WorkerInsideCount > 0) ?? heroCottage;
                heroCottage = occupiedCottage;

                var indoorWorkers = town.Tuanzis.Where(t => t != null && t.IsInsideBuildingInterior && t.ActiveWorkStationSlot.IsValid).ToList();
                Require(indoorWorkers.Count >= 6,
                    $"进入建筑室内工位工作的团子数量不足，期望 >= 6，实际 {indoorWorkers.Count}");

                int verifiedDeepInside = 0;
                foreach (var w in indoorWorkers)
                {
                    var b = w.ActiveInteriorBuilding;
                    Require(b != null && b is ITownBuildingInterior interior && interior.HasVisibleInterior && interior.WorkerInsideCount >= 1,
                        $"团子 {w.DisplayName} 室内状态与建筑 WorkerInsideCount 不一致");
                    var slot = w.ActiveWorkStationSlot;
                    Vector3 flatWorker = new Vector3(w.transform.position.x, 0f, w.transform.position.z);
                    Vector3 flatSlot = new Vector3(slot.WorldPosition.x, 0f, slot.WorldPosition.z);
                    Vector3 flatDoor = new Vector3(((ITownBuildingInterior)b).DoorThresholdWorldPosition.x, 0f, ((ITownBuildingInterior)b).DoorThresholdWorldPosition.z);
                    Vector3 flatCenter = new Vector3(b.WorldCenter.x, 0f, b.WorldCenter.z);

                    Require(Vector3.Distance(flatWorker, flatSlot) < 0.45f,
                        $"团子 {w.DisplayName} 未抵达室内工位槽位: worker={flatWorker}, slot={flatSlot}");
                    if (slot.IsIndoor)
                    {
                        Require(w.transform.position.y >= slot.FloorHeightY - 0.03f,
                            $"团子 {w.DisplayName} 脚部陷入室内地板: y={w.transform.position.y:F3}, floorY={slot.FloorHeightY:F3}");
                    }
                    if (Vector3.Distance(flatWorker, flatCenter) < Vector3.Distance(flatDoor, flatCenter) + 0.25f)
                    {
                        verifiedDeepInside++;
                    }
                }
                Require(verifiedDeepInside >= 5, $"团子仅停留在门口未深入建筑内部，深入室内数={verifiedDeepInside}");

                // Verify key showcase buildings have active indoor workers
                var bakery = grid.GetAllBuildings().First(b => b.BuildingId == "B_CozyBakery");
                var cafe = grid.GetAllBuildings().First(b => b.BuildingId == "B_CornerCafe");
                var lumber = grid.GetAllBuildings().First(b => b.BuildingId == "B_LumberCamp");
                var quarry = grid.GetAllBuildings().First(b => b.BuildingId == "B_StoneQuarry");
                var craft = grid.GetAllBuildings().First(b => b.BuildingId == "B_CraftWorkshop");
                var bakeryView = bakery.GetComponent<BuildingInteriorView>();
                var cafeView = cafe.GetComponent<BuildingInteriorView>();
                var quarryView = quarry.GetComponent<BuildingInteriorView>();
                var craftView = craft.GetComponent<BuildingInteriorView>();
                var cottageView = heroCottage.GetComponent<BuildingInteriorView>();
                Require(bakeryView != null && bakeryView.WorkerInsideCount >= 1,
                    $"面包房室内工人计数异常: workers={bakeryView?.WorkerInsideCount}");
                Require(cafeView != null && cafeView.WorkerInsideCount >= 1,
                    $"咖啡馆室内工人计数异常: workers={cafeView?.WorkerInsideCount}");
                Require(quarryView != null && quarryView.WorkerInsideCount >= 1,
                    $"采石场室内工人计数异常: workers={quarryView?.WorkerInsideCount}");
                Require(craftView != null && craftView.WorkerInsideCount >= 1,
                    $"手作工坊室内工人计数异常: workers={craftView?.WorkerInsideCount}");

                Debug.Log($"[WorldUpgrade] IndoorWork OK: {indoorWorkers.Count}/{town.Tuanzis.Count} Tuanzis animating inside Pack4 workstations (deepInside={verifiedDeepInside}, cottageWorkers={cottageView?.WorkerInsideCount ?? 0}).");

                void FrameWide(Vector3 pivot, float dist, float pitch, float yaw)
                {
                    town.CameraController.SetBounds(new Vector2(-200f, -200f), new Vector2(200f, 200f), 260f);
                    town.CameraController.SetPitchLimits(4f, 78f);
                    town.CameraController.ApplySavedPose(new TownCameraSavePose
                    {
                        hasPose = true,
                        pivot = new Vector3(pivot.x, 0f, pivot.z),
                        distance = dist,
                        yaw = yaw,
                        pitch = pitch
                    });
                    if (pivot.y > 0.01f && cam != null)
                    {
                        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
                        cam.transform.position = pivot + rot * new Vector3(0f, 0f, -dist);
                        cam.transform.rotation = rot;
                    }
                    foreach (var b in grid.GetAllBuildings())
                    {
                        var iv = b != null ? b.GetComponent<BuildingInteriorView>() : null;
                        if (iv != null) iv.SnapCutawayForCamera(cam);
                    }
                    town.RefreshFootfalls();
                    Canvas.ForceUpdateCanvases();
                }

                // Shot 01: Sunny Day Mega Village Panorama (dist > 46m -> all 19 roofs stay 100% opaque!)
                town.WorldLoop.SetTimeOfDay(0.26f, 1);
                town.WorldLoop.Weather.SetWeather(WorldWeatherType.Sunny, 120f, announce: false);
                FrameWide(new Vector3(0f, 7.5f, 14f), 92f, 12f, -10f);
                Capture(cam, Path.Combine(output, "01_SunnyDay_MegaVillage_Panorama.png"));
                Require(bakeryView.CurrentCutawayAmount <= 0.05f && cafeView.CurrentCutawayAmount <= 0.05f,
                    $"远景全景下建筑屋顶应保持 100% 不透明，实际 bakery={bakeryView.CurrentCutawayAmount:F2}, cafe={cafeView.CurrentCutawayAmount:F2}");

                // Enter Photo Mode (clean HUD-free captures for shots 02..10)
                town.PhotoMode.EnterPhotoMode();
                town.PhotoMode.ControlBar.gameObject.SetActive(false);

                // Shot 07: Close-up Indoor Work — Bakery & Cafe (semi-transparent roof + crisp interiors, zero clipping)
                StepIndoorWork(0.85f, 0.05f);
                Vector3 bakeryCafeMid = (bakery.WorldCenter + cafe.WorldCenter) * 0.5f;
                FrameWide(new Vector3(bakeryCafeMid.x, 1.45f, bakeryCafeMid.z - 0.5f), 17.5f, 34f, -6f);
                Capture(cam, Path.Combine(output, "07_IndoorWork_BakeryAndCafe_Closeup.png"));
                Require(bakeryView.CurrentCutawayAmount >= 0.95f && cafeView.CurrentCutawayAmount >= 0.95f,
                    $"近景特写下室内半透明屋顶未激活: bakery={bakeryView.CurrentCutawayAmount:F2}, cafe={cafeView.CurrentCutawayAmount:F2}");

                // Shot 08: Close-up Indoor Work — LumberCamp & StoneQuarry workstations (North Ridge, facing south)
                StepIndoorWork(0.55f, 0.05f);
                Vector3 lumberQuarryMid = (lumber.WorldCenter + quarry.WorldCenter) * 0.5f;
                FrameWide(new Vector3(lumberQuarryMid.x, 1.45f, lumberQuarryMid.z - 0.5f), 17.5f, 32f, 6f);
                Capture(cam, Path.Combine(output, "08_IndoorWork_WorkshopFarmQuarry_Closeup.png"));
                Require(quarryView.CurrentCutawayAmount >= 0.95f,
                    $"近景特写下采石场半透明屋顶未激活: quarry={quarryView.CurrentCutawayAmount:F2}");

                // Shot 09: Low-Angle Translucent Roof Showcase (pitch ~16 deg, low altitude looking across Bakery / Cafe / Market Street)
                StepIndoorWork(0.45f, 0.05f);
                FrameWide(new Vector3(bakeryCafeMid.x - 1.2f, 1.85f, bakeryCafeMid.z + 0.5f), 25.5f, 16.5f, -12f);
                Capture(cam, Path.Combine(output, "09_LowAngle_TranslucentRoof_Village.png"));
                Require(bakeryView.CurrentCutawayAmount >= 0.95f && cafeView.CurrentCutawayAmount >= 0.95f,
                    $"放低视角 (pitch=16.5°) 下建筑屋顶应切换半透明，实际 bakery={bakeryView.CurrentCutawayAmount:F2}, cafe={cafeView.CurrentCutawayAmount:F2}");

                // Shot 10: Cottage Bed Rest & Translucent Mushroom Cap Close-up (unobstructed angle from front-left)
                if (cottageView != null && cottageView.WorkerInsideCount == 0)
                {
                    cottageView.SetInspectCutaway(true);
                }
                FrameWide(new Vector3(heroCottage.WorldCenter.x, 1.35f, heroCottage.WorldCenter.z + 0.1f), 10.2f, 29f, -18f);
                Capture(cam, Path.Combine(output, "10_IndoorWork_CottageAndCraft_Closeup.png"));
                Require(cottageView == null || cottageView.CurrentCutawayAmount >= 0.95f,
                    $"蘑菇小屋近景特写下半透明屋顶未激活: cottage={cottageView?.CurrentCutawayAmount:F2}");
                if (cottageView != null) cottageView.SetInspectCutaway(false);

                // Shot 11: Signature Profession Actions & Varied Walking Gaits Showcase
                // Frames ConvenienceStore (ShopShelfSort) + MilkTeaShop (MilkTeaShaker) + DairyRanch (RanchTend) + Warehouse (WarehouseCarry)
                // looking south into their front-facing translucent interiors, with strolling & waddling citizens on the brick avenue!
                StepIndoorWork(0.75f, 0.05f);
                var convStore = grid.GetAllBuildings().First(b => b.BuildingId == "B_ConvenienceStore");
                var milkTea = grid.GetAllBuildings().First(b => b.BuildingId == "B_MilkTeaShop");
                var convView = convStore.GetComponent<BuildingInteriorView>();
                var milkTeaView = milkTea.GetComponent<BuildingInteriorView>();
                Vector3 shopMid = (convStore.WorldCenter + milkTea.WorldCenter) * 0.5f;
                if (freeCitizens.Count >= 2)
                {
                    Vector3 roadA = new Vector3(shopMid.x - 1.6f, 0f, shopMid.z + 3.4f);
                    Vector3 roadB = new Vector3(shopMid.x + 1.8f, 0f, shopMid.z + 3.6f);
                    freeCitizens[0].transform.SetPositionAndRotation(roadA, Quaternion.Euler(0f, 108f, 0f));
                    freeCitizens[1].transform.SetPositionAndRotation(roadB, Quaternion.Euler(0f, -72f, 0f));
                    var d0 = freeCitizens[0].VisualFacade?.GetComponent<TuanziWorkMotionDriver>();
                    var d1 = freeCitizens[1].VisualFacade?.GetComponent<TuanziWorkMotionDriver>();
                    d0?.SampleWalkGaitImmediate(TuanziWalkGaitStyle.WaddleDuck, 0.45f, false);
                    d1?.SampleWalkGaitImmediate(TuanziWalkGaitStyle.BriskHustle, 0.80f, false);
                }
                FrameWide(new Vector3(shopMid.x, 1.45f, shopMid.z + 0.4f), 19.5f, 31f, 175f);
                Capture(cam, Path.Combine(output, "11_Professions_And_Gaits_Showcase.png"));
                Require(convView != null && convView.CurrentCutawayAmount >= 0.95f &&
                        milkTeaView != null && milkTeaView.CurrentCutawayAmount >= 0.95f,
                    $"杂货铺/奶茶店特写下半透明屋顶未激活: store={convView?.CurrentCutawayAmount:F2}, milkTea={milkTeaView?.CurrentCutawayAmount:F2}");

                // Shot 02: Zone Boundary Seam Check (crisp Tier 1 -> Tier 2 NW boundary corner (-64, 56) & mounds)
                FrameWide(new Vector3(-62f, 1.8f, 56f), 34f, 24f, -32f);
                Capture(cam, Path.Combine(output, "02_ZoneBoundary_SeamCheck.png"));

                // Shot 03: Unlock Tiers 2..4 & verify 296x248m outer NavMesh reachability + capture huge unlocked valley map (opaque roofs!)
                town.Economy.TrySetStarLevelAtLeast(4, out _);
                town.GrantS9MaterialsForDebug();
                town.Economy.Inventory.Add(TownResourceType.Wood, 600, "测试", false);
                town.Economy.Inventory.Add(TownResourceType.Stone, 600, "测试", false);
                for (int t = 2; t <= 4; t++)
                {
                    Require(grid.TryUnlockNextZone(out string zMsg), $"解锁片区 {t} 失败: {zMsg}");
                }
                Require(grid.UnlockedTier == 4 && grid.CurrentWorldMax == new Vector2(148f, 124f),
                    $"片区 4 边界异常: tier={grid.UnlockedTier}, max={grid.CurrentWorldMax}");
                grid.NavMeshManager.ForceRebuildImmediate();
                Require(TuanziAIController.TryFindNearestWalkablePosition(new Vector3(124f, 0f, 94f),
                    grid.CurrentWorldMin, grid.CurrentWorldMax, out var outerPt) && outerPt.x > 115f,
                    $"扩容后的片区 4 外缘 NavMesh 不可达: probe=(124,0,94), found={outerPt}");

                FrameWide(new Vector3(4f, 3f, 6f), 178f, 35f, -8f);
                Capture(cam, Path.Combine(output, "03_Zone4_Unlocked_296x248m_Map.png"));
                Require(bakeryView.CurrentCutawayAmount <= 0.05f,
                    $"片区 4 远景全图下建筑屋顶应保持 100% 不透明，实际 bakery={bakeryView.CurrentCutawayAmount:F2}");

                // Shot 04: NW 3-Crag Waterfall Massif, Plunge Pool, Wooden Bridge & Windmill Village
                FrameWide(new Vector3(-44f, 7.5f, 112f), 76f, 16f, -14f);
                Capture(cam, Path.Combine(output, "04_Waterfall_And_River_Closeup.png"));

                // Shot 05: Clear Starry Night, Moon, Milky Way, Glowing Village & Interior Windows (far dist > 46m -> opaque roofs!)
                town.WorldLoop.SetTimeOfDay(0.90f, 1);
                FrameWide(new Vector3(-2f, 7.8f, 18f), 74f, -2f, -10f);
                Capture(cam, Path.Combine(output, "05_StarryNight_Moon_MilkyWay.png"));
                Require(bakeryView.CurrentCutawayAmount <= 0.05f,
                    $"星空夜景远景下建筑屋顶应保持 100% 不透明，实际 bakery={bakeryView.CurrentCutawayAmount:F2}");

                // Shot 06: Golden Dusk Countryside Vista (Village, Windmills, Distant Villages & Mountains)
                town.WorldLoop.SetTimeOfDay(0.67f, 1);
                FrameWide(new Vector3(18f, 6.5f, 20f), 88f, 8f, 18f);
                Capture(cam, Path.Combine(output, "06_GoldenDusk_CountrysideVista.png"));

                town.PhotoMode.ExitPhotoMode();
                Debug.Log("[WorldUpgrade] PASS: All assertions (148x124 map, legacy 68x56 & 108x92 remaps, Pack4 registry, 3D indoor geometric clearance, 20 profession motions, 6 walking gaits & varied speeds, translucent roof close/low-angle & far-opaque triggers, Tier 4 outer NavMesh) & 11 showcase captures completed.");
            }
            finally
            {
                DayNightCycleController.ResetShaderGlobals();
                TownWorldLoopRegistry.Clear();
                TownWonderServiceRegistry.Clear();
                if (Directory.Exists(temp)) Directory.Delete(temp, true);
            }
        }

        // -------------------------------------------------------------------
        // 20 Profession Motions & 6 Walking Gaits / Non-Uniform Speed Audit
        // -------------------------------------------------------------------

        private static void VerifyProfessionsAndGaits(TownReleaseController town)
        {
            var allStyles = (TuanziWorkMotionStyle[])Enum.GetValues(typeof(TuanziWorkMotionStyle));
            var allStations = (WorkStationKind[])Enum.GetValues(typeof(WorkStationKind));
            var allGaits = (TuanziWalkGaitStyle[])Enum.GetValues(typeof(TuanziWalkGaitStyle));
            Require(allStyles.Length == 20, $"TuanziWorkMotionStyle 数量应为 20，实际 {allStyles.Length}");
            Require(allStations.Length == 22, $"WorkStationKind 数量应为 22，实际 {allStations.Length}");
            Require(allGaits.Length == 6, $"TuanziWalkGaitStyle 数量应为 6，实际 {allGaits.Length}");

            // Explicit distinct WorkStationKind -> TuanziWorkMotionStyle assertions
            var sFarm = TuanziWorkMotionDriver.ResolveStyleForWorkStation(WorkStationKind.FarmFurrow);
            var sOrchard = TuanziWorkMotionDriver.ResolveStyleForWorkStation(WorkStationKind.OrchardTree);
            var sRanch = TuanziWorkMotionDriver.ResolveStyleForWorkStation(WorkStationKind.RanchPen);
            Require(sFarm == TuanziWorkMotionStyle.HoeHarvest && sOrchard == TuanziWorkMotionStyle.OrchardPick && sRanch == TuanziWorkMotionStyle.RanchTend &&
                    sFarm != sOrchard && sOrchard != sRanch && sFarm != sRanch,
                $"农林牧工位动作未区分: Farm={sFarm}, Orchard={sOrchard}, Ranch={sRanch}");

            var sShelf = TuanziWorkMotionDriver.ResolveStyleForWorkStation(WorkStationKind.ShopShelfSort);
            var sPlaza = TuanziWorkMotionDriver.ResolveStyleForWorkStation(WorkStationKind.PlazaBell);
            Require(sShelf == TuanziWorkMotionStyle.ShopShelfSort && sPlaza == TuanziWorkMotionStyle.ClerkWave && sShelf != sPlaza,
                $"杂货铺理货与广场动作未区分: ShopShelfSort={sShelf}, PlazaBell={sPlaza}");

            var sWarehouse = TuanziWorkMotionDriver.ResolveStyleForWorkStation(WorkStationKind.WarehouseCrates);
            var sLumber = TuanziWorkMotionDriver.ResolveStyleForWorkStation(WorkStationKind.LumberSawbuck);
            var sQuarry = TuanziWorkMotionDriver.ResolveStyleForWorkStation(WorkStationKind.QuarryOreVein);
            Require(sWarehouse == TuanziWorkMotionStyle.WarehouseCarry && sLumber == TuanziWorkMotionStyle.HammerStrike && sQuarry == TuanziWorkMotionStyle.QuarryMine &&
                    sWarehouse != sLumber && sLumber != sQuarry && sWarehouse != sQuarry,
                $"仓库/伐木/采石工位动作未区分: Warehouse={sWarehouse}, Lumber={sLumber}, Quarry={sQuarry}");

            var sOven = TuanziWorkMotionDriver.ResolveStyleForWorkStation(WorkStationKind.BakeryOven);
            var sCounter = TuanziWorkMotionDriver.ResolveStyleForWorkStation(WorkStationKind.BakeryCounter);
            var sWok = TuanziWorkMotionDriver.ResolveStyleForWorkStation(WorkStationKind.CanteenWok);
            Require(sOven == TuanziWorkMotionStyle.OvenBake && sCounter == TuanziWorkMotionStyle.KneadBake && sWok == TuanziWorkMotionStyle.WokCook &&
                    sOven != sCounter && sCounter != sWok && sOven != sWok,
                $"烘焙炉/揉面台/食堂炒锅动作未区分: Oven={sOven}, Counter={sCounter}, Wok={sWok}");

            var sCafe = TuanziWorkMotionDriver.ResolveStyleForWorkStation(WorkStationKind.CafeEspresso);
            var sMilkTea = TuanziWorkMotionDriver.ResolveStyleForWorkStation(WorkStationKind.MilkTeaShaker);
            Require(sCafe == TuanziWorkMotionStyle.CafePour && sMilkTea == TuanziWorkMotionStyle.ShakeBrew && sCafe != sMilkTea,
                $"咖啡手冲与奶茶摇摇杯动作未区分: Cafe={sCafe}, MilkTea={sMilkTea}");

            // Spawn isolated probe Tuanzi to sample all 20 work styles, 22 stations, and 6 walking gaits
            var probe = Object.Instantiate(town.TuanziPrefab, new Vector3(0f, 0f, 0f), Quaternion.identity);
            try
            {
                var facade = probe.GetComponentInChildren<TuanziVisualFacade>(true);
                Require(facade != null, "Probe Tuanzi 缺少 TuanziVisualFacade");
                var driver = facade.GetComponent<TuanziWorkMotionDriver>() ?? facade.gameObject.AddComponent<TuanziWorkMotionDriver>();
                Transform pelvis = facade.PelvisPivot;
                Transform spine = facade.SpinePivot;
                Transform head = facade.HeadPivot;
                Transform armL = facade.ArmUpperLPivot;
                Transform armR = facade.ArmUpperRPivot;
                Require(pelvis != null && spine != null && head != null && armL != null && armR != null,
                    "Probe Tuanzi 缺少骨骼枢轴 (Pelvis/Spine/Head/ArmL/ArmR)");

                Vector3 restPelvisRoot = facade.transform.InverseTransformPoint(pelvis.position);
                float[] samplePhases = { 0.35f, 1.15f, 2.05f };

                static bool IsFiniteVec(Vector3 v) =>
                    !float.IsNaN(v.x) && !float.IsNaN(v.y) && !float.IsNaN(v.z) &&
                    !float.IsInfinity(v.x) && !float.IsInfinity(v.y) && !float.IsInfinity(v.z);

                static bool IsFiniteQuat(Quaternion q) =>
                    !float.IsNaN(q.x) && !float.IsNaN(q.y) && !float.IsNaN(q.z) && !float.IsNaN(q.w);

                static float AngleDelta(Quaternion a, Quaternion b) => Quaternion.Angle(a, b);

                float[] CapturePoseSignature(Action<float> applyAtPhase, bool checkPelvisClamp, string label)
                {
                    var sig = new float[samplePhases.Length * 19];
                    int k = 0;
                    for (int p = 0; p < samplePhases.Length; p++)
                    {
                        applyAtPhase(samplePhases[p]);
                        Require(IsFiniteVec(pelvis.localPosition) && IsFiniteQuat(pelvis.localRotation) &&
                                IsFiniteQuat(spine.localRotation) && IsFiniteQuat(head.localRotation) &&
                                IsFiniteQuat(armL.localRotation) && IsFiniteQuat(armR.localRotation),
                            $"姿势采样出现 NaN/Infinity: {label} @ t={samplePhases[p]:F2}");

                        Vector3 pelvisRoot = facade.transform.InverseTransformPoint(pelvis.position);
                        Vector3 delta = pelvisRoot - restPelvisRoot;
                        if (checkPelvisClamp)
                        {
                            Require(delta.y >= -0.005f && Mathf.Abs(delta.x) <= 0.052f && delta.z >= -0.052f && delta.z <= 0.062f,
                                $"{label} @ t={samplePhases[p]:F2} 骨盆位移超出防穿模红线: delta=({delta.x:F4},{delta.y:F4},{delta.z:F4})");
                        }

                        sig[k++] = delta.x; sig[k++] = delta.y; sig[k++] = delta.z;
                        sig[k++] = pelvis.localRotation.x; sig[k++] = pelvis.localRotation.y; sig[k++] = pelvis.localRotation.z; sig[k++] = pelvis.localRotation.w;
                        sig[k++] = spine.localRotation.x;  sig[k++] = spine.localRotation.y;  sig[k++] = spine.localRotation.z;  sig[k++] = spine.localRotation.w;
                        sig[k++] = head.localRotation.x;   sig[k++] = head.localRotation.y;   sig[k++] = head.localRotation.z;   sig[k++] = head.localRotation.w;
                        sig[k++] = armL.localRotation.x;   sig[k++] = armL.localRotation.y;   sig[k++] = armR.localRotation.x;   sig[k++] = armR.localRotation.y;
                    }
                    return sig;
                }

                static float SignatureDiff(float[] a, float[] b)
                {
                    float sum = 0f;
                    int stride = 19;
                    for (int offset = 0; offset < a.Length; offset += stride)
                    {
                        Vector3 da = new Vector3(a[offset], a[offset + 1], a[offset + 2]);
                        Vector3 db = new Vector3(b[offset], b[offset + 1], b[offset + 2]);
                        sum += Vector3.Distance(da, db) * 40f;
                        sum += AngleDelta(new Quaternion(a[offset + 3], a[offset + 4], a[offset + 5], a[offset + 6]),
                                          new Quaternion(b[offset + 3], b[offset + 4], b[offset + 5], b[offset + 6]));
                        sum += AngleDelta(new Quaternion(a[offset + 7], a[offset + 8], a[offset + 9], a[offset + 10]),
                                          new Quaternion(b[offset + 7], b[offset + 8], b[offset + 9], b[offset + 10]));
                        sum += AngleDelta(new Quaternion(a[offset + 11], a[offset + 12], a[offset + 13], a[offset + 14]),
                                          new Quaternion(b[offset + 11], b[offset + 12], b[offset + 13], b[offset + 14]));
                        sum += (Mathf.Abs(a[offset + 15] - b[offset + 15]) + Mathf.Abs(a[offset + 16] - b[offset + 16]) +
                                Mathf.Abs(a[offset + 17] - b[offset + 17]) + Mathf.Abs(a[offset + 18] - b[offset + 18])) * 45f;
                    }
                    return sum;
                }

                // 1) Sample all 20 work styles & assert pairwise distinctness + anti-clipping pelvis bounds
                var workSigs = new Dictionary<TuanziWorkMotionStyle, float[]>();
                foreach (var st in allStyles)
                {
                    workSigs[st] = CapturePoseSignature(t => driver.SampleWorkPoseImmediate(st, t), checkPelvisClamp: true, $"Style.{st}");
                }
                for (int i = 0; i < allStyles.Length; i++)
                {
                    for (int j = i + 1; j < allStyles.Length; j++)
                    {
                        float diff = SignatureDiff(workSigs[allStyles[i]], workSigs[allStyles[j]]);
                        Require(diff > 1.5f, $"职业动作 {allStyles[i]} 与 {allStyles[j]} 骨骼姿势过于雷同 (diff={diff:F2})");
                    }
                }

                // 2) Sample all 22 WorkStationKind mappings & assert zero NaN + anti-clipping bounds
                foreach (var kind in allStations)
                {
                    CapturePoseSignature(t => driver.SampleStationPoseImmediate(kind, t), checkPelvisClamp: true, $"Station.{kind}");
                }

                // 3) Sample all 6 walking gaits & assert pairwise distinct skeletal postures
                var gaitSigs = new Dictionary<TuanziWalkGaitStyle, float[]>();
                foreach (var g in allGaits)
                {
                    gaitSigs[g] = CapturePoseSignature(t => driver.SampleWalkGaitImmediate(g, t, false), checkPelvisClamp: false, $"Gait.{g}");
                }
                for (int i = 0; i < allGaits.Length; i++)
                {
                    for (int j = i + 1; j < allGaits.Length; j++)
                    {
                        float diff = SignatureDiff(gaitSigs[allGaits[i]], gaitSigs[allGaits[j]]);
                        Require(diff > 2.0f, $"走路步态 {allGaits[i]} 与 {allGaits[j]} 骨骼姿势过于雷同 (diff={diff:F2})");
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(probe.gameObject);
            }

            // 4) Audit the 14 starter Tuanzis in Town_Release for gait diversity (>= 5 / all 6) and speed spread (max/min >= 1.25)
            var distinctGaits = new HashSet<TuanziWalkGaitStyle>();
            float minMul = float.MaxValue;
            float maxMul = float.MinValue;
            foreach (var tz in town.Tuanzis)
            {
                if (tz == null) continue;
                distinctGaits.Add(tz.WalkGaitStyle);
                float mul = tz.PersonalMoveSpeedMultiplier;
                if (mul < minMul) minMul = mul;
                if (mul > maxMul) maxMul = mul;
            }
            float speedRatio = minMul > 0.01f ? maxMul / minMul : 0f;
            Require(distinctGaits.Count >= 5, $"14 只初始团子走路姿势覆盖不足，期望 >= 5 种，实际 {distinctGaits.Count}/6");
            Require(speedRatio >= 1.25f, $"初始团子个体走速差异不足，期望 max/min >= 1.25，实际 {minMul:F2}..{maxMul:F2} (ratio={speedRatio:F2})");

            Debug.Log($"[WorldUpgrade] Motions & Gaits Audit PASS: 20/20 distinct work styles (pelvis anti-clip OK), 22/22 station kinds OK, 6/6 distinct walk gaits, 14 starters cover {distinctGaits.Count}/6 gaits with speed range {minMul:F2}x..{maxMul:F2}x (ratio={speedRatio:F2}x).");
        }

        // -------------------------------------------------------------------
        // 3D Geometric Indoor Clearance Verification (Zero-Clipping Audit)
        // -------------------------------------------------------------------

        private static void VerifyIndoorGeometricClearance(GridBuildingController grid)
        {
            const float tuanziRadius = 0.34f;
            const float minPairwiseSlotSpacing = 0.85f;
            var violations = new List<string>();
            int checkedBuildings = 0;
            int checkedSlots = 0;

            foreach (var building in grid.GetAllBuildings())
            {
                if (building == null) continue;
                var view = building.GetComponent<BuildingInteriorView>();
                if (view == null || !view.HasVisibleInterior) continue;

                // Ensure interior stage mesh is spawned so we can inspect its actual 3D geometry
                view.SetInspectCutaway(true);
                view.SnapCutawayImmediate();

                var probes = new List<object>();
                var slots = new List<WorkStationSlot>();
                try
                {
                    for (int k = 0; k < 8; k++)
                    {
                        var probe = new object();
                        if (!view.TryReserveWorkStation(probe, out WorkStationSlot slot) || !slot.IsValid)
                            break;
                        probes.Add(probe);
                        slots.Add(slot);
                    }

                    Require(slots.Count >= 1, $"建筑 {building.BuildingId} HasVisibleInterior=true 但无可用 WorkStationSlot");
                    checkedBuildings++;

                    // Verify slot metadata & pairwise spacing
                    for (int i = 0; i < slots.Count; i++)
                    {
                        checkedSlots++;
                        var s = slots[i];
                        if (s.IsIndoor && s.FloorHeightY <= 0.01f)
                        {
                            violations.Add($"{building.BuildingId} slot[{i}] ({s.WorkStationKind}): FloorHeightY={s.FloorHeightY:F3} <= 0");
                        }
                        if (float.IsNaN(s.ApproachWaypointWorldPos.x) || float.IsNaN(s.ApproachWaypointWorldPos.z))
                        {
                            violations.Add($"{building.BuildingId} slot[{i}] ({s.WorkStationKind}): ApproachWaypointWorldPos invalid");
                        }
                        float wpDistFromCenter = Vector2.Distance(
                            new Vector2(s.ApproachWaypointWorldPos.x, s.ApproachWaypointWorldPos.z),
                            new Vector2(building.WorldCenter.x, building.WorldCenter.z));
                        float maxRadius = building.Definition != null
                            ? Mathf.Max(building.Definition.primaryFootprint.x, building.Definition.primaryFootprint.y) * GridConstants.PrimaryCellSize * 0.85f
                            : 8f;
                        if (wpDistFromCenter > maxRadius)
                        {
                            violations.Add($"{building.BuildingId} slot[{i}] ApproachWaypoint 偏离建筑范围 ({wpDistFromCenter:F2}m > {maxRadius:F2}m)");
                        }

                        for (int j = i + 1; j < slots.Count; j++)
                        {
                            float pairDist = Vector2.Distance(
                                new Vector2(s.WorldPosition.x, s.WorldPosition.z),
                                new Vector2(slots[j].WorldPosition.x, slots[j].WorldPosition.z));
                            if (pairDist < minPairwiseSlotSpacing)
                            {
                                violations.Add($"{building.BuildingId} slot[{i}] vs slot[{j}] 间距过近: {pairDist:F2}m < {minPairwiseSlotSpacing:F2}m");
                            }
                        }
                    }

                    // Locate the spawned Pack4 interior mesh under this building
                    MeshFilter interiorMf = building.GetComponentsInChildren<MeshFilter>(true)
                        .FirstOrDefault(mf => mf != null && mf.sharedMesh != null &&
                                              mf.sharedMesh.name.StartsWith("Mesh_P4_Interior_", StringComparison.Ordinal));
                    if (interiorMf != null)
                    {
                        Mesh mesh = interiorMf.sharedMesh;
                        var verts = mesh.vertices;
                        var tris = mesh.triangles;
                        Matrix4x4 meshToBuilding = building.transform.worldToLocalMatrix * interiorMf.transform.localToWorldMatrix;
                        var localVerts = new Vector3[verts.Length];
                        for (int v = 0; v < verts.Length; v++) localVerts[v] = meshToBuilding.MultiplyPoint3x4(verts[v]);

                        for (int i = 0; i < slots.Count; i++)
                        {
                            var s = slots[i];
                            // Skip intentional CottageBed mattress contact
                            if (s.WorkStationKind == WorkStationKind.CottageBed) continue;

                            Vector3 slotLocal = building.transform.InverseTransformPoint(s.WorldPosition);
                            float yMin = s.FloorHeightY + 0.08f;
                            float yMax = s.FloorHeightY + 0.90f;

                            if (TryFindCylinderMeshIntersection(localVerts, tris, new Vector2(slotLocal.x, slotLocal.z), tuanziRadius, yMin, yMax, out float minDist, out Vector3 hitPt))
                            {
                                violations.Add($"{building.BuildingId} slot[{i}] ({s.WorkStationKind}) @ local({slotLocal.x:F2},{slotLocal.z:F2}) 与 Pack4 家具穿模: dist={minDist:F3}m < {tuanziRadius:F2}m, hit=({hitPt.x:F2},{hitPt.y:F2},{hitPt.z:F2})");
                            }
                        }
                    }
                }
                finally
                {
                    foreach (var p in probes) view.ReleaseWorkStation(p);
                    view.SetInspectCutaway(false);
                    view.SnapCutawayImmediate();
                }
            }

            Debug.Log($"[WorldUpgrade] 3D Geometric Clearance Audit: {checkedBuildings} interior buildings, {checkedSlots} workstation slots, {violations.Count} violations.");
            if (violations.Count > 0)
            {
                foreach (var v in violations) Debug.LogError("[WorldUpgrade][ClearanceViolation] " + v);
                Require(false, $"室内 3D 穿模检测失败 ({violations.Count} 处冲突): {string.Join(" | ", violations.Take(4))}");
            }
        }

        private static bool TryFindCylinderMeshIntersection(
            Vector3[] verts,
            int[] tris,
            Vector2 cylCenterXZ,
            float radius,
            float yMin,
            float yMax,
            out float closestDist,
            out Vector3 closestHit)
        {
            closestDist = float.MaxValue;
            closestHit = Vector3.zero;
            float rSq = radius * radius;
            var polyA = new List<Vector3>(6);
            var polyB = new List<Vector3>(6);

            for (int t = 0; t < tris.Length; t += 3)
            {
                Vector3 a = verts[tris[t]];
                Vector3 b = verts[tris[t + 1]];
                Vector3 c = verts[tris[t + 2]];

                // Fast vertical slab reject
                float triMaxY = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
                float triMinY = Mathf.Min(a.y, Mathf.Min(b.y, c.y));
                if (triMaxY <= yMin || triMinY >= yMax) continue;

                // Fast XZ AABB reject
                float triMaxX = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
                float triMinX = Mathf.Min(a.x, Mathf.Min(b.x, c.x));
                float triMaxZ = Mathf.Max(a.z, Mathf.Max(b.z, c.z));
                float triMinZ = Mathf.Min(a.z, Mathf.Min(b.z, c.z));
                if (triMaxX < cylCenterXZ.x - radius || triMinX > cylCenterXZ.x + radius ||
                    triMaxZ < cylCenterXZ.y - radius || triMinZ > cylCenterXZ.y + radius)
                {
                    continue;
                }

                // Clip triangle to vertical slab [yMin, yMax]
                polyA.Clear();
                polyA.Add(a);
                polyA.Add(b);
                polyA.Add(c);
                ClipPolygonY(polyA, polyB, yMin, keepAbove: true);
                if (polyB.Count < 3) continue;
                ClipPolygonY(polyB, polyA, yMax, keepAbove: false);
                if (polyA.Count < 3) continue;

                // Test clipped convex polygon (fan triangles) in XZ against circle (cylCenterXZ, radius)
                for (int i = 1; i < polyA.Count - 1; i++)
                {
                    float dSq = PointToTriangleDistanceSqXZ(cylCenterXZ, polyA[0], polyA[i], polyA[i + 1], out Vector3 hit);
                    if (dSq < rSq && dSq < closestDist * closestDist)
                    {
                        closestDist = Mathf.Sqrt(dSq);
                        closestHit = hit;
                    }
                }
            }

            return closestDist < radius;
        }

        private static void ClipPolygonY(List<Vector3> input, List<Vector3> output, float planeY, bool keepAbove)
        {
            output.Clear();
            int count = input.Count;
            if (count == 0) return;

            for (int i = 0; i < count; i++)
            {
                Vector3 curr = input[i];
                Vector3 next = input[(i + 1) % count];
                bool currIn = keepAbove ? curr.y >= planeY : curr.y <= planeY;
                bool nextIn = keepAbove ? next.y >= planeY : next.y <= planeY;

                if (currIn) output.Add(curr);
                if (currIn != nextIn)
                {
                    float denom = next.y - curr.y;
                    float frac = Mathf.Abs(denom) > 1e-6f ? Mathf.Clamp01((planeY - curr.y) / denom) : 0.5f;
                    output.Add(Vector3.Lerp(curr, next, frac));
                }
            }
        }

        private static float PointToTriangleDistanceSqXZ(Vector2 p, Vector3 v0, Vector3 v1, Vector3 v2, out Vector3 closest3D)
        {
            Vector2 a = new Vector2(v0.x, v0.z);
            Vector2 b = new Vector2(v1.x, v1.z);
            Vector2 c = new Vector2(v2.x, v2.z);

            // Check if p is inside triangle (a, b, c) in XZ
            float d1 = Cross2D(b - a, p - a);
            float d2 = Cross2D(c - b, p - b);
            float d3 = Cross2D(a - c, p - c);
            bool hasNeg = (d1 < 0f) || (d2 < 0f) || (d3 < 0f);
            bool hasPos = (d1 > 0f) || (d2 > 0f) || (d3 > 0f);
            if (!(hasNeg && hasPos))
            {
                closest3D = new Vector3(p.x, (v0.y + v1.y + v2.y) / 3f, p.y);
                return 0f;
            }

            float bestSq = PointToSegmentSqXZ(p, v0, v1, out Vector3 hit01);
            closest3D = hit01;

            float sq12 = PointToSegmentSqXZ(p, v1, v2, out Vector3 hit12);
            if (sq12 < bestSq) { bestSq = sq12; closest3D = hit12; }

            float sq20 = PointToSegmentSqXZ(p, v2, v0, out Vector3 hit20);
            if (sq20 < bestSq) { bestSq = sq20; closest3D = hit20; }

            return bestSq;
        }

        private static float PointToSegmentSqXZ(Vector2 p, Vector3 v0, Vector3 v1, out Vector3 hit3D)
        {
            Vector2 a = new Vector2(v0.x, v0.z);
            Vector2 b = new Vector2(v1.x, v1.z);
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            float t = lenSq > 1e-8f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq) : 0f;
            Vector2 q = a + ab * t;
            hit3D = Vector3.Lerp(v0, v1, t);
            return (p - q).sqrMagnitude;
        }

        private static float Cross2D(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;
    }
}
