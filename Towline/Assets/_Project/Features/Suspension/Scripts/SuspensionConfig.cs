using UnityEngine;

namespace Towline.Suspension
{
    [CreateAssetMenu(menuName = "Towline/Suspension Config")]
    public sealed class SuspensionConfig : ScriptableObject
    {
        [Header("Leaning")]
        [Tooltip("Degrees the body leans into a full-speed turn: turning right leans right.")]
        public float turnLean = 6f;
        [Tooltip("Degrees the nose lifts when pulling away and dips when braking.")]
        public float accelerationPitch = 4f;

        [Header("Ground")]
        [Tooltip("How far a wheel rises over the biggest bump, in metres.")]
        public float bumpHeight = 0.13f;
        [Tooltip("Engine shake while standing still, in metres.")]
        public float engineShake = 0.008f;

        [Header("Springs")]
        public float bouncesPerSecond = 2.2f;
        [Range(0.1f, 1f)] public float damping = 0.32f;
        [Tooltip("How strongly firing rocks the body.")]
        public float recoilRock = 90f;

        [Header("Deployed")]
        [Tooltip("How far the wheels lift off the ground once the legs carry the weight, in metres.")]
        public float wheelLift = 0.16f;

        [Header("Dust")]
        public float dustPerMetre = 2.2f;
    }
}
