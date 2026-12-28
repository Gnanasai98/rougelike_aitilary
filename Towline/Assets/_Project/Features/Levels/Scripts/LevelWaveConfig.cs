using System;
using UnityEngine;

namespace Towline.Levels
{
    [Serializable]
    public struct LevelWaveConfig
    {
        [Tooltip("Shown under the wave number.")]
        public string hint;
        public LevelSpawnConfig[] spawns;
    }
}
