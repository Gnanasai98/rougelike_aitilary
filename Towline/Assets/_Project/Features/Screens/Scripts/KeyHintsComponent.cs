using Towline.Core;
using Towline.Deployment;
using Towline.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Screens
{
    /// <summary>Keyboard and mouse reminder. Not shown on phones and tablets.</summary>
    public sealed class KeyHintsComponent : MonoBehaviour
    {
        [SerializeField] private Text label;

        private IGameSettingsService _settings;

        private void Start()
        {
            _settings = ServiceLocator.Get<IGameSettingsService>();
            _settings.Changed += Show;
            Show();
        }

        private void Show()
        {
            gameObject.SetActive(_settings.KeyHints && !Application.isMobilePlatform);
            label.text = _settings.DeployMode == DeployMode.Automatic
                ? "WASD drive     Mouse points the gun, click to fire     Stop to plant the gun"
                : "WASD drive     Mouse points the gun, click to fire     Hold Space to plant the gun";
        }
    }
}
