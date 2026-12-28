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
        private const float GateDistance = 76f;
        private const float SceneryReach = 86f;
        private const float LimitHeight = 14f;

        // North is up, 20 m per letter, and the unit starts in the middle.
        // . level grass   m rolling grass   | - + dirt road   blank: water
        private static readonly string[] Field =
        {
            "mm..|..mm",
            "m...|...m",
            "....|....",
            "....|....",
            "----+----",
            "....|....",
            "....|....",
            "m...|...m",
            "mm..|..mm"
        };

        private static readonly string[] Road =
        {
            "mmm.|.mmm",
            "mm..|..mm",
            "m...|...m",
            "....|....",
            "....|....",
            "....|....",
            "m...|...m",
            "mm..|..mm",
            "mmm.|.mmm"
        };

        private static readonly string[] Strait =
        {
            "mm..|..mm",
            "....|....",
            "         ",
            "         ",
            "         ",
            "         ",
            "         ",
            "....|....",
            "mm..|..mm"
        };

        /// <summary>Piece, east, north, and the way it faces.</summary>
        private static readonly (string piece, float x, float z, float yaw)[] FieldProps =
        {
            // Low wall on the left, wrecked truck on the right. The rest of the field stays open.
            ("Wall_Stone", -11f, 4.8f, 94f), ("Wall_Stone", -11f, 8.8f, 87f), ("Wall_Stone", -11.5f, 12.8f, 78f),
            ("Wreck_Truck", 11f, 6.5f, 28f), ("Crates", 14.5f, 9f, 40f), ("Signpost", 4.6f, 4.6f, 20f),
            ("Bush", -13f, 15.5f, 0f), ("Bush", 17f, -14f, 0f), ("Rock", -17f, -15f, 0f),
            // The farmland round it.
            ("House_Red", -34f, 14f, 140f), ("Barn", -36f, 30f, 120f), ("Well", -26f, 21f, 0f), ("Hay", -28f, 32f, 20f),
            ("Hay", -25.5f, 34f, 80f), ("Field", 32f, 16f, 0f), ("Field", 32f, 26f, 0f), ("Field", 42f, 16f, 0f),
            ("Field", 42f, 26f, 0f), ("Windmill", 30f, 40f, 210f), ("Field", -32f, -18f, 0f), ("Field", -32f, -28f, 0f),
            ("House_Cottage", 32f, -17f, 320f), ("Cart", 25f, -11f, 60f), ("Hay", 28f, -27f, 45f),
            ("Fence", 26f, 10f, 0f), ("Fence", 29.1f, 10f, 0f), ("Fence", 32.2f, 10f, 0f),
            ("Fence", -26f, -11.5f, 0f), ("Fence", -29.1f, -11.5f, 0f), ("Fence", -32.2f, -11.5f, 0f)
        };

        private static readonly (string piece, float x, float z, float yaw)[] RoadProps =
        {
            // The ridge hides the eastern clearing from the road. Its ends are open.
            ("Ridge_Hedge", 10f, -9f, 90f), ("Ridge_Hedge", 10.4f, -1f, 92f), ("Ridge_Hedge", 10f, 7f, 88f),
            ("Bush", 11f, 13f, 0f), ("Bush", 9.5f, -15f, 40f),
            // Scattered trees and one small farm building.
            ("House_Cottage", 24f, 24f, 220f), ("Hay", 18f, 25f, 30f), ("Fence", 18.5f, 20.5f, 0f),
            ("Tree", -11f, 19f, 0f), ("Tree", -24f, 13f, 70f), ("Tree", -14f, -17f, 160f), ("Tree", -26f, -18f, 20f),
            ("Tree", 24f, -10f, 90f), ("Tree", 16f, -24f, 200f), ("Tree", -20f, 28f, 300f), ("Rock", -21f, -3f, 30f),
            ("Signpost", 5.4f, -7f, 0f), ("Barn", -48f, 26f, 110f), ("Field", -44f, 8f, 0f), ("Field", 46f, 14f, 0f),
            ("Field", 46f, 24f, 0f)
        };

        private static readonly (string piece, float x, float z, float yaw)[] StraitProps =
        {
            ("Bridge_Tower", 10.4f, 44f, 0f), ("Bridge_Tower", -10.4f, 44f, 0f), ("Bridge_Tower", 10.4f, -44f, 0f),
            ("Bridge_Tower", -10.4f, -44f, 0f),
            ("House_Tall", 16f, 68f, 200f), ("House_Red", -18f, 70f, 150f), ("Crates", 9f, 56f, 20f), ("Lamp", -6f, 54f, 0f),
            ("House_Cottage", -17f, -68f, 40f), ("Barn", 22f, -70f, 330f), ("Lamp", 6f, -54f, 180f), ("Cart", 9f, -60f, 70f),
            ("Signpost", -5.5f, -57f, 0f)
        };

        /// <summary>What stands on the bridge itself, set down on its surface.</summary>
        private static readonly (string piece, float x, float z, float yaw)[] BridgeProps =
        {
            ("Wreck_Truck", 5.2f, -17f, 200f), ("Sandbags", -18f, 16.6f, 300f), ("Sandbags", -18.2f, 7.6f, 240f),
            ("Crates", 6.2f, 24f, 15f), ("Sandbags", -5.6f, 30f, 180f)
        };

        public static LevelAreaComponent[] Build(out Object[] lookouts)
        {
            LevelAreaComponent field = Area("Level1_Crossroad", Field, FieldProps, new Vector2(22f, 22f));
            LevelAreaComponent road = Area("Level2_Flanks", Road, RoadProps, new Vector2(31f, 36f));
            LevelAreaComponent strait = Area("Level3_Bridge", Strait, StraitProps, new Vector2(24f, 39f));

            Transform bridge = Group(strait.transform, "Bridge");
            LevelPieces.Place("Bridge_Long", bridge, Vector3.zero, 0f);
            Physics.SyncTransforms();
            PlaceAll(bridge, BridgeProps);
            lookouts = new Object[] { Lookout(bridge) };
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
            Scenery(Group(area.transform, "Scenery"), limits);

            Transform walls = Group(area.transform, "PlayerLimits");
            for (int i = -1; i <= 1; i += 2)
            {
                LevelPieces.Wall(walls, "Edge", new Vector3(i * (limits.x + 1f), 3f, 0f), new Vector3(2f, LimitHeight, limits.y * 2f + 4f));
                LevelPieces.Wall(walls, "Edge", new Vector3(0f, 3f, i * (limits.y + 1f)), new Vector3(limits.x * 2f + 4f, LimitHeight, 2f));
            }

            LevelAreaComponent component = area.AddComponent<LevelAreaComponent>();
            BuilderAssets.Wire(component, "playerLimits", walls.gameObject, "gates", Gates(area.transform, map));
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

        private static Object[] Gates(Transform area, string[] map)
        {
            Transform parent = Group(area, "Gates");
            List<Object> gates = new List<Object>();
            foreach (LevelSide side in new[] { LevelSide.North, LevelSide.East, LevelSide.South, LevelSide.West })
            {
                Vector3 outward = Quaternion.Euler(0f, (int)side * 90f, 0f) * Vector3.forward;
                int row = map.Length / 2 - Mathf.RoundToInt(outward.z * 4f);
                int column = map.Length / 2 + Mathf.RoundToInt(outward.x * 4f);
                if (map[row][column] == ' ')
                {
                    continue;
                }

                LevelGateComponent gate = new GameObject("Gate" + side).AddComponent<LevelGateComponent>();
                gate.transform.SetParent(parent, false);
                gate.transform.localPosition = outward * GateDistance;
                gate.transform.localRotation = Quaternion.LookRotation(-outward);
                BuilderAssets.Wire(gate, "side", side);
                gates.Add(gate);
            }

            return gates.ToArray();
        }

        private static void PlaceAll(Transform parent, IEnumerable<(string piece, float x, float z, float yaw)> props)
        {
            foreach ((string piece, float x, float z, float yaw) in props)
            {
                LevelPieces.Place(piece, parent, OnGround(new Vector3(x, 0f, z)), yaw);
            }
        }

        /// <summary>Woods, bushes and flowers beyond the playing field, clear of the ways in.</summary>
        private static void Scenery(Transform parent, Vector2 limits)
        {
            System.Random random = new System.Random(21);
            List<Vector3> used = new List<Vector3>();
            Spread(parent, "Tree", 75, 4f, limits + Vector2.one * 7f, random, used);
            Spread(parent, "Bush", 40, 3.5f, limits + Vector2.one * 4f, random, used);
            Spread(parent, "Rock", 12, 6f, limits + Vector2.one * 5f, random, used);
            Spread(parent, "Flowers", 60, 2.4f, Vector2.one * 5f, random, used, 0.65f);
            Spread(parent, "Tuft", 160, 1.8f, Vector2.one * 5f, random, used);
            Spread(parent, "Pebbles", 40, 2f, Vector2.zero, random, used);
        }

        private static void Spread(
            Transform parent, string piece, int count, float spacing, Vector2 keepOut, System.Random random,
            List<Vector3> used, float size = 1f)
        {
            for (int attempt = 0, placed = 0; attempt < count * 50 && placed < count; attempt++)
            {
                Vector3 spot = new Vector3(Range(random, -SceneryReach, SceneryReach), 0f, Range(random, -SceneryReach, SceneryReach));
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

        private static Object Lookout(Transform bridge)
        {
            GameObject lookout = new GameObject("Lookout") { layer = Layers.Player };
            lookout.transform.SetParent(bridge, false);
            lookout.transform.localPosition = new Vector3(-14f, LevelPieces.DeckHeight + 3f, 12f);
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
