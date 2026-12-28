using Towline.Accuracy;
using Towline.Combat;
using Towline.Deployment;
using Towline.Vehicle;
using UnityEngine;

namespace Towline.Levels
{
    /// <summary>Every tuning asset of the player's unit that an upgrade can change.</summary>
    public sealed class LevelUnitConfigs
    {
        public LevelUnitConfigs(VehicleConfig vehicle, AccuracyConfig accuracy, DeploymentConfig deployment,
            WeaponConfig artillery, WeaponConfig cannon)
        {
            Vehicle = vehicle;
            Accuracy = accuracy;
            Deployment = deployment;
            Artillery = artillery;
            Cannon = cannon;
        }

        public VehicleConfig Vehicle { get; }
        public AccuracyConfig Accuracy { get; }
        public DeploymentConfig Deployment { get; }
        public WeaponConfig Artillery { get; }
        public WeaponConfig Cannon { get; }

        public LevelUnitConfigs Copy()
        {
            return new LevelUnitConfigs(Object.Instantiate(Vehicle), Object.Instantiate(Accuracy),
                Object.Instantiate(Deployment), Object.Instantiate(Artillery), Object.Instantiate(Cannon));
        }
    }
}
