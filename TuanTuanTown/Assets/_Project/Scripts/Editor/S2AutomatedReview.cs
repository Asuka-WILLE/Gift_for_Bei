using System;
using System.IO;
using System.Text;
using TuanTuanTown.Camera;
using TuanTuanTown.Core;
using TuanTuanTown.GrabPhysics;
using TuanTuanTown.Sandbox.S2;
using TuanTuanTown.TuanziVisual;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace TuanTuanTown.Editor
{
    /// <summary>
    /// Strict automated S2 Review Gate verifier & live URP screenshot renderer.
    /// Verifies:
    ///   1) M3_GrabPhysics architectural isolation (Core + TuanziVisual only)
    ///   2) DropRing shader compilation (0 errors) & S2 Prefab/Scene integrity
    ///   3) Deterministic physics: Spring-damper grab + Stretch + (⊙口⊙), High-speed throw boundary bounce
    ///      (zero map escape, zero floor penetration y>=0), Impact Squash + (@_@) Dizzy + GetUp recovery
    ///   4) Drop-zone adsorption callback + EventBus notification
    ///   5) 4 live URP rendered review shots (Overview, Grab+Arc+Highlight, Impact Squash+Dizzy, Zone Adsorbed)
    /// </summary>
    public static class S2AutomatedReview
    {
        private const string ReportDirRelative = "../ReviewCaptures/S2";

        [MenuItem("TuanTuanTown/S2/2. Run Automated S2 Verification & Render Previews", false, 40)]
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
                Debug.Log($"[S2Review] [{mark}] {name}: {detail}");
            }

            sb.AppendLine("# S2 Automated Verification Report");
            sb.AppendLine($"- Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"- Engine: {Application.unityVersion} | Graphics: {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType})");
            sb.AppendLine();

            // 1. Architecture isolation audit for M3_GrabPhysics
            VerifyM3Isolation(Record);

            // 2. Shader compilation check
            var ringShader = Shader.Find("TuanTuanTown/DropRing");
            bool ringOk = ringShader != null && !ShaderUtil.ShaderHasError(ringShader);
            Record("Shader `TuanTuanTown/DropRing`", ringOk, ringShader == null ? "Missing" : (ringOk ? "Compiled cleanly (0 errors)" : "Has shader errors!"));

            // 3. Open Test_S2_GrabPhysics.unity & verify scene objects
            EditorSceneManager.OpenScene(S2SandboxSetup.S2ScenePath, OpenSceneMode.Single);
            GrabDropZoneTrigger.EnsureAllRegisteredInScene();

            var camCtrl = UnityEngine.Object.FindObjectOfType<TownCameraController>();
            var grabber = UnityEngine.Object.FindObjectOfType<GodHandGrabber>();
            var sandbox = UnityEngine.Object.FindObjectOfType<S2SandboxController>();

            bool sceneReady = camCtrl != null && grabber != null && sandbox != null &&
                              sandbox.SandboxTuanzis.Count >= 6 && sandbox.DropZones.Count >= 3;
            Record("S2 Scene & Prefab Variant Integrity", sceneReady,
                $"Camera={camCtrl != null}, Grabber={grabber != null}, Tuanzis={sandbox?.SandboxTuanzis.Count ?? 0}, DropZones={sandbox?.DropZones.Count ?? 0}");

            if (sceneReady)
            {
                camCtrl.EnsureInitialized();
                var cam = camCtrl.ControlledCamera;

                // Capture Shot 1 BEFORE running physics tests: clean S2 Sandbox Overview
                if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                {
                    camCtrl.ResetToHomeView();
                    camCtrl.SetTargetPivot(new Vector3(0f, 0f, 1.5f));
                    camCtrl.SetZoomNormalized(0.32f);
                    camCtrl.SetYawDegrees(-10f);
                    camCtrl.SnapImmediate();
                    CaptureCameraPng(cam, 1280, 720, Path.Combine(outDir, "Review_S2_01_SandboxOverview.png"));
                }

                // 4. Deterministic Physics Test A: Grab + Spring Drag + Stretch + Panic Face + Trajectory Aim Preview
                RunTestGrabAndAim(grabber, sandbox, camCtrl, outDir, Record);

                // 5. Deterministic Physics Test B: Power Throw + Wall Bounce (No Map Escape, No Floor Clip) + Squash + Dizzy + GetUp
                RunTestThrowBounceAndRecovery(sandbox, camCtrl, outDir, Record);

                // 6. Deterministic Physics Test C: Parabolic Throw into Drop Zone + Callback + Adsorption
                RunTestDropZoneAdsorption(grabber, sandbox, camCtrl, outDir, Record);

                // 7. Zero-Parallax Test D: Mouse Cursor Inside Ring at 35 deg Camera Immediately Highlights & Drops In
                RunTestCursorInZoneNoParallax(grabber, sandbox, camCtrl, Record);

                // Reload clean untouched S2 scene after tests so scene file stays pristine
                EditorSceneManager.OpenScene(S2SandboxSetup.S2ScenePath, OpenSceneMode.Single);
            }

            sb.AppendLine();
            sb.AppendLine($"## Overall Result: {(allPassed ? "ALL CHECKS PASSED" : "REWORK REQUIRED")}");

            string reportPath = Path.Combine(outDir, "S2_Verification_Report.md");
            File.WriteAllText(reportPath, sb.ToString(), Encoding.UTF8);
            Debug.Log($"[S2Review] Wrote S2 verification report to: {reportPath}");

            if (!allPassed && Application.isBatchMode)
            {
                EditorApplication.Exit(2);
            }
        }

        public static void VerifyOnlyFromBatchMode()
        {
            RunVerification();
        }

        public static void BuildAndVerifyFromBatchMode()
        {
            S2SandboxSetup.BuildAll();
            RunVerification();
        }

        private static void VerifyM3Isolation(Action<string, bool, string> record)
        {
            string asmPath = Path.Combine(Application.dataPath, "_Project", "Scripts", "M3_GrabPhysics", "TuanTuanTown.GrabPhysics.asmdef");
            if (!File.Exists(asmPath))
            {
                record("M3_GrabPhysics Decoupling", false, "Missing TuanTuanTown.GrabPhysics.asmdef");
                return;
            }

            string json = File.ReadAllText(asmPath);
            bool hasCore = json.Contains("\"TuanTuanTown.Core\"");
            bool hasVisual = json.Contains("\"TuanTuanTown.TuanziVisual\"");
            bool forbidden = json.Contains("\"TuanTuanTown.Camera\"") ||
                             json.Contains("\"TuanTuanTown.GridBuilding\"") ||
                             json.Contains("\"TuanTuanTown.TuanziAI\"") ||
                             json.Contains("\"TuanTuanTown.EconomyProd\"");

            bool ok = hasCore && hasVisual && !forbidden;
            record("M3_GrabPhysics Strict Decoupling", ok, ok ? "References ONLY Core + TuanziVisual (0 forbidden refs)" : "Unexpected assembly reference!");
        }

        private static void RunTestGrabAndAim(
            GodHandGrabber grabber,
            S2SandboxController sandbox,
            TownCameraController camCtrl,
            string outDir,
            Action<string, bool, string> record)
        {
            var hero = sandbox.SandboxTuanzis[0];
            var targetZone = sandbox.DropZones[1]; // Lumber Camp center ring (0, 0, 3.9)

            bool grabEventFired = false;
            Action<TuanziGrabbedEvent> onGrab = e => { if (e.TuanziObject == hero.gameObject) grabEventFired = true; };
            EventBus.Subscribe(onGrab);

            Vector3 liftAnchor = new Vector3(-0.7f, 1.85f, 0.1f);
            grabber.BeginGrabProgrammatic(hero, liftAnchor);

            // Simulate 25 frames of smooth mouse drag toward the center ring
            for (int i = 1; i <= 25; i++)
            {
                float t = i / 25f;
                Vector3 movingAnchor = Vector3.Lerp(liftAnchor, new Vector3(-0.2f, 1.95f, 0.85f), t);
                grabber.UpdateGrabProgrammatic(movingAnchor, i * 0.02f);
                hero.StepSimulation(0.02f);
            }

            // Preview an aimed parabolic arc right into targetZone!
            float g = 25f;
            float flightT = 0.65f;
            Vector3 d = targetZone.CenterPosition - hero.transform.position;
            Vector3 aimVel = new Vector3(d.x / flightT, (0f - hero.transform.position.y + 0.5f * g * flightT * flightT) / flightT, d.z / flightT);
            grabber.ShowPreviewForVelocity(hero.transform.position, aimVel, hero.gameObject);

            bool exprPanic = hero.VisualFacade.ExpressionController.CurrentExpression == TuanziExpressionController.TuanziExpression.GrabbedPanic;
            bool stretched = hero.CurrentStretch >= 25f;
            bool lifted = hero.transform.position.y >= 0.45f;
            bool zoneHighlighted = ReferenceEquals(grabber.HoveredZone, targetZone);
            bool finite = !float.IsNaN(hero.transform.position.x) && !float.IsNaN(hero.transform.position.y);

            // Capture Shot 2: Mid-air Grabbed Tuanzi + Panic Face + Stretch + Parabolic Arc + Highlighted Drop Ring!
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                if (hero.VisualFacade.Animator != null)
                {
                    hero.VisualFacade.Animator.Update(0.22f);
                }
                var cam = camCtrl.ControlledCamera;
                cam.transform.position = new Vector3(-3.8f, 2.95f, -3.2f);
                cam.transform.LookAt(new Vector3(-0.1f, 0.95f, 1.85f));
                cam.fieldOfView = 35f;
                CaptureCameraPng(cam, 1280, 720, Path.Combine(outDir, "Review_S2_02_GrabbedStretchAndArc.png"));
            }

            grabber.ReleaseGrabProgrammatic(Vector3.zero);
            EventBus.Unsubscribe(onGrab);

            bool ok = grabEventFired && hero.State != TuanziGrabbable.GrabState.Grabbed && exprPanic && stretched && lifted && zoneHighlighted && finite;
            record("Grab Spring-Drag, (⊙口⊙) + Stretch + Aim Arc Highlight", ok,
                $"Event={grabEventFired}, Panic={exprPanic}, Stretch={hero.CurrentStretch:F1}, Y={hero.transform.position.y:F2}m, ZoneAimed={zoneHighlighted}");
        }

        private static void RunTestThrowBounceAndRecovery(
            S2SandboxController sandbox,
            TownCameraController camCtrl,
            string outDir,
            Action<string, bool, string> record)
        {
            var t = sandbox.SandboxTuanzis[2]; // ButterCream Tuanzi
            t.ResetToSpot(new Vector3(4.5f, 0f, 0f), 180f);

            bool landedEvent = false;
            bool recoveredEvent = false;
            Action<TuanziLandedEvent> onLand = e => { if (e.TuanziObject == t.gameObject) landedEvent = true; };
            Action<TuanziRecoveredEvent> onRec = e => { if (e.TuanziObject == t.gameObject) recoveredEvent = true; };
            EventBus.Subscribe(onLand);
            EventBus.Subscribe(onRec);

            // Extreme throw toward map edge (+X/+Z) to stress boundary bounce & floor sweep!
            t.BeginGrab(new Vector3(8.5f, 2.0f, 8.5f));
            t.transform.position = new Vector3(8.5f, 1.2f, 8.5f);
            t.ReleaseAndThrow(new Vector3(24f, 10f, 24f));

            float minY = float.MaxValue;
            float maxAbsXZ = 0f;
            float maxSquash = 0f;
            bool sawDizzy = false;
            bool sawRecovering = false;
            bool shotCaptured = false;

            const float dt = 0.02f;
            for (int step = 0; step < 260; step++) // 5.2 seconds total
            {
                t.StepSimulation(dt);
                Vector3 p = t.transform.position;
                minY = Mathf.Min(minY, p.y);
                maxAbsXZ = Mathf.Max(maxAbsXZ, Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)));
                maxSquash = Mathf.Max(maxSquash, t.CurrentSquash);

                if (t.State == TuanziGrabbable.GrabState.Dizzy &&
                    t.VisualFacade.ExpressionController.CurrentExpression == TuanziExpressionController.TuanziExpression.Dizzy)
                {
                    sawDizzy = true;
                }
                if (t.State == TuanziGrabbable.GrabState.Recovering)
                {
                    sawRecovering = true;
                }

                // Capture Shot 3 right on peak impact Squash + (@_@) Dizzy face!
                if (!shotCaptured && landedEvent && t.CurrentSquash >= 60f && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                {
                    shotCaptured = true;
                    var cam = camCtrl.ControlledCamera;
                    Vector3 camPos = p + new Vector3(-1.35f, 1.25f, -2.15f);
                    // Rotate Tuanzi temporarily to face camera cleanly for inspection clarity without altering physics
                    Quaternion savedRot = t.transform.rotation;
                    t.transform.rotation = Quaternion.Euler(10f, 196f, -12f);
                    cam.transform.position = camPos;
                    cam.transform.LookAt(p + new Vector3(0f, 0.42f, 0f));
                    cam.fieldOfView = 33f;
                    CaptureCameraPng(cam, 1280, 720, Path.Combine(outDir, "Review_S2_03_ImpactSquashDizzy.png"));
                    t.transform.rotation = savedRot;
                }
            }

            EventBus.Unsubscribe(onLand);
            EventBus.Unsubscribe(onRec);

            bool noFloorClip = minY >= -0.0001f;
            bool stayedInBounds = maxAbsXZ <= 13.45f;
            bool squashed = maxSquash >= 55f;
            bool endedGrounded = t.State == TuanziGrabbable.GrabState.Grounded;
            bool ok = noFloorClip && stayedInBounds && squashed && landedEvent && sawDizzy && sawRecovering && recoveredEvent && endedGrounded;

            record("Throw Wall-Bounce, Zero Floor-Clip, Squash + (@_@) + GetUp", ok,
                $"MinY={minY:F4}, MaxXZ={maxAbsXZ:F2}m (<=13.4), MaxSquash={maxSquash:F1}, Dizzy={sawDizzy}, GetUp={sawRecovering}, Recovered={recoveredEvent}");
        }

        private static void RunTestDropZoneAdsorption(
            GodHandGrabber grabber,
            S2SandboxController sandbox,
            TownCameraController camCtrl,
            string outDir,
            Action<string, bool, string> record)
        {
            var t = sandbox.SandboxTuanzis[1]; // SakuraPink Tuanzi
            var bakeryZone = sandbox.DropZones[0]; // (-3.6, 0.02, 3.2)
            bakeryZone.ResetStats();

            bool zoneEventFired = false;
            string receivedZoneId = "";
            Action<TuanziDroppedInZoneEvent> onDrop = e =>
            {
                if (e.TuanziObject == t.gameObject && e.Zone != null)
                {
                    zoneEventFired = true;
                    receivedZoneId = e.Zone.ZoneId;
                }
            };
            EventBus.Subscribe(onDrop);

            t.ResetToSpot(new Vector3(-1.2f, 0f, -0.4f), 180f);
            t.BeginGrab(new Vector3(-1.2f, 1.55f, -0.4f));
            t.transform.position = new Vector3(-1.2f, 0.9f, -0.4f);

            // Launch ballistically right into bakeryZone center
            float flightT = 0.68f;
            float g = 25f;
            Vector3 d = bakeryZone.CenterPosition - t.transform.position;
            Vector3 launchVel = new Vector3(d.x / flightT, (0f - t.transform.position.y + 0.5f * g * flightT * flightT) / flightT, d.z / flightT);
            t.ReleaseAndThrow(launchVel);

            for (int step = 0; step < 140; step++)
            {
                t.StepSimulation(0.02f);
            }

            float distToCenter = Vector2.Distance(
                new Vector2(t.transform.position.x, t.transform.position.z),
                new Vector2(bakeryZone.CenterPosition.x, bakeryZone.CenterPosition.z));

            // Capture Shot 4: Adsorbed Tuanzi smiling Happy (^▽^) right inside the glowing Bakery Drop Zone!
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                bakeryZone.SetHoverHighlight(true);
                t.transform.rotation = Quaternion.Euler(0f, 165f, 0f);
                var cam = camCtrl.ControlledCamera;
                Vector3 zPos = bakeryZone.CenterPosition;
                cam.transform.position = zPos + new Vector3(1.1f, 2.15f, -3.55f);
                cam.transform.LookAt(zPos + new Vector3(0f, 0.45f, 0f));
                cam.fieldOfView = 34f;
                CaptureCameraPng(cam, 1280, 720, Path.Combine(outDir, "Review_S2_04_ZoneAdsorbedHappy.png"));
                bakeryZone.SetHoverHighlight(false);
            }

            EventBus.Unsubscribe(onDrop);

            bool ok = zoneEventFired &&
                      receivedZoneId == bakeryZone.ZoneId &&
                      bakeryZone.AcceptedCount == 1 &&
                      distToCenter <= 0.45f &&
                      t.State == TuanziGrabbable.GrabState.Grounded;

            record("Drop-Zone Adsorption & Callback Event", ok,
                $"EventFired={zoneEventFired}, ZoneId={receivedZoneId}, Count={bakeryZone.AcceptedCount}, DistToCenter={distToCenter:F2}m, FinalState={t.State}");
        }

        private static void RunTestCursorInZoneNoParallax(
            GodHandGrabber grabber,
            S2SandboxController sandbox,
            TownCameraController camCtrl,
            Action<string, bool, string> record)
        {
            camCtrl.ResetToHomeView();
            camCtrl.SetTargetPivot(new Vector3(0f, 0f, 1.4f));
            camCtrl.SnapImmediate();

            var bakeryZone = sandbox.DropZones[0];
            var t = sandbox.SandboxTuanzis[3];
            bakeryZone.ResetStats();

            // Project bakery zone center onto 35-deg camera screen space, then raycast via GodHandGrabber
            Vector3 screenPt = camCtrl.ControlledCamera.WorldToScreenPoint(bakeryZone.CenterPosition);
            Vector3 projectedAnchor = grabber.ProjectMouseToHoverPlane(screenPt);
            float xzError = Vector2.Distance(
                new Vector2(projectedAnchor.x, projectedAnchor.z),
                new Vector2(bakeryZone.CenterPosition.x, bakeryZone.CenterPosition.z));

            grabber.BeginGrabProgrammatic(t, projectedAnchor);
            grabber.UpdateGrabProgrammatic(projectedAnchor, 0.1f);
            bool hoveredMatch = ReferenceEquals(grabber.HoveredZone, bakeryZone);

            // Gentle release while cursor is in ring must land inside bakeryZone!
            grabber.ReleaseGrabProgrammatic();
            for (int i = 0; i < 120; i++) t.StepSimulation(0.02f);

            bool ok = xzError < 0.05f && hoveredMatch && bakeryZone.AcceptedCount == 1;
            record("Zero-Parallax Cursor-In-Ring Detection (35 deg)", ok,
                $"XZError={xzError:F3}m, HoveredMatch={hoveredMatch}, DropCount={bakeryZone.AcceptedCount}");
        }

        private static void CaptureCameraPng(UnityEngine.Camera cam, int width, int height, string filePath)
        {
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();

            var prevActive = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = prevActive;

            File.WriteAllBytes(filePath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            cam.targetTexture = prev;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
        }
    }
}
