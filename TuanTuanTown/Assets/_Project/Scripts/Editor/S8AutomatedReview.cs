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
    public static class S8AutomatedReview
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
            "Review_S8_01_NightStreetlamps_Glow.png",
            "Review_S8_02_SunShower_LotusUmbrellas.png",
            "Review_S8_03_PlayfulWind_Tumbling.png",
            "Review_S8_04_RainbowFestival_Events.png",
            "Review_S8_05_ResearchInstitute_TechTree.png",
            "Review_S8_06_100Tuanzi_WorldLoop_Stress.png"
        };

        [MenuItem("TuanTuanTown/S8/2. Verify S8 & Capture URP Screenshots", false, 102)]
        public static void VerifyOnlyFromBatchMode()
        {
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "ReviewCaptures", "S8"));
            string temp = Path.Combine(Path.GetTempPath(), "TuanTuanTown-S8-Verify-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(output);

            var report = new StringBuilder("# S8 自动化验收报告（轻昼夜、治愈天气、随机事件与研究院科技树）\n\n");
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
                    Debug.Log($"[S8Review] PASS {name} · {detail}");
                }
                catch (Exception ex)
                {
                    failures++;
                    report.AppendLine($"- [FAIL] **{name}** — {ex.Message}");
                    Debug.LogWarning($"[S8Review] FAIL {name}\n{ex}");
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
                Check("程序集依赖矩阵（M0~M7 + S7/S8）", VerifyAssemblies);
                Check("Build Settings 场景顺序（前 8 项无破坏 + S8 两项）", VerifyBuildSettings);
                Check("445 Prefab 共享 3 材质合批红线", VerifySharedMaterials);
                Check("实机 URP 图形设备与默认值约束", VerifyGraphicsAndInvariants);

                Check("轻昼夜循环、夜景路灯自发光、倍速联动与跳过黑夜", () => VerifyDayNight(temp, Shot));
                Check("3 种治愈天气（太阳小雨顶荷叶 +50% / 顽皮大风安全打滚 +35%）", () => VerifyWeathers(temp, Shot));
                Check("5 个温和搞笑随机事件全实测（零拆家惩罚）", () => VerifyRandomEvents(temp, Shot));
                Check("团子研究院 4 项实用科技树（金币+爱心消耗与减负实效）", () => VerifyTechTree(temp, Shot));
                Check("统一 JSON 存档联动与 S7 v1 旧存档向后兼容", () => VerifySaveLoadAndCompat(temp));
                Check("Town_S8 正式小镇整合、Cozy HUD 拦截穿透与清爽布局", () => VerifyTownS8Hud(temp));
                Check("100 团子 + 世界循环 URP 压力帧率", () => VerifyStress100(temp, Shot));
                Check("本次 6 张 1280×720 URP 截图完整性", () => VerifyShots(output, generated));
            }
            finally
            {
                DayNightCycleController.ResetShaderGlobals();
                TownWorldLoopRegistry.Clear();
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
                File.WriteAllText(Path.Combine(output, "S8_Verification_Report.md"), report.ToString(), new UTF8Encoding(false));
            }

            Require(failures == 0 && errors == 0, $"S8 验收失败项 {failures}，Unity Error / Exception / Assert {errors}");
            Debug.Log("[S8Review] ALL CHECKS PASSED · 0 Error");
        }

        public static void BuildAndVerifyFromBatchMode()
        {
            S8SandboxSetup.BuildAllFromBatchMode();
            VerifyOnlyFromBatchMode();
        }

        // -------------------------------------------------------------------
        // 1~4: Structural & Invariant Checks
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
                ("Sandboxes/S7", "TuanTuanTown.Sandbox.S7", new[] { core, "TuanTuanTown.Camera", visual, "TuanTuanTown.GrabPhysics",
                    "TuanTuanTown.GridBuilding", "TuanTuanTown.TuanziAI", "TuanTuanTown.EconomyProd", "Unity.AI.Navigation", "UnityEngine.UI", "TuanTuanTown.UIAudioPolish" })
            };
            foreach (var item in expected)
            {
                var def = ReadAssembly(item.folder, item.name);
                Require(def.name == item.name &&
                        (def.references ?? Array.Empty<string>()).OrderBy(x => x).SequenceEqual(item.refs.OrderBy(x => x)) &&
                        (def.precompiledReferences == null || def.precompiledReferences.Length == 0),
                    $"{item.name} 依赖越界");
            }
            var s8Def = ReadAssembly("Sandboxes/S8", "TuanTuanTown.Sandbox.S8");
            Require(s8Def.references.Contains("TuanTuanTown.WorldLoop") && s8Def.references.Contains("TuanTuanTown.UIAudioPolish"), "Sandbox.S8 缺少必要引用");
            var edDef = ReadAssembly("Editor", "TuanTuanTown.Editor");
            Require(edDef.references.Contains("TuanTuanTown.WorldLoop") && edDef.references.Contains("TuanTuanTown.Sandbox.S8"), "Editor 缺少 S8 引用");
            return "M0~M7 + Sandbox.S7/S8 严格零越界、零循环依赖。";
        }

        private static string VerifyBuildSettings()
        {
            string[] expected =
            {
                S1SandboxSetup.S1ScenePath, S2SandboxSetup.S2ScenePath, S4SandboxSetup.S4ScenePath, S5SandboxSetup.S5ScenePath,
                S6SandboxSetup.S6TestScenePath, S6SandboxSetup.TownMvpScenePath, S7SandboxSetup.TestScenePath, S7SandboxSetup.TownScenePath,
                S8SandboxSetup.TestScenePath, S8SandboxSetup.TownScenePath
            };
            var scenes = EditorBuildSettings.scenes;
            Require(scenes.Length >= 10 && scenes.Take(10).All(s => s.enabled) && scenes.Take(10).Select(s => s.path).SequenceEqual(expected),
                $"Build Settings 场景列表异常，当前数量 {scenes.Length}");
            return $"{scenes.Length} 个启用场景，既有前 10 项（S1~S8）顺序完整保留。";
        }

        private static string VerifySharedMaterials()
        {
            var merged = S7SandboxSetup.Asset<GridBuildingCatalogSO>(S7SandboxSetup.GridCatalogPath);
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
            Require(prefabs.Length == 445, $"预期 445 Prefab，实际 {prefabs.Length}");
            int unshared = 0;
            foreach (var p in prefabs)
            {
                foreach (var r in p.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (var m in r.sharedMaterials)
                    {
                        if (!shared.Contains(m)) unshared++;
                    }
                }
            }
            Require(unshared == 0, $"检测到 UnsharedMatCount = {unshared}");
            return "Pack1(228) + Pack2(217) = 445 Prefab 严格共享 3 个 GPU-Instanced 材质，UnsharedMatCount = 0。";
        }

        private static string VerifyGraphicsAndInvariants()
        {
            Require(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null,
                "需要可用的 GPU URP 图形设备");
            var probeGo = new GameObject("_S8_DefaultGridCheck");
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
        // 5: Light Day / Night + Lamps + Speeds + SkipNight
        // -------------------------------------------------------------------

        private static string VerifyDayNight(string temp, Action<int, UnityEngine.Camera> shot)
        {
            var town = OpenTown<TownS8Controller>(S8SandboxSetup.TownScenePath, Path.Combine(temp, "DayNight"));
            var wl = town.WorldLoop;
            var dn = wl.DayNight;

            // Daytime baseline
            wl.SetTimeOfDay(0.26f, 1);
            float dayGlow = dn.CurrentNightGlowFactor;
            Require(!wl.IsNightTime && dayGlow < 0.25f, $"白天窗口/路灯未柔和熄灭 (glow={dayGlow:F2})");

            // Speed multipliers sync (1x / 2x / 3x / 5x)
            foreach (float spd in TownS7Controller.Speeds)
            {
                Require(town.SetSimSpeed(spd) && Mathf.Approximately(wl.SimulationSpeedMultiplier, spd),
                    $"倍速 {spd}x 未同步到 WorldLoopManager");
            }
            float beforeTime = wl.NormalizedTimeOfDay;
            town.SetSimSpeed(3f);
            wl.StepSimulation(2.0f); // 6 sim seconds
            float afterTime = wl.NormalizedTimeOfDay;
            Require(afterTime > beforeTime, "昼夜时刻未随时间倍速推进");
            town.SetSimSpeed(1f);

            // Night transition + streetlamp lights + SkipNight
            wl.SetTimeOfDay(0.84f, 1);
            float nightGlow = dn.CurrentNightGlowFactor;
            int nightLamps = dn.ActiveLampLightCount;
            Require(wl.IsNightTime && nightGlow > 1.4f && nightLamps >= 3 && dn.CanSkipNight,
                $"夜景状态或路灯未点亮 (night={wl.IsNightTime}, glow={nightGlow:F2}, lamps={nightLamps})");

            // Frame cozy night plaza & streetlamps for Screenshot 01
            Frame(town, new Vector3(1f, 0f, -5.5f), 0.72f, -12f);
            town.WorldHud.Refresh();
            Canvas.ForceUpdateCanvases();
            shot(0, town.CameraController.ControlledCamera);

            int dayBefore = wl.DayIndex;
            Require(town.SkipNight() && !wl.IsNightTime && wl.DayIndex == dayBefore + 1 && dn.CurrentNightGlowFactor < 0.25f && dn.ActiveLampLightCount == 0,
                "跳过黑夜未切回清晨、未递增天数或未熄灭路灯");

            return $"白天自发光 {dayGlow:F2} → 夜景自发光 {nightGlow:F2}（{nightLamps} 盏暖光路灯同步点亮，白天归 0），1×/2×/3×/5× 倍速同步，跳过黑夜进入第 {wl.DayIndex} 天清晨。";
        }

        // -------------------------------------------------------------------
        // 6: 3 Healing Weathers
        // -------------------------------------------------------------------

        private static string VerifyWeathers(string temp, Action<int, UnityEngine.Camera> shot)
        {
            var town = OpenTown<S8WorldLoopSandboxController>(S8SandboxSetup.TestScenePath, Path.Combine(temp, "Weather"));
            var wl = town.WorldLoop;
            wl.SetTimeOfDay(0.28f, 1);

            // Sunny baseline
            wl.SetWeather(WorldWeatherType.Sunny, announce: false);
            Require(wl.Weather.ActiveUmbrellaCount == 0 &&
                    Mathf.Approximately(wl.GetBuildingProductionSpeedMultiplier("B_WheatFarm"), 1.0f),
                "晴天基准异常");

            // SunShower (+50% farm/orchard + lotus umbrellas on outdoor Tuanzis)
            wl.SetWeather(WorldWeatherType.SunShower, announce: false);
            wl.Weather.SyncLotusUmbrellas();
            int umbrellaCount = wl.Weather.ActiveUmbrellaCount;
            Require(umbrellaCount == town.Tuanzis.Count && umbrellaCount >= 6,
                $"太阳小雨荷叶伞数量异常：{umbrellaCount}/{town.Tuanzis.Count}");
            Require(Mathf.Approximately(wl.GetBuildingProductionSpeedMultiplier("B_WheatFarm"), 1.50f) &&
                    Mathf.Approximately(wl.GetBuildingProductionSpeedMultiplier("B_StrawberryOrchard"), 1.50f),
                "太阳小雨未赋予农田/果园 +50% 产出增速");

            // Close-up framing on outdoor Tuanzis holding lotus umbrellas for Screenshot 02
            town.WorldHud.SetSandboxConsoleOpen(false);
            Vector3 focusRain = town.Tuanzis.Count > 0 ? town.Tuanzis[0].transform.position : Vector3.zero;
            Frame(town, new Vector3(-2f, 0f, -5.5f), 0.36f, -15f);
            town.WorldHud.Refresh();
            Canvas.ForceUpdateCanvases();
            shot(1, town.CameraController.ControlledCamera);

            // Stop rain -> umbrellas retracted cleanly
            wl.SetWeather(WorldWeatherType.Sunny, announce: false);
            Require(wl.Weather.ActiveUmbrellaCount == 0, "雨停后荷叶伞未干净收回");

            // PlayfulWind (+35% workshop + safe tumbling)
            wl.SetWeather(WorldWeatherType.PlayfulWind, announce: false);
            Require(Mathf.Approximately(wl.GetBuildingProductionSpeedMultiplier("B_CozyBakery"), 1.35f) &&
                    Mathf.Approximately(wl.GetBuildingProductionSpeedMultiplier("B_CraftWorkshop"), 1.35f),
                "顽皮大风未赋予工坊 +35% 提效");

            // Place a few Tuanzis on the central avenue so the wind-rolling screenshot looks lively
            for (int i = 0; i < Math.Min(4, town.Tuanzis.Count); i++)
            {
                var pos = new Vector3(-4f + i * 2.5f, 0f, -6f);
                if (TuanziAIController.TryFindNearestWalkablePosition(pos, town.GridBuilding.CurrentWorldMin, town.GridBuilding.CurrentWorldMax, out var safe))
                {
                    town.Tuanzis[i].transform.position = safe;
                }
            }
            int tumbled = wl.TriggerWindGustNow(4);
            Require(tumbled >= 3, $"阵风仅吹动 {tumbled} 只团子");

            // Step mid-tumble and capture Screenshot 03
            for (int step = 0; step < 6; step++)
            {
                foreach (var t in town.Tuanzis) t.StepSimulation(0.08f);
            }
            Require(town.Tuanzis.Any(t => t.IsWindTumbling), "团子未处于安全打滚动画状态");
            Frame(town, new Vector3(0f, 0f, -6f), 0.42f, -10f);
            town.WorldHud.Refresh();
            Canvas.ForceUpdateCanvases();
            shot(2, town.CameraController.ControlledCamera);

            // Finish tumbling and verify zero out-of-bounds / zero stuck / upright recovery
            for (int step = 0; step < 40; step++)
            {
                foreach (var t in town.Tuanzis) t.StepSimulation(0.1f);
            }
            Vector2 min = town.GridBuilding.CurrentWorldMin;
            Vector2 max = town.GridBuilding.CurrentWorldMax;
            foreach (var t in town.Tuanzis)
            {
                Vector3 p = t.transform.position;
                Require(!t.IsWindTumbling && p.x >= min.x && p.x <= max.x && p.z >= min.y && p.z <= max.y && Mathf.Abs(p.y) < 0.08f,
                    $"团子 {t.DisplayName} 大风打滚后越界或未站稳: {p}");
                Require(NavMesh.SamplePosition(p, out _, 0.8f, NavMesh.AllAreas),
                    $"团子 {t.DisplayName} 大风打滚后未回到可走 NavMesh: {p}");
            }

            return $"晴天基准通过；太阳小雨 {umbrellaCount} 只户外团子齐顶荷叶伞且农田/果园 ×1.50、雨停清零；顽皮大风吹滚 {tumbled} 只团子（工坊 ×1.35），全部安全滚回边界内可走 NavMesh。";
        }

        // -------------------------------------------------------------------
        // 7: 5 Gentle Comedic Random Events
        // -------------------------------------------------------------------

        private static string VerifyRandomEvents(string temp, Action<int, UnityEngine.Camera> shot)
        {
            var town = OpenTown<S8WorldLoopSandboxController>(S8SandboxSetup.TestScenePath, Path.Combine(temp, "Events"));
            var wl = town.WorldLoop;
            var ev = wl.RandomEvents;
            wl.SetTimeOfDay(0.26f, 1);
            wl.SetWeather(WorldWeatherType.Sunny, announce: false);
            int buildingsBefore = town.GridBuilding.BuildingCount;

            // Event 1: AfternoonSleepyWave (half workers Slack_Sleep -> wake via grab -> ends cleanly)
            wl.TriggerEvent(WorldEventType.AfternoonSleepyWave, announce: false);
            int sleepyCount = town.Tuanzis.Count(t => t.CurrentState == TuanziAIState.SlackSleep);
            Require(sleepyCount >= Mathf.Max(1, town.Tuanzis.Count / 3), $"犯困潮打盹数量不足 ({sleepyCount})");
            // Simulate player grabbing & shaking sleepy workers awake
            foreach (var w in town.Tuanzis.Where(t => t.CurrentState == TuanziAIState.SlackSleep).ToList())
            {
                EventBus.Publish(new TuanziGrabbedEvent(w.gameObject));
                EventBus.Publish(new TuanziRecoveredEvent(w.gameObject));
            }
            wl.StepSimulation(0.2f);
            Require(wl.ActiveEvent == WorldEventType.None, "全部摇醒后午后犯困潮应提前圆满结束");

            // Event 2: LostCaravan (bonus order -> P1-07 manual refresh keeps slot 0 -> deliver & verify payout)
            wl.TriggerEvent(WorldEventType.LostCaravan, announce: false);
            Require(town.Economy.HasCaravanOrder(RandomEventController.LostCaravanOrderId), "迷路商队特惠订单未注入");
            var orders = new List<CaravanOrderEntry>();
            town.RefreshOrders();
            town.Economy.GetCaravanOrders(orders);
            Require(orders.Count >= 4 && orders[0].orderId == RandomEventController.LostCaravanOrderId,
                "手动刷新后迷路商队特惠单应保留在首位（可见卡位 1）");
            var special = orders[0];
            Require(special != null && special.goldReward >= 40, "迷路商队金币奖励数值异常");
            foreach (var req in special.requirements)
            {
                town.Economy.Inventory.Add(req.resource, req.amount, "S8 测试补料", countAsProduced: false);
            }
            int goldBefore = town.Economy.GetAmount(TownResourceType.Gold);
            Require(town.DeliverLostCaravan() && town.Economy.GetAmount(TownResourceType.Gold) == goldBefore + special.goldReward,
                "迷路商队交付领奖失败");
            Require(wl.ActiveEvent == WorldEventType.None, "交付完成后迷路商队事件应自动结束");

            // Event 3: BigAppetiteDay (2x satiety drain + 2x work efficiency when well-fed)
            var worker = town.Tuanzis.First(t => TownBuildingRegistry.IsAlive(t.AssignedBuilding));
            worker.CheerUpAndRestoreNeeds();
            float normalEff = worker.WorkEfficiencyMultiplier;
            wl.TriggerEvent(WorldEventType.BigAppetiteDay, announce: false);
            float appetiteEff = worker.WorkEfficiencyMultiplier;
            Require(wl.SatietyDrainMultiplier >= 1.99f && appetiteEff >= normalEff * 1.95f,
                $"大胃王日倍率异常: drain={wl.SatietyDrainMultiplier:F2}, eff={normalEff:F2}->{appetiteEff:F2}");
            wl.EndActiveEvent();

            // Event 4: RainbowHarvestFestival (double rainbow + mood locked 100% + 2x production)
            wl.TriggerEvent(WorldEventType.RainbowHarvestFestival, announce: false);
            worker.Needs.mood = 30f;
            worker.StepSimulation(0.2f);
            Require(ev.HasActiveRainbow && wl.LockMoodFull && worker.Mood >= 99.9f &&
                    wl.GetBuildingProductionSpeedMultiplier("B_WheatFarm") >= 1.99f &&
                    wl.GetBuildingProductionSpeedMultiplier("B_CozyBakery") >= 1.99f,
                "彩虹丰收节双彩虹、心情锁满 100% 或双倍产出未生效");

            // Capture Screenshot 04 showing Double Rainbow arch & active Event Banner!
            town.WorldHud.SetSandboxConsoleOpen(false);
            Frame(town, new Vector3(0f, 0f, 1f), 1.0f, -6f);
            var cam = town.CameraController.ControlledCamera;
            float oldFov = cam.fieldOfView;
            try
            {
                cam.fieldOfView = 46f;
                town.WorldHud.Refresh();
                Canvas.ForceUpdateCanvases();
                shot(3, cam);
            }
            finally { cam.fieldOfView = oldFov; }
            wl.EndActiveEvent();

            // Event 5: MysteriousVisitor — test P0-02 population isolation + P1-10 grab/drop/recover sequencing + Feed
            int popBefore = town.Tuanzis.Count;
            int goldBeforeVisitor = town.Economy.GetAmount(TownResourceType.Gold);
            wl.TriggerEvent(WorldEventType.MysteriousVisitor, announce: false);
            var popProbe = new List<TownTuanziSaveRecord>();
            town.Workforce.CapturePopulation(popProbe);
            Require(ev.HasActiveVisitor && town.Tuanzis.Count == popBefore && popProbe.Count == popBefore,
                $"未收编前神秘团子不应进入劳动力或人口存档 (workers={town.Tuanzis.Count}, saved={popProbe.Count}, expected={popBefore})");
            var plaza = town.Workforce.FindNearestBuilding(Vector3.zero, "B_TownPlaza", null, true);
            var plazaZone = town.Workforce.GetDropZoneForBuilding(plaza);
            // P1-10: Real grab -> drop -> wait for recover sequence (must not recruit mid-flight or allow feed while grabbed)
            GameObject visitorObj = ev.ActiveVisitorObject;
            EventBus.Publish(new TuanziGrabbedEvent(visitorObj));
            Require(!town.FeedAndRecruitVisitor(), "抓取飞行期间应拒绝喂食收编");
            EventBus.Publish(new TuanziDroppedInZoneEvent(visitorObj, plazaZone));
            Require(town.Tuanzis.Count == popBefore && ev.HasActiveVisitor, "首次着地投递应登记待收编，等恢复后再提交");
            EventBus.Publish(new TuanziRecoveredEvent(visitorObj));
            Require(town.Tuanzis.Count == popBefore + 1 && town.Economy.GetAmount(TownResourceType.Gold) == goldBeforeVisitor && wl.ActiveEvent == WorldEventType.None,
                "神秘团子抓进广场落地恢复后免费收编失败");

            // Second path: Feed & Recruit button
            wl.TriggerEvent(WorldEventType.MysteriousVisitor, announce: false);
            Require(ev.HasActiveVisitor && town.FeedAndRecruitVisitor() && town.Tuanzis.Count == popBefore + 2,
                "神秘团子喂食收编失败");

            Require(town.GridBuilding.BuildingCount == buildingsBefore, "随机事件绝不允许拆毁建筑");
            return $"5 事件全实测通过（犯困潮 {sleepyCount} 只打盹并摇醒、迷路商队 +{special.goldReward} 金币、大胃王效率 {normalEff:F2}→{appetiteEff:F2}、双彩虹锁满心情 100% 且双倍产出、神秘团子抓进广场+喂食双轨免费收编，零拆家）。";
        }

        // -------------------------------------------------------------------
        // 8: Research Institute 4 Practical Technologies
        // -------------------------------------------------------------------

        private static string VerifyTechTree(string temp, Action<int, UnityEngine.Camera> shot)
        {
            var town = OpenTown<S8WorldLoopSandboxController>(S8SandboxSetup.TestScenePath, Path.Combine(temp, "Tech"));
            var wl = town.WorldLoop;
            var tech = wl.TechTree;
            var econ = town.Economy;
            wl.SetTimeOfDay(0.24f, 1);

            // Drain Gold & Hearts to verify cost check blocks unlock
            int gCur = econ.GetAmount(TownResourceType.Gold);
            int hCur = econ.GetAmount(TownResourceType.HappyHeart);
            if (gCur > 0) econ.Inventory.TrySpend(TownResourceType.Gold, gCur, "清空");
            if (hCur > 0) econ.Inventory.TrySpend(TownResourceType.HappyHeart, hCur, "清空");
            Require(!town.UnlockTech(TownTechId.PavedRoadBoost), "经费不足时应拒绝解锁科技");

            // Seed exact research funds and unlock all 4 techs
            econ.Inventory.Add(TownResourceType.Gold, 400, "S8 科研经费", countAsProduced: false);
            econ.Inventory.Add(TownResourceType.HappyHeart, 40, "S8 科研经费", countAsProduced: false);

            // 1) PavedRoadBoost (+30% road speed) — measure real NavMeshAgent.speed on road BEFORE vs AFTER unlock!
            var walker = town.Tuanzis.First(t => !TownBuildingRegistry.IsAlive(t.AssignedBuilding));
            walker.CheerUpAndRestoreNeeds();
            var roadTile = Object.FindObjectOfType<PlacedRoadInstance>();
            Require(roadTile != null, "场景缺少铺设道路用于验证铺路提速");
            walker.transform.position = roadTile.transform.position;
            walker.Agent.Warp(roadTile.transform.position);
            // Step into Wander so UpdateRoadAndSpeed computes real road speed
            for (int i = 0; i < 40 && walker.CurrentState != TuanziAIState.Wander; i++) walker.StepSimulation(0.15f);
            walker.transform.position = roadTile.transform.position;
            walker.StepSimulation(0.05f);
            float roadSpeedBefore = walker.Agent.speed;

            var roadDef = tech.GetDefinition(TownTechId.PavedRoadBoost);
            int g0 = econ.GetAmount(TownResourceType.Gold);
            int h0 = econ.GetAmount(TownResourceType.HappyHeart);
            Require(town.UnlockTech(TownTechId.PavedRoadBoost) &&
                    econ.GetAmount(TownResourceType.Gold) == g0 - roadDef.goldCost &&
                    econ.GetAmount(TownResourceType.HappyHeart) == h0 - roadDef.heartCost &&
                    wl.RoadSpeedBonusMultiplier >= 1.29f,
                "铺路提速扣费或加成未生效");

            walker.transform.position = roadTile.transform.position;
            walker.StepSimulation(0.05f);
            float roadSpeedAfter = walker.Agent.speed;
            Require(roadSpeedAfter >= roadSpeedBefore * 1.25f,
                $"铺路提速后道路实际移速未提升: before={roadSpeedBefore:F2}, after={roadSpeedAfter:F2}");

            // 2) HandcartHaul (2x production yield)
            var bakery = town.GridBuilding.GetAllBuildings().First(b => b.BuildingId == "B_WheatFarm");
            int wheatBeforeNormal = econ.Inventory.GetTotalProduced(TownResourceType.Wheat);
            StepBuildingUntilProduced(town, bakery, () => econ.Inventory.GetTotalProduced(TownResourceType.Wheat) > wheatBeforeNormal);
            int singleYield = econ.Inventory.GetTotalProduced(TownResourceType.Wheat) - wheatBeforeNormal;

            Require(town.UnlockTech(TownTechId.HandcartHaul) && wl.GetBuildingOutputQuantityMultiplier("B_WheatFarm") >= 1.99f,
                "搬运小推车解锁失败");
            int wheatBeforeCart = econ.Inventory.GetTotalProduced(TownResourceType.Wheat);
            StepBuildingUntilProduced(town, bakery, () => econ.Inventory.GetTotalProduced(TownResourceType.Wheat) > wheatBeforeCart);
            int cartYield = econ.Inventory.GetTotalProduced(TownResourceType.Wheat) - wheatBeforeCart;
            Require(cartYield >= singleYield * 2, $"搬运小推车单次产出未翻倍: normal={singleYield}, cart={cartYield}");

            // 3) WakeupMegaphone (1-click wake sleeping & pouting Tuanzis)
            Require(town.UnlockTech(TownTechId.WakeupMegaphone), "早操唤醒广播喇叭解锁失败");
            town.Tuanzis[0].ForceSlackSleep();
            town.Tuanzis[1].ForcePoutStrike();
            Require(wl.TryTriggerWakeupBroadcast(out int woken, out _) && woken >= 2 &&
                    town.Tuanzis[0].CurrentState != TuanziAIState.SlackSleep &&
                    town.Tuanzis[1].CurrentState != TuanziAIState.PoutStrike,
                $"早操广播未唤醒打盹/罢工团子 (woken={woken})");

            // 4) SmartAutoSchedule (auto-backfill vacant job slots)
            Require(town.UnlockTech(TownTechId.SmartAutoSchedule), "智能自动排班表解锁失败");
            var quarry = town.GridBuilding.GetAllBuildings().First(b => b.BuildingId == "B_StoneQuarry");
            while (town.Workforce.GetAssignedWorkerCount(quarry) > 0) town.Unassign(quarry);
            int idleBefore = town.Tuanzis.Count(t => !TownBuildingRegistry.IsAlive(t.AssignedBuilding));
            Require(idleBefore > 0, "需要至少 1 名空闲团子以验证自动排班");
            for (int i = 0; i < 45; i++) wl.StepSimulation(0.1f);
            int idleAfter = town.Tuanzis.Count(t => !TownBuildingRegistry.IsAlive(t.AssignedBuilding));
            Require(idleAfter < idleBefore && town.Workforce.GetAssignedWorkerCount(quarry) > 0,
                $"智能自动排班未自动补位空岗 (idle {idleBefore}->{idleAfter})");

            // Open Research Tech panel + Test_S8 console for Screenshot 05
            Frame(town, new Vector3(-6f, 0f, 3f), 0.78f, -18f);
            town.WorldHud.SetSandboxConsoleOpen(true);
            town.WorldHud.SetTechPanelOpen(true);
            town.WorldHud.Refresh();
            Canvas.ForceUpdateCanvases();
            shot(4, town.CameraController.ControlledCamera);

            return $"4 项科技全部消耗金币+快乐爱心解锁：铺路提速 ×{wl.RoadSpeedBonusMultiplier:F2}、小推车单次产出 {singleYield}→{cartYield}、早操广播一键唤醒 {woken} 只、智能自动排班自动补位 {idleBefore - idleAfter} 只空闲团子。";
        }

        // -------------------------------------------------------------------
        // 9: Unified JSON Save/Load + Backward Compatibility with S7 v1 Saves
        // -------------------------------------------------------------------

        private static string VerifySaveLoadAndCompat(string temp)
        {
            var town = OpenTown<TownS8Controller>(S8SandboxSetup.TownScenePath, Path.Combine(temp, "SaveLoad"));
            var wl = town.WorldLoop;
            town.Economy.Inventory.Add(TownResourceType.Gold, 300, "存档测试经费", countAsProduced: false);
            town.Economy.Inventory.Add(TownResourceType.HappyHeart, 30, "存档测试经费", countAsProduced: false);

            wl.SetTimeOfDay(0.81f, 4);
            wl.SetWeather(WorldWeatherType.SunShower, announce: false);
            wl.TriggerEvent(WorldEventType.RainbowHarvestFestival, announce: false);
            Require(town.UnlockTech(TownTechId.PavedRoadBoost) && town.UnlockTech(TownTechId.HandcartHaul) && town.UnlockTech(TownTechId.WakeupMegaphone),
                "准备存档科技状态失败");

            Require(town.Save("slot_1"), "S8 存档写入失败");
            Require(town.Storage.TryReadSlot("slot_1", out var savedEnv, out string err) && savedEnv.saveVersion == 2 &&
                    !string.IsNullOrEmpty(savedEnv.worldLoopStateJson), $"S8 存档格式错误: {err}");

            // Tamper worldLoopStateJson -> must be rejected by SHA-256
            string slotPath = town.Storage.InspectSlot("slot_1").filePath;
            string rawJson = File.ReadAllText(slotPath);
            string tamperedJson = rawJson.Replace("\\\"dayIndex\\\":4", "\\\"dayIndex\\\":99");
            File.WriteAllText(slotPath, tamperedJson);
            Require(town.Storage.InspectSlot("slot_1").isCorrupted && !town.Load("slot_1"), "篡改 worldLoopStateJson 未被 SHA-256 拒绝");
            File.WriteAllText(slotPath, rawJson); // restore untampered file

            // Mutate live world loop state completely, then load slot_1
            wl.ResetToDefaults();
            Require(wl.DayIndex == 1 && wl.CurrentWeather == WorldWeatherType.Sunny && wl.ActiveEvent == WorldEventType.None && wl.TechTree.UnlockedCount == 0,
                "重置状态失败");

            Require(town.Load("slot_1"), "S8 读档失败");
            Require(wl.DayIndex == 4 && Mathf.Abs(wl.NormalizedTimeOfDay - 0.81f) < 0.01f &&
                    wl.CurrentWeather == WorldWeatherType.SunShower && wl.ActiveEvent == WorldEventType.RainbowHarvestFestival &&
                    wl.RandomEvents.HasActiveRainbow && wl.IsTechUnlocked(TownTechId.PavedRoadBoost) &&
                    wl.IsTechUnlocked(TownTechId.HandcartHaul) && wl.IsTechUnlocked(TownTechId.WakeupMegaphone) &&
                    !wl.IsTechUnlocked(TownTechId.SmartAutoSchedule),
                "S8 读档未精准还原昼夜/天气/事件/科技状态");

            // Legacy S7 v1 save backward compatibility test (P1-01: even if an unhashed worldLoopStateJson is injected, v1 ignores it!)
            var legacy = JsonUtility.FromJson<TownSaveEnvelope>(JsonUtility.ToJson(savedEnv));
            legacy.saveVersion = 1;
            legacy.slotKey = "slot_2";
            legacy.slotLabel = "旧版 S7 存档";
            legacy.worldLoopStateJson = null;
            legacy.payloadHash = TownSaveStorage.ComputePayloadHash(legacy);
            legacy.worldLoopStateJson = savedEnv.worldLoopStateJson; // injected unhashed string must be ignored on v1
            string legacyPath = Path.Combine(town.Storage.SaveDirectory, "slot_2.json");
            File.WriteAllText(legacyPath, JsonUtility.ToJson(legacy, true), new UTF8Encoding(false));

            Require(town.Load("slot_2") && wl.DayIndex == 1 && wl.CurrentWeather == WorldWeatherType.Sunny &&
                    wl.ActiveEvent == WorldEventType.None && wl.TechTree.UnlockedCount == 0,
                "旧版 S7 v1 存档向后兼容加载失败或误消费了未校验的 worldLoopStateJson");

            // P0-02: Save & Load during active MysteriousVisitor must NOT duplicate visitor into residents!
            int residentCountBeforeVisitorSave = town.Tuanzis.Count;
            wl.TriggerEvent(WorldEventType.MysteriousVisitor, announce: false);
            Require(town.Save("slot_3"), "神秘访客期间存档失败");
            Require(town.Load("slot_3") && town.Tuanzis.Count == residentCountBeforeVisitorSave && wl.RandomEvents.HasActiveVisitor,
                $"神秘访客存档还原异常：居民数 {town.Tuanzis.Count}（预期 {residentCountBeforeVisitorSave}），访客存在={wl.RandomEvents.HasActiveVisitor}");

            // P1-02: Save & repeated Load during LostCaravan must preserve exact order without extending remaining time!
            wl.TriggerEvent(WorldEventType.LostCaravan, announce: false);
            wl.StepSimulation(25f);
            town.Economy.StepSimulation(25f);
            var ordersBeforeSave = new List<CaravanOrderEntry>();
            town.Economy.GetCaravanOrders(ordersBeforeSave);
            float remainBeforeSave = ordersBeforeSave.First(o => o.orderId == RandomEventController.LostCaravanOrderId).remainingSeconds;
            Require(town.Save("slot_3"), "迷路商队存档失败");
            Require(town.Load("slot_3") && town.Load("slot_3"), "迷路商队重复读档失败");
            var ordersAfterLoad = new List<CaravanOrderEntry>();
            town.Economy.GetCaravanOrders(ordersAfterLoad);
            var restoredOrder = ordersAfterLoad.FirstOrDefault(o => o.orderId == RandomEventController.LostCaravanOrderId);
            Require(restoredOrder != null && Mathf.Abs(restoredOrder.remainingSeconds - remainBeforeSave) < 0.05f,
                $"迷路商队重复读档修改了订单剩余时间 ({remainBeforeSave:F2} -> {restoredOrder?.remainingSeconds:F2})");

            // P0-01: Mid-load failure rollback must preserve current town completely intact!
            // Corrupt worldLoopStateJson with an invalid enum/dayIndex (with valid SHA-256 hash) so load mutates
            // grid + population + economy first, then fails at worldLoop.RestoreStateJson and rolls everything back.
            int bldBeforeBadLoad = town.GridBuilding.BuildingCount;
            int popBeforeBadLoad = town.Tuanzis.Count;
            int dayBeforeBadLoad = wl.DayIndex;
            var brokenEnv = JsonUtility.FromJson<TownSaveEnvelope>(JsonUtility.ToJson(savedEnv));
            brokenEnv.slotKey = "quicksave";
            brokenEnv.worldLoopStateJson = "{\"dayIndex\":-1,\"currentWeather\":999,\"activeEvent\":0}";
            brokenEnv.payloadHash = TownSaveStorage.ComputePayloadHash(brokenEnv);
            File.WriteAllText(Path.Combine(town.Storage.SaveDirectory, "quicksave.json"), JsonUtility.ToJson(brokenEnv, true), new UTF8Encoding(false));
            bool badLoadOk = town.Load("quicksave");
            var ordersAfterRollback = new List<CaravanOrderEntry>();
            town.Economy.GetCaravanOrders(ordersAfterRollback);
            bool hasCaravanAfterRollback = ordersAfterRollback.Any(o => o.orderId == RandomEventController.LostCaravanOrderId);
            Require(!badLoadOk && town.GridBuilding.BuildingCount == bldBeforeBadLoad &&
                    town.Tuanzis.Count == popBeforeBadLoad && wl.DayIndex == dayBeforeBadLoad &&
                    wl.ActiveEvent == WorldEventType.LostCaravan && hasCaravanAfterRollback,
                $"读档中途失败未能回滚恢复原城镇状态 (loadOk={badLoadOk}, bld={town.GridBuilding.BuildingCount}/{bldBeforeBadLoad}, pop={town.Tuanzis.Count}/{popBeforeBadLoad}, day={wl.DayIndex}/{dayBeforeBadLoad}, ev={wl.ActiveEvent}, caravan={hasCaravanAfterRollback})");

            return "v2 JSON 精准还原昼夜/天气/事件/科技，SHA-256 拦截篡改，读档失败完整回滚原城镇，访客存档零重复，迷路商队重复读档幂等，S7 v1 旧存档零报错兼容。";
        }

        // -------------------------------------------------------------------
        // 10: Town_S8 Clean Player HUD + PointerOverUIChecker + GraphicRaycaster
        // -------------------------------------------------------------------

        private static string VerifyTownS8Hud(string temp)
        {
            var town = OpenTown<TownS8Controller>(S8SandboxSetup.TownScenePath, Path.Combine(temp, "Hud"));
            var hud = town.Hud;
            var worldHud = town.WorldHud;
            var cam = town.CameraController.ControlledCamera;
            var raycaster = hud.Canvas.GetComponent<GraphicRaycaster>();
            var eventSystem = Object.FindObjectOfType<EventSystem>();

            Require(raycaster != null && eventSystem != null, "Canvas 缺少 GraphicRaycaster 或 EventSystem");
            Require(worldHud.SandboxConsole == null, "正式 Town_S8 玩家 HUD 不应显示测试台");
            Require(hud.DebugOverlayRect != null && !hud.DebugOverlayRect.gameObject.activeSelf, "DevDebugOverlay 默认必须隐藏");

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

                AssertUiHit(CenterOf(worldHud.WorldStatusPill), true, "世界状态胶囊");
                worldHud.SetTechPanelOpen(true);
                Canvas.ForceUpdateCanvases();
                cam.Render();
                Vector2 techPt = CenterOf(worldHud.TechPanel);
                AssertUiHit(techPt, true, "研究院科技面板");
                worldHud.SetTechPanelOpen(false);
                Canvas.ForceUpdateCanvases();
                cam.Render();
                AssertUiHit(techPt, false, "关闭科技面板后空地");
            });

            return "Town_S8 玩家 HUD 清爽无测试台、DevDebugOverlay 默认隐藏，世界状态胶囊与研究院科技面板经 GraphicRaycaster 与 PointerOverUIChecker 零穿透。";
        }

        // -------------------------------------------------------------------
        // 11: 100 Tuanzi + WorldLoop URP Stress Test
        // -------------------------------------------------------------------

        private static string VerifyStress100(string temp, Action<int, UnityEngine.Camera> shot)
        {
            var town = OpenTown<TownS8Controller>(S8SandboxSetup.TownScenePath, Path.Combine(temp, "Stress100"));
            var wl = town.WorldLoop;
            wl.SetTimeOfDay(0.68f, 1); // Golden dusk with warm streetlamps turning on
            wl.SetWeather(WorldWeatherType.SunShower, announce: false);

            var prefab = S7SandboxSetup.Asset<GameObject>(S5SandboxSetup.S5PrefabPath);
            var parent = new GameObject("Stress100Root").transform;
            int spawned = 0;
            for (int r = 0; r < 10 && town.Tuanzis.Count < 100; r++)
            {
                for (int c = 0; c < 10 && town.Tuanzis.Count < 100; c++)
                {
                    var desired = new Vector3(-20f + c * 4.4f, 0f, -20f + r * 4.4f);
                    if (!TuanziAIController.TryFindNearestWalkablePosition(desired, town.GridBuilding.CurrentWorldMin, town.GridBuilding.CurrentWorldMax, out var pos))
                        pos = new Vector3(-10f + c * 2f, 0f, -10f + r * 2f);
                    var go = Object.Instantiate(prefab, pos, Quaternion.Euler(0f, (r * 37 + c * 23) % 360, 0f), parent);
                    var ai = go.GetComponent<TuanziAIController>();
                    ai.EnsureInitialized(town.Workforce.ProfessionCatalog, town.Workforce.NeedsConfig, town.Workforce);
                    ai.VisualFacade.ConfigureAppearance($"团{town.Tuanzis.Count}", TuanziExpressionController.TuanziExpression.Happy,
                        (TuanziExpressionController.CandyTintPreset)((r + c) % 6));
                    ai.SetProfession((TuanziProfessionId)((r + c) % 15), null, false);
                    spawned++;
                }
            }
            wl.Weather.SyncLotusUmbrellas();
            Require(town.Tuanzis.Count >= 100 && wl.Weather.ActiveUmbrellaCount >= 100,
                $"100 团子压力场景数量异常: tuanzis={town.Tuanzis.Count}, umbrellas={wl.Weather.ActiveUmbrellaCount}");

            Frame(town, new Vector3(0f, 0f, -2f), 1.0f, -8f);
            var cam = town.CameraController.ControlledCamera;
            double fps = 0;
            WithRenderTarget(cam, _ =>
            {
                // Warmup 6 frames
                for (int i = 0; i < 6; i++)
                {
                    wl.StepSimulation(0.033f);
                    cam.Render();
                }

                const int frames = 36;
                var sw = Stopwatch.StartNew();
                for (int i = 0; i < frames; i++)
                {
                    for (int wIdx = 0; wIdx < town.Tuanzis.Count; wIdx++) town.Tuanzis[wIdx]?.StepSimulation(0.016f);
                    wl.StepSimulation(0.016f);
                    town.Economy.StepSimulation(0.016f);
                    cam.Render();
                }
                sw.Stop();
                fps = frames / Math.Max(0.001, sw.Elapsed.TotalSeconds);
            });

            shot(5, cam);
            Require(fps >= 60.0, $"100 团子世界循环帧率不足 60 FPS: {fps:F1} FPS");
            return $"{town.Tuanzis.Count} 只团子（含 {wl.Weather.ActiveUmbrellaCount} 把荷叶伞 + 黄昏路灯 + URP SSAO/Bloom）实机 1280×720 压力渲染 {fps:F1} FPS（≥ 60 FPS）。";
        }

        // -------------------------------------------------------------------
        // Helpers
        // -------------------------------------------------------------------

        private static T OpenTown<T>(string scenePath, string tempSaveDir) where T : TownS8Controller
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var town = Object.FindObjectOfType<T>();
            Require(town != null, $"{scenePath} 缺少 {typeof(T).Name}");
            town.Initialize(new TownSaveStorage(tempSaveDir));
            return town;
        }

        private static void StepBuildingUntilProduced(TownS8Controller town, ITownBuilding building, Func<bool> done)
        {
            var workers = new List<ITownWorkerInfo>();
            town.Workforce.GetWorkersAtBuilding(building, workers);
            if (workers.Count == 0)
            {
                town.Assign(building);
                town.Workforce.GetWorkersAtBuilding(building, workers);
            }
            var dz = town.Workforce.GetDropZoneForBuilding(building);
            foreach (var info in workers)
            {
                if (info is TuanziAIController ai)
                {
                    ai.CheerUpAndRestoreNeeds();
                    ai.transform.position = dz != null ? dz.ReserveOrGetWorkSlotWorldPosition(ai.GetInstanceID()) : building.EntranceWorldPosition;
                    ai.StepSimulation(0.05f);
                }
            }
            for (int i = 0; i < 160 && !done(); i++)
            {
                foreach (var t in town.Tuanzis) t.StepSimulation(0.2f);
                town.Economy.StepSimulation(0.2f);
                town.WorldLoop.StepSimulation(0.2f);
            }
            Require(done(), $"建筑 {building.BuildingId} 未在预期时间内完成产出周期");
        }

        private static void Frame(TownS8Controller town, Vector3 pivot, float zoom, float yaw)
        {
            town.CameraController.SetTargetPivot(pivot);
            town.CameraController.SetZoomNormalized(zoom);
            town.CameraController.SetYawDegrees(yaw);
            town.CameraController.SnapImmediate();
        }

        private static void WithRenderTarget(UnityEngine.Camera camera, Action<RenderTexture> action)
        {
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            try
            {
                rt.Create();
                camera.targetTexture = rt;
                RenderTexture.active = rt;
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

        private static void Capture(UnityEngine.Camera camera, string filePath)
        {
            WithRenderTarget(camera, rt =>
            {
                Canvas.ForceUpdateCanvases();
                camera.Render();
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                try
                {
                    tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                    tex.Apply();
                    File.WriteAllBytes(filePath, tex.EncodeToPNG());
                }
                finally { Object.DestroyImmediate(tex); }
            });
        }

        private static string VerifyShots(string output, HashSet<string> generated)
        {
            Require(generated.Count == Shots.Length, $"截图数量不足：{generated.Count}/{Shots.Length}");
            foreach (string shot in Shots)
            {
                string path = Path.Combine(output, shot);
                Require(File.Exists(path), $"缺少截图 {shot}");
                var tex = new Texture2D(2, 2);
                try
                {
                    Require(tex.LoadImage(File.ReadAllBytes(path)) && tex.width == 1280 && tex.height == 720, $"{shot} 尺寸不是 1280×720");
                    var pixels = tex.GetPixels32();
                    double mean = 0;
                    for (int i = 0; i < pixels.Length; i += 16)
                    {
                        var c = pixels[i];
                        mean += (c.r + c.g + c.b) / 3.0;
                    }
                    mean /= (pixels.Length / 16.0);
                    Require(mean > 15.0 && mean < 248.0, $"{shot} 画面异常全黑或全白 (mean={mean:F1})");
                }
                finally { Object.DestroyImmediate(tex); }
            }
            return $"{Shots.Length} 张 1280×720 URP 实机截图全部落盘且像素有效。";
        }

        private static AssemblyDefinition ReadAssembly(string folder, string name) =>
            JsonUtility.FromJson<AssemblyDefinition>(
                File.ReadAllText(Path.Combine(Application.dataPath, "_Project", "Scripts", folder, name + ".asmdef")));

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
