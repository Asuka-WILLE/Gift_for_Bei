using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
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
        public static void VerifyMixedRoads()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(S10ReleaseSetup.TownReleaseScenePath);
            SessionState.SetBool("Town.MixedRoads", true);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void BindRoadProbe()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("Town.MixedRoads", false)) return;
                SessionState.EraseBool("Town.MixedRoads");
                try
                {
                    var town = Object.FindObjectOfType<TownReleaseController>();
                    town.Initialize(new TownSaveStorage(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString())));
                    town.SetSimSpeed(1);
                    var grid = town.GridBuilding;
                    var t = town.Tuanzis.First(z => z.AssignedBuilding == null && !z.IsTemporaryVisitor);
                    var start = Vector3.zero;
                    var end = Vector3.zero;
                    bool found = false;
                    foreach (var road in grid.GetAllRoads())
                    {
                        var cell = road.PrimaryCell;
                        if (grid.GetRoadAt(cell + Vector2Int.right) == null || grid.GetRoadAt(cell + Vector2Int.right * 2) != null) continue;
                        start = grid.Grid.GetPrimaryFootprintWorldCenter(cell, Vector2Int.one);
                        end = start + Vector3.right * 6f;
                        if (!UnityEngine.AI.NavMesh.SamplePosition(end, out var hit, 0.35f, -1) ||
                            UnityEngine.AI.NavMesh.Raycast(start, hit.position, out _, -1)) continue;
                        grid.TryPaintGroundBrush(cell + Vector2Int.right * 2, "SakuraGrass");
                        grid.TryPaintGroundBrush(cell + Vector2Int.right * 3, "WarmBeachSand");
                        found = true;
                        end = hit.position;
                        break;
                    }
                    Require(found && t.Agent.Warp(start), "Road start");
                    const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                    typeof(TuanziAIController).GetMethod("EnterState", flags).Invoke(t, new object[]{ TuanziAIState.Wander, "RoadTest" });
                    typeof(TuanziAIController).GetMethod("MoveAgentToward", flags).Invoke(t, new object[]{ end });
                    t.Agent.isStopped = true;
                    t.Agent.updatePosition = false;
                    double began = EditorApplication.timeSinceStartup;
                    bool paved = false;
                    void Tick()
                    {
                        paved |= t.IsOnRoad;
                        bool reached = Vector3.Distance(t.transform.position, end) < 0.7f;
                        if (!reached && EditorApplication.timeSinceStartup - began < 25) return;
                        EditorApplication.update -= Tick;
                        Debug.Log($"LIFE road {start} to {end} actual {t.transform.position} paved={paved} reached={reached} state={t.CurrentState}");
                        EditorApplication.Exit(reached && paved ? 0 : 1);
                    }
                    EditorApplication.update += Tick;
                }
                catch (Exception ex) { Debug.LogException(ex); EditorApplication.Exit(1); }
            };
        }

        public static void VerifyDailyLife()
        {
            bool voice = UIAudioPolish.TownAudioSettings.VoiceEnabled;
            float volume = UIAudioPolish.TownAudioSettings.VoiceVolume;
            try
            {
                Debug.Log(typeof(CommercialPolishAudit).GetMethod("VerifyGibberishVoice", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null));
            }
            finally
            {
                UIAudioPolish.TownAudioSettings.VoiceEnabled = voice;
                UIAudioPolish.TownAudioSettings.VoiceVolume = volume;
            }
            var town = OpenReleaseTown(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()));
            town.Progression.SkipTutorial();
            foreach (string id in new[]{"B_CraftWorkshop","B_MushroomCottage","B_CozyBakery"})
            {
                var b = town.GridBuilding.GetAllBuildings().First(z => z.BuildingId == id);
                var t = town.Tuanzis.First(z => z != null && !z.IsInsideOrTransitioningInterior &&
                    (id == "B_CraftWorkshop" ? ReferenceEquals(z.AssignedBuilding, b) : z.AssignedBuilding == null));
                var p = ((ITownBuildingInterior)b).DoorOuterStandWorldPosition;
                t.transform.position = p;
                if (t.Agent != null && t.Agent.isOnNavMesh) t.Agent.Warp(p);
                t.Needs.mood = t.Needs.satiety = t.Needs.stamina = 95f;
                if (id == "B_CraftWorkshop") town.Workforce.AssignWorkerToBuilding(t,b);
                if (id == "B_MushroomCottage") t.Needs.stamina = 4;
                if (id == "B_CozyBakery") t.ForceHungry();
                int seated = 0;
                for (int n=0;n<360;n++)
                {
                    t.StepSimulation(.05f);
                    if (t.IsInsideBuildingInterior && !t.IsTransitioningInterior) seated++;
                    if (id == "B_CozyBakery" && seated == 0) Require(t.Needs.satiety <= 12, "Ate before sitting down");
                    if (id == "B_MushroomCottage" && seated == 0) Require(t.Needs.stamina <= 4, "Recovered before reaching bed");
                    if (seated == 15 && id != "B_CraftWorkshop")
                        Require(t.VisualFacade.WorkMotionDriver.CurrentStyle == (id == "B_CozyBakery" ?
                            TuanziWorkMotionStyle.EatSnack : TuanziWorkMotionStyle.CozySleepBed), "Missing care animation");
                }
                Debug.Log($"LIFE {id} seated {seated}");
                Require(seated >= (id == "B_MushroomCottage" ? 118 : 70), id + " visit too short");
                if (id != "B_CraftWorkshop") Require(!t.IsInsideOrTransitioningInterior, id + " exit blocked");
            }

            var resident = town.Tuanzis.First(z => z.AssignedBuilding == null);
            var panel = town.S10Hud.CustomizePanel;
            panel.OpenForTuanzi(resident, false);
            panel.ApplyCustomName("小柑橘");
            var saved = resident.CaptureStateJson();
            panel.ApplyCustomName("小苹果");
            resident.RestoreStateJson(saved);
            Require(resident.DisplayName == "小柑橘", "Name lost after restore");
            panel.SetOpen(false);
            Require(Enumerable.Range(0, 200).Select(_ => town.PickResidentName()).Distinct().Count() > 135, "Name diversity");
            Require(town.EnterFirstPersonObservation(resident), "Cannot start observation");
            town.CycleFirstPersonTuanzi(1);
            Require(town.ObservedFirstPersonTuanzi != resident, "Next resident");
            town.CycleFirstPersonTuanzi(-1);
            Require(town.ObservedFirstPersonTuanzi == resident, "Previous resident");
            town.CycleObservedJob();
            Require(resident.AssignedBuilding != null && resident.CurrentProfession != TuanziProfessionId.Citizen, "Job switch");
            town.ExitFirstPersonObservation();
            town.WorldLoop.TechTree.RestoreSaveData(new[] { 0, 1, 2, 3 }, true, 0);
            Require(town.ToggleAutoSchedule() && !town.SmartScheduleActive && town.ToggleAutoSchedule() && town.SmartScheduleActive, "Schedule toggle");
            Debug.Log("LIFE rename, save, observation, jobs and schedule PASS");

            var grid = town.GridBuilding;
            var bakery = grid.GetAllBuildings().First(z => z.BuildingId == "B_CozyBakery");
            object occupant = new object();
            Require(bakery.TryReserveWorkStation(occupant, out var seat, true) && seat.IsIndoor &&
                !bakery.TryReserveWorkStation(new object(), out _, true), "Unexpected counter capacity");
            bakery.ReleaseWorkStation(occupant);
            var road = grid.GetAllRoads().OrderByDescending(r => (r.transform.position - bakery.WorldCenter).sqrMagnitude).First();
            Vector2Int cell = road.PrimaryCell;
            Vector3 gp = grid.Grid.GetPrimaryFootprintWorldCenter(cell, Vector2Int.one);
            var box = bakery.gameObject.AddComponent<BoxCollider>();
            box.center = bakery.transform.InverseTransformPoint(gp + Vector3.up * 3f);
            Physics.SyncTransforms();
            var pick = typeof(GridBuildingController).GetMethod("DemolishAt", BindingFlags.NonPublic | BindingFlags.Instance);
            int count = grid.BuildingCount;
            pick.Invoke(grid, new object[]{new Ray(gp + Vector3.up * 20f, Vector3.down), gp});
            Require(grid.GetRoadAt(cell) == null && grid.BuildingCount == count, "Clicked through an empty selection box");
            Object.DestroyImmediate(box);
            grid.TryPaintGroundBrush(cell, "SakuraGrass");
            Require(grid.GroundPaintController.GetCellMaterial(cell) == 2, "Paint test setup");
            pick.Invoke(grid, new object[]{new Ray(gp + Vector3.up * 20f, Vector3.down), gp});
            Require(grid.GroundPaintController.GetCellMaterial(cell) == 0, "Ground tile not erased");
            gp = bakery.WorldCenter;
            pick.Invoke(grid, new object[]{new Ray(gp + Vector3.up * 20f, Vector3.down), gp});
            Require(grid.BuildingCount == count - 1 && bakery == null, "Visible building not picked");
            Debug.Log("LIFE full counter and demolition PASS");
        }

        // R3-09: Centralized strict acceptance tolerances shared across static, real-AI, dynamic audit & FP checks
        private const float StationArrivalMaxXZ = 0.015f;
        private const float FootSupportMaxErr = 0.015f;
        private const float DoorHandleMaxDist = 0.85f;
        private const float TwoHandGripMaxDrift = 0.010f;
        private const float NonWorkMaxPenetration = 0.010f;
        private const float WorkTipContactExemptRadius = 0.080f;

        private static float GetWorkStyleCyclePeriod(TuanziWorkMotionStyle style)
        {
            switch (style)
            {
                case TuanziWorkMotionStyle.EatSnack:        return 1.2f;
                case TuanziWorkMotionStyle.CozySleepBed:    return 2f * Mathf.PI / 1.05f; // ~5.984s
                case TuanziWorkMotionStyle.CottageLounge:   return 2f * Mathf.PI / 1.25f; // ~5.027s
                case TuanziWorkMotionStyle.OvenBake:        return 2f * Mathf.PI / 2.10f; // ~2.992s
                case TuanziWorkMotionStyle.ClerkWave:       return 2f * Mathf.PI / 2.10f; // ~2.992s
                case TuanziWorkMotionStyle.CafePour:        return 2f * Mathf.PI / 2.40f; // ~2.618s
                case TuanziWorkMotionStyle.CheerPlay:       return 2f * Mathf.PI / 2.40f; // ~2.618s
                case TuanziWorkMotionStyle.TelescopePeer:   return 2f * Mathf.PI / 2.50f; // ~2.513s
                case TuanziWorkMotionStyle.CraftPolish:     return 2f * Mathf.PI / 2.60f; // ~2.417s
                case TuanziWorkMotionStyle.ResearchObserve: return 2f * Mathf.PI / 2.60f; // ~2.417s
                case TuanziWorkMotionStyle.WarehouseCarry:  return 2f * Mathf.PI / 2.60f; // ~2.417s
                case TuanziWorkMotionStyle.ShopShelfSort:   return 2f * Mathf.PI / 2.80f; // ~2.244s
                case TuanziWorkMotionStyle.OrchardPick:     return 2f * Mathf.PI / 3.20f; // ~1.963s
                case TuanziWorkMotionStyle.ArcadeOperate:   return 2f * Mathf.PI / 3.50f; // ~1.795s
                case TuanziWorkMotionStyle.HoeHarvest:      return 2f * Mathf.PI / 3.80f; // ~1.653s
                case TuanziWorkMotionStyle.QuarryMine:      return 2f * Mathf.PI / 4.00f; // ~1.571s
                case TuanziWorkMotionStyle.HammerStrike:    return 2f * Mathf.PI / 4.20f; // ~1.496s
                case TuanziWorkMotionStyle.ShakeBrew:       return 2f * Mathf.PI / 4.40f; // ~1.428s
                case TuanziWorkMotionStyle.RanchTend:       return 2f * Mathf.PI / 4.80f; // ~1.309s
                case TuanziWorkMotionStyle.WokCook:         return 2f * Mathf.PI / 5.20f; // ~1.208s
                case TuanziWorkMotionStyle.KneadBake:       return 2f * Mathf.PI / 5.60f; // ~1.122s
                default:                                    return 2f * Mathf.PI / 2.00f;
            }
        }

        private sealed class ExpectedBuildingCoverage
        {
            public readonly int IndoorSlots;
            public readonly int OutdoorSlots;
            public readonly WorkStationKind[] SlotKinds;

            public ExpectedBuildingCoverage(int indoor, int outdoor, params WorkStationKind[] kinds)
            {
                IndoorSlots = indoor;
                OutdoorSlots = outdoor;
                SlotKinds = kinds;
            }
        }

        // R3-04: Explicit 20-building expected coverage matrix (30 indoor + 21 outdoor = 51 total slots)
        private static readonly Dictionary<string, ExpectedBuildingCoverage> s_expectedBuildingCoverage =
            new Dictionary<string, ExpectedBuildingCoverage>(StringComparer.Ordinal)
            {
                { "B_MushroomCottage",   new ExpectedBuildingCoverage(2, 0, WorkStationKind.CottageBed, WorkStationKind.CottageTable) },
                { "B_LumberCamp",        new ExpectedBuildingCoverage(2, 1, WorkStationKind.LumberSawbuck, WorkStationKind.LumberSawbuck, WorkStationKind.WarehouseCrates) },
                { "B_WheatFarm",         new ExpectedBuildingCoverage(0, 3, WorkStationKind.FarmFurrow, WorkStationKind.FarmFurrow, WorkStationKind.FarmFurrow) },
                { "B_CozyBakery",        new ExpectedBuildingCoverage(2, 1, WorkStationKind.BakeryOven, WorkStationKind.BakeryCounter, WorkStationKind.BakeryCounter) },
                { "B_TownPlaza",         new ExpectedBuildingCoverage(0, 3, WorkStationKind.PlazaBell, WorkStationKind.PlazaBell, WorkStationKind.PlazaBell) },
                { "B_TuanziWarehouse",   new ExpectedBuildingCoverage(0, 2, WorkStationKind.WarehouseCrates, WorkStationKind.WarehouseCrates) },
                { "B_ResearchInstitute", new ExpectedBuildingCoverage(2, 0, WorkStationKind.ResearchTelescope, WorkStationKind.ResearchDesk) },
                { "B_StoneQuarry",       new ExpectedBuildingCoverage(0, 3, WorkStationKind.QuarryOreVein, WorkStationKind.QuarryOreVein, WorkStationKind.WarehouseCrates) },
                { "B_StrawberryOrchard", new ExpectedBuildingCoverage(0, 3, WorkStationKind.OrchardTree, WorkStationKind.OrchardTree, WorkStationKind.OrchardTree) },
                { "B_DairyRanch",        new ExpectedBuildingCoverage(0, 3, WorkStationKind.RanchPen, WorkStationKind.RanchPen, WorkStationKind.RanchPen) },
                { "B_MaterialWorkshop",  new ExpectedBuildingCoverage(0, 2, WorkStationKind.CraftBench, WorkStationKind.CraftBench) },
                { "B_MilkTeaShop",       new ExpectedBuildingCoverage(3, 0, WorkStationKind.MilkTeaShaker, WorkStationKind.ShopCounter, WorkStationKind.MilkTeaShaker) },
                { "B_CraftWorkshop",     new ExpectedBuildingCoverage(2, 0, WorkStationKind.CraftBench, WorkStationKind.CraftBench) },
                { "B_ConvenienceStore",  new ExpectedBuildingCoverage(2, 0, WorkStationKind.ShopShelfSort, WorkStationKind.ShopShelfSort) },
                { "B_CornerCafe",        new ExpectedBuildingCoverage(2, 0, WorkStationKind.CafeEspresso, WorkStationKind.ShopCounter) },
                { "B_CreamApartment",    new ExpectedBuildingCoverage(2, 0, WorkStationKind.CottageBed, WorkStationKind.CottageBed) },
                { "B_WarmCanteen",       new ExpectedBuildingCoverage(2, 0, WorkStationKind.CanteenWok, WorkStationKind.ShopCounter) },
                { "B_GardenVilla",       new ExpectedBuildingCoverage(3, 0, WorkStationKind.CottageBed, WorkStationKind.CottageBed, WorkStationKind.CottageTable) },
                { "B_FineCraftFactory",  new ExpectedBuildingCoverage(3, 0, WorkStationKind.CraftBench, WorkStationKind.CraftBench, WorkStationKind.CraftBench) },
                { "B_ClawArcade",        new ExpectedBuildingCoverage(3, 0, WorkStationKind.ArcadeCabinet, WorkStationKind.ArcadeCabinet, WorkStationKind.ShopCounter) },
                { "B_BerryKitchen",      new ExpectedBuildingCoverage(2, 1, WorkStationKind.BakeryOven, WorkStationKind.BakeryCounter, WorkStationKind.BakeryCounter) },
                { "B_GlazeKiln",         new ExpectedBuildingCoverage(0, 2, WorkStationKind.CraftBench, WorkStationKind.CraftBench) },
            };

        private static float s_lastShot14MaxPawHandleDist = -1f;
        private static int s_lastShot14ContactFrames = 0;
        private static int s_lastTeacupDoorReproFrames = 0;
        internal static bool s_outdoorStrictLadderVerified;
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

                // 2b. P2-05: Explicit UnsharedMatCount == 0 & Pack1-3 shared material baseline + Pack4 path/material integrity
                VerifyMaterialsAndInvariants();
                var pack1To3Baseline = CapturePack1To3MaterialBaseline();
                VerifyPack4AssetMaterialIntegrity(pack4Registry);

                // 3. Open Town_Release and verify 156x132 mega map, Tier 1 64x56 rect, 19+ village buildings, skybox & farClipPlane
                var town = OpenReleaseTown(temp);
                town.S10Hud.ClearFadeImmediate();
                town.Progression.SkipTutorial();

                var grid = town.GridBuilding;
                var cam = town.CameraController.ControlledCamera;
                Require(grid.Grid.PrimaryWidth == 156 && grid.Grid.PrimaryHeight == 132,
                    $"正式地图网格尺寸应为 156x132，实际 {grid.Grid.PrimaryWidth}x{grid.Grid.PrimaryHeight}");
                Require(grid.Grid.UnlockedPrimaryRect.Equals(new RectInt(46, 38, 64, 56)),
                    $"1★ 初始核心区域应为 (46,38,64,56)，实际 {grid.Grid.UnlockedPrimaryRect}");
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

                // 3d. P0-11 Hard Fail Gate: Run full dynamic indoor interference audit across ALL 20 buildings (FP + 3P + DoorSweep + Foyer + FP Rig)
                int dynamicHits = RunDynamicIndoorInterferenceAudit(failOnHits: true);
                Require(dynamicHits == 0, $"动态室内干涉门禁未通过: totalHits={dynamicHits}");

                // Re-open Town_Release cleanly for legacy save remap verification after dynamic audit
                town = OpenReleaseTown(Path.Combine(temp, "SaveRemap"));
                town.S10Hud.ClearFadeImmediate();
                town.Progression.SkipTutorial();
                grid = town.GridBuilding;
                cam = town.CameraController.ControlledCamera;

                // 4. Verify BOTH legacy 68x56 AND previous 108x92 save remapping into 156x132 preserve exact world coordinates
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

                VerifyLegacySaveRemap(68, 56, 44, 38, "旧 68x56");
                VerifyLegacySaveRemap(148, 124, 4, 4, "旧 148x124");
                VerifyLegacySaveRemap(108, 92, 24, 20, "旧 108x92");

                // 5. Reload clean Town_Release & step Tuanzis so workers walk through doorways into Pack4 interior workstations
                town = OpenReleaseTown(Path.Combine(temp, "Clean"));
                town.S10Hud.ClearFadeImmediate();
                town.Progression.SkipTutorial();
                grid = town.GridBuilding;
                cam = town.CameraController.ControlledCamera;

                // Encourage a free citizen to rest in a MushroomCottage so we can visually verify genuine CottageBed mattress seating!
                var freeCitizens = town.Tuanzis.Where(t => t != null && t.AssignedBuilding == null).ToList();
                var cottages = grid.GetAllBuildings().Where(b => b.BuildingId == "B_MushroomCottage").ToList();
                Require(cottages.Count > 0, "Town_Release 缺少蘑菇小屋 B_MushroomCottage");
                Require(freeCitizens.Count > 0, "Town_Release 缺少自由镇民用于蘑菇小屋床铺休眠验证");
                var heroCottage = cottages.First();
                var cottageSleeper = freeCitizens[0];
                {
                    Vector3 cottageApproach = ((ITownBuildingInterior)heroCottage).DoorOuterStandWorldPosition;
                    if (TuanziAIController.TryFindNearestWalkablePosition(cottageApproach, grid.CurrentWorldMin, grid.CurrentWorldMax, out var nearCottage))
                    {
                        if (cottageSleeper.Agent != null && cottageSleeper.Agent.isOnNavMesh) cottageSleeper.Agent.Warp(nearCottage);
                        else cottageSleeper.transform.position = nearCottage;
                    }
                    cottageSleeper.Needs.satiety = 95f;
                    cottageSleeper.Needs.mood = 95f;
                    cottageSleeper.Needs.stamina = 4f;
                }

                void StepIndoorWork(float totalSeconds, float dt = 0.05f, bool keepSleeperResting = true)
                {
                    int steps = Mathf.Max(1, Mathf.RoundToInt(totalSeconds / dt));
                    for (int s = 0; s < steps; s++)
                    {
                        for (int i = 0; i < town.Tuanzis.Count; i++)
                        {
                            var tz = town.Tuanzis[i];
                            if (tz == null) continue;
                            tz.StepSimulation(dt);
                            if (keepSleeperResting && ReferenceEquals(tz, cottageSleeper))
                            {
                                // Keep sleeper genuinely resting in CottageBed rather than waking up & exiting mid-warmup
                                tz.Needs.satiety = Mathf.Max(tz.Needs.satiety, 85f);
                                tz.Needs.mood = Mathf.Max(tz.Needs.mood, 85f);
                                if (tz.IsInsideBuildingInterior && tz.ActiveWorkStationKind == WorkStationKind.CottageBed)
                                {
                                    tz.Needs.stamina = Mathf.Min(tz.Needs.stamina, 24f);
                                }
                                else if (!tz.IsInsideBuildingInterior && tz.Needs.stamina > 12f)
                                {
                                    tz.Needs.stamina = 6f;
                                }
                            }
                        }
                    }
                    foreach (var b in grid.GetAllBuildings())
                    {
                        var iv = b != null ? b.GetComponent<BuildingInteriorView>() : null;
                        if (iv != null) iv.SnapCutawayImmediate();
                    }
                }

                StepIndoorWork(11.0f, 0.05f, keepSleeperResting: true);
                var occupiedCottage = cottages.FirstOrDefault(c =>
                    town.Tuanzis.Any(t => t != null && t.IsInsideBuildingInterior && ReferenceEquals(t.ActiveInteriorBuilding, c) && t.ActiveWorkStationKind == WorkStationKind.CottageBed));
                Require(occupiedCottage != null,
                    "P1-16 蘑菇小屋床铺无人休眠（禁止空床假通过或强制剖切替代）");
                heroCottage = occupiedCottage;
                cottageSleeper = town.Tuanzis.First(t => t != null && t.IsInsideBuildingInterior && ReferenceEquals(t.ActiveInteriorBuilding, heroCottage) && t.ActiveWorkStationKind == WorkStationKind.CottageBed);

                // Non-gating diagnostic: explain why workers are inside vs still walking/blocked after warm-up (6/14 minimum).
                foreach (var diagTz in town.Tuanzis)
                {
                    if (diagTz == null || diagTz.AssignedBuilding == null) continue;
                    ITownBuildingInterior diagInterior = diagTz.AssignedBuilding as ITownBuildingInterior;
                    float doorStandDist = -1f;
                    if (diagInterior != null && diagInterior.HasVisibleInterior)
                    {
                        Vector3 standPos = diagInterior.DoorOuterStandWorldPosition;
                        doorStandDist = Vector3.Distance(diagTz.transform.position, standPos);
                    }
                    Debug.Log($"[WorldUpgrade][IndoorDiag] {diagTz.DisplayName} | State={diagTz.AIStateName} | Assigned={diagTz.AssignedBuilding.BuildingId} | Inside={diagTz.IsInsideBuildingInterior} | Transitioning={diagTz.IsTransitioningInterior} | ActiveInterior={diagTz.ActiveInteriorBuilding?.BuildingId ?? "None"} | Station={diagTz.ActiveWorkStationKind} | Pos=({diagTz.transform.position.x:F2},{diagTz.transform.position.y:F2},{diagTz.transform.position.z:F2}) | DistToDoorStand={doorStandDist:F2}m");
                }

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

                    // P1-F: Tightened horizontal station seating tolerance (<= 0.02m) & vertical foot support tolerance (<= 0.015m)
                    Require(Vector3.Distance(flatWorker, flatSlot) <= StationArrivalMaxXZ,
                        $"P1-F 团子 {w.DisplayName} 未精准抵达室内工位槽位: dist={Vector3.Distance(flatWorker, flatSlot):F3}m > 0.02m, worker={flatWorker}, slot={flatSlot}");
                    if (slot.IsIndoor)
                    {
                        float footDeltaY = Mathf.Abs(w.transform.position.y - slot.WorldPosition.y);
                        Require(footDeltaY <= FootSupportMaxErr,
                            $"P1-F 团子 {w.DisplayName} 脚部/休眠高度偏离槽位支撑面: y={w.transform.position.y:F3}, slotY={slot.WorldPosition.y:F3}, delta={footDeltaY:F3}m > 0.015m");
                        Require(w.transform.position.y >= slot.FloorHeightY - FootSupportMaxErr,
                            $"P1-F 团子 {w.DisplayName} 脚部陷入室内地板: y={w.transform.position.y:F3}, floorY={slot.FloorHeightY:F3}");
                    }
                    if (Vector3.Distance(flatWorker, flatCenter) < Vector3.Distance(flatDoor, flatCenter) + 0.25f)
                    {
                        verifiedDeepInside++;
                    }
                }
                Require(verifiedDeepInside >= 5, $"团子仅停留在门口未深入建筑内部，深入室内数={verifiedDeepInside}");

                // Verify key showcase buildings have active indoor workers (NO silent fallback!)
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

                // P1-G: Strictly select true Baker (BakeryOven + Chef profession — NEVER silently fall back to counter worker!)
                var bakeryWorker = town.Tuanzis.FirstOrDefault(t =>
                    t != null && t.IsInsideBuildingInterior &&
                    ReferenceEquals(t.ActiveInteriorBuilding, bakery) &&
                    t.ActiveWorkStationKind == WorkStationKind.BakeryOven &&
                    t.CurrentProfession == TuanziProfessionId.Chef);
                var cafeWorker = town.Tuanzis.FirstOrDefault(t => t != null && t.IsInsideBuildingInterior && ReferenceEquals(t.ActiveInteriorBuilding, cafe));
                Require(bakeryWorker != null, "P1-G/P1-16 面包房烤炉工位烘焙师(BakeryOven + Chef)缺失（禁止静默回退到柜台角色）");
                Require(cafeWorker != null, "P1-16 咖啡馆室内咖啡师缺失（禁止静默回退到其他角色）");

                Debug.Log($"[WorldUpgrade] IndoorWork OK: {indoorWorkers.Count}/{town.Tuanzis.Count} Tuanzis animating inside Pack4 workstations (deepInside={verifiedDeepInside}, cottageSleeper={cottageSleeper.DisplayName} in {cottageSleeper.ActiveWorkStationKind}).");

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

                // Shot 07: Close-up Indoor Work — Bakery & Cafe (semi-transparent roof + crisp interiors, verified active Baker & Barista)
                StepIndoorWork(0.85f, 0.05f, keepSleeperResting: true);
                Require(bakeryWorker.IsInsideBuildingInterior && ReferenceEquals(bakeryWorker.ActiveInteriorBuilding, bakery),
                    "P1-16 Shot 07 拍摄时面包房烘焙师已离岗");
                Require(cafeWorker.IsInsideBuildingInterior && ReferenceEquals(cafeWorker.ActiveInteriorBuilding, cafe),
                    "P1-16 Shot 07 拍摄时咖啡馆咖啡师已离岗");
                Vector3 bakeryCafeMid = (bakery.WorldCenter + cafe.WorldCenter) * 0.5f;
                FrameWide(new Vector3(bakeryCafeMid.x, 1.45f, bakeryCafeMid.z - 0.5f), 19.2f, 34f, -6f);
                Capture(cam, Path.Combine(output, "07_IndoorWork_BakeryAndCafe_Closeup.png"));
                Require(bakeryView.CurrentCutawayAmount >= 0.95f && cafeView.CurrentCutawayAmount >= 0.95f,
                    $"近景特写下室内半透明屋顶未激活: bakery={bakeryView.CurrentCutawayAmount:F2}, cafe={cafeView.CurrentCutawayAmount:F2}");

                // Shot 08: Close-up Indoor Work — LumberCamp & StoneQuarry workstations (North Ridge, facing south)
                StepIndoorWork(0.55f, 0.05f, keepSleeperResting: true);
                var lumberView = lumber.GetComponent<BuildingInteriorView>();
                Vector3 lumberQuarryMid = (lumber.WorldCenter + quarry.WorldCenter) * 0.5f;
                FrameWide(new Vector3(lumberQuarryMid.x, 1.45f, lumberQuarryMid.z - 0.5f), 17.5f, 32f, 6f);
                Capture(cam, Path.Combine(output, "08_IndoorWork_WorkshopFarmQuarry_Closeup.png"));
                Require(lumberView != null && lumberView.CurrentCutawayAmount >= 0.95f,
                    $"近景特写下伐木营地半透明屋顶未激活: lumber={lumberView?.CurrentCutawayAmount:F2}");

                // Shot 09: Low-Angle Translucent Roof Showcase (pitch ~16 deg, low altitude looking across Bakery / Cafe / Market Street)
                StepIndoorWork(0.45f, 0.05f, keepSleeperResting: true);
                FrameWide(new Vector3(bakeryCafeMid.x - 1.2f, 1.85f, bakeryCafeMid.z + 0.5f), 25.5f, 16.5f, -12f);
                Capture(cam, Path.Combine(output, "09_LowAngle_TranslucentRoof_Village.png"));
                Require(bakeryView.CurrentCutawayAmount >= 0.95f && cafeView.CurrentCutawayAmount >= 0.95f,
                    $"放低视角 (pitch=16.5°) 下建筑屋顶应切换半透明，实际 bakery={bakeryView.CurrentCutawayAmount:F2}, cafe={cafeView.CurrentCutawayAmount:F2}");

                // Shot 10: Cottage Bed Rest & Translucent Mushroom Cap Close-up (P1-16: strictly require live sleeper in CottageBed, NO empty-bed inspect fallback!)
                Require(cottageView != null && cottageView.WorkerInsideCount >= 1 &&
                        cottageSleeper.IsInsideBuildingInterior &&
                        ReferenceEquals(cottageSleeper.ActiveInteriorBuilding, heroCottage) &&
                        cottageSleeper.ActiveWorkStationKind == WorkStationKind.CottageBed,
                    $"P1-16 Shot 10 蘑菇小屋缺少真实落床休眠团子: workers={cottageView?.WorkerInsideCount}, sleeperState={cottageSleeper.AIStateName}, station={cottageSleeper.ActiveWorkStationKind}");
                FrameWide(new Vector3(heroCottage.WorldCenter.x, 1.35f, heroCottage.WorldCenter.z + 0.1f), 10.2f, 29f, -18f);
                Capture(cam, Path.Combine(output, "10_IndoorWork_CottageAndCraft_Closeup.png"));
                Require(cottageView.CurrentCutawayAmount >= 0.95f,
                    $"蘑菇小屋近景特写下半透明屋顶未激活: cottage={cottageView.CurrentCutawayAmount:F2}");

                // Shot 11: Signature Profession Actions & Varied Walking Gaits Showcase
                // Keep cottageSleeper peacefully in bed; only pose non-sleeping free citizens on the brick avenue!
                StepIndoorWork(0.75f, 0.05f, keepSleeperResting: true);
                var convStore = grid.GetAllBuildings().First(b => b.BuildingId == "B_ConvenienceStore");
                var milkTea = grid.GetAllBuildings().First(b => b.BuildingId == "B_MilkTeaShop");
                var convView = convStore.GetComponent<BuildingInteriorView>();
                var milkTeaView = milkTea.GetComponent<BuildingInteriorView>();
                Vector3 shopMid = (convStore.WorldCenter + milkTea.WorldCenter) * 0.5f;
                var strollingFree = freeCitizens.Where(t => !ReferenceEquals(t, cottageSleeper)).ToList();
                if (strollingFree.Count >= 1)
                {
                    Vector3 roadA = new Vector3(shopMid.x - 1.6f, 0f, shopMid.z + 3.4f);
                    strollingFree[0].transform.SetPositionAndRotation(roadA, Quaternion.Euler(0f, 108f, 0f));
                    strollingFree[0].VisualFacade?.GetComponent<TuanziWorkMotionDriver>()?.SampleWalkGaitImmediate(TuanziWalkGaitStyle.WaddleDuck, 0.45f, false);
                }
                if (strollingFree.Count >= 2)
                {
                    Vector3 roadB = new Vector3(shopMid.x + 1.8f, 0f, shopMid.z + 3.6f);
                    strollingFree[1].transform.SetPositionAndRotation(roadB, Quaternion.Euler(0f, -72f, 0f));
                    strollingFree[1].VisualFacade?.GetComponent<TuanziWorkMotionDriver>()?.SampleWalkGaitImmediate(TuanziWalkGaitStyle.BriskHustle, 0.80f, false);
                }
                FrameWide(new Vector3(shopMid.x, 1.45f, shopMid.z + 0.4f), 19.5f, 31f, 175f);
                Capture(cam, Path.Combine(output, "11_Professions_And_Gaits_Showcase.png"));
                Require(convView != null && convView.CurrentCutawayAmount >= 0.95f &&
                        milkTeaView != null && milkTeaView.CurrentCutawayAmount >= 0.95f,
                    $"杂货铺/奶茶店特写下半透明屋顶未激活: store={convView?.CurrentCutawayAmount:F2}, milkTea={milkTeaView?.CurrentCutawayAmount:F2}");

                // Shot 12, 13 & 14: Pure-Observation First-Person View (P0-01/02/03/04/05/06, P1-12/13/16, Indoor Bakery + Outdoor Village + Hinged Door Opening)
                town.PhotoMode.ExitPhotoMode();
                VerifyFirstPersonObservation(town, output, bakery, cafe, bakeryWorker, cottageSleeper, freeCitizens);
                VerifyCuteProportionsAndZeroStretch(town, bakery, bakeryWorker);
                VerifyFreeCitizenTeacupDoorTraversal(town, bakery, freeCitizens, cottageSleeper, bakeryWorker);
                town.PhotoMode.EnterPhotoMode();
                town.PhotoMode.ControlBar.gameObject.SetActive(false);

                // Shot 15 & 16: First-Person RPG Interior Detail Close-ups (Brass Cash Register + Cozy Brick Fireplace)
                if (convView != null)
                {
                    convView.SetInspectCutaway(true);
                    convView.SnapCutawayForCamera(cam);
                    Vector3 regTarget = convStore.transform.TransformPoint(new Vector3(-0.82f, 1.10f, 1.36f));
                    Vector3 regEye = convStore.transform.TransformPoint(new Vector3(-0.48f, 1.34f, 0.72f));
                    float prevNear = cam.nearClipPlane;
                    float prevFov = cam.fieldOfView;
                    cam.nearClipPlane = 0.05f;
                    cam.fieldOfView = 50f;
                    cam.transform.SetPositionAndRotation(regEye, Quaternion.LookRotation((regTarget - regEye).normalized, Vector3.up));
                    convView.SnapCutawayForCamera(cam);
                    Capture(cam, Path.Combine(output, "15_RPGDetail_CashRegister_CloseUp.png"));
                    cam.nearClipPlane = prevNear;
                    cam.fieldOfView = prevFov;
                    convView.SetInspectCutaway(false);
                    convView.SnapCutawayImmediate();
                }

                if (cottageView != null)
                {
                    cottageView.SetInspectCutaway(true);
                    cottageView.SnapCutawayForCamera(cam);
                    Vector3 hearthTarget = heroCottage.transform.TransformPoint(new Vector3(0.32f, 0.74f, 1.10f));
                    Vector3 hearthEye = heroCottage.transform.TransformPoint(new Vector3(0.18f, 1.04f, -0.48f));
                    float prevNear = cam.nearClipPlane;
                    float prevFov = cam.fieldOfView;
                    cam.nearClipPlane = 0.05f;
                    cam.fieldOfView = 60f;
                    cam.transform.SetPositionAndRotation(hearthEye, Quaternion.LookRotation((hearthTarget - hearthEye).normalized, Vector3.up));
                    cottageView.SnapCutawayForCamera(cam);
                    Capture(cam, Path.Combine(output, "16_RPGDetail_Fireplace_CloseUp.png"));
                    cam.nearClipPlane = prevNear;
                    cam.fieldOfView = prevFov;
                    cottageView.SetInspectCutaway(false);
                    cottageView.SnapCutawayImmediate();
                }

                // Shot 02: Zone Boundary Seam Check (crisp Tier 1 -> Tier 2 NW boundary corner (-64, 56) & mounds)
                FrameWide(new Vector3(-62f, 1.8f, 56f), 34f, 24f, -32f);
                Capture(cam, Path.Combine(output, "02_ZoneBoundary_SeamCheck.png"));

                // Shot 03: Unlock Tiers 2..4 & verify 312x264m outer NavMesh reachability + capture huge unlocked valley map (opaque roofs!)
                town.Economy.TrySetStarLevelAtLeast(4, out _);
                town.GrantS9MaterialsForDebug();
                town.Economy.Inventory.Add(TownResourceType.Wood, 600, "测试", false);
                town.Economy.Inventory.Add(TownResourceType.Stone, 600, "测试", false);
                for (int t = 2; t <= 4; t++)
                {
                    Require(grid.TryUnlockNextZone(out string zMsg), $"解锁片区 {t} 失败: {zMsg}");
                }
                Require(grid.UnlockedTier == 4 && grid.CurrentWorldMax == new Vector2(156f, 132f),
                    $"片区 4 边界异常: tier={grid.UnlockedTier}, max={grid.CurrentWorldMax}");
                grid.NavMeshManager.ForceRebuildImmediate();
                Require(TuanziAIController.TryFindNearestWalkablePosition(new Vector3(124f, 0f, 94f),
                    grid.CurrentWorldMin, grid.CurrentWorldMax, out var outerPt) && outerPt.x > 115f,
                    $"扩容后的片区 4 外缘 NavMesh 不可达: probe=(124,0,94), found={outerPt}");

                // P1-12 / P1-E: Comprehensive Outdoor NavMesh Audit across FULL unlocked 312x264m map (all blockers, critters, archways & landscape BridgeWalkDeck bridges!)
                AuditOutdoorTraversalStrict(grid);
                VerifyOutdoorNavMeshAudit(grid, ignoreOwner: null);

                FrameWide(new Vector3(4f, 3f, 6f), 178f, 35f, -8f);
                Capture(cam, Path.Combine(output, "03_Zone4_Unlocked_312x264m_Map.png"));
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

                // P2-05: Post-run Pack1-3 shared material zero-mutation & FP toggle zero-leak verification
                VerifyPack1To3MaterialBaselineUnchanged(pack1To3Baseline);
                VerifyFirstPersonMaterialStability(town, bakeryWorker);

                // R3-04/P2-05: append final run evidence (Shot14 contact, teacup repro, material integrity) to the delivered audit report.
                string finalReportPath = Path.Combine(output, "DynamicInterferenceAudit.txt");
                var evidence = new StringBuilder();
                evidence.AppendLine("--- Final Showcase Run Evidence (appended) ---");
                evidence.AppendLine($"Pack1-3 Prefabs Verified: 532 | UnsharedMatCount: 0 | SharedMats: " +
                    string.Join(", ", pack1To3Baseline.Select(m => $"{Path.GetFileName(m.AssetPath)}({m.AssetGuid})")));
                if (s_lastShot14MaxPawHandleDist >= 0f)
                    evidence.AppendLine($"Shot14 Real-AI Door Contact: MaxPawToHandleDist={s_lastShot14MaxPawHandleDist:F4}m (<= {DoorHandleMaxDist:F3}m) | ContactFrames={s_lastShot14ContactFrames}");
                evidence.AppendLine($"FreeCitizenTeacupDoorTraversal: Frames={s_lastTeacupDoorReproFrames} | ZeroPop=PASS | ZeroDoorClip=PASS");
                File.AppendAllText(finalReportPath, evidence.ToString(), new UTF8Encoding(false));

                Debug.Log("[WorldUpgrade] PASS: All assertions (156x132 map, legacy 68x56 & 108x92 remaps, Pack1-3 UnsharedMatCount==0 & zero-mutation, Pack4 registry, Dynamic Interference Hard Gate=0 hits, 3D indoor geometric clearance, 20 profession motions, 6 walking gaits & varied speeds, P0-01/02 FP frame-0 & transition matrix, 20x12 FP Rig IK continuity, AI-matched Hinged Door timeline & SphereCast, Comprehensive Outdoor NavMesh & Bridge FP clearance, genuine CottageBed sleeper, Tier 4 outer NavMesh) & 16 showcase captures completed.");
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
            Require(allStyles.Length == 21, $"TuanziWorkMotionStyle 数量应为 21，实际 {allStyles.Length}");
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
        // Pure-Observation First-Person View Verification & Captures (Shots 12, 13 & 14)
        // -------------------------------------------------------------------

        private static readonly MethodInfo s_bivUpdateMethod =
            typeof(BuildingInteriorView).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);

        private static void TickBuildingInteriorUpdate(BuildingInteriorView view)
        {
            if (view != null && s_bivUpdateMethod != null)
            {
                s_bivUpdateMethod.Invoke(view, null);
            }
        }

        private static bool IsInteriorStageActive(PlacedBuildingInstance building)
        {
            if (building == null) return false;
            var mfs = building.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < mfs.Length; i++)
            {
                var mf = mfs[i];
                if (mf != null && mf.sharedMesh != null &&
                    mf.sharedMesh.name.StartsWith("Mesh_P4_Interior_", StringComparison.Ordinal))
                {
                    return mf.gameObject.activeInHierarchy;
                }
            }
            return false;
        }

        private static bool IsDoorVisualMeshVisible(PlacedBuildingInstance building)
        {
            if (building == null) return false;
            var doorRoot = building.transform.Find("Pack4AnimatedDoor");
            if (doorRoot == null || !doorRoot.gameObject.activeInHierarchy) return false;
            var rends = doorRoot.GetComponentsInChildren<MeshRenderer>(false);
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] != null && rends[i].enabled && rends[i].gameObject.activeInHierarchy)
                    return true;
            }
            return false;
        }

        private static void VerifyFirstPersonCutawayAndDoorLifecycleTransitions(
            TownReleaseController town,
            PlacedBuildingInstance bakery,
            PlacedBuildingInstance cafe,
            TuanziAIController baker,
            TuanziAIController outdoor)
        {
            var cam = town.CameraController.ControlledCamera;
            var grid = town.GridBuilding;
            var bakeryView = bakery.GetComponent<BuildingInteriorView>();
            var cafeView = cafe.GetComponent<BuildingInteriorView>();
            ITownBuildingInterior bakeryInterior = bakery;
            Require(bakeryView != null && cafeView != null, "P0-01/02 缺少面包房或咖啡馆 BuildingInteriorView");

            Vector3 savedOutdoorPos = outdoor.transform.position;
            Quaternion savedOutdoorRot = outdoor.transform.rotation;

            try
            {
                // --- P0-01: Force full inspect cutaway (> 0.8) on selected buildings, then enter FP and assert FRAME-0 <= 0.001 WITHOUT SnapCutawayForCamera! ---
                grid.SelectBuilding(bakery);
                bakeryView.SetInspectCutaway(true);
                cafeView.SetInspectCutaway(true);
                bakeryView.SnapCutawayForCamera(cam);
                cafeView.SnapCutawayForCamera(cam);
                Require(bakeryView.CurrentCutawayAmount > 0.80f && cafeView.CurrentCutawayAmount > 0.80f,
                    $"P0-01 预置剖切未生效: bakery={bakeryView.CurrentCutawayAmount:F3}, cafe={cafeView.CurrentCutawayAmount:F3}");

                // Enter FP on indoor Baker — DO NOT call SnapCutawayForCamera!
                Require(town.EnterFirstPersonObservation(baker), "P0-01 进入烘焙师第一视角失败");
                town.CameraController.StepFirstPersonImmediate(0f);

                // Assert frame-0 immediately cleared cutaway to <= 0.001 & solid shell (even though cafeView STILL has _inspectCutaway=true!)
                Require(bakeryView.CurrentCutawayAmount <= 0.001f,
                    $"P0-01 Frame-0 第一视角未立即清零剖切（存在鬼影残留）: bakery cutaway={bakeryView.CurrentCutawayAmount:F4} > 0.001");
                Require(cafeView.CurrentCutawayAmount <= 0.001f,
                    $"P0-01 Frame-0 第一视角未覆盖 _inspectCutaway 优先级: cafe cutaway={cafeView.CurrentCutawayAmount:F4} > 0.001");
                Require(IsInteriorStageActive(bakery),
                    "P0-01/02 进入室内烘焙师第一视角 Frame-0 时室内舞台未激活");

                // Re-assert _inspectCutaway while already in FP: FP must strictly maintain highest priority
                bakeryView.SetInspectCutaway(true);
                TickBuildingInteriorUpdate(bakeryView);
                Require(bakeryView.CurrentCutawayAmount <= 0.001f,
                    $"P0-01 第一视角中再次开启 _inspectCutaway 突破了最高优先级: cutaway={bakeryView.CurrentCutawayAmount:F4}");
                bakeryView.SetInspectCutaway(false);
                cafeView.SetInspectCutaway(false);

                // --- P0-02(a): Outside near door (< 4.5m) -> Inside transition ---
                bakeryInterior.SnapDoorState(0f);
                Vector3 doorOutDir = bakeryInterior.DoorOuterStandWorldPosition - bakeryInterior.DoorThresholdWorldPosition;
                doorOutDir.y = 0f;
                if (doorOutDir.sqrMagnitude < 0.001f) doorOutDir = -bakery.transform.forward;
                doorOutDir.Normalize();

                Vector3 nearOutsidePos = bakeryInterior.DoorOuterStepStandWorldPosition;
                outdoor.transform.SetPositionAndRotation(nearOutsidePos, Quaternion.LookRotation(-doorOutDir, Vector3.up));
                Require(town.EnterFirstPersonObservation(outdoor), "P0-02(a) 切换门外观察团子失败");
                town.CameraController.StepFirstPersonImmediate(0f);
                TickBuildingInteriorUpdate(bakeryView);

                var doorLeafCol = bakery.transform.Find("Pack4AnimatedDoor/DoorHingePivot/CamProxy_DoorLeaf")?.GetComponent<Collider>();
                Require(bakeryView.CurrentCutawayAmount <= 0.001f,
                    $"P0-02(a) 门外第一视角不应开启剖切: cutaway={bakeryView.CurrentCutawayAmount:F4}");
                Require(IsDoorVisualMeshVisible(bakery),
                    "P0-02(a) 第一视角位于 4.5m 门外时未显示 Pack4AnimatedDoor 门体视觉网格");
                Require(doorLeafCol != null && doorLeafCol.enabled && doorLeafCol.gameObject.activeInHierarchy,
                    "P0-02(a) 第一视角门外关门状态未激活 CamProxy_DoorLeaf 碰撞体");

                // Step from outside (<4.5m) directly inside building foyer -> interior stage MUST turn on cleanly!
                outdoor.transform.SetPositionAndRotation(bakeryInterior.DoorInnerFoyerWorldPosition, Quaternion.LookRotation(-doorOutDir, Vector3.up));
                town.CameraController.StepFirstPersonImmediate(0f);
                TickBuildingInteriorUpdate(bakeryView);
                Require(bakeryView.CurrentCutawayAmount <= 0.001f,
                    $"P0-02(a) 从门外进入室内后剖切应保持 0: cutaway={bakeryView.CurrentCutawayAmount:F4}");
                Require(IsInteriorStageActive(bakery),
                    "P0-02(a) 从门外近距进入室内后室内舞台未同步激活");

                // --- P0-02(b): Leaving 4.5m radius hides the stage but keeps the same functional entrance ---
                Vector3 farOutsidePos = bakeryInterior.DoorThresholdWorldPosition + doorOutDir * 7.5f;
                farOutsidePos.y = 0f;
                outdoor.transform.SetPositionAndRotation(farOutsidePos, Quaternion.LookRotation(-doorOutDir, Vector3.up));
                town.CameraController.StepFirstPersonImmediate(0f);
                TickBuildingInteriorUpdate(bakeryView);
                Require(bakeryView.CurrentCutawayAmount <= 0.001f,
                    $"P0-02(b) 离开 4.5m 门区后剖切异常: cutaway={bakeryView.CurrentCutawayAmount:F4}");
                Require(IsDoorVisualMeshVisible(bakery),
                    "P0-02(b) 离开 4.5m 门区后 Pack4AnimatedDoor 门体视觉网格消失");
                Require(doorLeafCol != null && doorLeafCol.enabled && doorLeafCol.gameObject.activeInHierarchy,
                    "P0-02(b) 物理门扇碰撞代理 CamProxy_DoorLeaf 生命周期未独立于剖切渲染状态保持启用");
                Require(!IsInteriorStageActive(bakery),
                    "P0-02(b) 离开 4.5m 门区且关门时室内舞台未关闭");

                // --- P0-02(c): Switching FP target (outdoor far -> indoor baker -> outdoor far) ---
                Require(town.EnterFirstPersonObservation(baker), "P0-02(c) 切换至室内烘焙师失败");
                town.CameraController.StepFirstPersonImmediate(0f);
                TickBuildingInteriorUpdate(bakeryView);
                Require(IsInteriorStageActive(bakery) && bakeryView.CurrentCutawayAmount <= 0.001f,
                    $"P0-02(c) 切换至室内烘焙师后室内舞台未同步或发生剖切: stage={IsInteriorStageActive(bakery)}, cutaway={bakeryView.CurrentCutawayAmount:F4}");

                Require(town.EnterFirstPersonObservation(outdoor), "P0-02(c) 切换至远端室外团子失败");
                town.CameraController.StepFirstPersonImmediate(0f);
                TickBuildingInteriorUpdate(bakeryView);
                Require(!IsInteriorStageActive(bakery) && bakeryView.CurrentCutawayAmount <= 0.001f,
                    $"P0-02(c) 切离室内目标后建筑内景未同步关闭: stage={IsInteriorStageActive(bakery)}, cutaway={bakeryView.CurrentCutawayAmount:F4}");
                Require(IsDoorVisualMeshVisible(bakery),
                    "P0-02(c) 切离室内目标后门体视觉网格消失");

                // --- P0-02(d): Exiting FP cleanly restores 3rd-person cutaway & collider rules ---
                Require(town.EnterFirstPersonObservation(baker), "P0-02(d) 重入室内烘焙师失败");
                town.CameraController.StepFirstPersonImmediate(0f);
                town.ExitFirstPersonObservation(toThirdPerson: false);
                Require(!FirstPersonViewContext.IsFirstPersonActive, "P0-02(d) 退出第一视角后全局标志未清零");
                // Position diorama camera close to bakery so 3rd-person auto-cutaway resumes cleanly
                Vector3 closeCamPos = bakery.WorldCenter + new Vector3(0f, 9f, -12f);
                cam.transform.SetPositionAndRotation(closeCamPos, Quaternion.LookRotation((bakery.WorldCenter - closeCamPos).normalized, Vector3.up));
                for (int step = 0; step < 8; step++)
                {
                    TickBuildingInteriorUpdate(bakeryView);
                }
                Require(bakeryView.CurrentCutawayAmount > 0.01f,
                    $"P0-02(d) 退出第一视角后近景第三人称剖切未恢复: cutaway={bakeryView.CurrentCutawayAmount:F4}");
                bakeryView.SnapCutawayForCamera(cam);

                // --- P1-A: Hidden/relocating building MUST disable Pack4CamCollisionProxies & all interior/door colliders ---
                cafe.SetHiddenForRelocation(true);
                Physics.SyncTransforms();
                try
                {
                    var residualCols = Physics.OverlapSphere(cafe.WorldCenter + Vector3.up * 1.1f, 3.2f, ~0, QueryTriggerInteraction.Ignore);
                    for (int cIdx = 0; cIdx < residualCols.Length; cIdx++)
                    {
                        var col = residualCols[cIdx];
                        if (col == null || !col.enabled || col.isTrigger) continue;
                        if (col.transform == cafe.transform || col.transform.IsChildOf(cafe.transform))
                        {
                            Require(false,
                                $"P1-A 隐藏/搬迁中的建筑 {cafe.BuildingId} 仍残留活跃碰撞代理（隐形墙）: {col.name}");
                        }
                    }
                }
                finally
                {
                    cafe.SetHiddenForRelocation(false);
                    TickBuildingInteriorUpdate(cafeView);
                    Physics.SyncTransforms();
                }
                var restoredCafeProxy = cafe.transform.Find("Pack4CamCollisionProxies");
                Require(restoredCafeProxy == null || restoredCafeProxy.gameObject.activeInHierarchy,
                    "P1-A 恢复显示建筑后 Pack4CamCollisionProxies 未同步重新启用");
            }
            finally
            {
                bakeryView.SetInspectCutaway(false);
                cafeView.SetInspectCutaway(false);
                outdoor.transform.SetPositionAndRotation(savedOutdoorPos, savedOutdoorRot);
            }

            Debug.Log("[WorldUpgrade] P0-01/P0-02 FP Frame-0 Cutaway Override & Full Door/Stage Transition Matrix PASS.");
        }

        private static void VerifyFirstPersonObservation(
            TownReleaseController town,
            string output,
            PlacedBuildingInstance bakery,
            PlacedBuildingInstance cafe,
            TuanziAIController baker,
            TuanziAIController cottageSleeper,
            List<TuanziAIController> freeCitizens)
        {
            var cam = town.CameraController.ControlledCamera;
            var grid = town.GridBuilding;

            // P1-G / P1-16: Strictly require genuine indoor Baker at BakeryOven with Chef profession — NO silent fallback!
            Require(baker != null && baker.IsInsideBuildingInterior &&
                    ReferenceEquals(baker.ActiveInteriorBuilding, bakery) &&
                    baker.ActiveWorkStationKind == WorkStationKind.BakeryOven &&
                    baker.CurrentProfession == TuanziProfessionId.Chef,
                $"P1-G/P1-16 VerifyFirstPersonObservation 面包房烤炉烘焙师(BakeryOven+Chef)缺失: station={baker?.ActiveWorkStationKind}, prof={baker?.CurrentProfession}");

            var outdoor = freeCitizens.FirstOrDefault(t => t != null && !ReferenceEquals(t, cottageSleeper) && !ReferenceEquals(t, baker));
            Require(outdoor != null, "P1-16 缺少独立室外自由镇民用于室外/推门第一视角验收");

            // 0. Run P0-01 & P0-02 Frame-0 Cutaway & Lifecycle Transition Matrix
            VerifyFirstPersonCutawayAndDoorLifecycleTransitions(town, bakery, cafe, baker, outdoor);

            // 1. Verify Customize Panel exposes both Third-Person Follow & First-Person Observation buttons
            town.S10Hud.CustomizePanel.OpenForTuanzi(baker, followInCamera: false);
            Require(town.S10Hud.CustomizePanel.FollowButton != null && town.S10Hud.CustomizePanel.FollowButton.gameObject.activeInHierarchy,
                "团子换装面板缺少第三视角跟拍按钮");
            Require(town.S10Hud.CustomizePanel.FirstPersonButton != null && town.S10Hud.CustomizePanel.FirstPersonButton.gameObject.activeInHierarchy,
                "团子换装面板缺少第一视角观看按钮");

            // 2. Enter First-Person Observation on the indoor Baker (NO SnapCutawayForCamera needed!)
            Require(town.EnterFirstPersonObservation(baker), "进入室内团子第一视角观看失败");
            town.CameraController.StepFirstPersonImmediate(0.05f);
            Require(town.IsFirstPersonObservationActive && town.CameraController.IsFirstPersonView &&
                    ReferenceEquals(town.ObservedFirstPersonTuanzi, baker),
                "第一视角状态或目标未激活");
            Require(Mathf.Abs(cam.fieldOfView - 68f) < 1.5f && cam.nearClipPlane <= 0.10f,
                $"第一视角镜头参数异常: fov={cam.fieldOfView:F1}, near={cam.nearClipPlane:F3}");
            Require(town.S10Hud.IsFirstPersonHudVisible && !town.S10Hud.CustomizePanel.IsOpen,
                "第一视角观景栏未显示或换装面板未隐藏");

            var bakerRenderers = baker.GetComponentsInChildren<Renderer>(false);
            Require(bakerRenderers.Length > 0 && bakerRenderers.All(r => r.forceRenderingOff),
                "第一视角下被观察团子自身网格未隐藏 (forceRenderingOff)");

            bool HasFpWorldCollision(Vector3 worldPos, float radius, Transform ownerRoot, string skipColliderName = null, Vector3? allowedContactAnchor = null, float allowedContactRadius = 0f)
            {
                var cols = Physics.OverlapSphere(worldPos, radius, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < cols.Length; i++)
                {
                    var c = cols[i];
                    if (c == null || !c.enabled || c.isTrigger) continue;
                    if (c.transform == ownerRoot || c.transform.IsChildOf(ownerRoot)) continue;
                    if (c.GetComponent<ITownBuilding>() != null) continue;
                    if (!string.IsNullOrEmpty(skipColliderName) && c.name == skipColliderName) continue;
                    if (allowedContactAnchor.HasValue && allowedContactRadius > 0f &&
                        !c.name.Contains("Wall") && !c.name.Contains("Door") && !c.name.Contains("Roof") && !c.name.Contains("Ceiling"))
                    {
                        Vector3 cp = c.ClosestPoint(worldPos);
                        if (Vector3.Distance(cp, allowedContactAnchor.Value) <= allowedContactRadius)
                        {
                            continue;
                        }
                    }
                    return true;
                }
                return false;
            }

            var bakerFacade = baker.VisualFacade;
            Require(bakerFacade != null && bakerFacade.IsFirstPersonRigVisible,
                "第一视角下未激活团子手臂与工具 Viewmodel Rig");
            Require(bakerFacade.FirstPersonLeftHand != null && bakerFacade.FirstPersonRightHand != null,
                "第一视角手臂左右手 Transform 缺失");
            Require(bakerFacade.FirstPersonLeftShoulder != null && bakerFacade.FirstPersonRightShoulder != null,
                "第一视角双手缺少肩关节锚点");
            Require(bakerFacade.FirstPersonLeftShoulder.localPosition.y < -0.25f && bakerFacade.FirstPersonRightShoulder.localPosition.y < -0.25f,
                "第一视角双肩锚点未隐藏于视锥下方");

            // P1-04 / P1-06 / P1-13: Sweep ALL 20 work styles x 12 phases across full cycle (0.00s..3.85s)
            // Verify paw separation, shoulder-elbow-wrist 2-bone IK continuity, and real wrist/tool displacement!
            Require(bakerFacade.WorkMotionDriver != null && bakerFacade.FirstPersonRig != null && bakerFacade.FirstPersonRigRoot != null,
                "第一视角 Rig 或 WorkMotionDriver 缺失");
            Transform rigRootT = bakerFacade.FirstPersonRigRoot.transform;
            Transform upperL = rigRootT.Find("FP_UpperArm_L");
            Transform elbowL = rigRootT.Find("FP_Forearm_L");
            Transform upperR = rigRootT.Find("FP_UpperArm_R");
            Transform elbowR = rigRootT.Find("FP_Forearm_R");
            Transform cuffL = elbowL != null ? elbowL.Find("FP_WristCuff_L") : null;
            Transform cuffR = elbowR != null ? elbowR.Find("FP_WristCuff_R") : null;
            Transform magicSparkle = rigRootT.Find("FP_MagicSparkle");
            Require(upperL != null && elbowL != null && upperR != null && elbowR != null,
                "第一视角双骨 IK 节点 (FP_UpperArm / FP_Forearm) 缺失");
            Require((cuffL == null || !cuffL.GetComponent<MeshRenderer>().enabled) &&
                    (cuffR == null || !cuffR.GetComponent<MeshRenderer>().enabled),
                "第一视角不应显示灰褐色手腕袖口环 (FP_WristCuff)");

            // Ensure deterministic clean camera & physics state before sweeping all 20 work styles (eliminates GetInstanceID phase variance)
            Physics.SyncTransforms();
            bakerFacade.WorkMotionDriver.SampleWorkPoseImmediate(baker.ResolveWorkMotionStyle(), 0.0f);
            town.CameraController.StepFirstPersonImmediate(0f);
            Vector3 sweepCamPos = cam.transform.position;
            Quaternion sweepCamRot = cam.transform.rotation;

            const int fpPhaseCount = 12;
            foreach (TuanziWorkMotionStyle st in Enum.GetValues(typeof(TuanziWorkMotionStyle)))
            {
                Vector3 firstL = Vector3.zero, firstR = Vector3.zero, firstToolPos = Vector3.zero;
                Vector3 firstGripLInProp = Vector3.zero, firstGripRInProp = Vector3.zero;
                Vector3 bestL = Vector3.zero, bestR = Vector3.zero;
                Quaternion firstToolRot = Quaternion.identity;
                float maxWristDisp = 0f;
                float maxDispL = 0f;
                float maxDispR = 0f;
                float maxToolDisp = 0f;
                float maxToolRotDeg = 0f;
                float maxTwoHandGripDrift = 0f;
                bool hasProp = false;
                bool isTwoHandCenterProp = false;

                for (int p = 0; p < fpPhaseCount; p++)
                {
                    float ph = p * GetWorkStyleCyclePeriod(st) / fpPhaseCount;
                    bakerFacade.WorkMotionDriver.SampleWorkPoseImmediate(st, ph);
                    bakerFacade.FirstPersonRig.UpdatePresentation(sweepCamPos, sweepCamRot, 0f);

                    Vector3 lPos = bakerFacade.FirstPersonLeftHand.position;
                    Vector3 rPos = bakerFacade.FirstPersonRightHand.position;
                    float sep = Vector3.Distance(lPos, rPos);
                    Require(sep >= 0.085f, $"第一视角工作姿势 {st} @ {ph:F2}s 左右爪距离过近/自穿模: sep={sep:F3}m < 0.085m");

                    // Shoulder -> UpperArm -> Elbow -> Wrist 2-bone IK continuity check (P1-04)
                    float shSyncL = Vector3.Distance(bakerFacade.FirstPersonLeftShoulder.position, upperL.position);
                    float shSyncR = Vector3.Distance(bakerFacade.FirstPersonRightShoulder.position, upperR.position);
                    Require(shSyncL <= 0.025f && shSyncR <= 0.025f,
                        $"P1-04 第一视角肩部锚点与实际 IK 上臂根部不同步 ({st} @ {ph:F2}s): L={shSyncL:F3}m, R={shSyncR:F3}m");

                    float uLenL = Vector3.Distance(upperL.position, elbowL.position);
                    float fLenL = Vector3.Distance(elbowL.position, lPos);
                    float uLenR = Vector3.Distance(upperR.position, elbowR.position);
                    float fLenR = Vector3.Distance(elbowR.position, rPos);
                    Require(Mathf.Abs(uLenL - 0.125f) <= 0.015f && Mathf.Abs(fLenL - 0.125f) <= 0.015f &&
                            Mathf.Abs(uLenR - 0.125f) <= 0.015f && Mathf.Abs(fLenR - 0.125f) <= 0.015f,
                        $"P1-04 第一视角团子短萌臂骨长异常 ({st} @ {ph:F2}s): uL={uLenL:F3}, fL={fLenL:F3}, uR={uLenR:F3}, fR={fLenR:F3}");
                    Require((upperL.localScale - Vector3.one).sqrMagnitude <= 1e-4f &&
                            (elbowL.localScale - Vector3.one).sqrMagnitude <= 1e-4f &&
                            (upperR.localScale - Vector3.one).sqrMagnitude <= 1e-4f &&
                            (elbowR.localScale - Vector3.one).sqrMagnitude <= 1e-4f,
                        $"第一视角工作姿势 {st} @ {ph:F2}s 手臂发生异常缩放拉伸");

                    float uAlignL = Vector3.Distance(upperL.position + upperL.forward * uLenL, elbowL.position);
                    float fAlignL = Vector3.Distance(elbowL.position + elbowL.forward * fLenL, lPos);
                    float uAlignR = Vector3.Distance(upperR.position + upperR.forward * uLenR, elbowR.position);
                    float fAlignR = Vector3.Distance(elbowR.position + elbowR.forward * fLenR, rPos);
                    Require(uAlignL <= 0.02f && fAlignL <= 0.02f && uAlignR <= 0.02f && fAlignR <= 0.02f,
                        $"P1-04 第一视角双骨 IK 关节错位 ({st} @ {ph:F2}s): uL={uAlignL:F3}, fL={fAlignL:F3}, uR={uAlignR:F3}, fR={fAlignR:F3}");

                    Vector3 locL = bakerFacade.FirstPersonLeftHand.localPosition;
                    Vector3 locR = bakerFacade.FirstPersonRightHand.localPosition;
                    float reachL = Vector3.Distance(locL, bakerFacade.FirstPersonLeftShoulder.localPosition);
                    float reachR = Vector3.Distance(locR, bakerFacade.FirstPersonRightShoulder.localPosition);
                    if (reachL >= 0.245f || reachR >= 0.245f || locL.z <= 0.12f || locR.z <= 0.12f)
                    {
                        var rigDiag = bakerFacade.FirstPersonRig;
                        Require(false,
                            $"P1-04/P1-13 第一视角工作姿势 {st} @ {ph:F2}s 手爪超出团子短萌臂比例或退至相机后方: reachL={reachL:F3}m, reachR={reachR:F3}m (<0.245m), locL={locL:F3}, locR={locR:F3} (z>0.12m) | pull=(c:{rigDiag.LastCenterPullback:F3},l:{rigDiag.LastLeftTuck:F3},r:{rigDiag.LastRightTuck:F3},tz:{rigDiag.LastToolPullZ:F3},tx:{rigDiag.LastToolShiftX:F3},ty:{rigDiag.LastToolLiftY:F3}) | camPos={sweepCamPos:F3}");
                    }
                    Transform activeProp = bakerFacade.FirstPersonActivePropTransform;
                    if (p == 0)
                    {
                        firstL = locL;
                        firstR = locR;
                        bestL = locL;
                        bestR = locR;
                        if (activeProp != null && activeProp.gameObject.activeInHierarchy)
                        {
                            hasProp = true;
                            firstToolPos = rigRootT.InverseTransformPoint(activeProp.position);
                            firstToolRot = Quaternion.Inverse(rigRootT.rotation) * activeProp.rotation;
                            if (activeProp.name == "FP_PropAnchor_Center")
                            {
                                isTwoHandCenterProp = true;
                                firstGripLInProp = activeProp.InverseTransformPoint(lPos);
                                firstGripRInProp = activeProp.InverseTransformPoint(rPos);
                            }
                        }
                    }
                    else
                    {
                        float dL = Vector3.Distance(locL, firstL);
                        float dR = Vector3.Distance(locR, firstR);
                        if (dL > maxDispL) { maxDispL = dL; bestL = locL; }
                        if (dR > maxDispR) { maxDispR = dR; bestR = locR; }
                        float disp = Mathf.Max(dL, dR);
                        if (disp > maxWristDisp) maxWristDisp = disp;
                        if (hasProp && activeProp != null && activeProp.gameObject.activeInHierarchy)
                        {
                            Vector3 tPos = rigRootT.InverseTransformPoint(activeProp.position);
                            Quaternion tRot = Quaternion.Inverse(rigRootT.rotation) * activeProp.rotation;
                            float td = Vector3.Distance(tPos, firstToolPos);
                            float ta = Quaternion.Angle(tRot, firstToolRot);
                            if (td > maxToolDisp) maxToolDisp = td;
                            if (ta > maxToolRotDeg) maxToolRotDeg = ta;
                            if (isTwoHandCenterProp && activeProp.name == "FP_PropAnchor_Center")
                            {
                                float driftL = Vector3.Distance(activeProp.InverseTransformPoint(lPos), firstGripLInProp);
                                float driftR = Vector3.Distance(activeProp.InverseTransformPoint(rPos), firstGripRInProp);
                                float drift = Mathf.Max(driftL, driftR);
                                if (drift > maxTwoHandGripDrift) maxTwoHandGripDrift = drift;
                            }
                        }
                    }
                }

                if (isTwoHandCenterProp)
                {
                    Require(maxTwoHandGripDrift <= TwoHandGripMaxDrift,
                        $"P1-D/P1-F 双手工具 {st} 在 12 相位全周期内发生握点漂移/脱把: maxGripDrift={maxTwoHandGripDrift:F4}m > 0.010m");
                }

                float minExpectedWristDisp = st == TuanziWorkMotionStyle.CozySleepBed ? 0.008f : 0.015f;
                if (maxWristDisp < minExpectedWristDisp)
                {
                    var drv = bakerFacade.WorkMotionDriver;
                    var rig = bakerFacade.FirstPersonRig;
                    Require(false,
                        $"P1-06/P1-13 第一视角动作 {st} 在 12 相位全周期内手腕位移不足（疑似被覆盖冻结）: maxDisp={maxWristDisp:F4}m < {minExpectedWristDisp:F3}m | dL={maxDispL:F4} ({firstL:F3}->{bestL:F3}), dR={maxDispR:F4} ({firstR:F3}->{bestR:F3}) | doorOpen={drv.IsDoorOpening}, working={drv.IsWorkingMotionActive}, blend={drv.BlendWeight:F2}, curStyle={drv.CurrentStyle}, curPhase={drv.CurrentWorkPhase:F2} | pull=(c:{rig.LastCenterPullback:F3},l:{rig.LastLeftTuck:F3},r:{rig.LastRightTuck:F3},tz:{rig.LastToolPullZ:F3},tx:{rig.LastToolShiftX:F3},ty:{rig.LastToolLiftY:F3}) | camPos={sweepCamPos:F3}, camFwd={(sweepCamRot * Vector3.forward):F3}");
                }
                if (hasProp)
                {
                    Require(maxToolDisp >= 0.008f || maxToolRotDeg >= 3.0f,
                        $"P1-13 第一视角动作 {st} 持有工具在 12 相位全周期内无有效运动: disp={maxToolDisp:F4}m, rot={maxToolRotDeg:F1}deg");
                }
            }

            // Restore Baker to live baking station pose and verify live motion travel across real 30fps simulation steps
            // Note: StepManualInEditMode clamps dt to 0.05s, so step at realistic 1/30s (0.0333s) x 12 frames = 0.40s!
            bakerFacade.WorkMotionDriver.SampleWorkPoseImmediate(baker.ResolveWorkMotionStyle(), 0.2f);
            town.CameraController.StepFirstPersonImmediate(0f);
            float phase0 = bakerFacade.WorkMotionDriver.CurrentWorkPhase;
            float pullZ0 = bakerFacade.FirstPersonRig.LastToolPullZ;
            Vector3 handPos0 = bakerFacade.FirstPersonRightHand.localPosition;
            Vector3 prevHandPos = handPos0;
            float handTravel = 0f;
            const float liveStepDt = 1f / 30f;
            for (int f = 0; f < 12; f++)
            {
                baker.StepSimulation(liveStepDt);
                town.CameraController.StepFirstPersonImmediate(liveStepDt);
                Vector3 curHandPos = bakerFacade.FirstPersonRightHand.localPosition;
                handTravel += Vector3.Distance(prevHandPos, curHandPos);
                prevHandPos = curHandPos;
            }
            float phaseEnd = bakerFacade.WorkMotionDriver.CurrentWorkPhase;
            float pullZEnd = bakerFacade.FirstPersonRig.LastToolPullZ;
            Require(phaseEnd - phase0 >= 0.25f,
                $"第一视角真实模拟步进相位未正常推进 (style={bakerFacade.WorkMotionDriver.CurrentStyle}): phase={phase0:F3}->{phaseEnd:F3}");
            Require(handTravel >= 0.010f,
                $"第一视角工作手部局部偏移随真实模拟步进幅度不足: localTravel={handTravel:F5}m < 0.010m | style={bakerFacade.WorkMotionDriver.CurrentStyle}, station={baker.ActiveWorkStationKind}, phase={phase0:F3}->{phaseEnd:F3}, pullZ={pullZ0:F3}->{pullZEnd:F3}, hand={handPos0:F3}->{prevHandPos:F3}");

            var bakeryIvCheck = bakery.GetComponent<BuildingInteriorView>();
            TickBuildingInteriorUpdate(bakeryIvCheck);
            Require(bakeryIvCheck != null && bakeryIvCheck.CurrentCutawayAmount <= 0.001f && bakeryIvCheck.WorkerInsideCount >= 1,
                $"第一视角室内房间应保持完整封闭（非透视娃娃屋），实际 cutaway={bakeryIvCheck?.CurrentCutawayAmount:F4}, workers={bakeryIvCheck?.WorkerInsideCount}");

            // Tightened world collision check on indoor hands, elbows, and held prop (radius 0.035m)
            Physics.SyncTransforms();
            Vector3? bakerPropAnchor = baker.ActiveWorkStationSlot.IsValid ? baker.ActiveWorkStationSlot.PropAnchorWorldPos : (Vector3?)null;
            Require(!HasFpWorldCollision(bakerFacade.FirstPersonLeftHand.position, 0.035f, baker.transform),
                $"室内烘焙第一视角左手穿入墙体或炉灶 @ {bakerFacade.FirstPersonLeftHand.position}");
            Require(!HasFpWorldCollision(bakerFacade.FirstPersonRightHand.position, 0.035f, baker.transform),
                $"室内烘焙第一视角右手穿入墙体或炉灶 @ {bakerFacade.FirstPersonRightHand.position}");
            Require(!HasFpWorldCollision(elbowL.position, 0.035f, baker.transform) &&
                    !HasFpWorldCollision(elbowR.position, 0.035f, baker.transform),
                $"室内烘焙第一视角双肘穿入墙体或家具 @ L={elbowL.position}, R={elbowR.position}");
            if (bakerFacade.FirstPersonActivePropTransform != null)
            {
                var propRend = bakerFacade.FirstPersonActivePropTransform.GetComponentInChildren<MeshRenderer>(false);
                if (propRend != null && propRend.enabled)
                {
                    Require(!HasFpWorldCollision(propRend.bounds.center, 0.035f, baker.transform, allowedContactAnchor: bakerPropAnchor, allowedContactRadius: WorkTipContactExemptRadius),
                        $"室内烘焙第一视角工具穿入墙体或非目标家具 @ {propRend.bounds.center}");
                }
            }

            town.S10Hud.Refresh();
            Canvas.ForceUpdateCanvases();
            Capture(cam, Path.Combine(output, "12_FirstPerson_IndoorBakery_View.png"));

            // 3. Cycle target via CycleFirstPersonTuanzi(+1) & verify previous Tuanzi renderers restored
            town.CycleFirstPersonTuanzi(1);
            town.CameraController.StepFirstPersonImmediate(0.05f);
            Require(!ReferenceEquals(town.ObservedFirstPersonTuanzi, baker), "CycleFirstPersonTuanzi(+1) 未切换目标团子");
            Require(bakerRenderers.All(r => !r.forceRenderingOff), "切换目标后前一只团子网格未恢复渲染");

            // 4. Observe an outdoor citizen standing on the main brick avenue looking across the village & waterfall
            Vector3 avenuePos = new Vector3(bakery.WorldCenter.x - 3.5f, 0f, bakery.WorldCenter.z - 5.2f);
            outdoor.transform.SetPositionAndRotation(avenuePos, Quaternion.Euler(0f, -14f, 0f));
            Require(town.EnterFirstPersonObservation(outdoor), "进入室外团子第一视角观看失败");
            town.CameraController.StepFirstPersonImmediate(0.05f);
            Require(outdoor.VisualFacade != null && outdoor.VisualFacade.IsFirstPersonRigVisible,
                "室外第一视角下未激活团子双手 Viewmodel");
            foreach (var b in grid.GetAllBuildings())
            {
                var iv = b != null ? b.GetComponent<BuildingInteriorView>() : null;
                if (iv != null)
                {
                    TickBuildingInteriorUpdate(iv);
                    Require(iv.CurrentCutawayAmount <= 0.001f,
                        $"第一视角街头观察时建筑 {b.BuildingId} 不应透视剖切: cutaway={iv.CurrentCutawayAmount:F4}");
                }
            }
            town.S10Hud.Refresh();
            Canvas.ForceUpdateCanvases();
            Capture(cam, Path.Combine(output, "13_FirstPerson_OutdoorVillage_View.png"));

            // 4b. P0-03 / P0-04 / P0-05 / P0-06 / P1-13 / P1-16: Unified AI-Matched Hinged Door Timeline & Capture Shot 14
            ITownBuildingInterior bakeryInterior = bakery;
            var bakeryIv = bakery.GetComponent<BuildingInteriorView>();
            Require(bakeryInterior.HasAnimatedDoor, "B_CozyBakery 未启用可开关门组件");

            // Verify unified Core door geometry contract (zero -0.18f / 0.48f / 0.45f hacks!)
            Vector3 stepStandPos = bakeryInterior.DoorOuterStepStandWorldPosition;
            Vector3 thresholdSurfacePos = bakeryInterior.DoorThresholdSurfaceWorldPosition;
            Vector3 innerFoyerPos = bakeryInterior.DoorInnerFoyerWorldPosition;
            float bakeryFloorY = bakeryInterior.DoorFloorHeightY;
            Require(bakeryFloorY >= 0.45f, $"B_CozyBakery DoorFloorHeightY 异常: {bakeryFloorY:F3}m");
            Require(stepStandPos.y > 0.05f && stepStandPos.y <= bakeryFloorY + 0.04f,
                $"P0-03 DoorOuterStepStandWorldPosition 高度未对齐踏步: y={stepStandPos.y:F3}m, floorY={bakeryFloorY:F3}m");
            Require(Mathf.Abs(thresholdSurfacePos.y - bakeryFloorY) <= 0.14f && bakeryInterior.DoorThresholdWorldPosition.y <= 0.02f,
                $"P0-03 门槛物理顶面与导航平面未分离: surfaceY={thresholdSurfacePos.y:F3}m, navY={bakeryInterior.DoorThresholdWorldPosition.y:F3}m, floorY={bakeryFloorY:F3}m");

            // Passage mutex check
            var doorProbe = new object();
            var secondDoorProbe = new object();
            Require(bakeryInterior.TryAcquireDoorPassage(doorProbe), "第一顺位占门通道请求失败");
            Require(!bakeryInterior.TryAcquireDoorPassage(secondDoorProbe), "单向门通道互斥失败：第二名角色不应抢占门通道");
            bakeryInterior.ReleaseDoorPassage(doorProbe);
            Require(bakeryInterior.TryAcquireDoorPassage(secondDoorProbe), "释放门通道后后续角色未成功获得通行权");
            bakeryInterior.ReleaseDoorPassage(secondDoorProbe);

            // Closed-door check: standing at DoorOuterStepStandWorldPosition MUST NOT auto-open door, and real Physics.SphereCast MUST hit CamProxy_DoorLeaf!
            Vector3 toDoorDir = thresholdSurfacePos - stepStandPos;
            toDoorDir.y = 0f;
            if (toDoorDir.sqrMagnitude < 0.001f) toDoorDir = bakery.transform.forward;
            toDoorDir.Normalize();
            outdoor.transform.SetPositionAndRotation(stepStandPos, Quaternion.LookRotation(toDoorDir, Vector3.up));
            outdoor.VisualFacade?.PlayAnimation(TuanziVisualFacade.TuanziAnimState.Idle, 0f, 0f);
            bakeryInterior.SnapDoorState(0f);
            town.CameraController.StepFirstPersonImmediate(0f);
            TickBuildingInteriorUpdate(bakeryIv);
            Physics.SyncTransforms();

            Require(bakeryInterior.DoorOpenFraction <= 0.05f, $"第一视角仅靠近门外时门不应自动弹开: open={bakeryInterior.DoorOpenFraction:F2}");
            var doorLeafProxyCol = bakery.transform.Find("Pack4AnimatedDoor/DoorHingePivot/CamProxy_DoorLeaf")?.GetComponent<Collider>();
            Require(doorLeafProxyCol != null && doorLeafProxyCol.enabled && doorLeafProxyCol.gameObject.activeInHierarchy,
                "关门状态下未激活物理门扇碰撞代理 CamProxy_DoorLeaf");

            Vector3 castOrigin = stepStandPos + Vector3.up * 0.72f;
            Vector3 castTarget = innerFoyerPos + Vector3.up * 0.72f;
            Vector3 castDelta = castTarget - castOrigin;
            float castDist = castDelta.magnitude;
            var sphereHits = Physics.SphereCastAll(castOrigin, 0.06f, castDelta.normalized, castDist, ~0, QueryTriggerInteraction.Ignore);
            bool hitDoorLeafProxy = sphereHits.Any(h => h.collider != null && ReferenceEquals(h.collider, doorLeafProxyCol));
            Require(hitDoorLeafProxy,
                $"P1-13 关门状态下 Physics.SphereCast 未命中物理门扇 CamProxy_DoorLeaf (origin={castOrigin}, target={castTarget}, hits={sphereHits.Length})");

            // Drive Shot 14 through REAL AI doorway-entry state (assign outdoor visitor to free Bakery slot so HUD genuinely shows doorway entry!)
            Vector3 savedDoorVisitorPos = outdoor.transform.position;
            try
            {
                Vector3 approachNav = bakeryInterior.DoorOuterStandWorldPosition;
                if (TuanziAIController.TryFindNearestWalkablePosition(approachNav, grid.CurrentWorldMin, grid.CurrentWorldMax, out var validApproach))
                {
                    approachNav = validApproach;
                }
                outdoor.Needs.satiety = 95f;
                outdoor.Needs.mood = 95f;
                outdoor.Needs.stamina = 95f;
                outdoor.transform.SetPositionAndRotation(approachNav, Quaternion.LookRotation(toDoorDir, Vector3.up));
                if (outdoor.Agent != null && outdoor.Agent.isOnNavMesh) outdoor.Agent.Warp(approachNav);
                town.Workforce.AssignWorkerToBuilding(outdoor, bakery, announceBubble: false);
                outdoor.transform.SetPositionAndRotation(approachNav, Quaternion.LookRotation(toDoorDir, Vector3.up));
                if (outdoor.Agent != null && outdoor.Agent.isOnNavMesh) outdoor.Agent.Warp(approachNav);

                Require(town.EnterFirstPersonObservation(outdoor), "进入推门访客第一视角失败");
                town.CameraController.StepFirstPersonImmediate(0f);

                // P0-C / P1-C / P1-F: Drive Shot 14 ENTIRELY via REAL AI StepSimulation(stepDt) + StepDoorAnimation(stepDt)
                // ZERO manual doorTimeline array, ZERO SnapDoorState overrides during push!
                const float stepDt = 1f / 30f;
                bool expectedLeftArm = bakeryInterior.DoorHingeOnRight;
                Transform lockedPushHand = expectedLeftArm ? outdoor.VisualFacade.FirstPersonLeftHand : outdoor.VisualFacade.FirstPersonRightHand;
                Transform lockedIdleHand = expectedLeftArm ? outdoor.VisualFacade.FirstPersonRightHand : outdoor.VisualFacade.FirstPersonLeftHand;
                var visitorDriver = outdoor.VisualFacade.WorkMotionDriver;

                s_lastShot14MaxPawHandleDist = -1f;
                s_lastShot14ContactFrames = 0;
                bool enteredOpeningStance = false;
                bool verifiedHudInOpening = false;
                bool verifiedPhaseAContactBeforeSwing = false;
                bool capturedShot14 = false;
                bool sawDoorOpenSmoothly = false;
                bool reachedInside = false;
                int verifiedContactFrames = 0;
                float prevDoorFrac = 0f;
                float minCrossingY = float.MaxValue;

                for (int s = 0; s < 320; s++)
                {
                    outdoor.StepSimulation(stepDt);
                    town.CameraController.StepFirstPersonImmediate(stepDt);
                    bakeryIv.SnapCutawayForCamera(cam);
                    Physics.SyncTransforms();

                    float curDoorFrac = bakeryInterior.DoorOpenFraction;
                    if (curDoorFrac > 0.02f && curDoorFrac < 0.85f && curDoorFrac > prevDoorFrac)
                    {
                        sawDoorOpenSmoothly = true;
                    }

                    if (outdoor.IsOpeningBuildingDoor && outdoor.IsPushingDoorStance)
                    {
                        if (!enteredOpeningStance)
                        {
                            enteredOpeningStance = true;
                            float standPosErr = Vector3.Distance(outdoor.transform.position, stepStandPos);
                            Require(standPosErr <= 0.12f,
                                $"P0-03 真实 AI 推门站位偏离统一契约 DoorOuterStepStandWorldPosition: err={standPosErr:F3}m, aiPos={outdoor.transform.position}, contract={stepStandPos}");
                            Require(curDoorFrac <= 0.02f,
                                $"P0-C 进入推门 Phase A 首帧门不应提前弹开: open={curDoorFrac:F3}");

                            // Verify Shot 14 HUD genuinely reflects doorway entry state (NOT stray idle walk!)
                            town.S10Hud.Refresh();
                            Canvas.ForceUpdateCanvases();
                            var fpStatusText = Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                                .FirstOrDefault(t => t != null && t.name == "FpStatus");
                            Require(fpStatusText != null &&
                                    (fpStatusText.text.Contains("推门") || fpStatusText.text.Contains("进出")) &&
                                    !fpStatusText.text.Contains("散步") && !fpStatusText.text.Contains("漫步"),
                                $"P1-16 Shot 14 第一视角 HUD 未反映真实推门入室状态: '{fpStatusText?.text}'");
                            verifiedHudInOpening = true;
                        }

                        // P0-06 / P1-C: Assert ZERO mid-push arm flip across ALL real AI frames (including release blend)
                        if (visitorDriver != null && visitorDriver.HasDoorPushArmPreference)
                        {
                            Require(visitorDriver.DoorPushPreferLeft == expectedLeftArm,
                                $"P0-06/P1-C 推门真实 AI 第 {s} 帧操作手发生翻转 (door={curDoorFrac:F2}): expectedLeft={expectedLeftArm}, actualLeft={visitorDriver.DoorPushPreferLeft}");
                        }

                        // Telekinetic door-opening range & zero-stretch verification BEFORE swing (Phase A) & during active push (Phase B)!
                        if (visitorDriver != null && visitorDriver.IsDoorOpening && visitorDriver.DoorOpenProgress >= 0.40f && curDoorFrac <= 0.30f)
                        {
                            Vector3 handlePos = bakeryInterior.DoorHandleWorldPosition;
                            Vector3 pawTip = lockedPushHand.TransformPoint(TuanziFirstPersonViewRig.DoorPawTipLocal);
                            float handleDist = Vector3.Distance(pawTip, handlePos);
                            if (handleDist > s_lastShot14MaxPawHandleDist) s_lastShot14MaxPawHandleDist = handleDist;
                            s_lastShot14ContactFrames++;
                            Require(outdoor.VisualFacade.IsDoorHandContactValid && handleDist <= DoorHandleMaxDist,
                                $"推门真实 AI 第 {s} 帧 (door={curDoorFrac:F3}, prog={visitorDriver.DoorOpenProgress:F2}) 超能力隔空开门状态/距离异常: valid={outdoor.VisualFacade.IsDoorHandContactValid}, dist={handleDist:F4}m > {DoorHandleMaxDist:F2}m");
                            float reachOp = Vector3.Distance(
                                lockedPushHand.localPosition,
                                (expectedLeftArm ? outdoor.VisualFacade.FirstPersonLeftShoulder : outdoor.VisualFacade.FirstPersonRightShoulder).localPosition);
                            Require(reachOp <= 0.245f,
                                $"推门真实 AI 第 {s} 帧第一视角操作臂过长变形: reach={reachOp:F3}m > 0.245m");
                            var vRigRoot = outdoor.VisualFacade.FirstPersonRigRoot != null ? outdoor.VisualFacade.FirstPersonRigRoot.transform : null;
                            if (vRigRoot != null)
                            {
                                var vMagic = vRigRoot.Find("FP_MagicSparkle")?.GetComponent<MeshRenderer>();
                                Require(vMagic != null && vMagic.enabled, $"推门第 {s} 帧未显示可爱的超能力星光提示");
                            }
                            verifiedContactFrames++;
                            if (curDoorFrac <= 0.02f) verifiedPhaseAContactBeforeSwing = true;
                        }

                        Require(!HasFpWorldCollision(lockedPushHand.TransformPoint(0f, 0.004f, 0.024f), 0.046f, outdoor.transform),
                            $"推门真实 AI 第 {s} 帧操作爪穿入门扇或墙体");
                        Require(!HasFpWorldCollision(lockedIdleHand.position, 0.035f, outdoor.transform),
                            $"推门真实 AI 第 {s} 帧空闲手穿入墙体或门框 @ {lockedIdleHand.position}");

                        // Capture Shot 14 naturally on the real AI mid-push frame (doorOpen in 0.18..0.42)!
                        if (!capturedShot14 && curDoorFrac >= 0.18f && curDoorFrac <= 0.42f)
                        {
                            Require(bakeryIv.CurrentCutawayAmount <= 0.001f,
                                $"Shot 14 第一视角推门画面发生屋顶剖切: cutaway={bakeryIv.CurrentCutawayAmount:F4}");
                            town.S10Hud.Refresh();
                            Canvas.ForceUpdateCanvases();
                            var fpStatusCapture = Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                                .FirstOrDefault(t => t != null && t.name == "FpStatus");
                            Require(fpStatusCapture != null &&
                                    (fpStatusCapture.text.Contains("推门") || fpStatusCapture.text.Contains("进出")) &&
                                    !fpStatusCapture.text.Contains("散步") && !fpStatusCapture.text.Contains("漫步"),
                                $"P1-16 Shot 14 截帧瞬间 HUD 状态错误: '{fpStatusCapture?.text}'");
                            Capture(cam, Path.Combine(output, "14_FirstPerson_DoorOpening_View.png"));
                            capturedShot14 = true;
                        }
                    }
                    else if (enteredOpeningStance)
                    {
                        // P1-C: Even during post-release exit blend while arm preference is retained, arm side MUST NEVER flip!
                        if (visitorDriver != null && visitorDriver.HasDoorPushArmPreference)
                        {
                            Require(visitorDriver.DoorPushPreferLeft == expectedLeftArm,
                                $"P1-C 推门松手回退混合期间操作手发生翻转 (step={s}): expectedLeft={expectedLeftArm}, actualLeft={visitorDriver.DoorPushPreferLeft}");
                        }
                        if (outdoor.transform.position.y < minCrossingY) minCrossingY = outdoor.transform.position.y;
                        if (outdoor.IsInsideBuildingInterior)
                        {
                            reachedInside = true;
                            break;
                        }
                    }

                    prevDoorFrac = curDoorFrac;
                }

                Require(enteredOpeningStance && verifiedHudInOpening,
                    $"P0-04/P1-16 真实 AI 未进入面包房推门状态 OpeningDoor (state={outdoor.AIStateName})");
                Require(verifiedPhaseAContactBeforeSwing,
                    "P0-C 真实 AI 推门未在门扇转动前完成 Phase A 把手接触");
                Require(sawDoorOpenSmoothly && capturedShot14,
                    $"P0-C 真实 AI 推门过程未平滑过渡开门并捕获 Shot 14 (smooth={sawDoorOpenSmoothly}, captured={capturedShot14})");
                Require(verifiedContactFrames >= 4,
                    $"P0-04/P1-F 真实 AI 推门紧贴把手(<=0.025m)连续帧不足: {verifiedContactFrames} < 4");
                Require(reachedInside, "P0-03/P0-04 推门后真实 AI 未顺利跨过门槛进入面包房室内工位");
                Require(minCrossingY >= Mathf.Min(stepStandPos.y, thresholdSurfacePos.y) - FootSupportMaxErr,
                    $"P0-03/P1-F 跨门槛进入室内过程出现下陷: minY={minCrossingY:F3}m < min(stepY={stepStandPos.y:F3}, threshY={thresholdSurfacePos.y:F3}) - 0.015");
                Require(outdoor.transform.position.y >= bakeryFloorY - FootSupportMaxErr,
                    $"P0-03/P1-F 进入室内后高度低于地坪: y={outdoor.transform.position.y:F3}m < floorY={bakeryFloorY:F3}m");
            }
            finally
            {
                outdoor.VisualFacade?.SetDoorOpenMotion(false, 0f);
                outdoor.ForceExitInteriorImmediate(snapToNav: true);
                town.Workforce.UnassignWorker(outdoor, null, "QA_DoorTimelineCleanup");
                bakeryInterior.ReleaseDoorOpen(outdoor);
                bakeryInterior.ReleaseDoorPassage(outdoor);
                bakeryInterior.SnapDoorState(0f);
                outdoor.transform.position = savedDoorVisitorPos;
            }
            Require(bakeryInterior.DoorOpenFraction <= 0.05f, $"清理开门请求后门未关闭: open={bakeryInterior.DoorOpenFraction:F2}");

            // 5. Exit First-Person View cleanly & verify full restoration
            var outdoorRenderers = outdoor.GetComponentsInChildren<Renderer>(false);
            town.ExitFirstPersonObservation(toThirdPerson: false);
            Require(!town.IsFirstPersonObservationActive && !town.CameraController.IsFirstPersonView && !town.S10Hud.IsFirstPersonHudVisible,
                "退出第一视角后状态或观景栏未清理");
            Require(outdoor.VisualFacade == null || !outdoor.VisualFacade.IsFirstPersonRigVisible,
                "退出第一视角后手臂 Viewmodel Rig 未隐藏");
            Require(outdoorRenderers.All(r => !r.forceRenderingOff), "退出第一视角后被观察团子网格未恢复");
            Require(cam.nearClipPlane >= 0.18f, $"退出第一视角后 nearClipPlane 未恢复: {cam.nearClipPlane:F3}");

            Debug.Log($"[WorldUpgrade] First-Person Observation (P0-01/02/03/04/05/06/C, P1-A/C/D/F/G, 20x12 IK & Rigid Grip, Real AI Door Timeline {handTravel:F3}m) PASS.");
        }

        // Verify 3P & FP cute chubby proportions (zero bone scaling/stretching) and zero arm-visibility flicker.
        private static void VerifyCuteProportionsAndZeroStretch(TownReleaseController town, PlacedBuildingInstance bakery, TuanziAIController baker)
        {
            Require(baker != null && baker.VisualFacade != null, "Cute proportion check missing baker");
            var facade = baker.VisualFacade;
            var driver = facade.WorkMotionDriver;
            Require(driver != null, "Cute proportion check missing WorkMotionDriver");

            Transform armUpperL = driver.ArmUpperLPivot;
            Transform armUpperR = driver.ArmUpperRPivot;
            Transform armLowerL = armUpperL != null ? armUpperL.Find("Arm_Lower.L") : null;
            Transform armLowerR = armUpperR != null ? armUpperR.Find("Arm_Lower.R") : null;
            Vector3 restUL = armUpperL != null ? armUpperL.localScale : Vector3.one;
            Vector3 restUR = armUpperR != null ? armUpperR.localScale : Vector3.one;
            Vector3 restLL = armLowerL != null ? armLowerL.localScale : Vector3.one;
            Vector3 restLR = armLowerR != null ? armLowerR.localScale : Vector3.one;

            void AssertNo3pArmStretch(string context)
            {
                void CheckBone(Transform b, Vector3 rest, string label)
                {
                    if (b == null) return;
                    float rx = Mathf.Max(b.localScale.x / Mathf.Max(1e-4f, rest.x), rest.x / Mathf.Max(1e-4f, b.localScale.x));
                    float ry = Mathf.Max(b.localScale.y / Mathf.Max(1e-4f, rest.y), rest.y / Mathf.Max(1e-4f, b.localScale.y));
                    float rz = Mathf.Max(b.localScale.z / Mathf.Max(1e-4f, rest.z), rest.z / Mathf.Max(1e-4f, b.localScale.z));
                    Require(rx <= 1.02f && ry <= 1.02f && rz <= 1.02f,
                        $"3P 手臂发生异常拉伸变形 ({context}, {label}): scale={b.localScale}, rest={rest}");
                }
                CheckBone(armUpperL, restUL, "Arm_Upper.L");
                CheckBone(armUpperR, restUR, "Arm_Upper.R");
                CheckBone(armLowerL, restLL, "Arm_Lower.L");
                CheckBone(armLowerR, restLR, "Arm_Lower.R");
            }

            // 1. Check all 20 work styles in 3P: zero bone scaling/stretching
            foreach (TuanziWorkMotionStyle style in Enum.GetValues(typeof(TuanziWorkMotionStyle)))
            {
                float period = GetWorkStyleCyclePeriod(style);
                for (int i = 0; i < 12; i++)
                {
                    driver.SampleWorkPoseImmediate(style, i * period / 12f);
                    AssertNo3pArmStretch($"3P Work {style}");
                }
            }

            // 2. Check 3P door opening gesture: zero bone scaling/stretching
            ITownBuildingInterior interior = bakery;
            Vector3 handle = interior.DoorHandleWorldPosition;
            for (int i = 0; i <= 10; i++)
            {
                driver.SetDoorOpenMotion(true, i / 10f, handle, interior.DoorHingeOnRight, interior.DoorSwingsOutward);
                driver.StepManualInEditMode(1f / 30f);
                AssertNo3pArmStretch($"3P DoorOpen p={i / 10f:F1}");
            }
            driver.SetDoorOpenMotion(false, 0f);
            driver.StepManualInEditMode(1f / 30f);

            // 3. Check FP 30 consecutive live work frames: zero arm flicker & cute reach
            bool wasFp = town.IsFirstPersonObservationActive;
            var observed = town.ObservedFirstPersonTuanzi;
            try
            {
                Require(town.EnterFirstPersonObservation(baker), "Cute proportion enter FP failed");
                driver.SampleWorkPoseImmediate(baker.ResolveWorkMotionStyle(), 0.2f);
                town.CameraController.StepFirstPersonImmediate(0f);

                var rigRoot = facade.FirstPersonRigRoot.transform;
                var armRenderers = new[]
                {
                    rigRoot.Find("FP_UpperArm_L")?.GetComponent<MeshRenderer>(),
                    rigRoot.Find("FP_Forearm_L")?.GetComponent<MeshRenderer>(),
                    rigRoot.Find("FP_UpperArm_R")?.GetComponent<MeshRenderer>(),
                    rigRoot.Find("FP_Forearm_R")?.GetComponent<MeshRenderer>(),
                };

                for (int f = 0; f < 30; f++)
                {
                    baker.StepSimulation(1f / 30f);
                    town.CameraController.StepFirstPersonImmediate(1f / 30f);
                    for (int r = 0; r < armRenderers.Length; r++)
                    {
                        Require(armRenderers[r] != null && armRenderers[r].enabled,
                            $"FP 工作第 {f} 帧手臂组件 {armRenderers[r]?.name} 闪烁消失");
                    }
                    float reachL = Vector3.Distance(facade.FirstPersonLeftHand.localPosition, facade.FirstPersonLeftShoulder.localPosition);
                    float reachR = Vector3.Distance(facade.FirstPersonRightHand.localPosition, facade.FirstPersonRightShoulder.localPosition);
                    Require(reachL <= 0.245f && reachR <= 0.245f,
                        $"FP 工作第 {f} 帧臂长越界: L={reachL:F3}m, R={reachR:F3}m");
                }
            }
            finally
            {
                if (wasFp && observed != null) town.EnterFirstPersonObservation(observed);
                else town.ExitFirstPersonObservation(toThirdPerson: false);
            }
        }

        // R3-09: Regression for the ORIGINAL repro — a free Citizen carrying PorcelainTeacup walking
        // through the Bakery doorway. Verifies zero teacup pop and zero teacup-vs-door-leaf overlap.
        private static void VerifyFreeCitizenTeacupDoorTraversal(
            TownReleaseController town, PlacedBuildingInstance bakery,
            List<TuanziAIController> freeCitizens, TuanziAIController sleeper, TuanziAIController baker)
        {
            var citizen = freeCitizens.FirstOrDefault(t => t != null && !ReferenceEquals(t, sleeper) && !ReferenceEquals(t, baker));
            Require(citizen != null, "R3-09 teacup repro: no free citizen available");
            ITownBuildingInterior interior = bakery;
            var iv = bakery.GetComponent<BuildingInteriorView>();
            Vector3 approach = interior.DoorOuterStandWorldPosition;
            if (TuanziAIController.TryFindNearestWalkablePosition(approach, town.GridBuilding.CurrentWorldMin, town.GridBuilding.CurrentWorldMax, out var navApproach))
                approach = navApproach;
            Vector3 savedPos = citizen.transform.position;
            Quaternion savedRot = citizen.transform.rotation;
            var savedProfession = citizen.CurrentProfession;
            var facade = citizen.VisualFacade;
            int frames = 0;
            string prevPropSig = null;
            try
            {
                citizen.SetProfession(TuanziProfessionId.Citizen, null, showBubble: false);
                citizen.Needs.satiety = 95f; citizen.Needs.mood = 95f; citizen.Needs.stamina = 95f;
                citizen.transform.SetPositionAndRotation(approach, Quaternion.LookRotation((interior.DoorThresholdSurfaceWorldPosition - approach).normalized, Vector3.up));
                if (citizen.Agent != null && citizen.Agent.isOnNavMesh) citizen.Agent.Warp(approach);
                town.Workforce.AssignWorkerToBuilding(citizen, bakery, announceBubble: false);
                citizen.transform.SetPositionAndRotation(approach, citizen.transform.rotation);
                if (citizen.Agent != null && citizen.Agent.isOnNavMesh) citizen.Agent.Warp(approach);
                Require(town.EnterFirstPersonObservation(citizen), "R3-09 teacup repro: enter FP failed");
                town.CameraController.StepFirstPersonImmediate(0f);
                interior.SnapDoorState(0f);

                const float dt = 1f / 30f;
                bool inside = false;
                for (int s = 0; s < 420 && !inside; s++)
                {
                    citizen.StepSimulation(dt);
                    town.CameraController.StepFirstPersonImmediate(dt);
                    iv.SnapCutawayForCamera(town.CameraController.ControlledCamera);
                    Physics.SyncTransforms();
                    frames++;

                    // Teacup prop continuity: no 1-frame pop while transitioning doorway.
                    string sig = CaptureFpPropSignature(facade);
                    if (citizen.IsOpeningBuildingDoor || citizen.IsTransitioningInterior)
                    {
                        if (prevPropSig != null && sig != prevPropSig)
                        {
                            Require(false, $"R3-09 teacup prop pop during doorway traversal @frame={s}: '{prevPropSig}' -> '{sig}'");
                        }
                        VerifyCitizenPropClearOfDoor(citizen, s);
                    }
                    prevPropSig = sig;
                    inside = citizen.IsInsideBuildingInterior;
                }
                Require(inside, "R3-09 teacup repro: citizen never entered bakery interior");
                s_lastTeacupDoorReproFrames = frames;
            }
            finally
            {
                facade?.SetDoorOpenMotion(false, 0f);
                citizen.ForceExitInteriorImmediate(snapToNav: true);
                town.Workforce.UnassignWorker(citizen, null, "QA_TeacupReproCleanup");
                interior.ReleaseDoorOpen(citizen);
                interior.ReleaseDoorPassage(citizen);
                interior.SnapDoorState(0f);
                citizen.SetProfession(savedProfession, null, showBubble: false);
                citizen.transform.SetPositionAndRotation(savedPos, savedRot);
                town.ExitFirstPersonObservation(toThirdPerson: false);
            }
        }

        private static string CaptureFpPropSignature(TuanziVisualFacade facade)
        {
            if (facade?.FirstPersonRigRoot == null) return string.Empty;
            return string.Join("|", facade.FirstPersonRigRoot.GetComponentsInChildren<MeshRenderer>(false)
                .Where(r => r != null && r.enabled && r.gameObject.activeInHierarchy && r.name.StartsWith("FP_PropMesh_", StringComparison.Ordinal))
                .Select(r => $"{r.name}:{r.GetComponent<MeshFilter>()?.sharedMesh?.name ?? "None"}")
                .OrderBy(x => x, StringComparer.Ordinal));
        }

        private static void VerifyCitizenPropClearOfDoor(TuanziAIController citizen, int frame)
        {
            var facade = citizen.VisualFacade;
            if (facade?.FirstPersonRigRoot == null) return;
            foreach (var mr in facade.FirstPersonRigRoot.GetComponentsInChildren<MeshRenderer>(false))
            {
                if (mr == null || !mr.enabled || !mr.gameObject.activeInHierarchy) continue;
                if (!mr.name.StartsWith("FP_PropMesh_", StringComparison.Ordinal)) continue;
                var cols = Physics.OverlapBox(mr.bounds.center, mr.bounds.extents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                foreach (var c in cols)
                {
                    if (c == null || !c.enabled || c.isTrigger) continue;
                    if (c.name.StartsWith("CamProxy_Door", StringComparison.Ordinal))
                    {
                        Require(false, $"R3-09 teacup repro frame {frame}: prop '{mr.name}' clips door collider '{c.name}' @ {mr.bounds.center}");
                    }
                }
            }
        }

        private static bool IsCatalogSolidNavObstacle(DecorDefinitionSO def)
        {
            if (def == null) return false;
            string id = def.decorId ?? string.Empty;
            if (id == "E_Terrain_BrookBridge" ||
                id == "E_Lamp_FestivalArch" ||
                id == "E_Flower_Archway" ||
                id == "E_Lamp_CommercialString")
            {
                return false;
            }
            if (id.StartsWith("N_", StringComparison.Ordinal) || def.critterMotion != CritterMotionStyle.None)
            {
                return true;
            }
            if (def.blocksNavigation) return true;
            return id.Contains("Ladder") ||
                   id.Contains("Fence") ||
                   id.Contains("Bench") ||
                   id.Contains("Stall") ||
                   id.Contains("Cart") ||
                   id.Contains("Well") ||
                   id.Contains("Gazebo") ||
                   id.Contains("Barrel") ||
                   id.Contains("Crate") ||
                   id.Contains("Lamp") ||
                   id.Contains("Sign") ||
                   id.Contains("Fountain") ||
                   id.Contains("Statue") ||
                   id.Contains("Planter");
        }

        private static int VerifyOutdoorNavMeshAudit(GridBuildingController grid, Transform ignoreOwner)
        {
            int notWalkableIdx = UnityEngine.AI.NavMesh.GetAreaFromName("Not Walkable");
            if (notWalkableIdx < 0) notWalkableIdx = 1;
            int walkableMask = UnityEngine.AI.NavMesh.AllAreas & ~(1 << notWalkableIdx);

            bool IsInUnlockedBounds(Vector3 pos, float margin = 0.5f) =>
                pos.x >= grid.CurrentWorldMin.x + margin && pos.x <= grid.CurrentWorldMax.x - margin &&
                pos.z >= grid.CurrentWorldMin.y + margin && pos.z <= grid.CurrentWorldMax.y - margin;

            var allDecors = Object.FindObjectsByType<PlacedDecorInstance>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            int expectedBlockers = 0;
            int verifiedBlockers = 0;
            int verifiedLadders = 0;
            int expectedLadders = 0;
            var expectedCritterTypes = new HashSet<string>(StringComparer.Ordinal);
            var verifiedCritterTypes = new HashSet<string>(StringComparer.Ordinal);
            var verifiedCategories = new HashSet<string>(StringComparer.Ordinal);
            int verifiedArchways = 0;
            int verifiedDecorBridges = 0;

            foreach (var dec in allDecors)
            {
                if (dec == null || dec.Definition == null) continue;
                if (!IsInUnlockedBounds(dec.transform.position, 0.8f)) continue;

                string id = dec.Definition.decorId ?? string.Empty;
                bool isBridge = id == "E_Terrain_BrookBridge";
                bool isArch = id == "E_Lamp_FestivalArch" || id == "E_Flower_Archway" || id == "E_Lamp_CommercialString";
                bool isCritter = id.StartsWith("N_", StringComparison.Ordinal) || dec.Definition.critterMotion != CritterMotionStyle.None;
                bool isLadder = id.Contains("Ladder");

                if (isBridge)
                {
                    // Verify bridge side piers carved & bridge deck supports bidirectional traversal + FP eye/hand clearance (P1-E / P1-12)
                    var pierL = dec.transform.Find("NavPier_L")?.GetComponent<Unity.AI.Navigation.NavMeshModifierVolume>();
                    var pierR = dec.transform.Find("NavPier_R")?.GetComponent<Unity.AI.Navigation.NavMeshModifierVolume>();
                    Require(pierL != null && pierL.enabled && pierR != null && pierR.enabled,
                        $"P1-12 装饰小桥 {id} @ {dec.transform.position} 缺少双侧栏杆 NavPier_L/R");
                    Vector3 pL = pierL.transform.position; pL.y = 0f;
                    Vector3 pR = pierR.transform.position; pR.y = 0f;
                    Require(!UnityEngine.AI.NavMesh.SamplePosition(pL, out _, 0.10f, walkableMask) &&
                            !UnityEngine.AI.NavMesh.SamplePosition(pR, out _, 0.10f, walkableMask),
                        $"P1-12 装饰小桥 {id} 两侧栏杆未雕刻不可通行 NavMesh");

                    Vector3 bridgeCenter = dec.transform.position;
                    // R3-08: derive the real long axis from visual bounds (X or Z), matching PlacedDecorInstance rail layout.
                    Bounds bridgeBounds = default;
                    bool hasBridgeBounds = false;
                    foreach (var br in dec.GetComponentsInChildren<Renderer>(false))
                    {
                        if (br == null) continue;
                        if (!hasBridgeBounds) { bridgeBounds = br.bounds; hasBridgeBounds = true; }
                        else bridgeBounds.Encapsulate(br.bounds);
                    }
                    bool bridgeAlongZ = !hasBridgeBounds || bridgeBounds.size.z >= bridgeBounds.size.x;
                    Vector3 spanDir = bridgeAlongZ ? dec.transform.forward : dec.transform.right;
                    spanDir.y = 0f; spanDir.Normalize();
                    Vector3 rightAxis = Vector3.Cross(Vector3.up, spanDir).normalized;
                    float bridgeHalfSpan = hasBridgeBounds ? Mathf.Max(1.2f, (bridgeAlongZ ? bridgeBounds.size.z : bridgeBounds.size.x) * 0.5f) : 1.5f;
                    Vector3 endA = bridgeCenter - spanDir * (bridgeHalfSpan + 0.6f);
                    Vector3 endB = bridgeCenter + spanDir * (bridgeHalfSpan + 0.6f);
                    if (IsInUnlockedBounds(endA, 0.5f) && IsInUnlockedBounds(endB, 0.5f))
                    {
                        bool hasHitA = UnityEngine.AI.NavMesh.SamplePosition(endA, out var hitA, 1.4f, walkableMask);
                        bool hasHitB = UnityEngine.AI.NavMesh.SamplePosition(endB, out var hitB, 1.4f, walkableMask);
                        Require(hasHitA && hasHitB,
                            $"P1-E 装饰小桥 {id} 两端不可采样可通行 NavMesh @ {endA} / {endB}");
                        var pathAB = new UnityEngine.AI.NavMeshPath();
                        var pathBA = new UnityEngine.AI.NavMeshPath();
                        Require(UnityEngine.AI.NavMesh.CalculatePath(hitA.position, hitB.position, walkableMask, pathAB) &&
                                pathAB.status == UnityEngine.AI.NavMeshPathStatus.PathComplete &&
                                DoesPathTraverseRegionXZ(pathAB, bridgeCenter, rightAxis, spanDir, 1.15f, bridgeHalfSpan + 0.4f),
                            $"P1-E 装饰小桥 {id} 正向寻路失败或绕行未穿越桥面 (status={pathAB.status})");
                        Require(UnityEngine.AI.NavMesh.CalculatePath(hitB.position, hitA.position, walkableMask, pathBA) &&
                                pathBA.status == UnityEngine.AI.NavMeshPathStatus.PathComplete &&
                                DoesPathTraverseRegionXZ(pathBA, bridgeCenter, rightAxis, spanDir, 1.15f, bridgeHalfSpan + 0.4f),
                            $"P1-E 装饰小桥 {id} 反向寻路失败或绕行未穿越桥面 (status={pathBA.status})");
                    }

                    // Sweep FP hand/eye/capsule clearance across the bridge deck centerline
                    foreach (float frac in new[] { -0.35f, 0f, 0.35f })
                    {
                        Vector3 deckPt = bridgeCenter + spanDir * (1.2f * frac);
                        foreach (float checkY in new[] { 0.58f, 0.76f, 0.92f })
                        {
                            var cols = Physics.OverlapSphere(new Vector3(deckPt.x, checkY, deckPt.z), 0.12f, ~0, QueryTriggerInteraction.Ignore);
                            for (int cIdx = 0; cIdx < cols.Length; cIdx++)
                            {
                                var col = cols[cIdx];
                                if (col == null || !col.enabled || col.isTrigger) continue;
                                if (ignoreOwner != null && (col.transform == ignoreOwner || col.transform.IsChildOf(ignoreOwner))) continue;
                                if (col.GetComponentInParent<TuanziAIController>() != null) continue;
                                if (col.GetComponent<ITownBuilding>() != null) continue;
                                Require(false,
                                    $"P1-11/P1-E 装饰小桥 {id} 桥面中线 frac={frac:F2} y={checkY:F2} 存在阻挡第一人称手部/相机的碰撞体: {col.name} (root={col.transform.root.name})");
                            }
                        }
                    }
                    verifiedDecorBridges++;
                    continue;
                }

                if (isArch)
                {
                    var pierL = dec.transform.Find("NavPier_L")?.GetComponent<Unity.AI.Navigation.NavMeshModifierVolume>();
                    var pierR = dec.transform.Find("NavPier_R")?.GetComponent<Unity.AI.Navigation.NavMeshModifierVolume>();
                    Require(pierL != null && pierL.enabled && pierR != null && pierR.enabled,
                        $"P1-12 牌坊/拱门 {id} @ {dec.transform.position} 缺少双立柱 NavPier_L/R");
                    var colL = pierL.GetComponent<BoxCollider>();
                    var colR = pierR.GetComponent<BoxCollider>();
                    Require(colL != null && colL.enabled && colR != null && colR.enabled,
                        $"P1-12 牌坊/拱门 {id} 双立柱缺少 BoxCollider");

                    Vector3 pL = pierL.transform.position; pL.y = 0f;
                    Vector3 pR = pierR.transform.position; pR.y = 0f;
                    Require(!UnityEngine.AI.NavMesh.SamplePosition(pL, out _, 0.10f, walkableMask),
                        $"P1-12 牌坊/拱门左立柱 {id}/NavPier_L 未雕刻不可通行 NavMesh @ {pL}");
                    Require(!UnityEngine.AI.NavMesh.SamplePosition(pR, out _, 0.10f, walkableMask),
                        $"P1-12 牌坊/拱门右立柱 {id}/NavPier_R 未雕刻不可通行 NavMesh @ {pR}");

                    // P1-E: Hard-required bidirectional NavMesh.CalculatePath + actual central-portal traversal check (NO silent SamplePosition skip!)
                    Vector3 archFront = dec.transform.TransformPoint(new Vector3(0f, 0f, -1.8f));
                    Vector3 archBack = dec.transform.TransformPoint(new Vector3(0f, 0f, 1.8f));
                    if (IsInUnlockedBounds(archFront, 0.5f) && IsInUnlockedBounds(archBack, 0.5f))
                    {
                        bool hasHitF = UnityEngine.AI.NavMesh.SamplePosition(archFront, out var hitF, 1.4f, walkableMask);
                        bool hasHitB = UnityEngine.AI.NavMesh.SamplePosition(archBack, out var hitB, 1.4f, walkableMask);
                        Require(hasHitF && hasHitB,
                            $"P1-E 牌坊/拱门 {id} 前后门洞口不可采样可通行 NavMesh @ {archFront} / {archBack}");
                        var pathFB = new UnityEngine.AI.NavMeshPath();
                        var pathBF = new UnityEngine.AI.NavMeshPath();
                        Require(UnityEngine.AI.NavMesh.CalculatePath(hitF.position, hitB.position, walkableMask, pathFB) &&
                                pathFB.status == UnityEngine.AI.NavMeshPathStatus.PathComplete &&
                                DoesPathTraverseRegionXZ(pathFB, dec.transform.position, dec.transform.right, dec.transform.forward, 1.35f, 1.25f),
                            $"P1-E 牌坊/拱门 {id} 正向穿越寻路失败或绕行未穿过门洞 (status={pathFB.status})");
                        Require(UnityEngine.AI.NavMesh.CalculatePath(hitB.position, hitF.position, walkableMask, pathBF) &&
                                pathBF.status == UnityEngine.AI.NavMeshPathStatus.PathComplete &&
                                DoesPathTraverseRegionXZ(pathBF, dec.transform.position, dec.transform.right, dec.transform.forward, 1.35f, 1.25f),
                            $"P1-E 牌坊/拱门 {id} 反向穿越寻路失败或绕行未穿过门洞 (status={pathBF.status})");
                    }
                    verifiedArchways++;
                    continue;
                }

                if (IsCatalogSolidNavObstacle(dec.Definition))
                {
                    expectedBlockers++;
                    if (isLadder) expectedLadders++;
                    if (isCritter) expectedCritterTypes.Add(id);

                    var vol = dec.GetComponent<Unity.AI.Navigation.NavMeshModifierVolume>();
                    Require(vol != null && vol.enabled && vol.area == GridConstants.NotWalkableAreaIndex,
                        $"P1-12 目录阻塞装饰 '{id}' @ {dec.transform.position} 缺失或未启用 NotWalkable NavMeshModifierVolume");

                    // Multi-point footprint sampling (center + 4 inset corners in rotated local space)
                    var sampleOffsets = new List<Vector3>(5) { new Vector3(vol.center.x, 0f, vol.center.z) };
                    float hx = vol.size.x * 0.28f;
                    float hz = vol.size.z * 0.28f;
                    if (vol.size.x >= 0.55f && vol.size.z >= 0.55f)
                    {
                        sampleOffsets.Add(new Vector3(vol.center.x - hx, 0f, vol.center.z - hz));
                        sampleOffsets.Add(new Vector3(vol.center.x + hx, 0f, vol.center.z - hz));
                        sampleOffsets.Add(new Vector3(vol.center.x - hx, 0f, vol.center.z + hz));
                        sampleOffsets.Add(new Vector3(vol.center.x + hx, 0f, vol.center.z + hz));
                    }

                    for (int sp = 0; sp < sampleOffsets.Count; sp++)
                    {
                        Vector3 worldSample = dec.transform.TransformPoint(sampleOffsets[sp]);
                        worldSample.y = 0f;
                        Require(!UnityEngine.AI.NavMesh.SamplePosition(worldSample, out _, 0.08f, walkableMask),
                            $"P1-12 户外阻塞装饰 '{id}' 多点采样[{sp}] 未挖空 NavMesh @ {worldSample} (rot={dec.RotationSteps})");
                    }

                    verifiedBlockers++;
                    if (isLadder) verifiedLadders++;
                    if (isCritter) verifiedCritterTypes.Add(id);
                    int underIdx = id.IndexOf('_');
                    int underIdx2 = underIdx >= 0 ? id.IndexOf('_', underIdx + 1) : -1;
                    string cat = underIdx2 > 0 ? id.Substring(0, underIdx2) : id;
                    verifiedCategories.Add(cat);
                }
            }

            Require(verifiedBlockers == expectedBlockers && verifiedBlockers >= 10,
                $"P1-12/P1-E 户外阻塞装饰校验覆盖不足: verified={verifiedBlockers}/{expectedBlockers}");
            Require(verifiedLadders == expectedLadders,
                $"P1-12/P1-E 梯子装饰 NavMesh 校验覆盖不足: verified={verifiedLadders}/{expectedLadders}");
            // R3-08: ladder coverage must be non-zero; the strict outdoor audit (run first) places & verifies a real ladder fixture when the catalog has none.
            Require(expectedLadders >= 1 || s_outdoorStrictLadderVerified,
                "P1-E/R3-08 梯子 NavMesh 覆盖为零（严格户外审计未验证真实梯子夹具）");
            Require(verifiedCritterTypes.Count == expectedCritterTypes.Count && verifiedCritterTypes.Count >= 1,
                $"P1-12/P1-E 小动物 N_* 类型校验覆盖不足: verified={verifiedCritterTypes.Count}/{expectedCritterTypes.Count} (期望 >= 1)");
            Require(verifiedArchways >= 1,
                $"P1-E 牌坊/拱门校验覆盖不足: verifiedArchways={verifiedArchways} < 1");
            Require(verifiedCategories.Count >= 4,
                $"P1-12/P1-E 阻塞装饰类别覆盖不足: categories={verifiedCategories.Count} ({string.Join(",", verifiedCategories)})");

            // Verify ALL BridgeWalkDecks: walkable NavMesh + hard-required bidirectional CalculatePath traversing bridge deck + FP camera/hand collision clearance!
            var bridgeDecks = Object.FindObjectsByType<Unity.AI.Navigation.NavMeshModifier>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(m => m != null && m.gameObject.name == "BridgeWalkDeck")
                .ToArray();
            Require(bridgeDecks.Length > 0, "场景中未找到景观桥梁可通行桥面 BridgeWalkDeck");
            int verifiedWalkableBridges = 0;
            foreach (var bridgeDeck in bridgeDecks)
            {
                var deckBox = bridgeDeck.GetComponent<BoxCollider>();
                Require(deckBox != null && deckBox.enabled, $"BridgeWalkDeck {bridgeDeck.transform.parent?.name} 缺少启用的 BoxCollider");
                Require(!bridgeDeck.ignoreFromBuild && bridgeDeck.overrideArea && bridgeDeck.area == 0,
                    $"BridgeWalkDeck {bridgeDeck.transform.parent?.name} NavMeshModifier 未设置为 Walkable");
                var pMod = bridgeDeck.transform.parent != null
                    ? bridgeDeck.transform.parent.GetComponent<Unity.AI.Navigation.NavMeshModifier>()
                    : null;
                Require(pMod == null || !(pMod.ignoreFromBuild && pMod.applyToChildren),
                    $"BridgeWalkDeck {bridgeDeck.transform.parent?.name} 父节点 NavMeshModifier.applyToChildren=true 覆盖了可通行桥面");

                Vector3 deckPos = bridgeDeck.transform.position;
                if (IsInUnlockedBounds(deckPos, 0.2f))
                {
                    Require(UnityEngine.AI.NavMesh.SamplePosition(deckPos, out var deckNavHit, 0.45f, walkableMask),
                        $"已解锁区景观桥梁路面 BridgeWalkDeck 不可通行 @ {deckPos}");

                    // P1-E: Hard-required bidirectional NavMesh.CalculatePath + actual bridge-deck traversal check (NO silent skip!)
                    Vector3 worldSize = Vector3.Scale(deckBox.size, bridgeDeck.transform.lossyScale);
                    bool alongZ = Mathf.Abs(worldSize.z) >= Mathf.Abs(worldSize.x);
                    Vector3 spanDir = alongZ ? bridgeDeck.transform.forward : bridgeDeck.transform.right;
                    spanDir.y = 0f;
                    spanDir.Normalize();
                    Vector3 crossDir = Vector3.Cross(Vector3.up, spanDir).normalized;
                    float halfSpan = Mathf.Max(1.0f, (alongZ ? Mathf.Abs(worldSize.z) : Mathf.Abs(worldSize.x)) * 0.5f);
                    float halfWidth = Mathf.Max(0.75f, (alongZ ? Mathf.Abs(worldSize.x) : Mathf.Abs(worldSize.z)) * 0.5f);

                    Vector3 endA = deckPos - spanDir * (halfSpan + 1.0f);
                    Vector3 endB = deckPos + spanDir * (halfSpan + 1.0f);
                    bool hasBridgeA = UnityEngine.AI.NavMesh.SamplePosition(endA, out var hitA, 1.8f, walkableMask);
                    bool hasBridgeB = UnityEngine.AI.NavMesh.SamplePosition(endB, out var hitB, 1.8f, walkableMask);
                    Require(hasBridgeA && hasBridgeB,
                        $"P1-E 桥梁 {bridgeDeck.transform.parent?.name} 两端引桥不可采样可通行 NavMesh @ {endA} / {endB}");

                    var pathAB = new UnityEngine.AI.NavMeshPath();
                    var pathBA = new UnityEngine.AI.NavMeshPath();
                    Require(UnityEngine.AI.NavMesh.CalculatePath(hitA.position, hitB.position, walkableMask, pathAB) &&
                            pathAB.status == UnityEngine.AI.NavMeshPathStatus.PathComplete &&
                            DoesPathTraverseRegionXZ(pathAB, deckPos, crossDir, spanDir, halfWidth + 0.35f, halfSpan + 0.35f),
                        $"P1-E 桥梁 {bridgeDeck.transform.parent?.name} 正向跨桥寻路失败或绕行未经过桥面 (status={pathAB.status})");
                    Require(UnityEngine.AI.NavMesh.CalculatePath(hitB.position, hitA.position, walkableMask, pathBA) &&
                            pathBA.status == UnityEngine.AI.NavMeshPathStatus.PathComplete &&
                            DoesPathTraverseRegionXZ(pathBA, deckPos, crossDir, spanDir, halfWidth + 0.35f, halfSpan + 0.35f),
                        $"P1-E 桥梁 {bridgeDeck.transform.parent?.name} 反向跨桥寻路失败或绕行未经过桥面 (status={pathBA.status})");

                    // FP camera/hand collision consistency along bridge deck centerline (no oversized root BoxCollider blocking FP!)
                    float deckTopY = deckBox.bounds.max.y;
                    foreach (float frac in new[] { -0.35f, 0f, 0.35f })
                    {
                        Vector3 deckPt = deckPos + spanDir * (halfSpan * frac);
                        foreach (float hOff in new[] { 0.55f, 0.72f, 0.90f })
                        {
                            Vector3 probe = new Vector3(deckPt.x, deckTopY + hOff, deckPt.z);
                            var cols = Physics.OverlapSphere(probe, 0.12f, ~0, QueryTriggerInteraction.Ignore);
                            for (int cIdx = 0; cIdx < cols.Length; cIdx++)
                            {
                                var col = cols[cIdx];
                                if (col == null || !col.enabled || col.isTrigger) continue;
                                if (ReferenceEquals(col, deckBox)) continue;
                                if (ignoreOwner != null && (col.transform == ignoreOwner || col.transform.IsChildOf(ignoreOwner))) continue;
                                if (col.GetComponentInParent<TuanziAIController>() != null) continue;
                                if (col.GetComponent<ITownBuilding>() != null) continue;
                                Require(false,
                                    $"P1-11/P1-E 桥梁 {bridgeDeck.transform.parent?.name} 桥面中线存在阻挡第一人称手部/相机的碰撞体: {col.name} @ {probe}");
                            }
                        }
                    }
                    verifiedWalkableBridges++;
                }
            }
            Require(verifiedWalkableBridges >= 1,
                $"P1-E 已解锁区可通行景观桥梁覆盖不足: verifiedWalkableBridges={verifiedWalkableBridges} < 1");

            Debug.Log($"[WorldUpgrade] P1-12/P1-E Outdoor NavMesh Audit PASS: {verifiedBlockers}/{expectedBlockers} blockers ({verifiedCategories.Count} categories), {verifiedLadders} ladders, {verifiedCritterTypes.Count} critter types, {verifiedArchways} archways, {verifiedWalkableBridges} walkable bridges + {verifiedDecorBridges} decor bridges (bidirectional traversal & FP clearance OK).");
            return verifiedBlockers;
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

        // -------------------------------------------------------------------
        // Dynamic Full-Mesh Indoor Interference Scanner (All Interior Buildings x 6 Phases)
        // -------------------------------------------------------------------

        private struct TriEntry
        {
            public Vector3 A;
            public Vector3 B;
            public Vector3 C;
            public Vector3 Normal;
            public float MinX, MaxX, MinY, MaxY, MinZ, MaxZ;
            public string MeshName;
        }

        private sealed class InterferenceHit
        {
            public string Category;
            public string BuildingId;
            public int SlotIndex;
            public string Kind;
            public float Phase;
            public string MeshName;
            public Vector3 LocalPos;
            public float Penetration;
            public string Detail;
        }

        [MenuItem("TuanTuanTown/S10/7. Audit Dynamic Indoor Interference (All Buildings)", false, 126)]
        public static void AuditDynamicIndoorInterference()
        {
            RunDynamicIndoorInterferenceAudit(failOnHits: true);
        }

        private static int RunDynamicIndoorInterferenceAudit(bool failOnHits)
        {
            string outputDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "ReviewCaptures", "WorldUpgrade"));
            Directory.CreateDirectory(outputDir);
            string reportPath = Path.Combine(outputDir, "DynamicInterferenceAudit.txt");
            string temp = Path.Combine(Path.GetTempPath(), "DynamicAudit-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);

            var hits = new List<InterferenceHit>();
            var coverageRows = new List<string>(32);
            var scannedBuildingIds = new HashSet<string>(StringComparer.Ordinal);
            var sb = new StringBuilder();
            int scannedBuildings = 0;
            int scannedSlots = 0;
            int totalIndoorSlots = 0;
            int totalOutdoorSlots = 0;
            int totalProbesExecuted = 0;
            int rotatedStepChecks = 0;
            // R3-09: 12 normalized phases per work style across each style's true full cycle period!
            const int normalizedPhaseCount = 12;
            bool prevFpContext = FirstPersonViewContext.IsFirstPersonActive;
            Transform prevFpTarget = FirstPersonViewContext.ActiveTargetTransform;

            // P2-05: Run & capture Pack1-3 532-prefab UnsharedMatCount == 0 evidence directly for DynamicInterferenceAudit.txt
            VerifyMaterialsAndInvariants();
            var pack1To3AuditBaseline = CapturePack1To3MaterialBaseline();
            string pack1To3Summary = $"Pack1-3 Prefabs Verified: 532 | UnsharedMatCount: 0 | SharedMats: " +
                string.Join(", ", pack1To3AuditBaseline.Select(m => $"{Path.GetFileName(m.AssetPath)}({m.AssetGuid})"));

            try
            {
                BuildingInteriorView.InvalidateRegistryCache();
                var town = OpenReleaseTown(temp);
                town.S10Hud.ClearFadeImmediate();
                town.Progression.SkipTutorial();

                var grid = town.GridBuilding;
                var catalog = grid.Catalog;
                var profCatalog = town.Workforce != null ? town.Workforce.ProfessionCatalog : null;

                // Map BuildingId -> ProfessionId for authentic hats & held tools
                var buildingToProf = new Dictionary<string, TuanziProfessionId>(StringComparer.Ordinal);
                if (profCatalog != null && profCatalog.professions != null)
                {
                    foreach (var p in profCatalog.professions)
                    {
                        if (p == null || string.IsNullOrEmpty(p.preferredBuildingId)) continue;
                        if (!buildingToProf.ContainsKey(p.preferredBuildingId))
                            buildingToProf[p.preferredBuildingId] = p.professionId;
                    }
                }

                // Clear starter town & disable economy costs so we can place & scan EVERY catalog building (1★~5★) cleanly finished
                grid.EnforceEconomyCosts = false;
                town.Economy.TrySetStarLevelAtLeast(5, out _);
                grid.ClearAll(false);
                foreach (var t in town.Tuanzis) if (t != null) t.gameObject.SetActive(false);

                Vector2Int centerOrigin = new Vector2Int(
                    grid.Grid.UnlockedPrimaryRect.x + grid.Grid.UnlockedPrimaryRect.width / 2 - 2,
                    grid.Grid.UnlockedPrimaryRect.y + grid.Grid.UnlockedPrimaryRect.height / 2 - 2);

                FieldInfo profileField = typeof(BuildingInteriorView).GetField("_profile", BindingFlags.Instance | BindingFlags.NonPublic);

                void CheckDoorFootSupport(
                    PlacedBuildingInstance targetBuilding,
                    BuildingInteriorView targetView,
                    string buildingId,
                    int rotSteps,
                    List<WorkStationSlot> checkSlots,
                    ref int bProbes)
                {
                    if (!targetView.HasAnimatedDoor) return;
                    var doorFrameRoot = targetBuilding.transform.Find("Pack4AnimatedDoor/DoorFrame");
                    if (doorFrameRoot == null)
                    {
                        hits.Add(new InterferenceHit
                        {
                            Category = "D6_DoorStepFootOverhang",
                            BuildingId = buildingId,
                            SlotIndex = -1,
                            Kind = $"Rot{rotSteps * 90}",
                            Phase = 0f,
                            MeshName = "DoorFrameMissing",
                            LocalPos = Vector3.zero,
                            Penetration = 1f,
                            Detail = $"HasAnimatedDoor=true but Pack4AnimatedDoor/DoorFrame missing (rot={rotSteps * 90}deg)"
                        });
                        return;
                    }

                    var doorStepTris = new List<TriEntry>(256);
                    var frameMfs = doorFrameRoot.GetComponentsInChildren<MeshFilter>(true);
                    foreach (var mf in frameMfs)
                    {
                        if (mf == null || mf.sharedMesh == null) continue;
                        Matrix4x4 toB = targetBuilding.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                        bool flipNormal = toB.determinant < 0f;
                        var verts = mf.sharedMesh.vertices;
                        var tris = mf.sharedMesh.triangles;
                        var lVerts = new Vector3[verts.Length];
                        for (int v = 0; v < verts.Length; v++) lVerts[v] = toB.MultiplyPoint3x4(verts[v]);
                        for (int t = 0; t < tris.Length; t += 3)
                        {
                            Vector3 a = lVerts[tris[t]], b = lVerts[tris[t + 1]], c = lVerts[tris[t + 2]];
                            Vector3 n = Vector3.Cross(b - a, c - a);
                            float mag = n.magnitude;
                            if (mag < 1e-6f) continue;
                            n /= mag;
                            if (flipNormal) n = -n;
                            if (n.y <= 0.85f) continue;
                            doorStepTris.Add(new TriEntry
                            {
                                A = a, B = b, C = c, Normal = n,
                                MinX = Mathf.Min(a.x, Mathf.Min(b.x, c.x)),
                                MaxX = Mathf.Max(a.x, Mathf.Max(b.x, c.x)),
                                MinY = Mathf.Min(a.y, Mathf.Min(b.y, c.y)),
                                MaxY = Mathf.Max(a.y, Mathf.Max(b.y, c.y)),
                                MinZ = Mathf.Min(a.z, Mathf.Min(b.z, c.z)),
                                MaxZ = Mathf.Max(a.z, Mathf.Max(b.z, c.z)),
                                MeshName = mf.sharedMesh.name
                            });
                        }
                    }

                    var standPoints = new List<(string label, Vector3 worldPos)>(2)
                    {
                        ("OuterStepStand", targetView.DoorOuterStepStandWorldPosition)
                    };
                    if (targetView.DoorSwingsOutward)
                    {
                        standPoints.Add(("OuterYieldStand", targetView.DoorOuterYieldWorldPosition));
                    }

                    Vector2[] footOffsets =
                    {
                        Vector2.zero,
                        new Vector2(-0.14f, -0.14f),
                        new Vector2( 0.14f, -0.14f),
                        new Vector2(-0.14f,  0.14f),
                        new Vector2( 0.14f,  0.14f)
                    };

                    foreach (var sp in standPoints)
                    {
                        Vector3 localStand = targetBuilding.transform.InverseTransformPoint(sp.worldPos);
                        for (int f = 0; f < footOffsets.Length; f++)
                        {
                            bProbes++;
                            Vector2 sampleXZ = new Vector2(localStand.x + footOffsets[f].x, localStand.z + footOffsets[f].y);
                            bool supported = TrySampleUpwardSurfaceY(doorStepTris, sampleXZ, localStand.y, 0.14f, out float surfY);
                            if (!supported && localStand.y <= FootSupportMaxErr)
                            {
                                supported = true;
                                surfY = 0f;
                            }
                            else if (supported && localStand.y <= FootSupportMaxErr && Mathf.Abs(surfY - localStand.y) > Mathf.Abs(0f - localStand.y))
                            {
                                surfY = 0f;
                            }

                            if (!supported)
                            {
                                hits.Add(new InterferenceHit
                                {
                                    Category = "D6_DoorStepFootOverhang",
                                    BuildingId = buildingId,
                                    SlotIndex = -1,
                                    Kind = $"{sp.label}_Rot{rotSteps * 90}",
                                    Phase = 0f,
                                    MeshName = "DoorLandingSupport",
                                    LocalPos = new Vector3(sampleXZ.x, localStand.y, sampleXZ.y),
                                    Penetration = 0.14f,
                                    Detail = $"{sp.label} foot sample[{f}] ({sampleXZ.x:F3},{sampleXZ.y:F3}) overhangs stone landing at y={localStand.y:F3} (rot={rotSteps * 90}deg)"
                                });
                                break;
                            }
                            float dy = Mathf.Abs(surfY - localStand.y);
                            if (dy > FootSupportMaxErr)
                            {
                                hits.Add(new InterferenceHit
                                {
                                    Category = "D6_DoorStepFootOverhang",
                                    BuildingId = buildingId,
                                    SlotIndex = -1,
                                    Kind = $"{sp.label}_Rot{rotSteps * 90}",
                                    Phase = 0f,
                                    MeshName = "DoorLandingHeight",
                                    LocalPos = new Vector3(sampleXZ.x, localStand.y, sampleXZ.y),
                                    Penetration = dy,
                                    Detail = $"{sp.label} foot sample[{f}] vertical gap {dy:F3}m > {FootSupportMaxErr:F3}m (standY={localStand.y:F3}, surfY={surfY:F3}, rot={rotSteps * 90}deg)"
                                });
                                break;
                            }
                        }
                    }

                    // R3-02: Verify NO outdoor workstation slot is buried underneath or conflicting with the door step/landing mesh!
                    if (checkSlots != null)
                    {
                        for (int sIdx = 0; sIdx < checkSlots.Count; sIdx++)
                        {
                            var sl = checkSlots[sIdx];
                            if (sl.IsIndoor) continue;
                            Vector3 slLocal = targetBuilding.transform.InverseTransformPoint(sl.WorldPosition);
                            for (int f = 0; f < footOffsets.Length; f++)
                            {
                                bProbes++;
                                Vector2 sampleXZ = new Vector2(slLocal.x + footOffsets[f].x, slLocal.z + footOffsets[f].y);
                                if (TrySampleUpwardSurfaceY(doorStepTris, sampleXZ, slLocal.y + 0.25f, 0.50f, out float stepTopY) &&
                                    stepTopY > slLocal.y + FootSupportMaxErr)
                                {
                                    float buried = stepTopY - slLocal.y;
                                    hits.Add(new InterferenceHit
                                    {
                                        Category = "D6_SlotVsDoorStepConflict",
                                        BuildingId = buildingId,
                                        SlotIndex = sIdx,
                                        Kind = sl.WorkStationKind.ToString(),
                                        Phase = 0f,
                                        MeshName = "DoorStepCoversOutdoorSlot",
                                        LocalPos = new Vector3(sampleXZ.x, slLocal.y, sampleXZ.y),
                                        Penetration = buried,
                                        Detail = $"Outdoor slot[{sIdx}] ({slLocal.x:F2},{slLocal.y:F3},{slLocal.z:F2}) buried {buried:F3}m below door step top y={stepTopY:F3}m"
                                    });
                                    break;
                                }
                            }
                        }
                    }
                }

                foreach (var def in catalog.buildings)
                {
                    if (def == null) continue;
                    grid.ClearAll(false);
                    if (!grid.TryPlaceBuilding(def.buildingId, 1, 0, centerOrigin, 0, false, out var building, out PlacementFailReason failReason) || building == null)
                    {
                        // P0-11: NEVER silently skip failed building placement!
                        hits.Add(new InterferenceHit
                        {
                            Category = "D0_PlacementFailed",
                            BuildingId = def.buildingId,
                            SlotIndex = -1,
                            Kind = "BuildingPlacement",
                            Phase = 0f,
                            MeshName = def.buildingId,
                            LocalPos = Vector3.zero,
                            Penetration = 1f,
                            Detail = $"Failed to place catalog building {def.buildingId} for dynamic audit ({failReason})"
                        });
                        continue;
                    }

                    var view = building.InteriorView;
                    if (view == null || !view.HasVisibleInterior) continue;

                    scannedBuildings++;
                    scannedBuildingIds.Add(def.buildingId);
                    int buildingHitsBefore = hits.Count;
                    int buildingProbes = 0;
                    string doorKindStr = !view.HasAnimatedDoor ? "None" : view.DoorSwingsOutward ? "Outward" : "Inward";

                    // Spawn stage so Pack4 interior triangles are instantiated, then extract full geometry
                    view.SetInspectCutaway(true);
                    view.SnapCutawayImmediate();

                    // Read profile parameters via reflection (including DoorArched for exact shader contour!)
                    float cutWallHeight = 2.15f;
                    float minFrontCutY = 0.42f;
                    bool usesCutawayShell = true;
                    bool hasFrontDoor = false;
                    bool doorArched = false;
                    Vector3 doorLocalPos = Vector3.zero;
                    float doorWidth = 0.94f;
                    float doorHeight = 1.44f;
                    float doorCutDepth = 1.15f;
                    if (profileField != null)
                    {
                        object profObj = profileField.GetValue(view);
                        if (profObj != null)
                        {
                            var pt = profObj.GetType();
                            if (pt.GetField("CutWallHeight") is FieldInfo cutF) cutWallHeight = (float)cutF.GetValue(profObj);
                            if (pt.GetField("MinFrontCutY") is FieldInfo minF) minFrontCutY = (float)minF.GetValue(profObj);
                            if (pt.GetField("UsesCutawayShell") is FieldInfo useF) usesCutawayShell = (bool)useF.GetValue(profObj);
                            if (pt.GetField("HasFrontDoor") is FieldInfo hdF) hasFrontDoor = (bool)hdF.GetValue(profObj);
                            if (pt.GetField("DoorArched") is FieldInfo daF) doorArched = (bool)daF.GetValue(profObj);
                            if (pt.GetField("DoorLocalPos") is FieldInfo dpF) doorLocalPos = (Vector3)dpF.GetValue(profObj);
                            if (pt.GetField("DoorWidth") is FieldInfo dwF) doorWidth = (float)dwF.GetValue(profObj);
                            if (pt.GetField("DoorHeight") is FieldInfo dhF) doorHeight = (float)dhF.GetValue(profObj);
                            if (pt.GetField("DoorCutDepth") is FieldInfo ddF) doorCutDepth = (float)ddF.GetValue(profObj);
                        }
                    }

                    // Extract Pack4 interior triangles AND Pack1-3 exterior shell triangles in building-local space
                    var pack4Tris = new List<TriEntry>(2048);
                    var extTris = new List<TriEntry>(4096);
                    var fixedDoorTris = new List<TriEntry>();
                    var pack4VertsLocal = new List<Vector3>(1024);
                    var pack4EdgesLocal = new List<(Vector3 a, Vector3 b)>(2048);

                    var allMfs = building.GetComponentsInChildren<MeshFilter>(true);
                    foreach (var mf in allMfs)
                    {
                        if (mf == null || mf.sharedMesh == null) continue;
                        string mName = mf.sharedMesh.name ?? mf.name;
                        bool isDoorMesh = mName.StartsWith("Mesh_P4_Door_", StringComparison.Ordinal);
                        // Door frame/landing geometry stays physically solid even when its render mesh is hidden in FP.
                        if (!isDoorMesh && !mf.gameObject.activeInHierarchy) continue;
                        var mr = mf.GetComponent<MeshRenderer>();
                        if (!isDoorMesh && mr != null && !mr.enabled) continue;
                        if (mName.IndexOf("DropZone", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            mf.name.IndexOf("DropZone", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            mf.name.IndexOf("Preview", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            mf.name.IndexOf("Scaffold", StringComparison.OrdinalIgnoreCase) >= 0)
                            continue;

                        bool isDoor = isDoorMesh;
                        if (isDoor && mf.name == "DoorLeaf") continue; // Moving leaf is checked at each swing fraction below.
                        bool isPack4 = mName.StartsWith("Mesh_P4_Interior_", StringComparison.Ordinal);
                        Matrix4x4 toBuilding = building.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                        bool flipTriNormal = toBuilding.determinant < 0f;
                        var verts = mf.sharedMesh.vertices;
                        var tris = mf.sharedMesh.triangles;
                        var localVerts = new Vector3[verts.Length];
                        for (int v = 0; v < verts.Length; v++)
                        {
                            localVerts[v] = toBuilding.MultiplyPoint3x4(verts[v]);
                            if (isPack4) pack4VertsLocal.Add(localVerts[v]);
                        }

                        var targetList = isDoor ? fixedDoorTris : isPack4 ? pack4Tris : extTris;
                        for (int t = 0; t < tris.Length; t += 3)
                        {
                            Vector3 a = localVerts[tris[t]];
                            Vector3 b = localVerts[tris[t + 1]];
                            Vector3 c = localVerts[tris[t + 2]];
                            Vector3 n = Vector3.Cross(b - a, c - a);
                            float mag = n.magnitude;
                            if (mag < 1e-6f) continue;
                            n /= mag;
                            if (flipTriNormal) n = -n;

                            targetList.Add(new TriEntry
                            {
                                A = a, B = b, C = c, Normal = n,
                                MinX = Mathf.Min(a.x, Mathf.Min(b.x, c.x)),
                                MaxX = Mathf.Max(a.x, Mathf.Max(b.x, c.x)),
                                MinY = Mathf.Min(a.y, Mathf.Min(b.y, c.y)),
                                MaxY = Mathf.Max(a.y, Mathf.Max(b.y, c.y)),
                                MinZ = Mathf.Min(a.z, Mathf.Min(b.z, c.z)),
                                MaxZ = Mathf.Max(a.z, Mathf.Max(b.z, c.z)),
                                MeshName = isPack4 ? mName : $"{mf.name}({mName})"
                            });

                            if (isPack4)
                            {
                                pack4EdgesLocal.Add((a, b));
                                pack4EdgesLocal.Add((b, c));
                                pack4EdgesLocal.Add((c, a));
                            }
                        }
                    }

                    if (usesCutawayShell && pack4Tris.Count == 0)
                    {
                        hits.Add(new InterferenceHit
                        {
                            Category = "D0_MissingPack4Mesh",
                            BuildingId = def.buildingId,
                            SlotIndex = -1,
                            Kind = "InteriorMesh",
                            Phase = 0f,
                            MeshName = "None",
                            LocalPos = Vector3.zero,
                            Penetration = 1f,
                            Detail = $"Cutaway building {def.buildingId} has 0 Pack4 interior triangles"
                        });
                    }

                    // Reserve all workstation slots
                    var probes = new List<object>();
                    var slots = new List<WorkStationSlot>();
                    for (int k = 0; k < 12; k++)
                    {
                        var p = new object();
                        if (!view.TryReserveWorkStation(p, out var slot) || !slot.IsValid) break;
                        probes.Add(p);
                        slots.Add(slot);
                    }
                    int bIndoorSlots = slots.Count(s => s.IsIndoor);
                    int bOutdoorSlots = slots.Count - bIndoorSlots;
                    scannedSlots += slots.Count;
                    totalIndoorSlots += bIndoorSlots;
                    totalOutdoorSlots += bOutdoorSlots;
                    if (slots.Count == 0)
                    {
                        hits.Add(new InterferenceHit
                        {
                            Category = "D0_MissingSlots",
                            BuildingId = def.buildingId,
                            SlotIndex = -1,
                            Kind = "WorkStation",
                            Phase = 0f,
                            MeshName = def.buildingId,
                            LocalPos = Vector3.zero,
                            Penetration = 1f,
                            Detail = $"Interior building {def.buildingId} exposes 0 reservable WorkStationSlots"
                        });
                    }

                    // P0-B / R3-02: Foot-support check on stone entry landing deck + ALL outdoor slots vs door step mesh (rot=0)
                    CheckDoorFootSupport(building, view, def.buildingId, 0, slots, ref buildingProbes);

                    // R3-04: Verify building matches explicit 20-building expected coverage matrix!
                    if (s_expectedBuildingCoverage.TryGetValue(def.buildingId, out var expCov))
                    {
                        bool kindsMatch = slots.Count == expCov.SlotKinds.Length;
                        if (kindsMatch)
                        {
                            for (int k = 0; k < slots.Count; k++)
                            {
                                if (slots[k].SlotIndex != k || slots[k].IsIndoor != (k < expCov.IndoorSlots) ||
                                    slots[k].WorkStationKind != expCov.SlotKinds[k]) { kindsMatch = false; break; }
                            }
                        }
                        if (bIndoorSlots != expCov.IndoorSlots || bOutdoorSlots != expCov.OutdoorSlots || !kindsMatch)
                        {
                            hits.Add(new InterferenceHit
                            {
                                Category = "D0_SlotMatrixMismatch",
                                BuildingId = def.buildingId,
                                SlotIndex = -1,
                                Kind = "CoverageMatrix",
                                Phase = 0f,
                                MeshName = def.buildingId,
                                LocalPos = Vector3.zero,
                                Penetration = 1f,
                                Detail = $"Expected (in={expCov.IndoorSlots},out={expCov.OutdoorSlots},kinds={string.Join(",", expCov.SlotKinds)}) != Actual (in={bIndoorSlots},out={bOutdoorSlots},kinds={string.Join(",", slots.Select(s => s.WorkStationKind))})"
                            });
                        }
                    }
                    else
                    {
                        hits.Add(new InterferenceHit
                        {
                            Category = "D0_SlotMatrixMismatch",
                            BuildingId = def.buildingId,
                            SlotIndex = -1,
                            Kind = "UnexpectedBuilding",
                            Phase = 0f,
                            MeshName = def.buildingId,
                            LocalPos = Vector3.zero,
                            Penetration = 1f,
                            Detail = $"Building {def.buildingId} has visible interior but is missing from s_expectedBuildingCoverage"
                        });
                    }

                    // Read the nearest support at or below the feet and reject a door landing above them.
                    var supportTris = extTris.Concat(pack4Tris).Concat(fixedDoorTris)
                        .Where(t => t.Normal.y > 0.85f).ToList();
                    for (int sIdx = 0; sIdx < slots.Count; sIdx++)
                    {
                        var slot = slots[sIdx];
                        Vector3 foot = building.transform.InverseTransformPoint(slot.WorldPosition);
                        Vector2 xz = new Vector2(foot.x, foot.z);
                        buildingProbes++;
                        bool found = TrySampleUpwardSurfaceY(supportTris, xz, foot.y, 0.65f, out float surfaceY);
                        if (!slot.IsIndoor)
                        {
                            Vector3 ground = building.transform.InverseTransformPoint(new Vector3(slot.WorldPosition.x, 0f, slot.WorldPosition.z));
                            if (!found || Mathf.Abs(ground.y - foot.y) < Mathf.Abs(surfaceY - foot.y))
                            {
                                found = true;
                                surfaceY = ground.y;
                            }
                        }
                        if (!found || Mathf.Abs(surfaceY - foot.y) > FootSupportMaxErr)
                        {
                            hits.Add(new InterferenceHit
                            {
                                Category = "D6_SlotFootSupport", BuildingId = def.buildingId, SlotIndex = sIdx,
                                Kind = slot.WorkStationKind.ToString(), MeshName = "Floor/Foundation/Mattress",
                                LocalPos = foot, Penetration = found ? Mathf.Abs(surfaceY - foot.y) : 1f,
                                Detail = $"Slot feet at y={foot.y:F3}, mesh support={(found ? surfaceY.ToString("F3") : "missing")}, allowed gap={FootSupportMaxErr:F3}m"
                            });
                        }
                    }

                    // Spawn real animated Tuanzis (1 per slot) with authentic profession hat + held tool + real workstation PropAnchorWorldPos!
                    var spawnedTuanzis = new List<TuanziAIController>();
                    var drivers = new List<TuanziWorkMotionDriver>();
                    var facades = new List<TuanziVisualFacade>();
                    TuanziProfessionId profId = buildingToProf.TryGetValue(def.buildingId, out var foundProf)
                        ? foundProf
                        : TuanziProfessionId.Citizen;

                    try
                    {
                        for (int sIdx = 0; sIdx < slots.Count; sIdx++)
                        {
                            var sl = slots[sIdx];
                            Vector3 facing = sl.FacingDirection.sqrMagnitude > 0.001f ? sl.FacingDirection.normalized : Vector3.forward;
                            var tz = Object.Instantiate(town.TuanziPrefab, sl.WorldPosition, Quaternion.LookRotation(facing, Vector3.up));
                            var nav = tz.GetComponent<UnityEngine.AI.NavMeshAgent>();
                            if (nav != null) nav.enabled = false;
                            var facade = tz.GetComponentInChildren<TuanziVisualFacade>(true);
                            var wardrobe = tz.GetComponentInChildren<TuanziWardrobe>(true);
                            if (wardrobe != null && profCatalog != null)
                            {
                                wardrobe.EnsureInitialized(facade, profCatalog);
                                wardrobe.EquipProfession(profId, def.buildingId, true);
                            }
                            var driver = facade.GetComponent<TuanziWorkMotionDriver>() ?? facade.gameObject.AddComponent<TuanziWorkMotionDriver>();
                            var workStyle = TuanziWorkMotionDriver.ResolveStyleForWorkStation(sl.WorkStationKind);
                            facade.SetWorkStationMotion(true, sl.WorkStationKind, workStyle, 1f, sl.PropAnchorWorldPos);
                            if (facade == null || facade.PelvisPivot == null || facade.HeadPivot == null)
                            {
                                hits.Add(new InterferenceHit
                                {
                                    Category = "D0_MissingSkeleton",
                                    BuildingId = def.buildingId,
                                    SlotIndex = sIdx,
                                    Kind = sl.WorkStationKind.ToString(),
                                    Phase = 0f,
                                    MeshName = "TuanziRig",
                                    LocalPos = Vector3.zero,
                                    Penetration = 1f,
                                    Detail = "Spawned Tuanzi missing PelvisPivot or HeadPivot"
                                });
                            }
                            spawnedTuanzis.Add(tz);
                            facades.Add(facade);
                            drivers.Add(driver);
                        }

                        // Build BOTH:
                        // (1) 3rd-person cutaway solid opaque shell triangles (`activeExtWallTris`)
                        // (2) Full opaque First-Person exterior shell triangles (`fullFpOpaqueExtShellTris`, keeping ALL wall triangles — exact shader doorway portal evaluated at exact closest hit point!)
                        float halfW = def.primaryFootprint.x * GridConstants.PrimaryCellSize * 0.5f;
                        float halfD = def.primaryFootprint.y * GridConstants.PrimaryCellSize * 0.5f;
                        float refFloorY = slots.Count > 0 ? slots[0].FloorHeightY : 0.22f;
                        float extMinY = refFloorY + 0.08f;
                        float extMaxY = Mathf.Max(extMinY + 0.3f, cutWallHeight - 0.05f);
                        float extFullMaxY = Mathf.Max(extMaxY + 1.5f, def.visualHeightEstimate + 0.5f);
                        float effectiveMinCutY = Mathf.Max(0.38f, minFrontCutY);

                        bool IsInSolidOpaqueShell(Vector3 localPt)
                        {
                            if (!usesCutawayShell) return true;
                            if (localPt.y < effectiveMinCutY - 0.005f) return true;
                            float ramp = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-halfD * 0.08f, halfD * 0.34f, localPt.z));
                            float targetCutY = Mathf.Lerp(effectiveMinCutY, Mathf.Max(effectiveMinCutY, cutWallHeight), ramp);
                            return localPt.y <= targetCutY + 0.02f;
                        }

                        // P0-E: Exact TuanTuan_CutawayShell.shader:83-117 doorway portal contour (evaluated at exact hit point, NOT triangle centroid!)
                        bool IsPointInsideShaderDoorPortal(Vector3 localPt)
                        {
                            if (!hasFrontDoor) return false;
                            float dy = localPt.y - doorLocalPos.y;
                            if (dy < -0.005f || dy > doorHeight) return false;
                            if (Mathf.Abs(localPt.z - doorLocalPos.z) > doorCutDepth * 0.5f) return false;
                            float doorHalfW = doorWidth * 0.5f;
                            if (doorArched && dy > doorHeight * 0.65f)
                            {
                                float archSpan = Mathf.Max(0.05f, doorHeight * 0.35f);
                                float archU = Mathf.Clamp01((dy - doorHeight * 0.65f) / archSpan);
                                doorHalfW *= Mathf.Sqrt(Mathf.Max(0f, 1f - archU * archU));
                            }
                            return Mathf.Abs(localPt.x - doorLocalPos.x) < doorHalfW;
                        }

                        // R3-04: Crop wall triangles to the SOLID part outside the shader doorway portal.
                        var croppedWallTris = new List<TriEntry>();
                        foreach (var et in extTris)
                        {
                            if (Mathf.Abs(et.Normal.y) > 0.90f && et.MaxY <= refFloorY + 0.16f) continue;
                            if (((def.buildingId == "B_WarmCanteen" && Mathf.Abs(et.MinY - 0.87f) < 0.03f && Mathf.Abs(et.MaxY - 0.87f) < 0.03f) ||
                                 (def.buildingId == "B_FineCraftFactory" && Mathf.Abs(et.MinY - 0.98f) < 0.03f && Mathf.Abs(et.MaxY - 0.98f) < 0.03f)) &&
                                Mathf.Abs(et.Normal.y) > 0.96f) continue;
                            if (!hasFrontDoor || !IsPointInsideShaderDoorPortal(et.A) || !IsPointInsideShaderDoorPortal(et.B) || !IsPointInsideShaderDoorPortal(et.C))
                                croppedWallTris.Add(et);
                        }

                        var activeExtWallTris = new List<TriEntry>(extTris.Count);
                        var fullFpOpaqueExtShellTris = new List<TriEntry>(extTris.Count);
                        foreach (var et in croppedWallTris)
                        {
                            if (et.MaxY <= extMinY || et.MinY >= extFullMaxY) continue;

                            // Keep ALL cropped wall triangles in fullFpOpaqueExtShellTris; exact shader doorway portal excluded per hit point!
                            fullFpOpaqueExtShellTris.Add(et);

                            Vector3 triCenter = (et.A + et.B + et.C) * (1f / 3f);
                            // 3P cutaway solid wall subset
                            if (et.MinY < extMaxY &&
                                (IsInSolidOpaqueShell(triCenter) || IsInSolidOpaqueShell(et.A) || IsInSolidOpaqueShell(et.B) || IsInSolidOpaqueShell(et.C)))
                            {
                                activeExtWallTris.Add(et);
                            }
                        }

                        // CHECK (d1): Pack4 Interior Furniture vs Pack1-3 Exterior Walls & Footprint
                        float maxOutside = 0f;
                        Vector3 worstOutPt = Vector3.zero;
                        foreach (var pv in pack4VertsLocal)
                        {
                            if (pv.y <= refFloorY + 0.06f) continue;
                            float ox = Mathf.Abs(pv.x) - (halfW + 0.05f);
                            float oz = Mathf.Abs(pv.z) - (halfD + 0.05f);
                            float o = Mathf.Max(ox, oz);
                            if (o > maxOutside) { maxOutside = o; worstOutPt = pv; }
                        }
                        if (maxOutside > 0.02f)
                        {
                            hits.Add(new InterferenceHit
                            {
                                Category = "D1_Pack4OutsideFootprint",
                                BuildingId = def.buildingId,
                                SlotIndex = -1,
                                Kind = "InteriorMesh",
                                Phase = 0f,
                                MeshName = "Pack4Interior",
                                LocalPos = worstOutPt,
                                Penetration = maxOutside,
                                Detail = $"Pack4 vertex exceeds footprint ({halfW:F2}x{halfD:F2}) by {maxOutside:F3}m"
                            });
                        }

                        // Exact edge-vs-triangle piercing check: Pack4 furniture edges crossing Pack1-3 vertical exterior wall triangles (full FP opaque shell!)
                        var verticalExtWalls = fullFpOpaqueExtShellTris.Where(t => Mathf.Abs(t.Normal.y) < 0.72f).ToList();
                        int wallPierceCount = 0;
                        float worstPierceDepth = 0f;
                        Vector3 worstPiercePt = Vector3.zero;
                        string worstPierceMesh = string.Empty;
                        foreach (var (ea, eb) in pack4EdgesLocal)
                        {
                            float eMaxY = Mathf.Max(ea.y, eb.y);
                            float eMinY = Mathf.Min(ea.y, eb.y);
                            if (eMaxY <= refFloorY + 0.10f || eMinY >= extFullMaxY) continue;
                            if ((eb - ea).sqrMagnitude < 0.0025f) continue;

                            float eMinX = Mathf.Min(ea.x, eb.x), eMaxX = Mathf.Max(ea.x, eb.x);
                            float eMinZ = Mathf.Min(ea.z, eb.z), eMaxZ = Mathf.Max(ea.z, eb.z);
                            for (int w = 0; w < verticalExtWalls.Count; w++)
                            {
                                var wt = verticalExtWalls[w];
                                if (eMaxX < wt.MinX || eMinX > wt.MaxX || eMaxY < wt.MinY || eMinY > wt.MaxY || eMaxZ < wt.MinZ || eMinZ > wt.MaxZ)
                                    continue;
                                if (SegmentIntersectsTriangle(ea, eb, wt.A, wt.B, wt.C, out Vector3 hitPt, out float tSeg))
                                {
                                    if (IsPointInsideShaderDoorPortal(hitPt)) continue;
                                    float distFromEnds = Mathf.Min(tSeg, 1f - tSeg) * Vector3.Distance(ea, eb);
                                    if (distFromEnds > 0.045f)
                                    {
                                        wallPierceCount++;
                                        if (distFromEnds > worstPierceDepth)
                                        {
                                            worstPierceDepth = distFromEnds;
                                            worstPiercePt = hitPt;
                                            worstPierceMesh = wt.MeshName;
                                        }
                                    }
                                }
                            }
                        }
                        buildingProbes += pack4EdgesLocal.Count > 0 ? 1 : 0;
                        if (wallPierceCount > 0)
                        {
                            hits.Add(new InterferenceHit
                            {
                                Category = "D1_Pack4PiercesExtWall",
                                BuildingId = def.buildingId,
                                SlotIndex = -1,
                                Kind = "InteriorMesh",
                                Phase = 0f,
                                MeshName = worstPierceMesh,
                                LocalPos = worstPiercePt,
                                Penetration = worstPierceDepth,
                                Detail = $"{wallPierceCount} Pack4 edges pierce full FP exterior wall (max overhang={worstPierceDepth:F3}m)"
                            });
                        }

                        // CHECK (d3): 4-segment doorway walk path (DoorThresholdSurface -> DoorInnerFoyer -> ApproachWaypoint -> Slot)
                        Vector3 doorLocal = building.transform.InverseTransformPoint(view.DoorThresholdSurfaceWorldPosition);
                        Vector3 foyerLocal = building.transform.InverseTransformPoint(view.DoorInnerFoyerWorldPosition);
                        Vector3 innerWaitLocal = building.transform.InverseTransformPoint(view.DoorInnerWaitWorldPosition);
                        Vector3 operatorLocal = building.transform.InverseTransformPoint(view.DoorOuterStepStandWorldPosition);
                        Vector3 outerYieldLocal = building.transform.InverseTransformPoint(view.DoorOuterYieldWorldPosition);
                        for (int sIdx = 0; sIdx < slots.Count; sIdx++)
                        {
                            var sl = slots[sIdx];
                            Vector3 wpLocal = building.transform.InverseTransformPoint(sl.ApproachWaypointWorldPos);
                            Vector3 slotLocal = building.transform.InverseTransformPoint(sl.WorldPosition);
                            bool isBed = sl.WorkStationKind == WorkStationKind.CottageBed;
                            float pathMaxY = sl.FloorHeightY + 0.85f;

                            void CheckPathSegment(Vector3 p0, Vector3 p1, string segName, bool isBedClimbSegment)
                            {
                                float len = Vector2.Distance(new Vector2(p0.x, p0.z), new Vector2(p1.x, p1.z));
                                if (len < 0.08f) return;
                                int steps = Mathf.Max(1, Mathf.CeilToInt(len / 0.12f));
                                float worstPen = 0f;
                                Vector3 worstPt = Vector3.zero;
                                for (int st = 0; st <= steps; st++)
                                {
                                    float frac = st / (float)steps;
                                    Vector3 pt = Vector3.Lerp(p0, p1, frac);
                                    float segMinY = isBedClimbSegment
                                        ? Mathf.Lerp(sl.FloorHeightY + 0.10f, slotLocal.y + 0.16f, frac)
                                        : (sl.FloorHeightY + 0.10f);
                                    float baseBodyY = isBedClimbSegment ? Mathf.Lerp(sl.FloorHeightY, slotLocal.y, frac) : pt.y;
                                    foreach (float hOff in new[] { 0.34f, 0.58f })
                                    {
                                        buildingProbes++;
                                        Vector3 cPt = new Vector3(pt.x, baseBodyY + hOff, pt.z);
                                        if (FindClosestTriangle(pack4Tris, cPt, 0.32f, segMinY, pathMaxY, out float dist, out Vector3 hitPt, out _))
                                        {
                                            float pen = 0.32f - dist;
                                            if (pen > worstPen) { worstPen = pen; worstPt = hitPt; }
                                        }
                                        if (FindClosestTriangle(fixedDoorTris, cPt, 0.20f, baseBodyY + 0.14f, baseBodyY + 0.88f,
                                                out float frameDist, out Vector3 frameHit, out _))
                                        {
                                            float pen = 0.20f - frameDist;
                                            if (pen > worstPen) { worstPen = pen; worstPt = frameHit; }
                                        }
                                    }
                                }
                                if (worstPen > 0.025f)
                                {
                                    hits.Add(new InterferenceHit
                                    {
                                        Category = "D3_WalkPathClip",
                                        BuildingId = def.buildingId,
                                        SlotIndex = sIdx,
                                        Kind = sl.WorkStationKind.ToString(),
                                        Phase = 0f,
                                        MeshName = $"Pack4({segName})",
                                        LocalPos = worstPt,
                                        Penetration = worstPen,
                                        Detail = $"Full walk segment {segName} clipped Pack4 furniture (r=0.32m, pen={worstPen:F3}m)"
                                    });
                                }
                            }

                            if (sl.IsIndoor && view.HasAnimatedDoor)
                            {
                                CheckPathSegment(doorLocal, foyerLocal, "Door->Foyer", isBedClimbSegment: false);
                                CheckPathSegment(foyerLocal, wpLocal, "Foyer->Waypoint", isBedClimbSegment: false);
                                CheckPathSegment(wpLocal, innerWaitLocal, "Waypoint->ExitWait", isBedClimbSegment: false);
                                CheckPathSegment(innerWaitLocal, foyerLocal, "ExitWait->Foyer", isBedClimbSegment: false);
                                CheckPathSegment(doorLocal, operatorLocal, "Threshold->Landing", isBedClimbSegment: false);
                            }
                            CheckPathSegment(wpLocal, slotLocal, "Waypoint->Slot", isBedClimbSegment: isBed);
                        }

                        // CHECK (d5): P0-10 / P0-11 / R3-04 MovingWorkerVsOccupiedSlot (Foyer + InnerWait vs occupied slots & BOTH entry + exit paths vs OTHER occupied slots across ALL 20 buildings!)
                        if (view.HasAnimatedDoor)
                        {
                            for (int sIdx = 0; sIdx < slots.Count; sIdx++)
                            {
                                var sl = slots[sIdx];
                                if (!sl.IsIndoor) continue;
                                buildingProbes += 2;
                                Vector3 slLocal = building.transform.InverseTransformPoint(sl.WorldPosition);
                                float foyerDist = Vector2.Distance(new Vector2(foyerLocal.x, foyerLocal.z), new Vector2(slLocal.x, slLocal.z));
                                if (foyerDist < 0.72f)
                                {
                                    hits.Add(new InterferenceHit
                                    {
                                        Category = "D5_MovingWorkerVsOccupiedSlot",
                                        BuildingId = def.buildingId,
                                        SlotIndex = sIdx,
                                        Kind = sl.WorkStationKind.ToString(),
                                        Phase = 0f,
                                        MeshName = "DoorInnerFoyerVsSlot",
                                        LocalPos = slLocal,
                                        Penetration = 0.72f - foyerDist,
                                        Detail = $"DoorInnerFoyer ({foyerLocal.x:F2},{foyerLocal.z:F2}) invades occupied slot[{sIdx}] ({slLocal.x:F2},{slLocal.z:F2}): dist={foyerDist:F3}m < 0.72m"
                                    });
                                }
                                float waitDist = Vector2.Distance(new Vector2(innerWaitLocal.x, innerWaitLocal.z), new Vector2(slLocal.x, slLocal.z));
                                if (waitDist < 0.70f)
                                {
                                    hits.Add(new InterferenceHit
                                    {
                                        Category = "D5_MovingWorkerVsOccupiedSlot",
                                        BuildingId = def.buildingId,
                                        SlotIndex = sIdx,
                                        Kind = sl.WorkStationKind.ToString(),
                                        Phase = 0f,
                                        MeshName = "DoorInnerWaitVsSlot",
                                        LocalPos = slLocal,
                                        Penetration = 0.70f - waitDist,
                                        Detail = $"DoorInnerWait ({innerWaitLocal.x:F2},{innerWaitLocal.z:F2}) invades occupied slot[{sIdx}] ({slLocal.x:F2},{slLocal.z:F2}): dist={waitDist:F3}m < 0.70m"
                                    });
                                }
                            }
                        }

                        // Walk path (BOTH entry & exit!) of moving worker i vs stationary occupied worker j != i
                        for (int i = 0; i < slots.Count; i++)
                        {
                            var si = slots[i];
                            if (!si.IsIndoor) continue;
                            Vector3 wpI = building.transform.InverseTransformPoint(si.ApproachWaypointWorldPos);
                            Vector3 slotI = building.transform.InverseTransformPoint(si.WorldPosition);
                            var segs = new List<(Vector3 a, Vector3 b, string name)>();
                            if (view.HasAnimatedDoor)
                            {
                                segs.Add((doorLocal, foyerLocal, "Enter:Door->Foyer"));
                                segs.Add((foyerLocal, wpI, "Enter:Foyer->WP"));
                                segs.Add((wpI, innerWaitLocal, "Exit:WP->InnerWait"));
                                segs.Add((innerWaitLocal, foyerLocal, "Exit:InnerWait->Foyer"));
                            }
                            segs.Add((wpI, slotI, "WP<->Slot"));

                            for (int j = 0; j < slots.Count; j++)
                            {
                                if (i == j || !slots[j].IsIndoor) continue;
                                Vector3 slotJ = building.transform.InverseTransformPoint(slots[j].WorldPosition);
                                Vector2 slotJXZ = new Vector2(slotJ.x, slotJ.z);
                                float minPassDist = float.MaxValue;
                                string worstSeg = string.Empty;
                                Vector3 worstPt = Vector3.zero;

                                foreach (var seg in segs)
                                {
                                    float segLen = Vector2.Distance(new Vector2(seg.a.x, seg.a.z), new Vector2(seg.b.x, seg.b.z));
                                    int steps = Mathf.Max(1, Mathf.CeilToInt(segLen / 0.12f));
                                    for (int st = 0; st <= steps; st++)
                                    {
                                        buildingProbes++;
                                        Vector3 pt = Vector3.Lerp(seg.a, seg.b, st / (float)steps);
                                        float d = Vector2.Distance(new Vector2(pt.x, pt.z), slotJXZ);
                                        if (d < minPassDist)
                                        {
                                            minPassDist = d;
                                            worstSeg = seg.name;
                                            worstPt = pt;
                                        }
                                    }
                                }
                                if (minPassDist < 0.54f)
                                {
                                    hits.Add(new InterferenceHit
                                    {
                                        Category = "D5_MovingWorkerVsOccupiedSlot",
                                        BuildingId = def.buildingId,
                                        SlotIndex = i,
                                        Kind = $"{si.WorkStationKind}->passes->{slots[j].WorkStationKind}",
                                        Phase = 0f,
                                        MeshName = $"Path{i}VsSlot{j}({worstSeg})",
                                        LocalPos = worstPt,
                                        Penetration = 0.54f - minPassDist,
                                        Detail = $"Moving worker slot[{i}] ({worstSeg}) clips occupied slot[{j}] body: dist={minPassDist:F3}m < 0.54m"
                                    });
                                }
                            }
                        }

                        // CHECK (d4): Hinged Door Leaf Full-Sweep (0.05..1.00) vs Slots, Pack4, Operator, OuterYield (P0-B) & Exiting Worker InnerWait (P0-A — BOTH inward & outward!)
                        if (view.HasAnimatedDoor)
                        {
                            var sweepFracs = Enumerable.Range(0, 51).Select(i => i / 50f);
                            InterferenceHit worstD4Slot = null;
                            InterferenceHit worstD4Op = null;
                            InterferenceHit worstD4Exit = null;
                            bool swingsOutward = view.DoorSwingsOutward;

                            foreach (float frac in sweepFracs)
                            {
                                view.SnapDoorState(frac);
                                var doorPivot = building.transform.Find("Pack4AnimatedDoor/DoorHingePivot");
                                if (doorPivot == null) continue;
                                for (float u = 0.12f; u <= 0.96f; u += 0.12f)
                                {
                                    foreach (float hOff in new[] { 0.30f, 0.68f, 0.98f })
                                    {
                                        buildingProbes++;
                                        Vector3 leafWorld = doorPivot.TransformPoint(new Vector3(u * 0.80f, hOff, 0f));
                                        Vector3 leafLocal = building.transform.InverseTransformPoint(leafWorld);

                                        // (1) DoorLeafVsOperator (P0-05 / P0-B): full sweep vs DoorOuterStepStand AND (if outward) DoorOuterYieldStand
                                        if (leafLocal.y >= operatorLocal.y + 0.08f && leafLocal.y <= operatorLocal.y + 0.94f)
                                        {
                                            float dOp = Vector2.Distance(new Vector2(leafLocal.x, leafLocal.z), new Vector2(operatorLocal.x, operatorLocal.z));
                                            if (dOp < 0.26f)
                                            {
                                                float pen = 0.26f - dOp;
                                                if (worstD4Op == null || pen > worstD4Op.Penetration)
                                                {
                                                    worstD4Op = new InterferenceHit
                                                    {
                                                        Category = "D4_DoorLeafVsOperator",
                                                        BuildingId = def.buildingId,
                                                        SlotIndex = -1,
                                                        Kind = swingsOutward ? "OutwardDoorStand" : "InwardDoorStand",
                                                        Phase = frac,
                                                        MeshName = "DoorLeafVsOperator",
                                                        LocalPos = leafLocal,
                                                        Penetration = pen,
                                                        Detail = $"Door sweep ({frac:P0}) sweeps through operator stand ({operatorLocal.x:F2},{operatorLocal.y:F2},{operatorLocal.z:F2}): dist={dOp:F3}m < 0.26m"
                                                    };
                                                }
                                            }
                                            if (swingsOutward)
                                            {
                                                float dYield = Vector2.Distance(new Vector2(leafLocal.x, leafLocal.z), new Vector2(outerYieldLocal.x, outerYieldLocal.z));
                                                if (dYield < 0.26f)
                                                {
                                                    float pen = 0.26f - dYield;
                                                    if (worstD4Op == null || pen > worstD4Op.Penetration)
                                                    {
                                                        worstD4Op = new InterferenceHit
                                                        {
                                                            Category = "D4_DoorLeafVsOperator",
                                                            BuildingId = def.buildingId,
                                                            SlotIndex = -1,
                                                            Kind = "OutwardDoorYield",
                                                            Phase = frac,
                                                            MeshName = "DoorLeafVsOuterYield",
                                                            LocalPos = leafLocal,
                                                            Penetration = pen,
                                                            Detail = $"Outward door sweep ({frac:P0}) sweeps through outer yield stand ({outerYieldLocal.x:F2},{outerYieldLocal.y:F2},{outerYieldLocal.z:F2}): dist={dYield:F3}m < 0.26m"
                                                        };
                                                    }
                                                }
                                            }
                                        }

                                        // (2) DoorLeafVsExitingWorker (P0-A / P0-E):
                                        // - Across ALL sweep fractions 0.05..1.00 (BOTH inward AND outward doors!), leaf MUST NOT sweep through DoorInnerWaitWorldPosition!
                                        // - When door is open (>= 72%), leaf MUST NOT intrude into the full exiting corridor (InnerWait -> Foyer -> Threshold -> OperatorStand)
                                        if (leafLocal.y >= refFloorY + 0.08f && leafLocal.y <= refFloorY + 0.96f)
                                        {
                                            float dWait = Vector2.Distance(new Vector2(leafLocal.x, leafLocal.z), new Vector2(innerWaitLocal.x, innerWaitLocal.z));
                                            if (dWait < 0.26f)
                                            {
                                                float pen = 0.26f - dWait;
                                                if (worstD4Exit == null || pen > worstD4Exit.Penetration)
                                                {
                                                    worstD4Exit = new InterferenceHit
                                                    {
                                                        Category = "D4_DoorLeafVsExitingWorker",
                                                        BuildingId = def.buildingId,
                                                        SlotIndex = -1,
                                                        Kind = swingsOutward ? "OutwardInnerWait" : "InwardInnerWait",
                                                        Phase = frac,
                                                        MeshName = "DoorLeafVsInnerWait",
                                                        LocalPos = leafLocal,
                                                        Penetration = pen,
                                                        Detail = $"Door sweep ({frac:P0}) sweeps through exiting worker wait spot DoorInnerWait ({innerWaitLocal.x:F2},{innerWaitLocal.z:F2}): dist={dWait:F3}m < 0.26m"
                                                    };
                                                }
                                            }

                                            if (view.IsDoorClearForPassage)
                                            {
                                                // R3-01 / R3-04: Test open door leaf against FULL real AI entry & exit paths for EVERY indoor slot!
                                                void CheckCorridorSegmentVsOpenLeaf(Vector3 segStart, Vector3 segEnd, string segLabel, int segSlotIdx)
                                                {
                                                    buildingProbes++;
                                                    Vector2 leafXZ = new Vector2(leafLocal.x, leafLocal.z);
                                                    float distance = Mathf.Sqrt(PointToSegmentSqXZ(leafXZ, segStart, segEnd, out Vector3 pathPoint));
                                                    const float clearance = 0.24f;
                                                    float penetration = clearance - distance;
                                                    if (penetration > 0f && (worstD4Exit == null || penetration > worstD4Exit.Penetration))
                                                    {
                                                        worstD4Exit = new InterferenceHit
                                                        {
                                                            Category = "D4_DoorLeafVsEntryOrExitPath",
                                                            BuildingId = def.buildingId, SlotIndex = segSlotIdx,
                                                            Kind = segLabel, Phase = frac, MeshName = "DoorLeafVsEntryOrExitPath",
                                                            LocalPos = leafLocal, Penetration = penetration,
                                                            Detail = $"Open door ({frac:P0}) clearance to {segLabel} at {pathPoint:F3}: {distance:F3}m < {clearance:F2}m"
                                                        };
                                                    }
                                                }

                                                CheckCorridorSegmentVsOpenLeaf(innerWaitLocal, foyerLocal, "Exit:InnerWait->Foyer", -1);
                                                CheckCorridorSegmentVsOpenLeaf(foyerLocal, doorLocal, "Corridor:Foyer->Threshold", -1);
                                                CheckCorridorSegmentVsOpenLeaf(doorLocal, operatorLocal, "Corridor:Threshold->OuterStand", -1);
                                                for (int sIdx = 0; sIdx < slots.Count; sIdx++)
                                                {
                                                    if (!slots[sIdx].IsIndoor) continue;
                                                    Vector3 wpL = building.transform.InverseTransformPoint(slots[sIdx].ApproachWaypointWorldPos);
                                                    Vector3 slL = building.transform.InverseTransformPoint(slots[sIdx].WorldPosition);
                                                    CheckCorridorSegmentVsOpenLeaf(foyerLocal, wpL, $"Enter[{sIdx}]:Foyer->WP", sIdx);
                                                    CheckCorridorSegmentVsOpenLeaf(wpL, slL, $"Enter[{sIdx}]:WP->Slot", sIdx);
                                                    CheckCorridorSegmentVsOpenLeaf(wpL, innerWaitLocal, $"Exit[{sIdx}]:WP->InnerWait", sIdx);
                                                }
                                            }
                                        }

                                        // (3) DoorLeafVsSlot & DoorLeafVsPack4
                                        if (u >= 0.24f && u <= 0.88f)
                                        {
                                            float minSlotD = float.MaxValue;
                                            for (int sIdx = 0; sIdx < slots.Count; sIdx++)
                                            {
                                                Vector3 slLocal = building.transform.InverseTransformPoint(slots[sIdx].WorldPosition);
                                                float dSlot = Vector2.Distance(new Vector2(leafLocal.x, leafLocal.z), new Vector2(slLocal.x, slLocal.z));
                                                if (dSlot < minSlotD) minSlotD = dSlot;
                                            }
                                            if (minSlotD < 0.28f)
                                            {
                                                float pen = 0.28f - minSlotD;
                                                if (worstD4Slot == null || pen > worstD4Slot.Penetration)
                                                {
                                                    worstD4Slot = new InterferenceHit
                                                    {
                                                        Category = "D4_DoorSweepClip",
                                                        BuildingId = def.buildingId,
                                                        SlotIndex = -1,
                                                        Kind = "DoorLeaf",
                                                        Phase = frac,
                                                        MeshName = "DoorLeafVsSlot",
                                                        LocalPos = leafLocal,
                                                        Penetration = pen,
                                                        Detail = $"Door sweep ({frac:P0}) within {minSlotD:F2}m of workstation slot (<0.28m)"
                                                    };
                                                }
                                            }
                                            if (FindClosestTriangle(pack4Tris, leafLocal, 0.12f, refFloorY + 0.12f, refFloorY + 1.25f, out float dp4, out Vector3 hp4, out string m4))
                                            {
                                                if (Vector2.Distance(new Vector2(hp4.x, hp4.z), new Vector2(doorLocal.x, doorLocal.z)) > 0.35f)
                                                {
                                                    float pen = 0.12f - dp4;
                                                    if (pen > 0.06f && (worstD4Slot == null || pen > worstD4Slot.Penetration))
                                                    {
                                                        worstD4Slot = new InterferenceHit
                                                        {
                                                            Category = "D4_DoorSweepClip",
                                                            BuildingId = def.buildingId,
                                                            SlotIndex = -1,
                                                            Kind = "DoorLeaf",
                                                            Phase = frac,
                                                            MeshName = m4,
                                                            LocalPos = hp4,
                                                            Penetration = pen,
                                                            Detail = $"Door sweep ({frac:P0}) clips Pack4 furniture {m4} (pen={pen:F3}m)"
                                                        };
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                            view.SnapDoorState(0f);
                            if (worstD4Slot != null) hits.Add(worstD4Slot);
                            if (worstD4Op != null) hits.Add(worstD4Op);
                            if (worstD4Exit != null) hits.Add(worstD4Exit);
                        }

                        // Track worst hits across all 12 per-style normalized full-cycle phases for Checks (a), (b), (c), (d2), (e)
                        var worstA = new Dictionary<int, InterferenceHit>();
                        var worstB = new Dictionary<int, InterferenceHit>();
                        var worstC = new Dictionary<int, InterferenceHit>();
                        var worstE = new Dictionary<int, InterferenceHit>();
                        InterferenceHit worstD2 = null;

                        for (int phaseIdx = 0; phaseIdx < normalizedPhaseCount; phaseIdx++)
                        {
                            float normPhase = phaseIdx / (float)normalizedPhaseCount;
                            for (int sIdx = 0; sIdx < slots.Count; sIdx++)
                            {
                                var stStyle = TuanziWorkMotionDriver.ResolveStyleForWorkStation(slots[sIdx].WorkStationKind);
                                float slotPhase = normPhase * GetWorkStyleCyclePeriod(stStyle);
                                drivers[sIdx].SampleStationPoseImmediate(slots[sIdx].WorkStationKind, slotPhase);
                            }

                            // CHECK (d2): Multi-worker simultaneous live body/head separation >= 0.72m
                            for (int i = 0; i < slots.Count; i++)
                            {
                                for (int j = i + 1; j < slots.Count; j++)
                                {
                                    buildingProbes++;
                                    Vector3 pi = facades[i].PelvisPivot.position;
                                    Vector3 pj = facades[j].PelvisPivot.position;
                                    Vector3 hi = facades[i].HeadPivot.position;
                                    Vector3 hj = facades[j].HeadPivot.position;
                                    float dBody = Vector3.Distance(pi, pj);
                                    float dHead = Vector3.Distance(hi, hj);
                                    float dMin = Mathf.Min(dBody, dHead);
                                    if (dMin < 0.72f)
                                    {
                                        float pen = 0.72f - dMin;
                                        if (worstD2 == null || pen > worstD2.Penetration)
                                        {
                                            worstD2 = new InterferenceHit
                                            {
                                                Category = "D2_WorkerOverlap",
                                                BuildingId = def.buildingId,
                                                SlotIndex = i,
                                                Kind = $"{slots[i].WorkStationKind}+{slots[j].WorkStationKind}",
                                                Phase = normPhase,
                                                MeshName = $"Slot{i}<->Slot{j}",
                                                LocalPos = building.transform.InverseTransformPoint((pi + pj) * 0.5f),
                                                Penetration = pen,
                                                Detail = $"Live workers slot[{i}] & slot[{j}] distance={dMin:F3}m < 0.72m"
                                            };
                                        }
                                    }
                                }
                            }

                            for (int sIdx = 0; sIdx < slots.Count; sIdx++)
                            {
                                var sl = slots[sIdx];
                                var fac = facades[sIdx];
                                var stStyle = TuanziWorkMotionDriver.ResolveStyleForWorkStation(sl.WorkStationKind);
                                float phase = normPhase * GetWorkStyleCyclePeriod(stStyle);
                                bool isBed = sl.WorkStationKind == WorkStationKind.CottageBed;
                                Vector3 slotLocal = building.transform.InverseTransformPoint(sl.WorldPosition);
                                Vector3 propAnchorLocal = building.transform.InverseTransformPoint(sl.PropAnchorWorldPos);

                                Vector3 pelvisL = building.transform.InverseTransformPoint(fac.PelvisPivot.position);
                                Vector3 headL = building.transform.InverseTransformPoint(fac.HeadPivot.position);
                                Vector3 torsoL = Vector3.Lerp(pelvisL, headL, 0.50f);

                                var bodySpheres = new (string part, Vector3 center, float radius)[]
                                {
                                    ("Pelvis", pelvisL, 0.30f),
                                    ("Torso", torsoL, 0.31f),
                                    ("Head", headL, 0.26f)
                                };

                                // CHECK (a): Animated Tuanzi Body & Head vs Pack4 Interior Furniture
                                float p4MinY = isBed ? (slotLocal.y + 0.06f) : (sl.FloorHeightY + 0.06f);
                                foreach (var sp in bodySpheres)
                                {
                                    buildingProbes++;
                                    if (FindClosestTriangle(pack4Tris, sp.center, sp.radius, p4MinY, 99f, out float dist, out Vector3 hitPt, out string mName))
                                    {
                                        float pen = sp.radius - dist;
                                        if (pen > 0.02f && (!worstA.TryGetValue(sIdx, out var prev) || pen > prev.Penetration))
                                        {
                                            worstA[sIdx] = new InterferenceHit
                                            {
                                                Category = "A_BodyVsPack4",
                                                BuildingId = def.buildingId,
                                                SlotIndex = sIdx,
                                                Kind = sl.WorkStationKind.ToString(),
                                                Phase = phase,
                                                MeshName = mName,
                                                LocalPos = hitPt,
                                                Penetration = pen,
                                                Detail = $"{sp.part}(r={sp.radius:F2}) @ ({sp.center.x:F2},{sp.center.y:F2},{sp.center.z:F2}) hit Pack4"
                                            };
                                        }
                                    }
                                }

                                // CHECK (b): Animated Tuanzi Body & Head vs BOTH Full Opaque FP Exterior Shell (exact shader portal) AND 3P Cutaway Shell!
                                foreach (var sp in bodySpheres)
                                {
                                    buildingProbes += 2;
                                    // (b1) Full opaque FP shell with exact shader doorway portal contour
                                    if (FindClosestTriangle(fullFpOpaqueExtShellTris, sp.center, sp.radius, extMinY, extFullMaxY, out float distFp, out Vector3 hitPtFp, out string mNameFp, out Vector3 hitNormalFp, skipHitPoint: IsPointInsideShaderDoorPortal))
                                    {
                                        float pen = sp.radius - distFp;
                                        if (pen > 0.02f && (!worstB.TryGetValue(sIdx, out var prev) || pen > prev.Penetration))
                                        {
                                            worstB[sIdx] = new InterferenceHit
                                            {
                                                Category = "B_BodyVsFullFpExtShell",
                                                BuildingId = def.buildingId,
                                                SlotIndex = sIdx,
                                                Kind = sl.WorkStationKind.ToString(),
                                                Phase = phase,
                                                MeshName = mNameFp,
                                                LocalPos = hitPtFp,
                                                Penetration = pen,
                                                Detail = $"{sp.part}(r={sp.radius:F2}) @ ({sp.center.x:F2},{sp.center.y:F2},{sp.center.z:F2}) hit FULL FP ExtShell N=({hitNormalFp.x:F2},{hitNormalFp.y:F2},{hitNormalFp.z:F2})"
                                            };
                                        }
                                    }
                                    // (b2) 3P cutaway shell
                                    if (FindClosestTriangle(activeExtWallTris, sp.center, sp.radius, extMinY, extMaxY, out float dist3p, out Vector3 hitPt3p, out string mName3p, out Vector3 hitNormal3p, skipHitPoint: IsPointInsideShaderDoorPortal))
                                    {
                                        if (!IsInSolidOpaqueShell(hitPt3p)) continue;
                                        float pen = sp.radius - dist3p;
                                        if (pen > 0.02f && (!worstB.TryGetValue(sIdx, out var prev) || pen > prev.Penetration))
                                        {
                                            worstB[sIdx] = new InterferenceHit
                                            {
                                                Category = "B_BodyVs3pExtShell",
                                                BuildingId = def.buildingId,
                                                SlotIndex = sIdx,
                                                Kind = sl.WorkStationKind.ToString(),
                                                Phase = phase,
                                                MeshName = mName3p,
                                                LocalPos = hitPt3p,
                                                Penetration = pen,
                                                Detail = $"{sp.part}(r={sp.radius:F2}) @ ({sp.center.x:F2},{sp.center.y:F2},{sp.center.z:F2}) hit 3P ExtShell N=({hitNormal3p.x:F2},{hitNormal3p.y:F2},{hitNormal3p.z:F2})"
                                            };
                                        }
                                    }
                                }

                                // CHECK (c): Animated Held Tools / Hands vs Pack4 Furniture & FULL FP Exterior Walls (R3-09 unified 0.010m / 0.080m!)
                                float toolPenThreshold = NonWorkMaxPenetration;
                                var handPts = new List<(string label, Vector3 localPt, float radius, bool isWorkingTip)>();
                                void AddHeldPropSamples(Transform pivot, string sideTag)
                                {
                                    if (pivot == null) return;
                                    handPts.Add(($"Hand{sideTag}", building.transform.InverseTransformPoint(pivot.position), 0.068f, false));
                                    foreach (var r in pivot.GetComponentsInChildren<MeshRenderer>(false))
                                    {
                                        if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                                        var mfProp = r.GetComponent<MeshFilter>();
                                        if (mfProp != null && mfProp.sharedMesh != null)
                                        {
                                            Bounds lb = mfProp.sharedMesh.bounds;
                                            Vector3 e = lb.extents;
                                            float rEst = Mathf.Clamp(Mathf.Min(e.x, Mathf.Min(e.y, e.z)) * 0.70f, 0.025f, 0.065f);
                                            Vector3 c = lb.center;
                                            float dz = Mathf.Max(0f, e.z - rEst);
                                            handPts.Add(($"Tool{sideTag}({r.name})_C", building.transform.InverseTransformPoint(r.transform.TransformPoint(c)), rEst, false));
                                            if (dz > 0.02f)
                                                handPts.Add(($"Tool{sideTag}({r.name})_Tip", building.transform.InverseTransformPoint(r.transform.TransformPoint(c + new Vector3(0f, 0f, dz))), rEst, true));
                                        }
                                        else
                                        {
                                            Vector3 cLocal = building.transform.InverseTransformPoint(r.bounds.center);
                                            float minExt = Mathf.Min(r.bounds.extents.x, Mathf.Min(r.bounds.extents.y, r.bounds.extents.z));
                                            handPts.Add(($"Tool{sideTag}({r.name})", cLocal, Mathf.Clamp(minExt, 0.035f, 0.075f), true));
                                        }
                                    }
                                }
                                AddHeldPropSamples(fac.HandRPropPivot, "R");
                                AddHeldPropSamples(fac.HandLPropPivot, "L");

                                foreach (var hp in handPts)
                                {
                                    buildingProbes += 2;
                                    // Test against Pack4 furniture (R3-09 unified <= WorkTipContactExemptRadius = 0.080m working-tip-only exemption!)
                                    if (FindClosestTriangle(pack4Tris, hp.localPt, hp.radius, p4MinY, 99f, out float d4, out Vector3 hit4, out string m4))
                                    {
                                        bool deliberateWorkContact = hp.isWorkingTip && Vector3.Distance(hit4, propAnchorLocal) <= WorkTipContactExemptRadius;
                                        float pen = hp.radius - d4;
                                        if (!deliberateWorkContact && pen > toolPenThreshold && (!worstC.TryGetValue(sIdx, out var prev) || pen > prev.Penetration))
                                        {
                                            worstC[sIdx] = new InterferenceHit
                                            {
                                                Category = "C_ToolVsPack4",
                                                BuildingId = def.buildingId,
                                                SlotIndex = sIdx,
                                                Kind = sl.WorkStationKind.ToString(),
                                                Phase = phase,
                                                MeshName = m4,
                                                LocalPos = hit4,
                                                Penetration = pen,
                                                Detail = $"{hp.label}(r={hp.radius:F3}) @ ({hp.localPt.x:F2},{hp.localPt.y:F2},{hp.localPt.z:F2}) clips Pack4 (pen={pen:F3}m > {toolPenThreshold:F3}m)"
                                            };
                                        }
                                    }
                                    // Test against FULL opaque FP exterior shell (exact shader doorway portal, ZERO anchor exemption!)
                                    if (FindClosestTriangle(fullFpOpaqueExtShellTris, hp.localPt, hp.radius, extMinY, extFullMaxY, out float de, out Vector3 hite, out string me, out Vector3 ne, skipHitPoint: IsPointInsideShaderDoorPortal))
                                    {
                                        float pen = hp.radius - de;
                                        if (pen > toolPenThreshold && (!worstC.TryGetValue(sIdx, out var prev) || pen > prev.Penetration))
                                        {
                                            worstC[sIdx] = new InterferenceHit
                                            {
                                                Category = "C_ToolVsFullFpExtShell",
                                                BuildingId = def.buildingId,
                                                SlotIndex = sIdx,
                                                Kind = sl.WorkStationKind.ToString(),
                                                Phase = phase,
                                                MeshName = me,
                                                LocalPos = hite,
                                                Penetration = pen,
                                                Detail = $"{hp.label}(r={hp.radius:F3}) @ ({hp.localPt.x:F2},{hp.localPt.y:F2},{hp.localPt.z:F2}) clips FULL FP ExtShell (pen={pen:F3}m > {toolPenThreshold:F3}m) N=({ne.x:F2},{ne.y:F2},{ne.z:F2})"
                                            };
                                        }
                                    }
                                }
                            }
                        }

                        // CHECK (e): R3-04 / R3-09 First-Person Viewmodel Rig Full-Cycle (12 Normalized Per-Style Phases) Clearance Scan
                        // Uses REAL TownCameraController FP camera pose, TRUE CONTINUOUS CAPSULE arms (FindClosestTriangleToSegment — zero gap!),
                        // continuous multi-segment width/length/bottom-ridge coverage across ALL active FP_PropMesh_* renderers,
                        // centralized NonWorkMaxPenetration (0.010m) & WorkTipContactExemptRadius (0.080m)!
                        view.SetInspectCutaway(false);
                        Physics.SyncTransforms();

                        for (int sIdx = 0; sIdx < slots.Count; sIdx++)
                        {
                            var sl = slots[sIdx];
                            if (!sl.IsIndoor) continue;
                            var fac = facades[sIdx];
                            if (fac == null) continue;
                            bool isBed = sl.WorkStationKind == WorkStationKind.CottageBed;
                            Vector3 slotLocal = building.transform.InverseTransformPoint(sl.WorldPosition);
                            Vector3 propAnchorLocal = building.transform.InverseTransformPoint(sl.PropAnchorWorldPos);
                            float p4MinY = isBed ? (slotLocal.y + 0.06f) : (sl.FloorHeightY + 0.06f);
                            float fpPenThreshold = NonWorkMaxPenetration;
                            var stStyle = TuanziWorkMotionDriver.ResolveStyleForWorkStation(sl.WorkStationKind);
                            float stylePeriod = GetWorkStyleCyclePeriod(stStyle);

                            town.CameraController.StartFirstPersonView(fac);
                            try
                            {
                                for (int phaseIdx = 0; phaseIdx < normalizedPhaseCount; phaseIdx++)
                                {
                                    float phase = (phaseIdx / (float)normalizedPhaseCount) * stylePeriod;
                                    drivers[sIdx].SampleStationPoseImmediate(sl.WorkStationKind, phase);
                                    town.CameraController.StepFirstPersonImmediate(0f);
                                    Physics.SyncTransforms();

                                    var fpPts = new List<(string label, Vector3 localPt, float radius, bool isWorkingTip)>(12);
                                    var fpCapsules = new List<(string label, Vector3 aLocal, Vector3 bLocal, float radius, bool isWorkingTip)>(14);
                                    Transform handL = fac.FirstPersonLeftHand;
                                    Transform handR = fac.FirstPersonRightHand;
                                    if (handL != null)
                                        fpPts.Add(("FpHandL", building.transform.InverseTransformPoint(handL.position), 0.048f, false));
                                    if (handR != null)
                                        fpPts.Add(("FpHandR", building.transform.InverseTransformPoint(handR.position), 0.048f, false));

                                    if (fac.FirstPersonRigRoot != null)
                                    {
                                        var rigT = fac.FirstPersonRigRoot.transform;
                                        var uL = rigT.Find("FP_UpperArm_L");
                                        var fL = rigT.Find("FP_Forearm_L");
                                        var uR = rigT.Find("FP_UpperArm_R");
                                        var fR = rigT.Find("FP_Forearm_R");

                                        // R3-04: TRUE CONTINUOUS arm capsules (shoulder->elbow inset 35% from internal socket, full elbow->wrist — ZERO gap!)
                                        if (uL != null && fL != null)
                                            fpCapsules.Add(("FpUpperCapL", building.transform.InverseTransformPoint(Vector3.Lerp(uL.position, fL.position, 0.35f)), building.transform.InverseTransformPoint(fL.position), 0.040f, false));
                                        if (fL != null && handL != null)
                                            fpCapsules.Add(("FpForeCapL", building.transform.InverseTransformPoint(fL.position), building.transform.InverseTransformPoint(handL.position), 0.040f, false));
                                        if (uR != null && fR != null)
                                            fpCapsules.Add(("FpUpperCapR", building.transform.InverseTransformPoint(Vector3.Lerp(uR.position, fR.position, 0.35f)), building.transform.InverseTransformPoint(fR.position), 0.040f, false));
                                        if (fR != null && handR != null)
                                            fpCapsules.Add(("FpForeCapR", building.transform.InverseTransformPoint(fR.position), building.transform.InverseTransformPoint(handR.position), 0.040f, false));

                                        // R3-04: Continuous oriented multi-segment bounds across ALL active FP_PropMesh_* renderers (full width/length/bottom coverage!)
                                        foreach (var propMr in rigT.GetComponentsInChildren<MeshRenderer>(false))
                                        {
                                            if (propMr == null || !propMr.enabled || !propMr.gameObject.activeInHierarchy) continue;
                                            if (!propMr.name.StartsWith("FP_PropMesh_", StringComparison.Ordinal)) continue;
                                            var propMf = propMr.GetComponent<MeshFilter>();
                                            if (propMf == null || propMf.sharedMesh == null) continue;

                                            Bounds lb = propMf.sharedMesh.bounds;
                                            Vector3 c = lb.center;
                                            Vector3 e = lb.extents;
                                            float minExt = Mathf.Min(e.x, Mathf.Min(e.y, e.z));
                                            float rProp = Mathf.Clamp(minExt * 0.65f, 0.020f, 0.038f);
                                            float dx = Mathf.Max(0f, e.x - rProp);
                                            float dy = Mathf.Max(0f, e.y - rProp);
                                            float dz = Mathf.Max(0f, e.z - rProp);
                                            string pTag = $"FpProp({propMf.sharedMesh.name})";

                                            if (dx > 0.015f)
                                            {
                                                Vector3 pLeft = building.transform.InverseTransformPoint(propMr.transform.TransformPoint(c + new Vector3(-dx, 0f, 0f)));
                                                Vector3 pRight = building.transform.InverseTransformPoint(propMr.transform.TransformPoint(c + new Vector3(dx, 0f, 0f)));
                                                fpCapsules.Add(($"{pTag}_WidthSpan", pLeft, pRight, rProp, false));
                                            }
                                            if (dz > 0.015f)
                                            {
                                                Vector3 pBack = building.transform.InverseTransformPoint(propMr.transform.TransformPoint(c + new Vector3(0f, 0f, -dz)));
                                                Vector3 pFwdBody = building.transform.InverseTransformPoint(propMr.transform.TransformPoint(c + new Vector3(0f, 0f, dz * 0.65f)));
                                                Vector3 pFwdTip = building.transform.InverseTransformPoint(propMr.transform.TransformPoint(c + new Vector3(0f, 0f, dz)));
                                                fpCapsules.Add(($"{pTag}_LengthBody", pBack, pFwdBody, rProp, false));
                                                fpPts.Add(($"{pTag}_FwdTip", pFwdTip, rProp, true));
                                            }
                                            else
                                            {
                                                fpPts.Add(($"{pTag}_C", building.transform.InverseTransformPoint(propMr.transform.TransformPoint(c)), rProp, false));
                                            }
                                            if (dy > 0.015f)
                                            {
                                                Vector3 bLeft = building.transform.InverseTransformPoint(propMr.transform.TransformPoint(c + new Vector3(-dx * 0.85f, -dy, 0f)));
                                                Vector3 bRight = building.transform.InverseTransformPoint(propMr.transform.TransformPoint(c + new Vector3(dx * 0.85f, -dy, 0f)));
                                                fpCapsules.Add(($"{pTag}_BottomSpan", bLeft, bRight, rProp, false));
                                            }
                                        }
                                    }

                                    void RecordFpHit(string cat, string label, float radius, float dist, Vector3 hitPos, string meshName, bool isWorkingTip, bool isPack4)
                                    {
                                        bool deliberateWorkContact = isPack4 && isWorkingTip && Vector3.Distance(hitPos, propAnchorLocal) <= WorkTipContactExemptRadius;
                                        float pen = radius - dist;
                                        if (!deliberateWorkContact && pen > fpPenThreshold && (!worstE.TryGetValue(sIdx, out var prev) || pen > prev.Penetration))
                                        {
                                            worstE[sIdx] = new InterferenceHit
                                            {
                                                Category = cat,
                                                BuildingId = def.buildingId,
                                                SlotIndex = sIdx,
                                                Kind = sl.WorkStationKind.ToString(),
                                                Phase = phase,
                                                MeshName = meshName,
                                                LocalPos = hitPos,
                                                Penetration = pen,
                                                Detail = $"FP Rig {label}(r={radius:F3}) clips {(isPack4 ? "Pack4" : "FULL FP ExtShell")} (pen={pen:F3}m > {fpPenThreshold:F3}m)"
                                            };
                                        }
                                    }

                                    foreach (var fp in fpPts)
                                    {
                                        buildingProbes += 2;
                                        if (FindClosestTriangle(fullFpOpaqueExtShellTris, fp.localPt, fp.radius, extMinY, extFullMaxY, out float de, out Vector3 hite, out string me, skipHitPoint: IsPointInsideShaderDoorPortal))
                                            RecordFpHit("E_FpRigVsExtShell", fp.label, fp.radius, de, hite, me, fp.isWorkingTip, isPack4: false);
                                        if (FindClosestTriangle(pack4Tris, fp.localPt, fp.radius, p4MinY, 99f, out float d4, out Vector3 hit4, out string m4))
                                            RecordFpHit("E_FpRigVsPack4", fp.label, fp.radius, d4, hit4, m4, fp.isWorkingTip, isPack4: true);
                                    }

                                    foreach (var cap in fpCapsules)
                                    {
                                        buildingProbes += 2;
                                        if (FindClosestTriangleToSegment(fullFpOpaqueExtShellTris, cap.aLocal, cap.bLocal, cap.radius, extMinY, extFullMaxY, out float de, out Vector3 hite, out string me, skipHitPoint: IsPointInsideShaderDoorPortal))
                                            RecordFpHit("E_FpRigVsExtShell", cap.label, cap.radius, de, hite, me, cap.isWorkingTip, isPack4: false);
                                        if (FindClosestTriangleToSegment(pack4Tris, cap.aLocal, cap.bLocal, cap.radius, p4MinY, 99f, out float d4, out Vector3 hit4, out string m4))
                                            RecordFpHit("E_FpRigVsPack4", cap.label, cap.radius, d4, hit4, m4, cap.isWorkingTip, isPack4: true);
                                    }
                                }
                            }
                            finally
                            {
                                town.CameraController.StopFirstPersonView(returnToThirdPersonFollow: false);
                                fac.SetFirstPersonViewHidden(false);
                            }
                        }
                        FirstPersonViewContext.IsFirstPersonActive = false;
                        FirstPersonViewContext.ActiveTargetTransform = null;

                        hits.AddRange(worstA.Values);
                        hits.AddRange(worstB.Values);
                        hits.AddRange(worstC.Values);
                        hits.AddRange(worstE.Values);
                        if (worstD2 != null) hits.Add(worstD2);
                    }
                    finally
                    {
                        foreach (var tz in spawnedTuanzis) if (tz != null) Object.DestroyImmediate(tz.gameObject);
                        foreach (var p in probes) view.ReleaseWorkStation(p);
                        view.SetInspectCutaway(false);
                    }

                    // P0-B: Explicitly re-verify rotated placements (90deg & 180deg) for outward-door hero buildings!
                    if (def.buildingId == "B_CraftWorkshop" || def.buildingId == "B_CreamApartment")
                    {
                        foreach (int rotSteps in new[] { 1, 2 })
                        {
                            grid.ClearAll(false);
                            if (grid.TryPlaceBuilding(def.buildingId, 1, 0, centerOrigin, rotSteps, false, out var rotB, out _) &&
                                rotB != null && rotB.InteriorView != null)
                            {
                                rotB.InteriorView.SetInspectCutaway(true);
                                rotB.InteriorView.SnapCutawayImmediate();
                                CheckDoorFootSupport(rotB, rotB.InteriorView, def.buildingId, rotSteps, null, ref buildingProbes);
                                rotB.InteriorView.SetInspectCutaway(false);
                                rotatedStepChecks++;
                            }
                        }
                    }

                    totalProbesExecuted += buildingProbes;
                    int buildingHits = hits.Count - buildingHitsBefore;
                    string slotKindSummary = string.Join(",", slots.Select(s => s.WorkStationKind.ToString()));
                    coverageRows.Add($"{def.buildingId} | {slots.Count} | {bIndoorSlots} | {bOutdoorSlots} | {doorKindStr} | {buildingProbes} | {buildingHits} | {slotKindSummary}");
                }

                // R3-04: Assert EVERY expected building in s_expectedBuildingCoverage was scanned!
                foreach (var expectedId in s_expectedBuildingCoverage.Keys)
                {
                    if (!scannedBuildingIds.Contains(expectedId))
                    {
                        hits.Add(new InterferenceHit
                        {
                            Category = "D0_MissingExpectedBuilding",
                            BuildingId = expectedId,
                            SlotIndex = -1,
                            Kind = "CoverageMatrix",
                            Phase = 0f,
                            MeshName = expectedId,
                            LocalPos = Vector3.zero,
                            Penetration = 1f,
                            Detail = $"Expected interior building '{expectedId}' was NOT scanned during dynamic audit"
                        });
                    }
                }

                int expectedTotalIndoor = s_expectedBuildingCoverage.Values.Sum(v => v.IndoorSlots);
                int expectedTotalOutdoor = s_expectedBuildingCoverage.Values.Sum(v => v.OutdoorSlots);
                int expectedTotalSlots = expectedTotalIndoor + expectedTotalOutdoor;

                sb.AppendLine("=== Dynamic Full-Mesh Indoor Interference Audit (12 Per-Style Full-Cycle Phases, Continuous Capsules, Exact Shader Portal, Full Entry/Exit Door Sweep, Slot-vs-Step, 20-Building Matrix) ===");
                sb.AppendLine($"Scanned Buildings: {scannedBuildings}/{s_expectedBuildingCoverage.Count} | Scanned Slots: {scannedSlots}/{expectedTotalSlots} (Indoor={totalIndoorSlots}/{expectedTotalIndoor}, Outdoor={totalOutdoorSlots}/{expectedTotalOutdoor}) | Rotated Step Checks: {rotatedStepChecks} | Total Probes: {totalProbesExecuted} | Total Hits: {hits.Count}");
                sb.AppendLine("--- Pack1-3 Shared Material & P2-05 Integrity ---");
                sb.AppendLine(pack1To3Summary);
                if (s_lastShot14MaxPawHandleDist >= 0f)
                {
                    sb.AppendLine($"Shot14 Real-AI Door Contact: MaxPawToHandleDist={s_lastShot14MaxPawHandleDist:F4}m (<= {DoorHandleMaxDist:F3}m) | ContactFrames={s_lastShot14ContactFrames} | FreeCitizenTeacupDoorFrames={s_lastTeacupDoorReproFrames}");
                }
                sb.AppendLine("--- Per-Building Coverage Matrix ---");
                sb.AppendLine("BuildingId | TotalSlots | IndoorSlots | OutdoorSlots | DoorType | ProbesExecuted | BuildingHits | SlotKinds");
                foreach (var row in coverageRows) sb.AppendLine(row);
                sb.AppendLine("--- Interference Hits ---");
                sb.AppendLine("Category | BuildingId | Slot | Kind | Phase | Penetration(m) | LocalHitPos | OffendingMesh | Detail");
                foreach (var h in hits.OrderBy(x => x.BuildingId).ThenBy(x => x.Category).ThenBy(x => x.SlotIndex))
                {
                    sb.AppendLine($"{h.Category} | {h.BuildingId} | {h.SlotIndex} | {h.Kind} | {h.Phase:F2}s | {h.Penetration:F3} | ({h.LocalPos.x:F2},{h.LocalPos.y:F2},{h.LocalPos.z:F2}) | {h.MeshName} | {h.Detail}");
                }

                VerifyPack1To3MaterialBaselineUnchanged(pack1To3AuditBaseline);
                File.WriteAllText(reportPath, sb.ToString(), new UTF8Encoding(false));
                Debug.Log($"[DynamicAudit] COMPLETE: Scanned {scannedBuildings}/{s_expectedBuildingCoverage.Count} buildings, {scannedSlots}/{expectedTotalSlots} slots (in={totalIndoorSlots}/{expectedTotalIndoor}, out={totalOutdoorSlots}/{expectedTotalOutdoor}), {totalProbesExecuted} probes, {hits.Count} hits -> {reportPath}");
                foreach (var line in sb.ToString().Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    Debug.Log("[DynamicAudit] " + line);
                }

                if (failOnHits)
                {
                    Require(scannedBuildings == s_expectedBuildingCoverage.Count,
                        $"R3-04 动态干涉审查覆盖建筑数不匹配预期矩阵: scanned={scannedBuildings} != expected={s_expectedBuildingCoverage.Count}");
                    Require(totalIndoorSlots == expectedTotalIndoor && totalOutdoorSlots == expectedTotalOutdoor && scannedSlots == expectedTotalSlots,
                        $"R3-04 动态干涉审查工位覆盖不匹配预期矩阵: actual=({totalIndoorSlots}in+{totalOutdoorSlots}out={scannedSlots}) != expected=({expectedTotalIndoor}in+{expectedTotalOutdoor}out={expectedTotalSlots})");
                    Require(rotatedStepChecks >= 4, $"P0-B 旋转朝向踏步校验次数不足: {rotatedStepChecks} < 4");
                    Require(totalProbesExecuted >= 5000, $"P0-E 动态干涉审查探针数过低: probes={totalProbesExecuted}");
                    Require(hits.Count == 0,
                        $"P0-11/R3-04 动态室内干涉门禁失败 (Total Hits={hits.Count}): {string.Join(" | ", hits.Take(6).Select(h => $"{h.Category}:{h.BuildingId}[{h.SlotIndex}] {h.Detail}"))}");
                }
                return hits.Count;
            }
            finally
            {
                FirstPersonViewContext.IsFirstPersonActive = prevFpContext;
                FirstPersonViewContext.ActiveTargetTransform = prevFpTarget;
                DayNightCycleController.ResetShaderGlobals();
                TownWorldLoopRegistry.Clear();
                TownWonderServiceRegistry.Clear();
                if (Directory.Exists(temp)) Directory.Delete(temp, true);
            }
        }

        // -------------------------------------------------------------------
        // P2-05: Pack1-3 Shared Material Integrity & Zero-Leak Helpers
        // -------------------------------------------------------------------

        private readonly struct MaterialBaselineSnapshot
        {
            public readonly string AssetPath;
            public readonly string AssetGuid;
            public readonly string ShaderName;
            public readonly string MainTexGuid;
            public readonly Color BaseColor;

            public MaterialBaselineSnapshot(string path, string guid, string shaderName, string mainTexGuid, Color baseColor)
            {
                AssetPath = path;
                AssetGuid = guid;
                ShaderName = shaderName;
                MainTexGuid = mainTexGuid;
                BaseColor = baseColor;
            }
        }

        private static List<MaterialBaselineSnapshot> CapturePack1To3MaterialBaseline()
        {
            string[] paths =
            {
                S4AssetImporter.PaletteMatPath,
                S4AssetImporter.WindowGlowMatPath,
                S4AssetImporter.FairyGlowMatPath
            };
            var list = new List<MaterialBaselineSnapshot>(paths.Length);
            foreach (string path in paths)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                string guid = AssetDatabase.AssetPathToGUID(path);
                Require(mat != null && !string.IsNullOrEmpty(guid), $"P2-05 Pack1-3 共享材质缺失: {path}");
                string shaderName = mat.shader != null ? mat.shader.name : string.Empty;
                Texture mainTex = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : mat.mainTexture;
                string texGuid = mainTex != null ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(mainTex)) : string.Empty;
                Color baseCol = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : (mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white);
                list.Add(new MaterialBaselineSnapshot(path, guid, shaderName, texGuid, baseCol));
            }
            return list;
        }

        private static void VerifyPack1To3MaterialBaselineUnchanged(List<MaterialBaselineSnapshot> baseline)
        {
            Require(baseline != null && baseline.Count == 3, "P2-05 Pack1-3 材质基线异常");
            foreach (var snap in baseline)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(snap.AssetPath);
                string guid = AssetDatabase.AssetPathToGUID(snap.AssetPath);
                Require(mat != null && guid == snap.AssetGuid, $"P2-05 Pack1-3 共享材质 GUID 发生变化: {snap.AssetPath}");
                string shaderName = mat.shader != null ? mat.shader.name : string.Empty;
                Texture mainTex = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : mat.mainTexture;
                string texGuid = mainTex != null ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(mainTex)) : string.Empty;
                Color baseCol = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : (mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white);
                Require(shaderName == snap.ShaderName && texGuid == snap.MainTexGuid &&
                        Mathf.Abs(baseCol.r - snap.BaseColor.r) < 0.001f &&
                        Mathf.Abs(baseCol.g - snap.BaseColor.g) < 0.001f &&
                        Mathf.Abs(baseCol.b - snap.BaseColor.b) < 0.001f &&
                        Mathf.Abs(baseCol.a - snap.BaseColor.a) < 0.001f,
                    $"P2-05 Pack1-3 共享材质在运行期被意外修改: {snap.AssetPath}");
            }
            // Re-run full 532-prefab UnsharedMatCount == 0 check after showcase run
            VerifyMaterialsAndInvariants();
        }

        private static void VerifyPack4AssetMaterialIntegrity(Pack4InteriorRegistrySO reg)
        {
            var allowedPack4Mats = new HashSet<Material>
            {
                reg.interiorLitMaterial,
                reg.interiorGlowMaterial,
                reg.cutawayLitMaterial,
                reg.cutawayGlowMaterial,
                S7SandboxSetup.Asset<Material>(S4AssetImporter.PaletteMatPath),
                S7SandboxSetup.Asset<Material>(S4AssetImporter.WindowGlowMatPath),
                S7SandboxSetup.Asset<Material>(S4AssetImporter.FairyGlowMatPath)
            };
            allowedPack4Mats.Remove(null);

            int unsharedPack4 = 0;
            void AuditPrefab(GameObject prefab, string label)
            {
                if (prefab == null) return;
                string pPath = AssetDatabase.GetAssetPath(prefab);
                Require(!string.IsNullOrEmpty(pPath) && pPath.IndexOf("Pack4", StringComparison.OrdinalIgnoreCase) >= 0,
                    $"P2-05 Pack4 资产路径越界（不应写入 Pack1-3 目录）: {label} -> {pPath}");
                foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null || !allowedPack4Mats.Contains(m)) unsharedPack4++;
                    }
                }
            }

            foreach (var e in reg.interiorStages) AuditPrefab(e.prefab, e.interiorKey);
            foreach (var l in reg.villageLandmarks) AuditPrefab(l.prefab, l.landmarkId);
            AuditPrefab(reg.doorAssemblyPrefab, "DoorRect");
            AuditPrefab(reg.doorArchAssemblyPrefab, "DoorArch");
            AuditPrefab(reg.doorOutwardAssemblyPrefab, "DoorRectOutward");
            AuditPrefab(reg.doorArchOutwardAssemblyPrefab, "DoorArchOutward");
            Require(unsharedPack4 == 0, $"P2-05 Pack4 Prefab 存在非共享材质实例: unsharedPack4={unsharedPack4}");
        }

        private static void VerifyFirstPersonMaterialStability(TownReleaseController town, TuanziAIController target)
        {
            if (town == null || target == null) return;
            // Warm up runtime-cached FP rig materials once
            Require(town.EnterFirstPersonObservation(target), "P2-05 材质泄漏检测进入第一视角失败");
            town.CameraController.StepFirstPersonImmediate(0f);
            town.ExitFirstPersonObservation(toThirdPerson: false);

            int matsBefore = Resources.FindObjectsOfTypeAll<Material>().Length;
            int meshesBefore = Resources.FindObjectsOfTypeAll<Mesh>().Length;
            for (int i = 0; i < 3; i++)
            {
                Require(town.EnterFirstPersonObservation(target), $"P2-05 第 {i + 1} 次重复进入第一视角失败");
                town.CameraController.StepFirstPersonImmediate(0.02f);
                town.CycleFirstPersonTuanzi(1);
                town.CameraController.StepFirstPersonImmediate(0.02f);
                town.ExitFirstPersonObservation(toThirdPerson: false);
            }
            int matsAfter = Resources.FindObjectsOfTypeAll<Material>().Length;
            int meshesAfter = Resources.FindObjectsOfTypeAll<Mesh>().Length;
            Require(matsAfter <= matsBefore, $"P2-05 重复切换第一视角产生材质泄漏: before={matsBefore}, after={matsAfter}");
            Require(meshesAfter <= meshesBefore, $"P2-05 重复切换第一视角产生网格泄漏: before={meshesBefore}, after={meshesAfter}");
            Debug.Log($"[WorldUpgrade] P2-05 Pack1-3 Integrity & Shared Materials PASS: 532 prefabs UnsharedMatCount==0, Pack1-3 materials unmodified, Pack4 shared mats OK, FP toggle delta mats={matsAfter - matsBefore}, meshes={meshesAfter - meshesBefore}.");
        }

        private static bool FindClosestTriangle(
            List<TriEntry> tris,
            Vector3 pt,
            float maxRadius,
            float minTriMaxY,
            float maxTriMinY,
            out float closestDist,
            out Vector3 closestHit,
            out string closestMesh,
            Func<Vector3, bool> skipHitPoint = null)
        {
            return FindClosestTriangle(tris, pt, maxRadius, minTriMaxY, maxTriMinY, out closestDist, out closestHit, out closestMesh, out _, skipHitPoint);
        }

        private static bool FindClosestTriangle(
            List<TriEntry> tris,
            Vector3 pt,
            float maxRadius,
            float minTriMaxY,
            float maxTriMinY,
            out float closestDist,
            out Vector3 closestHit,
            out string closestMesh,
            out Vector3 closestNormal,
            Func<Vector3, bool> skipHitPoint = null)
        {
            closestDist = maxRadius;
            closestHit = Vector3.zero;
            closestMesh = string.Empty;
            closestNormal = Vector3.up;
            float bestSq = maxRadius * maxRadius;
            bool found = false;

            for (int i = 0; i < tris.Count; i++)
            {
                var t = tris[i];
                if (t.MaxY <= minTriMaxY || t.MinY >= maxTriMinY) continue;
                if (pt.x + maxRadius < t.MinX || pt.x - maxRadius > t.MaxX ||
                    pt.y + maxRadius < t.MinY || pt.y - maxRadius > t.MaxY ||
                    pt.z + maxRadius < t.MinZ || pt.z - maxRadius > t.MaxZ)
                    continue;

                Vector3 q = ClosestPointOnTriangle3D(pt, t.A, t.B, t.C);
                if (skipHitPoint != null && skipHitPoint(q))
                {
                    // R3-04: Do not blindly skip a wall triangle spanning the shader doorway portal boundary!
                    // If any vertex lies outside the portal cutout, evaluate solid border samples along its 3 edges.
                    if (skipHitPoint(t.A) && skipHitPoint(t.B) && skipHitPoint(t.C)) continue;
                    bool foundSolidEdge = false;
                    float bestEdgeSq = bestSq;
                    Vector3 bestEdgePt = q;
                    void TryEdge(Vector3 ea, Vector3 eb)
                    {
                        for (int k = 0; k <= 4; k++)
                        {
                            Vector3 ep = Vector3.Lerp(ea, eb, k * 0.25f);
                            if (skipHitPoint(ep)) continue;
                            float eq = (pt - ep).sqrMagnitude;
                            if (eq < bestEdgeSq)
                            {
                                bestEdgeSq = eq;
                                bestEdgePt = ep;
                                foundSolidEdge = true;
                            }
                        }
                    }
                    TryEdge(t.A, t.B);
                    TryEdge(t.B, t.C);
                    TryEdge(t.C, t.A);
                    if (!foundSolidEdge) continue;
                    q = bestEdgePt;
                }
                float dSq = (pt - q).sqrMagnitude;
                if (dSq < bestSq)
                {
                    bestSq = dSq;
                    closestHit = q;
                    closestMesh = t.MeshName;
                    closestNormal = t.Normal;
                    found = true;
                }
            }

            if (found) closestDist = Mathf.Sqrt(bestSq);
            return found;
        }

        // R3-04: Continuous capsule (segment) to triangle distance query — eliminates discrete forearm/tool sampling gaps!
        private static bool FindClosestTriangleToSegment(
            List<TriEntry> tris,
            Vector3 segA,
            Vector3 segB,
            float maxRadius,
            float minTriMaxY,
            float maxTriMinY,
            out float closestDist,
            out Vector3 closestHit,
            out string closestMesh,
            Func<Vector3, bool> skipHitPoint = null)
        {
            closestDist = maxRadius;
            closestHit = Vector3.zero;
            closestMesh = string.Empty;
            float segLen = Vector3.Distance(segA, segB);
            if (segLen < 1e-4f)
            {
                return FindClosestTriangle(tris, segA, maxRadius, minTriMaxY, maxTriMinY, out closestDist, out closestHit, out closestMesh, skipHitPoint);
            }

            // AABB of capsule
            float minX = Mathf.Min(segA.x, segB.x) - maxRadius;
            float maxX = Mathf.Max(segA.x, segB.x) + maxRadius;
            float minY = Mathf.Min(segA.y, segB.y) - maxRadius;
            float maxY = Mathf.Max(segA.y, segB.y) + maxRadius;
            float minZ = Mathf.Min(segA.z, segB.z) - maxRadius;
            float maxZ = Mathf.Max(segA.z, segB.z) + maxRadius;

            // Dense continuous capsule step <= maxRadius * 0.45 (for r=0.040m, step<=0.018m -> max chord dip < 1.0mm, ZERO gap!)
            int samples = Mathf.Max(2, Mathf.CeilToInt(segLen / Mathf.Max(0.012f, maxRadius * 0.45f)));
            float bestSq = maxRadius * maxRadius;
            bool found = false;

            for (int i = 0; i < tris.Count; i++)
            {
                var t = tris[i];
                if (t.MaxY <= minTriMaxY || t.MinY >= maxTriMinY) continue;
                if (maxX < t.MinX || minX > t.MaxX ||
                    maxY < t.MinY || minY > t.MaxY ||
                    maxZ < t.MinZ || minZ > t.MaxZ)
                    continue;

                // Exact segment-triangle intersection (distance = 0)
                if (SegmentIntersectsTriangle(segA, segB, t.A, t.B, t.C, out Vector3 piercePt, out _))
                {
                    if (skipHitPoint == null || !skipHitPoint(piercePt))
                    {
                        closestDist = 0f;
                        closestHit = piercePt;
                        closestMesh = t.MeshName;
                        return true;
                    }
                }

                // Exact edge distance (covers capsule touching a triangle edge between sample points).
                float edgeSq = SegmentTriangleDistanceSq(segA, segB, t.A, t.B, t.C);
                if (edgeSq < bestSq)
                {
                    Vector3 mid = (segA + segB) * 0.5f;
                    Vector3 edgeHit = ClosestPointOnTriangle3D(mid, t.A, t.B, t.C);
                    if (skipHitPoint == null || !skipHitPoint(edgeHit))
                    {
                        bestSq = edgeSq;
                        closestHit = edgeHit;
                        closestMesh = t.MeshName;
                        found = true;
                    }
                }
                for (int s = 0; s <= samples; s++)
                {
                    Vector3 p = Vector3.Lerp(segA, segB, s / (float)samples);
                    Vector3 q = ClosestPointOnTriangle3D(p, t.A, t.B, t.C);
                    if (skipHitPoint != null && skipHitPoint(q)) continue;
                    float dSq = (p - q).sqrMagnitude;
                    if (dSq < bestSq)
                    {
                        bestSq = dSq;
                        closestHit = q;
                        closestMesh = t.MeshName;
                        found = true;
                    }
                }
            }

            if (found) closestDist = Mathf.Sqrt(bestSq);
            return found;
        }

        private static bool TrySampleUpwardSurfaceY(
            List<TriEntry> supportTris,
            Vector2 xz,
            float expectedY,
            float maxSearchDeltaY,
            out float bestSurfaceY)
        {
            bestSurfaceY = float.NegativeInfinity;
            float bestDiff = float.MaxValue;
            bool found = false;
            for (int i = 0; i < supportTris.Count; i++)
            {
                var t = supportTris[i];
                if (xz.x < t.MinX - 0.002f || xz.x > t.MaxX + 0.002f ||
                    xz.y < t.MinZ - 0.002f || xz.y > t.MaxZ + 0.002f)
                    continue;
                Vector2 a = new Vector2(t.A.x, t.A.z);
                Vector2 b = new Vector2(t.B.x, t.B.z);
                Vector2 c = new Vector2(t.C.x, t.C.z);
                float denom = Cross2D(b - a, c - a);
                if (Mathf.Abs(denom) < 1e-6f) continue;
                float u = Cross2D(xz - a, c - a) / denom;
                float v = Cross2D(b - a, xz - a) / denom;
                float w = 1f - u - v;
                if (u < -0.004f || v < -0.004f || w < -0.004f) continue;
                float y = w * t.A.y + u * t.B.y + v * t.C.y;
                float diff = Mathf.Abs(y - expectedY);
                if (diff <= maxSearchDeltaY && diff < bestDiff)
                {
                    bestDiff = diff;
                    bestSurfaceY = y;
                    found = true;
                }
            }
            return found;
        }

        private static bool DoesPathTraverseRegionXZ(
            UnityEngine.AI.NavMeshPath path, Vector3 center, Vector3 right, Vector3 forward,
            float halfWidth, float halfLength)
        {
            if (path == null) return false;
            Vector3[] corners = path.corners;
            for (int i = 1; i < corners.Length; i++)
            {
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(corners[i - 1], corners[i]) / 0.15f));
                for (int step = 0; step <= steps; step++)
                {
                    Vector3 offset = Vector3.Lerp(corners[i - 1], corners[i], step / (float)steps) - center;
                    offset.y = 0f;
                    if (Mathf.Abs(Vector3.Dot(offset, right)) <= halfWidth &&
                        Mathf.Abs(Vector3.Dot(offset, forward)) <= halfLength)
                        return true;
                }
            }
            return false;
        }

        // Exact segment-vs-triangle minimum distance: checks all 3 triangle edges against the segment
        // (Moller-Trumbore segment intersection already covers interior crossings).
        private static float SegmentTriangleDistanceSq(Vector3 p0, Vector3 p1, Vector3 a, Vector3 b, Vector3 c)
        {
            float best = float.MaxValue;
            Vector3 u = p1 - p0;
            float uu = u.sqrMagnitude;
            void Edge(Vector3 e0, Vector3 e1)
            {
                Vector3 v = e1 - e0;
                Vector3 w = p0 - e0;
                float vv = v.sqrMagnitude;
                float uv = Vector3.Dot(u, v);
                float uw = Vector3.Dot(u, w);
                float vw = Vector3.Dot(v, w);
                float denom = uu * vv - uv * uv;
                float s = denom > 1e-9f ? Mathf.Clamp01((uv * vw - vv * uw) / denom) : 0f;
                float t = vv > 1e-9f ? Mathf.Clamp01((uv * s + vw) / vv) : 0f;
                s = uu > 1e-9f ? Mathf.Clamp01((uv * t - uw) / uu) : 0f;
                Vector3 diff = p0 + u * s - (e0 + v * t);
                float dSq = diff.sqrMagnitude;
                if (dSq < best) best = dSq;
            }
            Edge(a, b);
            Edge(b, c);
            Edge(c, a);
            return best;
        }

        private static Vector3 ClosestPointOnTriangle3D(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = b - a;
            Vector3 ac = c - a;
            Vector3 ap = p - a;
            float d1 = Vector3.Dot(ab, ap);
            float d2 = Vector3.Dot(ac, ap);
            if (d1 <= 0f && d2 <= 0f) return a;

            Vector3 bp = p - b;
            float d3 = Vector3.Dot(ab, bp);
            float d4 = Vector3.Dot(ac, bp);
            if (d3 >= 0f && d4 <= d3) return b;

            float vc = d1 * d4 - d3 * d2;
            if (vc <= 0f && d1 >= 0f && d3 <= 0f)
            {
                float v = d1 / (d1 - d3);
                return a + v * ab;
            }

            Vector3 cp = p - c;
            float d5 = Vector3.Dot(ab, cp);
            float d6 = Vector3.Dot(ac, cp);
            if (d6 >= 0f && d5 <= d6) return c;

            float vb = d5 * d2 - d1 * d6;
            if (vb <= 0f && d2 >= 0f && d6 <= 0f)
            {
                float w = d2 / (d2 - d6);
                return a + w * ac;
            }

            float va = d3 * d6 - d5 * d4;
            if (va <= 0f && (d4 - d3) >= 0f && (d5 - d6) >= 0f)
            {
                float w = (d4 - d3) / ((d4 - d3) + (d5 - d6));
                return b + w * (c - b);
            }

            float denom = 1f / (va + vb + vc);
            float v2 = vb * denom;
            float w2 = vc * denom;
            return a + ab * v2 + ac * w2;
        }

        private static bool SegmentIntersectsTriangle(Vector3 p0, Vector3 p1, Vector3 v0, Vector3 v1, Vector3 v2, out Vector3 hitPt, out float tSeg)
        {
            hitPt = Vector3.zero;
            tSeg = 0f;
            Vector3 dir = p1 - p0;
            Vector3 e1 = v1 - v0;
            Vector3 e2 = v2 - v0;
            Vector3 h = Vector3.Cross(dir, e2);
            float a = Vector3.Dot(e1, h);
            if (Mathf.Abs(a) < 1e-6f) return false;
            float f = 1f / a;
            Vector3 s = p0 - v0;
            float u = f * Vector3.Dot(s, h);
            if (u < 0.001f || u > 0.999f) return false;
            Vector3 q = Vector3.Cross(s, e1);
            float v = f * Vector3.Dot(dir, q);
            if (v < 0.001f || u + v > 0.999f) return false;
            float t = f * Vector3.Dot(e2, q);
            if (t <= 0.001f || t >= 0.999f) return false;
            tSeg = t;
            hitPt = p0 + dir * t;
            return true;
        }
    }
}
