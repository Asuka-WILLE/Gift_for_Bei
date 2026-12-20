using System;
using System.Collections.Generic;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;
using UnityEngine.UI;
using J = TuanTuanTown.UIAudioPolish.JournalUi;

namespace TuanTuanTown.Sandbox.S7
{
    public sealed partial class TownS7Hud
    {
        private RectTransform _goalPaper, _goalFill, _goalFooter;
        private Text _goalTitle, _goalNext, _goalStatus, _goalRegion, _goalCost, _goalActionTitle;
        private Button _goalUnlock;
        private readonly List<(Text label, Text detail, Image check)> _journalRows = new List<(Text, Text, Image)>();
        private MilestoneKind? _pendingKind;
        public Action ShowJournalWonder { get; set; }

        public static string GoalTitle(int star) => "升至" + "零一二三四五"[Mathf.Clamp(star + 1, 0, 5)] + "星";

        public static string GoalSummary(MilestoneGoalEntry goal)
        {
            switch (goal.Kind)
            {
                case MilestoneKind.BakeryChain: return "建好面包生产链";
                case MilestoneKind.Wonder: return "建成小镇奇观";
                case MilestoneKind.Production: return "新品生产 " + goal.Detail;
                case MilestoneKind.Order: return "交付订单 " + goal.Detail;
                case MilestoneKind.Cottage: return "蘑菇小木屋 " + goal.Detail;
                case MilestoneKind.Population: return "招募居民 " + goal.Detail;
                case MilestoneKind.Hearts: return "收集爱心 " + goal.Detail;
                case MilestoneKind.Bread: return "烘烤面包 " + goal.Detail;
                case MilestoneKind.Graduation: return "五星小镇";
                default: return "新建筑 " + goal.Detail;
            }
        }

        private void BuildJournalGoals()
        {
            var root = CozyHudWidgets.CreateRect(_root, "星级与片区条件", TopRight, TopRight, Vector2.zero, Vector2.zero);
            _panels[Panel.Milestones] = root;
            RegisterExternalBlocker(root);
            RegisterLeftDrawerSlide(Panel.Milestones, root, -24, -92, 358);
            _leftDrawerSlides[Panel.Milestones].SlideDistance *= -1;
            _goalPaper = J.Box(root, "升星手帐", "paper", 0, 0, 358, 488, true, TopRight).rectTransform;
            _goalTitle = J.Text(_goalPaper, _iconSet, "", 22, 16, 265, 34, 22, J.Ink, TextAnchor.MiddleLeft);
            var close = J.Button(_goalPaper, "关闭", () => SetPanelOpen(Panel.Milestones, false), 303, 16, 34, 34);
            J.Icon(close.transform, "x", 7, 7, 20, J.Ink);
            var box = J.Box(_goalPaper, "下一步", "flat", 21, 62, 316, 94);
            box.color = J.Sand;
            J.Icon(box.transform, "art_orders", 13, 15, 48);
            _goalNext = J.Text(box.transform, _iconSet, "", 75, 10, 228, 30, 18, J.Ink, TextAnchor.MiddleLeft);
            _goalStatus = J.Text(box.transform, _iconSet, "", 75, 40, 228, 22, 13, MilestoneCaramel, TextAnchor.MiddleLeft, false);
            var bar = J.Box(box.transform, "总进度", "flat", 16, 72, 284, 7);
            bar.color = CozyUiTheme.FromHex("#E9D5B3");
            _goalFill = J.Box(bar.transform, "进度", "flat", 0, 0, 0, 7).rectTransform;
            _goalFill.GetComponent<Image>().color = J.Mint;
            _goalFooter = CozyHudWidgets.CreateRect(_goalPaper, "片区与行动", TopLeft, TopLeft, Vector2.zero, new Vector2(358, 135));
            _goalRegion = J.Text(_goalFooter, _iconSet, "", 22, 7, 218, 25, 14, J.Ink, TextAnchor.MiddleLeft);
            _goalCost = J.Text(_goalFooter, _iconSet, "", 22, 35, 314, 25, 13, MilestoneCaramel, TextAnchor.MiddleLeft, false);
            _goalUnlock = J.Button(_goalFooter, "解锁下一片区", Act(() => _town.TryUnlockNextZone()), 235, 3, 101, 32);
            J.Text(_goalUnlock.transform, _iconSet, "解锁片区", 0, 0, 101, 32, 14);
            var goalAction = J.Button(_goalFooter, "前往", Act(FollowJournalGoal), 22, 68, 314, 46, J.Mint);
            _goalActionTitle = J.Text(goalAction.transform, _iconSet, "", 0, 0, 314, 46, 17, Color.white);
            root.gameObject.SetActive(false);
        }

        private void RefreshJournalGoals()
        {
            var economy = _town.Economy;
            int star = economy.CurrentStarLevel;
            bool max = star >= economy.MaxStarLevel;
            economy.GetCurrentStarGoals(_goals);
            while (_journalRows.Count < _goals.Count)
            {
                float y = 164 + _journalRows.Count * 41;
                var row = CozyHudWidgets.CreateRect(_goalPaper, "条件", TopLeft, TopLeft, new Vector2(22, -y), new Vector2(314, 41));
                var label = J.Text(row, _iconSet, "", 0, 1, 232, 39, 14, J.Ink, TextAnchor.MiddleLeft, false);
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                var detail = J.Text(row, _iconSet, "", 250, 0, 64, 41, 14, J.Ink, TextAnchor.MiddleRight);
                var check = J.Icon(row, "check", 235, 12, 17, J.Mint);
                J.Box(row, "分隔", "flat", 0, 40, 314, 1).color = CozyUiTheme.FromHex("#E9D5B3");
                _journalRows.Add((label, detail, check));
                SetLayerRecursively(row, _root.gameObject.layer);
            }

            int done = 0;
            MilestoneGoalEntry pending = null;
            for (int i = 0; i < _journalRows.Count; i++)
            {
                var row = _journalRows[i];
                row.label.transform.parent.gameObject.SetActive(i < _goals.Count);
                if (i >= _goals.Count) continue;
                var goal = _goals[i];
                if (goal.Done) done++;
                else if (pending == null) pending = goal;
                row.label.text = goal.Label;
                row.label.color = goal.Done ? Subtle : J.Ink;
                row.detail.text = goal.Detail;
                row.detail.color = goal.Done ? J.Mint : J.Ink;
                row.check.gameObject.SetActive(goal.Done);
            }
            _pendingKind = pending?.Kind;
            _goalTitle.text = max ? "五星团团镇" : GoalTitle(star);
            _goalNext.text = max ? "梦想小镇已建成" : pending == null ? "可以晋升啦" : GoalSummary(pending);
            _goalStatus.text = $"已完成 {done} 项条件，共 {_goals.Count} 项";
            _goalFill.sizeDelta = new Vector2(284f * done / Mathf.Max(1, _goals.Count), 7);
            float bottom = 169 + _goals.Count * 41;
            _goalFooter.anchoredPosition = new Vector2(0, -bottom);
            _goalPaper.sizeDelta = new Vector2(358, bottom + 139);
            _goalPaper.localScale = Vector3.one * J.Scale;
            var slide = _leftDrawerSlides[Panel.Milestones];
            slide.Rect.sizeDelta = _goalPaper.sizeDelta * J.Scale;
            slide.TargetX = -24 * J.Scale;
            slide.TargetY = -92 * J.Scale;
            if (!slide.Animating) slide.Rect.anchoredPosition = new Vector2(slide.TargetX, slide.TargetY);

            var grid = _town.GridBuilding;
            bool ready = grid.CanUnlockNextZone(out int next, out _);
            _goalUnlock.gameObject.SetActive(next != 0);
            J.Tint(_goalUnlock, ready ? J.Honey : J.Sand);
            _goalRegion.text = next == 0 ? "全部片区已解锁" : "下一片区 · " + grid.GetZoneDisplayName(next);
            if (next != 0)
            {
                economy.CanAffordZoneUnlock(next, out int required, out var cost, out _);
                _goalCost.text = $"需要 {required}★  " + FormatResources(cost);
            }
            else _goalCost.text = "继续装点小镇，迎接更多居民";
            _goalActionTitle.text = max ? "查看奇观" : ActionText(_pendingKind);
        }

        private static string ActionText(MilestoneKind? kind)
        {
            switch (kind)
            {
                case null: return "晋升星级";
                case MilestoneKind.Order: return "查看订单";
                case MilestoneKind.Population: return "招募团子";
                case MilestoneKind.Bread:
                case MilestoneKind.Hearts:
                case MilestoneKind.Production: return "查看排班";
                case MilestoneKind.Wonder: return "查看奇观";
                default: return "前往建造";
            }
        }

        private void FollowJournalGoal()
        {
            int star = _town.Economy.CurrentStarLevel;
            if (star >= _town.Economy.MaxStarLevel || _pendingKind == MilestoneKind.Wonder)
            {
                SetPanelOpen(Panel.Milestones, false);
                ShowJournalWonder?.Invoke();
                return;
            }
            switch (_pendingKind)
            {
                case null: _town.TryPromoteStarLevel(); break;
                case MilestoneKind.Order: SetPanelOpen(Panel.Orders, true); break;
                case MilestoneKind.Population: _town.Recruit(out _); break;
                case MilestoneKind.Bread:
                case MilestoneKind.Hearts:
                case MilestoneKind.Production: SetPanelOpen(Panel.Overview, true); break;
                default:
                    SelectCategory(star >= 4 ? 8 : star - 1);
                    if (!_buildBarExpanded) ToggleBuildBar();
                    break;
            }
        }
    }
}
