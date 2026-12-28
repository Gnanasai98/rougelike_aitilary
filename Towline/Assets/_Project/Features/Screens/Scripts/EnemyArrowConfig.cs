using UnityEngine;

namespace Towline.Screens
{
    [CreateAssetMenu(menuName = "Towline/Enemy Arrow Config")]
    public sealed class EnemyArrowConfig : ScriptableObject
    {
        [Header("Shape, from far away to close by")]
        public float farDistance = 80f;
        public float nearDistance = 20f;
        [Tooltip("Angle between the two arms: narrow for a far enemy, broad for a close one.")]
        public float farDegrees = 34f;
        public float nearDegrees = 125f;
        public float farArm = 40f;
        public float nearArm = 58f;
        public float farThickness = 8f;
        public float nearThickness = 14f;
        [Range(0f, 1f)] public float farAlpha = 0.8f;

        [Header("Gap to the edge of the screen")]
        public float sideGap = 14f;
        [Tooltip("Top and bottom keep clear of the timer, the score and the key hints.")]
        public float topGap = 92f;
        public float bottomGap = 66f;
        [Tooltip("2 follows an oval, higher values follow the corners of the screen more closely.")]
        public float cornerSharpness = 8f;
    }
}
