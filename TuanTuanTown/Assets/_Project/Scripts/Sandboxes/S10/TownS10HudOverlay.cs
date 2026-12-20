using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.Sandbox.S7;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;
using UnityEngine.UI;

namespace TuanTuanTown.Sandbox.S10
{
    /// <summary>
    /// Cozy S10 Release HUD Overlay:
    /// * Coordinates the journal HUD and its menus with the simulation.
    /// * Hosts TuanziCustomizePanel, EncyclopediaAchievementPanel, AchievementToastBanner, TownTutorialController, and PauseSettingsModal.
    /// * Every visible rect registers with TownS7Hud.RegisterExternalBlocker so PointerOverUIChecker prevents click-through cleanly.
    /// </summary>
    public sealed partial class TownS10HudOverlay : MonoBehaviour
    {
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopRight = new Vector2(1f, 1f);
        private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);

        private TownReleaseController _town;
        private TownS7Hud _baseHud;
        private CozyUiIconSetSO _iconSet;
        private RectTransform _root;

        private RectTransform _actionPill;


        private RectTransform _firstPersonHud;
        private Text _fpTitleLabel;
        private Text _fpStatusLabel;
        private float _fpStatusRefreshTimer;
        private readonly Dictionary<GameObject, bool> _preFirstPersonChildStates = new Dictionary<GameObject, bool>();
        private bool _firstPersonHudActive;

        private TuanziCustomizePanel _customizePanel;
        private EncyclopediaAchievementPanel _encyclopediaPanel;
        private AchievementToastBanner _achievementToast;
        private TownTutorialController _tutorialController;
        private PauseSettingsModal _pauseModal;
        private Image _fadeOverlay;
        private float _fadeAlpha = 1f;
        private bool _fadingOut;
        private Action _onFadeOutComplete;
        private bool _built;

        public RectTransform ActionPill => _actionPill;
        public RectTransform FirstPersonHud => _firstPersonHud;
        public bool IsFirstPersonHudVisible => _firstPersonHud != null && _firstPersonHud.gameObject.activeInHierarchy;
        public TuanziCustomizePanel CustomizePanel => _customizePanel;
        public EncyclopediaAchievementPanel EncyclopediaPanel => _encyclopediaPanel;
        public AchievementToastBanner AchievementToast => _achievementToast;
        public TownTutorialController TutorialController => _tutorialController;
        public PauseSettingsModal PauseModal => _pauseModal;
        public bool IsTypingInInputField => _customizePanel != null && _customizePanel.IsTypingName;
        public bool IsFadingOut => _fadingOut;

        public void Build(TownReleaseController town, TownS7Hud baseHud, CozyUiIconSetSO iconSet)
        {
            if (_built || town == null || baseHud == null || baseHud.RootRect == null) return;
            _built = true;
            _town = town;
            _baseHud = baseHud;
            _iconSet = iconSet;
            _root = baseHud.RootRect;

            BuildJournal();

            _customizePanel = gameObject.AddComponent<TuanziCustomizePanel>();
            _customizePanel.Build(_town, _root, _iconSet, _baseHud.RegisterExternalBlocker);

            // Keep newly shown achievement toasts below the encyclopedia scrim.
            RectTransform toastLayer = CozyHudWidgets.CreateStretched(_root, "S10_AchievementToastLayer");
            _achievementToast = gameObject.AddComponent<AchievementToastBanner>();
            _achievementToast.Build(toastLayer, _iconSet);

            _encyclopediaPanel = gameObject.AddComponent<EncyclopediaAchievementPanel>();
            var thumbnails = new Dictionary<string, Sprite>();
            foreach (var def in _town.GridBuilding.Catalog.buildings)
                if (def != null && !string.IsNullOrEmpty(def.buildingId)) thumbnails[def.buildingId] = def.thumbnail;
            _encyclopediaPanel.BuildingArt = id => thumbnails.TryGetValue(id, out var sprite) ? sprite : null;
            _encyclopediaPanel.Build(_root, _town.Progression, _iconSet, _baseHud.RegisterExternalBlocker);

            _tutorialController = gameObject.AddComponent<TownTutorialController>();
            _tutorialController.Build(_root, _town.Progression, _iconSet, _baseHud.RegisterExternalBlocker, _town.HasPlayerMovedCameraForTutorial);

            _pauseModal = gameObject.AddComponent<PauseSettingsModal>();
            _pauseModal.Build(
                _root,
                _town.AudioController,
                _iconSet,
                isInGame: true,
                registerBlocker: _baseHud.RegisterExternalBlocker,
                onOpenSaves: () => _baseHud.SetPanelOpen(TownS7Hud.Panel.Saves, true),
                onReturnMainMenu: _town.ReturnToMainMenu,
                onQuitGame: _town.QuitGame,
                onRestartTutorial: () => _town.Progression?.RestartTutorial(),
                getAutoSaveStatus: _town.GetAutoSaveStatusText,
                onOpenLoadSaves: () => _baseHud.SetPanelOpen(TownS7Hud.Panel.Load, true));

            // Wire top-right Gear icon in TownS7Hud to open our full S10 Pause & Settings modal!
            _baseHud.OnGearClickedOverride = () =>
            {
                CloseNonModalS10Panels();
                _pauseModal.Toggle();
            };

            BuildFirstPersonHud();

            // Fullscreen smooth transition fade (unscaled)
            RectTransform fadeRect = CozyHudWidgets.CreateStretched(_root, "S10_ScreenFade");
            _fadeOverlay = fadeRect.gameObject.AddComponent<Image>();
            _fadeOverlay.color = new Color(0.98f, 0.95f, 0.89f, _fadeAlpha);
            _fadeOverlay.raycastTarget = false;

            EventBus.Subscribe<CameraFollowStartedEvent>(OnCameraFollowStarted);
            EventBus.Subscribe<CameraFirstPersonChangedEvent>(OnCameraFirstPersonChanged);
            if (_baseHud != null) _baseHud.PanelOpened += OnBaseHudPanelOpened;
            if (_town.Progression != null) _town.Progression.ProgressionChanged += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<CameraFollowStartedEvent>(OnCameraFollowStarted);
            EventBus.Unsubscribe<CameraFirstPersonChangedEvent>(OnCameraFirstPersonChanged);
            if (_baseHud != null) _baseHud.PanelOpened -= OnBaseHudPanelOpened;
            if (_town != null && _town.Progression != null) _town.Progression.ProgressionChanged -= Refresh;
        }

        private void OnBaseHudPanelOpened(TownS7Hud.Panel panel)
        {
            CloseJournalMenu();
            if (panel == TownS7Hud.Panel.Inspector)
            {
                _customizePanel?.SetOpen(false);
            }
            else
            {
                _encyclopediaPanel?.SetOpen(false);
            }
            Refresh();
        }

        private void Update()
        {
            if (!_built) return;
            float dt = Time.unscaledDeltaTime;
            TickJournal(dt);
            if (_fadeOverlay != null)
            {
                if (_fadingOut)
                {
                    _fadeAlpha = Mathf.MoveTowards(_fadeAlpha, 1f, dt / 0.25f);
                    _fadeOverlay.color = new Color(0.98f, 0.95f, 0.89f, _fadeAlpha);
                    if (_fadeAlpha >= 0.99f && _onFadeOutComplete != null)
                    {
                        var cb = _onFadeOutComplete;
                        _onFadeOutComplete = null;
                        cb.Invoke();
                    }
                }
                else if (_fadeAlpha > 0f)
                {
                    _fadeAlpha = Mathf.MoveTowards(_fadeAlpha, 0f, dt / 0.30f);
                    _fadeOverlay.color = new Color(0.98f, 0.95f, 0.89f, _fadeAlpha);
                }
            }

            if (_firstPersonHudActive)
            {
                _fpStatusRefreshTimer -= dt;
                if (_fpStatusRefreshTimer <= 0f)
                {
                    _fpStatusRefreshTimer = 0.22f;
                    RefreshFirstPersonHudText();
                }
            }
        }

        public void ClearFadeImmediate()
        {
            _fadeAlpha = 0f;
            _fadingOut = false;
            if (_fadeOverlay != null) _fadeOverlay.color = new Color(0.98f, 0.95f, 0.89f, 0f);
        }

        public void FadeOutAndRun(Action onComplete)
        {
            _fadingOut = true;
            _onFadeOutComplete = onComplete;
            if (_fadeOverlay != null)
            {
                _fadeOverlay.raycastTarget = true;
                _fadeOverlay.transform.SetAsLastSibling();
            }
        }

        public void CloseNonModalS10Panels()
        {
            CloseJournalMenu();
            _customizePanel?.SetOpen(false);
            _encyclopediaPanel?.SetOpen(false);
            _town?.WorldHud?.SetTechPanelOpen(false);
            _town?.WonderHud?.SetWonderPanelOpen(false);
            Refresh();
        }

        public void Refresh()
        {
            if (!_built) return;
            RefreshJournal();
            _customizePanel?.Refresh();
            _encyclopediaPanel?.Refresh();
            _tutorialController?.Refresh();
            if (_firstPersonHudActive) RefreshFirstPersonHudText();
        }

        private void OnCameraFollowStarted(CameraFollowStartedEvent evt)
        {
            if (!_built || evt.Target == null || evt.Target.FollowTransform == null) return;
            if (_firstPersonHudActive) return;
            var tuanzi = evt.Target.FollowTransform.GetComponent<TuanziAIController>();
            if (tuanzi != null && !tuanzi.IsTemporaryVisitor && (_town.PhotoMode == null || !_town.PhotoMode.IsPhotoModeActive))
            {
                _baseHud?.SetPanelOpen(TownS7Hud.Panel.Inspector, false);
                _encyclopediaPanel?.SetOpen(false);
                _customizePanel?.OpenForTuanzi(tuanzi, followInCamera: false);
                Refresh();
            }
        }

        private void BuildFirstPersonHud()
        {
            const float width = 608f;
            const float height = 62f;
            Image bar = CozyHudWidgets.Panel(_root, "S10_FirstPersonHud", BottomCenter, BottomCenter,
                new Vector2(0f, 12f), new Vector2(width, height), CozyUiTheme.PanelCream, true, true);
            _firstPersonHud = bar.rectTransform;
            _firstPersonHud.pivot = BottomCenter;
            _baseHud.RegisterExternalBlocker(_firstPersonHud);

            _fpTitleLabel = CozyHudWidgets.Label(_firstPersonHud, "FpTitle", "正在以「团子」第一视角观看（纯观赏 · 右键可环顾）",
                TopLeft, TopLeft, new Vector2(10f, -5f), new Vector2(width - 20f, 22f), 12,
                CozyUiTheme.HeaderCocoa, TextAnchor.MiddleCenter, true, _iconSet);

            _fpStatusLabel = CozyHudWidgets.Label(_firstPersonHud, "FpStatus", "当前状态：正在小镇漫步",
                TopLeft, TopLeft, new Vector2(12f, -31f), new Vector2(282f, 24f), 11,
                CozyUiTheme.InkText, TextAnchor.MiddleLeft, true, _iconSet);

            MakeFpPillBtn("FpPrevBtn", "‹ 上一只", 298f, 70f, CozyUiTheme.CardCream, CozyUiTheme.InkText,
                () => _town.CycleFirstPersonTuanzi(-1));
            MakeFpPillBtn("FpNextBtn", "下一只 ›", 373f, 70f, CozyUiTheme.CardCream, CozyUiTheme.InkText,
                () => _town.CycleFirstPersonTuanzi(1));
            MakeFpPillBtn("FpThirdBtn", "第三视角", 448f, 72f, CozyUiTheme.PositiveGreen, CozyUiTheme.HeaderText,
                () => _town.ExitFirstPersonObservation(toThirdPerson: true));
            MakeFpPillBtn("FpExitBtn", "退出 (Esc)", 525f, 73f, CozyUiTheme.HighlightHoney, CozyUiTheme.InkText,
                () => _town.ExitFirstPersonObservation(toThirdPerson: false));

            _firstPersonHud.gameObject.SetActive(false);
        }

        private Button MakeFpPillBtn(string name, string label, float x, float width, Color tint, Color textColor, Action onClick)
        {
            Button btn = CozyHudWidgets.IconPillButton(_firstPersonHud, name, label, null, TopLeft, TopLeft,
                new Vector2(x, -32f), new Vector2(width, 24f), onClick, _iconSet, 10, tint);
            Text txt = btn.GetComponentInChildren<Text>();
            if (txt != null) txt.color = textColor;
            return btn;
        }

        private void OnCameraFirstPersonChanged(CameraFirstPersonChangedEvent evt)
        {
            if (!_built || _root == null || _firstPersonHud == null) return;

            if (evt.Active)
            {
                if (!_firstPersonHudActive)
                {
                    CloseNonModalS10Panels();
                    _baseHud?.CloseAllLeftDrawers();
                    _preFirstPersonChildStates.Clear();

                    for (int i = 0; i < _root.childCount; i++)
                    {
                        GameObject child = _root.GetChild(i).gameObject;
                        if (child == _firstPersonHud.gameObject) continue;
                        if (_fadeOverlay != null && child == _fadeOverlay.gameObject) continue;
                        if (_pauseModal != null && _pauseModal.ScrimRoot != null && child == _pauseModal.ScrimRoot.gameObject) continue;

                        _preFirstPersonChildStates[child] = child.activeSelf;
                        if (child.activeSelf) child.SetActive(false);
                    }
                    _firstPersonHudActive = true;
                }

                _firstPersonHud.gameObject.SetActive(true);
                _firstPersonHud.SetAsLastSibling();
                if (_pauseModal != null && _pauseModal.ScrimRoot != null) _pauseModal.ScrimRoot.SetAsLastSibling();
                if (_fadeOverlay != null) _fadeOverlay.transform.SetAsLastSibling();
                _fpStatusRefreshTimer = 0f;
                RefreshFirstPersonHudText();
            }
            else if (_firstPersonHudActive)
            {
                _firstPersonHudActive = false;
                _firstPersonHud.gameObject.SetActive(false);

                foreach (var kv in _preFirstPersonChildStates)
                {
                    if (kv.Key != null) kv.Key.SetActive(kv.Value);
                }
                _preFirstPersonChildStates.Clear();
                Refresh();
            }
        }

        private void RefreshFirstPersonHudText()
        {
            if (_fpTitleLabel == null || _fpStatusLabel == null || _town == null) return;
            var target = _town.ObservedFirstPersonTuanzi;
            if (target == null)
            {
                _fpTitleLabel.text = "正在第一视角观看（纯观赏 · 右键可环顾）";
                _fpStatusLabel.text = "当前状态：正在小镇观光";
                return;
            }

            string prof = FormatProfessionName(target.CurrentProfession);
            _fpTitleLabel.text = $"正在以「{target.DisplayName} · {prof}」第一视角观看（纯观赏 · 右键可环顾）";
            _fpStatusLabel.text = "当前状态：" + FormatFirstPersonStatus(target);
        }

        private static string FormatFirstPersonStatus(TuanziAIController t)
        {
            if (t == null) return "正在小镇漫步";
            if (t.IsSoakingInOnsen) return "正在露天温泉舒服泡汤";
            if (t.IsCelebrationCheering) return "正在庆典现场欢呼鼓掌";
            if (t.IsWindTumbling) return "正在大风里咕噜打滚";
            if (t.AIStateName == "GrabbedInterrupted") return "正被神之手轻柔拎起";
            if (t.AIStateName == "PoutStrike") return "正在鼓着腮帮子叉腰摸鱼";
            if (t.AIStateName == "SlackSleep") return "正在软绵绵地打盹小憩";

            string bName = (t.ActiveInteriorBuilding != null ? t.ActiveInteriorBuilding.DisplayName : null)
                           ?? (t.AssignedBuilding != null ? t.AssignedBuilding.DisplayName : null);

            if (t.IsOpeningBuildingDoor)
            {
                return !string.IsNullOrEmpty(bName) ? $"正推门走进「{bName}」" : "正在推门进入建筑";
            }
            if (t.IsInsideBuildingInterior || t.IsAtOutdoorStation)
            {
                string stationAct = t.ActiveWorkStationKind switch
                {
                    WorkStationKind.BakeryOven => "正在烘焙炉前揉面烤面包",
                    WorkStationKind.BakeryCounter => "正在甜品柜台迎客打包",
                    WorkStationKind.CafeEspresso => "正在手冲咖啡并拉花",
                    WorkStationKind.MilkTeaShaker => "正在用力手摇啵啵奶茶",
                    WorkStationKind.CanteenWok => "正在热锅颠勺翻炒美味",
                    WorkStationKind.ShopShelfSort => "正在整理货架与核对标签",
                    WorkStationKind.ShopCounter => "正在黄铜收银台忙碌结账",
                    WorkStationKind.LumberSawbuck => "正在锯木坊劈柴加工原木",
                    WorkStationKind.QuarryOreVein => "正在采石场挥镐采集矿石",
                    WorkStationKind.FarmFurrow => "正在田垄间细心收割护理",
                    WorkStationKind.OrchardTree => "正在果园采摘新鲜草莓",
                    WorkStationKind.RanchPen => "正在牧场照料奶牛与挤奶",
                    WorkStationKind.CraftBench => "正在工坊台敲打雕琢器物",
                    WorkStationKind.ResearchTelescope => "正在观测镜前记录星象数据",
                    WorkStationKind.ResearchDesk => "正在书桌旁翻阅手账笔记",
                    WorkStationKind.PlazaBell => "正在敲响小镇广场钟铃",
                    WorkStationKind.WarehouseCrates => "正在搬运清点仓储货箱",
                    WorkStationKind.ArcadeCabinet => "正在抓娃娃机前开心互动",
                    WorkStationKind.CottageBed => "正在温暖被窝里香甜小憩",
                    WorkStationKind.CottageTable => "正在壁炉旁围桌品茶歇息",
                    _ => t.IsAtOutdoorStation ? "正在工位认真忙碌" : "正在室内认真忙碌"
                };
                if (!string.IsNullOrEmpty(bName))
                {
                    return t.IsAtOutdoorStation ? $"在「{bName}」 · {stationAct}" : $"在「{bName}」内 · {stationAct}";
                }
                return stationAct;
            }
            if (t.IsTransitioningInterior)
            {
                return !string.IsNullOrEmpty(bName) ? $"正在进出「{bName}」" : "正在进出建筑门口";
            }

            switch (t.AIStateName)
            {
                case "Working": return !string.IsNullOrEmpty(bName) ? $"正在「{bName}」忙碌工作" : "正在岗位忙碌工作";
                case "GoToWork": return !string.IsNullOrEmpty(bName) ? $"正前往「{bName}」上班" : "正前往工作岗位";
                case "SeekFood": return "正欢快奔向美食店补充能量";
                case "SeekRest": return "正回家准备进屋舒舒服服休息";
                case "Wander": return t.IsOnRoad ? "正在小镇街巷悠闲散步" : "正在草地间悠闲漫步";
                case "Idle": return "正在微风里摇摇晃晃发呆";
                default: return t.IsOnRoad ? "正在小镇街巷悠闲散步" : "正在草地间悠闲漫步";
            }
        }

        private static string FormatProfessionName(TuanziProfessionId id)
        {
            switch (id)
            {
                case TuanziProfessionId.Lumber: return "伐木工";
                case TuanziProfessionId.Farmer: return "麦田农夫";
                case TuanziProfessionId.Chef: return "烘焙师";
                case TuanziProfessionId.Miner: return "采石矿工";
                case TuanziProfessionId.Scholar: return "研究员";
                case TuanziProfessionId.Cowboy: return "牧场牛仔";
                case TuanziProfessionId.Artisan: return "手作匠人";
                case TuanziProfessionId.Patissier: return "甜点师";
                case TuanziProfessionId.Clerk: return "暖心店员";
                case TuanziProfessionId.Mayor: return "镇长";
                case TuanziProfessionId.Merchant: return "旅商";
                case TuanziProfessionId.Shopper: return "逛街团子";
                case TuanziProfessionId.Gardener: return "小花匠";
                case TuanziProfessionId.Postman: return "小邮差";
                case TuanziProfessionId.CraftMaster: return "工艺大师";
                case TuanziProfessionId.OnsenGuest: return "泡汤客";
                case TuanziProfessionId.CelebrationStar: return "庆典之星";
                default: return "自由镇民";
            }
        }

    }
}
