using UnityEngine;

namespace Towline.Levels
{
    /// <summary>The boss of the bridge. Its bomb bay is its only weak spot, and only open round each bomb run.</summary>
    [CreateAssetMenu(menuName = "Towline/Bomber Config")]
    public sealed class BomberConfig : ScriptableObject
    {
        [Header("Flight")]
        public float height = 15f;
        public float cruiseSpeed = 11f;
        public float turnDegreesPerSecond = 60f;

        [Header("Bomb run")]
        public float secondsBetweenDrops = 12f;
        [Tooltip("The bay opens this long before the bombs fall.")]
        public float openSecondsBefore = 4.5f;
        public float openSecondsAfter = 1.5f;
        [Tooltip("The place it will hit is fixed, and shown on the ground, this long before the bombs fall.")]
        public float warningSeconds = 3.4f;

        [Header("Bombs")]
        public int bombs = 3;
        public float bombSpacing = 5f;
        public float fallSeconds = 1.2f;
        public float blastRadius = 4f;
        public float damage = 10f;

        [Header("Second half of the fight")]
        [Tooltip("Below this share of its health it bombs more often and with more bombs.")]
        [Range(0f, 1f)] public float furiousBelow = 0.5f;
        public int furiousBombs = 5;
        public float furiousSecondsBetweenDrops = 10f;
    }
}
