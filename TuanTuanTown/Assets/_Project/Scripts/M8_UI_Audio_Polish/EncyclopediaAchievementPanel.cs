using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TuanTuanTown.UIAudioPolish
{
    /// <summary>
    /// Full Cozy Town Encyclopedia (Buildings / Resources / 18 Professions / 6 Plants / 5 Events / 4 Techs)
    /// and 12 Healing Achievements Wall, with smooth paging and zero click-through.
    /// </summary>
    public sealed class EncyclopediaAchievementPanel : MonoBehaviour
    {
        public enum TabMode
        {
            Achievements = 0,
            Buildings = 1,
            Resources = 2,
            Professions = 3,
            Plants = 4,
            Events = 5,
            Techs = 6
        }

        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly string[] TabLabels = { "成就墙", "建筑", "资源", "18职业", "6植物", "5事件", "4科技" };
        private const float CardWidth = 368f;
        private const float CardHeight = 78f;
        private const float ColGap = 12f;
        private const float RowGap = 8f;
        private const float ViewportWidth = CardWidth * 2f + ColGap;
        private const float ViewportHeight = 374f;

        private sealed class CardUi
        {
            public RectTransform Root;
            public Image Bg;
            public Image BadgeBg;
            public Image BadgeStar;
            public Text BadgeText;
            public Image StatusBg;
            public Image StatusCheck;
            public Text Title;
            public Text Desc;
            public Text Status;
        }

        private TownProgressionTracker _tracker;
        private CozyUiIconSetSO _iconSet;
        private RectTransform _scrimRoot;
        private RectTransform _root;
        private Text _headerSummary;
        private CozyScrollRect _scrollRect;
        private Scrollbar _scrollbar;
        private readonly Button[] _tabButtons = new Button[TabLabels.Length];
        private readonly List<CardUi> _cards = new List<CardUi>(24);

        private TabMode _activeTab = TabMode.Achievements;
        private bool _built;

        public RectTransform PanelRoot => _root;
        public bool IsOpen => _root != null && _root.gameObject.activeSelf;
        public TabMode ActiveTab => _activeTab;

        public void Build(
            RectTransform canvasRoot,
            TownProgressionTracker tracker,
            CozyUiIconSetSO iconSet,
            Action<RectTransform> registerBlocker)
        {
            if (_built || canvasRoot == null || tracker == null) return;
            _built = true;
            _tracker = tracker;
            _iconSet = iconSet;

            const float width = 792f;
            const float height = 492f;
            _scrimRoot = CozyHudWidgets.ModalScrim(canvasRoot, "S10_EncyclopediaScrim");
            Image panel = CozyHudWidgets.Panel(_scrimRoot, "S10_EncyclopediaPanel", Center, Center,
                new Vector2(0f, 22f), new Vector2(width, height));
            _root = panel.rectTransform;
            registerBlocker?.Invoke(_scrimRoot);

            RectTransform header = CozyHudWidgets.RibbonHeader(_root, "团团镇图鉴与治愈成就墙", width - 20f, 42f,
                () => SetOpen(false), _iconSet);
            Image summary = CozyHudWidgets.Pill(header, "CollectionProgress", CozyHudWidgets.TopRight, CozyHudWidgets.TopRight,
                new Vector2(-48f, -8f), new Vector2(300f, 25f), CozyUiTheme.HeaderText);
            _headerSummary = CozyHudWidgets.Label(summary.rectTransform, "Summary", "", Center, Center,
                Vector2.zero, new Vector2(290f, 25f), 12, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleCenter, true, _iconSet);

            const float tabW = 102f;
            const float tabGap = 8f;
            for (int i = 0; i < TabLabels.Length; i++)
            {
                int captured = i;
                float x = 15f + i * (tabW + tabGap);
                Image tab = CozyHudWidgets.Sliced(_root, "Tab_" + i, CozyUiTheme.GetJellyRoundedSprite(11), TopLeft, TopLeft,
                    new Vector2(x, -60f), new Vector2(tabW, 32f), CozyUiTheme.CardCream, false, true);
                _tabButtons[i] = CozyHudWidgets.AttachButton(tab.rectTransform, () => SelectTab((TabMode)captured), CozyUiTheme.CardCream);
                CozyHudWidgets.Label(tab.rectTransform, "Label", TabLabels[i], Center, Center, Vector2.up,
                    new Vector2(tabW, 32f), 13, CozyUiTheme.InkText, TextAnchor.MiddleCenter, true, _iconSet);
            }

            // Vertical CozyScrollRect replacing legacy 1/2 pagination: jitter-free wheel & drag scrolling.
            RectTransform viewport = CozyHudWidgets.HitArea(_root, "EncyclopediaViewport", TopLeft, TopLeft,
                new Vector2(14f, -102f), new Vector2(ViewportWidth, ViewportHeight)).rectTransform;
            viewport.gameObject.AddComponent<RectMask2D>();
            _scrollRect = viewport.gameObject.AddComponent<CozyScrollRect>();
            _scrollRect.viewport = viewport;
            _scrollRect.content = CozyHudWidgets.CreateRect(viewport, "EncyclopediaContent", TopLeft, TopLeft,
                Vector2.zero, new Vector2(ViewportWidth, ViewportHeight));
            _scrollRect.horizontal = false;
            _scrollRect.vertical = true;
            _scrollRect.movementType = ScrollRect.MovementType.Clamped;
            _scrollRect.inertia = true;
            _scrollRect.decelerationRate = 0.08f;
            _scrollRect.WheelStepPixels = CardHeight + RowGap;

            Image track = CozyHudWidgets.Card(_root, "EncyclopediaScrollbar", TopLeft, TopLeft,
                new Vector2(width - 18f, -102f), new Vector2(6f, ViewportHeight), CozyUiTheme.SoftRecess, false, true);
            RectTransform slidingArea = CozyHudWidgets.CreateStretched(track.rectTransform, "SlidingArea");
            Image handle = CozyHudWidgets.Card(slidingArea, "Handle", TopLeft, TopLeft, Vector2.zero, Vector2.zero, CozyUiTheme.HighlightHoney, false, true);
            _scrollbar = track.gameObject.AddComponent<Scrollbar>();
            _scrollbar.handleRect = handle.rectTransform;
            _scrollbar.targetGraphic = handle;
            _scrollbar.direction = Scrollbar.Direction.BottomToTop;
            _scrollRect.verticalScrollbar = _scrollbar;
            _scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

            _tracker.ProgressionChanged += Refresh;
            SetOpen(false);
        }

        private CardUi CreateEntryCard(int index)
        {
            int col = index % 2;
            int row = index / 2;
            float x = col * (CardWidth + ColGap);
            float y = row * (CardHeight + RowGap);

            Image bg = CozyHudWidgets.Card(_scrollRect.content, "EntryCard_" + index, TopLeft, TopLeft,
                new Vector2(x, -y), new Vector2(CardWidth, CardHeight));
            RectTransform rect = bg.rectTransform;

            Sprite star = CozyUiTheme.StarMask;
            Sprite check = CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Check);

            Image badge = CozyHudWidgets.Pill(rect, "Badge", TopLeft, TopLeft,
                new Vector2(12f, -10f), new Vector2(88f, 24f), CozyUiTheme.HighlightHoney);
            Image badgeStar = CozyHudWidgets.Icon(badge.rectTransform, "Star", star, TopLeft, TopLeft,
                new Vector2(6f, -5f), 14f, CozyUiTheme.HeaderText);
            Text badgeTxt = CozyHudWidgets.Label(badge.rectTransform, "BadgeTxt", "", Center, Center,
                new Vector2(7f, 0f), new Vector2(68f, 24f), 12, CozyUiTheme.InkText, TextAnchor.MiddleCenter, true, _iconSet);

            Text title = CozyHudWidgets.Label(rect, "Title", "", TopLeft, TopLeft,
                new Vector2(108f, -9f), new Vector2(160f, 26f), 14, CozyUiTheme.InkText, TextAnchor.MiddleLeft, true, _iconSet);
            Image statusBg = CozyHudWidgets.Pill(rect, "StatusBadge", TopLeft, TopLeft,
                new Vector2(CardWidth - 94f, -10f), new Vector2(82f, 24f), CozyUiTheme.PositiveGreen);
            Image statusCheck = CozyHudWidgets.Icon(statusBg.rectTransform, "Check", check, TopLeft, TopLeft, new Vector2(10f, -5f), 14f);
            Text status = CozyHudWidgets.Label(statusBg.rectTransform, "Status", "", Center, Center,
                Vector2.zero, new Vector2(60f, 24f), 12, CozyUiTheme.InkText, TextAnchor.MiddleCenter, true, _iconSet);
            Text desc = CozyHudWidgets.Label(rect, "Desc", "", TopLeft, TopLeft,
                new Vector2(12f, -39f), new Vector2(CardWidth - 24f, 34f), 12, CozyUiTheme.HeaderCocoa,
                TextAnchor.UpperLeft, false, _iconSet, wrap: true);

            SetLayerRecursively(rect, _root.gameObject.layer);

            return new CardUi
            {
                Root = rect,
                Bg = bg,
                BadgeBg = badge,
                BadgeStar = badgeStar,
                BadgeText = badgeTxt,
                Title = title,
                Desc = desc,
                StatusBg = statusBg,
                StatusCheck = statusCheck,
                Status = status
            };
        }

        private static void SetLayerRecursively(Transform node, int layer)
        {
            node.gameObject.layer = layer;
            foreach (Transform child in node) SetLayerRecursively(child, layer);
        }

        private void OnDestroy()
        {
            if (_tracker != null) _tracker.ProgressionChanged -= Refresh;
        }

        public void SetOpen(bool open)
        {
            if (!_built || _scrimRoot == null) return;
            _root.gameObject.SetActive(open);
            _scrimRoot.gameObject.SetActive(open);
            if (open)
            {
                _scrimRoot.SetAsLastSibling();
                Refresh();
            }
        }

        public void Toggle() => SetOpen(!IsOpen);

        public void SelectTab(TabMode tab)
        {
            _activeTab = tab;
            _scrollRect?.ResetScrollImmediate();
            Refresh();
        }

        public void Refresh()
        {
            if (!_built || _tracker == null || _root == null) return;

            for (int i = 0; i < _tabButtons.Length; i++)
            {
                CozyHudWidgets.SetButtonTint(_tabButtons[i], i == (int)_activeTab ? CozyUiTheme.HighlightHoney : CozyUiTheme.CardCream);
            }

            if (_headerSummary != null)
            {
                _headerSummary.text = $"成就 {_tracker.UnlockedAchievementCount}/{_tracker.TotalAchievementCount} · " +
                                      $"建筑 {_tracker.DiscoveredBuildingCount}/{TownProgressionTracker.BuildingCatalog.Length} · " +
                                      $"职业 {_tracker.DiscoveredProfessionCount}/{TownProgressionTracker.ProfessionCatalog.Length} · " +
                                      $"植物 {_tracker.DiscoveredPlantCount}/6";
            }

            if (!_root.gameObject.activeSelf) return;

            var entries = BuildCurrentTabItems();
            while (_cards.Count < entries.Count) _cards.Add(CreateEntryCard(_cards.Count));

            for (int i = 0; i < _cards.Count; i++)
            {
                var card = _cards[i];
                bool exists = i < entries.Count;
                card.Root.gameObject.SetActive(exists);
                if (!exists) continue;

                var item = entries[i];
                card.Bg.color = item.Unlocked ? CozyUiTheme.CardHover : CozyUiTheme.FromHex("#F3F0EB");
                card.BadgeBg.color = item.Unlocked ? CozyUiTheme.HighlightHoney : CozyUiTheme.SoftRecess;
                card.BadgeStar.gameObject.SetActive(item.Unlocked);
                card.BadgeText.rectTransform.anchoredPosition = new Vector2(item.Unlocked ? 7f : 0f, 0f);
                card.BadgeText.text = item.Tag;
                card.Title.text = item.Title;
                card.Title.color = item.Unlocked ? CozyUiTheme.InkText : CozyUiTheme.HeaderCocoa;
                card.Desc.text = item.Description;
                card.StatusBg.color = item.Unlocked ? CozyUiTheme.PositiveGreen : CozyUiTheme.PillDivider;
                card.StatusCheck.gameObject.SetActive(item.Unlocked);
                card.Status.rectTransform.anchoredPosition = new Vector2(item.Unlocked ? 7f : 0f, 0f);
                card.Status.text = item.Unlocked ? "已收录" : "未发现";
            }

            int rows = (entries.Count + 1) / 2;
            float contentHeight = rows > 0 ? Mathf.Max(ViewportHeight, rows * (CardHeight + RowGap) - RowGap + 4f) : ViewportHeight;
            if (!Mathf.Approximately(_scrollRect.content.sizeDelta.y, contentHeight))
                _scrollRect.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentHeight);
            bool canScroll = contentHeight > ViewportHeight + 1f;
            _scrollRect.vertical = canScroll;
            if (_scrollbar != null) _scrollbar.gameObject.SetActive(canScroll);
            if (!canScroll) _scrollRect.ResetScrollImmediate();
        }

        private struct DisplayRow
        {
            public string Tag;
            public string Title;
            public string Description;
            public bool Unlocked;
        }

        private List<DisplayRow> BuildCurrentTabItems()
        {
            var list = new List<DisplayRow>();
            switch (_activeTab)
            {
                case TabMode.Achievements:
                    foreach (var a in TownProgressionTracker.Achievements)
                    {
                        bool ok = _tracker.IsAchievementUnlocked(a.Id);
                        list.Add(new DisplayRow { Tag = a.BadgeText, Title = a.Title, Description = a.Description, Unlocked = ok });
                    }
                    break;
                case TabMode.Buildings:
                    foreach (var b in TownProgressionTracker.BuildingCatalog)
                    {
                        list.Add(new DisplayRow { Tag = b.Tag, Title = b.Name, Description = b.Description, Unlocked = _tracker.IsBuildingDiscovered(b.Id) });
                    }
                    break;
                case TabMode.Resources:
                    foreach (TownResourceType res in Enum.GetValues(typeof(TownResourceType)))
                    {
                        list.Add(new DisplayRow
                        {
                            Tag = GetResourceTierTag(res),
                            Title = ResourceAmount.GetDisplayName(res),
                            Description = GetResourceDesc(res),
                            Unlocked = _tracker.IsResourceDiscovered(res)
                        });
                    }
                    break;
                case TabMode.Professions:
                    foreach (var p in TownProgressionTracker.ProfessionCatalog)
                    {
                        list.Add(new DisplayRow { Tag = p.Tag, Title = p.Name, Description = p.Description, Unlocked = _tracker.IsProfessionDiscovered(p.Id) });
                    }
                    break;
                case TabMode.Plants:
                    foreach (var pl in TownProgressionTracker.PlantCatalog)
                    {
                        int id = int.TryParse(pl.Id, out int parsed) ? parsed : 1;
                        list.Add(new DisplayRow { Tag = pl.Tag, Title = pl.Name, Description = pl.Description, Unlocked = _tracker.IsPlantDiscovered(id) });
                    }
                    break;
                case TabMode.Events:
                    foreach (var ev in TownProgressionTracker.EventCatalog)
                    {
                        list.Add(new DisplayRow { Tag = ev.Tag, Title = ev.Name, Description = ev.Description, Unlocked = _tracker.IsEventDiscovered(ev.Id) });
                    }
                    break;
                case TabMode.Techs:
                    foreach (var tech in TownProgressionTracker.TechCatalog)
                    {
                        list.Add(new DisplayRow { Tag = tech.Tag, Title = tech.Name, Description = tech.Description, Unlocked = _tracker.IsTechDiscovered(tech.Id) });
                    }
                    break;
            }
            return list;
        }

        private static string GetResourceTierTag(TownResourceType res)
        {
            switch (res)
            {
                case TownResourceType.Wood:
                case TownResourceType.Stone:
                case TownResourceType.Wheat:
                case TownResourceType.Bread:
                case TownResourceType.Gold:
                case TownResourceType.HappyHeart:
                    return "1★ 基础";
                case TownResourceType.Plank:
                case TownResourceType.Brick:
                case TownResourceType.Strawberry:
                case TownResourceType.CraftGoods:
                case TownResourceType.BlindBox:
                    return "2★ 中级";
                case TownResourceType.Milk:
                case TownResourceType.MilkTea:
                case TownResourceType.WarmMeal:
                    return "3★ 进阶";
                default:
                    return "4★+ 特产";
            }
        }

        private static string GetResourceDesc(TownResourceType res)
        {
            switch (res)
            {
                case TownResourceType.Wood: return "伐木营地采集的基础建材，用于建房与加工木板。";
                case TownResourceType.Stone: return "采石小站开采的石料，用于建房与加工石砖。";
                case TownResourceType.Wheat: return "麦田农场收获的金黄麦穗，烘焙软绵面包的原料。";
                case TownResourceType.Bread: return "团子最爱的基础干饭主食，恢复饱食度防饥饿。";
                case TownResourceType.Gold: return "小镇流通货币，通过零售、订单与游乐厅赚取。";
                case TownResourceType.Plank: return "建材加工坊精加工的高级木板，支持升级与高阶建造。";
                case TownResourceType.Brick: return "建材加工坊烧制的红砖石砖，高阶工坊必备建材。";
                case TownResourceType.Strawberry: return "草莓果园新鲜采摘，制作鲜草奶茶与奶油蛋糕。";
                case TownResourceType.Milk: return "软萌奶牛牧场新鲜挤取的香醇牛奶。";
                case TownResourceType.MilkTea: return "甜点奶茶店招牌饮品，美味又提振团子心情。";
                case TownResourceType.WarmMeal: return "暖心大食堂热腾腾的丰盛料理，一次回满饱食。";
                case TownResourceType.CraftGoods: return "手作杂货坊打造的糖果手工艺品，商队抢手货。";
                case TownResourceType.BlindBox: return "风靡全镇的团子盲盒玩偶，高溢价零售明星！";
                case TownResourceType.HappyHeart: return "团子开心生活产出的幸福能量，用于科研与星级评定。";
                case TownResourceType.StainedGlass: return "精致工艺厂烧制的糖果彩绘玻璃，建造奇观必备。";
                case TownResourceType.FineComponent: return "精致工艺厂装配的精密机械构件，驱动摩天轮运转。";
                case TownResourceType.FireworkPack: return "绚丽多彩的庆典烟花包，用于 5★ 奇观竣工烟花盛典！";
                case TownResourceType.CreamCake: return "高阶甜点招牌奶油蛋糕，吃一口心情值瞬间爆棚！";
                case TownResourceType.DeluxeBento: return "豪华大福便当，顶级治愈美食，饱食与干劲双丰收。";
                default: return "团团镇的特色物产资源。";
            }
        }
    }
}
