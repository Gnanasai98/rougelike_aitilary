using System;
using Towline.Core;
using UnityEngine;

namespace Towline.Combat
{
    /// <summary>
    /// One turret. The artillery shoots the way the player points; the vehicle's cannon picks the nearest ground
    /// target in range and fires by itself.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class WeaponComponent : MonoBehaviour
    {
        public enum WeaponSlot
        {
            AntiAir,
            Ground
        }

        private const float ReadyToFireDegrees = 4f;
        private const float StickDeadZone = 0.25f;
        private const float MinimumPointing = 1.5f;
        private const float HandWheelTurnsPerDegree = 6f;
        private const float HeatPerShot = 0.09f;
        private const float SmokingHeat = 0.25f;
        private const float SmokeSeconds = 0.08f;

        [SerializeField] private WeaponSlot slot;
        [SerializeField] private Transform yawPivot;
        [SerializeField] private Transform pitchPivot;
        [SerializeField] private Transform[] muzzles;
        [Tooltip("One per muzzle. Each slides back on its own when it fires.")]
        [SerializeField] private Transform[] barrels;
        [Tooltip("Where empty shells fly out.")]
        [SerializeField] private Transform breech;
        [Tooltip("Optional crank that spins while the turret turns.")]
        [SerializeField] private Transform handWheel;

        private IPlayerInputService _input;
        private IAimingService _aiming;
        private IProjectilePool _projectiles;
        private IEffects _effects;
        private Camera _camera;
        private Predicate<Vector3> _canSee;
        private Vector3 _direction;
        private Vector3[] _barrelRest;
        private float[] _recoil;
        private float _heat;
        private float _nextSmoke;

        /// <summary>Raised with the world direction and the recoil distance of each shot.</summary>
        public event Action<Vector3, float> Fired;

        public IWeaponService Weapon { get; private set; }
        public AimResult Aim { get; private set; }
        public Vector3 Origin => pitchPivot.position;

        /// <summary>True aim, without the sway of the body underneath, so rocking looks lively but shots stay fair.</summary>
        public Vector3 BarrelDirection => Quaternion.Euler(-Weapon.Pitch, Weapon.Yaw, 0f) * Vector3.forward;

        private bool IsAutomatic => slot == WeaponSlot.Ground;

        public void Bind(IWeaponService weapon)
        {
            Weapon = weapon;
        }

        private void Start()
        {
            _input = ServiceLocator.Get<IPlayerInputService>();
            _aiming = ServiceLocator.Get<IAimingService>();
            _projectiles = ServiceLocator.Get<IProjectilePool>();
            _effects = ServiceLocator.Get<IEffects>();
            _direction = transform.forward;
            _camera = Camera.main;
            _canSee = _camera.Sees;
            _recoil = new float[barrels.Length];
            _barrelRest = Array.ConvertAll(barrels, barrel => barrel.localPosition);
        }

        // Runs after the body has been placed, so the turret keeps its world direction while the unit turns.
        private void LateUpdate()
        {
            Aim = SolveAim();
            float lastYaw = Weapon.Yaw;
            Weapon.Aim(Time.deltaTime, Aim.Point - pitchPivot.position);
            Pose(Mathf.DeltaAngle(lastYaw, Weapon.Yaw));

            bool trigger = IsAutomatic ? HasTargetInSight() : _input.FireAntiAir;
            if (Weapon.TryFire(Time.deltaTime, trigger, muzzles.Length, out int barrel))
            {
                Fire(barrel);
            }

            SmokeAfterFiring(trigger);
        }

        private void Pose(float turned)
        {
            // Turned against the slope the unit stands on, so the barrels point exactly where the shells go.
            Vector3 local = transform.InverseTransformDirection(BarrelDirection);
            float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            float pitch = Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg;
            yawPivot.rotation = yawPivot.parent.rotation * Quaternion.Euler(0f, yaw, 0f);
            pitchPivot.localRotation = Quaternion.Euler(-pitch, 0f, 0f);
            for (int i = 0; i < barrels.Length; i++)
            {
                // Snaps back at once, then eases forward.
                _recoil[i] = Mathf.Lerp(_recoil[i], 0f, 1f - Mathf.Exp(-11f * Time.deltaTime));
                barrels[i].localPosition = _barrelRest[i] + Vector3.back * _recoil[i];
            }

            if (handWheel != null)
            {
                handWheel.Rotate(0f, 0f, turned * HandWheelTurnsPerDegree, Space.Self);
            }
        }

        private void Fire(int barrel)
        {
            Vector3 position = muzzles[barrel].position;
            float recoil = Weapon.Config.recoilDistance;
            _projectiles.Spawn(position, Weapon.ApplySpread(BarrelDirection), Weapon.Config);
            _effects.Muzzle(position, BarrelDirection, Weapon.Config.projectileScale, Weapon.Config.tracerColor);
            _effects.Casing(breech.position, yawPivot.right, Weapon.Config.projectileScale);
            _recoil[barrel] = recoil;
            _heat = Mathf.Min(1f, _heat + HeatPerShot);
            Fired?.Invoke(BarrelDirection, recoil);
        }

        private void SmokeAfterFiring(bool trigger)
        {
            _heat = Mathf.MoveTowards(_heat, 0f, Time.deltaTime * 0.35f);
            if (!trigger && _heat > SmokingHeat && Time.time >= _nextSmoke)
            {
                _nextSmoke = Time.time + SmokeSeconds;
                foreach (Transform muzzle in muzzles)
                {
                    _effects.BarrelSmoke(muzzle.position);
                }
            }
        }

        private bool HasTargetInSight()
        {
            if (Aim.Target == null)
            {
                return false;
            }

            Vector3 wanted = Aim.Point - Origin;
            float yaw = Mathf.Atan2(wanted.x, wanted.z) * Mathf.Rad2Deg;
            return Mathf.Abs(Mathf.DeltaAngle(yaw, Weapon.Yaw)) < ReadyToFireDegrees;
        }

        private AimResult SolveAim()
        {
            AimRequest request = new AimRequest
            {
                WeaponPosition = Origin,
                ProjectileSpeed = Weapon.Config.projectileSpeed,
                Range = Weapon.Config.range
            };

            if (IsAutomatic)
            {
                request.Direction = transform.forward;
                request.Preferred = TargetKind.Ground;
                request.CanSee = _canSee;
                return _aiming.SolveNearest(request);
            }

            // With the stick let go, the gun keeps the way it was last pointed.
            Vector3 pointed = PlayerDirection();
            _direction = pointed.sqrMagnitude > MinimumPointing * MinimumPointing ? pointed.normalized : _direction;
            request.Direction = _direction;
            request.ViewPosition = _camera.transform.position;
            request.Preferred = TargetKind.Air;
            return _aiming.SolveDirection(request);
        }

        /// <summary>
        /// The level direction that, on screen, runs from the gun the way the stick is pushed or toward the cursor.
        /// </summary>
        private Vector3 PlayerDirection()
        {
            Vector2 screen = _input.CursorPosition;
            if (!_input.UsesCursorAim)
            {
                if (_input.AimStick.magnitude < StickDeadZone)
                {
                    return Vector3.zero;
                }

                screen = (Vector2)_camera.WorldToScreenPoint(Origin) + _input.AimStick.normalized * (Screen.height * 0.2f);
            }

            Ray ray = _camera.ScreenPointToRay(screen);
            float drop = Mathf.Max(0.01f, -ray.direction.y);
            return (ray.GetPoint((ray.origin.y - Origin.y) / drop) - Origin).WithoutHeight();
        }
    }
}
