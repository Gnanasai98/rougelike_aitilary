using Towline.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Levels
{
    /// <summary>Grade, kills, planted against driving time, and the money earned, with the way to the upgrades.</summary>
    public sealed class LevelResultComponent : MonoBehaviour
    {
        private const float StampStart = 0.95f;
        private const float StampSeconds = 0.22f;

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
        [Tooltip("Light behind the title after a win.")]
        [SerializeField] private CanvasGroup rays;
        [SerializeField] private UiConfettiComponent confetti;

        private LevelFlowService _flow;
        private LevelShopService _shop;
        private LevelScreenComponent _screen;
        private bool _hasBurst;

        private void Start()
        {
            _flow = ServiceLocator.Get<LevelFlowService>();
            _shop = ServiceLocator.Get<LevelShopService>();
            _screen = GetComponent<LevelScreenComponent>();
            _flow.StateChanged += OnStateChanged;
            homeButton.onClick.AddListener(_flow.GoHome);
            againButton.onClick.AddListener(_flow.Replay);
            nextButton.onClick.AddListener(_flow.PlayUpcoming);
        }

        /// <summary>The numbers count up one after another, the grade lands like a stamp, and a win throws confetti.</summary>
        private void Update()
        {
            if (_flow.State != LevelState.Result)
            {
                return;
            }

            LevelResult result = _flow.Result;
            float seconds = _screen.SecondsShown;
            float stats = Ease.Out((seconds - 0.2f) / 0.7f);
            killsText.text = Mathf.RoundToInt(result.Kills * stats).ToString();
            accuracyText.text = Mathf.RoundToInt(result.HitRate * 100f * stats) + "%";
            timeText.text = Clock(result.SecondsPlayed * stats);
            float planted = result.SecondsDeployed / Mathf.Max(0.1f, result.SecondsDeployed + result.SecondsMoving);
            plantedFill.anchorMax = new Vector2(Mathf.Clamp(planted * stats, 0.04f, 1f), 1f);

            float coins = (seconds - 0.7f) / 1.1f;
            coinsText.text = "+" + Mathf.RoundToInt(result.Coins * Ease.Out(coins));
            coinsText.transform.localScale = Vector3.one * (1f + 0.25f * Ease.Hop(coins));
            float diamonds = (seconds - 1.1f) / 0.8f;
            diamondsText.text = "+" + Mathf.RoundToInt(result.Diamonds * Ease.Out(diamonds));
            diamondsText.transform.localScale = Vector3.one * (1f + 0.25f * Ease.Hop(diamonds));

            float stamp = Mathf.Clamp01((seconds - StampStart) / StampSeconds);
            gradeText.color = Palette.WithAlpha(gradeText.color, stamp);
            gradeText.transform.localScale = Vector3.one * Mathf.Lerp(3.2f, 1f, stamp * stamp);
            float badge = (seconds - StampStart - StampSeconds) / 0.3f;
            newBest.transform.localScale = Vector3.one * (badge <= 0f ? 0f : Ease.OutBack(badge));
            titleText.transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.3f, 1f, Ease.OutBack(seconds / 0.45f));
            rays.alpha = result.Won ? Mathf.Clamp01(seconds * 2f) * 0.55f : 0f;
            if (result.Won && !_hasBurst && seconds > StampStart + StampSeconds)
            {
                _hasBurst = true;
                confetti.Play();
            }
        }

        private void OnStateChanged(LevelState state)
        {
            if (state != LevelState.Result)
            {
                return;
            }

            _hasBurst = false;
            LevelResult result = _flow.Result;
            titleText.text = result.Won ? "LEVEL COMPLETE" : "DESTROYED";
            titleText.color = result.Won ? Palette.Good : Palette.Danger;
            subtitleText.text = result.Won
                ? _flow.Levels[result.Level].title
                : $"You beat {result.WavesCleared} of {result.WaveCount} waves";
            gradeText.text = result.Won ? result.Grade.ToString() : "-";
            newBest.SetActive(result.IsNewBest);
            plantedText.text = "PLANTED " + Clock(result.SecondsDeployed);
            movingText.text = "DRIVING " + Clock(result.SecondsMoving);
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

            int missing = _flow.Levels[result.Level].MissingSteps(_shop.StepsOwned);
            if (!result.Won && missing > 0)
            {
                return $"Their last waves are too strong for you now. Buy {missing} more {(missing == 1 ? "upgrade" : "upgrades")} to match them.";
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
