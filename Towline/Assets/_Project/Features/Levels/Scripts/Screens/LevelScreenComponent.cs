using Towline.Core;
using UnityEngine;

namespace Towline.Levels
{
    /// <summary>Fades a screen in while the game is in one of its states. Works while time is frozen.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class LevelScreenComponent : MonoBehaviour
    {
        private const float FadeSeconds = 0.22f;
        private const float StartScale = 0.86f;
        private const float LongestStep = 0.05f;

        [SerializeField] private LevelState state;
        [Tooltip("Optional card that grows a little as the screen appears.")]
        [SerializeField] private RectTransform card;

        private LevelFlowService _flow;
        private CanvasGroup _group;

        /// <summary>How long the screen has been open. 0 while it is closed.</summary>
        public float SecondsShown { get; private set; }
        private bool IsShown => _flow.State == state;

        private void Start()
        {
            _group = GetComponent<CanvasGroup>();
            _flow = ServiceLocator.Get<LevelFlowService>();
            Apply(IsShown ? 1f : 0f);
        }

        private void Update()
        {
            // A long hitch while a level is put in place would swallow the entrance.
            SecondsShown = IsShown ? SecondsShown + Mathf.Min(Time.unscaledDeltaTime, LongestStep) : 0f;
            float target = IsShown ? 1f : 0f;
            if (!Mathf.Approximately(_group.alpha, target) || _group.interactable != IsShown)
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
                card.localScale = Vector3.one * Mathf.LerpUnclamped(StartScale, 1f, Ease.OutBack(alpha));
            }
        }
    }
}
