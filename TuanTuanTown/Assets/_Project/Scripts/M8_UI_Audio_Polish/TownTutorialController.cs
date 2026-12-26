using System;
using TuanTuanTown.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TuanTuanTown.UIAudioPolish
{
    /// <summary>
    /// 3-minute lightweight interactive new-player tutorial card anchored gently at bottom-left
    /// so it never obscures the central town playfield. Always offers a Skip button.
    /// </summary>
    public sealed class TownTutorialController : MonoBehaviour
    {
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 BottomLeft = new Vector2(0f, 0f);
        private static readonly Vector2 CardInset = new Vector2(12f, 12f);
        private const float CardWidth = 310f;
        private const float CardHeight = 146f;
        private const float ProgressWidth = CardWidth - 32f;

        private TownProgressionTracker _tracker;
        private CozyUiIconSetSO _iconSet;
        private Func<bool> _cameraMovedProbe;
        private RectTransform _cardRoot;
        private RectTransform _buildBar;
        private Text _stepTitleText;
        private Text _instructionText;
        private Image _progressFill;
        private Button _actionBtn;
        private Text _actionBtnLabel;
        private bool _built;

        public RectTransform CardRoot => _cardRoot;
        public bool IsVisible => _cardRoot != null && _cardRoot.gameObject.activeSelf;

        public void Build(
            RectTransform canvasRoot,
            TownProgressionTracker tracker,
            CozyUiIconSetSO iconSet,
            Action<RectTransform> registerBlocker,
            Func<bool> cameraMovedProbe)
        {
            if (_built || canvasRoot == null || tracker == null) return;
            _built = true;
            _tracker = tracker;
            _iconSet = iconSet;
            _cameraMovedProbe = cameraMovedProbe;

            _buildBar = canvasRoot.Find("建造栏") as RectTransform;
            Image panel = CozyHudWidgets.Panel(canvasRoot, "S10_TutorialCard", BottomLeft, BottomLeft,
                CardInset, new Vector2(CardWidth, CardHeight));
            _cardRoot = panel.rectTransform;
            registerBlocker?.Invoke(_cardRoot);

            Image header = CozyHudWidgets.Card(_cardRoot, "Header", TopLeft, TopLeft,
                new Vector2(10f, -10f), new Vector2(CardWidth - 20f, 28f), Color.clear);
            JournalUi.Icon(header.transform, "art_tuan", 2, -1, 30);
            JournalUi.Icon(_cardRoot, "tape", 172, -24, 48).rectTransform.localRotation = Quaternion.Euler(0, 0, -6);
            _stepTitleText = CozyHudWidgets.Label(header.rectTransform, "StepTitle", "", TopLeft, TopLeft,
                new Vector2(36f, 0f), new Vector2(196f, 28f), 14, CozyUiTheme.HeaderCocoa, bold: true, iconSet: _iconSet);

            CozyHudWidgets.IconPillButton(header.rectTransform, "SkipBtn", "跳过", null, TopLeft, TopLeft,
                new Vector2(235f, -1f), new Vector2(50f, 26f), () => _tracker.SkipTutorial(),
                _iconSet, 12, JournalUi.Sand);

            Image track = CozyHudWidgets.Pill(_cardRoot, "ProgressTrack", TopLeft, TopLeft,
                new Vector2(16f, -44f), new Vector2(ProgressWidth, 5f), CozyUiTheme.SoftRecess);
            _progressFill = CozyHudWidgets.Pill(track.rectTransform, "ProgressFill", TopLeft, TopLeft,
                Vector2.zero, new Vector2(0f, 5f), CozyUiTheme.PositiveGreen);

            _instructionText = CozyHudWidgets.Label(_cardRoot, "Instruction", "", TopLeft, TopLeft,
                new Vector2(16f, -56f), new Vector2(ProgressWidth, 43f), 13, CozyUiTheme.InkText,
                TextAnchor.UpperLeft, iconSet: _iconSet, wrap: true);

            _actionBtn = CozyHudWidgets.IconPillButton(_cardRoot, "NextOrDoneBtn", "下一步", null, TopLeft, TopLeft,
                new Vector2(16f, -100f), new Vector2(ProgressWidth, 31f), OnActionButtonClicked,
                _iconSet, 14, JournalUi.Mint);
            _actionBtnLabel = _actionBtn.GetComponentInChildren<Text>();

            _tracker.ProgressionChanged += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (_tracker != null) _tracker.ProgressionChanged -= Refresh;
        }

        private void Update()
        {
            if (!_built || !Application.isPlaying || _tracker == null || !_tracker.IsTutorialActive) return;
            if (_tracker.TutorialStepIndex == 0 && _cameraMovedProbe != null && _cameraMovedProbe())
            {
                _tracker.CompleteTutorialStep(0);
            }
        }

        private void LateUpdate()
        {
            if (IsVisible) LayoutCard();
        }

        public bool LeftDrawerOpen { get; set; }

        private void LayoutCard()
        {
            float scale = JournalUi.Scale;
            bool right = LeftDrawerOpen && (_buildBar == null || !_buildBar.gameObject.activeInHierarchy);
            Vector2 anchor = right ? Vector2.right : TopLeft;
            _cardRoot.anchorMin = _cardRoot.anchorMax = _cardRoot.pivot = anchor;
            bool showBelowGoalNote = !right && _tracker != null && _tracker.TutorialStepIndex >= TownProgressionTracker.TutorialStepCount - 1;
            float leftY = showBelowGoalNote ? -260f : -118f;
            _cardRoot.anchoredPosition = (right ? new Vector2(-24, 83) : new Vector2(24, leftY)) * scale;
            _cardRoot.localScale = new Vector3(scale, scale, 1f);
        }

        private void OnActionButtonClicked()
        {
            if (_tracker == null || !_tracker.IsTutorialActive) return;
            _tracker.CompleteTutorialStep(_tracker.TutorialStepIndex);
        }

        public void Refresh()
        {
            if (!_built || _cardRoot == null || _tracker == null) return;
            bool active = _tracker.IsTutorialActive;
            _cardRoot.gameObject.SetActive(active);
            if (!active) return;

            int step = Mathf.Clamp(_tracker.TutorialStepIndex, 0, TownProgressionTracker.TutorialStepCount - 1);
            _stepTitleText.text = TownProgressionTracker.GetTutorialStepTitle(step);
            _instructionText.text = TownProgressionTracker.GetTutorialStepInstruction(step);

            LayoutCard();
            float fillRatio = (step + 1f) / TownProgressionTracker.TutorialStepCount;
            _progressFill.rectTransform.sizeDelta = new Vector2(ProgressWidth * fillRatio, 5f);

            bool isLast = step == TownProgressionTracker.TutorialStepCount - 1;
            _actionBtnLabel.text = isLast ? "开启五星梦想之旅 ★" : "下一步";
            JournalUi.Tint(_actionBtn, isLast ? JournalUi.Honey : JournalUi.Mint);
            _actionBtnLabel.color = isLast ? JournalUi.Ink : Color.white;
        }
    }
}
