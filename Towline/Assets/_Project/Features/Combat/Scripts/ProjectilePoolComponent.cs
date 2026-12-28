using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Towline.Combat
{
    public sealed class ProjectilePoolComponent : MonoBehaviour, IProjectilePool
    {
        [SerializeField] private ProjectileComponent prefab;

        private readonly List<ProjectileComponent> _active = new List<ProjectileComponent>();
        private ObjectPool<ProjectileComponent> _pool;

        public int ActiveCount => _active.Count;

        private void Awake()
        {
            _pool = new ObjectPool<ProjectileComponent>(
                () => Instantiate(prefab, transform),
                projectile => projectile.gameObject.SetActive(true),
                projectile => projectile.gameObject.SetActive(false));
        }

        public void Spawn(Vector3 position, Vector3 direction, WeaponConfig weapon)
        {
            ProjectileComponent projectile = _pool.Get();
            _active.Add(projectile);
            projectile.Launch(this, position, direction, weapon);
        }

        public void Release(ProjectileComponent projectile)
        {
            if (_active.Remove(projectile))
            {
                _pool.Release(projectile);
            }
        }

        public void ClearAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Release(_active[i]);
            }
        }
    }
}
