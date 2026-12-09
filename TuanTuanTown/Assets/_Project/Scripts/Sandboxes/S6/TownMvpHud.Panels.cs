using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;
using UnityEngine.UI;

namespace TuanTuanTown.Sandbox.S6
{
    /// <summary>
    /// Phase 3B-2: left side panels (warehouse / roster / goals / settings) and the default-closed developer
    /// overlay. The roster uses the existing M6 overview API (GetOverviewBuildingRows / GetOverviewWorkerRows /
    /// TryAutoAssignIdleWorkers) and the same panel scheduling calls the inspector uses - no new economy logic.
    /// </summary>
    public partial class TownMvpHud
    {
        private const int SidePanelWarehouse = 0;
        private const int SidePanelRoster = 1;
        private const int SidePanelGoals = 2;
        private const int SidePanelSettings = 3;
        private const int SidePanelCount = 4;

        private const int RosterBuildingRows = 6;
        private const int RosterWorkerRows = 6;

        private readonly RectTransform[] _sidePanels = new RectTransform[SidePanelCount];
        private int _openPanel = -1;

        // Warehouse
        private readonly Text[] _warehouseValues = new Text[ResourceInventory.ResourceCount];
        private readonly int[] _warehouseShown = new int[ResourceInventory.ResourceCount];

        // Roster
        private readonly Text[] _rosterBuildingTexts = new Text[RosterBuildingRows];
        private readonly Text[] _rosterBuildingSlots = new Text[RosterBuildingRows];
        private readonly Text[] _rosterBuildingStatus = new Text[RosterBuildingRows];
        private readonly Button[] _rosterBuildingPlus = new Button[RosterBuildingRows];
        private readonly Button[] _rosterBuildingMinus = new Button[RosterBuildingRows];
        private readonly GameObject[] _rosterBuildingBgs = new GameObject[RosterBuildingRows];
        private readonly ITownBuilding[] _rosterBuildingTargets = new ITownBuilding[RosterBuildingRows];
        private readonly Text[] _rosterWorkerTexts = new Text[RosterWorkerRows];
        private readonly Text[] _rosterWorkerStates = new Text[RosterWorkerRows];
        private readonly Text[] _rosterWorkerWhere = new Text[RosterWorkerRows];
        private readonly Button[] _rosterWorkerOff = new Button[RosterWorkerRows];
        private readonly GameObject[] _rosterWorkerBgs = new GameObject[RosterWorkerRows];
        private readonly ITownWorkerInfo[] _rosterWorkerTargets = new ITownWorkerInfo[RosterWorkerRows];
        private Text _rosterBuildingHeader;
        private Text _rosterWorkerHeader;
        private Text _rosterFooter;

        // Goals
        private Text _goalsTitle;
        private Text _goalsProgress;
        private readonly Text[] _goalLabels = new Text[4];
        private readonly Text[] _goalDetails = new Text[4];
        private readonly Image[] _goalBadges = new Image[4];
        private readonly Text[] _goalBadgeTexts = new Text[4];
        private readonly GameObject[] _goalRows = new GameObject[4];

        // Settings
        private Slider _volumeSlider;
        private Text _volumeValue;
        private Text _fullscreenText;
        private Text _qualityText;
        private int _shownVolumePercent = -1;
        private int _shownFullscreen = -1;
        private int _shownQuality = -1;

        // Dev overlay
        private Button _freeBtnButton;
        private Text _fpsText;
        private float _fpsSmoothed;
        private float _fpsTimer;
        private bool _shownFreeBuild;
        private bool _freeBuildShownOnce;

        // ---------------------------------------------------------------------
        // Build
        // ---------------------------------------------------------------------

        private void BuildSidePanels(Transform parent)
        {
            BuildWarehousePanel(parent);
            BuildRosterPanel(parent);
            BuildGoalsPanel(parent);
            BuildSettingsPanel(parent);
        }

        private void AddPanelBlockRects()
        {
            for (int i = 0; i < _sidePanels.Length; i++) AddBlockRect(_sidePanels[i]);
        }

        private RectTransform BuildSidePanel(Transform parent, string name, string title, int index, out Transform content)
        {
            Image panel = CozyUiTheme.MakePanel(parent, name, new Vector2(SidePanelWidth, SidePanelHeight),
                CozyUiTheme.PanelCream, shadow: true, raycastTarget: true);
            RectTransform rect = panel.rectTransform;
            PlaceAnchored(rect, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(SideMargin, -SidePanelTop), new Vector2(SidePanelWidth, SidePanelHeight));

            Label(rect, "Title", title, 12f, 6f, SidePanelWidth - 60f, 26f, 15, CozyUiTheme.InkText,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            CircleIconButton(rect, "Close", CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Close),
                SidePanelWidth - 38f, 8f, 26f, CozyUiTheme.CardCream, () => ToggleSidePanel(index), 0.5f);
            Divider(rect, 12f, 36f, SidePanelWidth - 24f);

            var contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(rect, false);
            PlaceTopLeft((RectTransform)contentGo.transform, 0f, 40f, SidePanelWidth, SidePanelHeight - 40f);
            content = contentGo.transform;

            rect.gameObject.SetActive(false);
            return rect;
        }

        private void BuildWarehousePanel(Transform parent)
        {
            _sidePanels[SidePanelWarehouse] = BuildSidePanel(parent, "WarehousePanel", "仓库", SidePanelWarehouse, out Transform content);

            for (int i = 0; i < ResourceInventory.ResourceCount; i++)
            {
                var type = (TownResourceType)i;
                float y = 4f + i * 26f;

                Image icon = CozyUiTheme.MakeIcon(content, "Icon" + i, CozyUiTheme.GetResourceIcon(_iconSet, type), 20f);
                PlaceTopLeft(icon.rectTransform, 14f, y + 3f, 20f, 20f);

                Label(content, "Name" + i, ResourceAmount.GetDisplayName(type), 42f, y, 150f, 26f, 12,
                    CozyUiTheme.InkText, TextAnchor.MiddleLeft);

                _warehouseValues[i] = Label(content, "Value" + i, "", 190f, y, 132f, 26f, 12,
                    CozyUiTheme.InkText, TextAnchor.MiddleRight, FontStyle.Bold);
                _warehouseShown[i] = int.MinValue;
            }
        }

        private void BuildRosterPanel(Transform parent)
        {
            _sidePanels[SidePanelRoster] = BuildSidePanel(parent, "RosterPanel", "排班总览", SidePanelRoster, out Transform content);

            CozyButton(content, "AutoAssign", "一键安排空闲团子", 12f, 0f, 168f, 28f, CozyUiTheme.PositiveGreen, 12,
                () =>
                {
                    var eco = _ctrl.Economy;
                    if (eco == null) return;
                    eco.TryAutoAssignIdleWorkers(out _, out _);
                }, CozyUiTheme.HeaderText);

            CozyButton(content, "Recruit", "招募新团子", 184f, 0f, 140f, 28f, CozyUiTheme.HighlightHoney, 12,
                () => _ctrl.RecruitNewTuanzi(out _, out _));

            _rosterBuildingHeader = Label(content, "BuildingHeader", "建筑岗位", 12f, 34f, 312f, 18f, 12,
                CozyUiTheme.SubtleText, TextAnchor.MiddleLeft, FontStyle.Bold);

            for (int i = 0; i < RosterBuildingRows; i++)
            {
                int idx = i;
                float y = 54f + i * 26f;

                Image rowBg = CozyUiTheme.MakePill(content, "BuildingRowBg" + i, new Vector2(312f, 24f),
                    CozyUiTheme.CardCream, shadow: false, raycastTarget: false);
                PlaceTopLeft(rowBg.rectTransform, 12f, y, 312f, 24f);
                _rosterBuildingBgs[i] = rowBg.gameObject;

                _rosterBuildingTexts[i] = Label(content, "BuildingName" + i, "", 20f, y, 108f, 24f, 11,
                    CozyUiTheme.InkText, TextAnchor.MiddleLeft);
                _rosterBuildingSlots[i] = Label(content, "BuildingSlots" + i, "", 128f, y, 38f, 24f, 11,
                    CozyUiTheme.InkText, TextAnchor.MiddleCenter, FontStyle.Bold);
                _rosterBuildingStatus[i] = Label(content, "BuildingStatus" + i, "", 168f, y, 104f, 24f, 11,
                    CozyUiTheme.SubtleText, TextAnchor.MiddleLeft);

                _rosterBuildingPlus[i] = CircleGlyphButton(content, "BuildingPlus" + i, "+", 276f, y + 2f, 20f,
                    CozyUiTheme.PositiveGreen, () => OnRosterAssign(idx), CozyUiTheme.HeaderText);
                _rosterBuildingMinus[i] = CircleGlyphButton(content, "BuildingMinus" + i, "-", 300f, y + 2f, 20f,
                    CozyUiTheme.WarningCoral, () => OnRosterUnassign(idx), CozyUiTheme.HeaderText);
            }

            _rosterWorkerHeader = Label(content, "WorkerHeader", "团子状态", 12f, 214f, 312f, 18f, 12,
                CozyUiTheme.SubtleText, TextAnchor.MiddleLeft, FontStyle.Bold);

            for (int i = 0; i < RosterWorkerRows; i++)
            {
                int idx = i;
                float y = 234f + i * 24f;

                Image rowBg = CozyUiTheme.MakePill(content, "WorkerRowBg" + i, new Vector2(312f, 22f),
                    CozyUiTheme.CardCream, shadow: false, raycastTarget: false);
                PlaceTopLeft(rowBg.rectTransform, 12f, y, 312f, 22f);
                _rosterWorkerBgs[i] = rowBg.gameObject;

                _rosterWorkerTexts[i] = Label(content, "WorkerName" + i, "", 20f, y, 78f, 22f, 11,
                    CozyUiTheme.InkText, TextAnchor.MiddleLeft);
                _rosterWorkerStates[i] = Label(content, "WorkerState" + i, "", 98f, y, 58f, 22f, 11,
                    CozyUiTheme.SubtleText, TextAnchor.MiddleLeft);
                _rosterWorkerWhere[i] = Label(content, "WorkerWhere" + i, "", 156f, y, 100f, 22f, 11,
                    CozyUiTheme.InkText, TextAnchor.MiddleLeft);

                _rosterWorkerOff[i] = CozyButton(content, "WorkerOff" + i, "下岗", 260f, y + 1f, 58f, 20f,
                    CozyUiTheme.WarningCoral, 11, () => OnRosterWorkerOff(idx), CozyUiTheme.HeaderText);
            }

            _rosterFooter = Label(content, "Footer", "", 12f, 382f, 312f, 18f, 11, CozyUiTheme.SubtleText, TextAnchor.MiddleLeft);
        }

        private void BuildGoalsPanel(Transform parent)
        {
            _sidePanels[SidePanelGoals] = BuildSidePanel(parent, "GoalsPanel", "目标", SidePanelGoals, out Transform content);

            Image badge = CozyUiTheme.MakeCircleBadge(content, "StarBadge", 42f, CozyUiTheme.CardCream, shadow: false, raycastTarget: false);
            PlaceTopLeft(badge.rectTransform, 12f, 0f, 42f, 42f);
            Image star = CozyUiTheme.MakeIcon(badge.rectTransform, "Star", CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Star), 26f);
            star.rectTransform.anchoredPosition = Vector2.zero;

            _goalsTitle = Label(content, "GoalsTitle", "1★ 荒草小村", 62f, 2f, 250f, 22f, 14, CozyUiTheme.InkText,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            _goalsProgress = Label(content, "GoalsProgress", "", 62f, 24f, 250f, 18f, 11, CozyUiTheme.SubtleText, TextAnchor.MiddleLeft);

            for (int i = 0; i < _goalRows.Length; i++)
            {
                float y = 52f + i * 68f;

                Image rowBg = CozyUiTheme.MakeCard(content, "GoalRow" + i, new Vector2(312f, 62f), CozyUiTheme.CardCream,
                    shadow: false, raycastTarget: false);
                PlaceTopLeft(rowBg.rectTransform, 12f, y, 312f, 62f);
                _goalRows[i] = rowBg.gameObject;

                Image state = CozyUiTheme.MakePill(content, "GoalBadge" + i, new Vector2(50f, 20f), CozyUiTheme.CardHover,
                    shadow: false, raycastTarget: false);
                PlaceTopLeft(state.rectTransform, 20f, y + 8f, 50f, 20f);
                _goalBadges[i] = state;
                _goalBadgeTexts[i] = Label(content, "GoalBadgeText" + i, "", 20f, y + 8f, 50f, 20f, 11,
                    CozyUiTheme.InkText, TextAnchor.MiddleCenter, FontStyle.Bold);

                _goalLabels[i] = WrappedLabel(content, "GoalLabel" + i, "", 78f, y + 4f, 238f, 30f, 12,
                    CozyUiTheme.InkText, TextAnchor.MiddleLeft);
                _goalDetails[i] = Label(content, "GoalDetail" + i, "", 20f, y + 36f, 296f, 20f, 11,
                    CozyUiTheme.SubtleText, TextAnchor.MiddleLeft);
            }
        }

        private void BuildSettingsPanel(Transform parent)
        {
            _sidePanels[SidePanelSettings] = BuildSidePanel(parent, "SettingsPanel", "设置", SidePanelSettings, out Transform content);

            Label(content, "SaveHeader", "存档", 12f, 0f, 312f, 18f, 12, CozyUiTheme.SubtleText, TextAnchor.MiddleLeft, FontStyle.Bold);
            CozyButton(content, "Save", "保存", 12f, 22f, 150f, 32f, CozyUiTheme.PositiveGreen, 13, OnSettingsSave, CozyUiTheme.HeaderText);
            CozyButton(content, "Load", "读取", 174f, 22f, 150f, 32f, CozyUiTheme.HighlightHoney, 13, OnSettingsLoad);
            Label(content, "SaveNote", "使用既有快速存档槽位（不新建存档路径）", 12f, 58f, 312f, 18f, 11,
                CozyUiTheme.SubtleText, TextAnchor.MiddleLeft);
            Divider(content, 12f, 82f, 312f);

            Label(content, "VolumeHeader", "音量", 12f, 90f, 312f, 18f, 12, CozyUiTheme.SubtleText, TextAnchor.MiddleLeft, FontStyle.Bold);
            BuildVolumeSlider(content, 12f, 114f, 250f, 20f);
            _volumeValue = Label(content, "VolumeValue", "", 268f, 114f, 56f, 20f, 12, CozyUiTheme.InkText,
                TextAnchor.MiddleRight, FontStyle.Bold);
            Divider(content, 12f, 142f, 312f);

            Label(content, "GraphicsHeader", "画面", 12f, 150f, 312f, 18f, 12, CozyUiTheme.SubtleText, TextAnchor.MiddleLeft, FontStyle.Bold);
            Button fullscreen = CozyButton(content, "Fullscreen", "全屏", 12f, 174f, 150f, 32f, CozyUiTheme.CardCream, 13, OnToggleFullscreen);
            _fullscreenText = fullscreen.GetComponentInChildren<Text>();
            Button quality = CozyButton(content, "Quality", "画质", 174f, 174f, 150f, 32f, CozyUiTheme.CardCream, 13, OnCycleQuality);
            _qualityText = quality.GetComponentInChildren<Text>();
            Divider(content, 12f, 214f, 312f);

            CozyButton(content, "CameraHome", "镜头归位", 12f, 224f, 150f, 32f, CozyUiTheme.CardCream, 13, () => _ctrl.ResetCameraHome());
            CozyButton(content, "ClosePanel", "关闭面板", 174f, 224f, 150f, 32f, CozyUiTheme.CardCream, 13,
                () => ToggleSidePanel(SidePanelSettings));
            Label(content, "DevNote", "开发层（免费建造 / 快存快读 / FPS / 5x）默认关闭", 12f, 262f, 312f, 18f, 11,
                CozyUiTheme.SubtleText, TextAnchor.MiddleLeft);
        }

        private void BuildVolumeSlider(Transform parent, float x, float y, float w, float h)
        {
            Image bg = CozyUiTheme.MakePill(parent, "VolumeSlider", new Vector2(w, h), CozyUiTheme.CardCream,
                shadow: false, raycastTarget: true);
            PlaceTopLeft(bg.rectTransform, x, y, w, h);

            Image fillImage = CozyUiTheme.MakePill(bg.rectTransform, "Fill", new Vector2(w, h), CozyUiTheme.HighlightHoney,
                shadow: false, raycastTarget: false);
            Image handle = CozyUiTheme.MakeCircleBadge(bg.rectTransform, "Handle", h, CozyUiTheme.PanelCream,
                shadow: true, raycastTarget: true);
            handle.rectTransform.sizeDelta = new Vector2(h, h);

            var slider = bg.gameObject.AddComponent<Slider>();
            slider.fillRect = fillImage.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = Mathf.Clamp01(AudioListener.volume);
            slider.onValueChanged.AddListener(v => AudioListener.volume = Mathf.Clamp01(v));
            _volumeSlider = slider;
        }

        private void BuildDebugOverlay(Transform parent)
        {
            const float width = 336f;
            const float height = 96f;

            Image panel = CozyUiTheme.MakePanel(parent, "DevDebugOverlay", new Vector2(width, height),
                CozyUiTheme.PanelCream, shadow: true, raycastTarget: true);
            _debugOverlay = panel.rectTransform;
            PlaceAnchored(_debugOverlay, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, BottomMargin + BuildBarHeight + 8f), new Vector2(width, height));

            Label(_debugOverlay, "Title", "开发调试", 12f, 6f, 200f, 22f, 13, CozyUiTheme.InkText, TextAnchor.MiddleLeft, FontStyle.Bold);
            CircleIconButton(_debugOverlay, "Close", CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Close),
                width - 34f, 6f, 22f, CozyUiTheme.CardCream, ToggleDebugOverlay, 0.5f);

            _freeBtnButton = CozyButton(_debugOverlay, "FreeBuild", "免费建造:关", 12f, 34f, 120f, 28f,
                CozyUiTheme.CardCream, 12, () => _ctrl.ToggleFreeBuild());
            _freeBtnText = _freeBtnButton.GetComponentInChildren<Text>();
            _freeBtnImg = _freeBtnButton.targetGraphic as Image;

            CozyButton(_debugOverlay, "QuickSave", "快存", 136f, 34f, 60f, 28f, CozyUiTheme.CardCream, 12,
                () => _ctrl.QuickSaveJson());
            CozyButton(_debugOverlay, "QuickLoad", "快读", 200f, 34f, 60f, 28f, CozyUiTheme.CardCream, 12,
                () => _ctrl.QuickLoadJson());
            CozyButton(_debugOverlay, "Speed5x", "5x", 264f, 34f, 60f, 28f, CozyUiTheme.CardCream, 12,
                () => _ctrl.SetSimSpeed(DevSpeedValue));

            _fpsText = Label(_debugOverlay, "Fps", "FPS --", 12f, 66f, width - 24f, 20f, 11, CozyUiTheme.SubtleText, TextAnchor.MiddleLeft);

            _debugOverlay.gameObject.SetActive(false); // dev layer: closed by default
        }

        // ---------------------------------------------------------------------
        // Panel state
        // ---------------------------------------------------------------------

        public void ToggleDebugOverlay()
        {
            if (_debugOverlay == null) return;
            bool open = !_debugOverlay.gameObject.activeSelf;
            _debugOverlay.gameObject.SetActive(open);
            if (!open) return;

            _fpsTimer = 0f;
            RefreshDevFreeBuildButton(_ctrl != null ? _ctrl.Economy : null);
        }

        private void ToggleSidePanel(int index)
        {
            if (index < 0 || index >= SidePanelCount) return;
            bool open = _openPanel != index;
            _openPanel = open ? index : -1;
            for (int i = 0; i < SidePanelCount; i++)
            {
                if (_sidePanels[i] != null) _sidePanels[i].gameObject.SetActive(i == _openPanel);
            }

            if (open) RefreshSidePanels(force: true);
        }

        private bool ShouldRefreshSlow()
        {
            return (_refreshCount % 5) == 0;
        }

        private void TickDebugOverlay(float dt)
        {
            if (_debugOverlay == null || !_debugOverlay.gameObject.activeSelf || _fpsText == null) return;
            if (dt > 0f) _fpsSmoothed = Mathf.Lerp(_fpsSmoothed <= 0f ? 1f / dt : _fpsSmoothed, 1f / dt, 0.12f);
            _fpsTimer -= dt;
            if (_fpsTimer > 0f) return;
            _fpsTimer = 0.25f;
            _fpsText.text = $"FPS {_fpsSmoothed:0}";
        }

        private void RefreshDevFreeBuildButton(TownEconomyManager eco)
        {
            if (eco == null || _freeBtnText == null) return;
            bool on = eco.FreeBuildMode;
            if (_freeBuildShownOnce && on == _shownFreeBuild) return;
            _freeBuildShownOnce = true;
            _shownFreeBuild = on;
            _freeBtnText.text = on ? "免费建造:开" : "免费建造:关";
            Color tint = on ? CozyUiTheme.HighlightHoney : CozyUiTheme.CardCream;
            SetTint(_freeBtnButton, tint);
            SetTint(_freeBtnImg, tint);
        }

        // ---------------------------------------------------------------------
        // Settings actions (existing save slot / AudioListener / QualitySettings / Screen)
        // ---------------------------------------------------------------------

        private void OnSettingsSave()
        {
            bool ok = SaveLoadManager.SaveToSlot(SaveLoadManager.QuicksaveSlot, null, out string message);
            _ctrl.Toast(message, !ok);
        }

        private void OnSettingsLoad()
        {
            bool ok = SaveLoadManager.TryLoadFromSlot(SaveLoadManager.QuicksaveSlot, out string message);
            _ctrl.Toast(message, !ok);
        }

        private void OnToggleFullscreen()
        {
            if (!Application.isPlaying)
            {
                _ctrl.Toast("全屏切换仅在运行时生效", true);
                return;
            }

            Screen.fullScreen = !Screen.fullScreen;
            _shownFullscreen = -1;
        }

        private void OnCycleQuality()
        {
            string[] names = QualitySettings.names;
            int count = names != null ? names.Length : 0;
            if (count <= 0)
            {
                _ctrl.Toast("当前工程没有可切换的画质档位", true);
                return;
            }

            int next = (QualitySettings.GetQualityLevel() + 1) % count;
            QualitySettings.SetQualityLevel(next, true);
            _shownQuality = -1;
        }

        // ---------------------------------------------------------------------
        // Roster actions
        // ---------------------------------------------------------------------

        private void OnRosterAssign(int idx)
        {
            var eco = _ctrl.Economy;
            var b = _rosterBuildingTargets[idx];
            if (eco == null || b == null) return;
            eco.TryPanelAssignWorker(b, false, out _);
            RefreshRoster();
        }

        private void OnRosterUnassign(int idx)
        {
            var eco = _ctrl.Economy;
            var b = _rosterBuildingTargets[idx];
            if (eco == null || b == null) return;
            eco.TryPanelUnassignWorker(b, out _);
            RefreshRoster();
        }

        private void OnRosterWorkerOff(int idx)
        {
            var eco = _ctrl.Economy;
            var w = _rosterWorkerTargets[idx];
            if (eco == null || w == null) return;
            eco.TryPanelUnassignSpecific(w, out _);
            RefreshRoster();
        }

        // ---------------------------------------------------------------------
        // Refresh
        // ---------------------------------------------------------------------

        private void RefreshSidePanels()
        {
            RefreshSidePanels(false);
        }

        private void RefreshSidePanels(bool force)
        {
            if (_openPanel < 0 || _openPanel >= SidePanelCount) return;
            switch (_openPanel)
            {
                case SidePanelWarehouse:
                    RefreshWarehouse();
                    break;
                case SidePanelRoster:
                    if (force || ShouldRefreshSlow()) RefreshRoster();
                    break;
                case SidePanelGoals:
                    if (force || ShouldRefreshSlow()) RefreshGoals();
                    break;
                case SidePanelSettings:
                    RefreshSettings();
                    break;
            }
        }

        private void RefreshWarehouse()
        {
            var eco = _ctrl.Economy;
            if (eco == null) return;

            for (int i = 0; i < ResourceInventory.ResourceCount; i++)
            {
                var type = (TownResourceType)i;
                int amount = eco.GetAmount(type);
                int capacity = eco.GetCapacity(type);
                int packed = amount * 100000 + Mathf.Clamp(capacity, 0, 99999);
                if (packed == _warehouseShown[i]) continue;
                _warehouseShown[i] = packed;
                _warehouseValues[i].text = $"{amount} / {capacity}";
            }
        }

        private void RefreshRoster()
        {
            var eco = _ctrl.Economy;
            if (eco == null)
            {
                _rosterBuildingHeader.text = "建筑岗位（经济系统未就绪）";
                _rosterWorkerHeader.text = "团子状态";
                for (int i = 0; i < RosterBuildingRows; i++) SetRosterBuildingRow(i, null);
                for (int i = 0; i < RosterWorkerRows; i++) SetRosterWorkerRow(i, null);
                _rosterFooter.text = string.Empty;
                return;
            }

            eco.GetOverviewBuildingRows(_overviewBuildings);
            eco.GetOverviewWorkerRows(_overviewWorkers);

            _rosterBuildingHeader.text = $"建筑岗位 {_overviewBuildings.Count}";
            for (int i = 0; i < RosterBuildingRows; i++)
            {
                SetRosterBuildingRow(i, i < _overviewBuildings.Count ? _overviewBuildings[i] : null);
            }

            _rosterWorkerHeader.text = $"团子状态 {_overviewWorkers.Count}";
            for (int i = 0; i < RosterWorkerRows; i++)
            {
                SetRosterWorkerRow(i, i < _overviewWorkers.Count ? _overviewWorkers[i] : null);
            }

            int hiddenBuildings = _overviewBuildings.Count - RosterBuildingRows;
            int hiddenWorkers = _overviewWorkers.Count - RosterWorkerRows;
            if (hiddenBuildings > 0 || hiddenWorkers > 0)
            {
                _rosterFooter.text = $"仅显示前 {RosterBuildingRows} 座建筑 / {RosterWorkerRows} 只团子";
            }
            else
            {
                _rosterFooter.text = "点 + / - 直接排班，团子可拖拽上岗";
            }
        }

        private void SetRosterBuildingRow(int index, OverviewBuildingRow row)
        {
            bool show = row != null && row.Building != null;
            _rosterBuildingBgs[index].SetActive(show);
            _rosterBuildingTexts[index].gameObject.SetActive(show);
            _rosterBuildingSlots[index].gameObject.SetActive(show);
            _rosterBuildingStatus[index].gameObject.SetActive(show);
            _rosterBuildingPlus[index].gameObject.SetActive(show);
            _rosterBuildingMinus[index].gameObject.SetActive(show);
            _rosterBuildingTargets[index] = show ? row.Building : null;
            if (!show) return;

            _rosterBuildingTexts[index].text = $"{row.DisplayName} Lv{row.Level}";
            _rosterBuildingSlots[index].text = $"{row.AssignedWorkerCount}/{row.MaxWorkers}";
            _rosterBuildingStatus[index].text = $"{row.StatusText} ×{row.EfficiencyMultiplier:0.0}";
        }

        private void SetRosterWorkerRow(int index, ITownWorkerInfo worker)
        {
            bool show = worker != null;
            _rosterWorkerBgs[index].SetActive(show);
            _rosterWorkerTexts[index].gameObject.SetActive(show);
            _rosterWorkerStates[index].gameObject.SetActive(show);
            _rosterWorkerWhere[index].gameObject.SetActive(show);
            _rosterWorkerOff[index].gameObject.SetActive(show);
            _rosterWorkerTargets[index] = show ? worker : null;
            if (!show) return;

            _rosterWorkerTexts[index].text = worker.DisplayName;
            _rosterWorkerStates[index].text = StateLabel(worker.AIStateName);
            var building = worker.AssignedBuilding;
            _rosterWorkerWhere[index].text = building != null ? building.DisplayName : "空闲";
            _rosterWorkerOff[index].interactable = building != null;
        }

        private void RefreshGoals()
        {
            var eco = _ctrl.Economy;
            if (eco == null) return;

            eco.GetStar1Goals(_goalScratch);
            int done = 0;
            for (int i = 0; i < _goalScratch.Count; i++)
            {
                if (_goalScratch[i].Done) done++;
            }

            _goalsTitle.text = $"{eco.CurrentStarLevel}★ 荒草小村";
            _goalsProgress.text = $"已完成 {done}/{_goalScratch.Count}";

            for (int i = 0; i < _goalRows.Length; i++)
            {
                bool show = i < _goalScratch.Count;
                _goalRows[i].SetActive(show);
                _goalBadges[i].gameObject.SetActive(show);
                _goalBadgeTexts[i].gameObject.SetActive(show);
                _goalLabels[i].gameObject.SetActive(show);
                _goalDetails[i].gameObject.SetActive(show);
                if (!show) continue;

                var goal = _goalScratch[i];
                _goalLabels[i].text = goal.Label;
                _goalDetails[i].text = goal.Detail;
                _goalBadgeTexts[i].text = goal.Done ? "完成" : "进行";
                _goalBadges[i].color = goal.Done ? CozyUiTheme.PositiveGreen : CozyUiTheme.HighlightHoney;
                _goalBadgeTexts[i].color = goal.Done ? CozyUiTheme.HeaderText : CozyUiTheme.InkText;
            }
        }

        private void RefreshSettings()
        {
            int volume = Mathf.RoundToInt(Mathf.Clamp01(AudioListener.volume) * 100f);
            if (volume != _shownVolumePercent)
            {
                _shownVolumePercent = volume;
                if (_volumeValue != null) _volumeValue.text = volume + "%";
                if (_volumeSlider != null && !Mathf.Approximately(_volumeSlider.value, volume / 100f)) _volumeSlider.SetValueWithoutNotify(volume / 100f);
            }

            int fullscreen = Screen.fullScreen ? 1 : 0;
            if (fullscreen != _shownFullscreen && _fullscreenText != null)
            {
                _shownFullscreen = fullscreen;
                _fullscreenText.text = fullscreen == 1 ? "全屏：开" : "全屏：关";
            }

            int level = QualitySettings.GetQualityLevel();
            if (level != _shownQuality && _qualityText != null)
            {
                _shownQuality = level;
                string[] names = QualitySettings.names; // native array: only read when the level changed
                string qualityName = names != null && level >= 0 && level < names.Length ? names[level] : "默认";
                _qualityText.text = "画质：" + qualityName;
            }
        }
    }
}
