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
using UnityEngine.UI;

namespace Towline.Tests
{
    /// <summary>
    /// Plays the real levels scene through the player's own input. The saved progress of whoever works on the game is
    /// put back afterwards.
    /// </summary>
    public sealed class LevelPlayTests
    {
        private const int MostTries = 14;
        private const int EveryUpgradeSteps = 5;
        private static readonly int UpgradeCount = System.Enum.GetValues(typeof(LevelUpgrade)).Length;
        private static readonly string[] SavedKeys =
            new[]
            {
                "levels.reached", "levels.grade.0", "levels.grade.1", "levels.grade.2", "levels.wallet.0", "levels.wallet.1"
            }.Concat(Enumerable.Range(0, UpgradeCount).Select(i => "levels.steps." + i)).ToArray();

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
            Vector2 limits = area.PlayerLimits;
            foreach (Vector2 corner in new[] { Vector2.zero, Vector2.one, -Vector2.one, new Vector2(1f, -1f), Vector2.up })
            {
                Vector3 player = area.NearestForPlayer(new Vector3(corner.x * limits.x, 0f, corner.y * limits.y));
                area.Routes.SetGoal(player);
                foreach (LevelSide side in new[] { LevelSide.North, LevelSide.East, LevelSide.South, LevelSide.West })
                {
                    // Nothing drives in from the sea.
                    if (level == 2 && (side == LevelSide.East || side == LevelSide.West))
                    {
                        continue;
                    }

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
        public IEnumerator PlayerDrivesFarWithoutBeingStopped([Values(0, 1, 2)] int level)
        {
            MakeUnbreakable();
            _flow.Play(level);
            Hurry(3f);
            Vector3[] places = level == 2
                ? new[] { new Vector3(0f, 0f, 70f), new Vector3(40f, 0f, 60f), new Vector3(40f, 0f, -70f), new Vector3(0f, 0f, -60f) }
                : new[] { new Vector3(45f, 0f, 20f), new Vector3(20f, 0f, 60f), new Vector3(-35f, 0f, 15f), new Vector3(-20f, 0f, -60f) };
            foreach (Vector3 place in places)
            {
                yield return DriveTo(place, 30f);
                Assert.Less((place - _vehicle.position).WithoutHeight().magnitude, 3f, $"stuck at {_vehicle.position}");
            }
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
            pickups.Drop(Object.FindObjectOfType<LevelAreaComponent>(), new Vector3(0f, 10f, 24f), 9, 1);
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(0, wallet.Amount(LevelCurrency.Coin));
            yield return DriveTo(new Vector3(0f, 0f, 24f), 8f);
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
            for (float east = -80f; east <= 80f; east += 16f)
            {
                pickups.Drop(area, new Vector3(east, 10f, east * 0.6f), 6, 1);
            }

            yield return new WaitForSeconds(1f);
            foreach (LevelPickupComponent pickup in pickups.Lying)
            {
                Vector3 place = pickup.transform.position;
                Assert.IsTrue(area.Routes.CanReachGoal(place), $"{place}");
                Assert.Greater(place.y, 0.2f, $"in the water at {place}");
            }
        }

        [UnityTest]
        public IEnumerator EveryUpgradeCardHasItsOwnPictureAndCanBeBought()
        {
            PlayerPrefs.SetInt("levels.wallet.0", 1000);
            PlayerPrefs.SetInt("levels.wallet.1", 50);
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
            Vector2 limits = Object.FindObjectOfType<LevelAreaComponent>().PlayerLimits;
            foreach (Vector2 way in new[] { Vector2.up, Vector2.right, Vector2.down, Vector2.left, new Vector2(-1f, 1f) })
            {
                _input.SetTouchMove(way);
                yield return new WaitForSeconds(16f);
                Assert.LessOrEqual(Mathf.Abs(_vehicle.position.x), limits.x);
                Assert.LessOrEqual(Mathf.Abs(_vehicle.position.z), limits.y);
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
            factory.Prepare(_run.Level, _run.WaveCount);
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

        /// <summary>
        /// A simple player fights, loses, spends what it earned and tries again, from a new game to the last level.
        /// Every level has to take a few tries, and none may be a wall.
        /// </summary>
        [UnityTest, Timeout(3600000)]
        public IEnumerator FightingLosingAndUpgradingLeadsThroughAllLevels()
        {
            Directory.CreateDirectory("Logs/Demo");
            PlayerPrefs.DeleteKey("levels.reached");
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
                    yield return PlayOnce(level, count);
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

            File.AppendAllText("Logs/TowlineLevels.txt", $"tries: {string.Join(", ", tries)}\n");
            Assert.That(tries[0], Is.InRange(2, 5));
            Assert.That(tries[1], Is.InRange(2, 7));
            Assert.That(tries[2], Is.InRange(3, 10));
        }

        private IEnumerator PlayOnce(int level, int attempt)
        {
            _flow.Play(level);
            Hurry(4f);
            LevelAutopilot pilot = new LevelAutopilot(_vehicle, _gun, _input);
            int picture = 0;
            float nextPicture = 12f;
            int seen = Camera.main.cullingMask;
            while (_flow.State == LevelState.Playing && _run.SecondsPlayed < 600f)
            {
                pilot.Tick(Time.deltaTime);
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
            yield return new WaitForSecondsRealtime(0.6f);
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
            for (int i = 0; i < UpgradeCount; i++)
            {
                PlayerPrefs.SetInt("levels.steps." + i, steps);
            }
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
