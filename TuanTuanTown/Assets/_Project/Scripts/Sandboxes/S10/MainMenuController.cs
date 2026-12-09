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
        private RectTransform _savesDrawer;
        private Image _fadeOverlay;

        private Button _continueBtn;
        private Text _continueSubText;
        private readonly List<SaveSlotRowUi> _slotRows = new List<SaveSlotRowUi>(4);

        private string _latestValidSlotKey;
        private Vector3 _pivotPos = new Vector3(1.5f, 1.8f, 1.5f);
        private float _orbitYaw = -22f;
        private float _wheelAngle;
        private Vector3[] _tuanziBasePositions;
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
            public string SlotKey;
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
                        row.Detail.text = "空存档槽";
                        row.Detail.color = CozyUiTheme.SubtleText;
                        row.Bg.color = CozyUiTheme.FromHex("#FDF9EF");
                        row.LoadBtn.gameObject.SetActive(true);
                        row.LoadBtn.interactable = false;
                        if (row.RecoverBtn != null) row.RecoverBtn.gameObject.SetActive(false);
                    }
                    else if (info.isCorrupted)
                    {
                        bool hasBak = _storage.HasBackup(key);
                        row.Detail.text = hasBak ? "主存档损坏（检测到可用备份）" : "存档文件损坏";
                        row.Detail.color = CozyUiTheme.WarningCoral;
                        row.Bg.color = CozyUiTheme.FromHex("#FBE9E4");
                        row.LoadBtn.gameObject.SetActive(!hasBak);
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

            if (_continueBtn != null)
            {
                bool hasSave = !string.IsNullOrEmpty(_latestValidSlotKey) && latestSummary != null;
                _continueBtn.interactable = hasSave;
                CozyHudWidgets.SetButtonTint(_continueBtn, hasSave ? CozyUiTheme.PositiveGreen : CozyUiTheme.FromHex("#DDD3BE"));
                if (_continueSubText != null)
                {
                    _continueSubText.text = hasSave
                        ? $"{TownS7Controller.SlotLabel(_latestValidSlotKey)} · {latestSummary.starLevel}★ · {latestSummary.populationCount}只团子"
                        : "暂无可用存档 · 请先开启新小镇";
                    _continueSubText.color = hasSave ? CozyUiTheme.FromHex("#FFF7E4") : CozyUiTheme.SubtleText;
                }
            }
        }

        public void SetSavesDrawerOpen(bool open)
        {
            if (_savesDrawer == null) return;
            if (open)
            {
                _settingsModal?.SetOpen(false);
                RefreshContinueAndSlots();
                _savesDrawer.SetAsLastSibling();
            }
            _savesDrawer.gameObject.SetActive(open);
        }

        public void StartNewTown()
        {
            if (_transitioning) return;
            TownSessionLaunchRequest.RequestNewGame(_storage?.SaveDirectory);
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
            if (showcaseTuanzis != null)
            {
                _tuanziBasePositions = new Vector3[showcaseTuanzis.Length];
                for (int i = 0; i < showcaseTuanzis.Length; i++)
                {
                    _tuanziBasePositions[i] = showcaseTuanzis[i] != null ? showcaseTuanzis[i].position : Vector3.zero;
                }
            }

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
            _audio.SetNightModeImmediate(false);
            _audio.SetWeatherImmediate(WorldWeatherType.Sunny);
            _audio.StartBgmPlayback();
        }

        private void UpdateCameraOrbit(float dt)
        {
            if (stageCamera == null) return;
            _orbitYaw += dt * 4.2f;
            float rad = _orbitYaw * Mathf.Deg2Rad;
            float dist = 31.5f;
            float pitchRad = 21f * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(
                Mathf.Sin(rad) * Mathf.Cos(pitchRad),
                Mathf.Sin(pitchRad),
                -Mathf.Cos(rad) * Mathf.Cos(pitchRad)) * dist;
            // Frame the entire Dream Ferris Wheel, clock tower, plaza, and showcase Tuanzis cleanly beside the left menu card
            Vector3 lookTarget = _pivotPos + new Vector3(-3.4f, 3.2f, 1.4f);
            stageCamera.transform.position = lookTarget + offset;
            stageCamera.transform.LookAt(lookTarget, Vector3.up);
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

            if (showcaseTuanzis != null && _tuanziBasePositions != null)
            {
                float t = Time.unscaledTime;
                for (int i = 0; i < showcaseTuanzis.Length; i++)
                {
                    if (showcaseTuanzis[i] == null) continue;
                    float hop = Mathf.Abs(Mathf.Sin(t * 2.4f + i * 1.15f)) * 0.16f;
                    showcaseTuanzis[i].position = _tuanziBasePositions[i] + Vector3.up * hop;
                }
            }
        }

        private void BeginSceneTransition(string targetScene)
        {
            _transitioning = true;
            _pendingSceneToLoad = targetScene;
            if (_fadeOverlay != null) _fadeOverlay.raycastTarget = true;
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
            if (stageCamera != null)
            {
                _canvas.renderMode = RenderMode.ScreenSpaceCamera;
                _canvas.worldCamera = stageCamera;
                _canvas.planeDistance = 1f;
                _canvas.overrideSorting = true;
            }
            else
            {
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }
            _canvas.sortingOrder = 50;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            _root = (RectTransform)go.transform;

            // Left warm candy hero card (leaves right 62% of screen open for live 3D Ferris Wheel & Tuanzis!)
            const float cardW = 396f;
            const float cardH = 548f;
            Image mainCard = CozyHudWidgets.Panel(_root, "HeroMenuCard", CenterLeft, CenterLeft,
                new Vector2(46f, 0f), new Vector2(cardW, cardH), CozyUiTheme.FromHex("#FAF4E6", 0.95f), true, true);
            var cardRect = (RectTransform)mainCard.transform;

            // Title Emblem Banner
            Image emblem = CozyHudWidgets.Card(cardRect, "TitleEmblem", TopLeft, TopLeft,
                new Vector2(14f, -14f), new Vector2(cardW - 28f, 128f), CozyUiTheme.HeaderCocoa, true, false);
            var emblemRect = (RectTransform)emblem.transform;

            // 5 cute stars row
            for (int i = 0; i < 5; i++)
            {
                CozyHudWidgets.Icon(emblemRect, "Star_" + i, CozyUiTheme.GetUiIcon(uiIconSet, CozyUiIconId.Star),
                    TopLeft, TopLeft, new Vector2(118f + i * 28f, -12f), 20f);
            }

            CozyHudWidgets.Label(emblemRect, "GameTitle", "唐唐笨笨团团镇", TopLeft, TopLeft,
                new Vector2(8f, -38f), new Vector2(cardW - 44f, 46f), 34, CozyUiTheme.FromHex("#FFF4CF"),
                TextAnchor.MiddleCenter, true, uiIconSet);
            CozyHudWidgets.Label(emblemRect, "GameSubtitle", "长草颜团子 · 温馨吃喝住玩 3D 治愈经营", TopLeft, TopLeft,
                new Vector2(8f, -88f), new Vector2(cardW - 44f, 26f), 13, CozyUiTheme.FromHex("#F3E2C5"),
                TextAnchor.MiddleCenter, false, uiIconSet);

            // Menu buttons
            float y = 160f;

            // 1. Continue Game (with sub-label)
            Image contPill = CozyHudWidgets.Pill(cardRect, "BtnContinue", TopLeft, TopLeft,
                new Vector2(24f, -y), new Vector2(cardW - 48f, 64f), CozyUiTheme.PositiveGreen, true, true);
            _continueBtn = CozyHudWidgets.AttachButton((RectTransform)contPill.transform, ContinueLatestTown, CozyUiTheme.PositiveGreen);
            CozyHudWidgets.Label((RectTransform)contPill.transform, "MainLbl", "继续游戏", TopLeft, TopLeft,
                new Vector2(12f, -8f), new Vector2(cardW - 72f, 28f), 20, CozyUiTheme.HeaderText, TextAnchor.MiddleCenter, true, uiIconSet);
            _continueSubText = CozyHudWidgets.Label((RectTransform)contPill.transform, "SubLbl", "检测存档中…", TopLeft, TopLeft,
                new Vector2(12f, -36f), new Vector2(cardW - 72f, 20f), 11, CozyUiTheme.FromHex("#FFF7E4"), TextAnchor.MiddleCenter, false, uiIconSet);

            y += 78f;
            MakeHeroButton(cardRect, "BtnNewGame", "开始新小镇", y, cardW, 54f, CozyUiTheme.HighlightHoney, CozyUiTheme.InkText, StartNewTown);
            y += 66f;
            MakeHeroButton(cardRect, "BtnLoadSave", "读取存档", y, cardW, 50f, CozyUiTheme.CardCream, CozyUiTheme.InkText, () => SetSavesDrawerOpen(!IsSavesDrawerOpen));
            y += 62f;
            MakeHeroButton(cardRect, "BtnSettings", "游戏设置", y, cardW, 50f, CozyUiTheme.CardCream, CozyUiTheme.InkText, () =>
            {
                SetSavesDrawerOpen(false);
                _settingsModal?.SetOpen(true);
            });
            y += 62f;
            MakeHeroButton(cardRect, "BtnQuit", "退出游戏", y, cardW, 48f, CozyUiTheme.FromHex("#F0C8BC"), CozyUiTheme.InkText, QuitGame);

            // Tip footer inside menu card
            CozyHudWidgets.Label(cardRect, "HintFooter", "抓扔团子 · 自由造景 · 1★→5★ 摩天轮烟花庆典", TopLeft, TopLeft,
                new Vector2(16f, -(cardH - 36f)), new Vector2(cardW - 32f, 24f), 11, CozyUiTheme.SubtleText, TextAnchor.MiddleCenter, false, uiIconSet);

            // Bottom-right version pill
            Image verPill = CozyHudWidgets.Pill(_root, "VersionPill", BottomRight, BottomRight,
                new Vector2(-20f, 18f), new Vector2(236f, 30f), CozyUiTheme.FromHex("#FAF4E6", 0.90f), true, false);
            CozyHudWidgets.Label((RectTransform)verPill.transform, "VerText", "正式发售版 v1.0 · 团结引擎 URP",
                TopLeft, TopLeft, Vector2.zero, new Vector2(236f, 30f), 12, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleCenter, true, uiIconSet);

            BuildSavesDrawer();

            _settingsModal = gameObject.AddComponent<PauseSettingsModal>();
            _settingsModal.Build(_root, _audio, uiIconSet, isInGame: false);

            // Fullscreen smooth fade overlay on top
            RectTransform fadeRect = CozyHudWidgets.CreateStretched(_root, "ScreenFade");
            _fadeOverlay = fadeRect.gameObject.AddComponent<Image>();
            _fadeOverlay.color = new Color(0.98f, 0.95f, 0.89f, _fadeAlpha);
            _fadeOverlay.raycastTarget = false;
        }

        private void BuildSavesDrawer()
        {
            const float w = 440f;
            const float h = 368f;
            Image panel = CozyHudWidgets.Panel(_root, "MainMenuSavesDrawer", Center, Center,
                new Vector2(180f, 0f), new Vector2(w, h), CozyUiTheme.PanelCream, true, true);
            _savesDrawer = (RectTransform)panel.transform;

            Image header = CozyHudWidgets.Card(_savesDrawer, "Header", TopLeft, TopLeft,
                new Vector2(8f, -8f), new Vector2(w - 16f, 38f), CozyUiTheme.HeaderCocoa, false, false);
            CozyHudWidgets.Label((RectTransform)header.transform, "Title", "选择存档进入团团镇", TopLeft, TopLeft,
                new Vector2(14f, 0f), new Vector2(w - 66f, 38f), 15, CozyUiTheme.HeaderText, TextAnchor.MiddleLeft, true, uiIconSet);
            CozyHudWidgets.CircleIconButton((RectTransform)header.transform, "Close",
                CozyUiTheme.GetUiIcon(uiIconSet, CozyUiIconId.Close),
                TopLeft, TopLeft, new Vector2(w - 50f, -4f), 30f, () => SetSavesDrawerOpen(false), uiIconSet, CozyUiTheme.PanelCream);

            _slotRows.Clear();
            for (int i = 0; i < TownS7Controller.SlotKeys.Count; i++)
            {
                string key = TownS7Controller.SlotKeys[i];
                float y = 58f + i * 74f;
                Image bg = CozyHudWidgets.Card(_savesDrawer, "Slot_" + key, TopLeft, TopLeft,
                    new Vector2(14f, -y), new Vector2(w - 28f, 66f), CozyUiTheme.CardCream, false, false);
                var rect = (RectTransform)bg.transform;

                Text title = CozyHudWidgets.Label(rect, "Title", TownS7Controller.SlotLabel(key), TopLeft, TopLeft,
                    new Vector2(12f, -6f), new Vector2(280f, 24f), 14, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleLeft, true, uiIconSet);
                Text detail = CozyHudWidgets.Label(rect, "Detail", "空存档槽", TopLeft, TopLeft,
                    new Vector2(12f, -32f), new Vector2(290f, 24f), 12, CozyUiTheme.SubtleText, TextAnchor.MiddleLeft, false, uiIconSet);

                Image btnPill = CozyHudWidgets.Pill(rect, "LoadBtn", TopLeft, TopLeft,
                    new Vector2(w - 122f, -16f), new Vector2(82f, 34f), CozyUiTheme.HighlightHoney, false, true);
                Button loadBtn = CozyHudWidgets.AttachButton((RectTransform)btnPill.transform, () => LoadSpecificSlot(key), CozyUiTheme.HighlightHoney);
                CozyHudWidgets.Label((RectTransform)btnPill.transform, "Lbl", "进入小镇", TopLeft, TopLeft,
                    Vector2.zero, new Vector2(82f, 34f), 12, CozyUiTheme.InkText, TextAnchor.MiddleCenter, true, uiIconSet);

                Image recPill = CozyHudWidgets.Pill(rect, "RecoverBtn", TopLeft, TopLeft,
                    new Vector2(w - 122f, -16f), new Vector2(82f, 34f), CozyUiTheme.WarningCoral, false, true);
                Button recoverBtn = CozyHudWidgets.AttachButton((RectTransform)recPill.transform, () => RecoverBackupSlot(key), CozyUiTheme.WarningCoral);
                CozyHudWidgets.Label((RectTransform)recPill.transform, "Lbl", "恢复备份", TopLeft, TopLeft,
                    Vector2.zero, new Vector2(82f, 34f), 12, CozyUiTheme.HeaderText, TextAnchor.MiddleCenter, true, uiIconSet);
                recoverBtn.gameObject.SetActive(false);

                _slotRows.Add(new SaveSlotRowUi
                {
                    SlotKey = key,
                    Bg = bg,
                    Title = title,
                    Detail = detail,
                    LoadBtn = loadBtn,
                    RecoverBtn = recoverBtn
                });
            }

            _savesDrawer.gameObject.SetActive(false);
        }

        private void MakeHeroButton(Transform parent, string name, string label, float y, float cardW, float h, Color tint, Color textColor, Action onClick)
        {
            Image pill = CozyHudWidgets.Pill(parent, name, TopLeft, TopLeft,
                new Vector2(24f, -y), new Vector2(cardW - 48f, h), tint, true, true);
            CozyHudWidgets.AttachButton((RectTransform)pill.transform, onClick, tint);
            CozyHudWidgets.Label((RectTransform)pill.transform, "Label", label, TopLeft, TopLeft,
                Vector2.zero, new Vector2(cardW - 48f, h), 18, textColor, TextAnchor.MiddleCenter, true, uiIconSet);
        }
    }
}
