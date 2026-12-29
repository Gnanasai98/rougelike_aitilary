using UnityEngine;

namespace Towline.Levels
{
    /// <summary>Everything that makes one level what it is, apart from its place in the scene.</summary>
    [CreateAssetMenu(menuName = "Towline/Level Config")]
    public sealed class LevelConfig : ScriptableObject
    {
        public string title;
        public string goal;
        public bool hasBoss;
        public LevelWaveConfig[] waves;

        [Header("Strength")]
        [Tooltip("Multiplies the armour and the damage of the enemies in the first wave.")]
        public float enemyHealth = 1f;
        public float enemyDamage = 1f;
        [Tooltip("The same for the last wave. The waves in between grow evenly.")]
        public float lastWaveHealth = 1f;
        public float lastWaveDamage = 1f;
        [Tooltip("Upgrade steps the level asks for. Shown on its card. Whoever comes with fewer meets stronger enemies.")]
        public int recommendedSteps;
        [Tooltip("What every missing step adds to the armour of the enemies in the last wave, as a share. Nothing in the first.")]
        public float healthPerMissingStep = 0.08f;
        public float damagePerMissingStep = 0.15f;

        [Header("Money")]
        [Tooltip("Multiplies the coins every enemy leaves behind.")]
        public float enemyCoins = 1f;
        [Tooltip("Coins that fill the meter which repairs armour, before the factor above.")]
        public float coinsForRepair = 60f;

        [Header("Bonus for the first win. Later wins pay a quarter of the coins.")]
        public int winCoins = 100;
        public int winDiamonds = 3;

        [Header("Pace")]
        public float secondsBeforeFirstWave = 3.5f;
        [Tooltip("Rest between the last enemy of a wave and the next wave.")]
        public float secondsBetweenWaves = 6f;

        /// <param name="wave">Starting at 1.</param>
        /// <param name="steps">Upgrade steps the player owns.</param>
        public float HealthInWave(int wave, int steps)
        {
            return Mathf.Lerp(enemyHealth, lastWaveHealth * (1f + healthPerMissingStep * MissingSteps(steps)), Progress(wave));
        }

        /// <param name="wave">Starting at 1.</param>
        /// <param name="steps">Upgrade steps the player owns.</param>
        public float DamageInWave(int wave, int steps)
        {
            return Mathf.Lerp(enemyDamage, lastWaveDamage * (1f + damagePerMissingStep * MissingSteps(steps)), Progress(wave));
        }

        public int MissingSteps(int steps)
        {
            return Mathf.Max(0, recommendedSteps - steps);
        }

        /// <summary>How many coins fill the meter which repairs armour.</summary>
        public int CoinMeterSize => Mathf.RoundToInt(coinsForRepair * enemyCoins);

        private float Progress(int wave)
        {
            return waves.Length > 1 ? (wave - 1f) / (waves.Length - 1f) : 1f;
        }
    }
}
