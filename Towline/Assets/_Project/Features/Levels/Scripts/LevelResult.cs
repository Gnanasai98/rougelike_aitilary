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
    }
}
