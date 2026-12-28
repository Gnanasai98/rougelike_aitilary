using Towline.Levels;
using UnityEngine;

namespace Towline.EditorTools
{
    /// <summary>The waves and rewards of the three levels, as first written. The saved assets can be tuned afterwards.</summary>
    internal static class LevelContent
    {
        public static Object[] Build()
        {
            return new Object[]
            {
                Level("Level1", "PLANT AND LEARN", "Stop to plant the gun. Move before the tanks hit you.",
                    new[] { LevelUpgrade.FasterDeploy },
                    Wave("Slow planes: stop, plant, shoot them down",
                        Group(LevelEnemyKind.SlowPlane, 3, LevelSide.North, 0f, 5f)),
                    Wave("A tank from the left: do not stand still for long",
                        Group(LevelEnemyKind.Fighter, 2, LevelSide.East, 0f, 6f),
                        Group(LevelEnemyKind.Tank, 1, LevelSide.West, 3f, 0f)),
                    Wave("Tanks from both sides",
                        Group(LevelEnemyKind.Fighter, 1, LevelSide.North, 0f, 0f),
                        Group(LevelEnemyKind.Fighter, 1, LevelSide.South, 4f, 0f),
                        Group(LevelEnemyKind.Tank, 1, LevelSide.West, 2f, 0f),
                        Group(LevelEnemyKind.Tank, 1, LevelSide.East, 8f, 0f))),
                Level("Level2", "FLANKS", "The ridge hides one side. Watch both.",
                    new[] { LevelUpgrade.BetterIdleAccuracy, LevelUpgrade.StrongerCannon },
                    Wave("Four planes, one after another",
                        Group(LevelEnemyKind.SlowPlane, 1, LevelSide.North, 0f, 0f),
                        Group(LevelEnemyKind.Fighter, 1, LevelSide.West, 5f, 0f),
                        Group(LevelEnemyKind.Fighter, 1, LevelSide.North, 10f, 0f),
                        Group(LevelEnemyKind.Fighter, 1, LevelSide.East, 15f, 0f)),
                    Wave("Two tanks behind the ridge",
                        Group(LevelEnemyKind.Fighter, 2, LevelSide.West, 0f, 5f),
                        Group(LevelEnemyKind.Tank, 2, LevelSide.East, 2f, 4f)),
                    Wave("Both flanks at once, and a fast scout car on the road",
                        Group(LevelEnemyKind.Fighter, 3, LevelSide.North, 0f, 6f),
                        Group(LevelEnemyKind.Tank, 1, LevelSide.West, 3f, 0f),
                        Group(LevelEnemyKind.Tank, 1, LevelSide.East, 6f, 0f),
                        Group(LevelEnemyKind.ScoutCar, 1, LevelSide.South, 14f, 0f)),
                    Wave("These tanks stop and shoot from afar",
                        Group(LevelEnemyKind.Strafer, 1, LevelSide.North, 0f, 0f),
                        Group(LevelEnemyKind.GunTank, 1, LevelSide.West, 3f, 0f),
                        Group(LevelEnemyKind.GunTank, 1, LevelSide.East, 9f, 0f))),
                Level("Level3", "COMMITMENT", "The bastion hits harder, but has only one way out.",
                    new[] { LevelUpgrade.DesertPaint, LevelUpgrade.OutriggerReinforcement },
                    Wave("Both ends of the bridge",
                        Group(LevelEnemyKind.Fighter, 2, LevelSide.East, 0f, 6f),
                        Group(LevelEnemyKind.Tank, 1, LevelSide.North, 3f, 0f)),
                    Wave("Many planes now, tanks later",
                        Group(LevelEnemyKind.SlowPlane, 2, LevelSide.West, 0f, 4f),
                        Group(LevelEnemyKind.Fighter, 3, LevelSide.East, 3f, 5f),
                        Group(LevelEnemyKind.Tank, 1, LevelSide.South, 18f, 0f),
                        Group(LevelEnemyKind.Tank, 1, LevelSide.North, 22f, 0f)),
                    Wave("A heavy tank pushes along the bridge",
                        Group(LevelEnemyKind.Strafer, 2, LevelSide.West, 0f, 7f),
                        Group(LevelEnemyKind.HeavyTank, 1, LevelSide.North, 2f, 0f)),
                    Wave("Bomber: plant only while its bay is open, then get out of the red rings",
                        Group(LevelEnemyKind.Bomber, 1, LevelSide.North, 0f, 0f),
                        Group(LevelEnemyKind.Fighter, 2, LevelSide.East, 8f, 9f),
                        Group(LevelEnemyKind.Tank, 1, LevelSide.South, 12f, 0f),
                        Group(LevelEnemyKind.Tank, 1, LevelSide.North, 26f, 0f)))
            };
        }

        private static LevelConfig Level(
            string name, string title, string goal, LevelUpgrade[] rewards, params LevelWaveConfig[] waves)
        {
            return BuilderAssets.Config<LevelConfig>("Levels", name, level =>
            {
                level.title = title;
                level.goal = goal;
                level.rewards = rewards;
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
