using System.Collections.Generic;
using System.IO;
using TuanTuanTown.Camera;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.Sandbox.S4;
using TuanTuanTown.TuanziVisual;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TuanTuanTown.Editor
{
    /// <summary>
    /// One-click & batchmode builder for Test_S4_GridBuilding.unity sandbox scene.
    /// Leaves S1 and S2 scenes/configs 100% untouched.
    /// </summary>
    public static class S4SandboxSetup
    {
        public const string S4CameraConfigPath = "Assets/_Project/ScriptableObjects/TownCameraConfig_S4.asset";
        public const string S4ScenePath = "Assets/_Project/Scenes/Tests/Test_S4_GridBuilding.unity";

        [MenuItem("TuanTuanTown/S4/2. Build S4 Grid Building Sandbox Scene", false, 52)]
        public static void BuildAll()
        {
            Debug.Log("[S4SandboxSetup] Starting S4 Grid Building sandbox build...");

            var catalog = AssetDatabase.LoadAssetAtPath<GridBuildingCatalogSO>(S4AssetImporter.MasterCatalogPath);
            if (catalog == null)
            {
                S4AssetImporter.ImportAllAndBuildCatalog();
                catalog = AssetDatabase.LoadAssetAtPath<GridBuildingCatalogSO>(S4AssetImporter.MasterCatalogPath);
            }

            CreateOrUpdateS4CameraConfig();
            AssetDatabase.SaveAssets();

            CreateOrUpdateS4Scene(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[S4SandboxSetup] S4 sandbox build completed successfully!");
        }

        public static void BuildAllFromBatchMode()
        {
            BuildAll();
        }

        private static TownCameraConfig CreateOrUpdateS4CameraConfig()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<TownCameraConfig>(S4CameraConfigPath);
            if (cfg == null)
            {
                EnsureFolderForAsset(S4CameraConfigPath);
                cfg = ScriptableObject.CreateInstance<TownCameraConfig>();
                AssetDatabase.CreateAsset(cfg, S4CameraConfigPath);
            }

            cfg.dioramaFov = 35f;
            cfg.followFov = 33f;
            cfg.minDistance = 5.0f;
            cfg.maxDistance = 42.0f;
            cfg.defaultDistance = 20.5f;
            cfg.zoomInPitch = 30f;
            cfg.zoomOutPitch = 52f;
            cfg.minManualPitch = 18f;
            cfg.maxManualPitch = 68f;
            cfg.defaultYaw = -10f;
            cfg.scrollZoomSensitivity = 5.5f;
            cfg.keyboardPanSpeed = 16f;
            // Full 1-Star 28x28 primary grid (56x56m => +-28m)
            cfg.boundsMin = new Vector2(-26f, -26f);
            cfg.boundsMax = new Vector2(26f, 26f);
            cfg.keyboardRotateSpeed = 95f;
            cfg.mouseOrbitSensitivity = 0.28f;
            cfg.mousePitchSensitivity = 0.22f;
            cfg.followDistance = 3.4f;
            cfg.followPitch = 16f;
            cfg.positionDamping = 10f;
            cfg.zoomDamping = 11f;
            cfg.rotationDamping = 12f;
            cfg.fovDamping = 9f;

            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static void CreateOrUpdateS4Scene(GridBuildingCatalogSO catalog)
        {
            EnsureFolderForAsset(S4ScenePath);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Re-acquire assets after NewScene because NewScene triggers UnloadUnusedAssets
            catalog = catalog != null
                ? catalog
                : AssetDatabase.LoadAssetAtPath<GridBuildingCatalogSO>(S4AssetImporter.MasterCatalogPath);
            var camConfig = AssetDatabase.LoadAssetAtPath<TownCameraConfig>(S4CameraConfigPath);
            var groundMat = AssetDatabase.LoadAssetAtPath<Material>(S4AssetImporter.MeadowS4MatPath);
            var tuanziPrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>(S1SandboxSetup.PrefabPath);
            var tuanziPrefab = tuanziPrefabGo != null ? tuanziPrefabGo.GetComponent<TuanziVisualFacade>() : null;

            // Ensure URP pipeline shadow distance fits wide 56x56m town view cleanly
            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(S1SandboxSetup.UrpAssetPath);
            if (urpAsset != null && urpAsset.shadowDistance < 65f)
            {
                urpAsset.shadowDistance = 75f;
                EditorUtility.SetDirty(urpAsset);
            }

            // Bright cheerful meadow lighting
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
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.985f, 0.955f, 1f);
            sun.intensity = 1.0f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.62f;
            sunGo.transform.rotation = Quaternion.Euler(46f, -34f, 0f);

            // Meadow Ground Plane (68m x 68m total; inner 56x56m is 28x28 primary 2m grid)
            var groundGo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            groundGo.name = "MeadowGround_S4_56x56";
            groundGo.transform.position = Vector3.zero;
            groundGo.transform.localScale = new Vector3(6.8f, 1f, 6.8f);
            var oldMeshCol = groundGo.GetComponent<Collider>();
            if (oldMeshCol != null) Object.DestroyImmediate(oldMeshCol);
            var boxCol = groundGo.AddComponent<BoxCollider>();
            boxCol.center = new Vector3(0f, -0.05f, 0f);
            boxCol.size = new Vector3(10f, 0.1f, 10f);
            if (groundMat != null) groundGo.GetComponent<Renderer>().sharedMaterial = groundMat;

            // Main Camera (M1_Camera)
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

            // Grid Building System (M4_GridBuilding)
            var gbGo = new GameObject("GridBuilding_System");
            var gb = gbGo.AddComponent<GridBuildingController>();
            var navMgr = gbGo.AddComponent<TownNavMeshManager>();
            var previewCtrl = gbGo.AddComponent<PlacementPreviewController>();
            var groundPaint = gbGo.AddComponent<TownGroundPaintController>();

            var gpSo = new SerializedObject(groundPaint);
            gpSo.FindProperty("groundRenderer").objectReferenceValue = groundGo.GetComponent<Renderer>();
            gpSo.ApplyModifiedPropertiesWithoutUndo();

            var gbSo = new SerializedObject(gb);
            gbSo.FindProperty("catalog").objectReferenceValue = catalog;
            gbSo.FindProperty("raycastCamera").objectReferenceValue = cam;
            gbSo.FindProperty("navMeshManager").objectReferenceValue = navMgr;
            gbSo.FindProperty("previewController").objectReferenceValue = previewCtrl;
            gbSo.FindProperty("groundPaintController").objectReferenceValue = groundPaint;
            gbSo.ApplyModifiedPropertiesWithoutUndo();
            gb.EnsureInitialized();

            // S4 Sandbox Controller
            var sandboxGo = new GameObject("S4_Sandbox");
            var sandbox = sandboxGo.AddComponent<S4SandboxController>();
            var walkersRoot = new GameObject("S4_Tuanzi_Walkers").transform;

            sandbox.SetSceneReferences(gb, camCtrl, sun, tuanziPrefab, walkersRoot);
            sandbox.PopulateStarterTown(forceRebuildNavImmediate: true);

            // Spawn 4 costumed 1.0m Tuanzi NavMesh walkers around the starter town
            var walkerList = new List<S4TuanziNavWalker>();
            if (tuanziPrefab != null)
            {
                var specs = new (string name, Vector3 pos, TuanziExpressionController.CandyTintPreset tint, string hatId, string handPropId, List<Vector3> route)[]
                {
                    ("镇长团团", new Vector3(1f, 0f, -1f), TuanziExpressionController.CandyTintPreset.MilkyWhite, "A_Hat_Mayor", "A_Prop_Mayor_Bell",
                        new List<Vector3> { new Vector3(-9f, 0f, -1f), new Vector3(11f, 0f, -1f), new Vector3(1f, 0f, -9f), new Vector3(1f, 0f, -1f) }),
                    ("甜点糖糖", new Vector3(-8f, 0f, -1f), TuanziExpressionController.CandyTintPreset.SakuraPink, "A_Hat_Chef", "A_Prop_Chef_Bread",
                        new List<Vector3> { new Vector3(-9f, 0f, -1f), new Vector3(1f, 0f, -1f), new Vector3(1f, 0f, -9f), new Vector3(-8f, 0f, -1f) }),
                    ("麦田笨笨", new Vector3(1f, 0f, -7f), TuanziExpressionController.CandyTintPreset.ButterCream, "A_Hat_Farmer", "A_Prop_Farmer_Wheat",
                        new List<Vector3> { new Vector3(1f, 0f, -9f), new Vector3(5f, 0f, -9f), new Vector3(1f, 0f, -1f), new Vector3(-5f, 0f, -1f) }),
                    ("木工芽芽", new Vector3(8f, 0f, -1f), TuanziExpressionController.CandyTintPreset.MintCandy, "A_Hat_Hardhat", "A_Prop_Lumber_Axe",
                        new List<Vector3> { new Vector3(11f, 0f, -1f), new Vector3(-3f, 0f, -1f), new Vector3(1f, 0f, -5f), new Vector3(11f, 0f, -1f) }),
                };

                foreach (var sp in specs)
                {
                    Vector3 spawnPos = sp.pos;
                    if (NavMesh.SamplePosition(sp.pos, out NavMeshHit hit, 3.0f, NavMesh.AllAreas))
                    {
                        spawnPos = hit.position;
                    }

                    var inst = (TuanziVisualFacade)PrefabUtility.InstantiatePrefab(tuanziPrefab);
                    PrefabUtility.UnpackPrefabInstance(inst.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    inst.transform.SetParent(walkersRoot, false);
                    inst.transform.position = spawnPos;
                    inst.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                    inst.ConfigureAppearance(sp.name, TuanziExpressionController.TuanziExpression.Happy, sp.tint, TuanziVisualFacade.TuanziAnimState.Idle, 0f);
                    if (inst.Animator != null) inst.Animator.Update(0f);
                    if (inst.SocketRig != null) inst.SocketRig.AutoBindSockets();

                    var walker = inst.gameObject.AddComponent<S4TuanziNavWalker>();
                    walker.Initialize(inst, sp.route);

                    var liveCatalog = catalog != null
                        ? catalog
                        : (gb.Catalog != null
                            ? gb.Catalog
                            : AssetDatabase.LoadAssetAtPath<GridBuildingCatalogSO>(S4AssetImporter.MasterCatalogPath));
                    if (liveCatalog != null)
                    {
                        var hatEntry = liveCatalog.accessories.Find(a => a.accessoryId == sp.hatId);
                        var propEntry = liveCatalog.accessories.Find(a => a.accessoryId == sp.handPropId);
                        walker.SetAccessories(hatEntry?.prefab, propEntry?.prefab);
                        Debug.Log($"[S4SandboxSetup] Walker '{sp.name}': hatFound={hatEntry != null}, hatPrefab={hatEntry?.prefab != null}, propPrefab={propEntry?.prefab != null}, socketHead={inst.SocketRig?.SocketHead != null}, headChildren={inst.SocketRig?.SocketHead?.childCount ?? -1}, wpCount={walker.Waypoints.Count}");
                    }
                    else
                    {
                        Debug.LogWarning("[S4SandboxSetup] Catalog was null while setting up S4 walkers!");
                    }

                    EditorUtility.SetDirty(walker);
                    EditorUtility.SetDirty(inst.gameObject);
                    walkerList.Add(walker);
                }
            }
            sandbox.SetWalkers(walkerList);

            // Persist S4 serialized references properly
            var sbSo = new SerializedObject(sandbox);
            sbSo.FindProperty("gridBuilding").objectReferenceValue = gb;
            sbSo.FindProperty("cameraController").objectReferenceValue = camCtrl;
            sbSo.FindProperty("sunLight").objectReferenceValue = sun;
            sbSo.FindProperty("tuanziPrefab").objectReferenceValue = tuanziPrefab;
            sbSo.FindProperty("walkersRoot").objectReferenceValue = walkersRoot;
            var wListProp = sbSo.FindProperty("walkers");
            wListProp.arraySize = walkerList.Count;
            for (int i = 0; i < walkerList.Count; i++)
            {
                wListProp.GetArrayElementAtIndex(i).objectReferenceValue = walkerList[i];
            }
            sbSo.ApplyModifiedPropertiesWithoutUndo();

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

            EditorSceneManager.SaveScene(scene, S4ScenePath);

            // Register Test_S4_GridBuilding in EditorBuildSettings while preserving S1 & S2
            var buildScenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!buildScenes.Exists(s => s.path == S4ScenePath))
            {
                buildScenes.Add(new EditorBuildSettingsScene(S4ScenePath, true));
                EditorBuildSettings.scenes = buildScenes.ToArray();
            }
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
