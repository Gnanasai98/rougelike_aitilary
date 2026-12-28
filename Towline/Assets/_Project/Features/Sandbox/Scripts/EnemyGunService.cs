using System;
using Towline.Combat;
using UnityEngine;

namespace Towline.Sandbox
{
    /// <summary>Decides when an enemy fires. A burst runs to its end, then the gun reloads. Off
    /// screen it holds fire, because the player cannot shoot back there.</summary>
    public sealed class EnemyGunService
    {
        private const float ReactionSeconds = 0.5f;

        private readonly WeaponConfig _weapon;
        private readonly int _burst;
        private readonly float _reloadSeconds;
        private float _wait;
        private int _left;

        public EnemyGunService(WeaponConfig weapon, int burst, float reloadSeconds, Func<float> random01)
        {
            _weapon = weapon;
            _burst = burst;
            _reloadSeconds = reloadSeconds;
            _wait = reloadSeconds * (0.5f + random01());
        }

        /// <summary>Returns true on each frame a shell leaves the barrel.</summary>
        public bool Tick(float deltaTime, bool playerInSight, bool onScreen)
        {
            _wait -= deltaTime;
            if (!onScreen)
            {
                // Coming into view, it takes a moment before the first shell, so the player sees who fires.
                _left = 0;
                _wait = Mathf.Max(_wait, ReactionSeconds);
                return false;
            }

            if (_wait > 0f || (_left == 0 && !playerInSight))
            {
                return false;
            }

            if (_left == 0)
            {
                _left = _burst;
            }

            _left--;
            _wait = _left > 0 ? 1f / Mathf.Max(0.1f, _weapon.shotsPerSecond) : _reloadSeconds;
            return true;
        }
    }
}
