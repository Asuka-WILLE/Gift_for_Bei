using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TuanTuanTown.Camera;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.GrabPhysics;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.Sandbox.S9;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.TuanziVisual;
using TuanTuanTown.UIAudioPolish;
using TuanTuanTown.WorldLoop;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace TuanTuanTown.Editor
{
    public static class S9SandboxSetup
    {
        public const string TestScenePath = "Assets/_Project/Scenes/Tests/Test_S9_WonderAndPack3.unity";
        public const string TownScenePath = "Assets/_Project/Scenes/Town_S9.unity";

        [MenuItem("TuanTuanTown/S9/2. Build Test_S9 & Town_S9 Scenes", false, 111)]
        public static void BuildAll()
        {
            var worldConfig = S8SandboxSetup.EnsureWorldLoopConfig();
            var catalog = S7SandboxSetup.Asset<GridBuildingCatalogSO>(S9AssetImporter.S9GridCatalogPath);
            if (catalog.config != S7SandboxSetup.Asset<GridBuildingConfigSO>(S9AssetImporter.S9GridConfigPath))
                throw new InvalidOperationException("GridBuildingCatalog_S9 must reference GridBuildingConfig_S9.");
            var pack2 = S7SandboxSetup.Asset<GridBuildingCatalogSO>(S7SandboxSetup.Pack2CatalogPath);
            var props = pack2.decorations.Select(d => d.decorId).ToArray();

            BuildScene(TestScenePath, props, worldConfig, isSandbox: true);
            BuildScene(TownScenePath, props, worldConfig, isSandbox: false);

            // Append Test_S9 and Town_S9 at the end while strictly preserving the existing first 10 scenes (S1~S8).
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (string path in new[] { TestScenePath, TownScenePath })
            {
                int index = scenes.FindIndex(scene => scene.path == path);
                var entry = new EditorBuildSettingsScene(path, true);
                if (index < 0) scenes.Add(entry);
                else scenes[index] = entry;
            }
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log($"[S9Setup] Built Test_S9 & Town_S9 scenes, {scenes.Count} build settings entries (first 10 preserved).");
        }

        public static void BuildAllFromBatchMode() => BuildAll();

        private static void BuildScene(string path, string[] props, WorldLoopConfigSO worldConfig, bool isSandbox)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var catalog = S7SandboxSetup.Asset<GridBuildingCatalogSO>(S9AssetImporter.S9GridCatalogPath);
            var sun = SetupLighting();

            // 148m x 124m meadow covering the full 68x56 primary grid (136x112m) + scenic rim
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Meadow 148 × 124";
            ground.transform.localScale = new Vector3(14.8f, 1f, 12.4f);
            var groundRenderer = ground.GetComponent<Renderer>();
            groundRenderer.sharedMaterial = S7SandboxSetup.Asset<Material>(S4AssetImporter.MeadowS4MatPath);
            Object.DestroyImmediate(ground.GetComponent<MeshCollider>());
            var collider = ground.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, -0.05f, 0f);
            collider.size = new Vector3(10f, 0.1f, 10f);

            var cameraObject = new GameObject("Main Camera", typeof(UnityEngine.Camera), typeof(AudioListener), typeof(UniversalAdditionalCameraData));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<UnityEngine.Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.81f, 0.91f, 0.98f);
            camera.nearClipPlane = 0.2f;
            camera.farClipPlane = 240f;
            camera.GetUniversalAdditionalCameraData().antialiasing = AntialiasingMode.None;
            var cameraController = cameraObject.AddComponent<TownCameraController>();
            cameraController.SetConfig(S7SandboxSetup.Asset<TownCameraConfig>(S4SandboxSetup.S4CameraConfigPath));

            var gridObject = new GameObject("Town Grid", typeof(TownNavMeshManager), typeof(PlacementPreviewController), typeof(TownGroundPaintController));
            var groundPaint = gridObject.GetComponent<TownGroundPaintController>();
            groundPaint.Initialize(groundRenderer, catalog.config);
            var grid = gridObject.AddComponent<GridBuildingController>();
            grid.SetCatalog(catalog);
            PopulateStarter(grid, isSandbox);
            grid.SetBuildGridVisible(false);
            BakeNavigation(grid, path);

            CozyDioramaLightingSetup.ApplyToScene(
                sun,
                camera,
                planeWidthMeters: 148f,
                planeDepthMeters: 124f,
                playableHalfWidthMeters: 68f,
                playableHalfDepthMeters: 56f,
                fogStart: 58f,
                fogEnd: 175f,
                placePerimeterNature: true);

            var workforce = new GameObject("Workforce").AddComponent<TownWorkforceCoordinator>();
            workforce.Configure(
                S7SandboxSetup.Asset<TuanziProfessionCatalogSO>(S9AssetImporter.S9ProfessionCatalogPath),
                S7SandboxSetup.Asset<TuanziNeedsConfigSO>(S5SandboxSetup.NeedsConfigPath),
                S7SandboxSetup.Asset<Material>(S2SandboxSetup.DropZoneMatPath));

            var economy = new GameObject("Economy").AddComponent<TownEconomyManager>();
            economy.SetConfig(S7SandboxSetup.Asset<EconomyConfigSO>(S9AssetImporter.S9EconomyConfigPath));

            var worldLoopGo = new GameObject("WorldLoop");
            var worldLoop = worldLoopGo.AddComponent<WorldLoopManager>();
            worldLoop.SetConfig(worldConfig);
            var wonder = worldLoopGo.AddComponent<WonderAndCelebrationController>();

            var residents = new GameObject("Tuanzi Residents").transform;
            var prefab = S7SandboxSetup.Asset<GameObject>(S5SandboxSetup.S5PrefabPath);
            var jobs = SpawnStarterResidents(grid, prefab, residents, isSandbox);
            var grabber = SetupGrabber(camera);

            var root = new GameObject(isSandbox ? "S9 Wonder & Pack3 Sandbox" : "Town S9 Controller");
            TownS9Controller town = isSandbox
                ? root.AddComponent<S9WonderSandboxController>()
                : root.AddComponent<TownS9Controller>();
            town.Configure(grid, cameraController, grabber, workforce, economy, prefab.GetComponent<TuanziAIController>(), residents, jobs, props);
            town.ConfigureWorldLoop(worldLoop, worldConfig);
            town.ConfigureWonder(wonder);
            town.SetUiIconSet(AssetDatabase.LoadAssetAtPath<CozyUiIconSetSO>(TuanTuanThumbnailBaker.IconSetAssetPath));
            town.ResetCamera();

            foreach (Transform child in grid.transform.Cast<Transform>().ToArray())
            {
                if (child.name.StartsWith("LockedZone_", StringComparison.Ordinal) || child.name.StartsWith("ZoneBoundaryStake_", StringComparison.Ordinal))
                    Object.DestroyImmediate(child.gameObject);
            }

            if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException($"Could not save {path}.");
            Debug.Log($"[S9Setup] {path}: {grid.BuildingCount} buildings, {grid.RoadCount} roads, {grid.DecorCount} decorations, {residents.childCount} residents.");
        }

        private static Light SetupLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.85f, 0.93f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.95f, 0.96f, 0.92f);
            RenderSettings.ambientGroundColor = new Color(0.66f, 0.76f, 0.59f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.81f, 0.91f, 0.96f);
            RenderSettings.fogStartDistance = 54f;
            RenderSettings.fogEndDistance = 165f;
            var sun = new GameObject("Soft Sunlight").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.84f);
            sun.intensity = 1.12f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.68f;
            sun.transform.rotation = Quaternion.Euler(47f, -36f, 0f);
            return sun;
        }

        private static void PopulateStarter(GridBuildingController grid, bool isSandbox)
        {
            // Grid origin is (-68, 0, -56); Tier 1 Core rect is (20, 14) size (28, 28) -> world [-28, 28] x [-28, 28]!
            // Offset relative to S7/S8 (14, 8): dx = +6, dz = +6 so world positions match identical cozy layout!
            const int dx = 6;
            const int dz = 6;

            if (isSandbox)
            {
                // Unlock all 4 zones in Test_S9 sandbox so Pack3 & Wonder Highlands are immediately walkable!
                grid.SetUnlockedZoneTier(grid.MaxTier, rebuildNavMesh: false);
            }

            grid.TryFillGroundRect(new Vector2Int(24 + dx, 19 + dz), new Vector2Int(11, 9), "CreamCourtyard");
            grid.TryFillGroundRect(new Vector2Int(18 + dx, 14 + dz), new Vector2Int(6, 6), "RichFarmSoil");
            grid.TryFillGroundRect(new Vector2Int(25 + dx, 13 + dz), new Vector2Int(5, 6), "MossyForest");
            grid.TryFillGroundRect(new Vector2Int(32 + dx, 14 + dz), new Vector2Int(5, 5), "SoftDirtPath");

            // 1★ Starter Core (fits cleanly inside Tier 1 rect [20..47, 14..41])
            S7SandboxSetup.Place(grid, "B_MushroomCottage", 20 + dx, 22 + dz, 2, 0);
            S7SandboxSetup.Place(grid, "B_TownPlaza", 26 + dx, 23 + dz, 1, 0);
            S7SandboxSetup.Place(grid, "B_CozyBakery", 32 + dx, 22 + dz, 1, 0);
            S7SandboxSetup.Place(grid, "B_WheatFarm", 19 + dx, 15 + dz, 1, 0);
            S7SandboxSetup.Place(grid, "B_LumberCamp", 26 + dx, 14 + dz, 1, 0);
            S7SandboxSetup.Place(grid, "B_StoneQuarry", 33 + dx, 15 + dz, 1, 0);
            S7SandboxSetup.Place(grid, "B_ResearchInstitute", 19 + dx, 28 + dz, 2, 1);

            for (int x = 18; x <= 37; x++) S7SandboxSetup.Road(grid, x + dx, 20 + dz, x >= 25 && x <= 30 ? "CreamPlaza" : "Cobble");
            for (int z = 16; z <= 27; z++) if (z != 20) S7SandboxSetup.Road(grid, 30 + dx, z + dz, "WarmBrick");
            for (int x = 23; x <= 29; x++) S7SandboxSetup.Road(grid, x + dx, 27 + dz, "WarmBrick");

            // Sub-grid offset = (dx*2, dz*2) = (12, 12)
            const int sdx = dx * 2;
            const int sdz = dz * 2;
            S7SandboxSetup.Decor(grid, "E_Lamp_BoutiquePost", 45 + sdx, 42 + sdz);
            S7SandboxSetup.Decor(grid, "E_Lamp_BoutiquePost", 51 + sdx, 42 + sdz);
            S7SandboxSetup.Decor(grid, "E_Lamp_CanteenLanternPost", 65 + sdx, 42 + sdz);
            S7SandboxSetup.Decor(grid, "E_Lamp_CanteenLanternPost", 71 + sdx, 42 + sdz);
            S7SandboxSetup.Decor(grid, "E_Lamp_CommercialString", 52 + sdx, 40 + sdz);
            S7SandboxSetup.Decor(grid, "E_Lamp_BoutiquePost", 47 + sdx, 56 + sdz);
            S7SandboxSetup.Decor(grid, "E_Prop_ParkBench", 57 + sdx, 42 + sdz);
            S7SandboxSetup.Decor(grid, "E_Prop_MailboxPost", 63 + sdx, 42 + sdz);
            S7SandboxSetup.Decor(grid, "E_Prop_FarmWaterwheel", 47 + sdx, 36 + sdz);
            S7SandboxSetup.Decor(grid, "E_Tree_SakuraBloom", 38 + sdx, 49 + sdz);
            S7SandboxSetup.Decor(grid, "E_Tree_PineTall", 78 + sdx, 35 + sdz);
            S7SandboxSetup.Decor(grid, "N_Farm_Hen", 42 + sdx, 38 + sdz);
            S7SandboxSetup.Decor(grid, "N_Pet_Corgi", 59 + sdx, 38 + sdz);

            if (!isSandbox) return;

            // Test_S9_WonderAndPack3 Showcase Boulevard: All 5 Pack3 buildings + Wonder Highlands!
            grid.TryFillGroundRect(new Vector2Int(20, 38), new Vector2Int(28, 12), "CreamCourtyard");
            for (int x = 20; x <= 47; x++) S7SandboxSetup.Road(grid, x, 37, "CreamPlaza");

            S7SandboxSetup.Place(grid, "B_GardenVilla", 21, 39, 4, 0);
            S7SandboxSetup.Place(grid, "B_FineCraftFactory", 26, 39, 4, 0);
            // Dream Ferris Wheel (8x8) perched on the Wonder Highlands center (starts at Stage 1 ready to build 1->2->3!)
            S7SandboxSetup.Place(grid, "B_DreamFerrisWheel", 31, 41, 1, 0);
            S7SandboxSetup.Place(grid, "B_OnsenBathhouse", 40, 39, 4, 0);
            S7SandboxSetup.Place(grid, "B_ClawArcade", 46, 39, 4, 0);

            // Boulevard streetlamps flanking the Pack3 & Wonder plaza
            for (int lx = 46; lx <= 94; lx += 12)
            {
                S7SandboxSetup.Decor(grid, "E_Lamp_BoutiquePost", lx, 76);
            }
        }

        private static string[] SpawnStarterResidents(GridBuildingController grid, GameObject prefab, Transform root, bool isSandbox)
        {
            string[] names = isSandbox
                ? new[] { "木工芽芽", "麦田笨笨", "烘焙糖糖", "采石团团", "工艺星辰", "汤客团子", "电玩糯米", "庄园布丁", "庆典小花", "市民圆圆" }
                : new[] { "木工芽芽", "麦田笨笨", "烘焙糖糖", "采石团团", "镇民糯米", "镇民布丁" };
            string[] jobs = isSandbox
                ? new[] { "B_LumberCamp", "B_WheatFarm", "B_CozyBakery", "B_StoneQuarry", "B_FineCraftFactory", "B_OnsenBathhouse", "B_ClawArcade", "", "", "" }
                : new[] { "B_LumberCamp", "B_WheatFarm", "B_CozyBakery", "B_StoneQuarry", "", "" };
            var locations = isSandbox
                ? new[]
                {
                    new Vector2(-4, -11), new Vector2(-12, -8), new Vector2(11, -2), new Vector2(13, -7),
                    new Vector2(-12, 18), new Vector2(16, 18), new Vector2(26, 18), new Vector2(-20, 18),
                    new Vector2(2, 18), new Vector2(6, 18)
                }
                : new[]
                {
                    new Vector2(-4, -11), new Vector2(-12, -8), new Vector2(11, -2), new Vector2(13, -7),
                    new Vector2(-2, -5), new Vector2(3, -5)
                };

            for (int i = 0; i < names.Length; i++)
            {
                var desired = new Vector3(locations[i].x, 0, locations[i].y);
                if (!TuanziAIController.TryFindNearestWalkablePosition(desired, grid.CurrentWorldMin, grid.CurrentWorldMax, out var safe))
                    throw new InvalidOperationException($"No NavMesh spawn for S9 resident {i + 1}.");
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
                go.transform.SetPositionAndRotation(safe, Quaternion.Euler(0f, 180f, 0f));
                go.GetComponent<TuanziVisualFacade>().ConfigureAppearance(names[i], TuanziExpressionController.TuanziExpression.Happy,
                    (TuanziExpressionController.CandyTintPreset)(i % 6));
                PrefabUtility.RecordPrefabInstancePropertyModifications(go.GetComponent<TuanziVisualFacade>());
                PrefabUtility.RecordPrefabInstancePropertyModifications(go.GetComponent<TuanziExpressionController>());
            }
            return jobs;
        }

        private static GodHandGrabber SetupGrabber(UnityEngine.Camera camera)
        {
            var root = new GameObject("God Hand");
            var grabber = root.AddComponent<GodHandGrabber>();
            var line = new GameObject("Trajectory Arc").AddComponent<LineRenderer>();
            line.transform.SetParent(root.transform, false);
            line.sharedMaterial = S7SandboxSetup.Asset<Material>(S2SandboxSetup.TrajectoryArcMatPath);
            line.startWidth = 0.10f;
            line.endWidth = 0.06f;
            line.numCornerVertices = line.numCapVertices = 4;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.enabled = false;
            var ring = GameObject.CreatePrimitive(PrimitiveType.Quad);
            ring.name = "Landing Reticle";
            ring.transform.SetParent(root.transform, false);
            ring.transform.SetPositionAndRotation(Vector3.up * 0.03f, Quaternion.Euler(90f, 0f, 0f));
            ring.transform.localScale = new Vector3(1.55f, 1.55f, 1f);
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            var renderer = ring.GetComponent<Renderer>();
            renderer.sharedMaterial = S7SandboxSetup.Asset<Material>(S2SandboxSetup.LandingReticleMatPath);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.enabled = false;
            var serialized = new SerializedObject(grabber);
            serialized.FindProperty("raycastCamera").objectReferenceValue = camera;
            serialized.FindProperty("config").objectReferenceValue = S7SandboxSetup.Asset<GrabPhysicsConfig>(S5SandboxSetup.GrabConfigS5Path);
            serialized.FindProperty("trajectoryLine").objectReferenceValue = line;
            serialized.FindProperty("landingRingRenderer").objectReferenceValue = renderer;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return grabber;
        }

        private static void BakeNavigation(GridBuildingController grid, string scenePath)
        {
            var nav = grid.NavMeshManager;
            nav.ForceRebuildImmediate();
            var surface = nav.Surface;
            var baked = surface.navMeshData;
            if (baked == null || NavMesh.CalculateTriangulation().vertices.Length == 0)
                throw new InvalidOperationException($"No NavMesh was baked for {scenePath}.");
            string navPath = scenePath.Replace(".unity", "_NavMesh.asset");
            baked.name = Path.GetFileNameWithoutExtension(navPath);
            var existing = AssetDatabase.LoadAssetAtPath<NavMeshData>(navPath);
            if (existing == null) AssetDatabase.CreateAsset(baked, navPath);
            else
            {
                surface.RemoveData();
                EditorUtility.CopySerialized(baked, existing);
                EditorUtility.SetDirty(existing);
                surface.navMeshData = existing;
                surface.AddData();
                Object.DestroyImmediate(baked);
            }
        }
    }
}
