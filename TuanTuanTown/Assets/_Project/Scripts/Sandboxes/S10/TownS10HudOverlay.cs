using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.Sandbox.S7;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;
using UnityEngine.UI;
using J = TuanTuanTown.UIAudioPolish.JournalUi;

namespace TuanTuanTown.Sandbox.S10
{
    /// <summary>
    /// Cozy S10 Release HUD Overlay:
    /// * Coordinates the journal HUD and its menus with the simulation.
    /// * Hosts TuanziCustomizePanel, EncyclopediaAchievementPanel, AchievementToastBanner, TownTutorialController, and PauseSettingsModal.
    /// * Every visible rect registers with TownS7Hud.RegisterExternalBlocker so PointerOverUIChecker prevents click-through cleanly.
    /// </summary>
    public sealed partial class TownS10HudOverlay : MonoBehaviour
    {
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopRight = new Vector2(1f, 1f);
        private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);

        private TownReleaseController _town;
        private TownS7Hud _baseHud;
        private CozyUiIconSetSO _iconSet;
        private RectTransform _root;

        private RectTransform _actionPill;


        private RectTransform _firstPersonHud;
        private Text _fpTitleLabel;
        private Text _fpStatusLabel;
        private Text _fpProfession, _fpStats;
        private Text _fpSnapBtnLabel;
        private GameObject _fpDetails;
        private RectTransform _fpArrow;
        private RectTransform _fpFeedbackPill;
        private CanvasGroup _fpFeedbackGroup;
        private Image _fpFeedbackBg;
        private Text _fpFeedbackText;
        private float _fpFeedbackTimer;
        private Image _fpShutterFlash;
        private float _fpShutterAlpha;
        private RectTransform _fpFloatLayer;
        private readonly List<FpFloatIcon> _fpFloats = new List<FpFloatIcon>(12);
        private bool _fpExpanded;
        private float _fpSecondsLeft, _fpReveal;
        private float _fpStatusRefreshTimer;
        private readonly Dictionary<GameObject, bool> _preFirstPersonChildStates = new Dictionary<GameObject, bool>();
        private bool _firstPersonHudActive;

        private sealed class FpFloatIcon
        {
            public RectTransform Rect;
            public CanvasGroup Group;
            public Vector2 Vel;
            public float Life;
            public float MaxLife;
        }

        private TuanziCustomizePanel _customizePanel;
        private EncyclopediaAchievementPanel _encyclopediaPanel;
        private TownChronicleAlbumPanels _chroniclePanels;
        private AchievementToastBanner _achievementToast;
        private TownTutorialController _tutorialController;
        private PauseSettingsModal _pauseModal;
        private Image _fadeOverlay;
        private Text _fadeTipText;
        private float _fadeAlpha = 1f;
        private bool _fadingOut;
        private Action _onFadeOutComplete;
        private bool _built;

        public RectTransform ActionPill => _actionPill;
        public RectTransform FirstPersonHud => _firstPersonHud;
        public bool IsFirstPersonHudVisible => _firstPersonHud != null && _firstPersonHud.gameObject.activeInHierarchy;
        public TuanziCustomizePanel CustomizePanel => _customizePanel;
        public EncyclopediaAchievementPanel EncyclopediaPanel => _encyclopediaPanel;
        public TownChronicleAlbumPanels ChroniclePanels => _chroniclePanels;
        public AchievementToastBanner AchievementToast => _achievementToast;
        public TownTutorialController TutorialController => _tutorialController;
        public PauseSettingsModal PauseModal => _pauseModal;
        public bool IsTypingInInputField => (_customizePanel != null && _customizePanel.IsTypingName) ||
            (_baseHud != null && _baseHud.TypingTemplateName);
        public bool IsFadingOut => _fadingOut;
        public bool IsAnyFullScreenModalOpen =>
            (_pauseModal != null && _pauseModal.IsOpen) ||
            (_encyclopediaPanel != null && _encyclopediaPanel.IsOpen) ||
            (_chroniclePanels != null && _chroniclePanels.AnyOpen) ||
            (_town != null && _town.WonderHud != null && (_town.WonderHud.IsWonderPanelOpen || _town.WonderHud.IsGraduationCardOpen));

        public void Build(TownReleaseController town, TownS7Hud baseHud, CozyUiIconSetSO iconSet)
        {
            if (_built || town == null || baseHud == null || baseHud.RootRect == null) return;
            _built = true;
            _town = town;
            _baseHud = baseHud;
            _iconSet = iconSet;
            _root = baseHud.RootRect;

            BuildJournal();

            _customizePanel = gameObject.AddComponent<TuanziCustomizePanel>();
            _customizePanel.Build(_town, _root, _iconSet, _baseHud.RegisterExternalBlocker);

            // Keep newly shown achievement toasts below the encyclopedia scrim.
            RectTransform toastLayer = CozyHudWidgets.CreateStretched(_root, "S10_AchievementToastLayer");
            _achievementToast = gameObject.AddComponent<AchievementToastBanner>();
            _achievementToast.Build(toastLayer, _iconSet);

            _encyclopediaPanel = gameObject.AddComponent<EncyclopediaAchievementPanel>();
            var thumbnails = new Dictionary<string, Sprite>();
            foreach (var def in _town.GridBuilding.Catalog.buildings)
                if (def != null && !string.IsNullOrEmpty(def.buildingId)) thumbnails[def.buildingId] = def.thumbnail;
            _encyclopediaPanel.BuildingArt = id => thumbnails.TryGetValue(id, out var sprite) ? sprite : null;
            _encyclopediaPanel.Build(_root, _town.Progression, _iconSet, _baseHud.RegisterExternalBlocker);

            _chroniclePanels = gameObject.AddComponent<TownChronicleAlbumPanels>();
            _chroniclePanels.Build(_root, _town.Progression, _iconSet, _baseHud.RegisterExternalBlocker, msg => _town.Feedback(true, msg));

            _tutorialController = gameObject.AddComponent<TownTutorialController>();
            _tutorialController.Build(_root, _town.Progression, _iconSet, _baseHud.RegisterExternalBlocker, _town.HasPlayerMovedCameraForTutorial);

            _pauseModal = gameObject.AddComponent<PauseSettingsModal>();
            _pauseModal.Build(
                _root,
                _town.AudioController,
                _iconSet,
                isInGame: true,
                registerBlocker: _baseHud.RegisterExternalBlocker,
                onOpenSaves: () => _baseHud.SetPanelOpen(TownS7Hud.Panel.Saves, true),
                onReturnMainMenu: _town.ReturnToMainMenu,
                onQuitGame: _town.QuitGame,
                onRestartTutorial: _town.RestartTutorialFresh,
                getAutoSaveStatus: _town.GetAutoSaveStatusText,
                onOpenLoadSaves: () => _baseHud.SetPanelOpen(TownS7Hud.Panel.Load, true));

            _baseHud.BlockBuildBarShortcut = () =>
                IsAnyFullScreenModalOpen || IsTypingInInputField || IsFadingOut || _firstPersonHudActive ||
                (_town.PhotoMode != null && _town.PhotoMode.IsPhotoModeActive);

            // Wire top-right Gear icon in TownS7Hud to open our full S10 Pause & Settings modal!
            _baseHud.OnGearClickedOverride = () =>
            {
                CloseNonModalS10Panels();
                _pauseModal.Toggle();
            };

            BuildFirstPersonHud();

            // Fullscreen camera shutter flash for First-Person Postcard snaps (non-raycast, disabled when idle for zero overdraw)
            RectTransform shutterRect = CozyHudWidgets.CreateStretched(_root, "S10_FpShutterFlash");
            _fpShutterFlash = shutterRect.gameObject.AddComponent<Image>();
            _fpShutterFlash.color = new Color(1f, 0.99f, 0.94f, 0f);
            _fpShutterFlash.raycastTarget = false;
            _fpShutterFlash.gameObject.SetActive(false);

            // Fullscreen smooth transition fade (unscaled)
            RectTransform fadeRect = CozyHudWidgets.CreateStretched(_root, "S10_ScreenFade");
            _fadeOverlay = fadeRect.gameObject.AddComponent<Image>();
            _fadeOverlay.color = new Color(0.98f, 0.95f, 0.89f, _fadeAlpha);
            _fadeOverlay.raycastTarget = false;
            _fadeTipText = CozyHudWidgets.Label(fadeRect, "FadeTip", "", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(460f, 44f), 20, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleCenter, true, _iconSet);
            _fadeTipText.raycastTarget = false;
            _fadeTipText.gameObject.SetActive(false);

            EventBus.Subscribe<CameraFollowStartedEvent>(OnCameraFollowStarted);
            EventBus.Subscribe<CameraFirstPersonChangedEvent>(OnCameraFirstPersonChanged);
            if (_baseHud != null) _baseHud.PanelOpened += OnBaseHudPanelOpened;
            if (_town.Progression != null) _town.Progression.ProgressionChanged += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<CameraFollowStartedEvent>(OnCameraFollowStarted);
            EventBus.Unsubscribe<CameraFirstPersonChangedEvent>(OnCameraFirstPersonChanged);
            if (_baseHud != null) _baseHud.PanelOpened -= OnBaseHudPanelOpened;
            if (_town != null && _town.Progression != null) _town.Progression.ProgressionChanged -= Refresh;
        }

        private void OnBaseHudPanelOpened(TownS7Hud.Panel panel)
        {
            CloseJournalMenu();
            if (panel == TownS7Hud.Panel.Inspector)
            {
                _customizePanel?.SetOpen(false);
            }
            else
            {
                _encyclopediaPanel?.SetOpen(false);
            }
            Refresh();
        }

        private void Update()
        {
            if (!_built) return;
            float dt = Time.unscaledDeltaTime;
            TickJournal(dt);
            if (_fadeOverlay != null)
            {
                if (_fadingOut)
                {
                    _fadeAlpha = Mathf.MoveTowards(_fadeAlpha, 1f, dt / 0.25f);
                    _fadeOverlay.color = new Color(0.98f, 0.95f, 0.89f, _fadeAlpha);
                    if (_fadeAlpha >= 0.99f && _onFadeOutComplete != null)
                    {
                        var cb = _onFadeOutComplete;
                        _onFadeOutComplete = null;
                        cb.Invoke();
                    }
                }
                else if (_fadeAlpha > 0f)
                {
                    _fadeAlpha = Mathf.MoveTowards(_fadeAlpha, 0f, dt / 0.30f);
                    _fadeOverlay.color = new Color(0.98f, 0.95f, 0.89f, _fadeAlpha);
                }
            }

            if (_fpShutterFlash != null && _fpShutterAlpha > 0f)
            {
                _fpShutterAlpha = Mathf.MoveTowards(_fpShutterAlpha, 0f, dt / 0.30f);
                _fpShutterFlash.color = new Color(1f, 0.99f, 0.94f, _fpShutterAlpha * _fpShutterAlpha);
                if (_fpShutterAlpha <= 0.001f)
                {
                    _fpShutterAlpha = 0f;
                    _fpShutterFlash.gameObject.SetActive(false);
                }
            }

            if (_firstPersonHudActive)
            {
                TickFirstPersonCard(dt);
                TickFirstPersonFeedback(dt);
                _fpStatusRefreshTimer -= dt;
                if (_fpStatusRefreshTimer <= 0f)
                {
                    _fpStatusRefreshTimer = 0.22f;
                    RefreshFirstPersonHudText();
                }
            }
        }

        public void ClearFadeImmediate()
        {
            _fadeAlpha = 0f;
            _fadingOut = false;
            if (_fadeOverlay != null) _fadeOverlay.color = new Color(0.98f, 0.95f, 0.89f, 0f);
            if (_fadeTipText != null) _fadeTipText.gameObject.SetActive(false);
        }

        public void FadeOutAndRun(Action onComplete, string loadingTip = null)
        {
            _fadingOut = true;
            _onFadeOutComplete = onComplete;
            if (_fadeTipText != null)
            {
                bool hasTip = !string.IsNullOrEmpty(loadingTip);
                _fadeTipText.text = loadingTip ?? string.Empty;
                _fadeTipText.gameObject.SetActive(hasTip);
            }
            if (_fadeOverlay != null)
            {
                _fadeOverlay.raycastTarget = true;
                _fadeOverlay.transform.SetAsLastSibling();
            }
        }

        public void CloseNonModalS10Panels()
        {
            CloseJournalMenu();
            _customizePanel?.SetOpen(false);
            _encyclopediaPanel?.SetOpen(false);
            _chroniclePanels?.CloseAll();
            _town?.WorldHud?.SetTechPanelOpen(false);
            _town?.WonderHud?.SetWonderPanelOpen(false);
            Refresh();
        }

        public void Refresh()
        {
            if (!_built) return;
            RefreshJournal();
            _customizePanel?.Refresh();
            _encyclopediaPanel?.Refresh();
            _tutorialController?.Refresh();
            if (_firstPersonHudActive) RefreshFirstPersonHudText();
        }

        private void OnCameraFollowStarted(CameraFollowStartedEvent evt)
        {
            if (!_built || evt.Target == null || evt.Target.FollowTransform == null) return;
            if (_firstPersonHudActive) return;
            var tuanzi = evt.Target.FollowTransform.GetComponent<TuanziAIController>();
            if (tuanzi != null && !tuanzi.IsTemporaryVisitor && (_town.PhotoMode == null || !_town.PhotoMode.IsPhotoModeActive))
            {
                _baseHud?.SetPanelOpen(TownS7Hud.Panel.Inspector, false);
                _encyclopediaPanel?.SetOpen(false);
                _customizePanel?.OpenForTuanzi(tuanzi, followInCamera: false);
                Refresh();
            }
        }

        private void BuildFirstPersonHud()
        {
            _firstPersonHud = J.Box(_root, "S10_FirstPersonHud", "paper", 0, -16, 650, 214, true, BottomCenter).rectTransform;
            _baseHud.RegisterExternalBlocker(_firstPersonHud);
            J.Icon(_firstPersonHud, "art_tuan", 14, 10, 38);
            _fpTitleLabel = J.Text(_firstPersonHud, _iconSet, "", 58, 14, 128, 28, 18, J.Ink, TextAnchor.MiddleLeft);
            _fpTitleLabel.name = "FpTitle";
            _fpTitleLabel.supportRichText = false;
            _fpTitleLabel.resizeTextForBestFit = true;
            _fpTitleLabel.resizeTextMinSize = 12;
            _fpTitleLabel.resizeTextMaxSize = 18;

            _fpDetails = CozyHudWidgets.CreateStretched(_firstPersonHud, "FpDetails").gameObject;
            var body = _fpDetails.transform;
            _fpProfession = J.Text(body, _iconSet, "", 186, 14, 82, 28, 16, J.Mint, TextAnchor.MiddleLeft);
            _fpStats = J.Text(body, _iconSet, "", 268, 14, 314, 28, 14, J.Muted, TextAnchor.MiddleRight);
            J.Tile(body, "Task", 18, 53, 614, 40, J.Leaf);
            J.Text(body, _iconSet, "当前任务", 24, 53, 77, 40, 15, J.Mint);
            _fpStatusLabel = J.Text(body, _iconSet, "", 110, 53, 510, 40, 16, J.Ink, TextAnchor.MiddleLeft);
            _fpStatusLabel.name = "FpStatus";
            _fpStatusLabel.resizeTextForBestFit = true;
            _fpStatusLabel.resizeTextMinSize = 12;
            _fpStatusLabel.resizeTextMaxSize = 16;

            Button ActionButton(string id, string label, float x, float y, float width, Action action, Color color)
            {
                var button = J.ActionButton(body, _iconSet, label, action, x, y, width, 36, false, 14);
                button.name = id;
                J.Tint(button, color);
                return button;
            }
            // Interactive row (Space / E / Postcard)
            ActionButton("FpWaveBtn", "挥手比心 (Space)", 18, 102, 198, () => _town.TriggerWaveAndHeart(out _, out _), CozyUiTheme.FromHex("#FFDCE6"));
            ActionButton("FpCheerBtn", "助威加速 (E)", 226, 102, 198, () => _town.TriggerStationCheer(out _, out _), J.Honey);
            var snapBtn = ActionButton("FpSnapBtn", "打卡拍照 · 入相册", 434, 102, 198, () => _town.CaptureFirstPersonPostcard(out _), J.Leaf);
            _fpSnapBtnLabel = snapBtn.GetComponentInChildren<Text>();

            // Non-raycast floating 2D burst layer rising cleanly above the feedback pill (never covers text!)
            _fpFloatLayer = CozyHudWidgets.CreateRect(_firstPersonHud, "FpFloatLayer", new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 62f), new Vector2(620f, 240f));

            // Dedicated in-view feedback pill floating right above the First-Person HUD (never hidden!)
            var pillImg = J.Box(_firstPersonHud, "FpFeedbackPill", "flat", 0, 14, 590, 42, false, new Vector2(0.5f, 1f));
            _fpFeedbackBg = pillImg;
            _fpFeedbackPill = pillImg.rectTransform;
            _fpFeedbackPill.anchorMin = _fpFeedbackPill.anchorMax = new Vector2(0.5f, 1f);
            _fpFeedbackPill.pivot = new Vector2(0.5f, 0f);
            _fpFeedbackPill.anchoredPosition = new Vector2(0f, 14f);
            _fpFeedbackGroup = _fpFeedbackPill.gameObject.AddComponent<CanvasGroup>();
            _fpFeedbackGroup.blocksRaycasts = false;
            _fpFeedbackGroup.interactable = false;
            _fpFeedbackText = J.Text(_fpFeedbackPill, _iconSet, "", 16, 0, 558, 42, 15, J.Ink, TextAnchor.MiddleCenter);
            _fpFeedbackText.resizeTextForBestFit = true;
            _fpFeedbackText.resizeTextMinSize = 12;
            _fpFeedbackText.resizeTextMaxSize = 15;
            _fpFeedbackPill.gameObject.SetActive(false);

            // Navigation row
            ActionButton("FpPrevBtn", "← 上一只", 18, 148, 114, () => _town.CycleFirstPersonTuanzi(-1), J.Sand);
            ActionButton("FpNextBtn", "下一只 →", 142, 148, 114, () => _town.CycleFirstPersonTuanzi(1), J.Sand);
            ActionButton("FpJobBtn", "换职业 (J)", 266, 148, 118, _town.CycleObservedJob, J.Mint);
            ActionButton("FpThirdBtn", "第三视角", 394, 148, 114, () => _town.WatchFromFixedCamera(_town.ObservedFirstPersonTuanzi), J.Leaf);
            ActionButton("FpExitBtn", "退出 (Esc)", 518, 148, 114, () => _town.ExitFirstPersonObservation(), J.Honey);
            J.Text(body, _iconSet, "按住鼠标右键拖动可环顾四周 · 随时点击右上角箭头折叠/展开", 18, 190, 614, 18, 11, J.Muted, TextAnchor.MiddleCenter, false);

            var toggle = J.Button(_firstPersonHud, "FpToggle", () => SetFirstPersonExpanded(!_fpExpanded),
                0, 0, 38, 36, J.Mint);
            var rect = (RectTransform)toggle.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = TopRight;
            rect.anchoredPosition = new Vector2(-16, -10);
            _fpArrow = J.Icon(rect, "arrow", 7, 6, 24).rectTransform;
            _fpArrow.pivot = Vector2.one * .5f;
            _fpArrow.anchoredPosition = new Vector2(19, -18);
            _firstPersonHud.gameObject.SetActive(false);
        }

        private void SetFirstPersonExpanded(bool expanded, bool immediate = false)
        {
            _fpExpanded = expanded;
            _fpSecondsLeft = 5f;
            _fpArrow.localRotation = Quaternion.Euler(0, 0, expanded ? -90 : 90);
            if (immediate) _fpReveal = expanded ? 1f : 0f;
            UpdateFirstPersonSize();
        }

        private void UpdateFirstPersonSize()
        {
            float t = Mathf.SmoothStep(0, 1, _fpReveal);
            _firstPersonHud.sizeDelta = Vector2.Lerp(new Vector2(236, 60), new Vector2(650, 214), t);
            _fpDetails.SetActive(_fpReveal >= 1f);
        }

        private void TickFirstPersonCard(float dt)
        {
            // Keep the First-Person control card open until the player explicitly folds it with the arrow button.
            float goal = _fpExpanded ? 1f : 0f;
            if (_fpReveal == goal) return;
            _fpReveal = Mathf.MoveTowards(_fpReveal, goal, dt / .18f);
            UpdateFirstPersonSize();
        }

        private void OnCameraFirstPersonChanged(CameraFirstPersonChangedEvent evt)
        {
            if (!_built || _root == null || _firstPersonHud == null) return;

            if (evt.Active)
            {
                if (!_firstPersonHudActive)
                {
                    CloseNonModalS10Panels();
                    _baseHud?.CloseAllLeftDrawers();
                    _preFirstPersonChildStates.Clear();

                    for (int i = 0; i < _root.childCount; i++)
                    {
                        GameObject child = _root.GetChild(i).gameObject;
                        if (child == _firstPersonHud.gameObject) continue;
                        if (_fpShutterFlash != null && child == _fpShutterFlash.gameObject) continue;
                        if (child.name == "S10_AchievementToastLayer") continue;
                        if (_fadeOverlay != null && child == _fadeOverlay.gameObject) continue;
                        if (_pauseModal != null && _pauseModal.ScrimRoot != null && child == _pauseModal.ScrimRoot.gameObject) continue;

                        _preFirstPersonChildStates[child] = child.activeSelf;
                        if (child.activeSelf) child.SetActive(false);
                    }
                    _firstPersonHudActive = true;
                }

                _firstPersonHud.gameObject.SetActive(true);
                _firstPersonHud.SetAsLastSibling();
                if (_fpShutterFlash != null) _fpShutterFlash.transform.SetAsLastSibling();
                if (_pauseModal != null && _pauseModal.ScrimRoot != null) _pauseModal.ScrimRoot.SetAsLastSibling();
                if (_fadeOverlay != null) _fadeOverlay.transform.SetAsLastSibling();
                SetFirstPersonExpanded(true, true);
                _fpStatusRefreshTimer = 0f;
                RefreshFirstPersonHudText();
            }
            else if (_firstPersonHudActive)
            {
                _firstPersonHudActive = false;
                if (_fpFeedbackPill != null) _fpFeedbackPill.gameObject.SetActive(false);
                _fpFeedbackTimer = 0f;
                _firstPersonHud.gameObject.SetActive(false);

                foreach (var kv in _preFirstPersonChildStates)
                {
                    if (kv.Key != null) kv.Key.SetActive(kv.Value);
                }
                _preFirstPersonChildStates.Clear();
                Refresh();
            }
        }

        public void ShowFirstPersonFeedback(string message, Color accentTint, string burstKind = null)
        {
            if (!_built || string.IsNullOrEmpty(message)) return;
            _fpSecondsLeft = 6.5f;
            if (_fpFeedbackPill != null && _fpFeedbackText != null)
            {
                _fpFeedbackBg.color = accentTint;
                _fpFeedbackText.text = message;
                _fpFeedbackTimer = 3.2f;
                _fpFeedbackGroup.alpha = 1f;
                _fpFeedbackPill.localScale = Vector3.one * 1.06f;
                _fpFeedbackPill.gameObject.SetActive(true);
            }
            if (!string.IsNullOrEmpty(burstKind)) SpawnFirstPersonFloatBurst(burstKind);
        }

        public void TriggerFirstPersonShutterFlash()
        {
            if (_fpShutterFlash == null) return;
            _fpShutterAlpha = 0.86f;
            _fpShutterFlash.color = new Color(1f, 0.99f, 0.94f, 0.74f);
            _fpShutterFlash.gameObject.SetActive(true);
            _fpShutterFlash.transform.SetAsLastSibling();
        }

        public void SetFirstPersonHudForCleanCapture(bool hidden)
        {
            if (_firstPersonHud != null) _firstPersonHud.gameObject.SetActive(!hidden);
            if (_fpShutterFlash != null && hidden) _fpShutterFlash.gameObject.SetActive(false);
        }

        private void SpawnFirstPersonFloatBurst(string burstKind)
        {
            if (_fpFloatLayer == null) return;
            int count = burstKind == "Snap" ? 4 : 6;
            Sprite iconSprite = burstKind == "Heart"
                ? J.Resource(TownResourceType.HappyHeart, _iconSet)
                : burstKind == "Cheer"
                    ? J.Resource(TownResourceType.Gold, _iconSet)
                    : null;

            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("FpFloat", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
                go.transform.SetParent(_fpFloatLayer, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                float spreadX = UnityEngine.Random.Range(-210f, 210f);
                rt.anchoredPosition = new Vector2(spreadX, UnityEngine.Random.Range(10f, 44f));
                float sz = UnityEngine.Random.Range(28f, 40f);
                rt.sizeDelta = new Vector2(sz, sz);

                var img = go.GetComponent<Image>();
                img.raycastTarget = false;
                if (iconSprite != null)
                {
                    img.sprite = iconSprite;
                    img.color = Color.white;
                }
                else
                {
                    var iconKey = burstKind == "Snap" ? "art_camera" : (burstKind == "Cheer" ? "art_sunflower" : "art_tuan");
                    var sub = J.Icon(rt, iconKey, 0, 0, sz);
                    sub.raycastTarget = false;
                    img.color = new Color(1f, 1f, 1f, 0f);
                }

                _fpFloats.Add(new FpFloatIcon
                {
                    Rect = rt,
                    Group = go.GetComponent<CanvasGroup>(),
                    Vel = new Vector2(UnityEngine.Random.Range(-36f, 36f), UnityEngine.Random.Range(110f, 175f)),
                    Life = 1.05f,
                    MaxLife = 1.05f
                });
            }
        }

        private void TickFirstPersonFeedback(float dt)
        {
            if (_fpFeedbackPill != null && _fpFeedbackPill.gameObject.activeSelf)
            {
                _fpFeedbackTimer -= dt;
                _fpFeedbackPill.localScale = Vector3.Lerp(_fpFeedbackPill.localScale, Vector3.one, Mathf.Clamp01(dt * 14f));
                if (_fpFeedbackTimer <= 0f)
                {
                    _fpFeedbackPill.gameObject.SetActive(false);
                }
                else if (_fpFeedbackTimer < 0.45f)
                {
                    _fpFeedbackGroup.alpha = Mathf.Clamp01(_fpFeedbackTimer / 0.45f);
                }
            }

            for (int i = _fpFloats.Count - 1; i >= 0; i--)
            {
                var f = _fpFloats[i];
                f.Life -= dt;
                if (f.Life <= 0f || f.Rect == null)
                {
                    if (f.Rect != null) Destroy(f.Rect.gameObject);
                    _fpFloats.RemoveAt(i);
                    continue;
                }
                float norm = f.Life / f.MaxLife;
                f.Rect.anchoredPosition += f.Vel * dt;
                f.Vel.y *= Mathf.Clamp01(1f - dt * 1.1f);
                f.Group.alpha = norm < 0.35f ? norm / 0.35f : 1f;
                float sc = norm > 0.82f ? Mathf.Lerp(1.22f, 1f, (1f - norm) / 0.18f) : 1f;
                f.Rect.localScale = Vector3.one * sc;
            }
        }

        private void RefreshFirstPersonHudText()
        {
            if (_fpTitleLabel == null || _fpStatusLabel == null || _town == null) return;
            var target = _town.ObservedFirstPersonTuanzi;
            _fpTitleLabel.text = target != null ? target.DisplayName : "团子";
            _fpProfession.text = target != null ? FormatProfessionName(target.CurrentProfession) : "";
            _fpStats.text = target != null
                ? $"饱食 {target.Satiety:0}%  体力 {target.Stamina:0}%  心情 {target.Mood:0}%"
                : "";
            _fpStatusLabel.text = FormatFirstPersonStatus(target);
            if (_fpSnapBtnLabel != null && _town.Progression != null)
            {
                int cnt = _town.Progression.DepthService.Album.Count;
                _fpSnapBtnLabel.text = cnt > 0 ? $"打卡拍照 · 相册({cnt})" : "打卡拍照 · 入相册";
            }
        }

        private static string FormatFirstPersonStatus(TuanziAIController t)
        {
            if (t == null) return "正在小镇漫步";
            if (t.IsSoakingInOnsen) return "正在露天温泉舒服泡汤";
            if (t.IsCelebrationCheering) return "正在庆典现场欢呼鼓掌";
            if (t.IsWindTumbling) return "正在大风里咕噜打滚";
            if (t.AIStateName == "GrabbedInterrupted") return "正被神之手轻柔拎起";
            if (t.AIStateName == "PoutStrike") return "正在鼓着腮帮子叉腰摸鱼";
            if (t.AIStateName == "SlackSleep") return "正在软绵绵地打盹小憩";

            string bName = (t.ActiveInteriorBuilding != null ? t.ActiveInteriorBuilding.DisplayName : null)
                           ?? (t.AssignedBuilding != null ? t.AssignedBuilding.DisplayName : null);

            if (t.IsOpeningBuildingDoor)
            {
                return !string.IsNullOrEmpty(bName) ? $"正推门走进「{bName}」" : "正在推门进入建筑";
            }
            if (t.IsInsideBuildingInterior || t.IsAtOutdoorStation)
            {
                string stationAct = t.ActiveWorkStationKind switch
                {
                    WorkStationKind.BakeryOven => "正在烘焙炉前揉面烤面包",
                    WorkStationKind.BakeryCounter => "正在甜品柜台迎客打包",
                    WorkStationKind.CafeEspresso => "正在手冲咖啡并拉花",
                    WorkStationKind.MilkTeaShaker => "正在用力手摇啵啵奶茶",
                    WorkStationKind.CanteenWok => "正在热锅颠勺翻炒美味",
                    WorkStationKind.ShopShelfSort => "正在整理货架与核对标签",
                    WorkStationKind.ShopCounter => "正在黄铜收银台忙碌结账",
                    WorkStationKind.LumberSawbuck => "正在锯木坊劈柴加工原木",
                    WorkStationKind.QuarryOreVein => "正在采石场挥镐采集矿石",
                    WorkStationKind.FarmFurrow => "正在田垄间细心收割护理",
                    WorkStationKind.OrchardTree => "正在果园采摘新鲜草莓",
                    WorkStationKind.RanchPen => "正在牧场照料奶牛与挤奶",
                    WorkStationKind.CraftBench => "正在工坊台敲打雕琢器物",
                    WorkStationKind.ResearchTelescope => "正在观测镜前记录星象数据",
                    WorkStationKind.ResearchDesk => "正在书桌旁翻阅手账笔记",
                    WorkStationKind.PlazaBell => "正在敲响小镇广场钟铃",
                    WorkStationKind.WarehouseCrates => "正在搬运清点仓储货箱",
                    WorkStationKind.ArcadeCabinet => "正在抓娃娃机前开心互动",
                    WorkStationKind.CottageBed => "正在温暖被窝里香甜小憩",
                    WorkStationKind.CottageTable => "正在壁炉旁围桌品茶歇息",
                    _ => t.IsAtOutdoorStation ? "正在工位认真忙碌" : "正在室内认真忙碌"
                };
                if (!string.IsNullOrEmpty(bName))
                {
                    return t.IsAtOutdoorStation ? $"在「{bName}」 · {stationAct}" : $"在「{bName}」内 · {stationAct}";
                }
                return stationAct;
            }
            if (t.IsTransitioningInterior)
            {
                return !string.IsNullOrEmpty(bName) ? $"正在进出「{bName}」" : "正在进出建筑门口";
            }

            switch (t.AIStateName)
            {
                case "Working": return !string.IsNullOrEmpty(bName) ? $"正在「{bName}」忙碌工作" : "正在岗位忙碌工作";
                case "GoToWork": return !string.IsNullOrEmpty(bName) ? $"正前往「{bName}」上班" : "正前往工作岗位";
                case "SeekFood": return "正欢快奔向美食店补充能量";
                case "SeekRest": return "正回家准备进屋舒舒服服休息";
                case "Wander": return t.IsOnRoad ? "正在小镇街巷悠闲散步" : "正在草地间悠闲漫步";
                case "Idle": return "正在微风里摇摇晃晃发呆";
                default: return t.IsOnRoad ? "正在小镇街巷悠闲散步" : "正在草地间悠闲漫步";
            }
        }

        private static string FormatProfessionName(TuanziProfessionId id)
        {
            switch (id)
            {
                case TuanziProfessionId.Lumber: return "伐木工";
                case TuanziProfessionId.Farmer: return "麦田农夫";
                case TuanziProfessionId.Chef: return "烘焙师";
                case TuanziProfessionId.Miner: return "采石矿工";
                case TuanziProfessionId.Scholar: return "研究员";
                case TuanziProfessionId.Cowboy: return "牧场牛仔";
                case TuanziProfessionId.Artisan: return "手作匠人";
                case TuanziProfessionId.Patissier: return "甜点师";
                case TuanziProfessionId.Clerk: return "暖心店员";
                case TuanziProfessionId.Mayor: return "镇长";
                case TuanziProfessionId.Merchant: return "旅商";
                case TuanziProfessionId.Shopper: return "逛街团子";
                case TuanziProfessionId.Gardener: return "小花匠";
                case TuanziProfessionId.Postman: return "小邮差";
                case TuanziProfessionId.CraftMaster: return "工艺大师";
                case TuanziProfessionId.OnsenGuest: return "泡汤客";
                case TuanziProfessionId.CelebrationStar: return "庆典之星";
                default: return "自由镇民";
            }
        }

    }
}
