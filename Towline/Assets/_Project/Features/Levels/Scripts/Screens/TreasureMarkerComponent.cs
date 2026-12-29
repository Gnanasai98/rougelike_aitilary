using System.Linq;
using Towline.Core;
using UnityEngine;

namespace Towline.Levels
{
    /// <summary>A diamond at the edge of the screen that points to the closest one lying outside it.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class TreasureMarkerComponent : MonoBehaviour
    {
        // Wide enough at the top and the bottom to stay clear of the bars, the purse and the hints.
        private const float SideInset = 74f;
        private const float TopInset = 196f;
        private const float BottomInset = 104f;

        [SerializeField] private LevelPickupsComponent pickups;
        [SerializeField] private Transform unit;
        [SerializeField] private RectTransform pointer;

        private CanvasGroup _group;
        private RectTransform _rect;
        private Camera _camera;

        private void Start()
        {
            _group = GetComponent<CanvasGroup>();
            _rect = (RectTransform)transform;
            _camera = Camera.main;
        }

        private void LateUpdate()
        {
            LevelPickupComponent treasure = pickups.Lying.Where(item => item.Currency == LevelCurrency.Diamond)
                .OrderBy(item => (item.transform.position - unit.position).sqrMagnitude).FirstOrDefault();
            bool shown = treasure != null && !_camera.Sees(treasure.transform.position);
            _group.alpha = Mathf.MoveTowards(_group.alpha, shown ? 1f : 0f, Time.deltaTime * 4f);
            if (!shown)
            {
                return;
            }

            Vector3 view = _camera.transform.InverseTransformPoint(treasure.transform.position);
            Vector2 way = new Vector2(view.x, view.y).normalized;
            Rect area = ((RectTransform)_rect.parent).rect;
            Vector2 room = area.size * 0.5f - new Vector2(SideInset, way.y > 0f ? TopInset : BottomInset);
            float reach = Mathf.Min(room.x / Mathf.Max(0.001f, Mathf.Abs(way.x)), room.y / Mathf.Max(0.001f, Mathf.Abs(way.y)));
            _rect.anchoredPosition = way * reach;
            _rect.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.time * 5f));
            pointer.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
        }
    }
}
