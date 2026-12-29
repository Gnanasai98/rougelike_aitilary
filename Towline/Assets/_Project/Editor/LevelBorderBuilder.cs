using System.Collections.Generic;
using System.Linq;
using Towline.Core;
using Towline.Levels;
using UnityEngine;

namespace Towline.EditorTools
{
    /// <summary>
    /// Stands fences, hedges, walls, trees, houses and rocks along the edges of a level, exactly where the player has to
    /// stop, and puts an invisible wall on the same line. Fills the islands inside the level as well.
    /// </summary>
    internal sealed class LevelBorderBuilder
    {
        private const float LimitHeight = 14f;
        private const float WallThickness = 2f;
        private const float GateHalfWidth = 6.5f;
        private const float BridgeHalfWidth = 8.4f;
        private const float CorridorLength = 60f;
        private const float RoomOnRoad = 5.5f;
        /// <summary>Things this tall on the camera's side would hide the unit, so they stand further back.</summary>
        private const float NearSide = 0.3f;

        private static readonly string[] Houses = { "House_Red", "House_Cottage", "House_Tall", "Barn" };

        private readonly LevelLayout _layout;
        private readonly LevelOutlineService _outline;
        private readonly Transform _pieces;
        private readonly Transform _walls;
        private readonly Vector2 _toCamera;
        private readonly System.Random _random = new System.Random(7);
        private readonly List<(Vector2 spot, float radius)> _used = new List<(Vector2, float)>();
        private readonly List<LevelGatePlace> _gates = new List<LevelGatePlace>();

        /// <param name="walls">Parent of the invisible walls.</param>
        /// <param name="cameraYaw">The compass direction the camera looks in.</param>
        public LevelBorderBuilder(
            LevelLayout layout, LevelOutlineService outline, Transform pieces, Transform walls, float cameraYaw)
        {
            _layout = layout;
            _outline = outline;
            _pieces = pieces;
            _walls = walls;
            Vector3 back = Quaternion.Euler(0f, cameraYaw, 0f) * Vector3.back;
            _toCamera = new Vector2(back.x, back.z);
        }

        public LevelGatePlace[] Gates => _gates.ToArray();

        public void Build()
        {
            // The gates have to be known before anything is placed, so that their roads stay free.
            List<(float, float)>[] openings = _layout.Borders.Select(_ => new List<(float, float)>()).ToArray();
            List<(float, float)>[] bridges = _layout.Borders.Select(_ => new List<(float, float)>()).ToArray();
            foreach ((Vector2 road, int side) in _layout.Gates)
            {
                Gate(road, side, openings);
            }

            foreach (float east in _layout.BridgesEast)
            {
                BridgeEnd(new Vector2(east, _layout.Water.Value.x - 20f), Vector2.up, bridges);
                BridgeEnd(new Vector2(east, _layout.Water.Value.y + 20f), Vector2.down, bridges);
            }

            for (int i = 0; i < _layout.Borders.Length; i++)
            {
                Border(_layout.Borders[i], openings[i].Concat(bridges[i]).ToList(), bridges[i], 1f);
            }

            foreach (LevelLine island in _layout.Islands)
            {
                Border(island, new List<(float, float)>(), new List<(float, float)>(), -1f);
                Fill(island);
            }
        }

        /// <summary>Whether something of this size neither stands on drivable ground nor on a road to a gate.</summary>
        public bool IsFree(Vector2 spot, float radius)
        {
            for (int i = 0; i < 8; i++)
            {
                Vector3 edge = Seen(spot) + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * radius;
                if (_outline.Contains(edge))
                {
                    return false;
                }
            }

            return !_outline.Contains(Seen(spot)) && !_gates.Any(gate =>
            {
                Vector2 offset = spot - gate.position;
                float along = Vector2.Dot(offset, gate.outward);
                float across = Vector2.Dot(offset, Vector2.Perpendicular(gate.outward));
                return along > -radius && along < CorridorLength && Mathf.Abs(across) < RoomOnRoad + radius;
            });
        }

        private void Gate(Vector2 road, int side, List<(float, float)>[] openings)
        {
            Vector2 outward = Way(side);
            for (int i = 0; i < _layout.Borders.Length; i++)
            {
                float crossing = _layout.Borders[i].Crossing(road, outward);
                // The second half of a level has its own gates, so only the line round this road counts.
                if (crossing < 0f || !IsOwn(_layout.Borders[i], road, outward, crossing))
                {
                    continue;
                }

                Vector2 place = _layout.Borders[i].At(crossing);
                openings[i].Add((crossing - GateHalfWidth, crossing + GateHalfWidth));
                _gates.Add(new LevelGatePlace { position = place, outward = outward });
                LevelPieces.Place("Gate", _pieces, OnGround(place + outward * 0.8f), side * 90f);
                return;
            }

            throw new System.InvalidOperationException($"No border crosses the road at {road} in {_layout.Name}.");
        }

        private bool IsOwn(LevelLine border, Vector2 road, Vector2 outward, float crossing)
        {
            Vector2 before = border.At(crossing) - outward * 4f;
            bool leaves = new LevelOutlineService(new[] { border.Loop }, new LevelLoop[0]).Contains(Seen(before));
            bool isHere = _layout.Borders.Length == 1 || Vector2.Dot(border.At(crossing) - road, outward) > 0f
                && (_layout.Water == null || road.y > _layout.Water.Value.y == border.At(crossing).y > _layout.Water.Value.y);
            return leaves && isHere;
        }

        private void BridgeEnd(Vector2 road, Vector2 outward, List<(float, float)>[] bridges)
        {
            for (int i = 0; i < _layout.Borders.Length; i++)
            {
                float crossing = _layout.Borders[i].Crossing(road, outward);
                if (crossing < 0f || Mathf.Abs(_layout.Borders[i].At(crossing).y - road.y) > 25f)
                {
                    continue;
                }

                bridges[i].Add((crossing - BridgeHalfWidth, crossing + BridgeHalfWidth));
                Vector2 middle = _layout.Borders[i].At(crossing) + outward * 2f;
                foreach (float across in new[] { -BridgeHalfWidth - 1f, BridgeHalfWidth + 1f })
                {
                    Wall(middle + Vector2.right * across, new Vector2(2f, 7f), 0f);
                }
            }
        }

        /// <param name="side">1 for a border, whose far side is outside; -1 for an island, whose far side is inside.</param>
        private void Border(LevelLine line, List<(float, float)> gaps, List<(float, float)> wallGaps, float side)
        {
            foreach ((float from, float to) in line.Parts(wallGaps))
            {
                (Vector2 middle, Vector2 away, float length, float yaw) = Chord(line, from, to, side);
                Wall(middle + away * (WallThickness * 0.5f), new Vector2(length + 0.6f, WallThickness), yaw);
            }

            foreach ((char kind, float from, float to) in line.Stretches(gaps))
            {
                switch (kind)
                {
                    case 'f':
                        Row(line, from, to, side, "Border_Fence", 4f, 0.35f);
                        Behind(line, from, to, side, "Tree", 9f, 5.5f, 2.2f);
                        break;
                    case 'h':
                        Row(line, from, to, side, "Ridge_Hedge", 8.2f, 1.9f);
                        Behind(line, from, to, side, "Tree", 11f, 7f, 2.2f);
                        break;
                    case 'w':
                        Row(line, from, to, side, "Wall_Stone", 4f, 1f);
                        Behind(line, from, to, side, "Tree", 10f, 5.5f, 2.2f);
                        break;
                    case 't':
                        int parts = Mathf.CeilToInt((to - from) / 12f);
                        for (int i = 0; i < parts; i++)
                        {
                            Trees(line, Mathf.Lerp(from, to, (float)i / parts), Mathf.Lerp(from, to, (i + 1f) / parts), side);
                        }

                        break;
                    case 'b':
                        Row(line, from, to, side, "Border_Fence", 4f, 0.35f);
                        Buildings(line, from, to, side);
                        break;
                    case 'r':
                        Behind(line, from, to, side, "Rock", 3.4f, 1.7f, 1.4f, 0.9f);
                        break;
                    default:
                        throw new System.InvalidOperationException($"Nothing is known by the letter {kind}.");
                }
            }
        }

        /// <summary>Pieces end to end, each turned along its part of the line.</summary>
        private void Row(LevelLine line, float from, float to, float side, string piece, float length, float back)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt((to - from) / length));
            float step = (to - from) / count;
            for (int i = 0; i < count; i++)
            {
                (Vector2 middle, Vector2 away, _, float yaw) = Chord(line, from + i * step, from + (i + 1) * step, side);
                GameObject placed = LevelPieces.Place(piece, _pieces, OnGround(middle + away * back), yaw);
                // Closes the last small gap, or takes away the overlap.
                placed.transform.localScale = new Vector3(Mathf.Clamp(step / length, 0.6f, 1.25f), 1f, 1f);
            }
        }

        private void Trees(LevelLine line, float from, float to, float side)
        {
            // A low fence on the camera's side: trees there would hide the unit.
            (_, Vector2 away, _, _) = Chord(line, from, to, side);
            bool isNear = Vector2.Dot(away, _toCamera) > NearSide;
            if (isNear)
            {
                Row(line, from, to, side, "Border_Fence", 4f, 0.35f);
            }
            else
            {
                Behind(line, from, to, side, "Bush", 2.6f, 1.1f, 0.6f, 1f);
                Behind(line, from, to, side, "Tree", 3.1f, 2.5f, 1.6f, 1f);
            }

            Behind(line, from, to, side, "Tree", 4.4f, 6.2f, 2f, 1.1f);
            Behind(line, from, to, side, "Tree", 5.5f, 10.5f, 2.2f, 1.2f);
        }

        private void Buildings(LevelLine line, float from, float to, float side)
        {
            for (float at = from + 6f; at < to - 5f; at += 13f)
            {
                (Vector2 middle, Vector2 away, _, _) = Chord(line, at - 2f, at + 2f, side);
                bool isNear = Vector2.Dot(away, _toCamera) > NearSide;
                string house = Houses[_random.Next(isNear ? 2 : Houses.Length)];
                House(house, middle + away * (isNear ? 11f : 6.2f), -away);
            }

            Behind(line, from, to, side, "Tree", 4.5f, 5f, 2f);
            Behind(line, from, to, side, "Tree", 6f, 12f, 2.2f, 1.15f);
        }

        /// <summary>Loose things in a line at a distance behind the edge, wherever there is room.</summary>
        private void Behind(LevelLine line, float from, float to, float side, string piece, float spacing, float back,
            float radius, float scale = 1f)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt((to - from) / spacing));
            for (int i = 0; i < count; i++)
            {
                float at = Mathf.Lerp(from, to, (i + 0.5f) / count);
                (Vector2 middle, Vector2 away, _, _) = Chord(line, at - 0.5f, at + 0.5f, side);
                float depth = back + (back > 3f ? Range(-0.8f, 0.8f) : 0f);
                TryPlace(piece, middle + away * depth, radius, scale * Range(0.92f, 1.12f));
            }
        }

        private void Fill(LevelLine island)
        {
            Vector2 low = island.Loop.points.Aggregate(Vector2.Min);
            Vector2 high = island.Loop.points.Aggregate(Vector2.Max);
            char kind = island.Kind;
            if (kind == 'b')
            {
                for (int attempt = 0; attempt < 400; attempt++)
                {
                    Vector2 spot = new Vector2(Range(low.x, high.x), Range(low.y, high.y));
                    // The house may not hide the unit on the road behind it.
                    if (IsFree(spot - _toCamera * 6f, 4f))
                    {
                        House(Houses[_random.Next(Houses.Length)], spot, _toCamera);
                    }
                }
            }

            for (int attempt = 0; attempt < 600; attempt++)
            {
                Vector2 spot = new Vector2(Range(low.x, high.x), Range(low.y, high.y));
                if (IsFree(spot - _toCamera * 2.5f, 1.2f))
                {
                    bool isRock = kind == 'r' && _random.Next(3) > 0;
                    TryPlace(isRock ? "Rock" : "Tree", spot, isRock ? 1.8f : 1.9f, Range(0.95f, 1.2f));
                }
            }
        }

        private void House(string piece, Vector2 spot, Vector2 front)
        {
            const float radius = 5.4f;
            if (!IsFree(spot, radius) || Overlaps(spot, radius))
            {
                return;
            }

            _used.Add((spot, radius));
            float yaw = Mathf.Round(Mathf.Atan2(front.x, front.y) * Mathf.Rad2Deg / 15f) * 15f;
            LevelPieces.Place(piece, _pieces, OnGround(spot), yaw);
        }

        private void TryPlace(string piece, Vector2 spot, float radius, float scale)
        {
            // Bushes grow round the trees' feet.
            bool isLow = piece == "Bush";
            if (!IsFree(spot, radius * 0.8f) || (!isLow && Overlaps(spot, radius * 0.75f)))
            {
                return;
            }

            if (!isLow)
            {
                _used.Add((spot, radius * 0.75f));
            }

            LevelPieces.Place(piece, _pieces, OnGround(spot), Range(0f, 360f), scale);
        }

        private bool Overlaps(Vector2 spot, float radius)
        {
            return _used.Any(other => (other.spot - spot).sqrMagnitude < (other.radius + radius) * (other.radius + radius));
        }

        private static (Vector2 middle, Vector2 away, float length, float yaw) Chord(
            LevelLine line, float from, float to, float side)
        {
            Vector2 a = line.At(from);
            Vector2 b = line.At(to - 0.001f);
            Vector2 way = b - a;
            Vector2 away = line.Outward(way) * side;
            // A piece's length runs along its own x axis, and its front looks at the player.
            float yaw = Mathf.Atan2(-away.x, -away.y) * Mathf.Rad2Deg;
            return ((a + b) * 0.5f, away, way.magnitude, yaw);
        }

        private void Wall(Vector2 middle, Vector2 size, float yaw)
        {
            LevelPieces.Wall(_walls, "Edge", new Vector3(middle.x, 3f, middle.y), new Vector3(size.x, LimitHeight, size.y), yaw);
        }

        private static Vector2 Way(int side)
        {
            return side == 0 ? Vector2.up : side == 1 ? Vector2.right : side == 2 ? Vector2.down : Vector2.left;
        }

        private static Vector3 Seen(Vector2 spot)
        {
            return new Vector3(spot.x, 0f, spot.y);
        }

        private static Vector3 OnGround(Vector2 spot)
        {
            return LevelAreaBuilder.OnGround(Seen(spot));
        }

        private float Range(float minimum, float maximum)
        {
            return Mathf.Lerp(minimum, maximum, (float)_random.NextDouble());
        }
    }
}
