using System;
using System.Collections.Generic;

namespace Towline.Levels
{
    /// <summary>
    /// Which screen the game is on, and in which level: Home → Playing ⇄ Paused → Result → Playing or Home. The upgrades
    /// open from Home and Result and lead back into a level.
    /// </summary>
    public sealed class LevelFlowService
    {
        private const int LaterWinShare = 4;

        private readonly LevelConfig[] _levels;
        private readonly LevelRunService _run;
        private readonly LevelStatsService _stats;
        private readonly LevelProgressService _progress;
        private readonly LevelWalletService _wallet;

        public LevelFlowService(LevelConfig[] levels, LevelRunService run, LevelStatsService stats,
            LevelProgressService progress, LevelWalletService wallet)
        {
            _levels = levels;
            _run = run;
            _stats = stats;
            _progress = progress;
            _wallet = wallet;
            _run.Ended += OnEnded;
            Level = Math.Min(progress.Reached, levels.Length - 1);
        }

        public event Action<LevelState> StateChanged;
        /// <summary>Raised with the level about to begin, so that it can be put in place.</summary>
        public event Action<int> LevelStarting;

        public LevelState State { get; private set; } = LevelState.Home;
        public IReadOnlyList<LevelConfig> Levels => _levels;
        public int Level { get; private set; }
        public LevelResult Result { get; private set; }
        public bool HasNext => Level + 1 < _levels.Length && _progress.IsOpen(Level + 1);
        /// <summary>The level to go on with: the next one after a win, otherwise the same again.</summary>
        public int Upcoming => Result.Won && HasNext ? Level + 1 : Level;

        public void Play(int level)
        {
            if (level >= _levels.Length || !_progress.IsOpen(level))
            {
                return;
            }

            Level = level;
            Result = default;
            _wallet.BeginLevel();
            LevelStarting?.Invoke(level);
            _stats.Begin();
            _run.Begin(_levels[level]);
            Enter(LevelState.Playing);
        }

        public void Replay()
        {
            Play(Level);
        }

        public void PlayUpcoming()
        {
            Play(Upcoming);
        }

        public void GoHome()
        {
            _run.Abandon();
            Enter(LevelState.Home);
        }

        public void OpenUpgrades()
        {
            if (State == LevelState.Home || State == LevelState.Result)
            {
                Enter(LevelState.Upgrades);
            }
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

        private void OnEnded(bool won)
        {
            LevelConfig level = _levels[Level];
            LevelGrade grade = won ? _stats.Grade : LevelGrade.None;
            bool firstWin = won && !_progress.IsWon(Level);
            int bonusCoins = !won ? 0 : firstWin ? level.winCoins : level.winCoins / LaterWinShare;
            int bonusDiamonds = firstWin ? level.winDiamonds : 0;
            _wallet.Earn(LevelCurrency.Coin, bonusCoins);
            _wallet.Earn(LevelCurrency.Diamond, bonusDiamonds);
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
                IsNewBest = won && _progress.ReportWin(Level, grade),
                Coins = _wallet.EarnedInLevel(LevelCurrency.Coin),
                Diamonds = _wallet.EarnedInLevel(LevelCurrency.Diamond),
                BonusCoins = bonusCoins,
                BonusDiamonds = bonusDiamonds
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
