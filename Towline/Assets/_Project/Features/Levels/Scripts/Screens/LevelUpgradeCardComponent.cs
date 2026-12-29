using System;
using Towline.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Levels
{
    /// <summary>One upgrade: its picture, what it does, how far it is, and the price of the next step.</summary>
    public sealed class LevelUpgradeCardComponent : MonoBehaviour
    {
        private const float JumpSeconds = 0.25f;
        private const float JumpScale = 0.05f;
        private const float StepPop = 1.4f;
        private const float AppearSeconds = 0.4f;
        private const float AppearDistance = 140f;

        [SerializeField] private Image picture;
        [SerializeField] private Text titleText;
        [SerializeField] private Text descriptionText;
        [SerializeField] private Text valueText;
        [Tooltip("One mark for each step, from the left.")]
        [SerializeField] private Image[] steps;
        [SerializeField] private Button buyButton;
        [SerializeField] private Text priceText;
        [Tooltip("Coin, then diamond.")]
        [SerializeField] private GameObject[] currencyIcons;
        [SerializeField] private UiConfettiComponent sparkle;

        private LevelUpgradeConfig _item;
        private LevelShopService _shop;
        private float _jump;
        private float _appearing = 1f;
        private Vector2 _place;
        private int _owned;
        private int _newStep = -1;
        private float _pop;

        public void Bind(LevelShopService shop, Action<LevelUpgradeConfig> onBuy)
        {
            _shop = shop;
            _place = ((RectTransform)transform).anchoredPosition;
            buyButton.onClick.AddListener(() =>
            {
                _jump = 1f;
                _pop = 1f;
                _newStep = _owned;
                sparkle.Play();
                onBuy(_item);
            });
        }

        /// <summary>Slides in, for a newly chosen group.</summary>
        /// <param name="delay">Seconds until it starts.</param>
        public void Appear(float delay)
        {
            _appearing = -delay;
        }

        public void Show(LevelUpgradeConfig item, LevelProgressService progress, LevelUpgradeService unit)
        {
            _item = item;
            int owned = progress.StepsOf(item.upgrade);
            _owned = owned;
            bool complete = _shop.IsComplete(item);
            bool affordable = _shop.CanBuy(item);
            picture.sprite = item.picture;
            titleText.text = item.title;
            descriptionText.text = item.description;
            string now = Written(item, unit.ValueOf(item.upgrade, owned));
            valueText.text = complete
                ? now
                : $"{now}  <color=#2F8F22>\u2192  {Written(item, unit.ValueOf(item.upgrade, owned + 1))}</color>";
            for (int i = 0; i < steps.Length; i++)
            {
                steps[i].gameObject.SetActive(i < item.maximumSteps);
                steps[i].color = i < owned ? Palette.Accent : Palette.WithAlpha(Palette.Ink, 0.18f);
            }

            priceText.text = complete ? "MAX" : _shop.PriceOf(item).ToString();
            priceText.color = Palette.WithAlpha(Palette.Ink, affordable ? 1f : 0.55f);
            for (int i = 0; i < currencyIcons.Length; i++)
            {
                currencyIcons[i].SetActive(!complete && (int)item.currency == i);
            }

            buyButton.interactable = affordable;
        }

        private void Update()
        {
            _pop = Mathf.MoveTowards(_pop, 0f, Time.unscaledDeltaTime * 2f);
            for (int i = 0; i < steps.Length; i++)
            {
                steps[i].transform.localScale = Vector3.one * (1f + (i == _newStep ? StepPop * Ease.Hop(_pop) : 0f));
            }

            picture.transform.localScale = Vector3.one * (1f + 0.08f * Ease.Hop(_pop));
            _jump = Mathf.MoveTowards(_jump, 0f, Time.unscaledDeltaTime / JumpSeconds);
            _appearing = Mathf.Min(1f, _appearing + Mathf.Min(Time.unscaledDeltaTime, 0.05f) / AppearSeconds);
            float shown = _appearing <= 0f ? 0f : Ease.OutBack(_appearing);
            ((RectTransform)transform).anchoredPosition = _place + Vector2.down * (AppearDistance * (1f - shown));
            transform.localScale = Vector3.one * (Mathf.LerpUnclamped(0.75f, 1f, shown) + JumpScale * Ease.Hop(_jump));
        }

        private static string Written(LevelUpgradeConfig item, float value)
        {
            return string.Format(item.shownFormat, value * item.shownFactor);
        }
    }
}
