using Towline.Core;
using Towline.Flow;
using Towline.Screens;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.EditorTools
{
    /// <summary>Builds the splash, home, pause, result and settings screens.</summary>
    internal static class ScreensBuilder
    {
        private static readonly Vector2 WideButton = new Vector2(300f, 72f);

        public static void Build(Transform canvas)
        {
            RectTransform home = Screen(canvas, "Home", null, GameState.Home);
            RectTransform pause = Screen(canvas, "Paused", "Shade", GameState.Paused);
            RectTransform result = Screen(canvas, "Result", "Shade", GameState.Result);
            SettingsScreenComponent settings = Settings(canvas);
            Home(home, settings);
            Pause(pause, settings);
            Result(result);
            Splash(Screen(canvas, "Splash", null, GameState.Splash));
        }

        /// <summary>A full-size layer that fades in for the given states.</summary>
        public static RectTransform Screen(Transform canvas, string name, string shade, params GameState[] states)
        {
            RectTransform screen = UiKit.Stretch(canvas, name);
            screen.gameObject.AddComponent<CanvasGroup>();
            if (shade != null)
            {
                UiKit.Paint(UiKit.Stretch(screen, shade), null, Palette.WithAlpha(Palette.Ink, 0.62f), true);
            }

            BuilderAssets.Wire(screen.gameObject.AddComponent<ScreenComponent>(), "states", states);
            return screen;
        }

        private static void Splash(RectTransform screen)
        {
            UiKit.Paint(UiKit.Stretch(screen, "Sky"), null, new Color(0.17f, 0.55f, 0.69f), true);
            RectTransform picture = UiKit.Rect(screen, "Picture", UiKit.Middle, Vector2.zero, new Vector2(1920f, 1080f));
            UiKit.Paint(picture, BuilderAssets.UiSprite("Splash"), Color.white);
            AspectRatioFitter fitter = picture.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 1920f / 1080f;
            RectTransform logo = Logo(screen, new Vector2(0f, -130f), 760f);
            Image fill = UiKit.Bar(screen, "Loading", UiKit.Bottom, new Vector2(0f, 34f), new Vector2(420f, 28f), Palette.Accent);
            BuilderAssets.Wire(screen.gameObject.AddComponent<SplashScreenComponent>(), "logo", logo, "fill", fill.rectTransform);
        }

        private static void Home(RectTransform screen, SettingsScreenComponent settings)
        {
            UiKit.Paint(UiKit.Stretch(screen, "Edges"), BuilderAssets.UiSprite("Vignette"), Palette.WithAlpha(Palette.Ink, 0.75f));
            Logo(screen, new Vector2(0f, -120f), 640f);
            UiKit.Edged(UiKit.Label(screen, "Tagline", UiKit.Top, new Vector2(0f, -214f), new Vector2(700f, 30f), 22, TextAnchor.MiddleCenter,
                "Tow it. Plant it. Hold the island."), 1.5f);

            Button play = UiKit.Button(screen, "Play", UiKit.Bottom, new Vector2(0f, 118f), new Vector2(340f, 108f), "PLAY", 52, "Button_Gold");
            play.GetComponent<RectTransform>().pivot = UiKit.Middle;
            play.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 172f);
            RectTransform best = UiKit.Panel(screen, "Best", UiKit.Bottom, new Vector2(0f, 36f), new Vector2(290f, 58f));
            UiKit.Icon(best, "Icon_Star", UiKit.Left, new Vector2(18f, 2f), 32f, Palette.Accent);
            Text bestText = UiKit.Label(best, "Score", UiKit.Middle, new Vector2(18f, 1f), new Vector2(230f, 40f), 21, TextAnchor.MiddleCenter);
            Button gear = UiKit.Button(screen, "Settings", UiKit.TopRight, new Vector2(-22f, -22f), new Vector2(76f, 76f), "", 0);
            UiKit.Icon(gear.transform, "Icon_Gear", UiKit.Middle, new Vector2(0f, 3f), 44f, Palette.Ink);
            BuilderAssets.Wire(screen.gameObject.AddComponent<HomeScreenComponent>(),
                "playButton", play, "settingsButton", gear, "bestText", bestText, "settings", settings);
        }

        private static void Pause(RectTransform screen, SettingsScreenComponent settings)
        {
            RectTransform card = Card(screen, new Vector2(420f, 486f), "PAUSED");
            Button resume = UiKit.Button(card, "Resume", UiKit.Top, new Vector2(0f, -114f), WideButton, "RESUME", 28, "Button_Gold");
            Button restart = UiKit.Button(card, "Restart", UiKit.Top, new Vector2(0f, -200f), WideButton, "RESTART", 24);
            Button options = UiKit.Button(card, "Settings", UiKit.Top, new Vector2(0f, -286f), WideButton, "SETTINGS", 24);
            Button home = UiKit.Button(card, "Home", UiKit.Top, new Vector2(0f, -372f), WideButton, "HOME", 24);
            BuilderAssets.Wire(screen.gameObject.AddComponent<PauseScreenComponent>(),
                "resumeButton", resume, "restartButton", restart, "settingsButton", options, "homeButton", home,
                "settings", settings);
        }

        private static void Result(RectTransform screen)
        {
            RectTransform card = Card(screen, new Vector2(620f, 440f), null);
            Text title = UiKit.Edged(UiKit.Label(screen, "Title", UiKit.Top, new Vector2(0f, -46f), new Vector2(900f, 90f), 74,
                TextAnchor.MiddleCenter), 3.5f);
            card.anchoredPosition = new Vector2(0f, -40f);
            Text subtitle = UiKit.Label(card, "Subtitle", UiKit.Top, new Vector2(0f, -26f), new Vector2(560f, 34f), 21, TextAnchor.MiddleCenter, "", true);
            UiKit.Label(card, "ScoreCaption", UiKit.Top, new Vector2(0f, -76f), new Vector2(300f, 26f), 18, TextAnchor.MiddleCenter, "SCORE", true);
            Text score = UiKit.Label(card, "Score", UiKit.Top, new Vector2(0f, -100f), new Vector2(400f, 84f), 72, TextAnchor.MiddleCenter, "", true);
            RectTransform badge = UiKit.Panel(card, "NewBest", UiKit.TopRight, new Vector2(-24f, -96f), new Vector2(150f, 56f), "Button_Green");
            UiKit.Label(badge, "Label", UiKit.Middle, new Vector2(0f, 3f), new Vector2(150f, 40f), 19, TextAnchor.MiddleCenter, "NEW BEST", true);

            Text kills = Stat(card, "KILLS", -190f);
            Text time = Stat(card, "TIME", 0f);
            Text best = Stat(card, "BEST", 190f);
            Button home = UiKit.Button(card, "Home", UiKit.Bottom, new Vector2(-172f, 26f), new Vector2(210f, 80f), "HOME", 26);
            Button again = UiKit.Button(card, "Again", UiKit.Bottom, new Vector2(110f, 26f), new Vector2(330f, 80f), "PLAY AGAIN", 30, "Button_Gold");
            BuilderAssets.Wire(screen.gameObject.AddComponent<ResultScreenComponent>(),
                "titleText", title, "subtitleText", subtitle, "scoreText", score, "killsText", kills, "timeText", time,
                "bestText", best, "newBest", badge.gameObject, "againButton", again, "homeButton", home);
        }

        private static Text Stat(Transform card, string caption, float x)
        {
            RectTransform box = UiKit.Panel(card, caption, UiKit.Top, new Vector2(x, -204f), new Vector2(176f, 100f));
            UiKit.Label(box, "Caption", UiKit.Top, new Vector2(0f, -14f), new Vector2(160f, 22f), 15, TextAnchor.MiddleCenter, caption).color = Palette.Accent;
            return UiKit.Label(box, "Value", UiKit.Bottom, new Vector2(0f, 16f), new Vector2(160f, 44f), 32, TextAnchor.MiddleCenter);
        }

        private static SettingsScreenComponent Settings(Transform canvas)
        {
            RectTransform root = UiKit.Stretch(canvas, "Settings");
            RectTransform window = UiKit.Stretch(root, "Window");
            UiKit.Paint(UiKit.Stretch(window, "Shade"), null, Palette.WithAlpha(Palette.Ink, 0.62f), true);
            RectTransform card = Card(window, new Vector2(700f, 500f), "SETTINGS");
            Button close = UiKit.Button(card, "Close", UiKit.TopRight, new Vector2(-20f, -20f), new Vector2(66f, 66f), "X", 28, "Button_Red");

            Row(card, "Artillery stand", -124f);
            Button automatic = UiKit.Button(card, "Automatic", UiKit.TopRight, new Vector2(-206f, -112f), new Vector2(168f, 66f), "AUTO", 22, "Button_Gold");
            Button hold = UiKit.Button(card, "Hold", UiKit.TopRight, new Vector2(-34f, -112f), new Vector2(168f, 66f), "HOLD", 22, "Button_Gold");
            Text hint = UiKit.Label(card, "Hint", UiKit.TopLeft, new Vector2(40f, -186f), new Vector2(620f, 60f), 18, TextAnchor.UpperLeft, "", true);
            hint.color = Palette.WithAlpha(Palette.Ink, 0.75f);
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            Row(card, "Screen shake", -268f);
            Button shake = UiKit.Button(card, "Shake", UiKit.TopRight, new Vector2(-34f, -256f), new Vector2(168f, 66f), "ON", 22, "Button_Gold");
            Row(card, "Key hints", -352f);
            Button hints = UiKit.Button(card, "Hints", UiKit.TopRight, new Vector2(-34f, -340f), new Vector2(168f, 66f), "ON", 22, "Button_Gold");

            SettingsScreenComponent settings = root.gameObject.AddComponent<SettingsScreenComponent>();
            BuilderAssets.Wire(settings, "window", window.gameObject, "deployModes", new Object[] { automatic, hold },
                "deployHint", hint, "shakeButton", shake, "hintsButton", hints, "closeButton", close);
            return settings;
        }

        private static void Row(Transform card, string caption, float y)
        {
            UiKit.Label(card, caption, UiKit.TopLeft, new Vector2(40f, y), new Vector2(300f, 44f), 26, TextAnchor.MiddleLeft, caption, true);
        }

        private static RectTransform Card(RectTransform screen, Vector2 size, string title)
        {
            RectTransform card = UiKit.Panel(screen, "Card", UiKit.Middle, Vector2.zero, size, "Card");
            if (title != null)
            {
                UiKit.Label(card, "Title", UiKit.Top, new Vector2(0f, -28f), new Vector2(size.x, 60f), 44, TextAnchor.MiddleCenter, title, true);
            }

            if (screen.TryGetComponent(out ScreenComponent fade))
            {
                BuilderAssets.Wire(fade, "card", card);
            }

            return card;
        }

        private static RectTransform Logo(Transform screen, Vector2 position, float width)
        {
            RectTransform logo = UiKit.Rect(screen, "Logo", UiKit.Top, position, new Vector2(width, width * 300f / 1100f));
            logo.pivot = UiKit.Middle;
            logo.anchoredPosition = position;
            UiKit.Paint(logo, BuilderAssets.UiSprite("Logo"), Color.white);
            return logo;
        }
    }
}
