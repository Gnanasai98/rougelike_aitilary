using Towline.Combat;
using Towline.Core;
using UnityEngine;

namespace Towline.Levels
{
    /// <summary>Shows where it will land as soon as it is aimed, then falls and hurts the player's unit close to it.</summary>
    public sealed class BombComponent : MonoBehaviour
    {
        private const float PulsesPerSecond = 2.5f;
        private const float MarkerHeight = 0.25f;

        [SerializeField] private Transform bomb;
        [Tooltip("Flat ring on the ground, 1 m across.")]
        [SerializeField] private Transform marker;

        private BomberConfig _config;
        private Transform _bomber;
        private Vector3 _from;
        private float _fallen;
        private bool _isFalling;

        public void Aim(BomberConfig config, Vector3 target, Transform bomber)
        {
            _config = config;
            _bomber = bomber;
            transform.position = ServiceLocator.Get<IGroundService>().OnGround(target);
            marker.localPosition = Vector3.up * MarkerHeight;
            bomb.gameObject.SetActive(false);
        }

        public void Release()
        {
            _isFalling = true;
            _from = _bomber.position;
            bomb.gameObject.SetActive(true);
            bomb.position = _from;
        }

        private void Update()
        {
            float pulse = 1f - 0.12f * Mathf.Repeat(Time.time * PulsesPerSecond, 1f);
            marker.localScale = Vector3.one * (_config.blastRadius * 2f * pulse);
            if (!_isFalling)
            {
                return;
            }

            // Keeps the bomber's speed forwards while it drops faster and faster.
            _fallen += Time.deltaTime / _config.fallSeconds;
            Vector3 position = Vector3.Lerp(_from, transform.position, _fallen);
            position.y = Mathf.Lerp(_from.y, transform.position.y, _fallen * _fallen);
            bomb.SetPositionAndRotation(position, Quaternion.LookRotation(Vector3.Lerp(Vector3.forward, Vector3.down, _fallen)));
            if (_fallen >= 1f)
            {
                Explode();
            }
        }

        private void Explode()
        {
            ServiceLocator.Get<IEffects>().Explosion(transform.position + Vector3.up);
            foreach (Collider near in Physics.OverlapSphere(transform.position, _config.blastRadius, 1 << Layers.Player))
            {
                HealthComponent unit = near.GetComponentInParent<HealthComponent>();
                if (unit != null && unit.IsPlayer)
                {
                    unit.ApplyDamage(_config.damage);
                    break;
                }
            }

            Destroy(gameObject);
        }
    }
}
