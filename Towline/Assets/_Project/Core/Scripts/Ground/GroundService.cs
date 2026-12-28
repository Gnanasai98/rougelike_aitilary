using UnityEngine;

namespace Towline.Core
{
    /// <summary>Answers questions about the terrain by looking straight down at its colliders.</summary>
    public sealed class GroundService : IGroundService
    {
        private const float Ceiling = 60f;
        private const float RayLength = 90f;

        public float HeightAt(Vector3 position)
        {
            Vector3 from = new Vector3(position.x, Ceiling, position.z);
            return Physics.Raycast(from, Vector3.down, out RaycastHit hit, RayLength, Layers.GroundMask) ? hit.point.y : 0f;
        }

        public Vector3 OnGround(Vector3 position, float above = 0f)
        {
            position.y = HeightAt(position) + above;
            return position;
        }

        public Quaternion Rest(Vector3 position, float heading, float halfLength, float halfWidth)
        {
            Quaternion yaw = Quaternion.Euler(0f, heading, 0f);
            Vector3 ahead = yaw * Vector3.forward * halfLength;
            Vector3 side = yaw * Vector3.right * halfWidth;
            Vector3 forward = OnGround(position + ahead) - OnGround(position - ahead);
            Vector3 right = OnGround(position + side) - OnGround(position - side);
            return Quaternion.LookRotation(forward, Vector3.Cross(forward, right));
        }
    }
}
