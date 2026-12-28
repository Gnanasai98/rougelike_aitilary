using UnityEngine;

namespace Towline.Combat
{
    public interface ITarget
    {
        TargetKind Kind { get; }
        Vector3 Position { get; }
        Vector3 Velocity { get; }
        bool IsAlive { get; }

        /// <summary>True for enemies that shoot back.</summary>
        bool IsArmed { get; }
    }
}
