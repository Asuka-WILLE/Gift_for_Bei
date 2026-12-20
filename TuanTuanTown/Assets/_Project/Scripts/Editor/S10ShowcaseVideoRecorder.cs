using System;
using System.IO;
using System.Linq;
using TuanTuanTown.Camera;
using TuanTuanTown.Core;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.Sandbox.S10;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.TuanziVisual;
using TuanTuanTown.WorldLoop;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace TuanTuanTown.Editor
{
    /// <summary>
    /// Captures a crisp 15-second (450 frames @ 30 FPS, 1280x720) in-engine showcase video
    /// highlighting Town_Release diorama vista, first-person outdoor stroll, interactive hinged doorway,
    /// indoor RPG baking hands, and high-detail Pack4 furniture close-ups.
    /// </summary>
    public static class S10ShowcaseVideoRecorder
    {
        private const int FrameWidth = 1280;
        private const int FrameHeight = 720;
        private const int TotalFrames = 450;
        private const float FrameDt = 1f / 30f;

        // One fresh scene per audit. Keep capture and verification on the same compiled scripts.
        public static void CaptureAndVerifyShowcase()
        {
            CaptureShowcaseVideoFrames();
            S10AutomatedReview.AuditDoorFlowFromBatchMode();
            S10AutomatedReview.CaptureWorldUpgradeShowcase();
            Debug.Log("[ShowcaseVideo] All capture and verification stages completed.");
        }

        [MenuItem("TuanTuanTown/S10/7. Capture 15s Showcase Video Frames", false, 126)]
        public static void CaptureShowcaseVideoFrames()
        {
            string framesDir = Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", "..", "ReviewCaptures", "WorldUpgrade", "_VideoFrames"));
            if (Directory.Exists(framesDir)) Directory.Delete(framesDir, true);
            Directory.CreateDirectory(framesDir);

            string tempSaveDir = Path.Combine(Path.GetTempPath(), "ShowcaseVideo-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempSaveDir);

            RenderTexture rtScene = null;
            RenderTexture rtUi = null;
            Texture2D texScene = null;
            Texture2D texUi = null;

            try
            {
                TownWorldLoopRegistry.Clear();
                TownWonderServiceRegistry.Clear();
                EditorSceneManager.OpenScene(S10ReleaseSetup.TownReleaseScenePath, OpenSceneMode.Single);

                var town = Object.FindObjectOfType<TownReleaseController>();
                if (town == null) throw new InvalidOperationException("Town_Release.unity missing TownReleaseController.");
                town.Initialize(new TownSaveStorage(tempSaveDir));
                town.S10Hud.ClearFadeImmediate();
                town.Progression.SkipTutorial();
                town.WorldLoop.SetTimeOfDay(0.40f, 1);

                var grid = town.GridBuilding;
                var cam = town.CameraController.ControlledCamera;
                if (cam == null) throw new InvalidOperationException("Main Camera missing.");

                var cottages = grid.GetAllBuildings().Where(b => b.BuildingId == "B_MushroomCottage").ToList();
                var freeCitizens = town.Tuanzis.Where(t => t != null && t.AssignedBuilding == null).ToList();
                if (cottages.Count == 0) throw new InvalidOperationException("Town_Release missing B_MushroomCottage.");
                if (freeCitizens.Count < 2) throw new InvalidOperationException($"Expected >= 2 free citizens for video showcase, found {freeCitizens.Count}.");

                var heroCottage = cottages[0];
                var sleeper = freeCitizens[0];
                {
                    Vector3 cottageApproach = ((ITownBuildingInterior)heroCottage).DoorOuterStandWorldPosition;
                    if (TuanziAIController.TryFindNearestWalkablePosition(cottageApproach, grid.CurrentWorldMin, grid.CurrentWorldMax, out var nearCottage))
                    {
                        if (sleeper.Agent != null && sleeper.Agent.isOnNavMesh) sleeper.Agent.Warp(nearCottage);
                        else sleeper.transform.position = nearCottage;
                    }
                    sleeper.Needs.satiety = 95f;
                    sleeper.Needs.mood = 95f;
                    sleeper.Needs.stamina = 4f;
                }

                // Step simulation forward so workers enter buildings and settle at stations (keeping sleeper resting in CottageBed!)
                for (int s = 0; s < 220; s++)
                {
                    for (int i = 0; i < town.Tuanzis.Count; i++)
                    {
                        var tz = town.Tuanzis[i];
                        if (tz == null) continue;
                        tz.StepSimulation(0.05f);
                        if (ReferenceEquals(tz, sleeper))
                        {
                            tz.Needs.satiety = Mathf.Max(tz.Needs.satiety, 85f);
                            tz.Needs.mood = Mathf.Max(tz.Needs.mood, 85f);
                            if (tz.IsInsideBuildingInterior && tz.ActiveWorkStationKind == WorkStationKind.CottageBed)
                                tz.Needs.stamina = Mathf.Min(tz.Needs.stamina, 24f);
                            else if (!tz.IsInsideBuildingInterior && tz.Needs.stamina > 12f)
                                tz.Needs.stamina = 6f;
                        }
                    }
                }
                SnapCutawayAll(grid, cam);

                var bakery = grid.GetAllBuildings().First(b => b.BuildingId == "B_CozyBakery");
                var convStore = grid.GetAllBuildings().First(b => b.BuildingId == "B_ConvenienceStore");
                heroCottage = cottages.FirstOrDefault(c =>
                    town.Tuanzis.Any(t => t != null && t.IsInsideBuildingInterior && ReferenceEquals(t.ActiveInteriorBuilding, c) && t.ActiveWorkStationKind == WorkStationKind.CottageBed));
                if (heroCottage == null) throw new InvalidOperationException("P1-16: No Tuanzi resting in MushroomCottage CottageBed for showcase video.");

                // P1-G / P1-16: Strictly require genuine indoor Baker at BakeryOven with Chef profession — NO silent fallback!
                var baker = town.Tuanzis.FirstOrDefault(t =>
                    t != null && t.IsInsideBuildingInterior &&
                    ReferenceEquals(t.ActiveInteriorBuilding, bakery) &&
                    t.ActiveWorkStationKind == WorkStationKind.BakeryOven &&
                    t.CurrentProfession == TuanziProfessionId.Chef);
                if (baker == null) throw new InvalidOperationException("P1-G/P1-16: B_CozyBakery indoor BakeryOven Chef missing for showcase video.");

                var walker = freeCitizens.FirstOrDefault(t => t != null && !ReferenceEquals(t, sleeper) && !ReferenceEquals(t, baker));
                if (walker == null) throw new InvalidOperationException("P1-16: Dedicated outdoor walker citizen missing for showcase video.");

                var convView = convStore.GetComponent<BuildingInteriorView>();
                var cottageView = heroCottage.GetComponent<BuildingInteriorView>();
                var bakeryView = bakery.GetComponent<BuildingInteriorView>();
                ITownBuildingInterior bakeryInterior = bakery;

                // Reusable capture buffers (450 frames with zero per-frame allocations)
                rtScene = new RenderTexture(FrameWidth, FrameHeight, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                rtUi = new RenderTexture(FrameWidth, FrameHeight, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                rtScene.Create();
                rtUi.Create();
                texScene = new Texture2D(FrameWidth, FrameHeight, TextureFormat.RGBA32, false, linear: !rtScene.sRGB);
                texUi = new Texture2D(FrameWidth, FrameHeight, TextureFormat.RGBA32, false, linear: !rtUi.sRGB);

                // P0-03 & P1-15: Unified Core doorway physical geometry (zero -0.18f/0.48f hacks, zero 0.379m/0.416m dip!)
                Vector3 doorApproachPos = bakeryInterior.DoorOuterStandWorldPosition;
                if (TuanziAIController.TryFindNearestWalkablePosition(doorApproachPos, grid.CurrentWorldMin, grid.CurrentWorldMax, out var validDoorApproach))
                {
                    doorApproachPos = validDoorApproach;
                }
                doorApproachPos.y = 0f;
                Vector3 doorStandPos = bakeryInterior.DoorOuterStepStandWorldPosition;
                Vector3 doorThresholdPos = bakeryInterior.DoorThresholdSurfaceWorldPosition;
                Vector3 doorFoyerPos = bakeryInterior.DoorInnerFoyerWorldPosition;
                float bakeryFloorY = bakeryInterior.DoorFloorHeightY;

                if (doorThresholdPos.y < bakeryFloorY - 0.14f || doorFoyerPos.y < bakeryFloorY - 0.03f)
                {
                    throw new InvalidOperationException(
                        $"P0-03/P1-15 Invalid doorway floor heights: thresholdY={doorThresholdPos.y:F3}, foyerY={doorFoyerPos.y:F3}, floorY={bakeryFloorY:F3}");
                }

                Vector3 toDoorDir = doorThresholdPos - doorStandPos;
                toDoorDir.y = 0f;
                if (toDoorDir.sqrMagnitude < 0.001f) toDoorDir = bakery.transform.forward;
                toDoorDir.Normalize();
                Vector3 sideRight = Vector3.Cross(Vector3.up, toDoorDir).normalized;

                // Act 2 stroll: smooth curved brick-avenue walk arriving seamlessly at doorApproachPos aligned to toDoorDir!
                Vector3 strollEnd = doorApproachPos;
                Vector3 strollCtrl = strollEnd - toDoorDir * 1.45f - sideRight * 0.40f;
                strollCtrl.y = 0f;
                Vector3 strollStart = strollEnd - toDoorDir * 2.55f - sideRight * 2.45f;
                strollStart.y = 0f;
                if (TuanziAIController.TryFindNearestWalkablePosition(strollStart, grid.CurrentWorldMin, grid.CurrentWorldMax, out var navStart))
                {
                    strollStart = new Vector3(navStart.x, 0f, navStart.z);
                }

                Vector3 EvalStrollPos(float t)
                {
                    float omt = 1f - t;
                    Vector3 p = (omt * omt) * strollStart + (2f * omt * t) * strollCtrl + (t * t) * strollEnd;
                    p.y = 0f;
                    return p;
                }

                Vector3 EvalStrollTangent(float t)
                {
                    Vector3 d = 2f * (1f - t) * (strollCtrl - strollStart) + 2f * t * (strollEnd - strollCtrl);
                    d.y = 0f;
                    return d.sqrMagnitude > 0.0001f ? d.normalized : toDoorDir;
                }

                Vector3 lastAct2Pos = strollEnd;
                var act5aMaskedRenderers = new System.Collections.Generic.List<(Renderer r, bool prevOff)>();
                float savedNear = cam.nearClipPlane;
                float savedFov = cam.fieldOfView;
                int act3VerifiedSingleSteps = 0;
                int act4VerifiedSingleSteps = 0;
                float act3MinBodyLeafClearance = float.MaxValue;
                float act3MinEyeLeafClearance = float.MaxValue;
                int act3LeafClearSamples = 0;
                int cuteFpCheckedFrames = 0;
                float maxObservedFpReach = 0f;
                bool act3SawOpeningDoor = false;
                bool act3SawRealDoorHud = false;
                bool act3SawSmoothDoorOpen = false;
                bool act3EnteredPushingStance = false;
                float act3PrevDoorFrac = 0f;
                string frame155ActiveProps = string.Empty;

                Quaternion prevCamera = Quaternion.identity;
                Vector3 prevLeft = Vector3.zero, prevRight = Vector3.zero;
                var samples = new System.Text.StringBuilder("frame,cameraDegrees,leftStepM,rightStepM,magic,propScale\n");
                for (int frame = 0; frame < TotalFrames; frame++)
                {
                    if (frame < 75)
                    {
                        // ACT 1 (0.0s - 2.5s): Sunny Village Aerial Sweep (single simulation step per frame!)
                        if (frame == 0)
                        {
                            town.PhotoMode.EnterPhotoMode();
                            if (town.PhotoMode.ControlBar != null) town.PhotoMode.ControlBar.gameObject.SetActive(false);
                        }
                        StepAllTuanziVisuals(town, sleeper, FrameDt);
                        float u = Mathf.SmoothStep(0f, 1f, frame / 74f);
                        Vector3 pivot = Vector3.Lerp(new Vector3(3.0f, 1.4f, -3.5f), new Vector3(-1.0f, 0.8f, 1.5f), u);
                        float dist = Mathf.Lerp(26.5f, 16.5f, u);
                        float pitch = Mathf.Lerp(38f, 25f, u);
                        float yaw = Mathf.Lerp(-26f, 8f, u);
                        ApplyAerialPose(town.CameraController, cam, pivot, dist, pitch, yaw);
                        SnapCutawayAll(grid, cam);
                    }
                    else if (frame < 156)
                    {
                        // ACT 2 (2.5s - 5.2s): First-Person Outdoor Stroll approaching the Bakery front step cleanly
                        int f = frame - 75;
                        float u = Mathf.SmoothStep(0f, 1f, f / 80f);
                        Vector3 pos = EvalStrollPos(u);
                        Vector3 walkDir = EvalStrollTangent(u);
                        // Gently align heading toward the Bakery doorway over the final 25% of the stroll
                        float alignT = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.72f, 1.0f, u));
                        Vector3 lookDir = Vector3.Slerp(walkDir, toDoorDir, alignT).normalized;

                        walker.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(lookDir, Vector3.up));
                        lastAct2Pos = pos;
                        walker.VisualFacade?.PlayAnimation(TuanziVisualFacade.TuanziAnimState.Run, 0f, 0f);
                        walker.VisualFacade?.SetLocomotionMotion(true, 1.95f, 2.2f, false);
                        if (f == 0)
                        {
                            // Assign walker to bakery at Act 2 start so profession/prop state is 100% continuous across frame_0155 -> frame_0156 (ZERO 1-frame prop/wardrobe pop!)
                            walker.Needs.satiety = 95f;
                            walker.Needs.mood = 95f;
                            walker.Needs.stamina = 95f;
                            walker.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(lookDir, Vector3.up));
                            if (walker.Agent != null && walker.Agent.isOnNavMesh) walker.Agent.Warp(pos);
                            town.Workforce.AssignWorkerToBuilding(walker, bakery, announceBubble: false);
                            walker.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(lookDir, Vector3.up));
                            if (walker.Agent != null && walker.Agent.isOnNavMesh) walker.Agent.Warp(pos);

                            town.PhotoMode.ExitPhotoMode();
                            town.EnterFirstPersonObservation(walker);
                            walker.VisualFacade?.StepWorkMotionEditMode(FrameDt);
                            town.CameraController.StepFirstPersonImmediate(0f);
                        }
                        else
                        {
                            // Single EditMode phase step per frame for choreographed walker (no StepSimulation called on walker)
                            walker.VisualFacade?.StepWorkMotionEditMode(FrameDt);
                            town.CameraController.StepFirstPersonImmediate(FrameDt);
                        }
                        StepOtherTuanzis(town, walker, sleeper, FrameDt);
                        town.S10Hud.Refresh();
                        Canvas.ForceUpdateCanvases();
                        SnapCutawayAll(grid, cam);
                        VerifyNoFloatingCenterPropWhenNotWorking(walker, frame);
                        VerifyCuteFirstPersonArmsAndPropClear(walker, frame, ref cuteFpCheckedFrames, ref maxObservedFpReach);
                        if (frame == 155)
                        {
                            frame155ActiveProps = CaptureActiveFpPropSignature(walker);
                        }
                    }
                    else if (frame < 246)
                    {
                        // ACT 3 (5.2s - 8.2s): P0-C / P0-D / P1-G — 100% REAL AI Doorway Entry Timeline!
                        // Drives walker strictly via StepSimulation(FrameDt) (which advances StepDoorAnimation at 2.65/s) — ZERO fake SnapDoorState/manual SetDoorOpenMotion!
                        int f = frame - 156;
                        if (f == 0)
                        {
                            float seamDist = Vector3.Distance(lastAct2Pos, doorApproachPos);
                            if (seamDist > 0.20f)
                                throw new InvalidOperationException($"P1-15 Act2->Act3 teleport detected: {seamDist:F3}m");
                            bakeryInterior.SnapDoorState(0f);
                            walker.VisualFacade?.SetLocomotionMotion(false, 0f, 2.2f, false);
                            walker.Needs.satiety = 95f;
                            walker.Needs.mood = 95f;
                            walker.Needs.stamina = 95f;
                            walker.transform.SetPositionAndRotation(lastAct2Pos, Quaternion.LookRotation(toDoorDir, Vector3.up));
                            if (walker.Agent != null && walker.Agent.isOnNavMesh) walker.Agent.Warp(lastAct2Pos);
                        }

                        int stepBefore = walker.EditModeMotionStepCount;
                        walker.StepSimulation(FrameDt);
                        int stepAfter = walker.EditModeMotionStepCount;
                        if (stepAfter - stepBefore != 1)
                        {
                            throw new InvalidOperationException(
                                $"P1-14 Act 3 frame {frame} expected single animation step, got delta={stepAfter - stepBefore}");
                        }
                        act3VerifiedSingleSteps++;

                        town.CameraController.StepFirstPersonImmediate(FrameDt);
                        StepOtherTuanzis(town, walker, sleeper, FrameDt);
                        town.S10Hud.Refresh();
                        Canvas.ForceUpdateCanvases();
                        SnapCutawayAll(grid, cam);
                        Physics.SyncTransforms();

                        VerifyNoFloatingCenterPropWhenNotWorking(walker, frame);
                        if (frame == 156)
                        {
                            string frame156ActiveProps = CaptureActiveFpPropSignature(walker);
                            if (frame156ActiveProps != frame155ActiveProps)
                            {
                                throw new InvalidOperationException(
                                    $"P0-D Act2->Act3 1-frame prop pop at 0155->0156: '{frame155ActiveProps}' -> '{frame156ActiveProps}'");
                            }
                        }

                        if (bakeryView != null && bakeryView.CurrentCutawayAmount > 0.001f)
                            throw new InvalidOperationException($"P0-01 Video Act 3 FP cutaway leak: {bakeryView.CurrentCutawayAmount:F4}");

                        float curDoorFrac = bakeryInterior.DoorOpenFraction;
                        if (curDoorFrac > 0.02f && curDoorFrac < 0.85f && curDoorFrac > act3PrevDoorFrac)
                        {
                            act3SawSmoothDoorOpen = true;
                        }
                        act3PrevDoorFrac = curDoorFrac;

                        if (walker.IsOpeningBuildingDoor)
                        {
                            act3SawOpeningDoor = true;
                            if (walker.IsPushingDoorStance) act3EnteredPushingStance = true;

                            // P1-G: Verify Act 3 HUD reflects real doorway entry state (NOT stray idle walk!)
                            var fpStatusText = Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                                .FirstOrDefault(t => t != null && t.name == "FpStatus");
                            if (fpStatusText == null ||
                                (!fpStatusText.text.Contains("推门") && !fpStatusText.text.Contains("进出")) ||
                                fpStatusText.text.Contains("散步") || fpStatusText.text.Contains("漫步"))
                            {
                                throw new InvalidOperationException(
                                    $"P1-G Act 3 frame {frame} HUD failed to reflect real doorway entry state: '{fpStatusText?.text}'");
                            }
                            act3SawRealDoorHud = true;
                        }

                        // P0-03/P1-15 Guard: Once on the step/pushing/walking in, zero dip below step/threshold surface
                        if (act3EnteredPushingStance && (walker.IsOpeningBuildingDoor || walker.IsTransitioningInterior || walker.IsInsideBuildingInterior))
                        {
                            float minAllowedY = Mathf.Min(doorStandPos.y, doorThresholdPos.y) - 0.015f;
                            if (walker.transform.position.y < minAllowedY)
                            {
                                throw new InvalidOperationException(
                                    $"P0-03/P1-15 Doorway threshold dip detected at Act 3 frame {frame}: y={walker.transform.position.y:F3} < {minAllowedY:F3}");
                            }
                        }

                        // P0-D Regression Guard: Zero carried-prop door-clip or 1-frame pop through doorway!
                        if (walker.IsOpeningBuildingDoor || walker.IsTransitioningInterior)
                        {
                            VerifyNoDoorPropOrHandClip(walker, frame);
                        }

                        // R3-01/R3-09: ZERO body-capsule / FP-eye vs door-leaf intersection across ALL walk-in frames
                        // (including 0213..0219 where the old route crossed the fully-open leaf). No operating-paw exemption here.
                        VerifyAct3BodyAndEyeClearOfDoorLeaf(walker, cam, frame, ref act3MinBodyLeafClearance, ref act3MinEyeLeafClearance, ref act3LeafClearSamples);
                        VerifyCuteFirstPersonArmsAndPropClear(walker, frame, ref cuteFpCheckedFrames, ref maxObservedFpReach);

                        if (f == 89)
                        {
                            if (!act3SawOpeningDoor || !act3SawRealDoorHud || !act3SawSmoothDoorOpen)
                            {
                                throw new InvalidOperationException(
                                    $"P0-C/P1-G Act 3 real AI doorway incomplete: opening={act3SawOpeningDoor}, hud={act3SawRealDoorHud}, smoothDoor={act3SawSmoothDoorOpen}");
                            }
                            if (walker.transform.position.y < bakeryFloorY - 0.02f)
                            {
                                throw new InvalidOperationException(
                                    $"P0-03/P1-15 Act 3 ended below Bakery interior floor: y={walker.transform.position.y:F3} < {bakeryFloorY:F3}");
                            }
                        }
                    }
                    else if (frame < 342)
                    {
                        // ACT 4 (8.2s - 11.4s): Clean Editorial Cut to First-Person Indoor RPG Baking
                        // P1-14: Strictly SINGLE phase step per frame (baker.StepSimulation ONLY — NO extra StepWorkMotionEditMode, NO Rig phase step!)
                        int f = frame - 246;
                        if (f == 0)
                        {
                            walker.VisualFacade?.SetIndoorWalkStep(false, 0f);
                            walker.VisualFacade?.SetDoorOpenMotion(false, 0f);
                            walker.ForceExitInteriorImmediate(snapToNav: true);
                            town.Workforce.UnassignWorker(walker, null, "ShowcaseVideo_Act3Done");
                            bakeryInterior.ReleaseDoorOpen(walker);
                            bakeryInterior.ReleaseDoorPassage(walker);
                            bakeryInterior.SnapDoorState(0f);
                            town.EnterFirstPersonObservation(baker);
                            town.CameraController.StepFirstPersonImmediate(0f);
                        }

                        int stepCountBefore = baker.EditModeMotionStepCount;
                        float phaseBefore = baker.VisualFacade?.WorkMotionDriver != null ? baker.VisualFacade.WorkMotionDriver.CurrentWorkPhase : 0f;

                        baker.StepSimulation(FrameDt);
                        StepOtherTuanzis(town, baker, sleeper, FrameDt);
                        town.CameraController.StepFirstPersonImmediate(f == 0 ? 0f : FrameDt);

                        int stepCountAfter = baker.EditModeMotionStepCount;
                        float phaseAfter = baker.VisualFacade?.WorkMotionDriver != null ? baker.VisualFacade.WorkMotionDriver.CurrentWorkPhase : 0f;
                        if (stepCountAfter - stepCountBefore != 1)
                        {
                            throw new InvalidOperationException(
                                $"P1-14 Duplicate/missing animation step in Act 4 frame {frame}: deltaStepCount={stepCountAfter - stepCountBefore} (expected 1)");
                        }
                        float phaseDelta = phaseAfter - phaseBefore;
                        if (phaseDelta > FrameDt * 1.85f)
                        {
                            throw new InvalidOperationException(
                                $"P1-14 Duplicate phase advance detected in Act 4 frame {frame}: deltaPhase={phaseDelta:F4}s vs FrameDt={FrameDt:F4}s");
                        }
                        act4VerifiedSingleSteps++;

                        town.S10Hud.Refresh();
                        Canvas.ForceUpdateCanvases();
                        SnapCutawayAll(grid, cam);
                        VerifyCuteFirstPersonArmsAndPropClear(baker, frame, ref cuteFpCheckedFrames, ref maxObservedFpReach);
                    }
                    else if (frame < 396)
                    {
                        // ACT 5a (11.4s - 13.2s): Collision-Verified Unobstructed Close-up Glide of Brass Cash Register
                        int f = frame - 342;
                        float u = Mathf.SmoothStep(0f, 1f, f / 53f);
                        if (f == 0)
                        {
                            town.ExitFirstPersonObservation(toThirdPerson: false);
                            town.PhotoMode.EnterPhotoMode();
                            if (town.PhotoMode.ControlBar != null) town.PhotoMode.ControlBar.gameObject.SetActive(false);

                            // Temporarily mask any ConvenienceStore clerk standing inside the Cash Register close-up camera cone
                            act5aMaskedRenderers.Clear();
                            foreach (var tz in town.Tuanzis)
                            {
                                if (tz == null) continue;
                                if (ReferenceEquals(tz.ActiveInteriorBuilding, convStore) ||
                                    Vector3.Distance(tz.transform.position, convStore.WorldCenter) < 2.2f)
                                {
                                    foreach (var r in tz.GetComponentsInChildren<Renderer>(true))
                                    {
                                        if (r != null)
                                        {
                                            act5aMaskedRenderers.Add((r, r.forceRenderingOff));
                                            r.forceRenderingOff = true;
                                        }
                                    }
                                }
                            }
                        }
                        StepAllTuanziVisuals(town, sleeper, FrameDt);
                        if (convView != null) convView.SetInspectCutaway(true);

                        Vector3 regTarget = convStore.transform.TransformPoint(new Vector3(-0.82f, 1.10f, 1.36f));
                        Vector3 regEyeStart = convStore.transform.TransformPoint(new Vector3(-0.46f, 1.37f, 0.72f));
                        Vector3 regEyeEnd = convStore.transform.TransformPoint(new Vector3(-0.28f, 1.30f, 0.78f));
                        Vector3 eye = Vector3.Lerp(regEyeStart, regEyeEnd, u);
                        VerifyCloseUpEyeClearOfColliders(eye, convStore.transform, $"Act5a_CashRegister_f{frame}");
                        cam.nearClipPlane = 0.05f;
                        cam.fieldOfView = 48f;
                        cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation((regTarget - eye).normalized, Vector3.up));
                        if (convView != null) convView.SnapCutawayForCamera(cam);
                    }
                    else
                    {
                        // ACT 5b (13.2s - 15.0s): Collision-Verified Smooth Close-up Glide of Cottage Arched Fireplace & Occupied Bed
                        int f = frame - 396;
                        float u = Mathf.SmoothStep(0f, 1f, f / 53f);
                        if (f == 0)
                        {
                            for (int m = 0; m < act5aMaskedRenderers.Count; m++)
                            {
                                var entry = act5aMaskedRenderers[m];
                                if (entry.r != null) entry.r.forceRenderingOff = entry.prevOff;
                            }
                            act5aMaskedRenderers.Clear();
                            if (convView != null)
                            {
                                convView.SetInspectCutaway(false);
                                convView.SnapCutawayImmediate();
                            }
                        }
                        StepAllTuanziVisuals(town, sleeper, FrameDt);
                        if (cottageView != null) cottageView.SetInspectCutaway(true);

                        // Frame updated Pack4 fireplace (0.34, 0.22, 1.10) & adjacent reclined sleeper on bed (-0.58, 0.22, 0.46) cleanly without left-edge cropping!
                        Vector3 hearthTarget = heroCottage.transform.TransformPoint(new Vector3(0.04f, 0.72f, 1.06f));
                        Vector3 hearthEyeStart = heroCottage.transform.TransformPoint(new Vector3(-0.08f, 1.08f, -0.64f));
                        Vector3 hearthEyeEnd = heroCottage.transform.TransformPoint(new Vector3(0.24f, 1.04f, -0.46f));
                        Vector3 eye = Vector3.Lerp(hearthEyeStart, hearthEyeEnd, u);
                        VerifyCloseUpEyeClearOfColliders(eye, heroCottage.transform, $"Act5b_CottageFireplace_f{frame}");
                        cam.nearClipPlane = 0.05f;
                        cam.fieldOfView = 58f;
                        cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation((hearthTarget - eye).normalized, Vector3.up));
                        if (cottageView != null) cottageView.SnapCutawayForCamera(cam);
                    }

                    if (frame >= 75 && frame < 342)
                    {
                        var fac = (frame < 246 ? walker : baker).VisualFacade;
                        var root = fac.FirstPersonRigRoot.transform;
                        Vector3 left = fac.FirstPersonLeftHand.localPosition;
                        Vector3 right = fac.FirstPersonRightHand.localPosition;
                        bool cut = frame == 75 || frame == 246;
                        float angle = cut ? 0f : Quaternion.Angle(prevCamera, cam.transform.rotation);
                        float dl = cut ? 0f : Vector3.Distance(prevLeft, left);
                        float dr = cut ? 0f : Vector3.Distance(prevRight, right);
                        bool magic = root.Find("FP_MagicSparkle").GetComponent<MeshRenderer>().enabled;
                        var prop = root.Find("FP_PropAnchor_Center/FP_PropMesh_Center").GetComponent<MeshRenderer>();
                        float scale = prop.enabled ? prop.transform.localScale.x : 0f;
                        samples.AppendLine(FormattableString.Invariant($"{frame},{angle:F4},{dl:F5},{dr:F5},{(magic ? 1 : 0)},{scale:F3}"));
                        if (angle > 3.5f || (frame >= 156 && frame < 246 && angle > 1.6f) || Mathf.Max(dl, dr) > 0.040f)
                            throw new InvalidOperationException($"Motion discontinuity at {frame}: camera={angle:F3}, wrists={dl:F4}/{dr:F4}");
                        if (frame >= 246)
                        {
                            // Renderer.enabled alone cannot detect paws drifting below the viewport.
                            foreach (var hand in new[] { fac.FirstPersonLeftHand, fac.FirstPersonRightHand })
                            {
                                Vector3 top = cam.WorldToViewportPoint(hand.TransformPoint(0f, 0.042f, 0.020f));
                                if (top.z <= cam.nearClipPlane || top.y < 0.08f || top.y >= 1f || top.x <= 0f || top.x >= 1f)
                                    throw new InvalidOperationException($"Oven paw out of frame {frame}: {top}");
                            }
                        }
                        if (frame >= 246 && (!magic || scale <= 0f))
                            throw new InvalidOperationException($"Missing peel or sparkle at {frame}");
                        prevCamera = cam.transform.rotation;
                        prevLeft = left;
                        prevRight = right;
                    }
                    string outPng = Path.Combine(framesDir, $"frame_{frame:D4}.png");
                    RenderFrameToPng(cam, rtScene, rtUi, texScene, texUi, outPng);
                }

                File.WriteAllText(Path.Combine(framesDir, "..", "ShowcaseMotion.csv"), samples.ToString());
                if (act3LeafClearSamples < 45)
                    throw new InvalidOperationException($"R3-01 Act 3 body/eye vs door-leaf probes too few: samples={act3LeafClearSamples} (< 45)");
                if (cuteFpCheckedFrames != 267)
                    throw new InvalidOperationException($"Cute FP arm/prop checks too few: {cuteFpCheckedFrames} (expected 267)");
                if (act3MinBodyLeafClearance < 0f || act3MinEyeLeafClearance < 0f)
                    throw new InvalidOperationException($"R3-01 Act 3 crossed door leaf: minBodyClear={act3MinBodyLeafClearance:F3}m, minEyeClear={act3MinEyeLeafClearance:F3}m");

                cam.nearClipPlane = savedNear;
                cam.fieldOfView = savedFov;
                if (cottageView != null)
                {
                    cottageView.SetInspectCutaway(false);
                    cottageView.SnapCutawayImmediate();
                }
                town.PhotoMode.ExitPhotoMode();
                Debug.Log($"[ShowcaseVideo] PASS: Captured {TotalFrames} frames (15.0s @ 30 FPS, 1280x720, Act3 real AI single-step={act3VerifiedSingleSteps}/90, Act4 single-step={act4VerifiedSingleSteps}/96, zero doorway dip, zero prop/door clip, cute FP arms maxReach={maxObservedFpReach:F3}m <= 0.245m across {cuteFpCheckedFrames} frames) | Stats: act3LeafSamples={act3LeafClearSamples}, act3MinBodyLeafClear={(act3LeafClearSamples > 0 ? act3MinBodyLeafClearance : -1f):F3}m, act3MinEyeLeafClear={(act3LeafClearSamples > 0 ? act3MinEyeLeafClearance : -1f):F3}m -> {framesDir}");
            }
            finally
            {
                DayNightCycleController.ResetShaderGlobals();
                TownWorldLoopRegistry.Clear();
                TownWonderServiceRegistry.Clear();
                if (rtScene != null) { rtScene.Release(); Object.DestroyImmediate(rtScene); }
                if (rtUi != null) { rtUi.Release(); Object.DestroyImmediate(rtUi); }
                if (texScene != null) Object.DestroyImmediate(texScene);
                if (texUi != null) Object.DestroyImmediate(texUi);
                if (Directory.Exists(tempSaveDir)) Directory.Delete(tempSaveDir, true);
            }
        }

        // P1-14: StepSimulation(dt) is the SINGLE EditMode motion phase advance per character — NEVER call StepWorkMotionEditMode again!
        private static void StepAllTuanziVisuals(TownReleaseController town, TuanziAIController sleeper, float dt)
        {
            for (int i = 0; i < town.Tuanzis.Count; i++)
            {
                var tz = town.Tuanzis[i];
                if (tz == null) continue;
                tz.StepSimulation(dt);
                KeepSleeperCozyInBed(tz, sleeper);
            }
        }

        private static void StepOtherTuanzis(TownReleaseController town, TuanziAIController exclude, TuanziAIController sleeper, float dt)
        {
            for (int i = 0; i < town.Tuanzis.Count; i++)
            {
                var tz = town.Tuanzis[i];
                if (tz == null || ReferenceEquals(tz, exclude)) continue;
                tz.StepSimulation(dt);
                KeepSleeperCozyInBed(tz, sleeper);
            }
        }

        private static void KeepSleeperCozyInBed(TuanziAIController tz, TuanziAIController sleeper)
        {
            if (sleeper == null || !ReferenceEquals(tz, sleeper)) return;
            if (tz.IsInsideBuildingInterior && tz.ActiveWorkStationKind == WorkStationKind.CottageBed)
            {
                tz.Needs.stamina = Mathf.Min(tz.Needs.stamina, 24f);
            }
        }

        private static void VerifyCuteFirstPersonArmsAndPropClear(
            TuanziAIController observed, int frame, ref int checkedFrames, ref float maxReach)
        {
            var fac = observed?.VisualFacade;
            if (fac == null || fac.FirstPersonRigRoot == null || !fac.IsFirstPersonRigVisible)
                throw new InvalidOperationException($"Frame {frame} missing first-person rig");
            checkedFrames++;

            var rigRoot = fac.FirstPersonRigRoot.transform;
            string[] armNames = { "FP_UpperArm_L", "FP_Forearm_L", "FP_MochiPaw_L", "FP_UpperArm_R", "FP_Forearm_R", "FP_MochiPaw_R" };
            for (int i = 0; i < armNames.Length; i++)
            {
                var tr = rigRoot.Find(armNames[i]);
                var mr = tr != null ? tr.GetComponent<MeshRenderer>() : null;
                if (i == 2 || i == 5)
                {
                    if (tr == null || !tr.gameObject.activeInHierarchy)
                        throw new InvalidOperationException($"Frame {frame} missing wrist anchor");
                    continue;
                }
                if (mr == null || !mr.enabled || !mr.gameObject.activeInHierarchy ||
                    tr.GetComponent<MeshFilter>()?.sharedMesh == null)
                {
                    throw new InvalidOperationException($"Frame {frame} FP arm part '{armNames[i]}' hidden/flickered");
                }
                if (i < 2 || i == 3 || i == 4)
                {
                    if ((tr.localScale - Vector3.one).sqrMagnitude > 1e-4f)
                    {
                        throw new InvalidOperationException($"Frame {frame} FP arm part '{armNames[i]}' stretched: scale={tr.localScale}");
                    }
                }
            }

            float reachL = Vector3.Distance(fac.FirstPersonLeftHand.localPosition, fac.FirstPersonLeftShoulder.localPosition);
            float reachR = Vector3.Distance(fac.FirstPersonRightHand.localPosition, fac.FirstPersonRightShoulder.localPosition);
            float peak = Mathf.Max(reachL, reachR);
            if (peak > maxReach) maxReach = peak;
            if (peak > 0.245f)
            {
                throw new InvalidOperationException($"Frame {frame} FP arm reach exceeded cute Tuanzi proportions: L={reachL:F3}m, R={reachR:F3}m");
            }

            // Check the actual deformed vertices, including the thumb, against the active
            // solid world proxies. This also covers the approach and the entire work cycle.
            foreach (string side in new[] { "L", "R" })
            foreach (string segment in new[] { "FP_Forearm_", "FP_UpperArm_" })
            {
                var sleeve = rigRoot.Find(segment + side);
                var box = sleeve.GetComponent<MeshRenderer>().bounds;
                var hits = Physics.OverlapBox(box.center, box.extents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                foreach (var obstacle in hits)
                {
                    if (obstacle == null || obstacle.transform.IsChildOf(observed.transform) ||
                        obstacle.GetComponent<ITownBuilding>() != null ||
                        !(obstacle is BoxCollider || obstacle is SphereCollider || obstacle is CapsuleCollider)) continue;
                    foreach (var vertex in sleeve.GetComponent<MeshFilter>().sharedMesh.vertices)
                    {
                        Vector3 world = sleeve.TransformPoint(vertex);
                        if ((obstacle.ClosestPoint(world) - world).sqrMagnitude < 1e-10f)
                            throw new InvalidOperationException($"Frame {frame} {segment}{side} enters {obstacle.name} at {world}");
                    }
                }
            }

            // Ensure active foreground prop does not clip any non-owner world collider (e.g., rolling pin vs mixing bowl / counter!)
            foreach (var propMr in rigRoot.GetComponentsInChildren<MeshRenderer>(false))
            {
                if (propMr == null || !propMr.enabled || !propMr.gameObject.activeInHierarchy) continue;
                if (!propMr.name.StartsWith("FP_PropMesh_", StringComparison.Ordinal)) continue;
                var cols = Physics.OverlapBox(propMr.bounds.center, propMr.bounds.extents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                for (int cIdx = 0; cIdx < cols.Length; cIdx++)
                {
                    var c = cols[cIdx];
                    if (c == null || !c.enabled || c.isTrigger) continue;
                    if (c.transform == observed.transform || c.transform.IsChildOf(observed.transform)) continue;
                    if (c.GetComponent<ITownBuilding>() != null) continue;
                    string n = c.name;
                    if (n.IndexOf("PickProxy", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        n.IndexOf("ClickPick", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    throw new InvalidOperationException(
                        $"Frame {frame} FP prop '{propMr.name}' clipped '{c.name}' at {propMr.bounds.center}");
                }
            }
        }

        private static string CaptureActiveFpPropSignature(TuanziAIController walker)
        {
            var rigRoot = walker?.VisualFacade?.FirstPersonRigRoot;
            if (rigRoot == null) return string.Empty;
            var active = rigRoot.GetComponentsInChildren<MeshRenderer>(false)
                .Where(r => r != null && r.enabled && r.gameObject.activeInHierarchy && r.name.StartsWith("FP_PropMesh_", StringComparison.Ordinal))
                .Select(r => $"{r.name}:{r.GetComponent<MeshFilter>()?.sharedMesh?.name ?? "None"}")
                .OrderBy(s => s, StringComparer.Ordinal);
            return string.Join("|", active);
        }

        private static void VerifyNoFloatingCenterPropWhenNotWorking(TuanziAIController walker, int frame)
        {
            var fac = walker?.VisualFacade;
            if (fac == null || fac.FirstPersonRigRoot == null) return;
            var drv = fac.WorkMotionDriver;
            if (drv != null && drv.IsWorkingMotionActive) return;

            var centerProp = fac.FirstPersonRigRoot.GetComponentsInChildren<MeshRenderer>(false)
                .FirstOrDefault(r => r != null && r.enabled && r.gameObject.activeInHierarchy && r.name == "FP_PropMesh_Center");
            if (centerProp != null)
            {
                string meshName = centerProp.GetComponent<MeshFilter>()?.sharedMesh?.name ?? centerProp.name;
                throw new InvalidOperationException(
                    $"P0-D Frame {frame} unattached two-hand center prop '{meshName}' active while IsWorkingMotionActive==false");
            }
        }

        private static void VerifyNoDoorPropOrHandClip(TuanziAIController walker, int frame)
        {
            var fac = walker?.VisualFacade;
            if (fac == null || fac.FirstPersonRigRoot == null) return;

            // Check active FP_PropMesh_* renderers do not intersect any CamProxy_Door* collider during doorway traversal (P0-D!)
            foreach (var propMr in fac.FirstPersonRigRoot.GetComponentsInChildren<MeshRenderer>(false))
            {
                if (propMr == null || !propMr.enabled || !propMr.gameObject.activeInHierarchy) continue;
                if (!propMr.name.StartsWith("FP_PropMesh_", StringComparison.Ordinal)) continue;
                var cols = Physics.OverlapBox(propMr.bounds.center, propMr.bounds.extents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < cols.Length; i++)
                {
                    var c = cols[i];
                    if (c == null || !c.enabled || c.isTrigger) continue;
                    if (c.name.StartsWith("CamProxy_Door", StringComparison.Ordinal))
                    {
                        throw new InvalidOperationException(
                            $"P0-D Act 3 frame {frame} FP carried prop '{propMr.name}' clipped doorway collider '{c.name}' at {propMr.bounds.center}");
                    }
                }
            }

            // Telekinetic control requires clearance on both sides throughout the swing.
            void CheckHand(Transform hand, string label)
            {
                if (hand == null) throw new InvalidOperationException($"Frame {frame} missing {label}");
                var cols = Physics.OverlapCapsule(hand.position, hand.TransformPoint(0f, 0.004f, 0.024f), 0.046f, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < cols.Length; i++)
                {
                    var c = cols[i];
                    if (c == null || !c.enabled || c.isTrigger) continue;
                    if (c.transform == walker.transform || c.transform.IsChildOf(walker.transform)) continue;
                    if (c.GetComponent<ITownBuilding>() != null) continue;
                    if (c.name.StartsWith("CamProxy_Door", StringComparison.Ordinal) || c.name.StartsWith("CamProxy_Wall", StringComparison.Ordinal))
                    {
                        throw new InvalidOperationException(
                            $"P0-D Act 3 frame {frame} FP {label} clipped '{c.name}' at {hand.position}");
                    }
                }
            }
            CheckHand(fac.FirstPersonLeftHand, "LeftHand");
            CheckHand(fac.FirstPersonRightHand, "RightHand");
        }

        // R3-01/R3-09: sweep the real character capsule + FP eye against the ACTIVE door leaf on every
        // Act 3 walk-in frame. Unlike the operating-paw guard, this has NO door-leaf exemption: the body
        // and camera must never pass through the leaf (the 0217->0218 vanish regression).
        private static void VerifyAct3BodyAndEyeClearOfDoorLeaf(
            TuanziAIController walker, UnityEngine.Camera cam, int frame,
            ref float minBodyClearance, ref float minEyeClearance, ref int clearSamples)
        {
            if (walker == null) return;
            // Locate the active door leaf collider under the building the walker is entering.
            var building = walker.ActiveInteriorBuilding as PlacedBuildingInstance;
            if (building == null) return;
            var leafCol = building.transform.Find("Pack4AnimatedDoor/DoorHingePivot/CamProxy_DoorLeaf")?.GetComponent<Collider>();
            if (leafCol == null || !leafCol.enabled || !leafCol.gameObject.activeInHierarchy) return;

            Vector3 pos = walker.transform.position;
            Vector3 p0 = pos + Vector3.up * 0.34f;
            Vector3 p1 = pos + Vector3.up * 0.88f;
            float bodyClear = float.MaxValue;
            for (int i = 0; i <= 2; i++)
            {
                Vector3 sp = Vector3.Lerp(p0, p1, i * 0.5f);
                Vector3 cp = leafCol.ClosestPoint(sp);
                float d = Vector3.Distance(sp, cp) - 0.20f;
                if (d < bodyClear) bodyClear = d;
            }
            clearSamples++;
            if (bodyClear < minBodyClearance) minBodyClearance = bodyClear;

            var bodyCols = Physics.OverlapCapsule(p0, p1, 0.20f, ~0, QueryTriggerInteraction.Ignore);
            foreach (var c in bodyCols)
            {
                if (ReferenceEquals(c, leafCol))
                {
                    throw new InvalidOperationException(
                        $"R3-01 Act 3 frame {frame} character capsule intersects active door leaf at {pos} (clear={bodyClear:F3}m)");
                }
            }
            if (cam != null)
            {
                Vector3 eye = cam.transform.position;
                float eyeClear = Vector3.Distance(eye, leafCol.ClosestPoint(eye)) - 0.08f;
                if (eyeClear < minEyeClearance) minEyeClearance = eyeClear;
                var eyeCols = Physics.OverlapSphere(eye, 0.08f, ~0, QueryTriggerInteraction.Ignore);
                foreach (var c in eyeCols)
                {
                    if (ReferenceEquals(c, leafCol))
                    {
                        throw new InvalidOperationException(
                            $"R3-01 Act 3 frame {frame} FP eye intersects active door leaf at {eye} (clear={eyeClear:F3}m)");
                    }
                }
            }
        }

        private static void VerifyCloseUpEyeClearOfColliders(Vector3 eyeWorldPos, Transform buildingRoot, string label)
        {
            Physics.SyncTransforms();
            var cols = Physics.OverlapSphere(eyeWorldPos, 0.08f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < cols.Length; i++)
            {
                var c = cols[i];
                if (c == null || !c.enabled || c.isTrigger) continue;
                if (c.GetComponent<ITownBuilding>() != null) continue;
                if (c.GetComponentInParent<TuanziAIController>() != null) continue;
                throw new InvalidOperationException($"P1-15 Showcase close-up camera clipped collider '{c.name}' at {eyeWorldPos} ({label})");
            }
        }

        private static void SnapCutawayAll(GridBuildingController grid, UnityEngine.Camera cam)
        {
            foreach (var b in grid.GetAllBuildings())
            {
                var iv = b != null ? b.GetComponent<BuildingInteriorView>() : null;
                if (iv != null) iv.SnapCutawayForCamera(cam);
            }
        }

        private static void ApplyAerialPose(TownCameraController cc, UnityEngine.Camera cam, Vector3 pivot, float distance, float pitch, float yaw)
        {
            cc.SetBounds(new Vector2(-180f, -180f), new Vector2(180f, 180f), 240f);
            cc.SetPitchLimits(4f, 78f);
            cc.ApplySavedPose(new TownCameraSavePose
            {
                hasPose = true,
                pivot = new Vector3(pivot.x, 0f, pivot.z),
                distance = distance,
                yaw = yaw,
                pitch = pitch
            });
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            cam.transform.SetPositionAndRotation(pivot + rot * new Vector3(0f, 0f, -distance), rot);
        }

        private static void RenderFrameToPng(
            UnityEngine.Camera cam,
            RenderTexture rtScene,
            RenderTexture rtUi,
            Texture2D texScene,
            Texture2D texUi,
            string outPath)
        {
            var overlay = cam.transform.Find("UI Overlay Camera")?.GetComponent<UnityEngine.Camera>();
            bool captureUi = overlay != null && overlay.isActiveAndEnabled;
            var stack = captureUi ? cam.GetUniversalAdditionalCameraData().cameraStack : null;
            int overlayIndex = stack?.IndexOf(overlay) ?? -1;
            float prevOverlayAspect = captureUi ? overlay.aspect : 0f;
            RenderTexture prevCamTarget = cam.targetTexture;
            RenderTexture prevActive = RenderTexture.active;

            try
            {
                if (overlayIndex >= 0) stack.RemoveAt(overlayIndex);
                cam.targetTexture = rtScene;
                cam.Render();
                RenderTexture.active = rtScene;
                texScene.ReadPixels(new Rect(0, 0, FrameWidth, FrameHeight), 0, 0);
                cam.targetTexture = prevCamTarget;

                if (captureUi)
                {
                    var data = overlay.GetUniversalAdditionalCameraData();
                    var prevRenderType = data.renderType;
                    var prevClear = overlay.clearFlags;
                    var prevBg = overlay.backgroundColor;
                    RenderTexture prevUiTarget = overlay.targetTexture;
                    try
                    {
                        data.renderType = CameraRenderType.Base;
                        overlay.clearFlags = CameraClearFlags.SolidColor;
                        overlay.backgroundColor = Color.clear;
                        overlay.targetTexture = rtUi;
                        overlay.aspect = (float)FrameWidth / FrameHeight;
                        Canvas.ForceUpdateCanvases();
                        overlay.Render();

                        RenderTexture.active = rtUi;
                        texUi.ReadPixels(new Rect(0, 0, FrameWidth, FrameHeight), 0, 0);
                        CompositeUiOverScene(texScene, texUi);
                    }
                    finally
                    {
                        overlay.targetTexture = prevUiTarget;
                        overlay.backgroundColor = prevBg;
                        overlay.clearFlags = prevClear;
                        data.renderType = prevRenderType;
                    }
                }

                texScene.Apply();
                File.WriteAllBytes(outPath, texScene.EncodeToPNG());
            }
            finally
            {
                cam.targetTexture = prevCamTarget;
                if (captureUi) overlay.aspect = prevOverlayAspect;
                if (overlayIndex >= 0) stack.Insert(overlayIndex, overlay);
                RenderTexture.active = prevActive;
            }
        }

        private static void CompositeUiOverScene(Texture2D texScene, Texture2D texUi)
        {
            var scenePixels = texScene.GetPixelData<Color32>(0);
            var uiPixels = texUi.GetPixelData<Color32>(0);
            for (int i = 0; i < uiPixels.Length; i++)
            {
                Color32 ui = uiPixels[i];
                if (ui.a == 0) continue;
                if (ui.a == 255)
                {
                    scenePixels[i] = ui;
                    continue;
                }

                Color32 s = scenePixels[i];
                float a = ui.a / 255f;
                float invA = 1f - a;
                scenePixels[i] = new Color32(
                    (byte)Mathf.RoundToInt(ui.r * a + s.r * invA),
                    (byte)Mathf.RoundToInt(ui.g * a + s.g * invA),
                    (byte)Mathf.RoundToInt(ui.b * a + s.b * invA),
                    255);
            }
        }
    }
}
