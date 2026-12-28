using UnityEngine;

namespace Towline.Combat
{
    public struct AimResult
    {
        public Vector3 Point;
        /// <summary>What the shot is meant for, or null.</summary>
        public ITarget Target;
    }
}
