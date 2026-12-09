using System;
using System.Collections.Generic;
using System.IO;
using TuanTuanTown.Camera;
using TuanTuanTown.Core;
using TuanTuanTown.GrabPhysics;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.Sandbox.S5;
using TuanTuanTown.TuanziAI;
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
    /// One-click and batchmode builder for S5 (M5_TuanziAI: Autonomous AI, Dynamic Wardrobe,
    /// Slacking & 3D Mood Bubbles). Creates S5 configs, catalog, shared bubble assets, PF_Tuanzi_S5,
    /// and Test_S5_TuanziAI.unity while keeping S1, S2, and S4 assets/scenes 100% untouched.
    /// </summary>
    public static class S5SandboxSetup
    {
        public const string GrabConfigS5Path = "Assets/_Project/ScriptableObjects/GrabPhysicsConfig_S5.asset";
        public const string ProfessionCatalogPath = "Assets/_Project/ScriptableObjects/TuanziProfessionCatalog_Pack1.asset";
        public const string NeedsConfigPath = "Assets/_Project/ScriptableObjects/TuanziNeedsConfig_S5.asset";

        public const string BubbleIconAtlasPath = "Assets/_Project/Art/UI/T_MoodBubble_Icons.png";
        public const string BubbleMatPath = "Assets/_Project/Art/UI/M_Tuanzi_SpeechBubble.mat";
        public const string BubbleIconMatPath = "Assets/_Project/Art/UI/M_MoodBubble_Icons.mat";
        public const string BubbleTextMatPath = "Assets/_Project/Art/UI/M_Tuanzi_BubbleText.mat";

        public const string S5PrefabPath = "Assets/_Project/Prefabs/Characters/PF_Tuanzi_S5.prefab";
        public const string S5ScenePath = "Assets/_Project/Scenes/Tests/Test_S5_TuanziAI.unity";

        private const string AccessoriesFolder = "Assets/_Project/Prefabs/Accessories";

        [MenuItem("TuanTuanTown/S5/1. Build S5 TuanziAI Assets & Sandbox Scene", false, 70)]
        public static void BuildAll()
        {
            Debug.Log("[S5SandboxSetup] Starting S5 TuanziAI asset & sandbox build...");

            var gridCatalog = AssetDatabase.LoadAssetAtPath<GridBuildingCatalogSO>(S4AssetImporter.MasterCatalogPath);
            if (gridCatalog == null)
            {
                S4AssetImporter.ImportAllAndBuildCatalog();
                gridCatalog = AssetDatabase.LoadAssetAtPath<GridBuildingCatalogSO>(S4AssetImporter.MasterCatalogPath);
            }

            var grabConfig = CreateOrUpdateGrabConfigS5();
            var profCatalog = CreateOrUpdateProfessionCatalog();
            var needsConfig = CreateOrUpdateNeedsConfig();

            var iconAtlas = CreateOrUpdateIconAtlasAsset();
            var bubbleMat = CreateOrUpdateSpeechBubbleMaterial();
            var iconMat = CreateOrUpdateMoodIconMaterial(iconAtlas);
            var textMat = CreateOrUpdateBubbleTextMaterial();

            CreateOrUpdateS5TuanziPrefab(grabConfig, profCatalog, needsConfig, bubbleMat, iconMat, textMat, iconAtlas);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            CreateOrUpdateS5Scene(gridCatalog, grabConfig, profCatalog, needsConfig);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[S5SandboxSetup] S5 build completed successfully!");
        }

        public static void BuildAllFromBatchMode()
        {
            BuildAll();
        }

        private static GrabPhysicsConfig CreateOrUpdateGrabConfigS5()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GrabPhysicsConfig>(GrabConfigS5Path);
            if (cfg == null)
            {
                EnsureFolderForAsset(GrabConfigS5Path);
                cfg = ScriptableObject.CreateInstance<GrabPhysicsConfig>();
                AssetDatabase.CreateAsset(cfg, GrabConfigS5Path);
            }

            cfg.pickHoldThreshold = 0.12f;
            cfg.pickDragPixelThreshold = 10f;
            cfg.hoverHeight = 1.45f;
            cfg.springStiffness = 220f;
            cfg.springDamping = 17f;
            cfg.pendulumTiltFactor = 3.1f;
            cfg.maxPendulumTiltDeg = 38f;
            cfg.velocitySampleWindow = 0.11f;
            cfg.throwVelocityMultiplier = 1.15f;
            cfg.flickSpeedThreshold = 2.0f;
            cfg.throwUpwardPopRatio = 0.34f;
            cfg.minThrowUpwardSpeed = 2.6f;
            cfg.maxHorizontalThrowSpeed = 14.5f;
            cfg.maxVerticalThrowSpeed = 9.2f;
            cfg.gravity = 25f;
            cfg.bounceRestitution = 0.44f;
            cfg.groundFriction = 0.62f;
            cfg.minBounceSpeed = 1.8f;
            cfg.maxBounces = 2;
            cfg.meadowBoundsMin = new Vector2(-27.4f, -27.4f);
            cfg.meadowBoundsMax = new Vector2(27.4f, 27.4f);
            cfg.wallBounceRestitution = 0.55f;
            cfg.grabStretchBase = 32f;
            cfg.grabStretchSpeedBonus = 4.2f;
            cfg.impactSquashPerSpeed = 10.5f;
            cfg.blendShapeReturnSpeed = 11f;
            cfg.dizzyDuration = 1.5f;
            cfg.getUpDuration = 0.82f;
            cfg.zoneSnapSpeed = 8.5f;

            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static TuanziProfessionCatalogSO CreateOrUpdateProfessionCatalog()
        {
            var cat = AssetDatabase.LoadAssetAtPath<TuanziProfessionCatalogSO>(ProfessionCatalogPath);
            if (cat == null)
            {
                EnsureFolderForAsset(ProfessionCatalogPath);
                cat = ScriptableObject.CreateInstance<TuanziProfessionCatalogSO>();
                AssetDatabase.CreateAsset(cat, ProfessionCatalogPath);
            }

            GameObject LoadAcc(string id)
            {
                if (string.IsNullOrEmpty(id)) return null;
                return AssetDatabase.LoadAssetAtPath<GameObject>($"{AccessoriesFolder}/{id}.prefab");
            }

            cat.professions = new List<TuanziProfessionSpec>
            {
                MakeProf(TuanziProfessionId.Citizen,  "Citizen",  "市民团子", "B_MushroomCottage", "A_Hat_Citizen",  "A_Prop_Citizen_Mug",   null,                      1.00f),
                MakeProf(TuanziProfessionId.Farmer,   "Farmer",   "农夫团子", "B_WheatFarm",       "A_Hat_Farmer",   "A_Prop_Farmer_Wheat",  null,                      1.00f),
                MakeProf(TuanziProfessionId.Lumber,   "Lumber",   "木工团子", "B_LumberCamp",      "A_Hat_Hardhat",  "A_Prop_Lumber_Axe",    null,                      1.00f),
                MakeProf(TuanziProfessionId.Chef,     "Chef",     "面包师",   "B_CozyBakery",      "A_Hat_Chef",     "A_Prop_Chef_Bread",    null,                      1.00f),
                MakeProf(TuanziProfessionId.Mayor,    "Mayor",    "镇长团子", "B_TownPlaza",       "A_Hat_Mayor",    "A_Prop_Mayor_Bell",    null,                      1.02f),
                MakeProf(TuanziProfessionId.Merchant, "Merchant", "旅行商人", "B_TownPlaza",       "A_Hat_Merchant", null,                   "A_Prop_Merchant_Pack",    1.04f),
                MakeProf(TuanziProfessionId.Shopper,  "Shopper",  "逛街顾客", "B_CozyBakery",      "A_Hat_Shopper",  "A_Prop_Shopper_Bag",   null,                      0.98f),
                MakeProf(TuanziProfessionId.Gardener, "Gardener", "园丁花匠", "B_MushroomCottage", "A_Hat_Gardener", "A_Prop_Gardener_Can",  null,                      1.00f),
                MakeProf(TuanziProfessionId.Miner,    "Miner",    "矿工团子", "B_LumberCamp",      "A_Hat_Miner",    "A_Prop_Miner_Pickaxe", null,                      1.00f),
                MakeProf(TuanziProfessionId.Postman,  "Postman",  "邮差快递", "B_TownPlaza",       "A_Hat_Postman",  null,                   "A_Prop_Postman_Satchel",  1.12f),
            };

            TuanziProfessionSpec MakeProf(
                TuanziProfessionId pid, string roleKey, string cnName, string prefBuilding,
                string hatId, string handId, string backId, float speedMul)
            {
                return new TuanziProfessionSpec
                {
                    professionId = pid,
                    roleKey = roleKey,
                    displayName = cnName,
                    preferredBuildingId = prefBuilding,
                    headAccessoryId = hatId ?? string.Empty,
                    handAccessoryId = handId ?? string.Empty,
                    backAccessoryId = backId ?? string.Empty,
                    headPrefab = LoadAcc(hatId),
                    handRPrefab = LoadAcc(handId),
                    backPrefab = LoadAcc(backId),
                    moveSpeedMultiplier = speedMul,
                    workQuips = TuanziProfessionCatalogSO.GetDefaultWorkQuips(pid)
                };
            }

            cat.plants = new List<TuanziPlantSpec>
            {
                new TuanziPlantSpec { plantId = TuanziPlantId.Sprout, accessoryId = "A_Plant_Sprout", displayName = "经典嫩芽", prefab = LoadAcc("A_Plant_Sprout") },
                new TuanziPlantSpec { plantId = TuanziPlantId.Clover, accessoryId = "A_Plant_Clover", displayName = "幸运四叶草", prefab = LoadAcc("A_Plant_Clover") },
                new TuanziPlantSpec { plantId = TuanziPlantId.Daisy,  accessoryId = "A_Plant_Daisy",  displayName = "小雏菊",   prefab = LoadAcc("A_Plant_Daisy") },
            };

            EditorUtility.SetDirty(cat);
            return cat;
        }

        private static TuanziNeedsConfigSO CreateOrUpdateNeedsConfig()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<TuanziNeedsConfigSO>(NeedsConfigPath);
            if (cfg == null)
            {
                EnsureFolderForAsset(NeedsConfigPath);
                cfg = ScriptableObject.CreateInstance<TuanziNeedsConfigSO>();
                AssetDatabase.CreateAsset(cfg, NeedsConfigPath);
            }

            cfg.baseMoveSpeed = 2.35f;
            cfg.roadSpeedMultiplier = 1.35f;
            cfg.wanderRadius = 11.5f;
            cfg.playableBoundsMin = new Vector2(-27.4f, -27.4f);
            cfg.playableBoundsMax = new Vector2(27.4f, 27.4f);
            cfg.energeticThreshold = 70f;
            cfg.hungryThreshold = 25f;
            cfg.exhaustedThreshold = 20f;
            cfg.poutThreshold = 25f;
            cfg.energeticWorkMultiplier = 1.20f;
            cfg.hungryMoveMultiplier = 0.50f;
            cfg.hungryWorkMultiplier = 0.50f;
            cfg.workSatietyDrain = 1.10f;
            cfg.workStaminaDrain = 1.35f;
            cfg.workMoodDrain = 0.80f;
            cfg.moveSatietyDrain = 0.45f;
            cfg.moveStaminaDrain = 0.40f;
            cfg.idleMoodDrain = 0.22f;
            cfg.eatRecoveryPerSec = 26f;
            cfg.eatTargetSatiety = 88f;
            cfg.cottageRestStaminaPerSec = 20f;
            cfg.cottageRestMoodPerSec = 10f;
            cfg.restTargetStamina = 90f;
            cfg.slackSleepStaminaPerSec = 8.5f;
            cfg.slackMinDuration = 5.5f;
            cfg.slackWakeStamina = 65f;
            cfg.grabWakeMinStamina = 45f;
            cfg.grabWakeGraceSeconds = 8.0f;
            cfg.poutStrikeDuration = 15.0f;
            cfg.poutRecoverMood = 60f;
            cfg.plazaCheerMoodPerSec = 22f;
            cfg.slackCheckInterval = 11.0f;
            cfg.slackChanceBelowHalfStamina = 0.32f;
            cfg.ambientQuipIntervalMin = 6.5f;
            cfg.ambientQuipIntervalMax = 13.5f;
            cfg.bubbleDefaultDuration = 3.2f;

            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static Texture2D CreateOrUpdateIconAtlasAsset()
        {
            EnsureFolderForAsset(BubbleIconAtlasPath);
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", BubbleIconAtlasPath));
            var tex = TuanziMoodBubble3D.CreateProceduralIconAtlasTexture();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(BubbleIconAtlasPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(BubbleIconAtlasPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(BubbleIconAtlasPath);
        }

        private static Material CreateOrUpdateSpeechBubbleMaterial()
        {
            var sh = Shader.Find("TuanTuanTown/SpeechBubble");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
            var mat = LoadOrCreateMaterial(BubbleMatPath, sh);
            mat.SetColor("_BaseColor", new Color(1.00f, 0.99f, 0.96f, 0.96f));
            mat.SetColor("_BorderColor", new Color(0.45f, 0.34f, 0.28f, 0.95f));
            mat.SetFloat("_Aspect", 1.36f / 0.38f);
            mat.SetFloat("_CornerRadius", 0.34f);
            mat.SetFloat("_BorderThickness", 0.045f);
            mat.SetFloat("_TailSize", 0.14f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateMoodIconMaterial(Texture2D atlas)
        {
            var sh = Shader.Find("TuanTuanTown/MoodIcon");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
            var mat = LoadOrCreateMaterial(BubbleIconMatPath, sh);
            mat.SetTexture("_BaseMap", atlas);
            mat.SetColor("_BaseColor", Color.white);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateBubbleTextMaterial()
        {
            var sh = Shader.Find("TuanTuanTown/DynamicText");
            if (sh == null) sh = Shader.Find("GUI/Text Shader");
            var mat = LoadOrCreateMaterial(BubbleTextMatPath, sh);
            mat.SetTexture("_MainTex", null);
            mat.SetColor("_BaseColor", Color.white);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreateOrUpdateS5TuanziPrefab(
            GrabPhysicsConfig grabConfig,
            TuanziProfessionCatalogSO profCatalog,
            TuanziNeedsConfigSO needsConfig,
            Material bubbleMat,
            Material iconMat,
            Material textMat,
            Texture2D iconAtlas)
        {
            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(S1SandboxSetup.PrefabPath);
            if (basePrefab == null)
            {
                Debug.LogError($"[S5SandboxSetup] Base prefab missing at {S1SandboxSetup.PrefabPath}");
                return;
            }

            EnsureFolderForAsset(S5PrefabPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            instance.name = "PF_Tuanzi_S5";

            var grabbable = instance.GetComponent<TuanziGrabbable>();
            if (grabbable == null) grabbable = instance.AddComponent<TuanziGrabbable>();
            grabbable.AutoBind();
            grabbable.SetConfig(grabConfig);

            var agent = instance.GetComponent<NavMeshAgent>();
            if (agent == null) agent = instance.AddComponent<NavMeshAgent>();
            agent.radius = 0.34f;
            agent.height = 1.05f;
            agent.speed = needsConfig != null ? needsConfig.baseMoveSpeed : 2.35f;
            agent.angularSpeed = 520f;
            agent.acceleration = 16f;
            agent.stoppingDistance = 0.25f;
            agent.autoBraking = true;
            agent.areaMask = NavMesh.AllAreas;

            var wardrobe = instance.GetComponent<TuanziWardrobe>();
            if (wardrobe == null) wardrobe = instance.AddComponent<TuanziWardrobe>();
            wardrobe.SetCatalog(profCatalog);

            var bubble = instance.GetComponent<TuanziMoodBubble3D>();
            if (bubble == null) bubble = instance.AddComponent<TuanziMoodBubble3D>();
            bubble.EnsureBuilt(bubbleMat, iconMat, textMat, iconAtlas);
            bubble.HideBubble();

            // Keep serialized prefab referencing the persistent M_Tuanzi_BubbleText asset cleanly on disk
            // (at runtime/ShowQuip, TuanziMoodBubble3D dynamically binds its shared DontSave font atlas material).
            Transform quipTextTr = instance.transform.Find("MoodBubble_Root/QuipText");
            Renderer quipMr = quipTextTr != null ? quipTextTr.GetComponent<Renderer>() : null;
            if (quipMr != null && textMat != null)
            {
                quipMr.sharedMaterial = textMat;
            }

            var ai = instance.GetComponent<TuanziAIController>();
            if (ai == null) ai = instance.AddComponent<TuanziAIController>();
            var aiSo = new SerializedObject(ai);
            aiSo.FindProperty("professionCatalog").objectReferenceValue = profCatalog;
            aiSo.FindProperty("needsConfig").objectReferenceValue = needsConfig;
            aiSo.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(instance, S5PrefabPath);
            UnityEngine.Object.DestroyImmediate(instance);
        }

        private static void CreateOrUpdateS5Scene(
            GridBuildingCatalogSO gridCatalog,
            GrabPhysicsConfig grabConfig,
            TuanziProfessionCatalogSO profCatalog,
            TuanziNeedsConfigSO needsConfig)
        {
            EnsureFolderForAsset(S5ScenePath);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Re-acquire persisted assets after NewScene
            if (gridCatalog == null) gridCatalog = AssetDatabase.LoadAssetAtPath<GridBuildingCatalogSO>(S4AssetImporter.MasterCatalogPath);
            if (grabConfig == null) grabConfig = AssetDatabase.LoadAssetAtPath<GrabPhysicsConfig>(GrabConfigS5Path);
            if (profCatalog == null) profCatalog = AssetDatabase.LoadAssetAtPath<TuanziProfessionCatalogSO>(ProfessionCatalogPath);
            if (needsConfig == null) needsConfig = AssetDatabase.LoadAssetAtPath<TuanziNeedsConfigSO>(NeedsConfigPath);

            var camConfig = AssetDatabase.LoadAssetAtPath<TownCameraConfig>(S4SandboxSetup.S4CameraConfigPath);
            var groundMat = AssetDatabase.LoadAssetAtPath<Material>(S4AssetImporter.MeadowS4MatPath);
            var dropZoneMat = AssetDatabase.LoadAssetAtPath<Material>(S2SandboxSetup.DropZoneMatPath);
            var reticleMat = AssetDatabase.LoadAssetAtPath<Material>(S2SandboxSetup.LandingReticleMatPath);
            var arcMat = AssetDatabase.LoadAssetAtPath<Material>(S2SandboxSetup.TrajectoryArcMatPath);
            var tuanziS5PrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>(S5PrefabPath);
            var tuanziS5Prefab = tuanziS5PrefabGo != null ? tuanziS5PrefabGo.GetComponent<TuanziAIController>() : null;

            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(S1SandboxSetup.UrpAssetPath);
            if (urpAsset != null && urpAsset.shadowDistance < 65f)
            {
                urpAsset.shadowDistance = 75f;
                EditorUtility.SetDirty(urpAsset);
            }

            // Studio lighting matching S4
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

            // Meadow Ground Plane (68x68m, inner 56x56m grid)
            var groundGo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            groundGo.name = "MeadowGround_S5_56x56";
            groundGo.transform.position = Vector3.zero;
            groundGo.transform.localScale = new Vector3(6.8f, 1f, 6.8f);
            var oldMeshCol = groundGo.GetComponent<Collider>();
            if (oldMeshCol != null) UnityEngine.Object.DestroyImmediate(oldMeshCol);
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

            // GridBuilding System (M4_GridBuilding)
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

            // GodHandGrabber (M3_GrabPhysics, 56x56m bounds)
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
            UnityEngine.Object.DestroyImmediate(reticleGo.GetComponent<Collider>());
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

            // Workforce Coordinator (M5_TuanziAI)
            var coordGo = new GameObject("TownWorkforce_Coordinator");
            var coordinator = coordGo.AddComponent<TownWorkforceCoordinator>();
            coordinator.Configure(profCatalog, needsConfig, dropZoneMat);

            // Sandbox Controller
            var sandboxGo = new GameObject("S5_Sandbox");
            var sandbox = sandboxGo.AddComponent<S5SandboxController>();
            var tuanziRoot = new GameObject("S5_Town_Tuanzis").transform;
            sandbox.SetSceneReferences(gb, camCtrl, grabber, coordinator, tuanziS5Prefab, tuanziRoot, sun);
            sandbox.PopulateStarterTown(forceRebuildNavImmediate: true);

            // Spawn 6 lively S5 Tuanzis (diverse candy tints, plants, and starter professions/buildings)
            var createdTuanzis = new List<TuanziAIController>();
            if (tuanziS5PrefabGo != null)
            {
                ITownBuilding FindB(string id) => coordinator.FindNearestBuilding(Vector3.zero, id, null, false);

                var specs = new (string name, Vector3 pos, TuanziExpressionController.CandyTintPreset tint, TuanziProfessionId prof, TuanziPlantId plant, string buildingId)[]
                {
                    ("镇长团团", new Vector3( 0.0f, 0f, -1.0f), TuanziExpressionController.CandyTintPreset.MilkyWhite,    TuanziProfessionId.Mayor,   TuanziPlantId.Default, "B_TownPlaza"),
                    ("烘焙糖糖", new Vector3(-9.0f, 0f,  1.4f), TuanziExpressionController.CandyTintPreset.SakuraPink,    TuanziProfessionId.Chef,    TuanziPlantId.Clover,  "B_CozyBakery"),
                    ("麦田笨笨", new Vector3(-12.0f, 0f, -14.6f), TuanziExpressionController.CandyTintPreset.ButterCream, TuanziProfessionId.Farmer,  TuanziPlantId.Sprout,  "B_WheatFarm"),
                    ("木工芽芽", new Vector3(11.0f, 0f, -13.6f), TuanziExpressionController.CandyTintPreset.MintCandy,   TuanziProfessionId.Lumber,  TuanziPlantId.Daisy,   "B_LumberCamp"),
                    ("居民困困", new Vector3( 8.2f, 0f,  1.4f), TuanziExpressionController.CandyTintPreset.SkyBaby,       TuanziProfessionId.Citizen, TuanziPlantId.Default, "B_MushroomCottage"),
                    ("邮差芋泥", new Vector3(-3.5f, 0f, -1.0f), TuanziExpressionController.CandyTintPreset.LavenderMochi, TuanziProfessionId.Postman, TuanziPlantId.Clover,  null),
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

            sandbox.SetTuanzis(createdTuanzis);

            // Persist S5 serialized references cleanly
            var sbSo = new SerializedObject(sandbox);
            sbSo.FindProperty("gridBuilding").objectReferenceValue = gb;
            sbSo.FindProperty("cameraController").objectReferenceValue = camCtrl;
            sbSo.FindProperty("godHand").objectReferenceValue = grabber;
            sbSo.FindProperty("workforceCoordinator").objectReferenceValue = coordinator;
            sbSo.FindProperty("tuanziS5Prefab").objectReferenceValue = tuanziS5Prefab;
            sbSo.FindProperty("tuanziRoot").objectReferenceValue = tuanziRoot;
            sbSo.FindProperty("sunLight").objectReferenceValue = sun;
            var tProp = sbSo.FindProperty("tuanzis");
            tProp.arraySize = createdTuanzis.Count;
            for (int i = 0; i < createdTuanzis.Count; i++)
            {
                tProp.GetArrayElementAtIndex(i).objectReferenceValue = createdTuanzis[i];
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

            EditorSceneManager.SaveScene(scene, S5ScenePath);

            // Register Test_S5_TuanziAI while preserving S1, S2, and S4 scenes
            var buildScenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!buildScenes.Exists(s => s.path == S5ScenePath))
            {
                buildScenes.Add(new EditorBuildSettingsScene(S5ScenePath, true));
                EditorBuildSettings.scenes = buildScenes.ToArray();
            }
        }

        private static Material LoadOrCreateMaterial(string path, Shader shader)
        {
            EnsureFolderForAsset(path);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            return mat;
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
