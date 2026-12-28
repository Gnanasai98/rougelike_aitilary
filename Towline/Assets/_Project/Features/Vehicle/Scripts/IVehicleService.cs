using UnityEngine;

namespace Towline.Vehicle
{
    public interface IVehicleService
    {
        float Speed { get; }
        float Heading { get; }
        bool IsMoving { get; }
        bool MovementLocked { get; set; }

        void Tick(float deltaTime, Vector3 desiredDirection);
        void ReportActualSpeed(float actualSpeed);
        void Reset(float heading);
    }
}
