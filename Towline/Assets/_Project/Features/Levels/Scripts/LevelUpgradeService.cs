using System.Collections.Generic;
using System.Linq;
using Towline.Accuracy;
using Towline.Combat;
using Towline.Deployment;
using Towline.Vehicle;
using UnityEngine;

namespace Towline.Levels
{
    /// <summary>
    /// Works out the unit's numbers from the originals and the steps the player bought. The originals are shared with
    /// the sandbox and never change.
    /// </summary>
    public sealed class LevelUpgradeService
    {
        private const float StartArmour = 100f;

        private readonly Dictionary<LevelUpgrade, LevelUpgradeConfig> _upgrades;
        private readonly LevelProgressService _progress;
        private readonly LevelUnitConfigs _originals;

        public LevelUpgradeService(
            LevelUpgradeConfig[] upgrades, LevelProgressService progress, LevelUnitConfigs originals)
        {
            _upgrades = upgrades.ToDictionary(item => item.upgrade);
            _progress = progress;
            _originals = originals;
            Unit = originals.Copy();
            progress.Changed += Apply;
            Apply();
        }

        /// <summary>Copies in use by the unit. They change in place when a step is bought.</summary>
        public LevelUnitConfigs Unit { get; }
        public float Armour => ValueNow(LevelUpgrade.SteelPlates);
        /// <summary>Share of the damage that still comes through while the gun is planted.</summary>
        public float PlantedDamageFactor => 1f - ValueNow(LevelUpgrade.SandbagShield);
        /// <summary>Armour won back after every wave.</summary>
        public float RepairPerWave => ValueNow(LevelUpgrade.RepairCrew);
        public float ArtilleryDamage => ValueNow(LevelUpgrade.ShellPower);

        /// <summary>The number an upgrade changes, once it has the given steps.</summary>
        public float ValueOf(LevelUpgrade upgrade, int steps)
        {
            float perStep = _upgrades.TryGetValue(upgrade, out LevelUpgradeConfig config) ? config.perStep : 0f;
            return Original(upgrade) + perStep * steps;
        }

        private float ValueNow(LevelUpgrade upgrade)
        {
            return ValueOf(upgrade, _progress.StepsOf(upgrade));
        }

        private float Original(LevelUpgrade upgrade)
        {
            switch (upgrade)
            {
                case LevelUpgrade.SteelPlates: return StartArmour;
                case LevelUpgrade.ShellPower: return _originals.Artillery.damage;
                case LevelUpgrade.FireRate: return _originals.Artillery.shotsPerSecond;
                case LevelUpgrade.TruckCannon: return _originals.Cannon.damage;
                case LevelUpgrade.Engine: return _originals.Vehicle.maxSpeed;
                case LevelUpgrade.QuickDeploy: return _originals.Deployment.deploySeconds;
                case LevelUpgrade.SteadyAim: return _originals.Accuracy.movingAccuracy;
                default: return 0f;
            }
        }

        private void Apply()
        {
            Unit.Artillery.damage = ArtilleryDamage;
            Unit.Artillery.shotsPerSecond = ValueNow(LevelUpgrade.FireRate);
            Unit.Cannon.damage = ValueNow(LevelUpgrade.TruckCannon);

            float speed = ValueNow(LevelUpgrade.Engine);
            float faster = speed / _originals.Vehicle.maxSpeed;
            Unit.Vehicle.maxSpeed = speed;
            Unit.Vehicle.acceleration = _originals.Vehicle.acceleration * faster;
            Unit.Vehicle.braking = _originals.Vehicle.braking * faster;
            Unit.Vehicle.turnDegreesPerSecond = _originals.Vehicle.turnDegreesPerSecond * faster;

            float deploy = ValueNow(LevelUpgrade.QuickDeploy);
            Unit.Deployment.deploySeconds = deploy;
            Unit.Deployment.undeploySeconds =
                _originals.Deployment.undeploySeconds * deploy / _originals.Deployment.deploySeconds;

            float aim = ValueNow(LevelUpgrade.SteadyAim);
            Unit.Accuracy.movingAccuracy = aim;
            Unit.Accuracy.idleAccuracy = Mathf.Max(aim, _originals.Accuracy.idleAccuracy);
        }
    }
}
