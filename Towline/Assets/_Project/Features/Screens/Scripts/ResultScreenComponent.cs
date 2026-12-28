using Towline.Core;
using Towline.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Screens
{
    public sealed class ResultScreenComponent : MonoBehaviour
    {
        private const float CountSeconds = 0.9f;

        [SerializeField] private Text titleText;
        [SerializeField] private Text subtitleText;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text killsText;
        [SerializeField] private Text timeText;
        [SerializeField] private Text bestText;
        [SerializeField] private GameObject newBest;
        [SerializeField] private Button againButton;
        [SerializeField] private Button homeButton;

        private GameFlowService _flow;
        private float _counted;

        private void Start()
        {
            _flow = ServiceLocator.Get<GameFlowService>();
            _flow.StateChanged += OnStateChanged;
            againButton.onClick.AddListener(_flow.Play);
            homeButton.onClick.AddListener(_flow.GoHome);
        }

        private void Update()
        {
            if (_flow.State == GameState.Result)
            {
                _counted = Mathf.MoveTowards(_counted, 1f, Time.unscaledDeltaTime / CountSeconds);
                float eased = 1f - (1f - _counted) * (1f - _counted);
                scoreText.text = Mathf.RoundToInt(_flow.Result.Score * eased).ToString("N0");
            }
        }

        private void OnStateChanged(GameState state)
        {
            if (state != GameState.Result)
            {
                return;
            }

            RoundResult result = _flow.Result;
            bool extracted = result.Outcome == RoundOutcome.Extracted;
            titleText.text = extracted ? "EXTRACTED" : "DESTROYED";
            titleText.color = extracted ? Palette.Good : Palette.Danger;
            subtitleText.text = extracted ? "You held out. The boat is here." : "Your unit ran out of armour.";
            killsText.text = result.Kills.ToString();
            int seconds = Mathf.FloorToInt(result.SecondsSurvived);
            timeText.text = $"{seconds / 60}:{seconds % 60:00}";
            bestText.text = result.BestScore.ToString("N0");
            newBest.SetActive(result.IsNewBest);
            _counted = 0f;
        }
    }
}
