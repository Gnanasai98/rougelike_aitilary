using Towline.Accuracy;
using Towline.Combat;
using Towline.Core;
using Towline.Deployment;
using Towline.Flow;
using Towline.Settings;
using Towline.Suspension;
using Towline.Towing;
using Towline.Vehicle;
using UnityEngine;

namespace Towline.Sandbox
{
    /// <summary>
    /// Creates every service and connects the features. This is the only place that knows about all of them.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class SandboxBootstrapComponent : MonoBehaviour
    {
        private const float PlantingThump = 1.6f;
        private const string BestScoreKey = "round.bestScore";

        [SerializeField] private SandboxConfigRepository configs;
        [SerializeField] private AccuracyComponent accuracyComponent;
        [SerializeField] private DeploymentComponent deploymentComponent;
        [SerializeField] private WeaponComponent antiAirGun;
        [SerializeField] private WeaponComponent groundCannon;
        [SerializeField] private SuspensionComponent vehicleSuspension;
        [SerializeField] private SuspensionComponent trailerSuspension;
        [SerializeField] private ProjectilePoolComponent projectiles;
        [SerializeField] private EffectsComponent effects;
        [SerializeField] private TargetFactoryComponent targetFactory;

        private void Awake()
        {
            Application.targetFrameRate = 60;

            VehicleService vehicle = new VehicleService(configs.Vehicle);
            AccuracyService accuracy = new AccuracyService(configs.Accuracy);
            DeploymentService deployment = new DeploymentService(configs.Deployment);
            TargetRegistryService registry = new TargetRegistryService();
            GroundService ground = new GroundService();
            RouteService routes = new RouteService(
                configs.Sandbox.arenaHalfSize, position => TankProbe.IsWalled(ground, position));
            GameSettingsService settings = new GameSettingsService();
            RoundService round = new RoundService(configs.Round);
            Physics.IgnoreLayerCollision(Layers.Player, Layers.Ground);

            ServiceLocator.Clear();
            ServiceLocator.Register<IPlayerInputService>(new PlayerInputService());
            ServiceLocator.Register<IGroundService>(ground);
            ServiceLocator.Register<IRouteService>(routes);
            ServiceLocator.Register<IGameSettingsService>(settings);
            ServiceLocator.Register(round);
            ServiceLocator.Register(new GameFlowService(
                round, () => PlayerPrefs.GetInt(BestScoreKey, 0), best => PlayerPrefs.SetInt(BestScoreKey, best)));
            ServiceLocator.Register<IVehicleService>(vehicle);
            ServiceLocator.Register<ITowingService>(new TowingService(configs.Towing));
            ServiceLocator.Register<IAccuracyService>(accuracy);
            ServiceLocator.Register<IDeploymentService>(deployment);
            ServiceLocator.Register<ITargetRegistryService>(registry);
            ServiceLocator.Register<IAimingService>(new AimingService(registry));
            ServiceLocator.Register<IProjectilePool>(projectiles);
            ServiceLocator.Register<IEffects>(effects);

            targetFactory.Bind(configs.Sandbox, configs.EnemyTankGun, configs.EnemyPlaneGun, ground, routes);
            ServiceLocator.Register(new TargetSpawnerService(targetFactory, configs.Sandbox, () => Random.value));

            deployment.Mode = settings.DeployMode;
            settings.Changed += () => deployment.Mode = settings.DeployMode;
            deployment.StateChanged += _ => vehicle.MovementLocked = deployment.LocksMovement;
            accuracyComponent.Bind(() => vehicle.IsMoving, () => deployment.State == DeploymentState.Deployed);
            deploymentComponent.Bind(() => vehicle.Speed);

            antiAirGun.Bind(new WeaponService(configs.AntiAirGun, accuracy, () => Random.value));
            groundCannon.Bind(new WeaponService(configs.GroundCannon, accuracy, () => Random.value));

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
