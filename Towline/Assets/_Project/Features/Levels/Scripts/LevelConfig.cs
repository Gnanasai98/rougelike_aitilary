using UnityEngine;

namespace Towline.Levels
{
    /// <summary>Everything that makes one level what it is, apart from its place in the scene.</summary>
    [CreateAssetMenu(menuName = "Towline/Level Config")]
    public sealed class LevelConfig : ScriptableObject
    {
        public string title;
        public string goal;
        public LevelWaveConfig[] waves;
        [Tooltip("One is earned by finishing the level. With two, the player picks.")]
        public LevelUpgrade[] rewards;

        [Header("Pace")]
        public float secondsBeforeFirstWave = 3.5f;
        [Tooltip("Rest between the last enemy of a wave and the next wave.")]
        public float secondsBetweenWaves = 6f;
    }
}
