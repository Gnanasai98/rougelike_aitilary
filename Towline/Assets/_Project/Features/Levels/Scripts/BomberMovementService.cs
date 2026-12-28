using System;
using Towline.Core;
using UnityEngine;

namespace Towline.Levels
{
    /// <summary>
    /// Passes over the player exactly when its bombs are due, flies on, turns and lines up for the next run.
    /// </summary>
    public sealed class BomberMovementService
    {
        private const float LineUpSeconds = 6.5f;
        private const float StraightOnSeconds = 3.5f;
        private const float SlowestShare = 0.4f;
        private const float FastestShare = 2f;

        private readonly BomberConfig _config;
        private float _heading;
        private float _interval;
        private bool _isLocked;
        private Vector3 _target;

        public BomberMovementService(Vector3 position, float heading, BomberConfig config)
        {
            Position = position;
            _heading = heading;
            _config = config;
            SecondsToDrop = LineUpSeconds;
            _interval = config.secondsBetweenDrops;
        }

        /// <summary>Raised with the place that will be hit and the direction of flight.</summary>
        public event Action<Vector3, Vector3> TargetLocked;
        public event Action Dropped;

        public Vector3 Position { get; private set; }
        public Vector3 Velocity { get; private set; }
        public float SecondsToDrop { get; private set; }
        /// <summary>Set for the second half of the fight, when the runs follow each other faster.</summary>
        public bool IsFurious { get; set; }
        public bool IsBayOpen => SecondsToDrop <= _config.openSecondsBefore
            || (HasDropped && SecondsToDrop > _interval - _config.openSecondsAfter);

        private bool HasDropped { get; set; }

        public void Tick(float deltaTime, Vector3 playerPosition)
        {
            SecondsToDrop -= deltaTime;
            if (!_isLocked)
            {
                _target = playerPosition;
            }

            Vector3 toTarget = (_target - Position).WithoutHeight();
            if (!_isLocked && SecondsToDrop <= _config.warningSeconds)
            {
                _isLocked = true;
                TargetLocked?.Invoke(_target, toTarget.normalized);
            }

            if (SecondsToDrop <= 0f)
            {
                _isLocked = false;
                HasDropped = true;
                _interval = IsFurious ? _config.furiousSecondsBetweenDrops : _config.secondsBetweenDrops;
                SecondsToDrop += _interval;
                Dropped?.Invoke();
            }

            bool flyingOn = HasDropped && SecondsToDrop > _interval - StraightOnSeconds;
            if (!flyingOn)
            {
                float wanted = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
                _heading = Mathf.MoveTowardsAngle(_heading, wanted, _config.turnDegreesPerSecond * deltaTime);
            }

            float speed = _config.cruiseSpeed;
            if (SecondsToDrop < LineUpSeconds)
            {
                // Hurries or dawdles so that it is overhead at the right moment.
                speed = Mathf.Clamp(toTarget.magnitude / Mathf.Max(0.1f, SecondsToDrop),
                    speed * SlowestShare, speed * FastestShare);
            }

            Velocity = Quaternion.Euler(0f, _heading, 0f) * Vector3.forward * speed;
            Position += Velocity * deltaTime;
        }
    }
}
