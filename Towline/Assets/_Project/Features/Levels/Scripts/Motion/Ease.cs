using UnityEngine;

namespace Towline.Levels
{
    /// <summary>Curves from 0 to 1 that make movement on screen feel lively.</summary>
    public static class Ease
    {
        /// <summary>Fast at first, then settles.</summary>
        public static float Out(float t)
        {
            t = 1f - Mathf.Clamp01(t);
            return 1f - t * t * t;
        }

        /// <summary>Shoots a little past the end and comes back.</summary>
        public static float OutBack(float t)
        {
            const float overshoot = 1.7f;
            t = Mathf.Clamp01(t) - 1f;
            return 1f + (overshoot + 1f) * t * t * t + overshoot * t * t;
        }

        /// <summary>Up and down again: 0 at both ends, 1 in the middle.</summary>
        public static float Hop(float t)
        {
            return Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
        }
    }
}
