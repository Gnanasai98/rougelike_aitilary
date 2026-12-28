using UnityEngine;

namespace Towline.Suspension
{
    /// <summary>A damped spring: moves toward its target, overshoots a little and settles.</summary>
    public sealed class SpringService
    {
        private const float LongestStep = 0.02f;

        private readonly float _stiffness;
        private readonly float _damping;
        private float _velocity;

        /// <param name="frequency">Bounces per second.</param>
        /// <param name="damping">One settles without overshoot; lower values bounce longer.</param>
        public SpringService(float frequency, float damping)
        {
            float angular = frequency * Mathf.PI * 2f;
            _stiffness = angular * angular;
            _damping = 2f * damping * angular;
        }

        public float Value { get; private set; }

        public void Tick(float deltaTime, float target)
        {
            // Short steps keep a stiff spring stable when the frame rate drops.
            for (float left = Mathf.Min(deltaTime, 0.1f); left > 0f; left -= LongestStep)
            {
                float step = Mathf.Min(left, LongestStep);
                _velocity += ((target - Value) * _stiffness - _velocity * _damping) * step;
                Value += _velocity * step;
            }
        }

        public void Kick(float velocity)
        {
            _velocity += velocity;
        }

        public void Reset()
        {
            Value = 0f;
            _velocity = 0f;
        }
    }
}
