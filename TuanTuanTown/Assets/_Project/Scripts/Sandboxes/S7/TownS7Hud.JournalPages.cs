using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;
using UnityEngine.UI;
using J = TuanTuanTown.UIAudioPolish.JournalUi;

namespace TuanTuanTown.Sandbox.S7
{
    public sealed partial class TownS7Hud
    {
        private readonly Button[] _stockFilters = new Button[5];
        private readonly Image[] _stockFills = new Image[ResourceInventory.ResourceCount];
        private int _stockFilter;
        private RectTransform _shelves;
        private Text _stockInfo, _stockHint, _orderEmpty, _rosterEmpty;
        private readonly List<Ticket> _tickets = new List<Ticket>();
        private CozyScrollRect _ticketList;
        private Scrollbar _ticketTrack;
        private Text _staffInfo;
        private Button _scheduleMode;

        private RectTransform Page(Panel panel, string title, string art, out Text subtitle, bool hasSubtitle = true)
        {
            var root = J.Box(_root, title, "paper", 24, _leftDrawerTop, J.PageWidth, J.PageHeight, true).rectTransform;
            RegisterExternalBlocker(root);
            _panels[panel] = root;
            RegisterLeftDrawerSlide(panel, root, 24, -_leftDrawerTop, J.PageWidth);
            subtitle = J.Heading(root, _iconSet, art, title, () => SetPanelOpen(panel, false), hasSubtitle);
            root.gameObject.SetActive(false);
            return root;
        }

        private void BuildSavePage(bool load)
        {
            var root = Page(load ? Panel.Load : Panel.Saves, load ? "读取存档" : "保存游戏",
                load ? "art_book" : "art_orders", out _, hasSubtitle: false);
            var slots = load ? _loadCards : _saveCards;
            for (int i = 0; i < slots.Length; i++)
            {
                string slot = TownS7Controller.SlotKeys[i];
                var card = slots[i] = new SaveCard();
                card.Background = J.Box(root, (load ? "Load_" : "Save_") + slot, "card", 20, 68 + 98 * i, 432, 90);
                var r = card.Background.rectTransform;
                J.Icon(r, i == 0 ? "art_clock" : "art_book", 14, 9, 25);
                J.Text(r, _iconSet, TownS7Controller.SlotLabel(slot), 46, 7, 166, 29, 16, J.Ink, TextAnchor.MiddleLeft);
                card.Details = J.Text(r, _iconSet, "", 15, 42, 296, 35, 13, J.Muted, TextAnchor.MiddleLeft, false);
                card.Details.horizontalOverflow = HorizontalWrapMode.Wrap;
                card.Primary = J.ActionButton(r, _iconSet, load ? "读取存档" : "保存到此槽",
                    () => { if (load) _town.Load(slot); else _town.Save(slot); }, 308, 24, 108, 41, true);
                card.Delete = J.ActionButton(r, _iconSet, "删除", () => ConfirmDelete(slot), 219, 8, 72, 27, false, 12);
                if (load) card.Recover = J.ActionButton(r, _iconSet, "恢复备份", () => _town.RecoverBackup(slot), 134, 8, 78, 27, false, 12);
            }
        }

        private void BuildStockPage()
        {
            var root = Page(Panel.Warehouse, "小镇仓库", "art_stock", out _stockInfo);
            _shelves = root;
            string[] labels = { "全部", "有库存", "材料", "食物", "特产" };
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                _stockFilters[i] = J.ActionButton(root, _iconSet, labels[i], () =>
                {
                    HideWarehouseTooltip();
                    _stockFilter = index;
                    RefreshStockPage();
                }, 20 + 87 * i, 70, 82, 34);
            }
            for (int i = 0; i < ResourceInventory.ResourceCount; i++)
            {
                var type = (TownResourceType)i;
                var tile = J.Box(root, "库存_" + type, "card", 0, 0, 103, 59, true);
                var rect = tile.rectTransform;
                J.Icon(rect, "res_" + type, 8, 5, 29);
                var name = J.Text(rect, _iconSet, ResourceAmount.GetDisplayName(type), 2, 33, 99, 21, 13);
                name.supportRichText = false;
                var amount = J.Text(rect, _iconSet, "", 38, 4, 56, 24, 16, J.Ink, TextAnchor.MiddleRight);
                amount.resizeTextForBestFit = true;
                amount.resizeTextMinSize = 11;
                amount.resizeTextMaxSize = 16;
                var line = J.Tile(rect, "容量", 44, 27, 50, 4, J.Sand);
                _stockFills[i] = J.Tile(line.transform, "库存量", 0, 0, 0, 4, J.Mint);
                int index = i;
                var relay = tile.gameObject.AddComponent<CozyHoverRelay>();
                relay.OnEnter = () => ShowWarehouseTooltip(index);
                relay.OnExit = () => HideWarehouseTooltip(index);
                _stockRows[i] = new WarehouseRowUi { Resource = type, Rect = rect, Background = tile, BaseColor = Color.white,
                    Name = name, Current = amount };
            }
            _stockHint = J.Text(root, _iconSet, "", 20, 437, 432, 24, 13, J.Muted, TextAnchor.MiddleCenter, false);
        }

        private static int Shelf(TownResourceType type)
        {
            switch (type)
            {
                case TownResourceType.Wheat:
                case TownResourceType.Strawberry:
                case TownResourceType.Milk:
                case TownResourceType.Wood:
                case TownResourceType.Stone:
                case TownResourceType.Brick:
                case TownResourceType.Plank: return 2;
                case TownResourceType.Bread:
                case TownResourceType.MilkTea:
                case TownResourceType.WarmMeal:
                case TownResourceType.CreamCake:
                case TownResourceType.DeluxeBento: return 3;
                case TownResourceType.Gold:
                case TownResourceType.HappyHeart: return 0;
                default: return 4;
            }
        }

        private void RefreshStockPage()
        {
            for (int i = 0; i < _stockFilters.Length; i++) J.Select(_stockFilters[i], _stockFilter == i);
            int shown = 0, occupied = 0, full = 0;
            for (int i = 0; i < _stockRows.Length; i++)
            {
                var row = _stockRows[i];
                int amount = _town.Economy.GetAmount(row.Resource);
                int max = _town.Economy.GetCapacity(row.Resource);
                bool finite = max > 0 && max < ResourceInventory.CurrencyCapacity;
                bool capped = finite && amount >= max;
                if (amount > 0) occupied++;
                if (capped) full++;
                bool show = _stockFilter == 0 || (_stockFilter == 1 ? amount > 0 : Shelf(row.Resource) == _stockFilter);
                row.Rect.gameObject.SetActive(show);
                if (!show)
                {
                    if (i == _hoveredWarehouseResource) HideWarehouseTooltip();
                    continue;
                }
                row.Rect.anchoredPosition = new Vector2(20 + 109 * (shown % 4), -115 - 64 * (shown / 4));
                shown++;
                row.Current.text = amount.ToString("#,0");
                row.Name.color = amount > 0 ? J.Ink : J.Muted;
                row.Current.color = capped ? J.Coral : amount > 0 ? J.Mint : J.Muted;
                row.Background.sprite = J.Art(amount == 0 ? "flat" : "card");
                row.BaseColor = amount == 0 ? J.Sand : Color.white;
                row.Background.color = i == _hoveredWarehouseResource ? J.Leaf : row.BaseColor;
                var fill = _stockFills[i];
                fill.transform.parent.gameObject.SetActive(finite);
                fill.color = capped ? J.Honey : J.Mint;
                fill.rectTransform.sizeDelta = new Vector2(finite && amount > 0 ? Mathf.Clamp(50f * amount / max, 3, 50) : 0, 4);
            }
            int rows = Mathf.Max(1, (shown + 3) / 4);
            float footer = 117 + 64 * rows;
            bool empty = shown == 0;
            _shelves.sizeDelta = new Vector2(J.PageWidth, empty ? footer + 41 : footer + 14);
            _stockHint.gameObject.SetActive(empty);
            _stockHint.rectTransform.anchoredPosition = new Vector2(20, -footer);
            _stockInfo.text = $"有库存 {occupied} 种    ·    已满 {full} 种";
            _stockHint.text = "暂无物资";
        }

        private sealed class Ticket
        {
            public RectTransform Root;
            public Image Paper, Stamp;
            public Text Title, Timer, Gold, Hearts, Action;
            public Button Deliver;
            public readonly List<(Image tile, Image icon, Text text)> Items = new List<(Image, Image, Text)>();
            public string Id;
        }

        private void BuildOrderPage()
        {
            var root = Page(Panel.Orders, "商队订单", "art_orders", out _ordersSummary);
            _ordersRefresh = J.ActionButton(root, _iconSet, "换一批", Act(() => _town.RefreshOrders()), 298, 17, 110, 34);
            _ticketList = J.List(root, "订单列表", 20, 71, 428, 385, 131, out _ticketTrack);
            _orderEmpty = J.Text(root, _iconSet, "商队还在路上", 20, 217, 432, 30, 17, J.Muted);
        }

        private Ticket NewTicket(int i)
        {
            var ticket = new Ticket();
            ticket.Paper = J.Box(_ticketList.content, "订单", "card", 0, 131 * i, 428, 122, true);
            var root = ticket.Root = ticket.Paper.rectTransform;
            ticket.Stamp = J.Icon(root, "art_orders", 12, 7, 26);
            ticket.Title = J.Text(root, _iconSet, "", 45, 5, 255, 29, 17, J.Ink, TextAnchor.MiddleLeft);
            ticket.Timer = J.Text(root, _iconSet, "", 282, 5, 131, 29, 14, J.Muted, TextAnchor.MiddleRight);
            J.Icon(root, "res_Gold", 15, 84, 23);
            ticket.Gold = J.Text(root, _iconSet, "", 44, 81, 81, 29, 16, J.Ink, TextAnchor.MiddleLeft);
            J.Icon(root, "res_HappyHeart", 117, 84, 23);
            ticket.Hearts = J.Text(root, _iconSet, "", 146, 81, 88, 29, 16, J.Ink, TextAnchor.MiddleLeft);
            ticket.Deliver = J.ActionButton(root, _iconSet, "交付领奖", Act(() => _town.DeliverOrder(ticket.Id)), 288, 78, 125, 34, true);
            ticket.Action = ticket.Deliver.GetComponentInChildren<Text>();
            SetLayerRecursively(root, _root.gameObject.layer);
            return ticket;
        }

        private void RefreshOrderPage()
        {
            var economy = _town.Economy;
            economy.GetCaravanOrders(_orders);
            int cooldown = Mathf.CeilToInt(economy.CaravanRefreshCooldownRemaining);
            _ordersRefresh.interactable = cooldown == 0;
            _ordersRefresh.GetComponentInChildren<Text>().text = cooldown > 0 ? $"刷新 {cooldown} 秒" : "换一批";
            while (_tickets.Count < _orders.Count) _tickets.Add(NewTicket(_tickets.Count));
            int ready = 0;
            for (int i = 0; i < _tickets.Count; i++)
            {
                var t = _tickets[i];
                t.Root.gameObject.SetActive(i < _orders.Count);
                if (i >= _orders.Count) continue;
                var order = _orders[i];
                t.Id = order.orderId;
                bool can = economy.Inventory.HasEnough(order.requirements);
                if (can) ready++;
                int secs = Mathf.Max(0, Mathf.CeilToInt(order.remainingSeconds));
                t.Title.text = order.title;
                t.Timer.text = $"剩余 {secs / 60:00}:{secs % 60:00}";
                t.Timer.color = secs <= 30 ? J.Coral : J.Muted;
                t.Gold.text = "+" + order.goldReward;
                t.Hearts.text = "+" + order.heartReward;
                t.Deliver.interactable = can;
                t.Stamp.sprite = J.Art(order.orderId.StartsWith("event_") ? "art_clock" : "art_orders");
                t.Action.text = can ? "交付领奖" : "材料不足";
                t.Action.color = can ? Color.white : J.Muted;
                int n = order.requirements.Length;
                while (t.Items.Count < n)
                {
                    var tile = J.Tile(t.Root, "货物", 0, 37, 195, 33, J.Leaf);
                    var icon = J.Icon(tile.transform, "res_Wood", 7, 4, 25);
                    var text = J.Text(tile.transform, _iconSet, "", 38, 0, 150, 33, 14, J.Ink, TextAnchor.MiddleLeft);
                    text.supportRichText = false;
                    text.resizeTextForBestFit = true;
                    text.resizeTextMinSize = 11;
                    text.resizeTextMaxSize = 14;
                    t.Items.Add((tile, icon, text));
                    SetLayerRecursively(tile.transform, _root.gameObject.layer);
                }
                for (int k = 0; k < t.Items.Count; k++)
                {
                    var (tile, icon, text) = t.Items[k];
                    tile.gameObject.SetActive(k < n);
                    if (k >= n) continue;
                    var item = order.requirements[k];
                    int have = economy.GetAmount(item.resource);
                    bool enough = have >= item.amount;
                    float step = 404f / Mathf.Max(2, n);
                    tile.rectTransform.anchoredPosition = new Vector2(15 + k * step, -37);
                    tile.rectTransform.sizeDelta = new Vector2(step - 6, 33);
                    text.rectTransform.sizeDelta = new Vector2(Mathf.Max(40f, step - 46f), 33f);
                    tile.color = enough ? J.Leaf : J.Peach;
                    icon.sprite = J.Resource(item.resource, _iconSet);
                    text.text = (n > 2 ? "" : ResourceAmount.GetDisplayName(item.resource) + "  ") + $"{have}/{item.amount}";
                    text.color = enough ? J.Mint : J.Coral;
                }
            }
            _ordersSummary.text = $"可交付 {ready} 单   ·   累计交付 {economy.TotalOrdersCompleted} 单";
            _orderEmpty.gameObject.SetActive(_orders.Count == 0);
            _ticketList.content.sizeDelta = new Vector2(428, Mathf.Max(385, _orders.Count * 131 - 9));
            _ticketTrack.gameObject.SetActive(_orders.Count > 3);
            _ticketList.vertical = _orders.Count > 3;
            if (_orders.Count <= 3) _ticketList.ResetScrollImmediate();
        }

        private Text _reserveCount, _reserveCaption;
        private Button _lessFree, _moreFree, _defaultFree;

        private void ChangeReserve(int delta)
        {
            var economy = _town.Economy;
            economy.SetReserveTarget(delta == 0 ? -1 : economy.ReserveTarget(_workers.Count) + delta);
            RefreshOverview();
        }

        private void BuildStaffPage()
        {
            var root = Page(Panel.Overview, "居民排班", "art_roster", out _staffInfo);
            _overviewRecruit = J.ActionButton(root, _iconSet, "招募", Act(() => _town.Recruit(out _)), 240, 17, 66, 34);
            _overviewRecruitLabel = _overviewRecruit.GetComponentInChildren<Text>();
            BindRecruitTooltip(_overviewRecruit);
            J.ActionButton(root, _iconSet, "一键排班", Act(() => _town.AutoAssign()), 313, 17, 96, 34, true);
            _scheduleMode = J.ActionButton(root, _iconSet, "智能中 · 切手动", Act(() => _town.ToggleAutoSchedule()), 327, 430, 121, 30, false, 12);
            _showBuildings = J.ActionButton(root, _iconSet, "岗位排班", () => SetOverviewTab(OverviewTab.Workplaces), 20, 69, 139, 34);
            _showFacilities = J.ActionButton(root, _iconSet, "设施建筑", () => SetOverviewTab(OverviewTab.Facilities), 166, 69, 139, 34);
            _showWorkers = J.ActionButton(root, _iconSet, "全部员工", () => SetOverviewTab(OverviewTab.Workers), 312, 69, 139, 34);
            BuildStaffFilters(root);
            _reserveCaption = Label(root,"自由镇民预留","",20,141,151,28,13,Subtle,TextAnchor.MiddleLeft);
            _lessFree = J.ActionButton(root,_iconSet,"−",()=>ChangeReserve(-1),174,141,32,28,false,16);
            _reserveCount = Label(root,"预留人数","",206,141,46,28,15,CozyUiTheme.InkText,TextAnchor.MiddleCenter);
            _moreFree = J.ActionButton(root,_iconSet,"+",()=>ChangeReserve(1),252,141,32,28,false,16);
            _defaultFree = J.ActionButton(root,_iconSet,"默认20%",()=>ChangeReserve(0),291,141,74,28,false,12);
            J.ActionButton(root,_iconSet,"调至目标",Act(()=>_town.Economy.ApplyReserveTarget()),372,141,79,28,true,12);
            J.Text(root, _iconSet, "双击展开单栋 · 调至目标会调整已有岗位", 20, 430, 298, 30, 12, J.Muted);
            _overviewScroll = J.List(root, "排班视口", 20, 176, 428, 247, 79, out _overviewScrollbar);
            _rosterEmpty = J.Text(root, _iconSet, "暂无记录", 20, 235, 430, 40, 16, J.Muted);
        }

        // Bind the original controls to the same simulation callbacks and keep the three tab models in sync.
        private void LayoutStaffRow(RosterRow row, int i)
        {
            void Place(RectTransform r, float x, float y, float w, float h)
            {
                r.anchoredPosition = new Vector2(x, -y);
                r.sizeDelta = new Vector2(w, h);
            }
            Place(row.Root, 0, i * 79, 428, 72);
            row.CardBackground.sprite = J.Art("card");
            row.AccentBar.gameObject.SetActive(false);
            row.ThumbFrame.sprite = J.Art("flat");
            Place(row.ThumbFrame.rectTransform, 10, 10, 52, 52);
            Place(row.ThumbIcon.rectTransform, 3, 3, 46, 46);
            Place((RectTransform)row.FocusButton.transform, 0, 0, 285, 72);
            row.Title.supportRichText = false;
            row.Title.fontSize = 15;
            row.Title.resizeTextForBestFit = true;
            row.Title.resizeTextMinSize = 11;
            row.Title.resizeTextMaxSize = 15;
            row.Details.fontSize = 12;
            row.Details.resizeTextForBestFit = true;
            row.Details.resizeTextMinSize = 9;
            row.Details.resizeTextMaxSize = 12;
            row.Badge.fontSize = 11;
            row.Badge.resizeTextForBestFit = true;
            row.Badge.resizeTextMinSize = 9;
            row.Badge.resizeTextMaxSize = 11;
            row.Title.rectTransform.anchoredPosition = new Vector2(73, -12);
            row.Details.rectTransform.anchoredPosition = new Vector2(73, -39);
            row.StepperRoot.GetComponent<Image>().enabled = false;
            Place(row.StepperRoot, 290, 17, 128, 38);
            Place((RectTransform)row.Remove.transform, 0, 2, 33, 33);
            Place((RectTransform)row.Add.transform, 94, 2, 33, 33);
            row.Remove.GetComponentInChildren<Text>().fontSize = 19;
            row.Add.GetComponentInChildren<Text>().fontSize = 19;
            Place(row.SlotCountText.rectTransform, 35, 0, 56, 24);
            row.SlotCountText.fontSize = 14;
            ((RectTransform)row.SlotFillBar.transform.parent).anchoredPosition = new Vector2(44, -28);
            Place(row.FacilityPillBg.rectTransform, 304, 22, 111, 28);
            Place(row.FacilityPillText.rectTransform, 2, 0, 107, 28);
            row.FacilityPillText.fontSize = 12;
            row.WorkerStatsRoot.anchoredPosition = new Vector2(267, -9);
            row.WorkerStatsRoot.localScale = Vector3.one * 1.12f;
        }

        private void StyleStaffRow(RosterRow row, bool worker)
        {
            row.CardBackground.color = !worker && row.Individual ? new Color(0.92f,0.98f,0.96f) : Color.white;
            row.ThumbFrame.color = worker ? J.Leaf : J.Sand;
            if (worker) row.ThumbIcon.sprite = J.Art("art_tuan");
            row.Title.rectTransform.sizeDelta = new Vector2(worker ? 120 : 146, 23);
            row.Details.rectTransform.sizeDelta = new Vector2(worker ? 188 : 210, 22);
            row.BadgeBackground.rectTransform.anchoredPosition = new Vector2(worker ? 197 : 224, -13);
            row.BadgeBackground.rectTransform.sizeDelta = new Vector2(58, 22);
            row.Badge.rectTransform.sizeDelta = new Vector2(54, 22);
            row.SlotFillBar.transform.parent.GetComponent<Image>().color = J.Sand;
            J.Tint(row.Remove, J.Sand);
            J.Tint(row.Add, row.Add.interactable ? J.Honey : J.Sand);
        }
    }
}
