using System.Collections;
using Towline.Accuracy;
using Towline.Combat;
using Towline.Core;
using Towline.Deployment;
using Towline.Settings;
using Towline.Towing;
using Towline.Vehicle;
using UnityEngine;

namespace Towline.Levels
{
    /// <summary>Carries out what the flow and the waves decide: shows the level, places the unit, brings the enemies.</summary>
    [DefaultExecutionOrder(10)]
    public sealed class LevelControllerComponent : MonoBehaviour
    {
        private const float WreckSeconds = 1.3f;
        private const float WreckTimeScale = 0.35f;
        private const float Armour = 100f;

        [Tooltip("In the order of the levels.")]
        [SerializeField] private LevelAreaComponent[] areas;
        [SerializeField] private LookoutComponent[] lookouts;
        [SerializeField] private LevelEnemyFactoryComponent enemies;
        [SerializeField] private VehicleComponent vehicle;
        [SerializeField] private TowingComponent trailer;
        [SerializeField] private HealthComponent unit;
        [SerializeField] private WeaponComponent antiAirGun;
        [SerializeField] private CameraFollowComponent followCamera;

        private LevelFlowService _flow;
        private LevelRunService _run;
        private LevelStatsService _stats;
        private IPlayerInputService _input;
        private IGameSettingsService _settings;
        private IAccuracyService _accuracy;
        private LevelAreaComponent _area;
        private float _artilleryDamage;

        /// <summary>Whether the unit stands on a raised position.</summary>
        public bool IsOnLookout { get; private set; }

        private void Start()
        {
            _flow = ServiceLocator.Get<LevelFlowService>();
            _run = ServiceLocator.Get<LevelRunService>();
            _stats = ServiceLocator.Get<LevelStatsService>();
            _input = ServiceLocator.Get<IPlayerInputService>();
            _settings = ServiceLocator.Get<IGameSettingsService>();
            _accuracy = ServiceLocator.Get<IAccuracyService>();
            _artilleryDamage = antiAirGun.Weapon.Config.damage;

            enemies.Bind(_run.ReportKill, OnEnemyHit);
            antiAirGun.Fired += (_, _) => _stats.ReportShot();
            _run.EnemyArrived += (kind, side, number) => enemies.Create(kind, side, number, _area);
            _flow.LevelStarting += OnLevelStarting;
            _flow.StateChanged += OnStateChanged;
            _settings.Changed += ApplySettings;
            unit.Health.Damaged += () => followCamera.Shake(0.18f);
            unit.Health.Died += () => StartCoroutine(Wreck());
            ApplySettings();
            Open(0);
            OnStateChanged(_flow.State);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        private void Update()
        {
            _area.Routes.SetGoal(vehicle.transform.position);
            IsOnLookout = false;
            float factor = 1f;
            foreach (LookoutComponent lookout in lookouts)
            {
                if (lookout.Contains(antiAirGun.transform.position))
                {
                    IsOnLookout = true;
                    factor = _accuracy.Stance == CombatStance.Deployed ? lookout.DamageFactor : 1f;
                }
            }

            antiAirGun.Weapon.Config.damage = _artilleryDamage * factor;
            if (_flow.State == LevelState.Playing && unit.Health.IsAlive)
            {
                _stats.Tick(Time.deltaTime, _accuracy.Stance);
                _run.Tick(Time.deltaTime);
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                _flow.Pause();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                _flow?.Pause();
            }
        }

        private void OnLevelStarting(int level)
        {
            StopAllCoroutines();
            Open(level);
            unit.Health.Restore(Armour);
        }

        private void Open(int level)
        {
            foreach (LevelAreaComponent area in areas)
            {
                if (area != areas[level])
                {
                    area.Close();
                }
            }

            _area = areas[level];
            _area.Open();
            ServiceLocator.Register(_area.Routes);
            Clear();
            ServiceLocator.Get<IDeploymentService>().Reset();
            _accuracy.ForceStance(null);
            vehicle.ResetToStart();
            trailer.ResetBehindVehicle();
            followCamera.Snap();
        }

        private void OnStateChanged(LevelState state)
        {
            Time.timeScale = state == LevelState.Paused ? 0f : 1f;
            _input.Enabled = state == LevelState.Playing;
            followCamera.IsShowcase = state == LevelState.Home || state == LevelState.Result;
            if (state == LevelState.Home)
            {
                Open(_flow.Level);
            }
            else if (state == LevelState.Result)
            {
                Clear();
            }
        }

        private void Clear()
        {
            enemies.DestroyAll();
            ServiceLocator.Get<IProjectilePool>().ClearAll();
        }

        /// <summary>The cannon's shells take far more at once, which tells the two weapons apart.</summary>
        private void OnEnemyHit(float damage)
        {
            if (damage <= antiAirGun.Weapon.Config.damage * 1.01f)
            {
                _stats.ReportHit();
            }
        }

        /// <summary>A moment of slow motion on the explosion before the result appears.</summary>
        private IEnumerator Wreck()
        {
            _input.Enabled = false;
            ServiceLocator.Get<IEffects>().Explosion(followCamera.Focus);
            Time.timeScale = WreckTimeScale;
            yield return new WaitForSecondsRealtime(WreckSeconds);
            _run.ReportUnitLost();
        }

        private void ApplySettings()
        {
            followCamera.ShakeEnabled = _settings.ScreenShake;
        }
    }
}
