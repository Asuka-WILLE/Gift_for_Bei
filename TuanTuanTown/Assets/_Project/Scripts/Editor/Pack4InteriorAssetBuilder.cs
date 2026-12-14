using System;
using System.Collections.Generic;
using System.IO;
using TuanTuanTown.GridBuilding;
using UnityEditor;
using UnityEngine;

namespace TuanTuanTown.Editor
{
    /// <summary>
    /// Pack4 High-Detail Stylized Interior & Village Landmark Asset Builder.
    /// Generates persisted meshes, shared Pack4 materials (M_Pack4_InteriorLit, M_Pack4_InteriorGlow,
    /// M_Pack4_CutawayLit, M_Pack4_CutawayGlow), interior diorama stage prefabs for all building types,
    /// 6 village centerpiece landmark prefabs, and the runtime-loadable Pack4InteriorRegistry.asset under Resources/.
    /// Strictly never modifies any Pack1/Pack2/Pack3 prefab or shared material.
    /// </summary>
    public static class Pack4InteriorAssetBuilder
    {
        public const string ArtRoot = "Assets/_Project/Art/Pack4";
        public const string TexturesDir = ArtRoot + "/Textures";
        public const string MaterialsDir = ArtRoot + "/Materials";
        public const string MeshesDir = ArtRoot + "/Meshes";
        public const string PrefabsDir = "Assets/_Project/Prefabs/Pack4_Interiors";
        public const string LandmarksDir = PrefabsDir + "/Landmarks";
        public const string ResourcesDir = "Assets/_Project/Resources";

        public const string PaletteTexturePath = TexturesDir + "/T_Pack4_InteriorPalette.png";
        public const string LitMaterialPath = MaterialsDir + "/M_Pack4_InteriorLit.mat";
        public const string GlowMaterialPath = MaterialsDir + "/M_Pack4_InteriorGlow.mat";
        public const string CutawayLitMaterialPath = MaterialsDir + "/M_Pack4_CutawayLit.mat";
        public const string CutawayGlowMaterialPath = MaterialsDir + "/M_Pack4_CutawayGlow.mat";
        public const string RegistryAssetPath = ResourcesDir + "/Pack4InteriorRegistry.asset";
        private const string Pack1PaletteTexturePath = "Assets/_Project/Art/Pack1/Textures/T_Pack1_Palette.png";

        // Curated 8x8 cozy Pack4 palette swatch indices
        private const int SwHoneyOak = 0;
        private const int SwGoldenPine = 1;
        private const int SwChestnut = 2;
        private const int SwDarkWalnut = 3;
        private const int SwCedarWarm = 4;
        private const int SwCreamWood = 5;
        private const int SwSawdust = 6;
        private const int SwBarkBrown = 7;

        private const int SwWarmStone = 8;
        private const int SwSlateGray = 9;
        private const int SwTerracotta = 10;
        private const int SwBrickDark = 11;
        private const int SwIron = 12;
        private const int SwSteel = 13;
        private const int SwBrassGold = 14;
        private const int SwCopper = 15;

        private const int SwFlourCream = 16;
        private const int SwBreadCrust = 17;
        private const int SwToastGold = 18;
        private const int SwCoffeeRoast = 19;
        private const int SwMilkTea = 20;
        private const int SwBerryPink = 21;
        private const int SwMatcha = 22;
        private const int SwButterYellow = 23;

        private const int SwQuiltCoral = 24;
        private const int SwQuiltSky = 25;
        private const int SwQuiltLavender = 26;
        private const int SwQuiltMint = 27;
        private const int SwLinenWhite = 28;
        private const int SwRugBurgundy = 29;
        private const int SwRugMustard = 30;
        private const int SwSlateBlue = 31;

        private const int SwLeafFresh = 32;
        private const int SwLeafDeep = 33;
        private const int SwRichSoil = 34;
        private const int SwWheatGold = 35;
        private const int SwBlossomPink = 36;
        private const int SwBlossomYellow = 37;
        private const int SwCrystalCyan = 38;
        private const int SwCrystalAmethyst = 39;

        private const int SwGlowEmber = 40;
        private const int SwGlowWarmLamp = 41;
        private const int SwGlowCrystal = 42;
        private const int SwGlowRose = 43;
        private const int SwGlowSteam = 44;
        private const int SwGlowClock = 45;

        [MenuItem("TuanTuanTown/Pack4/Build All Pack4 Interior & Landmark Assets", false, 140)]
        public static void BuildAllPack4Assets()
        {
            EnsureFolders();
            var paletteTex = CreateOrUpdatePaletteTexture();
            CreateOrUpdateMaterials(paletteTex, out var litMat, out var glowMat, out var cutLitMat, out var cutGlowMat);

            var registry = AssetDatabase.LoadAssetAtPath<Pack4InteriorRegistrySO>(RegistryAssetPath);
            if (registry == null)
            {
                registry = ScriptableObject.CreateInstance<Pack4InteriorRegistrySO>();
                AssetDatabase.CreateAsset(registry, RegistryAssetPath);
            }

            registry.interiorLitMaterial = litMat;
            registry.interiorGlowMaterial = glowMat;
            registry.cutawayLitMaterial = cutLitMat;
            registry.cutawayGlowMaterial = cutGlowMat;
            registry.interiorStages.Clear();
            registry.villageLandmarks.Clear();

            // 1. Build all 19 interior diorama stage prefabs
            BuildInterior(registry, "Bakery", BuildBakeryInterior(), litMat, glowMat);
            BuildInterior(registry, "Cafe", BuildCafeInterior(), litMat, glowMat);
            BuildInterior(registry, "MilkTea", BuildMilkTeaInterior(), litMat, glowMat);
            BuildInterior(registry, "Canteen", BuildCanteenInterior(), litMat, glowMat);
            BuildInterior(registry, "Shop", BuildShopInterior(), litMat, glowMat);
            BuildInterior(registry, "LumberCamp", BuildLumberCampInterior(), litMat, glowMat);
            BuildInterior(registry, "StoneQuarry", BuildStoneQuarryInterior(), litMat, glowMat);
            BuildInterior(registry, "WheatFarm", BuildWheatFarmInterior(), litMat, glowMat);
            BuildInterior(registry, "Orchard", BuildOrchardInterior(), litMat, glowMat);
            BuildInterior(registry, "DairyRanch", BuildDairyRanchInterior(), litMat, glowMat);
            BuildInterior(registry, "CraftWorkshop", BuildCraftWorkshopInterior(), litMat, glowMat);
            BuildInterior(registry, "FineCraftFactory", BuildFineCraftFactoryInterior(), litMat, glowMat);
            BuildInterior(registry, "ResearchInstitute", BuildResearchInstituteInterior(), litMat, glowMat);
            BuildInterior(registry, "Cottage", BuildCottageInterior(), litMat, glowMat);
            BuildInterior(registry, "Apartment", BuildApartmentInterior(), litMat, glowMat);
            BuildInterior(registry, "GardenVilla", BuildGardenVillaInterior(), litMat, glowMat);
            BuildInterior(registry, "TownPlaza", BuildTownPlazaInterior(), litMat, glowMat);
            BuildInterior(registry, "Warehouse", BuildWarehouseInterior(), litMat, glowMat);
            BuildInterior(registry, "Arcade", BuildArcadeInterior(), litMat, glowMat);

            // 2. Build 6 rich Pack4 village centerpiece prefabs
            BuildLandmark(registry, "VillageStoneWellArch", "石砌许愿古井拱门", BuildVillageStoneWellArch(), litMat, glowMat);
            BuildLandmark(registry, "VillageNoticeGazebo", "村口告示凉亭", BuildVillageNoticeGazebo(), litMat, glowMat);
            BuildLandmark(registry, "VillageClockArchway", "钟楼欢迎牌坊", BuildVillageClockArchway(), litMat, glowMat);
            BuildLandmark(registry, "VillageFlowerCart", "鲜花木推车", BuildVillageFlowerCart(), litMat, glowMat);
            BuildLandmark(registry, "VillageMillstonePlaza", "水车石磨花坛", BuildVillageMillstonePlaza(), litMat, glowMat);
            BuildLandmark(registry, "VillagePicnicPergola", "藤蔓茶歇花架", BuildVillagePicnicPergola(), litMat, glowMat);

            EditorUtility.SetDirty(registry);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            BuildingInteriorView.InvalidateRegistryCache();
            Debug.Log($"[Pack4] Built {registry.interiorStages.Count} interior diorama prefabs + {registry.villageLandmarks.Count} village landmarks -> {RegistryAssetPath}");
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/_Project/Art");
            EnsureFolder(ArtRoot);
            EnsureFolder(TexturesDir);
            EnsureFolder(MaterialsDir);
            EnsureFolder(MeshesDir);
            EnsureFolder("Assets/_Project/Prefabs");
            EnsureFolder(PrefabsDir);
            EnsureFolder(LandmarksDir);
            EnsureFolder(ResourcesDir);
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            string leaf = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        private static Texture2D CreateOrUpdatePaletteTexture()
        {
            Color32[] swatches = new Color32[64];
            for (int i = 0; i < 64; i++) swatches[i] = new Color32(235, 224, 206, 255);

            void SetHex(int idx, string hex)
            {
                if (ColorUtility.TryParseHtmlString(hex, out var c))
                    swatches[idx] = c;
            }

            SetHex(SwHoneyOak, "#D8A366");
            SetHex(SwGoldenPine, "#E7BE83");
            SetHex(SwChestnut, "#9E633D");
            SetHex(SwDarkWalnut, "#643D28");
            SetHex(SwCedarWarm, "#C9814E");
            SetHex(SwCreamWood, "#F2E2C4");
            SetHex(SwSawdust, "#DFC496");
            SetHex(SwBarkBrown, "#765037");

            SetHex(SwWarmStone, "#C8BEB0");
            SetHex(SwSlateGray, "#7E848E");
            SetHex(SwTerracotta, "#C96A4C");
            SetHex(SwBrickDark, "#9E4A35");
            SetHex(SwIron, "#424752");
            SetHex(SwSteel, "#A9B4C2");
            SetHex(SwBrassGold, "#E4B44B");
            SetHex(SwCopper, "#C97848");

            SetHex(SwFlourCream, "#FAF3E3");
            SetHex(SwBreadCrust, "#D98E3E");
            SetHex(SwToastGold, "#EBB15B");
            SetHex(SwCoffeeRoast, "#593725");
            SetHex(SwMilkTea, "#D8A878");
            SetHex(SwBerryPink, "#EC6D7E");
            SetHex(SwMatcha, "#8FBE73");
            SetHex(SwButterYellow, "#F8DC6E");

            SetHex(SwQuiltCoral, "#EE8575");
            SetHex(SwQuiltSky, "#7FB8DC");
            SetHex(SwQuiltLavender, "#B59CD8");
            SetHex(SwQuiltMint, "#84CCB5");
            SetHex(SwLinenWhite, "#F6F1E6");
            SetHex(SwRugBurgundy, "#B8535B");
            SetHex(SwRugMustard, "#E3B548");
            SetHex(SwSlateBlue, "#52739A");

            SetHex(SwLeafFresh, "#68B359");
            SetHex(SwLeafDeep, "#3F7E44");
            SetHex(SwRichSoil, "#7B563A");
            SetHex(SwWheatGold, "#E8C152");
            SetHex(SwBlossomPink, "#F7A8BE");
            SetHex(SwBlossomYellow, "#FBE274");
            SetHex(SwCrystalCyan, "#5BE0EA");
            SetHex(SwCrystalAmethyst, "#B87CF2");

            SetHex(SwGlowEmber, "#FF7E2B");
            SetHex(SwGlowWarmLamp, "#FFE38C");
            SetHex(SwGlowCrystal, "#82F5FF");
            SetHex(SwGlowRose, "#FFA1C2");
            SetHex(SwGlowSteam, "#EDF7FF");
            SetHex(SwGlowClock, "#FFF6D4");

            const int cell = 32;
            const int size = cell * 8;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int row = 0; row < 8; row++)
            {
                for (int col = 0; col < 8; col++)
                {
                    Color32 c = swatches[row * 8 + col];
                    int pyStart = (7 - row) * cell;
                    int pxStart = col * cell;
                    for (int y = 0; y < cell; y++)
                    {
                        for (int x = 0; x < cell; x++)
                        {
                            pixels[(pyStart + y) * size + (pxStart + x)] = c;
                        }
                    }
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();

            string fullPath = Path.GetFullPath(PaletteTexturePath);
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(PaletteTexturePath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(PaletteTexturePath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.filterMode = FilterMode.Point;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.sRGBTexture = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(PaletteTexturePath);
        }

        private static void CreateOrUpdateMaterials(
            Texture2D pack4Palette,
            out Material litMat,
            out Material glowMat,
            out Material cutLitMat,
            out Material cutGlowMat)
        {
            var litShader = Shader.Find("TuanTuanTown/SoftToonLit") ?? Shader.Find("Universal Render Pipeline/Lit");
            var glowShader = Shader.Find("TuanTuanTown/SoftToonGlow") ?? Shader.Find("Universal Render Pipeline/Lit");
            var cutShader = Shader.Find("TuanTuanTown/CutawayShell") ?? litShader;

            litMat = EnsureMaterial(LitMaterialPath, litShader);
            litMat.SetTexture("_BaseMap", pack4Palette);
            litMat.SetColor("_BaseColor", Color.white);
            litMat.SetFloat("_InlaidBase", 0f);
            litMat.SetColor("_ShadowColor", new Color(0.83f, 0.85f, 0.92f, 1f));
            litMat.SetFloat("_ShadowThreshold", 0.10f);
            litMat.SetFloat("_ShadowFeather", 0.34f);
            litMat.SetFloat("_ShadowReceiveStrength", 0.35f);
            litMat.SetColor("_RimColor", new Color(1.0f, 0.97f, 0.90f, 1f));
            litMat.SetFloat("_RimPower", 3.2f);
            litMat.SetFloat("_RimIntensity", 0.18f);
            litMat.SetFloat("_SpecIntensity", 0.06f);
            litMat.SetFloat("_AmbientLift", 0.22f);
            litMat.enableInstancing = true;
            EditorUtility.SetDirty(litMat);

            glowMat = EnsureMaterial(GlowMaterialPath, glowShader);
            glowMat.SetTexture("_BaseMap", pack4Palette);
            glowMat.SetColor("_BaseColor", new Color(1.0f, 0.96f, 0.86f, 1f));
            glowMat.SetColor("_EmissionColor", new Color(1.0f, 0.84f, 0.48f, 1f));
            glowMat.SetFloat("_EmissionStrength", 1.35f);
            glowMat.SetColor("_RimColor", new Color(1.0f, 0.98f, 0.90f, 1f));
            glowMat.SetFloat("_RimIntensity", 0.28f);
            glowMat.enableInstancing = true;
            EditorUtility.SetDirty(glowMat);

            var pack1Palette = AssetDatabase.LoadAssetAtPath<Texture2D>(Pack1PaletteTexturePath);
            cutLitMat = EnsureMaterial(CutawayLitMaterialPath, cutShader);
            cutLitMat.SetTexture("_BaseMap", pack1Palette);
            cutLitMat.SetColor("_BaseColor", Color.white);
            cutLitMat.SetFloat("_InlaidBase", 1f);
            cutLitMat.SetColor("_ShadowColor", new Color(0.80f, 0.84f, 0.91f, 1f));
            cutLitMat.SetFloat("_ShadowThreshold", 0.12f);
            cutLitMat.SetFloat("_ShadowFeather", 0.36f);
            cutLitMat.SetFloat("_ShadowReceiveStrength", 0.38f);
            cutLitMat.SetColor("_RimColor", new Color(1.0f, 0.99f, 0.97f, 1f));
            cutLitMat.SetFloat("_RimPower", 3.3f);
            cutLitMat.SetFloat("_RimIntensity", 0.14f);
            cutLitMat.SetFloat("_SpecIntensity", 0.045f);
            cutLitMat.SetFloat("_AmbientLift", 0.10f);
            cutLitMat.SetFloat("_EmissionStrength", 0f);
            cutLitMat.SetColor("_CutawayWallColor", new Color(0.97f, 0.92f, 0.82f, 1f));
            cutLitMat.SetColor("_CutawayEdgeColor", new Color(0.85f, 0.65f, 0.43f, 1f));
            cutLitMat.SetFloat("_RoofAlpha", 0.22f);
            cutLitMat.SetFloat("_RoofRimAlpha", 0.38f);
            cutLitMat.enableInstancing = true;
            EditorUtility.SetDirty(cutLitMat);

            cutGlowMat = EnsureMaterial(CutawayGlowMaterialPath, cutShader);
            cutGlowMat.SetTexture("_BaseMap", null);
            cutGlowMat.SetColor("_BaseColor", new Color(1.0f, 0.90f, 0.56f, 1f));
            cutGlowMat.SetColor("_EmissionColor", new Color(1.0f, 0.84f, 0.42f, 1f));
            cutGlowMat.SetFloat("_EmissionStrength", 1.65f);
            cutGlowMat.SetFloat("_InlaidBase", 0f);
            cutGlowMat.SetFloat("_RoofAlpha", 0.24f);
            cutGlowMat.SetFloat("_RoofRimAlpha", 0.40f);
            cutGlowMat.enableInstancing = true;
            EditorUtility.SetDirty(cutGlowMat);
        }

        private static Material EnsureMaterial(string path, Shader shader)
        {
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

        private static void BuildInterior(
            Pack4InteriorRegistrySO registry,
            string interiorKey,
            MeshDraft draft,
            Material litMat,
            Material glowMat)
        {
            string meshName = $"Mesh_P4_Interior_{interiorKey}";
            string meshPath = $"{MeshesDir}/{meshName}.asset";
            string prefabPath = $"{PrefabsDir}/Interior_{interiorKey}.prefab";

            var mesh = SaveMeshAsset(draft, meshName, meshPath);
            var prefab = SavePrefabAsset($"Interior_{interiorKey}", mesh, draft.HasGlow, litMat, glowMat, prefabPath);

            registry.interiorStages.Add(new Pack4InteriorRegistrySO.InteriorStageEntry
            {
                interiorKey = interiorKey,
                prefab = prefab
            });
        }

        private static void BuildLandmark(
            Pack4InteriorRegistrySO registry,
            string landmarkId,
            string displayName,
            MeshDraft draft,
            Material litMat,
            Material glowMat)
        {
            string meshName = $"Mesh_P4_{landmarkId}";
            string meshPath = $"{MeshesDir}/{meshName}.asset";
            string prefabPath = $"{LandmarksDir}/P4_{landmarkId}.prefab";

            var mesh = SaveMeshAsset(draft, meshName, meshPath);
            var prefab = SavePrefabAsset($"P4_{landmarkId}", mesh, draft.HasGlow, litMat, glowMat, prefabPath);

            registry.villageLandmarks.Add(new Pack4InteriorRegistrySO.LandmarkPrefabEntry
            {
                landmarkId = landmarkId,
                displayName = displayName,
                prefab = prefab
            });
        }

        private static Mesh SaveMeshAsset(MeshDraft draft, string meshName, string meshPath)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = meshName };
                draft.PopulateMesh(mesh);
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            else
            {
                mesh.name = meshName;
                draft.PopulateMesh(mesh);
                EditorUtility.SetDirty(mesh);
            }
            return mesh;
        }

        private static GameObject SavePrefabAsset(
            string goName,
            Mesh mesh,
            bool hasGlowSubmesh,
            Material litMat,
            Material glowMat,
            string prefabPath)
        {
            var temp = new GameObject(goName);
            try
            {
                var mf = temp.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;
                var mr = temp.AddComponent<MeshRenderer>();
                mr.sharedMaterials = hasGlowSubmesh ? new[] { litMat, glowMat } : new[] { litMat };
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                mr.receiveShadows = true;

                return PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(temp);
            }
        }

        // =========================================================================
        // 19 DETAILED PACK4 INTERIOR DIORAMA STAGES (local space: -Z front, +Z back)
        // =========================================================================

        private static MeshDraft BuildBakeryInterior()
        {
            var d = new MeshDraft();
            d.AddFloorPlanks(3.05f, 1.95f, 0.85f, 0.22f, 7, SwHoneyOak, SwGoldenPine, SwChestnut);
            d.AddWovenRug(new Vector3(0.0f, 0.226f, 0.34f), 1.44f, 0.78f, SwQuiltCoral, SwLinenWhite);

            // Stone brick vaulted bread oven tucked back (x=-0.88, z=1.38, front face z=0.95 -> >=0.61m clear of Slot 0)
            Vector3 ovenPos = new Vector3(-0.88f, 0.22f, 1.38f);
            d.AddBeveledBox(ovenPos + new Vector3(0f, 0.34f, 0f), new Vector3(1.28f, 0.68f, 0.86f), Quaternion.identity, SwWarmStone, 0.04f);
            d.AddBox(ovenPos + new Vector3(0f, 0.20f, -0.39f), new Vector3(0.72f, 0.30f, 0.14f), Quaternion.identity, SwDarkWalnut);
            for (int i = -1; i <= 1; i++)
                d.AddCylinderOriented(ovenPos + new Vector3(i * 0.17f, 0.15f, -0.43f), ovenPos + new Vector3(i * 0.17f, 0.15f, -0.22f), 0.065f, 0.065f, 8, SwBarkBrown);
            d.AddArchVault(ovenPos + new Vector3(0f, 0.68f, 0.04f), 1.16f, 0.78f, 0.80f, 0.15f, 10, SwTerracotta);
            d.AddBox(ovenPos + new Vector3(0f, 0.80f, 0.10f), new Vector3(0.72f, 0.32f, 0.48f), Quaternion.identity, SwGlowEmber, true);
            d.AddSphere(ovenPos + new Vector3(-0.14f, 0.80f, -0.06f), 0.12f, 8, 6, SwGlowEmber, 0.7f, true);
            d.AddSphere(ovenPos + new Vector3(0.14f, 0.82f, -0.04f), 0.10f, 8, 6, SwGlowWarmLamp, 0.7f, true);
            d.AddBeveledBox(ovenPos + new Vector3(0f, 1.54f, 0.10f), new Vector3(0.40f, 0.42f, 0.40f), Quaternion.identity, SwBrickDark, 0.03f);
            d.AddCylinderOriented(ovenPos + new Vector3(0.68f, 0.08f, -0.22f), ovenPos + new Vector3(0.62f, 1.34f, -0.14f), 0.026f, 0.026f, 6, SwGoldenPine);
            d.AddBeveledBox(ovenPos + new Vector3(0.62f, 1.40f, -0.14f), new Vector3(0.26f, 0.24f, 0.04f), Quaternion.Euler(8f, 0f, 0f), SwGoldenPine, 0.015f);

            // Wooden kneading counter tucked back (x=0.84, z=0.93, depth=0.58 -> front face z=0.64 -> >=0.58m clear of Slot 1)
            Vector3 ctr = new Vector3(0.84f, 0.22f, 0.93f);
            d.AddBeveledBox(ctr + new Vector3(0f, 0.36f, 0f), new Vector3(1.16f, 0.72f, 0.54f), Quaternion.identity, SwCedarWarm, 0.03f);
            d.AddBeveledBox(ctr + new Vector3(0f, 0.74f, 0f), new Vector3(1.22f, 0.08f, 0.58f), Quaternion.identity, SwFlourCream, 0.02f);
            d.AddSphere(ctr + new Vector3(-0.26f, 0.82f, -0.03f), 0.17f, 10, 7, SwFlourCream, 0.58f);
            d.AddCylinderOriented(ctr + new Vector3(-0.04f, 0.82f, -0.14f), ctr + new Vector3(0.20f, 0.82f, -0.06f), 0.038f, 0.038f, 8, SwChestnut);
            d.AddSphere(ctr + new Vector3(0.32f, 0.83f, 0.05f), 0.12f, 9, 6, SwBreadCrust, 0.65f);
            d.AddCylinderOriented(ctr + new Vector3(0.12f, 0.82f, 0.14f), ctr + new Vector3(0.48f, 0.82f, 0.18f), 0.055f, 0.055f, 8, SwBreadCrust);

            // Multi-tier pastry display rack along back-right wall (x=0.92, z=1.58)
            Vector3 rack = new Vector3(0.92f, 0.22f, 1.58f);
            d.AddBox(rack + new Vector3(-0.46f, 0.68f, 0f), new Vector3(0.07f, 1.36f, 0.34f), Quaternion.identity, SwDarkWalnut);
            d.AddBox(rack + new Vector3( 0.46f, 0.68f, 0f), new Vector3(0.07f, 1.36f, 0.34f), Quaternion.identity, SwDarkWalnut);
            for (int s = 0; s < 3; s++)
            {
                float sy = 0.34f + s * 0.40f;
                d.AddBox(rack + new Vector3(0f, sy, 0f), new Vector3(0.96f, 0.055f, 0.32f), Quaternion.identity, SwGoldenPine);
                for (int b = -1; b <= 1; b++)
                    d.AddSphere(rack + new Vector3(b * 0.26f, sy + 0.09f, 0f), 0.10f, 8, 6, (b + s) % 2 == 0 ? SwBreadCrust : SwToastGold, 0.68f);
            }

            // Lantern & potted herb tucked cleanly in back-center out of walking lanes
            d.AddGlowingLantern(new Vector3(0.05f, 1.62f, 1.48f), 0.88f, SwGlowWarmLamp);
            d.AddPottedPlant(new Vector3(0.02f, 0.22f, 1.54f), 0.68f);
            return d;
        }

        private static MeshDraft BuildCafeInterior()
        {
            var d = new MeshDraft();
            d.AddFloorPlanks(3.15f, 1.95f, 0.85f, 0.22f, 7, SwCreamWood, SwGoldenPine, SwDarkWalnut);
            d.AddWovenRug(new Vector3(0.0f, 0.226f, 0.36f), 1.55f, 0.80f, SwQuiltMint, SwLinenWhite);

            // Timber espresso service counter tucked back (x=-0.62, z=1.36, front face z=1.01 -> >=0.61m clear of Slot 0)
            Vector3 bar = new Vector3(-0.62f, 0.22f, 1.36f);
            d.AddBeveledBox(bar + new Vector3(0f, 0.38f, 0f), new Vector3(1.50f, 0.76f, 0.66f), Quaternion.identity, SwChestnut, 0.03f);
            d.AddBeveledBox(bar + new Vector3(0f, 0.78f, 0f), new Vector3(1.56f, 0.08f, 0.70f), Quaternion.identity, SwCreamWood, 0.02f);
            d.AddBeveledBox(bar + new Vector3(-0.24f, 1.08f, 0.05f), new Vector3(0.58f, 0.50f, 0.38f), Quaternion.identity, SwCopper, 0.03f);
            d.AddBox(bar + new Vector3(-0.24f, 1.10f, -0.14f), new Vector3(0.46f, 0.22f, 0.07f), Quaternion.identity, SwSteel);
            d.AddCylinder(bar + new Vector3(-0.36f, 0.84f, -0.13f), 0.055f, 0.065f, 0.11f, 8, SwLinenWhite);
            d.AddCylinder(bar + new Vector3(-0.10f, 0.84f, -0.13f), 0.055f, 0.065f, 0.11f, 8, SwLinenWhite);
            d.AddCylinder(bar + new Vector3(0.30f, 0.84f, 0.04f), 0.095f, 0.08f, 0.25f, 8, SwIron);
            d.AddSphere(bar + new Vector3(0.30f, 1.16f, 0.04f), 0.105f, 8, 6, SwCoffeeRoast, 1.1f);
            d.AddSphere(bar + new Vector3(-0.46f, 1.24f, -0.14f), 0.045f, 6, 5, SwGlowWarmLamp, 1f, true);

            // Pastry vitrine display tucked back (x=0.90, z=1.34, front face z=1.02 -> >=0.62m clear of Slot 1)
            Vector3 vit = new Vector3(0.90f, 0.22f, 1.34f);
            d.AddBeveledBox(vit + new Vector3(0f, 0.36f, 0f), new Vector3(1.00f, 0.72f, 0.62f), Quaternion.identity, SwHoneyOak, 0.03f);
            d.AddBox(vit + new Vector3(0f, 0.88f, 0f), new Vector3(0.92f, 0.32f, 0.54f), Quaternion.identity, SwGlowSteam, true);
            d.AddCylinder(vit + new Vector3(-0.20f, 0.74f, 0f), 0.14f, 0.14f, 0.13f, 10, SwBerryPink);
            d.AddCylinder(vit + new Vector3( 0.20f, 0.74f, 0f), 0.13f, 0.13f, 0.15f, 10, SwMatcha);

            // Plant & lantern tucked cleanly in back alcove (Pack2 patio furniture kept 100% unobstructed)
            d.AddGlowingLantern(new Vector3(0.18f, 1.62f, 1.48f), 0.88f, SwGlowWarmLamp);
            d.AddPottedPlant(new Vector3(0.24f, 0.22f, 1.54f), 0.66f);
            return d;
        }

        private static MeshDraft BuildMilkTeaInterior()
        {
            var d = new MeshDraft();
            d.AddFloorPlanks(4.35f, 1.95f, 0.85f, 0.22f, 9, SwCreamWood, SwGoldenPine, SwQuiltCoral);
            d.AddWovenRug(new Vector3(0f, 0.226f, 0.34f), 2.25f, 0.80f, SwBlossomPink, SwLinenWhite);

            // Long milk tea bar tucked back (z=1.36, front face z=1.00 -> >=0.62m clear of all 3 slots)
            d.AddBeveledBox(new Vector3(0f, 0.60f, 1.36f), new Vector3(3.56f, 0.76f, 0.68f), Quaternion.identity, SwCreamWood, 0.04f);
            d.AddBeveledBox(new Vector3(0f, 1.00f, 1.36f), new Vector3(3.64f, 0.08f, 0.72f), Quaternion.identity, SwHoneyOak, 0.02f);
            for (int i = -1; i <= 1; i++)
            {
                Vector3 p = new Vector3(-1.02f + i * 0.42f, 1.04f, 1.38f);
                d.AddCylinder(p, 0.14f, 0.14f, 0.34f, 10, i == 0 ? SwMatcha : (i < 0 ? SwMilkTea : SwBerryPink));
                d.AddCylinder(p + new Vector3(0f, 0.34f, 0f), 0.15f, 0.11f, 0.06f, 10, SwBrassGold);
            }
            for (int i = 0; i < 4; i++)
                d.AddCylinder(new Vector3(0.38f + i * 0.31f, 1.04f, 1.32f), 0.095f, 0.095f, 0.20f, 8, i % 2 == 0 ? SwCoffeeRoast : SwButterYellow);

            d.AddGlowingLantern(new Vector3(-1.25f, 1.64f, 1.48f), 0.88f, SwGlowRose);
            d.AddGlowingLantern(new Vector3( 1.25f, 1.64f, 1.48f), 0.88f, SwGlowWarmLamp);
            d.AddPottedPlant(new Vector3(-1.94f, 0.22f, 1.48f), 0.68f);
            d.AddPottedPlant(new Vector3( 1.94f, 0.22f, 1.48f), 0.68f);
            return d;
        }

        private static MeshDraft BuildCanteenInterior()
        {
            var d = new MeshDraft();
            d.AddFloorPlanks(4.65f, 2.65f, 0.85f, 0.22f, 9, SwWarmStone, SwCreamWood, SwChestnut);
            d.AddWovenRug(new Vector3(0f, 0.226f, 0.30f), 2.20f, 1.15f, SwRugMustard, SwTerracotta);

            // Hearth soup stove tucked back (x=-1.10, z=1.67, front face z=1.26)
            Vector3 stv = new Vector3(-1.10f, 0.22f, 1.67f);
            d.AddBeveledBox(stv + new Vector3(0f, 0.38f, 0f), new Vector3(1.76f, 0.76f, 0.82f), Quaternion.identity, SwTerracotta, 0.04f);
            d.AddBox(stv + new Vector3(0f, 0.28f, -0.39f), new Vector3(0.92f, 0.28f, 0.10f), Quaternion.identity, SwGlowEmber, true);
            d.AddCylinder(stv + new Vector3(-0.40f, 0.76f, 0f), 0.28f, 0.32f, 0.30f, 12, SwCopper);
            d.AddCylinder(stv + new Vector3( 0.40f, 0.76f, 0f), 0.28f, 0.32f, 0.30f, 12, SwIron);
            d.AddSphere(stv + new Vector3(-0.40f, 1.08f, 0f), 0.20f, 8, 6, SwGlowSteam, 0.45f, true);

            // Serving counter tucked back (x=1.11, z=1.60, front face z=1.24)
            Vector3 srv = new Vector3(1.11f, 0.22f, 1.60f);
            d.AddBeveledBox(srv + new Vector3(0f, 0.38f, 0f), new Vector3(1.74f, 0.76f, 0.72f), Quaternion.identity, SwHoneyOak, 0.03f);
            for (int i = -1; i <= 1; i++)
                d.AddCylinder(srv + new Vector3(i * 0.44f, 0.77f, 0f), 0.15f, 0.19f, 0.11f, 10, SwLinenWhite);

            // Twin dining tables tucked cleanly to far sides (x=±1.68, z=-0.08 -> wide 2.40m open center aisle!)
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 t = new Vector3(s * 1.68f, 0.22f, -0.08f);
                d.AddBeveledBox(t + new Vector3(0f, 0.56f, 0f), new Vector3(0.96f, 0.09f, 0.56f), Quaternion.identity, SwGoldenPine, 0.02f);
                d.AddBox(t + new Vector3(-0.38f, 0.28f, 0f), new Vector3(0.10f, 0.54f, 0.44f), Quaternion.identity, SwChestnut);
                d.AddBox(t + new Vector3( 0.38f, 0.28f, 0f), new Vector3(0.10f, 0.54f, 0.44f), Quaternion.identity, SwChestnut);
            }

            d.AddGlowingLantern(new Vector3(-1.15f, 1.72f, 1.72f), 0.92f, SwGlowWarmLamp);
            d.AddGlowingLantern(new Vector3( 1.15f, 1.72f, 1.72f), 0.92f, SwGlowWarmLamp);
            return d;
        }

        private static MeshDraft BuildShopInterior()
        {
            var d = new MeshDraft();
            d.AddFloorPlanks(3.10f, 1.95f, 0.85f, 0.22f, 7, SwLinenWhite, SwCreamWood, SwHoneyOak);
            d.AddWovenRug(new Vector3(0f, 0.226f, 0.26f), 1.32f, 0.62f, SwQuiltSky, SwLinenWhite);

            // Checkout counter tucked back (x=-0.70, z=1.34, front face z=1.02)
            Vector3 chk = new Vector3(-0.70f, 0.22f, 1.34f);
            d.AddBeveledBox(chk + new Vector3(0f, 0.36f, 0f), new Vector3(1.32f, 0.72f, 0.64f), Quaternion.identity, SwHoneyOak, 0.03f);
            d.AddBeveledBox(chk + new Vector3(-0.16f, 0.90f, 0.04f), new Vector3(0.40f, 0.30f, 0.32f), Quaternion.identity, SwBrassGold, 0.03f);
            d.AddBox(chk + new Vector3(-0.16f, 1.10f, 0.08f), new Vector3(0.26f, 0.14f, 0.09f), Quaternion.identity, SwGlowWarmLamp, true);

            // Stocked goods shelves along right wall (x=1.21, left face x=0.98)
            Vector3 sh1 = new Vector3(1.21f, 0.22f, 0.96f);
            d.AddBeveledBox(sh1 + new Vector3(0f, 0.68f, 0f), new Vector3(0.46f, 1.36f, 1.44f), Quaternion.identity, SwGoldenPine, 0.02f);
            int[] jarSw = { SwBerryPink, SwButterYellow, SwMatcha, SwQuiltSky, SwQuiltCoral };
            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    d.AddCylinder(sh1 + new Vector3(-0.15f, 0.22f + r * 0.38f, -0.46f + c * 0.46f), 0.105f, 0.095f, 0.22f, 8, jarSw[(r + c) % jarSw.Length]);
                }
            }

            d.AddGlowingLantern(new Vector3(0.15f, 1.60f, 1.48f), 0.88f, SwGlowWarmLamp);
            return d;
        }

        private static MeshDraft BuildLumberCampInterior()
        {
            var d = new MeshDraft();
            // Compact wood-chip & plank pad strictly between the 4 pavilion corner posts (z in [-0.04, +1.80])
            d.AddFloorPlanks(3.05f, 1.84f, 0.88f, 0.22f, 6, SwSawdust, SwGoldenPine, SwBarkBrown);

            // Timber sawbuck with half-cut log pushed cleanly back (x=-0.68, z=1.20 -> legs end at z=0.92 -> >=0.62m clear!)
            Vector3 sb = new Vector3(-0.68f, 0.22f, 1.20f);
            for (int side = -1; side <= 1; side += 2)
            {
                float sx = side * 0.42f;
                d.AddCylinderOriented(sb + new Vector3(sx, 0f, -0.28f), sb + new Vector3(sx, 0.76f,  0.28f), 0.048f, 0.048f, 7, SwChestnut);
                d.AddCylinderOriented(sb + new Vector3(sx, 0f,  0.28f), sb + new Vector3(sx, 0.76f, -0.28f), 0.048f, 0.048f, 7, SwChestnut);
            }
            d.AddCylinderOriented(sb + new Vector3(-0.46f, 0.28f, 0f), sb + new Vector3(0.46f, 0.28f, 0f), 0.042f, 0.042f, 7, SwDarkWalnut);
            d.AddCylinderOriented(sb + new Vector3(-0.66f, 0.54f, 0f), sb + new Vector3(0.66f, 0.54f, 0f), 0.18f, 0.18f, 12, SwBarkBrown);
            d.AddCylinderOriented(sb + new Vector3(-0.68f, 0.54f, 0f), sb + new Vector3(-0.64f, 0.54f, 0f), 0.15f, 0.15f, 12, SwSawdust);
            d.AddCylinderOriented(sb + new Vector3( 0.64f, 0.54f, 0f), sb + new Vector3( 0.68f, 0.54f, 0f), 0.15f, 0.15f, 12, SwSawdust);
            d.AddBox(sb + new Vector3(0.05f, 0.76f, -0.02f), new Vector3(0.03f, 0.19f, 0.70f), Quaternion.Euler(14f, 0f, 0f), SwSteel);

            // Chopping stump + embedded axe pushed cleanly back (x=0.90, z=1.18 -> front face z=0.86)
            Vector3 st = new Vector3(0.90f, 0.22f, 1.18f);
            d.AddCylinder(st, 0.32f, 0.29f, 0.48f, 12, SwBarkBrown);
            d.AddCylinder(st + new Vector3(0f, 0.48f, 0f), 0.27f, 0.27f, 0.03f, 12, SwSawdust);
            d.AddBox(st + new Vector3(0.04f, 0.58f, 0f), new Vector3(0.052f, 0.19f, 0.22f), Quaternion.Euler(0f, 18f, -15f), SwSteel);
            d.AddCylinderOriented(st + new Vector3(0.04f, 0.56f, 0f), st + new Vector3(0.26f, 1.04f, -0.14f), 0.03f, 0.028f, 7, SwHoneyOak);

            // Stacked lumber pile along very back edge (z=1.64)
            Vector3 pile = new Vector3(0.15f, 0.22f, 1.64f);
            for (int row = 0; row < 2; row++)
            {
                for (int col = 0; col < 3 - row; col++)
                {
                    float lx = -0.28f + col * 0.28f + row * 0.14f;
                    float ly = 0.12f + row * 0.22f;
                    d.AddCylinderOriented(pile + new Vector3(lx - 0.44f, ly, 0f), pile + new Vector3(lx + 0.44f, ly, 0f), 0.115f, 0.115f, 10, SwBarkBrown);
                }
            }

            d.AddGlowingLantern(new Vector3(-1.18f, 1.48f, 1.48f), 0.86f, SwGlowWarmLamp);
            return d;
        }

        private static MeshDraft BuildStoneQuarryInterior()
        {
            var d = new MeshDraft();
            // Cool dark slate stone cobble floor strictly inside the quarry shelter (z in [0.00, +1.90])
            d.AddFloorPlanks(3.20f, 1.90f, 0.95f, 0.22f, 6, SwSlateGray, SwIron, SwIron);

            // Crystal-studded ore face centered cleanly BEHIND Pack2's wooden mine portal (x=-0.35, z=1.52 -> front z=1.16)
            Vector3 ore = new Vector3(-0.35f, 0.22f, 1.52f);
            d.AddBeveledBox(ore + new Vector3(0f, 0.58f, 0f), new Vector3(1.18f, 1.16f, 0.72f), Quaternion.Euler(0f, 4f, 0f), SwSlateGray, 0.10f);
            d.AddBeveledBox(ore + new Vector3(-0.28f, 0.36f, -0.20f), new Vector3(0.56f, 0.72f, 0.44f), Quaternion.Euler(4f, -10f, 0f), SwWarmStone, 0.08f);
            // Glowing crystal clusters facing straight toward Miner Slot 0 at (-0.35, 0.22, 0.40)
            d.AddCylinderOriented(ore + new Vector3(-0.08f, 0.56f, -0.28f), ore + new Vector3(-0.18f, 1.00f, -0.54f), 0.10f, 0.02f, 6, SwGlowCrystal, true);
            d.AddCylinderOriented(ore + new Vector3( 0.14f, 0.62f, -0.28f), ore + new Vector3( 0.26f, 1.08f, -0.52f), 0.095f, 0.02f, 6, SwGlowCrystal, true);
            d.AddCylinderOriented(ore + new Vector3(-0.26f, 0.44f, -0.30f), ore + new Vector3(-0.40f, 0.78f, -0.50f), 0.085f, 0.02f, 6, SwCrystalAmethyst);

            // Steel minecart rails & wheeled iron minecart tucked in right bay (x=1.02, rails z in [0.86..1.74], flush on slate)
            float rx = 1.02f;
            for (int t = 0; t < 3; t++)
                d.AddBox(new Vector3(rx, 0.232f, 0.94f + t * 0.36f), new Vector3(0.84f, 0.024f, 0.10f), Quaternion.identity, SwDarkWalnut);
            d.AddBox(new Vector3(rx - 0.30f, 0.254f, 1.30f), new Vector3(0.045f, 0.030f, 0.88f), Quaternion.identity, SwSteel);
            d.AddBox(new Vector3(rx + 0.30f, 0.254f, 1.30f), new Vector3(0.045f, 0.030f, 0.88f), Quaternion.identity, SwSteel);

            Vector3 mc = new Vector3(rx, 0.28f, 1.38f);
            d.AddBeveledBox(mc + new Vector3(0f, 0.36f, 0f), new Vector3(0.76f, 0.48f, 0.86f), Quaternion.identity, SwIron, 0.04f);
            for (int wx = -1; wx <= 1; wx += 2)
                for (int wz = -1; wz <= 1; wz += 2)
                    d.AddCylinderOriented(mc + new Vector3(wx * 0.32f - 0.04f, 0.11f, wz * 0.26f), mc + new Vector3(wx * 0.32f + 0.04f, 0.11f, wz * 0.26f), 0.11f, 0.11f, 10, SwSteel);
            d.AddSphere(mc + new Vector3(-0.10f, 0.64f, 0.04f), 0.18f, 8, 6, SwWarmStone, 0.8f);
            d.AddSphere(mc + new Vector3( 0.14f, 0.66f, -0.06f), 0.15f, 7, 5, SwGlowCrystal, 0.9f, true);

            // Stone crate & miner's lantern tucked in far back-left corner (zero portal collision!)
            d.AddBeveledBox(new Vector3(-1.32f, 0.44f, 1.48f), new Vector3(0.48f, 0.42f, 0.48f), Quaternion.identity, SwChestnut, 0.02f);
            d.AddGlowingLantern(new Vector3(-1.32f, 0.78f, 1.48f), 0.76f, SwGlowWarmLamp);
            return d;
        }

        private static MeshDraft BuildWheatFarmInterior()
        {
            var d = new MeshDraft();
            // No oversized wood slab over the plowed farm soil — crisp crop harvest baskets & sheaves only
            for (int row = -1; row <= 1; row++)
            {
                Vector3 f = new Vector3(row * 1.35f, 0.10f, 0.85f);
                for (int k = -1; k <= 1; k++)
                {
                    Vector3 stalk = f + new Vector3(0f, 0.02f, k * 0.48f);
                    d.AddCylinder(stalk, 0.14f, 0.24f, 0.60f, 8, SwWheatGold);
                    d.AddSphere(stalk + new Vector3(0f, 0.60f, 0f), 0.19f, 8, 6, SwToastGold, 0.72f);
                }
            }

            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 bk = new Vector3(i * 2.28f, 0.10f, -0.78f);
                d.AddCylinder(bk, 0.28f, 0.34f, 0.40f, 10, SwHoneyOak);
                d.AddSphere(bk + new Vector3(0f, 0.42f, 0f), 0.28f, 9, 6, SwWheatGold, 0.55f);
            }
            return d;
        }

        private static MeshDraft BuildOrchardInterior()
        {
            var d = new MeshDraft();
            // Low-profile berry trellises & harvest crates positioned safely inside the open orchard courtyard
            for (int s = -1; s <= 1; s++)
            {
                Vector3 tr = new Vector3(s * 1.48f, 0.08f, 0.55f);
                d.AddBox(tr + new Vector3(-0.46f, 0.56f, 0f), new Vector3(0.08f, 1.12f, 0.08f), Quaternion.identity, SwChestnut);
                d.AddBox(tr + new Vector3( 0.46f, 0.56f, 0f), new Vector3(0.08f, 1.12f, 0.08f), Quaternion.identity, SwChestnut);
                d.AddBox(tr + new Vector3(0f, 0.45f, 0f), new Vector3(1.02f, 0.06f, 0.06f), Quaternion.identity, SwHoneyOak);
                d.AddBox(tr + new Vector3(0f, 0.92f, 0f), new Vector3(1.02f, 0.06f, 0.06f), Quaternion.identity, SwHoneyOak);
                d.AddSphere(tr + new Vector3(0f, 0.68f, 0f), 0.38f, 9, 7, SwLeafFresh, 0.85f);
                d.AddSphere(tr + new Vector3(-0.22f, 0.72f, -0.26f), 0.10f, 7, 5, SwBerryPink);
                d.AddSphere(tr + new Vector3( 0.18f, 0.58f, -0.26f), 0.10f, 7, 5, SwBerryPink);
                d.AddSphere(tr + new Vector3( 0.04f, 0.86f, -0.24f), 0.09f, 7, 5, SwBerryPink);
            }
            // Berry harvest crates tucked neatly at outer sides out of walking aisles
            d.AddBeveledBox(new Vector3(-2.08f, 0.28f, -1.45f), new Vector3(0.72f, 0.40f, 0.52f), Quaternion.identity, SwGoldenPine, 0.02f);
            d.AddSphere(new Vector3(-2.08f, 0.50f, -1.45f), 0.24f, 8, 6, SwBerryPink, 0.52f);
            d.AddBeveledBox(new Vector3( 2.08f, 0.28f, -1.45f), new Vector3(0.72f, 0.40f, 0.52f), Quaternion.identity, SwGoldenPine, 0.02f);
            d.AddSphere(new Vector3( 2.08f, 0.50f, -1.45f), 0.24f, 8, 6, SwBerryPink, 0.52f);
            return d;
        }

        private static MeshDraft BuildDairyRanchInterior()
        {
            var d = new MeshDraft();
            // No oversized wood slab over the ranch pasture — snug barn/pen props only
            Vector3 tr = new Vector3(-0.95f, 0.12f, 1.05f);
            d.AddBeveledBox(tr + new Vector3(0f, 0.30f, 0f), new Vector3(1.58f, 0.42f, 0.66f), Quaternion.identity, SwChestnut, 0.03f);
            d.AddBeveledBox(tr + new Vector3(0f, 0.50f, 0f), new Vector3(1.42f, 0.14f, 0.48f), Quaternion.identity, SwWheatGold, 0.03f);

            // Stacked golden hay bales
            d.AddBeveledBox(new Vector3(-1.25f, 0.36f, 1.85f), new Vector3(0.95f, 0.52f, 0.66f), Quaternion.Euler(0f, 8f, 0f), SwToastGold, 0.05f);
            d.AddBeveledBox(new Vector3(-0.25f, 0.36f, 1.90f), new Vector3(0.95f, 0.52f, 0.66f), Quaternion.Euler(0f, -6f, 0f), SwWheatGold, 0.05f);
            d.AddBeveledBox(new Vector3(-0.75f, 0.86f, 1.88f), new Vector3(0.92f, 0.50f, 0.64f), Quaternion.Euler(0f, 4f, 0f), SwToastGold, 0.05f);

            // Shiny silver milk churns + milking stool tucked cleanly out of slot zone
            for (int i = 0; i < 3; i++)
            {
                Vector3 ch = new Vector3(0.75f + i * 0.40f, 0.12f, 1.15f + (i % 2) * 0.26f);
                d.AddCylinder(ch, 0.15f, 0.14f, 0.44f, 10, SwSteel);
                d.AddCylinder(ch + new Vector3(0f, 0.44f, 0f), 0.13f, 0.10f, 0.13f, 10, SwSteel);
                d.AddCylinder(ch + new Vector3(0f, 0.57f, 0f), 0.10f, 0.10f, 0.045f, 10, SwBrassGold);
            }
            d.AddStool(new Vector3(1.58f, 0.12f, 0.65f), SwHoneyOak, SwCreamWood);
            return d;
        }

        private static MeshDraft BuildCraftWorkshopInterior()
        {
            var d = new MeshDraft();
            d.AddFloorPlanks(4.35f, 1.95f, 0.85f, 0.22f, 9, SwHoneyOak, SwChestnut, SwDarkWalnut);

            // Glowing stone kiln/furnace tucked back (x=-1.52, z=1.38)
            Vector3 kiln = new Vector3(-1.52f, 0.22f, 1.38f);
            d.AddBeveledBox(kiln + new Vector3(0f, 0.52f, 0f), new Vector3(1.16f, 1.04f, 0.84f), Quaternion.identity, SwWarmStone, 0.04f);
            d.AddArchVault(kiln + new Vector3(0f, 0.30f, -0.30f), 0.66f, 0.48f, 0.34f, 0.10f, 8, SwBrickDark);
            d.AddBox(kiln + new Vector3(0f, 0.42f, -0.24f), new Vector3(0.46f, 0.28f, 0.30f), Quaternion.identity, SwGlowEmber, true);
            d.AddBeveledBox(kiln + new Vector3(0f, 1.28f, 0.08f), new Vector3(0.42f, 0.48f, 0.42f), Quaternion.identity, SwSlateGray, 0.03f);

            // Heavy iron anvil on oak stump tucked neatly back (x=-1.04, z=0.96 -> front z=0.68 -> >=0.58m clear of Slot 0)
            Vector3 anv = new Vector3(-1.04f, 0.22f, 0.96f);
            d.AddCylinder(anv, 0.28f, 0.26f, 0.42f, 10, SwBarkBrown);
            d.AddBeveledBox(anv + new Vector3(0f, 0.56f, 0f), new Vector3(0.54f, 0.20f, 0.28f), Quaternion.identity, SwIron, 0.02f);
            d.AddCylinderOriented(anv + new Vector3(0.22f, 0.58f, 0f), anv + new Vector3(0.50f, 0.60f, 0f), 0.09f, 0.028f, 8, SwIron);

            // Long carpenter's workbench tucked back (x=0.92, z=1.34, front z=0.98 -> >=0.62m clear of Slot 1)
            Vector3 wb = new Vector3(0.92f, 0.22f, 1.34f);
            d.AddBeveledBox(wb + new Vector3(0f, 0.72f, 0f), new Vector3(1.80f, 0.11f, 0.72f), Quaternion.identity, SwGoldenPine, 0.02f);
            for (int lx = -1; lx <= 1; lx += 2)
                for (int lz = -1; lz <= 1; lz += 2)
                    d.AddBox(wb + new Vector3(lx * 0.76f, 0.36f, lz * 0.26f), new Vector3(0.11f, 0.68f, 0.11f), Quaternion.identity, SwDarkWalnut);
            d.AddBox(wb + new Vector3(-0.28f, 0.79f, 0f), new Vector3(0.64f, 0.03f, 0.44f), Quaternion.Euler(0f, 8f, 0f), SwQuiltSky);
            d.AddBox(wb + new Vector3( 0.56f, 0.79f, -0.28f), new Vector3(0.20f, 0.17f, 0.17f), Quaternion.identity, SwIron);
            d.AddCylinderOriented(wb + new Vector3(0.18f, 0.81f, -0.06f), wb + new Vector3(0.38f, 0.81f, 0.16f), 0.03f, 0.03f, 7, SwChestnut);
            d.AddBox(wb + new Vector3(0.38f, 0.83f, 0.16f), new Vector3(0.15f, 0.085f, 0.085f), Quaternion.Euler(0f, 38f, 0f), SwSteel);

            // Crate tucked cleanly in back-right corner (leaving front floor 100% open!)
            d.AddBeveledBox(new Vector3(1.86f, 0.46f, 1.46f), new Vector3(0.48f, 0.46f, 0.48f), Quaternion.identity, SwCedarWarm, 0.03f);
            d.AddGlowingLantern(new Vector3(0.05f, 1.62f, 1.48f), 0.90f, SwGlowWarmLamp);
            return d;
        }

        private static MeshDraft BuildFineCraftFactoryInterior()
        {
            var d = new MeshDraft();
            d.AddFloorPlanks(4.65f, 2.65f, 0.85f, 0.22f, 9, SwCreamWood, SwHoneyOak, SwDarkWalnut);
            d.AddWovenRug(new Vector3(0.05f, 0.226f, 0.28f), 2.30f, 1.05f, SwQuiltSky, SwLinenWhite);

            // Precision artisan kiln tucked back (x=-1.42, z=1.66, front z=1.18)
            Vector3 kiln = new Vector3(-1.42f, 0.22f, 1.66f);
            d.AddBeveledBox(kiln + new Vector3(0f, 0.58f, 0f), new Vector3(1.30f, 1.16f, 0.92f), Quaternion.identity, SwTerracotta, 0.05f);
            d.AddArchVault(kiln + new Vector3(0f, 0.36f, -0.34f), 0.74f, 0.54f, 0.36f, 0.11f, 8, SwWarmStone);
            d.AddBox(kiln + new Vector3(0f, 0.48f, -0.28f), new Vector3(0.52f, 0.32f, 0.30f), Quaternion.identity, SwGlowEmber, true);

            // Central precision drafting bench tucked back (x=0.08, z=1.56, front z=1.15)
            Vector3 wb = new Vector3(0.08f, 0.22f, 1.56f);
            d.AddBeveledBox(wb + new Vector3(0f, 0.72f, 0f), new Vector3(1.52f, 0.11f, 0.78f), Quaternion.identity, SwGoldenPine, 0.02f);
            d.AddBox(wb + new Vector3(-0.62f, 0.36f, 0f), new Vector3(0.13f, 0.68f, 0.60f), Quaternion.identity, SwDarkWalnut);
            d.AddBox(wb + new Vector3( 0.62f, 0.36f, 0f), new Vector3(0.13f, 0.68f, 0.60f), Quaternion.identity, SwDarkWalnut);
            d.AddBox(wb + new Vector3(0f, 0.79f, 0f), new Vector3(0.80f, 0.03f, 0.50f), Quaternion.identity, SwQuiltSky);
            d.AddCylinder(wb + new Vector3(0.52f, 0.78f, 0.14f), 0.095f, 0.07f, 0.21f, 10, SwBrassGold);

            // Ceramic glazing wheel tucked back (x=1.54, z=1.44, front z=1.05)
            Vector3 glz = new Vector3(1.54f, 0.22f, 1.44f);
            d.AddBeveledBox(glz + new Vector3(0f, 0.34f, 0f), new Vector3(0.98f, 0.68f, 0.74f), Quaternion.identity, SwCedarWarm, 0.03f);
            d.AddCylinder(glz + new Vector3(-0.16f, 0.70f, 0f), 0.24f, 0.24f, 0.055f, 12, SwSteel);
            d.AddCylinder(glz + new Vector3(-0.16f, 0.76f, 0f), 0.11f, 0.08f, 0.23f, 10, SwQuiltMint);
            d.AddCylinder(glz + new Vector3( 0.24f, 0.70f, 0.10f), 0.12f, 0.085f, 0.26f, 10, SwBerryPink);

            d.AddGlowingLantern(new Vector3(0.08f, 1.72f, 1.72f), 0.92f, SwGlowWarmLamp);
            d.AddPottedPlant(new Vector3(-2.00f, 0.22f, 1.62f), 0.72f);
            return d;
        }

        private static MeshDraft BuildResearchInstituteInterior()
        {
            var d = new MeshDraft();
            d.AddFloorPlanks(4.35f, 1.95f, 0.85f, 0.22f, 9, SwDarkWalnut, SwChestnut, SwBrassGold);
            d.AddCylinder(new Vector3(0f, 0.226f, 0.46f), 0.84f, 0.84f, 0.018f, 20, SwSlateBlue);
            d.AddCylinder(new Vector3(0f, 0.240f, 0.46f), 0.66f, 0.66f, 0.014f, 20, SwQuiltLavender);

            // Brass star-gazing telescope on tripod tucked back (x=-1.28, z=1.24, front foot z=0.86)
            Vector3 tel = new Vector3(-1.28f, 0.22f, 1.24f);
            Vector3 pivot = tel + new Vector3(0f, 0.94f, 0f);
            for (int k = 0; k < 3; k++)
            {
                float ang = k * Mathf.PI * 2f / 3f + 0.4f;
                Vector3 foot = tel + new Vector3(Mathf.Cos(ang) * 0.36f, 0f, Mathf.Sin(ang) * 0.36f);
                d.AddCylinderOriented(foot, pivot, 0.04f, 0.034f, 7, SwChestnut);
            }
            d.AddSphere(pivot, 0.08f, 8, 6, SwBrassGold);
            Vector3 eyeEnd = pivot + new Vector3(0.24f, -0.15f, -0.38f);
            Vector3 skyEnd = pivot + new Vector3(-0.34f, 0.50f, 0.58f);
            d.AddCylinderOriented(eyeEnd, skyEnd, 0.07f, 0.14f, 12, SwBrassGold);
            d.AddCylinderOriented(skyEnd, skyEnd + (skyEnd - eyeEnd).normalized * 0.07f, 0.14f, 0.14f, 12, SwGlowCrystal, true);

            // Star-chart desk tucked back (x=0.98, z=1.32, front face z=0.94)
            Vector3 dsk = new Vector3(0.98f, 0.22f, 1.32f);
            d.AddBeveledBox(dsk + new Vector3(0f, 0.70f, 0f), new Vector3(1.44f, 0.09f, 0.74f), Quaternion.identity, SwHoneyOak, 0.02f);
            d.AddBox(dsk + new Vector3(-0.58f, 0.34f, 0f), new Vector3(0.22f, 0.66f, 0.58f), Quaternion.identity, SwDarkWalnut);
            d.AddBox(dsk + new Vector3( 0.58f, 0.34f, 0f), new Vector3(0.22f, 0.66f, 0.58f), Quaternion.identity, SwDarkWalnut);
            d.AddBox(dsk + new Vector3(-0.18f, 0.76f, -0.04f), new Vector3(0.64f, 0.03f, 0.42f), Quaternion.Euler(0f, -6f, 0f), SwFlourCream);
            d.AddCylinder(dsk + new Vector3(0.36f, 0.76f, 0.04f), 0.12f, 0.07f, 0.14f, 10, SwBrassGold);
            d.AddSphere(dsk + new Vector3(0.36f, 1.06f, 0.04f), 0.18f, 12, 9, SwGlowCrystal, 1.0f, true);

            d.AddBookshelf(new Vector3(-0.15f, 0.22f, 1.62f), 1.00f, 1.44f, 0.32f, 0f);
            d.AddGlowingLantern(new Vector3(-0.15f, 1.74f, 1.52f), 0.84f, SwGlowWarmLamp);
            return d;
        }

        private static MeshDraft BuildCottageInterior()
        {
            var d = new MeshDraft();
            d.AddFloorPlanks(3.05f, 1.95f, 0.85f, 0.22f, 7, SwHoneyOak, SwGoldenPine, SwChestnut);
            d.AddWovenRug(new Vector3(0.05f, 0.226f, 0.34f), 1.40f, 0.78f, SwQuiltLavender, SwLinenWhite);

            // Cozy quilted bed (x=-0.84, z=1.04, quilt top y=0.74, nightstand tucked back-center)
            d.AddCozyBed(new Vector3(-0.84f, 0.22f, 1.04f), 0f, SwQuiltCoral, nightstandOffsetX: 0.86f, nightstandOffsetZ: 0.50f);

            // Round tea table tucked back-right (x=0.92, z=1.00, front edge z=0.60 -> >=0.56m clear of Slot 1)
            Vector3 tbl = new Vector3(0.92f, 0.22f, 1.00f);
            d.AddCylinder(tbl, 0.18f, 0.085f, 0.07f, 10, SwChestnut);
            d.AddCylinder(tbl + new Vector3(0f, 0.07f, 0f), 0.05f, 0.05f, 0.46f, 8, SwChestnut);
            d.AddCylinder(tbl + new Vector3(0f, 0.53f, 0f), 0.40f, 0.40f, 0.06f, 14, SwCreamWood);
            d.AddSphere(tbl + new Vector3(0f, 0.67f, 0.03f), 0.11f, 10, 7, SwQuiltMint, 0.85f);
            d.AddCylinder(tbl + new Vector3(-0.16f, 0.59f, -0.09f), 0.048f, 0.056f, 0.085f, 8, SwLinenWhite);
            d.AddCylinder(tbl + new Vector3( 0.16f, 0.59f, -0.09f), 0.048f, 0.056f, 0.085f, 8, SwLinenWhite);

            d.AddBookshelf(new Vector3(0.92f, 0.22f, 1.60f), 0.94f, 1.24f, 0.32f, 0f);
            d.AddPottedPlant(new Vector3(-1.32f, 0.22f, 1.56f), 0.64f);
            return d;
        }

        private static MeshDraft BuildApartmentInterior()
        {
            var d = new MeshDraft();
            d.AddFloorPlanks(4.35f, 1.95f, 0.85f, 0.22f, 9, SwGoldenPine, SwCreamWood, SwHoneyOak);
            d.AddWovenRug(new Vector3(0f, 0.226f, 0.32f), 1.65f, 0.78f, SwQuiltMint, SwLinenWhite);

            d.AddCozyBed(new Vector3(-1.42f, 0.22f, 1.04f), 0f, SwQuiltCoral, nightstandOffsetX: 0.78f, nightstandOffsetZ: 0.52f);
            d.AddCozyBed(new Vector3( 1.42f, 0.22f, 1.04f), 0f, SwQuiltSky,   nightstandOffsetX: -0.78f, nightstandOffsetZ: 0.52f);

            // Compact central lounge table tucked back (z=0.96, front edge z=0.70 -> >=0.58m clear of Slot 2)
            Vector3 tbl = new Vector3(0f, 0.22f, 0.96f);
            d.AddBeveledBox(tbl + new Vector3(0f, 0.42f, 0f), new Vector3(0.80f, 0.08f, 0.52f), Quaternion.identity, SwHoneyOak, 0.02f);
            d.AddBox(tbl + new Vector3(-0.32f, 0.21f, 0f), new Vector3(0.08f, 0.40f, 0.40f), Quaternion.identity, SwChestnut);
            d.AddBox(tbl + new Vector3( 0.32f, 0.21f, 0f), new Vector3(0.08f, 0.40f, 0.40f), Quaternion.identity, SwChestnut);
            d.AddSphere(tbl + new Vector3(0f, 0.54f, 0f), 0.11f, 9, 7, SwBerryPink, 0.85f);

            d.AddBookshelf(new Vector3(0f, 0.22f, 1.60f), 1.04f, 1.32f, 0.32f, 0f);
            return d;
        }

        private static MeshDraft BuildGardenVillaInterior()
        {
            var d = new MeshDraft();
            d.AddFloorPlanks(4.65f, 2.65f, 0.85f, 0.22f, 9, SwCreamWood, SwGoldenPine, SwCedarWarm);
            d.AddWovenRug(new Vector3(0f, 0.226f, 0.22f), 2.40f, 1.15f, SwQuiltLavender, SwRugMustard);

            d.AddCozyBed(new Vector3(-1.40f, 0.22f, 1.38f), 0f, SwQuiltCoral, nightstandOffsetX: 0.78f, nightstandOffsetZ: 0.52f);
            d.AddCozyBed(new Vector3( 1.40f, 0.22f, 1.38f), 0f, SwQuiltMint,  nightstandOffsetX: -0.78f, nightstandOffsetZ: 0.52f);

            // Conservatory tea table centered cleanly at z=0.85 (radius 0.50 -> wide clearance to all slots!)
            Vector3 tbl = new Vector3(0f, 0.22f, 0.85f);
            d.AddCylinder(tbl, 0.22f, 0.10f, 0.08f, 12, SwChestnut);
            d.AddCylinder(tbl + new Vector3(0f, 0.08f, 0f), 0.065f, 0.065f, 0.48f, 10, SwChestnut);
            d.AddCylinder(tbl + new Vector3(0f, 0.56f, 0f), 0.50f, 0.50f, 0.07f, 16, SwLinenWhite);
            d.AddSphere(tbl + new Vector3(0f, 0.70f, 0f), 0.12f, 10, 7, SwBrassGold, 0.85f);

            d.AddBookshelf(new Vector3(0f, 0.22f, 1.96f), 1.18f, 1.40f, 0.34f, 0f);
            d.AddPottedPlant(new Vector3(-1.98f, 0.22f, 1.92f), 0.76f);
            d.AddPottedPlant(new Vector3( 1.98f, 0.22f, 1.92f), 0.76f);
            return d;
        }

        private static MeshDraft BuildTownPlazaInterior()
        {
            var d = new MeshDraft();
            // Front-apron ceremonial bell stand & glowing lanterns (keeps central monument clear!)
            Vector3 bell = new Vector3(0f, 0.08f, -2.05f);
            d.AddBeveledBox(bell + new Vector3(0f, 0.10f, 0f), new Vector3(1.55f, 0.20f, 0.72f), Quaternion.identity, SwWarmStone, 0.03f);
            d.AddBox(bell + new Vector3(-0.56f, 0.96f, 0f), new Vector3(0.14f, 1.56f, 0.14f), Quaternion.identity, SwChestnut);
            d.AddBox(bell + new Vector3( 0.56f, 0.96f, 0f), new Vector3(0.14f, 1.56f, 0.14f), Quaternion.identity, SwChestnut);
            d.AddBeveledBox(bell + new Vector3(0f, 1.78f, 0f), new Vector3(1.52f, 0.18f, 0.34f), Quaternion.identity, SwTerracotta, 0.04f);
            d.AddCylinder(bell + new Vector3(0f, 1.06f, 0f), 0.32f, 0.16f, 0.48f, 14, SwBrassGold);
            d.AddSphere(bell + new Vector3(0f, 1.02f, 0f), 0.10f, 8, 6, SwCopper);

            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 p = new Vector3(s * 1.95f, 0.08f, -2.15f);
                d.AddCylinder(p, 0.22f, 0.18f, 0.92f, 10, SwWarmStone);
                d.AddGlowingLantern(p + new Vector3(0f, 1.08f, 0f), 0.90f, SwGlowWarmLamp);
            }
            return d;
        }

        private static MeshDraft BuildWarehouseInterior()
        {
            var d = new MeshDraft();
            d.AddFloorPlanks(3.05f, 1.95f, 0.85f, 0.22f, 7, SwSawdust, SwHoneyOak, SwDarkWalnut);

            d.AddBeveledBox(new Vector3(-0.98f, 0.52f, 1.38f), new Vector3(0.72f, 0.58f, 0.72f), Quaternion.Euler(0f, 6f, 0f), SwCedarWarm, 0.03f);
            d.AddBeveledBox(new Vector3(-0.26f, 0.52f, 1.44f), new Vector3(0.66f, 0.58f, 0.66f), Quaternion.Euler(0f, -8f, 0f), SwGoldenPine, 0.03f);
            d.AddBeveledBox(new Vector3(-0.68f, 1.08f, 1.42f), new Vector3(0.64f, 0.54f, 0.64f), Quaternion.Euler(0f, 12f, 0f), SwHoneyOak, 0.03f);
            d.AddCylinder(new Vector3(-1.26f, 0.22f, 0.96f), 0.22f, 0.22f, 0.58f, 12, SwChestnut);

            Vector3 dsk = new Vector3(0.84f, 0.22f, 1.32f);
            d.AddBeveledBox(dsk + new Vector3(0f, 0.70f, 0f), new Vector3(1.18f, 0.09f, 0.66f), Quaternion.identity, SwHoneyOak, 0.02f);
            d.AddBox(dsk + new Vector3(-0.46f, 0.35f, 0f), new Vector3(0.12f, 0.66f, 0.52f), Quaternion.identity, SwDarkWalnut);
            d.AddBox(dsk + new Vector3( 0.46f, 0.35f, 0f), new Vector3(0.12f, 0.66f, 0.52f), Quaternion.identity, SwDarkWalnut);
            d.AddBox(dsk + new Vector3(-0.12f, 0.76f, 0f), new Vector3(0.48f, 0.04f, 0.36f), Quaternion.identity, SwFlourCream);
            d.AddGlowingLantern(dsk + new Vector3(0.36f, 0.90f, 0.10f), 0.72f, SwGlowWarmLamp);
            return d;
        }

        private static MeshDraft BuildArcadeInterior()
        {
            var d = new MeshDraft();
            d.AddFloorPlanks(4.65f, 2.65f, 0.85f, 0.22f, 9, SwQuiltSky, SwCreamWood, SwQuiltCoral);
            d.AddWovenRug(new Vector3(0f, 0.226f, 0.30f), 2.60f, 1.05f, SwQuiltLavender, SwButterYellow);

            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 cm = new Vector3(s * 1.34f, 0.22f, 1.56f);
                d.AddBeveledBox(cm + new Vector3(0f, 0.44f, 0f), new Vector3(1.04f, 0.88f, 0.84f), Quaternion.identity, s < 0 ? SwQuiltCoral : SwQuiltMint, 0.04f);
                d.AddBox(cm + new Vector3(0f, 1.18f, 0f), new Vector3(0.92f, 0.60f, 0.72f), Quaternion.identity, SwGlowSteam, true);
                d.AddBeveledBox(cm + new Vector3(0f, 1.58f, 0f), new Vector3(1.08f, 0.22f, 0.86f), Quaternion.identity, SwGlowRose, 0.03f, true);
                d.AddSphere(cm + new Vector3(-0.18f, 1.00f, 0f), 0.15f, 8, 6, SwButterYellow);
                d.AddSphere(cm + new Vector3( 0.18f, 1.00f, 0.05f), 0.15f, 8, 6, SwBlossomPink);
            }
            // Prize counter tucked in line with cabinets (z=1.48, front face z=1.18 -> wide open front floor!)
            d.AddBeveledBox(new Vector3(0f, 0.56f, 1.48f), new Vector3(1.22f, 0.68f, 0.58f), Quaternion.identity, SwCreamWood, 0.03f);
            d.AddSphere(new Vector3(-0.28f, 1.04f, 1.48f), 0.15f, 8, 6, SwQuiltCoral);
            d.AddSphere(new Vector3( 0.28f, 1.04f, 1.48f), 0.15f, 8, 6, SwQuiltMint);
            return d;
        }

        // =========================================================================
        // 6 RICH PACK4 VILLAGE CENTERPIECE LANDMARK PREFABS
        // =========================================================================

        private static MeshDraft BuildVillageStoneWellArch()
        {
            var d = new MeshDraft();
            // Stepped cobble plinth
            d.AddCylinder(Vector3.zero, 1.55f, 1.48f, 0.16f, 16, SwWarmStone);
            // Circular stone well wall (ring of beveled stone blocks)
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 0.88f, 0.56f, Mathf.Sin(a) * 0.88f);
                d.AddBeveledBox(p, new Vector3(0.46f, 0.78f, 0.34f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f), i % 3 == 0 ? SwSlateGray : SwWarmStone, 0.04f);
            }
            // Shimmering water disc inside well
            d.AddCylinder(new Vector3(0f, 0.58f, 0f), 0.74f, 0.74f, 0.05f, 14, SwQuiltSky);
            // Twin sturdy oak posts
            d.AddBox(new Vector3(-0.98f, 1.46f, 0f), new Vector3(0.18f, 2.35f, 0.18f), Quaternion.identity, SwChestnut);
            d.AddBox(new Vector3( 0.98f, 1.46f, 0f), new Vector3(0.18f, 2.35f, 0.18f), Quaternion.identity, SwChestnut);
            // Windlass axle & hanging wooden bucket
            d.AddCylinderOriented(new Vector3(-1.12f, 1.82f, 0f), new Vector3(1.18f, 1.82f, 0f), 0.06f, 0.06f, 8, SwDarkWalnut);
            d.AddCylinderOriented(new Vector3(0f, 1.82f, 0f), new Vector3(0f, 1.24f, 0f), 0.025f, 0.025f, 6, SwSawdust);
            d.AddCylinder(new Vector3(0f, 0.96f, 0f), 0.20f, 0.25f, 0.34f, 10, SwCedarWarm);
            // Pitched terracotta shingle canopy
            d.AddBeveledBox(new Vector3(0f, 2.74f, -0.58f), new Vector3(2.45f, 0.16f, 1.45f), Quaternion.Euler(32f, 0f, 0f), SwTerracotta, 0.04f);
            d.AddBeveledBox(new Vector3(0f, 2.74f,  0.58f), new Vector3(2.45f, 0.16f, 1.45f), Quaternion.Euler(-32f, 0f, 0f), SwTerracotta, 0.04f);
            d.AddBeveledBox(new Vector3(0f, 3.16f, 0f), new Vector3(2.56f, 0.22f, 0.26f), Quaternion.identity, SwBrickDark, 0.04f);
            // Hanging lantern & mossy flower tuft
            d.AddGlowingLantern(new Vector3(0f, 2.48f, -0.82f), 1.0f, SwGlowWarmLamp);
            d.AddPottedPlant(new Vector3(-1.26f, 0.14f, -0.62f), 0.82f);
            return d;
        }

        private static MeshDraft BuildVillageNoticeGazebo()
        {
            var d = new MeshDraft();
            d.AddCylinder(Vector3.zero, 2.10f, 2.00f, 0.18f, 6, SwWarmStone);
            d.AddCylinder(new Vector3(0f, 0.18f, 0f), 1.86f, 1.86f, 0.08f, 6, SwHoneyOak);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Vector3 post = new Vector3(Mathf.Cos(a) * 1.64f, 1.42f, Mathf.Sin(a) * 1.64f);
                d.AddCylinder(new Vector3(post.x, 0.24f, post.z), 0.11f, 0.10f, 2.38f, 8, SwChestnut);
            }
            // Hexagonal shingled gazebo roof
            d.AddCylinder(new Vector3(0f, 2.58f, 0f), 2.38f, 0.24f, 1.18f, 6, SwTerracotta);
            d.AddSphere(new Vector3(0f, 3.84f, 0f), 0.22f, 10, 7, SwBrassGold);
            // Village notice bulletin board in center
            d.AddBeveledBox(new Vector3(0f, 1.28f, 0.35f), new Vector3(1.48f, 1.05f, 0.14f), Quaternion.identity, SwDarkWalnut, 0.03f);
            d.AddBox(new Vector3(0f, 1.28f, 0.27f), new Vector3(1.26f, 0.84f, 0.04f), Quaternion.identity, SwGoldenPine);
            // Colorful pinned parchment flyers
            d.AddBox(new Vector3(-0.34f, 1.40f, 0.24f), new Vector3(0.32f, 0.36f, 0.03f), Quaternion.Euler(0f, 0f, 5f), SwFlourCream);
            d.AddBox(new Vector3( 0.18f, 1.38f, 0.24f), new Vector3(0.30f, 0.34f, 0.03f), Quaternion.Euler(0f, 0f, -7f), SwButterYellow);
            d.AddBox(new Vector3(-0.08f, 1.02f, 0.24f), new Vector3(0.38f, 0.26f, 0.03f), Quaternion.Euler(0f, 0f, 3f), SwBlossomPink);
            d.AddGlowingLantern(new Vector3(0f, 2.34f, -0.35f), 1.05f, SwGlowWarmLamp);
            return d;
        }

        private static MeshDraft BuildVillageClockArchway()
        {
            var d = new MeshDraft();
            // Twin stone piers (wide 3.6m clear passage for village avenue!)
            for (int s = -1; s <= 1; s += 2)
            {
                d.AddBeveledBox(new Vector3(s * 2.05f, 0.72f, 0f), new Vector3(0.86f, 1.44f, 0.86f), Quaternion.identity, SwWarmStone, 0.05f);
                d.AddBeveledBox(new Vector3(s * 2.05f, 2.38f, 0f), new Vector3(0.46f, 2.10f, 0.46f), Quaternion.identity, SwChestnut, 0.04f);
                d.AddPottedPlant(new Vector3(s * 2.05f, 0f, -0.72f), 0.92f);
            }
            // Overhead timber beam & curved gable roof
            d.AddBeveledBox(new Vector3(0f, 3.38f, 0f), new Vector3(4.95f, 0.38f, 0.62f), Quaternion.identity, SwDarkWalnut, 0.04f);
            d.AddBeveledBox(new Vector3(0f, 4.18f, -0.45f), new Vector3(5.30f, 0.18f, 1.25f), Quaternion.Euler(28f, 0f, 0f), SwTerracotta, 0.04f);
            d.AddBeveledBox(new Vector3(0f, 4.18f,  0.45f), new Vector3(5.30f, 0.18f, 1.25f), Quaternion.Euler(-28f, 0f, 0f), SwTerracotta, 0.04f);
            // Glowing double-sided village clockface
            d.AddCylinderOriented(new Vector3(0f, 3.68f, -0.42f), new Vector3(0f, 3.68f, 0.42f), 0.62f, 0.62f, 18, SwBrassGold);
            d.AddCylinderOriented(new Vector3(0f, 3.68f, -0.46f), new Vector3(0f, 3.68f, 0.46f), 0.50f, 0.50f, 18, SwGlowClock, true);
            // Hanging lanterns
            d.AddGlowingLantern(new Vector3(-1.35f, 2.92f, 0f), 0.95f, SwGlowWarmLamp);
            d.AddGlowingLantern(new Vector3( 1.35f, 2.92f, 0f), 0.95f, SwGlowWarmLamp);
            return d;
        }

        private static MeshDraft BuildVillageFlowerCart()
        {
            var d = new MeshDraft();
            // Wooden cart bed
            d.AddBeveledBox(new Vector3(0f, 0.72f, 0f), new Vector3(1.85f, 0.42f, 1.12f), Quaternion.identity, SwHoneyOak, 0.03f);
            // Twin spoked wooden wheels
            for (int s = -1; s <= 1; s += 2)
            {
                d.AddCylinderOriented(new Vector3(0f, 0.44f, s * 0.64f - 0.05f), new Vector3(0f, 0.44f, s * 0.64f + 0.05f), 0.44f, 0.44f, 14, SwChestnut);
                d.AddCylinderOriented(new Vector3(0f, 0.44f, s * 0.64f - 0.07f), new Vector3(0f, 0.44f, s * 0.64f + 0.07f), 0.14f, 0.14f, 10, SwBrassGold);
            }
            // Pull handles & front support legs
            d.AddCylinderOriented(new Vector3(0.85f, 0.68f, -0.36f), new Vector3(1.55f, 0.74f, -0.42f), 0.045f, 0.04f, 7, SwDarkWalnut);
            d.AddCylinderOriented(new Vector3(0.85f, 0.68f,  0.36f), new Vector3(1.55f, 0.74f,  0.42f), 0.045f, 0.04f, 7, SwDarkWalnut);
            d.AddBox(new Vector3(-0.76f, 0.30f, -0.44f), new Vector3(0.09f, 0.60f, 0.09f), Quaternion.identity, SwDarkWalnut);
            d.AddBox(new Vector3(-0.76f, 0.30f,  0.44f), new Vector3(0.09f, 0.60f, 0.09f), Quaternion.identity, SwDarkWalnut);

            // Canopy posts & striped pastel awning
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    d.AddCylinder(new Vector3(sx * 0.84f, 0.88f, sz * 0.48f), 0.045f, 0.045f, 1.30f, 7, SwCreamWood);
            for (int i = -2; i <= 2; i++)
            {
                int sw = (i % 2 == 0) ? SwQuiltCoral : SwLinenWhite;
                d.AddBeveledBox(new Vector3(i * 0.42f, 2.24f, -0.34f), new Vector3(0.41f, 0.10f, 0.82f), Quaternion.Euler(18f, 0f, 0f), sw, 0.02f);
                d.AddBeveledBox(new Vector3(i * 0.42f, 2.24f,  0.34f), new Vector3(0.41f, 0.10f, 0.82f), Quaternion.Euler(-18f, 0f, 0f), sw, 0.02f);
            }

            // Overflowing flower pots
            int[] blooms = { SwBlossomPink, SwBlossomYellow, SwQuiltLavender, SwBerryPink, SwBlossomYellow };
            for (int i = 0; i < 5; i++)
            {
                float fx = -0.68f + i * 0.34f;
                float fz = (i % 2 == 0) ? -0.22f : 0.22f;
                d.AddCylinder(new Vector3(fx, 0.92f, fz), 0.13f, 0.16f, 0.20f, 8, SwTerracotta);
                d.AddSphere(new Vector3(fx, 1.22f, fz), 0.22f, 8, 6, SwLeafFresh, 0.85f);
                d.AddSphere(new Vector3(fx, 1.34f, fz), 0.16f, 8, 6, blooms[i], 0.78f);
            }
            d.AddGlowingLantern(new Vector3(0.92f, 1.98f, 0f), 0.78f, SwGlowWarmLamp);
            return d;
        }

        private static MeshDraft BuildVillageMillstonePlaza()
        {
            var d = new MeshDraft();
            d.AddCylinder(Vector3.zero, 1.85f, 1.78f, 0.22f, 16, SwWarmStone);
            d.AddCylinder(new Vector3(0f, 0.22f, 0f), 1.56f, 1.56f, 0.18f, 16, SwRichSoil);
            // Carved upright sandstone mill wheel
            d.AddCylinderOriented(new Vector3(0f, 1.02f, -0.22f), new Vector3(0f, 1.02f, 0.22f), 0.84f, 0.84f, 18, SwWarmStone);
            d.AddCylinderOriented(new Vector3(0f, 1.02f, -0.26f), new Vector3(0f, 1.02f, 0.26f), 0.22f, 0.22f, 10, SwChestnut);
            // Surrounding wildflower clusters
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 1.15f, 0.48f, Mathf.Sin(a) * 1.15f);
                d.AddSphere(p, 0.28f, 8, 6, i % 2 == 0 ? SwLeafFresh : SwLeafDeep, 0.75f);
                d.AddSphere(p + new Vector3(0f, 0.18f, 0f), 0.14f, 7, 5, i % 3 == 0 ? SwBlossomPink : (i % 3 == 1 ? SwBlossomYellow : SwQuiltLavender));
            }
            d.AddGlowingLantern(new Vector3(0f, 2.02f, 0f), 0.92f, SwGlowWarmLamp);
            return d;
        }

        private static MeshDraft BuildVillagePicnicPergola()
        {
            var d = new MeshDraft();
            d.AddBeveledBox(new Vector3(0f, 0.07f, 0f), new Vector3(3.40f, 0.14f, 2.60f), Quaternion.identity, SwWarmStone, 0.03f);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    d.AddBox(new Vector3(sx * 1.48f, 1.38f, sz * 1.08f), new Vector3(0.18f, 2.62f, 0.18f), Quaternion.identity, SwChestnut);
            // Pergola roof rafters & climbing vines
            for (int i = -3; i <= 3; i++)
                d.AddBox(new Vector3(i * 0.48f, 2.72f, 0f), new Vector3(0.11f, 0.14f, 2.55f), Quaternion.identity, SwHoneyOak);
            for (int i = -2; i <= 2; i++)
            {
                d.AddSphere(new Vector3(i * 0.62f, 2.86f, -0.52f), 0.34f, 8, 6, SwLeafFresh, 0.65f);
                d.AddSphere(new Vector3(i * 0.62f + 0.18f, 2.86f, 0.52f), 0.34f, 8, 6, SwLeafDeep, 0.65f);
                d.AddSphere(new Vector3(i * 0.62f, 2.98f, 0f), 0.16f, 7, 5, i % 2 == 0 ? SwBlossomPink : SwBlossomYellow);
            }
            // Picnic table + teapot + hanging fairy lanterns
            d.AddBeveledBox(new Vector3(0f, 0.78f, 0f), new Vector3(1.65f, 0.11f, 0.96f), Quaternion.identity, SwGoldenPine, 0.02f);
            d.AddBox(new Vector3(-0.62f, 0.40f, 0f), new Vector3(0.12f, 0.72f, 0.74f), Quaternion.identity, SwChestnut);
            d.AddBox(new Vector3( 0.62f, 0.40f, 0f), new Vector3(0.12f, 0.72f, 0.74f), Quaternion.identity, SwChestnut);
            d.AddBeveledBox(new Vector3(0f, 0.42f, -0.78f), new Vector3(1.50f, 0.10f, 0.36f), Quaternion.identity, SwHoneyOak, 0.02f);
            d.AddBeveledBox(new Vector3(0f, 0.42f,  0.78f), new Vector3(1.50f, 0.10f, 0.36f), Quaternion.identity, SwHoneyOak, 0.02f);
            d.AddSphere(new Vector3(0f, 0.94f, 0f), 0.15f, 9, 7, SwQuiltMint, 0.85f);
            d.AddGlowingLantern(new Vector3(-0.92f, 2.38f, 0f), 0.82f, SwGlowWarmLamp);
            d.AddGlowingLantern(new Vector3( 0.92f, 2.38f, 0f), 0.82f, SwGlowWarmLamp);
            return d;
        }

        // =========================================================================
        // STYLIZED PROCEDURAL MESH DRAFT (2 submeshes: 0=Lit, 1=Glow)
        // =========================================================================

        private sealed class MeshDraft
        {
            private readonly List<Vector3> _verts = new List<Vector3>(2048);
            private readonly List<Vector3> _norms = new List<Vector3>(2048);
            private readonly List<Vector2> _uvs = new List<Vector2>(2048);
            private readonly List<int> _litTris = new List<int>(4096);
            private readonly List<int> _glowTris = new List<int>(512);

            public bool HasGlow => _glowTris.Count > 0;

            private static Vector2 SwatchUV(int swatchIndex)
            {
                int idx = Mathf.Clamp(swatchIndex, 0, 63);
                int col = idx & 7;
                int row = idx >> 3;
                return new Vector2((col + 0.5f) / 8f, 1f - (row + 0.5f) / 8f);
            }

            private void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uv, bool glow)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-10f) return;
                n.Normalize();

                int start = _verts.Count;
                _verts.Add(a); _verts.Add(b); _verts.Add(c); _verts.Add(d);
                _norms.Add(n); _norms.Add(n); _norms.Add(n); _norms.Add(n);
                _uvs.Add(uv);  _uvs.Add(uv);  _uvs.Add(uv);  _uvs.Add(uv);

                var tris = glow ? _glowTris : _litTris;
                tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
                tris.Add(start); tris.Add(start + 2); tris.Add(start + 3);
            }

            private void AddTri(Vector3 a, Vector3 b, Vector3 c, Vector2 uv, bool glow)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-10f) return;
                n.Normalize();

                int start = _verts.Count;
                _verts.Add(a); _verts.Add(b); _verts.Add(c);
                _norms.Add(n); _norms.Add(n); _norms.Add(n);
                _uvs.Add(uv);  _uvs.Add(uv);  _uvs.Add(uv);

                var tris = glow ? _glowTris : _litTris;
                tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
            }

            public void AddBox(Vector3 center, Vector3 size, Quaternion rot, int swatch, bool glow = false)
            {
                Vector2 uv = SwatchUV(swatch);
                Vector3 h = size * 0.5f;
                Vector3[] p =
                {
                    new Vector3(-h.x, -h.y, -h.z), new Vector3( h.x, -h.y, -h.z),
                    new Vector3( h.x,  h.y, -h.z), new Vector3(-h.x,  h.y, -h.z),
                    new Vector3(-h.x, -h.y,  h.z), new Vector3( h.x, -h.y,  h.z),
                    new Vector3( h.x,  h.y,  h.z), new Vector3(-h.x,  h.y,  h.z)
                };
                for (int i = 0; i < 8; i++) p[i] = center + rot * p[i];

                // Counter-clockwise when viewed from outside -> Unity CW winding: (a,b,c) where cross(b-a, c-a) points OUT
                AddQuad(p[0], p[3], p[2], p[1], uv, glow); // -Z front
                AddQuad(p[5], p[6], p[7], p[4], uv, glow); // +Z back
                AddQuad(p[4], p[7], p[3], p[0], uv, glow); // -X left
                AddQuad(p[1], p[2], p[6], p[5], uv, glow); // +X right
                AddQuad(p[3], p[7], p[6], p[2], uv, glow); // +Y top
                AddQuad(p[4], p[0], p[1], p[5], uv, glow); // -Y bottom
            }

            public void AddBeveledBox(Vector3 center, Vector3 size, Quaternion rot, int swatch, float bevel = 0.03f, bool glow = false)
            {
                float b = Mathf.Min(bevel, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.24f);
                if (b <= 0.005f)
                {
                    AddBox(center, size, rot, swatch, glow);
                    return;
                }
                // Main core + chamfered top cap for crisp storybook rounded-top silhouette
                AddBox(center - rot * new Vector3(0f, b * 0.5f, 0f), new Vector3(size.x, size.y - b, size.z), rot, swatch, glow);
                Vector2 uv = SwatchUV(swatch);
                float hy = size.y * 0.5f;
                float y0 = hy - b;
                float hx0 = size.x * 0.5f;
                float hz0 = size.z * 0.5f;
                float hx1 = hx0 - b;
                float hz1 = hz0 - b;

                Vector3 T(float x, float y, float z) => center + rot * new Vector3(x, y, z);
                Vector3 b0 = T(-hx0, y0, -hz0), b1 = T(hx0, y0, -hz0), b2 = T(hx0, y0, hz0), b3 = T(-hx0, y0, hz0);
                Vector3 t0 = T(-hx1, hy, -hz1), t1 = T(hx1, hy, -hz1), t2 = T(hx1, hy, hz1), t3 = T(-hx1, hy, hz1);

                AddQuad(t0, t3, t2, t1, uv, glow); // top
                AddQuad(b0, t0, t1, b1, uv, glow); // -Z bevel
                AddQuad(b1, t1, t2, b2, uv, glow); // +X bevel
                AddQuad(b2, t2, t3, b3, uv, glow); // +Z bevel
                AddQuad(b3, t3, t0, b0, uv, glow); // -X bevel
            }

            public void AddCylinder(Vector3 baseCenter, float rBot, float rTop, float height, int segs, int swatch, bool glow = false)
            {
                AddCylinderOriented(baseCenter, baseCenter + Vector3.up * height, rBot, rTop, segs, swatch, glow);
            }

            public void AddCylinderOriented(Vector3 p0, Vector3 p1, float r0, float r1, int segs, int swatch, bool glow = false)
            {
                Vector3 axis = p1 - p0;
                float len = axis.magnitude;
                if (len < 1e-4f) return;
                axis /= len;

                Vector3 refUp = Mathf.Abs(Vector3.Dot(axis, Vector3.up)) > 0.92f ? Vector3.right : Vector3.up;
                Vector3 u = Vector3.Cross(refUp, axis).normalized;
                Vector3 v = Vector3.Cross(axis, u).normalized;
                Vector2 uv = SwatchUV(swatch);

                int s = Mathf.Max(5, segs);
                for (int i = 0; i < s; i++)
                {
                    float a0 = i * Mathf.PI * 2f / s;
                    float a1 = (i + 1) * Mathf.PI * 2f / s;
                    Vector3 d0 = u * Mathf.Cos(a0) + v * Mathf.Sin(a0);
                    Vector3 d1 = u * Mathf.Cos(a1) + v * Mathf.Sin(a1);

                    Vector3 b0 = p0 + d0 * r0;
                    Vector3 b1 = p0 + d1 * r0;
                    Vector3 t0 = p1 + d0 * r1;
                    Vector3 t1 = p1 + d1 * r1;

                    AddQuad(b0, b1, t1, t0, uv, glow);
                    if (r1 > 0.004f) AddTri(p1, t0, t1, uv, glow);
                    if (r0 > 0.004f) AddTri(p0, b1, b0, uv, glow);
                }
            }

            public void AddSphere(Vector3 center, float radius, int segU, int segV, int swatch, float scaleY = 1f, bool glow = false)
            {
                Vector2 uv = SwatchUV(swatch);
                int su = Mathf.Max(6, segU);
                int sv = Mathf.Max(4, segV);
                Vector3 P(int iu, int iv)
                {
                    float phi = iv * Mathf.PI / sv;
                    float theta = iu * Mathf.PI * 2f / su;
                    float sp = Mathf.Sin(phi);
                    return center + new Vector3(
                        Mathf.Cos(theta) * sp * radius,
                        Mathf.Cos(phi) * radius * scaleY,
                        Mathf.Sin(theta) * sp * radius);
                }

                for (int iv = 0; iv < sv; iv++)
                {
                    for (int iu = 0; iu < su; iu++)
                    {
                        Vector3 p00 = P(iu, iv);
                        Vector3 p10 = P(iu + 1, iv);
                        Vector3 p01 = P(iu, iv + 1);
                        Vector3 p11 = P(iu + 1, iv + 1);

                        if (iv == 0)
                            AddTri(p00, p11, p01, uv, glow);
                        else if (iv == sv - 1)
                            AddTri(p00, p10, p01, uv, glow);
                        else
                            AddQuad(p00, p10, p11, p01, uv, glow);
                    }
                }
            }

            public void AddArchVault(Vector3 baseCenter, float width, float height, float depth, float thickness, int segs, int swatch, bool glow = false)
            {
                float rxOut = width * 0.5f;
                float ryOut = height;
                float rxIn = Mathf.Max(0.12f, rxOut - thickness);
                float ryIn = Mathf.Max(0.12f, ryOut - thickness);
                float hz = depth * 0.5f;
                Vector2 uv = SwatchUV(swatch);

                int s = Mathf.Max(6, segs);
                for (int i = 0; i < s; i++)
                {
                    float a0 = Mathf.PI * i / s;
                    float a1 = Mathf.PI * (i + 1) / s;

                    Vector3 o0f = baseCenter + new Vector3(-Mathf.Cos(a0) * rxOut, Mathf.Sin(a0) * ryOut, -hz);
                    Vector3 o1f = baseCenter + new Vector3(-Mathf.Cos(a1) * rxOut, Mathf.Sin(a1) * ryOut, -hz);
                    Vector3 i0f = baseCenter + new Vector3(-Mathf.Cos(a0) * rxIn,  Mathf.Sin(a0) * ryIn,  -hz);
                    Vector3 i1f = baseCenter + new Vector3(-Mathf.Cos(a1) * rxIn,  Mathf.Sin(a1) * ryIn,  -hz);

                    Vector3 o0b = o0f + new Vector3(0f, 0f, depth);
                    Vector3 o1b = o1f + new Vector3(0f, 0f, depth);
                    Vector3 i0b = i0f + new Vector3(0f, 0f, depth);
                    Vector3 i1b = i1f + new Vector3(0f, 0f, depth);

                    AddQuad(o0f, o0b, o1b, o1f, uv, glow); // outer arch shell
                    AddQuad(i0f, i1f, i1b, i0b, uv, glow); // inner arch vault
                    AddQuad(i0f, o0f, o1f, i1f, uv, glow); // front arch rim
                    AddQuad(o0b, i0b, i1b, o1b, uv, glow); // back arch rim
                }
                // Solid back wall inside vault
                AddBox(baseCenter + new Vector3(0f, ryOut * 0.45f, hz - 0.06f), new Vector3(width * 0.92f, ryOut * 0.90f, 0.12f), Quaternion.identity, swatch, glow);
            }

            public void AddFloorPlanks(float width, float depth, float zCenter, float yTop, int plankCount, int swatchA, int swatchB, int trimSwatch)
            {
                float h = 0.07f;
                float yc = yTop - h * 0.5f;
                // Outer trim frame strictly inside the building room
                AddBox(new Vector3(0f, yc - 0.01f, zCenter), new Vector3(width + 0.12f, h, depth + 0.12f), Quaternion.identity, trimSwatch);
                int n = Mathf.Max(4, plankCount);
                float pw = width / n;
                for (int i = 0; i < n; i++)
                {
                    float px = -width * 0.5f + (i + 0.5f) * pw;
                    AddBox(new Vector3(px, yc, zCenter), new Vector3(pw - 0.022f, h, depth - 0.04f), Quaternion.identity, (i & 1) == 0 ? swatchA : swatchB);
                }
            }

            public void AddWovenRug(Vector3 center, float width, float depth, int mainSwatch, int borderSwatch)
            {
                AddBox(center, new Vector3(width, 0.022f, depth), Quaternion.identity, borderSwatch);
                AddBox(center + new Vector3(0f, 0.008f, 0f), new Vector3(width - 0.18f, 0.022f, depth - 0.18f), Quaternion.identity, mainSwatch);
            }

            public void AddStool(Vector3 basePos, int legSwatch, int cushionSwatch)
            {
                AddCylinder(basePos, 0.20f, 0.16f, 0.34f, 8, legSwatch);
                AddCylinder(basePos + new Vector3(0f, 0.34f, 0f), 0.24f, 0.22f, 0.08f, 10, cushionSwatch);
            }

            public void AddPottedPlant(Vector3 basePos, float scale)
            {
                AddCylinder(basePos, 0.17f * scale, 0.23f * scale, 0.30f * scale, 9, SwTerracotta);
                AddCylinder(basePos + new Vector3(0f, 0.28f * scale, 0f), 0.20f * scale, 0.20f * scale, 0.04f * scale, 9, SwRichSoil);
                AddSphere(basePos + new Vector3(0f, 0.54f * scale, 0f), 0.28f * scale, 9, 7, SwLeafFresh, 0.92f);
                AddSphere(basePos + new Vector3(0.14f * scale, 0.64f * scale, -0.08f * scale), 0.18f * scale, 8, 6, SwLeafDeep);
                AddSphere(basePos + new Vector3(-0.12f * scale, 0.72f * scale, 0.06f * scale), 0.10f * scale, 7, 5, SwBlossomPink);
                AddSphere(basePos + new Vector3( 0.10f * scale, 0.76f * scale, -0.06f * scale), 0.09f * scale, 7, 5, SwBlossomYellow);
            }

            public void AddGlowingLantern(Vector3 center, float scale, int glowSwatch)
            {
                AddCylinder(center + new Vector3(0f, 0.16f * scale, 0f), 0.18f * scale, 0.06f * scale, 0.12f * scale, 8, SwIron);
                AddCylinder(center - new Vector3(0f, 0.14f * scale, 0f), 0.14f * scale, 0.16f * scale, 0.30f * scale, 8, glowSwatch, true);
                AddCylinder(center - new Vector3(0f, 0.18f * scale, 0f), 0.16f * scale, 0.16f * scale, 0.05f * scale, 8, SwIron);
            }

            public void AddBookshelf(Vector3 baseCenter, float width, float height, float depth, float rotY)
            {
                Quaternion rot = Quaternion.Euler(0f, rotY, 0f);
                Vector3 P(float x, float y, float z) => baseCenter + rot * new Vector3(x, y, z);

                AddBeveledBox(P(0f, height * 0.5f, depth * 0.32f), new Vector3(width, height, depth * 0.36f), rot, SwDarkWalnut, 0.02f);
                AddBox(P(-width * 0.46f, height * 0.5f, 0f), new Vector3(0.08f, height, depth), rot, SwChestnut);
                AddBox(P( width * 0.46f, height * 0.5f, 0f), new Vector3(0.08f, height, depth), rot, SwChestnut);
                AddBeveledBox(P(0f, height + 0.03f, 0f), new Vector3(width + 0.08f, 0.08f, depth + 0.06f), rot, SwChestnut, 0.02f);

                int[] bookSw = { SwQuiltCoral, SwQuiltSky, SwMatcha, SwButterYellow, SwQuiltLavender, SwRugBurgundy };
                int shelves = 3;
                for (int s = 0; s < shelves; s++)
                {
                    float sy = 0.22f + s * ((height - 0.34f) / shelves);
                    AddBox(P(0f, sy, 0f), new Vector3(width - 0.10f, 0.05f, depth - 0.04f), rot, SwHoneyOak);
                    int books = 5;
                    for (int b = 0; b < books; b++)
                    {
                        float bx = -(width * 0.34f) + b * ((width * 0.68f) / Mathf.Max(1, books - 1));
                        float bh = 0.24f + ((b + s) % 3) * 0.05f;
                        AddBox(P(bx, sy + 0.025f + bh * 0.5f, -0.04f), new Vector3(0.11f, bh, 0.22f), rot, bookSw[(s * 3 + b) % bookSw.Length]);
                    }
                }
            }

            public void AddCozyBed(Vector3 baseCenter, float rotY, int quiltSwatch, float nightstandOffsetX = 0.86f, float nightstandOffsetZ = 0.50f)
            {
                Quaternion rot = Quaternion.Euler(0f, rotY, 0f);
                Vector3 P(float x, float y, float z) => baseCenter + rot * new Vector3(x, y, z);

                // Timber bed frame & headboard/footboard (compact 1.14 x 1.42m; quilt top at baseCenter.y + 0.52 = 0.74m)
                AddBeveledBox(P(0f, 0.20f, 0f), new Vector3(1.14f, 0.28f, 1.42f), rot, SwChestnut, 0.03f);
                AddBeveledBox(P(0f, 0.58f, 0.68f), new Vector3(1.20f, 0.88f, 0.11f), rot, SwDarkWalnut, 0.04f);
                AddBeveledBox(P(0f, 0.35f, -0.68f), new Vector3(1.18f, 0.42f, 0.09f), rot, SwDarkWalnut, 0.03f);
                // Fluffy mattress & warm folded quilt (top surface = 0.44 + 0.08 = +0.52m -> 0.74m world)
                AddBeveledBox(P(0f, 0.38f, 0f), new Vector3(1.04f, 0.18f, 1.26f), rot, SwLinenWhite, 0.04f);
                AddBeveledBox(P(0f, 0.44f, -0.16f), new Vector3(1.08f, 0.16f, 0.88f), rot, quiltSwatch, 0.05f);
                // Plump pillow
                AddSphere(P(0f, 0.53f, 0.42f), 0.24f, 10, 7, SwLinenWhite, 0.46f);

                // Compact bedside nightstand & glowing warm bedside lamp tucked cleanly near back wall
                Vector3 ns = P(nightstandOffsetX, 0f, nightstandOffsetZ);
                AddBeveledBox(ns + new Vector3(0f, 0.26f, 0f), new Vector3(0.40f, 0.52f, 0.40f), rot, SwHoneyOak, 0.02f);
                AddCylinder(ns + new Vector3(0f, 0.52f, 0f), 0.07f, 0.045f, 0.13f, 8, SwBrassGold);
                AddCylinder(ns + new Vector3(0f, 0.64f, 0f), 0.14f, 0.09f, 0.20f, 10, SwGlowWarmLamp, true);
            }

            public void PopulateMesh(Mesh mesh)
            {
                mesh.Clear();
                mesh.indexFormat = _verts.Count > 65000
                    ? UnityEngine.Rendering.IndexFormat.UInt32
                    : UnityEngine.Rendering.IndexFormat.UInt16;
                mesh.SetVertices(_verts);
                mesh.SetNormals(_norms);
                mesh.SetUVs(0, _uvs);

                if (HasGlow)
                {
                    mesh.subMeshCount = 2;
                    mesh.SetTriangles(_litTris, 0, true);
                    mesh.SetTriangles(_glowTris, 1, true);
                }
                else
                {
                    mesh.subMeshCount = 1;
                    mesh.SetTriangles(_litTris, 0, true);
                }
                mesh.RecalculateBounds();
            }
        }
    }
}
