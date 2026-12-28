using UnityEngine;

namespace Towline.Vehicle
{
    [CreateAssetMenu(menuName = "Towline/Vehicle Config")]
    public sealed class VehicleConfig : ScriptableObject
    {
        public float maxSpeed = 9f;
        public float acceleration = 9f;
        public float braking = 16f;
        public float turnDegreesPerSecond = 120f;
        [Tooltip("Above this speed the unit counts as moving for accuracy.")]
        public float movingThreshold = 0.4f;
    }
}
