using UnityEngine;

namespace Towline.Towing
{
    /// <summary>Drags the trailer axle behind the hitch at a fixed distance, as a real drawbar does.</summary>
    public sealed class TowingService : ITowingService
    {
        private readonly TowingConfig _config;

        public TowingService(TowingConfig config)
        {
            _config = config;
        }

        public Vector3 AxlePosition { get; private set; }
        public Vector3 Forward { get; private set; } = Vector3.forward;

        public void Follow(Vector3 hitchPosition, Vector3 vehicleForward)
        {
            float vehicleHeading = HeadingOf(vehicleForward);
            Vector3 toHitch = hitchPosition - AxlePosition;
            toHitch.y = 0f;
            float trailerHeading = toHitch.sqrMagnitude > 0.0001f ? HeadingOf(toHitch) : vehicleHeading;

            float angle = Mathf.Clamp(
                Mathf.DeltaAngle(vehicleHeading, trailerHeading), -_config.maxHitchAngle, _config.maxHitchAngle);
            float radians = (vehicleHeading + angle) * Mathf.Deg2Rad;

            Forward = new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians));
            AxlePosition = hitchPosition - Forward * _config.drawbarLength;
        }

        public void Reset(Vector3 hitchPosition, Vector3 vehicleForward)
        {
            AxlePosition = hitchPosition - vehicleForward.normalized * _config.drawbarLength;
            Follow(hitchPosition, vehicleForward);
        }

        private static float HeadingOf(Vector3 direction)
        {
            return Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        }
    }
}
