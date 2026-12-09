using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;
using UnityEngine.UI;

namespace TuanTuanTown.Sandbox.S6
{
    /// <summary>
    /// Phase 3B-2: bottom-centered build bar. The panel width follows the cards of the current page
    /// (96x116 cards, 64x64 catalog thumbnails, short names, cost icons + numbers), the five tabs use the
    /// existing catalog / supported modes of this scene and the card widgets are created once and cached.
    /// </summary>
    public partial class TownMvpHud
    {
        private const int TabCount = 5;
        private const int TabBuildings = 0;
        private const int TabRoads = 1;
        private const int TabDecor = 2;
        private const int TabGround = 3;
        private const int TabTools = 4;

        private const int MaxCardsPerPage = 7;
        private const int MaxCostSlots = 3;

        private const float CardWidth = 96f;
        private const float CardHeight = 116f;
        private const float CardGap = 6f;
        private const float ThumbSize = 64f;
        private const float BarPad = 8f;
        private const float TabRowGap = 6f;
        private const float TabWidth = 62f;
        private const float TabHeight = 24f;
        private const float TabGap = 4f;
        private const float ArrowSize = 30f;
        private const float BrushButtonWidth = 34f;

        private static readonly string[] TabNames = { "建筑", "道路", "装饰", "地表", "工具" };
        private static readonly CozyUiIconId[] TabIcons =
        {
            CozyUiIconId.BuildTab, CozyUiIconId.RoadTab, CozyUiIconId.DecorTab, CozyUiIconId.GroundTab, CozyUiIconId.ToolTab
        };

        private enum ChoiceKind { Building, Road, Decor, Ground, Tool }

        private sealed class BuildChoice
        {
            public ChoiceKind Kind;
            public string Id;
            public string Name;
            public Sprite Thumbnail;
            public Color Swatch;
            public bool HasSwatch;
            public ResourceAmount[] Cost;
            public int ToolIndex;
        }

        private sealed class CardView
        {
            public RectTransform Root;
            public Image Background;
            public Image Frame;
            public Image Thumb;
            public Image Swatch;
            public Text Name;
            public Text FreeLabel;
            public Image[] CostIcons;
            public Text[] CostTexts;
            public Button Button;
            public int ChoiceIndex = -1;
            public bool Selected;
            public bool Affordable = true;
        }

        private readonly List<BuildChoice>[] _choices = new List<BuildChoice>[TabCount];
        private readonly CardView[] _cards = new CardView[MaxCardsPerPage];
        private readonly Button[] _tabButtons = new Button[TabCount];
        private readonly Button[] _brushButtons = new Button[3];
        private Button _prevPageButton;
        private Button _nextPageButton;
        private Text _pageLabel;
        private Text _barHint;
        private int _tab;
        private int _page;
        private int _barSignature = -1;
        private int _shownToolMode = -1;
        private int _shownBrushSize = -1;
        private int _shownTab = -1;
        private bool _choicesBuilt;
        private GridBuildingCatalogSO _choicesCatalog;

        // ---------------------------------------------------------------------
        // Build
        // ---------------------------------------------------------------------

        private void BuildBottomBar(Transform parent)
        {
            for (int i = 0; i < TabCount; i++) _choices[i] = new List<BuildChoice>(16);

            Image panel = CozyUiTheme.MakePanel(parent, "BuildBar", new Vector2(600f, BuildBarHeight),
                CozyUiTheme.PanelCream, shadow: true, raycastTarget: true);
            _bottomBar = panel.rectTransform;
            PlaceAnchored(_bottomBar, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, BottomMargin), new Vector2(600f, BuildBarHeight));

            for (int i = 0; i < TabCount; i++)
            {
                int index = i;
                _tabButtons[i] = ChipButton(_bottomBar, "Tab" + i, CozyUiTheme.GetUiIcon(_iconSet, TabIcons[i]),
                    TabNames[i], 0f, 0f, TabWidth, TabHeight, CozyUiTheme.CardCream, 12, () => SelectTab(index));
            }

            _barHint = Label(_bottomBar, "Hint", "", 0f, 0f, 100f, TabHeight, 11, CozyUiTheme.SubtleText, TextAnchor.MiddleRight);

            for (int i = 0; i < _brushButtons.Length; i++)
            {
                int size = i + 1;
                _brushButtons[i] = ChipButton(_bottomBar, "Brush" + size, null, $"{size}格", 0f, 0f,
                    BrushButtonWidth, TabHeight, CozyUiTheme.CardCream, 11, () => SetBrushSize(size));
            }

            _pageLabel = Label(_bottomBar, "Page", "1/1", 0f, 0f, 36f, TabHeight, 11, CozyUiTheme.SubtleText, TextAnchor.MiddleCenter);

            _prevPageButton = ChipButton(_bottomBar, "PrevPage", null, "‹", 0f, 0f, ArrowSize, ArrowSize,
                CozyUiTheme.CardCream, 16, () => ChangePage(-1));
            _nextPageButton = ChipButton(_bottomBar, "NextPage", null, "›", 0f, 0f, ArrowSize, ArrowSize,
                CozyUiTheme.CardCream, 16, () => ChangePage(1));

            for (int i = 0; i < MaxCardsPerPage; i++)
            {
                int index = i;
                _cards[i] = BuildCard(_bottomBar);
                _cards[i].Button.onClick.AddListener(() => ActivateCard(index));
            }

            LayoutBuildBar();
            BindCards();
        }

        private CardView BuildCard(Transform parent)
        {
            var view = new CardView();

            Image bg = CozyUiTheme.MakeCard(parent, "Card", new Vector2(CardWidth, CardHeight),
                CozyUiTheme.CardCream, shadow: false, raycastTarget: true);
            view.Root = bg.rectTransform;
            view.Background = bg;

            var button = bg.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = TintBlock(CozyUiTheme.CardCream);
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            view.Button = button;

            view.Frame = CozyUiTheme.MakeHighlightFrame(view.Root, "Selected", new Vector2(CardWidth + 8f, CardHeight + 8f));
            view.Frame.rectTransform.anchoredPosition = Vector2.zero;
            view.Frame.gameObject.SetActive(false);

            float thumbX = (CardWidth - ThumbSize) * 0.5f;
            view.Swatch = CozyUiTheme.MakeCard(view.Root, "Swatch", new Vector2(ThumbSize, ThumbSize), Color.white, shadow: false, raycastTarget: false);
            PlaceTopLeft(view.Swatch.rectTransform, thumbX, 6f, ThumbSize, ThumbSize);
            view.Swatch.gameObject.SetActive(false);

            view.Thumb = CozyUiTheme.MakeIcon(view.Root, "Thumb", null, ThumbSize);
            PlaceTopLeft(view.Thumb.rectTransform, thumbX, 6f, ThumbSize, ThumbSize);

            view.Name = Label(view.Root, "Name", "", 4f, 72f, CardWidth - 8f, 18f, 12, CozyUiTheme.InkText,
                TextAnchor.MiddleCenter, FontStyle.Bold);

            view.FreeLabel = Label(view.Root, "Free", "", 4f, 92f, CardWidth - 8f, 18f, 11, CozyUiTheme.SubtleText,
                TextAnchor.MiddleCenter);
            view.FreeLabel.gameObject.SetActive(false);

            view.CostIcons = new Image[MaxCostSlots];
            view.CostTexts = new Text[MaxCostSlots];
            for (int i = 0; i < MaxCostSlots; i++)
            {
                view.CostIcons[i] = CozyUiTheme.MakeIcon(view.Root, "CostIcon" + i, null, 12f);
                PlaceTopLeft(view.CostIcons[i].rectTransform, 4f + i * 30f, 95f, 12f, 12f);

                view.CostTexts[i] = Label(view.Root, "Cost" + i, "", 4f + i * 30f + 13f, 93f, 18f, 16f, 11,
                    CozyUiTheme.InkText, TextAnchor.MiddleLeft);
            }

            return view;
        }

        // ---------------------------------------------------------------------
        // Catalog -> cached choice lists
        // ---------------------------------------------------------------------

        private void EnsureChoices()
        {
            var gb = _ctrl != null ? _ctrl.GridBuilding : null;
            var catalog = gb != null ? gb.Catalog : null;
            if (_choicesBuilt && ReferenceEquals(_choicesCatalog, catalog)) return;

            _choicesBuilt = true;
            _choicesCatalog = catalog;

            for (int i = 0; i < TabCount; i++) _choices[i].Clear();

            BuildBuildingChoices(catalog);
            BuildRoadChoices(catalog);
            BuildDecorChoices(catalog);
            BuildGroundChoices(catalog);
            BuildToolChoices();

            _barSignature = -1;
            _shownTab = -1;
        }

        private void BuildBuildingChoices(GridBuildingCatalogSO catalog)
        {
            var list = _choices[TabBuildings];
            var eco = _ctrl != null ? _ctrl.Economy : null;

            // Original MVP order first, then anything else the scene catalog offers.
            for (int i = 0; i < TownMvpController.BuildableIds.Length; i++)
            {
                string id = TownMvpController.BuildableIds[i];
                var def = catalog != null ? catalog.FindBuilding(id) : null;
                if (catalog != null && (def == null || def.GetPrefab(1, 0) == null)) continue;
                list.Add(MakeBuildingChoice(id, def, eco));
            }

            if (catalog == null || catalog.buildings == null) return;
            for (int i = 0; i < catalog.buildings.Count; i++)
            {
                var def = catalog.buildings[i];
                if (def == null || string.IsNullOrEmpty(def.buildingId) || def.GetPrefab(1, 0) == null) continue;
                if (ContainsId(list, def.buildingId)) continue;
                list.Add(MakeBuildingChoice(def.buildingId, def, eco));
            }
        }

        private BuildChoice MakeBuildingChoice(string id, BuildingDefinitionSO def, TownEconomyManager eco)
        {
            string name = def != null && !string.IsNullOrEmpty(def.displayName) ? def.displayName : FallbackName(id);
            return new BuildChoice
            {
                Kind = ChoiceKind.Building,
                Id = id,
                Name = ShortName(name),
                Thumbnail = def != null ? def.thumbnail : null,
                Cost = eco != null ? eco.GetBuildCost(id, 1) : null
            };
        }

        private void BuildRoadChoices(GridBuildingCatalogSO catalog)
        {
            var list = _choices[TabRoads];
            AddRoadChoice(list, catalog, "Cobble", "石子路");
            AddRoadChoice(list, catalog, "WarmBrick", "暖砖路");

            if (catalog == null || catalog.roadStyles == null) return;
            for (int i = 0; i < catalog.roadStyles.Count; i++)
            {
                var style = catalog.roadStyles[i];
                if (style == null || string.IsNullOrEmpty(style.styleId) || style.straightPrefab == null) continue;
                if (ContainsId(list, style.styleId)) continue;
                list.Add(new BuildChoice
                {
                    Kind = ChoiceKind.Road,
                    Id = style.styleId,
                    Name = ShortName(style.displayName),
                    Thumbnail = style.thumbnail
                });
            }
        }

        private void AddRoadChoice(List<BuildChoice> list, GridBuildingCatalogSO catalog, string styleId, string fallbackName)
        {
            var style = catalog != null ? catalog.FindRoadStyle(styleId) : null;
            if (catalog != null && (style == null || style.straightPrefab == null)) return;
            list.Add(new BuildChoice
            {
                Kind = ChoiceKind.Road,
                Id = styleId,
                Name = fallbackName, // keep the original MVP labels for the two starter roads
                Thumbnail = style != null ? style.thumbnail : null
            });
        }

        private void BuildDecorChoices(GridBuildingCatalogSO catalog)
        {
            var list = _choices[TabDecor];
            if (catalog == null || catalog.decorations == null) return;
            for (int i = 0; i < catalog.decorations.Count; i++)
            {
                var decor = catalog.decorations[i];
                if (decor == null || string.IsNullOrEmpty(decor.decorId) || decor.prefab == null) continue;
                list.Add(new BuildChoice
                {
                    Kind = ChoiceKind.Decor,
                    Id = decor.decorId,
                    Name = ShortName(decor.displayName),
                    Thumbnail = decor.thumbnail
                });
            }
        }

        private void BuildGroundChoices(GridBuildingCatalogSO catalog)
        {
            var list = _choices[TabGround];
            if (catalog == null) return;
            if (catalog.groundMaterials == null || catalog.groundMaterials.Count == 0) catalog.EnsureDefaultGroundMaterials();
            if (catalog.groundMaterials == null) return;

            for (int i = 0; i < catalog.groundMaterials.Count; i++)
            {
                var ground = catalog.groundMaterials[i];
                if (ground == null || string.IsNullOrEmpty(ground.groundId)) continue;
                list.Add(new BuildChoice
                {
                    Kind = ChoiceKind.Ground,
                    Id = ground.groundId,
                    Name = ShortName(ground.displayName),
                    HasSwatch = true,
                    Swatch = ToUiColor(ground.swatchColor)
                });
            }
        }

        private void BuildToolChoices()
        {
            var list = _choices[TabTools];
            list.Add(new BuildChoice { Kind = ChoiceKind.Tool, ToolIndex = 0, Id = "Grab", Name = "抓手", Thumbnail = CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Population) });
            list.Add(new BuildChoice { Kind = ChoiceKind.Tool, ToolIndex = 1, Id = "Demolish", Name = "拆除", Thumbnail = CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.ToolTab) });
            list.Add(new BuildChoice { Kind = ChoiceKind.Tool, ToolIndex = 2, Id = "EraseRoad", Name = "擦除道路", Thumbnail = CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.RoadTab) });
            list.Add(new BuildChoice { Kind = ChoiceKind.Tool, ToolIndex = 3, Id = "CameraHome", Name = "镜头归位", Thumbnail = CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Gear) });
        }

        private static bool ContainsId(List<BuildChoice> list, string id)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Id == id) return true;
            }

            return false;
        }

        private static string FallbackName(string id)
        {
            switch (id)
            {
                case "B_MushroomCottage": return "蘑菇小木屋";
                case "B_LumberCamp": return "伐木营地";
                case "B_WheatFarm": return "麦田农场";
                case "B_CozyBakery": return "温馨面包房";
                case "B_TownPlaza": return "镇长广场";
                default: return id;
            }
        }

        /// <summary>Keeps card labels short enough for a 96px card.</summary>
        private static string ShortName(string value)
        {
            if (string.IsNullOrEmpty(value)) return "—";
            return value.Length <= 6 ? value : value.Substring(0, 5) + "…";
        }

        // ---------------------------------------------------------------------
        // Tabs / paging
        // ---------------------------------------------------------------------

        private int CurrentChoiceCount
        {
            get
            {
                EnsureChoices();
                return _choices[_tab] != null ? _choices[_tab].Count : 0;
            }
        }

        private void SelectTab(int tab)
        {
            tab = Mathf.Clamp(tab, 0, TabCount - 1);
            if (tab == _tab) return;
            _tab = tab;
            _page = 0;
            _barSignature = -1;
            _shownBrushSize = -1;
        }

        private void ChangePage(int delta)
        {
            int pages = PageCount;
            int page = Mathf.Clamp(_page + delta, 0, pages - 1);
            if (page == _page) return;
            _page = page;
            _barSignature = -1;
        }

        private int PageCount
        {
            get
            {
                int count = CurrentChoiceCount;
                return Mathf.Max(1, Mathf.CeilToInt(count / (float)MaxCardsPerPage));
            }
        }

        private void SetBrushSize(int size)
        {
            var gb = _ctrl != null ? _ctrl.GridBuilding : null;
            if (gb != null) gb.SetGroundBrushSize(size);
        }

        // ---------------------------------------------------------------------
        // Layout + card binding (only when the page / tab / mode signature changes)
        // ---------------------------------------------------------------------

        private void LayoutBuildBar()
        {
            int count = CurrentChoiceCount;
            int pages = Mathf.Max(1, Mathf.CeilToInt(count / (float)MaxCardsPerPage));
            _page = Mathf.Clamp(_page, 0, pages - 1);
            int visible = Mathf.Clamp(count - _page * MaxCardsPerPage, 0, MaxCardsPerPage);
            bool arrows = count > MaxCardsPerPage;

            float arrowSpace = arrows ? ArrowSize + 6f : 0f;
            float cardRow = visible > 0 ? visible * CardWidth + (visible - 1) * CardGap : 0f;
            float tabsRow = TabCount * TabWidth + (TabCount - 1) * TabGap;
            float rightCluster = 36f + 6f + (_brushButtons.Length * BrushButtonWidth + (_brushButtons.Length - 1) * 3f);
            float minWidth = BarPad * 2f + tabsRow + 8f + rightCluster;

            float width = Mathf.Max(BarPad * 2f + cardRow + arrowSpace * 2f, minWidth);
            _bottomBar.sizeDelta = new Vector2(width, BuildBarHeight);

            for (int i = 0; i < TabCount; i++)
            {
                PlaceTopLeft(_tabButtons[i].GetComponent<RectTransform>(), BarPad + i * (TabWidth + TabGap), BarPad, TabWidth, TabHeight);
            }

            float right = width - BarPad;
            PlaceTopLeft(_pageLabel.rectTransform, right - 36f, BarPad, 36f, TabHeight);
            right -= 36f + 6f;

            bool showBrush = _tab == TabGround;
            for (int i = 0; i < _brushButtons.Length; i++)
            {
                float bx = right - (_brushButtons.Length - i) * BrushButtonWidth - (_brushButtons.Length - 1 - i) * 3f;
                PlaceTopLeft(_brushButtons[i].GetComponent<RectTransform>(), bx, BarPad, BrushButtonWidth, TabHeight);
                _brushButtons[i].gameObject.SetActive(showBrush);
            }

            if (showBrush) right -= _brushButtons.Length * BrushButtonWidth + (_brushButtons.Length - 1) * 3f + 6f;

            float hintX = BarPad + tabsRow + 8f;
            float hintWidth = right - hintX - 4f;
            bool showHint = hintWidth >= 60f;
            _barHint.gameObject.SetActive(showHint);
            if (showHint) PlaceTopLeft(_barHint.rectTransform, hintX, BarPad, hintWidth, TabHeight);

            float cardY = BarPad + TabHeight + TabRowGap;
            float cardX = BarPad + arrowSpace;
            for (int i = 0; i < MaxCardsPerPage; i++)
            {
                bool active = i < visible;
                _cards[i].Root.gameObject.SetActive(active);
                if (!active) continue;
                PlaceTopLeft(_cards[i].Root, cardX + i * (CardWidth + CardGap), cardY, CardWidth, CardHeight);
            }

            _prevPageButton.gameObject.SetActive(arrows);
            _nextPageButton.gameObject.SetActive(arrows);
            if (arrows)
            {
                float arrowY = cardY + (CardHeight - ArrowSize) * 0.5f;
                PlaceTopLeft(_prevPageButton.GetComponent<RectTransform>(), BarPad, arrowY, ArrowSize, ArrowSize);
                PlaceTopLeft(_nextPageButton.GetComponent<RectTransform>(), width - BarPad - ArrowSize, arrowY, ArrowSize, ArrowSize);
            }

            _pageLabel.text = $"{_page + 1}/{pages}";
        }

        private void BindCards()
        {
            EnsureChoices();
            var list = _choices[_tab];
            if (list == null) return;
            int start = _page * MaxCardsPerPage;
            var eco = _ctrl != null ? _ctrl.Economy : null;
            bool free = eco != null && eco.FreeBuildMode;

            for (int i = 0; i < MaxCardsPerPage; i++)
            {
                CardView view = _cards[i];
                int index = start + i;
                bool exists = index < list.Count && view.Root.gameObject.activeSelf;
                view.ChoiceIndex = exists ? index : -1;
                if (!exists) continue;

                BuildChoice choice = list[index];
                view.Name.text = choice.Name;

                if (choice.HasSwatch)
                {
                    view.Swatch.gameObject.SetActive(true);
                    view.Swatch.color = choice.Swatch;
                    view.Thumb.gameObject.SetActive(false);
                }
                else
                {
                    view.Swatch.gameObject.SetActive(false);
                    view.Thumb.gameObject.SetActive(true);
                    CozyUiTheme.StyleIconImage(view.Thumb, choice.Thumbnail, Color.white);
                }

                BindCardCost(view, choice, free);
                view.Selected = false;
                view.Affordable = true;
                view.Frame.gameObject.SetActive(false);
                for (int c = 0; c < MaxCostSlots; c++) view.CostTexts[c].color = CozyUiTheme.InkText;
                SetTint(view.Button, CozyUiTheme.CardCream);
            }
        }

        private void BindCardCost(CardView view, BuildChoice choice, bool free)
        {
            int shown = 0;
            if (!free && choice.Cost != null)
            {
                for (int i = 0; i < choice.Cost.Length && shown < MaxCostSlots; i++)
                {
                    if (choice.Cost[i].amount <= 0) continue;
                    view.CostIcons[shown].gameObject.SetActive(true);
                    CozyUiTheme.StyleIconImage(view.CostIcons[shown], CozyUiTheme.GetResourceIcon(_iconSet, choice.Cost[i].resource), Color.white);
                    view.CostTexts[shown].gameObject.SetActive(true);
                    view.CostTexts[shown].text = choice.Cost[i].amount.ToString();
                    shown++;
                }
            }

            for (int i = shown; i < MaxCostSlots; i++)
            {
                view.CostIcons[i].gameObject.SetActive(false);
                view.CostTexts[i].gameObject.SetActive(false);
            }

            bool noCost = shown == 0;
            view.FreeLabel.gameObject.SetActive(noCost);
            if (noCost)
            {
                view.FreeLabel.text = free || choice.Cost == null || choice.Cost.Length == 0 ? "免费" : "—";
            }
        }

        private void ActivateCard(int cardIndex)
        {
            if (cardIndex < 0 || cardIndex >= _cards.Length) return;
            int index = _cards[cardIndex].ChoiceIndex;
            if (index < 0) return;
            EnsureChoices();
            var list = _choices[_tab];
            if (index >= list.Count) return;
            ActivateChoice(list[index]);
        }

        private void ActivateChoice(BuildChoice choice)
        {
            if (choice == null || _ctrl == null) return;
            var gb = _ctrl.GridBuilding;

            switch (choice.Kind)
            {
                case ChoiceKind.Building:
                    _ctrl.BeginPlaceBuilding(choice.Id);
                    break;
                case ChoiceKind.Road:
                    _ctrl.BeginPlaceRoad(choice.Id);
                    break;
                case ChoiceKind.Decor:
                    if (gb != null) gb.EnterPlaceDecorMode(choice.Id);
                    break;
                case ChoiceKind.Ground:
                    if (gb != null) gb.EnterPaintGroundMode(choice.Id);
                    break;
                case ChoiceKind.Tool:
                    switch (choice.ToolIndex)
                    {
                        case 0: _ctrl.EnterGrabMode(); break;
                        case 1: _ctrl.BeginDemolish(); break;
                        case 2: if (gb != null) gb.EnterEraseRoadMode(); break;
                        default: _ctrl.ResetCameraHome(); break;
                    }
                    break;
            }
        }

        private bool IsChoiceSelected(BuildChoice choice)
        {
            var gb = _ctrl != null ? _ctrl.GridBuilding : null;
            if (gb == null || choice == null) return false;

            switch (choice.Kind)
            {
                case ChoiceKind.Building:
                    return gb.CurrentMode == BuildToolMode.PlaceBuilding && gb.ActiveBuildingDef != null &&
                           gb.ActiveBuildingDef.buildingId == choice.Id;
                case ChoiceKind.Road:
                    return gb.CurrentMode == BuildToolMode.PlaceRoad && gb.ActiveRoadStyle != null &&
                           gb.ActiveRoadStyle.styleId == choice.Id;
                case ChoiceKind.Decor:
                    return gb.CurrentMode == BuildToolMode.PlaceDecor && gb.ActiveDecorDef != null &&
                           gb.ActiveDecorDef.decorId == choice.Id;
                case ChoiceKind.Ground:
                    return gb.CurrentMode == BuildToolMode.PaintGround && gb.ActiveGroundMaterial != null &&
                           gb.ActiveGroundMaterial.groundId == choice.Id;
                case ChoiceKind.Tool:
                    switch (choice.ToolIndex)
                    {
                        case 0: return gb.CurrentMode == BuildToolMode.None;
                        case 1: return gb.CurrentMode == BuildToolMode.Demolish;
                        case 2: return gb.CurrentMode == BuildToolMode.EraseRoad;
                        default: return false;
                    }
            }

            return false;
        }

        private bool IsChoiceAffordable(BuildChoice choice)
        {
            var eco = _ctrl != null ? _ctrl.Economy : null;
            if (eco == null || choice.Cost == null || choice.Cost.Length == 0) return true;
            if (eco.FreeBuildMode) return true;
            return eco.Inventory != null && eco.Inventory.HasEnough(choice.Cost);
        }

        // ---------------------------------------------------------------------
        // Refresh
        // ---------------------------------------------------------------------

        private void RefreshBuildBar()
        {
            EnsureChoices();

            var eco = _ctrl.Economy;
            bool free = eco != null && eco.FreeBuildMode;
            int count = _choices[_tab] != null ? _choices[_tab].Count : 0;
            int signature = _tab * 100000 + _page * 1000 + count * 10 + (free ? 1 : 0);
            if (signature != _barSignature)
            {
                _barSignature = signature;
                LayoutBuildBar();
                BindCards();
            }

            if (_shownTab != _tab)
            {
                _shownTab = _tab;
                for (int i = 0; i < TabCount; i++)
                {
                    SetTint(_tabButtons[i], i == _tab ? CozyUiTheme.HighlightHoney : CozyUiTheme.CardCream);
                }
            }

            var list = _choices[_tab];
            if (list == null) return;
            for (int i = 0; i < MaxCardsPerPage; i++)
            {
                CardView view = _cards[i];
                if (view.ChoiceIndex < 0 || view.ChoiceIndex >= list.Count) continue;
                BuildChoice choice = list[view.ChoiceIndex];

                bool selected = IsChoiceSelected(choice);
                bool affordable = IsChoiceAffordable(choice);
                if (selected == view.Selected && affordable == view.Affordable) continue;

                view.Selected = selected;
                view.Affordable = affordable;
                view.Frame.gameObject.SetActive(selected);
                Color costColor = affordable ? CozyUiTheme.InkText : CozyUiTheme.WarningCoral;
                for (int c = 0; c < MaxCostSlots; c++) view.CostTexts[c].color = costColor;
                SetTint(view.Button, selected ? CozyUiTheme.CardHover : CozyUiTheme.CardCream);
            }

            var gb = _ctrl.GridBuilding;
            int mode = gb != null ? (int)gb.CurrentMode : 0;
            if (mode != _shownToolMode)
            {
                _shownToolMode = mode;
                if (_barHint != null)
                {
                    _barHint.text = mode == (int)BuildToolMode.None ? "拖拽团子抓抛 · H 镜头归位" : "R 旋转 · 右键取消";
                }
            }

            if (_tab == TabGround && gb != null && gb.GroundBrushSize != _shownBrushSize)
            {
                _shownBrushSize = gb.GroundBrushSize;
                for (int i = 0; i < _brushButtons.Length; i++)
                {
                    SetTint(_brushButtons[i], gb.GroundBrushSize == i + 1 ? CozyUiTheme.HighlightHoney : CozyUiTheme.CardCream);
                }
            }
        }
    }
}
