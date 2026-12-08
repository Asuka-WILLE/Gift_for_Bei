using System.Collections.Generic;
using System.IO;
using TuanTuanTown.Camera;
using TuanTuanTown.Sandbox.S1;
using TuanTuanTown.TuanziVisual;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TuanTuanTown.Editor
{
    /// <summary>
    /// One-click & batchmode builder for S1 (URP Pipeline, Tuanzi v1.3 Materials/Animator/Prefab,
    /// M1_Camera Config, and Test_S1_VisualAndCamera.unity sandbox scene).
    /// </summary>
    public static class S1SandboxSetup
    {
        public const string UrpAssetPath = "Assets/_Project/Settings/URP_TuanTuanTown.asset";
        public const string RendererAssetPath = "Assets/_Project/Settings/URP_TuanTuanTown_Renderer.asset";
        public const string CameraConfigPath = "Assets/_Project/ScriptableObjects/TownCameraConfig_S1.asset";

        public const string TuanziFbxPath = "Assets/_Project/Art/Characters/Tuanzi/Tuanzi_Base.fbx";
        public const string BodyTexPath = "Assets/_Project/Art/Characters/Tuanzi/Textures/T_Tuanzi_Body_Albedo.png";
        public const string FaceTexPath = "Assets/_Project/Art/Characters/Tuanzi/Textures/T_Tuanzi_FaceAtlas.png";
        public const string SproutTexPath = "Assets/_Project/Art/Characters/Tuanzi/Textures/T_Tuanzi_Sprout_Albedo.png";

        public const string BodyMatPath = "Assets/_Project/Art/Characters/Tuanzi/Materials/M_Tuanzi_Body.mat";
        public const string FaceMatPath = "Assets/_Project/Art/Characters/Tuanzi/Materials/M_Tuanzi_Face.mat";
        public const string SproutMatPath = "Assets/_Project/Art/Characters/Tuanzi/Materials/M_Tuanzi_Sprout.mat";
        public const string GroundMatPath = "Assets/_Project/Art/Environment/M_Stylized_Meadow.mat";

        public const string AnimatorPath = "Assets/_Project/Art/Characters/Tuanzi/Animations/Tuanzi.controller";
        public const string PrefabPath = "Assets/_Project/Prefabs/Characters/PF_Tuanzi_Base.prefab";
        public const string S1ScenePath = "Assets/_Project/Scenes/Tests/Test_S1_VisualAndCamera.unity";

        [MenuItem("TuanTuanTown/S1/1. Build All S1 Assets & Sandbox Scene", false, 10)]
        public static void BuildAll()
        {
            Debug.Log("[S1SandboxSetup] Starting S1 full asset & sandbox setup...");

            EnsureUrpPipeline();
            ConfigureTuanziTextures();
            ConfigureTuanziFbxImport();

            var bodyMat = CreateOrUpdateBodyMaterial();
            var faceMat = CreateOrUpdateFaceMaterial();
            var sproutMat = CreateOrUpdateSproutMaterial();
            var groundMat = CreateOrUpdateGroundMaterial();

            var animatorController = CreateOrUpdateAnimatorController();
            CreateOrUpdateTuanziPrefab(bodyMat, faceMat, sproutMat, animatorController);
            CreateOrUpdateCameraConfig();

            // Persist all assets BEFORE NewScene() triggers UnloadUnusedAssets
            AssetDatabase.SaveAssets();

            CreateOrUpdateS1Scene();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[S1SandboxSetup] S1 setup completed successfully!");
        }

        public static void BuildAllFromBatchMode()
        {
            BuildAll();
        }

        private static void EnsureUrpPipeline()
        {
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererAssetPath);
            if (rendererData == null)
            {
                EnsureFolderForAsset(RendererAssetPath);
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, RendererAssetPath);
                ResourceReloader.ReloadAllNullIn(rendererData, UniversalRenderPipelineAsset.packagePath);
                EditorUtility.SetDirty(rendererData);
            }

            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (urpAsset == null)
            {
                EnsureFolderForAsset(UrpAssetPath);
                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(urpAsset, UrpAssetPath);
            }

            urpAsset.msaaSampleCount = 4;
            urpAsset.shadowDistance = 45f;
            urpAsset.useSRPBatcher = true;

            // Enable soft shadows & crisp shadow map resolution via SerializedObject
            var so = new SerializedObject(urpAsset);
            SetPropInt(so, "m_MainLightShadowmapResolution", 2048);
            SetPropBool(so, "m_SoftShadowsSupported", true);
            SetPropInt(so, "m_ShadowCascadeCount", 2);
            SetPropFloat(so, "m_ShadowDepthBias", 1.0f);
            SetPropFloat(so, "m_ShadowNormalBias", 1.0f);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urpAsset);

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            int prevQuality = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urpAsset;
            }
            QualitySettings.SetQualityLevel(prevQuality, false);
        }

        private static void ConfigureTuanziTextures()
        {
            ConfigureTexture(BodyTexPath, alphaIsTransparency: false, mipmapEnabled: true, wrapClamp: true);
            ConfigureTexture(FaceTexPath, alphaIsTransparency: true, mipmapEnabled: false, wrapClamp: true);
            ConfigureTexture(SproutTexPath, alphaIsTransparency: false, mipmapEnabled: true, wrapClamp: true);
        }

        private static void ConfigureTexture(string assetPath, bool alphaIsTransparency, bool mipmapEnabled, bool wrapClamp)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[S1SandboxSetup] TextureImporter not found at {assetPath}");
                return;
            }

            bool dirty = false;
            if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; dirty = true; }
            if (!importer.sRGBTexture) { importer.sRGBTexture = true; dirty = true; }
            if (importer.alphaIsTransparency != alphaIsTransparency) { importer.alphaIsTransparency = alphaIsTransparency; dirty = true; }
            if (importer.mipmapEnabled != mipmapEnabled) { importer.mipmapEnabled = mipmapEnabled; dirty = true; }
            var desiredWrap = wrapClamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            if (importer.wrapMode != desiredWrap) { importer.wrapMode = desiredWrap; dirty = true; }
            if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; dirty = true; }
            if (importer.anisoLevel != 4) { importer.anisoLevel = 4; dirty = true; }
            if (importer.textureCompression != TextureImporterCompression.CompressedHQ)
            {
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                dirty = true;
            }

            if (dirty) importer.SaveAndReimport();
        }

        private static void ConfigureTuanziFbxImport()
        {
            var importer = AssetImporter.GetAtPath(TuanziFbxPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError($"[S1SandboxSetup] Missing Tuanzi FBX at {TuanziFbxPath}");
                return;
            }

            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importBlendShapes = true;
            importer.importAnimation = true;
            importer.importNormals = ModelImporterNormals.Import;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;

            var defaultClips = importer.defaultClipAnimations;
            if (defaultClips != null && defaultClips.Length > 0)
            {
                var configured = new ModelImporterClipAnimation[defaultClips.Length];
                for (int i = 0; i < defaultClips.Length; i++)
                {
                    var clip = defaultClips[i];
                    // Strip Blender rig prefixes like "Tuanzi_Rig|" if present
                    string cleanName = clip.name;
                    int barIdx = cleanName.LastIndexOf('|');
                    if (barIdx >= 0 && barIdx < cleanName.Length - 1)
                    {
                        cleanName = cleanName.Substring(barIdx + 1);
                    }
                    clip.name = cleanName;
                    clip.loopTime = !cleanName.Equals("GetUp", System.StringComparison.OrdinalIgnoreCase);
                    configured[i] = clip;
                }
                importer.clipAnimations = configured;
            }

            importer.SaveAndReimport();
        }

        private static Material CreateOrUpdateBodyMaterial()
        {
            var shader = Shader.Find("TuanTuanTown/SoftToonLit");
            if (shader == null)
            {
                Debug.LogError("[S1SandboxSetup] Shader TuanTuanTown/SoftToonLit not found!");
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }

            var mat = LoadOrCreateMaterial(BodyMatPath, shader);
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(BodyTexPath));
            mat.SetColor("_BaseColor", Color.white);
            // Clean soft pastel shadow so white mochi stays milky white with silky 3D spherical volume
            mat.SetColor("_ShadowColor", new Color(0.81f, 0.84f, 0.90f, 1f));
            mat.SetFloat("_ShadowThreshold", 0.14f);
            mat.SetFloat("_ShadowFeather", 0.38f);
            mat.SetFloat("_ShadowReceiveStrength", 0.35f);
            mat.SetColor("_RimColor", new Color(1.0f, 0.99f, 0.97f, 1f));
            mat.SetFloat("_RimPower", 3.4f);
            mat.SetFloat("_RimIntensity", 0.14f);
            mat.SetFloat("_SpecPower", 20f);
            mat.SetFloat("_SpecIntensity", 0.045f);
            mat.SetFloat("_AmbientLift", 0.08f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateFaceMaterial()
        {
            var shader = Shader.Find("TuanTuanTown/FaceDecal");
            if (shader == null)
            {
                Debug.LogError("[S1SandboxSetup] Shader TuanTuanTown/FaceDecal not found!");
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }

            var mat = LoadOrCreateMaterial(FaceMatPath, shader);
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(FaceTexPath));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetVector("_BaseMap_ST", new Vector4(1f, 1f, 0f, 0f));
            mat.SetFloat("_LightInfluence", 0.10f);
            mat.SetFloat("_AlphaCutoff", 0.005f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateSproutMaterial()
        {
            var shader = Shader.Find("TuanTuanTown/SoftToonLit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");

            var mat = LoadOrCreateMaterial(SproutMatPath, shader);
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(SproutTexPath));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_ShadowColor", new Color(0.72f, 0.88f, 0.62f, 1f));
            mat.SetFloat("_ShadowThreshold", 0.04f);
            mat.SetFloat("_ShadowFeather", 0.26f);
            mat.SetFloat("_ShadowReceiveStrength", 0.30f);
            mat.SetColor("_RimColor", new Color(0.95f, 1.0f, 0.80f, 1f));
            mat.SetFloat("_RimPower", 2.8f);
            mat.SetFloat("_RimIntensity", 0.26f);
            mat.SetFloat("_SpecPower", 22f);
            mat.SetFloat("_SpecIntensity", 0.12f);
            mat.SetFloat("_AmbientLift", 0.14f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateGroundMaterial()
        {
            var shader = Shader.Find("TuanTuanTown/StylizedGround");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");

            var mat = LoadOrCreateMaterial(GroundMatPath, shader);
            mat.SetColor("_GrassColorA", new Color(0.67f, 0.88f, 0.59f, 1f));
            mat.SetColor("_GrassColorB", new Color(0.60f, 0.83f, 0.53f, 1f));
            mat.SetColor("_GridLineColor", new Color(0.96f, 0.99f, 0.94f, 1f));
            mat.SetFloat("_GridOpacity", 0.16f);
            mat.SetFloat("_GridLineWidth", 0.024f);
            mat.SetColor("_ShadowColor", new Color(0.45f, 0.65f, 0.47f, 1f));
            mat.SetFloat("_ShadowStrength", 0.44f);
            mat.SetFloat("_MeadowRadius", 16f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static AnimatorController CreateOrUpdateAnimatorController()
        {
            EnsureFolderForAsset(AnimatorPath);
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimatorPath) != null)
            {
                AssetDatabase.DeleteAsset(AnimatorPath);
            }

            var controller = AnimatorController.CreateAnimatorControllerAtPath(AnimatorPath);
            var rootStateMachine = controller.layers[0].stateMachine;

            var subAssets = AssetDatabase.LoadAllAssetsAtPath(TuanziFbxPath);
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var obj in subAssets)
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    clips[clip.name] = clip;
                }
            }

            string[] orderedStates = { "Idle", "Run", "Grabbed_Struggle", "Work", "Slack_Sleep", "GetUp" };
            AnimatorState idleState = null;

            for (int i = 0; i < orderedStates.Length; i++)
            {
                string sname = orderedStates[i];
                var state = rootStateMachine.AddState(sname, new Vector3(280f, i * 64f, 0f));
                if (clips.TryGetValue(sname, out var clip))
                {
                    state.motion = clip;
                }
                else
                {
                    Debug.LogWarning($"[S1SandboxSetup] AnimationClip '{sname}' not found inside {TuanziFbxPath}");
                }

                if (sname == "Idle") idleState = state;
            }

            if (idleState != null)
            {
                rootStateMachine.defaultState = idleState;
            }

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static TuanziVisualFacade CreateOrUpdateTuanziPrefab(
            Material bodyMat,
            Material faceMat,
            Material sproutMat,
            AnimatorController animatorController)
        {
            var fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(TuanziFbxPath);
            if (fbxAsset == null)
            {
                Debug.LogError($"[S1SandboxSetup] Failed to load FBX asset at {TuanziFbxPath}");
                return null;
            }

            EnsureFolderForAsset(PrefabPath);

            var root = new GameObject("PF_Tuanzi_Base");
            var modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            modelInstance.name = "Model";
            modelInstance.transform.SetParent(root.transform, false);
            modelInstance.transform.localPosition = Vector3.zero;
            modelInstance.transform.localRotation = Quaternion.identity;
            modelInstance.transform.localScale = Vector3.one;

            // Assign Soft-Toon URP materials cleanly across Body, FaceDecal, and Sprout
            var renderers = modelInstance.GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
            {
                if (r.name.Contains("Face"))
                {
                    r.sharedMaterial = faceMat;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
                else if (r.name.Contains("Sprout"))
                {
                    r.sharedMaterial = sproutMat;
                    r.shadowCastingMode = ShadowCastingMode.On;
                    r.receiveShadows = true;
                }
                else if (r.name.Contains("Body"))
                {
                    r.sharedMaterial = bodyMat;
                    r.shadowCastingMode = ShadowCastingMode.On;
                    r.receiveShadows = true;
                }
            }

            // Wire Animator on model root
            var animator = modelInstance.GetComponent<Animator>();
            if (animator == null) animator = modelInstance.AddComponent<Animator>();
            animator.runtimeAnimatorController = animatorController;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            // Add crisp clickable collider for double-click follow
            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.52f, 0f);
            col.radius = 0.38f;
            col.height = 1.08f;

            // Add M2_TuanziVisual components
            var exprCtrl = root.AddComponent<TuanziExpressionController>();
            exprCtrl.AutoBindRenderers();
            exprCtrl.ApplyAll();

            var socketRig = root.AddComponent<TuanziSocketRig>();
            socketRig.AutoBindSockets();

            var facade = root.AddComponent<TuanziVisualFacade>();
            facade.AutoBindComponents();

            var savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            return savedPrefab.GetComponent<TuanziVisualFacade>();
        }

        private static TownCameraConfig CreateOrUpdateCameraConfig()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<TownCameraConfig>(CameraConfigPath);
            if (cfg == null)
            {
                EnsureFolderForAsset(CameraConfigPath);
                cfg = ScriptableObject.CreateInstance<TownCameraConfig>();
                AssetDatabase.CreateAsset(cfg, CameraConfigPath);
            }

            cfg.dioramaFov = 35f;
            cfg.followFov = 33f;
            cfg.minDistance = 4.5f;
            cfg.maxDistance = 26f;
            cfg.defaultDistance = 10.5f;
            cfg.zoomInPitch = 30f;
            cfg.zoomOutPitch = 48f;
            cfg.minManualPitch = 18f;
            cfg.maxManualPitch = 65f;
            cfg.defaultYaw = 0f;
            cfg.scrollZoomSensitivity = 4.5f;
            cfg.keyboardPanSpeed = 12f;
            cfg.boundsMin = new Vector2(-14f, -14f);
            cfg.boundsMax = new Vector2(14f, 14f);
            cfg.keyboardRotateSpeed = 95f;
            cfg.mouseOrbitSensitivity = 0.28f;
            cfg.mousePitchSensitivity = 0.22f;
            cfg.followDistance = 3.1f;
            cfg.followPitch = 16f;
            cfg.positionDamping = 10f;
            cfg.zoomDamping = 11f;
            cfg.rotationDamping = 12f;
            cfg.fovDamping = 9f;

            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static void CreateOrUpdateS1Scene()
        {
            EnsureFolderForAsset(S1ScenePath);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Reload persisted assets after NewScene() so references are guaranteed valid
            var prefabGo = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var prefab = prefabGo != null ? prefabGo.GetComponent<TuanziVisualFacade>() : null;
            var groundMat = AssetDatabase.LoadAssetAtPath<Material>(GroundMatPath);
            var camConfig = AssetDatabase.LoadAssetAtPath<TownCameraConfig>(CameraConfigPath);
            if (prefab == null || groundMat == null || camConfig == null)
            {
                Debug.LogError($"[S1SandboxSetup] Missing persisted asset(s): prefab={prefab != null}, groundMat={groundMat != null}, camConfig={camConfig != null}");
                return;
            }

            // Bright cheerful studio/meadow ambient lighting
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.84f, 0.93f, 1.00f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.95f, 0.96f, 0.94f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.76f, 0.86f, 0.72f, 1f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.82f, 0.92f, 0.98f, 1f);
            RenderSettings.fogStartDistance = 26f;
            RenderSettings.fogEndDistance = 68f;

            // Main Warm Sun Directional Light
            var sunGo = new GameObject("Directional Light (Studio Sun)");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.985f, 0.955f, 1f);
            sun.intensity = 1.0f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.62f;
            sunGo.transform.rotation = Quaternion.Euler(46f, -34f, 0f);

            // Meadow Ground Plane (28m x 28m central 1-star core + gentle outer skirt)
            var groundGo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            groundGo.name = "MeadowGround_28x28";
            groundGo.transform.position = Vector3.zero;
            groundGo.transform.localScale = new Vector3(3.4f, 1f, 3.4f); // 34m x 34m plane
            groundGo.GetComponent<Renderer>().sharedMaterial = groundMat;

            // Main Camera with M1_Camera TownCameraController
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
            urpCamData.antialiasing = AntialiasingMode.None; // 4x MSAA enabled on URP asset

            var camCtrl = camGo.AddComponent<TownCameraController>();
            var camSo = new SerializedObject(camCtrl);
            camSo.FindProperty("targetCamera").objectReferenceValue = cam;
            camSo.FindProperty("config").objectReferenceValue = camConfig;
            camSo.ApplyModifiedPropertiesWithoutUndo();
            camCtrl.EnsureInitialized();
            camCtrl.SnapImmediate();

            // Detect exact facing yaw so all 5 Tuanzis face toward camera (-Z) cleanly!
            float faceCameraYaw = DetermineFacingCameraYaw(prefab);

            // Sandbox Root & 5 Showcase Tuanzis
            var sandboxGo = new GameObject("S1_Sandbox");
            var sandboxCtrl = sandboxGo.AddComponent<S1SandboxController>();

            var showcaseRoot = new GameObject("Showcase_5Tuanzis").transform;
            showcaseRoot.SetParent(sandboxGo.transform, false);

            var stressRoot = new GameObject("StressTest_Tuanzis").transform;
            stressRoot.SetParent(sandboxGo.transform, false);

            var specs = new (string name, Vector3 pos, float yawOffset,
                TuanziExpressionController.TuanziExpression expr,
                TuanziExpressionController.CandyTintPreset tint,
                TuanziVisualFacade.TuanziAnimState anim)[]
            {
                ("团团_Milky",   new Vector3( 0.0f, 0f,  0.0f),   0f, TuanziExpressionController.TuanziExpression.Default,    TuanziExpressionController.CandyTintPreset.MilkyWhite,  TuanziVisualFacade.TuanziAnimState.Idle),
                ("糖糖_Sakura",  new Vector3(-1.8f, 0f,  0.4f),  14f, TuanziExpressionController.TuanziExpression.Happy,      TuanziExpressionController.CandyTintPreset.SakuraPink,  TuanziVisualFacade.TuanziAnimState.Run),
                ("笨笨_Cream",   new Vector3( 1.8f, 0f,  0.4f), -14f, TuanziExpressionController.TuanziExpression.Pout,       TuanziExpressionController.CandyTintPreset.ButterCream, TuanziVisualFacade.TuanziAnimState.Idle),
                ("芽芽_Mint",    new Vector3(-3.5f, 0f,  1.0f),  24f, TuanziExpressionController.TuanziExpression.Work,       TuanziExpressionController.CandyTintPreset.MintCandy,   TuanziVisualFacade.TuanziAnimState.Work),
                ("困困_Sky",     new Vector3( 3.5f, 0f,  1.0f), -24f, TuanziExpressionController.TuanziExpression.SlackSleep, TuanziExpressionController.CandyTintPreset.SkyBaby,     TuanziVisualFacade.TuanziAnimState.Slack_Sleep),
            };

            var showcaseList = new List<TuanziVisualFacade>(specs.Length);
            foreach (var s in specs)
            {
                var instGo = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject);
                instGo.transform.SetParent(showcaseRoot, false);
                instGo.transform.position = s.pos;
                instGo.transform.rotation = Quaternion.Euler(0f, faceCameraYaw + s.yawOffset, 0f);

                var facade = instGo.GetComponent<TuanziVisualFacade>();
                facade.ConfigureAppearance(s.name, s.expr, s.tint, s.anim, 0f);
                showcaseList.Add(facade);
            }

            // Wire S1SandboxController serialized references
            var sbSo = new SerializedObject(sandboxCtrl);
            sbSo.FindProperty("tuanziPrefab").objectReferenceValue = prefab;
            sbSo.FindProperty("cameraController").objectReferenceValue = camCtrl;
            sbSo.FindProperty("showcaseRoot").objectReferenceValue = showcaseRoot;
            sbSo.FindProperty("stressRoot").objectReferenceValue = stressRoot;
            var listProp = sbSo.FindProperty("showcaseTuanzis");
            listProp.arraySize = showcaseList.Count;
            for (int i = 0; i < showcaseList.Count; i++)
            {
                listProp.GetArrayElementAtIndex(i).objectReferenceValue = showcaseList[i];
            }
            sbSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, S1ScenePath);

            RegisterBuildScene(S1ScenePath);
        }

        internal static void RegisterBuildScene(string scenePath)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(scene => scene.path == scenePath)) return;

            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        /// <summary>
        /// Inspects FaceDecal bounds in local space so we guarantee Tuanzis face the camera (-Z)
        /// regardless of FBX importer axis sign conventions.
        /// </summary>
        public static float DetermineFacingCameraYaw(TuanziVisualFacade prefab)
        {
            if (prefab == null) return 180f;
            var temp = Object.Instantiate(prefab.gameObject, Vector3.zero, Quaternion.identity);
            float faceZ = 0f;
            var renderers = temp.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var r in renderers)
            {
                if (r.name.Contains("Face"))
                {
                    faceZ = r.bounds.center.z;
                    break;
                }
            }
            Object.DestroyImmediate(temp);
            // Camera sits at -Z looking toward +Z, so character face should be on the -Z side!
            float yaw = faceZ >= 0f ? 180f : 0f;
            Debug.Log($"[S1SandboxSetup] Detected FaceDecal bounds.center.z = {faceZ:F3} -> faceCameraYaw = {yaw:F0} deg");
            return yaw;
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

        private static void SetPropInt(SerializedObject so, string name, int value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.intValue = value;
        }

        private static void SetPropBool(SerializedObject so, string name, bool value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.boolValue = value;
        }

        private static void SetPropFloat(SerializedObject so, string name, float value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.floatValue = value;
        }
    }
}
