using System.Collections.Generic;
using System.Linq;
using Towline.Core;
using Towline.Sandbox;
using UnityEngine;

namespace Towline.Levels
{
    /// <summary>
    /// One hand-made level in the scene. Its borders follow the fences, trees, walls and houses that stand round it, so
    /// the player can drive exactly as far as it looks.
    /// </summary>
    public sealed class LevelAreaComponent : MonoBehaviour
    {
        private const float AirEntryDistance = 72f;
        private const float AirEntrySpacing = 14f;
        private const float GroundEntryDistance = 62f;
        private const float GroundEntrySpacing = 6f;
        private const float ClosestEntry = 48f;
        private const float FurthestEntry = 105f;
        private const float WrongSideCost = 32f;
        private const float GateHalfWidth = 5f;
        private const float GateRoadLength = 36f;
        private const float FirstBehindGate = 9f;
        private const float HighAbove = 60f;
        private const float LowestShore = -0.8f;
        private const float PlayerMargin = 3f;

        [Tooltip("Invisible walls that keep the player in the level. Enemies drive through them.")]
        [SerializeField] private GameObject playerLimits;
        [SerializeField] private Vector3 startPosition;
        [SerializeField] private float startHeading;
        [Tooltip("Half the width of the square in which tanks look for their way.")]
        [SerializeField] private float halfSize = 170f;
        [Tooltip("The player drives inside any of these.")]
        [SerializeField] private LevelLoop[] borders;
        [Tooltip("Woods, houses and rocks inside the borders.")]
        [SerializeField] private LevelLoop[] islands;
        [SerializeField] private LevelGatePlace[] gates;

        private CrushableComponent[] _crushables;
        private LevelZoneComponent[] _zones;
        private LevelOutlineService _outline;

        public IRouteService Routes { get; private set; }
        public Pose StartPose => new Pose(startPosition, Quaternion.Euler(0f, startHeading, 0f));
        public float HalfSize => halfSize;
        public IReadOnlyList<LevelLoop> Borders => borders;
        public IReadOnlyList<LevelZoneComponent> Zones => _zones ??= GetComponentsInChildren<LevelZoneComponent>(true);
        private LevelOutlineService Outline => _outline ??= new LevelOutlineService(borders, islands);

        /// <summary>Used once by the scene builder.</summary>
        public void Describe(GameObject limits, Pose start, float half, LevelLoop[] outer, LevelLoop[] inner, LevelGatePlace[] ways)
        {
            playerLimits = limits;
            startPosition = start.position;
            startHeading = start.rotation.eulerAngles.y;
            halfSize = half;
            borders = outer;
            islands = inner;
            gates = ways;
        }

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
                // Looked at once, while the player's limits are away, so that they do not block the gates.
                IGroundService ground = ServiceLocator.Get<IGroundService>();
                Routes = new RouteService(halfSize, position => !(Contains(position) || IsBehindGate(position))
                    || !HasGround(position) || TankProbe.IsWalled(ground, position));
                Routes.SetGoal(startPosition);
            }

            playerLimits.SetActive(true);
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        /// <summary>Whether the player may drive here.</summary>
        /// <param name="margin">How far away from every edge the position has to be, in metres.</param>
        public bool Contains(Vector3 position, float margin = 0f)
        {
            return Outline.Contains(position, margin);
        }

        /// <summary>
        /// Where a tank comes in: off screen and with a way to the player. It waits behind a gate on the given side if
        /// there is one, otherwise it comes from a far part of the level.
        /// </summary>
        public Pose GroundEntry(LevelSide side, int number, Vector3 player)
        {
            Vector3 outward = Outward(side);
            Vector3 best = Inside(outward, number, player);
            float lowest = Cost(best, outward, player);
            foreach (LevelGatePlace gate in gates)
            {
                Vector2 spot = gate.position + gate.outward * (FirstBehindGate + number % 4 * GroundEntrySpacing);
                Vector3 position = Routes.NearestReachable(new Vector3(spot.x, 0f, spot.y));
                // Preferred to a tank that appears out of nowhere between the hedges.
                float cost = Cost(position, outward, player) - WrongSideCost;
                if (cost < lowest)
                {
                    lowest = cost;
                    best = position;
                }
            }

            Vector3 inward = (player - best).WithoutHeight();
            return new Pose(ServiceLocator.Get<IGroundService>().OnGround(best), Quaternion.LookRotation(inward));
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
            return Routes.NearestReachable(Outline.Nearest(position, PlayerMargin)).WithoutHeight();
        }

        /// <summary>Somewhere in the level where the player can drive.</summary>
        public Vector3 RandomPlace()
        {
            LevelLoop loop = borders[Random.Range(0, borders.Length)];
            Vector2 low = loop.points.Aggregate(Vector2.Min);
            Vector2 high = loop.points.Aggregate(Vector2.Max);
            return NearestForPlayer(new Vector3(Random.Range(low.x, high.x), 0f, Random.Range(low.y, high.y)));
        }

        /// <summary>The best of the four sides where the level has room behind the edge of the screen.</summary>
        private Vector3 Inside(Vector3 outward, int number, Vector3 player)
        {
            Vector3 best = player;
            float lowest = float.MaxValue;
            for (int turn = 0; turn < 8; turn++)
            {
                Vector3 way = Quaternion.Euler(0f, turn * 45f, 0f) * outward;
                Vector3 position = Routes.NearestReachable(player.WithoutHeight() + way * GroundEntryDistance
                    + Vector3.Cross(Vector3.up, way) * Beside(number, GroundEntrySpacing));
                float cost = Cost(position, outward, player);
                if (cost < lowest)
                {
                    lowest = cost;
                    best = position;
                }
            }

            return best;
        }

        private static float Cost(Vector3 position, Vector3 outward, Vector3 player)
        {
            Vector3 offset = (position - player).WithoutHeight();
            float distance = offset.magnitude;
            float cost = Mathf.Abs(distance - GroundEntryDistance)
                + (1f - Vector3.Dot(offset.normalized, outward)) * WrongSideCost;
            return distance < ClosestEntry ? cost + 1000f - distance : distance > FurthestEntry ? cost + 200f : cost;
        }

        private bool IsBehindGate(Vector3 position)
        {
            Vector2 spot = new Vector2(position.x, position.z);
            foreach (LevelGatePlace gate in gates)
            {
                Vector2 offset = spot - gate.position;
                float along = Vector2.Dot(offset, gate.outward);
                float across = Vector2.Dot(offset, Vector2.Perpendicular(gate.outward));
                if (along > -8f && along < GateRoadLength && Mathf.Abs(across) < GateHalfWidth)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>False where there is only water, or the bottom of the sea.</summary>
        private static bool HasGround(Vector3 position)
        {
            Vector3 from = position.WithoutHeight() + Vector3.up * HighAbove;
            return Physics.Raycast(from, Vector3.down, out RaycastHit hit, HighAbove * 2f, Layers.GroundMask)
                && hit.point.y > LowestShore;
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
