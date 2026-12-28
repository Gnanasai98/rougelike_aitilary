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

        [SerializeField] private LevelState state;
        [Tooltip("Optional card that grows a little as the screen appears.")]
        [SerializeField] private RectTransform card;

        private LevelFlowService _flow;
        private CanvasGroup _group;

        private bool IsShown => _flow.State == state;

        private void Start()
        {
            _group = GetComponent<CanvasGroup>();
            _flow = ServiceLocator.Get<LevelFlowService>();
            Apply(IsShown ? 1f : 0f);
        }

        private void Update()
        {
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
                card.localScale = Vector3.one * Mathf.Lerp(StartScale, 1f, 1f - (1f - alpha) * (1f - alpha));
            }
        }
    }
}
