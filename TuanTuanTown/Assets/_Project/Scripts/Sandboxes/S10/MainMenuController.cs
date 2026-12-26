using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.Sandbox.S7;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using J = TuanTuanTown.UIAudioPolish.JournalUi;

namespace TuanTuanTown.Sandbox.S10
{
    /// <summary>
    /// Live 3D Miniature Stage + Cream Journal Main Menu for MainMenu.unity.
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
        private Text _loadingLabel;
        private bool _asyncLoadingStarted;

        private Text _startTitle, _slotLabel, _slotDate, _slotStars, _slotPopulation, _slotBuildings, _drawerSub;
        private RectTransform _recent, _landscape;
        private RectTransform _newTown, _loadTown, _settings, _exit;
        private RectTransform _friends, _heart;
        private CanvasGroup _friendsGroup;
        private float _greeting;
        private static readonly Vector2 TitleRest = new Vector2(0, 204);
        // Center the modal in the stage to the right of the journal.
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
            public Image Bg, Art;
            public Text Badge, Date;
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
            // Apply saved graphics quality / render scale / VSync presets before building any UI.
            TownGraphicsSettingsApplier.ApplyCurrentSettings();
            ApplyCozyMenuCursor();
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
                    bool valid = info.exists && !info.isCorrupted;
                    bool backup = !valid && _storage.HasBackup(key);
                    bool empty = !info.exists && !backup;
                    row.Date.gameObject.SetActive(valid);
                    row.LoadBtn.gameObject.SetActive(valid);
                    row.RecoverBtn.gameObject.SetActive(backup);
                    row.Art.color = new Color(1, 1, 1, empty ? .45f : 1f);
                    row.Detail.color = valid || empty ? J.Muted : J.Coral;
                    row.Bg.color = valid || empty ? J.Sand : J.Peach;
                    if (valid)
                    {
                        row.Date.text = DateTime.TryParse(info.savedAtUtc, out DateTime t) ? t.ToLocalTime().ToString("MM-dd HH:mm") : "已保存";
                        row.Detail.text = $"{info.starLevel} 星  ·  {info.populationCount} 只团子  ·  {info.buildingCount} 栋建筑";
                    }
                    else if (empty) row.Detail.text = "尚未保存";
                    else if (!info.exists) row.Detail.text = "可恢复备份";
                    else row.Detail.text = backup ? "存档损坏 · 有备份" : "存档损坏";
                }
            }

            // Rotating auto-save ring (autosave_1..3) can seamlessly continue when newer than any manual slot
            // (or when all manual slots are empty). With only slot_1 present it stays the latest valid slot.
            foreach (string ringSlot in SaveLoadManager.AutoSaveRingSlots)
            {
                TownSaveSlotSummary ringInfo = _storage.InspectSlot(ringSlot);
                if (!ringInfo.exists || ringInfo.isCorrupted) continue;
                DateTime ringParsed = DateTime.TryParse(ringInfo.savedAtUtc, out DateTime ringDt) ? ringDt.ToUniversalTime() : DateTime.MinValue;
                if (_latestValidSlotKey == null || ringParsed > latestUtc)
                {
                    latestUtc = ringParsed;
                    _latestValidSlotKey = ringSlot;
                    latestSummary = ringInfo;
                }
            }

            if (_drawerSub != null)
            {
                bool showSub = latestSummary == null;
                _drawerSub.gameObject.SetActive(showSub);
                _drawerSub.text = showSub ? "暂无存档" : string.Empty;
            }
            for (int i = 0; i < _slotRows.Count; i++)
            {
                bool latest = TownS7Controller.SlotKeys[i] == _latestValidSlotKey;
                _slotRows[i].Badge.gameObject.SetActive(latest);
                if (latest) _slotRows[i].Bg.color = J.Leaf;
            }

            if (_startTitle == null) return;
            bool saved = latestSummary != null;
            _startTitle.text = saved ? "继续游戏" : "开始新小镇";
            _recent.gameObject.SetActive(saved);
            _landscape.gameObject.SetActive(!saved);
            if (saved)
            {
                _slotLabel.text = TownS7Controller.SlotLabel(_latestValidSlotKey);
                _slotDate.text = latestUtc == DateTime.MinValue ? "最近保存" : latestUtc.ToLocalTime().ToString("MM-dd HH:mm");
                _slotStars.text = latestSummary.starLevel.ToString();
                _slotPopulation.text = latestSummary.populationCount.ToString();
                _slotBuildings.text = latestSummary.buildingCount.ToString();
            }
            _newTown.gameObject.SetActive(saved);
            _loadTown.anchoredPosition = new Vector2(saved ? -48 : -122, -185);
            _settings.anchoredPosition = new Vector2(saved ? 48 : 0, -185);
            _exit.anchoredPosition = new Vector2(saved ? 144 : 122, -185);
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
            // Always roll a fresh seed on the dreamy Sakura Spring biome (index 0) so Day 1 Spring matches pink blossoms!
            int seed = TownSessionLaunchRequest.GenerateFreshRandomSeed();
            for (int tries = 0; tries < 64; tries++)
            {
                int candidate = seed + tries * 17;
                if (new System.Random(candidate).Next(5) == 0)
                {
                    seed = candidate;
                    break;
                }
            }
            TownSessionLaunchRequest.RequestNewGame(_storage?.SaveDirectory, seed);
            BeginSceneTransition(TownReleasePaths.TownReleaseSceneName, "小团子们正在给贝贝铺樱花草地…");
        }

        public void ContinueLatestTown()
        {
            if (_transitioning || string.IsNullOrEmpty(_latestValidSlotKey)) return;
            TownSessionLaunchRequest.RequestLoadSlot(_latestValidSlotKey, _storage?.SaveDirectory);
            BeginSceneTransition(TownReleasePaths.TownReleaseSceneName, "正在打开贝贝的团团镇…");
        }

        public void LoadSpecificSlot(string slotKey)
        {
            if (_transitioning || string.IsNullOrEmpty(slotKey)) return;
            TownSessionLaunchRequest.RequestLoadSlot(slotKey, _storage?.SaveDirectory);
            BeginSceneTransition(TownReleasePaths.TownReleaseSceneName, "正在打开贝贝的团团镇…");
        }

        public void RecoverBackupSlot(string slotKey)
        {
            if (_storage == null || string.IsNullOrEmpty(slotKey)) return;
            bool restored = _storage.TryRestoreBackupToPrimary(slotKey, out _);
            RefreshContinueAndSlots();
            if (!restored && _drawerSub != null)
            {
                _drawerSub.gameObject.SetActive(true);
                _drawerSub.text = "备份恢复失败";
            }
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
                // Give the sticker its own hold and fade, independent of the camera push.
                // Both ends of the 32-second loop meet at full opacity.
                float away = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(6.5f, 9.5f, _stageTime))
                           - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(28f, 31.5f, _stageTime));
                _friendsGroup.alpha = 1f - away;
                _friendsGroup.interactable = _friendsGroup.blocksRaycasts = away < .65f;
                _greeting = Mathf.MoveTowards(_greeting, 0f, dt / 1.35f);
                float t = 1f - _greeting;
                float hop = Mathf.Sin(Mathf.Clamp01(t * 2f) * Mathf.PI);
                _friends.anchoredPosition = new Vector2(-18, 15 + Mathf.Sin(_stageTime * Mathf.PI / 2) * 3 + hop * 11 - away * 32);
                if (_heart.gameObject.activeSelf)
                {
                    _heart.anchoredPosition = new Vector2(-87 - 12 * t, 123 + 68 * t);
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

        private static void ApplyCozyMenuCursor()
        {
            if (Application.isBatchMode) return;
            var openTex = Resources.Load<Texture2D>("Cursors/Cursor_HandOpen");
            if (openTex != null) Cursor.SetCursor(openTex, new Vector2(8f, 6f), CursorMode.Auto);
        }

        private void BeginSceneTransition(string targetScene, string loadingTip = "正在前往团团镇…")
        {
            _transitioning = true;
            _asyncLoadingStarted = false;
            _pendingSceneToLoad = targetScene;
            if (_fadeOverlay != null)
            {
                _fadeOverlay.transform.SetAsLastSibling();
                _fadeOverlay.raycastTarget = true;
            }
            if (_loadingLabel != null)
            {
                _loadingLabel.text = loadingTip;
                _loadingLabel.gameObject.SetActive(true);
            }
        }

        private void UpdateFade(float dt)
        {
            if (_fadeOverlay == null) return;
            if (_transitioning)
            {
                _fadeAlpha = Mathf.MoveTowards(_fadeAlpha, 1f, dt / 0.25f);
                _fadeOverlay.color = new Color(0.98f, 0.95f, 0.89f, _fadeAlpha);
                if (_fadeAlpha >= 0.99f && !string.IsNullOrEmpty(_pendingSceneToLoad) && !_asyncLoadingStarted)
                {
                    _asyncLoadingStarted = true;
                    string scene = _pendingSceneToLoad;
                    _pendingSceneToLoad = null;
                    SceneManager.LoadSceneAsync(scene);
                }
            }
            else if (_fadeAlpha > 0f)
            {
                _fadeAlpha = Mathf.MoveTowards(_fadeAlpha, 0f, dt / 0.35f);
                _fadeOverlay.color = new Color(0.98f, 0.95f, 0.89f, _fadeAlpha);
                if (_fadeAlpha <= 0.01f)
                {
                    _fadeOverlay.raycastTarget = false;
                    if (_loadingLabel != null) _loadingLabel.gameObject.SetActive(false);
                }
            }
        }

        // -------------------------------------------------------------------
        // Cream Journal Main Menu UI Construction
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
            BuildJournalMenu();
            BuildSavesDrawer();

            _settingsModal = gameObject.AddComponent<PauseSettingsModal>();
            _settingsModal.Build(_root, _audio, uiIconSet, isInGame: false);
            _settingsModal.DialogRoot.anchoredPosition = StageCenter;

            // Fullscreen smooth fade overlay on top with friendly loading text
            RectTransform fadeRect = CozyHudWidgets.CreateStretched(_root, "ScreenFade");
            _fadeOverlay = fadeRect.gameObject.AddComponent<Image>();
            _fadeOverlay.color = new Color(0.98f, 0.95f, 0.89f, _fadeAlpha);
            _fadeOverlay.raycastTarget = false;
            _loadingLabel = CozyHudWidgets.Label(fadeRect, "LoadingTip", "小团子们正在准备中…", Center, Center,
                Vector2.zero, new Vector2(480f, 44f), 22, J.Ink, TextAnchor.MiddleCenter, true, uiIconSet);
            _loadingLabel.gameObject.SetActive(false);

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

        private void BuildJournalMenu()
        {
            if (stageCamera != null) stageCamera.backgroundColor = new Color(.71f, .92f, 1f);
            var sky = CozyHudWidgets.CreateStretched(_root, "Sky");
            _sky = sky.gameObject.AddComponent<CanvasGroup>();
            var topRight = CozyHudWidgets.TopRight;
            Artwork(sky, "Cloud", topRight, topRight, new Vector2(-32, -42), new Vector2(168, 64)).color =
                new Color(1, 1, 1, .84f);
            Artwork(sky, "Cloud", topRight, topRight, new Vector2(-223, -92), new Vector2(76, 29)).color =
                new Color(1, 1, 1, .66f);

            // The spine occupies the left edge. Centre the contents on the writable page.
            var book = J.Box(_root, "Journal", "journal_cover", 0, 0, 514, 720, false, CenterLeft);
            var hero = CozyHudWidgets.CreateRect(book.transform, "MenuActions", CenterLeft, Center,
                new Vector2(262, 0), new Vector2(420, 680));
            _titleEmblem = Artwork(hero, "Title", Center, Center, TitleRest, new Vector2(386, 193)).rectTransform;
            _titleEmblem.localRotation = Quaternion.Euler(0, 0, 2);

            _landscape = J.Box(hero, "Landscape", "journal_postcard", 0, -45, 372, 100, false, Center).rectTransform;
            _recent = J.Box(hero, "BtnRecent", "journal_village", 0, -45, 372, 100, true, Center).rectTransform;
            CozyHudWidgets.AttachButton(_recent, () => SetSavesDrawerOpen(true), Color.white);
            _slotLabel = J.Text(_recent, uiIconSet, "", 150, 13, 90, 27, 18, J.Ink, TextAnchor.MiddleLeft);
            _slotDate = J.Text(_recent, uiIconSet, "", 238, 15, 95, 24, 14, J.Muted, TextAnchor.MiddleRight, false);
            J.Icon(_recent, "art_star", 147, 50, 26);
            _slotStars = J.Text(_recent, uiIconSet, "", 175, 49, 35, 28, 16, J.Ink, TextAnchor.MiddleLeft);
            J.Icon(_recent, "art_tuan", 203, 48, 30);
            _slotPopulation = J.Text(_recent, uiIconSet, "", 235, 49, 38, 28, 16, J.Ink, TextAnchor.MiddleLeft);
            J.Icon(_recent, "art_build", 271, 49, 28);
            _slotBuildings = J.Text(_recent, uiIconSet, "", 301, 49, 40, 28, 16, J.Ink, TextAnchor.MiddleLeft);

            var start = J.Box(hero, "BtnStart", "journal_play", 0, 61, 372, 88, true, Center);
            CozyHudWidgets.AttachButton(start.rectTransform, () =>
            {
                if (string.IsNullOrEmpty(_latestValidSlotKey)) StartNewTown();
                else ContinueLatestTown();
            }, Color.white);
            _startTitle = J.Text(start.transform, uiIconSet, "", 78, 14, 216, 46, 28, Color.white);
            _startTitle.name = "MainLbl";
            CozyHudWidgets.AddTextOutline(_startTitle, CozyUiTheme.FromHex("#216A54"), 1.1f);

            _newTown = MenuAction(hero, "New", "新建小镇", StartNewTown);
            _loadTown = MenuAction(hero, "Saves", "读取存档", () => SetSavesDrawerOpen(true));
            _settings = MenuAction(hero, "Settings", "游戏设置", () =>
            {
                SetSavesDrawerOpen(false);
                _settingsModal.SetOpen(true);
            });
            _exit = MenuAction(hero, "Exit", "退出游戏", QuitGame);
            CozyHudWidgets.Label(hero, "Version", "v" + Application.version, Center, Center, new Vector2(0, -279),
                new Vector2(140, 22), 14, J.Muted, TextAnchor.MiddleCenter, true, uiIconSet);

            var welcome = CozyHudWidgets.CreateRect(_root, "Welcome", BottomRight, BottomRight, Vector2.zero,
                new Vector2(336, 210));
            _friendsGroup = welcome.gameObject.AddComponent<CanvasGroup>();
            var hello = Artwork(welcome, "Friends", BottomRight, BottomRight, new Vector2(-18, 15),
                new Vector2(306, 136), true);
            _friends = hello.rectTransform;
            _heart = Artwork(welcome, "Heart", BottomRight, Center, Vector2.zero, new Vector2(35, 35)).rectTransform;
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
                new Vector2(-144, -185), new Vector2(94, 110));
            var button = CozyHudWidgets.AttachButton(hit.rectTransform, click, Color.white);
            hit.color = Color.clear;
            button.transition = Selectable.Transition.None;
            Artwork(hit.transform, art, Center, Center, new Vector2(0, 14), new Vector2(72, 76));
            CozyHudWidgets.Label(hit.transform, "Label", label, Center, Center, new Vector2(0, -42),
                new Vector2(92, 28), 16, J.Ink, TextAnchor.MiddleCenter, true, uiIconSet);
            return hit.rectTransform;
        }

        private void BuildSavesDrawer()
        {
            const float w = 540;
            const float h = 454;
            _savesDrawer = CozyHudWidgets.ModalScrim(_root, "MainMenuSavesScrim", () => SetSavesDrawerOpen(false));
            var page = J.Box(_savesDrawer, "MainMenuSavesDrawer", "paper", StageCenter.x, 0, w, h, true, Center).rectTransform;
            _drawerSub = J.Heading(page, uiIconSet, "art_book", "小镇存档", () => SetSavesDrawerOpen(false), hasSubtitle: false);

            _slotRows.Clear();
            for (int i = 0; i < TownS7Controller.SlotKeys.Count; i++)
            {
                string key = TownS7Controller.SlotKeys[i];
                var bg = J.Box(page, "Slot_" + key, "flat", 22, 77 + i * 89, w - 44, 80);
                var rect = bg.rectTransform;
                var art = J.Icon(rect, J.Plants[i], 13, 13, 54);
                var title = J.Text(rect, uiIconSet, "", 78, 10, 84, 27, 18, J.Ink, TextAnchor.MiddleLeft);
                title.resizeTextForBestFit = true;
                title.resizeTextMinSize = 13;
                title.resizeTextMaxSize = 18;
                var badge = J.Text(rect, uiIconSet, "最近游玩", 164, 12, 72, 24, 13, J.Mint);
                var detail = J.Text(rect, uiIconSet, "", 78, 42, 296, 24, 14, J.Muted, TextAnchor.MiddleLeft, false);
                Button loadBtn = J.ActionButton(rect, uiIconSet, "进入小镇", () => LoadSpecificSlot(key), 376, 19, 104, 42, true, 15);
                loadBtn.name = "LoadBtn";
                Button recoverBtn = J.ActionButton(rect, uiIconSet, "恢复备份", () => RecoverBackupSlot(key), 376, 19, 104, 42, false, 15);
                J.Tint(recoverBtn, J.Honey);
                recoverBtn.name = "RecoverBtn";
                recoverBtn.gameObject.SetActive(false);
                _slotRows.Add(new SaveSlotRowUi
                {
                    Bg = bg,
                    Art = art,
                    Title = title,
                    Badge = badge,
                    Date = J.Text(rect, uiIconSet, "", 250, 12, 102, 24, 14, J.Muted, TextAnchor.MiddleRight, false),
                    Detail = detail,
                    LoadBtn = loadBtn,
                    RecoverBtn = recoverBtn
                });
            }
            _savesDrawer.gameObject.SetActive(false);
        }
    }
}
