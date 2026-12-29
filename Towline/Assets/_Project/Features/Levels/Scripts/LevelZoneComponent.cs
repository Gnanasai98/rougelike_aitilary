using UnityEngine;

namespace Towline.Levels
{
    /// <summary>
    /// A part of the level where fighting is easier or harder than elsewhere: sandbagged positions and raised bastions
    /// on one hand, open ground with treasure on the other.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class LevelZoneComponent : MonoBehaviour
    {
        [SerializeField] private LevelZoneKind kind;
        [Tooltip("How much harder the planted artillery hits.")]
        [SerializeField] private float damageFactor = 1.25f;
        [Tooltip("Share of the usual damage that the unit takes here.")]
        [SerializeField] private float hurtFactor = 0.8f;
        [Tooltip("Shown while the unit is inside.")]
        [SerializeField] private string notice;

        private Bounds _bounds;

        public LevelZoneKind Kind => kind;
        public float DamageFactor => damageFactor;
        public float HurtFactor => hurtFactor;
        public string Notice => notice;

        private void Awake()
        {
            BoxCollider area = GetComponent<BoxCollider>();
            _bounds = new Bounds(transform.TransformPoint(area.center), area.size);
            area.enabled = false;
        }

        /// <summary>Used once by the scene builder.</summary>
        public void Describe(LevelZoneKind newKind, float newDamageFactor, float newHurtFactor, string newNotice)
        {
            kind = newKind;
            damageFactor = newDamageFactor;
            hurtFactor = newHurtFactor;
            notice = newNotice;
        }

        public bool Contains(Vector3 position)
        {
            return isActiveAndEnabled && _bounds.Contains(position);
        }
    }
}
