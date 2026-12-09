using System.Collections.Generic;
using System.IO;
using TuanTuanTown.Camera;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.GrabPhysics;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.Sandbox.S6;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.TuanziVisual;
using TuanTuanTown.UIAudioPolish;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TuanTuanTown.Editor
{
    /// <summary>
    /// One-click and batchmode builder for S6 (M6_EconomyProd + Test_S6_EconomyProd.unity + Town_MVP.unity).
    /// Reuses S4/S5 Pack1 assets cleanly without modifying any S1/S2/S4/S5 scenes or assets.
    /// </summary>
    public static class S6SandboxSetup
    {
        public const string EconomyConfigPath = "Assets/_Project/ScriptableObjects/EconomyConfig_S6.asset";
        public const string S6TestScenePath = "Assets/_Project/Scenes/Tests/Test_S6_EconomyProd.unity";
        public const string TownMvpScenePath = "Assets/_Project/Scenes/Town_MVP.unity";

        [MenuItem("TuanTuanTown/S6/1. Build S6 Economy Config, Test_S6 & Town_MVP", false, 80)]
        public static void BuildAll()
        {
            Debug.Log("[S6SandboxSetup] Starting S6 economy & Town_MVP build...");

            var gridCatalog = AssetDatabase.LoadAssetAtPath<GridBuildingCatalogSO>(S4AssetImporter.MasterCatalogPath);
            if (gridCatalog == null)
            {
                Debug.LogError($"[S6SandboxSetup] Missing Pack1 catalog at {S4AssetImporter.MasterCatalogPath}");
                return;
            }

            var econConfig = CreateOrUpdateEconomyConfig();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            BuildTestS6Scene(econConfig);
            BuildTownMvpScene(gridCatalog, econConfig);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[S6SandboxSetup] S6 build completed successfully!");
        }

        public static void BuildAllFromBatchMode()
        {
            BuildAll();
        }

        private static EconomyConfigSO CreateOrUpdateEconomyConfig()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<EconomyConfigSO>(EconomyConfigPath);
            if (cfg == null)
            {
                EnsureFolderForAsset(EconomyConfigPath);
                cfg = ScriptableObject.CreateInstance<EconomyConfigSO>();
                AssetDatabase.CreateAsset(cfg, EconomyConfigPath);
            }

            cfg.PopulateDefaultStar1Defaults();
            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static void BuildTestS6Scene(EconomyConfigSO econConfig)
        {
            EnsureFolderForAsset(S6TestScenePath);
            ClearStaticRegistries();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (econConfig == null) econConfig = AssetDatabase.LoadAssetAtPath<EconomyConfigSO>(EconomyConfigPath);
            var groundMat = AssetDatabase.LoadAssetAtPath<Material>(S4AssetImporter.MeadowS4MatPath);

            SetupStudioLighting(out Light sun);

            var groundGo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            groundGo.name = "MeadowGround_TestS6";
            groundGo.transform.position = Vector3.zero;
            groundGo.transform.localScale = new Vector3(4.5f, 1f, 4.5f);
            if (groundMat != null) groundGo.GetComponent<Renderer>().sharedMaterial = groundMat;

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.81f, 0.91f, 0.98f, 1f);
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 200f;
            cam.fieldOfView = 35f;
            cam.transform.position = new Vector3(0f, 14f, -18f);
            cam.transform.LookAt(new Vector3(0f, 0.8f, 3.5f));
            camGo.AddComponent<AudioListener>();
            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderShadows = true;
            urpCam.antialiasing = AntialiasingMode.None;

            var econGo = new GameObject("TownEconomy_Manager");
            var econ = econGo.AddComponent<TownEconomyManager>();
            var econSo = new SerializedObject(econ);
            econSo.FindProperty("config").objectReferenceValue = econConfig;
            econSo.FindProperty("autoStepInUpdate").boolValue = true;
            econSo.FindProperty("freeBuildMode").boolValue = false;
            econSo.ApplyModifiedPropertiesWithoutUndo();

            var sandboxGo = new GameObject("S6_IsolatedSandbox");
            var sandbox = sandboxGo.AddComponent<S6EconomySandboxController>();
            sandbox.SetEconomy(econ);
            var sbSo = new SerializedObject(sandbox);
            sbSo.FindProperty("economy").objectReferenceValue = econ;
            sbSo.ApplyModifiedPropertiesWithoutUndo();

            sandbox.EnsureSetup();
            sandbox.SpawnDefaultFiveBuildings();
            AddVisualPedestalsToMocks(sandbox);

            // Phase 2 (Step 2B): full 45x45 floating island base + warm sun / SSAO / post-processing.
            // Outer band is too thin for perimeter nature, and the (0,14,-18) pedestal showcase camera must stay clear.
            CozyDioramaLightingSetup.ApplyToScene(
                sun,
                cam,
                planeWidthMeters: 45f,
                planeDepthMeters: 45f,
                playableHalfWidthMeters: 22.5f,
                playableHalfDepthMeters: 22.5f,
                fogStart: 58f,
                fogEnd: 145f,
                placePerimeterNature: false);

            EditorSceneManager.SaveScene(scene, S6TestScenePath);
            RegisterSceneInBuildSettings(S6TestScenePath);
            ClearStaticRegistries();
        }

        private static void AddVisualPedestalsToMocks(S6EconomySandboxController sandbox)
        {
            Color[] colors =
            {
                new Color(0.70f, 0.50f, 0.32f, 1f), // Lumber
                new Color(0.92f, 0.80f, 0.34f, 1f), // Wheat
                new Color(0.94f, 0.56f, 0.58f, 1f), // Bakery
                new Color(0.88f, 0.36f, 0.32f, 1f), // Cottage
                new Color(0.45f, 0.74f, 0.94f, 1f), // Plaza
            };

            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            for (int i = 0; i < sandbox.Buildings.Count; i++)
            {
                var b = sandbox.Buildings[i];
                if (b == null) continue;

                var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.name = $"Pedestal_{b.BuildingId}";
                block.transform.SetParent(b.transform, false);
                block.transform.localPosition = new Vector3(0f, 0.75f, 0f);
                block.transform.localScale = new Vector3(3.6f, 1.5f, 3.6f);

                var rend = block.GetComponent<Renderer>();
                if (rend != null && sh != null)
                {
                    var mat = new Material(sh);
                    mat.SetColor("_BaseColor", colors[i % colors.Length]);
                    rend.sharedMaterial = mat;
                }

                var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cap.name = "RoofCap";
                cap.transform.SetParent(b.transform, false);
                cap.transform.localPosition = new Vector3(0f, 1.75f, 0f);
                cap.transform.localScale = new Vector3(4.0f, 0.5f, 4.0f);
                var capRend = cap.GetComponent<Renderer>();
                if (capRend != null && sh != null)
                {
                    var mat = new Material(sh);
                    mat.SetColor("_BaseColor", Color.Lerp(colors[i % colors.Length], Color.white, 0.35f));
                    capRend.sharedMaterial = mat;
                }
            }
        }

        private static void BuildTownMvpScene(GridBuildingCatalogSO gridCatalog, EconomyConfigSO econConfig)
        {
            EnsureFolderForAsset(TownMvpScenePath);
            ClearStaticRegistries();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Re-acquire persisted assets after NewScene
            if (gridCatalog == null) gridCatalog = AssetDatabase.LoadAssetAtPath<GridBuildingCatalogSO>(S4AssetImporter.MasterCatalogPath);
            if (econConfig == null) econConfig = AssetDatabase.LoadAssetAtPath<EconomyConfigSO>(EconomyConfigPath);

            var camConfig = AssetDatabase.LoadAssetAtPath<TownCameraConfig>(S4SandboxSetup.S4CameraConfigPath);
            var grabConfig = AssetDatabase.LoadAssetAtPath<GrabPhysicsConfig>(S5SandboxSetup.GrabConfigS5Path);
            var profCatalog = AssetDatabase.LoadAssetAtPath<TuanziProfessionCatalogSO>(S5SandboxSetup.ProfessionCatalogPath);
            var needsConfig = AssetDatabase.LoadAssetAtPath<TuanziNeedsConfigSO>(S5SandboxSetup.NeedsConfigPath);
            var groundMat = AssetDatabase.LoadAssetAtPath<Material>(S4AssetImporter.MeadowS4MatPath);
            var dropZoneMat = AssetDatabase.LoadAssetAtPath<Material>(S2SandboxSetup.DropZoneMatPath);
            var reticleMat = AssetDatabase.LoadAssetAtPath<Material>(S2SandboxSetup.LandingReticleMatPath);
            var arcMat = AssetDatabase.LoadAssetAtPath<Material>(S2SandboxSetup.TrajectoryArcMatPath);
            var tuanziS5PrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>(S5SandboxSetup.S5PrefabPath);
            var tuanziS5Prefab = tuanziS5PrefabGo != null ? tuanziS5PrefabGo.GetComponent<TuanziAIController>() : null;

            SetupStudioLighting(out Light sun);

            // Meadow Ground Plane (68x68m, inner 56x56m grid)
            var groundGo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            groundGo.name = "MeadowGround_MVP_56x56";
            groundGo.transform.position = Vector3.zero;
            groundGo.transform.localScale = new Vector3(6.8f, 1f, 6.8f);
            var oldMeshCol = groundGo.GetComponent<Collider>();
            if (oldMeshCol != null) Object.DestroyImmediate(oldMeshCol);
            var boxCol = groundGo.AddComponent<BoxCollider>();
            boxCol.center = new Vector3(0f, -0.05f, 0f);
            boxCol.size = new Vector3(10f, 0.1f, 10f);
            if (groundMat != null) groundGo.GetComponent<Renderer>().sharedMaterial = groundMat;

            // M1 Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.81f, 0.91f, 0.98f, 1f);
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 200f;
            cam.fieldOfView = camConfig != null ? camConfig.dioramaFov : 35f;
            camGo.AddComponent<AudioListener>();
            var urpCamData = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCamData.renderShadows = true;
            urpCamData.antialiasing = AntialiasingMode.None;

            var camCtrl = camGo.AddComponent<TownCameraController>();
            var camSo = new SerializedObject(camCtrl);
            camSo.FindProperty("targetCamera").objectReferenceValue = cam;
            camSo.FindProperty("config").objectReferenceValue = camConfig;
            camSo.ApplyModifiedPropertiesWithoutUndo();
            camCtrl.AllowResetHotkey = false;
            camCtrl.EnsureInitialized();
            camCtrl.SetTargetPivot(new Vector3(-0.2f, 0f, -2.0f));
            camCtrl.SetZoomNormalized(0.84f);
            camCtrl.SnapImmediate();

            // M4 GridBuilding
            var gbGo = new GameObject("GridBuilding_System");
            var gb = gbGo.AddComponent<GridBuildingController>();
            var navMgr = gbGo.AddComponent<TownNavMeshManager>();
            var previewCtrl = gbGo.AddComponent<PlacementPreviewController>();
            var groundPaint = gbGo.AddComponent<TownGroundPaintController>();

            var gpSo = new SerializedObject(groundPaint);
            gpSo.FindProperty("groundRenderer").objectReferenceValue = groundGo.GetComponent<Renderer>();
            gpSo.ApplyModifiedPropertiesWithoutUndo();

            var gbSo = new SerializedObject(gb);
            gbSo.FindProperty("catalog").objectReferenceValue = gridCatalog;
            gbSo.FindProperty("raycastCamera").objectReferenceValue = cam;
            gbSo.FindProperty("navMeshManager").objectReferenceValue = navMgr;
            gbSo.FindProperty("previewController").objectReferenceValue = previewCtrl;
            gbSo.FindProperty("groundPaintController").objectReferenceValue = groundPaint;
            gbSo.ApplyModifiedPropertiesWithoutUndo();
            gb.EnsureInitialized();

            // M3 GodHandGrabber
            var grabberGo = new GameObject("GodHand_Grabber");
            var grabber = grabberGo.AddComponent<GodHandGrabber>();

            var lineGo = new GameObject("TrajectoryArc");
            lineGo.transform.SetParent(grabberGo.transform, false);
            var lr = lineGo.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.startWidth = 0.10f;
            lr.endWidth = 0.06f;
            lr.numCapVertices = 4;
            lr.numCornerVertices = 4;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.sharedMaterial = arcMat;
            lr.enabled = false;

            var reticleGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            reticleGo.name = "LandingReticle";
            reticleGo.transform.SetParent(grabberGo.transform, false);
            reticleGo.transform.position = new Vector3(0f, 0.03f, 0f);
            reticleGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            reticleGo.transform.localScale = new Vector3(1.55f, 1.55f, 1f);
            Object.DestroyImmediate(reticleGo.GetComponent<Collider>());
            var reticleRend = reticleGo.GetComponent<Renderer>();
            reticleRend.sharedMaterial = reticleMat;
            reticleRend.shadowCastingMode = ShadowCastingMode.Off;
            reticleRend.receiveShadows = false;
            reticleRend.enabled = false;

            var gSo = new SerializedObject(grabber);
            gSo.FindProperty("raycastCamera").objectReferenceValue = cam;
            gSo.FindProperty("config").objectReferenceValue = grabConfig;
            gSo.FindProperty("trajectoryLine").objectReferenceValue = lr;
            gSo.FindProperty("landingRingRenderer").objectReferenceValue = reticleRend;
            gSo.ApplyModifiedPropertiesWithoutUndo();

            // M5 Workforce Coordinator
            var coordGo = new GameObject("TownWorkforce_Coordinator");
            var coordinator = coordGo.AddComponent<TownWorkforceCoordinator>();
            coordinator.Configure(profCatalog, needsConfig, dropZoneMat);

            // M6 Economy Manager
            var econGo = new GameObject("TownEconomy_Manager");
            var econ = econGo.AddComponent<TownEconomyManager>();
            var econSo = new SerializedObject(econ);
            econSo.FindProperty("config").objectReferenceValue = econConfig;
            econSo.FindProperty("autoStepInUpdate").boolValue = true;
            econSo.FindProperty("freeBuildMode").boolValue = false;
            econSo.ApplyModifiedPropertiesWithoutUndo();
            econ.EnsureInitialized();

            // Town MVP Controller (Sandbox orchestrator + uGUI HUD)
            var mvpGo = new GameObject("Town_MVP_Controller");
            var mvp = mvpGo.AddComponent<TownMvpController>();
            var tuanziRoot = new GameObject("MVP_Town_Tuanzis").transform;
            mvp.SetSceneReferences(gb, camCtrl, grabber, coordinator, econ, tuanziS5Prefab, tuanziRoot, sun);
            mvp.SetUiIconSet(AssetDatabase.LoadAssetAtPath<CozyUiIconSetSO>(TuanTuanThumbnailBaker.IconSetAssetPath));
            mvp.PopulateMvpStarterTown(forceRebuildNavImmediate: true);

            // Spawn 5 starter Tuanzis (Pop 5 / 5): 4 assigned to core buildings + 1 idle Citizen
            var createdTuanzis = new List<TuanziAIController>();
            if (tuanziS5PrefabGo != null)
            {
                ITownBuilding FindB(string id) => coordinator.FindNearestBuilding(Vector3.zero, id, null, false);

                var specs = new (string name, Vector3 pos, TuanziExpressionController.CandyTintPreset tint, TuanziProfessionId prof, TuanziPlantId plant, string buildingId)[]
                {
                    ("木工芽芽", new Vector3(11.0f, 0f, -13.6f), TuanziExpressionController.CandyTintPreset.MintCandy,   TuanziProfessionId.Lumber,  TuanziPlantId.Daisy,   "B_LumberCamp"),
                    ("麦田笨笨", new Vector3(-12.0f, 0f, -14.6f), TuanziExpressionController.CandyTintPreset.ButterCream, TuanziProfessionId.Farmer,  TuanziPlantId.Sprout,  "B_WheatFarm"),
                    ("烘焙糖糖", new Vector3(-9.0f, 0f,  1.4f),  TuanziExpressionController.CandyTintPreset.SakuraPink,  TuanziProfessionId.Chef,    TuanziPlantId.Clover,  "B_CozyBakery"),
                    ("镇长团团", new Vector3( 0.0f, 0f, -1.0f),  TuanziExpressionController.CandyTintPreset.MilkyWhite,  TuanziProfessionId.Mayor,   TuanziPlantId.Default, "B_TownPlaza"),
                    ("市民糯米", new Vector3(-3.2f, 0f, -1.2f),  TuanziExpressionController.CandyTintPreset.SkyBaby,     TuanziProfessionId.Citizen, TuanziPlantId.Default, null),
                };

                foreach (var sp in specs)
                {
                    TuanziAIController.TryFindNearestWalkablePosition(
                        sp.pos,
                        new Vector2(-27.4f, -27.4f),
                        new Vector2(27.4f, 27.4f),
                        out Vector3 spawnPos);

                    var instGo = (GameObject)PrefabUtility.InstantiatePrefab(tuanziS5PrefabGo);
                    instGo.transform.SetParent(tuanziRoot, false);
                    instGo.transform.position = spawnPos;
                    instGo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

                    var facade = instGo.GetComponent<TuanziVisualFacade>();
                    facade.ConfigureAppearance(sp.name, TuanziExpressionController.TuanziExpression.Happy, sp.tint, TuanziVisualFacade.TuanziAnimState.Idle, 0f);

                    var ai = instGo.GetComponent<TuanziAIController>();
                    ITownBuilding bldg = string.IsNullOrEmpty(sp.buildingId) ? null : FindB(sp.buildingId);
                    ai.EnsureInitialized(profCatalog, needsConfig, coordinator);
                    ai.SetPlant(sp.plant);
                    ai.SetProfession(sp.prof, bldg, showBubble: false);

                    EditorUtility.SetDirty(instGo);
                    createdTuanzis.Add(ai);
                }
            }

            mvp.SetTuanzis(createdTuanzis);

            var mvpSo = new SerializedObject(mvp);
            mvpSo.FindProperty("gridBuilding").objectReferenceValue = gb;
            mvpSo.FindProperty("cameraController").objectReferenceValue = camCtrl;
            mvpSo.FindProperty("godHand").objectReferenceValue = grabber;
            mvpSo.FindProperty("workforceCoordinator").objectReferenceValue = coordinator;
            mvpSo.FindProperty("economy").objectReferenceValue = econ;
            mvpSo.FindProperty("tuanziPrefab").objectReferenceValue = tuanziS5Prefab;
            mvpSo.FindProperty("tuanziRoot").objectReferenceValue = tuanziRoot;
            mvpSo.FindProperty("sunLight").objectReferenceValue = sun;
            var tProp = mvpSo.FindProperty("tuanzis");
            tProp.arraySize = createdTuanzis.Count;
            for (int i = 0; i < createdTuanzis.Count; i++)
            {
                tProp.GetArrayElementAtIndex(i).objectReferenceValue = createdTuanzis[i];
            }
            mvpSo.ApplyModifiedPropertiesWithoutUndo();

            // Phase 2 (Step 2B): URP SSAO + cozy post-processing + floating diorama island & perimeter nature
            CozyDioramaLightingSetup.ApplyToScene(
                sun,
                cam,
                planeWidthMeters: 68f,
                planeDepthMeters: 68f,
                playableHalfWidthMeters: 28f,
                playableHalfDepthMeters: 28f,
                fogStart: 38f,
                fogEnd: 105f,
                placePerimeterNature: true);

            EditorSceneManager.SaveScene(scene, TownMvpScenePath);
            RegisterSceneInBuildSettings(TownMvpScenePath);
            ClearStaticRegistries();
        }

        private static void SetupStudioLighting(out Light sun)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.84f, 0.93f, 1.00f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.95f, 0.96f, 0.94f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.76f, 0.86f, 0.72f, 1f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.82f, 0.92f, 0.98f, 1f);
            RenderSettings.fogStartDistance = 36f;
            RenderSettings.fogEndDistance = 95f;

            var sunGo = new GameObject("Directional Light (Studio Sun)");
            sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.985f, 0.955f, 1f);
            sun.intensity = 1.0f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.62f;
            sunGo.transform.rotation = Quaternion.Euler(46f, -34f, 0f);
        }

        private static void RegisterSceneInBuildSettings(string scenePath)
        {
            var buildScenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool found = false;
            for (int i = 0; i < buildScenes.Count; i++)
            {
                if (buildScenes[i] != null && buildScenes[i].path == scenePath)
                {
                    buildScenes[i].enabled = true;
                    found = true;
                    break;
                }
            }
            if (!found)
            {
                buildScenes.Add(new EditorBuildSettingsScene(scenePath, true));
            }
            EditorBuildSettings.scenes = buildScenes.ToArray();
        }

        private static void ClearStaticRegistries()
        {
            TownEconomyServiceRegistry.Clear();
            TownWorkforceServiceRegistry.Clear();
            TownBuildingRegistry.Clear();
            GrabDropZoneRegistry.Clear();
            EventBus.ClearAll();
        }

        private static void EnsureFolderForAsset(string assetPath)
        {
            string dir = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(dir) || AssetDatabase.IsValidFolder(dir)) return;

            string[] parts = dir.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
