using System;
using Towline.Accuracy;

namespace Towline.Levels
{
    /// <summary>Counts what the results screen shows: time in each stance, and how many artillery shells hit.</summary>
    public sealed class LevelStatsService
    {
        // Hit rates needed for D, C, B, A and S. A finished level is never worse than D.
        private static readonly float[] Needed = { 0f, 0.15f, 0.27f, 0.39f, 0.5f };

        private int _shots;
        private int _hits;

        public float SecondsDeployed { get; private set; }
        public float SecondsMoving { get; private set; }
        public float HitRate => _shots == 0 ? 0f : Math.Min(1f, (float)_hits / _shots);

        public LevelGrade Grade
        {
            get
            {
                int grade = (int)LevelGrade.D;
                while (grade < Needed.Length && HitRate >= Needed[grade])
                {
                    grade++;
                }

                return (LevelGrade)grade;
            }
        }

        public void Begin()
        {
            _shots = 0;
            _hits = 0;
            SecondsDeployed = 0f;
            SecondsMoving = 0f;
        }

        public void Tick(float deltaTime, CombatStance stance)
        {
            if (stance == CombatStance.Deployed)
            {
                SecondsDeployed += deltaTime;
            }
            else if (stance == CombatStance.Moving)
            {
                SecondsMoving += deltaTime;
            }
        }

        public void ReportShot()
        {
            _shots++;
        }

        public void ReportHit()
        {
            _hits++;
        }
    }
}
