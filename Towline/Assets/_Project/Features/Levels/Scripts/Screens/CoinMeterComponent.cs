using Towline.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Levels
{
    /// <summary>
    /// Shows how close the player is to the next repair. Coins fly into it from the truck; when it is full they turn into
    /// armour in front of the player's eyes.
    /// </summary>
    public sealed class CoinMeterComponent : MonoBehaviour
    {
        private const int RepairSigns = 6;
        private const float SignSpacing = 0.07f;
        private const float NoticeSeconds = 1.6f;

        [SerializeField] private LevelPickupsComponent pickups;
        [SerializeField] private UiFlightsComponent flights;
        [SerializeField] private Transform unit;
        [SerializeField] private Image fill;
        [SerializeField] private Image glow;
        [SerializeField] private RectTransform coin;
        [Tooltip("Coin, then diamond.")]
        [SerializeField] private Sprite[] pictures;
        [SerializeField] private Sprite repairSign;
        [SerializeField] private RectTransform diamonds;
        [SerializeField] private RectTransform armourBar;
        [SerializeField] private Text notice;

        private CoinMeterService _meter;
        private Camera _camera;
        private Vector2 _noticePlace;
        private float _shown;
        private float _jump;
        private float _armourJump;
        private float _flash;
        private float _noticeLeft;

        private void Start()
        {
            _meter = ServiceLocator.Get<CoinMeterService>();
            _camera = Camera.main;
            _noticePlace = notice.rectTransform.anchoredPosition;
            _meter.Used += OnUsed;
            pickups.Collected += OnCollected;
        }

        private void Update()
        {
            float step = Time.deltaTime;
            float wanted = _meter.Fraction;
            _shown = wanted < _shown ? Mathf.MoveTowards(_shown, wanted, step * 2.2f) : Mathf.Lerp(_shown, wanted, step * 8f);
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(_shown), 1f);
            _jump = Mathf.MoveTowards(_jump, 0f, step * 5f);
            _armourJump = Mathf.MoveTowards(_armourJump, 0f, step * 4f);
            _flash = Mathf.MoveTowards(_flash, 0f, step * 1.4f);
            _noticeLeft = Mathf.MoveTowards(_noticeLeft, 0f, step);

            // Full but waiting for damage to repair: it breathes.
            float ready = _meter.IsFull ? 0.35f + 0.25f * Mathf.Sin(Time.time * 6f) : 0f;
            glow.color = Palette.WithAlpha(Palette.Accent, Mathf.Max(_flash, ready));
            coin.localScale = Vector3.one * (1f + 0.4f * Ease.Hop(_jump) + ready * 0.2f);
            coin.localRotation = Quaternion.Euler(0f, 0f, 16f * Mathf.Sin(_jump * 12f) * _jump);
            armourBar.localScale = Vector3.one * (1f + 0.12f * Ease.Hop(_armourJump));
            float passed = 1f - _noticeLeft / NoticeSeconds;
            notice.rectTransform.anchoredPosition = _noticePlace + Vector2.up * (26f * Ease.Out(passed));
            notice.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(0.4f, 1f, Ease.OutBack(passed * 4f));
            notice.color = Palette.WithAlpha(Palette.Good, Mathf.Clamp01(_noticeLeft * 3f));
        }

        private void OnCollected(LevelCurrency currency, int amount)
        {
            bool isCoin = currency == LevelCurrency.Coin;
            Vector2 from = _camera.WorldToScreenPoint(unit.position + Vector3.up * 2f);
            flights.Fly(pictures[(int)currency], from, isCoin ? coin : diamonds, 0f, () => _jump = isCoin ? 1f : _jump);
        }

        private void OnUsed()
        {
            _flash = 1f;
            _noticeLeft = NoticeSeconds;
            notice.text = $"+{CoinMeterService.RepairShare:P0} ARMOUR".Replace(" %", "%");
            Vector2 from = coin.TransformPoint(coin.rect.center);
            for (int i = 0; i < RepairSigns; i++)
            {
                flights.Fly(repairSign, from, armourBar, i * SignSpacing, () => _armourJump = 1f);
            }
        }
    }
}
