using System;
using System.Collections.Generic;
using System.Linq;
using Towline.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Towline.EditorTools
{
    /// <summary>
    /// Saves every terrain piece and prop as a prefab, then lays them out on a 20 m grid from the map below.
    /// The result is ordinary scene objects that can be moved, copied or replaced by hand.
    /// </summary>
    internal static class TerrainBuilder
    {
        public const string RootName = "World";
        public const float HalfSize = 110f;

        private const float Tile = 20f;
        private const float HillHeight = 5f;
        private const float CliffLine = -0.4f;
        private const float CliffDepth = 2.6f;
        private const float WaterLevel = -1.1f;
        private const float RiverHalfWidth = 4.4f;

        // North is up, 20 m per letter. The unit starts in the middle, where the two main roads cross.
        // # road   B bridge   R river   . grass   T town square   d s r dirt, sand or rock clearing
        // F field   P p L plateaus   S W stone or wooden platform
        private static readonly string[] Map =
        {
            "........R.p",
            "L....r..R..",
            ".#######B#.",
            ".#...#..R#S",
            ".#...#T.R#.",
            ".#######B#.",
            "W#...#.FR#s",
            "s#RRRBRRR#.",
            ".#RFF#...#P",
            ".#B#######.",
            "..R..#....."
        };

        // Which corners of the tiles above lie on top of a hill, 12 by 12. Sides, corners and road ramps follow.
        private static readonly string[] Hills =
        {
            "............",
            "...XX..X....",
            "...XX.......",
            "...XX.......",
            "...XX.......",
            "...XX.......",
            "...XX.......",
            "............",
            "............",
            ".......XX...",
            ".......XX...",
            "............"
        };

        /// <summary>Which corners each slope raises before turning: north-west, north-east, south-east, south-west.</summary>
        private static readonly (string piece, bool[] raised)[] Slopes =
        {
            ("Hill_Edge", new[] { false, false, true, true }),
            ("Hill_Corner", new[] { false, false, false, true }),
            ("Hill_Inner", new[] { true, false, true, true })
        };

        /// <summary>Buildings and street furniture: piece, east, north, and the way its front faces (0 is north).</summary>
        private static readonly (string piece, float x, float z, float yaw)[] Town =
        {
            // North of the main street, between the crossing and the stone bridge.
            ("House_Tall", 24.5f, 11.5f, 180f), ("House_Red", 35.5f, 10.5f, 180f), ("House_Cottage", 46f, 10.5f, 180f),
            ("House_Cottage", 10.5f, 13f, 270f), ("House_Tall", 11.5f, 25f, 270f), ("House_Red", 10.5f, 37f, 270f),
            ("House_Cottage", 11f, 48f, 270f), ("Church", 42f, 28f, 270f), ("House_Tall", 27f, 49f, 0f),
            ("House_Red", 40f, 48.5f, 0f), ("Well", 26f, 27f, 0f), ("Stall", 21f, 34f, 160f), ("Stall", 27f, 36f, 190f),
            ("Cart", 31f, 20.5f, 250f), ("Lamp", 19f, 19f, 45f), ("Lamp", 32f, 33f, 225f), ("Lamp", 5.5f, 5.5f, 45f),
            ("Lamp", 47f, 5f, 0f), ("Signpost", -4.6f, 4.8f, 200f), ("Crates", 18.5f, 9.5f, 20f),
            // South of the main street.
            ("House_Red", 13f, -10.5f, 0f), ("House_Tall", 24f, -11.5f, 0f), ("House_Cottage", 11f, -23f, 270f),
            ("Windmill", 25f, -26f, 330f), ("Barn", 38f, -10.5f, 0f), ("Hay", 45.5f, -11f, 30f), ("Hay", 47.5f, -13.5f, 100f),
            ("Field", 38.5f, -24f, 0f), ("Field", 48f, -24f, 0f), ("Cart", 31.5f, -17.5f, 200f), ("Lamp", 5.5f, -5.5f, 135f),
            ("Fence", 35.5f, -18.3f, 0f), ("Fence", 38.6f, -18.3f, 0f), ("Fence", 41.7f, -18.3f, 0f),
            // Farm by the river in the south-west.
            ("Barn", -11f, -57f, 90f), ("Field", -22f, -57f, 0f), ("Field", -32f, -57f, 0f), ("Field", -32f, -67f, 0f),
            ("Field", -42f, -62f, 0f), ("Hay", -11.5f, -65f, 60f), ("Hay", -14.5f, -66.5f, 10f), ("Hay", -21f, -66f, 80f),
            ("Signpost", -5f, -74f, 90f), ("Fence", -21f, -51.7f, 0f), ("Fence", -24.1f, -51.7f, 0f),
            // Hamlets and look-outs.
            ("House_Cottage", 91f, 22f, 270f), ("House_Red", 91.5f, -5f, 270f), ("Lamp", 85f, 12f, 270f),
            ("House_Red", -91f, 38f, 90f), ("House_Cottage", -91f, 10f, 90f), ("Well", -92f, 24f, 0f),
            ("Ruin", 30f, 90f, 20f), ("Ruin", -92f, -56f, 80f), ("Sandbags", -44f, 30f, 200f), ("Sandbags", -33f, 5.6f, 0f),
            ("Crates", -37f, 32f, 0f), ("Signpost", 65f, 5f, 20f), ("Signpost", -75f, 55f, 100f)
        };

        private static readonly Vector2Int[] Directions =
        {
            new Vector2Int(0, -1), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(-1, 0)
        };

        /// <summary>Which sides each road piece opens to before turning: north, east, south, west.</summary>
        internal static readonly (string piece, bool[] open)[] Roads =
        {
            ("Road_Cross", new[] { true, true, true, true }),
            ("Road_Tee", new[] { true, false, true, true }),
            ("Road_Straight", new[] { true, false, true, false }),
            ("Road_Curve", new[] { true, true, false, false }),
            ("Road_End", new[] { true, false, false, false })
        };

        private static readonly Dictionary<string, GameObject> Prefabs = new Dictionary<string, GameObject>();

        public static void Build()
        {
            Prefabs.Clear();
            Transform world = new GameObject(RootName).transform;
            Transform ground = Group(world, "Ground");
            Transform platforms = Group(world, "Platforms");
            Transform coast = Group(world, "Coast");
            Transform props = Group(world, "Props");
            System.Random random = new System.Random(21);

            BuildSea(world);
            BuildBounds(world);
            for (int row = 0; row < Map.Length; row++)
            {
                for (int column = 0; column < Map.Length; column++)
                {
                    PlaceCell(new Vector2Int(column, row), ground, platforms, random);
                }
            }

            BuildCoast(coast);
            Physics.SyncTransforms(); // Everything after this is set down on the ground's colliders.
            Transform town = Group(world, "Town");
            List<Vector3> used = new List<Vector3>();
            foreach ((string piece, float x, float z, float yaw) in Town)
            {
                Vector3 spot = OnGround(new Vector3(x, 0f, z));
                Place(piece, town, spot, yaw);
                used.Add(spot);
            }

            Physics.SyncTransforms();
            BuildProps(props, random, used);
        }

        private static void PlaceCell(Vector2Int cell, Transform ground, Transform platforms, System.Random random)
        {
            Vector3 center = CenterOf(cell);
            float quarter = random.Next(4) * 90f;
            bool[] raised = RaisedCorners(cell);
            if (raised.All(corner => corner))
            {
                center.y = HillHeight;
            }
            else if (raised.Any(corner => corner))
            {
                PlaceSlope(raised, SymbolAt(cell) == '#', center, ground, random);
                return;
            }

            switch (SymbolAt(cell))
            {
                case 'R':
                    PlaceRiver(cell, center, ground);
                    break;
                case 'B':
                    PlaceBridge(cell, center, ground, platforms);
                    break;
                case 'T':
                    Place("Clearing_Rock", ground, center, quarter);
                    break;
                case 'F':
                    Place("Ground_Grass", ground, center, 0f);
                    break;
                case '#':
                    PlaceRoad(cell, center, ground);
                    break;
                case 'd':
                    Place("Clearing_Dirt", ground, center, quarter);
                    break;
                case 's':
                    Place("Clearing_Sand", ground, center, quarter);
                    break;
                case 'r':
                    Place("Clearing_Rock", ground, center, quarter);
                    break;
                case 'P':
                    Place("Ground_Grass", ground, center, 0f);
                    Place("Plateau_Large", platforms, center, quarter);
                    break;
                case 'p':
                    Place("Ground_Grass", ground, center, 0f);
                    Place("Plateau_Small", platforms, center, quarter);
                    break;
                case 'L':
                    Place("Ground_Grass", ground, center, 0f);
                    Place("Plateau_Long", platforms, center, 0f);
                    break;
                case 'S':
                    Place("Clearing_Dirt", ground, center, quarter);
                    Place("Pad_Stone", platforms, center, 0f);
                    break;
                case 'W':
                    Place("Clearing_Sand", ground, center, quarter);
                    Place("Pad_Wood", platforms, center, 0f);
                    break;
                default:
                    Place(OpenGround(cell, random), ground, center, quarter);
                    break;
            }
        }

        /// <summary>Gently rolling ground out in the open, level ground where buildings stand.</summary>
        private static string OpenGround(Vector2Int cell, System.Random random)
        {
            Vector3 center = CenterOf(cell);
            if (Town.Any(item => CellOf(new Vector3(item.x, 0f, item.z)) == cell) || center.magnitude < Tile)
            {
                return "Ground_Grass";
            }

            return random.Next(3) == 0 ? "Ground_Dip" : "Ground_Mound";
        }

        private static bool[] RaisedCorners(Vector2Int cell)
        {
            return new[]
            {
                Hills[cell.y][cell.x] == 'X', Hills[cell.y][cell.x + 1] == 'X',
                Hills[cell.y + 1][cell.x + 1] == 'X', Hills[cell.y + 1][cell.x] == 'X'
            };
        }

        private static void PlaceSlope(bool[] raised, bool road, Vector3 center, Transform ground, System.Random random)
        {
            foreach ((string piece, bool[] pattern) in Slopes)
            {
                for (int turn = 0; turn < 4; turn++)
                {
                    if (Enumerable.Range(0, 4).All(corner => raised[(corner + turn) % 4] == pattern[corner]))
                    {
                        string variant = piece != "Hill_Edge" ? piece
                            : road ? "Hill_Ramp" : random.Next(2) == 0 ? "Hill_Edge" : "Hill_Edge_B";
                        Place(variant, ground, center, turn * 90f);
                        return;
                    }
                }
            }

            throw new InvalidOperationException($"No slope fits the hill corners round {center}.");
        }

        private static void PlaceRiver(Vector2Int cell, Vector3 center, Transform ground)
        {
            bool[] flows = Directions.Select(direction => IsWater(cell, direction)).ToArray();
            for (int turn = 0; turn < 4; turn++)
            {
                if (flows[turn] && flows[(turn + 1) % 4])
                {
                    Place("River_Bend", ground, center, turn * 90f);
                    return;
                }
            }

            Place((cell.x + cell.y) % 2 == 0 ? "River_Wiggle" : "River_Straight", ground, center, flows[0] ? 0f : 90f);
        }

        /// <summary>The river runs one way and the road crosses it.</summary>
        private static void PlaceBridge(Vector2Int cell, Vector3 center, Transform ground, Transform platforms)
        {
            bool flowsNorth = IsWater(cell, Directions[0]) && IsWater(cell, Directions[2]);
            float roadYaw = flowsNorth ? 90f : 0f;
            Place("River_Crossing", ground, center, roadYaw + 90f);
            bool stone = cell.x == Map.Length / 2 || cell.y == Map.Length / 2;
            Place(stone ? "Bridge_Stone" : "Bridge_Wood", platforms, center, roadYaw);
        }

        private static bool IsWater(Vector2Int cell, Vector2Int direction)
        {
            char next = SymbolAt(cell + direction);
            return next == 'R' || next == ' ' || (next == 'B' && SymbolAt(cell + direction * 2) != '#');
        }

        private static void PlaceRoad(Vector2Int cell, Vector3 center, Transform ground)
        {
            bool[] neighbours = Directions.Select(direction => IsRoad(SymbolAt(cell + direction))).ToArray();
            foreach ((string piece, bool[] open) in Roads)
            {
                for (int turn = 0; turn < 4; turn++)
                {
                    if (Enumerable.Range(0, 4).All(side => neighbours[(side + turn) % 4] == open[side]))
                    {
                        Place(piece, ground, center, turn * 90f);
                        return;
                    }
                }
            }

            throw new InvalidOperationException($"No road piece fits column {cell.x}, row {cell.y}.");
        }

        private static void BuildCoast(Transform coast)
        {
            for (int side = 0; side < 4; side++)
            {
                Quaternion turn = Quaternion.Euler(0f, side * 90f, 0f);
                for (int i = 0; i < Map.Length; i++)
                {
                    Vector3 position = turn * new Vector3((i - Map.Length / 2) * Tile, 0f, HalfSize);
                    bool mouth = SymbolAt(CellOf(position * 0.95f)) == 'R';
                    string piece = mouth ? "Shore_Mouth" : (i + side) % 2 == 0 ? "Shore_A" : "Shore_B";
                    Place(piece, coast, position, side * 90f);
                }

                Place("Shore_Corner", coast, turn * new Vector3(HalfSize, 0f, HalfSize), side * 90f);
            }

            // The road runs south to the pier.
            Place("Pier", coast, new Vector3(0f, 0.1f, -HalfSize - 9f), 180f);
        }

        private static void BuildSea(Transform world)
        {
            GameObject sea = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sea.name = "Sea";
            UnityEngine.Object.DestroyImmediate(sea.GetComponent<Collider>());
            sea.transform.SetParent(world, false);
            sea.transform.SetPositionAndRotation(Vector3.up * WaterLevel, Quaternion.Euler(90f, 0f, 0f));
            sea.transform.localScale = Vector3.one * 900f;
            Renderer renderer = sea.GetComponent<Renderer>();
            renderer.sharedMaterial = BuilderAssets.Sea();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void BuildBounds(Transform world)
        {
            Transform bounds = Group(world, "Bounds");
            for (int side = 0; side < 4; side++)
            {
                Vector3 position = Quaternion.Euler(0f, side * 90f, 0f) * new Vector3(0f, 5f, HalfSize);
                Vector3 size = side % 2 == 0 ? new Vector3(230f, 12f, 2f) : new Vector3(2f, 12f, 230f);
                Solid(bounds, "Edge" + side, position, size, Layers.Blocker);
            }
        }

        private static void Solid(Transform parent, string name, Vector3 position, Vector3 size, int layer)
        {
            GameObject solid = new GameObject(name) { layer = layer };
            solid.transform.SetParent(parent, false);
            solid.transform.localPosition = position;
            solid.AddComponent<BoxCollider>().size = size;
        }

        private static void BuildProps(Transform props, System.Random random, List<Vector3> used)
        {
            for (int row = 0; row < Map.Length; row++)
            {
                for (int column = 0; column < Map.Length; column++)
                {
                    Vector2Int cell = new Vector2Int(column, row);
                    char symbol = SymbolAt(cell);
                    if (symbol == '.' && random.NextDouble() < 0.66)
                    {
                        // A wood fills part of the tile and leaves the rest open to drive through.
                        Vector3 middle = CenterOf(cell) + new Vector3(Range(random, -4f, 4f), 0f, Range(random, -4f, 4f));
                        Scatter(props, "Tree", 4 + random.Next(5), spot => Flat(spot, middle) < 5.5f,
                            2.9f, middle, 6f, random, used);
                    }
                    else if (symbol == 'P' || symbol == 'L')
                    {
                        Scatter(props, random.Next(2) == 0 ? "Tree" : "Palm", 3, _ => true, 3f, CenterOf(cell), 3.2f, random, used);
                    }
                }
            }

            Scatter(props, "Rock", 18, OnOpenGrass, 7f, Vector3.zero, HalfSize, random, used);
            Scatter(props, "Cliff", 7, OnHillside, 14f, Vector3.zero, HalfSize, random, used);
            Scatter(props, "Rock", 16, OnHillside, 5f, Vector3.zero, HalfSize, random, used);
            Scatter(props, "Bush", 44, OnOpenGrass, 4f, Vector3.zero, HalfSize, random, used);
            Scatter(props, "Bush", 10, InTown, 5f, Vector3.zero, HalfSize, random, used);
            Scatter(props, "Tree", 9, InTown, 6f, Vector3.zero, HalfSize, random, used);
            Scatter(props, "Palm", 16, spot => SymbolAt(CellOf(spot)) == 's', 5f, Vector3.zero, HalfSize, random, used);
            Scatter(props, "Sandbags", 6, OnClearing, 9f, Vector3.zero, HalfSize, random, used);
            Scatter(props, "Crates", 8, OnClearing, 7f, Vector3.zero, HalfSize, random, used);
            Scatter(props, "Palm", 70, spot => Mathf.Abs(Edge(spot) - 115.5f) < 2.5f && !NearPier(spot) && !NearMouth(spot), 6f,
                Vector3.zero, 120f, random, used);
            Scatter(props, "Cliff", 14, spot => Mathf.Abs(Edge(spot) - 126f) < 3f && !NearPier(spot) && !NearMouth(spot), 16f,
                Vector3.zero, 130f, random, used);
            Scatter(props, "Reeds", 70, OnRiverbank, 1.8f, Vector3.zero, HalfSize, random, used);
            Scatter(props, "Flowers", 110, spot => OnOpenGrass(spot) || InTown(spot), 2.4f, Vector3.zero, HalfSize, random, used);
            Scatter(props, "Tuft", 300, spot => OnOpenGrass(spot) || OnHillside(spot), 1.8f, Vector3.zero, HalfSize, random, used);
            Scatter(props, "Pebbles", 110, spot => Edge(spot) < 119f && OnGround(spot).y > -0.6f, 2f, Vector3.zero, 120f, random, used);
        }

        private static void Scatter(
            Transform parent, string piece, int count, Func<Vector3, bool> allowed, float spacing, Vector3 center,
            float reach, System.Random random, List<Vector3> used)
        {
            int placed = 0;
            for (int attempt = 0; attempt < count * 60 && placed < count; attempt++)
            {
                Vector3 spot = center + new Vector3(Range(random, -reach, reach), 0f, Range(random, -reach, reach));
                bool startArea = new Vector2(spot.x, spot.z).magnitude < 14f;
                if (startArea || !allowed(spot) || used.Any(other => Flat(other, spot) < spacing))
                {
                    continue;
                }

                spot = OnGround(spot);
                if (Physics.CheckSphere(spot + Vector3.up, 0.9f, Layers.ObstacleMask & ~(1 << Layers.Blocker)))
                {
                    continue; // Inside a building.
                }

                used.Add(spot);
                placed++;
                GameObject prop = Place(piece, parent, spot, Range(random, 0f, 360f));
                prop.transform.localScale = Vector3.one * Range(random, 0.85f, 1.25f) * (piece == "Flowers" ? 0.65f : 1f);
            }
        }

        private static GameObject Place(string piece, Transform parent, Vector3 position, float yaw)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(PrefabFor(piece), parent);
            instance.transform.localPosition = position;
            instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return instance;
        }

        /// <summary>One prefab per piece, so a change to the prefab reaches every copy in the scene.</summary>
        private static GameObject PrefabFor(string piece)
        {
            if (Prefabs.TryGetValue(piece, out GameObject ready))
            {
                return ready;
            }

            GameObject instance = new GameObject(piece);
            GameObject model = BuilderAssets.Model(ModelFor(piece), instance.transform, Vector3.zero);
            AddCollider(piece, instance, model);
            if (piece == "Windmill")
            {
                Transform sails = BuilderAssets.Pivot(
                    BuilderAssets.Find(model, "Sails"), instance.transform, Quaternion.identity);
                sails.gameObject.AddComponent<SpinComponent>();
            }

            foreach (Transform child in instance.GetComponentsInChildren<Transform>())
            {
                child.gameObject.isStatic = !child.name.StartsWith("Sails");
            }

            GameObject prefab = BuilderAssets.SavePrefab(instance, "Terrain");
            UnityEngine.Object.DestroyImmediate(instance);
            Prefabs[piece] = prefab;
            return prefab;
        }

        private static string ModelFor(string piece)
        {
            return piece == "River_Crossing" ? "River_Straight" : piece;
        }

        private static void AddCollider(string piece, GameObject instance, GameObject model)
        {
            float radius;
            switch (piece)
            {
                case "River_Straight":
                case "River_Wiggle":
                    Stand(model);
                    Wall(instance, Vector3.zero, new Vector3(RiverHalfWidth * 2f, 6f, Tile), 0f);
                    return;
                case "River_Crossing":
                    Stand(model);
                    Wall(instance, Vector3.forward * 7f, new Vector3(RiverHalfWidth * 2f, 6f, 6f), 0f);
                    Wall(instance, Vector3.back * 7f, new Vector3(RiverHalfWidth * 2f, 6f, 6f), 0f);
                    return;
                case "River_Bend":
                    // The river turns round the tile's north-east corner.
                    Stand(model);
                    for (int i = 0; i < 6; i++)
                    {
                        float angle = 7.5f + i * 15f;
                        Vector3 toArc = Quaternion.Euler(0f, 180f + angle, 0f) * Vector3.forward * Tile * 0.5f;
                        Wall(instance, new Vector3(Tile, 0f, Tile) * 0.5f + toArc, new Vector3(3.6f, 6f, RiverHalfWidth * 2f), angle);
                    }

                    return;
                case "Hill_Edge":
                case "Hill_Edge_B":
                    Stand(model);
                    Wall(instance, new Vector3(0f, 2.5f, CliffLine), new Vector3(Tile, 9f, CliffDepth), 0f);
                    return;
                case "Hill_Ramp":
                    // Rock on both sides, with the road climbing between them.
                    Stand(model);
                    for (int half = -1; half <= 1; half += 2)
                    {
                        Wall(instance, new Vector3(half * 8.1f, 2.5f, CliffLine), new Vector3(3.8f, 9f, CliffDepth), 0f);
                        Wall(instance, new Vector3(half * 5.9f, 2.5f, CliffLine), new Vector3(0.6f, 9f, 11f), 0f);
                    }

                    return;
                case "Hill_Corner":
                    Stand(model);
                    CurvedWall(instance, new Vector3(-10f, 2.5f, -10f), 9.6f, 0f);
                    return;
                case "Hill_Inner":
                    Stand(model);
                    CurvedWall(instance, new Vector3(10f, 2.5f, 10f), 10.4f, 180f);
                    return;
                case "Bridge_Stone":
                case "Bridge_Wood":
                    Stand(BuilderAssets.Find(model, "Deck").gameObject);
                    float side = piece == "Bridge_Stone" ? 3.75f : 3.25f;
                    Wall(instance, Vector3.right * side, new Vector3(0.5f, 6f, 18f), 0f);
                    Wall(instance, Vector3.left * side, new Vector3(0.5f, 6f, 18f), 0f);
                    return;
                case "House_Cottage":
                case "House_Red":
                case "House_Tall":
                case "Barn":
                case "Church":
                case "Windmill":
                case "Ruin":
                case "Stall":
                case "Cart":
                case "Fence":
                    Fit(piece, instance, model);
                    return;
                case "Well": radius = 1.3f; break;
                case "Hay": radius = 0.9f; break;
                case "Tree": radius = 0.6f; break;
                case "Palm": radius = 0.45f; break;
                case "Rock": radius = 1.5f; break;
                case "Cliff": radius = 3.2f; break;
                case "Bush": radius = 0.9f; break;
                case "Sandbags": radius = 1.6f; break;
                case "Crates": radius = 1.1f; break;
                default:
                    if (piece.StartsWith("Plateau"))
                    {
                        MeshFilter filter = model.GetComponentInChildren<MeshFilter>();
                        filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                    }
                    else if (IsGround(piece))
                    {
                        Stand(model);
                    }

                    return;
            }

            CapsuleCollider capsule = instance.AddComponent<CapsuleCollider>();
            capsule.radius = radius;
            capsule.height = Mathf.Max(2f, radius * 2f);
            capsule.center = Vector3.up * capsule.height * 0.5f;
        }

        private static bool IsGround(string piece)
        {
            return new[] { "Ground_", "Road_", "Clearing_", "Hill_", "Shore_" }.Any(piece.StartsWith);
        }

        /// <summary>Makes a piece something vehicles stand on.</summary>
        private static void Stand(GameObject model)
        {
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>())
            {
                filter.gameObject.layer = Layers.Ground;
                filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            }
        }

        /// <summary>Invisible wall that keeps vehicles off cliffs and out of the water. Shells pass through it.</summary>
        private static void Wall(GameObject instance, Vector3 position, Vector3 size, float yaw)
        {
            GameObject wall = new GameObject("Bank") { layer = Layers.Blocker };
            wall.transform.SetParent(instance.transform, false);
            wall.transform.localPosition = position + Vector3.up;
            wall.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            wall.AddComponent<BoxCollider>().size = size;
        }

        /// <summary>A quarter circle of walls, starting at the given direction and turning clockwise.</summary>
        private static void CurvedWall(GameObject instance, Vector3 center, float radius, float from)
        {
            const int parts = 5;
            for (int i = 0; i < parts; i++)
            {
                float angle = from + (i + 0.5f) * 90f / parts;
                Vector3 position = center + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
                Wall(instance, position, new Vector3(radius * 0.34f, 9f, CliffDepth), angle);
            }
        }

        /// <summary>A box round the walls of a building, leaving out most of the roof's overhang.</summary>
        private static void Fit(string piece, GameObject instance, GameObject model)
        {
            Bounds bounds = piece == "Windmill"
                ? new Bounds(Vector3.up * 5f, new Vector3(5.4f, 10f, 5.4f))
                : model.GetComponentInChildren<Renderer>().bounds;
            float share = piece == "Fence" || piece == "Ruin" || piece == "Stall" ? 1f : 0.88f;
            BoxCollider box = instance.AddComponent<BoxCollider>();
            box.center = bounds.center;
            box.size = new Vector3(bounds.size.x * share, bounds.size.y, bounds.size.z * share);
        }

        private static Transform Group(Transform parent, string name)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        private static Vector3 OnGround(Vector3 spot)
        {
            // Plateaus are solid props, so they are asked as well.
            const int mask = Layers.GroundMask | (1 << 0);
            bool onPlateau = "PpL".IndexOf(SymbolAt(CellOf(spot))) >= 0;
            Vector3 from = new Vector3(spot.x, 60f, spot.z);
            bool found = Physics.Raycast(from, Vector3.down, out RaycastHit hit, 90f, onPlateau ? mask : Layers.GroundMask);
            return new Vector3(spot.x, found ? hit.point.y : 0f, spot.z);
        }

        private static float Flat(Vector3 a, Vector3 b)
        {
            return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
        }

        private static bool IsRoad(char symbol)
        {
            return symbol == '#' || symbol == 'B';
        }

        private static bool OnOpenGrass(Vector3 spot)
        {
            return SymbolAt(CellOf(spot)) == '.' && !InTown(spot);
        }

        private static bool InTown(Vector3 spot)
        {
            return spot.x > 9f && spot.x < 51f && Mathf.Abs(spot.z) > 8f && spot.z > -31f && spot.z < 52f;
        }

        private static bool OnHillside(Vector3 spot)
        {
            Vector2Int cell = CellOf(spot);
            bool inside = cell.x >= 0 && cell.y >= 0 && cell.x < Map.Length && cell.y < Map.Length;
            float height = OnGround(spot).y;
            return inside && SymbolAt(cell) == '.' && height > 0.1f && height < 1.8f;
        }

        private static bool OnRiverbank(Vector3 spot)
        {
            char symbol = SymbolAt(CellOf(spot));
            float height = OnGround(spot).y;
            return symbol == 'R' && height < -0.75f && height > -1.35f;
        }

        private static bool NearMouth(Vector3 spot)
        {
            return Mathf.Abs(spot.x - 60f) < 9f && spot.z > 0f || Mathf.Abs(spot.x + 60f) < 9f && spot.z < 0f;
        }

        private static bool OnClearing(Vector3 spot)
        {
            char symbol = SymbolAt(CellOf(spot));
            return symbol == 'd' || symbol == 's' || symbol == 'r';
        }

        private static bool NearPier(Vector3 spot)
        {
            return spot.z < 0f && Mathf.Abs(spot.x) < 9f;
        }

        private static float Edge(Vector3 spot)
        {
            return Mathf.Max(Mathf.Abs(spot.x), Mathf.Abs(spot.z));
        }

        private static float Range(System.Random random, float minimum, float maximum)
        {
            return Mathf.Lerp(minimum, maximum, (float)random.NextDouble());
        }

        private static Vector3 CenterOf(Vector2Int cell)
        {
            int middle = Map.Length / 2;
            return new Vector3((cell.x - middle) * Tile, 0f, (middle - cell.y) * Tile);
        }

        private static Vector2Int CellOf(Vector3 spot)
        {
            int middle = Map.Length / 2;
            return new Vector2Int(Mathf.RoundToInt(spot.x / Tile) + middle, middle - Mathf.RoundToInt(spot.z / Tile));
        }

        private static char SymbolAt(Vector2Int cell)
        {
            bool inside = cell.x >= 0 && cell.y >= 0 && cell.x < Map.Length && cell.y < Map.Length;
            return inside ? Map[cell.y][cell.x] : ' ';
        }
    }
}
