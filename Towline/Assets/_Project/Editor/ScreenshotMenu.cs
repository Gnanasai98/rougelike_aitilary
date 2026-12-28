using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Towline.EditorTools
{
    /// <summary>Saves the running Game view at three times its size to Logs/Screenshots.</summary>
    public static class ScreenshotMenu
    {
        [MenuItem("Towline/Save Screenshot")]
        private static void Save()
        {
            Directory.CreateDirectory("Logs/Screenshots");
            ScreenCapture.CaptureScreenshot($"Logs/Screenshots/{DateTime.Now:yyyyMMdd-HHmmss-fff}.png", 3);
        }
    }
}
