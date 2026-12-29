using System;
using UnityEngine;

namespace Towline.Levels
{
    /// <summary>Where a road comes into the level. Only the enemy may use it.</summary>
    [Serializable]
    public struct LevelGatePlace
    {
        public Vector2 position;
        [Tooltip("Along the road, out of the level.")]
        public Vector2 outward;
    }
}
