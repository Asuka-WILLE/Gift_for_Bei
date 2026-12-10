using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using TuanTuanTown.UIAudioPolish;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace TuanTuanTown.Editor
{
    public static class CozyUiFontSetup
    {
        private const string FontDir = "Assets/_Project/Art/UI/Fonts/";
        private const string IconSetPath = "Assets/_Project/ScriptableObjects/CozyUiIconSet.asset";
        private const string EssentialPackage = "Package Resources/TMP Essential Resources.unitypackage";
        private const string SeedCharacters = "团团镇游戏设置暂停音频画面图鉴成就新手引导下一步拍照继续游玩返回退出 " +
                                              "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz%/·×‹›★→";

        [MenuItem("TuanTuanTown/Art/Bake Cozy Rounded TMP Font", false, 33)]
        public static void BakeCozyFont()
        {
            Font regular = LoadRequired<Font>(FontDir + "HarmonyOS_Sans_SC_Regular.ttf");
            Font bold = LoadRequired<Font>(FontDir + "HarmonyOS_Sans_SC_Bold.ttf");
            CozyUiIconSetSO iconSet = LoadRequired<CozyUiIconSetSO>(IconSetPath);
            EnsureTmpEssentials();

            TMP_FontAsset regularSdf = BakeFont(regular, "CozyRoundedSC_Regular_SDF");
            TMP_FontAsset boldSdf = BakeFont(bold, "CozyRoundedSC_Bold_SDF");
            var fallback = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            AddFallback(regularSdf, fallback);
            AddFallback(boldSdf, fallback);
            iconSet.overrideFont = regular;
            iconSet.overrideSdfFont = regularSdf;
            iconSet.overrideBoldSdfFont = boldSdf;
            EditorUtility.SetDirty(iconSet);
            AssetDatabase.SaveAssets();
            Debug.Log("[CozyUiFontSetup] Baked and bound HarmonyOS Sans SC Regular and Bold.", iconSet);
        }

        public static void BakeFromBatchMode() => BakeCozyFont();

        private static void AddFallback(TMP_FontAsset font, TMP_FontAsset fallback)
        {
            if (fallback == null) return;
            var fallbacks = font.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
            if (fallbacks.Contains(fallback)) return;
            fallbacks.Add(fallback);
            EditorUtility.SetDirty(font);
        }

        private static void EnsureTmpEssentials()
        {
            if (Resources.Load<TMP_Settings>("TMP Settings") != null) return;

            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TMP_Settings).Assembly);
            string archive = package == null ? null : Path.Combine(package.resolvedPath, EssentialPackage);
            if (!File.Exists(archive)) throw new FileNotFoundException("TMP Essentials package was not found.", archive);

            // The TMP importer queues AssetDatabase.ImportPackage. Batch mode with -quit needs a synchronous import.
            MethodInfo importNow = typeof(AssetDatabase).GetMethod("ImportPackageImmediately",
                BindingFlags.Static | BindingFlags.NonPublic, null, new[] { typeof(string) }, null);
            if (importNow == null || importNow.ReturnType != typeof(bool) || !(bool)importNow.Invoke(null, new object[] { archive }))
                throw new InvalidOperationException("Unable to import TMP Essentials synchronously in this editor.");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            if (Resources.Load<TMP_Settings>("TMP Settings") == null)
                throw new InvalidOperationException("TMP Essentials import did not provide Resources/TMP Settings.");
        }

        private static TMP_FontAsset BakeFont(Font font, string name)
        {
            string path = FontDir + name + ".asset";
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null && existing.sourceFontFile == font && existing.faceInfo.pointSize == 44 &&
                existing.atlasPadding == 5 && existing.atlasRenderMode == GlyphRenderMode.SDFAA &&
                existing.atlasWidth == 2048 && existing.atlasHeight == 2048 &&
                existing.atlasPopulationMode == AtlasPopulationMode.Dynamic && existing.isMultiAtlasTexturesEnabled &&
                existing.material != null && existing.atlasTexture != null && AssetDatabase.IsSubAsset(existing.atlasTexture))
                return existing;

            TMP_FontAsset baked = TMP_FontAsset.CreateFontAsset(font, 44, 5, GlyphRenderMode.SDFAA, 2048, 2048,
                AtlasPopulationMode.Dynamic, true);
            if (baked == null) throw new InvalidOperationException($"Unable to create the SDF font from {font.name}.");

            baked.name = name;
            baked.TryAddCharacters(SeedCharacters, out _, includeFontFeatures: true);
            baked.atlasTexture.name = name + " Atlas";
            baked.material.name = name + " Material";

            if (existing == null)
            {
                AssetDatabase.CreateAsset(baked, path);
                existing = baked;
                AssetDatabase.AddObjectToAsset(baked.atlasTexture, existing);
                AssetDatabase.AddObjectToAsset(baked.material, existing);
            }
            else
            {
                // Preserve the main asset GUID for scenes and icon sets that already reference it.
                Material previousMaterial = existing.material;
                Texture2D[] previousAtlases = existing.atlasTextures;
                AssetDatabase.AddObjectToAsset(baked.atlasTexture, existing);
                AssetDatabase.AddObjectToAsset(baked.material, existing);
                EditorUtility.CopySerialized(baked, existing);
                existing.ReadFontAssetDefinition();
                UnityEngine.Object.DestroyImmediate(baked);

                if (AssetDatabase.GetAssetPath(previousMaterial) == path) UnityEngine.Object.DestroyImmediate(previousMaterial, true);
                foreach (Texture2D atlas in previousAtlases)
                {
                    if (AssetDatabase.GetAssetPath(atlas) == path) UnityEngine.Object.DestroyImmediate(atlas, true);
                }
            }

            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static T LoadRequired<T>(string path) where T : UnityEngine.Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new FileNotFoundException($"Missing {typeof(T).Name} asset.", path);
            return asset;
        }
    }
}
