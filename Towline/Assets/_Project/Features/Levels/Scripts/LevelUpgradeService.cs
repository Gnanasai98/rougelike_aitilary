using Towline.Accuracy;
using Towline.Combat;
using Towline.Deployment;
using UnityEngine;

namespace Towline.Levels
{
    /// <summary>Works out the unit's numbers from the originals and the upgrades the player owns.</summary>
    public sealed class LevelUpgradeService
    {
        private const float FasterDeploy = 1.15f;
        private const float IdleAccuracyGain = 0.12f;
        private const float CannonGain = 1.35f;
        private const float FasterRamp = 2f;

        private readonly LevelProgressService _progress;
        private readonly DeploymentConfig _deployment;
        private readonly AccuracyConfig _accuracy;
        private readonly WeaponConfig _cannon;

        public LevelUpgradeService(
            LevelProgressService progress, DeploymentConfig deployment, AccuracyConfig accuracy, WeaponConfig cannon)
        {
            _progress = progress;
            _deployment = deployment;
            _accuracy = accuracy;
            _cannon = cannon;
            Deployment = UnityEngine.Object.Instantiate(deployment);
            Accuracy = UnityEngine.Object.Instantiate(accuracy);
            Cannon = UnityEngine.Object.Instantiate(cannon);
            progress.Changed += Apply;
            Apply();
        }

        /// <summary>Copies in use by the unit. They change in place when an upgrade is earned.</summary>
        public DeploymentConfig Deployment { get; }
        public AccuracyConfig Accuracy { get; }
        public WeaponConfig Cannon { get; }

        public static string NameOf(LevelUpgrade upgrade)
        {
            switch (upgrade)
            {
                case LevelUpgrade.FasterDeploy: return "FASTER DEPLOY I";
                case LevelUpgrade.BetterIdleAccuracy: return "STEADY AIM";
                case LevelUpgrade.StrongerCannon: return "STRONGER CANNON";
                case LevelUpgrade.DesertPaint: return "DESERT PAINT";
                default: return "OUTRIGGER REINFORCEMENT";
            }
        }

        public static string EffectOf(LevelUpgrade upgrade)
        {
            switch (upgrade)
            {
                case LevelUpgrade.FasterDeploy: return "The gun plants 15% faster";
                case LevelUpgrade.BetterIdleAccuracy: return "Better aim when stopped but not planted";
                case LevelUpgrade.StrongerCannon: return "The truck's cannon hits 35% harder";
                case LevelUpgrade.DesertPaint: return "New look for your truck and gun";
                default: return "Full accuracy sooner after planting";
            }
        }

        private void Apply()
        {
            Deployment.deploySeconds =
                _deployment.deploySeconds / (_progress.Has(LevelUpgrade.FasterDeploy) ? FasterDeploy : 1f);
            Accuracy.idleAccuracy = Mathf.Min(1f,
                _accuracy.idleAccuracy + (_progress.Has(LevelUpgrade.BetterIdleAccuracy) ? IdleAccuracyGain : 0f));
            Accuracy.deployedRampSeconds =
                _accuracy.deployedRampSeconds / (_progress.Has(LevelUpgrade.OutriggerReinforcement) ? FasterRamp : 1f);
            Cannon.damage = _cannon.damage * (_progress.Has(LevelUpgrade.StrongerCannon) ? CannonGain : 1f);
        }
    }
}
