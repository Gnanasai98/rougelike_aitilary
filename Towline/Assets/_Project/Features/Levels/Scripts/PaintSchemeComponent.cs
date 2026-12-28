using System;
using Towline.Core;
using UnityEngine;

namespace Towline.Levels
{
    /// <summary>Swaps the unit's paint once the player has won the last level.</summary>
    public sealed class PaintSchemeComponent : MonoBehaviour
    {
        [Tooltip("Each standard material, and at the same place in the other list its desert version.")]
        [SerializeField] private Material[] standard;
        [SerializeField] private Material[] desert;
        [SerializeField] private Renderer[] renderers;

        [Tooltip("Winning this level, counted from 0, earns the desert paint.")]
        [SerializeField] private int earnedByLevel = 2;

        private LevelProgressService _progress;

        private void Start()
        {
            _progress = ServiceLocator.Get<LevelProgressService>();
            _progress.Changed += Apply;
            Apply();
        }

        private void Apply()
        {
            if (!_progress.IsWon(earnedByLevel))
            {
                return;
            }

            foreach (Renderer item in renderers)
            {
                int index = Array.IndexOf(standard, item.sharedMaterial);
                if (index >= 0)
                {
                    item.sharedMaterial = desert[index];
                }
            }
        }
    }
}
