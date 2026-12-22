using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

namespace TuanTuanTown.UIAudioPolish
{
    /// <summary>
    /// Zero-dependency graphics preset applier for M8_UI_Audio_Polish (NO Unity.RenderPipelines.Universal.Runtime reference!).
    /// Pushes the 4-tier quality preset through QualitySettings and, when a URP pipeline asset is active,
    /// applies render scale / MSAA / shadows / SSAO via safe cached reflection, plus Bloom toggles on
    /// every non-UI scene camera (the stacked "UI Overlay Camera" is strictly never touched).
    /// </summary>
    public static class TownGraphicsSettingsApplier
    {
        public static TownGraphicsQualityTier LastAppliedTier { get; private set; } = TownGraphicsQualityTier.High;
        public static int LastAppliedMsaa { get; private set; } = 4;
        public static float LastAppliedShadowDistance { get; private set; } = 140f;
        public static float LastAppliedRenderScale { get; private set; } = 1f;
        public static bool LastAppliedSsao { get; private set; } = true;
        public static bool LastAppliedBloom { get; private set; } = true;
        public static bool LastAppliedVSync { get; private set; }

        // Clean cached reflection handles (resolved once per process against the live URP asset / camera data types).
        private static bool _reflectionCached;
        private static PropertyInfo _piRenderScale;
        private static PropertyInfo _piMsaaSampleCount;
        private static PropertyInfo _piShadowDistance;
        private static PropertyInfo _piShadowCascadeCount;
        private static FieldInfo _fiRendererDataList;
        private static FieldInfo _fiRendererFeatures;

        public static void ApplyCurrentSettings()
        {
            TownGraphicsQualityTier tier = TownAudioSettings.GraphicsQualityTier;
            bool ssao = TownAudioSettings.SsaoEnabled;
            bool bloom = TownAudioSettings.BloomEnabled;
            bool vsync = TownAudioSettings.VSyncEnabled;

            float renderScale;
            int msaa;
            float shadowDistance;
            int cascades;
            float lodBias;
            AnisotropicFiltering aniso;
            switch (tier)
            {
                case TownGraphicsQualityTier.Low:
                    renderScale = 0.85f; msaa = 1; shadowDistance = 55f; cascades = 2; lodBias = 0.75f;
                    aniso = AnisotropicFiltering.Disable;
                    break;
                case TownGraphicsQualityTier.Medium:
                    renderScale = 1.0f; msaa = 2; shadowDistance = 95f; cascades = 2; lodBias = 1.0f;
                    aniso = AnisotropicFiltering.Enable;
                    break;
                case TownGraphicsQualityTier.Ultra:
                    renderScale = 1.0f; msaa = 4; shadowDistance = 180f; cascades = 4; lodBias = 1.5f;
                    aniso = AnisotropicFiltering.ForceEnable;
                    break;
                case TownGraphicsQualityTier.High:
                default:
                    renderScale = 1.0f; msaa = 4; shadowDistance = 140f; cascades = 4; lodBias = 1.2f;
                    aniso = AnisotropicFiltering.Enable;
                    break;
            }

            TryQuietly(() => QualitySettings.lodBias = lodBias, "lodBias");
            TryQuietly(() => QualitySettings.anisotropicFiltering = aniso, "anisotropicFiltering");
            TryQuietly(() => QualitySettings.antiAliasing = msaa <= 1 ? 0 : msaa, "antiAliasing");

            if (vsync)
            {
                QualitySettings.vSyncCount = 1;
            }
            else
            {
                TownAudioSettings.ApplyTargetFrameRate(TownAudioSettings.TargetFrameRate);
            }

            ApplyRenderPipelineAsset(renderScale, msaa, shadowDistance, cascades, ssao);
            ApplyCameraPostProcessing(bloom);

            LastAppliedTier = tier;
            LastAppliedMsaa = msaa;
            LastAppliedShadowDistance = shadowDistance;
            LastAppliedRenderScale = renderScale;
            LastAppliedSsao = ssao;
            LastAppliedBloom = bloom;
            LastAppliedVSync = vsync;
        }

        private static void ApplyRenderPipelineAsset(float renderScale, int msaa, float shadowDistance, int cascades, bool ssao)
        {
            try
            {
                var asset = GraphicsSettings.currentRenderPipeline;
                if (asset == null) return;
                CachePipelineReflection(asset.GetType());

                TrySetMember(asset, _piRenderScale, renderScale, "renderScale");
                TrySetMember(asset, _piMsaaSampleCount, msaa, "msaaSampleCount");
                TrySetMember(asset, _piShadowDistance, shadowDistance, "shadowDistance");
                TrySetMember(asset, _piShadowCascadeCount, cascades, "shadowCascadeCount");

                var rendererDataList = _fiRendererDataList?.GetValue(asset) as Array;
                if (rendererDataList == null) return;
                foreach (var rendererData in rendererDataList)
                {
                    if (rendererData == null) continue;
                    var features = _fiRendererFeatures?.GetValue(rendererData) as IList;
                    if (features == null) continue;
                    foreach (var feature in features)
                    {
                        if (feature == null) continue;
                        if (feature.GetType().Name.IndexOf("ScreenSpaceAmbientOcclusion", StringComparison.Ordinal) < 0) continue;
                        MethodInfo setActive = feature.GetType().GetMethod("SetActive",
                            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                            null, new[] { typeof(bool) }, null);
                        if (setActive != null)
                        {
                            try { setActive.Invoke(feature, new object[] { ssao }); }
                            catch (Exception ex) { Debug.LogWarning($"[TownGraphics] SSAO SetActive failed: {ex.Message}"); }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TownGraphics] Render pipeline preset apply skipped: {ex.Message}");
            }
        }

        private static void ApplyCameraPostProcessing(bool bloom)
        {
            try
            {
                foreach (var cam in Camera.allCameras)
                {
                    if (cam == null) continue;
                    // STRICT RED LINE: never enable renderPostProcessing on the stacked UI Overlay Camera!
                    if (cam.name.IndexOf("UI Overlay", StringComparison.Ordinal) >= 0) continue;
                    foreach (var comp in cam.GetComponents<Component>())
                    {
                        if (comp == null || comp.GetType().Name != "UniversalAdditionalCameraData") continue;
                        Type type = comp.GetType();
                        PropertyInfo prop = type.GetProperty("renderPostProcessing",
                            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (prop != null && prop.CanWrite)
                        {
                            TrySetMember(comp, prop, bloom, "renderPostProcessing");
                            continue;
                        }
                        FieldInfo field = type.GetField("renderPostProcessing",
                            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (field != null) TrySetMember(comp, field, bloom, "renderPostProcessing");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TownGraphics] Camera post-processing apply skipped: {ex.Message}");
            }
        }

        private static void CachePipelineReflection(Type assetType)
        {
            if (_reflectionCached || assetType == null) return;
            _reflectionCached = true;
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            _piRenderScale = assetType.GetProperty("renderScale", all);
            _piMsaaSampleCount = assetType.GetProperty("msaaSampleCount", all);
            _piShadowDistance = assetType.GetProperty("shadowDistance", all);
            _piShadowCascadeCount = assetType.GetProperty("shadowCascadeCount", all);
            _fiRendererDataList = assetType.GetField("m_RendererDataList", all);
            _fiRendererFeatures = assetType.GetField("rendererFeatures", all);
        }

        private static void TrySetMember(object target, MemberInfo member, object value, string memberName)
        {
            if (target == null || member == null) return;
            try
            {
                if (member is PropertyInfo prop)
                {
                    if (!prop.CanWrite) return;
                    prop.SetValue(target, value);
                }
                else if (member is FieldInfo field)
                {
                    field.SetValue(target, value);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TownGraphics] Failed to set {memberName}: {ex.Message}");
            }
        }

        private static void TryQuietly(Action action, string what)
        {
            try { action(); }
            catch (Exception ex) { Debug.LogWarning($"[TownGraphics] QualitySettings.{what} apply skipped: {ex.Message}"); }
        }
    }
}