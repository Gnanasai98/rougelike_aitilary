using UnityEngine;

namespace Towline.Screens
{
    /// <summary>Works out the size and place of the arrow that points at an enemy outside the screen.</summary>
    public sealed class EnemyArrowService
    {
        private const float FadeStart = 0.97f;
        private const float FadeEnd = 1.05f;

        private readonly EnemyArrowConfig _config;

        public EnemyArrowService(EnemyArrowConfig config)
        {
            _config = config;
        }

        /// <summary>0 for an enemy far away, 1 for one close by.</summary>
        public float Closeness(float distance)
        {
            return Mathf.InverseLerp(_config.farDistance, _config.nearDistance, distance);
        }

        /// <summary>The angle between the two arms, broader the closer the enemy is.</summary>
        public float Degrees(float closeness)
        {
            return Mathf.Lerp(_config.farDegrees, _config.nearDegrees, closeness);
        }

        public float ArmLength(float closeness)
        {
            return Mathf.Lerp(_config.farArm, _config.nearArm, closeness);
        }

        public float Thickness(float closeness)
        {
            return Mathf.Lerp(_config.farThickness, _config.nearThickness, closeness);
        }

        /// <summary>Fades the arrow out as the enemy comes onto the screen. The edge ratio is 1 on the screen's edge.</summary>
        public float Alpha(float closeness, float edgeRatio)
        {
            return Mathf.Lerp(_config.farAlpha, 1f, closeness) * Mathf.InverseLerp(FadeStart, FadeEnd, edgeRatio);
        }

        /// <summary>The point just inside the screen's edge in the given direction, measured from its middle.</summary>
        public Vector2 EdgePoint(float radians, Vector2 screenSize)
        {
            Vector2 direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
            float width = screenSize.x * 0.5f - _config.sideGap;
            float height = screenSize.y * 0.5f - (direction.y > 0f ? _config.topGap : _config.bottomGap);
            float power = _config.cornerSharpness;
            float reach = Mathf.Pow(Mathf.Abs(direction.x) / width, power) + Mathf.Pow(Mathf.Abs(direction.y) / height, power);
            return direction * Mathf.Pow(reach, -1f / power);
        }
    }
}
