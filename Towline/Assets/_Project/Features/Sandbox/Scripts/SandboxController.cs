using Towline.Accuracy;
using Towline.Combat;
using Towline.Core;
using Towline.Deployment;
using Towline.Towing;
using Towline.Vehicle;
using UnityEngine;

namespace Towline.Sandbox
{
    /// <summary>Puts the unit and its targets in place. Used by the game flow and by the debug menu.</summary>
    public sealed class SandboxController : MonoBehaviour
    {
        [SerializeField] private VehicleComponent vehicle;
        [SerializeField] private TowingComponent trailer;
        [SerializeField] private CameraFollowComponent followCamera;

        private TargetSpawnerService _spawner;
        private IRouteService _routes;

        private void Start()
        {
            _spawner = ServiceLocator.Get<TargetSpawnerService>();
            _routes = ServiceLocator.Get<IRouteService>();
            _routes.SetGoal(vehicle.transform.position);
        }

        private void Update()
        {
            _routes.SetGoal(vehicle.transform.position);
            _spawner.Tick(Time.deltaTime, vehicle.transform.position);
        }

        public void Spawn(SandboxTargetType type)
        {
            _spawner.Spawn(type, vehicle.transform.position);
        }

        /// <summary>Back to the starting place with a fresh set of targets.</summary>
        public void ResetSandbox()
        {
            ResetUnit();
            _spawner.Restart(vehicle.transform.position);
        }

        /// <summary>Back to the starting place with nobody about.</summary>
        public void ClearSandbox()
        {
            ResetUnit();
            _spawner.Clear();
        }

        private void ResetUnit()
        {
            ServiceLocator.Get<IDeploymentService>().Reset();
            ServiceLocator.Get<IAccuracyService>().ForceStance(null);
            ServiceLocator.Get<IProjectilePool>().ClearAll();
            vehicle.ResetToStart();
            trailer.ResetBehindVehicle();
            followCamera.Snap();
            _routes.SetGoal(vehicle.transform.position);
        }
    }
}
