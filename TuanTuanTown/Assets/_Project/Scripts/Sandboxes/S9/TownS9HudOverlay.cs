using System;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.Sandbox.S7;
using TuanTuanTown.UIAudioPolish;
using TuanTuanTown.WorldLoop;
using UnityEngine;
using UnityEngine.UI;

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

        private RectTransform _wonderPanel;
        private Text _wonderStageTitle;
        private Text _wonderStageDetail;
        private Text _wonderCostText;
        private Image _wonderProgressFill;
        private Button _advanceStageBtn;
        private Text _advanceStageLabel;
        private Button _panelFireworksBtn;

        private RectTransform _celebrationBanner;
        private Text _celebrationBannerText;
        private Button _skipCelebrationBtn;

        private RectTransform _graduationCard;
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
            _iconSet = iconSet;
            _root = baseHud.RootRect;

            BuildWonderStatusPill();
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
            _wonderPanel.gameObject.SetActive(open);
            if (open) _wonderPanel.SetAsLastSibling();
            Refresh();
        }

        public void SetGraduationCardOpen(bool open)
        {
            if (_graduationCard == null) return;
            _graduationCard.gameObject.SetActive(open);
            if (open) _graduationCard.SetAsLastSibling();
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
            // Clean floating pill tucked directly to the right of S8_WorldStatusPill (x = 442, y = -66)
            Image panel = CozyHudWidgets.Panel(_root, "S9_WonderStatusPill", TopLeft, TopLeft,
                new Vector2(442f, -66f), new Vector2(286f, 38f), CozyUiTheme.PanelCream, true, true);
            _wonderStatusPill = (RectTransform)panel.transform;
            _baseHud.RegisterExternalBlocker(_wonderStatusPill);

            _wonderPillText = CozyHudWidgets.Label(_wonderStatusPill, "WonderPillText", "奇观摩天轮 0/3",
                TopLeft, TopLeft, new Vector2(12f, 0f), new Vector2(142f, 38f), 12, CozyUiTheme.InkText,
                TextAnchor.MiddleLeft, true, _iconSet);

            _wonderPanelToggle = MakeMiniButton(_wonderStatusPill, "WonderBtn", "奇观", 158f, 6f, 56f, 26f,
                () => SetWonderPanelOpen(!IsWonderPanelOpen), CozyUiTheme.HighlightHoney);
            _fireworksReplayBtn = MakeMiniButton(_wonderStatusPill, "FireworksBtn", "烟花", 218f, 6f, 56f, 26f,
                () => _town.ReplayFireworksCelebration(), CozyUiTheme.FromHex("#F5A6B8"));
        }

        private void BuildWonderConstructionPanel()
        {
            const float width = 376f;
            const float height = 312f;
            Image panel = CozyHudWidgets.Panel(_root, "S9_WonderPanel", TopRight, TopRight,
                new Vector2(-16f, -110f), new Vector2(width, height), CozyUiTheme.PanelCream, true, true);
            _wonderPanel = (RectTransform)panel.transform;
            _baseHud.RegisterExternalBlocker(_wonderPanel);

            Image header = CozyHudWidgets.Card(_wonderPanel, "Header", TopLeft, TopLeft,
                new Vector2(6f, -6f), new Vector2(width - 12f, 34f), CozyUiTheme.HeaderCocoa, false, false);
            CozyHudWidgets.Label((RectTransform)header.transform, "Title", "5★ 终局奇观 · 梦想摩天轮 & 庆典钟楼",
                TopLeft, TopLeft, new Vector2(12f, 0f), new Vector2(width - 56f, 34f), 14, CozyUiTheme.HeaderText,
                TextAnchor.MiddleLeft, true, _iconSet);
            CozyHudWidgets.CircleIconButton((RectTransform)header.transform, "Close",
                CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Close),
                TopLeft, TopLeft, new Vector2(width - 42f, -3f), 28f, () => SetWonderPanelOpen(false), _iconSet, CozyUiTheme.PanelCream);

            _wonderStageTitle = CozyHudWidgets.Label(_wonderPanel, "StageTitle", "",
                TopLeft, TopLeft, new Vector2(14f, -48f), new Vector2(width - 28f, 24f), 14, CozyUiTheme.HeaderCocoa,
                TextAnchor.MiddleLeft, true, _iconSet);

            // 3-Stage Progress Bar
            Image track = CozyHudWidgets.Card(_wonderPanel, "ProgressTrack", TopLeft, TopLeft,
                new Vector2(14f, -78f), new Vector2(width - 28f, 14f), CozyUiTheme.CardCream, false, false);
            _wonderProgressFill = CozyHudWidgets.Card((RectTransform)track.transform, "ProgressFill", TopLeft, TopLeft,
                Vector2.zero, new Vector2(0f, 14f), CozyUiTheme.HighlightHoney, false, false);

            _wonderStageDetail = CozyHudWidgets.Label(_wonderPanel, "StageDetail", "",
                TopLeft, TopLeft, new Vector2(14f, -100f), new Vector2(width - 28f, 52f), 12, CozyUiTheme.InkText,
                TextAnchor.UpperLeft, false, _iconSet, wrap: true);

            Image costCard = CozyHudWidgets.Card(_wonderPanel, "CostCard", TopLeft, TopLeft,
                new Vector2(14f, -158f), new Vector2(width - 28f, 64f), CozyUiTheme.CardCream, false, false);
            _wonderCostText = CozyHudWidgets.Label((RectTransform)costCard.transform, "CostText", "",
                TopLeft, TopLeft, new Vector2(10f, -6f), new Vector2(width - 48f, 52f), 12, CozyUiTheme.InkText,
                TextAnchor.UpperLeft, true, _iconSet, wrap: true);

            _advanceStageBtn = MakeMiniButton(_wonderPanel, "AdvanceStageBtn", "投入建材推进阶段", 14f, 232f, width - 28f, 34f,
                () =>
                {
                    if (_town.Wonder != null && _town.Wonder.IsWonderComplete && !_town.Wonder.IsEndlessSandbox)
                        SetGraduationCardOpen(true);
                    else
                        _town.AdvanceWonderStage(bypassCost: false);
                }, CozyUiTheme.HighlightHoney);
            _advanceStageLabel = _advanceStageBtn.GetComponentInChildren<Text>();

            _panelFireworksBtn = MakeMiniButton(_wonderPanel, "ReplayFireworksBtn", "重放全镇烟花庆典", 14f, 272f, width - 28f, 30f,
                () => _town.ReplayFireworksCelebration(), CozyUiTheme.FromHex("#F5A6B8"));

            _wonderPanel.gameObject.SetActive(false);
        }

        private void BuildCelebrationBanner()
        {
            Image banner = CozyHudWidgets.Panel(_root, "S9_CelebrationBanner", TopCenter, TopCenter,
                new Vector2(0f, -116f), new Vector2(480f, 56f), CozyUiTheme.FromHex("#FFF4D8", 0.98f), true, true);
            _celebrationBanner = (RectTransform)banner.transform;
            _baseHud.RegisterExternalBlocker(_celebrationBanner);

            _celebrationBannerText = CozyHudWidgets.Label(_celebrationBanner, "BannerText",
                "★ 5★ 梦想团团镇竣工！全镇盛大烟花庆典正在绽放~",
                TopLeft, TopLeft, new Vector2(14f, 0f), new Vector2(336f, 56f), 14, CozyUiTheme.HeaderCocoa,
                TextAnchor.MiddleLeft, true, _iconSet, wrap: true);

            _skipCelebrationBtn = MakeMiniButton(_celebrationBanner, "FinishShowBtn", "领取毕业贺卡", 354f, 12f, 114f, 32f,
                () => _town.FinishCelebrationAndShowCard(), CozyUiTheme.HighlightHoney);
            _celebrationBanner.gameObject.SetActive(false);
        }

        private void BuildGraduationCard()
        {
            const float width = 468f;
            const float height = 318f;
            Image card = CozyHudWidgets.Panel(_root, "S9_GraduationCard", Center, Center,
                Vector2.zero, new Vector2(width, height), CozyUiTheme.FromHex("#FFF8E8", 0.99f), true, true);
            _graduationCard = (RectTransform)card.transform;
            _baseHud.RegisterExternalBlocker(_graduationCard);

            Image header = CozyHudWidgets.Card(_graduationCard, "Header", TopLeft, TopLeft,
                new Vector2(8f, -8f), new Vector2(width - 16f, 44f), CozyUiTheme.HeaderCocoa, false, false);
            CozyHudWidgets.Label((RectTransform)header.transform, "Title", "★★★★★ 恭喜达成 · 五星梦想团团镇毕业贺卡！",
                TopLeft, TopLeft, new Vector2(12f, 0f), new Vector2(width - 40f, 44f), 16, CozyUiTheme.FromHex("#FFE89A"),
                TextAnchor.MiddleCenter, true, _iconSet);

            CozyHudWidgets.Label(_graduationCard, "Wish",
                "「团团梦想摩天轮 & 庆典钟楼」在璀璨烟花与欢呼声中圆满落成！\n每一只圆滚滚的长草颜团子都感谢镇长的悉心照料（与温柔抓扔）~",
                TopLeft, TopLeft, new Vector2(20f, -64f), new Vector2(width - 40f, 56f), 13, CozyUiTheme.HeaderCocoa,
                TextAnchor.MiddleCenter, true, _iconSet, wrap: true);

            Image statsBox = CozyHudWidgets.Card(_graduationCard, "StatsBox", TopLeft, TopLeft,
                new Vector2(20f, -128f), new Vector2(width - 40f, 110f), CozyUiTheme.CardCream, false, false);
            _graduationStatsText = CozyHudWidgets.Label((RectTransform)statsBox.transform, "StatsText", "",
                TopLeft, TopLeft, new Vector2(14f, -10f), new Vector2(width - 68f, 92f), 13, CozyUiTheme.InkText,
                TextAnchor.MiddleLeft, true, _iconSet, wrap: true);

            _enterEndlessBtn = MakeMiniButton(_graduationCard, "EnterEndlessBtn", "继续游玩无尽沙盒", 20f, 254f, 240f, 44f,
                () => _town.EnterEndlessSandbox(), CozyUiTheme.PositiveGreen);
            var endlessLbl = _enterEndlessBtn.GetComponentInChildren<Text>();
            if (endlessLbl != null)
            {
                endlessLbl.color = CozyUiTheme.HeaderText;
                endlessLbl.fontSize = 15;
            }

            _replayFromCardBtn = MakeMiniButton(_graduationCard, "ReplayFireworksBtn", "再看一次烟花！", 272f, 254f, 176f, 44f,
                () =>
                {
                    SetGraduationCardOpen(false);
                    _town.ReplayFireworksCelebration();
                }, CozyUiTheme.HighlightHoney);

            _graduationCard.gameObject.SetActive(false);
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
            CozyHudWidgets.Label((RectTransform)header.transform, "Title", "Test_S9 Pack3 & 摩天轮奇观测试台",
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
            CozyHudWidgets.Label(_sandboxConsole, "LblW", "摩天轮 3 阶段建造 & 庆典", TopLeft, TopLeft, new Vector2(10f, -y), new Vector2(180f, 18f), 12, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleLeft, true, _iconSet);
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

            if (_wonderPillText != null)
            {
                if (wonder.IsEndlessSandbox)
                    _wonderPillText.text = "5★ 无尽沙盒 · 奇观运行";
                else if (wonder.IsWonderComplete)
                    _wonderPillText.text = "5★ 梦想摩天轮 3/3";
                else
                    _wonderPillText.text = $"摩天轮奇观 {wonder.WonderStage}/3";
            }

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
                _wonderStageTitle.text = WonderAndCelebrationController.GetStageTitle(wonder.WonderStage);
                float ratio = Mathf.Clamp01(wonder.WonderStage / 3f);
                ((RectTransform)_wonderProgressFill.transform).sizeDelta = new Vector2(348f * ratio, 14f);

                if (!wonder.IsWonderPlaced)
                {
                    _wonderStageDetail.text = "达到 4★ 后，在底部建造栏「4★+」中选择「梦想摩天轮」奠基即可开启 3 阶段奇观建造！";
                    _wonderCostText.text = "地基费用：木板×20 石砖×20 彩绘玻璃×6 精致构件×6 金币×150";
                    _advanceStageBtn.interactable = false;
                    _advanceStageLabel.text = "请先放置奇观地基";
                }
                else if (wonder.WonderStage < 3)
                {
                    var nextCost = WonderAndCelebrationController.GetNextStageCost(wonder.WonderStage);
                    bool canAdv = wonder.CanAdvanceWonderStage(out string reason);
                    _wonderStageDetail.text = wonder.WonderStage == 1
                        ? "投入高阶建材搭起双塔支架、庆典钟楼与巨型轮框（阶段 2/3）！"
                        : "投入彩绘玻璃、精致构件与庆典烟花包完成彩灯座舱竣工，盛启 5★ 烟花庆典！";
                    _wonderCostText.text = $"阶段 {wonder.WonderStage + 1}/3 需求：{ResourceInventory.FormatCosts(nextCost)}" +
                                           (canAdv ? "\n状态：建材已齐备，可立即推进！" : $"\n提示：{reason}");
                    _advanceStageBtn.interactable = canAdv;
                    _advanceStageLabel.text = $"投入建材 · 推进至阶段 {wonder.WonderStage + 1}/3";
                }
                else
                {
                    _wonderStageDetail.text = wonder.IsEndlessSandbox
                        ? "梦想摩天轮与庆典钟楼正在闪耀旋转！无尽沙盒已开启，可随时重放全镇烟花庆典。"
                        : "梦想摩天轮已圆满竣工！随时重放全镇烟花庆典或打开毕业贺卡进入无尽沙盒~";
                    _wonderCostText.text = $"累计举办烟花庆典：{wonder.CelebrationCount} 次 · 转轮角度：{wonder.WheelAngleDegrees:0}°";
                    _advanceStageBtn.interactable = !wonder.IsEndlessSandbox;
                    _advanceStageLabel.text = wonder.IsEndlessSandbox ? "无尽沙盒模式运行中 ★" : "打开 5★ 毕业贺卡 / 无尽沙盒";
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
