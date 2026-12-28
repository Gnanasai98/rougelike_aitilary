using System;
using UnityEngine;

namespace Towline.Sandbox
{
    /// <summary>
    /// Follows the route to the player and halts once it is close and has a clear shot. It steers round other enemies,
    /// and if they hold it up for too long it squeezes past, so it always arrives.
    /// </summary>
    public sealed class TankMovementService : ITargetMovement
    {
        private const float DecisionSeconds = 0.25f;
        private const float NextStep = 1f;
        private const float LookAhead = 3.5f;
        private const float ClosestDistance = 4f;
        private const float PatienceSeconds = 4f;
        private const float SqueezeSeconds = 3f;
        private const float TurnDegreesPerSecond = 90f;
        private const float TurningSpeedShare = 0.2f;
        private static readonly float[] Detours = { 35f, -35f, 70f, -70f, 105f, -105f };

        private readonly SandboxConfig _config;
        private readonly IRouteService _routes;
        private readonly Func<Vector3, bool> _isOccupied;
        private readonly Func<bool> _hasClearShot;
        private float _untilDecision;
        private float _heldUp;
        private float _squeezing;
        private Vector3 _direction;
        private Vector3 _facing;

        /// <param name="isOccupied">Whether another enemy is at a position.</param>
        /// <param name="hasClearShot">Whether a shell fired now would reach the player.</param>
        public TankMovementService(
            Vector3 position, Vector3 facing, SandboxConfig config, IRouteService routes,
            Func<Vector3, bool> isOccupied, Func<bool> hasClearShot)
        {
            Position = position;
            _facing = facing;
            _config = config;
            _routes = routes;
            _isOccupied = isOccupied;
            _hasClearShot = hasClearShot;
        }

        public Vector3 Position { get; private set; }
        public Vector3 Velocity { get; private set; }

        public void Tick(float deltaTime, Vector3 playerPosition)
        {
            Vector3 offset = playerPosition - Position;
            offset.y = 0f;
            float distance = offset.magnitude;
            _untilDecision -= deltaTime;
            _squeezing -= deltaTime;
            if (_untilDecision <= 0f)
            {
                _untilDecision = DecisionSeconds;
                bool arrived = distance <= ClosestDistance || (distance <= _config.tankStopDistance && _hasClearShot());
                _direction = arrived ? Vector3.zero : ChooseDirection(_routes.DirectionFrom(Position));
            }

            // Tracks cannot slide sideways: it slows down until it has turned the way it wants to go.
            _facing = Vector3.RotateTowards(_facing, _direction, TurnDegreesPerSecond * Mathf.Deg2Rad * deltaTime, 0f);
            float speed = _config.tankSpeed * _config.CatchUp(distance)
                * Mathf.Max(TurningSpeedShare, Vector3.Dot(_facing, _direction));
            Velocity = _direction * speed;
            Position += Velocity * deltaTime;
        }

        private Vector3 ChooseDirection(Vector3 route)
        {
            if (_squeezing > 0f || !IsOccupied(route))
            {
                _heldUp = Mathf.Max(0f, _heldUp - DecisionSeconds);
                return route;
            }

            _heldUp += DecisionSeconds;
            if (_heldUp >= PatienceSeconds)
            {
                _heldUp = 0f;
                _squeezing = SqueezeSeconds;
                return route;
            }

            foreach (float angle in Detours)
            {
                Vector3 direction = Quaternion.Euler(0f, angle, 0f) * route;
                if (_routes.IsOpen(Position + direction * NextStep) && _routes.IsOpen(Position + direction * LookAhead)
                    && !IsOccupied(direction))
                {
                    return direction;
                }
            }

            return Vector3.zero;
        }

        private bool IsOccupied(Vector3 direction)
        {
            return _isOccupied(Position + direction * NextStep) || _isOccupied(Position + direction * LookAhead);
        }
    }
}
