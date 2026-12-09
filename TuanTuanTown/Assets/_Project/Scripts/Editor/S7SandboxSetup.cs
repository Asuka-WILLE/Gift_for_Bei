using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TuanTuanTown.Camera;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.GrabPhysics;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.Sandbox.S7;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.TuanziVisual;
using TuanTuanTown.UIAudioPolish;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TuanTuanTown.Editor
{
    public static class S7SandboxSetup
    {
        public const string TestScenePath = "Assets/_Project/Scenes/Tests/Test_S7_Pack2EconomySave.unity";
        public const string TownScenePath = "Assets/_Project/Scenes/Town_S7.unity";
        internal const string GridCatalogPath = "Assets/_Project/ScriptableObjects/Pack2/GridBuildingCatalog_S7.asset";
        internal const string Pack2CatalogPath = "Assets/_Project/ScriptableObjects/Pack2/GridBuildingCatalog_Pack2.asset";
        internal const string GridConfigPath = "Assets/_Project/ScriptableObjects/GridBuildingConfig_S7.asset";
        internal const string ProfessionCatalogPath = "Assets/_Project/ScriptableObjects/TuanziProfessionCatalog_S7.asset";
        internal const string EconomyConfigPath = "Assets/_Project/ScriptableObjects/EconomyConfig_S7.asset";

        [MenuItem("TuanTuanTown/S7/1. Build Test_S7 & Town_S7 Scenes", false, 91)]
        public static void BuildAll()
        {
            var catalog = Asset<GridBuildingCatalogSO>(GridCatalogPath);
            if (catalog.config != Asset<GridBuildingConfigSO>(GridConfigPath))
                throw new InvalidOperationException("GridBuildingCatalog_S7 must reference GridBuildingConfig_S7.");
            var pack2 = Asset<GridBuildingCatalogSO>(Pack2CatalogPath);
            var props = pack2.decorations.Select(decor => decor.decorId).ToArray();
            BuildScene(TestScenePath, props, isolated: true);
            BuildScene(TownScenePath, props, isolated: false);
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
            Debug.Log($"[S7Setup] Built both S7 scenes, {scenes.Count} build settings entries.");
        }

        public static void BuildAllFromBatchMode() => BuildAll();

        private static void BuildScene(string path, string[] props, bool isolated)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var catalog = Asset<GridBuildingCatalogSO>(GridCatalogPath);
            var sun = SetupLighting();
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Meadow 124 × 100";
            ground.transform.localScale = new Vector3(12.4f, 1f, 10f);
            var groundRenderer = ground.GetComponent<Renderer>();
            groundRenderer.sharedMaterial = Asset<Material>(S4AssetImporter.MeadowS4MatPath);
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
            cameraController.SetConfig(Asset<TownCameraConfig>(S4SandboxSetup.S4CameraConfigPath));

            var gridObject = new GameObject("Town Grid", typeof(TownNavMeshManager), typeof(PlacementPreviewController), typeof(TownGroundPaintController));
            var groundPaint = gridObject.GetComponent<TownGroundPaintController>();
            groundPaint.Initialize(groundRenderer, catalog.config);
            var grid = gridObject.AddComponent<GridBuildingController>();
            grid.SetCatalog(catalog);
            PopulateStarter(grid, isolated);
            grid.SetBuildGridVisible(false);
            BakeNavigation(grid, path);

            // Phase 2 (Step 2B): SSAO + cozy post-processing + 124x100 floating island & perimeter nature.
            // Runs AFTER BakeNavigation on purpose: the island base / perimeter props carry no Collider and
            // a NavMeshModifier(ignoreFromBuild = true), so they can never obstruct the baked NavMesh.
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
            workforce.Configure(Asset<TuanziProfessionCatalogSO>(ProfessionCatalogPath), Asset<TuanziNeedsConfigSO>(S5SandboxSetup.NeedsConfigPath),
                Asset<Material>(S2SandboxSetup.DropZoneMatPath));
            var economy = new GameObject("Economy").AddComponent<TownEconomyManager>();
            economy.SetConfig(Asset<EconomyConfigSO>(EconomyConfigPath));

            var residents = new GameObject("Tuanzi Residents").transform;
            var prefab = Asset<GameObject>(S5SandboxSetup.S5PrefabPath);
            var jobs = SpawnStarterResidents(grid, prefab, residents, isolated);
            var grabber = SetupGrabber(camera);
            var root = new GameObject(isolated ? "S7 Isolated Sandbox" : "Town S7 Controller");
            TownS7Controller town = isolated ? root.AddComponent<S7IsolatedSandboxController>() : root.AddComponent<TownS7Controller>();
            town.Configure(grid, cameraController, grabber, workforce, economy, prefab.GetComponent<TuanziAIController>(), residents, jobs, props);
            town.SetUiIconSet(AssetDatabase.LoadAssetAtPath<CozyUiIconSetSO>(TuanTuanThumbnailBaker.IconSetAssetPath));
            town.ResetCamera();

            // The mesh was baked with tier-one volumes. M4 recreates these transient markers when loaded.
            foreach (Transform child in grid.transform.Cast<Transform>().ToArray())
            {
                if (child.name.StartsWith("LockedZone_", StringComparison.Ordinal) || child.name.StartsWith("ZoneBoundaryStake_", StringComparison.Ordinal))
                    Object.DestroyImmediate(child.gameObject);
            }
            if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException($"Could not save {path}.");
            Debug.Log($"[S7Setup] {path}: {grid.BuildingCount} buildings, {grid.RoadCount} roads, {grid.DecorCount} decorations, {residents.childCount} residents, NavMesh 124 × 8 × 100.");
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

        private static void PopulateStarter(GridBuildingController grid, bool isolated)
        {
            grid.TryFillGroundRect(new Vector2Int(24, 19), new Vector2Int(11, 9), "CreamCourtyard");
            grid.TryFillGroundRect(new Vector2Int(18, 14), new Vector2Int(6, 6), "RichFarmSoil");
            grid.TryFillGroundRect(new Vector2Int(25, 13), new Vector2Int(5, 6), "MossyForest");
            grid.TryFillGroundRect(new Vector2Int(32, 14), new Vector2Int(5, 5), "SoftDirtPath");
            Place(grid, "B_MushroomCottage", 20, 22, 2, 0);
            Place(grid, "B_TownPlaza", 26, 23, 1, 0);
            Place(grid, "B_CozyBakery", 32, 22, 1, 0);
            Place(grid, "B_WheatFarm", 19, 15, 1, 0);
            Place(grid, "B_LumberCamp", 26, 14, 1, 0);
            Place(grid, "B_StoneQuarry", 33, 15, 1, 0);
            for (int x = 18; x <= 37; x++) Road(grid, x, 20, x >= 25 && x <= 30 ? "CreamPlaza" : "Cobble");
            for (int z = 16; z <= 24; z++) if (z != 20) Road(grid, 30, z, "WarmBrick");
            Decor(grid, "E_Lamp_BoutiquePost", 51, 42);
            Decor(grid, "E_Lamp_CanteenLanternPost", 65, 42);
            Decor(grid, "E_Lamp_CommercialString", 52, 40);
            Decor(grid, "E_Prop_ParkBench", 57, 42);
            Decor(grid, "E_Prop_MailboxPost", 63, 42);
            Decor(grid, "E_Prop_OreCrateCart", 72, 37);
            Decor(grid, "E_Prop_DessertSignboard", 67, 43);
            Decor(grid, "E_Tree_SakuraBloom", 38, 49);
            Decor(grid, "E_Tree_PineTall", 78, 35);
            Decor(grid, "N_Farm_Hen", 42, 38);
            Decor(grid, "N_Pet_Corgi", 59, 38);
            if (!isolated) return;
            Place(grid, "B_ResearchInstitute", 19, 28, 2, 1);
            Place(grid, "B_CraftWorkshop", 26, 29, 3, 2);
            Place(grid, "B_CornerCafe", 34, 29, 4, 3);
            Decor(grid, "E_Prop_CafeUmbrellaSet", 70, 55);
            Decor(grid, "E_Prop_ApartmentBoard", 48, 55);
        }

        internal static PlacedBuildingInstance Place(GridBuildingController grid, string id, int x, int z, int level = 1, int variant = 0)
        {
            if (!grid.TryPlaceBuilding(id, level, variant, new Vector2Int(x, z), 0, false, out var building, out var reason))
                throw new InvalidOperationException($"Could not place {id} at ({x}, {z}): {reason}.");
            return building;
        }

        internal static void Road(GridBuildingController grid, int x, int z, string id)
        {
            if (!grid.TryPaintRoad(new Vector2Int(x, z), id, out var reason))
                throw new InvalidOperationException($"Could not paint {id} at ({x}, {z}): {reason}.");
        }

        internal static void Decor(GridBuildingController grid, string id, int x, int z)
        {
            if (!grid.TryPlaceDecor(id, new Vector2Int(x, z), 0, out _, out var reason))
                throw new InvalidOperationException($"Could not place {id} at ({x}, {z}): {reason}.");
        }

        private static string[] SpawnStarterResidents(GridBuildingController grid, GameObject prefab, Transform root, bool isolated)
        {
            string[] names = { "木工芽芽", "麦田笨笨", "烘焙糖糖", "采石团团", "镇民糯米", "镇民布丁" };
            string[] jobs = { "B_LumberCamp", "B_WheatFarm", "B_CozyBakery", "B_StoneQuarry", isolated ? "B_ResearchInstitute" : "", isolated ? "B_CraftWorkshop" : "" };
            var locations = new[] { new Vector2(-4, -11), new Vector2(-12, -8), new Vector2(11, -2), new Vector2(13, -7), new Vector2(-2, -5), new Vector2(2, -7) };
            if (isolated)
            {
                locations[4] = new Vector2(-14, 10);
                locations[5] = new Vector2(0, 12);
            }
            for (int i = 0; i < names.Length; i++)
            {
                var desired = new Vector3(locations[i].x, 0, locations[i].y);
                if (!TuanziAIController.TryFindNearestWalkablePosition(desired, grid.CurrentWorldMin, grid.CurrentWorldMax, out var safe))
                    throw new InvalidOperationException($"No NavMesh spawn for resident {i + 1}.");
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
                go.transform.SetPositionAndRotation(safe, Quaternion.Euler(0f, 180f, 0f));
                go.GetComponent<TuanziVisualFacade>().ConfigureAppearance(names[i], TuanziExpressionController.TuanziExpression.Happy,
                    (TuanziExpressionController.CandyTintPreset)i);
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
            line.sharedMaterial = Asset<Material>(S2SandboxSetup.TrajectoryArcMatPath);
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
            renderer.sharedMaterial = Asset<Material>(S2SandboxSetup.LandingReticleMatPath);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.enabled = false;
            var serialized = new SerializedObject(grabber);
            serialized.FindProperty("raycastCamera").objectReferenceValue = camera;
            serialized.FindProperty("config").objectReferenceValue = Asset<GrabPhysicsConfig>(S5SandboxSetup.GrabConfigS5Path);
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

        internal static T Asset<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new InvalidOperationException($"Missing {typeof(T).Name} at {path}.");
            return asset;
        }
    }
}
