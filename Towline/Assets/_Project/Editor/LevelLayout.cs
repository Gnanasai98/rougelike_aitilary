using UnityEngine;

namespace Towline.EditorTools
{
    /// <summary>The plan of one level, in metres seen from above: x is east, y is north.</summary>
    internal sealed class LevelLayout
    {
        public string Name;
        /// <summary>Ground tiles along each side, an odd number.</summary>
        public int Tiles;
        public Vector2 Start;
        public float StartHeading;
        /// <summary>The edges of the ground that the player can drive on.</summary>
        public LevelLine[] Borders;
        /// <summary>Woods, houses and rocks inside the borders.</summary>
        public LevelLine[] Islands;
        /// <summary>Roads from one point to another. They run north or east along the middle of the tiles.</summary>
        public (Vector2 from, Vector2 to)[] Roads;
        /// <summary>A point on a road, and the way it leaves the level: 0 north, 1 east, 2 south, 3 west.</summary>
        public (Vector2 road, int side)[] Gates;
        /// <summary>Middles of tiles with sandbags, good to plant the gun.</summary>
        public Vector2[] StrongSpots;
        /// <summary>Middles of open tiles with treasure.</summary>
        public Vector2[] RiskySpots;
        /// <summary>South and north edge of the water between two halves, if any.</summary>
        public Vector2? Water;
        /// <summary>Where the bridges over it stand.</summary>
        public float[] BridgesEast = new float[0];
        /// <summary>Piece, east, north, and the way it faces.</summary>
        public (string piece, float x, float z, float yaw)[] Props;

        public float HalfSize => Tiles * LevelAreaBuilder.Tile * 0.5f;
    }
}
