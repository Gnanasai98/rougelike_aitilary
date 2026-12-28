using System;
using UnityEngine;

namespace Towline.Sandbox
{
    public interface ITargetFactory
    {
        bool IsFree(Vector3 position);
        void Create(SandboxTargetType type, Vector3 position, Action onDestroyed);
        void DestroyAll();
    }
}
