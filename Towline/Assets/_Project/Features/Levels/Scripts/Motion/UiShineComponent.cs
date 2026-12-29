using UnityEngine;

namespace Towline.Levels
{
    /// <summary>Lets a band of light run over an important button from time to time.</summary>
    public sealed class UiShineComponent : MonoBehaviour
    {
        [SerializeField] private RectTransform band;
        [SerializeField] private float everySeconds = 3.2f;
        [SerializeField] private float sweepSeconds = 0.7f;

        private RectTransform _rect;
        private float _time;

        private void Awake()
        {
            _rect = (RectTransform)transform;
        }

        private void OnEnable()
        {
            _time = 0f;
        }

        private void Update()
        {
            _time = Mathf.Repeat(_time + Time.unscaledDeltaTime, everySeconds);
            float progress = (_time - everySeconds + sweepSeconds) / sweepSeconds;
            float reach = _rect.rect.width * 0.5f + band.rect.width;
            band.anchoredPosition = new Vector2(Mathf.Lerp(-reach, reach, progress), 0f);
        }
    }
}
