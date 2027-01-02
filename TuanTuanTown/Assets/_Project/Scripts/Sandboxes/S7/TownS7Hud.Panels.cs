using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;
using UnityEngine.UI;
using J = TuanTuanTown.UIAudioPolish.JournalUi;

namespace TuanTuanTown.Sandbox.S7
{
    public sealed partial class TownS7Hud
    {
        private const float OverviewPanelWidth = 420f;
        private const float OverviewPanelHeight = 368f;
        private const float OverviewRowHeight = 54f;
        private const float OverviewRowGap = 6f;
        private const float OverviewViewportWidth = 388f;
        private const float OverviewViewportHeight = 208f;
        private const float OverviewCardInsetX = 3f;
        private const float OverviewCardWidth = OverviewViewportWidth - OverviewCardInsetX * 2f;
        private const float OverviewStatBarWidth = 72f;
        private const int VisibleMilestoneGoals = 4;
        private const float MilestonePanelWidth = 398f;
        private const float MilestoneCardWidth = 370f;
        private const float MilestoneRowHeight = 36f;
        private const float MilestoneRowGap = 4f;
        private const float MilestoneListTop = 52f;
        private const float MilestoneListHeight = VisibleMilestoneGoals * (MilestoneRowHeight + MilestoneRowGap) - MilestoneRowGap;
        private const float WarehousePanelWidth = 402f;
        private const float WarehouseCellWidth = 186f;
        private const float WarehouseCellHeight = 26f;
        private const float WarehouseRowStep = 29f;
        private const float WarehouseTooltipWidth = 280f;
        private static readonly Color MilestoneCream = CozyUiTheme.FromHex("#FFF3D9");
        private static readonly Color MilestoneComplete = CozyUiTheme.FromHex("#EEFBF2");
        private static readonly Color MilestonePending = CozyUiTheme.FromHex("#FFFBF3");
        private static readonly Color MilestoneApricot = CozyUiTheme.FromHex("#FFE8BC");
        private static readonly Color MilestoneMintInk = CozyUiTheme.FromHex("#27704B");
        private static readonly Color MilestoneCaramel = CozyUiTheme.FromHex("#955A25");
        private static readonly Color WarehouseHoverTint = CozyUiTheme.FromHex("#FFEFC9");
        private static readonly Color SourceTagBg = CozyUiTheme.FromHex("#DCF3E4");
        private static readonly Color UsageTagBg = CozyUiTheme.FromHex("#FFEBC7");
        private static readonly Color AlertCoralBg = CozyUiTheme.FromHex("#FFE0E0");
        private static readonly Color AlertCoralInk = CozyUiTheme.FromHex("#B5383C");
        private static readonly Color SkyTagBg = CozyUiTheme.FromHex("#DFF2FF");
        private static readonly Color SkyTagInk = CozyUiTheme.FromHex("#2C628F");
        private static readonly Color StepperTrackBg = CozyUiTheme.FromHex("#F3E7D3");
        private readonly List<MilestoneGoalEntry> _goals = new List<MilestoneGoalEntry>();
        private readonly List<MilestoneGoalCard> _goalCards = new List<MilestoneGoalCard>(VisibleMilestoneGoals);
        private readonly List<CaravanOrderEntry> _orders = new List<CaravanOrderEntry>();
        private readonly List<OverviewBuildingRow> _buildings = new List<OverviewBuildingRow>();
        private readonly List<OverviewBuildingRow> _workplaceRows = new List<OverviewBuildingRow>();
        private readonly List<OverviewBuildingRow> _facilityRows = new List<OverviewBuildingRow>();
        private readonly List<ITownWorkerInfo> _workers = new List<ITownWorkerInfo>();
        private readonly Dictionary<string, Sprite> _buildingThumbnailCache = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private readonly WarehouseRowUi[] _stockRows = new WarehouseRowUi[ResourceInventory.ResourceCount];
        private readonly OrderCard[] _orderCards = new OrderCard[CaravanOrderManager.MaxActiveOrders];
        private readonly List<RosterRow> _rosterRows = new List<RosterRow>(16);
        private readonly SaveCard[] _saveCards = new SaveCard[4];
        private readonly SaveCard[] _loadCards = new SaveCard[4];
        private readonly Dictionary<Panel, LeftDrawerSlide> _leftDrawerSlides = new Dictionary<Panel, LeftDrawerSlide>();
        private readonly Button[] _variants = new Button[4];
        private Text _ordersSummary, _overviewSummary, _overviewIdleText, _inspectTitle, _inspectStatus, _inspectJobs, _inspectCosts, _inspectSynergy;
        private Image _overviewIdleBg;
        private Text _milestoneStar, _milestoneProgress, _promoteHint, _zoneTitle, _zoneStatus, _zoneRequirements, _zoneHint, _zonesComplete;
        private Text _tooltipTitle, _tooltipNote, _tooltipStock, _tooltipStats, _tooltipHint;
        private ILayoutElement _tooltipTitleMetrics, _tooltipNoteMetrics, _tooltipStockMetrics, _tooltipStatsMetrics, _tooltipHintMetrics, _inspectCostsMetrics;
        private RectTransform _warehouseTooltip;
        private Image _warehouseTipTierBg;
        private Text _warehouseTipTitle, _warehouseTipTier, _warehouseTipStock, _warehouseTipSource, _warehouseTipUsage;
        private ILayoutElement _warehouseTipSourceMetrics, _warehouseTipUsageMetrics;
        private RectTransform _warehouseTipUsageBlock;
        private int _hoveredWarehouseResource = -1;
        private Image _milestoneProgressBadge, _zoneStatusBadge;
        private RectTransform _zoneCard, _zoneDetails;
        private CozyScrollRect _goalScroll, _overviewScroll;
        private Scrollbar _goalScrollbar, _overviewScrollbar;
        private int _displayedGoalStar;
        private float _leftDrawerTop = PanelTop;
        private Text _volumeText, _qualityText;
        private Button _ordersRefresh, _showBuildings, _showFacilities, _showWorkers, _upgrade, _assign, _unassign, _fill, _relocate, _demolish, _recruit, _rally, _overviewRecruit;
        private PlacedBuildingInstance _demolishConfirmBuilding;
        private float _demolishConfirmUntil;
        private Text _overviewRecruitLabel;
        private Button _promote, _unlock, _fullscreenButton, _qualityPrev, _qualityNext;
        private Image _progress;
        private Slider _volumeSlider;
        private RectTransform _tooltipLayer, _tooltip, _systemMenu, _hoveredRecruitTarget;
        private int _hovered = -1;
        private PlacedBuildingInstance _inspected;
        public System.Action<ITownBuilding> OpenWonderBuilding { get; set; }
        private bool _inspectorDismissed;
        private OverviewTab _overviewTab = OverviewTab.Workplaces;
        private string _deletePending;

        private enum OverviewTab
        {
            Workplaces = 0,
            Facilities = 1,
            Workers = 2
        }

        private sealed class WarehouseRowUi
        {
            public TownResourceType Resource;
            public RectTransform Rect;
            public Image Background;
            public Color BaseColor;
            public Text Name;
            public Text Current;
            public Text Slash;
            public Text Capacity;
        }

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
            public bool Individual;
            public RectTransform Root;
            public Image CardBackground, AccentBar, ThumbFrame, ThumbIcon, BadgeBackground;
            public Text Title, Details, Badge;
            public RectTransform StepperRoot;
            public Text SlotCountText;
            public Image SlotFillBar;
            public Button Add, Remove;
            public Image FacilityPillBg;
            public Text FacilityPillText;
            public RectTransform WorkerStatsRoot;
            public readonly Image[] StatFills = new Image[3];
            public readonly Text[] StatValues = new Text[3];
            public Button FocusButton;
            public ITownBuilding Building;
            public ITownWorkerInfo Worker;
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
            public CanvasGroup Group;
            public float TargetX;
            public float TargetY;
            public float SlideDistance;
            public Vector3 BaseScale = Vector3.one;
            public float Progress; // 0 = hidden, 1 = fully open
            public bool TargetOpen;
            public bool Animating;
            public bool SkipFirstFrame;
        }

        public event Action<Panel> PanelOpened;
        public float LeftDrawerTop => _leftDrawerTop;

        /// <summary>
        /// Sets the vertical top offset (in 1280x720 reference pixels) where all left-edge drawers sit,
        /// allowing S8/S9 top-left status pills (time/weather &amp; wonder bar) to remain completely unobstructed.
        /// </summary>
        public void SetLeftDrawerTop(float top)
        {
            _leftDrawerTop = Mathf.Max(PanelTop, top);
            foreach (var kv in _leftDrawerSlides)
            {
                var slide = kv.Value;
                if (slide == null || slide.Rect == null) continue;
                if (_journal && kv.Key == Panel.Milestones) continue;
                if (_journal) slide.Rect.localScale = slide.BaseScale = Vector3.one * JournalUi.Scale;
                slide.TargetY = -_leftDrawerTop;
                Vector2 pos = slide.Rect.anchoredPosition;
                pos.y = slide.TargetY;
                slide.Rect.anchoredPosition = pos;
            }
        }

        // ---------------------------------------------------------------------------------------
        // Drawer shell & smooth left-edge slide-fade animation (zero overshoot, zero height jump)
        // ---------------------------------------------------------------------------------------

        private RectTransform Drawer(Panel panel, string title, Vector2 anchor, float x, int width, int height)
        {
            float topY = anchor == TopLeft ? _leftDrawerTop : PanelTop;
            RectTransform root = _journal
                ? JournalUi.Box(_root, title, "paper", x, topY, width, height, true, anchor).rectTransform
                : Block(_root, title, anchor, anchor, new Vector2(x, -topY), new Vector2(width, height));
            if (_journal) RegisterExternalBlocker(root);
            _panels[panel] = root;
            if (_journal)
            {
                JournalUi.Text(root, _iconSet, title, 17, 5, width - 68, 32, 18, JournalUi.Ink, TextAnchor.MiddleLeft);
                var close = JournalUi.Button(root, "关闭", () => SetPanelOpen(panel, false), width - 40, 7, 28, 28);
                JournalUi.Icon(close.transform, "x", 5, 5, 18, JournalUi.Ink);
            }
            else CozyHudWidgets.RibbonHeader(root, title, width - 20f, 32f,
                () => SetPanelOpen(panel, false), _iconSet);
            root.gameObject.SetActive(false);
            if (anchor == TopLeft) RegisterLeftDrawerSlide(panel, root, x, -topY, width);
            return root;
        }

        private void RegisterLeftDrawerSlide(Panel panel, RectTransform root, float targetX, float targetY, float width)
        {
            CanvasGroup group = root.GetComponent<CanvasGroup>();
            if (group == null) group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            _leftDrawerSlides[panel] = new LeftDrawerSlide
            {
                Rect = root,
                Group = group,
                TargetX = targetX,
                TargetY = targetY,
                SlideDistance = Mathf.Clamp(width * 0.34f, 96f, 148f),
                Progress = 0f,
                TargetOpen = false,
                Animating = false,
                SkipFirstFrame = false
            };
        }

        public bool IsOpen(Panel panel)
        {
            if (_leftDrawerSlides.TryGetValue(panel, out var slide))
                return slide.TargetOpen && slide.Rect != null && slide.Rect.gameObject.activeSelf;
            return _panels.TryGetValue(panel, out var rect) && rect.gameObject.activeSelf;
        }

        public void SetPanelOpen(Panel panel, bool open)
        {
            if (!_panels.TryGetValue(panel, out var root)) return;
            if (panel == Panel.Milestones && open) _planTier = 0;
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
            if (panel == Panel.Warehouse && !open) HideWarehouseTooltip();

            if (_leftDrawerSlides.TryGetValue(panel, out var slide))
            {
                slide.TargetOpen = open;
                if (open)
                {
                    root.gameObject.SetActive(true);
                    root.SetAsLastSibling();
                    root.localScale = slide.BaseScale;
                    if (Application.isPlaying)
                    {
                        if (!slide.Animating) slide.Progress = 0f;
                        slide.Animating = true;
                        slide.SkipFirstFrame = true;
                        slide.Group.interactable = true;
                        slide.Group.blocksRaycasts = true;
                        ApplyLeftDrawerVisual(slide, opening: true);
                    }
                    else
                    {
                        slide.Progress = 1f;
                        slide.Animating = false;
                        slide.SkipFirstFrame = false;
                        slide.Group.alpha = 1f;
                        slide.Group.interactable = true;
                        slide.Group.blocksRaycasts = true;
                        root.anchoredPosition = new Vector2(slide.TargetX, slide.TargetY);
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

            if (open)
            {
                PanelOpened?.Invoke(panel);
                EventBus.Publish(new HudPanelOpenedEvent(panel.ToString()));
            }
            Refresh();
        }

        public bool CloseAllLeftDrawers()
        {
            bool any = false;
            HideWarehouseTooltip();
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
            if (panel == Panel.Warehouse) HideWarehouseTooltip();
            if (!_panels.TryGetValue(panel, out var root)) return;
            if (_leftDrawerSlides.TryGetValue(panel, out var slide))
            {
                slide.TargetOpen = false;
                if (slide.Group != null)
                {
                    slide.Group.interactable = false;
                    slide.Group.blocksRaycasts = false;
                }
                if (Application.isPlaying && root.gameObject.activeSelf)
                {
                    slide.Animating = true;
                    slide.SkipFirstFrame = false;
                }
                else
                {
                    slide.Animating = false;
                    slide.Progress = 0f;
                    slide.SkipFirstFrame = false;
                    if (slide.Group != null) slide.Group.alpha = 0f;
                    root.anchoredPosition = new Vector2(slide.TargetX - slide.SlideDistance, slide.TargetY);
                    root.localScale = slide.BaseScale;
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
            float dt = Mathf.Clamp(delta, 0f, 0.033f);
            if (dt <= 0f) return;

            const float openDuration = 0.22f;
            const float closeDuration = 0.16f;

            foreach (var kv in _leftDrawerSlides)
            {
                var s = kv.Value;
                if (!s.Animating || s.Rect == null) continue;

                // Skip the click-frame layout/glyph spike so frame 1 always glides smoothly from progress 0.
                if (s.SkipFirstFrame)
                {
                    s.SkipFirstFrame = false;
                    continue;
                }

                s.Rect.localScale = s.BaseScale;
                if (s.TargetOpen)
                {
                    s.Progress = Mathf.MoveTowards(s.Progress, 1f, dt / openDuration);
                    ApplyLeftDrawerVisual(s, opening: true);
                    if (s.Progress >= 0.999f)
                    {
                        s.Progress = 1f;
                        s.Animating = false;
                        s.Rect.anchoredPosition = new Vector2(s.TargetX, s.TargetY);
                        if (s.Group != null) s.Group.alpha = 1f;
                    }
                }
                else
                {
                    s.Progress = Mathf.MoveTowards(s.Progress, 0f, dt / closeDuration);
                    ApplyLeftDrawerVisual(s, opening: false);
                    if (s.Progress <= 0.001f)
                    {
                        s.Progress = 0f;
                        s.Animating = false;
                        if (s.Group != null) s.Group.alpha = 0f;
                        s.Rect.anchoredPosition = new Vector2(s.TargetX - s.SlideDistance, s.TargetY);
                        s.Rect.gameObject.SetActive(false);
                    }
                }
            }
        }

        private static void ApplyLeftDrawerVisual(LeftDrawerSlide s, bool opening)
        {
            float p = Mathf.Clamp01(s.Progress);
            float inv = 1f - p;
            // Pure monotonic EaseOutQuart on open (zero overshoot, zero rebound), smooth EaseInQuad on close.
            float slideEase = opening ? (1f - inv * inv * inv * inv) : (p * p);
            float x = Mathf.Lerp(s.TargetX - s.SlideDistance, s.TargetX, slideEase);
            s.Rect.anchoredPosition = new Vector2(x, s.TargetY);
            s.Rect.localScale = s.BaseScale;
            if (s.Group != null)
            {
                float alphaT = opening ? Mathf.Clamp01(p / 0.65f) : p;
                s.Group.alpha = opening ? (1f - (1f - alphaT) * (1f - alphaT)) : (alphaT * alphaT);
            }
        }

        private void BuildPanels()
        {
            if (_journal)
            {
                BuildStockPage();
                BuildJournalGoals();
                BuildOrderPage();
                BuildStaffPage();
            }
            else
            {
                BuildWarehouse();
                BuildMilestones();
                BuildOrders();
                BuildOverview();
            }
            if (_journal)
            {
                BuildSavePage(false);
                BuildSavePage(true);
            }
            else
            {
                BuildSaves();
                BuildLoad();
            }
            BuildInspector();
            if (_town is S7IsolatedSandboxController sandbox)
            {
                RectTransform probe = Drawer(Panel.Sandbox, "S7 隔离探针", TopLeft, 14f, 334, 172);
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
            int height = Mathf.Max(250, 42 + rows * (int)WarehouseRowStep + 10);
            RectTransform root = Drawer(Panel.Warehouse, "仓库 · 全部资源", TopLeft, 12f, (int)WarehousePanelWidth, height);

            for (int i = 0; i < visibleCount && i < _stockRows.Length; i++)
            {
                float x = 12f + (i % 2) * (WarehouseCellWidth + 6f);
                float y = 42f + (i / 2) * WarehouseRowStep;
                Color baseColor = (i / 2) % 2 == 0 ? Card : Cream;
                Image cell = CardBox(root, "库存_" + ((TownResourceType)i), x, y, WarehouseCellWidth, WarehouseCellHeight, baseColor, raycast: true);
                RectTransform cellRect = cell.rectTransform;

                // Resource name followed directly by its inline icon (auto-decorated via TMP_SpriteAsset).
                Text nameLbl = Label(cellRect, "名称", ResourceAmount.GetDisplayName((TownResourceType)i), 8f, 0f, 92f, WarehouseCellHeight, 11, Ink, TextAnchor.MiddleLeft, true);
                Text curLbl = Label(cellRect, "数量", "0", 100f, 0f, 36f, WarehouseCellHeight, 11, Ink, TextAnchor.MiddleRight, true);
                Text slashLbl = Label(cellRect, "斜杠", "/", 137f, 0f, 8f, WarehouseCellHeight, 10, Subtle, TextAnchor.MiddleCenter);
                Text capLbl = Label(cellRect, "上限", "0", 146f, 0f, 36f, WarehouseCellHeight, 10, Subtle, TextAnchor.MiddleLeft);

                int captured = i;
                var relay = cell.gameObject.AddComponent<CozyHoverRelay>();
                relay.OnEnter = () => ShowWarehouseTooltip(captured);
                relay.OnExit = () => HideWarehouseTooltip(captured);

                _stockRows[i] = new WarehouseRowUi
                {
                    Resource = (TownResourceType)i,
                    Rect = cellRect,
                    Background = cell,
                    BaseColor = baseColor,
                    Name = nameLbl,
                    Current = curLbl,
                    Slash = slashLbl,
                    Capacity = capLbl
                };
            }
        }

        private void BuildMilestones()
        {
            const float panelHeight = 354f;
            RectTransform root = Block(_root, "星级与片区条件", TopLeft, TopLeft, new Vector2(12f, -_leftDrawerTop), new Vector2(MilestonePanelWidth, panelHeight));
            _panels[Panel.Milestones] = root;
            RegisterLeftDrawerSlide(Panel.Milestones, root, 12f, -_leftDrawerTop, MilestonePanelWidth);

            RectTransform summary = CardBox(root, "星级概览", 14f, 9f, MilestoneCardWidth, 38f, MilestoneCream).rectTransform;
            Image starBadge = Pill(summary, "当前星级", 8f, 7f, 68f, 24f, Honey, false);
            _milestoneStar = Label(starBadge.rectTransform, "星级", string.Empty, 3f, 0f, 62f, 24f, 12, Ink, TextAnchor.MiddleCenter, true);
            Label(summary, "经营目标标题", "星级经营目标", 82f, 0f, 134f, 38f, 16, Cocoa, TextAnchor.MiddleLeft, true);
            _milestoneProgressBadge = Pill(summary, "完成进度", 220f, 7f, 106f, 24f, MilestoneApricot, false);
            _milestoneProgress = Label(_milestoneProgressBadge.rectTransform, "进度", string.Empty, 3f, 0f, 100f, 24f, 12,
                MilestoneCaramel, TextAnchor.MiddleCenter, true, wrap: true);
            CozyHudWidgets.CircleIconButton(summary, "关闭", CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Close),
                TopRight, TopRight, new Vector2(-7f, -6f), 26f, () => SetPanelOpen(Panel.Milestones, false), _iconSet, HeaderText);

            RectTransform list = CozyHudWidgets.HitArea(root, "目标列表", TopLeft, TopLeft, new Vector2(14f, -MilestoneListTop),
                new Vector2(MilestoneCardWidth, MilestoneListHeight)).rectTransform;
            list.gameObject.AddComponent<RectMask2D>();
            _goalScroll = list.gameObject.AddComponent<CozyScrollRect>();
            _goalScroll.viewport = list;
            _goalScroll.content = CozyHudWidgets.CreateRect(list, "目标卡片", TopLeft, TopLeft, Vector2.zero, list.sizeDelta);
            _goalScroll.horizontal = false;
            _goalScroll.vertical = true;
            _goalScroll.movementType = ScrollRect.MovementType.Clamped;
            _goalScroll.WheelStepPixels = MilestoneRowHeight + MilestoneRowGap;

            Image track = CardBox(root, "目标滚动条", 388f, MilestoneListTop, 6f, MilestoneListHeight, CozyUiTheme.SoftRecess, true);
            RectTransform slidingArea = CozyHudWidgets.CreateStretched(track.rectTransform, "滑动区");
            Image handle = CardBox(slidingArea, "滑块", 0f, 0f, 0f, 0f, Honey, true);
            _goalScrollbar = track.gameObject.AddComponent<Scrollbar>();
            _goalScrollbar.handleRect = handle.rectTransform;
            _goalScrollbar.targetGraphic = handle;
            _goalScrollbar.direction = Scrollbar.Direction.BottomToTop;
            _goalScroll.verticalScrollbar = _goalScrollbar;

            _zoneCard = CardBox(root, "下一片区解锁", 14f, 214f, MilestoneCardWidth, 78f, MilestoneCream).rectTransform;
            _zoneDetails = CozyHudWidgets.CreateStretched(_zoneCard, "解锁条件");
            Image nextZone = Pill(_zoneDetails, "下一片区", 8f, 5f, 68f, 20f, CozyUiTheme.FromHex("#DFF2FF"), false);
            Label(nextZone.rectTransform, "标签", "下一片区", 2f, 0f, 64f, 20f, 11, Ink, TextAnchor.MiddleCenter, true);
            _zoneTitle = Label(_zoneDetails, "片区名称", string.Empty, 82f, 3f, 204f, 24f, 14, Cocoa, bold: true, wrap: true);
            _zoneStatusBadge = Pill(_zoneDetails, "解锁状态", 294f, 5f, 68f, 20f, NoticeWarning, false);
            _zoneStatus = Label(_zoneStatusBadge.rectTransform, "状态", string.Empty, 3f, 0f, 62f, 20f, 11, Cocoa, TextAnchor.MiddleCenter, true);
            _zoneRequirements = Label(_zoneDetails, "资源需求", string.Empty, 10f, 26f, 350f, 24f, 11, Ink, wrap: true);
            _zoneHint = Label(_zoneDetails, "解锁提示", string.Empty, 10f, 51f, 350f, 24f, 11, Subtle, wrap: true);
            _zonesComplete = Label(_zoneCard, "片区完成提示", "全部片区已解锁", 10f, 0f, 350f, 78f, 14,
                MilestoneMintInk, TextAnchor.MiddleCenter, true, wrap: true);

            _promote = MilestoneButton(root, "晋升星级", 14f, () => _town.TryPromoteStarLevel(), Honey);
            _unlock = MilestoneButton(root, "解锁下一片区", 204f, () => _town.TryUnlockNextZone(), MilestonePending);
            _promoteHint = Label(root, "晋升提示", string.Empty, 14f, 334f, MilestoneCardWidth, 17f, 11, Subtle, TextAnchor.MiddleCenter, wrap: true);
            root.gameObject.SetActive(false);
        }

        private Button MilestoneButton(RectTransform root, string title, float x, Action action, Color tint)
        {
            Button button = PillButton(root, title, title, x, 297f, 180f, 34f, action, 13, tint);
            ((Image)button.targetGraphic).sprite = CozyUiTheme.GetJellyRoundedSprite();
            CozyUiTheme.AttachShadow(button.gameObject, 0.16f, -2f);
            return button;
        }

        private MilestoneGoalCard BuildMilestoneGoalCard(int index)
        {
            const float insetX = 2f;
            float cardW = MilestoneCardWidth - insetX * 2f;
            Image background = CardBox(_goalScroll.content, "经营目标", insetX, 2f + index * (MilestoneRowHeight + MilestoneRowGap),
                cardW, MilestoneRowHeight, MilestonePending);
            RectTransform root = background.rectTransform;
            Image status = Pill(root, "完成状态", 6f, 7f, 58f, 22f, MilestoneApricot, false);
            Image detail = Pill(root, "目标进度", cardW - 76f, 6f, 70f, 24f, CozyUiTheme.SoftRecess, false);
            var card = new MilestoneGoalCard
            {
                Background = background,
                StatusBadge = status,
                Status = Label(status.rectTransform, "状态", string.Empty, 2f, 0f, 54f, 22f, 11, Ink, TextAnchor.MiddleCenter, true),
                Goal = Label(root, "目标名称", string.Empty, 68f, 2f, cardW - 148f, 32f, 12, Ink, wrap: true),
                Detail = Label(detail.rectTransform, "进度", string.Empty, 2f, 0f, 66f, 24f, 12, MilestoneCaramel, TextAnchor.MiddleCenter, true, wrap: true)
            };
            SetLayerRecursively(root, _root.gameObject.layer);
            return card;
        }

        private void BuildOrders()
        {
            RectTransform root = Drawer(Panel.Orders, "商队订单", TopLeft, 12f, 348, 354);
            _ordersSummary = Label(root, "摘要", string.Empty, 12f, 40f, 194f, 26f, 11, Ink, wrap: true);
            _ordersRefresh = PillButton(root, "手动刷新", "手动刷新", 212f, 40f, 124f, 26f, () => _town.RefreshOrders(), 12);
            for (int i = 0; i < _orderCards.Length; i++)
            {
                var card = new OrderCard();
                card.Root = (RectTransform)CardBox(root, "订单", 12f, 72f + i * 92f, 324f, 86f, i % 2 == 0 ? Card : Cream).transform;
                card.Title = Label(card.Root, "标题", string.Empty, 10f, 4f, 304f, 20f, 13, Ink, bold: true, wrap: true);
                card.Requirements = Label(card.Root, "需求", string.Empty, 10f, 24f, 304f, 28f, 11, Ink, TextAnchor.UpperLeft, wrap: true);
                card.Reward = Label(card.Root, "奖励", string.Empty, 10f, 54f, 196f, 26f, 11, Cocoa, bold: true, wrap: true);
                card.Deliver = PillButton(card.Root, "交付领奖", "交付领奖", 212f, 53f, 104f, 27f, () => _town.DeliverOrder(card.Order.orderId), 12, Honey);
                _orderCards[i] = card;
            }
        }

        private void BuildOverview()
        {
            RectTransform root = Drawer(Panel.Overview, "总览排班", TopLeft, 12f, (int)OverviewPanelWidth, (int)OverviewPanelHeight);

            // Section 1: Recessed status readout (left, plain text + dot) + 2 distinct action buttons (right)
            Image actionStrip = CardBox(root, "排班操作栏", 12f, 40f, 396f, 36f, CozyUiTheme.SoftRecess);
            RectTransform stripRect = actionStrip.rectTransform;
            _overviewSummary = Label(stripRect, "摘要", string.Empty, 10f, 0f, 86f, 36f, 12, Cocoa, TextAnchor.MiddleLeft, true);
            CardBox(stripRect, "状态分隔线", 99f, 10f, 1f, 16f, CozyUiTheme.PillDivider);
            _overviewIdleBg = CozyHudWidgets.Circle(stripRect, "空闲指示点", TopLeft, TopLeft, new Vector2(108f, -14f), 8f, Honey);
            _overviewIdleText = Label(stripRect, "空闲文本", string.Empty, 120f, 0f, 98f, 36f, 12, MilestoneCaramel, TextAnchor.MiddleLeft, true);

            _overviewRecruit = PillButton(stripRect, "排班招募", "+ 招募", 224f, 5f, 74f, 26f, () => _town.Recruit(out _), 12, CozyUiTheme.FromHex("#58A4E6"));
            _overviewRecruitLabel = _overviewRecruit.GetComponentInChildren<Text>();
            if (_overviewRecruitLabel != null) _overviewRecruitLabel.color = Color.white;
            BindRecruitTooltip(_overviewRecruit);

            Button autoAssignBtn = PillButton(stripRect, "智能排班", "一键排班", 304f, 5f, 84f, 26f, () => _town.AutoAssign(), 12, CozyUiTheme.PositiveGreen);
            var autoAssignLbl = autoAssignBtn.GetComponentInChildren<Text>();
            if (autoAssignLbl != null) autoAssignLbl.color = Color.white;

            // Section 2: Unified recessed segmented tab bar (crisp white active pill, zero yellow button clutter)
            Image tabTrack = Pill(root, "排班标签轨", 12f, 82f, 396f, 28f, CozyUiTheme.SoftRecess, false);
            RectTransform tabRect = tabTrack.rectTransform;
            _showBuildings = PillButton(tabRect, "岗位排班", "岗位排班", 3f, 3f, 128f, 22f, () => SetOverviewTab(OverviewTab.Workplaces), 11, Color.white);
            _showFacilities = PillButton(tabRect, "设施建筑", "设施建筑", 134f, 3f, 128f, 22f, () => SetOverviewTab(OverviewTab.Facilities), 11, CozyUiTheme.SoftRecess);
            _showWorkers = PillButton(tabRect, "全部员工", "全部员工", 265f, 3f, 128f, 22f, () => SetOverviewTab(OverviewTab.Workers), 11, CozyUiTheme.SoftRecess);

            BuildStaffFilters(root);
            // Section 3: Inset CozyScrollRect viewport (3px horizontal & 2px vertical breathing room prevents border clipping)
            RectTransform viewport = CozyHudWidgets.HitArea(root, "排班视口", TopLeft, TopLeft,
                new Vector2(12f, -148f), new Vector2(OverviewViewportWidth, OverviewViewportHeight)).rectTransform;
            viewport.gameObject.AddComponent<RectMask2D>();
            _overviewScroll = viewport.gameObject.AddComponent<CozyScrollRect>();
            _overviewScroll.viewport = viewport;
            _overviewScroll.content = CozyHudWidgets.CreateRect(viewport, "排班列表", TopLeft, TopLeft,
                Vector2.zero, new Vector2(OverviewViewportWidth, OverviewViewportHeight));
            _overviewScroll.horizontal = false;
            _overviewScroll.vertical = true;
            _overviewScroll.movementType = ScrollRect.MovementType.Clamped;
            _overviewScroll.inertia = true;
            _overviewScroll.decelerationRate = 0.08f;
            _overviewScroll.WheelStepPixels = OverviewRowHeight + OverviewRowGap;

            Image track = CardBox(root, "排班滚动条", 404f, 150f, 4f, OverviewViewportHeight - 4f, CozyUiTheme.SoftRecess, true);
            RectTransform slidingArea = CozyHudWidgets.CreateStretched(track.rectTransform, "滑动区");
            Image handle = CardBox(slidingArea, "滑块", 0f, 0f, 0f, 0f, CozyUiTheme.FromHex("#D6B688"), true);
            _overviewScrollbar = track.gameObject.AddComponent<Scrollbar>();
            _overviewScrollbar.handleRect = handle.rectTransform;
            _overviewScrollbar.targetGraphic = handle;
            _overviewScrollbar.direction = Scrollbar.Direction.BottomToTop;
            _overviewScroll.verticalScrollbar = _overviewScrollbar;
            _overviewScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

            for (int i = 0; i < 8; i++) _rosterRows.Add(CreateRosterRow(i));
        }

        private RosterRow CreateRosterRow(int index)
        {
            var row = new RosterRow();
            float y = 2f + index * (OverviewRowHeight + OverviewRowGap);
            row.CardBackground = CardBox(_overviewScroll.content, "排班行_" + index, OverviewCardInsetX, y, OverviewCardWidth, OverviewRowHeight,
                index % 2 == 0 ? Card : Cream, raycast: true);
            row.Root = row.CardBackground.rectTransform;

            // Clicking the left/middle card area pans camera & focuses the building or Tuanzi.
            var focusHit = CozyHudWidgets.HitArea(row.Root, "聚焦点击", TopLeft, TopLeft, Vector2.zero, new Vector2(254f, OverviewRowHeight));
            row.FocusButton = focusHit.gameObject.AddComponent<Button>();
            row.FocusButton.transition = Selectable.Transition.None;
            row.FocusButton.onClick.AddListener(() => FocusRosterRow(row));

            // Left status accent stripe cleanly inset inside the rounded card corners
            row.AccentBar = Pill(row.Root, "状态色条", 7f, 11f, 3f, OverviewRowHeight - 22f, CozyUiTheme.PositiveGreen, false);

            // Framed 3D thumbnail / Tuanzi avatar icon
            row.ThumbFrame = CardBox(row.Root, "图标框", 15f, 7f, 40f, 40f, MilestoneCream);
            row.ThumbIcon = Icon(row.ThumbFrame.rectTransform, CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.BuildTab), 3f, 3f, 34f);

            // Row 1: Name + compact status pill
            row.Title = Label(row.Root, "标题", string.Empty, 62f, 6f, 132f, 20f, 12, Ink, TextAnchor.MiddleLeft, true);
            row.BadgeBackground = Pill(row.Root, "状态徽章", 196f, 7f, 54f, 18f, SourceTagBg, false);
            row.Badge = Label(row.BadgeBackground.rectTransform, "状态文本", string.Empty, 2f, 0f, 50f, 18f, 10,
                MilestoneMintInk, TextAnchor.MiddleCenter, true);

            // Row 2: Production recipe / missing input / facility effect / assigned workplace
            row.Details = Label(row.Root, "详情", string.Empty, 62f, 28f, 192f, 20f, 11, Subtle, TextAnchor.MiddleLeft);

            // Right control A (Workplaces): clean warm-cream stepper capsule [-]  1/3 + bar  [+]
            Image stepperBg = Pill(row.Root, "派岗控制", 262f, 9f, 110f, 36f, CozyUiTheme.FromHex("#F6EFE2"), false);
            row.StepperRoot = stepperBg.rectTransform;
            row.Remove = CozyHudWidgets.CircleGlyphButton(row.StepperRoot, "减员", "−", TopLeft, TopLeft, new Vector2(5f, -6f), 24f,
                Act(() => AdjustStaff(row,false)), _iconSet);
            row.SlotCountText = Label(row.StepperRoot, "岗位数", "0/0", 32f, 2f, 46f, 20f, 12, Ink, TextAnchor.MiddleCenter, true);
            Image slotTrack = CardBox(row.StepperRoot, "岗位进度轨", 36f, 24f, 38f, 5f, Cream);
            row.SlotFillBar = CardBox(slotTrack.rectTransform, "岗位进度值", 0f, 0f, 0f, 5f, CozyUiTheme.PositiveGreen);
            row.Add = CozyHudWidgets.CircleGlyphButton(row.StepperRoot, "增员", "+", TopLeft, TopLeft, new Vector2(81f, -6f), 24f,
                Act(() => AdjustStaff(row,true)), _iconSet);

            // Right control B (Facilities): clean effect badge, no dead -/+ buttons
            row.FacilityPillBg = Pill(row.Root, "设施效果徽章", 264f, 15f, 108f, 24f, SkyTagBg, false);
            row.FacilityPillText = Label(row.FacilityPillBg.rectTransform, "设施文本", string.Empty, 4f, 0f, 100f, 24f, 10,
                SkyTagInk, TextAnchor.MiddleCenter, true);
            row.FacilityPillBg.gameObject.SetActive(false);

            // Right control C (Workers): 3 compact colored stat meters with generous right margin
            row.WorkerStatsRoot = CozyHudWidgets.CreateRect(row.Root, "员工三项", TopLeft, TopLeft, new Vector2(236f, -4f), new Vector2(136f, 46f));
            string[] statLabels =
            {
                "饱<sprite name=\"stat_Satiety\">",
                "体<sprite name=\"stat_Stamina\">",
                "心<sprite name=\"stat_Mood\">"
            };
            for (int s = 0; s < 3; s++)
            {
                float sy = s * 15f;
                Label(row.WorkerStatsRoot, "指标_" + s, statLabels[s], 0f, sy, 28f, 14f, 10, Subtle, TextAnchor.MiddleLeft, true);
                Image barTrack = CardBox(row.WorkerStatsRoot, "条轨_" + s, 32f, sy + 4f, OverviewStatBarWidth, 6f, StepperTrackBg);
                row.StatFills[s] = CardBox(barTrack.rectTransform, "条值_" + s, 0f, 0f, 0f, 6f, CozyUiTheme.PositiveGreen);
                row.StatValues[s] = Label(row.WorkerStatsRoot, "数值_" + s, "100", 108f, sy, 26f, 14f, 10, Ink, TextAnchor.MiddleRight, true);
            }
            row.WorkerStatsRoot.gameObject.SetActive(false);

            if (_journal) LayoutStaffRow(row, index);
            if (_root != null) SetLayerRecursively(row.Root, _root.gameObject.layer);
            return row;
        }

        public void SetOverviewTab(int tabIndex)
        {
            SetOverviewTab((OverviewTab)Mathf.Clamp(tabIndex, 0, 2));
        }

        private void SetOverviewTab(OverviewTab tab)
        {
            _overviewTab = tab;
            RefreshOverview();
            ResetStaffScroll();
        }

        private void FocusRosterRow(RosterRow row)
        {
            if (row == null || _town == null) return;
            if (_overviewTab == OverviewTab.Workers)
            {
                if (row.Worker != null && row.Worker.GameObject != null && _town.CameraController != null)
                {
                    _town.CameraController.SetTargetPivot(row.Worker.GameObject.transform.position);
                }
            }
            else if (row.Building != null)
            {
                if (ToggleGroupOnDoubleClick(row)) return;
                if (_town.CameraController != null)
                {
                    _town.CameraController.SetTargetPivot(row.Building.WorldCenter);
                }
                if (row.Building is PlacedBuildingInstance placed && _town.GridBuilding != null)
                {
                    _town.GridBuilding.SelectBuilding(placed);
                }
            }
        }

        private void BuildSaves()
        {
            RectTransform root = Drawer(Panel.Saves, "保存游戏", TopLeft, 12f, 328, 352);
            for (int i = 0; i < _saveCards.Length; i++)
            {
                string slot = TownS7Controller.SlotKeys[i];
                var card = new SaveCard();
                card.Background = CardBox(root, "Save_" + slot, 12f, 44f + 75f * i, 304f, 70f, i % 2 == 0 ? Card : Cream);
                RectTransform cardRect = (RectTransform)card.Background.transform;
                Label(cardRect, "槽位名", TownS7Controller.SlotLabel(slot), 10f, 3f, 150f, 19f, 13, Ink, TextAnchor.MiddleLeft, true);
                card.Details = Label(cardRect, "详情", string.Empty, 10f, 21f, 284f, 18f, 11, Subtle, wrap: true);
                card.Primary = PillButton(cardRect, "保存到此槽", "保存到此槽", 10f, 41f, 194f, 24f, () => _town.Save(slot), 12, CozyUiTheme.PositiveGreen);
                var saveLbl = card.Primary.GetComponentInChildren<Text>();
                if (saveLbl != null) saveLbl.color = Color.white;
                card.Delete = PillButton(cardRect, "删除", "删除", 210f, 41f, 84f, 24f, () => ConfirmDelete(slot), 11);
                _saveCards[i] = card;
            }
        }

        private void BuildLoad()
        {
            RectTransform root = Drawer(Panel.Load, "读取存档", TopLeft, 12f, 328, 352);
            for (int i = 0; i < _loadCards.Length; i++)
            {
                string slot = TownS7Controller.SlotKeys[i];
                var card = new SaveCard();
                card.Background = CardBox(root, "Load_" + slot, 12f, 44f + 75f * i, 304f, 70f, i % 2 == 0 ? Card : Cream);
                RectTransform cardRect = (RectTransform)card.Background.transform;
                Label(cardRect, "槽位名", TownS7Controller.SlotLabel(slot), 10f, 3f, 150f, 19f, 13, Ink, TextAnchor.MiddleLeft, true);
                card.Details = Label(cardRect, "详情", string.Empty, 10f, 21f, 284f, 18f, 11, Subtle, wrap: true);
                card.Primary = PillButton(cardRect, "读取存档", "读取存档", 10f, 41f, 116f, 24f, () => _town.Load(slot), 12, CozyUiTheme.AccentSky);
                card.Delete = PillButton(cardRect, "删除", "删除", 132f, 41f, 72f, 24f, () => ConfirmDelete(slot), 11);
                card.Recover = PillButton(cardRect, "恢复备份", "恢复备份", 210f, 41f, 84f, 24f, () => _town.RecoverBackup(slot), 11);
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
            const float width = 304f;
            RectTransform root = Block(_root, "BuildingInspector", TopRight, TopRight, new Vector2(-80f, -PanelTop), new Vector2(width, 244f));
            _panels[Panel.Inspector] = root;
            RectTransform header = CozyHudWidgets.RibbonHeader(root, string.Empty, width - 20f, 32f,
                () => SetPanelOpen(Panel.Inspector, false), _iconSet);
            if (_journal) J.Bookmark(root, "art_build");
            _inspectTitle = header.Find("Title")?.GetComponent<Text>();
            if (_journal && _inspectTitle != null) _inspectTitle.fontSize = 15;
            root.gameObject.SetActive(false);

            _inspectStatus = Label(root, "状态", string.Empty, 12f, 44f, 280f, 22f, 12, Ink);
            _inspectSynergy = Label(root, "协同徽章", string.Empty, 12f, 65f, 280f, 18f, 11, MilestoneMintInk, TextAnchor.MiddleLeft, true);
            _inspectSynergy.resizeTextForBestFit = true;
            _inspectSynergy.resizeTextMinSize = 9;
            _inspectSynergy.resizeTextMaxSize = 11;
            _inspectSynergy.gameObject.SetActive(false);
            RectTransform track = (RectTransform)CardBox(root, "进度", 12f, 84f, 280f, 7f, Card).transform;
            _progress = CardBox(track, "进度值", 0f, 0f, 280f, 7f, Honey);
            Label(root, "外观", "外观", 12f, 94f, 42f, 28f, 12, Ink);
            for (int i = 0; i < _variants.Length; i++)
            {
                int index = i;
                _variants[i] = PillButton(root, "变体" + (char)('A' + index), ((char)('A' + index)).ToString(),
                    58f + 56f * i, 94f, 52f, 28f, () => _town.SetVariant(_inspected, index), 12);
            }

            _upgrade = PillButton(root, "升级", "升级", 12f, 130f, 92f, 30f, () =>
            {
                if (_inspected == null) return;
                if (FestivalCatalog.IsWonder(_inspected.BuildingId)) OpenWonderBuilding?.Invoke(_inspected);
                else _town.Upgrade(_inspected);
            }, 12, Honey);
            _relocate = PillButton(root, "搬迁", "搬迁", 109f, 130f, 86f, 30f, () => _town.Relocate(_inspected), 12);
            _demolish = PillButton(root, "拆除", "拆除", 200f, 130f, 92f, 30f, OnDemolishClicked, 12);
            _inspectCosts = Label(root, "费用", string.Empty, 12f, 164f, 280f, 36f, 12, Subtle, TextAnchor.UpperLeft, false, true);
            _inspectCostsMetrics = ResolveTextLayoutMetrics(_inspectCosts);
            _inspectJobs = Label(root, "岗位", string.Empty, 12f, 204f, 140f, 28f, 12, Ink);
            _unassign = CozyHudWidgets.CircleGlyphButton(root, "减员", "−", TopLeft, TopLeft, new Vector2(158f, -204f), 28f,
                Act(() => _town.Unassign(_inspected)), _iconSet);
            _assign = CozyHudWidgets.CircleGlyphButton(root, "增员", "+", TopLeft, TopLeft, new Vector2(194f, -204f), 28f,
                Act(() => _town.Assign(_inspected)), _iconSet);
            _fill = PillButton(root, "补满", "补满", 230f, 204f, 62f, 28f, () => _town.FillJobs(_inspected), 12);
            _lineButton = PillButton(root,"ProductionLine","切换生产",12,242,280,32,ChangeLine,13,Honey);
            _recruit = PillButton(root, "招募团子", "招募团子", 12f, 242f, 136f, 30f, () => _town.Recruit(out _, _inspected), 12, Honey);
            _rally = PillButton(root, "召集团子", "召集团子", 156f, 242f, 136f, 30f, () => _town.Rally(_inspected), 12);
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
            _tooltipTitle = Label(_tooltip, "名称", string.Empty, 12f, 8f, 180f, 24f, 15, Ink, TextAnchor.MiddleLeft, true);
            _tooltipNote = Label(_tooltip, "构成", string.Empty, 56f, 10f, 180f, 20f, 11, Subtle, TextAnchor.MiddleLeft);
            _tooltipStock = Label(_tooltip, "库存", string.Empty, 12f, 34f, 260f, 20f, 13, Ink, TextAnchor.MiddleLeft);
            _tooltipStats = Label(_tooltip, "产耗", string.Empty, 12f, 56f, 260f, 20f, 13, Ink, TextAnchor.MiddleLeft);
            _tooltipHint = Label(_tooltip, "窗口", string.Empty, 12f, 78f, 260f, 20f, 11, Subtle, TextAnchor.MiddleLeft);
            _tooltipTitleMetrics = ResolveTextLayoutMetrics(_tooltipTitle);
            _tooltipNoteMetrics = ResolveTextLayoutMetrics(_tooltipNote);
            _tooltipStockMetrics = ResolveTextLayoutMetrics(_tooltipStock);
            _tooltipStatsMetrics = ResolveTextLayoutMetrics(_tooltipStats);
            _tooltipHintMetrics = ResolveTextLayoutMetrics(_tooltipHint);
            _tooltip.gameObject.SetActive(false);

            BuildWarehouseTooltip();
        }

        private void BuildWarehouseTooltip()
        {
            Image panel = CozyHudWidgets.Panel(_tooltipLayer, "WarehouseResourceTooltip", TopLeft, TopLeft,
                Vector2.zero, new Vector2(WarehouseTooltipWidth, 186f), null, true, false);
            _warehouseTooltip = panel.rectTransform;
            var group = _warehouseTooltip.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            // Header bar: resource name + inline icon + tier badge
            Image header = CardBox(_warehouseTooltip, "标题栏", 10f, 10f, WarehouseTooltipWidth - 20f, 34f, MilestoneCream);
            RectTransform headerRect = header.rectTransform;
            _warehouseTipTitle = Label(headerRect, "资源名", string.Empty, 12f, 0f, 170f, 34f, 15, Cocoa, TextAnchor.MiddleLeft, true);
            _warehouseTipTierBg = Pill(headerRect, "等级徽章", WarehouseTooltipWidth - 20f - 78f, 6f, 70f, 22f, Honey, false);
            _warehouseTipTier = Label(_warehouseTipTierBg.rectTransform, "等级", string.Empty, 4f, 0f, 62f, 22f, 11, Ink, TextAnchor.MiddleCenter, true);

            // Stock line + subtle divider
            _warehouseTipStock = Label(_warehouseTooltip, "库存摘要", string.Empty, 14f, 49f, WarehouseTooltipWidth - 28f, 20f, 12, Ink, TextAnchor.MiddleLeft, true);
            CardBox(_warehouseTooltip, "分隔线", 12f, 72f, WarehouseTooltipWidth - 24f, 1f, CozyUiTheme.PillDivider);

            // Acquisition section
            Image srcTag = Pill(_warehouseTooltip, "获取标签", 12f, 80f, 64f, 20f, SourceTagBg, false);
            Label(srcTag.rectTransform, "文本", "获取途径", 2f, 0f, 60f, 20f, 11, MilestoneMintInk, TextAnchor.MiddleCenter, true);
            _warehouseTipSource = Label(_warehouseTooltip, "获取说明", string.Empty, 82f, 80f, WarehouseTooltipWidth - 94f, 44f, 12, Ink, TextAnchor.UpperLeft, false, wrap: true);
            _warehouseTipSourceMetrics = ResolveTextLayoutMetrics(_warehouseTipSource);

            // Usage section (repositioned dynamically right below source section)
            _warehouseTipUsageBlock = CozyHudWidgets.CreateRect(_warehouseTooltip, "用途块", TopLeft, TopLeft,
                new Vector2(0f, -130f), new Vector2(WarehouseTooltipWidth, 64f));
            Image useTag = Pill(_warehouseTipUsageBlock, "用途标签", 12f, 0f, 64f, 20f, UsageTagBg, false);
            Label(useTag.rectTransform, "文本", "主要用途", 2f, 0f, 60f, 20f, 11, MilestoneCaramel, TextAnchor.MiddleCenter, true);
            _warehouseTipUsage = Label(_warehouseTipUsageBlock, "用途说明", string.Empty, 82f, 0f, WarehouseTooltipWidth - 94f, 56f, 12, Ink, TextAnchor.UpperLeft, false, wrap: true);
            _warehouseTipUsageMetrics = ResolveTextLayoutMetrics(_warehouseTipUsage);

            _warehouseTooltip.gameObject.SetActive(false);
        }

        private static ILayoutElement ResolveTextLayoutMetrics(Text label)
        {
            if (label == null) return null;
            foreach (Transform child in label.transform)
            {
                if (child.TryGetComponent(out ILayoutElement metrics)) return metrics;
            }
            return label;
        }

        public void ShowWarehouseTooltip(int resourceIndex)
        {
            if (_warehouseTooltip == null || resourceIndex < 0 || resourceIndex >= _stockRows.Length || _stockRows[resourceIndex] == null) return;
            if (!IsOpen(Panel.Warehouse)) return;

            if (_hoveredWarehouseResource >= 0 && _hoveredWarehouseResource < _stockRows.Length && _stockRows[_hoveredWarehouseResource] != null)
            {
                _stockRows[_hoveredWarehouseResource].Background.color = _stockRows[_hoveredWarehouseResource].BaseColor;
            }

            _hoveredWarehouseResource = resourceIndex;
            _stockRows[resourceIndex].Background.color = WarehouseHoverTint;
            _warehouseTooltip.gameObject.SetActive(true);
            _tooltipLayer.SetAsLastSibling();
            _warehouseTooltip.SetAsLastSibling();
            RefreshWarehouseTooltip();
            PositionWarehouseTooltip();
        }

        public void HideWarehouseTooltip(int resourceIndex = -1)
        {
            if (resourceIndex >= 0 && _hoveredWarehouseResource != resourceIndex) return;
            if (_hoveredWarehouseResource >= 0 && _hoveredWarehouseResource < _stockRows.Length && _stockRows[_hoveredWarehouseResource] != null)
            {
                _stockRows[_hoveredWarehouseResource].Background.color = _stockRows[_hoveredWarehouseResource].BaseColor;
            }
            _hoveredWarehouseResource = -1;
            if (_warehouseTooltip != null && _warehouseTooltip.gameObject.activeSelf)
                _warehouseTooltip.gameObject.SetActive(false);
        }

        private void RefreshWarehouseTooltip()
        {
            if (_warehouseTooltip == null || _hoveredWarehouseResource < 0 || !_warehouseTooltip.gameObject.activeSelf) return;
            if (!IsOpen(Panel.Warehouse))
            {
                HideWarehouseTooltip();
                return;
            }

            var type = (TownResourceType)_hoveredWarehouseResource;
            var economy = _town.Economy;
            int amount = economy.GetAmount(type);
            int capacity = economy.GetCapacity(type);
            GetWarehouseResourceGuide(type, out string tierLabel, out Color tierBg, out string sourceText, out string usageText);

            _warehouseTipTitle.text = ResourceAmount.GetDisplayName(type);
            _warehouseTipTier.text = tierLabel;
            _warehouseTipTierBg.color = tierBg;
            _warehouseTipStock.text = $"当前库存   {amount} / {capacity}";
            _warehouseTipSource.text = sourceText;
            _warehouseTipUsage.text = usageText;

            float textWidth = WarehouseTooltipWidth - 94f;
            float srcH = MeasureWrappedTextHeight(_warehouseTipSource, _warehouseTipSourceMetrics, textWidth, minHeight: 22f);
            float useH = MeasureWrappedTextHeight(_warehouseTipUsage, _warehouseTipUsageMetrics, textWidth, minHeight: 22f);

            _warehouseTipSource.rectTransform.sizeDelta = new Vector2(textWidth, srcH);
            float usageTop = 80f + srcH + 10f;
            _warehouseTipUsageBlock.anchoredPosition = new Vector2(0f, -usageTop);
            _warehouseTipUsageBlock.sizeDelta = new Vector2(WarehouseTooltipWidth, useH + 4f);
            _warehouseTipUsage.rectTransform.sizeDelta = new Vector2(textWidth, useH);

            float totalH = usageTop + useH + 14f;
            _warehouseTooltip.sizeDelta = new Vector2(WarehouseTooltipWidth, totalH);
        }

        private static float MeasureWrappedTextHeight(Text label, ILayoutElement metrics, float width, float minHeight)
        {
            if (label == null) return minHeight;
            label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            label.rectTransform.ForceUpdateRectTransforms();
            float preferred = metrics != null ? metrics.preferredHeight : label.preferredHeight;
            if (preferred <= 1f && !string.IsNullOrEmpty(label.text))
            {
                int charsPerLine = Mathf.Max(8, Mathf.FloorToInt(width / Mathf.Max(8f, label.fontSize)));
                int lines = Mathf.Max(1, Mathf.CeilToInt(label.text.Length / (float)charsPerLine));
                preferred = lines * (label.fontSize + 5f);
            }
            return Mathf.Max(minHeight, Mathf.Ceil(preferred) + 4f);
        }

        private void PositionWarehouseTooltip()
        {
            if (_hoveredWarehouseResource < 0 || _warehouseTooltip == null || _tooltipLayer == null) return;
            if (!_panels.TryGetValue(Panel.Warehouse, out var warehouseRect)) return;
            var row = _stockRows[_hoveredWarehouseResource];
            if (row == null || row.Rect == null) return;

            Vector2 refRes = _scaler != null ? _scaler.referenceResolution : TownAudioSettings.GetHudReferenceResolution();
            float rootW = _tooltipLayer.rect.width > 1f ? _tooltipLayer.rect.width : refRes.x;
            float rootH = _tooltipLayer.rect.height > 1f ? _tooltipLayer.rect.height : refRes.y;
            float popupScale = _journal ? J.Scale : 1f;
            _warehouseTooltip.localScale = Vector3.one * popupScale;
            float tipW = _warehouseTooltip.sizeDelta.x * popupScale;
            float tipH = _warehouseTooltip.sizeDelta.y * popupScale;

            // Anchor directly to the right of the Warehouse drawer aligned with the hovered row.
            float x = warehouseRect.anchoredPosition.x + warehouseRect.sizeDelta.x * warehouseRect.localScale.x + 10f;
            if (x + tipW > rootW - 10f) x = Mathf.Max(10f, warehouseRect.anchoredPosition.x - tipW - 10f);

            float rowTopFromScreenTop = -warehouseRect.anchoredPosition.y - row.Rect.anchoredPosition.y * warehouseRect.localScale.y;
            float desiredTop = rowTopFromScreenTop - 18f;
            float bottomLimit = rootH - 14f;
            if (BuildBar != null && BuildBar.gameObject.activeInHierarchy)
            {
                float buildBarLeft = (rootW - BuildBarWidth) * 0.5f;
                float buildBarRight = buildBarLeft + BuildBarWidth;
                if (x + tipW > buildBarLeft - 6f && x < buildBarRight + 6f)
                {
                    bottomLimit = Mathf.Min(bottomLimit, rootH - BottomMargin - BuildBarHeight - 8f);
                }
            }
            float maxTop = Mathf.Max(14f, bottomLimit - tipH);
            float clampedTop = Mathf.Clamp(desiredTop, 14f, maxTop);
            _warehouseTooltip.anchoredPosition = new Vector2(x, -clampedTop);
        }

        private static void GetWarehouseResourceGuide(TownResourceType type, out string tier, out Color tierColor, out string source, out string usage)
        {
            switch (type)
            {
                case TownResourceType.Wood:
                    tier = "1★ 基础"; tierColor = MilestoneApricot;
                    source = "「伐木营地」采集。";
                    usage = "建造与升级 1★~2★ 建筑、招募团子、解锁 2★ 河畔农区，以及在「建材加工坊」加工木板。";
                    break;
                case TownResourceType.Wheat:
                    tier = "1★ 基础"; tierColor = MilestoneApricot;
                    source = "「麦田农场」种植收获。";
                    usage = "在「温馨面包房」烘焙软绵面包、在「手作杂货坊」制作手作饰品，以及交付商队订单。";
                    break;
                case TownResourceType.Bread:
                    tier = "1★ 食物"; tierColor = MilestoneApricot;
                    source = "温馨面包房消耗 2 小麦；莓果甜点屋另加 1 草莓，同时产出爱心。";
                    usage = "团子日常主食（恢复饱食与心情）、招募团子、小卖部零售、商队订单，以及制作奶茶与暖心料理。";
                    break;
                case TownResourceType.Gold:
                    tier = "1★ 货币"; tierColor = Honey;
                    source = "各生产建筑、「镇长广场」、「团子小卖部」零售、商队订单、「露天温泉」与「抓娃娃游乐厅」。";
                    usage = "建造与升级全部建筑、招募团子、解锁新片区与研究院科技。";
                    break;
                case TownResourceType.Stone:
                    tier = "1★ 基础"; tierColor = MilestoneApricot;
                    source = "「采石小站」开采。";
                    usage = "建造仓库/工坊/果园与「露天温泉」、解锁 2★ 河畔农区，以及在「建材加工坊」烧制石砖。";
                    break;
                case TownResourceType.Plank:
                    tier = "2★ 建材"; tierColor = CozyUiTheme.FromHex("#DCEEFF");
                    source = "「建材加工坊」加工（消耗 原木×2、石块×2）。";
                    usage = "建造 2★~5★ 建筑与奇观、解锁 3★/4★ 片区，以及制作手作饰品、盲盒与高阶工艺品。";
                    break;
                case TownResourceType.Brick:
                    tier = "2★ 建材"; tierColor = CozyUiTheme.FromHex("#DCEEFF");
                    source = "建材加工坊或彩釉窑坊烧制（窑坊需先研究节能窑炉）。";
                    usage = "建造 2★~5★ 建筑与奇观、解锁 3★/4★ 片区，以及在「精致工艺厂」烧制高阶建材。";
                    break;
                case TownResourceType.Strawberry:
                    tier = "2★ 农产"; tierColor = CozyUiTheme.FromHex("#FFDCE5");
                    source = "「草莓果园」采摘收获。";
                    usage = "「街角咖啡馆」产出爱心、小卖部零售、商队订单，以及制作奶茶、料理、奶油蛋糕与豪华便当。";
                    break;
                case TownResourceType.Milk:
                    tier = "3★ 农产"; tierColor = CozyUiTheme.FromHex("#DCEEFF");
                    source = "「奶牛牧场」挤取。";
                    usage = "制作鲜草奶茶、暖心料理、招牌奶油蛋糕与豪华大福便当，以及交付商队订单。";
                    break;
                case TownResourceType.MilkTea:
                    tier = "3★ 饮品"; tierColor = CozyUiTheme.FromHex("#FFDCE5");
                    source = "「甜点奶茶店」调制（消耗 鲜草莓×2、鲜牛奶×1、软绵面包×1）。";
                    usage = "团子高阶饮品与照料（恢复饱食与心情）、「团子小卖部」高价零售及商队订单。";
                    break;
                case TownResourceType.WarmMeal:
                    tier = "3★ 美食"; tierColor = CozyUiTheme.FromHex("#FFE3C2");
                    source = "「暖心大食堂」烹饪（消耗 软绵面包×2、鲜牛奶×1、鲜草莓×1）。";
                    usage = "团子丰盛主餐（大幅恢复饱食、体力与心情）、商队订单，以及 4★ 升级制作豪华大福便当。";
                    break;
                case TownResourceType.CraftGoods:
                    tier = "2★ 商品"; tierColor = CozyUiTheme.FromHex("#F0E0FF");
                    source = "「手作杂货坊」制作（消耗 木板×1、小麦×1）。";
                    usage = "「团子小卖部」零售、商队订单、3★ 合成团子盲盒，以及 4★ 增产「精致工艺厂」高阶配方。";
                    break;
                case TownResourceType.BlindBox:
                    tier = "3★ 商品"; tierColor = CozyUiTheme.FromHex("#F0E0FF");
                    source = "研究手作模具。三星手作杂货坊消耗手作饰品×3、木板×1。";
                    usage = "「团子小卖部」高溢价零售、商队订单，以及供给「抓娃娃游乐厅」产出高额金币与爱心。";
                    break;
                case TownResourceType.HappyHeart:
                    tier = "1★ 幸福"; tierColor = CozyUiTheme.FromHex("#FFDCE5");
                    source = "「团子小卖部」零售、「街角咖啡馆」、「露天温泉」、「抓娃娃游乐厅」及商队订单奖励。";
                    usage = "建造「团子研究院」、研究四个领域的实用科技、解锁 4★ 片区及达成各星级晋升目标。";
                    break;
                case TownResourceType.StainedGlass:
                    tier = "4★ 工艺"; tierColor = CozyUiTheme.FromHex("#E6DCFF");
                    source = "精致工艺厂或四星彩釉窑坊生产，窑坊需额外投入手作饰品。";
                    usage = "建造「花园别墅」、「抓娃娃游乐厅」与「梦想摩天轮」奇观，也可小卖部高价零售或交付订单。";
                    break;
                case TownResourceType.FineComponent:
                    tier = "4★ 工艺"; tierColor = CozyUiTheme.FromHex("#E6DCFF");
                    source = "研究精密装配，建造精致工艺厂，用木板和石砖装配。";
                    usage = "奠基并推进 奇观各阶段建造，也可小卖部高价零售或交付订单。";
                    break;
                case TownResourceType.FireworkPack:
                    tier = "4★ 庆典"; tierColor = CozyUiTheme.FromHex("#FFDCE5");
                    source = "「精致工艺厂」制作（消耗 木板×2、石砖×2，可搭手作饰品增产）。";
                    usage = "推进奇观终局竣工与全镇烟花庆典，也可在「团子小卖部」高价零售。";
                    break;
                case TownResourceType.CreamCake:
                    tier = "4★ 奢品"; tierColor = CozyUiTheme.FromHex("#FFDCE5");
                    source = "研究鲜奶调配。四星奶茶店存有 4 份奶茶后，用草莓、牛奶和面包制作。";
                    usage = "顶级治愈甜点（极大恢复饱食与心情）、「团子小卖部」高价零售及高星商队订单。";
                    break;
                case TownResourceType.DeluxeBento:
                    tier = "4★ 奢品"; tierColor = CozyUiTheme.FromHex("#FFE3C2");
                    source = "研究便当工艺。四星食堂消耗暖心料理×2、鲜草莓×1、鲜牛奶×1。";
                    usage = "顶级丰盛主食（全面恢复饱食、体力与心情）、「团子小卖部」最高溢价零售及高星商队订单。";
                    break;
                default:
                    tier = "特产"; tierColor = MilestoneApricot;
                    source = "由团团镇对应工坊或建筑产出。";
                    usage = "用于城镇建设、团子生活或商队贸易。";
                    break;
            }
        }

        private void BindRecruitTooltip(Button button)
        {
            if (button == null) return;
            var rect = button.GetComponent<RectTransform>();
            var relay = button.gameObject.AddComponent<CozyHoverRelay>();
            relay.OnEnter = () => ShowRecruitTooltip(rect);
            relay.OnExit = () => HideRecruitTooltip(rect);
        }

        public void ShowRecruitTooltip(RectTransform anchor)
        {
            if (_tooltip == null || anchor == null) return;
            _hovered = -1;
            _hoveredRecruitTarget = anchor;
            _tooltipLayer?.SetAsLastSibling();
            _tooltip.gameObject.SetActive(true);
            _tooltip.SetAsLastSibling();
            RefreshTooltip();
            PositionTooltip();
        }

        public void HideRecruitTooltip(RectTransform anchor = null)
        {
            if (anchor != null && _hoveredRecruitTarget != anchor) return;
            _hoveredRecruitTarget = null;
            if (_hovered < 0 && _tooltip != null && _tooltip.gameObject.activeSelf)
                _tooltip.gameObject.SetActive(false);
        }

        public void ShowTooltip(int index)
        {
            if (_tooltip == null || index < 0 || index >= _resources.Length || _resources[index] == null) return;
            _hoveredRecruitTarget = null;
            _hovered = index;
            _tooltipLayer?.SetAsLastSibling();
            _tooltip.gameObject.SetActive(true);
            _tooltip.SetAsLastSibling();
            RefreshTooltip();
            PositionTooltip();
        }

        public void HideTooltip(int index = -1)
        {
            if (index < 0)
            {
                HideWarehouseTooltip();
                _hoveredRecruitTarget = null;
            }
            if (_tooltip == null) return;
            if (index >= 0 && _hovered != index) return;
            _hovered = -1;
            if (_hoveredRecruitTarget == null && _tooltip.gameObject.activeSelf) _tooltip.gameObject.SetActive(false);
        }

        private void PositionTooltip()
        {
            if ((_hovered < 0 && _hoveredRecruitTarget == null) || _canvas == null || _tooltipLayer == null) return;
            RectTransform item = _hovered >= 0 ? _resources[_hovered].Rect : _hoveredRecruitTarget;
            if (item == null) return;
            var cam = _canvas.worldCamera;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam,
                item.TransformPoint(new Vector3(item.rect.width * 0.5f, -item.rect.height, 0f)));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_tooltipLayer, screen, cam, out Vector2 local);
            float halfW = _tooltipLayer.rect.width * 0.5f;
            float halfH = _tooltipLayer.rect.height * 0.5f;
            float tooltipHalfW = _tooltip.sizeDelta.x * 0.5f;
            float tooltipH = _tooltip.sizeDelta.y;
            local.x = Mathf.Clamp(local.x, -halfW + tooltipHalfW + 8f, halfW - tooltipHalfW - 8f);
            float desiredY = local.y - 8f;
            float minY = -halfH + tooltipH + 8f;
            float maxY = halfH - 8f;
            local.y = Mathf.Clamp(desiredY, minY, maxY);
            _tooltip.anchoredPosition = local;
        }

        private void RefreshTooltip()
        {
            if (_tooltip == null || !_tooltip.gameObject.activeSelf) return;
            if (_hoveredRecruitTarget != null)
            {
                if (!_hoveredRecruitTarget.gameObject.activeInHierarchy)
                {
                    HideRecruitTooltip();
                    return;
                }
                var econ = _town.Economy;
                bool canRecruit = econ.CanRecruitTuanzi(out string reason);
                _tooltipTitle.text = "招募新团子";
                _tooltipNote.text = string.Empty;
                _tooltipStock.text = $"当前人口  {econ.CurrentPopulation} / {econ.PopulationCapacity}";
                _tooltipStats.text = "费用  " + econ.FormatRecruitCost();
                _tooltipHint.text = canRecruit ? string.Empty : (string.IsNullOrEmpty(reason) ? "暂不可招募" : reason);
                LayoutTooltip();
                PositionTooltip();
                return;
            }
            if (_hovered < 0) return;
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
                : "净产耗  —";
            _tooltipHint.text = string.Empty;
            LayoutTooltip();
            PositionTooltip();
        }

        private void LayoutTooltip()
        {
            if (_tooltip == null) return;
            const float padX = 14f;
            const float padTop = 9f;
            const float padBottom = 10f;
            const float titleNoteGap = 10f;

            bool hasNote = !string.IsNullOrEmpty(_tooltipNote.text);
            bool hasHint = !string.IsNullOrEmpty(_tooltipHint.text);
            _tooltipNote.gameObject.SetActive(hasNote);
            _tooltipHint.gameObject.SetActive(hasHint);

            // Force TMP text sync before measuring preferredWidth so inline sprites are included accurately.
            _tooltipTitle.SetVerticesDirty();
            if (hasNote) _tooltipNote.SetVerticesDirty();
            _tooltipStock.SetVerticesDirty();
            _tooltipStats.SetVerticesDirty();
            if (hasHint) _tooltipHint.SetVerticesDirty();

            float titleW = MeasureSingleLineWidth(_tooltipTitle, _tooltipTitleMetrics);
            float noteW = hasNote ? MeasureSingleLineWidth(_tooltipNote, _tooltipNoteMetrics) : 0f;
            float stockW = MeasureSingleLineWidth(_tooltipStock, _tooltipStockMetrics);
            float statsW = MeasureSingleLineWidth(_tooltipStats, _tooltipStatsMetrics);
            float hintW = hasHint ? MeasureSingleLineWidth(_tooltipHint, _tooltipHintMetrics) : 0f;

            float headerRowW = hasNote ? titleW + titleNoteGap + noteW : titleW;
            float contentW = Mathf.Max(156f, headerRowW, stockW, statsW, hintW);
            float panelW = Mathf.Clamp(Mathf.Ceil(contentW) + padX * 2f + 10f, 188f, 440f);
            float innerW = panelW - padX * 2f;

            _tooltipTitle.rectTransform.anchoredPosition = new Vector2(padX, -padTop);
            _tooltipTitle.rectTransform.sizeDelta = new Vector2(Mathf.Min(innerW, Mathf.Ceil(titleW) + 4f), 24f);
            if (hasNote)
            {
                float noteX = padX + Mathf.Ceil(titleW) + titleNoteGap;
                _tooltipNote.rectTransform.anchoredPosition = new Vector2(noteX, -(padTop + 2f));
                _tooltipNote.rectTransform.sizeDelta = new Vector2(Mathf.Max(20f, panelW - padX - noteX), 20f);
            }

            float y = padTop + 26f;
            _tooltipStock.rectTransform.anchoredPosition = new Vector2(padX, -y);
            _tooltipStock.rectTransform.sizeDelta = new Vector2(innerW, 20f);
            y += 22f;

            _tooltipStats.rectTransform.anchoredPosition = new Vector2(padX, -y);
            _tooltipStats.rectTransform.sizeDelta = new Vector2(innerW, 20f);
            y += 22f;

            if (hasHint)
            {
                _tooltipHint.rectTransform.anchoredPosition = new Vector2(padX, -y);
                _tooltipHint.rectTransform.sizeDelta = new Vector2(innerW, 20f);
                y += 22f;
            }

            _tooltip.sizeDelta = new Vector2(panelW, y + padBottom);
        }

        private static float MeasureSingleLineWidth(Text label, ILayoutElement metrics)
        {
            if (label == null || string.IsNullOrEmpty(label.text)) return 0f;
            float preferred = metrics != null ? metrics.preferredWidth : label.preferredWidth;
            if (preferred > 1f) return preferred;
            return label.text.Length * label.fontSize * 0.95f;
        }

        private static string Signed(int value) => value > 0 ? "+" + value : value.ToString();

        // ---------------------------------------------------------------------------------------
        // System menu (gear): save management, real volume, real quality / fullscreen
        // ---------------------------------------------------------------------------------------

        private void BuildSystemMenu()
        {
            _systemMenu = Block(_root, "系统菜单", TopRight, TopRight, new Vector2(-12f, -PanelTop), new Vector2(268f, 204f));
            Image header = CozyHudWidgets.Card(_systemMenu, "标题", TopLeft, TopLeft, new Vector2(5f, -5f), new Vector2(258f, 32f), Cocoa, false, false);
            RectTransform headerRect = (RectTransform)header.transform;
            Label(headerRect, "标题文本", "系统设置", 12f, 0f, 190f, 32f, 15, HeaderText, TextAnchor.MiddleLeft, true);
            CozyHudWidgets.CircleIconButton(headerRect, "关闭", CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Close),
                TopLeft, TopLeft, new Vector2(228f, -3f), 26f, ToggleSystemMenu, _iconSet, Cream);

            CozyHudWidgets.IconPillButton(_systemMenu, "保存游戏", "保存游戏", CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.SaveDisk),
                TopLeft, TopLeft, new Vector2(12f, -44f), new Vector2(118f, 30f),
                Act(() =>
                {
                    CloseSystemMenu();
                    SetPanelOpen(Panel.Saves, true);
                }), _iconSet, 12);
            CozyHudWidgets.IconPillButton(_systemMenu, "读取存档", "读取存档", CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.SaveDisk),
                TopLeft, TopLeft, new Vector2(138f, -44f), new Vector2(118f, 30f),
                Act(() =>
                {
                    CloseSystemMenu();
                    SetPanelOpen(Panel.Load, true);
                }), _iconSet, 12);

            Label(_systemMenu, "音量标签", "音量", 12f, 84f, 38f, 24f, 12, Ink);
            _volumeSlider = CozyHudWidgets.CreateSlider(_systemMenu, "音量条", TopLeft, TopLeft, new Vector2(54f, -90f),
                new Vector2(146f, 14f), AudioListener.volume, value =>
                {
                    AudioListener.volume = value;
                    RefreshSystemMenu();
                });
            _volumeText = Label(_systemMenu, "音量值", "100%", 204f, 84f, 52f, 24f, 12, Ink, TextAnchor.MiddleRight, true);

            Label(_systemMenu, "画质标签", "画质", 12f, 122f, 38f, 24f, 12, Ink);
            _qualityPrev = CozyHudWidgets.CircleGlyphButton(_systemMenu, "画质上一档", "‹", TopLeft, TopLeft, new Vector2(54f, -122f), 24f,
                Act(() => ChangeQuality(-1)), _iconSet);
            _qualityText = Label(_systemMenu, "画质值", string.Empty, 82f, 122f, 124f, 24f, 11, Ink, TextAnchor.MiddleCenter, true);
            _qualityNext = CozyHudWidgets.CircleGlyphButton(_systemMenu, "画质下一档", "›", TopLeft, TopLeft, new Vector2(210f, -122f), 24f,
                Act(() => ChangeQuality(1)), _iconSet);

            _fullscreenButton = PillButton(_systemMenu, "全屏", "全屏：关", 12f, 160f, 244f, 30f, Act(ToggleFullscreen), 12);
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

            if (IsOpen(Panel.Warehouse) && _journal) RefreshStockPage();
            else if (IsOpen(Panel.Warehouse))
            {
                for (int i = 0; i < _stockRows.Length; i++)
                {
                    var row = _stockRows[i];
                    if (row == null) continue;
                    var type = (TownResourceType)i;
                    int amount = _town.Economy.GetAmount(type);
                    int capacity = _town.Economy.GetCapacity(type);
                    row.Current.text = amount.ToString();
                    row.Capacity.text = capacity.ToString();
                    bool capped = capacity < ResourceInventory.CurrencyCapacity && amount >= capacity && capacity > 0;
                    row.Current.color = amount <= 0 ? Subtle : (capped ? MilestoneMintInk : Ink);
                }
                if (_warehouseTooltip != null && _warehouseTooltip.gameObject.activeSelf)
                {
                    RefreshWarehouseTooltip();
                }
            }

            if (IsOpen(Panel.Milestones))
            {
                if (_journal) RefreshJournalGoals();
                else RefreshMilestones();
            }
            if (IsOpen(Panel.Orders))
            {
                if (_journal) RefreshOrderPage();
                else RefreshOrders();
            }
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
            if (!Mathf.Approximately(_goalScroll.content.sizeDelta.y, contentHeight))
                _goalScroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentHeight);
            if (!Mathf.Approximately(_goalScroll.viewport.sizeDelta.y, listHeight))
                _goalScroll.viewport.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, listHeight);
            bool canScroll = contentHeight > listHeight + 1f;
            _goalScroll.vertical = canScroll;
            _goalScrollbar.gameObject.SetActive(canScroll);
            if (_displayedGoalStar != star || !canScroll)
            {
                _goalScroll.ResetScrollImmediate();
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
            _promoteHint.text = maxStar ? "已达最高星级" : allDone ? "可晋升" : $"还差 {pending} 项";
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
            _zoneHint.text = canUnlock ? "可解锁" :
                star < requiredStar ? $"需 {requiredStar}★" : reason;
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
            if (_scheduleMode != null)
            {
                _scheduleMode.gameObject.SetActive(_town.HasSmartSchedule);
                _scheduleMode.GetComponentInChildren<Text>(true).text = _town.SmartScheduleActive ? "智能中 · 切手动" : "手动中 · 切智能";
            }
            var economy = _town.Economy;
            economy.GetOverviewBuildingRows(_buildings);
            economy.GetOverviewWorkerRows(_workers);

            int idle = 0;
            foreach (var worker in _workers)
            {
                if (!TownBuildingRegistry.IsAlive(worker.AssignedBuilding)) idle++;
            }

            if (_reserveCount != null)
            {
                int target = economy.ReserveTarget(_workers.Count);
                _reserveCaption.text = $"自由镇民 {idle} · 预留";
                _reserveCount.text = target.ToString();
                _lessFree.interactable = target > 0;
                _moreFree.interactable = target < _workers.Count;
                _defaultFree.interactable = economy.CustomReserve;
            }

            // Partition into real workplaces (production/retail/service with worker slots) vs pure facilities.
            _workplaceRows.Clear();
            _facilityRows.Clear();
            GroupStaff(economy, out int totalWorkAssigned, out int totalWorkCapacity);
            // Keep rows stationary when the player repeatedly clicks + or -.
            _workplaceRows.Sort((a, b) => CompareWorkplacePriority(economy, a, b));
            _facilityRows.Sort((a, b) =>
            {
                int cmp = string.CompareOrdinal(a.Building.BuildingId, b.Building.BuildingId);
                return cmp != 0 ? cmp : b.Level.CompareTo(a.Level);
            });
            _workers.Sort((a, b) =>
            {
                bool aAssigned = TownBuildingRegistry.IsAlive(a.AssignedBuilding);
                bool bAssigned = TownBuildingRegistry.IsAlive(b.AssignedBuilding);
                int cmp = aAssigned.CompareTo(bAssigned); // Idle workers shown first for easy discovery!
                return cmp != 0 ? cmp : string.CompareOrdinal(a.DisplayName, b.DisplayName);
            });

            // Update top status readout, action buttons & segmented tab counters
            if (_journal)
            {
                _staffInfo.text = _staffMask!=0 && _overviewTab!=OverviewTab.Workers
                    ? $"选中岗位 {totalWorkAssigned}/{totalWorkCapacity}   ·   空闲 {idle}"
                    : $"在岗 {totalWorkAssigned}/{totalWorkCapacity}   ·   待分配 {idle}";
                J.Tint(_overviewRecruit, economy.CanRecruitTuanzi(out _) ? J.Honey : J.Sand);
            }
            else
            {
                _overviewSummary.text = $"岗位 {totalWorkAssigned} / {totalWorkCapacity}";
                if (idle > 0)
                {
                    _overviewIdleText.text = $"待分配 {idle} 只";
                    _overviewIdleBg.color = Honey;
                    _overviewIdleText.color = MilestoneCaramel;
                }
                else
                {
                    _overviewIdleText.text = $"全员在岗 ({_workers.Count})";
                    _overviewIdleBg.color = CozyUiTheme.PositiveGreen;
                    _overviewIdleText.color = MilestoneMintInk;
                }

                if (_overviewRecruit != null)
                {
                    bool canRecruitOverview = economy.CanRecruitTuanzi(out _);
                    CozyHudWidgets.SetButtonTint(_overviewRecruit, canRecruitOverview ? CozyUiTheme.FromHex("#58A4E6") : MutedCard);
                    if (_overviewRecruitLabel != null) _overviewRecruitLabel.color = canRecruitOverview ? Color.white : Subtle;
                }
            }
            SetTabButtonState(_showBuildings, $"岗位排班 ({_workplaceRows.Count})", _overviewTab == OverviewTab.Workplaces);
            SetTabButtonState(_showFacilities, $"设施建筑 ({_facilityRows.Count})", _overviewTab == OverviewTab.Facilities);
            SetTabButtonState(_showWorkers, $"全部员工 ({_workers.Count})", _overviewTab == OverviewTab.Workers);

            if (_overviewTab == OverviewTab.Workplaces) ExpandGroups(_workplaceRows);
            if (_overviewTab == OverviewTab.Facilities) ExpandGroups(_facilityRows);
            int count = _overviewTab == OverviewTab.Workplaces ? _workplaceRows.Count
                : _overviewTab == OverviewTab.Facilities ? _facilityRows.Count
                : _workers.Count;
            while (_rosterRows.Count < count) _rosterRows.Add(CreateRosterRow(_rosterRows.Count));

            for (int i = 0; i < _rosterRows.Count; i++)
            {
                var row = _rosterRows[i];
                bool exists = i < count;
                row.Root.gameObject.SetActive(exists);
                if (!exists) continue;

                bool isWorkers = _overviewTab == OverviewTab.Workers;
                bool isFacilities = _overviewTab == OverviewTab.Facilities;
                row.StepperRoot.gameObject.SetActive(!isWorkers && !isFacilities);
                row.FacilityPillBg.gameObject.SetActive(isFacilities);
                row.WorkerStatsRoot.gameObject.SetActive(isWorkers);

                if (isWorkers)
                {
                    BindOverviewWorkerRow(row, _workers[i], i);
                }
                else if (isFacilities)
                {
                    BindOverviewFacilityRow(row, _facilityRows[i], economy, i);
                }
                else
                {
                    BindOverviewWorkplaceRow(row, _workplaceRows[i], economy, idle, i);
                }
                if (_journal) StyleStaffRow(row, isWorkers);
            }

            if (_overviewScroll != null)
            {
                if (_journal)
                {
                    _rosterEmpty.text = _staffMask != 0 && _overviewTab != OverviewTab.Workers ? "所选星级暂无建筑，点「全部」清除筛选" : "暂无记录";
                    _rosterEmpty.gameObject.SetActive(count == 0);
                }
                float viewH = _journal ? 247f : OverviewViewportHeight;
                float contentHeight = _journal ? Mathf.Max(viewH, count * 79 - 7) : count > 0
                    ? Mathf.Max(OverviewViewportHeight, 2f + count * (OverviewRowHeight + OverviewRowGap) - OverviewRowGap + 4f)
                    : OverviewViewportHeight;
                if (!Mathf.Approximately(_overviewScroll.content.sizeDelta.y, contentHeight))
                    _overviewScroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentHeight);
                bool canScroll = contentHeight > viewH + 1f;
                _overviewScroll.vertical = canScroll;
                if (_overviewScrollbar != null) _overviewScrollbar.gameObject.SetActive(canScroll);
                if (!canScroll) _overviewScroll.ResetScrollImmediate();
            }
        }

        private void SetTabButtonState(Button btn, string label, bool selected)
        {
            if (btn == null) return;
            if (_journal)
            {
                J.Select(btn, selected);
                btn.GetComponentInChildren<Text>().text = label;
                return;
            }
            CozyHudWidgets.SetButtonTint(btn, selected ? Color.white : CozyUiTheme.SoftRecess);
            Text txt = btn.GetComponentInChildren<Text>();
            if (txt != null)
            {
                txt.text = label;
                txt.color = selected ? Cocoa : Subtle;
            }
        }

        private static int CompareWorkplacePriority(TownEconomyManager economy, OverviewBuildingRow a, OverviewBuildingRow b)
        {
            int prioA = economy.Config?.FindRule(a.Building.BuildingId)?.productionPriority ?? 50;
            int prioB = economy.Config?.FindRule(b.Building.BuildingId)?.productionPriority ?? 50;
            if (prioA != prioB) return prioA.CompareTo(prioB);
            int nameCmp = string.CompareOrdinal(a.Building.BuildingId, b.Building.BuildingId);
            return nameCmp != 0 ? nameCmp : a.Building.InstanceId.CompareTo(b.Building.InstanceId);
        }

        private void BindOverviewWorkplaceRow(RosterRow row, OverviewBuildingRow b, TownEconomyManager economy, int idle, int index)
        {
            row.Building = b.Building;
            row.Worker = null;
            row.CardBackground.color = index % 2 == 0 ? Card : Cream;

            // 3D Building thumbnail
            Sprite thumb = ResolveBuildingThumbnail(b.Building);
            CozyUiTheme.StyleIconImage(row.ThumbIcon, thumb ?? CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.BuildTab), Color.white);
            row.ThumbFrame.color = MilestoneCream;

            row.Title.rectTransform.sizeDelta = new Vector2(132f, 20f);
            var group = _staffGroups[b.Building.BuildingId];
            row.Title.text = BindGroupTitle(row,b,group);
            if (row.Individual) row.CardBackground.color = CozyUiTheme.SoftRecess;
            row.BadgeBackground.rectTransform.anchoredPosition = new Vector2(196f, -7f);
            row.BadgeBackground.rectTransform.sizeDelta = new Vector2(54f, 18f);
            row.Badge.rectTransform.sizeDelta = new Vector2(50f, 18f);

            bool constructed = b.Building.IsConstructed;
            bool missingInput = !string.IsNullOrEmpty(b.StatusText) && b.StatusText.Contains("缺");
            bool full = b.AssignedWorkerCount >= b.MaxWorkers && b.MaxWorkers > 0;
            bool hasWorkers = b.AssignedWorkerCount > 0;

            Color accentColor;
            if (!constructed)
            {
                accentColor = CozyUiTheme.AccentSky;
                SetRowBadge(row, "施工中", SkyTagBg, SkyTagInk);
            }
            else if (missingInput)
            {
                accentColor = SoftRed;
                SetRowBadge(row, "缺原料", AlertCoralBg, AlertCoralInk);
            }
            else if (!hasWorkers)
            {
                accentColor = Honey;
                SetRowBadge(row, "待派人", UsageTagBg, MilestoneCaramel);
            }
            else
            {
                accentColor = CozyUiTheme.PositiveGreen;
                var rule = economy.Config?.FindRule(b.Building.BuildingId);
                string activeTag = b.ActiveWorkerCount == 0 ? "已排班" :
                    rule != null && rule.isRetailStore ? "营业中" : "生产中";
                SetRowBadge(row, activeTag, SourceTagBg, MilestoneMintInk);
            }
            row.AccentBar.color = accentColor;

            // Subtitle: exact bottleneck when stalled, otherwise crisp recipe/output with inline resource icons!
            row.Details.rectTransform.sizeDelta = new Vector2(192f, 20f);
            if (!constructed)
            {
                row.Details.text = "施工中";
                row.Details.color = SkyTagInk;
            }
            else if (missingInput)
            {
                row.Details.text = b.StatusText;
                row.Details.color = AlertCoralInk;
            }
            else
            {
                var productionLine=economy.GetProductionState(b.Building);
                row.Details.text = productionLine!=null && productionLine.Line>0 ? productionLine.LineName :
                    FormatWorkplaceRecipeSummary(economy, b.Building.BuildingId);
                row.Details.color = Subtle;
            }

            // Right unified stepper: [-]  assigned/max + bar  [+]
            if (!row.Individual && group.Count > 1)
            {
                row.Details.text = $"{group.Ready} 栋可用 · {b.ActiveWorkerCount} 人工作中" +
                    (missingInput ? " · 缺料" : "");
            }
            row.SlotCountText.resizeTextForBestFit = true;
            row.SlotCountText.resizeTextMinSize = 9;
            row.SlotCountText.resizeTextMaxSize = 14;
            row.SlotCountText.text = $"{b.AssignedWorkerCount}/{b.MaxWorkers}";
            row.SlotCountText.color = full ? MilestoneMintInk : (hasWorkers ? Ink : Subtle);
            float fillRatio = b.MaxWorkers > 0 ? Mathf.Clamp01(b.AssignedWorkerCount / (float)b.MaxWorkers) : 0f;
            row.SlotFillBar.rectTransform.sizeDelta = new Vector2(38f * fillRatio, 5f);
            row.SlotFillBar.color = full ? CozyUiTheme.PositiveGreen : (hasWorkers ? Honey : CozyUiTheme.PillDivider);

            bool canAdd = idle > 0 && (row.Individual ? constructed && b.AssignedWorkerCount < b.MaxWorkers : group.AddTarget != null);
            bool canRemove = b.AssignedWorkerCount > 0;
            row.Add.interactable = canAdd;
            row.Remove.interactable = canRemove;
            CozyHudWidgets.SetButtonTint(row.Add, canAdd ? Honey : Card);
            CozyHudWidgets.SetButtonTint(row.Remove, Card);
        }

        private void BindOverviewFacilityRow(RosterRow row, OverviewBuildingRow b, TownEconomyManager economy, int index)
        {
            row.Building = b.Building;
            row.Worker = null;
            row.CardBackground.color = index % 2 == 0 ? Card : Cream;

            Sprite thumb = ResolveBuildingThumbnail(b.Building);
            CozyUiTheme.StyleIconImage(row.ThumbIcon, thumb ?? CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Warehouse), Color.white);
            row.ThumbFrame.color = MilestoneCream;

            row.Title.rectTransform.sizeDelta = new Vector2(132f, 20f);
            var group = _staffGroups[b.Building.BuildingId];
            row.Title.text = BindGroupTitle(row,b,group);
            if (row.Individual) row.CardBackground.color = CozyUiTheme.SoftRecess;
            row.BadgeBackground.rectTransform.anchoredPosition = new Vector2(196f, -7f);
            row.BadgeBackground.rectTransform.sizeDelta = new Vector2(54f, 18f);
            row.Badge.rectTransform.sizeDelta = new Vector2(50f, 18f);

            bool constructed = b.Building.IsConstructed;
            row.AccentBar.color = constructed ? CozyUiTheme.AccentSky : Honey;
            SetRowBadge(row, constructed ? "自动生效" : "施工中", constructed ? SkyTagBg : UsageTagBg, constructed ? SkyTagInk : MilestoneCaramel);

            GetFacilityOverviewSummary(economy, b.Building.BuildingId, b.Level, out string desc, out string pillLabel, out Color pillBg, out Color pillInk);
            row.Details.rectTransform.sizeDelta = new Vector2(192f, 20f);
            row.Details.text = desc;
            row.Details.color = Subtle;
            row.FacilityPillBg.color = pillBg;
            if (!row.Individual && group.Count > 1) row.Details.text = $"已建成 {group.Ready} 栋 · 施工中 {group.Count-group.Ready} 栋";
            row.FacilityPillText.text = row.Individual ? (constructed ? pillLabel : "尚未生效") : group.Ready == 0 ? "尚未生效" :
                group.Population > 0 ? $"人口上限 +{group.Population}" :
                group.Storage > 0 ? $"仓容 +{group.Storage}" : pillLabel;
            row.FacilityPillText.color = pillInk;
        }

        private void BindOverviewWorkerRow(RosterRow row, ITownWorkerInfo worker, int index)
        {
            row.Building = null;
            row.Worker = worker;
            row.CardBackground.color = index % 2 == 0 ? Card : Cream;

            bool assigned = TownBuildingRegistry.IsAlive(worker.AssignedBuilding);
            bool alert = worker.AIStateName == nameof(TuanziAIState.SlackSleep) || worker.AIStateName == nameof(TuanziAIState.PoutStrike);

            CozyUiTheme.StyleIconImage(row.ThumbIcon, CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Population), Color.white);
            row.ThumbFrame.color = alert ? AlertCoralBg : (assigned ? SourceTagBg : UsageTagBg);
            row.AccentBar.color = alert ? SoftRed : (assigned ? CozyUiTheme.PositiveGreen : Honey);

            row.Title.rectTransform.sizeDelta = new Vector2(102f, 20f);
            row.Title.text = worker.DisplayName;
            row.BadgeBackground.rectTransform.anchoredPosition = new Vector2(166f, -7f);
            row.BadgeBackground.rectTransform.sizeDelta = new Vector2(56f, 18f);
            row.Badge.rectTransform.sizeDelta = new Vector2(52f, 18f);

            if (alert)
                SetRowBadge(row, WorkerState(worker.AIStateName), AlertCoralBg, AlertCoralInk);
            else if (assigned)
                SetRowBadge(row, WorkerState(worker.AIStateName), SourceTagBg, MilestoneMintInk);
            else
                SetRowBadge(row, "空闲待派", UsageTagBg, MilestoneCaramel);

            row.Details.rectTransform.sizeDelta = new Vector2(166f, 20f);
            string traitPrefix = worker is ITuanziTraitProvider tp ? $"[{tp.TraitsDisplayText}] " : string.Empty;
            string duty = worker is TuanziAIController staff ? staff.FoodDuty : "";
            row.Details.text = assigned ? $"{traitPrefix}{worker.AssignedBuilding.DisplayName}{(duty.Length>0 ? " · "+duty : "")}" : $"{traitPrefix}{(worker is TuanziAIController resident && resident.IsFreeResident ? resident.LeisureLabel : "待分配")}";
            row.Details.color = assigned ? Subtle : MilestoneCaramel;

            SetStatMeter(row, 0, worker.Satiety);
            SetStatMeter(row, 1, worker.Stamina);
            SetStatMeter(row, 2, worker.Mood);
        }

        private static void SetRowBadge(RosterRow row, string text, Color bg, Color ink)
        {
            row.Badge.text = text;
            row.BadgeBackground.color = bg;
            row.Badge.color = ink;
        }

        private static void SetStatMeter(RosterRow row, int idx, float value)
        {
            float clamped = Mathf.Clamp(value, 0f, 100f);
            row.StatFills[idx].rectTransform.sizeDelta = new Vector2(OverviewStatBarWidth * (clamped / 100f), 6f);
            Color c = clamped >= 60f ? CozyUiTheme.PositiveGreen : (clamped >= 30f ? Honey : SoftRed);
            row.StatFills[idx].color = c;
            row.StatValues[idx].text = Mathf.RoundToInt(clamped).ToString();
            row.StatValues[idx].color = clamped < 30f ? AlertCoralInk : Ink;
        }

        private Sprite ResolveBuildingThumbnail(ITownBuilding building)
        {
            if (building == null) return null;
            if (building is PlacedBuildingInstance placed && placed.Definition != null && placed.Definition.thumbnail != null)
                return placed.Definition.thumbnail;

            string id = building.BuildingId;
            if (string.IsNullOrEmpty(id)) return null;
            if (_buildingThumbnailCache.TryGetValue(id, out Sprite cached)) return cached;

            Sprite found = null;
            if (_town != null && _town.GridBuilding != null && _town.GridBuilding.Catalog != null)
            {
                foreach (var def in _town.GridBuilding.Catalog.buildings)
                {
                    if (def != null && def.buildingId == id)
                    {
                        found = def.thumbnail;
                        break;
                    }
                }
            }
            _buildingThumbnailCache[id] = found;
            return found;
        }

        private static string FormatWorkplaceRecipeSummary(TownEconomyManager economy, string buildingId)
        {
            if (buildingId == "B_TownPlaza") return "产 金币 · 可招募与召集团子";
            var rule = economy.Config != null ? economy.Config.FindRule(buildingId) : null;
            if (rule == null) return "常规生产岗位";
            if (rule.isRetailStore) return "零售库存货品 → 金币 · 快乐爱心";

            bool useAdv = economy.HasRecipeResearch(buildingId) &&
                BuildingProductionState.CanRunAdvanced(rule, economy.Inventory, economy.CurrentStarLevel);
            var ins = useAdv ? rule.advancedInputs : rule.inputs;
            var outs = useAdv ? rule.advancedOutputs : rule.outputs;

            string outStr = JoinDistinctResourceNames(outs, 2);
            if (ins == null || ins.Length == 0)
            {
                return string.IsNullOrEmpty(outStr) ? "设施运作中" : "产出 " + outStr;
            }
            string inStr = JoinDistinctResourceNames(ins, 2);
            return $"{inStr} → {outStr}";
        }

        private static string JoinDistinctResourceNames(ResourceAmount[] list, int maxItems)
        {
            if (list == null || list.Length == 0) return string.Empty;
            var names = new List<string>(maxItems);
            for (int i = 0; i < list.Length && names.Count < maxItems; i++)
            {
                string n = ResourceAmount.GetDisplayName(list[i].resource);
                if (!names.Contains(n)) names.Add(n);
            }
            return string.Join(" ", names);
        }

        private static void GetFacilityOverviewSummary(TownEconomyManager economy, string buildingId, int level,
            out string desc, out string pillLabel, out Color pillBg, out Color pillInk)
        {
            var rule = economy.Config != null ? economy.Config.FindRule(buildingId) : null;
            if (rule != null && rule.populationCapBonus > 0)
            {
                int pop = rule.GetPopulationBonus(level);
                desc = rule.staminaRecoveryBonus > 0.01f ? "住宅 · 加快回体" : "团子住宅";
                pillLabel = $"人口上限 +{pop}";
                pillBg = SourceTagBg;
                pillInk = MilestoneMintInk;
                return;
            }
            if (rule != null && rule.warehouseCapacityBonus > 0)
            {
                int cap = rule.GetWarehouseBonus(level);
                desc = "全镇物资仓容";
                pillLabel = $"仓容 +{cap}";
                pillBg = UsageTagBg;
                pillInk = MilestoneCaramel;
                return;
            }
            if (buildingId == "B_ResearchInstitute")
            {
                desc = "4 领域 · 20 项科技";
                pillLabel = "科研设施";
                pillBg = SkyTagBg;
                pillInk = SkyTagInk;
                return;
            }
            if (FestivalCatalog.IsWonder(buildingId))
            {
                desc = "5★ 奇观 · 四星可建";
                pillLabel = "终局奇观";
                pillBg = CozyUiTheme.FromHex("#F0E0FF");
                pillInk = CozyUiTheme.FromHex("#6B3FA0");
                return;
            }

            desc = "小镇设施";
            pillLabel = "设施效果";
            pillBg = SkyTagBg;
            pillInk = SkyTagInk;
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

                if (_journal)
                {
                    var row = saveOpen ? _saveCards[i] : _loadCards[i];
                    row.Background.color = Color.white;
                    row.Background.sprite = J.Art(info.exists ? "card" : "flat");
                    if (!info.exists) row.Background.color = J.Sand;
                    row.Details.text = info.exists ? detailText : "尚未保存";
                    row.Details.color = detailColor;
                    row.Delete.gameObject.SetActive(info.exists || hasBak);
                    row.Delete.GetComponentInChildren<Text>(true).text = pendingDel ? "确认删除" : "删除";
                    J.Tint(row.Delete, pendingDel ? CozyUiTheme.WarningCoral : J.Peach);
                    bool enabled = saveOpen || (info.exists && !info.isCorrupted);
                    row.Primary.gameObject.SetActive(saveOpen || info.exists);
                    row.Primary.interactable = enabled;
                    var label = row.Primary.GetComponentInChildren<Text>(true);
                    label.text = saveOpen ? (info.exists ? "覆盖保存" : "保存到此槽") : "读取存档";
                    label.color = enabled ? Color.white : J.Muted;
                    J.Tint(row.Primary, enabled ? J.Mint : J.Sand);
                    if (loadOpen) row.Recover.gameObject.SetActive(hasBak);
                    continue;
                }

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

        private void OnDemolishClicked()
        {
            if (_inspected == null) return;
            if (_demolishConfirmBuilding == _inspected && Time.unscaledTime <= _demolishConfirmUntil)
            {
                var target = _inspected;
                _demolishConfirmBuilding = null;
                _demolishConfirmUntil = 0f;
                _town.Demolish(target);
                return;
            }
            _demolishConfirmBuilding = _inspected;
            _demolishConfirmUntil = Time.unscaledTime + 3.0f;
            _town.Feedback(true, $"再点一次确认拆除「{_inspected.DisplayName}」哦");
            RefreshInspector();
        }

        private void RefreshInspector()
        {
            var building = _town.GridBuilding.SelectedBuilding;
            if (_inspected != building)
            {
                _inspectorDismissed = false;
                _demolishConfirmBuilding = null;
                _demolishConfirmUntil = 0f;
            }
            _inspected = building;
            bool visible = building != null && !_inspectorDismissed && !IsOpen(Panel.Saves) && !IsOpen(Panel.Load) && !IsOpen(Panel.Milestones) && !IsSystemMenuOpen;
            bool wasVisible = _panels[Panel.Inspector].gameObject.activeSelf;
            _panels[Panel.Inspector].gameObject.SetActive(visible);
            if (!visible)
            {
                _demolishConfirmBuilding = null;
                _demolishConfirmUntil = 0f;
                return;
            }
            if (!wasVisible) PanelOpened?.Invoke(Panel.Inspector);
            var economy = _town.Economy;
            var production = economy.GetProductionState(building);
            int count = _town.Workforce.GetAssignedWorkerCount(building);
            int max = economy.GetMaxWorkers(building);
            float progress = building.IsConstructed ? production?.CycleProgress ?? 1f : building.ConstructionProgress;
            if (_inspectTitle != null) _inspectTitle.text = $"{building.DisplayName} · Lv{building.CurrentLevel}";
            _inspectStatus.text = $"{(building.IsConstructed ? production?.StatusText ?? "已完工" : "施工中")}    {progress:P0}";
            if (_inspectSynergy != null)
            {
                var synSvc = BuildingSynergyRegistry.Current;
                if (BuildingSynergyRegistry.IsAlive(synSvc))
                {
                    var matches = new List<BuildingSynergyMatch>(4);
                    synSvc.GetSynergiesForBuilding(building, matches);
                    if (matches.Count > 0)
                    {
                        _inspectSynergy.gameObject.SetActive(true);
                        _inspectSynergy.text = $"协同「{matches[0].Def.Title}」{matches[0].Def.BonusSummary}" + (matches.Count > 1 ? $" (+{matches.Count - 1})" : "");
                    }
                    else
                    {
                        _inspectSynergy.gameObject.SetActive(false);
                    }
                }
                else _inspectSynergy.gameObject.SetActive(false);
            }
            _progress.rectTransform.sizeDelta = new Vector2(280f * Mathf.Clamp01(progress), 7f);
            for (int i = 0; i < _variants.Length; i++)
            {
                CozyHudWidgets.SetButtonTint(_variants[i], i == building.CurrentVariant ? Honey : Card);
                _variants[i].interactable = building.IsConstructed;
            }

            bool isWonder = FestivalCatalog.IsWonder(building.BuildingId);
            _upgrade.interactable = isWonder ? OpenWonderBuilding != null : building.IsConstructed && building.CurrentLevel < 4;
            _upgrade.GetComponentInChildren<Text>().text = isWonder
                ? "查看奇观"
                : (building.CurrentLevel == 4 ? "Lv4 已满级" : $"升至 Lv{building.CurrentLevel + 1}");
            _relocate.interactable = building.IsConstructed;
            if (_demolish != null)
            {
                bool confirming = _demolishConfirmBuilding == building && Time.unscaledTime <= _demolishConfirmUntil;
                if (!confirming && _demolishConfirmBuilding == building) _demolishConfirmBuilding = null;
                var label = _demolish.GetComponentInChildren<Text>();
                if (label != null) label.text = confirming ? "确认拆除" : "拆除";
                CozyHudWidgets.SetButtonTint(_demolish, confirming ? SoftRed : Card);
            }
            _inspectCosts.text = isWonder || building.CurrentLevel == 4 ? string.Empty : "升级费用  " + FormatResources(economy.GetUpgradeStepCost(building.BuildingId, building.CurrentLevel + 1));
            bool plaza = building.BuildingId == "B_TownPlaza" && building.IsConstructed;
            if (plaza)
            {
                string recruitCost = "招募费用  " + economy.FormatRecruitCost();
                _inspectCosts.text = string.IsNullOrEmpty(_inspectCosts.text) ? recruitCost : _inspectCosts.text + "\n" + recruitCost;
            }

            float costsH = string.IsNullOrEmpty(_inspectCosts.text)
                ? 0f
                : MeasureWrappedTextHeight(_inspectCosts, _inspectCostsMetrics, 280f, minHeight: 20f);
            _inspectCosts.rectTransform.sizeDelta = new Vector2(280f, costsH);
            float jobsY = costsH > 0f ? 164f + costsH + 8f : 168f;
            _inspectJobs.rectTransform.anchoredPosition = new Vector2(12f, -jobsY);
            ((RectTransform)_unassign.transform).anchoredPosition = new Vector2(158f, -jobsY);
            ((RectTransform)_assign.transform).anchoredPosition = new Vector2(194f, -jobsY);
            ((RectTransform)_fill.transform).anchoredPosition = new Vector2(230f, -jobsY);
            float plazaY = jobsY + 38f;
            ((RectTransform)_recruit.transform).anchoredPosition = new Vector2(12f, -plazaY);
            ((RectTransform)_rally.transform).anchoredPosition = new Vector2(156f, -plazaY);

            _inspectJobs.text = $"岗位  {count}/{max}";
            _assign.gameObject.SetActive(max>0);
            _unassign.gameObject.SetActive(max>0);
            _fill.gameObject.SetActive(max>0);
            _assign.interactable = _fill.interactable = building.IsConstructed && count < max;
            _unassign.interactable = count > 0;
            _recruit.gameObject.SetActive(plaza);
            _rally.gameObject.SetActive(plaza);
            _rally.interactable = economy.RallyCooldownRemaining <= 0f;
            bool station = building.BuildingId == MarketCatalog.Station;
            bool line = building.BuildingId == MarketCatalog.Materials || building.BuildingId == MarketCatalog.Fine;
            _lineButton.gameObject.SetActive(station || line);
            if(station || line)
            {
                ((RectTransform)_lineButton.transform).anchoredPosition = new Vector2(12,-plazaY);
                _lineButton.interactable = building.IsConstructed && (station || production != null);
                _lineButton.GetComponentInChildren<Text>().text = station ? "打开回收站 · 库存换金币" :
                    $"切换产线  ·  {production?.LineName ?? "联合生产"}";
                if(station && building.IsConstructed)
                {
                    _inspectStatus.text="直接回收仓库物品 · 无需安排岗位";
                    _inspectJobs.text=$"回收加成  +{(building.CurrentLevel-1)*10}%";
                }
            }
            float targetHeight = plaza || station || line ? plazaY + 44f : jobsY + 42f;
            RectTransform inspectorRoot = _panels[Panel.Inspector];
            if (!Mathf.Approximately(inspectorRoot.sizeDelta.y, targetHeight))
                inspectorRoot.sizeDelta = new Vector2(inspectorRoot.sizeDelta.x, targetHeight);
        }
    }
}
