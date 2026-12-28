using System;
using Towline.Combat;
using Towline.Core;
using Towline.Sandbox;
using UnityEngine;

namespace Towline.Levels
{
    /// <summary>
    /// Added to every ordinary enemy of a level. Gives the player time to see it before its gun may fire, and reports
    /// the artillery's hits on it.
    /// </summary>
    [RequireComponent(typeof(HealthComponent))]
    public sealed class LevelEnemyComponent : MonoBehaviour
    {
        private const float RamDamageToPlayer = 8f;
        private const float RamDamageToEnemy = 90f;
        private const float RamSeconds = 0.25f;

        private LevelEnemyConfig _config;
        private EnemyGunComponent _gun;
        private HealthService _health;
        private Transform _player;
        private Camera _camera;
        private Action<float> _onHit;
        private HealthComponent _playerUnit;
        private BoxCollider _hull;
        private WeaponConfig _weapon;
        private float _startHealth;
        private float _healthLeft;
        private float _untilRam;

        public LevelEnemyKind Kind => _config.kind;
        public float SecondsInView { get; private set; }
        public bool IsDangerous => _gun.enabled;

        /// <param name="health">Its armour in this level.</param>
        /// <param name="gun">Its gun, as strong as this level wants it.</param>
        /// <param name="onHit">Called with the damage of each hit.</param>
        public void Begin(LevelEnemyConfig config, float health, WeaponConfig gun, Transform player,
            Action onDestroyed, Action<float> onHit)
        {
            _config = config;
            _weapon = gun;
            _startHealth = health;
            _player = player;
            _onHit = onHit;
            _playerUnit = player.GetComponentInParent<HealthComponent>();
            _hull = GetComponent<BoxCollider>();
            _camera = Camera.main;
            _gun = GetComponent<EnemyGunComponent>();
            _gun.enabled = false;
            _health = GetComponent<HealthComponent>().Health;
            _health.Restore(health);
            _healthLeft = health;
            _health.Damaged += OnDamaged;
            GetComponent<TargetDummyComponent>().Begin(config.movement, player, onDestroyed);
        }

        private void Update()
        {
            if (!_config.airborne)
            {
                Ram();
            }

            if (_gun.enabled || !_camera.Sees(transform.position))
            {
                return;
            }

            SecondsInView += Time.deltaTime;
            if (SecondsInView >= _config.warningSeconds)
            {
                _gun.Begin(_config.movement, _weapon, _player);
                _gun.enabled = true;
            }
        }

        /// <summary>
        /// Shells start beyond an enemy that touches the player's unit, so neither could hurt the other any more.
        /// Pushing against each other hurts both instead.
        /// </summary>
        private void Ram()
        {
            _untilRam -= Time.deltaTime;
            if (_untilRam > 0f)
            {
                return;
            }

            _untilRam = RamSeconds;
            Vector3 halfSize = Vector3.Scale(_hull.size, transform.lossyScale) * 0.5f;
            bool touches = Physics.CheckBox(transform.TransformPoint(_hull.center), halfSize, transform.rotation,
                1 << Layers.Player, QueryTriggerInteraction.Ignore);
            if (touches)
            {
                _playerUnit.ApplyDamage(RamDamageToPlayer * RamSeconds);
                _health.ApplyDamage(RamDamageToEnemy * RamSeconds);
            }
        }

        private void OnDamaged()
        {
            float left = _health.Fraction * _startHealth;
            _onHit(_healthLeft - left);
            _healthLeft = left;
        }
    }
}
