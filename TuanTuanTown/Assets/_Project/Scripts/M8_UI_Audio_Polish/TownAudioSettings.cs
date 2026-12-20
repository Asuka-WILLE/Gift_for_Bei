using System;
using UnityEngine;

namespace TuanTuanTown.UIAudioPolish
{
    /// <summary>
    /// Persistent audio, display &amp; auto-save settings (PlayerPrefs backed, safe in Editor and Standalone Player).
    /// </summary>
    public static class TownAudioSettings
    {
        public const string ParamMaster = "MasterVol";
        public const string ParamBgm = "BGMVol";
        public const string ParamSfx = "SFXVol";
        public const string ParamAmbience = "AmbienceVol";
        public const string ParamUi = "UIVol";

        private const string PrefMaster = "TTT_Vol_Master";
        private const string PrefBgm = "TTT_Vol_BGM";
        private const string PrefSfx = "TTT_Vol_SFX";
        private const string PrefAmbience = "TTT_Vol_Ambience";
        private const string PrefUi = "TTT_Vol_UI";
        private const string PrefTutorialDone = "TTT_Tutorial_Completed";
        private const string PrefAutoSaveEnabled = "TTT_AutoSave_Enabled";
        private const string PrefAutoSaveIntervalMin = "TTT_AutoSave_IntervalMin";
        private const string PrefTargetFrameRate = "TTT_TargetFrameRate";
        private const string PrefUiScalePercent = "TTT_UiScalePercent";

        public static readonly int[] AutoSaveIntervalMinutesPresets = { 1, 3, 5, 10 };
        public static readonly int[] FrameRatePresets = { 30, 60, 90, 120, 0 };
        public static readonly int[] UiScalePresets = { 75, 80, 90, 100 };
        public const int DefaultUiScalePercent = 80;

        private static bool _uiScaleLoaded;
        private static int _cachedUiScalePercent = DefaultUiScalePercent;

        public static event Action AutoSaveSettingsChanged;
        public static event Action<int> UiScaleChanged;

        public static readonly Vector2Int[] ResolutionPresets =
        {
            new Vector2Int(1280, 720),
            new Vector2Int(1600, 900),
            new Vector2Int(1920, 1080),
            new Vector2Int(2560, 1440)
        };

        public static float MasterVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMaster, 0.88f));
            set => PlayerPrefs.SetFloat(PrefMaster, Mathf.Clamp01(value));
        }

        public static float BgmVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(PrefBgm, 0.72f));
            set => PlayerPrefs.SetFloat(PrefBgm, Mathf.Clamp01(value));
        }

        public static float SfxVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSfx, 0.85f));
            set => PlayerPrefs.SetFloat(PrefSfx, Mathf.Clamp01(value));
        }

        public static float AmbienceVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(PrefAmbience, 0.65f));
            set => PlayerPrefs.SetFloat(PrefAmbience, Mathf.Clamp01(value));
        }

        public static float UiVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(PrefUi, 0.82f));
            set => PlayerPrefs.SetFloat(PrefUi, Mathf.Clamp01(value));
        }

        public static void SaveImmediate()
        {
            PlayerPrefs.Save();
        }

        public static bool HasCompletedTutorialGlobally
        {
            get => PlayerPrefs.GetInt(PrefTutorialDone, 0) == 1;
            set { PlayerPrefs.SetInt(PrefTutorialDone, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool AutoSaveEnabled
        {
            get => PlayerPrefs.GetInt(PrefAutoSaveEnabled, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(PrefAutoSaveEnabled, value ? 1 : 0);
                AutoSaveSettingsChanged?.Invoke();
            }
        }

        public static int AutoSaveIntervalMinutes
        {
            get
            {
                int saved = PlayerPrefs.GetInt(PrefAutoSaveIntervalMin, 3);
                return Mathf.Clamp(saved, 1, 30);
            }
            set
            {
                PlayerPrefs.SetInt(PrefAutoSaveIntervalMin, Mathf.Clamp(value, 1, 30));
                AutoSaveSettingsChanged?.Invoke();
            }
        }

        public static int FindAutoSaveIntervalPresetIndex()
        {
            int cur = AutoSaveIntervalMinutes;
            int bestIdx = 1; // 3 min default
            int bestDiff = int.MaxValue;
            for (int i = 0; i < AutoSaveIntervalMinutesPresets.Length; i++)
            {
                int diff = Mathf.Abs(AutoSaveIntervalMinutesPresets[i] - cur);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    bestIdx = i;
                }
            }
            return bestIdx;
        }

        /// <summary>0 means unlimited; otherwise caps Application.targetFrameRate (default 60 FPS).</summary>
        public static int TargetFrameRate
        {
            get => PlayerPrefs.GetInt(PrefTargetFrameRate, 60);
            set
            {
                int sanitized = value <= 0 ? 0 : Mathf.Clamp(value, 30, 240);
                PlayerPrefs.SetInt(PrefTargetFrameRate, sanitized);
                ApplyTargetFrameRate(sanitized);
            }
        }

        public static int FindFrameRatePresetIndex()
        {
            int cur = TargetFrameRate;
            if (cur <= 0) return FrameRatePresets.Length - 1;
            int bestIdx = 1; // 60 FPS default
            int bestDiff = int.MaxValue;
            for (int i = 0; i < FrameRatePresets.Length; i++)
            {
                if (FrameRatePresets[i] <= 0) continue;
                int diff = Mathf.Abs(FrameRatePresets[i] - cur);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    bestIdx = i;
                }
            }
            return bestIdx;
        }

        public static string FormatFrameRateLabel(int fps) => fps <= 0 ? "无限制" : $"{fps} FPS";

        public static void ApplyTargetFrameRate(int fps)
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = fps <= 0 ? -1 : Mathf.Clamp(fps, 30, 240);
        }

        /// <summary>Global HUD scale percentage (75 / 80 / 90 / 100). Default 80% maps to 1600x900 reference resolution.</summary>
        public static int UiScalePercent
        {
            get
            {
                if (!_uiScaleLoaded)
                {
                    int raw = PlayerPrefs.GetInt(PrefUiScalePercent, DefaultUiScalePercent);
                    _cachedUiScalePercent = SnapUiScalePreset(raw);
                    _uiScaleLoaded = true;
                }
                return _cachedUiScalePercent;
            }
        }

        public static int SnapUiScalePreset(int percent)
        {
            int best = DefaultUiScalePercent;
            int bestDiff = int.MaxValue;
            for (int i = 0; i < UiScalePresets.Length; i++)
            {
                int diff = Mathf.Abs(UiScalePresets[i] - percent);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    best = UiScalePresets[i];
                }
            }
            return best;
        }

        public static void SetUiScalePercent(int percent)
        {
            int snapped = SnapUiScalePreset(percent);
            bool changed = !_uiScaleLoaded || _cachedUiScalePercent != snapped;
            _cachedUiScalePercent = snapped;
            _uiScaleLoaded = true;
            PlayerPrefs.SetInt(PrefUiScalePercent, snapped);
            PlayerPrefs.Save();
            if (changed)
            {
                UiScaleChanged?.Invoke(snapped);
            }
        }

        public static Vector2 GetHudReferenceResolution()
        {
            float scale = Mathf.Max(50, UiScalePercent);
            return new Vector2(1280f * 100f / scale, 720f * 100f / scale);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeState()
        {
            _uiScaleLoaded = false;
            _cachedUiScalePercent = DefaultUiScalePercent;
            UiScaleChanged = null;
            AutoSaveSettingsChanged = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplySavedDisplaySettingsOnLaunch()
        {
            if (Application.isBatchMode) return;
            ApplyTargetFrameRate(TargetFrameRate);
        }

        public static float LinearToDecibels(float linear)
        {
            float clamped = Mathf.Clamp01(linear);
            if (clamped <= 0.001f) return -80f;
            return Mathf.Clamp(Mathf.Log10(clamped) * 20f, -80f, 0f);
        }

        public static int FindNearestResolutionPresetIndex()
        {
            int w = Screen.width;
            int h = Screen.height;
            int bestIdx = 0;
            int bestDiff = int.MaxValue;
            for (int i = 0; i < ResolutionPresets.Length; i++)
            {
                int diff = Mathf.Abs(ResolutionPresets[i].x - w) + Mathf.Abs(ResolutionPresets[i].y - h);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    bestIdx = i;
                }
            }
            return bestIdx;
        }

        public static void ApplyResolutionPreset(int index, bool fullscreen)
        {
            int safe = Mathf.Clamp(index, 0, ResolutionPresets.Length - 1);
            Vector2Int res = ResolutionPresets[safe];
            Screen.SetResolution(res.x, res.y, fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }
    }
}
