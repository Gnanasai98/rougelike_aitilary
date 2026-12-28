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
        public float planeCircleRadius = 22f;
        public float tankSpeed = 2.2f;
        public float tankStopDistance = 13f;

        [Header("Enemy guns")]
        public float tankFireRange = 30f;
        public float planeFireRange = 34f;
        [Tooltip("Shells in one burst from a plane.")]
        public int planeBurst = 4;
        public float planeSecondsBetweenBursts = 2.6f;
    }
}
