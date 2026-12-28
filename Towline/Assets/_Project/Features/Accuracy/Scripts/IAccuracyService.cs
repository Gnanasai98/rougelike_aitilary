namespace Towline.Accuracy
{
    public interface IAccuracyService
    {
        CombatStance Stance { get; }
        CombatStance? ForcedStance { get; }
        float Accuracy { get; }
        float SpreadDegrees { get; }
        float FireRateFactor { get; }
        float TrackingFactor { get; }

        void Tick(float deltaTime, bool isMoving, bool isDeployed);
        void ForceStance(CombatStance? stance);
    }
}
