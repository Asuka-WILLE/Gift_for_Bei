using System.Collections.Generic;
using System.IO;
using TuanTuanTown.Camera;
using TuanTuanTown.GrabPhysics;
using TuanTuanTown.Sandbox.S2;
using TuanTuanTown.TuanziVisual;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TuanTuanTown.Editor
{
    /// <summary>
    /// One-click & batchmode builder for S2 ("无情大手" Grab Physics).
    /// Leaves S1 assets (PF_Tuanzi_Base & Test_S1) 100% untouched; creates PF_Tuanzi_S2 variant,
    /// DropRing materials, GrabPhysicsConfig_S2, and Test_S2_GrabPhysics.unity sandbox scene.
    /// </summary>
    public static class S2SandboxSetup
    {
        public const string GrabConfigPath = "Assets/_Project/ScriptableObjects/GrabPhysicsConfig_S2.asset";
        public const string DropZoneMatPath = "Assets/_Project/Art/Environment/M_DropZone_Ring.mat";
        public const string LandingReticleMatPath = "Assets/_Project/Art/Environment/M_Landing_Reticle.mat";
        public const string TrajectoryArcMatPath = "Assets/_Project/Art/Environment/M_Trajectory_Arc.mat";
        public const string S2PrefabPath = "Assets/_Project/Prefabs/Characters/PF_Tuanzi_S2.prefab";
        public const string S2ScenePath = "Assets/_Project/Scenes/Tests/Test_S2_GrabPhysics.unity";

        [MenuItem("TuanTuanTown/S2/1. Build S2 Grab Physics Assets & Sandbox Scene", false, 30)]
        public static void BuildAll()
        {
            Debug.Log("[S2SandboxSetup] Starting S2 Grab Physics asset & sandbox build...");

            var grabConfig = CreateOrUpdateGrabConfig();
            CreateOrUpdateDropZoneMaterial();
            CreateOrUpdateLandingReticleMaterial();
            CreateOrUpdateTrajectoryMaterial();
            CreateOrUpdateS2TuanziPrefab(grabConfig);

            AssetDatabase.SaveAssets();

            CreateOrUpdateS2Scene();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[S2SandboxSetup] S2 build completed successfully!");
        }

        public static void BuildAllFromBatchMode()
        {
            BuildAll();
        }

        private static GrabPhysicsConfig CreateOrUpdateGrabConfig()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GrabPhysicsConfig>(GrabConfigPath);
            if (cfg == null)
            {
                EnsureFolderForAsset(GrabConfigPath);
                cfg = ScriptableObject.CreateInstance<GrabPhysicsConfig>();
                AssetDatabase.CreateAsset(cfg, GrabConfigPath);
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
            cfg.meadowBoundsMin = new Vector2(-13.4f, -13.4f);
            cfg.meadowBoundsMax = new Vector2(13.4f, 13.4f);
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

        private static Material CreateOrUpdateDropZoneMaterial()
        {
            var sh = Shader.Find("TuanTuanTown/DropRing");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");

            var mat = LoadOrCreateMaterial(DropZoneMatPath, sh);
            mat.SetColor("_BaseColor", new Color(0.32f, 0.90f, 0.72f, 0.85f));
            mat.SetColor("_HighlightColor", new Color(1.00f, 0.88f, 0.28f, 0.96f));
            mat.SetFloat("_HighlightAmount", 0f);
            mat.SetFloat("_RingRadius", 0.44f);
            mat.SetFloat("_RingThickness", 0.062f);
            mat.SetFloat("_FillOpacity", 0.22f);
            mat.SetFloat("_DashCount", 0f);
            mat.SetFloat("_PulseSpeed", 2.4f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateLandingReticleMaterial()
        {
            var sh = Shader.Find("TuanTuanTown/DropRing");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");

            var mat = LoadOrCreateMaterial(LandingReticleMatPath, sh);
            mat.SetColor("_BaseColor", new Color(0.98f, 0.99f, 1.00f, 0.90f));
            mat.SetColor("_HighlightColor", new Color(1.00f, 0.88f, 0.30f, 0.98f));
            mat.SetFloat("_HighlightAmount", 0f);
            mat.SetFloat("_RingRadius", 0.42f);
            mat.SetFloat("_RingThickness", 0.075f);
            mat.SetFloat("_FillOpacity", 0.14f);
            mat.SetFloat("_DashCount", 14f);
            mat.SetFloat("_PulseSpeed", 4.2f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateTrajectoryMaterial()
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");

            var mat = LoadOrCreateMaterial(TrajectoryArcMatPath, sh);
            mat.SetColor("_BaseColor", new Color(1.0f, 0.96f, 0.78f, 0.92f));
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 0f);   // Alpha
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = (int)RenderQueue.Transparent + 12;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreateOrUpdateS2TuanziPrefab(GrabPhysicsConfig grabConfig)
        {
            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(S1SandboxSetup.PrefabPath);
            if (basePrefab == null)
            {
                Debug.LogError($"[S2SandboxSetup] Base prefab missing at {S1SandboxSetup.PrefabPath}");
                return;
            }

            EnsureFolderForAsset(S2PrefabPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            instance.name = "PF_Tuanzi_S2";

            var grabbable = instance.GetComponent<TuanziGrabbable>();
            if (grabbable == null) grabbable = instance.AddComponent<TuanziGrabbable>();
            grabbable.AutoBind();
            grabbable.SetConfig(grabConfig);

            PrefabUtility.SaveAsPrefabAsset(instance, S2PrefabPath);
            Object.DestroyImmediate(instance);
        }

        private static void CreateOrUpdateS2Scene()
        {
            EnsureFolderForAsset(S2ScenePath);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Reload all persisted assets cleanly after NewScene()
            var prefabGo = AssetDatabase.LoadAssetAtPath<GameObject>(S2PrefabPath);
            var grabConfig = AssetDatabase.LoadAssetAtPath<GrabPhysicsConfig>(GrabConfigPath);
            var groundMat = AssetDatabase.LoadAssetAtPath<Material>(S1SandboxSetup.GroundMatPath);
            var camConfig = AssetDatabase.LoadAssetAtPath<TownCameraConfig>(S1SandboxSetup.CameraConfigPath);
            var zoneMat = AssetDatabase.LoadAssetAtPath<Material>(DropZoneMatPath);
            var reticleMat = AssetDatabase.LoadAssetAtPath<Material>(LandingReticleMatPath);
            var arcMat = AssetDatabase.LoadAssetAtPath<Material>(TrajectoryArcMatPath);

            if (prefabGo == null || grabConfig == null || groundMat == null || camConfig == null)
            {
                Debug.LogError("[S2SandboxSetup] Missing required persisted assets for S2 scene.");
                return;
            }

            // Bright cheerful meadow lighting matching S1 studio standard
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.84f, 0.93f, 1.00f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.95f, 0.96f, 0.94f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.76f, 0.86f, 0.72f, 1f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.82f, 0.92f, 0.98f, 1f);
            RenderSettings.fogStartDistance = 26f;
            RenderSettings.fogEndDistance = 68f;

            var sunGo = new GameObject("Directional Light (Studio Sun)");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.985f, 0.955f, 1f);
            sun.intensity = 1.0f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.62f;
            sunGo.transform.rotation = Quaternion.Euler(46f, -34f, 0f);

            // Meadow Ground Plane (34m x 34m, playable bounds +-13.4m)
            var groundGo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            groundGo.name = "MeadowGround_S2";
            groundGo.transform.position = Vector3.zero;
            groundGo.transform.localScale = new Vector3(3.4f, 1f, 3.4f);
            groundGo.GetComponent<Renderer>().sharedMaterial = groundMat;

            // Main Camera (M1_Camera, default 35 deg pitch + middle-mouse angle control)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.81f, 0.91f, 0.98f, 1f);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 150f;
            cam.fieldOfView = camConfig.dioramaFov;
            camGo.AddComponent<AudioListener>();
            var urpCamData = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCamData.renderShadows = true;
            urpCamData.antialiasing = AntialiasingMode.None;

            var camCtrl = camGo.AddComponent<TownCameraController>();
            var camSo = new SerializedObject(camCtrl);
            camSo.FindProperty("targetCamera").objectReferenceValue = cam;
            camSo.FindProperty("config").objectReferenceValue = camConfig;
            camSo.ApplyModifiedPropertiesWithoutUndo();
            camCtrl.EnsureInitialized();
            camCtrl.SetTargetPivot(new Vector3(0f, 0f, 1.4f));
            camCtrl.SnapImmediate();

            // GodHandGrabber + Parabolic Trajectory Line + Dynamic Ground Reticle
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

            // 3 Glowing Test Target Drop Zones
            var zonesRoot = new GameObject("TargetDropZones").transform;
            var zoneSpecs = new (string id, string label, Vector3 pos, Color baseCol, Color hiCol,
                TuanziExpressionController.TuanziExpression expr, TuanziVisualFacade.TuanziAnimState anim)[]
            {
                ("zone_bakery", "面包房上岗区", new Vector3(-3.6f, 0.02f, 3.2f),
                    new Color(1.00f, 0.68f, 0.44f, 0.85f), new Color(1.00f, 0.90f, 0.30f, 0.98f),
                    TuanziExpressionController.TuanziExpression.Happy, TuanziVisualFacade.TuanziAnimState.Idle),
                ("zone_lumber", "伐木营地光圈", new Vector3(0.0f, 0.02f, 3.9f),
                    new Color(0.28f, 0.88f, 0.66f, 0.85f), new Color(1.00f, 0.90f, 0.30f, 0.98f),
                    TuanziExpressionController.TuanziExpression.Work, TuanziVisualFacade.TuanziAnimState.Work),
                ("zone_park", "公园长椅休息区", new Vector3(3.6f, 0.02f, 3.2f),
                    new Color(0.45f, 0.78f, 1.00f, 0.85f), new Color(1.00f, 0.90f, 0.30f, 0.98f),
                    TuanziExpressionController.TuanziExpression.SlackSleep, TuanziVisualFacade.TuanziAnimState.Slack_Sleep),
            };

            var createdZones = new List<GrabDropZoneTrigger>(zoneSpecs.Length);
            foreach (var zs in zoneSpecs)
            {
                var zGo = new GameObject($"DropZone_{zs.id}");
                zGo.transform.SetParent(zonesRoot, false);
                zGo.transform.position = zs.pos;

                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = "RingVisual";
                quad.transform.SetParent(zGo.transform, false);
                quad.transform.localPosition = Vector3.zero;
                quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Object.DestroyImmediate(quad.GetComponent<Collider>());
                var rend = quad.GetComponent<Renderer>();
                rend.sharedMaterial = zoneMat;
                rend.shadowCastingMode = ShadowCastingMode.Off;
                rend.receiveShadows = false;

                var trigger = zGo.AddComponent<GrabDropZoneTrigger>();
                trigger.Configure(zs.id, zs.label, 1.45f, zs.baseCol, zs.hiCol, zs.expr, zs.anim, rend);
                createdZones.Add(trigger);
            }

            // 6 Interactive Grabbable Tuanzis on the foreground meadow
            float faceYaw = S1SandboxSetup.DetermineFacingCameraYaw(prefabGo.GetComponent<TuanziVisualFacade>());
            var tuanziRoot = new GameObject("GrabbableTuanzis").transform;
            var tuanziSpecs = new (string name, Vector3 pos, float yawOff,
                TuanziExpressionController.TuanziExpression expr,
                TuanziExpressionController.CandyTintPreset tint)[]
            {
                ("团团", new Vector3(-0.7f, 0f, -0.4f),  -6f, TuanziExpressionController.TuanziExpression.Default, TuanziExpressionController.CandyTintPreset.MilkyWhite),
                ("糖糖", new Vector3( 0.8f, 0f, -0.4f),   8f, TuanziExpressionController.TuanziExpression.Happy,   TuanziExpressionController.CandyTintPreset.SakuraPink),
                ("笨笨", new Vector3(-2.3f, 0f, -0.2f),  14f, TuanziExpressionController.TuanziExpression.Pout,    TuanziExpressionController.CandyTintPreset.ButterCream),
                ("芽芽", new Vector3( 2.3f, 0f, -0.2f), -14f, TuanziExpressionController.TuanziExpression.Work,    TuanziExpressionController.CandyTintPreset.MintCandy),
                ("困困", new Vector3(-3.8f, 0f,  0.3f),  22f, TuanziExpressionController.TuanziExpression.Default, TuanziExpressionController.CandyTintPreset.SkyBaby),
                ("芋泥", new Vector3( 3.8f, 0f,  0.3f), -22f, TuanziExpressionController.TuanziExpression.Happy,   TuanziExpressionController.CandyTintPreset.LavenderMochi),
            };

            var createdTuanzis = new List<TuanziGrabbable>(tuanziSpecs.Length);
            foreach (var ts in tuanziSpecs)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefabGo);
                inst.transform.SetParent(tuanziRoot, false);
                inst.transform.position = ts.pos;
                inst.transform.rotation = Quaternion.Euler(0f, faceYaw + ts.yawOff, 0f);

                var facade = inst.GetComponent<TuanziVisualFacade>();
                facade.ConfigureAppearance(ts.name, ts.expr, ts.tint, TuanziVisualFacade.TuanziAnimState.Idle, 0f);

                var grabbable = inst.GetComponent<TuanziGrabbable>();
                grabbable.SetConfig(grabConfig);
                createdTuanzis.Add(grabbable);
            }

            // Wire S2SandboxController
            var sandboxGo = new GameObject("S2_Sandbox");
            var sandboxCtrl = sandboxGo.AddComponent<S2SandboxController>();
            var sbSo = new SerializedObject(sandboxCtrl);
            sbSo.FindProperty("godHand").objectReferenceValue = grabber;
            sbSo.FindProperty("cameraController").objectReferenceValue = camCtrl;

            var tProp = sbSo.FindProperty("sandboxTuanzis");
            tProp.arraySize = createdTuanzis.Count;
            for (int i = 0; i < createdTuanzis.Count; i++)
            {
                tProp.GetArrayElementAtIndex(i).objectReferenceValue = createdTuanzis[i];
            }

            var zProp = sbSo.FindProperty("dropZones");
            zProp.arraySize = createdZones.Count;
            for (int i = 0; i < createdZones.Count; i++)
            {
                zProp.GetArrayElementAtIndex(i).objectReferenceValue = createdZones[i];
            }
            sbSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, S2ScenePath);

            // Keep both S1 and S2 test scenes in EditorBuildSettings
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(S1SandboxSetup.S1ScenePath, true),
                new EditorBuildSettingsScene(S2ScenePath, true)
            };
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
