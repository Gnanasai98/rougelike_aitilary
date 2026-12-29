using System.Collections.Generic;
using UnityEngine;

namespace Towline.Levels
{
    /// <summary>
    /// Knows the exact shape of the ground the player may drive on: the area inside any of the borders, without the
    /// islands of trees and houses in it.
    /// </summary>
    public sealed class LevelOutlineService
    {
        private readonly IReadOnlyList<LevelLoop> _borders;
        private readonly IReadOnlyList<LevelLoop> _islands;

        public LevelOutlineService(IReadOnlyList<LevelLoop> borders, IReadOnlyList<LevelLoop> islands)
        {
            _borders = borders;
            _islands = islands;
        }

        /// <param name="margin">How far away from every edge the position has to be, in metres.</param>
        public bool Contains(Vector3 position, float margin = 0f)
        {
            Vector2 spot = Seen(position);
            return IsInAny(_borders, spot, margin) && !IsNearAny(_islands, spot, margin);
        }

        /// <summary>The position itself, or the closest one that keeps the margin.</summary>
        public Vector3 Nearest(Vector3 position, float margin)
        {
            if (Contains(position, margin))
            {
                return position;
            }

            Vector2 spot = Seen(position);
            float shortest = float.MaxValue;
            Vector3 best = position;
            foreach (IReadOnlyList<LevelLoop> loops in new[] { _borders, _islands })
            {
                foreach (LevelLoop loop in loops)
                {
                    for (int i = 0; i < loop.points.Length; i++)
                    {
                        Vector2 a = loop.points[i];
                        Vector2 b = loop.points[(i + 1) % loop.points.Length];
                        Vector2 edge = Closest(a, b, spot);
                        float distance = (edge - spot).sqrMagnitude;
                        if (distance >= shortest)
                        {
                            continue;
                        }

                        Vector2 across = Vector2.Perpendicular(b - a).normalized * (margin * 1.15f);
                        foreach (Vector2 way in new[] { across, -across })
                        {
                            Vector3 candidate = new Vector3(edge.x + way.x, position.y, edge.y + way.y);
                            if (Contains(candidate, margin))
                            {
                                shortest = distance;
                                best = candidate;
                            }
                        }
                    }
                }
            }

            return best;
        }

        private static bool IsInAny(IReadOnlyList<LevelLoop> loops, Vector2 spot, float margin)
        {
            foreach (LevelLoop loop in loops)
            {
                if (IsInside(loop.points, spot) && (margin <= 0f || !IsNearEdge(loop.points, spot, margin)))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsNearAny(IReadOnlyList<LevelLoop> loops, Vector2 spot, float margin)
        {
            foreach (LevelLoop loop in loops)
            {
                if (IsInside(loop.points, spot) || (margin > 0f && IsNearEdge(loop.points, spot, margin)))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>A line from the spot to the east crosses the edge an odd number of times only from the inside.</summary>
        private static bool IsInside(Vector2[] points, Vector2 spot)
        {
            bool inside = false;
            for (int i = 0, last = points.Length - 1; i < points.Length; last = i++)
            {
                Vector2 a = points[i];
                Vector2 b = points[last];
                if (a.y > spot.y != b.y > spot.y && spot.x < (b.x - a.x) * (spot.y - a.y) / (b.y - a.y) + a.x)
                {
                    inside = !inside;
                }
            }

            return inside;
        }

        private static bool IsNearEdge(Vector2[] points, Vector2 spot, float distance)
        {
            for (int i = 0, last = points.Length - 1; i < points.Length; last = i++)
            {
                if ((Closest(points[last], points[i], spot) - spot).sqrMagnitude < distance * distance)
                {
                    return true;
                }
            }

            return false;
        }

        private static Vector2 Closest(Vector2 a, Vector2 b, Vector2 spot)
        {
            Vector2 line = b - a;
            float along = line.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(spot - a, line) / line.sqrMagnitude) : 0f;
            return a + line * along;
        }

        private static Vector2 Seen(Vector3 position)
        {
            return new Vector2(position.x, position.z);
        }
    }
}
