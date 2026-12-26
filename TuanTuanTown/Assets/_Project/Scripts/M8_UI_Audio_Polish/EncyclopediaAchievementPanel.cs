using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;
using UnityEngine.UI;
using J = TuanTuanTown.UIAudioPolish.JournalUi;

namespace TuanTuanTown.UIAudioPolish
{
    /// <summary>
    /// Full Cozy Town Encyclopedia (Buildings / Resources / 18 Professions / 6 Plants / 5 Events / 20 Techs)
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

        private static readonly string[] TabLabels = { "成就墙", "建筑", "资源", "职业", "植物", "事件", "科技" };
        private static readonly string[] TabArt = { "art_cup", "art_build", "art_stock", "art_tuan", "art_leaf", "art_umbrella", "art_research" };
        private static readonly string[] Awards = { "art_tuan", "art_build", "art_hanger", "art_camera", "art_star", "res_CreamCake",
            "art_spa", "art_research", "art_umbrella", "res_BlindBox", "art_spa", "art_cup" };
        private static readonly string[] Events = { "art_clock", "art_cart", "res_DeluxeBento", "res_Wheat", "art_tuan" };
        private const float ViewportHeight = 398;

        private sealed class Entry
        {
            public RectTransform Root;
            public Image Paper, Stamp, Art, Check;
            public Text Tag, Title, Description;
        }
        private TownProgressionTracker _tracker;
        private CozyUiIconSetSO _iconSet;
        private RectTransform _scrimRoot, _root, _fill;
        private Text _summary, _count;
        private CozyScrollRect _scrollRect;
        private Scrollbar _scrollbar;
        private readonly Button[] _tabButtons = new Button[TabLabels.Length];
        private readonly List<Entry> _cards = new List<Entry>();
        private TabMode _activeTab;
        private bool _built;
        public Func<string, Sprite> BuildingArt { get; set; }
        public RectTransform PanelRoot => _root;
        public bool IsOpen => _root != null && _root.gameObject.activeSelf;
        public TabMode ActiveTab => _activeTab;

        public void Build(RectTransform canvasRoot, TownProgressionTracker tracker, CozyUiIconSetSO icons, Action<RectTransform> registerBlocker)
        {
            if (_built || canvasRoot == null || tracker == null) return;
            _built = true;
            _tracker = tracker;
            _iconSet = icons;
            _scrimRoot = CozyHudWidgets.ModalScrim(canvasRoot, "S10_EncyclopediaScrim", () => SetOpen(false));
            _root = J.Box(_scrimRoot, "S10_EncyclopediaPanel", "paper", 0, 0, 890, 556, true, CozyHudWidgets.Center).rectTransform;
            registerBlocker?.Invoke(_scrimRoot);
            _summary = J.Heading(_root, icons, "art_book", "团团镇图鉴", () => SetOpen(false), hasSubtitle: false);
            _count = J.Text(_root, icons, "", 553, 11, 254, 26, 15, J.Mint, TextAnchor.MiddleRight);
            var track = J.Tile(_root, "收集进度", 597, 42, 210, 8, J.Sand);
            _fill = J.Tile(track.transform, "已收录", 0, 0, 0, 8, J.Mint).rectTransform;

            for (int i = 0; i < TabLabels.Length; i++)
            {
                int tab = i;
                var b = J.Button(_root, "Tab_" + i, () => SelectTab((TabMode)tab), 23 + i * 121, 72, 114, 39);
                J.Icon(b.transform, TabArt[i], 13, 6, 27);
                J.Text(b.transform, icons, TabLabels[i], 40, 0, 64, 39, 15);
                _tabButtons[i] = b;
            }
            _scrollRect = J.List(_root, "EncyclopediaViewport", 24, 129, 838, ViewportHeight, 102, out _scrollbar);
            _tracker.ProgressionChanged += Refresh;
            SetOpen(false);
        }

        private Entry CreateEntry(int i)
        {
            var e = new Entry();
            e.Paper = J.Box(_scrollRect.content, "图鉴条目", "card", i % 2 * 425, i / 2 * 102, 413, 92, true);
            e.Root = e.Paper.rectTransform;
            e.Stamp = J.Tile(e.Root, "图章", 13, 13, 66, 66, J.Sand);
            e.Art = J.Icon(e.Root, "art_star", 18, 18, 56);
            e.Art.preserveAspect = true;
            e.Title = J.Text(e.Root, _iconSet, "", 93, 10, 214, 25, 17, J.Ink, TextAnchor.MiddleLeft);
            e.Title.supportRichText = false;
            e.Title.resizeTextForBestFit = true;
            e.Title.resizeTextMinSize = 13;
            e.Title.resizeTextMaxSize = 17;
            e.Description = J.Text(e.Root, _iconSet, "", 93, 37, 305, 48, 13, J.Muted, TextAnchor.UpperLeft, false);
            e.Description.horizontalOverflow = HorizontalWrapMode.Wrap;
            e.Description.supportRichText = false;
            e.Tag = J.Text(e.Root, _iconSet, "", 311, 10, 86, 24, 12, J.Muted, TextAnchor.MiddleRight);
            e.Tag.supportRichText = false;
            e.Tag.resizeTextForBestFit = true;
            e.Tag.resizeTextMinSize = 10;
            e.Tag.resizeTextMaxSize = 12;
            e.Check = J.Tile(e.Root, "已收录", 59, 59, 22, 22, J.Mint);
            J.Icon(e.Check.transform, "check", 3, 3, 16);
            SetLayerRecursively(e.Root, _root.gameObject.layer);
            return e;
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
                FitPanelToViewport();
                Refresh();
            }
        }

        /// <summary>
        /// Clamps the 890×556 Encyclopedia panel scale (never up) inside the scrim viewport so it never
        /// overflows any screen aspect ratio (4K / 21:9 ultrawide) or UI scale percentage.
        /// </summary>
        private void FitPanelToViewport()
        {
            if (_root == null || _scrimRoot == null) return;
            float w = _scrimRoot.rect.width;
            float h = _scrimRoot.rect.height;
            if (w <= 100f || h <= 100f) return;
            _root.localScale = Vector3.one * Mathf.Min(1f,
                (w - 28f) / Mathf.Max(1f, _root.sizeDelta.x),
                (h - 28f) / Mathf.Max(1f, _root.sizeDelta.y));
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
            if (!_built || _tracker == null || !IsOpen) return;
            FitPanelToViewport();
            for (int i = 0; i < _tabButtons.Length; i++) J.Select(_tabButtons[i], i == (int)_activeTab);
            var entries = BuildCurrentTabItems();
            while (_cards.Count < entries.Count) _cards.Add(CreateEntry(_cards.Count));
            int collected = 0;
            for (int i = 0; i < _cards.Count; i++)
            {
                var card = _cards[i];
                card.Root.gameObject.SetActive(i < entries.Count);
                if (i >= entries.Count) continue;
                var item = entries[i];
                if (item.Unlocked) collected++;
                card.Paper.sprite = J.Art(item.Unlocked ? "card" : "flat");
                card.Paper.color = item.Unlocked ? Color.white : CozyUiTheme.FromHex("#F6EFDF");
                card.Stamp.color = item.Unlocked ? J.Leaf : CozyUiTheme.FromHex("#EEE1CA");
                card.Art.sprite = EntryArt(i);
                card.Art.color = item.Unlocked ? Color.white : new Color(.95f, .88f, .81f, .68f);
                card.Title.text = item.Title;
                card.Title.color = item.Unlocked ? J.Ink : J.Muted;
                card.Description.text = item.Description;
                card.Tag.text = item.Tag;
                card.Tag.color = item.Unlocked ? J.Mint : J.Muted;
                card.Check.gameObject.SetActive(item.Unlocked);
            }
            _count.text = $"{TabLabels[(int)_activeTab]}    {collected} / {entries.Count}";
            _fill.sizeDelta = new Vector2(210f * collected / Mathf.Max(1, entries.Count), 8);
            _summary.text = string.Empty;
            float h = Mathf.Max(ViewportHeight, (entries.Count + 1) / 2 * 102 - 10);
            _scrollRect.content.sizeDelta = new Vector2(838, h);
            bool scroll = h > ViewportHeight;
            _scrollRect.vertical = scroll;
            _scrollbar.gameObject.SetActive(scroll);
            if (!scroll) _scrollRect.ResetScrollImmediate();
        }

        private Sprite EntryArt(int i)
        {
            switch (_activeTab)
            {
                case TabMode.Buildings: return BuildingArt?.Invoke(TownProgressionTracker.BuildingCatalog[i].Id) ?? J.Art("art_build");
                case TabMode.Resources: return J.Resource((TownResourceType)i, _iconSet);
                case TabMode.Professions: return J.Art(ProfessionArt(TownProgressionTracker.ProfessionCatalog[i].Id));
                case TabMode.Plants: return J.Art(i < J.Plants.Length ? J.Plants[i] : "art_leaf");
                case TabMode.Events: return J.Art(i < Events.Length ? Events[i] : "art_star");
                case TabMode.Techs: return J.Art(ResearchNode.All[i].Icon);
                default: return J.Art(i < Awards.Length ? Awards[i] : "art_cup");
            }
        }

        private static string ProfessionArt(string id)
        {
            switch (id)
            {
                case "Farmer": return "res_Wheat";
                case "Lumber": return "res_Wood";
                case "Chef": return "res_Bread";
                case "Mayor": return "art_horn";
                case "Merchant": return "art_cart";
                case "Shopper": return "res_BlindBox";
                case "Gardener": return "art_leaf";
                case "Miner": return "res_Stone";
                case "Postman": return "art_orders";
                case "Scholar": return "art_research";
                case "Cowboy": return "res_Milk";
                case "Artisan": return "res_CraftGoods";
                case "Patissier": return "res_CreamCake";
                case "Clerk": return "art_roster";
                case "CraftMaster": return "res_FineComponent";
                case "OnsenGuest": return "art_spa";
                case "CelebrationStar": return "res_FireworkPack";
                default: return "art_tuan";
            }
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
                    foreach (var ev in TownProgressionTracker.AllEventCatalog)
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
