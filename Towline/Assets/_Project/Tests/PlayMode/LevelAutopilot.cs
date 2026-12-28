using System.Linq;
using Towline.Combat;
using Towline.Core;
using Towline.Levels;
using UnityEngine;

namespace Towline.Tests
{
    /// <summary>
    /// Plays a level about as well as a beginner: plants, turns the gun to the nearest enemy, and drives round to
    /// another spot when a tank has come close or a bomb is due.
    /// </summary>
    internal sealed class LevelAutopilot
    {
        private const float DangerDistance = 20f;
        private const float StandSeconds = 6f;
        private const float DriveSeconds = 2.4f;
        private const float BombMargin = 5f;

        private readonly Transform _vehicle;
        private readonly WeaponComponent _gun;
        private readonly IPlayerInputService _input;
        private readonly ITargetRegistryService _targets;
        private float _standing;
        private float _driving;
        private Vector3 _way;

        public LevelAutopilot(Transform vehicle, WeaponComponent gun, IPlayerInputService input)
        {
            _vehicle = vehicle;
            _gun = gun;
            _input = input;
            _targets = ServiceLocator.Get<ITargetRegistryService>();
        }

        /// <summary>The stick position that drives in a direction of the world.</summary>
        public static Vector2 Stick(Vector3 way)
        {
            Vector3 seen = Quaternion.Euler(0f, -Camera.main.transform.eulerAngles.y, 0f) * way.normalized;
            return new Vector2(seen.x, seen.z);
        }

        public void Tick(float deltaTime)
        {
            Aim();
            _standing += deltaTime;
            _driving -= deltaTime;
            BombComponent[] bombs = Object.FindObjectsOfType<BombComponent>();
            if (bombs.Any(bomb => Distance(bomb.transform.position) < BombMargin + 3f))
            {
                Drive(OutOfLine(bombs), 0.3f);
            }
            else if (_driving <= 0f && _standing > StandSeconds && _targets.Targets.Any(IsClose))
            {
                Vector3 threat = _targets.Targets.Where(IsClose).OrderBy(item => Distance(item.Position)).First().Position;
                Vector3 away = (_vehicle.position - threat).WithoutHeight().normalized;
                Vector3 home = -_vehicle.position.WithoutHeight() * 0.08f;
                Drive(away + home + Vector3.Cross(away, Vector3.up) * 0.8f, DriveSeconds);
            }

            _input.SetTouchMove(_driving > 0f ? Stick(_way) : Vector2.zero);
        }

        /// <summary>Bombs fall in a line, so the way out is across it, towards the side with more room.</summary>
        private Vector3 OutOfLine(BombComponent[] bombs)
        {
            Vector3 line = bombs[bombs.Length - 1].transform.position - bombs[0].transform.position;
            Vector3 across = Vector3.Cross(line.WithoutHeight().normalized, Vector3.up);
            return Vector3.Dot(across, _vehicle.position) <= 0f ? across : -across;
        }

        private void Drive(Vector3 way, float seconds)
        {
            _way = way.WithoutHeight();
            _driving = seconds;
            _standing = 0f;
        }

        private bool IsClose(ITarget target)
        {
            return target.IsAlive && target.Kind == TargetKind.Ground && Distance(target.Position) < DangerDistance;
        }

        private void Aim()
        {
            ITarget target = _targets.Targets
                .Where(item => item.IsAlive && item.IsArmed && !(item is BomberComponent bomber && !bomber.IsBayOpen))
                .OrderBy(item => Distance(item.Position) + (item.Kind == TargetKind.Air ? 0f : 12f)).FirstOrDefault();
            if (target == null || Distance(target.Position) > 55f)
            {
                _input.SetTouchAim(Vector2.zero, false);
                return;
            }

            Camera camera = Camera.main;
            float flight = Distance(target.Position) / _gun.Weapon.Config.projectileSpeed;
            Vector3 way = camera.WorldToScreenPoint(target.Position + target.Velocity * flight)
                - camera.WorldToScreenPoint(_gun.Origin);
            _input.SetTouchAim(((Vector2)way).normalized, true);
        }

        private float Distance(Vector3 position)
        {
            return (position - _vehicle.position).WithoutHeight().magnitude;
        }
    }
}
