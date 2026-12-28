using System.Collections.Generic;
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
    /// screens make way for waves, the boss bar, the level cards and the graded result.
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
            RectTransform logo = UiKit.Rect(screen, "Logo", UiKit.Top, new Vector2(0f, -20f), new Vector2(520f, 142f));
            UiKit.Paint(logo, BuilderAssets.UiSprite("Logo"), Color.white);
            for (int i = 0; i < 3; i++)
            {
                Card(screen, i);
            }

            Button gear = UiKit.Button(screen, "Settings", UiKit.TopRight, new Vector2(-22f, -22f), new Vector2(76f, 76f), "", 0);
            UiKit.Icon(gear.transform, "Icon_Gear", UiKit.Middle, new Vector2(0f, 3f), 44f, Palette.Ink);
            BuilderAssets.Wire(screen.gameObject.AddComponent<LevelHomeComponent>(), "settingsButton", gear, "settings", settings);
        }

        private static void Card(RectTransform screen, int level)
        {
            Vector2 size = new Vector2(372f, 430f);
            RectTransform card = UiKit.Panel(screen, "Level" + (level + 1), UiKit.Middle, new Vector2((level - 1) * 392f, -72f), size, "Card");
            RectTransform content = UiKit.Stretch(card, "Content");
            CanvasGroup group = content.gameObject.AddComponent<CanvasGroup>();
            UiKit.Label(content, "Number", UiKit.TopLeft, new Vector2(30f, -28f), new Vector2(200f, 28f), 20, TextAnchor.MiddleLeft,
                "LEVEL " + (level + 1), true).color = Palette.Danger;
            Text title = UiKit.Label(content, "Title", UiKit.TopLeft, new Vector2(30f, -56f), new Vector2(312f, 40f), 28, TextAnchor.MiddleLeft, "", true);
            Text goal = Wrapped(UiKit.Label(content, "Goal", UiKit.TopLeft, new Vector2(30f, -106f), new Vector2(312f, 76f), 19, TextAnchor.UpperLeft, "", true));
            Text grade = UiKit.Edged(UiKit.Label(content, "Grade", UiKit.TopRight, new Vector2(-28f, -22f), new Vector2(60f, 60f), 50,
                TextAnchor.MiddleRight), 2.5f);
            grade.color = Palette.Accent;
            UiKit.Label(content, "RewardCaption", UiKit.TopLeft, new Vector2(30f, -198f), new Vector2(312f, 24f), 16, TextAnchor.MiddleLeft,
                "UPGRADES", true).color = Palette.WithAlpha(Palette.Ink, 0.6f);
            Text reward = Wrapped(UiKit.Label(content, "Rewards", UiKit.TopLeft, new Vector2(30f, -226f), new Vector2(312f, 60f), 18, TextAnchor.UpperLeft, "", true));
            Button play = UiKit.Button(content, "Play", UiKit.Bottom, new Vector2(0f, 30f), new Vector2(300f, 88f), "PLAY", 36, "Button_Gold");
            RectTransform locked = UiKit.Panel(card, "Locked", UiKit.Bottom, new Vector2(0f, 34f), new Vector2(300f, 72f));
            UiKit.Label(locked, "Label", UiKit.Middle, new Vector2(0f, 1f), new Vector2(290f, 40f), 18, TextAnchor.MiddleCenter,
                "FINISH LEVEL " + level + " FIRST");

            LevelCardComponent component = card.gameObject.AddComponent<LevelCardComponent>();
            BuilderAssets.Wire(component, "playButton", play, "titleText", title, "goalText", goal, "rewardText", reward,
                "gradeText", grade, "content", group, "lockSign", locked.gameObject);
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

            RectTransform rewards = UiKit.Rect(card, "Rewards", UiKit.Bottom, new Vector2(0f, 132f), new Vector2(800f, 150f));
            Text rewardTitle = UiKit.Label(rewards, "Title", UiKit.Top, Vector2.zero, new Vector2(700f, 30f), 20, TextAnchor.MiddleCenter, "", true);
            List<Object> choices = new List<Object>();
            List<Object> names = new List<Object>();
            List<Object> effects = new List<Object>();
            HorizontalLayoutGroup row = UiKit.Rect(rewards, "Choices", UiKit.Bottom, Vector2.zero, new Vector2(800f, 112f))
                .gameObject.AddComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleCenter;
            row.spacing = 16f;
            row.childControlWidth = row.childControlHeight = row.childForceExpandWidth = row.childForceExpandHeight = false;
            for (int i = 0; i < 2; i++)
            {
                Button choice = UiKit.Button(row.transform, "Choice" + i, UiKit.Middle, Vector2.zero, new Vector2(388f, 108f), "", 0, "Button_Green");
                names.Add(UiKit.Label(choice.transform, "Name", UiKit.Top, new Vector2(0f, -18f), new Vector2(370f, 32f), 22, TextAnchor.MiddleCenter, "", true));
                effects.Add(UiKit.Label(choice.transform, "Effect", UiKit.Bottom, new Vector2(0f, 24f), new Vector2(370f, 28f), 16, TextAnchor.MiddleCenter, "", true));
                choices.Add(choice);
            }

            Button home = UiKit.Button(card, "Home", UiKit.Bottom, new Vector2(-284f, 30f), new Vector2(220f, 82f), "LEVELS", 26);
            Button again = UiKit.Button(card, "Again", UiKit.Bottom, new Vector2(-30f, 30f), new Vector2(260f, 82f), "PLAY AGAIN", 26);
            Button next = UiKit.Button(card, "Next", UiKit.Bottom, new Vector2(256f, 30f), new Vector2(280f, 82f), "NEXT LEVEL", 28, "Button_Gold");
            BuilderAssets.Wire(screen.gameObject.AddComponent<LevelResultComponent>(),
                "titleText", title, "subtitleText", subtitle, "gradeText", grade, "killsText", kills, "accuracyText", accuracy,
                "timeText", time, "newBest", best.gameObject, "plantedFill", planted.rectTransform, "plantedText", plantedText,
                "movingText", movingText, "rewardPanel", rewards.gameObject, "rewardTitle", rewardTitle,
                "rewardButtons", choices.ToArray(), "rewardNames", names.ToArray(), "rewardEffects", effects.ToArray(),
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
