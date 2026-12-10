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

        private Button _continueBtn;
        private Text _continueTitle, _continueSubText;
        private readonly List<SaveSlotRowUi> _slotRows = new List<SaveSlotRowUi>(4);

        private string _latestValidSlotKey;
        private Vector3 _pivotPos = new Vector3(4.5f, 1.8f, 1.5f);
        private float _stageTime;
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
                _continueTitle.color = hasSave ? Color.white : CozyUiTheme.HeaderCocoa;
                if (_continueSubText != null)
                {
                    _continueSubText.text = hasSave
                        ? $"{TownS7Controller.SlotLabel(_latestValidSlotKey)} · {latestSummary.starLevel}★ · {latestSummary.populationCount}只团子"
                        : "暂无可用存档 · 请先开启新小镇";
                    _continueSubText.color = hasSave ? CozyUiTheme.HeaderCocoa : CozyUiTheme.SubtleText;
                }
            }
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
            _audio.SetMainMenuThemeActive(true);
            _audio.SetNightModeImmediate(false);
            _audio.SetWeatherImmediate(WorldWeatherType.Sunny);
            _audio.StartBgmPlayback();
        }

        private void UpdateCameraOrbit(float dt)
        {
            _stageTime += dt;
            if (_titleEmblem != null)
                _titleEmblem.anchoredPosition = Vector2.up * (Mathf.Sin(_stageTime * 1.5f) * 3.5f);
            if (stageCamera == null) return;

            float yaw = -22f + Mathf.Sin(_stageTime * 0.18f) * 14f;
            float rad = yaw * Mathf.Deg2Rad;
            const float dist = 33.5f;
            float pitchRad = 24f * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(
                Mathf.Sin(rad) * Mathf.Cos(pitchRad),
                Mathf.Sin(pitchRad),
                -Mathf.Cos(rad) * Mathf.Cos(pitchRad)) * dist;
            Vector3 lookTarget = _pivotPos + new Vector3(-7.0f, 5.0f, -0.7f);
            stageCamera.transform.position = lookTarget + offset;
            stageCamera.transform.LookAt(lookTarget, Vector3.up);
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

            if (showcaseTuanzis != null && _tuanziBasePositions != null)
            {
                float t = _stageTime;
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
            scaler.matchWidthOrHeight = 0.5f;

            _root = (RectTransform)go.transform;

            RectTransform hero = CozyHudWidgets.CreateRect(_root, "MenuActions", CenterLeft, CenterLeft,
                new Vector2(46f, 0f), new Vector2(334f, 420f));
            BuildTitleEmblem(hero);

            Image continuePill = CozyHudWidgets.Pill(hero, "BtnContinue", TopLeft, TopLeft,
                new Vector2(11f, -156f), new Vector2(312f, 66f), CozyUiTheme.PositiveGreen, true, true);
            _continueBtn = CozyHudWidgets.AttachButton(continuePill.rectTransform, ContinueLatestTown, CozyUiTheme.PositiveGreen);
            _continueTitle = CozyHudWidgets.Label(continuePill.rectTransform, "MainLbl", "继续游戏", TopLeft, TopLeft,
                new Vector2(0f, -4f), new Vector2(312f, 32f), 21, Color.white, TextAnchor.MiddleCenter, true, uiIconSet);
            Image saveSummary = CozyHudWidgets.Pill(continuePill.rectTransform, "SaveSummary", CozyHudWidgets.BottomCenter, CozyHudWidgets.BottomCenter,
                new Vector2(0f, 8f), new Vector2(218f, 22f), CozyUiTheme.FromHex("#FFF9EB", 0.90f));
            _continueSubText = CozyHudWidgets.Label(saveSummary.rectTransform, "SubLbl", "检测存档中…", Center, Center,
                Vector2.zero, new Vector2(210f, 22f), 12, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleCenter, true, uiIconSet);

            MakeHeroButton(hero, "BtnNewGame", "开始新小镇", new Vector2(11f, -236f), new Vector2(312f, 54f),
                18, CozyUiTheme.HighlightHoney, StartNewTown);
            MakeHeroButton(hero, "BtnLoadSave", "读取存档", new Vector2(11f, -304f), new Vector2(150f, 46f),
                15, CozyUiTheme.CardCream, () => SetSavesDrawerOpen(true), CozyUiIconId.SaveDisk);
            MakeHeroButton(hero, "BtnSettings", "游戏设置", new Vector2(173f, -304f), new Vector2(150f, 46f),
                15, CozyUiTheme.CardCream, () =>
                {
                    SetSavesDrawerOpen(false);
                    _settingsModal?.SetOpen(true);
                }, CozyUiIconId.Gear);
            MakeHeroButton(hero, "BtnQuit", "退出游戏", new Vector2(11f, -364f), new Vector2(312f, 44f),
                15, CozyUiTheme.FromHex("#F6D2C8"), QuitGame);

            Image verPill = CozyHudWidgets.Pill(_root, "VersionPill", BottomRight, BottomRight,
                new Vector2(-20f, 18f), new Vector2(196f, 28f), CozyUiTheme.FromHex("#FFF9EF", 0.84f));
            CozyHudWidgets.Label(verPill.rectTransform, "VerText", "v1.1 · 团团镇 治愈发售版",
                Center, Center, Vector2.zero, new Vector2(190f, 28f), 12, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleCenter, true, uiIconSet);

            BuildSavesDrawer();

            _settingsModal = gameObject.AddComponent<PauseSettingsModal>();
            _settingsModal.Build(_root, _audio, uiIconSet, isInGame: false);

            // Fullscreen smooth fade overlay on top
            RectTransform fadeRect = CozyHudWidgets.CreateStretched(_root, "ScreenFade");
            _fadeOverlay = fadeRect.gameObject.AddComponent<Image>();
            _fadeOverlay.color = new Color(0.98f, 0.95f, 0.89f, _fadeAlpha);
            _fadeOverlay.raycastTarget = false;

            if (stageCamera != null) TownS7Hud.BindScreenSpaceCamera(_canvas, stageCamera);
            else _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        private void BuildTitleEmblem(Transform hero)
        {
            Image emblem = CozyHudWidgets.Panel(hero, "TitleEmblem", TopLeft, TopLeft, Vector2.zero,
                new Vector2(334f, 138f), CozyUiTheme.PanelCream, true, false);
            _titleEmblem = emblem.rectTransform;
            var topCenter = CozyHudWidgets.TopCenter;
            Image sun = CozyHudWidgets.Circle(_titleEmblem, "TuanziSun", topCenter, Center, Vector2.zero, 52f,
                CozyUiTheme.HighlightHoney, true);
            CozyHudWidgets.Icon(sun.rectTransform, "Tuanzi", CozyUiTheme.GetUiIcon(uiIconSet, CozyUiIconId.Population),
                Center, Center, Vector2.zero, 34f);

            Sprite star = CozyUiTheme.GetUiIcon(uiIconSet, CozyUiIconId.Star);
            Vector2[] starPositions = { new Vector2(-67f, -6f), new Vector2(-44f, 14f), new Vector2(0f, 40f), new Vector2(44f, 14f), new Vector2(67f, -6f) };
            for (int i = 0; i < starPositions.Length; i++)
                CozyHudWidgets.Icon(_titleEmblem, "Star_" + i, star, topCenter, Center, starPositions[i], i == 2 ? 22f : 16f);

            const string title = "唐唐笨笨团团镇";
            Text shadow = CozyHudWidgets.Label(_titleEmblem, "TitleShadow", title, topCenter, topCenter,
                new Vector2(0f, -43f), new Vector2(318f, 50f), 36, CozyUiTheme.FromHex("#A66F49", 0.45f), TextAnchor.MiddleCenter, true, uiIconSet);
            CozyHudWidgets.AddTextOutline(shadow, CozyUiTheme.FromHex("#A66F49", 0.18f), 2f);
            Text heading = CozyHudWidgets.Label(_titleEmblem, "GameTitle", title, topCenter, topCenter,
                new Vector2(0f, -40f), new Vector2(318f, 50f), 36, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleCenter, true, uiIconSet);
            CozyHudWidgets.AddTextOutline(heading, CozyUiTheme.FromHex("#FFF9EC"), 1.6f);

            Image subtitle = CozyHudWidgets.Pill(_titleEmblem, "SubtitlePill", topCenter, topCenter,
                new Vector2(0f, -98f), new Vector2(242f, 26f), CozyUiTheme.HeaderRibbon);
            CozyHudWidgets.Label(subtitle.rectTransform, "GameSubtitle", "长草颜团子 · 3D 治愈微缩小镇", Center, Center,
                Vector2.zero, new Vector2(236f, 26f), 13, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleCenter, true, uiIconSet);
        }

        private void BuildSavesDrawer()
        {
            const float w = 488f;
            const float h = 392f;
            _savesDrawer = CozyHudWidgets.ModalScrim(_root, "MainMenuSavesScrim", () => SetSavesDrawerOpen(false));
            Image panel = CozyHudWidgets.Panel(_savesDrawer, "MainMenuSavesDrawer", Center, Center,
                Vector2.zero, new Vector2(w, h), CozyUiTheme.PanelCream, true, true);
            CozyHudWidgets.RibbonHeader(panel.rectTransform, "选择存档进入团团镇", w - 20f, 42f,
                () => SetSavesDrawerOpen(false), uiIconSet);

            _slotRows.Clear();
            for (int i = 0; i < TownS7Controller.SlotKeys.Count; i++)
            {
                string key = TownS7Controller.SlotKeys[i];
                float y = 64f + i * 78f;
                Image bg = CozyHudWidgets.Card(panel.rectTransform, "Slot_" + key, TopLeft, TopLeft,
                    new Vector2(14f, -y), new Vector2(w - 28f, 70f), CozyUiTheme.CardCream, false, false);
                var rect = (RectTransform)bg.transform;

                Text title = CozyHudWidgets.Label(rect, "Title", TownS7Controller.SlotLabel(key), TopLeft, TopLeft,
                    new Vector2(12f, -6f), new Vector2(280f, 24f), 14, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleLeft, true, uiIconSet);
                Text detail = CozyHudWidgets.Label(rect, "Detail", "空存档槽", TopLeft, TopLeft,
                    new Vector2(12f, -34f), new Vector2(336f, 24f), 13, CozyUiTheme.SubtleText, TextAnchor.MiddleLeft, false, uiIconSet);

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
                    Bg = bg,
                    Title = title,
                    Detail = detail,
                    LoadBtn = loadBtn,
                    RecoverBtn = recoverBtn
                });
            }

            _savesDrawer.gameObject.SetActive(false);
        }

        private void MakeHeroButton(Transform parent, string name, string label, Vector2 position, Vector2 size,
            int fontSize, Color tint, Action onClick, CozyUiIconId? icon = null)
        {
            Image pill = CozyHudWidgets.Pill(parent, name, TopLeft, TopLeft, position, size, tint, true, true);
            CozyHudWidgets.AttachButton(pill.rectTransform, onClick, tint);
            if (icon.HasValue)
                CozyHudWidgets.Icon(pill.rectTransform, "Icon", CozyUiTheme.GetUiIcon(uiIconSet, icon.Value), Center, Center, new Vector2(-35f, 0f), 19f);
            CozyHudWidgets.Label(pill.rectTransform, "Label", label, Center, Center, new Vector2(icon.HasValue ? 12f : 0f, 0f),
                size, fontSize, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleCenter, true, uiIconSet);
        }
    }
}
