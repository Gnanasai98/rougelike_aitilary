using System;
using UnityEngine;

namespace Towline.Levels
{
    /// <summary>A closed line on the ground, seen from above: x is east, y is north.</summary>
    [Serializable]
    public struct LevelLoop
    {
        public Vector2[] points;

        public LevelLoop(params Vector2[] points)
        {
            this.points = points;
        }
    }
}
