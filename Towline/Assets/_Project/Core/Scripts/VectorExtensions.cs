using UnityEngine;

namespace Towline.Core
{
    public static class VectorExtensions
    {
        public static Vector3 WithoutHeight(this Vector3 vector)
        {
            return new Vector3(vector.x, 0f, vector.z);
        }
    }
}
