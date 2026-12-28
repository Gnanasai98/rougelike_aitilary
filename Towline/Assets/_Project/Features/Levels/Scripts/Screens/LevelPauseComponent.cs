using Towline.Core;
using Towline.Screens;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Levels
{
    public sealed class LevelPauseComponent : MonoBehaviour
    {
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button homeButton;
        [SerializeField] private SettingsScreenComponent settings;

        private void Start()
        {
            LevelFlowService flow = ServiceLocator.Get<LevelFlowService>();
            resumeButton.onClick.AddListener(flow.Resume);
            restartButton.onClick.AddListener(flow.Replay);
            settingsButton.onClick.AddListener(settings.Open);
            homeButton.onClick.AddListener(flow.GoHome);
        }
    }
}
