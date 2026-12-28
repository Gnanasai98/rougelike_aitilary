using System;
using Towline.Combat;
using Towline.Core;
using UnityEngine;

namespace Towline.Sandbox
{
    /// <summary>A shootable practice target. Its movement service decides where it goes.</summary>
    [RequireComponent(typeof(HealthComponent))]
    public sealed class TargetDummyComponent : MonoBehaviour, ITarget
    {
        private const float TankHalfLength = 1.7f;
        private const float TankHalfWidth = 1.1f;
        private const float GunHeight = 1.8f;
        private const float AimHeight = 1.3f;

        [SerializeField] private SandboxTargetType type;
        [SerializeField] private TargetKind kind;
        [SerializeField] private float centerHeight = 1f;
        [SerializeField] private Transform spinner;
        [Tooltip("Optional turret that keeps looking at the player.")]
        [SerializeField] private Transform turret;

        private ITargetRegistryService _registry;
        private ITargetMovement _movement;
        private IGroundService _ground;
        private HealthService _health;
        private Transform _player;
        private Action _onDestroyed;
        private float _bank;

        public TargetKind Kind => kind;
        public Vector3 Position => transform.position + Vector3.up * centerHeight;
        public Vector3 Velocity => _movement.Velocity;
        public bool IsAlive => _health.IsAlive;
        public bool IsArmed => type == SandboxTargetType.MovingTank || type == SandboxTargetType.MovingPlane;

        public void Begin(SandboxConfig config, Transform player, Action onDestroyed)
        {
            _player = player;
            _onDestroyed = onDestroyed;
            _ground = ServiceLocator.Get<IGroundService>();
            _movement = CreateMovement(config);
            _health = GetComponent<HealthComponent>().Health;
            _health.Died += OnDied;
            _registry = ServiceLocator.Get<ITargetRegistryService>();
            _registry.Add(this);
        }

        private void OnDestroy()
        {
            _registry?.Remove(this);
        }

        private void Update()
        {
            // No time passes while the game is paused, and turn rates cannot be worked out from none.
            if (Time.deltaTime <= 0f)
            {
                return;
            }

            _movement.Tick(Time.deltaTime, _player.position);
            transform.position = kind == TargetKind.Ground
                ? _ground.OnGround(_movement.Position)
                : _movement.Position + Vector3.up * Bob();
            if (_movement.Velocity.sqrMagnitude > 0.01f)
            {
                Face(_movement.Velocity);
            }

            if (spinner != null)
            {
                spinner.Rotate(0f, 0f, 1300f * Time.deltaTime, Space.Self);
            }

            if (turret != null)
            {
                Vector3 toPlayer = turret.parent.InverseTransformDirection(_player.position - turret.position);
                float yaw = Mathf.Atan2(toPlayer.x, toPlayer.z) * Mathf.Rad2Deg;
                turret.localRotation = Quaternion.RotateTowards(
                    turret.localRotation, Quaternion.Euler(0f, yaw, 0f), 45f * Time.deltaTime);
            }
        }

        /// <summary>Balloons drift gently up and down.</summary>
        private float Bob()
        {
            return type == SandboxTargetType.StaticAir ? Mathf.Sin(Time.time * 1.1f + _movement.Position.x) * 0.45f : 0f;
        }

        private void Face(Vector3 velocity)
        {
            Quaternion heading = Quaternion.LookRotation(velocity);
            if (type == SandboxTargetType.MovingPlane)
            {
                float turn = Mathf.DeltaAngle(transform.eulerAngles.y, heading.eulerAngles.y) / Time.deltaTime;
                _bank = Mathf.Lerp(_bank, Mathf.Clamp(-turn * 0.5f, -40f, 40f), Time.deltaTime * 4f);
                transform.rotation = heading * Quaternion.Euler(0f, 0f, _bank);
            }
            else
            {
                float yaw = Mathf.MoveTowardsAngle(
                    transform.eulerAngles.y, heading.eulerAngles.y, 70f * Time.deltaTime);
                Quaternion rest = _ground.Rest(transform.position, yaw, TankHalfLength, TankHalfWidth);
                transform.rotation = Quaternion.Slerp(transform.rotation, rest, 10f * Time.deltaTime);
            }
        }

        private ITargetMovement CreateMovement(SandboxConfig config)
        {
            switch (type)
            {
                case SandboxTargetType.MovingPlane:
                    return new PlaneMovementService(
                        transform.position, transform.eulerAngles.y, config, UnityEngine.Random.value < 0.5f ? 1f : -1f);
                case SandboxTargetType.MovingTank:
                    return new TankMovementService(
                        transform.position, transform.forward, config, ServiceLocator.Get<IRouteService>(),
                        position => TankProbe.IsOccupied(_ground, position, transform), HasClearShot);
                default:
                    return new StaticMovementService(transform.position);
            }
        }

        private bool HasClearShot()
        {
            return TankProbe.HasClearShot(
                transform.position + Vector3.up * GunHeight, _player.position + Vector3.up * AimHeight);
        }

        private void OnDied()
        {
            ServiceLocator.Get<IEffects>().Explosion(Position);
            _onDestroyed();
            Destroy(gameObject);
        }
    }
}
