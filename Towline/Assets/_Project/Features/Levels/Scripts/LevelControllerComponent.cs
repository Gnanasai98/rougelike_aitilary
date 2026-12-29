using System.Collections;
using System.Linq;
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
        private const int CoinPiles = 5;
        private const int CoinsPerPile = 6;
        private const int CoinsPerRiskyZone = 10;
        private const int CoinsPerTreasure = 8;

        [Tooltip("In the order of the levels.")]
        [SerializeField] private LevelAreaComponent[] areas;
        [SerializeField] private LevelEnemyFactoryComponent enemies;
        [SerializeField] private LevelPickupsComponent pickups;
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
        private LevelUpgradeService _upgrades;
        private CoinMeterService _meter;
        private int _lastTreasure;

        /// <summary>The strong or risky spot that the unit stands on, or null.</summary>
        public LevelZoneComponent Zone { get; private set; }

        private void Start()
        {
            _flow = ServiceLocator.Get<LevelFlowService>();
            _run = ServiceLocator.Get<LevelRunService>();
            _stats = ServiceLocator.Get<LevelStatsService>();
            _input = ServiceLocator.Get<IPlayerInputService>();
            _settings = ServiceLocator.Get<IGameSettingsService>();
            _accuracy = ServiceLocator.Get<IAccuracyService>();
            _upgrades = ServiceLocator.Get<LevelUpgradeService>();
            _meter = ServiceLocator.Get<CoinMeterService>();

            LevelWalletService wallet = ServiceLocator.Get<LevelWalletService>();
            pickups.Collected += wallet.Earn;
            pickups.Collected += (currency, amount) => _meter.Add(currency == LevelCurrency.Coin ? amount : 0);
            enemies.Bind(OnEnemyDestroyed, OnEnemyHit);
            _run.WaveStarted += OnWaveStarted;
            _run.WaveCleared += OnWaveCleared;
            antiAirGun.Fired += (_, _) => _stats.ReportShot();
            _run.EnemyArrived += (kind, side, number) => enemies.Create(kind, side, number, _area);
            _flow.LevelStarting += OnLevelStarting;
            _flow.StateChanged += OnStateChanged;
            _settings.Changed += ApplySettings;
            unit.Health.Damaged += () => followCamera.Shake(0.18f);
            unit.Health.Died += () => StartCoroutine(Wreck());
            ApplySettings();
            Open(_flow.Level);
            OnStateChanged(_flow.State);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        private void Update()
        {
            _area.Routes.SetGoal(vehicle.transform.position);
            Zone = _area.Zones.FirstOrDefault(zone => zone.Contains(vehicle.transform.position + Vector3.up));
            bool planted = _accuracy.Stance == CombatStance.Deployed;
            antiAirGun.Weapon.Config.damage = _upgrades.ArtilleryDamage * (Zone != null && planted ? Zone.DamageFactor : 1f);
            unit.Health.DamageFactor = (planted ? _upgrades.PlantedDamageFactor : 1f) * (Zone != null ? Zone.HurtFactor : 1f);
            if (_flow.State == LevelState.Playing && unit.Health.IsAlive)
            {
                _stats.Tick(Time.deltaTime, _accuracy.Stance);
                _run.Tick(Time.deltaTime);
                if (_meter.TryUse(unit.Health.Fraction))
                {
                    unit.Health.Repair(_upgrades.Armour * CoinMeterService.RepairShare);
                }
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

        private void OnWaveStarted(int wave)
        {
            enemies.Prepare(_run.Level, wave, ServiceLocator.Get<LevelShopService>().StepsOwned);
            HideTreasure();
        }

        private void OnLevelStarting(int level)
        {
            StopAllCoroutines();
            Open(level);
            unit.Health.Restore(_upgrades.Armour);
            _meter.Begin(_flow.Levels[level].CoinMeterSize);
            _lastTreasure = -1;
            for (int i = 0; i < CoinPiles; i++)
            {
                pickups.Drop(_area, _area.RandomPlace(), CoinsPerPile, 0);
            }

            foreach (LevelZoneComponent zone in RiskyZones())
            {
                pickups.Drop(_area, zone.transform.position, CoinsPerRiskyZone, 0);
            }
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
            vehicle.PlaceAt(_area.StartPose.position, _area.StartPose.rotation.eulerAngles.y);
            trailer.ResetBehindVehicle();
            followCamera.Snap();
        }

        private void OnStateChanged(LevelState state)
        {
            Time.timeScale = state == LevelState.Paused ? 0f : 1f;
            _input.Enabled = state == LevelState.Playing;
            followCamera.IsShowcase = state != LevelState.Playing && state != LevelState.Paused;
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
            pickups.Clear();
            ServiceLocator.Get<IProjectilePool>().ClearAll();
        }

        private void OnEnemyDestroyed(LevelEnemyConfig enemy, Vector3 position)
        {
            pickups.Drop(_area, position, Mathf.RoundToInt(enemy.coins * _run.Level.enemyCoins), enemy.diamonds);
            _run.ReportKill();
        }

        private void OnWaveCleared(int wave)
        {
            unit.Health.Repair(_upgrades.RepairPerWave);
            if (wave == _run.WaveCount)
            {
                pickups.PullAll();
            }
        }

        /// <summary>
        /// A diamond with coins appears on another risky spot with every wave, as a reason to leave a good position.
        /// </summary>
        private void HideTreasure()
        {
            LevelZoneComponent[] zones = RiskyZones();
            _lastTreasure = _lastTreasure < 0
                ? Random.Range(0, zones.Length)
                : (_lastTreasure + Random.Range(1, zones.Length)) % zones.Length;
            pickups.Drop(_area, zones[_lastTreasure].transform.position, CoinsPerTreasure, 1);
        }

        private LevelZoneComponent[] RiskyZones()
        {
            return _area.Zones.Where(zone => zone.Kind == LevelZoneKind.Risky).ToArray();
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
