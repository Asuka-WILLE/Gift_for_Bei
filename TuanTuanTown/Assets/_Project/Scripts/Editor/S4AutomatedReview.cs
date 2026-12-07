using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TuanTuanTown.Camera;
using TuanTuanTown.Core;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.Sandbox.S4;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace TuanTuanTown.Editor
{
    /// <summary>
    /// Strict automated S4 Review Gate verifier & live URP screenshot renderer.
    /// Verifies:
    ///   1) M4_GridBuilding strict .asmdef decoupling (Core + Unity.AI.Navigation ONLY)
    ///   2) 204/204 Pack1 FBX & Prefab catalog integrity + 3 GPU-Instanced URP SoftToon materials + 0 shader errors
    ///   3) Dual-precision grid (2m primary + 1m sub-grid + road-over-arch), overlap/bounds rejection,
    ///      R-key 90 deg rotation, same-level A/B/C/D style switching, Lv1->Lv4 in-place upgrades,
    ///      construction fence + Q-bounce animation, free relocation & demolition
    ///   4) All 16 road auto-tiling bitmasks & all 10 road styles seamless junctions
    ///   5) Incremental NavMesh carving/reopening + 1.0m Tuanzi road-preferring detour (zero wall clipping)
    ///   6) 5 live URP rendered review screenshots in ReviewCaptures/S4/
    /// </summary>
    public static class S4AutomatedReview
    {
        private const string ReportDirRelative = "../ReviewCaptures/S4";

        [MenuItem("TuanTuanTown/S4/3. Run Automated S4 Verification & Render Previews", false, 54)]
        public static void RunVerification()
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ReportDirRelative));
            Directory.CreateDirectory(outDir);

            var sb = new StringBuilder();
            bool allPassed = true;

            void Record(string name, bool pass, string detail)
            {
                if (!pass) allPassed = false;
                string mark = pass ? "PASS" : "FAIL";
                sb.AppendLine($"- [{mark}] **{name}**: {detail}");
                Debug.Log($"[S4Review] [{mark}] {name}: {detail}");
            }

            sb.AppendLine("# S4 Automated Verification Report (M4_GridBuilding)");
            sb.AppendLine($"- Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"- Engine: {Application.unityVersion} | Graphics: {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType})");
            sb.AppendLine();

            // 1. Architecture decoupling audit
            VerifyM4Isolation(Record);

            // 2. Shaders, 3 shared GPU-instanced materials & 204-asset catalog
            var catalog = AssetDatabase.LoadAssetAtPath<GridBuildingCatalogSO>(S4AssetImporter.MasterCatalogPath);
            VerifyShadersAndCatalog(catalog, Record);

            // 3. Open Test_S4_GridBuilding.unity & verify scene integrity
            EditorSceneManager.OpenScene(S4SandboxSetup.S4ScenePath, OpenSceneMode.Single);
            var camCtrl = UnityEngine.Object.FindObjectOfType<TownCameraController>();
            var gb = UnityEngine.Object.FindObjectOfType<GridBuildingController>();
            var sandbox = UnityEngine.Object.FindObjectOfType<S4SandboxController>();
            if (gb != null) gb.EnsureInitialized();

            bool sceneReady = camCtrl != null && gb != null && sandbox != null &&
                              gb.BuildingCount == 5 && gb.RoadCount >= 18 &&
                              gb.NavMeshManager != null && gb.NavMeshManager.Surface != null &&
                              gb.NavMeshManager.Surface.navMeshData != null &&
                              sandbox.Walkers.Count >= 4;
            Record("S4 Scene, Starter Town & Pre-Baked NavMesh", sceneReady,
                $"Camera={camCtrl != null}, GridCtrl={gb != null}, Buildings={gb?.BuildingCount ?? 0}, Roads={gb?.RoadCount ?? 0}, Walkers={sandbox?.Walkers.Count ?? 0}");

            bool walkersHaveAccessories = sandbox != null && sandbox.Walkers.Count >= 4;
            int costumedCount = 0;
            if (sandbox != null)
            {
                foreach (var w in sandbox.Walkers)
                {
                    if (w == null) { walkersHaveAccessories = false; continue; }
                    bool hasHat = false;
                    foreach (var t in w.GetComponentsInChildren<Transform>(true))
                    {
                        if (t != null && t.name.StartsWith("A_Hat_", StringComparison.Ordinal))
                        {
                            hasHat = true;
                            break;
                        }
                    }
                    if (hasHat && w.Waypoints.Count >= 3) costumedCount++;
                    else
                    {
                        walkersHaveAccessories = false;
                        Debug.LogWarning($"[S4Review] Walker '{w.name}' failed accessory/waypoint check: hasHat={hasHat}, wpCount={w.Waypoints.Count}, childCount={w.transform.childCount}");
                    }
                }
            }
            Record("Costumed 1.0m Tuanzi Walkers & Socket Persistence", walkersHaveAccessories,
                $"CostumedWithWaypoints={costumedCount}/{sandbox?.Walkers.Count ?? 0}");

            if (sceneReady)
            {
                camCtrl.EnsureInitialized();
                var cam = camCtrl.ControlledCamera;

                // Shot 1: Pristine Starter Town Overview (before destructive tests)
                if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                {
                    camCtrl.ResetToHomeView();
                    camCtrl.SetTargetPivot(new Vector3(-0.2f, 0f, -2.0f));
                    camCtrl.SetZoomNormalized(0.90f);
                    camCtrl.SetYawDegrees(-12f);
                    camCtrl.SnapImmediate();
                    CaptureCameraPng(cam, 1280, 720, Path.Combine(outDir, "Review_S4_01_StarterTownOverview.png"));
                }
                else
                {
                    Record("URP Graphics Context", false, "Running with -nographics; re-run without -nographics for GPU renders.");
                }

                // 4. Grid rules, rotation, variants A/B/C/D, upgrades Lv1->4, construction fence, Q-bounce, relocation, demolition
                VerifyGridAndBuildingLifecycle(gb, camCtrl, outDir, Record);

                // 5. Road auto-tiling (16 bitmasks + 10 styles showcase)
                VerifyRoadAutoTiling(gb, camCtrl, outDir, Record);

                // 6. 12 Cozy Non-Road Ground Materials Painting & ISaveable Persistence
                VerifyGroundMaterialsAndPainting(gb, camCtrl, outDir, Record);

                // 7. 20 Town Animals (6 Birds + 6 Pets + 8 Farm/Biome) & 4 Habitat Props Showcase
                VerifyAnimalsAndHabitatsShowcase(gb, sandbox, camCtrl, outDir, Record);

                // 8. Incremental NavMesh & 1.0m Tuanzi detour + night glow shot
                VerifyIncrementalNavMeshAndPathing(gb, sandbox, camCtrl, outDir, Record);

                // Restore untouched pristine S4 scene
                EditorSceneManager.OpenScene(S4SandboxSetup.S4ScenePath, OpenSceneMode.Single);
            }

            sb.AppendLine();
            sb.AppendLine($"## Overall Result: {(allPassed ? "ALL CHECKS PASSED" : "REWORK REQUIRED")}");

            string reportPath = Path.Combine(outDir, "S4_Verification_Report.md");
            File.WriteAllText(reportPath, sb.ToString(), Encoding.UTF8);
            Debug.Log($"[S4Review] Wrote S4 verification report to: {reportPath}");

            if (!allPassed && Application.isBatchMode)
            {
                EditorApplication.Exit(2);
            }
        }

        public static void BuildAndVerifyFromBatchMode()
        {
            S4AssetImporter.ImportAllAndBuildCatalog();
            S4SandboxSetup.BuildAll();
            RunVerification();
        }

        public static void RebuildSceneAndVerifyFromBatchMode()
        {
            S4SandboxSetup.BuildAll();
            RunVerification();
        }

        public static void VerifyOnlyFromBatchMode()
        {
            RunVerification();
        }

        private static void VerifyM4Isolation(Action<string, bool, string> record)
        {
            string asmPath = Path.Combine(Application.dataPath, "_Project", "Scripts", "M4_GridBuilding", "TuanTuanTown.GridBuilding.asmdef");
            if (!File.Exists(asmPath))
            {
                record("M4_GridBuilding Strict Decoupling", false, "Missing TuanTuanTown.GridBuilding.asmdef");
                return;
            }

            string json = File.ReadAllText(asmPath);
            bool hasCore = json.Contains("\"TuanTuanTown.Core\"");
            bool hasNav = json.Contains("\"Unity.AI.Navigation\"");
            string[] forbidden =
            {
                "TuanTuanTown.Camera",
                "TuanTuanTown.TuanziVisual",
                "TuanTuanTown.GrabPhysics",
                "TuanTuanTown.TuanziAI",
                "TuanTuanTown.EconomyProd",
                "TuanTuanTown.WorldLoop",
                "TuanTuanTown.UIAudioPolish"
            };
            var violations = new List<string>();
            foreach (var f in forbidden)
            {
                if (json.Contains($"\"{f}\"")) violations.Add(f);
            }

            bool ok = hasCore && hasNav && violations.Count == 0;
            record("M4_GridBuilding Strict Decoupling", ok,
                ok ? "References ONLY Core + Unity.AI.Navigation (0 forbidden cross-module refs)"
                   : $"Core={hasCore}, Nav={hasNav}, Violations=[{string.Join(", ", violations)}]");
        }

        private static void VerifyShadersAndCatalog(GridBuildingCatalogSO catalog, Action<string, bool, string> record)
        {
            string[] shaders =
            {
                "TuanTuanTown/SoftToonLit",
                "TuanTuanTown/SoftToonGlow",
                "TuanTuanTown/GridPreviewOverlay",
                "TuanTuanTown/MeadowGridS4"
            };
            bool allShadersOk = true;
            var shaderNotes = new List<string>();
            foreach (var sName in shaders)
            {
                var sh = Shader.Find(sName);
                bool ok = sh != null && !ShaderUtil.ShaderHasError(sh);
                if (!ok) allShadersOk = false;
                shaderNotes.Add($"{sName}={(ok ? "OK" : "ERR")}");
            }
            record("URP Shaders Compilation (0 Errors)", allShadersOk, string.Join(", ", shaderNotes));

            var palMat = AssetDatabase.LoadAssetAtPath<Material>(S4AssetImporter.PaletteMatPath);
            var winMat = AssetDatabase.LoadAssetAtPath<Material>(S4AssetImporter.WindowGlowMatPath);
            var fairyMat = AssetDatabase.LoadAssetAtPath<Material>(S4AssetImporter.FairyGlowMatPath);

            bool matsInstanced = palMat != null && palMat.enableInstancing &&
                                 winMat != null && winMat.enableInstancing &&
                                 fairyMat != null && fairyMat.enableInstancing;
            record("3 Shared GPU-Instanced Pack1 Materials", matsInstanced,
                $"Palette={palMat?.enableInstancing}, WindowGlow={winMat?.enableInstancing}, FairyGlow={fairyMat?.enableInstancing}");

            if (catalog == null)
            {
                record("204-Asset Pack1 Catalog & Shared Material Batching", false, "Catalog missing");
                return;
            }

            var allowedMats = new HashSet<Material> { palMat, winMat, fairyMat };
            int buildingCount = 0;
            int roadCount = catalog.grassTile2mPrefab != null ? 1 : 0;
            int decorCount = 0;
            int animalCount = 0;
            int accCount = 0;
            int unsharedMatPrefabs = 0;

            void CheckPrefab(GameObject p)
            {
                if (p == null) { unsharedMatPrefabs++; return; }
                foreach (var r in p.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null || !allowedMats.Contains(m))
                        {
                            unsharedMatPrefabs++;
                            return;
                        }
                    }
                }
            }

            foreach (var b in catalog.buildings)
            {
                if (b == null) continue;
                for (int lv = 1; lv <= 4; lv++)
                {
                    for (int v = 0; v < 4; v++)
                    {
                        var p = b.GetPrefab(lv, v);
                        if (p != null) { buildingCount++; CheckPrefab(p); }
                    }
                }
            }

            if (catalog.grassTile2mPrefab != null) CheckPrefab(catalog.grassTile2mPrefab);
            foreach (var rs in catalog.roadStyles)
            {
                if (rs == null) continue;
                foreach (RoadShape sh in Enum.GetValues(typeof(RoadShape)))
                {
                    var p = rs.GetPrefab(sh);
                    if (p != null) { roadCount++; CheckPrefab(p); }
                }
            }

            foreach (var d in catalog.decorations)
            {
                if (d != null && d.prefab != null)
                {
                    if (d.category == DecorCategory.Animals) animalCount++;
                    else decorCount++;
                    CheckPrefab(d.prefab);
                }
            }
            foreach (var a in catalog.accessories)
            {
                if (a != null && a.prefab != null) { accCount++; CheckPrefab(a.prefab); }
            }

            int total = buildingCount + roadCount + decorCount + animalCount + accCount;
            bool catOk = buildingCount == 80 && roadCount == 51 && decorCount == 54 && animalCount == 20 && accCount == 23 && total == 228 && unsharedMatPrefabs == 0;
            record("228/228 Pack1 Prefabs & Zero Unshared Materials", catOk,
                $"Buildings={buildingCount}/80, Roads+Grass={roadCount}/51, Decor={decorCount}/54, Animals={animalCount}/20, Acc={accCount}/23, Total={total}/228, UnsharedMatCount={unsharedMatPrefabs}");
        }

        private static void VerifyGridAndBuildingLifecycle(
            GridBuildingController gb,
            TownCameraController camCtrl,
            string outDir,
            Action<string, bool, string> record)
        {
            gb.ClearAll(rebuildNavMesh: false);

            int placedEvts = 0, upgradedEvts = 0, variantEvts = 0, relocatedEvts = 0, demolishedEvts = 0;
            Action<BuildingPlacedEvent> onP = _ => placedEvts++;
            Action<BuildingUpgradedEvent> onU = _ => upgradedEvts++;
            Action<BuildingVariantChangedEvent> onV = _ => variantEvts++;
            Action<BuildingRelocatedEvent> onR = _ => relocatedEvts++;
            Action<BuildingDemolishedEvent> onD = _ => demolishedEvts++;
            EventBus.Subscribe(onP);
            EventBus.Subscribe(onU);
            EventBus.Subscribe(onV);
            EventBus.Subscribe(onR);
            EventBus.Subscribe(onD);

            // 1. Bounds & Overlap Rejection
            gb.ResetGroundToDefault();
            bool oobRejected = !gb.TryPlaceBuilding("B_MushroomCottage", 1, 0, new Vector2Int(-1, 5), 0, false, out _, out var oobReason) &&
                               oobReason == PlacementFailReason.OutOfBounds;
            bool placedOk = gb.TryPlaceBuilding("B_MushroomCottage", 1, 0, new Vector2Int(11, 13), 0, false, out var cottage, out _);
            bool overlapRejected = !gb.TryPlaceBuilding("B_CozyBakery", 1, 0, new Vector2Int(12, 13), 0, false, out _, out var ovReason) &&
                                   ovReason == PlacementFailReason.Occupied;

            // 2. 1.0m Sub-grid precision (2 lamps inside same 2m cell) + Road-over-Archway
            bool subLamp1 = gb.TryPlaceDecor("E_Lamp_IronVintage", new Vector2Int(22, 23), 0, out _, out _);
            bool subLamp2 = gb.TryPlaceDecor("E_Lamp_TuanziSprout", new Vector2Int(23, 23), 0, out _, out _);
            bool subFlower1 = gb.TryPlaceDecor("E_Flower_TulipBed", new Vector2Int(24, 23), 0, out _, out _);
            bool subFlower2 = gb.TryPlaceDecor("E_Flower_DaisyPatch", new Vector2Int(25, 23), 0, out _, out _);
            bool roadUnderArch = gb.TryPaintRoad(new Vector2Int(15, 13), "WarmBrick", out _);
            gb.TryPaintRoad(new Vector2Int(15, 12), "WarmBrick", out _);
            gb.TryPaintRoad(new Vector2Int(15, 14), "WarmBrick", out _);
            bool archOverRoad = gb.TryPlaceDecor("E_Lamp_FestivalArch", new Vector2Int(30, 27), 0, out _, out _);

            // Capture Shot 2: Green Valid Preview + Red Invalid Overlap Preview + 1m Sub-grid + Arch over Road!
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null && gb.Catalog != null)
            {
                var bakeryDef = gb.Catalog.FindBuilding("B_CozyBakery");
                Vector3 redCenter = gb.Grid.GetPrimaryFootprintWorldCenter(new Vector2Int(12, 13), bakeryDef.primaryFootprint);
                gb.PreviewController.Show(bakeryDef.GetPrefab(1, 0), bakeryDef.meshYawOffset, redCenter, 0, new Vector2(6f, 6f), isValid: false, showFrontArrow: true);

                // Create a second temporary valid green ghost beside it at (17, 13) so both Green and Red are clearly visible in one shot!
                var greenPreviewGo = new GameObject("_Temp_GreenPreview");
                var greenPreview = greenPreviewGo.AddComponent<PlacementPreviewController>();
                greenPreview.Initialize(gb.Catalog.config);
                Vector3 greenCenter = gb.Grid.GetPrimaryFootprintWorldCenter(new Vector2Int(17, 13), bakeryDef.primaryFootprint);
                greenPreview.Show(bakeryDef.GetPrefab(2, 1), bakeryDef.meshYawOffset, greenCenter, 1, new Vector2(6f, 6f), isValid: true, showFrontArrow: true);

                var cam = camCtrl.ControlledCamera;
                cam.transform.position = new Vector3(1.5f, 11.2f, -14.8f);
                cam.transform.LookAt(new Vector3(1.5f, 0.8f, 0.0f));
                cam.fieldOfView = 35f;
                CaptureCameraPng(cam, 1280, 720, Path.Combine(outDir, "Review_S4_02_GreenRedPreviewAndSubGrid.png"));

                gb.PreviewController.Hide();
                UnityEngine.Object.DestroyImmediate(greenPreviewGo);
            }

            // 3. Variant Switch A->B->C->D & In-place Lv1->Lv4 Upgrade + Construction Fence + Q-bounce check
            Vector2Int fixedCell = cottage.PrimaryOrigin;
            bool varOk = gb.TrySetBuildingVariant(cottage, 1) && cottage.CurrentVariant == 1 &&
                         gb.TrySetBuildingVariant(cottage, 2) && cottage.CurrentVariant == 2 &&
                         gb.TrySetBuildingVariant(cottage, 3) && cottage.CurrentVariant == 3;
            bool upgOk = gb.TryUpgradeBuilding(cottage, 2, false) && cottage.CurrentLevel == 2 &&
                         gb.TryUpgradeBuilding(cottage, 3, false) && cottage.CurrentLevel == 3 &&
                         gb.TryUpgradeBuilding(cottage, 4, false) && cottage.CurrentLevel == 4 &&
                         cottage.PrimaryOrigin == fixedCell;

            // Verify Construction Fence state & Q-elastic bounce curve math
            gb.TryPlaceBuilding("B_CozyBakery", 1, 0, new Vector2Int(17, 13), 0, startUnderConstruction: true, out var underBuild, out _);
            bool fenceStateOk = underBuild != null && underBuild.BuildState == BuildingBuildState.UnderConstruction;
            Vector3 peakBounce = PlacedBuildingInstance.EvaluateQBounceScale(0.18f, 1.15f);
            Vector3 settleBounce = PlacedBuildingInstance.EvaluateQBounceScale(1.0f, 1.15f);
            bool bounceOk = peakBounce.y > 1.05f && Vector3.Distance(settleBounce, Vector3.one) < 0.001f;

            // 4. Free Relocation + Rotation & Demolition
            bool relocOk = gb.TryRelocateBuilding(cottage, new Vector2Int(6, 13), 1, out _) &&
                           cottage.PrimaryOrigin == new Vector2Int(6, 13) &&
                           cottage.RotationSteps == 1 &&
                           gb.Grid.CanPlaceBuilding(fixedCell, new Vector2Int(3, 3), 0, out _); // Old footprint reopened!
            bool demoOk = gb.TryDemolishBuilding(cottage) &&
                          gb.Grid.CanPlaceBuilding(new Vector2Int(6, 13), new Vector2Int(3, 3), 0, out _);

            // Capture Shot 3: Lv1->Lv4 Upgrade Lineup (North row) + A/B/C/D Variants Lineup (South row) + Construction Fence!
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                gb.ClearAll(rebuildNavMesh: false);
                // Top Row: B_MushroomCottage Lv1..Lv4 (Variant A)
                gb.TryPlaceBuilding("B_MushroomCottage", 1, 0, new Vector2Int(7, 16), 0, false, out _, out _);
                gb.TryPlaceBuilding("B_MushroomCottage", 2, 0, new Vector2Int(11, 16), 0, false, out _, out _);
                gb.TryPlaceBuilding("B_MushroomCottage", 3, 0, new Vector2Int(15, 16), 0, false, out _, out _);
                gb.TryPlaceBuilding("B_MushroomCottage", 4, 0, new Vector2Int(19, 16), 0, false, out _, out _);
                // Bottom Row: B_CozyBakery Lv3 Variants A, B, C, D + 1 Construction Fence
                gb.TryPlaceBuilding("B_CozyBakery", 3, 0, new Vector2Int(7, 11), 0, false, out _, out _);
                gb.TryPlaceBuilding("B_CozyBakery", 3, 1, new Vector2Int(11, 11), 0, false, out _, out _);
                gb.TryPlaceBuilding("B_CozyBakery", 3, 2, new Vector2Int(15, 11), 0, false, out _, out _);
                gb.TryPlaceBuilding("B_CozyBakery", 3, 3, new Vector2Int(19, 11), 0, false, out _, out _);
                gb.TryPlaceBuilding("B_LumberCamp", 1, 0, new Vector2Int(23, 13), 0, startUnderConstruction: true, out _, out _);

                var cam = camCtrl.ControlledCamera;
                cam.transform.position = new Vector3(5.0f, 25.0f, -35.0f);
                cam.transform.LookAt(new Vector3(5.0f, 1.5f, 1.0f));
                cam.fieldOfView = 35f;
                CaptureCameraPng(cam, 1280, 720, Path.Combine(outDir, "Review_S4_03_UpgradeLv1to4AndVariantsABCD.png"));
            }

            EventBus.Unsubscribe(onP);
            EventBus.Unsubscribe(onU);
            EventBus.Unsubscribe(onV);
            EventBus.Unsubscribe(onR);
            EventBus.Unsubscribe(onD);

            bool gridRuleOk = oobRejected && placedOk && overlapRejected && subLamp1 && subLamp2 && subFlower1 && subFlower2 && roadUnderArch && archOverRoad;
            record("Dual-Precision Grid (2m/1m), Overlap/Bounds & Road-Arch Overlay", gridRuleOk,
                $"OOB={oobRejected}, Overlap={overlapRejected}, 1mSubGrid={subLamp1 && subLamp2 && subFlower1 && subFlower2}, ArchOverRoad={archOverRoad}");

            bool lifecycleOk = varOk && upgOk && fenceStateOk && bounceOk && relocOk && demoOk &&
                               placedEvts >= 2 && upgradedEvts >= 3 && variantEvts >= 3 && relocatedEvts >= 1 && demolishedEvts >= 1;
            record("In-Place Lv1-4 Upgrade, A/B/C/D Switch, Construction Fence, Q-Bounce, Relocate & Demolish", lifecycleOk,
                $"Variants={varOk}, Upgrades={upgOk}, Fence={fenceStateOk}, QBounce={bounceOk}, Relocate={relocOk}, Demolish={demoOk}");
        }

        private static void VerifyRoadAutoTiling(
            GridBuildingController gb,
            TownCameraController camCtrl,
            string outDir,
            Action<string, bool, string> record)
        {
            // 1. Exhaustive 16-bitmask solver verification
            int maskPasses = 0;
            var cfg = gb.Catalog.config;
            for (int m = 0; m < 16; m++)
            {
                RoadNeighborMask target = (RoadNeighborMask)m;
                var match = RoadAutoTiler.Resolve(target, cfg);
                int bits = CountBits(m);

                bool shapeValid =
                    (bits <= 1 && match.Shape == RoadShape.End) ||
                    (bits == 2 && (m == 5 || m == 10) && match.Shape == RoadShape.Straight) ||
                    (bits == 2 && !(m == 5 || m == 10) && match.Shape == RoadShape.Corner) ||
                    (bits == 3 && match.Shape == RoadShape.T) ||
                    (bits == 4 && match.Shape == RoadShape.Cross);

                RoadNeighborMask baseMask = match.Shape switch
                {
                    RoadShape.Straight => (RoadNeighborMask)cfg.straightBaseMask,
                    RoadShape.Corner => (RoadNeighborMask)cfg.cornerBaseMask,
                    RoadShape.T => (RoadNeighborMask)cfg.tBaseMask,
                    RoadShape.Cross => RoadNeighborMask.North | RoadNeighborMask.East | RoadNeighborMask.South | RoadNeighborMask.West,
                    _ => RoadNeighborMask.North
                };
                int steps = Mathf.RoundToInt(match.YawDegrees / 90f);
                RoadNeighborMask rotated = RoadAutoTiler.RotateMaskClockwise(baseMask, steps);
                bool dirValid = bits == 0 ? match.Shape == RoadShape.End : (rotated == target);

                if (shapeValid && dirValid) maskPasses++;
            }

            // 2. Paint all 10 road styles in clean 5-piece connected puzzles (2 rows x 5 cols)
            gb.ClearAll(rebuildNavMesh: false);
            gb.ResetGroundToDefault();
            var styles = gb.Catalog.roadStyles;
            bool allShapesMatched = true;
            for (int idx = 0; idx < styles.Count; idx++)
            {
                int col = idx % 5;
                int row = idx / 5;
                int bx = 5 + col * 4;
                int bz = row == 0 ? 15 : 9;
                string sid = styles[idx].styleId;

                // Mini 5-tile junction: Center Cross (bx, bz) + N Straight/End + E T-corner + W End + SE Corner
                gb.TryPaintRoad(new Vector2Int(bx, bz), sid, out _);       // Cross (wait: needs 4 neighbors)
                gb.TryPaintRoad(new Vector2Int(bx, bz + 1), sid, out _);   // N -> End
                gb.TryPaintRoad(new Vector2Int(bx, bz - 1), sid, out _);   // S -> End
                gb.TryPaintRoad(new Vector2Int(bx - 1, bz), sid, out _);   // W -> End
                gb.TryPaintRoad(new Vector2Int(bx + 1, bz), sid, out _);   // E -> Corner (with S)
                gb.TryPaintRoad(new Vector2Int(bx + 1, bz - 1), sid, out _); // SE -> End (connects N to (bx+1, bz))

                if (gb.GetRoadAt(new Vector2Int(bx, bz))?.CurrentShape != RoadShape.Cross) allShapesMatched = false;
                if (gb.GetRoadAt(new Vector2Int(bx, bz + 1))?.CurrentShape != RoadShape.End) allShapesMatched = false;
                if (gb.GetRoadAt(new Vector2Int(bx + 1, bz))?.CurrentShape != RoadShape.Corner) allShapesMatched = false;
            }

            // Also test Straight + T junction cleanly
            gb.TryPaintRoad(new Vector2Int(5, 5), "Cobble", out _);
            gb.TryPaintRoad(new Vector2Int(6, 5), "Cobble", out _);
            gb.TryPaintRoad(new Vector2Int(7, 5), "Cobble", out _);
            gb.TryPaintRoad(new Vector2Int(6, 6), "Cobble", out _);
            bool straightAndTOk = gb.GetRoadAt(new Vector2Int(6, 5))?.CurrentShape == RoadShape.T &&
                                  gb.GetRoadAt(new Vector2Int(5, 5))?.CurrentShape == RoadShape.End;

            // Test road erasure updates neighbor back from T -> Straight/End
            gb.TryEraseRoad(new Vector2Int(6, 6));
            bool eraseRefreshOk = gb.GetRoadAt(new Vector2Int(6, 5))?.CurrentShape == RoadShape.Straight;

            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                var cam = camCtrl.ControlledCamera;
                cam.transform.position = new Vector3(-1.0f, 29.0f, -32.0f);
                cam.transform.LookAt(new Vector3(-1.0f, 0.0f, -5.0f));
                cam.fieldOfView = 36f;
                CaptureCameraPng(cam, 1280, 720, Path.Combine(outDir, "Review_S4_04_TenRoadStylesAutoTiling.png"));
            }

            bool ok = maskPasses == 16 && styles.Count == 10 && allShapesMatched && straightAndTOk && eraseRefreshOk;
            record("10-Style Road 4-Neighbor Bitmask Auto-Tiling (16/16 Masks)", ok,
                $"Masks={maskPasses}/16, Styles={styles.Count}/10, MultiJunctions={allShapesMatched}, T&Straight={straightAndTOk}, EraseRefresh={eraseRefreshOk}");
        }

        private static void VerifyGroundMaterialsAndPainting(
            GridBuildingController gb,
            TownCameraController camCtrl,
            string outDir,
            Action<string, bool, string> record)
        {
            var gms = gb.Catalog.groundMaterials;
            bool countOk = gms != null && gms.Count >= 12;

            gb.ClearAll(rebuildNavMesh: false);
            gb.ResetGroundToDefault();

            // Verify 1x1, 2x2, 3x3 brush painting & FillAll
            bool brush1Ok = gb.TryPaintGroundBrush(new Vector2Int(3, 3), "WarmBeachSand", 1) &&
                            gb.GroundPaintController.GetCellMaterial(new Vector2Int(3, 3)) == 5;
            bool brush3Ok = gb.TryPaintGroundBrush(new Vector2Int(8, 8), "SnowFluffy", 3) &&
                            gb.GroundPaintController.GetCellMaterial(new Vector2Int(7, 7)) == 10 &&
                            gb.GroundPaintController.GetCellMaterial(new Vector2Int(9, 9)) == 10;

            // Verify ISaveable JSON round-trip preserves painted ground materials
            string savedJson = gb.CaptureStateJson();
            gb.TryFillAllGround("ShallowLagoon");
            bool fillAllOk = gb.GroundPaintController.GetCellMaterial(new Vector2Int(0, 0)) == 11 &&
                             gb.GroundPaintController.GetCellMaterial(new Vector2Int(27, 27)) == 11;
            gb.RestoreStateJson(savedJson);
            bool saveRestoreOk = gb.GroundPaintController.GetCellMaterial(new Vector2Int(3, 3)) == 5 &&
                                 gb.GroundPaintController.GetCellMaterial(new Vector2Int(8, 8)) == 10 &&
                                 gb.GroundPaintController.GetCellMaterial(new Vector2Int(0, 0)) == 0;

            // Paint a clean 3x4 showcase of all 12 ground materials (each 4x3 primary cells = 8x6m)
            gb.ResetGroundToDefault();
            for (int i = 0; i < Mathf.Min(12, gms.Count); i++)
            {
                int col = i % 4;
                int row = i / 4;
                int ox = 4 + col * 5;
                int oz = 17 - row * 4;
                gb.TryFillGroundRect(new Vector2Int(ox, oz), new Vector2Int(4, 3), gms[i].groundId);
            }

            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                gb.SetBuildGridVisible(false);
                var cam = camCtrl.ControlledCamera;
                cam.transform.position = new Vector3(-1.0f, 30.0f, -26.0f);
                cam.transform.LookAt(new Vector3(-1.0f, 0.0f, 1.0f));
                cam.fieldOfView = 36f;
                CaptureCameraPng(cam, 1280, 720, Path.Combine(outDir, "Review_S4_06_TwelveGroundMaterialsShowcase.png"));
                gb.SetBuildGridVisible(true);
            }

            gb.ResetGroundToDefault();
            bool ok = countOk && brush1Ok && brush3Ok && fillAllOk && saveRestoreOk;
            record("12 Non-Road Ground Materials, Multi-Brush Painting & Save/Load", ok,
                $"GroundStyles={gms?.Count ?? 0}/12, Brush1x1={brush1Ok}, Brush3x3={brush3Ok}, FillAll={fillAllOk}, SaveRestore={saveRestoreOk}");
        }

        private static void VerifyAnimalsAndHabitatsShowcase(
            GridBuildingController gb,
            S4SandboxController sandbox,
            TownCameraController camCtrl,
            string outDir,
            Action<string, bool, string> record)
        {
            gb.ClearAll(rebuildNavMesh: false);
            gb.ResetGroundToDefault();
            // Cozy showcase ground backdrop: CloverWildflower + SakuraGrass
            gb.TryFillGroundRect(new Vector2Int(8, 12), new Vector2Int(12, 5), "CloverWildflower");
            gb.TryFillGroundRect(new Vector2Int(8, 17), new Vector2Int(12, 3), "SakuraGrass");

            // Frame 2 Tuanzis neatly on left & right flanks so all 20 animals are 100% unobstructed
            var savedPos = new List<Vector3>();
            if (sandbox != null)
            {
                for (int i = 0; i < sandbox.Walkers.Count; i++)
                {
                    var w = sandbox.Walkers[i];
                    savedPos.Add(w != null ? w.transform.position : Vector3.zero);
                    if (w == null) continue;
                    if (i == 0) w.transform.position = new Vector3(-8.5f, 0f, -1.0f);
                    else if (i == 1) w.transform.position = new Vector3(8.5f, 0f, -1.0f);
                    else w.transform.position = new Vector3(-20f - i * 2f, 0f, -20f);
                }
            }

            string[] birds = { "N_Bird_Sparrow", "N_Bird_Robin", "N_Bird_Bluebird", "N_Bird_WhiteDove", "N_Bird_Parrot", "N_Bird_Owl" };
            string[] pets = { "N_Pet_Corgi", "N_Pet_Shiba", "N_Pet_CalicoCat", "N_Pet_OrangeCat", "N_Pet_LopBunny", "N_Pet_Hamster" };
            string[] farmWild = { "N_Farm_Hen", "N_Farm_Chick", "N_Farm_Duck", "N_Farm_DairyCow", "N_Farm_FluffySheep", "N_Farm_PinkPiglet", "N_Wild_Squirrel", "N_Wild_BabyDeer" };
            string[] habitats = { "E_Prop_ChickenCoop", "E_Prop_PetHouse", "E_Prop_BirdhousePost", "E_Prop_WaterTrough" };

            int placedBirds = 0, placedPets = 0, placedFarm = 0, placedHabitats = 0;

            // Back Row: 4 Animal Habitats
            int[] hx = { 21, 25, 29, 32 };
            for (int i = 0; i < habitats.Length; i++)
            {
                if (gb.TryPlaceDecor(habitats[i], new Vector2Int(hx[i], 34), 0, out _, out _)) placedHabitats++;
            }

            // Middle-Back Row: 8 Farm & Biome Animals
            for (int i = 0; i < farmWild.Length; i++)
            {
                if (gb.TryPlaceDecor(farmWild[i], new Vector2Int(20 + i * 2, 30), 0, out _, out _)) placedFarm++;
            }

            // Middle-Front Row: 6 Common Pets
            for (int i = 0; i < pets.Length; i++)
            {
                if (gb.TryPlaceDecor(pets[i], new Vector2Int(22 + i * 2, 27), 0, out _, out _)) placedPets++;
            }

            // Front Row: 6 Birds
            for (int i = 0; i < birds.Length; i++)
            {
                if (gb.TryPlaceDecor(birds[i], new Vector2Int(22 + i * 2, 24), 0, out _, out _)) placedBirds++;
            }

            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                gb.SetBuildGridVisible(false);
                var cam = camCtrl.ControlledCamera;
                cam.transform.position = new Vector3(0.0f, 9.8f, -13.5f);
                cam.transform.LookAt(new Vector3(0.0f, 0.45f, 1.5f));
                cam.fieldOfView = 35f;
                CaptureCameraPng(cam, 1280, 720, Path.Combine(outDir, "Review_S4_07_AnimalsBirdsAndHabitatsShowcase.png"));
                gb.SetBuildGridVisible(true);
            }

            if (sandbox != null)
            {
                for (int i = 0; i < sandbox.Walkers.Count && i < savedPos.Count; i++)
                {
                    if (sandbox.Walkers[i] != null) sandbox.Walkers[i].transform.position = savedPos[i];
                }
            }

            gb.ResetGroundToDefault();
            bool ok = placedBirds == 6 && placedPets == 6 && placedFarm == 8 && placedHabitats == 4;
            record("20 Town Animals (6 Birds + 6 Pets + 8 Farm/Wild) & 4 Habitat Props", ok,
                $"Birds={placedBirds}/6, Pets={placedPets}/6, FarmWild={placedFarm}/8, Habitats={placedHabitats}/4");
        }

        private static void VerifyIncrementalNavMeshAndPathing(
            GridBuildingController gb,
            S4SandboxController sandbox,
            TownCameraController camCtrl,
            string outDir,
            Action<string, bool, string> record)
        {
            gb.ClearAll(rebuildNavMesh: false);

            // Place B_TownPlaza (4x4 = 8x8m) across center at (12, 12) => covers [-4..+4, -4..+4]
            gb.TryPlaceBuilding("B_TownPlaza", 4, 0, new Vector2Int(12, 12), 0, false, out var plaza, out _);
            // Flanking cottages & glowing lamps placed cleanly clear of (-11,0,0) .. (+11,0,0) detour endpoints
            gb.TryPlaceBuilding("B_MushroomCottage", 2, 2, new Vector2Int(4, 15), 0, false, out _, out _);
            gb.TryPlaceBuilding("B_CozyBakery", 2, 1, new Vector2Int(21, 15), 0, false, out _, out _);

            // Paved Cobble road detour routing North of TownPlaza (pz = 17, px = 8..19, with N-S spurs at px=8 and px=19 down to pz=14)
            for (int px = 8; px <= 19; px++) gb.TryPaintRoad(new Vector2Int(px, 17), "Cobble", out _);
            for (int pz = 14; pz <= 16; pz++)
            {
                gb.TryPaintRoad(new Vector2Int(8, pz), "Cobble", out _);
                gb.TryPaintRoad(new Vector2Int(19, pz), "Cobble", out _);
            }
            // Lamps along the detour road
            gb.TryPlaceDecor("E_Lamp_DoublePlaza", new Vector2Int(20, 33), 0, out _, out _);
            gb.TryPlaceDecor("E_Lamp_DoublePlaza", new Vector2Int(36, 33), 0, out _, out _);
            gb.TryPlaceDecor("E_Lamp_MushroomGlow", new Vector2Int(28, 33), 0, out _, out _);
            gb.TryPlaceDecor("E_Lamp_FestivalArch", new Vector2Int(38, 30), 1, out _, out _);

            // 1. Rebuild NavMesh synchronously and inspect carving + detour path
            int prevCount = gb.NavMeshManager.RebuildCount;
            gb.NavMeshManager.ForceRebuildImmediate();
            bool rebuildTriggered = gb.NavMeshManager.RebuildCount > prevCount;

            bool centerCarved = !NavMesh.SamplePosition(Vector3.zero, out _, 0.45f, NavMesh.AllAreas);
            Vector3 startPt = new Vector3(-11f, 0f, 0f);
            Vector3 goalPt = new Vector3(11f, 0f, 0f);
            var path = new NavMeshPath();
            bool hasPath = NavMesh.CalculatePath(startPt, goalPt, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;

            // Verify every path segment stays outside the TownPlaza solid core ([-3.7, +3.7]^2) and routes along the North road (maxZ > 4.0)
            bool zeroWallClip = hasPath && path.corners.Length >= 3;
            float maxPathZ = float.MinValue;
            if (zeroWallClip)
            {
                for (int i = 0; i < path.corners.Length - 1; i++)
                {
                    Vector3 a = path.corners[i];
                    Vector3 b = path.corners[i + 1];
                    maxPathZ = Mathf.Max(maxPathZ, Mathf.Max(a.z, b.z));
                    for (int s = 0; s <= 10; s++)
                    {
                        Vector3 p = Vector3.Lerp(a, b, s / 10f);
                        if (Mathf.Abs(p.x) < 3.65f && Mathf.Abs(p.z) < 3.65f)
                        {
                            zeroWallClip = false;
                            break;
                        }
                    }
                }
            }
            bool usedRoadDetour = maxPathZ > 4.2f;

            // Capture Shot 5: Night Glow + NavMesh Path Beacons + 1.0m Tuanzi walking road detour!
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                sandbox.SetDayNightPreview(true);
                var markersRoot = new GameObject("_Temp_NavMarkers");
                var glowMat = AssetDatabase.LoadAssetAtPath<Material>(S4AssetImporter.FairyGlowMatPath);
                if (hasPath)
                {
                    for (int i = 0; i < path.corners.Length; i++)
                    {
                        var sp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        sp.transform.SetParent(markersRoot.transform, false);
                        sp.transform.position = path.corners[i] + new Vector3(0f, 0.28f, 0f);
                        sp.transform.localScale = Vector3.one * 0.42f;
                        UnityEngine.Object.DestroyImmediate(sp.GetComponent<Collider>());
                        sp.GetComponent<Renderer>().sharedMaterial = glowMat;
                    }
                }

                // Place a 1.0m Tuanzi right on the northern Cobble road detour!
                if (sandbox.Walkers.Count > 0 && sandbox.Walkers[0] != null)
                {
                    sandbox.Walkers[0].transform.position = new Vector3(0f, 0f, 7.0f);
                    sandbox.Walkers[0].transform.rotation = Quaternion.Euler(0f, 130f, 0f);
                }

                var cam = camCtrl.ControlledCamera;
                cam.transform.position = new Vector3(-2.5f, 14.5f, -18.5f);
                cam.transform.LookAt(new Vector3(0f, 1.2f, 2.5f));
                cam.fieldOfView = 36f;
                CaptureCameraPng(cam, 1280, 720, Path.Combine(outDir, "Review_S4_05_NightGlowAndNavDetour.png"));
                UnityEngine.Object.DestroyImmediate(markersRoot);
                sandbox.SetDayNightPreview(false);
            }

            // 2. Relocate TownPlaza away to (2, 2) -> old center (0,0,0) MUST reopen & new center (-20,0,-20) MUST carve!
            gb.TryRelocateBuilding(plaza, new Vector2Int(2, 2), 0, out _);
            gb.NavMeshManager.ForceRebuildImmediate();
            bool oldReopened = NavMesh.SamplePosition(Vector3.zero, out _, 0.45f, NavMesh.AllAreas);
            Vector3 newPlazaCenter = gb.Grid.GetPrimaryFootprintWorldCenter(new Vector2Int(2, 2), plaza.RotatedPrimarySize);
            bool newCarved = !NavMesh.SamplePosition(newPlazaCenter, out _, 0.45f, NavMesh.AllAreas);

            // 3. Demolish TownPlaza -> newPlazaCenter MUST reopen!
            gb.TryDemolishBuilding(plaza);
            gb.NavMeshManager.ForceRebuildImmediate();
            bool afterDemolishReopened = NavMesh.SamplePosition(newPlazaCenter, out _, 0.45f, NavMesh.AllAreas);

            bool ok = rebuildTriggered && centerCarved && hasPath && zeroWallClip && usedRoadDetour &&
                      oldReopened && newCarved && afterDemolishReopened;
            record("Incremental NavMesh Update & 1.0m Tuanzi Road Detour (Zero Wall Clip)", ok,
                $"Carved={centerCarved}, PathComplete={hasPath}, ZeroWallClip={zeroWallClip}, RoadDetourMaxZ={maxPathZ:F1}m, RelocateReopen={oldReopened && newCarved}, DemolishReopen={afterDemolishReopened}, LastBake={gb.NavMeshManager.LastRebuildDurationMs:F1}ms");
        }

        private static int CountBits(int m)
        {
            int c = 0;
            for (int i = 0; i < 4; i++) if ((m & (1 << i)) != 0) c++;
            return c;
        }

        private static void CaptureCameraPng(UnityEngine.Camera cam, int width, int height, string filePath)
        {
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();

            var prevActive = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = prevActive;

            File.WriteAllBytes(filePath, tex.EncodeToPNG());
            cam.targetTexture = prev;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
