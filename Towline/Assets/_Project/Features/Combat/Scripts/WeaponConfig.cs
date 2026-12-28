using UnityEngine;

namespace Towline.Combat
{
    [CreateAssetMenu(menuName = "Towline/Weapon Config")]
    public sealed class WeaponConfig : ScriptableObject
    {
        public float damage = 10f;
        public float shotsPerSecond = 6f;
        public float projectileSpeed = 70f;
        public float range = 60f;
        [Tooltip("Half-angle of random spread, in degrees. Ignored when the weapon uses the accuracy system.")]
        public float fixedSpreadDegrees = 1f;
        public bool usesAccuracySystem;
        public float turnDegreesPerSecond = 220f;
        public float minPitch = -8f;
        public float maxPitch = 85f;
        public float projectileScale = 1f;
        public float recoilDistance = 0.3f;
        [Tooltip("Colour of the shell, its trail and the glow of the muzzle flash.")]
        public Color tracerColor = new Color(1f, 0.7f, 0.18f);
        [Tooltip("Enemy shells hurt only the player's unit; the player's shells hurt only enemies.")]
        public bool firedByEnemy;
    }
}
