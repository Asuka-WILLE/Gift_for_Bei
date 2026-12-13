using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TuanTuanTown.GridBuilding;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TuanTuanTown.Editor
{
    /// <summary>
    /// Imports all Pack1 FBXs + 64-swatch T_Pack1_Palette.png from ../UnityExport/Pack1,
    /// configures shared GPU-Instanced URP SoftToon materials, builds Prefabs + data-driven
    /// ScriptableObject catalogs, and calibrates exact road/building orientations from mesh geometry.
    /// </summary>
    public static class S4AssetImporter
    {
        public const string ArtRoot = "Assets/_Project/Art";
        public const string PaletteTexPath = "Assets/_Project/Art/Pack1/Textures/T_Pack1_Palette.png";
        public const string PaletteMatPath = "Assets/_Project/Art/Pack1/Materials/M_Pack1_Palette.mat";
        public const string WindowGlowMatPath = "Assets/_Project/Art/Pack1/Materials/M_Pack1_WindowGlow.mat";
        public const string FairyGlowMatPath = "Assets/_Project/Art/Pack1/Materials/M_Pack1_FairyGlow.mat";

        public const string GhostMatPath = "Assets/_Project/Art/Environment/M_GridPreview_Ghost.mat";
        public const string FootprintMatPath = "Assets/_Project/Art/Environment/M_GridPreview_Footprint.mat";
        public const string MeadowS4MatPath = "Assets/_Project/Art/Environment/M_Stylized_Meadow_S4.mat";
        public const string FenceMatPath = "Assets/_Project/Art/Environment/M_Construction_Fence.mat";

        public const string PrefabRoot = "Assets/_Project/Prefabs";
        public const string SoRoot = "Assets/_Project/ScriptableObjects/Pack1";
        public const string MasterCatalogPath = "Assets/_Project/ScriptableObjects/Pack1/GridBuildingCatalog_Pack1.asset";
        public const string ConfigAssetPath = "Assets/_Project/ScriptableObjects/Pack1/GridBuildingConfig_S4.asset";

        [MenuItem("TuanTuanTown/S4/1. Import Pack1 Assets & Build Catalog", false, 50)]
        public static void ImportAllAndBuildCatalog()
        {
            Debug.Log("[S4AssetImporter] Starting Pack1 (FBX + Palette) import & catalog generation...");

            int copiedCount = CopyUnityExportPack1();
            Debug.Log($"[S4AssetImporter] Synced files from UnityExport/Pack1 (updated={copiedCount})");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            ConfigurePaletteTexture();
            var paletteMat = CreateOrUpdatePaletteMaterial();
            var windowGlowMat = CreateOrUpdateGlowMaterial(
                WindowGlowMatPath,
                new Color(1.00f, 0.90f, 0.56f, 1f),
                new Color(1.00f, 0.84f, 0.42f, 1f),
                1.65f);
            var fairyGlowMat = CreateOrUpdateGlowMaterial(
                FairyGlowMatPath,
                new Color(0.72f, 0.99f, 0.88f, 1f),
                new Color(0.56f, 0.98f, 0.84f, 1f),
                1.75f);
            var ghostMat = CreateOrUpdatePreviewMaterial(GhostMatPath);
            var footprintMat = CreateOrUpdatePreviewMaterial(FootprintMatPath);
            var meadowS4Mat = CreateOrUpdateMeadowS4Material();
            var fenceMat = CreateOrUpdateFenceMaterial();

            AssetDatabase.SaveAssets();

            int configuredFbx = ConfigureAllPack1FbxImporters(paletteMat, windowGlowMat, fairyGlowMat);
            Debug.Log($"[S4AssetImporter] Configured {configuredFbx} FBX ModelImporters.");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var cfg = CreateOrUpdateConfig(ghostMat, footprintMat, paletteMat, fenceMat);
            CalibrateOrientationsFromImportedMeshes(cfg);

            var catalog = CreateOrUpdateMasterCatalog(cfg, paletteMat, windowGlowMat, fairyGlowMat);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[S4AssetImporter] Done! Buildings={catalog.buildings.Count}, RoadStyles={catalog.roadStyles.Count}, Decors={catalog.decorations.Count}, Accessories={catalog.accessories.Count}");
        }

        public static void ImportAllFromBatchMode()
        {
            ImportAllAndBuildCatalog();
        }

        private static int CopyUnityExportPack1()
        {
            string exportRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "UnityExport", "Pack1"));
            if (!Directory.Exists(exportRoot))
            {
                Debug.LogError($"[S4AssetImporter] Missing source folder: {exportRoot}");
                return 0;
            }

            int updated = 0;

            // 1. Copy T_Pack1_Palette.png
            string srcPal = Path.Combine(exportRoot, "Textures", "T_Pack1_Palette.png");
            string dstPal = ToFullAssetPath(PaletteTexPath);
            if (CopyIfChanged(srcPal, dstPal)) updated++;

            // 2. Copy 80 Buildings -> Assets/_Project/Art/Buildings/
            updated += CopyFolderFbx(Path.Combine(exportRoot, "Buildings"), $"{ArtRoot}/Buildings");

            // 3. Copy 51 Roads + 50 Env props -> Assets/_Project/Art/Environment/<Cat>/
            string[] envCats = { "Roads", "Lamps", "Greenery", "Flowers", "StreetProps", "Terrain" };
            foreach (string cat in envCats)
            {
                updated += CopyFolderFbx(Path.Combine(exportRoot, "Environment", cat), $"{ArtRoot}/Environment/{cat}");
            }

            // 4. Copy 23 Accessories -> Assets/_Project/Art/Characters/Tuanzi/Accessories/
            updated += CopyFolderFbx(Path.Combine(exportRoot, "Accessories"), $"{ArtRoot}/Characters/Tuanzi/Accessories");

            // 5. Copy 20 Animals (6 Birds + 6 Pets + 8 Farm & Biome Animals) -> Assets/_Project/Art/Animals/
            updated += CopyFolderFbx(Path.Combine(exportRoot, "Animals"), $"{ArtRoot}/Animals");

            return updated;
        }

        private static int CopyFolderFbx(string srcDir, string dstAssetDir)
        {
            if (!Directory.Exists(srcDir)) return 0;
            string dstFullDir = ToFullAssetPath(dstAssetDir);
            Directory.CreateDirectory(dstFullDir);

            int count = 0;
            foreach (string srcFile in Directory.GetFiles(srcDir, "*.fbx"))
            {
                string dstFile = Path.Combine(dstFullDir, Path.GetFileName(srcFile));
                if (CopyIfChanged(srcFile, dstFile)) count++;
            }
            return count;
        }

        private static bool CopyIfChanged(string src, string dst)
        {
            if (!File.Exists(src)) return false;
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            if (File.Exists(dst))
            {
                var si = new FileInfo(src);
                var di = new FileInfo(dst);
                if (si.Length == di.Length && si.LastWriteTimeUtc <= di.LastWriteTimeUtc)
                {
                    return false;
                }
            }
            File.Copy(src, dst, overwrite: true);
            return true;
        }

        private static void ConfigurePaletteTexture()
        {
            var importer = AssetImporter.GetAtPath(PaletteTexPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"[S4AssetImporter] TextureImporter missing at {PaletteTexPath}");
                return;
            }

            bool dirty = false;
            if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; dirty = true; }
            if (!importer.sRGBTexture) { importer.sRGBTexture = true; dirty = true; }
            if (importer.alphaIsTransparency) { importer.alphaIsTransparency = false; dirty = true; }
            if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
            if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; dirty = true; }
            if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; dirty = true; }
            if (importer.anisoLevel != 4) { importer.anisoLevel = 4; dirty = true; }
            if (importer.textureCompression != TextureImporterCompression.CompressedHQ)
            {
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                dirty = true;
            }

            if (dirty) importer.SaveAndReimport();
        }

        private static Material CreateOrUpdatePaletteMaterial()
        {
            var sh = Shader.Find("TuanTuanTown/SoftToonLit") ?? Shader.Find("Universal Render Pipeline/Lit");
            var mat = LoadOrCreateMaterial(PaletteMatPath, sh);
            mat.SetFloat("_InlaidBase", 1f);
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PaletteTexPath));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_ShadowColor", new Color(0.80f, 0.84f, 0.91f, 1f));
            mat.SetFloat("_ShadowThreshold", 0.12f);
            mat.SetFloat("_ShadowFeather", 0.36f);
            mat.SetFloat("_ShadowReceiveStrength", 0.38f);
            mat.SetColor("_RimColor", new Color(1.0f, 0.99f, 0.97f, 1f));
            mat.SetFloat("_RimPower", 3.3f);
            mat.SetFloat("_RimIntensity", 0.14f);
            mat.SetFloat("_SpecPower", 20f);
            mat.SetFloat("_SpecIntensity", 0.045f);
            mat.SetFloat("_AmbientLift", 0.10f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateGlowMaterial(string path, Color baseCol, Color emissiveCol, float strength)
        {
            var sh = Shader.Find("TuanTuanTown/SoftToonGlow") ?? Shader.Find("Universal Render Pipeline/Lit");
            var mat = LoadOrCreateMaterial(path, sh);
            mat.SetColor("_BaseColor", baseCol);
            mat.SetColor("_EmissionColor", emissiveCol);
            mat.SetFloat("_EmissionStrength", strength);
            mat.SetColor("_RimColor", new Color(1.0f, 0.99f, 0.94f, 1f));
            mat.SetFloat("_RimIntensity", 0.25f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdatePreviewMaterial(string path)
        {
            var sh = Shader.Find("TuanTuanTown/GridPreviewOverlay") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var mat = LoadOrCreateMaterial(path, sh);
            mat.SetColor("_BaseColor", new Color(0.20f, 0.94f, 0.56f, 0.48f));
            mat.SetColor("_RimColor", new Color(0.68f, 1.0f, 0.80f, 0.95f));
            mat.SetFloat("_RimPower", 2.0f);
            mat.SetFloat("_PulseSpeed", 3.2f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateMeadowS4Material()
        {
            var sh = Shader.Find("TuanTuanTown/MeadowGridS4") ?? Shader.Find("TuanTuanTown/StylizedGround");
            var mat = LoadOrCreateMaterial(MeadowS4MatPath, sh);
            mat.SetColor("_GrassColorA", new Color(0.62f, 0.80f, 0.38f, 1f));
            mat.SetColor("_GrassColorB", new Color(0.44f, 0.67f, 0.34f, 1f));
            mat.SetColor("_OuterMeadowTint", new Color(0.50f, 0.74f, 0.46f, 1f));
            mat.SetColor("_PrimaryGridColor", new Color(0.98f, 1.0f, 0.96f, 1f));
            mat.SetFloat("_PrimaryGridOpacity", 0.22f);
            mat.SetColor("_SubGridColor", new Color(0.94f, 0.99f, 0.92f, 1f));
            mat.SetFloat("_SubGridOpacity", 0.08f);
            mat.SetColor("_BorderColor", new Color(1.0f, 0.94f, 0.58f, 1f));
            mat.SetFloat("_PlayableHalfExtent", 28.0f);
            mat.SetFloat("_GridVisible", 0.0f);
            mat.SetVector("_CursorWorldPos", Vector4.zero);
            mat.SetFloat("_GridFadeRadius", 8.5f);
            mat.SetColor("_ShadowColor", new Color(0.36f, 0.52f, 0.46f, 1f));
            mat.SetFloat("_ShadowStrength", 0.60f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateFenceMaterial()
        {
            var sh = Shader.Find("TuanTuanTown/SoftToonLit") ?? Shader.Find("Universal Render Pipeline/Lit");
            var mat = LoadOrCreateMaterial(FenceMatPath, sh);
            mat.SetColor("_BaseColor", new Color(0.86f, 0.64f, 0.36f, 1f));
            mat.SetColor("_ShadowColor", new Color(0.68f, 0.50f, 0.34f, 1f));
            mat.SetFloat("_ShadowThreshold", 0.08f);
            mat.SetFloat("_ShadowFeather", 0.30f);
            mat.SetFloat("_AmbientLift", 0.14f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static int ConfigureAllPack1FbxImporters(Material paletteMat, Material windowGlowMat, Material fairyGlowMat)
        {
            var fbxFolders = new[]
            {
                $"{ArtRoot}/Buildings",
                $"{ArtRoot}/Environment/Roads",
                $"{ArtRoot}/Environment/Lamps",
                $"{ArtRoot}/Environment/Greenery",
                $"{ArtRoot}/Environment/Flowers",
                $"{ArtRoot}/Environment/StreetProps",
                $"{ArtRoot}/Environment/Terrain",
                $"{ArtRoot}/Animals",
                $"{ArtRoot}/Characters/Tuanzi/Accessories"
            };

            var calibrationReadable = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "E_Road_WarmBrick_End",
                "E_Road_WarmBrick_Corner",
                "E_Road_WarmBrick_T",
                "E_Road_WarmBrick_Straight",
                "B_TownPlaza_Lv1_A",
                "B_MushroomCottage_Lv1_A"
            };

            string[] guids = AssetDatabase.FindAssets("t:Model", fbxFolders);
            int count = 0;

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                    if (importer == null) continue;

                    string stem = Path.GetFileNameWithoutExtension(path);
                    bool needReadable = calibrationReadable.Contains(stem);

                    importer.globalScale = 1.0f;
                    importer.useFileScale = true;
                    importer.importAnimation = false;
                    importer.animationType = ModelImporterAnimationType.None;
                    importer.importBlendShapes = false;
                    importer.importCameras = false;
                    importer.importLights = false;
                    importer.addCollider = false;
                    importer.isReadable = needReadable;
                    importer.importNormals = ModelImporterNormals.Import;
                    importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;

                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "M_Pack1_Palette"), paletteMat);
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "M_Pack1_WindowGlow"), windowGlowMat);
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "M_Pack1_FairyGlow"), fairyGlowMat);

                    EditorUtility.SetDirty(importer);
                    importer.SaveAndReimport();
                    count++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            return count;
        }

        private static GridBuildingConfigSO CreateOrUpdateConfig(Material ghostMat, Material footprintMat, Material paletteMat, Material fenceMat)
        {
            EnsureFolderForAsset(ConfigAssetPath);
            var cfg = AssetDatabase.LoadAssetAtPath<GridBuildingConfigSO>(ConfigAssetPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<GridBuildingConfigSO>();
                AssetDatabase.CreateAsset(cfg, ConfigAssetPath);
            }

            cfg.primaryGridWidth = 28;
            cfg.primaryGridHeight = 28;
            cfg.gridOrigin = new Vector3(-28f, 0f, -28f);
            cfg.previewGhostMaterial = ghostMat;
            cfg.footprintQuadMaterial = footprintMat;
            cfg.sharedPaletteMaterial = paletteMat;
            cfg.constructionFenceMaterial = fenceMat;
            cfg.constructionDurationScale = 1.0f;
            cfg.buildBounceDuration = 0.44f;
            cfg.buildBounceOvershoot = 1.15f;
            cfg.walkableAreaCost = 2.8f;
            cfg.roadAreaCost = 1.0f;
            cfg.navVoxelSize = 0.14f;
            cfg.navTileSize = 48;

            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        /// <summary>
        /// Inspects actual vertex extents of imported road meshes (edge strips outside +-0.90m)
        /// so RoadAutoTiler's base masks are geometrically verified against Unity's FBX axis conversion!
        /// </summary>
        private static void CalibrateOrientationsFromImportedMeshes(GridBuildingConfigSO cfg)
        {
            cfg.endBaseMask = (int)DetectRoadArmMask($"{ArtRoot}/Environment/Roads/E_Road_WarmBrick_End.fbx");
            cfg.straightBaseMask = (int)DetectRoadArmMask($"{ArtRoot}/Environment/Roads/E_Road_WarmBrick_Straight.fbx");
            cfg.cornerBaseMask = (int)DetectRoadArmMask($"{ArtRoot}/Environment/Roads/E_Road_WarmBrick_Corner.fbx");
            cfg.tBaseMask = (int)DetectRoadArmMask($"{ArtRoot}/Environment/Roads/E_Road_WarmBrick_T.fbx");

            Debug.Log($"[S4AssetImporter] Calibrated Road Masks -> End={(RoadNeighborMask)cfg.endBaseMask}, Straight={(RoadNeighborMask)cfg.straightBaseMask}, Corner={(RoadNeighborMask)cfg.cornerBaseMask}, T={(RoadNeighborMask)cfg.tBaseMask}");
            EditorUtility.SetDirty(cfg);
        }

        private static RoadNeighborMask DetectRoadArmMask(string fbxPath)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (go == null) return RoadNeighborMask.North;

            // Check brick pavers (y > 0.06 in Unity, |coord| > 0.85) across N(+Z), E(+X), S(-Z), W(-X)
            int nCount = 0, eCount = 0, sCount = 0, wCount = 0;
            var filters = go.GetComponentsInChildren<MeshFilter>(true);
            foreach (var mf in filters)
            {
                var mesh = mf.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                var verts = mesh.vertices;
                Matrix4x4 m = mf.transform.localToWorldMatrix;
                for (int i = 0; i < verts.Length; i++)
                {
                    Vector3 wp = m.MultiplyPoint3x4(verts[i]);
                    // Road pavers sit above the grass base (y > 0.06m) and extend to +-0.96m ONLY on open arm edges!
                    // Curbs also sit at ~0.87m on closed edges, whereas open arm bricks reach >= 0.94m on the arm edge!
                    //Wait: WarmBrick curb stubs on open sides go to +-0.99m ONLY near corners |x| > 0.75, while bricks cover center |x| < 0.65 up to +-0.96m!
                    if (wp.y > 0.055f)
                    {
                        if (wp.z > 0.90f && Mathf.Abs(wp.x) < 0.58f) nCount++;
                        if (wp.z < -0.90f && Mathf.Abs(wp.x) < 0.58f) sCount++;
                        if (wp.x > 0.90f && Mathf.Abs(wp.z) < 0.58f) eCount++;
                        if (wp.x < -0.90f && Mathf.Abs(wp.z) < 0.58f) wCount++;
                    }
                }
            }

            RoadNeighborMask mask = RoadNeighborMask.None;
            if (nCount > 0) mask |= RoadNeighborMask.North;
            if (eCount > 0) mask |= RoadNeighborMask.East;
            if (sCount > 0) mask |= RoadNeighborMask.South;
            if (wCount > 0) mask |= RoadNeighborMask.West;
            Debug.Log($"[S4AssetImporter] RoadArmProbe '{Path.GetFileNameWithoutExtension(fbxPath)}': N={nCount}, E={eCount}, S={sCount}, W={wCount} -> {mask}");
            return mask != RoadNeighborMask.None ? mask : RoadNeighborMask.North;
        }

        internal static float DetectBuildingFrontYawOffset()
        {
            // B_TownPlaza_Lv1_A has front stairs extending further on its front side (-Y in Blender).
            // Check min/max Z of vertices in B_TownPlaza_Lv1_A!
            var go = AssetDatabase.LoadAssetAtPath<GameObject>($"{ArtRoot}/Buildings/B_TownPlaza_Lv1_A.fbx");
            if (go == null) return 180f;

            float minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = mf.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                var verts = mesh.vertices;
                Matrix4x4 m = mf.transform.localToWorldMatrix;
                for (int i = 0; i < verts.Length; i++)
                {
                    Vector3 wp = m.MultiplyPoint3x4(verts[i]);
                    if (wp.z < minZ) minZ = wp.z;
                    if (wp.z > maxZ) maxZ = wp.z;
                }
            }
            // Terrace is centered at 0 ([-3.85..+3.85]), stairs extend to -3.93 on front!
            // If maxZ > |minZ|, front is on +Z, so 180 deg rotates front to -Z (facing camera!).
            float yaw = Mathf.Abs(maxZ) >= Mathf.Abs(minZ) ? 180f : 0f;
            Debug.Log($"[S4AssetImporter] BuildingFrontProbe B_TownPlaza_Lv1_A: minZ={minZ:F3}, maxZ={maxZ:F3} -> meshYawOffset={yaw:F0} deg");
            return yaw;
        }

        private static GridBuildingCatalogSO CreateOrUpdateMasterCatalog(
            GridBuildingConfigSO cfg,
            Material paletteMat,
            Material windowGlowMat,
            Material fairyGlowMat)
        {
            EnsureFolderForAsset(MasterCatalogPath);
            var catalog = AssetDatabase.LoadAssetAtPath<GridBuildingCatalogSO>(MasterCatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<GridBuildingCatalogSO>();
                AssetDatabase.CreateAsset(catalog, MasterCatalogPath);
            }

            catalog.config = cfg;
            float buildingYawOffset = DetectBuildingFrontYawOffset();

            // 1. Buildings (5 families x 4 levels x 4 variants = 80 Prefabs)
            catalog.buildings.Clear();
            var buildingSpecs = new (string id, string cnName, BuildingCategory cat, int w, int h, float estH, Vector3 dropOff, string[] varNames)[]
            {
                ("B_MushroomCottage", "蘑菇小木屋", BuildingCategory.Residence, 3, 3, 5.2f, new Vector3(0f, 0f, -3.6f),
                    new[] { "经典红菇", "琥珀斜屋", "仙境青伞", "浆果双塔" }),
                ("B_LumberCamp", "伐木营地", BuildingCategory.Gathering, 3, 3, 4.8f, new Vector3(0f, 0f, -3.6f),
                    new[] { "焦糖木坊", "森林松屋", "水车木坊", "暖杏工坊" }),
                ("B_WheatFarm", "麦田农场", BuildingCategory.Gathering, 4, 4, 5.5f, new Vector3(0f, 0f, -4.6f),
                    new[] { "红谷仓风车", "向日葵石仓", "溪桥薰衣草", "南瓜收获庄园" }),
                ("B_CozyBakery", "温馨面包房", BuildingCategory.Workshop, 3, 3, 5.2f, new Vector3(0f, 0f, -3.6f),
                    new[] { "可颂焦糖店", "莓果纸杯屋", "薄荷蝴蝶饼", "砖窑长棍坊" }),
                ("B_TownPlaza", "镇长广场", BuildingCategory.CoreManagement, 4, 4, 6.4f, new Vector3(0f, 0f, -4.6f),
                    new[] { "草莓金钟亭", "天蓝钟楼亭", "翡翠喷泉亭", "樱花庆典亭" }),
            };

            foreach (var bs in buildingSpecs)
            {
                string soPath = $"{SoRoot}/Buildings/BuildingDef_{bs.id}.asset";
                EnsureFolderForAsset(soPath);
                var def = AssetDatabase.LoadAssetAtPath<BuildingDefinitionSO>(soPath);
                if (def == null)
                {
                    def = ScriptableObject.CreateInstance<BuildingDefinitionSO>();
                    AssetDatabase.CreateAsset(def, soPath);
                }

                def.buildingId = bs.id;
                def.displayName = bs.cnName;
                def.category = bs.cat;
                def.unlockStar = 1;
                def.primaryFootprint = new Vector2Int(bs.w, bs.h);
                def.visualHeightEstimate = bs.estH;
                def.navObstacleMargin = 0.34f;
                def.dropZoneLocalOffset = bs.dropOff;
                def.dropZoneRadius = 1.25f;
                def.meshYawOffset = buildingYawOffset;
                def.levels = new BuildingLevelEntry[4];

                for (int lv = 1; lv <= 4; lv++)
                {
                    var lvEntry = new BuildingLevelEntry
                    {
                        level = lv,
                        buildDurationSeconds = 0.9f + lv * 0.25f,
                        woodCost = 10 * lv,
                        stoneCost = 5 * lv,
                        variants = new BuildingVariantEntry[4]
                    };

                    for (int v = 0; v < 4; v++)
                    {
                        char vChar = (char)('A' + v);
                        string fbxName = $"{bs.id}_Lv{lv}_{vChar}";
                        string fbxPath = $"{ArtRoot}/Buildings/{fbxName}.fbx";
                        string prefabPath = $"{PrefabRoot}/Buildings/{bs.id}/{fbxName}.prefab";
                        GameObject prefab = CreateOrUpdateModelPrefab(fbxPath, prefabPath, paletteMat, windowGlowMat, fairyGlowMat);

                        lvEntry.variants[v] = new BuildingVariantEntry
                        {
                            variant = (BuildingVariant)v,
                            variantDisplayName = bs.varNames[v],
                            prefab = prefab
                        };
                    }
                    def.levels[lv - 1] = lvEntry;
                }

                EditorUtility.SetDirty(def);
                catalog.buildings.Add(def);
            }

            // 2. Grass Tile + 10 Road Styles (51 Prefabs)
            catalog.grassTile2mPrefab = CreateOrUpdateModelPrefab(
                $"{ArtRoot}/Environment/Roads/E_GrassTile_2m.fbx",
                $"{PrefabRoot}/Environment/Roads/E_GrassTile_2m.prefab",
                paletteMat, windowGlowMat, fairyGlowMat);

            catalog.roadStyles.Clear();
            var roadSpecs = new (string id, string cn, float bonus)[]
            {
                ("Cobble",        "圆润鹅卵石", 0.25f),
                ("WarmBrick",     "暖红砖小道", 0.30f),
                ("Boardwalk",     "蜜糖木栈道", 0.25f),
                ("SteppingStone", "草地汀步石", 0.20f),
                ("CreamPlaza",    "奶油广场砖", 0.40f),
                ("PebbleMosaic",  "糖果彩石花", 0.35f),
                ("MossyForest",   "苔藓林间路", 0.20f),
                ("CandyChecker",  "薄荷棋盘格", 0.35f),
                ("FloralBorder",  "花边石板路", 0.30f),
                ("Sandstone",     "暖金砂岩路", 0.35f),
            };

            foreach (var rs in roadSpecs)
            {
                string soPath = $"{SoRoot}/Roads/RoadStyle_{rs.id}.asset";
                EnsureFolderForAsset(soPath);
                var def = AssetDatabase.LoadAssetAtPath<RoadStyleDefinitionSO>(soPath);
                if (def == null)
                {
                    def = ScriptableObject.CreateInstance<RoadStyleDefinitionSO>();
                    AssetDatabase.CreateAsset(def, soPath);
                }

                def.styleId = rs.id;
                def.displayName = rs.cn;
                def.speedBonusRatio = rs.bonus;
                def.straightPrefab = CreateRoadPrefab(rs.id, "Straight", paletteMat, windowGlowMat, fairyGlowMat);
                def.cornerPrefab = CreateRoadPrefab(rs.id, "Corner", paletteMat, windowGlowMat, fairyGlowMat);
                def.tPrefab = CreateRoadPrefab(rs.id, "T", paletteMat, windowGlowMat, fairyGlowMat);
                def.crossPrefab = CreateRoadPrefab(rs.id, "Cross", paletteMat, windowGlowMat, fairyGlowMat);
                def.endPrefab = CreateRoadPrefab(rs.id, "End", paletteMat, windowGlowMat, fairyGlowMat);

                EditorUtility.SetDirty(def);
                catalog.roadStyles.Add(def);
            }

            // 3. 54 Environment Decorations + 20 Town Animals (Lamps / Greenery / Flowers / StreetProps / Terrain / Animals)
            catalog.decorations.Clear();
            var decorSpecs = BuildDecorSpecs(buildingYawOffset);
            foreach (var ds in decorSpecs)
            {
                string folder = ds.cat.ToString();
                string fbxPath = ds.cat == DecorCategory.Animals
                    ? $"{ArtRoot}/Animals/{ds.id}.fbx"
                    : $"{ArtRoot}/Environment/{folder}/{ds.id}.fbx";
                string prefabPath = ds.cat == DecorCategory.Animals
                    ? $"{PrefabRoot}/Animals/{ds.id}.prefab"
                    : $"{PrefabRoot}/Environment/{folder}/{ds.id}.prefab";
                GameObject prefab = CreateOrUpdateModelPrefab(fbxPath, prefabPath, paletteMat, windowGlowMat, fairyGlowMat);

                string soPath = $"{SoRoot}/Decorations/{folder}/DecorDef_{ds.id}.asset";
                EnsureFolderForAsset(soPath);
                var def = AssetDatabase.LoadAssetAtPath<DecorDefinitionSO>(soPath);
                if (def == null)
                {
                    def = ScriptableObject.CreateInstance<DecorDefinitionSO>();
                    AssetDatabase.CreateAsset(def, soPath);
                }

                def.decorId = ds.id;
                def.displayName = ds.cn;
                def.category = ds.cat;
                def.subFootprint = ds.subSize;
                def.snapToPrimaryGrid = ds.snapPrimary;
                def.allowOverRoad = ds.overRoad;
                def.blocksNavigation = ds.blocksNav;
                def.navBlockSize = ds.navSize;
                def.meshYawOffset = ds.yawOffset;
                def.critterMotion = ds.motion;
                def.prefab = prefab;

                EditorUtility.SetDirty(def);
                catalog.decorations.Add(def);
            }

            // 4. 23 Accessories (Prefabs + Catalog for S5 readiness)
            catalog.accessories.Clear();
            foreach (var acc in BuildAccessorySpecs())
            {
                string fbxPath = $"{ArtRoot}/Characters/Tuanzi/Accessories/{acc.id}.fbx";
                string prefabPath = $"{PrefabRoot}/Accessories/{acc.id}.prefab";
                GameObject prefab = CreateOrUpdateModelPrefab(fbxPath, prefabPath, paletteMat, windowGlowMat, fairyGlowMat);
                catalog.accessories.Add(new AccessoryEntry
                {
                    accessoryId = acc.id,
                    displayName = acc.cn,
                    roleName = acc.role,
                    socketType = acc.socket,
                    prefab = prefab
                });
            }

            // 5. 12 Cozy Non-Road Terrain Ground Materials (Single-Draw-Call URP Shader)
            catalog.groundMaterials.Clear();
            foreach (var gm in BuildGroundMaterialSpecs())
            {
                catalog.groundMaterials.Add(new GroundMaterialEntry
                {
                    shaderIndex = gm.index,
                    groundId = gm.id,
                    displayName = gm.cn,
                    swatchColor = gm.swatch
                });
            }

            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static GameObject CreateRoadPrefab(string styleId, string shapeName, Material pal, Material win, Material fairy)
        {
            string fbxName = $"E_Road_{styleId}_{shapeName}";
            return CreateOrUpdateModelPrefab(
                $"{ArtRoot}/Environment/Roads/{fbxName}.fbx",
                $"{PrefabRoot}/Environment/Roads/{fbxName}.prefab",
                pal, win, fairy);
        }

        private static GameObject CreateOrUpdateModelPrefab(
            string fbxPath,
            string prefabPath,
            Material paletteMat,
            Material windowGlowMat,
            Material fairyGlowMat)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbx == null)
            {
                Debug.LogError($"[S4AssetImporter] Missing FBX at {fbxPath}");
                return null;
            }

            EnsureFolderForAsset(prefabPath);
            var root = new GameObject(Path.GetFileNameWithoutExtension(fbxPath));
            var model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            model.name = "Model";
            model.transform.SetParent(root.transform, false);

            // Guarantee 100% shared URP GPU-Instanced material assignment across all slots
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string mName = mats[i] != null ? mats[i].name : "";
                    if (mName.Contains("WindowGlow")) mats[i] = windowGlowMat;
                    else if (mName.Contains("FairyGlow")) mats[i] = fairyGlowMat;
                    else mats[i] = paletteMat;
                }
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
            }

            var saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private struct DecorSpec
        {
            public string id, cn;
            public DecorCategory cat;
            public Vector2Int subSize;
            public bool snapPrimary, overRoad, blocksNav;
            public Vector3 navSize;
            public float yawOffset;
            public CritterMotionStyle motion;
        }

        private static List<DecorSpec> BuildDecorSpecs(float frontYaw)
        {
            var list = new List<DecorSpec>();
            void Add(string id, string cn, DecorCategory cat, int sw, int sh, bool overRoad, bool blocksNav, Vector3 navSize, bool snapPri = false, CritterMotionStyle motion = CritterMotionStyle.None)
            {
                list.Add(new DecorSpec
                {
                    id = id, cn = cn, cat = cat,
                    subSize = new Vector2Int(sw, sh),
                    snapPrimary = snapPri, overRoad = overRoad, blocksNav = blocksNav,
                    navSize = navSize, yawOffset = frontYaw, motion = motion
                });
            }

            // 10 Lamps (1m sub-grid except FestivalArch 2x1 over road)
            Add("E_Lamp_IronVintage",   "复古铁艺路灯", DecorCategory.Lamps, 1, 1, false, true,  new Vector3(0.55f, 2.8f, 0.55f));
            Add("E_Lamp_MushroomGlow",  "荧光蘑菇灯",   DecorCategory.Lamps, 1, 1, false, true,  new Vector3(0.65f, 2.8f, 0.65f));
            Add("E_Lamp_DoublePlaza",   "双头广场灯",   DecorCategory.Lamps, 1, 1, false, true,  new Vector3(0.65f, 3.0f, 0.65f));
            Add("E_Lamp_WoodLantern",   "木屋挂灯柱",   DecorCategory.Lamps, 1, 1, false, true,  new Vector3(0.55f, 2.8f, 0.55f));
            Add("E_Lamp_GardenBollard", "矮石庭院灯",   DecorCategory.Lamps, 1, 1, false, true,  new Vector3(0.60f, 1.6f, 0.60f));
            Add("E_Lamp_TuanziSprout",  "团子芽球灯",   DecorCategory.Lamps, 1, 1, false, true,  new Vector3(0.60f, 2.9f, 0.60f));
            Add("E_Lamp_FestivalArch",  "庆典灯串拱门", DecorCategory.Lamps, 2, 1, true,  false, Vector3.zero, snapPri: false);
            Add("E_Lamp_FireflyJar",    "萤火虫树枝灯", DecorCategory.Lamps, 1, 1, false, true,  new Vector3(0.60f, 2.6f, 0.60f));
            Add("E_Lamp_BellVintage",   "复古铜铃灯",   DecorCategory.Lamps, 1, 1, false, true,  new Vector3(0.55f, 2.8f, 0.55f));
            Add("E_Lamp_SakuraBranch",  "樱花枝灯柱",   DecorCategory.Lamps, 1, 1, false, true,  new Vector3(0.60f, 2.8f, 0.60f));

            // 10 Greenery
            Add("E_Tree_PineTall",      "圆润松树",     DecorCategory.Greenery, 2, 2, false, true,  new Vector3(1.15f, 3.2f, 1.15f));
            Add("E_Tree_SakuraBloom",   "粉樱云朵树",   DecorCategory.Greenery, 2, 2, false, true,  new Vector3(1.15f, 3.2f, 1.15f));
            Add("E_Tree_RoundOak",      "翡翠橡树",     DecorCategory.Greenery, 2, 2, false, true,  new Vector3(1.15f, 3.2f, 1.15f));
            Add("E_Tree_AutumnMaple",   "金秋枫树",     DecorCategory.Greenery, 2, 2, false, true,  new Vector3(1.15f, 3.2f, 1.15f));
            Add("E_Tree_AppleFruit",    "红苹果果树",   DecorCategory.Greenery, 2, 2, false, true,  new Vector3(1.15f, 3.2f, 1.15f));
            Add("E_Tree_CypressSlim",   "童话修长柏",   DecorCategory.Greenery, 2, 2, false, true,  new Vector3(1.05f, 3.4f, 1.05f));
            Add("E_Tree_WeepingWillow", "垂柳绿瀑树",   DecorCategory.Greenery, 2, 2, false, true,  new Vector3(1.20f, 3.2f, 1.20f));
            Add("E_Bush_TrimmedHedge",  "修剪绿篱丛",   DecorCategory.Greenery, 2, 1, false, true,  new Vector3(1.85f, 1.4f, 0.85f));
            Add("E_Bush_BerryShrub",    "浆果圆灌木",   DecorCategory.Greenery, 1, 1, false, true,  new Vector3(0.90f, 1.4f, 0.90f));
            Add("E_Bush_FernClover",    "四叶草蕨丛",   DecorCategory.Greenery, 1, 1, false, false, Vector3.zero);

            // 10 Flowers
            Add("E_Flower_TulipBed",         "木框郁金香", DecorCategory.Flowers, 1, 1, false, true,  new Vector3(0.88f, 1.0f, 0.88f));
            Add("E_Flower_Archway",          "浪漫玫瑰拱门", DecorCategory.Flowers, 2, 1, true,  false, Vector3.zero);
            Add("E_Flower_DaisyPatch",       "野雏菊草地", DecorCategory.Flowers, 1, 1, false, false, Vector3.zero);
            Add("E_Flower_SunflowerCluster", "太阳向日葵", DecorCategory.Flowers, 1, 1, false, true,  new Vector3(0.85f, 1.7f, 0.85f));
            Add("E_Flower_LavenderRow",      "紫薰衣草坛", DecorCategory.Flowers, 2, 1, false, true,  new Vector3(1.75f, 1.0f, 0.72f));
            Add("E_Flower_RoseBush",         "爬藤玫瑰架", DecorCategory.Flowers, 2, 1, false, true,  new Vector3(1.45f, 1.6f, 0.72f));
            Add("E_Flower_WoodBox",          "街边长花槽", DecorCategory.Flowers, 2, 1, false, true,  new Vector3(1.75f, 1.0f, 0.72f));
            Add("E_Flower_StonePlanter",     "石雕大花钵", DecorCategory.Flowers, 2, 2, false, true,  new Vector3(1.35f, 1.5f, 1.35f));
            Add("E_Flower_HangingStand",     "铁艺吊篮架", DecorCategory.Flowers, 1, 1, false, true,  new Vector3(0.75f, 2.2f, 0.75f));
            Add("E_Flower_MushroomRing",     "仙女蘑菇圈", DecorCategory.Flowers, 2, 2, false, false, Vector3.zero);

            // 10 Street Props
            Add("E_Prop_ParkBench",     "木质公园长椅", DecorCategory.StreetProps, 2, 1, false, true,  new Vector3(1.78f, 1.2f, 0.65f));
            Add("E_Prop_StoneFountain", "双层石喷泉",   DecorCategory.StreetProps, 3, 3, false, true,  new Vector3(2.60f, 2.4f, 2.60f));
            Add("E_Prop_WishingWell",   "童话许愿井",   DecorCategory.StreetProps, 2, 2, false, true,  new Vector3(1.65f, 2.6f, 1.65f));
            Add("E_Prop_SwingSet",      "双人秋千架",   DecorCategory.StreetProps, 3, 2, false, true,  new Vector3(2.85f, 2.5f, 1.50f));
            Add("E_Prop_MailboxPost",   "蓝精灵信箱",   DecorCategory.StreetProps, 1, 1, false, true,  new Vector3(0.65f, 1.6f, 0.75f));
            Add("E_Prop_Signpost",      "木质指路牌",   DecorCategory.StreetProps, 1, 1, false, true,  new Vector3(0.65f, 2.4f, 0.65f));
            Add("E_Prop_WhiteFence",    "白色小栅栏",   DecorCategory.StreetProps, 2, 1, false, true,  new Vector3(1.92f, 1.1f, 0.50f));
            Add("E_Prop_GardenGazebo",  "八角茶歇凉亭", DecorCategory.StreetProps, 3, 3, false, true,  new Vector3(2.85f, 3.4f, 2.85f));
            Add("E_Prop_MarketCart",    "面包水果推车", DecorCategory.StreetProps, 2, 2, false, true,  new Vector3(1.75f, 1.5f, 1.25f));
            Add("E_Prop_CandyKiosk",    "糖果情报小摊", DecorCategory.StreetProps, 2, 2, false, true,  new Vector3(1.85f, 2.5f, 1.25f));
            Add("E_Prop_ChickenCoop",   "木质小鸡舍",   DecorCategory.StreetProps, 2, 2, false, true,  new Vector3(1.65f, 1.6f, 1.65f));
            Add("E_Prop_PetHouse",      "暖心宠物小屋", DecorCategory.StreetProps, 2, 2, false, true,  new Vector3(1.45f, 1.3f, 1.35f));
            Add("E_Prop_BirdhousePost", "花园小鸟屋",   DecorCategory.StreetProps, 1, 1, false, true,  new Vector3(0.62f, 2.3f, 0.62f));
            Add("E_Prop_WaterTrough",   "牧场木水槽",   DecorCategory.StreetProps, 2, 1, false, true,  new Vector3(1.70f, 0.9f, 0.78f));

            // 10 Terrain Features
            Add("E_Terrain_BoulderCluster", "圆石堆簇",     DecorCategory.Terrain, 2, 2, false, true,  new Vector3(1.80f, 1.9f, 1.80f));
            Add("E_Terrain_MossyRock",      "青苔巨岩",     DecorCategory.Terrain, 2, 2, false, true,  new Vector3(1.85f, 2.0f, 1.85f));
            Add("E_Terrain_CrystalOre",     "幻彩晶石矿脉", DecorCategory.Terrain, 2, 2, false, true,  new Vector3(1.85f, 2.2f, 1.85f));
            Add("E_Terrain_HollowLog",      "苔藓空心树桩", DecorCategory.Terrain, 3, 2, false, true,  new Vector3(2.35f, 1.2f, 1.15f));
            Add("E_Terrain_TreeStump",      "大树桩墩",     DecorCategory.Terrain, 2, 2, false, true,  new Vector3(1.30f, 1.2f, 1.30f));
            Add("E_Terrain_MushroomGrove",  "彩色野生菌群", DecorCategory.Terrain, 2, 2, false, true,  new Vector3(1.65f, 1.7f, 1.65f));
            Add("E_Terrain_LilyPond",       "睡莲小池塘",   DecorCategory.Terrain, 3, 3, false, true,  new Vector3(2.85f, 1.2f, 2.55f));
            Add("E_Terrain_BrookBridge",    "小溪木拱桥",   DecorCategory.Terrain, 3, 2, false, false, Vector3.zero);
            Add("E_Terrain_ReedGrass",      "水边芦苇香蒲", DecorCategory.Terrain, 2, 2, false, false, Vector3.zero);
            Add("E_Terrain_StoneCairn",     "叠叠河卵石塔", DecorCategory.Terrain, 2, 2, false, true,  new Vector3(1.25f, 1.8f, 1.25f));

            // 6 Birds (1m sub-grid, lively bird hop motion)
            Add("N_Bird_Sparrow",   "胖墩麻雀",     DecorCategory.Animals, 1, 1, false, false, Vector3.zero, false, CritterMotionStyle.BirdHop);
            Add("N_Bird_Robin",     "红胸知更鸟",   DecorCategory.Animals, 1, 1, false, false, Vector3.zero, false, CritterMotionStyle.BirdHop);
            Add("N_Bird_Bluebird",  "青空蓝知更",   DecorCategory.Animals, 1, 1, false, false, Vector3.zero, false, CritterMotionStyle.BirdHop);
            Add("N_Bird_WhiteDove", "奶油白鸽",     DecorCategory.Animals, 1, 1, false, false, Vector3.zero, false, CritterMotionStyle.BirdHop);
            Add("N_Bird_Parrot",    "彩虹小鹦鹉",   DecorCategory.Animals, 1, 1, false, false, Vector3.zero, false, CritterMotionStyle.BirdHop);
            Add("N_Bird_Owl",       "圆眼猫头鹰",   DecorCategory.Animals, 1, 1, false, false, Vector3.zero, false, CritterMotionStyle.BirdHop);

            // 6 Common Pets (1m sub-grid, cozy breathing + playful wiggle)
            Add("N_Pet_Corgi",      "短腿小柯基",   DecorCategory.Animals, 1, 1, false, false, Vector3.zero, false, CritterMotionStyle.PetBreatheAndWiggle);
            Add("N_Pet_Shiba",      "柴犬豆豆",     DecorCategory.Animals, 1, 1, false, false, Vector3.zero, false, CritterMotionStyle.PetBreatheAndWiggle);
            Add("N_Pet_CalicoCat",  "三花小奶猫",   DecorCategory.Animals, 1, 1, false, false, Vector3.zero, false, CritterMotionStyle.PetBreatheAndWiggle);
            Add("N_Pet_OrangeCat",  "大橘胖猫咪",   DecorCategory.Animals, 1, 1, false, false, Vector3.zero, false, CritterMotionStyle.PetBreatheAndWiggle);
            Add("N_Pet_LopBunny",   "垂耳小萌兔",   DecorCategory.Animals, 1, 1, false, false, Vector3.zero, false, CritterMotionStyle.PetBreatheAndWiggle);
            Add("N_Pet_Hamster",    "圆滚滚仓鼠",   DecorCategory.Animals, 1, 1, false, false, Vector3.zero, false, CritterMotionStyle.PetBreatheAndWiggle);

            // 8 Profession / Farm / Biome Animals
            Add("N_Farm_Hen",         "咕咕大母鸡",   DecorCategory.Animals, 1, 1, false, false, Vector3.zero, false, CritterMotionStyle.FarmGentleGraze);
            Add("N_Farm_Chick",       "毛绒小黄鸡",   DecorCategory.Animals, 1, 1, false, false, Vector3.zero, false, CritterMotionStyle.BirdHop);
            Add("N_Farm_Duck",        "嘎嘎小白鸭",   DecorCategory.Animals, 1, 1, false, false, Vector3.zero, false, CritterMotionStyle.BirdHop);
            Add("N_Farm_DairyCow",    "黑白花奶牛",   DecorCategory.Animals, 1, 2, false, true,  new Vector3(0.75f, 1.1f, 1.30f), false, CritterMotionStyle.FarmGentleGraze);
            Add("N_Farm_FluffySheep", "云朵小绵羊",   DecorCategory.Animals, 1, 1, false, true,  new Vector3(0.70f, 0.9f, 0.85f), false, CritterMotionStyle.FarmGentleGraze);
            Add("N_Farm_PinkPiglet",  "粉嘟嘟小猪",   DecorCategory.Animals, 1, 1, false, false, Vector3.zero, false, CritterMotionStyle.PetBreatheAndWiggle);
            Add("N_Wild_Squirrel",    "抱松果小松鼠", DecorCategory.Animals, 1, 1, false, false, Vector3.zero, false, CritterMotionStyle.PetBreatheAndWiggle);
            Add("N_Wild_BabyDeer",    "梅花小鹿",     DecorCategory.Animals, 1, 1, false, true,  new Vector3(0.55f, 1.1f, 0.90f), false, CritterMotionStyle.FarmGentleGraze);

            return list;
        }

        private static List<(string id, string cn, string role, string socket)> BuildAccessorySpecs()
        {
            return new List<(string, string, string, string)>
            {
                ("A_Hat_Farmer",   "农夫草帽",     "Farmer",   "Head"),
                ("A_Hat_Hardhat",  "安全工帽",     "Lumber",   "Head"),
                ("A_Hat_Chef",     "蓬松厨师帽",   "Chef",     "Head"),
                ("A_Hat_Mayor",    "镇长礼帽",     "Mayor",    "Head"),
                ("A_Hat_Citizen",  "市民报童帽",   "Citizen",  "Head"),
                ("A_Hat_Merchant", "旅商羽毛帽",   "Merchant", "Head"),
                ("A_Hat_Shopper",  "草莓贝雷帽",   "Shopper",  "Head"),
                ("A_Hat_Gardener", "花匠遮阳帽",   "Gardener", "Head"),
                ("A_Hat_Miner",    "矿工探照帽",   "Miner",    "Head"),
                ("A_Hat_Postman",  "邮差大檐帽",   "Postman",  "Head"),
                ("A_Prop_Farmer_Wheat",    "黄金麦穗",     "Farmer",   "Hand_R"),
                ("A_Prop_Lumber_Axe",      "卡通小木斧",   "Lumber",   "Hand_R"),
                ("A_Prop_Chef_Bread",      "香烤法棍",     "Chef",     "Hand_R"),
                ("A_Prop_Mayor_Bell",      "镇长小铜铃",   "Mayor",    "Hand_R"),
                ("A_Prop_Citizen_Mug",     "早安马克杯",   "Citizen",  "Hand_R"),
                ("A_Prop_Merchant_Pack",   "商旅大背包",   "Merchant", "Back"),
                ("A_Prop_Shopper_Bag",     "买菜手提袋",   "Shopper",  "Hand_R"),
                ("A_Prop_Gardener_Can",    "浇花小水壶",   "Gardener", "Hand_R"),
                ("A_Prop_Miner_Pickaxe",   "小矿镐",       "Miner",    "Hand_R"),
                ("A_Prop_Postman_Satchel", "邮差斜挎包",   "Postman",  "Back"),
                ("A_Plant_Sprout", "经典嫩芽",     "Plant",    "Sprout"),
                ("A_Plant_Clover", "幸运四叶草",   "Plant",    "Sprout"),
                ("A_Plant_Daisy",  "小雏菊",       "Plant",    "Sprout"),
            };
        }

        private static List<(int index, string id, string cn, Color swatch)> BuildGroundMaterialSpecs()
        {
            return new List<(int, string, string, Color)>
            {
                ( 0, "PastelMeadow",     "清新嫩草地", new Color(0.66f, 0.87f, 0.58f, 1f)),
                ( 1, "CloverWildflower", "三叶草花甸", new Color(0.46f, 0.78f, 0.45f, 1f)),
                ( 2, "SakuraGrass",      "樱花飘落草", new Color(0.95f, 0.82f, 0.88f, 1f)),
                ( 3, "AutumnGolden",     "金秋暖麦草", new Color(0.91f, 0.78f, 0.46f, 1f)),
                ( 4, "MossyForest",      "森林青苔地", new Color(0.38f, 0.62f, 0.40f, 1f)),
                ( 5, "WarmBeachSand",    "奶油细沙滩", new Color(0.96f, 0.89f, 0.72f, 1f)),
                ( 6, "RichFarmSoil",     "松软耕作土", new Color(0.66f, 0.49f, 0.34f, 1f)),
                ( 7, "SoftDirtPath",     "乡间暖土坡", new Color(0.81f, 0.67f, 0.51f, 1f)),
                ( 8, "CreamCourtyard",   "奶油庭院石", new Color(0.95f, 0.92f, 0.84f, 1f)),
                ( 9, "MintCeramicTile",  "薄荷糖瓷砖", new Color(0.71f, 0.92f, 0.87f, 1f)),
                (10, "SnowFluffy",       "绵绵初雪地", new Color(0.92f, 0.96f, 1.00f, 1f)),
                (11, "ShallowLagoon",    "浅蓝波光水", new Color(0.48f, 0.85f, 0.94f, 1f)),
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

        internal static string ToFullAssetPath(string unityRelativePath)
        {
            string sub = unityRelativePath.StartsWith("Assets/") ? unityRelativePath.Substring("Assets/".Length) : unityRelativePath;
            return Path.GetFullPath(Path.Combine(Application.dataPath, sub));
        }

        internal static void EnsureFolderForAsset(string assetPath)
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
