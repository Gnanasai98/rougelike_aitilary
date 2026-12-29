using Towline.Levels;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.EditorTools
{
    /// <summary>Adds the movement to the levels' screens.</summary>
    internal static class LevelMotionBuilder
    {
        /// <summary>Every button gives way under the finger.</summary>
        public static void PressableButtons(Transform hud)
        {
            foreach (Button button in hud.GetComponentsInChildren<Button>(true))
            {
                // Grows and shrinks round its middle, wherever it is anchored.
                RectTransform rect = (RectTransform)button.transform;
                Vector2 shift = Vector2.Scale(UiKit.Middle - rect.pivot, rect.sizeDelta);
                rect.pivot = UiKit.Middle;
                rect.anchoredPosition += shift;
                button.gameObject.AddComponent<UiPressComponent>();
            }
        }

        public static void Entrance(RectTransform rect, float delay, Vector3 from)
        {
            BuilderAssets.Wire(rect.gameObject.AddComponent<UiEntranceComponent>(), "delay", delay, "from", from);
        }

        public static void Idle(RectTransform rect, float floatDistance, float breath, float tilt, float period)
        {
            BuilderAssets.Wire(rect.gameObject.AddComponent<UiIdleComponent>(),
                "floatDistance", floatDistance, "breath", breath, "tiltDegrees", tilt, "period", period);
        }

        public static void Turning(RectTransform rect, float degreesPerSecond)
        {
            BuilderAssets.Wire(rect.gameObject.AddComponent<UiIdleComponent>(), "turnDegreesPerSecond", degreesPerSecond);
        }

        public static void Shine(Button button)
        {
            RectTransform window = UiKit.Stretch(button.transform, "Shine", 9f);
            window.gameObject.AddComponent<RectMask2D>();
            RectTransform band = UiKit.Rect(window, "Band", UiKit.Middle, new Vector2(-2000f, 0f), new Vector2(90f, 160f));
            UiKit.Paint(band, BuilderAssets.UiSprite("Shine"), new Color(1f, 1f, 1f, 0.55f));
            BuilderAssets.Wire(window.gameObject.AddComponent<UiShineComponent>(), "band", band);
        }

        public static UiConfettiComponent Confetti(RectTransform parent, Vector2 anchor, Vector2 position, float speed = 950f)
        {
            RectTransform rect = UiKit.Rect(parent, "Confetti", anchor, position, Vector2.zero);
            UiConfettiComponent confetti = rect.gameObject.AddComponent<UiConfettiComponent>();
            confetti.raycastTarget = false;
            BuilderAssets.Wire(confetti, "speed", speed);
            return confetti;
        }
    }
}
