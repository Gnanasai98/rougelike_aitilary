using UnityEngine;
using UnityEngine.EventSystems;

namespace Towline.Core
{
    /// <summary>On-screen stick. The Move stick drives; the Aim stick aims and fires the AA gun while held.</summary>
    public sealed class TouchStickComponent : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public enum StickRole
        {
            Move,
            Aim
        }

        [SerializeField] private StickRole role;
        [SerializeField] private RectTransform knob;
        [SerializeField] private float radius = 90f;

        private IPlayerInputService _input;
        private RectTransform _rect;

        private void Start()
        {
            _input = ServiceLocator.Get<IPlayerInputService>();
            _rect = (RectTransform)transform;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _rect, eventData.position, eventData.pressEventCamera, out Vector2 local);
            Apply(Vector2.ClampMagnitude((local - _rect.rect.center) / radius, 1f), true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Apply(Vector2.zero, false);
        }

        private void OnDisable()
        {
            if (_input != null)
            {
                Apply(Vector2.zero, false);
            }
        }

        private void Apply(Vector2 value, bool held)
        {
            knob.anchoredPosition = value * radius;
            if (role == StickRole.Move)
            {
                _input.SetTouchMove(value);
            }
            else
            {
                _input.SetTouchAim(value, held);
            }
        }
    }
}
