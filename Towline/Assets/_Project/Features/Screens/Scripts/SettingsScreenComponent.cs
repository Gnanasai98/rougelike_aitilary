using Towline.Core;
using Towline.Deployment;
using Towline.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Screens
{
    /// <summary>Opened over the home or pause screen. Every change applies at once and is remembered.</summary>
    public sealed class SettingsScreenComponent : MonoBehaviour
    {
        [SerializeField] private GameObject window;
        [Tooltip("In the order of DeployMode.")]
        [SerializeField] private Button[] deployModes;
        [SerializeField] private Text deployHint;
        [SerializeField] private Button shakeButton;
        [SerializeField] private Button hintsButton;
        [SerializeField] private Button closeButton;

        private IGameSettingsService _settings;

        public void Open()
        {
            window.SetActive(true);
            Show();
        }

        private void Start()
        {
            _settings = ServiceLocator.Get<IGameSettingsService>();
            for (int i = 0; i < deployModes.Length; i++)
            {
                DeployMode mode = (DeployMode)i;
                deployModes[i].onClick.AddListener(() => _settings.DeployMode = mode);
            }

            shakeButton.onClick.AddListener(() => _settings.ScreenShake = !_settings.ScreenShake);
            hintsButton.onClick.AddListener(() => _settings.KeyHints = !_settings.KeyHints);
            closeButton.onClick.AddListener(() => window.SetActive(false));
            _settings.Changed += Show;
            window.SetActive(false);
        }

        private void Show()
        {
            for (int i = 0; i < deployModes.Length; i++)
            {
                Mark(deployModes[i], (int)_settings.DeployMode == i);
            }

            deployHint.text = _settings.DeployMode == DeployMode.Automatic
                ? "The gun plants itself when you stop and packs up when you drive off."
                : Application.isMobilePlatform
                    ? "Hold the DEPLOY button to plant the gun. Let go to pack up."
                    : "Hold Space to plant the gun. Let go to pack up.";
            Toggle(shakeButton, _settings.ScreenShake);
            Toggle(hintsButton, _settings.KeyHints);
        }

        private static void Toggle(Button button, bool on)
        {
            button.GetComponentInChildren<Text>().text = on ? "ON" : "OFF";
            Mark(button, on);
        }

        private static void Mark(Button button, bool chosen)
        {
            button.image.color = chosen ? Color.white : new Color(0.62f, 0.58f, 0.5f, 1f);
        }
    }
}
