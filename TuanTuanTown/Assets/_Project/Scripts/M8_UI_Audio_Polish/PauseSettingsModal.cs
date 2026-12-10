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
        private Action _onReturnMainMenu;
        private Action _onQuitGame;
        private Action _onRestartTutorial;

        private RectTransform _scrimRoot;
        private RectTransform _dialogRoot;
        private Slider _masterSlider, _bgmSlider, _sfxSlider, _ambSlider, _uiSlider;
        private Text _masterVal, _bgmVal, _sfxVal, _ambVal, _uiVal;
        private Text _resText, _qualityText;
        private Button _fullscreenBtn;
        private int _resIndex;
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
            Action onRestartTutorial = null)
        {
            if (_built || canvasRoot == null) return;
            _built = true;
            _audio = audioController;
            _iconSet = iconSet;
            _isInGame = isInGame;
            _onOpenSaves = onOpenSaves;
            _onReturnMainMenu = onReturnMainMenu;
            _onQuitGame = onQuitGame;
            _onRestartTutorial = onRestartTutorial;
            _resIndex = TownAudioSettings.FindNearestResolutionPresetIndex();
            _pendingFullscreen = Screen.fullScreen;

            _scrimRoot = CozyHudWidgets.ModalScrim(canvasRoot, "S10_PauseSettingsScrim");
            registerBlocker?.Invoke(_scrimRoot);

            const float width = 516f;
            const float sectionWidth = width - 28f;
            float height = isInGame ? 506f : 412f;
            Image dialog = CozyHudWidgets.Panel(_scrimRoot, "S10_PauseSettingsDialog", Center, Center,
                Vector2.zero, new Vector2(width, height));
            _dialogRoot = dialog.rectTransform;
            CozyHudWidgets.RibbonHeader(_dialogRoot, isInGame ? "暂停与游戏设置" : "游戏设置", width - 20f, 42f,
                () => SetOpen(false), _iconSet);

            var audioCard = CozyHudWidgets.Card(_dialogRoot, "AudioCard", TopLeft, TopLeft,
                new Vector2(14f, -62f), new Vector2(sectionWidth, 176f)).rectTransform;
            CozyHudWidgets.Label(audioCard, "AudioSec", "音频", TopLeft, TopLeft, new Vector2(14f, -7f),
                new Vector2(158f, 26f), 15, CozyUiTheme.HeaderCocoa, bold: true, iconSet: _iconSet);
            CozyHudWidgets.IconPillButton(audioCard, "TestSfxBtn", "试听音效", null, TopLeft, TopLeft,
                new Vector2(sectionWidth - 116f, -7f), new Vector2(102f, 26f),
                () => _audio?.PlaySfx(_audio.AudioBank?.sfxCoinChime, 0.9f, 0f, 0.03f),
                _iconSet, 13, CozyUiTheme.PositiveGreen);

            BuildVolRow(audioCard, "主音量", 34f, _audio != null ? _audio.MasterVolume : TownAudioSettings.MasterVolume,
                v => { if (_audio != null) _audio.SetMasterVolume(v); else TownAudioSettings.MasterVolume = v; },
                CozyUiTheme.HighlightHoney, out _masterSlider, out _masterVal);
            BuildVolRow(audioCard, "昼夜音乐", 60f, _audio != null ? _audio.BgmVolume : TownAudioSettings.BgmVolume,
                v => { if (_audio != null) _audio.SetBgmVolume(v); else TownAudioSettings.BgmVolume = v; },
                CozyUiTheme.AccentSky, out _bgmSlider, out _bgmVal);
            BuildVolRow(audioCard, "互动音效", 86f, _audio != null ? _audio.SfxVolume : TownAudioSettings.SfxVolume,
                v => { if (_audio != null) _audio.SetSfxVolume(v); else TownAudioSettings.SfxVolume = v; },
                CozyUiTheme.AccentSakura, out _sfxSlider, out _sfxVal);
            BuildVolRow(audioCard, "天气环境", 112f, _audio != null ? _audio.AmbienceVolume : TownAudioSettings.AmbienceVolume,
                v => { if (_audio != null) _audio.SetAmbienceVolume(v); else TownAudioSettings.AmbienceVolume = v; },
                CozyUiTheme.PositiveGreen, out _ambSlider, out _ambVal);
            BuildVolRow(audioCard, "界面点击", 138f, _audio != null ? _audio.UiVolume : TownAudioSettings.UiVolume,
                v => { if (_audio != null) _audio.SetUiVolume(v); else TownAudioSettings.UiVolume = v; },
                CozyUiTheme.HighlightHoney, out _uiSlider, out _uiVal);

            var displayCard = CozyHudWidgets.Card(_dialogRoot, "DisplayCard", TopLeft, TopLeft,
                new Vector2(14f, -248f), new Vector2(sectionWidth, 110f)).rectTransform;
            CozyHudWidgets.Label(displayCard, "DisplaySec", "画面与窗口", TopLeft, TopLeft, new Vector2(14f, -6f),
                new Vector2(158f, 26f), 15, CozyUiTheme.HeaderCocoa, bold: true, iconSet: _iconSet);
            _resText = BuildStepper(displayCard, "Res", "分辨率", 34f, CycleResolution);
            _qualityText = BuildStepper(displayCard, "Qual", "画质档", 70f, CycleQuality);
            _fullscreenBtn = MakeBtn(displayCard, "FullscreenBtn", "显示：窗口", 252f, 34f, 222f, 28f,
                ToggleFullscreen, CozyUiTheme.HeaderText, 13);

            if (isInGame)
            {
                if (_onRestartTutorial != null)
                {
                    MakeBtn(displayCard, "RestartTutBtn", "重看新手引导", 252f, 70f, 222f, 28f, () =>
                    {
                        SetOpen(false);
                        _onRestartTutorial();
                    }, CozyUiTheme.HeaderText, 13);
                }

                MakeBtn(_dialogRoot, "ResumeBtn", "继续游玩", 14f, 374f, 238f, 50f, () => SetOpen(false), CozyUiTheme.PositiveGreen, 16);
                MakeBtn(_dialogRoot, "SavesBtn", "4 槽存档 / 读档", 264f, 374f, 238f, 50f, () =>
                {
                    SetOpen(false);
                    _onOpenSaves?.Invoke();
                }, CozyUiTheme.HighlightHoney, 16);
                MakeBtn(_dialogRoot, "MainMenuBtn", "返回主菜单", 14f, 436f, 238f, 50f, () =>
                {
                    SetOpen(false);
                    _onReturnMainMenu?.Invoke();
                }, CozyUiTheme.HeaderText, 15);
                MakeBtn(_dialogRoot, "QuitBtn", "退出游戏", 264f, 436f, 238f, 50f, () =>
                {
                    SetOpen(false);
                    _onQuitGame?.Invoke();
                }, Color.Lerp(CozyUiTheme.WarningCoral, CozyUiTheme.HeaderText, 0.35f), 15);
            }
            else
            {
                MakeBtn(_dialogRoot, "CloseSettingsBtn", "保存并返回", (width - 208f) * 0.5f, 368f, 208f, 34f,
                    () => SetOpen(false), CozyUiTheme.HighlightHoney, 14);
            }

            _scrimRoot.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            TownAudioSettings.SaveImmediate();
            RestoreTimeAndDucking();
        }

        private void OnDestroy()
        {
            TownAudioSettings.SaveImmediate();
            RestoreTimeAndDucking();
        }

        public void SetOpen(bool open)
        {
            if (!_built || _scrimRoot == null) return;
            _isOpen = open;
            _scrimRoot.gameObject.SetActive(open);
            if (open)
            {
                _resIndex = TownAudioSettings.FindNearestResolutionPresetIndex();
                _pendingFullscreen = Screen.fullScreen;
                _scrimRoot.SetAsLastSibling();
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
            if (_resText != null) _resText.text = $"{res.x} × {res.y}";
            if (_fullscreenBtn != null)
            {
                var lbl = _fullscreenBtn.GetComponentInChildren<Text>();
                if (lbl != null) lbl.text = _pendingFullscreen ? "显示：全屏" : "显示：窗口";
                CozyHudWidgets.SetButtonTint(_fullscreenBtn, _pendingFullscreen ? CozyUiTheme.HighlightHoney : CozyUiTheme.CardCream);
            }
            if (_qualityText != null)
            {
                int count = QualitySettings.names.Length;
                _qualityText.text = count == 0 ? "标准" : QualitySettings.names[Mathf.Clamp(QualitySettings.GetQualityLevel(), 0, count - 1)];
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
            CozyHudWidgets.Label(parent, key + "Lbl", label, TopLeft, TopLeft, new Vector2(14f, -y),
                new Vector2(52f, 28f), 13, CozyUiTheme.InkText, bold: true, iconSet: _iconSet);
            CozyHudWidgets.Pill(parent, key + "Track", TopLeft, TopLeft, new Vector2(70f, -y),
                new Vector2(168f, 28f), CozyUiTheme.SoftRecess);
            CozyHudWidgets.CircleGlyphButton(parent, key + "Prev", "‹", TopLeft, TopLeft,
                new Vector2(71f, -(y + 1f)), 26f, () => onCycle(-1), _iconSet, CozyUiTheme.HeaderText);
            CozyHudWidgets.CircleGlyphButton(parent, key + "Next", "›", TopLeft, TopLeft,
                new Vector2(211f, -(y + 1f)), 26f, () => onCycle(1), _iconSet, CozyUiTheme.HeaderText);
            return CozyHudWidgets.Label(parent, key + "Val", "", TopLeft, TopLeft, new Vector2(98f, -y),
                new Vector2(112f, 28f), 13, CozyUiTheme.InkText, TextAnchor.MiddleCenter, true, _iconSet);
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

        private void CycleQuality(int delta)
        {
            int count = QualitySettings.names.Length;
            if (count <= 1) return;
            int next = (QualitySettings.GetQualityLevel() + delta + count) % count;
            QualitySettings.SetQualityLevel(next, true);
            Refresh();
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

        private Button MakeBtn(Transform parent, string name, string label, float x, float y, float w, float h, Action onClick, Color tint, int fontSize)
        {
            Image surface = CozyHudWidgets.Sliced(parent, name, CozyUiTheme.GetJellyRoundedSprite(12), TopLeft, TopLeft,
                new Vector2(x, -y), new Vector2(w, h), tint, false, true);
            Button btn = CozyHudWidgets.AttachButton(surface.rectTransform, onClick, tint);
            CozyHudWidgets.Label(surface.rectTransform, "Label", label, Center, Center, Vector2.up,
                new Vector2(w - 8f, h), fontSize, CozyUiTheme.InkText, TextAnchor.MiddleCenter, true, _iconSet);
            return btn;
        }
    }
}
