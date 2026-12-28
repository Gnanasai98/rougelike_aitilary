using UnityEngine;
using UnityEngine.EventSystems;

namespace Towline.Core
{
    /// <summary>On-screen button that plants or lifts the artillery's legs.</summary>
    public sealed class TouchButtonComponent : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private IPlayerInputService _input;

        private void Start()
        {
            _input = ServiceLocator.Get<IPlayerInputService>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            transform.localScale = Vector3.one * 0.92f;
            _input.SetDeployHeld(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Release();
        }

        private void OnDisable()
        {
            if (_input != null)
            {
                Release();
            }
        }

        private void Release()
        {
            transform.localScale = Vector3.one;
            _input.SetDeployHeld(false);
        }
    }
}
