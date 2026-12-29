using Towline.Levels;
using Towline.Persistence;
using UnityEditor;
using UnityEngine;

namespace Towline.EditorTools
{
    /// <summary>Shows the saved progress on the component, with a button that resets it.</summary>
    [CustomEditor(typeof(PersistenceManagerComponent))]
    public sealed class PersistenceManagerEditor : Editor
    {
        private string _summary;

        private void OnEnable()
        {
            _summary = Summary();
        }

        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox(_summary, MessageType.None);
            if (GUILayout.Button("Refresh"))
            {
                Save();
                _summary = Summary();
            }

            Color before = GUI.backgroundColor;
            GUI.backgroundColor = new Color(1f, 0.5f, 0.42f);
            if (GUILayout.Button("Reset Player Progress", GUILayout.Height(34f)) && IsSure())
            {
                ((PersistenceManagerComponent)target).ResetProgress();
                _summary = Summary();
            }

            GUI.backgroundColor = before;
            if (GUILayout.Button("Show The File"))
            {
                Save();
                EditorUtility.RevealInFinder(PersistenceManagerComponent.FilePath);
            }
        }

        private void Save()
        {
            if (Application.isPlaying)
            {
                ((PersistenceManagerComponent)target).Save();
            }
        }

        private static bool IsSure()
        {
            return EditorUtility.DisplayDialog("Reset player progress",
                "This closes every level except the first and takes away all coins, diamonds and upgrades. "
                + "It cannot be undone.", "Reset", "Cancel");
        }

        private static string Summary()
        {
            SaveFileService file = PersistenceManagerComponent.Open();
            LevelProgressService progress = new LevelProgressService(file.Load, file.Store);
            LevelWalletService wallet = new LevelWalletService(file.Load, file.Store);
            int steps = 0;
            foreach (LevelUpgrade upgrade in System.Enum.GetValues(typeof(LevelUpgrade)))
            {
                steps += progress.StepsOf(upgrade);
            }

            return $"Levels won: {progress.Reached}\n"
                + $"Coins: {wallet.Amount(LevelCurrency.Coin)}\n"
                + $"Diamonds: {wallet.Amount(LevelCurrency.Diamond)}\n"
                + $"Upgrade steps: {steps}\n\n{PersistenceManagerComponent.FilePath}";
        }
    }
}
