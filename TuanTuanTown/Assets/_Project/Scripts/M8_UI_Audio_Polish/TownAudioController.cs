using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace TuanTuanTown.UIAudioPolish
{
    /// <summary>
    /// Centralized EventBus-driven studio audio engine for M8_UI_Audio_Polish.
    /// * Routes EVERY AudioSource strictly to AudioMixer groups (BGM / SFX / Ambience / UI; never directly to Master).
    /// * Equal-power crossfades Main Menu theme, multi-track Day &amp; Night cozy playlists, and 4-layer living stereo nature ambience
    ///   (Day woodland birds, Night summer crickets, SunShower rain, PlayfulWind glass chimes), stopping silent sources for Auto Mixer Suspend.
    /// * Implements pause ducking (-6 dB) on BGM base gain so it never fights AudioMixer's user-owned BGMVol parameter.
    /// * Adds round-robin Foley variations, dedicated storybook UI open/close &amp; achievement chimes, and C-major pentatonic road/decor placement combos.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TownAudioController : MonoBehaviour
    {
        private const int SfxPoolSize = 10;
        private const float BgmBaseGain = 0.68f;
        private const float AmbienceBaseGain = 0.50f;
        private const float DayBirdsGain = 0.36f;
        private const float NightCricketsGain = 0.32f;
        private const float CrossfadeSpeed = 0.85f;
        private const float PauseDuckFactor = 0.50f; // -6 dB
        private const float PlaylistFadeSeconds = 2.6f;

        private static readonly float[] PentatonicRatios =
        {
            1.000f, // C
            1.122f, // D
            1.260f, // E
            1.498f, // G
            1.682f, // A
            2.000f  // C'
        };

        [SerializeField] private TownAudioBankSO audioBank;
        [SerializeField] private bool playBgmOnStart = true;

        private AudioSource _bgmMainMenuSource;
        private AudioSource _bgmDaySource;
        private AudioSource _bgmNightSource;
        private AudioSource _ambDayBirdsSource;
        private AudioSource _ambNightCricketsSource;
        private AudioSource _ambRainSource;
        private AudioSource _ambWindSource;
        private AudioSource _uiSource;
        private readonly List<AudioSource> _sfxPool = new List<AudioSource>(SfxPoolSize);
        private readonly Dictionary<AudioClip, float> _lastPlayedUnscaled = new Dictionary<AudioClip, float>();
        private readonly Queue<float> _globalSfxTimestamps = new Queue<float>(16);
        private const int GlobalSfxMaxPerWindow = 6;
        private const float GlobalSfxWindowSeconds = 0.15f;

        private int _sfxCursor;
        private int _variantToggle;
        private int _dayTrackIndex;
        private int _nightTrackIndex;
        private float _dayPlaylistFade = 1f;
        private float _nightPlaylistFade = 1f;
        private bool _daySwitchingTrack;
        private bool _nightSwitchingTrack;

        private int _pentatonicStep;
        private float _lastPentatonicTime = -10f;

        private bool _initialized;
        private bool _eventsBound;
        private bool _mainMenuMode;
        private bool _isNightTarget;
        private WorldWeatherType _weatherTarget = WorldWeatherType.Sunny;
        private float _nightBlend;
        private float _rainBlend;
        private float _windBlend;
        private bool _pausedDucking;
        private float _duckCurrent = 1f;

        private float _masterVol = 0.88f;
        private float _bgmVol = 0.72f;
        private float _sfxVol = 0.85f;
        private float _ambienceVol = 0.65f;
        private float _uiVol = 0.82f;
        private bool _mixerHasExposedParams;

        public TownAudioBankSO AudioBank => audioBank;
        public bool IsInitialized => _initialized;
        public bool IsNightBgmTarget => _isNightTarget;
        public WorldWeatherType WeatherTarget => _weatherTarget;
        public float NightBlend => _nightBlend;
        public bool MixerHasExposedParams => _mixerHasExposedParams;
        public int TotalManagedSources => 8 + _sfxPool.Count;
        public int TotalSfxPlayedCount { get; private set; }
        public AudioClip LastPlayedSfxClip { get; private set; }

        public float MasterVolume => _masterVol;
        public float BgmVolume => _bgmVol;
        public float SfxVolume => _sfxVol;
        public float AmbienceVolume => _ambienceVol;
        public float UiVolume => _uiVol;

        public void SetAudioBank(TownAudioBankSO bank)
        {
            audioBank = bank;
        }

        public void SetMainMenuThemeActive(bool active)
        {
            _mainMenuMode = active;
            if (_initialized)
            {
                ApplyLoopVolumesImmediate();
            }
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            EnsureInitialized();
            BindEvents();
        }

        private void Start()
        {
            EnsureInitialized();
            SyncFromWorldLoop();
            if (playBgmOnStart)
            {
                StartBgmPlayback();
            }
        }

        private void OnDisable()
        {
            UnbindEvents();
        }

        private void OnDestroy()
        {
            UnbindEvents();
            StopAllSources();
        }

        private void Update()
        {
            if (!_initialized) return;
            StepAudio(Time.unscaledDeltaTime);
        }

        public void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            LoadSavedVolumes();
            CreateManagedAudioSources();
            ProbeAndApplyMixerVolumes();
            SyncFromWorldLoop();
            ApplyLoopVolumesImmediate();
            BindEvents();
        }

        public void StepAudio(float unscaledDt)
        {
            if (!_initialized) return;
            float dt = Mathf.Clamp(unscaledDt, 0f, 0.25f);

            // Sync night/weather state if WorldLoop is live
            if (!_mainMenuMode)
            {
                var wl = TownWorldLoopRegistry.Current;
                if (TownWorldLoopRegistry.IsAlive(wl))
                {
                    _isNightTarget = wl.IsNightTime;
                    _weatherTarget = wl.CurrentWeather;
                }
            }

            float targetNight = _isNightTarget ? 1f : 0f;
            float targetRain = _weatherTarget == WorldWeatherType.SunShower ? 1f : 0f;
            float targetWind = _weatherTarget == WorldWeatherType.PlayfulWind ? 1f : 0f;
            float targetDuck = _pausedDucking ? PauseDuckFactor : 1f;

            _nightBlend = Mathf.MoveTowards(_nightBlend, targetNight, CrossfadeSpeed * dt);
            _rainBlend = Mathf.MoveTowards(_rainBlend, targetRain, CrossfadeSpeed * 1.15f * dt);
            _windBlend = Mathf.MoveTowards(_windBlend, targetWind, CrossfadeSpeed * 1.15f * dt);
            _duckCurrent = Mathf.MoveTowards(_duckCurrent, targetDuck, 3.2f * dt);

            if (!_mainMenuMode && Application.isPlaying)
            {
                StepPlaylistRotation(_bgmDaySource, audioBank != null ? audioBank.bgmDayPlaylist : null,
                    ref _dayTrackIndex, ref _dayPlaylistFade, ref _daySwitchingTrack, dt);
                StepPlaylistRotation(_bgmNightSource, audioBank != null ? audioBank.bgmNightPlaylist : null,
                    ref _nightTrackIndex, ref _nightPlaylistFade, ref _nightSwitchingTrack, dt);
            }

            ApplyLoopVolumesImmediate();
        }

        public void StartBgmPlayback()
        {
            EnsureInitialized();
            ApplyLoopVolumesImmediate();
        }

        public void SetNightModeImmediate(bool isNight)
        {
            EnsureInitialized();
            _isNightTarget = isNight;
            _nightBlend = isNight ? 1f : 0f;
            ApplyLoopVolumesImmediate();
        }

        public void SetWeatherImmediate(WorldWeatherType weather)
        {
            EnsureInitialized();
            _weatherTarget = weather;
            _rainBlend = weather == WorldWeatherType.SunShower ? 1f : 0f;
            _windBlend = weather == WorldWeatherType.PlayfulWind ? 1f : 0f;
            ApplyLoopVolumesImmediate();
        }

        public void SetPausedDucking(bool paused)
        {
            _pausedDucking = paused;
        }

        public void SetMasterVolume(float value, bool persist = true)
        {
            _masterVol = Mathf.Clamp01(value);
            if (persist) TownAudioSettings.MasterVolume = _masterVol;
            ProbeAndApplyMixerVolumes();
            ApplyLoopVolumesImmediate();
        }

        public void SetBgmVolume(float value, bool persist = true)
        {
            _bgmVol = Mathf.Clamp01(value);
            if (persist) TownAudioSettings.BgmVolume = _bgmVol;
            ProbeAndApplyMixerVolumes();
            ApplyLoopVolumesImmediate();
        }

        public void SetSfxVolume(float value, bool persist = true)
        {
            _sfxVol = Mathf.Clamp01(value);
            if (persist) TownAudioSettings.SfxVolume = _sfxVol;
            ProbeAndApplyMixerVolumes();
        }

        public void SetAmbienceVolume(float value, bool persist = true)
        {
            _ambienceVol = Mathf.Clamp01(value);
            if (persist) TownAudioSettings.AmbienceVolume = _ambienceVol;
            ProbeAndApplyMixerVolumes();
            ApplyLoopVolumesImmediate();
        }

        public void SetUiVolume(float value, bool persist = true)
        {
            _uiVol = Mathf.Clamp01(value);
            if (persist) TownAudioSettings.UiVolume = _uiVol;
            ProbeAndApplyMixerVolumes();
        }

        public bool AreAllSourcesRoutedToMixerGroups()
        {
            if (!_initialized || audioBank == null || !audioBank.HasValidMixerAndGroups) return false;
            if (_bgmMainMenuSource == null || _bgmMainMenuSource.outputAudioMixerGroup != audioBank.bgmGroup) return false;
            if (_bgmDaySource == null || _bgmDaySource.outputAudioMixerGroup != audioBank.bgmGroup) return false;
            if (_bgmNightSource == null || _bgmNightSource.outputAudioMixerGroup != audioBank.bgmGroup) return false;
            if (_ambDayBirdsSource == null || _ambDayBirdsSource.outputAudioMixerGroup != audioBank.ambienceGroup) return false;
            if (_ambNightCricketsSource == null || _ambNightCricketsSource.outputAudioMixerGroup != audioBank.ambienceGroup) return false;
            if (_ambRainSource == null || _ambRainSource.outputAudioMixerGroup != audioBank.ambienceGroup) return false;
            if (_ambWindSource == null || _ambWindSource.outputAudioMixerGroup != audioBank.ambienceGroup) return false;
            if (_uiSource == null || _uiSource.outputAudioMixerGroup != audioBank.uiGroup) return false;
            for (int i = 0; i < _sfxPool.Count; i++)
            {
                if (_sfxPool[i] == null || _sfxPool[i].outputAudioMixerGroup != audioBank.sfxGroup) return false;
            }
            return true;
        }

        // -------------------------------------------------------------------
        // Public SFX triggers
        // -------------------------------------------------------------------

        public void PlayUiClick(float pitchScale = 1f)
        {
            if (!_initialized || audioBank == null || _uiSource == null) return;
            AudioClip clip = PickVariant(audioBank.sfxUiClick, audioBank.sfxUiClick2);
            if (clip == null) return;
            if (!CanPlayClip(audioBank.sfxUiClick, 0.035f)) return;
            _uiSource.pitch = Mathf.Clamp(pitchScale + Random.Range(-0.035f, 0.035f), 0.88f, 1.22f);
            _uiSource.PlayOneShot(clip, 0.82f * FallbackGain(_uiVol));
            RecordPlayed(clip);
        }

        public void PlayUiPanelSound(bool opening)
        {
            if (!_initialized || audioBank == null || _uiSource == null) return;
            AudioClip clip = opening
                ? (audioBank.sfxUiOpen != null ? audioBank.sfxUiOpen : audioBank.sfxUiClick)
                : (audioBank.sfxUiClose != null ? audioBank.sfxUiClose : audioBank.sfxUiClick);
            if (clip == null) return;
            if (!CanPlayClip(clip, 0.08f)) return;
            _uiSource.pitch = Random.Range(0.97f, 1.03f);
            _uiSource.PlayOneShot(clip, 0.78f * FallbackGain(_uiVol));
            RecordPlayed(clip);
        }

        public void PlayPhotoShutter()
        {
            if (!_initialized || audioBank == null || audioBank.sfxPhotoShutter == null || _uiSource == null) return;
            if (!CanPlayClip(audioBank.sfxPhotoShutter, 0.18f)) return;
            _uiSource.pitch = 1f;
            _uiSource.PlayOneShot(audioBank.sfxPhotoShutter, 0.95f * FallbackGain(_uiVol));
            RecordPlayed(audioBank.sfxPhotoShutter);
        }

        public void PlaySfx(AudioClip clip, float volume = 0.85f, float minInterval = 0.05f, float pitchJitter = 0.06f, float basePitch = 1f)
        {
            if (!_initialized || clip == null || _sfxPool.Count == 0) return;
            if (!CheckGlobalSfxBudget()) return;
            if (!CanPlayClip(clip, minInterval)) return;

            AudioSource src = _sfxPool[_sfxCursor % _sfxPool.Count];
            _sfxCursor = (_sfxCursor + 1) % _sfxPool.Count;
            if (src == null) return;

            src.pitch = Mathf.Clamp(basePitch + Random.Range(-pitchJitter, pitchJitter), 0.70f, 2.15f);
            src.PlayOneShot(clip, Mathf.Clamp01(volume) * FallbackGain(_sfxVol));
            _globalSfxTimestamps.Enqueue(Time.unscaledTime);
            RecordPlayed(clip);
        }

        private void PlayPentatonicBuildNote(AudioClip clip, float volume, float minInterval)
        {
            if (clip == null) return;
            float now = Time.unscaledTime;
            if (now - _lastPentatonicTime > 1.55f)
            {
                _pentatonicStep = 0;
            }
            float pitch = PentatonicRatios[_pentatonicStep % PentatonicRatios.Length];
            _pentatonicStep = (_pentatonicStep + 1) % PentatonicRatios.Length;
            _lastPentatonicTime = now;
            PlaySfx(clip, volume, minInterval, 0.012f, pitch);
        }

        private AudioClip PickVariant(AudioClip primary, AudioClip secondary)
        {
            if (secondary == null) return primary;
            if (primary == null) return secondary;
            _variantToggle++;
            return (_variantToggle & 1) == 0 ? primary : secondary;
        }

        private bool CheckGlobalSfxBudget()
        {
            float now = Time.unscaledTime;
            while (_globalSfxTimestamps.Count > 0 && now - _globalSfxTimestamps.Peek() > GlobalSfxWindowSeconds)
            {
                _globalSfxTimestamps.Dequeue();
            }
            return _globalSfxTimestamps.Count < GlobalSfxMaxPerWindow;
        }

        // -------------------------------------------------------------------
        // Internal setup, Playlist Rotation & Mixer volume binding
        // -------------------------------------------------------------------

        private void LoadSavedVolumes()
        {
            _masterVol = TownAudioSettings.MasterVolume;
            _bgmVol = TownAudioSettings.BgmVolume;
            _sfxVol = TownAudioSettings.SfxVolume;
            _ambienceVol = TownAudioSettings.AmbienceVolume;
            _uiVol = TownAudioSettings.UiVolume;
        }

        private void CreateManagedAudioSources()
        {
            AudioMixerGroup bgmGrp = audioBank != null ? audioBank.bgmGroup : null;
            AudioMixerGroup ambGrp = audioBank != null ? audioBank.ambienceGroup : null;
            AudioMixerGroup sfxGrp = audioBank != null ? audioBank.sfxGroup : null;
            AudioMixerGroup uiGrp = audioBank != null ? audioBank.uiGroup : null;

            AudioClip mainMenuClip = audioBank != null ? (audioBank.bgmMainMenu != null ? audioBank.bgmMainMenu : audioBank.bgmDayCozy) : null;
            AudioClip dayClip = audioBank != null ? audioBank.bgmDayCozy : null;
            AudioClip nightClip = audioBank != null ? audioBank.bgmNightLullaby : null;

            bool dayMulti = audioBank != null && audioBank.bgmDayPlaylist != null && audioBank.bgmDayPlaylist.Length > 1;
            bool nightMulti = audioBank != null && audioBank.bgmNightPlaylist != null && audioBank.bgmNightPlaylist.Length > 1;

            _bgmMainMenuSource = CreateSource("BGM_MainMenu", bgmGrp, loop: true, mainMenuClip);
            _bgmDaySource = CreateSource("BGM_Day", bgmGrp, loop: !dayMulti, dayClip);
            _bgmNightSource = CreateSource("BGM_Night", bgmGrp, loop: !nightMulti, nightClip);

            _ambDayBirdsSource = CreateSource("Ambience_DayBirds", ambGrp, loop: true, audioBank != null ? audioBank.ambDayBirds : null);
            _ambNightCricketsSource = CreateSource("Ambience_NightCrickets", ambGrp, loop: true, audioBank != null ? audioBank.ambNightCrickets : null);
            _ambRainSource = CreateSource("Ambience_Rain", ambGrp, loop: true, audioBank != null ? audioBank.ambRainSoft : null);
            _ambWindSource = CreateSource("Ambience_Wind", ambGrp, loop: true, audioBank != null ? audioBank.ambWindPlayful : null);
            _uiSource = CreateSource("UI_Feedback", uiGrp, loop: false, null);

            _sfxPool.Clear();
            for (int i = 0; i < SfxPoolSize; i++)
            {
                _sfxPool.Add(CreateSource($"SFX_Pool_{i:00}", sfxGrp, loop: false, null));
            }
        }

        private void StepPlaylistRotation(
            AudioSource src,
            AudioClip[] playlist,
            ref int trackIndex,
            ref float fadeGain,
            ref bool switching,
            float dt)
        {
            if (src == null || playlist == null || playlist.Length <= 1)
            {
                fadeGain = 1f;
                switching = false;
                return;
            }

            if (src.clip == null)
            {
                trackIndex = trackIndex % playlist.Length;
                src.clip = playlist[trackIndex];
                return;
            }

            if (!switching)
            {
                fadeGain = Mathf.MoveTowards(fadeGain, 1f, dt / PlaylistFadeSeconds);
                if (src.isPlaying && src.clip.length > PlaylistFadeSeconds + 4f &&
                    src.time >= src.clip.length - PlaylistFadeSeconds)
                {
                    switching = true;
                }
                else if (!src.isPlaying && src.volume > 0.01f && src.time >= src.clip.length - 0.1f)
                {
                    AdvanceTrack(src, playlist, ref trackIndex, ref fadeGain, ref switching);
                }
            }
            else
            {
                fadeGain = Mathf.MoveTowards(fadeGain, 0f, dt / PlaylistFadeSeconds);
                if (fadeGain <= 0.01f || !src.isPlaying)
                {
                    AdvanceTrack(src, playlist, ref trackIndex, ref fadeGain, ref switching);
                }
            }
        }

        private static void AdvanceTrack(
            AudioSource src,
            AudioClip[] playlist,
            ref int trackIndex,
            ref float fadeGain,
            ref bool switching)
        {
            trackIndex = (trackIndex + 1) % playlist.Length;
            AudioClip next = playlist[trackIndex];
            if (next != null)
            {
                src.Stop();
                src.clip = next;
                src.time = 0f;
                src.Play();
            }
            fadeGain = 0.02f;
            switching = false;
        }

        private AudioSource CreateSource(string childName, AudioMixerGroup group, bool loop, AudioClip clip)
        {
            Transform existing = transform.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
            go.transform.SetParent(transform, false);
            var src = go.GetComponent<AudioSource>();
            if (src == null) src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            src.outputAudioMixerGroup = group;
            src.clip = clip;
            src.volume = loop ? 0f : 1f;
            return src;
        }

        private void ProbeAndApplyMixerVolumes()
        {
            _mixerHasExposedParams = false;
            if (audioBank == null || audioBank.mixer == null)
            {
                AudioListener.volume = _masterVol;
                return;
            }

            AudioMixer mixer = audioBank.mixer;
            bool okMaster = mixer.GetFloat(TownAudioSettings.ParamMaster, out _);
            bool okBgm = mixer.GetFloat(TownAudioSettings.ParamBgm, out _);
            bool okSfx = mixer.GetFloat(TownAudioSettings.ParamSfx, out _);
            bool okAmb = mixer.GetFloat(TownAudioSettings.ParamAmbience, out _);
            bool okUi = mixer.GetFloat(TownAudioSettings.ParamUi, out _);

            _mixerHasExposedParams = okMaster && okBgm && okSfx && okAmb && okUi;
            if (_mixerHasExposedParams)
            {
                AudioListener.volume = 1f;
                mixer.SetFloat(TownAudioSettings.ParamMaster, TownAudioSettings.LinearToDecibels(_masterVol));
                mixer.SetFloat(TownAudioSettings.ParamBgm, TownAudioSettings.LinearToDecibels(_bgmVol));
                mixer.SetFloat(TownAudioSettings.ParamSfx, TownAudioSettings.LinearToDecibels(_sfxVol));
                mixer.SetFloat(TownAudioSettings.ParamAmbience, TownAudioSettings.LinearToDecibels(_ambienceVol));
                mixer.SetFloat(TownAudioSettings.ParamUi, TownAudioSettings.LinearToDecibels(_uiVol));
            }
            else
            {
                AudioListener.volume = _masterVol;
            }
        }

        private float FallbackGain(float channelVolume)
        {
            return _mixerHasExposedParams ? 1f : channelVolume;
        }

        private void SyncFromWorldLoop()
        {
            if (_mainMenuMode) return;
            var wl = TownWorldLoopRegistry.Current;
            if (!TownWorldLoopRegistry.IsAlive(wl)) return;
            _isNightTarget = wl.IsNightTime;
            _weatherTarget = wl.CurrentWeather;
            _nightBlend = _isNightTarget ? 1f : 0f;
            _rainBlend = _weatherTarget == WorldWeatherType.SunShower ? 1f : 0f;
            _windBlend = _weatherTarget == WorldWeatherType.PlayfulWind ? 1f : 0f;
        }

        private void ApplyLoopVolumesImmediate()
        {
            float bgmMaster = BgmBaseGain * _duckCurrent * FallbackGain(_bgmVol);
            float ambMaster = FallbackGain(_ambienceVol);

            if (_mainMenuMode && _bgmMainMenuSource != null && _bgmMainMenuSource.clip != null)
            {
                UpdateLoopSource(_bgmMainMenuSource, bgmMaster);
                UpdateLoopSource(_bgmDaySource, 0f);
                UpdateLoopSource(_bgmNightSource, 0f);
                UpdateLoopSource(_ambDayBirdsSource, DayBirdsGain * 0.85f * ambMaster);
                UpdateLoopSource(_ambNightCricketsSource, 0f);
                UpdateLoopSource(_ambRainSource, 0f);
                UpdateLoopSource(_ambWindSource, 0f);
                return;
            }

            // Equal-power crossfade between Day & Night BGM (prevents -3dB midpoint dip)
            float angle = Mathf.Clamp01(_nightBlend) * Mathf.PI * 0.5f;
            float dayCurve = Mathf.Cos(angle);
            float nightCurve = Mathf.Sin(angle);

            UpdateLoopSource(_bgmMainMenuSource, 0f);
            UpdateLoopSource(_bgmDaySource, dayCurve * _dayPlaylistFade * bgmMaster);
            UpdateLoopSource(_bgmNightSource, nightCurve * _nightPlaylistFade * bgmMaster);

            // Living 4-layer nature soundscape: birds & crickets gently duck under rain
            float rainDuck = 1f - _rainBlend * 0.72f;
            UpdateLoopSource(_ambDayBirdsSource, (1f - _nightBlend) * rainDuck * DayBirdsGain * ambMaster);
            UpdateLoopSource(_ambNightCricketsSource, _nightBlend * rainDuck * NightCricketsGain * ambMaster);
            UpdateLoopSource(_ambRainSource, _rainBlend * AmbienceBaseGain * ambMaster);
            UpdateLoopSource(_ambWindSource, _windBlend * AmbienceBaseGain * ambMaster);
        }

        private static void UpdateLoopSource(AudioSource src, float targetVolume)
        {
            if (src == null || src.clip == null) return;
            src.volume = Mathf.Clamp01(targetVolume);
            if (targetVolume > 0.004f)
            {
                if (!src.isPlaying && Application.isPlaying) src.Play();
            }
            else if (src.isPlaying)
            {
                // Stopping silent looping sources allows AudioMixer Auto Mixer Suspend to engage cleanly.
                src.Stop();
            }
        }

        private void StopAllSources()
        {
            if (_bgmMainMenuSource != null) _bgmMainMenuSource.Stop();
            if (_bgmDaySource != null) _bgmDaySource.Stop();
            if (_bgmNightSource != null) _bgmNightSource.Stop();
            if (_ambDayBirdsSource != null) _ambDayBirdsSource.Stop();
            if (_ambNightCricketsSource != null) _ambNightCricketsSource.Stop();
            if (_ambRainSource != null) _ambRainSource.Stop();
            if (_ambWindSource != null) _ambWindSource.Stop();
            if (_uiSource != null) _uiSource.Stop();
            for (int i = 0; i < _sfxPool.Count; i++)
            {
                if (_sfxPool[i] != null) _sfxPool[i].Stop();
            }
        }

        private bool CanPlayClip(AudioClip clip, float minInterval)
        {
            float now = Time.unscaledTime;
            if (_lastPlayedUnscaled.TryGetValue(clip, out float last) && now - last < minInterval)
            {
                return false;
            }
            _lastPlayedUnscaled[clip] = now;
            return true;
        }

        private void RecordPlayed(AudioClip clip)
        {
            TotalSfxPlayedCount++;
            LastPlayedSfxClip = clip;
        }

        // -------------------------------------------------------------------
        // EventBus Wiring
        // -------------------------------------------------------------------

        private void BindEvents()
        {
            if (_eventsBound) return;
            _eventsBound = true;
            EventBus.Subscribe<DayNightChangedEvent>(OnDayNightChanged);
            EventBus.Subscribe<WeatherChangedEvent>(OnWeatherChanged);
            EventBus.Subscribe<TuanziGrabbedEvent>(OnTuanziGrabbed);
            EventBus.Subscribe<TuanziLandedEvent>(OnTuanziLanded);
            EventBus.Subscribe<TuanziDroppedInZoneEvent>(OnTuanziDroppedInZone);
            EventBus.Subscribe<WorkforceAssignmentChangedEvent>(OnWorkforceAssigned);
            EventBus.Subscribe<BuildingPlacedEvent>(OnBuildingPlaced);
            EventBus.Subscribe<BuildingUpgradedEvent>(OnBuildingUpgraded);
            EventBus.Subscribe<BuildingRelocatedEvent>(OnBuildingRelocated);
            EventBus.Subscribe<BuildingVariantChangedEvent>(OnBuildingVariantChanged);
            EventBus.Subscribe<BuildingDemolishedEvent>(OnBuildingDemolished);
            EventBus.Subscribe<BuildingConstructionCompletedEvent>(OnBuildingCompleted);
            EventBus.Subscribe<RoadNetworkChangedEvent>(OnRoadNetworkChanged);
            EventBus.Subscribe<DecorChangedEvent>(OnDecorChanged);
            EventBus.Subscribe<StoreSaleCompletedEvent>(OnStoreSale);
            EventBus.Subscribe<CaravanOrderFulfilledEvent>(OnCaravanOrder);
            EventBus.Subscribe<ProductionCompletedEvent>(OnProductionCompleted);
            EventBus.Subscribe<ResourceChangedEvent>(OnResourceChanged);
            EventBus.Subscribe<TuanziConsumedFoodEvent>(OnFoodConsumed);
            EventBus.Subscribe<WakeupBroadcastTriggeredEvent>(OnWakeupBroadcast);
            EventBus.Subscribe<FireworkLaunchAudioEvent>(OnFireworkLaunch);
            EventBus.Subscribe<FireworkBurstAudioEvent>(OnFireworkBurst);
            EventBus.Subscribe<FireworksCelebrationStartedEvent>(OnCelebrationStarted);
            EventBus.Subscribe<StarLevelChangedEvent>(OnStarLevelChanged);
            EventBus.Subscribe<WonderStageAdvancedEvent>(OnWonderStageAdvanced);
            EventBus.Subscribe<TechUnlockedEvent>(OnTechUnlocked);
            EventBus.Subscribe<MysteriousVisitorRecruitedEvent>(OnVisitorRecruited);
            EventBus.Subscribe<AchievementUnlockedEvent>(OnAchievementUnlocked);
            EventBus.Subscribe<TuanziCustomizedEvent>(OnTuanziCustomized);
            EventBus.Subscribe<TutorialStepCompletedEvent>(OnTutorialStepCompleted);
            EventBus.Subscribe<HudPanelOpenedEvent>(OnHudPanelOpened);
            EventBus.Subscribe<UiButtonClickAudioEvent>(OnUiClick);
            EventBus.Subscribe<PhotoCapturedEvent>(OnPhotoCaptured);
        }

        private void UnbindEvents()
        {
            if (!_eventsBound) return;
            _eventsBound = false;
            EventBus.Unsubscribe<DayNightChangedEvent>(OnDayNightChanged);
            EventBus.Unsubscribe<WeatherChangedEvent>(OnWeatherChanged);
            EventBus.Unsubscribe<TuanziGrabbedEvent>(OnTuanziGrabbed);
            EventBus.Unsubscribe<TuanziLandedEvent>(OnTuanziLanded);
            EventBus.Unsubscribe<TuanziDroppedInZoneEvent>(OnTuanziDroppedInZone);
            EventBus.Unsubscribe<WorkforceAssignmentChangedEvent>(OnWorkforceAssigned);
            EventBus.Unsubscribe<BuildingPlacedEvent>(OnBuildingPlaced);
            EventBus.Unsubscribe<BuildingUpgradedEvent>(OnBuildingUpgraded);
            EventBus.Unsubscribe<BuildingRelocatedEvent>(OnBuildingRelocated);
            EventBus.Unsubscribe<BuildingVariantChangedEvent>(OnBuildingVariantChanged);
            EventBus.Unsubscribe<BuildingDemolishedEvent>(OnBuildingDemolished);
            EventBus.Unsubscribe<BuildingConstructionCompletedEvent>(OnBuildingCompleted);
            EventBus.Unsubscribe<RoadNetworkChangedEvent>(OnRoadNetworkChanged);
            EventBus.Unsubscribe<DecorChangedEvent>(OnDecorChanged);
            EventBus.Unsubscribe<StoreSaleCompletedEvent>(OnStoreSale);
            EventBus.Unsubscribe<CaravanOrderFulfilledEvent>(OnCaravanOrder);
            EventBus.Unsubscribe<ProductionCompletedEvent>(OnProductionCompleted);
            EventBus.Unsubscribe<ResourceChangedEvent>(OnResourceChanged);
            EventBus.Unsubscribe<TuanziConsumedFoodEvent>(OnFoodConsumed);
            EventBus.Unsubscribe<WakeupBroadcastTriggeredEvent>(OnWakeupBroadcast);
            EventBus.Unsubscribe<FireworkLaunchAudioEvent>(OnFireworkLaunch);
            EventBus.Unsubscribe<FireworkBurstAudioEvent>(OnFireworkBurst);
            EventBus.Unsubscribe<FireworksCelebrationStartedEvent>(OnCelebrationStarted);
            EventBus.Unsubscribe<StarLevelChangedEvent>(OnStarLevelChanged);
            EventBus.Unsubscribe<WonderStageAdvancedEvent>(OnWonderStageAdvanced);
            EventBus.Unsubscribe<TechUnlockedEvent>(OnTechUnlocked);
            EventBus.Unsubscribe<MysteriousVisitorRecruitedEvent>(OnVisitorRecruited);
            EventBus.Unsubscribe<AchievementUnlockedEvent>(OnAchievementUnlocked);
            EventBus.Unsubscribe<TuanziCustomizedEvent>(OnTuanziCustomized);
            EventBus.Unsubscribe<TutorialStepCompletedEvent>(OnTutorialStepCompleted);
            EventBus.Unsubscribe<HudPanelOpenedEvent>(OnHudPanelOpened);
            EventBus.Unsubscribe<UiButtonClickAudioEvent>(OnUiClick);
            EventBus.Unsubscribe<PhotoCapturedEvent>(OnPhotoCaptured);
        }

        private void OnDayNightChanged(DayNightChangedEvent evt) => _isNightTarget = evt.IsNight;
        private void OnWeatherChanged(WeatherChangedEvent evt) => _weatherTarget = evt.NewWeather;

        private void OnTuanziGrabbed(TuanziGrabbedEvent _) =>
            PlaySfx(PickVariant(audioBank?.sfxGrabChirp, audioBank?.sfxGrabChirp2), 0.88f, 0.06f, 0.06f);

        private void OnTuanziLanded(TuanziLandedEvent _) =>
            PlaySfx(PickVariant(audioBank?.sfxLandBoing, audioBank?.sfxLandBoing2), 0.85f, 0.08f, 0.06f);

        private void OnTuanziDroppedInZone(TuanziDroppedInZoneEvent _) =>
            PlaySfx(audioBank?.sfxDropAssign, 0.85f, 0.08f, 0.04f);

        private void OnWorkforceAssigned(WorkforceAssignmentChangedEvent evt)
        {
            if (evt.NewBuildingObject != null) PlaySfx(audioBank?.sfxDropAssign, 0.65f, 0.12f, 0.04f);
        }

        private void OnBuildingPlaced(BuildingPlacedEvent _) =>
            PlaySfx(PickVariant(audioBank?.sfxBuildHammer, audioBank?.sfxBuildHammer2), 0.90f, 0.08f, 0.05f);

        private void OnBuildingUpgraded(BuildingUpgradedEvent _) =>
            PlaySfx(audioBank?.sfxBuildComplete != null ? audioBank.sfxBuildComplete : audioBank?.sfxBuildHammer, 0.92f, 0.10f, 0.03f);

        private void OnBuildingRelocated(BuildingRelocatedEvent _) =>
            PlaySfx(audioBank?.sfxBuildHammer2 != null ? audioBank.sfxBuildHammer2 : audioBank?.sfxBuildHammer, 0.82f, 0.08f, 0.05f);

        private void OnBuildingVariantChanged(BuildingVariantChangedEvent _) =>
            PlaySfx(audioBank?.sfxRoadPlace != null ? audioBank.sfxRoadPlace : audioBank?.sfxUiClick, 0.78f, 0.06f, 0.04f, 1.12f);

        private void OnBuildingDemolished(BuildingDemolishedEvent _) =>
            PlaySfx(audioBank?.sfxUiClose != null ? audioBank.sfxUiClose : audioBank?.sfxBuildHammer, 0.80f, 0.08f, 0.05f, 0.86f);

        private void OnBuildingCompleted(BuildingConstructionCompletedEvent _) =>
            PlaySfx(audioBank?.sfxBuildComplete != null ? audioBank.sfxBuildComplete : audioBank?.sfxDropAssign, 0.86f, 0.14f, 0.03f);

        private void OnRoadNetworkChanged(RoadNetworkChangedEvent _)
        {
            if (Application.isPlaying && Time.timeSinceLevelLoad < 0.6f) return;
            PlayPentatonicBuildNote(audioBank?.sfxRoadPlace != null ? audioBank.sfxRoadPlace : audioBank?.sfxUiClick, 0.72f, 0.055f);
        }

        private void OnDecorChanged(DecorChangedEvent _)
        {
            if (Application.isPlaying && Time.timeSinceLevelLoad < 0.6f) return;
            PlayPentatonicBuildNote(audioBank?.sfxRoadPlace != null ? audioBank.sfxRoadPlace : audioBank?.sfxBuildHammer, 0.74f, 0.06f);
        }

        private void OnStoreSale(StoreSaleCompletedEvent _) =>
            PlaySfx(PickVariant(audioBank?.sfxCoinChime, audioBank?.sfxCoinChime2), 0.74f, 0.18f, 0.05f);

        private void OnCaravanOrder(CaravanOrderFulfilledEvent _) =>
            PlaySfx(PickVariant(audioBank?.sfxCoinChime, audioBank?.sfxCoinChime2), 0.92f, 0.10f, 0.04f);

        private void OnProductionCompleted(ProductionCompletedEvent evt)
        {
            if (evt.OutputResource == TownResourceType.Gold)
                PlaySfx(PickVariant(audioBank?.sfxCoinChime, audioBank?.sfxCoinChime2), 0.55f, 0.25f, 0.05f);
            else if (evt.OutputResource == TownResourceType.HappyHeart)
                PlaySfx(audioBank?.sfxHeartPop, 0.65f, 0.25f, 0.06f);
        }

        private void OnResourceChanged(ResourceChangedEvent evt)
        {
            if (evt.Delta > 0 && evt.Resource == TownResourceType.HappyHeart)
                PlaySfx(audioBank?.sfxHeartPop, 0.68f, 0.22f, 0.06f);
        }

        private void OnFoodConsumed(TuanziConsumedFoodEvent evt)
        {
            if (!evt.FallbackDryRation) PlaySfx(audioBank?.sfxHeartPop, 0.45f, 0.35f, 0.07f);
        }

        private void OnWakeupBroadcast(WakeupBroadcastTriggeredEvent _) =>
            PlaySfx(audioBank?.sfxWakeupHorn, 0.92f, 0.30f, 0.015f);

        private void OnFireworkLaunch(FireworkLaunchAudioEvent _) =>
            PlaySfx(audioBank?.sfxFireworkLaunch, 0.56f, 0.18f, 0.09f);

        private void OnFireworkBurst(FireworkBurstAudioEvent _) =>
            PlaySfx(PickVariant(audioBank?.sfxFireworkBurst, audioBank?.sfxFireworkBurst2), 0.80f, 0.12f, 0.08f);

        private void OnCelebrationStarted(FireworksCelebrationStartedEvent _) =>
            PlaySfx(audioBank?.sfxStarFanfare, 0.96f, 0.40f, 0.01f);

        private void OnStarLevelChanged(StarLevelChangedEvent evt)
        {
            if (evt.NewStar > evt.OldStar) PlaySfx(audioBank?.sfxStarFanfare, 0.95f, 0.35f, 0.01f);
        }

        private void OnWonderStageAdvanced(WonderStageAdvancedEvent _) =>
            PlaySfx(audioBank?.sfxStarFanfare, 0.95f, 0.30f, 0.015f);

        private void OnTechUnlocked(TechUnlockedEvent _) =>
            PlaySfx(audioBank?.sfxAchievementChime != null ? audioBank.sfxAchievementChime : audioBank?.sfxStarFanfare, 0.88f, 0.25f, 0.02f);

        private void OnVisitorRecruited(MysteriousVisitorRecruitedEvent _) =>
            PlaySfx(audioBank?.sfxAchievementChime != null ? audioBank.sfxAchievementChime : audioBank?.sfxDropAssign, 0.88f, 0.25f, 0.02f);

        private void OnAchievementUnlocked(AchievementUnlockedEvent _) =>
            PlaySfx(audioBank?.sfxAchievementChime != null ? audioBank.sfxAchievementChime : audioBank?.sfxStarFanfare, 0.85f, 0.40f, 0.02f);

        private void OnTuanziCustomized(TuanziCustomizedEvent _) =>
            PlaySfx(audioBank?.sfxHeartPop, 0.80f, 0.10f, 0.05f);

        private void OnTutorialStepCompleted(TutorialStepCompletedEvent _) =>
            PlaySfx(audioBank?.sfxDropAssign, 0.82f, 0.15f, 0.02f);

        private void OnHudPanelOpened(HudPanelOpenedEvent _) => PlayUiPanelSound(true);
        private void OnUiClick(UiButtonClickAudioEvent evt) => PlayUiClick(evt.PitchScale);
        private void OnPhotoCaptured(PhotoCapturedEvent _) => PlayPhotoShutter();
    }
}
