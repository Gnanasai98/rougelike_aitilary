using System;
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
        private const float GroundEntrySpacing = 2.4f;

        [SerializeField] private LevelGateComponent[] gates;
        [Tooltip("Invisible walls that keep the player in the level. Enemies drive through them.")]
        [SerializeField] private GameObject playerLimits;
        [Tooltip("Half the width of the square in which tanks look for their way.")]
        [SerializeField] private float halfSize = 88f;

        public IRouteService Routes { get; private set; }

        /// <summary>Shows this level and works out where tanks can drive in it.</summary>
        public void Open()
        {
            playerLimits.SetActive(false);
            gameObject.SetActive(true);
            Physics.SyncTransforms();
            if (Routes == null)
            {
                // Looked at once, while the player's limits are away, so that they do not block the tanks' roads.
                IGroundService ground = ServiceLocator.Get<IGroundService>();
                Routes = new RouteService(halfSize, position => TankProbe.IsWalled(ground, position));
                Routes.SetGoal(Vector3.zero);
            }

            playerLimits.SetActive(true);
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        public Pose GroundEntry(LevelSide side, int number)
        {
            Transform gate = Array.Find(gates, item => item.Side == side).transform;
            float beside = (number % 2 == 0 ? 1f : -1f) * GroundEntrySpacing;
            Vector3 position = Routes.NearestReachable(gate.position + gate.right * beside);
            return new Pose(ServiceLocator.Get<IGroundService>().OnGround(position), gate.rotation);
        }

        public Pose AirEntry(LevelSide side, int number, float height)
        {
            Quaternion inward = Quaternion.Euler(0f, 180f + (int)side * 90f, 0f);
            float beside = ((number + 1) / 2) * (number % 2 == 0 ? 1f : -1f) * AirEntrySpacing;
            Vector3 position = inward * new Vector3(beside, 0f, -AirEntryDistance);
            return new Pose(position + Vector3.up * height, inward);
        }
    }
}
