using UnityEngine;
using UnityEngine.EventSystems;

namespace Towline.Levels
{
    /// <summary>A button that gives way under the finger and springs back.</summary>
    public sealed class UiPressComponent : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private const float PressedScale = 0.9f;
        private const float Stiffness = 420f;
        private const float Damping = 20f;
        private const float LongestStep = 0.02f;

        private float _scale = 1f;
        private float _speed;
        private float _wanted = 1f;

        /// <summary>Jumps up as if it had just been let go.</summary>
        public void Pop()
        {
            _speed = 4f;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _wanted = PressedScale;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _wanted = 1f;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _wanted = 1f;
        }

        private void OnDisable()
        {
            _wanted = _scale = 1f;
            _speed = 0f;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            if (Mathf.Approximately(_scale, _wanted) && Mathf.Abs(_speed) < 0.001f)
            {
                return;
            }

            // A spring, in steps small enough to stay calm at a low frame rate.
            for (float left = Mathf.Min(Time.unscaledDeltaTime, 0.1f); left > 0f; left -= LongestStep)
            {
                float step = Mathf.Min(left, LongestStep);
                _speed += ((_wanted - _scale) * Stiffness - _speed * Damping) * step;
                _scale += _speed * step;
            }

            if (Mathf.Abs(_wanted - _scale) < 0.0005f && Mathf.Abs(_speed) < 0.01f)
            {
                _scale = _wanted;
                _speed = 0f;
            }

            transform.localScale = Vector3.one * _scale;
        }
    }
}
