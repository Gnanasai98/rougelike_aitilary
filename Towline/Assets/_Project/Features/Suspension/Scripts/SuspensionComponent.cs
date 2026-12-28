using System;
using UnityEngine;

namespace Towline.Suspension
{
    /// <summary>
    /// Watches how its unit moves, then rolls the wheels over bumps and leans the body above them.
    /// Works for anything on wheels or tracks, however it is driven. Runs before the turrets aim.
    /// </summary>
    [DefaultExecutionOrder(10)]
    public sealed class SuspensionComponent : MonoBehaviour
    {
        private const float TeleportDistance = 3f;
        private const float FullBumpSpeed = 3f;

        [SerializeField] private SuspensionConfig config;
        [Tooltip("Everything that leans. Its pivot is the centre of the lean.")]
        [SerializeField] private Transform chassis;
        [SerializeField] private Transform[] wheels;
        [SerializeField] private float wheelRadius = 0.42f;
        [SerializeField] private ParticleSystem[] dust;

        private SuspensionService _suspension;
        private Func<float> _wheelLift = () => 0f;
        private Vector3 _chassisRest;
        private Wheel[] _wheels;
        private Vector3 _lastPosition;
        private float _lastHeading;
        private float _speed;
        private float _turnRate;
        private float _roughness;

        /// <param name="wheelLift">From 0 (on the ground) to 1 (fully lifted).</param>
        public void BindWheelLift(Func<float> wheelLift)
        {
            _wheelLift = wheelLift;
        }

        public void Recoil(Vector3 worldDirection, float strength)
        {
            _suspension.Recoil(transform.InverseTransformDirection(worldDirection), strength);
        }

        public void Drop(float speed)
        {
            _suspension.Drop(speed);
        }

        private void Awake()
        {
            _suspension = new SuspensionService(config);
            _chassisRest = chassis.localPosition;
            _wheels = new Wheel[wheels.Length];
            for (int i = 0; i < wheels.Length; i++)
            {
                _wheels[i].Rest = transform.InverseTransformPoint(wheels[i].position);
            }

            Remember();
        }

        private void OnEnable()
        {
            if (_wheels != null)
            {
                Remember();
            }
        }

        private void LateUpdate()
        {
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
            {
                return;
            }

            Vector3 moved = transform.position - _lastPosition;
            if (moved.magnitude > TeleportDistance)
            {
                _suspension.Reset();
                _speed = 0f;
                _turnRate = 0f;
                Remember();
                return;
            }

            float blend = 1f - Mathf.Exp(-12f * deltaTime);
            float previousSpeed = _speed;
            _speed = Mathf.Lerp(_speed, Vector3.Dot(moved, transform.forward) / deltaTime, blend);
            float turned = Mathf.DeltaAngle(_lastHeading, transform.eulerAngles.y) / deltaTime;
            _turnRate = Mathf.Lerp(_turnRate, turned, blend);
            _roughness = Mathf.MoveTowards(
                _roughness, Mathf.Clamp01(Mathf.Abs(_speed) / FullBumpSpeed), deltaTime * 4f);

            SuspensionMotion motion = RollWheels();
            motion.Speed = _speed;
            motion.TurnRate = _turnRate;
            motion.Acceleration = (_speed - previousSpeed) / deltaTime;
            _suspension.Tick(deltaTime, motion);

            float shake = Mathf.Sin(Time.time * 47f) * config.engineShake;
            chassis.localPosition = _chassisRest + Vector3.up * (_suspension.Heave + shake);
            chassis.localRotation = Quaternion.Euler(_suspension.Pitch, 0f, _suspension.Roll);
            EmitDust();

            _lastPosition = transform.position;
            _lastHeading = transform.eulerAngles.y;
        }

        /// <summary>Places every wheel and reports how the bumps under them tilt and raise the body.</summary>
        private SuspensionMotion RollWheels()
        {
            SuspensionMotion motion = default;
            float lift = _wheelLift() * config.wheelLift;
            for (int i = 0; i < _wheels.Length; i++)
            {
                Vector3 rest = _wheels[i].Rest;
                Vector3 contact = transform.TransformPoint(rest);
                float distance = Vector3.Dot(contact - _wheels[i].LastContact, transform.forward);
                _wheels[i].LastContact = contact;
                _wheels[i].Angle = Mathf.Repeat(_wheels[i].Angle + distance / wheelRadius * Mathf.Rad2Deg, 360f);

                float bump = GroundBumps.HeightAt(contact) * config.bumpHeight * _roughness;
                wheels[i].SetPositionAndRotation(
                    contact + Vector3.up * (bump + lift),
                    transform.rotation * Quaternion.Euler(_wheels[i].Angle, 0f, 0f));

                float share = bump / _wheels.Length;
                motion.GroundHeight += share;
                motion.GroundRoll += share / Mathf.Max(0.3f, Mathf.Abs(rest.x)) * Mathf.Sign(rest.x) * Mathf.Rad2Deg;
                motion.GroundPitch -= share / 1.4f * Mathf.Sign(rest.z) * Mathf.Rad2Deg;
            }

            return motion;
        }

        private void EmitDust()
        {
            foreach (ParticleSystem system in dust)
            {
                ParticleSystem.EmissionModule emission = system.emission;
                float speed = Mathf.Abs(_speed);
                emission.rateOverTime = speed > 0.5f ? speed * config.dustPerMetre : 0f;
            }
        }

        private void Remember()
        {
            _lastPosition = transform.position;
            _lastHeading = transform.eulerAngles.y;
            for (int i = 0; i < _wheels.Length; i++)
            {
                _wheels[i].LastContact = transform.TransformPoint(_wheels[i].Rest);
            }
        }

        private struct Wheel
        {
            public Vector3 Rest;
            public Vector3 LastContact;
            public float Angle;
        }
    }
}
