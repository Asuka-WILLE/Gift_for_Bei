using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TuanTuanTown.UIAudioPolish
{
    /// <summary>
    /// One debug entry of <see cref="DevDebugOverlay"/>: a label (optionally dynamic), an action and an
    /// optional "currently active" predicate used for the honey highlight.
    /// </summary>
    public sealed class DevDebugEntry
    {
        public string Label;
        public Func<string> DynamicLabel;
        public Action Invoke;
        public Func<bool> IsActive;
    }

    /// <summary>
    /// Phase 3B developer overlay: a self contained rounded root container (named
    /// <c>DevDebugOverlay</c>) that is hidden by default and only exposes developer shortcuts
    /// (free build, quick save / load, FPS, extra speed, sandbox probes ...).
    ///
    /// The component receives nothing but delegates and Unity UI types: it never references a
    /// controller, catalog or economy type, so it can be reused by any HUD assembly that references
    /// <c>TuanTuanTown.UIAudioPolish</c>. The owner creates the GameObject (with a RectTransform),
    /// calls <see cref="Build"/>, registers <see cref="Root"/> as a pointer blocker and toggles it
    /// through <see cref="SetVisible"/>.
    /// </summary>
    public sealed class DevDebugOverlay : MonoBehaviour
    {
        private const float Padding = 8f;
        private const float HeaderHeight = 30f;
        private const float ReadoutHeight = 22f;
        private const float ButtonHeight = 28f;
        private const float ButtonGap = 6f;

        private readonly List<DevDebugEntry> _entries = new List<DevDebugEntry>();
        private readonly List<Button> _buttons = new List<Button>();
        private readonly List<Text> _labels = new List<Text>();
        private CozyUiIconSetSO _iconSet;
        private Func<string> _readout;
        private Text _readoutText;

        /// <summary>Rounded root container (the GameObject this component lives on).</summary>
        public RectTransform Root { get; private set; }

        public bool IsVisible => Root != null && Root.gameObject.activeInHierarchy;

        /// <summary>Smoothed unscaled frame rate, refreshed by <see cref="Tick"/>.</summary>
        public float Fps { get; private set; } = 60f;

        public void Build(float width, IReadOnlyList<DevDebugEntry> entries, Func<string> readout, CozyUiIconSetSO iconSet = null)
        {
            _iconSet = iconSet;
            _readout = readout;
            _entries.Clear();
            _buttons.Clear();
            _labels.Clear();
            if (entries != null)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    if (entries[i] != null) _entries.Add(entries[i]);
                }
            }

            Root = transform as RectTransform;
            if (Root == null) return;

            int rows = Mathf.Max(1, Mathf.CeilToInt(_entries.Count / 2f));
            float height = Padding + HeaderHeight + 6f + ReadoutHeight + 6f + rows * (ButtonHeight + ButtonGap) + Padding - ButtonGap;
            Root.sizeDelta = new Vector2(width, height);

            var background = Root.gameObject.GetComponent<Image>();
            if (background == null) background = Root.gameObject.AddComponent<Image>();
            background.sprite = CozyUiTheme.RoundedPanelBordered;
            background.type = Image.Type.Sliced;
            background.color = CozyUiTheme.PanelCream;
            background.raycastTarget = true;
            CozyUiTheme.AttachShadow(Root.gameObject);

            Image header = CozyHudWidgets.Card(Root, "标题", CozyHudWidgets.TopLeft, CozyHudWidgets.TopLeft,
                new Vector2(Padding, -Padding), new Vector2(width - Padding * 2f, HeaderHeight), CozyUiTheme.HeaderCocoa, false, false);
            CozyHudWidgets.Label((RectTransform)header.transform, "标题文本", "开发调试", CozyHudWidgets.TopLeft, CozyHudWidgets.TopLeft,
                new Vector2(10f, 0f), new Vector2(width - Padding * 2f - 46f, HeaderHeight), 14, CozyUiTheme.HeaderText,
                TextAnchor.MiddleLeft, true, _iconSet);
            CozyHudWidgets.CircleIconButton((RectTransform)header.transform, "关闭", CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Close),
                CozyHudWidgets.TopLeft, CozyHudWidgets.TopLeft, new Vector2(width - Padding * 2f - 26f, -3f), 24f,
                () => SetVisible(false), _iconSet, CozyUiTheme.CardCream);

            _readoutText = CozyHudWidgets.Label(Root, "读数", string.Empty, CozyHudWidgets.TopLeft, CozyHudWidgets.TopLeft,
                new Vector2(Padding + 2f, -(Padding + HeaderHeight + 6f)), new Vector2(width - Padding * 2f - 4f, ReadoutHeight),
                12, CozyUiTheme.SubtleText, TextAnchor.MiddleLeft, false, _iconSet);

            float buttonWidth = (width - Padding * 3f) * 0.5f;
            float top = Padding + HeaderHeight + 6f + ReadoutHeight + 6f;
            for (int i = 0; i < _entries.Count; i++)
            {
                DevDebugEntry entry = _entries[i];
                float x = Padding + (i % 2) * (buttonWidth + Padding);
                float y = top + (i / 2) * (ButtonHeight + ButtonGap);
                Button button = CozyHudWidgets.IconPillButton(Root, "调试项" + i, entry.Label ?? string.Empty, null,
                    CozyHudWidgets.TopLeft, CozyHudWidgets.TopLeft, new Vector2(x, -y), new Vector2(buttonWidth, ButtonHeight),
                    entry.Invoke, _iconSet, 12, CozyUiTheme.CardCream);
                _buttons.Add(button);
                _labels.Add(button.GetComponentInChildren<Text>());
            }

            Refresh();
        }

        public void SetVisible(bool visible)
        {
            if (Root == null) return;
            bool changed = Root.gameObject.activeSelf != visible;
            Root.gameObject.SetActive(visible);
            if (visible && changed) Refresh();
        }

        /// <summary>Call every frame (or every HUD tick) to smooth the FPS counter and refresh the readouts.</summary>
        public void Tick(float delta)
        {
            if (delta > 0.0001f) Fps = Mathf.Lerp(Fps, 1f / delta, 0.12f);
            if (IsVisible) Refresh();
        }

        public void Refresh()
        {
            if (Root == null) return;
            for (int i = 0; i < _entries.Count && i < _buttons.Count; i++)
            {
                DevDebugEntry entry = _entries[i];
                if (i < _labels.Count && _labels[i] != null)
                {
                    string label = entry.DynamicLabel != null ? entry.DynamicLabel() : entry.Label;
                    _labels[i].text = label ?? string.Empty;
                }

                bool active = entry.IsActive != null && entry.IsActive();
                CozyHudWidgets.SetButtonTint(_buttons[i], active ? CozyUiTheme.HighlightHoney : CozyUiTheme.CardCream);
            }

            if (_readoutText != null && _readout != null) _readoutText.text = _readout() ?? string.Empty;
        }
    }
}
