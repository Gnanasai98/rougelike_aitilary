using System;
using System.Collections.Generic;
using NUnit.Framework;
using Towline.Accuracy;
using Towline.Combat;
using Towline.Deployment;
using Towline.Flow;
using Towline.Sandbox;
using Towline.Screens;
using Towline.Suspension;
using Towline.Towing;
using Towline.Vehicle;
using UnityEngine;

namespace Towline.Tests
{
    public sealed class ServiceTests
    {
        private const float Step = 0.02f;

        [Test]
        public void Accuracy_ImprovesFromMovingToIdleToDeployed()
        {
            AccuracyConfig config = ScriptableObject.CreateInstance<AccuracyConfig>();
            AccuracyService service = new AccuracyService(config);

            Run(1f, dt => service.Tick(dt, true, false));
            Assert.AreEqual(CombatStance.Moving, service.Stance);
            Assert.AreEqual(config.movingAccuracy, service.Accuracy, 0.001f);
            float movingSpread = service.SpreadDegrees;

            Run(config.idleRampSeconds * 0.5f, dt => service.Tick(dt, false, false));
            Assert.That(service.Accuracy, Is.InRange(config.movingAccuracy + 0.05f, config.idleAccuracy - 0.05f));

            Run(config.idleRampSeconds, dt => service.Tick(dt, false, false));
            Assert.AreEqual(config.idleAccuracy, service.Accuracy, 0.001f);

            Run(1f, dt => service.Tick(dt, false, true));
            Assert.AreEqual(CombatStance.Deployed, service.Stance);
            Assert.AreEqual(1f, service.Accuracy, 0.001f);
            Assert.Less(service.SpreadDegrees, movingSpread * 0.2f);
        }

        [Test]
        public void Accuracy_ForcedStanceAppliesAtOnceAndCanBeCleared()
        {
            AccuracyService service = new AccuracyService(ScriptableObject.CreateInstance<AccuracyConfig>());
            service.ForceStance(CombatStance.Deployed);
            service.Tick(Step, true, false);
            Assert.AreEqual(CombatStance.Deployed, service.Stance);
            Assert.AreEqual(1f, service.Accuracy, 0.001f);

            service.ForceStance(null);
            service.Tick(Step, true, false);
            Assert.AreEqual(CombatStance.Moving, service.Stance);
        }

        [Test]
        public void Deployment_AutomaticPlantsWhenIdleAndPacksUpOnAFreshFullPush()
        {
            DeploymentConfig config = ScriptableObject.CreateInstance<DeploymentConfig>();
            DeploymentService service = new DeploymentService(config) { Mode = DeployMode.Automatic };

            Run(2f, dt => Drive(service, dt, 1f, false, 5f));
            Assert.AreEqual(DeploymentState.Towing, service.State, "Must not plant while driving.");
            Run(2f, dt => Drive(service, dt, 0f, false, 5f));
            Assert.AreEqual(DeploymentState.Towing, service.State, "Must not plant while still rolling.");

            Run(config.idleSecondsToPlant + config.deploySeconds + 0.1f, dt => Drive(service, dt, 0f, false, 0f));
            Assert.AreEqual(DeploymentState.Deployed, service.State);
            Assert.IsTrue(service.LocksMovement);

            Drive(service, Step, config.moveInputToRelease * 0.7f, false, 0f);
            Assert.AreEqual(DeploymentState.Deployed, service.State, "A half push must not pack up.");
            Run(config.undeploySeconds + 0.1f, dt => Drive(service, dt, 1f, false, 0f));
            Assert.AreEqual(DeploymentState.Towing, service.State);
            Assert.IsFalse(service.LocksMovement);
        }

        [Test]
        public void Deployment_PlantingWhileDrivingIsNotCancelledByTheKeysAlreadyHeld()
        {
            DeploymentConfig config = ScriptableObject.CreateInstance<DeploymentConfig>();
            DeploymentService service = new DeploymentService(config) { Mode = DeployMode.Automatic };
            Drive(service, Step, 1f, false, 5f);
            service.Plant();
            Run(config.deploySeconds + 0.1f, dt => Drive(service, dt, 1f, false, 0f));
            Assert.AreEqual(DeploymentState.Deployed, service.State);
        }

        [Test]
        public void Deployment_HoldModeFollowsTheKeyOnly()
        {
            DeploymentConfig config = ScriptableObject.CreateInstance<DeploymentConfig>();
            DeploymentService service = new DeploymentService(config) { Mode = DeployMode.Hold };

            Run(3f, dt => Drive(service, dt, 0f, false, 0f));
            Assert.AreEqual(DeploymentState.Towing, service.State, "Standing still must not plant in hold mode.");
            Run(config.deploySeconds + 0.1f, dt => Drive(service, dt, 1f, true, 0f));
            Assert.AreEqual(DeploymentState.Deployed, service.State);
            Run(1f, dt => Drive(service, dt, 1f, true, 0f));
            Assert.AreEqual(DeploymentState.Deployed, service.State, "Stays planted for as long as the key is held.");
            Run(config.undeploySeconds + 0.1f, dt => Drive(service, dt, 0f, false, 0f));
            Assert.AreEqual(DeploymentState.Towing, service.State);
        }

        [Test]
        public void Round_ScoresKillsAddsWavesAndEndsWhenTheTimerRunsOut()
        {
            RoundConfig config = ScriptableObject.CreateInstance<RoundConfig>();
            RoundService round = new RoundService(config);
            int waves = 1;
            RoundOutcome? outcome = null;
            round.WaveStarted += wave => waves = wave;
            round.Ended += result => outcome = result;

            round.ReportKill(SandboxTargetType.MovingTank);
            Assert.AreEqual(0, round.Score, "Nothing counts before the round begins.");
            round.Begin();
            round.ReportKill(SandboxTargetType.MovingTank);
            round.ReportKill(SandboxTargetType.MovingPlane);
            Assert.AreEqual(config.tankPoints + config.planePoints, round.Score);
            Assert.AreEqual(2, round.Kills);

            Run(config.roundSeconds - 1f, round.Tick);
            Assert.AreEqual(Mathf.CeilToInt(config.roundSeconds / config.secondsPerWave), waves);
            Assert.IsNull(outcome);
            Run(1.5f, round.Tick);
            Assert.AreEqual(RoundOutcome.Extracted, outcome);
        }

        [Test]
        public void Flow_GoesFromHomeThroughPlayAndPauseToTheResultAndKeepsTheBestScore()
        {
            RoundConfig config = ScriptableObject.CreateInstance<RoundConfig>();
            RoundService round = new RoundService(config);
            int best = 120;
            GameFlowService flow = new GameFlowService(round, () => best, score => best = score);
            Assert.AreEqual(GameState.Splash, flow.State);
            flow.Pause();
            Assert.AreEqual(GameState.Splash, flow.State);
            flow.GoHome();
            flow.Play();
            flow.Pause();
            Assert.AreEqual(GameState.Paused, flow.State);
            flow.Resume();
            round.ReportKill(SandboxTargetType.MovingPlane);
            round.ReportUnitLost();
            Assert.AreEqual(GameState.Result, flow.State);
            Assert.AreEqual(RoundOutcome.Destroyed, flow.Result.Outcome);
            Assert.IsTrue(flow.Result.IsNewBest);
            Assert.AreEqual(config.planePoints, best);

            flow.Play();
            Assert.AreEqual(0, round.Score);
            round.ReportUnitLost();
            Assert.IsFalse(flow.Result.IsNewBest);
            Assert.AreEqual(config.planePoints, best);
        }

        [Test]
        public void EnemyTank_FindsTheOnlyWayThroughWallsAndDeadEnds()
        {
            // Two long walls with their gaps at opposite ends, and a pocket that opens toward the tank.
            Func<Vector3, bool> wall = spot =>
                (Mathf.Abs(spot.z - 20f) < 3f && spot.x < 39f)
                || (Mathf.Abs(spot.z - 36f) < 3f && spot.x > -39f)
                || (Mathf.Abs(spot.x) > 7f && Mathf.Abs(spot.x) < 13f && spot.z > 5f && spot.z < 20f);
            Vector3 player = new Vector3(0f, 0f, 60f);
            TankMovementService tank = Tank(Vector3.zero, wall, player, _ => false, () => true);
            Run(180f, dt =>
            {
                tank.Tick(dt, player);
                Assert.IsFalse(wall(tank.Position), $"drove into a wall at {tank.Position}");
            });
            Assert.Less(Vector3.Distance(tank.Position, player), 14f);
        }

        [Test]
        public void EnemyTank_KeepsComingUntilItHasAClearShot()
        {
            Vector3 player = new Vector3(0f, 0f, 30f);
            bool clear = false;
            TankMovementService tank = Tank(Vector3.zero, _ => false, player, _ => false, () => clear);
            Run(11f, dt => tank.Tick(dt, player));
            Assert.Less(Vector3.Distance(tank.Position, player), 9f);
            clear = true;
            Run(0.5f, dt => tank.Tick(dt, player));
            Assert.AreEqual(Vector3.zero, tank.Velocity);
        }

        [Test]
        public void EnemyTank_GetsPastAnotherOneThatBlocksTheOnlyWay()
        {
            Func<Vector3, bool> wall = spot => Mathf.Abs(spot.z - 20f) < 6f && Mathf.Abs(spot.x) > 1f;
            Vector3 player = new Vector3(0f, 0f, 60f);
            TankMovementService tank = Tank(
                Vector3.zero, wall, player, spot => Vector3.Distance(spot, new Vector3(0f, 0f, 20f)) < 3f, () => true);
            Run(60f, dt => tank.Tick(dt, player));
            Assert.Less(Vector3.Distance(tank.Position, player), 14f);
        }

        [Test]
        public void Routes_KnowWhichPlacesAreCutOff()
        {
            // A closed ring of wall round one corner of the map.
            RouteService routes = new RouteService(98f, spot => Mathf.Abs((spot - new Vector3(60f, 0f, 60f)).magnitude - 12f) < 3f);
            routes.SetGoal(Vector3.zero);
            Assert.IsTrue(routes.CanReachGoal(new Vector3(-90f, 0f, 90f)));
            Assert.IsFalse(routes.CanReachGoal(new Vector3(60f, 0f, 60f)));
            Assert.IsTrue(routes.CanReachGoal(routes.NearestReachable(new Vector3(60f, 0f, 60f))));
        }

        [Test]
        public void EnemyPlane_AttacksAgainAndAgainWhereverThePlayerGoes()
        {
            SandboxConfig config = ScriptableObject.CreateInstance<SandboxConfig>();
            PlaneMovementService plane = new PlaneMovementService(new Vector3(60f, 13f, -50f), 0f, config, 1f);
            Vector3 player = Vector3.zero;
            int passes = 0;
            bool near = false;
            Run(60f, dt =>
            {
                player += Vector3.right * 4f * dt;
                plane.Tick(dt, player);
                Vector3 offset = plane.Position - player;
                offset.y = 0f;
                passes += offset.magnitude < 12f && !near ? 1 : 0;
                near = offset.magnitude < 20f && (near || offset.magnitude < 12f);
            });
            Assert.GreaterOrEqual(passes, 4);
        }

        [Test]
        public void EnemyGun_FiresWholeBurstsOnlyWithThePlayerInSight()
        {
            WeaponConfig weapon = ScriptableObject.CreateInstance<WeaponConfig>();
            EnemyGunService gun = new EnemyGunService(weapon, 4, 2f, () => 0f);
            int shots = 0;
            Run(5f, dt => shots += gun.Tick(dt, false, true) ? 1 : 0);
            Assert.AreEqual(0, shots);
            shots += gun.Tick(Step, true, true) ? 1 : 0;
            Run(1f, dt => shots += gun.Tick(dt, false, true) ? 1 : 0);
            Assert.AreEqual(4, shots);
        }

        [Test]
        public void EnemyGun_HoldsFireOffScreenAndGivesTimeToReact()
        {
            WeaponConfig weapon = ScriptableObject.CreateInstance<WeaponConfig>();
            EnemyGunService gun = new EnemyGunService(weapon, 4, 2f, () => 0f);
            int shots = 0;
            Run(10f, dt => shots += gun.Tick(dt, true, false) ? 1 : 0);
            Run(0.4f, dt => shots += gun.Tick(dt, true, true) ? 1 : 0);
            Assert.AreEqual(0, shots);
            Run(0.3f, dt => shots += gun.Tick(dt, true, true) ? 1 : 0);
            Assert.Greater(shots, 0);

            int before = shots;
            Run(5f, dt => shots += gun.Tick(dt, true, false) ? 1 : 0);
            Assert.AreEqual(before, shots, "a burst stops when the enemy leaves the screen");
        }

        [Test]
        public void EnemyArrow_OpensBroaderAsTheEnemyComesCloserAndStaysOnScreen()
        {
            EnemyArrowService arrows = new EnemyArrowService(ScriptableObject.CreateInstance<EnemyArrowConfig>());
            float last = 0f;
            for (float distance = 80f; distance >= 20f; distance -= 10f)
            {
                float degrees = arrows.Degrees(arrows.Closeness(distance));
                Assert.Greater(degrees, last);
                last = degrees;
            }

            Vector2 screen = new Vector2(1280f, 720f);
            for (int i = 0; i < 360; i++)
            {
                Vector2 point = arrows.EdgePoint(i * Mathf.Deg2Rad, screen);
                Assert.Less(Mathf.Abs(point.x), 640f);
                Assert.Less(Mathf.Abs(point.y), 360f);
                Assert.Greater(point.magnitude, 250f);
            }

            Assert.AreEqual(0f, arrows.Alpha(1f, 0.9f), "nothing is drawn for an enemy on the screen");
            Assert.AreEqual(1f, arrows.Alpha(1f, 1.5f), 0.001f);
        }

        [Test]
        public void Vehicle_AcceleratesTurnsAndStopsWhenLocked()
        {
            VehicleConfig config = ScriptableObject.CreateInstance<VehicleConfig>();
            VehicleService service = new VehicleService(config);

            Run(4f, dt => service.Tick(dt, Vector3.right));
            Assert.AreEqual(config.maxSpeed, service.Speed, 0.05f);
            Assert.AreEqual(90f, service.Heading, 0.5f);

            service.MovementLocked = true;
            Run(1f, dt => service.Tick(dt, Vector3.right));
            Assert.AreEqual(0f, service.Speed);
            Assert.IsFalse(service.IsMoving);
        }

        [Test]
        public void Towing_KeepsDrawbarLengthAndLimitsJackknife()
        {
            TowingConfig config = ScriptableObject.CreateInstance<TowingConfig>();
            TowingService service = new TowingService(config);
            service.Reset(Vector3.zero, Vector3.forward);

            Vector3 hitch = Vector3.zero;
            for (int i = 0; i < 200; i++)
            {
                hitch += Vector3.right * 0.1f;
                service.Follow(hitch, Vector3.right);
                Assert.AreEqual(config.drawbarLength, Vector3.Distance(hitch, service.AxlePosition), 0.001f);
                Assert.LessOrEqual(Vector3.Angle(Vector3.right, service.Forward), config.maxHitchAngle + 0.1f);
            }

            Assert.Less(Vector3.Angle(Vector3.right, service.Forward), 2f);
        }

        [Test]
        public void Weapon_SpreadStaysInsideTheConeAndFireRateFollowsAccuracy()
        {
            System.Random random = new System.Random(7);
            AccuracyService accuracy = new AccuracyService(ScriptableObject.CreateInstance<AccuracyConfig>());
            WeaponConfig config = ScriptableObject.CreateInstance<WeaponConfig>();
            config.usesAccuracySystem = true;
            WeaponService weapon = new WeaponService(config, accuracy, () => (float)random.NextDouble());

            accuracy.ForceStance(CombatStance.Moving);
            float widest = 0f;
            for (int i = 0; i < 300; i++)
            {
                widest = Mathf.Max(widest, Vector3.Angle(Vector3.forward, weapon.ApplySpread(Vector3.forward)));
            }

            Assert.LessOrEqual(widest, weapon.SpreadDegrees + 0.01f);
            Assert.Greater(widest, weapon.SpreadDegrees * 0.8f);

            int movingShots = CountShots(weapon);
            accuracy.ForceStance(CombatStance.Deployed);
            Assert.Greater(CountShots(weapon), movingShots * 1.5f);
        }

        [Test]
        public void Weapon_AlternatesBarrels()
        {
            WeaponService weapon = new WeaponService(
                ScriptableObject.CreateInstance<WeaponConfig>(), null, () => 0f);
            weapon.TryFire(1f, true, 2, out int first);
            weapon.TryFire(1f, true, 2, out int second);
            Assert.AreNotEqual(first, second);
        }

        [Test]
        public void Aiming_LeadsMovingTargets()
        {
            Vector3 target = new Vector3(0f, 8f, 20f);
            Vector3 velocity = new Vector3(11f, 0f, 0f);
            Vector3 point = AimingService.PredictIntercept(Vector3.zero, target, velocity, 70f);
            float time = point.magnitude / 70f;
            Assert.Less(Vector3.Distance(point, target + velocity * time), 0.05f);
        }

        [Test]
        public void Aiming_ShootsThePlayersWayAndOnlyHelpsALittle()
        {
            Vector3 view = new Vector3(0f, 45f, -40f);
            TargetRegistryService registry = new TargetRegistryService();
            AimingService service = new AimingService(registry);
            AimRequest request = new AimRequest
            {
                Direction = Vector3.forward,
                ViewPosition = view,
                Preferred = TargetKind.Air,
                ProjectileSpeed = 70f,
                Range = 90f
            };

            AimResult empty = service.SolveDirection(request);
            Assert.IsNull(empty.Target);
            Assert.AreEqual(0f, Vector3.Distance(empty.Point, new Vector3(0f, 0f, 90f)), 0.01f, "level, to the full range");

            // Straight up the player's line on screen: the shell climbs to the plane.
            FakeTarget plane = new FakeTarget(TargetKind.Air, new Vector3(0f, 12f, 30f));
            registry.Add(plane);
            Assert.Less(Vector3.Distance(service.SolveDirection(request).Point, plane.Position), 0.05f);

            // A little beside the line: bent by three degrees at most. Farther beside it: left alone.
            registry.Remove(plane);
            FakeTarget beside = new FakeTarget(TargetKind.Ground, new Vector3(5f, 0f, 30f));
            registry.Add(beside);
            Vector3 helped = service.SolveDirection(request).Point;
            Assert.AreEqual(3f, Vector3.Angle(helped, Vector3.forward), 0.1f);
            registry.Remove(beside);
            registry.Add(new FakeTarget(TargetKind.Air, new Vector3(20f, 12f, 30f)));
            registry.Add(new FakeTarget(TargetKind.Ground, new Vector3(0f, 0f, -10f)));
            Assert.IsNull(service.SolveDirection(request).Target);
        }

        [Test]
        public void Aiming_CannonTakesTheNearestGroundTargetItCanSee()
        {
            TargetRegistryService registry = new TargetRegistryService();
            FakeTarget near = new FakeTarget(TargetKind.Ground, new Vector3(0f, 1f, 8f));
            FakeTarget far = new FakeTarget(TargetKind.Ground, new Vector3(0f, 1f, 20f));
            registry.Add(far);
            registry.Add(near);
            registry.Add(new FakeTarget(TargetKind.Air, new Vector3(0f, 4f, 2f)));
            AimRequest request = new AimRequest
            {
                Direction = Vector3.forward, Preferred = TargetKind.Ground, ProjectileSpeed = 55f, Range = 60f
            };

            AimingService service = new AimingService(registry);
            Assert.AreSame(near, service.SolveNearest(request).Target);
            request.CanSee = point => point.z > 10f;
            Assert.AreSame(far, service.SolveNearest(request).Target);
        }

        [Test]
        public void Spawner_RespawnsAfterDelayAndIgnoresTargetsFromBeforeAReset()
        {
            SandboxConfig config = ScriptableObject.CreateInstance<SandboxConfig>();
            FakeFactory factory = new FakeFactory();
            System.Random random = new System.Random(3);
            TargetSpawnerService spawner =
                new TargetSpawnerService(factory, config, () => (float)random.NextDouble());

            spawner.SpawnDefaults(Vector3.zero);
            int total = spawner.AliveCount;
            Action firstDestroyed = factory.Created[0];
            firstDestroyed();
            Assert.AreEqual(total - 1, spawner.AliveCount);
            Run(config.respawnSeconds + 0.1f, dt => spawner.Tick(dt, Vector3.zero));
            Assert.AreEqual(total, spawner.AliveCount);

            Action old = factory.Created[1];
            spawner.Restart(Vector3.zero);
            old();
            Assert.AreEqual(total, spawner.AliveCount);
            Assert.AreEqual(0, spawner.DestroyedCount);
        }

        [Test]
        public void Suspension_LeansIntoTurnsAndSettlesLevel()
        {
            SuspensionConfig config = ScriptableObject.CreateInstance<SuspensionConfig>();
            SuspensionService service = new SuspensionService(config);

            Run(2f, dt => service.Tick(dt, new SuspensionMotion { Speed = 8f, TurnRate = 90f }));
            Assert.AreEqual(-config.turnLean, service.Roll, 0.1f, "A right turn lowers the right side.");

            service.Recoil(Vector3.forward, 0.5f);
            service.Tick(Step, default);
            Assert.Less(service.Pitch, 0f, "Firing forward lifts the nose.");

            Run(4f, dt => service.Tick(dt, default));
            Assert.AreEqual(0f, service.Roll, 0.05f);
            Assert.AreEqual(0f, service.Pitch, 0.05f);
        }

        private static int CountShots(WeaponService weapon)
        {
            int shots = 0;
            Run(5f, dt => shots += weapon.TryFire(dt, true, 2, out _) ? 1 : 0);
            return shots;
        }

        private static void Drive(DeploymentService service, float deltaTime, float move, bool held, float speed)
        {
            service.ReportInput(move, held);
            service.Tick(deltaTime, speed);
        }

        private static void Run(float seconds, Action<float> tick)
        {
            for (float time = 0f; time < seconds; time += Step)
            {
                tick(Step);
            }
        }

        private sealed class FakeTarget : ITarget
        {
            public FakeTarget(TargetKind kind, Vector3 position)
            {
                Kind = kind;
                Position = position;
            }

            public TargetKind Kind { get; }
            public Vector3 Position { get; }
            public Vector3 Velocity => Vector3.zero;
            public bool IsAlive => true;
            public bool IsArmed => true;
        }

        private static TankMovementService Tank(
            Vector3 start, Func<Vector3, bool> wall, Vector3 player, Func<Vector3, bool> occupied, Func<bool> clearShot)
        {
            RouteService routes = new RouteService(98f, wall);
            routes.SetGoal(player);
            return new TankMovementService(
                start, Vector3.forward, ScriptableObject.CreateInstance<SandboxConfig>(), routes, occupied, clearShot);
        }

        private sealed class FakeFactory : ITargetFactory
        {
            public List<Action> Created { get; } = new List<Action>();

            public bool IsFree(SandboxTargetType type, Vector3 position)
            {
                return true;
            }

            public void Create(SandboxTargetType type, Vector3 position, Action onDestroyed)
            {
                Created.Add(onDestroyed);
            }

            public void DestroyAll()
            {
            }
        }
    }
}
