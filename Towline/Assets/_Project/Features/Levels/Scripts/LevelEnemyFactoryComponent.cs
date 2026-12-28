using System;
using Towline.Combat;
using UnityEngine;

namespace Towline.Levels
{
    /// <summary>Brings enemies into the level and removes them.</summary>
    public sealed class LevelEnemyFactoryComponent : MonoBehaviour
    {
        [Tooltip("In the order of LevelEnemyKind.")]
        [SerializeField] private LevelEnemyConfig[] enemies;
        [SerializeField] private BomberConfig bomber;
        [SerializeField] private Transform player;

        private Action _onDestroyed;
        private Action<float> _onHit;

        /// <summary>The bomber while there is one.</summary>
        public BomberComponent Boss { get; private set; }

        public void Bind(Action onDestroyed, Action<float> onHit)
        {
            _onDestroyed = onDestroyed;
            _onHit = onHit;
        }

        public void Create(LevelEnemyKind kind, LevelSide side, int number, LevelAreaComponent area)
        {
            LevelEnemyConfig config = enemies[(int)kind];
            float height = kind == LevelEnemyKind.Bomber ? bomber.height : config.movement.airHeight;
            Pose pose = config.airborne ? area.AirEntry(side, number, height) : area.GroundEntry(side, number);
            GameObject enemy = Instantiate(config.prefab, pose.position, pose.rotation, transform);
            if (kind == LevelEnemyKind.Bomber)
            {
                Boss = enemy.GetComponent<BomberComponent>();
                HealthService health = enemy.GetComponentInChildren<HealthComponent>().Health;
                health.Restore(config.health);
                health.Damaged += () => _onHit(0f);
                Boss.Begin(bomber, player, _onDestroyed);
                return;
            }

            enemy.GetComponent<LevelEnemyComponent>().Begin(config, player, _onDestroyed, _onHit);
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
    }
}
