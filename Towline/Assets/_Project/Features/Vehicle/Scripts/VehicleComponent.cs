using Towline.Core;
using UnityEngine;

namespace Towline.Vehicle
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class VehicleComponent : MonoBehaviour
    {
        private const float MaximumLift = 14f;

        [SerializeField] private ParticleSystem exhaust;
        [Tooltip("Half the length and width of the tracks, used to rest on slopes.")]
        [SerializeField] private Vector2 halfFootprint = new Vector2(1.1f, 1.9f);

        private IVehicleService _vehicle;
        private IPlayerInputService _input;
        private IGroundService _ground;
        private Rigidbody _rigidbody;
        private Transform _camera;
        private Vector3 _startPosition;
        private float _startHeading;

        private void Start()
        {
            _vehicle = ServiceLocator.Get<IVehicleService>();
            _input = ServiceLocator.Get<IPlayerInputService>();
            _ground = ServiceLocator.Get<IGroundService>();
            _rigidbody = GetComponent<Rigidbody>();
            _camera = Camera.main.transform;
            _startPosition = transform.position;
            _startHeading = transform.eulerAngles.y;
            _vehicle.Reset(_startHeading);
        }

        private void FixedUpdate()
        {
            _vehicle.ReportActualSpeed(_rigidbody.velocity.WithoutHeight().magnitude * 1.15f + _vehicle.Speed * 0.1f);

            Vector2 move = _input.Move;
            Quaternion cameraYaw = Quaternion.Euler(0f, _camera.eulerAngles.y, 0f);
            _vehicle.Tick(Time.fixedDeltaTime, cameraYaw * new Vector3(move.x, 0f, move.y));

            Vector3 position = _rigidbody.position;
            Quaternion rest = _ground.Rest(position, _vehicle.Heading, halfFootprint.y, halfFootprint.x);
            _rigidbody.MoveRotation(Quaternion.Slerp(_rigidbody.rotation, rest, 14f * Time.fixedDeltaTime));

            // Drives along the slope, then corrects any height left over from bumps in the terrain.
            Vector3 velocity = Quaternion.Euler(0f, _vehicle.Heading, 0f) * Vector3.forward
                * (_vehicle.Speed * (rest * Vector3.forward).normalized.WithoutHeight().magnitude);
            float height = _ground.HeightAt(position + velocity * Time.fixedDeltaTime);
            velocity.y = Mathf.Clamp((height - position.y) / Time.fixedDeltaTime, -MaximumLift, MaximumLift);
            _rigidbody.velocity = velocity;
        }

        private void Update()
        {
            ParticleSystem.EmissionModule emission = exhaust.emission;
            emission.rateOverTime = _vehicle.IsMoving ? 7f + _vehicle.Speed : 3f;
        }

        /// <summary>Puts the unit somewhere else, and makes that its new start.</summary>
        public void PlaceAt(Vector3 position, float heading)
        {
            _startPosition = position;
            _startHeading = heading;
            ResetToStart();
        }

        public void ResetToStart()
        {
            Quaternion rotation = Quaternion.Euler(0f, _startHeading, 0f);
            _rigidbody.velocity = Vector3.zero;
            _rigidbody.position = _startPosition;
            _rigidbody.rotation = rotation;
            transform.SetPositionAndRotation(_startPosition, rotation);
            _vehicle.Reset(_startHeading);
        }
    }
}
