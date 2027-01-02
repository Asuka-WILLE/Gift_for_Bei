using TuanTuanTown.Core;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;
using UnityEngine.UI;
using J = TuanTuanTown.UIAudioPolish.JournalUi;

namespace TuanTuanTown.Sandbox.S7
{
    public sealed partial class TownS7Hud
    {
        private bool _journal;
        private bool _allResources;
        private RectTransform _resourceArrow;
        private readonly Image[] _tabIcons = new Image[5];
        private readonly Text[] _tabTitles = new Text[5];
        public bool BuildBarExpanded => _buildBarExpanded;

        private void BuildJournalResources()
        {
            var wrap = CozyHudWidgets.CreateRect(_root, "资源定位", TopRight, TopRight, Vector2.zero, Vector2.zero);
            TopBar = J.Box(wrap, "资源手帐", "paper", -80, 22, 252, 51, true, TopRight).rectTransform;
            RegisterExternalBlocker(TopBar);
            CozyHudWidgets.AttachButton(TopBar, () =>
            {
                _allResources = !_allResources;
                HideTooltip();
                LayoutJournalResources();
            }, Color.white);
            for (int i = 0; i < _resources.Length; i++)
            {
                var entry = new ResourceEntry { Name = ResourceNames[i], Note = ResourceNotes[i], Types = ResourceTypes[i] };
                _resources[i] = entry;
                var hit = CozyHudWidgets.HitArea(TopBar, entry.Name, TopLeft, TopLeft, Vector2.zero, new Vector2(96, 46));
                entry.Rect = hit.rectTransform;
                var relay = hit.gameObject.AddComponent<CozyHoverRelay>();
                int index = i;
                relay.OnEnter = () => ShowTooltip(index);
                relay.OnExit = () => HideTooltip(index);
                Icon(entry.Rect, CozyUiTheme.GetResourceIcon(_iconSet, ResourceIcons[i]), 0, 12, 23);
                entry.Value = J.Text(entry.Rect, _iconSet, "", 28, 0, 62, 46, 17, J.Ink, TextAnchor.MiddleLeft);
                entry.Value.resizeTextForBestFit = true;
                entry.Value.resizeTextMinSize = 12;
                entry.Value.resizeTextMaxSize = 17;
            }
            _resourceArrow = J.Icon(TopBar, "arrow", 0, 14, 19, J.Ink).rectTransform;
            _resourceArrow.pivot = Center;
            _buildBarExpanded = false;
            _buildBarVisibility = 0;
            LayoutJournalResources();
        }

        private void LayoutJournalResources()
        {
            int shown = 0;
            for (int i = 0; i < _resources.Length; i++)
            {
                bool visible = _allResources || i == 3 || (_buildBarExpanded ? i < 2 : i == 4);
                var rect = _resources[i].Rect;
                rect.gameObject.SetActive(visible);
                if (visible) rect.anchoredPosition = new Vector2(18 + 94 * shown++, 0);
            }
            TopBar.sizeDelta = new Vector2(64 + 94 * shown, 51);
            TopBar.parent.localScale = Vector3.one * J.Scale;
            _resourceArrow.anchoredPosition = new Vector2(34 + 94 * shown, -23);
            _resourceArrow.localRotation = Quaternion.Euler(0, 0, _allResources ? 180 : 0);
        }

        private void BuildJournalTabs()
        {
            _buildBarGroup.alpha = 0;
            _buildBarGroup.interactable = false;
            BuildBar.localScale = Vector3.one * J.Scale;
            BuildBar.gameObject.SetActive(false);
            var close = J.Button(BuildBar, "收起建造栏", ToggleBuildBar, 812, 13, 34, 34);
            J.Icon(close.transform, "x", 7, 7, 20, J.Ink);
            string[] keys = { "build", "road", "flower", "ground", "tool" };
            for (int i = 0; i < _tabs.Length; i++)
            {
                int tab = i;
                _tabs[i] = J.Button(BuildBar, "分类" + TabNames[i], Act(() => SelectTab(tab)), 16 + 84 * i, 12, 79, 36);
                _tabIcons[i] = J.Icon(_tabs[i].transform, keys[i], 10, 9, 18);
                _tabTitles[i] = J.Text(_tabs[i].transform, _iconSet, TabNames[i], 30, 0, 43, 36, 15);
            }
            for (int i = 0; i < _chips.Length; i++)
            {
                int chip = i;
                _chips[i] = J.Button(BuildBar, "筛选" + i, Act(() => OnChipClicked(chip)), 0, 13, 58, 34);
                _chipLabels[i] = J.Text(_chips[i].transform, _iconSet, "", 0, 0, 58, 34, 14);
            }
            var planner = J.ActionButton(BuildBar, _iconSet, "自动建造", OpenAutoPlanner, 443, 12, 96, 36, false, 15);
            J.Tint(planner, J.Honey);
            _toolNote = J.Text(BuildBar, _iconSet, "", 550, 12, 244, 36, 14, Subtle, TextAnchor.MiddleRight);
        }

        private void JournalTabState(int count)
        {
            for (int i = 0; i < _tabs.Length; i++)
            {
                bool active = i == _tab;
                J.Tint(_tabs[i], active ? J.Mint : Color.clear);
                _tabTitles[i].color = _tabIcons[i].color = active ? Color.white : J.Ink;
            }
            for (int i = 0; i < count; i++)
            {
                bool five = _tab == 0 && count == 5;
                float w = five ? (i == 4 ? 72 : 41) : _tab == 2 ? 98 : 58;
                var r = (RectTransform)_chips[i].transform;
                r.sizeDelta = new Vector2(w, 34);
                r.anchoredPosition = _tab == 2 ? new Vector2(19 + i * 104, -54)
                    : five ? new Vector2(545 + i * 47, -13) : new Vector2(806 - (w + 6) * (count - i), -13);
                _chipLabels[i].rectTransform.sizeDelta = r.sizeDelta;
                J.Tint(_chips[i], ChipActive(i) ? J.Honey : J.Sand);
            }
        }

        private void StyleJournalCard(BuildCard card)
        {
            var plate = card.Art.transform.parent.GetComponent<Image>();
            plate.enabled = false;
            plate.rectTransform.anchoredPosition = new Vector2(39, 0);
            plate.rectTransform.sizeDelta = new Vector2(54, 66);
            card.Art.rectTransform.sizeDelta = new Vector2(58, 58);
            card.Name.rectTransform.anchoredPosition = new Vector2(3, -63);
            card.Name.rectTransform.sizeDelta = new Vector2(126, 20);
            card.Name.fontSize = 15;
            card.Name.color = J.Ink;
            card.Detail.rectTransform.anchoredPosition = new Vector2(3, -84);
            card.Detail.fontSize = 13;
            card.Frame = J.Box(card.Root, "选中", "flat", 106, 6, 19, 19);
            card.Frame.color = J.Mint;
            J.Icon(card.Frame.transform, "check", 2, 2, 15);
        }
    }
}
