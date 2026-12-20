using System;
using System.Collections.Generic;
using System.Linq;
using TuanTuanTown.Core;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.Sandbox.S7;
using TuanTuanTown.Sandbox.S9;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace TuanTuanTown.Sandbox.S10
{
    /// <summary>
    /// Final Release Town Controller for Town_Release.unity (extends TownS9Controller with full S10 M8_UI_Audio_Polish):
    /// * AudioMixer-routed Day/Night BGM, Weather Ambience, and Q-bounce SFX via TownAudioController.
    /// * TownProgressionTracker (6-category Encyclopedia, 12 Healing Achievements, v4 JSON Save with v1/v2/v3 compatibility).
    /// * Tuanzi Personalization &amp; Naming Panel, Pure Photo Mode (H key), 5-Step Interactive Tutorial, and Pause/Settings Modal (Esc).
    /// * DevDebugOverlay hidden by default and locked to Editor/Development builds for a clean player release.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TownReleaseController : TownS9Controller
    {
        [SerializeField] private TownAudioBankSO audioBank;

        private ResidentFootfalls _footfalls;
        private readonly PaintedRelief _relief = new PaintedRelief();
        private TownAudioController _audioController;
        private TownProgressionTracker _progression;
        private PhotoModeController _photoMode;
        private TownS10HudOverlay _s10Hud;
        private TownScenicVista _scenicVista;

        private Vector3 _initialCamPivot;
        private float _initialCamDistance;
        private bool _camMovedForTutorial;
        private bool _wasPhotoModeActive;
        private float _autoSaveElapsed;

        public TownAudioController AudioController => _audioController;
        public TownProgressionTracker Progression => _progression;
        public PhotoModeController PhotoMode => _photoMode;
        public TownS10HudOverlay S10Hud => _s10Hud;
        public override bool UseJournalHud => true;
        public bool IsFirstPersonObservationActive => CameraController != null && CameraController.IsFirstPersonView;
        public TuanziAIController ObservedFirstPersonTuanzi
        {
            get
            {
                var target = CameraController != null ? CameraController.CurrentFirstPersonTarget : null;
                return target != null && target.FollowTransform != null
                    ? target.FollowTransform.GetComponent<TuanziAIController>()
                    : null;
            }
        }
        public int ActiveMapSeed { get; private set; }
        public string ActiveBiomeName { get; private set; } = string.Empty;
        public string ActiveTopologyName { get; private set; } = string.Empty;
        public DateTime? LastAutoSaveTime { get; private set; }
        public int AutoSaveCount { get; private set; }

        public void ConfigureAudioBank(TownAudioBankSO bank)
        {
            audioBank = bank;
        }

        protected override TownSaveStorage CreateStorage()
        {
            return new TownSaveStorage(TownReleasePaths.GetReleaseSaveDirectory());
        }

        protected override bool ShowSandboxConsoleByDefault => false;
        protected override bool ShowS9SandboxConsoleByDefault => false;
        protected override bool HandleHKeyAsCameraReset => false;
        protected override bool AllowDebugOverlayHotkey => Application.isEditor || Debug.isDebugBuild;
        protected override bool BlockShortcutsForTextInput => _s10Hud != null && _s10Hud.IsTypingInInputField;

        protected override void OnAfterInitialized()
        {
            base.OnAfterInitialized();
            _footfalls = new ResidentFootfalls();
            RefreshFootfalls();

            // 1. Audio Controller (AudioMixer-routed Day/Night BGM + Weather Ambience + SFX + UI)
            _audioController = FindObjectOfType<TownAudioController>();
            if (_audioController == null)
            {
                var audioGo = new GameObject("TownAudioController");
                _audioController = audioGo.AddComponent<TownAudioController>();
            }
            if (audioBank != null) _audioController.SetAudioBank(audioBank);
            _audioController.EnsureInitialized();
            _audioController.StartBgmPlayback();

            // 2. Encyclopedia, 12 Achievements & Tutorial Tracker (ISaveable v4)
            _progression = gameObject.GetComponent<TownProgressionTracker>();
            if (_progression == null) _progression = gameObject.AddComponent<TownProgressionTracker>();
            _progression.BindEvents();
            _progression.ResetToFreshNewGame(startTutorial: true);

            // 3. Pure Photo Mode Controller (H key / top-bar camera button)
            _photoMode = gameObject.GetComponent<PhotoModeController>();
            if (_photoMode == null) _photoMode = gameObject.AddComponent<PhotoModeController>();
            var worldCamera = CameraController != null ? CameraController.ControlledCamera : UnityEngine.Camera.main;
            _photoMode.Build(worldCamera, UiIconSet, visible => Hud?.SetVisible(visible));
            var photoCanvas = _photoMode.ControlBar.GetComponentInParent<Canvas>(true);
            if (worldCamera != null && photoCanvas != null)
                TownS7Hud.BindScreenSpaceCamera(photoCanvas, worldCamera);

            // 4. S10 Release HUD Overlay
            _s10Hud = gameObject.AddComponent<TownS10HudOverlay>();
            _s10Hud.Build(this, Hud, UiIconSet);
            Hud.ApplyCanvasLayer();

            _scenicVista = FindObjectOfType<TownScenicVista>();
            _scenicVista?.BindToGrid(GridBuilding);

            // Wire PointerOverUIChecker and single-owner Esc handling so Pause/Photo/Overlays never fight underlying inputs.
            if (GridBuilding != null)
            {
                GridBuilding.PointerOverUIChecker = IsScreenPointOverReleaseUi;
                GridBuilding.AllowEscapeHandling = false;
            }
            if (CameraController != null)
            {
                CameraController.PointerOverUIChecker = IsScreenPointOverReleaseUi;
                CameraController.AllowEscapeStopFollow = false;
                CameraController.SetPitchLimits(7f, 68f);
                CameraController.SetDioramaFov(39f);
                if (CameraController.ControlledCamera != null && CameraController.ControlledCamera.farClipPlane < 1350f)
                    CameraController.ControlledCamera.farClipPlane = 1350f;
            }
            if (GodHand != null) GodHand.PointerOverUIChecker = IsScreenPointOverReleaseUi;

            // Record initial camera pose for Tutorial Step 1 detection
            if (CameraController != null)
            {
                _initialCamPivot = CameraController.PivotPosition;
                _initialCamDistance = CameraController.CurrentDistance;
            }

            // 5. Consume MainMenu launch request (Continue / Load Slot / Fresh New Game)
            TownSessionLaunchRequest.Consume(out string loadSlot, out bool startFresh, out string saveDirOverride, out int mapSeed);
            if (!string.IsNullOrWhiteSpace(saveDirOverride))
            {
                // Adopt matching storage directory as active session storage so subsequent Save/Load/Backup stay consistent
                SetStorageOverride(new TownSaveStorage(saveDirOverride));
            }
            if (!string.IsNullOrEmpty(loadSlot))
            {
                Load(loadSlot);
            }
            else if (startFresh)
            {
                // Fresh New Game always rolls a unique procedurally planned map & town layout!
                ApplyRandomNewGameTown(mapSeed, announceToast: true);
            }
            else if (TownAudioSettings.HasCompletedTutorialGlobally)
            {
                // Returning player entering scene directly doesn't get interrupted if tutorial was already finished
                _progression.SkipTutorial();
            }

            SyncProgressionFromLiveTown();
            EventBus.Subscribe<GameRestoredEvent>(OnReleaseGameRestored);
            TownAudioSettings.AutoSaveSettingsChanged += ResetAutoSaveTimer;
            SlotsChanged += ResetAutoSaveTimer;
            _autoSaveElapsed = 0f;
        }

        /// <summary>
        /// Regenerates the starter town with a randomized biome terrain, urban topology, orientation, and building lots,
        /// then smoothly re-homes and reassigns all starting Tuanzis onto the newly baked NavMesh.
        /// </summary>
        public RandomTownGenerationResult ApplyRandomNewGameTown(int seed = 0, bool announceToast = true)
        {
            int actualSeed = seed > 0 ? seed : TownSessionLaunchRequest.GenerateFreshRandomSeed();
            if (GridBuilding == null) return default;
            if (IsFirstPersonObservationActive) ExitFirstPersonObservation(toThirdPerson: false);

            // Unassign current workers before clearing existing buildings
            if (Workforce != null)
            {
                var currentWorkers = Tuanzis.ToList();
                for (int i = 0; i < currentWorkers.Count; i++)
                {
                    if (currentWorkers[i] != null) Workforce.UnassignWorker(currentWorkers[i], null, "RandomNewGame");
                }
            }

            bool prevCosts = GridBuilding.EnforceEconomyCosts;
            RandomTownGenerationResult result;
            _progression?.UnbindEvents();
            try
            {
                GridBuilding.EnforceEconomyCosts = false;
                result = TownUrbanPlanner.PopulateRandomPlannedStarterTown(GridBuilding, actualSeed);
            }
            finally
            {
                GridBuilding.EnforceEconomyCosts = prevCosts;
                _progression?.BindEvents();
            }

            ActiveMapSeed = result.Seed;
            ActiveBiomeName = result.BiomeName;
            ActiveTopologyName = result.TopologyName;

            if (Workforce != null)
            {
                Workforce.SyncAllBuildingsFromRegistry();
                RehomeStarterResidentsForNewLayout();
            }

            Economy?.RefreshDerived();
            _scenicVista?.RefreshClearableMounds(GridBuilding);
            FrameCameraOnCurrentTown();
            if (CameraController != null)
            {
                _initialCamPivot = CameraController.PivotPosition;
                _initialCamDistance = CameraController.CurrentDistance;
                _camMovedForTutorial = false;
            }

            SyncProgressionFromLiveTown();

            if (announceToast)
            {
                Feedback(true, $"全新随机小镇 · {result.BiomeName} · {result.TopologyName} (#{result.Seed})");
            }

            Debug.Log($"[TownRelease] Random New Game generated: seed={result.Seed}, biome={result.BiomeName}, topology={result.TopologyName}, audit={result.Audit.SummaryText}");
            return result;
        }

        private void RehomeStarterResidentsForNewLayout()
        {
            if (TuanziRootTransform == null || Workforce == null || GridBuilding == null) return;

            var plaza = Workforce.FindNearestBuilding(Vector3.zero, "B_TownPlaza", null, true);
            Vector3 plazaAnchor = TownBuildingRegistry.IsAlive(plaza) ? plaza.EntranceWorldPosition : Vector3.zero;
            var jobs = StarterWorkplaces;
            Vector3 minBounds = GridBuilding.CurrentWorldMin;
            Vector3 maxBounds = GridBuilding.CurrentWorldMax;

            for (int i = 0; i < TuanziRootTransform.childCount; i++)
            {
                var resident = TuanziRootTransform.GetChild(i).GetComponent<TuanziAIController>();
                if (resident == null || resident.IsTemporaryVisitor) continue;

                string targetBuildingId = jobs != null && i < jobs.Count ? jobs[i] : null;
                ITownBuilding targetBuilding = !string.IsNullOrEmpty(targetBuildingId)
                    ? Workforce.FindNearestBuilding(plazaAnchor, targetBuildingId, null, true)
                    : null;

                Vector3 anchor = TownBuildingRegistry.IsAlive(targetBuilding) ? targetBuilding.EntranceWorldPosition : plazaAnchor;
                float angle = i * 1.15f;
                Vector3 desired = anchor + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (1.1f + (i % 3) * 0.45f);
                if (!TuanziAIController.TryFindNearestWalkablePosition(desired, minBounds, maxBounds, out Vector3 safePos, fallbackHint: anchor))
                {
                    safePos = anchor;
                }

                resident.transform.position = safePos;
                var agent = resident.GetComponent<NavMeshAgent>();
                if (agent != null && agent.enabled)
                {
                    agent.Warp(safePos);
                    if (agent.isOnNavMesh) agent.ResetPath();
                }

                if (TownBuildingRegistry.IsAlive(targetBuilding))
                {
                    Workforce.AssignWorkerToBuilding(resident, targetBuilding, announceBubble: false);
                }
            }
        }

        private void FrameCameraOnCurrentTown()
        {
            if (CameraController == null || GridBuilding == null) return;
            Vector3 sum = Vector3.zero;
            int count = 0;
            foreach (var b in GridBuilding.GetAllBuildings())
            {
                if (b == null) continue;
                sum += b.transform.position;
                count++;
            }
            Vector3 center = count > 0 ? sum / count : new Vector3(0f, 0f, -1f);
            center.y = 0f;
            CameraController.ResetToHomeView();
            CameraController.SetTargetPivot(center);
            CameraController.SetYawDegrees(-8f);
            CameraController.SetZoomNormalized(0.66f);
            CameraController.SnapImmediate();
        }

        private void LateUpdate() => RefreshFootfalls();

        public void RefreshFootfalls()
        {
            if (GridBuilding != null) _relief.Sync(GridBuilding);
            if (CameraController && CameraController.ControlledCamera && Workforce)
                _footfalls?.Draw(Tuanzis, CameraController.ControlledCamera);
        }

        protected override void OnDestroy()
        {
            _footfalls?.Release();
            _relief.Release();
            EventBus.Unsubscribe<GameRestoredEvent>(OnReleaseGameRestored);
            TownAudioSettings.AutoSaveSettingsChanged -= ResetAutoSaveTimer;
            SlotsChanged -= ResetAutoSaveTimer;
            Time.timeScale = 1f;
            base.OnDestroy();
        }

        public bool EnterFirstPersonObservation(TuanziAIController target)
        {
            if (CameraController == null || target == null || target.VisualFacade == null) return false;
            if (!(target.VisualFacade is IFirstPersonViewTarget fpTarget)) return false;

            GridBuilding?.ExitBuildMode();
            GridBuilding?.SelectBuilding(null);
            GodHand?.CancelGrab();
            _s10Hud?.CloseNonModalS10Panels();
            Hud?.CloseAllLeftDrawers();

            CameraController.StartFirstPersonView(fpTarget);
            UpdateGrabInput();
            return CameraController.IsFirstPersonView;
        }

        public void ExitFirstPersonObservation(bool toThirdPerson = false)
        {
            if (CameraController == null || !CameraController.IsFirstPersonView) return;
            CameraController.StopFirstPersonView(returnToThirdPersonFollow: toThirdPerson);
            UpdateGrabInput();
        }

        public void CycleFirstPersonTuanzi(int delta)
        {
            if (delta == 0) return;
            var residents = new List<TuanziAIController>();
            foreach (var t in Tuanzis)
            {
                if (t != null && t.gameObject != null && t.gameObject.activeInHierarchy && !t.IsTemporaryVisitor)
                    residents.Add(t);
            }
            if (residents.Count == 0) return;

            var current = ObservedFirstPersonTuanzi;
            int idx = current != null ? residents.IndexOf(current) : 0;
            if (idx < 0) idx = 0;
            int next = ((idx + delta) % residents.Count + residents.Count) % residents.Count;
            EnterFirstPersonObservation(residents[next]);
        }

        protected override void UpdateGrabInput()
        {
            bool typing = BlockShortcutsForTextInput;
            bool pauseOpen = _s10Hud != null && _s10Hud.PauseModal != null && _s10Hud.PauseModal.IsOpen;
            bool transitioning = _s10Hud != null && _s10Hud.IsFadingOut;
            bool photoActive = _photoMode != null && _photoMode.IsPhotoModeActive;
            bool firstPerson = IsFirstPersonObservationActive;

            if (photoActive && !_wasPhotoModeActive)
            {
                GridBuilding?.ExitBuildMode();
                GridBuilding?.SelectBuilding(null);
                GodHand?.CancelGrab();
            }
            _wasPhotoModeActive = photoActive;

            if (pauseOpen || transitioning)
            {
                if (GridBuilding != null) GridBuilding.InputEnabled = false;
                if (GodHand != null) GodHand.InputEnabled = false;
                if (CameraController != null) CameraController.InputEnabled = false;
                return;
            }

            if (photoActive || firstPerson)
            {
                if (GridBuilding != null)
                {
                    GridBuilding.InputEnabled = false;
                    if (GridBuilding.CurrentMode != BuildToolMode.None) GridBuilding.ExitBuildMode();
                    if (GridBuilding.GroundPaintController != null && GridBuilding.GroundPaintController.ShowBuildGrid)
                        GridBuilding.SetBuildGridVisible(false);
                }
                if (GodHand != null)
                {
                    if (GodHand.IsGrabbing) GodHand.CancelGrab();
                    GodHand.InputEnabled = false;
                }
                if (CameraController != null) CameraController.InputEnabled = !typing;
                return;
            }

            if (typing)
            {
                if (GridBuilding != null) GridBuilding.InputEnabled = false;
                if (GodHand != null) GodHand.InputEnabled = false;
                if (CameraController != null) CameraController.InputEnabled = false;
                return;
            }

            if (GridBuilding != null) GridBuilding.InputEnabled = true;
            if (CameraController != null) CameraController.InputEnabled = true;
            base.UpdateGrabInput();
        }

        protected override void Update()
        {
            base.Update();

            if (!Application.isPlaying) return;

            bool typing = BlockShortcutsForTextInput;
            bool transitioning = _s10Hud != null && _s10Hud.IsFadingOut;
            if (typing || transitioning) return;

            // H key: Pure Photo Mode toggle!
            if (Input.GetKeyDown(KeyCode.H))
            {
                if (_s10Hud?.PauseModal == null || !_s10Hud.PauseModal.IsOpen)
                {
                    _s10Hud?.CloseNonModalS10Panels();
                    _photoMode?.TogglePhotoMode();
                    UpdateGrabInput();
                }
            }

            // Home key: camera reset shortcut in Release mode
            if (Input.GetKeyDown(KeyCode.Home))
            {
                if (_s10Hud?.PauseModal == null || !_s10Hud.PauseModal.IsOpen)
                {
                    ResetCamera();
                }
            }

            // Esc priority chain (single owner): PhotoMode -> PauseModal -> S10 panels -> BuildMode -> SelectedBuilding -> CameraFollow -> PauseModal
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                HandleEscapeKey();
                UpdateGrabInput();
            }

            // Periodic Auto-Save while actively playing (real-time pace, skipped while paused/dragging/photo mode)
            bool pauseOpen = _s10Hud != null && _s10Hud.PauseModal != null && _s10Hud.PauseModal.IsOpen;
            bool photoActive = _photoMode != null && _photoMode.IsPhotoModeActive;
            bool busyInteracting = (GodHand != null && GodHand.IsGrabbing) ||
                                   (GridBuilding != null && GridBuilding.CurrentMode != BuildToolMode.None);
            if (!pauseOpen && !photoActive && !busyInteracting && Time.timeScale > 0.001f)
            {
                StepAutoSaveTimer(Time.unscaledDeltaTime);
            }
        }

        public void ResetAutoSaveTimer()
        {
            _autoSaveElapsed = 0f;
        }

        public string GetAutoSaveStatusText()
        {
            if (!TownAudioSettings.AutoSaveEnabled) return "已暂停定时自动存档";
            if (LastAutoSaveTime.HasValue)
                return $"上次自动存档 {LastAutoSaveTime.Value:HH:mm}（快速存档槽）";
            return $"每 {TownAudioSettings.AutoSaveIntervalMinutes} 分钟写入快速存档槽";
        }

        public bool StepAutoSaveTimer(float elapsedSeconds, bool showToast = true)
        {
            if (!TownAudioSettings.AutoSaveEnabled) return false;
            float intervalSeconds = Mathf.Max(1, TownAudioSettings.AutoSaveIntervalMinutes) * 60f;
            _autoSaveElapsed += Mathf.Max(0f, elapsedSeconds);
            if (_autoSaveElapsed < intervalSeconds) return false;
            return TryPerformAutoSave(showToast);
        }

        public bool TryPerformAutoSave(bool showToast = true)
        {
            _autoSaveElapsed = 0f;
            bool ok = Save(SaveLoadManager.QuicksaveSlot);
            if (ok)
            {
                LastAutoSaveTime = DateTime.Now;
                AutoSaveCount++;
                if (showToast) Feedback(true, "已自动存档至快速存档槽");
            }
            return ok;
        }

        public bool IsScreenPointOverReleaseUi(Vector2 screenPos)
        {
            if (_s10Hud != null && _s10Hud.IsFadingOut) return true;
            if (_photoMode != null && _photoMode.IsPointOverPhotoUi(screenPos)) return true;
            return IsScreenPointOverUi(screenPos);
        }

        public bool HasPlayerMovedCameraForTutorial()
        {
            if (_camMovedForTutorial) return true;
            if (CameraController == null) return false;
            float moved = Vector3.Distance(CameraController.PivotPosition, _initialCamPivot);
            float zoomed = Mathf.Abs(CameraController.CurrentDistance - _initialCamDistance);
            if (moved > 1.2f || zoomed > 1.2f)
            {
                _camMovedForTutorial = true;
                return true;
            }
            return false;
        }

        public void SyncProgressionFromLiveTown()
        {
            if (_progression == null || GridBuilding == null || Economy == null) return;

            var buildingIds = GridBuilding.GetAllBuildings().Select(b => b.BuildingId);
            var ownedResources = new List<TownResourceType>();
            foreach (TownResourceType res in Enum.GetValues(typeof(TownResourceType)))
            {
                if (Economy.GetAmount(res) > 0 || Economy.Inventory.GetTotalProduced(res) > 0)
                    ownedResources.Add(res);
            }
            var professions = Tuanzis.Where(t => t != null && !t.IsTemporaryVisitor).Select(t => t.CurrentProfession.ToString());
            var plants = Tuanzis.Where(t => t != null && !t.IsTemporaryVisitor).Select(t => (int)t.CurrentPlant);
            var techs = new List<TownTechId>();
            if (WorldLoop != null)
            {
                foreach (TownTechId tid in Enum.GetValues(typeof(TownTechId)))
                {
                    if (WorldLoop.IsTechUnlocked(tid)) techs.Add(tid);
                }
            }

            _progression.SyncFromLiveTown(
                buildingIds,
                ownedResources,
                professions,
                plants,
                Economy.CurrentStarLevel,
                techs,
                Wonder != null && Wonder.IsWonderComplete,
                Wonder != null && Wonder.HasGraduated);
            _s10Hud?.Refresh();
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            if (_s10Hud != null)
            {
                _s10Hud.FadeOutAndRun(() => SceneManager.LoadScene(TownReleasePaths.MainMenuSceneName));
            }
            else
            {
                SceneManager.LoadScene(TownReleasePaths.MainMenuSceneName);
            }
        }

        public void QuitGame()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void HandleEscapeKey()
        {
            if (_photoMode != null && _photoMode.IsPhotoModeActive)
            {
                _photoMode.ExitPhotoMode();
                return;
            }

            if (_s10Hud?.PauseModal != null && _s10Hud.PauseModal.IsOpen)
            {
                _s10Hud.PauseModal.SetOpen(false);
                return;
            }

            if (IsFirstPersonObservationActive)
            {
                ExitFirstPersonObservation(toThirdPerson: false);
                return;
            }

            if (_s10Hud != null && _s10Hud.CloseJournalMenu()) return;
            if (WorldHud != null && WorldHud.IsTechPanelOpen) { WorldHud.SetTechPanelOpen(false); return; }

            if (WonderHud != null && WonderHud.IsGraduationCardOpen)
            {
                WonderHud.SetGraduationCardOpen(false);
                return;
            }

            if (WonderHud != null && WonderHud.IsWonderPanelOpen)
            {
                WonderHud.SetWonderPanelOpen(false);
                return;
            }

            if (_s10Hud != null &&
                ((_s10Hud.EncyclopediaPanel != null && _s10Hud.EncyclopediaPanel.IsOpen) ||
                 (_s10Hud.CustomizePanel != null && _s10Hud.CustomizePanel.IsOpen)))
            {
                _s10Hud.CloseNonModalS10Panels();
                return;
            }

            if (Hud != null && Hud.CloseAllLeftDrawers())
            {
                return;
            }

            if (GridBuilding != null && GridBuilding.CurrentMode != BuildToolMode.None)
            {
                EnterGrabMode();
                return;
            }

            if (Hud != null && Hud.BuildBarExpanded) { Hud.ToggleBuildBar(); return; }

            if (GridBuilding != null && GridBuilding.SelectedBuilding != null)
            {
                GridBuilding.SelectBuilding(null);
                return;
            }

            if (CameraController != null && CameraController.IsFollowing)
            {
                CameraController.StopFollow();
                return;
            }

            _s10Hud?.PauseModal?.SetOpen(true);
        }

        private void OnReleaseGameRestored(GameRestoredEvent evt)
        {
            if (evt.Success)
            {
                _scenicVista?.RefreshClearableMounds(GridBuilding);
                SyncProgressionFromLiveTown();
                _s10Hud?.Refresh();
            }
        }
    }
}
