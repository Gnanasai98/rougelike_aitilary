using System.Collections;
using System.Linq;
using NUnit.Framework;
using Towline.Accuracy;
using Towline.Combat;
using Towline.Core;
using Towline.Deployment;
using Towline.Flow;
using Towline.Sandbox;
using Towline.Settings;
using Towline.Towing;
using Towline.Vehicle;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Towline.Tests
{
    /// <summary>Drives the real sandbox scene through the same input service the player uses.</summary>
    public sealed class SandboxPlayTests
    {
        private IPlayerInputService _input;
        private IGameSettingsService _settings;
        private GameFlowService _flow;
        private DeployMode _chosenMode;

        [UnitySetUp]
        public IEnumerator LoadSandbox()
        {
            yield return SceneManager.LoadSceneAsync("Sandbox");
            yield return null;
            _input = ServiceLocator.Get<IPlayerInputService>();
            _flow = ServiceLocator.Get<GameFlowService>();
            _settings = ServiceLocator.Get<IGameSettingsService>();
            _chosenMode = _settings.DeployMode;
            _settings.DeployMode = DeployMode.Automatic;
            _flow.Play();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator RestoreSettings()
        {
            _settings.DeployMode = _chosenMode;
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator DrivesWithTheTrailerFollowing()
        {
            Transform vehicle = Object.FindObjectOfType<VehicleComponent>().transform;
            Transform trailer = Object.FindObjectOfType<TowingComponent>().transform;
            Vector3 vehicleStart = vehicle.position;
            Vector3 trailerStart = trailer.position;

            _input.SetTouchMove(Vector2.right);
            yield return new WaitForSeconds(1.5f);
            yield return new WaitForEndOfFrame();

            Assert.Greater(Vector3.Distance(vehicleStart, vehicle.position), 4f);
            Assert.Greater(Vector3.Distance(trailerStart, trailer.position), 2f);
            Assert.That(Vector3.Distance(vehicle.position, trailer.position), Is.InRange(3f, 7f));
            Assert.AreEqual(CombatStance.Moving, ServiceLocator.Get<IAccuracyService>().Stance);
        }

        [UnityTest]
        public IEnumerator StoppingPlantsTheGunAndDrivingPacksItUp()
        {
            Transform vehicle = Object.FindObjectOfType<VehicleComponent>().transform;
            _input.SetTouchMove(Vector2.up);
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(DeploymentState.Towing, ServiceLocator.Get<IDeploymentService>().State);
            _input.SetTouchMove(Vector2.zero);
            yield return new WaitForSeconds(3f);
            Assert.AreEqual(DeploymentState.Deployed, ServiceLocator.Get<IDeploymentService>().State);
            Assert.AreEqual(1f, ServiceLocator.Get<IAccuracyService>().Accuracy, 0.01f);

            Vector3 planted = vehicle.position;
            _input.SetTouchMove(Vector2.up);
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(DeploymentState.Towing, ServiceLocator.Get<IDeploymentService>().State);
            Assert.Greater(Vector3.Distance(planted, vehicle.position), 0.5f);
        }

        [UnityTest]
        public IEnumerator DeployedGunShootsDownAircraft()
        {
            WeaponComponent gun = FindArtillery();
            TargetSpawnerService spawner = ServiceLocator.Get<TargetSpawnerService>();
            for (float time = 0f; time < 12f && spawner.DestroyedCount == 0; time += Time.deltaTime)
            {
                ITarget nearest = ServiceLocator.Get<ITargetRegistryService>().Targets
                    .Where(item => item.Kind == TargetKind.Air)
                    .OrderBy(item => Vector3.Distance(item.Position, gun.Origin)).FirstOrDefault();
                if (nearest != null)
                {
                    _input.SetTouchAim(OnScreen(gun.Origin, nearest.Position), true);
                }

                yield return null;
            }

            Assert.Greater(spawner.DestroyedCount, 0);
        }

        [UnityTest]
        public IEnumerator ArtilleryShootsTheWayTheStickPointsWithNothingThere()
        {
            WeaponComponent gun = FindArtillery();
            ServiceLocator.Get<TargetSpawnerService>().Clear();
            foreach (Vector2 way in new[] { Vector2.right, new Vector2(-1f, 1f).normalized, Vector2.down })
            {
                _input.SetTouchAim(way, true);
                yield return new WaitForSeconds(2.5f);
                Vector2 shown = OnScreen(gun.Origin, gun.Origin + gun.BarrelDirection * 15f);
                Assert.Less(Vector2.Angle(way, shown), 1.5f);
                Assert.Greater(ServiceLocator.Get<IProjectilePool>().ActiveCount, 0);
            }
        }

        [UnityTest]
        public IEnumerator CannonFindsAndShootsGroundTargetsByItself()
        {
            Object.FindObjectOfType<SandboxController>().Spawn(SandboxTargetType.MovingTank);
            bool damaged = false;
            for (float time = 0f; time < 20f && !damaged; time += Time.deltaTime)
            {
                yield return null;
                damaged = ServiceLocator.Get<TargetSpawnerService>().DestroyedCount > 0
                    || Object.FindObjectsOfType<HealthComponent>().Any(item => !item.IsPlayer && item.Health.Fraction < 1f);
            }

            Assert.IsTrue(damaged);
        }

        [UnityTest]
        public IEnumerator ResetReturnsTheVehicleAndClearsShells()
        {
            Transform vehicle = Object.FindObjectOfType<VehicleComponent>().transform;
            Vector3 start = vehicle.position;
            _input.SetTouchMove(Vector2.up);
            _input.SetTouchAim(Vector2.up, true);
            yield return new WaitForSeconds(1f);
            _input.SetTouchMove(Vector2.zero);
            _input.SetTouchAim(Vector2.zero, false);

            Object.FindObjectOfType<SandboxController>().ResetSandbox();
            Assert.AreEqual(0, ServiceLocator.Get<IProjectilePool>().ActiveCount);
            Assert.Less(Vector3.Distance(start, vehicle.position), 0.05f);
            yield return new WaitForSeconds(0.3f);
            Assert.Less(Vector3.Distance(start, vehicle.position), 0.15f);
        }

        [UnityTest]
        public IEnumerator HoldModePlantsOnlyWhileTheKeyIsHeld()
        {
            IDeploymentService deployment = ServiceLocator.Get<IDeploymentService>();
            _settings.DeployMode = DeployMode.Hold;
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(DeploymentState.Towing, deployment.State);
            _input.SetDeployHeld(true);
            yield return new WaitForSeconds(1.3f);
            Assert.AreEqual(DeploymentState.Deployed, deployment.State);
            _input.SetDeployHeld(false);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(DeploymentState.Towing, deployment.State);
        }

        [UnityTest]
        public IEnumerator ClimbsTheRampStandingOnTheSlope()
        {
            Rigidbody vehicle = Object.FindObjectOfType<VehicleComponent>().GetComponent<Rigidbody>();
            float steepest = 0f;
            float highest = 0f;

            // The camera looks north-east, so west is down and left.
            _input.SetTouchMove(new Vector2(-1f, -1f));
            for (float time = 0f; time < 8f && highest < 3.5f; time += Time.deltaTime)
            {
                yield return null;
                steepest = Mathf.Max(steepest, Vector3.Angle(vehicle.transform.up, Vector3.up));
                highest = Mathf.Max(highest, vehicle.position.y);
                float ground = ServiceLocator.Get<IGroundService>().HeightAt(vehicle.position);
                Assert.AreEqual(ground, vehicle.position.y, 0.6f);
            }

            Assert.Greater(highest, 3.5f);
            Assert.Greater(steepest, 5f);
        }

        [UnityTest]
        public IEnumerator LosingAllArmourShowsTheResult()
        {
            HealthComponent unit = Object.FindObjectsOfType<HealthComponent>().Single(item => item.IsPlayer);
            unit.ApplyDamage(10000f);
            yield return new WaitForSecondsRealtime(2f);
            Assert.AreEqual(GameState.Result, _flow.State);
            Assert.AreEqual(RoundOutcome.Destroyed, _flow.Result.Outcome);
            _flow.GoHome();
            yield return null;
            Assert.AreEqual(GameState.Home, _flow.State);
            Assert.AreEqual(0, ServiceLocator.Get<TargetSpawnerService>().AliveCount);
        }

        private static WeaponComponent FindArtillery()
        {
            return Object.FindObjectsOfType<WeaponComponent>().Single(item => item.Weapon.Config.usesAccuracySystem);
        }

        /// <summary>The direction on screen from one place to another.</summary>
        private static Vector2 OnScreen(Vector3 from, Vector3 to)
        {
            Camera camera = Camera.main;
            return ((Vector2)(camera.WorldToScreenPoint(to) - camera.WorldToScreenPoint(from))).normalized;
        }
    }
}
