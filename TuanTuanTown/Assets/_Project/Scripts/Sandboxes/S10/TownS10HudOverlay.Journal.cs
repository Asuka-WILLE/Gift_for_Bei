using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.Sandbox.S7;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;
using UnityEngine.UI;
using J = TuanTuanTown.UIAudioPolish.JournalUi;
using Panel = TuanTuanTown.Sandbox.S7.TownS7Hud.Panel;

namespace TuanTuanTown.Sandbox.S10
{
    public sealed partial class TownS10HudOverlay
    {
        private readonly List<MilestoneGoalEntry> _journalGoals = new List<MilestoneGoalEntry>();
        private readonly List<CaravanOrderEntry> _liveOrders = new List<CaravanOrderEntry>();
        private readonly List<RectTransform> _journalAnchors = new List<RectTransform>();
        private readonly Image[] _journalStars = new Image[5];
        private readonly Dictionary<string, Button> _journalShortcuts = new Dictionary<string, Button>();
        private readonly Button[] _speeds = new Button[3];
        private RectTransform _dock, _note, _menu, _cameraShortcut, _fireworksShortcut;
        private RectTransform _undoRedoPill;
        private Button _undoButton, _redoButton;
        private Image _weather, _orderDot, _menuQuestDot, _questItemDot;
        private Text _clock, _progress, _task, _population, _album, _wonder, _broadcastLabel;
        private Button _night, _broadcast, _fireworks;
        private float _journalTimer, _lastScale;
        private bool _lastBuilding;

        // Anchor wrappers keep margins in design units even while buttons animate on hover.
        private RectTransform Paper(string name, Vector2 anchor, float x, float y, float w, float h, bool foreground = false)
        {
            var wrap = CozyHudWidgets.CreateRect(_root, name + "定位", anchor, anchor, Vector2.zero, Vector2.zero);
            if (!foreground) wrap.SetAsFirstSibling();
            _journalAnchors.Add(wrap);
            var rect = J.Box(wrap, name, "paper", x, y, w, h, true, anchor).rectTransform;
            _baseHud.RegisterExternalBlocker(rect);
            return rect;
        }

        private Text Caption(Transform parent, string title, float x, float y, float w, float h, int size,
            Color? tint = null, TextAnchor align = TextAnchor.MiddleLeft, bool bold = true)
            => J.Text(parent, _iconSet, title, x, y, w, h, size, tint, align, bold);

        private void BuildJournal()
        {
            _baseHud.ShowJournalResearch = Research;
            _baseHud.ShowBlueprint = id =>
            {
                CloseNonModalS10Panels();
                if (_baseHud.BuildBarExpanded) _baseHud.ToggleBuildBar();
                _town.WorldHud.FocusResearch(id);
                RefreshJournal();
            };
            _baseHud.ShowJournalWonder = () => _town.WonderHud.SetWonderPanelOpen(true);
            _town.WorldHud.WorldStatusPill.gameObject.SetActive(false);
            _town.WonderHud.WonderStatusPill.gameObject.SetActive(false);
            var townCard = Paper("小镇名片", TopLeft, 24, 22, 266, 79);
            CozyHudWidgets.AttachButton(townCard, () => OpenDrawer(Panel.Overview), Color.white);
            J.Icon(townCard, "face", 3, 2, 71);
            J.Icon(townCard, "art_tuan", 5, 2, 68);
            var townTitle = Caption(townCard, "贝贝的团团镇", 78, 9, 110, 30, 18);
            townTitle.resizeTextForBestFit = true;
            townTitle.resizeTextMinSize = 13;
            townTitle.resizeTextMaxSize = 18;
            for (int i = 0; i < 5; i++) _journalStars[i] = J.Icon(townCard, "art_star", 0, 0, 18);
            _weather = J.Icon(townCard, "sun", 80, 44, 19, J.Mint);
            _clock = Caption(townCard, "", 103, 40, 152, 27, 13);
            _clock.resizeTextForBestFit = true;
            _clock.resizeTextMinSize = 10;
            _clock.resizeTextMaxSize = 13;
            _note = Paper("今日目标", TopLeft, 26, 120, 238, 75);
            CozyHudWidgets.AttachButton(_note, () => OpenDrawer(Panel.Milestones), Color.white);
            J.Icon(_note, "art_orders", 14, 16, 40);
            J.Icon(_note, "tape", 26, -26, 53).rectTransform.localRotation = Quaternion.Euler(0, 0, 6);
            _progress = Caption(_note, "", 65, 11, 142, 22, 13, CozyUiTheme.FromHex("#975326"), TextAnchor.MiddleLeft, false);
            _progress.resizeTextForBestFit = true;
            _progress.resizeTextMinSize = 10;
            _progress.resizeTextMaxSize = 13;
            _task = Caption(_note, "", 65, 32, 142, 26, 16);
            _task.resizeTextForBestFit = true;
            _task.resizeTextMinSize = 12;
            _task.resizeTextMaxSize = 16;
            J.Icon(_note, "arrow", 213, 28, 15, J.Ink);
            var planner = J.ActionButton(_note, _iconSet, "自动建造", () =>
            {
                CloseNonModalS10Panels();
                _baseHud.OpenAutoPlanner();
                RefreshJournal();
            }, 0, 84, 154, 44, true, 17);
            _baseHud.RegisterExternalBlocker((RectTransform)planner.transform);
            _actionPill = Paper("小镇菜单入口", TopRight, -24, 22, 46, 50);
            J.Icon(_actionPill, "menu", 12, 12, 22, J.Ink);
            _menuQuestDot = J.Box(_actionPill, "委托红点", "flat", 33, 5, 10, 10);
            _menuQuestDot.color = CozyUiTheme.FromHex("#FF704C");
            _menuQuestDot.raycastTarget = false;
            _menuQuestDot.gameObject.SetActive(false);
            CozyHudWidgets.AttachButton(_actionPill, ToggleJournalMenu, Color.white);

            var speed = Paper("时间控制", Vector2.zero, 24, -20, 175, 50);
            var pause = J.Button(speed, "暂停", () => _pauseModal.SetOpen(true), 7, 6, 38, 34, Color.clear);
            J.Icon(pause.transform, "pause", 10, 8, 18, J.Ink);
            for (int i = 0; i < 3; i++)
            {
                int rate = i + 1;
                _speeds[i] = J.Button(speed, "速度" + rate, () => { _town.SetSimSpeed(rate); RefreshJournal(); },
                    47 + 40 * i, 6, 39, 34, Color.clear);
                Caption(_speeds[i].transform, rate + "×", 0, 0, 39, 34, 15, J.Ink, TextAnchor.MiddleCenter);
            }
            _cameraShortcut = Paper("拍照", Vector2.right, -24, -20, 48, 52);
            CozyHudWidgets.AttachButton(_cameraShortcut, Photo, Color.white);
            J.Icon(_cameraShortcut, "art_camera", 6, 6, 36);
            _fireworksShortcut = Paper("烟花捷径", Vector2.right, -82, -20, 48, 52);
            CozyHudWidgets.AttachButton(_fireworksShortcut, () => _town.TriggerCozyMiniFireworks(), Color.white);
            J.Icon(_fireworksShortcut, "art_star", 7, 7, 34);

            // Compact undo/redo pill (only visible while the build bar is open or history is non-empty).
            _undoRedoPill = Paper("撤销重做", Vector2.zero, 208, -20, 96, 50);
            _undoButton = J.Button(_undoRedoPill, "撤销", () => { _town.TryUndoBuildAction(); RefreshJournal(); }, 4, 6, 42, 38, Color.clear);
            Caption(_undoButton.transform, "撤销", 0, 0, 42, 38, 14, J.Ink, TextAnchor.MiddleCenter);
            _redoButton = J.Button(_undoRedoPill, "重做", () => { _town.TryRedoBuildAction(); RefreshJournal(); }, 50, 6, 42, 38, Color.clear);
            Caption(_redoButton.transform, "重做", 0, 0, 42, 38, 14, J.Ink, TextAnchor.MiddleCenter);
            _undoRedoPill.gameObject.SetActive(false);

            _dock = Paper("小镇工具栏", BottomCenter, 0, -20, 476, 87);
            void Shortcut(int x, string name, string art, Action click)
            {
                var b = J.Button(_dock, name, click, x, 4, 76, 74, Color.clear);
                _journalShortcuts.Add(art, b);
                J.Icon(b.transform, "art_" + art, 16, 1, 44);
                Caption(b.transform, name, 0, 44, 76, 24, 15, J.Ink, TextAnchor.MiddleCenter);
            }
            Shortcut(17, "仓库", "stock", () => OpenDrawer(Panel.Warehouse));
            Shortcut(100, "排班", "roster", () => OpenDrawer(Panel.Overview));
            Shortcut(298, "订单", "orders", () => OpenDrawer(Panel.Orders));
            Shortcut(381, "科研", "research", Research);
            _orderDot = J.Box(_dock, "可交付", "flat", 354, 7, 11, 11);
            _orderDot.color = CozyUiTheme.FromHex("#FF704C");
            var build = J.Button(_dock, "建造", () =>
            {
                CloseNonModalS10Panels();
                _baseHud.SetPanelOpen(Panel.Inspector, false);
                _baseHud.ToggleBuildBar();
                RefreshJournal();
            }, 188, -27, 100, 103, Color.white, "mint");
            _baseHud.RegisterExternalBlocker((RectTransform)build.transform);
            J.Icon(build.transform, "art_build", 20, 4, 60);
            Caption(build.transform, "建造", 0, 60, 100, 28, 20, Color.white, TextAnchor.MiddleCenter);
            BuildJournalMenu();
        }

        private void BuildJournalMenu()
        {
            _menu = Paper("小镇菜单", TopRight, -24, 84, 326, 562, true);
            Caption(_menu, "小镇菜单", 22, 12, 185, 32, 20);
            var close = J.Button(_menu, "关闭", () => CloseJournalMenu(), 269, 13, 34, 32);
            J.Icon(close.transform, "x", 7, 6, 20, J.Ink);
            void Section(string title, int y) => Caption(_menu, title, 23, y, 264, 22, 12, CozyUiTheme.FromHex("#96562B"), TextAnchor.MiddleLeft, false);
            Button Item(int col, int y, string title, string icon, Action action)
            {
                var b = J.Button(_menu, title, () => { CloseJournalMenu(); action(); RefreshJournal(); }, 22 + 145 * col, y, 137, 36);
                J.Icon(b.transform, icon, 10, 9, 18, J.Mint);
                Caption(b.transform, title, 34, 0, 100, 36, 13);
                return b;
            }
            Section("小镇事务", 48);
            _population = Item(0, 72, "居民", "people", () => OpenDrawer(Panel.Overview)).GetComponentInChildren<Text>();
            Item(1, 72, "目标", "goal", () => OpenDrawer(Panel.Milestones));
            Item(0, 114, "仓库", "stock", () => OpenDrawer(Panel.Warehouse));
            Item(1, 114, "招募团子", "people", () => _town.Recruit(out _));
            Item(0, 156, "订单", "orders", () => OpenDrawer(Panel.Orders));
            Item(1, 156, "科研", "research", Research);
            Section("收藏与纪念", 198);
            Item(0, 222, "换装", "shirt", () => _customizePanel.SetOpen(true));
            _album = Item(1, 222, "图鉴", "book", () => _encyclopediaPanel.SetOpen(true)).GetComponentInChildren<Text>();
            _wonder = Item(0, 264, "奇观", "wheel", () => _town.WonderHud.SetWonderPanelOpen(true)).GetComponentInChildren<Text>();
            _fireworks = Item(1, 264, "烟花", "star", () =>
            {
                var wonder = _town.Wonder;
                if (wonder != null && (wonder.IsWonderComplete || wonder.HasGraduated || wonder.IsEndlessSandbox))
                    _town.ReplayFireworksCelebration();
                else
                    _town.TriggerCozyMiniFireworks();
            });
            var questBtn = Item(0, 306, "委托", "orders", () => _chroniclePanels?.SetQuestOpen(true));
            _questItemDot = J.Box(questBtn.transform, "委托红点", "flat", 121, 5, 10, 10);
            _questItemDot.color = CozyUiTheme.FromHex("#FF704C");
            _questItemDot.raycastTarget = false;
            _questItemDot.gameObject.SetActive(false);
            Item(1, 306, "日记", "book", () => _chroniclePanels?.SetDiaryOpen(true));
            Item(0, 348, "相册", "album", () => _chroniclePanels?.SetAlbumOpen(true));
            Item(1, 348, "弹弹乐", "star", () =>
            {
                var plazaB = _town.Workforce?.FindNearestBuilding(Vector3.zero, "B_TownPlaza", null, false);
                Vector3 spot = TownBuildingRegistry.IsAlive(plazaB) ? plazaB.EntranceWorldPosition + new Vector3(0f, 0f, -2.5f) : Vector3.zero;
                _town.Workforce?.SpecialPlayController?.SpawnVolleyBall(spot);
                _town.Feedback(true, "糖果排球弹出啦！快看广场弹弹乐~");
            });
            Section("时间与游戏", 392);
            _night = Item(0, 416, "跳过夜晚", "moon", () => _town.SkipNight());
            _broadcast = Item(1, 416, "广播", "wind", () => _town.TriggerWakeupBroadcast());
            _broadcastLabel = _broadcast.GetComponentInChildren<Text>();
            Item(0, 458, "存档", "save", () => OpenDrawer(Panel.Saves));
            Item(1, 458, "读档", "book", () => OpenDrawer(Panel.Load));
            Item(0, 500, "拍照", "camera", Photo);
            Item(1, 500, "设置", "gear", () => _pauseModal.SetOpen(true));
            _menu.gameObject.SetActive(false);
        }

        private void Photo()
        {
            CloseNonModalS10Panels();
            _town.PhotoMode?.EnterPhotoMode();
        }

        private void Research()
        {
            bool next = !_town.WorldHud.IsTechPanelOpen;
            CloseNonModalS10Panels();
            _town.WorldHud.SetTechPanelOpen(next);
            RefreshJournal();
        }

        private void OpenDrawer(Panel panel)
        {
            bool next = !_baseHud.IsOpen(panel);
            CloseNonModalS10Panels();
            if (_baseHud.BuildBarExpanded) _baseHud.ToggleBuildBar();
            _baseHud.SetPanelOpen(panel, next);
            RefreshJournal();
        }

        public bool CloseJournalMenu()
        {
            if (_menu == null || !_menu.gameObject.activeSelf) return false;
            _menu.gameObject.SetActive(false);
            return true;
        }

        public void ToggleJournalMenu()
        {
            if (!CloseJournalMenu())
            {
                CloseNonModalS10Panels();
                _baseHud.CloseAllLeftDrawers();
                _baseHud.SetPanelOpen(Panel.Inspector, false);
                if (_baseHud.BuildBarExpanded) _baseHud.ToggleBuildBar();
                _menu.gameObject.SetActive(true);
            }
            RefreshJournal();
        }

        private void TickJournal(float dt)
        {
            if (_firstPersonHudActive || !_baseHud.IsVisible) return;
            _journalTimer -= dt;
            if (_lastBuilding != _baseHud.BuildBarExpanded && _baseHud.BuildBarExpanded)
                CloseNonModalS10Panels();
            if (_journalTimer <= 0 || _lastBuilding != _baseHud.BuildBarExpanded || _lastScale != J.Scale)
                RefreshJournal();
        }

        private void RefreshJournal()
        {
            if (_firstPersonHudActive || _menu == null) return;
            _journalTimer = .2f;
            bool building = _baseHud.BuildBarExpanded;
            _lastBuilding = building;
            if (_lastScale != J.Scale)
            {
                _lastScale = J.Scale;
                foreach (var anchor in _journalAnchors) anchor.localScale = Vector3.one * _lastScale;
                _baseHud.SetLeftDrawerTop(113 * _lastScale);
                foreach (var panel in new[] { _baseHud.GetPanel(Panel.Inspector), _customizePanel?.PanelRoot, _town.WonderHud.WonderPanel })
                {
                    if (panel == null) continue;
                    panel.localScale = Vector3.one * _lastScale;
                    panel.anchoredPosition = new Vector2(-24, -92) * _lastScale;
                }
            }

            _dock.gameObject.SetActive(!building);
            bool canUndo = _town.GridBuilding != null && _town.GridBuilding.CanUndo;
            bool canRedo = _town.GridBuilding != null && _town.GridBuilding.CanRedo;
            bool showUndoRedo = building || canUndo || canRedo;
            if (_undoRedoPill != null)
            {
                _undoRedoPill.gameObject.SetActive(showUndoRedo);
                if (showUndoRedo)
                {
                    MenuState(_undoButton, canUndo);
                    MenuState(_redoButton, canRedo);
                }
            }
            bool menu = _menu.gameObject.activeSelf;
            _cameraShortcut.gameObject.SetActive(!menu && !_baseHud.IsOpen(Panel.Milestones));
            if (_fireworksShortcut != null)
                _fireworksShortcut.gameObject.SetActive(!menu && !_baseHud.IsOpen(Panel.Milestones));
            bool drawer = _town.WorldHud.IsTechPanelOpen || _town.WonderHud.IsWonderPanelOpen ||
                _baseHud.IsOpen(Panel.Milestones) || _baseHud.IsOpen(Panel.Warehouse) || _baseHud.IsOpen(Panel.Overview) ||
                _baseHud.IsOpen(Panel.Orders) || _baseHud.IsOpen(Panel.Load) || _baseHud.IsOpen(Panel.Saves);
            void Mark(string key, bool active) => J.Tint(_journalShortcuts[key], active ? J.Leaf : Color.clear);
            Mark("stock", _baseHud.IsOpen(Panel.Warehouse));
            Mark("roster", _baseHud.IsOpen(Panel.Overview));
            Mark("orders", _baseHud.IsOpen(Panel.Orders));
            Mark("research", _town.WorldHud.IsTechPanelOpen);
            if (_tutorialController != null) _tutorialController.LeftDrawerOpen = drawer && !_baseHud.IsOpen(Panel.Milestones);
            bool allowNoteDuringLastStep = !_town.Progression.IsTutorialActive ||
                _town.Progression.TutorialStepIndex >= TownProgressionTracker.TutorialStepCount - 1;
            _note.gameObject.SetActive(!building && !drawer && !menu && allowNoteDuringLastStep);

            bool hasClaimableQuest = _town.Progression != null &&
                _town.Progression.DepthService != null &&
                _town.Progression.DepthService.CompletedUnclaimedQuestCount > 0;
            if (_menuQuestDot != null) _menuQuestDot.gameObject.SetActive(hasClaimableQuest);
            if (_questItemDot != null) _questItemDot.gameObject.SetActive(hasClaimableQuest);

            var economy = _town.Economy;
            int stars = economy.CurrentStarLevel;
            for (int i = 0; i < _journalStars.Length; i++)
            {
                var star = _journalStars[i];
                star.gameObject.SetActive(i < stars);
                float size = stars > 3 ? 14 : 18;
                star.rectTransform.sizeDelta = Vector2.one * size;
                star.rectTransform.anchoredPosition = new Vector2(189 + i * size, -24 + size / 2);
            }
            var world = _town.WorldLoop;
            string seasonStr = TownSeasonServiceRegistry.IsAlive(TownSeasonServiceRegistry.Current)
                ? TownSeasonServiceRegistry.Current.CurrentSeasonName + "·"
                : string.Empty;
            _clock.text = seasonStr + world.DayNight.ShortClockText;
            string sky = world.CurrentWeather == WorldWeatherType.Snowfall ? "snow" :
                world.CurrentWeather == WorldWeatherType.SunShower ? "rain" :
                world.CurrentWeather == WorldWeatherType.PlayfulWind ? "wind" : world.IsNightTime ? "moon" : "sun";
            _weather.sprite = J.Art(sky);
            _weather.color = world.CurrentWeather == WorldWeatherType.Snowfall ? Color.white : sky == "sun" ? CozyUiTheme.FromHex("#CF8122") : J.Mint;
            for (int i = 0; i < 3; i++) J.Tint(_speeds[i], _town.SimSpeed == i + 1 ? J.Honey : Color.clear);

            if (_note.gameObject.activeSelf)
            {
                economy.GetCurrentStarGoals(_journalGoals);
                MilestoneGoalEntry next = null;
                int done = 0;
                foreach (var goal in _journalGoals)
                {
                    if (goal.Done) done++;
                    else if (next == null) next = goal;
                }
                bool max = stars >= economy.MaxStarLevel;
                _progress.text = max ? "五星小镇" : $"{TownS7Hud.GoalTitle(stars)}  ·  {done} / {_journalGoals.Count}";
                _task.text = max ? "查看小镇奇观" : next == null ? "小镇可晋升" : TownS7Hud.GoalSummary(next);
            }
            if (!building)
            {
                economy.GetCaravanOrders(_liveOrders);
                bool ready = false;
                foreach (var order in _liveOrders)
                    if (economy.Inventory.HasEnough(order.requirements)) { ready = true; break; }
                _orderDot.gameObject.SetActive(ready);
            }

            if (!menu) return;
            _population.text = $"居民 {economy.CurrentPopulation}/{economy.PopulationCapacity}";
            _album.text = $"图鉴 {_town.Progression.UnlockedAchievementCount}/{_town.Progression.TotalAchievementCount}";
            var wonder = _town.Wonder;
            _wonder.text = $"奇观 {wonder.HighestWonderStage}/3";
            var tech = world.TechTree;
            bool unlocked = tech.IsUnlocked(TownTechId.WakeupMegaphone);
            bool canBroadcast = unlocked && tech.WakeupCooldownRemaining <= 0;
            _broadcastLabel.text = !unlocked ? "广播未解锁" : canBroadcast ? "起床广播" : $"冷却 {tech.WakeupCooldownRemaining:0}s";
            MenuState(_broadcast, canBroadcast);
            MenuState(_night, world.DayNight.CanSkipNight);
            MenuState(_fireworks, true);
        }

        private static void MenuState(Button button, bool enabled)
        {
            button.interactable = enabled;
            button.GetComponentInChildren<Text>().color = enabled ? J.Ink : CozyUiTheme.SubtleText;
        }

    }
}
