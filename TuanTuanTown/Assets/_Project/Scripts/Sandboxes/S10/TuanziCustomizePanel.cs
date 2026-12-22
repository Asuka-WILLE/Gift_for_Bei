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

        // Signature goofy-cute modifiers (呆呆/笨笨/傻傻/唐唐 appear with higher weight for extra charm!)
        private static readonly string[] CuteNamePrefixes =
        {
            "呆呆", "笨笨", "傻傻", "唐唐",
            "呆呆", "笨笨", "傻傻", "唐唐",
            "憨憨", "迷糊", "软软", "胖胖", "圆圆", "懒懒",
            "团团", "乖乖", "糯糯", "甜甜", "皮皮", "嘟嘟",
            "懵懵", "萌萌", "糊涂", "晃晃"
        };

        private static readonly string[] CuteNameRoots =
        {
            "糯米", "泡芙", "芋圆", "布丁", "麻薯", "团仔",
            "奶昔", "豆包", "汤圆", "奶盖", "栗子", "曲奇",
            "小饼", "奶糖", "大福", "年糕", "米糕", "脆脆",
            "豆豆", "糖糖", "桃桃", "芝芝", "可可", "柚子"
        };

        private TownReleaseController _town;
        private CozyUiIconSetSO _iconSet;
        private RectTransform _root;
        private TuanziAIController _target;

        private Text _targetHeaderLabel;
        private Text _statsLabel;
        private Text _traitsLabel;
        private InputField _nameInput;
        private Button _followBtn;
        private Text _followBtnLabel;
        private Button _firstPersonBtn;
        private Text _firstPersonBtnLabel;
        private readonly Button[] _plantButtons = new Button[PlantChoices.Length];
        private readonly Image[] _tintRings = new Image[TintChoices.Length];
        private int _lastPrefixIndex = -1;
        private int _lastRootIndex = -1;
        private bool _built;

        public RectTransform PanelRoot => _root;
        public bool IsOpen => _root != null && _root.gameObject.activeSelf;
        public bool IsTypingName => _nameInput != null && _nameInput.isFocused;
        public TuanziAIController TargetTuanzi => _target;
        public Button FollowButton => _followBtn;
        public Button FirstPersonButton => _firstPersonBtn;

        public void Build(TownReleaseController town, RectTransform canvasRoot, CozyUiIconSetSO iconSet, Action<RectTransform> registerBlocker)
        {
            if (_built || town == null || canvasRoot == null) return;
            _built = true;
            _town = town;
            _iconSet = iconSet;

            const float width = 306f;
            const float height = 434f;
            Image panel = CozyHudWidgets.Panel(canvasRoot, "S10_TuanziCustomizePanel", TopRight, TopRight,
                new Vector2(-80f, -58f), new Vector2(width, height), CozyUiTheme.PanelCream, true, true);
            _root = panel.rectTransform;
            registerBlocker?.Invoke(_root);

            CozyHudWidgets.RibbonHeader(_root, "团子换装与起名屋", width - 20f, 28f, () => SetOpen(false), _iconSet);

            JournalUi.Bookmark(_root, "art_hanger");
            // Resident selector row
            CozyHudWidgets.CircleGlyphButton(_root, "PrevTuanzi", "‹", TopLeft, TopLeft, new Vector2(10f, -42f), 26f, () => CycleResident(-1), _iconSet);
            _targetHeaderLabel = CozyHudWidgets.Label(_root, "TargetName", "团子", TopLeft, TopLeft,
                new Vector2(40f, -42f), new Vector2(width - 80f, 26f), 13, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleCenter, true, _iconSet);
            CozyHudWidgets.CircleGlyphButton(_root, "NextTuanzi", "›", TopLeft, TopLeft, new Vector2(width - 36f, -42f), 26f, () => CycleResident(1), _iconSet);

            // Stats card (auto-decorated with inline stat icons after 饱食 / 体力 / 心情)
            Image statsCard = CozyHudWidgets.Card(_root, "StatsCard", TopLeft, TopLeft,
                new Vector2(10f, -74f), new Vector2(width - 20f, 28f), CozyUiTheme.CardCream, false, false);
            _statsLabel = CozyHudWidgets.Label((RectTransform)statsCard.transform, "StatsText", "", TopLeft, TopLeft,
                new Vector2(6f, 0f), new Vector2(width - 32f, 28f), 11, CozyUiTheme.InkText, TextAnchor.MiddleCenter, true, _iconSet);

            // Personality Traits badge row
            Image traitCard = CozyHudWidgets.Card(_root, "TraitsCard", TopLeft, TopLeft,
                new Vector2(10f, -106f), new Vector2(width - 20f, 28f), CozyUiTheme.FromHex("#FFF2D8"), false, false);
            _traitsLabel = CozyHudWidgets.Label((RectTransform)traitCard.transform, "TraitsText", "个性词条：加载中", TopLeft, TopLeft,
                new Vector2(6f, 0f), new Vector2(width - 32f, 28f), 11, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleCenter, true, _iconSet);
            _traitsLabel.resizeTextForBestFit = true;
            _traitsLabel.resizeTextMinSize = 9;
            _traitsLabel.resizeTextMaxSize = 11;

            // Custom Name section: click text box directly to rename (no extra "改名" button, no dev jargon)
            CozyHudWidgets.Label(_root, "NameSec", "团子昵称（点击下方输入框直接修改）", TopLeft, TopLeft,
                new Vector2(10f, -140f), new Vector2(width - 20f, 18f), 11, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleLeft, true, _iconSet);

            Image inputBg = CozyHudWidgets.Card(_root, "NameInputBg", TopLeft, TopLeft,
                new Vector2(10f, -162f), new Vector2(204f, 30f), CozyUiTheme.FromHex("#FFFFFF"), false, true);
            var inputRect = (RectTransform)inputBg.transform;
            Text placeholder = CozyHudWidgets.Label(inputRect, "Placeholder", "点击输入团子昵称…", TopLeft, TopLeft,
                new Vector2(9f, 0f), new Vector2(186f, 30f), 12, CozyUiTheme.SubtleText, TextAnchor.MiddleLeft, false, _iconSet);
            Text inputText = CozyHudWidgets.Label(inputRect, "Text", "", TopLeft, TopLeft,
                new Vector2(9f, 0f), new Vector2(186f, 30f), 12, CozyUiTheme.InkText, TextAnchor.MiddleLeft, true, _iconSet);
            inputText.supportRichText = false;
            _nameInput = inputRect.gameObject.AddComponent<InputField>();
            _nameInput.targetGraphic = inputBg;
            _nameInput.textComponent = inputText;
            _nameInput.placeholder = placeholder;
            _nameInput.characterLimit = 12;
            _nameInput.caretColor = CozyUiTheme.HeaderCocoa;
            _nameInput.selectionColor = CozyUiTheme.FromHex("#EBA946", 0.35f);
            _nameInput.onValueChanged.AddListener(val => PreviewCustomName(val));
            _nameInput.onEndEdit.AddListener(val => ApplyCustomName(val, silentIfUnchanged: true));

            MakePillBtn(_root, "RandNameBtn", "随机萌名", 220f, 162f, 76f, 30f, ApplyRandomName, CozyUiTheme.HighlightHoney);

            // 6 Head Plants section (clicking an already-active plant toggles back to the profession's default outfit)
            CozyHudWidgets.Label(_root, "PlantSec", "头顶植物（再点已选项恢复职业装扮）", TopLeft, TopLeft,
                new Vector2(10f, -200f), new Vector2(width - 20f, 18f), 11, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleLeft, true, _iconSet);

            for (int i = 0; i < PlantChoices.Length; i++)
            {
                int col = i % 3;
                int row = i / 3;
                float x = 10f + col * 98f;
                float y = 222f + row * 31f;
                TuanziPlantId plantId = PlantChoices[i].id;
                _plantButtons[i] = MakePillBtn(_root, "Plant_" + plantId, PlantChoices[i].label, x, y, 90f, 26f,
                    () => ToggleOrApplyPlant(plantId), CozyUiTheme.CardCream);
                JournalUi.Icon(_plantButtons[i].transform, JournalUi.Plants[i], 7, 3, 20);
                var plantText = _plantButtons[i].GetComponentInChildren<Text>();
                plantText.supportRichText = false;
                plantText.rectTransform.anchoredPosition += Vector2.right * 10;
            }

            // 6 Candy Pastel Body Tints section
            CozyHudWidgets.Label(_root, "TintSec", "糖果淡染色（6 款治愈配色）", TopLeft, TopLeft,
                new Vector2(10f, -290f), new Vector2(width - 20f, 18f), 11, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleLeft, true, _iconSet);

            for (int i = 0; i < TintChoices.Length; i++)
            {
                int col = i % 3;
                int row = i / 3;
                float x = 10f + col * 98f;
                float y = 312f + row * 33f;
                var preset = TintChoices[i].preset;
                Button button = CozyHudWidgets.IconPillButton(_root, "Tint_" + preset, string.Empty, null,
                    TopLeft, TopLeft, new Vector2(x, -y), new Vector2(90f, 28f), () => ApplyCandyTint(preset), _iconSet);
                var rect = (RectTransform)button.transform;
                Text label = button.GetComponentInChildren<Text>();
                label.rectTransform.anchoredPosition = new Vector2(25f, 0f);
                label.rectTransform.sizeDelta = new Vector2(63f, 28f);
                label.fontSize = 10;
                label.text = TintChoices[i].label;
                _tintRings[i] = CozyHudWidgets.Circle(rect, "SwatchBorder", TopLeft, TopLeft, new Vector2(4f, -4f), 20f, CozyUiTheme.PillDivider);
                CozyHudWidgets.Circle(_tintRings[i].rectTransform, "Swatch", CozyHudWidgets.Center, CozyHudWidgets.Center,
                    Vector2.zero, 14f, TuanziExpressionController.GetPresetColor(preset));
            }

            // Bottom camera view buttons: 3rd-person follow + 1st-person pure observation (side-by-side 138px pills, 8px gap)
            _followBtn = MakePillBtn(_root, "FollowBtn", "第三视角跟拍", 11f, 390f, 138f, 32f, ToggleFollowTarget, CozyUiTheme.PositiveGreen);
            _followBtnLabel = _followBtn.GetComponentInChildren<Text>();
            if (_followBtnLabel != null) _followBtnLabel.color = CozyUiTheme.HeaderText;

            _firstPersonBtn = MakePillBtn(_root, "FirstPersonBtn", "第一视角观看", 157f, 390f, 138f, 32f, EnterFirstPersonTarget, CozyUiTheme.FromHex("#5DA9E9"));
            _firstPersonBtnLabel = _firstPersonBtn.GetComponentInChildren<Text>();
            if (_firstPersonBtnLabel != null) _firstPersonBtnLabel.color = CozyUiTheme.HeaderText;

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

        private void PreviewCustomName(string draft)
        {
            if (_target == null || _targetHeaderLabel == null) return;
            string cleaned = (draft ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(cleaned)) return;
            if (cleaned.Length > 12) cleaned = cleaned.Substring(0, 12);
            _targetHeaderLabel.text = $"{cleaned} · {GetProfessionLabel(_target.CurrentProfession)}";
        }

        public void ApplyCustomName(string newName, bool silentIfUnchanged = false)
        {
            EnsureValidTarget(_target);
            if (_target == null) return;
            string cleaned = (newName ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(cleaned))
            {
                if (_nameInput != null) _nameInput.SetTextWithoutNotify(_target.DisplayName);
                Refresh();
                return;
            }
            if (cleaned.Length > 12) cleaned = cleaned.Substring(0, 12);
            if (silentIfUnchanged && string.Equals(cleaned, _target.DisplayName, StringComparison.Ordinal))
            {
                if (_nameInput != null) _nameInput.SetTextWithoutNotify(cleaned);
                return;
            }

            _target.VisualFacade.SetDisplayName(cleaned);
            if (_nameInput != null) _nameInput.SetTextWithoutNotify(cleaned);
            int tintIdx = FindNearestTintPresetIndex(_target.BodyTint);
            EventBus.Publish(new TuanziCustomizedEvent(_target.gameObject, cleaned, (int)_target.CurrentPlant, tintIdx));
            _town.Feedback(true, $"已为团子起名「{cleaned}」！");
            Refresh();
        }

        public void ToggleOrApplyPlant(TuanziPlantId plantId)
        {
            EnsureValidTarget(_target);
            if (_target == null) return;

            bool wearingHeadHat = _target.Wardrobe != null && _target.Wardrobe.HasEquippedAccessoryOnSocket("Head");
            bool isCurrentlyActivePlant = _target.CurrentPlant == plantId && !wearingHeadHat;
            if (isCurrentlyActivePlant)
            {
                RestoreProfessionDefaultOutfit();
                return;
            }

            ApplyPlant(plantId);
        }

        public void RestoreProfessionDefaultOutfit()
        {
            EnsureValidTarget(_target);
            if (_target == null) return;

            _target.SetPlant(TuanziPlantId.Default);
            if (_target.Wardrobe != null)
            {
                string buildingId = TownBuildingRegistry.IsAlive(_target.AssignedBuilding)
                    ? _target.AssignedBuilding.BuildingId
                    : null;
                _target.Wardrobe.EquipProfession(_target.CurrentProfession, buildingId, forceRefresh: true);
            }

            int tintIdx = FindNearestTintPresetIndex(_target.BodyTint);
            EventBus.Publish(new TuanziCustomizedEvent(_target.gameObject, _target.DisplayName, (int)TuanziPlantId.Default, tintIdx));
            _town.Feedback(true, $"「{_target.DisplayName}」已恢复职业默认装扮！");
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

            if (_traitsLabel != null)
            {
                var pDef = TuanziTraitLibrary.Find(_target.PrimaryTrait);
                string desc = pDef != null ? pDef.ShortTag : "治愈";
                _traitsLabel.text = $"个性：{_target.TraitsDisplayText}（{desc}）";
            }

            bool wearingHeadHat = _target.Wardrobe != null && _target.Wardrobe.HasEquippedAccessoryOnSocket("Head");
            for (int i = 0; i < PlantChoices.Length; i++)
            {
                bool active = !wearingHeadHat && _target.CurrentPlant == PlantChoices[i].id;
                JournalUi.Select(_plantButtons[i], active);
            }

            int activeTint = FindNearestTintPresetIndex(_target.BodyTint);
            for (int i = 0; i < TintChoices.Length; i++)
            {
                _tintRings[i].color = i == activeTint ? CozyUiTheme.HeaderCocoa : CozyUiTheme.PillDivider;
            }

            if (_followBtn != null && _followBtnLabel != null)
            {
                bool followingThis = _town.CameraController != null &&
                                     _town.CameraController.IsFollowing &&
                                     ReferenceEquals(_town.CameraController.CurrentFollowTarget, _target.VisualFacade);
                _followBtnLabel.text = followingThis ? "退出跟拍" : "第三视角跟拍";
                CozyHudWidgets.SetButtonTint(_followBtn, followingThis ? CozyUiTheme.HighlightHoney : CozyUiTheme.PositiveGreen);
                _followBtnLabel.color = followingThis ? CozyUiTheme.InkText : CozyUiTheme.HeaderText;
            }

            if (_firstPersonBtn != null && _firstPersonBtnLabel != null)
            {
                bool observingThis = _town.CameraController != null &&
                                     _town.CameraController.IsFirstPersonView &&
                                     ReferenceEquals(_town.CameraController.CurrentFirstPersonTarget, _target.VisualFacade);
                _firstPersonBtnLabel.text = observingThis ? "退出第一视角" : "第一视角观看";
                CozyHudWidgets.SetButtonTint(_firstPersonBtn, observingThis ? CozyUiTheme.HighlightHoney : JournalUi.Mint);
                _firstPersonBtnLabel.color = observingThis ? CozyUiTheme.InkText : CozyUiTheme.HeaderText;
            }
        }

        private void ApplyRandomName()
        {
            string current = _target != null ? _target.DisplayName : string.Empty;
            string pick = current;

            for (int attempt = 0; attempt < 12; attempt++)
            {
                int pIdx = UnityEngine.Random.Range(0, CuteNamePrefixes.Length);
                int rIdx = UnityEngine.Random.Range(0, CuteNameRoots.Length);
                if (pIdx == _lastPrefixIndex && CuteNamePrefixes.Length > 1)
                    pIdx = (pIdx + 1) % CuteNamePrefixes.Length;
                if (rIdx == _lastRootIndex && CuteNameRoots.Length > 1)
                    rIdx = (rIdx + 1) % CuteNameRoots.Length;

                string candidate = CuteNamePrefixes[pIdx] + CuteNameRoots[rIdx];
                if (!string.Equals(candidate, current, StringComparison.Ordinal))
                {
                    _lastPrefixIndex = pIdx;
                    _lastRootIndex = rIdx;
                    pick = candidate;
                    break;
                }
            }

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

        private void EnterFirstPersonTarget()
        {
            EnsureValidTarget(_target);
            if (_town == null || _target == null) return;
            if (_town.IsFirstPersonObservationActive && ReferenceEquals(_town.ObservedFirstPersonTuanzi, _target))
            {
                _town.ExitFirstPersonObservation(toThirdPerson: false);
            }
            else
            {
                _town.EnterFirstPersonObservation(_target);
            }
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
