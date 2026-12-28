using System;
using System.Collections.Generic;
using Towline.Combat;
using Towline.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Screens
{
    /// <summary>
    /// Draws an arrowhead at the edge of the screen for every armed enemy outside it. It is narrow while the enemy is far
    /// and opens up as the enemy comes closer. Red marks tanks, yellow marks planes.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class EnemyArrowsComponent : MaskableGraphic
    {
        private const float OutlineWidth = 3f;

        [SerializeField] private EnemyArrowConfig config;
        [SerializeField] private Transform unit;

        private readonly List<ITarget> _shown = new List<ITarget>();
        private EnemyArrowService _arrows;
        private ITargetRegistryService _registry;
        private Camera _camera;
        private Comparison<ITarget> _farthestFirst;

        protected override void Start()
        {
            base.Start();
            if (!Application.isPlaying)
            {
                return;
            }

            _arrows = new EnemyArrowService(config);
            _registry = ServiceLocator.Get<ITargetRegistryService>();
            _camera = Camera.main;
            _farthestFirst = (a, b) => Distance(b).CompareTo(Distance(a));
        }

        private void LateUpdate()
        {
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_arrows == null)
            {
                return;
            }

            _shown.Clear();
            foreach (ITarget target in _registry.Targets)
            {
                if (target.IsArmed && target.IsAlive)
                {
                    _shown.Add(target);
                }
            }

            // The closest enemy is drawn last, on top of the others.
            _shown.Sort(_farthestFirst);
            foreach (ITarget target in _shown)
            {
                Draw(mesh, target);
            }
        }

        private void Draw(VertexHelper mesh, ITarget target)
        {
            float closeness = _arrows.Closeness(Distance(target));
            float alpha = _arrows.Alpha(closeness, _camera.EdgeRatio(target.Position));
            if (alpha <= 0f)
            {
                return;
            }

            // Seen from the camera, sideways and upwards give the direction on screen, even for a point behind it.
            Vector3 view = _camera.transform.InverseTransformPoint(target.Position);
            float angle = Mathf.Atan2(view.y, view.x);
            float halfAngle = _arrows.Degrees(closeness) * 0.5f * Mathf.Deg2Rad;
            float arm = _arrows.ArmLength(closeness);
            float thickness = _arrows.Thickness(closeness);
            Vector2 tip = rectTransform.rect.center + _arrows.EdgePoint(angle, rectTransform.rect.size);
            Color fill = target.Kind == TargetKind.Air ? Palette.Accent : Palette.Danger;

            // The outline is the same shape, moved out by its width on every side.
            float grow = OutlineWidth;
            Vector2 outward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Arrowhead(mesh, tip + outward * (grow / Mathf.Sin(halfAngle)), outward, halfAngle,
                arm + grow + grow / Mathf.Tan(halfAngle), thickness + grow * 2f, Palette.WithAlpha(Palette.Ink, alpha * 0.8f));
            Arrowhead(mesh, tip, outward, halfAngle, arm, thickness, Palette.WithAlpha(fill, alpha));
        }

        private float Distance(ITarget target)
        {
            return (target.Position - unit.position).WithoutHeight().magnitude;
        }

        /// <summary>Two arms that meet in a sharp tip, like a ">" sign.</summary>
        private static void Arrowhead(
            VertexHelper mesh, Vector2 tip, Vector2 outward, float halfAngle, float arm, float thickness, Color32 shade)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(tip, shade, Vector2.zero);
            mesh.AddVert(tip - outward * (thickness / Mathf.Sin(halfAngle)), shade, Vector2.zero);
            foreach (float turn in new[] { halfAngle, -halfAngle })
            {
                Vector2 along = Turned(-outward, turn);
                Vector2 inside = Turned(along, -Mathf.Sign(turn) * Mathf.PI * 0.5f);
                int end = mesh.currentVertCount;
                mesh.AddVert(tip + along * arm, shade, Vector2.zero);
                mesh.AddVert(tip + along * arm + inside * thickness, shade, Vector2.zero);
                mesh.AddTriangle(first, end, end + 1);
                mesh.AddTriangle(first, end + 1, first + 1);
            }
        }

        private static Vector2 Turned(Vector2 vector, float radians)
        {
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            return new Vector2(vector.x * cos - vector.y * sin, vector.x * sin + vector.y * cos);
        }
    }
}
