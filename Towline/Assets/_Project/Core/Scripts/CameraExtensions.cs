using UnityEngine;

namespace Towline.Core
{
    public static class CameraExtensions
    {
        /// <summary>
        /// How far a point is from the middle of the picture: 1 on the edge, more outside it. Anything behind the
        /// camera counts as far outside.
        /// </summary>
        public static float EdgeRatio(this Camera camera, Vector3 point)
        {
            Vector3 view = camera.WorldToViewportPoint(point);
            return view.z <= 0f
                ? float.MaxValue
                : 2f * Mathf.Max(Mathf.Abs(view.x - 0.5f), Mathf.Abs(view.y - 0.5f));
        }

        /// <summary>True once a point is a little way inside the picture, so a whole model can be seen there.</summary>
        public static bool Sees(this Camera camera, Vector3 point)
        {
            return camera.EdgeRatio(point) < 0.95f;
        }
    }
}
