using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.UIAudioPolish;
using TuanTuanTown.WorldLoop;
using UnityEngine;
using UnityEngine.UI;
using J = TuanTuanTown.UIAudioPolish.JournalUi;

namespace TuanTuanTown.Sandbox.S8
{
    public sealed partial class TownS8HudOverlay
    {
        private sealed class TreeItem
        {
            public ResearchNode Node;
            public Button Button;
            public Text Title, Status;
            public Image Link;
        }

        private TownTechId _chosen = TownTechId.PavedRoadBoost;
        private readonly List<TreeItem> _items = new List<TreeItem>();
        private readonly List<Text> _branchLabels = new List<Text>();
        private Text _effect, _requires, _price, _startText, _activeText, _selectedTitle;
        private Button _start, _activeButton;
        private RectTransform _automationPage;
        private readonly Button[] _switches = new Button[3];
        private static readonly TownTechId[] AutomationIds =
            { TownTechId.NightFreight, TownTechId.SmartAutoSchedule, TownTechId.FastDispatch };
        private readonly Button[] _parentButtons = new Button[2];
        private readonly Image[] _forks = new Image[4];
        private Image _selectedIcon;
        private RectTransform _researchBar;
        private const float TreeWidth = 936;

        public void FocusResearch(TownTechId id)
        {
            SetTechPanelOpen(true);
            _chosen = id;
            _automationPage.gameObject.SetActive(false);
            Refresh();
        }

        private void BuildResearchPage()
        {
            _techPanel = J.Box(_root, "S8_TechTreePanel", "paper", 24, _baseHud.LeftDrawerTop, TreeWidth, 478, true).rectTransform;
            _baseHud.RegisterExternalBlocker(_techPanel);
            _techHeaderSubText = J.Heading(_techPanel, _iconSet, "art_research", "团子研究院  ·  科技树", () => SetTechPanelOpen(false));
            _techHeaderSubText.rectTransform.sizeDelta = new Vector2(408f, 21f);
            _techHeaderSubText.resizeTextForBestFit = true;
            _techHeaderSubText.resizeTextMinSize = 10;
            _techHeaderSubText.resizeTextMaxSize = 13;
            _activeButton = J.ActionButton(_techPanel, _iconSet, "当前课题", () =>
            {
                _automationPage.gameObject.SetActive(false);
                _chosen = _town.WorldLoop.TechTree.ActiveTech;
                Refresh();
            }, 493, 16, 230, 34);
            _activeText = _activeButton.GetComponentInChildren<Text>();
            _researchBar = J.Box(_activeButton.transform, "进度", "flat", 7, 29, 0, 4).rectTransform;
            _researchBar.GetComponent<Image>().color = J.Mint;
            J.ActionButton(_techPanel, _iconSet, "自动化管理", () =>
            {
                _automationPage.gameObject.SetActive(!_automationPage.gameObject.activeSelf);
                Refresh();
            }, 735, 16, 132, 34);

            Color[] colors = { CozyUiTheme.FromHex("#DAECF5"), J.Leaf, J.Peach, CozyUiTheme.FromHex("#EFE2F4") };
            for (int branch = 0; branch < ResearchNode.Branches.Length; branch++)
            {
                float x = 20 + branch * 226;
                var area = J.Box(_techPanel, ResearchNode.Branches[branch], "flat", x, 68, 218, 272);
                area.color = Color.Lerp(colors[branch], Color.white, .52f);
                var group = area.rectTransform;
                J.Box(group, "分区", "flat", 0, 0, 218, 34).color = colors[branch];
                _branchLabels.Add(J.Text(group, _iconSet, "", 0, 0, 218, 34, 16));
                // Fork from the root, then follow the two independent specialisations.
                var stem = Link(group, 107, 94, 4, 12);
                _forks[branch] = Link(group, 55, 103, 108, 3);
                for (int k = 0; k < ResearchNode.BranchSize; k++)
                {
                    int index = branch * ResearchNode.BranchSize + k;
                    var node = ResearchNode.All[index];
                    bool root = k == 0;
                    float left = root ? 42 : k % 2 == 1 ? 8 : 113;
                    float top = root ? 42 : k <= 2 ? 118 : 199;
                    float width = root ? 134 : 97;
                    var item = new TreeItem { Node = node };
                    if (root) item.Link = stem;
                    else item.Link = Link(group, left + width / 2 - 2, k <= 2 ? 105 : 171, 4, k <= 2 ? 14 : 29);
                    item.Button = J.Button(group, "课题_" + node.Name, () => { _chosen = node.Id; Refresh(); },
                        left, top, width, 54, Color.white);
                    var box = item.Button.transform;
                    float pad = root ? 18 : 4;
                    J.Icon(box, node.Icon, pad, 4, 22);
                    item.Title = J.Text(box, _iconSet, node.Name, pad + 24, 3, width - pad - 26, 24, 14, J.Ink, TextAnchor.MiddleLeft);
                    item.Title.resizeTextForBestFit = true;
                    item.Title.resizeTextMinSize = 11;
                    item.Title.resizeTextMaxSize = 14;
                    item.Status = J.Text(box, _iconSet, "", 1, 28, width - 2, 22, 12, J.Muted);
                    _items.Add(item);
                }
            }

            var detail = J.Box(_techPanel, "课题说明", "card", 20, 350, 896, 108).rectTransform;
            _selectedIcon = J.Icon(detail, "art_path", 14, 23, 55);
            _selectedTitle = J.Text(detail, _iconSet, "", 85, 9, 480, 28, 18, J.Ink, TextAnchor.MiddleLeft);
            _selectedTitle.resizeTextForBestFit = true;
            _selectedTitle.resizeTextMinSize = 13;
            _selectedTitle.resizeTextMaxSize = 18;
            _effect = J.Text(detail, _iconSet, "", 85, 37, 480, 28, 15, J.Ink, TextAnchor.MiddleLeft, false);
            _effect.resizeTextForBestFit = true;
            _effect.resizeTextMinSize = 11;
            _effect.resizeTextMaxSize = 15;
            _requires = J.Text(detail, _iconSet, "", 85, 66, 72, 28, 14, J.Muted, TextAnchor.MiddleLeft);
            for (int i = 0; i < _parentButtons.Length; i++)
            {
                int index = i;
                _parentButtons[i] = J.ActionButton(detail, _iconSet, "查看前置" + i, () =>
                {
                    _chosen = ResearchNode.Find(_chosen).Parents[index];
                    Refresh();
                }, 160 + i * 154, 65, 146, 30, false, 13);
            }
            _price = J.Text(detail, _iconSet, "", 581, 13, 295, 30, 15);
            _start = J.ActionButton(detail, _iconSet, "研究", () => _town.UnlockTech(_chosen), 581, 48, 295, 44, true, 16);
            _startText = _start.GetComponentInChildren<Text>();
            BuildAutomationPage();
            _techPanel.gameObject.SetActive(false);
        }

        private void BuildAutomationPage()
        {
            _automationPage = J.Box(_techPanel, "自动化", "flat", 16, 64, 904, 400, true).rectTransform;
            _automationPage.GetComponent<Image>().color = J.Sand;
            J.Text(_automationPage, _iconSet, "自动化管理", 24, 10, 450, 36, 20, J.Ink, TextAnchor.MiddleLeft);
            J.ActionButton(_automationPage, _iconSet, "返回科技树", () =>
            {
                _automationPage.gameObject.SetActive(false);
                Refresh();
            }, 731, 11, 146, 35, true);
            string[] tips = {
                "每 15 秒交付普通订单 · 留存 ≥5",
                "每 3 秒自动补位空岗",
                "每 20 秒自动唤醒异常团子"
            };
            for (int i = 0; i < AutomationIds.Length; i++)
            {
                int slot = i;
                var node = ResearchNode.Find(AutomationIds[i]);
                var row = J.Box(_automationPage, node.Name, "card", 16, 56 + i * 112, 872, 100).rectTransform;
                J.Icon(row, node.Icon, 19, 22, 55);
                J.Text(row, _iconSet, node.Name, 92, 14, 580, 31, 18, J.Ink, TextAnchor.MiddleLeft);
                J.Text(row, _iconSet, tips[i], 92, 43, 605, 39, 14, J.Muted, TextAnchor.MiddleLeft, false);
                _switches[i] = J.ActionButton(row, _iconSet, "管理_" + node.Name, () =>
                {
                    var tree = _town.WorldLoop.TechTree;
                    if (!tree.IsUnlocked(node.Id))
                    {
                        _chosen = node.Id;
                        _automationPage.gameObject.SetActive(false);
                    }
                    else if (slot == 0) tree.AutoDeliveryEnabled = !tree.AutoDeliveryEnabled;
                    else if (slot == 1) _town.ToggleAutoSchedule();
                    else tree.AutoWakeEnabled = !tree.AutoWakeEnabled;
                    Refresh();
                }, 715, 27, 140, 46);
            }
            _automationPage.gameObject.SetActive(false);
        }

        private static readonly Color PendingLine = CozyUiTheme.FromHex("#BDAF98");

        private static Image Link(Transform parent, float x, float y, float width, float height)
        {
            var line = J.Box(parent, "前置连线", "flat", x, y, width, height);
            line.sprite = null;
            line.color = PendingLine;
            return line;
        }

        private static string RewardType(TownTechId id)
        {
            switch (id)
            {
                case TownTechId.Baking:
                case TownTechId.Kiln:
                case TownTechId.Precision: return "建筑图纸";
                case TownTechId.Handcraft:
                case TownTechId.TeaBlending:
                case TownTechId.WellFed: return "生产配方";
                case TownTechId.FastDispatch:
                case TownTechId.NightFreight:
                case TownTechId.SmartAutoSchedule: return "自动化";
                default: return "小镇能力";
            }
        }

        private void RefreshResearchTree(TechTreeController tech, int gold, int hearts)
        {
            float scale = Mathf.Min(J.Scale, (_root.rect.width - 48) / TreeWidth, (_root.rect.height - 210) / 478);
            _techPanel.localScale = Vector3.one * Mathf.Clamp(scale, .45f, J.Scale);
            _techPanel.anchoredPosition = new Vector2(Mathf.Max(12, (_root.rect.width - TreeWidth * _techPanel.localScale.x) / 2), -_baseHud.LeftDrawerTop);
            int level = tech.InstituteLevel;
            _techHeaderSubText.text = $"已完成 {tech.UnlockedCount}/{_items.Count}    金币 {gold}    爱心 {hearts}    " +
                (level == 0 ? "需建研究院" : $"研究院 {level} 级 · 减时 {(level - 1) * 10}%");
            _activeButton.gameObject.SetActive(tech.Busy);
            if (tech.Busy)
            {
                _activeText.text = ResearchNode.Find(tech.ActiveTech).Name + (level > 0 ?
                    $"   ·   剩余 {Mathf.CeilToInt(tech.ResearchRemaining)} 秒" : "   ·   暂停中");
                _researchBar.sizeDelta = new Vector2(216 * Mathf.Clamp01(1 - tech.ResearchRemaining / Mathf.Max(1, tech.Duration(tech.ActiveTech))), 4);
            }
            if (_automationPage.gameObject.activeSelf)
            {
                for (int i = 0; i < AutomationIds.Length; i++)
                {
                    bool available = tech.IsUnlocked(AutomationIds[i]);
                    bool on = available && (i == 0 ? tech.AutoDeliveryEnabled : i == 1 ? tech.AutoScheduleEnabled : tech.AutoWakeEnabled);
                    J.Select(_switches[i], on);
                    _switches[i].GetComponentInChildren<Text>().text = !available ? "前往研究 →" : on ? "已开启 · 暂停" : "已暂停 · 开启";
                }
                return;
            }

            int completed = 0;
            for (int i = 0; i < _items.Count; i++)
            {
                var item = _items[i];
                var id = item.Node.Id;
                bool done = tech.IsUnlocked(id);
                bool active = tech.Busy && tech.ActiveTech == id;
                bool ready = !done && !active && tech.CanUnlockTech(id, out _);
                if (done) completed++;
                if (item.Node.Parents.Length > 0)
                    item.Link.color = tech.IsUnlocked(item.Node.Parents[0]) ? J.Mint : PendingLine;
                else
                    item.Link.color = _forks[i / ResearchNode.BranchSize].color = done ? J.Mint : PendingLine;
                J.Tint(item.Button, id == _chosen ? J.Honey : done ? J.Mint : active ? J.Leaf : Color.white);
                item.Title.color = done && id != _chosen ? Color.white : J.Ink;
                item.Status.color = done && id != _chosen ? Color.white : ready || active ? J.Mint : J.Muted;
                item.Status.text = done ? "已完成" : active ? (level == 0 ? "已暂停" : "研究中") : ready ? "可研究" :
                    tech.Campaign && _town.Economy.CurrentStarLevel < item.Node.Star ? $"{item.Node.Star} 星开放" :
                    tech.Requirement(id).Length > 0 ? "需前置科技" : level == 0 ? "需研究院" :
                    tech.Busy ? "等待空闲" : "缺少资源";
                if ((i + 1) % ResearchNode.BranchSize == 0)
                {
                    int branch = i / ResearchNode.BranchSize;
                    _branchLabels[branch].text = $"{ResearchNode.Branches[branch]}    {completed}/{ResearchNode.BranchSize}";
                    completed = 0;
                }
            }

            var node = ResearchNode.Find(_chosen);
            var def = tech.GetDefinition(_chosen);
            _selectedIcon.sprite = J.Art(node.Icon);
            string kind = RewardType(node.Id);
            _selectedTitle.text = $"{node.Name}    ·    {node.Star} 星    ·    {kind}";
            _effect.text = node.Effect;
            _requires.text = node.Parents.Length == 0 ? string.Empty : "前置科技";
            for (int i = 0; i < _parentButtons.Length; i++)
            {
                var jump = _parentButtons[i];
                jump.gameObject.SetActive(i < node.Parents.Length);
                if (i >= node.Parents.Length) continue;
                var parent = node.Parents[i];
                bool met = tech.IsUnlocked(parent);
                J.Tint(jump, met ? J.Leaf : J.Peach);
                jump.GetComponentInChildren<Text>().text = ResearchNode.Find(parent).Name + (met ? "  已完成" : "  去查看 →");
            }
            bool learned = tech.IsUnlocked(_chosen);
            bool can = tech.CanUnlockTech(_chosen, out string reason);
            _price.text = learned ? "已解锁" : tech.Busy && tech.ActiveTech == _chosen ? "研究中" :
                !tech.Campaign ? "自由建造" : $"金币 {def.goldCost}    爱心 {def.heartCost}    {tech.Duration(_chosen)} 秒";
            _start.interactable = can;
            int missingGold = Mathf.Max(0, def.goldCost - gold), missingHearts = Mathf.Max(0, def.heartCost - hearts);
            _startText.text = learned ? "已完成" : can ? "开始研究" :
                level == 0 ? "需团子研究院" : tech.Busy && tech.ActiveTech == _chosen ? "正在研究" :
                tech.Requirement(_chosen).Length > 0 ? tech.Requirement(_chosen) : tech.Busy ? "已有研究进行中" :
                missingGold + missingHearts > 0 ? "还缺" + (missingGold > 0 ? $" {missingGold} 金币" : "") +
                    (missingHearts > 0 ? $" {missingHearts} 爱心" : "") : reason;
            J.Tint(_start, can ? J.Mint : J.Sand);
            _startText.color = can ? Color.white : J.Ink;
        }
    }
}
