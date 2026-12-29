using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Towline.Persistence
{
    /// <summary>
    /// Remembers numbers in a small readable file. A new version is written next to the old one and then takes its
    /// place, so a crash in between never costs the player anything.
    /// </summary>
    public sealed class SaveFileService
    {
        private const string UnfinishedSuffix = ".new";
        private const string BrokenSuffix = ".broken";

        private readonly string _path;
        private readonly Dictionary<string, int> _values = new Dictionary<string, int>();

        public SaveFileService(string path)
        {
            _path = path;
            Existed = File.Exists(path);
            if (Existed)
            {
                Read();
            }
        }

        /// <summary>Whether there was a file from an earlier session.</summary>
        public bool Existed { get; }
        /// <summary>Whether something changed since the file was written.</summary>
        public bool HasChanges { get; private set; }
        public int Count => _values.Count;

        /// <summary>The remembered number, or 0.</summary>
        public int Load(string key)
        {
            return _values.TryGetValue(key, out int value) ? value : 0;
        }

        public void Store(string key, int value)
        {
            if (!_values.TryGetValue(key, out int before) || before != value)
            {
                _values[key] = value;
                HasChanges = true;
            }
        }

        public void Write()
        {
            SaveDocument document = new SaveDocument
            {
                entries = _values.OrderBy(item => item.Key, StringComparer.Ordinal)
                    .Select(item => new SaveEntry { key = item.Key, value = item.Value }).ToList()
            };
            string unfinished = _path + UnfinishedSuffix;
            File.WriteAllText(unfinished, JsonUtility.ToJson(document, true));
            if (File.Exists(_path))
            {
                File.Replace(unfinished, _path, null);
            }
            else
            {
                File.Move(unfinished, _path);
            }

            HasChanges = false;
        }

        /// <summary>Forgets everything, also in the file.</summary>
        public void Reset()
        {
            _values.Clear();
            Write();
        }

        private void Read()
        {
            try
            {
                SaveDocument document = JsonUtility.FromJson<SaveDocument>(File.ReadAllText(_path));
                foreach (SaveEntry entry in document.entries)
                {
                    _values[entry.key] = entry.value;
                }
            }
            catch (Exception problem) when (problem is ArgumentException || problem is NullReferenceException)
            {
                // Kept for a closer look. The game starts afresh rather than not at all.
                Debug.LogWarning($"Towline: the save file cannot be read and was set aside. {problem.Message}");
                File.Copy(_path, _path + BrokenSuffix, true);
                _values.Clear();
            }
        }
    }
}
