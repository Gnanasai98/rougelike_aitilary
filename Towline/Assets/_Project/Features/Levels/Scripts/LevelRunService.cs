using System;
using System.Collections.Generic;

namespace Towline.Levels
{
    /// <summary>
    /// Runs the waves of one level. A wave is over when all of its enemies are destroyed; the level is won after the last.
    /// </summary>
    public sealed class LevelRunService
    {
        private const float LastBreath = 2.2f;

        private readonly List<Arrival> _arrivals = new List<Arrival>();
        private LevelConfig _level;
        private float _untilNext;
        private int _alive;
        private bool _inWave;

        /// <summary>Raised with the number of the wave, starting at 1.</summary>
        public event Action<int> WaveStarted;
        /// <summary>Raised with the number of the wave once its last enemy is destroyed.</summary>
        public event Action<int> WaveCleared;
        /// <summary>Raised for every enemy that arrives, with its number within its group.</summary>
        public event Action<LevelEnemyKind, LevelSide, int> EnemyArrived;
        /// <summary>Raised with true when every wave was beaten.</summary>
        public event Action<bool> Ended;

        public bool IsRunning { get; private set; }
        public LevelConfig Level => _level;
        public int Wave { get; private set; }
        public int WaveCount => _level.waves.Length;
        public int WavesCleared { get; private set; }
        public int Kills { get; private set; }
        public int EnemiesLeft => _alive + _arrivals.Count;
        public float SecondsPlayed { get; private set; }

        public void Begin(LevelConfig level)
        {
            _level = level;
            _arrivals.Clear();
            _untilNext = level.secondsBeforeFirstWave;
            _alive = 0;
            _inWave = false;
            Wave = 0;
            WavesCleared = 0;
            Kills = 0;
            SecondsPlayed = 0f;
            IsRunning = true;
        }

        public void Tick(float deltaTime)
        {
            if (!IsRunning)
            {
                return;
            }

            SecondsPlayed += deltaTime;
            if (_inWave)
            {
                BringArrivals(deltaTime);
                return;
            }

            _untilNext -= deltaTime;
            if (_untilNext > 0f)
            {
                return;
            }

            if (Wave == WaveCount)
            {
                End(true);
                return;
            }

            StartWave();
        }

        public void ReportKill()
        {
            if (!IsRunning)
            {
                return;
            }

            Kills++;
            _alive--;
            if (_inWave && EnemiesLeft == 0)
            {
                _inWave = false;
                WavesCleared++;
                _untilNext = Wave == WaveCount ? LastBreath : _level.secondsBetweenWaves;
                WaveCleared?.Invoke(Wave);
            }
        }

        public void ReportUnitLost()
        {
            if (IsRunning)
            {
                End(false);
            }
        }

        public void Abandon()
        {
            IsRunning = false;
        }

        private void StartWave()
        {
            _inWave = true;
            foreach (LevelSpawnConfig group in _level.waves[Wave].spawns)
            {
                for (int i = 0; i < group.count; i++)
                {
                    _arrivals.Add(new Arrival
                    {
                        Kind = group.kind, Side = group.side, Number = i, Seconds = group.delay + group.spacing * i
                    });
                }
            }

            Wave++;
            WaveStarted?.Invoke(Wave);
        }

        private void BringArrivals(float deltaTime)
        {
            for (int i = _arrivals.Count - 1; i >= 0; i--)
            {
                Arrival arrival = _arrivals[i];
                arrival.Seconds -= deltaTime;
                _arrivals[i] = arrival;
                if (arrival.Seconds <= 0f)
                {
                    _arrivals.RemoveAt(i);
                    _alive++;
                    EnemyArrived?.Invoke(arrival.Kind, arrival.Side, arrival.Number);
                }
            }
        }

        private void End(bool won)
        {
            IsRunning = false;
            Ended?.Invoke(won);
        }

        private struct Arrival
        {
            public LevelEnemyKind Kind;
            public LevelSide Side;
            public int Number;
            public float Seconds;
        }
    }
}
