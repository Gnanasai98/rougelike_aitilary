using UnityEngine;
using UnityEngine.Rendering;

namespace Towline.Suspension
{
    /// <summary>
    /// Runs links round both track belts. Each side follows its own ground speed, so the tracks turn at
    /// different rates in a corner. All links are drawn in one instanced call.
    /// </summary>
    [DefaultExecutionOrder(11)]
    public sealed class TrackLinksComponent : MonoBehaviour
    {
        private const float TeleportDistance = 3f;

        [SerializeField] private Mesh link;
        [SerializeField] private Material material;
        [SerializeField] private float halfLength = 2.35f;
        [SerializeField] private float height = 1.12f;
        [SerializeField] private float sideOffset = 1.13f;
        [SerializeField] private float spacing = 0.36f;

        private Vector3[] _corners;
        private float[] _starts;
        private float _length;
        private Matrix4x4[] _matrices;
        private int _linksPerSide;
        private readonly Vector3[] _lastPosition = new Vector3[2];
        private readonly float[] _travelled = new float[2];

        private void Awake()
        {
            BuildPath();
            _linksPerSide = Mathf.RoundToInt(_length / spacing);
            _matrices = new Matrix4x4[_linksPerSide * 2];
        }

        private void OnEnable()
        {
            for (int side = 0; side < 2; side++)
            {
                _lastPosition[side] = transform.TransformPoint(Offset(side));
            }
        }

        private void LateUpdate()
        {
            Matrix4x4 unit = transform.localToWorldMatrix;
            for (int side = 0; side < 2; side++)
            {
                Vector3 position = transform.TransformPoint(Offset(side));
                Vector3 moved = position - _lastPosition[side];
                _lastPosition[side] = position;
                if (moved.magnitude < TeleportDistance)
                {
                    _travelled[side] += Vector3.Dot(moved, transform.forward);
                }

                for (int i = 0; i < _linksPerSide; i++)
                {
                    float distance = Mathf.Repeat(_travelled[side] + i * _length / _linksPerSide, _length);
                    _matrices[side * _linksPerSide + i] = unit * PoseAt(distance, Offset(side));
                }
            }

            Graphics.DrawMeshInstanced(
                link, 0, material, _matrices, _matrices.Length, null, ShadowCastingMode.On, true, gameObject.layer);
        }

        private Vector3 Offset(int side)
        {
            return new Vector3(side == 0 ? -sideOffset : sideOffset, 0f, 0f);
        }

        private Matrix4x4 PoseAt(float distance, Vector3 offset)
        {
            int segment = _starts.Length - 1;
            while (segment > 0 && _starts[segment] > distance)
            {
                segment--;
            }

            Vector3 from = _corners[segment];
            Vector3 along = (_corners[(segment + 1) % _corners.Length] - from).normalized;
            Quaternion rotation = Quaternion.LookRotation(along, Vector3.Cross(along, Vector3.right));
            return Matrix4x4.TRS(offset + from + along * (distance - _starts[segment]), rotation, Vector3.one);
        }

        /// <summary>The same outline as the belt model: up the back, forward along the top, back along the ground.</summary>
        private void BuildPath()
        {
            float l = halfLength;
            float h = height;
            _corners = new[]
            {
                new Vector3(0f, h * 0.6f, -l), new Vector3(0f, h * 0.88f, -l + h * 0.16f),
                new Vector3(0f, h, -l + h * 0.42f), new Vector3(0f, h, l - h * 0.42f),
                new Vector3(0f, h * 0.88f, l - h * 0.16f), new Vector3(0f, h * 0.6f, l),
                new Vector3(0f, h * 0.2f, l - h * 0.2f), new Vector3(0f, 0.05f, l - h * 0.55f),
                new Vector3(0f, 0.05f, -l + h * 0.55f), new Vector3(0f, h * 0.2f, -l + h * 0.2f)
            };

            _starts = new float[_corners.Length];
            for (int i = 0; i < _corners.Length; i++)
            {
                _starts[i] = _length;
                _length += Vector3.Distance(_corners[i], _corners[(i + 1) % _corners.Length]);
            }
        }
    }
}
