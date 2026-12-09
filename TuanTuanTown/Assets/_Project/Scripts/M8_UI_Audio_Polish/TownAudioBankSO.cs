using UnityEngine;
using UnityEngine.Audio;

namespace TuanTuanTown.UIAudioPolish
{
    /// <summary>
    /// Direct ScriptableObject catalog for the AudioMixer, 5 mixer groups, and all 16 synthesized healing WAV clips.
    /// Zero Resources.Load or AssetDatabase calls so Standalone Windows builds always embed every clip &amp; mixer group.
    /// </summary>
    [CreateAssetMenu(fileName = "TownAudioBank_S10", menuName = "TuanTuanTown/Audio/Town Audio Bank")]
    public sealed class TownAudioBankSO : ScriptableObject
    {
        [Header("AudioMixer & Groups")]
        public AudioMixer mixer;
        public AudioMixerGroup masterGroup;
        public AudioMixerGroup bgmGroup;
        public AudioMixerGroup sfxGroup;
        public AudioMixerGroup ambienceGroup;
        public AudioMixerGroup uiGroup;

        [Header("Healing Day / Night BGM Loops (Stereo, Streaming)")]
        public AudioClip bgmDayCozy;
        public AudioClip bgmNightLullaby;

        [Header("Weather Ambience Loops (Stereo, CompressedInMemory)")]
        public AudioClip ambRainSoft;
        public AudioClip ambWindPlayful;

        [Header("Q-Bounce Gameplay SFX (Mono, DecompressOnLoad)")]
        public AudioClip sfxGrabChirp;
        public AudioClip sfxLandBoing;
        public AudioClip sfxDropAssign;
        public AudioClip sfxBuildHammer;
        public AudioClip sfxCoinChime;
        public AudioClip sfxHeartPop;
        public AudioClip sfxWakeupHorn;
        public AudioClip sfxFireworkLaunch;
        public AudioClip sfxFireworkBurst;
        public AudioClip sfxStarFanfare;

        [Header("UI & Photo Feedback SFX (Mono, DecompressOnLoad)")]
        public AudioClip sfxUiClick;
        public AudioClip sfxPhotoShutter;

        [Header("Standalone Build Shader Anchors (Prevents Stripping of Runtime Shader.Find)")]
        public Material[] runtimeShaderAnchors;

        public bool HasValidMixerAndGroups =>
            mixer != null &&
            masterGroup != null &&
            bgmGroup != null &&
            sfxGroup != null &&
            ambienceGroup != null &&
            uiGroup != null;

        public int AssignedClipCount
        {
            get
            {
                int c = 0;
                if (bgmDayCozy != null) c++;
                if (bgmNightLullaby != null) c++;
                if (ambRainSoft != null) c++;
                if (ambWindPlayful != null) c++;
                if (sfxGrabChirp != null) c++;
                if (sfxLandBoing != null) c++;
                if (sfxDropAssign != null) c++;
                if (sfxBuildHammer != null) c++;
                if (sfxCoinChime != null) c++;
                if (sfxHeartPop != null) c++;
                if (sfxWakeupHorn != null) c++;
                if (sfxFireworkLaunch != null) c++;
                if (sfxFireworkBurst != null) c++;
                if (sfxStarFanfare != null) c++;
                if (sfxUiClick != null) c++;
                if (sfxPhotoShutter != null) c++;
                return c;
            }
        }
    }
}
