using System;
using UnityEngine;

namespace Towline.Sandbox
{
    public interface ITargetFactory
    {
        /// <summary>Whether there is room here, and on the ground also a way from here to the player.</summary>
        bool IsFree(SandboxTargetType type, Vector3 position);
        void Create(SandboxTargetType type, Vector3 position, Action onDestroyed);
        void DestroyAll();
    }
}
