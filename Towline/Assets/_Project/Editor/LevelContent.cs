using Towline.Levels;
using UnityEngine;

namespace Towline.EditorTools
{
    /// <summary>
    /// The waves of the three levels, as first written. The first waves of a level can be beaten without upgrades; the
    /// last ones need some. The saved assets can be tuned afterwards.
    /// </summary>
    internal static class LevelContent
    {
        public static Object[] Build()
        {
            return new Object[]
            {
                Level("Level1", "PLANT AND LEARN", "Stop to plant the gun. Move before the tanks hit you.",
                    new Vector2(1f, 1.4f), new Vector2(1f, 1.9f), new Vector2(0.11f, 0.2f), 1.3f, 10, 120, 4, false,
                    Wave("Slow planes: stop, plant, shoot them down",
                        Group(LevelEnemyKind.SlowPlane, 3, LevelSide.North, 0f, 4f)),
                    Wave("A tank from the left: do not stand still for long",
                        Group(LevelEnemyKind.Fighter, 2, LevelSide.East, 0f, 5f),
                        Group(LevelEnemyKind.Tank, 1, LevelSide.West, 2f, 0f)),
                    Wave("Tanks from both sides",
                        Group(LevelEnemyKind.Fighter, 3, LevelSide.North, 0f, 4f),
                        Group(LevelEnemyKind.Tank, 1, LevelSide.West, 1f, 0f),
                        Group(LevelEnemyKind.Tank, 1, LevelSide.East, 5f, 0f)),
                    Wave("A fast scout car: keep moving",
                        Group(LevelEnemyKind.SlowPlane, 2, LevelSide.West, 0f, 3f),
                        Group(LevelEnemyKind.Fighter, 3, LevelSide.South, 2f, 4f),
                        Group(LevelEnemyKind.Tank, 2, LevelSide.North, 0f, 4f),
                        Group(LevelEnemyKind.ScoutCar, 1, LevelSide.East, 8f, 0f)),
                    Wave("They come from every side",
                        Group(LevelEnemyKind.Fighter, 4, LevelSide.North, 0f, 4f),
                        Group(LevelEnemyKind.Strafer, 1, LevelSide.East, 6f, 0f),
                        Group(LevelEnemyKind.Tank, 2, LevelSide.West, 0f, 5f),
                        Group(LevelEnemyKind.Tank, 2, LevelSide.East, 3f, 5f))),
                Level("Level2", "FLANKS", "The long wood hides one side. Watch both.",
                    new Vector2(1.4f, 2.2f), new Vector2(1.5f, 3f), new Vector2(0.08f, 0.15f), 1.7f, 28, 220, 6, false,
                    Wave("Planes, one after another",
                        Group(LevelEnemyKind.SlowPlane, 2, LevelSide.North, 0f, 4f),
                        Group(LevelEnemyKind.Fighter, 3, LevelSide.West, 4f, 4f)),
                    Wave("Two tanks behind the wood",
                        Group(LevelEnemyKind.Fighter, 3, LevelSide.West, 0f, 5f),
                        Group(LevelEnemyKind.Tank, 2, LevelSide.East, 1f, 4f)),
                    Wave("Both flanks at once, and fast scout cars on the road",
                        Group(LevelEnemyKind.Fighter, 3, LevelSide.North, 0f, 5f),
                        Group(LevelEnemyKind.Tank, 1, LevelSide.West, 1f, 0f),
                        Group(LevelEnemyKind.Tank, 1, LevelSide.East, 4f, 0f),
                        Group(LevelEnemyKind.ScoutCar, 2, LevelSide.South, 8f, 4f)),
                    Wave("These tanks stop and shoot from afar: drive at them",
                        Group(LevelEnemyKind.Strafer, 2, LevelSide.North, 0f, 6f),
                        Group(LevelEnemyKind.GunTank, 1, LevelSide.West, 1f, 0f),
                        Group(LevelEnemyKind.GunTank, 2, LevelSide.East, 4f, 5f)),
                    Wave("Everything they have left",
                        Group(LevelEnemyKind.Fighter, 4, LevelSide.West, 0f, 4f),
                        Group(LevelEnemyKind.Strafer, 1, LevelSide.South, 6f, 0f),
                        Group(LevelEnemyKind.Tank, 2, LevelSide.North, 0f, 5f),
                        Group(LevelEnemyKind.GunTank, 2, LevelSide.East, 4f, 5f),
                        Group(LevelEnemyKind.ScoutCar, 2, LevelSide.South, 10f, 4f))),
                Level("Level3", "THE BOMBER", "Two bridges, and a bomber that only opens up to strike.",
                    new Vector2(2.3f, 3.4f), new Vector2(2.2f, 3.8f), new Vector2(0.07f, 0.13f), 2.6f, 46, 500, 15, true,
                    Wave("Both ends of the bridge",
                        Group(LevelEnemyKind.Fighter, 3, LevelSide.East, 0f, 5f),
                        Group(LevelEnemyKind.Tank, 1, LevelSide.North, 1f, 0f),
                        Group(LevelEnemyKind.Tank, 1, LevelSide.South, 6f, 0f)),
                    Wave("Many planes now, tanks later",
                        Group(LevelEnemyKind.SlowPlane, 2, LevelSide.West, 0f, 4f),
                        Group(LevelEnemyKind.Fighter, 3, LevelSide.East, 3f, 4f),
                        Group(LevelEnemyKind.Tank, 1, LevelSide.South, 12f, 0f),
                        Group(LevelEnemyKind.Tank, 1, LevelSide.North, 15f, 0f)),
                    Wave("A heavy tank pushes along the bridge",
                        Group(LevelEnemyKind.Strafer, 2, LevelSide.West, 0f, 7f),
                        Group(LevelEnemyKind.HeavyTank, 1, LevelSide.North, 1f, 0f),
                        Group(LevelEnemyKind.ScoutCar, 2, LevelSide.South, 8f, 4f)),
                    Wave("Bomber: plant only while its bay is open, then get out of the red rings",
                        Group(LevelEnemyKind.Bomber, 1, LevelSide.North, 0f, 0f),
                        Group(LevelEnemyKind.Fighter, 4, LevelSide.East, 8f, 9f),
                        Group(LevelEnemyKind.Tank, 2, LevelSide.South, 12f, 14f),
                        Group(LevelEnemyKind.GunTank, 1, LevelSide.North, 26f, 0f),
                        Group(LevelEnemyKind.ScoutCar, 1, LevelSide.North, 40f, 0f)))
            };
        }

        /// <param name="health">In the first and in the last wave.</param>
        /// <param name="damage">In the first and in the last wave.</param>
        /// <param name="missing">What each missing upgrade step adds to armour and damage in the last wave.</param>
        private static LevelConfig Level(string name, string title, string goal, Vector2 health, Vector2 damage,
            Vector2 missing, float money, int steps, int coins, int diamonds, bool boss, params LevelWaveConfig[] waves)
        {
            return BuilderAssets.Config<LevelConfig>("Levels", name, level =>
            {
                level.title = title;
                level.goal = goal;
                level.enemyHealth = health.x;
                level.lastWaveHealth = health.y;
                level.enemyCoins = money;
                level.enemyDamage = damage.x;
                level.lastWaveDamage = damage.y;
                level.recommendedSteps = steps;
                level.healthPerMissingStep = missing.x;
                level.damagePerMissingStep = missing.y;
                level.winCoins = coins;
                level.winDiamonds = diamonds;
                level.hasBoss = boss;
                level.waves = waves;
            });
        }

        private static LevelWaveConfig Wave(string hint, params LevelSpawnConfig[] spawns)
        {
            return new LevelWaveConfig { hint = hint, spawns = spawns };
        }

        private static LevelSpawnConfig Group(
            LevelEnemyKind kind, int count, LevelSide side, float delay, float spacing)
        {
            return new LevelSpawnConfig { kind = kind, count = count, side = side, delay = delay, spacing = spacing };
        }
    }
}
