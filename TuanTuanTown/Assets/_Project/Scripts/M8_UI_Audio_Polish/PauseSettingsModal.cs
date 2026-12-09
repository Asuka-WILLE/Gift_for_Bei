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

            // Warm cocoa translucent scrim covering screen (blocks clicks behind modal!)
            _scrimRoot = CozyHudWidgets.CreateStretched(canvasRoot, "S10_PauseSettingsScrim");
            var scrimImg = _scrimRoot.gameObject.AddComponent<Image>();
            scrimImg.color = CozyUiTheme.FromHex("#3B2A1E", isInGame ? 0.44f : 0.36f);
            scrimImg.raycastTarget = true;
            registerBlocker?.Invoke(_scrimRoot);

            float width = 460f;
            float height = isInGame ? 474f : 382f;
            Image dialog = CozyHudWidgets.Panel(_scrimRoot, "S10_PauseSettingsDialog", Center, Center,
                new Vector2(0f, isInGame ? 16f : 0f), new Vector2(width, height), CozyUiTheme.PanelCream, true, true);
            _dialogRoot = (RectTransform)dialog.transform;

            Image header = CozyHudWidgets.Card(_dialogRoot, "Header", TopLeft, TopLeft,
                new Vector2(8f, -8f), new Vector2(width - 16f, 40f), CozyUiTheme.HeaderCocoa, false, false);
            CozyHudWidgets.Label((RectTransform)header.transform, "Title", isInGame ? "暂停与游戏设置" : "游戏设置",
                TopLeft, TopLeft, new Vector2(14f, 0f), new Vector2(width - 68f, 40f), 16, CozyUiTheme.HeaderText,
                TextAnchor.MiddleLeft, true, _iconSet);
            CozyHudWidgets.CircleIconButton((RectTransform)header.transform, "Close",
                CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Close),
                TopLeft, TopLeft, new Vector2(width - 52f, -5f), 30f, () => SetOpen(false), _iconSet, CozyUiTheme.PanelCream);

            float y = 58f;
            CozyHudWidgets.Label(_dialogRoot, "AudioSec", "音频混音器设置 (AudioMixer)", TopLeft, TopLeft,
                new Vector2(18f, -y), new Vector2(300f, 22f), 13, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleLeft, true, _iconSet);
            MakeBtn(_dialogRoot, "TestSfxBtn", "试听音效", width - 108f, y - 2f, 90f, 24f,
                () => _audio?.PlaySfx(_audio.AudioBank?.sfxCoinChime, 0.9f, 0f, 0.03f), CozyUiTheme.CardCream, 11);

            y += 28f;
            BuildVolRow("主音量", y, _audio != null ? _audio.MasterVolume : TownAudioSettings.MasterVolume,
                v => { _audio?.SetMasterVolume(v); Refresh(); }, out _masterSlider, out _masterVal);
            y += 32f;
            BuildVolRow("昼夜音乐", y, _audio != null ? _audio.BgmVolume : TownAudioSettings.BgmVolume,
                v => { _audio?.SetBgmVolume(v); Refresh(); }, out _bgmSlider, out _bgmVal);
            y += 32f;
            BuildVolRow("互动音效", y, _audio != null ? _audio.SfxVolume : TownAudioSettings.SfxVolume,
                v => { _audio?.SetSfxVolume(v); Refresh(); }, out _sfxSlider, out _sfxVal);
            y += 32f;
            BuildVolRow("天气环境", y, _audio != null ? _audio.AmbienceVolume : TownAudioSettings.AmbienceVolume,
                v => { _audio?.SetAmbienceVolume(v); Refresh(); }, out _ambSlider, out _ambVal);
            y += 32f;
            BuildVolRow("界面点击", y, _audio != null ? _audio.UiVolume : TownAudioSettings.UiVolume,
                v => { _audio?.SetUiVolume(v); Refresh(); }, out _uiSlider, out _uiVal);

            y += 40f;
            CozyHudWidgets.Label(_dialogRoot, "DisplaySec", "画面与窗口设置", TopLeft, TopLeft,
                new Vector2(18f, -y), new Vector2(300f, 22f), 13, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleLeft, true, _iconSet);

            y += 28f;
            CozyHudWidgets.Label(_dialogRoot, "ResLbl", "分辨率", TopLeft, TopLeft, new Vector2(18f, -y), new Vector2(64f, 26f), 13, CozyUiTheme.InkText, TextAnchor.MiddleLeft, true, _iconSet);
            CozyHudWidgets.CircleGlyphButton(_dialogRoot, "ResPrev", "‹", TopLeft, TopLeft, new Vector2(96f, -y), 26f, () => CycleResolution(-1), _iconSet);
            _resText = CozyHudWidgets.Label(_dialogRoot, "ResVal", "1280 × 720", TopLeft, TopLeft, new Vector2(126f, -y), new Vector2(126f, 26f), 13, CozyUiTheme.InkText, TextAnchor.MiddleCenter, true, _iconSet);
            CozyHudWidgets.CircleGlyphButton(_dialogRoot, "ResNext", "›", TopLeft, TopLeft, new Vector2(256f, -y), 26f, () => CycleResolution(1), _iconSet);

            _fullscreenBtn = MakeBtn(_dialogRoot, "FullscreenBtn", "窗口模式", 296f, y, 146f, 28f, ToggleFullscreen, CozyUiTheme.CardCream, 12);

            y += 36f;
            CozyHudWidgets.Label(_dialogRoot, "QualLbl", "画质档", TopLeft, TopLeft, new Vector2(18f, -y), new Vector2(64f, 26f), 13, CozyUiTheme.InkText, TextAnchor.MiddleLeft, true, _iconSet);
            CozyHudWidgets.CircleGlyphButton(_dialogRoot, "QualPrev", "‹", TopLeft, TopLeft, new Vector2(96f, -y), 26f, () => CycleQuality(-1), _iconSet);
            _qualityText = CozyHudWidgets.Label(_dialogRoot, "QualVal", "高画质", TopLeft, TopLeft, new Vector2(126f, -y), new Vector2(126f, 26f), 12, CozyUiTheme.InkText, TextAnchor.MiddleCenter, true, _iconSet);
            CozyHudWidgets.CircleGlyphButton(_dialogRoot, "QualNext", "›", TopLeft, TopLeft, new Vector2(256f, -y), 26f, () => CycleQuality(1), _iconSet);

            if (isInGame)
            {
                if (_onRestartTutorial != null)
                {
                    MakeBtn(_dialogRoot, "RestartTutBtn", "重看新手引导", 296f, y, 146f, 28f, () =>
                    {
                        SetOpen(false);
                        _onRestartTutorial?.Invoke();
                    }, CozyUiTheme.CardCream, 12);
                }

                y += 46f;
                MakeBtn(_dialogRoot, "ResumeBtn", "继续游玩小镇", 18f, y, 206f, 38f, () => SetOpen(false), CozyUiTheme.PositiveGreen, 14, CozyUiTheme.HeaderText);
                MakeBtn(_dialogRoot, "SavesBtn", "4 槽存档 / 读档", 236f, y, 206f, 38f, () =>
                {
                    SetOpen(false);
                    _onOpenSaves?.Invoke();
                }, CozyUiTheme.HighlightHoney, 14, CozyUiTheme.InkText);

                y += 48f;
                MakeBtn(_dialogRoot, "MainMenuBtn", "返回主菜单", 18f, y, 206f, 36f, () =>
                {
                    SetOpen(false);
                    _onReturnMainMenu?.Invoke();
                }, CozyUiTheme.CardCream, 13, CozyUiTheme.InkText);
                MakeBtn(_dialogRoot, "QuitBtn", "退出游戏", 236f, y, 206f, 36f, () =>
                {
                    SetOpen(false);
                    _onQuitGame?.Invoke();
                }, CozyUiTheme.FromHex("#F0C8BC"), 13, CozyUiTheme.InkText);
            }
            else
            {
                y += 48f;
                MakeBtn(_dialogRoot, "CloseSettingsBtn", "保存并返回", (width - 180f) * 0.5f, y, 180f, 38f,
                    () => SetOpen(false), CozyUiTheme.HighlightHoney, 14, CozyUiTheme.InkText);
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

        private void BuildVolRow(string label, float y, float initial, Action<float> onChanged, out Slider slider, out Text valText)
        {
            CozyHudWidgets.Label(_dialogRoot, "Lbl_" + label, label, TopLeft, TopLeft,
                new Vector2(18f, -y), new Vector2(72f, 24f), 13, CozyUiTheme.InkText, TextAnchor.MiddleLeft, true, _iconSet);
            slider = CozyHudWidgets.CreateSlider(_dialogRoot, "Slider_" + label, TopLeft, TopLeft,
                new Vector2(96f, -(y + 5f)), new Vector2(284f, 14f), initial, onChanged, CozyUiTheme.HighlightHoney);
            valText = CozyHudWidgets.Label(_dialogRoot, "Val_" + label, $"{Mathf.RoundToInt(initial * 100f)}%", TopLeft, TopLeft,
                new Vector2(388f, -y), new Vector2(54f, 24f), 12, CozyUiTheme.SubtleText, TextAnchor.MiddleRight, true, _iconSet);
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

        private Button MakeBtn(Transform parent, string name, string label, float x, float y, float w, float h, Action onClick, Color tint, int fontSize, Color? textColor = null)
        {
            Image pill = CozyHudWidgets.Pill(parent, name, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(w, h), tint, false, true);
            var rect = (RectTransform)pill.transform;
            Button btn = CozyHudWidgets.AttachButton(rect, onClick, tint);
            CozyHudWidgets.Label(rect, "Label", label, TopLeft, TopLeft, new Vector2(4f, 0f), new Vector2(w - 8f, h),
                fontSize, textColor ?? CozyUiTheme.InkText, TextAnchor.MiddleCenter, true, _iconSet);
            return btn;
        }
    }
}
