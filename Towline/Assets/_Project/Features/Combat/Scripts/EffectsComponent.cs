using Towline.Core;
using UnityEngine;

namespace Towline.Combat
{
    /// <summary>Reuses a few particle systems for every shot, hit and explosion.</summary>
    public sealed class EffectsComponent : MonoBehaviour, IEffects
    {
        private const float ShakeRange = 45f;
        private const float GroundEffectHeight = 3f;

        [SerializeField] private ParticleSystem flash;
        [SerializeField] private ParticleSystem glow;
        [Tooltip("Animated fireball that cools from white to dark red.")]
        [SerializeField] private ParticleSystem blast;
        [SerializeField] private ParticleSystem smoke;
        [SerializeField] private ParticleSystem sparks;
        [SerializeField] private ParticleSystem debris;
        [SerializeField] private ParticleSystem casings;
        [SerializeField] private ParticleSystem rings;
        [Tooltip("Burn marks left on the ground.")]
        [SerializeField] private ParticleSystem scorch;
        [SerializeField] private CameraFollowComponent followCamera;
        [SerializeField] private EffectsConfig config;

        private IGroundService _ground;

        private void Start()
        {
            _ground = ServiceLocator.Get<IGroundService>();
        }

        public void Muzzle(Vector3 position, Vector3 direction, float scale, Color color)
        {
            Emit(glow, position, Vector3.zero, 0f, color, 5f * scale, 0.1f, 1);
            Emit(flash, position + direction * 0.5f * scale, Vector3.zero, 0f, Color.Lerp(color, Color.white, 0.6f), 2.6f * scale, 0.08f, 1);
            Emit(blast, position + direction * 0.7f * scale, direction * 7f, 0.6f, Color.white, 1.3f * scale, 0.22f, 2);
            Emit(smoke, position, direction * 4.5f, 0.8f, Palette.WithAlpha(Palette.Paper, 0.75f), 1.1f * scale, 0.7f, 2);
            Emit(sparks, position, direction * 22f, 6f, Color.white, 0.22f * scale, 0.2f, 4);
            if (scale > 1.3f)
            {
                Vector3 ground = OnGround(position);
                Emit(rings, ground, Vector3.zero, 0f, Palette.WithAlpha(Palette.Beach, 0.8f), 6f, 0.35f, 1);
                Emit(smoke, ground, Vector3.zero, 4f, Palette.WithAlpha(Palette.Beach, 0.7f), 1.5f, 0.8f, 7);
                followCamera.Shake(0.14f * config.shake);
            }
        }

        public void Casing(Vector3 position, Vector3 direction, float scale)
        {
            Emit(casings, position, direction * 3.6f + Vector3.up * 5f, 0.8f, Color.white, 0.5f * scale, 0.9f, 1);
        }

        public void BarrelSmoke(Vector3 position)
        {
            Emit(smoke, position, Vector3.up * 1.6f, 0.2f, Palette.WithAlpha(Palette.Paper, 0.6f), 0.7f, 1.1f, 1);
        }

        public void Hit(Vector3 position, bool damaged)
        {
            if (damaged)
            {
                Emit(glow, position, Vector3.zero, 0f, Palette.Accent, 4.5f, 0.12f, 1);
                Emit(flash, position, Vector3.zero, 0f, Color.white, 2.4f, 0.1f, 1);
                Emit(blast, position, Vector3.up * 1.5f, 1.2f, Color.white, 1.5f, 0.35f, 2);
                Emit(sparks, position, Vector3.up * 4f, 14f, Color.white, 0.26f, 0.4f, 9);
                Emit(debris, position, Vector3.up * 5f, 4f, Palette.EnemyDark, 0.32f, 0.6f, 3);
                return;
            }

            Emit(debris, position, Vector3.up * 7f, 3.5f, Palette.Dirt, 0.4f, 0.7f, 7);
            Emit(smoke, position, Vector3.up * 3f, 1.4f, Palette.WithAlpha(Palette.Beach, 0.9f), 1.7f, 0.8f, 4);
            Emit(sparks, position, Vector3.up * 5f, 7f, Color.white, 0.18f, 0.25f, 3);
        }

        public void DamageSmoke(Vector3 position)
        {
            Emit(smoke, position, Vector3.up * 3f, 0.7f, Palette.WithAlpha(Palette.Smoke, 0.8f), 1.7f, 1.4f, 1);
            Emit(blast, position, Vector3.up * 1.6f, 0.4f, Color.white, 0.9f, 0.4f, 1);
        }

        public void Explosion(Vector3 position)
        {
            Emit(glow, position, Vector3.zero, 0f, Palette.Accent, 20f, 0.3f, 1);
            Emit(flash, position, Vector3.zero, 0f, Color.white, 10f, 0.13f, 1);
            Emit(smoke, position, Vector3.up * 4f, 2.6f, Palette.WithAlpha(Palette.Smoke, 0.9f), 4f, 2f, 9);
            Emit(blast, position, Vector3.up * 1.5f, 1f, Color.white, 6.5f, 0.75f, 1);
            Emit(blast, position, Vector3.up * 2.5f, 7f, Color.white, 3.4f, 0.65f, 8);
            Emit(sparks, position, Vector3.up * 8f, 22f, Color.white, 0.4f, 0.8f, 26);
            Emit(debris, position, Vector3.up * 11f, 9f, Palette.EnemyDark, 0.75f, 1.4f, 12);
            Emit(debris, position, Vector3.up * 10f, 8f, Palette.Danger, 0.55f, 1.3f, 6);
            Vector3 ground = OnGround(position);
            if (position.y - ground.y < GroundEffectHeight)
            {
                Emit(scorch, ground, Vector3.zero, 0f, Color.white, 7f, 7f, 1);
                Emit(rings, ground, Vector3.zero, 0f, Palette.Paper, 15f, 0.45f, 1);
                Emit(smoke, ground, Vector3.zero, 11f, Palette.WithAlpha(Palette.Beach, 0.85f), 2.6f, 1f, 14);
            }
            else
            {
                // A trail of burning wreckage falls out of the sky.
                Emit(debris, position, Vector3.down * 2f, 5f, Palette.EnemyGrey, 1.1f, 1.6f, 7);
                Emit(blast, position, Vector3.down * 7f, 2f, Color.white, 2f, 0.9f, 5);
                Emit(smoke, position, Vector3.down * 5f, 1.8f, Palette.WithAlpha(Palette.Smoke, 0.8f), 2.4f, 1.6f, 7);
            }

            float distance = Vector3.Distance(position, followCamera.Focus);
            followCamera.Shake(0.7f * config.shake * Mathf.Clamp01(1f - distance / ShakeRange));
        }

        private Vector3 OnGround(Vector3 position)
        {
            return _ground.OnGround(position, 0.12f);
        }

        private void Emit(
            ParticleSystem system, Vector3 position, Vector3 drift, float burst, Color color,
            float size, float lifetime, int count)
        {
            size *= config.size;
            color.a *= system == glow || system == flash ? config.brightness : system == smoke ? config.smoke : 1f;
            count = Mathf.Max(1, Mathf.RoundToInt(count * config.amount));
            for (int i = 0; i < count; i++)
            {
                Vector3 scatter = count > 1 ? Random.insideUnitSphere * size * 0.25f : Vector3.zero;
                system.Emit(
                    new ParticleSystem.EmitParams
                    {
                        position = position + scatter,
                        velocity = drift + Random.insideUnitSphere * burst,
                        startColor = color,
                        startSize = size * Random.Range(0.75f, 1.2f),
                        startLifetime = lifetime * Random.Range(0.75f, 1.2f),
                        rotation = Random.Range(0f, 360f),
                        angularVelocity = Random.Range(-260f, 260f)
                    },
                    1);
            }
        }
    }
}
