using UnityEngine;

namespace Towline.Sandbox
{
    [CreateAssetMenu(menuName = "Towline/Sandbox Config")]
    public sealed class SandboxConfig : ScriptableObject
    {
        [Header("Targets present at the start")]
        public int staticGround = 3;
        public int movingTanks = 2;
        public int staticAir = 2;
        public int movingPlanes = 2;

        [Header("Spawning")]
        public float respawnSeconds = 3f;
        public float minimumSpawnRadius = 24f;
        public float maximumSpawnRadius = 58f;
        public float arenaHalfSize = 98f;
        public int maximumTargets = 40;

        [Header("Behaviour")]
        [Tooltip("Above sea level. Hills are up to 5 m high.")]
        public float airHeight = 13f;
        public float planeSpeed = 11f;
        public float planeTurnDegreesPerSecond = 70f;
        [Tooltip("How far a plane flies past the player before it turns for the next attack.")]
        public float planeTurnBackDistance = 26f;
        public float tankSpeed = 2.2f;
        [Tooltip("A tank halts this close to the player, as soon as no building or hill is in the way.")]
        public float tankStopDistance = 13f;
        [Tooltip("Enemies further away than this, well off screen, hurry until they are closer.")]
        public float catchUpDistance = 45f;
        public float catchUpMultiplier = 2.5f;

        [Header("Enemy guns")]
        public float tankFireRange = 30f;
        public float planeFireRange = 34f;
        [Tooltip("Shells in one burst from a plane.")]
        public int planeBurst = 4;
        public float planeSecondsBetweenBursts = 2.6f;

        /// <summary>How much faster than usual an enemy moves at this distance from the player.</summary>
        public float CatchUp(float distance)
        {
            return distance > catchUpDistance ? catchUpMultiplier : 1f;
        }
    }
}
