using System;
using TuanTuanTown.Core;
using TuanTuanTown.Sandbox.S7;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;
using UnityEngine.UI;

namespace TuanTuanTown.Sandbox.S10
{
    /// <summary>
    /// Cozy S10 Release HUD Overlay:
    /// * Adds sleek top-right S10_PolishActionPill ("换装 / 图鉴 / 拍照 / 设置") neatly aligned on row 2 with zero overlap.
    /// * Hosts TuanziCustomizePanel, EncyclopediaAchievementPanel, AchievementToastBanner, TownTutorialController, and PauseSettingsModal.
    /// * Every visible rect registers with TownS7Hud.RegisterExternalBlocker so PointerOverUIChecker prevents click-through cleanly.
    /// </summary>
    public sealed class TownS10HudOverlay : MonoBehaviour
    {
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopRight = new Vector2(1f, 1f);

        private TownReleaseController _town;
        private TownS7Hud _baseHud;
        private CozyUiIconSetSO _iconSet;
        private RectTransform _root;

        private RectTransform _actionPill;
        private Button _customizeBtn;
        private Button _encyclopediaBtn;
        private Button _photoBtn;
        private Button _pauseBtn;
        private Text _encyclopediaBtnLabel;

        private TuanziCustomizePanel _customizePanel;
        private EncyclopediaAchievementPanel _encyclopediaPanel;
        private AchievementToastBanner _achievementToast;
        private TownTutorialController _tutorialController;
        private PauseSettingsModal _pauseModal;
        private Image _fadeOverlay;
        private float _fadeAlpha = 1f;
        private bool _fadingOut;
        private Action _onFadeOutComplete;
        private bool _built;

        public RectTransform ActionPill => _actionPill;
        public TuanziCustomizePanel CustomizePanel => _customizePanel;
        public EncyclopediaAchievementPanel EncyclopediaPanel => _encyclopediaPanel;
        public AchievementToastBanner AchievementToast => _achievementToast;
        public TownTutorialController TutorialController => _tutorialController;
        public PauseSettingsModal PauseModal => _pauseModal;
        public bool IsTypingInInputField => _customizePanel != null && _customizePanel.IsTypingName;
        public bool IsFadingOut => _fadingOut;

        public void Build(TownReleaseController town, TownS7Hud baseHud, CozyUiIconSetSO iconSet)
        {
            if (_built || town == null || baseHud == null || baseHud.RootRect == null) return;
            _built = true;
            _town = town;
            _baseHud = baseHud;
            _iconSet = iconSet;
            _root = baseHud.RootRect;

            BuildPolishActionPill();

            _customizePanel = gameObject.AddComponent<TuanziCustomizePanel>();
            _customizePanel.Build(_town, _root, _iconSet, _baseHud.RegisterExternalBlocker);

            _encyclopediaPanel = gameObject.AddComponent<EncyclopediaAchievementPanel>();
            _encyclopediaPanel.Build(_root, _town.Progression, _iconSet, _baseHud.RegisterExternalBlocker);

            _achievementToast = gameObject.AddComponent<AchievementToastBanner>();
            _achievementToast.Build(_root, _iconSet);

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
                onRestartTutorial: () => _town.Progression?.RestartTutorial());

            // Wire top-right Gear icon in TownS7Hud to open our full S10 Pause & Settings modal!
            _baseHud.OnGearClickedOverride = () =>
            {
                CloseNonModalS10Panels();
                _pauseModal.Toggle();
            };

            // Fullscreen smooth transition fade (unscaled)
            RectTransform fadeRect = CozyHudWidgets.CreateStretched(_root, "S10_ScreenFade");
            _fadeOverlay = fadeRect.gameObject.AddComponent<Image>();
            _fadeOverlay.color = new Color(0.98f, 0.95f, 0.89f, _fadeAlpha);
            _fadeOverlay.raycastTarget = false;

            EventBus.Subscribe<CameraFollowStartedEvent>(OnCameraFollowStarted);
            if (_town.Progression != null) _town.Progression.ProgressionChanged += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<CameraFollowStartedEvent>(OnCameraFollowStarted);
            if (_town != null && _town.Progression != null) _town.Progression.ProgressionChanged -= Refresh;
        }

        private void Update()
        {
            if (!_built) return;
            float dt = Time.unscaledDeltaTime;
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
        }

        public void ClearFadeImmediate()
        {
            _fadeAlpha = 0f;
            _fadingOut = false;
            if (_fadeOverlay != null) _fadeOverlay.color = new Color(0.98f, 0.95f, 0.89f, 0f);
        }

        public void FadeOutAndRun(Action onComplete)
        {
            _fadingOut = true;
            _onFadeOutComplete = onComplete;
            if (_fadeOverlay != null)
            {
                _fadeOverlay.raycastTarget = true;
                _fadeOverlay.transform.SetAsLastSibling();
            }
        }

        public void CloseNonModalS10Panels()
        {
            _customizePanel?.SetOpen(false);
            _encyclopediaPanel?.SetOpen(false);
            Refresh();
        }

        public void Refresh()
        {
            if (!_built) return;
            if (_customizeBtn != null)
                CozyHudWidgets.SetButtonTint(_customizeBtn, _customizePanel != null && _customizePanel.IsOpen ? CozyUiTheme.HighlightHoney : CozyUiTheme.CardCream);
            if (_encyclopediaBtn != null)
            {
                bool open = _encyclopediaPanel != null && _encyclopediaPanel.IsOpen;
                CozyHudWidgets.SetButtonTint(_encyclopediaBtn, open ? CozyUiTheme.HighlightHoney : CozyUiTheme.CardCream);
                if (_encyclopediaBtnLabel != null && _town.Progression != null)
                {
                    _encyclopediaBtnLabel.text = $"图鉴 {_town.Progression.UnlockedAchievementCount}/{_town.Progression.TotalAchievementCount}";
                }
            }
            _customizePanel?.Refresh();
            _encyclopediaPanel?.Refresh();
            _tutorialController?.Refresh();
        }

        private void BuildPolishActionPill()
        {
            // Neatly right-aligned on row 2 (y = -66), well separated from S8_WorldStatusPill & S9_WonderStatusPill
            const float width = 274f;
            Image panel = CozyHudWidgets.Panel(_root, "S10_PolishActionPill", TopRight, TopRight,
                new Vector2(-16f, -66f), new Vector2(width, 38f), CozyUiTheme.PanelCream, true, true);
            _actionPill = (RectTransform)panel.transform;
            _baseHud.RegisterExternalBlocker(_actionPill);

            _customizeBtn = MakeActionBtn(_actionPill, "CustomizeBtn", "换装", 8f, 54f, () =>
            {
                bool next = !_customizePanel.IsOpen;
                if (next) _encyclopediaPanel.SetOpen(false);
                _customizePanel.SetOpen(next);
                Refresh();
            }, CozyUiTheme.CardCream);

            _encyclopediaBtn = MakeActionBtn(_actionPill, "EncyclopediaBtn", "图鉴 0/12", 66f, 82f, () =>
            {
                bool next = !_encyclopediaPanel.IsOpen;
                if (next) _customizePanel.SetOpen(false);
                _encyclopediaPanel.SetOpen(next);
                Refresh();
            }, CozyUiTheme.CardCream);
            _encyclopediaBtnLabel = _encyclopediaBtn.GetComponentInChildren<Text>();

            _photoBtn = MakeActionBtn(_actionPill, "PhotoBtn", "拍照", 152f, 56f, () =>
            {
                CloseNonModalS10Panels();
                _town.PhotoMode?.EnterPhotoMode();
            }, CozyUiTheme.FromHex("#D6EEF8"));

            _pauseBtn = MakeActionBtn(_actionPill, "PauseBtn", "设置", 212f, 54f, () =>
            {
                CloseNonModalS10Panels();
                _pauseModal?.Toggle();
            }, CozyUiTheme.HighlightHoney);
        }

        private void OnCameraFollowStarted(CameraFollowStartedEvent evt)
        {
            if (!_built || evt.Target == null || evt.Target.FollowTransform == null) return;
            var tuanzi = evt.Target.FollowTransform.GetComponent<TuanziAIController>();
            if (tuanzi != null && !tuanzi.IsTemporaryVisitor && (_town.PhotoMode == null || !_town.PhotoMode.IsPhotoModeActive))
            {
                _encyclopediaPanel?.SetOpen(false);
                _customizePanel?.OpenForTuanzi(tuanzi, followInCamera: false);
                Refresh();
            }
        }

        private Button MakeActionBtn(Transform parent, string name, string label, float x, float w, Action onClick, Color tint)
        {
            Image pill = CozyHudWidgets.Pill(parent, name, TopLeft, TopLeft, new Vector2(x, -6f), new Vector2(w, 26f), tint, false, true);
            var rect = (RectTransform)pill.transform;
            Button btn = CozyHudWidgets.AttachButton(rect, onClick, tint);
            CozyHudWidgets.Label(rect, "Label", label, TopLeft, TopLeft, new Vector2(2f, 0f), new Vector2(w - 4f, 26f),
                11, CozyUiTheme.InkText, TextAnchor.MiddleCenter, true, _iconSet);
            return btn;
        }
    }
}
