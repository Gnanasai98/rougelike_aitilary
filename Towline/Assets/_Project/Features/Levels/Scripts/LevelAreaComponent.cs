using Towline.Core;
using Towline.Sandbox;
using UnityEngine;

namespace Towline.Levels
{
    /// <summary>One hand-made level in the scene, built round the origin, where the player starts.</summary>
    public sealed class LevelAreaComponent : MonoBehaviour
    {
        private const float AirEntryDistance = 72f;
        private const float AirEntrySpacing = 14f;
        private const float GroundEntryDistance = 60f;
        private const float GroundEntrySpacing = 6f;
        private const float ClosestEntry = 48f;
        private const float HighAbove = 60f;
        private const float LowestShore = -0.8f;

        [Tooltip("Invisible walls that keep the player in the level. Enemies drive through them.")]
        [SerializeField] private GameObject playerLimits;
        [Tooltip("Half the size of the ground inside those walls, east and north.")]
        [SerializeField] private float limitEast = 66f;
        [SerializeField] private float limitNorth = 66f;
        [Tooltip("Half the width of the square in which tanks look for their way.")]
        [SerializeField] private float halfSize = 126f;

        private CrushableComponent[] _crushables;

        public IRouteService Routes { get; private set; }
        public Vector2 PlayerLimits => new Vector2(limitEast, limitNorth);

        /// <summary>Shows this level and works out where tanks can drive in it.</summary>
        public void Open()
        {
            playerLimits.SetActive(false);
            gameObject.SetActive(true);
            _crushables ??= GetComponentsInChildren<CrushableComponent>(true);
            foreach (CrushableComponent item in _crushables)
            {
                item.Restore();
            }

            Physics.SyncTransforms();
            if (Routes == null)
            {
                // Looked at once, while the player's limits are away, so that they do not block the tanks' roads.
                IGroundService ground = ServiceLocator.Get<IGroundService>();
                Routes = new RouteService(halfSize, position => !HasGround(position) || TankProbe.IsWalled(ground, position));
                Routes.SetGoal(Vector3.zero);
            }

            playerLimits.SetActive(true);
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        /// <summary>Where a tank comes in: off screen on the given side of the player, and with a way to them.</summary>
        public Pose GroundEntry(LevelSide side, int number, Vector3 player)
        {
            Vector3 position = GroundEntryOn(Outward(side), number, player);
            if ((position - player).WithoutHeight().magnitude < ClosestEntry)
            {
                // The player stands close to that edge of the map, so there is no room behind the screen's edge.
                position = GroundEntryOn(-Outward(side), number, player);
            }

            Vector3 inward = (player - position).WithoutHeight();
            return new Pose(ServiceLocator.Get<IGroundService>().OnGround(position), Quaternion.LookRotation(inward));
        }

        public Pose AirEntry(LevelSide side, int number, float height, Vector3 player)
        {
            Vector3 outward = Outward(side);
            Vector3 position = player.WithoutHeight() + outward * AirEntryDistance
                + Vector3.Cross(Vector3.up, outward) * Beside(number, AirEntrySpacing);
            return new Pose(position + Vector3.up * height, Quaternion.LookRotation(-outward));
        }

        /// <summary>The closest place the player's unit can drive to.</summary>
        public Vector3 NearestForPlayer(Vector3 position)
        {
            const float margin = 3f;
            position.x = Mathf.Clamp(position.x, margin - limitEast, limitEast - margin);
            position.z = Mathf.Clamp(position.z, margin - limitNorth, limitNorth - margin);
            return Routes.NearestReachable(position).WithoutHeight();
        }

        /// <summary>False where there is only water, or the bottom of the sea.</summary>
        private static bool HasGround(Vector3 position)
        {
            Vector3 from = position.WithoutHeight() + Vector3.up * HighAbove;
            return Physics.Raycast(from, Vector3.down, out RaycastHit hit, HighAbove * 2f, Layers.GroundMask)
                && hit.point.y > LowestShore;
        }

        private Vector3 GroundEntryOn(Vector3 outward, int number, Vector3 player)
        {
            Vector3 position = player.WithoutHeight() + outward * GroundEntryDistance
                + Vector3.Cross(Vector3.up, outward) * Beside(number, GroundEntrySpacing);
            position.x = Mathf.Clamp(position.x, -halfSize, halfSize);
            position.z = Mathf.Clamp(position.z, -halfSize, halfSize);
            return Routes.NearestReachable(position);
        }

        private static Vector3 Outward(LevelSide side)
        {
            return Quaternion.Euler(0f, (int)side * 90f, 0f) * Vector3.forward;
        }

        /// <summary>0, then one place to each side in turn.</summary>
        private static float Beside(int number, float spacing)
        {
            return (number + 1) / 2 * (number % 2 == 0 ? 1f : -1f) * spacing;
        }
    }
}
