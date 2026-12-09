using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using TuanTuanTown.GridBuilding;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace TuanTuanTown.Editor
{
    /// <summary>
    /// Phase 3 (Step 3A) art upgrade: automated UI art baking.
    ///
    /// Step A - rasterizes the whole 64x64 flat cozy icon family (2x supersampled SDF vector drawing,
    ///          transparent background) into <c>Assets/_Project/Art/UI/Icons</c>, configures them as
    ///          Sprites and binds every slot of <c>CozyUiIconSet.asset</c>.
    /// Step B - renders isometric 3D thumbnails (17 buildings Lv1 Variant A, 10 road Straight tiles and
    ///          every decoration / lamp / tree / animal) into <c>Assets/_Project/Art/UI/Thumbnails</c>
    ///          and writes them back into the <c>thumbnail</c> field of each definition SO.
    ///
    /// Safe to run from the menu or from Unity BatchMode (<see cref="BakeAllFromBatchMode"/>):
    /// the current scene setup is preserved and restored, and the thumbnail stage lives in a clean,
    /// isolated empty scene (no fog / volume / post-processing interference).
    /// </summary>
    public static class TuanTuanThumbnailBaker
    {
        public const string IconFolder = "Assets/_Project/Art/UI/Icons";
        public const string ThumbnailFolder = "Assets/_Project/Art/UI/Thumbnails";
        public const string IconSetAssetPath = "Assets/_Project/ScriptableObjects/CozyUiIconSet.asset";

        public const string CatalogS7Path = "Assets/_Project/ScriptableObjects/Pack2/GridBuildingCatalog_S7.asset";
        public const string CatalogPack1Path = "Assets/_Project/ScriptableObjects/Pack1/GridBuildingCatalog_Pack1.asset";
        public const string CatalogPack2Path = "Assets/_Project/ScriptableObjects/Pack2/GridBuildingCatalog_Pack2.asset";

        private const string IconSetTypeName = "TuanTuanTown.UIAudioPolish.CozyUiIconSetSO";

        private const int IconSize = 64;
        private const int IconSupersample = 2;
        private const int ThumbSize = 128;

        /// <summary>Isometric camera direction: shows the -Z front door plus the +X side wall and the roof.</summary>
        private static readonly Vector3 CameraDirection = new Vector3(0.62f, 0.58f, -1.00f).normalized;

        // ---------------------------------------------------------------------------------------
        // 1. Entry points
        // ---------------------------------------------------------------------------------------

        [MenuItem("TuanTuanTown/Art/Bake UI Thumbnails", false, 32)]
        public static void BakeAll()
        {
            var stopwatch = Stopwatch.StartNew();

            EnsureFolder(IconFolder);
            EnsureFolder(ThumbnailFolder);
            EnsureFolder(Path.GetDirectoryName(IconSetAssetPath)?.Replace('\\', '/'));

            int iconCount = BakeIcons();
            int thumbCount = BakeThumbnails();

            AssetDatabase.SaveAssets();
            Debug.Log($"[ThumbnailBaker] Bake finished: {iconCount} icons + {thumbCount} thumbnails " +
                      $"in {stopwatch.Elapsed.TotalSeconds:F1}s (icons={IconFolder}, thumbs={ThumbnailFolder}).");
        }

        public static void BakeAllFromBatchMode()
        {
            Debug.Log("[ThumbnailBaker] BatchMode bake starting...");
            BakeAll();
            Debug.Log("[ThumbnailBaker] BatchMode bake finished.");
        }

        // ---------------------------------------------------------------------------------------
        // 2. Step A - 64x64 flat cozy icons
        // ---------------------------------------------------------------------------------------

        private struct IconSpec
        {
            public string FileName;
            public Action<IconPainter> Draw;
        }

        private static int BakeIcons()
        {
            List<IconSpec> specs = BuildIconSpecs();
            Directory.CreateDirectory(Path.GetFullPath(IconFolder));

            foreach (IconSpec spec in specs)
            {
                var painter = new IconPainter();
                spec.Draw(painter);
                Texture2D texture = painter.ToTexture();
                byte[] png = texture.EncodeToPNG();
                Object.DestroyImmediate(texture);
                File.WriteAllBytes(Path.GetFullPath(IconFolder + "/" + spec.FileName), png);
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureSpriteImporters(CollectIconPaths(specs));

            BindIconSet(specs);
            Debug.Log($"[ThumbnailBaker] Step A: wrote {specs.Count} icons to {IconFolder} and bound {IconSetAssetPath}.");
            return specs.Count;
        }

        private static List<string> CollectIconPaths(List<IconSpec> specs)
        {
            var paths = new List<string>(specs.Count);
            for (int i = 0; i < specs.Count; i++) paths.Add(IconFolder + "/" + specs[i].FileName);
            return paths;
        }

        /// <summary>
        /// Resource icon slots: serialized field name of CozyUiIconSetSO + generated PNG file name.
        /// Kept as data so artists can swap any PNG without touching code.
        /// </summary>
        private static readonly (string field, string file)[] ResourceIconSlots =
        {
            ("wood", "Icon_Res_Wood.png"),
            ("wheat", "Icon_Res_Wheat.png"),
            ("bread", "Icon_Res_Bread.png"),
            ("gold", "Icon_Res_Gold.png"),
            ("stone", "Icon_Res_Stone.png"),
            ("plank", "Icon_Res_Plank.png"),
            ("brick", "Icon_Res_Brick.png"),
            ("strawberry", "Icon_Res_Strawberry.png"),
            ("milk", "Icon_Res_Milk.png"),
            ("milkTea", "Icon_Res_MilkTea.png"),
            ("warmMeal", "Icon_Res_WarmMeal.png"),
            ("craftGoods", "Icon_Res_CraftGoods.png"),
            ("blindBox", "Icon_Res_BlindBox.png"),
            ("happyHeart", "Icon_Res_HappyHeart.png")
        };

        private static readonly (string field, string file)[] UiIconSlots =
        {
            ("star", "Icon_UI_Star.png"),
            ("population", "Icon_UI_Population.png"),
            ("warehouse", "Icon_UI_Warehouse.png"),
            ("roster", "Icon_UI_Roster.png"),
            ("orders", "Icon_UI_Orders.png"),
            ("milestones", "Icon_UI_Milestones.png"),
            ("gear", "Icon_UI_Gear.png"),
            ("close", "Icon_UI_Close.png"),
            ("speed", "Icon_UI_Speed.png"),
            ("lock", "Icon_UI_Lock.png"),
            ("buildTab", "Icon_UI_Build.png"),
            ("roadTab", "Icon_UI_Road.png"),
            ("decorTab", "Icon_UI_Decor.png"),
            ("groundTab", "Icon_UI_Ground.png"),
            ("toolTab", "Icon_UI_Tool.png"),
            ("saveDisk", "Icon_UI_Save.png")
        };

        private static void BindIconSet(List<IconSpec> specs)
        {
            Type iconSetType = FindType(IconSetTypeName);
            if (iconSetType == null)
            {
                Debug.LogError($"[ThumbnailBaker] Could not find {IconSetTypeName}; icon set binding skipped. " +
                               "Make sure the M8_UI_Audio_Polish assembly compiled.");
                return;
            }

            Object asset = AssetDatabase.LoadMainAssetAtPath(IconSetAssetPath);
            if (asset == null)
            {
                var created = ScriptableObject.CreateInstance(iconSetType);
                AssetDatabase.CreateAsset(created, IconSetAssetPath);
                asset = created;
            }

            var so = new SerializedObject(asset);
            int bound = 0;

            for (int i = 0; i < ResourceIconSlots.Length; i++)
            {
                bound += BindIconSlot(so, ResourceIconSlots[i].field, IconFolder + "/" + ResourceIconSlots[i].file);
            }

            for (int i = 0; i < UiIconSlots.Length; i++)
            {
                bound += BindIconSlot(so, UiIconSlots[i].field, IconFolder + "/" + UiIconSlots[i].file);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();

            if (bound != specs.Count)
            {
                Debug.LogWarning($"[ThumbnailBaker] Bound {bound}/{specs.Count} icon slots on {IconSetAssetPath}; " +
                                 "check that every Icon_*.png was imported as a Sprite.");
            }
        }

        private static int BindIconSlot(SerializedObject so, string fieldName, string assetPath)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sprite == null)
            {
                Debug.LogWarning($"[ThumbnailBaker] Missing sprite at {assetPath}; slot '{fieldName}' left empty.");
                return 0;
            }

            SerializedProperty property = so.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogWarning($"[ThumbnailBaker] CozyUiIconSetSO has no serialized field '{fieldName}'.");
                return 0;
            }

            property.objectReferenceValue = sprite;
            return 1;
        }

        private static Type FindType(string fullName)
        {
            AppDomain domain = AppDomain.CurrentDomain;
            Assembly[] assemblies = domain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Type type = assemblies[i].GetType(fullName, false);
                if (type != null) return type;
            }

            return null;
        }

        // ---------------------------------------------------------------------------------------
        // 3. Step B - 3D isometric thumbnails
        // ---------------------------------------------------------------------------------------

        private sealed class ThumbJob
        {
            // IMPORTANT: never cache the SO reference across NewScene / RestoreSceneManagerSetup -
            // the old instances become invalid. Only the asset path survives the scene swap.
            public string DefinitionPath;
            public string SafeId;
            public GameObject Prefab;
            public float Yaw;
            public string AssetPath => ThumbnailFolder + "/Thumb_" + SafeId + ".png";
        }

        private sealed class Stage
        {
            public GameObject Root;
            public global::UnityEngine.Camera Camera;
            public RenderTexture RenderTexture;
            public Texture2D ReadTexture;
        }

        private static int BakeThumbnails()
        {
            List<ThumbJob> jobs = CollectThumbnailJobs();
            if (jobs.Count == 0)
            {
                Debug.LogError("[ThumbnailBaker] No building / road / decoration definitions found; Step B skipped.");
                return 0;
            }

            Directory.CreateDirectory(Path.GetFullPath(ThumbnailFolder));

            // Do not silently discard the user's unsaved scene when running interactively.
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.LogWarning("[ThumbnailBaker] Thumbnail baking cancelled (unsaved scene changes).");
                return 0;
            }

            SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();
            var written = new List<string>(jobs.Count);

            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                Stage stage = BuildStage();
                try
                {
                    for (int i = 0; i < jobs.Count; i++)
                    {
                        ThumbJob job = jobs[i];
                        if (!Application.isBatchMode)
                        {
                            EditorUtility.DisplayProgressBar("Bake UI Thumbnails",
                                $"{i + 1}/{jobs.Count}  {job.SafeId}", (i + 1f) / jobs.Count);
                        }

                        if (RenderThumbnail(stage, job))
                        {
                            written.Add(job.AssetPath);
                        }
                    }
                }
                finally
                {
                    DestroyStage(stage);
                }
            }
            finally
            {
                if (!Application.isBatchMode) EditorUtility.ClearProgressBar();
                bool restore = previousSetup.Length > 0;
                bool anyLoaded = false;
                for (int i = 0; restore && i < previousSetup.Length; i++)
                {
                    restore = !string.IsNullOrEmpty(previousSetup[i].path);
                    anyLoaded |= previousSetup[i].isLoaded;
                }
                if (restore && anyLoaded) EditorSceneManager.RestoreSceneManagerSetup(previousSetup);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }

            // One refresh for all PNGs, then batch-configure the importers and write the sprites back.
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureSpriteImporters(written);

            int assigned = AssignThumbnails(jobs);
            AssetDatabase.SaveAssets();

            Debug.Log($"[ThumbnailBaker] Step B: rendered {written.Count}/{jobs.Count} thumbnails to {ThumbnailFolder}, " +
                      $"assigned {assigned} SO.thumbnail slots.");

            if (written.Count != jobs.Count || assigned != jobs.Count)
            {
                throw new InvalidOperationException(
                    $"[ThumbnailBaker] Step B incomplete: rendered {written.Count}/{jobs.Count}, assigned {assigned}/{jobs.Count}. " +
                    "Refusing to report success from batch mode.");
            }

            return written.Count;
        }

        private static List<ThumbJob> CollectThumbnailJobs()
        {
            var jobs = new List<ThumbJob>();
            var seen = new HashSet<Object>();

            string[] catalogPaths = { CatalogS7Path, CatalogPack1Path, CatalogPack2Path };
            for (int i = 0; i < catalogPaths.Length; i++)
            {
                var catalog = AssetDatabase.LoadAssetAtPath<GridBuildingCatalogSO>(catalogPaths[i]);
                if (catalog == null)
                {
                    Debug.LogWarning($"[ThumbnailBaker] Catalog not found: {catalogPaths[i]}");
                    continue;
                }

                if (catalog.buildings != null)
                {
                    foreach (BuildingDefinitionSO building in catalog.buildings)
                    {
                        if (building == null || !seen.Add(building)) continue;
                        GameObject prefab = building.GetPrefab(1, 0); // Lv1 Variant A
                        if (prefab == null)
                        {
                            Debug.LogWarning($"[ThumbnailBaker] Building '{building.buildingId}' has no Lv1 Variant A prefab.");
                            continue;
                        }

                        jobs.Add(new ThumbJob
                        {
                            DefinitionPath = AssetDatabase.GetAssetPath(building),
                            SafeId = SanitizeId(building.buildingId),
                            Prefab = prefab,
                            Yaw = building.meshYawOffset
                        });
                    }
                }

                if (catalog.roadStyles != null)
                {
                    foreach (RoadStyleDefinitionSO road in catalog.roadStyles)
                    {
                        if (road == null || !seen.Add(road)) continue;
                        if (road.straightPrefab == null)
                        {
                            Debug.LogWarning($"[ThumbnailBaker] Road style '{road.styleId}' has no Straight prefab.");
                            continue;
                        }

                        jobs.Add(new ThumbJob
                        {
                            DefinitionPath = AssetDatabase.GetAssetPath(road),
                            SafeId = SanitizeId(road.styleId),
                            Prefab = road.straightPrefab,
                            Yaw = 0f
                        });
                    }
                }

                if (catalog.decorations != null)
                {
                    foreach (DecorDefinitionSO decor in catalog.decorations)
                    {
                        if (decor == null || !seen.Add(decor)) continue;
                        if (decor.prefab == null)
                        {
                            Debug.LogWarning($"[ThumbnailBaker] Decoration '{decor.decorId}' has no prefab.");
                            continue;
                        }

                        jobs.Add(new ThumbJob
                        {
                            DefinitionPath = AssetDatabase.GetAssetPath(decor),
                            SafeId = SanitizeId(decor.decorId),
                            Prefab = decor.prefab,
                            Yaw = decor.meshYawOffset
                        });
                    }
                }
            }

            return jobs;
        }

        private static string SanitizeId(string id)
        {
            if (string.IsNullOrEmpty(id)) return "Unknown";
            var chars = id.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                char c = chars[i];
                bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_';
                if (!ok) chars[i] = '_';
            }

            return new string(chars);
        }

        private static Stage BuildStage()
        {
            var stage = new Stage();
            stage.Root = new GameObject("__ThumbnailBakeStage");

            // Clean isolated environment: no fog, no volume, trilight ambient only.
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex("#E6F2FF");
            RenderSettings.ambientEquatorColor = Hex("#F7F1E5");
            RenderSettings.ambientGroundColor = Hex("#8FA882");
            RenderSettings.ambientIntensity = 1f;

            // Three point warm lighting.
            CreateDirectionalLight(stage.Root.transform, "Key_WarmSun", new Vector3(38f, -36f, 0f), Hex("#FFF3DC"), 1.25f);
            CreateDirectionalLight(stage.Root.transform, "Fill_SkyLight", new Vector3(25f, 145f, 0f), Hex("#DCEEFF"), 0.42f);
            CreateDirectionalLight(stage.Root.transform, "Back_WarmRim", new Vector3(-35f, 120f, 0f), Hex("#FFE7C8"), 0.25f);

            // Transparent orthographic camera without post-processing or shadows.
            var cameraGo = new GameObject("__ThumbnailBakeCamera");
            cameraGo.transform.SetParent(stage.Root.transform, false);
            var camera = cameraGo.AddComponent<global::UnityEngine.Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 400f;
            camera.allowHDR = false;
            camera.allowMSAA = true;
            camera.useOcclusionCulling = false;

            var cameraData = cameraGo.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderType = CameraRenderType.Base;
            cameraData.renderPostProcessing = false; // no Vignette / ACES darkening of the alpha channel
            cameraData.renderShadows = false;
            cameraData.antialiasing = AntialiasingMode.None; // MSAA comes from the RenderTexture

            stage.Camera = camera;

            // sRGB read/write keeps the PNG brightness faithful (the project runs in Linear color space).
            var rt = new RenderTexture(ThumbSize, ThumbSize, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                antiAliasing = 4,
                name = "__ThumbnailBakeRT"
            };
            rt.Create();
            stage.RenderTexture = rt;

            stage.ReadTexture = new Texture2D(ThumbSize, ThumbSize, TextureFormat.RGBA32, false)
            {
                name = "__ThumbnailBakeRead"
            };

            return stage;
        }

        private static void CreateDirectionalLight(Transform parent, string name, Vector3 euler, Color color, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.rotation = Quaternion.Euler(euler.x, euler.y, euler.z);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
        }

        private static void DestroyStage(Stage stage)
        {
            if (stage == null) return;
            if (stage.Camera != null) stage.Camera.targetTexture = null;
            if (stage.RenderTexture != null)
            {
                stage.RenderTexture.Release();
                Object.DestroyImmediate(stage.RenderTexture);
            }

            if (stage.ReadTexture != null) Object.DestroyImmediate(stage.ReadTexture);
            if (stage.Root != null) Object.DestroyImmediate(stage.Root);
        }

        private static bool RenderThumbnail(Stage stage, ThumbJob job)
        {
            var holder = new GameObject("__ThumbnailBakeHolder");
            holder.transform.SetParent(stage.Root.transform, false);
            holder.transform.rotation = Quaternion.Euler(0f, job.Yaw, 0f);

            GameObject instance = Object.Instantiate(job.Prefab, holder.transform);
            instance.transform.localPosition = Vector3.zero;

            // Isolate the stage from anything the prefab might carry.
            Light[] lights = instance.GetComponentsInChildren<Light>(true);
            for (int i = 0; i < lights.Length; i++) lights[i].enabled = false;
            Volume[] volumes = instance.GetComponentsInChildren<Volume>(true);
            for (int i = 0; i < volumes.Length; i++) volumes[i].enabled = false;

            bool ok = false;
            try
            {
                if (!TryCollectRenderers(instance, out List<Renderer> renderers, out Bounds bounds))
                {
                    Debug.LogWarning($"[ThumbnailBaker] '{job.SafeId}' has no enabled mesh renderer; skipped.");
                    return false;
                }

                FrameCamera(stage.Camera, renderers, bounds);

                stage.Camera.targetTexture = stage.RenderTexture;
                stage.Camera.Render();

                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = stage.RenderTexture;
                stage.ReadTexture.ReadPixels(new Rect(0f, 0f, ThumbSize, ThumbSize), 0, 0);
                stage.ReadTexture.Apply(false, false);
                RenderTexture.active = previous;
                stage.Camera.targetTexture = null;

                byte[] png = stage.ReadTexture.EncodeToPNG();
                File.WriteAllBytes(Path.GetFullPath(job.AssetPath), png);
                ok = true;
            }
            finally
            {
                Object.DestroyImmediate(holder);
            }

            return ok;
        }

        private static bool TryCollectRenderers(GameObject instance, out List<Renderer> renderers, out Bounds bounds)
        {
            renderers = new List<Renderer>();
            bounds = default;
            bool hasBounds = false;

            Renderer[] all = instance.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < all.Length; i++)
            {
                Renderer renderer = all[i];
                if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                if (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer)) continue; // skip fx / line renderers

                renderers.Add(renderer);
                if (!hasBounds)
                {
                    bounds = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            return hasBounds && renderers.Count > 0;
        }

        private static void FrameCamera(global::UnityEngine.Camera camera, List<Renderer> renderers, Bounds bounds)
        {
            Quaternion rotation = Quaternion.LookRotation(-CameraDirection, Vector3.up);
            camera.transform.rotation = rotation;
            Vector3 right = rotation * Vector3.right;
            Vector3 up = rotation * Vector3.up;

            float minX = float.MaxValue, maxX = float.MinValue;
            float minY = float.MaxValue, maxY = float.MinValue;

            for (int i = 0; i < renderers.Count; i++)
            {
                Bounds b = renderers[i].bounds;
                Vector3 c = b.center;
                Vector3 e = b.extents;
                for (int corner = 0; corner < 8; corner++)
                {
                    var point = new Vector3(
                        c.x + ((corner & 1) == 0 ? -e.x : e.x),
                        c.y + ((corner & 2) == 0 ? -e.y : e.y),
                        c.z + ((corner & 4) == 0 ? -e.z : e.z));
                    Vector3 d = point - bounds.center;
                    float x = Vector3.Dot(d, right);
                    float y = Vector3.Dot(d, up);
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }

            float halfW = (maxX - minX) * 0.5f;
            float halfH = (maxY - minY) * 0.5f;
            Vector3 focus = bounds.center + right * ((maxX + minX) * 0.5f) + up * ((maxY + minY) * 0.5f);

            float distance = Mathf.Max(40f, bounds.extents.magnitude * 2f + 20f);
            camera.transform.position = focus + CameraDirection * distance;
            camera.orthographicSize = Mathf.Max(halfH, halfW) * 1.14f; // never clip chimneys / tree crowns
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = distance + bounds.extents.magnitude * 2f + 40f;
        }

        private static int AssignThumbnails(List<ThumbJob> jobs)
        {
            int assigned = 0;
            for (int i = 0; i < jobs.Count; i++)
            {
                ThumbJob job = jobs[i];
                if (string.IsNullOrEmpty(job.DefinitionPath))
                {
                    Debug.LogError($"[ThumbnailBaker] No asset path recorded for '{job.SafeId}'; thumbnail not assigned.");
                    continue;
                }

                // Re-load after the scene swap; the SO references collected earlier may be stale.
                ScriptableObject definition = AssetDatabase.LoadAssetAtPath<ScriptableObject>(job.DefinitionPath);
                if (definition == null)
                {
                    Debug.LogError($"[ThumbnailBaker] Definition missing at '{job.DefinitionPath}' for '{job.SafeId}'.");
                    continue;
                }

                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(job.AssetPath);
                if (sprite == null)
                {
                    Debug.LogWarning($"[ThumbnailBaker] Thumbnail sprite missing for '{job.SafeId}' ({job.AssetPath}).");
                    continue;
                }

                var so = new SerializedObject(definition);
                SerializedProperty property = so.FindProperty("thumbnail");
                if (property == null)
                {
                    Debug.LogWarning($"[ThumbnailBaker] {definition.name} has no 'thumbnail' field.");
                    continue;
                }

                property.objectReferenceValue = sprite;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(definition);
                assigned++;
            }

            return assigned;
        }

        // ---------------------------------------------------------------------------------------
        // 4. Shared importer / folder helpers
        // ---------------------------------------------------------------------------------------

        private static void ConfigureSpriteImporters(List<string> assetPaths)
        {
            AssetDatabase.StartAssetEditing();
            try
            {
                for (int i = 0; i < assetPaths.Count; i++) ConfigureSpriteImporter(assetPaths[i]);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // Safety net: if batching deferred a reimport, force it for the ones that are not Sprites yet.
            for (int i = 0; i < assetPaths.Count; i++)
            {
                if (AssetDatabase.LoadAssetAtPath<Sprite>(assetPaths[i]) != null) continue;
                var importer = AssetImporter.GetAtPath(assetPaths[i]) as TextureImporter;
                if (importer == null) continue;
                ApplySpriteSettings(importer);
                importer.SaveAndReimport();
            }
        }

        private static void ConfigureSpriteImporter(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[ThumbnailBaker] TextureImporter not found for {assetPath}.");
                return;
            }

            if (!ApplySpriteSettings(importer)) return;
            importer.SaveAndReimport();
        }

        private static bool ApplySpriteSettings(TextureImporter importer)
        {
            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                dirty = true;
            }

            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                dirty = true;
            }

            if (!importer.sRGBTexture)
            {
                importer.sRGBTexture = true;
                dirty = true;
            }

            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                dirty = true;
            }

            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                dirty = true;
            }

            if (importer.filterMode != FilterMode.Bilinear)
            {
                importer.filterMode = FilterMode.Bilinear;
                dirty = true;
            }

            return dirty;
        }

        private static void EnsureFolder(string assetFolder)
        {
            if (string.IsNullOrEmpty(assetFolder) || AssetDatabase.IsValidFolder(assetFolder)) return;

            string[] parts = assetFolder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static Color Hex(string hex)
        {
            Color color = Color.white;
            if (ColorUtility.TryParseHtmlString(hex, out Color parsed)) color = parsed;
            color.a = 1f;
            return color;
        }

        // ---------------------------------------------------------------------------------------
        // 5. Icon specs (flat cozy vector-style drawings)
        // ---------------------------------------------------------------------------------------

        private static List<IconSpec> BuildIconSpecs()
        {
            var specs = new List<IconSpec>();

            void Add(string fileName, Action<IconPainter> draw) => specs.Add(new IconSpec { FileName = fileName, Draw = draw });

            // 14 resources
            Add("Icon_Res_Wood.png", DrawWood);
            Add("Icon_Res_Wheat.png", DrawWheat);
            Add("Icon_Res_Bread.png", DrawBread);
            Add("Icon_Res_Gold.png", DrawGold);
            Add("Icon_Res_Stone.png", DrawStone);
            Add("Icon_Res_Plank.png", DrawPlank);
            Add("Icon_Res_Brick.png", DrawBrick);
            Add("Icon_Res_Strawberry.png", DrawStrawberry);
            Add("Icon_Res_Milk.png", DrawMilk);
            Add("Icon_Res_MilkTea.png", DrawMilkTea);
            Add("Icon_Res_WarmMeal.png", DrawWarmMeal);
            Add("Icon_Res_CraftGoods.png", DrawCraftGoods);
            Add("Icon_Res_BlindBox.png", DrawBlindBox);
            Add("Icon_Res_HappyHeart.png", DrawHappyHeart);

            // 16 functional icons
            Add("Icon_UI_Star.png", DrawStar);
            Add("Icon_UI_Population.png", DrawPopulation);
            Add("Icon_UI_Warehouse.png", DrawWarehouse);
            Add("Icon_UI_Roster.png", DrawRoster);
            Add("Icon_UI_Orders.png", DrawOrders);
            Add("Icon_UI_Milestones.png", DrawMilestones);
            Add("Icon_UI_Gear.png", DrawGear);
            Add("Icon_UI_Close.png", DrawClose);
            Add("Icon_UI_Speed.png", DrawSpeed);
            Add("Icon_UI_Lock.png", DrawLock);
            Add("Icon_UI_Build.png", DrawBuild);
            Add("Icon_UI_Road.png", DrawRoad);
            Add("Icon_UI_Decor.png", DrawDecor);
            Add("Icon_UI_Ground.png", DrawGround);
            Add("Icon_UI_Tool.png", DrawTool);
            Add("Icon_UI_Save.png", DrawSave);

            return specs;
        }

        // Shared icon palette (sRGB authored, written straight into the PNG).
        private static readonly Color Ink = Hex("#5E4636");
        private static readonly Color Cream = Hex("#FFF6E6");
        private static readonly Color Bark = Hex("#B97846");
        private static readonly Color BarkDark = Hex("#8C5632");
        private static readonly Color WoodFace = Hex("#EBC894");
        private static readonly Color RingColor = Hex("#C9955C");
        private static readonly Color Plank = Hex("#DDAE78");
        private static readonly Color PlankDark = Hex("#B8834F");
        private static readonly Color WheatGold = Hex("#F4C64E");
        private static readonly Color WheatLight = Hex("#FFE08A");
        private static readonly Color WheatDark = Hex("#C98F2B");
        private static readonly Color Crust = Hex("#E9A55C");
        private static readonly Color CrustLight = Hex("#F7D79E");
        private static readonly Color CrustDark = Hex("#C97F3E");
        private static readonly Color Coin = Hex("#FFD34D");
        private static readonly Color CoinRim = Hex("#E5A62E");
        private static readonly Color CoinShine = Hex("#FFF1B8");
        private static readonly Color StoneGray = Hex("#CBD0D6");
        private static readonly Color StoneLight = Hex("#EDEFF2");
        private static readonly Color StoneInk = Hex("#7E8791");
        private static readonly Color Brick = Hex("#E4825C");
        private static readonly Color BrickLight = Hex("#F3A07E");
        private static readonly Color Berry = Hex("#EF5B5B");
        private static readonly Color BerryLight = Hex("#FF8A80");
        private static readonly Color BerryDark = Hex("#C93A3F");
        private static readonly Color Seed = Hex("#FFE39A");
        private static readonly Color Leaf = Hex("#6CBF5B");
        private static readonly Color LeafDark = Hex("#4E9B47");
        private static readonly Color MilkWhite = Hex("#F7FAFD");
        private static readonly Color Sky = Hex("#6FC3F2");
        private static readonly Color SkyLight = Hex("#B5E2FA");
        private static readonly Color Tea = Hex("#EFC69B");
        private static readonly Color TeaDark = Hex("#D9A877");
        private static readonly Color Pearl = Hex("#5A3B32");
        private static readonly Color Pink = Hex("#F28BA8");
        private static readonly Color PinkDark = Hex("#E06A8E");
        private static readonly Color WarmOrange = Hex("#F29A5A");
        private static readonly Color WarmLight = Hex("#FFC48A");
        private static readonly Color WarmDark = Hex("#D97B3C");
        private static readonly Color Steam = Hex("#F4B183");
        private static readonly Color Honey = Hex("#EBA946");
        private static readonly Color HoneyLight = Hex("#FFD98A");
        private static readonly Color HoneyDark = Hex("#C97F2B");
        private static readonly Color Coral = Hex("#F2706B");
        private static readonly Color CoralLight = Hex("#FFC2B8");
        private static readonly Color CoralDark = Hex("#D9524F");
        private static readonly Color Cocoa = Hex("#7A5638");
        private static readonly Color Subtle = Hex("#846D58");
        private static readonly Color Metal = Hex("#C3C9D1");
        private static readonly Color MetalDark = Hex("#8C939E");
        private static readonly Color Green = Hex("#6CBF5B");
        private static readonly Color GreenDark = Hex("#4E9B47");
        private static readonly Color Grass = Hex("#9AD07A");
        private static readonly Color Soil = Hex("#B8834F");
        private static readonly Color RoadGray = Hex("#C4B8A8");
        private static readonly Color SaveBlue = Hex("#6FA8DC");
        private static readonly Color CreamWall = Hex("#F3E8D2");
        private static readonly Color Terracotta = Hex("#E4825C");

        private static void DrawWood(IconPainter p)
        {
            p.Draw(Box(new Vector2(28f, 35f), new Vector2(21f, 12.5f), 10f), Bark, Ink, 2f);
            p.Draw(Capsule(new Vector2(13f, 31f), new Vector2(24f, 31f), 1.1f), BarkDark);
            p.Draw(Capsule(new Vector2(15f, 39f), new Vector2(29f, 39f), 1.1f), BarkDark);
            p.Draw(Ellipse(new Vector2(46f, 35f), new Vector2(9.5f, 12f)), WoodFace, Ink, 2f);
            p.Draw(Ring(new Vector2(46f, 35f), 6.4f, 1.2f), RingColor);
            p.Draw(Ring(new Vector2(46f, 35f), 2.9f, 1.1f), RingColor);
            p.Draw(Circle(new Vector2(46f, 35f), 1.2f), RingColor);
        }

        private static void DrawWheat(IconPainter p)
        {
            p.Draw(Polyline(1.8f, new Vector2(32f, 59f), new Vector2(32f, 20f)), WheatDark);
            p.Draw(Polyline(1.5f, new Vector2(32f, 52f), new Vector2(24f, 45f)), WheatDark);
            for (int i = 0; i < 4; i++)
            {
                float y = 13f + i * 9.5f;
                p.Draw(Capsule(new Vector2(32f, y + 8f), new Vector2(23.5f, y), 3.8f), WheatGold, WheatDark, 1.3f);
                p.Draw(Capsule(new Vector2(32f, y + 8f), new Vector2(40.5f, y), 3.8f), WheatGold, WheatDark, 1.3f);
            }

            p.Draw(Capsule(new Vector2(32f, 5f), new Vector2(32f, 15f), 3.8f), WheatLight, WheatDark, 1.3f);
        }

        private static void DrawBread(IconPainter p)
        {
            p.Draw(Union(
                Ellipse(new Vector2(32f, 30f), new Vector2(22.5f, 16.5f)),
                Box(new Vector2(32f, 43f), new Vector2(21.5f, 9.5f), 8f)), Crust, Ink, 2f);
            p.Draw(Ellipse(new Vector2(32f, 24f), new Vector2(16f, 8f)), CrustLight);
            p.Draw(Capsule(new Vector2(21f, 31f), new Vector2(26f, 24f), 1.4f), CrustDark);
            p.Draw(Capsule(new Vector2(32f, 32f), new Vector2(32f, 24f), 1.4f), CrustDark);
            p.Draw(Capsule(new Vector2(43f, 31f), new Vector2(38f, 24f), 1.4f), CrustDark);
            p.Draw(Capsule(new Vector2(18f, 47f), new Vector2(46f, 47f), 1.2f), CrustDark);
        }

        private static void DrawGold(IconPainter p)
        {
            p.Draw(Circle(new Vector2(32f, 32f), 23.5f), Coin, Ink, 2f);
            p.Draw(Ring(new Vector2(32f, 32f), 17f, 1.8f), CoinRim);
            p.Draw(Star(new Vector2(32f, 32f), 10f, 4.4f, 5, -90f), CoinShine);
            p.Draw(Capsule(new Vector2(18.5f, 24f), new Vector2(22f, 18.5f), 1.5f), CoinShine);
        }

        private static void DrawStone(IconPainter p)
        {
            p.Draw(Circle(new Vector2(49f, 49f), 7.5f), StoneLight, StoneInk, 1.8f);
            p.Draw(RoundPoly(5f,
                new Vector2(17f, 36f), new Vector2(23f, 25f), new Vector2(36f, 21f),
                new Vector2(46f, 28f), new Vector2(47f, 39f), new Vector2(38f, 45f), new Vector2(22f, 45f)),
                StoneGray, StoneInk, 2f);
            p.Draw(Capsule(new Vector2(24f, 27f), new Vector2(32f, 23f), 2.1f), StoneLight);
            p.Draw(Polyline(1.1f, new Vector2(33f, 34f), new Vector2(37f, 38f), new Vector2(34f, 43f)), StoneInk);
        }

        private static void DrawPlank(IconPainter p)
        {
            p.Draw(Box(new Vector2(29f, 21f), new Vector2(23f, 5.8f), 3.5f), Plank, Ink, 1.8f);
            p.Draw(Box(new Vector2(35f, 32f), new Vector2(23f, 5.8f), 3.5f), Plank, Ink, 1.8f);
            p.Draw(Box(new Vector2(29f, 43f), new Vector2(23f, 5.8f), 3.5f), Plank, Ink, 1.8f);
            p.Draw(Capsule(new Vector2(15f, 21f), new Vector2(36f, 21f), 1f), PlankDark);
            p.Draw(Capsule(new Vector2(24f, 32f), new Vector2(48f, 32f), 1f), PlankDark);
            p.Draw(Capsule(new Vector2(15f, 43f), new Vector2(34f, 43f), 1f), PlankDark);
            p.Draw(Circle(new Vector2(46f, 21f), 1.2f), Ink);
            p.Draw(Circle(new Vector2(18f, 32f), 1.2f), Ink);
            p.Draw(Circle(new Vector2(46f, 43f), 1.2f), Ink);
        }

        private static void DrawBrick(IconPainter p)
        {
            p.Draw(Box(new Vector2(32f, 22f), new Vector2(23f, 9.5f), 3f), Brick, Ink, 1.9f);
            p.Draw(Capsule(new Vector2(15f, 18f), new Vector2(30f, 18f), 1.3f), BrickLight);
            p.Draw(Box(new Vector2(20.5f, 42f), new Vector2(11.5f, 9.5f), 3f), Brick, Ink, 1.9f);
            p.Draw(Box(new Vector2(43.5f, 42f), new Vector2(11.5f, 9.5f), 3f), Brick, Ink, 1.9f);
            p.Draw(Capsule(new Vector2(14f, 38f), new Vector2(24f, 38f), 1.2f), BrickLight);
            p.Draw(Capsule(new Vector2(37f, 38f), new Vector2(47f, 38f), 1.2f), BrickLight);
        }

        private static void DrawStrawberry(IconPainter p)
        {
            p.Draw(Heart(new Vector2(32f, 35f), 46f), Berry, BerryDark, 2f);
            p.Draw(Capsule(new Vector2(22f, 29f), new Vector2(24.5f, 24.5f), 2.3f), BerryLight);
            p.Draw(Poly(new Vector2(32f, 15f), new Vector2(19f, 9f), new Vector2(24f, 21f)), Leaf, LeafDark, 1.3f);
            p.Draw(Poly(new Vector2(32f, 15f), new Vector2(45f, 9f), new Vector2(40f, 21f)), Leaf, LeafDark, 1.3f);
            p.Draw(Capsule(new Vector2(32f, 5f), new Vector2(32f, 15f), 1.8f), LeafDark);
            p.Draw(Circle(new Vector2(25f, 33f), 1.7f), Seed);
            p.Draw(Circle(new Vector2(39f, 33f), 1.7f), Seed);
            p.Draw(Circle(new Vector2(32f, 40f), 1.7f), Seed);
            p.Draw(Circle(new Vector2(26f, 45f), 1.5f), Seed);
            p.Draw(Circle(new Vector2(38f, 45f), 1.5f), Seed);
        }

        private static void DrawMilk(IconPainter p)
        {
            p.Draw(Box(new Vector2(32f, 39f), new Vector2(13.5f, 18.5f), 6.5f), MilkWhite, Ink, 2f);
            p.Draw(Box(new Vector2(32f, 18.5f), new Vector2(7.5f, 6.5f), 2f), MilkWhite, Ink, 1.8f);
            p.Draw(Box(new Vector2(32f, 11f), new Vector2(10f, 4.2f), 2.2f), Sky, Ink, 1.8f);
            p.Draw(Box(new Vector2(32f, 39f), new Vector2(11.2f, 5.2f), 0.8f), Sky);
            p.Draw(Circle(new Vector2(32f, 39f), 2.7f), MilkWhite);
        }

        private static void DrawMilkTea(IconPainter p)
        {
            p.Draw(Capsule(new Vector2(42f, 5f), new Vector2(37f, 24f), 2.4f), Pink, PinkDark, 1.3f);
            p.Draw(Poly(new Vector2(17.5f, 24f), new Vector2(46.5f, 24f), new Vector2(42.5f, 56f), new Vector2(21.5f, 56f)), Tea, Ink, 2f);
            p.Draw(Capsule(new Vector2(21.5f, 35f), new Vector2(42.5f, 35f), 0.9f), TeaDark);
            p.Draw(Ellipse(new Vector2(32f, 25.5f), new Vector2(14f, 7.5f)), Cream, Ink, 1.6f);
            p.Draw(Box(new Vector2(32f, 21f), new Vector2(17f, 4.6f), 3f), Cream, Ink, 1.7f);
            p.Draw(Circle(new Vector2(27f, 48f), 3f), Pearl);
            p.Draw(Circle(new Vector2(35f, 51f), 3f), Pearl);
            p.Draw(Circle(new Vector2(39f, 45f), 2.8f), Pearl);
            p.Draw(Circle(new Vector2(29f, 44f), 2.6f), Pearl);
        }

        private static void DrawWarmMeal(IconPainter p)
        {
            p.Draw(Polyline(1.6f, new Vector2(23f, 18f), new Vector2(21f, 13f), new Vector2(24f, 7f)), Steam);
            p.Draw(Polyline(1.6f, new Vector2(32f, 17f), new Vector2(30f, 12f), new Vector2(33f, 6f)), Steam);
            p.Draw(Polyline(1.6f, new Vector2(41f, 18f), new Vector2(39f, 13f), new Vector2(42f, 7f)), Steam);
            p.Draw(Ellipse(new Vector2(32f, 28f), new Vector2(17.5f, 9.5f)), Cream, Ink, 1.7f);
            p.Draw(Ellipse(new Vector2(32f, 43f), new Vector2(23.5f, 12.5f)), WarmOrange, Ink, 2f);
            p.Draw(Box(new Vector2(32f, 32f), new Vector2(24.5f, 4.6f), 4.2f), WarmLight, Ink, 1.7f);
            p.Draw(Capsule(new Vector2(17f, 45f), new Vector2(47f, 45f), 1.2f), WarmDark);
        }

        private static void DrawCraftGoods(IconPainter p)
        {
            p.Draw(Capsule(new Vector2(20f, 50f), new Vector2(44f, 50f), 2.3f), CoinShine, Ink, 1.5f);
            p.Draw(Circle(new Vector2(20f, 50f), 3.3f), Coin, Ink, 1.4f);
            p.Draw(Circle(new Vector2(44f, 50f), 3.3f), Pink, Ink, 1.4f);
            p.Draw(Poly(new Vector2(32f, 30f), new Vector2(10f, 18f), new Vector2(10f, 42f)), Pink, Ink, 2f);
            p.Draw(Poly(new Vector2(32f, 30f), new Vector2(54f, 18f), new Vector2(54f, 42f)), Pink, Ink, 2f);
            p.Draw(Capsule(new Vector2(16f, 26f), new Vector2(27f, 30f), 1.1f), PinkDark);
            p.Draw(Capsule(new Vector2(16f, 34f), new Vector2(27f, 30f), 1.1f), PinkDark);
            p.Draw(Capsule(new Vector2(48f, 26f), new Vector2(37f, 30f), 1.1f), PinkDark);
            p.Draw(Capsule(new Vector2(48f, 34f), new Vector2(37f, 30f), 1.1f), PinkDark);
            p.Draw(Circle(new Vector2(32f, 30f), 7f), Honey, Ink, 1.8f);
            p.Draw(Circle(new Vector2(30f, 28f), 2f), CoinShine);
        }

        private static void DrawBlindBox(IconPainter p)
        {
            p.Draw(Box(new Vector2(32f, 42f), new Vector2(19.5f, 14.5f), 4f), Sky, Ink, 2f);
            p.Draw(Box(new Vector2(32f, 25.5f), new Vector2(21.5f, 5.2f), 3f), SkyLight, Ink, 2f);
            p.Draw(Box(new Vector2(32f, 42f), new Vector2(4.2f, 14.5f), 0.6f), Pink);
            p.Draw(Box(new Vector2(32f, 25.5f), new Vector2(4.2f, 5.2f), 0.6f), Pink);
            p.Draw(Ellipse(new Vector2(23.5f, 15f), new Vector2(9f, 6f)), Pink, Ink, 1.7f);
            p.Draw(Ellipse(new Vector2(40.5f, 15f), new Vector2(9f, 6f)), Pink, Ink, 1.7f);
            p.Draw(Circle(new Vector2(32f, 17f), 5f), PinkDark, Ink, 1.5f);
            p.Draw(Star(new Vector2(32f, 45f), 7.5f, 3.4f, 5, -90f), CoinShine);
        }

        private static void DrawHappyHeart(IconPainter p)
        {
            p.Draw(Heart(new Vector2(32f, 33f), 47f), Coral, CoralDark, 2f);
            p.Draw(Capsule(new Vector2(22f, 26f), new Vector2(27f, 20f), 2.4f), CoralLight);
            p.Draw(Circle(new Vector2(19.5f, 33f), 1.6f), CoralLight);
        }

        private static void DrawStar(IconPainter p)
        {
            p.Draw(Star(new Vector2(32f, 33f), 25f, 11f, 5, -90f), Honey, HoneyDark, 2f);
            p.Draw(Circle(new Vector2(27f, 29f), 3.2f), HoneyLight);
            p.Draw(Circle(new Vector2(52f, 14f), 2.2f), HoneyLight);
        }

        private static void DrawPopulation(IconPainter p)
        {
            p.Draw(Capsule(new Vector2(32f, 24f), new Vector2(32f, 13f), 1.8f), Green);
            p.Draw(Ellipse(new Vector2(25.5f, 11f), new Vector2(6.5f, 3.6f)), Green, GreenDark, 1.3f);
            p.Draw(Ellipse(new Vector2(38.5f, 11f), new Vector2(6.5f, 3.6f)), Green, GreenDark, 1.3f);
            p.Draw(Ellipse(new Vector2(32f, 40f), new Vector2(20f, 17f)), Cream, Ink, 2f);
            p.Draw(Circle(new Vector2(25f, 38f), 2.3f), Ink);
            p.Draw(Circle(new Vector2(39f, 38f), 2.3f), Ink);
            p.Draw(Ellipse(new Vector2(19.5f, 44f), new Vector2(3.8f, 2.3f)), Pink);
            p.Draw(Ellipse(new Vector2(44.5f, 44f), new Vector2(3.8f, 2.3f)), Pink);
            p.Draw(Polyline(1.2f, new Vector2(28f, 44f), new Vector2(32f, 46.5f), new Vector2(36f, 44f)), Ink);
        }

        private static void DrawWarehouse(IconPainter p)
        {
            p.Draw(Box(new Vector2(32f, 40f), new Vector2(20f, 16f), 3f), CreamWall, Ink, 2f);
            p.Draw(Poly(new Vector2(32f, 9f), new Vector2(9f, 26f), new Vector2(55f, 26f)), Terracotta, Ink, 2f);
            p.Draw(Capsule(new Vector2(32f, 13f), new Vector2(32f, 22f), 1.3f), BrickLight);
            p.Draw(Box(new Vector2(32f, 46f), new Vector2(9.5f, 10f), 2f), Bark, Ink, 1.7f);
            p.Draw(Capsule(new Vector2(24f, 39f), new Vector2(40f, 53f), 1.1f), BarkDark);
            p.Draw(Capsule(new Vector2(40f, 39f), new Vector2(24f, 53f), 1.1f), BarkDark);
            p.Draw(Circle(new Vector2(17f, 33f), 2.6f), SkyLight);
            p.Draw(Circle(new Vector2(47f, 33f), 2.6f), SkyLight);
        }

        private static void DrawRoster(IconPainter p)
        {
            p.Draw(Box(new Vector2(32f, 33f), new Vector2(18f, 23f), 4f), Bark, Ink, 2f);
            p.Draw(Box(new Vector2(32f, 35f), new Vector2(14f, 18f), 2f), Cream);
            p.Draw(Box(new Vector2(32f, 11f), new Vector2(8f, 4.5f), 2f), Metal, Ink, 1.6f);
            p.Draw(Circle(new Vector2(24f, 26f), 2.6f), Pink);
            p.Draw(Capsule(new Vector2(30f, 26f), new Vector2(41f, 26f), 1.4f), Subtle);
            p.Draw(Capsule(new Vector2(22f, 35f), new Vector2(42f, 35f), 1.4f), Subtle);
            p.Draw(Capsule(new Vector2(22f, 43f), new Vector2(36f, 43f), 1.4f), Subtle);
        }

        private static void DrawOrders(IconPainter p)
        {
            p.Draw(Box(new Vector2(30f, 32f), new Vector2(18f, 22f), 4f), Cream, Ink, 2f);
            p.Draw(Capsule(new Vector2(20f, 24f), new Vector2(38f, 24f), 1.5f), Subtle);
            p.Draw(Capsule(new Vector2(20f, 32f), new Vector2(38f, 32f), 1.5f), Subtle);
            p.Draw(Capsule(new Vector2(20f, 40f), new Vector2(30f, 40f), 1.5f), Subtle);
            p.Draw(Circle(new Vector2(46f, 46f), 11.5f), Green, GreenDark, 1.7f);
            p.Draw(Polyline(1.9f, new Vector2(40.5f, 46f), new Vector2(44.5f, 50f), new Vector2(52f, 42f)), Cream);
        }

        private static void DrawMilestones(IconPainter p)
        {
            p.Draw(Capsule(new Vector2(20f, 9f), new Vector2(20f, 55f), 2.3f), Bark, Ink, 1.5f);
            p.Draw(Poly(new Vector2(22f, 9f), new Vector2(54f, 20f), new Vector2(22f, 31f)), Honey, Ink, 1.8f);
            p.Draw(Star(new Vector2(33f, 20f), 5.2f, 2.4f, 5, -90f), CoinShine);
            p.Draw(Box(new Vector2(20f, 56f), new Vector2(9f, 3.5f), 2f), BarkDark, Ink, 1.4f);
        }

        private static void DrawGear(IconPainter p)
        {
            var teeth = new List<Func<Vector2, float>> { Circle(new Vector2(32f, 32f), 16.5f) };
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                teeth.Add(RotBox(
                    new Vector2(32f + Mathf.Cos(a) * 17.5f, 32f + Mathf.Sin(a) * 17.5f),
                    new Vector2(5.6f, 4.4f), 1.6f, i * 45f));
            }

            p.Draw(Union(teeth.ToArray()), Bark, Ink, 2f);
            p.Erase(Circle(new Vector2(32f, 32f), 7f));
            p.Draw(Ring(new Vector2(32f, 32f), 7.4f, 1.3f), Ink);
        }

        private static void DrawClose(IconPainter p)
        {
            p.Draw(Union(
                Capsule(new Vector2(20f, 20f), new Vector2(44f, 44f), 4f),
                Capsule(new Vector2(44f, 20f), new Vector2(20f, 44f), 4f)), Cocoa, Ink, 1.3f);
        }

        private static void DrawSpeed(IconPainter p)
        {
            p.Draw(Capsule(new Vector2(7.5f, 25f), new Vector2(7.5f, 39f), 1.7f), GreenDark);
            p.Draw(Poly(new Vector2(14f, 17f), new Vector2(33f, 32f), new Vector2(14f, 47f)), Green, GreenDark, 2f);
            p.Draw(Poly(new Vector2(32f, 17f), new Vector2(51f, 32f), new Vector2(32f, 47f)), Green, GreenDark, 2f);
        }

        private static void DrawLock(IconPainter p)
        {
            p.Draw(Ring(new Vector2(32f, 25f), 10f, 3.3f), Metal, Ink, 1.5f);
            p.Draw(Box(new Vector2(32f, 41f), new Vector2(17f, 13f), 5f), Honey, Ink, 2f);
            p.Draw(Circle(new Vector2(32f, 38f), 3.4f), Cocoa);
            p.Draw(Capsule(new Vector2(32f, 39f), new Vector2(32f, 46f), 1.9f), Cocoa);
        }

        private static void DrawBuild(IconPainter p)
        {
            p.Draw(Capsule(new Vector2(17f, 51f), new Vector2(40f, 27f), 3.7f), Bark, Ink, 1.7f);
            p.Draw(RotBox(new Vector2(41f, 26f), new Vector2(14f, 6.5f), 3f, 45f), Metal, Ink, 1.8f);
        }

        private static void DrawRoad(IconPainter p)
        {
            p.Draw(Poly(new Vector2(23f, 8f), new Vector2(41f, 8f), new Vector2(54f, 56f), new Vector2(10f, 56f)), RoadGray, Ink, 2f);
            p.Draw(Capsule(new Vector2(32f, 14f), new Vector2(32f, 22f), 1.9f), Cream);
            p.Draw(Capsule(new Vector2(32f, 28f), new Vector2(32f, 36f), 1.9f), Cream);
            p.Draw(Capsule(new Vector2(32f, 42f), new Vector2(32f, 50f), 1.9f), Cream);
            p.Draw(Capsule(new Vector2(10f, 52f), new Vector2(10f, 45f), 1.6f), Green);
            p.Draw(Capsule(new Vector2(54f, 52f), new Vector2(54f, 45f), 1.6f), Green);
        }

        private static void DrawDecor(IconPainter p)
        {
            p.Draw(Capsule(new Vector2(32f, 32f), new Vector2(32f, 55f), 2.1f), GreenDark);
            p.Draw(Ellipse(new Vector2(40f, 46f), new Vector2(7.5f, 3.8f)), Green, GreenDark, 1.3f);
            var petals = new List<Func<Vector2, float>>();
            for (int i = 0; i < 5; i++)
            {
                float a = (-90f + i * 72f) * Mathf.Deg2Rad;
                petals.Add(Circle(new Vector2(32f + Mathf.Cos(a) * 9f, 24f + Mathf.Sin(a) * 9f), 8f));
            }

            p.Draw(Union(petals.ToArray()), Pink, Ink, 1.8f);
            p.Draw(Circle(new Vector2(32f, 24f), 6f), Honey, HoneyDark, 1.5f);
        }

        private static void DrawGround(IconPainter p)
        {
            Func<Vector2, float> tile = Box(new Vector2(32f, 32f), new Vector2(22f, 22f), 7f);
            p.Draw(tile, Grass, Ink, 2f);
            p.Draw(Intersect(tile, Box(new Vector2(32f, 49f), new Vector2(24f, 9f), 0f)), Soil);
            p.Draw(Capsule(new Vector2(20f, 25f), new Vector2(20f, 17f), 1.5f), GreenDark);
            p.Draw(Capsule(new Vector2(28f, 28f), new Vector2(28f, 19f), 1.5f), GreenDark);
            p.Draw(Capsule(new Vector2(40f, 26f), new Vector2(40f, 18f), 1.5f), GreenDark);
        }

        private static void DrawTool(IconPainter p)
        {
            p.Draw(Capsule(new Vector2(18f, 49f), new Vector2(42f, 24f), 4.2f), Metal, MetalDark, 1.8f);
            p.Draw(Circle(new Vector2(44f, 21f), 11.5f), Metal, MetalDark, 1.8f);
            p.Erase(Circle(new Vector2(49f, 16f), 6f));
        }

        private static void DrawSave(IconPainter p)
        {
            p.Draw(Box(new Vector2(32f, 33f), new Vector2(21f, 20f), 4f), SaveBlue, Ink, 2f);
            p.Draw(Box(new Vector2(32f, 44f), new Vector2(14f, 8f), 2f), Cream, Ink, 1.4f);
            p.Draw(Box(new Vector2(35f, 18f), new Vector2(11f, 7f), 1.5f), Metal, Ink, 1.5f);
            p.Draw(Box(new Vector2(40f, 18f), new Vector2(2.2f, 3.8f), 0.5f), Ink);
        }

        // ---------------------------------------------------------------------------------------
        // 6. 2x supersampled SDF rasterizer
        // ---------------------------------------------------------------------------------------

        private sealed class IconPainter
        {
            private readonly int _res = IconSize * IconSupersample;
            private readonly float[] _r;
            private readonly float[] _g;
            private readonly float[] _b;
            private readonly float[] _a;

            public IconPainter()
            {
                int count = _res * _res;
                _r = new float[count];
                _g = new float[count];
                _b = new float[count];
                _a = new float[count];
            }

            public void Draw(Func<Vector2, float> sdf, Color fill, Color outline, float outlineWidth)
            {
                for (int y = 0; y < _res; y++)
                {
                    for (int x = 0; x < _res; x++)
                    {
                        var p = new Vector2((x + 0.5f) / IconSupersample, (y + 0.5f) / IconSupersample);
                        float d = sdf(p);
                        if (d > 1.5f) continue;

                        if (outlineWidth > 0f)
                        {
                            float aOuter = Mathf.Clamp01(0.5f - d * IconSupersample);
                            if (aOuter <= 0f) continue;
                            Blend(x, y, outline, aOuter);
                            float aFill = Mathf.Clamp01(0.5f - (d + outlineWidth) * IconSupersample);
                            if (aFill > 0f) Blend(x, y, fill, aFill);
                        }
                        else
                        {
                            float a = Mathf.Clamp01(0.5f - d * IconSupersample);
                            if (a > 0f) Blend(x, y, fill, a);
                        }
                    }
                }
            }

            public void Draw(Func<Vector2, float> sdf, Color fill) => Draw(sdf, fill, Color.clear, 0f);

            public void Erase(Func<Vector2, float> sdf)
            {
                for (int y = 0; y < _res; y++)
                {
                    for (int x = 0; x < _res; x++)
                    {
                        var p = new Vector2((x + 0.5f) / IconSupersample, (y + 0.5f) / IconSupersample);
                        float d = sdf(p);
                        if (d > 1.5f) continue;
                        float a = Mathf.Clamp01(0.5f - d * IconSupersample);
                        if (a <= 0f) continue;
                        int idx = y * _res + x;
                        float keep = 1f - a;
                        _r[idx] *= keep;
                        _g[idx] *= keep;
                        _b[idx] *= keep;
                        _a[idx] *= keep;
                    }
                }
            }

            private void Blend(int x, int y, Color c, float a)
            {
                int idx = y * _res + x;
                float ia = 1f - a;
                _r[idx] = c.r * a + _r[idx] * ia;
                _g[idx] = c.g * a + _g[idx] * ia;
                _b[idx] = c.b * a + _b[idx] * ia;
                _a[idx] = a + _a[idx] * ia;
            }

            /// <summary>Box-filters the 2x supersampled premultiplied buffer down to a 64x64 RGBA32 texture.</summary>
            public Texture2D ToTexture()
            {
                var pixels = new Color32[IconSize * IconSize];
                float inv = 1f / (IconSupersample * IconSupersample);

                for (int y = 0; y < IconSize; y++)
                {
                    int outRow = (IconSize - 1 - y) * IconSize; // authoring space is y-down
                    for (int x = 0; x < IconSize; x++)
                    {
                        float r = 0f, g = 0f, b = 0f, a = 0f;
                        for (int sy = 0; sy < IconSupersample; sy++)
                        {
                            for (int sx = 0; sx < IconSupersample; sx++)
                            {
                                int idx = (y * IconSupersample + sy) * _res + (x * IconSupersample + sx);
                                r += _r[idx];
                                g += _g[idx];
                                b += _b[idx];
                                a += _a[idx];
                            }
                        }

                        r *= inv;
                        g *= inv;
                        b *= inv;
                        a *= inv;

                        Color c = a > 0.0001f
                            ? new Color(r / a, g / a, b / a, a)
                            : new Color(1f, 1f, 1f, 0f);
                        pixels[outRow + x] = c;
                    }
                }

                var texture = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false)
                {
                    name = "IconBake",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                texture.SetPixels32(pixels);
                texture.Apply(false, false);
                return texture;
            }
        }

        // ---------------------------------------------------------------------------------------
        // 7. SDF primitives (logical 64x64 icon space, y-down)
        // ---------------------------------------------------------------------------------------

        private static float SdRoundBox(Vector2 p, Vector2 center, Vector2 half, float radius)
        {
            Vector2 q = p - center;
            q.x = Mathf.Abs(q.x) - (half.x - radius);
            q.y = Mathf.Abs(q.y) - (half.y - radius);
            float outside = Mathf.Sqrt(Mathf.Max(q.x, 0f) * Mathf.Max(q.x, 0f) + Mathf.Max(q.y, 0f) * Mathf.Max(q.y, 0f));
            return outside + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        private static float SdCircle(Vector2 p, Vector2 center, float radius) => (p - center).magnitude - radius;

        private static float SdEllipse(Vector2 p, Vector2 center, Vector2 radii)
        {
            Vector2 q = p - center;
            float k = Mathf.Sqrt(q.x * q.x / (radii.x * radii.x) + q.y * q.y / (radii.y * radii.y));
            return (k - 1f) * Mathf.Min(radii.x, radii.y);
        }

        private static float SdCapsule(Vector2 p, Vector2 a, Vector2 b, float radius)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude - radius;
        }

        private static float SdPolygon(Vector2 p, Vector2[] v)
        {
            float d = float.MaxValue;
            float s = 1f;
            int n = v.Length;
            for (int i = 0, j = n - 1; i < n; j = i, i++)
            {
                Vector2 e = v[j] - v[i];
                Vector2 w = p - v[i];
                Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Mathf.Max(0.0001f, Vector2.Dot(e, e)));
                d = Mathf.Min(d, Vector2.Dot(b, b));

                bool c1 = p.y >= v[i].y;
                bool c2 = p.y < v[j].y;
                bool c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }

            return s * Mathf.Sqrt(d);
        }

        private static float SdHeart(Vector2 p)
        {
            p.x = Mathf.Abs(p.x);
            if (p.y + p.x > 1f)
            {
                Vector2 q = p - new Vector2(0.25f, 0.75f);
                return Mathf.Sqrt(q.x * q.x + q.y * q.y) - 0.35355339f;
            }

            Vector2 a = p - new Vector2(0f, 1f);
            Vector2 b = p - new Vector2(0.5f, 0.5f) * Mathf.Max(p.x + p.y, 0f);
            float d = Mathf.Sqrt(Mathf.Min(a.x * a.x + a.y * a.y, b.x * b.x + b.y * b.y));
            return d * Mathf.Sign(p.x - p.y);
        }

        private static Func<Vector2, float> Circle(Vector2 c, float r) => p => SdCircle(p, c, r);

        private static Func<Vector2, float> Ellipse(Vector2 c, Vector2 radii) => p => SdEllipse(p, c, radii);

        private static Func<Vector2, float> Box(Vector2 c, Vector2 half, float radius) => p => SdRoundBox(p, c, half, radius);

        private static Func<Vector2, float> RotBox(Vector2 c, Vector2 half, float radius, float rotDeg)
        {
            Quaternion inv = Quaternion.Inverse(Quaternion.Euler(0f, 0f, rotDeg));
            return p =>
            {
                Vector2 q = inv * (p - c);
                return SdRoundBox(q, Vector2.zero, half, radius);
            };
        }

        private static Func<Vector2, float> Capsule(Vector2 a, Vector2 b, float r) => p => SdCapsule(p, a, b, r);

        private static Func<Vector2, float> Poly(params Vector2[] pts) => p => SdPolygon(p, pts);

        /// <summary>Polygon inflated by <paramref name="radius"/>: soft, rounded convex corners.</summary>
        private static Func<Vector2, float> RoundPoly(float radius, params Vector2[] pts) => p => SdPolygon(p, pts) - radius;

        private static Func<Vector2, float> Polyline(float radius, params Vector2[] pts)
        {
            return p =>
            {
                float d = float.MaxValue;
                for (int i = 0; i + 1 < pts.Length; i++) d = Mathf.Min(d, SdCapsule(p, pts[i], pts[i + 1], radius));
                return d;
            };
        }

        private static Func<Vector2, float> Ring(Vector2 c, float radius, float halfWidth) =>
            p => Mathf.Abs((p - c).magnitude - radius) - halfWidth;

        private static Func<Vector2, float> Heart(Vector2 c, float width)
        {
            float s = width / 1.208f;
            return p =>
            {
                Vector2 q = (p - c) / s;
                q.y += 0.552f;
                return SdHeart(q) * s;
            };
        }

        private static Func<Vector2, float> Star(Vector2 c, float outerR, float innerR, int points, float rotDeg)
        {
            var pts = new Vector2[points * 2];
            for (int i = 0; i < pts.Length; i++)
            {
                float r = (i % 2 == 0) ? outerR : innerR;
                float a = (rotDeg + i * 180f / points) * Mathf.Deg2Rad;
                pts[i] = new Vector2(c.x + Mathf.Cos(a) * r, c.y + Mathf.Sin(a) * r);
            }

            return Poly(pts);
        }

        private static Func<Vector2, float> Union(params Func<Vector2, float>[] shapes)
        {
            return p =>
            {
                float d = float.MaxValue;
                for (int i = 0; i < shapes.Length; i++) d = Mathf.Min(d, shapes[i](p));
                return d;
            };
        }

        private static Func<Vector2, float> Intersect(Func<Vector2, float> a, Func<Vector2, float> b) => p => Mathf.Max(a(p), b(p));
    }
}
