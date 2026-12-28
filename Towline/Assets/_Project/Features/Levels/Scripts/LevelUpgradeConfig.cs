using UnityEngine;

namespace Towline.Levels
{
    /// <summary>One card of the upgrade screen: what it improves, by how much for each step, and what a step costs.</summary>
    [CreateAssetMenu(menuName = "Towline/Level Upgrade Config")]
    public sealed class LevelUpgradeConfig : ScriptableObject
    {
        public LevelUpgrade upgrade;
        public LevelUpgradeGroup group;
        public string title;
        public string description;
        public Sprite picture;

        [Header("Effect")]
        [Tooltip("Added to the unit's number with every step. Negative for times, which get shorter.")]
        public float perStep;
        public int maximumSteps = 8;
        [Tooltip("The number shown on the card is multiplied by this, for example 100 for a percentage.")]
        public float shownFactor = 1f;
        [Tooltip("How the number is written, for example {0:0} km/h.")]
        public string shownFormat = "{0:0}";

        [Header("Price")]
        public LevelCurrency currency;
        public int firstPrice = 40;
        [Tooltip("Every step costs this many times as much as the one before.")]
        public float priceGrowth = 1.35f;
    }
}
