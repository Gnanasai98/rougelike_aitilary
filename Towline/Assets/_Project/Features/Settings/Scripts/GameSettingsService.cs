using System;
using Towline.Deployment;
using UnityEngine;

namespace Towline.Settings
{
    /// <summary>The player's own choices, remembered on the device between sessions.</summary>
    public sealed class GameSettingsService : IGameSettingsService
    {
        private const string DeployModeKey = "settings.deployMode";
        private const string ScreenShakeKey = "settings.screenShake";
        private const string KeyHintsKey = "settings.keyHints";

        public event Action Changed;

        public DeployMode DeployMode
        {
            get => (DeployMode)PlayerPrefs.GetInt(DeployModeKey, (int)DeployMode.Automatic);
            set => Save(DeployModeKey, (int)value);
        }

        public bool ScreenShake
        {
            get => PlayerPrefs.GetInt(ScreenShakeKey, 1) == 1;
            set => Save(ScreenShakeKey, value ? 1 : 0);
        }

        public bool KeyHints
        {
            get => PlayerPrefs.GetInt(KeyHintsKey, 1) == 1;
            set => Save(KeyHintsKey, value ? 1 : 0);
        }

        private void Save(string key, int value)
        {
            PlayerPrefs.SetInt(key, value);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
