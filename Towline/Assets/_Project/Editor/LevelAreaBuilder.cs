using System.Collections.Generic;
using System.Linq;
using Towline.Core;
using Towline.Levels;
using UnityEngine;
using UnityEngine.Rendering;

namespace Towline.EditorTools
{
    /// <summary>
    /// Builds the three levels from their plans: ground tiles and roads, the borders, the strong and risky spots, and the
    /// scenery beyond.
    /// </summary>
    internal static class LevelAreaBuilder
    {
        public const float Tile = 20f;

        private const float WaterLevel = -1.1f;
        private const float DeckHalfWidth = 7.6f;
        private const float SpotSize = 19f;
        private const string BastionNotice = "BASTION: +25% DAMAGE";
        private const string StrongNotice = "STRONG SPOT: +25% DAMAGE, BETTER COVER";
        private const string RiskyNotice = "RISKY GROUND: HITS HURT MORE";

        /// <summary>What stands on each bridge, from its middle.</summary>
        private static readonly (string piece, float x, float z, float yaw)[] BridgeProps =
        {
            ("Sandbags", -18f, 16.6f, 300f), ("Sandbags", -18.2f, 7.6f, 240f),
            ("Bridge_Tower", 10.4f, 44f, 0f), ("Bridge_Tower", -10.4f, 44f, 0f),
            ("Bridge_Tower", 10.4f, -44f, 0f), ("Bridge_Tower", -10.4f, -44f, 0f)
        };

        public static LevelAreaComponent[] Build(float cameraYaw)
        {
            LevelAreaComponent[] areas = new[] { LevelLayouts.Crossroad(), LevelLayouts.Flanks(), LevelLayouts.Bridges() }
                .Select(layout => Area(layout, cameraYaw)).ToArray();
            ShowOnly(areas[0]);
            return areas;
        }

        public static Vector3 OnGround(Vector3 spot)
        {
            bool found = Physics.Raycast(spot + Vector3.up * 40f, Vector3.down, out RaycastHit hit, 60f, Layers.GroundMask);
            return found ? hit.point : spot;
        }

        private static LevelAreaComponent Area(LevelLayout layout, float cameraYaw)
        {
            ShowOnly(null);
            GameObject area = new GameObject(layout.Name);
            Sea(area.transform);
            LevelLoop[] borders = layout.Borders.Select(line => line.Loop).Concat(layout.BridgesEast.SelectMany(
                (east, i) => Deck(layout, east, i % 2 == 0 ? 1f : -1f))).ToArray();
            LevelLoop[] islands = layout.Islands.Select(line => line.Loop).ToArray();
            LevelOutlineService outline = new LevelOutlineService(borders, islands);

            Transform ground = Group(area.transform, "Ground");
            for (int row = 0; row < layout.Tiles; row++)
            {
                for (int column = 0; column < layout.Tiles; column++)
                {
                    Ground(layout, outline, row, column, ground);
                }
            }

            Transform bridges = Group(area.transform, "Bridges");
            for (int i = 0; i < layout.BridgesEast.Length; i++)
            {
                Bridge(bridges, new Vector3(layout.BridgesEast[i], 0f, (layout.Water.Value.x + layout.Water.Value.y) * 0.5f),
                    i % 2 * 180f);
            }

            Physics.SyncTransforms();
            Transform walls = Group(area.transform, "PlayerLimits");
            LevelBorderBuilder border = new LevelBorderBuilder(
                layout, outline, Group(area.transform, "Border"), walls, cameraYaw);
            border.Build();
            Transform zones = Group(area.transform, "Zones");
            foreach (Vector2 spot in layout.StrongSpots)
            {
                StrongSpot(zones, spot);
            }

            foreach (Vector2 spot in layout.RiskySpots)
            {
                RiskySpot(zones, spot);
            }

            Transform props = Group(area.transform, "Props");
            foreach ((string piece, float x, float z, float yaw) in layout.Props)
            {
                LevelPieces.Place(piece, props, OnGround(new Vector3(x, 0f, z)), yaw);
            }

            Physics.SyncTransforms();
            Scenery(Group(area.transform, "Scenery"), layout, outline, border);
            Pose start = new Pose(new Vector3(layout.Start.x, 0f, layout.Start.y), Quaternion.Euler(0f, layout.StartHeading, 0f));
            LevelAreaComponent component = area.AddComponent<LevelAreaComponent>();
            component.Describe(walls.gameObject, start, layout.HalfSize - 2f, borders, islands, border.Gates);
            LevelPictureBuilder.Save(layout, cameraYaw);
            return component;
        }

        /// <summary>The roadway of a bridge and the raised bastion at its side, as drivable ground.</summary>
        private static IEnumerable<LevelLoop> Deck(LevelLayout layout, float east, float side)
        {
            float middle = (layout.Water.Value.x + layout.Water.Value.y) * 0.5f;
            yield return Box(east - DeckHalfWidth, layout.Water.Value.x - 12f, east + DeckHalfWidth, layout.Water.Value.y + 12f);
            float a = east - side * 19.6f;
            float b = east - side * 5f;
            yield return Box(Mathf.Min(a, b), middle + side * 12f - 6.8f, Mathf.Max(a, b), middle + side * 12f + 6.8f);
        }

        private static LevelLoop Box(float west, float south, float east, float north)
        {
            return new LevelLoop(new Vector2(west, south), new Vector2(east, south), new Vector2(east, north), new Vector2(west, north));
        }

        /// <summary>Levels share the same place, so a finished one must not catch the rays of the next.</summary>
        private static void ShowOnly(LevelAreaComponent area)
        {
            foreach (LevelAreaComponent other in Object.FindObjectsOfType<LevelAreaComponent>(true))
            {
                other.gameObject.SetActive(other == area);
            }
        }

        private static void Ground(LevelLayout layout, LevelOutlineService outline, int row, int column, Transform ground)
        {
            Vector2 center = CenterOf(layout, row, column);
            if (IsSea(layout, row, column))
            {
                return;
            }

            Vector3 position = new Vector3(center.x, 0f, center.y);
            if (IsRoad(layout, row, column))
            {
                (string piece, float yaw) = RoadPiece(layout, row, column);
                LevelPieces.Place(piece, ground, position, yaw);
            }
            else
            {
                LevelPieces.Place(OpenGround(layout, outline, center, row + column), ground, position, (row + column) % 4 * 90f);
            }

            for (int side = 0; side < 4; side++)
            {
                (int nextRow, int nextColumn) = Beside(row, column, side);
                if (!IsSea(layout, nextRow, nextColumn))
                {
                    continue;
                }

                Quaternion turn = Quaternion.Euler(0f, side * 90f, 0f);
                LevelPieces.Place((row + column) % 2 == 0 ? "Shore_A" : "Shore_B", ground,
                    position + turn * Vector3.forward * Tile * 0.5f, side * 90f);
                (int cornerRow, int cornerColumn) = Beside(row, column, (side + 1) % 4);
                if (IsSea(layout, cornerRow, cornerColumn))
                {
                    LevelPieces.Place("Shore_Corner", ground, position + turn * new Vector3(1f, 0f, 1f) * Tile * 0.5f, side * 90f);
                }
            }
        }

        private static string OpenGround(LevelLayout layout, LevelOutlineService outline, Vector2 center, int number)
        {
            if (layout.StrongSpots.Contains(center))
            {
                return "Clearing_Rock";
            }

            if (layout.RiskySpots.Contains(center))
            {
                return "Clearing_Dirt";
            }

            // Level wherever the player drives or something of the border stands.
            bool isFar = !outline.Contains(new Vector3(center.x, 0f, center.y)) && Enumerable.Range(0, 8).All(i =>
                !outline.Contains(new Vector3(center.x, 0f, center.y) + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * 16f));
            return !isFar ? "Ground_Grass" : number % 3 == 0 ? "Ground_Dip" : "Ground_Mound";
        }

        /// <summary>The road piece that opens to every neighbouring road, and how far it is turned.</summary>
        private static (string, float) RoadPiece(LevelLayout layout, int row, int column)
        {
            bool[] open = Enumerable.Range(0, 4).Select(side =>
            {
                (int nextRow, int nextColumn) = Beside(row, column, side);
                return IsRoad(layout, nextRow, nextColumn);
            }).ToArray();
            foreach ((string piece, bool[] wanted) in TerrainBuilder.Roads)
            {
                for (int turn = 0; turn < 4; turn++)
                {
                    if (Enumerable.Range(0, 4).All(side => open[(side + turn) % 4] == wanted[side]))
                    {
                        return (piece, turn * 90f);
                    }
                }
            }

            throw new System.InvalidOperationException($"No road piece fits row {row}, column {column} of {layout.Name}.");
        }

        private static bool IsRoad(LevelLayout layout, int row, int column)
        {
            Vector2 center = CenterOf(layout, row, column);
            bool isBridge = layout.BridgesEast.Contains(center.x) && IsWater(layout, center);
            return isBridge || layout.Roads.Any(road =>
                center.x >= Mathf.Min(road.from.x, road.to.x) - 1f && center.x <= Mathf.Max(road.from.x, road.to.x) + 1f
                && center.y >= Mathf.Min(road.from.y, road.to.y) - 1f && center.y <= Mathf.Max(road.from.y, road.to.y) + 1f);
        }

        private static bool IsSea(LevelLayout layout, int row, int column)
        {
            bool inside = row >= 0 && column >= 0 && row < layout.Tiles && column < layout.Tiles;
            return !inside || IsWater(layout, CenterOf(layout, row, column));
        }

        private static bool IsWater(LevelLayout layout, Vector2 center)
        {
            return layout.Water.HasValue && center.y > layout.Water.Value.x && center.y < layout.Water.Value.y;
        }

        private static Vector2 CenterOf(LevelLayout layout, int row, int column)
        {
            return new Vector2(column - layout.Tiles / 2, layout.Tiles / 2 - row) * Tile;
        }

        /// <summary>Sides count clockwise from north.</summary>
        private static (int row, int column) Beside(int row, int column, int side)
        {
            return (row + (side == 0 ? -1 : side == 2 ? 1 : 0), column + (side == 1 ? 1 : side == 3 ? -1 : 0));
        }

        private static void Bridge(Transform parent, Vector3 middle, float yaw)
        {
            Transform bridge = LevelPieces.Place("Bridge_Long", parent, middle, yaw).transform;
            Physics.SyncTransforms();
            foreach ((string piece, float x, float z, float turn) in BridgeProps)
            {
                LevelPieces.Place(piece, parent, OnGround(bridge.TransformPoint(new Vector3(x, 0f, z))), turn + yaw);
            }

            Zone(parent, bridge.TransformPoint(new Vector3(-14f, LevelPieces.DeckHeight + 3f, 12f)), new Vector3(12.5f, 6f, 14f))
                .Describe(LevelZoneKind.Strong, 1.25f, 1f, BastionNotice);
        }

        /// <summary>A ring of sandbags with two ways out and a flag that is seen from far away.</summary>
        private static void StrongSpot(Transform parent, Vector2 spot)
        {
            Vector3 middle = new Vector3(spot.x, 0f, spot.y);
            foreach (float angle in new[] { 20f, 65f, 110f, 200f, 245f, 290f })
            {
                Vector3 way = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                LevelPieces.Place("Sandbags", parent, OnGround(middle + way * 8f), angle);
            }

            LevelPieces.Place("Flag_Safe", parent, OnGround(middle + new Vector3(-8f, 0f, 8f)), 0f);
            LevelPieces.Place("Crates", parent, OnGround(middle + new Vector3(8.4f, 0f, 0f)), 30f);
            Zone(parent, middle + Vector3.up * 3f, new Vector3(SpotSize, 8f, SpotSize))
                .Describe(LevelZoneKind.Strong, 1.25f, 0.8f, StrongNotice);
        }

        private static void RiskySpot(Transform parent, Vector2 spot)
        {
            Vector3 middle = new Vector3(spot.x, 0f, spot.y);
            LevelPieces.Place("Flag_Risk", parent, OnGround(middle + new Vector3(-8f, 0f, 8f)), 0f);
            LevelPieces.Place("Flag_Risk", parent, OnGround(middle + new Vector3(8f, 0f, -8f)), 0f);
            LevelPieces.Place("Crates", parent, OnGround(middle + new Vector3(7.6f, 0f, 7f)), 15f);
            Zone(parent, middle + Vector3.up * 3f, new Vector3(SpotSize, 8f, SpotSize))
                .Describe(LevelZoneKind.Risky, 1f, 1.35f, RiskyNotice);
        }

        private static LevelZoneComponent Zone(Transform parent, Vector3 middle, Vector3 size)
        {
            GameObject zone = new GameObject("Zone") { layer = Layers.Player };
            zone.transform.SetParent(parent, false);
            zone.transform.position = middle;
            BoxCollider area = zone.AddComponent<BoxCollider>();
            area.isTrigger = true;
            area.size = size;
            return zone.AddComponent<LevelZoneComponent>();
        }

        /// <summary>Woods and rocks beyond the borders; inside only flowers, grass and stones.</summary>
        private static void Scenery(Transform parent, LevelLayout layout, LevelOutlineService outline, LevelBorderBuilder border)
        {
            System.Random random = new System.Random(21);
            List<Vector3> used = new List<Vector3>();
            float edge = layout.HalfSize - 4f;
            bool Outside(Vector3 spot) => border.IsFree(new Vector2(spot.x, spot.z), 12f);
            bool Inside(Vector3 spot) => outline.Contains(spot, 2f);
            Spread(parent, "Tree", 230, 4.5f, Outside, edge, random, used);
            Spread(parent, "Rock", 22, 7f, Outside, edge, random, used);
            Spread(parent, "Bush", 50, 7f, Outside, edge, random, used);
            Spread(parent, "Flowers", 80, 5f, Inside, edge, random, used, 0.65f);
            Spread(parent, "Tuft", 260, 3f, Inside, edge, random, used);
            Spread(parent, "Tuft", 90, 5f, Outside, edge, random, used);
            Spread(parent, "Pebbles", 50, 6f, Inside, edge, random, used);
        }

        private static void Spread(
            Transform parent, string piece, int count, float spacing, System.Func<Vector3, bool> allowed, float edge,
            System.Random random, List<Vector3> used, float size = 1f)
        {
            for (int attempt = 0, placed = 0; attempt < count * 40 && placed < count; attempt++)
            {
                Vector3 spot = new Vector3(Range(random, -edge, edge), 0f, Range(random, -edge, edge));
                if (!allowed(spot) || used.Any(other => (other - spot).sqrMagnitude < spacing * spacing)
                    || !Physics.Raycast(spot + Vector3.up * 40f, Vector3.down, out RaycastHit hit, 60f, Layers.GroundMask)
                    || hit.point.y < -0.3f || hit.point.y > 2f
                    || Physics.CheckSphere(hit.point + Vector3.up, 1.2f, Layers.ObstacleMask & ~(1 << Layers.Player)))
                {
                    continue;
                }

                used.Add(spot);
                placed++;
                LevelPieces.Place(piece, parent, hit.point, Range(random, 0f, 360f), Range(random, 0.85f, 1.25f) * size);
            }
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

        private static float Range(System.Random random, float minimum, float maximum)
        {
            return Mathf.Lerp(minimum, maximum, (float)random.NextDouble());
        }
    }
}
