using UnityEngine;
using UnityEngine.EventSystems;

namespace Towline.Core
{
    /// <summary>WASD/arrows to drive, mouse to aim, left button to fire, Space for the artillery stand.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class DesktopInputComponent : MonoBehaviour
    {
        [Tooltip("On-screen sticks and buttons, shown only on phones and tablets.")]
        [SerializeField] private GameObject touchControls;

        private IPlayerInputService _input;
        private bool _pressStartedOnUi;

        private void Start()
        {
            _input = ServiceLocator.Get<IPlayerInputService>();
            touchControls.SetActive(Application.isMobilePlatform);
            enabled = !Application.isMobilePlatform;
        }

        private void Update()
        {
            if (Input.GetMouseButtonDown(0))
            {
                _pressStartedOnUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            }

            Vector2 move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            _input.SetDesktop(
                move,
                Input.mousePosition,
                Input.mousePresent,
                Input.GetMouseButton(0) && !_pressStartedOnUi);

            if (Input.GetKeyDown(KeyCode.Space))
            {
                _input.SetDeployHeld(true);
            }
            else if (Input.GetKeyUp(KeyCode.Space))
            {
                _input.SetDeployHeld(false);
            }
        }
    }
}
