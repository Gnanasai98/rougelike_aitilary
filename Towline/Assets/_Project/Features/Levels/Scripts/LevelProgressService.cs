using System;

namespace Towline.Levels
{
    /// <summary>What the player has reached and earned, remembered on the device between sessions.</summary>
    public sealed class LevelProgressService
    {
        private const string ReachedKey = "levels.reached";
        private const string GradeKey = "levels.grade.";
        private const string UpgradesKey = "levels.upgrades";

        private readonly Func<string, int> _load;
        private readonly Action<string, int> _save;

        public LevelProgressService(Func<string, int> load, Action<string, int> save)
        {
            _load = load;
            _save = save;
        }

        public event Action Changed;

        public bool IsOpen(int level)
        {
            return level <= _load(ReachedKey);
        }

        public LevelGrade GradeOf(int level)
        {
            return (LevelGrade)_load(GradeKey + level);
        }

        public bool Has(LevelUpgrade upgrade)
        {
            return (_load(UpgradesKey) & Bit(upgrade)) != 0;
        }

        /// <summary>Opens the next level. Returns true when the grade beats every earlier one.</summary>
        public bool ReportWin(int level, LevelGrade grade)
        {
            _save(ReachedKey, Math.Max(_load(ReachedKey), level + 1));
            bool isBest = grade > GradeOf(level);
            if (isBest)
            {
                _save(GradeKey + level, (int)grade);
            }

            Changed?.Invoke();
            return isBest;
        }

        public void Earn(LevelUpgrade upgrade)
        {
            _save(UpgradesKey, _load(UpgradesKey) | Bit(upgrade));
            Changed?.Invoke();
        }

        private static int Bit(LevelUpgrade upgrade)
        {
            return 1 << (int)upgrade;
        }
    }
}
