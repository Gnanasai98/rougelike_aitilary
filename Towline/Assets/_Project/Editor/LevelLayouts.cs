using UnityEngine;

namespace Towline.EditorTools
{
    /// <summary>
    /// The plans of the three levels. The first follows the hand-drawn sketch: wide bays round a block of houses. The
    /// scene is only as good as these lines, so change them here and build the levels scene again.
    /// </summary>
    internal static class LevelLayouts
    {
        public static LevelLayout Crossroad()
        {
            return new LevelLayout
            {
                Name = "Level1_Crossroad",
                Tiles = 17,
                Start = new Vector2(-78f, -28f),
                StartHeading = 90f,
                Borders = new[]
                {
                    new LevelLine("tttfbfhhhwwwwttttfffbhff",
                        -119, 54, -68, 81, -26, 93, 10, 108, 40, 87, 58, 55, 82, 49, 96, 33, 86, 0, 100, -17,
                        133, -27, 145, -57, 121, -79, 100, -99, 76, -107, 28, -108, -8, -81, -25, -73, -62, -95,
                        -92, -107, -122, -90, -136, -60, -141, -6, -124, 24)
                },
                Islands = new[]
                {
                    new LevelLine("b",
                        -25, -33, -27, -13, -8, 8, 16, 16, 41, 13, 55, -6, 65, -35, 40, -37, 10, -29),
                    new LevelLine("t",
                        63, -63, 65, -51, 89, -44, 109, -60, 111, -79, 99, -103, 77, -110, 69, -90),
                    new LevelLine("r",
                        -86, 20, -76, 30, -64, 26, -66, 14, -80, 11),
                    new LevelLine("f",
                        4, 84, 18, 86, 26, 72, 22, 60, 8, 58, 2, 70)
                },
                Roads = new[]
                {
                    (new Vector2(-180f, -20f), new Vector2(-40f, -20f)),
                    (new Vector2(-40f, -60f), new Vector2(-40f, 180f)),
                    (new Vector2(-40f, 40f), new Vector2(180f, 40f)),
                    (new Vector2(-40f, -60f), new Vector2(20f, -60f)),
                    (new Vector2(20f, -60f), new Vector2(20f, -180f))
                },
                Gates = new[]
                {
                    (new Vector2(-40f, 0f), 0),
                    (new Vector2(0f, 40f), 1),
                    (new Vector2(20f, 0f), 2),
                    (new Vector2(0f, -20f), 3)
                },
                StrongSpots = new[] { new Vector2(-80f, 60f), new Vector2(40f, -80f) },
                RiskySpots = new[] { new Vector2(-100f, -80f), new Vector2(120f, -40f) },
                Props = new[]
                {
                    ("Field", -60f, 66f, 0f), ("Field", -60f, 56f, 0f), ("Hay", -98f, 46f, 30f),
                    ("Hay", -66f, 44f, 80f), ("Signpost", -33.5f, 47f, 20f), ("Cart", 72f, 24f, 60f),
                    ("Crates", -28f, 56f, 40f), ("Hay", -104f, -48f, 45f), ("Field", 60f, -72f, 0f),
                    ("Bush", -54f, -46f, 0f), ("Bush", -4f, 34f, 40f), ("Bush", -20f, 86f, 0f),
                    ("Hay", -72f, -88f, 10f)
                }
            };
        }

        public static LevelLayout Flanks()
        {
            return new LevelLayout
            {
                Name = "Level2_Flanks",
                Tiles = 17,
                Start = new Vector2(-60f, -20f),
                StartHeading = 0f,
                Borders = new[]
                {
                    new LevelLine("ttfffwwtttthhhffwwtttbbh",
                        -120, 96, -80, 122, -34, 116, -6, 92, 26, 90, 48, 120, 92, 126, 126, 98, 130, 58, 124, 28,
                        124, -6, 138, -36, 134, -84, 96, -112, 54, -104, 34, -78, 4, -76, -20, -104, -66, -118,
                        -112, -98, -124, -58, -104, -24, -106, 14, -130, 52)
                },
                Islands = new[]
                {
                    new LevelLine("h",
                        14, 58, 4, 30, 8, -4, 2, -34, 12, -50, 24, -40, 26, -6, 24, 30, 28, 56),
                    new LevelLine("b",
                        -108, 58, -92, 48, -80, 56, -80, 76, -94, 84, -108, 76),
                    new LevelLine("r",
                        58, -10, 68, -22, 82, -16, 80, 0, 64, 2),
                    new LevelLine("t",
                        64, 64, 80, 58, 88, 70, 76, 80, 64, 76)
                },
                Roads = new[]
                {
                    (new Vector2(-60f, -180f), new Vector2(-60f, 180f)),
                    (new Vector2(-60f, -60f), new Vector2(180f, -60f)),
                    (new Vector2(100f, -60f), new Vector2(100f, 180f))
                },
                Gates = new[]
                {
                    (new Vector2(-60f, 0f), 0),
                    (new Vector2(100f, 0f), 0),
                    (new Vector2(0f, -60f), 1),
                    (new Vector2(-60f, 0f), 2)
                },
                StrongSpots = new[] { new Vector2(-100f, -60f), new Vector2(60f, 100f) },
                RiskySpots = new[] { new Vector2(60f, 40f), new Vector2(100f, -90f), new Vector2(-40f, 100f) },
                Props = new[]
                {
                    ("Field", -90f, -84f, 0f), ("Field", -80f, -84f, 0f), ("Cart", -46f, 40f, 80f),
                    ("Hay", -84f, 20f, 10f), ("Hay", -40f, -86f, 40f), ("Signpost", -53f, -52f, 0f),
                    ("Crates", -46f, -34f, 20f), ("Field", 46f, -86f, 0f), ("Hay", 112f, 40f, 30f),
                    ("Bush", -34f, 10f, 0f), ("Bush", 48f, 24f, 70f), ("Bush", 84f, -34f, 0f),
                    ("Lamp", 106.5f, -53f, 180f)
                }
            };
        }

        public static LevelLayout Bridges()
        {
            return new LevelLayout
            {
                Name = "Level3_Bridge",
                Tiles = 21,
                Start = new Vector2(0f, -40f),
                StartHeading = 0f,
                Borders = new[]
                {
                    new LevelLine("wwwwwthbbfftttfftt",
                        -134, 22, -84, 27, -30, 27, 30, 27, 84, 27, 132, 22, 146, -20, 124, -54, 138, -100, 108, -142,
                        58, -150, 26, -128, -14, -132, -44, -156, -96, -148, -140, -118, -128, -72, -146, -30),
                    new LevelLine("wwwwthbbht",
                        -92, 134, -30, 134, 30, 134, 92, 134, 108, 156, 84, 178, 30, 182, -30, 180, -86, 180,
                        -108, 158)
                },
                Islands = new[]
                {
                    new LevelLine("b",
                        -34, -78, -20, -96, 8, -98, 26, -84, 20, -66, -10, -62),
                    new LevelLine("r",
                        78, -28, 90, -40, 106, -32, 102, -14, 84, -12),
                    new LevelLine("f",
                        -106, -34, -92, -48, -78, -38, -80, -20, -98, -18)
                },
                Roads = new[]
                {
                    (new Vector2(-60f, 20f), new Vector2(-60f, -220f)),
                    (new Vector2(60f, 20f), new Vector2(60f, -220f)),
                    (new Vector2(-60f, -20f), new Vector2(60f, -20f)),
                    (new Vector2(-60f, 140f), new Vector2(-60f, 220f)),
                    (new Vector2(60f, 140f), new Vector2(60f, 220f))
                },
                Gates = new[]
                {
                    (new Vector2(-60f, 0f), 0),
                    (new Vector2(60f, 0f), 0),
                    (new Vector2(-60f, 0f), 2),
                    (new Vector2(60f, 0f), 2)
                },
                StrongSpots = new[] { new Vector2(-100f, -100f) },
                RiskySpots = new[] { new Vector2(0f, 160f), new Vector2(100f, -100f), new Vector2(120f, 0f) },
                Water = new Vector2(30f, 130f),
                BridgesEast = new[] { -60f, 60f },
                Props = new[]
                {
                    ("Lamp", -51f, 8f, 0f), ("Lamp", 51f, 8f, 180f), ("Cart", -30f, 8f, 70f),
                    ("Signpost", -66.5f, -13f, 0f), ("Hay", -100f, -128f, 0f), ("Field", 30f, -114f, 0f),
                    ("Field", 40f, -114f, 0f), ("Crates", 72f, -60f, 20f), ("Bush", -26f, -46f, 0f),
                    ("Bush", 40f, -46f, 0f), ("Hay", -116f, 4f, 30f), ("Hay", -84f, 150f, 20f),
                    ("Crates", 84f, 152f, 20f), ("Bush", 20f, 146f, 0f)
                }
            };
        }
    }
}
