using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TuanTuanTown.Editor
{
    /// <summary>
    /// Phase 2 (Step 2B) art upgrade: URP SSAO (DepthNormals source) + warm healing post-processing
    /// profile + cozy three-point ambient / sun / fog tuning + floating diorama island base and
    /// perimeter low-poly nature dressing.
    ///
    /// Everything here is idempotent so it can be re-run from the menu or from Unity BatchMode
    /// without duplicating renderer features, volume overrides, meshes or perimeter props.
    /// </summary>
    public static class CozyDioramaLightingSetup
    {
        public const string PostProcessProfilePath = "Assets/_Project/Settings/CozyDiorama_PostProcessProfile.asset";
        public const string EnvironmentMeshFolder = "Assets/_Project/Art/Environment/Meshes";
        public const string SoilRimMatPath = "Assets/_Project/Art/Environment/M_Diorama_SoilRim.mat";
        public const string StoneCliffMatPath = "Assets/_Project/Art/Environment/M_Diorama_StoneCliff.mat";

        public const string EnvironmentRootName = "CozyDiorama_Environment";
        public const string PerimeterNatureName = "PerimeterNature";
        public const string GlobalVolumeName = "CozyDiorama_GlobalVolume";

        private const string DefaultPostProcessDataPath = "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";
        private const string DefaultPostProcessDataGuid = "41439944d30ece34e96484bdb6645b55";
        private const string SsaoTypeName = "UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion";

        private static readonly string[] TallTreePaths =
        {
            "Assets/_Project/Prefabs/Environment/Greenery/E_Tree_RoundOak.prefab",
            "Assets/_Project/Prefabs/Environment/Greenery/E_Tree_PineTall.prefab",
            "Assets/_Project/Prefabs/Environment/Greenery/E_Tree_SakuraBloom.prefab",
        };

        private static readonly string[] LowNaturePaths =
        {
            "Assets/_Project/Prefabs/Environment/Greenery/E_Bush_BerryShrub.prefab",
            "Assets/_Project/Prefabs/Environment/Greenery/E_Bush_FernClover.prefab",
            "Assets/_Project/Prefabs/Environment/Greenery/E_Flower_RoseBush.prefab",
            "Assets/_Project/Prefabs/Environment/Terrain/E_Terrain_BoulderCluster.prefab",
            "Assets/_Project/Prefabs/Environment/Terrain/E_Terrain_MossyRock.prefab",
        };

        private static readonly Dictionary<string, GameObject> PrefabCache = new Dictionary<string, GameObject>();

        // ---------------------------------------------------------------------------------------
        // 1. MenuItem + BatchMode entry points
        // ---------------------------------------------------------------------------------------

        [MenuItem("TuanTuanTown/Art/Apply URP SSAO & Cozy Diorama Profile", false, 30)]
        public static void ApplyUrpRendererAndPostProcess()
        {
            EnsureFolderForAsset(S1SandboxSetup.RendererAssetPath);

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(S1SandboxSetup.RendererAssetPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, S1SandboxSetup.RendererAssetPath);
            }

            var postProcessData = LoadDefaultPostProcessData();
            if (postProcessData != null && rendererData.postProcessData != postProcessData)
            {
                rendererData.postProcessData = postProcessData;
            }

            ResourceReloader.ReloadAllNullIn(rendererData, UniversalRenderPipelineAsset.packagePath);
            EnsureScreenSpaceAmbientOcclusionFeature(rendererData);
            EditorUtility.SetDirty(rendererData);

            EnsureUrpAssetSettings();

            var profile = EnsurePostProcessProfile();
            AssetDatabase.SaveAssets();

            Debug.Log($"[CozyDiorama] URP renderer + SSAO + post-process profile ready " +
                      $"(renderer={S1SandboxSetup.RendererAssetPath}, postProcessData={(postProcessData != null ? postProcessData.name : "<null>")}, " +
                      $"profile={(profile != null ? profile.name : "<null>")}).");
        }

        public static void ApplyUrpRendererFromBatchMode()
        {
            ApplyUrpRendererAndPostProcess();
        }

        // ---------------------------------------------------------------------------------------
        // 2. URP renderer / SSAO / URP asset configuration
        // ---------------------------------------------------------------------------------------

        private static PostProcessData LoadDefaultPostProcessData()
        {
            var data = AssetDatabase.LoadAssetAtPath<PostProcessData>(DefaultPostProcessDataPath);
            if (data != null) return data;

            string guidPath = AssetDatabase.GUIDToAssetPath(DefaultPostProcessDataGuid);
            if (!string.IsNullOrEmpty(guidPath))
            {
                data = AssetDatabase.LoadAssetAtPath<PostProcessData>(guidPath);
            }

            if (data == null)
            {
                Debug.LogWarning($"[CozyDiorama] Could not locate URP PostProcessData ({DefaultPostProcessDataPath}); " +
                                 "post-processing overrides may be unavailable.");
            }

            return data;
        }

        private static void EnsureScreenSpaceAmbientOcclusionFeature(UniversalRendererData rendererData)
        {
            Type ssaoType = typeof(UniversalRendererData).Assembly.GetType(SsaoTypeName);
            if (ssaoType == null)
            {
                Debug.LogWarning($"[CozyDiorama] Internal type '{SsaoTypeName}' not found; SSAO feature skipped.");
                return;
            }

            ScriptableObject ssao = null;
            var features = rendererData.rendererFeatures;
            if (features != null)
            {
                foreach (var feature in features)
                {
                    if (feature != null && feature.GetType() == ssaoType)
                    {
                        ssao = feature;
                        break;
                    }
                }
            }

            bool created = false;
            if (ssao == null)
            {
                ssao = ScriptableObject.CreateInstance(ssaoType);
                ssao.name = "ScreenSpaceAmbientOcclusion";
                AssetDatabase.AddObjectToAsset(ssao, rendererData);
                created = true;
            }

            ConfigureSsaoSettings(ssao);

            if (created)
            {
                if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ssao, out _, out long localId))
                {
                    localId = 0;
                }

                var so = new SerializedObject(rendererData);
                var featuresProp = so.FindProperty("m_RendererFeatures");
                var mapProp = so.FindProperty("m_RendererFeatureMap");
                if (featuresProp != null)
                {
                    int index = featuresProp.arraySize;
                    featuresProp.InsertArrayElementAtIndex(index);
                    featuresProp.GetArrayElementAtIndex(index).objectReferenceValue = ssao;

                    if (mapProp != null)
                    {
                        while (mapProp.arraySize < index) mapProp.InsertArrayElementAtIndex(mapProp.arraySize);
                        mapProp.InsertArrayElementAtIndex(index);
                        mapProp.GetArrayElementAtIndex(index).longValue = localId;
                    }

                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            ResourceReloader.ReloadAllNullIn(ssao, UniversalRenderPipelineAsset.packagePath);
            (ssao as ScriptableRendererFeature)?.Create();
            EditorUtility.SetDirty(ssao);
        }

        private static void ConfigureSsaoSettings(ScriptableObject ssao)
        {
            var so = new SerializedObject(ssao);
            var settings = so.FindProperty("m_Settings");
            if (settings == null)
            {
                Debug.LogWarning("[CozyDiorama] SSAO 'm_Settings' property not found; keeping package defaults.");
                return;
            }

            SetRelativeInt(settings, "AOMethod", 0);                    // BlueNoise
            SetRelativeBool(settings, "Downsample", false);
            SetRelativeBool(settings, "AfterOpaque", false);
            SetRelativeInt(settings, "Source", 1);                      // DepthNormals
            SetRelativeInt(settings, "NormalSamples", 1);               // Medium
            SetRelativeFloat(settings, "Intensity", 0.68f);
            SetRelativeFloat(settings, "DirectLightingStrength", 0.52f);
            SetRelativeFloat(settings, "Radius", 0.54f);
            SetRelativeInt(settings, "Samples", 1);                     // Medium
            SetRelativeInt(settings, "BlurQuality", 0);                 // High
            SetRelativeFloat(settings, "Falloff", 360f);
            SetRelativeInt(settings, "SampleCount", -1);

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureUrpAssetSettings()
        {
            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(S1SandboxSetup.UrpAssetPath);
            if (urpAsset == null)
            {
                Debug.LogWarning($"[CozyDiorama] URP asset not found at {S1SandboxSetup.UrpAssetPath}; skipping pipeline tweaks.");
                return;
            }

            if (urpAsset.shadowDistance < 140f) urpAsset.shadowDistance = 140f;
            urpAsset.msaaSampleCount = 4;

            var so = new SerializedObject(urpAsset);
            SetPropBool(so, "m_MainLightShadowsSupported", true);
            SetPropBool(so, "m_SoftShadowsSupported", true);
            SetPropInt(so, "m_MainLightShadowmapResolution", 2048);
            SetPropInt(so, "m_ShadowCascadeCount", 4);
            var cascade4 = so.FindProperty("m_Cascade4Split");
            if (cascade4 != null) cascade4.vector3Value = new Vector3(0.08f, 0.22f, 0.48f);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(urpAsset);
        }

        // ---------------------------------------------------------------------------------------
        // 3. Warm healing post-processing profile
        // ---------------------------------------------------------------------------------------

        private static VolumeProfile EnsurePostProcessProfile()
        {
            EnsureFolderForAsset(PostProcessProfilePath);

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProcessProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, PostProcessProfilePath);
            }

            var tonemapping = GetOrAddVolumeComponent<Tonemapping>(profile);
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = TonemappingMode.ACES;

            var colorAdjustments = GetOrAddVolumeComponent<ColorAdjustments>(profile);
            colorAdjustments.postExposure.overrideState = true;
            colorAdjustments.postExposure.value = 0.36f;
            colorAdjustments.contrast.overrideState = true;
            colorAdjustments.contrast.value = 4f;
            colorAdjustments.saturation.overrideState = true;
            colorAdjustments.saturation.value = 18f;

            // High threshold: only SoftToonGlow emissive lamp windows bloom, white blind-box walls stay crisp.
            var bloom = GetOrAddVolumeComponent<Bloom>(profile);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.12f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.18f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.65f;

            var vignette = GetOrAddVolumeComponent<Vignette>(profile);
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.045f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.45f;
            vignette.color.overrideState = true;
            vignette.color.value = new Color(0.18f, 0.22f, 0.28f, 1f);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static T GetOrAddVolumeComponent<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T component) && component != null)
            {
                if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(component)))
                {
                    AssetDatabase.AddObjectToAsset(component, profile);
                }

                EditorUtility.SetDirty(component);
                return component;
            }

            component = profile.Add<T>(true);
            component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(component, profile);
            EditorUtility.SetDirty(component);
            return component;
        }

        // ---------------------------------------------------------------------------------------
        // 4. Reusable scene beautification
        // ---------------------------------------------------------------------------------------

        public static void ApplyToScene(
            Light sun,
            UnityEngine.Camera mainCamera,
            float planeWidthMeters,
            float planeDepthMeters,
            float playableHalfWidthMeters,
            float playableHalfDepthMeters,
            float fogStart = 42f,
            float fogEnd = 112f,
            bool placePerimeterNature = true,
            bool useValleyVista = false,
            TuanTuanTown.GridBuilding.GridBuildingCatalogSO vistaCatalog = null,
            bool isMainMenuVista = false)
        {
            ApplyUrpRendererAndPostProcess();
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProcessProfilePath);

            // --- Warm sun + three-point ambient + sky/fog ---
            if (sun != null)
            {
                sun.type = LightType.Directional;
                sun.color = useValleyVista ? new Color(1.0f, 0.96f, 0.89f, 1f) : new Color(1.0f, 0.949f, 0.847f, 1f);
                sun.intensity = useValleyVista ? 1.50f : 1.28f;
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = useValleyVista ? 0.74f : 0.72f;
                sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            }
            else
            {
                Debug.LogWarning("[CozyDiorama] ApplyToScene received a null sun light; sun tuning skipped.");
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            if (useValleyVista)
            {
                RenderSettings.ambientSkyColor = new Color(0.557f, 0.792f, 1.000f, 1f);     // #8ECAFF clear sky blue
                RenderSettings.ambientEquatorColor = new Color(1.000f, 0.965f, 0.902f, 1f); // #FFF6E6 sunlit cream
                RenderSettings.ambientGroundColor = new Color(0.345f, 0.478f, 0.275f, 1f);  // #587A46 meadow green
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = new Color(0.659f, 0.871f, 1.000f, 1f);            // #A8DEFF clear aerial blue
                RenderSettings.fogStartDistance = fogStart;
                RenderSettings.fogEndDistance = fogEnd;
                RenderSettings.skybox = TownVistaLandscapeBuilder.EnsureSkyDomeMaterial();
                TuanTuanTown.WorldLoop.DayNightCycleController.ResetShaderGlobals();
            }
            else
            {
                RenderSettings.ambientSkyColor = new Color(0.863f, 0.933f, 1.000f, 1f);      // #DCEEFF
                RenderSettings.ambientEquatorColor = new Color(0.961f, 0.937f, 0.878f, 1f);  // #F5EFE0
                RenderSettings.ambientGroundColor = new Color(0.435f, 0.561f, 0.388f, 1f);   // #6F8F63
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = new Color(0.831f, 0.925f, 0.980f, 1f);             // #D4ECFA
                RenderSettings.fogStartDistance = fogStart;
                RenderSettings.fogEndDistance = fogEnd;
            }

            // --- Camera post-processing & skybox ---
            if (mainCamera != null)
            {
                if (useValleyVista)
                {
                    mainCamera.clearFlags = CameraClearFlags.Skybox;
                    mainCamera.farClipPlane = Mathf.Max(mainCamera.farClipPlane, 950f);
                }
                var camData = mainCamera.GetUniversalAdditionalCameraData();
                if (camData != null)
                {
                    camData.renderPostProcessing = true;
                    camData.renderShadows = true;
                    camData.antialiasing = AntialiasingMode.None; // MSAA is handled on the URP asset
                }
            }

            // --- Scene global volume ---
            EnsureGlobalVolume(profile);

            // --- Environment (either expansive countryside valley vista or legacy floating diorama island) ---
            if (useValleyVista)
            {
                BuildValleyVistaEnvironment(
                    planeWidthMeters * 0.5f,
                    planeDepthMeters * 0.5f,
                    playableHalfWidthMeters,
                    playableHalfDepthMeters,
                    vistaCatalog,
                    isMainMenuVista);
            }
            else
            {
                BuildEnvironment(
                    planeWidthMeters * 0.5f,
                    planeDepthMeters * 0.5f,
                    playableHalfWidthMeters,
                    playableHalfDepthMeters,
                    placePerimeterNature);
            }

            AssetDatabase.SaveAssets();
        }

        private static void BuildValleyVistaEnvironment(
            float planeHalfWidth,
            float planeHalfDepth,
            float playableHalfWidth,
            float playableHalfDepth,
            TuanTuanTown.GridBuilding.GridBuildingCatalogSO catalog,
            bool isMainMenu)
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.IsValid())
            {
                foreach (var rootGo in scene.GetRootGameObjects())
                {
                    if (rootGo != null && rootGo.name == EnvironmentRootName)
                    {
                        Object.DestroyImmediate(rootGo);
                    }
                }
            }

            var envRoot = new GameObject(EnvironmentRootName).transform;
            if (isMainMenu)
            {
                TownVistaLandscapeBuilder.BuildMainMenuVista(envRoot, planeHalfWidth, planeHalfDepth, catalog);
            }
            else
            {
                TownVistaLandscapeBuilder.BuildTownValleyVista(envRoot, planeHalfWidth, planeHalfDepth, playableHalfWidth, playableHalfDepth, catalog);
            }
        }

        private static void EnsureGlobalVolume(VolumeProfile profile)
        {
            if (profile == null)
            {
                Debug.LogWarning("[CozyDiorama] Post-process profile missing; Global Volume skipped.");
                return;
            }

            var volumeGo = GameObject.Find(GlobalVolumeName);
            if (volumeGo == null) volumeGo = new GameObject(GlobalVolumeName);

            var volume = volumeGo.GetComponent<Volume>();
            if (volume == null) volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 0f;
            volume.weight = 1f;
            volume.sharedProfile = profile;
            EditorUtility.SetDirty(volume);
        }

        // ---------------------------------------------------------------------------------------
        // 5. Diorama floating island base + perimeter nature
        // ---------------------------------------------------------------------------------------

        private static void BuildEnvironment(
            float planeHalfWidth,
            float planeHalfDepth,
            float playableHalfWidth,
            float playableHalfDepth,
            bool placePerimeterNature)
        {
            // Idempotent rebuild: wipe any previous environment root first.
            var scene = SceneManager.GetActiveScene();
            if (scene.IsValid())
            {
                foreach (var rootGo in scene.GetRootGameObjects())
                {
                    if (rootGo != null && rootGo.name == EnvironmentRootName)
                    {
                        Object.DestroyImmediate(rootGo);
                    }
                }
            }

            var envRoot = new GameObject(EnvironmentRootName).transform;

            string sizeTag = $"{FormatSize(planeHalfWidth * 2f)}x{FormatSize(planeHalfDepth * 2f)}";
            var soilMesh = PersistMesh($"{EnvironmentMeshFolder}/Diorama_SoilRim_{sizeTag}.asset",
                BuildSoilRimMesh(planeHalfWidth, planeHalfDepth));
            var cliffMesh = PersistMesh($"{EnvironmentMeshFolder}/Diorama_StoneCliff_{sizeTag}.asset",
                BuildStoneCliffMesh(planeHalfWidth, planeHalfDepth));

            var soilMat = LoadOrCreateDioramaMaterial(SoilRimMatPath, "#9E7652", "#6F5139");
            var cliffMat = LoadOrCreateDioramaMaterial(StoneCliffMatPath, "#C9B99F", "#8E8170");

            CreateDioramaPiece("Diorama_SoilRim", soilMesh, soilMat, envRoot);
            CreateDioramaPiece("Diorama_StoneCliff", cliffMesh, cliffMat, envRoot);

            float bandWidth = Mathf.Min(planeHalfWidth - playableHalfWidth, planeHalfDepth - playableHalfDepth);
            if (!placePerimeterNature)
            {
                Debug.Log($"[CozyDiorama] Perimeter nature disabled by caller (band width {bandWidth:F2}m).");
                return;
            }

            if (bandWidth < 2.0f)
            {
                Debug.Log($"[CozyDiorama] Perimeter band {bandWidth:F2}m < 2.0m; skipping perimeter nature.");
                return;
            }

            PlacePerimeterNature(envRoot, planeHalfWidth, planeHalfDepth, playableHalfWidth, playableHalfDepth);
        }

        private static void CreateDioramaPiece(string name, Mesh mesh, Material material, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;

            // SAFETY: no collider at all + excluded from NavMesh, so picking / raycasts / baking stay untouched.
            var modifier = go.AddComponent<NavMeshModifier>();
            modifier.ignoreFromBuild = true;
        }

        private static Material LoadOrCreateDioramaMaterial(string path, string baseHex, string shadowHex)
        {
            EnsureFolderForAsset(path);

            var shader = Shader.Find("TuanTuanTown/SoftToonLit");
            if (shader == null)
            {
                Debug.LogWarning("[CozyDiorama] Shader 'TuanTuanTown/SoftToonLit' not found; falling back to URP/Lit.");
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }

            if (shader == null)
            {
                Debug.LogError($"[CozyDiorama] No usable shader for diorama material {path}; material skipped.");
                return null;
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader && shader != null)
            {
                mat.shader = shader;
            }

            mat.SetColor("_BaseColor", Hex(baseHex));
            mat.SetColor("_ShadowColor", Hex(shadowHex));
            mat.SetFloat("_SpecIntensity", 0.02f);
            mat.enableInstancing = false;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Color Hex(string html)
        {
            if (ColorUtility.TryParseHtmlString(html, out var color)) return color;
            return Color.white;
        }

        private static Mesh PersistMesh(string assetPath, Mesh generated)
        {
            EnsureFolderForAsset(assetPath);

            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(generated, assetPath);
                return generated;
            }

            existing.Clear();
            existing.vertices = generated.vertices;
            existing.normals = generated.normals;
            existing.uv = generated.uv;
            existing.triangles = generated.triangles;
            existing.RecalculateBounds();
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(generated);
            return existing;
        }

        // --- Soil rim: beveled trapezoid ring hugging the ground plane edges (no top cap over the grass) ---

        private static Mesh BuildSoilRimMesh(float halfW, float halfD)
        {
            // (offset from the plane edge, height). Traversed clockwise in (offset, y) space so that
            // (-d.y, d.x) is always the outward normal of each segment.
            var profile = new[]
            {
                new Vector2(-0.04f, -0.02f),   // inner tuck strictly below y=0 grass plane
                new Vector2( 0.00f,  0.005f),  // flush outer grass border
                new Vector2( 0.45f,  0.005f),  // visible warm soil collar around island
                new Vector2( 0.56f, -0.08f),   // beveled chamfer
                new Vector2( 0.60f, -0.48f),   // soft outer bulge
                new Vector2( 0.34f, -1.18f),   // tapered bottom nesting StoneCliff
                new Vector2(-0.12f, -1.18f),   // inner bottom lip
            };

            var sideOutward = new[]
            {
                new Vector3(0f, 0f, 1f),
                new Vector3(-1f, 0f, 0f),
                new Vector3(0f, 0f, -1f),
                new Vector3(1f, 0f, 0f),
            };

            int n = profile.Length;
            var verts = new List<Vector3>(n * 4);
            var uvs = new List<Vector2>(n * 4);
            for (int i = 0; i < n; i++)
            {
                float o = profile[i].x;
                float y = profile[i].y;
                AddRingVertex(verts, uvs, new Vector3(halfW + o, y, halfD + o));
                AddRingVertex(verts, uvs, new Vector3(-halfW - o, y, halfD + o));
                AddRingVertex(verts, uvs, new Vector3(-halfW - o, y, -halfD - o));
                AddRingVertex(verts, uvs, new Vector3(halfW + o, y, -halfD - o));
            }

            var tris = new List<int>(n * 4 * 6);
            for (int i = 0; i < n; i++)
            {
                int i2 = (i + 1) % n;
                Vector2 d = profile[i2] - profile[i];
                Vector2 n2 = new Vector2(-d.y, d.x);
                for (int j = 0; j < 4; j++)
                {
                    int j2 = (j + 1) % 4;
                    int a = i * 4 + j;
                    int b = i * 4 + j2;
                    int c = i2 * 4 + j2;
                    int e = i2 * 4 + j;
                    Vector3 intended = sideOutward[j] * n2.x + Vector3.up * n2.y;
                    AddOrientedQuad(tris, verts, a, b, c, e, intended);
                }
            }

            var mesh = new Mesh { name = "Diorama_SoilRim" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddRingVertex(List<Vector3> verts, List<Vector2> uvs, Vector3 p)
        {
            verts.Add(p);
            uvs.Add(new Vector2(p.x * 0.1f, p.z * 0.1f));
        }

        // --- Stone cliff: faceted low-poly floating island underside ---

        private static Vector3 CliffPerimeterPoint(int side, float t, float halfW, float halfD, float inset)
        {
            float w = halfW + inset;
            float d = halfD + inset;
            switch (side)
            {
                case 0: return new Vector3(Mathf.Lerp(w, -w, t), 0f, d);
                case 1: return new Vector3(-w, 0f, Mathf.Lerp(d, -d, t));
                case 2: return new Vector3(Mathf.Lerp(-w, w, t), 0f, -d);
                default: return new Vector3(w, 0f, Mathf.Lerp(-d, d, t));
            }
        }

        private static Mesh BuildStoneCliffMesh(float halfW, float halfD)
        {
            const float topY = -1.10f;
            const float bottomY = -5.60f;
            const int rings = 5;

            int segX = Mathf.Clamp(Mathf.RoundToInt(halfW * 2f / 9f), 2, 14);
            int segZ = Mathf.Clamp(Mathf.RoundToInt(halfD * 2f / 9f), 2, 12);

            var sideOutward = new[]
            {
                new Vector3(0f, 0f, 1f),
                new Vector3(-1f, 0f, 0f),
                new Vector3(0f, 0f, -1f),
                new Vector3(1f, 0f, 0f),
            };

            var perimeter = new List<(int side, float t)>(2 * (segX + segZ));
            for (int i = 0; i < segX; i++) perimeter.Add((0, i / (float)segX));
            for (int i = 0; i < segZ; i++) perimeter.Add((1, i / (float)segZ));
            for (int i = 0; i < segX; i++) perimeter.Add((2, i / (float)segX));
            for (int i = 0; i < segZ; i++) perimeter.Add((3, i / (float)segZ));
            int count = perimeter.Count;

            var rng = new System.Random(20260702);
            var ringPoints = new List<Vector3[]>(rings);
            for (int k = 0; k < rings; k++)
            {
                float t = k / (float)(rings - 1);
                float y = Mathf.Lerp(topY, bottomY, t);
                float inset = Mathf.Lerp(0.15f, -2.8f, Mathf.Pow(t, 0.9f));
                float belly = Mathf.Sin(t * Mathf.PI) * 0.55f;

                var pts = new Vector3[count];
                for (int i = 0; i < count; i++)
                {
                    var (side, param) = perimeter[i];
                    Vector3 p = CliffPerimeterPoint(side, param, halfW, halfD, inset);

                    Vector3 outward = sideOutward[side];
                    if (param <= 0f) outward = (sideOutward[side] + sideOutward[(side + 3) % 4]).normalized;

                    float jitter = 0f;
                    float yJitter = 0f;
                    if (k > 0 && k < rings - 1)
                    {
                        jitter = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.55f;
                        yJitter = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.30f;
                    }
                    else if (k == rings - 1)
                    {
                        jitter = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.35f;
                    }

                    pts[i] = p + outward * (belly + jitter) + Vector3.up * (y + yJitter);
                }

                ringPoints.Add(pts);
            }

            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int k = 0; k < rings - 1; k++)
            {
                for (int i = 0; i < count; i++)
                {
                    int i2 = (i + 1) % count;
                    Vector3 a = ringPoints[k][i];
                    Vector3 b = ringPoints[k][i2];
                    Vector3 c = ringPoints[k + 1][i2];
                    Vector3 d = ringPoints[k + 1][i];

                    Vector3 center = (a + b + c + d) * 0.25f;
                    Vector3 reference = new Vector3(center.x, 0f, center.z);
                    if (reference.sqrMagnitude < 1e-4f) reference = Vector3.forward;
                    reference.Normalize();

                    AddFlatQuad(verts, normals, uvs, tris, a, b, c, d, reference);
                }
            }

            // Closed top (hidden under the soil rim) and closed bottom.
            var topCenter = new Vector3(0f, topY, 0f);
            var bottomCenter = new Vector3(0f, bottomY, 0f);
            for (int i = 0; i < count; i++)
            {
                int i2 = (i + 1) % count;
                AddFlatTriangle(verts, normals, uvs, tris, topCenter, ringPoints[0][i], ringPoints[0][i2], Vector3.up);
                AddFlatTriangle(verts, normals, uvs, tris, bottomCenter, ringPoints[rings - 1][i], ringPoints[rings - 1][i2], Vector3.down);
            }

            var mesh = new Mesh { name = "Diorama_StoneCliff" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // --- Geometry helpers (Unity front-face normal = cross(b - a, c - a)) ---

        private static void AddOrientedQuad(List<int> tris, List<Vector3> verts, int a, int b, int c, int d, Vector3 intended)
        {
            Vector3 pa = verts[a];
            Vector3 pb = verts[b];
            Vector3 pc = verts[c];
            Vector3 n = Vector3.Cross(pb - pa, pc - pa);
            if (Vector3.Dot(n, intended) >= 0f)
            {
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(a); tris.Add(c); tris.Add(d);
            }
            else
            {
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(a); tris.Add(d); tris.Add(c);
            }
        }

        private static void AddFlatQuad(List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> tris,
            Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 reference)
        {
            AddFlatTriangle(verts, normals, uvs, tris, a, b, c, reference);
            AddFlatTriangle(verts, normals, uvs, tris, a, c, d, reference);
        }

        private static void AddFlatTriangle(List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> tris,
            Vector3 a, Vector3 b, Vector3 c, Vector3 reference)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-10f) return;
            n.Normalize();
            if (Vector3.Dot(n, reference) < 0f)
            {
                (b, c) = (c, b);
                n = -n;
            }

            int baseIndex = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            normals.Add(n); normals.Add(n); normals.Add(n);
            uvs.Add(new Vector2(a.x * 0.1f, a.z * 0.1f));
            uvs.Add(new Vector2(b.x * 0.1f, b.z * 0.1f));
            uvs.Add(new Vector2(c.x * 0.1f, c.z * 0.1f));
            tris.Add(baseIndex); tris.Add(baseIndex + 1); tris.Add(baseIndex + 2);
        }

        // --- Perimeter nature placement ---

        private static void PlacePerimeterNature(
            Transform envRoot,
            float planeHalfWidth,
            float planeHalfDepth,
            float playableHalfWidth,
            float playableHalfDepth)
        {
            float outerX = planeHalfWidth - 0.65f;
            float outerZ = planeHalfDepth - 0.65f;
            float innerX = playableHalfWidth + 1.15f;
            float innerZ = playableHalfDepth + 1.15f;

            if (outerX - innerX < 0.4f && outerZ - innerZ < 0.4f)
            {
                Debug.LogWarning("[CozyDiorama] Perimeter band too thin for nature dressing.");
                return;
            }

            var natureRoot = new GameObject(PerimeterNatureName).transform;
            natureRoot.SetParent(envRoot, false);

            var rng = new System.Random(202607);
            float ringPerimeter = 4f * (outerX + outerZ);
            int targetClusters = Mathf.Clamp(Mathf.RoundToInt(ringPerimeter / 14f), 18, 30);

            var placed = new List<Vector3>(); // x, z, radius
            int clusters = 0;
            int attempts = 0;
            while (clusters < targetClusters && attempts < 8000)
            {
                attempts++;
                float x = Mathf.Lerp(-outerX, outerX, (float)rng.NextDouble());
                float z = Mathf.Lerp(-outerZ, outerZ, (float)rng.NextDouble());
                if (!IsInPerimeterBand(x, z, innerX, innerZ, outerX, outerZ)) continue;

                // South front edge rule: only low shrubs / rocks, never tall trees (camera looks north).
                bool southFront = z < -playableHalfDepth;
                bool allowTall = !southFront;

                float clusterRadius = allowTall ? 1.55f : 1.05f;
                if (IsTooClose(placed, x, z, clusterRadius + 0.35f)) continue;

                if (!TryPlaceNatureItem(natureRoot, rng, placed, x, z, allowTall && rng.NextDouble() < 0.55))
                    continue;

                clusters++;

                int companions = rng.Next(0, 3);
                for (int i = 0; i < companions; i++)
                {
                    float angle = (float)(rng.NextDouble() * Math.PI * 2.0);
                    float dist = 1.35f + (float)rng.NextDouble() * 1.25f;
                    float cx = x + Mathf.Cos(angle) * dist;
                    float cz = z + Mathf.Sin(angle) * dist;
                    if (!IsInPerimeterBand(cx, cz, innerX, innerZ, outerX, outerZ)) continue;
                    // Companions are always low; the south-front tall-tree ban therefore holds automatically.
                    TryPlaceNatureItem(natureRoot, rng, placed, cx, cz, false);
                }
            }

            Debug.Log($"[CozyDiorama] Perimeter nature: {clusters} clusters, {placed.Count} props placed.");
        }

        private static bool IsInPerimeterBand(float x, float z, float innerX, float innerZ, float outerX, float outerZ)
        {
            if (Mathf.Abs(x) > outerX || Mathf.Abs(z) > outerZ) return false;
            return Mathf.Abs(x) >= innerX || Mathf.Abs(z) >= innerZ;
        }

        private static bool IsTooClose(List<Vector3> placed, float x, float z, float radius)
        {
            for (int i = 0; i < placed.Count; i++)
            {
                Vector3 p = placed[i];
                float dx = p.x - x;
                float dz = p.y - z;
                float minDist = p.z + radius;
                if (dx * dx + dz * dz < minDist * minDist) return true;
            }

            return false;
        }

        private static bool TryPlaceNatureItem(
            Transform parent,
            System.Random rng,
            List<Vector3> placed,
            float x,
            float z,
            bool tall)
        {
            string[] pool = tall ? TallTreePaths : LowNaturePaths;
            string path = pool[rng.Next(pool.Length)];
            var prefab = LoadNaturePrefab(path);
            if (prefab == null) return false;

            float radius = tall ? 1.45f : 0.85f;
            if (IsTooClose(placed, x, z, radius)) return false;

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            if (instance == null) return false;

            instance.name = $"{Path.GetFileNameWithoutExtension(path)}_{placed.Count:D2}";
            instance.transform.localPosition = new Vector3(x, 0f, z);
            instance.transform.localRotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
            float scale = tall
                ? 0.90f + (float)rng.NextDouble() * 0.22f
                : 0.88f + (float)rng.NextDouble() * 0.24f;
            instance.transform.localScale = Vector3.one * scale;

            SanitizeNatureInstance(instance);
            placed.Add(new Vector3(x, z, radius));
            return true;
        }

        private static GameObject LoadNaturePrefab(string path)
        {
            if (PrefabCache.TryGetValue(path, out var cached)) return cached;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                // Some greenery prefabs (e.g. E_Flower_RoseBush) live under Flowers/ instead of Greenery/.
                string alternate = path.Replace("/Greenery/", "/Flowers/");
                if (!string.Equals(alternate, path, StringComparison.Ordinal))
                {
                    prefab = AssetDatabase.LoadAssetAtPath<GameObject>(alternate);
                }
            }

            if (prefab == null)
            {
                Debug.LogWarning($"[CozyDiorama] Perimeter prefab not found: {path}");
            }

            PrefabCache[path] = prefab;
            return prefab;
        }

        private static void SanitizeNatureInstance(GameObject instance)
        {
            foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
            {
                if (collider != null) Object.DestroyImmediate(collider);
            }

            var modifier = instance.GetComponent<NavMeshModifier>();
            if (modifier == null) modifier = instance.AddComponent<NavMeshModifier>();
            modifier.ignoreFromBuild = true;
        }

        // ---------------------------------------------------------------------------------------
        // Small utilities
        // ---------------------------------------------------------------------------------------

        private static string FormatSize(float meters)
        {
            float rounded = Mathf.Round(meters);
            if (Mathf.Approximately(meters, rounded))
            {
                return ((int)rounded).ToString(CultureInfo.InvariantCulture);
            }

            return meters.ToString("0.##", CultureInfo.InvariantCulture);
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

        private static void SetRelativeInt(SerializedProperty parent, string name, int value)
        {
            var p = parent.FindPropertyRelative(name);
            if (p != null) p.intValue = value;
        }

        private static void SetRelativeBool(SerializedProperty parent, string name, bool value)
        {
            var p = parent.FindPropertyRelative(name);
            if (p != null) p.boolValue = value;
        }

        private static void SetRelativeFloat(SerializedProperty parent, string name, float value)
        {
            var p = parent.FindPropertyRelative(name);
            if (p != null) p.floatValue = value;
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
    }
}
