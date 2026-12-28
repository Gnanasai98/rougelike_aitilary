using UnityEngine;

namespace Towline.Combat
{
    public interface IProjectilePool
    {
        int ActiveCount { get; }

        void Spawn(Vector3 position, Vector3 direction, WeaponConfig weapon);
        void Release(ProjectileComponent projectile);
        void ClearAll();
    }
}
