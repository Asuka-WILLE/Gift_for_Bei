using System.Collections.Generic;
using System.Text;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace TuanTuanTown.Sandbox.S6
{
    /// <summary>
    /// Phase 3B-2: code-built uGUI (Screen Space - Camera) player HUD for Town_MVP, restyled on top of the
    /// committed <see cref="CozyUiTheme"/> / <see cref="CozyUiIconSetSO"/> / catalog thumbnails.
    ///
    /// Layout (1280x720 acceptance canvas, three floating top blocks + a centered build bar):
    ///   * top-left   : town name, star badge, population chip (click -> roster panel)
    ///   * top-center : wood / wheat / bread / gold icons + numbers (pulse kept, hover tooltip)
    ///   * top-right  : 1x / 2x / 3x, warehouse / roster / goals buttons, gear (settings) menu
    ///   * bottom     : tabbed build bar (buildings / roads / decor / ground / tools) with paged 96x116 cards
    ///   * right      : building inspector (all original content)
    ///   * left       : warehouse / roster / goals / settings panels
    ///   * dev layer  : default-closed DevDebugOverlay (FreeBuild, quick save / load, FPS, 5x)
    ///
    /// The gameplay API is unchanged: the HUD only calls the existing TownMvpController / M4 / M6 interfaces.
    /// The class is split into partials (TopBar / BuildBar / Inspector / Panels / Theme) - this file keeps the
    /// shared state, the public API, the event wiring and the toast / popup feed.
    /// </summary>
    public partial class TownMvpHud : MonoBehaviour
    {
        private const int MaxWorkerRows = 5;

        // 1280 x 720 acceptance canvas: 1 design unit == 1 pixel on a 720p render.
        private const float ReferenceWidth = 1280f;
        private const float ReferenceHeight = 720f;

        private const float TopMargin = 18f;      // 16..20 spec
        private const float SideMargin = 18f;
        private const float BottomMargin = 14f;   // build bar top edge stays below the side panels
        private const float TopBlockHeight = 58f;
        private const float SidePanelTop = 86f;   // just below the top blocks
        private const float SidePanelWidth = 336f;
        private const float SidePanelHeight = 452f;
        private const float InspectorWidth = 352f;
        private const float InspectorHeight = 452f;
        private const float BuildBarHeight = 162f;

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

        private static readonly float[] MainSpeedValues = { 1f, 2f, 3f };
        private const float DevSpeedValue = 5f;

        private TownMvpController _ctrl;
        private CozyUiIconSetSO _iconSet;
        private Canvas _canvas;
        private RectTransform _canvasRect;
        private Font _font;
        private bool _built;
        private bool _eventsBound;
        private bool _visible = true;
        private float _refreshTimer;
        private int _refreshCount;

        // Interactive areas (all registered in _blockRects so the map stays click-through elsewhere).
        private RectTransform _townBlock;
        private RectTransform _resBlock;
        private RectTransform _actionBlock;
        private RectTransform _bottomBar;
        private RectTransform _inspector;
        private RectTransform _tooltip;
        private RectTransform _debugOverlay;
        private readonly List<RectTransform> _blockRects = new List<RectTransform>(16);

        // Top bar widgets
        private readonly Text[] _resTexts = new Text[4];
        private readonly Image[] _resChips = new Image[4];
        private readonly RectTransform[] _resRects = new RectTransform[4];
        private readonly float[] _resPulse = new float[4];
        private readonly int[] _resShownAmount = { -1, -1, -1, -1 };
        private readonly int[] _resShownCapacity = { -1, -1, -1, -1 };
        private Text _popText;
        private Text _goalText;
        private Text _freeBtnText;
        private Image _freeBtnImg;
        private readonly Image[] _speedImgs = new Image[3];
        private readonly Button[] _speedButtons = new Button[3];
        private float _shownSimSpeed = -1f;

        // Net production / consumption sampling (cumulative produced / consumed over a valid interval).
        private const float NetSampleInterval = 3f;
        private const float NetMinInterval = 1f;
        private readonly int[] _netSampleProduced = new int[4];
        private readonly int[] _netSampleConsumed = new int[4];
        private readonly float[] _netRatePerMinute = new float[4];
        private float _netSampleAge;
        private bool _netSampled;
        private bool _netValid;

        // Toast / popup feed
        private readonly List<ToastEntry> _toasts = new List<ToastEntry>(6);
        private readonly Text[] _toastTexts = new Text[4];
        private readonly List<PopupEntry> _popups = new List<PopupEntry>(16);
        private readonly Text[] _popupTexts = new Text[14];

        // Scratch buffers (never allocate per tick)
        private readonly List<ITownWorkerInfo> _workerScratch = new List<ITownWorkerInfo>(8);
        private readonly List<MilestoneGoalEntry> _goalScratch = new List<MilestoneGoalEntry>(4);
        private readonly List<OverviewBuildingRow> _overviewBuildings = new List<OverviewBuildingRow>(16);
        private readonly List<ITownWorkerInfo> _overviewWorkers = new List<ITownWorkerInfo>(16);
        private readonly StringBuilder _sb = new StringBuilder(256);
        private readonly Vector3[] _cornerScratch = new Vector3[4];

        public bool IsBuilt => _built;
        public bool IsVisible => _visible;
        public Canvas HudCanvas => _canvas;
        public bool InspectorVisible => _inspector != null && _inspector.gameObject.activeSelf;
        public IReadOnlyList<RectTransform> BlockRects => _blockRects;
        public int ToastCount => _toasts.Count;
        public int PopupCount => _popups.Count;

        /// <summary>Rect of the default-closed developer overlay (FreeBuild / quick save / quick load / FPS / 5x).</summary>
        public RectTransform DebugOverlayRect => _debugOverlay;

        /// <summary>True while the developer overlay is open.</summary>
        public bool DebugOverlayVisible => _debugOverlay != null && _debugOverlay.gameObject.activeSelf;

        // ---------------------------------------------------------------------
        // Build
        // ---------------------------------------------------------------------

        public void EnsureBuilt(TownMvpController controller, CozyUiIconSetSO iconSet = null)
        {
            _ctrl = controller;
            if (iconSet != null) _iconSet = iconSet;
            if (_iconSet == null) _iconSet = FindLoadedIconSet();

            if (_built)
            {
                BindCamera();
                return;
            }

            // CozyUiTheme owns (and caches) the font - never create or destroy our own.
            _font = CozyUiTheme.GetCozyFont(_iconSet);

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

            BuildTopBlocks(canvasGo.transform);
            BuildBottomBar(canvasGo.transform);
            BuildSidePanels(canvasGo.transform);
            BuildInspector(canvasGo.transform);
            BuildDebugOverlay(canvasGo.transform);
            BuildTooltip(canvasGo.transform);
            BuildToasts(canvasGo.transform);
            BuildPopups(canvasGo.transform);

            RegisterBlockRects();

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

        private static CozyUiIconSetSO FindLoadedIconSet()
        {
            var loaded = Resources.FindObjectsOfTypeAll<CozyUiIconSetSO>();
            for (int i = 0; i < loaded.Length; i++)
            {
                if (loaded[i] != null) return loaded[i];
            }

            return null;
        }

        private void RegisterBlockRects()
        {
            _blockRects.Clear();
            AddBlockRect(_townBlock);
            AddBlockRect(_resBlock);
            AddBlockRect(_actionBlock);
            AddBlockRect(_bottomBar);
            AddBlockRect(_inspector);
            AddBlockRect(_tooltip);
            AddBlockRect(_debugOverlay);
            AddPanelBlockRects();
        }

        private void AddBlockRect(RectTransform rect)
        {
            if (rect == null) return;
            for (int i = 0; i < _blockRects.Count; i++)
            {
                if (_blockRects[i] == rect) return;
            }

            _blockRects.Add(rect);
        }

        private void BindCamera()
        {
            if (_canvas == null) return;
            UnityEngine.Camera cam = null;
            if (_ctrl != null && _ctrl.CameraController != null) cam = _ctrl.CameraController.ControlledCamera;
            if (cam == null) cam = UnityEngine.Camera.main;
            if (cam == null) return;

            _canvas.worldCamera = cam;
            ApplyCanvasScale(cam);
        }

        /// <summary>
        /// Keeps the design space at 1280x720 (or larger) for whatever target the camera renders into, so a
        /// 1280x720 review capture is 1:1 while a smaller game view is simply scaled down.
        /// </summary>
        private void ApplyCanvasScale(UnityEngine.Camera cam)
        {
            if (_canvas == null || cam == null) return;

            RenderTexture target = cam.targetTexture;
            float w = target != null ? target.width : (cam.pixelWidth > 0 ? cam.pixelWidth : Screen.width);
            float h = target != null ? target.height : (cam.pixelHeight > 0 ? cam.pixelHeight : Screen.height);
            if (w <= 0f || h <= 0f)
            {
                _canvas.scaleFactor = 1f;
                return;
            }

            // "Expand" fit: the design space is never smaller than 1280 x 720, so the anchored blocks never overlap.
            float scale = Mathf.Clamp(Mathf.Min(w / ReferenceWidth, h / ReferenceHeight), 0.3f, 4f);
            if (!Mathf.Approximately(_canvas.scaleFactor, scale)) _canvas.scaleFactor = scale;
        }

        private void OnCameraPreRender(UnityEngine.Camera cam)
        {
            if (_canvas == null || cam == null || cam != _canvas.worldCamera) return;
            ApplyCanvasScale(cam);
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, UnityEngine.Camera cam)
        {
            if (_canvas == null || cam == null || cam != _canvas.worldCamera) return;
            ApplyCanvasScale(cam);
        }

        private void BuildToasts(Transform parent)
        {
            for (int i = 0; i < _toastTexts.Length; i++)
            {
                var t = MakeText(parent, "Toast" + i, "", 15, CozyUiTheme.HeaderText, TextAnchor.UpperCenter, outline: true);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                var rt = t.rectTransform;
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -(SidePanelTop + 4f + i * 28f));
                rt.sizeDelta = new Vector2(560f, 26f);
                _toastTexts[i] = t;
            }
        }

        private void BuildPopups(Transform parent)
        {
            for (int i = 0; i < _popupTexts.Length; i++)
            {
                var t = MakeText(parent, "Popup" + i, "", 20, CozyUiTheme.HeaderText, TextAnchor.MiddleCenter, outline: true);
                var rt = t.rectTransform;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(420f, 32f);
                t.gameObject.SetActive(false);
                _popupTexts[i] = t;
            }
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
            global::UnityEngine.Camera.onPreRender += OnCameraPreRender;
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        }

        private void OnDisable()
        {
            UnbindEvents();
            global::UnityEngine.Camera.onPreRender -= OnCameraPreRender;
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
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

            SampleNetRates(dt);

            _refreshTimer -= dt;
            if (_refreshTimer <= 0f)
            {
                _refreshTimer = 0.1f;
                Refresh();
            }

            RenderToasts();
            RenderPopups();
            TickDebugOverlay(dt);
            TickTooltip();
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
                    Color c = e.Warning ? ToastWarningText : CozyUiTheme.HeaderText;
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
                Color col = p.Warning ? ToastWarningText : PopupGoodText;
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
            _refreshCount++;
            RefreshTop();
            RefreshBuildBar();
            RefreshInspector();
            RefreshSidePanels();
        }

        // ---------------------------------------------------------------------
        // Net production / consumption (cumulative produced / consumed deltas)
        // ---------------------------------------------------------------------

        private void SampleNetRates(float dt)
        {
            var eco = _ctrl != null ? _ctrl.Economy : null;
            if (eco == null || eco.Inventory == null)
            {
                _netSampled = false;
                _netValid = false;
                return;
            }

            _netSampleAge += dt;
            if (!_netSampled)
            {
                CaptureNetSample(eco);
                _netSampled = true;
                _netSampleAge = 0f;
                _netValid = false;
                return;
            }

            if (_netSampleAge < NetSampleInterval) return;

            float minutes = _netSampleAge / 60f;
            for (int i = 0; i < 4; i++)
            {
                var type = HudResourceTypes[i];
                int produced = eco.Inventory.GetTotalProduced(type);
                int consumed = eco.Inventory.GetTotalConsumed(type);

                // A save / load or a reset can rewind the cumulative counters: drop the interval instead of spiking.
                if (produced < _netSampleProduced[i] || consumed < _netSampleConsumed[i])
                {
                    _netSampleProduced[i] = produced;
                    _netSampleConsumed[i] = consumed;
                    _netValid = false;
                    continue;
                }

                int net = (produced - _netSampleProduced[i]) - (consumed - _netSampleConsumed[i]);
                _netRatePerMinute[i] = minutes > 0f ? net / minutes : 0f;
                _netSampleProduced[i] = produced;
                _netSampleConsumed[i] = consumed;
            }

            _netValid = _netSampleAge >= NetMinInterval;
            _netSampleAge = 0f;
        }

        private void CaptureNetSample(TownEconomyManager eco)
        {
            for (int i = 0; i < 4; i++)
            {
                var type = HudResourceTypes[i];
                _netSampleProduced[i] = eco.Inventory.GetTotalProduced(type);
                _netSampleConsumed[i] = eco.Inventory.GetTotalConsumed(type);
                _netRatePerMinute[i] = 0f;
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
