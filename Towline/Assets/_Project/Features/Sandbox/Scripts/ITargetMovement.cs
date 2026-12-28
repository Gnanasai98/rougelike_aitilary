using UnityEngine;

namespace Towline.Sandbox
{
    public interface ITargetMovement
    {
        Vector3 Position { get; }
        Vector3 Velocity { get; }

        void Tick(float deltaTime, Vector3 playerPosition);
    }
}
