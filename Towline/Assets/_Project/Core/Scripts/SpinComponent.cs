using UnityEngine;

namespace Towline.Core
{
    /// <summary>Turns something steadily, such as windmill sails.</summary>
    public sealed class SpinComponent : MonoBehaviour
    {
        [SerializeField] private Vector3 degreesPerSecond = new Vector3(0f, 0f, 24f);

        private void Update()
        {
            transform.Rotate(degreesPerSecond * Time.deltaTime, Space.Self);
        }
    }
}
