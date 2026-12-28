using Towline.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Levels
{
    /// <summary>One level on the home screen: its name, goal, bonus, the upgrades it takes and the best grade, or a lock.</summary>
    public sealed class LevelCardComponent : MonoBehaviour
    {
        private static readonly Color Enough = new Color(0.18f, 0.5f, 0.13f);

        [SerializeField] private int level;
        [SerializeField] private Button playButton;
        [SerializeField] private Text titleText;
        [SerializeField] private Text goalText;
        [SerializeField] private Text upgradesText;
        [SerializeField] private Text gradeText;
        [SerializeField] private GameObject bonus;
        [SerializeField] private Text bonusCoinsText;
        [SerializeField] private Text bonusDiamondsText;
        [SerializeField] private GameObject bossSign;
        [SerializeField] private CanvasGroup content;
        [SerializeField] private GameObject lockSign;

        private LevelFlowService _flow;
        private LevelProgressService _progress;
        private LevelShopService _shop;

        private void Start()
        {
            _flow = ServiceLocator.Get<LevelFlowService>();
            _progress = ServiceLocator.Get<LevelProgressService>();
            _shop = ServiceLocator.Get<LevelShopService>();
            _progress.Changed += Show;
            playButton.onClick.AddListener(() => _flow.Play(level));
            Show();
        }

        private void Show()
        {
            LevelConfig config = _flow.Levels[level];
            bool open = _progress.IsOpen(level);
            bool won = _progress.IsWon(level);
            int steps = _shop.StepsOwned;
            titleText.text = config.title;
            goalText.text = config.goal;
            gradeText.text = won ? _progress.GradeOf(level).ToString() : "";
            bossSign.SetActive(config.hasBoss && !won);
            bonus.SetActive(!won);
            bonusCoinsText.text = config.winCoins.ToString();
            bonusDiamondsText.text = config.winDiamonds.ToString();
            upgradesText.text = $"UPGRADES: {steps}, GOOD WITH {config.recommendedSteps}";
            upgradesText.color = steps >= config.recommendedSteps ? Enough : Palette.Danger;
            content.alpha = open ? 1f : 0.45f;
            lockSign.SetActive(!open);
            playButton.gameObject.SetActive(open);
        }
    }
}
