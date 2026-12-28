using UnityEngine;

namespace Towline.Deployment
{
    [CreateAssetMenu(menuName = "Towline/Deployment Config")]
    public sealed class DeploymentConfig : ScriptableObject
    {
        public float deploySeconds = 0.9f;
        public float undeploySeconds = 0.3f;
        [Tooltip("Automatic mode: how long the unit stands still before the gun plants itself.")]
        public float idleSecondsToPlant = 0.35f;
        [Tooltip("The outriggers only start to drop below this speed; the vehicle brakes first.")]
        public float maxSpeedToPlant = 0.5f;
        [Tooltip("Pushing the movement keys or stick this far packs the gun up. 1 is all the way.")]
        [Range(0.1f, 1f)] public float moveInputToRelease = 0.9f;
    }
}
