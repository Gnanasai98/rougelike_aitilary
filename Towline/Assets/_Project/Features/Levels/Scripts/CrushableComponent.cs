using Towline.Combat;
using Towline.Core;
using UnityEngine;

namespace Towline.Levels
{
    /// <summary>A small thing, such as a bush or a fence, that vehicles drive over instead of being stopped by it.</summary>
    public sealed class CrushableComponent : MonoBehaviour
    {
        private Collider[] _colliders;
        private Renderer[] _renderers;

        /// <summary>Stands it up again for the next attempt.</summary>
        public void Restore()
        {
            Show(true);
        }

        private void OnTriggerEnter(Collider other)
        {
            Show(false);
            IEffects effects = ServiceLocator.Get<IEffects>();
            effects.Hit(transform.position + Vector3.up * 0.7f, false);
            effects.DamageSmoke(transform.position + Vector3.up * 0.5f);
        }

        private void Show(bool shown)
        {
            _colliders ??= GetComponentsInChildren<Collider>();
            _renderers ??= GetComponentsInChildren<Renderer>();
            foreach (Collider item in _colliders)
            {
                item.enabled = shown;
            }

            foreach (Renderer item in _renderers)
            {
                item.enabled = shown;
            }
        }
    }
}
