using System.Collections.Generic;
using System.Linq;
using Towline.Levels;
using UnityEngine;

namespace Towline.EditorTools
{
    /// <summary>
    /// A smooth closed line through a few points, with what stands along it from each point to the next:
    /// t trees, f fence, h hedge, w stone wall, b houses, r rocks.
    /// </summary>
    internal sealed class LevelLine
    {
        private const int PartsPerPoint = 8;

        private readonly Vector2[] _points;
        private readonly char[] _kinds;
        private readonly float[] _starts;

        /// <param name="kinds">One letter for each point, or one for all.</param>
        /// <param name="points">East and north of each point in turn.</param>
        public LevelLine(string kinds, params float[] points)
        {
            Vector2[] corners = Enumerable.Range(0, points.Length / 2)
                .Select(i => new Vector2(points[i * 2], points[i * 2 + 1])).ToArray();
            int count = corners.Length;
            _points = new Vector2[count * PartsPerPoint];
            _kinds = new char[_points.Length];
            _starts = new float[_points.Length + 1];
            for (int i = 0; i < _points.Length; i++)
            {
                int corner = i / PartsPerPoint;
                _kinds[i] = kinds.Length == 1 ? kinds[0] : kinds[corner];
                _points[i] = Curve(corners[(corner + count - 1) % count], corners[corner], corners[(corner + 1) % count],
                    corners[(corner + 2) % count], (float)(i % PartsPerPoint) / PartsPerPoint);
            }

            for (int i = 0; i < _points.Length; i++)
            {
                _starts[i + 1] = _starts[i] + (_points[(i + 1) % _points.Length] - _points[i]).magnitude;
            }
        }

        /// <summary>What stands along the first part of the line.</summary>
        public char Kind => _kinds[0];
        public LevelLoop Loop => new LevelLoop(_points);

        private float Length => _starts[_points.Length];

        /// <summary>Which way is out of the area inside the line, for a part of it that runs in a direction.</summary>
        public Vector2 Outward(Vector2 direction)
        {
            float area = 0f;
            for (int i = 0; i < _points.Length; i++)
            {
                Vector2 a = _points[i];
                Vector2 b = _points[(i + 1) % _points.Length];
                area += a.x * b.y - b.x * a.y;
            }

            return Vector2.Perpendicular(direction).normalized * (area > 0f ? -1f : 1f);
        }

        /// <summary>The point at a distance along the line.</summary>
        public Vector2 At(float distance)
        {
            distance = Mathf.Repeat(distance, Length);
            int part = 0;
            while (_starts[part + 1] < distance)
            {
                part++;
            }

            return Vector2.Lerp(_points[part], _points[(part + 1) % _points.Length],
                Mathf.InverseLerp(_starts[part], _starts[part + 1], distance));
        }

        /// <summary>The straight parts of the line, without the gaps.</summary>
        public IEnumerable<(float from, float to)> Parts(IReadOnlyList<(float from, float to)> gaps)
        {
            return Enumerable.Range(0, _points.Length).SelectMany(i => Without(_starts[i], _starts[i + 1], gaps));
        }

        /// <summary>The stretches of the line where the same kind of thing stands, without the gaps.</summary>
        public IEnumerable<(char kind, float from, float to)> Stretches(IReadOnlyList<(float from, float to)> gaps)
        {
            int first = 0;
            for (int i = 1; i <= _points.Length; i++)
            {
                if (i == _points.Length || _kinds[i] != _kinds[first])
                {
                    foreach ((float from, float to) in Without(_starts[first], _starts[i], gaps))
                    {
                        yield return (_kinds[first], from, to);
                    }

                    first = i;
                }
            }
        }

        /// <summary>Where a road leaves across this line, as a distance along it. Negative if it does not.</summary>
        public float Crossing(Vector2 road, Vector2 outward)
        {
            float furthest = 0f;
            float found = -1f;
            for (int i = 0; i < _points.Length; i++)
            {
                Vector2 a = _points[i] - road;
                Vector2 b = _points[(i + 1) % _points.Length] - road;
                float sideA = Vector2.Dot(a, Vector2.Perpendicular(outward));
                float sideB = Vector2.Dot(b, Vector2.Perpendicular(outward));
                if (sideA > 0f == sideB > 0f)
                {
                    continue;
                }

                float share = sideA / (sideA - sideB);
                float along = Vector2.Dot(Vector2.Lerp(a, b, share), outward);
                if (along > furthest)
                {
                    furthest = along;
                    found = Mathf.Lerp(_starts[i], _starts[i + 1], share);
                }
            }

            return found;
        }

        private static IEnumerable<(float, float)> Without(float from, float to, IReadOnlyList<(float from, float to)> gaps)
        {
            foreach ((float from, float to) gap in gaps.OrderBy(gap => gap.from))
            {
                if (gap.to <= from || gap.from >= to)
                {
                    continue;
                }

                if (gap.from > from)
                {
                    yield return (from, gap.from);
                }

                from = gap.to;
            }

            if (to - from > 0.05f)
            {
                yield return (from, to);
            }
        }

        private static Vector2 Curve(Vector2 before, Vector2 a, Vector2 b, Vector2 after, float t)
        {
            return 0.5f * (2f * a + (b - before) * t + (2f * before - 5f * a + 4f * b - after) * (t * t)
                + (3f * a - before - 3f * b + after) * (t * t * t));
        }
    }
}
