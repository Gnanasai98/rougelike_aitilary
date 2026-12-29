using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Towline.Persistence;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Towline.EditorTools
{
    /// <summary>Lets the automatic players, an ordinary and a strong one, play the levels, to tune them. Writes to Logs/TowlineLevels.txt.</summary>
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
                .Select(line => Regex.Escape(line.Split(' ')[1])).Distinct().ToArray();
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
            PersistenceManagerComponent.Open().Reset();
        }
    }
}
