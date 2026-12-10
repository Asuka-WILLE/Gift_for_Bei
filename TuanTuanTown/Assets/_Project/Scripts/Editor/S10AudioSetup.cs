using System;
using System.IO;
using System.Linq;
using System.Reflection;
using TuanTuanTown.UIAudioPolish;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using Object = UnityEngine.Object;

namespace TuanTuanTown.Editor
{
    /// <summary>
    /// S10 Audio Asset &amp; AudioMixer Setup Tool:
    /// 1. Configures all 16 WAV audio clips following Unity's optimize-audio rules
    ///    (BGM: Stereo Streaming Vorbis; Ambience: Stereo CompressedInMemory Vorbis LoadInBackground;
    ///     SFX/UI: Mono DecompressOnLoad ADPCM/PCM PreloadAudioData).
    /// 2. Creates genuine Unity AudioMixer at Assets/_Project/Audio/TownAudioMixer.mixer with
    ///    Master -> BGM / SFX / Ambience / UI groups, exposed volume parameters (MasterVol, BGMVol,
    ///    SFXVol, AmbienceVol, UIVol), and Auto Mixer Suspend enabled.
    /// 3. Builds Assets/_Project/ScriptableObjects/TownAudioBank_S10.asset with direct asset references.
    /// </summary>
    public static class S10AudioSetup
    {
        public const string AudioRoot = "Assets/_Project/Audio";
        public const string MixerAssetPath = "Assets/_Project/Audio/TownAudioMixer.mixer";
        public const string AudioBankAssetPath = "Assets/_Project/ScriptableObjects/TownAudioBank_S10.asset";

        private static readonly (string groupName, string exposedParam)[] ChildGroups =
        {
            ("BGM", TownAudioSettings.ParamBgm),
            ("SFX", TownAudioSettings.ParamSfx),
            ("Ambience", TownAudioSettings.ParamAmbience),
            ("UI", TownAudioSettings.ParamUi)
        };

        [MenuItem("TuanTuanTown/S10/1. Setup AudioMixer & Optimize Audio Clips", false, 120)]
        public static void SetupAudioAssets()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            int optimized = OptimizeAllAudioClips();
            AudioMixer mixer = EnsureAudioMixerAsset();
            TownAudioBankSO bank = BuildAudioBank(mixer);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            VerifyMixerPublicApi(mixer);
            Debug.Log($"[S10AudioSetup] Optimized {optimized} clips, verified AudioMixer ({mixer.name}) & wired TownAudioBank_S10 ({bank.AssignedClipCount}/16 core, {bank.TotalAssignedClipCount} total studio clips).");
        }

        public static void SetupAudioAssetsFromBatchMode() => SetupAudioAssets();

        private static int OptimizeAllAudioClips()
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot });
            int count = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;

                bool isBgm = path.Contains("/BGM/");
                bool isAmb = path.Contains("/Ambience/");
                bool isUiClick = path.IndexOf("sfx_ui_click", StringComparison.OrdinalIgnoreCase) >= 0;

                var sample = importer.defaultSampleSettings;
                sample.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;

                if (isBgm)
                {
                    importer.forceToMono = false;
                    importer.loadInBackground = false; // Streaming already loads in background
                    sample.preloadAudioData = false;
                    sample.loadType = AudioClipLoadType.Streaming;
                    sample.compressionFormat = AudioCompressionFormat.Vorbis;
                    sample.quality = 0.78f;
                }
                else if (isAmb)
                {
                    importer.forceToMono = false;
                    importer.loadInBackground = true;
                    sample.preloadAudioData = true;
                    sample.loadType = AudioClipLoadType.CompressedInMemory;
                    sample.compressionFormat = AudioCompressionFormat.Vorbis;
                    sample.quality = 0.72f;
                }
                else
                {
                    // Short SFX & UI clips: forceToMono + DecompressOnLoad for instant zero-stall playback
                    importer.forceToMono = true;
                    importer.loadInBackground = false;
                    sample.preloadAudioData = true;
                    sample.loadType = AudioClipLoadType.DecompressOnLoad;
                    sample.compressionFormat = isUiClick ? AudioCompressionFormat.PCM : AudioCompressionFormat.ADPCM;
                    sample.quality = 0.85f;
                }

                importer.defaultSampleSettings = sample;
                importer.SaveAndReimport();
                count++;
            }
            return count;
        }

        private static AudioMixer EnsureAudioMixerAsset()
        {
            var existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerAssetPath);
            if (existing != null && IsMixerComplete(existing))
            {
                EnableAutoSuspend(existing);
                return existing;
            }

            if (existing != null)
            {
                AssetDatabase.DeleteAsset(MixerAssetPath);
            }

            Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "_Project", "Audio")));

            Assembly editorAsm = typeof(UnityEditor.Editor).Assembly;
            Type mixerCtrlType = editorAsm.GetType("UnityEditor.Audio.AudioMixerController");
            Type groupCtrlType = editorAsm.GetType("UnityEditor.Audio.AudioMixerGroupController");
            Type exposedParamType = editorAsm.GetType("UnityEditor.Audio.ExposedAudioParameter");
            if (mixerCtrlType == null || groupCtrlType == null || exposedParamType == null)
                throw new InvalidOperationException("无法定位 UnityEditor.Audio.AudioMixerController 内部类型。");

            MethodInfo createMethod = mixerCtrlType.GetMethod("CreateMixerControllerAtPath", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (createMethod == null)
                throw new InvalidOperationException("找不到 AudioMixerController.CreateMixerControllerAtPath。");

            object controller = createMethod.Invoke(null, new object[] { MixerAssetPath });
            if (!(controller is AudioMixer mixer))
                throw new InvalidOperationException("创建 TownAudioMixer.mixer 失败。");

            PropertyInfo masterGroupProp = mixerCtrlType.GetProperty("masterGroup", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            object masterGroup = masterGroupProp?.GetValue(controller);
            if (masterGroup == null)
                throw new InvalidOperationException("TownAudioMixer 缺少 Master 组。");

            MethodInfo createNewGroup = mixerCtrlType.GetMethod("CreateNewGroup", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            MethodInfo addChildToParent = mixerCtrlType.GetMethod("AddChildToParent", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

            ExposeGroupVolume(controller, mixerCtrlType, masterGroup, groupCtrlType, exposedParamType, TownAudioSettings.ParamMaster);

            foreach (var (groupName, exposedParam) in ChildGroups)
            {
                object child = createNewGroup.Invoke(controller, new object[] { groupName, false });
                addChildToParent.Invoke(controller, new object[] { child, masterGroup });
                ExposeGroupVolume(controller, mixerCtrlType, child, groupCtrlType, exposedParamType, exposedParam);
            }

            EnableAutoSuspend(mixer);
            EditorUtility.SetDirty(mixer);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(MixerAssetPath, ImportAssetOptions.ForceSynchronousImport);

            AudioMixer reloaded = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerAssetPath);
            if (reloaded == null) throw new InvalidOperationException("重新加载 TownAudioMixer.mixer 失败。");
            return reloaded;
        }

        private static void ExposeGroupVolume(
            object controller,
            Type mixerCtrlType,
            object groupObj,
            Type groupCtrlType,
            Type exposedParamType,
            string paramName)
        {
            MethodInfo getGuidForVol = groupCtrlType.GetMethod("GetGUIDForVolume", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (getGuidForVol == null) throw new InvalidOperationException("找不到 AudioMixerGroupController.GetGUIDForVolume。");
            object guidObj = getGuidForVol.Invoke(groupObj, null);

            // Unity 2022.3: controller.exposedParameters array (ExposedAudioParameter[] { GUID guid; string name; })
            PropertyInfo exposedProp = mixerCtrlType.GetProperty("exposedParameters", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (exposedProp == null) throw new InvalidOperationException("找不到 AudioMixerController.exposedParameters。");

            Array current = (Array)exposedProp.GetValue(controller);
            int oldLen = current != null ? current.Length : 0;
            Array next = Array.CreateInstance(exposedParamType, oldLen + 1);
            if (oldLen > 0) Array.Copy(current, next, oldLen);

            object entry = Activator.CreateInstance(exposedParamType);
            FieldInfo guidField = exposedParamType.GetField("guid", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            FieldInfo nameField = exposedParamType.GetField("name", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            guidField.SetValue(entry, guidObj);
            nameField.SetValue(entry, paramName);
            next.SetValue(entry, oldLen);
            exposedProp.SetValue(controller, next);
        }

        private static void EnableAutoSuspend(AudioMixer mixer)
        {
            var so = new SerializedObject(mixer);
            var suspend = so.FindProperty("m_EnableSuspend");
            if (suspend != null) suspend.boolValue = true;
            var threshold = so.FindProperty("m_SuspendThreshold");
            if (threshold != null) threshold.floatValue = -80f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(mixer);
        }

        private static bool IsMixerComplete(AudioMixer mixer)
        {
            if (mixer == null) return false;
            var groups = mixer.FindMatchingGroups(string.Empty);
            if (groups == null || groups.Length < 5) return false;
            string[] neededGroups = { "Master", "BGM", "SFX", "Ambience", "UI" };
            foreach (string g in neededGroups)
            {
                if (!groups.Any(x => x != null && x.name == g)) return false;
            }
            string[] neededParams =
            {
                TownAudioSettings.ParamMaster,
                TownAudioSettings.ParamBgm,
                TownAudioSettings.ParamSfx,
                TownAudioSettings.ParamAmbience,
                TownAudioSettings.ParamUi
            };
            foreach (string p in neededParams)
            {
                if (!mixer.GetFloat(p, out _)) return false;
            }
            return true;
        }

        private static void VerifyMixerPublicApi(AudioMixer mixer)
        {
            if (!IsMixerComplete(mixer))
            {
                throw new InvalidOperationException("TownAudioMixer 未通过公共 API 分组或暴露参数校验 (Master/BGM/SFX/Ambience/UI + 5 Vol params)。");
            }
        }

        private static TownAudioBankSO BuildAudioBank(AudioMixer mixer)
        {
            var bank = AssetDatabase.LoadAssetAtPath<TownAudioBankSO>(AudioBankAssetPath);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<TownAudioBankSO>();
                AssetDatabase.CreateAsset(bank, AudioBankAssetPath);
            }

            bank.mixer = mixer;
            bank.masterGroup = FindGroup(mixer, "Master");
            bank.bgmGroup = FindGroup(mixer, "BGM");
            bank.sfxGroup = FindGroup(mixer, "SFX");
            bank.ambienceGroup = FindGroup(mixer, "Ambience");
            bank.uiGroup = FindGroup(mixer, "UI");

            bank.bgmDayCozy = LoadClip("BGM/bgm_day_cozy.wav");
            bank.bgmNightLullaby = LoadClip("BGM/bgm_night_lullaby.wav");
            bank.bgmMainMenu = TryLoadClip("BGM/bgm_main_menu.wav") ?? bank.bgmDayCozy;
            var dayList = new System.Collections.Generic.List<AudioClip> { bank.bgmDayCozy };
            var daySunny = TryLoadClip("BGM/bgm_day_sunny.wav");
            if (daySunny != null) dayList.Add(daySunny);
            var dayTown = TryLoadClip("BGM/bgm_day_town.wav");
            if (dayTown != null) dayList.Add(dayTown);
            bank.bgmDayPlaylist = dayList.ToArray();
            var nightDream = TryLoadClip("BGM/bgm_night_dream.wav");
            bank.bgmNightPlaylist = nightDream != null ? new[] { bank.bgmNightLullaby, nightDream } : new[] { bank.bgmNightLullaby };

            bank.ambRainSoft = LoadClip("Ambience/amb_rain_soft.wav");
            bank.ambWindPlayful = LoadClip("Ambience/amb_wind_playful.wav");
            bank.ambDayBirds = TryLoadClip("Ambience/amb_day_birds.wav");
            bank.ambNightCrickets = TryLoadClip("Ambience/amb_night_crickets.wav");

            bank.sfxGrabChirp = LoadClip("SFX/sfx_grab_chirp.wav");
            bank.sfxGrabChirp2 = TryLoadClip("SFX/sfx_grab_chirp_2.wav");
            bank.sfxLandBoing = LoadClip("SFX/sfx_land_boing.wav");
            bank.sfxLandBoing2 = TryLoadClip("SFX/sfx_land_boing_2.wav");
            bank.sfxDropAssign = LoadClip("SFX/sfx_drop_assign.wav");
            bank.sfxBuildHammer = LoadClip("SFX/sfx_build_hammer.wav");
            bank.sfxBuildHammer2 = TryLoadClip("SFX/sfx_build_hammer_2.wav");
            bank.sfxRoadPlace = TryLoadClip("SFX/sfx_road_place.wav");
            bank.sfxBuildComplete = TryLoadClip("SFX/sfx_build_complete.wav");
            bank.sfxCoinChime = LoadClip("SFX/sfx_coin_chime.wav");
            bank.sfxCoinChime2 = TryLoadClip("SFX/sfx_coin_chime_2.wav");
            bank.sfxHeartPop = LoadClip("SFX/sfx_heart_pop.wav");
            bank.sfxWakeupHorn = LoadClip("SFX/sfx_wakeup_horn.wav");
            bank.sfxFireworkLaunch = LoadClip("SFX/sfx_firework_launch.wav");
            bank.sfxFireworkBurst = LoadClip("SFX/sfx_firework_burst.wav");
            bank.sfxFireworkBurst2 = TryLoadClip("SFX/sfx_firework_burst_2.wav");
            bank.sfxStarFanfare = LoadClip("SFX/sfx_star_fanfare.wav");
            bank.sfxAchievementChime = TryLoadClip("SFX/sfx_achievement_chime.wav");
            bank.sfxUiClick = LoadClip("SFX/sfx_ui_click.wav");
            bank.sfxUiClick2 = TryLoadClip("SFX/sfx_ui_click_2.wav");
            bank.sfxUiOpen = TryLoadClip("SFX/sfx_ui_open.wav");
            bank.sfxUiClose = TryLoadClip("SFX/sfx_ui_close.wav");
            bank.sfxPhotoShutter = LoadClip("SFX/sfx_photo_shutter.wav");

            if (!bank.HasValidMixerAndGroups || bank.AssignedClipCount != 16)
            {
                throw new InvalidOperationException($"TownAudioBank_S10 绑定不完整 (mixerValid={bank.HasValidMixerAndGroups}, clips={bank.AssignedClipCount}/16)。");
            }

            EditorUtility.SetDirty(bank);
            return bank;
        }

        private static AudioMixerGroup FindGroup(AudioMixer mixer, string name)
        {
            var matches = mixer.FindMatchingGroups(name);
            if (matches == null || matches.Length == 0)
                throw new InvalidOperationException($"在 AudioMixer 中未找到分组：{name}");
            return matches.FirstOrDefault(g => g != null && g.name == name) ?? matches[0];
        }

        private static AudioClip LoadClip(string relPath)
        {
            string full = $"{AudioRoot}/{relPath}";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(full);
            if (clip == null) throw new InvalidOperationException($"缺少音频资产：{full}");
            return clip;
        }

        private static AudioClip TryLoadClip(string relPath)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioRoot}/{relPath}");
        }
    }
}
