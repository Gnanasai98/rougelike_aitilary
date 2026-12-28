using System;
using UnityEngine;

namespace Towline.Sandbox
{
    /// <summary>
    /// Rolls slowly toward the player and halts at a set distance. When something is in the way it tries wider and
    /// wider angles, staying on the side it chose until the straight way is open again.
    /// </summary>
    public sealed class TankMovementService : ITargetMovement
    {
        private const float DecisionSeconds = 0.25f;
        private const float NextStep = 1f;
        private const float LookAhead = 3.5f;
        private static readonly float[] Detours = { 35f, 70f, 105f, 140f };

        private readonly float _speed;
        private readonly float _stopDistance;
        private readonly Func<Vector3, bool> _isBlocked;
        private float _untilDecision;
        private float _side = 1f;
        private bool _detouring;
        private Vector3 _direction;

        /// <param name="isBlocked">Whether a tank could not stand at a position.</param>
        public TankMovementService(Vector3 position, float speed, float stopDistance, Func<Vector3, bool> isBlocked)
        {
            Position = position;
            _speed = speed;
            _stopDistance = stopDistance;
            _isBlocked = isBlocked;
        }

        public Vector3 Position { get; private set; }
        public Vector3 Velocity { get; private set; }

        public void Tick(float deltaTime, Vector3 playerPosition)
        {
            Vector3 offset = playerPosition - Position;
            offset.y = 0f;
            _untilDecision -= deltaTime;
            if (_untilDecision <= 0f)
            {
                _untilDecision = DecisionSeconds;
                _direction = offset.magnitude > _stopDistance ? ChooseDirection(offset.normalized) : Vector3.zero;
            }

            Velocity = _direction * _speed;
            Position += Velocity * deltaTime;
        }

        private Vector3 ChooseDirection(Vector3 straight)
        {
            if (IsOpen(straight))
            {
                _detouring = false;
                return straight;
            }

            if (!_detouring)
            {
                _detouring = true;
                _side = IsOpen(Turn(straight, Detours[0])) || IsOpen(Turn(straight, Detours[1])) ? 1f : -1f;
            }

            foreach (float angle in Detours)
            {
                Vector3 direction = Turn(straight, angle * _side);
                if (IsOpen(direction))
                {
                    return direction;
                }
            }

            _side = -_side;
            return Vector3.zero;
        }

        private bool IsOpen(Vector3 direction)
        {
            return !_isBlocked(Position + direction * NextStep) && !_isBlocked(Position + direction * LookAhead);
        }

        private static Vector3 Turn(Vector3 direction, float degrees)
        {
            return Quaternion.Euler(0f, degrees, 0f) * direction;
        }
    }
}
