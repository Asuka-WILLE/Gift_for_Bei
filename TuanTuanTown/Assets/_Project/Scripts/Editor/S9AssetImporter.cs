using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.TuanziAI;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static TuanTuanTown.Editor.S4AssetImporter;

namespace TuanTuanTown.Editor
{
    public static class S9AssetImporter
    {
        public const string Pack3ArtRoot = ArtRoot + "/Pack3";
        public const string Pack3PrefabRoot = PrefabRoot + "/Pack3";
        public const string Pack3SoRoot = "Assets/_Project/ScriptableObjects/Pack3";
        public const string Pack3CatalogPath = Pack3SoRoot + "/GridBuildingCatalog_Pack3.asset";
        public const string S9GridCatalogPath = Pack3SoRoot + "/GridBuildingCatalog_S9.asset";
        public const string S9GridConfigPath = "Assets/_Project/ScriptableObjects/GridBuildingConfig_S9.asset";
        public const string S9ProfessionCatalogPath = "Assets/_Project/ScriptableObjects/TuanziProfessionCatalog_S9.asset";
        public const string S9EconomyConfigPath = "Assets/_Project/ScriptableObjects/EconomyConfig_S9.asset";

        // Footprints & height estimates matching ArtSource/Pack3/Pack3_Audit_Report.json
        private static readonly (string id, string displayName, BuildingCategory category, int width, int depth,
            int stars, float height, string[] variantNames)[] BuildingSpecs =
        {
            ("B_GardenVilla", "花园别墅", BuildingCategory.Residence, 4, 4, 4, 7.60f,
                new[] { "奶油玫瑰庄园", "薰衣草普罗旺斯", "薄荷植物别院", "蜜桃海景别墅" }),
            ("B_FineCraftFactory", "精致工艺厂", BuildingCategory.Workshop, 4, 4, 4, 7.55f,
                new[] { "暖铜彩窗工坊", "蓝宝石晶艺阁", "樱花花火工坊", "翡翠钟表艺厂" }),
            ("B_OnsenBathhouse", "露天温泉汤屋", BuildingCategory.Entertainment, 5, 4, 4, 6.20f,
                new[] { "桧木樱花汤屋", "红叶秋枫温泉", "翠竹清雾汤池", "星夜板岩温泉" }),
            ("B_ClawArcade", "抓娃娃游乐厅", BuildingCategory.Entertainment, 4, 4, 4, 7.50f,
                new[] { "粉糖星梦电玩", "薄荷复古游乐厅", "紫梦抓娃宫殿", "蜂蜜嘉年华厅" }),
            // Wonder unlocks at 4★ so players can lay Stage 1 foundation & advance Stages 1->2->3 to reach 5★!
            ("B_DreamFerrisWheel", "梦想摩天轮", BuildingCategory.CoreManagement, 8, 8, 4, 15.10f,
                new[] { "樱红庆典摩天轮", "薄荷海风摩天轮", "星梦紫罗兰摩天轮", "暖金嘉年华摩天轮" }),
        };

        private static readonly (string id, string displayName, string roleName, string socket)[] AccessorySpecs =
        {
            ("A_Plant_Mushroom", "头顶小红蘑菇", "Plant", "Sprout"),
            ("A_Plant_Strawberry", "头顶鲜红草莓", "Plant", "Sprout"),
            ("A_Plant_Sunflower", "头顶向日葵", "Plant", "Sprout"),
            ("A_Hat_CraftGoggles", "工艺护目镜", "CraftMaster", "Head"),
            ("A_Hat_OnsenTowel", "温泉折叠毛巾", "OnsenGuest", "Head"),
            ("A_Hat_CelebrationCrown", "五星庆典王冠", "CelebrationStar", "Head"),
            ("A_Prop_FireworkSparkler", "星光烟花棒", "CraftMaster", "Hand_R"),
        };

        [MenuItem("TuanTuanTown/S9/1. Import Pack3 Assets & Build S9 Catalogs", false, 110)]
        public static void ImportPack3AndBuildCatalogs()
        {
            var s7Catalog = RequireAsset<GridBuildingCatalogSO>(S7SandboxSetup.GridCatalogPath);
            var s7Professions = RequireAsset<TuanziProfessionCatalogSO>(S7SandboxSetup.ProfessionCatalogPath);
            var s7GridConfig = RequireAsset<GridBuildingConfigSO>(S7SandboxSetup.GridConfigPath);
            var sharedMaterials = new HashSet<Material>
            {
                RequireAsset<Material>(PaletteMatPath),
                RequireAsset<Material>(WindowGlowMatPath),
                RequireAsset<Material>(FairyGlowMatPath)
            };

            float yaw = DetectBuildingFrontYawOffset();
            string[] modelPaths = SyncModels();
            ConfigureModelImporters(modelPaths, sharedMaterials);
            foreach (string path in modelPaths)
                ValidateSharedMaterials(RequireAsset<GameObject>(path), sharedMaterials);

            // 1. GridBuildingConfig_S9 (68x56 primary = 136x112m, 4 ZoneTiers!)
            var s9Config = LoadOrCreate<GridBuildingConfigSO>(S9GridConfigPath);
            EditorUtility.CopySerialized(s7GridConfig, s9Config);
            s9Config.primaryGridWidth = 68;
            s9Config.primaryGridHeight = 56;
            s9Config.gridOrigin = new Vector3(-68f, 0f, -56f);
            s9Config.enableMultiZoneUnlocks = true;
            s9Config.zoneTiers = new[]
            {
                new ZoneTierSpec("1★ 中央草地核心区", 20, 14, 28, 28),
                new ZoneTierSpec("2★ 河畔肥沃农区", 12, 10, 44, 36),
                new ZoneTierSpec("3★ 林间矿山工坊区", 6, 6, 56, 44),
                new ZoneTierSpec("4★~5★ 商业街与奇观高地", 0, 0, 68, 56),
            };
            s9Config.navBoundsSize = new Vector3(144f, 10f, 120f);
            EditorUtility.SetDirty(s9Config);

            // 2. GridBuildingCatalog_Pack3 (5 buildings x 16 = 80 + 7 accessories = 87 Prefabs)
            var pack3 = LoadOrCreate<GridBuildingCatalogSO>(Pack3CatalogPath);
            pack3.config = s9Config;
            pack3.grassTile2mPrefab = null;
            pack3.buildings = BuildDefinitions(yaw, sharedMaterials);
            pack3.roadStyles.Clear();
            pack3.decorations.Clear();
            pack3.accessories = BuildAccessories(sharedMaterials);
            pack3.groundMaterials.Clear();
            EditorUtility.SetDirty(pack3);

            // 3. Merged GridBuildingCatalog_S9 (Pack1 228 + Pack2 217 + Pack3 87 = 532 Prefabs)
            var s9Catalog = LoadOrCreate<GridBuildingCatalogSO>(S9GridCatalogPath);
            s9Catalog.config = s9Config;
            s9Catalog.grassTile2mPrefab = s7Catalog.grassTile2mPrefab;
            s9Catalog.buildings = s7Catalog.buildings.Concat(pack3.buildings).ToList();
            s9Catalog.roadStyles = new List<RoadStyleDefinitionSO>(s7Catalog.roadStyles);
            s9Catalog.decorations = new List<DecorDefinitionSO>(s7Catalog.decorations);
            s9Catalog.accessories = s7Catalog.accessories.Concat(pack3.accessories).ToList();
            s9Catalog.groundMaterials = new List<GroundMaterialEntry>(s7Catalog.groundMaterials);
            EditorUtility.SetDirty(s9Catalog);

            // 4. TuanziProfessionCatalog_S9 (18 professions + 6 replaceable head plants)
            BuildProfessionCatalog(s7Professions, pack3.accessories);

            // 5. EconomyConfig_S9 (1★~5★ full economy + 19 resources + Pack3 buildings + Zone 4)
            var econS9 = LoadOrCreate<EconomyConfigSO>(S9EconomyConfigPath);
            econS9.PopulateDefaultS9Defaults();
            EditorUtility.SetDirty(econS9);

            // 6. Verify strict 3-material sharing across all 532 Prefabs (UnsharedMatCount = 0)
            int totalPrefabs = VerifyAllSharedMaterials(s9Catalog, sharedMaterials);

            // 7. Bake crisp Cozy UI thumbnails for Pack3 buildings so bottom build bar 4★+ cards shine
            BakePack3Thumbnails(pack3.buildings);

            AssetDatabase.SaveAssets();
            Debug.Log($"[S9AssetImporter] Pack3 imported: 87 FBXs -> Total merged Prefabs={totalPrefabs} (Pack1 228 + Pack2 217 + Pack3 87), UnsharedMatCount=0.");
        }

        public static void ImportPack3FromBatchMode() => ImportPack3AndBuildCatalogs();

        private static string BuildingStem(string id, int level, int variant) => $"{id}_Lv{level}_{(BuildingVariant)variant}";

        private static string[] SyncModels()
        {
            string exportRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "UnityExport", "Pack3"));
            var expected = new Dictionary<string, IEnumerable<string>>
            {
                ["Buildings"] = BuildingSpecs.SelectMany(spec => Enumerable.Range(1, 4)
                    .SelectMany(level => Enumerable.Range(0, 4).Select(variant => BuildingStem(spec.id, level, variant)))),
                ["Accessories"] = AccessorySpecs.Select(spec => spec.id)
            };

            var models = new List<(string source, string assetPath)>();
            foreach (var folder in expected)
            {
                string sourceDir = Path.Combine(exportRoot, folder.Key);
                var found = Directory.GetFiles(sourceDir, "*.fbx").Select(Path.GetFileNameWithoutExtension).ToArray();
                if (!new HashSet<string>(folder.Value, StringComparer.Ordinal).SetEquals(found))
                    throw new InvalidOperationException($"Unexpected Pack3 FBX inventory in {sourceDir} (found {found.Length}).");

                foreach (string stem in folder.Value)
                {
                    string file = stem + ".fbx";
                    models.Add((Path.Combine(sourceDir, file), $"{Pack3ArtRoot}/{folder.Key}/{file}"));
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
            return models.Select(m => m.assetPath).ToArray();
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
                var def = LoadOrCreate<BuildingDefinitionSO>($"{Pack3SoRoot}/Buildings/BuildingDef_{spec.id}.asset");
                def.buildingId = spec.id;
                def.displayName = spec.displayName;
                def.category = spec.category;
                def.unlockStar = spec.stars;
                def.primaryFootprint = new Vector2Int(spec.width, spec.depth);
                def.visualHeightEstimate = spec.height;
                def.navObstacleMargin = spec.width >= 8 ? 0.45f : 0.34f;
                def.dropZoneLocalOffset = new Vector3(0f, 0f, -(spec.depth * 1.0f + 0.65f));
                def.dropZoneRadius = spec.width >= 8 ? 1.8f : 1.25f;
                def.dropZoneRingMaxDiameter = spec.width >= 8 ? 1.55f : 1.15f;
                def.meshYawOffset = yaw;
                def.levels = new BuildingLevelEntry[4];

                for (int level = 1; level <= 4; level++)
                {
                    var entry = new BuildingLevelEntry
                    {
                        level = level,
                        buildDurationSeconds = spec.width >= 8 ? 1.2f : 1.0f + level * 0.25f,
                        woodCost = 14 * level,
                        stoneCost = 10 * level,
                        variants = new BuildingVariantEntry[4]
                    };
                    for (int variant = 0; variant < 4; variant++)
                    {
                        string stem = BuildingStem(spec.id, level, variant);
                        entry.variants[variant] = new BuildingVariantEntry
                        {
                            variant = (BuildingVariant)variant,
                            variantDisplayName = spec.variantNames[variant],
                            prefab = SaveModelPrefab("Buildings", $"Buildings/{spec.id}", stem, sharedMaterials)
                        };
                    }
                    def.levels[level - 1] = entry;
                }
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
                roleName = spec.roleName,
                socketType = spec.socket,
                prefab = SaveModelPrefab("Accessories", "Accessories", spec.id, sharedMaterials)
            }).ToList();
        }

        private static GameObject SaveModelPrefab(string modelFolder, string prefabFolder, string stem, HashSet<Material> sharedMaterials)
        {
            var modelAsset = RequireAsset<GameObject>($"{Pack3ArtRoot}/{modelFolder}/{stem}.fbx");
            string path = $"{Pack3PrefabRoot}/{prefabFolder}/{stem}.prefab";
            EnsureFolderForAsset(path);
            var root = new GameObject(stem);
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
                model.name = "Model";
                model.transform.SetParent(root.transform, false);
                foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.shadowCastingMode = ShadowCastingMode.On;
                    renderer.receiveShadows = true;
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

        private static void BuildProfessionCatalog(TuanziProfessionCatalogSO s7Professions, List<AccessoryEntry> pack3Accessories)
        {
            var byId = pack3Accessories.ToDictionary(e => e.accessoryId, e => e.prefab, StringComparer.Ordinal);
            var s9 = LoadOrCreate<TuanziProfessionCatalogSO>(S9ProfessionCatalogPath);
            s9.professions = s7Professions.professions.Select(spec => new TuanziProfessionSpec
            {
                professionId = spec.professionId,
                roleKey = spec.roleKey,
                displayName = spec.displayName,
                preferredBuildingId = spec.preferredBuildingId,
                headAccessoryId = spec.headAccessoryId,
                handAccessoryId = spec.handAccessoryId,
                backAccessoryId = spec.backAccessoryId,
                headPrefab = spec.headPrefab,
                handRPrefab = spec.handRPrefab,
                backPrefab = spec.backPrefab,
                buildingPropOverrides = spec.buildingPropOverrides.Select(o => new BuildingPropOverride
                {
                    buildingId = o.buildingId,
                    handRPrefab = o.handRPrefab,
                    backPrefab = o.backPrefab
                }).ToList(),
                moveSpeedMultiplier = spec.moveSpeedMultiplier,
                workQuips = spec.workQuips != null ? (string[])spec.workQuips.Clone() : Array.Empty<string>()
            }).ToList();

            s9.professions.Add(new TuanziProfessionSpec
            {
                professionId = TuanziProfessionId.CraftMaster,
                roleKey = "CraftMaster",
                displayName = "工艺大师",
                preferredBuildingId = "B_FineCraftFactory",
                headAccessoryId = "A_Hat_CraftGoggles",
                handAccessoryId = "A_Prop_FireworkSparkler",
                headPrefab = byId["A_Hat_CraftGoggles"],
                handRPrefab = byId["A_Prop_FireworkSparkler"],
                moveSpeedMultiplier = 1.06f,
                workQuips = new[] { "彩绘玻璃闪闪发光!", "装好烟花包，准备庆典咯~" }
            });
            s9.professions.Add(new TuanziProfessionSpec
            {
                professionId = TuanziProfessionId.OnsenGuest,
                roleKey = "OnsenGuest",
                displayName = "温泉汤客",
                preferredBuildingId = "B_OnsenBathhouse",
                headAccessoryId = "A_Hat_OnsenTowel",
                headPrefab = byId["A_Hat_OnsenTowel"],
                moveSpeedMultiplier = 1.0f,
                workQuips = new[] { "泡温泉太暖和啦~ (^▽^)", "头顶毛巾稳稳的!" }
            });
            s9.professions.Add(new TuanziProfessionSpec
            {
                professionId = TuanziProfessionId.CelebrationStar,
                roleKey = "CelebrationStar",
                displayName = "庆典之星",
                preferredBuildingId = "B_DreamFerrisWheel",
                headAccessoryId = "A_Hat_CelebrationCrown",
                handAccessoryId = "A_Prop_FireworkSparkler",
                headPrefab = byId["A_Hat_CelebrationCrown"],
                handRPrefab = byId["A_Prop_FireworkSparkler"],
                moveSpeedMultiplier = 1.10f,
                workQuips = new[] { "五星梦想团团镇万岁! (^▽^)", "摩天轮和烟花好璀璨呀!" }
            });

            // 3 Pack1 plants + 3 new Pack3 plants = 6 total replaceable head plants!
            s9.plants = s7Professions.plants.Select(p => new TuanziPlantSpec
            {
                plantId = p.plantId,
                accessoryId = p.accessoryId,
                displayName = p.displayName,
                prefab = p.prefab
            }).ToList();
            s9.plants.Add(new TuanziPlantSpec { plantId = TuanziPlantId.Mushroom, accessoryId = "A_Plant_Mushroom", displayName = "小红蘑菇", prefab = byId["A_Plant_Mushroom"] });
            s9.plants.Add(new TuanziPlantSpec { plantId = TuanziPlantId.Strawberry, accessoryId = "A_Plant_Strawberry", displayName = "鲜红草莓", prefab = byId["A_Plant_Strawberry"] });
            s9.plants.Add(new TuanziPlantSpec { plantId = TuanziPlantId.Sunflower, accessoryId = "A_Plant_Sunflower", displayName = "向日葵", prefab = byId["A_Plant_Sunflower"] });

            EditorUtility.SetDirty(s9);
        }

        private static int VerifyAllSharedMaterials(GridBuildingCatalogSO catalog, HashSet<Material> shared)
        {
            var prefabs = catalog.buildings.SelectMany(d => Enumerable.Range(1, 4).SelectMany(lv => Enumerable.Range(0, 4).Select(v => d.GetPrefab(lv, v))))
                .Concat(catalog.roadStyles.SelectMany(s => Enum.GetValues(typeof(RoadShape)).Cast<RoadShape>().Select(s.GetPrefab)))
                .Concat(catalog.grassTile2mPrefab != null ? new[] { catalog.grassTile2mPrefab } : Array.Empty<GameObject>())
                .Concat(catalog.decorations.Select(d => d.prefab))
                .Concat(catalog.accessories.Select(a => a.prefab))
                .ToArray();

            int unshared = 0;
            foreach (var p in prefabs)
            {
                if (p == null) throw new InvalidOperationException("Merged S9 catalog contains a null Prefab reference.");
                foreach (var r in p.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (var m in r.sharedMaterials)
                    {
                        if (!shared.Contains(m)) unshared++;
                    }
                }
            }
            if (unshared != 0) throw new InvalidOperationException($"Pack3 shared material violation: UnsharedMatCount = {unshared}");
            return prefabs.Length;
        }

        private static void BakePack3Thumbnails(List<BuildingDefinitionSO> pack3Buildings)
        {
            string dir = "Assets/_Project/Art/UI/Thumbnails/Pack3";
            Directory.CreateDirectory(ToFullAssetPath(dir));
            var stageRoot = new GameObject("_S9_ThumbStage");
            var camGo = new GameObject("_S9_ThumbCam");
            var lightGo = new GameObject("_S9_ThumbLight");
            var rt = new RenderTexture(128, 128, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            try
            {
                var cam = camGo.AddComponent<UnityEngine.Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.95f, 0.91f, 0.82f, 0f);
                cam.orthographic = false;
                cam.fieldOfView = 34f;
                cam.nearClipPlane = 0.2f;
                cam.farClipPlane = 120f;
                cam.targetTexture = rt;
                cam.cullingMask = 1 << 30;

                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.25f;
                light.color = new Color(1f, 0.96f, 0.88f);
                light.transform.rotation = Quaternion.Euler(46f, -32f, 0f);

                foreach (var def in pack3Buildings)
                {
                    int heroLv = def.buildingId == "B_DreamFerrisWheel" ? 3 : 4;
                    var prefab = def.GetPrefab(heroLv, 0);
                    if (prefab == null) continue;

                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, stageRoot.transform);
                    inst.transform.localPosition = Vector3.zero;
                    inst.transform.localRotation = Quaternion.Euler(0f, def.meshYawOffset, 0f);
                    foreach (Transform t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 30;

                    var bounds = new Bounds(Vector3.zero, Vector3.one);
                    bool init = false;
                    foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                    {
                        if (!init) { bounds = r.bounds; init = true; }
                        else bounds.Encapsulate(r.bounds);
                    }
                    float radius = Mathf.Max(bounds.extents.x, bounds.extents.y, bounds.extents.z, 2f);
                    float dist = radius * 3.15f;
                    cam.transform.position = bounds.center + new Vector3(dist * 0.56f, dist * 0.42f, -dist * 0.82f);
                    cam.transform.LookAt(bounds.center);
                    cam.Render();

                    var prev = RenderTexture.active;
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, 128, 128), 0, 0);
                    tex.Apply();
                    RenderTexture.active = prev;

                    string pngAssetPath = $"{dir}/Thumb_{def.buildingId}.png";
                    File.WriteAllBytes(ToFullAssetPath(pngAssetPath), tex.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(inst);
                }
            }
            finally
            {
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
                UnityEngine.Object.DestroyImmediate(stageRoot);
                UnityEngine.Object.DestroyImmediate(camGo);
                UnityEngine.Object.DestroyImmediate(lightGo);
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var def in pack3Buildings)
            {
                string pngAssetPath = $"{dir}/Thumb_{def.buildingId}.png";
                if (AssetImporter.GetAtPath(pngAssetPath) is TextureImporter ti)
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.alphaIsTransparency = true;
                    ti.mipmapEnabled = false;
                    ti.SaveAndReimport();
                }
                def.thumbnail = AssetDatabase.LoadAssetAtPath<Sprite>(pngAssetPath);
                EditorUtility.SetDirty(def);
            }
        }

        private static void ValidateSharedMaterials(GameObject prefab, HashSet<Material> shared)
        {
            foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (!shared.Contains(m))
                        throw new InvalidOperationException($"{prefab.name} contains unshared material '{(m != null ? m.name : "null")}'.");
                }
            }
        }

        private static T RequireAsset<T>(string path) where T : UnityEngine.Object
            => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException($"Missing asset: {path}");

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            EnsureFolderForAsset(path);
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void EnsureFolderForAsset(string assetPath) => Directory.CreateDirectory(Path.GetDirectoryName(ToFullAssetPath(assetPath)));
        private static string ToFullAssetPath(string assetPath) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
    }
}
