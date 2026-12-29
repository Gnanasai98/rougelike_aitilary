using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Towline.Persistence
{
    /// <summary>
    /// Keeps the player's progress between sessions: open levels, grades, coins, diamonds and upgrades. Its inspector
    /// shows what is saved and has the button that resets it.
    /// </summary>
    [DefaultExecutionOrder(-2000)]
    public sealed class PersistenceManagerComponent : MonoBehaviour
    {
        /// <summary>Tests use a file of their own, so that they never touch real progress.</summary>
        public static string FileName { get; set; } = StandardFileName;

        public const string StandardFileName = "towline-progress.json";

        private const float SecondsBetweenWrites = 2f;

        /// <summary>Where progress was kept before there was a file.</summary>
        private static readonly string[] OldKeys =
        {
            "levels.reached", "levels.grade.0", "levels.grade.1", "levels.grade.2", "levels.wallet.0", "levels.wallet.1",
            "levels.steps.0", "levels.steps.1", "levels.steps.2", "levels.steps.3", "levels.steps.4", "levels.steps.5",
            "levels.steps.6", "levels.steps.7", "levels.steps.8"
        };

        private SaveFileService _file;
        private float _untilWrite;

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        private SaveFileService Saved => _file ??= Open();

        /// <summary>What is saved now, with the old way of saving taken over once.</summary>
        public static SaveFileService Open()
        {
            SaveFileService file = new SaveFileService(FilePath);
            if (!file.Existed)
            {
                foreach (string key in OldKeys)
                {
                    if (PlayerPrefs.HasKey(key))
                    {
                        file.Store(key, PlayerPrefs.GetInt(key));
                    }
                }
            }

            return file;
        }

        public int Load(string key)
        {
            return Saved.Load(key);
        }

        public void Store(string key, int value)
        {
            Saved.Store(key, value);
        }

        /// <summary>Writes the file now instead of within the next seconds.</summary>
        public void Save()
        {
            if (Saved.HasChanges)
            {
                Saved.Write();
            }
        }

        /// <summary>Starts a new game: only the first level is open, without coins or upgrades.</summary>
        [ContextMenu("Reset Player Progress")]
        public void ResetProgress()
        {
            _file = Open();
            _file.Reset();
            if (Application.isPlaying)
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(gameObject.scene.name);
            }
        }

        private void Update()
        {
            _untilWrite -= Time.unscaledDeltaTime;
            if (_untilWrite <= 0f && Saved.HasChanges)
            {
                _untilWrite = SecondsBetweenWrites;
                Save();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                Save();
            }
        }

        private void OnDisable()
        {
            Save();
        }
    }
}
