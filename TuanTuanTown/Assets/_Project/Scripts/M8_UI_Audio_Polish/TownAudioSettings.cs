using System;
using UnityEngine;

namespace TuanTuanTown.UIAudioPolish
{
    /// <summary>Commercial graphics quality tiers driving render scale, MSAA, shadows, SSAO &amp; post-processing presets.</summary>
    public enum TownGraphicsQualityTier
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Ultra = 3
    }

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
        private const string PrefGraphicsTier = "TTT_Gfx_QualityTier";
        private const string PrefSsaoEnabled = "TTT_Gfx_Ssao";
        private const string PrefBloomEnabled = "TTT_Gfx_Bloom";
        private const string PrefVSyncEnabled = "TTT_Gfx_VSync";
        public const string KeyVoiceEnabled = "TTT_Audio_VoiceEnabled";
        public const string KeyVoiceVolume = "TTT_Audio_Voice";

        public static readonly int[] AutoSaveIntervalMinutesPresets = { 1, 3, 5, 10 };
        public static readonly int[] FrameRatePresets = { 30, 60, 90, 120, 0 };
        public static readonly int[] UiScalePresets = { 75, 80, 90, 100 };
        public const int DefaultUiScalePercent = 80;

        private static bool _uiScaleLoaded;
        private static int _cachedUiScalePercent = DefaultUiScalePercent;

        public static event Action AutoSaveSettingsChanged;
        public static event Action<int> UiScaleChanged;
        public static event Action VoiceSettingsChanged;
        public static event Action GraphicsSettingsChanged;

        public static readonly Vector2Int[] ResolutionPresets =
        {
            new Vector2Int(1280, 720),
            new Vector2Int(1600, 900),
            new Vector2Int(1920, 1080),
            new Vector2Int(2560, 1440),
            new Vector2Int(3840, 2160),
            new Vector2Int(2560, 1080)
        };

        /// <summary>Human-friendly resolution label with 4K / 21:9 ultrawide badges for commercial display settings.</summary>
        public static string FormatResolutionLabel(Vector2Int res)
        {
            if (res.x >= 3840) return $"{res.x}×{res.y} (4K)";
            if ((float)res.x / Mathf.Max(1, res.y) > 2.0f) return $"{res.x}×{res.y} (21:9)";
            return $"{res.x}×{res.y}";
        }

        public static string FormatQualityTierLabel(TownGraphicsQualityTier tier)
        {
            switch (tier)
            {
                case TownGraphicsQualityTier.Low: return "省电·低";
                case TownGraphicsQualityTier.Medium: return "流畅·中";
                case TownGraphicsQualityTier.Ultra: return "极致·超高";
                case TownGraphicsQualityTier.High:
                default: return "精致·高";
            }
        }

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

        /// <summary>Master toggle for Tuanzi gibberish mumble voices. Default on.</summary>
        public static bool VoiceEnabled
        {
            get => PlayerPrefs.GetInt(KeyVoiceEnabled, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(KeyVoiceEnabled, value ? 1 : 0);
                VoiceSettingsChanged?.Invoke();
            }
        }

        /// <summary>Dedicated voice volume for Tuanzi gibberish mumbles (0..1, default 0.85).</summary>
        public static float VoiceVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(KeyVoiceVolume, 0.85f));
            set
            {
                PlayerPrefs.SetFloat(KeyVoiceVolume, Mathf.Clamp01(value));
                VoiceSettingsChanged?.Invoke();
            }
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

        /// <summary>Commercial graphics quality tier (default High: MSAA 4x, SSAO &amp; Bloom on, RenderScale 1.0, ShadowDistance 140).</summary>
        public static TownGraphicsQualityTier GraphicsQualityTier
        {
            get
            {
                int saved = PlayerPrefs.GetInt(PrefGraphicsTier, (int)TownGraphicsQualityTier.High);
                return saved >= 0 && saved <= 3 ? (TownGraphicsQualityTier)saved : TownGraphicsQualityTier.High;
            }
            set => PlayerPrefs.SetInt(PrefGraphicsTier, (int)value);
        }

        /// <summary>Screen-space ambient occlusion toggle (default on).</summary>
        public static bool SsaoEnabled
        {
            get => PlayerPrefs.GetInt(PrefSsaoEnabled, 1) == 1;
            set => PlayerPrefs.SetInt(PrefSsaoEnabled, value ? 1 : 0);
        }

        /// <summary>Bloom / post-processing toggle for scene cameras (default on).</summary>
        public static bool BloomEnabled
        {
            get => PlayerPrefs.GetInt(PrefBloomEnabled, 1) == 1;
            set => PlayerPrefs.SetInt(PrefBloomEnabled, value ? 1 : 0);
        }

        /// <summary>VSync toggle; when off, Application.targetFrameRate caps the frame rate instead (default off).</summary>
        public static bool VSyncEnabled
        {
            get => PlayerPrefs.GetInt(PrefVSyncEnabled, 0) == 1;
            set => PlayerPrefs.SetInt(PrefVSyncEnabled, value ? 1 : 0);
        }

        /// <summary>
        /// Applies a 4-tier graphics quality preset (tier defaults for SSAO / Bloom), persists everything,
        /// pushes live settings through <see cref="TownGraphicsSettingsApplier"/> and raises <see cref="GraphicsSettingsChanged"/>.
        /// </summary>
        public static void ApplyGraphicsQualityPreset(TownGraphicsQualityTier tier)
        {
            GraphicsQualityTier = tier;
            switch (tier)
            {
                case TownGraphicsQualityTier.Low:
                    SsaoEnabled = false;
                    BloomEnabled = false;
                    break;
                case TownGraphicsQualityTier.Medium:
                    SsaoEnabled = false;
                    BloomEnabled = true;
                    break;
                case TownGraphicsQualityTier.Ultra:
                    SsaoEnabled = true;
                    BloomEnabled = true;
                    break;
                case TownGraphicsQualityTier.High:
                default:
                    SsaoEnabled = true;
                    BloomEnabled = true;
                    break;
            }
            PlayerPrefs.Save();
            TownGraphicsSettingsApplier.ApplyCurrentSettings();
            GraphicsSettingsChanged?.Invoke();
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
            VoiceSettingsChanged = null;
            GraphicsSettingsChanged = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplySavedDisplaySettingsOnLaunch()
        {
            if (Application.isBatchMode) return;
            ApplyTargetFrameRate(TargetFrameRate);
            TownGraphicsSettingsApplier.ApplyCurrentSettings();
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
