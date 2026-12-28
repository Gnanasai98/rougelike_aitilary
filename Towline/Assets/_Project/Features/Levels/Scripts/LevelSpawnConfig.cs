using System;
using UnityEngine;

namespace Towline.Levels
{
    /// <summary>One group of the same enemy within a wave.</summary>
    [Serializable]
    public struct LevelSpawnConfig
    {
        public LevelEnemyKind kind;
        public int count;
        public LevelSide side;
        [Tooltip("Seconds after the start of the wave.")]
        public float delay;
        [Tooltip("Seconds between the enemies of this group.")]
        public float spacing;
    }
}
