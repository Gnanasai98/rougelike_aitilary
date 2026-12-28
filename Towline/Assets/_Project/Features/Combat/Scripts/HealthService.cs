using System;

namespace Towline.Combat
{
    public sealed class HealthService
    {
        private float _maximum;
        private float _current;

        public HealthService(float maximum)
        {
            _maximum = maximum;
            _current = maximum;
        }

        public event Action Damaged;
        public event Action Died;

        public float Fraction => _current / _maximum;
        public bool IsAlive => _current > 0f;
        /// <summary>Share of every hit that comes through.</summary>
        public float DamageFactor { get; set; } = 1f;

        public void Restore(float maximum)
        {
            _maximum = maximum;
            _current = maximum;
        }

        public void Repair(float amount)
        {
            if (IsAlive)
            {
                _current = Math.Min(_maximum, _current + amount);
            }
        }

        public void ApplyDamage(float amount)
        {
            if (!IsAlive || amount <= 0f)
            {
                return;
            }

            _current = Math.Max(0f, _current - amount * DamageFactor);
            Damaged?.Invoke();
            if (!IsAlive)
            {
                Died?.Invoke();
            }
        }
    }
}
