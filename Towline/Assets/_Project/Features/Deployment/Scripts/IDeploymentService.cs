using System;

namespace Towline.Deployment
{
    public interface IDeploymentService
    {
        event Action<DeploymentState> StateChanged;

        DeployMode Mode { get; set; }
        DeploymentState State { get; }
        float Progress { get; }
        bool LocksMovement { get; }

        void Plant();
        void ReportInput(float moveAmount, bool deployHeld);
        void Tick(float deltaTime, float vehicleSpeed);
        void Reset();
    }
}
