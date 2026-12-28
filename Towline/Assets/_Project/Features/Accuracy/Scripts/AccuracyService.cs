using UnityEngine;

namespace Towline.Accuracy
{
    /// <summary>Moving is inaccurate, stopping slowly helps, planting the outriggers gives full precision.</summary>
    public sealed class AccuracyService : IAccuracyService
    {
        private readonly AccuracyConfig _config;

        public AccuracyService(AccuracyConfig config)
        {
            _config = config;
            Accuracy = config.movingAccuracy;
        }

        public CombatStance Stance { get; private set; } = CombatStance.Idle;
        public CombatStance? ForcedStance { get; private set; }
        public float Accuracy { get; private set; }

        public float SpreadDegrees =>
            Mathf.Lerp(_config.spreadAtZeroAccuracy, _config.spreadAtFullAccuracy, Accuracy);

        public float FireRateFactor => Mathf.Lerp(_config.movingFireRate, 1f, Steadiness);
        public float TrackingFactor => Mathf.Lerp(_config.movingTracking, 1f, Steadiness);

        private float Steadiness =>
            Mathf.InverseLerp(_config.movingAccuracy, _config.deployedAccuracy, Accuracy);

        public void Tick(float deltaTime, bool isMoving, bool isDeployed)
        {
            Stance = ForcedStance ?? Resolve(isMoving, isDeployed);

            float target = TargetFor(Stance);
            float seconds = RampFor(Stance);
            float range = Mathf.Max(0.01f, _config.deployedAccuracy - _config.movingAccuracy);
            if (Stance == CombatStance.Idle)
            {
                range = Mathf.Max(0.01f, _config.idleAccuracy - _config.movingAccuracy);
            }

            Accuracy = Mathf.MoveTowards(Accuracy, target, range / Mathf.Max(0.01f, seconds) * deltaTime);
        }

        /// <summary>Debug tool: pins a stance and jumps straight to its accuracy. Null returns to normal play.</summary>
        public void ForceStance(CombatStance? stance)
        {
            ForcedStance = stance;
            if (stance.HasValue)
            {
                Stance = stance.Value;
                Accuracy = TargetFor(stance.Value);
            }
        }

        private static CombatStance Resolve(bool isMoving, bool isDeployed)
        {
            if (isDeployed)
            {
                return CombatStance.Deployed;
            }

            return isMoving ? CombatStance.Moving : CombatStance.Idle;
        }

        private float TargetFor(CombatStance stance)
        {
            switch (stance)
            {
                case CombatStance.Moving: return _config.movingAccuracy;
                case CombatStance.Idle: return _config.idleAccuracy;
                default: return _config.deployedAccuracy;
            }
        }

        private float RampFor(CombatStance stance)
        {
            switch (stance)
            {
                case CombatStance.Moving: return _config.movingDropSeconds;
                case CombatStance.Idle: return _config.idleRampSeconds;
                default: return _config.deployedRampSeconds;
            }
        }
    }
}
