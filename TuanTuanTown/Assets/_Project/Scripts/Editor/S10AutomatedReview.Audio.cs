using System.Linq;
using System.Reflection;
using TuanTuanTown.Core;
using TuanTuanTown.UIAudioPolish;
using UnityEditor;
using UnityEngine;

namespace TuanTuanTown.Editor
{
    public static partial class S10AutomatedReview
    {
        // Run in an isolated edit-mode session with no active town.
        public static void VerifyAudioOnly()
        {
            Debug.Log(VerifyAudioSystemAndMixer());
            var bank = S7SandboxSetup.Asset<TownAudioBankSO>(S10AudioSetup.AudioBankAssetPath);
            Require(bank.TotalAssignedClipCount == 37, "Incomplete town audio bank");
            Require(bank.bgmDayPlaylist.Length == 4 && bank.bgmNightPlaylist.Length == 3 &&
                    bank.bgmDayPlaylist[0].name == "bgm_day_strawberry" &&
                    bank.bgmNightPlaylist[0].name == "bgm_night_moonwheel", "Playlist order");
            foreach (var clip in bank.bgmDayPlaylist.Concat(bank.bgmNightPlaylist))
                Require(clip.channels == 2 && clip.loadType == AudioClipLoadType.Streaming, clip.name);
            foreach (var clip in new[] { bank.sfxCoinChime, bank.sfxCoinChime2, bank.sfxHeartPop })
            {
                var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
                Require(importer.defaultSampleSettings.compressionFormat == AudioCompressionFormat.PCM &&
                    clip.channels == 1 && clip.loadType == AudioClipLoadType.DecompressOnLoad, clip.name);
            }

            var root = new GameObject("AudioReview");
            try
            {
                var ctrl = root.AddComponent<TownAudioController>();
                ctrl.SetAudioBank(bank);
                ctrl.EnsureInitialized();
                ctrl.SetNightModeImmediate(false);
                ctrl.SetWeatherImmediate(WorldWeatherType.Sunny);

                // SendMessage on a non-ExecuteAlways behaviour asserts in edit mode.
                var lateUpdate = typeof(TownAudioController).GetMethod("LateUpdate",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                void Sales()
                {
                    for (int i = 0; i < 100; ++i)
                    {
                        EventBus.Publish(new ResourceChangedEvent(TownResourceType.HappyHeart, 0, 2, 2, 20, "sale"));
                        EventBus.Publish(new StoreSaleCompletedEvent(root, "shop", TownResourceType.Bread, 1, 5, 2));
                    }
                    lateUpdate.Invoke(ctrl, null);
                }
                Sales();
                Require(ctrl.TotalSfxPlayedCount == 1 && ctrl.LastPlayedSfxClip == bank.sfxCoinChime, "Stacked rewards");
                Sales();
                Require(ctrl.TotalSfxPlayedCount == 1, "Sale cooldown");
                EventBus.Publish(new CaravanOrderFulfilledEvent("id", "order", 10, 5));
                Sales();
                Require(ctrl.TotalSfxPlayedCount == 2 && ctrl.LastPlayedSfxClip == bank.sfxCoinChime2, "Delivery priority");

                var bird = root.transform.Find("Ambience_DayBirds").GetComponent<AudioSource>();
                Require(!bird.loop, "Bird loop");
                void Quiet()
                {
                    bird.clip = null;
                    for (int i = 0; i < 500; ++i) ctrl.StepAudio(.25f);
                    Require(bird.clip == null, "Unexpected bird in menu, weather, pause or night");
                }
                ctrl.SetMainMenuThemeActive(true);
                Quiet();
                ctrl.SetMainMenuThemeActive(false);
                ctrl.SetNightModeImmediate(true);
                Quiet();
                ctrl.SetNightModeImmediate(false);
                ctrl.SetWeatherImmediate(WorldWeatherType.SunShower);
                Quiet();
                ctrl.SetWeatherImmediate(WorldWeatherType.PlayfulWind);
                Quiet();
                ctrl.SetWeatherImmediate(WorldWeatherType.Sunny);
                ctrl.SetPausedDucking(true);
                Quiet();
                ctrl.SetPausedDucking(false);
                int count = 0;
                float last = 0f;
                AudioClip previous = null;
                for (int i = 1; i <= 2400; ++i)
                {
                    ctrl.StepAudio(.25f);
                    if (bird.clip == null) continue;
                    float gap = i * .25f - last;
                    Require(gap >= (count == 0 ? 18f : 48f) && gap <= (count == 0 ? 36.25f : 95.25f)
                            && bird.clip != previous && bird.clip.length < 2.1f, "Bird timing or repetition");
                    last = i * .25f;
                    previous = bird.clip;
                    bird.clip = null;
                    count++;
                }
                Require(count >= 6 && count <= 13, "Bird count");
                Debug.Log($"[AudioReview] PASS: rewards, delivery, menu, weather, pause, night, {count} calls in 600 sunny seconds");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
