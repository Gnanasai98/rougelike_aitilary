using System.Collections.Generic;
using NUnit.Framework;
using Towline.Accuracy;
using Towline.Combat;
using Towline.Deployment;
using Towline.Levels;
using UnityEngine;

namespace Towline.Tests
{
    public sealed class LevelRuleTests
    {
        private readonly Dictionary<string, int> _saved = new Dictionary<string, int>();
        private LevelRunService _run;
        private LevelStatsService _stats;
        private LevelProgressService _progress;
        private LevelFlowService _flow;

        [SetUp]
        public void Begin()
        {
            _saved.Clear();
            _run = new LevelRunService();
            _stats = new LevelStatsService();
            _progress = new LevelProgressService(
                key => _saved.TryGetValue(key, out int value) ? value : 0, (key, value) => _saved[key] = value);
            _flow = new LevelFlowService(
                new[]
                {
                    Level(LevelUpgrade.FasterDeploy),
                    Level(LevelUpgrade.BetterIdleAccuracy, LevelUpgrade.StrongerCannon)
                },
                _run, _stats, _progress);
        }

        [Test]
        public void NextWaveWaitsUntilEveryEnemyIsDestroyed()
        {
            int arrived = 0;
            _run.EnemyArrived += (_, _, _) => arrived++;
            _flow.Play(0);
            _run.Tick(1.1f);
            _run.Tick(0.1f);
            Assert.AreEqual(1, _run.Wave);
            Assert.AreEqual(1, arrived);
            Assert.AreEqual(2, _run.EnemiesLeft);
            _run.ReportKill();
            Advance(20f);
            Assert.AreEqual(2, arrived);
            Assert.AreEqual(1, _run.Wave);
            _run.ReportKill();
            Assert.AreEqual(1, _run.WavesCleared);
            Advance(1.5f);
            Assert.AreEqual(2, _run.Wave);
        }

        [Test]
        public void BeatingEveryWaveWinsAndOpensTheNextLevel()
        {
            Assert.IsFalse(_progress.IsOpen(1));
            Win(0);
            Assert.AreEqual(LevelState.Result, _flow.State);
            Assert.IsTrue(_flow.Result.Won);
            Assert.AreEqual(4, _flow.Result.Kills);
            Assert.IsTrue(_flow.Result.IsNewBest);
            Assert.IsTrue(_flow.HasNext);
        }

        [Test]
        public void LosingTheUnitEndsTheLevelWithoutAReward()
        {
            _flow.Play(0);
            _run.ReportUnitLost();
            Assert.AreEqual(LevelState.Result, _flow.State);
            Assert.IsFalse(_flow.Result.Won);
            Assert.AreEqual(LevelGrade.None, _flow.Result.Grade);
            Assert.AreEqual(0, _flow.Rewards.Count);
            Assert.IsFalse(_flow.HasNext);
        }

        [Test]
        public void LockedLevelCannotBePlayed()
        {
            _flow.Play(1);
            Assert.AreEqual(LevelState.Home, _flow.State);
        }

        [Test]
        public void ChoosingOneUpgradeLeavesTheOtherForTheNextWin()
        {
            Win(0);
            _flow.Choose(LevelUpgrade.FasterDeploy);
            Win(1);
            CollectionAssert.AreEqual(new[] { LevelUpgrade.BetterIdleAccuracy, LevelUpgrade.StrongerCannon }, _flow.Rewards);
            _flow.Choose(LevelUpgrade.StrongerCannon);
            Assert.AreEqual(0, _flow.Rewards.Count);
            Assert.IsTrue(_progress.Has(LevelUpgrade.StrongerCannon));
            Assert.IsFalse(_progress.Has(LevelUpgrade.BetterIdleAccuracy));
            Win(1);
            CollectionAssert.AreEqual(new[] { LevelUpgrade.BetterIdleAccuracy }, _flow.Rewards);
        }

        [Test]
        public void UpgradesChangeCopiesAndNeverTheOriginalNumbers()
        {
            DeploymentConfig deployment = ScriptableObject.CreateInstance<DeploymentConfig>();
            deployment.deploySeconds = 1.35f;
            AccuracyConfig accuracy = ScriptableObject.CreateInstance<AccuracyConfig>();
            WeaponConfig cannon = ScriptableObject.CreateInstance<WeaponConfig>();
            cannon.damage = 40f;
            LevelUpgradeService upgrades = new LevelUpgradeService(_progress, deployment, accuracy, cannon);
            Assert.AreEqual(1.35f, upgrades.Deployment.deploySeconds, 0.001f);
            _progress.Earn(LevelUpgrade.FasterDeploy);
            _progress.Earn(LevelUpgrade.StrongerCannon);
            _progress.Earn(LevelUpgrade.OutriggerReinforcement);
            Assert.AreEqual(1.35f / 1.15f, upgrades.Deployment.deploySeconds, 0.001f);
            Assert.AreEqual(54f, upgrades.Cannon.damage, 0.001f);
            Assert.Less(upgrades.Accuracy.deployedRampSeconds, accuracy.deployedRampSeconds);
            Assert.AreEqual(1.35f, deployment.deploySeconds, 0.001f);
            Assert.AreEqual(40f, cannon.damage, 0.001f);
        }

        [Test]
        public void GradeFollowsTheShareOfShellsThatHit()
        {
            _stats.Begin();
            Assert.AreEqual(LevelGrade.D, _stats.Grade);
            Fire(100, 30);
            Assert.AreEqual(LevelGrade.B, _stats.Grade);
            Fire(100, 90);
            Assert.AreEqual(LevelGrade.S, _stats.Grade);
        }

        [Test]
        public void PlantedAndDrivingTimeAreCountedApart()
        {
            _stats.Begin();
            _stats.Tick(3f, CombatStance.Deployed);
            _stats.Tick(2f, CombatStance.Moving);
            _stats.Tick(5f, CombatStance.Idle);
            Assert.AreEqual(3f, _stats.SecondsDeployed, 0.001f);
            Assert.AreEqual(2f, _stats.SecondsMoving, 0.001f);
        }

        [Test]
        public void BomberDropsEveryTwelveSecondsAndOnlyOpensItsBayForTheRun()
        {
            BomberConfig config = ScriptableObject.CreateInstance<BomberConfig>();
            BomberMovementService bomber = new BomberMovementService(new Vector3(0f, 15f, 72f), 180f, config);
            List<float> locks = new List<float>();
            List<float> drops = new List<float>();
            float now = 0f;
            float open = 0f;
            bomber.TargetLocked += (_, _) => locks.Add(now);
            bomber.Dropped += () =>
            {
                drops.Add(now);
                Vector3 over = bomber.Position;
                over.y = 0f;
                Assert.Less(over.magnitude, 9f, "not over the player when it drops");
            };
            for (; now < 60f; now += 0.02f)
            {
                bomber.Tick(0.02f, Vector3.zero);
                open += bomber.IsBayOpen ? 0.02f : 0f;
            }

            Assert.GreaterOrEqual(drops.Count, 4);
            for (int i = 1; i < drops.Count; i++)
            {
                Assert.AreEqual(12f, drops[i] - drops[i - 1], 0.05f);
                Assert.AreEqual(config.warningSeconds, drops[i] - locks[i], 0.05f);
            }

            Assert.That(open / 60f, Is.InRange(0.35f, 0.6f));
        }

        private static LevelConfig Level(params LevelUpgrade[] rewards)
        {
            LevelWaveConfig wave = new LevelWaveConfig
            {
                spawns = new[] { new LevelSpawnConfig { kind = LevelEnemyKind.Tank, count = 2, spacing = 5f } }
            };
            LevelConfig level = ScriptableObject.CreateInstance<LevelConfig>();
            level.waves = new[] { wave, wave };
            level.rewards = rewards;
            level.secondsBeforeFirstWave = 1f;
            level.secondsBetweenWaves = 1f;
            return level;
        }

        private void Win(int level)
        {
            _flow.Play(level);
            for (int i = 0; i < 400 && _flow.State == LevelState.Playing; i++)
            {
                int before = _run.EnemiesLeft;
                _run.Tick(0.5f);
                if (_run.EnemiesLeft > 0 && before == _run.EnemiesLeft && i % 12 == 0)
                {
                    _run.ReportKill();
                }
            }
        }

        private void Advance(float seconds)
        {
            for (float time = 0f; time < seconds; time += 0.1f)
            {
                _run.Tick(0.1f);
            }
        }

        private void Fire(int shots, int hits)
        {
            for (int i = 0; i < shots; i++)
            {
                _stats.ReportShot();
            }

            for (int i = 0; i < hits; i++)
            {
                _stats.ReportHit();
            }
        }
    }
}
