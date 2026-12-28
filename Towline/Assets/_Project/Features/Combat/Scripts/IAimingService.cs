namespace Towline.Combat
{
    public interface IAimingService
    {
        /// <summary>Aims at the nearest target of the preferred kind.</summary>
        AimResult SolveNearest(AimRequest request);

        /// <summary>Aims the way the player points, and works out only how high to shoot.</summary>
        AimResult SolveDirection(AimRequest request);
    }
}
