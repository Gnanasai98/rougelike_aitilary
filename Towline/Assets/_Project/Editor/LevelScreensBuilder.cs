using Towline.Combat;
using Towline.Core;
using Towline.Flow;
using Towline.Levels;
using Towline.Screens;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.EditorTools
{
    /// <summary>
    /// Turns the copied sandbox HUD into the one for the levels: the controls stay, and the timed round's readouts and
    /// screens make way for waves, the boss bar, money, the level cards, the graded result and the upgrades.
    /// </summary>
    internal static class LevelScreensBuilder
    {
        public static void Build(
            Transform hud, HealthComponent unit, LevelControllerComponent controller, LevelEnemyFactoryComponent enemies)
        {
            Remove(hud, "Home", "Result", "Splash", "Round/Timer", "Round/Score", "Round/Earned", "Round/DebugMenu");
            SettingsScreenComponent settings = hud.GetComponentInChildren<SettingsScreenComponent>(true);
            Round((RectTransform)hud.Find("Round"), unit, controller, enemies);
            Home(Screen(hud, "Home", null, LevelState.Home), settings);
            Pause((RectTransform)hud.Find("Paused"), settings);
            Result(Screen(hud, "Result", "Shade", LevelState.Result));
            LevelUpgradesBuilder.Build(Screen(hud, "Upgrades", "Shade", LevelState.Upgrades));
            settings.transform.SetAsLastSibling();
        }

        private static void Remove(Transform hud, params string[] paths)
        {
            foreach (string path in paths)
            {
                Object.DestroyImmediate(hud.Find(path).gameObject);
            }
        }

        private static RectTransform Screen(Transform canvas, string name, string shade, LevelState state)
        {
            RectTransform screen = UiKit.Stretch(canvas, name);
            screen.gameObject.AddComponent<CanvasGroup>();
            if (shade != null)
            {
                UiKit.Paint(UiKit.Stretch(screen, shade), null, Palette.WithAlpha(Palette.Ink, 0.62f), true);
            }

            BuilderAssets.Wire(screen.gameObject.AddComponent<LevelScreenComponent>(), "state", state);
            return screen;
        }

        private static void Round(
            RectTransform round, HealthComponent unit, LevelControllerComponent controller, LevelEnemyFactoryComponent enemies)
        {
            Object.DestroyImmediate(round.GetComponent<RoundHudComponent>());
            Object.DestroyImmediate(round.GetComponent<ScreenComponent>());
            BuilderAssets.Wire(round.gameObject.AddComponent<LevelScreenComponent>(), "state", LevelState.Playing);

            RectTransform waves = UiKit.Panel(round, "Waves", UiKit.Top, new Vector2(0f, -16f), new Vector2(270f, 66f));
            Text wave = UiKit.Label(waves, "Wave", UiKit.Left, new Vector2(22f, 1f), new Vector2(140f, 50f), 27, TextAnchor.MiddleLeft);
            Text left = UiKit.Label(waves, "Left", UiKit.Right, new Vector2(-22f, 1f), new Vector2(90f, 50f), 20, TextAnchor.MiddleRight);
            left.color = Palette.Accent;

            RectTransform badge = UiKit.Panel(round, "LookoutBadge", UiKit.TopLeft, new Vector2(22f, -130f), new Vector2(236f, 46f), "Button_Gold");
            UiKit.Label(badge, "Label", UiKit.Middle, new Vector2(0f, 3f), new Vector2(230f, 40f), 17, TextAnchor.MiddleCenter,
                "BASTION: +25% DAMAGE", true);

            LevelUpgradesBuilder.Wallet(round, UiKit.TopRight, new Vector2(-104f, -22f));

            RectTransform boss = UiKit.Rect(round, "Boss", UiKit.Top, new Vector2(0f, -92f), new Vector2(560f, 58f));
            Text bossText = UiKit.Edged(UiKit.Label(boss, "Text", UiKit.Top, Vector2.zero, new Vector2(560f, 26f), 20,
                TextAnchor.MiddleCenter), 1.5f);
            Image bossFill = UiKit.Bar(boss, "Bar", UiKit.Bottom, Vector2.zero, new Vector2(520f, 26f), Palette.EnemyGrey);

            BuilderAssets.Wire(round.gameObject.AddComponent<LevelHudComponent>(),
                "unit", unit, "controller", controller, "enemies", enemies, "waveText", wave, "leftText", left,
                "armourFill", round.Find("Armour/Inside/Fill").GetComponent<Image>(),
                "armourText", round.Find("Armour/Value").GetComponent<Text>(),
                "bannerText", Lowered(round, "Banner", -166f), "bannerHint", Lowered(round, "BannerHint", -238f),
                "damageVignette", round.Find("DamageVignette").GetComponent<Image>(),
                "pauseButton", round.Find("Pause").GetComponent<Button>(), "lookoutBadge", badge.gameObject,
                "bossPanel", boss.gameObject, "bossFill", bossFill, "bossText", bossText);
        }

        /// <summary>Leaves room for the boss bar above the notices.</summary>
        private static Text Lowered(RectTransform round, string name, float y)
        {
            RectTransform label = (RectTransform)round.Find(name);
            label.anchoredPosition = new Vector2(0f, y);
            return label.GetComponent<Text>();
        }

        private static void Home(RectTransform screen, SettingsScreenComponent settings)
        {
            UiKit.Paint(UiKit.Stretch(screen, "Edges"), BuilderAssets.UiSprite("Vignette"), Palette.WithAlpha(Palette.Ink, 0.75f));
            RectTransform logo = UiKit.Rect(screen, "Logo", UiKit.Top, new Vector2(0f, -20f), new Vector2(480f, 131f));
            UiKit.Paint(logo, BuilderAssets.UiSprite("Logo"), Color.white);
            for (int i = 0; i < 3; i++)
            {
                Card(screen, i);
            }

            LevelUpgradesBuilder.Wallet(screen, UiKit.TopLeft, new Vector2(22f, -26f));
            LevelUpgradesBuilder.OpenButton(screen, UiKit.Bottom, new Vector2(0f, 18f), new Vector2(400f, 88f), 34);
            Button gear = UiKit.Button(screen, "Settings", UiKit.TopRight, new Vector2(-22f, -22f), new Vector2(76f, 76f), "", 0);
            UiKit.Icon(gear.transform, "Icon_Gear", UiKit.Middle, new Vector2(0f, 3f), 44f, Palette.Ink);
            BuilderAssets.Wire(screen.gameObject.AddComponent<LevelHomeComponent>(), "settingsButton", gear, "settings", settings);
        }

        private static void Card(RectTransform screen, int level)
        {
            Vector2 size = new Vector2(372f, 402f);
            RectTransform card = UiKit.Panel(screen, "Level" + (level + 1), UiKit.Middle, new Vector2((level - 1) * 392f, -36f), size, "Card");
            RectTransform content = UiKit.Stretch(card, "Content");
            CanvasGroup group = content.gameObject.AddComponent<CanvasGroup>();
            UiKit.Label(content, "Number", UiKit.TopLeft, new Vector2(30f, -26f), new Vector2(200f, 28f), 20, TextAnchor.MiddleLeft,
                "LEVEL " + (level + 1), true).color = Palette.Danger;
            Text title = UiKit.Label(content, "Title", UiKit.TopLeft, new Vector2(30f, -52f), new Vector2(312f, 40f), 28, TextAnchor.MiddleLeft, "", true);
            Text goal = Wrapped(UiKit.Label(content, "Goal", UiKit.TopLeft, new Vector2(30f, -98f), new Vector2(312f, 74f), 19, TextAnchor.UpperLeft, "", true));
            Text grade = UiKit.Edged(UiKit.Label(content, "Grade", UiKit.TopRight, new Vector2(-28f, -20f), new Vector2(60f, 60f), 50,
                TextAnchor.MiddleRight), 2.5f);
            grade.color = Palette.Accent;
            RectTransform boss = UiKit.Panel(content, "Boss", UiKit.TopRight, new Vector2(-24f, -20f), new Vector2(104f, 40f), "Button_Red");
            UiKit.Label(boss, "Label", UiKit.Middle, new Vector2(0f, 3f), new Vector2(100f, 30f), 18, TextAnchor.MiddleCenter, "BOSS");

            RectTransform bonus = UiKit.Rect(content, "Bonus", UiKit.TopLeft, new Vector2(30f, -182f), new Vector2(312f, 36f));
            UiKit.Label(bonus, "Caption", UiKit.Left, Vector2.zero, new Vector2(110f, 30f), 17, TextAnchor.MiddleLeft, "FIRST WIN", true);
            UiKit.Icon(bonus, "Icon_Coin", UiKit.Left, new Vector2(116f, 0f), 34f, Color.white);
            Text coins = UiKit.Label(bonus, "Coins", UiKit.Left, new Vector2(156f, 0f), new Vector2(70f, 30f), 21, TextAnchor.MiddleLeft, "", true);
            UiKit.Icon(bonus, "Icon_Diamond", UiKit.Left, new Vector2(218f, 0f), 34f, Color.white);
            Text diamonds = UiKit.Label(bonus, "Diamonds", UiKit.Left, new Vector2(258f, 0f), new Vector2(50f, 30f), 21, TextAnchor.MiddleLeft, "", true);
            Text upgrades = UiKit.Label(content, "Upgrades", UiKit.TopLeft, new Vector2(30f, -226f), new Vector2(312f, 28f), 17, TextAnchor.MiddleLeft, "", true);
            Button play = UiKit.Button(content, "Play", UiKit.Bottom, new Vector2(0f, 26f), new Vector2(300f, 88f), "PLAY", 36, "Button_Gold");
            RectTransform locked = UiKit.Panel(card, "Locked", UiKit.Bottom, new Vector2(0f, 32f), new Vector2(300f, 72f));
            UiKit.Label(locked, "Label", UiKit.Middle, new Vector2(0f, 1f), new Vector2(290f, 40f), 18, TextAnchor.MiddleCenter,
                "FINISH LEVEL " + level + " FIRST");

            LevelCardComponent component = card.gameObject.AddComponent<LevelCardComponent>();
            BuilderAssets.Wire(component, "playButton", play, "titleText", title, "goalText", goal, "upgradesText", upgrades,
                "gradeText", grade, "bonus", bonus.gameObject, "bonusCoinsText", coins, "bonusDiamondsText", diamonds,
                "bossSign", boss.gameObject, "content", group, "lockSign", locked.gameObject);
            SerializedObject serialized = new SerializedObject(component);
            serialized.FindProperty("level").intValue = level;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Pause(RectTransform screen, SettingsScreenComponent settings)
        {
            Object.DestroyImmediate(screen.GetComponent<PauseScreenComponent>());
            Object.DestroyImmediate(screen.GetComponent<ScreenComponent>());
            RectTransform card = (RectTransform)screen.Find("Card");
            BuilderAssets.Wire(screen.gameObject.AddComponent<LevelScreenComponent>(), "state", LevelState.Paused, "card", card);
            BuilderAssets.Wire(screen.gameObject.AddComponent<LevelPauseComponent>(),
                "resumeButton", card.Find("Resume").GetComponent<Button>(), "restartButton", card.Find("Restart").GetComponent<Button>(),
                "settingsButton", card.Find("Settings").GetComponent<Button>(), "homeButton", card.Find("Home").GetComponent<Button>(),
                "settings", settings);
        }

        private static void Result(RectTransform screen)
        {
            Text title = UiKit.Edged(UiKit.Label(screen, "Title", UiKit.Top, new Vector2(0f, -18f), new Vector2(900f, 80f), 64,
                TextAnchor.MiddleCenter), 3.5f);
            RectTransform card = UiKit.Panel(screen, "Card", UiKit.Middle, new Vector2(0f, -46f), new Vector2(860f, 568f), "Card");
            BuilderAssets.Wire(screen.GetComponent<LevelScreenComponent>(), "card", card);
            Text subtitle = UiKit.Label(card, "Subtitle", UiKit.Top, new Vector2(0f, -22f), new Vector2(760f, 32f), 21, TextAnchor.MiddleCenter, "", true);

            RectTransform rating = UiKit.Panel(card, "Rating", UiKit.TopLeft, new Vector2(34f, -64f), new Vector2(196f, 190f));
            UiKit.Label(rating, "Caption", UiKit.Top, new Vector2(0f, -14f), new Vector2(180f, 22f), 15, TextAnchor.MiddleCenter,
                "ACCURACY RATING").color = Palette.Accent;
            Text grade = UiKit.Label(rating, "Grade", UiKit.Middle, new Vector2(0f, -8f), new Vector2(180f, 130f), 104, TextAnchor.MiddleCenter);
            RectTransform best = UiKit.Panel(card, "NewBest", UiKit.TopLeft, new Vector2(66f, -228f), new Vector2(132f, 44f), "Button_Green");
            UiKit.Label(best, "Label", UiKit.Middle, new Vector2(0f, 3f), new Vector2(130f, 36f), 17, TextAnchor.MiddleCenter, "NEW BEST", true);

            Text kills = Stat(card, "KILLS", 250f);
            Text accuracy = Stat(card, "SHELLS HIT", 446f);
            Text time = Stat(card, "TIME", 642f);
            Image planted = UiKit.Bar(card, "Balance", UiKit.TopLeft, new Vector2(250f, -210f), new Vector2(576f, 34f), Palette.Good);
            planted.transform.parent.parent.GetComponent<Image>().color = Palette.EnemyGrey;
            Text plantedText = UiKit.Label(card, "Planted", UiKit.TopLeft, new Vector2(256f, -180f), new Vector2(270f, 26f), 17, TextAnchor.MiddleLeft, "", true);
            Text movingText = UiKit.Label(card, "Moving", UiKit.TopLeft, new Vector2(550f, -180f), new Vector2(270f, 26f), 17, TextAnchor.MiddleRight, "", true);

            RectTransform earned = UiKit.Panel(card, "Earned", UiKit.Bottom, new Vector2(0f, 134f), new Vector2(792f, 150f));
            UiKit.Label(earned, "Caption", UiKit.Top, new Vector2(0f, -14f), new Vector2(300f, 26f), 18, TextAnchor.MiddleCenter, "EARNED")
                .color = Palette.Accent;
            UiKit.Icon(earned, "Icon_Coin", UiKit.Middle, new Vector2(-170f, 0f), 62f, Color.white);
            Text coins = UiKit.Label(earned, "Coins", UiKit.Middle, new Vector2(-65f, 0f), new Vector2(130f, 50f), 40, TextAnchor.MiddleLeft);
            UiKit.Icon(earned, "Icon_Diamond", UiKit.Middle, new Vector2(90f, 0f), 62f, Color.white);
            Text diamonds = UiKit.Label(earned, "Diamonds", UiKit.Middle, new Vector2(195f, 0f), new Vector2(130f, 50f), 40, TextAnchor.MiddleLeft);
            Text advice = UiKit.Label(earned, "Advice", UiKit.Bottom, new Vector2(0f, 14f), new Vector2(760f, 26f), 18, TextAnchor.MiddleCenter);

            Button home = UiKit.Button(card, "Home", UiKit.Bottom, new Vector2(-298f, 30f), new Vector2(196f, 88f), "LEVELS", 26);
            LevelUpgradesBuilder.OpenButton(card, UiKit.Bottom, new Vector2(-34f, 30f), new Vector2(316f, 88f), 30);
            Button again = UiKit.Button(card, "Again", UiKit.Bottom, new Vector2(266f, 30f), new Vector2(260f, 88f), "TRY AGAIN", 28, "Button_Gold");
            Button next = UiKit.Button(card, "Next", UiKit.Bottom, new Vector2(266f, 30f), new Vector2(260f, 88f), "NEXT LEVEL", 28, "Button_Gold");
            BuilderAssets.Wire(screen.gameObject.AddComponent<LevelResultComponent>(),
                "titleText", title, "subtitleText", subtitle, "gradeText", grade, "killsText", kills, "accuracyText", accuracy,
                "timeText", time, "newBest", best.gameObject, "plantedFill", planted.rectTransform, "plantedText", plantedText,
                "movingText", movingText, "coinsText", coins, "diamondsText", diamonds, "adviceText", advice,
                "homeButton", home, "againButton", again, "nextButton", next);
        }

        private static Text Stat(Transform card, string caption, float x)
        {
            RectTransform box = UiKit.Panel(card, caption, UiKit.TopLeft, new Vector2(x, -64f), new Vector2(184f, 100f));
            UiKit.Label(box, "Caption", UiKit.Top, new Vector2(0f, -14f), new Vector2(170f, 22f), 15, TextAnchor.MiddleCenter, caption).color = Palette.Accent;
            return UiKit.Label(box, "Value", UiKit.Bottom, new Vector2(0f, 16f), new Vector2(170f, 44f), 32, TextAnchor.MiddleCenter);
        }

        private static Text Wrapped(Text label)
        {
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            return label;
        }
    }
}
