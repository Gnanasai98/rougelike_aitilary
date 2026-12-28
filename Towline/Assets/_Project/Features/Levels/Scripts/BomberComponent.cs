using System;
using System.Collections.Generic;
using Towline.Combat;
using Towline.Core;
using UnityEngine;

namespace Towline.Levels
{
    /// <summary>The bomber boss: shells bounce off its hull and only hurt it through the open bomb bay.</summary>
    public sealed class BomberComponent : MonoBehaviour, ITarget
    {
        private const float DoorDegreesPerSecond = 220f;
        private const float DoorOpenDegrees = 95f;
        private const float PropellerDegreesPerSecond = 1100f;

        [Tooltip("On the weak spot's own object, so that hits on the hull find no health.")]
        [SerializeField] private HealthComponent health;
        [SerializeField] private Collider hull;
        [SerializeField] private Collider weakSpot;
        [SerializeField] private Transform[] propellers;
        [Tooltip("Left door, right door.")]
        [SerializeField] private Transform[] doors;
        [SerializeField] private GameObject openGlow;
        [SerializeField] private BombComponent bombPrefab;

        private readonly List<BombComponent> _waiting = new List<BombComponent>();
        private BomberConfig _config;
        private BomberMovementService _movement;
        private ITargetRegistryService _registry;
        private Transform _player;
        private Action _onDestroyed;
        private float _bank;

        public TargetKind Kind => TargetKind.Air;
        public Vector3 Position => transform.position;
        public Vector3 Velocity => _movement.Velocity;
        public bool IsAlive => health.Health.IsAlive;
        public bool IsArmed => true;
        public float HealthLeft => health.Health.Fraction;
        public bool IsBayOpen => _movement.IsBayOpen;
        public bool IsFurious => _movement.IsFurious;
        public float SecondsToDrop => _movement.SecondsToDrop;

        public void Begin(BomberConfig config, Transform player, Action onDestroyed)
        {
            _config = config;
            _player = player;
            _onDestroyed = onDestroyed;
            _movement = new BomberMovementService(transform.position, transform.eulerAngles.y, config);
            _movement.TargetLocked += AimBombs;
            _movement.Dropped += ReleaseBombs;
            health.Health.Died += OnDied;
            _registry = ServiceLocator.Get<ITargetRegistryService>();
            _registry.Add(this);
            ShowBay();
        }

        private void OnDestroy()
        {
            _registry?.Remove(this);
            foreach (BombComponent bomb in _waiting)
            {
                if (bomb != null)
                {
                    Destroy(bomb.gameObject);
                }
            }
        }

        private void Update()
        {
            // No time passes while the game is paused, and turn rates cannot be worked out from none.
            if (Time.deltaTime <= 0f)
            {
                return;
            }

            _movement.IsFurious = HealthLeft < _config.furiousBelow;
            _movement.Tick(Time.deltaTime, _player.position);
            transform.position = _movement.Position;
            Quaternion heading = Quaternion.LookRotation(_movement.Velocity);
            float turn = Mathf.DeltaAngle(transform.eulerAngles.y, heading.eulerAngles.y) / Time.deltaTime;
            _bank = Mathf.Lerp(_bank, Mathf.Clamp(-turn * 0.35f, -25f, 25f), Time.deltaTime * 3f);
            transform.rotation = heading * Quaternion.Euler(0f, 0f, _bank);
            foreach (Transform propeller in propellers)
            {
                propeller.Rotate(0f, 0f, PropellerDegreesPerSecond * Time.deltaTime, Space.Self);
            }

            ShowBay();
        }

        private void ShowBay()
        {
            bool open = _movement.IsBayOpen;
            hull.enabled = !open;
            weakSpot.enabled = open;
            openGlow.SetActive(open);
            for (int i = 0; i < doors.Length; i++)
            {
                float angle = open ? (i == 0 ? -DoorOpenDegrees : DoorOpenDegrees) : 0f;
                doors[i].localRotation = Quaternion.RotateTowards(
                    doors[i].localRotation, Quaternion.Euler(0f, 0f, angle), DoorDegreesPerSecond * Time.deltaTime);
            }
        }

        private void AimBombs(Vector3 target, Vector3 direction)
        {
            int bombs = IsFurious ? _config.furiousBombs : _config.bombs;
            for (int i = 0; i < bombs; i++)
            {
                Vector3 spot = target + direction * ((i - (bombs - 1) * 0.5f) * _config.bombSpacing);
                BombComponent bomb = Instantiate(bombPrefab, transform.parent);
                bomb.Aim(_config, spot, transform);
                _waiting.Add(bomb);
            }
        }

        private void ReleaseBombs()
        {
            foreach (BombComponent bomb in _waiting)
            {
                bomb.Release();
            }

            _waiting.Clear();
        }

        private void OnDied()
        {
            IEffects effects = ServiceLocator.Get<IEffects>();
            effects.Explosion(Position);
            effects.Explosion(Position + transform.right * 4f);
            effects.Explosion(Position - transform.right * 4f);
            _onDestroyed();
            Destroy(gameObject);
        }
    }
}
