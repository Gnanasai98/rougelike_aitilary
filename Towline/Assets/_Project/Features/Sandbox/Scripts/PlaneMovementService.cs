using UnityEngine;

namespace Towline.Sandbox
{
    /// <summary>Flies straight at the player, passes overhead, then swings round for the next attack.</summary>
    public sealed class PlaneMovementService : ITargetMovement
    {
        private const float PassDistance = 7f;
        private const float MissedDistance = 16f;
        private const float MissedAngle = 60f;
        private const float BreakAwayDegrees = 30f;

        private readonly SandboxConfig _config;
        private readonly float _side;
        private float _heading;
        private float _leaving;
        private bool _attacking = true;

        /// <param name="side">1 or -1: the way it breaks off after an attack.</param>
        public PlaneMovementService(Vector3 position, float heading, SandboxConfig config, float side)
        {
            Position = position;
            _heading = heading;
            _config = config;
            _side = side;
        }

        public Vector3 Position { get; private set; }
        public Vector3 Velocity { get; private set; }

        public void Tick(float deltaTime, Vector3 playerPosition)
        {
            Vector3 offset = playerPosition - Position;
            offset.y = 0f;
            float distance = offset.magnitude;
            float toPlayer = Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg;
            if (_attacking)
            {
                // A plane that is close and pointing elsewhere would only circle, so it flies on and comes back.
                bool missed = distance < MissedDistance && Mathf.Abs(Mathf.DeltaAngle(_heading, toPlayer)) > MissedAngle;
                if (distance < PassDistance || missed)
                {
                    _attacking = false;
                    _leaving = _heading + BreakAwayDegrees * _side;
                }
            }
            else if (distance > _config.planeTurnBackDistance)
            {
                _attacking = true;
            }

            _heading = Mathf.MoveTowardsAngle(
                _heading, _attacking ? toPlayer : _leaving, _config.planeTurnDegreesPerSecond * deltaTime);
            Velocity = Quaternion.Euler(0f, _heading, 0f) * Vector3.forward
                * (_config.planeSpeed * _config.CatchUp(distance));
            Position += Velocity * deltaTime;
        }
    }
}
