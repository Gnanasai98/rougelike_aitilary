using Towline.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Levels
{
    /// <summary>One level on the home screen: its name, its goal and the best grade, or a lock.</summary>
    public sealed class LevelCardComponent : MonoBehaviour
    {
        [SerializeField] private int level;
        [SerializeField] private Button playButton;
        [SerializeField] private Text titleText;
        [SerializeField] private Text goalText;
        [SerializeField] private Text rewardText;
        [SerializeField] private Text gradeText;
        [SerializeField] private CanvasGroup content;
        [SerializeField] private GameObject lockSign;

        private LevelFlowService _flow;
        private LevelProgressService _progress;

        private void Start()
        {
            _flow = ServiceLocator.Get<LevelFlowService>();
            _progress = ServiceLocator.Get<LevelProgressService>();
            _progress.Changed += Show;
            playButton.onClick.AddListener(() => _flow.Play(level));
            Show();
        }

        private void Show()
        {
            LevelConfig config = _flow.Levels[level];
            bool open = _progress.IsOpen(level);
            LevelGrade grade = _progress.GradeOf(level);
            titleText.text = config.title;
            goalText.text = config.goal;
            gradeText.text = grade == LevelGrade.None ? "" : grade.ToString();
            rewardText.text = RewardLine(config);
            content.alpha = open ? 1f : 0.45f;
            lockSign.SetActive(!open);
            playButton.gameObject.SetActive(open);
        }

        private string RewardLine(LevelConfig config)
        {
            string line = "";
            foreach (LevelUpgrade upgrade in config.rewards)
            {
                line += (line.Length > 0 ? "\n" : "") + (_progress.Has(upgrade) ? "+ " : "- ")
                    + LevelUpgradeService.NameOf(upgrade);
            }

            return line;
        }
    }
}
