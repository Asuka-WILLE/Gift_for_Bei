using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.TuanziAI;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static TuanTuanTown.Editor.S4AssetImporter;

namespace TuanTuanTown.Editor
{
    public static class S7AssetImporter
    {
        private const string Pack2ArtRoot = ArtRoot + "/Pack2";
        private const string Pack2PrefabRoot = PrefabRoot + "/Pack2";
        private const string Pack2SoRoot = "Assets/_Project/ScriptableObjects/Pack2";
        private const string Pack2CatalogPath = Pack2SoRoot + "/GridBuildingCatalog_Pack2.asset";
        private const string S7GridCatalogPath = Pack2SoRoot + "/GridBuildingCatalog_S7.asset";
        private const string S7ProfessionCatalogPath = "Assets/_Project/ScriptableObjects/TuanziProfessionCatalog_S7.asset";

        // Footprints and height estimates come from ArtSource/Pack2/Pack2_Audit_Report.json.
        private static readonly (string id, string displayName, BuildingCategory category, int width, int depth,
            int stars, float height, string[] variantNames)[] BuildingSpecs =
        {
            ("B_TuanziWarehouse", "团子仓库", BuildingCategory.CoreManagement, 3, 3, 2, 5.66f,
                new[] { "橡木拱顶货仓", "红砖转运站", "蓝灰板岩仓", "杉木货运棚" }),
            ("B_ResearchInstitute", "团子研究院", BuildingCategory.CoreManagement, 4, 3, 2, 8.47f,
                new[] { "蓝瓦象牙塔", "薄荷玻璃实验室", "梦幻紫星穹", "红铜蒸汽观测站" }),
            ("B_StoneQuarry", "采石小站", BuildingCategory.Gathering, 3, 3, 1, 6.14f,
                new[] { "青晶花岗岩矿", "玫瑰砂岩矿", "金晶铁矿", "苔山翡翠矿" }),
            ("B_StrawberryOrchard", "草莓果园", BuildingCategory.Gathering, 4, 4, 2, 3.34f,
                new[] { "红莓白拱温室", "樱粉莓果棚", "薄荷玻璃果园", "晴空日光温室" }),
            ("B_DairyRanch", "软萌奶牛牧场", BuildingCategory.Gathering, 4, 4, 3, 6.80f,
                new[] { "经典红谷仓", "焦糖蜜木牧场", "薄荷山麓牧场", "奶油北欧谷仓" }),
            ("B_MaterialWorkshop", "建材加工坊", BuildingCategory.Workshop, 4, 3, 2, 6.95f,
                new[] { "红砖铁顶窑", "砂岩铜顶坊", "蓝钢石砖厂", "苔绿木材坊" }),
            ("B_MilkTeaShop", "甜点奶茶店", BuildingCategory.Workshop, 4, 3, 3, 6.19f,
                new[] { "焦糖布丁", "草莓樱花马卡龙", "抹茶薄荷奶油", "香芋薰衣草" }),
            ("B_CraftWorkshop", "手作杂货坊", BuildingCategory.Workshop, 4, 3, 2, 6.53f,
                new[] { "薰衣草艺廊", "樱粉陶艺织坊", "薄荷木雕染坊", "晴空玻璃工坊" }),
            ("B_ConvenienceStore", "团子小卖部", BuildingCategory.Commerce, 3, 3, 2, 4.95f,
                new[] { "红白杂货铺", "暖橙丰收摊", "海蓝街角铺", "薄荷文具零食店" }),
            ("B_CornerCafe", "街角咖啡馆", BuildingCategory.Entertainment, 3, 3, 2, 6.76f,
                new[] { "胡桃暖砖咖啡馆", "巴黎海盐咖啡馆", "维也纳焦糖咖啡馆", "晨间薄荷咖啡馆" }),
            ("B_CreamApartment", "奶油公寓", BuildingCategory.Residence, 4, 3, 3, 7.72f,
                new[] { "香草蜜桃公寓", "草莓马卡龙公寓", "薄荷海盐公寓", "奶油薰衣草公寓" }),
            ("B_WarmCanteen", "暖心大食堂", BuildingCategory.Commerce, 4, 4, 3, 6.88f,
                new[] { "红瓦暖帘食堂", "焦糖秋橙食堂", "深松青竹食堂", "樱粉灯笼茶屋" }),
        };

        // Audit dimensions use Blender X/Y/Z. NavMesh obstacles use engine X/Y/Z.
        private static readonly (string id, string displayName, DecorCategory category, int width, int depth,
            Vector3 navSize, bool allowOverRoad)[] DecorSpecs =
        {
            ("E_Lamp_BoutiquePost", "精品街路灯", DecorCategory.Lamps, 1, 1, new Vector3(0.62f, 3.36f, 0.62f), false),
            ("E_Lamp_CanteenLanternPost", "食堂灯笼柱", DecorCategory.Lamps, 1, 1, new Vector3(0.62f, 3.11f, 0.62f), false),
            ("E_Lamp_CommercialString", "商业街跨路灯串", DecorCategory.Lamps, 3, 1, Vector3.zero, true),
            ("E_Prop_ApartmentBoard", "公寓公告牌", DecorCategory.StreetProps, 1, 1, new Vector3(0.88f, 2.06f, 0.63f), false),
            ("E_Prop_DessertSignboard", "甜点招牌", DecorCategory.StreetProps, 1, 1, new Vector3(0.88f, 1.74f, 0.56f), false),
            ("E_Prop_MilkTeaStandee", "奶茶立牌", DecorCategory.StreetProps, 1, 1, new Vector3(0.81f, 1.79f, 0.81f), false),
            ("E_Prop_OreCrateCart", "矿石箱推车", DecorCategory.StreetProps, 2, 1, new Vector3(1.59f, 1.26f, 0.84f), false),
            ("E_Prop_RanchFence", "牧场木栅栏", DecorCategory.StreetProps, 2, 1, new Vector3(1.96f, 0.99f, 0.51f), false),
            ("E_Prop_BazaarStall", "集市小摊", DecorCategory.StreetProps, 2, 2, new Vector3(1.89f, 2.41f, 1.51f), false),
            ("E_Prop_CafeUmbrellaSet", "咖啡馆遮阳伞座", DecorCategory.StreetProps, 2, 2, new Vector3(1.92f, 2.02f, 1.92f), false),
            ("E_Prop_CanteenPicnicTable", "食堂野餐桌", DecorCategory.StreetProps, 2, 2, new Vector3(1.58f, 2.01f, 1.64f), false),
            ("E_Prop_FarmWaterwheel", "农场水车", DecorCategory.StreetProps, 2, 2, new Vector3(1.23f, 1.97f, 1.82f), false),
            ("E_Prop_MineCartRail", "矿车短轨", DecorCategory.StreetProps, 2, 2, new Vector3(0.92f, 1.29f, 1.88f), false),
        };

        private static readonly (string id, string displayName, TuanziProfessionId profession, string socket)[] AccessorySpecs =
        {
            ("A_Hat_Scholar", "研究员博士帽", TuanziProfessionId.Scholar, "Head"),
            ("A_Prop_Scholar_Flask", "研究员烧瓶", TuanziProfessionId.Scholar, "Hand_R"),
            ("A_Prop_Scholar_Blueprint", "研究员图纸", TuanziProfessionId.Scholar, "Back"),
            ("A_Hat_Cowboy", "牧场牛仔帽", TuanziProfessionId.Cowboy, "Head"),
            ("A_Prop_Cowboy_MilkBucket", "牧场小奶桶", TuanziProfessionId.Cowboy, "Hand_R"),
            ("A_Hat_Artisan", "手作贝雷帽", TuanziProfessionId.Artisan, "Head"),
            ("A_Prop_Artisan_Palette", "手作调色盘", TuanziProfessionId.Artisan, "Hand_R"),
            ("A_Hat_Patissier", "甜点师帽", TuanziProfessionId.Patissier, "Head"),
            ("A_Prop_Patissier_MilkTea", "珍珠奶茶", TuanziProfessionId.Patissier, "Hand_R"),
            ("A_Hat_Clerk", "店员遮阳帽", TuanziProfessionId.Clerk, "Head"),
            ("A_Prop_Clerk_Tray", "咖啡托盘", TuanziProfessionId.Clerk, "Hand_R"),
            ("A_Prop_Clerk_Abacus", "小卖部算盘", TuanziProfessionId.Clerk, "Hand_R"),
        };

        [MenuItem("TuanTuanTown/S7/1. Import Pack2 Assets & Build Catalogs", false, 90)]
        public static void ImportPack2AndBuildCatalogs()
        {
            var pack1 = RequireAsset<GridBuildingCatalogSO>(MasterCatalogPath);
            var pack1Professions = RequireAsset<TuanziProfessionCatalogSO>(S5SandboxSetup.ProfessionCatalogPath);
            var sharedMaterials = new HashSet<Material>
            {
                RequireAsset<Material>(PaletteMatPath),
                RequireAsset<Material>(WindowGlowMatPath),
                RequireAsset<Material>(FairyGlowMatPath)
            };
            var pack1Counts = ValidateGridCatalog(pack1, sharedMaterials, 5, 80, 10, 51, 54, 20, 23, 12);
            if (RequireAsset<GridBuildingConfigSO>(ConfigAssetPath) != pack1.config)
                throw new InvalidOperationException("Pack1 catalog is missing its grid configuration.");

            // Both packs use Blender front -Y and export with axis_forward='-Z', axis_up='Y'.
            float yaw = DetectBuildingFrontYawOffset();
            if (!Mathf.Approximately(yaw, pack1.FindBuilding("B_TownPlaza").meshYawOffset))
                throw new InvalidOperationException("The measured Pack1 front yaw differs from BuildingDef_B_TownPlaza.");
            Debug.Log($"[S7AssetImporter] Shared building front calibration: meshYawOffset={yaw:F0}°, entrances face -Z at placement rotation 0.");

            string[] modelPaths = SyncModels();
            ConfigureModelImporters(modelPaths, sharedMaterials);
            foreach (string path in modelPaths)
                ValidateSharedMaterials(RequireAsset<GameObject>(path), sharedMaterials);

            var pack2 = LoadOrCreate<GridBuildingCatalogSO>(Pack2CatalogPath);
            pack2.config = pack1.config;
            pack2.grassTile2mPrefab = null;
            pack2.buildings = BuildDefinitions(yaw, sharedMaterials);
            pack2.roadStyles.Clear();
            pack2.decorations = BuildDecorations(yaw, sharedMaterials);
            pack2.accessories = BuildAccessories(sharedMaterials);
            pack2.groundMaterials.Clear();
            EditorUtility.SetDirty(pack2);

            var s7 = LoadOrCreate<GridBuildingCatalogSO>(S7GridCatalogPath);
            s7.config = RequireAsset<GridBuildingConfigSO>("Assets/_Project/ScriptableObjects/GridBuildingConfig_S7.asset");
            s7.grassTile2mPrefab = pack1.grassTile2mPrefab;
            s7.buildings = pack1.buildings.Concat(pack2.buildings).ToList();
            s7.roadStyles = new List<RoadStyleDefinitionSO>(pack1.roadStyles);
            s7.decorations = pack1.decorations.Concat(pack2.decorations).ToList();
            s7.accessories = pack1.accessories.Concat(pack2.accessories).ToList();
            s7.groundMaterials = new List<GroundMaterialEntry>(pack1.groundMaterials);
            EditorUtility.SetDirty(s7);

            var pack2Counts = ValidateGridCatalog(pack2, sharedMaterials, 12, 192, 0, 0, 13, 0, 12, 0);
            var s7Counts = ValidateGridCatalog(s7, sharedMaterials, 17, 272, 10, 51, 67, 20, 35, 12);
            BuildProfessionCatalog(pack1Professions, s7.accessories);
            AssetDatabase.SaveAssets();

            Debug.Log($"[S7AssetImporter] Pack1 verified: {pack1Counts}");
            Debug.Log($"[S7AssetImporter] Pack2 imported: FBXs={modelPaths.Length}, {pack2Counts}");
            Debug.Log($"[S7AssetImporter] S7 merged: {s7Counts}");
            Debug.Log("[S7AssetImporter] S7 profession catalog: Professions=15, Plants=3, Accessories=35.");
        }

        public static void ImportPack2FromBatchMode()
        {
            ImportPack2AndBuildCatalogs();
        }

        private static string BuildingStem(string id, int level, int variant)
        {
            return $"{id}_Lv{level}_{(BuildingVariant)variant}";
        }

        private static string[] SyncModels()
        {
            string exportRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "UnityExport", "Pack2"));
            var expected = new Dictionary<string, IEnumerable<string>>
            {
                ["Buildings"] = BuildingSpecs.SelectMany(spec => Enumerable.Range(1, 4)
                    .SelectMany(level => Enumerable.Range(0, 4).Select(variant => BuildingStem(spec.id, level, variant)))),
                ["Environment/Lamps"] = DecorSpecs.Where(spec => spec.category == DecorCategory.Lamps).Select(spec => spec.id),
                ["Environment/StreetProps"] = DecorSpecs.Where(spec => spec.category == DecorCategory.StreetProps).Select(spec => spec.id),
                ["Accessories"] = AccessorySpecs.Select(spec => spec.id)
            };

            var models = new List<(string source, string assetPath)>();
            foreach (var folder in expected)
            {
                string sourceDir = Path.Combine(exportRoot, folder.Key);
                var found = Directory.GetFiles(sourceDir, "*.fbx").Select(Path.GetFileNameWithoutExtension).ToArray();
                if (!new HashSet<string>(folder.Value, StringComparer.Ordinal).SetEquals(found))
                    throw new InvalidOperationException($"Unexpected FBX inventory in {sourceDir}.");

                foreach (string stem in folder.Value)
                {
                    string file = stem + ".fbx";
                    models.Add((Path.Combine(sourceDir, file), $"{Pack2ArtRoot}/{folder.Key}/{file}"));
                }
            }

            foreach (var model in models)
            {
                string destination = ToFullAssetPath(model.assetPath);
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                byte[] sourceBytes = File.ReadAllBytes(model.source);
                if (!File.Exists(destination) || !File.ReadAllBytes(destination).AsSpan().SequenceEqual(sourceBytes))
                    File.WriteAllBytes(destination, sourceBytes);
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            return models.Select(model => model.assetPath).ToArray();
        }

        private static void ConfigureModelImporters(IEnumerable<string> modelPaths, HashSet<Material> sharedMaterials)
        {
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string path in modelPaths)
                {
                    if (!(AssetImporter.GetAtPath(path) is ModelImporter importer))
                        throw new InvalidOperationException($"ModelImporter missing at {path}.");

                    importer.globalScale = 1f;
                    importer.useFileScale = true;
                    importer.importAnimation = false;
                    importer.animationType = ModelImporterAnimationType.None;
                    importer.importBlendShapes = false;
                    importer.importCameras = false;
                    importer.importLights = false;
                    importer.addCollider = false;
                    importer.importNormals = ModelImporterNormals.Import;
                    importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                    foreach (Material material in sharedMaterials)
                        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), material.name), material);

                    importer.SaveAndReimport();
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        private static List<BuildingDefinitionSO> BuildDefinitions(float yaw, HashSet<Material> sharedMaterials)
        {
            var definitions = new List<BuildingDefinitionSO>();
            foreach (var spec in BuildingSpecs)
            {
                var def = LoadOrCreate<BuildingDefinitionSO>($"{Pack2SoRoot}/Buildings/BuildingDef_{spec.id}.asset");
                def.buildingId = spec.id;
                def.displayName = spec.displayName;
                def.category = spec.category;
                def.unlockStar = spec.stars;
                def.primaryFootprint = new Vector2Int(spec.width, spec.depth);
                def.visualHeightEstimate = spec.height;
                def.navObstacleMargin = 0.34f;
                def.dropZoneLocalOffset = new Vector3(0f, 0f, spec.depth == 4 ? -4.6f : -3.6f);
                def.dropZoneRadius = 1.25f;
                // The ring center has 0.6 m of clearance beyond the footprint.
                def.dropZoneRingMaxDiameter = 1.15f;
                def.meshYawOffset = yaw;
                def.levels = new BuildingLevelEntry[4];

                for (int level = 1; level <= 4; level++)
                {
                    var entry = new BuildingLevelEntry
                    {
                        level = level,
                        buildDurationSeconds = 0.9f + level * 0.25f,
                        woodCost = 10 * level,
                        stoneCost = 5 * level,
                        variants = new BuildingVariantEntry[4]
                    };
                    for (int variant = 0; variant < 4; variant++)
                    {
                        string stem = BuildingStem(spec.id, level, variant);
                        entry.variants[variant] = new BuildingVariantEntry
                        {
                            variant = (BuildingVariant)variant,
                            variantDisplayName = spec.variantNames[variant],
                            prefab = SaveModelPrefab("Buildings", $"Buildings/{spec.id}", stem, sharedMaterials, def)
                        };
                    }
                    def.levels[level - 1] = entry;
                }
                EditorUtility.SetDirty(def);
                definitions.Add(def);
            }
            return definitions;
        }

        private static List<DecorDefinitionSO> BuildDecorations(float yaw, HashSet<Material> sharedMaterials)
        {
            var definitions = new List<DecorDefinitionSO>();
            foreach (var spec in DecorSpecs)
            {
                var def = LoadOrCreate<DecorDefinitionSO>($"{Pack2SoRoot}/Decorations/DecorDef_{spec.id}.asset");
                string folder = $"Environment/{spec.category}";
                def.decorId = spec.id;
                def.displayName = spec.displayName;
                def.category = spec.category;
                def.subFootprint = new Vector2Int(spec.width, spec.depth);
                def.snapToPrimaryGrid = false;
                def.allowOverRoad = spec.allowOverRoad;
                def.blocksNavigation = !spec.allowOverRoad;
                def.navBlockSize = spec.navSize;
                def.meshYawOffset = yaw;
                def.critterMotion = CritterMotionStyle.None;
                def.prefab = SaveModelPrefab(folder, folder, spec.id, sharedMaterials);
                EditorUtility.SetDirty(def);
                definitions.Add(def);
            }
            return definitions;
        }

        private static List<AccessoryEntry> BuildAccessories(HashSet<Material> sharedMaterials)
        {
            return AccessorySpecs.Select(spec => new AccessoryEntry
            {
                accessoryId = spec.id,
                displayName = spec.displayName,
                roleName = spec.profession.ToString(),
                socketType = spec.socket,
                prefab = SaveModelPrefab("Accessories", "Accessories", spec.id, sharedMaterials)
            }).ToList();
        }

        private static GameObject SaveModelPrefab(string modelFolder, string prefabFolder, string stem,
            HashSet<Material> sharedMaterials, BuildingDefinitionSO building = null)
        {
            var modelAsset = RequireAsset<GameObject>($"{Pack2ArtRoot}/{modelFolder}/{stem}.fbx");
            string path = $"{Pack2PrefabRoot}/{prefabFolder}/{stem}.prefab";
            EnsureFolderForAsset(path);
            var root = new GameObject(stem);
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
                model.name = "Model";
                model.transform.SetParent(root.transform, false);
                var renderers = model.GetComponentsInChildren<Renderer>(true);
                foreach (Renderer renderer in renderers)
                {
                    renderer.shadowCastingMode = ShadowCastingMode.On;
                    renderer.receiveShadows = true;
                }

                if (building != null)
                {
                    root.transform.rotation = Quaternion.Euler(0f, building.meshYawOffset, 0f);
                    float ringBackEdge = building.dropZoneLocalOffset.z + building.dropZoneRingMaxDiameter * 0.5f;
                    if (renderers.Any(renderer => renderer.bounds.min.z < ringBackEdge))
                        throw new InvalidOperationException($"The entrance ring intersects the bounds of {stem}.");
                    root.transform.rotation = Quaternion.identity;
                }

                var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
                ValidateSharedMaterials(saved, sharedMaterials);
                return saved;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void BuildProfessionCatalog(TuanziProfessionCatalogSO pack1, List<AccessoryEntry> accessories)
        {
            var catalog = LoadOrCreate<TuanziProfessionCatalogSO>(S7ProfessionCatalogPath);
            var byId = accessories.ToDictionary(entry => entry.accessoryId, entry => entry.prefab);
            catalog.professions = new List<TuanziProfessionSpec>(pack1.professions);
            catalog.plants = new List<TuanziPlantSpec>(pack1.plants);

            TuanziProfessionSpec Add(TuanziProfessionId id, string building, string head, string hand, string back = null)
            {
                var spec = new TuanziProfessionSpec
                {
                    professionId = id,
                    roleKey = id.ToString(),
                    displayName = TuanziProfessionCatalogSO.GetDefaultDisplayName(id),
                    preferredBuildingId = building,
                    headAccessoryId = head,
                    handAccessoryId = hand,
                    backAccessoryId = back ?? string.Empty,
                    headPrefab = byId[head],
                    handRPrefab = byId[hand],
                    backPrefab = back == null ? null : byId[back],
                    workQuips = TuanziProfessionCatalogSO.GetDefaultWorkQuips(id)
                };
                catalog.professions.Add(spec);
                return spec;
            }

            Add(TuanziProfessionId.Scholar, "B_ResearchInstitute", "A_Hat_Scholar", "A_Prop_Scholar_Flask", "A_Prop_Scholar_Blueprint");
            Add(TuanziProfessionId.Cowboy, "B_DairyRanch", "A_Hat_Cowboy", "A_Prop_Cowboy_MilkBucket");
            Add(TuanziProfessionId.Artisan, "B_CraftWorkshop", "A_Hat_Artisan", "A_Prop_Artisan_Palette");
            Add(TuanziProfessionId.Patissier, "B_MilkTeaShop", "A_Hat_Patissier", "A_Prop_Patissier_MilkTea");
            var clerk = Add(TuanziProfessionId.Clerk, "B_CornerCafe", "A_Hat_Clerk", "A_Prop_Clerk_Tray");
            clerk.buildingPropOverrides.Add(new BuildingPropOverride
            {
                buildingId = "B_ConvenienceStore",
                handRPrefab = byId["A_Prop_Clerk_Abacus"]
            });

            var registered = new HashSet<GameObject>();
            void Register(GameObject prefab)
            {
                if (prefab != null) registered.Add(prefab);
            }

            foreach (var plant in catalog.plants)
                Register(plant.prefab);
            foreach (var spec in catalog.professions)
            {
                Register(spec.headPrefab);
                Register(spec.handRPrefab);
                Register(spec.backPrefab);
                foreach (var props in spec.buildingPropOverrides ?? Enumerable.Empty<BuildingPropOverride>())
                {
                    Register(props.handRPrefab);
                    Register(props.backPrefab);
                }
            }
            var ids = new HashSet<TuanziProfessionId>(catalog.professions.Select(spec => spec.professionId));
            if (catalog.professions.Count != 15 || catalog.plants.Count != 3 || registered.Count != 35 ||
                !registered.SetEquals(byId.Values) || !ids.SetEquals(Enum.GetValues(typeof(TuanziProfessionId)).Cast<TuanziProfessionId>()))
            {
                string missing = string.Join(", ", byId.Where(entry => !registered.Contains(entry.Value)).Select(entry => entry.Key));
                throw new InvalidOperationException($"Unexpected S7 profession inventory: Professions={catalog.professions.Count}, " +
                    $"Plants={catalog.plants.Count}, Accessories={registered.Count}, MissingAccessories=[{missing}].");
            }

            EditorUtility.SetDirty(catalog);
        }

        private static string ValidateGridCatalog(GridBuildingCatalogSO catalog, HashSet<Material> sharedMaterials,
            int buildings, int buildingPrefabs, int roadStyles, int roadsAndGrass, int decorations, int animals,
            int accessories, int groundMaterials)
        {
            var models = catalog.buildings.SelectMany(def => def.levels.SelectMany(level => level.variants.Select(variant => variant.prefab))).ToArray();
            var roads = catalog.roadStyles.SelectMany(style => Enum.GetValues(typeof(RoadShape)).Cast<RoadShape>().Select(style.GetPrefab)).ToList();
            if (catalog.grassTile2mPrefab != null) roads.Add(catalog.grassTile2mPrefab);
            var all = models.Concat(roads).Concat(catalog.decorations.Select(def => def.prefab))
                .Concat(catalog.accessories.Select(entry => entry.prefab)).ToArray();
            int animalCount = catalog.decorations.Count(def => def.category == DecorCategory.Animals);
            string counts = $"Buildings={catalog.buildings.Count} ({models.Length} Prefabs), RoadStyles={catalog.roadStyles.Count}, " +
                $"Roads+Grass={roads.Count}, Decor={catalog.decorations.Count - animalCount}, Animals={animalCount}, " +
                $"Accessories={catalog.accessories.Count}, GroundMaterials={catalog.groundMaterials.Count}, Total={all.Length}";
            if (catalog.buildings.Count != buildings || models.Length != buildingPrefabs || catalog.roadStyles.Count != roadStyles ||
                roads.Count != roadsAndGrass || catalog.decorations.Count != decorations + animals || animalCount != animals ||
                catalog.accessories.Count != accessories || catalog.groundMaterials.Count != groundMaterials ||
                all.Distinct().Count() != all.Length)
                throw new InvalidOperationException($"Unexpected catalog inventory in {catalog.name}: {counts}.");

            foreach (var prefab in all)
                ValidateSharedMaterials(prefab, sharedMaterials);
            return counts + ", UnsharedMatCount=0";
        }

        private static void ValidateSharedMaterials(GameObject model, HashSet<Material> sharedMaterials)
        {
            if (model == null) throw new InvalidOperationException("Missing model or prefab in catalog.");
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) throw new InvalidOperationException($"No renderers in {AssetDatabase.GetAssetPath(model)}.");
            foreach (Renderer renderer in renderers)
            {
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (material == null || !sharedMaterials.Contains(material))
                    {
                        string actual = material == null ? "<missing>" : $"{material.name} ({AssetDatabase.GetAssetPath(material)})";
                        throw new InvalidOperationException($"Unshared material {actual} on {renderer.name} in {AssetDatabase.GetAssetPath(model)}.");
                    }
                }
            }
        }

        private static T RequireAsset<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new FileNotFoundException($"Missing {typeof(T).Name} at {path}.");
            return asset;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                EnsureFolderForAsset(path);
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }
    }
}
