using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;
using UnityEngine.UI;

namespace TuanTuanTown.Sandbox.S7
{
    public sealed partial class TownS7Hud
    {
        private const int OverviewPageSize = 7;
        private const int VisibleMilestoneGoals = 5;
        private const float MilestoneCardWidth = 404f;
        private const float MilestoneRowHeight = 46f;
        private const float MilestoneRowGap = 6f;
        private const float MilestoneListTop = 64f;
        private const float MilestoneListHeight = VisibleMilestoneGoals * (MilestoneRowHeight + MilestoneRowGap) - MilestoneRowGap;
        private static readonly Color MilestoneCream = CozyUiTheme.FromHex("#FFF3D9");
        private static readonly Color MilestoneComplete = CozyUiTheme.FromHex("#EEFBF2");
        private static readonly Color MilestonePending = CozyUiTheme.FromHex("#FFFBF3");
        private static readonly Color MilestoneApricot = CozyUiTheme.FromHex("#FFE8BC");
        private static readonly Color MilestoneMintInk = CozyUiTheme.FromHex("#27704B");
        private static readonly Color MilestoneCaramel = CozyUiTheme.FromHex("#955A25");
        private readonly List<MilestoneGoalEntry> _goals = new List<MilestoneGoalEntry>();
        private readonly List<MilestoneGoalCard> _goalCards = new List<MilestoneGoalCard>(VisibleMilestoneGoals);
        private readonly List<CaravanOrderEntry> _orders = new List<CaravanOrderEntry>();
        private readonly List<OverviewBuildingRow> _buildings = new List<OverviewBuildingRow>();
        private readonly List<ITownWorkerInfo> _workers = new List<ITownWorkerInfo>();
        private readonly Text[] _stock = new Text[ResourceInventory.ResourceCount];
        private readonly OrderCard[] _orderCards = new OrderCard[CaravanOrderManager.MaxActiveOrders];
        private readonly RosterRow[] _rosterRows = new RosterRow[OverviewPageSize];
        private readonly SaveCard[] _saveCards = new SaveCard[4];
        private readonly SaveCard[] _loadCards = new SaveCard[4];
        private readonly Dictionary<Panel, LeftDrawerSlide> _leftDrawerSlides = new Dictionary<Panel, LeftDrawerSlide>();
        private readonly Button[] _variants = new Button[4];
        private Text _ordersSummary, _overviewSummary, _overviewPager, _inspectTitle, _inspectStatus, _inspectJobs, _inspectCosts;
        private Text _milestoneStar, _milestoneProgress, _promoteHint, _zoneTitle, _zoneStatus, _zoneRequirements, _zoneHint, _zonesComplete;
        private Text _tooltipTitle, _tooltipNote, _tooltipStock, _tooltipStats, _tooltipHint;
        private Image _milestoneProgressBadge, _zoneStatusBadge;
        private RectTransform _zoneCard, _zoneDetails;
        private ScrollRect _goalScroll;
        private Scrollbar _goalScrollbar;
        private int _displayedGoalStar;
        private Text _volumeText, _qualityText;
        private Button _ordersRefresh, _showBuildings, _showWorkers, _prevOverview, _nextOverview, _upgrade, _assign, _unassign, _fill, _relocate, _recruit, _rally;
        private Button _promote, _unlock, _fullscreenButton, _qualityPrev, _qualityNext;
        private Image _progress;
        private Slider _volumeSlider;
        private RectTransform _tooltipLayer, _tooltip, _systemMenu;
        private int _hovered = -1;
        private PlacedBuildingInstance _inspected;
        private bool _inspectorDismissed, _workerView;
        private int _overviewPage;
        private string _deletePending;

        private sealed class MilestoneGoalCard
        {
            public Image Background, StatusBadge;
            public Text Status, Goal, Detail;
        }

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
            public Text Title, Details, Badge;
            public Image BadgeBackground;
            public Button Add, Remove;
            public ITownBuilding Building;
        }

        private sealed class SaveCard
        {
            public Image Background;
            public Text Details;
            public Button Primary, Delete, Recover;
        }

        private sealed class LeftDrawerSlide
        {
            public RectTransform Rect;
            public float TargetX;
            public float TargetY;
            public float HiddenX;
            public float CurrentX;
            public float Velocity;
            public bool TargetOpen;
            public bool Animating;
        }

        // ---------------------------------------------------------------------------------------
        // Drawer shell & left-edge jelly spring animation
        // ---------------------------------------------------------------------------------------

        private RectTransform Drawer(Panel panel, string title, Vector2 anchor, float x, int width, int height)
        {
            RectTransform root = Block(_root, title, anchor, anchor, new Vector2(x, -PanelTop), new Vector2(width, height));
            _panels[panel] = root;
            CozyHudWidgets.RibbonHeader(root, title, width - 20f, 32f,
                () => SetPanelOpen(panel, false), _iconSet);
            root.gameObject.SetActive(false);
            if (anchor == TopLeft) RegisterLeftDrawerSlide(panel, root, x, -PanelTop, width);
            return root;
        }

        private void RegisterLeftDrawerSlide(Panel panel, RectTransform root, float targetX, float targetY, float width)
        {
            _leftDrawerSlides[panel] = new LeftDrawerSlide
            {
                Rect = root,
                TargetX = targetX,
                TargetY = targetY,
                HiddenX = -(width + 36f),
                CurrentX = -(width + 36f),
                Velocity = 0f,
                TargetOpen = false,
                Animating = false
            };
        }

        private bool IsOpen(Panel panel)
        {
            if (_leftDrawerSlides.TryGetValue(panel, out var slide))
                return slide.TargetOpen && slide.Rect != null && slide.Rect.gameObject.activeSelf;
            return _panels.TryGetValue(panel, out var rect) && rect.gameObject.activeSelf;
        }

        public void SetPanelOpen(Panel panel, bool open)
        {
            if (!_panels.TryGetValue(panel, out var root)) return;
            if (open)
            {
                bool isLeftPanel = Array.IndexOf(LeftPanels, panel) >= 0;
                if (isLeftPanel)
                {
                    foreach (Panel other in LeftPanels)
                    {
                        if (other != panel && IsOpen(other)) CloseDrawerInternal(other);
                    }
                }

                CloseSystemMenu();
            }

            if (panel == Panel.Inspector) _inspectorDismissed = !open;

            if (_leftDrawerSlides.TryGetValue(panel, out var slide))
            {
                slide.TargetOpen = open;
                if (open)
                {
                    root.gameObject.SetActive(true);
                    root.SetAsLastSibling();
                    if (Application.isPlaying)
                    {
                        if (!slide.Animating || slide.CurrentX < slide.HiddenX + 20f)
                        {
                            slide.CurrentX = slide.HiddenX;
                            slide.Velocity = 0f;
                        }
                        slide.Animating = true;
                        root.anchoredPosition = new Vector2(slide.CurrentX, slide.TargetY);
                        root.localScale = new Vector3(1.06f, 0.94f, 1f);
                    }
                    else
                    {
                        slide.CurrentX = slide.TargetX;
                        slide.Velocity = 0f;
                        slide.Animating = false;
                        root.anchoredPosition = new Vector2(slide.TargetX, slide.TargetY);
                        root.localScale = Vector3.one;
                    }
                }
                else
                {
                    CloseDrawerInternal(panel);
                }
            }
            else
            {
                root.gameObject.SetActive(open);
            }

            if (panel == Panel.Saves || panel == Panel.Load)
            {
                _deletePending = null;
                if (open) RefreshSlots();
            }

            if (open) EventBus.Publish(new HudPanelOpenedEvent(panel.ToString()));
            Refresh();
        }

        public bool CloseAllLeftDrawers()
        {
            bool any = false;
            foreach (Panel p in LeftPanels)
            {
                if (IsOpen(p))
                {
                    CloseDrawerInternal(p);
                    any = true;
                }
            }
            if (any) Refresh();
            return any;
        }

        private void CloseDrawerInternal(Panel panel)
        {
            if (!_panels.TryGetValue(panel, out var root)) return;
            if (_leftDrawerSlides.TryGetValue(panel, out var slide))
            {
                slide.TargetOpen = false;
                if (Application.isPlaying && root.gameObject.activeSelf)
                {
                    slide.Animating = true;
                }
                else
                {
                    slide.Animating = false;
                    slide.CurrentX = slide.HiddenX;
                    slide.Velocity = 0f;
                    root.anchoredPosition = new Vector2(slide.HiddenX, slide.TargetY);
                    root.localScale = Vector3.one;
                    root.gameObject.SetActive(false);
                }
            }
            else
            {
                root.gameObject.SetActive(false);
            }
        }

        private void AnimateLeftDrawers(float delta)
        {
            if (_leftDrawerSlides.Count == 0) return;
            float dt = Mathf.Clamp(delta, 0f, 0.05f);
            if (dt <= 0f) return;

            // Under-damped horizontal jelly spring: brisk pop out from left edge with playful overshoot & squash-stretch!
            const float openStiffness = 285f;
            const float openDamping = 19.5f;
            const float closeSpeed = 1850f;

            foreach (var kv in _leftDrawerSlides)
            {
                var s = kv.Value;
                if (!s.Animating || s.Rect == null) continue;

                if (s.TargetOpen)
                {
                    float displacement = s.TargetX - s.CurrentX;
                    float accel = displacement * openStiffness - s.Velocity * openDamping;
                    s.Velocity += accel * dt;
                    s.CurrentX += s.Velocity * dt;

                    // Subtle jelly horizontal stretch while flying in, gentle squash during overshoot rebound
                    float velNorm = Mathf.Clamp(s.Velocity / 2600f, -0.14f, 0.14f);
                    float overshoot = Mathf.Clamp((s.CurrentX - s.TargetX) / 260f, -0.05f, 0.05f);
                    float stretchX = Mathf.Clamp(velNorm - overshoot * 0.4f, -0.06f, 0.07f);
                    s.Rect.anchoredPosition = new Vector2(s.CurrentX, s.TargetY);
                    s.Rect.localScale = new Vector3(1f + stretchX, 1f - stretchX * 0.65f, 1f);

                    if (Mathf.Abs(s.TargetX - s.CurrentX) < 0.35f && Mathf.Abs(s.Velocity) < 8f)
                    {
                        s.CurrentX = s.TargetX;
                        s.Velocity = 0f;
                        s.Animating = false;
                        s.Rect.anchoredPosition = new Vector2(s.TargetX, s.TargetY);
                        s.Rect.localScale = Vector3.one;
                    }
                }
                else
                {
                    s.CurrentX = Mathf.MoveTowards(s.CurrentX, s.HiddenX, closeSpeed * dt);
                    float ratio = Mathf.InverseLerp(s.TargetX, s.HiddenX, s.CurrentX);
                    s.Rect.anchoredPosition = new Vector2(s.CurrentX, s.TargetY);
                    s.Rect.localScale = new Vector3(1f + ratio * 0.05f, 1f - ratio * 0.04f, 1f);

                    if (s.CurrentX <= s.HiddenX + 0.5f)
                    {
                        s.CurrentX = s.HiddenX;
                        s.Velocity = 0f;
                        s.Animating = false;
                        s.Rect.localScale = Vector3.one;
                        s.Rect.gameObject.SetActive(false);
                    }
                }
            }
        }

        private void BuildPanels()
        {
            BuildWarehouse();
            BuildMilestones();
            BuildOrders();
            BuildOverview();
            BuildSaves();
            BuildLoad();
            BuildInspector();
            if (_town is S7IsolatedSandboxController sandbox)
            {
                RectTransform probe = Drawer(Panel.Sandbox, "S7 隔离探针", TopLeft, 16f, 334, 172);
                Label(probe, "说明", "运行经济、片区与磁盘 JSON 往返。探针结束后还原当前小镇。", 14f, 46f, 308f, 55f, 14, Ink, TextAnchor.UpperLeft, false, true);
                PillButton(probe, "运行探针", "运行探针", 14f, 112f, 118f, 36f, () => sandbox.RunProbe(), 14, Honey);
            }
        }

        private void BuildWarehouse()
        {
            int visibleCount = (_town != null && _town.Economy != null && _town.Economy.MaxStarLevel >= 4)
                ? ResourceInventory.ResourceCount
                : 14;
            int rows = (visibleCount + 1) / 2;
            int height = Mathf.Max(330, 56 + rows * 36);
            RectTransform root = Drawer(Panel.Warehouse, "仓库 · 全部资源", TopLeft, 16f, 359, height);
            for (int i = 0; i < visibleCount && i < _stock.Length; i++)
            {
                int x = 10 + i % 2 * 171;
                int y = 48 + i / 2 * 36;
                Image cell = CardBox(root, "库存", x, y, 167f, 32f, i % 4 < 2 ? Card : Cream);
                RectTransform cellRect = (RectTransform)cell.transform;
                Icon(cellRect, CozyUiTheme.GetResourceIcon(_iconSet, (TownResourceType)i), 6f, 6f, 20f);
                _stock[i] = Label(cellRect, "库存文本", string.Empty, 30f, 0f, 131f, 32f, 13, Ink, wrap: true);
            }
        }

        private void BuildMilestones()
        {
            RectTransform root = Block(_root, "星级与片区条件", TopLeft, TopLeft, new Vector2(14f, -68f), new Vector2(432f, 482f));
            _panels[Panel.Milestones] = root;
            RegisterLeftDrawerSlide(Panel.Milestones, root, 14f, -68f, 432f);

            RectTransform summary = CardBox(root, "星级概览", 14f, 14f, MilestoneCardWidth, 44f, MilestoneCream).rectTransform;
            Image starBadge = Pill(summary, "当前星级", 10f, 9f, 74f, 26f, Honey, false);
            _milestoneStar = Label(starBadge.rectTransform, "星级", string.Empty, 4f, 0f, 66f, 26f, 13, Ink, TextAnchor.MiddleCenter, true);
            Label(summary, "经营目标标题", "星级经营目标", 94f, 0f, 150f, 44f, 18, Cocoa, TextAnchor.MiddleLeft, true);
            _milestoneProgressBadge = Pill(summary, "完成进度", 245f, 9f, 111f, 26f, MilestoneApricot, false);
            _milestoneProgress = Label(_milestoneProgressBadge.rectTransform, "进度", string.Empty, 4f, 0f, 103f, 26f, 13,
                MilestoneCaramel, TextAnchor.MiddleCenter, true, wrap: true);
            CozyHudWidgets.CircleIconButton(summary, "关闭", CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Close),
                TopRight, TopRight, new Vector2(-8f, -8f), 28f, () => SetPanelOpen(Panel.Milestones, false), _iconSet, HeaderText);

            RectTransform list = CozyHudWidgets.HitArea(root, "目标列表", TopLeft, TopLeft, new Vector2(14f, -MilestoneListTop),
                new Vector2(MilestoneCardWidth, MilestoneListHeight)).rectTransform;
            list.gameObject.AddComponent<RectMask2D>();
            _goalScroll = list.gameObject.AddComponent<ScrollRect>();
            _goalScroll.viewport = list;
            _goalScroll.content = CozyHudWidgets.CreateRect(list, "目标卡片", TopLeft, TopLeft, Vector2.zero, list.sizeDelta);
            _goalScroll.horizontal = false;
            _goalScroll.movementType = ScrollRect.MovementType.Clamped;
            _goalScroll.scrollSensitivity = 26f;

            Image track = CardBox(root, "目标滚动条", 422f, MilestoneListTop, 6f, MilestoneListHeight, CozyUiTheme.SoftRecess, true);
            RectTransform slidingArea = CozyHudWidgets.CreateStretched(track.rectTransform, "滑动区");
            Image handle = CardBox(slidingArea, "滑块", 0f, 0f, 0f, 0f, Honey, true);
            _goalScrollbar = track.gameObject.AddComponent<Scrollbar>();
            _goalScrollbar.handleRect = handle.rectTransform;
            _goalScrollbar.targetGraphic = handle;
            _goalScrollbar.direction = Scrollbar.Direction.BottomToTop;
            _goalScroll.verticalScrollbar = _goalScrollbar;

            _zoneCard = CardBox(root, "下一片区解锁", 14f, 324f, MilestoneCardWidth, 88f, MilestoneCream).rectTransform;
            _zoneDetails = CozyHudWidgets.CreateStretched(_zoneCard, "解锁条件");
            Image nextZone = Pill(_zoneDetails, "下一片区", 10f, 5f, 72f, 23f, CozyUiTheme.FromHex("#DFF2FF"), false);
            Label(nextZone.rectTransform, "标签", "下一片区", 3f, 0f, 66f, 23f, 12, Ink, TextAnchor.MiddleCenter, true);
            _zoneTitle = Label(_zoneDetails, "片区名称", string.Empty, 92f, 3f, 222f, 27f, 15, Cocoa, bold: true, wrap: true);
            _zoneStatusBadge = Pill(_zoneDetails, "解锁状态", 322f, 5f, 72f, 23f, NoticeWarning, false);
            _zoneStatus = Label(_zoneStatusBadge.rectTransform, "状态", string.Empty, 4f, 0f, 64f, 23f, 12, Cocoa, TextAnchor.MiddleCenter, true);
            _zoneRequirements = Label(_zoneDetails, "资源需求", string.Empty, 12f, 29f, 380f, 29f, 12, Ink, wrap: true);
            _zoneHint = Label(_zoneDetails, "解锁提示", string.Empty, 12f, 58f, 380f, 28f, 12, Subtle, wrap: true);
            _zonesComplete = Label(_zoneCard, "片区完成提示", "全部片区已解锁 · 尽情建设理想团团镇！", 12f, 0f, 380f, 88f, 15,
                MilestoneMintInk, TextAnchor.MiddleCenter, true, wrap: true);

            _promote = MilestoneButton(root, "晋升星级", 14f, () => _town.TryPromoteStarLevel(), Honey);
            _unlock = MilestoneButton(root, "解锁下一片区", 220f, () => _town.TryUnlockNextZone(), MilestonePending);
            _promoteHint = Label(root, "晋升提示", string.Empty, 14f, 459f, MilestoneCardWidth, 19f, 12, Subtle, TextAnchor.MiddleCenter, wrap: true);
            root.gameObject.SetActive(false);
        }

        private Button MilestoneButton(RectTransform root, string title, float x, Action action, Color tint)
        {
            Button button = PillButton(root, title, title, x, 418f, 198f, 40f, action, 14, tint);
            ((Image)button.targetGraphic).sprite = CozyUiTheme.GetJellyRoundedSprite();
            CozyUiTheme.AttachShadow(button.gameObject, 0.16f, -2f);
            return button;
        }

        private MilestoneGoalCard BuildMilestoneGoalCard(int index)
        {
            Image background = CardBox(_goalScroll.content, "经营目标", 0f, index * (MilestoneRowHeight + MilestoneRowGap),
                MilestoneCardWidth, MilestoneRowHeight, MilestonePending);
            RectTransform root = background.rectTransform;
            Image status = Pill(root, "完成状态", 6f, 11f, 62f, 24f, MilestoneApricot, false);
            Image detail = Pill(root, "目标进度", 320f, 10f, 78f, 26f, CozyUiTheme.SoftRecess, false);
            var card = new MilestoneGoalCard
            {
                Background = background,
                StatusBadge = status,
                Status = Label(status.rectTransform, "状态", string.Empty, 3f, 0f, 56f, 24f, 12, Ink, TextAnchor.MiddleCenter, true),
                Goal = Label(root, "目标名称", string.Empty, 72f, 4f, 244f, 38f, 13, Ink, wrap: true),
                Detail = Label(detail.rectTransform, "进度", string.Empty, 3f, 0f, 72f, 26f, 13, MilestoneCaramel, TextAnchor.MiddleCenter, true, wrap: true)
            };
            SetLayerRecursively(root, _root.gameObject.layer);
            return card;
        }

        private void BuildOrders()
        {
            RectTransform root = Drawer(Panel.Orders, "商队订单", TopLeft, 16f, 370, 424);
            _ordersSummary = Label(root, "摘要", string.Empty, 13f, 45f, 198f, 32f, 12, Ink, wrap: true);
            _ordersRefresh = PillButton(root, "手动刷新", "手动刷新", 222f, 46f, 133f, 29f, () => _town.RefreshOrders(), 13);
            for (int i = 0; i < _orderCards.Length; i++)
            {
                var card = new OrderCard();
                card.Root = (RectTransform)CardBox(root, "订单", 12f, 84f + i * 110f, 346f, 104f, i % 2 == 0 ? Card : Cream).transform;
                card.Title = Label(card.Root, "标题", string.Empty, 10f, 4f, 326f, 25f, 15, Ink, bold: true, wrap: true);
                card.Requirements = Label(card.Root, "需求", string.Empty, 10f, 29f, 326f, 34f, 13, Ink, TextAnchor.UpperLeft, wrap: true);
                card.Reward = Label(card.Root, "奖励", string.Empty, 10f, 64f, 205f, 32f, 12, Cocoa, bold: true, wrap: true);
                card.Deliver = PillButton(card.Root, "交付领奖", "交付领奖", 222f, 63f, 113f, 32f, () => _town.DeliverOrder(card.Order.orderId), 13, Honey);
                _orderCards[i] = card;
            }
        }

        private void BuildOverview()
        {
            RectTransform root = Drawer(Panel.Overview, "总览排班", TopLeft, 16f, 391, 436);
            _overviewSummary = Label(root, "摘要", string.Empty, 13f, 44f, 209f, 31f, 12, Ink, wrap: true);
            PillButton(root, "智能排班", "一键智能排班", 223f, 45f, 155f, 30f, () => _town.AutoAssign(), 13, Honey);
            _showBuildings = PillButton(root, "全部建筑", "全部建筑", 12f, 80f, 104f, 27f, () => SetOverviewView(false), 12);
            _showWorkers = PillButton(root, "全部员工", "全部员工", 121f, 80f, 104f, 27f, () => SetOverviewView(true), 12);
            _prevOverview = CozyHudWidgets.CircleGlyphButton(root, "上一页", "‹", TopLeft, TopLeft, new Vector2(234f, -80f), 27f,
                Act(() => _overviewPage--), _iconSet);
            _overviewPager = Label(root, "页码", string.Empty, 268f, 80f, 70f, 27f, 12, Ink, TextAnchor.MiddleCenter, wrap: true);
            _nextOverview = CozyHudWidgets.CircleGlyphButton(root, "下一页", "›", TopLeft, TopLeft, new Vector2(340f, -80f), 27f,
                Act(() => _overviewPage++), _iconSet);

            for (int i = 0; i < _rosterRows.Length; i++)
            {
                var row = new RosterRow();
                row.Root = (RectTransform)CardBox(root, "排班行", 12f, 114f + i * 45f, 366f, 42f, i % 2 == 0 ? Card : Cream).transform;
                row.Title = Label(row.Root, "标题", string.Empty, 10f, 1f, 196f, 20f, 13, Ink, bold: true, wrap: true);
                row.BadgeBackground = Pill(row.Root, "在岗", 210f, 3f, 66f, 18f, CozyUiTheme.PositiveGreen, false);
                row.Badge = Label(row.BadgeBackground.rectTransform, "在岗文本", string.Empty, 2f, 0f, 62f, 18f, 11,
                    HeaderText, TextAnchor.MiddleCenter, true, wrap: true);
                row.Details = Label(row.Root, "详情", string.Empty, 10f, 20f, 268f, 20f, 12, Subtle, wrap: true);
                CardBox(row.Root, "细分隔", 8f, 40f, 350f, 1f, CozyUiTheme.PillDivider);
                row.Remove = CozyHudWidgets.CircleGlyphButton(row.Root, "减员", "−", TopLeft, TopLeft, new Vector2(285f, -6f), 30f,
                    Act(() => _town.Unassign(row.Building)), _iconSet);
                row.Add = CozyHudWidgets.CircleGlyphButton(row.Root, "增员", "+", TopLeft, TopLeft, new Vector2(323f, -6f), 30f,
                    Act(() => _town.Assign(row.Building)), _iconSet);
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
            RectTransform root = Drawer(Panel.Saves, "保存游戏", TopLeft, 16f, 348, 452);
            for (int i = 0; i < _saveCards.Length; i++)
            {
                string slot = TownS7Controller.SlotKeys[i];
                var card = new SaveCard();
                card.Background = CardBox(root, "Save_" + slot, 12f, 48f + 99f * i, 324f, 92f, i % 2 == 0 ? Card : Cream);
                RectTransform cardRect = (RectTransform)card.Background.transform;
                Label(cardRect, "槽位名", TownS7Controller.SlotLabel(slot), 10f, 3f, 160f, 24f, 15, Ink, TextAnchor.MiddleLeft, true);
                card.Details = Label(cardRect, "详情", string.Empty, 10f, 26f, 304f, 26f, 12, Subtle, wrap: true);
                card.Primary = PillButton(cardRect, "保存到此槽", "保存到此槽", 10f, 55f, 206f, 29f, () => _town.Save(slot), 13, CozyUiTheme.PositiveGreen);
                var saveLbl = card.Primary.GetComponentInChildren<Text>();
                if (saveLbl != null) saveLbl.color = Color.white;
                card.Delete = PillButton(cardRect, "删除", "删除", 224f, 55f, 90f, 29f, () => ConfirmDelete(slot), 12);
                _saveCards[i] = card;
            }
        }

        private void BuildLoad()
        {
            RectTransform root = Drawer(Panel.Load, "读取存档", TopLeft, 16f, 348, 452);
            for (int i = 0; i < _loadCards.Length; i++)
            {
                string slot = TownS7Controller.SlotKeys[i];
                var card = new SaveCard();
                card.Background = CardBox(root, "Load_" + slot, 12f, 48f + 99f * i, 324f, 92f, i % 2 == 0 ? Card : Cream);
                RectTransform cardRect = (RectTransform)card.Background.transform;
                Label(cardRect, "槽位名", TownS7Controller.SlotLabel(slot), 10f, 3f, 160f, 24f, 15, Ink, TextAnchor.MiddleLeft, true);
                card.Details = Label(cardRect, "详情", string.Empty, 10f, 26f, 304f, 26f, 12, Subtle, wrap: true);
                card.Primary = PillButton(cardRect, "读取存档", "读取存档", 10f, 55f, 126f, 29f, () => _town.Load(slot), 13, CozyUiTheme.AccentSky);
                card.Delete = PillButton(cardRect, "删除", "删除", 144f, 55f, 76f, 29f, () => ConfirmDelete(slot), 12);
                card.Recover = PillButton(cardRect, "恢复备份", "恢复备份", 226f, 55f, 88f, 29f, () => _town.RecoverBackup(slot), 12);
                _loadCards[i] = card;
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
            RectTransform root = Drawer(Panel.Inspector, "建筑检视", TopRight, -329f, 313, 380);
            _inspectTitle = Label(root, "标题", string.Empty, 13f, 46f, 287f, 30f, 18, Ink, TextAnchor.MiddleLeft, true);
            _inspectStatus = Label(root, "状态", string.Empty, 13f, 79f, 287f, 25f, 13, Ink);
            RectTransform track = (RectTransform)CardBox(root, "进度", 13f, 108f, 286f, 8f, Card).transform;
            _progress = CardBox(track, "进度值", 0f, 0f, 286f, 8f, Honey);
            Label(root, "外观", "外观", 13f, 126f, 48f, 31f, 13, Ink);
            for (int i = 0; i < _variants.Length; i++)
            {
                int index = i;
                _variants[i] = PillButton(root, "变体" + (char)('A' + index), ((char)('A' + index)).ToString(),
                    60f + 57f * i, 126f, 52f, 31f, () => _town.SetVariant(_inspected, index), 13);
            }

            _upgrade = PillButton(root, "升级", "升级", 13f, 166f, 96f, 32f, () => _town.Upgrade(_inspected), 13, Honey);
            _relocate = PillButton(root, "搬迁", "搬迁", 115f, 166f, 88f, 32f, () => _town.Relocate(_inspected), 13);
            PillButton(root, "拆除", "拆除", 209f, 166f, 90f, 32f, () => _town.Demolish(_inspected), 13);
            _inspectCosts = Label(root, "费用", string.Empty, 13f, 200f, 286f, 40f, 13, Subtle, TextAnchor.UpperLeft, false, true);
            _inspectJobs = Label(root, "岗位", string.Empty, 13f, 245f, 147f, 31f, 13, Ink);
            _unassign = CozyHudWidgets.CircleGlyphButton(root, "减员", "−", TopLeft, TopLeft, new Vector2(163f, -245f), 31f,
                Act(() => _town.Unassign(_inspected)), _iconSet);
            _assign = CozyHudWidgets.CircleGlyphButton(root, "增员", "+", TopLeft, TopLeft, new Vector2(202f, -245f), 31f,
                Act(() => _town.Assign(_inspected)), _iconSet);
            _fill = PillButton(root, "补满", "补满", 241f, 245f, 58f, 31f, () => _town.FillJobs(_inspected), 13);
            _recruit = PillButton(root, "招募团子", "招募团子", 13f, 288f, 140f, 32f, () => _town.Recruit(out _, _inspected), 13, Honey);
            _rally = PillButton(root, "召集团子", "召集团子", 159f, 288f, 140f, 32f, () => _town.Rally(_inspected), 13);
        }

        // ---------------------------------------------------------------------------------------
        // Resource tooltip (hover on a top bar resource item)
        // ---------------------------------------------------------------------------------------

        private void BuildTooltip()
        {
            _tooltipLayer = CozyHudWidgets.CreateStretched(_root, "TooltipLayer");
            Image panel = CozyHudWidgets.Panel(_tooltipLayer, "Tooltip", Center, new Vector2(0.5f, 1f), Vector2.zero,
                new Vector2(204f, 104f), null, true, true);
            _tooltip = (RectTransform)panel.transform;
            _blockers.Add(_tooltip);
            _tooltipTitle = Label(_tooltip, "名称", string.Empty, 12f, 8f, 66f, 24f, 15, Ink, TextAnchor.MiddleLeft, true);
            _tooltipNote = Label(_tooltip, "构成", string.Empty, 80f, 10f, 112f, 20f, 11, Subtle, TextAnchor.MiddleLeft);
            _tooltipStock = Label(_tooltip, "库存", string.Empty, 12f, 34f, 180f, 20f, 13, Ink, TextAnchor.MiddleLeft);
            _tooltipStats = Label(_tooltip, "产耗", string.Empty, 12f, 56f, 180f, 20f, 13, Ink, TextAnchor.MiddleLeft);
            _tooltipHint = Label(_tooltip, "窗口", string.Empty, 12f, 78f, 180f, 20f, 11, Subtle, TextAnchor.MiddleLeft);
            _tooltip.gameObject.SetActive(false);
        }

        private void ShowTooltip(int index)
        {
            if (_tooltip == null || index < 0 || index >= _resources.Length || _resources[index] == null) return;
            _hovered = index;
            _tooltip.gameObject.SetActive(true);
            _tooltip.SetAsLastSibling();
            PositionTooltip();
            RefreshTooltip();
        }

        private void HideTooltip(int index = -1)
        {
            if (_tooltip == null) return;
            if (index >= 0 && _hovered != index) return;
            _hovered = -1;
            if (_tooltip.gameObject.activeSelf) _tooltip.gameObject.SetActive(false);
        }

        private void PositionTooltip()
        {
            if (_hovered < 0 || _canvas == null || _tooltipLayer == null) return;
            RectTransform item = _resources[_hovered].Rect;
            var cam = _canvas.worldCamera;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam,
                item.TransformPoint(new Vector3(item.rect.width * 0.5f, -item.rect.height, 0f)));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_tooltipLayer, screen, cam, out Vector2 local);
            float half = _tooltipLayer.rect.width * 0.5f;
            float tooltipHalf = _tooltip.sizeDelta.x * 0.5f;
            local.x = Mathf.Clamp(local.x, -half + tooltipHalf + 8f, half - tooltipHalf - 8f);
            _tooltip.anchoredPosition = local + new Vector2(0f, -8f);
        }

        private void RefreshTooltip()
        {
            if (_tooltip == null || _hovered < 0 || !_tooltip.gameObject.activeSelf) return;
            var entry = _resources[_hovered];
            var economy = _town.Economy;
            var inventory = economy.Inventory;
            int amount = 0, capacity = 0, produced = 0, consumed = 0;
            foreach (var type in entry.Types)
            {
                amount += economy.GetAmount(type);
                capacity += economy.GetCapacity(type);
                produced += inventory.GetTotalProduced(type);
                consumed += inventory.GetTotalConsumed(type);
            }

            produced -= entry.BaseProduced;
            consumed -= entry.BaseConsumed;

            _tooltipTitle.text = entry.Name;
            _tooltipNote.text = entry.Note;
            _tooltipStock.text = $"库存  {amount} / {capacity}";
            bool ready = _statsSeconds >= StatsMinSeconds;
            _tooltipStats.text = ready
                ? $"产出 +{produced} · 消耗 {consumed} · 净 {Signed(produced - consumed)}"
                : "净产耗  暂无统计";
            _tooltipHint.text = ready
                ? $"以上为近 {Mathf.RoundToInt(_statsSeconds)} 秒实测（读档后重新统计）"
                : "统计窗口不足 5 秒";
        }

        private static string Signed(int value) => value > 0 ? "+" + value : value.ToString();

        // ---------------------------------------------------------------------------------------
        // System menu (gear): save management, real volume, real quality / fullscreen
        // ---------------------------------------------------------------------------------------

        private void BuildSystemMenu()
        {
            _systemMenu = Block(_root, "系统菜单", TopRight, TopRight, new Vector2(-16f, -PanelTop), new Vector2(280f, 214f));
            Image header = CozyHudWidgets.Card(_systemMenu, "标题", TopLeft, TopLeft, new Vector2(5f, -5f), new Vector2(270f, 34f), Cocoa, false, false);
            RectTransform headerRect = (RectTransform)header.transform;
            Label(headerRect, "标题文本", "系统设置", 12f, 0f, 200f, 34f, 16, HeaderText, TextAnchor.MiddleLeft, true);
            CozyHudWidgets.CircleIconButton(headerRect, "关闭", CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Close),
                TopLeft, TopLeft, new Vector2(240f, -3f), 28f, ToggleSystemMenu, _iconSet, Cream);

            CozyHudWidgets.IconPillButton(_systemMenu, "保存游戏", "保存游戏", CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.SaveDisk),
                TopLeft, TopLeft, new Vector2(12f, -48f), new Vector2(124f, 32f),
                Act(() =>
                {
                    CloseSystemMenu();
                    SetPanelOpen(Panel.Saves, true);
                }), _iconSet, 13);
            CozyHudWidgets.IconPillButton(_systemMenu, "读取存档", "读取存档", CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.SaveDisk),
                TopLeft, TopLeft, new Vector2(144f, -48f), new Vector2(124f, 32f),
                Act(() =>
                {
                    CloseSystemMenu();
                    SetPanelOpen(Panel.Load, true);
                }), _iconSet, 13);

            Label(_systemMenu, "音量标签", "音量", 14f, 90f, 40f, 24f, 13, Ink);
            _volumeSlider = CozyHudWidgets.CreateSlider(_systemMenu, "音量条", TopLeft, TopLeft, new Vector2(58f, -96f),
                new Vector2(150f, 14f), AudioListener.volume, value =>
                {
                    AudioListener.volume = value;
                    RefreshSystemMenu();
                });
            _volumeText = Label(_systemMenu, "音量值", "100%", 214f, 90f, 54f, 24f, 13, Ink, TextAnchor.MiddleRight, true);

            Label(_systemMenu, "画质标签", "画质", 14f, 130f, 40f, 24f, 13, Ink);
            _qualityPrev = CozyHudWidgets.CircleGlyphButton(_systemMenu, "画质上一档", "‹", TopLeft, TopLeft, new Vector2(58f, -130f), 24f,
                Act(() => ChangeQuality(-1)), _iconSet);
            _qualityText = Label(_systemMenu, "画质值", string.Empty, 88f, 130f, 126f, 24f, 12, Ink, TextAnchor.MiddleCenter, true);
            _qualityNext = CozyHudWidgets.CircleGlyphButton(_systemMenu, "画质下一档", "›", TopLeft, TopLeft, new Vector2(220f, -130f), 24f,
                Act(() => ChangeQuality(1)), _iconSet);

            _fullscreenButton = PillButton(_systemMenu, "全屏", "全屏：关", 12f, 168f, 256f, 32f, Act(ToggleFullscreen), 13);
            _systemMenu.gameObject.SetActive(false);
        }

        public Action OnGearClickedOverride;

        private void ToggleSystemMenu()
        {
            if (OnGearClickedOverride != null)
            {
                OnGearClickedOverride.Invoke();
                return;
            }
            if (_systemMenu == null) return;
            bool open = !_systemMenu.gameObject.activeSelf;
            if (open)
            {
                CloseDrawerInternal(Panel.Saves);
                CloseDrawerInternal(Panel.Load);
                CloseDrawerInternal(Panel.Milestones);
            }

            _systemMenu.gameObject.SetActive(open);
            Refresh();
        }

        private void CloseSystemMenu()
        {
            if (_systemMenu != null && _systemMenu.gameObject.activeSelf) _systemMenu.gameObject.SetActive(false);
        }

        private bool IsSystemMenuOpen => _systemMenu != null && _systemMenu.gameObject.activeSelf;

        private void RefreshSystemMenu()
        {
            if (_systemMenu == null || !_systemMenu.gameObject.activeSelf) return;
            if (_volumeSlider != null && !Mathf.Approximately(_volumeSlider.value, AudioListener.volume))
            {
                _volumeSlider.SetValueWithoutNotify(AudioListener.volume);
            }

            _volumeText.text = $"{Mathf.RoundToInt(AudioListener.volume * 100f)}%";
            int count = QualitySettings.names.Length;
            _qualityText.text = count == 0 ? "默认画质" : QualitySettings.names[Mathf.Clamp(QualitySettings.GetQualityLevel(), 0, count - 1)];
            _qualityPrev.interactable = _qualityNext.interactable = count > 1;
            _fullscreenButton.GetComponentInChildren<Text>().text = Screen.fullScreen ? "全屏：开" : "全屏：关";
            CozyHudWidgets.SetButtonTint(_fullscreenButton, Screen.fullScreen ? Honey : Card);
        }

        private void ChangeQuality(int delta)
        {
            int count = QualitySettings.names.Length;
            if (count <= 1) return;
            int current = Mathf.Clamp(QualitySettings.GetQualityLevel(), 0, count - 1);
            QualitySettings.SetQualityLevel((current + delta + count) % count, true);
        }

        private void ToggleFullscreen() => Screen.fullScreen = !Screen.fullScreen;

        // ---------------------------------------------------------------------------------------
        // Panel refresh
        // ---------------------------------------------------------------------------------------

        private void RefreshPanels()
        {
            foreach (var entry in _panelButtons) CozyHudWidgets.SetButtonTint(entry.Value, IsOpen(entry.Key) ? Honey : Card);
            if (_populationButton != null) CozyHudWidgets.SetButtonTint(_populationButton, IsOpen(Panel.Overview) ? Honey : Card);

            if (IsOpen(Panel.Warehouse))
            {
                for (int i = 0; i < _stock.Length; i++)
                {
                    if (_stock[i] == null) continue;
                    var type = (TownResourceType)i;
                    _stock[i].text = $"{ResourceAmount.GetDisplayName(type)}  {_town.Economy.GetAmount(type)} / {_town.Economy.GetCapacity(type)}";
                }
            }

            if (IsOpen(Panel.Milestones)) RefreshMilestones();
            if (IsOpen(Panel.Orders)) RefreshOrders();
            if (IsOpen(Panel.Overview)) RefreshOverview();
            if (IsOpen(Panel.Saves) || IsOpen(Panel.Load)) RefreshSlots();
            RefreshInspector();
        }

        private void RefreshMilestones()
        {
            var economy = _town.Economy;
            int star = economy.CurrentStarLevel;
            economy.GetCurrentStarGoals(_goals);
            while (_goalCards.Count < _goals.Count) _goalCards.Add(BuildMilestoneGoalCard(_goalCards.Count));

            int done = 0;
            for (int i = 0; i < _goalCards.Count; i++)
            {
                var card = _goalCards[i];
                bool visible = i < _goals.Count;
                card.Background.gameObject.SetActive(visible);
                if (!visible) continue;

                var goal = _goals[i];
                if (goal.Done) done++;
                card.Background.color = goal.Done ? MilestoneComplete : MilestonePending;
                card.StatusBadge.color = goal.Done ? CozyUiTheme.PositiveGreen : MilestoneApricot;
                card.Status.text = goal.Done ? "已完成" : "待完成";
                card.Status.color = goal.Done ? HeaderText : Ink;
                card.Goal.text = goal.Label;
                card.Detail.text = goal.Detail;
                card.Detail.color = goal.Done ? MilestoneMintInk : MilestoneCaramel;
            }

            float contentHeight = Mathf.Max(0f, _goals.Count * (MilestoneRowHeight + MilestoneRowGap) - MilestoneRowGap);
            float listHeight = Mathf.Min(contentHeight, MilestoneListHeight);
            _goalScroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentHeight);
            _goalScroll.viewport.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, listHeight);
            bool canScroll = contentHeight > listHeight;
            _goalScroll.vertical = canScroll;
            _goalScrollbar.gameObject.SetActive(canScroll);
            if (_displayedGoalStar != star || !canScroll)
            {
                _goalScroll.StopMovement();
                _goalScroll.content.anchoredPosition = Vector2.zero;
                _displayedGoalStar = star;
            }
            _zoneCard.anchoredPosition = new Vector2(14f, -(MilestoneListTop + listHeight + 6f));

            int pending = _goals.Count - done;
            bool allDone = pending == 0;
            _milestoneStar.text = $"当前 {star}★";
            _milestoneProgress.text = allDone ? $"全部完成 {done}/{_goals.Count}" : $"已完成 {done} / {_goals.Count}";
            _milestoneProgressBadge.color = allDone ? CozyUiTheme.PositiveGreen : MilestoneApricot;
            _milestoneProgress.color = allDone ? HeaderText : MilestoneCaramel;

            bool maxStar = star >= economy.MaxStarLevel;
            // The economy still handles early clicks so the player gets the existing feedback.
            _promote.interactable = !maxStar;
            CozyHudWidgets.SetButtonTint(_promote, allDone ? CozyUiTheme.PositiveGreen : Honey);
            _promote.GetComponentInChildren<Text>().color = allDone ? HeaderText : Ink;
            _promoteHint.text = maxStar ? "已达最高星级" : allDone ? "目标全部完成，可以晋升" : $"还有 {pending} 项目标未完成";
            _promoteHint.color = allDone && !maxStar ? MilestoneMintInk : Subtle;

            var grid = _town.GridBuilding;
            bool canUnlock = grid.CanUnlockNextZone(out int next, out string reason);
            _unlock.interactable = grid.UnlockedTier < grid.MaxTier;
            CozyHudWidgets.SetButtonTint(_unlock, canUnlock ? CozyUiTheme.AccentSky : MilestonePending);
            _zoneDetails.gameObject.SetActive(next != 0);
            _zonesComplete.gameObject.SetActive(next == 0);
            if (next == 0) return;

            economy.CanAffordZoneUnlock(next, out int requiredStar, out var cost, out _);
            _zoneTitle.text = grid.GetZoneDisplayName(next);
            _zoneStatus.text = canUnlock ? "可解锁" : "未达成";
            _zoneStatusBadge.color = canUnlock ? CozyUiTheme.PositiveGreen : NoticeWarning;
            _zoneStatus.color = canUnlock ? HeaderText : MilestoneCaramel;
            _zoneRequirements.text = cost.Length > 0 ? $"需求：{requiredStar}★ · {FormatResources(cost)}" : $"需求：{requiredStar}★";
            _zoneHint.text = canUnlock ? "已满足全部解锁条件，点击下方立即拓展！" :
                star < requiredStar ? $"当前需先将小镇晋升至 {requiredStar}★" : reason;
            _zoneHint.color = canUnlock ? MilestoneMintInk : Subtle;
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
                {
                    requirements.Add($"{ResourceAmount.GetDisplayName(item.resource)} {economy.GetAmount(item.resource)}/{item.amount}");
                }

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
            foreach (var worker in _workers)
            {
                if (!TownBuildingRegistry.IsAlive(worker.AssignedBuilding)) idle++;
            }

            _overviewSummary.text = $"{_buildings.Count} 栋建筑 · {_workers.Count} 位员工 · {idle} 空闲";
            CozyHudWidgets.SetButtonTint(_showBuildings, _workerView ? Card : Honey);
            CozyHudWidgets.SetButtonTint(_showWorkers, _workerView ? Honey : Card);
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
                    bool assigned = TownBuildingRegistry.IsAlive(worker.AssignedBuilding);
                    row.Title.text = worker.DisplayName + "  ·  " + WorkerState(worker.AIStateName);
                    row.Details.text = (assigned ? worker.AssignedBuilding.DisplayName : "待分配") +
                        $"    饱腹 {worker.Satiety:0}  体力 {worker.Stamina:0}  心情 {worker.Mood:0}";
                    row.Badge.text = assigned ? "在岗" : "空闲";
                    row.BadgeBackground.color = assigned ? CozyUiTheme.PositiveGreen : CozyUiTheme.PillDivider;
                    row.Badge.color = assigned ? HeaderText : Ink;
                }
                else
                {
                    var building = _buildings[index];
                    row.Building = building.Building;
                    row.Title.text = $"{building.DisplayName} · Lv{building.Level}";
                    string status = building.ActiveWorkerCount > 0 && building.StatusText == "无在岗团子" ? "等待结算" : building.StatusText;
                    row.Details.text = $"{building.AssignedWorkerCount}/{building.MaxWorkers} 岗位 · {status}";
                    row.Badge.text = $"{building.ActiveWorkerCount} 在岗";
                    row.BadgeBackground.color = building.ActiveWorkerCount > 0 ? CozyUiTheme.PositiveGreen : CozyUiTheme.PillDivider;
                    row.Badge.color = building.ActiveWorkerCount > 0 ? HeaderText : Ink;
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
            bool saveOpen = IsOpen(Panel.Saves);
            bool loadOpen = IsOpen(Panel.Load);
            if (!saveOpen && !loadOpen) return;

            for (int i = 0; i < TownS7Controller.SlotKeys.Count; i++)
            {
                string key = TownS7Controller.SlotKeys[i];
                var info = _town.Storage.InspectSlot(key);
                bool hasBak = _town.Storage.HasBackup(key);
                string time = DateTimeOffset.TryParse(info.savedAtUtc, out var savedAt) ? savedAt.ToLocalTime().ToString("MM-dd HH:mm") : "时间未知";
                string detailText = !info.exists ? "空槽" : info.isCorrupted ? "存档损坏 · 可尝试恢复备份" :
                    $"{time}  ·  {info.starLevel}★ / 片区 {info.unlockedZoneTier}  ·  {info.buildingCount} 栋 / {info.populationCount} 人";
                Color detailColor = info.isCorrupted ? SoftRed : Subtle;
                Color bgColor = info.exists ? (i % 2 == 0 ? Card : Cream) : EmptySlot;
                bool pendingDel = _deletePending == key;

                if (saveOpen && i < _saveCards.Length && _saveCards[i] != null)
                {
                    var card = _saveCards[i];
                    card.Details.text = detailText;
                    card.Details.color = detailColor;
                    card.Background.color = bgColor;
                    card.Primary.GetComponentInChildren<Text>().text = info.exists ? "覆盖保存" : "保存到此槽";
                    card.Delete.interactable = info.exists || hasBak;
                    card.Delete.GetComponentInChildren<Text>().text = pendingDel ? "确认删除" : "删除";
                    CozyHudWidgets.SetButtonTint(card.Delete, pendingDel ? SoftRed : Card);
                }

                if (loadOpen && i < _loadCards.Length && _loadCards[i] != null)
                {
                    var card = _loadCards[i];
                    card.Details.text = detailText;
                    card.Details.color = detailColor;
                    card.Background.color = bgColor;
                    bool canLoad = info.exists && !info.isCorrupted;
                    card.Primary.interactable = canLoad;
                    CozyHudWidgets.SetButtonTint(card.Primary, canLoad ? CozyUiTheme.AccentSky : Card);
                    card.Delete.interactable = info.exists || hasBak;
                    card.Delete.GetComponentInChildren<Text>().text = pendingDel ? "确认删除" : "删除";
                    CozyHudWidgets.SetButtonTint(card.Delete, pendingDel ? SoftRed : Card);
                    if (card.Recover != null)
                    {
                        card.Recover.gameObject.SetActive(hasBak);
                        card.Recover.interactable = hasBak;
                    }
                }
            }
        }

        private void RefreshInspector()
        {
            var building = _town.GridBuilding.SelectedBuilding;
            if (_inspected != building) _inspectorDismissed = false;
            _inspected = building;
            bool visible = building != null && !_inspectorDismissed && !IsOpen(Panel.Saves) && !IsOpen(Panel.Load) && !IsOpen(Panel.Milestones) && !IsSystemMenuOpen;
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
                CozyHudWidgets.SetButtonTint(_variants[i], i == building.CurrentVariant ? Honey : Card);
                _variants[i].interactable = building.IsConstructed;
            }

            bool isWonder = building.BuildingId == "B_DreamFerrisWheel";
            _upgrade.interactable = !isWonder && building.IsConstructed && building.CurrentLevel < 4;
            _upgrade.GetComponentInChildren<Text>().text = isWonder
                ? "请至奇观面板推进"
                : (building.CurrentLevel == 4 ? "Lv4 已满级" : $"升至 Lv{building.CurrentLevel + 1}");
            _relocate.interactable = building.IsConstructed;
            _inspectCosts.text = isWonder || building.CurrentLevel == 4 ? string.Empty : "升级费用  " + FormatResources(economy.GetUpgradeStepCost(building.BuildingId, building.CurrentLevel + 1));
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
