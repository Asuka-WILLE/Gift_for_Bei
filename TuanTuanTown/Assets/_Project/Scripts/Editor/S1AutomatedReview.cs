using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using TuanTuanTown.Camera;
using TuanTuanTown.Core;
using TuanTuanTown.Sandbox.S1;
using TuanTuanTown.TuanziVisual;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Debug = UnityEngine.Debug;

namespace TuanTuanTown.Editor
{
    /// <summary>
    /// Strict automated S1 Review Gate verifier & live URP screenshot renderer.
    /// Verifies:
    ///   1) 9-module .asmdef strict decoupling
    ///   2) URP pipeline + shader compile + v1.3 BlendShapes/Sockets/6 Animations
    ///   3) M1_Camera oblique 45 deg pitch/FOV/bounds/follow math
    ///   4) Live URP renders: 5 showcase Tuanzis, Close-Up Follow, All 8 Expressions, and 100-Tuanzi Stress Test FPS
    /// </summary>
    public static class S1AutomatedReview
    {
        private const string ReportDirRelative = "../ReviewCaptures/S1";

        [MenuItem("TuanTuanTown/S1/2. Run Automated S1 Verification & Render Previews", false, 20)]
        public static void RunVerification()
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ReportDirRelative));
            Directory.CreateDirectory(outDir);

            var sb = new StringBuilder();
            bool allPassed = true;

            void Record(string name, bool pass, string detail)
            {
                if (!pass) allPassed = false;
                string mark = pass ? "PASS" : "FAIL";
                sb.AppendLine($"- [{mark}] **{name}**: {detail}");
                Debug.Log($"[S1Review] [{mark}] {name}: {detail}");
            }

            sb.AppendLine("# S1 Automated Verification Report");
            sb.AppendLine($"- Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"- Engine: {Application.unityVersion} | Graphics: {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType})");
            sb.AppendLine();

            // 1. Verify 9 .asmdef skeletons & strict zero cross-reference rule
            VerifyAsmdefArchitecture(Record);

            // 2. Verify URP Pipeline & Custom Shaders
            var rp = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            Record("URP Pipeline Active", rp != null, rp != null ? $"{rp.name} (MSAA={rp.msaaSampleCount}x, SRPBatcher={rp.useSRPBatcher})" : "Missing URP asset");

            foreach (var shaderName in new[] { "TuanTuanTown/SoftToonLit", "TuanTuanTown/FaceDecal", "TuanTuanTown/StylizedGround" })
            {
                var sh = Shader.Find(shaderName);
                bool ok = sh != null && !ShaderUtil.ShaderHasError(sh);
                Record($"Shader `{shaderName}`", ok, sh == null ? "Not found" : (ok ? "Compiled cleanly (0 errors)" : "Has shader errors!"));
            }

            // 3. Verify PF_Tuanzi_Base.prefab (BlendShapes, Sockets, Materials, 6 Animations)
            var prefabGo = AssetDatabase.LoadAssetAtPath<GameObject>(S1SandboxSetup.PrefabPath);
            Record("Tuanzi Prefab Exists", prefabGo != null, S1SandboxSetup.PrefabPath);
            if (prefabGo != null)
            {
                var temp = UnityEngine.Object.Instantiate(prefabGo);
                var expr = temp.GetComponent<TuanziExpressionController>();
                var sockets = temp.GetComponent<TuanziSocketRig>();
                var facade = temp.GetComponent<TuanziVisualFacade>();

                expr.AutoBindRenderers();
                sockets.AutoBindSockets();
                facade.AutoBindComponents();

                bool bodyBs = HasRequiredBlendShapes(expr.BodyRenderer);
                bool faceBs = HasRequiredBlendShapes(expr.FaceDecalRenderer);
                Record("Synchronized BlendShapes (Squash/Stretch/CheekPuff)", bodyBs && faceBs, $"Body={bodyBs}, FaceDecal={faceBs}");
                Record("6 Modular Sockets Bound", sockets.AreAllSocketsBound(), "Socket_Head/Sprout/Grab/Back/Hand_L/Hand_R");

                var ctrl = facade.Animator != null ? facade.Animator.runtimeAnimatorController : null;
                int clipCount = ctrl != null ? ctrl.animationClips.Length : 0;
                Record("6 Core Animation Clips Wired", clipCount >= 6, $"Found {clipCount} clips on AnimatorController");
                UnityEngine.Object.DestroyImmediate(temp);
            }

            // 4. Open Test_S1_VisualAndCamera.unity and verify M1_Camera + Live URP Renders
            EditorSceneManager.OpenScene(S1SandboxSetup.S1ScenePath, OpenSceneMode.Single);
            var camCtrl = UnityEngine.Object.FindObjectOfType<TownCameraController>();
            var sandbox = UnityEngine.Object.FindObjectOfType<S1SandboxController>();

            Record("S1 Scene Components", camCtrl != null && sandbox != null, $"Camera={camCtrl != null}, Sandbox={sandbox != null}");

            if (camCtrl != null && sandbox != null)
            {
                camCtrl.EnsureInitialized();
                VerifyCameraMath(camCtrl, sandbox.GetHeroTuanzi(), Record);

                if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                {
                    RenderS1ReviewShots(camCtrl, sandbox, outDir, Record);
                }
                else
                {
                    Record("Visual URP Render Captures", false, "Running with -nographics; re-run without -nographics to capture real URP frames & GPU FPS.");
                }
            }

            sb.AppendLine();
            sb.AppendLine($"## Overall Result: {(allPassed ? "ALL CHECKS PASSED" : "REWORK REQUIRED")}");

            string reportPath = Path.Combine(outDir, "S1_Verification_Report.md");
            File.WriteAllText(reportPath, sb.ToString(), Encoding.UTF8);
            Debug.Log($"[S1Review] Wrote verification report to: {reportPath}");

            if (!allPassed && Application.isBatchMode)
            {
                EditorApplication.Exit(2);
            }
        }

        public static void RunFromBatchMode()
        {
            RunVerification();
        }

        public static void BuildAndVerifyFromBatchMode()
        {
            S1SandboxSetup.BuildAll();
            RunVerification();
        }

        private static void VerifyAsmdefArchitecture(Action<string, bool, string> record)
        {
            string scriptsRoot = Path.Combine(Application.dataPath, "_Project", "Scripts");
            string[] expectedFolders =
            {
                "M0_Core", "M1_Camera", "M2_TuanziVisual", "M3_GrabPhysics",
                "M4_GridBuilding", "M5_TuanziAI", "M6_EconomyProd", "M7_WorldLoop", "M8_UI_Audio_Polish"
            };

            int found = 0;
            foreach (var f in expectedFolders)
            {
                string dir = Path.Combine(scriptsRoot, f);
                if (Directory.Exists(dir) && Directory.GetFiles(dir, "*.asmdef").Length == 1)
                {
                    found++;
                }
            }
            record("9 Module .asmdef Skeletons", found == 9, $"Found {found}/9 module assemblies");

            // Check strict zero-cross-ref among M1, M2, M4, M6
            string[] isolated = { "M1_Camera", "M2_TuanziVisual", "M4_GridBuilding", "M6_EconomyProd" };
            string[] isolatedNames = { "TuanTuanTown.Camera", "TuanTuanTown.TuanziVisual", "TuanTuanTown.GridBuilding", "TuanTuanTown.EconomyProd" };
            bool isolationOk = true;
            var violations = new List<string>();

            for (int i = 0; i < isolated.Length; i++)
            {
                string[] files = Directory.GetFiles(Path.Combine(scriptsRoot, isolated[i]), "*.asmdef");
                if (files.Length == 0) { isolationOk = false; continue; }
                string json = File.ReadAllText(files[0]);
                for (int j = 0; j < isolatedNames.Length; j++)
                {
                    if (i == j) continue;
                    if (json.Contains($"\"{isolatedNames[j]}\""))
                    {
                        isolationOk = false;
                        violations.Add($"{isolated[i]} -> {isolatedNames[j]}");
                    }
                }
            }
            record("Zero Cross-Reference (M1/M2/M4/M6)", isolationOk, isolationOk ? "Verified strictly decoupled" : string.Join(", ", violations));
        }

        private static bool HasRequiredBlendShapes(SkinnedMeshRenderer smr)
        {
            if (smr == null || smr.sharedMesh == null) return false;
            var m = smr.sharedMesh;
            return m.GetBlendShapeIndex("Squash") >= 0 &&
                   m.GetBlendShapeIndex("Stretch") >= 0 &&
                   m.GetBlendShapeIndex("CheekPuff") >= 0;
        }

        private static void VerifyCameraMath(TownCameraController cam, ICameraFollowTarget hero, Action<string, bool, string> record)
        {
            cam.ResetToHomeView();
            cam.SnapImmediate();
            bool fovOk = cam.CurrentFov >= 32f && cam.CurrentFov <= 38f;
            bool defaultPitchOk = cam.CurrentPitch >= 33f && cam.CurrentPitch <= 37f;
            record("Camera Default ~35 deg Pitch & Telephoto FOV", fovOk && defaultPitchOk, $"FOV={cam.CurrentFov:F1} deg, DefaultPitch={cam.CurrentPitch:F1} deg");

            // Test zoom-in and zoom-out pitch range (30..48 deg)
            cam.SetZoomNormalized(0f);
            cam.SnapImmediate();
            float pIn = cam.CurrentPitch;
            cam.SetZoomNormalized(1f);
            cam.SnapImmediate();
            float pOut = cam.CurrentPitch;
            record("Camera Zoom Pitch Curve (30..48 deg)", Mathf.Abs(pIn - 30f) < 0.5f && Mathf.Abs(pOut - 48f) < 0.5f, $"ZoomIn={pIn:F1} deg, ZoomOut={pOut:F1} deg");

            // Test Middle-Mouse manual angle adjustment (Yaw + Pitch clamping 18..65 deg + Reset)
            cam.ResetToHomeView();
            cam.AdjustAngle(35f, -50f); // Should clamp pitch down to 18 deg
            cam.SnapImmediate();
            float pMinClamp = cam.CurrentPitch;
            float yawShifted = cam.CurrentYaw;
            cam.AdjustAngle(0f, 100f);  // Should clamp pitch up to 65 deg
            cam.SnapImmediate();
            float pMaxClamp = cam.CurrentPitch;
            cam.ResetToHomeView();
            cam.SnapImmediate();
            bool middleMouseOk = Mathf.Abs(pMinClamp - 18f) < 0.5f &&
                                 Mathf.Abs(pMaxClamp - 65f) < 0.5f &&
                                 Mathf.Abs(yawShifted - 35f) < 0.5f &&
                                 Mathf.Abs(cam.CurrentPitch - 35f) < 1.0f;
            record("Camera Middle-Mouse Angle & Clamp (18..65 deg)", middleMouseOk, $"MinClamp={pMinClamp:F1} deg, MaxClamp={pMaxClamp:F1} deg, Yaw={yawShifted:F1} deg, Reset={cam.CurrentPitch:F1} deg");

            // Test boundary clamping
            cam.SetTargetPivot(new Vector3(999f, 0f, -999f));
            cam.SnapImmediate();
            bool clamped = Mathf.Abs(cam.PivotPosition.x) <= 14.01f && Mathf.Abs(cam.PivotPosition.z) <= 14.01f;
            record("Camera Boundary Clamping", clamped, $"ClampedPivot={cam.PivotPosition}");

            // Test Follow Mode enter & exit via EventBus
            if (hero != null)
            {
                EventBus.Publish(new CameraFollowRequestedEvent(hero));
                cam.SnapImmediate();
                bool entered = cam.IsFollowing && cam.CurrentDistance < 4f && cam.CurrentPitch < 25f;
                cam.StopFollow();
                cam.SnapImmediate();
                bool exited = !cam.IsFollowing && cam.CurrentPitch >= 28f;
                record("Camera Double-Click Follow Mode", entered && exited, $"Entered={entered}, Exited={exited}");
            }

            cam.ResetToHomeView();
            cam.SnapImmediate();
        }

        private static void RenderS1ReviewShots(
            TownCameraController camCtrl,
            S1SandboxController sandbox,
            string outDir,
            Action<string, bool, string> record)
        {
            var cam = camCtrl.ControlledCamera;
            const int W = 1280;
            const int H = 720;

            // Shot 1: Default ~35 deg flatter diorama view of 5 showcase Tuanzis
            camCtrl.ResetToHomeView();
            camCtrl.SetYawDegrees(-12f);
            camCtrl.SnapImmediate();
            CaptureCameraPng(cam, W, H, Path.Combine(outDir, "Review_S1_01_Diorama5Tuanzis.png"));

            // Shot 2: Close-up Follow view of Center Milky-White Hero Tuanzi
            var hero = sandbox.GetHeroTuanzi();
            if (hero != null)
            {
                camCtrl.StartFollow(hero);
                camCtrl.SetYawDegrees(-18f);
                camCtrl.SnapImmediate();
                CaptureCameraPng(cam, W, H, Path.Combine(outDir, "Review_S1_02_CloseUpFollow.png"));
                camCtrl.StopFollow();
            }

            // Shot 3: 8-Expression Live URP 2x4 Unobstructed Studio Wall Grid
            var exprRoot = new GameObject("_Temp_8Expressions");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(S1SandboxSetup.PrefabPath);
            float faceYaw = S1SandboxSetup.DetermineFacingCameraYaw(prefab.GetComponent<TuanziVisualFacade>());
            for (int i = 0; i < 8; i++)
            {
                int col = i % 4;
                int row = i / 4;
                var go = UnityEngine.Object.Instantiate(prefab, exprRoot.transform);
                // Top row (0..3) at y=1.32, Bottom row (4..7) at y=0.0, same Z plane -> ZERO occlusion!
                go.transform.position = new Vector3((col - 1.5f) * 1.18f, (1 - row) * 1.32f, 22f);
                go.transform.rotation = Quaternion.Euler(0f, faceYaw, 0f);
                var f = go.GetComponent<TuanziVisualFacade>();
                f.ConfigureAppearance($"Expr_{i}", (TuanziExpressionController.TuanziExpression)i, TuanziExpressionController.CandyTintPreset.MilkyWhite);
            }
            var savedPos = cam.transform.position;
            var savedRot = cam.transform.rotation;
            var savedFov = cam.fieldOfView;
            cam.transform.position = new Vector3(0f, 1.38f, 15.2f);
            cam.transform.LookAt(new Vector3(0f, 1.24f, 22.0f));
            cam.fieldOfView = 26f;
            CaptureCameraPng(cam, W, H, Path.Combine(outDir, "Review_S1_03_All8Expressions.png"));
            UnityEngine.Object.DestroyImmediate(exprRoot);
            cam.transform.position = savedPos;
            cam.transform.rotation = savedRot;
            cam.fieldOfView = savedFov;

            // Shot 4: 100-Tuanzi Stress Test (Clean Non-Overlapping Grid) + GPU Render Timing Benchmark
            var stressRoot = new GameObject("_Temp_Stress100");
            int cols = 10;
            int placed = 0;
            for (int r = 0; placed < 95; r++)
            {
                for (int c = 0; c < cols && placed < 95; c++)
                {
                    float x = (c - (cols - 1) * 0.5f) * 1.65f;
                    float z = (r - 4.5f) * 1.65f;
                    if (Mathf.Abs(z) < 1.8f && Mathf.Abs(x) < 4.8f) continue;

                    float jx = Mathf.Sin(placed * 1.73f) * 0.16f;
                    float jz = Mathf.Cos(placed * 2.11f) * 0.16f;
                    var go = UnityEngine.Object.Instantiate(prefab, stressRoot.transform);
                    go.transform.position = new Vector3(x + jx, 0f, z + jz);
                    go.transform.rotation = Quaternion.Euler(0f, faceYaw + Mathf.Sin(placed * 0.91f) * 25f, 0f);
                    var f = go.GetComponent<TuanziVisualFacade>();
                    f.ConfigureAppearance($"S_{placed}", (TuanziExpressionController.TuanziExpression)(placed % 8), (TuanziExpressionController.CandyTintPreset)(placed % 6));
                    placed++;
                }
            }

            camCtrl.ResetToHomeView();
            camCtrl.SetZoomNormalized(0.75f);
            camCtrl.SetYawDegrees(-18f);
            camCtrl.SnapImmediate();

            // Warm up 5 frames then benchmark 60 full URP camera renders
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;
            for (int w = 0; w < 5; w++) cam.Render();

            var sw = Stopwatch.StartNew();
            const int benchFrames = 60;
            for (int b = 0; b < benchFrames; b++)
            {
                cam.Render();
            }
            sw.Stop();
            double avgMs = sw.Elapsed.TotalMilliseconds / benchFrames;
            double fps = 1000.0 / Math.Max(0.01, avgMs);

            SaveRenderTextureToPng(rt, Path.Combine(outDir, "Review_S1_04_Stress100Tuanzis.png"));
            cam.targetTexture = null;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(stressRoot);

            record("100-Tuanzi URP Render Benchmark (>= 60 FPS)", fps >= 60.0, $"100 Tuanzis @ {W}x{H} MSAA4x = {fps:F1} FPS ({avgMs:F2} ms/frame)");
        }

        private static void CaptureCameraPng(UnityEngine.Camera cam, int width, int height, string filePath)
        {
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            SaveRenderTextureToPng(rt, filePath);
            cam.targetTexture = prev;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
        }

        private static void SaveRenderTextureToPng(RenderTexture rt, string filePath)
        {
            var prevActive = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prevActive;

            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes(filePath, png);
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
