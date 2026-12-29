using System.Collections.Generic;
using System.Linq;
using Towline.Core;
using Towline.Levels;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.EditorTools
{
    /// <summary>Makes the upgrade screen, the button that opens it, and the display of coins and diamonds.</summary>
    internal static class LevelUpgradesBuilder
    {
        private const int MostSteps = 8;

        private static readonly (string name, string icon)[] Groups =
        {
            ("ARMOUR", "Icon_Shield"),
            ("GUN", "Icon_Target"),
            ("SPEED", "Icon_Speed")
        };

        public static void Build(RectTransform screen)
        {
            UiKit.Edged(UiKit.Label(screen, "Title", UiKit.TopLeft, new Vector2(40f, -18f), new Vector2(400f, 60f), 46,
                TextAnchor.MiddleLeft, "UPGRADES"), 3f);
            Wallet(screen, UiKit.TopRight, new Vector2(-40f, -22f));

            List<Object> tabs = new List<Object>();
            List<Object> badges = new List<Object>();
            List<Object> badgeTexts = new List<Object>();
            for (int i = 0; i < Groups.Length; i++)
            {
                Button tab = UiKit.Button(screen, "Tab" + Groups[i].name, UiKit.Top, new Vector2((i - 1) * 392f, -92f),
                    new Vector2(372f, 78f), "", 0);
                UiKit.Icon(tab.transform, Groups[i].icon, UiKit.Middle, new Vector2(-92f, 4f), 46f, Palette.Ink);
                UiKit.Label(tab.transform, "Name", UiKit.Middle, new Vector2(34f, 4f), new Vector2(200f, 50f), 32,
                    TextAnchor.MiddleCenter, Groups[i].name, true);
                (GameObject badge, Text count) = Badge(tab.transform);
                tabs.Add(tab);
                badges.Add(badge);
                badgeTexts.Add(count);
            }

            Text explanation = UiKit.Label(screen, "Explanation", UiKit.Top, new Vector2(0f, -174f), new Vector2(900f, 28f), 21,
                TextAnchor.MiddleCenter);
            explanation.color = Palette.Accent;
            Object[] cards = Enumerable.Range(0, 3).Select(i => (Object)Card(screen, i)).ToArray();
            Button home = UiKit.Button(screen, "Home", UiKit.BottomLeft, new Vector2(40f, 14f), new Vector2(260f, 80f), "LEVELS", 28);
            Button play = UiKit.Button(screen, "Play", UiKit.BottomRight, new Vector2(-40f, 14f), new Vector2(380f, 80f),
                "PLAY", 32, "Button_Gold");
            LevelMotionBuilder.Shine(play);
            BuilderAssets.Wire(screen.gameObject.AddComponent<LevelUpgradeScreenComponent>(),
                "tabs", tabs.ToArray(), "chosenTab", BuilderAssets.UiSprite("Button_Gold", 30f),
                "otherTab", BuilderAssets.UiSprite("Button_Paper", 30f), "badges", badges.ToArray(),
                "badgeTexts", badgeTexts.ToArray(), "explanationText", explanation, "cards", cards, "homeButton", home,
                "playButton", play, "playText", play.GetComponentInChildren<Text>());
        }

        /// <summary>Coins and diamonds next to each other.</summary>
        public static RectTransform Wallet(Transform parent, Vector2 anchor, Vector2 position)
        {
            RectTransform wallet = UiKit.Panel(parent, "Wallet", anchor, position, new Vector2(270f, 56f));
            Text coins = Money(wallet, "Icon_Coin", 14f, 86f);
            Text diamonds = Money(wallet, "Icon_Diamond", 154f, 62f);
            BuilderAssets.Wire(wallet.gameObject.AddComponent<LevelWalletComponent>(), "amounts", new Object[] { coins, diamonds });
            return wallet;
        }

        public static Button OpenButton(Transform parent, Vector2 anchor, Vector2 position, Vector2 size, int fontSize)
        {
            Button button = UiKit.Button(parent, "Upgrades", anchor, position, size, "UPGRADES", fontSize, "Button_Green");
            (GameObject badge, Text count) = Badge(button.transform);
            LevelMotionBuilder.Idle((RectTransform)badge.transform, 0f, 0.14f, 0f, 1.1f);
            BuilderAssets.Wire(button.gameObject.AddComponent<LevelUpgradeButtonComponent>(), "badge", badge, "badgeText", count);
            return button;
        }

        private static Text Money(Transform wallet, string icon, float x, float width)
        {
            UiKit.Icon(wallet, icon, UiKit.Left, new Vector2(x, 0f), 38f, Color.white);
            return UiKit.Label(wallet, icon + "Amount", UiKit.Left, new Vector2(x + 44f, 0f), new Vector2(width, 40f), 25, TextAnchor.MiddleLeft);
        }

        /// <summary>A red number on the corner: that many can be bought.</summary>
        private static (GameObject, Text) Badge(Transform button)
        {
            RectTransform badge = UiKit.Rect(button, "Badge", UiKit.TopRight, new Vector2(8f, 8f), new Vector2(42f, 42f));
            Image image = UiKit.Paint(badge, BuilderAssets.UiSprite("Pill", 20f), Palette.Danger);
            image.pixelsPerUnitMultiplier = 1.2f;
            Text count = UiKit.Label(badge, "Count", UiKit.Middle, Vector2.zero, new Vector2(42f, 42f), 22, TextAnchor.MiddleCenter);
            return (badge.gameObject, count);
        }

        private static LevelUpgradeCardComponent Card(RectTransform screen, int index)
        {
            RectTransform card = UiKit.Panel(screen, "Card" + index, UiKit.Top, new Vector2((index - 1) * 392f, -208f),
                new Vector2(372f, 408f), "Card");
            RectTransform frame = UiKit.Panel(card, "Frame", UiKit.Top, new Vector2(0f, -16f), new Vector2(338f, 158f));
            RectTransform image = UiKit.Rect(frame, "Picture", UiKit.Middle, Vector2.zero, new Vector2(326f, 146f));
            Image picture = UiKit.Paint(image, null, Color.white);
            picture.preserveAspect = true;
            Text title = UiKit.Label(card, "Title", UiKit.Top, new Vector2(0f, -178f), new Vector2(340f, 34f), 25, TextAnchor.MiddleCenter, "", true);
            Text description = UiKit.Label(card, "Description", UiKit.Top, new Vector2(0f, -210f), new Vector2(340f, 26f), 17,
                TextAnchor.MiddleCenter, "", true);
            Text value = UiKit.Label(card, "Value", UiKit.Top, new Vector2(0f, -238f), new Vector2(340f, 38f), 26, TextAnchor.MiddleCenter, "", true);
            value.supportRichText = true;

            HorizontalLayoutGroup row = UiKit.Rect(card, "Steps", UiKit.Top, new Vector2(0f, -282f), new Vector2(320f, 14f))
                .gameObject.AddComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleCenter;
            row.spacing = 6f;
            row.childControlWidth = row.childControlHeight = row.childForceExpandWidth = row.childForceExpandHeight = false;
            Object[] steps = Enumerable.Range(0, MostSteps).Select(i =>
                (Object)UiKit.Paint(UiKit.Rect(row.transform, "Step" + i, UiKit.Middle, Vector2.zero, new Vector2(32f, 12f)), null, Color.white))
                .ToArray();

            Button buy = UiKit.Button(card, "Buy", UiKit.Bottom, new Vector2(0f, 18f), new Vector2(300f, 80f), "", 0, "Button_Green");
            ColorBlock colors = buy.colors;
            colors.disabledColor = new Color(0.72f, 0.72f, 0.68f, 1f);
            buy.colors = colors;
            Object[] icons = new[] { "Icon_Coin", "Icon_Diamond" }
                .Select(name => (Object)UiKit.Icon(buy.transform, name, UiKit.Middle, new Vector2(-48f, 4f), 46f, Color.white).gameObject)
                .ToArray();
            Text price = UiKit.Label(buy.transform, "Price", UiKit.Middle, new Vector2(24f, 4f), new Vector2(120f, 50f), 34,
                TextAnchor.MiddleCenter, "", true);
            LevelUpgradeCardComponent component = card.gameObject.AddComponent<LevelUpgradeCardComponent>();
            BuilderAssets.Wire(component, "picture", picture, "titleText", title, "descriptionText", description, "valueText", value,
                "steps", steps, "buyButton", buy, "priceText", price, "currencyIcons", icons,
                "sparkle", LevelMotionBuilder.Confetti(card, UiKit.Top, new Vector2(0f, -95f), 520f));
            return component;
        }
    }
}
