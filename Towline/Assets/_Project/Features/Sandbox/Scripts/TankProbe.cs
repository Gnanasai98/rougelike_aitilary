using Towline.Core;
using UnityEngine;

namespace Towline.Sandbox
{
    /// <summary>Asks the physics what stands round a tank. Things with a body can move or be shot; the rest never does.</summary>
    public static class TankProbe
    {
        private const float Clearance = 1.6f;
        private const float AboveGround = 0.4f;
        private const float ShellRadius = 0.3f;
        private const int ShellMask = Layers.EnemyShellMask & ~(1 << Layers.Player);
        private static readonly Collider[] Nearby = new Collider[32];
        private static readonly RaycastHit[] Hits = new RaycastHit[32];

        /// <summary>Whether a building, rock, wall or river keeps a tank from standing here.</summary>
        public static bool IsWalled(IGroundService ground, Vector3 position)
        {
            int count = Overlap(ground, position);
            for (int i = 0; i < count; i++)
            {
                if (Nearby[i].attachedRigidbody == null)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whether another enemy is standing here.</summary>
        public static bool IsOccupied(IGroundService ground, Vector3 position, Transform self)
        {
            int count = Overlap(ground, position);
            for (int i = 0; i < count; i++)
            {
                if (Nearby[i].attachedRigidbody != null && Nearby[i].transform != self)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whether a shell would get there without hitting a building or a hill.</summary>
        public static bool HasClearShot(Vector3 from, Vector3 to)
        {
            Vector3 path = to - from;
            int count = Physics.SphereCastNonAlloc(
                from, ShellRadius, path.normalized, Hits, path.magnitude, ShellMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (Hits[i].collider.attachedRigidbody == null)
                {
                    return false;
                }
            }

            return true;
        }

        private static int Overlap(IGroundService ground, Vector3 position)
        {
            return Physics.OverlapSphereNonAlloc(
                ground.OnGround(position, Clearance + AboveGround), Clearance, Nearby, Layers.ObstacleMask,
                QueryTriggerInteraction.Ignore);
        }
    }
}
