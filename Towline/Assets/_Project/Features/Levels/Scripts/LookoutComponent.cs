using UnityEngine;

namespace Towline.Levels
{
    /// <summary>A raised position. The planted artillery hits harder from here, but there is only one way down.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class LookoutComponent : MonoBehaviour
    {
        [Tooltip("How much harder the artillery hits.")]
        [SerializeField] private float damageFactor = 1.25f;

        private Bounds _bounds;

        public float DamageFactor => damageFactor;

        private void Awake()
        {
            BoxCollider area = GetComponent<BoxCollider>();
            _bounds = new Bounds(transform.TransformPoint(area.center), area.size);
            area.enabled = false;
        }

        public bool Contains(Vector3 position)
        {
            return isActiveAndEnabled && _bounds.Contains(position);
        }
    }
}
