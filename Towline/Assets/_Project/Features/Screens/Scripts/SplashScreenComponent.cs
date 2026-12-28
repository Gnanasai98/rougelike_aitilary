using Towline.Core;
using Towline.Flow;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Towline.Screens
{
    /// <summary>Title picture with a filling bar. A tap skips to the home screen.</summary>
    public sealed class SplashScreenComponent : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private RectTransform logo;
        [SerializeField] private RectTransform fill;
        [SerializeField] private float seconds = 2.4f;

        private GameFlowService _flow;
        private float _time;

        private void Start()
        {
            _flow = ServiceLocator.Get<GameFlowService>();
        }

        private void Update()
        {
            _time += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            fill.anchorMax = new Vector2(Mathf.SmoothStep(0.06f, 1f, _time / seconds), 1f);
            float drop = Mathf.Clamp01(_time / 0.45f) - 1f;
            logo.localScale = Vector3.one * (1f + 2.2f * drop * drop * drop + 1.4f * drop * drop);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_flow.State == GameState.Splash)
            {
                _flow.GoHome();
            }
        }
    }
}
