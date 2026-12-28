using UnityEngine;

namespace Towline.Accuracy
{
    [CreateAssetMenu(menuName = "Towline/Accuracy Config")]
    public sealed class AccuracyConfig : ScriptableObject
    {
        [Header("Accuracy reached in each stance (0-1)")]
        [Range(0f, 1f)] public float movingAccuracy = 0.2f;
        [Range(0f, 1f)] public float idleAccuracy = 0.65f;
        [Range(0f, 1f)] public float deployedAccuracy = 1f;

        [Header("Seconds to get there")]
        public float idleRampSeconds = 1.5f;
        public float deployedRampSeconds = 0.3f;
        public float movingDropSeconds = 0.35f;

        [Header("Shot spread in degrees")]
        public float spreadAtZeroAccuracy = 14f;
        public float spreadAtFullAccuracy = 0.6f;

        [Header("Share of full value while moving")]
        [Range(0f, 1f)] public float movingFireRate = 0.55f;
        [Range(0f, 1f)] public float movingTracking = 1f;
    }
}
