using UnityEngine;

namespace Towline.Sandbox
{
    /// <summary>Flies a figure of eight at constant height and roughly constant speed.</summary>
    public sealed class PlaneMovementService : ITargetMovement
    {
        private readonly Vector3 _center;
        private readonly float _radius;
        private readonly float _speed;
        private float _phase;

        public PlaneMovementService(Vector3 center, float radius, float speed, float startPhase)
        {
            _center = center;
            _radius = radius;
            _speed = speed;
            _phase = startPhase;
            Position = PointAt(_phase);
            Velocity = TangentAt(_phase).normalized * _speed;
        }

        public Vector3 Position { get; private set; }
        public Vector3 Velocity { get; private set; }

        public void Tick(float deltaTime, Vector3 playerPosition)
        {
            // Dividing by the tangent length keeps the ground speed even around the curve.
            _phase += _speed * deltaTime / Mathf.Max(0.1f, TangentAt(_phase).magnitude);
            Position = PointAt(_phase);
            Velocity = TangentAt(_phase).normalized * _speed;
        }

        private Vector3 PointAt(float phase)
        {
            return _center + new Vector3(Mathf.Sin(phase), 0f, Mathf.Sin(phase * 2f) * 0.5f) * _radius;
        }

        private Vector3 TangentAt(float phase)
        {
            return new Vector3(Mathf.Cos(phase), 0f, Mathf.Cos(phase * 2f)) * _radius;
        }
    }
}
