using Towline.Accuracy;
using Towline.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Combat
{
    /// <summary>
    /// Shows which way the artillery shoots: a dashed line from the barrel past the edge of the screen, inside a soft cone
    /// as wide as the gun's real spread. It follows the barrel, so slow turning is visible.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    [DefaultExecutionOrder(60)]
    public sealed class AimLineComponent : MaskableGraphic
    {
        private const float StartGap = 60f;
        private const float DashLength = 16f;
        private const float DashSpacing = 34f;
        private const float DashHalfWidth = 2.5f;
        private const float NearestDepth = 8f;
        private const float ConeAlpha = 0.15f;
        private const float DashAlpha = 0.75f;
        private const float RestingStrength = 0.45f;

        [SerializeField] private WeaponComponent weapon;

        private IAccuracyService _accuracy;
        private IPlayerInputService _input;
        private Camera _camera;

        protected override void Start()
        {
            base.Start();
            if (!Application.isPlaying)
            {
                return;
            }

            _accuracy = ServiceLocator.Get<IAccuracyService>();
            _input = ServiceLocator.Get<IPlayerInputService>();
            _camera = Camera.main;
        }

        private void LateUpdate()
        {
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_camera == null || weapon.Weapon == null)
            {
                return;
            }

            Vector3 origin = weapon.Origin;
            Vector3 direction = weapon.BarrelDirection;
            float reach = Reach(origin, direction);
            Vector3 far = origin + direction * reach;
            Vector3 side = Vector3.Cross(direction, _camera.transform.position - origin).normalized
                * (Mathf.Tan(weapon.Weapon.SpreadDegrees * Mathf.Deg2Rad) * reach);

            float strength = _input.FireAntiAir ? 1f : RestingStrength;
            Color shade = ColorFor(_accuracy.Stance);
            Color near = Palette.WithAlpha(shade, ConeAlpha * strength);
            Vector2 start = ToCanvas(origin);
            Vector2 end = ToCanvas(far);
            Triangle(mesh, start, ToCanvas(far - side), ToCanvas(far + side), near, Palette.WithAlpha(shade, near.a * 0.5f));
            Dashes(mesh, start, end, Palette.WithAlpha(Palette.Paper, DashAlpha * strength));
        }

        /// <summary>The weapon's range, or less when the line would pass behind the camera.</summary>
        private float Reach(Vector3 origin, Vector3 direction)
        {
            Transform view = _camera.transform;
            float depth = Vector3.Dot(origin - view.position, view.forward);
            float approach = -Vector3.Dot(direction, view.forward);
            float range = weapon.Weapon.Config.range;
            return approach > 0f ? Mathf.Min(range, (depth - NearestDepth) / approach) : range;
        }

        private Vector2 ToCanvas(Vector3 point)
        {
            // The canvas covers the screen, so one scale fits both directions.
            return (Vector2)rectTransform.InverseTransformPoint(_camera.WorldToScreenPoint(point));
        }

        private void Dashes(VertexHelper mesh, Vector2 start, Vector2 end, Color shade)
        {
            Vector2 along = (end - start).normalized;
            Vector2 across = new Vector2(-along.y, along.x) * DashHalfWidth;
            float length = Mathf.Min((end - start).magnitude, rectTransform.rect.size.magnitude);
            for (float at = StartGap; at < length; at += DashSpacing)
            {
                Vector2 from = start + along * at;
                Vector2 to = from + along * DashLength;
                int first = mesh.currentVertCount;
                mesh.AddVert(from - across, shade, Vector2.zero);
                mesh.AddVert(from + across, shade, Vector2.zero);
                mesh.AddVert(to + across, shade, Vector2.zero);
                mesh.AddVert(to - across, shade, Vector2.zero);
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first, first + 2, first + 3);
            }
        }

        private static void Triangle(VertexHelper mesh, Vector2 tip, Vector2 left, Vector2 right, Color near, Color far)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(tip, near, Vector2.zero);
            mesh.AddVert(left, far, Vector2.zero);
            mesh.AddVert(right, far, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
        }

        private static Color ColorFor(CombatStance stance)
        {
            switch (stance)
            {
                case CombatStance.Moving: return Palette.Danger;
                case CombatStance.Idle: return Palette.Accent;
                default: return Palette.Good;
            }
        }
    }
}
