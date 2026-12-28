using Towline.Levels;
using UnityEngine;

namespace Towline.EditorTools
{
    /// <summary>
    /// The nine upgrades, three in each group, as first written. In every group the first two cost coins and the last
    /// costs diamonds.
    /// </summary>
    internal static class LevelUpgradeContent
    {
        public static Object[] Build()
        {
            return new Object[]
            {
                Coins(LevelUpgrade.SteelPlates, LevelUpgradeGroup.Armour, "STEEL PLATES", "More armour", 20f, "{0:0}", 40),
                Coins(LevelUpgrade.SandbagShield, LevelUpgradeGroup.Armour, "SANDBAG SHIELD", "Less damage while planted",
                    0.06f, "-{0:0}%", 45, 100f),
                Diamonds(LevelUpgrade.RepairCrew, LevelUpgradeGroup.Armour, "REPAIR CREW", "Armour repaired after each wave",
                    10f, "+{0:0}"),
                Coins(LevelUpgrade.ShellPower, LevelUpgradeGroup.Gun, "SHELL POWER", "Damage of each artillery shell",
                    1.4f, "{0:0.0}", 40),
                Coins(LevelUpgrade.FireRate, LevelUpgradeGroup.Gun, "FIRE RATE", "Artillery shells per second", 0.8f, "{0:0.0}", 45),
                Diamonds(LevelUpgrade.TruckCannon, LevelUpgradeGroup.Gun, "TRUCK CANNON", "Damage of the truck's own cannon",
                    14f, "{0:0}"),
                Coins(LevelUpgrade.Engine, LevelUpgradeGroup.Speed, "ENGINE", "Top speed of the truck", 0.55f, "{0:0} km/h", 35, 3.6f),
                Coins(LevelUpgrade.QuickDeploy, LevelUpgradeGroup.Speed, "QUICK DEPLOY", "Time to plant the gun", -0.09f,
                    "{0:0.00} s", 35),
                Diamonds(LevelUpgrade.SteadyAim, LevelUpgradeGroup.Speed, "STEADY AIM", "Accuracy while driving", 0.1f, "{0:0}%", 100f)
            };
        }

        private static LevelUpgradeConfig Coins(LevelUpgrade upgrade, LevelUpgradeGroup group, string title,
            string description, float perStep, string format, int price, float shownFactor = 1f)
        {
            return Upgrade(upgrade, group, title, description, perStep, format, shownFactor, LevelCurrency.Coin, price, 1.35f, 8);
        }

        private static LevelUpgradeConfig Diamonds(LevelUpgrade upgrade, LevelUpgradeGroup group, string title,
            string description, float perStep, string format, float shownFactor = 1f)
        {
            return Upgrade(upgrade, group, title, description, perStep, format, shownFactor, LevelCurrency.Diamond, 3, 1.4f, 5);
        }

        private static LevelUpgradeConfig Upgrade(LevelUpgrade upgrade, LevelUpgradeGroup group, string title,
            string description, float perStep, string format, float shownFactor, LevelCurrency currency, int price,
            float growth, int steps)
        {
            LevelUpgradeConfig asset = BuilderAssets.Config<LevelUpgradeConfig>("Levels", "Upgrade" + upgrade, config =>
            {
                config.upgrade = upgrade;
                config.group = group;
                config.title = title;
                config.description = description;
                config.perStep = perStep;
                config.shownFormat = format;
                config.shownFactor = shownFactor;
                config.currency = currency;
                config.firstPrice = price;
                config.priceGrowth = growth;
                config.maximumSteps = steps;
            });
            BuilderAssets.Wire(asset, "picture", BuilderAssets.UiSprite("Upgrade_" + upgrade));
            return asset;
        }
    }
}
