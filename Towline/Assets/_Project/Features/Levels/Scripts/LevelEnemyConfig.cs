using Towline.Combat;
using Towline.Sandbox;
using UnityEngine;

namespace Towline.Levels
{
    /// <summary>How one kind of enemy looks, moves and shoots.</summary>
    [CreateAssetMenu(menuName = "Towline/Level Enemy Config")]
    public sealed class LevelEnemyConfig : ScriptableObject
    {
        public LevelEnemyKind kind;
        public GameObject prefab;
        public float health = 100f;
        [Tooltip("Speeds, distances and burst length. The spawning numbers in it are not used.")]
        public SandboxConfig movement;
        public WeaponConfig gun;
        [Tooltip("How long it is in view before it may fire for the first time.")]
        public float warningSeconds;
        public bool airborne;
    }
}
