using System;
using System.Collections.Generic;
using TMPro;
using TuanTuanTown.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TuanTuanTown.UIAudioPolish
{
    /// <summary>
    /// Phase 3 (Step 3A) art upgrade: the single source of truth for the "cozy / healing" UI look.
    ///
    /// * Unified warm cream + soft wood palette (1:1 with the design sheet).
    /// * Runtime SDF 9-slice sprite factory (rounded panel / card / circle badge / outline frame) —
    ///   no AssetDatabase, works in players and in EditMode, and completely removes 90 degree corners.
    /// * Clean static factories for panels, cards, pills, circle badges, buttons, close buttons and labels.
    /// * Icon / font resolution with procedural SDF fallbacks so the HUD never shows an empty square.
    ///
    /// Runtime-only: this file references <c>UnityEngine</c>, <c>UnityEngine.UI</c> and
    /// <c>TuanTuanTown.Core</c> exclusively (never UnityEditor).
    /// </summary>
    public static class CozyUiTheme
    {
        // ---------------------------------------------------------------------------------------
        // 1. Palette (design sheet hex values)
        // ---------------------------------------------------------------------------------------

        public static readonly Color PanelCream = FromHex("#FFFDF8", 0.97f);
        public static readonly Color CardCream = FromHex("#FFF5E6");
        public static readonly Color CardHover = FromHex("#FFFBF2");
        public static readonly Color BorderWood = FromHex("#E2CBB0");
        public static readonly Color HeaderCocoa = FromHex("#603C27");
        public static readonly Color HeaderRibbon = FromHex("#FFEBC7");
        public static readonly Color HeaderText = FromHex("#FFFDF8");
        public static readonly Color InkText = FromHex("#4B3324");
        public static readonly Color SubtleText = FromHex("#826147");
        public static readonly Color HighlightHoney = FromHex("#FFC960");
        public static readonly Color HighlightBorder = FromHex("#E38D1E");
        public static readonly Color PositiveGreen = FromHex("#388969");
        public static readonly Color WarningCoral = FromHex("#F1786A");
        public static readonly Color AccentSakura = FromHex("#FF90AE");
        public static readonly Color AccentSky = FromHex("#6DC3F5");
        public static readonly Color SoftRecess = FromHex("#F3E7D4");
        public static readonly Color ScrimWarm = FromHex("#332C23", 0.48f);
        public static readonly Color ShadowBrown = FromHex("#573D2A", 0.16f);
        public static readonly Color PillDivider = FromHex("#E8D8C2");

        /// <summary>Returns the sRGB vertex tint. The Canvas handles the color-space conversion.</summary>
        public static Color FromHex(string hex, float alpha = 1f)
        {
            Color color = Color.white;
            if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out Color parsed))
            {
                color = parsed;
            }

            color.a = alpha;
            return color;
        }

        private const int SliceSize = 128;
        private const int SamplesPerAxis = 2;

        private static Sprite _roundedPanelBordered;
        private static Sprite _roundedCard;
        private static Sprite _circleBadge;
        private static Sprite _roundedOutlineFrame;
        private static readonly Dictionary<int, Sprite> CapsuleSprites = new Dictionary<int, Sprite>();
        private static readonly Dictionary<int, Sprite> JellySprites = new Dictionary<int, Sprite>();

        public static Sprite RoundedPanelBordered =>
            _roundedPanelBordered != null ? _roundedPanelBordered :
                (_roundedPanelBordered = BuildSlicedSprite("Cozy_RoundedPanelBordered", SliceSize, 26f, 30f, 2f, BorderWood, 4f));

        public static Sprite RoundedCard =>
            _roundedCard != null ? _roundedCard :
                (_roundedCard = BuildSlicedSprite("Cozy_RoundedCard", SliceSize, 18f, 24f, 1.5f, PillDivider, 2.5f));

        public static Sprite CircleBadge =>
            _circleBadge != null ? _circleBadge :
                (_circleBadge = BuildSlicedSprite("Cozy_CircleBadge", 64, 31f, 31f, 0f, Color.white, 0f));

        public static Sprite RoundedOutlineFrame =>
            _roundedOutlineFrame != null ? _roundedOutlineFrame :
                (_roundedOutlineFrame = BuildSlicedSprite("Cozy_RoundedOutlineFrame", SliceSize, 18f, 24f, 3.5f, Color.white, 0f, frameOnly: true));

        /// <summary>Returns a capsule sliced at half its height to keep the end caps round.</summary>
        public static Sprite GetCapsuleSprite(float height)
        {
            int size = Mathf.Clamp(Mathf.RoundToInt(height), 8, 256);
            if (CapsuleSprites.TryGetValue(size, out Sprite cached) && cached != null) return cached;

            float radius = size * 0.5f;
            Sprite sprite = BuildSlicedSprite("Cozy_Capsule_" + size, size, radius, radius, 1.5f, BorderWood, 3f, jelly: true);
            CapsuleSprites[size] = sprite;
            return sprite;
        }

        /// <summary>Returns a tintable rounded button surface with a soft highlight and a raised face.</summary>
        public static Sprite GetJellyRoundedSprite(int radius = 16)
        {
            radius = Mathf.Clamp(radius, 2, 60);
            if (JellySprites.TryGetValue(radius, out Sprite cached) && cached != null) return cached;

            Sprite sprite = BuildSlicedSprite("Cozy_JellyRounded_" + radius, SliceSize, radius, radius + 4f,
                1.5f, BorderWood, 3f, jelly: true);
            JellySprites[radius] = sprite;
            return sprite;
        }

        private static Sprite BuildSlicedSprite(string name, int size, float radius, float slice, float bandPx,
            Color bandColor, float lipPx, bool jelly = false, bool frameOnly = false)
        {
            var pixels = new Color32[size * size];
            var half = Vector2.one * (size * 0.5f);
            float aaWidth = 0.5f / SamplesPerAxis;
            const float sampleCount = SamplesPerAxis * SamplesPerAxis;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Color sum = Color.clear;
                    for (int sy = 0; sy < SamplesPerAxis; sy++)
                    {
                        for (int sx = 0; sx < SamplesPerAxis; sx++)
                        {
                            var p = new Vector2(x + (sx + 0.5f) / SamplesPerAxis, y + (sy + 0.5f) / SamplesPerAxis);
                            float d = SdRoundBox(p, half, half, radius);
                            float coverage = Mathf.Clamp01((aaWidth - d) / (2f * aaWidth));
                            float inside = -d;
                            if (frameOnly)
                            {
                                float edge = Mathf.Clamp01((bandPx + aaWidth - inside) / (2f * aaWidth));
                                float glow = 0.3f * (1f - Mathf.SmoothStep(0f, 1f, (inside - bandPx) / 2f));
                                coverage *= Mathf.Max(edge, glow);
                                sum += new Color(coverage, coverage, coverage, coverage);
                                continue;
                            }

                            float topDepth = size - p.y;
                            float edgeLight = (1f - Mathf.SmoothStep(0f, 1f, topDepth / (radius + 2f))) *
                                              (1f - Mathf.SmoothStep(0f, 1f, (inside - bandPx) / 2.5f));
                            // Keep the rounded rectangle's vertical gradient inside its top slice.
                            float highlightDepth = jelly ? Mathf.Min(size * 0.32f, slice) : 0f;
                            float jellyLight = jelly ? 1f - Mathf.SmoothStep(0f, 1f, topDepth / highlightDepth) : 0f;
                            float face = jelly ? 0.91f * (1f + jellyLight * 0.10f) : 1f;
                            float border = Mathf.Clamp01((bandPx + aaWidth - inside) / (2f * aaWidth));
                            Color tint = Color.Lerp(Color.white * face, bandColor, border * (jelly ? 0.65f : 1f));
                            tint = Color.Lerp(tint, Color.white, edgeLight * 0.40f);
                            float lip = 1f - Mathf.SmoothStep(0f, 1f, (p.y - lipPx + 1f) / 1.5f);
                            tint *= 1f - lip * (jelly ? 0.14f : 0.11f);
                            sum += new Color(tint.r * coverage, tint.g * coverage, tint.b * coverage, coverage);
                        }
                    }

                    pixels[y * size + x] = sum.a > 0f
                        ? new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, sum.a / sampleCount)
                        : new Color(1f, 1f, 1f, 0f);
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name + "_Tex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, false);

            var sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, new Vector4(slice, slice, slice, slice));
            sprite.name = name;
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        // ---------------------------------------------------------------------------------------
        // 3. Font
        // ---------------------------------------------------------------------------------------

        /// <summary>Soft rounded OS font fallback chain (used when no override font is bound).</summary>
        public static readonly string[] FallbackFontNames =
        {
            "HarmonyOS Sans SC", "Microsoft YaHei UI", "PingFang SC", "Noto Sans CJK SC", "Microsoft YaHei", "Arial"
        };

        private static Font _osFont;

        /// <summary>
        /// Returns the UI font: <c>iconSet.overrideFont</c> when bound, otherwise the cached rounded OS font chain.
        /// </summary>
        public static Font GetCozyFont(CozyUiIconSetSO iconSet = null)
        {
            if (iconSet != null && iconSet.overrideFont != null) return iconSet.overrideFont;
            if (_osFont == null) _osFont = Font.CreateDynamicFontFromOSFont(FallbackFontNames, 24);
            return _osFont;
        }

        // ---------------------------------------------------------------------------------------
        // 4. Factories
        // ---------------------------------------------------------------------------------------

        /// <summary>Adds (or updates) a soft brown drop shadow under a graphic.</summary>
        public static Shadow AttachShadow(GameObject go, float alpha = 0.18f, float offsetY = -3f)
        {
            if (go == null) return null;
            if (go.GetComponent<Graphic>() == null) return null;

            var shadow = go.GetComponent<Shadow>();
            if (shadow == null) shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(ShadowBrown.r, ShadowBrown.g, ShadowBrown.b, alpha);
            shadow.effectDistance = new Vector2(0f, offsetY);
            shadow.useGraphicAlpha = true;
            return shadow;
        }

        /// <summary>Main cream panel with soft wood border (9-slice) and a soft shadow.</summary>
        public static Image MakePanel(Transform parent, string name, Vector2 size, Color? tint = null, bool shadow = true, bool raycastTarget = true)
        {
            Image img = CreateSlicedImage(parent, name, size, RoundedPanelBordered, tint ?? PanelCream, raycastTarget);
            if (shadow) AttachShadow(img.gameObject);
            return img;
        }

        /// <summary>Inner card (lighter border, no shadow by default).</summary>
        public static Image MakeCard(Transform parent, string name, Vector2 size, Color? tint = null, bool shadow = false, bool raycastTarget = false)
        {
            Image img = CreateSlicedImage(parent, name, size, RoundedCard, tint ?? CardCream, raycastTarget);
            if (shadow) AttachShadow(img.gameObject);
            return img;
        }

        /// <summary>Capsule pill (two perfect half circles + stretched middle) used for HUD capsules and counters.</summary>
        public static Image MakePill(Transform parent, string name, Vector2 size, Color? tint = null, bool shadow = false, bool raycastTarget = false)
        {
            Image img = CreateSlicedImage(parent, name, size, GetCapsuleSprite(size.y), tint ?? PanelCream, raycastTarget);
            if (shadow) AttachShadow(img.gameObject);
            return img;
        }

        /// <summary>Round icon button base (close, gear, +/-, corner badges).</summary>
        public static Image MakeCircleBadge(Transform parent, string name, float diameter, Color? tint = null, bool shadow = false, bool raycastTarget = false)
        {
            Image img = CreateSlicedImage(parent, name, new Vector2(diameter, diameter), CircleBadge, tint ?? CardCream, raycastTarget);
            if (shadow) AttachShadow(img.gameObject);
            return img;
        }

        /// <summary>Transparent honey frame used as the selected build-card highlight.</summary>
        public static Image MakeHighlightFrame(Transform parent, string name, Vector2 size, Color? tint = null)
        {
            return CreateSlicedImage(parent, name, size, RoundedOutlineFrame, tint ?? HighlightHoney, false);
        }

        /// <summary>Rounded button with a bold centered label, hover / press / disabled states and a soft shadow.</summary>
        public static Button MakeButton(
            Transform parent,
            string name,
            string label,
            Vector2 size,
            Color? tint = null,
            int fontSize = 20,
            Color? textColor = null,
            Action onClick = null,
            CozyUiIconSetSO iconSet = null)
        {
            RectTransform rect = CreateRect(parent, name, size);
            var img = rect.gameObject.AddComponent<Image>();
            img.sprite = GetJellyRoundedSprite();
            img.type = Image.Type.Sliced;
            img.color = Color.white;

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = MakeColorBlock(tint ?? CardCream);

            if (onClick != null) button.onClick.AddListener(() => onClick());

            if (!string.IsNullOrEmpty(label))
            {
                Text text = MakeLabel(rect, "Label", label, size, fontSize, textColor ?? InkText, TextAnchor.MiddleCenter, FontStyle.Bold, iconSet);
                StretchToParent(text.rectTransform);
            }

            AttachShadow(rect.gameObject, 0.16f, -2f);
            return button;
        }

        /// <summary>Round close button: circle badge + "x" glyph (icon sprite when available, SDF fallback otherwise).</summary>
        public static Button MakeCloseButton(
            Transform parent,
            string name,
            float diameter = 34f,
            Action onClick = null,
            CozyUiIconSetSO iconSet = null)
        {
            RectTransform rect = CreateRect(parent, name, new Vector2(diameter, diameter));
            var img = rect.gameObject.AddComponent<Image>();
            img.sprite = CircleBadge;
            img.type = Image.Type.Sliced;
            img.color = Color.white;

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = MakeColorBlock(CardCream, WarningCoral);
            if (onClick != null) button.onClick.AddListener(() => onClick());

            Sprite closeSprite = GetUiIcon(iconSet, CozyUiIconId.Close);
            if (closeSprite != null)
            {
                RectTransform iconRect = CreateRect(rect, "Icon", new Vector2(diameter * 0.52f, diameter * 0.52f));
                var icon = iconRect.gameObject.AddComponent<Image>();
                StyleIconImage(icon, closeSprite, Color.white);
            }
            else
            {
                Text text = MakeLabel(rect, "Glyph", "\u00D7", new Vector2(diameter, diameter), Mathf.RoundToInt(diameter * 0.62f),
                    HeaderCocoa, TextAnchor.MiddleCenter, FontStyle.Bold, iconSet);
                StretchToParent(text.rectTransform);
            }

            AttachShadow(rect.gameObject, 0.14f, -2f);
            return button;
        }

        /// <summary>
        /// Adds the label renderer: native <see cref="Text"/> when no SDF font is bound,
        /// otherwise a <see cref="CozySdfLabel"/> that keeps the Text API and renders with TMP.
        /// </summary>
        public static Text AddLabelText(GameObject go, CozyUiIconSetSO iconSet)
        {
            if (go == null) return null;

            TMP_FontAsset sdfFont = iconSet != null ? iconSet.overrideSdfFont : null;
            if (sdfFont == null) return go.AddComponent<Text>();

            var label = go.AddComponent<CozySdfLabel>();
            label.Initialize(sdfFont, iconSet.overrideBoldSdfFont, iconSet.resourceSpriteAsset);
            return label;
        }

        // ---------------------------------------------------------------------------------------
        // 4B. Unified inline cozy icons (<sprite name="*"> after resources, stats, plants, weather)
        // ---------------------------------------------------------------------------------------

        private readonly struct InlineTagRule
        {
            public readonly string Keyword;
            public readonly string SpriteTag;
            public readonly string ForbiddenFollowing;

            public InlineTagRule(string keyword, string spriteName, string forbiddenFollowing = null)
            {
                Keyword = keyword;
                SpriteTag = "<sprite name=\"" + spriteName + "\">";
                ForbiddenFollowing = forbiddenFollowing;
            }

            public InlineTagRule(string keyword, TownResourceType type, string forbiddenFollowing = null)
                : this(keyword, "res_" + type, forbiddenFollowing)
            {
            }
        }

        // Ordered longest-first so full names match before shorter aliases; forbiddenFollowing prevents
        // injecting icons inside building/profession/tint names like 「温馨面包房」「蘑菇小木屋」「晴空宝宝蓝」.
        private static readonly InlineTagRule[] InlineIconRules =
        {
            // 19 Resources (full official names + safe short aliases)
            new InlineTagRule("豪华大福便当", TownResourceType.DeluxeBento),
            new InlineTagRule("招牌奶油蛋糕", TownResourceType.CreamCake),
            new InlineTagRule("庆典烟花包", TownResourceType.FireworkPack),
            new InlineTagRule("彩绘玻璃", TownResourceType.StainedGlass),
            new InlineTagRule("精致构件", TownResourceType.FineComponent),
            new InlineTagRule("软绵面包", TownResourceType.Bread),
            new InlineTagRule("鲜草奶茶", TownResourceType.MilkTea),
            new InlineTagRule("暖心料理", TownResourceType.WarmMeal),
            new InlineTagRule("手作饰品", TownResourceType.CraftGoods),
            new InlineTagRule("团子盲盒", TownResourceType.BlindBox),
            new InlineTagRule("快乐爱心", TownResourceType.HappyHeart),
            new InlineTagRule("奶油蛋糕", TownResourceType.CreamCake),
            new InlineTagRule("豪华便当", TownResourceType.DeluxeBento),
            new InlineTagRule("鲜草莓", TownResourceType.Strawberry),
            new InlineTagRule("鲜牛奶", TownResourceType.Milk),
            new InlineTagRule("原木", TownResourceType.Wood),
            new InlineTagRule("小麦", TownResourceType.Wheat),
            new InlineTagRule("金币", TownResourceType.Gold),
            new InlineTagRule("石块", TownResourceType.Stone),
            new InlineTagRule("木板", TownResourceType.Plank),
            new InlineTagRule("石砖", TownResourceType.Brick),
            new InlineTagRule("爱心", TownResourceType.HappyHeart),
            new InlineTagRule("草莓", TownResourceType.Strawberry, "果园田"),
            new InlineTagRule("牛奶", TownResourceType.Milk, "牧场厂"),
            new InlineTagRule("面包", TownResourceType.Bread, "房师店"),
            new InlineTagRule("奶茶", TownResourceType.MilkTea, "店师立牌"),
            new InlineTagRule("料理", TownResourceType.WarmMeal, "店师"),
            new InlineTagRule("盲盒", TownResourceType.BlindBox, "店"),

            // 6 Head Plants (草莓 already covered above via res_Strawberry)
            new InlineTagRule("经典嫩芽", "plant_Sprout"),
            new InlineTagRule("幸运四叶草", "plant_Clover"),
            new InlineTagRule("元气小雏菊", "plant_Daisy"),
            new InlineTagRule("波点小蘑菇", "plant_Mushroom"),
            new InlineTagRule("灿烂向日葵", "plant_Sunflower"),
            new InlineTagRule("四叶草", "plant_Clover"),
            new InlineTagRule("小雏菊", "plant_Daisy"),
            new InlineTagRule("向日葵", "plant_Sunflower"),
            new InlineTagRule("嫩芽", "plant_Sprout"),
            new InlineTagRule("蘑菇", "plant_Mushroom", "小屋木"),

            // 3 Tuanzi Stats (饱食 / 体力 / 心情)
            new InlineTagRule("饱食度", "stat_Satiety"),
            new InlineTagRule("饱食", "stat_Satiety"),
            new InlineTagRule("饱腹", "stat_Satiety"),
            new InlineTagRule("体力", "stat_Stamina"),
            new InlineTagRule("心情值", "stat_Mood"),
            new InlineTagRule("心情", "stat_Mood"),

            // 3 Weather States (晴天 / 太阳小雨 / 俏皮微风 / 顽皮大风)
            new InlineTagRule("太阳小雨", "weather_SunShower"),
            new InlineTagRule("俏皮微风", "weather_Wind"),
            new InlineTagRule("顽皮大风", "weather_Wind"),
            new InlineTagRule("晴天", "weather_Sunny"),
            new InlineTagRule("· 晴", "weather_Sunny", "雨空"),
        };

        /// <summary>
        /// Appends inline TMP sprite tags immediately after every resource, stat, head-plant, or weather keyword.
        /// Skips strings that already contain &lt;sprite tags and avoids matching inside building/profession names.
        /// </summary>
        public static string DecorateResourceIcons(string value)
        {
            if (string.IsNullOrEmpty(value) || value.IndexOf("<sprite", StringComparison.Ordinal) >= 0)
                return value ?? string.Empty;

            System.Text.StringBuilder sb = null;
            int len = value.Length;
            int i = 0;
            while (i < len)
            {
                bool matched = false;
                for (int r = 0; r < InlineIconRules.Length; r++)
                {
                    var rule = InlineIconRules[r];
                    int kwLen = rule.Keyword.Length;
                    if (i + kwLen > len) continue;
                    if (string.CompareOrdinal(value, i, rule.Keyword, 0, kwLen) != 0) continue;

                    if (!string.IsNullOrEmpty(rule.ForbiddenFollowing) && i + kwLen < len)
                    {
                        char nextChar = value[i + kwLen];
                        if (rule.ForbiddenFollowing.IndexOf(nextChar) >= 0) continue;
                    }

                    if (sb == null)
                    {
                        sb = new System.Text.StringBuilder(len + 64);
                        if (i > 0) sb.Append(value, 0, i);
                    }
                    sb.Append("<nobr>");
                    sb.Append(rule.Keyword);
                    sb.Append(rule.SpriteTag);
                    sb.Append("</nobr>");
                    i += kwLen;
                    matched = true;
                    break;
                }

                if (!matched)
                {
                    sb?.Append(value[i]);
                    i++;
                }
            }

            return sb != null ? sb.ToString() : value;
        }

        /// <summary>Auto-sized label (defaults to a 200 x (fontSize + 10) rect).</summary>
        public static Text MakeLabel(
            Transform parent,
            string name,
            string content,
            int fontSize,
            Color color,
            TextAnchor anchor = TextAnchor.MiddleLeft,
            FontStyle fontStyle = FontStyle.Normal,
            CozyUiIconSetSO iconSet = null)
        {
            return MakeLabel(parent, name, content, new Vector2(200f, fontSize + 10f), fontSize, color, anchor, fontStyle, iconSet);
        }

        /// <summary>Explicitly sized label using the cozy font, ink color and middle alignment.</summary>
        public static Text MakeLabel(
            Transform parent,
            string name,
            string content,
            Vector2 size,
            int fontSize,
            Color color,
            TextAnchor anchor = TextAnchor.MiddleLeft,
            FontStyle fontStyle = FontStyle.Normal,
            CozyUiIconSetSO iconSet = null)
        {
            RectTransform rect = CreateRect(parent, name, size);
            var text = AddLabelText(rect.gameObject, iconSet);
            text.text = content ?? string.Empty;
            text.font = GetCozyFont(iconSet);
            text.fontSize = fontSize;
            text.fontStyle = fontStyle;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.supportRichText = true;
            return text;
        }

        /// <summary>Applies the cozy font / color / alignment to an existing Text component.</summary>
        public static void StyleText(Text text, int fontSize, Color color, TextAnchor anchor = TextAnchor.MiddleLeft,
            FontStyle fontStyle = FontStyle.Normal, CozyUiIconSetSO iconSet = null)
        {
            if (text == null) return;
            text.font = GetCozyFont(iconSet);
            text.fontSize = fontSize;
            text.fontStyle = fontStyle;
            text.color = color;
            text.alignment = anchor;
            text.raycastTarget = false;
        }

        /// <summary>Convenience: creates a non-raycast, aspect-preserving icon Image.</summary>
        public static Image MakeIcon(Transform parent, string name, Sprite sprite, float size, Color? tint = null)
        {
            RectTransform rect = CreateRect(parent, name, new Vector2(size, size));
            var img = rect.gameObject.AddComponent<Image>();
            StyleIconImage(img, sprite, tint ?? Color.white);
            return img;
        }

        /// <summary>
        /// Styles an icon Image: simple (non-sliced), aspect preserving, non-blocking for clicks and tinted.
        /// A null sprite falls back to a procedural glyph so no empty square is ever shown.
        /// </summary>
        public static void StyleIconImage(Image img, Sprite sprite, Color tint)
        {
            if (img == null) return;
            img.sprite = sprite != null ? sprite : GetFallbackUiIcon(CozyUiIconId.Star);
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.useSpriteMesh = false;
            img.raycastTarget = false;
            img.color = tint;
        }

        // ---------------------------------------------------------------------------------------
        // 5. Icon resolution (icon set slot -> procedural SDF fallback)
        // ---------------------------------------------------------------------------------------

        /// <summary>Resource icon from the icon set, or a procedural SDF fallback when the slot is empty.</summary>
        public static Sprite GetResourceIcon(CozyUiIconSetSO iconSet, TownResourceType type)
        {
            Sprite art = JournalUi.Art("res_" + type);
            if (art != null) return art;
            Sprite sprite = iconSet != null ? iconSet.GetResourceIcon(type) : null;
            return sprite != null ? sprite : GetFallbackResourceIcon(type);
        }

        /// <summary>HUD icon from the icon set, or a procedural SDF fallback when the slot is empty.</summary>
        public static Sprite GetUiIcon(CozyUiIconSetSO iconSet, CozyUiIconId id)
        {
            Sprite sprite = iconSet != null ? iconSet.GetUiIcon(id) : null;
            return sprite != null ? sprite : GetFallbackUiIcon(id);
        }

        /// <summary>HUD icon by name (case insensitive): Star, Population, Warehouse, Roster, Orders, Milestones,
        /// Gear, Close, Speed, Lock, BuildTab, RoadTab, DecorTab, GroundTab, ToolTab, SaveDisk.</summary>
        public static Sprite GetUiIcon(CozyUiIconSetSO iconSet, string key)
        {
            if (!string.IsNullOrEmpty(key) && Enum.TryParse(key, true, out CozyUiIconId id))
            {
                return GetUiIcon(iconSet, id);
            }

            Sprite sprite = iconSet != null ? iconSet.GetUiIcon(CozyUiIconId.Star) : null;
            return sprite != null ? sprite : GetFallbackUiIcon(CozyUiIconId.Star);
        }

        private static readonly Dictionary<int, Sprite> FallbackSprites = new Dictionary<int, Sprite>();
        private static Sprite _starMask;

        internal static Sprite StarMask => _starMask != null ? _starMask :
            (_starMask = BuildFallbackIcon("CozyStarMask", canvas =>
                canvas.Draw(Star(new Vector2(32f, 33f), 24f, 10.5f, 5, -90f), Color.white)));

        /// <summary>Procedural SDF fallback icon for a resource type (cached).</summary>
        public static Sprite GetFallbackResourceIcon(TownResourceType type)
        {
            int key = 1000 + (int)type;
            if (FallbackSprites.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            Sprite sprite = BuildFallbackIcon("CozyFallback_Res_" + type, canvas => DrawResourceIcon(canvas, type));
            FallbackSprites[key] = sprite;
            return sprite;
        }

        /// <summary>Procedural SDF fallback icon for a HUD icon id (cached).</summary>
        public static Sprite GetFallbackUiIcon(CozyUiIconId id)
        {
            int key = 2000 + (int)id;
            if (FallbackSprites.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            Sprite sprite = BuildFallbackIcon("CozyFallback_UI_" + id, canvas => DrawUiIcon(canvas, id));
            FallbackSprites[key] = sprite;
            return sprite;
        }

        // ---------------------------------------------------------------------------------------
        // 6. Internal helpers
        // ---------------------------------------------------------------------------------------

        private static RectTransform CreateRect(Transform parent, string name, Vector2 size)
        {
            var go = new GameObject(string.IsNullOrEmpty(name) ? "CozyUi" : name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            rect.localScale = Vector3.one;
            return rect;
        }

        private static Image CreateSlicedImage(Transform parent, string name, Vector2 size, Sprite sprite, Color tint, bool raycastTarget)
        {
            RectTransform rect = CreateRect(parent, name, size);
            var img = rect.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = tint;
            img.raycastTarget = raycastTarget;
            return img;
        }

        private static void StretchToParent(RectTransform rect)
        {
            if (rect == null) return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
        }

        private static ColorBlock MakeColorBlock(Color normal, Color? hoverTint = null)
        {
            Color hover = hoverTint.HasValue
                ? Color.Lerp(normal, hoverTint.Value, 0.55f)
                : Color.Lerp(normal, Color.white, 0.45f);

            var block = new ColorBlock
            {
                normalColor = normal,
                highlightedColor = hover,
                selectedColor = hover,
                pressedColor = Color.Lerp(normal, InkText, 0.16f),
                disabledColor = new Color(normal.r * 0.8f, normal.g * 0.8f, normal.b * 0.8f, 0.6f),
                colorMultiplier = 1f,
                fadeDuration = 0.12f
            };
            return block;
        }

        // ---------------------------------------------------------------------------------------
        // 7. SDF primitives
        // ---------------------------------------------------------------------------------------

        private static float SdRoundBox(Vector2 p, Vector2 center, Vector2 half, float radius)
        {
            Vector2 q = p - center;
            q.x = Mathf.Abs(q.x) - (half.x - radius);
            q.y = Mathf.Abs(q.y) - (half.y - radius);
            float outside = Mathf.Sqrt(Mathf.Max(q.x, 0f) * Mathf.Max(q.x, 0f) + Mathf.Max(q.y, 0f) * Mathf.Max(q.y, 0f));
            return outside + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        private static float SdCircle(Vector2 p, Vector2 center, float radius) => (p - center).magnitude - radius;

        private static float SdEllipse(Vector2 p, Vector2 center, Vector2 radii)
        {
            Vector2 q = p - center;
            float k = Mathf.Sqrt(q.x * q.x / (radii.x * radii.x) + q.y * q.y / (radii.y * radii.y));
            return (k - 1f) * Mathf.Min(radii.x, radii.y);
        }

        private static float SdCapsule(Vector2 p, Vector2 a, Vector2 b, float radius)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude - radius;
        }

        private static float SdPolygon(Vector2 p, Vector2[] v)
        {
            float d = float.MaxValue;
            float s = 1f;
            int n = v.Length;
            for (int i = 0, j = n - 1; i < n; j = i, i++)
            {
                Vector2 e = v[j] - v[i];
                Vector2 w = p - v[i];
                Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Mathf.Max(0.0001f, Vector2.Dot(e, e)));
                d = Mathf.Min(d, Vector2.Dot(b, b));

                bool c1 = p.y >= v[i].y;
                bool c2 = p.y < v[j].y;
                bool c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }

            return s * Mathf.Sqrt(d);
        }

        private static float SdHeart(Vector2 p)
        {
            // Classic 2D heart field: tip at (0,0), lobes around y ~ 1, width ~ 1.2.
            p.x = Mathf.Abs(p.x);
            if (p.y + p.x > 1f)
            {
                Vector2 q = p - new Vector2(0.25f, 0.75f);
                return Mathf.Sqrt(q.x * q.x + q.y * q.y) - 0.35355339f;
            }

            Vector2 a = p - new Vector2(0f, 1f);
            Vector2 b = p - new Vector2(0.5f, 0.5f) * Mathf.Max(p.x + p.y, 0f);
            float d = Mathf.Sqrt(Mathf.Min(a.x * a.x + a.y * a.y, b.x * b.x + b.y * b.y));
            return d * Mathf.Sign(p.x - p.y);
        }

        // Shape factories (y-down, 64x64 logical icon space).

        private static Func<Vector2, float> Circle(Vector2 c, float r) => p => SdCircle(p, c, r);

        private static Func<Vector2, float> Ellipse(Vector2 c, Vector2 radii) => p => SdEllipse(p, c, radii);

        private static Func<Vector2, float> Box(Vector2 c, Vector2 half, float radius) => p => SdRoundBox(p, c, half, radius);

        private static Func<Vector2, float> RotBox(Vector2 c, Vector2 half, float radius, float rotDeg)
        {
            Quaternion rot = Quaternion.Euler(0f, 0f, rotDeg);
            Quaternion inv = Quaternion.Inverse(rot);
            return p =>
            {
                Vector2 q = inv * (p - c);
                return SdRoundBox(q, Vector2.zero, half, radius);
            };
        }

        private static Func<Vector2, float> Capsule(Vector2 a, Vector2 b, float r) => p => SdCapsule(p, a, b, r);

        private static Func<Vector2, float> Poly(params Vector2[] pts) => p => SdPolygon(p, pts);

        /// <summary>Polygon inflated by <paramref name="radius"/>: soft, rounded convex corners.</summary>
        private static Func<Vector2, float> RoundPoly(float radius, params Vector2[] pts) => p => SdPolygon(p, pts) - radius;

        private static Func<Vector2, float> Polyline(float radius, params Vector2[] pts)
        {
            return p =>
            {
                float d = float.MaxValue;
                for (int i = 0; i + 1 < pts.Length; i++) d = Mathf.Min(d, SdCapsule(p, pts[i], pts[i + 1], radius));
                return d;
            };
        }

        private static Func<Vector2, float> Ring(Vector2 c, float radius, float halfWidth) =>
            p => Mathf.Abs((p - c).magnitude - radius) - halfWidth;

        private static Func<Vector2, float> Heart(Vector2 c, float width)
        {
            float s = width / 1.208f;
            return p =>
            {
                // IconCanvas is y-down while SdHeart is y-up (tip at 0, lobes at +1), so flip y.
                Vector2 q = new Vector2((p.x - c.x) / s, -(p.y - c.y) / s);
                q.y += 0.552f; // center the heart bounding box on c
                return SdHeart(q) * s;
            };
        }

        private static Func<Vector2, float> Star(Vector2 c, float outerR, float innerR, int points, float rotDeg)
        {
            var pts = new Vector2[points * 2];
            for (int i = 0; i < pts.Length; i++)
            {
                float r = (i % 2 == 0) ? outerR : innerR;
                float a = (rotDeg + i * 180f / points) * Mathf.Deg2Rad;
                pts[i] = new Vector2(c.x + Mathf.Cos(a) * r, c.y + Mathf.Sin(a) * r);
            }

            return Poly(pts);
        }

        private static Func<Vector2, float> Union(params Func<Vector2, float>[] shapes)
        {
            return p =>
            {
                float d = float.MaxValue;
                for (int i = 0; i < shapes.Length; i++) d = Mathf.Min(d, shapes[i](p));
                return d;
            };
        }

        private static Func<Vector2, float> Intersect(Func<Vector2, float> a, Func<Vector2, float> b) => p => Mathf.Max(a(p), b(p));

        // ---------------------------------------------------------------------------------------
        // 8. Procedural fallback icon painter
        // ---------------------------------------------------------------------------------------

        private const int IconSize = 64;

        private sealed class IconCanvas
        {
            private readonly float[] _r = new float[IconSize * IconSize];
            private readonly float[] _g = new float[IconSize * IconSize];
            private readonly float[] _b = new float[IconSize * IconSize];
            private readonly float[] _a = new float[IconSize * IconSize];

            public void Draw(Func<Vector2, float> sdf, Color fill, Color outline, float outlineWidth)
            {
                for (int y = 0; y < IconSize; y++)
                {
                    for (int x = 0; x < IconSize; x++)
                    {
                        var p = new Vector2(x + 0.5f, y + 0.5f);
                        float d = sdf(p);
                        if (d > 1.5f) continue;

                        if (outlineWidth > 0f)
                        {
                            float aOuter = Mathf.Clamp01(0.5f - d);
                            if (aOuter <= 0f) continue;
                            Blend(x, y, outline, aOuter);
                            float aFill = Mathf.Clamp01(0.5f - (d + outlineWidth));
                            if (aFill > 0f) Blend(x, y, fill, aFill);
                        }
                        else
                        {
                            float a = Mathf.Clamp01(0.5f - d);
                            if (a > 0f) Blend(x, y, fill, a);
                        }
                    }
                }
            }

            public void Draw(Func<Vector2, float> sdf, Color fill) => Draw(sdf, fill, Color.clear, 0f);

            public void Erase(Func<Vector2, float> sdf)
            {
                for (int y = 0; y < IconSize; y++)
                {
                    for (int x = 0; x < IconSize; x++)
                    {
                        var p = new Vector2(x + 0.5f, y + 0.5f);
                        float d = sdf(p);
                        if (d > 1.5f) continue;
                        float a = Mathf.Clamp01(0.5f - d);
                        if (a <= 0f) continue;
                        int idx = y * IconSize + x;
                        float keep = 1f - a;
                        _r[idx] *= keep;
                        _g[idx] *= keep;
                        _b[idx] *= keep;
                        _a[idx] *= keep;
                    }
                }
            }

            private void Blend(int x, int y, Color c, float a)
            {
                int idx = y * IconSize + x;
                float ia = 1f - a;
                _r[idx] = c.r * a + _r[idx] * ia;
                _g[idx] = c.g * a + _g[idx] * ia;
                _b[idx] = c.b * a + _b[idx] * ia;
                _a[idx] = a + _a[idx] * ia;
            }

            public Sprite ToSprite(string name)
            {
                var pixels = new Color32[IconSize * IconSize];
                for (int y = 0; y < IconSize; y++)
                {
                    int srcRow = (IconSize - 1 - y) * IconSize; // flip: authoring space is y-down
                    for (int x = 0; x < IconSize; x++)
                    {
                        int src = srcRow + x;
                        float a = _a[src];
                        Color c = a > 0.0001f
                            ? new Color(_r[src] / a, _g[src] / a, _b[src] / a, a)
                            : new Color(1f, 1f, 1f, 0f);
                        pixels[y * IconSize + x] = c;
                    }
                }

                var tex = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false)
                {
                    name = name + "_Tex",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.DontSave
                };
                tex.SetPixels32(pixels);
                tex.Apply(false, false);

                var sprite = Sprite.Create(tex, new Rect(0f, 0f, IconSize, IconSize), new Vector2(0.5f, 0.5f), 100f);
                sprite.name = name;
                sprite.hideFlags = HideFlags.DontSave;
                return sprite;
            }
        }

        private static Sprite BuildFallbackIcon(string name, Action<IconCanvas> painter)
        {
            var canvas = new IconCanvas();
            painter(canvas);
            return canvas.ToSprite(name);
        }

        // Fallback icon palette (sRGB authored, written into an sRGB texture).
        private static readonly Color Ink = Hex32("#5E4636");
        private static readonly Color Cream = Hex32("#FFF6E6");
        private static readonly Color Wood = Hex32("#B97846");
        private static readonly Color WoodLight = Hex32("#E2B27C");
        private static readonly Color WoodDark = Hex32("#8C5632");
        private static readonly Color Honey = Hex32("#EBA946");
        private static readonly Color HoneyLight = Hex32("#FFD98A");
        private static readonly Color HoneyDark = Hex32("#C97F2B");
        private static readonly Color Green = Hex32("#6CBF5B");
        private static readonly Color GreenDark = Hex32("#4E9B47");
        private static readonly Color Coral = Hex32("#F2706B");
        private static readonly Color CoralDark = Hex32("#D9524F");
        private static readonly Color Pink = Hex32("#F28BA8");
        private static readonly Color PinkDark = Hex32("#E06A8E");
        private static readonly Color Sky = Hex32("#7CC8F2");
        private static readonly Color SkyLight = Hex32("#B5E2FA");
        private static readonly Color StoneGray = Hex32("#C3C9D1");
        private static readonly Color StoneLight = Hex32("#EDEFF2");
        private static readonly Color StoneDark = Hex32("#8C939E");
        private static readonly Color Terracotta = Hex32("#E4825C");
        private static readonly Color Tea = Hex32("#EFC69B");
        private static readonly Color Pearl = Hex32("#5A3B32");
        private static readonly Color WarmOrange = Hex32("#F29A5A");
        private static readonly Color WarmLight = Hex32("#FFC48A");
        private static readonly Color Berry = Hex32("#EF5B5B");
        private static readonly Color BerryDark = Hex32("#CC3F45");
        private static readonly Color Seed = Hex32("#FFE39A");
        private static readonly Color GoldFill = Hex32("#FFD34D");
        private static readonly Color GoldRim = Hex32("#E5A62E");
        private static readonly Color GoldShine = Hex32("#FFF1B8");
        private static readonly Color BreadCrust = Hex32("#E9A55C");
        private static readonly Color BreadScore = Hex32("#C97F3E");
        private static readonly Color Subtle = Hex32("#846D58");
        private static readonly Color Cocoa = Hex32("#7A5638");
        private static readonly Color Grass = Hex32("#9AD07A");
        private static readonly Color Soil = Hex32("#B8834F");
        private static readonly Color RoadGray = Hex32("#C4B8A8");
        private static readonly Color SaveBlue = Hex32("#6FA8DC");
        private static readonly Color Steam = Hex32("#F4B183");

        private static Color Hex32(string hex)
        {
            Color c = Color.white;
            if (ColorUtility.TryParseHtmlString(hex, out Color parsed)) c = parsed;
            c.a = 1f;
            return c;
        }

        private static void DrawResourceIcon(IconCanvas c, TownResourceType type)
        {
            switch (type)
            {
                case TownResourceType.Wood:
                    c.Draw(Box(new Vector2(29f, 34f), new Vector2(21f, 12f), 10f), Wood, Ink, 1.8f);
                    c.Draw(Ellipse(new Vector2(46f, 34f), new Vector2(9f, 11.5f)), WoodLight, Ink, 1.8f);
                    c.Draw(Ring(new Vector2(46f, 34f), 5f, 1.2f), Wood);
                    c.Draw(Circle(new Vector2(46f, 34f), 1.8f), Wood);
                    break;

                case TownResourceType.Wheat:
                    c.Draw(Polyline(1.7f, new Vector2(32f, 58f), new Vector2(32f, 20f)), HoneyDark);
                    for (int i = 0; i < 4; i++)
                    {
                        float y = 14f + i * 9f;
                        c.Draw(Capsule(new Vector2(32f, y + 8f), new Vector2(24f, y), 3.6f), Honey, HoneyDark, 1.2f);
                        c.Draw(Capsule(new Vector2(32f, y + 8f), new Vector2(40f, y), 3.6f), Honey, HoneyDark, 1.2f);
                    }

                    c.Draw(Capsule(new Vector2(32f, 7f), new Vector2(32f, 16f), 3.6f), HoneyLight, HoneyDark, 1.2f);
                    break;

                case TownResourceType.Bread:
                    c.Draw(Union(
                        Ellipse(new Vector2(32f, 31f), new Vector2(22f, 16f)),
                        Box(new Vector2(32f, 42f), new Vector2(21f, 10f), 8f)), BreadCrust, Ink, 1.8f);
                    c.Draw(Ellipse(new Vector2(32f, 26f), new Vector2(15f, 7f)), HoneyLight);
                    c.Draw(Capsule(new Vector2(22f, 31f), new Vector2(26f, 25f), 1.3f), BreadScore);
                    c.Draw(Capsule(new Vector2(32f, 32f), new Vector2(32f, 25f), 1.3f), BreadScore);
                    c.Draw(Capsule(new Vector2(42f, 31f), new Vector2(38f, 25f), 1.3f), BreadScore);
                    break;

                case TownResourceType.Gold:
                    c.Draw(Circle(new Vector2(32f, 32f), 23f), GoldFill, Ink, 1.8f);
                    c.Draw(Ring(new Vector2(32f, 32f), 16.5f, 1.6f), GoldRim);
                    c.Draw(Star(new Vector2(32f, 32f), 9.5f, 4.2f, 5, -90f), GoldShine);
                    break;

                case TownResourceType.Stone:
                    c.Draw(Circle(new Vector2(49f, 49f), 7.5f), StoneLight, StoneDark, 1.8f);
                    c.Draw(RoundPoly(5f,
                        new Vector2(17f, 36f), new Vector2(23f, 25f), new Vector2(36f, 21f),
                        new Vector2(46f, 28f), new Vector2(47f, 39f), new Vector2(38f, 45f), new Vector2(22f, 45f)),
                        StoneGray, StoneDark, 1.9f);
                    c.Draw(Capsule(new Vector2(24f, 27f), new Vector2(32f, 23f), 2.1f), Cream);
                    break;

                case TownResourceType.Plank:
                    c.Draw(Box(new Vector2(30f, 21f), new Vector2(22f, 5.5f), 3.5f), WoodLight, Ink, 1.6f);
                    c.Draw(Box(new Vector2(34f, 32f), new Vector2(22f, 5.5f), 3.5f), WoodLight, Ink, 1.6f);
                    c.Draw(Box(new Vector2(30f, 43f), new Vector2(22f, 5.5f), 3.5f), WoodLight, Ink, 1.6f);
                    c.Draw(Capsule(new Vector2(18f, 21f), new Vector2(36f, 21f), 0.9f), Wood);
                    c.Draw(Capsule(new Vector2(26f, 32f), new Vector2(46f, 32f), 0.9f), Wood);
                    c.Draw(Capsule(new Vector2(18f, 43f), new Vector2(34f, 43f), 0.9f), Wood);
                    break;

                case TownResourceType.Brick:
                    c.Draw(Box(new Vector2(32f, 23f), new Vector2(22f, 9f), 3f), Terracotta, Ink, 1.7f);
                    c.Draw(Box(new Vector2(21f, 41f), new Vector2(11f, 9f), 3f), Terracotta, Ink, 1.7f);
                    c.Draw(Box(new Vector2(43f, 41f), new Vector2(11f, 9f), 3f), Terracotta, Ink, 1.7f);
                    c.Draw(Capsule(new Vector2(18f, 21f), new Vector2(30f, 21f), 1.2f), WarmLight);
                    break;

                case TownResourceType.Strawberry:
                    c.Draw(Heart(new Vector2(32f, 34f), 44f), Berry, BerryDark, 1.8f);
                    c.Draw(Poly(new Vector2(32f, 14f), new Vector2(20f, 9f), new Vector2(25f, 20f)), Green, GreenDark, 1.2f);
                    c.Draw(Poly(new Vector2(32f, 14f), new Vector2(44f, 9f), new Vector2(39f, 20f)), Green, GreenDark, 1.2f);
                    c.Draw(Capsule(new Vector2(32f, 5f), new Vector2(32f, 14f), 1.7f), GreenDark);
                    c.Draw(Circle(new Vector2(25f, 32f), 1.7f), Seed);
                    c.Draw(Circle(new Vector2(39f, 32f), 1.7f), Seed);
                    c.Draw(Circle(new Vector2(32f, 40f), 1.7f), Seed);
                    c.Draw(Circle(new Vector2(26f, 44f), 1.5f), Seed);
                    c.Draw(Circle(new Vector2(38f, 44f), 1.5f), Seed);
                    break;

                case TownResourceType.Milk:
                    c.Draw(Box(new Vector2(32f, 38f), new Vector2(13f, 18f), 6f), Cream, Ink, 1.8f);
                    c.Draw(Box(new Vector2(32f, 18f), new Vector2(7.5f, 6f), 2f), Cream, Ink, 1.6f);
                    c.Draw(Box(new Vector2(32f, 11f), new Vector2(9.5f, 4f), 2f), Sky, Ink, 1.6f);
                    c.Draw(Box(new Vector2(32f, 38f), new Vector2(11f, 4.5f), 0.5f), Sky);
                    break;

                case TownResourceType.MilkTea:
                    c.Draw(Capsule(new Vector2(41f, 6f), new Vector2(36f, 24f), 2.3f), Pink, PinkDark, 1.2f);
                    c.Draw(Poly(new Vector2(18f, 23f), new Vector2(46f, 23f), new Vector2(42f, 55f), new Vector2(22f, 55f)), Tea, Ink, 1.8f);
                    c.Draw(Ellipse(new Vector2(32f, 25f), new Vector2(13.5f, 7f)), Cream, Ink, 1.5f);
                    c.Draw(Box(new Vector2(32f, 21f), new Vector2(16.5f, 4.5f), 3f), Cream, Ink, 1.6f);
                    c.Draw(Circle(new Vector2(27f, 48f), 3f), Pearl);
                    c.Draw(Circle(new Vector2(35f, 50f), 3f), Pearl);
                    c.Draw(Circle(new Vector2(39f, 44f), 2.8f), Pearl);
                    break;

                case TownResourceType.WarmMeal:
                    c.Draw(Polyline(1.6f, new Vector2(23f, 17f), new Vector2(21f, 12f), new Vector2(24f, 7f)), Steam);
                    c.Draw(Polyline(1.6f, new Vector2(32f, 16f), new Vector2(30f, 11f), new Vector2(33f, 6f)), Steam);
                    c.Draw(Polyline(1.6f, new Vector2(41f, 17f), new Vector2(39f, 12f), new Vector2(42f, 7f)), Steam);
                    c.Draw(Ellipse(new Vector2(32f, 28f), new Vector2(17f, 9f)), Cream, Ink, 1.6f);
                    c.Draw(Ellipse(new Vector2(32f, 42f), new Vector2(23f, 12f)), WarmOrange, Ink, 1.8f);
                    c.Draw(Box(new Vector2(32f, 31f), new Vector2(24f, 4.5f), 4f), WarmLight, Ink, 1.6f);
                    break;

                case TownResourceType.CraftGoods:
                    c.Draw(Poly(new Vector2(32f, 30f), new Vector2(11f, 19f), new Vector2(11f, 41f)), Pink, Ink, 1.8f);
                    c.Draw(Poly(new Vector2(32f, 30f), new Vector2(53f, 19f), new Vector2(53f, 41f)), Pink, Ink, 1.8f);
                    c.Draw(Circle(new Vector2(32f, 30f), 6.5f), Honey, Ink, 1.6f);
                    c.Draw(Capsule(new Vector2(21f, 50f), new Vector2(43f, 50f), 2.2f), GoldShine, Ink, 1.4f);
                    c.Draw(Circle(new Vector2(32f, 30f), 2.2f), GoldShine);
                    break;

                case TownResourceType.BlindBox:
                    c.Draw(Box(new Vector2(32f, 41f), new Vector2(19f, 14f), 4f), Sky, Ink, 1.8f);
                    c.Draw(Box(new Vector2(32f, 25f), new Vector2(21f, 5f), 3f), SkyLight, Ink, 1.8f);
                    c.Draw(Box(new Vector2(32f, 41f), new Vector2(4f, 14f), 0.5f), Pink);
                    c.Draw(Box(new Vector2(32f, 25f), new Vector2(4f, 5f), 0.5f), Pink);
                    c.Draw(Ellipse(new Vector2(24f, 15f), new Vector2(8.5f, 5.5f)), Pink, Ink, 1.6f);
                    c.Draw(Ellipse(new Vector2(40f, 15f), new Vector2(8.5f, 5.5f)), Pink, Ink, 1.6f);
                    c.Draw(Circle(new Vector2(32f, 17f), 4.6f), PinkDark, Ink, 1.4f);
                    c.Draw(Star(new Vector2(32f, 44f), 7f, 3.2f, 5, -90f), GoldShine);
                    break;

                case TownResourceType.HappyHeart:
                    c.Draw(Heart(new Vector2(32f, 33f), 46f), Coral, CoralDark, 1.9f);
                    c.Draw(Capsule(new Vector2(22f, 26f), new Vector2(27f, 21f), 2.2f), Hex32("#FFC2B8"));
                    break;

                case TownResourceType.StainedGlass:
                    c.Draw(Circle(new Vector2(32f, 32f), 22f), Hex32("#4E607A"), Hex32("#2E3B4E"), 2.0f);
                    c.Draw(Circle(new Vector2(24f, 24f), 8f), Hex32("#6BE5F2"));
                    c.Draw(Circle(new Vector2(40f, 24f), 8f), Hex32("#FF8FB1"));
                    c.Draw(Circle(new Vector2(24f, 40f), 8f), Hex32("#FFD95A"));
                    c.Draw(Circle(new Vector2(40f, 40f), 8f), Hex32("#B088F9"));
                    c.Draw(Circle(new Vector2(32f, 32f), 6.5f), Hex32("#FFF7D6"), Hex32("#2E3B4E"), 1.2f);
                    break;

                case TownResourceType.FineComponent:
                    c.Draw(Circle(new Vector2(32f, 32f), 20f), Hex32("#E8B44C"), Hex32("#9E6D22"), 2.0f);
                    c.Draw(Circle(new Vector2(32f, 32f), 9f), Hex32("#FAF4E6"), Hex32("#9E6D22"), 1.8f);
                    c.Draw(Box(new Vector2(32f, 10f), new Vector2(4.5f, 4.5f), 1.5f), Hex32("#E8B44C"), Hex32("#9E6D22"), 1.2f);
                    c.Draw(Box(new Vector2(32f, 54f), new Vector2(4.5f, 4.5f), 1.5f), Hex32("#E8B44C"), Hex32("#9E6D22"), 1.2f);
                    c.Draw(Box(new Vector2(10f, 32f), new Vector2(4.5f, 4.5f), 1.5f), Hex32("#E8B44C"), Hex32("#9E6D22"), 1.2f);
                    c.Draw(Box(new Vector2(54f, 32f), new Vector2(4.5f, 4.5f), 1.5f), Hex32("#E8B44C"), Hex32("#9E6D22"), 1.2f);
                    break;

                case TownResourceType.FireworkPack:
                    c.Draw(Box(new Vector2(32f, 38f), new Vector2(10f, 14f), 3f), Hex32("#E85458"), Hex32("#962B30"), 1.8f);
                    c.Draw(Box(new Vector2(32f, 38f), new Vector2(10f, 3.5f), 1f), Hex32("#FFF3D1"));
                    c.Draw(Circle(new Vector2(32f, 20f), 11f), Hex32("#FFD44D"), Hex32("#B87B18"), 1.6f);
                    c.Draw(Circle(new Vector2(20f, 16f), 4f), Hex32("#76F0D8"));
                    c.Draw(Circle(new Vector2(45f, 17f), 4f), Hex32("#FF8FB1"));
                    break;

                case TownResourceType.CreamCake:
                    c.Draw(Box(new Vector2(32f, 40f), new Vector2(20f, 12f), 5f), Hex32("#FFF5DE"), Hex32("#C79E68"), 1.8f);
                    c.Draw(Box(new Vector2(32f, 31f), new Vector2(21f, 5.5f), 3.5f), Hex32("#FFB3C8"), Hex32("#D16686"), 1.5f);
                    c.Draw(Circle(new Vector2(32f, 20f), 7f), Hex32("#E63B4E"), Hex32("#8F1D2C"), 1.5f);
                    break;

                case TownResourceType.DeluxeBento:
                    c.Draw(Box(new Vector2(32f, 34f), new Vector2(22f, 17f), 5f), Hex32("#8A4E32"), Hex32("#4A2918"), 2.0f);
                    c.Draw(Box(new Vector2(32f, 34f), new Vector2(18f, 13f), 3f), Hex32("#FAF4E6"));
                    c.Draw(Circle(new Vector2(23f, 33f), 6.5f), Hex32("#FFD25A"));
                    c.Draw(Circle(new Vector2(39f, 31f), 6f), Hex32("#FF8CA8"));
                    c.Draw(Circle(new Vector2(39f, 40f), 5f), Hex32("#7AD674"));
                    break;
            }
        }

        private static void DrawUiIcon(IconCanvas c, CozyUiIconId id)
        {
            switch (id)
            {
                case CozyUiIconId.Star:
                    c.Draw(Star(new Vector2(32f, 33f), 24f, 10.5f, 5, -90f), Honey, HoneyDark, 1.9f);
                    c.Draw(Circle(new Vector2(27f, 29f), 3f), HoneyLight);
                    break;

                case CozyUiIconId.Population:
                    c.Draw(Capsule(new Vector2(32f, 24f), new Vector2(32f, 13f), 1.8f), Green);
                    c.Draw(Ellipse(new Vector2(25.5f, 11f), new Vector2(6.5f, 3.6f)), Green, GreenDark, 1.2f);
                    c.Draw(Ellipse(new Vector2(38.5f, 11f), new Vector2(6.5f, 3.6f)), Green, GreenDark, 1.2f);
                    c.Draw(Ellipse(new Vector2(32f, 40f), new Vector2(20f, 17f)), Cream, Ink, 1.9f);
                    c.Draw(Circle(new Vector2(25f, 38f), 2.2f), Ink);
                    c.Draw(Circle(new Vector2(39f, 38f), 2.2f), Ink);
                    c.Draw(Ellipse(new Vector2(19.5f, 44f), new Vector2(3.8f, 2.3f)), Pink);
                    c.Draw(Ellipse(new Vector2(44.5f, 44f), new Vector2(3.8f, 2.3f)), Pink);
                    break;

                case CozyUiIconId.Warehouse:
                    c.Draw(Box(new Vector2(32f, 40f), new Vector2(20f, 16f), 3f), Hex32("#F3E8D2"), Ink, 1.8f);
                    c.Draw(Poly(new Vector2(32f, 9f), new Vector2(9f, 26f), new Vector2(55f, 26f)), Terracotta, Ink, 1.8f);
                    c.Draw(Box(new Vector2(32f, 46f), new Vector2(9.5f, 10f), 2f), Wood, Ink, 1.6f);
                    c.Draw(Capsule(new Vector2(24f, 39f), new Vector2(40f, 53f), 1.1f), WoodDark);
                    c.Draw(Capsule(new Vector2(40f, 39f), new Vector2(24f, 53f), 1.1f), WoodDark);
                    break;

                case CozyUiIconId.Roster:
                    c.Draw(Box(new Vector2(32f, 33f), new Vector2(18f, 23f), 4f), Wood, Ink, 1.8f);
                    c.Draw(Box(new Vector2(32f, 35f), new Vector2(14f, 18f), 2f), Cream);
                    c.Draw(Box(new Vector2(32f, 11f), new Vector2(8f, 4.5f), 2f), StoneGray, Ink, 1.5f);
                    c.Draw(Capsule(new Vector2(24f, 28f), new Vector2(40f, 28f), 1.4f), Subtle);
                    c.Draw(Capsule(new Vector2(24f, 36f), new Vector2(40f, 36f), 1.4f), Subtle);
                    c.Draw(Capsule(new Vector2(24f, 44f), new Vector2(34f, 44f), 1.4f), Subtle);
                    break;

                case CozyUiIconId.Orders:
                    c.Draw(Box(new Vector2(30f, 32f), new Vector2(18f, 22f), 4f), Cream, Ink, 1.8f);
                    c.Draw(Capsule(new Vector2(20f, 25f), new Vector2(38f, 25f), 1.5f), Subtle);
                    c.Draw(Capsule(new Vector2(20f, 33f), new Vector2(38f, 33f), 1.5f), Subtle);
                    c.Draw(Capsule(new Vector2(20f, 41f), new Vector2(30f, 41f), 1.5f), Subtle);
                    c.Draw(Circle(new Vector2(46f, 46f), 11.5f), Green, GreenDark, 1.6f);
                    c.Draw(Polyline(1.9f, new Vector2(40.5f, 46f), new Vector2(44.5f, 50f), new Vector2(52f, 42f)), Cream);
                    break;

                case CozyUiIconId.Milestones:
                    c.Draw(Capsule(new Vector2(20f, 9f), new Vector2(20f, 55f), 2.3f), Wood, Ink, 1.5f);
                    c.Draw(Poly(new Vector2(22f, 9f), new Vector2(54f, 20f), new Vector2(22f, 31f)), Honey, Ink, 1.8f);
                    c.Draw(Box(new Vector2(20f, 56f), new Vector2(9f, 3.5f), 2f), WoodDark, Ink, 1.4f);
                    break;

                case CozyUiIconId.Gear:
                    var teeth = new List<Func<Vector2, float>> { Circle(new Vector2(32f, 32f), 16.5f) };
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 45f * Mathf.Deg2Rad;
                        teeth.Add(RotBox(
                            new Vector2(32f + Mathf.Cos(a) * 17.5f, 32f + Mathf.Sin(a) * 17.5f),
                            new Vector2(5.6f, 4.4f), 1.6f, i * 45f));
                    }

                    c.Draw(Union(teeth.ToArray()), Wood, Ink, 1.8f);
                    c.Erase(Circle(new Vector2(32f, 32f), 7f));
                    c.Draw(Ring(new Vector2(32f, 32f), 7.4f, 1.3f), Ink);
                    break;

                case CozyUiIconId.Close:
                    c.Draw(Union(
                        Capsule(new Vector2(20f, 20f), new Vector2(44f, 44f), 4f),
                        Capsule(new Vector2(44f, 20f), new Vector2(20f, 44f), 4f)), Cocoa, Ink, 1.2f);
                    break;

                case CozyUiIconId.Speed:
                    c.Draw(Capsule(new Vector2(8f, 25f), new Vector2(8f, 39f), 1.7f), GreenDark);
                    c.Draw(Poly(new Vector2(14f, 17f), new Vector2(33f, 32f), new Vector2(14f, 47f)), Green, GreenDark, 1.8f);
                    c.Draw(Poly(new Vector2(32f, 17f), new Vector2(51f, 32f), new Vector2(32f, 47f)), Green, GreenDark, 1.8f);
                    break;

                case CozyUiIconId.Lock:
                    c.Draw(Ring(new Vector2(32f, 25f), 10f, 3.3f), StoneGray, Ink, 1.4f);
                    c.Draw(Box(new Vector2(32f, 41f), new Vector2(17f, 13f), 5f), Honey, Ink, 1.8f);
                    c.Draw(Circle(new Vector2(32f, 38f), 3.4f), Cocoa);
                    c.Draw(Capsule(new Vector2(32f, 39f), new Vector2(32f, 46f), 1.9f), Cocoa);
                    break;

                case CozyUiIconId.BuildTab:
                    c.Draw(Capsule(new Vector2(17f, 51f), new Vector2(40f, 27f), 3.7f), Wood, Ink, 1.6f);
                    c.Draw(RotBox(new Vector2(41f, 26f), new Vector2(14f, 6.5f), 3f, 45f), StoneGray, Ink, 1.7f);
                    break;

                case CozyUiIconId.RoadTab:
                    c.Draw(Poly(new Vector2(23f, 8f), new Vector2(41f, 8f), new Vector2(54f, 56f), new Vector2(10f, 56f)), RoadGray, Ink, 1.8f);
                    c.Draw(Capsule(new Vector2(32f, 14f), new Vector2(32f, 22f), 1.9f), Cream);
                    c.Draw(Capsule(new Vector2(32f, 28f), new Vector2(32f, 36f), 1.9f), Cream);
                    c.Draw(Capsule(new Vector2(32f, 42f), new Vector2(32f, 50f), 1.9f), Cream);
                    break;

                case CozyUiIconId.DecorTab:
                    c.Draw(Capsule(new Vector2(32f, 32f), new Vector2(32f, 55f), 2.1f), GreenDark);
                    c.Draw(Ellipse(new Vector2(40f, 46f), new Vector2(7.5f, 3.8f)), Green, GreenDark, 1.2f);
                    var petals = new List<Func<Vector2, float>>();
                    for (int i = 0; i < 5; i++)
                    {
                        float a = (-90f + i * 72f) * Mathf.Deg2Rad;
                        petals.Add(Circle(new Vector2(32f + Mathf.Cos(a) * 9f, 24f + Mathf.Sin(a) * 9f), 8f));
                    }

                    c.Draw(Union(petals.ToArray()), Pink, Ink, 1.7f);
                    c.Draw(Circle(new Vector2(32f, 24f), 6f), Honey, HoneyDark, 1.4f);
                    break;

                case CozyUiIconId.GroundTab:
                    var tile = Box(new Vector2(32f, 32f), new Vector2(22f, 22f), 7f);
                    c.Draw(tile, Grass, Ink, 1.8f);
                    c.Draw(Intersect(tile, Box(new Vector2(32f, 49f), new Vector2(24f, 9f), 0f)), Soil);
                    c.Draw(Capsule(new Vector2(20f, 24f), new Vector2(20f, 17f), 1.5f), GreenDark);
                    c.Draw(Capsule(new Vector2(28f, 27f), new Vector2(28f, 19f), 1.5f), GreenDark);
                    c.Draw(Capsule(new Vector2(40f, 25f), new Vector2(40f, 18f), 1.5f), GreenDark);
                    break;

                case CozyUiIconId.ToolTab:
                    c.Draw(Capsule(new Vector2(18f, 49f), new Vector2(42f, 24f), 4.2f), StoneGray, StoneDark, 1.7f);
                    c.Draw(Circle(new Vector2(44f, 21f), 11.5f), StoneGray, StoneDark, 1.7f);
                    c.Erase(Circle(new Vector2(49f, 16f), 6f));
                    break;

                case CozyUiIconId.Check:
                    c.Draw(Polyline(3.8f, new Vector2(12f, 33f), new Vector2(26f, 47f), new Vector2(52f, 18f)), Ink);
                    break;

                case CozyUiIconId.SaveDisk:
                    c.Draw(Box(new Vector2(32f, 33f), new Vector2(21f, 20f), 4f), SaveBlue, Ink, 1.8f);
                    c.Draw(Box(new Vector2(32f, 44f), new Vector2(14f, 8f), 2f), Cream, Ink, 1.3f);
                    c.Draw(Box(new Vector2(35f, 18f), new Vector2(11f, 7f), 1.5f), StoneGray, Ink, 1.4f);
                    c.Draw(Box(new Vector2(40f, 18f), new Vector2(2.2f, 3.8f), 0.5f), Ink);
                    break;
            }
        }
    }

    /// <summary>Text fallback that mirrors its state into a stretched, non-raycast TMP child.</summary>
    internal sealed class CozySdfLabel : Text
    {
        private static readonly TextAlignmentOptions[] TmpAlignments =
        {
            TextAlignmentOptions.TopLeft, TextAlignmentOptions.Top, TextAlignmentOptions.TopRight,
            TextAlignmentOptions.Left, TextAlignmentOptions.Center, TextAlignmentOptions.Right,
            TextAlignmentOptions.BottomLeft, TextAlignmentOptions.Bottom, TextAlignmentOptions.BottomRight
        };

        private TMP_FontAsset _sdfFont;
        private TMP_FontAsset _boldSdfFont;
        private TMP_SpriteAsset _spriteAsset;
        private TextMeshProUGUI _tmp;
        private Material _outlineMaterial;
        private Color _outlineColor;
        private float _outlineThickness;
        private string _lastRawText;
        private string _lastDecoratedText;

        internal void Initialize(TMP_FontAsset font, TMP_FontAsset boldFont, TMP_SpriteAsset spriteAsset = null)
        {
            _sdfFont = font;
            _boldSdfFont = boldFont;
            _spriteAsset = spriteAsset;
            EnsureTmp();
            SetVerticesDirty();
        }

        internal bool SetSoftOutline(Color outlineColor, float thickness)
        {
            if (!EnsureTmp()) return false;
            _outlineColor = outlineColor;
            _outlineThickness = Mathf.Max(0f, thickness);
            ApplyOutline(_tmp.font);
            return true;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Canvas.willRenderCanvases += OnWillRenderCanvases;
            EnsureTmp();
            if (_tmp != null) _tmp.enabled = true;
        }

        protected override void OnDisable()
        {
            Canvas.willRenderCanvases -= OnWillRenderCanvases;
            if (_tmp != null) _tmp.enabled = false;
            base.OnDisable();
        }

        protected override void OnDestroy()
        {
            Canvas.willRenderCanvases -= OnWillRenderCanvases;
            ReleaseOutlineMaterial();
            if (_tmp != null && Application.isPlaying) Destroy(_tmp.gameObject);
            _tmp = null;
            base.OnDestroy();
        }

        public override void SetVerticesDirty()
        {
            base.SetVerticesDirty();
            SyncTmp();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            if (_tmp != null && _sdfFont != null)
            {
                SyncTmp();
                vh.Clear();
                return;
            }

            base.OnPopulateMesh(vh);
        }

        private void OnWillRenderCanvases()
        {
            if (_tmp != null) SyncTmp();
        }

        private bool EnsureTmp()
        {
            if (_tmp != null) return true;
            if (_sdfFont == null || Resources.Load<TMP_Settings>("TMP Settings") == null) return false;

            var go = new GameObject("SDF Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;

            _tmp = go.GetComponent<TextMeshProUGUI>();
            _tmp.font = _sdfFont;
            _tmp.raycastTarget = false;
            SyncTmp();
            return true;
        }

        private void SyncTmp()
        {
            if (_tmp == null || _sdfFont == null) return;
            bool bold = fontStyle == FontStyle.Bold || fontStyle == FontStyle.BoldAndItalic;
            TMP_FontAsset fontAsset = bold && _boldSdfFont != null ? _boldSdfFont : _sdfFont;
            if (_tmp.font != fontAsset)
            {
                _tmp.font = fontAsset;
                ApplyOutline(fontAsset);
            }
            if (_tmp.richText != supportRichText) _tmp.richText = supportRichText;
            if (_spriteAsset != null && _tmp.spriteAsset != _spriteAsset) _tmp.spriteAsset = _spriteAsset;

            string raw = text ?? string.Empty;
            string rendered = raw;
            if (supportRichText && _spriteAsset != null)
            {
                if (!string.Equals(raw, _lastRawText, StringComparison.Ordinal))
                {
                    _lastRawText = raw;
                    _lastDecoratedText = CozyUiTheme.DecorateResourceIcons(raw);
                }
                rendered = _lastDecoratedText ?? raw;
            }
            if (_tmp.text != rendered) _tmp.text = rendered;
            if (_tmp.enableAutoSizing != resizeTextForBestFit) _tmp.enableAutoSizing = resizeTextForBestFit;
            if (resizeTextForBestFit)
            {
                float minSize = Mathf.Max(6, resizeTextMinSize);
                float maxSize = Mathf.Max(minSize, resizeTextMaxSize > 0 ? resizeTextMaxSize : fontSize);
                if (!Mathf.Approximately(_tmp.fontSizeMin, minSize)) _tmp.fontSizeMin = minSize;
                if (!Mathf.Approximately(_tmp.fontSizeMax, maxSize)) _tmp.fontSizeMax = maxSize;
            }
            else if (!Mathf.Approximately(_tmp.fontSize, fontSize))
            {
                _tmp.fontSize = fontSize;
            }
            if (_tmp.color != color) _tmp.color = color;

            int anchor = (int)alignment;
            TextAlignmentOptions tmpAlignment = anchor >= 0 && anchor < TmpAlignments.Length
                ? TmpAlignments[anchor]
                : TextAlignmentOptions.Center;
            if (_tmp.alignment != tmpAlignment) _tmp.alignment = tmpAlignment;

            bool wrap = horizontalOverflow == HorizontalWrapMode.Wrap;
            if (_tmp.enableWordWrapping != wrap) _tmp.enableWordWrapping = wrap;

            TextOverflowModes overflow = verticalOverflow == VerticalWrapMode.Truncate
                ? TextOverflowModes.Truncate
                : TextOverflowModes.Overflow;
            if (_tmp.overflowMode != overflow) _tmp.overflowMode = overflow;

            FontStyles style = fontStyle == FontStyle.Italic || fontStyle == FontStyle.BoldAndItalic
                ? FontStyles.Italic : FontStyles.Normal;
            if (_tmp.fontStyle != style) _tmp.fontStyle = style;
        }

        private void ApplyOutline(TMP_FontAsset fontAsset)
        {
            ReleaseOutlineMaterial();
            if (_outlineThickness <= 0f || !fontAsset.material.HasProperty(ShaderUtilities.ID_OutlineWidth))
            {
                _tmp.fontSharedMaterial = fontAsset.material;
                return;
            }

            _outlineMaterial = new Material(fontAsset.material) { hideFlags = HideFlags.DontSave };
            _outlineMaterial.SetColor(ShaderUtilities.ID_OutlineColor, _outlineColor);
            _outlineMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, Mathf.Min(0.3f, _outlineThickness / 10f));
            _outlineMaterial.EnableKeyword("OUTLINE_ON");
            if (_outlineMaterial.HasProperty(ShaderUtilities.ID_UnderlayColor))
            {
                _outlineMaterial.SetColor(ShaderUtilities.ID_UnderlayColor, CozyUiTheme.ShadowBrown);
                _outlineMaterial.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.25f);
                _outlineMaterial.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.22f);
                _outlineMaterial.EnableKeyword("UNDERLAY_ON");
            }
            _tmp.fontSharedMaterial = _outlineMaterial;
            _tmp.UpdateMeshPadding();
        }

        private void ReleaseOutlineMaterial()
        {
            if (_outlineMaterial == null) return;
            if (Application.isPlaying) Destroy(_outlineMaterial);
            else DestroyImmediate(_outlineMaterial);
            _outlineMaterial = null;
        }
    }
}
