using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.TuanziAI;
using UnityEngine;
using UnityEngine.UI;

namespace TuanTuanTown.Sandbox.S7
{
    public sealed partial class TownS7Hud
    {
        private const int OverviewPageSize = 7;
        private readonly List<MilestoneGoalEntry> _goals = new List<MilestoneGoalEntry>();
        private readonly List<CaravanOrderEntry> _orders = new List<CaravanOrderEntry>();
        private readonly List<OverviewBuildingRow> _buildings = new List<OverviewBuildingRow>();
        private readonly List<ITownWorkerInfo> _workers = new List<ITownWorkerInfo>();
        private readonly Text[] _stock = new Text[ResourceInventory.ResourceCount];
        private readonly OrderCard[] _orderCards = new OrderCard[CaravanOrderManager.MaxActiveOrders];
        private readonly RosterRow[] _rosterRows = new RosterRow[OverviewPageSize];
        private readonly SaveCard[] _saveCards = new SaveCard[4];
        private readonly Button[] _variants = new Button[4];
        private Text _goalsText, _ordersSummary, _overviewSummary, _overviewPager, _inspectTitle, _inspectStatus, _inspectJobs, _inspectCosts;
        private Button _ordersRefresh, _showBuildings, _showWorkers, _prevOverview, _nextOverview, _upgrade, _assign, _unassign, _fill, _relocate, _recruit, _rally;
        private Image _progress;
        private PlacedBuildingInstance _inspected;
        private bool _inspectorDismissed, _workerView;
        private int _overviewPage;
        private string _deletePending;

        private sealed class OrderCard
        {
            public RectTransform Root;
            public Text Title, Requirements, Reward;
            public Button Deliver;
            public CaravanOrderEntry Order;
        }

        private sealed class RosterRow
        {
            public RectTransform Root;
            public Text Title, Details;
            public Button Add, Remove;
            public ITownBuilding Building;
        }

        private sealed class SaveCard
        {
            public Text Details;
            public Button Load, Delete, Recover;
        }

        private RectTransform Drawer(Panel panel, string title, Vector2 anchor, float x, float y, int width, int height)
        {
            var root = Surface(title, _root, anchor, x, y, width, height, Paper);
            _panels.Add(panel, root);
            Surface("标题", root, TopLeft, 0, 0, width, 43, Forest, false);
            Label(root, title, 15, 0, width - 62, 43, 19, Paper, bold: true);
            Button(root, "×", width - 40, 7, 32, 29, () => SetPanelOpen(panel, false), 19);
            root.gameObject.SetActive(false);
            return root;
        }

        private bool IsOpen(Panel panel) => _panels.TryGetValue(panel, out var rect) && rect.gameObject.activeSelf;

        public void SetPanelOpen(Panel panel, bool open)
        {
            if (open)
            {
                if (panel == Panel.Warehouse || panel == Panel.Orders || panel == Panel.Overview || panel == Panel.Sandbox)
                {
                    foreach (Panel other in LeftPanels)
                        if (other != panel && _panels.TryGetValue(other, out var rect)) rect.gameObject.SetActive(false);
                }
                if (panel == Panel.Saves || panel == Panel.Milestones)
                {
                    var other = panel == Panel.Saves ? Panel.Milestones : Panel.Saves;
                    _panels[other].gameObject.SetActive(false);
                }
                _panels[panel].SetAsLastSibling();
                _feedbackLayer?.SetAsLastSibling();
            }
            if (panel == Panel.Inspector) _inspectorDismissed = !open;
            _panels[panel].gameObject.SetActive(open);
            if (panel == Panel.Saves)
            {
                _deletePending = null;
                if (open) RefreshSlots();
            }
            Refresh();
        }

        private void BuildPanels()
        {
            BuildWarehouse();
            BuildMilestones();
            BuildOrders();
            BuildOverview();
            BuildSaves();
            BuildInspector();
            if (_town is S7IsolatedSandboxController sandbox)
            {
                var probe = Drawer(Panel.Sandbox, "S7 隔离探针", TopLeft, 14, 108, 334, 172);
                Label(probe, "运行经济、片区与磁盘 JSON 往返。探针结束后还原当前小镇。", 14, 50, 308, 55, 15, Ink);
                Button(probe, "运行探针", 14, 116, 118, 36, () => sandbox.RunProbe());
                LinkPanel(TopBar, Panel.Sandbox, "探针", 576, 8, 66);
                _coreStock.rectTransform.sizeDelta = new Vector2(400, 33);
                _coreStock.fontSize = 13;
            }
        }

        private void BuildWarehouse()
        {
            var root = Drawer(Panel.Warehouse, "仓库 · 全部资源", TopLeft, 14, 108, 359, 332);
            for (int i = 0; i < _stock.Length; i++)
            {
                int x = 10 + i % 2 * 171;
                int y = 53 + i / 2 * 38;
                var cell = Surface("库存", root, TopLeft, x, y, 167, 34, i % 4 < 2 ? Card : Mint, false);
                _stock[i] = Label(cell, "", 8, 0, 151, 34, 13, Ink);
            }
        }

        private void BuildMilestones()
        {
            var root = Drawer(Panel.Milestones, "星级与片区条件", TopRight, -369, 108, 355, 318);
            _goalsText = Label(root, "", 14, 52, 327, 147, 15, Ink, TextAnchor.UpperLeft);
            Surface("分隔线", root, TopLeft, 14, 205, 327, 2, Mint, false);
            _zoneHint = Label(root, "", 14, 219, 327, 89, 14, Ink, TextAnchor.UpperLeft);
        }

        private void BuildOrders()
        {
            var root = Drawer(Panel.Orders, "商队订单", TopLeft, 14, 108, 370, 440);
            _ordersSummary = Label(root, "", 13, 49, 198, 29, 14, Ink);
            _ordersRefresh = Button(root, "手动刷新", 222, 49, 133, 29, () => _town.RefreshOrders());
            for (int i = 0; i < _orderCards.Length; i++)
            {
                var card = new OrderCard();
                card.Root = Surface("订单", root, TopLeft, 12, 88 + i * 114, 346, 106, i % 2 == 0 ? Card : Mint, false);
                card.Title = Label(card.Root, "", 10, 4, 326, 25, 16, Ink, bold: true);
                card.Requirements = Label(card.Root, "", 10, 29, 326, 30, 13, Ink);
                card.Reward = Label(card.Root, "", 10, 65, 205, 29, 13, Forest, bold: true);
                card.Deliver = Button(card.Root, "交付领奖", 222, 63, 113, 32, () => _town.DeliverOrder(card.Order.orderId));
                SetButtonColor(card.Deliver, Gold);
                _orderCards[i] = card;
            }
        }

        private void BuildOverview()
        {
            var root = Drawer(Panel.Overview, "总览排班", TopLeft, 14, 108, 391, 456);
            _overviewSummary = Label(root, "", 13, 47, 209, 31, 13, Ink);
            SetButtonColor(Button(root, "一键智能排班", 223, 48, 155, 30, () => _town.AutoAssign()), Gold);
            _showBuildings = Button(root, "全部建筑", 12, 84, 104, 27, () => SetOverviewView(false));
            _showWorkers = Button(root, "全部员工", 121, 84, 104, 27, () => SetOverviewView(true));
            _prevOverview = Button(root, "‹", 234, 84, 33, 27, () => _overviewPage--, 19);
            _overviewPager = Label(root, "", 268, 84, 70, 27, 13, Ink, TextAnchor.MiddleCenter);
            _nextOverview = Button(root, "›", 340, 84, 37, 27, () => _overviewPage++, 19);
            for (int i = 0; i < _rosterRows.Length; i++)
            {
                var row = new RosterRow();
                row.Root = Surface("排班行", root, TopLeft, 12, 117 + i * 47, 366, 43, i % 2 == 0 ? Card : Mint, false);
                row.Title = Label(row.Root, "", 8, 1, 342, 21, 14, Ink, bold: true);
                row.Details = Label(row.Root, "", 8, 22, 279, 18, 12, Subtle);
                row.Remove = Button(row.Root, "−", 285, 7, 33, 30, () => _town.Unassign(row.Building), 19);
                row.Add = Button(row.Root, "+", 323, 7, 33, 30, () => _town.Assign(row.Building), 19);
                _rosterRows[i] = row;
            }
        }

        private void SetOverviewView(bool workers)
        {
            _workerView = workers;
            _overviewPage = 0;
        }

        private void BuildSaves()
        {
            var root = Drawer(Panel.Saves, "存档管理", TopRight, -347, 108, 333, 456);
            for (int i = 0; i < _saveCards.Length; i++)
            {
                string slot = TownS7Controller.SlotKeys[i];
                var card = Surface(slot, root, TopLeft, 11, 51 + 99 * i, 311, 92, i % 2 == 0 ? Card : Mint, false);
                Label(card, TownS7Controller.SlotLabel(slot), 9, 2, 123, 25, 16, Ink, bold: true);
                var details = Label(card, "", 9, 25, 293, 26, 12, Subtle);
                Button(card, "保存", 9, 55, 61, 29, () => _town.Save(slot));
                var load = Button(card, "读取", 74, 55, 61, 29, () => _town.Load(slot));
                var delete = Button(card, "删除", 139, 55, 71, 29, () => ConfirmDelete(slot));
                var recover = Button(card, "恢复 .bak", 214, 55, 88, 29, () => _town.RecoverBackup(slot));
                _saveCards[i] = new SaveCard { Details = details, Delete = delete, Recover = recover, Load = load };
            }
        }

        private void ConfirmDelete(string slot)
        {
            if (_deletePending == slot)
            {
                _deletePending = null;
                _town.Delete(slot);
            }
            else
            {
                _deletePending = slot;
                RefreshSlots();
            }
        }

        private void BuildInspector()
        {
            var root = Drawer(Panel.Inspector, "建筑检视", TopRight, -327, 108, 313, 365);
            _inspectTitle = Label(root, "", 13, 48, 287, 32, 19, Ink, bold: true);
            _inspectStatus = Label(root, "", 13, 83, 287, 25, 14, Ink);
            var track = Surface("进度", root, TopLeft, 13, 112, 286, 8, Card, false);
            _progress = Surface("进度值", track, TopLeft, 0, 0, 286, 8, Forest, false).GetComponent<Image>();
            Label(root, "外观", 13, 131, 48, 31, 13, Ink);
            for (int i = 0; i < _variants.Length; i++)
            {
                int index = i;
                _variants[i] = Button(root, ((char)('A' + index)).ToString(), 60 + 57 * i, 131, 52, 31, () => _town.SetVariant(_inspected, index));
            }
            _upgrade = Button(root, "升级", 13, 171, 96, 32, () => _town.Upgrade(_inspected));
            _relocate = Button(root, "搬迁", 115, 171, 88, 32, () => _town.Relocate(_inspected));
            Button(root, "拆除", 209, 171, 90, 32, () => _town.Demolish(_inspected));
            _inspectCosts = Label(root, "", 13, 205, 286, 40, 12, Subtle);
            _inspectJobs = Label(root, "", 13, 250, 147, 31, 14, Ink);
            _unassign = Button(root, "−", 163, 250, 34, 31, () => _town.Unassign(_inspected), 19);
            _assign = Button(root, "+", 202, 250, 34, 31, () => _town.Assign(_inspected), 19);
            _fill = Button(root, "补满", 241, 250, 58, 31, () => _town.FillJobs(_inspected));
            _recruit = Button(root, "招募团子", 13, 293, 140, 32, () => _town.Recruit(out _, _inspected));
            _rally = Button(root, "召集团子", 159, 293, 140, 32, () => _town.Rally(_inspected));
        }

        private void RefreshPanels()
        {
            foreach (var entry in _panelButtons) SetButtonColor(entry.Value, IsOpen(entry.Key) ? Gold : Card);
            if (IsOpen(Panel.Warehouse))
            {
                for (int i = 0; i < _stock.Length; i++)
                {
                    var type = (TownResourceType)i;
                    _stock[i].text = $"{ResourceAmount.GetDisplayName(type)}  {_town.Economy.GetAmount(type)} / {_town.Economy.GetCapacity(type)}";
                }
            }
            if (IsOpen(Panel.Milestones)) RefreshMilestones();
            if (IsOpen(Panel.Orders)) RefreshOrders();
            if (IsOpen(Panel.Overview)) RefreshOverview();
            RefreshInspector();
        }

        private void RefreshMilestones()
        {
            _town.Economy.GetCurrentStarGoals(_goals);
            var lines = new List<string> { $"{_town.Economy.CurrentStarLevel}★ 经营目标" };
            foreach (var goal in _goals) lines.Add($"{(goal.Done ? "✓" : "○")} {goal.Label}  {goal.Detail}");
            _goalsText.text = string.Join("\n", lines);
            bool canUnlock = _town.GridBuilding.CanUnlockNextZone(out int next, out string reason);
            if (next == 0) { _zoneHint.text = reason; return; }
            _town.Economy.CanAffordZoneUnlock(next, out int requiredStar, out var cost, out _);
            _zoneHint.text = $"下一片区  {_town.GridBuilding.GetZoneDisplayName(next)}\n需要 {requiredStar}★ · {FormatResources(cost)}\n" + (canUnlock ? "已满足解锁条件" : reason);
        }

        private void RefreshOrders()
        {
            var economy = _town.Economy;
            economy.GetCaravanOrders(_orders);
            _ordersSummary.text = $"已交付 {economy.TotalOrdersCompleted} 单 · 活跃 {_orders.Count}/3";
            int cooldown = Mathf.CeilToInt(economy.CaravanRefreshCooldownRemaining);
            _ordersRefresh.interactable = cooldown == 0;
            _ordersRefresh.GetComponentInChildren<Text>().text = cooldown > 0 ? $"刷新冷却 {cooldown}秒" : "手动刷新";
            for (int i = 0; i < _orderCards.Length; i++)
            {
                var card = _orderCards[i];
                card.Root.gameObject.SetActive(i < _orders.Count);
                if (i >= _orders.Count) continue;
                var order = card.Order = _orders[i];
                int seconds = Mathf.CeilToInt(order.remainingSeconds);
                card.Title.text = $"{order.title}   {seconds / 60:00}:{seconds % 60:00}";
                var requirements = new List<string>();
                foreach (var item in order.requirements)
                    requirements.Add($"{ResourceAmount.GetDisplayName(item.resource)} {economy.GetAmount(item.resource)}/{item.amount}");
                card.Requirements.text = "库存 / 需求   " + string.Join("  ·  ", requirements);
                card.Reward.text = $"金币 +{order.goldReward}    爱心 +{order.heartReward}";
                card.Deliver.interactable = economy.Inventory.HasEnough(order.requirements);
            }
        }

        private void RefreshOverview()
        {
            _town.Economy.GetOverviewBuildingRows(_buildings);
            _town.Economy.GetOverviewWorkerRows(_workers);
            int idle = 0;
            foreach (var worker in _workers) if (!TownBuildingRegistry.IsAlive(worker.AssignedBuilding)) idle++;
            _overviewSummary.text = $"{_buildings.Count} 栋建筑 · {_workers.Count} 位员工 · {idle} 空闲";
            SetButtonColor(_showBuildings, _workerView ? Card : Gold);
            SetButtonColor(_showWorkers, _workerView ? Gold : Card);
            int count = _workerView ? _workers.Count : _buildings.Count;
            int lastPage = Mathf.Max(0, (count - 1) / OverviewPageSize);
            _overviewPage = Mathf.Clamp(_overviewPage, 0, lastPage);
            _overviewPager.text = $"{_overviewPage + 1} / {lastPage + 1}";
            _prevOverview.interactable = _overviewPage > 0;
            _nextOverview.interactable = _overviewPage < lastPage;
            for (int i = 0; i < _rosterRows.Length; i++)
            {
                var row = _rosterRows[i];
                int index = _overviewPage * OverviewPageSize + i;
                row.Root.gameObject.SetActive(index < count);
                if (index >= count) continue;
                row.Add.gameObject.SetActive(!_workerView);
                row.Remove.gameObject.SetActive(!_workerView);
                if (_workerView)
                {
                    var worker = _workers[index];
                    row.Title.text = worker.DisplayName + "  ·  " + WorkerState(worker.AIStateName);
                    row.Details.text = (TownBuildingRegistry.IsAlive(worker.AssignedBuilding) ? worker.AssignedBuilding.DisplayName : "待分配") +
                        $"    饱腹 {worker.Satiety:0}  体力 {worker.Stamina:0}  心情 {worker.Mood:0}";
                }
                else
                {
                    var building = _buildings[index];
                    row.Building = building.Building;
                    row.Title.text = $"{building.DisplayName} · Lv{building.Level}";
                    string status = building.ActiveWorkerCount > 0 && building.StatusText == "无在岗团子" ? "等待结算" : building.StatusText;
                    row.Details.text = $"{building.AssignedWorkerCount}/{building.MaxWorkers} 岗位 · {building.ActiveWorkerCount} 在岗 · {status}";
                    row.Add.interactable = idle > 0 && building.AssignedWorkerCount < building.MaxWorkers && building.Building.IsConstructed;
                    row.Remove.interactable = building.AssignedWorkerCount > 0;
                }
            }
        }

        private static string WorkerState(string state)
        {
            switch (state)
            {
                case nameof(TuanziAIState.Working): return "工作中";
                case nameof(TuanziAIState.SeekFood): return "找食物";
                case nameof(TuanziAIState.SeekRest): return "休息中";
                case nameof(TuanziAIState.Idle): return "空闲";
                case nameof(TuanziAIState.Wander): return "散步中";
                case nameof(TuanziAIState.GoToWork): return "前往岗位";
                case nameof(TuanziAIState.SlackSleep): return "打瞌睡";
                case nameof(TuanziAIState.PoutStrike): return "闹别扭";
                case nameof(TuanziAIState.GrabbedInterrupted): return "抓抛中";
                default: return state;
            }
        }

        private void OnSlotsChanged()
        {
            _deletePending = null;
            RefreshSlots();
        }

        private void RefreshSlots()
        {
            if (!IsOpen(Panel.Saves)) return;
            for (int i = 0; i < _saveCards.Length; i++)
            {
                string key = TownS7Controller.SlotKeys[i];
                var info = _town.Storage.InspectSlot(key);
                var card = _saveCards[i];
                string time = DateTimeOffset.TryParse(info.savedAtUtc, out var savedAt) ? savedAt.ToLocalTime().ToString("MM-dd HH:mm") : "时间未知";
                card.Details.text = !info.exists ? "空槽" : info.isCorrupted ? "存档损坏 · 可尝试恢复备份" :
                    $"{time}  ·  {info.starLevel}★ / 片区 {info.unlockedZoneTier}  ·  {info.buildingCount} 栋 / {info.populationCount} 人";
                card.Details.color = info.isCorrupted ? Warning : Subtle;
                card.Load.interactable = info.exists && !info.isCorrupted;
                card.Recover.interactable = _town.Storage.HasBackup(key);
                card.Delete.interactable = info.exists || card.Recover.interactable;
                card.Delete.GetComponentInChildren<Text>().text = _deletePending == key ? "确认删除" : "删除";
                SetButtonColor(card.Delete, _deletePending == key ? Gold : Card);
            }
        }

        private void RefreshInspector()
        {
            var building = _town.GridBuilding.SelectedBuilding;
            if (_inspected != building) _inspectorDismissed = false;
            _inspected = building;
            bool visible = building != null && !_inspectorDismissed && !IsOpen(Panel.Saves) && !IsOpen(Panel.Milestones);
            _panels[Panel.Inspector].gameObject.SetActive(visible);
            if (!visible) return;
            var economy = _town.Economy;
            var production = economy.GetProductionState(building);
            int count = _town.Workforce.GetAssignedWorkerCount(building);
            int max = economy.GetMaxWorkers(building);
            float progress = building.IsConstructed ? production?.CycleProgress ?? 1f : building.ConstructionProgress;
            _inspectTitle.text = $"{building.DisplayName}   Lv{building.CurrentLevel}";
            _inspectStatus.text = $"{(building.IsConstructed ? production?.StatusText ?? "已完工" : "施工中")}    {progress:P0}";
            _progress.rectTransform.sizeDelta = new Vector2(286f * Mathf.Clamp01(progress), 8f);
            for (int i = 0; i < _variants.Length; i++)
            {
                SetButtonColor(_variants[i], i == building.CurrentVariant ? Gold : Card);
                _variants[i].interactable = building.IsConstructed;
            }
            _upgrade.interactable = building.IsConstructed && building.CurrentLevel < 4;
            _upgrade.GetComponentInChildren<Text>().text = building.CurrentLevel == 4 ? "Lv4 已满级" : $"升至 Lv{building.CurrentLevel + 1}";
            _relocate.interactable = building.IsConstructed;
            _inspectCosts.text = building.CurrentLevel == 4 ? "" : "升级费用  " + FormatResources(economy.GetUpgradeStepCost(building.BuildingId, building.CurrentLevel + 1));
            _inspectJobs.text = $"岗位  {count}/{max}";
            _assign.interactable = _fill.interactable = building.IsConstructed && count < max;
            _unassign.interactable = count > 0;
            bool plaza = building.BuildingId == "B_TownPlaza" && building.IsConstructed;
            _recruit.gameObject.SetActive(plaza);
            _rally.gameObject.SetActive(plaza);
            _rally.interactable = economy.RallyCooldownRemaining <= 0f;
            if (plaza)
            {
                string recruitCost = "招募费用  " + economy.FormatRecruitCost();
                _inspectCosts.text = string.IsNullOrEmpty(_inspectCosts.text) ? recruitCost : _inspectCosts.text + "\n" + recruitCost;
            }
        }
    }
}
