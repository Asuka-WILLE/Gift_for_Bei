using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.Sandbox.S7;
using TuanTuanTown.UIAudioPolish;
using TuanTuanTown.WorldLoop;
using UnityEngine;
using UnityEngine.UI;
using J = TuanTuanTown.UIAudioPolish.JournalUi;

namespace TuanTuanTown.Sandbox.S8
{
    /// <summary>
    /// Cozy UI overlay for S8 WorldLoop built with CozyUiTheme on the shared HUD Canvas.
    /// Every floating pill, banner, Research Tech panel, and Test_S8 console registers with
    /// TownS7Hud.RegisterExternalBlocker so PointerOverUIChecker prevents click-through cleanly.
    /// </summary>
    public sealed class TownS8HudOverlay : MonoBehaviour
    {
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        private static readonly Vector2 TopRight = new Vector2(1f, 1f);
        private const float WorldActionWidth = 34f;
        private const float WorldActionStep = WorldActionWidth + 3f;
        private const float LastWorldActionX = 208f;

        private sealed class TechCardUi
        {
            public TownTechId TechId;
            public Image Background;
            public Text Title;
            public Text Detail;
            public Text Cost, HeartCost;
            public Image Coin, Heart;
            public Button ActionButton;
            public Text ActionLabel;
        }

        private TownS8Controller _town;
        private TownS7Hud _baseHud;
        private CozyUiIconSetSO _iconSet;
        private RectTransform _root;

        // Player-facing cozy widgets
        private RectTransform _worldStatusPill;
        private Text _clockWeatherText;
        private Button _skipNightButton;
        private Button _techToggleButton;
        private Button _wakeupButton;
        private Text _wakeupLabel;

        private RectTransform _eventBanner;
        private Text _eventTitleText;
        private Text _eventDescText;
        private Button _eventActionButton;
        private Text _eventActionLabel;

        private RectTransform _techPanel;
        private Text _techHeaderSubText;
        private readonly List<TechCardUi> _techCards = new List<TechCardUi>(4);
        private Button _autoScheduleToggle;
        private Text _autoScheduleLabel;

        // Test_S8 dedicated console (null in formal Town_S8)
        private RectTransform _sandboxConsole;
        private Text _sandboxStatusText;
        private bool _built;
        private float _refreshTimer;

        public RectTransform WorldStatusPill => _worldStatusPill;
        public RectTransform EventBanner => _eventBanner;
        public RectTransform TechPanel => _techPanel;
        public RectTransform SandboxConsole => _sandboxConsole;
        public bool IsTechPanelOpen => _techPanel != null && _techPanel.gameObject.activeSelf;

        public void Build(TownS8Controller town, TownS7Hud baseHud, CozyUiIconSetSO iconSet, bool includeSandboxConsole)
        {
            if (_built || town == null || baseHud == null || baseHud.RootRect == null) return;
            _built = true;
            _town = town;
            _baseHud = baseHud;
            _iconSet = iconSet;
            _root = baseHud.RootRect;

            BuildWorldStatusPill();
            _baseHud.SetLeftDrawerTop(94f);
            BuildActiveEventBanner();
            BuildTechTreePanel();
            if (includeSandboxConsole)
            {
                BuildSandboxConsole();
            }

            BindEvents();
            Refresh();
        }

        private void OnDestroy()
        {
            UnbindEvents();
        }

        private void Update()
        {
            if (!_built || !Application.isPlaying) return;
            _refreshTimer -= Time.unscaledDeltaTime;
            if (_refreshTimer <= 0f)
            {
                _refreshTimer = 0.25f;
                Refresh();
            }
        }

        public void SetTechPanelOpen(bool open)
        {
            if (_techPanel == null) return;
            if (open && _baseHud != null)
            {
                _baseHud.CloseAllLeftDrawers();
                _techPanel.anchoredPosition = new Vector2(_town.UseJournalHud ? 24 : 12, -_baseHud.LeftDrawerTop);
            }
            _techPanel.gameObject.SetActive(open);
            if (open) _techPanel.SetAsLastSibling();
            Refresh();
        }

        public void SetSandboxConsoleOpen(bool open)
        {
            if (_sandboxConsole == null) return;
            _sandboxConsole.gameObject.SetActive(open);
            if (open) _sandboxConsole.SetAsLastSibling();
            Refresh();
        }

        // -------------------------------------------------------------------
        // UI Construction (CozyUiTheme)
        // -------------------------------------------------------------------

        private void BuildWorldStatusPill()
        {
            Image panel = CozyHudWidgets.Pill(_root, "S8_WorldStatusPill", TopLeft, TopLeft,
                new Vector2(12f, -58f), new Vector2(248f, 30f), CozyUiTheme.PanelCream, true, true);
            _worldStatusPill = (RectTransform)panel.transform;
            _baseHud.RegisterExternalBlocker(_worldStatusPill);

            _clockWeatherText = CozyHudWidgets.Label(_worldStatusPill, "ClockWeather", "第1天 11:45 · 晴",
                TopLeft, TopLeft, new Vector2(10f, 0f), new Vector2(156f, 30f), 11, CozyUiTheme.InkText,
                TextAnchor.MiddleLeft, true, _iconSet);

            _skipNightButton = MakeMiniButton(_worldStatusPill, "SkipNightBtn", "跳夜", LastWorldActionX - WorldActionStep, 4f, WorldActionWidth, 22f,
                () => _town.SkipNight(), CozyUiTheme.CardCream);
            _techToggleButton = MakeMiniButton(_worldStatusPill, "TechPanelBtn", "科研", LastWorldActionX, 4f, WorldActionWidth, 22f,
                () => SetTechPanelOpen(!IsTechPanelOpen), CozyUiTheme.HighlightHoney);
            _wakeupButton = MakeMiniButton(_worldStatusPill, "WakeupBtn", "广播", LastWorldActionX, 4f, WorldActionWidth, 22f,
                () => _town.TriggerWakeupBroadcast(), CozyUiTheme.PositiveGreen);
            _wakeupButton.gameObject.SetActive(false);
            _wakeupLabel = _wakeupButton.GetComponentInChildren<Text>();
            if (_wakeupLabel != null) _wakeupLabel.color = CozyUiTheme.HeaderText;
        }

        private void BuildActiveEventBanner()
        {
            Image banner = CozyHudWidgets.Panel(_root, "S8_EventBanner", TopCenter, TopCenter,
                new Vector2(0f, -58f), new Vector2(420f, 44f), CozyUiTheme.FromHex("#FFF7E2", 0.98f), true, true);
            _eventBanner = (RectTransform)banner.transform;
            _baseHud.RegisterExternalBlocker(_eventBanner);

            _eventTitleText = CozyHudWidgets.Label(_eventBanner, "EventTitle", "",
                TopLeft, TopLeft, new Vector2(12f, -4f), new Vector2(314f, 18f), 11, CozyUiTheme.HeaderCocoa,
                TextAnchor.MiddleLeft, true, _iconSet);
            _eventDescText = CozyHudWidgets.Label(_eventBanner, "EventDesc", "",
                TopLeft, TopLeft, new Vector2(12f, -22f), new Vector2(314f, 18f), 10, CozyUiTheme.InkText,
                TextAnchor.MiddleLeft, false, _iconSet, wrap: false);

            _eventActionButton = MakeMiniButton(_eventBanner, "EventActionBtn", "立即处理", 332f, 10f, 78f, 24f,
                OnEventActionClicked, CozyUiTheme.HighlightHoney);
            _eventActionLabel = _eventActionButton.GetComponentInChildren<Text>();
            _eventBanner.gameObject.SetActive(false);
        }

        private void BuildResearchPage()
        {
            _techPanel = J.Box(_root, "S8_TechTreePanel", "paper", 24, _baseHud.LeftDrawerTop, J.PageWidth, J.PageHeight, true).rectTransform;
            _baseHud.RegisterExternalBlocker(_techPanel);
            _techHeaderSubText = J.Heading(_techPanel, _iconSet, "art_research", "团子研究院", () => SetTechPanelOpen(false));
            string[] art = { "art_path", "art_cart", "art_horn", "art_clock" };
            var ids = new[] { TownTechId.PavedRoadBoost, TownTechId.HandcartHaul, TownTechId.WakeupMegaphone, TownTechId.SmartAutoSchedule };
            for (int i = 0; i < ids.Length; i++)
            {
                var id = ids[i];
                var paper = J.Box(_techPanel, "TechCard_" + id, "card", 20, 68 + 87 * i, 432, 80);
                var root = paper.rectTransform;
                J.Tile(root, "插画底色", 12, 12, 56, 56, i % 2 == 0 ? J.Leaf : J.Peach);
                J.Icon(root, art[i], 17, 17, 46);
                var ui = new TechCardUi
                {
                    TechId = id, Background = paper,
                    Title = J.Text(root, _iconSet, "", 81, 5, 220, 24, 16, J.Ink, TextAnchor.MiddleLeft),
                    Detail = J.Text(root, _iconSet, "", 81, 28, 232, 21, 13, J.Muted, TextAnchor.MiddleLeft, false),
                    Coin = J.Icon(root, "res_Gold", 81, 53, 18),
                    Heart = J.Icon(root, "res_HappyHeart", 150, 53, 18),
                    Cost = J.Text(root, _iconSet, "", 104, 50, 46, 23, 14, J.Ink, TextAnchor.MiddleLeft),
                    HeartCost = J.Text(root, _iconSet, "", 173, 50, 60, 23, 14, J.Ink, TextAnchor.MiddleLeft),
                    ActionButton = J.ActionButton(root, _iconSet, "研究", () => _town.UnlockTech(id), 311, 21, 108, 38, true)
                };
                ui.ActionLabel = ui.ActionButton.GetComponentInChildren<Text>();
                _techCards.Add(ui);
            }
            _autoScheduleToggle = J.ActionButton(_techPanel, _iconSet, "自动排班", () => _town.ToggleAutoSchedule(), 20, 421, 432, 38);
            _autoScheduleLabel = _autoScheduleToggle.GetComponentInChildren<Text>();
            _techPanel.gameObject.SetActive(false);
        }

        private void BuildTechTreePanel()
        {
            if (_town.UseJournalHud) { BuildResearchPage(); return; }
            const float width = 368f;
            const float height = 346f;
            Image panel = CozyHudWidgets.Panel(_root, "S8_TechTreePanel", TopLeft, TopLeft,
                new Vector2(12f, -_baseHud.LeftDrawerTop), new Vector2(width, height), CozyUiTheme.PanelCream, true, true);
            _techPanel = (RectTransform)panel.transform;
            _baseHud.RegisterExternalBlocker(_techPanel);

            CozyHudWidgets.RibbonHeader(_techPanel, "团子研究院 · 实用科技树", width - 20f, 28f,
                () => SetTechPanelOpen(false), _iconSet);

            _techHeaderSubText = CozyHudWidgets.Label(_techPanel, "SubInfo", "消耗金币与快乐爱心研究实用减负科技",
                TopLeft, TopLeft, new Vector2(12f, -38f), new Vector2(width - 24f, 18f), 11, CozyUiTheme.SubtleText,
                TextAnchor.MiddleLeft, false, _iconSet);

            TownTechId[] order =
            {
                TownTechId.PavedRoadBoost,
                TownTechId.HandcartHaul,
                TownTechId.WakeupMegaphone,
                TownTechId.SmartAutoSchedule
            };

            _techCards.Clear();
            for (int i = 0; i < order.Length; i++)
            {
                TownTechId id = order[i];
                float y = 60f + i * 62f;
                Image card = CozyHudWidgets.Card(_techPanel, "TechCard_" + id, TopLeft, TopLeft,
                    new Vector2(12f, -y), new Vector2(width - 24f, 58f), i % 2 == 0 ? CozyUiTheme.CardCream : CozyUiTheme.PanelCream, false, false);
                var cardRect = (RectTransform)card.transform;

                var ui = new TechCardUi
                {
                    TechId = id,
                    Background = card,
                    Title = CozyHudWidgets.Label(cardRect, "Title", "", TopLeft, TopLeft, new Vector2(10f, -3f), new Vector2(234f, 18f), 12, CozyUiTheme.InkText, TextAnchor.MiddleLeft, true, _iconSet),
                    Detail = CozyHudWidgets.Label(cardRect, "Detail", "", TopLeft, TopLeft, new Vector2(10f, -21f), new Vector2(234f, 18f), 10, CozyUiTheme.SubtleText, TextAnchor.MiddleLeft, false, _iconSet),
                    Cost = CozyHudWidgets.Label(cardRect, "Cost", "", TopLeft, TopLeft, new Vector2(10f, -38f), new Vector2(234f, 17f), 11, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleLeft, true, _iconSet),
                    ActionButton = MakeMiniButton(cardRect, "UnlockBtn", "研究解锁", 250f, 15f, 86f, 28f, () => _town.UnlockTech(id), CozyUiTheme.HighlightHoney)
                };
                ui.ActionLabel = ui.ActionButton.GetComponentInChildren<Text>();
                _techCards.Add(ui);
            }

            _autoScheduleToggle = MakeMiniButton(_techPanel, "AutoScheduleToggle", "自动排班：未解锁", 12f, 312f, width - 24f, 26f,
                () => _town.ToggleAutoSchedule(), CozyUiTheme.CardCream);
            _autoScheduleLabel = _autoScheduleToggle.GetComponentInChildren<Text>();

            _techPanel.gameObject.SetActive(false);
        }

        private void BuildSandboxConsole()
        {
            const float width = 312f;
            const float height = 398f;
            Image panel = CozyHudWidgets.Panel(_root, "S8_SandboxConsole", TopLeft, TopLeft,
                new Vector2(16f, -110f), new Vector2(width, height), CozyUiTheme.PanelCream, true, true);
            _sandboxConsole = (RectTransform)panel.transform;
            _baseHud.RegisterExternalBlocker(_sandboxConsole);

            Image header = CozyHudWidgets.Card(_sandboxConsole, "Header", TopLeft, TopLeft,
                new Vector2(6f, -6f), new Vector2(width - 12f, 32f), CozyUiTheme.HeaderCocoa, false, false);
            CozyHudWidgets.Label((RectTransform)header.transform, "Title", "Test_S8 世界循环测试台",
                TopLeft, TopLeft, new Vector2(10f, 0f), new Vector2(width - 52f, 32f), 14, CozyUiTheme.HeaderText,
                TextAnchor.MiddleLeft, true, _iconSet);
            CozyHudWidgets.CircleIconButton((RectTransform)header.transform, "Close",
                CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Close),
                TopLeft, TopLeft, new Vector2(width - 38f, -3f), 26f, () => SetSandboxConsoleOpen(false), _iconSet, CozyUiTheme.PanelCream);

            _sandboxStatusText = CozyHudWidgets.Label(_sandboxConsole, "Status", "",
                TopLeft, TopLeft, new Vector2(10f, -42f), new Vector2(width - 20f, 36f), 11, CozyUiTheme.SubtleText,
                TextAnchor.UpperLeft, false, _iconSet, wrap: true);

            float y = 82f;
            CozyHudWidgets.Label(_sandboxConsole, "LblDN", "昼夜控制", TopLeft, TopLeft, new Vector2(10f, -y), new Vector2(120f, 18f), 12, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleLeft, true, _iconSet);
            y += 20f;
            MakeMiniButton(_sandboxConsole, "BtnDawn", "清晨", 10f, y, 56f, 26f, () => { _town.WorldLoop.SetTimeOfDay(0.10f); Refresh(); }, CozyUiTheme.CardCream);
            MakeMiniButton(_sandboxConsole, "BtnNoon", "正午", 70f, y, 56f, 26f, () => { _town.WorldLoop.SetTimeOfDay(0.28f); Refresh(); }, CozyUiTheme.CardCream);
            MakeMiniButton(_sandboxConsole, "BtnDusk", "黄昏", 130f, y, 56f, 26f, () => { _town.WorldLoop.SetTimeOfDay(0.67f); Refresh(); }, CozyUiTheme.CardCream);
            MakeMiniButton(_sandboxConsole, "BtnNight", "夜晚", 190f, y, 56f, 26f, () => { _town.WorldLoop.SetTimeOfDay(0.84f); Refresh(); }, CozyUiTheme.CardCream);
            MakeMiniButton(_sandboxConsole, "BtnSkip", "跳夜", 250f, y, 52f, 26f, () => _town.SkipNight(), CozyUiTheme.HighlightHoney);

            y += 34f;
            CozyHudWidgets.Label(_sandboxConsole, "LblW", "3 种治愈天气", TopLeft, TopLeft, new Vector2(10f, -y), new Vector2(140f, 18f), 12, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleLeft, true, _iconSet);
            y += 20f;
            MakeMiniButton(_sandboxConsole, "BtnSunny", "晴天", 10f, y, 68f, 26f, () => { _town.WorldLoop.SetWeather(WorldWeatherType.Sunny); Refresh(); }, CozyUiTheme.CardCream);
            MakeMiniButton(_sandboxConsole, "BtnRain", "太阳小雨", 82f, y, 74f, 26f, () => { _town.WorldLoop.SetWeather(WorldWeatherType.SunShower); Refresh(); }, CozyUiTheme.CardCream);
            MakeMiniButton(_sandboxConsole, "BtnWind", "顽皮大风", 160f, y, 74f, 26f, () => { _town.WorldLoop.SetWeather(WorldWeatherType.PlayfulWind); _town.WorldLoop.TriggerWindGustNow(); Refresh(); }, CozyUiTheme.CardCream);
            MakeMiniButton(_sandboxConsole, "BtnGust", "吹阵风", 238f, y, 64f, 26f, () => { _town.WorldLoop.TriggerWindGustNow(); Refresh(); }, CozyUiTheme.HighlightHoney);

            y += 34f;
            CozyHudWidgets.Label(_sandboxConsole, "LblE", "5 个搞笑随机事件", TopLeft, TopLeft, new Vector2(10f, -y), new Vector2(160f, 18f), 12, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleLeft, true, _iconSet);
            y += 20f;
            MakeMiniButton(_sandboxConsole, "BtnEv1", "午后犯困潮", 10f, y, 94f, 26f, () => { _town.WorldLoop.TriggerEvent(WorldEventType.AfternoonSleepyWave); Refresh(); }, CozyUiTheme.CardCream);
            MakeMiniButton(_sandboxConsole, "BtnEv2", "迷路商队", 108f, y, 94f, 26f, () => { _town.WorldLoop.TriggerEvent(WorldEventType.LostCaravan); Refresh(); }, CozyUiTheme.CardCream);
            MakeMiniButton(_sandboxConsole, "BtnEv3", "大胃王日", 206f, y, 96f, 26f, () => { _town.WorldLoop.TriggerEvent(WorldEventType.BigAppetiteDay); Refresh(); }, CozyUiTheme.CardCream);
            y += 30f;
            MakeMiniButton(_sandboxConsole, "BtnEv4", "彩虹丰收节", 10f, y, 94f, 26f, () => { _town.WorldLoop.TriggerEvent(WorldEventType.RainbowHarvestFestival); Refresh(); }, CozyUiTheme.CardCream);
            MakeMiniButton(_sandboxConsole, "BtnEv5", "神秘团子", 108f, y, 94f, 26f, () => { _town.WorldLoop.TriggerEvent(WorldEventType.MysteriousVisitor); Refresh(); }, CozyUiTheme.CardCream);
            MakeMiniButton(_sandboxConsole, "BtnEvEnd", "结束事件", 206f, y, 96f, 26f, () => { _town.WorldLoop.EndActiveEvent(); Refresh(); }, CozyUiTheme.FromHex("#F0C8BC"));

            y += 34f;
            CozyHudWidgets.Label(_sandboxConsole, "LblT", "研究院科技与测试探针", TopLeft, TopLeft, new Vector2(10f, -y), new Vector2(180f, 18f), 12, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleLeft, true, _iconSet);
            y += 20f;
            MakeMiniButton(_sandboxConsole, "BtnTechOpen", "科技树面板", 10f, y, 94f, 26f, () => SetTechPanelOpen(!IsTechPanelOpen), CozyUiTheme.HighlightHoney);
            MakeMiniButton(_sandboxConsole, "BtnFunds", "补科研经费", 108f, y, 94f, 26f, () => _town.GrantResearchFundsForDebug(), CozyUiTheme.CardCream);
            MakeMiniButton(_sandboxConsole, "BtnWake", "早操广播", 206f, y, 96f, 26f, () => _town.TriggerWakeupBroadcast(), CozyUiTheme.PositiveGreen);

            y += 32f;
            MakeMiniButton(_sandboxConsole, "BtnProbe", "运行 S8 全项自检探针", 10f, y, width - 20f, 30f, () =>
            {
                if (_town is S8WorldLoopSandboxController sb) sb.RunWorldLoopProbe(out _);
            }, CozyUiTheme.HighlightHoney);
        }

        private Button MakeMiniButton(Transform parent, string name, string label, float x, float y, float w, float h, Action onClick, Color tint)
        {
            Image pill = CozyHudWidgets.Pill(parent, name, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(w, h), tint, false, true);
            var rect = (RectTransform)pill.transform;
            Button btn = CozyHudWidgets.AttachButton(rect, () =>
            {
                onClick?.Invoke();
                Refresh();
            }, tint);
            CozyHudWidgets.Label(rect, "Label", label, TopLeft, TopLeft, new Vector2(2f, 0f), new Vector2(w - 4f, h), 11, CozyUiTheme.InkText, TextAnchor.MiddleCenter, true, _iconSet);
            return btn;
        }

        // -------------------------------------------------------------------
        // Refresh & Events
        // -------------------------------------------------------------------

        public void Refresh()
        {
            if (!_built || _town == null || _town.WorldLoop == null) return;
            var wl = _town.WorldLoop;
            var dn = wl.DayNight;
            var ev = wl.RandomEvents;
            var tech = wl.TechTree;

            if (_clockWeatherText != null && dn != null)
            {
                string weatherName = wl.CurrentWeather == WorldWeatherType.Sunny ? "晴" : WeatherController.GetWeatherDisplayName(wl.CurrentWeather);
                string sky = wl.IsNightTime ? "夜 · " : string.Empty;
                _clockWeatherText.text = $"{sky}{dn.ShortClockText} · {weatherName}";
            }

            if (_skipNightButton != null && dn != null)
            {
                bool canSkip = dn.CanSkipNight;
                _skipNightButton.interactable = canSkip;
                CozyHudWidgets.SetButtonTint(_skipNightButton, canSkip ? CozyUiTheme.HighlightHoney : CozyUiTheme.FromHex("#ECE2CE"));
            }

            if (_techToggleButton != null)
            {
                CozyHudWidgets.SetButtonTint(_techToggleButton, IsTechPanelOpen ? CozyUiTheme.PositiveGreen : CozyUiTheme.HighlightHoney);
            }

            if (_wakeupButton != null && tech != null)
            {
                bool hasMegaphone = tech.IsUnlocked(TownTechId.WakeupMegaphone);
                bool ready = hasMegaphone && tech.WakeupCooldownRemaining <= 0.05f;
                _wakeupButton.gameObject.SetActive(hasMegaphone);
                float actionsX = LastWorldActionX - (hasMegaphone ? 2f : 1f) * WorldActionStep;
                ((RectTransform)_skipNightButton.transform).anchoredPosition = new Vector2(actionsX, -4f);
                ((RectTransform)_techToggleButton.transform).anchoredPosition = new Vector2(actionsX + WorldActionStep, -4f);
                _clockWeatherText.rectTransform.sizeDelta = new Vector2(actionsX - 14f, 30f);
                _clockWeatherText.fontSize = hasMegaphone ? 10 : 11;
                _wakeupButton.interactable = ready;
                CozyHudWidgets.SetButtonTint(_wakeupButton, ready ? CozyUiTheme.PositiveGreen : CozyUiTheme.FromHex("#DDD3BE"));
                if (_wakeupLabel != null)
                {
                    _wakeupLabel.text = ready ? "广播" : $"{tech.WakeupCooldownRemaining:0}s";
                    _wakeupLabel.color = ready ? CozyUiTheme.HeaderText : CozyUiTheme.SubtleText;
                }
            }

            RefreshEventBanner(ev, tech);
            RefreshTechPanel(tech);
            RefreshSandboxConsole(wl);
        }

        private void RefreshEventBanner(RandomEventController ev, TechTreeController tech)
        {
            if (_eventBanner == null || ev == null) return;
            bool active = ev.HasActiveEvent;
            _eventBanner.gameObject.SetActive(active);
            if (!active) return;

            _eventTitleText.text = $"【{RandomEventController.GetEventTitle(ev.ActiveEvent)}】 剩余 {ev.EventTimeRemaining:0}s";
            _eventDescText.text = RandomEventController.GetEventDescription(ev.ActiveEvent);

            bool showAction = false;
            string actionText = string.Empty;
            switch (ev.ActiveEvent)
            {
                case WorldEventType.LostCaravan:
                    showAction = true;
                    actionText = "交付特惠单";
                    break;
                case WorldEventType.MysteriousVisitor:
                    showAction = ev.HasActiveVisitor;
                    actionText = "喂食收编";
                    break;
                case WorldEventType.AfternoonSleepyWave:
                    showAction = tech != null && tech.IsUnlocked(TownTechId.WakeupMegaphone);
                    actionText = "早操唤醒";
                    break;
            }

            _eventActionButton.gameObject.SetActive(showAction);
            if (showAction && _eventActionLabel != null) _eventActionLabel.text = actionText;
        }

        private void RefreshTechPanel(TechTreeController tech)
        {
            if (_techPanel == null || !_techPanel.gameObject.activeSelf || tech == null) return;

            bool hasInstitute = tech.HasConstructedResearchInstitute();
            int gold = _town.Economy.GetAmount(TownResourceType.Gold);
            int hearts = _town.Economy.GetAmount(TownResourceType.HappyHeart);
            _techHeaderSubText.text = _town.UseJournalHud ? $"已研究 {tech.UnlockedCount} / 4    ·    金币 {gold}    爱心 {hearts}" : hasInstitute
                ? $"研究院运行中 · 金币 {gold} · 爱心 {hearts} · {tech.UnlockedCount}/4"
                : $"需先建造「团子研究院」 · 金币 {gold} · 爱心 {hearts}";

            for (int i = 0; i < _techCards.Count; i++)
            {
                var card = _techCards[i];
                var def = tech.GetDefinition(card.TechId);
                if (def == null) continue;

                bool unlocked = tech.IsUnlocked(card.TechId);
                bool canUnlock = !unlocked && tech.CanUnlockTech(card.TechId, out _);

                if (_town.UseJournalHud)
                {
                    card.Title.text = def.title;
                    card.Detail.text = def.summary;
                    int needGold = Mathf.Max(0, def.goldCost - gold);
                    int needHearts = Mathf.Max(0, def.heartCost - hearts);
                    card.Cost.text = def.goldCost.ToString();
                    card.HeartCost.text = def.heartCost.ToString();
                    card.Cost.color = !unlocked && needGold > 0 ? J.Coral : J.Muted;
                    card.HeartCost.color = !unlocked && needHearts > 0 ? J.Coral : J.Muted;
                    card.ActionButton.interactable = canUnlock;
                    card.ActionLabel.text = unlocked ? "已研究" : canUnlock ? "立即研究" :
                        !hasInstitute ? "先建研究院" : needGold > 0 && needHearts > 0 ? "缺金币和爱心" :
                        needGold > 0 ? $"差 {needGold} 金币" : $"差 {needHearts} 爱心";
                    J.Tint(card.ActionButton, canUnlock ? J.Mint : J.Sand);
                    card.ActionLabel.color = canUnlock ? Color.white : unlocked ? J.Mint : J.Muted;
                    card.Background.sprite = J.Art(unlocked ? "selected" : "card");
                    continue;
                }

                card.Title.text = unlocked ? $"{def.title} · 已解锁" : def.title;
                card.Detail.text = def.summary;
                card.Cost.text = unlocked ? "效果已永久生效" : $"费用：金币 {def.goldCost}  ·  快乐爱心 {def.heartCost}";
                card.ActionButton.interactable = canUnlock;

                if (unlocked)
                {
                    card.ActionLabel.text = "已解锁";
                    CozyHudWidgets.SetButtonTint(card.ActionButton, CozyUiTheme.PositiveGreen);
                    card.ActionLabel.color = CozyUiTheme.HeaderText;
                }
                else if (canUnlock)
                {
                    card.ActionLabel.text = "研究解锁";
                    CozyHudWidgets.SetButtonTint(card.ActionButton, CozyUiTheme.HighlightHoney);
                    card.ActionLabel.color = CozyUiTheme.InkText;
                }
                else
                {
                    card.ActionLabel.text = "条件不足";
                    CozyHudWidgets.SetButtonTint(card.ActionButton, CozyUiTheme.FromHex("#E2D8C5"));
                    card.ActionLabel.color = CozyUiTheme.SubtleText;
                }
            }

            bool hasAuto = tech.IsUnlocked(TownTechId.SmartAutoSchedule);
            _autoScheduleToggle.interactable = hasAuto;
            if (_town.UseJournalHud)
            {
                J.Select(_autoScheduleToggle, hasAuto && tech.AutoScheduleEnabled);
                _autoScheduleLabel.text = !hasAuto ? "研究智能自动排班表后，可开启自动补位" :
                    tech.AutoScheduleEnabled ? "自动补位已开启   ·   点击暂停" : "自动补位已暂停   ·   点击开启";
                return;
            }
            _autoScheduleLabel.text = !hasAuto
                ? "智能自动排班表：研究解锁后可开关"
                : (tech.AutoScheduleEnabled ? "智能自动排班表：已开启（自动补位空岗）" : "智能自动排班表：已暂停（点击开启）");
            CozyHudWidgets.SetButtonTint(_autoScheduleToggle, hasAuto && tech.AutoScheduleEnabled ? CozyUiTheme.PositiveGreen : CozyUiTheme.CardCream);
            _autoScheduleLabel.color = hasAuto && tech.AutoScheduleEnabled ? CozyUiTheme.HeaderText : CozyUiTheme.InkText;
        }

        private void RefreshSandboxConsole(WorldLoopManager wl)
        {
            if (_sandboxConsole == null || !_sandboxConsole.gameObject.activeSelf || _sandboxStatusText == null) return;
            _sandboxStatusText.text = $"状态：{(wl.IsNightTime ? "夜晚" : "白天")}({wl.NormalizedTimeOfDay:0.00}) · " +
                                      $"{WeatherController.GetWeatherDisplayName(wl.CurrentWeather)} · " +
                                      $"事件={RandomEventController.GetEventTitle(wl.ActiveEvent)} · " +
                                      $"荷叶伞={wl.Weather.ActiveUmbrellaCount} · 科技={wl.TechTree.UnlockedCount}/4";
        }

        private void OnEventActionClicked()
        {
            if (_town == null || _town.WorldLoop == null) return;
            switch (_town.WorldLoop.ActiveEvent)
            {
                case WorldEventType.LostCaravan:
                    _town.DeliverLostCaravan();
                    break;
                case WorldEventType.MysteriousVisitor:
                    _town.FeedAndRecruitVisitor();
                    break;
                case WorldEventType.AfternoonSleepyWave:
                    _town.TriggerWakeupBroadcast();
                    break;
            }
        }

        private void BindEvents()
        {
            EventBus.Subscribe<DayNightChangedEvent>(OnDayNightChanged);
            EventBus.Subscribe<WeatherChangedEvent>(OnWeatherChanged);
            EventBus.Subscribe<WorldEventStartedEvent>(OnWorldEventStarted);
            EventBus.Subscribe<WorldEventEndedEvent>(OnWorldEventEnded);
            EventBus.Subscribe<TechUnlockedEvent>(OnTechUnlocked);
            EventBus.Subscribe<GameRestoredEvent>(OnRestored);
            if (_baseHud != null) _baseHud.PanelOpened += OnBaseHudPanelOpened;
        }

        private void UnbindEvents()
        {
            EventBus.Unsubscribe<DayNightChangedEvent>(OnDayNightChanged);
            EventBus.Unsubscribe<WeatherChangedEvent>(OnWeatherChanged);
            EventBus.Unsubscribe<WorldEventStartedEvent>(OnWorldEventStarted);
            EventBus.Unsubscribe<WorldEventEndedEvent>(OnWorldEventEnded);
            EventBus.Unsubscribe<TechUnlockedEvent>(OnTechUnlocked);
            EventBus.Unsubscribe<GameRestoredEvent>(OnRestored);
            if (_baseHud != null) _baseHud.PanelOpened -= OnBaseHudPanelOpened;
        }

        private void OnBaseHudPanelOpened(TownS7Hud.Panel panel)
        {
            if (panel != TownS7Hud.Panel.Inspector && IsTechPanelOpen)
            {
                SetTechPanelOpen(false);
            }
        }

        private void OnDayNightChanged(DayNightChangedEvent _) => Refresh();
        private void OnWeatherChanged(WeatherChangedEvent _) => Refresh();
        private void OnWorldEventStarted(WorldEventStartedEvent _) => Refresh();
        private void OnWorldEventEnded(WorldEventEndedEvent _) => Refresh();
        private void OnTechUnlocked(TechUnlockedEvent _) => Refresh();
        private void OnRestored(GameRestoredEvent _) => Refresh();
    }
}
