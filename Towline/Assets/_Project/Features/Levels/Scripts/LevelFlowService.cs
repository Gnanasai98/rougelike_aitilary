using System;
using System.Collections.Generic;
using System.Linq;

namespace Towline.Levels
{
    /// <summary>Which screen the game is on, and in which level: Home → Playing ⇄ Paused → Result → Playing or Home.</summary>
    public sealed class LevelFlowService
    {
        private readonly LevelConfig[] _levels;
        private readonly LevelRunService _run;
        private readonly LevelStatsService _stats;
        private readonly LevelProgressService _progress;

        public LevelFlowService(
            LevelConfig[] levels, LevelRunService run, LevelStatsService stats, LevelProgressService progress)
        {
            _levels = levels;
            _run = run;
            _stats = stats;
            _progress = progress;
            _run.Ended += OnEnded;
        }

        public event Action<LevelState> StateChanged;
        /// <summary>Raised with the level about to begin, so that it can be put in place.</summary>
        public event Action<int> LevelStarting;

        public LevelState State { get; private set; } = LevelState.Home;
        public IReadOnlyList<LevelConfig> Levels => _levels;
        public int Level { get; private set; }
        public LevelResult Result { get; private set; }
        /// <summary>What can be picked on the results screen. Empty once everything of this level is owned.</summary>
        public IReadOnlyList<LevelUpgrade> Rewards { get; private set; } = Array.Empty<LevelUpgrade>();
        public bool HasNext => Level + 1 < _levels.Length && _progress.IsOpen(Level + 1);

        public void Play(int level)
        {
            if (level >= _levels.Length || !_progress.IsOpen(level))
            {
                return;
            }

            Level = level;
            LevelStarting?.Invoke(level);
            _stats.Begin();
            _run.Begin(_levels[level]);
            Enter(LevelState.Playing);
        }

        public void Replay()
        {
            Play(Level);
        }

        public void PlayNext()
        {
            Play(Level + 1);
        }

        public void GoHome()
        {
            _run.Abandon();
            Enter(LevelState.Home);
        }

        public void Pause()
        {
            if (State == LevelState.Playing)
            {
                Enter(LevelState.Paused);
            }
        }

        public void Resume()
        {
            if (State == LevelState.Paused)
            {
                Enter(LevelState.Playing);
            }
        }

        public void Choose(LevelUpgrade upgrade)
        {
            if (Rewards.Contains(upgrade))
            {
                Rewards = Array.Empty<LevelUpgrade>();
                _progress.Earn(upgrade);
            }
        }

        private void OnEnded(bool won)
        {
            LevelGrade grade = won ? _stats.Grade : LevelGrade.None;
            Rewards = won
                ? _levels[Level].rewards.Where(upgrade => !_progress.Has(upgrade)).ToArray()
                : Array.Empty<LevelUpgrade>();
            Result = new LevelResult
            {
                Level = Level,
                Won = won,
                Kills = _run.Kills,
                WavesCleared = _run.WavesCleared,
                WaveCount = _run.WaveCount,
                SecondsPlayed = _run.SecondsPlayed,
                SecondsDeployed = _stats.SecondsDeployed,
                SecondsMoving = _stats.SecondsMoving,
                HitRate = _stats.HitRate,
                Grade = grade,
                IsNewBest = won && _progress.ReportWin(Level, grade)
            };
            Enter(LevelState.Result);
        }

        private void Enter(LevelState state)
        {
            State = state;
            StateChanged?.Invoke(state);
        }
    }
}
