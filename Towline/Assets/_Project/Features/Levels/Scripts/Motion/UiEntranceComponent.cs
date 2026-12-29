using UnityEngine;

namespace Towline.Levels
{
    /// <summary>Slides and grows into its place each time its screen appears, a moment after the things before it.</summary>
    public sealed class UiEntranceComponent : MonoBehaviour
    {
        [SerializeField] private float delay;
        [SerializeField] private float seconds = 0.45f;
        [Tooltip("Where it comes from, seen from its place.")]
        [SerializeField] private Vector3 from = new Vector3(0f, -90f, 0f);
        [SerializeField] private float startScale = 0.8f;

        private LevelScreenComponent _screen;
        private RectTransform _rect;
        private Vector2 _place;
        private bool _isMoving = true;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _place = _rect.anchoredPosition;
            _screen = GetComponentInParent<LevelScreenComponent>(true);
        }

        private void Update()
        {
            float progress = (_screen.SecondsShown - delay) / seconds;
            if (progress >= 1f && !_isMoving)
            {
                return;
            }

            _isMoving = progress < 1f;
            float eased = progress <= 0f ? 0f : Ease.OutBack(progress);
            _rect.anchoredPosition = _place + (Vector2)from * (1f - eased);
            _rect.localScale = Vector3.one * Mathf.LerpUnclamped(startScale, 1f, eased);
        }
    }
}
