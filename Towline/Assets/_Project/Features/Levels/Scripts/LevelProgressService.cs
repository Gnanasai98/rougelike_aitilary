using System;

namespace Towline.Levels
{
    /// <summary>What the player has reached and bought, remembered on the device between sessions.</summary>
    public sealed class LevelProgressService
    {
        private const string ReachedKey = "levels.reached";
        private const string GradeKey = "levels.grade.";
        private const string StepsKey = "levels.steps.";
        private const string CelebratedKey = "levels.celebrated";

        private readonly Func<string, int> _load;
        private readonly Action<string, int> _save;

        public LevelProgressService(Func<string, int> load, Action<string, int> save)
        {
            _load = load;
            _save = save;
        }

        public event Action Changed;

        /// <summary>The highest level that may be played, counted from 0. One past the last once all are won.</summary>
        public int Reached => _load(ReachedKey);

        public bool IsOpen(int level)
        {
            return level <= Reached;
        }

        /// <summary>True once for every level that has been opened since, so that the player sees its lock fall.</summary>
        public bool TryCelebrateOpening(int level)
        {
            if (!IsOpen(level) || level <= _load(CelebratedKey))
            {
                return false;
            }

            _save(CelebratedKey, level);
            return true;
        }

        public LevelGrade GradeOf(int level)
        {
            return (LevelGrade)_load(GradeKey + level);
        }

        public bool IsWon(int level)
        {
            return GradeOf(level) != LevelGrade.None;
        }

        public int StepsOf(LevelUpgrade upgrade)
        {
            return _load(StepsKey + (int)upgrade);
        }

        public void AddStep(LevelUpgrade upgrade)
        {
            _save(StepsKey + (int)upgrade, StepsOf(upgrade) + 1);
            Changed?.Invoke();
        }

        /// <summary>Opens the next level. Returns true when the grade beats every earlier one.</summary>
        public bool ReportWin(int level, LevelGrade grade)
        {
            _save(ReachedKey, Math.Max(Reached, level + 1));
            bool isBest = grade > GradeOf(level);
            if (isBest)
            {
                _save(GradeKey + level, (int)grade);
            }

            Changed?.Invoke();
            return isBest;
        }
    }
}
