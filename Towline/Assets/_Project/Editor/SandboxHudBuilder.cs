using System.Collections.Generic;
using Towline.Combat;
using Towline.Core;
using Towline.Debugging;
using Towline.Flow;
using Towline.Sandbox;
using Towline.Screens;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Towline.EditorTools
{
    /// <summary>Builds everything on screen: controls and readouts during a round, and the menus around it.</summary>
    internal static class SandboxHudBuilder
    {
        public static void Build(
            SandboxController sandbox, WeaponComponent antiAir, WeaponComponent cannon, HealthComponent unit)
        {
            GameObject events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            events.transform.SetAsLastSibling();

            GameObject root = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            RectTransform round = ScreensBuilder.Screen(root.transform, "Round", null, GameState.Playing);
            RectTransform hurt = UiKit.Stretch(round, "DamageVignette");
            Image vignette = UiKit.Paint(hurt, BuilderAssets.UiSprite("Vignette"), Color.clear);

            AimLineComponent aimLine = UiKit.Stretch(round, "AimLine").gameObject.AddComponent<AimLineComponent>();
            aimLine.raycastTarget = false;
            BuilderAssets.Wire(aimLine, "weapon", antiAir);
            EnemyArrows(round, unit);
            Reticle(round, "CannonReticle", cannon, 8f, 10f);
            RectTransform touch = UiKit.Stretch(round, "TouchControls");
            BuilderAssets.Wire(root.AddComponent<DesktopInputComponent>(), "touchControls", touch.gameObject);
            Stick(touch, "MoveStick", UiKit.BottomLeft, new Vector2(170f, 170f), "DRIVE", TouchStickComponent.StickRole.Move);
            Stick(touch, "AimStick", UiKit.BottomRight, new Vector2(-170f, 170f), "AIM + FIRE", TouchStickComponent.StickRole.Aim);
            Text deployLabel = TouchButton(touch, "DeployButton", new Vector2(-170f, 370f), 140f, "DEPLOY");

            KeyHints(round);
            Accuracy(round, deployLabel);
            RoundReadouts(round, unit, vignette);
            DebugMenu(round, sandbox);
            ScreensBuilder.Build(root.transform);
        }

        private static void RoundReadouts(RectTransform round, HealthComponent unit, Image vignette)
        {
            UiKit.Icon(round, "Icon_Shield", UiKit.TopLeft, new Vector2(24f, -22f), 44f, Palette.Paper);
            Image armour = UiKit.Bar(round, "Armour", UiKit.TopLeft, new Vector2(74f, -26f), new Vector2(250f, 36f), Palette.Good);
            Text armourText = UiKit.Edged(UiKit.Label(armour.transform.parent.parent, "Value", UiKit.Middle, new Vector2(0f, 1f),
                new Vector2(200f, 36f), 20, TextAnchor.MiddleCenter), 1.5f);

            RectTransform clock = UiKit.Panel(round, "Timer", UiKit.Top, new Vector2(0f, -16f), new Vector2(196f, 66f));
            UiKit.Icon(clock, "Icon_Clock", UiKit.Left, new Vector2(18f, 1f), 36f, Palette.Accent);
            Text timer = UiKit.Label(clock, "Time", UiKit.Middle, new Vector2(24f, 1f), new Vector2(120f, 50f), 36, TextAnchor.MiddleCenter);

            Button pause = UiKit.Button(round, "Pause", UiKit.TopRight, new Vector2(-20f, -16f), new Vector2(66f, 66f), "", 0, "Button_Gold");
            UiKit.Icon(pause.transform, "Icon_Pause", UiKit.Middle, new Vector2(0f, 3f), 34f, Palette.Ink);
            RectTransform points = UiKit.Panel(round, "Score", UiKit.TopRight, new Vector2(-98f, -16f), new Vector2(190f, 66f));
            UiKit.Icon(points, "Icon_Star", UiKit.Left, new Vector2(16f, 2f), 38f, Palette.Accent);
            Text score = UiKit.Label(points, "Points", UiKit.Right, new Vector2(-20f, 1f), new Vector2(120f, 50f), 30, TextAnchor.MiddleRight);
            Text earned = UiKit.Edged(UiKit.Label(round, "Earned", UiKit.TopRight, new Vector2(-116f, -84f), new Vector2(160f, 36f), 26,
                TextAnchor.MiddleRight), 1.5f);

            Text banner = UiKit.Edged(UiKit.Label(round, "Banner", UiKit.Top, new Vector2(0f, -112f), new Vector2(700f, 70f), 60,
                TextAnchor.MiddleCenter), 3f);
            Text bannerHint = UiKit.Edged(UiKit.Label(round, "BannerHint", UiKit.Top, new Vector2(0f, -184f), new Vector2(700f, 30f), 22,
                TextAnchor.MiddleCenter), 1.5f);

            BuilderAssets.Wire(round.gameObject.AddComponent<RoundHudComponent>(),
                "unit", unit, "timerText", timer, "scoreText", score, "earnedText", earned, "armourFill", armour,
                "armourText", armourText, "bannerText", banner, "bannerHint", bannerHint,
                "damageVignette", vignette, "pauseButton", pause);
        }

        private static void EnemyArrows(RectTransform round, HealthComponent unit)
        {
            EnemyArrowsComponent arrows = UiKit.Stretch(round, "EnemyArrows").gameObject.AddComponent<EnemyArrowsComponent>();
            arrows.raycastTarget = false;
            BuilderAssets.Wire(arrows, "config", BuilderAssets.Config<EnemyArrowConfig>("Screens", "EnemyArrowConfig"),
                "unit", unit.transform);
        }

        private static void Accuracy(RectTransform round, Text deployLabel)
        {
            RectTransform panel = UiKit.Rect(round, "Accuracy", UiKit.TopLeft, new Vector2(24f, -74f), new Vector2(300f, 48f));
            UiKit.Icon(panel, "Icon_Target", UiKit.Left, new Vector2(4f, 0f), 36f, Palette.Paper);
            Image fill = UiKit.Bar(panel, "Track", UiKit.Left, new Vector2(50f, -13f), new Vector2(250f, 15f), Palette.Good);
            Text stance = UiKit.Edged(UiKit.Label(panel, "Stance", UiKit.Left, new Vector2(54f, 11f), new Vector2(160f, 24f), 18,
                TextAnchor.MiddleLeft), 1.5f);
            Text percent = UiKit.Edged(UiKit.Label(panel, "Percent", UiKit.Right, new Vector2(-4f, 11f), new Vector2(80f, 24f), 18,
                TextAnchor.MiddleRight), 1.5f);
            BuilderAssets.Wire(panel.gameObject.AddComponent<DebugOverlayComponent>(),
                "stanceText", stance, "accuracyText", percent, "accuracyFill", fill, "deployLabel", deployLabel);
        }

        private static void KeyHints(RectTransform round)
        {
            RectTransform hints = UiKit.Rect(round, "KeyHints", UiKit.Bottom, new Vector2(0f, 18f), new Vector2(690f, 40f));
            UiKit.Paint(hints, BuilderAssets.UiSprite("Pill", 20f), Palette.WithAlpha(Palette.Ink, 0.6f));
            Text label = UiKit.Label(hints, "Text", UiKit.Middle, Vector2.zero, new Vector2(680f, 40f), 17, TextAnchor.MiddleCenter);
            BuilderAssets.Wire(hints.gameObject.AddComponent<KeyHintsComponent>(), "label", label);
        }

        private static void DebugMenu(RectTransform round, SandboxController sandbox)
        {
            RectTransform menu = UiKit.Rect(round, "DebugMenu", UiKit.TopRight, new Vector2(-20f, -128f), new Vector2(330f, 440f));
            Button toggle = UiKit.Button(menu, "Toggle", UiKit.TopRight, Vector2.zero, new Vector2(92f, 44f), "TOOLS", 16);
            RectTransform panel = UiKit.Panel(menu, "Panel", UiKit.TopRight, new Vector2(0f, -50f), new Vector2(330f, 384f));

            Text stats = UiKit.Label(panel, "Stats", UiKit.TopLeft, new Vector2(16f, -12f), new Vector2(298f, 46f), 15, TextAnchor.MiddleLeft);
            Caption(panel, "Spawn a target", -64f);
            Button[] spawn = Grid(panel, -90f, "Board (1)", "Tank (2)", "Balloon (3)", "Plane (4)");
            Caption(panel, "Force accuracy", -198f);
            Button[] stances = Grid(panel, -224f, "Moving (F1)", "Idle (F2)", "Deployed (F3)", "Auto (F4)");
            Button reset = UiKit.Button(panel, "Reset", UiKit.TopLeft, new Vector2(14f, -328f), new Vector2(302f, 44f), "Reset unit and targets (R)", 15);

            // Closed at the start: on a landscape phone the open panel covers the weapon buttons.
            panel.gameObject.SetActive(false);
            BuilderAssets.Wire(menu.gameObject.AddComponent<DebugMenuComponent>(),
                "sandbox", sandbox, "panel", panel.gameObject, "toggleButton", toggle,
                "spawnButtons", spawn, "stanceButtons", stances, "resetButton", reset, "statsText", stats);
        }

        private static void Caption(Transform parent, string text, float y)
        {
            UiKit.Label(parent, text, UiKit.TopLeft, new Vector2(16f, y), new Vector2(298f, 24f), 15, TextAnchor.MiddleLeft, text);
        }

        private static Button[] Grid(Transform parent, float top, params string[] labels)
        {
            List<Button> buttons = new List<Button>();
            for (int i = 0; i < labels.Length; i++)
            {
                Vector2 position = new Vector2(14f + i % 2 * 153f, top - i / 2 * 48f);
                buttons.Add(UiKit.Button(parent, labels[i], UiKit.TopLeft, position, new Vector2(149f, 46f), labels[i], 15));
            }

            return buttons.ToArray();
        }

        private static void Stick(
            Transform parent, string name, Vector2 anchor, Vector2 position, string caption, TouchStickComponent.StickRole role)
        {
            RectTransform pad = UiKit.Rect(parent, name, anchor, position, new Vector2(240f, 240f));
            UiKit.Paint(pad, BuilderAssets.UiSprite("Stick"), Color.white, true);
            pad.pivot = UiKit.Middle;
            pad.anchoredPosition = position;
            RectTransform knob = UiKit.Rect(pad, "Knob", UiKit.Middle, Vector2.zero, new Vector2(104f, 104f));
            UiKit.Paint(knob, BuilderAssets.UiSprite("Knob"), Color.white);
            UiKit.Label(pad, "Caption", UiKit.Middle, new Vector2(0f, -138f), new Vector2(220f, 26f), 17, TextAnchor.MiddleCenter, caption);
            BuilderAssets.Wire(pad.gameObject.AddComponent<TouchStickComponent>(), "role", role, "knob", knob, "radius", 80f);
        }

        private static Text TouchButton(Transform parent, string name, Vector2 position, float size, string caption)
        {
            RectTransform rect = UiKit.Rect(parent, name, UiKit.BottomRight, position, Vector2.one * size);
            UiKit.Paint(rect, BuilderAssets.UiSprite("Round_Gold"), Color.white, true);
            rect.pivot = UiKit.Middle;
            rect.anchoredPosition = position;
            rect.gameObject.AddComponent<TouchButtonComponent>();
            return UiKit.Label(rect, "Label", UiKit.Middle, new Vector2(0f, 4f), new Vector2(size, 30f), 20, TextAnchor.MiddleCenter, caption, true);
        }

        private static void Reticle(Transform parent, string name, WeaponComponent weapon, float gap, float length)
        {
            RectTransform root = UiKit.Rect(parent, name, UiKit.Middle, Vector2.zero, Vector2.zero);
            List<RectTransform> ticks = new List<RectTransform>();
            List<Graphic> graphics = new List<Graphic>();
            for (int i = 0; i < 4; i++)
            {
                bool level = i % 2 == 0;
                RectTransform tick = UiKit.Rect(
                    root, "Tick" + i, UiKit.Middle, Vector2.zero, level ? new Vector2(length, 5f) : new Vector2(5f, length));
                tick.pivot = level ? new Vector2(i == 0 ? 0f : 1f, 0.5f) : new Vector2(0.5f, i == 1 ? 0f : 1f);
                ticks.Add(tick);
                Mark(tick, null, graphics);
            }

            Mark(UiKit.Rect(root, "Dot", UiKit.Middle, Vector2.zero, new Vector2(7f, 7f)), BuilderAssets.PuffSprite(), graphics);
            BuilderAssets.Wire(root.gameObject.AddComponent<ReticleComponent>(),
                "weapon", weapon, "ticks", ticks.ToArray(), "graphics", graphics.ToArray(), "minimumGap", gap);
        }

        private static void Mark(RectTransform rect, Sprite sprite, List<Graphic> graphics)
        {
            graphics.Add(UiKit.Paint(rect, sprite, Palette.Paper));
            rect.gameObject.AddComponent<Outline>().effectColor = Palette.WithAlpha(Palette.Ink, 0.8f);
        }
    }
}
