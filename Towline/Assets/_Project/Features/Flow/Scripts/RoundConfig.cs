using Towline.Sandbox;
using UnityEngine;

namespace Towline.Flow
{
    /// <summary>What ends a round and what it is worth.</summary>
    [CreateAssetMenu(menuName = "Towline/Round Config")]
    public sealed class RoundConfig : ScriptableObject
    {
        [Tooltip("Hold out this long to be extracted.")]
        public float roundSeconds = 120f;
        [Tooltip("The round is lost when this runs out.")]
        public float armour = 100f;

        [Header("Waves")]
        public float secondsPerWave = 30f;
        [Tooltip("Extra enemies that join at the start of each wave after the first, and stay in the round.")]
        public int extraTanksPerWave = 1;
        public int extraPlanesPerWave = 1;

        [Header("Score")]
        public int boardPoints = 50;
        public int tankPoints = 100;
        public int balloonPoints = 75;
        public int planePoints = 150;
        [Tooltip("Added when the unit is extracted.")]
        public int extractionPoints = 500;

        public int PointsFor(SandboxTargetType type)
        {
            switch (type)
            {
                case SandboxTargetType.StaticGround: return boardPoints;
                case SandboxTargetType.MovingTank: return tankPoints;
                case SandboxTargetType.StaticAir: return balloonPoints;
                default: return planePoints;
            }
        }
    }
}
