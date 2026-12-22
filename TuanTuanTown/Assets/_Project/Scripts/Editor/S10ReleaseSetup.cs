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
        public const string ReleaseGridConfigPath = "Assets/_Project/ScriptableObjects/GridBuildingConfig_Release.asset";
        public const string ReleaseGridCatalogPath = "Assets/_Project/ScriptableObjects/Pack3/GridBuildingCatalog_Release.asset";

        [MenuItem("TuanTuanTown/S10/2. Build MainMenu & Town_Release Scenes", false, 121)]
        public static void BuildAll()
        {
            S10AudioSetup.SetupAudioAssets();
            S10BuildPipeline.EnsureAlwaysIncludedShaders();
            CozyUiFontSetup.BakeCozyFont();
            Pack4InteriorAssetBuilder.BuildAllPack4Assets();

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
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.66f, 0.87f, 1.0f);
            cam.fieldOfView = 38f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 950f;
            cam.GetUniversalAdditionalCameraData().antialiasing = AntialiasingMode.None;
            AddUiOverlayCamera(cam);

            CozyDioramaLightingSetup.ApplyToScene(
                sun,
                cam,
                planeWidthMeters: 84f,
                planeDepthMeters: 84f,
                playableHalfWidthMeters: 30f,
                playableHalfDepthMeters: 30f,
                fogStart: 260f,
                fogEnd: 950f,
                placePerimeterNature: true,
                useValleyVista: true,
                vistaCatalog: catalog,
                isMainMenuVista: true);

            var stageRoot = new GameObject("MiniatureStage").transform;
            BuildStagePaving(catalog, stageRoot);

            // Hero Centerpiece: Stage 3 Dream Ferris Wheel (rotating live on title screen!)
            GameObject wheelPrefab = catalog.FindBuilding("B_DreamFerrisWheel").GetPrefab(3, 0);
            GameObject wheelInst = (GameObject)PrefabUtility.InstantiatePrefab(wheelPrefab, stageRoot);
            wheelInst.transform.SetPositionAndRotation(new Vector3(4.5f, 0f, 8.5f), Quaternion.Euler(0f, 180f, 0f));
            Transform rotor = wheelInst.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name.StartsWith("WheelRotor", StringComparison.Ordinal));

            // Cozy surrounding hero buildings
            SpawnStageBuilding(catalog, "B_TownPlaza", 2, 0, new Vector3(-4.8f, 0f, 1.8f), -18f, stageRoot);
            SpawnStageBuilding(catalog, "B_MushroomCottage", 3, 0, new Vector3(-7.4f, 0f, -4.2f), -64f, stageRoot);
            SpawnStageBuilding(catalog, "B_CozyBakery", 3, 1, new Vector3(12.5f, 0f, 2.4f), 0f, stageRoot);
            SpawnStageBuilding(catalog, "B_CornerCafe", 3, 0, new Vector3(12.7f, 0f, -6.5f), 90f, stageRoot);
            SpawnStageBuilding(catalog, "B_OnsenBathhouse", 4, 0, new Vector3(-8.5f, 0f, 10.8f), -20f, stageRoot);

            DressStagePlaza(catalog, stageRoot);
            PlantStageGrove(catalog, stageRoot);

            // 6 lively showcase Tuanzis (using Tuanzi_Base visual prefab — no NavMeshAgent needed on menu stage!)
            var tuanziPrefab = S7SandboxSetup.Asset<GameObject>(S1SandboxSetup.PrefabPath);
            var profCatalog = S7SandboxSetup.Asset<TuanziProfessionCatalogSO>(S9AssetImporter.S9ProfessionCatalogPath);
            var stageTuanzis = new List<Transform>();
            Vector3[] tPos =
            {
                new Vector3(1.4f, 0.03f, -3.6f),
                new Vector3(3.5f, 0.03f, -4.8f),
                new Vector3(5.3f, 0.03f, -4.4f),
                new Vector3(7.6f, 0.03f, -3.3f),
                new Vector3(2.8f, 0.03f, -0.9f),
                new Vector3(6.4f, 0.03f, 0.5f)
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

        private static GridBuildingCatalogSO EnsureReleaseGridCatalog()
        {
            var s9Catalog = S7SandboxSetup.Asset<GridBuildingCatalogSO>(S9AssetImporter.S9GridCatalogPath);
            var s9Config = S7SandboxSetup.Asset<GridBuildingConfigSO>(S9AssetImporter.S9GridConfigPath);

            var releaseConfig = AssetDatabase.LoadAssetAtPath<GridBuildingConfigSO>(ReleaseGridConfigPath);
            if (releaseConfig == null)
            {
                releaseConfig = ScriptableObject.CreateInstance<GridBuildingConfigSO>();
                AssetDatabase.CreateAsset(releaseConfig, ReleaseGridConfigPath);
            }
            EditorUtility.CopySerialized(s9Config, releaseConfig);
            releaseConfig.name = "GridBuildingConfig_Release";
            releaseConfig.primaryGridWidth = 156;
            releaseConfig.primaryGridHeight = 132;
            releaseConfig.gridOrigin = new Vector3(-156f, 0f, -132f);
            releaseConfig.enableMultiZoneUnlocks = true;
            releaseConfig.zoneTiers = new[]
            {
                new ZoneTierSpec("1★ 中央草地核心区", 46, 38, 64, 56),
                new ZoneTierSpec("2★ 河畔肥沃农区", 31, 26, 94, 80),
                new ZoneTierSpec("3★ 林间矿山工坊区", 16, 14, 124, 104),
                new ZoneTierSpec("4★~5★ 商业街与奇观高地", 0, 0, 156, 132),
            };
            releaseConfig.navBoundsSize = new Vector3(320f, 16f, 272f);
            releaseConfig.navVoxelSize = 0.20f;
            releaseConfig.navTileSize = 64;
            EditorUtility.SetDirty(releaseConfig);

            var releaseCatalog = AssetDatabase.LoadAssetAtPath<GridBuildingCatalogSO>(ReleaseGridCatalogPath);
            if (releaseCatalog == null)
            {
                releaseCatalog = ScriptableObject.CreateInstance<GridBuildingCatalogSO>();
                AssetDatabase.CreateAsset(releaseCatalog, ReleaseGridCatalogPath);
            }
            releaseCatalog.config = releaseConfig;
            releaseCatalog.grassTile2mPrefab = s9Catalog.grassTile2mPrefab;
            releaseCatalog.buildings = new List<BuildingDefinitionSO>(s9Catalog.buildings);
            foreach (var id in new[] { "B_BerryKitchen", "B_GlazeKiln" })
                releaseCatalog.buildings.Add(S7SandboxSetup.Asset<BuildingDefinitionSO>(
                    $"Assets/_Project/ScriptableObjects/Pack3/Buildings/BuildingDef_{id}.asset"));
            releaseCatalog.roadStyles = new List<RoadStyleDefinitionSO>(s9Catalog.roadStyles);
            releaseCatalog.decorations = new List<DecorDefinitionSO>(s9Catalog.decorations);
            releaseCatalog.accessories = new List<AccessoryEntry>(s9Catalog.accessories);
            releaseCatalog.groundMaterials = new List<GroundMaterialEntry>(s9Catalog.groundMaterials);
            EditorUtility.SetDirty(releaseCatalog);
            return releaseCatalog;
        }

        private static void BuildTownReleaseScene(string[] props)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var catalog = EnsureReleaseGridCatalog();
            var worldConfig = S8SandboxSetup.EnsureWorldLoopConfig();
            var audioBank = S7SandboxSetup.Asset<TownAudioBankSO>(S10AudioSetup.AudioBankAssetPath);
            var iconSet = AssetDatabase.LoadAssetAtPath<CozyUiIconSetSO>(TuanTuanThumbnailBaker.IconSetAssetPath);
            var sun = SetupSunlight();

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Meadow 320 × 272";
            ground.transform.localScale = new Vector3(32.0f, 1f, 27.2f);
            var groundRenderer = ground.GetComponent<Renderer>();
            groundRenderer.sharedMaterial = S7SandboxSetup.Asset<Material>(S4AssetImporter.MeadowS4MatPath);
            groundRenderer.shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(ground.GetComponent<MeshCollider>());
            var collider = ground.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, -0.05f, 0f);
            collider.size = new Vector3(10f, 0.1f, 10f);

            var cameraObject = new GameObject("Main Camera", typeof(UnityEngine.Camera), typeof(AudioListener), typeof(UniversalAdditionalCameraData));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<UnityEngine.Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.backgroundColor = new Color(0.66f, 0.87f, 1.0f);
            camera.nearClipPlane = 0.2f;
            camera.farClipPlane = 1350f;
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

            CozyDioramaLightingSetup.ApplyToScene(
                sun,
                camera,
                planeWidthMeters: 320f,
                planeDepthMeters: 272f,
                playableHalfWidthMeters: 156f,
                playableHalfDepthMeters: 132f,
                fogStart: 88f,
                fogEnd: 855f,
                placePerimeterNature: true,
                useValleyVista: true,
                vistaCatalog: catalog,
                isMainMenuVista: false);

            BakeNavigation(grid, TownReleaseScenePath);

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
            AddUiOverlayCamera(camera);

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

        private static void AddUiOverlayCamera(UnityEngine.Camera camera)
        {
            const int uiMask = 1 << 5;
            var overlayObject = new GameObject("UI Overlay Camera", typeof(UnityEngine.Camera), typeof(UniversalAdditionalCameraData));
            overlayObject.transform.SetParent(camera.transform, false);
            overlayObject.transform.localPosition = Vector3.zero;
            overlayObject.transform.localRotation = Quaternion.identity;

            var overlay = overlayObject.GetComponent<UnityEngine.Camera>();
            overlay.fieldOfView = camera.fieldOfView;
            overlay.nearClipPlane = 0.2f;
            overlay.farClipPlane = 10f;
            overlay.cullingMask = uiMask;
            var overlayData = overlay.GetUniversalAdditionalCameraData();
            overlayData.renderType = CameraRenderType.Overlay;
            overlayData.renderShadows = false;
            overlayData.renderPostProcessing = false;
            overlayData.antialiasing = AntialiasingMode.None;
            camera.GetUniversalAdditionalCameraData().cameraStack.Add(overlay);
            camera.cullingMask &= ~uiMask;
        }

        private static void BuildStagePaving(GridBuildingCatalogSO catalog, Transform stageRoot)
        {
            var paving = new GameObject("Plaza Paving").transform;
            paving.SetParent(stageRoot, false);
            var cream = catalog.FindRoadStyle("CreamPlaza");
            var brick = catalog.FindRoadStyle("WarmBrick");
            var stone = catalog.FindRoadStyle("SteppingStone");
            var tiles = new Dictionary<Vector2Int, RoadStyleDefinitionSO>();

            for (int z = 1; z <= 3; z++)
                for (int x = -2; x <= 2; x++) tiles.Add(new Vector2Int(x, z), cream);
            for (int z = 4; z <= 6; z++)
                for (int x = -1; x <= 1; x++) tiles.Add(new Vector2Int(x, z), cream);
            for (int z = -4; z <= 0; z++) tiles.Add(new Vector2Int(0, z), brick);
            for (int x = 1; x <= 3; x++) tiles.Add(new Vector2Int(x, 0), brick);
            tiles.Add(new Vector2Int(3, -1), stone);
            tiles.Add(new Vector2Int(3, 2), brick);
            tiles.Add(new Vector2Int(4, 2), stone);
            tiles.Add(new Vector2Int(-3, 1), stone);
            tiles.Add(new Vector2Int(-4, 1), stone);
            tiles.Add(new Vector2Int(-4, 2), stone);
            tiles.Add(new Vector2Int(-4, 0), stone);
            tiles.Add(new Vector2Int(-5, 0), stone);
            for (int x = -5; x <= -2; x++) tiles.Add(new Vector2Int(x, 4), stone);
            tiles.Add(new Vector2Int(-5, 5), stone);
            tiles.Add(new Vector2Int(-5, 6), stone);

            var origin = new Vector3(4.5f, 0.015f, -5.5f);
            foreach (var tile in tiles)
            {
                Vector2Int cell = tile.Key;
                var mask = RoadNeighborMask.None;
                if (tiles.ContainsKey(cell + Vector2Int.up)) mask |= RoadNeighborMask.North;
                if (tiles.ContainsKey(cell + Vector2Int.right)) mask |= RoadNeighborMask.East;
                if (tiles.ContainsKey(cell + Vector2Int.down)) mask |= RoadNeighborMask.South;
                if (tiles.ContainsKey(cell + Vector2Int.left)) mask |= RoadNeighborMask.West;
                var match = RoadAutoTiler.Resolve(mask, catalog.config);
                var prefab = tile.Value.GetPrefab(match.Shape);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, paving);
                Vector3 position = origin + GridConstants.PrimaryCellSize * new Vector3(cell.x, 0f, cell.y);
                instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, match.YawDegrees, 0f));
            }
        }

        private static void DressStagePlaza(GridBuildingCatalogSO catalog, Transform stageRoot)
        {
            SpawnStageDecor(catalog, "E_Lamp_FestivalArch", new Vector3(4.5f, 0f, -16.5f), 0f, stageRoot);
            foreach (float side in new[] { -1f, 1f })
            {
                float lampX = 4.5f + side * 5.15f;
                SpawnStageDecor(catalog, "E_Lamp_BoutiquePost", new Vector3(lampX, 0f, -5.2f), 0f, stageRoot);
                SpawnStageDecor(catalog, "E_Lamp_BoutiquePost", new Vector3(lampX, 0f, 0.8f), 0f, stageRoot);
                SpawnStageDecor(catalog, "E_Prop_ParkBench", new Vector3(4.5f + side * 2.8f, 0f, 1.8f), side * 90f, stageRoot);
                SpawnStageDecor(catalog, "E_Flower_StonePlanter", new Vector3(lampX, 0f, -2.2f), 0f, stageRoot);
            }
            SpawnStageDecor(catalog, "E_Prop_CafeUmbrellaSet", new Vector3(11.5f, 0f, -4.1f), -24f, stageRoot);
            SpawnStageDecor(catalog, "N_Pet_Corgi", new Vector3(7.6f, 0f, -5.5f), 210f, stageRoot);
            SpawnStageDecor(catalog, "N_Pet_OrangeCat", new Vector3(0.3f, 0f, -5.7f), 150f, stageRoot);
        }

        private static void PlantStageGrove(GridBuildingCatalogSO catalog, Transform stageRoot)
        {
            var grove = new GameObject("Storybook Grove").transform;
            grove.SetParent(stageRoot, false);
            Vector3[] clusters =
            {
                new Vector3(-21f, 0f, -1f), new Vector3(-21f, 0f, 7f), new Vector3(-18f, 0f, 15f),
                new Vector3(-14f, 0f, 22f), new Vector3(-7f, 0f, 25f), new Vector3(0f, 0f, 27f),
                new Vector3(7f, 0f, 26f), new Vector3(14f, 0f, 25f), new Vector3(21f, 0f, 23f),
                new Vector3(26f, 0f, 16f), new Vector3(27f, 0f, 8f), new Vector3(26f, 0f, -1f)
            };
            for (int i = 0; i < clusters.Length; i++)
            {
                Vector3 center = clusters[i];
                float yaw = i * 32f;
                SpawnStageDecor(catalog, "E_Tree_SakuraBloom", center + new Vector3(-2.2f, 0f, -1.0f), yaw, grove);
                SpawnStageDecor(catalog, "E_Tree_RoundOak", center + new Vector3(2.4f, 0f, 0.8f), yaw + 30f, grove);
                SpawnStageDecor(catalog, "E_Tree_PineTall", center + new Vector3(0.2f, 0f, 3.7f), yaw + 54f, grove);
                SpawnStageDecor(catalog, "E_Bush_TrimmedHedge", center + new Vector3(0.3f, 0f, -2.6f), yaw, grove);
            }

            // Stagger the two northern groves behind the stage canopy.
            SpawnStageDecor(catalog, "E_Tree_RoundOak", new Vector3(-23.5f, 0f, 25.5f), 65f, grove);
            SpawnStageDecor(catalog, "E_Tree_SakuraBloom", new Vector3(-19.5f, 0f, 28.7f), 105f, grove);
            SpawnStageDecor(catalog, "E_Tree_PineTall", new Vector3(-13f, 0f, 30f), 154f, grove);
            SpawnStageDecor(catalog, "E_Tree_RoundOak", new Vector3(13.5f, 0f, 30f), 235f, grove);
            SpawnStageDecor(catalog, "E_Tree_SakuraBloom", new Vector3(18.5f, 0f, 29f), 64f, grove);
            SpawnStageDecor(catalog, "E_Tree_PineTall", new Vector3(24.8f, 0f, 27f), 302f, grove);
            SpawnStageDecor(catalog, "E_Tree_RoundOak", new Vector3(29f, 0f, 22f), 32f, grove);
            SpawnStageDecor(catalog, "E_Tree_RoundOak", new Vector3(16.2f, 0f, 22.4f), 112f, grove);
            SpawnStageDecor(catalog, "E_Tree_SakuraBloom", new Vector3(20.6f, 0f, 24.25f), 148f, grove);
            SpawnStageDecor(catalog, "E_Tree_PineTall", new Vector3(22.7f, 0f, 29f), 196f, grove);
            SpawnStageDecor(catalog, "E_Tree_SakuraBloom", new Vector3(27.8f, 0f, 25f), 252f, grove);
        }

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
            RenderSettings.ambientSkyColor = new Color(0.557f, 0.792f, 1.00f);
            RenderSettings.ambientEquatorColor = new Color(1.00f, 0.965f, 0.902f);
            RenderSettings.ambientGroundColor = new Color(0.345f, 0.478f, 0.275f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.659f, 0.871f, 1.00f);
            RenderSettings.fogStartDistance = 225f;
            RenderSettings.fogEndDistance = 840f;
            var sun = new GameObject("Soft Sunlight").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.96f, 0.89f);
            sun.intensity = 1.50f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.74f;
            sun.transform.rotation = Quaternion.Euler(47f, -36f, 0f);
            return sun;
        }

        private static void PopulateReleaseStarter(GridBuildingController grid)
        {
            var report = TownUrbanPlanner.PopulateReleaseStorybookVillage(grid);
            if (!report.Passed || report.TotalBuildings < 19)
                throw new InvalidOperationException($"开局村落需要 19 栋接路建筑。{report.SummaryText}");
            TownUrbanPlanner.PopulateScenicReleaseTerrain(grid);
        }

        private static string[] SpawnReleaseResidents(GridBuildingController grid, GameObject prefab, Transform root)
        {
            // Tuanzis[0] ("烘焙糖糖" at B_CozyBakery) spawns right near the town center so ReviewSurfaces footfall checks see it!
            string[] names =
            {
                "烘焙糖糖", "咖啡奶泡", "店员豆包", "奶茶布丁", "食堂暖暖",
                "麦田笨笨", "果园莓莓", "牧场奶球", "木工芽芽", "采石团团",
                "手作绒绒", "镇长泡芙", "镇民糯米", "镇民麻薯"
            };
            string[] jobs =
            {
                "B_CozyBakery", "B_CornerCafe", "B_ConvenienceStore", "B_MilkTeaShop", "B_WarmCanteen",
                "B_WheatFarm", "B_StrawberryOrchard", "B_DairyRanch", "B_LumberCamp", "B_StoneQuarry",
                "B_CraftWorkshop", "B_TownPlaza", "", ""
            };
            var buildings = grid.GetAllBuildings().ToLookup(building => building.BuildingId);
            for (int i = 0; i < names.Length; i++)
            {
                bool hasJob = !string.IsNullOrEmpty(jobs[i]);
                string landmarkId = hasJob ? jobs[i] : "B_TownPlaza";
                var landmark = buildings[landmarkId].First();
                Vector2Int doorCell = TownUrbanPlanner.GetFrontDoorPrimaryCell(landmark);
                Vector3 desired = grid.Grid.GetPrimaryFootprintWorldCenter(doorCell, Vector2Int.one);
                if (!hasJob) desired += landmark.transform.right * (i == jobs.Length - 2 ? -0.95f : 0.95f);
                if (!TuanziAIController.TryFindNearestWalkablePosition(desired, grid.CurrentWorldMin, grid.CurrentWorldMax, out var safe) ||
                    (safe - desired).sqrMagnitude > GridConstants.PrimaryCellSize * GridConstants.PrimaryCellSize)
                    throw new InvalidOperationException($"No nearby NavMesh spawn for {names[i]} at {landmarkId} ({desired}).");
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
