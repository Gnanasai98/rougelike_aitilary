using Towline.Screens;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Levels
{
    public sealed class LevelHomeComponent : MonoBehaviour
    {
        [SerializeField] private Button settingsButton;
        [SerializeField] private SettingsScreenComponent settings;

        private void Start()
        {
            settingsButton.onClick.AddListener(settings.Open);
        }
    }
}
