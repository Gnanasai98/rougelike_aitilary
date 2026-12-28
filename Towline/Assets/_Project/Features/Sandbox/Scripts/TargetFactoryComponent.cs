using System;
using System.Collections.Generic;
using Towline.Combat;
using Towline.Core;
using UnityEngine;

namespace Towline.Sandbox
{
    public sealed class TargetFactoryComponent : MonoBehaviour, ITargetFactory
    {
        private const float ClearRadius = 5f;

        [Tooltip("In the order of SandboxTargetType.")]
        [SerializeField] private TargetDummyComponent[] prefabs;
        [SerializeField] private Transform player;

        private readonly List<TargetDummyComponent> _alive = new List<TargetDummyComponent>();
        private SandboxConfig _config;
        private WeaponConfig _tankGun;
        private WeaponConfig _planeGun;
        private IGroundService _ground;
        private IRouteService _routes;

        public void Bind(
            SandboxConfig config, WeaponConfig tankGun, WeaponConfig planeGun, IGroundService ground, IRouteService routes)
        {
            _config = config;
            _tankGun = tankGun;
            _planeGun = planeGun;
            _ground = ground;
            _routes = routes;
        }

        public bool IsFree(SandboxTargetType type, Vector3 position)
        {
            if (!IsAirborne(type) && !_routes.CanReachGoal(position))
            {
                return false;
            }

            // Props, buildings, water and other targets count; the ground itself does not.
            Vector3 center = _ground.OnGround(position, ClearRadius * 0.5f);
            return !Physics.CheckSphere(center, ClearRadius, Layers.ObstacleMask);
        }

        public void Create(SandboxTargetType type, Vector3 position, Action onDestroyed)
        {
            Quaternion rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
            if (!IsAirborne(type))
            {
                // Even when no free place was found, it must not start in a river or inside a rock.
                position = _ground.OnGround(_routes.CanReachGoal(position) ? position : _routes.NearestReachable(position));
            }

            TargetDummyComponent dummy = Instantiate(prefabs[(int)type], position, rotation, transform);
            dummy.Begin(_config, player, () =>
            {
                _alive.Remove(dummy);
                onDestroyed();
            });
            _alive.Add(dummy);
            if (dummy.TryGetComponent(out EnemyGunComponent gun))
            {
                gun.Begin(_config, type == SandboxTargetType.MovingPlane ? _planeGun : _tankGun, player);
            }
        }

        private static bool IsAirborne(SandboxTargetType type)
        {
            return type == SandboxTargetType.StaticAir || type == SandboxTargetType.MovingPlane;
        }

        public void DestroyAll()
        {
            foreach (TargetDummyComponent dummy in _alive)
            {
                Destroy(dummy.gameObject);
            }

            _alive.Clear();
        }
    }
}
