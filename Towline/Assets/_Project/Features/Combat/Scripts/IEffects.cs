using UnityEngine;

namespace Towline.Combat
{
    public interface IEffects
    {
        void Muzzle(Vector3 position, Vector3 direction, float scale, Color color);
        void Casing(Vector3 position, Vector3 direction, float scale);
        void BarrelSmoke(Vector3 position);
        void Hit(Vector3 position, bool damaged);
        void DamageSmoke(Vector3 position);
        void Explosion(Vector3 position);
    }
}
