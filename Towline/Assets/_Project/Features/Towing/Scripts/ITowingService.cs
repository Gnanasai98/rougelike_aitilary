using UnityEngine;

namespace Towline.Towing
{
    public interface ITowingService
    {
        Vector3 AxlePosition { get; }
        Vector3 Forward { get; }

        void Follow(Vector3 hitchPosition, Vector3 vehicleForward);
        void Reset(Vector3 hitchPosition, Vector3 vehicleForward);
    }
}
