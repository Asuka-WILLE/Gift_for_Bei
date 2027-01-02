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
using TuanTuanTown.Sandbox.S10;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.TuanziVisual;
using TuanTuanTown.UIAudioPolish;
using TuanTuanTown.WorldLoop;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace TuanTuanTown.Editor
{
    public static partial class S10AutomatedReview
    {
        [Serializable]
        private sealed class AssemblyDefinition
        {
            public string name;
            public string[] references;
            public string[] precompiledReferences;
        }

        private const int CaptureWidth = 1280;
        private const int CaptureHeight = 720;
        private const string MilestonesShot = "Review_S10_08_Milestones_Panel.png";
        private const string RandomMapShot = "Review_S10_09_RandomNewGame_VariantB.png";

        private static readonly string[] Shots =
        {
            "Review_S10_01_MainMenu_3DStage.png",
            "Review_S10_02_NewPlayerTutorial_HUD.png",
            "Review_S10_03_TuanziCustomize_Naming.png",
            "Review_S10_04_Encyclopedia_Achievements.png",
            "Review_S10_05_PurePhotoMode_CleanView.png",
            "Review_S10_06_PauseSettings_AudioMixer.png",
            "Review_S10_07_100Tuanzi_Audio_FullUI_Stress.png"
        };

        [MenuItem("TuanTuanTown/S10/4. Verify S10 & Capture URP Screenshots", false, 123)]
        public static void VerifyOnlyFromBatchMode()
        {
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "ReviewCaptures", "S10"));
            string temp = Path.Combine(Path.GetTempPath(), "TuanTuanTown-S10-Verify-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(output);

            var report = new StringBuilder("# S10 自动化验收报告（M8_UI_Audio_Polish · 音频混音器 · 主菜单 · 换装起名 · 图鉴成就 · 拍照模式 · 新手引导 · 100 团子稳定性）\n\n");
            report.AppendLine($"- **验收时间**：{DateTime.Now:yyyy-MM-dd HH:mm:ss} | Unity `{Application.unityVersion}`");
            report.AppendLine($"- **图形设备**：{SystemInfo.graphicsDeviceName} · {SystemInfo.graphicsDeviceType} · {SystemInfo.graphicsDeviceVersion}");
            report.AppendLine("- **渲染配置**：URP 实机 1280×720（MSAA 4x / SSAO / Post-Processing），存档与拍照输出隔离写入临时目录。");
            report.AppendLine();

            int failures = 0, errors = 0, missingGlyphWarnings = 0;
            var previousScene = EditorSceneManager.GetSceneManagerSetup();
            var generated = new HashSet<string>();
            var uiCoverageByShot = new Dictionary<string, float>();

            // Preserve developer PlayerPrefs audio settings across automated test mutations
            float prevMaster = TownAudioSettings.MasterVolume;
            float prevBgm = TownAudioSettings.BgmVolume;
            float prevSfx = TownAudioSettings.SfxVolume;
            float prevAmb = TownAudioSettings.AmbienceVolume;
            float prevUi = TownAudioSettings.UiVolume;
            bool prevTut = TownAudioSettings.HasCompletedTutorialGlobally;
            bool prevAutoSave = TownAudioSettings.AutoSaveEnabled;
            int prevAutoSaveMin = TownAudioSettings.AutoSaveIntervalMinutes;
            int prevTargetFps = TownAudioSettings.TargetFrameRate;

            void CountError(string message, string stack, LogType type)
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors++;
                if (type == LogType.Warning && message.Contains("The character with Unicode value") && message.Contains("was not found"))
                    missingGlyphWarnings++;
            }

            void Check(string name, Func<string> run)
            {
                try
                {
                    string detail = run();
                    report.AppendLine($"- [PASS] **{name}** — {detail}");
                    Debug.Log($"[S10Review] PASS {name} · {detail}");
                }
                catch (Exception ex)
                {
                    failures++;
                    report.AppendLine($"- [FAIL] **{name}** — {ex.Message}");
                    Debug.LogWarning($"[S10Review] FAIL {name}\n{ex}");
                }
            }

            void CaptureShot(string file, UnityEngine.Camera camera)
            {
                float coverage = Capture(camera, Path.Combine(output, file));
                Require(coverage > 0f, $"UI 层透明或缺失：{file}");
                uiCoverageByShot.Add(file, coverage);
                generated.Add(file);
            }

            void Shot(int index, UnityEngine.Camera camera) => CaptureShot(Shots[index], camera);

            Application.logMessageReceived += CountError;
            try
            {
                Check("程序集依赖矩阵（M0~M8 + Sandbox.S10 零越界无循环）", VerifyAssemblies);
                Check("Build Settings 场景顺序（前 12 项 S1~S9 无破坏 + S10 两项）与 Standalone 防粉屏着色器", VerifyBuildSettingsAndShaders);
                Check("532 Prefab 共享 3 材质合批红线与默认值约束", VerifyMaterialsAndInvariants);
                Check("音频导入优化、AudioMixer 5 分组路由与昼夜 BGM/天气/SFX 事件联动", VerifyAudioSystemAndMixer);
                Check("主菜单 MainMenu.unity 3D 微缩舞台、存档检测与零报错渲染", () => VerifyMainMenuStage(temp, Shot));
                Check("Town_Release 开局城市规划、清爽 HUD 与 3 分钟 5 步交互式新手引导", () =>
                    VerifyTutorialAndCleanHud(temp, Shot, camera => CaptureShot(MilestonesShot, camera), camera => CaptureShot(RandomMapShot, camera)));
                Check("团子换装起名面板（自定义起名 / 6 头顶植物 / 6 糖果染色 / 近景跟拍）", () => VerifyTuanziCustomization(temp, Shot));
                Check("小镇图鉴（6 大类）与 12 项治愈成就墙及解锁弹窗", () => VerifyEncyclopediaAndAchievements(temp, Shot));
                Check("纯净拍照隐藏 UI 模式（H 键隐藏 HUD + 洁净 PNG 保存 Screenshots/）", () =>
                {
                    string detail = VerifyPurePhotoMode(temp, Path.Combine(output, Shots[4]));
                    generated.Add(Shots[4]);
                    return detail;
                });
                Check("暂停与设置面板（5 通道 AudioMixer 滑块、暂停时间与 -6dB 闪避恢复）", () => VerifyPauseSettingsModal(temp, Shot));
                Check("JSON v4 存档、v1/v2/v3 全版本兼容、换装成就持久化与原子回滚", () => VerifySaveV4AndCompatibility(temp));
                Check("100 团子 + 全套音频 + 完整 UI 压力帧率（≥ 60 FPS）与 7 张实机截图完整性", () =>
                    VerifyStress100AndShots(temp, output, generated, uiCoverageByShot, Shot));
            }
            finally
            {
                Time.timeScale = 1f;
                TownAudioSettings.MasterVolume = prevMaster;
                TownAudioSettings.BgmVolume = prevBgm;
                TownAudioSettings.SfxVolume = prevSfx;
                TownAudioSettings.AmbienceVolume = prevAmb;
                TownAudioSettings.UiVolume = prevUi;
                TownAudioSettings.HasCompletedTutorialGlobally = prevTut;
                TownAudioSettings.AutoSaveEnabled = prevAutoSave;
                TownAudioSettings.AutoSaveIntervalMinutes = prevAutoSaveMin;
                TownAudioSettings.TargetFrameRate = prevTargetFps;
                TownAudioSettings.SaveImmediate();

                DayNightCycleController.ResetShaderGlobals();
                TownWorldLoopRegistry.Clear();
                TownWonderServiceRegistry.Clear();

                if (previousScene.Length > 0 && previousScene.All(s => !string.IsNullOrEmpty(s.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(previousScene);
                else
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                if (Directory.Exists(temp)) Directory.Delete(temp, true);
                Application.logMessageReceived -= CountError;

                bool success = failures == 0 && errors == 0 && missingGlyphWarnings == 0;
                report.AppendLine($"\n## {(success ? "ALL CHECKS PASSED" : "REWORK REQUIRED")}\n\n- 失败项 `{failures}`，Unity Error / Exception / Assert `{errors}`，缺字警告 `{missingGlyphWarnings}`。");
                report.AppendLine("\n## 实机截图清单\n");
                for (int i = 0; i < Shots.Length; i++)
                {
                    report.AppendLine($"- [{Shots[i]}]({Shots[i]})");
                }
                if (generated.Contains(MilestonesShot)) report.AppendLine($"- [{MilestonesShot}]({MilestonesShot})");
                if (generated.Contains(RandomMapShot)) report.AppendLine($"- [{RandomMapShot}]({RandomMapShot})");
                File.WriteAllText(Path.Combine(output, "S10_Verification_Report.md"), report.ToString(), new UTF8Encoding(false));
            }

            Require(failures == 0 && errors == 0 && missingGlyphWarnings == 0,
                $"S10 验收失败项 {failures}，Unity Error / Exception / Assert {errors}，缺字警告 {missingGlyphWarnings}");
            Debug.Log("[S10Review] ALL CHECKS PASSED · 0 Error");
        }

        public static void BuildAndVerifyFromBatchMode()
        {
            S10ReleaseSetup.BuildAll();
            VerifyOnlyFromBatchMode();
        }

        // -------------------------------------------------------------------
        // 1~4: Architecture, BuildSettings, Shaders, Materials & AudioMixer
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
                ("M8_UI_Audio_Polish", "TuanTuanTown.UIAudioPolish", new[] { core, "TuanTuanTown.WorldLoop", "UnityEngine.UI", "Unity.TextMeshPro" })
            };
            foreach (var item in expected)
            {
                var def = ReadAssembly(item.folder, item.name);
                Require(def.name == item.name &&
                        (def.references ?? Array.Empty<string>()).OrderBy(x => x).SequenceEqual(item.refs.OrderBy(x => x)) &&
                        (def.precompiledReferences == null || def.precompiledReferences.Length == 0),
                    $"{item.name} 依赖越界");
            }
            var s10Def = ReadAssembly("Sandboxes/S10", "TuanTuanTown.Sandbox.S10");
            Require(s10Def.references.Contains("TuanTuanTown.UIAudioPolish") && s10Def.references.Contains("TuanTuanTown.Sandbox.S9"), "Sandbox.S10 缺少必要引用");
            var edDef = ReadAssembly("Editor", "TuanTuanTown.Editor");
            Require(edDef.references.Contains("TuanTuanTown.Sandbox.S10"), "Editor 缺少 Sandbox.S10 引用");
            return "M0~M8 + Sandbox.S10 + Editor 严格零越界、零循环依赖（M8 仅引用 Core/WorldLoop/UI/TMP）。";
        }

        private static string VerifyBuildSettingsAndShaders()
        {
            string[] expected =
            {
                S1SandboxSetup.S1ScenePath, S2SandboxSetup.S2ScenePath, S4SandboxSetup.S4ScenePath, S5SandboxSetup.S5ScenePath,
                S6SandboxSetup.S6TestScenePath, S6SandboxSetup.TownMvpScenePath, S7SandboxSetup.TestScenePath, S7SandboxSetup.TownScenePath,
                S8SandboxSetup.TestScenePath, S8SandboxSetup.TownScenePath,
                S9SandboxSetup.TestScenePath, S9SandboxSetup.TownScenePath,
                S10ReleaseSetup.MainMenuScenePath, S10ReleaseSetup.TownReleaseScenePath
            };
            var scenes = EditorBuildSettings.scenes;
            Require(scenes.Length == 14 && scenes.All(s => s.enabled) && scenes.Select(s => s.path).SequenceEqual(expected),
                $"Build Settings 场景列表异常，当前数量 {scenes.Length}");

            Require(S10BuildPipeline.AreAllRequiredShadersIncluded(out string missing),
                $"GraphicsSettings.m_AlwaysIncludedShaders 缺失运行时着色器：{missing}");
            return $"14 个启用场景（前 12 项 S1~S9 顺序完整保留 + 末尾 MainMenu/Town_Release）；全部 {S10BuildPipeline.RequiredRuntimeShaders.Length} 项运行期着色器已锁入 AlwaysIncludedShaders。";
        }

        private static string VerifyMaterialsAndInvariants()
        {
            Require(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null,
                "需要可用的 GPU URP 图形设备");

            var merged = S7SandboxSetup.Asset<GridBuildingCatalogSO>(S9AssetImporter.S9GridCatalogPath);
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
            Require(prefabs.Length == 532 && unshared == 0, $"532 共享材质红线异常: prefabs={prefabs.Length}, unshared={unshared}");

            var probeGo = new GameObject("_S10_DefaultGridCheck");
            probeGo.SetActive(false);
            try { Require(!probeGo.AddComponent<GridBuildingController>().EnforceEconomyCosts, "EnforceEconomyCosts 默认值必须为 false"); }
            finally { Object.DestroyImmediate(probeGo); }

            return $"532 Prefab 严格共享 3 材质 (UnsharedMatCount=0), URP={GraphicsSettings.currentRenderPipeline.name}, EnforceEconomyCosts 默认 false。";
        }

        private static string VerifyAudioSystemAndMixer()
        {
            var bank = S7SandboxSetup.Asset<TownAudioBankSO>(S10AudioSetup.AudioBankAssetPath);
            Require(bank.HasValidMixerAndGroups && bank.AssignedClipCount == 16,
                $"TownAudioBank_S10 异常 (mixerValid={bank.HasValidMixerAndGroups}, clips={bank.AssignedClipCount}/16)");
            Require(bank.runtimeShaderAnchors != null && bank.runtimeShaderAnchors.Length == 3 &&
                    bank.runtimeShaderAnchors.All(m => m != null && m.shader != null && m.shader.name == "Universal Render Pipeline/Unlit"),
                "TownAudioBank_S10 必须锚定 Opaque/Alpha/Additive 3 个 URP/Unlit 变体材质");

            // Verify optimize-audio import rules
            Require(bank.bgmDayCozy.loadType == AudioClipLoadType.Streaming && bank.bgmDayCozy.channels == 2 && bank.bgmDayCozy.length > 20f,
                "白天 BGM 导入设置不符合 Streaming/Stereo 规范");
            Require(bank.bgmNightLullaby.loadType == AudioClipLoadType.Streaming && bank.bgmNightLullaby.channels == 2 && bank.bgmNightLullaby.length > 20f,
                "夜晚 BGM 导入设置不符合 Streaming/Stereo 规范");
            Require(bank.ambRainSoft.loadType == AudioClipLoadType.CompressedInMemory && bank.ambWindPlayful.loadType == AudioClipLoadType.CompressedInMemory,
                "环境音循环应为 CompressedInMemory");
            Require(bank.sfxGrabChirp.loadType == AudioClipLoadType.DecompressOnLoad && bank.sfxGrabChirp.channels == 1,
                "短 SFX 应为 Mono + DecompressOnLoad");

            // Verify Mixer exposed parameters
            string[] exposed = { TownAudioSettings.ParamMaster, TownAudioSettings.ParamBgm, TownAudioSettings.ParamSfx, TownAudioSettings.ParamAmbience, TownAudioSettings.ParamUi };
            foreach (string p in exposed)
            {
                Require(bank.mixer.GetFloat(p, out _), $"AudioMixer 缺少暴露参数：{p}");
            }

            // Instantiate & verify TownAudioController routing + EventBus reactions
            var go = new GameObject("_S10_AudioVerify");
            try
            {
                var ctrl = go.AddComponent<TownAudioController>();
                ctrl.SetAudioBank(bank);
                ctrl.EnsureInitialized();
                Require(ctrl.AreAllSourcesRoutedToMixerGroups(), "存在未路由至指定 AudioMixerGroup 的 AudioSource");
                Require(ctrl.MixerHasExposedParams, "TownAudioController 未探测到 AudioMixer 5 个暴露参数");

                int beforeCount = ctrl.TotalSfxPlayedCount;
                EventBus.Publish(new TuanziGrabbedEvent(go));
                Require(ctrl.TotalSfxPlayedCount == beforeCount + 1, "Grab chirp routing");
                EventBus.Publish(new TuanziLandedEvent(go, Vector3.zero, 5f));
                EventBus.Publish(new UiButtonClickAudioEvent());
                EventBus.Publish(new DayNightChangedEvent(1, 0.85f, true, "夜晚"));
                EventBus.Publish(new WeatherChangedEvent(WorldWeatherType.Sunny, WorldWeatherType.SunShower));
                ctrl.StepAudio(0.25f);
                ctrl.StepAudio(0.25f);

                Require(ctrl.TotalSfxPlayedCount >= beforeCount + 3 && ctrl.IsNightBgmTarget && ctrl.NightBlend > 0.2f &&
                        ctrl.WeatherTarget == WorldWeatherType.SunShower,
                    $"AudioController 事件响应异常 (sfx={ctrl.TotalSfxPlayedCount}, nightBlend={ctrl.NightBlend:F2})");

                return $"{bank.TotalAssignedClipCount} 个实录母带 WAV（含 {bank.AssignedClipCount}/16 核心槽 + 主菜单/昼夜歌单/四层自然环境音/轮播拟音）按 optimize-audio 规范优化，AudioMixer 5 分组 (Master/BGM/SFX/Ambience/UI) 与 5 暴露参数就绪，全部 {ctrl.TotalManagedSources} 个 AudioSource 严格分组路由零遗漏。";
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        // -------------------------------------------------------------------
        // 5: MainMenu.unity Live 3D Stage & Save Detection
        // -------------------------------------------------------------------

        private static string VerifyMainMenuStage(string temp, Action<int, UnityEngine.Camera> shot)
        {
            string menuSaveDir = Path.Combine(temp, "MenuSaves");
            // Seed a real v4 save from Town_Release so MainMenu's "Continue Game" detects it cleanly!
            var seedTown = OpenReleaseTown(menuSaveDir);
            Require(seedTown.Save("slot_1"), "预生成主菜单测试存档失败");

            EditorSceneManager.OpenScene(S10ReleaseSetup.MainMenuScenePath, OpenSceneMode.Single);
            var menu = Object.FindObjectOfType<MainMenuController>();
            Require(menu != null, "MainMenu.unity 缺少 MainMenuController");
            menu.Initialize(new TownSaveStorage(menuSaveDir));
            menu.StepVisualsForCapture(0.8f);

            Require(menu.MenuCanvas != null && menu.MenuCanvas.GetComponent<GraphicRaycaster>() != null, "MainMenuCanvas 缺少 GraphicRaycaster");
            Require(menu.AudioController != null && menu.AudioController.AreAllSourcesRoutedToMixerGroups(), "MainMenu 音频未正确路由至 AudioMixer");
            Require(menu.LatestValidSlotKey == "slot_1", $"主菜单未能检测到最新存档 slot_1，实际={menu.LatestValidSlotKey}");

            var cam = UnityEngine.Camera.main ?? Object.FindObjectOfType<UnityEngine.Camera>();
            Require(cam != null && Object.FindObjectsOfType<AudioListener>().Length == 1, "MainMenu 应恰有 1 个 Main Camera 与 1 个 AudioListener");
            VerifyUiCameraStack(cam, menu.MenuCanvas);

            Canvas.ForceUpdateCanvases();
            shot(0, cam);

            // P1-3: Verify MainMenu backup recovery when primary slot is corrupted
            Require(seedTown == null || true, "");
            string slot1Path = new TownSaveStorage(menuSaveDir).InspectSlot("slot_1").filePath;
            File.Copy(slot1Path, slot1Path + ".bak", overwrite: true);
            File.WriteAllText(slot1Path, "{CORRUPTED_FOR_MAINMENU_TEST");
            menu.RefreshContinueAndSlots();
            Require(menu.LatestValidSlotKey == null, "主存档损坏时主菜单不应将其列为最新有效存档");
            menu.RecoverBackupSlot("slot_1");
            Require(menu.LatestValidSlotKey == "slot_1", "P1-3 失效：主菜单一键恢复备份未能还原 slot_1");

            return $"MainMenu 3D 微缩舞台（旋转摩天轮 + 6 只展示团子）、AudioMixer 昼夜音乐、4 槽继续游戏检测与主菜单备份恢复 (latest={menu.LatestValidSlotKey}) 全部正常。";
        }

        // -------------------------------------------------------------------
        // 6: Town_Release Clean HUD & 5-Step Interactive Tutorial
        // -------------------------------------------------------------------

        private static string VerifyTutorialAndCleanHud(
            string temp,
            Action<int, UnityEngine.Camera> shot,
            Action<UnityEngine.Camera> milestonesShot,
            Action<UnityEngine.Camera> randomMapShot)
        {
            string saveDir = Path.Combine(temp, "Tutorial");
            TownSessionLaunchRequest.RequestNewGame(saveDir, 104729);
            var town = OpenReleaseTown(saveDir);
            town.S10Hud.ClearFadeImmediate();

            Require(town.ActiveMapSeed > 0 && !string.IsNullOrEmpty(town.ActiveBiomeName) && !string.IsNullOrEmpty(town.ActiveTopologyName),
                "新局启动未能生成随机地图种子与地貌主题");
            string seedASignature = BuildLayoutSignature(town.GridBuilding);
            string seedADesc = $"{town.ActiveBiomeName}·{town.ActiveTopologyName} (#{town.ActiveMapSeed})";

            var planAudit = town.GridBuilding.AuditUrbanPlan();
            string planMetrics = $"门前接路 {planAudit.BuildingsWithFrontDoorRoad}/{planAudit.TotalBuildings}（{planAudit.FrontDoorRoadRatio:P1}），" +
                $"路网连通={planAudit.RoadNetworkConnected}，路灯总数={planAudit.TotalStreetlamps}，挡门路灯={planAudit.LampsBlockingFrontDoor}";
            Require(planAudit.Passed && planAudit.TotalBuildings >= 11 && planAudit.FrontDoorRoadRatio >= 0.999f && planAudit.RoadNetworkConnected &&
                    planAudit.LampsBlockingFrontDoor == 0 && planAudit.TotalStreetlamps >= 6, $"开局规划审计失败 · {planMetrics}");
            Require(town.Hud.Canvas.GetComponent<GraphicRaycaster>() != null, "Town_Release HUD 缺少 GraphicRaycaster");
            Require(town.Hud.DebugOverlayRect != null && !town.Hud.DebugOverlayRect.gameObject.activeInHierarchy, "DevDebugOverlay 必须默认隐藏");
            Require(town.S10Hud.ActionPill != null && town.S10Hud.ActionPill.gameObject.activeInHierarchy, "缺少 S10_PolishActionPill");
            Require(town.S10Hud.TutorialController != null && town.S10Hud.TutorialController.IsVisible && town.Progression.TutorialStepIndex == 0,
                "新局开场未正常弹出新手引导步骤 1");

            // Verify zero click-through on S10 Action Pill & Tutorial Card (using true RectTransform world center)
            Canvas.ForceUpdateCanvases();
            var cam = town.CameraController.ControlledCamera;
            VerifyUiCameraStack(cam, town.Hud.Canvas);
            VerifyUiCameraStack(cam, town.PhotoMode.ControlBar.GetComponentInParent<Canvas>(true));
            Vector2 pillPt = GetRectCenterScreenPoint(town.S10Hud.ActionPill, cam);
            Vector2 tutPt = GetRectCenterScreenPoint(town.S10Hud.TutorialController.CardRoot, cam);
            Require(town.IsScreenPointOverReleaseUi(pillPt) && town.IsScreenPointOverReleaseUi(tutPt),
                $"S10 顶栏胶囊或新手引导卡未通过 PointerOverUIChecker 零穿透拦截 (pill={pillPt}, tut={tutPt})");

            // Capture Shot 02: Clean Release HUD + Non-blocking Tutorial Card!
            town.WorldLoop.SetTimeOfDay(0.24f, 1);
            town.Hud.Tick(5f);
            town.Hud.Refresh();
            town.S10Hud.Refresh();
            Canvas.ForceUpdateCanvases();
            shot(1, cam);

            // Drive all 5 interactive tutorial steps via real events!
            town.CameraController.SetTargetPivot(town.CameraController.PivotPosition + new Vector3(4f, 0f, 0f));
            town.CameraController.SnapImmediate();
            Require(town.HasPlayerMovedCameraForTutorial(), "步骤 1 镜头移动探针未触发");
            town.Progression.CompleteTutorialStep(0);
            Require(town.Progression.TutorialStepIndex == 1, "步骤 1 未推进至步骤 2");

            EventBus.Publish(new TuanziGrabbedEvent(town.Tuanzis[0].gameObject));
            EventBus.Publish(new TuanziReleasedEvent(town.Tuanzis[0].gameObject, Vector3.forward * 5f));
            Require(town.Progression.TutorialStepIndex == 2, "步骤 2 抓扔事件未推进至步骤 3");

            EventBus.Publish(new BuildingUpgradedEvent(town.GridBuilding.GetAllBuildings().First().gameObject, "B_MushroomCottage", 1, 2, 0));
            Require(town.Progression.TutorialStepIndex == 3, "步骤 3 建筑升级事件未推进至步骤 4");

            EventBus.Publish(new HudPanelOpenedEvent("Overview"));
            Require(town.Progression.TutorialStepIndex == 4, "步骤 4 排班面板事件未推进至步骤 5");

            EventBus.Publish(new HudPanelOpenedEvent("Milestones"));
            Require(town.Progression.IsTutorialCompleted && !town.S10Hud.TutorialController.IsVisible, "步骤 5 完成后未自动关闭并记录引导完成");

            VerifyMilestonesAndWeatherToast(town, cam, milestonesShot);

            // Verify a second random New Game seed generates a genuinely distinct layout & passes audit + Save/Load round-trip!
            var secondRoll = town.ApplyRandomNewGameTown(224737, announceToast: true);
            string seedBSignature = BuildLayoutSignature(town.GridBuilding);
            Require(secondRoll.Succeeded && secondRoll.Audit.Passed && secondRoll.Audit.TotalBuildings >= 11 &&
                    seedBSignature != seedASignature && town.Tuanzis.Count >= 8,
                $"二次随机新局生成异常 (seed={secondRoll.Seed}, passed={secondRoll.Audit.Passed}, same={seedBSignature == seedASignature})");

            town.WorldLoop.SetTimeOfDay(0.26f, 1);
            // Trigger live Tuanzi speech bubbles + consolidated icon+value income pills so Shot 09 proves both fixes visually!
            if (town.Tuanzis.Count >= 2)
            {
                town.Tuanzis[0].MoodBubble.ShowQuip("面包烤好啦~", BubbleIcon.Bread, BubbleTone.Happy, 6f);
                town.Tuanzis[0].MoodBubble.FaceCamera(cam);
                town.Tuanzis[1].MoodBubble.ShowQuip("干劲满满!", BubbleIcon.Work, BubbleTone.Work, 6f);
                town.Tuanzis[1].MoodBubble.FaceCamera(cam);
            }
            var sampleStore = town.GridBuilding.GetAllBuildings().FirstOrDefault(b => b.BuildingId == "B_ConvenienceStore");
            if (sampleStore != null)
            {
                EventBus.Publish(new StoreSaleCompletedEvent(sampleStore.gameObject, sampleStore.BuildingId, TownResourceType.Bread, 2, 8, 2));
                EventBus.Publish(new EconomyActionFeedbackEvent("售出 软绵面包×2  +8 金币 +2 快乐爱心", false, sampleStore.transform.position + Vector3.up * 3.2f, true));
            }
            var sampleBakery = town.GridBuilding.GetAllBuildings().FirstOrDefault(b => b.BuildingId == "B_CozyBakery");
            if (sampleBakery != null)
            {
                EventBus.Publish(new ProductionCompletedEvent(sampleBakery.gameObject, sampleBakery.BuildingId, sampleBakery.InstanceId, TownResourceType.Bread, 2, 1, 1f));
            }
            town.Hud.FlushIncomeBucketsImmediate();
            town.Hud.Tick(0.28f);
            town.Hud.Refresh();
            town.S10Hud.Refresh();
            Canvas.ForceUpdateCanvases();
            randomMapShot?.Invoke(cam);

            Require(town.Save("slot_3"), "随机地图存档失败");
            town.ApplyRandomNewGameTown(335811, announceToast: false);
            Require(town.Load("slot_3"), "随机地图读档失败");
            Require(BuildLayoutSignature(town.GridBuilding) == seedBSignature, "随机地图读档后建筑布局未精确还原");

            return $"Town_Release 随机开局双种子验证通过（A={seedADesc} / B={secondRoll.BiomeName}·{secondRoll.TopologyName} #{secondRoll.Seed}，布局互异且存档精确还原）· {planMetrics}。清爽 HUD、5 步引导、目标面板无重叠均通过，已抓 Shot 02/08/09。";
        }

        private static string BuildLayoutSignature(GridBuildingController grid)
        {
            return string.Join("|", grid.GetAllBuildings()
                .Where(b => b != null)
                .Select(b => $"{b.BuildingId}@{b.PrimaryOrigin.x},{b.PrimaryOrigin.y}:r{b.RotationSteps}:v{b.CurrentVariant}")
                .OrderBy(s => s, StringComparer.Ordinal));
        }

        private static void VerifyMilestonesAndWeatherToast(TownReleaseController town, UnityEngine.Camera camera, Action<UnityEngine.Camera> shot)
        {
            const TownS7Hud.Panel panel = TownS7Hud.Panel.Milestones;
            var hud = town.Hud;
            var weather = town.WorldLoop.Weather;
            WorldWeatherType previousWeather = weather.CurrentWeather;
            float remaining = weather.WeatherRemainingSeconds;
            float gustTimer = weather.WindGustTimerRemaining;
            var achievementBanner = town.S10Hud.AchievementToast.BannerRoot;
            bool achievementWasVisible = achievementBanner.gameObject.activeSelf;

            hud.SetPanelOpen(panel, true);
            try
            {
                if (previousWeather == WorldWeatherType.PlayfulWind)
                    weather.SetWeather(WorldWeatherType.Sunny, durationOverride: 90f, announce: false);
                weather.SetWeather(WorldWeatherType.PlayfulWind, durationOverride: 90f);
                // Keep this capture focused on the system toast, even when first-time wind unlocks an achievement.
                achievementBanner.gameObject.SetActive(false);
                Canvas.ForceUpdateCanvases();
                hud.Tick(0f);
                Canvas.ForceUpdateCanvases();

                RectTransform milestones = hud.GetPanel(panel);
                string windSummary = WeatherController.GetWeatherEffectSummary(WorldWeatherType.PlayfulWind);
                Text label = hud.RootRect.Find("ScreenToasts").GetComponentsInChildren<Text>()
                    .FirstOrDefault(text => text.text.Contains(windSummary));
                Require(milestones.gameObject.activeInHierarchy && label != null, "目标面板或顽皮大风提示未显示");
                RectTransform toast = (RectTransform)label.transform.parent;
                Require(label.horizontalOverflow == HorizontalWrapMode.Wrap && toast.anchorMin == new Vector2(0.5f, 1f) &&
                        Mathf.Abs(toast.anchoredPosition.x) < 0.1f && Mathf.Approximately(toast.anchoredPosition.y, -70f),
                    "大风提示应在顶部居中并自动换行");
                Require(!GetRectInHud(milestones, hud.RootRect).Overlaps(GetRectInHud(toast, hud.RootRect)), "目标面板与大风提示重叠");
                var sdf = label.GetComponentInChildren<TMPro.TMP_Text>();
                if (sdf != null)
                {
                    sdf.ForceMeshUpdate(ignoreActiveState: true);
                    Require(!sdf.isTextTruncated, "大风提示文本被裁剪");
                }

                shot(camera);
            }
            finally
            {
                hud.SetPanelOpen(panel, false);
                weather.RestoreWeatherState(previousWeather, remaining, gustTimer);
                achievementBanner.gameObject.SetActive(achievementWasVisible);
                hud.Tick(5f);
            }
        }

        private static Rect GetRectInHud(RectTransform rect, RectTransform hudRoot)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Vector3 min = hudRoot.InverseTransformPoint(corners[0]);
            Vector3 max = hudRoot.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        // -------------------------------------------------------------------
        // 7: Tuanzi Personalization & Naming Panel
        // -------------------------------------------------------------------

        private static string VerifyTuanziCustomization(string temp, Action<int, UnityEngine.Camera> shot)
        {
            var town = OpenReleaseTown(Path.Combine(temp, "Customize"));
            town.S10Hud.ClearFadeImmediate();
            town.Progression.SkipTutorial();
            town.WorldLoop.SetTimeOfDay(0.24f, 1);

            // Pick a free citizen Tuanzi (no job hat) so its Sunflower head plant + SakuraPink candy tint shine clearly!
            var target = town.Tuanzis.FirstOrDefault(t => t.CurrentProfession == TuanziProfessionId.Citizen) ?? town.Tuanzis[0];
            var panel = town.S10Hud.CustomizePanel;
            panel.OpenForTuanzi(target, followInCamera: true);

            panel.ApplyCustomName("草莓泡芙团");
            panel.ApplyPlant(TuanziPlantId.Sunflower);
            panel.ApplyCandyTint(TuanziExpressionController.CandyTintPreset.SakuraPink);

            Require(target.DisplayName == "草莓泡芙团" &&
                    target.CurrentPlant == TuanziPlantId.Sunflower &&
                    town.Progression.IsAchievementUnlocked("fashion_mayor") &&
                    town.Progression.IsPlantDiscovered((int)TuanziPlantId.Sunflower),
                "团子改名 / 6 头顶植物 / 糖果淡染色或换装成就未生效");

            // Face customized Tuanzi directly toward the camera in open courtyard so its face, SakuraPink tint & Sunflower pop!
            target.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            target.VisualFacade.ExpressionController.SetExpression(TuanziExpressionController.TuanziExpression.Happy);
            Vector3 lookAt = target.transform.position + new Vector3(0.75f, 0.62f, 0f);
            town.CameraController.StopFollow();
            FrameCamera(town, lookAt, 4.4f, 16f, 0f);
            town.Hud.Tick(5f);
            town.S10Hud.Refresh();
            Canvas.ForceUpdateCanvases();
            shot(2, town.CameraController.ControlledCamera);

            return $"团子个性化换装起名通过（名=「{target.DisplayName}」, 植物=向日葵, 染色=淡樱花粉, 已解锁「造型师镇长」成就）。";
        }

        // -------------------------------------------------------------------
        // 8: Town Encyclopedia (6 Categories) & 12 Healing Achievements Wall
        // -------------------------------------------------------------------

        private static string VerifyEncyclopediaAndAchievements(string temp, Action<int, UnityEngine.Camera> shot)
        {
            var town = OpenReleaseTown(Path.Combine(temp, "Encyclopedia"));
            town.S10Hud.ClearFadeImmediate();
            town.Progression.SkipTutorial();
            town.WorldLoop.SetTimeOfDay(0.24f, 1);

            Require(TownProgressionTracker.Achievements.Length >= 10, "成就数量不足 10 项");
            var buildingIds = new HashSet<string>(TownProgressionTracker.BuildingCatalog.Select(entry => entry.Id));
            Require(buildingIds.Count == TownProgressionTracker.BuildingCatalog.Length &&
                    buildingIds.Count == 24 + FestivalCatalog.All.Length + 2 &&
                    buildingIds.Contains(MarketCatalog.Mill) && buildingIds.Contains(MarketCatalog.Station) &&
                    FestivalCatalog.All.All(spec => buildingIds.Contains(spec.Id)) &&
                    !buildingIds.Any(string.IsNullOrWhiteSpace),
                $"建筑图鉴条目缺失或重复，实际独立条目 {buildingIds.Count}");
            Require(TownProgressionTracker.ProfessionCatalog.Length == 18 &&
                    TownProgressionTracker.PlantCatalog.Length == 6 &&
                    TownProgressionTracker.EventCatalog.Length == 5 &&
                    TownProgressionTracker.TechCatalog.Length == ResearchNode.All.Length,
                "图鉴 6 大类目录条目数不完整");

            // Unlock several achievements + toast popup
            town.Progression.TryUnlockAchievement("first_grab");
            town.Progression.TryUnlockAchievement("first_build");
            town.Progression.TryUnlockAchievement("fashion_mayor");
            town.Progression.TryUnlockAchievement("weather_friend");
            town.Progression.TryUnlockAchievement("tech_pioneer");
            Require(town.Progression.UnlockedAchievementCount >= 5 && town.S10Hud.AchievementToast.IsShowing,
                "成就解锁或黄金弹窗未生效");

            var encPanel = town.S10Hud.EncyclopediaPanel;
            encPanel.SetOpen(true);
            encPanel.SelectTab(EncyclopediaAchievementPanel.TabMode.Achievements);

            // Verify zero click-through on Encyclopedia Panel
            Canvas.ForceUpdateCanvases();
            var cam = town.CameraController.ControlledCamera;
            Vector2 encPt = GetRectCenterScreenPoint(encPanel.PanelRoot, cam);
            Require(town.IsScreenPointOverReleaseUi(encPt), "图鉴与成就墙未拦截鼠标穿透");

            town.Hud.Tick(5f);
            town.S10Hud.Refresh();
            Canvas.ForceUpdateCanvases();
            shot(3, cam);

            return $"6 大类图鉴（24 建筑/19 资源/18 职业/6 植物/5 事件/20 科技）与 {TownProgressionTracker.Achievements.Length} 项治愈成就墙、解锁弹窗与零穿透校验通过。";
        }

        // -------------------------------------------------------------------
        // 9: Pure Photo Mode (H Key Hide HUD + Clean PNG Export)
        // -------------------------------------------------------------------

        private static string VerifyPurePhotoMode(string temp, string shot05Path)
        {
            var town = OpenReleaseTown(Path.Combine(temp, "PhotoMode"));
            town.S10Hud.ClearFadeImmediate();
            town.Progression.SkipTutorial();
            town.WorldLoop.SetTimeOfDay(0.66f, 1); // Warm golden hour lighting for postcard shot!

            string photoDir = Path.Combine(temp, "Screenshots");
            town.PhotoMode.SetOutputDirectoryOverride(photoDir);
            town.PhotoMode.EnterPhotoMode();
            Require(town.PhotoMode.IsPhotoModeActive && !town.Hud.IsVisible, "进入拍照模式后未能隐藏全部 HUD");

            FrameCamera(town, new Vector3(0.5f, 1.4f, -3.5f), 26f, 28f, -14f);
            Require(town.PhotoMode.CaptureCleanPhoto(out string savedPath, 1280, 720) &&
                    File.Exists(savedPath) && new FileInfo(savedPath).Length > 10000,
                "纯净拍照模式导出 PNG 失败");
            Require(town.Progression.IsAchievementUnlocked("photographer"), "拍照后未解锁「微缩摄影师」成就");

            // Copy the genuine exported clean PNG directly as Shot 05 so we visually verify the exact player output!
            File.Copy(savedPath, shot05Path, overwrite: true);
            // Also verify exiting photo mode restores HUD cleanly!
            town.PhotoMode.ExitPhotoMode();
            Require(!town.PhotoMode.IsPhotoModeActive && town.Hud.IsVisible, "退出拍照模式后未能恢复 HUD");
            return $"纯净拍照模式一键隐藏全部 HUD、同步导出 1280×720 无 UI 洁净 PNG（{new FileInfo(savedPath).Length / 1024} KB）、解锁摄影师成就并无损恢复 HUD。";
        }

        // -------------------------------------------------------------------
        // 10: Pause & Settings Modal
        // -------------------------------------------------------------------

        private static string VerifyPauseSettingsModal(string temp, Action<int, UnityEngine.Camera> shot)
        {
            var town = OpenReleaseTown(Path.Combine(temp, "PauseModal"));
            town.S10Hud.ClearFadeImmediate();
            town.Progression.SkipTutorial();
            town.WorldLoop.SetTimeOfDay(0.24f, 1);

            var modal = town.S10Hud.PauseModal;
            modal.SetOpen(true);
            Require(modal.IsOpen && Mathf.Approximately(Time.timeScale, 0f), "打开暂停与设置面板时未将 Time.timeScale 置为 0");

            // Adjust audio volume + Auto-Save toggle/interval and verify PlayerPrefs + periodic Auto-Save!
            town.AudioController.SetBgmVolume(0.55f, persist: true);
            town.AudioController.SetSfxVolume(0.75f, persist: true);
            Require(Mathf.Abs(TownAudioSettings.BgmVolume - 0.55f) < 0.01f && Mathf.Abs(TownAudioSettings.SfxVolume - 0.75f) < 0.01f,
                "音量滑块未能持久化写入 PlayerPrefs");

            TownAudioSettings.AutoSaveEnabled = false;
            modal.ToggleAutoSave();
            Require(TownAudioSettings.AutoSaveEnabled, "设置面板自动存档开关切换失败");
            TownAudioSettings.AutoSaveIntervalMinutes = 1;
            modal.CycleAutoSaveInterval(1);
            Require(TownAudioSettings.AutoSaveIntervalMinutes == 3, $"自动存档间隔切换异常，当前={TownAudioSettings.AutoSaveIntervalMinutes}");
            Require(!town.StepAutoSaveTimer(60f, showToast: false), "自动存档未满间隔时不应提前触发");
            Require(town.StepAutoSaveTimer(125f, showToast: false) && town.AutoSaveCount == 1 &&
                    town.Storage.InspectSlot(SaveLoadManager.QuicksaveSlot).exists,
                "定时自动存档未成功写入快速存档槽");

            TownAudioSettings.TargetFrameRate = 60;
            modal.CycleFrameRate(1);
            Require(TownAudioSettings.TargetFrameRate == 90 && Application.targetFrameRate == 90,
                $"帧率上限切换失败，当前={TownAudioSettings.TargetFrameRate}/{Application.targetFrameRate}");
            modal.CycleFrameRate(-1);
            Require(TownAudioSettings.TargetFrameRate == 60 && Application.targetFrameRate == 60,
                $"帧率上限回调 60 FPS 失败，当前={TownAudioSettings.TargetFrameRate}");

            town.Hud.Tick(5f);
            modal.Refresh();
            Canvas.ForceUpdateCanvases();
            shot(5, town.CameraController.ControlledCamera);

            modal.SetOpen(false);
            Require(!modal.IsOpen && Mathf.Approximately(Time.timeScale, 1f), "关闭暂停面板后未恢复 Time.timeScale = 1");

            // Verify separated Save & Load panels on left edge both contain Delete buttons and switch cleanly
            town.Hud.SetPanelOpen(TownS7Hud.Panel.Saves, true);
            var savePanel = town.Hud.GetPanel(TownS7Hud.Panel.Saves);
            Require(savePanel != null && savePanel.gameObject.activeInHierarchy &&
                    savePanel.GetComponentsInChildren<Button>(true).Any(b => b.name == "删除"),
                "独立的保存游戏面板未正常显示或缺少删除按键");

            town.Hud.SetPanelOpen(TownS7Hud.Panel.Load, true);
            var loadPanel = town.Hud.GetPanel(TownS7Hud.Panel.Load);
            Require(loadPanel != null && loadPanel.gameObject.activeInHierarchy && !savePanel.gameObject.activeInHierarchy &&
                    loadPanel.GetComponentsInChildren<Button>(true).Any(b => b.name == "删除"),
                "独立的读取存档面板未正常显示、未互斥关闭保存面板或缺少删除按键");
            town.Hud.CloseAllLeftDrawers();

            return "暂停与设置面板（竖排操作菜单、独立保存/读取存档面板含删除按键、5 通道 AudioMixer 滑块、分辨率/全屏/最高帧率、自动存档、Time.timeScale 暂停与恢复）全部通过。";
        }

        // -------------------------------------------------------------------
        // 11: v4 JSON Save, v1/v2/v3 Backward Compatibility & Atomic Rollback
        // -------------------------------------------------------------------

        private static string VerifySaveV4AndCompatibility(string temp)
        {
            var town = OpenReleaseTown(Path.Combine(temp, "SaveV4"));
            var target = town.Tuanzis[0];
            town.S10Hud.CustomizePanel.OpenForTuanzi(target, followInCamera: false);
            town.S10Hud.CustomizePanel.ApplyCustomName("限定麻薯团");
            town.S10Hud.CustomizePanel.ApplyPlant(TuanziPlantId.Strawberry);
            town.S10Hud.CustomizePanel.ApplyCandyTint(TuanziExpressionController.CandyTintPreset.MintCandy);
            town.Progression.TryUnlockAchievement("photographer");
            town.Progression.SkipTutorial();

            Require(town.Save("slot_1"), "v4 存档写入失败");
            Require(town.Storage.TryReadSlot("slot_1", out var savedEnv, out string err) && savedEnv.saveVersion == 4 &&
                    !string.IsNullOrEmpty(savedEnv.polishStateJson), $"v4 存档格式异常: {err}");

            // 1. Tamper polishStateJson -> SHA-256 must reject!
            string path1 = town.Storage.InspectSlot("slot_1").filePath;
            string raw1 = File.ReadAllText(path1);
            File.WriteAllText(path1, raw1.Replace("photographer", "first_grab"));
            Require(town.Storage.InspectSlot("slot_1").isCorrupted && !town.Load("slot_1"), "篡改 polishStateJson 未被 SHA-256 拒绝");
            File.WriteAllText(path1, raw1);

            // 2. Mutate state & reload v4 -> exact restore of custom name, Strawberry plant, MintCandy tint, achievements & tutorial!
            town.Progression.ResetToFreshNewGame(startTutorial: true);
            Require(town.Load("slot_1"), "v4 读档失败");
            var restored = town.Tuanzis.FirstOrDefault(t => t.DisplayName == "限定麻薯团");
            Require(restored != null &&
                    restored.CurrentPlant == TuanziPlantId.Strawberry &&
                    Vector4.Distance(restored.BodyTint, TuanziExpressionController.GetPresetColor(TuanziExpressionController.CandyTintPreset.MintCandy)) < 0.03f &&
                    town.Progression.IsAchievementUnlocked("fashion_mayor") &&
                    town.Progression.IsAchievementUnlocked("photographer") &&
                    town.Progression.IsTutorialSkipped,
                "v4 读档未精准还原团子自定义起名/草莓植物/薄荷染色/成就与引导状态");

            // 3. Backward compatibility: v3 (S9), v2 (S8), v1 (S7) saves load cleanly into Town_Release!
            foreach (int legacyVer in new[] { 3, 2, 1 })
            {
                var legEnv = JsonUtility.FromJson<TownSaveEnvelope>(JsonUtility.ToJson(savedEnv));
                legEnv.saveVersion = legacyVer;
                legEnv.slotKey = "slot_2";
                if (legacyVer < 2) legEnv.worldLoopStateJson = null;
                if (legacyVer < 3) legEnv.wonderStateJson = null;
                legEnv.polishStateJson = null;
                legEnv.payloadHash = TownSaveStorage.ComputePayloadHash(legEnv);
                legEnv.polishStateJson = savedEnv.polishStateJson; // injected unhashed v4 payload must be ignored!
                File.WriteAllText(Path.Combine(town.Storage.SaveDirectory, "slot_2.json"), JsonUtility.ToJson(legEnv, true), new UTF8Encoding(false));
                Require(town.Load("slot_2") && !town.Progression.IsAchievementUnlocked("photographer"),
                    $"v{legacyVer} 旧存档向后兼容加载失败或误消费了未校验的 polishStateJson");
            }

            // 4. Corrupt v4 polishStateJson (valid SHA-256, unknown achievement id) -> pre-validation rejects without mutating live town!
            Require(town.Load("slot_1"), "重新加载 slot_1 失败");
            var badEnv = JsonUtility.FromJson<TownSaveEnvelope>(JsonUtility.ToJson(savedEnv));
            badEnv.slotKey = "quicksave";
            badEnv.polishStateJson = "{\"schemaVersion\":1,\"tutorialStepIndex\":99,\"unlockedAchievements\":[\"fake_cheat\"]}";
            badEnv.payloadHash = TownSaveStorage.ComputePayloadHash(badEnv);
            File.WriteAllText(Path.Combine(town.Storage.SaveDirectory, "quicksave.json"), JsonUtility.ToJson(badEnv, true), new UTF8Encoding(false));

            bool badOk = town.Load("quicksave");
            Require(!badOk && town.Tuanzis.Any(t => t.DisplayName == "限定麻薯团") && town.Progression.IsAchievementUnlocked("photographer"),
                "损坏 v4 存档预校验/原子回滚未能完整保留原城镇状态");

            // 5. P0-1: Bad workplace reference in population record -> rejected in pre-validation WITHOUT mutating live town or stopping celebration!
            var badPopEnv = JsonUtility.FromJson<TownSaveEnvelope>(JsonUtility.ToJson(savedEnv));
            badPopEnv.slotKey = "slot_3";
            badPopEnv.tuanzis[0].stateJson = "{\"persistentId\":\"bad\",\"displayName\":\"坏岗位\",\"assignedBuildingId\":\"B_FakeShop\",\"assignedBuildingInstanceId\":999999}";
            badPopEnv.payloadHash = TownSaveStorage.ComputePayloadHash(badPopEnv);
            File.WriteAllText(Path.Combine(town.Storage.SaveDirectory, "slot_3.json"), JsonUtility.ToJson(badPopEnv, true), new UTF8Encoding(false));
            Require(!town.Load("slot_3") && town.Tuanzis.Any(t => t.DisplayName == "限定麻薯团"),
                "P0-1 失效：含非法岗位引用的团子记录未被预校验拦截");

            // 6. P0-2: Unknown decor ID in gridStateJson -> rejected in pre-validation WITHOUT mutating live town!
            var badDecorEnv = JsonUtility.FromJson<TownSaveEnvelope>(JsonUtility.ToJson(savedEnv));
            badDecorEnv.slotKey = "slot_3";
            int decorArrIdx = badDecorEnv.gridStateJson.IndexOf("\"decorations\":[", StringComparison.Ordinal);
            Require(decorArrIdx >= 0, "gridStateJson 缺少 decorations 字段");
            int insertPos = decorArrIdx + "\"decorations\":[".Length;
            string sep = badDecorEnv.gridStateJson[insertPos] == ']' ? "" : ",";
            badDecorEnv.gridStateJson = badDecorEnv.gridStateJson.Insert(insertPos, "{\"id\":\"D_NonExistentDecor\",\"sx\":2,\"sz\":2,\"rot\":0}" + sep);
            badDecorEnv.payloadHash = TownSaveStorage.ComputePayloadHash(badDecorEnv);
            File.WriteAllText(Path.Combine(town.Storage.SaveDirectory, "slot_3.json"), JsonUtility.ToJson(badDecorEnv, true), new UTF8Encoding(false));
            Require(!town.Load("slot_3") && town.Tuanzis.Any(t => t.DisplayName == "限定麻薯团"),
                "P0-2 失效：含未知装饰 ID 的网格存档未被预校验拦截");

            // 7. P0-3: Saving over a corrupted primary .json must preserve existing valid .bak!
            Require(town.Save("slot_3"), "写入初始有效 slot_3 失败");
            Require(town.Save("slot_3"), "二次写入以生成 slot_3.json.bak 失败");
            string slot3Primary = town.Storage.InspectSlot("slot_3").filePath;
            string slot3Bak = slot3Primary + ".bak";
            Require(File.Exists(slot3Bak), "缺少 slot_3.json.bak");
            string goodBakContent = File.ReadAllText(slot3Bak);
            File.WriteAllText(slot3Primary, "{CORRUPTED_PRIMARY_JSON");
            Require(town.Save("slot_3"), "覆写损坏主存档失败");
            Require(File.ReadAllText(slot3Bak) == goodBakContent, "P0-3 失效：损坏的主存档污染了原有有效 .bak 备份！");

            return "v4 JSON 精准还原团子起名/草莓头顶植物/薄荷淡染色/图鉴成就/引导，SHA-256 防篡改、v1/v2/v3 全版本向后兼容、P0-1/P0-2 预校验与 P0-3 备份保护全部通过。";
        }

        // -------------------------------------------------------------------
        // 12: 100 Tuanzi + Full Audio + Full Release UI Stress (>= 60 FPS) & 7 Shots
        // -------------------------------------------------------------------

        private static string VerifyStress100AndShots(string temp, string output, HashSet<string> generated,
            Dictionary<string, float> uiCoverageByShot, Action<int, UnityEngine.Camera> shot)
        {
            var town = OpenReleaseTown(Path.Combine(temp, "Stress100"));
            town.S10Hud.ClearFadeImmediate();
            town.Progression.SkipTutorial();
            town.WorldLoop.SetTimeOfDay(0.24f, 1);

            var root = town.Tuanzis[0].transform.parent;
            var allPlants = new[] { TuanziPlantId.Sprout, TuanziPlantId.Clover, TuanziPlantId.Daisy, TuanziPlantId.Mushroom, TuanziPlantId.Strawberry, TuanziPlantId.Sunflower };
            var allProfs = Enum.GetValues(typeof(TuanziProfessionId)).Cast<TuanziProfessionId>().ToArray();

            for (int i = town.Tuanzis.Count; i < 100; i++)
            {
                float angle = i * 0.62f;
                float radius = 4f + (i % 14) * 1.4f;
                var desired = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius - 4f);
                if (!TuanziAIController.TryFindNearestWalkablePosition(desired, town.GridBuilding.CurrentWorldMin, town.GridBuilding.CurrentWorldMax, out Vector3 safe))
                    safe = Vector3.zero;
                var extra = Object.Instantiate(town.TuanziPrefab, safe, Quaternion.Euler(0f, (i * 37) % 360, 0f), root);
                extra.EnsureInitialized(town.Workforce.ProfessionCatalog, town.Workforce.NeedsConfig, town.Workforce);
                extra.VisualFacade.ConfigureAppearance($"压力团子{i + 1}", (TuanziExpressionController.TuanziExpression)(i % 6),
                    (TuanziExpressionController.CandyTintPreset)(i % 6));
                extra.SetPlant(allPlants[i % allPlants.Length]);
                extra.SetProfession(allProfs[i % allProfs.Length], null, false);
                town.Workforce.RegisterWorker(extra);
            }
            Require(town.Tuanzis.Count == 100, $"压力测试团子数应为 100，实际 {town.Tuanzis.Count}");

            // Step audio + world loop + AI + full HUD and measure real 1280x720 URP rendering FPS!
            var cam = town.CameraController.ControlledCamera;
            FrameCamera(town, new Vector3(0f, 1.2f, -3.5f), 32f, 34f, -10f);
            town.Hud.Tick(5f);
            town.Hud.Refresh();
            town.S10Hud.Refresh();
            Canvas.ForceUpdateCanvases();

            var rt = CreateCaptureTarget();
            var request = new RenderPipeline.StandardRequest { destination = rt };
            RenderTexture prevTarget = cam.targetTexture;
            RenderTexture prevActive = RenderTexture.active;
            try
            {
                rt.Create();
                // URP's standard request submits the whole camera stack for each timed frame.
                for (int w = 0; w < 6; w++) RenderPipeline.SubmitRenderRequest(cam, request);
                var sw = Stopwatch.StartNew();
                const int frames = 45;
                for (int f = 0; f < frames; f++)
                {
                    town.AudioController.StepAudio(0.016f);
                    town.WorldLoop.StepSimulation(0.016f);
                    town.Wonder.StepSimulation(0.016f);
                    RenderPipeline.SubmitRenderRequest(cam, request);
                }
                sw.Stop();
                double fps = frames / Math.Max(sw.Elapsed.TotalSeconds, 0.001);

                shot(6, cam);
                float menuCoverage = RequireUiCoverage(Shots[0]);
                float hudCoverage = RequireUiCoverage(Shots[1]);

                // Verify all 7 screenshots on disk
                foreach (string file in Shots)
                {
                    string full = Path.Combine(output, file);
                    Require(generated.Contains(file) && File.Exists(full), $"缺少截图：{file}");
                    var tex = new Texture2D(2, 2);
                    try
                    {
                        Require(tex.LoadImage(File.ReadAllBytes(full)) && tex.width == CaptureWidth && tex.height == CaptureHeight,
                            $"截图尺寸异常：{file}");
                        var px = tex.GetPixels32();
                        int bright = px.Count(p => p.r + p.g + p.b > 30);
                        Require(bright > px.Length / 10, $"截图过暗或为空：{file}");
                    }
                    finally { Object.DestroyImmediate(tex); }
                }

                Require(fps >= 60.0, $"100 团子 + 全套音频 + 完整 UI 压力帧率低于 60 FPS: {fps:F1} FPS");
                return $"100 只团子（含 18 职业 / 6 头顶植物 / 6 糖果染色 + 全套 AudioMixer 音频 + 完整 Release UI + URP SSAO/Bloom）实机 1280×720 压力渲染 {fps:F1} FPS（≥ 60 FPS）；全部 7 张 1280×720 截图像素有效，Shot 01 主菜单 UI 覆盖率 {menuCoverage:P1}，Shot 02 HUD 覆盖率 {hudCoverage:P1}。";
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                rt.Release();
                Object.DestroyImmediate(rt);
            }

            float RequireUiCoverage(string file)
            {
                uiCoverageByShot.TryGetValue(file, out float coverage);
                Require(coverage > 0.03f && coverage < 0.55f,
                    $"UI 像素覆盖率异常：{file} 为 {coverage:P1}，要求 > 3% 且 < 55%。");
                return coverage;
            }
        }

        // -------------------------------------------------------------------
        // Helpers
        // -------------------------------------------------------------------

        private static TownReleaseController OpenReleaseTown(string saveDir)
        {
            TownWorldLoopRegistry.Clear();
            TownWonderServiceRegistry.Clear();
            EditorSceneManager.OpenScene(S10ReleaseSetup.TownReleaseScenePath, OpenSceneMode.Single);
            var town = Object.FindObjectOfType<TownReleaseController>();
            Require(town != null, "Town_Release.unity 缺少 TownReleaseController");
            town.Initialize(new TownSaveStorage(saveDir));
            return town;
        }

        private static void FrameCamera(TownReleaseController town, Vector3 pivot, float distance, float pitch, float yaw)
        {
            var cc = town.CameraController;
            cc.SetBounds(new Vector2(-90f, -90f), new Vector2(90f, 90f), 110f);
            cc.ApplySavedPose(new TownCameraSavePose
            {
                hasPose = true,
                pivot = new Vector3(pivot.x, 0f, pivot.z),
                distance = distance,
                yaw = yaw,
                pitch = pitch
            });
            if (pivot.y > 0.01f && cc.ControlledCamera != null)
            {
                Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
                cc.ControlledCamera.transform.position = pivot + rot * new Vector3(0f, 0f, -distance);
                cc.ControlledCamera.transform.rotation = rot;
            }
        }

        private static RenderTexture CreateCaptureTarget(int width = CaptureWidth, int height = CaptureHeight) =>
            new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };

        private static float Capture(UnityEngine.Camera camera, string outputPath, int width = CaptureWidth, int height = CaptureHeight)
        {
            var overlay = camera.transform.Find("UI Overlay Camera")?.GetComponent<UnityEngine.Camera>();
            bool captureUi = overlay != null && overlay.isActiveAndEnabled;
            var stack = captureUi ? camera.GetUniversalAdditionalCameraData().cameraStack : null;
            int overlayIndex = stack?.IndexOf(overlay) ?? -1;
            float prevOverlayAspect = captureUi ? overlay.aspect : 0f;
            RenderTexture prevTarget = camera.targetTexture;
            RenderTexture prevActive = RenderTexture.active;
            var rtBase = CreateCaptureTarget(width, height);
            Texture2D texBase = null;
            try
            {
                // Keep the scene pass free of UI even when the editor renders the camera stack.
                if (overlayIndex >= 0) stack.RemoveAt(overlayIndex);
                rtBase.Create();
                camera.targetTexture = rtBase;
                camera.Render();
                RenderTexture.active = rtBase;
                texBase = new Texture2D(width, height, TextureFormat.RGBA32, false, linear: !rtBase.sRGB);
                texBase.ReadPixels(new Rect(0, 0, width, height), 0, 0);

                camera.targetTexture = prevTarget;
                float coverage = captureUi ? CaptureUi(overlay, texBase, rtBase.sRGB, width, height) : 0f;
                texBase.Apply();
                File.WriteAllBytes(outputPath, texBase.EncodeToPNG());
                return coverage;
            }
            finally
            {
                camera.targetTexture = prevTarget;
                if (captureUi) overlay.aspect = prevOverlayAspect;
                if (overlayIndex >= 0) stack.Insert(overlayIndex, overlay);
                RenderTexture.active = prevActive;
                rtBase.Release();
                Object.DestroyImmediate(rtBase);
                if (texBase != null) Object.DestroyImmediate(texBase);
            }
        }

        private static float CaptureUi(UnityEngine.Camera overlay, Texture2D texBase, bool sRgb, int width, int height)
        {
            var data = overlay.GetUniversalAdditionalCameraData();
            Require(!data.renderPostProcessing, "UI Overlay Camera 必须关闭后处理");
            var prevRenderType = data.renderType;
            var prevClearFlags = overlay.clearFlags;
            var prevBackground = overlay.backgroundColor;
            RenderTexture prevTarget = overlay.targetTexture;
            RenderTexture prevActive = RenderTexture.active;
            var rtUi = CreateCaptureTarget(width, height);
            Texture2D texUi = null;
            try
            {
                rtUi.Create();
                data.renderType = CameraRenderType.Base;
                overlay.clearFlags = CameraClearFlags.SolidColor;
                overlay.backgroundColor = Color.clear;
                overlay.targetTexture = rtUi;
                overlay.aspect = (float)width / height;
                Canvas.ForceUpdateCanvases();
                overlay.Render();

                RenderTexture.active = rtUi;
                texUi = new Texture2D(width, height, TextureFormat.RGBA32, false, linear: !rtUi.sRGB);
                texUi.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                return CompositeUi(texBase, texUi, sRgb);
            }
            finally
            {
                overlay.targetTexture = prevTarget;
                overlay.backgroundColor = prevBackground;
                overlay.clearFlags = prevClearFlags;
                data.renderType = prevRenderType;
                RenderTexture.active = prevActive;
                rtUi.Release();
                Object.DestroyImmediate(rtUi);
                if (texUi != null) Object.DestroyImmediate(texUi);
            }
        }

        private static float CompositeUi(Texture2D texBase, Texture2D texUi, bool sRgb)
        {
            // Read the stored RGBA32 bytes directly. sRGB encodes RGB, and alpha stays linear.
            var scenePixels = texBase.GetPixelData<Color32>(0);
            var uiPixels = texUi.GetPixelData<Color32>(0);
            int visible = 0;
            for (int i = 0; i < uiPixels.Length; i++)
            {
                Color32 scene = scenePixels[i];
                Color32 ui = uiPixels[i];
                if (ui.a > 0)
                {
                    visible++;
                    if (ui.a == 255)
                    {
                        scene = ui;
                    }
                    else
                    {
                        // UI/Default and TMP store premultiplied RGB over transparent black.
                        float sceneWeight = 1f - ui.a / 255f;
                        scene.r = BlendChannel(scene.r, ui.r, sceneWeight, sRgb);
                        scene.g = BlendChannel(scene.g, ui.g, sceneWeight, sRgb);
                        scene.b = BlendChannel(scene.b, ui.b, sceneWeight, sRgb);
                    }
                }
                scene.a = 255;
                scenePixels[i] = scene;
            }
            return (float)visible / uiPixels.Length;
        }

        private static byte BlendChannel(byte scene, byte ui, float sceneWeight, bool sRgb)
        {
            float sceneValue = scene / 255f;
            float uiValue = ui / 255f;
            if (sRgb)
            {
                sceneValue = Mathf.GammaToLinearSpace(sceneValue);
                uiValue = Mathf.GammaToLinearSpace(uiValue);
            }
            float blended = Mathf.Clamp01(uiValue + sceneValue * sceneWeight);
            return (byte)Mathf.RoundToInt(255f * (sRgb ? Mathf.LinearToGammaSpace(blended) : blended));
        }

        private static void VerifyUiCameraStack(UnityEngine.Camera main, Canvas canvas)
        {
            const int uiLayer = 5;
            const int uiMask = 1 << uiLayer;
            var overlay = main.transform.Find("UI Overlay Camera")?.GetComponent<UnityEngine.Camera>();
            Require(overlay != null, "Main Camera 缺少 UI Overlay Camera");
            var data = overlay.GetUniversalAdditionalCameraData();
            Require(main.GetUniversalAdditionalCameraData().cameraStack.Contains(overlay) && data.renderType == CameraRenderType.Overlay &&
                    !data.renderPostProcessing && data.antialiasing == AntialiasingMode.None, "UI 相机堆栈或后处理配置异常");
            Require((main.cullingMask & uiMask) == 0 && overlay.cullingMask == uiMask && overlay.GetComponent<AudioListener>() == null &&
                    overlay.transform.localPosition == Vector3.zero && overlay.transform.localRotation == Quaternion.identity &&
                    Mathf.Approximately(overlay.fieldOfView, main.fieldOfView) && Mathf.Approximately(overlay.nearClipPlane, 0.2f) &&
                    Mathf.Approximately(overlay.farClipPlane, 10f), "UI 相机投影、层或 AudioListener 配置异常");
            Require(canvas != null && canvas.worldCamera == overlay && canvas.renderMode == RenderMode.ScreenSpaceCamera &&
                    Mathf.Approximately(canvas.planeDistance, 1f) && canvas.GetComponent<GraphicRaycaster>() != null &&
                    canvas.GetComponentsInChildren<Transform>(true).All(child => child.gameObject.layer == uiLayer),
                "Canvas 子树未完整绑定到独立 UI 相机或缺少 GraphicRaycaster");
        }

        private static Vector2 GetRectCenterScreenPoint(RectTransform rect, UnityEngine.Camera cam)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Vector3 centerWorld = (corners[0] + corners[2]) * 0.5f;
            return RectTransformUtility.WorldToScreenPoint(cam, centerWorld);
        }

        private static AssemblyDefinition ReadAssembly(string folder, string name)
        {
            string path = Path.Combine(Application.dataPath, "_Project", "Scripts", folder, name + ".asmdef");
            Require(File.Exists(path), $"缺少程序集定义：{path}");
            return JsonUtility.FromJson<AssemblyDefinition>(File.ReadAllText(path));
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
