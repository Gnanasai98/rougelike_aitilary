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

        private LevelUpgradeConfig _item;
        private LevelShopService _shop;
        private float _jump;

        public void Bind(LevelShopService shop, Action<LevelUpgradeConfig> onBuy)
        {
            _shop = shop;
            buyButton.onClick.AddListener(() =>
            {
                _jump = 1f;
                onBuy(_item);
            });
        }

        public void Show(LevelUpgradeConfig item, LevelProgressService progress, LevelUpgradeService unit)
        {
            _item = item;
            int owned = progress.StepsOf(item.upgrade);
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
            _jump = Mathf.MoveTowards(_jump, 0f, Time.unscaledDeltaTime / JumpSeconds);
            transform.localScale = Vector3.one * (1f + JumpScale * Mathf.Sin(_jump * Mathf.PI));
        }

        private static string Written(LevelUpgradeConfig item, float value)
        {
            return string.Format(item.shownFormat, value * item.shownFactor);
        }
    }
}
