using Towline.Combat;
using Towline.Core;
using UnityEngine;

namespace Towline.Sandbox
{
    /// <summary>Shoots at the player's unit from a tank turret or the nose of a plane.</summary>
    public sealed class EnemyGunComponent : MonoBehaviour
    {
        private const float AimHeight = 1.3f;

        [Tooltip("Points along the barrel.")]
        [SerializeField] private Transform mount;
        [SerializeField] private Vector3 muzzleOffset = new Vector3(0f, 0.3f, 2.6f);
        [Tooltip("Largest angle between the barrel and the player when firing.")]
        [SerializeField] private float aimCone = 10f;
        [SerializeField] private bool aircraft;

        private EnemyGunService _gun;
        private WeaponConfig _weapon;
        private Transform _player;
        private Camera _camera;
        private float _range;

        public void Begin(SandboxConfig config, WeaponConfig weapon, Transform player)
        {
            _weapon = weapon;
            _player = player;
            _camera = Camera.main;
            _range = aircraft ? config.planeFireRange : config.tankFireRange;
            int burst = aircraft ? config.planeBurst : 1;
            float reload = aircraft ? config.planeSecondsBetweenBursts : 1f / Mathf.Max(0.05f, weapon.shotsPerSecond);
            _gun = new EnemyGunService(weapon, burst, reload, () => Random.value);
        }

        private void Update()
        {
            Vector3 muzzle = mount.TransformPoint(muzzleOffset);
            Vector3 toPlayer = _player.position + Vector3.up * AimHeight - muzzle;
            bool inCone = Vector3.Angle(mount.forward.WithoutHeight(), toPlayer.WithoutHeight()) < aimCone;
            if (!_gun.Tick(Time.deltaTime, inCone && toPlayer.magnitude < _range && IsClear(muzzle, toPlayer), _camera.Sees(transform.position)))
            {
                return;
            }

            Vector2 spread = Random.insideUnitCircle * _weapon.fixedSpreadDegrees;
            Vector3 direction = Quaternion.Euler(spread.x, spread.y, 0f) * toPlayer.normalized;
            ServiceLocator.Get<IProjectilePool>().Spawn(muzzle, direction, _weapon);
            ServiceLocator.Get<IEffects>().Muzzle(muzzle, direction, _weapon.projectileScale, _weapon.tracerColor);
        }

        /// <summary>A tank does not waste shells on the house between it and the player.</summary>
        private bool IsClear(Vector3 muzzle, Vector3 toPlayer)
        {
            return aircraft || TankProbe.HasClearShot(muzzle, muzzle + toPlayer);
        }
    }
}
