using TuanTuanTown.Core;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TuanTuanTown.Sandbox.S6
{
    /// <summary>
    /// Phase 3B-2: cozy theme helpers shared by the HUD partials. Every widget is created through the committed
    /// <see cref="CozyUiTheme"/> factories (cream / cocoa / honey 9-slice sprites, soft shadows, cozy font) and
    /// then positioned with the helpers below. Decorative labels and icons never eat clicks.
    /// </summary>
    public partial class TownMvpHud
    {
        /// <summary>The four resources shown in the top-center block (icons + numbers).</summary>
        private static readonly TownResourceType[] HudResourceTypes =
        {
            TownResourceType.Wood,
            TownResourceType.Wheat,
            TownResourceType.Bread,
            TownResourceType.Gold
        };

        private static Color ToastWarningText => CozyUiTheme.FromHex("#FFD2C7");
        private static Color PopupGoodText => CozyUiTheme.FromHex("#FFE9A8");

        private Text _tooltipTitle;
        private Text _tooltipBody;
        private RectTransform _tooltipAnchor;
        private int _tooltipResource = -1;

        // ---------------------------------------------------------------------
        // Geometry
        // ---------------------------------------------------------------------

        private static void PlaceTopLeft(RectTransform rt, float x, float y, float w, float h)
        {
            if (rt == null) return;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            rt.localScale = Vector3.one;
        }

        private static void PlaceAnchored(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            if (rt == null) return;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            rt.localScale = Vector3.one;
        }

        private static Color ToUiColor(Color authored)
        {
            return QualitySettings.activeColorSpace == ColorSpace.Linear ? authored.linear : authored;
        }

        // ---------------------------------------------------------------------
        // Widget factories
        // ---------------------------------------------------------------------

        private Text MakeText(Transform parent, string name, string text, int fontSize, Color color, TextAnchor align, bool outline = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = _font != null ? _font : CozyUiTheme.GetCozyFont(_iconSet);
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (outline)
            {
                var o = go.AddComponent<Outline>();
                o.effectColor = new Color(CozyUiTheme.InkText.r, CozyUiTheme.InkText.g, CozyUiTheme.InkText.b, 0.92f);
                o.effectDistance = new Vector2(1.6f, -1.6f);
            }

            return t;
        }

        /// <summary>Cozy label placed from the parent's top-left corner (non-raycast, overflow-safe).</summary>
        private Text Label(Transform parent, string name, string content, float x, float y, float w, float h,
            int fontSize, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            Text text = CozyUiTheme.MakeLabel(parent, name, content, new Vector2(w, h), fontSize, color, anchor, style, _iconSet);
            PlaceTopLeft(text.rectTransform, x, y, w, h);
            return text;
        }

        /// <summary>Wrapping variant used for multi-line info blocks.</summary>
        private Text WrappedLabel(Transform parent, string name, string content, float x, float y, float w, float h,
            int fontSize, Color color, TextAnchor anchor = TextAnchor.UpperLeft, FontStyle style = FontStyle.Normal)
        {
            Text text = Label(parent, name, content, x, y, w, h, fontSize, color, anchor, style);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private Image SolidImage(Transform parent, string name, Color color, float x, float y, float w, float h, bool raycast = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            PlaceTopLeft(img.rectTransform, x, y, w, h);
            return img;
        }

        /// <summary>Soft 1px divider used inside panels (never eats clicks).</summary>
        private Image Divider(Transform parent, float x, float y, float w)
        {
            return SolidImage(parent, "Divider", CozyUiTheme.PillDivider, x, y, w, 1f);
        }

        private Button CozyButton(Transform parent, string name, string label, float x, float y, float w, float h,
            Color tint, int fontSize, System.Action onClick, Color? textColor = null)
        {
            Button button = CozyUiTheme.MakeButton(parent, name, label, new Vector2(w, h), tint, fontSize,
                textColor ?? CozyUiTheme.InkText, onClick, _iconSet);
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            PlaceTopLeft(button.GetComponent<RectTransform>(), x, y, w, h);
            return button;
        }

        /// <summary>Round icon button (circle badge + icon), used for close / gear / +/- / per-row actions.</summary>
        private Button CircleIconButton(Transform parent, string name, Sprite icon, float x, float y, float size,
            Color tint, System.Action onClick, float iconScale = 0.56f)
        {
            Image badge = CozyUiTheme.MakeCircleBadge(parent, name, size, tint, shadow: false, raycastTarget: true);
            RectTransform rect = badge.rectTransform;
            PlaceTopLeft(rect, x, y, size, size);

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = badge;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = TintBlock(tint);
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            if (onClick != null) button.onClick.AddListener(() => onClick());

            if (icon != null)
            {
                Image img = CozyUiTheme.MakeIcon(rect, "Icon", icon, size * iconScale);
                img.rectTransform.anchoredPosition = Vector2.zero;
            }

            return button;
        }

        /// <summary>Round button with a centered glyph (used for + / - / variant letters).</summary>
        private Button CircleGlyphButton(Transform parent, string name, string glyph, float x, float y, float size,
            Color tint, System.Action onClick, Color? glyphColor = null)
        {
            Button button = CircleIconButton(parent, name, null, x, y, size, tint, onClick);
            Text text = Label(button.GetComponent<RectTransform>(), "Glyph", glyph, 0f, 0f, size, size,
                Mathf.RoundToInt(size * 0.6f), glyphColor ?? CozyUiTheme.InkText, TextAnchor.MiddleCenter, FontStyle.Bold);
            text.raycastTarget = false;
            return button;
        }

        /// <summary>Capsule button with an optional leading icon and a bold label.</summary>
        private Button ChipButton(Transform parent, string name, Sprite icon, string label, float x, float y, float w, float h,
            Color tint, int fontSize, System.Action onClick)
        {
            Image bg = CozyUiTheme.MakePill(parent, name, new Vector2(w, h), tint, shadow: false, raycastTarget: true);
            RectTransform rect = bg.rectTransform;
            PlaceTopLeft(rect, x, y, w, h);

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = TintBlock(tint);
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            if (onClick != null) button.onClick.AddListener(() => onClick());

            float textX = 6f;
            if (icon != null)
            {
                float iconSize = Mathf.Min(h * 0.62f, 22f);
                Image img = CozyUiTheme.MakeIcon(rect, "Icon", icon, iconSize);
                PlaceTopLeft(img.rectTransform, 8f, (h - iconSize) * 0.5f, iconSize, iconSize);
                textX = 8f + iconSize + 4f;
            }

            Text text = Label(rect, "Label", label, textX, 0f, Mathf.Max(8f, w - textX - 6f), h, fontSize,
                CozyUiTheme.InkText, TextAnchor.MiddleCenter, FontStyle.Bold);
            text.name = "Label";
            return button;
        }

        private static ColorBlock TintBlock(Color normal)
        {
            Color hover = Color.Lerp(normal, Color.white, 0.45f);
            return new ColorBlock
            {
                normalColor = normal,
                highlightedColor = hover,
                selectedColor = hover,
                pressedColor = Color.Lerp(normal, CozyUiTheme.InkText, 0.16f),
                disabledColor = new Color(normal.r * 0.8f, normal.g * 0.8f, normal.b * 0.8f, 0.6f),
                colorMultiplier = 1f,
                fadeDuration = 0.12f
            };
        }

        /// <summary>Updates both the ColorBlock and the current graphic so the tint changes immediately.</summary>
        private static void SetTint(Button button, Color normal)
        {
            if (button == null) return;
            button.colors = TintBlock(normal);
            if (button.targetGraphic != null) button.targetGraphic.color = normal;
        }

        private static void SetTint(Image image, Color color)
        {
            if (image != null) image.color = color;
        }

        private static void AddPointerHandlers(GameObject go, System.Action onEnter, System.Action onExit)
        {
            if (go == null) return;
            var trigger = go.GetComponent<EventTrigger>();
            if (trigger == null) trigger = go.AddComponent<EventTrigger>();
            if (trigger.triggers == null) trigger.triggers = new System.Collections.Generic.List<EventTrigger.Entry>(2);

            if (onEnter != null)
            {
                var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                enter.callback.AddListener(_ => onEnter());
                trigger.triggers.Add(enter);
            }

            if (onExit != null)
            {
                var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
                exit.callback.AddListener(_ => onExit());
                trigger.triggers.Add(exit);
            }
        }

        // ---------------------------------------------------------------------
        // Tooltip
        // ---------------------------------------------------------------------

        private void BuildTooltip(Transform parent)
        {
            Image panel = CozyUiTheme.MakePanel(parent, "Tooltip", new Vector2(240f, 104f), CozyUiTheme.PanelCream, shadow: true, raycastTarget: true);
            _tooltip = panel.rectTransform;
            _tooltip.anchorMin = new Vector2(0f, 1f);
            _tooltip.anchorMax = new Vector2(0f, 1f);
            _tooltip.pivot = new Vector2(0f, 1f);
            _tooltip.anchoredPosition = new Vector2(-4000f, 4000f);

            _tooltipTitle = Label(_tooltip, "Title", "", 12f, 8f, 216f, 22f, 15, CozyUiTheme.InkText, TextAnchor.MiddleLeft, FontStyle.Bold);
            Divider(_tooltip, 12f, 32f, 216f);
            _tooltipBody = WrappedLabel(_tooltip, "Body", "", 12f, 38f, 216f, 58f, 12, CozyUiTheme.SubtleText);
            _tooltipBody.verticalOverflow = VerticalWrapMode.Overflow;

            _tooltip.gameObject.SetActive(false);
        }

        private void ShowResourceTooltip(RectTransform anchor, int resourceIndex)
        {
            if (_tooltip == null) return;
            _tooltipAnchor = anchor;
            _tooltipResource = resourceIndex;
            _tooltip.gameObject.SetActive(true);
            RefreshResourceTooltip();
            PlaceTooltipBelow(anchor);
        }

        private void ShowInfoTooltip(RectTransform anchor, string title, string body)
        {
            if (_tooltip == null) return;
            _tooltipAnchor = anchor;
            _tooltipResource = -1;
            _tooltipTitle.text = title ?? string.Empty;
            _tooltipBody.text = body ?? string.Empty;
            _tooltip.gameObject.SetActive(true);
            PlaceTooltipBelow(anchor);
        }

        private void HideTooltip()
        {
            _tooltipResource = -1;
            _tooltipAnchor = null;
            if (_tooltip != null && _tooltip.gameObject.activeSelf) _tooltip.gameObject.SetActive(false);
        }

        private void TickTooltip()
        {
            if (_tooltip == null || !_tooltip.gameObject.activeSelf) return;
            if (_tooltipResource >= 0) RefreshResourceTooltip();
            if (_tooltipAnchor != null && _tooltipAnchor.gameObject.activeInHierarchy) PlaceTooltipBelow(_tooltipAnchor);
            else HideTooltip();
        }

        private void RefreshResourceTooltip()
        {
            var eco = _ctrl != null ? _ctrl.Economy : null;
            int index = _tooltipResource;
            if (eco == null || index < 0 || index >= HudResourceTypes.Length) return;

            var type = HudResourceTypes[index];
            int amount = eco.GetAmount(type);
            int capacity = eco.GetCapacity(type);
            int produced = eco.Inventory != null ? eco.Inventory.GetTotalProduced(type) : 0;
            int consumed = eco.Inventory != null ? eco.Inventory.GetTotalConsumed(type) : 0;

            _tooltipTitle.text = ResourceAmount.GetDisplayName(type);

            _sb.Length = 0;
            _sb.Append("当前 ").Append(amount).Append(" / 容量 ").Append(capacity).Append('\n');
            if (_netValid)
            {
                float rate = _netRatePerMinute[index];
                _sb.Append("净产耗 ").Append(rate >= 0f ? "+" : "").Append(rate.ToString("0.0")).Append(" /分\n");
            }
            else
            {
                _sb.Append("净产耗 统计中…\n");
            }

            _sb.Append("累计产 ").Append(produced).Append(" · 累计耗 ").Append(consumed);
            _tooltipBody.text = _sb.ToString();
        }

        private void PlaceTooltipBelow(RectTransform anchor)
        {
            if (_tooltip == null || anchor == null || _canvasRect == null) return;
            var cam = _canvas != null ? _canvas.worldCamera : null;

            anchor.GetWorldCorners(_cornerScratch);
            Vector3 bottomLeft = _cornerScratch[0];
            Vector2 local;
            if (cam != null)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _canvasRect, cam.WorldToScreenPoint(bottomLeft), cam, out local);
            }
            else
            {
                local = new Vector2(bottomLeft.x, bottomLeft.y);
            }

            Vector2 canvasSize = _canvasRect.rect.size;
            Vector2 tip = _tooltip.sizeDelta;
            float x = local.x + canvasSize.x * 0.5f;
            float y = local.y - canvasSize.y * 0.5f - 6f;

            x = Mathf.Clamp(x, 8f, Mathf.Max(8f, canvasSize.x - tip.x - 8f));
            y = Mathf.Clamp(y, -Mathf.Max(8f, canvasSize.y - tip.y - 8f), -8f);
            _tooltip.anchoredPosition = new Vector2(x, y);
        }
    }
}
