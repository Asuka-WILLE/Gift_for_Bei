using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace TuanTuanTown.UIAudioPolish
{
    /// <summary>
    /// Event-driven town audio. Two music decks, weather beds, occasional birds,
    /// separate UI voices and a bounded gameplay pool, all routed via the mixer.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TownAudioController : MonoBehaviour
    {
        private const int SfxPoolSize = 10;
        private const float BgmBaseGain = 0.68f;
        private const float AmbienceBaseGain = 0.33f;
        private const float DayBirdsGain = 0.19f;
        private const float NightCricketsGain = 0.15f;
        private const float CrossfadeSpeed = 0.46f;
        private const float PauseDuckFactor = 0.50f; // -6 dB
        private const float PlaylistFadeSeconds = 2.4f;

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

        private AudioSource _music;
        private AudioSource _outgoing;
        private bool _musicRequested;
        private bool _musicNight;
        private bool _musicMenu;
        private float _crossfade = 1f;
        private float _fadeSeconds;
        private float _birdDelay;
        private float _birdGain;
        private int _birdIndex;
        // Audio should never change the sequence of world events or town generation.
        private readonly System.Random _random = new System.Random();
        private AudioSource _ambDayBirdsSource;
        private AudioSource _ambNightCricketsSource;
        private AudioSource _ambRainSource;
        private AudioSource _ambWindSource;
        private readonly AudioSource[] _uiSources = new AudioSource[3];
        private readonly AudioSource[] _voiceSources = new AudioSource[3];
        private TuanziGibberishVoice _gibberishVoice;
        private int _gibberishStepFrame = -1;
        private readonly List<AudioSource> _sfxPool = new List<AudioSource>(SfxPoolSize);
        private readonly Dictionary<AudioClip, float> _lastPlayedUnscaled = new Dictionary<AudioClip, float>();
        private readonly Queue<float> _globalSfxTimestamps = new Queue<float>(16);
        private const int GlobalSfxMaxPerWindow = 6;
        private const float GlobalSfxWindowSeconds = 0.15f;

        private readonly HashSet<AudioClip> _alternate = new HashSet<AudioClip>();
        private int _dayTrackIndex;
        private int _nightTrackIndex;
        private enum Reward { None, Heart, Production, Sale, Delivery }
        private Reward _pendingReward;
        private float _nextReward;
        private float _nextDelivery;
        private float _celebrationTime;
        private float _musicFocus = 1f;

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
        public TuanziGibberishVoice GibberishVoice => _gibberishVoice;
        public bool IsInitialized => _initialized;
        public bool IsNightBgmTarget => _isNightTarget;
        public WorldWeatherType WeatherTarget => _weatherTarget;
        public float NightBlend => _nightBlend;
        public bool MixerHasExposedParams => _mixerHasExposedParams;
        public int TotalManagedSources => 6 + _uiSources.Length + _sfxPool.Count;
        public int TotalSfxPlayedCount { get; private set; }
        public AudioClip LastPlayedSfxClip { get; private set; }

        public float MasterVolume => _masterVol;
        public float BgmVolume => _bgmVol;
        public float SfxVolume => _sfxVol;
        public float AmbienceVolume => _ambienceVol;
        public float UiVolume => _uiVol;

        public void SetAudioBank(TownAudioBankSO bank)
        {
            if (audioBank == bank) return;
            audioBank = bank;
            if (!_initialized) return;
            StopAllSources();
            _initialized = false;
            EnsureInitialized();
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
            ProbeAndApplyMixerVolumes();
            SyncFromWorldLoop();
            if (playBgmOnStart)
            {
                StartBgmPlayback();
            }
        }

        private void OnDisable()
        {
            UnbindEvents();
            _pendingReward = Reward.None;
            StopAllSources();
            if (!Application.isBatchMode && !Application.isEditor) AudioListener.pause = false;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            // Quietly mute when alt-tabbed to WeChat/browser in standalone builds; never disturb Editor/BatchMode audits.
            if (!Application.isPlaying || Application.isBatchMode || Application.isEditor) return;
            AudioListener.pause = !hasFocus;
        }

        private void OnDestroy()
        {
            UnbindEvents();
            StopAllSources();
            if (!Application.isBatchMode && !Application.isEditor) AudioListener.pause = false;
            _gibberishVoice?.Release();
            _gibberishVoice = null;
        }

        private void Update()
        {
            if (!_initialized) return;
            if (!_pausedDucking && Time.timeScale > 0.001f)
            {
                StepGibberishVoice(Time.deltaTime);
            }
            StepAudio(Time.unscaledDeltaTime);
        }

        public void EnsureInitialized()
        {
            if (_initialized || audioBank == null) return;
            _initialized = true;
            _birdDelay = Range(18f, 36f);
            _birdIndex = _random.Next(3);

            LoadSavedVolumes();
            CreateManagedAudioSources();
            if (!Application.isPlaying) ProbeAndApplyMixerVolumes();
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

            _celebrationTime = Mathf.Max(0f, _celebrationTime - dt);
            _musicFocus = Mathf.MoveTowards(_musicFocus, _celebrationTime > 0f ? .72f : 1f,
                (_celebrationTime > 0f ? 3f : .6f) * dt);
            if (Application.isPlaying) StepMusic(dt);
            StepBirds(dt);
            ApplyLoopVolumesImmediate();
            StepGibberishVoice(dt);
        }

        public void StartBgmPlayback()
        {
            EnsureInitialized();
            _musicRequested = true;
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
            if (_music == null || _music.outputAudioMixerGroup != audioBank.bgmGroup) return false;
            if (_outgoing == null || _outgoing.outputAudioMixerGroup != audioBank.bgmGroup) return false;
            if (_ambDayBirdsSource == null || _ambDayBirdsSource.outputAudioMixerGroup != audioBank.ambienceGroup) return false;
            if (_ambNightCricketsSource == null || _ambNightCricketsSource.outputAudioMixerGroup != audioBank.ambienceGroup) return false;
            if (_ambRainSource == null || _ambRainSource.outputAudioMixerGroup != audioBank.ambienceGroup) return false;
            if (_ambWindSource == null || _ambWindSource.outputAudioMixerGroup != audioBank.ambienceGroup) return false;
            foreach (var ui in _uiSources)
                if (ui == null || ui.outputAudioMixerGroup != audioBank.uiGroup) return false;
            for (int i = 0; i < _sfxPool.Count; i++)
            {
                if (_sfxPool[i] == null || _sfxPool[i].outputAudioMixerGroup != audioBank.sfxGroup) return false;
            }
            for (int i = 0; i < _voiceSources.Length; i++)
            {
                if (_voiceSources[i] == null || _voiceSources[i].outputAudioMixerGroup != audioBank.sfxGroup) return false;
            }
            return true;
        }

        // -------------------------------------------------------------------
        // Public SFX triggers
        // -------------------------------------------------------------------

        public void PlayUiClick(float pitchScale = 1f)
        {
            if (!_initialized) return;
            var clip = PickVariant(audioBank.sfxUiClick, audioBank.sfxUiClick2);
            PlayUi(clip, .54f, .055f, Mathf.Clamp(pitchScale, .92f, 1.1f), audioBank.sfxUiClick);
        }

        public void PlayUiPanelSound(bool opening)
        {
            if (!_initialized) return;
            var clip = opening ? audioBank.sfxUiOpen : audioBank.sfxUiClose;
            PlayUi(clip != null ? clip : audioBank.sfxUiClick, .70f, .12f, 1f);
        }

        public void PlayPhotoShutter()
        {
            if (_initialized) PlayUi(audioBank.sfxPhotoShutter, .48f, .38f, 1f);
        }

        private void PlayUi(AudioClip clip, float volume, float interval, float pitch, AudioClip key = null)
        {
            if (clip == null || !CanPlayClip(key != null ? key : clip, interval)) return;
            foreach (var src in _uiSources)
            {
                if (src.isPlaying) continue;
                PlayVoice(src, clip, volume * FallbackGain(_uiVol), pitch);
                break;
            }
        }

        private void PlayVoice(AudioSource src, AudioClip clip, float volume, float pitch)
        {
            src.pitch = pitch;
            src.clip = clip;
            src.volume = volume;
            if (Application.isPlaying) src.Play();
            RecordPlayed(clip);
        }

        public void PlaySfx(AudioClip clip, float volume = 0.85f, float minInterval = 0.05f, float pitchJitter = 0.06f, float basePitch = 1f)
        {
            TryPlaySfx(clip, volume, minInterval, pitchJitter, basePitch);
        }

        private bool TryPlaySfx(AudioClip clip, float volume, float interval, float jitter = 0f,
            float pitch = 1f, AudioClip key = null, bool priority = false)
        {
            if (!_initialized || clip == null || (!priority && !CheckGlobalSfxBudget())) return false;
            // Leave two voices for player-initiated deliveries and milestone flourishes.
            // Never retune a voice that is still ringing.
            int limit = priority ? _sfxPool.Count : _sfxPool.Count - 2;
            for (int i = limit - 1; i >= 0; --i)
            {
                var src = _sfxPool[i];
                if (src.isPlaying) continue;
                if (!CanPlayClip(key != null ? key : clip, interval)) return false;
                PlayVoice(src, clip, Mathf.Clamp01(volume) * FallbackGain(_sfxVol),
                    Mathf.Clamp(pitch + Range(-jitter, jitter), .70f, 2.15f));
                _globalSfxTimestamps.Enqueue(Time.unscaledTime);
                return true;
            }
            return false;
        }

        private float Range(float low, float high) => low + (high-low) * (float)_random.NextDouble();

        private void PlayPentatonicBuildNote(AudioClip clip, float volume, float minInterval)
        {
            if (clip == null) return;
            float now = Time.unscaledTime;
            if (now - _lastPentatonicTime > 1.55f)
            {
                _pentatonicStep = 0;
            }
            float pitch = PentatonicRatios[_pentatonicStep % PentatonicRatios.Length];
            if (!TryPlaySfx(clip, volume, minInterval, pitch: pitch)) return;
            _pentatonicStep = (_pentatonicStep + 1) % PentatonicRatios.Length;
            _lastPentatonicTime = now;
        }

        private AudioClip PickVariant(AudioClip primary, AudioClip secondary)
        {
            if (secondary == null) return primary;
            if (primary == null) return secondary;
            if (_alternate.Add(primary)) return primary;
            _alternate.Remove(primary);
            return secondary;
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

            _music = CreateSource("BGM_A", bgmGrp, false, null);
            _outgoing = CreateSource("BGM_B", bgmGrp, false, null);
            _ambDayBirdsSource = CreateSource("Ambience_DayBirds", ambGrp, false, null);
            _ambNightCricketsSource = CreateSource("Ambience_NightCrickets", ambGrp, loop: true, audioBank != null ? audioBank.ambNightCrickets : null);
            _ambRainSource = CreateSource("Ambience_Rain", ambGrp, loop: true, audioBank != null ? audioBank.ambRainSoft : null);
            _ambWindSource = CreateSource("Ambience_Wind", ambGrp, loop: true, audioBank != null ? audioBank.ambWindPlayful : null);
            for (int i = 0; i < _uiSources.Length; i++)
                _uiSources[i] = CreateSource($"UI_Feedback_{i}", uiGrp, false, null);

            _sfxPool.Clear();
            for (int i = 0; i < SfxPoolSize; i++)
            {
                _sfxPool.Add(CreateSource($"SFX_Pool_{i:00}", sfxGrp, loop: false, null));
            }

            _gibberishVoice?.Release();
            for (int i = 0; i < _voiceSources.Length; i++)
                _voiceSources[i] = CreateSource($"Voice_{i}", sfxGrp, loop: false, null);
            _gibberishVoice = new TuanziGibberishVoice(_voiceSources);
        }

        // Steps the procedural voice scheduler without double-advancing when both
        // Update() and StepAudio() run in the same frame.
        private void StepGibberishVoice(float dt)
        {
            if (_gibberishVoice == null) return;
            if (Application.isPlaying && Time.frameCount == _gibberishStepFrame) return;
            _gibberishStepFrame = Time.frameCount;
            _gibberishVoice.Step(dt);
        }

        private static AudioClip NextClip(AudioClip[] playlist, ref int index, AudioClip fallback)
        {
            if (playlist == null) return fallback;
            for (int i = 0; i < playlist.Length; ++i)
            {
                index %= playlist.Length;
                var clip = playlist[index++];
                if (clip != null) return clip;
            }
            return fallback;
        }

        private void StepMusic(float dt)
        {
            if (!_musicRequested) return;
            if (_crossfade < 1f)
            {
                _crossfade = Mathf.MoveTowards(_crossfade, 1f, dt / _fadeSeconds);
                if (_crossfade < 1f) return;
                _outgoing.Stop();
            }

            bool changing = _mainMenuMode != _musicMenu || (!_mainMenuMode && _musicNight != _isNightTarget);
            bool playing = _music.isPlaying;
            float remaining = playing ? _music.clip.length - _music.time : 0f;
            if (playing && !changing && (_music.loop || remaining > PlaylistFadeSeconds)) return;

            // Advance only the audible playlist. Interrupted days and nights don't
            // restart the same first track on every sunrise or after skipping night.
            AudioClip next;
            if (_mainMenuMode)
                next = audioBank.bgmMainMenu != null ? audioBank.bgmMainMenu : audioBank.bgmDayCozy;
            else if (_isNightTarget)
                next = NextClip(audioBank.bgmNightPlaylist, ref _nightTrackIndex, audioBank.bgmNightLullaby);
            else
                next = NextClip(audioBank.bgmDayPlaylist, ref _dayTrackIndex, audioBank.bgmDayCozy);
            if (next == null) return;
            _musicNight = _isNightTarget;
            _musicMenu = _mainMenuMode;
            (_music, _outgoing) = (_outgoing, _music);
            _music.clip = next;
            _music.volume = 0f;
            _music.loop = _mainMenuMode;
            _music.Play();
            _fadeSeconds = playing ? Mathf.Clamp(remaining, .1f, PlaylistFadeSeconds) : .32f;
            _crossfade = 0f;
        }

        private float MusicTrim(AudioClip clip)
        {
            // The original music box master sits about 3 dB above the other night tracks.
            return clip == audioBank.bgmNightLullaby ? .69f : 1f;
        }

        private void StepBirds(float dt)
        {
            bool sunny = !_mainMenuMode && !_isNightTarget && !_pausedDucking &&
                _weatherTarget == WorldWeatherType.Sunny && _nightBlend < .05f &&
                _rainBlend < .05f && _windBlend < .05f;
            _birdGain = Mathf.MoveTowards(_birdGain, sunny ? 1f : 0f, dt * 4f);
            if (!sunny)
            {
                if (_birdGain == 0f && _ambDayBirdsSource.isPlaying) _ambDayBirdsSource.Stop();
                _birdDelay = Mathf.Max(_birdDelay, 12f);
                return;
            }
            _birdDelay -= dt;
            if (_birdDelay > 0f) return;
            _birdDelay = Range(48f, 95f);
            _birdIndex = (_birdIndex + _random.Next(1, 3)) % 3;
            var clip = _birdIndex == 0 ? audioBank.ambDayBirds :
                _birdIndex == 1 ? audioBank.ambDayBirds2 : audioBank.ambDayBirds3;
            _ambDayBirdsSource.clip = clip != null ? clip : audioBank.ambDayBirds;
            if (_ambDayBirdsSource.clip == null) return;
            _ambDayBirdsSource.panStereo = Range(-.32f, .32f);
            if (Application.isPlaying) _ambDayBirdsSource.Play();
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
            if (!_initialized) return;
            float bgmMaster = BgmBaseGain * _duckCurrent * _musicFocus * FallbackGain(_bgmVol);
            float angle = _crossfade * Mathf.PI * .5f;
            _music.volume = bgmMaster * Mathf.Sin(angle) * MusicTrim(_music.clip);
            _outgoing.volume = bgmMaster * Mathf.Max(0f, Mathf.Cos(angle)) * MusicTrim(_outgoing.clip);

            float ambMaster = _mainMenuMode ? 0f : _duckCurrent * FallbackGain(_ambienceVol);
            float rainDuck = 1f - _rainBlend * .72f;
            _ambDayBirdsSource.volume = _birdGain * DayBirdsGain * ambMaster;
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
            if (_music != null) _music.Stop();
            if (_outgoing != null) _outgoing.Stop();
            _crossfade = 1f;
            if (_ambDayBirdsSource != null) _ambDayBirdsSource.Stop();
            if (_ambNightCricketsSource != null) _ambNightCricketsSource.Stop();
            if (_ambRainSource != null) _ambRainSource.Stop();
            if (_ambWindSource != null) _ambWindSource.Stop();
            foreach (var ui in _uiSources) if (ui != null) ui.Stop();
            for (int i = 0; i < _sfxPool.Count; i++)
            {
                if (_sfxPool[i] != null) _sfxPool[i].Stop();
            }
            for (int i = 0; i < _voiceSources.Length; i++)
            {
                if (_voiceSources[i] != null) _voiceSources[i].Stop();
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
            EventBus.Subscribe<TuanziVoiceUtteranceEvent>(OnTuanziVoiceUtterance);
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
            EventBus.Unsubscribe<TuanziVoiceUtteranceEvent>(OnTuanziVoiceUtterance);
        }

        private void OnDayNightChanged(DayNightChangedEvent evt) => _isNightTarget = evt.IsNight;
        private void OnWeatherChanged(WeatherChangedEvent evt) => _weatherTarget = evt.NewWeather;

        private void OnTuanziGrabbed(TuanziGrabbedEvent evt)
        {
            TryPlaySfx(PickVariant(audioBank?.sfxGrabChirp, audioBank?.sfxGrabChirp2),
                .56f, .09f, .025f, key: audioBank?.sfxGrabChirp);
            TriggerTuanziVoiceReaction(evt.TuanziObject, TuanziVoiceTone.Panic, evt.TuanziObject != null ? evt.TuanziObject.transform.position : Vector3.zero);
        }

        private void OnTuanziLanded(TuanziLandedEvent evt)
        {
            TryPlaySfx(PickVariant(audioBank?.sfxLandBoing, audioBank?.sfxLandBoing2),
                .68f, .12f, .03f, key: audioBank?.sfxLandBoing);
            TriggerTuanziVoiceReaction(evt.TuanziObject, TuanziVoiceTone.Dizzy, evt.LandingPosition);
        }

        private void TriggerTuanziVoiceReaction(GameObject tuanzi, TuanziVoiceTone tone, Vector3 worldPosition)
        {
            if (_gibberishVoice == null || tuanzi == null) return;
            Vector3? listenerPos = Camera.main != null ? Camera.main.transform.position : (Vector3?)null;
            var voiceEvt = new TuanziVoiceUtteranceEvent(tuanzi, tuanzi.GetInstanceID(), string.Empty,
                tone, worldPosition, 0.9f);
            _gibberishVoice.TrySpeak(voiceEvt, listenerPos);
        }

        private void OnTuanziVoiceUtterance(TuanziVoiceUtteranceEvent evt)
        {
            if (_pausedDucking || (Application.isPlaying && Time.timeScale <= 0.001f)) return;
            Vector3? listenerPos = Camera.main != null ? Camera.main.transform.position : (Vector3?)null;
            _gibberishVoice?.TrySpeak(evt, listenerPos);
        }

        private void OnTuanziDroppedInZone(TuanziDroppedInZoneEvent _) =>
            PlaySfx(audioBank?.sfxDropAssign, 0.85f, 0.08f, 0f);

        private void OnWorkforceAssigned(WorkforceAssignmentChangedEvent evt)
        {
            if (evt.NewBuildingObject != null) PlaySfx(audioBank?.sfxDropAssign, 0.65f, 0.12f, 0f);
        }

        private void OnBuildingPlaced(BuildingPlacedEvent _) =>
            TryPlaySfx(PickVariant(audioBank?.sfxBuildHammer, audioBank?.sfxBuildHammer2),
                .52f, .13f, .03f, key: audioBank?.sfxBuildHammer);

        private void OnBuildingUpgraded(BuildingUpgradedEvent _) =>
            PlaySfx(audioBank?.sfxBuildComplete != null ? audioBank.sfxBuildComplete : audioBank?.sfxBuildHammer, 0.92f, 0.10f, 0f);

        private void OnBuildingRelocated(BuildingRelocatedEvent _) =>
            PlaySfx(audioBank?.sfxBuildHammer2 != null ? audioBank.sfxBuildHammer2 : audioBank?.sfxBuildHammer, 0.50f, 0.13f, 0.03f);

        private void OnBuildingVariantChanged(BuildingVariantChangedEvent _) =>
            PlaySfx(audioBank?.sfxRoadPlace != null ? audioBank.sfxRoadPlace : audioBank?.sfxUiClick, 0.78f, 0.06f, 0.04f, 1.12f);

        private void OnBuildingDemolished(BuildingDemolishedEvent _) =>
            PlaySfx(audioBank?.sfxUiClose != null ? audioBank.sfxUiClose : audioBank?.sfxBuildHammer, 0.80f, 0.08f, 0.05f, 0.86f);

        private void OnBuildingCompleted(BuildingConstructionCompletedEvent _) =>
            PlaySfx(audioBank?.sfxBuildComplete != null ? audioBank.sfxBuildComplete : audioBank?.sfxDropAssign, 0.86f, 0.14f, 0f);

        private void OnRoadNetworkChanged(RoadNetworkChangedEvent _)
        {
            if (Application.isPlaying && Time.timeSinceLevelLoad < 0.6f) return;
            PlayPentatonicBuildNote(audioBank?.sfxRoadPlace != null ? audioBank.sfxRoadPlace : audioBank?.sfxUiClick, 0.57f, 0.10f);
        }

        private void OnDecorChanged(DecorChangedEvent _)
        {
            if (Application.isPlaying && Time.timeSinceLevelLoad < 0.6f) return;
            PlayPentatonicBuildNote(audioBank?.sfxRoadPlace != null ? audioBank.sfxRoadPlace : audioBank?.sfxBuildHammer, 0.61f, 0.10f);
        }

        // Inventory changes are published before the corresponding sale/order.
        // Resolve them once at the end of the frame, including simultaneous buildings.
        private void QueueReward(Reward reward)
        {
            if (_mainMenuMode || _pausedDucking || (int)reward <= (int)_pendingReward) return;
            _pendingReward = reward;
        }

        private void LateUpdate()
        {
            Reward reward = _pendingReward;
            _pendingReward = Reward.None;
            if (!_initialized || reward == Reward.None || _pausedDucking || _mainMenuMode) return;
            float now = Time.unscaledTime;
            if (reward == Reward.Delivery)
            {
                if (now < _nextDelivery) return;
                var clip = audioBank.sfxCoinChime2 != null ? audioBank.sfxCoinChime2 : audioBank.sfxCoinChime;
                if (!TryPlaySfx(clip, .76f, .42f, priority: true)) return;
                _nextDelivery = now + .6f;
            }
            else
            {
                if (now < _nextReward || _celebrationTime > 0f) return;
                bool heart = reward == Reward.Heart;
                var clip = heart ? audioBank.sfxHeartPop : audioBank.sfxCoinChime;
                float gain = reward == Reward.Sale ? .62f : .48f;
                if (!TryPlaySfx(clip, gain, .48f)) return;
            }
            _nextReward = now + (reward == Reward.Heart ? 2.8f : 1.65f);
        }

        private void OnStoreSale(StoreSaleCompletedEvent _) => QueueReward(Reward.Sale);
        private void OnCaravanOrder(CaravanOrderFulfilledEvent _) => QueueReward(Reward.Delivery);

        private void OnProductionCompleted(ProductionCompletedEvent evt)
        {
            if (evt.OutputResource == TownResourceType.Gold) QueueReward(Reward.Production);
        }

        private void OnResourceChanged(ResourceChangedEvent evt)
        {
            if (evt.Delta > 0 && evt.Resource == TownResourceType.HappyHeart) QueueReward(Reward.Heart);
        }

        private void OnFoodConsumed(TuanziConsumedFoodEvent evt)
        {
            if (!evt.FallbackDryRation) QueueReward(Reward.Heart);
        }

        private void OnWakeupBroadcast(WakeupBroadcastTriggeredEvent _) =>
            PlaySfx(audioBank?.sfxWakeupHorn, 0.57f, 0.75f, 0f);

        private void OnFireworkLaunch(FireworkLaunchAudioEvent _) =>
            PlaySfx(audioBank?.sfxFireworkLaunch, 0.31f, 0.46f, 0.045f);

        private void OnFireworkBurst(FireworkBurstAudioEvent _) =>
            TryPlaySfx(PickVariant(audioBank?.sfxFireworkBurst, audioBank?.sfxFireworkBurst2),
                .36f, .55f, .035f, key: audioBank?.sfxFireworkBurst);

        private void PlayCelebration(bool major)
        {
            if (audioBank == null || _celebrationTime > 0f) return;
            var clip = major || audioBank.sfxAchievementChime == null
                ? audioBank.sfxStarFanfare : audioBank.sfxAchievementChime;
            if (TryPlaySfx(clip, .78f, .85f, priority: true))
                _celebrationTime = clip.length;
        }

        private void OnCelebrationStarted(FireworksCelebrationStartedEvent _) => PlayCelebration(true);
        private void OnStarLevelChanged(StarLevelChangedEvent evt)
        {
            if (evt.NewStar > evt.OldStar) PlayCelebration(true);
        }
        private void OnWonderStageAdvanced(WonderStageAdvancedEvent _) => PlayCelebration(true);
        private void OnTechUnlocked(TechUnlockedEvent _) => PlayCelebration(false);
        private void OnVisitorRecruited(MysteriousVisitorRecruitedEvent _) => PlayCelebration(false);
        private void OnAchievementUnlocked(AchievementUnlockedEvent _) => PlayCelebration(false);

        private void OnTuanziCustomized(TuanziCustomizedEvent evt)
        {
            PlaySfx(audioBank?.sfxHeartPop, 0.80f, 0.10f, 0f);
            TriggerTuanziVoiceReaction(evt.TuanziObject, TuanziVoiceTone.Cheer,
                evt.TuanziObject != null ? evt.TuanziObject.transform.position : Vector3.zero);
        }

        private void OnTutorialStepCompleted(TutorialStepCompletedEvent _) =>
            PlaySfx(audioBank?.sfxDropAssign, 0.82f, 0.15f, 0f);

        private void OnHudPanelOpened(HudPanelOpenedEvent _) => PlayUiPanelSound(true);
        private void OnUiClick(UiButtonClickAudioEvent evt) => PlayUiClick(evt.PitchScale);
        private void OnPhotoCaptured(PhotoCapturedEvent _) => PlayPhotoShutter();
    }
}
