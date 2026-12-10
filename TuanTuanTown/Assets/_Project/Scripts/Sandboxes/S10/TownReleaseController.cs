using System;
using System.Collections.Generic;
using System.Linq;
using TuanTuanTown.Core;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.Sandbox.S7;
using TuanTuanTown.Sandbox.S9;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;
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

        private TownAudioController _audioController;
        private TownProgressionTracker _progression;
        private PhotoModeController _photoMode;
        private TownS10HudOverlay _s10Hud;

        private Vector3 _initialCamPivot;
        private float _initialCamDistance;
        private bool _camMovedForTutorial;
        private bool _wasPhotoModeActive;

        public TownAudioController AudioController => _audioController;
        public TownProgressionTracker Progression => _progression;
        public PhotoModeController PhotoMode => _photoMode;
        public TownS10HudOverlay S10Hud => _s10Hud;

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
            }
            if (GodHand != null) GodHand.PointerOverUIChecker = IsScreenPointOverReleaseUi;

            // Record initial camera pose for Tutorial Step 1 detection
            if (CameraController != null)
            {
                _initialCamPivot = CameraController.PivotPosition;
                _initialCamDistance = CameraController.CurrentDistance;
            }

            // 5. Consume MainMenu launch request (Continue / Load Slot / Fresh New Game)
            TownSessionLaunchRequest.Consume(out string loadSlot, out bool startFresh, out string saveDirOverride);
            if (!string.IsNullOrWhiteSpace(saveDirOverride))
            {
                // Adopt matching storage directory as active session storage so subsequent Save/Load/Backup stay consistent
                SetStorageOverride(new TownSaveStorage(saveDirOverride));
            }
            if (!string.IsNullOrEmpty(loadSlot))
            {
                Load(loadSlot);
            }
            else if (!startFresh && TownAudioSettings.HasCompletedTutorialGlobally)
            {
                // Returning player entering scene directly doesn't get interrupted if tutorial was already finished
                _progression.SkipTutorial();
            }

            SyncProgressionFromLiveTown();
            EventBus.Subscribe<GameRestoredEvent>(OnReleaseGameRestored);
        }

        protected override void OnDestroy()
        {
            EventBus.Unsubscribe<GameRestoredEvent>(OnReleaseGameRestored);
            Time.timeScale = 1f;
            base.OnDestroy();
        }

        protected override void UpdateGrabInput()
        {
            bool typing = BlockShortcutsForTextInput;
            bool pauseOpen = _s10Hud != null && _s10Hud.PauseModal != null && _s10Hud.PauseModal.IsOpen;
            bool transitioning = _s10Hud != null && _s10Hud.IsFadingOut;
            bool photoActive = _photoMode != null && _photoMode.IsPhotoModeActive;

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

            if (photoActive)
            {
                if (GridBuilding != null)
                {
                    GridBuilding.InputEnabled = false;
                    if (GridBuilding.GroundPaintController != null && GridBuilding.GroundPaintController.ShowBuildGrid)
                        GridBuilding.SetBuildGridVisible(false);
                }
                if (GodHand != null) GodHand.InputEnabled = false;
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

            if (GridBuilding != null && GridBuilding.CurrentMode != BuildToolMode.None)
            {
                EnterGrabMode();
                return;
            }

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
                SyncProgressionFromLiveTown();
                _s10Hud?.Refresh();
            }
        }
    }
}
