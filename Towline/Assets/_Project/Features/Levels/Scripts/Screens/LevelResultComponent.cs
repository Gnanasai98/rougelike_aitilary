using Towline.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Levels
{
    /// <summary>Grade, kills, planted against driving time, and the reward to pick.</summary>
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
        [SerializeField] private GameObject rewardPanel;
        [SerializeField] private Text rewardTitle;
        [SerializeField] private Button[] rewardButtons;
        [SerializeField] private Text[] rewardNames;
        [SerializeField] private Text[] rewardEffects;
        [SerializeField] private Button homeButton;
        [SerializeField] private Button againButton;
        [SerializeField] private Button nextButton;

        private LevelFlowService _flow;

        private void Start()
        {
            _flow = ServiceLocator.Get<LevelFlowService>();
            _flow.StateChanged += OnStateChanged;
            homeButton.onClick.AddListener(_flow.GoHome);
            againButton.onClick.AddListener(_flow.Replay);
            nextButton.onClick.AddListener(_flow.PlayNext);
            for (int i = 0; i < rewardButtons.Length; i++)
            {
                int choice = i;
                rewardButtons[i].onClick.AddListener(() => Choose(choice));
            }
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
            ShowRewards();
        }

        private void ShowRewards()
        {
            int count = _flow.Rewards.Count;
            rewardPanel.SetActive(count > 0);
            rewardTitle.text = count > 1 ? "PICK ONE UPGRADE" : "TAP TO TAKE YOUR UPGRADE";
            for (int i = 0; i < rewardButtons.Length; i++)
            {
                rewardButtons[i].gameObject.SetActive(i < count);
                if (i < count)
                {
                    rewardNames[i].text = LevelUpgradeService.NameOf(_flow.Rewards[i]);
                    rewardEffects[i].text = LevelUpgradeService.EffectOf(_flow.Rewards[i]);
                }
            }

            // The upgrade comes first, so nobody drives past it.
            nextButton.gameObject.SetActive(_flow.Result.Won && _flow.HasNext);
            nextButton.interactable = count == 0;
            homeButton.interactable = count == 0;
            againButton.interactable = count == 0;
        }

        private void Choose(int choice)
        {
            LevelUpgrade upgrade = _flow.Rewards[choice];
            _flow.Choose(upgrade);
            ShowRewards();
            subtitleText.text = LevelUpgradeService.NameOf(upgrade) + " IS YOURS";
        }

        private static string Clock(float seconds)
        {
            int whole = Mathf.FloorToInt(seconds);
            return $"{whole / 60}:{whole % 60:00}";
        }
    }
}
