using System;
using System.IO;
using UnityEngine;

namespace CatQuarium.Core.Save
{
    /// What a save slot holds.
    public enum SlotState
    {
        Empty,
        Used,
        Unreadable
    }

    /// The save files, one per slot, in a folder.
    public class SaveStore
    {
        public const int SlotCount = 3;

        private readonly string _folder;

        public SaveStore(string folder)
        {
            _folder = folder;
        }

        /// The file of a slot, numbered from 1.
        public string PathOf(int slot)
        {
            return Path.Combine(_folder, $"slot{slot}.json");
        }

        /// Reads a slot. The data is only given for <see cref="SlotState.Used"/>.
        public SlotState Read(int slot, out SaveData data)
        {
            data = null;
            string path = PathOf(slot);
            if (!File.Exists(path)) return SlotState.Empty;

            try
            {
                SaveData read = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if (read == null || read.version < 1 || read.version > SaveData.CurrentVersion)
                {
                    return SlotState.Unreadable;
                }

                read.Upgrade();
                data = read;
                return SlotState.Used;
            }
            catch (Exception exception) when (exception is IOException || exception is ArgumentException
                || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not read {path}: {exception.Message}");
                return SlotState.Unreadable;
            }
        }

        /// <summary>
        /// Writes a slot. The old file is only replaced once the new one is complete.
        /// </summary>
        /// <param name="slot">Numbered from 1.</param>
        /// <param name="data">What to save. Its version and time are filled in.</param>
        /// <param name="backUp">Whether to keep the file being replaced, with a .bak ending.</param>
        public void Write(int slot, SaveData data, bool backUp)
        {
            data.version = SaveData.CurrentVersion;
            data.savedAtUtc = DateTime.UtcNow.ToString("o");
            Directory.CreateDirectory(_folder);
            string path = PathOf(slot);
            string unfinished = path + ".tmp";
            File.WriteAllText(unfinished, JsonUtility.ToJson(data, true));
            if (File.Exists(path))
            {
                File.Replace(unfinished, path, backUp ? path + ".bak" : null);
            }
            else
            {
                File.Move(unfinished, path);
            }
        }

        public void Delete(int slot)
        {
            string path = PathOf(slot);
            File.Delete(path);
            File.Delete(path + ".bak");
        }
    }
}
