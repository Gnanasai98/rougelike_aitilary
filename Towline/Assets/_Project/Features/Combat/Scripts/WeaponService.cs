using System;
using Towline.Accuracy;
using UnityEngine;

namespace Towline.Combat
{
    /// <summary>Turret turning, fire rate, barrel order and spread for one weapon.</summary>
    public sealed class WeaponService : IWeaponService
    {
        private readonly IAccuracyService _accuracy;
        private readonly Func<float> _random01;
        private float _cooldown;
        private int _nextBarrel;

        public WeaponService(WeaponConfig config, IAccuracyService accuracy, Func<float> random01)
        {
            Config = config;
            _accuracy = accuracy;
            _random01 = random01;
        }

        public WeaponConfig Config { get; }
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }

        public float SpreadDegrees =>
            Config.usesAccuracySystem ? _accuracy.SpreadDegrees : Config.fixedSpreadDegrees;

        /// <summary>Turns toward a world direction. Yaw and Pitch are world angles; positive pitch looks up.</summary>
        public void Aim(float deltaTime, Vector3 worldDirection)
        {
            float flat = new Vector2(worldDirection.x, worldDirection.z).magnitude;
            if (flat < 0.001f && Mathf.Abs(worldDirection.y) < 0.001f)
            {
                return;
            }

            float yaw = Mathf.Atan2(worldDirection.x, worldDirection.z) * Mathf.Rad2Deg;
            float pitch = Mathf.Clamp(
                Mathf.Atan2(worldDirection.y, flat) * Mathf.Rad2Deg, Config.minPitch, Config.maxPitch);

            float tracking = Config.usesAccuracySystem ? _accuracy.TrackingFactor : 1f;
            float step = Config.turnDegreesPerSecond * tracking * deltaTime;
            Yaw = Mathf.MoveTowardsAngle(Yaw, yaw, step);
            Pitch = Mathf.MoveTowards(Pitch, pitch, step);
        }

        public bool TryFire(float deltaTime, bool triggerHeld, int barrelCount, out int barrel)
        {
            barrel = _nextBarrel;
            _cooldown = Mathf.Max(0f, _cooldown - deltaTime);
            if (!triggerHeld || _cooldown > 0f)
            {
                return false;
            }

            float rate = Config.shotsPerSecond * (Config.usesAccuracySystem ? _accuracy.FireRateFactor : 1f);
            _cooldown = 1f / Mathf.Max(0.01f, rate);
            _nextBarrel = (_nextBarrel + 1) % barrelCount;
            return true;
        }

        public Vector3 ApplySpread(Vector3 direction)
        {
            direction.Normalize();
            Vector3 side = Vector3.Cross(Mathf.Abs(direction.y) > 0.99f ? Vector3.forward : Vector3.up, direction)
                .normalized;
            Vector3 up = Vector3.Cross(direction, side);

            // Square root keeps shots evenly spread over the cone instead of bunching in the middle.
            float radius = Mathf.Tan(SpreadDegrees * Mathf.Deg2Rad) * Mathf.Sqrt(_random01());
            float angle = _random01() * Mathf.PI * 2f;
            return (direction + (side * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * radius).normalized;
        }
    }
}
