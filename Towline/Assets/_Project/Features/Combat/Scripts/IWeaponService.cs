using UnityEngine;

namespace Towline.Combat
{
    public interface IWeaponService
    {
        float Yaw { get; }
        float Pitch { get; }
        float SpreadDegrees { get; }
        WeaponConfig Config { get; }

        void Aim(float deltaTime, Vector3 worldDirection);
        bool TryFire(float deltaTime, bool triggerHeld, int barrelCount, out int barrel);
        Vector3 ApplySpread(Vector3 direction);
    }
}
