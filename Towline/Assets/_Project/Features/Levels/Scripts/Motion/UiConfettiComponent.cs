using Towline.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Levels
{
    /// <summary>Coloured paper that bursts out of its middle and falls. Draws all of it at once.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class UiConfettiComponent : MaskableGraphic
    {
        private const int Pieces = 70;
        private const float Seconds = 2.8f;
        private const float Gravity = 900f;
        private const float Drag = 1.6f;

        [SerializeField] private float speed = 950f;

        private static readonly Color[] Colors =
        {
            Palette.Accent, Palette.Danger, Palette.Good, Palette.Glass, Palette.Paper
        };

        private readonly Vector2[] _positions = new Vector2[Pieces];
        private readonly Vector2[] _velocities = new Vector2[Pieces];
        private readonly float[] _spins = new float[Pieces];
        private float _time = Seconds;

        public void Play()
        {
            for (int i = 0; i < Pieces; i++)
            {
                _positions[i] = Vector2.zero;
                float angle = Random.Range(20f, 160f) * Mathf.Deg2Rad;
                _velocities[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (speed * Random.Range(0.35f, 1f));
                _spins[i] = Random.Range(-9f, 9f);
            }

            _time = 0f;
        }

        private void Update()
        {
            if (_time >= Seconds)
            {
                return;
            }

            float step = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _time += Time.unscaledDeltaTime;
            for (int i = 0; i < Pieces; i++)
            {
                _velocities[i] += Vector2.down * (Gravity * step);
                _velocities[i] *= 1f - Drag * step;
                _positions[i] += _velocities[i] * step;
            }

            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_time >= Seconds)
            {
                return;
            }

            float alpha = Mathf.Clamp01((Seconds - _time) * 2f);
            for (int i = 0; i < Pieces; i++)
            {
                float angle = _spins[i] * _time + i;
                // Turning paper looks narrow from time to time.
                Vector2 along = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 9f;
                Vector2 across = Vector2.Perpendicular(along) * (0.6f * Mathf.Cos(angle * 1.7f));
                Color32 shade = Palette.WithAlpha(Colors[i % Colors.Length], alpha);
                int first = mesh.currentVertCount;
                mesh.AddVert(_positions[i] - along - across, shade, Vector2.zero);
                mesh.AddVert(_positions[i] - along + across, shade, Vector2.zero);
                mesh.AddVert(_positions[i] + along + across, shade, Vector2.zero);
                mesh.AddVert(_positions[i] + along - across, shade, Vector2.zero);
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first, first + 2, first + 3);
            }
        }
    }
}
