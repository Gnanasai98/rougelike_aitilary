using Towline.Combat;
using Towline.Core;
using Towline.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Screens
{
    /// <summary>Timer, armour, score and wave notice during a round.</summary>
    public sealed class RoundHudComponent : MonoBehaviour
    {
        private const float HurrySeconds = 10f;
        private const float BannerSeconds = 2.4f;

        [SerializeField] private HealthComponent unit;
        [SerializeField] private Text timerText;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text earnedText;
        [SerializeField] private Image armourFill;
        [SerializeField] private Text armourText;
        [SerializeField] private Text bannerText;
        [SerializeField] private Text bannerHint;
        [SerializeField] private Image damageVignette;
        [SerializeField] private Button pauseButton;

        private GameFlowService _flow;
        private RoundService _round;
        private float _shownArmour = 1f;
        private float _shownScore;
        private float _bannerLeft;
        private float _earnedLeft;
        private float _hurt;

        private void Start()
        {
            _flow = ServiceLocator.Get<GameFlowService>();
            _round = ServiceLocator.Get<RoundService>();
            _round.Scored += OnScored;
            _round.WaveStarted += wave => ShowBanner($"WAVE {wave}", "More enemies are coming");
            _flow.RoundStarting += OnRoundStarting;
            unit.Health.Damaged += () => _hurt = 1f;
            pauseButton.onClick.AddListener(_flow.Pause);
        }

        private void Update()
        {
            int seconds = Mathf.CeilToInt(_round.SecondsLeft);
            timerText.text = $"{seconds / 60}:{seconds % 60:00}";
            bool hurry = _round.SecondsLeft < HurrySeconds;
            timerText.color = hurry ? Palette.Danger : Palette.Paper;
            timerText.transform.localScale = Vector3.one * (hurry ? 1f + 0.12f * (_round.SecondsLeft % 1f) : 1f);

            float armour = unit.Health.Fraction;
            _shownArmour = Mathf.MoveTowards(_shownArmour, armour, Time.deltaTime * 1.5f);
            armourFill.rectTransform.anchorMax = new Vector2(_shownArmour, 1f);
            armourFill.color = armour > 0.5f ? Palette.Good : armour > 0.25f ? Palette.Accent : Palette.Danger;
            armourText.text = Mathf.CeilToInt(armour * 100f).ToString();

            _shownScore = Mathf.MoveTowards(_shownScore, _round.Score, Time.deltaTime * 700f);
            scoreText.text = Mathf.RoundToInt(_shownScore).ToString("N0");

            _earnedLeft -= Time.deltaTime;
            earnedText.color = Palette.WithAlpha(Palette.Accent, Mathf.Clamp01(_earnedLeft * 2f));
            _bannerLeft -= Time.deltaTime;
            float alpha = Mathf.Clamp01(_bannerLeft * 3f) * Mathf.Clamp01((BannerSeconds - _bannerLeft) * 6f);
            bannerText.color = Palette.WithAlpha(Palette.Accent, alpha);
            bannerHint.color = Palette.WithAlpha(Palette.Paper, alpha);
            _hurt = Mathf.MoveTowards(_hurt, armour < 0.25f ? 0.35f : 0f, Time.deltaTime * 2.2f);
            damageVignette.color = Palette.WithAlpha(Palette.Danger, _hurt * 0.3f);
        }

        private void OnRoundStarting()
        {
            _shownArmour = 1f;
            _shownScore = 0f;
            _hurt = 0f;
            ShowBanner("HOLD OUT", "Survive until the timer runs down");
        }

        private void OnScored(int points)
        {
            earnedText.text = "+" + points;
            _earnedLeft = 1.2f;
        }

        private void ShowBanner(string title, string hint)
        {
            bannerText.text = title;
            bannerHint.text = hint;
            _bannerLeft = BannerSeconds;
        }
    }
}
