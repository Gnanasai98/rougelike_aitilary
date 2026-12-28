using System;
using Towline.Core;
using Towline.Flow;
using UnityEngine;

namespace Towline.Screens
{
    /// <summary>Fades a screen in while the game is in one of its states. Works while time is frozen.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class ScreenComponent : MonoBehaviour
    {
        private const float FadeSeconds = 0.22f;
        private const float StartScale = 0.86f;

        [SerializeField] private GameState[] states;
        [Tooltip("Optional card that grows a little as the screen appears.")]
        [SerializeField] private RectTransform card;

        private GameFlowService _flow;
        private CanvasGroup _group;

        private void Start()
        {
            _group = GetComponent<CanvasGroup>();
            _flow = ServiceLocator.Get<GameFlowService>();
            Apply(IsShown ? 1f : 0f);
        }

        private bool IsShown => Array.IndexOf(states, _flow.State) >= 0;

        private void Update()
        {
            float target = IsShown ? 1f : 0f;
            if (!Mathf.Approximately(_group.alpha, target))
            {
                Apply(Mathf.MoveTowards(_group.alpha, target, Time.unscaledDeltaTime / FadeSeconds));
            }
        }

        private void Apply(float alpha)
        {
            _group.alpha = alpha;
            _group.interactable = IsShown;
            _group.blocksRaycasts = IsShown;
            if (card != null)
            {
                // Overshoots slightly, then settles.
                float grown = 1f + 1.9f * Mathf.Pow(alpha - 1f, 3f) + 0.9f * Mathf.Pow(alpha - 1f, 2f);
                card.localScale = Vector3.one * Mathf.LerpUnclamped(StartScale, 1f, grown);
            }
        }
    }
}
