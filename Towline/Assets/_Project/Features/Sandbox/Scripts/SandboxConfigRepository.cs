using System;
using Towline.Accuracy;
using Towline.Combat;
using Towline.Deployment;
using Towline.Flow;
using Towline.Towing;
using Towline.Vehicle;
using UnityEngine;

namespace Towline.Sandbox
{
    /// <summary>Read access to the tuning assets. Edit the assets in the Inspector to change how the game feels.</summary>
    [Serializable]
    public sealed class SandboxConfigRepository
    {
        [SerializeField] private VehicleConfig vehicle;
        [SerializeField] private TowingConfig towing;
        [SerializeField] private AccuracyConfig accuracy;
        [SerializeField] private DeploymentConfig deployment;
        [SerializeField] private WeaponConfig antiAirGun;
        [SerializeField] private WeaponConfig groundCannon;
        [SerializeField] private WeaponConfig enemyTankGun;
        [SerializeField] private WeaponConfig enemyPlaneGun;
        [SerializeField] private SandboxConfig sandbox;
        [SerializeField] private RoundConfig round;

        public VehicleConfig Vehicle => vehicle;
        public TowingConfig Towing => towing;
        public AccuracyConfig Accuracy => accuracy;
        public DeploymentConfig Deployment => deployment;
        public WeaponConfig AntiAirGun => antiAirGun;
        public WeaponConfig GroundCannon => groundCannon;
        public WeaponConfig EnemyTankGun => enemyTankGun;
        public WeaponConfig EnemyPlaneGun => enemyPlaneGun;
        public SandboxConfig Sandbox => sandbox;
        public RoundConfig Round => round;
    }
}
