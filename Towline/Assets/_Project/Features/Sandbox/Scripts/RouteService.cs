using System;
using System.Collections.Generic;
using UnityEngine;

namespace Towline.Sandbox
{
    /// <summary>
    /// Lays a grid over the map and spreads outward from the goal, so every spot knows how far it still has to drive.
    /// Any number of tanks share the result: each one simply heads for the lower numbers.
    /// </summary>
    public sealed class RouteService : IRouteService
    {
        // An even spacing puts a row of spots on the middle of every bridge and ramp, which stand on a 20 m grid.
        private const float Spacing = 2f;
        private const int StraightCost = 10;
        private const int DiagonalCost = 14;
        private const int CloseToWallCost = 8;
        private const int Steps = StraightCost + DiagonalCost + CloseToWallCost;
        private const int Unreached = int.MaxValue;
        private const int SpotsAhead = 8;
        private const float GoalReach = 3f;
        private const float SightStep = 0.5f;

        /// <summary>How far off a grid line still counts as on it, as a share of the spacing.</summary>
        private const float OnLine = 0.2f;

        private readonly Func<Vector3, bool> _isWalled;
        private readonly int _half;
        private readonly int _size;
        private readonly bool[] _open;
        private readonly int[] _extraCost;
        private readonly int[] _distance;
        private readonly List<int>[] _queue = new List<int>[Steps];
        private bool _scanned;
        private int _goal = -1;

        /// <param name="halfSize">Half the width of the square map, centred on the origin.</param>
        /// <param name="isWalled">Whether something that never moves keeps a tank from standing at a position.</param>
        public RouteService(float halfSize, Func<Vector3, bool> isWalled)
        {
            _isWalled = isWalled;
            _half = Mathf.FloorToInt(halfSize / Spacing);
            _size = _half * 2 + 1;
            _open = new bool[_size * _size];
            _extraCost = new int[_size * _size];
            _distance = new int[_size * _size];
            for (int i = 0; i < Steps; i++)
            {
                _queue[i] = new List<int>();
            }
        }

        public void SetGoal(Vector3 position)
        {
            if (!_scanned)
            {
                Scan();
            }

            int spot = SpotAt(position);
            if (spot != _goal)
            {
                _goal = spot;
                Spread(position);
            }
        }

        public bool IsOpen(Vector3 position)
        {
            return IsInside(position) && _open[SpotAt(position)];
        }

        public bool CanReachGoal(Vector3 position)
        {
            return IsInside(position) && _distance[SpotAt(position)] != Unreached;
        }

        public Vector3 NearestReachable(Vector3 position)
        {
            int nearest = Nearest(position, spot => _distance[spot] != Unreached);
            return nearest < 0 ? position : PositionOf(nearest, position.y);
        }

        public Vector3 DirectionFrom(Vector3 position)
        {
            int spot = SpotAt(position);
            if (_distance[spot] == Unreached)
            {
                return Toward(position, NearestReachable(position));
            }

            // Heads for the furthest spot in a straight clear line, so the drive does not follow the grid's corners.
            Vector3 target = PositionOf(spot, position.y);
            for (int i = 0; i < SpotsAhead && _distance[spot] > 0; i++)
            {
                spot = NextSpot(spot);
                Vector3 next = PositionOf(spot, position.y);
                if (i > 0 && !IsLineOpen(position, next))
                {
                    break;
                }

                target = next;
            }

            return Toward(position, target);
        }

        private void Scan()
        {
            _scanned = true;
            for (int spot = 0; spot < _open.Length; spot++)
            {
                _open[spot] = !_isWalled(PositionOf(spot, 0f));
            }

            for (int spot = 0; spot < _open.Length; spot++)
            {
                for (int side = 0; side < 8; side++)
                {
                    if (!TryStep(spot, side, out int next) || !_open[next])
                    {
                        _extraCost[spot] = CloseToWallCost;
                    }
                }
            }
        }

        /// <summary>Visits every spot in order of its distance. Distances in the queue never differ by more than one
        /// step, so a ring of lists does the sorting.</summary>
        private void Spread(Vector3 goal)
        {
            for (int i = 0; i < _distance.Length; i++)
            {
                _distance[i] = Unreached;
            }

            int waiting = Seed(goal);
            for (int distance = 0; waiting > 0; distance++)
            {
                List<int> now = _queue[distance % Steps];
                for (int i = 0; i < now.Count; i++)
                {
                    waiting--;
                    if (_distance[now[i]] == distance)
                    {
                        waiting += SpreadFrom(now[i], distance);
                    }
                }

                now.Clear();
            }
        }

        /// <summary>The player may stand closer to a wall than a tank can, so routes end at the open spots round it.</summary>
        private int Seed(Vector3 goal)
        {
            int count = 0;
            for (int spot = 0; spot < _open.Length; spot++)
            {
                if (_open[spot] && (PositionOf(spot, goal.y) - goal).sqrMagnitude <= GoalReach * GoalReach)
                {
                    _distance[spot] = 0;
                    _queue[0].Add(spot);
                    count++;
                }
            }

            int nearest = count > 0 ? -1 : Nearest(goal, spot => _open[spot]);
            if (nearest >= 0)
            {
                _distance[nearest] = 0;
                _queue[0].Add(nearest);
                count++;
            }

            return count;
        }

        private int SpreadFrom(int spot, int distance)
        {
            int added = 0;
            for (int side = 0; side < 8; side++)
            {
                if (!CanStep(spot, side, out int next))
                {
                    continue;
                }

                int total = distance + (side % 2 == 0 ? StraightCost : DiagonalCost) + _extraCost[next];
                if (total < _distance[next])
                {
                    _distance[next] = total;
                    _queue[total % Steps].Add(next);
                    added++;
                }
            }

            return added;
        }

        private int NextSpot(int spot)
        {
            int best = spot;
            for (int side = 0; side < 8; side++)
            {
                if (CanStep(spot, side, out int next) && _distance[next] < _distance[best])
                {
                    best = next;
                }
            }

            return best;
        }

        /// <summary>Diagonal steps need both corners free, or the tank would clip them.</summary>
        private bool CanStep(int spot, int side, out int next)
        {
            return TryStep(spot, side, out next) && _open[next]
                && (side % 2 == 0
                    || (TryStep(spot, side - 1, out int left) && _open[left]
                        && TryStep(spot, (side + 1) % 8, out int right) && _open[right]));
        }

        /// <summary>Sides count clockwise from north, so the odd ones are the diagonals.</summary>
        private bool TryStep(int spot, int side, out int next)
        {
            int x = spot % _size + (side >= 1 && side <= 3 ? 1 : side >= 5 ? -1 : 0);
            int z = spot / _size + (side >= 3 && side <= 5 ? -1 : side == 2 || side == 6 ? 0 : 1);
            next = z * _size + x;
            return x >= 0 && x < _size && z >= 0 && z < _size;
        }

        private bool IsLineOpen(Vector3 from, Vector3 to)
        {
            int steps = Mathf.CeilToInt((to - from).magnitude / SightStep);
            for (int i = 1; i < steps; i++)
            {
                Vector3 point = Vector3.Lerp(from, to, (float)i / steps) / Spacing;
                for (int x = Mathf.FloorToInt(point.x + OnLine); x <= Mathf.CeilToInt(point.x - OnLine); x++)
                {
                    for (int z = Mathf.FloorToInt(point.z + OnLine); z <= Mathf.CeilToInt(point.z - OnLine); z++)
                    {
                        if (!_open[SpotAt(x, z)])
                        {
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        private int Nearest(Vector3 position, Func<int, bool> allowed)
        {
            int nearest = -1;
            float shortest = float.MaxValue;
            for (int spot = 0; spot < _open.Length; spot++)
            {
                float distance = (PositionOf(spot, position.y) - position).sqrMagnitude;
                if (distance < shortest && allowed(spot))
                {
                    shortest = distance;
                    nearest = spot;
                }
            }

            return nearest;
        }

        private bool IsInside(Vector3 position)
        {
            float edge = (_half + 0.5f) * Spacing;
            return Mathf.Abs(position.x) <= edge && Mathf.Abs(position.z) <= edge;
        }

        private int SpotAt(Vector3 position)
        {
            return SpotAt(Mathf.RoundToInt(position.x / Spacing), Mathf.RoundToInt(position.z / Spacing));
        }

        private int SpotAt(int x, int z)
        {
            return (Mathf.Clamp(z, -_half, _half) + _half) * _size + Mathf.Clamp(x, -_half, _half) + _half;
        }

        private Vector3 PositionOf(int spot, float height)
        {
            return new Vector3((spot % _size - _half) * Spacing, height, (spot / _size - _half) * Spacing);
        }

        private static Vector3 Toward(Vector3 from, Vector3 to)
        {
            Vector3 offset = to - from;
            offset.y = 0f;
            return offset.normalized;
        }
    }
}
