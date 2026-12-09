using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.TuanziVisual;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;
using UnityEngine.UI;

namespace TuanTuanTown.Sandbox.S10
{
    /// <summary>
    /// Cozy Tuanzi Personalization &amp; Naming Panel:
    /// * Opens automatically when double-clicking/following a Tuanzi or via top-right "换装" button.
    /// * Lets players rename any Tuanzi (real uGUI InputField + random cute name), swap all 6 head plants
    ///   (嫩芽/四叶草/小雏菊/蘑菇/草莓/向日葵 + Default), and pick from 6 candy pastel body tints.
    /// * Every change writes immediately onto TuanziVisualFacade / TuanziAIController so JSON saves persist 100%.
    /// </summary>
    public sealed class TuanziCustomizePanel : MonoBehaviour
    {
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopRight = new Vector2(1f, 1f);

        private static readonly (TuanziPlantId id, string label)[] PlantChoices =
        {
            (TuanziPlantId.Sprout, "嫩芽"),
            (TuanziPlantId.Clover, "四叶草"),
            (TuanziPlantId.Daisy, "小雏菊"),
            (TuanziPlantId.Mushroom, "蘑菇"),
            (TuanziPlantId.Strawberry, "草莓"),
            (TuanziPlantId.Sunflower, "向日葵")
        };

        private static readonly (TuanziExpressionController.CandyTintPreset preset, string label)[] TintChoices =
        {
            (TuanziExpressionController.CandyTintPreset.MilkyWhite, "经典奶白"),
            (TuanziExpressionController.CandyTintPreset.SakuraPink, "淡樱花粉"),
            (TuanziExpressionController.CandyTintPreset.ButterCream, "暖奶油黄"),
            (TuanziExpressionController.CandyTintPreset.MintCandy, "淡薄荷糖"),
            (TuanziExpressionController.CandyTintPreset.SkyBaby, "晴空宝宝蓝"),
            (TuanziExpressionController.CandyTintPreset.LavenderMochi, "芋泥淡紫")
        };

        private static readonly string[] CuteRandomNames =
        {
            "糯米团", "草莓泡芙", "芋圆波波", "奶油布丁", "蜂蜜麻薯", "抹茶团仔",
            "桃桃奶昔", "可可豆包", "芝芝汤圆", "柚子酥酥", "奶盖芽芽", "栗子糖糖"
        };

        private TownReleaseController _town;
        private CozyUiIconSetSO _iconSet;
        private RectTransform _root;
        private TuanziAIController _target;

        private Text _targetHeaderLabel;
        private Text _statsLabel;
        private InputField _nameInput;
        private Button _followBtn;
        private Text _followBtnLabel;
        private readonly Button[] _plantButtons = new Button[PlantChoices.Length];
        private readonly Button[] _tintButtons = new Button[TintChoices.Length];
        private int _randomCursor;
        private bool _built;

        public RectTransform PanelRoot => _root;
        public bool IsOpen => _root != null && _root.gameObject.activeSelf;
        public bool IsTypingName => _nameInput != null && _nameInput.isFocused;
        public TuanziAIController TargetTuanzi => _target;

        public void Build(TownReleaseController town, RectTransform canvasRoot, CozyUiIconSetSO iconSet, Action<RectTransform> registerBlocker)
        {
            if (_built || town == null || canvasRoot == null) return;
            _built = true;
            _town = town;
            _iconSet = iconSet;

            const float width = 326f;
            const float height = 436f;
            Image panel = CozyHudWidgets.Panel(canvasRoot, "S10_TuanziCustomizePanel", TopRight, TopRight,
                new Vector2(-16f, -110f), new Vector2(width, height), CozyUiTheme.PanelCream, true, true);
            _root = (RectTransform)panel.transform;
            registerBlocker?.Invoke(_root);

            // Header
            Image header = CozyHudWidgets.Card(_root, "Header", TopLeft, TopLeft,
                new Vector2(6f, -6f), new Vector2(width - 12f, 34f), CozyUiTheme.HeaderCocoa, false, false);
            CozyHudWidgets.Label((RectTransform)header.transform, "Title", "团子换装与起名屋", TopLeft, TopLeft,
                new Vector2(12f, 0f), new Vector2(width - 54f, 34f), 14, CozyUiTheme.FromHex("#FFE89A"),
                TextAnchor.MiddleLeft, true, _iconSet);
            CozyHudWidgets.CircleIconButton((RectTransform)header.transform, "Close",
                CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Close),
                TopLeft, TopLeft, new Vector2(width - 42f, -3f), 28f, () => SetOpen(false), _iconSet, CozyUiTheme.PanelCream);

            // Resident selector row
            CozyHudWidgets.CircleGlyphButton(_root, "PrevTuanzi", "‹", TopLeft, TopLeft, new Vector2(12f, -48f), 28f, () => CycleResident(-1), _iconSet);
            _targetHeaderLabel = CozyHudWidgets.Label(_root, "TargetName", "团子", TopLeft, TopLeft,
                new Vector2(46f, -48f), new Vector2(width - 92f, 28f), 14, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleCenter, true, _iconSet);
            CozyHudWidgets.CircleGlyphButton(_root, "NextTuanzi", "›", TopLeft, TopLeft, new Vector2(width - 40f, -48f), 28f, () => CycleResident(1), _iconSet);

            // Stats card
            Image statsCard = CozyHudWidgets.Card(_root, "StatsCard", TopLeft, TopLeft,
                new Vector2(12f, -82f), new Vector2(width - 24f, 32f), CozyUiTheme.CardCream, false, false);
            _statsLabel = CozyHudWidgets.Label((RectTransform)statsCard.transform, "StatsText", "", TopLeft, TopLeft,
                new Vector2(8f, 0f), new Vector2(width - 40f, 32f), 11, CozyUiTheme.InkText, TextAnchor.MiddleCenter, true, _iconSet);

            // Custom Name section
            CozyHudWidgets.Label(_root, "NameSec", "自定义起名（自动存入 JSON 存档）", TopLeft, TopLeft,
                new Vector2(12f, -120f), new Vector2(width - 24f, 20f), 12, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleLeft, true, _iconSet);

            Image inputBg = CozyHudWidgets.Card(_root, "NameInputBg", TopLeft, TopLeft,
                new Vector2(12f, -144f), new Vector2(174f, 32f), CozyUiTheme.FromHex("#FFFFFF"), false, true);
            var inputRect = (RectTransform)inputBg.transform;
            Text placeholder = CozyHudWidgets.Label(inputRect, "Placeholder", "输入新名字…", TopLeft, TopLeft,
                new Vector2(8f, 0f), new Vector2(158f, 32f), 13, CozyUiTheme.SubtleText, TextAnchor.MiddleLeft, false, _iconSet);
            Text inputText = CozyHudWidgets.Label(inputRect, "Text", "", TopLeft, TopLeft,
                new Vector2(8f, 0f), new Vector2(158f, 32f), 13, CozyUiTheme.InkText, TextAnchor.MiddleLeft, true, _iconSet);
            inputText.supportRichText = false;
            _nameInput = inputRect.gameObject.AddComponent<InputField>();
            _nameInput.targetGraphic = inputBg;
            _nameInput.textComponent = inputText;
            _nameInput.placeholder = placeholder;
            _nameInput.characterLimit = 12;
            _nameInput.caretColor = CozyUiTheme.HeaderCocoa;
            _nameInput.selectionColor = CozyUiTheme.FromHex("#EBA946", 0.35f);
            _nameInput.onEndEdit.AddListener(val => ApplyCustomName(val));

            MakePillBtn(_root, "ApplyNameBtn", "改名", 192f, 144f, 54f, 32f, () => ApplyCustomName(_nameInput.text), CozyUiTheme.HighlightHoney);
            MakePillBtn(_root, "RandNameBtn", "随机萌名", 250f, 144f, 64f, 32f, ApplyRandomName, CozyUiTheme.CardCream);

            // 6 Head Plants section
            CozyHudWidgets.Label(_root, "PlantSec", "头顶植物更换（6 种精选）", TopLeft, TopLeft,
                new Vector2(12f, -186f), new Vector2(width - 24f, 20f), 12, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleLeft, true, _iconSet);

            for (int i = 0; i < PlantChoices.Length; i++)
            {
                int col = i % 3;
                int row = i / 3;
                float x = 12f + col * 102f;
                float y = 210f + row * 34f;
                TuanziPlantId plantId = PlantChoices[i].id;
                _plantButtons[i] = MakePillBtn(_root, "Plant_" + plantId, PlantChoices[i].label, x, y, 96f, 28f,
                    () => ApplyPlant(plantId), CozyUiTheme.CardCream);
            }

            // 6 Candy Pastel Body Tints section
            CozyHudWidgets.Label(_root, "TintSec", "糖果淡染色（6 款治愈配色）", TopLeft, TopLeft,
                new Vector2(12f, -284f), new Vector2(width - 24f, 20f), 12, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleLeft, true, _iconSet);

            for (int i = 0; i < TintChoices.Length; i++)
            {
                int col = i % 3;
                int row = i / 3;
                float x = 12f + col * 102f;
                float y = 308f + row * 36f;
                var preset = TintChoices[i].preset;
                Color swatch = TuanziExpressionController.GetPresetColor(preset);
                _tintButtons[i] = MakePillBtn(_root, "Tint_" + preset, TintChoices[i].label, x, y, 96f, 30f,
                    () => ApplyCandyTint(preset), swatch);
            }

            // Bottom Follow toggle button
            _followBtn = MakePillBtn(_root, "FollowBtn", "拉近镜头跟拍这只团子", 12f, 390f, width - 24f, 34f, ToggleFollowTarget, CozyUiTheme.PositiveGreen);
            _followBtnLabel = _followBtn.GetComponentInChildren<Text>();
            if (_followBtnLabel != null) _followBtnLabel.color = CozyUiTheme.HeaderText;

            _root.gameObject.SetActive(false);
        }

        public void OpenForTuanzi(TuanziAIController tuanzi, bool followInCamera = true)
        {
            if (!_built) return;
            EnsureValidTarget(tuanzi);
            if (_target == null) return;

            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            if (_nameInput != null) _nameInput.SetTextWithoutNotify(_target.DisplayName);
            if (followInCamera && _town.CameraController != null && _target.VisualFacade != null)
            {
                _town.CameraController.StartFollow(_target.VisualFacade);
            }
            Refresh();
        }

        public void SetOpen(bool open)
        {
            if (!_built || _root == null) return;
            if (open)
            {
                OpenForTuanzi(_target, followInCamera: true);
            }
            else
            {
                _root.gameObject.SetActive(false);
            }
        }

        public void ApplyCustomName(string newName)
        {
            EnsureValidTarget(_target);
            if (_target == null) return;
            string cleaned = (newName ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(cleaned)) return;
            if (cleaned.Length > 12) cleaned = cleaned.Substring(0, 12);

            _target.VisualFacade.SetDisplayName(cleaned);
            if (_nameInput != null) _nameInput.SetTextWithoutNotify(cleaned);
            int tintIdx = FindNearestTintPresetIndex(_target.BodyTint);
            EventBus.Publish(new TuanziCustomizedEvent(_target.gameObject, cleaned, (int)_target.CurrentPlant, tintIdx));
            _town.Feedback(true, $"已为团子起名「{cleaned}」！");
            Refresh();
        }

        public void ApplyPlant(TuanziPlantId plantId)
        {
            EnsureValidTarget(_target);
            if (_target == null) return;
            // Clear any head hat obstructing Socket_Sprout so the newly selected plant is immediately visible!
            _target.Wardrobe?.ClearHeadHat();
            _target.SetPlant(plantId);
            int tintIdx = FindNearestTintPresetIndex(_target.BodyTint);
            EventBus.Publish(new TuanziCustomizedEvent(_target.gameObject, _target.DisplayName, (int)plantId, tintIdx));
            Refresh();
        }

        public void ApplyCandyTint(TuanziExpressionController.CandyTintPreset preset)
        {
            EnsureValidTarget(_target);
            if (_target == null || _target.VisualFacade?.ExpressionController == null) return;
            _target.VisualFacade.ExpressionController.SetCandyTintPreset(preset);
            EventBus.Publish(new TuanziCustomizedEvent(_target.gameObject, _target.DisplayName, (int)_target.CurrentPlant, (int)preset));
            Refresh();
        }

        public void Refresh()
        {
            if (!_built || _root == null || !_root.gameObject.activeSelf) return;
            EnsureValidTarget(_target);
            if (_target == null)
            {
                _root.gameObject.SetActive(false);
                return;
            }

            if (_targetHeaderLabel != null)
            {
                _targetHeaderLabel.text = $"{_target.DisplayName} · {GetProfessionLabel(_target.CurrentProfession)}";
            }

            if (_statsLabel != null)
            {
                _statsLabel.text = $"饱食 {_target.Satiety:0}%  ·  体力 {_target.Stamina:0}%  ·  心情 {_target.Mood:0}%";
            }

            for (int i = 0; i < PlantChoices.Length; i++)
            {
                bool active = _target.CurrentPlant == PlantChoices[i].id;
                CozyHudWidgets.SetButtonTint(_plantButtons[i], active ? CozyUiTheme.HighlightHoney : CozyUiTheme.CardCream);
            }

            int activeTint = FindNearestTintPresetIndex(_target.BodyTint);
            for (int i = 0; i < TintChoices.Length; i++)
            {
                Color baseSwatch = TuanziExpressionController.GetPresetColor(TintChoices[i].preset);
                Color tint = i == activeTint ? Color.Lerp(baseSwatch, CozyUiTheme.HighlightHoney, 0.42f) : baseSwatch;
                CozyHudWidgets.SetButtonTint(_tintButtons[i], tint);
            }

            if (_followBtn != null && _followBtnLabel != null)
            {
                bool followingThis = _town.CameraController != null &&
                                     _town.CameraController.IsFollowing &&
                                     ReferenceEquals(_town.CameraController.CurrentFollowTarget, _target.VisualFacade);
                _followBtnLabel.text = followingThis ? "正在近景跟拍 · 点击退出跟拍" : "拉近镜头跟拍这只团子";
                CozyHudWidgets.SetButtonTint(_followBtn, followingThis ? CozyUiTheme.HighlightHoney : CozyUiTheme.PositiveGreen);
                _followBtnLabel.color = followingThis ? CozyUiTheme.InkText : CozyUiTheme.HeaderText;
            }
        }

        private void ApplyRandomName()
        {
            string pick = CuteRandomNames[_randomCursor++ % CuteRandomNames.Length];
            ApplyCustomName(pick);
        }

        private void CycleResident(int delta)
        {
            var list = GetSelectableResidents();
            if (list.Count == 0) return;
            int idx = _target != null ? list.IndexOf(_target) : 0;
            if (idx < 0) idx = 0;
            int next = (idx + delta + list.Count) % list.Count;
            OpenForTuanzi(list[next], followInCamera: true);
        }

        private void ToggleFollowTarget()
        {
            if (_town.CameraController == null || _target == null) return;
            bool followingThis = _town.CameraController.IsFollowing &&
                                 ReferenceEquals(_town.CameraController.CurrentFollowTarget, _target.VisualFacade);
            if (followingThis) _town.CameraController.StopFollow();
            else _town.CameraController.StartFollow(_target.VisualFacade);
            Refresh();
        }

        private void EnsureValidTarget(TuanziAIController preferred)
        {
            if (preferred != null && preferred.gameObject != null && preferred.gameObject.activeInHierarchy && !preferred.IsTemporaryVisitor)
            {
                _target = preferred;
                return;
            }
            if (_target != null && _target.gameObject != null && _target.gameObject.activeInHierarchy && !_target.IsTemporaryVisitor)
            {
                return;
            }
            var list = GetSelectableResidents();
            _target = list.Count > 0 ? list[0] : null;
        }

        private List<TuanziAIController> GetSelectableResidents()
        {
            var result = new List<TuanziAIController>();
            if (_town == null || _town.Tuanzis == null) return result;
            for (int i = 0; i < _town.Tuanzis.Count; i++)
            {
                var t = _town.Tuanzis[i];
                if (t != null && t.gameObject.activeInHierarchy && !t.IsTemporaryVisitor) result.Add(t);
            }
            return result;
        }

        private static int FindNearestTintPresetIndex(Color c)
        {
            int best = 0;
            float bestDist = float.MaxValue;
            for (int i = 0; i < TintChoices.Length; i++)
            {
                Color refC = TuanziExpressionController.GetPresetColor(TintChoices[i].preset);
                float d = Mathf.Abs(c.r - refC.r) + Mathf.Abs(c.g - refC.g) + Mathf.Abs(c.b - refC.b);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = i;
                }
            }
            return best;
        }

        private static string GetProfessionLabel(TuanziProfessionId id)
        {
            for (int i = 0; i < TownProgressionTracker.ProfessionCatalog.Length; i++)
            {
                if (TownProgressionTracker.ProfessionCatalog[i].Id == id.ToString())
                    return TownProgressionTracker.ProfessionCatalog[i].Name;
            }
            return id.ToString();
        }

        private Button MakePillBtn(Transform parent, string name, string label, float x, float y, float w, float h, Action onClick, Color tint)
        {
            Image pill = CozyHudWidgets.Pill(parent, name, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(w, h), tint, false, true);
            var rect = (RectTransform)pill.transform;
            Button btn = CozyHudWidgets.AttachButton(rect, onClick, tint);
            CozyHudWidgets.Label(rect, "Label", label, TopLeft, TopLeft, new Vector2(2f, 0f), new Vector2(w - 4f, h),
                11, CozyUiTheme.InkText, TextAnchor.MiddleCenter, true, _iconSet);
            return btn;
        }
    }
}
