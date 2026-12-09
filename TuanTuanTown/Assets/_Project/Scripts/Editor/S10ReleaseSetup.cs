using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TuanTuanTown.Camera;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.GrabPhysics;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.Sandbox.S10;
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
    /// <summary>
    /// S10 Release Scene Builder:
    /// * Builds Assets/_Project/Scenes/MainMenu.unity (Live 3D miniature stage + rotating Ferris Wheel + 6 Tuanzis + MainMenuController + AudioMixer).
    /// * Builds Assets/_Project/Scenes/Town_Release.unity (Full 1★~5★ playable release town + AudioMixer + Encyclopedia/Achievements + Customize + PhotoMode + Tutorial).
    /// * Appends MainMenu &amp; Town_Release at the END of EditorBuildSettings.scenes, strictly preserving existing indices 0..11 (S1~S9).
    /// </summary>
    public static class S10ReleaseSetup
    {
        public const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        public const string TownReleaseScenePath = "Assets/_Project/Scenes/Town_Release.unity";

        [MenuItem("TuanTuanTown/S10/2. Build MainMenu & Town_Release Scenes", false, 121)]
        public static void BuildAll()
        {
            S10AudioSetup.SetupAudioAssets();
            S10BuildPipeline.EnsureAlwaysIncludedShaders();

            var pack2 = S7SandboxSetup.Asset<GridBuildingCatalogSO>(S7SandboxSetup.Pack2CatalogPath);
            var props = pack2.decorations.Select(d => d.decorId).ToArray();

            BuildMainMenuScene();
            BuildTownReleaseScene(props);

            // Strictly preserve existing first 12 scenes (S1~S9) and append MainMenu + Town_Release at the end!
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (string path in new[] { MainMenuScenePath, TownReleaseScenePath })
            {
                int index = scenes.FindIndex(s => s.path == path);
                var entry = new EditorBuildSettingsScene(path, true);
                if (index < 0) scenes.Add(entry);
                else scenes[index] = entry;
            }
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log($"[S10Setup] Built MainMenu & Town_Release scenes, {scenes.Count} EditorBuildSettings entries (first 12 preserved).");
        }

        public static void BuildAllFromBatchMode() => BuildAll();

        // -------------------------------------------------------------------
        // MainMenu.unity: Live 3D Miniature Stage + Rotating Ferris Wheel
        // -------------------------------------------------------------------

        private static void BuildMainMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var catalog = S7SandboxSetup.Asset<GridBuildingCatalogSO>(S9AssetImporter.S9GridCatalogPath);
            var audioBank = S7SandboxSetup.Asset<TownAudioBankSO>(S10AudioSetup.AudioBankAssetPath);
            var iconSet = AssetDatabase.LoadAssetAtPath<CozyUiIconSetSO>(TuanTuanThumbnailBaker.IconSetAssetPath);
            var sun = SetupSunlight();

            // Lush miniature meadow (84m x 84m)
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "MainMenu_Meadow";
            ground.transform.localScale = new Vector3(8.4f, 1f, 8.4f);
            ground.GetComponent<Renderer>().sharedMaterial = S7SandboxSetup.Asset<Material>(S4AssetImporter.MeadowS4MatPath);

            var cameraGo = new GameObject("Main Camera", typeof(UnityEngine.Camera), typeof(AudioListener), typeof(UniversalAdditionalCameraData));
            cameraGo.tag = "MainCamera";
            var cam = cameraGo.GetComponent<UnityEngine.Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.81f, 0.91f, 0.98f);
            cam.fieldOfView = 35f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 200f;
            cam.GetUniversalAdditionalCameraData().antialiasing = AntialiasingMode.None;

            CozyDioramaLightingSetup.ApplyToScene(
                sun,
                cam,
                planeWidthMeters: 84f,
                planeDepthMeters: 84f,
                playableHalfWidthMeters: 30f,
                playableHalfDepthMeters: 30f,
                fogStart: 42f,
                fogEnd: 125f,
                placePerimeterNature: true);

            var stageRoot = new GameObject("MiniatureStage").transform;

            // Hero Centerpiece: Stage 3 Dream Ferris Wheel (rotating live on title screen!)
            GameObject wheelPrefab = catalog.FindBuilding("B_DreamFerrisWheel").GetPrefab(3, 0);
            GameObject wheelInst = (GameObject)PrefabUtility.InstantiatePrefab(wheelPrefab, stageRoot);
            wheelInst.transform.SetPositionAndRotation(new Vector3(4.5f, 0f, 8.5f), Quaternion.Euler(0f, 180f, 0f));
            Transform rotor = wheelInst.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name.StartsWith("WheelRotor", StringComparison.Ordinal));

            // Cozy surrounding hero buildings
            SpawnStageBuilding(catalog, "B_TownPlaza", 2, 0, new Vector3(4.5f, 0f, -1.5f), 0f, stageRoot);
            SpawnStageBuilding(catalog, "B_MushroomCottage", 3, 0, new Vector3(-3.8f, 0f, 2.0f), 18f, stageRoot);
            SpawnStageBuilding(catalog, "B_CozyBakery", 3, 1, new Vector3(12.2f, 0f, 1.2f), -16f, stageRoot);
            SpawnStageBuilding(catalog, "B_CornerCafe", 3, 0, new Vector3(11.6f, 0f, -6.5f), -32f, stageRoot);
            SpawnStageBuilding(catalog, "B_OnsenBathhouse", 4, 0, new Vector3(-5.2f, 0f, 10.5f), 22f, stageRoot);

            // Trees, streetlamps, and cute pets around the plaza
            SpawnStageDecor(catalog, "E_Tree_SakuraBloom", new Vector3(-1.5f, 0f, -6.2f), 20f, stageRoot);
            SpawnStageDecor(catalog, "E_Tree_SakuraBloom", new Vector3(13.8f, 0f, 7.6f), -35f, stageRoot);
            SpawnStageDecor(catalog, "E_Tree_RoundOak", new Vector3(-8.5f, 0f, -3.5f), 10f, stageRoot);
            SpawnStageDecor(catalog, "E_Lamp_BoutiquePost", new Vector3(0.5f, 0f, -3.5f), 0f, stageRoot);
            SpawnStageDecor(catalog, "E_Lamp_BoutiquePost", new Vector3(8.5f, 0f, -3.5f), 0f, stageRoot);
            SpawnStageDecor(catalog, "E_Prop_ParkBench", new Vector3(4.5f, 0f, -5.8f), 0f, stageRoot);
            SpawnStageDecor(catalog, "N_Pet_Corgi", new Vector3(6.2f, 0f, -4.6f), 210f, stageRoot);
            SpawnStageDecor(catalog, "N_Pet_OrangeCat", new Vector3(2.4f, 0f, -4.9f), 150f, stageRoot);

            // 6 lively showcase Tuanzis (using Tuanzi_Base visual prefab — no NavMeshAgent needed on menu stage!)
            var tuanziPrefab = S7SandboxSetup.Asset<GameObject>(S1SandboxSetup.PrefabPath);
            var profCatalog = S7SandboxSetup.Asset<TuanziProfessionCatalogSO>(S9AssetImporter.S9ProfessionCatalogPath);
            var stageTuanzis = new List<Transform>();
            Vector3[] tPos =
            {
                new Vector3(2.0f, 0f, -3.2f),
                new Vector3(3.6f, 0f, -4.0f),
                new Vector3(5.2f, 0f, -3.6f),
                new Vector3(7.0f, 0f, -3.0f),
                new Vector3(1.2f, 0f, 2.2f),
                new Vector3(8.2f, 0f, 2.5f)
            };
            TuanziPlantId[] tPlants =
            {
                TuanziPlantId.Sprout, TuanziPlantId.Clover, TuanziPlantId.Daisy,
                TuanziPlantId.Mushroom, TuanziPlantId.Strawberry, TuanziPlantId.Sunflower
            };
            string[] tNames = { "糖糖", "笨笨", "团团", "糯米", "泡芙", "布丁" };

            for (int i = 0; i < tPos.Length; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(tuanziPrefab, stageRoot);
                go.transform.SetPositionAndRotation(tPos[i], Quaternion.Euler(0f, 180f + (i - 2.5f) * 14f, 0f));
                var facade = go.GetComponent<TuanziVisualFacade>();
                facade.ConfigureAppearance(
                    tNames[i],
                    i % 2 == 0 ? TuanziExpressionController.TuanziExpression.Happy : TuanziExpressionController.TuanziExpression.Default,
                    (TuanziExpressionController.CandyTintPreset)(i % 6),
                    TuanziVisualFacade.TuanziAnimState.Idle,
                    i * 0.17f);
                var wardrobe = go.AddComponent<TuanziWardrobe>();
                wardrobe.EnsureInitialized(facade, profCatalog);
                wardrobe.EquipPlant(tPlants[i], true);
                stageTuanzis.Add(go.transform);
            }

            var pivotGo = new GameObject("MenuCameraPivot");
            pivotGo.transform.position = new Vector3(4.5f, 1.8f, 1.5f);

            var audioGo = new GameObject("TownAudioController");
            var audioCtrl = audioGo.AddComponent<TownAudioController>();
            audioCtrl.SetAudioBank(audioBank);

            var menuRoot = new GameObject("MainMenuController");
            var menuCtrl = menuRoot.AddComponent<MainMenuController>();
            menuCtrl.ConfigureStage(cam, pivotGo.transform, rotor, stageTuanzis.ToArray(), audioBank, iconSet);

            if (!EditorSceneManager.SaveScene(scene, MainMenuScenePath))
                throw new IOException($"Could not save {MainMenuScenePath}.");
            Debug.Log($"[S10Setup] Saved {MainMenuScenePath} with live 3D miniature stage & 6 showcase Tuanzis.");
        }

        // -------------------------------------------------------------------
        // Town_Release.unity: Complete 1★~5★ Playable Release Town
        // -------------------------------------------------------------------

        private static void BuildTownReleaseScene(string[] props)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var catalog = S7SandboxSetup.Asset<GridBuildingCatalogSO>(S9AssetImporter.S9GridCatalogPath);
            var worldConfig = S8SandboxSetup.EnsureWorldLoopConfig();
            var audioBank = S7SandboxSetup.Asset<TownAudioBankSO>(S10AudioSetup.AudioBankAssetPath);
            var iconSet = AssetDatabase.LoadAssetAtPath<CozyUiIconSetSO>(TuanTuanThumbnailBaker.IconSetAssetPath);
            var sun = SetupSunlight();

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
            PopulateReleaseStarter(grid);
            grid.SetBuildGridVisible(false);
            BakeNavigation(grid, TownReleaseScenePath);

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

            var audioGo = new GameObject("TownAudioController");
            var audioCtrl = audioGo.AddComponent<TownAudioController>();
            audioCtrl.SetAudioBank(audioBank);

            var residents = new GameObject("Tuanzi Residents").transform;
            var prefab = S7SandboxSetup.Asset<GameObject>(S5SandboxSetup.S5PrefabPath);
            var jobs = SpawnReleaseResidents(grid, prefab, residents);
            var grabber = SetupGrabber(camera);

            var root = new GameObject("Town Release Controller");
            var town = root.AddComponent<TownReleaseController>();
            town.Configure(grid, cameraController, grabber, workforce, economy, prefab.GetComponent<TuanziAIController>(), residents, jobs, props);
            town.ConfigureWorldLoop(worldLoop, worldConfig);
            town.ConfigureWonder(wonder);
            town.ConfigureAudioBank(audioBank);
            town.SetUiIconSet(iconSet);
            town.ResetCamera();

            foreach (Transform child in grid.transform.Cast<Transform>().ToArray())
            {
                if (child.name.StartsWith("LockedZone_", StringComparison.Ordinal) || child.name.StartsWith("ZoneBoundaryStake_", StringComparison.Ordinal))
                    Object.DestroyImmediate(child.gameObject);
            }

            if (!EditorSceneManager.SaveScene(scene, TownReleaseScenePath))
                throw new IOException($"Could not save {TownReleaseScenePath}.");
            Debug.Log($"[S10Setup] Saved {TownReleaseScenePath}: {grid.BuildingCount} buildings, {grid.RoadCount} roads, {grid.DecorCount} decorations, {residents.childCount} residents.");
        }

        // -------------------------------------------------------------------
        // Helpers
        // -------------------------------------------------------------------

        private static void SpawnStageBuilding(GridBuildingCatalogSO catalog, string id, int level, int variant, Vector3 pos, float yaw, Transform parent)
        {
            var def = catalog.FindBuilding(id);
            var prefab = def?.GetPrefab(level, variant);
            if (prefab == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        }

        private static void SpawnStageDecor(GridBuildingCatalogSO catalog, string id, Vector3 pos, float yaw, Transform parent)
        {
            var def = catalog.decorations.FirstOrDefault(d => d != null && d.decorId == id);
            if (def == null || def.prefab == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(def.prefab, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        }

        private static Light SetupSunlight()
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

        private static void PopulateReleaseStarter(GridBuildingController grid)
        {
            const int dx = 6;
            const int dz = 6;

            grid.TryFillGroundRect(new Vector2Int(24 + dx, 19 + dz), new Vector2Int(11, 9), "CreamCourtyard");
            grid.TryFillGroundRect(new Vector2Int(18 + dx, 14 + dz), new Vector2Int(6, 6), "RichFarmSoil");
            grid.TryFillGroundRect(new Vector2Int(25 + dx, 13 + dz), new Vector2Int(5, 6), "MossyForest");
            grid.TryFillGroundRect(new Vector2Int(32 + dx, 14 + dz), new Vector2Int(5, 5), "SoftDirtPath");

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
        }

        private static string[] SpawnReleaseResidents(GridBuildingController grid, GameObject prefab, Transform root)
        {
            string[] names = { "木工芽芽", "麦田笨笨", "烘焙糖糖", "采石团团", "镇民糯米", "镇民布丁" };
            string[] jobs = { "B_LumberCamp", "B_WheatFarm", "B_CozyBakery", "B_StoneQuarry", "", "" };
            var locations = new[]
            {
                new Vector2(-4, -11), new Vector2(-12, -8), new Vector2(11, -2), new Vector2(13, -7),
                new Vector2(-2, -5), new Vector2(3, -5)
            };

            for (int i = 0; i < names.Length; i++)
            {
                var desired = new Vector3(locations[i].x, 0, locations[i].y);
                if (!TuanziAIController.TryFindNearestWalkablePosition(desired, grid.CurrentWorldMin, grid.CurrentWorldMax, out var safe))
                    throw new InvalidOperationException($"No NavMesh spawn for Release resident {i + 1}.");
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
