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
        private const int ItemsPerPage = 8; // 2 columns x 4 rows

        private sealed class CardUi
        {
            public RectTransform Root;
            public Image Bg;
            public Image BadgeBg;
            public Text BadgeText;
            public Text Title;
            public Text Desc;
            public Text Status;
        }

        private TownProgressionTracker _tracker;
        private CozyUiIconSetSO _iconSet;
        private RectTransform _root;
        private Text _headerSummary;
        private Text _pageText;
        private Button _prevBtn;
        private Button _nextBtn;
        private readonly Button[] _tabButtons = new Button[TabLabels.Length];
        private readonly List<CardUi> _cards = new List<CardUi>(ItemsPerPage);

        private TabMode _activeTab = TabMode.Achievements;
        private int _page;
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

            const float width = 764f;
            const float height = 472f;
            Image panel = CozyHudWidgets.Panel(canvasRoot, "S10_EncyclopediaPanel", Center, Center,
                new Vector2(0f, 26f), new Vector2(width, height), CozyUiTheme.PanelCream, true, true);
            _root = (RectTransform)panel.transform;
            registerBlocker?.Invoke(_root);

            // Cocoa Header
            Image header = CozyHudWidgets.Card(_root, "Header", TopLeft, TopLeft,
                new Vector2(8f, -8f), new Vector2(width - 16f, 40f), CozyUiTheme.HeaderCocoa, false, false);
            CozyHudWidgets.Label((RectTransform)header.transform, "Title", "团团镇图鉴与治愈成就墙",
                TopLeft, TopLeft, new Vector2(14f, 0f), new Vector2(280f, 40f), 16, CozyUiTheme.FromHex("#FFE89A"),
                TextAnchor.MiddleLeft, true, _iconSet);
            _headerSummary = CozyHudWidgets.Label((RectTransform)header.transform, "Summary", "",
                TopLeft, TopLeft, new Vector2(290f, 0f), new Vector2(400f, 40f), 12, CozyUiTheme.HeaderText,
                TextAnchor.MiddleRight, true, _iconSet);
            CozyHudWidgets.CircleIconButton((RectTransform)header.transform, "Close",
                CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Close),
                TopLeft, TopLeft, new Vector2(width - 52f, -5f), 30f, () => SetOpen(false), _iconSet, CozyUiTheme.PanelCream);

            // 7 Category Tabs
            float tabW = 98f;
            float tabGap = 8f;
            for (int i = 0; i < TabLabels.Length; i++)
            {
                int captured = i;
                float x = 14f + i * (tabW + tabGap);
                Image pill = CozyHudWidgets.Pill(_root, "Tab_" + i, TopLeft, TopLeft,
                    new Vector2(x, -56f), new Vector2(tabW, 30f), CozyUiTheme.CardCream, false, true);
                _tabButtons[i] = CozyHudWidgets.AttachButton((RectTransform)pill.transform, () => SelectTab((TabMode)captured), CozyUiTheme.CardCream);
                CozyHudWidgets.Label((RectTransform)pill.transform, "Label", TabLabels[i], TopLeft, TopLeft,
                    Vector2.zero, new Vector2(tabW, 30f), 12, CozyUiTheme.InkText, TextAnchor.MiddleCenter, true, _iconSet);
            }

            // 2 columns x 4 rows grid of entry cards
            const float cardW = 362f;
            const float cardH = 76f;
            const float colGap = 12f;
            const float rowGap = 8f;
            for (int i = 0; i < ItemsPerPage; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float x = 14f + col * (cardW + colGap);
                float y = 96f + row * (cardH + rowGap);

                Image bg = CozyHudWidgets.Card(_root, "EntryCard_" + i, TopLeft, TopLeft,
                    new Vector2(x, -y), new Vector2(cardW, cardH), CozyUiTheme.CardCream, false, false);
                var rect = (RectTransform)bg.transform;

                Image badge = CozyHudWidgets.Pill(rect, "Badge", TopLeft, TopLeft,
                    new Vector2(10f, -10f), new Vector2(58f, 22f), CozyUiTheme.HighlightHoney, false, false);
                Text badgeTxt = CozyHudWidgets.Label((RectTransform)badge.transform, "BadgeTxt", "", TopLeft, TopLeft,
                    Vector2.zero, new Vector2(58f, 22f), 11, CozyUiTheme.InkText, TextAnchor.MiddleCenter, true, _iconSet);

                Text title = CozyHudWidgets.Label(rect, "Title", "", TopLeft, TopLeft,
                    new Vector2(76f, -8f), new Vector2(204f, 24f), 14, CozyUiTheme.InkText, TextAnchor.MiddleLeft, true, _iconSet);
                Text status = CozyHudWidgets.Label(rect, "Status", "", TopLeft, TopLeft,
                    new Vector2(280f, -8f), new Vector2(72f, 24f), 11, CozyUiTheme.PositiveGreen, TextAnchor.MiddleRight, true, _iconSet);
                Text desc = CozyHudWidgets.Label(rect, "Desc", "", TopLeft, TopLeft,
                    new Vector2(10f, -35f), new Vector2(cardW - 20f, 36f), 11, CozyUiTheme.SubtleText,
                    TextAnchor.UpperLeft, false, _iconSet, wrap: true);

                _cards.Add(new CardUi
                {
                    Root = rect,
                    Bg = bg,
                    BadgeBg = badge,
                    BadgeText = badgeTxt,
                    Title = title,
                    Desc = desc,
                    Status = status
                });
            }

            // Bottom Pager
            _prevBtn = CozyHudWidgets.CircleGlyphButton(_root, "PrevPage", "‹", TopLeft, TopLeft,
                new Vector2(width * 0.5f - 78f, -(height - 38f)), 28f, () => ChangePage(-1), _iconSet);
            _pageText = CozyHudWidgets.Label(_root, "PageText", "1 / 1", TopLeft, TopLeft,
                new Vector2(width * 0.5f - 44f, -(height - 38f)), new Vector2(88f, 28f), 13, CozyUiTheme.InkText,
                TextAnchor.MiddleCenter, true, _iconSet);
            _nextBtn = CozyHudWidgets.CircleGlyphButton(_root, "NextPage", "›", TopLeft, TopLeft,
                new Vector2(width * 0.5f + 50f, -(height - 38f)), 28f, () => ChangePage(1), _iconSet);

            _tracker.ProgressionChanged += Refresh;
            _root.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_tracker != null) _tracker.ProgressionChanged -= Refresh;
        }

        public void SetOpen(bool open)
        {
            if (!_built || _root == null) return;
            _root.gameObject.SetActive(open);
            if (open)
            {
                _root.SetAsLastSibling();
                Refresh();
            }
        }

        public void Toggle() => SetOpen(!IsOpen);

        public void SelectTab(TabMode tab)
        {
            _activeTab = tab;
            _page = 0;
            Refresh();
        }

        private void ChangePage(int delta)
        {
            int totalPages = Mathf.Max(1, Mathf.CeilToInt(GetActiveEntryCount() / (float)ItemsPerPage));
            _page = Mathf.Clamp(_page + delta, 0, totalPages - 1);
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
            int totalPages = Mathf.Max(1, Mathf.CeilToInt(entries.Count / (float)ItemsPerPage));
            _page = Mathf.Clamp(_page, 0, totalPages - 1);

            for (int i = 0; i < ItemsPerPage; i++)
            {
                var card = _cards[i];
                int idx = _page * ItemsPerPage + i;
                bool exists = idx < entries.Count;
                card.Root.gameObject.SetActive(exists);
                if (!exists) continue;

                var item = entries[idx];
                card.Bg.color = item.Unlocked ? CozyUiTheme.FromHex("#FFF7E4") : CozyUiTheme.FromHex("#EFE6D4");
                card.BadgeBg.color = item.Unlocked ? CozyUiTheme.HighlightHoney : CozyUiTheme.FromHex("#D6CBB8");
                card.BadgeText.text = item.Tag;
                card.Title.text = item.Title;
                card.Title.color = item.Unlocked ? CozyUiTheme.InkText : CozyUiTheme.SubtleText;
                card.Desc.text = item.Description;
                card.Status.text = item.Unlocked ? "✓ 已收录" : "未发现";
                card.Status.color = item.Unlocked ? CozyUiTheme.PositiveGreen : CozyUiTheme.SubtleText;
            }

            if (_pageText != null) _pageText.text = $"{_page + 1} / {totalPages}";
            if (_prevBtn != null) _prevBtn.interactable = _page > 0;
            if (_nextBtn != null) _nextBtn.interactable = _page < totalPages - 1;
        }

        private struct DisplayRow
        {
            public string Tag;
            public string Title;
            public string Description;
            public bool Unlocked;
        }

        private int GetActiveEntryCount()
        {
            switch (_activeTab)
            {
                case TabMode.Achievements: return TownProgressionTracker.Achievements.Length;
                case TabMode.Buildings: return TownProgressionTracker.BuildingCatalog.Length;
                case TabMode.Resources: return Enum.GetValues(typeof(TownResourceType)).Length;
                case TabMode.Professions: return TownProgressionTracker.ProfessionCatalog.Length;
                case TabMode.Plants: return TownProgressionTracker.PlantCatalog.Length;
                case TabMode.Events: return TownProgressionTracker.EventCatalog.Length;
                case TabMode.Techs: return TownProgressionTracker.TechCatalog.Length;
                default: return 0;
            }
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
