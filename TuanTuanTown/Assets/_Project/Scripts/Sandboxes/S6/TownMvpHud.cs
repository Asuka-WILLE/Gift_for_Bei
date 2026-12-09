using System.Collections.Generic;
using System.Text;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.GridBuilding;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TuanTuanTown.Sandbox.S6
{
    /// <summary>
    /// Code-built uGUI (Screen Space - Camera) MVP HUD: top resource/population/1-star-goal bar, tools strip,
    /// build toolbar, building inspector with one-click +/- scheduling, toast feed and world-space floating text.
    /// Rendered through the scene camera so it also appears in automated URP review screenshots.
    /// </summary>
    public class TownMvpHud : MonoBehaviour
    {
        private const int MaxWorkerRows = 5;
        private const float ReferenceHeight = 1080f;

        private sealed class ToastEntry
        {
            public string Text;
            public bool Warning;
            public float Age;
        }

        private sealed class PopupEntry
        {
            public string Text;
            public bool Warning;
            public Vector3 World;
            public float Age;
        }

        private static readonly Color PanelColor = new Color(0.10f, 0.13f, 0.20f, 0.88f);
        private static readonly Color ChipColor = new Color(0.18f, 0.22f, 0.32f, 0.95f);
        private static readonly Color BtnColor = new Color(0.30f, 0.46f, 0.62f, 1f);
        private static readonly Color BtnGood = new Color(0.30f, 0.62f, 0.40f, 1f);
        private static readonly Color BtnBad = new Color(0.66f, 0.34f, 0.34f, 1f);
        private static readonly Color BtnActive = new Color(0.92f, 0.74f, 0.26f, 1f);

        private TownMvpController _ctrl;
        private Canvas _canvas;
        private RectTransform _canvasRect;
        private Font _font;
        private bool _built;
        private bool _eventsBound;
        private bool _visible = true;
        private float _refreshTimer;

        private RectTransform _topBar;
        private RectTransform _toolStrip;
        private RectTransform _bottomBar;
        private RectTransform _inspector;
        private readonly List<RectTransform> _blockRects = new List<RectTransform>(4);

        private readonly Text[] _resTexts = new Text[4];
        private readonly Image[] _resChips = new Image[4];
        private readonly float[] _resPulse = new float[4];
        private Text _popText;
        private Text _goalText;
        private Text _freeBtnText;
        private Image _freeBtnImg;
        private readonly Image[] _speedImgs = new Image[3];
        private static readonly float[] SpeedValues = { 1f, 2f, 5f };

        private readonly Image[] _buildBtnImgs = new Image[TownMvpController.BuildableIds.Length];
        private readonly Text[] _buildBtnTexts = new Text[TownMvpController.BuildableIds.Length];
        private Image _roadCobbleImg;
        private Image _roadBrickImg;
        private Image _demolishImg;
        private Image _grabImg;

        private readonly List<ToastEntry> _toasts = new List<ToastEntry>(6);
        private readonly Text[] _toastTexts = new Text[4];
        private readonly List<PopupEntry> _popups = new List<PopupEntry>(16);
        private readonly Text[] _popupTexts = new Text[14];

        // Inspector widgets
        private Text _insTitle;
        private Text _insInfo;
        private Image _insBarFill;
        private Text _insWorkersHeader;
        private readonly Text[] _workerRowTexts = new Text[MaxWorkerRows];
        private readonly Button[] _workerRowButtons = new Button[MaxWorkerRows];
        private readonly ITownWorkerInfo[] _workerRowTargets = new ITownWorkerInfo[MaxWorkerRows];
        private Button _btnAssignIdle;
        private Button _btnAssignAny;
        private Button _btnUnassign;
        private Button _btnUpgrade;
        private Text _btnUpgradeText;
        private Button _btnRelocate;
        private Button _btnDemolish;
        private readonly Button[] _variantBtns = new Button[4];
        private readonly Image[] _variantImgs = new Image[4];
        private Button _btnRecruit;
        private Text _btnRecruitText;
        private Button _btnRally;
        private Text _goalListText;
        private GameObject _plazaExtras;
        private GameObject _variantRow;

        private readonly List<ITownWorkerInfo> _workerScratch = new List<ITownWorkerInfo>(8);
        private readonly List<MilestoneGoalEntry> _goalScratch = new List<MilestoneGoalEntry>(4);
        private readonly StringBuilder _sb = new StringBuilder(256);

        public bool IsBuilt => _built;
        public bool IsVisible => _visible;
        public Canvas HudCanvas => _canvas;
        public bool InspectorVisible => _inspector != null && _inspector.gameObject.activeSelf;
        public IReadOnlyList<RectTransform> BlockRects => _blockRects;
        public int ToastCount => _toasts.Count;
        public int PopupCount => _popups.Count;

        // ---------------------------------------------------------------------
        // Build
        // ---------------------------------------------------------------------

        public void EnsureBuilt(TownMvpController controller)
        {
            _ctrl = controller;
            if (_built)
            {
                BindCamera();
                return;
            }

            _font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Arial" }, 32);

            var existing = transform.Find("MVP_HUD_Canvas");
            if (existing != null)
            {
                if (Application.isPlaying) Destroy(existing.gameObject);
                else DestroyImmediate(existing.gameObject);
            }

            var canvasGo = new GameObject("MVP_HUD_Canvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.planeDistance = 1f;
            _canvas.sortingOrder = 10;
            _canvasRect = canvasGo.GetComponent<RectTransform>();

            BuildTopBar(canvasGo.transform);
            BuildToolStrip(canvasGo.transform);
            BuildBottomBar(canvasGo.transform);
            BuildToasts(canvasGo.transform);
            BuildInspector(canvasGo.transform);
            BuildPopups(canvasGo.transform);

            _blockRects.Clear();
            _blockRects.Add(_topBar);
            _blockRects.Add(_toolStrip);
            _blockRects.Add(_bottomBar);
            _blockRects.Add(_inspector);

            if (EventSystem.current == null && FindObjectOfType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                es.transform.SetParent(transform, false);
            }

            _built = true;
            BindEvents();
            BindCamera();
            Refresh();
        }

        private void BindCamera()
        {
            if (_canvas == null) return;
            UnityEngine.Camera cam = null;
            if (_ctrl != null && _ctrl.CameraController != null) cam = _ctrl.CameraController.ControlledCamera;
            if (cam == null) cam = UnityEngine.Camera.main;
            if (cam != null)
            {
                _canvas.worldCamera = cam;
                _canvas.scaleFactor = Mathf.Max(0.3f, cam.pixelHeight / ReferenceHeight);
            }
        }

        private Text MakeText(Transform parent, string name, string text, int fontSize, Color color, TextAnchor align, bool outline = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = _font;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (outline)
            {
                var o = go.AddComponent<Outline>();
                o.effectColor = new Color(0f, 0f, 0f, 0.85f);
                o.effectDistance = new Vector2(2f, -2f);
            }
            return t;
        }

        private static Image MakeImage(Transform parent, string name, Color color, bool raycast)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        private Button MakeButton(Transform parent, string name, string label, int fontSize, Color color, UnityAction onClick, out Image img, out Text txt)
        {
            img = MakeImage(parent, name, color, true);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            if (onClick != null) btn.onClick.AddListener(onClick);
            txt = MakeText(img.transform, "Label", label, fontSize, Color.white, TextAnchor.MiddleCenter);
            Stretch(txt.rectTransform, 4f);
            return btn;
        }

        private static void Place(RectTransform rt, float x, float yDown, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -yDown);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static void Stretch(RectTransform rt, float pad)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
        }

        private void BuildTopBar(Transform parent)
        {
            var bar = MakeImage(parent, "TopBar", PanelColor, true);
            _topBar = bar.rectTransform;
            _topBar.anchorMin = new Vector2(0f, 1f);
            _topBar.anchorMax = new Vector2(1f, 1f);
            _topBar.pivot = new Vector2(0.5f, 1f);
            _topBar.anchoredPosition = Vector2.zero;
            _topBar.sizeDelta = new Vector2(0f, 76f);

            Color[] chipTints =
            {
                new Color(0.55f, 0.38f, 0.22f, 0.95f),
                new Color(0.70f, 0.58f, 0.20f, 0.95f),
                new Color(0.78f, 0.45f, 0.52f, 0.95f),
                new Color(0.76f, 0.62f, 0.16f, 0.95f)
            };

            for (int i = 0; i < 4; i++)
            {
                var chip = MakeImage(_topBar, "Chip_" + (TownResourceType)i, chipTints[i], false);
                Place(chip.rectTransform, 16f + i * 262f, 12f, 252f, 52f);
                _resChips[i] = chip;
                var t = MakeText(chip.transform, "Text", "", 30, Color.white, TextAnchor.MiddleCenter, outline: true);
                Stretch(t.rectTransform, 4f);
                _resTexts[i] = t;
            }

            var pop = MakeImage(_topBar, "Chip_Pop", ChipColor, false);
            Place(pop.rectTransform, 16f + 4 * 262f, 12f, 220f, 52f);
            _popText = MakeText(pop.transform, "Text", "", 30, new Color(0.75f, 0.95f, 1f), TextAnchor.MiddleCenter, outline: true);
            Stretch(_popText.rectTransform, 4f);

            var goal = MakeImage(_topBar, "Chip_Goal", ChipColor, false);
            Place(goal.rectTransform, 16f + 4 * 262f + 232f, 12f, 280f, 52f);
            _goalText = MakeText(goal.transform, "Text", "", 28, new Color(1f, 0.92f, 0.55f), TextAnchor.MiddleCenter, outline: true);
            Stretch(_goalText.rectTransform, 4f);
        }

        private void BuildToolStrip(Transform parent)
        {
            var strip = MakeImage(parent, "ToolStrip", new Color(0.10f, 0.13f, 0.20f, 0.78f), true);
            _toolStrip = strip.rectTransform;
            _toolStrip.anchorMin = new Vector2(1f, 1f);
            _toolStrip.anchorMax = new Vector2(1f, 1f);
            _toolStrip.pivot = new Vector2(1f, 1f);
            _toolStrip.anchoredPosition = new Vector2(-8f, -82f);
            _toolStrip.sizeDelta = new Vector2(760f, 50f);

            float x = 6f;
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var b = MakeButton(_toolStrip, "Speed" + i, $"{SpeedValues[i]:0}x", 24, BtnColor,
                    () => _ctrl.SetSimSpeed(SpeedValues[idx]), out var img, out _);
                Place(b.GetComponent<RectTransform>(), x, 5f, 62f, 40f);
                _speedImgs[i] = img;
                x += 68f;
            }

            var free = MakeButton(_toolStrip, "FreeBuild", "免费建造:关", 22, BtnColor, () => _ctrl.ToggleFreeBuild(), out _freeBtnImg, out _freeBtnText);
            Place(free.GetComponent<RectTransform>(), x, 5f, 150f, 40f);
            x += 156f;

            var save = MakeButton(_toolStrip, "Save", "存档", 24, BtnColor, () => _ctrl.QuickSaveJson(), out _, out _);
            Place(save.GetComponent<RectTransform>(), x, 5f, 70f, 40f);
            x += 76f;

            var load = MakeButton(_toolStrip, "Load", "读档", 24, BtnColor, () => _ctrl.QuickLoadJson(), out _, out _);
            Place(load.GetComponent<RectTransform>(), x, 5f, 70f, 40f);
            x += 76f;

            var home = MakeButton(_toolStrip, "Home", "视角(H)", 22, BtnColor, () => _ctrl.ResetCameraHome(), out _, out _);
            Place(home.GetComponent<RectTransform>(), x, 5f, 96f, 40f);
            x += 102f;

            var recruit = MakeButton(_toolStrip, "QuickRecruit", "招募", 24, BtnGood, () =>
            {
                _ctrl.RecruitNewTuanzi(out _, out _);
            }, out _, out _);
            Place(recruit.GetComponent<RectTransform>(), x, 5f, 70f, 40f);
        }

        private void BuildBottomBar(Transform parent)
        {
            var bar = MakeImage(parent, "BottomBar", PanelColor, true);
            _bottomBar = bar.rectTransform;
            _bottomBar.anchorMin = new Vector2(0f, 0f);
            _bottomBar.anchorMax = new Vector2(1f, 0f);
            _bottomBar.pivot = new Vector2(0.5f, 0f);
            _bottomBar.anchoredPosition = Vector2.zero;
            _bottomBar.sizeDelta = new Vector2(0f, 108f);

            float x = 16f;
            for (int i = 0; i < TownMvpController.BuildableIds.Length; i++)
            {
                string id = TownMvpController.BuildableIds[i];
                var b = MakeButton(_bottomBar, "Build_" + id, id, 24, BtnColor, () => _ctrl.BeginPlaceBuilding(id), out var img, out var txt);
                Place(b.GetComponent<RectTransform>(), x, 10f, 236f, 88f);
                _buildBtnImgs[i] = img;
                _buildBtnTexts[i] = txt;
                x += 244f;
            }

            x += 10f;
            var cobble = MakeButton(_bottomBar, "RoadCobble", "石子路", 26, BtnColor, () => _ctrl.BeginPlaceRoad("Cobble"), out _roadCobbleImg, out _);
            Place(cobble.GetComponent<RectTransform>(), x, 10f, 140f, 88f);
            x += 148f;
            var brick = MakeButton(_bottomBar, "RoadBrick", "暖砖路", 26, BtnColor, () => _ctrl.BeginPlaceRoad("WarmBrick"), out _roadBrickImg, out _);
            Place(brick.GetComponent<RectTransform>(), x, 10f, 140f, 88f);
            x += 148f;
            var demo = MakeButton(_bottomBar, "Demolish", "拆除\n返还50%", 24, BtnBad, () => _ctrl.BeginDemolish(), out _demolishImg, out _);
            Place(demo.GetComponent<RectTransform>(), x, 10f, 140f, 88f);
            x += 148f;
            var grab = MakeButton(_bottomBar, "GrabMode", "抓手\n选择", 24, BtnGood, () => _ctrl.EnterGrabMode(), out _grabImg, out _);
            Place(grab.GetComponent<RectTransform>(), x, 10f, 140f, 88f);
        }

        private void BuildToasts(Transform parent)
        {
            for (int i = 0; i < _toastTexts.Length; i++)
            {
                var t = MakeText(parent, "Toast" + i, "", 25, Color.white, TextAnchor.UpperCenter, outline: true);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                var rt = t.rectTransform;
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(-120f, -92f - i * 42f);
                rt.sizeDelta = new Vector2(960f, 38f);
                _toastTexts[i] = t;
            }
        }

        private void BuildPopups(Transform parent)
        {
            for (int i = 0; i < _popupTexts.Length; i++)
            {
                var t = MakeText(parent, "Popup" + i, "", 38, Color.white, TextAnchor.MiddleCenter, outline: true);
                var rt = t.rectTransform;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(520f, 52f);
                t.gameObject.SetActive(false);
                _popupTexts[i] = t;
            }
        }

        private void BuildInspector(Transform parent)
        {
            var panel = MakeImage(parent, "BuildingInspector", PanelColor, true);
            _inspector = panel.rectTransform;
            _inspector.anchorMin = new Vector2(1f, 1f);
            _inspector.anchorMax = new Vector2(1f, 1f);
            _inspector.pivot = new Vector2(1f, 1f);
            _inspector.anchoredPosition = new Vector2(-10f, -138f);
            _inspector.sizeDelta = new Vector2(420f, 724f);

            _insTitle = MakeText(_inspector, "Title", "", 30, new Color(1f, 0.92f, 0.55f), TextAnchor.MiddleLeft, outline: true);
            Place(_insTitle.rectTransform, 12f, 6f, 396f, 40f);

            _insInfo = MakeText(_inspector, "Info", "", 21, Color.white, TextAnchor.UpperLeft);
            Place(_insInfo.rectTransform, 12f, 50f, 396f, 132f);

            var barBg = MakeImage(_inspector, "BarBg", new Color(0.04f, 0.05f, 0.08f, 0.9f), false);
            Place(barBg.rectTransform, 12f, 184f, 396f, 14f);
            _insBarFill = MakeImage(barBg.transform, "Fill", new Color(0.46f, 0.88f, 0.52f, 1f), false);
            _insBarFill.rectTransform.anchorMin = new Vector2(0f, 0f);
            _insBarFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            _insBarFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            _insBarFill.rectTransform.offsetMin = Vector2.zero;
            _insBarFill.rectTransform.offsetMax = Vector2.zero;

            _insWorkersHeader = MakeText(_inspector, "WorkersHeader", "", 24, new Color(0.75f, 0.95f, 1f), TextAnchor.MiddleLeft);
            Place(_insWorkersHeader.rectTransform, 12f, 202f, 396f, 30f);

            for (int i = 0; i < MaxWorkerRows; i++)
            {
                int idx = i;
                var t = MakeText(_inspector, "WorkerRow" + i, "", 20, Color.white, TextAnchor.MiddleLeft);
                Place(t.rectTransform, 12f, 234f + i * 31f, 310f, 29f);
                _workerRowTexts[i] = t;

                var b = MakeButton(_inspector, "WorkerOff" + i, "下岗", 20, BtnBad, () => OnWorkerRowUnassign(idx), out _, out _);
                Place(b.GetComponent<RectTransform>(), 330f, 234f + i * 31f, 78f, 28f);
                _workerRowButtons[i] = b;
            }

            _btnAssignIdle = MakeButton(_inspector, "AssignIdle", "+ 空闲团子", 22, BtnGood, OnAssignIdle, out _, out _);
            Place(_btnAssignIdle.GetComponent<RectTransform>(), 12f, 394f, 128f, 44f);
            _btnAssignAny = MakeButton(_inspector, "AssignAny", "+ 他岗调派", 22, BtnColor, OnAssignAny, out _, out _);
            Place(_btnAssignAny.GetComponent<RectTransform>(), 146f, 394f, 128f, 44f);
            _btnUnassign = MakeButton(_inspector, "Unassign", "- 撤回1人", 22, BtnBad, OnUnassign, out _, out _);
            Place(_btnUnassign.GetComponent<RectTransform>(), 280f, 394f, 128f, 44f);

            _btnUpgrade = MakeButton(_inspector, "Upgrade", "升级", 20, BtnColor, OnUpgrade, out _, out _btnUpgradeText);
            Place(_btnUpgrade.GetComponent<RectTransform>(), 12f, 444f, 180f, 44f);
            _btnRelocate = MakeButton(_inspector, "Relocate", "免费搬迁", 22, BtnColor, OnRelocate, out _, out _);
            Place(_btnRelocate.GetComponent<RectTransform>(), 198f, 444f, 104f, 44f);
            _btnDemolish = MakeButton(_inspector, "DemolishSel", "拆除50%", 22, BtnBad, OnDemolish, out _, out _);
            Place(_btnDemolish.GetComponent<RectTransform>(), 308f, 444f, 100f, 44f);

            var variantRowGo = new GameObject("VariantRow", typeof(RectTransform));
            variantRowGo.transform.SetParent(_inspector, false);
            Place((RectTransform)variantRowGo.transform, 12f, 494f, 396f, 38f);
            _variantRow = variantRowGo;
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var b = MakeButton(variantRowGo.transform, "Variant" + i, "款式" + (char)('A' + i), 20, BtnColor, () => OnVariant(idx), out var vimg, out _);
                Place(b.GetComponent<RectTransform>(), i * 100f, 0f, 94f, 36f);
                _variantBtns[i] = b;
                _variantImgs[i] = vimg;
            }

            var extras = new GameObject("PlazaExtras", typeof(RectTransform));
            extras.transform.SetParent(_inspector, false);
            Place((RectTransform)extras.transform, 12f, 538f, 396f, 176f);
            _plazaExtras = extras;

            _btnRecruit = MakeButton(extras.transform, "Recruit", "招募新团子", 21, BtnGood, OnRecruit, out _, out _btnRecruitText);
            Place(_btnRecruit.GetComponent<RectTransform>(), 0f, 0f, 252f, 44f);
            _btnRally = MakeButton(extras.transform, "Rally", "全镇集合鼓舞", 21, BtnColor, OnRally, out _, out _);
            Place(_btnRally.GetComponent<RectTransform>(), 258f, 0f, 138f, 44f);
            _goalListText = MakeText(extras.transform, "Goals", "", 20, Color.white, TextAnchor.UpperLeft);
            Place(_goalListText.rectTransform, 0f, 50f, 396f, 126f);

            _inspector.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------------
        // Inspector button handlers
        // ---------------------------------------------------------------------

        private PlacedBuildingInstance Selected => _ctrl != null && _ctrl.GridBuilding != null ? _ctrl.GridBuilding.SelectedBuilding : null;

        private void OnAssignIdle()
        {
            var b = Selected;
            if (b != null) _ctrl.PanelAssign(b, false, out _);
        }

        private void OnAssignAny()
        {
            var b = Selected;
            if (b != null) _ctrl.PanelAssign(b, true, out _);
        }

        private void OnUnassign()
        {
            var b = Selected;
            if (b != null) _ctrl.PanelUnassign(b, out _);
        }

        private void OnWorkerRowUnassign(int idx)
        {
            var w = _workerRowTargets[idx];
            if (w != null && _ctrl.Economy != null) _ctrl.Economy.TryPanelUnassignSpecific(w, out _);
        }

        private void OnUpgrade()
        {
            var b = Selected;
            if (b != null) _ctrl.PanelUpgrade(b, out _);
        }

        private void OnRelocate()
        {
            var b = Selected;
            if (b != null) _ctrl.PanelRelocate(b);
        }

        private void OnDemolish()
        {
            var b = Selected;
            if (b != null) _ctrl.PanelDemolish(b);
        }

        private void OnVariant(int idx)
        {
            var b = Selected;
            if (b != null) _ctrl.PanelSetVariant(b, idx);
        }

        private void OnRecruit()
        {
            _ctrl.RecruitNewTuanzi(out _, out _);
        }

        private void OnRally()
        {
            var b = Selected;
            if (b != null) _ctrl.PanelRally(b, out _);
        }

        // ---------------------------------------------------------------------
        // Events
        // ---------------------------------------------------------------------

        public void BindEvents()
        {
            if (_eventsBound) return;
            _eventsBound = true;
            EventBus.Subscribe<EconomyActionFeedbackEvent>(OnFeedback);
            EventBus.Subscribe<ResourceChangedEvent>(OnResourceChanged);
            EventBus.Subscribe<TuanziConsumedFoodEvent>(OnFoodConsumed);
            EventBus.Subscribe<MilestoneGoalUpdatedEvent>(OnGoalUpdated);
            EventBus.Subscribe<WorkforceAssignmentChangedEvent>(OnAssignmentChanged);
        }

        public void UnbindEvents()
        {
            if (!_eventsBound) return;
            _eventsBound = false;
            EventBus.Unsubscribe<EconomyActionFeedbackEvent>(OnFeedback);
            EventBus.Unsubscribe<ResourceChangedEvent>(OnResourceChanged);
            EventBus.Unsubscribe<TuanziConsumedFoodEvent>(OnFoodConsumed);
            EventBus.Unsubscribe<MilestoneGoalUpdatedEvent>(OnGoalUpdated);
            EventBus.Unsubscribe<WorkforceAssignmentChangedEvent>(OnAssignmentChanged);
        }

        private void OnEnable()
        {
            BindEvents();
        }

        private void OnDisable()
        {
            UnbindEvents();
        }

        private void OnDestroy()
        {
            UnbindEvents();
        }

        public void PushToast(string text, bool warning)
        {
            if (string.IsNullOrEmpty(text)) return;
            _toasts.Insert(0, new ToastEntry { Text = text, Warning = warning, Age = 0f });
            while (_toasts.Count > _toastTexts.Length) _toasts.RemoveAt(_toasts.Count - 1);
        }

        public void PushPopup(string text, bool warning, Vector3 world)
        {
            if (string.IsNullOrEmpty(text)) return;
            _popups.Add(new PopupEntry { Text = text, Warning = warning, World = world, Age = 0f });
            while (_popups.Count > _popupTexts.Length) _popups.RemoveAt(0);
        }

        private void OnFeedback(EconomyActionFeedbackEvent e)
        {
            if (e.HasWorldPosition)
            {
                PushPopup(e.Message, e.IsWarning, e.WorldPosition);
                if (e.IsWarning) PushToast(e.Message, true);
            }
            else
            {
                PushToast(e.Message, e.IsWarning);
            }
        }

        private void OnResourceChanged(ResourceChangedEvent e)
        {
            int index = (int)e.Resource;
            if (e.Delta != 0 && (uint)index < (uint)_resPulse.Length) _resPulse[index] = 0.6f;
        }

        private void OnFoodConsumed(TuanziConsumedFoodEvent e)
        {
            if (e.TuanziObject == null) return;
            Vector3 pos = e.TuanziObject.transform.position + Vector3.up * 2.4f;
            if (e.FallbackDryRation) PushPopup("啃干粮…(面包不足)", true, pos);
            else
            {
                string food = e.FoodType == TownResourceType.Bread ? "面包" : ResourceAmount.GetDisplayName(e.FoodType);
                PushPopup($"-{e.AmountConsumed} {food}  好吃!", false, pos);
            }
        }

        private void OnGoalUpdated(MilestoneGoalUpdatedEvent e)
        {
            if (e.AllCompleted) PushToast("1★ 荒草小村 目标全部达成！", false);
        }

        private void OnAssignmentChanged(WorkforceAssignmentChangedEvent e)
        {
            if (e.WorkerObject == null || e.NewBuildingObject == null) return;
            string src = e.Source == "DropZone" ? "手抓" : (e.Source == "Panel" ? "面板" : "指派");
            var facade = e.WorkerObject.GetComponent<TuanTuanTown.TuanziVisual.TuanziVisualFacade>();
            string who = facade != null ? facade.DisplayName : e.WorkerObject.name;
            var tb = e.NewBuildingObject.GetComponent<ITownBuilding>();
            string where = tb != null ? tb.DisplayName : e.NewBuildingObject.name;
            PushToast($"[{src}] {who} → {where}", false);
        }

        // ---------------------------------------------------------------------
        // Per-frame
        // ---------------------------------------------------------------------

        private void Update()
        {
            if (!_built || !Application.isPlaying) return;
            Tick(Time.unscaledDeltaTime);
        }

        public void ToggleVisible()
        {
            _visible = !_visible;
            if (_canvas != null) _canvas.enabled = _visible;
        }

        public void SetVisible(bool visible)
        {
            _visible = visible;
            if (_canvas != null) _canvas.enabled = visible;
        }

        public bool IsPointOverUi(Vector2 screenPos)
        {
            if (!_built || !_visible || _canvas == null) return false;
            var cam = _canvas.worldCamera;
            for (int i = 0; i < _blockRects.Count; i++)
            {
                var rt = _blockRects[i];
                if (rt == null || !rt.gameObject.activeInHierarchy) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, cam)) return true;
            }
            return false;
        }

        /// <summary>Advances toasts/popups and refreshes widget state (also callable from EditMode review).</summary>
        public void Tick(float dt)
        {
            if (!_built) return;
            BindCamera();

            for (int i = 0; i < _resPulse.Length; i++)
            {
                if (_resPulse[i] > 0f) _resPulse[i] = Mathf.Max(0f, _resPulse[i] - dt);
            }

            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                _toasts[i].Age += dt;
                if (_toasts[i].Age > 4.2f) _toasts.RemoveAt(i);
            }

            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                _popups[i].Age += dt;
                if (_popups[i].Age > 1.9f) _popups.RemoveAt(i);
            }

            _refreshTimer -= dt;
            if (_refreshTimer <= 0f)
            {
                _refreshTimer = 0.1f;
                Refresh();
            }

            RenderToasts();
            RenderPopups();
        }

        private void RenderToasts()
        {
            for (int i = 0; i < _toastTexts.Length; i++)
            {
                var t = _toastTexts[i];
                if (i < _toasts.Count)
                {
                    var e = _toasts[i];
                    float alpha = Mathf.Clamp01((4.2f - e.Age) / 0.8f);
                    t.text = e.Text;
                    var c = e.Warning ? new Color(1f, 0.55f, 0.50f) : new Color(0.80f, 1f, 0.84f);
                    c.a = alpha;
                    t.color = c;
                    t.enabled = true;
                }
                else
                {
                    t.enabled = false;
                }
            }
        }

        private void RenderPopups()
        {
            var cam = _canvas != null ? _canvas.worldCamera : null;
            for (int i = 0; i < _popupTexts.Length; i++)
            {
                var t = _popupTexts[i];
                if (i >= _popups.Count || cam == null)
                {
                    if (t.gameObject.activeSelf) t.gameObject.SetActive(false);
                    continue;
                }

                var p = _popups[i];
                Vector3 world = p.World + Vector3.up * (p.Age * 0.9f);
                Vector3 sp = cam.WorldToScreenPoint(world);
                if (sp.z <= 0f)
                {
                    t.gameObject.SetActive(false);
                    continue;
                }

                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, sp, cam, out Vector2 local))
                {
                    t.rectTransform.anchoredPosition = local;
                }

                float alpha = Mathf.Clamp01((1.9f - p.Age) / 0.5f);
                var col = p.Warning ? new Color(1f, 0.62f, 0.55f) : new Color(1f, 0.95f, 0.55f);
                col.a = alpha;
                t.color = col;
                t.text = p.Text;
                t.gameObject.SetActive(true);
            }
        }

        // ---------------------------------------------------------------------
        // Refresh
        // ---------------------------------------------------------------------

        public void Refresh()
        {
            if (!_built || _ctrl == null) return;
            RefreshTop();
            RefreshBottom();
            RefreshInspector();
        }

        private void RefreshTop()
        {
            var eco = _ctrl.Economy;
            if (eco == null) return;

            string[] names = { "原木", "小麦", "面包", "金币" };
            for (int i = 0; i < 4; i++)
            {
                var r = (TownResourceType)i;
                int amt = eco.GetAmount(r);
                int cap = eco.GetCapacity(r);
                _resTexts[i].text = r == TownResourceType.Gold ? $"{names[i]} {amt}" : $"{names[i]} {amt}/{cap}";
                _resTexts[i].color = _resPulse[i] > 0f ? new Color(1f, 1f, 0.55f) : Color.white;
                _resChips[i].rectTransform.localScale = Vector3.one * (1f + Mathf.Clamp01(_resPulse[i] / 0.6f) * 0.06f);
            }

            int pop = eco.CurrentPopulation;
            int pcap = eco.PopulationCapacity;
            _popText.text = $"人口 {pop}/{pcap}";
            _popText.color = pop >= pcap ? new Color(1f, 0.82f, 0.5f) : new Color(0.75f, 0.95f, 1f);

            int done = eco.CountGoalsDone();
            _goalText.text = $"1★ 目标 {done}/4";

            _freeBtnText.text = eco.FreeBuildMode ? "免费建造:开" : "免费建造:关";
            _freeBtnImg.color = eco.FreeBuildMode ? BtnActive : BtnColor;

            for (int i = 0; i < _speedImgs.Length; i++)
            {
                _speedImgs[i].color = Mathf.Approximately(_ctrl.SimSpeed, SpeedValues[i]) ? BtnActive : BtnColor;
            }
        }

        private void RefreshBottomButtonColor(Image img, bool active, Color normal)
        {
            img.color = active ? BtnActive : normal;
        }

        private void RefreshBottom()
        {
            var eco = _ctrl.Economy;
            var gb = _ctrl.GridBuilding;
            var mode = gb != null ? gb.CurrentMode : BuildToolMode.None;
            string activeId = gb != null && gb.ActiveBuildingDef != null ? gb.ActiveBuildingDef.buildingId : null;

            for (int i = 0; i < TownMvpController.BuildableIds.Length; i++)
            {
                string id = TownMvpController.BuildableIds[i];
                string name = id;
                if (gb != null && gb.Catalog != null)
                {
                    var def = gb.Catalog.FindBuilding(id);
                    if (def != null) name = def.displayName;
                }

                string costLine = "—";
                bool afford = true;
                if (eco != null)
                {
                    if (eco.FreeBuildMode)
                    {
                        costLine = "免费 (沙盒)";
                    }
                    else
                    {
                        var cost = eco.GetBuildCost(id, 1);
                        costLine = ResourceInventory.FormatCosts(cost);
                        afford = eco.Inventory.HasEnough(cost);
                    }
                }

                _buildBtnTexts[i].text = $"{name}\n<size=19>{costLine}</size>";
                bool active = mode == BuildToolMode.PlaceBuilding && activeId == id;
                _buildBtnImgs[i].color = active ? BtnActive : (afford ? BtnGood : BtnBad);
            }

            RefreshBottomButtonColor(_roadCobbleImg, mode == BuildToolMode.PlaceRoad && gb.ActiveRoadStyle != null && gb.ActiveRoadStyle.styleId == "Cobble", BtnColor);
            RefreshBottomButtonColor(_roadBrickImg, mode == BuildToolMode.PlaceRoad && gb.ActiveRoadStyle != null && gb.ActiveRoadStyle.styleId == "WarmBrick", BtnColor);
            RefreshBottomButtonColor(_demolishImg, mode == BuildToolMode.Demolish, BtnBad);
            RefreshBottomButtonColor(_grabImg, mode == BuildToolMode.None, BtnGood);
        }

        private void RefreshInspector()
        {
            var sel = Selected;
            bool show = sel != null && _visible;
            if (_inspector.gameObject.activeSelf != show) _inspector.gameObject.SetActive(show);
            if (!show) return;

            var eco = _ctrl.Economy;
            var def = sel.Definition;
            var rule = eco != null && eco.Config != null ? eco.Config.FindRule(sel.BuildingId) : null;
            var state = eco != null ? eco.GetProductionState(sel) : null;

            string variantName = ((BuildingVariant)sel.CurrentVariant).ToString();
            string constructing = sel.IsConstructed ? string.Empty : $"  <color=#FFD36B>[施工中 {sel.ConstructionProgress * 100f:0}%]</color>";
            _insTitle.text = $"{sel.DisplayName}  Lv{sel.CurrentLevel}·{variantName}{constructing}";

            int max = eco != null ? eco.GetMaxWorkers(sel) : 0;
            if (eco != null) eco.GetBuildingWorkers(sel, _workerScratch);
            else _workerScratch.Clear();

            _sb.Length = 0;
            if (rule != null && rule.hasRecipe)
            {
                _sb.Append("配方: ");
                if (rule.inputs != null && rule.inputs.Length > 0) _sb.Append(ResourceInventory.FormatCosts(rule.inputs)).Append(" → ");
                _sb.Append(ResourceInventory.FormatCosts(rule.outputs)).Append($"  /{rule.cycleSeconds:0.#}s\n");
                if (state != null)
                {
                    _sb.Append($"进度 {state.CycleProgress * 100f:0}%  效率 x{state.CombinedEfficiencyMultiplier:0.00}  约 {state.LastOutputPerMinute:0.0}/分\n");
                    _sb.Append($"状态: {state.StatusText}\n");
                }
            }
            else if (rule != null && rule.populationCapBonus > 0)
            {
                int bonus = rule.GetPopulationBonus(sel.CurrentLevel);
                _sb.Append($"提供人口上限 +{bonus}   回体力加成 +{15 * (sel.CurrentLevel - 1)}%\n");
                _sb.Append($"当前人口 {eco.CurrentPopulation}/{eco.PopulationCapacity}\n");
            }
            else
            {
                _sb.Append("该建筑暂无产出配方\n");
            }

            if (sel.BuildingId == "B_CozyBakery" && eco != null)
            {
                _sb.Append($"面包库存 {eco.GetAmount(TownResourceType.Bread)} · 已供餐 {eco.TotalMealsConsumed} 次 · 干粮 {eco.TotalFallbackRations} 次\n");
            }

            _sb.Append($"岗位 {_workerScratch.Count}/{max}");
            _insInfo.text = _sb.ToString();

            float progress = state != null ? state.CycleProgress : (sel.IsConstructed ? 0f : sel.ConstructionProgress);
            _insBarFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);

            _insWorkersHeader.text = $"在岗团子 {_workerScratch.Count}/{max}";
            for (int i = 0; i < MaxWorkerRows; i++)
            {
                if (i < _workerScratch.Count)
                {
                    var w = _workerScratch[i];
                    _workerRowTargets[i] = w;
                    _workerRowTexts[i].text = $"{w.DisplayName} · {StateLabel(w.AIStateName)} ×{w.WorkEfficiencyMultiplier:0.0}";
                    _workerRowTexts[i].gameObject.SetActive(true);
                    _workerRowButtons[i].gameObject.SetActive(true);
                }
                else
                {
                    _workerRowTargets[i] = null;
                    _workerRowTexts[i].gameObject.SetActive(false);
                    _workerRowButtons[i].gameObject.SetActive(false);
                }
            }

            if (_workerScratch.Count > MaxWorkerRows)
            {
                _insWorkersHeader.text += $"  (仅显示前{MaxWorkerRows}个)";
            }

            if (eco != null && def != null)
            {
                bool canUp = sel.CurrentLevel < 4;
                string upCost = canUp
                    ? (eco.FreeBuildMode ? "免费" : ResourceInventory.FormatCosts(eco.GetUpgradeCost(sel.BuildingId, sel.CurrentLevel, sel.CurrentLevel + 1)))
                    : "已满级";
                _btnUpgradeText.text = canUp ? $"升级 Lv{sel.CurrentLevel + 1}\n<size=16>{upCost}</size>" : "已满级";
            }

            for (int i = 0; i < 4; i++)
            {
                _variantImgs[i].color = i == sel.CurrentVariant ? BtnActive : BtnColor;
            }

            bool isPlaza = sel.BuildingId == "B_TownPlaza";
            if (_plazaExtras.activeSelf != isPlaza) _plazaExtras.SetActive(isPlaza);
            if (isPlaza && eco != null)
            {
                _btnRecruitText.text = $"招募新团子\n<size=16>{eco.FormatRecruitCost()}</size>";
                eco.GetStar1Goals(_goalScratch);
                _sb.Length = 0;
                _sb.Append("<b>1★ 荒草小村 目标</b>\n");
                for (int i = 0; i < _goalScratch.Count; i++)
                {
                    var g = _goalScratch[i];
                    _sb.Append(g.Done ? "<color=#8CFF9A>[完成]</color> " : "<color=#FFD36B>[进行]</color> ");
                    _sb.Append(g.Label).Append(' ').Append(g.Detail).Append('\n');
                }
                _goalListText.text = _sb.ToString();
            }
        }

        private static string StateLabel(string state)
        {
            switch (state)
            {
                case "Working": return "工作中";
                case "GoToWork": return "赶往岗位";
                case "SeekFood": return "找吃的";
                case "SeekRest": return "回屋休息";
                case "SlackSleep": return "摸鱼打盹";
                case "PoutStrike": return "鼓腮罢工";
                case "Idle": return "待命";
                case "Wander": return "闲逛";
                case "GrabbedInterrupted": return "被抓起";
                default: return state;
            }
        }
    }
}
