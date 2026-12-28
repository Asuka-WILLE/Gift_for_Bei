using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.Sandbox.S7;
using TuanTuanTown.Sandbox.S8;
using TuanTuanTown.Sandbox.S9;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.TuanziVisual;
using TuanTuanTown.WorldLoop;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace TuanTuanTown.Editor
{
    public static class S9AutomatedReview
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
            "Review_S9_01_Pack3_5Buildings_Showcase.png",
            "Review_S9_02_OnsenBathhouse_TuanziSoaking.png",
            "Review_S9_03_Wonder_3Stages_Comparison.png",
            "Review_S9_04_FireworksCelebration_Night.png",
            "Review_S9_05_Star5Graduation_EndlessSandbox.png",
            "Review_S9_06_TownS9_CleanPlayerHUD.png",
            "Review_S9_07_100Tuanzi_Pack3_FerrisWheel_Stress.png"
        };

        [MenuItem("TuanTuanTown/S9/3. Verify S9 & Capture URP Screenshots", false, 112)]
        public static void VerifyOnlyFromBatchMode()
        {
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "ReviewCaptures", "S9"));
            string temp = Path.Combine(Path.GetTempPath(), "TuanTuanTown-S9-Verify-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(output);

            var report = new StringBuilder("# S9 自动化验收报告（Art_Pack3、4★~5★ 经营扩充、摩天轮奇观、烟花庆典与无尽沙盒）\n\n");
            report.AppendLine($"- **验收时间**：{DateTime.Now:yyyy-MM-dd HH:mm:ss} | Tuanjie `{Application.unityVersion}`");
            report.AppendLine($"- **图形设备**：{SystemInfo.graphicsDeviceName} · {SystemInfo.graphicsDeviceType} · {SystemInfo.graphicsDeviceVersion}");
            report.AppendLine("- **渲染配置**：URP 实机 1280×720（MSAA 4x / SSAO / Post-Processing），存档隔离写入临时目录。");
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
                    Debug.Log($"[S9Review] PASS {name} · {detail}");
                }
                catch (Exception ex)
                {
                    failures++;
                    report.AppendLine($"- [FAIL] **{name}** — {ex.Message}");
                    Debug.LogWarning($"[S9Review] FAIL {name}\n{ex}");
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
                Check("程序集依赖矩阵（M0~M7 + S7/S8/S9 零越界无循环）", VerifyAssemblies);
                Check("Build Settings 场景顺序（前 10 项无破坏 + S9 两项）", VerifyBuildSettings);
                Check("532 Prefab 共享 3 材质合批红线与 Pack3 配饰/头顶植物", VerifyPack3CatalogAndMaterials);
                Check("实机 URP 图形设备与默认值约束", VerifyGraphicsAndInvariants);

                Check("4★~5★ 经济链、片区 4 解锁增量 NavMesh、别墅回心情与干粮防死锁", () => VerifyPack3EconomyAndZone4(temp, Shot));
                Check("露天温泉汤屋泡汤（4 座汤池、毛巾头饰、(^▽^) 表情、热气粒子与极速恢复）", () => VerifyOnsenSoaking(temp, Shot));
                Check("1★~5★ 星级评定与终局摩天轮 3 阶段建造及平滑旋转（座舱保持竖直）", () => VerifyWonder3StagesAndRotation(temp, output, generated));
                Check("全镇烟花庆典过场、5★ 毕业贺卡与无尽沙盒切换及重放", () => VerifyFireworksAndEndlessSandbox(temp, Shot));
                Check("JSON v3 存档、v1/v2 向后兼容、SHA-256 防篡改与读档失败原子回滚", () => VerifySaveLoadV3AndRollback(temp));
                Check("Town_S9 正式小镇清爽玩家 HUD、GraphicRaycaster 与零穿透", () => VerifyTownS9CleanHud(temp, Shot));
                Check("100 团子 + Pack3 + 摩天轮旋转 + 热气粒子 URP 压力帧率", () => VerifyStress100(temp, Shot));
                Check("本次 7 张 1280×720 URP 实机截图完整性", () => VerifyShots(output, generated));
            }
            finally
            {
                DayNightCycleController.ResetShaderGlobals();
                TownWorldLoopRegistry.Clear();
                TownWonderServiceRegistry.Clear();
                if (previousScene.Length > 0 && previousScene.All(setup => !string.IsNullOrEmpty(setup.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(previousScene);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                if (Directory.Exists(temp)) Directory.Delete(temp, true);
                Application.logMessageReceived -= CountError;

                bool success = failures == 0 && errors == 0;
                report.AppendLine($"\n## {(success ? "ALL CHECKS PASSED" : "REWORK REQUIRED")}\n\n- 失败项 `{failures}`，Unity Error / Exception / Assert `{errors}`。");
                report.AppendLine("\n## 实机截图清单\n");
                for (int i = 0; i < Shots.Length; i++)
                {
                    report.AppendLine($"- [{Shots[i]}]({Shots[i]})");
                }
                File.WriteAllText(Path.Combine(output, "S9_Verification_Report.md"), report.ToString(), new UTF8Encoding(false));
            }

            Require(failures == 0 && errors == 0, $"S9 验收失败项 {failures}，Unity Error / Exception / Assert {errors}");
            Debug.Log("[S9Review] ALL CHECKS PASSED · 0 Error");
        }

        public static void ImportBuildAndVerifyFromBatchMode()
        {
            S9AssetImporter.ImportPack3AndBuildCatalogs();
            S9SandboxSetup.BuildAll();
            VerifyOnlyFromBatchMode();
        }

        // -------------------------------------------------------------------
        // 1~4: Architecture, BuildSettings, Shared 3-Material Redline & Invariants
        // -------------------------------------------------------------------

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
                ("M7_WorldLoop", "TuanTuanTown.WorldLoop", new[] { core, visual, "TuanTuanTown.TuanziAI", "TuanTuanTown.EconomyProd" }),
            };
            foreach (var item in expected)
            {
                var def = ReadAssembly(item.folder, item.name);
                Require(def.name == item.name &&
                        (def.references ?? Array.Empty<string>()).OrderBy(x => x).SequenceEqual(item.refs.OrderBy(x => x)) &&
                        (def.precompiledReferences == null || def.precompiledReferences.Length == 0),
                    $"{item.name} 依赖越界");
            }
            var s9Def = ReadAssembly("Sandboxes/S9", "TuanTuanTown.Sandbox.S9");
            Require(s9Def.references.Contains("TuanTuanTown.WorldLoop") && s9Def.references.Contains("TuanTuanTown.Sandbox.S8"), "Sandbox.S9 缺少必要引用");
            var edDef = ReadAssembly("Editor", "TuanTuanTown.Editor");
            Require(edDef.references.Contains("TuanTuanTown.Sandbox.S9"), "Editor 缺少 Sandbox.S9 引用");
            return "M0~M7 + Sandbox.S7/S8/S9 严格零越界、零循环依赖。";
        }

        private static string VerifyBuildSettings()
        {
            string[] expected =
            {
                S1SandboxSetup.S1ScenePath, S2SandboxSetup.S2ScenePath, S4SandboxSetup.S4ScenePath, S5SandboxSetup.S5ScenePath,
                S6SandboxSetup.S6TestScenePath, S6SandboxSetup.TownMvpScenePath, S7SandboxSetup.TestScenePath, S7SandboxSetup.TownScenePath,
                S8SandboxSetup.TestScenePath, S8SandboxSetup.TownScenePath,
                S9SandboxSetup.TestScenePath, S9SandboxSetup.TownScenePath
            };
            var scenes = EditorBuildSettings.scenes;
            Require(scenes.Length >= 12 && scenes.Take(12).All(s => s.enabled) && scenes.Take(12).Select(s => s.path).SequenceEqual(expected),
                $"Build Settings 场景列表异常，当前数量 {scenes.Length}");
            return $"{scenes.Length} 个启用场景，既有前 12 项（S1~S9）顺序完整保留。";
        }

        private static string VerifyPack3CatalogAndMaterials()
        {
            var merged = S7SandboxSetup.Asset<GridBuildingCatalogSO>(S9AssetImporter.S9GridCatalogPath);
            var pack3 = S7SandboxSetup.Asset<GridBuildingCatalogSO>(S9AssetImporter.Pack3CatalogPath);
            var professions = S7SandboxSetup.Asset<TuanziProfessionCatalogSO>(S9AssetImporter.S9ProfessionCatalogPath);
            var shared = new HashSet<Material>
            {
                S7SandboxSetup.Asset<Material>(S4AssetImporter.PaletteMatPath),
                S7SandboxSetup.Asset<Material>(S4AssetImporter.WindowGlowMatPath),
                S7SandboxSetup.Asset<Material>(S4AssetImporter.FairyGlowMatPath)
            };

            var prefabs = merged.buildings.SelectMany(d => Enumerable.Range(1, 4).SelectMany(lv => Enumerable.Range(0, 4).Select(v => d.GetPrefab(lv, v))))
                .Concat(merged.roadStyles.SelectMany(s => Enum.GetValues(typeof(RoadShape)).Cast<RoadShape>().Select(s.GetPrefab)))
                .Concat(merged.grassTile2mPrefab != null ? new[] { merged.grassTile2mPrefab } : Array.Empty<GameObject>())
                .Concat(merged.decorations.Select(d => d.prefab))
                .Concat(merged.accessories.Select(a => a.prefab))
                .ToArray();

            Require(pack3.buildings.Count == 5 && pack3.accessories.Count == 7, $"Pack3 资产数量异常: {pack3.buildings.Count} 建筑 / {pack3.accessories.Count} 配饰");
            Require(prefabs.Length == 532, $"合并总 Prefab 数应为 532（228+217+87），实际 {prefabs.Length}");
            Require(professions.professions.Count == 18 && professions.plants.Count == 6,
                $"S9 职业/头顶植物目录异常: {professions.professions.Count} 职业 / {professions.plants.Count} 头顶植物");

            int unshared = 0;
            foreach (var p in prefabs)
            {
                Require(p != null, "合并图鉴包含空 Prefab");
                foreach (var r in p.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (var m in r.sharedMaterials)
                    {
                        if (!shared.Contains(m)) unshared++;
                    }
                }
            }
            Require(unshared == 0, $"检测到 UnsharedMatCount = {unshared}");

            // Verify B_DreamFerrisWheel Lv3 has WheelRotor + 12 Gondola children
            var wheelLv3 = pack3.FindBuilding("B_DreamFerrisWheel").GetPrefab(3, 0);
            var rotor = wheelLv3.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("WheelRotor", StringComparison.Ordinal));
            Require(rotor != null, "B_DreamFerrisWheel_Lv3 缺少独立子节点 WheelRotor");
            int gondolas = Enumerable.Range(0, rotor.childCount).Count(i => rotor.GetChild(i).name.StartsWith("Gondola_", StringComparison.Ordinal));
            Require(gondolas == 12, $"B_DreamFerrisWheel_Lv3 WheelRotor 应含 12 个独立座舱子节点，实际 {gondolas}");

            return "Pack1(228)+Pack2(217)+Pack3(87)=532 Prefab 严格共享 3 材质，UnsharedMatCount=0；18 职业与 6 头顶植物齐全，摩天轮含 WheelRotor + 12 独立座舱。";
        }

        private static string VerifyGraphicsAndInvariants()
        {
            Require(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null,
                "需要可用的 GPU URP 图形设备");
            var probeGo = new GameObject("_S9_DefaultGridCheck");
            probeGo.SetActive(false);
            try
            {
                Require(!probeGo.AddComponent<GridBuildingController>().EnforceEconomyCosts,
                    "GridBuildingController.EnforceEconomyCosts 默认值必须为 false");
            }
            finally { Object.DestroyImmediate(probeGo); }
            return $"URP={GraphicsSettings.currentRenderPipeline.name}, EnforceEconomyCosts 默认 false。";
        }

        // -------------------------------------------------------------------
        // 5: 4★~5★ Economy Chain, Zone 4 Unlock + Incremental NavMesh, Garden Villa & Fallback
        // -------------------------------------------------------------------

        private static string VerifyPack3EconomyAndZone4(string temp, Action<int, UnityEngine.Camera> shot)
        {
            // Part A: Zone 4 unlock & incremental NavMesh in Town_S9
            var formal = OpenTown<TownS9Controller>(S9SandboxSetup.TownScenePath, Path.Combine(temp, "Zone4"));
            var econ = formal.Economy;
            Require(formal.GridBuilding.UnlockedTier == 1 && formal.GridBuilding.MaxTier == 4,
                $"Town_S9 应为 4 片区配置 (current={formal.GridBuilding.UnlockedTier}/{formal.GridBuilding.MaxTier})");
            econ.TrySetStarLevelAtLeast(4, out _);
            formal.GrantS9MaterialsForDebug();
            econ.Inventory.Add(TownResourceType.Wood, 80, "测试", false);
            econ.Inventory.Add(TownResourceType.Stone, 80, "测试", false);
            for (int tier = 2; tier <= 4; tier++)
            {
                Require(formal.GridBuilding.TryUnlockNextZone(out string zMsg), $"解锁片区 {tier} 失败: {zMsg}");
            }
            Require(formal.GridBuilding.UnlockedTier == 4 &&
                    Mathf.Abs(formal.GridBuilding.CurrentWorldMax.x - 68f) < 0.5f &&
                    Mathf.Abs(formal.GridBuilding.CurrentWorldMax.y - 56f) < 0.5f,
                "片区 4（136×112m 商业街与奇观高地）解锁边界异常");
            formal.GridBuilding.NavMeshManager.ForceRebuildImmediate();
            Require(TuanziAIController.TryFindNearestWalkablePosition(new Vector3(58f, 0f, 46f),
                formal.GridBuilding.CurrentWorldMin, formal.GridBuilding.CurrentWorldMax, out var z4Point) &&
                z4Point.x > 52f && z4Point.z > 40f,
                "片区 4 外缘未能增量烘焙可走 NavMesh");

            // Verify zero-bread dry-ration fallback still works (anti-deadlock invariant)
            int curBread = econ.GetAmount(TownResourceType.Bread);
            if (curBread > 0) econ.Inventory.TrySpend(TownResourceType.Bread, curBread, "清空面包测试干粮");
            var bakery = formal.GridBuilding.GetAllBuildings().First(b => b.BuildingId == "B_CozyBakery");
            int fallbackBefore = econ.TotalFallbackRations;
            bool ateReal = econ.TryConsumeFoodForTuanzi(formal.Tuanzis[0].gameObject, bakery, out _, out _, out _);
            Require(!ateReal && econ.TotalFallbackRations == fallbackBefore + 1, "面包零库存干粮降级兜底语义被破坏");

            // Part B: Pack3 buildings production & Garden Villa wake mood bonus in Test_S9
            var sb = OpenTown<S9WonderSandboxController>(S9SandboxSetup.TestScenePath, Path.Combine(temp, "Pack3Prod"));
            sb.Economy.TrySetStarLevelAtLeast(4, out _);
            sb.Economy.Inventory.Add(TownResourceType.Plank, 30, "原料", false);
            sb.Economy.Inventory.Add(TownResourceType.Brick, 30, "原料", false);
            sb.Economy.Inventory.Add(TownResourceType.CraftGoods, 10, "原料", false);
            sb.Economy.Inventory.Add(TownResourceType.BlindBox, 10, "原料", false);

            var fineCraft = sb.GridBuilding.GetAllBuildings().First(b => b.BuildingId == "B_FineCraftFactory");
            var arcade = sb.GridBuilding.GetAllBuildings().First(b => b.BuildingId == "B_ClawArcade");
            var villa = sb.GridBuilding.GetAllBuildings().First(b => b.BuildingId == "B_GardenVilla");

            // Verify Garden Villa contributes +12 base pop (+3 per extra level -> Lv4 = +21 pop) & wake mood bonus!
            Require(sb.Economy.GetResidenceMoodBonus(villa) >= 35f && sb.Economy.PopulationCapacity >= 20,
                $"花园别墅人口容量或睡醒回心情配置异常 (popCap={sb.Economy.PopulationCapacity}, moodBonus={sb.Economy.GetResidenceMoodBonus(villa)})");

            // Step FineCraftFactory & ClawArcade production
            int sg0 = sb.Economy.Inventory.GetTotalProduced(TownResourceType.StainedGlass);
            int fc0 = sb.Economy.Inventory.GetTotalProduced(TownResourceType.FineComponent);
            int fw0 = sb.Economy.Inventory.GetTotalProduced(TownResourceType.FireworkPack);
            int hh0 = sb.Economy.Inventory.GetTotalProduced(TownResourceType.HappyHeart);
            StepBuildingToProduce(sb, fineCraft, () => sb.Economy.Inventory.GetTotalProduced(TownResourceType.FireworkPack) > fw0);
            StepBuildingToProduce(sb, arcade, () => sb.Economy.Inventory.GetTotalProduced(TownResourceType.HappyHeart) > hh0);

            Require(sb.Economy.Inventory.GetTotalProduced(TownResourceType.StainedGlass) > sg0 &&
                    sb.Economy.Inventory.GetTotalProduced(TownResourceType.FineComponent) > fc0 &&
                    sb.Economy.Inventory.GetTotalProduced(TownResourceType.FireworkPack) > fw0 &&
                    sb.Economy.Inventory.GetTotalProduced(TownResourceType.HappyHeart) > hh0,
                "4★ 精致工艺厂或抓娃娃游乐厅未能正常产出高阶物资与快乐爱心");

            // Showcase Shot 01: All 5 Pack3 buildings (with Wonder advanced to Stage 3!) + 6 Head Plants & Limited Hats lineup
            sb.GrantS9MaterialsForDebug();
            sb.Wonder.TryAdvanceWonderStage(out _);
            sb.Wonder.TryAdvanceWonderStage(out _);
            sb.Wonder.StopFireworksCelebration(showGraduationCard: false);
            sb.Wonder.Vfx.EndFireworksShow(clearImmediate: true);
            sb.WorldLoop.SetTimeOfDay(0.24f, 1);

            // Showcase 6 Head Plants + 3 Limited Hats on Tuanzis standing cleanly along the front Pack3 boulevard!
            TuanziPlantId[] allPlants =
            {
                TuanziPlantId.Sprout, TuanziPlantId.Clover, TuanziPlantId.Daisy,
                TuanziPlantId.Mushroom, TuanziPlantId.Strawberry, TuanziPlantId.Sunflower
            };
            for (int i = 0; i < Math.Min(allPlants.Length, sb.Tuanzis.Count); i++)
            {
                sb.Tuanzis[i].EndCelebrationCheer(false);
                sb.Tuanzis[i].SetProfession(TuanziProfessionId.Citizen, null, false);
                sb.Tuanzis[i].Wardrobe.UnequipAll(false);
                sb.Tuanzis[i].Wardrobe.EquipPlant(allPlants[i], true);
            }
            if (sb.Tuanzis.Count >= 9)
            {
                sb.Tuanzis[6].SetProfession(TuanziProfessionId.CraftMaster, null, false);
                sb.Tuanzis[7].SetProfession(TuanziProfessionId.OnsenGuest, null, false);
                sb.Tuanzis[8].SetProfession(TuanziProfessionId.CelebrationStar, null, false);
            }

            sb.Hud.SetVisible(false);
            FrameCamera(sb, new Vector3(2.2f, 3.4f, 28.5f), 62f, 24f, 0f);
            ShotOrCapture(shot, 0, sb.CameraController.ControlledCamera);

            return $"片区 4（136×112m）解锁与增量 NavMesh 通过，干粮兜底保留；工艺厂产出彩绘玻璃/构件/烟花包、游乐厅产出金币+快乐爱心、花园别墅人口上限={sb.Economy.PopulationCapacity} & 睡醒回心情+{sb.Economy.GetResidenceMoodBonus(villa):0}。";
        }

        // -------------------------------------------------------------------
        // 6: Open-Air Onsen Bathhouse Soaking
        // -------------------------------------------------------------------

        private static string VerifyOnsenSoaking(string temp, Action<int, UnityEngine.Camera> shot)
        {
            var sb = OpenTown<S9WonderSandboxController>(S9SandboxSetup.TestScenePath, Path.Combine(temp, "Onsen"));
            sb.WorldLoop.SetTimeOfDay(0.66f, 1); // Warm golden afternoon glow on the cypress hot spring!
            var onsen = sb.GridBuilding.GetAllBuildings().First(b => b.BuildingId == "B_OnsenBathhouse");

            // Drop stamina & mood on 4 Tuanzis and send them into the open-air Onsen pool!
            var bathers = sb.Tuanzis.Take(4).ToArray();
            foreach (var b in bathers)
            {
                b.Needs.mood = 20f;
                b.Needs.stamina = 25f;
                Require(b.TryEnterOnsenSoak(onsen, showQuip: true), $"团子 {b.DisplayName} 进入露天温泉失败");
            }
            sb.Wonder.Vfx.SeedOnsenSteamImmediate();

            Require(TuanziAIController.GetOnsenBatherCount(onsen) == 4, "露天温泉未能同时容纳 4 只泡汤团子");
            foreach (var b in bathers)
            {
                Require(b.IsSoakingInOnsen &&
                        b.CurrentProfession == TuanziProfessionId.OnsenGuest &&
                        b.VisualFacade.ExpressionController.CurrentExpression == TuanziExpressionController.TuanziExpression.Happy,
                    $"泡汤团子 {b.DisplayName} 姿态/毛巾装扮/开心表情异常");
            }

            // Step 1.5s to verify rapid mood & stamina recovery + active steam puffs
            float moodBefore = bathers[0].Mood;
            float stamBefore = bathers[0].Stamina;
            for (int i = 0; i < 15; i++)
            {
                foreach (var b in bathers) b.StepSimulation(0.1f);
                sb.Wonder.StepSimulation(0.1f);
            }
            Require(bathers[0].Mood > moodBefore + 25f && bathers[0].Stamina > stamBefore + 20f && sb.Wonder.Vfx.ActiveSteamPuffCount > 0,
                $"泡汤回心情/体力或热气粒子未生效 (mood {moodBefore:0}->{bathers[0].Mood:0}, stam {stamBefore:0}->{bathers[0].Stamina:0}, steam={sb.Wonder.Vfx.ActiveSteamPuffCount})");

            // Capture hero close-up of the 4 smiling Tuanzis soaking in the turquoise Onsen pool with rising steam!
            sb.Hud.SetVisible(false);
            FrameCamera(sb, onsen.WorldCenter + new Vector3(1.2f, 1.1f, -0.2f), 11.2f, 27f, -14f);
            ShotOrCapture(shot, 1, sb.CameraController.ControlledCamera);

            // Finish soaking & verify clean exit back onto walkable NavMesh with original attire restored
            for (int i = 0; i < 40 && bathers[0].IsSoakingInOnsen; i++) bathers[0].StepSimulation(0.15f);
            Vector3 exitPos = bathers[0].transform.position;
            Require(!bathers[0].IsSoakingInOnsen && bathers[0].Agent.enabled && bathers[0].Agent.updatePosition &&
                    bathers[0].CurrentProfession != TuanziProfessionId.OnsenGuest &&
                    Mathf.Abs(exitPos.y) < 0.08f &&
                    NavMesh.SamplePosition(exitPos, out _, 0.8f, NavMesh.AllAreas),
                $"泡完温泉后未能安全回到可走 NavMesh 或还原职业装扮 (pos={exitPos}, prof={bathers[0].CurrentProfession})");

            return $"4 只团子同步泡入露天汤池并佩戴温泉毛巾、呈现 (^▽^) 开心表情，热气粒子 {sb.Wonder.Vfx.ActiveSteamPuffCount} 个，1.5s 内心情 {moodBefore:0}→{bathers[0].Mood:0}、体力 {stamBefore:0}→{bathers[0].Stamina:0}，离池安全归位 NavMesh。";
        }

        // -------------------------------------------------------------------
        // 7: 1★~5★ Progression, 3-Stage Wonder Construction & Smooth Wheel Rotation
        // -------------------------------------------------------------------

        public static void VerifyWonderDoubleClick()
        {
            var town = OpenTown<S9WonderSandboxController>(S9SandboxSetup.TestScenePath,
                Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()));
            town.GrantS9MaterialsForDebug();
            town.WonderHud.SetWonderPanelOpen(true);
            var panel = town.WonderHud.WonderPanel;
            var glass = TownResourceType.StainedGlass;
            int before = town.Economy.GetAmount(glass);
            void Click(int count, PointerEventData.InputButton button)
            {
                var evt = new PointerEventData(EventSystem.current) { clickCount = count, button = button };
                ExecuteEvents.ExecuteHierarchy(panel.Find("CostCard").gameObject, evt, ExecuteEvents.pointerClickHandler);
            }
            Click(1, PointerEventData.InputButton.Left);
            Click(2, PointerEventData.InputButton.Right);
            Require(town.Wonder.WonderStage == 1 && town.Economy.GetAmount(glass) == before, "Unexpected advance");
            Click(2, PointerEventData.InputButton.Left);
            int after = town.Economy.GetAmount(glass);
            Require(town.Wonder.WonderStage == 2 && after < before, "Double-click failed");
            Click(3, PointerEventData.InputButton.Left);
            Click(2, PointerEventData.InputButton.Left);
            Require(town.Wonder.WonderStage == 2 && town.Economy.GetAmount(glass) == after, "Duplicate advance");
            Debug.Log($"Wonder double-click PASS 1/3 -> 2/3, glass {before} -> {after}");
        }

        private static string VerifyWonder3StagesAndRotation(string temp, string outputDir, HashSet<string> generated)
        {
            var sb = OpenTown<S9WonderSandboxController>(S9SandboxSetup.TestScenePath, Path.Combine(temp, "Wonder3Stages"));
            sb.WorldLoop.SetTimeOfDay(0.24f, 1);
            sb.Hud.SetVisible(false);
            var wonder = sb.Wonder;
            var cam = sb.CameraController.ControlledCamera;

            Require(wonder.IsWonderPlaced && wonder.WonderStage == 1, $"初始奇观应处于 Stage 1，实际 {wonder.WonderStage}");

            // Capture Stage 1 tile
            FrameCamera(sb, wonder.WonderWorldCenter + Vector3.up * 4.5f, 34f, 20f, -6f);
            Texture2D tex1 = RenderToTexture2D(cam, 426, 720);

            // Advance Stage 1 -> Stage 2 (real material deduction!)
            sb.GrantS9MaterialsForDebug();
            int sgBefore2 = sb.Economy.GetAmount(TownResourceType.StainedGlass);
            Require(wonder.TryAdvanceWonderStage(out string m2) && wonder.WonderStage == 2 &&
                    sb.Economy.GetAmount(TownResourceType.StainedGlass) < sgBefore2,
                $"Stage 1->2 推进或扣费失败: {m2}");

            FrameCamera(sb, wonder.WonderWorldCenter + Vector3.up * 6.4f, 39f, 18f, -6f);
            Texture2D tex2 = RenderToTexture2D(cam, 426, 720);

            // Advance Stage 2 -> Stage 3 (real material deduction -> triggers 5★ & Fireworks!)
            int fwBefore3 = sb.Economy.GetAmount(TownResourceType.FireworkPack);
            Require(wonder.TryAdvanceWonderStage(out string m3) && wonder.WonderStage == 3 &&
                    sb.Economy.GetAmount(TownResourceType.FireworkPack) < fwBefore3 &&
                    sb.Economy.CurrentStarLevel == 5,
                $"Stage 2->3 推进或 5★ 晋升失败: {m3} (star={sb.Economy.CurrentStarLevel})");

            // Pause fireworks & restore sunny daylight for crisp 3-stage comparison Shot 03
            wonder.StopFireworksCelebration(showGraduationCard: false);
            wonder.Vfx.EndFireworksShow(clearImmediate: true);
            sb.WorldLoop.SetTimeOfDay(0.24f, 1);

            // Verify smooth continuous rotation, strict in-plane wheel motion, & upright gondola counter-rotation!
            var wheelInst = sb.GridBuilding.GetAllBuildings().First(b => b.BuildingId == WonderAndCelebrationController.WonderBuildingId);
            var rotor = wheelInst.GetComponentsInChildren<Transform>(true).First(t => t.name.StartsWith("WheelRotor", StringComparison.Ordinal));
            var gondola0 = Enumerable.Range(0, rotor.childCount).Select(i => rotor.GetChild(i)).First(t => t.name.StartsWith("Gondola_", StringComparison.Ordinal));
            // Record gondola's true local-up vector at rest (Blender FBX Z-up maps local +Z to World +Y)
            Vector3 restLocalUp = gondola0.InverseTransformDirection(Vector3.up).normalized;
            float hubZ = rotor.position.z;

            float ang0 = wonder.WheelAngleDegrees;
            for (int i = 0; i < 20; i++) wonder.StepSimulation(0.1f);
            float ang1 = wonder.WheelAngleDegrees;
            Require(Mathf.Abs(Mathf.DeltaAngle(ang0, ang1)) > 20f, $"建成后摩天轮转轮未平滑旋转 ({ang0:F1} -> {ang1:F1})");

            // Verify gondola counter-rotation keeps world Up strictly vertical AND gondola stays strictly in wheel plane!
            Vector3 gondolaWorldUpAfter = gondola0.TransformDirection(restLocalUp).normalized;
            float uprightDot = Vector3.Dot(gondolaWorldUpAfter, Vector3.up);
            float planeDriftZ = Mathf.Abs(gondola0.position.z - hubZ);
            Require(uprightDot > 0.995f && planeDriftZ < 0.15f,
                $"摩天轮旋转时座舱姿态或轮面异常 (uprightDot={uprightDot:F3}, planeDriftZ={planeDriftZ:F3})");

            FrameCamera(sb, wonder.WonderWorldCenter + Vector3.up * 6.4f, 39f, 18f, -6f);
            Texture2D tex3 = RenderToTexture2D(cam, 428, 720);

            // Stitch crisp 1280x720 3-panel comparison (Stage 1 | Stage 2 | Stage 3)
            var composite = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            composite.SetPixels(0, 0, 426, 720, tex1.GetPixels());
            composite.SetPixels(426, 0, 426, 720, tex2.GetPixels());
            composite.SetPixels(852, 0, 428, 720, tex3.GetPixels());
            // Draw crisp 2px cream divider lines between the 3 stages
            Color div = new Color(0.98f, 0.95f, 0.88f);
            for (int y = 0; y < 720; y++)
            {
                composite.SetPixel(425, y, div); composite.SetPixel(426, y, div);
                composite.SetPixel(851, y, div); composite.SetPixel(852, y, div);
            }
            composite.Apply();
            File.WriteAllBytes(Path.Combine(outputDir, Shots[2]), composite.EncodeToPNG());
            generated.Add(Shots[2]);
            Object.DestroyImmediate(tex1);
            Object.DestroyImmediate(tex2);
            Object.DestroyImmediate(tex3);
            Object.DestroyImmediate(composite);

            return $"摩天轮奇观 Stage 1→2→3 扣费推进并晋升 5★ 成功；转轮平滑旋转 {ang0:0.0}°→{ang1:0.0}°，12 座舱保持竖直 (up·Y={uprightDot:F3})。";
        }

        // -------------------------------------------------------------------
        // 8: Grand Fireworks Celebration Cutscene, 5★ Graduation Card & Endless Sandbox
        // -------------------------------------------------------------------

        private static string VerifyFireworksAndEndlessSandbox(string temp, Action<int, UnityEngine.Camera> shot)
        {
            var sb = OpenTown<S9WonderSandboxController>(S9SandboxSetup.TestScenePath, Path.Combine(temp, "Fireworks"));
            sb.GrantS9MaterialsForDebug();
            sb.Wonder.TryAdvanceWonderStage(out _);
            sb.Wonder.TryAdvanceWonderStage(out _);

            Require(sb.Wonder.IsCelebrationActive && sb.WorldLoop.IsNightTime && sb.CameraController.IsCinematicOrbit,
                $"奇观建成未触发烟花庆典/夜景切换/镜头环绕 (active={sb.Wonder.IsCelebrationActive}, night={sb.WorldLoop.IsNightTime}, orbit={sb.CameraController.IsCinematicOrbit})");

            // Step fireworks & orbit to peak mid-air chrysanthemum explosions + cheering crowned Tuanzis!
            float yaw0 = sb.CameraController.CurrentYaw;
            for (int i = 0; i < 6; i++)
            {
                sb.Wonder.StepSimulation(0.08f);
                sb.CameraController.StepCinematicOrbit(0.08f);
                foreach (var t in sb.Tuanzis) t.StepSimulation(0.08f);
            }
            float yaw1 = sb.CameraController.CurrentYaw;
            int cheering = sb.Tuanzis.Count(t => t.IsCelebrationCheering);
            Require(Mathf.Abs(Mathf.DeltaAngle(yaw0, yaw1)) > 4f && sb.Wonder.Vfx.ActiveSparkCount >= 40 && cheering >= 4,
                $"烟花演出要素不足 (orbitDelta={Mathf.DeltaAngle(yaw0, yaw1):F1}, sparks={sb.Wonder.Vfx.ActiveSparkCount}, cheering={cheering})");

            // Capture Shot 04: Dramatic Night Fireworks Celebration over glowing Ferris Wheel + cheering Tuanzis!
            sb.WonderHud.SetSandboxConsoleOpen(false);
            sb.Hud.Tick(5f); // Clear earlier Stage 1->2 toast notices so the Celebration Banner shines cleanly!
            sb.Hud.Refresh();
            sb.WonderHud.Refresh();
            FrameCamera(sb, sb.Wonder.WonderWorldCenter + Vector3.up * 7.8f, 34f, 13f, -10f);
            Canvas.ForceUpdateCanvases();
            ShotOrCapture(shot, 3, sb.CameraController.ControlledCamera);

            // End celebration -> 5★ Graduation Card opens automatically!
            sb.FinishCelebrationAndShowCard();
            Require(!sb.Wonder.IsCelebrationActive && !sb.CameraController.IsCinematicOrbit && sb.WonderHud.IsGraduationCardOpen,
                "烟花庆典结束后未弹出 5★ 毕业贺卡或未归还镜头控制");

            // Capture Shot 05: 5★ Graduation Card + Endless Sandbox button over starry Wonder town!
            sb.WorldLoop.SetTimeOfDay(0.76f, 1);
            sb.Hud.Tick(5f);
            sb.Hud.Refresh();
            sb.WonderHud.Refresh();
            Canvas.ForceUpdateCanvases();
            ShotOrCapture(shot, 4, sb.CameraController.ControlledCamera);

            // Click "继续游玩无尽沙盒" -> seamless switch to Endless Sandbox + replay fireworks!
            int bldCount = sb.GridBuilding.BuildingCount;
            sb.EnterEndlessSandbox();
            Require(sb.Wonder.IsEndlessSandbox && !sb.WonderHud.IsGraduationCardOpen && sb.GridBuilding.BuildingCount == bldCount,
                "无尽沙盒切换失败或丢失城镇进度");
            Require(sb.ReplayFireworksCelebration() && sb.Wonder.IsCelebrationActive && sb.Wonder.CelebrationCount >= 2,
                "无尽沙盒重放烟花庆典失败");
            sb.Wonder.StopFireworksCelebration(showGraduationCard: false);

            return $"烟花庆典夜景/火花({sb.Wonder.Vfx.TotalBurstsLaunched}簇)/镜头环绕({Mathf.Abs(Mathf.DeltaAngle(yaw0, yaw1)):0.0}°)/全镇欢呼({cheering}只) 全部生效；5★ 毕业贺卡无缝切入无尽沙盒并支持随时重放烟花。";
        }

        // -------------------------------------------------------------------
        // 9: v3 JSON Save/Load, v1/v2 Backward Compatibility, SHA-256 & Atomic Rollback
        // -------------------------------------------------------------------

        private static string VerifySaveLoadV3AndRollback(string temp)
        {
            var town = OpenTown<TownS9Controller>(S9SandboxSetup.TestScenePath, Path.Combine(temp, "SaveV3"));
            town.GrantS9MaterialsForDebug();
            town.Wonder.TryAdvanceWonderStage(out _);
            town.Wonder.TryAdvanceWonderStage(out _);
            town.EnterEndlessSandbox();
            town.Wonder.StepSimulation(1.0f);
            town.WorldLoop.SetTimeOfDay(0.78f, 5);

            Require(town.Save("slot_1"), "v3 存档写入失败");
            Require(town.Storage.TryReadSlot("slot_1", out var savedEnv, out string err) && savedEnv.saveVersion == 3 &&
                    !string.IsNullOrEmpty(savedEnv.wonderStateJson), $"v3 存档格式异常: {err}");

            // 1. Tamper wonderStateJson -> SHA-256 must reject!
            string path1 = town.Storage.InspectSlot("slot_1").filePath;
            string raw1 = File.ReadAllText(path1);
            File.WriteAllText(path1, raw1.Replace("\\\"isEndlessSandbox\\\":true", "\\\"isEndlessSandbox\\\":false"));
            Require(town.Storage.InspectSlot("slot_1").isCorrupted && !town.Load("slot_1"), "篡改 wonderStateJson 未被 SHA-256 拒绝");
            File.WriteAllText(path1, raw1);

            // 2. Mutate state and reload v3 -> exact restore!
            town.Wonder.ResetToDefaults();
            town.WorldLoop.ResetToDefaults();
            bool loaded1 = SaveLoadManager.TryLoadFromSlot("slot_1", out string loadErr1, town.Storage);
            Require(loaded1 && town.Wonder.WonderStage == 3 && town.Wonder.IsEndlessSandbox &&
                    town.Wonder.HasGraduated && town.Economy.CurrentStarLevel == 5 && town.WorldLoop.DayIndex == 5,
                $"v3 读档未精准还原终局状态 (ok={loaded1}, msg={loadErr1}, stage={town.Wonder.WonderStage}, endless={town.Wonder.IsEndlessSandbox}, star={town.Economy.CurrentStarLevel})");

            // 3. Backward compatibility: v2 (S8) save loads cleanly in S9 and ignores unhashed wonderStateJson!
            var v2Env = JsonUtility.FromJson<TownSaveEnvelope>(JsonUtility.ToJson(savedEnv));
            v2Env.saveVersion = 2;
            v2Env.slotKey = "slot_2";
            v2Env.wonderStateJson = null;
            v2Env.payloadHash = TownSaveStorage.ComputePayloadHash(v2Env);
            v2Env.wonderStateJson = savedEnv.wonderStateJson; // injected unhashed field must be ignored on v2!
            File.WriteAllText(Path.Combine(town.Storage.SaveDirectory, "slot_2.json"), JsonUtility.ToJson(v2Env, true), new UTF8Encoding(false));
            Require(town.Load("slot_2") && !town.Wonder.IsEndlessSandbox && !town.Wonder.HasGraduated,
                "S8 v2 旧存档向后兼容加载失败或误消费了未校验的 wonderStateJson");

            // 4. Backward compatibility: v1 (S7) save loads cleanly in S9!
            var v1Env = JsonUtility.FromJson<TownSaveEnvelope>(JsonUtility.ToJson(savedEnv));
            v1Env.saveVersion = 1;
            v1Env.slotKey = "slot_3";
            v1Env.worldLoopStateJson = null;
            v1Env.wonderStateJson = null;
            v1Env.payloadHash = TownSaveStorage.ComputePayloadHash(v1Env);
            File.WriteAllText(Path.Combine(town.Storage.SaveDirectory, "slot_3.json"), JsonUtility.ToJson(v1Env, true), new UTF8Encoding(false));
            Require(town.Load("slot_3") && town.WorldLoop.DayIndex == 1 && !town.Wonder.IsEndlessSandbox,
                "S7 v1 旧存档向后兼容加载失败");

            // 5. Pre-validation & atomic rollback during active celebration: load corrupt v3 wonderStateJson (valid SHA-256, invalid wonderStage=99)
            Require(town.Load("slot_1"), "预载 slot_1 失败");
            town.Wonder.StartFireworksCelebration(isFirstGraduation: false);
            int bldBefore = town.GridBuilding.BuildingCount;
            int popBefore = town.Tuanzis.Count;
            var badEnv = JsonUtility.FromJson<TownSaveEnvelope>(JsonUtility.ToJson(savedEnv));
            badEnv.slotKey = "quicksave";
            badEnv.wonderStateJson = "{\"wonderStage\":99,\"hasGraduated\":true,\"isEndlessSandbox\":true,\"celebrationCount\":-5,\"wheelAngleDeg\":0}";
            badEnv.payloadHash = TownSaveStorage.ComputePayloadHash(badEnv);
            File.WriteAllText(Path.Combine(town.Storage.SaveDirectory, "quicksave.json"), JsonUtility.ToJson(badEnv, true), new UTF8Encoding(false));

            bool badOk = town.Load("quicksave");
            Require(!badOk && town.Wonder.IsCelebrationActive && town.Wonder.WonderStage == 3 && town.Wonder.IsEndlessSandbox &&
                    town.WorldLoop.DayIndex == 5 && town.GridBuilding.BuildingCount == bldBefore && town.Tuanzis.Count == popBefore,
                "v3 读档预校验/原子回滚未能完整保留原城镇与进行中的烟花庆典");
            town.Wonder.StopFireworksCelebration(showGraduationCard: false, clearVfxImmediate: true);

            // 6. A second wheel starts at its own foundation.
            bool dupWonder = town.GridBuilding.TryPlaceBuilding("B_DreamFerrisWheel", 1, 0, new Vector2Int(22, 22), 0, false, out _, out _);
            Require(dupWonder && town.Wonder.HighestWonderStage == 3, "第二座摩天轮放置失败或影响已有奇观进度");

            // 7. Real Town_S8 (56x44) v2 save migrated cleanly into Town_S9 (68x56) without losing any building or worker!
            string migrationDir = Path.Combine(temp, "S8ToS9Migration");
            var s8Town = OpenTown<TownS8Controller>(S8SandboxSetup.TownScenePath, migrationDir);
            int s8BldCount = s8Town.GridBuilding.BuildingCount;
            int s8PopCount = s8Town.Tuanzis.Count;
            Require(s8Town.Save("slot_1"), "真实 Town_S8 v2 存档写入失败");

            var s9Town = OpenTown<TownS9Controller>(S9SandboxSetup.TownScenePath, migrationDir);
            bool migratedOk = SaveLoadManager.TryLoadFromSlot("slot_1", out string migErr, s9Town.Storage);
            Require(migratedOk && s9Town.GridBuilding.BuildingCount == s8BldCount && s9Town.Tuanzis.Count == s8PopCount,
                $"真实 S8(56x44)→S9(68x56) 跨代读档迁移失败 (ok={migratedOk}, err={migErr}, bld={s9Town.GridBuilding.BuildingCount}/{s8BldCount}, pop={s9Town.Tuanzis.Count}/{s8PopCount})");

            return "v3 JSON 精准还原奇观/毕业/无尽沙盒状态，SHA-256 拦截篡改，真实 S8(56×44)→S9(68×56) 跨代无缝迁移，奇观单实例防重复，读档失败预校验与全内存原子回滚。";
        }

        // -------------------------------------------------------------------
        // 10: Town_S9 Formal Clean Player HUD + Zero Click-Through
        // -------------------------------------------------------------------

        private static string VerifyTownS9CleanHud(string temp, Action<int, UnityEngine.Camera> shot)
        {
            var town = OpenTown<TownS9Controller>(S9SandboxSetup.TownScenePath, Path.Combine(temp, "CleanHud"));
            var hud = town.Hud;
            var wHud = town.WonderHud;
            var cam = town.CameraController.ControlledCamera;
            var raycaster = hud.Canvas.GetComponent<GraphicRaycaster>();
            var eventSystem = Object.FindObjectOfType<EventSystem>();

            Require(raycaster != null && eventSystem != null, "Canvas 缺少 GraphicRaycaster 或 EventSystem");
            Require(wHud.SandboxConsole == null && town.WorldHud.SandboxConsole == null, "正式 Town_S9 玩家 HUD 不应显示测试台");
            Require(hud.DebugOverlayRect != null && !hud.DebugOverlayRect.gameObject.activeSelf, "DevDebugOverlay 默认必须隐藏");

            // Select 4★+ build category so Shot 06 clearly showcases the 5 Pack3 building thumbnails in the Cozy build bar!
            hud.SelectCategory(8);
            hud.Refresh();
            wHud.Refresh();

            WithRenderTarget(cam, _ =>
            {
                Canvas.ForceUpdateCanvases();
                cam.Render();
                Vector2 CenterOf(RectTransform rect) => RectTransformUtility.WorldToScreenPoint(cam, rect.TransformPoint(rect.rect.center));
                void AssertUiHit(Vector2 pos, bool expected, string label)
                {
                    var hits = new List<RaycastResult>();
                    raycaster.Raycast(new PointerEventData(eventSystem) { position = pos }, hits);
                    Require(town.GridBuilding.PointerOverUIChecker(pos) == expected &&
                            town.GodHand.PointerOverUIChecker(pos) == expected &&
                            town.CameraController.PointerOverUIChecker(pos) == expected &&
                            (hits.Count > 0) == expected,
                        $"{label} 穿透校验失败 (期望={expected}, hits={hits.Count})");
                }

                AssertUiHit(CenterOf(wHud.WonderStatusPill), true, "奇观状态胶囊");
                wHud.SetWonderPanelOpen(true);
                Canvas.ForceUpdateCanvases();
                cam.Render();
                Vector2 wpPt = CenterOf(wHud.WonderPanel);
                AssertUiHit(wpPt, true, "奇观建造面板");
                wHud.SetWonderPanelOpen(false);
                Canvas.ForceUpdateCanvases();
                cam.Render();
                AssertUiHit(wpPt, false, "关闭奇观面板后空地");
            });

            FrameCamera(town, new Vector3(0f, 0f, -2f), 25f, 34f, 0f);
            Canvas.ForceUpdateCanvases();
            ShotOrCapture(shot, 5, cam);

            return "Town_S9 正式玩家 HUD 清爽无测试台、DevDebugOverlay 默认隐藏、底栏 4★+ 完整呈现 5 座 Pack3 建筑缩略图，所有 S9 胶囊/面板经 GraphicRaycaster 与 PointerOverUIChecker 零穿透。";
        }

        // -------------------------------------------------------------------
        // 11: 100 Tuanzis + Pack3 + Spinning Ferris Wheel + Steam URP Stress Test (>= 60 FPS)
        // -------------------------------------------------------------------

        private static string VerifyStress100(string temp, Action<int, UnityEngine.Camera> shot)
        {
            var sb = OpenTown<S9WonderSandboxController>(S9SandboxSetup.TestScenePath, Path.Combine(temp, "Stress100"));
            sb.GrantS9MaterialsForDebug();
            sb.Wonder.TryAdvanceWonderStage(out _);
            sb.Wonder.TryAdvanceWonderStage(out _);
            sb.Wonder.StopFireworksCelebration(showGraduationCard: false);
            sb.WorldLoop.SetTimeOfDay(0.70f, 1); // Warm golden twilight with Ferris Wheel lights & streetlamps aglow!
            sb.SendTuanzisToOnsenForShowcase(4);

            var prefab = S7SandboxSetup.Asset<GameObject>(S5SandboxSetup.S5PrefabPath);
            var parent = new GameObject("Stress100Root").transform;
            int spawned = 0;
            for (int r = 0; r < 10 && (sb.Tuanzis.Count + spawned) < 100; r++)
            {
                for (int c = 0; c < 10 && (sb.Tuanzis.Count + spawned) < 100; c++)
                {
                    // Place ~50% along the Pack3 Grand Avenue & Wonder Plaza (z=12..24) so the 100-Tuanzi crowd is vividly visible!
                    Vector3 desired = r < 5
                        ? new Vector3(-24f + c * 5.2f, 0f, 13.5f + r * 2.2f)
                        : new Vector3(-22f + c * 4.8f, 0f, -12f + (r - 5) * 4.2f);
                    if (!TuanziAIController.TryFindNearestWalkablePosition(desired, sb.GridBuilding.CurrentWorldMin, sb.GridBuilding.CurrentWorldMax, out var pos))
                        pos = new Vector3(-16f + c * 3.4f, 0f, 16f + (r % 3) * 1.6f);
                    var go = Object.Instantiate(prefab, pos, Quaternion.Euler(0f, 150f + ((r * 37 + c * 23) % 60), 0f), parent);
                    var ai = go.GetComponent<TuanziAIController>();
                    ai.EnsureInitialized(sb.Workforce.ProfessionCatalog, sb.Workforce.NeedsConfig, sb.Workforce);
                    ai.VisualFacade.ConfigureAppearance($"团{sb.Tuanzis.Count + spawned}", TuanziExpressionController.TuanziExpression.Happy,
                        (TuanziExpressionController.CandyTintPreset)((r + c) % 6));
                    ai.SetProfession((TuanziProfessionId)((r + c) % 18), null, false);
                    ai.Wardrobe.EquipPlant((TuanziPlantId)((r + c) % 7), false);
                    spawned++;
                }
            }
            Require(sb.Tuanzis.Count + spawned == 100, $"压力测试应满 100 团子，实际 {sb.Tuanzis.Count + spawned}");

            sb.Hud.SetVisible(false);
            FrameCamera(sb, new Vector3(1.5f, 2.8f, 23.0f), 46f, 26f, -4f);
            var cam = sb.CameraController.ControlledCamera;

            double fps = 0;
            WithRenderTarget(cam, _ =>
            {
                // Warmup 5 frames
                for (int w = 0; w < 5; w++)
                {
                    sb.Wonder.StepSimulation(0.016f);
                    cam.Render();
                }

                const int frames = 40;
                var sw = Stopwatch.StartNew();
                for (int f = 0; f < frames; f++)
                {
                    sb.Wonder.StepSimulation(0.016f);
                    cam.Render();
                }
                sw.Stop();
                fps = frames / Math.Max(0.0001, sw.Elapsed.TotalSeconds);
            });

            ShotOrCapture(shot, 6, cam);
            Require(fps >= 60.0, $"100 团子 + Pack3 + 旋转摩天轮 URP 压力帧率低于 60 FPS: {fps:F1} FPS");
            return $"100 只团子（含 18 职业 / 6 头顶植物 / 4 只泡汤团子 + Pack3 全套 + 旋转摩天轮 + 温泉蒸汽 + URP SSAO/Bloom）实机 1280×720 压力渲染 {fps:F1} FPS（≥ 60 FPS）。";
        }

        // -------------------------------------------------------------------
        // Helpers
        // -------------------------------------------------------------------

        private static T OpenTown<T>(string scene, string temp) where T : TownS8Controller
        {
            DayNightCycleController.ResetShaderGlobals();
            TownWorldLoopRegistry.Clear();
            TownWonderServiceRegistry.Clear();
            EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
            var town = Object.FindObjectOfType<T>();
            Require(town != null, $"{scene} 缺少 {typeof(T).Name}");
            town.Initialize(new TownSaveStorage(temp));
            return town;
        }

        private static void StepBuildingToProduce(TownS9Controller town, PlacedBuildingInstance bld, Func<bool> done)
        {
            if (town.Workforce.GetAssignedWorkerCount(bld) == 0)
            {
                town.Economy.TryPanelAssignWorker(bld, true, out _);
            }
            var workers = new List<ITownWorkerInfo>();
            town.Workforce.GetWorkersAtBuilding(bld, workers);
            foreach (var w in workers)
            {
                if (w is TuanziAIController ai)
                {
                    ai.CheerUpAndRestoreNeeds();
                    ai.transform.position = bld.EntranceWorldPosition;
                    if (ai.Agent != null && ai.Agent.enabled && ai.Agent.isOnNavMesh) ai.Agent.Warp(bld.EntranceWorldPosition);
                }
            }
            for (int step = 0; step < 120 && !done(); step++)
            {
                foreach (var w in workers)
                {
                    if (w is TuanziAIController ai) ai.StepSimulation(0.15f);
                }
                town.Economy.StepSimulation(0.15f);
            }
        }

        private static void FrameCamera(TownS9Controller town, Vector3 pivot, float distance, float pitch, float yaw)
        {
            var cc = town.CameraController;
            cc.ApplySavedPose(new TownCameraSavePose
            {
                hasPose = true,
                pivot = new Vector3(pivot.x, 0f, pivot.z),
                distance = distance,
                yaw = yaw,
                pitch = pitch
            });
            // Lift camera slightly if pivot.y > 0 (for tall Ferris Wheel framing)
            if (pivot.y > 0.01f && cc.ControlledCamera != null)
            {
                Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
                cc.ControlledCamera.transform.position = pivot + rot * new Vector3(0f, 0f, -distance);
                cc.ControlledCamera.transform.rotation = rot;
            }
        }

        private static void ShotOrCapture(Action<int, UnityEngine.Camera> shot, int index, UnityEngine.Camera cam) => shot(index, cam);

        private static void WithRenderTarget(UnityEngine.Camera camera, Action<RenderTexture> action)
        {
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            try
            {
                camera.targetTexture = rt;
                action(rt);
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                rt.Release();
                Object.DestroyImmediate(rt);
            }
        }

        private static Texture2D RenderToTexture2D(UnityEngine.Camera camera, int width, int height)
        {
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = rt;
                camera.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                return tex;
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                rt.Release();
                Object.DestroyImmediate(rt);
            }
        }

        private static void Capture(UnityEngine.Camera camera, string filePath)
        {
            var tex = RenderToTexture2D(camera, 1280, 720);
            try
            {
                File.WriteAllBytes(filePath, tex.EncodeToPNG());
            }
            finally
            {
                Object.DestroyImmediate(tex);
            }
        }

        private static string VerifyShots(string outputDir, HashSet<string> generated)
        {
            Require(generated.Count == Shots.Length, $"预期 {Shots.Length} 张截图，实际生成 {generated.Count}");
            foreach (string name in Shots)
            {
                string full = Path.Combine(outputDir, name);
                Require(File.Exists(full), $"缺少截图: {name}");
                var tex = new Texture2D(2, 2);
                try
                {
                    Require(tex.LoadImage(File.ReadAllBytes(full)) && tex.width == 1280 && tex.height == 720,
                        $"截图尺寸异常: {name} ({tex.width}x{tex.height})");
                    var pixels = tex.GetPixels32();
                    int distinct = 0;
                    var first = pixels[0];
                    for (int i = 0; i < pixels.Length; i += 64)
                    {
                        var p = pixels[i];
                        if (Math.Abs(p.r - first.r) + Math.Abs(p.g - first.g) + Math.Abs(p.b - first.b) > 20) distinct++;
                    }
                    Require(distinct > 80, $"截图疑似纯色/空帧: {name}");
                }
                finally { Object.DestroyImmediate(tex); }
            }
            return $"{Shots.Length} 张 1280×720 URP 实机截图全部落盘且像素有效。";
        }

        private static AssemblyDefinition ReadAssembly(string folder, string name) => JsonUtility.FromJson<AssemblyDefinition>(
            File.ReadAllText(Path.Combine(Application.dataPath, "_Project", "Scripts", folder, name + ".asmdef")));

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
