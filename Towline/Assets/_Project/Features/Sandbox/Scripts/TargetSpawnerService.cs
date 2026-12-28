using System;
using System.Collections.Generic;
using UnityEngine;

namespace Towline.Sandbox
{
    /// <summary>Chooses what to spawn, where and when; destroyed targets come back after a short delay.</summary>
    public sealed class TargetSpawnerService
    {
        private const int PlacementAttempts = 30;

        private readonly ITargetFactory _factory;
        private readonly SandboxConfig _config;
        private readonly Func<float> _random01;
        private readonly List<PendingRespawn> _pending = new List<PendingRespawn>();
        private int _generation;

        public TargetSpawnerService(ITargetFactory factory, SandboxConfig config, Func<float> random01)
        {
            _factory = factory;
            _config = config;
            _random01 = random01;
        }

        /// <summary>Raised when the player destroys a target.</summary>
        public event Action<SandboxTargetType> Destroyed;

        public int AliveCount { get; private set; }
        public int DestroyedCount { get; private set; }

        public void SpawnDefaults(Vector3 center)
        {
            SpawnMany(SandboxTargetType.StaticGround, _config.staticGround, center);
            SpawnMany(SandboxTargetType.MovingTank, _config.movingTanks, center);
            SpawnMany(SandboxTargetType.StaticAir, _config.staticAir, center);
            SpawnMany(SandboxTargetType.MovingPlane, _config.movingPlanes, center);
        }

        public bool Spawn(SandboxTargetType type, Vector3 center)
        {
            if (AliveCount + _pending.Count >= _config.maximumTargets)
            {
                return false;
            }

            Create(type, center);
            return true;
        }

        public void Tick(float deltaTime, Vector3 center)
        {
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                PendingRespawn item = _pending[i];
                item.Seconds -= deltaTime;
                _pending[i] = item;
                if (item.Seconds <= 0f)
                {
                    _pending.RemoveAt(i);
                    Create(item.Type, center);
                }
            }
        }

        public void Restart(Vector3 center)
        {
            Clear();
            SpawnDefaults(center);
        }

        /// <summary>Removes every target without counting them as kills.</summary>
        public void Clear()
        {
            _generation++;
            _pending.Clear();
            _factory.DestroyAll();
            AliveCount = 0;
            DestroyedCount = 0;
        }

        private void SpawnMany(SandboxTargetType type, int count, Vector3 center)
        {
            for (int i = 0; i < count; i++)
            {
                Create(type, center);
            }
        }

        private void Create(SandboxTargetType type, Vector3 center)
        {
            int generation = _generation;
            AliveCount++;
            _factory.Create(type, ChoosePosition(type, center), () => OnDestroyed(type, generation));
        }

        private void OnDestroyed(SandboxTargetType type, int generation)
        {
            if (generation != _generation)
            {
                return;
            }

            AliveCount--;
            DestroyedCount++;
            Destroyed?.Invoke(type);
            _pending.Add(new PendingRespawn { Type = type, Seconds = _config.respawnSeconds });
        }

        private Vector3 ChoosePosition(SandboxTargetType type, Vector3 center)
        {
            bool airborne = type == SandboxTargetType.StaticAir || type == SandboxTargetType.MovingPlane;
            Vector3 position = center;
            for (int i = 0; i < PlacementAttempts; i++)
            {
                float angle = _random01() * Mathf.PI * 2f;
                float radius = Mathf.Lerp(_config.minimumSpawnRadius, _config.maximumSpawnRadius, _random01());
                position = center + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * radius;
                bool inside = Mathf.Abs(position.x) <= _config.arenaHalfSize
                    && Mathf.Abs(position.z) <= _config.arenaHalfSize;
                position.x = Mathf.Clamp(position.x, -_config.arenaHalfSize, _config.arenaHalfSize);
                position.z = Mathf.Clamp(position.z, -_config.arenaHalfSize, _config.arenaHalfSize);
                position.y = airborne ? _config.airHeight : 0f;
                if (inside && _factory.IsFree(type, position))
                {
                    break;
                }
            }

            return position;
        }

        private struct PendingRespawn
        {
            public SandboxTargetType Type;
            public float Seconds;
        }
    }
}
