using System.Collections.Generic;
using System.Linq;
using Towline.Core;
using Towline.Levels;
using UnityEngine;
using UnityEngine.Rendering;

namespace Towline.EditorTools
{
    /// <summary>
    /// Arranges the three levels from the terrain pieces. Everything that matters in a fight has its own fixed place in
    /// the lists below; only the scenery outside the playing field is spread by a formula.
    /// </summary>
    internal static class LevelAreaBuilder
    {
        private const float Tile = 20f;
        private const float WaterLevel = -1.1f;
        private const float LimitHeight = 14f;
        private const float SecondBridgeEast = 40f;

        // North is up, 20 m per letter, and the unit starts in the middle.
        // . level grass   m rolling grass   | - + dirt road   blank: water
        private static readonly string[] Field =
        {
            "mmmm..|..mmmm",
            "mmm...|...mmm",
            "mm....|....mm",
            "m.....|.....m",
            "......|......",
            "......|......",
            "------+------",
            "......|......",
            "......|......",
            "m.....|.....m",
            "mm....|....mm",
            "mmm...|...mmm",
            "mmmm..|..mmmm"
        };

        private static readonly string[] Road =
        {
            "mmmmm.|.mmmmm",
            "mmm...|...mmm",
            "mm....|....mm",
            "m.....|.....m",
            "......+------",
            "......|......",
            "......|......",
            "......|......",
            "------+......",
            "m.....|.....m",
            "mm....|....mm",
            "mmm...|...mmm",
            "mmmmm.|.mmmmm"
        };

        private static readonly string[] Strait =
        {
            "mmmm...|.|.mmmm",
            "mmm....|.|..mmm",
            "mm.....|.|...mm",
            "-------+-+-----",
            ".......|.|.....",
            "               ",
            "               ",
            "               ",
            "               ",
            "               ",
            ".......|.|.....",
            "-------+-+-----",
            "mm.....|.|...mm",
            "mmm....|.|..mmm",
            "mmmm...|.|.mmmm"
        };

        /// <summary>
        /// Piece, east, north, and the way it faces. The playing field reaches 66 m each way. Buildings stand in a few
        /// corners of it, the wide middle is free, and vehicles drive over everything small.
        /// </summary>
        private static readonly (string piece, float x, float z, float yaw)[] FieldProps =
        {
            ("House_Red", -50f, 42f, 140f), ("Barn", -56f, 54f, 120f), ("Well", -42f, 50f, 0f), ("Hay", -46f, 34f, 20f),
            ("Hay", -42f, 37f, 80f), ("Field", 48f, 44f, 0f), ("Field", 48f, 54f, 0f), ("Field", 58f, 44f, 0f),
            ("Field", 58f, 54f, 0f), ("Windmill", 36f, 58f, 210f), ("Field", -50f, -44f, 0f), ("Field", -50f, -54f, 0f),
            ("Field", -40f, -54f, 0f), ("House_Cottage", 52f, -46f, 320f), ("Cart", 44f, -40f, 60f), ("Hay", 50f, -58f, 45f),
            ("Fence", 45f, 37f, 0f), ("Fence", 48.1f, 37f, 0f), ("Fence", 51.2f, 37f, 0f),
            ("Fence", -48f, -37.5f, 0f), ("Fence", -51.1f, -37.5f, 0f), ("Fence", -54.2f, -37.5f, 0f),
            ("Signpost", 5.6f, 6f, 20f), ("Crates", 20f, 16f, 40f), ("Bush", -22f, 14f, 0f), ("Bush", 28f, -20f, 0f),
            ("Bush", -30f, -22f, 40f), ("Hay", 16f, -34f, 10f)
        };

        private static readonly (string piece, float x, float z, float yaw)[] RoadProps =
        {
            // The ridge hides the eastern clearing from the road. There is a wide way round both ends.
            ("Ridge_Hedge", 24f, -9f, 90f), ("Ridge_Hedge", 24.4f, -1f, 92f), ("Ridge_Hedge", 24f, 7f, 88f),
            ("Bush", 25f, 13f, 0f), ("Bush", 23.5f, -15f, 40f),
            ("House_Cottage", 50f, 54f, 220f), ("Hay", 42f, 55f, 30f), ("Fence", 42f, 49f, 0f), ("Fence", 45.1f, 49f, 0f),
            ("Barn", -54f, 48f, 110f), ("Hay", -46f, 44f, 10f), ("Field", -54f, 20f, 0f), ("Field", -54f, 10f, 0f),
            ("Field", 54f, -44f, 0f), ("Field", 54f, -54f, 0f), ("House_Red", -48f, -58f, 30f), ("Cart", -40f, -54f, 80f),
            ("Signpost", 6f, -34f, 0f), ("Bush", -22f, 8f, 0f), ("Bush", -26f, -20f, 70f), ("Crates", -14f, 30f, 20f)
        };

        private static readonly (string piece, float x, float z, float yaw)[] StraitProps =
        {
            ("Bridge_Tower", 10.4f, 44f, 0f), ("Bridge_Tower", -10.4f, 44f, 0f), ("Bridge_Tower", 10.4f, -44f, 0f),
            ("Bridge_Tower", -10.4f, -44f, 0f),
            ("Bridge_Tower", 50.4f, 44f, 0f), ("Bridge_Tower", 29.6f, 44f, 0f), ("Bridge_Tower", 50.4f, -44f, 0f),
            ("Bridge_Tower", 29.6f, -44f, 0f),
            ("House_Tall", -34f, 90f, 200f), ("House_Red", -48f, 86f, 150f), ("Crates", 20f, 62f, 20f), ("Lamp", -8f, 58f, 0f),
            ("House_Cottage", -46f, -88f, 40f), ("Barn", 60f, -88f, 330f), ("Lamp", 8f, -58f, 180f), ("Cart", 20f, -64f, 70f),
            ("Signpost", -7f, -62f, 0f), ("Hay", 56f, -76f, 0f), ("Bush", -26f, -66f, 0f), ("Bush", 58f, 64f, 0f)
        };

        /// <summary>What stands on the bridges themselves, set down on their surface.</summary>
        private static readonly (string piece, float x, float z, float yaw)[] BridgeProps =
        {
            ("Sandbags", -18f, 16.6f, 300f), ("Sandbags", -18.2f, 7.6f, 240f),
            ("Sandbags", SecondBridgeEast + 18f, -16.6f, 120f), ("Sandbags", SecondBridgeEast + 18.2f, -7.6f, 60f)
        };

        public static LevelAreaComponent[] Build(out Object[] lookouts)
        {
            LevelAreaComponent field = Area("Level1_Crossroad", Field, FieldProps, new Vector2(66f, 66f));
            LevelAreaComponent road = Area("Level2_Flanks", Road, RoadProps, new Vector2(66f, 66f));
            LevelAreaComponent strait = Area("Level3_Bridge", Strait, StraitProps, new Vector2(66f, 92f));

            Transform bridge = Group(strait.transform, "Bridges");
            GameObject west = LevelPieces.Place("Bridge_Long", bridge, Vector3.zero, 0f);
            GameObject east = LevelPieces.Place("Bridge_Long", bridge, Vector3.right * SecondBridgeEast, 180f);
            Physics.SyncTransforms();
            PlaceAll(bridge, BridgeProps);
            lookouts = new Object[] { Lookout(bridge, west.transform), Lookout(bridge, east.transform) };
            strait.gameObject.SetActive(false);
            field.gameObject.SetActive(true);
            return new[] { field, road, strait };
        }

        private static LevelAreaComponent Area(
            string name, string[] map, (string, float, float, float)[] props, Vector2 limits)
        {
            ShowOnly(null);
            GameObject area = new GameObject(name);
            Sea(area.transform);
            Transform ground = Group(area.transform, "Ground");
            for (int row = 0; row < map.Length; row++)
            {
                for (int column = 0; column < map.Length; column++)
                {
                    Ground(map, row, column, ground);
                }
            }

            Physics.SyncTransforms();
            Transform props3d = Group(area.transform, "Props");
            PlaceAll(props3d, props);
            Physics.SyncTransforms();
            float edge = map.Length * Tile * 0.5f - 4f;
            Scenery(Group(area.transform, "Scenery"), limits, edge);

            Transform walls = Group(area.transform, "PlayerLimits");
            for (int i = -1; i <= 1; i += 2)
            {
                LevelPieces.Wall(walls, "Edge", new Vector3(i * (limits.x + 1f), 3f, 0f), new Vector3(2f, LimitHeight, limits.y * 2f + 4f));
                LevelPieces.Wall(walls, "Edge", new Vector3(0f, 3f, i * (limits.y + 1f)), new Vector3(limits.x * 2f + 4f, LimitHeight, 2f));
            }

            LevelAreaComponent component = area.AddComponent<LevelAreaComponent>();
            BuilderAssets.Wire(component, "playerLimits", walls.gameObject, "limitEast", limits.x, "limitNorth", limits.y, "halfSize", edge);
            return component;
        }

        /// <summary>Levels share the same place, so a finished one must not catch the rays of the next.</summary>
        private static void ShowOnly(LevelAreaComponent area)
        {
            foreach (LevelAreaComponent other in Object.FindObjectsOfType<LevelAreaComponent>())
            {
                other.gameObject.SetActive(other == area);
            }
        }

        private static void Ground(string[] map, int row, int column, Transform ground)
        {
            Vector3 center = new Vector3((column - map.Length / 2) * Tile, 0f, (map.Length / 2 - row) * Tile);
            switch (map[row][column])
            {
                case ' ': return;
                case '|': LevelPieces.Place("Road_Straight", ground, center, 0f); break;
                case '-': LevelPieces.Place("Road_Straight", ground, center, 90f); break;
                case '+': LevelPieces.Place("Road_Cross", ground, center, 0f); break;
                case 'm': LevelPieces.Place((row + column) % 3 == 0 ? "Ground_Dip" : "Ground_Mound", ground, center, 0f); break;
                default: LevelPieces.Place("Ground_Grass", ground, center, (row + column) % 4 * 90f); break;
            }

            for (int side = 0; side < 4; side++)
            {
                bool sea = IsSea(map, row, column, side);
                Quaternion turn = Quaternion.Euler(0f, side * 90f, 0f);
                if (sea)
                {
                    LevelPieces.Place((row + column) % 2 == 0 ? "Shore_A" : "Shore_B", ground,
                        center + turn * Vector3.forward * Tile * 0.5f, side * 90f);
                    Bank(ground, center, turn, IsBridgehead(map, row, column, side));
                }

                if (sea && IsSea(map, row, column, (side + 1) % 4))
                {
                    LevelPieces.Place("Shore_Corner", ground,
                        center + turn * new Vector3(1f, 0f, 1f) * Tile * 0.5f, side * 90f);
                }
            }
        }

        /// <summary>Sides count clockwise from north.</summary>
        private static bool IsSea(string[] map, int row, int column, int side)
        {
            int nextRow = row + (side == 0 ? -1 : side == 2 ? 1 : 0);
            int nextColumn = column + (side == 1 ? 1 : side == 3 ? -1 : 0);
            bool inside = nextRow >= 0 && nextColumn >= 0 && nextRow < map.Length && nextColumn < map.Length;
            return !inside || map[nextRow][nextColumn] == ' ';
        }

        /// <summary>A road that runs into the water goes on as a bridge.</summary>
        private static bool IsBridgehead(string[] map, int row, int column, int side)
        {
            bool inside = side == 0 ? row > 0 : row < map.Length - 1;
            return map[row][column] == '|' && side % 2 == 0 && inside;
        }

        /// <summary>Keeps vehicles out of the water, with a gap as wide as the roadway where a bridge begins.</summary>
        private static void Bank(Transform ground, Vector3 center, Quaternion turn, bool isBridgehead)
        {
            const float gap = 8.4f;
            const float half = Tile * 0.5f;
            float length = isBridgehead ? half - gap : Tile;
            foreach (float x in isBridgehead ? new[] { -(half + gap) * 0.5f, (half + gap) * 0.5f } : new[] { 0f })
            {
                Vector3 size = turn * new Vector3(length, LimitHeight, 1f);
                LevelPieces.Wall(ground, "Bank", center + turn * new Vector3(x, 3f, half),
                    new Vector3(Mathf.Abs(size.x), size.y, Mathf.Abs(size.z)));
            }
        }

        private static void PlaceAll(Transform parent, IEnumerable<(string piece, float x, float z, float yaw)> props)
        {
            foreach ((string piece, float x, float z, float yaw) in props)
            {
                LevelPieces.Place(piece, parent, OnGround(new Vector3(x, 0f, z)), yaw);
            }
        }

        /// <summary>Woods and rocks beyond the playing field; inside it only bushes, flowers and grass.</summary>
        private static void Scenery(Transform parent, Vector2 limits, float edge)
        {
            System.Random random = new System.Random(21);
            List<Vector3> used = new List<Vector3>();
            Spread(parent, "Tree", 130, 4.5f, limits + Vector2.one * 5f, edge, random, used);
            Spread(parent, "Rock", 16, 7f, limits + Vector2.one * 5f, edge, random, used);
            Spread(parent, "Bush", 60, 7f, Vector2.one * 12f, edge, random, used);
            Spread(parent, "Flowers", 90, 4f, Vector2.one * 5f, edge, random, used, 0.65f);
            Spread(parent, "Tuft", 240, 3f, Vector2.one * 5f, edge, random, used);
            Spread(parent, "Pebbles", 70, 4f, Vector2.zero, edge, random, used);
        }

        private static void Spread(
            Transform parent, string piece, int count, float spacing, Vector2 keepOut, float edge, System.Random random,
            List<Vector3> used, float size = 1f)
        {
            for (int attempt = 0, placed = 0; attempt < count * 50 && placed < count; attempt++)
            {
                Vector3 spot = new Vector3(Range(random, -edge, edge), 0f, Range(random, -edge, edge));
                bool inside = Mathf.Abs(spot.x) < keepOut.x && Mathf.Abs(spot.z) < keepOut.y;
                bool onWayIn = Mathf.Abs(spot.x) < 6f || Mathf.Abs(spot.z) < 6f;
                if (inside || onWayIn || used.Any(other => (other - spot).sqrMagnitude < spacing * spacing)
                    || !Physics.Raycast(spot + Vector3.up * 40f, Vector3.down, out RaycastHit hit, 60f, Layers.GroundMask)
                    || hit.point.y < -0.3f || Physics.CheckSphere(hit.point + Vector3.up, 1.2f, Layers.ObstacleMask))
                {
                    continue;
                }

                used.Add(spot);
                placed++;
                LevelPieces.Place(piece, parent, hit.point, Range(random, 0f, 360f), Range(random, 0.85f, 1.25f) * size);
            }
        }

        private static Object Lookout(Transform parent, Transform bridge)
        {
            GameObject lookout = new GameObject("Lookout") { layer = Layers.Player };
            lookout.transform.SetParent(parent, false);
            lookout.transform.position = bridge.TransformPoint(new Vector3(-14f, LevelPieces.DeckHeight + 3f, 12f));
            BoxCollider area = lookout.AddComponent<BoxCollider>();
            area.isTrigger = true;
            area.size = new Vector3(12.5f, 6f, 14f);
            return lookout.AddComponent<LookoutComponent>();
        }

        private static void Sea(Transform area)
        {
            GameObject sea = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sea.name = "Sea";
            Object.DestroyImmediate(sea.GetComponent<Collider>());
            sea.transform.SetParent(area, false);
            sea.transform.SetPositionAndRotation(Vector3.up * WaterLevel, Quaternion.Euler(90f, 0f, 0f));
            sea.transform.localScale = Vector3.one * 900f;
            Renderer renderer = sea.GetComponent<Renderer>();
            renderer.sharedMaterial = BuilderAssets.Sea();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static Transform Group(Transform parent, string name)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        private static Vector3 OnGround(Vector3 spot)
        {
            bool found = Physics.Raycast(spot + Vector3.up * 40f, Vector3.down, out RaycastHit hit, 60f, Layers.GroundMask);
            return found ? hit.point : spot;
        }

        private static float Range(System.Random random, float minimum, float maximum)
        {
            return Mathf.Lerp(minimum, maximum, (float)random.NextDouble());
        }
    }
}
