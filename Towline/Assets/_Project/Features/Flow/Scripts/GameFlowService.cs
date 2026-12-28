using System;

namespace Towline.Flow
{
    /// <summary>Which screen the game is on: Splash → Home → Playing ⇄ Paused → Result → Playing or Home.</summary>
    public sealed class GameFlowService
    {
        private readonly RoundService _round;
        private readonly Func<int> _loadBest;
        private readonly Action<int> _saveBest;

        public GameFlowService(RoundService round, Func<int> loadBest, Action<int> saveBest)
        {
            _round = round;
            _loadBest = loadBest;
            _saveBest = saveBest;
            _round.Ended += OnRoundEnded;
        }

        /// <summary>Raised with the new state.</summary>
        public event Action<GameState> StateChanged;
        /// <summary>Raised just before a new round, so the unit and enemies can be put in place.</summary>
        public event Action RoundStarting;

        public GameState State { get; private set; } = GameState.Splash;
        public RoundResult Result { get; private set; }
        public int BestScore => _loadBest();

        public void GoHome()
        {
            _round.Abandon();
            Enter(GameState.Home);
        }

        public void Play()
        {
            RoundStarting?.Invoke();
            _round.Begin();
            Enter(GameState.Playing);
        }

        public void Pause()
        {
            if (State == GameState.Playing)
            {
                Enter(GameState.Paused);
            }
        }

        public void Resume()
        {
            if (State == GameState.Paused)
            {
                Enter(GameState.Playing);
            }
        }

        private void OnRoundEnded(RoundOutcome outcome)
        {
            int best = _loadBest();
            bool isNewBest = _round.Score > best;
            if (isNewBest)
            {
                best = _round.Score;
                _saveBest(best);
            }

            Result = new RoundResult
            {
                Outcome = outcome,
                Score = _round.Score,
                Kills = _round.Kills,
                SecondsSurvived = _round.SecondsPlayed,
                BestScore = best,
                IsNewBest = isNewBest
            };
            Enter(GameState.Result);
        }

        private void Enter(GameState state)
        {
            State = state;
            StateChanged?.Invoke(state);
        }
    }
}
