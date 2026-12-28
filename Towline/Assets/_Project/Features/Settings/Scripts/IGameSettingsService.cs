using System;
using Towline.Deployment;

namespace Towline.Settings
{
    public interface IGameSettingsService
    {
        event Action Changed;

        DeployMode DeployMode { get; set; }
        bool ScreenShake { get; set; }
        bool KeyHints { get; set; }
    }
}
