using Towline.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.EditorTools
{
    /// <summary>The few building blocks every screen is made of.</summary>
    internal static class UiKit
    {
        public static readonly Vector2 BottomLeft = new Vector2(0f, 0f);
        public static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
        public static readonly Vector2 BottomRight = new Vector2(1f, 0f);
        public static readonly Vector2 Left = new Vector2(0f, 0.5f);
        public static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);
        public static readonly Vector2 Right = new Vector2(1f, 0.5f);
        public static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        public static readonly Vector2 Top = new Vector2(0.5f, 1f);
        public static readonly Vector2 TopRight = new Vector2(1f, 1f);

        /// <summary>An object with its anchor and pivot at the same spot of its parent.</summary>
        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        /// <summary>An object as large as its parent.</summary>
        public static RectTransform Stretch(Transform parent, string name, float inset = 0f)
        {
            RectTransform rect = Rect(parent, name, Middle, Vector2.zero, Vector2.zero);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = Vector2.one * -inset;
            return rect;
        }

        public static Image Paint(RectTransform rect, Sprite sprite, Color color, bool blocksTouch = false)
        {
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sprite != null && sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
            image.raycastTarget = blocksTouch;
            return image;
        }

        public static RectTransform Panel(
            Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, string sprite = "Panel")
        {
            RectTransform rect = Rect(parent, name, anchor, position, size);
            Paint(rect, BuilderAssets.UiSprite(sprite, 30f), Color.white, true);
            return rect;
        }

        public static RectTransform Icon(
            Transform parent, string name, Vector2 anchor, Vector2 position, float size, Color color)
        {
            RectTransform rect = Rect(parent, name, anchor, position, Vector2.one * size);
            Paint(rect, BuilderAssets.UiSprite(name), color);
            return rect;
        }

        public static Text Label(
            Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, int fontSize,
            TextAnchor align, string text = "", bool dark = false)
        {
            RectTransform rect = Rect(parent, name, anchor, position, size);
            Text label = rect.gameObject.AddComponent<Text>();
            label.font = BuilderAssets.UiFont();
            label.fontSize = fontSize;
            label.alignment = align;
            label.color = dark ? Palette.Ink : Palette.Paper;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.text = text;
            return label;
        }

        /// <summary>Dark edge so large words read over the live game.</summary>
        public static Text Edged(Text label, float thickness)
        {
            Outline outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = Palette.Ink;
            outline.effectDistance = new Vector2(thickness, -thickness);
            Shadow shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Palette.Ink;
            shadow.effectDistance = new Vector2(0f, -thickness * 2f);
            return label;
        }

        public static Button Button(
            Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, string text, int fontSize,
            string sprite = "Button_Paper")
        {
            RectTransform rect = Panel(parent, name, anchor, position, size, sprite);
            Button button = rect.gameObject.AddComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1f, 1f, 0.92f);
            colors.pressedColor = new Color(0.82f, 0.78f, 0.7f);
            button.colors = colors;
            if (text.Length > 0)
            {
                Label(rect, "Label", Middle, new Vector2(0f, 3f), size, fontSize, TextAnchor.MiddleCenter, text, true);
            }

            return button;
        }

        /// <summary>A bar that fills from the left. Move the fill's right anchor to change it.</summary>
        public static Image Bar(
            Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color fill)
        {
            RectTransform track = Rect(parent, name, anchor, position, size);
            Sprite pill = BuilderAssets.UiSprite("Pill", 20f);
            Image back = Paint(track, pill, Palette.Ink);
            back.pixelsPerUnitMultiplier = 48f / size.y;
            RectTransform inside = Stretch(track, "Inside", size.y * 0.16f);
            Image image = Paint(Stretch(inside, "Fill"), pill, fill);
            image.pixelsPerUnitMultiplier = 64f / size.y;
            return image;
        }
    }
}
