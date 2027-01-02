using System;
using System.Collections.Generic;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.GridBuilding;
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
        public Action ShowJournalResearch { get; set; }
        private RectTransform _planPaper;
        private Button _planOpen;
        private readonly List<Button> _planOptions = new List<Button>();
        private Text _planName, _planCost, _planResult, _planSummary, _planHint;
        private readonly Text[] _planRows = new Text[4], _planCosts = new Text[6];
        private Button _planConfirm, _planSwitch, _planChange;
        private TownUrbanPlanner.DistrictPlan _preview;
        private bool _planCompleted;
        private (int roads, int buildings, int decor, int paint) _planRevision;
        private DistrictWorks _works = DistrictWorks.Road | DistrictWorks.Ground | DistrictWorks.Garden;
        private int _planTier, _planSlot;
        public Action ShowJournalWonder { get; set; }

        public static string GoalTitle(int star) => "升至" + "零一二三四五"[Mathf.Clamp(star + 1, 0, 5)] + "星";

        public static string GoalSummary(MilestoneGoalEntry goal)
        {
            switch (goal.Kind)
            {
                case MilestoneKind.Research: return "研究科技 " + goal.Detail;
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
            _goalRegion = J.Text(_goalFooter, _iconSet, "", 22, 7, 208, 25, 14, J.Ink, TextAnchor.MiddleLeft);
            _goalRegion.resizeTextForBestFit = true;
            _goalRegion.resizeTextMinSize = 11;
            _goalRegion.resizeTextMaxSize = 14;
            _goalCost = J.Text(_goalFooter, _iconSet, "", 22, 35, 314, 28, 13, MilestoneCaramel, TextAnchor.MiddleLeft, false);
            _goalCost.resizeTextForBestFit = true;
            _goalCost.resizeTextMinSize = 10;
            _goalCost.resizeTextMaxSize = 13;
            _goalUnlock = J.Button(_goalFooter, "解锁下一片区", Act(() => { if (_town.TryUnlockNextZone()) OpenPlan(_town.GridBuilding.UnlockedTier); }), 235, 3, 101, 32);
            J.Text(_goalUnlock.transform, _iconSet, "解锁片区", 0, 0, 101, 32, 14);
            var goalAction = J.Button(_goalFooter, "前往", Act(FollowJournalGoal), 22, 68, 154, 46, J.Mint);
            _goalActionTitle = J.Text(goalAction.transform, _iconSet, "", 0, 0, 154, 46, 16, Color.white);
            _planOpen = J.ActionButton(_goalFooter, _iconSet, "一键规划", Act(() => OpenPlan(_town.GridBuilding.UnlockedTier)), 182, 68, 154, 46);
            _planPaper = J.Box(root, "新区规划", "paper", 0, 0, 450, 548, true, TopRight).rectTransform;
            J.Text(_planPaper, _iconSet, "自动建造", 22, 14, 190, 34, 23, J.Ink, TextAnchor.MiddleLeft);
            J.ActionButton(_planPaper, _iconSet, "返回目标", Act(() => _planTier = 0), 284, 15, 99, 34);
            var exit = J.Button(_planPaper, "关闭规划", () => SetPanelOpen(Panel.Milestones, false), 394, 15, 34, 34);
            J.Icon(exit.transform, "x", 7, 7, 20, J.Ink);
            _planName = J.Text(_planPaper, _iconSet, "", 22, 58, 198, 34, 16, J.Ink, TextAnchor.MiddleLeft);
            _planSwitch = J.ActionButton(_planPaper, _iconSet, "切换片区", Act(() =>
                OpenPlan(_planTier >= _town.GridBuilding.UnlockedTier ? 1 : _planTier + 1)), 328, 58, 100, 34);
            string[] labels = { "道路", "景观", "地面", "建筑" };
            for (int i = 0; i < labels.Length; i++)
            {
                var flag = (DistrictWorks)(1 << i);
                _planOptions.Add(J.ActionButton(_planPaper, _iconSet, labels[i], Act(() =>
                {
                    _works ^= flag;
                    if (flag == DistrictWorks.Building && (_works & flag) != 0) _works |= DistrictWorks.Road;
                    if (flag == DistrictWorks.Road && (_works & flag) == 0) _works &= ~DistrictWorks.Building;
                    ResetPreview();
                }), 22 + i * 103, 102, 97, 38, false, 15));
            }
            var bill = J.Box(_planPaper, "施工清单", "flat", 22, 153, 406, 170);
            _manualBill = bill.gameObject;
            BuildNeighborhoodPanel();
            bill.color = J.Sand;
            _planSummary = J.Text(bill.transform, _iconSet, "", 14, 7, 380, 26, 15, J.Ink, TextAnchor.MiddleLeft);
            string[] icons = { "road", "flower", "ground", "build" };
            for (int i = 0; i < 4; i++)
            {
                J.Icon(bill.transform, icons[i], 14, 41 + 32 * i, 19, J.Mint);
                _planRows[i] = J.Text(bill.transform, _iconSet, "", 43, 35 + 32 * i, i == 3 ? 252 : 353, 31, 14, J.Ink, TextAnchor.MiddleLeft, false);
                _planRows[i].resizeTextForBestFit = true;
                _planRows[i].resizeTextMinSize = 10;
                _planRows[i].resizeTextMaxSize = 14;
            }
            _planChange = J.ActionButton(bill.transform, _iconSet, "换建筑", Act(() =>
            {
                _planSlot = (_planSlot + 1) % TownUrbanPlanner.DistrictLotCount(_planTier);
                ResetPreview();
            }), 303, 131, 91, 31);
            J.Tint(_planChange, J.Honey);
            _planCost = J.Text(_planPaper, _iconSet, "", 24, 331, 402, 27, 15, J.Ink, TextAnchor.MiddleLeft);
            for (int i = 0; i < _planCosts.Length; i++)
            {
                _planCosts[i] = J.Text(_planPaper, _iconSet, "", 24 + i % 2 * 205, 360 + i / 2 * 26, 198, 26, 14, J.Mint, TextAnchor.MiddleLeft);
                _planCosts[i].resizeTextForBestFit = true;
                _planCosts[i].resizeTextMinSize = 10;
                _planCosts[i].resizeTextMaxSize = 14;
            }
            _planHint = J.Text(_planPaper, _iconSet, "", 24, 360, 402, 60, 14, J.Muted, TextAnchor.MiddleLeft, false);
            _planResult = J.Text(_planPaper, _iconSet, "", 22, 437, 406, 43, 14, J.Coral);
            _planResult.horizontalOverflow = HorizontalWrapMode.Wrap;
            _planConfirm = J.ActionButton(_planPaper, _iconSet, "一键建造", Act(ConfirmPlan), 22, 484, 406, 46, true, 17);
            _planPaper.gameObject.SetActive(false);
            root.gameObject.SetActive(false);
        }

        public void OpenAutoPlanner()
        {
            if (BuildBarExpanded) ToggleBuildBar();
            SetPanelOpen(Panel.Milestones, true);
            OpenPlan(_town.GridBuilding.UnlockedTier);
            Refresh();
        }

        private void ResetPreview()
        {
            if (_siteOverlay != null) _siteOverlay.enabled = false;
            _preview = null;
            _neighborhood = null;
            _planCompleted = false;
            _planResult.text = "";
        }

        private void OpenPlan(int tier)
        {
            _smart = true;
            _showBill = false;
            _planTier = _pendingPlan?.Tier ?? tier;
            _siteVariant = 0;
            _planSlot = 0;
            _works = DistrictWorks.Road | DistrictWorks.Ground | DistrictWorks.Garden;
            ResetPreview();
        }

        private void ConfirmPlan()
        {
            if (_smart) { ConfirmNeighborhood(); return; }
            if (_planTier > _town.GridBuilding.UnlockedTier)
            {
                _planTier = 0;
                return;
            }
            bool ok = TownUrbanPlanner.PlanDistrict(_town.GridBuilding, _planTier, _works, _planSlot, out string info, out var focus);
            var camera = _town.CameraController;
            if (ok && camera != null && !camera.IsFirstPersonView && !camera.IsFollowing) camera.SetTargetPivot(focus);
            ResetPreview();
            _planCompleted = ok;
            _planResult.color = ok ? J.Mint : J.Coral;
            _planResult.text = info;
        }

        private void RefreshPlan()
        {
            var grid = _town.GridBuilding;
            var economy = _town.Economy;
            _planOpen.interactable = grid.UnlockedTier >= 1;
            bool planning = _planTier >= 1;
            if (!planning || !_smart) _siteOverlay.enabled = false;
            _planPaper.gameObject.SetActive(planning);
            _goalPaper.gameObject.SetActive(!planning);
            if (!planning) return;
            float scale = Mathf.Min(J.Scale, 1.1f);
            _planPaper.localScale = Vector3.one * scale;
            _leftDrawerSlides[Panel.Milestones].Rect.sizeDelta = _planPaper.sizeDelta * scale;
            _modeButton.gameObject.SetActive(_planTier >= 2 && _pendingPlan == null);
            _modeButton.GetComponentInChildren<Text>(true).text = _smart ? "单项施工" : "智能街区";
            _planSwitch.gameObject.SetActive(grid.UnlockedTier > 1 && _pendingPlan == null);
            _siteButton.gameObject.SetActive(_smart && _pendingPlan == null);
            if (!_smart) ShowNeighborhoodControls(false, false);
            _manualBill.SetActive(!_smart);
            foreach (var option in _planOptions) option.gameObject.SetActive(!_smart);
            if (_smart) { RefreshNeighborhood(); return; }
            _planName.text = grid.GetZoneDisplayName(_planTier) + " · 单项";
            for (int i = 0; i < _planOptions.Count; i++)
                J.Select(_planOptions[i], ((int)_works & (1 << i)) != 0);
            _planConfirm.GetComponentInChildren<Text>(true).text = "一键建造";
            _planConfirm.GetComponentInChildren<Text>(true).color = Color.white;
            var revision = (grid.RoadRevision, grid.BuildingCount, grid.DecorCount, grid.GroundPaintController.PaintRevision);
            if (_preview == null || !_planRevision.Equals(revision))
            {
                _preview = TownUrbanPlanner.PreviewDistrict(grid, _planTier, _works, _planSlot);
                _planRevision = revision;
            }
            var plan = _preview;
            string id = TownUrbanPlanner.DistrictBuilding(_planTier, _planSlot);
            string name = grid.Catalog.FindBuilding(id)?.displayName;
            bool build = (_works & DistrictWorks.Building) != 0;
            _planSummary.text = "本次新增";
            string Row(DistrictWorks flag, int count, string value) =>
                (_works & flag) == 0 ? "未选择" : count == 0 ? "无需新增" : value;
            _planRows[0].text = Row(DistrictWorks.Road, plan.Roads.Count, $"{plan.Style?.displayName}  {plan.Roads.Count} 格");
            var plants = new Dictionary<string, int>();
            foreach (var item in plan.Garden)
            {
                string label = item.def.displayName;
                plants.TryGetValue(label, out int count);
                plants[label] = count + 1;
            }
            var parts = new List<string>();
            foreach (var pair in plants) parts.Add($"{pair.Key} ×{pair.Value}");
            _planRows[1].text = Row(DistrictWorks.Garden, parts.Count, string.Join("  ", parts));
            _planRows[2].text = Row(DistrictWorks.Ground, plan.Ground.Count, $"{plan.Material?.displayName}  {plan.Ground.Count} 格");
            _planRows[3].text = !build ? "未选建筑" : name + (plan.Build ? " ×1" : " · 无法新建");
            bool paid = plan.Build && grid.EnforceEconomyCosts && !economy.FreeBuildMode;
            string reason = plan.Error;
            bool missing = ShowPlanCosts(paid ? economy.GetBuildCost(id, 1) : null, "建造材料  ·  现有 / 需要");
            if (paid && !economy.CanAffordBuild(id, 1, out var error))
                reason = missing && !economy.RequiredBlueprint(id).HasValue ? _shortfall : error;
            if (!paid)
            {
                _planCost.text = build && !plan.Build ? "建筑未列入施工清单" : "免费施工";
                _planHint.text = _planCompleted ? reason : "";
            }
            _planConfirm.interactable = string.IsNullOrEmpty(reason);
            if (!_planConfirm.interactable) _planConfirm.GetComponentInChildren<Text>(true).color = J.Muted;
            if (!_planCompleted)
            {
                _planResult.color = reason == null ? J.Mint : J.Coral;
                _planResult.text = reason ?? (paid ? "材料已备齐" : "");
            }
        }

        private string _shortfall;

        private bool ShowPlanCosts(TuanTuanTown.Core.ResourceAmount[] cost, string title)
        {
            _planCost.text = title;
            _planHint.text = "";
            var gaps = new List<string>();
            foreach (var row in _planCosts) row.text = "";
            for (int i = 0; cost != null && i < cost.Length; i++)
            {
                var item = cost[i];
                int have = _town.Economy.GetAmount(item.resource);
                int gap = item.amount - have;
                if (gap > 0) gaps.Add($"{TuanTuanTown.Core.ResourceAmount.GetDisplayName(item.resource)} ×{gap}");
                if (i >= _planCosts.Length) continue;
                var row = _planCosts[i];
                row.color = gap > 0 ? J.Coral : J.Mint;
                row.text = $"{TuanTuanTown.Core.ResourceAmount.GetDisplayName(item.resource)} {have}/{item.amount}  " +
                    (gap > 0 ? $"缺 {gap}" : "已足");
            }
            _shortfall = gaps.Count > 0 ? "还缺  " + string.Join("   ", gaps) : "";
            return gaps.Count > 0;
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
                var detail = J.Text(row, _iconSet, "", 254, 0, 60, 41, 14, J.Ink, TextAnchor.MiddleRight);
                detail.resizeTextForBestFit = true;
                detail.resizeTextMinSize = 11;
                detail.resizeTextMaxSize = 14;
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
            _goalStatus.text = $"已完成 {done} / {_goals.Count}";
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
            else _goalCost.text = "";
            _goalActionTitle.text = max ? "查看奇观" : ActionText(_pendingKind);
            RefreshPlan();
        }

        private static string ActionText(MilestoneKind? kind)
        {
            switch (kind)
            {
                case MilestoneKind.Research: return "前往科研";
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
                var wonder = TuanTuanTown.Core.TownWonderServiceRegistry.Current;
                if (_pendingKind == MilestoneKind.Wonder && (wonder == null || wonder.WonderStage == 0))
                {
                    SelectCategory(WonderCategory);
                    if (!_buildBarExpanded) ToggleBuildBar();
                }
                else ShowJournalWonder?.Invoke();
                return;
            }
            switch (_pendingKind)
            {
                case MilestoneKind.Research:
                    SetPanelOpen(Panel.Milestones, false);
                    if (star == 3 && !_town.Economy.HasRecipeResearch("B_CraftWorkshop") && ShowBlueprint != null)
                        ShowBlueprint(TuanTuanTown.Core.TownTechId.Handcraft);
                    else if (star == 4 && _town.Economy.RequiredBlueprint("B_FineCraftFactory").HasValue && ShowBlueprint != null)
                        ShowBlueprint(TuanTuanTown.Core.TownTechId.Precision);
                    else ShowJournalResearch?.Invoke();
                    break;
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
