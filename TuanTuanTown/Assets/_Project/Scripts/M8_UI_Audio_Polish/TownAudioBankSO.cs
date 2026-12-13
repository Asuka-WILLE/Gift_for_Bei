using UnityEngine;
using UnityEngine.Audio;

namespace TuanTuanTown.UIAudioPolish
{
    /// <summary>
    /// Direct ScriptableObject catalog for the AudioMixer, 5 mixer groups and town recordings.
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
        public AudioClip bgmMainMenu;
        public AudioClip[] bgmDayPlaylist;
        public AudioClip[] bgmNightPlaylist;

        [Header("Weather & Living Nature Ambience Loops (Stereo, CompressedInMemory)")]
        public AudioClip ambRainSoft;
        public AudioClip ambWindPlayful;
        public AudioClip ambDayBirds;
        public AudioClip ambDayBirds2;
        public AudioClip ambDayBirds3;
        public AudioClip ambNightCrickets;

        [Header("Q-Bounce Gameplay SFX (Mono, DecompressOnLoad)")]
        public AudioClip sfxGrabChirp;
        public AudioClip sfxGrabChirp2;
        public AudioClip sfxLandBoing;
        public AudioClip sfxLandBoing2;
        public AudioClip sfxDropAssign;
        public AudioClip sfxBuildHammer;
        public AudioClip sfxBuildHammer2;
        public AudioClip sfxRoadPlace;
        public AudioClip sfxBuildComplete;
        public AudioClip sfxCoinChime;
        public AudioClip sfxCoinChime2;
        public AudioClip sfxHeartPop;
        public AudioClip sfxWakeupHorn;
        public AudioClip sfxFireworkLaunch;
        public AudioClip sfxFireworkBurst;
        public AudioClip sfxFireworkBurst2;
        public AudioClip sfxStarFanfare;
        public AudioClip sfxAchievementChime;

        [Header("UI & Photo Feedback SFX (Mono, DecompressOnLoad)")]
        public AudioClip sfxUiClick;
        public AudioClip sfxUiClick2;
        public AudioClip sfxUiOpen;
        public AudioClip sfxUiClose;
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

        public int TotalAssignedClipCount
        {
            get
            {
                int c = AssignedClipCount;
                if (bgmMainMenu != null) c++;
                if (bgmDayPlaylist != null)
                {
                    for (int i = 0; i < bgmDayPlaylist.Length; i++)
                        if (bgmDayPlaylist[i] != null && bgmDayPlaylist[i] != bgmDayCozy) c++;
                }
                if (bgmNightPlaylist != null)
                {
                    for (int i = 0; i < bgmNightPlaylist.Length; i++)
                        if (bgmNightPlaylist[i] != null && bgmNightPlaylist[i] != bgmNightLullaby) c++;
                }
                if (ambDayBirds != null) c++;
                if (ambDayBirds2 != null) c++;
                if (ambDayBirds3 != null) c++;
                if (ambNightCrickets != null) c++;
                if (sfxGrabChirp2 != null) c++;
                if (sfxLandBoing2 != null) c++;
                if (sfxBuildHammer2 != null) c++;
                if (sfxRoadPlace != null) c++;
                if (sfxBuildComplete != null) c++;
                if (sfxCoinChime2 != null) c++;
                if (sfxFireworkBurst2 != null) c++;
                if (sfxAchievementChime != null) c++;
                if (sfxUiClick2 != null) c++;
                if (sfxUiOpen != null) c++;
                if (sfxUiClose != null) c++;
                return c;
            }
        }
    }
}
