using Towline.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Levels
{
    /// <summary>Grade, kills, planted against driving time, and the money earned, with the way to the upgrades.</summary>
    public sealed class LevelResultComponent : MonoBehaviour
    {
        [SerializeField] private Text titleText;
        [SerializeField] private Text subtitleText;
        [SerializeField] private Text gradeText;
        [SerializeField] private Text killsText;
        [SerializeField] private Text accuracyText;
        [SerializeField] private Text timeText;
        [SerializeField] private GameObject newBest;
        [Tooltip("Its right edge marks how much of the time was spent planted.")]
        [SerializeField] private RectTransform plantedFill;
        [SerializeField] private Text plantedText;
        [SerializeField] private Text movingText;
        [SerializeField] private Text coinsText;
        [SerializeField] private Text diamondsText;
        [SerializeField] private Text adviceText;
        [SerializeField] private Button homeButton;
        [SerializeField] private Button againButton;
        [SerializeField] private Button nextButton;

        private LevelFlowService _flow;
        private LevelShopService _shop;

        private void Start()
        {
            _flow = ServiceLocator.Get<LevelFlowService>();
            _shop = ServiceLocator.Get<LevelShopService>();
            _flow.StateChanged += OnStateChanged;
            homeButton.onClick.AddListener(_flow.GoHome);
            againButton.onClick.AddListener(_flow.Replay);
            nextButton.onClick.AddListener(_flow.PlayUpcoming);
        }

        private void OnStateChanged(LevelState state)
        {
            if (state != LevelState.Result)
            {
                return;
            }

            LevelResult result = _flow.Result;
            titleText.text = result.Won ? "LEVEL COMPLETE" : "DESTROYED";
            titleText.color = result.Won ? Palette.Good : Palette.Danger;
            subtitleText.text = result.Won
                ? _flow.Levels[result.Level].title
                : $"You beat {result.WavesCleared} of {result.WaveCount} waves";
            gradeText.text = result.Won ? result.Grade.ToString() : "-";
            killsText.text = result.Kills.ToString();
            accuracyText.text = Mathf.RoundToInt(result.HitRate * 100f) + "%";
            timeText.text = Clock(result.SecondsPlayed);
            newBest.SetActive(result.IsNewBest);
            float both = Mathf.Max(0.1f, result.SecondsDeployed + result.SecondsMoving);
            plantedFill.anchorMax = new Vector2(Mathf.Clamp(result.SecondsDeployed / both, 0.04f, 1f), 1f);
            plantedText.text = "PLANTED " + Clock(result.SecondsDeployed);
            movingText.text = "DRIVING " + Clock(result.SecondsMoving);
            coinsText.text = "+" + result.Coins;
            diamondsText.text = "+" + result.Diamonds;
            adviceText.text = Advice(result);
            nextButton.gameObject.SetActive(result.Won && _flow.HasNext);
            againButton.gameObject.SetActive(!nextButton.gameObject.activeSelf);
        }

        private string Advice(LevelResult result)
        {
            if (result.BonusCoins > 0)
            {
                return result.BonusDiamonds > 0
                    ? $"With {result.BonusCoins} coins and {result.BonusDiamonds} diamonds for the first win"
                    : $"With {result.BonusCoins} coins for the win";
            }

            return _shop.CountAffordable() > 0
                ? "You keep all of it. Upgrade your unit and try again!"
                : "You keep all of it. A little more buys the next upgrade.";
        }

        private static string Clock(float seconds)
        {
            int whole = Mathf.FloorToInt(seconds);
            return $"{whole / 60}:{whole % 60:00}";
        }
    }
}
