using System.Linq;
using Towline.Combat;
using Towline.Core;
using Towline.Levels;
using UnityEngine;

namespace Towline.Tests
{
    /// <summary>
    /// Plays a level about as well as a beginner, or as a strong player: plants, turns the gun roughly to the nearest enemy, drives round to
    /// another spot when a tank has come close or a bomb is due, and picks up money when no tank is near.
    /// </summary>
    internal sealed class LevelAutopilot
    {
        private const float DriveSeconds = 2.4f;
        private const float BombMargin = 5f;
        private const float SafeDistance = 34f;
        private const float GreedyDistance = 75f;
        private const float RoomWanted = 16f;
        private const int Ways = 12;
        /// <summary>A thumb on a stick is never exactly on the target.</summary>
        private readonly float _aimErrorDegrees;
        private readonly float _dangerDistance;
        private readonly float _standSeconds;

        private readonly Transform _vehicle;
        private readonly WeaponComponent _gun;
        private readonly IPlayerInputService _input;
        private readonly ITargetRegistryService _targets;
        private readonly LevelPickupsComponent _pickups;
        private readonly LevelAreaComponent _area;
        private readonly LevelNavigator _navigator;
        private float _standing;
        private float _driving;
        private Vector3 _way;

        public LevelAutopilot(Transform vehicle, WeaponComponent gun, IPlayerInputService input, bool isStrong = false)
        {
            _aimErrorDegrees = isStrong ? 1f : 4f;
            _dangerDistance = isStrong ? 27f : 20f;
            _standSeconds = isStrong ? 4f : 6f;
            _vehicle = vehicle;
            _gun = gun;
            _input = input;
            _targets = ServiceLocator.Get<ITargetRegistryService>();
            _pickups = Object.FindObjectOfType<LevelPickupsComponent>();
            _area = Object.FindObjectOfType<LevelAreaComponent>();
            _navigator = new LevelNavigator(_area);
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
            else if (_driving <= 0f && _standing > _standSeconds && _targets.Targets.Any(IsClose))
            {
                Vector3 threat = _targets.Targets.Where(IsClose).OrderBy(item => Distance(item.Position)).First().Position;
                Vector3 away = (_vehicle.position - threat).WithoutHeight().normalized;
                Drive(WayWithRoom(away), DriveSeconds);
            }
            else if (_driving <= 0f && NearestMoney() is LevelPickupComponent money)
            {
                Drive(_navigator.Way(_vehicle.position, money.transform.position), 0.25f);
            }

            _input.SetTouchMove(_driving > 0f ? Stick(_way) : Vector2.zero);
        }

        /// <summary>Bombs fall in a line, so the way out is across it, towards the side with more room.</summary>
        private Vector3 OutOfLine(BombComponent[] bombs)
        {
            Vector3 line = bombs[bombs.Length - 1].transform.position - bombs[0].transform.position;
            Vector3 across = Vector3.Cross(line.WithoutHeight().normalized, Vector3.up);
            return Room(across) >= Room(-across) ? across : -across;
        }

        /// <summary>Roughly the wanted way, but never into a corner.</summary>
        private Vector3 WayWithRoom(Vector3 wanted)
        {
            return Enumerable.Range(0, Ways).Select(i => Quaternion.Euler(0f, i * 360f / Ways, 0f) * wanted)
                .OrderByDescending(way => Room(way) + Vector3.Dot(way, wanted) * RoomWanted * 0.5f).First();
        }

        /// <summary>How far the unit can drive in a direction, up to as far as it cares.</summary>
        private float Room(Vector3 way)
        {
            float room = 0f;
            while (room < RoomWanted && _area.Contains(_vehicle.position + way * (room + 2f), 1.5f))
            {
                room += 2f;
            }

            return room;
        }

        /// <summary>Only when nothing dangerous is close, or the drive would cost more than it brings.</summary>
        private LevelPickupComponent NearestMoney()
        {
            bool threatened = _targets.Targets.Any(item =>
                item.IsAlive && (item.Kind == TargetKind.Air || Distance(item.Position) < SafeDistance));
            return threatened ? null : _pickups.Lying.Where(item => Distance(item.transform.position) < GreedyDistance)
                .OrderBy(item => Distance(item.transform.position)).FirstOrDefault();
        }

        private void Drive(Vector3 way, float seconds)
        {
            _way = way.WithoutHeight();
            _driving = seconds;
            _standing = 0f;
        }

        private bool IsClose(ITarget target)
        {
            return target.IsAlive && target.Kind == TargetKind.Ground && Distance(target.Position) < _dangerDistance;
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
            float error = (Mathf.PerlinNoise(Time.time * 1.3f, 7f) - 0.5f) * 2f * _aimErrorDegrees;
            _input.SetTouchAim(Quaternion.Euler(0f, 0f, error) * ((Vector2)way).normalized, true);
        }

        private float Distance(Vector3 position)
        {
            return (position - _vehicle.position).WithoutHeight().magnitude;
        }
    }
}
