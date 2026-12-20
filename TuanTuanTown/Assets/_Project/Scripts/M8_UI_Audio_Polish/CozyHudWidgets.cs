using System;
using TuanTuanTown.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TuanTuanTown.UIAudioPolish
{
    /// <summary>
    /// Phase 3B shared HUD widgets composed on top of <see cref="CozyUiTheme"/>.
    ///
    /// The HUD (S7 and later screens) positions every widget explicitly, so these factories take an
    /// anchor / pivot / anchored position instead of the centered rects used by the theme helpers.
    /// Only Unity UI types, <see cref="CozyUiIconSetSO"/> and plain delegates are used here: this file
    /// never references an upper layer (controller, catalog, economy ...), so any assembly that
    /// references <c>TuanTuanTown.UIAudioPolish</c> can compose the same cozy pieces.
    ///
    /// Convention used by the HUD callers: <c>position.y</c> is negative when the element sits below
    /// the anchor line (top-anchored layouts), and <see cref="TopLeft"/> pivot placements keep the
    /// 9-slice rounded corners pixel exact at any size.
    /// </summary>
    public static class CozyHudWidgets
    {
        public static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        public static readonly Vector2 TopRight = new Vector2(1f, 1f);
        public static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        public static readonly Vector2 BottomLeft = new Vector2(0f, 0f);
        public static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
        public static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        // ---------------------------------------------------------------------------------------
        // Rects
        // ---------------------------------------------------------------------------------------

        public static RectTransform CreateRect(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var go = new GameObject(string.IsNullOrEmpty(name) ? "CozyHud" : name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            rect.localScale = Vector3.one;
            return rect;
        }

        /// <summary>Full-stretch container (used for layers that must cover the whole canvas).</summary>
        public static RectTransform CreateStretched(Transform parent, string name, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            var go = new GameObject(string.IsNullOrEmpty(name) ? "CozyHud" : name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = Center;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
            rect.localScale = Vector3.one;
            return rect;
        }

        // ---------------------------------------------------------------------------------------
        // Surfaces (all real 9-slice sprites from CozyUiTheme)
        // ---------------------------------------------------------------------------------------

        public static Image Sliced(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pivot,
            Vector2 position, Vector2 size, Color tint, bool shadow, bool raycast)
        {
            RectTransform rect = CreateRect(parent, name, anchor, pivot, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = tint;
            image.raycastTarget = raycast;
            if (shadow) CozyUiTheme.AttachShadow(rect.gameObject);
            return image;
        }

        /// <summary>Cream panel with soft wood border and light shadow.</summary>
        public static Image Panel(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size,
            Color? tint = null, bool shadow = true, bool raycast = true)
        {
            bool cream = !tint.HasValue || tint.Value == CozyUiTheme.PanelCream;
            return Sliced(parent, name, JournalUi.Art(cream ? "paper" : "flat"), anchor, pivot, position, size,
                cream ? Color.white : tint.Value, shadow, raycast);
        }

        /// <summary>Inner rounded card (lighter border, no shadow by default).</summary>
        public static Image Card(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size,
            Color? tint = null, bool shadow = false, bool raycast = false)
        {
            return Sliced(parent, name, JournalUi.Art("flat"), anchor, pivot, position, size,
                tint ?? CozyUiTheme.CardCream, shadow, raycast);
        }

        /// <summary>Capsule pill whose two ends stay perfect half circles at the requested height.</summary>
        public static Image Pill(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size,
            Color? tint = null, bool shadow = false, bool raycast = false)
        {
            return Sliced(parent, name, JournalUi.Art("flat"), anchor, pivot, position, size,
                tint ?? CozyUiTheme.CardCream, shadow, raycast);
        }

        /// <summary>Perfect circle badge (close buttons, gear, +/- steppers, lock badges).</summary>
        public static Image Circle(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, float diameter,
            Color? tint = null, bool shadow = false, bool raycast = false)
        {
            return Sliced(parent, name, JournalUi.Art("flat"), anchor, pivot, position,
                new Vector2(diameter, diameter), tint ?? CozyUiTheme.CardCream, shadow, raycast);
        }

        /// <summary>Full-screen warm scrim that catches pointer events outside the dialog.</summary>
        public static RectTransform ModalScrim(Transform parent, string name, Action onBackdropClick = null)
        {
            RectTransform rect = CreateStretched(parent, name);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = CozyUiTheme.ScrimWarm;
            image.raycastTarget = true;
            if (onBackdropClick != null)
            {
                var trigger = rect.gameObject.AddComponent<EventTrigger>();
                var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
                click.callback.AddListener(data =>
                {
                    if (data is PointerEventData pointer && pointer.button == PointerEventData.InputButton.Left &&
                        pointer.pointerPressRaycast.gameObject == image.gameObject &&
                        pointer.pointerCurrentRaycast.gameObject == image.gameObject)
                        onBackdropClick();
                });
                trigger.triggers.Add(click);
            }
            return rect;
        }

        /// <summary>Inset ribbon header with a warm trim and an optional close button.</summary>
        public static RectTransform RibbonHeader(Transform parent, string title, float width, float height,
            Action onClose, CozyUiIconSetSO iconSet, Color? bgTint = null)
        {
            Image ribbon = Card(parent, "Header", TopLeft, TopLeft, new Vector2(10f, -10f),
                new Vector2(width, height), bgTint ?? Color.clear);
            RectTransform rect = ribbon.rectTransform;
            Pill(rect, "RibbonTrim", BottomCenter, BottomCenter, new Vector2(0f, 2f),
                new Vector2(width - 28f, 1f), CozyUiTheme.PillDivider);
            Label(rect, "Title", title, TopLeft, TopLeft, new Vector2(16f, 0f), new Vector2(width - 64f, height),
                18, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleLeft, true, iconSet);
            if (onClose != null)
            {
                var close = JournalUi.Button(rect, "Close", onClose, width - 38, (height - 30) * .5f, 30, 30);
                JournalUi.Icon(close.transform, "x", 6, 6, 18, JournalUi.Ink);
            }
            return rect;
        }

        // ---------------------------------------------------------------------------------------
        // Text and icons (never raycast targets)
        // ---------------------------------------------------------------------------------------

        public static Text Label(Transform parent, string name, string content, Vector2 anchor, Vector2 pivot,
            Vector2 position, Vector2 size, int fontSize, Color color, TextAnchor alignment = TextAnchor.MiddleLeft,
            bool bold = false, CozyUiIconSetSO iconSet = null, bool wrap = false)
        {
            RectTransform rect = CreateRect(parent, name, anchor, pivot, position, size);
            var text = CozyUiTheme.AddLabelText(rect.gameObject, iconSet);
            text.font = CozyUiTheme.GetCozyFont(iconSet);
            text.fontSize = fontSize;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.color = color;
            text.alignment = alignment;
            text.text = content ?? string.Empty;
            text.raycastTarget = false;
            text.supportRichText = true;
            text.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            text.verticalOverflow = wrap ? VerticalWrapMode.Truncate : VerticalWrapMode.Overflow;
            return text;
        }

        /// <summary>Adds or updates a cream-style outline on a legacy or SDF label.</summary>
        public static void AddTextOutline(Text text, Color outlineColor, float thickness = 1.6f)
        {
            if (text == null) return;
            if (text is CozySdfLabel label && label.SetSoftOutline(outlineColor, thickness)) return;

            var outline = text.GetComponent<Outline>();
            if (outline == null) outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = outlineColor;
            outline.effectDistance = Vector2.one * Mathf.Max(0f, thickness);
        }

        /// <summary>Aspect preserving, non blocking icon. A null sprite falls back to the theme SDF glyph.</summary>
        public static Image Icon(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pivot,
            Vector2 position, float size, Color? tint = null)
        {
            RectTransform rect = CreateRect(parent, name, anchor, pivot, position, new Vector2(size, size));
            var image = rect.gameObject.AddComponent<Image>();
            CozyUiTheme.StyleIconImage(image, sprite, tint ?? Color.white);
            return image;
        }

        /// <summary>Transparent hit area (hover / click) that never draws anything.</summary>
        public static Image HitArea(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            RectTransform rect = CreateRect(parent, name, anchor, pivot, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0f);
            image.raycastTarget = true;
            return image;
        }

        // ---------------------------------------------------------------------------------------
        // Buttons
        // ---------------------------------------------------------------------------------------

        /// <summary>Adds a Button (once) to a rect that already owns a Graphic and applies the cozy tint.</summary>
        public static Button AttachButton(RectTransform rect, Action onClick, Color tint)
        {
            if (rect == null) return null;
            var button = rect.gameObject.GetComponent<Button>();
            if (button == null)
            {
                button = rect.gameObject.AddComponent<Button>();
                button.targetGraphic = rect.GetComponent<Graphic>();
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.transition = Selectable.Transition.ColorTint;
            }

            if (onClick != null) button.onClick.AddListener(() =>
            {
                EventBus.Publish(new UiButtonClickAudioEvent());
                onClick();
            });
            if (rect.GetComponent<CozyButtonJuice>() == null) rect.gameObject.AddComponent<CozyButtonJuice>();
            SetButtonTint(button, tint);
            return button;
        }

        /// <summary>Re-tints a button while keeping the hover / press / disabled derivation of the theme.</summary>
        public static void SetButtonTint(Button button, Color tint)
        {
            if (button == null) return;
            var block = button.colors;
            block.normalColor = tint;
            block.highlightedColor = Color.Lerp(tint, Color.white, 0.5f);
            block.selectedColor = block.highlightedColor;
            block.pressedColor = Color.Lerp(tint, CozyUiTheme.InkText, 0.18f);
            block.disabledColor = new Color(tint.r * 0.85f, tint.g * 0.85f, tint.b * 0.85f, 0.55f);
            block.colorMultiplier = 1f;
            block.fadeDuration = 0.12f;
            button.colors = block;
            if (button.targetGraphic != null) button.targetGraphic.color = Color.white;
        }

        /// <summary>Capsule button with an optional leading icon and a bold centered label.</summary>
        public static Button IconPillButton(Transform parent, string name, string label, Sprite icon, Vector2 anchor, Vector2 pivot,
            Vector2 position, Vector2 size, Action onClick, CozyUiIconSetSO iconSet = null, int fontSize = 13,
            Color? tint = null, float iconSize = 18f)
        {
            Color color = tint ?? CozyUiTheme.CardCream;
            Image background = Pill(parent, name, anchor, pivot, position, size, color, false, true);
            RectTransform rect = (RectTransform)background.transform;
            Button button = AttachButton(rect, onClick, color);

            float textLeft = 4f;
            if (icon != null)
            {
                Icon(rect, "Icon", icon, TopLeft, TopLeft, new Vector2(6f, -(size.y - iconSize) * 0.5f), iconSize);
                textLeft = 6f + iconSize + 2f;
            }

            Label(rect, "Label", label, TopLeft, TopLeft, new Vector2(textLeft, 0f),
                new Vector2(Mathf.Max(8f, size.x - textLeft - 4f), size.y), fontSize, CozyUiTheme.InkText,
                TextAnchor.MiddleCenter, true, iconSet);
            return button;
        }

        /// <summary>Round icon button (gear, close, +/- steppers).</summary>
        public static Button CircleIconButton(Transform parent, string name, Sprite icon, Vector2 anchor, Vector2 pivot,
            Vector2 position, float diameter, Action onClick, CozyUiIconSetSO iconSet = null, Color? tint = null, float iconScale = 0.5f)
        {
            Color color = tint ?? CozyUiTheme.CardCream;
            Image background = Circle(parent, name, anchor, pivot, position, diameter, color, true, true);
            RectTransform rect = (RectTransform)background.transform;
            Button button = AttachButton(rect, onClick, color);

            float iconSize = diameter * iconScale;
            if (icon != null)
                Icon(rect, "Icon", icon, Center, Center, Vector2.zero, iconSize);
            else
                Label(rect, "Glyph", "\u00D7", Center, Center, Vector2.zero, new Vector2(diameter, diameter),
                    Mathf.RoundToInt(diameter * 0.62f), CozyUiTheme.HeaderCocoa, TextAnchor.MiddleCenter, true, iconSet);
            return button;
        }

        /// <summary>Round button with a single bold glyph (used for the - / + steppers).</summary>
        public static Button CircleGlyphButton(Transform parent, string name, string glyph, Vector2 anchor, Vector2 pivot,
            Vector2 position, float diameter, Action onClick, CozyUiIconSetSO iconSet = null, Color? tint = null)
        {
            Color color = tint ?? CozyUiTheme.CardCream;
            Image background = Circle(parent, name, anchor, pivot, position, diameter, color, true, true);
            RectTransform rect = (RectTransform)background.transform;
            Button button = AttachButton(rect, onClick, color);
            Label(rect, "Glyph", glyph, Center, Center, Vector2.zero, new Vector2(diameter, diameter),
                Mathf.RoundToInt(diameter * 0.6f), CozyUiTheme.InkText, TextAnchor.MiddleCenter, true, iconSet);
            return button;
        }

        // ---------------------------------------------------------------------------------------
        // Slider (real uGUI Slider driving the fill / handle rects)
        // ---------------------------------------------------------------------------------------

        public static Slider CreateSlider(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size,
            float value, Action<float> onChanged, Color? fillTint = null)
        {
            Image track = Pill(parent, name, anchor, pivot, position, size, CozyUiTheme.SoftRecess, false, true);
            RectTransform trackRect = (RectTransform)track.transform;

            RectTransform fillArea = CreateStretched(trackRect, "FillArea", 3f, 3f, 3f, 3f);
            Image fill = Sliced(fillArea, "Fill", CozyUiTheme.GetCapsuleSprite(Mathf.Max(4f, size.y - 6f)),
                Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(size.x, size.y - 6f),
                fillTint ?? CozyUiTheme.HighlightHoney, false, false);
            RectTransform fillRect = (RectTransform)fill.transform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            // The Slider drives the anchors of both rects: the fill becomes (0,0)-(value,1) and the handle
            // (value,0)-(value,1), so the handle lives in a full height area and keeps its width through sizeDelta.
            RectTransform handleArea = CreateStretched(trackRect, "HandleArea");
            float diameter = size.y + 2f;
            Image handle = Circle(handleArea, "Handle", new Vector2(0f, 0.5f), Center, Vector2.zero, diameter,
                CozyUiTheme.PanelCream, true, true);
            RectTransform handleRect = (RectTransform)handle.transform;
            handleRect.sizeDelta = new Vector2(diameter, diameter - size.y);

            var slider = trackRect.gameObject.AddComponent<UnityEngine.UI.Slider>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = handle;
            slider.SetValueWithoutNotify(Mathf.Clamp01(value));
            if (onChanged != null) slider.onValueChanged.AddListener(v => onChanged(v));
            return slider;
        }
    }

    [DisallowMultipleComponent]
    public sealed class CozyButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private Button _button;
        private Vector3 _restScale;
        private float _scale = 1f;
        private bool _hovered;
        private bool _pressed;

        private void OnEnable()
        {
            _button = GetComponent<Button>();
            _restScale = transform.localScale;
        }

        private void OnDisable()
        {
            if (_scale != 1f) transform.localScale = _restScale;
            _scale = 1f;
            _hovered = false;
            _pressed = false;
        }

        private void Update()
        {
            bool interactable = _button == null || (_button.isActiveAndEnabled && _button.IsInteractable());
            if (!interactable) _pressed = false;
            float target = interactable && _hovered ? (_pressed ? 0.96f : 1.035f) : 1f;
            if (Mathf.Approximately(_scale, target)) return;

            _scale = Mathf.MoveTowards(_scale, target, Time.unscaledDeltaTime * 0.75f);
            transform.localScale = new Vector3(_restScale.x * _scale, _restScale.y * _scale, _restScale.z);
        }

        public void OnPointerEnter(PointerEventData eventData) => _hovered = true;
        public void OnPointerExit(PointerEventData eventData) => _hovered = false;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) _pressed = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) _pressed = false;
        }
    }

    /// <summary>
    /// Pointer enter / exit relay so any rect can drive a tooltip without the owner implementing
    /// the event interfaces itself. Only delegates cross the boundary.
    /// </summary>
    public sealed class CozyHoverRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Action OnEnter;
        public Action OnExit;

        public void OnPointerEnter(PointerEventData eventData) => OnEnter?.Invoke();

        public void OnPointerExit(PointerEventData eventData) => OnExit?.Invoke();

        private void OnDisable() => OnExit?.Invoke();
    }

    /// <summary>
    /// Jitter-free uGUI <see cref="ScrollRect"/> replacement for both horizontal and vertical lists:
    /// * Handles mouse wheel smoothly on horizontal-only lists (mapping vertical wheel to X) AND vertical-only lists.
    /// * Early-exits when already at a boundary and scrolling further past it (zero edge twitching).
    /// * Clamps content immediately during drag and inertial deceleration so edges stay rock-solid.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CozyScrollRect : ScrollRect
    {
        public float WheelStepPixels = 102f;
        public float WheelSmoothRate = 18f;

        private bool _wheelSmoothing;
        private bool _isDragging;
        private Vector2 _targetPos;

        public void ResetScrollImmediate()
        {
            _wheelSmoothing = false;
            StopMovement();
            if (content != null)
            {
                content.anchoredPosition = Vector2.zero;
                _targetPos = Vector2.zero;
            }
        }

        public override void OnScroll(PointerEventData data)
        {
            if (!IsActive() || content == null || viewport == null) return;

            if (horizontal && !vertical)
            {
                float maxOffset = content.rect.width - viewport.rect.width;
                if (maxOffset <= 1f) return;

                float delta = Mathf.Abs(data.scrollDelta.x) > Mathf.Abs(data.scrollDelta.y)
                    ? -data.scrollDelta.x
                    : data.scrollDelta.y;
                if (Mathf.Approximately(delta, 0f)) return;

                float currentX = _wheelSmoothing ? _targetPos.x : content.anchoredPosition.x;
                float clampedCurrent = Mathf.Clamp(currentX, -maxOffset, 0f);
                float nextX = Mathf.Clamp(clampedCurrent + delta * WheelStepPixels, -maxOffset, 0f);
                if (Mathf.Abs(nextX - clampedCurrent) < 0.05f)
                {
                    ClampContentImmediate();
                    return;
                }

                velocity = Vector2.zero;
                _targetPos = new Vector2(nextX, content.anchoredPosition.y);
                _wheelSmoothing = true;
                return;
            }

            if (vertical && !horizontal)
            {
                float maxOffset = content.rect.height - viewport.rect.height;
                if (maxOffset <= 1f) return;

                float delta = -data.scrollDelta.y;
                if (Mathf.Approximately(delta, 0f)) return;

                float currentY = _wheelSmoothing ? _targetPos.y : content.anchoredPosition.y;
                float clampedCurrent = Mathf.Clamp(currentY, 0f, maxOffset);
                float nextY = Mathf.Clamp(clampedCurrent + delta * WheelStepPixels, 0f, maxOffset);
                if (Mathf.Abs(nextY - clampedCurrent) < 0.05f)
                {
                    ClampContentImmediate();
                    return;
                }

                velocity = Vector2.zero;
                _targetPos = new Vector2(content.anchoredPosition.x, nextY);
                _wheelSmoothing = true;
                return;
            }

            base.OnScroll(data);
            ClampContentImmediate();
        }

        public override void OnBeginDrag(PointerEventData eventData)
        {
            _wheelSmoothing = false;
            _isDragging = true;
            base.OnBeginDrag(eventData);
        }

        public override void OnDrag(PointerEventData eventData)
        {
            base.OnDrag(eventData);
            ClampContentImmediate();
        }

        public override void OnEndDrag(PointerEventData eventData)
        {
            _isDragging = false;
            base.OnEndDrag(eventData);
            ClampContentImmediate();
        }

        protected override void LateUpdate()
        {
            if (_wheelSmoothing && !_isDragging && content != null && viewport != null)
            {
                Vector2 pos = content.anchoredPosition;
                Vector2 target = ClampToBounds(_targetPos);
                _targetPos = target;

                float t = 1f - Mathf.Exp(-WheelSmoothRate * Time.unscaledDeltaTime);
                if (horizontal && !vertical)
                {
                    pos.x = Mathf.Lerp(pos.x, target.x, t);
                    if (Mathf.Abs(pos.x - target.x) < 0.25f)
                    {
                        pos.x = target.x;
                        _wheelSmoothing = false;
                    }
                }
                else if (vertical && !horizontal)
                {
                    pos.y = Mathf.Lerp(pos.y, target.y, t);
                    if (Mathf.Abs(pos.y - target.y) < 0.25f)
                    {
                        pos.y = target.y;
                        _wheelSmoothing = false;
                    }
                }

                content.anchoredPosition = ClampToBounds(pos);
                velocity = Vector2.zero;
            }

            base.LateUpdate();
            ClampContentImmediate();
        }

        private Vector2 ClampToBounds(Vector2 pos)
        {
            if (content == null || viewport == null) return pos;
            if (horizontal)
            {
                float maxX = Mathf.Max(0f, content.rect.width - viewport.rect.width);
                pos.x = Mathf.Clamp(pos.x, -maxX, 0f);
            }
            if (vertical)
            {
                float maxY = Mathf.Max(0f, content.rect.height - viewport.rect.height);
                pos.y = Mathf.Clamp(pos.y, 0f, maxY);
            }
            return pos;
        }

        private void ClampContentImmediate()
        {
            if (content == null || viewport == null) return;
            Vector2 pos = content.anchoredPosition;
            Vector2 clamped = ClampToBounds(pos);
            if (!Mathf.Approximately(clamped.x, pos.x))
            {
                pos.x = clamped.x;
                velocity = new Vector2(0f, velocity.y);
            }
            if (!Mathf.Approximately(clamped.y, pos.y))
            {
                pos.y = clamped.y;
                velocity = new Vector2(velocity.x, 0f);
            }
            content.anchoredPosition = pos;
        }
    }
}
