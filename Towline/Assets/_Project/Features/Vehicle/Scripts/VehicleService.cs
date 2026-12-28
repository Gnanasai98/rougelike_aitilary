using UnityEngine;

namespace Towline.Vehicle
{
    /// <summary>Steers toward the requested world direction like a tracked vehicle: it has to roll to turn quickly.</summary>
    public sealed class VehicleService : IVehicleService
    {
        private const float DeadZone = 0.1f;
        private const float TurningSpeedShare = 0.35f;
        private const float CrawlTurnShare = 0.4f;

        private readonly VehicleConfig _config;

        public VehicleService(VehicleConfig config)
        {
            _config = config;
        }

        public float Speed { get; private set; }
        public float Heading { get; private set; }
        public bool IsMoving => Speed > _config.movingThreshold;
        public bool MovementLocked { get; set; }

        public void Tick(float deltaTime, Vector3 desiredDirection)
        {
            desiredDirection.y = 0f;
            float throttle = MovementLocked ? 0f : Mathf.Clamp01(desiredDirection.magnitude);
            float targetSpeed = 0f;

            if (throttle > DeadZone)
            {
                float desiredHeading = Mathf.Atan2(desiredDirection.x, desiredDirection.z) * Mathf.Rad2Deg;
                float offset = Mathf.Abs(Mathf.DeltaAngle(Heading, desiredHeading));
                float alignment = Mathf.Lerp(1f, TurningSpeedShare, offset / 90f);
                targetSpeed = _config.maxSpeed * throttle * alignment;

                float turnShare = Mathf.Lerp(CrawlTurnShare, 1f, Speed / (_config.maxSpeed * TurningSpeedShare));
                Heading = Mathf.MoveTowardsAngle(
                    Heading, desiredHeading, _config.turnDegreesPerSecond * turnShare * deltaTime);
            }

            float rate = targetSpeed > Speed ? _config.acceleration : _config.braking;
            Speed = Mathf.MoveTowards(Speed, targetSpeed, rate * deltaTime);
        }

        /// <summary>Stops the service believing it is at full speed while an obstacle holds the vehicle still.</summary>
        public void ReportActualSpeed(float actualSpeed)
        {
            Speed = Mathf.Min(Speed, actualSpeed + 1f);
        }

        public void Reset(float heading)
        {
            Speed = 0f;
            Heading = heading;
        }
    }
}
