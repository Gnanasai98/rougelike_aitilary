using UnityEngine;

namespace Towline.Core
{
    /// <summary>Physics layers. Named in Project Settings by the scene builder.</summary>
    public static class Layers
    {
        /// <summary>The player's own unit, which its shells pass through.</summary>
        public const int Player = 2;
        /// <summary>Terrain and bridge decks: what vehicles stand on.</summary>
        public const int Ground = 8;
        /// <summary>Invisible walls along water and the map edge. Stops vehicles, not shells.</summary>
        public const int Blocker = 9;

        public const int GroundMask = 1 << Ground;
        public const int PlayerShellMask = Physics.DefaultRaycastLayers & ~(1 << Blocker);
        public const int EnemyShellMask = PlayerShellMask | (1 << Player);
        public const int ObstacleMask = Physics.DefaultRaycastLayers & ~GroundMask;
    }
}
