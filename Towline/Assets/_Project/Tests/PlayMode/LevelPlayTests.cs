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
using Towline.Persistence;
using Towline.Sandbox;
using Towline.Settings;
using Towline.Vehicle;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Towline.Tests
{
    /// <summary>
    /// Plays the real levels scene through the player's own input. A save file of its own keeps the progress of
    /// whoever works on the game safe.
    /// </summary>
    public sealed class LevelPlayTests
    {
        private const int MostTries = 14;
        private const float StrongPlayerHurt = 0.4f;
        private const float ExpertPlayerHurt = 0.2f;
        private const int EveryUpgradeSteps = 5;
        private const string TestFile = "towline-test.json";
        private static readonly int UpgradeCount = System.Enum.GetValues(typeof(LevelUpgrade)).Length;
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
            PersistenceManagerComponent.FileName = TestFile;
            PersistenceManagerComponent.Open().Reset();
            Remember(("levels.reached", 2), ("levels.celebrated", 2));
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
            Object.FindObjectOfType<PersistenceManagerComponent>().Save();
            File.Delete(PersistenceManagerComponent.FilePath);
            PersistenceManagerComponent.FileName = PersistenceManagerComponent.StandardFileName;
            yield return null;
        }

        [UnityTest]
        public IEnumerator PlantingTakesLongerThanInTheSandboxAndTheUpgradeShortensIt()
        {
            _flow.Play(0);
            float standard = 0f;
            yield return MeasurePlanting(seconds => standard = seconds);
            OwnUpgrades(EveryUpgradeSteps);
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
        public IEnumerator GroundEnemiesArriveOffScreenWithAWayToThePlayer([Values(0, 1, 2)] int level)
        {
            MakeUnbreakable();
            _flow.Play(level);
            yield return null;
            LevelAreaComponent area = Object.FindObjectOfType<LevelAreaComponent>();
            IEnumerable<Vector3> places = area.Zones.Select(zone => zone.transform.position)
                .Concat(area.Borders.SelectMany(loop => loop.points).Where((_, i) => i % 9 == 0)
                    .Select(point => new Vector3(point.x, 0f, point.y))).Append(area.StartPose.position);
            foreach (Vector3 place in places)
            {
                Vector3 player = area.NearestForPlayer(place);
                area.Routes.SetGoal(player);
                foreach (LevelSide side in new[] { LevelSide.North, LevelSide.East, LevelSide.South, LevelSide.West })
                {
                    for (int number = 0; number < 4; number++)
                    {
                        Vector3 entry = area.GroundEntry(side, number, player).position;
                        Assert.Greater((entry - player).WithoutHeight().magnitude, 40f, $"{player} {side} {number}");
                        Assert.IsTrue(area.Routes.CanReachGoal(entry), $"{player} {side} {number}");
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator PlayerCanDriveToEveryStrongAndRiskySpot([Values(0, 1, 2)] int level)
        {
            MakeUnbreakable();
            _flow.Play(level);
            Hurry(4f);
            LevelAreaComponent area = Object.FindObjectOfType<LevelAreaComponent>();
            Assert.GreaterOrEqual(area.Zones.Count(zone => zone.Kind == LevelZoneKind.Risky), 2);
            Assert.GreaterOrEqual(area.Zones.Count(zone => zone.Kind == LevelZoneKind.Strong), 1);
            LevelControllerComponent controller = Object.FindObjectOfType<LevelControllerComponent>();
            foreach (LevelZoneComponent zone in area.Zones)
            {
                yield return DriveTo(zone.transform.position, 90f);
                Assert.AreSame(zone, controller.Zone, $"stuck at {_vehicle.position} on the way to {zone.transform.position}");
                yield return Picture($"spot{level + 1}-{System.Array.IndexOf(area.Zones.ToArray(), zone)}");
            }
        }

        /// <summary>Something has to stand wherever the unit is stopped, all the way round.</summary>
        [UnityTest]
        public IEnumerator EveryPartOfTheBorderCanBeSeen([Values(0, 1, 2)] int level)
        {
            _flow.Play(level);
            yield return null;
            LevelAreaComponent area = Object.FindObjectOfType<LevelAreaComponent>();
            Bounds[] pieces = area.transform.Find("Border").GetComponentsInChildren<Renderer>().Select(item => item.bounds).ToArray();
            // The bridges bring their own railings.
            foreach (Vector2 point in area.Borders.Where(loop => loop.points.Length > 4).SelectMany(loop => loop.points))
            {
                Vector3 place = new Vector3(point.x, 0.5f, point.y);
                bool isBridge = Physics.CheckSphere(place, 9f, 1 << Layers.Ground) && level == 2
                    && Mathf.Abs(Mathf.Abs(point.x) - 60f) < 9f && (point.y > 0f && point.y < 40f || point.y > 120f && point.y < 145f);
                Assert.IsTrue(isBridge || pieces.Any(piece => piece.SqrDistance(place) < 2.5f * 2.5f), $"nothing stands at {place}");
            }
        }

        [UnityTest]
        public IEnumerator FullCoinMeterRepairsTheArmour()
        {
            _flow.Play(0);
            yield return null;
            LevelPickupsComponent pickups = Object.FindObjectOfType<LevelPickupsComponent>();
            pickups.Clear();
            _unit.ApplyDamage(ServiceLocator.Get<LevelUpgradeService>().Armour * 0.5f);
            float before = _unit.Health.Fraction;
            pickups.Drop(Object.FindObjectOfType<LevelAreaComponent>(), _vehicle.position, _run.Level.CoinMeterSize, 0);
            pickups.PullAll();
            yield return new WaitForSeconds(2.5f);
            Assert.AreEqual(before + CoinMeterService.RepairShare, _unit.Health.Fraction, 0.01f);
        }

        [UnityTest]
        public IEnumerator ProgressComesBackAndTheResetButtonClearsIt()
        {
            ServiceLocator.Get<LevelWalletService>().Earn(LevelCurrency.Coin, 77);
            yield return Load();
            Assert.AreEqual(77, ServiceLocator.Get<LevelWalletService>().Amount(LevelCurrency.Coin));
            Assert.IsTrue(ServiceLocator.Get<LevelProgressService>().IsOpen(2));
            Object.FindObjectOfType<PersistenceManagerComponent>().ResetProgress();
            yield return null;
            yield return null;
            Assert.AreEqual(0, ServiceLocator.Get<LevelWalletService>().Amount(LevelCurrency.Coin));
            Assert.IsFalse(ServiceLocator.Get<LevelProgressService>().IsOpen(1));
            Find();
        }

        [UnityTest]
        public IEnumerator WinningALevelBreaksTheLockOfTheNextOne()
        {
            PersistenceManagerComponent.Open().Reset();
            Object.FindObjectOfType<PersistenceManagerComponent>().ResetProgress();
            yield return null;
            yield return null;
            Find();
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Picture("locks-new-game");
            LevelCardComponent card = Object.FindObjectsOfType<LevelCardComponent>().OrderBy(c => c.transform.position.x).ElementAt(1);
            Transform play = card.GetComponentsInChildren<Button>(true).Single().transform;
            Assert.IsFalse(play.gameObject.activeSelf);

            _flow.Play(0);
            yield return null;
            ServiceLocator.Get<LevelProgressService>().ReportWin(0, LevelGrade.A);
            _flow.GoHome();
            for (int i = 0; i < 8; i++)
            {
                yield return new WaitForSecondsRealtime(0.35f);
                yield return Picture($"locks-opening-{i}");
            }

            Assert.IsTrue(play.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator CoinsAreCollectedByDrivingOverThemAndKeptAfterALoss()
        {
            MakeUnbreakable();
            _flow.Play(0);
            yield return null;
            LevelPickupsComponent pickups = Object.FindObjectOfType<LevelPickupsComponent>();
            LevelWalletService wallet = ServiceLocator.Get<LevelWalletService>();
            pickups.Clear();
            Vector3 place = _vehicle.position + _vehicle.forward * 24f;
            pickups.Drop(Object.FindObjectOfType<LevelAreaComponent>(), place + Vector3.up * 10f, 9, 1);
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(0, wallet.Amount(LevelCurrency.Coin));
            yield return DriveTo(place, 12f);
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(9, wallet.Amount(LevelCurrency.Coin));
            // The first wave may have hidden another one on the way.
            Assert.GreaterOrEqual(wallet.Amount(LevelCurrency.Diamond), 1);
            _run.ReportUnitLost();
            yield return Load();
            Assert.AreEqual(9, ServiceLocator.Get<LevelWalletService>().Amount(LevelCurrency.Coin));
        }

        [UnityTest]
        public IEnumerator MoneyNeverLandsWhereTheTruckCannotGo([Values(0, 1, 2)] int level)
        {
            MakeUnbreakable();
            _flow.Play(level);
            yield return null;
            LevelAreaComponent area = Object.FindObjectOfType<LevelAreaComponent>();
            LevelPickupsComponent pickups = Object.FindObjectOfType<LevelPickupsComponent>();
            for (float east = -180f; east <= 180f; east += 24f)
            {
                pickups.Drop(area, new Vector3(east, 10f, east * 0.9f), 6, 1);
            }

            yield return new WaitForSeconds(1f);
            foreach (LevelPickupComponent pickup in pickups.Lying)
            {
                Vector3 place = pickup.transform.position;
                Assert.IsTrue(area.Routes.CanReachGoal(place), $"{place}");
                Assert.IsTrue(area.Contains(place), $"beyond the border at {place}");
                Assert.Greater(place.y, 0.2f, $"in the water at {place}");
            }
        }

        [UnityTest]
        public IEnumerator EveryUpgradeCardHasItsOwnPictureAndCanBeBought()
        {
            Remember(("levels.wallet.0", 1000), ("levels.wallet.1", 50));
            yield return Load();
            Directory.CreateDirectory("Logs/Demo");
            yield return new WaitForSecondsRealtime(1f);
            ScreenCapture.CaptureScreenshot("Logs/Demo/home.png");
            yield return null;
            _flow.OpenUpgrades();
            LevelShopService shop = ServiceLocator.Get<LevelShopService>();
            LevelUpgradeScreenComponent screen = Object.FindObjectOfType<LevelUpgradeScreenComponent>();
            HashSet<Sprite> pictures = new HashSet<Sprite>();
            foreach (LevelUpgradeGroup group in new[] { LevelUpgradeGroup.Armour, LevelUpgradeGroup.Gun, LevelUpgradeGroup.Speed })
            {
                screen.Choose(group);
                LevelUpgradeCardComponent[] cards = screen.GetComponentsInChildren<LevelUpgradeCardComponent>();
                Assert.AreEqual(3, cards.Length);
                foreach (LevelUpgradeCardComponent card in cards)
                {
                    Sprite picture = card.transform.Find("Frame/Picture").GetComponent<Image>().sprite;
                    Assert.IsNotNull(picture, card.name);
                    Assert.IsTrue(pictures.Add(picture), "used twice: " + picture.name);
                    int before = shop.StepsOwned;
                    card.transform.Find("Buy").GetComponent<Button>().onClick.Invoke();
                    Assert.AreEqual(before + 1, shop.StepsOwned);
                }

                yield return new WaitForSecondsRealtime(1f);
                ScreenCapture.CaptureScreenshot($"Logs/Demo/upgrades-{group}.png");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator PlayerCannotLeaveTheLevel([Values(0, 1, 2)] int level)
        {
            MakeUnbreakable();
            _flow.Play(level);
            Hurry(3f);
            LevelAreaComponent area = Object.FindObjectOfType<LevelAreaComponent>();
            for (int i = 0; i < 12; i++)
            {
                _input.SetTouchMove(Quaternion.Euler(0f, 0f, i * 150f) * Vector2.up);
                yield return new WaitForSeconds(14f);
                Assert.IsTrue(area.Contains(_vehicle.position), $"beyond the border at {_vehicle.position}");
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
            Assert.IsNull(controller.Zone);
            Hurry(3f);
            yield return DriveTo(new Vector3(-77f, 0f, 92f), 60f);
            _input.SetTouchMove(Vector2.zero);
            yield return new WaitForSeconds(3.5f);
            Assert.Greater(_vehicle.position.y, 3.8f);
            Assert.AreEqual(LevelZoneKind.Strong, controller.Zone.Kind);
            Assert.AreEqual(standard * 1.25f, _gun.Weapon.Config.damage, 0.01f);
        }

        [UnityTest]
        public IEnumerator BomberIsOnlyHurtThroughItsOpenBay()
        {
            MakeUnbreakable();
            _flow.Play(2);
            LevelEnemyFactoryComponent factory = Object.FindObjectOfType<LevelEnemyFactoryComponent>();
            factory.Prepare(_run.Level, _run.WaveCount, 0);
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
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Picture("result-lost");
            _flow.Replay();
            yield return null;
            Assert.AreEqual(LevelState.Playing, _flow.State);
            Assert.AreEqual(1f, _unit.Health.Fraction);
        }

        /// <summary>
        /// An ordinary and a strong player each fight, lose, spend what they earned and try again, from a new game to the
        /// last level.
        /// Every level has to take a few tries, and none may be a wall.
        /// </summary>
        [UnityTest, Timeout(3600000)]
        public IEnumerator FightingLosingAndUpgradingLeadsThroughAllLevels([Values(false, true)] bool isStrong)
        {
            Directory.CreateDirectory("Logs/Demo");
            PersistenceManagerComponent.Open().Reset();
            yield return Load();
            LevelShopService shop = ServiceLocator.Get<LevelShopService>();
            List<int> tries = new List<int>();
            for (int level = 0; level < _flow.Levels.Count; level++)
            {
                int count = 0;
                while (!ServiceLocator.Get<LevelProgressService>().IsWon(level))
                {
                    count++;
                    Assert.LessOrEqual(count, MostTries, $"level {level + 1} is a wall");
                    int steps = shop.StepsOwned;
                    yield return PlayOnce(level, count, isStrong ? StrongPlayerHurt : 1f);
                    LevelResult result = _flow.Result;
                    File.AppendAllText("Logs/TowlineLevels.txt",
                        $"level {level + 1} try {count}: won {result.Won}, waves {result.WavesCleared}/{result.WaveCount}, "
                        + $"{result.SecondsPlayed:0} s, planted {result.SecondsDeployed:0} s, hit rate {result.HitRate:P0}, "
                        + $"armour left {_unit.Health.Fraction:P0}, upgrades {steps}, coins {result.Coins}, "
                        + $"diamonds {result.Diamonds}\n");
                    SpendEverything(shop);
                }

                tries.Add(count);
            }

            File.AppendAllText("Logs/TowlineLevels.txt", $"{(isStrong ? "strong" : "ordinary")} player, tries: {string.Join(", ", tries)}\n");
            Assert.That(tries[0], Is.InRange(3, 6));
            Assert.That(tries[1], Is.InRange(3, 8));
            Assert.That(tries[2], Is.InRange(4, 11));
        }

        /// <summary>Someone who dodges four hits out of five still needs upgrades, on every level.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator NobodyWinsWithoutTheUpgradesALevelAsksFor([Values(0, 1, 2)] int level)
        {
            Directory.CreateDirectory("Logs/Demo");
            int stepsBefore = level == 0 ? 0 : _flow.Levels[level - 1].recommendedSteps;
            Remember(Enumerable.Range(0, UpgradeCount)
                .Select(i => ("levels.steps." + i, (stepsBefore + i) / UpgradeCount)).ToArray());
            yield return Load();
            yield return PlayOnce(level, 0, ExpertPlayerHurt);
            File.AppendAllText("Logs/TowlineLevels.txt", $"expert on level {level + 1} with {stepsBefore} upgrades: won "
                + $"{_flow.Result.Won}, waves {_flow.Result.WavesCleared}, armour left {_unit.Health.Fraction:P0}\n");
            Assert.IsFalse(_flow.Result.Won);
        }

        private IEnumerator PlayOnce(int level, int attempt, float hurt)
        {
            _flow.Play(level);
            Hurry(4f);
            LevelAutopilot pilot = new LevelAutopilot(_vehicle, _gun, _input, hurt < 1f);
            int picture = 0;
            float nextPicture = 12f;
            int seen = Camera.main.cullingMask;
            while (_flow.State == LevelState.Playing && _run.SecondsPlayed < 600f)
            {
                pilot.Tick(Time.deltaTime);
                // Stands in for the dodging of single shells that the automatic player cannot do.
                _unit.Health.DamageFactor *= hurt;

                // Drawing nothing between two pictures makes the whole campaign several times faster.
                bool isPicture = _run.SecondsPlayed > nextPicture;
                Camera.main.cullingMask = isPicture ? seen : 0;
                if (isPicture)
                {
                    nextPicture += 24f;
                    ScreenCapture.CaptureScreenshot($"Logs/Demo/level{level + 1}-{attempt}-{picture++:00}.png");
                }

                yield return null;
            }

            Camera.main.cullingMask = seen;
            yield return new WaitForSecondsRealtime(3f);
            ScreenCapture.CaptureScreenshot($"Logs/Demo/level{level + 1}-{attempt}-result.png");
            yield return new WaitForSecondsRealtime(0.2f);
        }

        /// <summary>Buys the cheapest upgrade again and again, as an impatient player would.</summary>
        private static void SpendEverything(LevelShopService shop)
        {
            LevelUpgradeConfig next;
            do
            {
                next = shop.Upgrades.Where(shop.CanBuy).OrderBy(shop.PriceOf).FirstOrDefault();
            }
            while (next != null && shop.TryBuy(next));
        }

        private static void OwnUpgrades(int steps)
        {
            Remember(Enumerable.Range(0, UpgradeCount).Select(i => ("levels.steps." + i, steps)).ToArray());
        }

        /// <summary>Writes into the test's save file, for the next time the scene is loaded.</summary>
        private static void Remember(params (string key, int value)[] items)
        {
            PersistenceManagerComponent running = Object.FindObjectOfType<PersistenceManagerComponent>();
            if (running != null)
            {
                running.Save();
            }

            SaveFileService file = PersistenceManagerComponent.Open();
            foreach ((string key, int value) in items)
            {
                file.Store(key, value);
            }

            file.Write();
        }

        private IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("Levels");
            yield return null;
            Find();
        }

        private void Find()
        {
            _input = ServiceLocator.Get<IPlayerInputService>();
            _settings = ServiceLocator.Get<IGameSettingsService>();
            _flow = ServiceLocator.Get<LevelFlowService>();
            _run = ServiceLocator.Get<LevelRunService>();
            _vehicle = Object.FindObjectOfType<VehicleComponent>().transform;
            _unit = Object.FindObjectsOfType<HealthComponent>().Single(item => item.IsPlayer);
            _gun = Object.FindObjectsOfType<WeaponComponent>().Single(item => item.Weapon.Config.usesAccuracySystem);
        }

        /// <summary>For people to look at afterwards.</summary>
        private static IEnumerator Picture(string name)
        {
            Directory.CreateDirectory("Logs/Demo");
            ScreenCapture.CaptureScreenshot($"Logs/Demo/{name}.png");
            yield return null;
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
            LevelNavigator navigator = new LevelNavigator(Object.FindObjectOfType<LevelAreaComponent>());
            for (float time = 0f; time < seconds; time += Time.deltaTime)
            {
                Vector3 way = (place - _vehicle.position).WithoutHeight();
                if (way.magnitude < 2f)
                {
                    break;
                }

                _input.SetTouchMove(LevelAutopilot.Stick(way.magnitude < 6f ? way : navigator.Way(_vehicle.position, place)));
                yield return null;
            }

            _input.SetTouchMove(Vector2.zero);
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
