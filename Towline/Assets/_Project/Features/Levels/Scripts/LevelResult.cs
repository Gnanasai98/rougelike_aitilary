namespace Towline.Levels
{
    public struct LevelResult
    {
        public int Level;
        public bool Won;
        public int Kills;
        public int WavesCleared;
        public int WaveCount;
        public float SecondsPlayed;
        public float SecondsDeployed;
        public float SecondsMoving;
        public float HitRate;
        public LevelGrade Grade;
        public bool IsNewBest;
        /// <summary>Everything earned in this attempt, with the bonus for winning.</summary>
        public int Coins;
        public int Diamonds;
        /// <summary>The part of it that is the bonus for winning.</summary>
        public int BonusCoins;
        public int BonusDiamonds;
    }
}
