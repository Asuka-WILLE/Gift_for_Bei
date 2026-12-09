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

        private TownProgressionTracker _tracker;
        private CozyUiIconSetSO _iconSet;
        private Func<bool> _cameraMovedProbe;
        private RectTransform _cardRoot;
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

            const float w = 336f;
            const float h = 148f;
            Image panel = CozyHudWidgets.Panel(canvasRoot, "S10_TutorialCard", BottomLeft, BottomLeft,
                new Vector2(16f, 194f), new Vector2(w, h), CozyUiTheme.FromHex("#FFF9EC", 0.97f), true, true);
            _cardRoot = (RectTransform)panel.transform;
            registerBlocker?.Invoke(_cardRoot);

            Image header = CozyHudWidgets.Card(_cardRoot, "Header", TopLeft, TopLeft,
                new Vector2(6f, -6f), new Vector2(w - 12f, 30f), CozyUiTheme.HeaderCocoa, false, false);
            _stepTitleText = CozyHudWidgets.Label((RectTransform)header.transform, "StepTitle", "步骤 1/5 · 熟悉微缩视角",
                TopLeft, TopLeft, new Vector2(10f, 0f), new Vector2(w - 92f, 30f), 13, CozyUiTheme.FromHex("#FFE89A"),
                TextAnchor.MiddleLeft, true, _iconSet);

            // Always-available Skip button
            Image skipPill = CozyHudWidgets.Pill((RectTransform)header.transform, "SkipBtn", TopLeft, TopLeft,
                new Vector2(w - 84f, -4f), new Vector2(66f, 22f), CozyUiTheme.CardCream, false, true);
            CozyHudWidgets.AttachButton((RectTransform)skipPill.transform, () => _tracker.SkipTutorial(), CozyUiTheme.CardCream);
            CozyHudWidgets.Label((RectTransform)skipPill.transform, "SkipLabel", "跳过引导", TopLeft, TopLeft,
                Vector2.zero, new Vector2(66f, 22f), 11, CozyUiTheme.InkText, TextAnchor.MiddleCenter, true, _iconSet);

            // Progress bar
            Image track = CozyHudWidgets.Card(_cardRoot, "ProgressTrack", TopLeft, TopLeft,
                new Vector2(12f, -42f), new Vector2(w - 24f, 8f), CozyUiTheme.CardCream, false, false);
            _progressFill = CozyHudWidgets.Card((RectTransform)track.transform, "ProgressFill", TopLeft, TopLeft,
                Vector2.zero, new Vector2(0f, 8f), CozyUiTheme.PositiveGreen, false, false);

            _instructionText = CozyHudWidgets.Label(_cardRoot, "Instruction", "", TopLeft, TopLeft,
                new Vector2(12f, -56f), new Vector2(w - 24f, 48f), 12, CozyUiTheme.InkText,
                TextAnchor.UpperLeft, false, _iconSet, wrap: true);

            Image actionPill = CozyHudWidgets.Pill(_cardRoot, "NextOrDoneBtn", TopLeft, TopLeft,
                new Vector2(12f, -110f), new Vector2(w - 24f, 28f), CozyUiTheme.HighlightHoney, false, true);
            _actionBtn = CozyHudWidgets.AttachButton((RectTransform)actionPill.transform, OnActionButtonClicked, CozyUiTheme.HighlightHoney);
            _actionBtnLabel = CozyHudWidgets.Label((RectTransform)actionPill.transform, "Label", "我知道了 · 下一步", TopLeft, TopLeft,
                Vector2.zero, new Vector2(w - 24f, 28f), 12, CozyUiTheme.InkText, TextAnchor.MiddleCenter, true, _iconSet);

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

            float fillRatio = (step + 1f) / TownProgressionTracker.TutorialStepCount;
            ((RectTransform)_progressFill.transform).sizeDelta = new Vector2(312f * fillRatio, 8f);

            bool isLast = step == TownProgressionTracker.TutorialStepCount - 1;
            _actionBtnLabel.text = isLast ? "明白啦！开启五星梦想之旅 ★" : "已完成体验 · 下一步";
            CozyHudWidgets.SetButtonTint(_actionBtn, isLast ? CozyUiTheme.PositiveGreen : CozyUiTheme.HighlightHoney);
            _actionBtnLabel.color = isLast ? CozyUiTheme.HeaderText : CozyUiTheme.InkText;
        }
    }
}
