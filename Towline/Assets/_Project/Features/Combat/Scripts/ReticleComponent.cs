using Towline.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Combat
{
    /// <summary>Marks what the automatic cannon shoots at. The four ticks open and close with its real spread.</summary>
    [DefaultExecutionOrder(60)]
    public sealed class ReticleComponent : MonoBehaviour
    {
        [SerializeField] private WeaponComponent weapon;
        [SerializeField] private RectTransform[] ticks;
        [SerializeField] private Graphic[] graphics;
        [SerializeField] private float minimumGap = 12f;

        private Camera _camera;
        private Canvas _canvas;

        private void Start()
        {
            _camera = Camera.main;
            _canvas = GetComponentInParent<Canvas>().rootCanvas;
        }

        private void LateUpdate()
        {
            // Shown where the barrel points, not where the player asks, so slow tracking is visible.
            float distance = Vector3.Distance(weapon.Origin, weapon.Aim.Point);
            Vector3 point = weapon.Origin + weapon.BarrelDirection * distance;
            Vector3 screen = _camera.WorldToScreenPoint(point);
            transform.position = new Vector3(screen.x, screen.y, 0f);

            float worldRadius = Mathf.Tan(weapon.Weapon.SpreadDegrees * Mathf.Deg2Rad) * distance;
            Vector3 edge = _camera.WorldToScreenPoint(point + _camera.transform.right * worldRadius);
            float gap = Mathf.Max(minimumGap, (edge.x - screen.x) / _canvas.scaleFactor);
            for (int i = 0; i < ticks.Length; i++)
            {
                float angle = i * Mathf.PI * 0.5f;
                ticks[i].anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * gap;
            }

            Color color = weapon.Aim.Target != null ? Palette.Paper : Color.clear;
            foreach (Graphic graphic in graphics)
            {
                graphic.color = color;
            }
        }
    }
}
