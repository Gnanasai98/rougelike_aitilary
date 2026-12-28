using UnityEngine;

namespace Towline.Sandbox
{
    public sealed class StaticMovementService : ITargetMovement
    {
        public StaticMovementService(Vector3 position)
        {
            Position = position;
        }

        public Vector3 Position { get; }
        public Vector3 Velocity => Vector3.zero;

        public void Tick(float deltaTime, Vector3 playerPosition)
        {
        }
    }
}
