using UnityEngine;

namespace Towline.Combat
{
    /// <summary>
    /// Decides where a weapon points. The vehicle's cannon picks the nearest target. The artillery follows the player's
    /// direction: on screen the shells travel exactly that way, whether they go along the ground or up to an aircraft.
    /// </summary>
    public sealed class AimingService : IAimingService
    {
        /// <summary>A target this close to the player's line decides how high the shell goes.</summary>
        private const float HeightConeDegrees = 14f;
        /// <summary>The most the aim is bent sideways to meet a target.</summary>
        private const float AssistDegrees = 3f;
        private const float OtherKindPenaltyDegrees = 2f;
        private const float PenaltyDegreesPerMetre = 0.04f;

        private readonly ITargetRegistryService _registry;

        public AimingService(ITargetRegistryService registry)
        {
            _registry = registry;
        }

        public AimResult SolveNearest(AimRequest request)
        {
            AimResult best = FreeAim(request);
            float bestDistance = request.Range;
            foreach (ITarget target in _registry.Targets)
            {
                float distance = Vector3.Distance(target.Position, request.WeaponPosition);
                if (target.IsAlive && target.Kind == request.Preferred && distance < bestDistance
                    && (request.CanSee == null || request.CanSee(target.Position)))
                {
                    bestDistance = distance;
                    best = new AimResult { Target = target, Point = Intercept(request, target) };
                }
            }

            return best;
        }

        public AimResult SolveDirection(AimRequest request)
        {
            // Everything in the plane through the camera and the player's line looks as if it lies on that line.
            Vector3 forward = request.Direction.normalized;
            Vector3 side = Vector3.Cross(forward, request.ViewPosition - request.WeaponPosition).normalized;
            Vector3 towardView = Vector3.Cross(side, forward);

            AimResult best = FreeAim(request);
            float bestScore = float.MaxValue;
            foreach (ITarget target in _registry.Targets)
            {
                Vector3 offset = Intercept(request, target) - request.WeaponPosition;
                float distance = offset.magnitude;
                if (!target.IsAlive || distance > request.Range || Vector3.Dot(offset, forward) <= 0f)
                {
                    continue;
                }

                // Measured as the player sees it: how far the target is beside the line, not above or below it.
                float missDegrees = Mathf.Asin(Mathf.Clamp(Vector3.Dot(offset, side) / distance, -1f, 1f)) * Mathf.Rad2Deg;
                float score = Mathf.Abs(missDegrees) + distance * PenaltyDegreesPerMetre
                    + (target.Kind == request.Preferred ? 0f : OtherKindPenaltyDegrees);
                if (Mathf.Abs(missDegrees) > HeightConeDegrees || score >= bestScore)
                {
                    continue;
                }

                Vector3 onLine = (forward * Vector3.Dot(offset, forward) + towardView * Vector3.Dot(offset, towardView))
                    .normalized;
                float bend = Mathf.Clamp(missDegrees, -AssistDegrees, AssistDegrees) * Mathf.Deg2Rad;
                bestScore = score;
                best = new AimResult
                {
                    Target = target,
                    Point = request.WeaponPosition + (onLine * Mathf.Cos(bend) + side * Mathf.Sin(bend)) * distance
                };
            }

            return best;
        }

        /// <summary>Where to shoot so a projectile meets a target moving in a straight line.</summary>
        public static Vector3 PredictIntercept(
            Vector3 shooter, Vector3 targetPosition, Vector3 targetVelocity, float projectileSpeed)
        {
            Vector3 offset = targetPosition - shooter;
            float a = targetVelocity.sqrMagnitude - projectileSpeed * projectileSpeed;
            float b = 2f * Vector3.Dot(offset, targetVelocity);
            float c = offset.sqrMagnitude;
            float discriminant = b * b - 4f * a * c;

            // A target faster than the shell may be unreachable; aim straight at it.
            if (a >= -0.001f || discriminant < 0f)
            {
                return targetPosition;
            }

            float time = (-b - Mathf.Sqrt(discriminant)) / (2f * a);
            return targetPosition + targetVelocity * Mathf.Max(0f, time);
        }

        private static Vector3 Intercept(AimRequest request, ITarget target)
        {
            return PredictIntercept(request.WeaponPosition, target.Position, target.Velocity, request.ProjectileSpeed);
        }

        private static AimResult FreeAim(AimRequest request)
        {
            return new AimResult { Point = request.WeaponPosition + request.Direction.normalized * request.Range };
        }
    }
}
