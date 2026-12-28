namespace Towline.Levels
{
    public enum LevelEnemyKind
    {
        SlowPlane,
        Fighter,
        Strafer,
        Tank,
        /// <summary>Halts at a distance and shells the player from there.</summary>
        GunTank,
        /// <summary>Thick armour, never halts before it is right on top of the player.</summary>
        HeavyTank,
        ScoutCar,
        Bomber
    }
}
