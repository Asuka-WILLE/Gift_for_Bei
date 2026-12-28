using System;
using System.Collections.Generic;
using System.Linq;
using TuanTuanTown.Core;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.Sandbox.S7;
using TuanTuanTown.Sandbox.S9;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.TuanziVisual;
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
    public sealed class TownReleaseController : TownS9Controller, ITownFirstPersonInteractService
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
        private int _autoSaveRingIndex;
        private float _lastMilestoneAutoSaveTime = -100f;
        private float _fpCheerCooldown;
        private float _fpWaveCooldown;
        private Texture2D _cursorOpen;
        private Texture2D _cursorGrab;
        private bool _cursorIsGrabbing;
        private bool _exitAutoSaved;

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
        public string LastAutoSaveRingSlot { get; private set; }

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
            // Push saved graphics quality / resolution / VSync presets live right after town init.
            TownGraphicsSettingsApplier.ApplyCurrentSettings();
            Economy.CampaignResearch = true;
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
            _photoMode.SetOutputDirectoryOverride(TownReleasePaths.GetReleaseScreenshotsDirectory());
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
            else
            {
                PersonalizeBeibeiStarterTuanzis();
                if (TownAudioSettings.HasCompletedTutorialGlobally)
                {
                    // Returning player entering scene directly doesn't get interrupted if tutorial was already finished
                    _progression.SkipTutorial();
                }
            }

            InitAutoSaveRingIndex();
            InitCozyCursors();
            SyncProgressionFromLiveTown();
            EventBus.Subscribe<GameRestoredEvent>(OnReleaseGameRestored);
            TownAudioSettings.AutoSaveSettingsChanged += ResetAutoSaveTimer;
            SlotsChanged += ResetAutoSaveTimer;
            // Milestone-driven rotating auto-saves (star-up / zone unlock / wonder advance), throttled to 15s.
            TownFirstPersonInteractRegistry.Register(this);
            EventBus.Subscribe<StarLevelChangedEvent>(OnStarLevelMilestone);
            EventBus.Subscribe<MapBoundsChangedEvent>(OnZoneUnlockedMilestone);
            EventBus.Subscribe<WonderStageAdvancedEvent>(OnWonderAdvancedMilestone);
            _autoSaveElapsed = 0f;
        }

        private void OnStarLevelMilestone(StarLevelChangedEvent evt) => OnMilestoneAutoSave("星级提升");

        private void OnZoneUnlockedMilestone(MapBoundsChangedEvent evt) => OnMilestoneAutoSave("区域解锁");

        private void OnWonderAdvancedMilestone(WonderStageAdvancedEvent evt) => OnMilestoneAutoSave("奇观推进");

        private void OnMilestoneAutoSave(string reasonTag)
        {
            if (!Application.isPlaying) return;
            if (!TownAudioSettings.AutoSaveEnabled) return;
            if (Time.unscaledTime - _lastMilestoneAutoSaveTime < 15f) return;
            _lastMilestoneAutoSaveTime = Time.unscaledTime;
            TryPerformAutoSave(showToast: true, reasonTag);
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

            PersonalizeBeibeiStarterTuanzis();
            foreach (var resident in Tuanzis)
                if (resident != null && !resident.IsTemporaryVisitor && resident.DisplayName != "小贝贝")
                    resident.VisualFacade?.SetDisplayName(PickResidentName());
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
                Feedback(true, $"欢迎贝贝来到专属「{result.BiomeName}」· {result.TopologyName}！");
            }

            Debug.Log($"[TownRelease] Random New Game generated: seed={result.Seed}, biome={result.BiomeName}, topology={result.TopologyName}, audit={result.Audit.SummaryText}");
            return result;
        }

        private void PersonalizeBeibeiStarterTuanzis()
        {
            foreach (var t in Tuanzis)
            {
                if (t == null || t.IsTemporaryVisitor) continue;
                if (string.Equals(t.DisplayName, "镇民糯米", StringComparison.Ordinal))
                {
                    t.VisualFacade?.SetDisplayName("小贝贝");
                    t.VisualFacade?.ExpressionController?.SetCandyTintPreset(TuanziExpressionController.CandyTintPreset.SakuraPink);
                    t.Wardrobe?.ClearHeadHat();
                    t.SetPlant(TuanziPlantId.Strawberry);
                }
                else if (string.Equals(t.DisplayName, "镇民麻薯", StringComparison.Ordinal))
                {
                    t.VisualFacade?.ExpressionController?.SetCandyTintPreset(TuanziExpressionController.CandyTintPreset.ButterCream);
                    t.Wardrobe?.ClearHeadHat();
                    t.SetPlant(TuanziPlantId.Clover);
                }
            }
        }

        public void TriggerCozyMiniFireworks()
        {
            var plaza = Workforce?.FindNearestBuilding(Vector3.zero, "B_TownPlaza", null, false);
            Vector3 spot = TownBuildingRegistry.IsAlive(plaza) ? plaza.WorldCenter : Vector3.zero;
            Wonder?.TriggerCozyMiniFireworks(spot);
            _audioController?.PlayUiClick(1.26f);
            Feedback(true, "砰！满天专属烟花送给贝贝~");
        }

        public void RestartTutorialFresh()
        {
            _camMovedForTutorial = false;
            if (CameraController != null)
            {
                _initialCamPivot = CameraController.PivotPosition;
                _initialCamDistance = CameraController.CurrentDistance;
            }
            _progression?.RestartTutorial();
            _s10Hud?.Refresh();
        }

        private void InitAutoSaveRingIndex()
        {
            if (Storage == null) return;
            var ringSlots = SaveLoadManager.AutoSaveRingSlots;
            int oldestIdx = 0;
            DateTime oldestUtc = DateTime.MaxValue;
            for (int i = 0; i < ringSlots.Length; i++)
            {
                var info = Storage.InspectSlot(ringSlots[i]);
                if (!info.exists || info.isCorrupted)
                {
                    _autoSaveRingIndex = i;
                    return;
                }
                DateTime parsed = DateTime.TryParse(info.savedAtUtc, out DateTime dt) ? dt.ToUniversalTime() : DateTime.MinValue;
                if (parsed < oldestUtc)
                {
                    oldestUtc = parsed;
                    oldestIdx = i;
                }
            }
            _autoSaveRingIndex = oldestIdx;
        }

        private void InitCozyCursors()
        {
            if (Application.isBatchMode) return;
            _cursorOpen = Resources.Load<Texture2D>("Cursors/Cursor_HandOpen");
            _cursorGrab = Resources.Load<Texture2D>("Cursors/Cursor_HandGrab");
            _cursorIsGrabbing = false;
            if (_cursorOpen != null)
            {
                Cursor.SetCursor(_cursorOpen, new Vector2(8f, 6f), CursorMode.Auto);
            }
        }

        private void UpdateCozyCursor()
        {
            if (Application.isBatchMode || _cursorOpen == null || _cursorGrab == null) return;
            bool grabbing = GodHand != null && GodHand.IsGrabbing;
            if (grabbing == _cursorIsGrabbing) return;
            _cursorIsGrabbing = grabbing;
            Cursor.SetCursor(
                grabbing ? _cursorGrab : _cursorOpen,
                grabbing ? new Vector2(22f, 20f) : new Vector2(8f, 6f),
                CursorMode.Auto);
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
            if (!Application.isBatchMode)
            {
                Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            }
            _footfalls?.Release();
            _relief.Release();
            TownFirstPersonInteractRegistry.Unregister(this);
            EventBus.Unsubscribe<GameRestoredEvent>(OnReleaseGameRestored);
            TownAudioSettings.AutoSaveSettingsChanged -= ResetAutoSaveTimer;
            SlotsChanged -= ResetAutoSaveTimer;
            EventBus.Unsubscribe<StarLevelChangedEvent>(OnStarLevelMilestone);
            EventBus.Unsubscribe<MapBoundsChangedEvent>(OnZoneUnlockedMilestone);
            EventBus.Unsubscribe<WonderStageAdvancedEvent>(OnWonderAdvancedMilestone);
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

        public void WatchFromFixedCamera(TuanziAIController actor)
        {
            if (actor == null || CameraController == null || CameraController.IsCinematicOrbit) return;
            if (IsFirstPersonObservationActive) ExitFirstPersonObservation();
            GridBuilding?.ExitBuildMode();
            GridBuilding?.SelectBuilding(null);
            GodHand?.CancelGrab();
            _s10Hud?.CloseNonModalS10Panels();
            Hud?.CloseAllLeftDrawers();
            CameraController.WatchAt(actor.transform.position + Vector3.up * .58f, actor.transform.eulerAngles.y);
            UpdateGrabInput();
            Feedback(true,"定点观看 · V 切换机位 · Esc 退出");
        }

        public void ExitFirstPersonObservation(bool toThirdPerson = false)
        {
            if (CameraController == null || !CameraController.IsFirstPersonView) return;
            CameraController.StopFirstPersonView(returnToThirdPersonFollow: toThirdPerson);
            UpdateGrabInput();
        }

        public void CycleObservedJob()
        {
            var actor = ObservedFirstPersonTuanzi;
            if (actor == null || actor.IsTemporaryVisitor || Workforce == null || Economy == null) return;
            var options = new SortedDictionary<int, ITownBuilding>();
            foreach (var b in TownBuildingRegistry.Buildings)
            {
                if (!TownBuildingRegistry.IsAlive(b) || !b.IsConstructed || !Economy.CanScheduleAt(b) ||
                    Workforce.GetAssignedWorkerCount(b) >= Economy.GetMaxWorkers(b)) continue;
                var profession = TuanziProfessionCatalogSO.ResolveProfessionForBuilding(b.BuildingId, true);
                if (profession == actor.CurrentProfession || profession == TuanziProfessionId.Citizen) continue;
                int key = (int)profession;
                if (!options.TryGetValue(key, out var prev) ||
                    (b.WorldCenter - actor.transform.position).sqrMagnitude < (prev.WorldCenter - actor.transform.position).sqrMagnitude)
                    options[key] = b;
            }
            ITownBuilding next = null;
            foreach (var option in options)
            {
                if (next == null) next = option.Value;
                if (option.Key > (int)actor.CurrentProfession) { next = option.Value; break; }
            }
            if (next != null) Workforce.AssignWorkerToBuilding(actor, next, true, "FirstPerson");
            _s10Hud?.ShowFirstPersonFeedback(next == null ? "其他职业暂时没有空岗" :
                $"{actor.DisplayName} 已调往{next.DisplayName}", CozyUiTheme.PositiveGreen);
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
            bool modalOpen = (Hud!=null && Hud.MarketOpen) || (_s10Hud != null && _s10Hud.IsAnyFullScreenModalOpen);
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

            if (pauseOpen || modalOpen || transitioning)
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
            if(Hud!=null && Hud.MarketOpen)
            {
                if(Input.GetKeyDown(KeyCode.Escape)) Hud.CloseMarket();
                return;
            }

            bool typing = BlockShortcutsForTextInput;
            bool transitioning = _s10Hud != null && _s10Hud.IsFadingOut;
            if (typing || transitioning) return;

            UpdateCozyCursor();

            if (_fpCheerCooldown > 0f) _fpCheerCooldown = Mathf.Max(0f, _fpCheerCooldown - Time.unscaledDeltaTime);
            if (_fpWaveCooldown > 0f) _fpWaveCooldown = Mathf.Max(0f, _fpWaveCooldown - Time.unscaledDeltaTime);

            bool pauseOpen = _s10Hud != null && _s10Hud.PauseModal != null && _s10Hud.PauseModal.IsOpen;
            bool modalOpen = _s10Hud != null && _s10Hud.IsAnyFullScreenModalOpen;
            bool photoActive = _photoMode != null && _photoMode.IsPhotoModeActive;

            // First-Person View quick interactions: Space = Wave & Heart, E = Station Cheer Boost!
            if (IsFirstPersonObservationActive && !pauseOpen && !modalOpen && !photoActive)
            {
                if (Input.GetKeyDown(KeyCode.LeftArrow)) CycleFirstPersonTuanzi(-1);
                else if (Input.GetKeyDown(KeyCode.RightArrow)) CycleFirstPersonTuanzi(1);
                else if (Input.GetKeyDown(KeyCode.J)) CycleObservedJob();
                else if (Input.GetKeyDown(KeyCode.Space))
                {
                    TriggerWaveAndHeart(out _, out _);
                }
                else if (Input.GetKeyDown(KeyCode.E))
                {
                    TriggerStationCheer(out _, out _);
                }
            }

            if (!pauseOpen && !modalOpen && !IsFirstPersonObservationActive && CameraController != null &&
                !CameraController.IsCinematicOrbit && Input.GetKeyDown(KeyCode.V))
                Feedback(true, CameraController.CycleWatchView() + " · V 切换 · Esc 退出");

            // H key: Pure Photo Mode toggle!
            if (Input.GetKeyDown(KeyCode.H))
            {
                if (!pauseOpen && (!modalOpen || photoActive))
                {
                    _s10Hud?.CloseNonModalS10Panels();
                    _photoMode?.TogglePhotoMode();
                    UpdateGrabInput();
                }
            }

            // Home key: camera reset shortcut in Release mode
            if (Input.GetKeyDown(KeyCode.Home))
            {
                if (!pauseOpen && !modalOpen)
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

            // Ctrl/Cmd+Z = Undo, Ctrl/Cmd+Shift+Z or Ctrl/Cmd+Y = Redo (build actions only)
            bool modifierHeld = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
                                Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand);
            if (modifierHeld && !pauseOpen && !modalOpen && !photoActive && !IsFirstPersonObservationActive)
            {
                if (Input.GetKeyDown(KeyCode.Z))
                {
                    if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) TryRedoBuildAction();
                    else TryUndoBuildAction();
                }
                else if (Input.GetKeyDown(KeyCode.Y))
                {
                    TryRedoBuildAction();
                }
            }

            // Periodic Auto-Save while actively playing (real-time pace, skipped while paused/modal/dragging/photo mode)
            bool busyInteracting = (GodHand != null && GodHand.IsGrabbing) ||
                                   (GridBuilding != null && GridBuilding.CurrentMode != BuildToolMode.None);
            if (!pauseOpen && !modalOpen && !photoActive && !busyInteracting && Time.timeScale > 0.001f)
            {
                StepAutoSaveTimer(Time.unscaledDeltaTime);
            }
        }

        public bool TriggerWaveAndHeart(out int greetedCount, out string message)
        {
            greetedCount = 0;
            var actor = ObservedFirstPersonTuanzi;
            if (actor == null)
            {
                message = "请先进入任意团子的第一视角哦~";
                return false;
            }
            if (_fpWaveCooldown > 0.01f)
            {
                message = "稍微喘口气再挥手比心吧~";
                _s10Hud?.ShowFirstPersonFeedback(message, CozyUiTheme.FromHex("#FFDCE6"));
                return false;
            }
            _fpWaveCooldown = 0.8f;

            Vector3 origin = actor.transform.position;
            foreach (var other in Tuanzis)
            {
                if (other == null || ReferenceEquals(other, actor) || other.IsTemporaryVisitor) continue;
                if (Vector3.Distance(origin, other.transform.position) <= 10.5f)
                {
                    other.ReactToFirstPersonWave(origin);
                    greetedCount++;
                    if (greetedCount >= 3) break;
                }
            }

            actor.Needs.mood = Mathf.Min(100f, actor.Needs.mood + 10f);
            actor.Needs.ClampAll();

            // Spawn 3D floating hearts right in front of the active first-person camera so they are unmistakably visible!
            var cam = CameraController != null ? CameraController.ControlledCamera : UnityEngine.Camera.main;
            Vector3 frontPos = cam != null
                ? cam.transform.position + cam.transform.forward * 1.55f - Vector3.up * 0.65f
                : origin + Vector3.up * 0.5f;
            EventBus.Publish(new TownSpecialPlayVfxEvent("Heart", frontPos, 10));
            EventBus.Publish(new FirstPersonWaveEvent(actor.gameObject, actor.DisplayName, greetedCount, origin));
            actor.GetTraitVoiceTuning(out float pitchOff, out float tempoMul);
            EventBus.Publish(new TuanziVoiceUtteranceEvent(actor.gameObject, actor.GetInstanceID(), "呀! 挥手比心啦~", TuanziVoiceTone.Happy, origin, pitchOff + 0.08f, tempoMul));
            _audioController?.PlayUiClick(1.18f);
            message = greetedCount > 0
                ? $"挥手比心！周围 {greetedCount} 位团子转过身开心回应啦~（心情 +10）"
                : "挥手比心啦！微风里满满都是爱心~（心情 +10）";
            _s10Hud?.ShowFirstPersonFeedback(message, CozyUiTheme.FromHex("#FFDCE6"), "Heart");
            _s10Hud?.Refresh();
            Feedback(true, message);
            return true;
        }

        public bool TriggerStationCheer(out string buildingName, out string message)
        {
            buildingName = string.Empty;
            var actor = ObservedFirstPersonTuanzi;
            if (actor == null)
            {
                message = "请先进入任意团子的第一视角哦~";
                return false;
            }
            if (_fpCheerCooldown > 0.01f)
            {
                message = $"助威蓄力中 ({_fpCheerCooldown:0.0}s)...";
                _s10Hud?.ShowFirstPersonFeedback(message, CozyUiTheme.FromHex("#FFE596"));
                return false;
            }

            ITownBuilding target = actor.ActiveInteriorBuilding ?? actor.AssignedBuilding;
            Vector3 origin = actor.transform.position;
            if (!TownBuildingRegistry.IsAlive(target) || Vector3.Distance(origin, target.WorldCenter) > 18f)
            {
                float bestDist = 18.5f;
                target = null;
                foreach (var b in TownBuildingRegistry.Buildings)
                {
                    if (!TownBuildingRegistry.IsAlive(b) || !b.IsConstructed) continue;
                    float d = Vector3.Distance(origin, b.WorldCenter);
                    if (d < bestDist) { bestDist = d; target = b; }
                }
            }

            if (!TownBuildingRegistry.IsAlive(target))
            {
                message = "附近暂时没有可助威的工坊建筑哦~";
                _s10Hud?.ShowFirstPersonFeedback(message, CozyUiTheme.FromHex("#FFE596"));
                Feedback(true, message);
                return false;
            }

            _fpCheerCooldown = 2.0f;
            buildingName = target.DisplayName;
            float added = 0f;
            var boost = TownProductionBoostRegistry.Current;
            if (TownProductionBoostRegistry.IsAlive(boost))
            {
                boost.TryBoostBuildingProgress(target, 0.30f, out added);
            }

            var prodState = Economy != null ? Economy.GetProductionState(target) : null;
            int pct = prodState != null ? Mathf.RoundToInt(prodState.CycleProgress * 100f) : 0;

            // Spawn golden cheer VFX both on the building and right in front of the first-person camera!
            var cam = CameraController != null ? CameraController.ControlledCamera : UnityEngine.Camera.main;
            Vector3 frontPos = cam != null
                ? cam.transform.position + cam.transform.forward * 1.6f - Vector3.up * 0.65f
                : target.WorldCenter + Vector3.up * 0.8f;
            EventBus.Publish(new TownSpecialPlayVfxEvent("CheerRing", target.WorldCenter + Vector3.up * 1.2f, 10));
            EventBus.Publish(new TownSpecialPlayVfxEvent("Confetti", frontPos, 12));
            EventBus.Publish(new FirstPersonCheerEvent(actor.gameObject, actor.DisplayName, target.BuildingId, buildingName, Mathf.Max(0.30f, added), target.WorldCenter));
            actor.GetTraitVoiceTuning(out float pitchOff, out float tempoMul);
            EventBus.Publish(new TuanziVoiceUtteranceEvent(actor.gameObject, actor.GetInstanceID(), "加油加油冲呀!", TuanziVoiceTone.Happy, origin, pitchOff + 0.12f, tempoMul));
            _audioController?.PlayUiClick(1.32f);

            message = prodState != null
                ? (pct >= 100
                    ? $"元气助威！「{buildingName}」已满产冲刺（100%），额外 +1 治愈心！"
                    : $"元气助威！「{buildingName}」生产进度 +30%（当前 {pct}%）！")
                : $"元气助威！「{buildingName}」生产进度 +30%！";
            _s10Hud?.ShowFirstPersonFeedback(message, CozyUiTheme.FromHex("#FFE596"), "Cheer");
            _s10Hud?.Refresh();
            Feedback(true, message);
            return true;
        }

        public bool CaptureFirstPersonPostcard(out string savedPath, string outputDirOverride = null)
        {
            savedPath = null;
            var actor = ObservedFirstPersonTuanzi;
            var cam = CameraController != null ? CameraController.ControlledCamera : UnityEngine.Camera.main;
            if (cam == null) return false;

            string dir = !string.IsNullOrEmpty(outputDirOverride)
                ? outputDirOverride
                : TownReleasePaths.GetReleaseScreenshotsDirectory();

            bool prevCardVis = _s10Hud != null && _s10Hud.FirstPersonHud != null && _s10Hud.FirstPersonHud.gameObject.activeSelf;
            var uiOverlay = cam.transform.Find("UI Overlay Camera")?.GetComponent<UnityEngine.Camera>();
            bool prevOverlayEnabled = uiOverlay != null && uiOverlay.enabled;
            if (prevCardVis) _s10Hud.SetFirstPersonHudForCleanCapture(true);
            RenderTexture prevTarget = cam.targetTexture;
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture rt = null;
            Texture2D tex = null;
            try
            {
                System.IO.Directory.CreateDirectory(dir);
                savedPath = System.IO.Path.Combine(dir, $"Postcard_{DateTime.Now:yyyyMMdd_HHmmss_fff}.png");

                rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                rt.Create();
                cam.targetTexture = rt;
                if (prevOverlayEnabled) uiOverlay.enabled = false;
                cam.Render();
                RenderTexture.active = rt;
                tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                System.IO.File.WriteAllBytes(savedPath, tex.EncodeToPNG());
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TownRelease] CaptureFirstPersonPostcard failed: {ex.Message}");
                savedPath = null;
                Feedback(false, "拍照保存失败了，请稍后再试~");
                return false;
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                if (prevOverlayEnabled && uiOverlay != null) uiOverlay.enabled = true;
                if (tex != null) UnityEngine.Object.DestroyImmediate(tex);
                if (rt != null)
                {
                    rt.Release();
                    UnityEngine.Object.DestroyImmediate(rt);
                }
                if (prevCardVis) _s10Hud.SetFirstPersonHudForCleanCapture(false);
            }

            string who = actor != null ? actor.DisplayName : "团子";
            string where = actor?.ActiveInteriorBuilding?.DisplayName ?? actor?.AssignedBuilding?.DisplayName ?? "团团镇街角";
            int day = WorldLoop != null ? WorldLoop.DayIndex : 1;
            string season = TownSeasonServiceRegistry.IsAlive(TownSeasonServiceRegistry.Current)
                ? TownSeasonServiceRegistry.Current.CurrentSeasonName
                : "春";

            EventBus.Publish(new FirstPersonPostcardEvent(savedPath, who, where, day, season));
            int totalPhotos = _progression != null ? _progression.DepthService.Album.Count : 1;
            _audioController?.PlayPhotoShutter();
            _s10Hud?.TriggerFirstPersonShutterFlash();
            string msg = $"咔嚓！已存入小镇相册（共 {totalPhotos} 张）· {who} @ {where}";
            _s10Hud?.ShowFirstPersonFeedback(msg, CozyUiTheme.FromHex("#D5F0DC"), "Snap");
            _s10Hud?.Refresh();
            Feedback(true, msg);
            return true;
        }

        public void ResetAutoSaveTimer()
        {
            _autoSaveElapsed = 0f;
        }

        /// <summary>Undo the last build action (building / road / decor / ground stroke) via M4 TownBuildUndoManager.</summary>
        public bool TryUndoBuildAction(bool showToast = true)
        {
            if (GridBuilding == null || !GridBuilding.CanUndo) return false;
            if (!GridBuilding.TryUndo(out string label)) return false;
            _audioController?.PlayUiClick();
            if (showToast) Feedback(true, "已撤销：" + label);
            _s10Hud?.Refresh();
            return true;
        }

        /// <summary>Redo the last undone build action via M4 TownBuildUndoManager.</summary>
        public bool TryRedoBuildAction(bool showToast = true)
        {
            if (GridBuilding == null || !GridBuilding.CanRedo) return false;
            if (!GridBuilding.TryRedo(out string label)) return false;
            _audioController?.PlayUiClick();
            if (showToast) Feedback(true, "已重做：" + label);
            _s10Hud?.Refresh();
            return true;
        }

        public string GetAutoSaveStatusText()
        {
            if (!TownAudioSettings.AutoSaveEnabled) return "已关闭";
            if (LastAutoSaveTime.HasValue)
            {
                return $"上次保存 {LastAutoSaveTime.Value:HH:mm}";
            }
            return string.Empty;
        }

        public bool StepAutoSaveTimer(float elapsedSeconds, bool showToast = true)
        {
            if (!TownAudioSettings.AutoSaveEnabled) return false;
            float intervalSeconds = Mathf.Max(1, TownAudioSettings.AutoSaveIntervalMinutes) * 60f;
            _autoSaveElapsed += Mathf.Max(0f, elapsedSeconds);
            if (_autoSaveElapsed < intervalSeconds) return false;
            return TryPerformAutoSave(showToast);
        }

        public bool TryPerformAutoSave(bool showToast = true) => TryPerformAutoSave(showToast, null);

        /// <summary>
        /// Writes the quicksave slot AND a rotating ring copy into autosave_1..3 (SHA-256 backed via
        /// TownSaveStorage), bumps AutoSaveCount and reports a friendly toast with the ring number.
        /// </summary>
        public bool TryPerformAutoSave(bool showToast, string reasonTag)
        {
            _autoSaveElapsed = 0f;
            bool ok = Save(SaveLoadManager.QuicksaveSlot);
            if (!ok) return false;

            int ringCount = SaveLoadManager.AutoSaveRingSlots.Length;
            int ringIndex = Mathf.Clamp(_autoSaveRingIndex, 0, ringCount - 1);
            string ringSlot = SaveLoadManager.AutoSaveRingSlots[ringIndex];
            int ringNumber = ringIndex + 1;
            string ringLabel = $"自动轮转 #{ringNumber}";
            if (SaveLoadManager.SaveToSlot(ringSlot, ringLabel, out _, Storage))
            {
                LastAutoSaveRingSlot = ringSlot;
                _autoSaveRingIndex = (ringIndex + 1) % ringCount;
            }

            LastAutoSaveTime = DateTime.Now;
            AutoSaveCount++;
            if (showToast)
            {
                Feedback(true, string.IsNullOrEmpty(reasonTag)
                    ? $"已自动存档（轮转 #{ringNumber}）"
                    : $"已自动存档（轮转 #{ringNumber}）· {reasonTag}");
            }
            return true;
        }

        /// <summary>
        /// Continues from the newest valid, non-corrupted auto-save slot among the quicksave slot and
        /// the autosave_1..3 rotating ring (falls back to false when nothing playable exists).
        /// </summary>
        public bool TryLoadLatestAutoSave()
        {
            string bestSlot = null;
            DateTime bestUtc = DateTime.MinValue;
            var candidates = new List<string> { SaveLoadManager.QuicksaveSlot };
            candidates.AddRange(SaveLoadManager.AutoSaveRingSlots);
            foreach (string slot in candidates)
            {
                var info = Storage.InspectSlot(slot);
                if (!info.exists || info.isCorrupted) continue;
                DateTime parsed = DateTime.TryParse(info.savedAtUtc, out DateTime dt) ? dt.ToUniversalTime() : DateTime.MinValue;
                if (bestSlot == null || parsed >= bestUtc)
                {
                    bestUtc = parsed;
                    bestSlot = slot;
                }
            }
            if (string.IsNullOrEmpty(bestSlot)) return false;
            return Load(bestSlot);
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
                Wonder != null && Wonder.HighestWonderStage >= 3,
                Wonder != null && Wonder.HasGraduated);
            _s10Hud?.Refresh();
        }

        private void TryExitAutoSave()
        {
            if (!Application.isPlaying || Application.isBatchMode) return;
            if (_exitAutoSaved || !TownAudioSettings.AutoSaveEnabled) return;
            _exitAutoSaved = true;
            try
            {
                TryPerformAutoSave(showToast: false, "退出保护");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TownRelease] Exit auto-save skipped: {ex.Message}");
            }
        }

        private void OnApplicationQuit()
        {
            TryExitAutoSave();
        }

        public void ReturnToMainMenu()
        {
            TryExitAutoSave();
            Time.timeScale = 1f;
            if (_s10Hud != null)
            {
                _s10Hud.FadeOutAndRun(() => SceneManager.LoadSceneAsync(TownReleasePaths.MainMenuSceneName), "正在返回贝贝的团团手帐…");
            }
            else
            {
                SceneManager.LoadSceneAsync(TownReleasePaths.MainMenuSceneName);
            }
        }

        public void QuitGame()
        {
            TryExitAutoSave();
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

            if (_s10Hud != null && _s10Hud.ChroniclePanels != null && _s10Hud.ChroniclePanels.IsAlbumDetailOpen)
            {
                _s10Hud.ChroniclePanels.CloseAlbumDetail();
                return;
            }
            if (_s10Hud != null &&
                ((_s10Hud.EncyclopediaPanel != null && _s10Hud.EncyclopediaPanel.IsOpen) ||
                 (_s10Hud.CustomizePanel != null && _s10Hud.CustomizePanel.IsOpen) ||
                 (_s10Hud.ChroniclePanels != null && _s10Hud.ChroniclePanels.AnyOpen)))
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

            if (CameraController != null && CameraController.IsWatching)
            {
                CameraController.EndWatch(true);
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
                _exitAutoSaved = false;
                _scenicVista?.RefreshClearableMounds(GridBuilding);
                SyncProgressionFromLiveTown();
                _s10Hud?.Refresh();
            }
        }
    }
}
