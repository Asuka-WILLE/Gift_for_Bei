using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.GridBuilding;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TuanTuanTown.Sandbox.S7
{
    public sealed partial class TownS7Hud : MonoBehaviour
    {
        public enum Panel { Warehouse, Milestones, Orders, Overview, Saves, Inspector, Sandbox }

        private static readonly Color Ink = new Color32(36, 54, 44, 255);
        private static readonly Color Subtle = new Color32(91, 107, 91, 255);
        private static readonly Color Forest = new Color32(37, 77, 62, 255);
        private static readonly Color Mint = new Color32(218, 236, 222, 255);
        private static readonly Color Paper = new Color32(255, 250, 236, 255);
        private static readonly Color Card = new Color32(245, 237, 217, 255);
        private static readonly Color Gold = new Color32(237, 193, 110, 255);
        private static readonly Color Warning = new Color32(153, 66, 45, 255);
        private static readonly string[] Categories = { "1★建筑", "2★建筑", "3★建筑", "Pack2路灯小品", "道路", "全装饰与动物", "地表刷", "工具" };
        private static readonly Panel[] LeftPanels = { Panel.Warehouse, Panel.Orders, Panel.Overview, Panel.Sandbox };
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopRight = new Vector2(1f, 1f);
        private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
        private const int BuildPageSize = 9;

        private readonly List<RectTransform> _blockers = new List<RectTransform>();
        private readonly Dictionary<Panel, RectTransform> _panels = new Dictionary<Panel, RectTransform>();
        private readonly Dictionary<Panel, Button> _panelButtons = new Dictionary<Panel, Button>();
        private readonly List<BuildChoice>[] _choices = new List<BuildChoice>[Categories.Length];
        private readonly Button[] _tabs = new Button[Categories.Length];
        private readonly Button[] _tiles = new Button[BuildPageSize];
        private readonly Text[] _tileTitles = new Text[BuildPageSize];
        private readonly Text[] _tileDetails = new Text[BuildPageSize];
        private readonly Button[] _speedButtons = new Button[4];
        private readonly Button[] _brushSizes = new Button[3];
        private readonly List<Notice> _notices = new List<Notice>();
        private TownS7Controller _town;
        private Font _font;
        private RectTransform _root, _feedbackLayer;
        private Canvas _canvas;
        private Text _coreStock, _population, _star, _zone, _zoneHint, _buildPage, _toolNote;
        private Button _freeBuild, _previousBuild, _nextBuild, _promote, _unlock;
        private int _category, _page;
        private float _untilRefresh;

        private sealed class BuildChoice
        {
            public string Name, Detail;
            public Action Activate;
            public Func<bool> Selected;
            public BuildingDefinitionSO Building;
            public Color? Swatch;
        }

        private sealed class Notice
        {
            public RectTransform Rect;
            public Text Label;
            public Vector3? Position;
            public float Age;
        }

        public Canvas Canvas => _canvas;
        public RectTransform TopBar { get; private set; }
        public RectTransform BuildBar { get; private set; }
        public bool IsVisible => _canvas != null && _canvas.gameObject.activeInHierarchy;
        public int BuildChoiceCount(int category) => _choices[category].Count;
        public RectTransform GetPanel(Panel panel) => _panels[panel];

        public void Build(TownS7Controller town)
        {
            _town = town;
            _font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei UI", "Microsoft YaHei", "Noto Sans CJK SC", "PingFang SC", "WenQuanYi Zen Hei", "Arial" }, 24);
            if (FindObjectOfType<EventSystem>() == null)
            {
                var input = new GameObject("S7 UI Input", typeof(EventSystem), typeof(StandaloneInputModule));
                input.transform.SetParent(transform, false);
            }
            var ui = new GameObject("S7 HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            ui.transform.SetParent(transform, false);
            _root = (RectTransform)ui.transform;
            _canvas = ui.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = town.CameraController.ControlledCamera;
            _canvas.planeDistance = 1f;
            _canvas.overrideSorting = true;
            _canvas.sortingOrder = 100;
            var scaler = ui.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0f;

            BuildTopBar();
            BuildChoices();
            BuildBottomBar();
            BuildPanels();
            _feedbackLayer = Rect("Feedback", _root, TopLeft, 0, 0, 0, 0);
            EventBus.Subscribe<EconomyActionFeedbackEvent>(OnFeedback);
            EventBus.Subscribe<ProductionCompletedEvent>(OnProduction);
            EventBus.Subscribe<StoreSaleCompletedEvent>(OnSale);
            EventBus.Subscribe<TuanziConsumedFoodEvent>(OnFood);
            _town.SlotsChanged += OnSlotsChanged;
            Refresh();
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<EconomyActionFeedbackEvent>(OnFeedback);
            EventBus.Unsubscribe<ProductionCompletedEvent>(OnProduction);
            EventBus.Unsubscribe<StoreSaleCompletedEvent>(OnSale);
            EventBus.Unsubscribe<TuanziConsumedFoodEvent>(OnFood);
            if (_town != null) _town.SlotsChanged -= OnSlotsChanged;
            if (_font != null)
            {
                if (Application.isPlaying) Destroy(_font);
                else DestroyImmediate(_font);
            }
        }

        public void SetVisible(bool visible) => _canvas.gameObject.SetActive(visible);
        public bool IsPointOverUi(Vector2 point)
        {
            if (!IsVisible) return false;
            foreach (var rect in _blockers)
            {
                if (rect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rect, point, _canvas.worldCamera))
                    return true;
            }
            return false;
        }

        private void BuildTopBar()
        {
            TopBar = Surface("顶栏", _root, TopCenter, -626, 10, 1252, 88, Paper);
            Surface("小镇", TopBar, TopLeft, 8, 8, 146, 72, Forest, false);
            Label(TopBar, "团团镇", 18, 10, 122, 32, 23, Paper, TextAnchor.MiddleCenter, true);
            _population = Label(TopBar, "", 18, 44, 122, 27, 14, Mint, TextAnchor.MiddleCenter);
            _coreStock = Label(TopBar, "", 170, 6, 694, 33, 16, Ink, bold: true);
            LinkPanel(TopBar, Panel.Warehouse, "仓库", 870, 8, 78);
            _star = Label(TopBar, "", 964, 8, 65, 32, 21, Forest, TextAnchor.MiddleCenter, true);
            _zone = Label(TopBar, "", 1035, 8, 206, 32, 15, Ink);

            for (int i = 0; i < _speedButtons.Length; i++)
            {
                float speed = TownS7Controller.Speeds[i];
                _speedButtons[i] = Button(TopBar, $"{speed:0}x", 170 + 43 * i, 47, 38, 31, () => _town.SetSimSpeed(speed));
            }
            _freeBuild = Button(TopBar, "免费建造", 344, 47, 112, 31, _town.ToggleFreeBuild);
            Button(TopBar, "快存", 462, 47, 56, 31, () => _town.QuickSave());
            Button(TopBar, "快读", 524, 47, 56, 31, () => _town.QuickLoad());
            LinkPanel(TopBar, Panel.Orders, "商队订单", 593, 47, 91);
            LinkPanel(TopBar, Panel.Overview, "总览排班", 690, 47, 91);
            LinkPanel(TopBar, Panel.Saves, "存档管理", 787, 47, 91);
            _promote = Button(TopBar, "晋升星级", 894, 47, 89, 31, () => _town.TryPromoteStarLevel());
            _unlock = Button(TopBar, "解锁下一片区", 989, 47, 126, 31, () => _town.TryUnlockNextZone());
            LinkPanel(TopBar, Panel.Milestones, "条件与目标", 1121, 47, 122);
        }

        private void LinkPanel(RectTransform parent, Panel panel, string name, int x, int y, int width)
        {
            _panelButtons.Add(panel, Button(parent, name, x, y, width, 31, () => SetPanelOpen(panel, !_panels[panel].gameObject.activeSelf)));
        }

        private void BuildChoices()
        {
            for (int i = 0; i < _choices.Length; i++) _choices[i] = new List<BuildChoice>();
            var grid = _town.GridBuilding;
            foreach (var building in grid.Catalog.buildings)
                _choices[building.unlockStar - 1].Add(new BuildChoice
                {
                    Name = building.displayName,
                    Building = building,
                    Activate = () => _town.BeginPlaceBuilding(building.buildingId),
                    Selected = () => grid.CurrentMode == BuildToolMode.PlaceBuilding && grid.ActiveBuildingDef == building
                });
            var pack2 = new HashSet<string>(_town.Pack2Props);
            foreach (var decor in grid.Catalog.decorations)
            {
                var choice = new BuildChoice
                {
                    Name = decor.displayName,
                    Detail = $"{decor.subFootprint.x} × {decor.subFootprint.y} 米",
                    Activate = () => _town.BeginPlaceDecor(decor.decorId),
                    Selected = () => grid.CurrentMode == BuildToolMode.PlaceDecor && grid.ActiveDecorDef == decor
                };
                _choices[5].Add(choice);
                if (pack2.Contains(decor.decorId)) _choices[3].Add(choice);
            }
            foreach (var road in grid.Catalog.roadStyles)
                _choices[4].Add(new BuildChoice
                {
                    Name = road.displayName, Detail = "按住拖动画路",
                    Activate = () => _town.BeginPlaceRoad(road.styleId),
                    Selected = () => grid.CurrentMode == BuildToolMode.PlaceRoad && grid.ActiveRoadStyle == road
                });
            foreach (var ground in grid.Catalog.groundMaterials)
                _choices[6].Add(new BuildChoice
                {
                    Name = ground.displayName,
                    Swatch = ground.swatchColor,
                    Activate = () => _town.BeginPaintGround(ground.groundId),
                    Selected = () => grid.CurrentMode == BuildToolMode.PaintGround && grid.ActiveGroundMaterial == ground
                });
            _choices[7].Add(new BuildChoice { Name = "抓取 / 投掷", Detail = "右键可取消工具", Activate = _town.EnterGrabMode, Selected = () => grid.CurrentMode == BuildToolMode.None });
            _choices[7].Add(new BuildChoice { Name = "拆除", Detail = "点击建筑或装饰", Activate = _town.BeginDemolish, Selected = () => grid.CurrentMode == BuildToolMode.Demolish });
            _choices[7].Add(new BuildChoice { Name = "擦除道路", Detail = "按住拖动擦除", Activate = _town.BeginEraseRoad, Selected = () => grid.CurrentMode == BuildToolMode.EraseRoad });
            _choices[7].Add(new BuildChoice { Name = "镜头归位", Detail = "快捷键 H", Activate = _town.ResetCamera });
        }

        private void BuildBottomBar()
        {
            BuildBar = Surface("建造栏", _root, BottomCenter, -626, -125, 1252, 115, Paper);
            for (int i = 0; i < Categories.Length; i++)
            {
                int category = i;
                _tabs[i] = Button(BuildBar, Categories[i], 8 + i * 117, 8, 111, 31, () => SelectCategory(category));
            }
            _toolNote = Label(BuildBar, "", 948, 8, 289, 31, 13, Subtle, TextAnchor.MiddleRight);
            for (int i = 0; i < _brushSizes.Length; i++)
            {
                int size = i + 1;
                _brushSizes[i] = Button(BuildBar, $"{size} 格", 1081 + 54 * i, 8, 49, 31, () => _town.GridBuilding.SetGroundBrushSize(size));
            }
            for (int i = 0; i < BuildPageSize; i++)
            {
                int item = i;
                _tiles[i] = Button(BuildBar, "", 8 + i * 123, 47, 117, 60, () =>
                {
                    _choices[_category][_page * BuildPageSize + item].Activate();
                    Refresh();
                });
                var tile = (RectTransform)_tiles[i].transform;
                _tileTitles[i] = Label(tile, "", 2, 5, 113, 27, 14, Ink, TextAnchor.MiddleCenter, true);
                _tileDetails[i] = Label(tile, "", 2, 33, 113, 19, 11, Subtle, TextAnchor.MiddleCenter);
            }
            _previousBuild = Button(BuildBar, "‹", 1122, 49, 34, 33, () => ChangeBuildPage(-1), 22);
            _nextBuild = Button(BuildBar, "›", 1207, 49, 34, 33, () => ChangeBuildPage(1), 22);
            _buildPage = Label(BuildBar, "", 1157, 49, 50, 33, 14, Ink, TextAnchor.MiddleCenter);
        }

        public void SelectCategory(int category)
        {
            _category = category;
            _page = 0;
            RefreshBuildBar();
        }

        private void ChangeBuildPage(int delta)
        {
            _page = Mathf.Clamp(_page + delta, 0, LastBuildPage);
            RefreshBuildBar();
        }

        private int LastBuildPage => Mathf.Max(0, (_choices[_category].Count - 1) / BuildPageSize);

        private void RefreshBuildBar()
        {
            for (int i = 0; i < _tabs.Length; i++) SetButtonColor(_tabs[i], i == _category ? Gold : Card);
            for (int i = 0; i < BuildPageSize; i++)
            {
                int index = _page * BuildPageSize + i;
                bool exists = index < _choices[_category].Count;
                _tiles[i].gameObject.SetActive(exists);
                if (!exists) continue;
                var choice = _choices[_category][index];
                bool locked = choice.Building != null && !_town.Economy.FreeBuildMode && choice.Building.unlockStar > _town.Economy.CurrentStarLevel;
                _tileTitles[i].text = choice.Name;
                _tileDetails[i].text = locked ? $"需 {choice.Building.unlockStar}★" : choice.Building != null
                    ? FormatResources(_town.Economy.GetBuildCost(choice.Building.buildingId, 1), " ") : choice.Detail;
                SetButtonColor(_tiles[i], choice.Selected?.Invoke() == true ? Gold : locked ? Card : choice.Swatch.HasValue ? Color.Lerp(Paper, choice.Swatch.Value, 0.45f) : Mint);
            }
            _buildPage.text = $"{_page + 1} / {LastBuildPage + 1}";
            _previousBuild.interactable = _page > 0;
            _nextBuild.interactable = _page < LastBuildPage;
            bool paintCategory = _category == 6;
            for (int i = 0; i < _brushSizes.Length; i++)
            {
                _brushSizes[i].gameObject.SetActive(paintCategory);
                SetButtonColor(_brushSizes[i], _town.GridBuilding.GroundBrushSize == i + 1 ? Gold : Card);
            }
            _toolNote.rectTransform.sizeDelta = new Vector2(paintCategory ? 122 : 289, 31);
            _toolNote.text = paintCategory ? "地表笔刷尺寸" : _town.GridBuilding.CurrentMode == BuildToolMode.None ? "拖拽团子抓抛 · H 镜头归位" : "R 旋转 · 右键取消";
        }

        private void Update() => Tick(Time.unscaledDeltaTime);

        public void Tick(float delta)
        {
            if (_canvas == null) return;
            for (int i = _notices.Count - 1, toast = 0; i >= 0; i--)
            {
                var notice = _notices[i];
                notice.Age += delta;
                if (notice.Age > (notice.Position.HasValue ? 2.3f : 4f))
                {
                    _blockers.Remove(notice.Rect);
                    notice.Rect.gameObject.SetActive(false);
                    if (Application.isPlaying) Destroy(notice.Rect.gameObject);
                    else DestroyImmediate(notice.Rect.gameObject);
                    _notices.RemoveAt(i);
                    continue;
                }
                var rect = notice.Rect;
                if (notice.Position.HasValue)
                {
                    var cam = _canvas.worldCamera;
                    Vector3 screen = cam.WorldToScreenPoint(notice.Position.Value + Vector3.up * notice.Age * 0.55f);
                    notice.Label.enabled = screen.z > 0;
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(_feedbackLayer, screen, cam, out Vector2 point);
                    rect.anchoredPosition = point - new Vector2(95, 0);
                }
                else
                {
                    float x = 14f;
                    foreach (var left in LeftPanels)
                        if (IsOpen(left)) x += _panels[left].rect.width + 10f;
                    rect.anchoredPosition = new Vector2(x, -108f - 34f * toast++);
                }
            }
            _untilRefresh -= delta;
            if (_untilRefresh <= 0f) Refresh();
        }

        public void Refresh()
        {
            if (_canvas == null) return;
            _untilRefresh = 0.22f;
            var economy = _town.Economy;
            var grid = _town.GridBuilding;
            _coreStock.text = $"原木 {economy.GetAmount(TownResourceType.Wood)}   石材 {economy.GetAmount(TownResourceType.Stone)}   " +
                $"加工材 {economy.GetAmount(TownResourceType.Plank)}/{economy.GetAmount(TownResourceType.Brick)}   " +
                $"食物 {economy.GetAmount(TownResourceType.Bread) + economy.GetAmount(TownResourceType.MilkTea) + economy.GetAmount(TownResourceType.WarmMeal)}   " +
                $"金币 {economy.GetAmount(TownResourceType.Gold)}   爱心 {economy.GetAmount(TownResourceType.HappyHeart)}";
            _population.text = $"人口 {economy.CurrentPopulation} / {economy.PopulationCapacity}";
            _star.text = $"{economy.CurrentStarLevel} ★";
            _zone.text = grid.GetZoneDisplayName(grid.UnlockedTier);
            _promote.interactable = economy.CurrentStarLevel < 3;
            _unlock.interactable = grid.UnlockedTier < grid.MaxTier;
            for (int i = 0; i < _speedButtons.Length; i++) SetButtonColor(_speedButtons[i], TownS7Controller.Speeds[i] == _town.SimSpeed ? Gold : Card);
            SetButtonColor(_freeBuild, economy.FreeBuildMode ? Gold : Card);
            _freeBuild.GetComponentInChildren<Text>().text = economy.FreeBuildMode ? "免费建造：开" : "免费建造：关";
            RefreshBuildBar();
            RefreshPanels();
        }

        private void OnFeedback(EconomyActionFeedbackEvent e) => AddNotice(e.Message, e.IsWarning, e.HasWorldPosition ? (Vector3?)e.WorldPosition : null);
        private void OnProduction(ProductionCompletedEvent e)
        {
            if (e.BuildingObject != null) AddNotice($"+{e.OutputAmount} {ResourceAmount.GetDisplayName(e.OutputResource)}", false,
                e.BuildingObject.transform.position + Vector3.up * 4f);
        }
        private void OnSale(StoreSaleCompletedEvent e)
        {
            if (e.StoreObject != null) AddNotice($"零售  +{e.GoldEarned} 金币  +{e.HeartEarned} 爱心", false, e.StoreObject.transform.position + Vector3.up * 4f);
        }
        private void OnFood(TuanziConsumedFoodEvent e)
        {
            if (e.TuanziObject != null) AddNotice(e.FallbackDryRation ? "啃干粮…" : $"吃了{ResourceAmount.GetDisplayName(e.FoodType)}",
                e.FallbackDryRation, e.TuanziObject.transform.position + Vector3.up * 1.5f);
        }

        private void AddNotice(string value, bool warning, Vector3? position)
        {
            if (string.IsNullOrEmpty(value)) return;
            int count = 0;
            for (int i = _notices.Count - 1; i >= 0; i--)
            {
                if (_notices[i].Position.HasValue != position.HasValue) continue;
                if (++count >= (position.HasValue ? 12 : 3)) _notices[i].Age = 10f;
            }
            Text label;
            RectTransform rect;
            if (position.HasValue)
            {
                label = Label(_feedbackLayer, value, 0, 0, 190, 27, 14, warning ? Warning : Ink, TextAnchor.MiddleCenter, true);
                label.gameObject.AddComponent<Outline>().effectColor = Paper;
                rect = label.rectTransform;
            }
            else
            {
                rect = Surface("提示", _feedbackLayer, TopLeft, 14, 108, 442, 30, warning ? Card : Mint);
                label = Label(rect, value, 7, 0, 428, 30, 14, warning ? Warning : Ink, TextAnchor.MiddleCenter, true);
            }
            _notices.Add(new Notice { Rect = rect, Label = label, Position = position });
        }

        private static string FormatResources(IReadOnlyList<ResourceAmount> items, string separator = " · ")
        {
            var parts = new string[items.Count];
            for (int i = 0; i < items.Count; i++) parts[i] = $"{ResourceAmount.GetDisplayName(items[i].resource)} {items[i].amount}";
            return string.Join(separator, parts);
        }

        private static RectTransform Rect(string name, RectTransform parent, Vector2 anchor, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = TopLeft;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        private RectTransform Surface(string name, RectTransform parent, Vector2 anchor, float x, float y, float w, float h, Color color, bool block = true)
        {
            var rect = Rect(name, parent, anchor, x, y, w, h);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = block;
            if (block)
            {
                _blockers.Add(rect);
                var shadow = rect.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.10f, 0.18f, 0.13f, 0.26f);
                shadow.effectDistance = new Vector2(1.5f, -3f);
            }
            return rect;
        }

        private Text Label(RectTransform parent, string title, float x, float y, float w, float h, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft, bool bold = false)
        {
            var rect = Rect(string.IsNullOrEmpty(title) ? "文本" : title, parent, TopLeft, x, y, w, h);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = _font;
            text.fontSize = size;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.color = color;
            text.alignment = align;
            text.text = title;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private Button Button(RectTransform parent, string title, float x, float y, float w, float h, Action action, int size = 14)
        {
            var rect = Rect(title, parent, TopLeft, x, y, w, h);
            var image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = button.colors;
            colors.highlightedColor = new Color(0.92f, 0.96f, 0.90f);
            colors.pressedColor = new Color(0.80f, 0.88f, 0.80f);
            colors.disabledColor = new Color(0.88f, 0.88f, 0.88f, 0.62f);
            button.colors = colors;
            SetButtonColor(button, Card);
            if (title.Length > 0) Label(rect, title, 3, 0, w - 6, h, size, Ink, TextAnchor.MiddleCenter, true);
            button.onClick.AddListener(() => { action(); Refresh(); });
            return button;
        }

        private static void SetButtonColor(Button button, Color color) => button.targetGraphic.color = color;
    }
}
