using System;
using Towline.Sandbox;
using UnityEngine;

namespace Towline.Flow
{
    /// <summary>The timer, waves and score of one round.</summary>
    public sealed class RoundService
    {
        private readonly RoundConfig _config;

        public RoundService(RoundConfig config)
        {
            _config = config;
            Begin();
            IsRunning = false;
        }

        /// <summary>Raised with the number of each new wave, starting at 2.</summary>
        public event Action<int> WaveStarted;
        /// <summary>Raised with the points just earned.</summary>
        public event Action<int> Scored;
        public event Action<RoundOutcome> Ended;

        public bool IsRunning { get; private set; }
        public float SecondsLeft { get; private set; }
        public float SecondsPlayed => _config.roundSeconds - SecondsLeft;
        public int Score { get; private set; }
        public int Kills { get; private set; }
        public int Wave { get; private set; }

        public void Begin()
        {
            SecondsLeft = _config.roundSeconds;
            Score = 0;
            Kills = 0;
            Wave = 1;
            IsRunning = true;
        }

        public void Tick(float deltaTime)
        {
            if (!IsRunning)
            {
                return;
            }

            SecondsLeft = Mathf.Max(0f, SecondsLeft - deltaTime);
            if (SecondsLeft <= 0f)
            {
                Score += _config.extractionPoints;
                End(RoundOutcome.Extracted);
                return;
            }

            if (SecondsPlayed >= Wave * _config.secondsPerWave)
            {
                Wave++;
                WaveStarted?.Invoke(Wave);
            }
        }

        public void ReportKill(SandboxTargetType type)
        {
            if (IsRunning)
            {
                int points = _config.PointsFor(type);
                Kills++;
                Score += points;
                Scored?.Invoke(points);
            }
        }

        public void ReportUnitLost()
        {
            if (IsRunning)
            {
                End(RoundOutcome.Destroyed);
            }
        }

        public void Abandon()
        {
            IsRunning = false;
        }

        private void End(RoundOutcome outcome)
        {
            IsRunning = false;
            Ended?.Invoke(outcome);
        }
    }
}
