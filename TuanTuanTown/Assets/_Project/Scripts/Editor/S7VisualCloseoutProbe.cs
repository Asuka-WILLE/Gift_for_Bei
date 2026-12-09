using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using TuanTuanTown.Core;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.Sandbox.S7;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.TuanziVisual;
using TuanTuanTown.UIAudioPolish;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TuanTuanTown.Editor
{
    /// <summary>
    /// S7 视觉收尾只读探针（Play 模式）。
    ///
    /// * 入口 <see cref="VerifyInPlayModeFromBatchMode"/> 打开真实的 <c>Town_S7.unity</c> 后进入 Play 模式；
    ///   跨域重载用 <see cref="SessionState"/> + <see cref="InitializeOnLoadMethod"/> 续跑，
    ///   驱动用 <see cref="EditorApplication.CallbackFunction"/>（不能用 System.Action，类型不兼容）。
    /// * 全程只读：不保存场景、不调用存档、不改任何生产代码；运行期改动（镜头 / HUD / 雾 / 固定步长）在本轮内复原。
    /// * 任务一：发布既有 <see cref="TuanziGrabStateChangedEvent"/>，用真实 <c>Renderer.enabled</c> 与
    ///   <c>GetPropertyBlock</c> 的 <c>_BaseColor</c> alpha（参照 BuildingDropZone.ApplyVisuals）测
    ///   默认隐藏 → 抓起中间 / 稳定 → 释放中间 / 最终隐藏。
    /// * 任务二：复用 S7AutomatedReview.Captures 的 SpawnDressed 思路，5 套职业 / 12 件配饰挂点与可见性，
    ///   并对 Work / Run 两个姿态做「非静止」抽样与近照。
    /// * 任务三：可选 TMP 实机探针（Microsoft YaHei 动态字体 → TMP_FontAsset + TryAddCharacters），
    ///   CozyUiTheme 的 SDF child 与无 override 的 uGUI 对照出图。TMP Essentials 未导入时只跳过 SDF。
    /// * 输出：<c>ReviewCaptures/S7Closeout/</c> 或环境变量 <c>TTT_S7_VISUAL_DIR</c>；脚本自行 EditorApplication.Exit。
    /// </summary>
    public static class S7VisualCloseoutProbe
    {
        private const int Width = 1280;
        private const int Height = 720;

        private const string RunFlag = "TTT_S7_VISUAL_PROBE_ACTIVE";
        private const string PhaseKey = "TTT_S7_VISUAL_PROBE_PHASE";
        private const string OutputKey = "TTT_S7_VISUAL_PROBE_OUTPUT";
        private const string PassKey = "TTT_S7_VISUAL_PROBE_PASS";
        private const string FailKey = "TTT_S7_VISUAL_PROBE_FAIL";
        private const string SkipKey = "TTT_S7_VISUAL_PROBE_SKIP";
        private const string ErrorKey = "TTT_S7_VISUAL_PROBE_ERRORS";
        private const string ExitCodeKey = "TTT_S7_VISUAL_PROBE_EXITCODE";
        private const string ReportKey = "TTT_S7_VISUAL_PROBE_REPORTED";

        private const string EnvOutput = "TTT_S7_VISUAL_DIR";
        private const string EnvFixedStep = "TTT_S7_VISUAL_FIXED_DT";   // "0" 关闭固定步长（batch dt 很大时可能观测不到中间态）
        private const string EnvTmpSkip = "TTT_S7_TMP_SKIP";          // "1" 强制跳过 SDF 探针
        private const string EnvTmpRequire = "TTT_S7_TMP_REQUIRE";    // "1" TMP 未配置时把跳过升级为失败

        private const string ReportName = "S7Closeout_Report.md";
        private const string ShotZoneGrabMid = "S7Closeout_01_DropZone_GrabMid.png";
        private const string ShotZoneGrabStable = "S7Closeout_02_DropZone_GrabStable.png";
        private const string ShotZoneReleaseMid = "S7Closeout_03_DropZone_ReleaseMid.png";
        private const string ShotWorkPose = "S7Closeout_04_Pack2_5Professions_WorkPose.png";
        private const string ShotRunPose = "S7Closeout_05_Pack2_5Professions_RunPose.png";
        private const string ShotTmp = "S7Closeout_06_TmpSdf_vs_uGUI.png";

        private const string TmpSampleText = "团团镇视觉收尾：中文无缺字验证ABC123";
        private const string TmpFontName = "Microsoft YaHei";
        private const int GalleryLayer = 30;
        private const int UiLayer = 5;
        private const int MaxPhaseTicks = 900;
        private const int WaitTicks = 20000;
        private const int MaxZoneAttempts = 3;

        private enum Phase
        {
            WaitPlay = 0,
            WaitTown = 1,
            Settle = 2,
            ZoneDefault = 3,
            ZoneCycle = 4,
            Portraits = 5,
            Tmp = 6,
            StopPlay = 7,
            Exit = 8
        }

        private enum ZoneSub
        {
            Grab = 0,
            Release = 1,
            Done = 2
        }

        private sealed class ZoneSample
        {
            public int Frame;
            public float Dt;
            public bool Enabled;
            public float BaseAlpha;
            public float HighlightAlpha;
            public float Highlight;
        }

        private sealed class ZoneTrack
        {
            public BuildingDropZone Zone;
            public Renderer Ring;
            public string Label;
            public float TargetAlpha;
            public readonly List<ZoneSample> Samples = new List<ZoneSample>();

            public ZoneSample Latest => Samples[Samples.Count - 1];
        }

        private sealed class PoseSample
        {
            public string State;
            public int Hash;
            public float NormalizedTime;
            public Vector3[] Positions;
        }

        private sealed class WorkerProbe
        {
            public TuanziAIController Worker;
            public Transform[] Transforms;
            public string Label;
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int HighlightColorId = Shader.PropertyToID("_HighlightColor");
        private static readonly int HighlightAmountId = Shader.PropertyToID("_HighlightAmount");

        private static readonly (TuanziProfessionId profession, string workplace, float x, float y, float yaw)[] PortraitCast =
        {
            (TuanziProfessionId.Scholar, "B_ResearchInstitute", -1.75f, 1.85f, 165f),
            (TuanziProfessionId.Cowboy, "B_DairyRanch", 0f, 1.85f, 164f),
            (TuanziProfessionId.Artisan, "B_CraftWorkshop", 1.75f, 1.85f, 166f),
            (TuanziProfessionId.Patissier, "B_MilkTeaShop", -1.75f, 0f, 165f),
            (TuanziProfessionId.Clerk, "B_CornerCafe", 0f, 0f, 155f),
            (TuanziProfessionId.Clerk, "B_ConvenienceStore", 1.75f, 0f, 25f)
        };

        // 状态机（静态字段会在域重载时清空，跨重载只依赖 SessionState + 场景对象重新获取）
        private static EditorApplication.CallbackFunction _tick;
        private static bool _hooked;
        private static Phase _phase;
        private static int _phaseTicks;
        private static string _output;
        private static readonly List<string> _lines = new List<string>();
        private static readonly HashSet<string> _generated = new HashSet<string>();
        private static readonly List<string> _errorSamples = new List<string>();

        private static TownS7Controller _town;
        private static UnityEngine.Camera _camera;
        private static bool _cameraControllerWasEnabled;
        private static bool _hudWasVisible;
        private static bool _previousFog;
        private static int _previousCaptureFramerate;
        private static int _appliedCaptureFramerate;
        private static bool _fixedStepApplied;

        // 任务一
        private static readonly List<ZoneTrack> _zones = new List<ZoneTrack>();
        private static ZoneTrack _primaryZone;
        private static ZoneSub _zoneSub;
        private static int _zoneAttempt;
        private static int _zoneCycleTicks;
        private static int _zoneGrabCount;
        private static int _zoneStableFrames;
        private static int _zoneHiddenFrames;
        private static bool _zoneGrabMid;
        private static bool _zoneStableShot;
        private static bool _zoneReleaseMid;
        private static GameObject _grabProxy;

        // 任务二
        private static readonly List<GameObject> _spawned = new List<GameObject>();
        private static readonly List<Object> _created = new List<Object>();

        [MenuItem("TuanTuanTown/S7/3. Visual Closeout Probe (Play Mode · Read Only)", false, 93)]
        public static void VerifyInPlayModeFromBatchMode()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[S7Closeout] 探针必须在编辑器非 Play 状态下启动。");
                EditorApplication.Exit(2);
                return;
            }

            _output = ResolveOutputDirectory();
            try
            {
                Directory.CreateDirectory(_output);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[S7Closeout] 无法创建输出目录 {_output}：{ex.Message}");
                EditorApplication.Exit(3);
                return;
            }

            SessionState.SetBool(RunFlag, true);
            SessionState.SetString(OutputKey, _output);
            SessionState.SetInt(PhaseKey, (int)Phase.WaitPlay);
            SessionState.SetInt(PassKey, 0);
            SessionState.SetInt(FailKey, 0);
            SessionState.SetInt(SkipKey, 0);
            SessionState.SetInt(ErrorKey, 0);
            SessionState.SetInt(ExitCodeKey, 0);
            SessionState.SetBool(ReportKey, false);

            try
            {
                EditorSceneManager.OpenScene(S7SandboxSetup.TownScenePath, OpenSceneMode.Single);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[S7Closeout] 无法打开 {S7SandboxSetup.TownScenePath}：{ex.Message}");
                SessionState.EraseBool(RunFlag);
                EditorApplication.Exit(4);
                return;
            }

            Hook();
            Debug.Log($"[S7Closeout] 已打开 {S7SandboxSetup.TownScenePath}，进入 Play 模式；输出目录 {_output}");
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void OnDomainLoaded()
        {
            if (!SessionState.GetBool(RunFlag, false)) return;
            Hook();
        }

        private static void Hook()
        {
            if (_hooked) return;
            _hooked = true;
            _phase = (Phase)SessionState.GetInt(PhaseKey, (int)Phase.WaitPlay);
            _phaseTicks = 0;
            _tick = Tick;
            EditorApplication.update += _tick;
            Application.logMessageReceived += OnLog;
        }

        private static void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            Bump(ErrorKey);
            if (_errorSamples.Count < 8) _errorSamples.Add($"{type}: {message}");
        }

        // ---------------------------------------------------------------------------------------
        // 驱动
        // ---------------------------------------------------------------------------------------

        private static void Tick()
        {
            if (_phase == Phase.Exit) return;
            _phaseTicks++;
            try
            {
                switch (_phase)
                {
                    case Phase.WaitPlay: StepWaitPlay(); break;
                    case Phase.WaitTown: StepWaitTown(); break;
                    case Phase.Settle: StepSettle(); break;
                    case Phase.ZoneDefault: StepZoneDefault(); break;
                    case Phase.ZoneCycle: StepZoneCycle(); break;
                    case Phase.Portraits: StepPortraits(); break;
                    case Phase.Tmp: StepTmp(); break;
                    case Phase.StopPlay: StepStopPlay(); break;
                }
            }
            catch (Exception ex)
            {
                Check($"{_phase} 阶段异常", false, $"{ex.GetType().Name}: {ex.Message}");
                Debug.LogWarning($"[S7Closeout] {_phase} 阶段异常\n{ex}");
                if (_phase == Phase.StopPlay) ExitNow();
                else Advance();
            }
        }

        private static void Advance()
        {
            switch (_phase)
            {
                case Phase.WaitPlay: _phase = Phase.WaitTown; break;
                case Phase.WaitTown: _phase = Phase.Settle; break;
                case Phase.Settle: _phase = Phase.ZoneDefault; break;
                case Phase.ZoneDefault: _phase = Phase.ZoneCycle; break;
                case Phase.ZoneCycle: _phase = Phase.Portraits; break;
                case Phase.Portraits: _phase = Phase.Tmp; break;
                case Phase.Tmp: _phase = Phase.StopPlay; break;
                case Phase.StopPlay: _phase = Phase.Exit; break;
                default: _phase = Phase.Exit; break;
            }
            _phaseTicks = 0;
            SessionState.SetInt(PhaseKey, (int)_phase);
        }

        private static void StepWaitPlay()
        {
            if (EditorApplication.isPlaying)
            {
                Advance();
                return;
            }

            if (_phaseTicks > WaitTicks)
            {
                Check("进入 Play 模式", false, $"{_phaseTicks} 次编辑器更新后仍未进入 Play 模式");
                _phase = Phase.StopPlay;
                _phaseTicks = 0;
                SessionState.SetInt(PhaseKey, (int)_phase);
            }
        }

        private static void StepWaitTown()
        {
            if (!EditorApplication.isPlaying)
            {
                if (_phaseTicks > 200)
                {
                    Check("Play 模式保持", false, "等待 Town_S7 初始化期间退出了 Play 模式");
                    _phase = Phase.StopPlay;
                    _phaseTicks = 0;
                    SessionState.SetInt(PhaseKey, (int)_phase);
                }
                return;
            }

            _town = Object.FindObjectOfType<TownS7Controller>();
            bool ready = _town != null && _town.Hud != null && _town.Tuanzis != null && _town.Tuanzis.Count > 0;
            if (!ready)
            {
                if (_phaseTicks > MaxPhaseTicks)
                {
                    Check("Town_S7 已初始化", false, _town == null
                        ? "场景中没有 TownS7Controller"
                        : $"HUD={_town.Hud != null}，居民={(_town.Tuanzis == null ? -1 : _town.Tuanzis.Count)}");
                    Advance();
                }
                return;
            }

            _camera = _town.CameraController.ControlledCamera;
            Check("Town_S7 已初始化", true,
                $"场景 {SceneManager.GetActiveScene().name}，居民 {_town.Tuanzis.Count}，建筑 {_town.GridBuilding.BuildingCount}，HUD 画布 {_town.Hud.Canvas.renderMode}");
            Advance();
        }

        private static void StepSettle()
        {
            if (_phaseTicks < 20) return;

            bool device = GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset &&
                          SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            Check("实机图形设备", device,
                $"{SystemInfo.graphicsDeviceName} · {SystemInfo.graphicsDeviceType} · {SystemInfo.graphicsDeviceVersion} · 管线 " +
                $"{(GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.name : "none")}");
            Check("Play 场景为 Town_S7", SceneManager.GetActiveScene().path == S7SandboxSetup.TownScenePath, SceneManager.GetActiveScene().path);

            // 运行期只读准备：冻结输入驱动镜头、隐藏 HUD、关闭雾、收紧步长以便观测淡入中间态。
            _cameraControllerWasEnabled = _town.CameraController.enabled;
            _town.CameraController.enabled = false;
            _hudWasVisible = _town.Hud.IsVisible;
            _town.Hud.SetVisible(false);
            _previousFog = RenderSettings.fog;
            RenderSettings.fog = false;
            _previousCaptureFramerate = Time.captureFramerate;
            _fixedStepApplied = !string.Equals(Environment.GetEnvironmentVariable(EnvFixedStep), "0", StringComparison.Ordinal);
            if (_fixedStepApplied)
            {
                _appliedCaptureFramerate = 120;
                Time.captureFramerate = _appliedCaptureFramerate;
            }

            Section("任务一 · 光圈显隐（TuanziGrabStateChangedEvent + Renderer.enabled + MPB alpha）");
            Advance();
        }

        // ---------------------------------------------------------------------------------------
        // 任务一：光圈显隐
        // ---------------------------------------------------------------------------------------

        private static void StepZoneDefault()
        {
            if (_phaseTicks == 1)
            {
                BuildZoneTracks();
                if (_zones.Count == 0)
                {
                    Check("任务一·光圈对象", false, "Town_S7 中没有可用的 BuildingDropZone（建筑存活且带 DropRingVisual）");
                    _zoneSub = ZoneSub.Done;
                    Advance();
                    return;
                }
            }

            if (_phaseTicks < 6)
            {
                RecordZoneSamples();
                return;
            }

            int hidden = _zones.Count(track => !track.Latest.Enabled);
            float maxAlpha = _zones.Max(track => track.Latest.BaseAlpha);
            Check("任务一·默认隐藏", hidden == _zones.Count && maxAlpha < 0.02f,
                $"{hidden}/{_zones.Count} 个光圈 Renderer.enabled=false，MPB _BaseColor.a 最大 {maxAlpha:F3}（代表 {_primaryZone.Label}）");

            _grabProxy = _town.Tuanzis[0].gameObject;
            _zoneAttempt = 1;
            StartZoneCycle();
            Advance();
        }

        private static void StartZoneCycle()
        {
            foreach (var track in _zones) track.Samples.Clear();
            _zoneGrabMid = false;
            _zoneStableShot = false;
            _zoneReleaseMid = false;
            _zoneStableFrames = 0;
            _zoneHiddenFrames = 0;
            _zoneCycleTicks = 0;
            _zoneGrabCount = 0;
            _zoneSub = ZoneSub.Grab;
            FrameZoneCamera(_primaryZone);
            EventBus.Publish(new TuanziGrabStateChangedEvent(_grabProxy, true));
        }

        private static void StepZoneCycle()
        {
            if (_zoneSub == ZoneSub.Done)
            {
                Advance();
                return;
            }

            RecordZoneSamples();
            _zoneCycleTicks++;
            var sample = _primaryZone.Latest;
            float target = _primaryZone.TargetAlpha;

            if (_zoneSub == ZoneSub.Grab)
            {
                if (!_zoneGrabMid && sample.Enabled && sample.BaseAlpha > 0.35f * target && sample.BaseAlpha < 0.9f * target)
                {
                    Capture(_camera, ShotZoneGrabMid);
                    _zoneGrabMid = true;
                }

                _zoneStableFrames = AllZones(track => track.Latest.Enabled &&
                                                     Mathf.Abs(track.Latest.BaseAlpha - track.TargetAlpha) < 0.02f)
                    ? _zoneStableFrames + 1
                    : 0;

                if (_zoneStableFrames >= 3)
                {
                    _zoneGrabCount = _primaryZone.Samples.Count;
                    int visible = _zones.Count(track => track.Latest.Enabled);
                    Check("任务一·抓起稳定", visible == _zones.Count,
                        $"{visible}/{_zones.Count} 个光圈 enabled=true，_BaseColor.a≈{_primaryZone.Latest.BaseAlpha:F3}（目标 {target:F3}），" +
                        $"稳定帧 {_zoneStableFrames}，代表 dt={_primaryZone.Latest.Dt:F4}s");
                    if (!_zoneStableShot)
                    {
                        Capture(_camera, ShotZoneGrabStable);
                        _zoneStableShot = true;
                    }
                    EventBus.Publish(new TuanziGrabStateChangedEvent(_grabProxy, false));
                    _zoneSub = ZoneSub.Release;
                    _zoneStableFrames = 0;
                    _zoneHiddenFrames = 0;
                }
                else if (_zoneCycleTicks > MaxPhaseTicks)
                {
                    _zoneGrabCount = _primaryZone.Samples.Count;
                    Check("任务一·抓起稳定", false, $"{_zoneCycleTicks} 帧内未到达稳定可见态（代表 alpha={sample.BaseAlpha:F3} / 目标 {target:F3}）");
                    EventBus.Publish(new TuanziGrabStateChangedEvent(_grabProxy, false));
                    _zoneSub = ZoneSub.Release;
                    _zoneHiddenFrames = 0;
                }
                return;
            }

            if (!_zoneReleaseMid && sample.Enabled && sample.BaseAlpha > 0.2f * target && sample.BaseAlpha < 0.75f * target)
            {
                Capture(_camera, ShotZoneReleaseMid);
                _zoneReleaseMid = true;
            }

            _zoneHiddenFrames = AllZones(track => !track.Latest.Enabled) ? _zoneHiddenFrames + 1 : 0;
            if (_zoneHiddenFrames < 3)
            {
                if (_zoneCycleTicks > MaxPhaseTicks * 2)
                {
                    Check("任务一·最终隐藏", false, $"{_zoneCycleTicks} 帧内仍有 {_zones.Count(track => track.Latest.Enabled)} 个光圈可见");
                    FinishZoneTask();
                }
                return;
            }

            // 中间态断言只在最后一轮记录：batch dt 过大时先收紧步长重试，避免把重试前的观测写成 FAIL。
            bool needRetry = (!_zoneGrabMid || !_zoneReleaseMid || CountIntermediate(true) == 0 || CountIntermediate(false) == 0) &&
                             _zoneAttempt < MaxZoneAttempts && _fixedStepApplied;
            if (needRetry)
            {
                _zoneAttempt++;
                _appliedCaptureFramerate = _zoneAttempt == 2 ? 480 : 1200;
                Time.captureFramerate = _appliedCaptureFramerate;
                Debug.LogWarning($"[S7Closeout] 未观测到中间态，步长收紧到第 {_zoneAttempt} 档后重试（captureFramerate={Time.captureFramerate}）");
                StartZoneCycle();
                return;
            }

            int frames = _primaryZone.Samples.Select(item => item.Frame).Distinct().Count();
            Check("任务一·抓起中间态", CountIntermediate(true) > 0 && _zoneGrabMid,
                $"抓起阶段采样 {frames} 个真实游戏帧，dt 范围 {MinDt():F4}~{MaxDt():F4}s，" +
                $"中间态帧 {CountIntermediate(true)} 个，样张 alpha={GrabMidAlpha():F3}，尝试 {_zoneAttempt} 轮");
            Check("任务一·释放中间态", CountIntermediate(false) > 0 && _zoneReleaseMid,
                $"释放阶段中间态帧 {CountIntermediate(false)} 个，样张 alpha={ReleaseMidAlpha():F3}");
            Check("任务一·最终隐藏", true,
                $"{_zones.Count}/{_zones.Count} 个光圈 Renderer.enabled=false，ComputeShouldBeVisible=false=" +
                $"{_zones.All(track => !track.Zone.ComputeShouldBeVisible())}");

            FinishZoneTask();
        }

        private static void FinishZoneTask()
        {
            _zoneSub = ZoneSub.Done;
            RestoreFixedStep();
            Advance();
        }

        private static void BuildZoneTracks()
        {
            _zones.Clear();
            _primaryZone = null;
            foreach (var zone in Object.FindObjectsOfType<BuildingDropZone>(true))
            {
                if (zone == null || !zone.isActiveAndEnabled || zone.RingRenderer == null) continue;
                if (!TownBuildingRegistry.IsAlive(zone.Building) || zone.Building.IsHiddenForRelocation) continue;
                var track = new ZoneTrack
                {
                    Zone = zone,
                    Ring = zone.RingRenderer,
                    Label = $"{zone.Building.BuildingId}#{zone.Building.InstanceId}",
                    TargetAlpha = ReadIdleAlpha(zone)
                };
                _zones.Add(track);
            }

            _primaryZone = _zones.FirstOrDefault(track => track.Zone.Building.BuildingId == "B_TownPlaza") ?? _zones.FirstOrDefault();
        }

        private static float ReadIdleAlpha(BuildingDropZone zone)
        {
            try
            {
                var serialized = new SerializedObject(zone);
                var property = serialized.FindProperty("idleColor");
                if (property != null) return Mathf.Clamp01(property.colorValue.a);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[S7Closeout] 读取 idleColor 失败：{ex.Message}");
            }
            return 0.85f;
        }

        private static void RecordZoneSamples()
        {
            foreach (var track in _zones)
            {
                var block = new MaterialPropertyBlock();
                track.Ring.GetPropertyBlock(block);
                track.Samples.Add(new ZoneSample
                {
                    Frame = Time.frameCount,
                    Dt = Time.unscaledDeltaTime,
                    Enabled = track.Ring.enabled,
                    BaseAlpha = block.GetColor(BaseColorId).a,
                    HighlightAlpha = block.GetColor(HighlightColorId).a,
                    Highlight = block.GetFloat(HighlightAmountId)
                });
            }
        }

        private static bool AllZones(Func<ZoneTrack, bool> predicate) => _zones.Count > 0 && _zones.All(predicate);

        private static float MinDt() => _primaryZone.Samples.Count == 0 ? 0f : _primaryZone.Samples.Min(item => item.Dt);

        private static float MaxDt() => _primaryZone.Samples.Count == 0 ? 0f : _primaryZone.Samples.Max(item => item.Dt);

        private static int CountIntermediate(bool grab)
        {
            float target = _primaryZone.TargetAlpha;
            int from = grab ? 0 : Mathf.Clamp(_zoneGrabCount, 0, _primaryZone.Samples.Count);
            int to = grab ? Mathf.Clamp(_zoneGrabCount, 0, _primaryZone.Samples.Count) : _primaryZone.Samples.Count;
            int count = 0;
            for (int i = from; i < to; i++)
            {
                var item = _primaryZone.Samples[i];
                if (item.Enabled && item.BaseAlpha > 0.02f && item.BaseAlpha < 0.98f * target) count++;
            }
            return count;
        }

        private static float GrabMidAlpha()
        {
            float target = _primaryZone.TargetAlpha;
            int to = Mathf.Clamp(_zoneGrabCount, 0, _primaryZone.Samples.Count);
            for (int i = 0; i < to; i++)
            {
                var item = _primaryZone.Samples[i];
                if (item.Enabled && item.BaseAlpha > 0.35f * target && item.BaseAlpha < 0.9f * target) return item.BaseAlpha;
            }
            return -1f;
        }

        private static float ReleaseMidAlpha()
        {
            float target = _primaryZone.TargetAlpha;
            for (int i = Mathf.Clamp(_zoneGrabCount, 0, _primaryZone.Samples.Count); i < _primaryZone.Samples.Count; i++)
            {
                var item = _primaryZone.Samples[i];
                if (item.Enabled && item.BaseAlpha > 0.2f * target && item.BaseAlpha < 0.75f * target) return item.BaseAlpha;
            }
            return -1f;
        }

        private static void FrameZoneCamera(ZoneTrack track)
        {
            Vector3 center = track.Zone.CenterPosition;
            _camera.orthographic = false;
            _camera.fieldOfView = 36f;
            _camera.transform.position = center + new Vector3(0f, 6.2f, -8.4f);
            _camera.transform.LookAt(center + new Vector3(0f, 0.35f, 0f));
        }

        // ---------------------------------------------------------------------------------------
        // 任务二：职业配饰与姿态
        // ---------------------------------------------------------------------------------------

        private static void StepPortraits()
        {
            Section("任务二 · Pack2 职业配饰挂点与 Work / Run 姿态抽样");
            var pack2 = S7SandboxSetup.Asset<GridBuildingCatalogSO>(S7SandboxSetup.Pack2CatalogPath);
            var expected = new HashSet<string>();
            var socketByAccessory = new Dictionary<string, string>();
            foreach (var entry in pack2.accessories)
            {
                if (entry == null || entry.prefab == null) continue;
                expected.Add(entry.prefab.name);
                socketByAccessory[entry.prefab.name] = entry.socketType;
            }

            var stage = new GameObject("S7Closeout Portrait Stage");
            stage.transform.SetParent(null, false);
            _spawned.Add(stage);
            float stageZ = ResolveStageZ();

            var probes = new List<WorkerProbe>();
            for (int i = 0; i < PortraitCast.Length; i++)
            {
                var cast = PortraitCast[i];
                // 先在 NavMesh 上实例化（避免 NavMeshAgent 创建告警），冻结后再抬到摄影位。
                Vector3 ground = new Vector3(cast.x, 0f, stageZ);
                if (NavMesh.SamplePosition(ground, out NavMeshHit hit, 3f, NavMesh.AllAreas)) ground = hit.position;
                var worker = SpawnDressed(stage.transform, ground, cast.yaw, cast.profession, cast.workplace, i);
                probes.Add(new WorkerProbe
                {
                    Worker = worker,
                    Transforms = worker.GetComponentsInChildren<Transform>(true),
                    Label = $"{cast.profession}@{cast.workplace}"
                });
            }

            for (int i = 0; i < probes.Count; i++)
            {
                var probe = probes[i];
                var cast = PortraitCast[i];
                // 冻结自主 AI（仅探针自己生成的实例），避免走动/换姿态干扰抽样与近照。
                probe.Worker.enabled = false;
                if (probe.Worker.Agent != null) probe.Worker.Agent.enabled = false;
                probe.Worker.transform.position = new Vector3(cast.x, cast.y, stageZ);
                foreach (var child in probe.Worker.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = GalleryLayer;
                var animator = probe.Worker.VisualFacade.Animator;
                if (animator != null)
                {
                    if (!animator.isInitialized) animator.Rebind();
                    animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                }
                probe.Transforms = probe.Worker.GetComponentsInChildren<Transform>(true);
            }

            // 挂点与可见性
            var worn = new HashSet<string>();
            var socketFailures = new List<string>();
            foreach (var probe in probes)
            {
                foreach (var child in probe.Worker.GetComponentsInChildren<Transform>(true))
                {
                    if (!expected.Contains(child.name)) continue;
                    bool attached = child.localPosition.sqrMagnitude < 0.0001f && child.localScale == Vector3.one;
                    bool visible = child.GetComponentsInChildren<Renderer>(true).Any(renderer => renderer.enabled && renderer.gameObject.activeInHierarchy);
                    bool onSocket = child.parent != null && socketByAccessory.TryGetValue(child.name, out string socketType) &&
                                    child.parent.name.IndexOf(socketType, StringComparison.OrdinalIgnoreCase) >= 0;
                    if (attached && visible && onSocket) worn.Add(child.name);
                    else socketFailures.Add($"{child.name}(贴合={attached}, 可见={visible}, 挂点={(child.parent != null ? child.parent.name : "null")})");
                }
            }

            Check("任务二·12 件配饰上身", worn.Count == 12 && worn.SetEquals(expected),
                $"上身 {worn.Count}/{expected.Count} 件；缺失 {string.Join(", ", expected.Except(worn))}" +
                (socketFailures.Count > 0 ? $"；异常 {string.Join(", ", socketFailures)}" : string.Empty));
            Check("任务二·头 / 手持挂点齐备", probes.All(probe => probe.Worker.Wardrobe.HasEquippedAccessoryOnSocket("Head") &&
                                                              probe.Worker.Wardrobe.HasEquippedAccessoryOnSocket("Hand_R")),
                $"6 名团子（5 套职业）Head / Hand_R 均有装备");

            // 枚举与 Animator 状态检查
            var animator0 = probes[0].Worker.VisualFacade.Animator;
            var states = Enum.GetValues(typeof(TuanziVisualFacade.TuanziAnimState)).Cast<TuanziVisualFacade.TuanziAnimState>().ToArray();
            var present = animator0 == null
                ? Array.Empty<string>()
                : states.Where(state => animator0.HasState(0, Animator.StringToHash(state.ToString()))).Select(state => state.ToString()).ToArray();
            Check("任务二·动画状态枚举", animator0 != null && animator0.runtimeAnimatorController != null && present.Contains("Work") && present.Contains("Run"),
                $"TuanziAnimState 共 {states.Length} 项，控制器内存在 {present.Length} 项：{string.Join("/", present)}");

            // 两个姿态的「非静止」抽样
            var report = new StringBuilder();
            bool workDynamic = true, runDynamic = true, poseDistinct = true;
            foreach (var probe in probes)
            {
                var workA = SamplePose(probe, TuanziVisualFacade.TuanziAnimState.Work, 0.10f);
                var workB = SamplePose(probe, TuanziVisualFacade.TuanziAnimState.Work, 0.45f);
                var runA = SamplePose(probe, TuanziVisualFacade.TuanziAnimState.Run, 0.10f);
                var runB = SamplePose(probe, TuanziVisualFacade.TuanziAnimState.Run, 0.45f);
                float workDelta = MaxDelta(workA, workB);
                float runDelta = MaxDelta(runA, runB);
                float crossDelta = MaxDelta(workA, runA);
                if (workDelta <= 0.005f) workDynamic = false;
                if (runDelta <= 0.005f) runDynamic = false;
                if (crossDelta <= 0.005f) poseDistinct = false;
                report.Append($"{probe.Label}: Work Δ={workDelta:F3}m, Run Δ={runDelta:F3}m, 姿态差 Δ={crossDelta:F3}m；");
            }

            Check("任务二·Work 姿态非静止", workDynamic, report.ToString());
            Check("任务二·Run 姿态非静止", runDynamic, "见上一条明细（同一姿态 0.10→0.45 归一化时间的世界坐标最大位移 > 5mm）");
            Check("任务二·Work/Run 姿态可区分", poseDistinct, "见上一条明细（两种姿态在同一归一化时间的世界坐标最大位移 > 5mm）");

            // 近照：Work 与 Run 各一张
            SetupPortraitCamera(stageZ);
            foreach (var probe in probes) SamplePose(probe, TuanziVisualFacade.TuanziAnimState.Work, 0.35f);
            Capture(_camera, ShotWorkPose);
            foreach (var probe in probes) SamplePose(probe, TuanziVisualFacade.TuanziAnimState.Run, 0.30f);
            Capture(_camera, ShotRunPose);
            Check("任务二·两个姿态近照", _generated.Contains(ShotWorkPose) && _generated.Contains(ShotRunPose),
                $"{ShotWorkPose} / {ShotRunPose}");

            Advance();
        }

        private static float ResolveStageZ()
        {
            Vector3 desired = new Vector3(0f, 0f, -25f);
            if (NavMesh.SamplePosition(desired, out NavMeshHit hit, 8f, NavMesh.AllAreas)) return hit.position.z;
            return desired.z;
        }

        private static TuanziAIController SpawnDressed(Transform root, Vector3 position, float yaw,
            TuanziProfessionId profession, string workplace, int tint)
        {
            var worker = Object.Instantiate(_town.TuanziPrefab, position, Quaternion.Euler(0f, yaw, 0f), root);
            worker.EnsureInitialized(_town.Workforce.ProfessionCatalog, _town.Workforce.NeedsConfig, _town.Workforce);
            worker.VisualFacade.ConfigureAppearance($"团子 {tint + 1}", TuanziExpressionController.TuanziExpression.Happy,
                (TuanziExpressionController.CandyTintPreset)(tint % 6));
            worker.SetProfession(profession, null, false);
            worker.Wardrobe.EquipProfession(profession, workplace);
            return worker;
        }

        private static void SetupPortraitCamera(float stageZ)
        {
            _camera.orthographic = true;
            _camera.orthographicSize = 2.14f;
            _camera.transform.position = new Vector3(0f, 1.9f, stageZ - 8f);
            _camera.transform.LookAt(new Vector3(0f, 1.5f, stageZ));
            _camera.cullingMask = 1 << GalleryLayer;
            _camera.backgroundColor = new Color(0.67f, 0.79f, 0.72f);
        }

        private static PoseSample SamplePose(WorkerProbe probe, TuanziVisualFacade.TuanziAnimState state, float normalizedTime)
        {
            var facade = probe.Worker.VisualFacade;
            var animator = facade.Animator;
            facade.PlayAnimation(state, normalizedTime, 0f);
            animator.Update(0f);
            var info = animator.GetCurrentAnimatorStateInfo(0);
            var positions = new Vector3[probe.Transforms.Length];
            for (int i = 0; i < probe.Transforms.Length; i++)
            {
                var transform = probe.Transforms[i];
                positions[i] = transform != null ? transform.position : Vector3.zero;
            }
            return new PoseSample { State = state.ToString(), Hash = info.fullPathHash, NormalizedTime = info.normalizedTime, Positions = positions };
        }

        private static float MaxDelta(PoseSample a, PoseSample b)
        {
            float max = 0f;
            int count = Mathf.Min(a.Positions.Length, b.Positions.Length);
            for (int i = 0; i < count; i++) max = Mathf.Max(max, Vector3.Distance(a.Positions[i], b.Positions[i]));
            return max;
        }

        // ---------------------------------------------------------------------------------------
        // 任务三：TMP 实机探针（可选）
        // ---------------------------------------------------------------------------------------

        private static void StepTmp()
        {
            Section("任务三 · TMP 中文字体实机探针");
            bool forceSkip = string.Equals(Environment.GetEnvironmentVariable(EnvTmpSkip), "1", StringComparison.Ordinal);
            bool require = string.Equals(Environment.GetEnvironmentVariable(EnvTmpRequire), "1", StringComparison.Ordinal);
            var settings = Resources.Load<TMP_Settings>("TMP Settings");
            Shader sdfShader = Shader.Find("TextMeshPro/Distance Field");
            bool configured = settings != null && sdfShader != null;

            Font osFont = null;
            TMP_FontAsset fontAsset = null;
            CozyUiIconSetSO iconSet = null;
            GameObject canvasObject = null;
            GameObject cameraObject = null;
            Text sdfLabel = null, uguiLabel = null;

            try
            {
                bool installed = Font.GetOSInstalledFontNames().Any(name => string.Equals(name, TmpFontName, StringComparison.OrdinalIgnoreCase));
                Check("任务三·系统字体", installed, $"{TmpFontName} 已安装（OS 字体共 {Font.GetOSInstalledFontNames().Length} 个）");

                if (forceSkip)
                {
                    Skip("任务三·SDF 探针", $"{EnvTmpSkip}=1 强制跳过");
                }
                else if (!configured)
                {
                    string reason = $"TMP Settings={(settings != null ? "已导入" : "未导入")}，TextMeshPro/Distance Field={(sdfShader != null ? "存在" : "缺失")}；" +
                                    "需由主控在隔离测试中临时导入 TMP Essentials，本探针不写 Assets";
                    if (require) Check("任务三·SDF 探针", false, reason + $"（{EnvTmpRequire}=1）");
                    else Skip("任务三·SDF 探针", reason);
                }
                else
                {
                    string sourcePath = Environment.GetEnvironmentVariable("TTT_S7_TMP_FONT_ASSET");
                    osFont = string.IsNullOrWhiteSpace(sourcePath)
                        ? Font.CreateDynamicFontFromOSFont(TmpFontName, 48)
                        : AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
                    if (osFont == null) throw new InvalidOperationException($"无法加载 TMP 探针字体 {sourcePath ?? TmpFontName}");
                    fontAsset = TMP_FontAsset.CreateFontAsset(osFont);
                    if (fontAsset == null) throw new InvalidOperationException($"无法从 {osFont.name} 生成 SDF 字库。请导入启用 Include Font Data 的 TTF，并通过 TTT_S7_TMP_FONT_ASSET 指定。");
                    var unicodes = TmpSampleText.Select(character => (uint)character).Distinct().ToArray();
                    bool added = fontAsset.TryAddCharacters(unicodes, out uint[] missing);
                    Check("任务三·SDF 中文无缺字（字形表）", added && (missing == null || missing.Length == 0),
                        $"CreateFontAsset({osFont.name}) + TryAddCharacters({unicodes.Length} 字) = {added}，缺字 {missing?.Length ?? 0}，" +
                        $"图集 {fontAsset.atlasWidth}×{fontAsset.atlasHeight}");
                }

                // 对照画布：上排 SDF child，下排无 override 的原生 uGUI Text
                cameraObject = new GameObject("S7Closeout TmpCamera", typeof(UnityEngine.Camera), typeof(UniversalAdditionalCameraData));
                var probeCamera = cameraObject.GetComponent<UnityEngine.Camera>();
                probeCamera.clearFlags = CameraClearFlags.SolidColor;
                probeCamera.backgroundColor = new Color(0.93f, 0.90f, 0.84f);
                probeCamera.cullingMask = 1 << UiLayer;
                probeCamera.nearClipPlane = 0.05f;
                probeCamera.farClipPlane = 20f;
                probeCamera.fieldOfView = 60f;

                canvasObject = new GameObject("S7Closeout TmpCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvasObject.layer = UiLayer;
                var canvas = canvasObject.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = probeCamera;
                canvas.planeDistance = 1f;
                canvas.overrideSorting = true;
                canvas.sortingOrder = 200;
                var scaler = canvasObject.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(Width, Height);
                scaler.matchWidthOrHeight = 0.5f;

                CozyUiTheme.MakePanel(canvasObject.transform, "对照面板", new Vector2(1040f, 360f), CozyUiTheme.PanelCream, true, false);
                if (fontAsset != null)
                {
                    iconSet = ScriptableObject.CreateInstance<CozyUiIconSetSO>();
                    iconSet.overrideSdfFont = fontAsset;
                    _created.Add(iconSet);
                }

                uguiLabel = CozyUiTheme.MakeLabel(canvasObject.transform, "uGUI 对照", TmpSampleText, new Vector2(980f, 120f), 34,
                    CozyUiTheme.InkText, TextAnchor.MiddleCenter, FontStyle.Normal, null);
                uguiLabel.rectTransform.anchoredPosition = new Vector2(0f, -95f);

                if (iconSet != null)
                {
                    sdfLabel = CozyUiTheme.MakeLabel(canvasObject.transform, "SDF 子对象", TmpSampleText, new Vector2(980f, 120f), 34,
                        CozyUiTheme.InkText, TextAnchor.MiddleCenter, FontStyle.Normal, iconSet);
                    sdfLabel.rectTransform.anchoredPosition = new Vector2(0f, 95f);
                }

                foreach (var child in canvasObject.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = UiLayer;

                var withText = CapturePixels(probeCamera, ShotTmp);
                int uguiVisible = uguiLabel.cachedTextGenerator.characterCountVisible;
                if (sdfLabel != null) sdfLabel.text = string.Empty;
                uguiLabel.text = string.Empty;
                var withoutText = CapturePixels(probeCamera, null);
                if (sdfLabel != null) sdfLabel.text = TmpSampleText;
                uguiLabel.text = TmpSampleText;

                int upper = CountDiff(withText, withoutText, Height / 2, Height);
                int lower = CountDiff(withText, withoutText, 0, Height / 2);
                Check("任务三·uGUI 对照渲染", lower > 300 && uguiLabel.GetType() == typeof(Text),
                    $"下排像素差 {lower}（阈值 300），类型 {uguiLabel.GetType().Name}，cachedTextGenerator 可见字符 " +
                    $"{uguiVisible}/{TmpSampleText.Length}");

                if (sdfLabel != null)
                {
                    var tmp = sdfLabel.GetComponentInChildren<TextMeshProUGUI>(true);
                    bool sdfType = sdfLabel.GetType().Name == "CozySdfLabel";
                    Check("任务三·CozyUiTheme SDF child", tmp != null && sdfType && tmp.font == fontAsset && tmp.enabled,
                        $"标签类型 {sdfLabel.GetType().Name}，TMP 子对象 {(tmp != null ? tmp.gameObject.name : "缺失")}，font==探针字库={tmp != null && tmp.font == fontAsset}");
                    if (tmp != null)
                    {
                        tmp.ForceMeshUpdate();
                        var info = tmp.textInfo;
                        int expectedVisible = TmpSampleText.Count(character => !char.IsWhiteSpace(character));
                        int visible = 0;
                        for (int i = 0; i < info.characterCount; i++)
                        {
                            if (info.characterInfo[i].elementType == TMP_TextElementType.Character && info.characterInfo[i].isVisible) visible++;
                        }
                        Check("任务三·SDF 中文无缺字（网格）", info.characterCount == TmpSampleText.Length && visible >= expectedVisible,
                            $"textInfo.characterCount={info.characterCount}/{TmpSampleText.Length}，可见字形 {visible}/{expectedVisible}");
                    }
                    Check("任务三·SDF 渲染", upper > 300, $"上排像素差 {upper}（阈值 300）");
                }
            }
            finally
            {
                if (canvasObject != null) Object.DestroyImmediate(canvasObject);
                if (cameraObject != null) Object.DestroyImmediate(cameraObject);
                if (iconSet != null) Object.DestroyImmediate(iconSet);
                if (fontAsset != null)
                {
                    if (fontAsset.material != null) Object.DestroyImmediate(fontAsset.material);
                    if (fontAsset.atlasTextures != null)
                    {
                        foreach (var atlas in fontAsset.atlasTextures) if (atlas != null) Object.DestroyImmediate(atlas);
                    }
                    Object.DestroyImmediate(fontAsset);
                }
                if (osFont != null && !EditorUtility.IsPersistent(osFont)) Object.DestroyImmediate(osFont);
            }

            Advance();
        }

        private static int CountDiff(Color32[] a, Color32[] b, int yFrom, int yTo)
        {
            int count = 0;
            for (int y = yFrom; y < yTo; y++)
            {
                int row = y * Width;
                for (int x = 0; x < Width; x++)
                {
                    var p = a[row + x];
                    var q = b[row + x];
                    if (Mathf.Abs(p.r - q.r) > 8 || Mathf.Abs(p.g - q.g) > 8 || Mathf.Abs(p.b - q.b) > 8) count++;
                }
            }
            return count;
        }

        // ---------------------------------------------------------------------------------------
        // 收尾
        // ---------------------------------------------------------------------------------------

        private static void StepStopPlay()
        {
            if (!SessionState.GetBool(ReportKey, false))
            {
                SessionState.SetBool(ReportKey, true);
                VerifyGeneratedShots();
                CleanupRuntime();
                int code = SessionState.GetInt(FailKey, 0) == 0 && SessionState.GetInt(ErrorKey, 0) == 0 ? 0 : 1;
                SessionState.SetInt(ExitCodeKey, code);
                WriteReport(code);
                if (EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.ExitPlaymode();
                return;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                if (_phaseTicks > WaitTicks) ExitNow();
                return;
            }

            ExitNow();
        }

        private static void ExitNow()
        {
            int code = SessionState.GetBool(ReportKey, false) ? SessionState.GetInt(ExitCodeKey, 1) : 1;
            _phase = Phase.Exit;
            SessionState.SetInt(PhaseKey, (int)Phase.Exit);
            SessionState.EraseBool(RunFlag);
            if (_tick != null) EditorApplication.update -= _tick;
            Application.logMessageReceived -= OnLog;
            Debug.Log($"[S7Closeout] EXIT {code} · PASS {SessionState.GetInt(PassKey, 0)} · FAIL {SessionState.GetInt(FailKey, 0)} · " +
                      $"SKIP {SessionState.GetInt(SkipKey, 0)} · UnityError {SessionState.GetInt(ErrorKey, 0)}");
            EditorApplication.Exit(code);
        }

        private static void VerifyGeneratedShots()
        {
            foreach (string name in _generated.ToArray())
            {
                string path = Path.Combine(OutputDirectory, name);
                var image = new Texture2D(2, 2);
                try
                {
                    bool ok = File.Exists(path) && image.LoadImage(File.ReadAllBytes(path)) && image.width == Width && image.height == Height;
                    var buckets = new HashSet<int>();
                    if (ok)
                    {
                        var pixels = image.GetPixels32();
                        for (int i = 0; i < pixels.Length; i += 89)
                        {
                            var pixel = pixels[i];
                            buckets.Add((pixel.r >> 4) * 256 + (pixel.g >> 4) * 16 + (pixel.b >> 4));
                        }
                    }
                    Check($"样张 {name}", ok && buckets.Count >= 3, ok ? $"{Width}×{Height}，色组 {buckets.Count}" : "文件缺失或尺寸不符");
                }
                finally
                {
                    Object.DestroyImmediate(image);
                }
            }
        }

        private static void CleanupRuntime()
        {
            try
            {
                if (_town != null)
                {
                    RestoreFixedStep();
                    RenderSettings.fog = _previousFog;
                    if (_town.CameraController != null) _town.CameraController.enabled = _cameraControllerWasEnabled;
                    if (_town.Hud != null) _town.Hud.SetVisible(_hudWasVisible);
                }
                foreach (var spawned in _spawned) if (spawned != null) Object.DestroyImmediate(spawned);
                foreach (var created in _created) if (created != null) Object.DestroyImmediate(created);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[S7Closeout] 清理运行期对象时出现非致命异常：{ex.Message}");
            }
            _spawned.Clear();
            _created.Clear();
            _zones.Clear();
        }

        private static void RestoreFixedStep()
        {
            if (!_fixedStepApplied) return;
            Time.captureFramerate = _previousCaptureFramerate;
            _fixedStepApplied = false;
        }

        private static void WriteReport(int code)
        {
            var report = new StringBuilder("# S7 视觉收尾只读探针报告\n\n");
            report.AppendLine($"- {DateTime.Now:yyyy-MM-dd HH:mm:ss} · Tuanjie {Application.unityVersion} · {SystemInfo.graphicsDeviceName} · {SystemInfo.graphicsDeviceType}");
            report.AppendLine($"- 入口 `TuanTuanTown.Editor.S7VisualCloseoutProbe.VerifyInPlayModeFromBatchMode`（Play 模式 · 只读 · 不保存场景）");
            report.AppendLine($"- 输出目录 `{OutputDirectory}`；固定步长 {(_appliedCaptureFramerate > 0 ? $"captureFramerate={_appliedCaptureFramerate}（已复原为 {_previousCaptureFramerate}）" : "关闭")}");
            report.AppendLine();
            foreach (string line in _lines) report.AppendLine(line);
            report.AppendLine();
            report.AppendLine("## 本次样张");
            foreach (string name in _generated.OrderBy(item => item)) report.AppendLine($"- `{name}`");
            report.AppendLine();
            report.AppendLine($"## 结论：{(code == 0 ? "ALL CHECKS PASSED" : "REWORK REQUIRED")}");
            report.AppendLine();
            report.AppendLine($"- PASS {SessionState.GetInt(PassKey, 0)}，FAIL {SessionState.GetInt(FailKey, 0)}，SKIP {SessionState.GetInt(SkipKey, 0)}，" +
                              $"Unity Error / Exception / Assert {SessionState.GetInt(ErrorKey, 0)}，退出码 {code}。");
            foreach (string sample in _errorSamples) report.AppendLine($"  - {sample}");
            File.WriteAllText(Path.Combine(OutputDirectory, ReportName), report.ToString(), new UTF8Encoding(false));
        }

        // ---------------------------------------------------------------------------------------
        // 工具
        // ---------------------------------------------------------------------------------------

        private static void Section(string title) => _lines.Add($"\n## {title}");

        private static void Check(string name, bool condition, string detail)
        {
            Bump(condition ? PassKey : FailKey);
            _lines.Add($"- [{(condition ? "PASS" : "FAIL")}] **{name}** — {detail}");
            if (condition) Debug.Log($"[S7Closeout] PASS {name} · {detail}");
            else Debug.LogWarning($"[S7Closeout] FAIL {name} · {detail}");
        }

        private static void Skip(string name, string reason)
        {
            Bump(SkipKey);
            _lines.Add($"- [SKIP] **{name}** — {reason}");
            Debug.LogWarning($"[S7Closeout] SKIP {name} · {reason}");
        }

        private static void Bump(string key) => SessionState.SetInt(key, SessionState.GetInt(key, 0) + 1);

        private static string ResolveOutputDirectory()
        {
            string env = Environment.GetEnvironmentVariable(EnvOutput);
            if (!string.IsNullOrEmpty(env)) return Path.GetFullPath(env);
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "ReviewCaptures", "S7Closeout"));
        }

        private static string OutputDirectory => _output ?? (_output = SessionState.GetString(OutputKey, ResolveOutputDirectory()));

        private static void WithRenderTarget(UnityEngine.Camera camera, Action<RenderTexture> action)
        {
            var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var previous = camera.targetTexture;
            var active = RenderTexture.active;
            try
            {
                camera.targetTexture = target;
                action(target);
            }
            finally
            {
                camera.targetTexture = previous;
                RenderTexture.active = active;
                target.Release();
                Object.DestroyImmediate(target);
            }
        }

        private static Color32[] CapturePixels(UnityEngine.Camera camera, string fileName)
        {
            Color32[] result = null;
            WithRenderTarget(camera, target =>
            {
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                var pixels = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
                try
                {
                    pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
                    result = pixels.GetPixels32();
                    if (!string.IsNullOrEmpty(fileName))
                    {
                        File.WriteAllBytes(Path.Combine(OutputDirectory, fileName), pixels.EncodeToPNG());
                        _generated.Add(fileName);
                    }
                }
                finally
                {
                    Object.DestroyImmediate(pixels);
                }
            });
            return result;
        }

        private static void Capture(UnityEngine.Camera camera, string fileName) => CapturePixels(camera, fileName);
    }
}
