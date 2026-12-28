using UnityEngine;

namespace Towline.Suspension
{
    /// <summary>Invented roughness of the ground. The same spot always gives the same bump, so wheels follow each other.</summary>
    public static class GroundBumps
    {
        private const float Offset = 512.3f;

        /// <summary>From 0 (flat) to 1 (top of a bump).</summary>
        public static float HeightAt(Vector3 position)
        {
            float broad = Mathf.PerlinNoise(position.x * 0.55f + Offset, position.z * 0.55f + Offset);
            float sharp = Mathf.PerlinNoise(position.x * 1.7f + Offset, position.z * 1.7f - Offset);
            return Mathf.Clamp01(broad * 0.6f + Mathf.Clamp01((sharp - 0.45f) * 2.5f) * 0.55f);
        }
    }
}
