using System;
using System.Collections.Generic;
using Towline.Combat;
using UnityEngine;

namespace Towline.Levels
{
    /// <summary>Brings enemies into the level, as strong as the level wants them, and removes them.</summary>
    public sealed class LevelEnemyFactoryComponent : MonoBehaviour
    {
        [Tooltip("In the order of LevelEnemyKind.")]
        [SerializeField] private LevelEnemyConfig[] enemies;
        [SerializeField] private BomberConfig bomber;
        [SerializeField] private Transform player;

        private readonly Dictionary<LevelEnemyKind, WeaponConfig> _guns = new Dictionary<LevelEnemyKind, WeaponConfig>();
        private Action<LevelEnemyConfig, Vector3> _onDestroyed;
        private Action<float> _onHit;
        private BomberConfig _bomber;
        private float _healthFactor = 1f;

        /// <summary>The bomber while there is one.</summary>
        public BomberComponent Boss { get; private set; }

        /// <param name="onDestroyed">Called with the kind of the destroyed enemy and where it was.</param>
        /// <param name="onHit">Called with the damage of each hit.</param>
        public void Bind(Action<LevelEnemyConfig, Vector3> onDestroyed, Action<float> onHit)
        {
            _onDestroyed = onDestroyed;
            _onHit = onHit;
        }

        /// <summary>Makes the enemies that arrive from now on as strong as this wave asks for.</summary>
        /// <param name="wave">Starting at 1.</param>
        /// <param name="steps">Upgrade steps the player owns.</param>
        public void Prepare(LevelConfig level, int wave, int steps)
        {
            ForgetGuns();
            _healthFactor = level.HealthInWave(wave, steps);
            float damage = level.DamageInWave(wave, steps);
            foreach (LevelEnemyConfig enemy in enemies)
            {
                WeaponConfig gun = Instantiate(enemy.gun);
                gun.damage *= damage;
                _guns[enemy.kind] = gun;
            }

            _bomber = Instantiate(bomber);
            _bomber.damage *= damage;
        }

        public void Create(LevelEnemyKind kind, LevelSide side, int number, LevelAreaComponent area)
        {
            LevelEnemyConfig config = enemies[(int)kind];
            float height = kind == LevelEnemyKind.Bomber ? bomber.height : config.movement.airHeight;
            Pose pose = config.airborne
                ? area.AirEntry(side, number, height, player.position)
                : area.GroundEntry(side, number, player.position);
            GameObject enemy = Instantiate(config.prefab, pose.position, pose.rotation, transform);
            float health = config.health * _healthFactor;
            void Destroyed() => _onDestroyed(config, enemy.transform.position);
            if (kind == LevelEnemyKind.Bomber)
            {
                Boss = enemy.GetComponent<BomberComponent>();
                HealthService weakSpot = enemy.GetComponentInChildren<HealthComponent>().Health;
                weakSpot.Restore(health);
                weakSpot.Damaged += () => _onHit(0f);
                Boss.Begin(_bomber, player, Destroyed);
                return;
            }

            enemy.GetComponent<LevelEnemyComponent>().Begin(config, health, _guns[kind], player, Destroyed, _onHit);
        }

        /// <summary>Removes everyone, including bombs in the air, without counting them as kills.</summary>
        public void DestroyAll()
        {
            Boss = null;
            foreach (Transform child in transform)
            {
                Destroy(child.gameObject);
            }
        }

        private void OnDestroy()
        {
            ForgetGuns();
        }

        private void ForgetGuns()
        {
            foreach (WeaponConfig gun in _guns.Values)
            {
                Destroy(gun);
            }

            _guns.Clear();
            Destroy(_bomber);
        }
    }
}
