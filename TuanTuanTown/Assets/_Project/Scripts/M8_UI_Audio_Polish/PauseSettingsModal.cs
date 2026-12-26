using System;
using UnityEngine;
using UnityEngine.UI;

namespace TuanTuanTown.UIAudioPolish
{
    /// <summary>
    /// Cozy Candy-Styled Pause &amp; Settings Modal shared by MainMenu and Town_Release.
    /// * Binds 5 AudioMixer sliders (Master / BGM / SFX / Ambience / UI) live with PlayerPrefs persistence.
    /// * Provides Fullscreen toggle, Resolution preset cycling, Quality level cycling, and in-game pause/saves/menu/quit.
    /// * Safely pauses Time.timeScale = 0 and ducks BGM (-6 dB) while open in gameplay, always restoring on close/destroy.
    /// </summary>
    public sealed class PauseSettingsModal : MonoBehaviour
    {
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        private TownAudioController _audio;
        private CozyUiIconSetSO _iconSet;
        private bool _isInGame;
        private Action _onOpenSaves;
        private Action _onOpenLoadSaves;
        private Action _onReturnMainMenu;
        private Action _onQuitGame;
        private Action _onRestartTutorial;
        private Func<string> _getAutoSaveStatus;

        private RectTransform _scrimRoot;
        private RectTransform _dialogRoot;
        private Slider _masterSlider, _bgmSlider, _sfxSlider, _ambSlider, _uiSlider;
        private Text _masterVal, _bgmVal, _sfxVal, _ambVal, _uiVal;
        private Text _resText, _qualityText, _fpsText, _autoSaveIntervalText, _autoSaveStatusText;
        private Button _fullscreenBtn, _autoSaveToggleBtn;
        private Button _voiceToggleBtn, _ssaoToggleBtn, _bloomToggleBtn, _vsyncToggleBtn;
        private Button[] _uiScaleBtns;
        private int _resIndex;
        private int _fpsIndex;
        private int _autoSaveIntervalIndex;
        private bool _pendingFullscreen;
        private bool _built;
        private bool _isOpen;
        private bool _pausedTimeScale;

        public RectTransform ScrimRoot => _scrimRoot;
        public RectTransform DialogRoot => _dialogRoot;
        public bool IsOpen => _isOpen;

        public void Build(
            RectTransform canvasRoot,
            TownAudioController audioController,
            CozyUiIconSetSO iconSet,
            bool isInGame,
            Action<RectTransform> registerBlocker = null,
            Action onOpenSaves = null,
            Action onReturnMainMenu = null,
            Action onQuitGame = null,
            Action onRestartTutorial = null,
            Func<string> getAutoSaveStatus = null,
            Action onOpenLoadSaves = null)
        {
            if (_built || canvasRoot == null) return;
            _built = true;
            _audio = audioController;
            _iconSet = iconSet;
            _isInGame = isInGame;
            _onOpenSaves = onOpenSaves;
            _onOpenLoadSaves = onOpenLoadSaves ?? onOpenSaves;
            _onReturnMainMenu = onReturnMainMenu;
            _onQuitGame = onQuitGame;
            _onRestartTutorial = onRestartTutorial;
            _getAutoSaveStatus = getAutoSaveStatus;
            _resIndex = TownAudioSettings.FindNearestResolutionPresetIndex();
            _fpsIndex = TownAudioSettings.FindFrameRatePresetIndex();
            _autoSaveIntervalIndex = TownAudioSettings.FindAutoSaveIntervalPresetIndex();
            _pendingFullscreen = Screen.fullScreen;

            _scrimRoot = CozyHudWidgets.ModalScrim(canvasRoot, "S10_PauseSettingsScrim");
            registerBlocker?.Invoke(_scrimRoot);

            float width = isInGame ? 706f : 516f;
            const float sectionWidth = 488f;
            float height = isInGame ? 536f : 566f;
            Image dialog = CozyHudWidgets.Panel(_scrimRoot, "S10_PauseSettingsDialog", Center, Center,
                Vector2.zero, new Vector2(width, height));
            _dialogRoot = dialog.rectTransform;
            CozyHudWidgets.RibbonHeader(_dialogRoot, isInGame ? "暂停与游戏设置" : "游戏设置", width - 20f, 42f,
                () => SetOpen(false), _iconSet);

            JournalUi.Bookmark(_dialogRoot, "art_clock");
            var audioCard = CozyHudWidgets.Card(_dialogRoot, "AudioCard", TopLeft, TopLeft,
                new Vector2(14f, -62f), new Vector2(sectionWidth, 172f)).rectTransform;
            CozyHudWidgets.Label(audioCard, "AudioSec", "音频", TopLeft, TopLeft, new Vector2(14f, -6f),
                new Vector2(158f, 24f), 15, CozyUiTheme.HeaderCocoa, bold: true, iconSet: _iconSet);
            CozyHudWidgets.IconPillButton(audioCard, "TestSfxBtn", "试听音效", null, TopLeft, TopLeft,
                new Vector2(sectionWidth - 116f, -6f), new Vector2(102f, 25f),
                () => _audio?.PlaySfx(_audio.AudioBank?.sfxCoinChime, 0.62f, 0.35f, 0f),
                _iconSet, 13, CozyUiTheme.PositiveGreen);
            // Compact Tuanzi voice toggle pill left of the SFX preview button (x=256..364, y=6..31).
            _voiceToggleBtn = MakeBtn(audioCard, "VoiceToggleBtn", "团子拟声：开", 256f, 6f, 108f, 25f,
                ToggleVoice, CozyUiTheme.PositiveGreen, 12);

            BuildVolRow(audioCard, "主音量", 33f, _audio != null ? _audio.MasterVolume : TownAudioSettings.MasterVolume,
                v => { if (_audio != null) _audio.SetMasterVolume(v); else TownAudioSettings.MasterVolume = v; },
                CozyUiTheme.HighlightHoney, out _masterSlider, out _masterVal);
            BuildVolRow(audioCard, "昼夜音乐", 58f, _audio != null ? _audio.BgmVolume : TownAudioSettings.BgmVolume,
                v => { if (_audio != null) _audio.SetBgmVolume(v); else TownAudioSettings.BgmVolume = v; },
                JournalUi.Mint, out _bgmSlider, out _bgmVal);
            BuildVolRow(audioCard, "互动音效", 83f, _audio != null ? _audio.SfxVolume : TownAudioSettings.SfxVolume,
                v => { if (_audio != null) _audio.SetSfxVolume(v); else TownAudioSettings.SfxVolume = v; },
                JournalUi.Mint, out _sfxSlider, out _sfxVal);
            BuildVolRow(audioCard, "天气环境", 108f, _audio != null ? _audio.AmbienceVolume : TownAudioSettings.AmbienceVolume,
                v => { if (_audio != null) _audio.SetAmbienceVolume(v); else TownAudioSettings.AmbienceVolume = v; },
                CozyUiTheme.PositiveGreen, out _ambSlider, out _ambVal);
            BuildVolRow(audioCard, "界面点击", 133f, _audio != null ? _audio.UiVolume : TownAudioSettings.UiVolume,
                v => { if (_audio != null) _audio.SetUiVolume(v); else TownAudioSettings.UiVolume = v; },
                JournalUi.Mint, out _uiSlider, out _uiVal);

            var testLabel = audioCard.Find("TestSfxBtn")?.GetComponentInChildren<Text>(true);
            if (testLabel != null) testLabel.color = Color.white;
            var displayCard = CozyHudWidgets.Card(_dialogRoot, "DisplayCard", TopLeft, TopLeft,
                new Vector2(14f, -242f), new Vector2(sectionWidth, 204f)).rectTransform;
            CozyHudWidgets.Label(displayCard, "DisplaySec", "画面与窗口", TopLeft, TopLeft, new Vector2(14f, -6f),
                new Vector2(158f, 24f), 15, CozyUiTheme.HeaderCocoa, bold: true, iconSet: _iconSet);
            _resText = BuildStepper(displayCard, "Res", "分辨率", 32f, CycleResolution);
            _qualityText = BuildStepper(displayCard, "Qual", "画质档", 66f, CycleQuality);
            _fpsText = BuildStepper(displayCard, "Fps", "帧率", 100f, CycleFrameRate);
            _fullscreenBtn = MakeBtn(displayCard, "FullscreenBtn", "显示：窗口", 252f, 32f, 222f, 28f,
                ToggleFullscreen, CozyUiTheme.HeaderText, 13);

            if (isInGame && _onRestartTutorial != null)
            {
                MakeBtn(displayCard, "RestartTutBtn", "重看新手引导", 252f, 66f, 222f, 28f, () =>
                {
                    SetOpen(false);
                    _onRestartTutorial();
                }, CozyUiTheme.HeaderText, 13);
            }

            // Compact global UI scale selector (75% / 80% / 90% / 100%)
            CozyHudWidgets.Label(displayCard, "UiScaleLbl", "界面大小", TopLeft, TopLeft, new Vector2(14f, -134f),
                new Vector2(60f, 28f), 13, CozyUiTheme.InkText, bold: true, iconSet: _iconSet);
            int presetCount = TownAudioSettings.UiScalePresets.Length;
            _uiScaleBtns = new Button[presetCount];
            const float scaleStartX = 78f;
            const float scalePillW = 94f;
            const float scalePillGap = 6f;
            for (int i = 0; i < presetCount; i++)
            {
                int capturedPercent = TownAudioSettings.UiScalePresets[i];
                float px = scaleStartX + i * (scalePillW + scalePillGap);
                _uiScaleBtns[i] = MakeBtn(displayCard, $"UiScaleBtn_{capturedPercent}", $"{capturedPercent}%",
                    px, 134f, scalePillW, 28f, () => SelectUiScalePercent(capturedPercent), CozyUiTheme.CardCream, 13);
            }

            // Tidy compact graphics pill row at y=168..196 — zero overlap with the y=134..162 UI scale row.
            const float gfxPillW = 148f;
            const float gfxPillGap = 8f;
            _ssaoToggleBtn = MakeBtn(displayCard, "SsaoToggleBtn", "SSAO：开", 14f, 168f, gfxPillW, 28f,
                ToggleSsao, CozyUiTheme.PositiveGreen, 13);
            _bloomToggleBtn = MakeBtn(displayCard, "BloomToggleBtn", "柔光：开", 14f + gfxPillW + gfxPillGap, 168f, gfxPillW, 28f,
                ToggleBloom, CozyUiTheme.PositiveGreen, 13);
            _vsyncToggleBtn = MakeBtn(displayCard, "VSyncToggleBtn", "垂直同步：开", 14f + (gfxPillW + gfxPillGap) * 2f, 168f, gfxPillW, 28f,
                ToggleVSync, CozyUiTheme.CardCream, 13);

            var autoSaveCard = CozyHudWidgets.Card(_dialogRoot, "AutoSaveCard", TopLeft, TopLeft,
                new Vector2(14f, -450f), new Vector2(sectionWidth, 68f)).rectTransform;
            CozyHudWidgets.Label(autoSaveCard, "AutoSaveSec", "自动存档", TopLeft, TopLeft, new Vector2(14f, -6f),
                new Vector2(108f, 24f), 15, CozyUiTheme.HeaderCocoa, bold: true, iconSet: _iconSet);
            _autoSaveStatusText = CozyHudWidgets.Label(autoSaveCard, "AutoSaveStatus", string.Empty,
                TopLeft, TopLeft, new Vector2(120f, -7f), new Vector2(sectionWidth - 134f, 22f),
                12, CozyUiTheme.SubtleText, TextAnchor.MiddleRight, false, _iconSet);
            _autoSaveToggleBtn = MakeBtn(autoSaveCard, "AutoSaveToggleBtn", "自动存档：开启", 14f, 32f, 222f, 28f,
                ToggleAutoSave, CozyUiTheme.PositiveGreen, 13);
            _autoSaveIntervalText = BuildStepperAt(autoSaveCard, "AutoSaveInt", "间隔", 252f, 32f, CycleAutoSaveInterval);

            if (isInGame)
            {
                // Right column: clean vertical stack of game actions with Save & Load cleanly separated!
                const float colX = 514f;
                const float colW = 178f;
                var menuCard = CozyHudWidgets.Card(_dialogRoot, "PauseActionColumn", TopLeft, TopLeft,
                    new Vector2(colX, -62f), new Vector2(colW, 458f), CozyUiTheme.CardCream).rectTransform;
                CozyHudWidgets.Label(menuCard, "ActionSec", "菜单操作", TopLeft, TopLeft, new Vector2(12f, -7f),
                    new Vector2(colW - 24f, 24f), 15, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleCenter, true, _iconSet);

                const float btnX = 12f;
                const float btnW = colW - 24f;
                const float btnH = 58f;
                MakeBtn(menuCard, "ResumeBtn", "继续游玩", btnX, 44f, btnW, btnH, () => SetOpen(false), CozyUiTheme.PositiveGreen, 16, Color.white);
                MakeBtn(menuCard, "SaveGameBtn", "保存游戏", btnX, 114f, btnW, btnH, () =>
                {
                    SetOpen(false);
                    _onOpenSaves?.Invoke();
                }, CozyUiTheme.HighlightHoney, 15);
                MakeBtn(menuCard, "LoadGameBtn", "读取存档", btnX, 184f, btnW, btnH, () =>
                {
                    SetOpen(false);
                    _onOpenLoadSaves?.Invoke();
                }, JournalUi.Leaf, 15);

                CozyHudWidgets.Card(menuCard, "ActionDivider", TopLeft, TopLeft,
                    new Vector2(18f, -262f), new Vector2(colW - 36f, 2f), CozyUiTheme.PillDivider, false, false);

                MakeBtn(menuCard, "MainMenuBtn", "返回主菜单", btnX, 284f, btnW, btnH, () =>
                {
                    SetOpen(false);
                    _onReturnMainMenu?.Invoke();
                }, CozyUiTheme.HeaderText, 15);
                MakeBtn(menuCard, "QuitBtn", "退出游戏", btnX, 354f, btnW, btnH, () =>
                {
                    SetOpen(false);
                    _onQuitGame?.Invoke();
                }, Color.Lerp(CozyUiTheme.WarningCoral, CozyUiTheme.HeaderText, 0.35f), 15);
            }
            else
            {
                MakeBtn(_dialogRoot, "CloseSettingsBtn", "保存并返回", (width - 208f) * 0.5f, 522f, 208f, 34f,
                    () => SetOpen(false), CozyUiTheme.HighlightHoney, 14);
            }

            TownAudioSettings.UiScaleChanged += OnUiScaleChanged;
            _scrimRoot.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            TownAudioSettings.SaveImmediate();
            RestoreTimeAndDucking();
        }

        private void OnDestroy()
        {
            TownAudioSettings.UiScaleChanged -= OnUiScaleChanged;
            TownAudioSettings.SaveImmediate();
            RestoreTimeAndDucking();
        }

        private void OnUiScaleChanged(int _)
        {
            if (_built && _isOpen) Refresh();
        }

        public void SelectUiScalePercent(int percent)
        {
            TownAudioSettings.SetUiScalePercent(percent);
            Refresh();
        }

        public void SetOpen(bool open)
        {
            if (!_built || _scrimRoot == null) return;
            _isOpen = open;
            _scrimRoot.gameObject.SetActive(open);
            if (open)
            {
                _resIndex = TownAudioSettings.FindNearestResolutionPresetIndex();
                _fpsIndex = TownAudioSettings.FindFrameRatePresetIndex();
                _autoSaveIntervalIndex = TownAudioSettings.FindAutoSaveIntervalPresetIndex();
                _pendingFullscreen = Screen.fullScreen;
                _scrimRoot.SetAsLastSibling();
                FitDialogToViewport();
                if (_isInGame)
                {
                    Time.timeScale = 0f;
                    _pausedTimeScale = true;
                    _audio?.SetPausedDucking(true);
                }
                Refresh();
            }
            else
            {
                TownAudioSettings.SaveImmediate();
                RestoreTimeAndDucking();
            }
        }

        public void Toggle() => SetOpen(!_isOpen);

        public void Refresh()
        {
            if (!_built) return;
            FitDialogToViewport();
            float m = _audio != null ? _audio.MasterVolume : TownAudioSettings.MasterVolume;
            float b = _audio != null ? _audio.BgmVolume : TownAudioSettings.BgmVolume;
            float s = _audio != null ? _audio.SfxVolume : TownAudioSettings.SfxVolume;
            float a = _audio != null ? _audio.AmbienceVolume : TownAudioSettings.AmbienceVolume;
            float u = _audio != null ? _audio.UiVolume : TownAudioSettings.UiVolume;

            SyncSlider(_masterSlider, _masterVal, m);
            SyncSlider(_bgmSlider, _bgmVal, b);
            SyncSlider(_sfxSlider, _sfxVal, s);
            SyncSlider(_ambSlider, _ambVal, a);
            SyncSlider(_uiSlider, _uiVal, u);

            Vector2Int res = TownAudioSettings.ResolutionPresets[Mathf.Clamp(_resIndex, 0, TownAudioSettings.ResolutionPresets.Length - 1)];
            if (_resText != null) _resText.text = TownAudioSettings.FormatResolutionLabel(res);
            if (_fullscreenBtn != null)
            {
                var lbl = _fullscreenBtn.GetComponentInChildren<Text>();
                if (lbl != null) lbl.text = _pendingFullscreen ? "显示：全屏" : "显示：窗口";
                CozyHudWidgets.SetButtonTint(_fullscreenBtn, _pendingFullscreen ? CozyUiTheme.HighlightHoney : JournalUi.Sand);
            }
            if (_qualityText != null)
                _qualityText.text = TownAudioSettings.FormatQualityTierLabel(TownAudioSettings.GraphicsQualityTier);

            if (_voiceToggleBtn != null)
            {
                var voiceLbl = _voiceToggleBtn.GetComponentInChildren<Text>();
                bool voiceOn = TownAudioSettings.VoiceEnabled;
                if (voiceLbl != null)
                {
                    voiceLbl.text = voiceOn ? "团子拟声：开" : "团子拟声：关";
                    voiceLbl.color = voiceOn ? Color.white : CozyUiTheme.InkText;
                }
                CozyHudWidgets.SetButtonTint(_voiceToggleBtn, voiceOn ? CozyUiTheme.PositiveGreen : JournalUi.Sand);
            }
            RefreshTogglePill(_ssaoToggleBtn, "SSAO", TownAudioSettings.SsaoEnabled);
            RefreshTogglePill(_bloomToggleBtn, "柔光", TownAudioSettings.BloomEnabled);
            RefreshTogglePill(_vsyncToggleBtn, "垂直同步", TownAudioSettings.VSyncEnabled);
            if (_fpsText != null)
            {
                int fps = TownAudioSettings.FrameRatePresets[Mathf.Clamp(_fpsIndex, 0, TownAudioSettings.FrameRatePresets.Length - 1)];
                _fpsText.text = TownAudioSettings.FormatFrameRateLabel(fps);
            }
            if (_uiScaleBtns != null)
            {
                int activeScale = TownAudioSettings.UiScalePercent;
                for (int i = 0; i < _uiScaleBtns.Length && i < TownAudioSettings.UiScalePresets.Length; i++)
                {
                    if (_uiScaleBtns[i] == null) continue;
                    bool isActive = TownAudioSettings.UiScalePresets[i] == activeScale;
                    CozyHudWidgets.SetButtonTint(_uiScaleBtns[i], isActive ? CozyUiTheme.HighlightHoney : JournalUi.Sand);
                }
            }

            bool autoEnabled = TownAudioSettings.AutoSaveEnabled;
            int intervalMin = TownAudioSettings.AutoSaveIntervalMinutes;
            if (_autoSaveToggleBtn != null)
            {
                var lbl = _autoSaveToggleBtn.GetComponentInChildren<Text>();
                if (lbl != null)
                {
                    lbl.text = autoEnabled ? "自动存档：开启" : "自动存档：关闭";
                    lbl.color = autoEnabled ? Color.white : CozyUiTheme.InkText;
                }
                CozyHudWidgets.SetButtonTint(_autoSaveToggleBtn, autoEnabled ? CozyUiTheme.PositiveGreen : JournalUi.Sand);
            }
            if (_autoSaveIntervalText != null)
            {
                _autoSaveIntervalText.text = $"{intervalMin} 分钟";
                _autoSaveIntervalText.color = autoEnabled ? CozyUiTheme.InkText : CozyUiTheme.SubtleText;
            }
            if (_autoSaveStatusText != null)
            {
                string custom = _getAutoSaveStatus?.Invoke();
                _autoSaveStatusText.text = !string.IsNullOrEmpty(custom)
                    ? custom
                    : (autoEnabled ? string.Empty : "已关闭");
            }
        }

        private void BuildVolRow(Transform parent, string label, float y, float initial, Action<float> onChanged,
            Color fillTint, out Slider slider, out Text valText)
        {
            CozyHudWidgets.Label(parent, "Lbl_" + label, label, TopLeft, TopLeft, new Vector2(14f, -y),
                new Vector2(72f, 24f), 13, CozyUiTheme.InkText, bold: true, iconSet: _iconSet);
            slider = CozyHudWidgets.CreateSlider(parent, "Slider_" + label, TopLeft, TopLeft,
                new Vector2(90f, -(y + 4f)), new Vector2(310f, 16f), initial,
                v => { onChanged(v); Refresh(); }, fillTint);
            Image valuePill = CozyHudWidgets.Pill(parent, "ValuePill_" + label, TopLeft, TopLeft,
                new Vector2(418f, -y), new Vector2(56f, 24f), CozyUiTheme.HeaderText);
            valText = CozyHudWidgets.Label(valuePill.rectTransform, "Val_" + label, $"{Mathf.RoundToInt(initial * 100f)}%",
                Center, Center, Vector2.zero, new Vector2(56f, 24f), 13, CozyUiTheme.InkText, TextAnchor.MiddleCenter, true, _iconSet);
        }

        private Text BuildStepper(Transform parent, string key, string label, float y, Action<int> onCycle)
        {
            return BuildStepperAt(parent, key, label, 14f, y, onCycle);
        }

        private Text BuildStepperAt(Transform parent, string key, string label, float x, float y, Action<int> onCycle)
        {
            float labelW = x > 100f ? 42f : 52f;
            float trackW = x > 100f ? 176f : 168f;
            CozyHudWidgets.Label(parent, key + "Lbl", label, TopLeft, TopLeft, new Vector2(x, -y),
                new Vector2(labelW, 28f), 13, CozyUiTheme.InkText, bold: true, iconSet: _iconSet);
            float trackX = x + labelW + 4f;
            CozyHudWidgets.Pill(parent, key + "Track", TopLeft, TopLeft, new Vector2(trackX, -y),
                new Vector2(trackW, 28f), CozyUiTheme.SoftRecess);
            CozyHudWidgets.CircleGlyphButton(parent, key + "Prev", "‹", TopLeft, TopLeft,
                new Vector2(trackX + 1f, -(y + 1f)), 26f, () => onCycle(-1), _iconSet, CozyUiTheme.HeaderText);
            CozyHudWidgets.CircleGlyphButton(parent, key + "Next", "›", TopLeft, TopLeft,
                new Vector2(trackX + trackW - 27f, -(y + 1f)), 26f, () => onCycle(1), _iconSet, CozyUiTheme.HeaderText);
            return CozyHudWidgets.Label(parent, key + "Val", "", TopLeft, TopLeft, new Vector2(trackX + 28f, -y),
                new Vector2(trackW - 56f, 28f), 13, CozyUiTheme.InkText, TextAnchor.MiddleCenter, true, _iconSet);
        }

        public void ToggleAutoSave()
        {
            TownAudioSettings.AutoSaveEnabled = !TownAudioSettings.AutoSaveEnabled;
            TownAudioSettings.SaveImmediate();
            Refresh();
        }

        public void CycleAutoSaveInterval(int delta)
        {
            int len = TownAudioSettings.AutoSaveIntervalMinutesPresets.Length;
            _autoSaveIntervalIndex = (TownAudioSettings.FindAutoSaveIntervalPresetIndex() + delta + len) % len;
            TownAudioSettings.AutoSaveIntervalMinutes = TownAudioSettings.AutoSaveIntervalMinutesPresets[_autoSaveIntervalIndex];
            TownAudioSettings.SaveImmediate();
            Refresh();
        }

        private void CycleResolution(int delta)
        {
            int len = TownAudioSettings.ResolutionPresets.Length;
            _resIndex = (_resIndex + delta + len) % len;
            TownAudioSettings.ApplyResolutionPreset(_resIndex, _pendingFullscreen);
            Refresh();
        }

        private void ToggleFullscreen()
        {
            _pendingFullscreen = !_pendingFullscreen;
            TownAudioSettings.ApplyResolutionPreset(_resIndex, _pendingFullscreen);
            Refresh();
        }

        public void CycleFrameRate(int delta)
        {
            int len = TownAudioSettings.FrameRatePresets.Length;
            _fpsIndex = (TownAudioSettings.FindFrameRatePresetIndex() + delta + len) % len;
            if (TownAudioSettings.VSyncEnabled) TownAudioSettings.VSyncEnabled = false;
            TownAudioSettings.TargetFrameRate = TownAudioSettings.FrameRatePresets[_fpsIndex];
            TownAudioSettings.SaveImmediate();
            Refresh();
        }

        /// <summary>Cycles the 4-tier commercial graphics quality preset (Low / Medium / High / Ultra) live.</summary>
        public void CycleQuality(int delta)
        {
            int count = Enum.GetValues(typeof(TownGraphicsQualityTier)).Length;
            int next = ((int)TownAudioSettings.GraphicsQualityTier + delta) % count;
            if (next < 0) next += count;
            TownAudioSettings.ApplyGraphicsQualityPreset((TownGraphicsQualityTier)next);
            Refresh();
        }

        public void ToggleVoice()
        {
            TownAudioSettings.VoiceEnabled = !TownAudioSettings.VoiceEnabled;
            TownAudioSettings.SaveImmediate();
            if (TownAudioSettings.VoiceEnabled)
                _audio?.PlaySfx(_audio.AudioBank?.sfxCoinChime, 0.62f, 0.35f, 0f);
            Refresh();
        }

        public void ToggleSsao()
        {
            TownAudioSettings.SsaoEnabled = !TownAudioSettings.SsaoEnabled;
            TownAudioSettings.SaveImmediate();
            TownGraphicsSettingsApplier.ApplyCurrentSettings();
            Refresh();
        }

        public void ToggleBloom()
        {
            TownAudioSettings.BloomEnabled = !TownAudioSettings.BloomEnabled;
            TownAudioSettings.SaveImmediate();
            TownGraphicsSettingsApplier.ApplyCurrentSettings();
            Refresh();
        }

        public void ToggleVSync()
        {
            TownAudioSettings.VSyncEnabled = !TownAudioSettings.VSyncEnabled;
            TownAudioSettings.SaveImmediate();
            TownGraphicsSettingsApplier.ApplyCurrentSettings();
            Refresh();
        }

        private void RefreshTogglePill(Button btn, string label, bool on)
        {
            if (btn == null) return;
            var lbl = btn.GetComponentInChildren<Text>();
            if (lbl != null)
            {
                lbl.text = $"{label}：{(on ? "开" : "关")}";
                lbl.color = on ? Color.white : CozyUiTheme.InkText;
            }
            CozyHudWidgets.SetButtonTint(btn, on ? CozyUiTheme.PositiveGreen : JournalUi.Sand);
        }

        /// <summary>
        /// Scales the dialog down (never up) so it always fits inside the scrim viewport at any screen
        /// aspect ratio (including 4K &amp; 21:9 ultrawide) and UI scale percentage.
        /// </summary>
        private void FitDialogToViewport()
        {
            if (_dialogRoot == null || _scrimRoot == null) return;
            float w = _scrimRoot.rect.width;
            float h = _scrimRoot.rect.height;
            if (w <= 100f || h <= 100f) return;
            float scale = Mathf.Min(1f,
                (w - 28f) / Mathf.Max(1f, _dialogRoot.sizeDelta.x),
                (h - 28f) / Mathf.Max(1f, _dialogRoot.sizeDelta.y));
            _dialogRoot.localScale = Vector3.one * scale;
        }

        private void RestoreTimeAndDucking()
        {
            if (_pausedTimeScale)
            {
                Time.timeScale = 1f;
                _pausedTimeScale = false;
            }
            _audio?.SetPausedDucking(false);
        }

        private static void SyncSlider(Slider slider, Text text, float value)
        {
            if (slider != null && !Mathf.Approximately(slider.value, value)) slider.SetValueWithoutNotify(value);
            if (text != null) text.text = $"{Mathf.RoundToInt(value * 100f)}%";
        }

        private Button MakeBtn(Transform parent, string name, string label, float x, float y, float w, float h, Action onClick, Color tint, int fontSize, Color? textColor = null)
        {
            Image surface = CozyHudWidgets.Sliced(parent, name, JournalUi.Art("flat"), TopLeft, TopLeft,
                new Vector2(x, -y), new Vector2(w, h), tint, false, true);
            Button btn = CozyHudWidgets.AttachButton(surface.rectTransform, onClick, tint);
            CozyHudWidgets.Label(surface.rectTransform, "Label", label, Center, Center, Vector2.up,
                new Vector2(w - 8f, h), fontSize, textColor ?? CozyUiTheme.InkText, TextAnchor.MiddleCenter, true, _iconSet);
            return btn;
        }
    }
}
