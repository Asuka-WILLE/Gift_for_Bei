using TuanTuanTown.Core;
using UnityEngine;

namespace TuanTuanTown.UIAudioPolish
{
    /// <summary>
    /// Procedural cute creature gibberish/mumble voice ("叽叽咕咕").
    /// Pre-synthesizes ten plush vocal-tract phonemes at runtime (zero external audio
    /// files), analyzes punctuation + emotional tone into dynamic intonation contours,
    /// and schedules short chirpy phrases over a small pool of mixer-routed AudioSources.
    /// </summary>
    public sealed class TuanziGibberishVoice
    {
        /// <summary>Intonation contour plan for a single utterance.</summary>
        public struct IntonationPlan
        {
            public int SyllableCount;
            public float BasePitch;
            public float Gain;
            public float[] PitchMultipliers;
            public float[] StepDurations;
            public int[] ClipIndices;
        }

        private const int SampleRate = 22050;
        private const int PhonemeCount = 10;
        private const float PeakNormalize = 0.68f;
        private const float AmbientCooldown = 0.42f;
        private const float HighPriorityCooldown = 0.12f;
        private const float HighPriorityThreshold = 0.75f;
        private const int MaxActiveVoices = 2;
        private const float AmbientCullDistance = 26f;
        private const float DistanceFalloffRange = 28f;
        private const float HighPriorityDistanceFloor = 0.18f;

        private struct ActivePhrase
        {
            public bool Active;
            public IntonationPlan Plan;
            public float VoiceGain;
            public float Priority;
            public float StartClock;
            public int NextSyllable;
            public float NextTime;
        }

        private readonly AudioSource[] _sources;
        private readonly AudioClip[] _clips;
        private readonly ActivePhrase[] _phrases;
        private bool _synthesized;
        private float _clock;
        private float _lastAmbientSpeak = -10f;
        private float _lastHighSpeak = -10f;

        public TuanziGibberishVoice(AudioSource[] voiceSources)
        {
            _sources = voiceSources ?? new AudioSource[0];
            _clips = new AudioClip[PhonemeCount];
            _phrases = new ActivePhrase[_sources.Length];
            _clock = 0f;
            EnsureSynthesized();
        }

        // -------------------------------------------------------------------
        // Diagnostics
        // -------------------------------------------------------------------

        public int SynthesizedClipCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _clips.Length; i++) if (_clips[i] != null) count++;
                return count;
            }
        }

        public int TotalUtterancesPlayed { get; private set; }
        public int TotalSyllablesPlayed { get; private set; }
        public TuanziVoiceTone LastTone { get; private set; }
        public float LastPitchSpan { get; private set; }

        public int ActiveVoiceCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _phrases.Length; i++) if (_phrases[i].Active) count++;
                return count;
            }
        }

        // -------------------------------------------------------------------
        // Phoneme synthesis (warm plush vocal-tract mumbles, no clicks/pops)
        // -------------------------------------------------------------------

        private void EnsureSynthesized()
        {
            if (_synthesized) return;
            _synthesized = true;
            for (int i = 0; i < PhonemeCount; i++)
            {
                if (_clips[i] == null) _clips[i] = SynthesizePhoneme(i);
            }
        }

        /// <summary>
        /// Ten distinct cute phonemes ("ji / gu / bu / ma / mi / pu / en / da / hu / la"):
        /// f0 340-520 Hz with a soft consonant-like onset glide in the first 18%,
        /// gentle 2nd harmonic (0.28x), formant-modulated 3rd harmonic (0.10x),
        /// a low-passed breath puff on attack (first 12ms), raised-cosine
        /// attack (10ms) / release (18ms) envelopes, peak normalized to 0.68.
        /// </summary>
        private static AudioClip SynthesizePhoneme(int index)
        {
            float f0 = 340f + index * 20f; // 340..520 Hz across the ten phonemes
            float duration = Mathf.Lerp(0.065f, 0.095f, index / (PhonemeCount - 1f));
            int samples = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
            float attack = Mathf.Min(0.010f, duration * 0.30f);
            float release = Mathf.Min(0.018f, duration * 0.45f);
            float glideWindow = duration * 0.18f;
            float breathLength = Mathf.Min(0.012f, duration * 0.35f);
            float[] data = new float[samples];

            float phase1 = 0f;
            float phase2 = 0f;
            float phase3 = 0f;
            float breathLp = 0f;
            float invRate = 1f / SampleRate;
            float twoPi = Mathf.PI * 2f;

            for (int n = 0; n < samples; n++)
            {
                float t = n * invRate;

                // Soft consonant-like pitch onset: tiny upward sweep into the vowel.
                float freq = f0;
                if (t < glideWindow)
                {
                    float glide = t / glideWindow;
                    freq = f0 * (0.82f + 0.18f * glide);
                }

                phase1 += freq * invRate;
                phase2 += freq * 2f * invRate;
                // Gentle formant wobble so the 3rd harmonic sounds plush, not a beep.
                float formant = 1f + 0.16f * Mathf.Sin(twoPi * (34f + index * 3f) * t + index * 0.9f);
                phase3 += freq * 3f * formant * invRate;

                float sample = Mathf.Sin(twoPi * phase1)
                    + 0.28f * Mathf.Sin(twoPi * phase2)
                    + 0.10f * Mathf.Sin(twoPi * phase3);

                // Light filtered breath puff on attack.
                if (t < breathLength)
                {
                    float noise = DeterministicNoise(n, index) * 2f - 1f;
                    breathLp += (noise - breathLp) * 0.22f; // one-pole low-pass = soft puff
                    sample += breathLp * 0.55f * (1f - t / breathLength);
                }

                // Raised-cosine attack/release so there are zero clicks or pops.
                float envelope = 1f;
                if (t < attack)
                {
                    envelope = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * t / attack);
                }
                else if (t > duration - release)
                {
                    envelope = 0.5f + 0.5f * Mathf.Cos(Mathf.PI * (duration - t) / release);
                }
                data[n] = sample * envelope;
            }

            // Peak-normalize to ~0.68.
            float peak = 0f;
            for (int n = 0; n < samples; n++)
            {
                float abs = Mathf.Abs(data[n]);
                if (abs > peak) peak = abs;
            }
            if (peak > 0.0001f)
            {
                float scale = PeakNormalize / peak;
                for (int n = 0; n < samples; n++) data[n] *= scale;
            }

            var clip = AudioClip.Create("TuanziVoice_Syl_" + index, samples, 1, SampleRate, false);
            if (clip != null)
            {
                clip.hideFlags = HideFlags.DontSave;
                clip.SetData(data, 0);
            }
            return clip;
        }

        private static float DeterministicNoise(int n, int seed)
        {
            unchecked
            {
                uint h = (uint)(n * 1973 + seed * 26699 + 104729);
                h ^= h >> 13;
                h *= 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFu) / 65535f;
            }
        }

        // -------------------------------------------------------------------
        // Intonation contour analyzer
        // -------------------------------------------------------------------

        public static IntonationPlan BuildIntonationPlan(string text, TuanziVoiceTone tone, int voiceSeed)
        {
            string safe = text ?? string.Empty;
            string lower = safe.ToLowerInvariant();
            bool hasQuestion = lower.IndexOf('?') >= 0 || safe.IndexOf('？') >= 0 || tone == TuanziVoiceTone.Curious;
            bool hasExclaim = lower.IndexOf('!') >= 0 || safe.IndexOf('！') >= 0 ||
                tone == TuanziVoiceTone.Exclaim || tone == TuanziVoiceTone.Cheer;
            bool hasSleepy = safe.IndexOf('~') >= 0 || safe.IndexOf('～') >= 0 ||
                lower.Contains("zz") || tone == TuanziVoiceTone.Sleepy;
            bool hasEllipsis = safe.Contains("...");

            float[] pitches;
            float[] steps;
            float gain;

            if (hasQuestion)
            {
                // Rising question contour with a clearly positive end rise.
                pitches = new[] { 0.97f, 1.03f, 1.26f };
                steps = new[] { 0.085f, 0.085f, 0.085f };
                gain = 0.90f;
            }
            else if (hasExclaim)
            {
                // Bouncy bright energetic cheer.
                pitches = new[] { 1.04f, 1.18f, 1.12f, 1.28f };
                steps = new[] { 0.080f, 0.080f, 0.080f, 0.080f };
                gain = 0.98f;
            }
            else if (hasSleepy || hasEllipsis)
            {
                // Slow gentle descending lullaby warble.
                pitches = new[] { 0.92f, 0.85f, 0.77f };
                steps = new[] { 0.125f, 0.125f, 0.125f };
                gain = 0.65f;
            }
            else if (tone == TuanziVoiceTone.Pout)
            {
                // Brisk staccato falling grumble.
                pitches = new[] { 1.10f, 0.97f, 0.85f };
                steps = new[] { 0.075f, 0.075f, 0.075f };
                gain = 0.85f;
            }
            else if (tone == TuanziVoiceTone.Panic)
            {
                // Rapid high startled squeak-trill.
                pitches = new[] { 1.22f, 1.38f, 1.28f, 1.45f };
                steps = new[] { 0.058f, 0.058f, 0.058f, 0.058f };
                gain = 0.95f;
            }
            else if (tone == TuanziVoiceTone.Dizzy)
            {
                // Wobbly alternating pitch.
                pitches = new[] { 1.06f, 0.88f, 1.12f, 0.84f };
                steps = new[] { 0.090f, 0.090f, 0.090f, 0.090f };
                gain = 0.80f;
            }
            else if (tone == TuanziVoiceTone.Hungry)
            {
                // Soft dip-and-rise whimper.
                pitches = new[] { 0.98f, 0.88f, 1.07f };
                steps = new[] { 0.095f, 0.095f, 0.095f };
                gain = 0.75f;
            }
            else if (tone == TuanziVoiceTone.Work)
            {
                // Cheerful rhythmic work babble.
                pitches = new[] { 1.00f, 1.10f, 1.03f };
                steps = new[] { 0.080f, 0.080f, 0.080f };
                gain = 0.85f;
            }
            else
            {
                // Happy / Neutral: cute conversational babble softly scaled by text length.
                int count = Mathf.Clamp(2 + safe.Length / 6, 2, 5);
                pitches = new float[count];
                steps = new float[count];
                for (int i = 0; i < count; i++)
                {
                    float wave = Mathf.Sin(i * 1.7f + (voiceSeed % 7) * 0.45f);
                    pitches[i] = 1.00f + 0.07f * wave;
                    steps[i] = 0.085f;
                }
                gain = 0.88f;
            }

            // Deterministic per-Tuanzi base timbre, smoothly mapped into [0.88, 1.24].
            unchecked
            {
                uint h = (uint)voiceSeed * 2654435761u + 144665u;
                h ^= h >> 16;
                h *= 2246822519u;
                h ^= h >> 13;
                float t01 = (h % 10007u) / 10006f;
                float smooth = t01 * t01 * (3f - 2f * t01); // smoothstep for an even spread
                var plan = new IntonationPlan
                {
                    SyllableCount = pitches.Length,
                    BasePitch = Mathf.Lerp(0.88f, 1.24f, smooth),
                    Gain = gain,
                    PitchMultipliers = pitches,
                    StepDurations = steps,
                    ClipIndices = new int[pitches.Length]
                };
                for (int i = 0; i < pitches.Length; i++)
                {
                    plan.ClipIndices[i] = (int)((h + (uint)(i * 7 + (int)tone * 31)) % (uint)PhonemeCount);
                }
                return plan;
            }
        }

        // -------------------------------------------------------------------
        // Runtime scheduler
        // -------------------------------------------------------------------

        public bool TrySpeak(TuanziVoiceUtteranceEvent evt, Vector3? listenerPos)
        {
            if (_sources == null || _sources.Length == 0) return false;
            if (!TownAudioSettings.VoiceEnabled || TownAudioSettings.VoiceVolume <= 0.001f) return false;
            EnsureSynthesized();

            bool highPriority = evt.Priority >= HighPriorityThreshold;
            float cooldown = highPriority ? HighPriorityCooldown : AmbientCooldown;
            if (_clock - (highPriority ? _lastHighSpeak : _lastAmbientSpeak) < cooldown) return false;

            // Camera distance attenuation with ambient culling.
            float distanceFactor = 1f;
            if (listenerPos.HasValue)
            {
                float dist = Vector3.Distance(listenerPos.Value, evt.WorldPosition);
                if (!highPriority && dist > AmbientCullDistance) return false;
                distanceFactor = Mathf.Clamp01(1f - dist / DistanceFalloffRange);
                if (highPriority) distanceFactor = Mathf.Max(HighPriorityDistanceFloor, distanceFactor);
            }

            var plan = BuildIntonationPlan(evt.Text, evt.Tone, evt.VoiceSeed);
            if (Mathf.Abs(evt.PitchOffset) > 0.001f)
            {
                plan.BasePitch = Mathf.Clamp(plan.BasePitch + evt.PitchOffset, 0.72f, 1.48f);
            }
            if (evt.TempoMultiplier > 0.25f && Mathf.Abs(evt.TempoMultiplier - 1f) > 0.01f && plan.StepDurations != null)
            {
                float invTempo = 1f / Mathf.Clamp(evt.TempoMultiplier, 0.65f, 1.55f);
                for (int i = 0; i < plan.StepDurations.Length; i++)
                {
                    plan.StepDurations[i] = Mathf.Clamp(plan.StepDurations[i] * invTempo, 0.04f, 0.24f);
                }
            }
            int slot = AllocateSlot(highPriority);
            if (slot < 0) return false;

            var phrase = _phrases[slot];
            phrase.Active = true;
            phrase.Plan = plan;
            phrase.VoiceGain = plan.Gain * TownAudioSettings.VoiceVolume * distanceFactor;
            phrase.Priority = evt.Priority;
            phrase.StartClock = _clock;
            phrase.NextSyllable = 1;
            phrase.NextTime = _clock + plan.StepDurations[0];
            _phrases[slot] = phrase;

            if (highPriority) _lastHighSpeak = _clock;
            else _lastAmbientSpeak = _clock;

            PlaySyllable(slot, 0);
            TotalUtterancesPlayed++;
            TotalSyllablesPlayed++;
            LastTone = evt.Tone;
            LastPitchSpan = ComputePitchSpan(plan);
            return true;
        }

        /// <summary>Advances the internal clock and fires subsequent syllables. Zero per-frame GC allocations.</summary>
        public void Step(float dt)
        {
            _clock += dt > 0f ? dt : 0f;
            for (int i = 0; i < _phrases.Length; i++)
            {
                ActivePhrase phrase = _phrases[i];
                if (!phrase.Active) continue;
                bool stillSpeaking = true;
                while (phrase.NextSyllable < phrase.Plan.SyllableCount && _clock >= phrase.NextTime)
                {
                    PlaySyllable(i, phrase.NextSyllable);
                    TotalSyllablesPlayed++;
                    phrase.NextSyllable++;
                    if (phrase.NextSyllable < phrase.Plan.SyllableCount)
                    {
                        int stepIndex = Mathf.Min(phrase.NextSyllable, phrase.Plan.StepDurations.Length - 1);
                        phrase.NextTime += phrase.Plan.StepDurations[stepIndex];
                    }
                    else
                    {
                        stillSpeaking = false;
                    }
                }
                if (!stillSpeaking) phrase.Active = false;
                _phrases[i] = phrase;
            }
        }

        private int AllocateSlot(bool highPriority)
        {
            int active = 0;
            int free = -1;
            for (int i = 0; i < _phrases.Length; i++)
            {
                if (_phrases[i].Active) active++;
                else if (free < 0) free = i;
            }
            if (active < MaxActiveVoices && free >= 0) return free;
            if (!highPriority) return -1;

            // High-priority voices may steal the oldest ambient slot.
            int stolen = -1;
            float oldest = float.MaxValue;
            for (int i = 0; i < _phrases.Length; i++)
            {
                if (!_phrases[i].Active) continue;
                if (_phrases[i].Priority < HighPriorityThreshold && _phrases[i].StartClock < oldest)
                {
                    oldest = _phrases[i].StartClock;
                    stolen = i;
                }
            }
            if (stolen >= 0)
            {
                ActivePhrase cleared = default;
                _phrases[stolen] = cleared;
                var src = _sources[stolen];
                if (src != null) src.Stop();
            }
            return stolen;
        }

        private void PlaySyllable(int sourceIndex, int syllableIndex)
        {
            if (_sources == null || sourceIndex < 0 || sourceIndex >= _sources.Length) return;
            var source = _sources[sourceIndex];
            if (source == null) return;
            ActivePhrase phrase = _phrases[sourceIndex];
            var plan = phrase.Plan;
            int clipIndex = syllableIndex < plan.ClipIndices.Length ? plan.ClipIndices[syllableIndex] : 0;
            AudioClip clip = clipIndex >= 0 && clipIndex < _clips.Length ? _clips[clipIndex] : null;
            if (clip == null) return;
            float multiplier = syllableIndex < plan.PitchMultipliers.Length ? plan.PitchMultipliers[syllableIndex] : 1f;
            source.pitch = Mathf.Clamp(plan.BasePitch * multiplier, 0.1f, 3f);
            source.PlayOneShot(clip, Mathf.Clamp01(phrase.VoiceGain));
        }

        private static float ComputePitchSpan(IntonationPlan plan)
        {
            if (plan.PitchMultipliers == null || plan.PitchMultipliers.Length == 0) return 0f;
            float min = plan.PitchMultipliers[0];
            float max = min;
            for (int i = 1; i < plan.PitchMultipliers.Length; i++)
            {
                float v = plan.PitchMultipliers[i];
                if (v < min) min = v;
                if (v > max) max = v;
            }
            return max - min;
        }

        public void Release()
        {
            for (int i = 0; i < _phrases.Length; i++) _phrases[i] = default;
            for (int i = 0; i < _clips.Length; i++)
            {
                if (_clips[i] == null) continue;
                if (Application.isPlaying) UnityEngine.Object.Destroy(_clips[i]);
                else UnityEngine.Object.DestroyImmediate(_clips[i]);
                _clips[i] = null;
            }
            _synthesized = false;
        }
    }
}