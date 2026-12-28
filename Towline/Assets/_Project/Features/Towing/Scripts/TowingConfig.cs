using UnityEngine;

namespace Towline.Towing
{
    [CreateAssetMenu(menuName = "Towline/Towing Config")]
    public sealed class TowingConfig : ScriptableObject
    {
        [Tooltip("Distance from the hitch to the trailer axle.")]
        public float drawbarLength = 3.4f;
        [Tooltip("Largest angle between vehicle and trailer before the trailer is dragged round.")]
        public float maxHitchAngle = 70f;
    }
}
