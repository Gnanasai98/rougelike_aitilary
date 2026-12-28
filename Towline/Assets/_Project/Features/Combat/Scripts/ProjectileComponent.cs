using Towline.Core;
using UnityEngine;

namespace Towline.Combat
{
    /// <summary>Tracer that sweeps its path each frame, so fast shots cannot skip through thin targets.</summary>
    public sealed class ProjectileComponent : MonoBehaviour
    {
        private const float HitRadius = 0.25f;
        private const float TrailWidth = 0.6f;
        private const float GlowWidth = 1.7f;
        private const float GlowAlpha = 0.6f;
        private const float CoreBrightness = 2.6f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [Tooltip("The bright tracer and the soft glow round it.")]
        [SerializeField] private TrailRenderer trail;
        [SerializeField] private TrailRenderer glow;
        [SerializeField] private Renderer core;

        private IProjectilePool _pool;
        private IEffects _effects;
        private WeaponConfig _weapon;
        private float _travelled;
        private int _hitMask;
        private MaterialPropertyBlock _coreColor;

        public void Launch(IProjectilePool pool, Vector3 position, Vector3 direction, WeaponConfig weapon)
        {
            _pool = pool;
            _effects = ServiceLocator.Get<IEffects>();
            _weapon = weapon;
            _travelled = 0f;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
            transform.localScale = Vector3.one * weapon.projectileScale;
            trail.widthMultiplier = TrailWidth * weapon.projectileScale;
            glow.widthMultiplier = GlowWidth * weapon.projectileScale;
            Paint(weapon.tracerColor);
            _hitMask = weapon.firedByEnemy ? Layers.EnemyShellMask : Layers.PlayerShellMask;
            trail.Clear();
            glow.Clear();
        }

        private void Update()
        {
            float step = _weapon.projectileSpeed * Time.deltaTime;
            bool hitSomething = Physics.SphereCast(
                transform.position, HitRadius, transform.forward, out RaycastHit hit, step,
                _hitMask, QueryTriggerInteraction.Ignore);

            if (hitSomething)
            {
                HealthComponent health = hit.collider.GetComponentInParent<HealthComponent>();
                bool hurts = health != null && health.IsPlayer == _weapon.firedByEnemy;
                if (hurts)
                {
                    health.ApplyDamage(_weapon.damage);
                }

                _effects.Hit(transform.position + transform.forward * hit.distance, hurts);
                _pool.Release(this);
                return;
            }

            transform.position += transform.forward * step;
            _travelled += step;
            if (_travelled >= _weapon.range)
            {
                _pool.Release(this);
            }
        }

        private void Paint(Color color)
        {
            trail.startColor = color;
            trail.endColor = Palette.WithAlpha(color, 0f);
            glow.startColor = Palette.WithAlpha(color, GlowAlpha);
            glow.endColor = Palette.WithAlpha(color, 0f);
            _coreColor ??= new MaterialPropertyBlock();
            _coreColor.SetColor(BaseColor, Color.Lerp(color, Color.white, 0.35f) * CoreBrightness);
            core.SetPropertyBlock(_coreColor);
        }
    }
}
