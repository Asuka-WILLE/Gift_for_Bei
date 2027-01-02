using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace TuanTuanTown.Sandbox.S7
{
    /// <summary>
    /// Phase 3B-1 cozy HUD for Town_S7 / Test_S7.
    ///
    /// Layout (1280x720 reference, three floating top capsules + one bottom build bar):
    ///   * top-left   : town name capsule, honey star badge, clickable population entry (opens the roster panel)
    ///   * top-center : resource capsule (wood / stone / food / gold / heart) - the public <see cref="TopBar"/>
    ///   * top-right  : 1x/2x/3x speed capsule, warehouse / roster / orders / goals entries, round gear (system menu)
    ///   * bottom     : compact build bar with a fold-away card row
    /// Everything else (panels, tooltip, system menu, developer overlay) is a separate rounded container that
    /// never covers the whole screen and only blocks the pointer while it is visible.
    /// </summary>
    public sealed partial class TownS7Hud : MonoBehaviour
    {
        public enum Panel { Warehouse, Milestones, Orders, Overview, Saves, Load, Inspector, Sandbox }

        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopRight = new Vector2(1f, 1f);
        private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
        private static readonly Vector2 BottomLeft = new Vector2(0f, 0f);
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        private const float TopMargin = 10f;
        private const float RowHeight = 42f;
        private const float PanelTop = 58f;
        private float BottomMargin => _journal ? 0f : 10f;
        private float BuildBarWidth => _journal ? 864f : 606f;
        private float BuildBarHeight => (_journal ? 194f : 142f) + DecorRowHeight;
        private float BuildViewportWidth => _journal ? 836f : 586f;
        private float BuildViewportHeight => _journal ? 128f : 98f;
        private float CardWidth => _journal ? 132f : 88f;
        private float CardHeight => _journal ? 120f : 94f;
        private float CardGap => _journal ? 8f : 5f;
        private const float CardTopInset = 2f;
        private const float TabWidth = 62f;
        private const float TabGap = 4f;
        private const float ChipStartX = 342f;
        private const float ChipWidth = 44f;
        private const float ChipGap = 4f;
        private const float StatsMinSeconds = 5f;
        private const float StatsWindowSeconds = 30f;
        private const float ToastTop = 70f;
        private const float ToastMaxWidth = 480f;
        private const float ToastInset = 18f;
        private const float ToastGap = 6f;
        private const float ToastDrawerGap = 8f;
        private const int ToastFontSize = 14;
        private const int MinToastFontSize = 11;
        private const int MaxScreenToasts = 2;
        private const int MaxWorldPills = 8;
        private const float WorldPillDuration = 2.45f;
        private const float IncomeCooldownSeconds = 5.0f;
        private const float IncomeBatchGraceSeconds = 0.55f;
        private const float FoodNoticeCooldownSeconds = 6.5f;

        private static Color Cream => CozyUiTheme.PanelCream;
        private static Color Card => CozyUiTheme.CardCream;
        private static Color Honey => CozyUiTheme.HighlightHoney;
        private static Color Cocoa => CozyUiTheme.HeaderCocoa;
        private static Color Ink => CozyUiTheme.InkText;
        private static Color Subtle => CozyUiTheme.SubtleText;
        private static Color HeaderText => CozyUiTheme.HeaderText;
        private static Color SoftRed => CozyUiTheme.FromHex("#DE8474");
        private static Color EmptySlot => CozyUiTheme.FromHex("#FDF9EF");
        private static Color MutedCard => CozyUiTheme.FromHex("#EFE6D4");
        private static Color NoticeWarning => CozyUiTheme.FromHex("#FBE9E4");
        private static Color IncomeGoldPill => CozyUiTheme.FromHex("#FFF9E8");
        private static Color IncomeProdPill => CozyUiTheme.FromHex("#F4FBF5");
        private static Color IncomeGoldText => CozyUiTheme.FromHex("#B56B12");
        private static Color IncomeHeartText => CozyUiTheme.FromHex("#D64B6A");
        private static Color IncomeProdText => CozyUiTheme.FromHex("#3A6D46");

        // Acceptance index mapping is preserved (0/1/2 building stars, 3 decoration subset, 4 roads,
        // 5 all decorations, 6 ground, 7 tools, 8 four-star buildings, 15 wonders). These names are internal only.
        private const int WonderCategory = 15;
        private static readonly string[] Categories = { "1★建筑", "2★建筑", "3★建筑", "街景小品", "道路", "全部装饰", "地表刷", "工具", "4★建筑", "路灯", "树木", "花草", "街具", "景观", "动物", "5★奇观" };
        private static readonly string[] TabNames = { "建筑", "道路", "装饰", "地表", "工具" };
        private static readonly CozyUiIconId[] TabIcons =
        {
            CozyUiIconId.BuildTab, CozyUiIconId.RoadTab, CozyUiIconId.DecorTab, CozyUiIconId.GroundTab, CozyUiIconId.ToolTab
        };
        private static readonly string[] StarChipLabels = { "1★", "2★", "3★" };
        private static readonly string[] StarChipLabels5 = { "1★", "2★", "3★", "4★", "5★奇观" };
        private static readonly string[] DecorChipLabels = { "全部", "花草", "树木", "路灯", "街具", "景观", "动物", "街景精选" };
        private static readonly string[] BrushChipLabels = { "1 格", "2 格", "3 格" };
        private static readonly string[] NoChipLabels = Array.Empty<string>();
        private static readonly Panel[] LeftPanels =
        {
            Panel.Warehouse, Panel.Milestones, Panel.Orders, Panel.Overview, Panel.Saves, Panel.Load, Panel.Sandbox
        };

        private static readonly TownResourceType[][] ResourceTypes =
        {
            new[] { TownResourceType.Wood },
            new[] { TownResourceType.Stone },
            new[] { TownResourceType.Bread, TownResourceType.MilkTea, TownResourceType.WarmMeal, TownResourceType.CreamCake, TownResourceType.DeluxeBento },
            new[] { TownResourceType.Gold },
            new[] { TownResourceType.HappyHeart }
        };
        private static readonly string[] ResourceNames = { "原木", "石块", "食物", "金币", "快乐爱心" };
        private static readonly string[] ResourceNotes = { string.Empty, string.Empty, "面包 · 奶茶 · 料理", string.Empty, string.Empty };
        private static readonly TownResourceType[] ResourceIcons =
        {
            TownResourceType.Wood, TownResourceType.Stone, TownResourceType.Bread, TownResourceType.Gold, TownResourceType.HappyHeart
        };

        private readonly List<RectTransform> _blockers = new List<RectTransform>();
        private readonly Dictionary<Panel, RectTransform> _panels = new Dictionary<Panel, RectTransform>();
        private readonly Dictionary<Panel, Button> _panelButtons = new Dictionary<Panel, Button>();
        private readonly List<BuildChoice>[] _choices = new List<BuildChoice>[Categories.Length];
        private readonly ResourceEntry[] _resources = new ResourceEntry[ResourceTypes.Length];
        private readonly Button[] _speedButtons = new Button[3];
        private readonly Button[] _tabs = new Button[TabNames.Length];
        private readonly Button[] _chips = new Button[DecorChipLabels.Length];
        private readonly Text[] _chipLabels = new Text[DecorChipLabels.Length];
        private readonly List<BuildCard> _cards = new List<BuildCard>(16);
        private readonly List<Notice> _notices = new List<Notice>();
        private readonly Dictionary<int, IncomeBucket> _incomeBuckets = new Dictionary<int, IncomeBucket>();
        private readonly List<int> _incomeFlushKeys = new List<int>();
        private float _hudClock;
        private float _lastFoodNoticeTime = -10f;

        private TownS7Controller _town;
        private CozyUiIconSetSO _iconSet;
        private RectTransform _root, _feedbackLayer, _toastLayer;
        private AchievementToastBanner _achievementToast;
        private Canvas _canvas;
        private CanvasScaler _scaler;
        private UnityEngine.Camera _worldCamera;
        private CanvasGroup _buildBarGroup;
        private RectTransform _expandBuildBar;
        private CozyScrollRect _buildScroll;
        private Scrollbar _buildScrollbar;
        private bool _buildBarExpanded = true;
        private float _buildBarVisibility = 1f;
        private int _screenWidth, _screenHeight;
        private Text _starText, _populationText, _toolNote;
        private Button _populationButton, _topRecruitButton;
        private Text _topRecruitLabel;
        private int _tab, _starFilter, _category;
        // Preserve original category IDs 3 (Pack 2) and 5 (all) for existing callers.
        private static readonly int[] DecorTabs = { 5, 11, 10, 9, 12, 13, 14, 3 };
        private int _decorFilter;
        private float DecorRowHeight => _tab == 2 ? (_journal ? 40f : 32f) : 0f;
        private float _untilRefresh;
        private float _statsSeconds;

        private sealed class BuildChoice
        {
            public string Name, Detail;
            public Action Activate;
            public Func<bool> Selected;
            public BuildingDefinitionSO Building;
            public DecorDefinitionSO Decor;
            public RoadStyleDefinitionSO Road;
            public Color? Swatch;
            public CozyUiIconId? Icon;
        }

        private sealed class BuildCard
        {
            public RectTransform Root;
            public Button Button;
            public Image Art, Lock, Frame;
            public Text Name, Detail;
            public readonly Image[] CostIcons = new Image[5];
            public readonly Text[] CostValues = new Text[5];
            public Vector2 BasePosition;
            public int ChoiceIndex;
        }

        private sealed class ResourceEntry
        {
            public string Name, Note;
            public TownResourceType[] Types;
            public RectTransform Rect;
            public Text Value;
            public int LastAmount;
            public bool Initialized;
            public float Pulse;
            public int BaseProduced, BaseConsumed;
        }

        private sealed class Notice
        {
            public RectTransform Rect;
            public CanvasGroup Group;
            public Text Label;
            public ILayoutElement TextMetrics;
            public Vector3? Position;
            public float Age, WidthLimit;
        }

        private sealed class IncomeBucket
        {
            public Vector3 WorldPosition;
            public readonly Dictionary<TownResourceType, int> Amounts = new Dictionary<TownResourceType, int>();
            public float NextFlushTime;
            public float LastEmitTime = -100f;
            public bool HasPending;
        }

        public Canvas Canvas => _canvas;
        public RectTransform RootRect => _root;
        public Func<bool> BlockBuildBarShortcut { get; set; }
        /// <summary>Resource capsule of the top bar (the rect the pointer review hits).</summary>
        public RectTransform TopBar { get; private set; }
        public RectTransform BuildBar { get; private set; }
        public bool IsVisible => _canvas != null && _canvas.gameObject.activeInHierarchy;

        public void RegisterExternalBlocker(RectTransform rect)
        {
            if (rect != null && !_blockers.Contains(rect)) _blockers.Add(rect);
        }
        public int BuildChoiceCount(int category) => _choices[category] != null ? _choices[category].Count : 0;
        public RectTransform GetPanel(Panel panel) => _panels.TryGetValue(panel, out var rect) ? rect : null;

        public void Build(TownS7Controller town, CozyUiIconSetSO iconSet = null)
        {
            _town = town;
            _iconSet = iconSet;
            if (FindObjectOfType<EventSystem>() == null)
            {
                var input = new GameObject("S7 UI Input", typeof(EventSystem), typeof(StandaloneInputModule));
                input.transform.SetParent(transform, false);
            }

            var ui = new GameObject("S7 HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            ui.transform.SetParent(transform, false);
            _root = (RectTransform)ui.transform;
            _canvas = ui.GetComponent<Canvas>();
            _worldCamera = town.CameraController.ControlledCamera;
            BindScreenSpaceCamera(_canvas, _worldCamera);
            if (_canvas.worldCamera != _worldCamera)
                RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            _canvas.sortingOrder = 100;
            _scaler = ui.GetComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = TownAudioSettings.GetHudReferenceResolution();
            UpdateCanvasMatch();
            TownAudioSettings.UiScaleChanged += OnUiScaleChanged;

            _journal = town.UseJournalHud;
            if (_journal) BuildJournalResources();
            else BuildTopBar();
            BuildChoices();
            BuildBottomBar();
            // Keep world floating income pills below open drawers & modals, and screen toasts below modals.
            _feedbackLayer = CozyHudWidgets.CreateRect(_root, "Feedback", TopLeft, TopLeft, Vector2.zero, Vector2.zero);
            _toastLayer = CozyHudWidgets.CreateStretched(_root, "ScreenToasts");
            BuildPanels();
            BuildTooltip();
            BuildSystemMenu();
            BuildDebugOverlay();
            ApplyCanvasLayer();

            EventBus.Subscribe<EconomyActionFeedbackEvent>(OnFeedback);
            EventBus.Subscribe<ProductionCompletedEvent>(OnProduction);
            EventBus.Subscribe<StoreSaleCompletedEvent>(OnSale);
            EventBus.Subscribe<TuanziConsumedFoodEvent>(OnFood);
            EventBus.Subscribe<StarLevelChangedEvent>(OnStarLevelChanged);
            EventBus.Subscribe<GameRestoredEvent>(OnGameRestored);
            _town.SlotsChanged += OnSlotsChanged;
            ResetResourceStats();
            Refresh();
        }

        public static void BindScreenSpaceCamera(Canvas canvas, UnityEngine.Camera worldCamera)
        {
            var overlay = worldCamera != null ? worldCamera.transform.Find("UI Overlay Camera") : null;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = overlay != null && overlay.TryGetComponent(out UnityEngine.Camera uiCamera) ? uiCamera : worldCamera;
            canvas.planeDistance = 1f;
            canvas.overrideSorting = true;
            if (canvas.worldCamera == worldCamera) return;
            SyncUiProjection(worldCamera, canvas.worldCamera);
            SetLayerRecursively(canvas.transform, LayerMask.NameToLayer("UI"));
        }

        public void ApplyCanvasLayer() => SetLayerRecursively(_root, _root.gameObject.layer);

        private static void SetLayerRecursively(Transform root, int layer)
        {
            root.gameObject.layer = layer;
            foreach (Transform child in root) SetLayerRecursively(child, layer);
        }

        public static void SyncUiProjection(UnityEngine.Camera worldCamera, UnityEngine.Camera uiCamera)
        {
            if (uiCamera.rect != worldCamera.rect) uiCamera.rect = worldCamera.rect;
            if (uiCamera.fieldOfView != worldCamera.fieldOfView) uiCamera.fieldOfView = worldCamera.fieldOfView;
            if (uiCamera.aspect != worldCamera.aspect) uiCamera.aspect = worldCamera.aspect;
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, UnityEngine.Camera camera)
        {
            if (camera == _worldCamera && _canvas != null && _canvas.worldCamera != null)
                SyncUiProjection(camera, _canvas.worldCamera);
        }

        private void OnDestroy()
        {
            if (_outlineInk != null) Destroy(_outlineInk);
            TownAudioSettings.UiScaleChanged -= OnUiScaleChanged;
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            EventBus.Unsubscribe<EconomyActionFeedbackEvent>(OnFeedback);
            EventBus.Unsubscribe<ProductionCompletedEvent>(OnProduction);
            EventBus.Unsubscribe<StoreSaleCompletedEvent>(OnSale);
            EventBus.Unsubscribe<TuanziConsumedFoodEvent>(OnFood);
            EventBus.Unsubscribe<StarLevelChangedEvent>(OnStarLevelChanged);
            EventBus.Unsubscribe<GameRestoredEvent>(OnGameRestored);
            if (_town != null) _town.SlotsChanged -= OnSlotsChanged;
            // The cozy font is owned and cached by CozyUiTheme: never destroy the shared instance.
        }

        public void SetVisible(bool visible)
        {
            if (_canvas == null) return;
            if (!visible) HideTooltip();
            _canvas.gameObject.SetActive(visible);
        }

        public bool IsPointOverUi(Vector2 point)
        {
            if (!IsVisible) return false;
            if (_worldCamera != null && _canvas.worldCamera != _worldCamera && _canvas.worldCamera != null)
                SyncUiProjection(_worldCamera, _canvas.worldCamera);
            foreach (var rect in _blockers)
            {
                if (rect != null && rect.gameObject.activeInHierarchy &&
                    RectTransformUtility.RectangleContainsScreenPoint(rect, point, _canvas.worldCamera))
                    return true;
            }
            return false;
        }

        // ---------------------------------------------------------------------------------------
        // Canvas scaling: adapt dynamically to the configured UI scale reference resolution.
        // ---------------------------------------------------------------------------------------

        private void OnUiScaleChanged(int _)
        {
            if (_scaler == null) return;
            _scaler.referenceResolution = TownAudioSettings.GetHudReferenceResolution();
            UpdateCanvasMatch();
            if (_journal) { LayoutJournalResources(); BuildBar.localScale = Vector3.one * JournalUi.Scale; }
            LayoutToasts();
        }

        private void UpdateCanvasMatch()
        {
            _screenWidth = Screen.width;
            _screenHeight = Screen.height;
            if (_scaler == null) return;
            if (_screenWidth <= 0 || _screenHeight <= 0)
            {
                _scaler.matchWidthOrHeight = 0f;
                return;
            }

            Vector2 refRes = _scaler.referenceResolution;
            float refW = refRes.x > 1f ? refRes.x : 1600f;
            float refH = refRes.y > 1f ? refRes.y : 900f;
            _scaler.matchWidthOrHeight = _screenWidth / refW <= _screenHeight / refH ? 0f : 1f;
        }

        /// <summary>
        /// Explicit viewport resolution sync (multi-resolution / 4K / 21:9 ultrawide adaptation):
        /// records the new size, recomputes the canvas match mode accurately (match width when
        /// width/refW <= height/refH, match height on 21:9 ultrawide or wider screens), re-lays out
        /// toasts and forces a canvas rebuild.
        /// </summary>
        public void SyncViewportResolution(int width, int height)
        {
            _screenWidth = width;
            _screenHeight = height;
            if (_scaler != null)
            {
                if (width <= 0 || height <= 0)
                {
                    _scaler.matchWidthOrHeight = 0f;
                }
                else
                {
                    Vector2 refRes = _scaler.referenceResolution;
                    float refW = refRes.x > 1f ? refRes.x : 1600f;
                    float refH = refRes.y > 1f ? refRes.y : 900f;
                    _scaler.matchWidthOrHeight = width / refW <= height / refH ? 0f : 1f;
                }
            }
            LayoutToasts();
            Canvas.ForceUpdateCanvases();
        }

        // ---------------------------------------------------------------------------------------
        // Top bar
        // ---------------------------------------------------------------------------------------

        private void BuildTopBar()
        {
            RectTransform town = BlockCapsule(_root, "镇名胶囊", TopLeft, new Vector2(TopMargin, -TopMargin), new Vector2(318f, RowHeight));
            Image star = CozyHudWidgets.Circle(town, "星级徽章", TopLeft, TopLeft, new Vector2(7f, -4f), 34f, Honey);
            Icon(star.rectTransform, CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Star), 10.5f, 4f, 13f);
            _starText = Label(star.rectTransform, "星数", "1", 0f, 14f, 34f, 17f, 13, Ink, TextAnchor.MiddleCenter, true);
            Label(town, "团团镇", "团团镇", 48f, 0f, 114f, RowHeight, 19, Cocoa, TextAnchor.MiddleLeft, true);
            Image population = Pill(town, "人口入口", 168f, 8f, 76f, 26f, Card, true);
            _populationButton = CozyHudWidgets.AttachButton(population.rectTransform,
                Act(() => SetPanelOpen(Panel.Overview, !IsOpen(Panel.Overview))), Card);
            Icon(population.rectTransform, CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Population), 7f, 5f, 16f);
            _populationText = Label(population.rectTransform, "人口", "0/0", 25f, 0f, 46f, 26f, 12, Ink, TextAnchor.MiddleCenter, true);
            _topRecruitButton = PillButton(town, "快捷招募", "+招募", 250f, 8f, 58f, 26f, () => _town.Recruit(out _), 12, Honey);
            _topRecruitLabel = _topRecruitButton.GetComponentInChildren<Text>();
            BindRecruitTooltip(_topRecruitButton);

            TopBar = BlockCapsule(_root, "资源胶囊", TopCenter, new Vector2(0f, -TopMargin), new Vector2(406f, RowHeight));
            for (int i = 0; i < _resources.Length; i++) BuildResourceItem(i);

            RectTransform right = BlockCapsule(_root, "右上组", TopRight, new Vector2(-TopMargin, -TopMargin), new Vector2(382f, RowHeight));
            Image speed = Pill(right, "速度胶囊", 6f, 5f, 98f, 32f, CozyUiTheme.SoftRecess, false);
            for (int i = 0; i < _speedButtons.Length; i++)
            {
                float value = TownS7Controller.Speeds[i];
                _speedButtons[i] = PillButton(speed.rectTransform, $"速度{value:0}x", $"{value:0}x",
                    4f + i * 31f, 4f, 28f, 24f, () => _town.SetSimSpeed(value), 12);
            }

            LinkPanel(right, Panel.Warehouse, "仓库", CozyUiIconId.Warehouse, 110f);
            LinkPanel(right, Panel.Overview, "排班", CozyUiIconId.Roster, 169f);
            LinkPanel(right, Panel.Orders, "订单", CozyUiIconId.Orders, 228f);
            LinkPanel(right, Panel.Milestones, "目标", CozyUiIconId.Milestones, 287f);

            CozyHudWidgets.CircleIconButton(right, "设置", CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Gear),
                TopLeft, TopLeft, new Vector2(345f, -5f), 32f, ToggleSystemMenu, _iconSet, Card, 0.56f);
        }

        private void BuildResourceItem(int index)
        {
            var entry = new ResourceEntry
            {
                Name = ResourceNames[index],
                Note = ResourceNotes[index],
                Types = ResourceTypes[index]
            };

            float x = 8f + index * 78f;
            if (index > 0) CardBox(TopBar, "资源分隔线", x - 1f, 10f, 1f, 22f, CozyUiTheme.PillDivider);
            Image hit = CozyHudWidgets.HitArea(TopBar, "资源" + entry.Name, TopLeft, TopLeft,
                new Vector2(x, 0f), new Vector2(78f, RowHeight));
            entry.Rect = (RectTransform)hit.transform;
            var relay = hit.gameObject.AddComponent<CozyHoverRelay>();
            int captured = index;
            relay.OnEnter = () => ShowTooltip(captured);
            relay.OnExit = () => HideTooltip(captured);

            Icon(entry.Rect, CozyUiTheme.GetResourceIcon(_iconSet, ResourceIcons[index]), 4f, 12f, 18f);
            entry.Value = Label(entry.Rect, "数量", "0", 24f, 0f, 52f, RowHeight, 14, Ink, TextAnchor.MiddleLeft, true);
            _resources[index] = entry;
        }

        private void LinkPanel(RectTransform parent, Panel panel, string title, CozyUiIconId icon, float x)
        {
            Button button = CozyHudWidgets.IconPillButton(parent, title, title, CozyUiTheme.GetUiIcon(_iconSet, icon),
                TopLeft, TopLeft, new Vector2(x, -5f), new Vector2(55f, 32f),
                Act(() => SetPanelOpen(panel, !IsOpen(panel))), _iconSet, 12);
            _panelButtons[panel] = button;
        }

        // ---------------------------------------------------------------------------------------
        // Build bar
        // ---------------------------------------------------------------------------------------

        private void BuildChoices()
        {
            for (int i = 0; i < _choices.Length; i++) _choices[i] = new List<BuildChoice>();
            var grid = _town.GridBuilding;
            grid.EnsureFestivalCatalog();
            foreach (var building in grid.Catalog.buildings)
            {
                int cat = FestivalCatalog.IsWonder(building.buildingId) ? WonderCategory : building.unlockStar >= 4 ? 8 : Mathf.Clamp(building.unlockStar - 1, 0, 2);
                _choices[cat].Add(new BuildChoice
                {
                    Name = building.displayName,
                    Building = building,
                    Activate = () => _town.BeginPlaceBuilding(building.buildingId),
                    Selected = () => grid.CurrentMode == BuildToolMode.PlaceBuilding && grid.ActiveBuildingDef == building
                });
            }

            var pack2 = new HashSet<string>(_town.Pack2Props);
            foreach (var decor in grid.Catalog.decorations)
            {
                var choice = new BuildChoice
                {
                    Name = decor.displayName,
                    Detail = $"{decor.subFootprint.x} × {decor.subFootprint.y} 米",
                    Decor = decor,
                    Activate = () => _town.BeginPlaceDecor(decor.decorId),
                    Selected = () => grid.CurrentMode == BuildToolMode.PlaceDecor && grid.ActiveDecorDef == decor
                };
                _choices[5].Add(choice);
                int category = 9 + (int)decor.category;
                if (category >= 9 && category < WonderCategory) _choices[category].Add(choice);
                if (pack2.Contains(decor.decorId)) _choices[3].Add(choice);
            }

            foreach (var road in grid.Catalog.roadStyles)
            {
                _choices[4].Add(new BuildChoice
                {
                    Name = road.displayName,
                    Detail = string.Empty,
                    Road = road,
                    Activate = () => _town.BeginPlaceRoad(road.styleId),
                    Selected = () => grid.CurrentMode == BuildToolMode.PlaceRoad && grid.ActiveRoadStyle == road
                });
            }

            foreach (var ground in grid.Catalog.groundMaterials)
            {
                _choices[6].Add(new BuildChoice
                {
                    Name = ground.displayName,
                    Swatch = ground.swatchColor,
                    Activate = () => _town.BeginPaintGround(ground.groundId),
                    Selected = () => grid.CurrentMode == BuildToolMode.PaintGround && grid.ActiveGroundMaterial == ground
                });
            }

            _choices[7].Add(new BuildChoice
            {
                Name = "抓取 / 投掷", Detail = string.Empty, Activate = _town.EnterGrabMode,
                Selected = () => grid.CurrentMode == BuildToolMode.None, Icon = CozyUiIconId.Population
            });
            _choices[7].Add(new BuildChoice
            {
                Name = "星愿邮局", Detail = "图纸与装饰", Activate = () => OpenWishes(), Icon = CozyUiIconId.Population
            });
            _choices[7].Add(new BuildChoice
            {
                Name = "建筑模板", Detail = "跨存档复用", Activate = OpenTemplates,
                Selected = () => grid.CurrentMode == BuildToolMode.Template, Icon = CozyUiIconId.ToolTab
            });
            _choices[7].Add(new BuildChoice
            {
                Name = "拆除", Detail = string.Empty, Activate = _town.BeginDemolish,
                Selected = () => grid.CurrentMode == BuildToolMode.Demolish && !grid.DecorOnly, Icon = CozyUiIconId.ToolTab
            });
            _choices[7].Add(new BuildChoice
            {
                Name = "移除装饰", Detail = "点底座，保留道路", Activate = _town.BeginRemoveDecor,
                Selected = () => grid.CurrentMode == BuildToolMode.Demolish && grid.DecorOnly, Icon = CozyUiIconId.DecorTab
            });
            _choices[7].Add(new BuildChoice
            {
                Name = "擦除道路", Detail = string.Empty, Activate = _town.BeginEraseRoad,
                Selected = () => grid.CurrentMode == BuildToolMode.EraseRoad, Icon = CozyUiIconId.RoadTab
            });
            _choices[7].Add(new BuildChoice
            {
                Name = "镜头归位", Detail = string.Empty, Activate = _town.ResetCamera, Icon = CozyUiIconId.Gear
            });
            _choices[7].Add(new BuildChoice
            {
                Name = "门前接路", Detail = string.Empty, Icon = CozyUiIconId.RoadTab,
                Activate = () => AddNotice($"门前接路 · 新增 {grid.RunAutoConnectFrontDoorRoads()} 格道路", false, null)
            });
            _choices[7].Add(new BuildChoice
            {
                Name = "等距路灯", Detail = string.Empty, Icon = CozyUiIconId.DecorTab,
                Activate = () => AddNotice($"等距路灯 · 新增 {grid.RunAutoEquidistantStreetlamps(6)} 盏路灯", false, null)
            });
            _choices[7].Add(new BuildChoice
            {
                Name = "街区绿化", Detail = string.Empty, Icon = CozyUiIconId.GroundTab,
                Activate = () => AddNotice($"街区绿化 · 新增 {grid.RunAutoBeautifyDistricts()} 处绿化与家具", false, null)
            });
        }

        private void BuildBottomBar()
        {
            if (_journal)
            {
                BuildBar = JournalUi.Box(_root, "建造栏", "paper", 0, 6, BuildBarWidth, BuildBarHeight, true, BottomCenter).rectTransform;
                RegisterExternalBlocker(BuildBar);
            }
            else BuildBar = Block(_root, "建造栏", BottomCenter, BottomCenter, new Vector2(0f, BottomMargin), new Vector2(BuildBarWidth, BuildBarHeight));
            _buildBarGroup = BuildBar.gameObject.AddComponent<CanvasGroup>();
            if (_journal) BuildJournalTabs();
            else BuildClassicTabs();
            BuildCardScroll();
        }

        private void BuildClassicTabs()
        {
            PillButton(BuildBar, "收起建造栏", "收起", BuildBarWidth - 64f, 5f, 56f, 26f, ToggleBuildBar, 11, Honey);

            Button expand = CozyHudWidgets.IconPillButton(_root, "展开建造栏", "建造工具箱", null,
                BottomCenter, BottomCenter, new Vector2(0f, BottomMargin), new Vector2(124f, 30f),
                ToggleBuildBar, _iconSet, 12, Honey);
            _expandBuildBar = (RectTransform)expand.transform;
            RegisterExternalBlocker(_expandBuildBar);
            _expandBuildBar.gameObject.SetActive(false);

            for (int i = 0; i < _tabs.Length; i++)
            {
                int tab = i;
                _tabs[i] = CozyHudWidgets.IconPillButton(BuildBar, "分类" + TabNames[i], TabNames[i],
                    CozyUiTheme.GetUiIcon(_iconSet, TabIcons[i]), TopLeft, TopLeft,
                    new Vector2(10f + i * (TabWidth + TabGap), -5f), new Vector2(TabWidth, 26f), Act(() => SelectTab(tab)), _iconSet, 11);
            }

            for (int i = 0; i < _chips.Length; i++)
            {
                int index = i;
                Image chip = Pill(BuildBar, "筛选" + i, ChipStartX + i * (ChipWidth + ChipGap), 5f, ChipWidth, 26f, Card, true);
                _chips[i] = CozyHudWidgets.AttachButton((RectTransform)chip.transform, Act(() => OnChipClicked(index)), Card);
                _chipLabels[i] = Label((RectTransform)chip.transform, "筛选文本", string.Empty, 2f, 0f, ChipWidth - 4f, 26f, 11, Ink, TextAnchor.MiddleCenter, true);
            }

            _toolNote = Label(BuildBar, "工具提示", string.Empty, ChipStartX, 5f, 192f, 26f, 11, Subtle, TextAnchor.MiddleRight);

        }

        private void BuildCardScroll()
        {
            // Horizontal CozyScrollRect replacing legacy 1/2 pagination: jitter-free wheel & drag scrolling.
            RectTransform viewport = CozyHudWidgets.HitArea(BuildBar, "卡片视口", TopLeft, TopLeft,
                _journal ? new Vector2(14, -56) : new Vector2(10f, -34f), new Vector2(BuildViewportWidth, BuildViewportHeight)).rectTransform;
            viewport.gameObject.AddComponent<RectMask2D>();
            _buildScroll = viewport.gameObject.AddComponent<CozyScrollRect>();
            _buildScroll.viewport = viewport;
            _buildScroll.content = CozyHudWidgets.CreateRect(viewport, "卡片列表", TopLeft, TopLeft,
                Vector2.zero, new Vector2(BuildViewportWidth, BuildViewportHeight));
            _buildScroll.horizontal = true;
            _buildScroll.vertical = false;
            _buildScroll.movementType = ScrollRect.MovementType.Clamped;
            _buildScroll.inertia = true;
            _buildScroll.decelerationRate = 0.08f;
            _buildScroll.WheelStepPixels = CardWidth + CardGap;

            Image track = CardBox(BuildBar, "建造滚动条", 14f, BuildBarHeight - 8f, BuildBarWidth - 28f, 5f, CozyUiTheme.SoftRecess, true);
            RectTransform slidingArea = CozyHudWidgets.CreateStretched(track.rectTransform, "滑动区");
            Image handle = CardBox(slidingArea, "滑块", 0f, 0f, 0f, 0f, Honey, true);
            _buildScrollbar = track.gameObject.AddComponent<Scrollbar>();
            _buildScrollbar.handleRect = handle.rectTransform;
            _buildScrollbar.targetGraphic = handle;
            _buildScrollbar.direction = Scrollbar.Direction.LeftToRight;
            _buildScroll.horizontalScrollbar = _buildScrollbar;
            _buildScroll.horizontalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

            for (int i = 0; i < 8; i++) _cards.Add(CreateCard(i));
        }

        public void ToggleBuildBar()
        {
            if (!IsVisible) return;
            _buildBarExpanded = !_buildBarExpanded;
            _buildBarGroup.interactable = _buildBarExpanded;
            if (_journal)
            {
                _allResources = false;
                HideTooltip();
                LayoutJournalResources();
                if (_buildBarExpanded) CloseAllLeftDrawers();
                else _town.EnterGrabMode();
            }
            if (_buildBarExpanded)
            {
                if (_expandBuildBar != null) _expandBuildBar.gameObject.SetActive(false);
                BuildBar.gameObject.SetActive(true);
            }
        }

        private void AnimateBuildBar(float delta)
        {
            float target = _buildBarExpanded ? 1f : 0f;
            if (_buildBarVisibility == target && (_buildBarExpanded || !BuildBar.gameObject.activeSelf)) return;
            _buildBarVisibility = Mathf.MoveTowards(_buildBarVisibility, target, delta / 0.18f);
            float eased = Mathf.SmoothStep(0f, 1f, _buildBarVisibility);
            _buildBarGroup.alpha = eased;
            BuildBar.anchoredPosition = new Vector2(0f, _journal ? (-6 - BuildBarHeight * (1f - eased)) * JournalUi.Scale : BottomMargin - BuildBarHeight * (1f - eased));
            if (_buildBarVisibility == 0f)
            {
                BuildBar.gameObject.SetActive(false);
                if (_expandBuildBar != null) _expandBuildBar.gameObject.SetActive(true);
            }
        }

        private BuildCard CreateCard(int index)
        {
            var card = new BuildCard { ChoiceIndex = index };
            Vector2 basePos = new Vector2(2f + index * (CardWidth + CardGap), -CardTopInset);
            Image background = _journal
                ? JournalUi.Box(_buildScroll.content, "卡片" + index, "card", basePos.x, -basePos.y, CardWidth, CardHeight, true)
                : CozyHudWidgets.Card(_buildScroll.content, "卡片" + index, TopLeft, TopLeft,
                basePos, new Vector2(CardWidth, CardHeight), Card, false, true);
            card.Root = (RectTransform)background.transform;
            card.BasePosition = basePos;
            card.Button = CozyHudWidgets.AttachButton(card.Root, Act(() => ActivateCard(card.ChoiceIndex)), Card);

            Image recess = CardBox(card.Root, "缩略图底座", (CardWidth - 54f) * 0.5f, 3f, 54f, 42f, CozyUiTheme.SoftRecess);
            RectTransform art = CozyHudWidgets.CreateRect(recess.rectTransform, "缩略图", Center, Center, Vector2.zero, new Vector2(40f, 40f));
            card.Art = art.gameObject.AddComponent<Image>();
            card.Art.raycastTarget = false;
            card.Art.preserveAspect = true;

            Image lockBadge = CozyHudWidgets.Circle(card.Root, "锁定", TopLeft, TopLeft, new Vector2(CardWidth - 21f, -3f), 18f, Cream, true, false);
            Icon((RectTransform)lockBadge.transform, CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Lock), 2.5f, 2.5f, 13f);
            card.Lock = lockBadge;
            card.Lock.gameObject.SetActive(false);

            card.Name = Label(card.Root, "名称", string.Empty, 3f, 46f, CardWidth - 6f, 16f, 11, Ink, TextAnchor.MiddleCenter, true);
            card.Detail = Label(card.Root, "说明", string.Empty, 3f, 64f, CardWidth - 6f, 26f, 10, Subtle, TextAnchor.MiddleCenter);
            for (int i = 0; i < card.CostIcons.Length; i++)
            {
                card.CostIcons[i] = Icon(card.Root, CozyUiTheme.GetResourceIcon(_iconSet, TownResourceType.Wood), 0f, 0f, 12f);
                card.CostValues[i] = Label(card.Root, "费用", string.Empty, 0f, 0f, 24f, 14f, 10, Ink, TextAnchor.MiddleLeft, true);
                card.CostIcons[i].gameObject.SetActive(false);
                card.CostValues[i].gameObject.SetActive(false);
            }
            if (_journal) StyleJournalCard(card);
            else card.Frame = CozyUiTheme.MakeHighlightFrame(card.Root, "选中框", new Vector2(CardWidth, CardHeight));
            card.Frame.gameObject.SetActive(false);
            if (_root != null) SetLayerRecursively(card.Root, _root.gameObject.layer);
            return card;
        }

        public Action<TownTechId> ShowBlueprint { get; set; }

        private void ActivateCard(int index)
        {
            if (index < 0 || index >= _choices[_category].Count) return;
            var choice = _choices[_category][index];
            var required = _town.Economy.RequiredBlueprint(choice.Building?.buildingId);
            if (required.HasValue && ShowBlueprint != null)
            {
                ShowBlueprint(required.Value);
                return;
            }
            if (MarketCatalog.Locked(choice.Decor?.decorId ?? choice.Building?.buildingId)) { OpenWishes(); return; }
            choice.Activate();
        }

        public void SelectCategory(int category)
        {
            _category = Mathf.Clamp(category, 0, _choices.Length - 1);
            if (_category <= 2)
            {
                _tab = 0;
                _starFilter = _category;
            }
            else if (_category == 8 || _category == WonderCategory)
            {
                _tab = 0;
                _starFilter = _category == WonderCategory ? 4 : 3;
            }
            else if (_category == 3 || _category >= 9)
            {
                _tab = 2;
                _decorFilter = Array.IndexOf(DecorTabs, _category);
            }
            else if (_category == 4)
            {
                _tab = 1;
            }
            else if (_category == 5)
            {
                _tab = 2;
                _decorFilter = 0;
            }
            else if (_category == 6)
            {
                _tab = 3;
            }
            else
            {
                _tab = 4;
            }

            _buildScroll?.ResetScrollImmediate();
            RefreshBuildBar();
        }

        private void SelectTab(int tab)
        {
            _tab = Mathf.Clamp(tab, 0, TabNames.Length - 1);
            int buildCat = _starFilter == 4 ? WonderCategory : _starFilter == 3 ? 8 : _starFilter;
            _category = _tab == 0 ? buildCat : _tab == 1 ? 4 : _tab == 2 ? DecorTabs[_decorFilter] : _tab == 3 ? 6 : 7;
            _buildScroll?.ResetScrollImmediate();
            RefreshBuildBar();
        }

        private void OnChipClicked(int index)
        {
            if (_tab == 0)
            {
                int maxChip = (_town != null && _town.Economy != null && _town.Economy.MaxStarLevel >= 4) ? 4 : 2;
                _starFilter = Mathf.Clamp(index, 0, maxChip);
                SelectTab(0);
            }
            else if (_tab == 2)
            {
                _decorFilter = index;
                SelectTab(2);
            }
            else if (_tab == 3)
            {
                _town.GridBuilding.SetGroundBrushSize(index + 1);
            }
        }

        private void RefreshBuildBar()
        {
            if (BuildBar == null || _choices[_category] == null || _buildScroll == null) return;
            var economy = _town.Economy;
            var grid = _town.GridBuilding;

            if (!_journal)
                for (int i = 0; i < _tabs.Length; i++) CozyHudWidgets.SetButtonTint(_tabs[i], i == _tab ? Honey : Card);

            BuildBar.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, BuildBarHeight);
            _buildScroll.viewport.anchoredPosition = new Vector2(_journal ? 14 : 10, -(_journal ? 56 : 34) - DecorRowHeight);
            ((RectTransform)_buildScrollbar.transform).anchoredPosition = new Vector2(14, 8-BuildBarHeight);
            string[] chipLabels = ChipLabels(out int chipCount);
            for (int i = 0; i < _chips.Length; i++)
            {
                bool show = i < chipCount;
                _chips[i].gameObject.SetActive(show);
                if (!show) continue;
                _chipLabels[i].text = chipLabels[i];
                if (!_journal)
                {
                    float w = _tab == 2 ? 68 : _tab == 0 && i == 4 ? 60 : ChipWidth;
                    var rect = (RectTransform)_chips[i].transform;
                    rect.anchoredPosition = _tab == 2 ? new Vector2(10+i*74,-35) : new Vector2(ChipStartX+i*(ChipWidth+ChipGap),-5);
                    rect.sizeDelta = new Vector2(w,26);
                    _chipLabels[i].rectTransform.sizeDelta = new Vector2(w-4,26);
                    CozyHudWidgets.SetButtonTint(_chips[i], ChipActive(i) ? Honey : Card);
                }
            }

            if (_journal) JournalTabState(chipCount);
            if (_toolNote != null) _toolNote.gameObject.SetActive(false);

            int count = _choices[_category].Count;
            while (_cards.Count < count) _cards.Add(CreateCard(_cards.Count));

            for (int i = 0; i < _cards.Count; i++)
            {
                var card = _cards[i];
                bool exists = i < count;
                card.Root.gameObject.SetActive(exists);
                if (!exists) continue;
                card.ChoiceIndex = i;
                RefreshCard(card, _choices[_category][i], economy);
            }

            float contentWidth = count > 0
                ? Mathf.Max(BuildViewportWidth, 4f + count * CardWidth + Mathf.Max(0, count - 1) * CardGap)
                : BuildViewportWidth;
            if (!Mathf.Approximately(_buildScroll.content.sizeDelta.x, contentWidth))
                _buildScroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, contentWidth);
            bool canScroll = contentWidth > BuildViewportWidth + 1f;
            _buildScroll.horizontal = canScroll;
            if (_buildScrollbar != null) _buildScrollbar.gameObject.SetActive(canScroll);
            if (!canScroll) _buildScroll.ResetScrollImmediate();
        }

        private string[] ChipLabels(out int count)
        {
            switch (_tab)
            {
                case 0:
                    if (_town != null && _town.Economy != null && _town.Economy.MaxStarLevel >= 4)
                    {
                        count = StarChipLabels5.Length;
                        return StarChipLabels5;
                    }
                    count = 3;
                    return StarChipLabels;
                case 2:
                    count = DecorChipLabels.Length;
                    return DecorChipLabels;
                case 3:
                    count = 3;
                    return BrushChipLabels;
                default:
                    count = 0;
                    return NoChipLabels;
            }
        }

        private bool ChipActive(int index)
        {
            switch (_tab)
            {
                case 0: return index == _starFilter;
                case 2: return index == _decorFilter;
                case 3: return _town.GridBuilding.GroundBrushSize == index + 1;
                default: return false;
            }
        }

        private void RefreshCard(BuildCard card, BuildChoice choice, TownEconomyManager economy)
        {
            var blueprint = economy.RequiredBlueprint(choice.Building?.buildingId);
            bool locked = choice.Building != null && !economy.FreeBuildMode &&
                (choice.Building.unlockStar > economy.CurrentStarLevel || blueprint.HasValue);
            bool selected = choice.Selected != null && choice.Selected();

            card.Name.text = Shorten(choice.Name, _journal ? 8 : 6);
            if (choice.Swatch.HasValue)
            {
                SetArt(card.Art, CozyUiTheme.RoundedCard, choice.Swatch.Value, true);
            }
            else
            {
                Sprite sprite = choice.Building != null ? choice.Building.thumbnail
                    : choice.Decor != null ? choice.Decor.thumbnail
                    : choice.Road != null ? choice.Road.thumbnail
                    : CozyUiTheme.GetUiIcon(_iconSet, choice.Icon ?? CozyUiIconId.BuildTab);
                SetArt(card.Art, sprite, Color.white, false);
            }

            card.Lock.gameObject.SetActive(locked);
            card.Frame.gameObject.SetActive(selected);
            card.Root.anchoredPosition = card.BasePosition + (selected && !_journal ? new Vector2(0f, 4f) : Vector2.zero);
            if (_journal)
            {
                card.Root.GetComponent<Image>().sprite = JournalUi.Art(selected ? "selected" : "card");
                JournalUi.Tint(card.Button, locked ? MutedCard : Color.white);
            }
            else CozyHudWidgets.SetButtonTint(card.Button, locked ? MutedCard : Card);

            bool showCosts = false;
            string detail = MarketCatalog.Locked(choice.Decor?.decorId) ? "星愿邮局解锁" : choice.Detail ?? string.Empty;
            Color detailColor = Subtle;
            var cost = Array.Empty<ResourceAmount>();
            if (MarketCatalog.Locked(choice.Building?.buildingId))
                detail = "星愿邮局解锁";
            else if (locked)
            {
                detail = blueprint.HasValue ? "需" + ResearchNode.Find(blueprint.Value).Name : $"需 {choice.Building.unlockStar}★";
                detailColor = SoftRed;
            }
            else if (choice.Building != null)
            {
                cost = economy.GetBuildCost(choice.Building.buildingId, 1);
                showCosts = cost.Length > 0;
                if (!showCosts) detail = "免费";
            }

            for (int i = 0; i < card.CostIcons.Length; i++)
            {
                bool show = showCosts && i < cost.Length;
                card.CostIcons[i].gameObject.SetActive(show);
                card.CostValues[i].gameObject.SetActive(show);
                if (!show) continue;
                var item = cost[i];
                card.CostIcons[i].sprite = CozyUiTheme.GetResourceIcon(_iconSet, item.resource);
                card.CostValues[i].text = item.amount.ToString();
                bool missing = !economy.FreeBuildMode && economy.GetAmount(item.resource) < item.amount;
                card.CostValues[i].color = missing ? SoftRed : Ink;
            }
            if (showCosts) LayoutCostPairs(card, cost);

            card.Detail.gameObject.SetActive(!showCosts);
            if (!showCosts)
            {
                card.Detail.text = detail;
                card.Detail.color = detailColor;
            }
        }

        private void LayoutCostPairs(BuildCard card, ResourceAmount[] cost)
        {
            int count = Mathf.Min(cost.Length, card.CostIcons.Length);
            if (count <= 0) return;

            if (_journal)
            {
                if (count <= 2) LayoutCostRow(card, cost, 0, count, 85, 21, 16, 2, 8, 14);
                else
                {
                    LayoutCostRow(card, cost, 0, 2, 83, 16, 14, 2, 8, 12);
                    LayoutCostRow(card, cost, 2, count - 2, 99, 16, 13, 1, 5, count == 5 ? 11 : 12);
                }
                return;
            }
            if (count <= 2)
            {
                // Single balanced row vertically centered in the compact cost slot.
                LayoutCostRow(card, cost, 0, count, rowY: 70f, rowH: 15f, iconSize: 12f, iconGap: 2.5f, pairGap: 8f, fontSize: 10);
                return;
            }

            if (count <= 4)
            {
                // Clean 2-column x 2-row grid inside 88x94 card with zero text/icon overlap.
                const float iconSize = 11f;
                const float iconGap = 2.5f;
                const float rowH = 14f;
                const int fontSize = 10;
                const float col0X = 6f;
                const float col1X = 46f;
                const float valueW = 26f;
                for (int i = 0; i < count; i++)
                {
                    int row = i / 2;
                    int col = i % 2;
                    float x = col == 0 ? col0X : col1X;
                    float y = row == 0 ? 63f : 78f;
                    PlaceCostPair(card, i, x, y, rowH, iconSize, iconGap, valueW, fontSize);
                }
                return;
            }

            // 5-item wonder foundation: 2 widest costs on row 0, 3 compact costs on row 1 inside 88x94 card.
            LayoutCostRow(card, cost, 0, 2, rowY: 63f, rowH: 14f, iconSize: 10.5f, iconGap: 2f, pairGap: 7f, fontSize: 10);
            LayoutCostRow(card, cost, 2, count - 2, rowY: 78f, rowH: 14f, iconSize: 10f, iconGap: 1.5f, pairGap: 3.5f, fontSize: 9);
        }

        private void LayoutCostRow(BuildCard card, ResourceAmount[] cost, int start, int len,
            float rowY, float rowH, float iconSize, float iconGap, float pairGap, int fontSize)
        {
            float digitW = fontSize * 0.62f;
            float pairsSumW = 0f;
            var widths = new float[len];
            for (int k = 0; k < len; k++)
            {
                string s = cost[start + k].amount.ToString();
                float valW = Mathf.Max(9f, s.Length * digitW + 2f);
                widths[k] = valW;
                pairsSumW += iconSize + iconGap + valW;
            }

            float effectiveGap = len > 1
                ? Mathf.Min(pairGap, Mathf.Max(2f, (CardWidth - 8f - pairsSumW) / (len - 1)))
                : 0f;
            float totalW = pairsSumW + Mathf.Max(0, len - 1) * effectiveGap;
            float x = Mathf.Max(4f, (CardWidth - totalW) * 0.5f);
            for (int k = 0; k < len; k++)
            {
                PlaceCostPair(card, start + k, x, rowY, rowH, iconSize, iconGap, widths[k] + 2f, fontSize);
                x += iconSize + iconGap + widths[k] + effectiveGap;
            }
        }

        private static void PlaceCostPair(BuildCard card, int i, float x, float y, float rowH,
            float iconSize, float iconGap, float valueW, int fontSize)
        {
            RectTransform iconRect = (RectTransform)card.CostIcons[i].transform;
            iconRect.sizeDelta = new Vector2(iconSize, iconSize);
            iconRect.anchoredPosition = new Vector2(x, -(y + (rowH - iconSize) * 0.5f));

            RectTransform valueRect = card.CostValues[i].rectTransform;
            valueRect.sizeDelta = new Vector2(valueW, rowH);
            valueRect.anchoredPosition = new Vector2(x + iconSize + iconGap, -y);
            card.CostValues[i].fontSize = fontSize;
        }

        private static void SetArt(Image image, Sprite sprite, Color tint, bool sliced)
        {
            image.sprite = sprite;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = !sliced;
            image.color = tint;
        }

        private static string Shorten(string value, int max)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= max) return value ?? string.Empty;
            return value.Substring(0, Mathf.Max(1, max - 1)) + "…";
        }

        // ---------------------------------------------------------------------------------------
        // Tick / refresh (no UI rebuild: only texts, tints and positions are updated)
        // ---------------------------------------------------------------------------------------

        private void Update()
        {
            if (!MarketOpen && IsVisible && (!_journal || TopBar.parent.gameObject.activeInHierarchy) && Time.timeScale > 0f && Input.GetKeyDown(KeyCode.B)
                && (BlockBuildBarShortcut == null || !BlockBuildBarShortcut()))
            {
                var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                if (selected == null || !selected.TryGetComponent(out InputField input) || !input.isFocused)
                    ToggleBuildBar();
            }
            TickMarket();
            UpdateTemplates();
            Tick(Time.unscaledDeltaTime);
        }

        public void Tick(float delta)
        {
            if (_canvas == null) return;
            if (Screen.width != _screenWidth || Screen.height != _screenHeight) UpdateCanvasMatch();
            AnimateBuildBar(delta);
            AnimateLeftDrawers(delta);

            _statsSeconds += delta;
            _hudClock += delta;
            if (_pendingPlan != null) TickNeighborhood(delta);
            if (_siteOverlay != null) TrackPlanningView(delta);
            if (_statsSeconds >= StatsWindowSeconds) ResetResourceStats();
            FlushReadyIncomeBuckets(forceAll: false);

            var placedWorldPills = new List<Vector2>(MaxWorldPills);
            for (int i = _notices.Count - 1; i >= 0; i--)
            {
                var notice = _notices[i];
                notice.Age += delta;
                float lifetime = notice.Position.HasValue ? WorldPillDuration : 4f;
                if (notice.Age > lifetime)
                {
                    RemoveNoticeAt(i);
                    continue;
                }

                if (notice.Position.HasValue)
                {
                    Vector3 vp = _worldCamera.WorldToViewportPoint(notice.Position.Value);
                    bool inFront = vp.z > 0.2f && vp.x >= -0.15f && vp.x <= 1.15f && vp.y >= -0.15f && vp.y <= 1.15f;
                    notice.Rect.gameObject.SetActive(inFront);
                    if (!inFront) continue;

                    Vector2 refRes = _scaler != null ? _scaler.referenceResolution : TownAudioSettings.GetHudReferenceResolution();
                    float rootW = _root.rect.width > 1f ? _root.rect.width : refRes.x;
                    float rootH = _root.rect.height > 1f ? _root.rect.height : refRes.y;
                    Vector2 point = new Vector2(vp.x * rootW, (vp.y - 1f) * rootH);

                    float t = Mathf.Clamp01(notice.Age / lifetime);
                    float risePx = 42f * (1f - (1f - t) * (1f - t));
                    float pillW = notice.Rect.rect.width > 1f ? notice.Rect.rect.width : notice.Rect.sizeDelta.x;
                    float clampedX = Mathf.Clamp(point.x - pillW * 0.5f, 12f, Mathf.Max(12f, rootW - pillW - 12f));
                    float clampedY = Mathf.Clamp(point.y + risePx, -(rootH - 42f), -56f);
                    Vector2 anchored = new Vector2(clampedX, clampedY);

                    // Prevent nearby floating pills from stacking on top of one another
                    for (int p = 0; p < placedWorldPills.Count; p++)
                    {
                        Vector2 other = placedWorldPills[p];
                        if (Mathf.Abs(anchored.x - other.x) < 92f && Mathf.Abs(anchored.y - other.y) < 33f)
                        {
                            anchored.y = other.y + 34f;
                        }
                    }
                    placedWorldPills.Add(anchored);
                    notice.Rect.anchoredPosition = anchored;

                    // Cozy pop-in bounce + gentle tail fade
                    float pop = notice.Age < 0.20f
                        ? Mathf.Lerp(0.72f, 1.06f, notice.Age / 0.20f)
                        : (notice.Age < 0.32f ? Mathf.Lerp(1.06f, 1.0f, (notice.Age - 0.20f) / 0.12f) : 1f);
                    notice.Rect.localScale = new Vector3(pop, pop, 1f);
                    if (notice.Group != null)
                    {
                        float fadeOut = t > 0.72f ? Mathf.Clamp01(1f - (t - 0.72f) / 0.28f) : 1f;
                        notice.Group.alpha = fadeOut;
                    }
                }
            }

            for (int i = 0; i < _resources.Length; i++)
            {
                var entry = _resources[i];
                if (entry == null || entry.Pulse <= 0f) continue;
                entry.Pulse = Mathf.Max(0f, entry.Pulse - delta / 0.45f);
                float scale = 1f + 0.16f * entry.Pulse * Mathf.Sin(entry.Pulse * 9f);
                entry.Rect.localScale = new Vector3(scale, scale, 1f);
            }

            _debug?.Tick(delta);
            if (_tooltip != null && _tooltip.gameObject.activeSelf) RefreshTooltip();
            if (_warehouseTooltip != null && _warehouseTooltip.gameObject.activeSelf)
            {
                RefreshWarehouseTooltip();
                PositionWarehouseTooltip();
            }

            _untilRefresh -= delta;
            if (_untilRefresh <= 0f) Refresh();
            else LayoutToasts();
        }

        public void Refresh()
        {
            if (_canvas == null) return;
            _untilRefresh = 0.22f;
            var economy = _town.Economy;

            for (int i = 0; i < _resources.Length; i++)
            {
                var entry = _resources[i];
                if (entry == null) continue;
                int amount = 0;
                foreach (var type in entry.Types) amount += economy.GetAmount(type);
                if (!entry.Initialized)
                {
                    entry.Initialized = true;
                    entry.LastAmount = amount;
                }
                else if (entry.LastAmount != amount)
                {
                    entry.LastAmount = amount;
                    entry.Pulse = 1f;
                }

                entry.Value.text = _journal && amount >= 1000 && amount < 100000 ? amount.ToString("#,0") : FormatCompactAmount(amount);
            }

            if (_starText != null) _starText.text = economy.CurrentStarLevel.ToString();
            if (_populationText != null) _populationText.text = $"{economy.CurrentPopulation}/{economy.PopulationCapacity}";
            bool canRecruitTop = economy.CanRecruitTuanzi(out _);
            if (_topRecruitButton != null)
            {
                CozyHudWidgets.SetButtonTint(_topRecruitButton, canRecruitTop ? Honey : Card);
                if (_topRecruitLabel != null) _topRecruitLabel.color = canRecruitTop ? Ink : Subtle;
            }
            for (int i = 0; i < _speedButtons.Length; i++)
            {
                CozyHudWidgets.SetButtonTint(_speedButtons[i], TownS7Controller.Speeds[i] == _town.SimSpeed ? Honey : Card);
            }

            RefreshBuildBar();
            RefreshPanels();
            RefreshSystemMenu();
            LayoutToasts();
        }

        private static string FormatCompactAmount(int amount)
        {
            if (amount >= 100000) return $"{amount / 10000f:0.#}万";
            return amount.ToString();
        }

        private void ResetResourceStats()
        {
            _statsSeconds = 0f;
            if (_town == null) return;
            var inventory = _town.Economy.Inventory;
            for (int i = 0; i < _resources.Length; i++)
            {
                var entry = _resources[i];
                if (entry == null) continue;
                int produced = 0, consumed = 0;
                foreach (var type in entry.Types)
                {
                    produced += inventory.GetTotalProduced(type);
                    consumed += inventory.GetTotalConsumed(type);
                }

                entry.BaseProduced = produced;
                entry.BaseConsumed = consumed;
            }
        }

        private void OnStarLevelChanged(StarLevelChangedEvent evt) => Refresh();

        private void OnGameRestored(GameRestoredEvent restored)
        {
            if (restored.Success && _journal)
            {
                _pendingPlan = null;
                _planTier = 0;
                ResetPreview();
            }
            ResetResourceStats();
            _incomeBuckets.Clear();
            if (_tooltip != null && _tooltip.gameObject.activeSelf) RefreshTooltip();
        }

        // ---------------------------------------------------------------------------------------
        // Feedback notices & cozy icon+value income pills
        // ---------------------------------------------------------------------------------------

        private void OnFeedback(EconomyActionFeedbackEvent e)
        {
            // Suppress redundant raw-text production/retail income strings already aggregated into icon+value pills
            if (e.HasWorldPosition && !e.IsWarning && !string.IsNullOrEmpty(e.Message))
            {
                string m = e.Message;
                if (m.StartsWith("售出 ", StringComparison.Ordinal) || m.StartsWith("+", StringComparison.Ordinal))
                    return;
            }
            AddNotice(e.Message, e.IsWarning, e.HasWorldPosition ? (Vector3?)e.WorldPosition : null);
        }

        private void OnProduction(ProductionCompletedEvent e)
        {
            if (e.BuildingObject == null || e.OutputAmount <= 0) return;
            QueueIncome(e.BuildingObject.GetInstanceID(), e.BuildingObject.transform.position + Vector3.up * 3.8f, e.OutputResource, e.OutputAmount);
        }

        private void OnSale(StoreSaleCompletedEvent e)
        {
            if (e.StoreObject == null) return;
            int id = e.StoreObject.GetInstanceID();
            Vector3 pos = e.StoreObject.transform.position + Vector3.up * 3.8f;
            if (e.GoldEarned > 0) QueueIncome(id, pos, TownResourceType.Gold, e.GoldEarned);
            if (e.HeartEarned > 0) QueueIncome(id, pos, TownResourceType.HappyHeart, e.HeartEarned);
        }

        private void OnFood(TuanziConsumedFoodEvent e)
        {
            if (e.TuanziObject == null) return;
            if (_hudClock - _lastFoodNoticeTime < FoodNoticeCooldownSeconds) return;
            _lastFoodNoticeTime = _hudClock;
            if (e.FallbackDryRation)
            {
                AddNotice("啃干粮…", true, e.TuanziObject.transform.position + Vector3.up * 2.1f);
            }
            else
            {
                SpawnResourcePill(e.TuanziObject.transform.position + Vector3.up * 2.1f,
                    new[] { new KeyValuePair<TownResourceType, int>(e.FoodType, 1) }, prefix: "享用", positiveSign: false);
            }
        }

        public void FlushIncomeBucketsImmediate() => FlushReadyIncomeBuckets(forceAll: true);

        private void QueueIncome(int sourceId, Vector3 worldPos, TownResourceType resource, int amount)
        {
            if (amount <= 0) return;
            if (!_incomeBuckets.TryGetValue(sourceId, out var bucket))
            {
                bucket = new IncomeBucket();
                _incomeBuckets[sourceId] = bucket;
            }
            bucket.WorldPosition = worldPos;
            bucket.Amounts.TryGetValue(resource, out int cur);
            bucket.Amounts[resource] = cur + amount;
            if (!bucket.HasPending)
            {
                bucket.HasPending = true;
                float earliestByCooldown = bucket.LastEmitTime + IncomeCooldownSeconds;
                bucket.NextFlushTime = Mathf.Max(_hudClock + IncomeBatchGraceSeconds, earliestByCooldown);
            }
        }

        private void FlushReadyIncomeBuckets(bool forceAll)
        {
            if (_incomeBuckets.Count == 0) return;
            _incomeFlushKeys.Clear();
            foreach (var kv in _incomeBuckets)
            {
                if (!kv.Value.HasPending) continue;
                if (forceAll || _hudClock >= kv.Value.NextFlushTime)
                    _incomeFlushKeys.Add(kv.Key);
            }

            for (int i = 0; i < _incomeFlushKeys.Count; i++)
            {
                var bucket = _incomeBuckets[_incomeFlushKeys[i]];
                if (bucket.Amounts.Count > 0)
                {
                    var entries = new List<KeyValuePair<TownResourceType, int>>(bucket.Amounts);
                    entries.Sort((a, b) => GetIncomeSortOrder(a.Key).CompareTo(GetIncomeSortOrder(b.Key)));
                    if (entries.Count > 3) entries.RemoveRange(3, entries.Count - 3);
                    SpawnResourcePill(bucket.WorldPosition, entries, prefix: null, positiveSign: true);
                }
                bucket.Amounts.Clear();
                bucket.HasPending = false;
                bucket.LastEmitTime = _hudClock;
            }
        }

        private static int GetIncomeSortOrder(TownResourceType type)
        {
            if (type == TownResourceType.Gold) return 0;
            if (type == TownResourceType.HappyHeart) return 1;
            return 2 + (int)type;
        }

        private static Color GetIncomeValueColor(TownResourceType type)
        {
            if (type == TownResourceType.Gold) return IncomeGoldText;
            if (type == TownResourceType.HappyHeart) return IncomeHeartText;
            return IncomeProdText;
        }

        private void EnforceNoticeLimit(bool isWorld)
        {
            int limit = isWorld ? MaxWorldPills : MaxScreenToasts;
            int count = 0;
            for (int i = _notices.Count - 1; i >= 0; i--)
            {
                if (_notices[i].Position.HasValue != isWorld) continue;
                if (++count >= limit) RemoveNoticeAt(i);
            }
        }

        private void SpawnResourcePill(Vector3 worldPos, IReadOnlyList<KeyValuePair<TownResourceType, int>> entries, string prefix, bool positiveSign)
        {
            if (entries == null || entries.Count == 0 || _feedbackLayer == null) return;
            EnforceNoticeLimit(isWorld: true);

            bool hasGoldOrHeart = false;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].Key == TownResourceType.Gold || entries[i].Key == TownResourceType.HappyHeart)
                    hasGoldOrHeart = true;
            }

            const float padX = 12f;
            const float iconSize = 19f;
            const float iconGap = 5f;
            const float itemGap = 12f;
            const float pillH = 30f;

            float cursorX = padX;
            float prefixW = !string.IsNullOrEmpty(prefix) ? prefix.Length * 13f + 6f : 0f;
            cursorX += prefixW;
            var valueWidths = new float[entries.Count];
            var valueStrings = new string[entries.Count];
            for (int i = 0; i < entries.Count; i++)
            {
                valueStrings[i] = positiveSign ? $"+{entries[i].Value}" : $"×{entries[i].Value}";
                valueWidths[i] = Mathf.Max(18f, valueStrings[i].Length * 8.6f + 2f);
                cursorX += iconSize + iconGap + valueWidths[i];
                if (i + 1 < entries.Count) cursorX += itemGap;
            }
            float totalW = cursorX + padX;

            Image pill = CozyHudWidgets.Pill(_feedbackLayer, "收益胶囊", TopLeft, TopLeft,
                Vector2.zero, new Vector2(totalW, pillH), hasGoldOrHeart ? IncomeGoldPill : IncomeProdPill, true, false);
            var group = pill.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            float x = padX;
            if (!string.IsNullOrEmpty(prefix))
            {
                Label(pill.rectTransform, "前缀", prefix, x, 0f, prefixW, pillH, 12, Subtle, TextAnchor.MiddleLeft, true);
                x += prefixW;
            }
            for (int i = 0; i < entries.Count; i++)
            {
                var item = entries[i];
                Icon(pill.rectTransform, CozyUiTheme.GetResourceIcon(_iconSet, item.Key), x, (pillH - iconSize) * 0.5f, iconSize);
                x += iconSize + iconGap;
                Label(pill.rectTransform, "数值", valueStrings[i], x, 0f, valueWidths[i], pillH, 14,
                    GetIncomeValueColor(item.Key), TextAnchor.MiddleLeft, true);
                x += valueWidths[i] + itemGap;
            }

            SetLayerRecursively(pill.rectTransform, _root.gameObject.layer);
            _notices.Add(new Notice { Rect = pill.rectTransform, Group = group, Position = worldPos });
        }

        private void AddNotice(string value, bool warning, Vector3? position)
        {
            if (string.IsNullOrEmpty(value)) return;
            EnforceNoticeLimit(position.HasValue);

            var notice = new Notice { Position = position };
            if (position.HasValue)
            {
                string trimmed = Shorten(value, 18);
                float estWidth = Mathf.Clamp(trimmed.Length * 14.5f + 32f, 88f, 276f);
                Image pill = CozyHudWidgets.Pill(_feedbackLayer, "浮动胶囊", TopLeft, TopLeft,
                    Vector2.zero, new Vector2(estWidth, 30f), warning ? NoticeWarning : Cream, true, false);
                var group = pill.gameObject.AddComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                group.interactable = false;
                notice.Rect = pill.rectTransform;
                notice.Group = group;
                notice.Label = Label(pill.rectTransform, "浮动提示", trimmed, 10f, 0f, estWidth - 20f, 30f, 13,
                    warning ? Cocoa : Ink, TextAnchor.MiddleCenter, true);
                foreach (Transform child in notice.Label.transform)
                {
                    if (!child.TryGetComponent(out ILayoutElement metrics)) continue;
                    float measured = Mathf.Clamp(Mathf.Ceil(metrics.preferredWidth) + 24f, 88f, 300f);
                    if (measured > estWidth)
                    {
                        pill.rectTransform.sizeDelta = new Vector2(measured, 30f);
                        notice.Label.rectTransform.sizeDelta = new Vector2(measured - 20f, 30f);
                    }
                    break;
                }
            }
            else
            {
                notice.Rect = CozyHudWidgets.Card(_toastLayer, "提示", TopCenter, TopCenter, new Vector2(0f, -ToastTop),
                    new Vector2(ToastMaxWidth, 36f), warning ? NoticeWarning : MilestoneCream, true, false).rectTransform;
                notice.Label = Label(notice.Rect, "提示文本", value, ToastInset, 4f, ToastMaxWidth - 2f * ToastInset, 28f,
                    ToastFontSize, warning ? Cocoa : Ink, TextAnchor.MiddleCenter, true, wrap: true);

                // SDF labels render through a child layout element with their own font metrics.
                notice.TextMetrics = notice.Label;
                foreach (Transform child in notice.Label.transform)
                {
                    if (!child.TryGetComponent(out ILayoutElement metrics)) continue;
                    notice.TextMetrics = metrics;
                    break;
                }
            }

            SetLayerRecursively(notice.Rect, _root.gameObject.layer);
            _notices.Add(notice);
            if (!position.HasValue) LayoutToasts();
        }

        private void RemoveNoticeAt(int index)
        {
            var rect = _notices[index].Rect;
            _notices.RemoveAt(index);
            rect.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(rect.gameObject);
            else DestroyImmediate(rect.gameObject);
        }

        private void LayoutToasts()
        {
            if (_toastLayer == null) return;
            float top = 0f;
            float widthLimit = 0f, left = 0f, right = 0f;
            for (int i = _notices.Count - 1; i >= 0; i--)
            {
                Notice toast = _notices[i];
                if (toast.Position.HasValue) continue;
                if (top == 0f)
                {
                    top = ToastTop;
                    if (_achievementToast == null) TryGetComponent(out _achievementToast);
                    if (_achievementToast != null && _achievementToast.IsShowing)
                    {
                        RectTransform banner = _achievementToast.BannerRoot;
                        top = Mathf.Max(top, -banner.anchoredPosition.y + banner.rect.height + ToastGap);
                    }

                    float halfWidth = _root.rect.width * 0.5f;
                    left = -halfWidth + ToastDrawerGap;
                    right = halfWidth - ToastDrawerGap;
                    foreach (var blocker in _blockers)
                    {
                        if (blocker == null || !blocker.gameObject.activeInHierarchy || blocker.anchorMin != blocker.anchorMax) continue;
                        if (blocker.anchorMin != TopLeft && blocker.anchorMin != TopRight) continue;
                        float blockerBottom = -blocker.anchoredPosition.y - blocker.rect.yMin;
                        if (blockerBottom <= top) continue;

                        float blockerX = blocker.anchoredPosition.x;
                        if (blocker.anchorMin == TopLeft)
                            left = Mathf.Max(left, -halfWidth + blockerX + blocker.rect.xMax + ToastDrawerGap);
                        else
                            right = Mathf.Min(right, halfWidth + blockerX + blocker.rect.xMin - ToastDrawerGap);
                    }

                    // Keep the center when there is room for two readable lines at the reference width.
                    float centeredWidth = 2f * Mathf.Min(-left, right);
                    widthLimit = Mathf.Min(ToastMaxWidth, centeredWidth >= 216f ? centeredWidth : right - left);
                }

                bool hasRoom = widthLimit >= 88f;
                toast.Rect.gameObject.SetActive(hasRoom);
                if (!hasRoom) continue;
                if (!Mathf.Approximately(toast.WidthLimit, widthLimit)) ResizeToast(toast, widthLimit);
                float halfToast = toast.Rect.rect.width * 0.5f;
                float x = Mathf.Clamp(0f, left + halfToast, right - halfToast);
                toast.Rect.anchoredPosition = new Vector2(x, -top);
                top += toast.Rect.rect.height + ToastGap;
            }
        }

        private static void ResizeToast(Notice toast, float widthLimit)
        {
            const float paddingY = 4f;
            const float singleHeight = 36f;
            const float doubleHeight = 52f;
            Text label = toast.Label;
            RectTransform textRect = label.rectTransform;
            label.fontSize = ToastFontSize;
            float requiredWidth = Mathf.Ceil(toast.TextMetrics.preferredWidth) + 2f * ToastInset;
            float width = Mathf.Min(widthLimit, Mathf.Max(88f, requiredWidth));
            textRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width - 2f * ToastInset);
            textRect.ForceUpdateRectTransforms();
            float textHeight = toast.TextMetrics.preferredHeight;
            while (textHeight > doubleHeight - 2f * paddingY && label.fontSize > MinToastFontSize)
            {
                label.fontSize--;
                textHeight = toast.TextMetrics.preferredHeight;
            }

            bool multiline = requiredWidth > width || label.text.IndexOf('\n') >= 0;
            float height = multiline ? doubleHeight : singleHeight;
            height = Mathf.Max(height, Mathf.Ceil(textHeight) + 2f * paddingY);
            toast.Rect.sizeDelta = new Vector2(width, height);
            textRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height - 2f * paddingY);
            toast.WidthLimit = widthLimit;
        }

        // ---------------------------------------------------------------------------------------
        // Widget shorthands (top-left origin inside the parent, y grows downwards)
        // ---------------------------------------------------------------------------------------

        private Action Act(Action action) => () =>
        {
            action();
            Refresh();
        };

        private RectTransform BlockCapsule(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            Image image = CozyHudWidgets.Pill(parent, name, anchor, anchor, position, size, Cream, true, true);
            RegisterExternalBlocker(image.rectTransform);
            return image.rectTransform;
        }

        private RectTransform Block(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            Image image = CozyHudWidgets.Panel(parent, name, anchor, pivot, position, size, null, true, true);
            RectTransform rect = (RectTransform)image.transform;
            _blockers.Add(rect);
            return rect;
        }

        private Text Label(Transform parent, string name, string content, float x, float y, float w, float h, int size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, bool bold = false, bool wrap = false)
        {
            return CozyHudWidgets.Label(parent, name, content, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(w, h), size, color, align, bold, _iconSet, wrap);
        }

        private Image Icon(Transform parent, Sprite sprite, float x, float y, float size)
        {
            return CozyHudWidgets.Icon(parent, "Icon", sprite, TopLeft, TopLeft, new Vector2(x, -y), size);
        }

        private Image CardBox(Transform parent, string name, float x, float y, float w, float h, Color tint, bool raycast = false)
        {
            return CozyHudWidgets.Card(parent, name, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(w, h), tint, false, raycast);
        }

        private Image Pill(Transform parent, string name, float x, float y, float w, float h, Color tint, bool raycast)
        {
            return CozyHudWidgets.Pill(parent, name, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(w, h), tint, false, raycast);
        }

        private Button PillButton(Transform parent, string name, string label, float x, float y, float w, float h, Action action, int size = 13, Color? tint = null)
        {
            Image image = Pill(parent, name, x, y, w, h, tint ?? Card, true);
            RectTransform rect = (RectTransform)image.transform;
            Button button = CozyHudWidgets.AttachButton(rect, Act(action), tint ?? Card);
            Label(rect, "Label", label, 3f, 0f, w - 6f, h, size, Ink, TextAnchor.MiddleCenter, true);
            return button;
        }

        private static string FormatResources(IReadOnlyList<ResourceAmount> items, string separator = " · ")
        {
            var parts = new string[items.Count];
            for (int i = 0; i < items.Count; i++) parts[i] = $"{ResourceAmount.GetDisplayName(items[i].resource)} {items[i].amount}";
            return string.Join(separator, parts);
        }
    }
}
