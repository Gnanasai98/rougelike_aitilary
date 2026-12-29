using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Towline.Accuracy;
using Towline.Combat;
using Towline.Deployment;
using Towline.Levels;
using Towline.Persistence;
using Towline.Vehicle;
using UnityEngine;
using UnityEngine.TestTools;

namespace Towline.Tests
{
    public sealed class LevelRuleTests
    {
        private readonly Dictionary<string, int> _saved = new Dictionary<string, int>();
        private LevelRunService _run;
        private LevelStatsService _stats;
        private LevelProgressService _progress;
        private LevelWalletService _wallet;
        private LevelFlowService _flow;

        [SetUp]
        public void Begin()
        {
            _saved.Clear();
            _run = new LevelRunService();
            _stats = new LevelStatsService();
            _progress = new LevelProgressService(Load, (key, value) => _saved[key] = value);
            _wallet = new LevelWalletService(Load, (key, value) => _saved[key] = value);
            _flow = new LevelFlowService(new[] { Level(), Level() }, _run, _stats, _progress, _wallet);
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
        public void MissingUpgradesMakeTheLastWavesStrongerButNotTheFirst()
        {
            LevelConfig level = Level();
            level.recommendedSteps = 10;
            int last = level.waves.Length;
            Assert.AreEqual(level.DamageInWave(1, 10), level.DamageInWave(1, 0));
            Assert.Greater(level.DamageInWave(last, 4), level.DamageInWave(last, 8));
            Assert.Greater(level.HealthInWave(last, 8), level.HealthInWave(last, 10));
            Assert.AreEqual(level.HealthInWave(last, 10), level.HealthInWave(last, 30));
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
        public void ALevelOpensOnlyAfterTheOneBeforeAndItsLockFallsOnce()
        {
            _flow.Play(1);
            Assert.AreEqual(LevelState.Home, _flow.State);
            Assert.IsFalse(_progress.TryCelebrateOpening(1));
            Win(0);
            Assert.IsTrue(_progress.TryCelebrateOpening(1));
            Assert.IsFalse(_progress.TryCelebrateOpening(1));
            Assert.IsFalse(_progress.TryCelebrateOpening(0));
        }

        [Test]
        public void CoinMeterRepairsOnlyWhenFullAndNeededAndKeepsTheRest()
        {
            CoinMeterService meter = new CoinMeterService();
            int used = 0;
            meter.Used += () => used++;
            meter.Begin(30);
            meter.Add(20);
            Assert.IsFalse(meter.TryUse(0.5f));
            meter.Add(16);
            Assert.AreEqual(1f, meter.Fraction);
            Assert.IsFalse(meter.TryUse(1f));
            Assert.IsFalse(meter.TryUse(0f));
            Assert.IsTrue(meter.TryUse(0.5f));
            Assert.AreEqual(0.2f, meter.Fraction, 0.001f);
            Assert.AreEqual(1, used);
        }

        [Test]
        public void OutlineKnowsBaysIslandsAndMargins()
        {
            LevelLoop shape = new LevelLoop(new Vector2(0f, 0f), new Vector2(40f, 0f), new Vector2(40f, 40f),
                new Vector2(20f, 40f), new Vector2(20f, 20f), new Vector2(0f, 20f));
            LevelLoop island = new LevelLoop(new Vector2(25f, 5f), new Vector2(35f, 5f), new Vector2(35f, 15f), new Vector2(25f, 15f));
            LevelOutlineService outline = new LevelOutlineService(new[] { shape }, new[] { island });
            Assert.IsTrue(outline.Contains(new Vector3(10f, 0f, 10f), 3f));
            Assert.IsTrue(outline.Contains(new Vector3(30f, 0f, 30f)));
            Assert.IsFalse(outline.Contains(new Vector3(10f, 0f, 30f)));
            Assert.IsFalse(outline.Contains(new Vector3(30f, 0f, 10f)));
            Assert.IsFalse(outline.Contains(new Vector3(1f, 0f, 10f), 3f));
            foreach (Vector3 place in new[] { new Vector3(-50f, 0f, 10f), new Vector3(29f, 0f, 11f), new Vector3(12f, 0f, 60f) })
            {
                Assert.IsTrue(outline.Contains(outline.Nearest(place, 3f), 2.9f), $"{place}");
            }
        }

        [Test]
        public void SaveFileKeepsNumbersForgetsThemOnResetAndSurvivesDamage()
        {
            string path = Path.Combine(Path.GetTempPath(), "towline-rule-test.json");
            File.Delete(path);
            SaveFileService file = new SaveFileService(path);
            Assert.IsFalse(file.Existed);
            file.Store("levels.reached", 2);
            Assert.IsTrue(file.HasChanges);
            file.Write();
            file.Store("levels.wallet.0", 50);
            file.Write();
            Assert.AreEqual(2, new SaveFileService(path).Load("levels.reached"));
            Assert.AreEqual(50, new SaveFileService(path).Load("levels.wallet.0"));
            new SaveFileService(path).Reset();
            file = new SaveFileService(path);
            Assert.IsTrue(file.Existed);
            Assert.AreEqual(0, file.Load("levels.reached"));

            File.WriteAllText(path, "{ half a fi");
            LogAssert.Expect(LogType.Warning, new Regex("cannot be read"));
            Assert.AreEqual(0, new SaveFileService(path).Load("levels.reached"));
            Assert.IsTrue(File.Exists(path + ".broken"));
            File.Delete(path);
            File.Delete(path + ".broken");
        }

        [Test]
        public void MoneyIsKeptAfterALossAndTheLevelStaysTheSame()
        {
            _flow.Play(0);
            _wallet.Earn(LevelCurrency.Coin, 30);
            _wallet.Earn(LevelCurrency.Diamond, 1);
            _run.ReportUnitLost();
            Assert.AreEqual(LevelState.Result, _flow.State);
            Assert.IsFalse(_flow.Result.Won);
            Assert.AreEqual(LevelGrade.None, _flow.Result.Grade);
            Assert.AreEqual(30, _flow.Result.Coins);
            Assert.AreEqual(0, _flow.Result.BonusCoins);
            Assert.AreEqual(1, _wallet.Amount(LevelCurrency.Diamond));
            Assert.IsFalse(_flow.HasNext);
            Assert.AreEqual(0, _flow.Upcoming);
            _flow.Replay();
            Assert.AreEqual(30, _wallet.Amount(LevelCurrency.Coin));
            Assert.AreEqual(0, _wallet.EarnedInLevel(LevelCurrency.Coin));
        }

        [Test]
        public void FirstWinPaysTheFullBonusAndLaterWinsAQuarterOfTheCoins()
        {
            Win(0);
            Assert.AreEqual(100, _flow.Result.BonusCoins);
            Assert.AreEqual(3, _flow.Result.BonusDiamonds);
            Win(0);
            Assert.AreEqual(25, _flow.Result.BonusCoins);
            Assert.AreEqual(0, _flow.Result.BonusDiamonds);
            Assert.AreEqual(125, _wallet.Amount(LevelCurrency.Coin));
        }

        [Test]
        public void UpgradesOpenBetweenLevelsOnlyAndLeadToTheNextLevelAfterAWin()
        {
            _flow.Play(0);
            _flow.OpenUpgrades();
            Assert.AreEqual(LevelState.Playing, _flow.State);
            Win(0);
            _flow.OpenUpgrades();
            Assert.AreEqual(LevelState.Upgrades, _flow.State);
            _flow.PlayUpcoming();
            Assert.AreEqual(1, _flow.Level);
            Assert.AreEqual(LevelState.Playing, _flow.State);
        }

        [Test]
        public void LockedLevelCannotBePlayed()
        {
            _flow.Play(1);
            Assert.AreEqual(LevelState.Home, _flow.State);
        }

        [Test]
        public void EveryStepCostsMoreUntilTheUpgradeIsComplete()
        {
            LevelUpgradeConfig plates = Upgrade(LevelUpgrade.SteelPlates, 20f, LevelCurrency.Coin, 40, 2);
            LevelUpgradeConfig crew = Upgrade(LevelUpgrade.RepairCrew, 10f, LevelCurrency.Diamond, 3, 5);
            LevelShopService shop = new LevelShopService(new[] { plates, crew }, _progress, _wallet);
            Assert.IsFalse(shop.TryBuy(plates));
            _wallet.Earn(LevelCurrency.Coin, 1000);
            Assert.AreEqual(1, shop.CountAffordable());
            Assert.IsFalse(shop.TryBuy(crew), "coins must not pay for a diamond upgrade");
            Assert.AreEqual(40, shop.PriceOf(plates));
            Assert.IsTrue(shop.TryBuy(plates));
            Assert.AreEqual(60, shop.PriceOf(plates));
            Assert.IsTrue(shop.TryBuy(plates));
            Assert.IsFalse(shop.TryBuy(plates));
            Assert.AreEqual(900, _wallet.Amount(LevelCurrency.Coin));
            Assert.AreEqual(2, shop.StepsOwned);
        }

        [Test]
        public void UpgradesChangeCopiesAndNeverTheOriginalNumbers()
        {
            LevelUnitConfigs originals = new LevelUnitConfigs(
                ScriptableObject.CreateInstance<VehicleConfig>(), ScriptableObject.CreateInstance<AccuracyConfig>(),
                ScriptableObject.CreateInstance<DeploymentConfig>(), ScriptableObject.CreateInstance<WeaponConfig>(),
                ScriptableObject.CreateInstance<WeaponConfig>());
            originals.Deployment.deploySeconds = 1.35f;
            originals.Artillery.damage = 9f;
            LevelUpgradeService upgrades = new LevelUpgradeService(new[]
            {
                Upgrade(LevelUpgrade.SteelPlates, 20f, LevelCurrency.Coin, 40, 8),
                Upgrade(LevelUpgrade.ShellPower, 1.5f, LevelCurrency.Coin, 40, 8),
                Upgrade(LevelUpgrade.QuickDeploy, -0.1f, LevelCurrency.Coin, 40, 8)
            }, _progress, originals);
            Assert.AreEqual(100f, upgrades.Armour, 0.001f);
            Assert.AreEqual(1f, upgrades.PlantedDamageFactor, 0.001f);
            _progress.AddStep(LevelUpgrade.SteelPlates);
            _progress.AddStep(LevelUpgrade.ShellPower);
            _progress.AddStep(LevelUpgrade.ShellPower);
            _progress.AddStep(LevelUpgrade.QuickDeploy);
            Assert.AreEqual(120f, upgrades.Armour, 0.001f);
            Assert.AreEqual(12f, upgrades.Unit.Artillery.damage, 0.001f);
            Assert.AreEqual(1.25f, upgrades.Unit.Deployment.deploySeconds, 0.001f);
            Assert.AreEqual(9f, originals.Artillery.damage, 0.001f);
            Assert.AreEqual(1.35f, originals.Deployment.deploySeconds, 0.001f);
        }

        [Test]
        public void ArmourIsRepairedUpToItsMaximumAndTheShieldSoftensHits()
        {
            HealthService health = new HealthService(100f) { DamageFactor = 0.5f };
            health.ApplyDamage(80f);
            Assert.AreEqual(0.6f, health.Fraction, 0.001f);
            health.Repair(10f);
            Assert.AreEqual(0.7f, health.Fraction, 0.001f);
            health.Repair(500f);
            Assert.AreEqual(1f, health.Fraction, 0.001f);
            health.ApplyDamage(1000f);
            health.Repair(10f);
            Assert.IsFalse(health.IsAlive);
        }

        [Test]
        public void FuriousBomberComesBackSooner()
        {
            BomberConfig config = ScriptableObject.CreateInstance<BomberConfig>();
            BomberMovementService bomber = new BomberMovementService(new Vector3(0f, 15f, 72f), 180f, config) { IsFurious = true };
            List<float> drops = new List<float>();
            float now = 0f;
            bomber.Dropped += () => drops.Add(now);
            for (; now < 40f; now += 0.02f)
            {
                bomber.Tick(0.02f, Vector3.zero);
            }

            Assert.AreEqual(config.furiousSecondsBetweenDrops, drops[2] - drops[1], 0.05f);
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
        public void BomberDropsOnScheduleAndOnlyOpensItsBayForTheRun()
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
                Assert.AreEqual(config.secondsBetweenDrops, drops[i] - drops[i - 1], 0.05f);
                Assert.AreEqual(config.warningSeconds, drops[i] - locks[i], 0.05f);
            }

            Assert.That(open / 60f, Is.InRange(0.35f, 0.6f));
        }

        private static LevelConfig Level()
        {
            LevelWaveConfig wave = new LevelWaveConfig
            {
                spawns = new[] { new LevelSpawnConfig { kind = LevelEnemyKind.Tank, count = 2, spacing = 5f } }
            };
            LevelConfig level = ScriptableObject.CreateInstance<LevelConfig>();
            level.waves = new[] { wave, wave };
            level.winCoins = 100;
            level.winDiamonds = 3;
            level.secondsBeforeFirstWave = 1f;
            level.secondsBetweenWaves = 1f;
            return level;
        }

        private static LevelUpgradeConfig Upgrade(
            LevelUpgrade upgrade, float perStep, LevelCurrency currency, int price, int steps)
        {
            LevelUpgradeConfig config = ScriptableObject.CreateInstance<LevelUpgradeConfig>();
            config.upgrade = upgrade;
            config.perStep = perStep;
            config.currency = currency;
            config.firstPrice = price;
            config.priceGrowth = 1.5f;
            config.maximumSteps = steps;
            return config;
        }

        private int Load(string key)
        {
            return _saved.TryGetValue(key, out int value) ? value : 0;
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
