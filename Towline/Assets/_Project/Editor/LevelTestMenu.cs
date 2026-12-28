using System.IO;
using System.Linq;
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
            Run("FightingLosingAndUpgradingLeadsThroughAllLevels");
        }

        /// <summary>Saves the long wait for all of them while fixing a few.</summary>
        [MenuItem("Towline/Run Failed Play Tests Again")]
        private static void RunFailed()
        {
            string[] failed = File.ReadLines("Logs/TowlineTests.txt").Where(line => line.StartsWith("Failed "))
                .Select(line => line.Split(' ', '(')[1]).Distinct().ToArray();
            if (failed.Length > 0)
            {
                Run(failed);
            }
        }

        private static void Run(params string[] names)
        {
            ScriptableObject.CreateInstance<TestRunnerApi>().Execute(new ExecutionSettings(new Filter
            {
                testMode = TestMode.PlayMode, groupNames = names
            }));
        }

        [MenuItem("Towline/Forget Level Progress (coins, upgrades, open levels)")]
        private static void Forget()
        {
            foreach (string key in new[] { "levels.reached", "levels.upgrades" }
                .Concat(Enumerable.Range(0, 3).Select(i => "levels.grade." + i))
                .Concat(Enumerable.Range(0, 2).Select(i => "levels.wallet." + i))
                .Concat(Enumerable.Range(0, 9).Select(i => "levels.steps." + i)))
            {
                PlayerPrefs.DeleteKey(key);
            }

            PlayerPrefs.Save();
        }
    }
}
