using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TuanTuanTown.Camera;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.GrabPhysics;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.Sandbox.S8;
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
    public static class S8SandboxSetup
    {
        public const string TestScenePath = "Assets/_Project/Scenes/Tests/Test_S8_WorldLoop.unity";
        public const string TownScenePath = "Assets/_Project/Scenes/Town_S8.unity";
        public const string WorldLoopConfigPath = "Assets/_Project/ScriptableObjects/WorldLoopConfig_S8.asset";

        [MenuItem("TuanTuanTown/S8/1. Build Test_S8 & Town_S8 Scenes", false, 101)]
        public static void BuildAll()
        {
            var worldConfig = EnsureWorldLoopConfig();
            var catalog = S7SandboxSetup.Asset<GridBuildingCatalogSO>(S7SandboxSetup.GridCatalogPath);
            if (catalog.config != S7SandboxSetup.Asset<GridBuildingConfigSO>(S7SandboxSetup.GridConfigPath))
                throw new InvalidOperationException("GridBuildingCatalog_S7 must reference GridBuildingConfig_S7.");
            var pack2 = S7SandboxSetup.Asset<GridBuildingCatalogSO>(S7SandboxSetup.Pack2CatalogPath);
            var props = pack2.decorations.Select(decor => decor.decorId).ToArray();

            BuildScene(TestScenePath, props, worldConfig, isSandbox: true);
            BuildScene(TownScenePath, props, worldConfig, isSandbox: false);

            // Append Test_S8 and Town_S8 at the end while strictly preserving the existing first 8 scenes in order.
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
            Debug.Log($"[S8Setup] Built Test_S8 & Town_S8 scenes, {scenes.Count} build settings entries (first 8 preserved).");
        }

        public static void BuildAllFromBatchMode() => BuildAll();

        public static WorldLoopConfigSO EnsureWorldLoopConfig()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<WorldLoopConfigSO>(WorldLoopConfigPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<WorldLoopConfigSO>();
                cfg.PopulateDefaults();
                AssetDatabase.CreateAsset(cfg, WorldLoopConfigPath);
            }
            else if (cfg.techs == null || cfg.techs.Length < 4)
            {
                cfg.PopulateDefaults();
                EditorUtility.SetDirty(cfg);
            }
            return cfg;
        }

        private static void BuildScene(string path, string[] props, WorldLoopConfigSO worldConfig, bool isSandbox)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var catalog = S7SandboxSetup.Asset<GridBuildingCatalogSO>(S7SandboxSetup.GridCatalogPath);
            var sun = SetupLighting();

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Meadow 124 × 100";
            ground.transform.localScale = new Vector3(12.4f, 1f, 10f);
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
            camera.farClipPlane = 210f;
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
                planeWidthMeters: 124f,
                planeDepthMeters: 100f,
                playableHalfWidthMeters: 56f,
                playableHalfDepthMeters: 44f,
                fogStart: 52f,
                fogEnd: 145f,
                placePerimeterNature: true);

            var workforce = new GameObject("Workforce").AddComponent<TownWorkforceCoordinator>();
            workforce.Configure(
                S7SandboxSetup.Asset<TuanziProfessionCatalogSO>(S7SandboxSetup.ProfessionCatalogPath),
                S7SandboxSetup.Asset<TuanziNeedsConfigSO>(S5SandboxSetup.NeedsConfigPath),
                S7SandboxSetup.Asset<Material>(S2SandboxSetup.DropZoneMatPath));

            var economy = new GameObject("Economy").AddComponent<TownEconomyManager>();
            economy.SetConfig(S7SandboxSetup.Asset<EconomyConfigSO>(S7SandboxSetup.EconomyConfigPath));

            var worldLoop = new GameObject("WorldLoop").AddComponent<WorldLoopManager>();
            worldLoop.SetConfig(worldConfig);

            var residents = new GameObject("Tuanzi Residents").transform;
            var prefab = S7SandboxSetup.Asset<GameObject>(S5SandboxSetup.S5PrefabPath);
            var jobs = SpawnStarterResidents(grid, prefab, residents, isSandbox);
            var grabber = SetupGrabber(camera);

            var root = new GameObject(isSandbox ? "S8 WorldLoop Sandbox" : "Town S8 Controller");
            TownS8Controller town = isSandbox
                ? root.AddComponent<S8WorldLoopSandboxController>()
                : root.AddComponent<TownS8Controller>();
            town.Configure(grid, cameraController, grabber, workforce, economy, prefab.GetComponent<TuanziAIController>(), residents, jobs, props);
            town.ConfigureWorldLoop(worldLoop, worldConfig);
            town.SetUiIconSet(AssetDatabase.LoadAssetAtPath<CozyUiIconSetSO>(TuanTuanThumbnailBaker.IconSetAssetPath));
            town.ResetCamera();

            foreach (Transform child in grid.transform.Cast<Transform>().ToArray())
            {
                if (child.name.StartsWith("LockedZone_", StringComparison.Ordinal) || child.name.StartsWith("ZoneBoundaryStake_", StringComparison.Ordinal))
                    Object.DestroyImmediate(child.gameObject);
            }

            if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException($"Could not save {path}.");
            Debug.Log($"[S8Setup] {path}: {grid.BuildingCount} buildings, {grid.RoadCount} roads, {grid.DecorCount} decorations, {residents.childCount} residents.");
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
            RenderSettings.fogStartDistance = 46f;
            RenderSettings.fogEndDistance = 130f;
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
            grid.TryFillGroundRect(new Vector2Int(24, 19), new Vector2Int(11, 9), "CreamCourtyard");
            grid.TryFillGroundRect(new Vector2Int(18, 14), new Vector2Int(6, 6), "RichFarmSoil");
            grid.TryFillGroundRect(new Vector2Int(25, 13), new Vector2Int(5, 6), "MossyForest");
            grid.TryFillGroundRect(new Vector2Int(32, 14), new Vector2Int(5, 5), "SoftDirtPath");

            // Core town buildings + Research Institute for S8 Tech Tree!
            S7SandboxSetup.Place(grid, "B_MushroomCottage", 20, 22, 2, 0);
            S7SandboxSetup.Place(grid, "B_TownPlaza", 26, 23, 1, 0);
            S7SandboxSetup.Place(grid, "B_CozyBakery", 32, 22, 1, 0);
            S7SandboxSetup.Place(grid, "B_WheatFarm", 19, 15, 1, 0);
            S7SandboxSetup.Place(grid, "B_LumberCamp", 26, 14, 1, 0);
            S7SandboxSetup.Place(grid, "B_StoneQuarry", 33, 15, 1, 0);
            S7SandboxSetup.Place(grid, "B_ResearchInstitute", 19, 28, 2, 1);

            for (int x = 18; x <= 37; x++) S7SandboxSetup.Road(grid, x, 20, x >= 25 && x <= 30 ? "CreamPlaza" : "Cobble");
            for (int z = 16; z <= 27; z++) if (z != 20) S7SandboxSetup.Road(grid, 30, z, "WarmBrick");
            for (int x = 23; x <= 29; x++) S7SandboxSetup.Road(grid, x, 27, "WarmBrick");

            // Cozy streetlamps for dreamy night atmosphere
            S7SandboxSetup.Decor(grid, "E_Lamp_BoutiquePost", 45, 42);
            S7SandboxSetup.Decor(grid, "E_Lamp_BoutiquePost", 51, 42);
            S7SandboxSetup.Decor(grid, "E_Lamp_CanteenLanternPost", 65, 42);
            S7SandboxSetup.Decor(grid, "E_Lamp_CanteenLanternPost", 71, 42);
            S7SandboxSetup.Decor(grid, "E_Lamp_CommercialString", 52, 40);
            S7SandboxSetup.Decor(grid, "E_Lamp_BoutiquePost", 47, 56);

            // Props, waterwheel (spins in wind!), nature & critters
            S7SandboxSetup.Decor(grid, "E_Prop_ParkBench", 57, 42);
            S7SandboxSetup.Decor(grid, "E_Prop_MailboxPost", 63, 42);
            S7SandboxSetup.Decor(grid, "E_Prop_OreCrateCart", 72, 37);
            S7SandboxSetup.Decor(grid, "E_Prop_DessertSignboard", 67, 43);
            S7SandboxSetup.Decor(grid, "E_Prop_FarmWaterwheel", 47, 36);
            S7SandboxSetup.Decor(grid, "E_Tree_SakuraBloom", 38, 49);
            S7SandboxSetup.Decor(grid, "E_Tree_PineTall", 78, 35);
            S7SandboxSetup.Decor(grid, "N_Farm_Hen", 42, 38);
            S7SandboxSetup.Decor(grid, "N_Pet_Corgi", 59, 38);

            if (!isSandbox) return;

            // Extra buildings in Test_S8_WorldLoop sandbox to showcase Orchard rain boost + Workshop wind boost + Cafe
            S7SandboxSetup.Place(grid, "B_StrawberryOrchard", 25, 29, 2, 0);
            S7SandboxSetup.Place(grid, "B_CraftWorkshop", 32, 29, 2, 2);
            S7SandboxSetup.Decor(grid, "E_Prop_CafeUmbrellaSet", 70, 55);
        }

        private static string[] SpawnStarterResidents(GridBuildingController grid, GameObject prefab, Transform root, bool isSandbox)
        {
            string[] names = isSandbox
                ? new[] { "木工芽芽", "麦田笨笨", "烘焙糖糖", "采石团团", "学者星星", "果农莓莓", "镇民糯米", "镇民布丁" }
                : new[] { "木工芽芽", "麦田笨笨", "烘焙糖糖", "采石团团", "镇民糯米", "镇民布丁" };
            string[] jobs = isSandbox
                ? new[] { "B_LumberCamp", "B_WheatFarm", "B_CozyBakery", "B_StoneQuarry", "B_ResearchInstitute", "B_StrawberryOrchard", "", "" }
                : new[] { "B_LumberCamp", "B_WheatFarm", "B_CozyBakery", "B_StoneQuarry", "", "" };
            var locations = isSandbox
                ? new[] { new Vector2(-4, -11), new Vector2(-12, -8), new Vector2(11, -2), new Vector2(13, -7), new Vector2(-12, 8), new Vector2(0, 8), new Vector2(-2, -5), new Vector2(3, -5) }
                : new[] { new Vector2(-4, -11), new Vector2(-12, -8), new Vector2(11, -2), new Vector2(13, -7), new Vector2(-2, -5), new Vector2(3, -5) };

            for (int i = 0; i < names.Length; i++)
            {
                var desired = new Vector3(locations[i].x, 0, locations[i].y);
                if (!TuanziAIController.TryFindNearestWalkablePosition(desired, grid.CurrentWorldMin, grid.CurrentWorldMax, out var safe))
                    throw new InvalidOperationException($"No NavMesh spawn for S8 resident {i + 1}.");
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
