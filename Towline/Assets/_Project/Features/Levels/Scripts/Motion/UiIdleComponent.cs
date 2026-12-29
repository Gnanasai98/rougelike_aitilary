using UnityEngine;

namespace Towline.Levels
{
    /// <summary>Small endless movement that keeps a screen alive: floating, breathing or turning.</summary>
    public sealed class UiIdleComponent : MonoBehaviour
    {
        [Tooltip("Up and down, in canvas units.")]
        [SerializeField] private float floatDistance;
        [Tooltip("How much larger it gets.")]
        [SerializeField] private float breath;
        [SerializeField] private float tiltDegrees;
        [SerializeField] private float turnDegreesPerSecond;
        [SerializeField] private float period = 3f;

        private RectTransform _rect;
        private Vector2 _place;
        private float _time;
        private float _turn;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _place = _rect.anchoredPosition;
        }

        private void Update()
        {
            _time += Time.unscaledDeltaTime;
            _turn += turnDegreesPerSecond * Time.unscaledDeltaTime;
            float wave = Mathf.Sin(_time / period * Mathf.PI * 2f);
            if (floatDistance > 0f)
            {
                _rect.anchoredPosition = _place + Vector2.up * (floatDistance * wave);
            }

            if (breath > 0f)
            {
                _rect.localScale = Vector3.one * (1f + breath * (wave * 0.5f + 0.5f));
            }

            _rect.localRotation = Quaternion.Euler(0f, 0f, _turn + tiltDegrees * wave);
        }
    }
}
