using System.Collections;
using System.Collections.Generic;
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
            Time.maximumDeltaTime = 1f / 3f;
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

        [UnityTest]
        public IEnumerator EveryEnemyTankOnTheMapReachesThePlayer()
        {
            StopThePlayerFiring();
            ServiceLocator.Get<TargetSpawnerService>().Clear();
            yield return null;
            IRouteService routes = ServiceLocator.Get<IRouteService>();
            Transform vehicle = Object.FindObjectOfType<VehicleComponent>().transform;
            TargetFactoryComponent factory = Object.FindObjectOfType<TargetFactoryComponent>();

            // One tank every 28 m over the whole island: hilltops, both river banks, woods, farm and town.
            List<TargetDummyComponent> tanks = new List<TargetDummyComponent>();
            for (float x = -98f; x <= 98f; x += 28f)
            {
                for (float z = -98f; z <= 98f; z += 28f)
                {
                    Vector3 start = routes.NearestReachable(new Vector3(x, 0f, z));
                    Assert.Less(Vector3.Distance(start, new Vector3(x, 0f, z)), 16f, "a part of the island is cut off");
                    factory.Create(SandboxTargetType.MovingTank, start, () => { });
                }
            }

            tanks.AddRange(Object.FindObjectsOfType<TargetDummyComponent>().Where(item => item.IsArmed));
            Dictionary<TargetDummyComponent, Vector3> starts = tanks.ToDictionary(item => item, item => item.Position);
            HashSet<TargetDummyComponent> arrived = new HashSet<TargetDummyComponent>();
            float slowest = 0f;
            Hurry();
            for (float time = 0f; time < 150f && arrived.Count < tanks.Count; time += Time.deltaTime)
            {
                yield return null;
                foreach (TargetDummyComponent tank in tanks.Where(item => !arrived.Contains(item)))
                {
                    if (Vector3.Distance(tank.Position, vehicle.position) < 20f)
                    {
                        arrived.Add(tank);
                        slowest = time;
                    }
                }
            }

            string missing = string.Join(", ", tanks.Where(item => !arrived.Contains(item))
                .Select(item => $"{starts[item]} now at {item.Position}"));
            Debug.Log($"Towline routes: {arrived.Count} of {tanks.Count} tanks arrived, the last after {slowest:0} s. {missing}");
            Assert.IsEmpty(missing);
        }

        [UnityTest]
        public IEnumerator EnemiesOfEveryWaveKeepAttackingAPlayerWhoMovesAbout()
        {
            StopThePlayerFiring();
            Transform vehicle = Object.FindObjectOfType<VehicleComponent>().transform;
            RoundService round = ServiceLocator.Get<RoundService>();
            HashSet<TargetDummyComponent> met = new HashSet<TargetDummyComponent>();
            HashSet<TargetDummyComponent> attacked = new HashSet<TargetDummyComponent>();
            Dictionary<TargetDummyComponent, (Vector3 place, float time)> rest =
                new Dictionary<TargetDummyComponent, (Vector3, float)>();
            List<string> stuck = new List<string>();
            Hurry();
            while (round.SecondsPlayed < 118f)
            {
                // Over the western hill, back through town, then a stand for the last two waves.
                float now = round.SecondsPlayed;
                _input.SetTouchMove(now < 12f ? new Vector2(-1f, -1f) : now < 35f ? new Vector2(1f, 1f) : Vector2.zero);
                yield return null;
                foreach (TargetDummyComponent enemy in Object.FindObjectsOfType<TargetDummyComponent>().Where(item => item.IsArmed))
                {
                    met.Add(enemy);
                    if (Vector3.Distance(enemy.Position, vehicle.position) < 22f)
                    {
                        attacked.Add(enemy);
                        rest.Remove(enemy);
                    }
                    else if (!rest.TryGetValue(enemy, out (Vector3 place, float time) last)
                        || Vector3.Distance(last.place, enemy.Position) > 3f)
                    {
                        rest[enemy] = (enemy.Position, now);
                    }
                    else if (now - last.time > 10f)
                    {
                        stuck.Add($"{enemy.name} at {enemy.Position}");
                        rest[enemy] = (enemy.Position, now);
                    }
                }
            }

            string late = string.Join(", ", met.Where(item => !attacked.Contains(item)).Select(item => $"{item.name} at {item.Position}"));
            Debug.Log($"Towline waves: wave {round.Wave}, {attacked.Count} of {met.Count} enemies came to {vehicle.position}. "
                + $"Late: {late}. Stuck: {string.Join(", ", stuck)}");
            Assert.AreEqual(4, round.Wave);
            Assert.IsEmpty(stuck);
            Assert.IsEmpty(late);
        }

        /// <summary>Leaves the enemies alone and the unit unbreakable, to watch where they drive.</summary>
        [UnityTest]
        public IEnumerator PlanesFlyOnAfterAPause()
        {
            StopThePlayerFiring();
            Object.FindObjectOfType<SandboxController>().Spawn(SandboxTargetType.MovingPlane);
            yield return new WaitForSeconds(0.5f);
            _flow.Pause();
            yield return new WaitForSecondsRealtime(0.3f);
            _flow.Resume();
            yield return new WaitForSeconds(0.5f);
            foreach (TargetDummyComponent enemy in Object.FindObjectsOfType<TargetDummyComponent>())
            {
                Quaternion rotation = enemy.transform.rotation;
                Assert.AreEqual(1f, Quaternion.Dot(rotation, rotation), 0.01f, enemy.name + " lost its rotation");
            }
        }

        private static void StopThePlayerFiring()
        {
            foreach (WeaponComponent weapon in Object.FindObjectsOfType<WeaponComponent>())
            {
                weapon.enabled = false;
            }

            Object.FindObjectsOfType<HealthComponent>().Single(item => item.IsPlayer).Health.Restore(1000000f);
        }

        private static void Hurry()
        {
            Time.timeScale = 4f;
            Time.maximumDeltaTime = 0.1f;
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
