using UnityEngine;

namespace Towline.Core
{
    /// <summary>
    /// Tilted top-down camera that settles behind the unit at a fixed compass angle. Behind the home screen it circles
    /// the unit slowly instead.
    /// </summary>
    public sealed class CameraFollowComponent : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float distance = 60f;
        [SerializeField] private float pitch = 48f;
        [SerializeField] private float yaw = 45f;
        [Tooltip("Moves the view up the screen, because the tilt shows less ground above the unit for things in the air.")]
        [SerializeField] private float lookAhead = 2f;
        [SerializeField] private float smoothTime = 0.25f;
        [SerializeField] private Vector3 focusOffset = new Vector3(0f, 1.5f, 0f);

        [Header("Behind the home screen")]
        [SerializeField] private float showcaseDistance = 38f;
        [SerializeField] private float showcasePitch = 27f;
        [SerializeField] private float showcaseDegreesPerSecond = 5f;
        [SerializeField] private float blendSeconds = 1.1f;

        private Vector3 _focus;
        private Vector3 _velocity;
        private float _shake;
        private float _showcaseYaw;
        private float _blend;

        public Vector3 Focus => _focus;
        public bool IsShowcase { get; set; }
        public bool ShakeEnabled { get; set; } = true;

        private void Awake()
        {
            _showcaseYaw = yaw;
            Snap();
        }

        public void Snap()
        {
            _focus = target.position + focusOffset;
            _velocity = Vector3.zero;
            Place();
        }

        /// <summary>Shakes the view by up to the given distance in metres, fading within a third of a second.</summary>
        public void Shake(float amount)
        {
            _shake = ShakeEnabled ? Mathf.Max(_shake, amount) : 0f;
        }

        private void LateUpdate()
        {
            _shake = Mathf.MoveTowards(_shake, 0f, Time.deltaTime * Mathf.Max(0.4f, _shake * 5f));
            _focus = Vector3.SmoothDamp(_focus, target.position + focusOffset, ref _velocity, smoothTime);
            _blend = Mathf.MoveTowards(_blend, IsShowcase ? 1f : 0f, Time.deltaTime / blendSeconds);
            _showcaseYaw += showcaseDegreesPerSecond * Time.deltaTime;
            Place();
        }

        private void Place()
        {
            float blend = Mathf.SmoothStep(0f, 1f, _blend);
            Quaternion rotation = Quaternion.Euler(
                Mathf.Lerp(pitch, showcasePitch, blend), Mathf.LerpAngle(yaw, _showcaseYaw, blend), 0f);
            Vector3 offset = rotation * new Vector3(
                Mathf.PerlinNoise(Time.time * 24f, 0f) - 0.5f, Mathf.PerlinNoise(0f, Time.time * 24f) - 0.5f, 0f);
            Vector3 back = rotation * Vector3.forward * Mathf.Lerp(distance, showcaseDistance, blend);
            Vector3 ahead = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * (lookAhead * (1f - blend));
            transform.SetPositionAndRotation(_focus + ahead - back + offset * _shake * 2f, rotation);
        }
    }
}
