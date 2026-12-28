using UnityEngine;

namespace Towline.Suspension
{
    /// <summary>Turns movement, bumps and recoil into body lean, pitch and bounce.</summary>
    public sealed class SuspensionService
    {
        private const float FullTurnRate = 90f;
        private const float FullLeanSpeed = 6f;
        private const float FullAcceleration = 12f;

        private readonly SuspensionConfig _config;
        private readonly SpringService _roll;
        private readonly SpringService _pitch;
        private readonly SpringService _heave;

        public SuspensionService(SuspensionConfig config)
        {
            _config = config;
            _roll = new SpringService(config.bouncesPerSecond, config.damping);
            _pitch = new SpringService(config.bouncesPerSecond, config.damping);
            _heave = new SpringService(config.bouncesPerSecond * 1.3f, config.damping);
        }

        /// <summary>Unity Z angle: negative lowers the right side.</summary>
        public float Roll => _roll.Value;

        /// <summary>Unity X angle: negative lifts the nose.</summary>
        public float Pitch => _pitch.Value;

        public float Heave => _heave.Value;

        public void Tick(float deltaTime, SuspensionMotion motion)
        {
            float turn = Mathf.Clamp(motion.TurnRate / FullTurnRate, -1f, 1f);
            float pace = Mathf.Clamp01(Mathf.Abs(motion.Speed) / FullLeanSpeed);
            float push = Mathf.Clamp(motion.Acceleration / FullAcceleration, -1f, 1f);

            _roll.Tick(deltaTime, -turn * pace * _config.turnLean + motion.GroundRoll);
            _pitch.Tick(deltaTime, -push * _config.accelerationPitch + motion.GroundPitch);
            _heave.Tick(deltaTime, motion.GroundHeight);
        }

        /// <summary>Rocks the body away from a shot fired in the given direction, relative to the body.</summary>
        public void Recoil(Vector3 localDirection, float strength)
        {
            float kick = strength * strength * _config.recoilRock;
            _pitch.Kick(-localDirection.z * kick);
            _roll.Kick(localDirection.x * kick);
            _heave.Kick(-Mathf.Max(0f, localDirection.y) * kick * 0.02f);
        }

        public void Drop(float speed)
        {
            _heave.Kick(-speed);
        }

        public void Reset()
        {
            _roll.Reset();
            _pitch.Reset();
            _heave.Reset();
        }
    }
}
