using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace TuanTuanTown.Editor
{
    /// <summary>
    /// S10 Standalone Windows 64-bit Release Build Pipeline:
    /// * Guarantees zero pink screens in standalone .exe by registering all 11 custom TuanTuanTown shaders
    ///   and all runtime Shader.Find(...) shaders into GraphicsSettings.m_AlwaysIncludedShaders.
    /// * Explicitly builds only [MainMenu.unity, Town_Release.unity] into Builds/Daidaimengmeng_Win64/呆呆萌萌团团镇.exe
    ///   so double-clicking the .exe launches directly into the live 3D MainMenu while keeping EditorBuildSettings S1~S9 intact.
    /// </summary>
    public static class S10BuildPipeline
    {
        /// <summary>当前正式发布版本号（SemVer 2.0.0），与 ProjectSettings.bundleVersion、CHANGELOG.md 与 Git Tag v{X.Y.Z} 四处同步。</summary>
        public const string ReleaseVersion = "2.0.0";

        public static readonly string[] RequiredRuntimeShaders =
        {
            "TuanTuanTown/SoftToonLit",
            "TuanTuanTown/SoftToonGlow",
            "TuanTuanTown/FaceDecal",
            "TuanTuanTown/StylizedGround",
            "TuanTuanTown/MeadowGridS4",
            "TuanTuanTown/MeadowFoliageInstanced",
            "TuanTuanTown/GridPreviewOverlay",
            "TuanTuanTown/DropRing",
            "TuanTuanTown/SpeechBubble",
            "TuanTuanTown/MoodIcon",
            "TuanTuanTown/DynamicText",
            "TuanTuanTown/CozySkyDome",
            "TuanTuanTown/CozyLandscape",
            "TuanTuanTown/CozyWater",
            "TuanTuanTown/CozyWaterfall",
            "TuanTuanTown/CozyVistaLit",
            "TuanTuanTown/CutawayShell",
            "Sprites/Default",
            "UI/Default",
            "Unlit/Color"
        };

        private static readonly string[] ForbiddenShadersInAlwaysIncluded =
        {
            "Universal Render Pipeline/Lit",
            "Universal Render Pipeline/Unlit",
            "Universal Render Pipeline/Particles/Unlit",
            "GUI/Text Shader"
        };

        public const string UrpVariantCollectionPath = "Assets/_Project/Settings/TuanTuanTown_URP_Variants.shadervariants";

        public static string ReleaseOutputDirectory =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", Environment.GetEnvironmentVariable("TT_WONDER_TAB") == "1" ? "WonderTab_Win64" :
                Environment.GetEnvironmentVariable("TT_RESERVE_BUILD") == "1" ? "Blueprint_Win64" :
                Environment.GetEnvironmentVariable("TT_LIFE_BUILD") == "1" ? "Life_Win64" :
                Environment.GetEnvironmentVariable("TT_MARKET_BUILD") == "1" ? "Market_Win64" :
                Environment.GetEnvironmentVariable("TT_TEMPLATE_BUILD") == "1" ? "Templates_Win64" :
                Environment.GetEnvironmentVariable("TT_FESTIVAL_BUILD") == "1" ? "Festival_Win64" : "Daidaimengmeng_Win64"));

        public const string GameTitle = "呆呆萌萌团团镇";
        public static string ReleaseExePath => Path.Combine(ReleaseOutputDirectory, GameTitle + ".exe");

        public const string AnchorUnlitMatPath = "Assets/_Project/Settings/M_RuntimeShaderAnchor_Unlit.mat";
        public const string AnchorUnlitOpaqueMatPath = "Assets/_Project/Settings/M_RuntimeShaderAnchor_UnlitOpaque.mat";
        public const string AnchorUnlitAlphaMatPath = "Assets/_Project/Settings/M_RuntimeShaderAnchor_UnlitAlpha.mat";
        public const string AnchorUnlitAdditiveMatPath = "Assets/_Project/Settings/M_RuntimeShaderAnchor_UnlitAdditive.mat";
        public const string AnchorLitMatPath = "Assets/_Project/Settings/M_RuntimeShaderAnchor_Lit.mat";
        public const string SplashLogoPath = "Assets/_Project/Art/UI/SplashLogo_TuanTuanTown.png";
        public const string SplashBgPath = "Assets/_Project/Art/UI/SplashBg_CreamJournal.png";

        [MenuItem("TuanTuanTown/S10/3. Ensure AlwaysIncluded Shaders", false, 122)]
        public static int EnsureAlwaysIncludedShaders()
        {
            var graphicsSettings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset").FirstOrDefault();
            if (graphicsSettings == null)
                throw new InvalidOperationException("无法读取 ProjectSettings/GraphicsSettings.asset。");

            var so = new SerializedObject(graphicsSettings);
            var prop = so.FindProperty("m_AlwaysIncludedShaders");
            if (prop == null)
                throw new InvalidOperationException("GraphicsSettings 缺少 m_AlwaysIncludedShaders 属性。");

            // Remove URP mega uber-shaders from AlwaysIncludedShaders (millions of variants!) — they are anchored via 2 lightweight materials instead.
            for (int i = prop.arraySize - 1; i >= 0; i--)
            {
                var sh = prop.GetArrayElementAtIndex(i).objectReferenceValue as Shader;
                if (sh != null && ForbiddenShadersInAlwaysIncluded.Contains(sh.name))
                {
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = null;
                    prop.DeleteArrayElementAtIndex(i);
                }
            }

            // Clean any ShaderVariantCollection that could pull in full URP Lit variant space
            var preloaded = so.FindProperty("m_PreloadedShaders");
            if (preloaded != null)
            {
                for (int i = preloaded.arraySize - 1; i >= 0; i--)
                {
                    var obj = preloaded.GetArrayElementAtIndex(i).objectReferenceValue;
                    if (obj == null || AssetDatabase.GetAssetPath(obj) == UrpVariantCollectionPath)
                    {
                        preloaded.GetArrayElementAtIndex(i).objectReferenceValue = null;
                        preloaded.DeleteArrayElementAtIndex(i);
                    }
                }
            }
            if (AssetDatabase.LoadAssetAtPath<ShaderVariantCollection>(UrpVariantCollectionPath) != null)
            {
                AssetDatabase.DeleteAsset(UrpVariantCollectionPath);
            }

            var existingNames = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < prop.arraySize; i++)
            {
                var sh = prop.GetArrayElementAtIndex(i).objectReferenceValue as Shader;
                if (sh != null) existingNames.Add(sh.name);
            }

            int added = 0;
            foreach (string shaderName in RequiredRuntimeShaders)
            {
                if (existingNames.Contains(shaderName)) continue;
                Shader shader = Shader.Find(shaderName);
                if (shader == null)
                    throw new InvalidOperationException($"Standalone Build 必需着色器缺失：{shaderName}");

                int idx = prop.arraySize;
                prop.InsertArrayElementAtIndex(idx);
                prop.GetArrayElementAtIndex(idx).objectReferenceValue = shader;
                existingNames.Add(shaderName);
                added++;
            }

            so.ApplyModifiedPropertiesWithoutUndo();

            // Anchor URP/Unlit Opaque + Alpha + Additive variants via 3 concrete minimal materials on TownAudioBank_S10!
            AnchorUrpShadersOnAudioBank();
            AssetDatabase.SaveAssets();
            Debug.Log($"[S10Build] AlwaysIncludedShaders verified: {existingNames.Count} lightweight shaders (+{added} added) + 3 URP/Unlit variant anchor materials (Opaque/Alpha/Additive).");
            return existingNames.Count;
        }

        private static void AnchorUrpShadersOnAudioBank()
        {
            const string unlitShader = "Universal Render Pipeline/Unlit";
            // Clean up legacy single/lit anchor assets
            if (AssetDatabase.LoadAssetAtPath<Material>(AnchorLitMatPath) != null)
                AssetDatabase.DeleteAsset(AnchorLitMatPath);
            if (AssetDatabase.LoadAssetAtPath<Material>(AnchorUnlitMatPath) != null)
                AssetDatabase.DeleteAsset(AnchorUnlitMatPath);

            // 1. Opaque URP/Unlit (instanced)
            Material opaqueMat = EnsureMaterial(AnchorUnlitOpaqueMatPath, unlitShader);
            opaqueMat.SetFloat("_Surface", 0f);
            opaqueMat.SetFloat("_Blend", 0f);
            opaqueMat.SetFloat("_SrcBlend", (float)BlendMode.One);
            opaqueMat.SetFloat("_DstBlend", (float)BlendMode.Zero);
            opaqueMat.SetFloat("_ZWrite", 1f);
            opaqueMat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            opaqueMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            opaqueMat.renderQueue = (int)RenderQueue.Geometry;
            opaqueMat.enableInstancing = true;
            EditorUtility.SetDirty(opaqueMat);

            // 2. Transparent Alpha-Blend URP/Unlit (rain streaks, wind ribbons, rainbow arc, soft glow)
            Material alphaMat = EnsureMaterial(AnchorUnlitAlphaMatPath, unlitShader);
            alphaMat.SetFloat("_Surface", 1f);
            alphaMat.SetFloat("_Blend", 0f);
            alphaMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            alphaMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            alphaMat.SetFloat("_ZWrite", 0f);
            alphaMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            alphaMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            alphaMat.renderQueue = (int)RenderQueue.Transparent;
            alphaMat.enableInstancing = true;
            EditorUtility.SetDirty(alphaMat);

            // 3. Transparent Additive URP/Unlit (fireworks trails, burst sparks, lantern glow halos)
            Material additiveMat = EnsureMaterial(AnchorUnlitAdditiveMatPath, unlitShader);
            additiveMat.SetFloat("_Surface", 1f);
            additiveMat.SetFloat("_Blend", 2f);
            additiveMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            additiveMat.SetFloat("_DstBlend", (float)BlendMode.One);
            additiveMat.SetFloat("_ZWrite", 0f);
            additiveMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            additiveMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            additiveMat.renderQueue = (int)RenderQueue.Transparent;
            additiveMat.enableInstancing = true;
            EditorUtility.SetDirty(additiveMat);

            var bank = AssetDatabase.LoadAssetAtPath<TuanTuanTown.UIAudioPolish.TownAudioBankSO>(S10AudioSetup.AudioBankAssetPath);
            if (bank != null)
            {
                bank.runtimeShaderAnchors = new[] { opaqueMat, alphaMat, additiveMat };
                EditorUtility.SetDirty(bank);
            }
        }

        private static Material EnsureMaterial(string path, string shaderName)
        {
            Shader sh = Shader.Find(shaderName);
            if (sh == null) throw new InvalidOperationException($"找不到着色器：{shaderName}");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != sh)
            {
                mat.shader = sh;
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        public static bool AreAllRequiredShadersIncluded(out string missingList)
        {
            var graphicsSettings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset").FirstOrDefault();
            var so = new SerializedObject(graphicsSettings);
            var prop = so.FindProperty("m_AlwaysIncludedShaders");
            var existingNames = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < prop.arraySize; i++)
            {
                var sh = prop.GetArrayElementAtIndex(i).objectReferenceValue as Shader;
                if (sh != null) existingNames.Add(sh.name);
            }

            var missing = RequiredRuntimeShaders.Where(s => !existingNames.Contains(s)).ToArray();
            missingList = string.Join(", ", missing);
            return missing.Length == 0;
        }

        public static void ConfigureCreamSplashScreen()
        {
            Sprite EnsureSprite(string assetPath)
            {
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer != null)
                {
                    bool changed = false;
                    if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
                    if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
                    if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }
                    if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
                    if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                    if (importer.maxTextureSize < 2048) { importer.maxTextureSize = 2048; changed = true; }
                    if (changed) importer.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            }

            Sprite logoSprite = EnsureSprite(SplashLogoPath);
            Sprite bgSprite = EnsureSprite(SplashBgPath);

            PlayerSettings.SplashScreen.backgroundColor = new Color(0.984f, 0.957f, 0.894f, 1f);
            PlayerSettings.SplashScreen.unityLogoStyle = PlayerSettings.SplashScreen.UnityLogoStyle.DarkOnLight;
            PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.UnityLogoBelow;
            PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Static;
            PlayerSettings.SplashScreen.blurBackgroundImage = false;
            PlayerSettings.SplashScreen.overlayOpacity = 0.1f;
            if (bgSprite != null) PlayerSettings.SplashScreen.background = bgSprite;
            if (logoSprite != null)
            {
                PlayerSettings.SplashScreen.logos = new[]
                {
                    PlayerSettings.SplashScreenLogo.Create(3.25f, logoSprite)
                };
            }
            Debug.Log($"[S10Build] Cream-Journal Splash Screen configured (logo={(logoSprite != null)}, bg={(bgSprite != null)}, DarkOnLight + UnityLogoBelow).");
        }

        [MenuItem("TuanTuanTown/S10/5. Build Windows 64-bit Release (.exe)", false, 124)]
        public static void BuildWindowsRelease()
        {
            EnsureAlwaysIncludedShaders();
            ConfigureCreamSplashScreen();

            if (!File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", S10ReleaseSetup.MainMenuScenePath))) ||
                !File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", S10ReleaseSetup.TownReleaseScenePath))))
            {
                throw new InvalidOperationException("请先构建 MainMenu.unity 与 Town_Release.unity 再执行 Windows 打包。");
            }

            // Ensure cozy custom hand cursors are imported as readable uncompressed Cursor textures
            ConfigureCozyCursorAssets();

            PlayerSettings.companyName = "TuanTuanTown Studio";
            PlayerSettings.productName = GameTitle;
            PlayerSettings.bundleVersion = ReleaseVersion;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.forceSingleInstance = true;
            AssetDatabase.SaveAssets();

            string outDir = ReleaseOutputDirectory;
            Directory.CreateDirectory(outDir);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { S10ReleaseSetup.MainMenuScenePath, S10ReleaseSetup.TownReleaseScenePath },
                locationPathName = ReleaseExePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            Debug.Log($"[S10Build] Starting Windows 64-bit Release build -> {ReleaseExePath}");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded || summary.totalErrors > 0 || !File.Exists(ReleaseExePath))
            {
                throw new InvalidOperationException(
                    $"Windows 64-bit 打包失败: result={summary.result}, errors={summary.totalErrors}, warnings={summary.totalWarnings}");
            }

            // Strip DoNotShip debug directory and stray local screenshots so the release folder is spotless for players
            string doNotShipDir = Path.Combine(outDir, GameTitle + "_BurstDebugInformation_DoNotShip");
            if (Directory.Exists(doNotShipDir))
            {
                Directory.Delete(doNotShipDir, recursive: true);
            }
            string strayScreenshotsDir = Path.Combine(outDir, "Screenshots");
            if (Directory.Exists(strayScreenshotsDir))
            {
                Directory.Delete(strayScreenshotsDir, recursive: true);
            }

            File.SetLastWriteTime(ReleaseExePath, DateTime.Now);
            Debug.Log($"[S10Build] Build SUCCEEDED -> {ReleaseExePath} ({summary.totalSize / (1024 * 1024)} MB total, {summary.totalTime.TotalSeconds:F1}s, 0 Errors).");
        }

        private static void ConfigureCozyCursorAssets()
        {
            string[] cursorPaths =
            {
                "Assets/_Project/Resources/Cursors/Cursor_HandOpen.png",
                "Assets/_Project/Resources/Cursors/Cursor_HandGrab.png"
            };
            foreach (string path in cursorPaths)
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                bool changed = false;
                if (importer.textureType != TextureImporterType.Cursor) { importer.textureType = TextureImporterType.Cursor; changed = true; }
                if (!importer.isReadable) { importer.isReadable = true; changed = true; }
                if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                if (importer.npotScale != TextureImporterNPOTScale.None) { importer.npotScale = TextureImporterNPOTScale.None; changed = true; }
                if (changed) importer.SaveAndReimport();
            }
        }
    }

    /// <summary>
    /// Strips unused uber-shader variants of "Universal Render Pipeline/Lit" during Standalone builds.
    /// All TuanTuanTown geometry renders with lightweight custom TuanTuanTown/* shaders (SoftToonLit/Glow/FaceDecal/MeadowGridS4);
    /// keeping only the minimal base variant of URP/Lit prevents the 2.3M variant limit error in Unity 2022.3 while keeping
    /// fallback safety intact.
    /// </summary>
    internal sealed class S10UrpLitShaderStripper : IPreprocessShaders
    {
        private static readonly ShaderKeyword[] StrippedKeywords =
        {
            new ShaderKeyword("LIGHTMAP_ON"),
            new ShaderKeyword("DIRLIGHTMAP_COMBINED"),
            new ShaderKeyword("DYNAMICLIGHTMAP_ON"),
            new ShaderKeyword("LIGHTMAP_SHADOW_MIXING"),
            new ShaderKeyword("SHADOWS_SHADOWMASK"),
            new ShaderKeyword("_DBUFFER_MRT1"),
            new ShaderKeyword("_DBUFFER_MRT2"),
            new ShaderKeyword("_DBUFFER_MRT3"),
            new ShaderKeyword("_LIGHT_COOKIES"),
            new ShaderKeyword("_LIGHT_LAYERS"),
            new ShaderKeyword("_ADDITIONAL_LIGHT_SHADOWS"),
            new ShaderKeyword("LOD_FADE_CROSSFADE"),
            new ShaderKeyword("DEBUG_DISPLAY"),
            new ShaderKeyword("_WRITE_RENDERING_LAYERS"),
            new ShaderKeyword("_NORMALMAP"),
            new ShaderKeyword("_PARALLAXMAP"),
            new ShaderKeyword("_DETAIL_MULX2"),
            new ShaderKeyword("_DETAIL_SCALED"),
            new ShaderKeyword("_CLEARCOAT"),
            new ShaderKeyword("_CLEARCOATMAP"),
            new ShaderKeyword("_EMISSION"),
            new ShaderKeyword("_SPECULARHIGHLIGHTS_OFF"),
            new ShaderKeyword("_ENVIRONMENTREFLECTIONS_OFF"),
            new ShaderKeyword("_SPECULAR_SETUP"),
            new ShaderKeyword("_METALLICSPECGLOSSMAP"),
            new ShaderKeyword("_OCCLUSIONMAP"),
            new ShaderKeyword("_ALPHATEST_ON"),
            new ShaderKeyword("_SURFACE_TYPE_TRANSPARENT"),
            new ShaderKeyword("_ALPHAPREMULTIPLY_ON"),
            new ShaderKeyword("_ALPHAMODULATE_ON"),
            new ShaderKeyword("_RECEIVE_SHADOWS_OFF"),
            new ShaderKeyword("FOG_EXP"),
            new ShaderKeyword("FOG_EXP2"),
            new ShaderKeyword("_FORWARD_PLUS"),
            new ShaderKeyword("_REFLECTION_PROBE_BLENDING"),
            new ShaderKeyword("_REFLECTION_PROBE_BOX_PROJECTION"),
            new ShaderKeyword("_SCREEN_SPACE_OCCLUSION"),
            new ShaderKeyword("_ADDITIONAL_LIGHTS"),
            new ShaderKeyword("_ADDITIONAL_LIGHTS_VERTEX"),
            new ShaderKeyword("EVALUATE_SH_MIXED"),
            new ShaderKeyword("EVALUATE_SH_VERTEX"),
            new ShaderKeyword("DOTS_INSTANCING_ON"),
            new ShaderKeyword("INSTANCING_ON"),
            new ShaderKeyword("_MAIN_LIGHT_SHADOWS_CASCADE"),
            new ShaderKeyword("_MAIN_LIGHT_SHADOWS_SCREEN"),
            new ShaderKeyword("_SHADOWS_SOFT")
        };

        public int callbackOrder => 1024;

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            if (shader == null || data == null || data.Count == 0) return;
            if (!string.Equals(shader.name, "Universal Render Pipeline/Lit", StringComparison.Ordinal)) return;

            for (int i = data.Count - 1; i >= 0; i--)
            {
                var ks = data[i].shaderKeywordSet;
                for (int k = 0; k < StrippedKeywords.Length; k++)
                {
                    if (ks.IsEnabled(StrippedKeywords[k]))
                    {
                        data.RemoveAt(i);
                        break;
                    }
                }
            }
        }
    }
}
