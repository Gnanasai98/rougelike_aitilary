using Towline.Core;
using UnityEngine;

namespace Towline.Towing
{
    /// <summary>Sits on the trailer, whose origin is at its axle on the ground.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class TowingComponent : MonoBehaviour
    {
        [SerializeField] private Transform vehicle;
        [SerializeField] private Transform hitch;

        private const float HalfWheelbase = 0.9f;
        private const float HalfWidth = 1.1f;

        private ITowingService _towing;
        private IGroundService _ground;

        private void Start()
        {
            _towing = ServiceLocator.Get<ITowingService>();
            _ground = ServiceLocator.Get<IGroundService>();
            ResetBehindVehicle();
        }

        private void LateUpdate()
        {
            _towing.Follow(GroundHitch(), vehicle.forward.WithoutHeight());
            ApplyPose();
        }

        public void ResetBehindVehicle()
        {
            _towing.Reset(GroundHitch(), vehicle.forward.WithoutHeight());
            ApplyPose();
        }

        private Vector3 GroundHitch()
        {
            Vector3 position = hitch.position;
            position.y = 0f;
            return position;
        }

        private void ApplyPose()
        {
            Vector3 axle = _ground.OnGround(_towing.AxlePosition);
            float heading = Mathf.Atan2(_towing.Forward.x, _towing.Forward.z) * Mathf.Rad2Deg;
            transform.SetPositionAndRotation(axle, _ground.Rest(axle, heading, HalfWheelbase, HalfWidth));
        }
    }
}
