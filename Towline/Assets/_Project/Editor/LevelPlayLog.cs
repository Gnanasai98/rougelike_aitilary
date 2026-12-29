using System.IO;
using Towline.Core;
using Towline.Levels;
using Towline.Persistence;
using UnityEditor;
using UnityEngine;

namespace Towline.EditorTools
{
    /// <summary>
    /// Writes down how every attempt of a real player in the editor went, to Logs/TowlinePlayed.txt on this computer.
    /// The difficulty is tuned with it. The automatic players are left out.
    /// </summary>
    [InitializeOnLoad]
    internal static class LevelPlayLog
    {
        private const string LogPath = "Logs/TowlinePlayed.txt";
        private const string ProgressPath = "Logs/TowlineProgress.json";

        private static LevelFlowService _watched;

        static LevelPlayLog()
        {
            Directory.CreateDirectory("Logs");
            if (File.Exists(PersistenceManagerComponent.FilePath))
            {
                File.Copy(PersistenceManagerComponent.FilePath, ProgressPath, true);
            }

            EditorApplication.update += Watch;
        }

        /// <summary>Every load of the scene brings a new flow.</summary>
        private static void Watch()
        {
            bool isPlayer = Application.isPlaying
                && PersistenceManagerComponent.FileName == PersistenceManagerComponent.StandardFileName;
            if (!isPlayer || !ServiceLocator.TryGet(out LevelFlowService flow) || flow == _watched)
            {
                return;
            }

            _watched = flow;
            flow.StateChanged += state =>
            {
                if (state == LevelState.Result)
                {
                    Write(flow.Result);
                }
            };
        }

        private static void Write(LevelResult result)
        {
            int steps = ServiceLocator.Get<LevelShopService>().StepsOwned;
            File.AppendAllText(LogPath, $"level {result.Level + 1}: won {result.Won}, waves {result.WavesCleared}/"
                + $"{result.WaveCount}, {result.SecondsPlayed:0} s, planted {result.SecondsDeployed:0} s, hit rate "
                + $"{result.HitRate:P0}, upgrades {steps}, coins {result.Coins}, diamonds {result.Diamonds}\n");
        }
    }
}
