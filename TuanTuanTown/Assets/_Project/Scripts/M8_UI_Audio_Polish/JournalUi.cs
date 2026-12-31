using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TuanTuanTown.UIAudioPolish
{
    // Shared paper, illustration and lettering primitives for the release HUD.
    public static class JournalUi
    {
        static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        public static readonly Color Ink = CozyUiTheme.FromHex("#583821");
        public static readonly Color Mint = CozyUiTheme.FromHex("#28765F");
        public static readonly Color Sand = CozyUiTheme.FromHex("#F5EBD9");
        public static readonly Color Honey = CozyUiTheme.FromHex("#FFC960");
        public static readonly Vector2 TL = new Vector2(0, 1);
        public static float Scale => Mathf.Min(1.25f, 100f / TownAudioSettings.UiScalePercent);

        public static readonly Color Muted = CozyUiTheme.FromHex("#88674E");
        public static readonly Color Leaf = CozyUiTheme.FromHex("#E2F1DF");
        public static readonly Color Peach = CozyUiTheme.FromHex("#FFE5CB");
        public static readonly Color Coral = CozyUiTheme.FromHex("#B44B37");
        public static readonly string[] Plants = { "art_leaf", "art_clover", "art_daisy", "art_mushroom", "res_Strawberry", "art_sunflower" };
        public const float PageWidth = 472f;
        public const float PageHeight = 478f;

        public static void Bookmark(RectTransform page, string key)
        {
            var header = page.Find("Header") as RectTransform;
            if (header == null) return;
            var title = header.Find("Title") as RectTransform;
            title.anchoredPosition = new Vector2(44, 0);
            title.sizeDelta = new Vector2(header.sizeDelta.x - 86, header.sizeDelta.y);
            Icon(header, key, 6, (header.sizeDelta.y - 31) / 2, 31);
            Icon(page, "tape", page.sizeDelta.x * .61f, -26, 53).rectTransform.localRotation = Quaternion.Euler(0, 0, -6);
        }

        public static Text Heading(RectTransform root, CozyUiIconSetSO icons, string art, string title, Action close, bool hasSubtitle = true)
        {
            float width = root.sizeDelta.x;
            Icon(root, art, 19, 13, 47);
            Text(root, icons, title, 76, hasSubtitle ? 8 : 17, width - 148, hasSubtitle ? 31 : 34, 21, Ink, TextAnchor.MiddleLeft);
            var sub = Text(root, icons, "", 77, 37, width - 137, 21, 13, Muted, TextAnchor.MiddleLeft, false);
            if (!hasSubtitle) sub.gameObject.SetActive(false);
            Icon(root, "tape", width * .56f, -30, 62).rectTransform.localRotation = Quaternion.Euler(0, 0, -6);
            var button = Button(root, "关闭", close, width - 51, 17, 34, 34);
            Icon(button.transform, "x", 7, 7, 20, Ink);
            return sub;
        }

        public static Button ActionButton(Transform parent, CozyUiIconSetSO icons, string title, Action action,
            float x, float y, float w, float h, bool primary = false, int size = 14)
        {
            var b = Button(parent, title, action, x, y, w, h, primary ? Mint : Sand);
            Text(b.transform, icons, title, 0, 0, w, h, size, primary ? Color.white : Ink);
            return b;
        }

        public static void Select(Button b, bool active)
        {
            Tint(b, active ? Mint : Sand);
            b.GetComponentInChildren<Text>().color = active ? Color.white : Ink;
        }

        public static Image Tile(Transform parent, string name, float x, float y, float w, float h, Color tint)
        {
            Image tile = Box(parent, name, "flat", x, y, w, h);
            tile.color = tint;
            return tile;
        }

        public static Sprite Resource(TownResourceType type, CozyUiIconSetSO icons)
        {
            return CozyUiTheme.GetResourceIcon(icons, type);
        }

        public static CozyScrollRect List(RectTransform parent, string name, float x, float y, float w, float h,
            float step, out Scrollbar scrollbar)
        {
            var view = CozyHudWidgets.HitArea(parent, name, TL, TL, new Vector2(x, -y), new Vector2(w, h)).rectTransform;
            view.gameObject.AddComponent<RectMask2D>();
            var list = view.gameObject.AddComponent<CozyScrollRect>();
            list.viewport = view;
            list.content = CozyHudWidgets.CreateRect(view, name + "内容", TL, TL, Vector2.zero, view.sizeDelta);
            list.horizontal = false;
            list.vertical = true;
            list.movementType = ScrollRect.MovementType.Clamped;
            list.decelerationRate = .08f;
            list.WheelStepPixels = step;
            var track = Tile(parent, "滚动条", x + w + 4, y, 5, h, Sand);
            track.raycastTarget = true;
            var area = CozyHudWidgets.CreateStretched(track.rectTransform, "滑动区");
            var thumb = Box(area, "滑块", "flat", 0, 0, 0, 0, true);
            thumb.color = CozyUiTheme.FromHex("#83B9A1");
            scrollbar = track.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect = thumb.rectTransform;
            scrollbar.targetGraphic = thumb;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            list.verticalScrollbar = scrollbar;
            return list;
        }

        public static Sprite Art(string key)
        {
            if (Sprites.TryGetValue(key, out Sprite result) && result != null) return result;
            Texture2D tex = Resources.Load<Texture2D>(key == "snow" ? "Festival/D_Wish_Snow" : "CreamJournal/" + key);
            if (tex == null) return null;
            int border = key == "paper" ? 96 : key == "flat" || key == "card" || key == "selected" ? 46 : 0;
            result = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * .5f,
                border == 0 ? 100 : 400, 0, SpriteMeshType.FullRect,
                border == 0 ? Vector4.zero : new Vector4(border, key == "paper" ? 108 : border, border, border));
            result.name = key;
            Sprites[key] = result;
            return result;
        }

        public static Image Box(Transform parent, string name, string key, float x, float y, float w, float h,
            bool hit = false, Vector2? anchor = null)
        {
            var a = anchor ?? TL;
            var rect = CozyHudWidgets.CreateRect(parent, name, a, a, new Vector2(x, -y), new Vector2(w, h));
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = Art(key);
            if (image.sprite != null && image.sprite.border != Vector4.zero) image.type = Image.Type.Sliced;
            image.raycastTarget = hit;
            return image;
        }

        public static Image Icon(Transform parent, string key, float x, float y, float size, Color? tint = null)
        {
            Image icon = Box(parent, key, key, x, y, size, size);
            icon.color = tint ?? Color.white;
            return icon;
        }

        public static Text Text(Transform parent, CozyUiIconSetSO icons, string title,
            float x, float y, float w, float h, int size, Color? color = null,
            TextAnchor align = TextAnchor.MiddleCenter, bool bold = true)
        {
            return CozyHudWidgets.Label(parent, "文字", title, TL, TL, new Vector2(x, -y),
                new Vector2(w, h), size, color ?? Ink, align, bold, icons);
        }

        public static Button Button(Transform parent, string name, Action action, float x, float y, float w, float h,
            Color? tint = null, string key = "flat")
        {
            var box = Box(parent, name, key, x, y, w, h, true);
            var button = CozyHudWidgets.AttachButton(box.rectTransform, action, tint ?? Sand);
            Tint(button, tint ?? Sand);
            return button;
        }

        public static void Tint(Button button, Color color)
        {
            var colors = button.colors;
            colors.normalColor = colors.selectedColor = color;
            colors.highlightedColor = color.a < .1f ? Sand : Color.Lerp(color, Honey, .22f);
            colors.pressedColor = Color.Lerp(colors.highlightedColor, Ink, .14f);
            colors.disabledColor = new Color(.85f, .78f, .69f, .25f);
            button.colors = colors;
            if (!Application.isPlaying) button.targetGraphic.canvasRenderer.SetColor(color);
        }
    }
}
