using Towline.Core;
using Towline.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Screens
{
    public sealed class PauseScreenComponent : MonoBehaviour
    {
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button homeButton;
        [SerializeField] private SettingsScreenComponent settings;

        private void Start()
        {
            GameFlowService flow = ServiceLocator.Get<GameFlowService>();
            resumeButton.onClick.AddListener(flow.Resume);
            restartButton.onClick.AddListener(flow.Play);
            settingsButton.onClick.AddListener(settings.Open);
            homeButton.onClick.AddListener(flow.GoHome);
        }
    }
}
