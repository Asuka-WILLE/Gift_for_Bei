using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TuanTuanTown.Core;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.Sandbox.S7;
using TuanTuanTown.TuanziAI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TuanTuanTown.Editor
{
    public static partial class S7AutomatedReview
    {
        [Serializable]
        private sealed class AssemblyDefinition
        {
            public string name;
            public string[] references;
            public string[] precompiledReferences;
        }

        private static readonly string[] Shots =
        {
            "Review_S7_01_TownS7_1StarStarter_HUD.png",
            "Review_S7_02_Pack2_12Buildings_Showcase.png",
            "Review_S7_03_Pack2_5Professions_12Accessories.png",
            "Review_S7_04_MultiZoneUnlock_CaravanOrders.png",
            "Review_S7_05_OverviewScheduling_SaveLoad.png",
            "Review_S7_06_100Tuanzi_Pack2_URP_Stress.png",
            "Review_S7_07_IsolatedEconomySaveProbe.png"
        };

        [MenuItem("TuanTuanTown/S7/2. Verify S7 & Capture URP Screenshots", false, 92)]
        public static void VerifyOnlyFromBatchMode()
        {
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "ReviewCaptures", "S7"));
            string temp = Path.Combine(Path.GetTempPath(), "TuanTuanTown-S7-Verify-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(output);
            var report = new StringBuilder("# S7 自动化验收\n\n");
            report.AppendLine($"- {DateTime.Now:yyyy-MM-dd HH:mm:ss} | Tuanjie {Application.unityVersion}");
            report.AppendLine($"- {SystemInfo.graphicsDeviceName} · {SystemInfo.graphicsDeviceType} · {SystemInfo.graphicsDeviceVersion}");
            report.AppendLine("- URP 相机直接渲染 1280×720。场景在编辑器内存中演练，存档写入临时目录。");
            report.AppendLine();
            int failures = 0, errors = 0;
            var previousScene = EditorSceneManager.GetSceneManagerSetup();
            var generated = new HashSet<string>();
            void CountError(string message, string stack, LogType type)
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors++;
            }
            void Check(string name, Func<string> run)
            {
                try
                {
                    string detail = run();
                    report.AppendLine($"- [PASS] **{name}** — {detail}");
                    Debug.Log($"[S7Review] PASS {name} · {detail}");
                }
                catch (Exception ex)
                {
                    failures++;
                    report.AppendLine($"- [FAIL] **{name}** — {ex.Message}");
                    Debug.LogWarning($"[S7Review] FAIL {name}\n{ex}");
                }
            }
            void Shot(int index, UnityEngine.Camera camera)
            {
                Capture(camera, Path.Combine(output, Shots[index]));
                generated.Add(Shots[index]);
            }

            Application.logMessageReceived += CountError;
            try
            {
                Check("程序集依赖", VerifyAssemblies);
                Check("Build Settings 场景顺序", VerifyBuildSettings);
                Check("图鉴与共享材质", VerifyCatalogs);
                Check("实机图形设备", () =>
                {
                    Require(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null,
                        "需要可用的 URP 图形设备。请运行带图形界面的 BatchMode。 ");
                    return GraphicsSettings.currentRenderPipeline.name;
                });
                Check("独立沙盒经济、片区与磁盘 JSON", () =>
                {
                    var sandbox = OpenTown<S7IsolatedSandboxController>(S7SandboxSetup.TestScenePath, Path.Combine(temp, "Sandbox"));
                    Require(sandbox.GridBuilding.BuildingCount == 9 && sandbox.Tuanzis.Count == 6, "测试沙盒应包含展示建筑和 6 名居民");
                    Require(sandbox.RunProbe(out string detail), detail);
                    sandbox.Feedback(true, detail);
                    sandbox.Hud.SetPanelOpen(TownS7Hud.Panel.Sandbox, true);
                    sandbox.Hud.Tick(0.08f);
                    sandbox.CameraController.ControlledCamera.fieldOfView = 47f;
                    Shot(6, sandbox.CameraController.ControlledCamera);
                    return detail;
                });

                TownS7Controller town = null;
                Check("Town_S7 起始小镇与全分类工具", () =>
                {
                    town = OpenTown<TownS7Controller>(S7SandboxSetup.TownScenePath, Path.Combine(temp, "Playable"));
                    string detail = VerifyStarter(town);
                    var camera = town.CameraController.ControlledCamera;
                    float fov = camera.fieldOfView;
                    try
                    {
                        camera.fieldOfView = 43f;
                        Shot(0, camera);
                    }
                    finally { camera.fieldOfView = fov; }
                    return detail;
                });
                if (town != null)
                {
                    Check("HUD 面板与空地输入", () => VerifyPointer(town));
                    Check("建造费用、工具、检视及干粮兜底", () => VerifyToolsAndFallback(town));
                    Check("两次星级晋升、片区、招募与零售商队", () => VerifyProgression(town, Shot));
                    Check("排班、多槽位、篡改与精准复原", () => VerifySaveAndScheduling(town, Shot));
                }
                Check("Pack2 建筑与小品展示", () => VerifyShowcase(
                    OpenTown<TownS7Controller>(S7SandboxSetup.TownScenePath, Path.Combine(temp, "Showcase")), Shot));
                Check("Pack2 职业配饰展示", () => VerifyPortraits(
                    OpenTown<TownS7Controller>(S7SandboxSetup.TownScenePath, Path.Combine(temp, "Portraits")), Shot));
                Check("100 团子 URP 压力渲染", () => VerifyStress(
                    OpenTown<TownS7Controller>(S7SandboxSetup.TownScenePath, Path.Combine(temp, "Stress")), Shot));
                Check("本次截图完整性", () => VerifyShots(output, generated));
            }
            finally
            {
                if (previousScene.Length > 0 && previousScene.All(setup => !string.IsNullOrEmpty(setup.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(previousScene);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                if (Directory.Exists(temp)) Directory.Delete(temp, true);
                Application.logMessageReceived -= CountError;
                bool success = failures == 0 && errors == 0;
                report.AppendLine($"\n## {(success ? "ALL CHECKS PASSED" : "REWORK REQUIRED")}\n\n- 失败项 {failures}，Unity Error / Exception / Assert {errors}。");
                File.WriteAllText(Path.Combine(output, "S7_Verification_Report.md"), report.ToString(), new UTF8Encoding(false));
            }
            Require(failures == 0 && errors == 0, $"S7 验收失败项 {failures}，Unity Error / Exception / Assert {errors}");
            Debug.Log("[S7Review] ALL CHECKS PASSED · 0 Error");
        }

        public static void BuildAndVerifyFromBatchMode()
        {
            S7SandboxSetup.BuildAllFromBatchMode();
            VerifyOnlyFromBatchMode();
        }

        private static T OpenTown<T>(string scene, string temp) where T : TownS7Controller
        {
            EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
            var town = Object.FindObjectOfType<T>();
            Require(town != null, $"{scene} 缺少 {typeof(T).Name}");
            town.Initialize(new TownSaveStorage(temp));
            return town;
        }

        private static string VerifyAssemblies()
        {
            string core = "TuanTuanTown.Core";
            string visual = "TuanTuanTown.TuanziVisual";
            var expected = new (string folder, string name, string[] refs)[]
            {
                ("M0_Core", core, Array.Empty<string>()),
                ("M1_Camera", "TuanTuanTown.Camera", new[] { core }),
                ("M2_TuanziVisual", visual, new[] { core }),
                ("M3_GrabPhysics", "TuanTuanTown.GrabPhysics", new[] { core, visual }),
                ("M4_GridBuilding", "TuanTuanTown.GridBuilding", new[] { core, "Unity.AI.Navigation" }),
                ("M5_TuanziAI", "TuanTuanTown.TuanziAI", new[] { core, visual }),
                ("M6_EconomyProd", "TuanTuanTown.EconomyProd", new[] { core }),
                ("Sandboxes/S7", "TuanTuanTown.Sandbox.S7", new[] { core, "TuanTuanTown.Camera", visual, "TuanTuanTown.GrabPhysics",
                    "TuanTuanTown.GridBuilding", "TuanTuanTown.TuanziAI", "TuanTuanTown.EconomyProd", "Unity.AI.Navigation", "UnityEngine.UI", "TuanTuanTown.UIAudioPolish" })
            };
            foreach (var item in expected)
            {
                var definition = ReadAssembly(item.folder, item.name);
                Require(definition.name == item.name && (definition.references ?? Array.Empty<string>()).OrderBy(x => x).SequenceEqual(item.refs.OrderBy(x => x)) &&
                    (definition.precompiledReferences == null || definition.precompiledReferences.Length == 0), $"{item.name} 依赖越界");
            }
            Require(ReadAssembly("Editor", "TuanTuanTown.Editor").references.Contains("TuanTuanTown.Sandbox.S7"), "Editor 缺少 S7 引用");
            return "M0–M6 与 Sandbox.S7 的 8 份白名单完全匹配，0 越界。";
        }

        private static AssemblyDefinition ReadAssembly(string folder, string name) => JsonUtility.FromJson<AssemblyDefinition>(
            File.ReadAllText(Path.Combine(Application.dataPath, "_Project", "Scripts", folder, name + ".asmdef")));

        private static string VerifyBuildSettings()
        {
            string[] expected = { S1SandboxSetup.S1ScenePath, S2SandboxSetup.S2ScenePath, S4SandboxSetup.S4ScenePath,
                S5SandboxSetup.S5ScenePath, S6SandboxSetup.S6TestScenePath, S6SandboxSetup.TownMvpScenePath, S7SandboxSetup.TestScenePath, S7SandboxSetup.TownScenePath };
            var scenes = EditorBuildSettings.scenes;
            Require(scenes.Length >= 8 && scenes.Take(8).All(scene => scene.enabled) && scenes.Take(8).Select(scene => scene.path).SequenceEqual(expected),
                "场景列表前 8 项顺序或启用状态被破坏");
            return $"{scenes.Length} 个场景，前 8 个启用场景（S1~S7）顺序完整保留。";
        }

        private static string VerifyCatalogs()
        {
            var merged = S7SandboxSetup.Asset<GridBuildingCatalogSO>(S7SandboxSetup.GridCatalogPath);
            var pack1 = S7SandboxSetup.Asset<GridBuildingCatalogSO>(S4AssetImporter.MasterCatalogPath);
            var pack2 = S7SandboxSetup.Asset<GridBuildingCatalogSO>(S7SandboxSetup.Pack2CatalogPath);
            var professions = S7SandboxSetup.Asset<TuanziProfessionCatalogSO>(S7SandboxSetup.ProfessionCatalogPath);
            var p1 = CatalogPrefabs(pack1);
            var p2 = CatalogPrefabs(pack2);
            var all = CatalogPrefabs(merged);
            Require(p1.Length == 228 && p2.Length == 217 && all.Length == 445 && all.Distinct().Count() == 445 &&
                new HashSet<GameObject>(all).SetEquals(p1.Concat(p2)) && pack2.buildings.Count == 12 && pack2.accessories.Count == 12 && pack2.decorations.Count == 13,
                "Pack1/Pack2 预制件计数或合并集合不一致");
            Require(merged.buildings.Count == 17 && merged.roadStyles.Count == 10 &&
                merged.decorations.Count(def => def.category != DecorCategory.Animals) == 67 &&
                merged.decorations.Count(def => def.category == DecorCategory.Animals) == 20 && merged.groundMaterials.Count == 12,
                $"建造图鉴数量不一致：{merged.buildings.Count} 建筑 / {merged.roadStyles.Count} 道路 / {merged.decorations.Count} 装饰及动物 / {merged.groundMaterials.Count} 地表");
            var professionPrefabs = professions.professions.SelectMany(spec => new[] { spec.headPrefab, spec.handRPrefab, spec.backPrefab }
                .Concat(spec.buildingPropOverrides.SelectMany(prop => new[] { prop.handRPrefab, prop.backPrefab })))
                .Concat(professions.plants.Select(plant => plant.prefab)).Where(prefab => prefab != null).Distinct().ToArray();
            Require(professions.professions.Count == 15 && professions.plants.Count == 3 && professionPrefabs.Length == 35 &&
                new HashSet<GameObject>(professionPrefabs).SetEquals(merged.accessories.Select(entry => entry.prefab)), "职业配饰绑定不完整");
            var shared = new HashSet<Material>
            {
                S7SandboxSetup.Asset<Material>(S4AssetImporter.PaletteMatPath),
                S7SandboxSetup.Asset<Material>(S4AssetImporter.WindowGlowMatPath),
                S7SandboxSetup.Asset<Material>(S4AssetImporter.FairyGlowMatPath)
            };
            int unshared = 0, materialSlots = 0;
            var used = new HashSet<Material>();
            foreach (var prefab in all.Concat(professionPrefabs))
            {
                Require(prefab != null && PrefabUtility.IsPartOfPrefabAsset(prefab), "图鉴缺少预制件引用");
                var renderers = prefab.GetComponentsInChildren<Renderer>(true);
                Require(renderers.Length > 0, $"{prefab.name} 无渲染器");
                foreach (var renderer in renderers)
                {
                    foreach (var material in renderer.sharedMaterials)
                    {
                        materialSlots++;
                        used.Add(material);
                        if (!shared.Contains(material)) unshared++;
                    }
                }
            }
            Require(unshared == 0 && shared.SetEquals(used), $"UnsharedMatCount={unshared}，实际材质数量 {used.Count}");
            return $"445 Prefab（Pack1 228 + Pack2 192 建筑 / 12 配饰 / 13 小品），15 职业和 35 配饰引用，{materialSlots} 材质槽均共享 3 材质，UnsharedMatCount=0。";
        }

        private static GameObject[] CatalogPrefabs(GridBuildingCatalogSO catalog)
        {
            var buildings = catalog.buildings.SelectMany(def => Enumerable.Range(1, 4).SelectMany(level => Enumerable.Range(0, 4).Select(variant => def.GetPrefab(level, variant))));
            var roads = catalog.roadStyles.SelectMany(style => Enum.GetValues(typeof(RoadShape)).Cast<RoadShape>().Select(style.GetPrefab));
            var grass = catalog.grassTile2mPrefab == null ? Array.Empty<GameObject>() : new[] { catalog.grassTile2mPrefab };
            return buildings.Concat(roads).Concat(grass).Concat(catalog.decorations.Select(decor => decor.prefab))
                .Concat(catalog.accessories.Select(accessory => accessory.prefab)).ToArray();
        }

        private static string VerifyPointer(TownS7Controller town)
        {
            var hud = town.Hud;
            var camera = town.CameraController.ControlledCamera;
            var raycaster = hud.Canvas.GetComponent<GraphicRaycaster>();
            var eventSystem = Object.FindObjectOfType<EventSystem>();
            Require(hud.Canvas.renderMode == RenderMode.ScreenSpaceCamera && hud.Canvas.planeDistance == 1f && raycaster != null && eventSystem != null,
                "画布、输入或 GraphicRaycaster 未配置");
            WithRenderTarget(camera, target =>
            {
                Canvas.ForceUpdateCanvases();
                camera.Render();
                Vector2 Point(RectTransform rect) => RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
                void Hit(Vector2 position, bool expected, string label)
                {
                    var eventData = new PointerEventData(eventSystem) { position = position };
                    var hits = new List<RaycastResult>();
                    raycaster.Raycast(eventData, hits);
                    Require(town.GridBuilding.PointerOverUIChecker(position) == expected && town.GodHand.PointerOverUIChecker(position) == expected &&
                        town.CameraController.PointerOverUIChecker(position) == expected && (hits.Count > 0) == expected,
                        $"{label} 命中不一致，期望 {expected}，point {position}，射线项 {hits.Count}");
                }
                Hit(Point(hud.TopBar), true, "顶栏");
                Hit(Point(hud.BuildBar), true, "底栏");
                foreach (var panel in new[] { TownS7Hud.Panel.Warehouse, TownS7Hud.Panel.Milestones, TownS7Hud.Panel.Orders, TownS7Hud.Panel.Overview, TownS7Hud.Panel.Saves })
                {
                    hud.SetPanelOpen(panel, true);
                    Canvas.ForceUpdateCanvases();
                    camera.Render();
                    Vector2 point = Point(hud.GetPanel(panel));
                    Hit(point, true, panel.ToString());
                    hud.SetPanelOpen(panel, false);
                    Canvas.ForceUpdateCanvases();
                    camera.Render();
                    Hit(point, false, $"收起 {panel}");
                }
                town.GridBuilding.SelectBuilding(town.GridBuilding.GetAllBuildings().First());
                hud.Refresh();
                Canvas.ForceUpdateCanvases();
                camera.Render();
                Hit(Point(hud.GetPanel(TownS7Hud.Panel.Inspector)), true, "建筑检视");
                town.GridBuilding.SelectBuilding(null);
                hud.Refresh();
                Hit(new Vector2(640, 350), false, "空地");
            });
            return "ScreenSpaceCamera / planeDistance 1；顶栏、建造栏、5 个抽屉、检视面板均命中，抽屉关闭及空地透传。";
        }

        private static void Require(bool condition, string detail)
        {
            if (!condition) throw new InvalidOperationException(detail);
        }
    }
}
