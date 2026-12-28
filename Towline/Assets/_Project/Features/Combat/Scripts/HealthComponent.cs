using UnityEngine;

namespace Towline.Combat
{
    public sealed class HealthComponent : MonoBehaviour
    {
        [SerializeField] private float maximum = 60f;
        [Tooltip("On for the player's own unit, which only enemy shells can hurt.")]
        [SerializeField] private bool isPlayer;

        private HealthService _health;

        public HealthService Health => _health ??= new HealthService(maximum);
        public bool IsPlayer => isPlayer;

        public void ApplyDamage(float amount)
        {
            Health.ApplyDamage(amount);
        }
    }
}
