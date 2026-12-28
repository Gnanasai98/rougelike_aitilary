using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Towline.EditorTools
{
    /// <summary>Lets the simple automatic player play the levels, to tune them. Writes to Logs/TowlineLevels.txt.</summary>
    public static class LevelTestMenu
    {
        [MenuItem("Towline/Play The Levels Automatically")]
        private static void Play()
        {
            ScriptableObject.CreateInstance<TestRunnerApi>().Execute(new ExecutionSettings(new Filter
            {
                testMode = TestMode.PlayMode, groupNames = new[] { "ASimplePlayerCanWinTheLevel" }
            }));
        }
    }
}
