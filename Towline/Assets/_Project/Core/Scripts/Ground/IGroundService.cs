using UnityEngine;

namespace Towline.Core
{
    public interface IGroundService
    {
        /// <summary>Height of the ground or bridge under a position. Zero where there is none.</summary>
        float HeightAt(Vector3 position);

        /// <summary>The same position, moved down or up onto the ground.</summary>
        Vector3 OnGround(Vector3 position, float above = 0f);

        /// <summary>Rotation of something this long and wide that faces a heading and rests on the slope.</summary>
        Quaternion Rest(Vector3 position, float heading, float halfLength, float halfWidth);
    }
}
