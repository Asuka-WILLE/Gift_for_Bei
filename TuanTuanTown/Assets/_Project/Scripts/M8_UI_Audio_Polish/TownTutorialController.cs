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
        private static readonly Vector2 CardInset = new Vector2(16f, 16f);
        private const float CardWidth = 276f;
        private const float ProgressWidth = CardWidth - 24f;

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
                CardInset, new Vector2(CardWidth, 146f));
            _cardRoot = panel.rectTransform;
            registerBlocker?.Invoke(_cardRoot);

            Image header = CozyHudWidgets.Card(_cardRoot, "Header", TopLeft, TopLeft,
                new Vector2(7f, -7f), new Vector2(CardWidth - 14f, 34f), CozyUiTheme.HeaderRibbon);
            Image avatar = CozyHudWidgets.Circle(header.rectTransform, "MayorBadge", TopLeft, TopLeft,
                new Vector2(5f, -3f), 28f, CozyUiTheme.HeaderText);
            CozyHudWidgets.Icon(avatar.rectTransform, "Mayor", CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Population),
                CozyHudWidgets.Center, CozyHudWidgets.Center, Vector2.zero, 23f);
            _stepTitleText = CozyHudWidgets.Label(header.rectTransform, "StepTitle", "", TopLeft, TopLeft,
                new Vector2(39f, 0f), new Vector2(171f, 34f), 13, CozyUiTheme.HeaderCocoa, bold: true, iconSet: _iconSet);

            CozyHudWidgets.IconPillButton(header.rectTransform, "SkipBtn", "跳过", null, TopLeft, TopLeft,
                new Vector2(213f, -6f), new Vector2(43f, 22f), () => _tracker.SkipTutorial(),
                _iconSet, 12, CozyUiTheme.HeaderText);

            Image track = CozyHudWidgets.Pill(_cardRoot, "ProgressTrack", TopLeft, TopLeft,
                new Vector2(12f, -47f), new Vector2(ProgressWidth, 8f), CozyUiTheme.SoftRecess);
            _progressFill = CozyHudWidgets.Pill(track.rectTransform, "ProgressFill", TopLeft, TopLeft,
                Vector2.zero, new Vector2(0f, 8f), CozyUiTheme.PositiveGreen);

            _instructionText = CozyHudWidgets.Label(_cardRoot, "Instruction", "", TopLeft, TopLeft,
                new Vector2(12f, -60f), new Vector2(ProgressWidth, 44f), 13, CozyUiTheme.InkText,
                TextAnchor.UpperLeft, iconSet: _iconSet, wrap: true);

            _actionBtn = CozyHudWidgets.IconPillButton(_cardRoot, "NextOrDoneBtn", "下一步", null, TopLeft, TopLeft,
                new Vector2(12f, -109f), new Vector2(ProgressWidth, 30f), OnActionButtonClicked,
                _iconSet, 14, CozyUiTheme.PositiveGreen);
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

        private void LayoutCard()
        {
            Vector2 position = CardInset;
            float scale = 1f;
            if (_buildBar != null && _buildBar.gameObject.activeInHierarchy && _cardRoot.parent is RectTransform parent)
            {
                const float gap = 8f;
                Vector2 dockCorner = parent.InverseTransformPoint(_buildBar.TransformPoint(_buildBar.rect.min + Vector2.up * _buildBar.rect.height));
                Vector2 available = dockCorner - parent.rect.min;
                float widthScale = (available.x - CardInset.x - gap) / CardWidth;
                if (widthScale >= 0.85f) scale = Mathf.Min(1f, widthScale);
                else position.y = Mathf.Max(CardInset.y, available.y + gap);
            }

            if (_cardRoot.anchoredPosition != position) _cardRoot.anchoredPosition = position;
            Vector3 localScale = new Vector3(scale, scale, 1f);
            if (_cardRoot.localScale != localScale) _cardRoot.localScale = localScale;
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
            _progressFill.rectTransform.sizeDelta = new Vector2(ProgressWidth * fillRatio, 8f);

            bool isLast = step == TownProgressionTracker.TutorialStepCount - 1;
            _actionBtnLabel.text = isLast ? "开启五星梦想之旅 ★" : "下一步";
            CozyHudWidgets.SetButtonTint(_actionBtn, isLast ? CozyUiTheme.HighlightHoney : CozyUiTheme.PositiveGreen);
        }
    }
}
