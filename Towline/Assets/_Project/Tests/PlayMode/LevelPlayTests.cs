using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Towline.Accuracy;
using Towline.Combat;
using Towline.Core;
using Towline.Deployment;
using Towline.Levels;
using Towline.Sandbox;
using Towline.Settings;
using Towline.Vehicle;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Towline.Tests
{
    /// <summary>
    /// Plays the real levels scene through the player's own input. The saved progress of whoever works on the game is
    /// put back afterwards.
    /// </summary>
    public sealed class LevelPlayTests
    {
        private const int EveryUpgrade = 31;
        private static readonly string[] SavedKeys =
        {
            "levels.reached", "levels.upgrades", "levels.grade.0", "levels.grade.1", "levels.grade.2"
        };

        private readonly Dictionary<string, int> _saved = new Dictionary<string, int>();
        private IPlayerInputService _input;
        private IGameSettingsService _settings;
        private LevelFlowService _flow;
        private LevelRunService _run;
        private Transform _vehicle;
        private HealthComponent _unit;
        private WeaponComponent _gun;
        private DeployMode _chosenMode;

        [UnitySetUp]
        public IEnumerator LoadLevels()
        {
            _saved.Clear();
            foreach (string key in SavedKeys.Where(PlayerPrefs.HasKey))
            {
                _saved[key] = PlayerPrefs.GetInt(key);
            }

            foreach (string key in SavedKeys)
            {
                PlayerPrefs.DeleteKey(key);
            }

            PlayerPrefs.SetInt("levels.reached", 2);
            yield return Load();
            _chosenMode = _settings.DeployMode;
            _settings.DeployMode = DeployMode.Automatic;
        }

        [UnityTearDown]
        public IEnumerator PutProgressBack()
        {
            _settings.DeployMode = _chosenMode;
            Time.timeScale = 1f;
            Time.maximumDeltaTime = 1f / 3f;
            foreach (string key in SavedKeys)
            {
                PlayerPrefs.DeleteKey(key);
            }

            foreach (KeyValuePair<string, int> item in _saved)
            {
                PlayerPrefs.SetInt(item.Key, item.Value);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator PlantingTakesLongerThanInTheSandboxAndTheUpgradeShortensIt()
        {
            _flow.Play(0);
            float standard = 0f;
            yield return MeasurePlanting(seconds => standard = seconds);
            PlayerPrefs.SetInt("levels.upgrades", EveryUpgrade);
            yield return Load();
            _flow.Play(0);
            float upgraded = 0f;
            yield return MeasurePlanting(seconds => upgraded = seconds);
            Assert.That(standard, Is.InRange(1.2f, 1.5f));
            Assert.Less(upgraded, standard - 0.1f);
        }

        [UnityTest]
        public IEnumerator EveryGroundEnemyIsInViewForFourSecondsBeforeItMayFire([Values(0, 1, 2)] int level)
        {
            MakeUnbreakable();
            _flow.Play(level);
            Hurry(3f);
            HashSet<LevelEnemyComponent> met = new HashSet<LevelEnemyComponent>();
            HashSet<LevelEnemyComponent> dangerous = new HashSet<LevelEnemyComponent>();
            float patience = 300f;
            float bossSeconds = 0f;
            while (_flow.State == LevelState.Playing && patience > 0f)
            {
                patience -= Time.deltaTime;
                yield return null;
                foreach (LevelEnemyComponent enemy in Object.FindObjectsOfType<LevelEnemyComponent>())
                {
                    met.Add(enemy);
                    if (enemy.IsDangerous && dangerous.Add(enemy))
                    {
                        bool onGround = enemy.GetComponent<TargetDummyComponent>().Kind == TargetKind.Ground;
                        Assert.GreaterOrEqual(enemy.SecondsInView, onGround ? 4f : 1f, enemy.name);
                    }

                    // The test does the shooting: everyone who proved dangerous is removed.
                    if (enemy.IsDangerous)
                    {
                        enemy.GetComponent<HealthComponent>().ApplyDamage(10000f);
                    }
                }

                BomberComponent boss = Object.FindObjectOfType<BomberComponent>();
                bossSeconds += boss != null ? Time.deltaTime : 0f;
                if (boss != null && bossSeconds > 20f)
                {
                    boss.GetComponentInChildren<HealthComponent>().ApplyDamage(10000f);
                }
            }

            Assert.AreEqual(LevelState.Result, _flow.State, $"Wave {_run.Wave}, {_run.EnemiesLeft} enemies never came");
            Assert.IsTrue(_flow.Result.Won);
        }

        [UnityTest]
        public IEnumerator EveryGateLeadsToThePlayer([Values(0, 1, 2)] int level)
        {
            MakeUnbreakable();
            _flow.Play(level);
            yield return null;
            LevelAreaComponent area = Object.FindObjectOfType<LevelAreaComponent>();
            foreach (LevelGateComponent gate in Object.FindObjectsOfType<LevelGateComponent>())
            {
                for (int number = 0; number < 3; number++)
                {
                    Vector3 entry = area.GroundEntry(gate.Side, number).position;
                    Assert.Less(Vector3.Distance(entry, gate.transform.position), 9f, gate.name);
                    Assert.IsTrue(area.Routes.CanReachGoal(entry), gate.name);
                }
            }
        }

        [UnityTest]
        public IEnumerator PlayerCannotLeaveTheLevel([Values(0, 1, 2)] int level)
        {
            MakeUnbreakable();
            _flow.Play(level);
            Hurry(3f);
            foreach (Vector2 way in new[] { Vector2.up, Vector2.right, Vector2.down, Vector2.left, new Vector2(-1f, 1f) })
            {
                _input.SetTouchMove(way);
                yield return new WaitForSeconds(9f);
                Assert.Less(Mathf.Abs(_vehicle.position.x), 32f);
                Assert.Less(Mathf.Abs(_vehicle.position.z), 39f);
                float ground = ServiceLocator.Get<IGroundService>().HeightAt(_vehicle.position);
                Assert.AreEqual(ground, _vehicle.position.y, 0.8f);
                Assert.Greater(_vehicle.position.y, -0.6f, "in the water");
            }
        }

        [UnityTest]
        public IEnumerator BastionIsReachedByItsRampAndHitsHarder()
        {
            MakeUnbreakable();
            _flow.Play(2);
            LevelControllerComponent controller = Object.FindObjectOfType<LevelControllerComponent>();
            float standard = _gun.Weapon.Config.damage;
            Assert.IsFalse(controller.IsOnLookout);
            yield return DriveTo(new Vector3(3f, 0f, 12f), 8f);
            yield return DriveTo(new Vector3(-17f, 0f, 12f), 8f);
            _input.SetTouchMove(Vector2.zero);
            yield return new WaitForSeconds(3.5f);
            Assert.Greater(_vehicle.position.y, 3.8f);
            Assert.IsTrue(controller.IsOnLookout);
            Assert.AreEqual(standard * 1.25f, _gun.Weapon.Config.damage, 0.01f);
        }

        [UnityTest]
        public IEnumerator BomberIsOnlyHurtThroughItsOpenBay()
        {
            MakeUnbreakable();
            _flow.Play(2);
            LevelEnemyFactoryComponent factory = Object.FindObjectOfType<LevelEnemyFactoryComponent>();
            factory.Create(LevelEnemyKind.Bomber, LevelSide.North, 0, Object.FindObjectOfType<LevelAreaComponent>());
            BomberComponent bomber = factory.Boss;
            HashSet<bool> tried = new HashSet<bool>();
            for (float time = 0f; time < 20f && tried.Count < 2; time += Time.deltaTime)
            {
                yield return new WaitForFixedUpdate();
                bool hit = Physics.Raycast(bomber.Position + Vector3.down * 8f, Vector3.up, out RaycastHit found, 12f);
                Assert.IsTrue(hit);
                Assert.AreEqual(bomber.IsBayOpen, found.collider.GetComponentInParent<HealthComponent>() != null);
                tried.Add(bomber.IsBayOpen);
            }

            Assert.AreEqual(2, tried.Count);
        }

        [UnityTest]
        public IEnumerator LosingAllArmourShowsTheResultAndTheLevelCanBeReplayed()
        {
            _flow.Play(0);
            yield return new WaitForSeconds(0.5f);
            _unit.ApplyDamage(10000f);
            yield return new WaitForSecondsRealtime(2f);
            Assert.AreEqual(LevelState.Result, _flow.State);
            Assert.IsFalse(_flow.Result.Won);
            _flow.Replay();
            yield return null;
            Assert.AreEqual(LevelState.Playing, _flow.State);
            Assert.AreEqual(1f, _unit.Health.Fraction);
        }

        /// <summary>A simple player who plants, shoots the nearest enemy and drives on when it gets dangerous.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator ASimplePlayerCanWinTheLevel([Values(0, 1, 2)] int level)
        {
            Directory.CreateDirectory("Logs/Demo");
            _flow.Play(level);
            Hurry(2f);
            LevelAutopilot pilot = new LevelAutopilot(_vehicle, _gun, _input);
            int picture = 0;
            float nextPicture = 9f;
            while (_flow.State == LevelState.Playing && _run.SecondsPlayed < 600f)
            {
                pilot.Tick(Time.deltaTime);
                if (_run.SecondsPlayed > nextPicture)
                {
                    nextPicture += 9f;
                    ScreenCapture.CaptureScreenshot($"Logs/Demo/level{level + 1}-{picture++:00}.png");
                }

                yield return null;
            }

            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(1.5f);
            ScreenCapture.CaptureScreenshot($"Logs/Demo/level{level + 1}-result.png");
            yield return new WaitForSecondsRealtime(0.5f);
            LevelResult result = _flow.Result;
            string summary = $"level {level + 1}: won {result.Won}, waves {result.WavesCleared}/{result.WaveCount}, "
                + $"{result.SecondsPlayed:0} s, planted {result.SecondsDeployed:0} s, driving {result.SecondsMoving:0} s, "
                + $"hit rate {result.HitRate:P0}, grade {result.Grade}, armour left {_unit.Health.Fraction:P0}";
            File.AppendAllText("Logs/TowlineLevels.txt", summary + "\n");
            Assert.IsTrue(result.Won, summary);
        }

        private IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("Levels");
            yield return null;
            _input = ServiceLocator.Get<IPlayerInputService>();
            _settings = ServiceLocator.Get<IGameSettingsService>();
            _flow = ServiceLocator.Get<LevelFlowService>();
            _run = ServiceLocator.Get<LevelRunService>();
            _vehicle = Object.FindObjectOfType<VehicleComponent>().transform;
            _unit = Object.FindObjectsOfType<HealthComponent>().Single(item => item.IsPlayer);
            _gun = Object.FindObjectsOfType<WeaponComponent>().Single(item => item.Weapon.Config.usesAccuracySystem);
        }

        private IEnumerator MeasurePlanting(System.Action<float> report)
        {
            IDeploymentService deployment = ServiceLocator.Get<IDeploymentService>();
            _input.SetTouchMove(Vector2.up);
            yield return new WaitForSeconds(1.2f);
            _input.SetTouchMove(Vector2.zero);
            while (deployment.Progress <= 0f)
            {
                yield return null;
            }

            float seconds = 0f;
            while (deployment.State != DeploymentState.Deployed)
            {
                yield return null;
                seconds += Time.deltaTime;
            }

            report(seconds);
        }

        private IEnumerator DriveTo(Vector3 place, float seconds)
        {
            for (float time = 0f; time < seconds; time += Time.deltaTime)
            {
                Vector3 way = (place - _vehicle.position).WithoutHeight();
                if (way.magnitude < 1.5f)
                {
                    yield break;
                }

                _input.SetTouchMove(LevelAutopilot.Stick(way));
                yield return null;
            }
        }

        /// <summary>Restored on every start of a level, so the damage is healed each frame instead.</summary>
        private void MakeUnbreakable()
        {
            _unit.Health.Damaged += () => _unit.Health.Restore(100f);
        }

        private static void Hurry(float scale)
        {
            Time.timeScale = scale;
            Time.maximumDeltaTime = 0.1f;
        }
    }
}
