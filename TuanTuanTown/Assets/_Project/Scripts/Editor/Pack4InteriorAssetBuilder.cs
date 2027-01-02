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
        public const string DoorAssemblyPrefabPath = PrefabsDir + "/P4_InteriorDoorAssembly.prefab";
        public const string DoorArchAssemblyPrefabPath = PrefabsDir + "/P4_InteriorDoorAssembly_Arch.prefab";
        public const string DoorOutwardAssemblyPrefabPath = PrefabsDir + "/P4_InteriorDoorAssembly_Outward.prefab";
        public const string DoorArchOutwardAssemblyPrefabPath = PrefabsDir + "/P4_InteriorDoorAssembly_Arch_Outward.prefab";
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
        private const int SwGlowCrimson = 46;
        private const int SwGlowAmber = 47;
        private const int SwGlowFireTip = 48;
        private const int SwCharcoalAsh = 49;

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

            // 3. Build interactive hinged door assembly prefabs (compact inward & wide outward x rectangular & arched)
            registry.doorAssemblyPrefab = BuildHingedDoorAssembly(litMat, glowMat, arched: false, wideOutwardLanding: false, DoorAssemblyPrefabPath);
            registry.doorArchAssemblyPrefab = BuildHingedDoorAssembly(litMat, glowMat, arched: true, wideOutwardLanding: false, DoorArchAssemblyPrefabPath);
            registry.doorOutwardAssemblyPrefab = BuildHingedDoorAssembly(litMat, glowMat, arched: false, wideOutwardLanding: true, DoorOutwardAssemblyPrefabPath);
            registry.doorArchOutwardAssemblyPrefab = BuildHingedDoorAssembly(litMat, glowMat, arched: true, wideOutwardLanding: true, DoorArchOutwardAssemblyPrefabPath);

            EditorUtility.SetDirty(registry);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            BuildingInteriorView.InvalidateRegistryCache();
            Debug.Log($"[Pack4] Built {registry.interiorStages.Count} interior diorama prefabs + {registry.villageLandmarks.Count} village landmarks + 4 door assemblies -> {RegistryAssetPath}");
        }

        private static GameObject BuildHingedDoorAssembly(Material litMat, Material glowMat, bool arched, bool wideOutwardLanding, string prefabPath)
        {
            string baseSuffix = arched ? "Arch" : "Rect";
            string frameSuffix = wideOutwardLanding ? $"{baseSuffix}_Outward" : baseSuffix;
            var frameDraft = new MeshDraft();
            // Outer molded timber doorframe centered on x=0, z=0, threshold bottom y=0, total height y=1.38, width 0.92
            float sideTopY = arched ? 0.98f : 1.38f;
            frameDraft.AddFullBeveledBox(new Vector3(-0.44f, sideTopY * 0.5f, 0f), new Vector3(0.095f, sideTopY, 0.18f), Quaternion.identity, SwDarkWalnut, 0.012f);
            frameDraft.AddFullBeveledBox(new Vector3( 0.44f, sideTopY * 0.5f, 0f), new Vector3(0.095f, sideTopY, 0.18f), Quaternion.identity, SwDarkWalnut, 0.012f);
            if (arched)
            {
                frameDraft.AddOpenArchFrame(new Vector3(0f, 0.94f, 0f), 0.98f, 0.48f, 0.18f, 0.105f, 12, SwDarkWalnut, SwChestnut);
                // P1-B: Fixed arched leaded-glass fanlight transom closing the 6cm crown gap (y in [1.242..1.315]) while door leaf swings cleanly beneath!
                frameDraft.AddFullBeveledBox(new Vector3(0f, 1.256f, 0f), new Vector3(0.56f, 0.028f, 0.15f), Quaternion.identity, SwDarkWalnut, 0.006f);
                frameDraft.AddArchLunetteFanlight(new Vector3(0f, 0.94f, 0f), 0.385f, 0.375f, 1.250f, 0.042f, 12, SwGlowWarmLamp, SwDarkWalnut);
            }
            else
            {
                frameDraft.AddFullBeveledBox(new Vector3(0f, 1.36f, 0f), new Vector3(1.00f, 0.105f, 0.19f), Quaternion.identity, SwDarkWalnut, 0.014f);
                frameDraft.AddFullBeveledBox(new Vector3(0f, 1.43f, -0.02f), new Vector3(1.06f, 0.055f, 0.22f), Quaternion.identity, SwChestnut, 0.012f);
            }
            // Threshold stone sill + stepped entry landing deck down to y=-0.850m (R3-02: compact for inward doors so outdoor slots stay 100% clear;
            // wide plateau x in [-1.14..+1.14], z in [-0.90..+0.12] for outward doors covering stand & latch-side yield + >=0.18m foot radius!)
            frameDraft.AddFullBeveledBox(new Vector3(0f, 0.018f, 0f), new Vector3(0.98f, 0.036f, 0.24f), Quaternion.identity, SwWarmStone, 0.008f);
            if (wideOutwardLanding)
            {
                frameDraft.AddFullBeveledBox(new Vector3(0f, -0.070f, -0.39f), new Vector3(2.28f, 0.060f, 1.02f), Quaternion.identity, SwSlateGray, 0.008f);
                frameDraft.AddFullBeveledBox(new Vector3(0f, -0.470f, -0.37f), new Vector3(2.22f, 0.760f, 0.98f), Quaternion.identity, SwWarmStone, 0.012f);
                frameDraft.AddFullBeveledBox(new Vector3(0f, -0.305f, -0.88f), new Vector3(2.34f, 0.050f, 0.20f), Quaternion.identity, SwSlateGray, 0.008f);
                frameDraft.AddFullBeveledBox(new Vector3(0f, -0.585f, -0.86f), new Vector3(2.28f, 0.530f, 0.20f), Quaternion.identity, SwWarmStone, 0.012f);
                frameDraft.AddFullBeveledBox(new Vector3(0f, -0.565f, -0.96f), new Vector3(2.40f, 0.050f, 0.20f), Quaternion.identity, SwSlateGray, 0.008f);
                frameDraft.AddFullBeveledBox(new Vector3(0f, -0.715f, -0.94f), new Vector3(2.34f, 0.270f, 0.20f), Quaternion.identity, SwWarmStone, 0.012f);
            }
            else
            {
                // Compact inward landing: x in [-0.59..+0.59], z in [-0.58..+0.12] (top y=-0.040m), zero overlap with B_CozyBakery outdoor slot (1.06,-1.62)
                frameDraft.AddFullBeveledBox(new Vector3(0f, -0.070f, -0.23f), new Vector3(1.18f, 0.060f, 0.70f), Quaternion.identity, SwSlateGray, 0.008f);
                frameDraft.AddFullBeveledBox(new Vector3(0f, -0.470f, -0.21f), new Vector3(1.12f, 0.760f, 0.66f), Quaternion.identity, SwWarmStone, 0.012f);
                frameDraft.AddFullBeveledBox(new Vector3(0f, -0.305f, -0.55f), new Vector3(1.22f, 0.050f, 0.18f), Quaternion.identity, SwSlateGray, 0.008f);
                frameDraft.AddFullBeveledBox(new Vector3(0f, -0.585f, -0.53f), new Vector3(1.16f, 0.530f, 0.18f), Quaternion.identity, SwWarmStone, 0.012f);
                frameDraft.AddFullBeveledBox(new Vector3(0f, -0.565f, -0.62f), new Vector3(1.26f, 0.050f, 0.16f), Quaternion.identity, SwSlateGray, 0.008f);
                frameDraft.AddFullBeveledBox(new Vector3(0f, -0.715f, -0.60f), new Vector3(1.20f, 0.270f, 0.16f), Quaternion.identity, SwWarmStone, 0.012f);
            }
            var frameMesh = SaveMeshAsset(frameDraft, $"Mesh_P4_Door_{frameSuffix}_Frame", $"{MeshesDir}/Mesh_P4_Door_{frameSuffix}_Frame.asset");

            // Articulated hinged door leaf anchored relative to hinge pivot at (-0.40, 0, 0)
            // Seamless outer stiles + continuous middle lock-rail + bottom kick-rail (eliminating all light gaps!)
            // For arched doors, leaf top sits cleanly at y=1.244m meeting the fixed transom sill bar (y=1.242..1.270m) with zero gap!
            var leafDraft = new MeshDraft();
            const float cx = 0.40f;
            float leafTopY = arched ? 1.230f : 1.320f;
            float topRailH = arched ? 0.078f : 0.080f;
            float topRailCenterY = leafTopY - 0.025f;
            // Full-height left/right stiles, bottom kick-rail, and continuous middle lock-rail
            leafDraft.AddFullBeveledBox(new Vector3(0.05f, leafTopY * 0.5f + 0.015f, 0f), new Vector3(0.092f, leafTopY - 0.03f, 0.068f), Quaternion.identity, SwChestnut, 0.008f);
            leafDraft.AddFullBeveledBox(new Vector3(0.75f, leafTopY * 0.5f + 0.015f, 0f), new Vector3(0.092f, leafTopY - 0.03f, 0.068f), Quaternion.identity, SwChestnut, 0.008f);
            leafDraft.AddFullBeveledBox(new Vector3(cx, 0.065f, 0f), new Vector3(0.76f, 0.075f, 0.068f), Quaternion.identity, SwChestnut, 0.008f);
            leafDraft.AddFullBeveledBox(new Vector3(cx, 0.630f, 0f), new Vector3(0.76f, 0.090f, 0.070f), Quaternion.identity, SwChestnut, 0.008f);
            leafDraft.AddFullBeveledBox(new Vector3(cx, topRailCenterY, 0f), new Vector3(0.76f, topRailH, 0.068f), Quaternion.identity, SwChestnut, 0.008f);

            // Lower carved wood panel & upper leaded glass window panel cleanly seated inside BOTH middle & top rails (2cm overlap each end, zero gap!)
            float glassBotY = 0.655f;
            float glassTopY = (topRailCenterY - topRailH * 0.5f) + 0.020f; // 1.275m (rect) / 1.186m (arch)
            float glassCenterY = (glassBotY + glassTopY) * 0.5f;
            float glassHeight = glassTopY - glassBotY;
            leafDraft.AddFullBeveledBox(new Vector3(cx, 0.345f, 0f), new Vector3(0.64f, 0.52f, 0.042f), Quaternion.identity, SwHoneyOak, 0.006f);
            leafDraft.AddBox(new Vector3(cx, glassCenterY, 0f), new Vector3(0.64f, glassHeight, 0.038f), Quaternion.identity, SwGlowWarmLamp, glow: true);
            leafDraft.AddBox(new Vector3(cx, glassCenterY, 0f), new Vector3(0.028f, glassHeight, 0.056f), Quaternion.identity, SwChestnut);
            leafDraft.AddBox(new Vector3(cx, glassCenterY, 0f), new Vector3(0.64f, 0.028f, 0.056f), Quaternion.identity, SwChestnut);

            // Decorative wrought-iron strap hinges on the hinge edge
            leafDraft.AddFullBeveledBox(new Vector3(0.11f, 0.30f, -0.038f), new Vector3(0.22f, 0.048f, 0.014f), Quaternion.identity, SwIron, 0.004f);
            leafDraft.AddFullBeveledBox(new Vector3(0.11f, 1.04f, -0.038f), new Vector3(0.22f, 0.048f, 0.014f), Quaternion.identity, SwIron, 0.004f);

            // Double-sided brass escutcheon backplate & lathed doorknob
            for (int side = -1; side <= 1; side += 2)
            {
                float sz = side * 0.042f;
                leafDraft.AddFullBeveledBox(new Vector3(0.70f, 0.63f, sz), new Vector3(0.052f, 0.145f, 0.014f), Quaternion.identity, SwBrassGold, 0.005f);
                Vector3 knobBase = new Vector3(0.70f, 0.63f, sz + side * 0.006f);
                Vector3 knobTip = knobBase + new Vector3(0f, 0f, side * 0.048f);
                leafDraft.AddCylinderOriented(knobBase, knobTip, 0.013f, 0.011f, 10, SwBrassGold);
                leafDraft.AddSphere(knobTip, 0.024f, 10, 8, SwBrassGold);
            }
            var leafMesh = SaveMeshAsset(leafDraft, $"Mesh_P4_Door_{baseSuffix}_Leaf", $"{MeshesDir}/Mesh_P4_Door_{baseSuffix}_Leaf.asset");

            var root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            try
            {
                var frameGo = new GameObject("DoorFrame");
                frameGo.transform.SetParent(root.transform, false);
                frameGo.AddComponent<MeshFilter>().sharedMesh = frameMesh;
                var frameMr = frameGo.AddComponent<MeshRenderer>();
                frameMr.sharedMaterials = frameDraft.HasGlow ? new[] { litMat, glowMat } : new[] { litMat };
                frameMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                frameMr.receiveShadows = true;

                var hingeGo = new GameObject("DoorHingePivot");
                hingeGo.transform.SetParent(root.transform, false);
                hingeGo.transform.localPosition = new Vector3(-0.40f, 0f, 0f);

                var leafGo = new GameObject("DoorLeaf");
                leafGo.transform.SetParent(hingeGo.transform, false);
                leafGo.AddComponent<MeshFilter>().sharedMesh = leafMesh;
                var leafMr = leafGo.AddComponent<MeshRenderer>();
                leafMr.sharedMaterials = leafDraft.HasGlow ? new[] { litMat, glowMat } : new[] { litMat };
                leafMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                leafMr.receiveShadows = true;

                return PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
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
            SetHex(SwGlowCrimson, "#E83B1E");
            SetHex(SwGlowAmber, "#FFA826");
            SetHex(SwGlowFireTip, "#FFF4B2");
            SetHex(SwCharcoalAsh, "#262328");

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
            litMat.SetFloat("_Pack4InteriorMode", 1f);
            litMat.EnableKeyword("_PACK4_INTERIOR_ON");
            litMat.SetColor("_ShadowColor", new Color(0.86f, 0.82f, 0.84f, 1f));
            litMat.SetFloat("_ShadowThreshold", 0.10f);
            litMat.SetFloat("_ShadowFeather", 0.34f);
            litMat.SetFloat("_ShadowReceiveStrength", 0.32f);
            litMat.SetColor("_RimColor", new Color(1.0f, 0.96f, 0.88f, 1f));
            litMat.SetFloat("_RimPower", 3.2f);
            litMat.SetFloat("_RimIntensity", 0.21f);
            litMat.SetFloat("_SpecIntensity", 0.09f);
            litMat.SetFloat("_AmbientLift", 0.24f);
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

        [MenuItem("TuanTuanTown/Studies/Bake early bakery stages")]
        public static void BakeBakeryStages()
        {
            string path=ResourcesDir+"/Bakery";
            EnsureFolder(path);
            for(int level=1;level<=2;level++)
                SaveMeshAsset(BuildBakeryInterior(level),"Stage"+level,path+"/Stage"+level+".asset");
            AssetDatabase.SaveAssets();
        }

        private static MeshDraft BuildBakeryInterior(int level = 4)
        {
            // B_CozyBakery room cavity: x in [-1.52..+1.52], z in [-0.62..+1.52], solid stone plinth top y=0.50 -> yTop=0.52
            var d = new MeshDraft();
            const float fy = 0.52f;
            d.AddFloorPlanks(2.50f, 1.66f, 0.42f, fy, 6, SwHoneyOak, SwGoldenPine, SwChestnut);
            if (level >= 3) d.AddWovenRug(new Vector3(0.0f, fy + 0.006f, 0.06f), 1.24f, 0.62f, SwQuiltCoral, SwLinenWhite);

            // Hero RPG vaulted brick hearth oven strictly inside back-left (x=-0.68, z=0.88, front z=0.57)
            // Calibrated stone hearth base (top y=fy+0.46) & slate ledge (top y=fy+0.486 -> 1.006m) so bread peel & loaf enter cleanly above ledge!
            Vector3 ovenPos = new Vector3(-0.68f, fy, 0.88f);
            d.AddFullBeveledBox(ovenPos + new Vector3(0f, 0.23f, 0f), new Vector3(0.94f, 0.46f, 0.62f), Quaternion.identity, SwWarmStone, 0.022f);
            d.AddFullBeveledBox(ovenPos + new Vector3(0f, 0.460f, -0.32f), new Vector3(1.08f, 0.052f, 0.20f), Quaternion.identity, SwSlateGray, 0.010f);
            // Lower timber firewood storage alcove with stacked logs
            d.AddFramePanel(ovenPos + new Vector3(0f, 0.19f, -0.295f), 0.56f, 0.25f, 0.05f, 0.05f, Quaternion.identity, SwDarkWalnut, SwCharcoalAsh);
            for (int li = -1; li <= 1; li++)
            {
                d.AddCylinderOriented(ovenPos + new Vector3(li * 0.11f, 0.14f, -0.30f), ovenPos + new Vector3(li * 0.11f, 0.14f, -0.24f), 0.036f, 0.036f, 8, li == 0 ? SwBarkBrown : SwChestnut);
            }
            // Brick arch vault dome + sculpted brick voussoir arch face detailing + chimney flue
            d.AddBrickArchVault(ovenPos + new Vector3(0f, 0.46f, 0.02f), 0.84f, 0.64f, 0.56f, 0.11f, 14, SwTerracotta, SwWarmStone);
            int ovenVoussoirs = 11;
            for (int v = 0; v < ovenVoussoirs; v++)
            {
                float a = Mathf.Lerp(Mathf.PI * 0.06f, Mathf.PI * 0.94f, (v + 0.5f) / ovenVoussoirs);
                Vector3 vp = ovenPos + new Vector3(-Mathf.Cos(a) * 0.365f, 0.46f + Mathf.Sin(a) * 0.585f, -0.265f);
                Quaternion vr = Quaternion.Euler(0f, 0f, (Mathf.PI * 0.5f - a) * Mathf.Rad2Deg);
                int vSw = (v == ovenVoussoirs / 2) ? SwWarmStone : (v % 2 == 0 ? SwBrickDark : SwTerracotta);
                d.AddFullBeveledBox(vp, new Vector3(0.095f, 0.112f, 0.044f), vr, vSw, 0.008f);
            }
            d.AddFullBeveledBox(ovenPos + new Vector3(-0.365f, 0.500f, -0.265f), new Vector3(0.115f, 0.075f, 0.048f), Quaternion.identity, SwWarmStone, 0.008f);
            d.AddFullBeveledBox(ovenPos + new Vector3( 0.365f, 0.500f, -0.265f), new Vector3(0.115f, 0.075f, 0.048f), Quaternion.identity, SwWarmStone, 0.008f);
            d.AddFullBeveledBox(ovenPos + new Vector3(0f, 1.24f, 0.06f), new Vector3(0.30f, 0.36f, 0.30f), Quaternion.identity, SwBrickDark, 0.018f);
            d.AddFullBeveledBox(ovenPos + new Vector3(0f, 1.43f, 0.06f), new Vector3(0.35f, 0.045f, 0.35f), Quaternion.identity, SwWarmStone, 0.010f);

            // Recessed dark charcoal/ash hearth bed, soot back liner, warm firelit inner cheek strips, charred logs & layered bright flames
            d.AddBox(ovenPos + new Vector3(0f, 0.474f, 0.00f), new Vector3(0.60f, 0.024f, 0.46f), Quaternion.identity, SwCharcoalAsh);
            d.AddBox(ovenPos + new Vector3(0f, 0.72f, 0.215f), new Vector3(0.54f, 0.46f, 0.03f), Quaternion.identity, SwCharcoalAsh);
            for (int side = -1; side <= 1; side += 2)
            {
                d.AddBox(ovenPos + new Vector3(side * 0.292f, 0.545f, 0.02f), new Vector3(0.014f, 0.11f, 0.30f), Quaternion.identity, SwGlowEmber, glow: true);
                d.AddBox(ovenPos + new Vector3(side * 0.296f, 0.655f, 0.02f), new Vector3(0.012f, 0.09f, 0.24f), Quaternion.identity, SwTerracotta);
            }
            d.AddCylinderOriented(ovenPos + new Vector3(-0.20f, 0.512f, 0.11f), ovenPos + new Vector3(0.20f, 0.520f, 0.08f), 0.034f, 0.032f, 8, SwCharcoalAsh);
            d.AddCylinderOriented(ovenPos + new Vector3(-0.18f, 0.502f, -0.02f), ovenPos + new Vector3(0.09f, 0.544f, 0.10f), 0.030f, 0.028f, 8, SwDarkWalnut);
            d.AddCylinderOriented(ovenPos + new Vector3( 0.18f, 0.502f, -0.01f), ovenPos + new Vector3(-0.07f, 0.540f, 0.09f), 0.029f, 0.026f, 8, SwBarkBrown);
            d.AddFlamesCluster(ovenPos + new Vector3(0f, 0.495f, 0.04f), 1.05f);

            // Real stone side-shelf + twin wrought-iron corbel brackets mounted cleanly into oven right wall supporting the copper pan (zero floating!)
            d.AddFullBeveledBox(ovenPos + new Vector3(0.41f, 0.78f, -0.06f), new Vector3(0.24f, 0.036f, 0.24f), Quaternion.identity, SwWarmStone, 0.008f);
            d.AddFullBeveledBox(ovenPos + new Vector3(0.37f, 0.70f, -0.06f), new Vector3(0.024f, 0.15f, 0.18f), Quaternion.identity, SwIron, 0.004f);
            d.AddCylinderOriented(ovenPos + new Vector3(0.382f, 0.635f, -0.13f), ovenPos + new Vector3(0.500f, 0.766f, -0.13f), 0.011f, 0.011f, 7, SwIron);
            d.AddCylinderOriented(ovenPos + new Vector3(0.382f, 0.635f,  0.01f), ovenPos + new Vector3(0.500f, 0.766f,  0.01f), 0.011f, 0.011f, 7, SwIron);
            Vector3 panPos = ovenPos + new Vector3(0.43f, 0.796f, -0.06f);
            d.AddLathed(panPos, new[] { 0.074f, 0f, 0.094f, 0.032f, 0.092f, 0.044f, 0.080f, 0.044f, 0.070f, 0.012f }, 16, SwCopper, capTop: false);
            d.AddCylinderOriented(panPos + new Vector3(0.072f, 0.034f, -0.040f), panPos + new Vector3(0.118f, 0.048f, -0.108f), 0.010f, 0.009f, 7, SwIron);

            // Sculpted lofted burlap flour sack seated cleanly on the front-left stone hearth ledge OUTSIDE the brick arch wall (zero wall intersection!)
            d.AddBurlapFlourSack(ovenPos + new Vector3(-0.460f, 0.484f, -0.352f), 1.0f);

            // Spare wooden bread peel leaning cleanly against the left stone wall of the oven (clear of ledge & sack)
            d.AddCylinderOriented(ovenPos + new Vector3(-0.505f, 0.02f, -0.08f), ovenPos + new Vector3(-0.485f, 0.84f, -0.06f), 0.014f, 0.014f, 7, SwChestnut);
            d.AddFullBeveledBox(ovenPos + new Vector3(-0.508f, 0.13f, -0.08f), new Vector3(0.016f, 0.19f, 0.14f), Quaternion.Euler(0f, 0f, -3f), SwHoneyOak, 0.004f);

            if (level == 1) return d;

            // Detailed kneading & checkout counter strictly inside back-right (x=0.66, z=0.82)
            Vector3 ctr = new Vector3(0.66f, fy, 0.82f);
            d.AddFullBeveledBox(ctr + new Vector3(0f, 0.34f, 0f), new Vector3(0.96f, 0.68f, 0.48f), Quaternion.identity, SwCedarWarm, 0.025f);
            d.AddFramePanel(ctr + new Vector3(-0.22f, 0.32f, -0.23f), 0.36f, 0.44f, 0.03f, 0.05f, Quaternion.identity, SwDarkWalnut, SwHoneyOak);
            d.AddFramePanel(ctr + new Vector3( 0.22f, 0.32f, -0.23f), 0.36f, 0.44f, 0.03f, 0.05f, Quaternion.identity, SwDarkWalnut, SwHoneyOak);
            d.AddFullBeveledBox(ctr + new Vector3(0f, 0.70f, 0f), new Vector3(1.02f, 0.07f, 0.52f), Quaternion.identity, SwFlourCream, 0.018f);
            // Lathed ceramic mixing bowl + dough ball + rolling pin on left side
            d.AddLathed(ctr + new Vector3(-0.24f, 0.735f, -0.02f), new[] { 0.07f, 0f, 0.13f, 0.08f, 0.14f, 0.11f, 0.11f, 0.11f }, 12, SwLinenWhite);
            d.AddSphere(ctr + new Vector3(-0.24f, 0.80f, -0.02f), 0.10f, 9, 6, SwFlourCream, 0.58f);
            d.AddCylinderOriented(ctr + new Vector3(-0.08f, 0.76f, -0.14f), ctr + new Vector3(0.10f, 0.76f, -0.08f), 0.028f, 0.028f, 8, SwChestnut);
            // Scored golden sourdough loaf + compact brass bakery cash register on right corner
            d.AddSphere(ctr + new Vector3(0.02f, 0.77f, 0.12f), 0.10f, 9, 6, SwBreadCrust, 0.62f);
            if (level >= 3) d.AddDetailedCashRegister(ctr + new Vector3(0.32f, 0.735f, 0.02f), 180f, 0.78f);

            if (level >= 3) d.AddGlowingLantern(new Vector3(0.02f, fy + 1.48f, 0.96f), 0.78f, SwGlowWarmLamp);
            return d;
        }

        [MenuItem("TuanTuanTown/Studies/Bake early cafe stages")]
        public static void BakeCafeStages()
        {
            string path=ResourcesDir+"/Cafe";
            EnsureFolder(path);
            for(int level=1;level<=2;level++)
                SaveMeshAsset(BuildCafeInterior(level),"Stage"+level,path+"/Stage"+level+".asset");
            AssetDatabase.SaveAssets();
        }

        private static MeshDraft BuildCafeInterior(int level=4)
        {
            // B_CornerCafe raised deck top y=0.80 -> yTop=0.82 (all horizontal bounds already 0-pierce clean!)
            var d = new MeshDraft();
            const float fy = 0.82f;
            d.AddFloorPlanks(3.00f, 1.85f, 0.85f, fy, 7, SwCreamWood, SwGoldenPine, SwDarkWalnut);
            if(level>=2) d.AddWovenRug(new Vector3(0.0f, fy + 0.006f, 0.36f), 1.48f, 0.76f, SwQuiltMint, SwLinenWhite);

            Vector3 bar = new Vector3(-0.60f, fy, 1.34f);
            d.AddFullBeveledBox(bar + new Vector3(0f, 0.38f, 0f), new Vector3(1.46f, 0.76f, 0.62f), Quaternion.identity, SwChestnut, 0.025f);
            d.AddFramePanel(bar + new Vector3(-0.38f, 0.36f, -0.30f), 0.56f, 0.50f, 0.03f, 0.06f, Quaternion.identity, SwDarkWalnut, SwHoneyOak);
            d.AddFramePanel(bar + new Vector3( 0.34f, 0.36f, -0.30f), 0.56f, 0.50f, 0.03f, 0.06f, Quaternion.identity, SwDarkWalnut, SwHoneyOak);
            d.AddFullBeveledBox(bar + new Vector3(0f, 0.78f, 0f), new Vector3(1.52f, 0.08f, 0.66f), Quaternion.identity, SwCreamWood, 0.02f);
            // Detailed copper/brass espresso machine + twin portafilters + pressure gauges
            d.AddFullBeveledBox(bar + new Vector3(-0.24f, 1.06f, 0.04f), new Vector3(0.56f, 0.48f, 0.36f), Quaternion.identity, SwCopper, 0.025f);
            d.AddFullBeveledBox(bar + new Vector3(-0.24f, 1.08f, -0.14f), new Vector3(0.44f, 0.18f, 0.06f), Quaternion.identity, SwSteel, 0.01f);
            d.AddCylinderOriented(bar + new Vector3(-0.34f, 1.20f, -0.14f), bar + new Vector3(-0.34f, 1.20f, -0.18f), 0.035f, 0.035f, 10, SwGlowClock, true);
            d.AddCylinderOriented(bar + new Vector3(-0.14f, 1.20f, -0.14f), bar + new Vector3(-0.14f, 1.20f, -0.18f), 0.035f, 0.035f, 10, SwBrassGold);
            // Lathed ceramic espresso cups + brass saucer + copper gooseneck kettle
            d.AddLathed(bar + new Vector3(-0.34f, 0.82f, -0.13f), new[] { 0.058f, 0f, 0.032f, 0.02f, 0.046f, 0.08f, 0.038f, 0.085f }, 10, SwLinenWhite);
            d.AddLathed(bar + new Vector3(-0.10f, 0.82f, -0.13f), new[] { 0.058f, 0f, 0.032f, 0.02f, 0.046f, 0.08f, 0.038f, 0.085f }, 10, SwLinenWhite);
            d.AddLathed(bar + new Vector3( 0.28f, 0.82f,  0.04f), new[] { 0.095f, 0f, 0.105f, 0.05f, 0.072f, 0.18f, 0.088f, 0.22f, 0.02f, 0.24f }, 12, SwIron);
            d.AddSphere(bar + new Vector3(0.28f, 1.12f, 0.04f), 0.095f, 8, 6, SwCoffeeRoast, 1.05f);
            d.AddSphere(bar + new Vector3(-0.44f, 1.22f, -0.14f), 0.042f, 6, 5, SwGlowWarmLamp, 1f, true);

            // Checkout counter & glass dessert vitrine on right (0.86, fy, 1.32) with HERO Cash Register
            Vector3 vit = new Vector3(0.86f, fy, 1.32f);
            d.AddFullBeveledBox(vit + new Vector3(0f, 0.36f, 0f), new Vector3(1.06f, 0.72f, 0.60f), Quaternion.identity, SwHoneyOak, 0.025f);
            d.AddFramePanel(vit + new Vector3(0f, 0.34f, -0.29f), 0.84f, 0.48f, 0.03f, 0.06f, Quaternion.identity, SwDarkWalnut, SwGoldenPine);
            d.AddFullBeveledBox(vit + new Vector3(0f, 0.74f, 0f), new Vector3(1.10f, 0.06f, 0.64f), Quaternion.identity, SwCreamWood, 0.015f);
            if(level==1) return d;
            if(level>=3) d.AddDetailedCashRegister(vit + new Vector3(-0.24f, 0.77f, -0.02f), 180f, 0.92f);
            // Lathed tiered pastry cake stand + berry cake on right
            d.AddLathed(vit + new Vector3(0.28f, 0.77f, 0.02f), new[] { 0.09f, 0f, 0.03f, 0.02f, 0.03f, 0.10f, 0.17f, 0.12f, 0.16f, 0.14f }, 12, SwLinenWhite);
            d.AddCylinder(vit + new Vector3(0.28f, 0.91f, 0.02f), 0.12f, 0.12f, 0.10f, 10, SwBerryPink);
            d.AddSphere(vit + new Vector3(0.28f, 1.02f, 0.02f), 0.04f, 7, 5, SwFlourCream);

            if(level>=3) d.AddGlowingLantern(new Vector3(0.16f, fy + 1.44f, 1.44f), 0.82f, SwGlowWarmLamp);
            return d;
        }

        private static MeshDraft BuildMilkTeaInterior()
        {
            // B_MilkTeaShop is a CIRCULAR rotunda centered at (0, 0.30), radius=1.95, plinth top y=0.41 -> yTop=0.43
            var d = new MeshDraft();
            const float fy = 0.43f;
            d.AddRoundFloor(new Vector3(0f, 0f, 0.30f), 1.56f, fy, SwCreamWood, SwQuiltCoral);
            d.AddWovenRug(new Vector3(0f, fy + 0.006f, 0.00f), 1.40f, 0.64f, SwBlossomPink, SwLinenWhite);

            // Compact tea bar strictly inside circular rotunda
            d.AddFullBeveledBox(new Vector3(0f, fy + 0.36f, 0.86f), new Vector3(1.88f, 0.72f, 0.48f), Quaternion.identity, SwCreamWood, 0.025f);
            d.AddFramePanel(new Vector3(-0.46f, fy + 0.34f, 0.61f), 0.72f, 0.46f, 0.03f, 0.05f, Quaternion.identity, SwHoneyOak, SwQuiltCoral);
            d.AddFramePanel(new Vector3( 0.46f, fy + 0.34f, 0.61f), 0.72f, 0.46f, 0.03f, 0.05f, Quaternion.identity, SwHoneyOak, SwQuiltMint);
            d.AddFullBeveledBox(new Vector3(0f, fy + 0.74f, 0.86f), new Vector3(1.94f, 0.07f, 0.52f), Quaternion.identity, SwHoneyOak, 0.018f);
            for (int i = -1; i <= 1; i++)
            {
                Vector3 p = new Vector3(-0.56f + i * 0.28f, fy + 0.775f, 0.88f);
                d.AddLathed(p, new[] { 0.09f, 0f, 0.11f, 0.05f, 0.11f, 0.26f, 0.08f, 0.30f }, 12, i == 0 ? SwMatcha : (i < 0 ? SwMilkTea : SwBerryPink));
                d.AddCylinder(p + new Vector3(0f, 0.30f, 0f), 0.095f, 0.075f, 0.05f, 10, SwBrassGold);
            }
            for (int i = 0; i < 2; i++)
                d.AddLathed(new Vector3(0.08f + i * 0.20f, fy + 0.775f, 0.84f), new[] { 0.06f, 0f, 0.07f, 0.12f, 0.045f, 0.16f }, 10, i == 0 ? SwCoffeeRoast : SwButterYellow);
            d.AddDetailedCashRegister(new Vector3(0.62f, fy + 0.775f, 0.84f), 180f, 0.78f);

            d.AddGlowingLantern(new Vector3(-0.68f, fy + 1.48f, 0.96f), 0.80f, SwGlowRose);
            d.AddGlowingLantern(new Vector3( 0.68f, fy + 1.48f, 0.96f), 0.80f, SwGlowWarmLamp);
            return d;
        }

        private static MeshDraft BuildCanteenInterior()
        {
            // B_WarmCanteen main timber hall: x in [-2.20..+2.90], z in [+0.20..+3.00] -> keep strictly in [-1.85..+2.45], [+0.45..+2.55]
            var d = new MeshDraft();
            const float fy = 0.22f;
            d.AddFloorPlanks(3.80f, 1.95f, 1.50f, fy, 8, SwWarmStone, SwCreamWood, SwChestnut, xCenter: 0.25f);
            d.AddWovenRug(new Vector3(0.20f, fy + 0.006f, 1.05f), 2.10f, 0.92f, SwRugMustard, SwTerracotta);

            // Hero RPG brick hearth soup stove tucked cleanly inside back-left (x=-0.95, z=1.95, front z=1.56)
            Vector3 stv = new Vector3(-0.95f, fy, 1.95f);
            d.AddFullBeveledBox(stv + new Vector3(0f, 0.38f, 0f), new Vector3(1.56f, 0.76f, 0.78f), Quaternion.identity, SwTerracotta, 0.03f);
            d.AddBrickArchVault(stv + new Vector3(0f, 0.26f, -0.32f), 0.92f, 0.42f, 0.20f, 0.10f, 8, SwBrickDark, SwWarmStone);
            d.AddBox(stv + new Vector3(0f, 0.26f, -0.34f), new Vector3(0.66f, 0.18f, 0.10f), Quaternion.identity, SwGlowEmber, true);
            d.AddFlamesCluster(stv + new Vector3(0f, 0.22f, -0.32f), 0.75f);
            d.AddLathed(stv + new Vector3(-0.36f, 0.76f, 0f), new[] { 0.24f, 0f, 0.30f, 0.14f, 0.28f, 0.26f, 0.22f, 0.28f }, 14, SwCopper);
            d.AddLathed(stv + new Vector3( 0.36f, 0.76f, 0f), new[] { 0.22f, 0f, 0.28f, 0.14f, 0.26f, 0.24f, 0.20f, 0.26f }, 14, SwIron);
            d.AddSphere(stv + new Vector3(-0.36f, 1.06f, 0f), 0.19f, 8, 6, SwGlowSteam, 0.45f, true);

            // Cozy center condiment & tea stand tucked neatly between stove and counter (0.12, fy, 1.92)
            Vector3 cond = new Vector3(0.12f, fy, 1.92f);
            d.AddFullBeveledBox(cond + new Vector3(0f, 0.36f, 0f), new Vector3(0.46f, 0.72f, 0.48f), Quaternion.identity, SwChestnut, 0.02f);
            d.AddLathed(cond + new Vector3(0f, 0.72f, 0f), new[] { 0.08f, 0f, 0.12f, 0.09f, 0.07f, 0.16f, 0.03f, 0.18f }, 10, SwQuiltMint);

            // Serving counter tucked cleanly inside back-right (x=1.18, z=1.92) with Brass Cash Register
            Vector3 srv = new Vector3(1.18f, fy, 1.92f);
            d.AddFullBeveledBox(srv + new Vector3(0f, 0.38f, 0f), new Vector3(1.66f, 0.76f, 0.70f), Quaternion.identity, SwHoneyOak, 0.025f);
            d.AddFramePanel(srv + new Vector3(-0.38f, 0.36f, -0.34f), 0.68f, 0.50f, 0.03f, 0.06f, Quaternion.identity, SwDarkWalnut, SwCedarWarm);
            d.AddFramePanel(srv + new Vector3( 0.38f, 0.36f, -0.34f), 0.68f, 0.50f, 0.03f, 0.06f, Quaternion.identity, SwDarkWalnut, SwCedarWarm);
            for (int i = -1; i <= 0; i++)
                d.AddLathed(srv + new Vector3(-0.18f + i * 0.36f, 0.76f, 0f), new[] { 0.09f, 0f, 0.17f, 0.09f, 0.15f, 0.11f }, 12, SwLinenWhite);
            d.AddDetailedCashRegister(srv + new Vector3(0.46f, 0.76f, -0.02f), 180f, 0.88f);

            d.AddGlowingLantern(new Vector3(-0.95f, fy + 1.56f, 2.02f), 0.88f, SwGlowWarmLamp);
            d.AddGlowingLantern(new Vector3( 1.18f, fy + 1.56f, 2.02f), 0.88f, SwGlowWarmLamp);
            return d;
        }

        private static MeshDraft BuildShopInterior()
        {
            var d = new MeshDraft();
            d.AddFloorPlanks(3.10f, 1.95f, 0.85f, 0.22f, 7, SwLinenWhite, SwCreamWood, SwHoneyOak);
            d.AddWovenRug(new Vector3(0f, 0.226f, 0.26f), 1.32f, 0.62f, SwQuiltSky, SwLinenWhite);

            // Hero RPG Brass Cash Register & paneled checkout counter (x=-0.70, z=1.34)
            Vector3 chk = new Vector3(-0.70f, 0.22f, 1.34f);
            d.AddFullBeveledBox(chk + new Vector3(0f, 0.36f, 0f), new Vector3(1.32f, 0.72f, 0.64f), Quaternion.identity, SwHoneyOak, 0.025f);
            d.AddFramePanel(chk + new Vector3(-0.30f, 0.34f, -0.31f), 0.52f, 0.48f, 0.03f, 0.05f, Quaternion.identity, SwDarkWalnut, SwCedarWarm);
            d.AddFramePanel(chk + new Vector3( 0.30f, 0.34f, -0.31f), 0.52f, 0.48f, 0.03f, 0.05f, Quaternion.identity, SwDarkWalnut, SwCedarWarm);
            d.AddFullBeveledBox(chk + new Vector3(0f, 0.74f, 0f), new Vector3(1.38f, 0.06f, 0.68f), Quaternion.identity, SwCreamWood, 0.015f);
            d.AddDetailedCashRegister(chk + new Vector3(-0.12f, 0.77f, 0.02f), 180f, 1.10f);
            // Lathed glass candy jar + small brass service bell on counter right
            d.AddLathed(chk + new Vector3(0.32f, 0.77f, -0.02f), new[] { 0.065f, 0f, 0.085f, 0.08f, 0.068f, 0.16f, 0.045f, 0.18f }, 10, SwGlowRose, true);
            d.AddLathed(chk + new Vector3(0.46f, 0.77f, -0.14f), new[] { 0.05f, 0f, 0.04f, 0.03f, 0.01f, 0.045f }, 8, SwBrassGold);

            // Stocked goods shelves along right wall (x=1.21) with beveled trim and lathed spice/honey jars
            Vector3 sh1 = new Vector3(1.21f, 0.22f, 0.96f);
            d.AddFullBeveledBox(sh1 + new Vector3(0f, 0.68f, 0f), new Vector3(0.46f, 1.36f, 1.44f), Quaternion.identity, SwGoldenPine, 0.02f);
            int[] jarSw = { SwBerryPink, SwButterYellow, SwMatcha, SwQuiltSky, SwQuiltCoral };
            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    d.AddLathed(sh1 + new Vector3(-0.15f, 0.20f + r * 0.38f, -0.46f + c * 0.46f),
                        new[] { 0.095f, 0f, 0.105f, 0.07f, 0.085f, 0.17f, 0.06f, 0.21f }, 10, jarSw[(r + c) % jarSw.Length]);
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
            // B_StoneQuarry is an OPEN-PIT terraced quarry: cliff & toe boulders end at z >= 0.00; open workyard is z in [-2.50..-0.20] at y=0.18!
            var d = new MeshDraft();
            const float fy = 0.18f;

            // Compact crystal-vein outcrop boulder cleanly in the center-right open yard (z=-0.45, zMax=-0.24 < 0.00 cliff toe!)
            Vector3 ore = new Vector3(0.85f, fy, -0.45f);
            d.AddBeveledBox(ore + new Vector3(0f, 0.28f, 0f), new Vector3(0.74f, 0.56f, 0.42f), Quaternion.Euler(0f, -8f, 0f), SwSlateGray, 0.08f);
            d.AddCylinderOriented(ore + new Vector3(-0.08f, 0.42f, -0.10f), ore + new Vector3(-0.18f, 0.82f, -0.22f), 0.085f, 0.02f, 6, SwGlowCrystal, true);
            d.AddCylinderOriented(ore + new Vector3( 0.14f, 0.46f, -0.08f), ore + new Vector3( 0.24f, 0.88f, -0.18f), 0.08f, 0.02f, 6, SwGlowCrystal, true);

            // Ore-sorting wooden crate & warm glowing miner's lantern in front-left yard (zero cliff/rail/workbench collision)
            d.AddBeveledBox(new Vector3(-2.12f, fy + 0.22f, -1.65f), new Vector3(0.56f, 0.44f, 0.56f), Quaternion.identity, SwChestnut, 0.02f);
            d.AddGlowingLantern(new Vector3(-2.12f, fy + 0.58f, -1.65f), 0.78f, SwGlowWarmLamp);
            return d;
        }

        private static MeshDraft BuildWheatFarmInterior()
        {
            // B_WheatFarm Lv1_A wheat patch occupies z in [-2.40..+2.70], front fence at z=-3.62, barrel at (2.45,-2.25);
            // place harvest baskets cleanly in the empty front-corner grass pads at z=-3.02 (y=0.12)
            var d = new MeshDraft();
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 bk = new Vector3(i * 2.65f, 0.12f, -3.02f);
                d.AddLathed(bk, new[] { 0.24f, 0f, 0.30f, 0.14f, 0.34f, 0.36f, 0.36f, 0.41f }, 12, SwHoneyOak);
                d.AddSphere(bk + new Vector3(0f, 0.42f, 0f), 0.28f, 9, 6, SwWheatGold, 0.55f);
            }
            return d;
        }

        private static MeshDraft BuildOrchardInterior()
        {
            // B_StrawberryOrchard Lv1_A soil top y=0.28; greenhouse x<=0.95, berry beds z in [-2.90..-1.10];
            // place harvest berry crates cleanly in the wide-open right courtyard at (2.25/-0.35) & (3.15/-0.35)!
            var d = new MeshDraft();
            d.AddFramePanel(new Vector3(2.25f, 0.28f + 0.19f, -0.35f), 0.64f, 0.38f, 0.46f, 0.06f, Quaternion.identity, SwChestnut, SwGoldenPine);
            d.AddSphere(new Vector3(2.25f, 0.28f + 0.40f, -0.35f), 0.21f, 8, 6, SwBerryPink, 0.52f);
            d.AddFramePanel(new Vector3(3.15f, 0.28f + 0.19f, -0.35f), 0.64f, 0.38f, 0.46f, 0.06f, Quaternion.identity, SwChestnut, SwGoldenPine);
            d.AddSphere(new Vector3(3.15f, 0.28f + 0.40f, -0.35f), 0.21f, 8, 6, SwBerryPink, 0.52f);
            return d;
        }

        private static MeshDraft BuildDairyRanchInterior()
        {
            // B_DairyRanch barn/hay rolls occupy z > -0.8 & right pasture (2.10,-2.20); group milk churns neatly beside left hay bale
            var d = new MeshDraft();
            for (int i = 0; i < 2; i++)
            {
                Vector3 ch = new Vector3(-2.45f, 0.12f, -1.55f + i * 0.37f);
                d.AddLathed(ch, new[] { 0.14f, 0f, 0.145f, 0.36f, 0.095f, 0.48f, 0.09f, 0.54f, 0.105f, 0.57f }, 12, SwSteel);
                d.AddCylinder(ch + new Vector3(0f, 0.56f, 0f), 0.09f, 0.09f, 0.03f, 10, SwBrassGold);
            }
            d.AddFullBeveledBox(new Vector3(-1.75f, 0.34f, -1.65f), new Vector3(0.86f, 0.44f, 0.58f), Quaternion.Euler(0f, 6f, 0f), SwToastGold, 0.035f);
            return d;
        }

        private static MeshDraft BuildCraftWorkshopInterior()
        {
            // Shared cavity of B_CraftWorkshop ([-3.55..+1.60, +0.50..+2.75]) AND B_MaterialWorkshop ([-3.62..+0.20, +0.65..+2.74]):
            // Strictly inside x in [-3.10..-0.20], z in [+0.88..+2.42], plinth top y=0.56!
            var d = new MeshDraft();
            const float fy = 0.56f;
            d.AddFloorPlanks(2.85f, 1.50f, 1.65f, fy, 7, SwHoneyOak, SwChestnut, SwDarkWalnut, xCenter: -1.65f);

            // Compact stone kiln/furnace strictly inside back-left (x=-2.55, z=2.04, xMin=-2.98, zMax=2.34)
            Vector3 kiln = new Vector3(-2.55f, fy, 2.04f);
            d.AddFullBeveledBox(kiln + new Vector3(0f, 0.46f, 0f), new Vector3(0.86f, 0.92f, 0.60f), Quaternion.identity, SwWarmStone, 0.025f);
            d.AddBrickArchVault(kiln + new Vector3(0f, 0.26f, -0.22f), 0.52f, 0.40f, 0.26f, 0.09f, 8, SwBrickDark, SwWarmStone);
            d.AddBox(kiln + new Vector3(0f, 0.28f, -0.18f), new Vector3(0.36f, 0.18f, 0.22f), Quaternion.identity, SwGlowEmber, true);
            d.AddFlamesCluster(kiln + new Vector3(0f, 0.25f, -0.18f), 0.75f);

            // Heavy iron anvil seated flush (-2mm) on oak stump top y=0.40 (x=-1.72, z=2.00)
            Vector3 anv = new Vector3(-1.72f, fy, 2.00f);
            d.AddCylinder(anv, 0.24f, 0.22f, 0.40f, 12, SwBarkBrown);
            d.AddFullBeveledBox(anv + new Vector3(0f, 0.488f, 0f), new Vector3(0.46f, 0.18f, 0.24f), Quaternion.identity, SwIron, 0.02f);
            d.AddCylinderOriented(anv + new Vector3(0.20f, 0.51f, 0f), anv + new Vector3(0.42f, 0.53f, 0f), 0.075f, 0.024f, 8, SwIron);

            // Carpenter's workbench with legs planted cleanly to y=0, drawers, vise & blueprint (x=-0.80, z=2.06)
            Vector3 wb = new Vector3(-0.80f, fy, 2.06f);
            d.AddFullBeveledBox(wb + new Vector3(0f, 0.68f, 0f), new Vector3(1.04f, 0.10f, 0.56f), Quaternion.identity, SwGoldenPine, 0.02f);
            d.AddFramePanel(wb + new Vector3(-0.22f, 0.48f, -0.20f), 0.36f, 0.18f, 0.04f, 0.03f, Quaternion.identity, SwDarkWalnut, SwChestnut);
            d.AddFramePanel(wb + new Vector3( 0.22f, 0.48f, -0.20f), 0.36f, 0.18f, 0.04f, 0.03f, Quaternion.identity, SwDarkWalnut, SwChestnut);
            for (int lx = -1; lx <= 1; lx += 2)
                for (int lz = -1; lz <= 1; lz += 2)
                    d.AddBox(wb + new Vector3(lx * 0.44f, 0.32f, lz * 0.20f), new Vector3(0.09f, 0.64f, 0.09f), Quaternion.identity, SwDarkWalnut);
            d.AddBox(wb + new Vector3(-0.14f, 0.743f, 0f), new Vector3(0.46f, 0.03f, 0.34f), Quaternion.Euler(0f, 6f, 0f), SwQuiltSky);
            d.AddFullBeveledBox(wb + new Vector3( 0.32f, 0.73f, -0.22f), new Vector3(0.16f, 0.14f, 0.14f), Quaternion.identity, SwIron, 0.01f);

            d.AddGlowingLantern(new Vector3(-1.65f, fy + 1.44f, 2.12f), 0.82f, SwGlowWarmLamp);
            return d;
        }

        private static MeshDraft BuildFineCraftFactoryInterior()
        {
            // B_FineCraftFactory cathedral hall clear of left furnace cylinder (x > -1.05): x in [-0.95..+1.95], z in [-0.25..+2.15]
            var d = new MeshDraft();
            const float fy = 0.22f;
            d.AddFloorPlanks(2.85f, 2.20f, 0.95f, fy, 7, SwCreamWood, SwHoneyOak, SwDarkWalnut, xCenter: 0.50f);
            d.AddWovenRug(new Vector3(0.50f, fy + 0.006f, 0.48f), 1.90f, 0.86f, SwQuiltSky, SwLinenWhite);

            // Precision artisan kiln strictly clear of left furnace (x=-0.42, z=1.64, xMin=-0.88 > -1.05!)
            Vector3 kiln = new Vector3(-0.42f, fy, 1.64f);
            d.AddFullBeveledBox(kiln + new Vector3(0f, 0.52f, 0f), new Vector3(0.92f, 1.04f, 0.76f), Quaternion.identity, SwTerracotta, 0.03f);
            d.AddBrickArchVault(kiln + new Vector3(0f, 0.32f, -0.28f), 0.56f, 0.44f, 0.30f, 0.09f, 8, SwWarmStone, SwBrickDark);
            d.AddBox(kiln + new Vector3(0f, 0.34f, -0.22f), new Vector3(0.40f, 0.20f, 0.24f), Quaternion.identity, SwGlowEmber, true);
            d.AddFlamesCluster(kiln + new Vector3(0f, 0.32f, -0.22f), 0.82f);

            // Central precision drafting bench (x=0.58, z=1.60, front z=1.26, legs seated flush at y=0)
            Vector3 wb = new Vector3(0.58f, fy, 1.60f);
            d.AddFullBeveledBox(wb + new Vector3(0f, 0.70f, 0f), new Vector3(0.96f, 0.10f, 0.68f), Quaternion.identity, SwGoldenPine, 0.02f);
            d.AddFramePanel(wb + new Vector3(0f, 0.50f, -0.22f), 0.66f, 0.22f, 0.04f, 0.035f, Quaternion.identity, SwDarkWalnut, SwChestnut);
            d.AddBox(wb + new Vector3(-0.38f, 0.33f, 0f), new Vector3(0.11f, 0.66f, 0.52f), Quaternion.identity, SwDarkWalnut);
            d.AddBox(wb + new Vector3( 0.38f, 0.33f, 0f), new Vector3(0.11f, 0.66f, 0.52f), Quaternion.identity, SwDarkWalnut);
            d.AddBox(wb + new Vector3(0f, 0.76f, 0f), new Vector3(0.62f, 0.03f, 0.44f), Quaternion.identity, SwQuiltSky);

            // Ceramic glazing wheel + hollow lathed porcelain amphorae seated flush (no floating gaps!)
            Vector3 glz = new Vector3(1.48f, fy, 1.52f);
            d.AddFullBeveledBox(glz + new Vector3(0f, 0.34f, 0f), new Vector3(0.76f, 0.68f, 0.66f), Quaternion.identity, SwCedarWarm, 0.025f);
            d.AddCylinder(glz + new Vector3(-0.10f, 0.678f, 0f), 0.20f, 0.20f, 0.05f, 14, SwSteel);
            d.AddLathed(glz + new Vector3(-0.10f, 0.726f, 0f), new[] { 0.07f, 0f, 0.11f, 0.08f, 0.085f, 0.16f, 0.055f, 0.22f, 0.07f, 0.25f, 0.052f, 0.25f, 0.042f, 0.18f, 0.06f, 0.04f }, 16, SwQuiltMint, capTop: false);
            d.AddLathed(glz + new Vector3( 0.18f, 0.678f, 0.08f), new[] { 0.065f, 0f, 0.105f, 0.09f, 0.075f, 0.19f, 0.05f, 0.24f, 0.036f, 0.24f, 0.05f, 0.16f }, 16, SwBerryPink, capTop: false);

            d.AddGlowingLantern(new Vector3(0.55f, fy + 1.62f, 1.72f), 0.88f, SwGlowWarmLamp);
            return d;
        }

        private static MeshDraft BuildResearchInstituteInterior()
        {
            // B_ResearchInstitute is a CIRCULAR observatory rotunda at (-1.35, +0.45), r=1.70, plinth top y=0.40 -> yTop=0.42
            var d = new MeshDraft();
            const float fy = 0.42f;
            const float rx = -1.35f;
            const float rz = 0.45f;
            d.AddRoundFloor(new Vector3(rx, 0f, rz), 1.38f, fy, SwDarkWalnut, SwBrassGold);
            d.AddCylinder(new Vector3(rx, fy + 0.006f, rz - 0.18f), 0.72f, 0.72f, 0.016f, 20, SwSlateBlue);
            d.AddCylinder(new Vector3(rx, fy + 0.018f, rz - 0.18f), 0.54f, 0.54f, 0.012f, 20, SwQuiltLavender);

            // Brass star-gazing telescope on tripod strictly inside rotunda (x=-1.92, z=0.88 -> dist from center=0.71m << 1.70m!)
            Vector3 tel = new Vector3(rx - 0.56f, fy, rz + 0.42f);
            Vector3 pivot = tel + new Vector3(0f, 0.88f, 0f);
            for (int k = 0; k < 3; k++)
            {
                float ang = k * Mathf.PI * 2f / 3f + 0.4f;
                Vector3 foot = tel + new Vector3(Mathf.Cos(ang) * 0.30f, 0f, Mathf.Sin(ang) * 0.30f);
                d.AddCylinderOriented(foot, pivot, 0.036f, 0.030f, 7, SwChestnut);
            }
            d.AddSphere(pivot, 0.072f, 8, 6, SwBrassGold);
            Vector3 eyeEnd = pivot + new Vector3(0.20f, -0.14f, -0.32f);
            Vector3 skyEnd = pivot + new Vector3(-0.28f, 0.44f, 0.46f);
            d.AddCylinderOriented(eyeEnd, skyEnd, 0.062f, 0.12f, 12, SwBrassGold);
            d.AddCylinderOriented(skyEnd, skyEnd + (skyEnd - eyeEnd).normalized * 0.06f, 0.12f, 0.12f, 12, SwGlowCrystal, true);

            // Star-chart desk with paneled pedestal drawers & glowing celestial astrolabe strictly inside rotunda (x=-0.76, z=0.92)
            Vector3 dsk = new Vector3(rx + 0.58f, fy, rz + 0.46f);
            d.AddFullBeveledBox(dsk + new Vector3(0f, 0.66f, 0f), new Vector3(0.94f, 0.08f, 0.52f), Quaternion.identity, SwHoneyOak, 0.02f);
            d.AddFramePanel(dsk + new Vector3(-0.38f, 0.32f, -0.18f), 0.18f, 0.56f, 0.04f, 0.03f, Quaternion.identity, SwDarkWalnut, SwChestnut);
            d.AddFramePanel(dsk + new Vector3( 0.38f, 0.32f, -0.18f), 0.18f, 0.56f, 0.04f, 0.03f, Quaternion.identity, SwDarkWalnut, SwChestnut);
            d.AddBox(dsk + new Vector3(-0.38f, 0.32f, 0f), new Vector3(0.16f, 0.62f, 0.42f), Quaternion.identity, SwDarkWalnut);
            d.AddBox(dsk + new Vector3( 0.38f, 0.32f, 0f), new Vector3(0.16f, 0.62f, 0.42f), Quaternion.identity, SwDarkWalnut);
            d.AddBox(dsk + new Vector3(-0.14f, 0.72f, -0.02f), new Vector3(0.46f, 0.03f, 0.32f), Quaternion.Euler(0f, -6f, 0f), SwFlourCream);
            d.AddLathed(dsk + new Vector3(0.24f, 0.70f, 0.02f), new[] { 0.105f, 0f, 0.055f, 0.04f, 0.045f, 0.10f, 0.07f, 0.13f }, 12, SwBrassGold);
            d.AddSphere(dsk + new Vector3(0.24f, 0.98f, 0.02f), 0.15f, 12, 9, SwGlowCrystal, 1.0f, true);

            // Compact curved-friendly bookshelf strictly inside back of rotunda (z=1.42 -> dist 0.97m << 1.70m!)
            d.AddBookshelf(new Vector3(rx, fy, rz + 0.96f), 0.74f, 1.32f, 0.26f, 0f);
            d.AddGlowingLantern(new Vector3(rx, fy + 1.54f, rz + 0.86f), 0.78f, SwGlowWarmLamp);
            return d;
        }

        private static MeshDraft BuildCottageInterior()
        {
            // B_MushroomCottage is a CIRCULAR stem at (0, +0.32), r_top=1.38 -> keep ALL geometry inside r <= 1.24m!
            var d = new MeshDraft();
            const float fy = 0.22f;
            d.AddRoundFloor(new Vector3(0f, 0f, 0.32f), 1.22f, fy, SwHoneyOak, SwChestnut);
            d.AddWovenRug(new Vector3(0.16f, fy + 0.006f, 0.08f), 0.92f, 0.56f, SwQuiltLavender, SwLinenWhite);

            // Low-profile cozy oak platform + futon quilt (right headboard edge x=-0.193, leaving 19.3cm clean gap to fireplace left brick column x=0.00!)
            d.AddCozyBed(new Vector3(-0.58f, fy, 0.46f), 0f, SwQuiltCoral, nightstandOffsetX: 0.52f, nightstandOffsetZ: 0.38f, includeNightstand: false, widthScale: 0.88f);

            // Hero RPG Cozy Brick & Oak Fireplace strictly inside circle back-right (max corner radius ~1.23m << 1.38m, 19.3cm clear of bed!)
            d.AddCozyFireplace(new Vector3(0.34f, fy, 1.10f), 0.68f, 1.16f, 0.30f, 0f);

            // Compact round tea table with hollow porcelain teacup, saucer & lidded teapot with full D-handle & spout (16cm clear of fireplace!)
            Vector3 tbl = new Vector3(0.62f, fy, 0.44f);
            d.AddLathed(tbl, new[] { 0.14f, 0f, 0.048f, 0.06f, 0.042f, 0.45f, 0.26f, 0.48f, 0.26f, 0.53f }, 18, SwChestnut);
            Vector3 tp = tbl + new Vector3(0.03f, 0.528f, 0.02f);
            d.AddLathed(tp, new[] { 0.048f, 0f, 0.092f, 0.048f, 0.082f, 0.092f, 0.048f, 0.112f, 0.054f, 0.116f, 0.036f, 0.138f, 0.014f, 0.152f }, 18, SwQuiltMint);
            d.AddSphere(tp + new Vector3(0f, 0.155f, 0f), 0.015f, 8, 6, SwBrassGold);
            // Curved teapot pouring spout (2-segment elbow)
            d.AddCylinderOriented(tp + new Vector3(-0.075f, 0.045f, 0f), tp + new Vector3(-0.115f, 0.088f, 0f), 0.017f, 0.012f, 8, SwQuiltMint);
            d.AddCylinderOriented(tp + new Vector3(-0.113f, 0.086f, 0f), tp + new Vector3(-0.142f, 0.122f, 0f), 0.012f, 0.008f, 8, SwQuiltMint);
            // Closed D-shaped teapot handle loop (top, outer back, bottom struts)
            d.AddCylinderOriented(tp + new Vector3( 0.066f, 0.098f, 0f), tp + new Vector3( 0.116f, 0.094f, 0f), 0.011f, 0.011f, 8, SwQuiltMint);
            d.AddCylinderOriented(tp + new Vector3( 0.116f, 0.094f, 0f), tp + new Vector3( 0.116f, 0.042f, 0f), 0.011f, 0.011f, 8, SwQuiltMint);
            d.AddCylinderOriented(tp + new Vector3( 0.116f, 0.042f, 0f), tp + new Vector3( 0.074f, 0.036f, 0f), 0.011f, 0.011f, 8, SwQuiltMint);
            // Hollow porcelain teacup (outer wall -> rim -> inner wall -> inner floor) + saucer
            Vector3 cupPos = tbl + new Vector3(-0.15f, 0.528f, -0.07f);
            d.AddLathed(cupPos, new[] { 0.035f, 0f, 0.056f, 0.008f, 0.025f, 0.010f, 0.044f, 0.052f, 0.036f, 0.052f, 0.022f, 0.016f, 0.004f, 0.015f }, 16, SwLinenWhite, capTop: false);
            return d;
        }

        private static MeshDraft BuildApartmentInterior()
        {
            // B_CreamApartment Lv1 hollow cavity behind staggered unit bay boxes (z >= 0.90):
            // Strictly inside x in [-0.72..+2.22], z in [+1.04..+2.34], plinth top y=0.38 -> yTop=0.40!
            var d = new MeshDraft();
            const float fy = 0.40f;
            d.AddFloorPlanks(2.90f, 1.26f, 1.68f, fy, 7, SwGoldenPine, SwCreamWood, SwHoneyOak, xCenter: 0.75f);
            d.AddWovenRug(new Vector3(0.75f, fy + 0.006f, 1.38f), 1.34f, 0.54f, SwQuiltMint, SwLinenWhite);

            // Twin low-profile futon beds flanking center hearth alcove cleanly (1.00m wide clear space between beds!)
            d.AddCozyBed(new Vector3(-0.18f, fy, 1.72f), 0f, SwQuiltCoral, includeNightstand: false);
            d.AddCozyBed(new Vector3( 1.68f, fy, 1.72f), 0f, SwQuiltSky,   includeNightstand: false);

            // Hero RPG Cozy Brick Fireplace along back center wall (z=2.16, front apron z=1.94, back z=2.30 < 2.34)
            d.AddCozyFireplace(new Vector3(0.75f, fy, 2.16f), 0.78f, 1.24f, 0.28f, 0f);

            // Compact coffee table with lathed berry teapot at (0.75, fy, 1.80 -> zMin=1.69, >=0.09m clear of slot2 & handR!)
            Vector3 tbl = new Vector3(0.75f, fy, 1.80f);
            d.AddFullBeveledBox(tbl + new Vector3(0f, 0.34f, 0f), new Vector3(0.46f, 0.06f, 0.22f), Quaternion.identity, SwHoneyOak, 0.015f);
            d.AddBox(tbl + new Vector3(-0.17f, 0.17f, 0f), new Vector3(0.05f, 0.32f, 0.16f), Quaternion.identity, SwChestnut);
            d.AddBox(tbl + new Vector3( 0.17f, 0.17f, 0f), new Vector3(0.05f, 0.32f, 0.16f), Quaternion.identity, SwChestnut);
            d.AddLathed(tbl + new Vector3(0f, 0.37f, 0f), new[] { 0.048f, 0f, 0.075f, 0.045f, 0.052f, 0.095f, 0.028f, 0.12f }, 10, SwBerryPink);
            return d;
        }

        private static MeshDraft BuildGardenVillaInterior()
        {
            // B_GardenVilla main manor wing clear of left turret (x > -1.15) AND back-right brick chimney (x < 1.98):
            // Strictly inside x in [-0.66..+1.92], z in [+0.24..+2.12], raised stone plinth top y=0.50 -> yTop=0.52!
            var d = new MeshDraft();
            const float fy = 0.52f;
            d.AddFloorPlanks(2.58f, 1.88f, 1.18f, fy, 7, SwCreamWood, SwGoldenPine, SwCedarWarm, xCenter: 0.63f);
            d.AddWovenRug(new Vector3(0.63f, fy + 0.006f, 0.78f), 1.72f, 0.84f, SwQuiltLavender, SwRugMustard);

            // Twin low-profile manor beds framing central hearth alcove (0.84m clean span between beds!)
            d.AddCozyBed(new Vector3(-0.22f, fy, 1.54f), 0f, SwQuiltCoral, includeNightstand: false);
            d.AddCozyBed(new Vector3( 1.48f, fy, 1.54f), 0f, SwQuiltMint,  includeNightstand: false);

            // Grand Manor Cozy Fireplace tucked against back center wall (z=1.92, zMax=2.09 < 2.12!)
            d.AddCozyFireplace(new Vector3(0.63f, fy, 1.92f), 0.76f, 1.28f, 0.32f, 0f);

            // Conservatory carved tea table at (0.63, fy, 1.32) with lidded brass teapot & hollow china teacup
            Vector3 tbl = new Vector3(0.63f, fy, 1.32f);
            d.AddLathed(tbl, new[] { 0.16f, 0f, 0.055f, 0.06f, 0.05f, 0.48f, 0.30f, 0.51f, 0.30f, 0.56f }, 16, SwChestnut);
            Vector3 gtp = tbl + new Vector3(0.02f, 0.558f, 0f);
            d.AddLathed(gtp, new[] { 0.05f, 0f, 0.094f, 0.05f, 0.078f, 0.10f, 0.048f, 0.125f, 0.025f, 0.145f }, 16, SwBrassGold);
            d.AddCylinderOriented(gtp + new Vector3(-0.075f, 0.05f, 0f), gtp + new Vector3(-0.135f, 0.11f, 0f), 0.016f, 0.009f, 8, SwBrassGold);
            d.AddCylinderOriented(gtp + new Vector3( 0.07f, 0.095f, 0f), gtp + new Vector3( 0.115f, 0.09f, 0f), 0.010f, 0.010f, 8, SwBrassGold);
            d.AddCylinderOriented(gtp + new Vector3( 0.115f, 0.09f, 0f), gtp + new Vector3( 0.115f, 0.04f, 0f), 0.010f, 0.010f, 8, SwBrassGold);
            d.AddCylinderOriented(gtp + new Vector3( 0.115f, 0.04f, 0f), gtp + new Vector3( 0.075f, 0.036f, 0f), 0.010f, 0.010f, 8, SwBrassGold);
            d.AddLathed(tbl + new Vector3(-0.15f, 0.558f, -0.04f), new[] { 0.032f, 0f, 0.052f, 0.008f, 0.024f, 0.010f, 0.042f, 0.05f, 0.034f, 0.05f, 0.020f, 0.016f, 0.004f, 0.015f }, 14, SwLinenWhite, capTop: false);
            return d;
        }

        private static MeshDraft BuildTownPlazaInterior()
        {
            // B_TownPlaza raised dais top y=0.28 -> fy=0.30; twin lanterns pulled cleanly inward to x=±1.55 (0 pillar graze!)
            var d = new MeshDraft();
            const float fy = 0.30f;
            Vector3 bell = new Vector3(0f, fy, -2.05f);
            d.AddFullBeveledBox(bell + new Vector3(0f, 0.10f, 0f), new Vector3(1.50f, 0.20f, 0.68f), Quaternion.identity, SwWarmStone, 0.03f);
            d.AddFullBeveledBox(bell + new Vector3(-0.54f, 0.94f, 0f), new Vector3(0.14f, 1.52f, 0.14f), Quaternion.identity, SwChestnut, 0.015f);
            d.AddFullBeveledBox(bell + new Vector3( 0.54f, 0.94f, 0f), new Vector3(0.14f, 1.52f, 0.14f), Quaternion.identity, SwChestnut, 0.015f);
            d.AddFullBeveledBox(bell + new Vector3(0f, 1.74f, 0f), new Vector3(1.48f, 0.18f, 0.32f), Quaternion.identity, SwTerracotta, 0.03f);
            d.AddLathed(bell + new Vector3(0f, 1.04f, 0f), new[] { 0.30f, 0f, 0.24f, 0.12f, 0.18f, 0.32f, 0.14f, 0.46f, 0.04f, 0.48f }, 16, SwBrassGold);
            d.AddSphere(bell + new Vector3(0f, 1.00f, 0f), 0.095f, 8, 6, SwCopper);

            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 p = new Vector3(s * 1.52f, fy, -2.22f);
                d.AddCylinder(p, 0.20f, 0.16f, 0.88f, 10, SwWarmStone);
                d.AddGlowingLantern(p + new Vector3(0f, 1.04f, 0f), 0.84f, SwGlowWarmLamp);
            }
            return d;
        }

        private static MeshDraft BuildWarehouseInterior()
        {
            // B_TuanziWarehouse timber body (x in [-2.05..+2.05], z in [+0.05..+2.75]), dock zf=0.70 + stone plinth 0.32 -> fy=1.04!
            // Floor planks strictly inset in z in [+1.27..+2.37] so the inward-swinging front door (z=0.05, w=1.22 -> max sweep z=1.11) clears with >=0.16m!
            var d = new MeshDraft();
            const float fy = 1.04f;
            d.AddFloorPlanks(3.15f, 1.00f, 1.82f, fy, 7, SwSawdust, SwHoneyOak, SwDarkWalnut);

            d.AddFramePanel(new Vector3(-0.84f, fy + 0.30f, 1.66f), 0.70f, 0.58f, 0.70f, 0.09f, Quaternion.Euler(0f, 6f, 0f), SwDarkWalnut, SwCedarWarm);
            d.AddFramePanel(new Vector3(-0.14f, fy + 0.30f, 1.70f), 0.64f, 0.58f, 0.64f, 0.09f, Quaternion.Euler(0f, -8f, 0f), SwDarkWalnut, SwGoldenPine);
            d.AddFullBeveledBox(new Vector3(-0.54f, fy + 0.86f, 1.68f), new Vector3(0.62f, 0.54f, 0.62f), Quaternion.Euler(0f, 12f, 0f), SwHoneyOak, 0.025f);
            d.AddLathed(new Vector3(-1.38f, fy, 1.58f), new[] { 0.16f, 0f, 0.21f, 0.28f, 0.16f, 0.56f }, 14, SwChestnut);

            Vector3 dsk = new Vector3(0.84f, fy, 1.62f);
            d.AddFullBeveledBox(dsk + new Vector3(0f, 0.70f, 0f), new Vector3(1.18f, 0.09f, 0.66f), Quaternion.identity, SwHoneyOak, 0.02f);
            d.AddBox(dsk + new Vector3(-0.46f, 0.35f, 0f), new Vector3(0.12f, 0.66f, 0.52f), Quaternion.identity, SwDarkWalnut);
            d.AddBox(dsk + new Vector3( 0.46f, 0.35f, 0f), new Vector3(0.12f, 0.66f, 0.52f), Quaternion.identity, SwDarkWalnut);
            d.AddBox(dsk + new Vector3(-0.24f, 0.76f, 0f), new Vector3(0.42f, 0.04f, 0.32f), Quaternion.identity, SwFlourCream);
            d.AddDetailedCashRegister(dsk + new Vector3(0.24f, 0.745f, -0.02f), 180f, 0.84f);
            d.AddGlowingLantern(dsk + new Vector3(0.42f, 0.90f, 0.18f), 0.68f, SwGlowWarmLamp);
            return d;
        }

        private static MeshDraft BuildArcadeInterior()
        {
            // B_ClawArcade raised candy platform y=0.62 -> fy=0.64 (0 wall pierce already!)
            var d = new MeshDraft();
            const float fy = 0.64f;
            d.AddFloorPlanks(4.65f, 2.65f, 0.85f, fy, 9, SwQuiltSky, SwCreamWood, SwQuiltCoral);
            d.AddWovenRug(new Vector3(0f, fy + 0.006f, 0.30f), 2.60f, 1.05f, SwQuiltLavender, SwButterYellow);

            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 cm = new Vector3(s * 1.34f, fy, 1.56f);
                d.AddFullBeveledBox(cm + new Vector3(0f, 0.44f, 0f), new Vector3(1.04f, 0.88f, 0.84f), Quaternion.identity, s < 0 ? SwQuiltCoral : SwQuiltMint, 0.03f);
                // Control deck + joystick ball
                d.AddFullBeveledBox(cm + new Vector3(0f, 0.86f, -0.38f), new Vector3(0.88f, 0.08f, 0.22f), Quaternion.Euler(14f, 0f, 0f), SwCreamWood, 0.015f);
                d.AddSphere(cm + new Vector3(-0.12f, 0.94f, -0.40f), 0.045f, 8, 6, SwBerryPink);
                d.AddBox(cm + new Vector3(0f, 1.18f, 0f), new Vector3(0.92f, 0.60f, 0.72f), Quaternion.identity, SwGlowSteam, true);
                d.AddFullBeveledBox(cm + new Vector3(0f, 1.58f, 0f), new Vector3(1.08f, 0.22f, 0.86f), Quaternion.identity, SwGlowRose, 0.025f, true);
                d.AddSphere(cm + new Vector3(-0.18f, 1.00f, 0f), 0.15f, 8, 6, SwButterYellow);
                d.AddSphere(cm + new Vector3( 0.18f, 1.00f, 0.05f), 0.15f, 8, 6, SwBlossomPink);
            }
            // Central token & prize counter + Detailed Brass Cash Register
            Vector3 ac = new Vector3(0f, fy, 1.48f);
            d.AddFullBeveledBox(ac + new Vector3(0f, 0.34f, 0f), new Vector3(1.22f, 0.68f, 0.58f), Quaternion.identity, SwCreamWood, 0.025f);
            d.AddFramePanel(ac + new Vector3(0f, 0.32f, -0.28f), 0.96f, 0.44f, 0.03f, 0.06f, Quaternion.identity, SwHoneyOak, SwQuiltLavender);
            d.AddDetailedCashRegister(ac + new Vector3(0f, 0.68f, -0.02f), 180f, 0.88f);
            d.AddSphere(ac + new Vector3(-0.38f, 0.82f, 0.02f), 0.14f, 8, 6, SwQuiltCoral);
            d.AddSphere(ac + new Vector3( 0.38f, 0.82f, 0.02f), 0.14f, 8, 6, SwQuiltMint);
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
                d.AddFullBeveledBox(p, new Vector3(0.46f, 0.78f, 0.34f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f), i % 3 == 0 ? SwSlateGray : SwWarmStone, 0.035f);
            }
            // Shimmering water disc inside well
            d.AddCylinder(new Vector3(0f, 0.58f, 0f), 0.74f, 0.74f, 0.05f, 14, SwQuiltSky);
            // Twin sturdy oak posts
            d.AddFullBeveledBox(new Vector3(-0.98f, 1.46f, 0f), new Vector3(0.18f, 2.35f, 0.18f), Quaternion.identity, SwChestnut, 0.018f);
            d.AddFullBeveledBox(new Vector3( 0.98f, 1.46f, 0f), new Vector3(0.18f, 2.35f, 0.18f), Quaternion.identity, SwChestnut, 0.018f);
            // Windlass axle & lathed oak bucket with brass rim
            d.AddCylinderOriented(new Vector3(-1.12f, 1.82f, 0f), new Vector3(1.18f, 1.82f, 0f), 0.06f, 0.06f, 8, SwDarkWalnut);
            d.AddCylinderOriented(new Vector3(0f, 1.82f, 0f), new Vector3(0f, 1.24f, 0f), 0.025f, 0.025f, 6, SwSawdust);
            d.AddLathed(new Vector3(0f, 0.96f, 0f), new[] { 0.19f, 0f, 0.23f, 0.16f, 0.25f, 0.32f, 0.22f, 0.34f }, 12, SwCedarWarm);
            d.AddCylinder(new Vector3(0f, 1.22f, 0f), 0.245f, 0.252f, 0.035f, 12, SwIron);
            // Pitched terracotta shingle canopy
            d.AddFullBeveledBox(new Vector3(0f, 2.74f, -0.58f), new Vector3(2.45f, 0.16f, 1.45f), Quaternion.Euler(32f, 0f, 0f), SwTerracotta, 0.03f);
            d.AddFullBeveledBox(new Vector3(0f, 2.74f,  0.58f), new Vector3(2.45f, 0.16f, 1.45f), Quaternion.Euler(-32f, 0f, 0f), SwTerracotta, 0.03f);
            d.AddFullBeveledBox(new Vector3(0f, 3.16f, 0f), new Vector3(2.56f, 0.22f, 0.26f), Quaternion.identity, SwBrickDark, 0.03f);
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
                d.AddFullBeveledBox(new Vector3(s * 2.05f, 0.72f, 0f), new Vector3(0.86f, 1.44f, 0.86f), Quaternion.identity, SwWarmStone, 0.045f);
                d.AddFullBeveledBox(new Vector3(s * 2.05f, 2.38f, 0f), new Vector3(0.46f, 2.10f, 0.46f), Quaternion.identity, SwChestnut, 0.035f);
                d.AddPottedPlant(new Vector3(s * 2.05f, 0f, -0.72f), 0.92f);
            }
            // Overhead timber beam & curved gable roof
            d.AddFullBeveledBox(new Vector3(0f, 3.38f, 0f), new Vector3(4.95f, 0.38f, 0.62f), Quaternion.identity, SwDarkWalnut, 0.035f);
            d.AddFullBeveledBox(new Vector3(0f, 4.18f, -0.45f), new Vector3(5.30f, 0.18f, 1.25f), Quaternion.Euler(28f, 0f, 0f), SwTerracotta, 0.035f);
            d.AddFullBeveledBox(new Vector3(0f, 4.18f,  0.45f), new Vector3(5.30f, 0.18f, 1.25f), Quaternion.Euler(-28f, 0f, 0f), SwTerracotta, 0.035f);
            // Glowing double-sided village clockface + brass clock hands
            d.AddCylinderOriented(new Vector3(0f, 3.68f, -0.42f), new Vector3(0f, 3.68f, 0.42f), 0.62f, 0.62f, 18, SwBrassGold);
            d.AddCylinderOriented(new Vector3(0f, 3.68f, -0.46f), new Vector3(0f, 3.68f, 0.46f), 0.50f, 0.50f, 18, SwGlowClock, true);
            for (int zSign = -1; zSign <= 1; zSign += 2)
            {
                d.AddBox(new Vector3(0f, 3.79f, zSign * 0.475f), new Vector3(0.045f, 0.24f, 0.025f), Quaternion.identity, SwDarkWalnut);
                d.AddBox(new Vector3(0.11f, 3.68f, zSign * 0.475f), new Vector3(0.20f, 0.04f, 0.025f), Quaternion.identity, SwDarkWalnut);
            }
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
            // Picnic table + lathed teapot + teacups + hanging fairy lanterns
            d.AddFullBeveledBox(new Vector3(0f, 0.78f, 0f), new Vector3(1.65f, 0.11f, 0.96f), Quaternion.identity, SwGoldenPine, 0.02f);
            d.AddBox(new Vector3(-0.62f, 0.40f, 0f), new Vector3(0.12f, 0.72f, 0.74f), Quaternion.identity, SwChestnut);
            d.AddBox(new Vector3( 0.62f, 0.40f, 0f), new Vector3(0.12f, 0.72f, 0.74f), Quaternion.identity, SwChestnut);
            d.AddFullBeveledBox(new Vector3(0f, 0.42f, -0.78f), new Vector3(1.50f, 0.10f, 0.36f), Quaternion.identity, SwHoneyOak, 0.02f);
            d.AddFullBeveledBox(new Vector3(0f, 0.42f,  0.78f), new Vector3(1.50f, 0.10f, 0.36f), Quaternion.identity, SwHoneyOak, 0.02f);
            d.AddLathed(new Vector3(0f, 0.835f, 0f), new[] { 0.08f, 0f, 0.13f, 0.07f, 0.09f, 0.14f, 0.045f, 0.17f }, 12, SwQuiltMint);
            d.AddLathed(new Vector3(-0.34f, 0.835f, -0.14f), new[] { 0.045f, 0f, 0.058f, 0.065f, 0.05f, 0.075f }, 8, SwLinenWhite);
            d.AddLathed(new Vector3( 0.34f, 0.835f,  0.14f), new[] { 0.045f, 0f, 0.058f, 0.065f, 0.05f, 0.075f }, 8, SwLinenWhite);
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

            private void AddHullQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 interiorCenter, Vector2 uv, bool glow)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-10f) return;
                Vector3 faceMid = (a + b + c + d) * 0.25f;
                if (Vector3.Dot(n, faceMid - interiorCenter) < 0f)
                {
                    AddQuad(a, d, c, b, uv, glow);
                }
                else
                {
                    AddQuad(a, b, c, d, uv, glow);
                }
            }

            private void AddHullTri(Vector3 a, Vector3 b, Vector3 c, Vector3 interiorCenter, Vector2 uv, bool glow)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-10f) return;
                Vector3 faceMid = (a + b + c) / 3f;
                if (Vector3.Dot(n, faceMid - interiorCenter) < 0f)
                {
                    AddTri(a, c, b, uv, glow);
                }
                else
                {
                    AddTri(a, b, c, uv, glow);
                }
            }

            public void AddFullBeveledBox(Vector3 center, Vector3 size, Quaternion rot, int swatch, float bevel = 0.025f, bool glow = false)
            {
                float b = Mathf.Min(bevel, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.28f);
                if (b <= 0.003f)
                {
                    AddBox(center, size, rot, swatch, glow);
                    return;
                }

                Vector2 uv = SwatchUV(swatch);
                float hx = size.x * 0.5f, hy = size.y * 0.5f, hz = size.z * 0.5f;
                float ix = hx - b, iy = hy - b, iz = hz - b;
                Vector3 P(float x, float y, float z) => center + rot * new Vector3(x, y, z);

                // 6 inset main face quads (24 vertices forming a true 26-face chamfered prism)
                Vector3 f0 = P(-ix, -iy, -hz), f1 = P(-ix,  iy, -hz), f2 = P( ix,  iy, -hz), f3 = P( ix, -iy, -hz);
                Vector3 b0 = P( ix, -iy,  hz), b1 = P( ix,  iy,  hz), b2 = P(-ix,  iy,  hz), b3 = P(-ix, -iy,  hz);
                Vector3 l0 = P(-hx, -iy,  iz), l1 = P(-hx,  iy,  iz), l2 = P(-hx,  iy, -iz), l3 = P(-hx, -iy, -iz);
                Vector3 r0 = P( hx, -iy, -iz), r1 = P( hx,  iy, -iz), r2 = P( hx,  iy,  iz), r3 = P( hx, -iy,  iz);
                Vector3 t0 = P(-ix,  hy, -iz), t1 = P(-ix,  hy,  iz), t2 = P( ix,  hy,  iz), t3 = P( ix,  hy, -iz);
                Vector3 d0 = P(-ix, -hy,  iz), d1 = P(-ix, -hy, -iz), d2 = P( ix, -hy, -iz), d3 = P( ix, -hy,  iz);

                AddHullQuad(f0, f1, f2, f3, center, uv, glow); // -Z
                AddHullQuad(b0, b1, b2, b3, center, uv, glow); // +Z
                AddHullQuad(l0, l1, l2, l3, center, uv, glow); // -X
                AddHullQuad(r0, r1, r2, r3, center, uv, glow); // +X
                AddHullQuad(t0, t1, t2, t3, center, uv, glow); // +Y
                AddHullQuad(d0, d1, d2, d3, center, uv, glow); // -Y

                // 12 edge chamfers
                AddHullQuad(f1, t0, t3, f2, center, uv, glow); // Top-Front
                AddHullQuad(b1, t2, t1, b2, center, uv, glow); // Top-Back
                AddHullQuad(l1, t1, t0, l2, center, uv, glow); // Top-Left
                AddHullQuad(r1, t3, t2, r2, center, uv, glow); // Top-Right
                AddHullQuad(d1, f0, f3, d2, center, uv, glow); // Bot-Front
                AddHullQuad(d3, b0, b3, d0, center, uv, glow); // Bot-Back
                AddHullQuad(d0, l0, l3, d1, center, uv, glow); // Bot-Left
                AddHullQuad(d2, r3, r0, d3, center, uv, glow); // Bot-Right
                AddHullQuad(l3, l2, f1, f0, center, uv, glow); // Front-Left
                AddHullQuad(f3, f2, r1, r0, center, uv, glow); // Front-Right
                AddHullQuad(r3, r2, b1, b0, center, uv, glow); // Back-Right
                AddHullQuad(b3, b2, l1, l0, center, uv, glow); // Back-Left

                // 8 corner bevel triangles
                AddHullTri(f1, l2, t0, center, uv, glow);
                AddHullTri(f2, t3, r1, center, uv, glow);
                AddHullTri(b2, t1, l1, center, uv, glow);
                AddHullTri(b1, r2, t2, center, uv, glow);
                AddHullTri(f0, d1, l3, center, uv, glow);
                AddHullTri(f3, r0, d2, center, uv, glow);
                AddHullTri(b3, l0, d0, center, uv, glow);
                AddHullTri(b0, d3, r3, center, uv, glow);
            }

            public void AddLathed(Vector3 baseOrigin, float[] profileRadiusY, int segs, int swatch, bool glow = false, bool capTop = true)
            {
                if (profileRadiusY == null || profileRadiusY.Length < 4) return;
                int rings = profileRadiusY.Length / 2;
                int s = Mathf.Max(6, segs);
                Vector2 uv = SwatchUV(swatch);

                for (int r = 0; r < rings - 1; r++)
                {
                    float r0 = Mathf.Max(0.001f, profileRadiusY[r * 2]);
                    float y0 = profileRadiusY[r * 2 + 1];
                    float r1 = Mathf.Max(0.001f, profileRadiusY[(r + 1) * 2]);
                    float y1 = profileRadiusY[(r + 1) * 2 + 1];

                    for (int i = 0; i < s; i++)
                    {
                        float a0 = i * Mathf.PI * 2f / s;
                        float a1 = (i + 1) * Mathf.PI * 2f / s;
                        Vector3 d0 = new Vector3(Mathf.Sin(a0), 0f, Mathf.Cos(a0));
                        Vector3 d1 = new Vector3(Mathf.Sin(a1), 0f, Mathf.Cos(a1));

                        Vector3 b0 = baseOrigin + new Vector3(d0.x * r0, y0, d0.z * r0);
                        Vector3 b1 = baseOrigin + new Vector3(d1.x * r0, y0, d1.z * r0);
                        Vector3 t0 = baseOrigin + new Vector3(d0.x * r1, y1, d0.z * r1);
                        Vector3 t1 = baseOrigin + new Vector3(d1.x * r1, y1, d1.z * r1);
                        AddQuad(b0, b1, t1, t0, uv, glow);
                    }
                }

                float rBot = profileRadiusY[0], yBot = profileRadiusY[1];
                if (rBot > 0.003f)
                {
                    Vector3 pc = baseOrigin + new Vector3(0f, yBot, 0f);
                    for (int i = 0; i < s; i++)
                    {
                        float a0 = i * Mathf.PI * 2f / s;
                        float a1 = (i + 1) * Mathf.PI * 2f / s;
                        Vector3 p0 = baseOrigin + new Vector3(Mathf.Sin(a0) * rBot, yBot, Mathf.Cos(a0) * rBot);
                        Vector3 p1 = baseOrigin + new Vector3(Mathf.Sin(a1) * rBot, yBot, Mathf.Cos(a1) * rBot);
                        AddTri(pc, p1, p0, uv, glow);
                    }
                }

                float rTop = profileRadiusY[(rings - 1) * 2], yTop = profileRadiusY[(rings - 1) * 2 + 1];
                if (capTop && rTop > 0.003f)
                {
                    Vector3 pc = baseOrigin + new Vector3(0f, yTop, 0f);
                    for (int i = 0; i < s; i++)
                    {
                        float a0 = i * Mathf.PI * 2f / s;
                        float a1 = (i + 1) * Mathf.PI * 2f / s;
                        Vector3 p0 = baseOrigin + new Vector3(Mathf.Sin(a0) * rTop, yTop, Mathf.Cos(a0) * rTop);
                        Vector3 p1 = baseOrigin + new Vector3(Mathf.Sin(a1) * rTop, yTop, Mathf.Cos(a1) * rTop);
                        AddTri(pc, p0, p1, uv, glow);
                    }
                }
            }

            public void AddBrickArchVault(Vector3 center, float width, float height, float depth, float thickness, int segs, int swatch, int keystoneSwatch)
            {
                AddArchVault(center, width, height, depth, thickness, segs, swatch);
                AddFullBeveledBox(center + new Vector3(0f, height - thickness * 0.35f, -depth * 0.5f + 0.01f),
                    new Vector3(thickness * 1.15f, thickness * 1.45f, 0.07f), Quaternion.identity, keystoneSwatch, 0.008f);
            }

            public void AddOpenArchFrame(Vector3 baseCenter, float width, float height, float depth, float thickness, int segs, int swatch, int keystoneSwatch)
            {
                // Dedicated open arched doorframe ring with a 100% open through-aperture and ZERO solid back baffle
                float rxOut = width * 0.5f;
                float ryOut = height;
                float rxIn = Mathf.Max(0.12f, rxOut - thickness);
                float ryIn = Mathf.Max(0.12f, ryOut - thickness);
                float hz = depth * 0.5f;
                Vector2 uv = SwatchUV(swatch);

                int s = Mathf.Max(8, segs);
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

                    AddQuad(o0f, o0b, o1b, o1f, uv, false); // outer arch extrados
                    AddQuad(i0f, i1f, i1b, i0b, uv, false); // inner arch intrados (open aperture)
                    AddQuad(i0f, o0f, o1f, i1f, uv, false); // front arch rim
                    AddQuad(o0b, i0b, i1b, o1b, uv, false); // back arch rim

                    if (i == 0) AddQuad(o0b, o0f, i0f, i0b, uv, false); // left springing cap
                    if (i == s - 1) AddQuad(i1b, i1f, o1f, o1b, uv, false); // right springing cap
                }

                // Double-sided decorative keystone cap (sits within ring thickness so aperture stays 100% open)
                AddFullBeveledBox(baseCenter + new Vector3(0f, ryOut - thickness * 0.42f, 0f),
                    new Vector3(thickness * 1.15f, thickness * 1.18f, depth + 0.025f), Quaternion.identity, keystoneSwatch, 0.008f);
            }

            public void AddArchLunetteFanlight(Vector3 archBaseCenter, float rxIn, float ryIn, float sillY, float glassDepth, int segs, int glassSwatch, int muntinSwatch)
            {
                // Recessed curved leaded-glass fanlight lunette filling the upper arch crown above the transom sill bar (zero crown light gap!)
                float rx = rxIn + 0.016f;
                float ry = ryIn + 0.016f;
                float sinMin = Mathf.Clamp((sillY - archBaseCenter.y) / Mathf.Max(0.05f, ry), 0f, 0.96f);
                float aStart = Mathf.Asin(sinMin);
                float aEnd = Mathf.PI - aStart;
                float hz = glassDepth * 0.5f;
                Vector2 uv = SwatchUV(glassSwatch);

                Vector3 centerF = new Vector3(archBaseCenter.x, sillY, archBaseCenter.z - hz);
                Vector3 centerB = new Vector3(archBaseCenter.x, sillY, archBaseCenter.z + hz);

                int s = Mathf.Max(8, segs);
                for (int i = 0; i < s; i++)
                {
                    float a0 = Mathf.Lerp(aStart, aEnd, i / (float)s);
                    float a1 = Mathf.Lerp(aStart, aEnd, (i + 1) / (float)s);
                    Vector3 p0f = archBaseCenter + new Vector3(-Mathf.Cos(a0) * rx, Mathf.Sin(a0) * ry, -hz);
                    Vector3 p1f = archBaseCenter + new Vector3(-Mathf.Cos(a1) * rx, Mathf.Sin(a1) * ry, -hz);
                    Vector3 p0b = p0f + new Vector3(0f, 0f, glassDepth);
                    Vector3 p1b = p1f + new Vector3(0f, 0f, glassDepth);

                    // Front (-Z) and back (+Z) lunette glass faces + curved outer rim
                    AddTri(centerF, p0f, p1f, uv, true);
                    AddTri(centerB, p1b, p0b, uv, true);
                    AddQuad(p0f, p0b, p1b, p1f, uv, true);
                }

                // Sunburst timber muntin spokes framing the arched fanlight cleanly on both sides
                float[] spokeAngles = { Mathf.PI * 0.34f, Mathf.PI * 0.50f, Mathf.PI * 0.66f };
                foreach (float ang in spokeAngles)
                {
                    Vector3 rimPt = archBaseCenter + new Vector3(-Mathf.Cos(ang) * rxIn, Mathf.Sin(ang) * ryIn, 0f);
                    Vector3 mid = (new Vector3(archBaseCenter.x, sillY, archBaseCenter.z) + rimPt) * 0.5f;
                    Vector3 dir = rimPt - new Vector3(archBaseCenter.x, sillY, archBaseCenter.z);
                    float len = dir.magnitude;
                    if (len > 0.01f)
                    {
                        float deg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
                        AddBox(mid, new Vector3(0.022f, len + 0.012f, glassDepth + 0.020f), Quaternion.Euler(0f, 0f, deg), muntinSwatch);
                    }
                }
            }

            public void AddBurlapFlourSack(Vector3 baseCenter, float scale = 1f)
            {
                // Sculpted lofted burlap flour sack: flat seated base, plump belly, pinched cinched neck, rope tie, ruffled fabric fold lip & front label
                AddLathed(baseCenter, new[]
                {
                    0.050f * scale, 0.000f * scale,
                    0.060f * scale, 0.032f * scale,
                    0.059f * scale, 0.078f * scale,
                    0.044f * scale, 0.116f * scale,
                    0.021f * scale, 0.138f * scale,
                    0.037f * scale, 0.166f * scale,
                    0.027f * scale, 0.164f * scale,
                    0.015f * scale, 0.144f * scale
                }, 16, SwSawdust, glow: false, capTop: false);

                // Twisted rope tie cinched around sack neck + two hanging twine tails
                AddCylinder(baseCenter + new Vector3(0f, 0.132f * scale, 0f), 0.0245f * scale, 0.0245f * scale, 0.012f * scale, 12, SwDarkWalnut);
                AddCylinderOriented(baseCenter + new Vector3(-0.004f * scale, 0.136f * scale, -0.022f * scale),
                    baseCenter + new Vector3(-0.018f * scale, 0.106f * scale, -0.044f * scale), 0.004f * scale, 0.003f * scale, 6, SwDarkWalnut);
                AddCylinderOriented(baseCenter + new Vector3( 0.004f * scale, 0.136f * scale, -0.022f * scale),
                    baseCenter + new Vector3( 0.015f * scale, 0.110f * scale, -0.043f * scale), 0.004f * scale, 0.003f * scale, 6, SwDarkWalnut);

                // Cream parchment flour label patch + golden wheat emblem on front belly
                AddFullBeveledBox(baseCenter + new Vector3(0f, 0.064f * scale, -0.058f * scale),
                    new Vector3(0.050f * scale, 0.042f * scale, 0.007f * scale), Quaternion.identity, SwFlourCream, 0.002f * scale);
                AddBox(baseCenter + new Vector3(0f, 0.076f * scale, -0.0615f * scale),
                    new Vector3(0.038f * scale, 0.006f * scale, 0.002f * scale), Quaternion.identity, SwTerracotta);
                AddSphere(baseCenter + new Vector3(0f, 0.058f * scale, -0.061f * scale), 0.009f * scale, 8, 6, SwWheatGold, 1.1f);
            }

            public void AddFramePanel(Vector3 center, float width, float height, float depth, float frameW, Quaternion rot, int frameSwatch, int panelSwatch, bool panelGlow = false)
            {
                Vector3 P(float x, float y, float z) => center + rot * new Vector3(x, y, z);
                float fw = Mathf.Clamp(frameW, 0.02f, Mathf.Min(width, height) * 0.35f);
                float innerW = Mathf.Max(0.04f, width - fw * 2f);
                float innerH = Mathf.Max(0.04f, height - fw * 2f);

                AddFullBeveledBox(P(-width * 0.5f + fw * 0.5f, 0f, 0f), new Vector3(fw, height, depth), rot, frameSwatch, 0.008f);
                AddFullBeveledBox(P( width * 0.5f - fw * 0.5f, 0f, 0f), new Vector3(fw, height, depth), rot, frameSwatch, 0.008f);
                AddFullBeveledBox(P(0f,  height * 0.5f - fw * 0.5f, 0f), new Vector3(innerW, fw, depth), rot, frameSwatch, 0.008f);
                AddFullBeveledBox(P(0f, -height * 0.5f + fw * 0.5f, 0f), new Vector3(innerW, fw, depth), rot, frameSwatch, 0.008f);
                AddBox(center, new Vector3(innerW + 0.01f, innerH + 0.01f, Mathf.Max(0.018f, depth * 0.56f)), rot, panelSwatch, panelGlow);
            }

            public void AddFlamesCluster(Vector3 baseCenter, float scale)
            {
                // Glowing deep-red ember coal bed + charred ash chunks + sculpted curved multi-tone flame tongues
                AddSphere(baseCenter + new Vector3(0f, 0.014f * scale, 0f), 0.125f * scale, 12, 7, SwGlowCrimson, 0.26f, true);
                AddSphere(baseCenter + new Vector3(0f, 0.018f * scale, -0.010f * scale), 0.088f * scale, 10, 6, SwGlowEmber, 0.28f, true);
                // Varied deep-red ember coals & dark charred nuggets nestled in the bed
                AddSphere(baseCenter + new Vector3(-0.090f * scale, 0.020f * scale, -0.022f * scale), 0.038f * scale, 8, 5, SwGlowCrimson, 0.62f, true);
                AddSphere(baseCenter + new Vector3( 0.088f * scale, 0.022f * scale,  0.018f * scale), 0.036f * scale, 8, 5, SwGlowCrimson, 0.62f, true);
                AddSphere(baseCenter + new Vector3(-0.048f * scale, 0.024f * scale,  0.032f * scale), 0.034f * scale, 8, 5, SwGlowEmber, 0.58f, true);
                AddSphere(baseCenter + new Vector3( 0.052f * scale, 0.022f * scale, -0.030f * scale), 0.032f * scale, 8, 5, SwGlowEmber, 0.58f, true);
                AddSphere(baseCenter + new Vector3(-0.112f * scale, 0.016f * scale,  0.015f * scale), 0.030f * scale, 7, 5, SwCharcoalAsh, 0.55f, false);
                AddSphere(baseCenter + new Vector3( 0.110f * scale, 0.016f * scale, -0.014f * scale), 0.030f * scale, 7, 5, SwCharcoalAsh, 0.55f, false);
                // Glowing ember-cracked center char log
                AddCylinderOriented(baseCenter + new Vector3(-0.115f * scale, 0.024f * scale, -0.016f * scale),
                    baseCenter + new Vector3(0.115f * scale, 0.030f * scale, 0.020f * scale), 0.022f * scale, 0.019f * scale, 8, SwCharcoalAsh);

                void AddCurvedFlameTongue(float ox, float oy, float oz, float rad, float h, float leanX, float leanZ, int swatch)
                {
                    Vector3 origin = baseCenter + new Vector3(ox * scale, oy * scale, oz * scale);
                    float[] ringT = { 0f, 0.22f, 0.48f, 0.74f, 0.92f, 1.0f };
                    float[] ringR = { rad * 0.46f, rad * 1.00f, rad * 0.78f, rad * 0.42f, rad * 0.14f, rad * 0.03f };
                    int segs = 9;
                    Vector2 uv = SwatchUV(swatch);

                    for (int r = 0; r < ringT.Length - 1; r++)
                    {
                        float t0 = ringT[r];
                        float t1 = ringT[r + 1];
                        float r0 = ringR[r] * scale;
                        float r1 = ringR[r + 1] * scale;
                        Vector3 c0 = origin + new Vector3(leanX * t0 * t0 * scale, t0 * h * scale, leanZ * t0 * t0 * scale);
                        Vector3 c1 = origin + new Vector3(leanX * t1 * t1 * scale, t1 * h * scale, leanZ * t1 * t1 * scale);

                        for (int i = 0; i < segs; i++)
                        {
                            float a0 = i * Mathf.PI * 2f / segs;
                            float a1 = (i + 1) * Mathf.PI * 2f / segs;
                            Vector3 d0 = new Vector3(Mathf.Sin(a0), 0f, Mathf.Cos(a0));
                            Vector3 d1 = new Vector3(Mathf.Sin(a1), 0f, Mathf.Cos(a1));
                            AddQuad(c0 + d0 * r0, c0 + d1 * r0, c1 + d1 * r1, c1 + d0 * r1, uv, true);
                        }
                    }
                }

                // Layer 1: Deep crimson-orange inner/outer base tongues
                AddCurvedFlameTongue( 0.000f, 0.008f,  0.012f, 0.068f, 0.27f,  0.018f, -0.010f, SwGlowCrimson);
                AddCurvedFlameTongue(-0.072f, 0.010f,  0.008f, 0.050f, 0.20f, -0.026f, -0.008f, SwGlowCrimson);
                AddCurvedFlameTongue( 0.070f, 0.010f, -0.008f, 0.048f, 0.21f,  0.028f,  0.008f, SwGlowEmber);
                AddCurvedFlameTongue(-0.024f, 0.012f, -0.022f, 0.054f, 0.24f, -0.016f,  0.012f, SwGlowEmber);

                // Layer 2: Golden-amber dancing mid tongues
                AddCurvedFlameTongue( 0.018f, 0.016f, -0.016f, 0.046f, 0.25f,  0.022f, -0.014f, SwGlowAmber);
                AddCurvedFlameTongue(-0.052f, 0.016f, -0.014f, 0.036f, 0.18f, -0.022f, -0.006f, SwGlowAmber);
                AddCurvedFlameTongue( 0.052f, 0.016f,  0.014f, 0.035f, 0.19f,  0.020f,  0.010f, SwGlowAmber);

                // Layer 3: Bright yellow-white incandescent heart & crowning tips
                AddCurvedFlameTongue(-0.004f, 0.022f, -0.024f, 0.032f, 0.19f, -0.010f, -0.008f, SwGlowFireTip);
                AddCurvedFlameTongue( 0.026f, 0.024f, -0.012f, 0.024f, 0.15f,  0.014f, -0.006f, SwGlowFireTip);
                AddCurvedFlameTongue(-0.032f, 0.022f, -0.010f, 0.022f, 0.13f, -0.014f,  0.004f, SwGlowWarmLamp);
            }

            public void AddDetailedCashRegister(Vector3 counterTopPos, float yawDeg, float scale = 1f)
            {
                Quaternion rot = Quaternion.Euler(0f, yawDeg, 0f);
                Vector3 P(float x, float y, float z) => counterTopPos + rot * (new Vector3(x, y, z) * scale);
                Vector3 S(float x, float y, float z) => new Vector3(x, y, z) * scale;

                // Mahogany wooden cash drawer base + brass trim frame + recessed drawer panel + lathed brass pull knob
                AddFullBeveledBox(P(0f, 0.044f, 0f), S(0.36f, 0.088f, 0.30f), rot, SwDarkWalnut, 0.010f * scale);
                AddFullBeveledBox(P(0f, 0.044f, 0.147f), S(0.305f, 0.062f, 0.014f), rot, SwBrassGold, 0.004f * scale);
                AddFullBeveledBox(P(0f, 0.044f, 0.151f), S(0.286f, 0.048f, 0.012f), rot, SwChestnut, 0.004f * scale);
                AddCylinderOriented(P(0f, 0.044f, 0.153f), P(0f, 0.044f, 0.165f), 0.010f * scale, 0.008f * scale, 8, SwBrassGold);
                AddSphere(P(0f, 0.044f, 0.171f), 0.015f * scale, 10, 7, SwBrassGold);

                // Recessed rear brass mechanism body (z in [-0.14 .. +0.02]) so all 3 key rows sit completely clear in front!
                AddFullBeveledBox(P(0f, 0.145f, -0.06f), S(0.31f, 0.12f, 0.16f), rot, SwBrassGold, 0.012f * scale);
                // Angled copper/wood keyboard deck projecting out in front (thickness=0.038 -> top surface at local +0.019)
                Quaternion keyTilt = rot * Quaternion.Euler(26f, 0f, 0f);
                AddFullBeveledBox(P(0f, 0.112f, 0.082f), S(0.29f, 0.038f, 0.155f), keyTilt, SwCopper, 0.006f * scale);

                // ALL 3 rows x 5 keys = 15 keys: every stem starts at +0.017 (5mm lower than old +0.022 -> penetrates 2mm into deck, zero gap!)
                // plus brass key-hole guide collars & plunger base rings
                for (int row = 0; row < 3; row++)
                {
                    float u = (row - 1f) * -0.040f;
                    for (int col = -2; col <= 2; col++)
                    {
                        float kx = col * 0.048f;
                        Vector3 deckOrigin = P(kx, 0.112f, 0.082f);
                        Vector3 keyBase = deckOrigin + (keyTilt * new Vector3(0f, 0.017f * scale, u * scale));
                        Vector3 collarTop = deckOrigin + (keyTilt * new Vector3(0f, 0.0215f * scale, u * scale));
                        Vector3 keyCap = deckOrigin + (keyTilt * new Vector3(0f, 0.035f * scale, u * scale));
                        // Brass key-hole collar seated flush into keyboard deck
                        AddCylinderOriented(keyBase, collarTop, 0.0115f * scale, 0.0105f * scale, 8, SwBrassGold);
                        // Steel plunger stem penetrating 2mm into deck up into keycap
                        AddCylinderOriented(keyBase, keyCap, 0.0068f * scale, 0.0068f * scale, 6, SwSteel);
                        int keySw = (col == 2) ? SwTerracotta : (row == 2 ? SwButterYellow : SwFlourCream);
                        AddFullBeveledBox(keyCap, S(0.028f, 0.014f, 0.026f), keyTilt, keySw, 0.003f * scale);
                    }
                }

                // Side mechanical brass crank arm with stepped mounting boss, bearing collar, knuckle & turned walnut handle
                AddCylinderOriented(P(0.151f, 0.145f, -0.05f), P(0.163f, 0.145f, -0.05f), 0.032f * scale, 0.028f * scale, 12, SwCopper);
                AddCylinderOriented(P(0.161f, 0.145f, -0.05f), P(0.175f, 0.145f, -0.05f), 0.020f * scale, 0.018f * scale, 10, SwBrassGold);
                AddCylinderOriented(P(0.168f, 0.145f, -0.05f), P(0.198f, 0.145f, -0.05f), 0.012f * scale, 0.012f * scale, 8, SwSteel);
                AddSphere(P(0.198f, 0.145f, -0.05f), 0.015f * scale, 8, 6, SwBrassGold);
                AddCylinderOriented(P(0.198f, 0.145f, -0.05f), P(0.198f, 0.218f, -0.08f), 0.011f * scale, 0.009f * scale, 8, SwBrassGold);
                AddCylinderOriented(P(0.194f, 0.218f, -0.08f), P(0.206f, 0.218f, -0.08f), 0.011f * scale, 0.011f * scale, 8, SwBrassGold);
                AddCylinderOriented(P(0.204f, 0.218f, -0.08f), P(0.240f, 0.218f, -0.08f), 0.012f * scale, 0.014f * scale, 10, SwDarkWalnut);
                AddSphere(P(0.240f, 0.218f, -0.08f), 0.012f * scale, 8, 6, SwBrassGold);

                // Raised backlit price-flag marquee box (shifted slightly +X to stay cleanly clear of receipt roll!) + ornate finial + crisp 7-segment "12.5" readout
                AddFullBeveledBox(P(0.015f, 0.246f, -0.07f), S(0.200f, 0.096f, 0.064f), rot, SwBrassGold, 0.008f * scale);
                AddBox(P(0.015f, 0.246f, -0.066f), S(0.162f, 0.058f, 0.070f), rot, SwGlowClock, glow: true);
                AddSphere(P(0.015f, 0.306f, -0.07f), 0.022f * scale, 8, 6, SwBrassGold, 0.65f);

                // Multi-segment 7-seg price digits ("12.5" reading left-to-right when viewed from +Z front)
                void AddDigitSeg(float cx, float cy, float w, float h)
                {
                    AddBox(P(cx, cy, -0.0292f), S(w, h, 0.0042f), rot, SwDarkWalnut);
                }
                void AddSevenSeg(float cx, float cy, int dVal)
                {
                    const float hw = 0.0105f;
                    const float hh = 0.0165f;
                    const float st = 0.0046f;
                    // Viewed from +Z looking toward -Z: local +X is viewer-LEFT, local -X is viewer-RIGHT
                    bool top = dVal == 2 || dVal == 5;
                    bool mid = dVal == 2 || dVal == 5;
                    bool bot = dVal == 2 || dVal == 5;
                    bool upL = dVal == 5;
                    bool upR = dVal == 2 || dVal == 1;
                    bool loL = dVal == 2;
                    bool loR = dVal == 5 || dVal == 1;
                    if (top) AddDigitSeg(cx, cy + hh, hw * 2f + st, st);
                    if (mid) AddDigitSeg(cx, cy,      hw * 2f + st, st);
                    if (bot) AddDigitSeg(cx, cy - hh, hw * 2f + st, st);
                    if (upL) AddDigitSeg(cx + hw, cy + hh * 0.5f, st, hh + st * 0.6f);
                    if (upR) AddDigitSeg(cx - hw, cy + hh * 0.5f, st, hh + st * 0.6f);
                    if (loL) AddDigitSeg(cx + hw, cy - hh * 0.5f, st, hh + st * 0.6f);
                    if (loR) AddDigitSeg(cx - hw, cy - hh * 0.5f, st, hh + st * 0.6f);
                    if (dVal == 1)
                    {
                        AddDigitSeg(cx - hw + 0.005f, cy + hh - 0.002f, 0.009f, st);
                        AddDigitSeg(cx - hw, cy - hh, 0.015f, st);
                    }
                }
                AddSevenSeg( 0.068f, 0.246f, 1);
                AddSevenSeg( 0.028f, 0.246f, 2);
                AddDigitSeg(-0.002f, 0.231f, 0.006f, 0.006f); // decimal point
                AddSevenSeg(-0.032f, 0.246f, 5);

                // Detailed paper receipt roll with spindle brackets, hollow cardboard core, exit slot & curved emerging paper strip
                AddFullBeveledBox(P(-0.118f, 0.210f, -0.015f), S(0.064f, 0.014f, 0.056f), rot, SwBrassGold, 0.003f * scale);
                AddBox(P(-0.118f, 0.217f, 0.005f), S(0.048f, 0.004f, 0.010f), rot, SwCharcoalAsh);
                AddFullBeveledBox(P(-0.144f, 0.232f, -0.018f), S(0.007f, 0.036f, 0.016f), rot, SwBrassGold, 0.002f * scale);
                AddFullBeveledBox(P(-0.092f, 0.232f, -0.018f), S(0.007f, 0.036f, 0.016f), rot, SwBrassGold, 0.002f * scale);
                // Paper roll + visible hollow cardboard core & recessed bore
                AddCylinderOriented(P(-0.139f, 0.238f, -0.018f), P(-0.097f, 0.238f, -0.018f), 0.024f * scale, 0.024f * scale, 14, SwFlourCream);
                AddCylinderOriented(P(-0.1405f, 0.238f, -0.018f), P(-0.0955f, 0.238f, -0.018f), 0.0105f * scale, 0.0105f * scale, 10, SwChestnut);
                AddCylinderOriented(P(-0.1418f, 0.238f, -0.018f), P(-0.0942f, 0.238f, -0.018f), 0.0062f * scale, 0.0062f * scale, 8, SwCharcoalAsh);
                // Curved emerging paper receipt strip with micro printed lines
                Quaternion pRot1 = rot * Quaternion.Euler(50f, 0f, 0f);
                Quaternion pRot2 = rot * Quaternion.Euler(22f, 0f, 0f);
                Quaternion pRot3 = rot * Quaternion.Euler(4f, 0f, 0f);
                Quaternion pRot4 = rot * Quaternion.Euler(-16f, 0f, 0f);
                AddBox(P(-0.118f, 0.227f, 0.006f), S(0.040f, 0.003f, 0.020f), pRot1, SwLinenWhite);
                AddBox(P(-0.118f, 0.214f, 0.019f), S(0.040f, 0.003f, 0.020f), pRot2, SwLinenWhite);
                AddBox(P(-0.118f, 0.208f, 0.035f), S(0.040f, 0.003f, 0.018f), pRot3, SwLinenWhite);
                AddBox(P(-0.118f, 0.204f, 0.049f), S(0.040f, 0.003f, 0.014f), pRot4, SwLinenWhite);
                AddBox(P(-0.118f, 0.2155f, 0.020f), S(0.026f, 0.0012f, 0.003f), pRot2, SwDarkWalnut);
                AddBox(P(-0.118f, 0.2096f, 0.035f), S(0.022f, 0.0012f, 0.003f), pRot3, SwDarkWalnut);
            }

            public void AddCozyFireplace(Vector3 hearthFloorCenter, float width, float height, float depth, float yawDeg)
            {
                Quaternion rot = Quaternion.Euler(0f, yawDeg, 0f);
                Vector3 P(float x, float y, float z) => hearthFloorCenter + rot * new Vector3(x, y, z);

                float hw = width * 0.5f;
                float hd = depth * 0.5f;
                // Flagstone hearth apron slightly in front
                AddFullBeveledBox(P(0f, 0.025f, -hd * 0.14f), new Vector3(width + 0.12f, 0.05f, depth + 0.14f), rot, SwWarmStone, 0.012f);
                // Side coursed-brick masonry piers (staggered courses) + recessed dark soot firebox + arched brick vault!
                float pierW = Mathf.Clamp(width * 0.22f, 0.12f, 0.22f);
                float bodyH = height * 0.64f;
                float legH = bodyH * 0.68f;
                int courses = 4;
                float courseH = legH / courses;
                for (int side = -1; side <= 1; side += 2)
                {
                    float px = side * (hw - pierW * 0.5f);
                    for (int c = 0; c < courses; c++)
                    {
                        float by = 0.05f + (c + 0.5f) * courseH;
                        float inset = (c % 2 == 0) ? 0.005f : -0.005f;
                        int sw = ((c + (side > 0 ? 1 : 0)) % 2 == 0) ? SwTerracotta : SwBrickDark;
                        AddFullBeveledBox(P(px + inset, by, 0f), new Vector3(pierW, courseH * 0.96f, depth * 0.90f), rot, sw, 0.010f);
                    }
                }
                // Dark soot firebox rear recess + visible warm firelit hearth cheeks & glowing lower firebrick reflections (P2-02)
                AddFullBeveledBox(P(0f, 0.05f + bodyH * 0.5f, hd * 0.56f), new Vector3(width - pierW * 1.4f, bodyH, depth * 0.40f), rot, SwBrickDark, 0.012f);
                float sootFrontZ = hd * 0.26f - 0.025f;
                AddBox(P(0f, 0.05f + bodyH * 0.42f, hd * 0.26f), new Vector3(width - pierW * 1.9f, bodyH * 0.72f, 0.05f), rot, SwCharcoalAsh);
                float innerHalfW = Mathf.Max(0.10f, hw - pierW - 0.006f);
                float cheekCenterZ = (sootFrontZ - hd * 0.34f) * 0.5f;
                float cheekDepth = Mathf.Max(0.08f, sootFrontZ + hd * 0.34f);
                for (int side = -1; side <= 1; side += 2)
                {
                    // Warm emissive firelit inner hearth cheek brick strips strictly inside the visible opening (|x| < innerHalfW)
                    AddBox(P(side * (innerHalfW - 0.008f), 0.05f + bodyH * 0.23f, cheekCenterZ), new Vector3(0.015f, bodyH * 0.34f, cheekDepth), rot, SwGlowEmber, glow: true);
                    AddBox(P(side * (innerHalfW - 0.006f), 0.05f + bodyH * 0.48f, cheekCenterZ), new Vector3(0.012f, bodyH * 0.18f, cheekDepth * 0.85f), rot, SwTerracotta);
                    // Crisp firelit brick rim highlight along the inner front corner of each pier
                    AddBox(P(side * (innerHalfW - 0.004f), 0.05f + bodyH * 0.28f, -hd * 0.34f), new Vector3(0.012f, bodyH * 0.40f, 0.014f), rot, SwGlowAmber, glow: true);
                }
                // Warm firelit rear firebrick bounce glow strictly IN FRONT of the dark soot backplate (z = sootFrontZ - 0.007f)
                AddBox(P(0f, 0.05f + bodyH * 0.18f, sootFrontZ - 0.007f), new Vector3(innerHalfW * 1.88f, bodyH * 0.26f, 0.012f), rot, SwGlowCrimson, glow: true);
                AddBox(P(0f, 0.05f + bodyH * 0.35f, sootFrontZ - 0.006f), new Vector3(innerHalfW * 1.66f, bodyH * 0.11f, 0.010f), rot, SwGlowEmber, glow: true);
                AddBox(P(0f, 0.05f + bodyH * 0.46f, sootFrontZ - 0.005f), new Vector3(innerHalfW * 1.44f, bodyH * 0.08f, 0.008f), rot, SwTerracotta);
                // Warm firelight bounce strip under the brick arch crown
                AddBox(P(0f, 0.05f + legH * 0.94f, -hd * 0.18f), new Vector3(innerHalfW * 1.50f, 0.014f, depth * 0.26f), rot, SwGlowEmber, glow: true);
                // True arched brick masonry vault framing the upper firebox + keystone
                float archSpan = width - pierW * 1.6f;
                float archBaseY = 0.05f + legH * 0.92f;
                AddFullBeveledBox(P(0f, 0.05f + bodyH * 0.88f, -hd * 0.06f), new Vector3(archSpan, bodyH * 0.22f, depth * 0.64f), rot, SwTerracotta, 0.012f);
                int archSegs = 7;
                float archR = archSpan * 0.42f;
                for (int s = 0; s < archSegs; s++)
                {
                    float a = Mathf.Lerp(Mathf.PI * 0.14f, Mathf.PI * 0.86f, (s + 0.5f) / archSegs);
                    Vector3 bp = P(Mathf.Cos(a) * archR, archBaseY + Mathf.Sin(a) * (bodyH * 0.28f), -hd * 0.36f);
                    Quaternion br = rot * Quaternion.Euler(0f, 0f, (a - Mathf.PI * 0.5f) * Mathf.Rad2Deg);
                    int bSw = (s == archSegs / 2) ? SwWarmStone : (s % 2 == 0 ? SwTerracotta : SwBrickDark);
                    AddFullBeveledBox(bp, new Vector3(archSpan / archSegs * 0.96f, 0.095f, 0.11f), br, bSw, 0.008f);
                }

                // Tapered stone chimney breast above mantelpiece + colorful framed landscape painting
                float hoodBaseY = 0.05f + bodyH + 0.07f;
                float hoodH = Mathf.Max(0.26f, height - hoodBaseY);
                float hoodFrontZ = hd * 0.22f - (depth * 0.56f) * 0.5f;
                AddFullBeveledBox(P(0f, hoodBaseY + hoodH * 0.28f, hd * 0.22f), new Vector3(width * 0.62f, hoodH * 0.56f, depth * 0.56f), rot, SwWarmStone, 0.02f);
                AddFullBeveledBox(P(0f, hoodBaseY + hoodH * 0.78f, hd * 0.26f), new Vector3(width * 0.42f, hoodH * 0.44f, depth * 0.48f), rot, SwSlateGray, 0.02f);
                AddFramePanel(P(0f, hoodBaseY + 0.22f, hoodFrontZ - 0.015f), width * 0.38f, 0.22f, 0.028f, 0.030f, rot, SwDarkWalnut, SwQuiltSky);
                AddBox(P(0f, hoodBaseY + 0.18f, hoodFrontZ - 0.026f), new Vector3(width * 0.28f, 0.06f, 0.012f), rot, SwLeafFresh);
                AddBox(P(0.04f, hoodBaseY + 0.25f, hoodFrontZ - 0.026f), new Vector3(0.055f, 0.055f, 0.012f), rot, SwButterYellow);

                // Carved dark walnut mantelpiece shelf projecting forward
                float mantelY = 0.05f + bodyH + 0.035f;
                float mantelDepth = depth + 0.14f;
                float mantelCenterZ = -hd * 0.14f;
                float mantelFrontZ = mantelCenterZ - mantelDepth * 0.5f;
                AddFullBeveledBox(P(0f, mantelY, mantelCenterZ), new Vector3(width + 0.14f, 0.07f, mantelDepth), rot, SwDarkWalnut, 0.015f);

                // Dark iron grate + glowing ember bed + split charred logs + rich multi-layered flames
                float fireY = 0.06f;
                Vector3 firePos = P(0f, fireY, -0.02f);
                AddBox(firePos, new Vector3(archSpan * 0.72f, 0.028f, depth * 0.42f), rot, SwIron);
                AddSphere(P(0f, fireY + 0.020f, -0.01f), archSpan * 0.24f, 10, 6, SwGlowCrimson, 0.22f, true);
                AddCylinderOriented(P(-archSpan * 0.28f, fireY + 0.048f, 0.025f), P(archSpan * 0.28f, fireY + 0.052f, 0.020f), 0.034f, 0.032f, 8, SwCharcoalAsh);
                AddCylinderOriented(P(-archSpan * 0.25f, fireY + 0.046f, -0.048f), P(archSpan * 0.16f, fireY + 0.078f, 0.012f), 0.030f, 0.028f, 8, SwBarkBrown);
                AddCylinderOriented(P( archSpan * 0.24f, fireY + 0.046f, -0.040f), P(-archSpan * 0.14f, fireY + 0.075f, 0.010f), 0.028f, 0.026f, 8, SwDarkWalnut);
                AddFlamesCluster(firePos + new Vector3(0f, 0.036f, 0f), Mathf.Clamp(width * 1.42f, 0.88f, 1.25f));

                // Mantel decor cleanly seated on FRONT half of shelf (well in front of chimney hood & unoccluded!):
                float decoY = mantelY + 0.035f;
                float shelfFrontDecorZ = mantelFrontZ + 0.055f;
                AddFullBeveledBox(P(-width * 0.34f, decoY + 0.062f, shelfFrontDecorZ), new Vector3(0.125f, 0.125f, 0.060f), rot, SwChestnut, 0.010f);
                float dialZ = shelfFrontDecorZ - 0.034f;
                AddCylinderOriented(P(-width * 0.34f, decoY + 0.064f, dialZ), P(-width * 0.34f, decoY + 0.064f, dialZ - 0.008f), 0.040f, 0.040f, 14, SwGlowClock, glow: true);
                AddBox(P(-width * 0.34f, decoY + 0.075f, dialZ - 0.011f), new Vector3(0.008f, 0.024f, 0.005f), rot, SwDarkWalnut);
                AddBox(P(-width * 0.34f + 0.011f, decoY + 0.064f, dialZ - 0.011f), new Vector3(0.020f, 0.007f, 0.005f), rot, SwDarkWalnut);

                for (int s = -1; s <= 1; s += 2)
                {
                    float cx = s > 0 ? width * 0.34f : width * 0.19f;
                    Vector3 cBase = P(cx, decoY, shelfFrontDecorZ);
                    AddLathed(cBase, new[] { 0.030f, 0f, 0.011f, 0.02f, 0.011f, 0.06f, 0.024f, 0.075f, 0.015f, 0.085f }, 10, SwBrassGold);
                    AddCylinder(cBase + new Vector3(0f, 0.085f, 0f), 0.010f, 0.010f, 0.055f, 8, SwFlourCream);
                    AddSphere(cBase + new Vector3(0f, 0.15f, 0f), 0.016f, 7, 5, SwGlowWarmLamp, 1.4f, true);
                }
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

            public void AddFloorPlanks(float width, float depth, float zCenter, float yTop, int plankCount, int swatchA, int swatchB, int trimSwatch, float xCenter = 0f)
            {
                float h = 0.07f;
                float yc = yTop - h * 0.5f;
                // Outer trim frame strictly inside the building room
                AddBox(new Vector3(xCenter, yc - 0.01f, zCenter), new Vector3(width + 0.10f, h, depth + 0.10f), Quaternion.identity, trimSwatch);
                int n = Mathf.Max(4, plankCount);
                float pw = width / n;
                for (int i = 0; i < n; i++)
                {
                    float px = xCenter - width * 0.5f + (i + 0.5f) * pw;
                    AddBox(new Vector3(px, yc, zCenter), new Vector3(pw - 0.022f, h, depth - 0.04f), Quaternion.identity, (i & 1) == 0 ? swatchA : swatchB);
                }
            }

            public void AddRoundFloor(Vector3 centerXZ, float radius, float yTop, int floorSwatch, int trimSwatch)
            {
                float h = 0.07f;
                AddCylinder(new Vector3(centerXZ.x, yTop - h - 0.005f, centerXZ.z), radius + 0.06f, radius + 0.06f, h, 24, trimSwatch);
                AddCylinder(new Vector3(centerXZ.x, yTop - h, centerXZ.z), radius, radius, h, 24, floorSwatch);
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

            public void AddCozyBed(Vector3 baseCenter, float rotY, int quiltSwatch, float nightstandOffsetX = 0.56f, float nightstandOffsetZ = 0.42f, bool includeNightstand = true, float widthScale = 1f)
            {
                Quaternion rot = Quaternion.Euler(0f, rotY, 0f);
                Vector3 P(float x, float y, float z) => baseCenter + rot * new Vector3(x, y, z);
                float ws = Mathf.Clamp(widthScale, 0.75f, 1.15f);

                // Cozy low-profile oak platform + soft quilted futon (quilt top = baseCenter.y + 0.095m -> zero walk-path frame clip!)
                AddFullBeveledBox(P(0f, 0.024f, 0f), new Vector3(0.86f * ws, 0.048f, 1.04f), rot, SwChestnut, 0.014f);
                AddFullBeveledBox(P(0f, 0.064f, 0f), new Vector3(0.78f * ws, 0.044f, 0.94f), rot, SwLinenWhite, 0.014f);
                AddFullBeveledBox(P(0f, 0.074f, -0.10f), new Vector3(0.80f * ws, 0.044f, 0.68f), rot, quiltSwatch, 0.016f);
                // Quilted fold trim
                AddFullBeveledBox(P(0f, 0.082f, 0.19f), new Vector3(0.81f * ws, 0.036f, 0.12f), rot, SwLinenWhite, 0.012f);
                // Cozy paneled headboard & low plump pillow strictly at the BACK (+Z) end of the bed (pillow top < fy + 0.155m)
                const float headboardZ = 0.50f;
                const float headboardDepth = 0.08f;
                AddFramePanel(P(0f, 0.28f, headboardZ), 0.88f * ws, 0.52f, headboardDepth, 0.08f, rot, SwDarkWalnut, SwChestnut);
                AddSphere(P(0f, 0.105f, 0.34f), 0.14f, 10, 7, SwLinenWhite, 0.35f);

                if (includeNightstand)
                {
                    // Compact bedside nightstand & glowing warm bedside lamp tucked neatly at back corner
                    Vector3 ns = P(nightstandOffsetX, 0f, nightstandOffsetZ);
                    AddFullBeveledBox(ns + new Vector3(0f, 0.20f, 0f), new Vector3(0.28f, 0.40f, 0.28f), rot, SwHoneyOak, 0.02f);
                    AddLathed(ns + new Vector3(0f, 0.40f, 0f), new[] { 0.062f, 0f, 0.025f, 0.04f, 0.042f, 0.09f, 0.022f, 0.12f }, 10, SwBrassGold);
                    AddCylinder(ns + new Vector3(0f, 0.51f, 0f), 0.11f, 0.075f, 0.16f, 10, SwGlowWarmLamp, true);
                }
                else
                {
                    // Brass wall-sconce reading lamp computed directly from recessed inner headboard panel surface (0.50 - 0.08*0.56*0.5 = 0.4776f)
                    // with 2.4mm embedded overlap (plate back at 0.480f -> ZERO air gap!)
                    float innerPanelFrontZ = headboardZ - Mathf.Max(0.018f, headboardDepth * 0.56f) * 0.5f; // 0.4776f
                    const float plateDepth = 0.022f;
                    float plateBackZ = innerPanelFrontZ + 0.0024f; // 0.4800f (2.4mm solid embed into inner panel)
                    float plateCenterZ = plateBackZ - plateDepth * 0.5f; // 0.4690f
                    float armEndZ = 0.376f; // shade back = 0.376 + 0.082 = 0.458f < 0.4776f (clean clearance!)
                    AddFullBeveledBox(P(0f, 0.34f, plateCenterZ), new Vector3(0.085f, 0.10f, plateDepth), rot, SwBrassGold, 0.004f);
                    AddCylinderOriented(P(0f, 0.34f, plateCenterZ), P(0f, 0.34f, armEndZ), 0.012f, 0.010f, 8, SwBrassGold);
                    AddCylinder(P(0f, 0.335f, armEndZ), 0.012f, 0.010f, 0.07f, 8, SwBrassGold);
                    AddCylinder(P(0f, 0.395f, armEndZ), 0.082f, 0.054f, 0.105f, 12, SwGlowWarmLamp, true);
                }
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
