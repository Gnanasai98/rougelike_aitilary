using Towline.Accuracy;
using Towline.Combat;
using Towline.Core;
using Towline.Deployment;
using Towline.Persistence;
using Towline.Settings;
using Towline.Suspension;
using Towline.Towing;
using Towline.Vehicle;
using UnityEngine;

namespace Towline.Levels
{
    /// <summary>
    /// Creates every service of the levels scene and connects the features. This is the only place that knows about all
    /// of them. The sandbox scene has its own.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class LevelBootstrapComponent : MonoBehaviour
    {
        private const float PlantingThump = 1.6f;

        [SerializeField] private PersistenceManagerComponent persistence;
        [SerializeField] private LevelConfig[] levels;
        [SerializeField] private LevelUpgradeConfig[] upgrades;
        [SerializeField] private VehicleConfig vehicleConfig;
        [SerializeField] private TowingConfig towingConfig;
        [SerializeField] private AccuracyConfig accuracyConfig;
        [SerializeField] private DeploymentConfig deploymentConfig;
        [SerializeField] private WeaponConfig antiAirConfig;
        [SerializeField] private WeaponConfig cannonConfig;
        [SerializeField] private AccuracyComponent accuracyComponent;
        [SerializeField] private DeploymentComponent deploymentComponent;
        [SerializeField] private WeaponComponent antiAirGun;
        [SerializeField] private WeaponComponent groundCannon;
        [SerializeField] private SuspensionComponent vehicleSuspension;
        [SerializeField] private SuspensionComponent trailerSuspension;
        [SerializeField] private ProjectilePoolComponent projectiles;
        [SerializeField] private EffectsComponent effects;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Physics.IgnoreLayerCollision(Layers.Player, Layers.Ground);
            ServiceLocator.Clear();

            LevelProgressService progress = new LevelProgressService(persistence.Load, persistence.Store);
            LevelWalletService wallet = new LevelWalletService(persistence.Load, persistence.Store);
            LevelUnitConfigs originals = new LevelUnitConfigs(
                vehicleConfig, accuracyConfig, deploymentConfig, antiAirConfig, cannonConfig);
            LevelUpgradeService upgraded = new LevelUpgradeService(upgrades, progress, originals);
            LevelUnitConfigs unit = upgraded.Unit;
            LevelRunService run = new LevelRunService();
            LevelStatsService stats = new LevelStatsService();
            ServiceLocator.Register(progress);
            ServiceLocator.Register(wallet);
            ServiceLocator.Register(upgraded);
            ServiceLocator.Register(new LevelShopService(upgrades, progress, wallet));
            ServiceLocator.Register(run);
            ServiceLocator.Register(stats);
            ServiceLocator.Register(new CoinMeterService());
            LevelFlowService flow = new LevelFlowService(levels, run, stats, progress, wallet);
            ServiceLocator.Register(flow);
            progress.Changed += persistence.Save;
            flow.StateChanged += _ => persistence.Save();

            GameSettingsService settings = new GameSettingsService();
            VehicleService vehicle = new VehicleService(unit.Vehicle);
            AccuracyService accuracy = new AccuracyService(unit.Accuracy);
            DeploymentService deployment = new DeploymentService(unit.Deployment);
            TargetRegistryService registry = new TargetRegistryService();
            ServiceLocator.Register<IPlayerInputService>(new PlayerInputService());
            ServiceLocator.Register<IGroundService>(new GroundService());
            ServiceLocator.Register<IGameSettingsService>(settings);
            ServiceLocator.Register<IVehicleService>(vehicle);
            ServiceLocator.Register<ITowingService>(new TowingService(towingConfig));
            ServiceLocator.Register<IAccuracyService>(accuracy);
            ServiceLocator.Register<IDeploymentService>(deployment);
            ServiceLocator.Register<ITargetRegistryService>(registry);
            ServiceLocator.Register<IAimingService>(new AimingService(registry));
            ServiceLocator.Register<IProjectilePool>(projectiles);
            ServiceLocator.Register<IEffects>(effects);

            deployment.Mode = settings.DeployMode;
            settings.Changed += () => deployment.Mode = settings.DeployMode;
            deployment.StateChanged += _ => vehicle.MovementLocked = deployment.LocksMovement;
            accuracyComponent.Bind(() => vehicle.IsMoving, () => deployment.State == DeploymentState.Deployed);
            deploymentComponent.Bind(() => vehicle.Speed);

            antiAirGun.Bind(new WeaponService(unit.Artillery, accuracy, () => Random.value));
            groundCannon.Bind(new WeaponService(unit.Cannon, accuracy, () => Random.value));
            groundCannon.Fired += vehicleSuspension.Recoil;
            antiAirGun.Fired += trailerSuspension.Recoil;
            trailerSuspension.BindWheelLift(() => deployment.Progress);
            deployment.StateChanged += state =>
            {
                if (state == DeploymentState.Deployed)
                {
                    trailerSuspension.Drop(PlantingThump);
                }
            };
        }
    }
}
