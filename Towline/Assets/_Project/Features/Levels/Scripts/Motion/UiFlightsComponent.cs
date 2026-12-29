using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Towline.Levels
{
    /// <summary>Lets small pictures fly across the screen, such as a coin from the truck to the coin meter.</summary>
    public sealed class UiFlightsComponent : MonoBehaviour
    {
        private const float Seconds = 0.55f;
        private const float Size = 40f;
        private const float Bend = 130f;

        private readonly List<Flight> _flights = new List<Flight>();
        private readonly Stack<Image> _spare = new Stack<Image>();

        /// <param name="from">On the screen, in pixels.</param>
        /// <param name="delay">Seconds until it starts.</param>
        /// <param name="onArrived">Called when it is there. May be null.</param>
        public void Fly(Sprite picture, Vector2 from, RectTransform to, float delay, Action onArrived)
        {
            Image image = _spare.Count > 0 ? _spare.Pop() : Create();
            image.sprite = picture;
            image.gameObject.SetActive(false);
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, from, null, out Vector2 start);
            _flights.Add(new Flight
            {
                Image = image, From = start, To = to, Time = -delay, Bend = Random.insideUnitCircle * Bend, OnArrived = onArrived
            });
        }

        private void Update()
        {
            for (int i = _flights.Count - 1; i >= 0; i--)
            {
                Flight flight = _flights[i];
                flight.Time += Time.deltaTime;
                float progress = flight.Time / Seconds;
                if (progress < 0f)
                {
                    continue;
                }

                if (progress >= 1f)
                {
                    flight.Image.gameObject.SetActive(false);
                    _spare.Push(flight.Image);
                    _flights.RemoveAt(i);
                    flight.OnArrived?.Invoke();
                    continue;
                }

                Vector2 end = transform.InverseTransformPoint(flight.To.TransformPoint(flight.To.rect.center));
                float eased = progress * progress;
                flight.Image.gameObject.SetActive(true);
                flight.Image.rectTransform.anchoredPosition =
                    Vector2.LerpUnclamped(flight.From, end, eased) + flight.Bend * Ease.Hop(progress);
                flight.Image.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.25f, 0.75f, progress);
            }
        }

        private Image Create()
        {
            GameObject item = new GameObject("Flight", typeof(RectTransform), typeof(Image));
            item.transform.SetParent(transform, false);
            Image image = item.GetComponent<Image>();
            image.raycastTarget = false;
            image.rectTransform.sizeDelta = Vector2.one * Size;
            return image;
        }

        private sealed class Flight
        {
            public Image Image;
            public Vector2 From;
            public RectTransform To;
            public Vector2 Bend;
            public float Time;
            public Action OnArrived;
        }
    }
}
