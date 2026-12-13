using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.Sandbox.S7;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TuanTuanTown.Sandbox.S10
{
    /// <summary>
    /// Live 3D Miniature Stage + Cozy Candy Main Menu for MainMenu.unity.
    /// * Orbits camera gently around the live sunlit miniature TuanTuanTown with rotating Ferris Wheel &amp; lively Tuanzis.
    /// * Detects the latest valid save across 4 slots for one-click "Continue Game".
    /// * Embeds 4-slot Save Loader drawer + live 5-bus AudioMixer Settings modal + smooth 0.3s fade transition.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MainMenuController : MonoBehaviour
    {
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 CenterLeft = new Vector2(0f, 0.5f);
        private static readonly Vector2 BottomRight = new Vector2(1f, 0f);
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        [SerializeField] private UnityEngine.Camera stageCamera;
        [SerializeField] private Transform orbitPivot;
        [SerializeField] private Transform ferrisWheelRotor;
        [SerializeField] private Transform[] showcaseTuanzis;
        [SerializeField] private TownAudioBankSO audioBank;
        [SerializeField] private CozyUiIconSetSO uiIconSet;

        private TownSaveStorage _storage;
        private TownAudioController _audio;
        private PauseSettingsModal _settingsModal;
        private Canvas _canvas;
        private RectTransform _root;
        private RectTransform _titleEmblem;
        private RectTransform _savesDrawer;
        private Image _fadeOverlay;

        private Text _startTitle, _startDetail;
        private RectTransform _newTown, _loadTown, _settings, _exit;
        private RectTransform _friends, _heart;
        private float _greeting;
        private static readonly Vector2 TitleRest = new Vector2(0, 161);
        // Center the modal in the stage to the right of the 500-unit cloth.
        private static readonly Vector2 StageCenter = new Vector2(250, 0);
        private readonly List<SaveSlotRowUi> _slotRows = new List<SaveSlotRowUi>(4);

        private string _latestValidSlotKey;
        private Vector3 _pivotPos = new Vector3(4.5f, 1.8f, 1.5f);
        private float _stageTime;
        private float _wheelAngle;
        private MenuPlayground _playground;
        private CanvasGroup _sky;
        private Quaternion _rotorRestLocalRot = Quaternion.identity;
        private Vector3 _rotorLocalAxle = Vector3.up;
        private Quaternion[] _gondolaRestLocalRots;
        private Vector3[] _gondolaLocalAxles;
        private Transform[] _gondolas;

        private bool _initialized;
        private bool _transitioning;
        private float _fadeAlpha = 1f;
        private string _pendingSceneToLoad;

        private sealed class SaveSlotRowUi
        {
            public Image Bg;
            public Text Title;
            public Text Detail;
            public Button LoadBtn;
            public Button RecoverBtn;
        }

        public Canvas MenuCanvas => _canvas;
        public TownAudioController AudioController => _audio;
        public PauseSettingsModal SettingsModal => _settingsModal;
        public string LatestValidSlotKey => _latestValidSlotKey;
        public bool IsSavesDrawerOpen => _savesDrawer != null && _savesDrawer.gameObject.activeSelf;

        public void ConfigureStage(
            UnityEngine.Camera cam,
            Transform pivot,
            Transform rotor,
            Transform[] tuanzis,
            TownAudioBankSO bank,
            CozyUiIconSetSO icons)
        {
            stageCamera = cam;
            orbitPivot = pivot;
            ferrisWheelRotor = rotor;
            showcaseTuanzis = tuanzis;
            audioBank = bank;
            uiIconSet = icons;
        }

        private void Start()
        {
            Initialize();
        }

        public void Initialize(TownSaveStorage storageOverride = null)
        {
            if (storageOverride != null) _storage = storageOverride;
            if (_initialized) return;
            _initialized = true;

            Time.timeScale = 1f;
            if (_storage == null) _storage = new TownSaveStorage(TownReleasePaths.GetReleaseSaveDirectory());
            if (stageCamera == null) stageCamera = UnityEngine.Camera.main ?? FindObjectOfType<UnityEngine.Camera>();
            if (orbitPivot != null) _pivotPos = orbitPivot.position;

            CacheStageProps();
            SetupAudio();
            BuildMenuUi();
            RefreshContinueAndSlots();
            UpdateCameraOrbit(0f);
            UpdateFerrisWheelAndTuanzis(0f);

            Debug.Log("[MainMenu] Ready · Cozy 3D Stage & AudioMixer initialized.");
        }

        private void Update()
        {
            if (!_initialized) return;
            float dt = Time.unscaledDeltaTime;

            UpdateCameraOrbit(dt);
            UpdateFerrisWheelAndTuanzis(dt);
            UpdateFade(dt);

            if (Application.isPlaying && Input.GetKeyDown(KeyCode.Escape))
            {
                if (_settingsModal != null && _settingsModal.IsOpen) _settingsModal.SetOpen(false);
                else if (IsSavesDrawerOpen) SetSavesDrawerOpen(false);
            }
        }

        public void StepVisualsForCapture(float dt)
        {
            UpdateCameraOrbit(dt);
            UpdateFerrisWheelAndTuanzis(dt);
            _fadeAlpha = 0f;
            if (_fadeOverlay != null) _fadeOverlay.color = new Color(0.98f, 0.95f, 0.89f, 0f);
        }

        public void RefreshContinueAndSlots()
        {
            _latestValidSlotKey = null;
            DateTime latestUtc = DateTime.MinValue;
            TownSaveSlotSummary latestSummary = null;

            for (int i = 0; i < TownS7Controller.SlotKeys.Count; i++)
            {
                string key = TownS7Controller.SlotKeys[i];
                TownSaveSlotSummary info = _storage.InspectSlot(key);

                if (info.exists && !info.isCorrupted)
                {
                    DateTime parsed = DateTime.TryParse(info.savedAtUtc, out DateTime dt) ? dt.ToUniversalTime() : DateTime.MinValue;
                    if (_latestValidSlotKey == null || parsed >= latestUtc)
                    {
                        latestUtc = parsed;
                        _latestValidSlotKey = key;
                        latestSummary = info;
                    }
                }

                if (i < _slotRows.Count)
                {
                    var row = _slotRows[i];
                    row.Title.text = TownS7Controller.SlotLabel(key);
                    if (!info.exists)
                    {
                        row.Detail.text = "尚未保存";
                        row.Detail.color = CozyUiTheme.SubtleText;
                        row.Bg.color = CozyUiTheme.FromHex("#FDF9EF");
                        row.LoadBtn.gameObject.SetActive(false);
                        row.LoadBtn.interactable = false;
                        if (row.RecoverBtn != null) row.RecoverBtn.gameObject.SetActive(false);
                    }
                    else if (info.isCorrupted)
                    {
                        bool hasBak = _storage.HasBackup(key);
                        row.Detail.text = hasBak ? "主存档损坏（检测到可用备份）" : "存档文件损坏";
                        row.Detail.color = CozyUiTheme.WarningCoral;
                        row.Bg.color = CozyUiTheme.FromHex("#FBE9E4");
                        row.LoadBtn.gameObject.SetActive(false);
                        row.LoadBtn.interactable = false;
                        if (row.RecoverBtn != null) row.RecoverBtn.gameObject.SetActive(hasBak);
                    }
                    else
                    {
                        string timeStr = DateTime.TryParse(info.savedAtUtc, out DateTime t) ? t.ToLocalTime().ToString("MM-dd HH:mm") : "已保存";
                        row.Detail.text = $"{timeStr} · {info.starLevel}★ · {info.buildingCount}栋 · {info.populationCount}只团子";
                        row.Detail.color = CozyUiTheme.InkText;
                        row.Bg.color = CozyUiTheme.CardCream;
                        row.LoadBtn.gameObject.SetActive(true);
                        row.LoadBtn.interactable = true;
                        if (row.RecoverBtn != null) row.RecoverBtn.gameObject.SetActive(false);
                    }
                }
            }

            if (_startTitle == null) return;
            bool saved = latestSummary != null;
            _startTitle.text = saved ? "继续游戏" : "开始新小镇";
            _startTitle.rectTransform.anchoredPosition = new Vector2(0, saved ? 15 : 5);
            _startDetail.gameObject.SetActive(saved);
            if (saved)
                _startDetail.text = $"{TownS7Controller.SlotLabel(_latestValidSlotKey)}  ·  {latestSummary.starLevel}★  ·  {latestSummary.populationCount}只团子";
            _newTown.gameObject.SetActive(saved);
            // Keep the save drawer available even when only a backup survives.
            _loadTown.anchoredPosition = new Vector2(saved ? -51 : -116, -163);
            _settings.anchoredPosition = new Vector2(saved ? 51 : 0, -163);
            _exit.anchoredPosition = new Vector2(saved ? 153 : 116, -163);
        }

        public void SetSavesDrawerOpen(bool open)
        {
            if (_savesDrawer == null) return;
            bool wasOpen = _savesDrawer.gameObject.activeSelf;
            if (open)
            {
                _settingsModal?.SetOpen(false);
                RefreshContinueAndSlots();
                _savesDrawer.SetAsLastSibling();
            }
            _savesDrawer.gameObject.SetActive(open);
            if (wasOpen != open) _audio?.PlayUiPanelSound(open);
        }

        public void StartNewTown()
        {
            if (_transitioning) return;
            TownSessionLaunchRequest.RequestNewGame(_storage?.SaveDirectory, TownSessionLaunchRequest.GenerateFreshRandomSeed());
            BeginSceneTransition(TownReleasePaths.TownReleaseSceneName);
        }

        public void ContinueLatestTown()
        {
            if (_transitioning || string.IsNullOrEmpty(_latestValidSlotKey)) return;
            TownSessionLaunchRequest.RequestLoadSlot(_latestValidSlotKey, _storage?.SaveDirectory);
            BeginSceneTransition(TownReleasePaths.TownReleaseSceneName);
        }

        public void LoadSpecificSlot(string slotKey)
        {
            if (_transitioning || string.IsNullOrEmpty(slotKey)) return;
            TownSessionLaunchRequest.RequestLoadSlot(slotKey, _storage?.SaveDirectory);
            BeginSceneTransition(TownReleasePaths.TownReleaseSceneName);
        }

        public void RecoverBackupSlot(string slotKey)
        {
            if (_storage == null || string.IsNullOrEmpty(slotKey)) return;
            _storage.TryRestoreBackupToPrimary(slotKey, out _);
            RefreshContinueAndSlots();
        }

        public void QuitGame()
        {
            Debug.Log("[MainMenu] Quit requested.");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // -------------------------------------------------------------------
        // Internal Setup & Animation
        // -------------------------------------------------------------------

        private void CacheStageProps()
        {
            _playground = new MenuPlayground(transform, _pivotPos, showcaseTuanzis);

            if (ferrisWheelRotor != null)
            {
                _rotorRestLocalRot = ferrisWheelRotor.localRotation;
                // Compute true wheel axle matching WonderAndCelebrationController so FBX (-90° X) spins strictly in the vertical wheel plane
                Transform wonderRoot = ferrisWheelRotor.root;
                Transform cursor = ferrisWheelRotor.parent;
                while (cursor != null)
                {
                    if (cursor.name.IndexOf("FerrisWheel", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        wonderRoot = cursor;
                        break;
                    }
                    cursor = cursor.parent;
                }
                Vector3 worldAxle = wonderRoot != null ? wonderRoot.forward : Vector3.forward;
                Vector3 localAxle = ferrisWheelRotor.InverseTransformDirection(worldAxle);
                _rotorLocalAxle = localAxle.sqrMagnitude > 0.0001f ? localAxle.normalized : Vector3.up;

                var list = new List<Transform>();
                var rots = new List<Quaternion>();
                var axles = new List<Vector3>();
                for (int i = 0; i < ferrisWheelRotor.childCount; i++)
                {
                    var child = ferrisWheelRotor.GetChild(i);
                    if (child.name.StartsWith("Gondola_", StringComparison.Ordinal))
                    {
                        list.Add(child);
                        rots.Add(child.localRotation);
                        Vector3 gAxle = child.InverseTransformDirection(worldAxle);
                        axles.Add(gAxle.sqrMagnitude > 0.0001f ? gAxle.normalized : _rotorLocalAxle);
                    }
                }
                _gondolas = list.ToArray();
                _gondolaRestLocalRots = rots.ToArray();
                _gondolaLocalAxles = axles.ToArray();
            }
        }

        private void OnDestroy() => _playground?.Release();

        private void SetupAudio()
        {
            _audio = FindObjectOfType<TownAudioController>();
            if (_audio == null)
            {
                var go = new GameObject("TownAudioController");
                _audio = go.AddComponent<TownAudioController>();
            }
            if (audioBank != null) _audio.SetAudioBank(audioBank);
            _audio.EnsureInitialized();
            _audio.SetMainMenuThemeActive(true);
            _audio.SetNightModeImmediate(false);
            _audio.SetWeatherImmediate(WorldWeatherType.Sunny);
            _audio.StartBgmPlayback();
        }

        private void UpdateCameraOrbit(float dt)
        {
            if (!IsSavesDrawerOpen && !(_settingsModal != null && _settingsModal.IsOpen))
                _stageTime = Mathf.Repeat(_stageTime + dt, 32f);
            float push = stageCamera == null ? 0f : _playground.Frame(stageCamera, _stageTime, Mathf.Max(720, _root.rect.height));
            float retreat = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.08f, .52f, push));
            _sky.alpha = 1f - retreat;
            if (_titleEmblem != null)
                _titleEmblem.anchoredPosition = TitleRest + Vector2.up * (Mathf.Sin(_stageTime * Mathf.PI / 2) * 3.5f);
            if (_friends != null)
            {
                _greeting = Mathf.MoveTowards(_greeting, 0f, dt / .82f);
                float t = 1f - _greeting;
                float hop = Mathf.Sin(Mathf.Clamp01(t * 2f) * Mathf.PI);
                _friends.anchoredPosition = new Vector2(-14, 10 + Mathf.Sin(_stageTime * Mathf.PI / 2) * 3 + hop * 14 - retreat * 190);
                if (_heart.gameObject.activeSelf)
                {
                    _heart.anchoredPosition = new Vector2(-104 - 12 * t, 160 + 74 * t - retreat * 190);
                    _heart.localScale = Vector3.one * Mathf.Sin(t * Mathf.PI);
                    if (_greeting <= 0f) _heart.gameObject.SetActive(false);
                }
            }
            if (stageCamera == null) return;

            if (_canvas != null && _canvas.worldCamera != stageCamera && _canvas.worldCamera != null)
                TownS7Hud.SyncUiProjection(stageCamera, _canvas.worldCamera);
        }

        private void UpdateFerrisWheelAndTuanzis(float dt)
        {
            if (ferrisWheelRotor != null)
            {
                _wheelAngle = (_wheelAngle + dt * 14f) % 360f;
                ferrisWheelRotor.localRotation = _rotorRestLocalRot * Quaternion.AngleAxis(_wheelAngle, _rotorLocalAxle);
                if (_gondolas != null && _gondolaRestLocalRots != null && _gondolaLocalAxles != null)
                {
                    for (int i = 0; i < _gondolas.Length; i++)
                    {
                        if (_gondolas[i] != null)
                        {
                            _gondolas[i].localRotation = _gondolaRestLocalRots[i] * Quaternion.AngleAxis(-_wheelAngle, _gondolaLocalAxles[i]);
                        }
                    }
                }
            }

            _playground.Play(_stageTime, _greeting > 0 ? 1 - _greeting : 0);
        }

        private void BeginSceneTransition(string targetScene)
        {
            _transitioning = true;
            _pendingSceneToLoad = targetScene;
            if (_fadeOverlay != null)
            {
                _fadeOverlay.transform.SetAsLastSibling();
                _fadeOverlay.raycastTarget = true;
            }
        }

        private void UpdateFade(float dt)
        {
            if (_fadeOverlay == null) return;
            if (_transitioning)
            {
                _fadeAlpha = Mathf.MoveTowards(_fadeAlpha, 1f, dt / 0.28f);
                _fadeOverlay.color = new Color(0.98f, 0.95f, 0.89f, _fadeAlpha);
                if (_fadeAlpha >= 0.99f && !string.IsNullOrEmpty(_pendingSceneToLoad))
                {
                    string scene = _pendingSceneToLoad;
                    _pendingSceneToLoad = null;
                    SceneManager.LoadScene(scene);
                }
            }
            else if (_fadeAlpha > 0f)
            {
                _fadeAlpha = Mathf.MoveTowards(_fadeAlpha, 0f, dt / 0.35f);
                _fadeOverlay.color = new Color(0.98f, 0.95f, 0.89f, _fadeAlpha);
                if (_fadeAlpha <= 0.01f) _fadeOverlay.raycastTarget = false;
            }
        }

        // -------------------------------------------------------------------
        // Cozy Candy Main Menu UI Construction
        // -------------------------------------------------------------------

        private void BuildMenuUi()
        {
            if (FindObjectOfType<EventSystem>() == null)
            {
                new GameObject("MenuEventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            }

            var go = new GameObject("MainMenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            _canvas = go.GetComponent<Canvas>();
            _canvas.sortingOrder = 50;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            _root = (RectTransform)go.transform;
            BuildPicnicMenu();
            BuildSavesDrawer();

            _settingsModal = gameObject.AddComponent<PauseSettingsModal>();
            _settingsModal.Build(_root, _audio, uiIconSet, isInGame: false);
            _settingsModal.DialogRoot.anchoredPosition = StageCenter;

            // Fullscreen smooth fade overlay on top
            RectTransform fadeRect = CozyHudWidgets.CreateStretched(_root, "ScreenFade");
            _fadeOverlay = fadeRect.gameObject.AddComponent<Image>();
            _fadeOverlay.color = new Color(0.98f, 0.95f, 0.89f, _fadeAlpha);
            _fadeOverlay.raycastTarget = false;

            if (stageCamera != null) TownS7Hud.BindScreenSpaceCamera(_canvas, stageCamera);
            else _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        // These illustrations are specific to MainMenu. Keep them out of the shared town HUD.
        private static RawImage Artwork(Transform parent, string asset, Vector2 anchor, Vector2 pivot,
            Vector2 position, Vector2 size, bool clickable = false)
        {
            var rect = CozyHudWidgets.CreateRect(parent, asset, anchor, pivot, position, size);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = Resources.Load<Texture2D>("MenuPicnic/" + asset);
            image.raycastTarget = clickable;
            return image;
        }

        private void BuildPicnicMenu()
        {
            if (stageCamera != null) stageCamera.backgroundColor = new Color(.71f, .92f, 1f);
            var sky = CozyHudWidgets.CreateStretched(_root, "Sky");
            _sky = sky.gameObject.AddComponent<CanvasGroup>();
            var topRight = CozyHudWidgets.TopRight;
            Artwork(sky, "Cloud", topRight, topRight, new Vector2(-32, -42), new Vector2(168, 64)).color =
                new Color(1, 1, 1, .84f);
            Artwork(sky, "Cloud", topRight, topRight, new Vector2(-223, -92), new Vector2(76, 29)).color =
                new Color(1, 1, 1, .66f);

            var cloth = Artwork(_root, "Cloth", CenterLeft, CenterLeft, Vector2.zero, new Vector2(524, 360));
            cloth.rectTransform.anchorMin = Vector2.zero;
            cloth.rectTransform.anchorMax = TopLeft;
            var hero = CozyHudWidgets.CreateRect(cloth.transform, "MenuActions", CenterLeft, Center,
                new Vector2(237, 0), new Vector2(450, 650));
            _titleEmblem = Artwork(hero, "Title", Center, Center, TitleRest, new Vector2(430, 215)).rectTransform;
            _titleEmblem.localRotation = Quaternion.Euler(0, 0, 3);

            var start = Artwork(hero, "Start", Center, Center, new Vector2(0, -36), new Vector2(350, 96), true);
            start.name = "BtnStart";
            CozyHudWidgets.AttachButton(start.rectTransform, () =>
            {
                if (string.IsNullOrEmpty(_latestValidSlotKey)) StartNewTown();
                else ContinueLatestTown();
            }, Color.white);
            _startTitle = CozyHudWidgets.Label(start.transform, "MainLbl", "", Center, Center, Vector2.zero,
                new Vector2(214, 39), 28, Color.white, TextAnchor.MiddleCenter, true, uiIconSet);
            CozyHudWidgets.AddTextOutline(_startTitle, CozyUiTheme.FromHex("#BA384D"), 1.5f);
            _startDetail = CozyHudWidgets.Label(start.transform, "SaveSummary", "", Center, Center,
                new Vector2(0, -14), new Vector2(235, 24), 15, Color.white, TextAnchor.MiddleCenter, true, uiIconSet);
            CozyHudWidgets.AddTextOutline(_startDetail, CozyUiTheme.FromHex("#AB3347"), 1.1f);

            _newTown = MenuAction(hero, "New", "新建小镇", StartNewTown);
            _loadTown = MenuAction(hero, "Saves", "读取存档", () => SetSavesDrawerOpen(true));
            _settings = MenuAction(hero, "Settings", "游戏设置", () =>
            {
                SetSavesDrawerOpen(false);
                _settingsModal.SetOpen(true);
            });
            _exit = MenuAction(hero, "Exit", "退出游戏", QuitGame);
            CozyHudWidgets.Label(hero, "Version", "v1.1", Center, Center, new Vector2(0, -293),
                new Vector2(140, 22), 14, CozyUiTheme.FromHex("#A27054"), TextAnchor.MiddleCenter, true, uiIconSet);

            var hello = Artwork(_root, "Friends", BottomRight, BottomRight, new Vector2(-14, -20),
                new Vector2(367, 163), true);
            _friends = hello.rectTransform;
            _heart = Artwork(_root, "Heart", BottomRight, Center, Vector2.zero, new Vector2(35, 35)).rectTransform;
            _heart.gameObject.SetActive(false);
            CozyHudWidgets.AttachButton(_friends, () =>
            {
                _greeting = 1f;
                _heart.localScale = Vector3.zero;
                _heart.gameObject.SetActive(true);
            }, Color.white);
        }

        private RectTransform MenuAction(Transform parent, string art, string label, Action click)
        {
            var hit = CozyHudWidgets.HitArea(parent, "Btn" + art, Center, Center,
                new Vector2(-153, -163), new Vector2(98, 118));
            var button = CozyHudWidgets.AttachButton(hit.rectTransform, click, Color.white);
            hit.color = Color.clear;
            button.transition = Selectable.Transition.None;
            Artwork(hit.transform, art, Center, Center, new Vector2(0, 14), new Vector2(78, 82));
            CozyHudWidgets.Label(hit.transform, "Label", label, Center, Center, new Vector2(0, -42),
                new Vector2(98, 28), 17, CozyUiTheme.FromHex("#784332"), TextAnchor.MiddleCenter, true, uiIconSet);
            return hit.rectTransform;
        }

        private void BuildSavesDrawer()
        {
            const float w = 524f;
            const float h = 420f;
            _savesDrawer = CozyHudWidgets.ModalScrim(_root, "MainMenuSavesScrim", () => SetSavesDrawerOpen(false));
            Image panel = CozyHudWidgets.Panel(_savesDrawer, "MainMenuSavesDrawer", Center, Center,
                StageCenter, new Vector2(w, h), CozyUiTheme.PanelCream, true, true);
            CozyHudWidgets.RibbonHeader(panel.rectTransform, "选择小镇存档", w - 20f, 46f,
                () => SetSavesDrawerOpen(false), uiIconSet, CozyUiTheme.FromHex("#FFDFD6"));

            _slotRows.Clear();
            for (int i = 0; i < TownS7Controller.SlotKeys.Count; i++)
            {
                string key = TownS7Controller.SlotKeys[i];
                float y = 68f + i * 85f;
                Image bg = CozyHudWidgets.Card(panel.rectTransform, "Slot_" + key, TopLeft, TopLeft,
                    new Vector2(14f, -y), new Vector2(w - 28f, 76f), CozyUiTheme.CardCream, false, false);
                var rect = (RectTransform)bg.transform;

                Text title = CozyHudWidgets.Label(rect, "Title", TownS7Controller.SlotLabel(key), TopLeft, TopLeft,
                    new Vector2(18f, -10f), new Vector2(280f, 24f), 17, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleLeft, true, uiIconSet);
                Text detail = CozyHudWidgets.Label(rect, "Detail", "", TopLeft, TopLeft,
                    new Vector2(18f, -39f), new Vector2(346f, 24f), 15, CozyUiTheme.SubtleText, TextAnchor.MiddleLeft, false, uiIconSet);

                Image btnPill = CozyHudWidgets.Pill(rect, "LoadBtn", TopLeft, TopLeft,
                    new Vector2(w - 146f, -17f), new Vector2(100f, 42f), CozyUiTheme.HighlightHoney, false, true);
                Button loadBtn = CozyHudWidgets.AttachButton((RectTransform)btnPill.transform, () => LoadSpecificSlot(key), CozyUiTheme.HighlightHoney);
                CozyHudWidgets.Label((RectTransform)btnPill.transform, "Lbl", "进入小镇", TopLeft, TopLeft,
                    Vector2.zero, new Vector2(100f, 42f), 15, CozyUiTheme.InkText, TextAnchor.MiddleCenter, true, uiIconSet);

                Image recPill = CozyHudWidgets.Pill(rect, "RecoverBtn", TopLeft, TopLeft,
                    new Vector2(w - 146f, -17f), new Vector2(100f, 42f), CozyUiTheme.WarningCoral, false, true);
                Button recoverBtn = CozyHudWidgets.AttachButton((RectTransform)recPill.transform, () => RecoverBackupSlot(key), CozyUiTheme.WarningCoral);
                CozyHudWidgets.Label((RectTransform)recPill.transform, "Lbl", "恢复备份", TopLeft, TopLeft,
                    Vector2.zero, new Vector2(100f, 42f), 15, CozyUiTheme.HeaderText, TextAnchor.MiddleCenter, true, uiIconSet);
                recoverBtn.gameObject.SetActive(false);

                _slotRows.Add(new SaveSlotRowUi
                {
                    Bg = bg,
                    Title = title,
                    Detail = detail,
                    LoadBtn = loadBtn,
                    RecoverBtn = recoverBtn
                });
            }

            _savesDrawer.gameObject.SetActive(false);
        }
    }
}
