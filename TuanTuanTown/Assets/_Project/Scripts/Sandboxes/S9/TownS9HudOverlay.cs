using System;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.Sandbox.S7;
using TuanTuanTown.UIAudioPolish;
using TuanTuanTown.WorldLoop;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace TuanTuanTown.Sandbox.S9
{
    /// <summary>
    /// Cozy UI overlay for S9 Endgame Wonder, Fireworks Celebration Banner, 5★ Graduation Card,
    /// Endless Sandbox mode controls, and Test_S9 dedicated sandbox console (absent in formal Town_S9).
    /// All visible panels register with TownS7Hud.RegisterExternalBlocker so PointerOverUIChecker prevents click-through.
    /// </summary>
    public sealed class TownS9HudOverlay : MonoBehaviour
    {
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        private static readonly Vector2 TopRight = new Vector2(1f, 1f);
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        private TownS9Controller _town;
        private TownS7Hud _baseHud;
        private CozyUiIconSetSO _iconSet;
        private RectTransform _root;

        // Player-facing cozy widgets
        private RectTransform _wonderStatusPill;
        private Text _wonderPillText;
        private Button _wonderPanelToggle;
        private Button _fireworksReplayBtn;

        private RectTransform _wonderPanel, _wonderScrim;
        private Text _wonderStageTitle;
        private Button _nextWonder;
        private Text _wonderStageDetail;
        private Text _wonderCostText;
        private Image _wonderProgressFill;
        private Button _advanceStageBtn;
        private Text _advanceStageLabel;
        private Button _panelFireworksBtn;

        private RectTransform _celebrationBanner;
        private Text _celebrationBannerText;
        private Button _skipCelebrationBtn;

        private RectTransform _graduationCard, _graduationScrim;
        private Text _graduationStatsText;
        private Button _enterEndlessBtn;
        private Button _replayFromCardBtn;

        // Test_S9 dedicated console (null in formal Town_S9)
        private RectTransform _sandboxConsole;
        private Text _sandboxStatusText;

        private bool _built;
        private float _refreshTimer;

        public RectTransform WonderStatusPill => _wonderStatusPill;
        public RectTransform WonderPanel => _wonderPanel;
        public RectTransform CelebrationBanner => _celebrationBanner;
        public RectTransform GraduationCard => _graduationCard;
        public RectTransform SandboxConsole => _sandboxConsole;
        public bool IsWonderPanelOpen => _wonderPanel != null && _wonderPanel.gameObject.activeSelf;
        public bool IsGraduationCardOpen => _graduationCard != null && _graduationCard.gameObject.activeSelf;

        public void Build(TownS9Controller town, TownS7Hud baseHud, CozyUiIconSetSO iconSet, bool includeSandboxConsole)
        {
            if (_built || town == null || baseHud == null || baseHud.RootRect == null) return;
            _built = true;
            _town = town;
            _baseHud = baseHud;
            _baseHud.OpenWonderBuilding = building =>
            {
                _town.Wonder.SelectWonder(building);
                SetWonderPanelOpen(true);
                Refresh();
            };
            _iconSet = iconSet;
            _root = baseHud.RootRect;

            BuildWonderStatusPill();
            _baseHud.SetLeftDrawerTop(126f);
            BuildWonderConstructionPanel();
            BuildCelebrationBanner();
            BuildGraduationCard();
            if (includeSandboxConsole)
            {
                BuildSandboxConsole();
            }

            BindEvents();
            Refresh();
        }

        private void OnDestroy() => UnbindEvents();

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

        public void SetWonderPanelOpen(bool open)
        {
            if (_wonderPanel == null) return;
            if (open)
            {
                _baseHud?.CloseAllLeftDrawers();
                _town?.WorldHud?.SetTechPanelOpen(false);
            }
            _wonderScrim.gameObject.SetActive(open);
            _wonderPanel.gameObject.SetActive(open);
            if (open) _wonderScrim.SetAsLastSibling();
            Refresh();
        }

        public void SetGraduationCardOpen(bool open)
        {
            if (_graduationCard == null) return;
            if (open && IsWonderPanelOpen) SetWonderPanelOpen(false);
            _graduationScrim.gameObject.SetActive(open);
            _graduationCard.gameObject.SetActive(open);
            if (open) _graduationScrim.SetAsLastSibling();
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
        // Cozy UI Construction
        // -------------------------------------------------------------------

        private void BuildWonderStatusPill()
        {
            Image panel = CozyHudWidgets.Pill(_root, "S9_WonderStatusPill", TopLeft, TopLeft,
                new Vector2(12f, -92f), new Vector2(248f, 28f), CozyUiTheme.PanelCream, true, true);
            _wonderStatusPill = (RectTransform)panel.transform;
            _baseHud.RegisterExternalBlocker(_wonderStatusPill);

            _wonderPillText = CozyHudWidgets.Label(_wonderStatusPill, "WonderPillText", "奇观 0/3",
                TopLeft, TopLeft, new Vector2(10f, 0f), new Vector2(130f, 28f), 11, CozyUiTheme.InkText,
                TextAnchor.MiddleLeft, true, _iconSet);

            _wonderPanelToggle = MakeMiniButton(_wonderStatusPill, "WonderBtn", "奇观", 144f, 3f, 46f, 22f,
                () => SetWonderPanelOpen(!IsWonderPanelOpen), CozyUiTheme.HighlightHoney);
            _fireworksReplayBtn = MakeMiniButton(_wonderStatusPill, "FireworksBtn", "烟花", 194f, 3f, 46f, 22f,
                () => _town.ReplayFireworksCelebration(), CozyUiTheme.FromHex("#F5A6B8"));
        }

        private float _nextWonderClick;

        private void AdvanceFromPanel(bool allowGraduation)
        {
            if (!IsWonderPanelOpen || _town.Wonder == null || Time.unscaledTime < _nextWonderClick) return;
            if (_town.Wonder.IsWonderComplete)
            {
                if (allowGraduation && !_town.Wonder.IsEndlessSandbox) SetGraduationCardOpen(true);
                return;
            }
            if (_town.AdvanceWonderStage(bypassCost: false))
                _nextWonderClick = Time.unscaledTime + 0.4f;
        }

        private void BuildWonderConstructionPanel()
        {
            const float width = 404f;
            const float height = 304f;
            _wonderScrim = CozyHudWidgets.ModalScrim(_root, "S9_WonderScrim", () => SetWonderPanelOpen(false));
            _baseHud.RegisterExternalBlocker(_wonderScrim);
            Image panel = CozyHudWidgets.Panel(_wonderScrim, "S9_WonderPanel", TopRight, TopRight,
                new Vector2(-80f, -58f), new Vector2(width, height), CozyUiTheme.PanelCream, true, true);
            _wonderPanel = panel.rectTransform;
            // Child buttons handle their own clicks. The non-interactive panel surface
            // receives clicks over the title, progress bar, description and cost card.
            var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            click.callback.AddListener(data =>
            {
                if (data is PointerEventData pointer && pointer.button == PointerEventData.InputButton.Left &&
                    pointer.clickCount == 2 && !pointer.dragging)
                    AdvanceFromPanel(false);
            });
            panel.gameObject.AddComponent<EventTrigger>().triggers.Add(click);

            CozyHudWidgets.RibbonHeader(_wonderPanel, "奇观", width - 20f, 30f,
                () => SetWonderPanelOpen(false), _iconSet);

            _wonderStageTitle = CozyHudWidgets.Label(_wonderPanel, "StageTitle", "",
                TopLeft, TopLeft, new Vector2(14f, -42f), new Vector2(width - 28f, 22f), 13, CozyUiTheme.HeaderCocoa,
                TextAnchor.MiddleLeft, true, _iconSet);

            _nextWonder = MakeMiniButton(_wonderPanel, "NextWonder", "下一座", width - 84f, 39f, 70f, 26f,
                () => { _town.Wonder.NextWonder(); Refresh(); }, CozyUiTheme.CardCream);

            // 3-Stage Progress Bar
            Image track = CozyHudWidgets.Card(_wonderPanel, "ProgressTrack", TopLeft, TopLeft,
                new Vector2(14f, -70f), new Vector2(width - 28f, 12f), CozyUiTheme.CardCream, false, false);
            _wonderProgressFill = CozyHudWidgets.Card((RectTransform)track.transform, "ProgressFill", TopLeft, TopLeft,
                Vector2.zero, new Vector2(0f, 12f), CozyUiTheme.HighlightHoney, false, false);

            _wonderStageDetail = CozyHudWidgets.Label(_wonderPanel, "StageDetail", "",
                TopLeft, TopLeft, new Vector2(14f, -88f), new Vector2(width - 28f, 48f), 12, CozyUiTheme.InkText,
                TextAnchor.UpperLeft, false, _iconSet, wrap: true);

            Image costCard = CozyHudWidgets.Card(_wonderPanel, "CostCard", TopLeft, TopLeft,
                new Vector2(14f, -142f), new Vector2(width - 28f, 66f), CozyUiTheme.CardCream, false, false);
            _wonderCostText = CozyHudWidgets.Label((RectTransform)costCard.transform, "CostText", "",
                TopLeft, TopLeft, new Vector2(10f, -6f), new Vector2(width - 48f, 54f), 12, CozyUiTheme.InkText,
                TextAnchor.UpperLeft, true, _iconSet, wrap: true);

            _advanceStageBtn = MakeMiniButton(_wonderPanel, "AdvanceStageBtn", "投入建材推进阶段", 14f, 218f, width - 28f, 34f,
                () => AdvanceFromPanel(true), CozyUiTheme.HighlightHoney);
            _advanceStageLabel = _advanceStageBtn.GetComponentInChildren<Text>();

            _panelFireworksBtn = MakeMiniButton(_wonderPanel, "ReplayFireworksBtn", "重放全镇烟花庆典", 14f, 258f, width - 28f, 30f,
                () => _town.ReplayFireworksCelebration(), CozyUiTheme.FromHex("#F5A6B8"));

            JournalUi.Bookmark(_wonderPanel, "art_wheel");
            _wonderPanel.gameObject.SetActive(false);
            _wonderScrim.gameObject.SetActive(false);
        }

        private void BuildCelebrationBanner()
        {
            Image banner = CozyHudWidgets.Panel(_root, "S9_CelebrationBanner", TopCenter, TopCenter,
                new Vector2(0f, -108f), new Vector2(440f, 48f), CozyUiTheme.FromHex("#FFF4D8", 0.98f), true, true);
            _celebrationBanner = (RectTransform)banner.transform;
            _baseHud.RegisterExternalBlocker(_celebrationBanner);

            _celebrationBannerText = CozyHudWidgets.Label(_celebrationBanner, "BannerText",
                "★ 5★ 梦想团团镇竣工！全镇盛大烟花庆典正在绽放~",
                TopLeft, TopLeft, new Vector2(14f, 0f), new Vector2(304f, 48f), 13, CozyUiTheme.HeaderCocoa,
                TextAnchor.MiddleLeft, true, _iconSet, wrap: true);

            _skipCelebrationBtn = MakeMiniButton(_celebrationBanner, "FinishShowBtn", "领取毕业贺卡", 324f, 10f, 104f, 28f,
                () => _town.FinishCelebrationAndShowCard(), CozyUiTheme.HighlightHoney);
            _celebrationBanner.gameObject.SetActive(false);
        }

        private void BuildGraduationCard()
        {
            const float width = 448f;
            const float height = 312f;
            _graduationScrim = CozyHudWidgets.ModalScrim(_root, "S9_GraduationScrim", () => SetGraduationCardOpen(false));
            _baseHud.RegisterExternalBlocker(_graduationScrim);
            Image card = CozyHudWidgets.Panel(_graduationScrim, "S9_GraduationCard", Center, Center,
                Vector2.zero, new Vector2(width, height), CozyUiTheme.FromHex("#FFF8E8", 0.99f), true, true);
            _graduationCard = card.rectTransform;

            CozyHudWidgets.RibbonHeader(_graduationCard, "★★★★★ 五星梦想团团镇 · 毕业贺卡", width - 20f, 38f,
                () => SetGraduationCardOpen(false), _iconSet);

            CozyHudWidgets.Label(_graduationCard, "Wish",
                "「奇观」圆满落成！",
                TopLeft, TopLeft, new Vector2(18f, -54f), new Vector2(width - 36f, 52f), 14, CozyUiTheme.HeaderCocoa,
                TextAnchor.MiddleCenter, true, _iconSet, wrap: true);

            Image statsBox = CozyHudWidgets.Card(_graduationCard, "StatsBox", TopLeft, TopLeft,
                new Vector2(18f, -114f), new Vector2(width - 36f, 114f), CozyUiTheme.CardCream, false, false);
            _graduationStatsText = CozyHudWidgets.Label((RectTransform)statsBox.transform, "StatsText", "",
                TopLeft, TopLeft, new Vector2(14f, -8f), new Vector2(width - 64f, 98f), 12, CozyUiTheme.InkText,
                TextAnchor.MiddleLeft, true, _iconSet, wrap: true);

            _enterEndlessBtn = MakeMiniButton(_graduationCard, "EnterEndlessBtn", "继续游玩无尽沙盒", 18f, 244f, 228f, 42f,
                () => _town.EnterEndlessSandbox(), CozyUiTheme.PositiveGreen);
            var endlessLbl = _enterEndlessBtn.GetComponentInChildren<Text>();
            if (endlessLbl != null)
            {
                endlessLbl.color = CozyUiTheme.HeaderText;
                endlessLbl.fontSize = 14;
            }

            _replayFromCardBtn = MakeMiniButton(_graduationCard, "ReplayFireworksBtn", "再看一次烟花！", 258f, 244f, 172f, 42f,
                () =>
                {
                    SetGraduationCardOpen(false);
                    _town.ReplayFireworksCelebration();
                }, CozyUiTheme.HighlightHoney);

            JournalUi.Bookmark(_graduationCard, "art_cup");
            _graduationCard.gameObject.SetActive(false);
            _graduationScrim.gameObject.SetActive(false);
        }

        private void BuildSandboxConsole()
        {
            const float width = 316f;
            const float height = 314f;
            Image panel = CozyHudWidgets.Panel(_root, "S9_SandboxConsole", TopLeft, TopLeft,
                new Vector2(16f, -110f), new Vector2(width, height), CozyUiTheme.PanelCream, true, true);
            _sandboxConsole = (RectTransform)panel.transform;
            _baseHud.RegisterExternalBlocker(_sandboxConsole);

            Image header = CozyHudWidgets.Card(_sandboxConsole, "Header", TopLeft, TopLeft,
                new Vector2(6f, -6f), new Vector2(width - 12f, 32f), CozyUiTheme.HeaderCocoa, false, false);
            CozyHudWidgets.Label((RectTransform)header.transform, "Title", "Test_S9 Pack3 & 奇观测试台",
                TopLeft, TopLeft, new Vector2(10f, 0f), new Vector2(width - 52f, 32f), 13, CozyUiTheme.HeaderText,
                TextAnchor.MiddleLeft, true, _iconSet);
            CozyHudWidgets.CircleIconButton((RectTransform)header.transform, "Close",
                CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Close),
                TopLeft, TopLeft, new Vector2(width - 38f, -3f), 26f, () => SetSandboxConsoleOpen(false), _iconSet, CozyUiTheme.PanelCream);

            _sandboxStatusText = CozyHudWidgets.Label(_sandboxConsole, "Status", "",
                TopLeft, TopLeft, new Vector2(10f, -42f), new Vector2(width - 20f, 38f), 11, CozyUiTheme.SubtleText,
                TextAnchor.UpperLeft, false, _iconSet, wrap: true);

            float y = 84f;
            CozyHudWidgets.Label(_sandboxConsole, "LblP3", "Pack3 高级建筑与温泉", TopLeft, TopLeft, new Vector2(10f, -y), new Vector2(180f, 18f), 12, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleLeft, true, _iconSet);
            y += 20f;
            MakeMiniButton(_sandboxConsole, "BtnMat", "补 4★~5★ 建材", 10f, y, 96f, 26f, () => _town.GrantS9MaterialsForDebug(), CozyUiTheme.HighlightHoney);
            MakeMiniButton(_sandboxConsole, "BtnOnsen", "团子泡温泉", 110f, y, 94f, 26f, () => _town.SendTuanzisToOnsenForShowcase(4), CozyUiTheme.CardCream);
            MakeMiniButton(_sandboxConsole, "BtnZone4", "解锁片区 4", 208f, y, 98f, 26f, () =>
            {
                _town.Economy.TrySetStarLevelAtLeast(4, out _);
                _town.GridBuilding.SetUnlockedZoneTier(_town.GridBuilding.MaxTier);
                Refresh();
            }, CozyUiTheme.CardCream);

            y += 34f;
            CozyHudWidgets.Label(_sandboxConsole, "LblW", "奇观 3 阶段建造 & 庆典", TopLeft, TopLeft, new Vector2(10f, -y), new Vector2(180f, 18f), 12, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleLeft, true, _iconSet);
            y += 20f;
            MakeMiniButton(_sandboxConsole, "BtnAdv", "推进奇观阶段", 10f, y, 96f, 26f, () => _town.AdvanceWonderStage(bypassCost: false), CozyUiTheme.HighlightHoney);
            MakeMiniButton(_sandboxConsole, "BtnWPanel", "奇观面板", 110f, y, 94f, 26f, () => SetWonderPanelOpen(!IsWonderPanelOpen), CozyUiTheme.CardCream);
            MakeMiniButton(_sandboxConsole, "BtnFw", "触发烟花庆典", 208f, y, 98f, 26f, () => _town.Wonder?.StartFireworksCelebration(isFirstGraduation: true), CozyUiTheme.FromHex("#F5A6B8"));

            y += 32f;
            MakeMiniButton(_sandboxConsole, "BtnCard", "打开毕业贺卡", 10f, y, 96f, 26f, () => SetGraduationCardOpen(true), CozyUiTheme.CardCream);
            MakeMiniButton(_sandboxConsole, "BtnEndl", "进入无尽沙盒", 110f, y, 94f, 26f, () => _town.EnterEndlessSandbox(), CozyUiTheme.PositiveGreen);
            MakeMiniButton(_sandboxConsole, "BtnNight", "切浪漫夜景", 208f, y, 98f, 26f, () => _town.WorldLoop?.SetTimeOfDay(0.80f), CozyUiTheme.CardCream);

            y += 36f;
            MakeMiniButton(_sandboxConsole, "BtnProbe", "运行 S9 全项自检探针", 10f, y, width - 20f, 32f, () =>
            {
                if (_town is S9WonderSandboxController sb) sb.RunS9Probe(out _);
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
            if (!_built || _town == null || _town.Wonder == null) return;
            var wonder = _town.Wonder;
            var econ = _town.Economy;

            if (_wonderPillText != null) _wonderPillText.text = $"奇观 {wonder.HighestWonderStage}/3";

            if (_fireworksReplayBtn != null)
            {
                _fireworksReplayBtn.interactable = wonder.IsWonderComplete || wonder.HasGraduated || wonder.IsEndlessSandbox;
            }

            if (_celebrationBanner != null)
            {
                _celebrationBanner.gameObject.SetActive(wonder.IsCelebrationActive);
                if (wonder.IsCelebrationActive && _celebrationBannerText != null)
                {
                    _celebrationBannerText.text = wonder.IsEndlessSandbox
                        ? $"★ 无尽沙盒烟花庆典绽放中！（剩余 {Mathf.CeilToInt(wonder.CelebrationTimeRemaining)}s）"
                        : $"★ 5★ 梦想团团镇竣工！全镇烟花庆典绽放中（{Mathf.CeilToInt(wonder.CelebrationTimeRemaining)}s）";
                }
            }

            if (_wonderPanel != null && _wonderPanel.gameObject.activeSelf)
            {
                var selected = wonder.SelectedWonder;
                _nextWonder.gameObject.SetActive(wonder.HasMultipleWonders);
                _wonderStageTitle.text = selected == null ? "尚未奠基" :
                    $"{selected.DisplayName} ({selected.PrimaryCell.x}, {selected.PrimaryCell.y})  {WonderAndCelebrationController.GetStageTitle(wonder.WonderStage)}";
                float ratio = Mathf.Clamp01(wonder.WonderStage / 3f);
                ((RectTransform)_wonderProgressFill.transform).sizeDelta = new Vector2(376f * ratio, 12f);

                if (!wonder.IsWonderPlaced)
                {
                    _wonderStageDetail.text = "4★ 可建造多座奇观，同款不限数量";
                    _wonderCostText.text = "在「建筑 → 5★奇观」查看各自的地基费用。";
                    _advanceStageBtn.interactable = false;
                    _advanceStageLabel.text = "尚未奠基";
                }
                else if (wonder.WonderStage < 3)
                {
                    var nextCost = WonderAndCelebrationController.GetNextStageCost(wonder.WonderStage);
                    bool canAdv = wonder.CanAdvanceWonderStage(out string reason);
                    _wonderStageDetail.text = wonder.WonderStage == 1
                        ? "下一阶段：建造主体"
                        : "下一阶段：完成装饰并开幕";
                    _wonderStageDetail.text += "\n双击面板可投入下方建材，推进一个阶段";
                    _wonderCostText.text = $"阶段 {wonder.WonderStage + 1}/3 需求：{ResourceInventory.FormatCosts(nextCost)}" +
                                           (canAdv || string.IsNullOrEmpty(reason) ? string.Empty : $"\n{reason}");
                    _advanceStageBtn.interactable = canAdv;
                    _advanceStageLabel.text = $"推进至阶段 {wonder.WonderStage + 1}/3";
                }
                else
                {
                    _wonderStageDetail.text = wonder.IsEndlessSandbox ? "无尽沙盒模式" : "奇观已竣工";
                    _wonderCostText.text = $"全镇烟花庆典：{wonder.CelebrationCount} 次";
                    _advanceStageBtn.interactable = !wonder.IsEndlessSandbox;
                    _advanceStageLabel.text = wonder.IsEndlessSandbox ? "无尽沙盒模式 ★" : "打开 5★ 毕业贺卡";
                }
                _panelFireworksBtn.interactable = wonder.IsWonderComplete || wonder.HasGraduated;
            }

            if (_graduationCard != null && _graduationCard.gameObject.activeSelf && _graduationStatsText != null && econ != null)
            {
                _graduationStatsText.text =
                    $"• 当前小镇星级：{econ.CurrentStarLevel}★ 梦想团团镇\n" +
                    $"• 居民团子总数：{econ.CurrentPopulation} / {econ.PopulationCapacity} 只\n" +
                    $"• 城镇建筑总数：{_town.GridBuilding.BuildingCount} 座（片区 {_town.GridBuilding.UnlockedTier}/{_town.GridBuilding.MaxTier} 已解锁）\n" +
                    $"• 累计烟花庆典：{wonder.CelebrationCount} 次 · 状态：{(wonder.IsEndlessSandbox ? "无尽沙盒" : "等待开启无尽沙盒")}";
            }

            if (_sandboxStatusText != null && econ != null)
            {
                _sandboxStatusText.text =
                    $"星级:{econ.CurrentStarLevel}★  片区:{_town.GridBuilding.UnlockedTier}/{_town.GridBuilding.MaxTier}  奇观:{wonder.WonderStage}/3  无尽:{(wonder.IsEndlessSandbox ? "开" : "关")}\n" +
                    $"彩玻:{econ.GetAmount(TownResourceType.StainedGlass)}  构件:{econ.GetAmount(TownResourceType.FineComponent)}  烟花:{econ.GetAmount(TownResourceType.FireworkPack)}  蛋糕:{econ.GetAmount(TownResourceType.CreamCake)}";
            }
        }

        private void BindEvents()
        {
            EventBus.Subscribe<WonderStageAdvancedEvent>(OnWonderStageAdvanced);
            EventBus.Subscribe<FireworksCelebrationStartedEvent>(OnCelebrationStarted);
            EventBus.Subscribe<FireworksCelebrationEndedEvent>(OnCelebrationEnded);
            EventBus.Subscribe<EndlessSandboxEnteredEvent>(OnEndlessEntered);
            EventBus.Subscribe<GameRestoredEvent>(OnGameRestored);
        }

        private void UnbindEvents()
        {
            EventBus.Unsubscribe<WonderStageAdvancedEvent>(OnWonderStageAdvanced);
            EventBus.Unsubscribe<FireworksCelebrationStartedEvent>(OnCelebrationStarted);
            EventBus.Unsubscribe<FireworksCelebrationEndedEvent>(OnCelebrationEnded);
            EventBus.Unsubscribe<EndlessSandboxEnteredEvent>(OnEndlessEntered);
            EventBus.Unsubscribe<GameRestoredEvent>(OnGameRestored);
        }

        private void OnWonderStageAdvanced(WonderStageAdvancedEvent _) => Refresh();
        private void OnCelebrationStarted(FireworksCelebrationStartedEvent _) => Refresh();
        private void OnEndlessEntered(EndlessSandboxEnteredEvent _) => Refresh();
        private void OnGameRestored(GameRestoredEvent _)
        {
            if (_town != null && _town.Wonder != null && !_town.Wonder.IsCelebrationActive)
                SetGraduationCardOpen(false);
            Refresh();
        }

        private void OnCelebrationEnded(FireworksCelebrationEndedEvent evt)
        {
            if (evt.ShowGraduationCard && !evt.EndlessSandboxActive)
            {
                SetGraduationCardOpen(true);
            }
            Refresh();
        }
    }
}
